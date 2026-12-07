// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Content.Server.NPC;
using Content.Server.NPC.HTN;
using Content.Server.NPC.HTN.PrimitiveTasks;
using Content.Server.NPC.Systems;
using Robust.Shared.Timing;

namespace Content.Server._NC.Combat.Guns;

/// <summary>
/// The NPC stops, spends the reload's time and then reloads the gun in its hands from what it carries.
/// </summary>
public sealed partial class NCReloadGunOperator : HTNOperator
{
    /// <summary>Blackboard key holding when the reload under way is done.</summary>
    private const string DoneKey = "NCReloadDoneAt";

    [Dependency] private IEntityManager _entManager = default!;
    [Dependency] private IGameTiming _timing = default!;

    private NCNpcReloadSystem _reload = default!;
    private NPCSteeringSystem _steering = default!;

    public override void Initialize(IEntitySystemManager sysManager)
    {
        base.Initialize(sysManager);
        _reload = sysManager.GetEntitySystem<NCNpcReloadSystem>();
        _steering = sysManager.GetEntitySystem<NPCSteeringSystem>();
    }

    public override void Startup(NPCBlackboard blackboard)
    {
        base.Startup(blackboard);
        var owner = blackboard.GetValue<EntityUid>(NPCBlackboard.Owner);
        _steering.Unregister(owner);

        var time = _reload.TryGetEmptyGun(owner, out var gun) && _reload.TryFindReload(owner, gun, out var source)
            ? _reload.GetReloadTime(gun, source)
            : TimeSpan.Zero;
        blackboard.SetValue(DoneKey, _timing.CurTime + time);
    }

    public override HTNOperatorStatus Update(NPCBlackboard blackboard, float frameTime)
    {
        if (!blackboard.TryGetValue<TimeSpan>(DoneKey, out var doneAt, _entManager))
            return HTNOperatorStatus.Failed;
        if (_timing.CurTime < doneAt)
            return HTNOperatorStatus.Continuing;

        var owner = blackboard.GetValue<EntityUid>(NPCBlackboard.Owner);
        return _reload.TryReload(owner) ? HTNOperatorStatus.Finished : HTNOperatorStatus.Failed;
    }

    public override void TaskShutdown(NPCBlackboard blackboard, HTNOperatorStatus status)
    {
        base.TaskShutdown(blackboard, status);
        blackboard.Remove<TimeSpan>(DoneKey);
    }
}
