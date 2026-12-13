// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Linq;
using System.Numerics;
using Content.Server.Examine;
using Content.Server.NPC;
using Content.Server.NPC.HTN;
using Content.Server.NPC.Systems;
using Content.Shared._NC.Dispatch;
using Content.Shared._NC.Police;
using Content.Shared._NC.ZLevels.Core.Components;
using Content.Shared._NC.ZLevels.Core.EntitySystems;
using Content.Shared.Alert;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Maps;
using Content.Shared.NPC.Systems;
using Content.Shared.Physics;
using Content.Shared.Popups;
using Content.Shared.Weapons.Ranged.Components;
using Robust.Server.Audio;
using Robust.Shared.Map;
using Robust.Shared.Random;

namespace Content.Server._NC.Police.Npc;

/// <summary>The squads sent after wanted characters.</summary>
public sealed partial class NCPoliceNpcSystem
{
    private const string FollowCloseRangeKey = "FollowCloseRange";
    private const string FollowRangeKey = "FollowRange";

    /// <summary>A squad gets close enough to cuff from this far.</summary>
    private const float ArrestReach = 1.6f;

    /// <summary>A wanted character this close to a squad at work is handled by it, not by a new squad.</summary>
    private const float JoinRange = 24f;

    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private AlertsSystem _alerts = default!;
    [Dependency] private AudioSystem _audio = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private TurfSystem _turf = default!;
    [Dependency] private ExamineSystem _examine = default!;
    [Dependency] private NCSharedZLevelsSystem _zLevels = default!;
    [Dependency] private NPCSystem _npc = default!;
    [Dependency] private NpcFactionSystem _factions = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedPopupSystem _popup = default!;

    private sealed class Squad
    {
        public required int Level;
        public readonly List<EntityUid> Officers = new();

        /// <summary>The wanted characters (by profile) this squad is after: one squad handles everyone close together.</summary>
        public readonly HashSet<int> Members = new();
        public EntityUid? Dropship;
        public TimeSpan LastSpotted;
        public TimeSpan? WarnedAt;
        public bool Engaged;
    }

    /// <summary>Officers and AVs on their way out, with when they vanish.</summary>
    private readonly List<(EntityUid Uid, TimeSpan At)> _leaving = new();

    private void UpdateResponse(Wanted wanted, NCPoliceResponsePrototype settings, TimeSpan now, bool covered)
    {
        var level = settings.Levels[Math.Clamp(wanted.Level, 1, settings.Levels.Count) - 1];
        var body = wanted.Body;

        if (wanted.Squad is not { } squad)
        {
            // The police does not chase into the districts it leaves alone.
            if (!covered)
                return;

            // A squad already at work nearby takes this one on as well: no second AV for two people standing together.
            if (FindSquadNear(wanted) is { } nearby)
            {
                nearby.Members.Add(wanted.Profile);
                wanted.Squad = nearby;
                return;
            }

            if (!ShouldDispatch(wanted, settings, level, now))
                return;

            wanted.Squad = Deploy(wanted, settings, level, now);
            wanted.Squad.Members.Add(wanted.Profile);
            return;
        }

        squad.Officers.RemoveAll(officer => TerminatingOrDeleted(officer));
        if (!squad.Officers.Any(CanAct))
        {
            // The squad is down: the next one comes after the usual delay.
            squad.Members.Remove(wanted.Profile);
            wanted.Squad = null;
            wanted.RaisedAt = now;
            return;
        }

        if (!covered)
        {
            // Only when nobody else is left for it to hunt.
            squad.Members.Remove(wanted.Profile);
            if (squad.Members.Count == 0)
            {
                SquadSay(squad, "nc-police-bark-perimeter");
                Dismiss(squad);
            }

            wanted.Squad = null;
            return;
        }

        // A higher level brings the heavier squad along.
        if (wanted.Level > squad.Level)
        {
            var reinforcement = Deploy(wanted, settings, level, now);
            squad.Officers.AddRange(reinforcement.Officers);
            squad.Dropship ??= reinforcement.Dropship;
            squad.Level = wanted.Level;
        }

        var seen = squad.Officers.Any(officer => CanAct(officer) &&
                                                  _examine.InRangeUnOccluded(officer, body, settings.SightRange));
        if (seen)
        {
            wanted.LastSeen = now;
            squad.LastSpotted = now;
        }
        else if (now - squad.LastSpotted > settings.SearchTime)
        {
            squad.Members.Remove(wanted.Profile);
            if (squad.Members.Count == 0)
            {
                SquadSay(squad, "nc-police-bark-lost");
                Dismiss(squad);
            }

            wanted.Squad = null;
            return;
        }

        // The first of its targets steers the squad, so the members do not pull the officers every which way.
        if (squad.Members.Min() == wanted.Profile)
            FollowNearest(squad);

        // A suspect who is down or cuffed is taken in.
        if (_mobState.IsIncapacitated(body) || IsCuffed(body))
        {
            StandDown(squad, body);
            if (squad.Officers.FirstOrDefault(officer => CanAct(officer) && InReach(officer, body)) is { Valid: true } cop)
                Arrest(wanted, settings, level, cop);
            return;
        }

        if (!seen)
            return;

        if (level.Lethal || squad.Engaged)
        {
            Engage(squad, body);
            return;
        }

        if (IsArmed(body))
        {
            if (squad.WarnedAt is not { } warned)
            {
                squad.WarnedAt = now;
                SquadSay(squad, "nc-police-bark-drop-it");
            }
            else if (now - warned >= settings.WarningTime)
            {
                SquadSay(squad, "nc-police-bark-open-fire");
                Engage(squad, body);
            }

            return;
        }

        squad.WarnedAt = null;
        if (squad.Officers.FirstOrDefault(officer => CanAct(officer) && InReach(officer, body)) is { Valid: true } arresting)
            Arrest(wanted, settings, level, arresting);
        else
            SquadSay(squad, "nc-police-bark-freeze", once: true);
    }

    /// <summary>
    /// Whether the NPC police moves now: at once when no NCPD player is on shift (after the level's travel time), or
    /// once a call to the officers on shift went untaken past the takeover delay.
    /// </summary>
    private bool ShouldDispatch(Wanted wanted, NCPoliceResponsePrototype settings, NCPoliceResponseLevel level,
        TimeSpan now)
    {
        if (wanted.Incident is { } incident)
        {
            if (incident.Status != NCDispatchStatus.Open && incident.Status != NCDispatchStatus.Closed &&
                incident.Responder != null)
            {
                return false;
            }

            return now - wanted.RaisedAt >= settings.TakeoverDelay;
        }

        return now - wanted.RaisedAt >= level.Delay;
    }

    /// <summary>A squad at work with an officer on its feet close to the character.</summary>
    private Squad? FindSquadNear(Wanted wanted)
    {
        var body = _transform.GetMapCoordinates(wanted.Body);
        foreach (var other in _wanted.Values)
        {
            if (other == wanted || other.Squad is not { } squad)
                continue;

            foreach (var officer in squad.Officers)
            {
                if (!CanAct(officer))
                    continue;

                var at = _transform.GetMapCoordinates(officer);
                if (at.MapId == body.MapId && (at.Position - body.Position).Length() <= JoinRange)
                    return squad;
            }
        }

        return null;
    }

    /// <summary>Each officer walks to the nearest of the squad's targets.</summary>
    private void FollowNearest(Squad squad)
    {
        var targets = new List<EntityUid>();
        foreach (var profile in squad.Members)
        {
            if (_wanted.TryGetValue(profile, out var target) && !TerminatingOrDeleted(target.Body))
                targets.Add(target.Body);
        }

        foreach (var officer in squad.Officers)
        {
            if (!CanAct(officer))
                continue;

            var from = _transform.GetMapCoordinates(officer);
            EntityUid? nearest = null;
            var best = float.MaxValue;
            foreach (var target in targets)
            {
                var at = _transform.GetMapCoordinates(target);
                var distance = at.MapId == from.MapId ? (at.Position - from.Position).LengthSquared() : float.MaxValue - 1f;
                if (distance < best)
                {
                    best = distance;
                    nearest = target;
                }
            }

            if (nearest is { } chosen)
                SetFollowTarget(officer, new EntityCoordinates(chosen, Vector2.Zero));
        }
    }

    private Squad Deploy(Wanted wanted, NCPoliceResponsePrototype settings, NCPoliceResponseLevel level, TimeSpan now)
    {
        var squad = new Squad { Level = wanted.Level, LastSpotted = now };
        var center = _transform.GetMapCoordinates(wanted.Body);
        EntityCoordinates? exit = null;

        if (level.Dropship is { } dropshipId &&
            FindTile(center, 5, 14, openSky: true, hiddenFrom: null) is { } landing)
        {
            var dropship = Spawn(dropshipId, landing);
            _transform.SetLocalRotation(dropship, _random.NextAngle());
            if (TryComp<NCTraumaDropshipComponent>(dropship, out var visuals))
            {
                visuals.Landed = now;
                Dirty(dropship, visuals);
                _audio.PlayPvs(visuals.LandSound, dropship);
            }

            squad.Dropship = dropship;
            exit = landing;
        }

        // On foot they come round a corner the suspect cannot see.
        exit ??= FindTile(center, 8, 16, openSky: false, hiddenFrom: wanted.Body) ??
                 FindTile(center, 6, 16, openSky: false, hiddenFrom: null) ??
                 Transform(wanted.Body).Coordinates;

        foreach (var mob in level.Squad)
        {
            var officer = Spawn(mob, exit.Value);
            EnsureComp<NCPoliceOfficerComponent>(officer).Suspect = wanted.Profile;
            // Officers close in to arm's length, where they can cuff, instead of keeping the usual following distance.
            if (TryComp<HTNComponent>(officer, out var htn))
            {
                _npc.SetBlackboard(officer, FollowCloseRangeKey, 1f, htn);
                _npc.SetBlackboard(officer, FollowRangeKey, 1.4f, htn);
            }

            squad.Officers.Add(officer);
            SetFollowTarget(officer, new EntityCoordinates(wanted.Body, Vector2.Zero));
        }

        _popup.PopupEntity(() => Loc.GetString("nc-police-squad-arrived", ("level", wanted.Level)), wanted.Body, wanted.Body,
            PopupType.LargeCaution);
        return squad;
    }

    private void Engage(Squad squad, EntityUid body)
    {
        squad.Engaged = true;
        foreach (var officer in squad.Officers)
        {
            if (!TerminatingOrDeleted(officer))
                _factions.AggroEntity(officer, body);
        }
    }

    /// <summary>The suspect is down: no more shooting.</summary>
    private void StandDown(Squad squad, EntityUid body)
    {
        foreach (var officer in squad.Officers)
        {
            if (!TerminatingOrDeleted(officer))
                _factions.DeAggroEntity(officer, body);
        }
    }

    /// <summary>The squad leaves: officers and AV vanish a few seconds later.</summary>
    private void Dismiss(Squad squad)
    {
        var now = _timing.CurTime;
        foreach (var officer in squad.Officers)
        {
            if (TerminatingOrDeleted(officer))
                continue;

            if (TryComp<HTNComponent>(officer, out var htn))
                htn.Blackboard.Remove<EntityCoordinates>(NPCBlackboard.FollowTarget);
            // Officers who fell stay where they are; the standing ones go.
            if (CanAct(officer))
                _leaving.Add((officer, now + TimeSpan.FromSeconds(8)));
        }

        if (squad.Dropship is { } dropship && TryComp<NCTraumaDropshipComponent>(dropship, out var visuals))
        {
            visuals.Departing = now;
            Dirty(dropship, visuals);
            _audio.PlayPvs(visuals.DepartSound, dropship);
            _leaving.Add((dropship, now + TimeSpan.FromSeconds(3)));
        }

        squad.Officers.Clear();
    }

    private void UpdateLeaving(TimeSpan now)
    {
        for (var i = _leaving.Count - 1; i >= 0; i--)
        {
            var (uid, at) = _leaving[i];
            if (now < at)
                continue;

            if (!TerminatingOrDeleted(uid))
                QueueDel(uid);

            _leaving.RemoveAt(i);
        }
    }

    private void SquadSay(Squad squad, LocId line, bool once = false)
    {
        if (squad.Officers.FirstOrDefault(CanAct) is not { Valid: true } speaker)
            return;

        if (once && _said.TryGetValue(speaker, out var said) && said == line)
            return;

        _said[speaker] = line;
        _popup.PopupEntity(() => Loc.GetString(line), speaker, PopupType.Medium);
    }

    private readonly Dictionary<EntityUid, LocId> _said = new();

    private bool CanAct(EntityUid officer)
    {
        return !TerminatingOrDeleted(officer) && !_mobState.IsIncapacitated(officer);
    }

    private bool InReach(EntityUid from, EntityUid to)
    {
        var a = _transform.GetMapCoordinates(from);
        var b = _transform.GetMapCoordinates(to);
        return a.MapId == b.MapId && (a.Position - b.Position).Length() <= ArrestReach;
    }

    /// <summary>A gun in hand.</summary>
    private bool IsArmed(EntityUid body)
    {
        foreach (var held in _hands.EnumerateHeld(body))
        {
            if (HasComp<GunComponent>(held))
                return true;
        }

        return false;
    }

    private void SetFollowTarget(EntityUid officer, EntityCoordinates target)
    {
        if (TryComp<HTNComponent>(officer, out var htn))
            _npc.SetBlackboard(officer, NPCBlackboard.FollowTarget, target, htn);
    }

    /// <summary>
    /// A walkable floor tile between <paramref name="minimum"/> and <paramref name="radius"/> tiles from
    /// <paramref name="center"/>: under open sky for an AV, or out of <paramref name="hiddenFrom"/>'s sight.
    /// </summary>
    private EntityCoordinates? FindTile(MapCoordinates center, int minimum, int radius, bool openSky,
        EntityUid? hiddenFrom)
    {
        var mapUid = _map.GetMapOrInvalid(center.MapId);
        if (!mapUid.IsValid())
            return null;

        for (var ring = minimum; ring <= radius; ring++)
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

                    var coordinates = _map.GridTileToLocal(gridUid, grid, tile.GridIndices);
                    if (hiddenFrom is { } watcher &&
                        _examine.InRangeUnOccluded(watcher, _transform.ToMapCoordinates(coordinates), radius + 2))
                    {
                        continue;
                    }

                    return coordinates;
                }
            }
        }

        return null;
    }
}
