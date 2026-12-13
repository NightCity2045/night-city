// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Linq;
using System.Numerics;
using Content.Server._NC.Medical.Autodoc;
using Content.Server.NPC;
using Content.Server.NPC.HTN;
using Content.Server.NPC.Systems;
using Content.Shared._NC.Dispatch;
using Content.Shared._NC.Medical.Autodoc;
using Content.Shared._NC.ZLevels.Core.Components;
using Content.Shared._NC.ZLevels.Core.EntitySystems;
using Content.Shared.Buckle;
using Content.Shared.Buckle.Components;
using Content.Shared.GameTicking;
using Content.Shared.Maps;
using Content.Shared.Mobs.Systems;
using Content.Shared.Movement.Pulling.Components;
using Content.Shared.Movement.Pulling.Systems;
using Content.Shared.Physics;
using Content.Shared.Popups;
using Robust.Server.Audio;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._NC.Dispatch;

/// <summary>
/// The city's own Trauma Team. When nobody on shift takes a Trauma call (there is nobody, or the call stays open
/// past the takeover delay), an NPC crew answers it: a decorative AV comes down on open sky near the patient, the
/// crew walks over (or is brought to the patient when it cannot get there in time), stabilises them on the spot
/// and flies them to a free clinic autodoc, where the treatment starts with the plan's coverage. With no free
/// autodoc the patient is left stabilised where they lay.
/// </summary>
public sealed partial class NCTraumaResponseSystem : EntitySystem
{
    private static readonly ProtoId<NCTraumaResponsePrototype> Settings = "Default";
    private static readonly TimeSpan UpdateInterval = TimeSpan.FromSeconds(1);

    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private IComponentFactory _factory = default!;
    [Dependency] private AudioSystem _audio = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private TurfSystem _turf = default!;
    [Dependency] private NCSharedZLevelsSystem _zLevels = default!;
    [Dependency] private NPCSystem _npc = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private SharedBuckleSystem _buckle = default!;
    [Dependency] private PullingSystem _pulling = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private NCDispatchSystem _dispatch = default!;
    [Dependency] private NCAutodocSystem _autodoc = default!;

    private enum Phase : byte
    {
        Inbound,
        Walking,
        Stabilising,
        FieldTreatment,
        Departing,
    }

    private sealed class Response
    {
        public required NCDispatchIncident Incident;
        public required EntityUid Patient;
        public Phase Phase;
        public TimeSpan PhaseEnds;
        public float Coverage;
        public EntityUid? Dropship;
        public readonly List<EntityUid> Crew = new();

        /// <summary>The crew member who works on the patient; any standing crew member speaks if they fall.</summary>
        public EntityUid? Medic;

        public TimeSpan NextWorkLine;
        public int WorkLine;
    }

    private readonly Dictionary<int, Response> _responses = new();
    private TimeSpan _nextUpdate;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<RoundRestartCleanupEvent>(_ => _responses.Clear());
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        var now = _timing.CurTime;
        if (now < _nextUpdate || !_prototypes.TryIndex(Settings, out var settings))
            return;
        _nextUpdate = now + UpdateInterval;

        TakeOverCalls(settings, now);
        foreach (var response in _responses.Values.ToList())
            Advance(response, settings, now);
    }

    /// <summary>Open Trauma calls nobody on shift is going to take.</summary>
    private void TakeOverCalls(NCTraumaResponsePrototype settings, TimeSpan now)
    {
        int? members = null;
        foreach (var incident in _dispatch.GetIncidents().ToList())
        {
            if (incident.Service != NCDispatchSystem.TraumaService ||
                incident.Status != NCDispatchStatus.Open ||
                _responses.ContainsKey(incident.Id) ||
                incident.Subject is not { } patient ||
                TerminatingOrDeleted(patient))
            {
                continue;
            }

            members ??= _dispatch.CountMembers(NCDispatchSystem.TraumaService);
            if (members > 0 && now - incident.Created < settings.TakeoverDelay)
                continue;

            Dispatch(incident, patient, settings, now);
        }
    }

    private void Dispatch(NCDispatchIncident incident, EntityUid patient, NCTraumaResponsePrototype settings,
        TimeSpan now)
    {
        if (!_dispatch.TryAcceptForCrew(incident, Loc.GetString("nc-trauma-npc-crew")))
            return;

        TimeSpan? responseTime = null;
        var coverage = settings.CallAutodocCoverage;
        if (incident.Plan is { } planId && _prototypes.TryIndex(planId, out var plan))
        {
            responseTime = plan.ResponseTime;
            // The subscriber's discount is already in every autodoc bill.
            coverage = 0f;
        }
        else if (_prototypes.TryIndex(NCDispatchSystem.TraumaService, out var service))
        {
            responseTime = service.CallResponseTime;
        }

        var flight = responseTime is { } time ? time * settings.FlightShare : settings.DefaultFlight;
        if (flight < settings.MinimumFlight)
            flight = settings.MinimumFlight;

        _responses[incident.Id] = new Response
        {
            Incident = incident,
            Patient = patient,
            Phase = Phase.Inbound,
            PhaseEnds = now + flight,
            Coverage = coverage,
        };
    }

    private void Advance(Response response, NCTraumaResponsePrototype settings, TimeSpan now)
    {
        var patient = response.Patient;
        if (TerminatingOrDeleted(patient))
        {
            Finish(response, settings, now, "nc-trauma-npc-lost");
            return;
        }

        switch (response.Phase)
        {
            case Phase.Inbound:
                // Called off or closed before the AV came down: nothing to do.
                if (response.Incident.Status == NCDispatchStatus.Closed)
                {
                    _responses.Remove(response.Incident.Id);
                    return;
                }

                if (now >= response.PhaseEnds)
                    Land(response, settings, now);
                break;

            case Phase.Walking:
                response.Crew.RemoveAll(member => TerminatingOrDeleted(member));
                if (!response.Crew.Any(member => !_mobState.IsIncapacitated(member)))
                {
                    Finish(response, settings, now, "nc-trauma-npc-failed");
                    return;
                }

                if (CrewReached(response, settings))
                {
                    StartStabilising(response, settings, now);
                }
                else if (now >= response.PhaseEnds)
                {
                    BringCrewToPatient(response);
                    StartStabilising(response, settings, now);
                }

                break;

            case Phase.Stabilising:
                if (now >= response.PhaseEnds)
                    Evacuate(response, settings, now);
                else
                    SayWorkLine(response, settings, now, StabiliseLines);
                break;

            case Phase.FieldTreatment:
                if (now >= response.PhaseEnds)
                {
                    _autodoc.FieldTreat(patient, Transform(patient).Coordinates);
                    Say(response, () => Loc.GetString("nc-trauma-npc-field-done", ("patient", Content.Shared.IdentityManagement.Identity.Name(patient, EntityManager))));
                    _popup.PopupEntity(() => Loc.GetString("nc-trauma-npc-field-done-self"), patient, patient, PopupType.Medium);
                    Finish(response, settings, now, "nc-trauma-npc-treated");
                }
                else
                {
                    SayWorkLine(response, settings, now, FieldLines);
                }

                break;

            case Phase.Departing:
                if (now < response.PhaseEnds)
                    return;

                if (response.Dropship is { } dropship && !TerminatingOrDeleted(dropship))
                    QueueDel(dropship);
                _responses.Remove(response.Incident.Id);
                break;
        }
    }

    /// <summary>The AV comes down on open sky near the patient and the crew steps out.</summary>
    private void Land(Response response, NCTraumaResponsePrototype settings, TimeSpan now)
    {
        var patient = response.Patient;
        var center = _transform.GetMapCoordinates(patient);
        EntityCoordinates? exit = null;
        if (FindTile(center, settings.LandingRadius, openSky: true, minimum: settings.LandingMinimum) is { } landing)
        {
            var dropship = Spawn(settings.Dropship, landing);
            _transform.SetLocalRotation(dropship, _random.NextAngle());
            if (TryComp<NCTraumaDropshipComponent>(dropship, out var visuals))
            {
                visuals.Landed = now;
                Dirty(dropship, visuals);
                _audio.PlayPvs(visuals.LandSound, dropship);
            }

            response.Dropship = dropship;
            exit = landing;
        }

        // Nowhere to land: the crew comes down on ropes as close as it can.
        exit ??= FindTile(center, 3, openSky: false) ?? Transform(patient).Coordinates;
        foreach (var mob in settings.Crew)
        {
            var member = Spawn(mob, exit.Value);
            response.Crew.Add(member);
            response.Medic = member;
            if (TryComp<HTNComponent>(member, out var htn))
            {
                _npc.SetBlackboard(member, NPCBlackboard.FollowTarget, new EntityCoordinates(patient, Vector2.Zero), htn);
                // Up to the patient's side, not the usual few tiles a follower keeps.
                _npc.SetBlackboard(member, "FollowCloseRange", 1f, htn);
                _npc.SetBlackboard(member, "FollowRange", 1.4f, htn);
            }
        }

        _popup.PopupEntity(() => Loc.GetString("nc-trauma-npc-landed"), patient, patient, PopupType.Medium);
        response.Phase = Phase.Walking;
        response.PhaseEnds = now + settings.WalkTimeout;
    }

    private bool CrewReached(Response response, NCTraumaResponsePrototype settings)
    {
        var patient = _transform.GetMapCoordinates(response.Patient);
        foreach (var member in response.Crew)
        {
            if (_mobState.IsIncapacitated(member))
                continue;

            var at = _transform.GetMapCoordinates(member);
            if (at.MapId == patient.MapId && (at.Position - patient.Position).Length() <= settings.ReachRange)
                return true;
        }

        return false;
    }

    /// <summary>The crew could not get through in time: it is brought next to the patient.</summary>
    private void BringCrewToPatient(Response response)
    {
        var center = _transform.GetMapCoordinates(response.Patient);
        var near = FindTile(center, 1, openSky: false, minimum: 1) ?? Transform(response.Patient).Coordinates;
        foreach (var member in response.Crew)
        {
            if (!_mobState.IsIncapacitated(member))
                _transform.SetCoordinates(member, near);
        }
    }

    private void StartStabilising(Response response, NCTraumaResponsePrototype settings, TimeSpan now)
    {
        _dispatch.MarkArrived(response.Incident);
        _popup.PopupEntity(() => Loc.GetString("nc-trauma-npc-stabilising"), response.Patient, response.Patient, PopupType.Medium);
        response.Phase = Phase.Stabilising;
        response.PhaseEnds = now + settings.StabiliseTime;
        response.WorkLine = 0;
        response.NextWorkLine = now;
        SayWorkLine(response, settings, now, StabiliseLines);
    }

    private static readonly LocId[] StabiliseLines =
    [
        "nc-trauma-npc-work-pack",
        "nc-trauma-npc-work-iv",
        "nc-trauma-npc-work-monitor",
    ];

    private static readonly LocId[] FieldLines =
    [
        "nc-trauma-npc-field-clean",
        "nc-trauma-npc-field-suture",
        "nc-trauma-npc-field-bone",
        "nc-trauma-npc-field-blood",
    ];

    /// <summary>The crew says what it does to the patient, one line at a time, for everyone around.</summary>
    private void SayWorkLine(Response response, NCTraumaResponsePrototype settings, TimeSpan now, LocId[] lines)
    {
        if (now < response.NextWorkLine || lines.Length == 0)
            return;

        response.NextWorkLine = now + settings.WorkLineInterval;
        var line = lines[response.WorkLine++ % lines.Length];
        Say(response, () => Loc.GetString(line, ("patient", Content.Shared.IdentityManagement.Identity.Name(response.Patient, EntityManager))));
        _audio.PlayPvs(settings.WorkSound, response.Patient);
    }

    /// <summary>A popup over the working crew member, seen by everyone nearby.</summary>
    private void Say(Response response, Func<string> text)
    {
        var speaker = response.Medic is { } medic && !TerminatingOrDeleted(medic) && !_mobState.IsIncapacitated(medic)
            ? medic
            : response.Crew.FirstOrDefault(member => !TerminatingOrDeleted(member) && !_mobState.IsIncapacitated(member));
        _popup.PopupEntity(text, speaker.IsValid() ? speaker : response.Patient, PopupType.Medium);
    }

    /// <summary>Stabilised on the spot, then flown to a free autodoc if there is one.</summary>
    private void Evacuate(Response response, NCTraumaResponsePrototype settings, TimeSpan now)
    {
        var patient = response.Patient;
        _autodoc.Stabilise(patient);

        Say(response, () => Loc.GetString("nc-trauma-npc-work-stable", ("patient", Content.Shared.IdentityManagement.Identity.Name(patient, EntityManager))));

        if (_autodoc.FindFreeAutodoc(_transform.GetMapCoordinates(patient)) is not { } autodoc)
        {
            // No autodoc anywhere in the city: the crew treats the patient here, as an autodoc would.
            if (!_autodoc.AnyAutodoc() && TryStartFieldTreatment(response, settings, now))
                return;

            _popup.PopupEntity(() => Loc.GetString("nc-trauma-npc-no-autodoc"), patient, patient, PopupType.MediumCaution);
            Finish(response, settings, now, "nc-trauma-npc-stabilised");
            return;
        }

        if (TryComp<BuckleComponent>(patient, out var buckle) && buckle.BuckledTo != null)
            _buckle.Unbuckle((patient, buckle), null);
        if (TryComp<PullableComponent>(patient, out var pullable) && pullable.BeingPulled)
            _pulling.TryStopPull(patient, pullable);

        _transform.SetCoordinates(patient, Transform(autodoc).Coordinates);
        _buckle.TryBuckle(patient, null, autodoc, popup: false);
        if (!_autodoc.TryStartTreatment(autodoc, patient, null, response.Coverage))
            _popup.PopupEntity(() => Loc.GetString("nc-trauma-npc-unpaid"), patient, patient, PopupType.MediumCaution);

        Finish(response, settings, now, "nc-trauma-npc-evacuated");
    }

    private bool TryStartFieldTreatment(Response response, NCTraumaResponsePrototype settings, TimeSpan now)
    {
        if (!_prototypes.TryIndex(settings.FieldPrices, out var pricesPrototype) ||
            !pricesPrototype.TryGetComponent<NCAutodocComponent>(out var prices, _factory))
        {
            return false;
        }

        var patient = response.Patient;
        if (!_autodoc.TryPayFieldTreatment(patient, prices, response.Coverage, out var duration))
        {
            if (_autodoc.BuildPlan(prices, patient).Status == NCAutodocPatientStatus.Treatable)
                _popup.PopupEntity(() => Loc.GetString("nc-trauma-npc-field-unpaid"), patient, patient, PopupType.MediumCaution);
            return false;
        }

        _popup.PopupEntity(() => Loc.GetString("nc-trauma-npc-field-start",
            ("seconds", (int) Math.Ceiling(duration.TotalSeconds))), patient, patient, PopupType.Medium);
        response.Phase = Phase.FieldTreatment;
        response.PhaseEnds = now + duration;
        response.WorkLine = 0;
        response.NextWorkLine = now + settings.WorkLineInterval;
        return true;
    }

    /// <summary>The crew boards, the AV takes off and the call is closed.</summary>
    private void Finish(Response response, NCTraumaResponsePrototype settings, TimeSpan now, LocId reason)
    {
        foreach (var member in response.Crew)
        {
            if (!TerminatingOrDeleted(member) && !_mobState.IsIncapacitated(member))
                QueueDel(member);
        }

        response.Crew.Clear();
        if (response.Incident.Status != NCDispatchStatus.Closed)
            _dispatch.CloseIncident(response.Incident, reason);

        if (response.Dropship is { } dropship && TryComp<NCTraumaDropshipComponent>(dropship, out var visuals))
        {
            visuals.Departing = now;
            Dirty(dropship, visuals);
            _audio.PlayPvs(visuals.DepartSound, dropship);
        }

        response.Phase = Phase.Departing;
        response.PhaseEnds = now + settings.DepartTime;
    }

    /// <summary>
    /// The nearest walkable floor tile within <paramref name="radius"/> of <paramref name="center"/> and no closer
    /// than <paramref name="minimum"/>; with
    /// <paramref name="openSky"/> only one with no floor on the level above, where an AV can come down.
    /// </summary>
    private EntityCoordinates? FindTile(MapCoordinates center, int radius, bool openSky, int minimum = 0)
    {
        var mapUid = _map.GetMapOrInvalid(center.MapId);
        if (!mapUid.IsValid())
            return null;

        for (var ring = Math.Max(0, minimum); ring <= radius; ring++)
        {
            for (var dx = -ring; dx <= ring; dx++)
            {
                for (var dy = -ring; dy <= ring; dy++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != ring)
                        continue;

                    var world = center.Position + new Vector2(dx, dy);
                    if (!_map.TryFindGridAt(mapUid, world, out var gridUid, out var grid) ||
                        !_map.TryGetTileRef(gridUid, grid, world, out var tile) ||
                        tile.Tile.IsEmpty ||
                        _turf.IsTileBlocked(gridUid, tile.GridIndices, CollisionGroup.Impassable, grid))
                    {
                        continue;
                    }

                    if (openSky && HasComp<NCZMapComponent>(mapUid) &&
                        _zLevels.HasTileAbove(world, (mapUid, (NCZMapComponent?) null)))
                    {
                        continue;
                    }

                    return _map.GridTileToLocal(gridUid, grid, tile.GridIndices);
                }
            }
        }

        return null;
    }
}
