// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Content.Server._NC.Combat.Damage;
using Content.Shared._NC.Medical.Function;
using Content.Shared.Movement.Systems;
using Robust.Shared.Prototypes;

namespace Content.Server._NC.Combat.Stagger;

/// <summary>
/// A heavy confirmed hit makes the victim flinch, which stops attacks for a moment, and stagger, which slows them.
/// Applies to players and NPCs alike.
/// </summary>
public sealed partial class NCHitStaggerSystem : EntitySystem
{
    public static readonly EntProtoId StaggerStatusEffect = "NCHitStaggerStatusEffect";

    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private SharedNCBodyFunctionSystem _bodyFunction = default!;
    [Dependency] private MovementModStatusSystem _movementMod = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<NCBodyFunctionComponent, NCCombatImpactConfirmedEvent>(OnImpactConfirmed);
    }

    private void OnImpactConfirmed(Entity<NCBodyFunctionComponent> body, ref NCCombatImpactConfirmedEvent args)
    {
        TryStagger(body.AsNullable(), args.Trauma);
    }

    /// <summary>Staggers the body if the trauma of one hit reaches its profile's threshold.</summary>
    public bool TryStagger(Entity<NCBodyFunctionComponent?> body, float trauma)
    {
        if (!Resolve(body, ref body.Comp, false) ||
            !_prototypes.TryIndex(body.Comp.Profile, out var profile) ||
            trauma < profile.StaggerTraumaThreshold)
        {
            return false;
        }

        _bodyFunction.TryFlinch(body);
        _movementMod.TryUpdateMovementSpeedModDuration(body,
            StaggerStatusEffect,
            profile.StaggerDuration,
            profile.StaggerSpeedMultiplier);
        return true;
    }
}
