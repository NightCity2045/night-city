// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Shared._NC.Fixers;
using Robust.Shared.Prototypes;

namespace Content.Server._NC.Fixers;

/// <summary>
/// Break-ins (<see cref="NCHeistSettings"/>): the Diggers cut a wall, the vault network can be hacked from
/// halfway through to silence the alarm and aim the camera, the alarm sounds after the breach and a corporate
/// squad storms in a few minutes later. The vault terminal only gives the footage once the witness is in frame.
/// </summary>
public sealed partial class NCFixerMissionSystem
{
    private sealed class HeistState
    {
        public EntityUid? Breach;
        public TimeSpan HackOpensAt;
        public TimeSpan BreachDoneAt;
        public bool Breached;
        public bool Silenced;
        public bool Steered;
        public TimeSpan? AlarmAt;
        public TimeSpan? SquadAt;
        public bool SquadIn;
        public int Milestone;
        public EntityUid? Witness;
    }

    /// <summary>Sets up the break-in: the wall to cut at the objective, the terminal behind it at a prop marker.</summary>
    private bool TryStartHeist(ActiveMission active, NCFixerMissionPrototype mission, NCHeistSettings heist, EntProtoId terminal)
    {
        if (PickMarker(NCMissionMarkerKind.Objective, mission.Owner, null) is not { } objective)
            return false;

        active.Objective = objective;
        var now = _timing.CurTime;
        var state = new HeistState
        {
            Breach = SpawnMissionEntity(active, heist.Breach, Transform(objective).Coordinates),
            BreachDoneAt = now + heist.BreachTime,
            HackOpensAt = now + heist.BreachTime * Math.Clamp(heist.HackOpensAt, 0f, 1f),
        };
        active.Heist = state;

        var inside = FindProps(mission, objective);
        var at = inside.Count > 0
            ? Transform(inside[0]).Coordinates
            : Transform(objective).Coordinates.Offset(new System.Numerics.Vector2(0f, 2f));
        active.Terminal = SpawnMissionEntity(active, terminal, at);
        EnsureComp<NCMissionTerminalComponent>(active.Terminal.Value);
        return true;
    }

    private void UpdateHeist(ActiveMission active, NCFixerMissionPrototype mission, TimeSpan now)
    {
        if (active.Heist is not { } state || mission.Heist is not { } heist)
            return;

        if (!state.Breached)
        {
            // Progress calls as the cutting goes on, so the crew knows when the network is in reach.
            var total = Math.Max(1, heist.BreachTime.TotalSeconds);
            var share = 1 - Math.Max(0, (state.BreachDoneAt - now).TotalSeconds) / total;
            if (state.Milestone == 0 && now >= state.HackOpensAt)
            {
                state.Milestone = 1;
                Notify(active, () => Loc.GetString("nc-heist-network-open"));
            }
            else if (state.Milestone == 1 && share >= 0.75)
            {
                state.Milestone = 2;
                Notify(active, () => Loc.GetString("nc-heist-breach-almost"));
            }

            if (now < state.BreachDoneAt)
                return;

            Breach(active, mission, heist, state, now);
            return;
        }

        if (state.AlarmAt is { } alarm && now >= alarm)
        {
            state.AlarmAt = null;
            var delay = heist.SquadDelayMin + (heist.SquadDelayMax - heist.SquadDelayMin) * _random.NextDouble();
            state.SquadAt = now + delay;
            Notify(active, () => Loc.GetString("nc-heist-alarm", ("minutes", Math.Max(1, (int) Math.Round(delay.TotalMinutes)))));
        }

        if (state.SquadAt is { } squad && now >= squad && !state.SquadIn && active.Objective is { } place)
        {
            state.SquadIn = true;
            Notify(active, () => Loc.GetString("nc-heist-squad"));
            SpawnEncounter(active, heist.Squad, place, place);
        }
    }

    /// <summary>The wall is down: the looters climb in, and unless the network was silenced the alarm starts.</summary>
    private void Breach(ActiveMission active, NCFixerMissionPrototype mission, NCHeistSettings heist, HeistState state, TimeSpan now)
    {
        state.Breached = true;
        if (state.Breach is { } wall && !TerminatingOrDeleted(wall))
        {
            Spawn("NCHazardRubble", Transform(wall).Coordinates);
            QueueDel(wall);
        }

        if (active.Objective is { } objective)
        {
            var inside = FindProps(mission, objective);
            for (var i = 0; i < heist.Inside.Count; i++)
            {
                var at = inside.Count > 0
                    ? Transform(inside[(i + 1) % inside.Count]).Coordinates
                    : Transform(objective).Coordinates.Offset(new System.Numerics.Vector2(_random.NextFloat(-2f, 2f), 2f));
                var spawned = SpawnMissionEntity(active, heist.Inside[i], at);
                if (heist.Witness is { } witness && heist.Inside[i] == witness)
                    state.Witness = spawned;
            }
        }

        Notify(active, () => Loc.GetString(state.Silenced ? "nc-heist-breached-silent" : "nc-heist-breached"));
        if (!state.Silenced)
            state.AlarmAt = now + heist.AlarmDelay;
    }

    private List<EntityUid> FindProps(NCFixerMissionPrototype mission, EntityUid objective)
    {
        var markers = new List<EntityUid>();
        var query = EntityQueryEnumerator<NCMissionMarkerComponent>();
        while (query.MoveNext(out var uid, out var marker))
        {
            if (marker.Kind == NCMissionMarkerKind.Prop &&
                (mission.Owner == null || marker.Owner == mission.Owner) &&
                _guards.IsNearby(objective, uid))
            {
                markers.Add(uid);
            }
        }

        markers.Sort((a, b) => a.Id.CompareTo(b.Id));
        return markers;
    }

    /// <summary>Whether the vault terminal can be worked on now, and why not.</summary>
    private bool CanHackHeist(ActiveMission active, EntityUid user, EntityUid terminal)
    {
        if (active.Heist is not { } state || state.Breached || _timing.CurTime >= state.HackOpensAt)
            return true;

        _popup.PopupEntity(() => Loc.GetString("nc-heist-network-closed"), terminal, user);
        return false;
    }

    /// <summary>
    /// A hack before the wall is down silences the alarm and steers the camera; after it, the footage only
    /// counts with the witness in frame. Returns true when the shard should come out now.
    /// </summary>
    private bool TryFinishHeistHack(ActiveMission active, NCFixerMissionPrototype mission, EntityUid terminal, EntityUid user)
    {
        if (active.Heist is not { } state || mission.Heist is not { } heist)
            return true;

        if (!state.Breached)
        {
            if (state.Steered)
                return false;

            state.Silenced = true;
            state.Steered = true;
            Notify(active, () => Loc.GetString("nc-heist-silenced"));
            return false;
        }

        if (state.Steered || heist.Witness == null)
            return true;

        if (state.Witness is { } witness && !TerminatingOrDeleted(witness) &&
            _transform.InRange(Transform(witness).Coordinates, Transform(terminal).Coordinates, heist.WitnessRange))
        {
            return true;
        }

        _popup.PopupEntity(() => Loc.GetString("nc-heist-no-witness"), terminal, user);
        return false;
    }
}
