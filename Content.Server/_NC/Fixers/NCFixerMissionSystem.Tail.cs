// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Linq;
using Content.Server._NC.Forensics;
using Content.Server.Examine;
using Content.Server.NPC;
using Content.Server.NPC.HTN;
using Content.Shared._NC.Fixers;
using Content.Shared.Mind;
using Robust.Shared.Map;

namespace Content.Server._NC.Fixers;

/// <summary>
/// Tails: the subject waits at the objective until the crew turns up, lingers a while, then walks a few stops of
/// the owner's ground to a hideout of the destination owner, lingering at each. The crew has to get a GPS tracker
/// onto them on the way and stay out of their face: someone of the crew close by and in plain sight for too long
/// is spotted, and the job fails. Reaching the hideout with a tracker on them finishes the job and names the
/// place; without one the trail is lost.
/// </summary>
public sealed partial class NCFixerMissionSystem
{
    private const float TailNoticeRange = 12f;
    private const float TailStopRange = 1.5f;
    private static readonly TimeSpan TailLegTimeout = TimeSpan.FromMinutes(2.5);

    [Dependency] private ExamineSystem _examine = default!;
    [Dependency] private NCGpsTrackerSystem _trackers = default!;

    private sealed class TailState
    {
        /// <summary>The stop the subject heads for next, as an index into the route.</summary>
        public int Next;

        /// <summary>On the way to the next stop, rather than lingering.</summary>
        public bool Walking;

        /// <summary>When the subject sets off again; null until the crew first shows up.</summary>
        public TimeSpan? MoveAt;

        public TimeSpan LegStarted;

        /// <summary>Seconds of being watched up close; at the spot time the subject makes the tail.</summary>
        public float Suspicion;
    }

    private bool TryStartTail(ActiveMission active, NCFixerMissionPrototype mission)
    {
        if (mission.Item is not { } subject || mission.TailDestination is not { } destination ||
            PickMarker(NCMissionMarkerKind.Objective, mission.Owner, null) is not { } start ||
            PickMarker(NCMissionMarkerKind.Objective, destination, start) is not { } hideout)
        {
            return false;
        }

        active.Objective = start;
        var stops = new List<EntityUid>();
        var query = EntityQueryEnumerator<NCMissionMarkerComponent>();
        while (query.MoveNext(out var uid, out var marker))
        {
            if (marker.Kind == NCMissionMarkerKind.Objective && marker.Owner == mission.Owner &&
                uid != start && uid != hideout)
            {
                stops.Add(uid);
            }
        }

        _random.Shuffle(stops);
        // Recon points count every place on the route, the hideout included.
        active.ReconTargets.AddRange(stops.Take(Math.Max(0, mission.ReconPoints - 1)));
        active.ReconTargets.Add(hideout);
        active.Target = SpawnMissionEntity(active, subject, Transform(start).Coordinates);
        active.Tail = new TailState();
        return true;
    }

    private void CheckTail(ActiveMission active, NCFixerMissionPrototype mission, TimeSpan now)
    {
        var name = Loc.GetString(mission.Name);
        if (active.Tail is not { } tail || active.Target is not { } subject ||
            TerminatingOrDeleted(subject) || _mobState.IsIncapacitated(subject))
        {
            Fail(active, mission, Loc.GetString("nc-fixer-mission-target-killed", ("mission", name)));
            return;
        }

        if (Watched(active, subject, mission.TailSpotRange))
            tail.Suspicion += (float) CheckInterval.TotalSeconds;
        else
            tail.Suspicion = Math.Max(0f, tail.Suspicion - 0.5f * (float) CheckInterval.TotalSeconds);

        if (tail.Suspicion >= mission.TailSpotTime.TotalSeconds)
        {
            Walk(subject, null);
            Fail(active, mission, Loc.GetString("nc-fixer-tail-spotted", ("mission", name), ("subject", Name(subject))));
            return;
        }

        // Waiting at the start until the crew is around.
        if (tail.MoveAt is not { } moveAt)
        {
            if (CrewNear(active, subject, TailNoticeRange))
                tail.MoveAt = now + mission.TailLinger;
            return;
        }

        var stop = active.ReconTargets[tail.Next];
        if (!tail.Walking)
        {
            if (now < moveAt)
                return;

            tail.Walking = true;
            tail.LegStarted = now;
            if (!TerminatingOrDeleted(stop))
                Walk(subject, Transform(stop).Coordinates);
            return;
        }

        var arrived = !TerminatingOrDeleted(stop) &&
                      _transform.InRange(Transform(subject).Coordinates, Transform(stop).Coordinates, TailStopRange);
        if (!arrived && now - tail.LegStarted >= TailLegTimeout)
        {
            // Stuck on the way: the subject turns up at the stop anyway.
            if (!TerminatingOrDeleted(stop))
                _transform.SetCoordinates(subject, Transform(stop).Coordinates);
            arrived = true;
        }

        if (!arrived)
            return;

        Walk(subject, null);
        tail.Walking = false;
        active.ReconVisited.Add(stop);
        if (tail.Next < active.ReconTargets.Count - 1)
        {
            tail.Next++;
            tail.MoveAt = now + mission.TailLinger;
            return;
        }

        if (!_trackers.HasTracker(subject))
        {
            Fail(active, mission, Loc.GetString("nc-fixer-tail-lost", ("mission", name), ("subject", Name(subject))));
            return;
        }

        Notify(active, () => Loc.GetString("nc-fixer-tail-hideout", ("subject", Name(subject)),
            ("place", _trackers.Where(subject))));
        Complete(active, mission);
    }

    /// <summary>Someone of the crew close to the subject and in its plain view.</summary>
    private bool Watched(ActiveMission active, EntityUid subject, float range)
    {
        foreach (var mind in Minds(active))
        {
            if (CompOrNull<MindComponent>(mind)?.OwnedEntity is { } body &&
                _examine.InRangeUnOccluded(subject, body, range))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Sends the subject walking to a place, or stops it where it stands.</summary>
    private void Walk(EntityUid subject, EntityCoordinates? to)
    {
        if (!TryComp<HTNComponent>(subject, out var htn))
            return;

        if (to is { } target)
            _npc.SetBlackboard(subject, NPCBlackboard.FollowTarget, target, htn);
        else
            htn.Blackboard.Remove<EntityCoordinates>(NPCBlackboard.FollowTarget);
    }
}
