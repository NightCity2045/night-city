// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Linq;
using Content.Server._NC.City.Atlas;
using Content.Shared._NC.City.Map;
using Content.Shared._NC.Coordinates;
using Content.Shared._NC.Coordinates.Systems;
using Content.Shared._NC.Forensics;
using Content.Shared._NC.Skill; // NC
using Content.Shared._NC.Vehicle.Components;
using Content.Shared.DoAfter;
using Content.Shared.Examine;
using Content.Shared.Interaction;
using Content.Shared.Interaction.Events;
using Content.Shared.Mobs.Components;
using Content.Shared.Popups;
using Robust.Shared.Containers;
using Robust.Shared.Random;

namespace Content.Server._NC.Forensics;

/// <summary>Marks a person or vehicle that has trackers hidden on it, so a forensic scan can notice them.</summary>
[RegisterComponent]
public sealed partial class NCGpsTrackerHostComponent : Component;

/// <summary>
/// GPS trackers: planted quietly on a person or a vehicle, read on paired receivers and, for police trackers, on
/// the NCPD monitoring console; found by a bug sweeper or noticed by a forensic scan. The same kit works for the
/// police and against them.
/// </summary>
public sealed partial class NCGpsTrackerSystem : EntitySystem
{
    public const string HostContainer = "nc-gps-trackers";

    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private Content.Server._NC.Skill.NCSkillSystem _skills = default!; // NC
    [Dependency] private SharedContainerSystem _containers = default!;
    [Dependency] private SharedDoAfterSystem _doAfter = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private NCMapCoordinatesSystem _mapCoordinates = default!;
    [Dependency] private NCCityAtlasSystem _atlas = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<NCGpsTrackerComponent, MapInitEvent>(OnTrackerInit);
        SubscribeLocalEvent<NCGpsTrackerComponent, AfterInteractEvent>(OnTrackerAfterInteract);
        SubscribeLocalEvent<NCGpsTrackerComponent, NCGpsTrackerPlantDoAfterEvent>(OnPlanted);
        SubscribeLocalEvent<NCGpsTrackerComponent, ExaminedEvent>(OnTrackerExamined);
        SubscribeLocalEvent<NCGpsReceiverComponent, ExaminedEvent>(OnReceiverExamined);
        SubscribeLocalEvent<NCBugSweeperComponent, AfterInteractEvent>(OnSweeperAfterInteract);
        SubscribeLocalEvent<NCBugSweeperComponent, UseInHandEvent>(OnSweeperUseInHand);
        SubscribeLocalEvent<NCBugSweeperComponent, NCBugSweepDoAfterEvent>(OnSwept);
        SubscribeLocalEvent<NCGpsTrackerHostComponent, NCForensicFindingsEvent>(OnHostScanned);
    }

    private void OnTrackerInit(Entity<NCGpsTrackerComponent> ent, ref MapInitEvent args)
    {
        if (string.IsNullOrEmpty(ent.Comp.Code))
            ent.Comp.Code = _random.Next(1000, 10000).ToString();
    }

    #region Planting and pairing

    private void OnTrackerAfterInteract(Entity<NCGpsTrackerComponent> ent, ref AfterInteractEvent args)
    {
        if (args.Handled || !args.CanReach || args.Target is not { } target)
            return;

        if (TryComp<NCGpsReceiverComponent>(target, out var receiver))
        {
            args.Handled = true;
            TryPair((target, receiver), ent, args.User);
            return;
        }

        if (!CanCarryTracker(target))
            return;

        args.Handled = true;
        // NC: planting a tracker is surveillance work.
        if (!_skills.TryUse(NCLawSkills.Surveillance, ent, args.User))
            return;

        // Quiet: nobody but the one planting it is told.
        _doAfter.TryStartDoAfter(new DoAfterArgs(EntityManager, args.User, ent.Comp.PlantTime,
            new NCGpsTrackerPlantDoAfterEvent(), ent, target, ent)
        {
            BreakOnMove = true,
            BreakOnDamage = true,
            NeedHand = true,
            Hidden = true,
        });
    }

    /// <summary>People and vehicles can carry a tracker.</summary>
    public bool CanCarryTracker(EntityUid target) =>
        HasComp<MobStateComponent>(target) || HasComp<NCVehicleComponent>(target);

    private void OnPlanted(Entity<NCGpsTrackerComponent> ent, ref NCGpsTrackerPlantDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled || args.Target is not { } target)
            return;

        args.Handled = true;
        TryPlant(ent, target, args.User);
    }

    /// <summary>Whether a GPS tracker is hidden on this person or vehicle.</summary>
    public bool HasTracker(EntityUid host)
    {
        return _containers.TryGetContainer(host, HostContainer, out var container) &&
               container.ContainedEntities.Count > 0;
    }

    /// <summary>Hides the tracker on a person or vehicle. False when it cannot carry one.</summary>
    public bool TryPlant(Entity<NCGpsTrackerComponent> tracker, EntityUid host, EntityUid? user = null)
    {
        if (!CanCarryTracker(host))
            return false;

        var container = _containers.EnsureContainer<Container>(host, HostContainer);
        if (!_containers.Insert(tracker.Owner, container))
            return false;

        tracker.Comp.Host = host;
        EnsureComp<NCGpsTrackerHostComponent>(host);
        if (user != null)
            _popup.PopupEntity(() => Loc.GetString("nc-gps-tracker-planted"), host, user.Value);
        return true;
    }

    private bool TryPair(Entity<NCGpsReceiverComponent> receiver, Entity<NCGpsTrackerComponent> tracker, EntityUid user)
    {
        receiver.Comp.Trackers.RemoveAll(uid => TerminatingOrDeleted(uid));
        if (receiver.Comp.Trackers.Contains(tracker.Owner))
        {
            _popup.PopupEntity(() => Loc.GetString("nc-gps-receiver-already"), receiver, user);
            return false;
        }

        if (receiver.Comp.Trackers.Count >= receiver.Comp.MaximumTrackers)
        {
            _popup.PopupEntity(() => Loc.GetString("nc-gps-receiver-full"), receiver, user);
            return false;
        }

        receiver.Comp.Trackers.Add(tracker.Owner);
        _popup.PopupEntity(() => Loc.GetString("nc-gps-receiver-paired", ("code", tracker.Comp.Code)), receiver, user);
        return true;
    }

    #endregion

    #region Reading

    private void OnTrackerExamined(Entity<NCGpsTrackerComponent> ent, ref ExaminedEvent args)
    {
        if (args.IsInDetailsRange)
            args.PushMarkup(Loc.GetString("nc-gps-tracker-examine", ("code", ent.Comp.Code)));
    }

    private void OnReceiverExamined(Entity<NCGpsReceiverComponent> ent, ref ExaminedEvent args)
    {
        if (!args.IsInDetailsRange)
            return;

        ent.Comp.Trackers.RemoveAll(uid => TerminatingOrDeleted(uid));
        if (ent.Comp.Trackers.Count == 0)
        {
            args.PushMarkup(Loc.GetString("nc-gps-receiver-empty"));
            return;
        }

        foreach (var uid in ent.Comp.Trackers)
        {
            if (!TryComp<NCGpsTrackerComponent>(uid, out var tracker))
                continue;

            args.PushMarkup(Loc.GetString("nc-gps-receiver-line", ("code", tracker.Code), ("place", Where(uid))));
        }
    }

    /// <summary>Where a tracker is, as the city atlas names it.</summary>
    public string Where(EntityUid tracker)
    {
        if (!_mapCoordinates.TryGetCoordinates(tracker, out var coordinates))
            return Loc.GetString("nc-gps-receiver-no-signal");

        _atlas.GetLocation(tracker, out var district, out var building);
        return Loc.GetString("nc-gps-receiver-place",
            ("district", district ?? Loc.GetString("nc-gps-receiver-unknown")),
            ("building", building ?? Loc.GetString("nc-gps-receiver-street")),
            ("floor", coordinates.Z));
    }

    /// <summary>Police trackers on this city network, as contacts for the NCPD monitoring console.</summary>
    public void AddPoliceContacts(NCZNetworkId network, List<NCCityMapContact> contacts)
    {
        var query = EntityQueryEnumerator<NCGpsTrackerComponent>();
        while (query.MoveNext(out var uid, out var tracker))
        {
            if (!tracker.Police || tracker.Host == null ||
                !_mapCoordinates.TryGetCoordinates(uid, out var at) || at.NetworkId != network)
            {
                continue;
            }

            contacts.Add(new NCCityMapContact(
                GetNetEntity(uid).Id,
                Loc.GetString("nc-gps-tracker-contact", ("code", tracker.Code)),
                Name(tracker.Host.Value),
                at.NetworkId.ToString(),
                at.Z,
                at.Position));
        }
    }

    #endregion

    #region Sweeping

    private void OnSweeperAfterInteract(Entity<NCBugSweeperComponent> ent, ref AfterInteractEvent args)
    {
        if (args.Handled || !args.CanReach || args.Target is not { } target || !CanCarryTracker(target))
            return;

        args.Handled = true;
        StartSweep(ent, args.User, target);
    }

    private void OnSweeperUseInHand(Entity<NCBugSweeperComponent> ent, ref UseInHandEvent args)
    {
        if (args.Handled)
            return;

        args.Handled = true;
        StartSweep(ent, args.User, args.User);
    }

    private void StartSweep(Entity<NCBugSweeperComponent> sweeper, EntityUid user, EntityUid target)
    {
        // NC: sweeping for bugs is surveillance work.
        if (!_skills.TryUse(NCLawSkills.Surveillance, sweeper, user))
            return;

        _popup.PopupEntity(() => Loc.GetString("nc-bug-sweeper-user-start"), target, user);
        // The person being swept feels it; sweeping yourself needs no second line.
        if (target != user)
            _popup.PopupEntity(() => Loc.GetString("nc-bug-sweeper-start"), target, target);
        _doAfter.TryStartDoAfter(new DoAfterArgs(EntityManager, user, sweeper.Comp.SweepTime,
            new NCBugSweepDoAfterEvent(), sweeper, target, sweeper)
        {
            BreakOnMove = true,
            NeedHand = true,
        });
    }

    private void OnSwept(Entity<NCBugSweeperComponent> ent, ref NCBugSweepDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled || args.Target is not { } target)
            return;

        args.Handled = true;
        var found = Sweep(target);
        _popup.PopupEntity(found == 0
            ? Loc.GetString("nc-bug-sweeper-clean")
            : Loc.GetString("nc-bug-sweeper-found", ("count", found)), target, args.User);
    }

    /// <summary>Pulls every tracker off a person or vehicle and drops it at their feet. Returns how many.</summary>
    public int Sweep(EntityUid host)
    {
        if (!_containers.TryGetContainer(host, HostContainer, out var container))
            return 0;

        var trackers = container.ContainedEntities.ToList();
        foreach (var uid in trackers)
        {
            _containers.Remove(uid, container);
            if (TryComp<NCGpsTrackerComponent>(uid, out var tracker))
                tracker.Host = null;
        }

        RemComp<NCGpsTrackerHostComponent>(host);
        return trackers.Count;
    }

    private void OnHostScanned(Entity<NCGpsTrackerHostComponent> ent, ref NCForensicFindingsEvent args)
    {
        if (_containers.TryGetContainer(ent, HostContainer, out var container) && container.ContainedEntities.Count > 0)
            args.Lines.Add(Loc.GetString("nc-gps-tracker-found-on-scan", ("count", container.ContainedEntities.Count)));
    }

    #endregion
}
