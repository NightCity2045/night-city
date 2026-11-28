// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Content.Shared.Hands;
using Content.Shared.Hands.Components;
using Content.Shared.Interaction.Events;
using Content.Shared.Popups;
using Content.Shared.Weapons.Ranged.Components;
using Content.Shared.Weapons.Ranged.Events;
using Content.Shared.Weapons.Ranged.Systems;
using Robust.Shared.Timing;

namespace Content.Shared._NC.Medical.Function;

/// <summary>
/// Wounds get in the way of fighting for every body, player or NPC: a failing weapon hand or crushing pain, stupor
/// or sedation stops attacks, and lesser pain, shaking and a weak grip widen weapon spread and slow the fire rate.
/// </summary>
public sealed partial class SharedNCBodyFunctionSystem
{
    private static readonly TimeSpan CombatNoticeCooldown = TimeSpan.FromSeconds(1.5);

    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedGunSystem _guns = default!;
    [Dependency] private SharedPopupSystem _popup = default!;

    private void InitializeCombat()
    {
        SubscribeLocalEvent<NCBodyFunctionComponent, AttackAttemptEvent>(OnAttackAttempt);
        SubscribeLocalEvent<GunComponent, GotEquippedHandEvent>(OnGunEquipped);
        SubscribeLocalEvent<GunComponent, GotUnequippedHandEvent>(OnGunUnequipped);
    }

    private void OnAttackAttempt(Entity<NCBodyFunctionComponent> entity, ref AttackAttemptEvent args)
    {
        if (args.Cancelled || CanFight((entity.Owner, entity.Comp), out var reason))
            return;

        args.Cancel();
        if (reason is not { } message || _timing.CurTime < entity.Comp.NextCombatNotice)
            return;

        entity.Comp.NextCombatNotice = _timing.CurTime + CombatNoticeCooldown;
        _popup.PopupClient(Loc.GetString(message), entity.Owner, entity.Owner);
    }

    /// <summary>
    /// False when the body is too hurt, dazed or sedated to attack, or the hand it would attack with no longer works.
    /// Bodies without NC body function are never limited here. A momentary flinch counts unless ignored.
    /// </summary>
    public bool CanFight(Entity<NCBodyFunctionComponent?> entity, out LocId? reason, bool ignoreFlinch = false)
    {
        reason = null;
        if (!Resolve(entity, ref entity.Comp, false) || !_prototypes.TryIndex(entity.Comp.Profile, out var profile))
            return true;

        // A flinch passes in a moment and needs no notice.
        if (!ignoreFlinch && _timing.CurTime < entity.Comp.FlinchUntil)
            return false;

        if (ClampUnit(entity.Comp.Steadiness) < profile.FunctionalCombatThreshold)
        {
            reason = "nc-body-function-too-hurt-to-fight";
            return false;
        }

        if (TryComp<HandsComponent>(entity, out var hands) &&
            _hands.GetActiveHand((entity, hands)) is { } active &&
            _hands.TryGetHand((entity, hands), active, out var hand) &&
            GetGrip(entity.Comp, hand.Value.Location) < profile.FunctionalGripThreshold)
        {
            reason = "nc-body-function-hand-fails";
            return false;
        }

        return true;
    }

    /// <summary>Makes the body flinch for the profile's flinch time. Returns false for bodies without NC body function.</summary>
    public bool TryFlinch(Entity<NCBodyFunctionComponent?> entity)
    {
        if (!Resolve(entity, ref entity.Comp, false) || !_prototypes.TryIndex(entity.Comp.Profile, out var profile))
            return false;

        var until = _timing.CurTime + profile.FlinchDuration;
        if (until <= entity.Comp.FlinchUntil)
            return true;

        entity.Comp.FlinchUntil = until;
        Dirty(entity);
        return true;
    }

    /// <summary>
    /// How steadily the body can aim with the given hand: steadiness times that hand's grip, from 0 to 1.
    /// </summary>
    public float GetAim(Entity<NCBodyFunctionComponent?> entity, HandLocation location)
    {
        if (!Resolve(entity, ref entity.Comp, false))
            return 1f;

        return ClampUnit(ClampUnit(entity.Comp.Steadiness) * GetGrip(entity.Comp, location));
    }

    /// <summary>
    /// Widens spread and slows the fire rate of a gun held by a shaking or weak-handed body. Called from the single
    /// Night City <see cref="GunComponent"/> refresh handler, since a component event can have only one subscriber.
    /// </summary>
    public void ApplyHolderAim(Entity<GunComponent> gun, ref GunRefreshModifiersEvent args)
    {
        if (!TryGetHolder(gun.Owner, out var holder, out var location) ||
            !TryComp<NCBodyFunctionComponent>(holder, out var function) ||
            !_prototypes.TryIndex(function.Profile, out var profile))
        {
            return;
        }

        var shake = 1f - GetAim((holder, function), location);
        if (shake <= 0.001f)
            return;

        var spread = 1f + profile.AimSpreadPenalty * shake;
        args.MinAngle *= spread;
        args.MaxAngle *= spread;
        args.AngleIncrease *= spread;
        args.FireRate *= MathF.Max(0.05f, 1f - profile.AimFireRatePenalty * shake);
    }

    private void OnGunEquipped(Entity<GunComponent> gun, ref GotEquippedHandEvent args)
    {
        _guns.RefreshModifiers((gun.Owner, gun.Comp));
    }

    private void OnGunUnequipped(Entity<GunComponent> gun, ref GotUnequippedHandEvent args)
    {
        _guns.RefreshModifiers((gun.Owner, gun.Comp));
    }

    private void RefreshHeldGuns(EntityUid body)
    {
        if (!TryComp<HandsComponent>(body, out var hands))
            return;

        foreach (var held in _hands.EnumerateHeld((body, hands)))
        {
            if (TryComp<GunComponent>(held, out var gun))
                _guns.RefreshModifiers((held, gun));
        }
    }

    private bool TryGetHolder(EntityUid item, out EntityUid holder, out HandLocation location)
    {
        holder = Transform(item).ParentUid;
        location = HandLocation.Middle;
        if (!TryComp<HandsComponent>(holder, out var hands) ||
            !_hands.IsHolding((holder, hands), item, out var handId) ||
            !_hands.TryGetHand((holder, hands), handId, out var hand))
        {
            return false;
        }

        location = hand.Value.Location;
        return true;
    }

    private static float GetGrip(NCBodyFunctionComponent component, HandLocation location)
    {
        return location switch
        {
            HandLocation.Left => ClampUnit(component.LeftGrip),
            HandLocation.Right => ClampUnit(component.RightGrip),
            _ => MathF.Max(ClampUnit(component.LeftGrip), ClampUnit(component.RightGrip)),
        };
    }
}
