// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Numerics;
using Content.Server._NC.Combat.Physical;
using Content.Shared._NC.ActionResolution;
using Content.Shared._NC.Combat.Physical;
using Content.Shared._NC.ZLevels.Core.Components;
using Content.Shared._NC.ZLevels.Core.EntitySystems;
using Content.Shared._NC.ZLevels.Damage;
using Content.Shared._NC.Vehicle.Components;
using Content.Shared._NC.Vehicle;
using Content.Shared._NC.Vehicle.Assembly;
using Content.Shared.Damage.Systems;
using Content.Shared.Atmos.Components;
using Content.Shared._NC.Vehicle.Prototypes;
using Robust.Shared.Prototypes;
using Content.Server.Atmos.EntitySystems;
using Content.Shared.Damage;
using Content.Shared.FixedPoint;
using Content.Shared.Examine;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Mobs.Components;
using Content.Shared.Popups;
using Content.Shared.Stunnable;
using Content.Shared.Throwing;
using Robust.Shared.Containers;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Events;
using Robust.Shared.Timing;

namespace Content.Server._NC.Vehicle;

/// <summary>Resolves real contacts into local deformation and the existing authoritative medical impact API.</summary>
public sealed partial class NCVehicleDamageSystem : EntitySystem
{
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private NCVehicleAssemblySystem _assembly = default!;
    [Dependency] private NCVehicleDriveSystem _drive = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private FlammableSystem _flammable = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private NCVehicleFootprintSystem _footprint = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private NCBodyImpactSystem _bodyImpact = default!;
    [Dependency] private SharedStunSystem _stun = default!;
    [Dependency] private ThrowingSystem _throwing = default!;

    private static readonly ProtoId<DamageTypePrototype> FallbackInjuryType = "Blunt";

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<NCVehicleBodyComponent, StartCollideEvent>(OnCollision);
        SubscribeLocalEvent<NCVehicleBodyComponent, ExaminedEvent>(OnExamined);
        SubscribeLocalEvent<NCVehicleBodyComponent, DamageDealtEvent>(OnWeaponDamage);
        SubscribeLocalEvent<NCVehicleBodyComponent, NCVehicleMaintenanceEvent>(OnMaintenance);
        SubscribeLocalEvent<NCVehicleBodyComponent, NCVehicleOverturnedEvent>(OnOverturned);
        SubscribeLocalEvent<NCVehicleBodyComponent, NCZLevelHitEvent>(OnLevelHit);
        SubscribeLocalEvent<NCVehicleBodyComponent, NCZFallingDamageCalculateEvent>(OnFallingDamage);
        SubscribeLocalEvent<NCVehicleBodyComponent, NCZFallingOnTargetDamageCalculateEvent>(OnFallingOnTarget);
        InitializeRepair();
    }

    private void OnWeaponDamage(Entity<NCVehicleBodyComponent> ent, ref DamageDealtEvent args)
    {
        var damage = 0f;
        foreach (var value in args.Damage.DamageDict.Values)
            damage += Math.Max(0, value.Float());
        var local = Vector2.UnitY;
        if (args.Origin is { } origin && !TerminatingOrDeleted(origin) && Transform(origin).MapUid == Transform(ent).MapUid)
            local = (-_transform.GetWorldRotation(ent)).RotateVec(_transform.GetWorldPosition(origin) - _transform.GetWorldPosition(ent));
        if (local.LengthSquared() > 0 && _footprint.TryGetHalfExtents(ent, out var half))
        {
            var direction = Vector2.Normalize(local);
            // Project the incoming direction onto this model's hull, including long recovery vehicles.
            var distance = Math.Min(direction.X == 0 ? float.PositiveInfinity : half.X / Math.Abs(direction.X),
                direction.Y == 0 ? float.PositiveInfinity : half.Y / Math.Abs(direction.Y));
            local = direction * distance;
        }
        // The ordinary weapon pipeline supplies resistance-adjusted damage. No compatibility HP pool is maintained.
        TryImpact(ent, local, -_transform.GetWorldRotation(ent).RotateVec(local), damage * ent.Comp.WeaponEnergyPerDamage, 0);
        if (!args.Damage.DamageDict.TryGetValue(ent.Comp.PenetratingDamageType, out var piercing) || piercing <= FixedPoint2.Zero ||
            !TryComp<ContainerManagerComponent>(ent, out var containers))
            return;
        NCVehicleBodyZone? exposed = null;
        var nearest = float.PositiveInfinity;
        foreach (var zone in ent.Comp.Zones.Values)
            if (zone.Exterior && Vector2.DistanceSquared(zone.Position, local) < nearest)
            {
                exposed = zone;
                nearest = Vector2.DistanceSquared(zone.Position, local);
            }
        if (exposed == null || !float.IsFinite(exposed.CabinDamageTransfer) || exposed.CabinDamageTransfer <= 0)
            return;
        var penetrating = new DamageSpecifier();
        penetrating.DamageDict[ent.Comp.PenetratingDamageType] = piercing * Math.Clamp(exposed.CabinDamageTransfer, 0, 1);
        foreach (var seat in exposed.ExposedSeats)
            if (containers.Containers.TryGetValue("nc-vehicle-" + seat, out var occupants))
                foreach (var occupant in occupants.ContainedEntities)
                    _damageable.ChangeDamage(occupant, penetrating);
    }

    private void OnOverturned(Entity<NCVehicleBodyComponent> ent, ref NCVehicleOverturnedEvent args)
        => _assembly.TryRebuild(ent);

    public bool TryOverturn(EntityUid uid)
        => _drive.TryOverturn(uid);

    public bool TryRight(EntityUid uid)
    {
        if (!TryComp<NCVehicleDriveComponent>(uid, out var drive) || !drive.Overturned)
            return false;
        drive.Overturned = false;
        drive.RolloverElapsed = 0;
        _assembly.TryRebuild(uid);
        Dirty(uid, drive);
        return true;
    }

    private void OnMaintenance(Entity<NCVehicleBodyComponent> ent, ref NCVehicleMaintenanceEvent args)
    {
        if (!TryComp<NCVehicleDriveComponent>(ent, out var drive) ||
            !TryComp<NCVehicleConditionComponent>(ent, out var condition) || !TryComp<FlammableComponent>(ent, out var fire))
            return;
        if (condition.EngineTemperature >= ent.Comp.FireIgnitionTemperature && drive.Fuel > 0)
            _flammable.Ignite(ent, ent, fire);
        ent.Comp.Burning = fire.OnFire;
        if (fire.OnFire)
        {
            drive.EngineRunning = false;
            drive.Cranking = false;
            if (TryComp<NCVehicleAssemblyComponent>(ent, out var assembly))
                foreach (var slot in ent.Comp.FireDamageSlots)
                    if (assembly.Installed.TryGetValue(slot, out var part))
                        _assembly.TrySetPart(ent, slot, part with { Condition = Math.Max(0,
                            part.Condition - ent.Comp.FirePartWearPerSecond * args.Seconds) });
            if (TryComp<ContainerManagerComponent>(ent, out var seats))
                foreach (var container in seats.Containers.Values)
                    foreach (var occupant in container.ContainedEntities)
                        if (HasComp<NCVehicleOccupantComponent>(occupant))
                            _damageable.ChangeDamage(occupant, ent.Comp.CabinFireDamage * args.Seconds, origin: ent);
            Dirty(ent.Owner, drive);
        }
        Dirty(ent);
    }

    private void OnCollision(Entity<NCVehicleBodyComponent> ent, ref StartCollideEvent args)
    {
        if (!args.OurFixture.Hard || !args.OtherFixture.Hard || args.PointCount == 0)
            return;
        var ourPosition = _transform.GetWorldPosition(ent);
        var theirPosition = _transform.GetWorldPosition(args.OtherEntity);
        var point = args.WorldPoints[0];
        var normal = args.WorldNormal;
        // Robust reports the same A-to-B normal to both participants; orient it away from this chassis.
        if (Vector2.Dot(normal, theirPosition - ourPosition) < 0)
            normal = -normal;
        // Linear velocity belongs to the center of mass, which can move when parts are replaced.
        var ours = point - ourPosition - _transform.GetWorldRotation(ent).RotateVec(args.OurBody.LocalCenter);
        var theirs = point - theirPosition - _transform.GetWorldRotation(args.OtherEntity).RotateVec(args.OtherBody.LocalCenter);
        var ourPointVelocity = args.OurBody.LinearVelocity + new Vector2(-ours.Y, ours.X) * args.OurBody.AngularVelocity;
        var theirPointVelocity = args.OtherBody.LinearVelocity + new Vector2(-theirs.Y, theirs.X) * args.OtherBody.AngularVelocity;
        var relative = ourPointVelocity - theirPointVelocity;
        var closingSpeed = Vector2.Dot(relative, normal);
        var inverseMass = args.OurBody.InvMass + args.OtherBody.InvMass;
        if (closingSpeed <= ent.Comp.MinimumImpactSpeed || inverseMass <= 0)
            return;
        var energy = 0.5f * closingSpeed * closingSpeed / inverseMass;
        // Both vehicles receive a contact. Split their shared collision-energy budget rather than duplicating it.
        if (HasComp<NCVehicleBodyComponent>(args.OtherEntity))
            energy *= 0.5f;
        var local = (-_transform.GetWorldRotation(ent)).RotateVec(point - ourPosition);
        var deltaV = closingSpeed * args.OurBody.InvMass / inverseMass;
        var chassisClosingSpeed = Vector2.Dot(ourPointVelocity, normal);
        var pedestrianImpact = NCVehicleDamageMath.PedestrianImpact(chassisClosingSpeed,
            ent.Comp.MinimumPedestrianImpactSpeed, ent.Comp.PedestrianTransfer);
        if (!HasComp<NCVehicleBodyComponent>(args.OtherEntity) && pedestrianImpact > 0 &&
            HasComp<MobStateComponent>(args.OtherEntity))
        {
            HitPedestrian(ent, args.OtherEntity, NCVehicleDamageMath.PedestrianDeltaV(pedestrianImpact,
                args.OurBody.Mass, args.OtherBody.Mass), normal);
        }
        TryImpact(ent, local, normal, energy, deltaV);
    }

    public bool TryImpact(EntityUid uid, Vector2 localPoint, Vector2 direction, float energy, float deltaV,
        string? zoneId = null, NCVehicleImpactSide? side = null)
    {
        if (!TryComp<NCVehicleBodyComponent>(uid, out var body) ||
            !float.IsFinite(energy) || energy <= 0 || !float.IsFinite(deltaV) || deltaV < 0 ||
            !float.IsFinite(localPoint.X) || !float.IsFinite(localPoint.Y) ||
            !float.IsFinite(direction.X) || !float.IsFinite(direction.Y))
            return false;
        string? selected = zoneId;
        var distance = float.PositiveInfinity;
        foreach (var (id, zone) in body.Zones)
        {
            if (zoneId != null || !zone.Exterior)
                continue;
            var candidate = Vector2.DistanceSquared(zone.Position, localPoint);
            if (candidate < distance)
            {
                selected = id;
                distance = candidate;
            }
        }
        if (selected == null || !body.Zones.ContainsKey(selected))
            return false;
        var definition = body.Zones[selected];
        if (!float.IsFinite(definition.EnergyCapacity) || definition.EnergyCapacity <= 0 ||
            !float.IsFinite(definition.ModuleEnergyCapacity) || definition.ModuleEnergyCapacity <= 0)
            return false;
        var deformation = body.Deformation.GetValueOrDefault(selected);
        var absorbed = Math.Min(energy, (1 - deformation) * definition.EnergyCapacity);
        body.Deformation[selected] = Math.Clamp(deformation + absorbed / definition.EnergyCapacity, 0, 1);
        var residual = energy - absorbed;
        if (residual > 0 && TryComp<NCVehicleAssemblyComponent>(uid, out var assembly))
        {
            // Every affected module consumes a share of the remaining budget; damage never removes its mass.
            var count = definition.ProtectedSlots.Count;
            foreach (var slot in definition.ProtectedSlots)
                if (assembly.Installed.TryGetValue(slot, out var part))
                {
                    var loss = NCVehicleDamageMath.ModuleConditionLoss(residual, definition.ModuleEnergyCapacity,
                        Math.Max(1, count), deltaV, body.CatastrophicDeltaV, body.MaximumModuleDamagePerImpact);
                    _assembly.TrySetPart(uid, slot, part with { Condition = Math.Max(0, part.Condition - loss) });
                }
        }
        if (side == null)
        {
            _footprint.TryGetHalfExtents(uid, out var half);
            side = NCVehicleDamageMath.Side(localPoint, half);
        }
        InjureOccupants((uid, body), deltaV, direction, side.Value);
        Dirty(uid, body);
        return true;
    }

    private void OnExamined(Entity<NCVehicleBodyComponent> ent, ref ExaminedEvent args)
    {
        if (!args.IsInDetailsRange)
            return;
        foreach (var (id, deformation) in ent.Comp.Deformation)
            if (deformation > 0 && ent.Comp.Zones.TryGetValue(id, out var zone))
                args.PushMarkup(Loc.GetString("nc-vehicle-body-damaged-zone", ("zone", Loc.GetString(zone.Name))));
    }

    /// <summary>Throws the occupants about: the side of the hit picks where they are hurt, belts and a deployed
    /// airbag take some of the jolt off, and a hard enough one leaves them dazed.</summary>
    private void InjureOccupants(Entity<NCVehicleBodyComponent> ent, float deltaV, Vector2 direction, NCVehicleImpactSide side)
    {
        var (uid, body) = ent;
        if (deltaV <= 0 || !TryComp<ContainerManagerComponent>(uid, out var seats))
            return;
        // Airbags fire in frontal and side crashes only; a rear hit or a landing leaves them folded.
        var airbag = side is NCVehicleImpactSide.Front or NCVehicleImpactSide.Left or NCVehicleImpactSide.Right &&
            !body.AirbagsDeployed && deltaV >= body.AirbagDeltaV &&
            TryComp<NCVehicleDriveComponent>(uid, out var drive) &&
            NCVehiclePerformanceCompiler.Get(drive.AssemblyFunctions, NCVehicleFunction.Airbags) > 0 &&
            TryComp<NCVehicleConditionComponent>(uid, out var condition) && condition.BatteryCharge > 0;
        if (airbag)
        {
            body.AirbagsDeployed = true;
            if (TryComp<NCVehicleComponent>(uid, out var vehicle) && TryComp<NCVehicleAssemblyComponent>(uid, out var installed))
                foreach (var (slot, mount) in _prototypes.Index(vehicle.Chassis).Slots)
                    if (mount.Functions.Contains(NCVehicleFunction.Airbags) && installed.Installed.TryGetValue(slot, out var part))
                        _assembly.TrySetPart(uid, slot, part with { Condition = 0 });
        }
        var pattern = side switch
        {
            NCVehicleImpactSide.Rear => body.RearInjury,
            NCVehicleImpactSide.Left => body.LeftInjury,
            NCVehicleImpactSide.Right => body.RightInjury,
            NCVehicleImpactSide.Bottom => body.LandingInjury,
            NCVehicleImpactSide.Top => body.RoofInjury,
            _ => body.FrontInjury,
        };
        var resolution = NCActionResolutionId.New();
        var occupants = new List<(EntityUid Occupant, NCVehicleOccupantComponent Seat)>();
        foreach (var container in seats.Containers.Values)
            foreach (var occupant in container.ContainedEntities)
                if (TryComp<NCVehicleOccupantComponent>(occupant, out var seat) && seat.Vehicle == uid)
                    occupants.Add((occupant, seat));
        foreach (var (occupant, seat) in occupants)
        {
            _popup.PopupEntity(() => Loc.GetString(deltaV >= body.SevereImpactDeltaV
                ? "nc-vehicle-impact-severe" : deltaV >= body.ModerateImpactDeltaV
                    ? "nc-vehicle-impact-moderate" : "nc-vehicle-impact-light"), uid, occupant);
            var felt = deltaV * (airbag && seat.Belted ? body.AirbagTransfer : 1);
            var transfer = side is NCVehicleImpactSide.Bottom or NCVehicleImpactSide.Top
                ? body.VerticalTransfer
                : seat.Belted ? body.BeltTransfer : body.UnbeltedTransfer;
            var trauma = NCVehicleDamageMath.OccupantTrauma(felt, transfer, body.InjuryThreshold, body.TraumaPerDeltaV,
                body.MaximumTrauma);
            ApplyInjury(occupant, uid, pattern, trauma, direction, resolution);
            Daze((occupant, seat), body, felt * transfer);
        }
    }

    /// <summary>A hard jolt leaves an occupant dazed: a driver's feet come off the pedals and the car is not
    /// theirs to steer until it passes.</summary>
    private void Daze(Entity<NCVehicleOccupantComponent> occupant, NCVehicleBodyComponent body, float deltaV)
    {
        var seconds = NCVehicleDamageMath.DazeSeconds(deltaV, body.DazeDeltaV, body.DazeSecondsPerDeltaV,
            body.MaximumDazeSeconds);
        if (seconds <= 0)
            return;
        var until = _timing.CurTime + TimeSpan.FromSeconds(seconds);
        if (until <= occupant.Comp.DazedUntil)
            return;
        occupant.Comp.DazedUntil = until;
        Dirty(occupant);
        _popup.PopupEntity(() => Loc.GetString("nc-vehicle-dazed"), occupant, occupant, PopupType.MediumCaution);
        if (TryComp<NCVehicleDriveComponent>(occupant.Comp.Vehicle, out var drive) && drive.Driver == occupant.Owner)
        {
            drive.GasHeld = false;
            drive.ClutchHeld = false;
            Dirty(occupant.Comp.Vehicle, drive);
        }
    }

    /// <summary>The vehicle strikes someone on foot: legs at low speed, the torso and head over the bonnet at
    /// high speed, and a body thrown along the hit.</summary>
    private void HitPedestrian(Entity<NCVehicleBodyComponent> ent, EntityUid pedestrian, float deltaV, Vector2 direction)
    {
        var body = ent.Comp;
        var trauma = NCVehicleDamageMath.OccupantTrauma(deltaV, 1, body.PedestrianInjuryThreshold,
            body.PedestrianTraumaPerDeltaV, body.PedestrianMaximumTrauma);
        ApplyInjury(pedestrian, ent, body.PedestrianInjury, trauma, direction, NCActionResolutionId.New());
        if (deltaV < body.PedestrianKnockdownDeltaV)
            return;
        var knockdown = Math.Min(body.PedestrianMaximumKnockdownSeconds, deltaV * body.PedestrianKnockdownSecondsPerDeltaV);
        if (knockdown > 0)
            _stun.TryKnockdown(pedestrian, TimeSpan.FromSeconds(knockdown), force: true);
        var distance = Math.Min(body.PedestrianMaximumThrow, deltaV * body.PedestrianThrowPerDeltaV);
        if (distance > 0 && direction.LengthSquared() > 0)
            _throwing.TryThrow(pedestrian, Vector2.Normalize(direction) * distance, deltaV, recoil: false,
                playSound: false, doSpin: false);
    }

    private void ApplyInjury(EntityUid target, EntityUid vehicle, ProtoId<NCBodyImpactPatternPrototype> pattern,
        float trauma, Vector2 direction, NCActionResolutionId resolution)
    {
        if (!float.IsFinite(trauma) || trauma <= 0)
            return;
        if (_bodyImpact.TryApply(target, pattern, trauma, direction, vehicle, resolution))
            return;
        // Bodies without zone medicine take the same blow as plain blunt damage.
        _damageable.TryChangeDamage(target, new DamageSpecifier(_prototypes.Index(FallbackInjuryType), FixedPoint2.New(trauma)),
            origin: vehicle);
    }

    /// <summary>The generic fall damage would hit the hull like a gunshot; vehicles take their own landing instead.</summary>
    private void OnFallingDamage(Entity<NCVehicleBodyComponent> ent, ref NCZFallingDamageCalculateEvent args)
    {
        if (args.Fallen != ent.Owner)
            return;
        args.DamageMultiplier = 0;
        args.StunMultiplier = 0;
    }

    private void OnFallingOnTarget(Entity<NCVehicleBodyComponent> ent, ref NCZFallingOnTargetDamageCalculateEvent args)
    {
        args.DamageMultiplier *= Math.Max(0, ent.Comp.FallOnTargetMultiplier);
    }

    private void OnLevelHit(Entity<NCVehicleBodyComponent> ent, ref NCZLevelHitEvent args)
    {
        var ceiling = TryComp<NCZPhysicsComponent>(ent, out var z) && z.Velocity > 0;
        TryLand(ent, args.ImpactPower, ceiling);
    }

    /// <summary>The vehicle hits the ground (or a ceiling) vertically. Small drops are taken by the suspension;
    /// beyond that the underbody crumples, the suspension parts wear and the occupants are jolted up the spine.</summary>
    public bool TryLand(EntityUid uid, float impactSpeed, bool ceiling = false)
    {
        if (!TryComp<NCVehicleBodyComponent>(uid, out var body) || !TryComp<PhysicsComponent>(uid, out var physics))
            return false;
        var excess = NCVehicleDamageMath.LandingExcess(impactSpeed, body.LandingThreshold);
        var energy = 0.5f * physics.Mass * excess;
        if (energy <= 0)
            return false;
        var deltaV = MathF.Sqrt(excess);
        var direction = ceiling ? Vector2.UnitY : -Vector2.UnitY;
        if (ceiling)
            return TryImpact(uid, Vector2.Zero, direction, energy, deltaV, body.RoofZone, NCVehicleImpactSide.Top);
        var underbody = Math.Clamp(body.LandingUnderbodyShare, 0, 1);
        var suspension = energy * (1 - underbody);
        if (suspension > 0 && body.LandingSuspensionCapacity > 0 &&
            TryComp<NCVehicleComponent>(uid, out var vehicle) && TryComp<NCVehicleAssemblyComponent>(uid, out var assembly))
        {
            var slots = new List<(string Slot, NCVehicleInstalledPart Part)>();
            foreach (var (slot, mount) in _prototypes.Index(vehicle.Chassis).Slots)
                if (mount.Functions.Contains(NCVehicleFunction.Suspension) && assembly.Installed.TryGetValue(slot, out var part))
                    slots.Add((slot, part));
            foreach (var (slot, part) in slots)
            {
                var loss = NCVehicleDamageMath.ModuleConditionLoss(suspension, body.LandingSuspensionCapacity, slots.Count,
                    deltaV, body.CatastrophicDeltaV, body.MaximumModuleDamagePerImpact);
                _assembly.TrySetPart(uid, slot, part with { Condition = Math.Max(0, part.Condition - loss) });
            }
        }
        if (!TryImpact(uid, Vector2.Zero, direction, energy * underbody, deltaV, body.LandingZone, NCVehicleImpactSide.Bottom))
            InjureOccupants((uid, body), deltaV, direction, NCVehicleImpactSide.Bottom);
        return true;
    }
}
