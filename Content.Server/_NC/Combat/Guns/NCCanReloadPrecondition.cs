// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Content.Server.NPC;
using Content.Server.NPC.HTN.Preconditions;

namespace Content.Server._NC.Combat.Guns;

/// <summary>Met when the gun the NPC holds is empty and it carries something to reload it with.</summary>
public sealed partial class NCCanReloadPrecondition : HTNPrecondition
{
    private NCNpcReloadSystem _reload = default!;

    public override void Initialize(IEntitySystemManager sysManager)
    {
        base.Initialize(sysManager);
        _reload = sysManager.GetEntitySystem<NCNpcReloadSystem>();
    }

    public override bool IsMet(NPCBlackboard blackboard)
    {
        var owner = blackboard.GetValue<EntityUid>(NPCBlackboard.Owner);
        return _reload.TryGetEmptyGun(owner, out var gun) && _reload.TryFindReload(owner, gun, out _);
    }
}
