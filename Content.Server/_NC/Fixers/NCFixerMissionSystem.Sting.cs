// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Numerics;
using Content.Server._NC.Fixers.Conversation;
using Content.Server.NPC;
using Content.Server.NPC.HTN;
using Content.Server.NPC.Systems;
using Content.Shared._NC.Fixers;
using Content.Shared._NC.Fixers.Conversation;
using Content.Shared.Mind;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.Server._NC.Fixers;

/// <summary>
/// Escorted recon, the sting of a con: the partner and their escort wait at the first point, fall in behind the
/// leader once the crew meets them, and every point the partner is led to raises the next moment of their
/// conversation: something they must not notice, which the crew has to talk them past. The job ends when the
/// last point is passed and nothing is left to explain; a fight, a lost talk or a dead partner fails it.
/// </summary>
public sealed partial class NCFixerMissionSystem
{
    private const float EscortMeetRange = 4f;
    private const float EscortPointRange = 3f;

    [Dependency] private NPCSystem _npc = default!;
    [Dependency] private NCConversationSystem _conversations = default!;

    private bool TryStartEscort(ActiveMission active, NCFixerMissionPrototype mission, EntProtoId partner, EntityUid taker)
    {
        if (mission.Conversation is not { } conversation || active.Objective is not { } start)
            return false;

        var uid = SpawnMissionEntity(active, partner, Transform(start).Coordinates);
        active.Target = uid;
        AddComp(uid, new NCConversationComponent { Conversation = conversation });
        var encounter = mission.Encounter is { } encounterId ? _prototypes.Index(encounterId) : null;
        _guards.MakeGuard(uid, active.Id, encounter);
        if (mission.Encounter is { } escort)
            SpawnEncounter(active, escort, start, taker);

        return true;
    }

    private void CheckEscort(ActiveMission active, NCFixerMissionPrototype mission)
    {
        if (active.Target is not { } partner || TerminatingOrDeleted(partner) || _mobState.IsIncapacitated(partner))
        {
            Fail(active, mission, Loc.GetString("nc-fixer-mission-talk-partner-lost", ("mission", Loc.GetString(mission.Name))));
            return;
        }

        if (!active.Escorting)
        {
            if (!CrewNear(active, partner, EscortMeetRange))
                return;

            active.Escorting = true;
            Follow(active, true);
            Notify(active, () => Loc.GetString("nc-fixer-escort-joined", ("partner", Name(partner))));
        }

        // A point is passed once the partner has been led to it; each one raises the next moment of the talk.
        foreach (var point in active.ReconTargets)
        {
            if (active.ReconVisited.Contains(point) || TerminatingOrDeleted(point) ||
                !_transform.InRange(Transform(partner).Coordinates, Transform(point).Coordinates, EscortPointRange))
            {
                continue;
            }

            // The previous moment has to be dealt with before the partner notices anything else.
            if (!_conversations.IsWaiting(partner))
                break;

            var index = active.ReconVisited.Count;
            active.ReconVisited.Add(point);
            Notify(active, () => Loc.GetString("nc-fixer-recon-progress",
                ("done", active.ReconVisited.Count), ("total", active.ReconTargets.Count)));
            if (index < mission.Moments.Count && _conversations.TrySetNode(partner, mission.Moments[index]))
            {
                Notify(active, () => Loc.GetString("nc-fixer-escort-moment", ("partner", Name(partner))));
                OpenTalkForCrew(active, partner);
            }

            break;
        }

        if (active.ReconVisited.Count >= active.ReconTargets.Count && _conversations.IsWaiting(partner))
        {
            Follow(active, false);
            Complete(active, mission);
        }
    }

    private bool CrewNear(ActiveMission active, EntityUid place, float range)
    {
        foreach (var mind in Minds(active))
        {
            if (CompOrNull<MindComponent>(mind)?.OwnedEntity is { } body &&
                _transform.InRange(Transform(body).Coordinates, Transform(place).Coordinates, range))
            {
                return true;
            }
        }

        return false;
    }

    private void OpenTalkForCrew(ActiveMission active, EntityUid partner)
    {
        foreach (var mind in Minds(active))
        {
            if (CompOrNull<MindComponent>(mind)?.OwnedEntity is { } body &&
                _transform.InRange(Transform(body).Coordinates, Transform(partner).Coordinates, 10f))
            {
                _conversations.OpenFor(partner, body);
            }
        }
    }

    /// <summary>The partner and the escort fall in behind the leader, or stop following.</summary>
    private void Follow(ActiveMission active, bool follow)
    {
        var leader = CompOrNull<MindComponent>(active.Mind)?.OwnedEntity;
        foreach (var uid in active.Spawned)
        {
            if (TerminatingOrDeleted(uid) || !TryComp<HTNComponent>(uid, out var htn))
                continue;

            if (follow && leader is { } body)
                _npc.SetBlackboard(uid, NPCBlackboard.FollowTarget, new EntityCoordinates(body, Vector2.Zero), htn);
            else
                htn.Blackboard.Remove<EntityCoordinates>(NPCBlackboard.FollowTarget);
        }
    }
}
