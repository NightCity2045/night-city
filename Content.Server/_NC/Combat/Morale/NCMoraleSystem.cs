// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using System.Linq;
using Content.Server._NC.Combat.Damage;
using Content.Server.NPC.HTN;
using Content.Shared._NC.Medical.Function;
using Content.Shared._NC.Medical.Physiology;
using Content.Shared.Hands.Components;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction.Events;
using Content.Shared.Item;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Systems;
using Content.Shared.NPC.Components;
using Content.Shared.NPC.Systems;
using Content.Shared.Popups;
using Robust.Shared.Timing;

namespace Content.Server._NC.Combat.Morale;

/// <summary>
/// Tracks the fighting spirit of street NPCs and turns it into HTN states: steady NPCs fight, shaken ones fall back
/// from their attacker, broken ones surrender or run. Broken is permanent.
/// </summary>
public sealed partial class NCMoraleSystem : EntitySystem
{
    private static readonly TimeSpan UpdateInterval = TimeSpan.FromSeconds(0.5);

    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private HTNSystem _htn = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private NpcFactionSystem _factions = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedNCBodyFunctionSystem _bodyFunction = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<NCMoraleComponent, NCCombatImpactConfirmedEvent>(OnImpactConfirmed);
        SubscribeLocalEvent<NCMoraleComponent, MobStateChangedEvent>(OnMobStateChanged);
        SubscribeLocalEvent<NCMoraleComponent, AttackAttemptEvent>(OnAttackAttempt);
        SubscribeLocalEvent<NCMoraleComponent, PickupAttemptEvent>(OnPickupAttempt);
    }

    public override void Update(float frameTime)
    {
        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<NCMoraleComponent>();
        while (query.MoveNext(out var uid, out var morale))
        {
            if (now < morale.NextUpdate)
                continue;

            morale.NextUpdate = now + UpdateInterval;
            UpdateMorale((uid, morale));
        }
    }

    private void OnImpactConfirmed(Entity<NCMoraleComponent> ent, ref NCCombatImpactConfirmedEvent args)
    {
        ent.Comp.Threat = args.Instigator;
        UpdateMorale(ent);
    }

    private void OnMobStateChanged(Entity<NCMoraleComponent> ent, ref MobStateChangedEvent args)
    {
        if (args.NewMobState == MobState.Alive || args.OldMobState != MobState.Alive)
            return;

        // One of ours went down: everyone of the same faction nearby feels it.
        if (!TryComp<NpcFactionMemberComponent>(ent, out var fallenFactions))
            return;

        var coords = Transform(ent).Coordinates;
        foreach (var ally in _lookup.GetEntitiesInRange<NCMoraleComponent>(coords, ent.Comp.AllyRadius))
        {
            if (ally.Owner == ent.Owner || !_mobState.IsAlive(ally) ||
                !_factions.IsMemberOfAny(ally.Owner, fallenFactions.Factions))
            {
                continue;
            }

            ally.Comp.AlliesDown++;
            UpdateMorale(ally);
        }
    }

    private void OnAttackAttempt(Entity<NCMoraleComponent> ent, ref AttackAttemptEvent args)
    {
        if (ent.Comp.State == NCMoraleState.Surrendered)
            args.Cancel();
    }

    private void OnPickupAttempt(Entity<NCMoraleComponent> ent, ref PickupAttemptEvent args)
    {
        if (ent.Comp.State == NCMoraleState.Surrendered)
            args.Cancel();
    }

    /// <summary>The NPC's morale state; NPCs without morale count as steady.</summary>
    public NCMoraleState GetState(EntityUid uid)
    {
        return TryComp<NCMoraleComponent>(uid, out var morale) ? morale.State : NCMoraleState.Steady;
    }

    public bool TryGetMorale(EntityUid uid, out Entity<NCMoraleComponent> morale)
    {
        morale = default;
        if (!TryComp<NCMoraleComponent>(uid, out var component))
            return false;

        morale = (uid, component);
        return true;
    }

    /// <summary>Stress from pain, shock, a body that can no longer fight and fallen allies.</summary>
    public int GetStress(Entity<NCMoraleComponent> ent)
    {
        var stress = Math.Min(ent.Comp.AlliesDown, ent.Comp.MaxAllyStress);
        if (TryComp<NCPhysiologyComponent>(ent, out var physiology))
            stress += (int) physiology.PainLevel + (int) physiology.ShockStage;

        if (!_bodyFunction.CanFight(ent.Owner, out _, ignoreFlinch: true))
            stress += ent.Comp.BreakStress;

        return stress;
    }

    /// <summary>Recomputes stress and moves the NPC between steady, retreating and broken.</summary>
    public void UpdateMorale(Entity<NCMoraleComponent> ent)
    {
        if (!_mobState.IsAlive(ent) ||
            ent.Comp.State is NCMoraleState.Fleeing or NCMoraleState.Surrendered)
        {
            return;
        }

        ent.Comp.Stress = GetStress(ent);
        var next = ent.Comp.Stress >= ent.Comp.BreakStress
            ? ent.Comp.Surrenders ? NCMoraleState.Surrendered : NCMoraleState.Fleeing
            : ent.Comp.Stress >= ent.Comp.RetreatStress
                ? NCMoraleState.Retreating
                : NCMoraleState.Steady;

        if (next != ent.Comp.State)
            SetState(ent, next);
    }

    private void SetState(Entity<NCMoraleComponent> ent, NCMoraleState state)
    {
        ent.Comp.State = state;
        var name = Content.Shared.IdentityManagement.Identity.Entity(ent.Owner, EntityManager);
        switch (state)
        {
            case NCMoraleState.Surrendered:
                Surrender(ent);
                _popup.PopupEntity(() => Loc.GetString("nc-morale-surrender", ("name", name)), ent, PopupType.Medium);
                break;
            case NCMoraleState.Fleeing:
                _popup.PopupEntity(() => Loc.GetString("nc-morale-flee", ("name", name)), ent, PopupType.Medium);
                break;
        }

        if (TryComp<HTNComponent>(ent, out var htn))
            _htn.Replan(htn);
    }

    private void Surrender(Entity<NCMoraleComponent> ent)
    {
        if (TryComp<HandsComponent>(ent, out var hands))
        {
            foreach (var held in _hands.EnumerateHeld((ent, hands)).ToArray())
                _hands.TryDrop((ent, hands), held, checkActionBlocker: false);
        }
    }

    /// <summary>
    /// The entity the NPC falls back or runs from: its last attacker if still standing, else the nearest hostile.
    /// </summary>
    public EntityUid? GetThreat(Entity<NCMoraleComponent> ent, float range)
    {
        if (ent.Comp.Threat is { } threat && !TerminatingOrDeleted(threat) && _mobState.IsAlive(threat) &&
            _transform.InRange(Transform(threat).Coordinates, Transform(ent).Coordinates, range))
        {
            return threat;
        }

        EntityUid? nearest = null;
        var best = float.MaxValue;
        var origin = _transform.GetWorldPosition(ent);
        foreach (var hostile in _factions.GetNearbyHostiles(ent.Owner, range))
        {
            if (!_mobState.IsAlive(hostile))
                continue;

            var distance = (_transform.GetWorldPosition(hostile) - origin).LengthSquared();
            if (distance >= best)
                continue;

            best = distance;
            nearest = hostile;
        }

        return nearest;
    }
}
