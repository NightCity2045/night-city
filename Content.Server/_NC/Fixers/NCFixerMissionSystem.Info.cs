// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Shared._NC.Fixers;
using Content.Shared.Actions;
using Content.Shared.Mind;

namespace Content.Server._NC.Fixers;

/// <summary>Keeps the taker's own mission window and its action button in step with the mission.</summary>
public sealed partial class NCFixerMissionSystem
{
    [Dependency] private SharedActionsSystem _actions = default!;

    private void SyncMissionInfo(ActiveMission active)
    {
        var body = CompOrNull<MindComponent>(active.Mind)?.OwnedEntity;
        if (active.InfoBody is { } previous && previous != body)
            RemoveMissionInfo(previous);
        active.InfoBody = body;
        if (body == null || TerminatingOrDeleted(body.Value))
            return;

        var info = EnsureComp<NCActiveMissionComponent>(body.Value);
        var objective = Describe(active.Objective);
        var drop = Describe(active.Drop);
        if (info.Mission != active.Mission || info.Fixer != active.Fixer || info.Status != active.Status ||
            info.Deadline != active.Deadline || info.Objective != objective || info.Drop != drop ||
            info.TargetName != active.TargetName)
        {
            info.Mission = active.Mission;
            info.Fixer = active.Fixer;
            info.Status = active.Status;
            info.Deadline = active.Deadline;
            info.Objective = objective;
            info.Drop = drop;
            info.TargetName = active.TargetName;
            Dirty(body.Value, info);
        }

        if (info.ActionEntity == null || !Exists(info.ActionEntity.Value))
        {
            _actions.AddAction(body.Value, ref info.ActionEntity, info.Action);
            Dirty(body.Value, info);
        }
    }

    private void ClearMissionInfo(ActiveMission active)
    {
        if (active.InfoBody is { } body)
            RemoveMissionInfo(body);
        active.InfoBody = null;
    }

    private void RemoveMissionInfo(EntityUid body)
    {
        if (TerminatingOrDeleted(body) || !TryComp<NCActiveMissionComponent>(body, out var info))
            return;

        if (info.ActionEntity is { } action)
            _actions.RemoveAction(action);
        RemComp(body, info);
    }
}
