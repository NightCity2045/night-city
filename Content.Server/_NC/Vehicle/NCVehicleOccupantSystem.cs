// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Numerics;
using Content.Server._NC.Skill;
using Content.Shared._NC.Skill;
using Content.Shared._NC.Vehicle;
using Content.Shared._NC.Vehicle.Components;
using Content.Shared._NC.Vehicle.Prototypes;
using Content.Shared.ActionBlocker;
using Content.Shared.Camera;
using Content.Shared.DoAfter;
using Content.Shared.IdentityManagement;
using Content.Shared.Interaction;
using Content.Shared.Mobs.Components;
using Content.Shared.Movement.Components;
using Content.Shared.Movement.Systems;
using Content.Shared.Movement.Pulling.Components;
using Content.Shared.Popups;
using Content.Shared.Verbs;
using Robust.Shared.Containers;
using Robust.Shared.Map;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Components;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Server._NC.Vehicle;

/// <summary>Round-local driver seat; the actor's entity remains alive inside its normal engine container.</summary>
public sealed partial class NCVehicleOccupantSystem : EntitySystem
{
    private static readonly ProtoId<NCSkillPrototype> DrivingSkill = "NCDriving"; // NC

    private const string DriverContainer = "nc-vehicle-driver";
    private static readonly TimeSpan ForceEnterDelay = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan PullOutDelay = TimeSpan.FromSeconds(3);
    [Dependency] private SharedContainerSystem _containers = default!;
    [Dependency] private Content.Server._NC.Hints.NCHintSystem _hints = default!; // NC
    [Dependency] private SharedUserInterfaceSystem _ui = default!;
    [Dependency] private SharedInteractionSystem _interaction = default!;
    [Dependency] private ActionBlockerSystem _blocker = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private NCVehicleAssemblySystem _assemblies = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private NCVehicleAccessSystem _access = default!;
    [Dependency] private SharedDoAfterSystem _doAfter = default!;
    [Dependency] private SharedContentEyeSystem _contentEye = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private NCSkillSystem _skills = default!; // NC


    /// <summary>The driver sees this much farther than on foot: the view is zoomed out by half.</summary>
    public const float DriverZoom = 1.5f;

    /// <summary>Zoom each driver had before taking the wheel, and the zoom the wheel applied.</summary>
    private readonly Dictionary<EntityUid, (Vector2 Saved, Vector2 Applied)> _driverViews = new();

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<NCVehicleDriveComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<NCVehicleOccupantComponent, GetEyePvsScaleEvent>(OnDriverPvsScale);
        SubscribeLocalEvent<NCVehicleDriveComponent, GetVerbsEvent<AlternativeVerb>>(OnVerbs);
        SubscribeLocalEvent<NCVehicleDriveComponent, NCVehicleExitMessage>(OnExit);
        SubscribeLocalEvent<NCVehicleDriveComponent, NCVehicleBeltMessage>(OnBelt);
        SubscribeLocalEvent<NCVehicleDriveComponent, EntRemovedFromContainerMessage>(OnRemoved);
        SubscribeLocalEvent<NCVehicleDriveComponent, EntityTerminatingEvent>(OnTerminating);
        SubscribeLocalEvent<NCVehicleDriveComponent, NCVehicleDriveShutdownEvent>(OnShutdown);
        SubscribeLocalEvent<NCVehicleDriveComponent, BoundUIClosedEvent>(OnUiClosed);
        SubscribeLocalEvent<NCVehicleDriveComponent, NCVehicleForceEnterDoAfterEvent>(OnForceEnterDoAfter);
        SubscribeLocalEvent<NCVehicleDriveComponent, NCVehiclePullOutDoAfterEvent>(OnPullOutDoAfter);
    }

    private void OnMapInit(Entity<NCVehicleDriveComponent> ent, ref MapInitEvent args)
    {
        if (!_prototypes.TryIndex(ent.Comp.Handling, out var tuning) || !NCVehicleDriveSystem.Valid(tuning))
            return;
        _containers.EnsureContainer<ContainerSlot>(ent, DriverContainer);
        if (TryGetChassis(ent, out var chassis))
            foreach (var id in chassis!.Seats.Keys)
                _containers.EnsureContainer<ContainerSlot>(ent, "nc-vehicle-" + id);
        ent.Comp.WheelSpeeds = new float[tuning.Wheels.Count];
        _assemblies.TryRebuild(ent);
        Dirty(ent);
    }

    private void OnVerbs(Entity<NCVehicleDriveComponent> ent, ref GetVerbsEvent<AlternativeVerb> args)
    {
        if (!args.CanAccess || !args.CanInteract)
            return;
        var user = args.User;
        if (TryComp<NCVehicleOccupantComponent>(user, out var occupant) && occupant.Vehicle == ent.Owner)
        {
            args.Verbs.Add(new AlternativeVerb { Text = Loc.GetString("nc-vehicle-exit"), TextLocalizationId = "nc-vehicle-exit", Act = () => TryExit(ent, user) });
            args.Verbs.Add(new AlternativeVerb { Text = Loc.GetString("nc-vehicle-belt"), TextLocalizationId = "nc-vehicle-belt", Act = () => TryToggleBelt(ent, user) });
            if (ent.Comp.Driver == user)
                args.Verbs.Add(new AlternativeVerb { Text = Loc.GetString("nc-vehicle-dashboard"),
                    TextLocalizationId = "nc-vehicle-dashboard",
                    Act = () => _ui.TryOpenUi(ent.Owner, NCVehicleUiKey.Driver, user) });
            return;
        }
        if (!TryGetChassis(ent, out var chassis))
            return;
        // Verbs are told apart by their localization key, so seats sharing a name (every passenger seat) would collapse
        // into one verb bound to one seat. One verb per seat name takes whichever of those seats is free.
        foreach (var group in chassis!.Seats.GroupBy(pair => pair.Value.Name))
        {
            var seatIds = group.Select(pair => pair.Key).ToArray();
            args.Verbs.Add(new AlternativeVerb { Text = Loc.GetString(group.Key),
                TextLocalizationId = group.Key.Id,
                Act = () => TryEnterAny(ent, user, seatIds) });
        }
        AddForcedVerbs(ent, user, args);
    }

    private void AddForcedVerbs(Entity<NCVehicleDriveComponent> ent, EntityUid user, GetVerbsEvent<AlternativeVerb> args)
    {
        if (TryComp<PullerComponent>(user, out var puller) && puller.Pulling is { } pulled &&
            CanForceEnter(ent, user, pulled))
        {
            args.Verbs.Add(new AlternativeVerb
            {
                Text = Loc.GetString("nc-vehicle-force-enter", ("target", Content.Shared.IdentityManagement.Identity.Entity(pulled, EntityManager))),
                Act = () => TryForceEnter(ent, user, pulled),
            });
        }

        foreach (var occupant in GetOccupants(ent))
        {
            if (!CanPullOut(ent, user, occupant))
                continue;
            var target = occupant;
            args.Verbs.Add(new AlternativeVerb
            {
                Text = Loc.GetString("nc-vehicle-pull-out", ("target", Content.Shared.IdentityManagement.Identity.Entity(target, EntityManager))),
                Act = () => TryPullOut(ent, user, target),
            });
        }
    }

    /// <summary>
    /// Whether <paramref name="user"/> can put the person they pull into a free passenger seat. The target does
    /// not have to be conscious or a player; restraint is what keeps them inside afterwards.
    /// </summary>
    public bool CanForceEnter(EntityUid uid, EntityUid user, EntityUid target)
    {
        return user != target && HasComp<MobStateComponent>(target) &&
               TryComp<PullerComponent>(user, out var puller) && puller.Pulling == target &&
               !_containers.IsEntityInContainer(uid) && !_containers.IsEntityInContainer(user) &&
               !_containers.IsEntityInContainer(target) && !HasComp<NCVehicleOccupantComponent>(user) &&
               !HasComp<NCVehicleOccupantComponent>(target) && _access.CanOpen(uid) &&
               _blocker.CanInteract(user, uid) && _interaction.InRangeUnobstructed(user, uid) &&
               TryFindFreePassengerSeat(uid, out _);
    }

    public bool TryForceEnter(EntityUid uid, EntityUid user, EntityUid target)
    {
        if (!CanForceEnter(uid, user, target))
            return false;
        return _doAfter.TryStartDoAfter(new DoAfterArgs(EntityManager, user, ForceEnterDelay,
            new NCVehicleForceEnterDoAfterEvent(), uid, target: target)
        {
            BreakOnMove = true,
            BreakOnDamage = true,
            NeedHand = true,
        });
    }

    private void OnForceEnterDoAfter(Entity<NCVehicleDriveComponent> ent, ref NCVehicleForceEnterDoAfterEvent args)
    {
        if (args.Handled || args.Cancelled || args.Target is not { } target ||
            !CanForceEnter(ent, args.User, target) || !TryFindFreePassengerSeat(ent, out var seatId))
            return;
        args.Handled = TrySeat(ent, target, seatId, out _);
    }

    /// <summary>Whether someone outside can drag an occupant out through an unlocked door.</summary>
    public bool CanPullOut(EntityUid uid, EntityUid user, EntityUid occupant)
    {
        return user != occupant && !HasComp<NCVehicleOccupantComponent>(user) &&
               !_containers.IsEntityInContainer(user) &&
               TryComp<NCVehicleOccupantComponent>(occupant, out var link) && link.Vehicle == uid &&
               _access.CanOpen(uid) && _blocker.CanInteract(user, uid) && _interaction.InRangeUnobstructed(user, uid);
    }

    public bool TryPullOut(EntityUid uid, EntityUid user, EntityUid occupant)
    {
        if (!CanPullOut(uid, user, occupant))
            return false;
        // No do-after target: the occupant sits in a seat container that the generic range/access check cannot
        // reach. CanPullOut re-checks range to the vehicle when the pull finishes.
        return _doAfter.TryStartDoAfter(new DoAfterArgs(EntityManager, user, PullOutDelay,
            new NCVehiclePullOutDoAfterEvent(GetNetEntity(occupant)), uid)
        {
            BreakOnMove = true,
            BreakOnDamage = true,
            NeedHand = true,
        });
    }

    private void OnPullOutDoAfter(Entity<NCVehicleDriveComponent> ent, ref NCVehiclePullOutDoAfterEvent args)
    {
        if (args.Handled || args.Cancelled || GetEntity(args.Occupant) is not { Valid: true } occupant ||
            !CanPullOut(ent, args.User, occupant))
            return;
        // The ordinary exit keeps its speed limit and door clearance checks; the puller standing at the door
        // does not count as an obstacle.
        args.Handled = TryExit(ent, occupant, ignore: args.User);
        if (!args.Handled)
            _popup.PopupEntity(() => Loc.GetString("nc-vehicle-pull-out-blocked"), ent, args.User);
    }

    private IEnumerable<EntityUid> GetOccupants(EntityUid uid)
    {
        if (!TryComp<ContainerManagerComponent>(uid, out var manager))
            yield break;
        foreach (var (id, seat) in manager.Containers)
        {
            if (!id.StartsWith("nc-vehicle-", StringComparison.Ordinal))
                continue;
            foreach (var occupant in seat.ContainedEntities)
                yield return occupant;
        }
    }

    private bool TryFindFreePassengerSeat(EntityUid uid, out string seatId)
    {
        seatId = string.Empty;
        if (!TryGetChassis(uid, out var chassis))
            return false;
        foreach (var (id, definition) in chassis!.Seats)
        {
            if (definition.Driver ||
                !_containers.TryGetContainer(uid, "nc-vehicle-" + id, out var container) ||
                container.ContainedEntities.Count != 0)
            {
                continue;
            }

            seatId = id;
            return true;
        }

        return false;
    }

    private bool TrySeat(EntityUid uid, EntityUid occupant, string seatId, out NCVehicleSeatDefinition? definition)
    {
        definition = null;
        if (!TryGetChassis(uid, out var chassis) || !chassis!.Seats.TryGetValue(seatId, out definition) ||
            !_containers.TryGetContainer(uid, "nc-vehicle-" + seatId, out var seat) || !_containers.Insert(occupant, seat))
            return false;
        var link = EnsureComp<NCVehicleOccupantComponent>(occupant);
        link.Vehicle = uid;
        link.Seat = seatId;
        Dirty(occupant, link);
        _transform.SetCoordinates(occupant, new EntityCoordinates(uid, definition.Position));
        return true;
    }

    public bool CanEnter(EntityUid uid, EntityUid user, string seatId = "driver")
    {
        return !_containers.IsEntityInContainer(uid) && _access.CanOpen(uid) && HasComp<ActorComponent>(user) && _blocker.CanConsciouslyPerformAction(user) &&
            !HasComp<NCVehicleOccupantComponent>(user) && TryGetChassis(uid, out var chassis) &&
            chassis!.Seats.TryGetValue(seatId, out var definition) &&
            TryComp<NCVehicleDriveComponent>(uid, out var drive) && (!definition.Driver || drive.Driver == null) &&
            _containers.TryGetContainer(uid, "nc-vehicle-" + seatId, out var container) && container.ContainedEntities.Count == 0 &&
            _interaction.InRangeUnobstructed(user, uid);
    }

    /// <summary>Takes the first of <paramref name="seatIds"/> the user can enter, in the chassis' seat order.</summary>
    public bool TryEnterAny(EntityUid uid, EntityUid user, IReadOnlyList<string> seatIds)
    {
        var skipped = false;
        foreach (var seatId in seatIds)
        {
            // NC: without the driving skill the driver's seat is passed over for the next one.
            if (IsDriverSeat(uid, seatId) && !_skills.Permits(DrivingSkill, user))
            {
                skipped = true;
                continue;
            }

            if (CanEnter(uid, user, seatId))
                return TryEnter(uid, user, seatId);
        }

        if (skipped)
            _skills.TryUse(DrivingSkill, uid, user);

        return false;
    }

    private bool IsDriverSeat(EntityUid uid, string seatId)
    {
        return TryGetChassis(uid, out var chassis) && chassis!.Seats.TryGetValue(seatId, out var seat) && seat.Driver;
    }

    public bool TryEnter(EntityUid uid, EntityUid user, string seatId = "driver")
    {
        // NC: the driver's seat needs the driving skill; passengers need nothing.
        if (IsDriverSeat(uid, seatId) && !_skills.TryUse(DrivingSkill, uid, user))
            return false;

        if (!CanEnter(uid, user, seatId) || !TryComp<NCVehicleDriveComponent>(uid, out var drive) ||
            !TrySeat(uid, user, seatId, out var definition))
            return false;
        if (!definition!.Driver)
            return true;
        drive.Driver = user;
        SetDriverView(user, true);
        drive.Authority++;
        drive.LastInput = 0;
        drive.SteeringTarget = 0;
        Dirty(uid, drive);
        if (!_ui.TryOpenUi(uid, NCVehicleUiKey.Driver, user))
        {
            TryExit(uid, user, true);
            return false;
        }

        _hints.TryShow(user, "NCHintDriving"); // NC
        return true;
    }

    public bool TryExit(EntityUid uid, EntityUid user, bool force = false, EntityUid? ignore = null)
    {
        if (!TryComp<NCVehicleDriveComponent>(uid, out var drive))
            return false;
        // The fallback also evacuates a legacy seat while a component is being removed.
        var hasLink = TryComp<NCVehicleOccupantComponent>(user, out var occupant) && occupant.Vehicle == uid;
        if ((!hasLink && drive.Driver != user) ||
            !_containers.TryGetContainer(uid, hasLink ? "nc-vehicle-" + occupant!.Seat : DriverContainer, out var seat))
            return false;
        // A removed/hot-reloaded prototype must never prevent emergency evacuation on deletion.
        var configured = _prototypes.TryIndex(drive.Handling, out var tuning);
        if (!force && !configured)
            return false;
        if (!force && TryComp<PhysicsComponent>(uid, out var body) &&
            body.LinearVelocity.Length() > tuning!.ExitSpeed)
            return false;
        var xform = Transform(uid);
        var exitOffset = tuning?.ExitOffset ?? Vector2.Zero;
        if (hasLink && TryGetChassis(uid, out var chassis) && chassis!.Seats.TryGetValue(occupant!.Seat, out var definition))
            exitOffset = definition.Exit;
        var exit = _transform.ToMapCoordinates(new EntityCoordinates(uid, exitOffset));
        if (!force && !CanUseExit(uid, user, exit, tuning!.ExitClearance, ignore))
        {
            // If a wall blocks the assigned door, try the matching door on the other side.
            var mirrored = new Vector2(-exitOffset.X, exitOffset.Y);
            exit = _transform.ToMapCoordinates(new EntityCoordinates(uid, mirrored));
            if (!CanUseExit(uid, user, exit, tuning.ExitClearance, ignore))
                return false;
        }
        var destination = _transform.ToCoordinates(xform.ParentUid, exit);
        if (!seat.Contains(user))
        {
            if (!force)
                return false;
            // A stale authority link must not force-remove an unrelated entity from an empty seat.
            if (hasLink)
                RemCompDeferred<NCVehicleOccupantComponent>(user);
            ClearDriver((uid, drive), user);
            return true;
        }
        // Let container removal resolve its normal map/grid parent first. Character movement hooks may
        // choose a different grid, so passing exact destination coordinates into Remove is not safe.
        if (!_containers.Remove(user, seat, force: force))
            return false;
        if (!TerminatingOrDeleted(user))
            _transform.SetCoordinates(user, destination);
        return true;
    }

    private bool CanUseExit(EntityUid vehicle, EntityUid user, MapCoordinates exit, float clearance, EntityUid? ignore = null)
    {
        // Query only the two door-sized areas, never all entities on the map.
        var radius = new Vector2(clearance);
        var bounds = new Box2(exit.Position - radius, exit.Position + radius);
        foreach (var candidate in _lookup.GetEntitiesIntersecting(exit.MapId, bounds))
        {
            if (candidate == vehicle || candidate == user || candidate == ignore || !TryComp<PhysicsComponent>(candidate, out var obstacle) ||
                !obstacle.CanCollide || !TryComp<FixturesComponent>(candidate, out var fixtures))
                continue;
            foreach (var fixture in fixtures.Fixtures.Values)
                if (fixture.Hard && fixture.CollisionLayer != 0)
                    return false;
        }

        return true;
    }

    private void OnExit(Entity<NCVehicleDriveComponent> ent, ref NCVehicleExitMessage args)
    {
        if (args.Authority == ent.Comp.Authority)
            TryExit(ent, args.Actor);
    }

    private void OnBelt(Entity<NCVehicleDriveComponent> ent, ref NCVehicleBeltMessage args)
    {
        if (args.Authority == ent.Comp.Authority && ent.Comp.Driver == args.Actor)
            TryToggleBelt(ent, args.Actor);
    }

    private void OnRemoved(Entity<NCVehicleDriveComponent> ent, ref EntRemovedFromContainerMessage args)
    {
        if (TryComp<NCVehicleOccupantComponent>(args.Entity, out var occupant) && occupant.Vehicle == ent.Owner)
            RemCompDeferred<NCVehicleOccupantComponent>(args.Entity);
        ClearDriver(ent, args.Entity);
    }

    /// <summary>
    /// Zooms the driver's view out while they hold the wheel and widens what the server sends them to match.
    /// A zoom the driver changed meanwhile is kept on leaving.
    /// </summary>
    private void SetDriverView(EntityUid user, bool driving)
    {
        if (!TryComp<ContentEyeComponent>(user, out var eye))
            return;

        if (driving)
        {
            var saved = _driverViews.TryGetValue(user, out var view) ? view.Saved : eye.TargetZoom;
            var applied = saved * DriverZoom;
            _driverViews[user] = (saved, applied);
            _contentEye.SetZoom(user, applied, ignoreLimits: true, eye: eye);
        }
        else if (_driverViews.Remove(user, out var view))
        {
            if (eye.TargetZoom == view.Applied)
                _contentEye.SetZoom(user, view.Saved, ignoreLimits: true, eye: eye);
        }

        _contentEye.UpdatePvsScale(user, eye);
    }

    private void OnDriverPvsScale(Entity<NCVehicleOccupantComponent> ent, ref GetEyePvsScaleEvent args)
    {
        if (_driverViews.ContainsKey(ent.Owner))
            args.Scale += DriverZoom - 1f;
    }

    private void ClearDriver(Entity<NCVehicleDriveComponent> ent, EntityUid user)
    {
        // Driver seats may have any chassis-defined ID; authority follows the occupant.
        if (ent.Comp.Driver != user)
            return;
        ent.Comp.Driver = null;
        SetDriverView(user, false);
        ent.Comp.Cranking = false;
        ent.Comp.Authority++;
        ent.Comp.PendingShift = null;
        ent.Comp.ShiftStatus = NCVehicleShiftStatus.None;
        ent.Comp.GasHeld = false;
        ent.Comp.BrakeHeld = false;
        ent.Comp.ClutchHeld = false;
        ent.Comp.HandbrakeHeld = false;
        ent.Comp.HandbrakeApplication = 1;
        ent.Comp.Throttle = 0;
        ent.Comp.Brake = 0;
        ent.Comp.Clutch = 0;
        ent.Comp.SteeringHeld = false;
        ent.Comp.SteeringTarget = 0;
        ent.Comp.ReverseArmed = false;
        if (_prototypes.TryIndex(ent.Comp.Handling, out var tuning) && tuning.Automatic)
            ent.Comp.Selector = NCVehicleSelector.Park;
        ent.Comp.Gear = 0;
        ent.Comp.LeverRow = 0;
        _ui.CloseUi(ent.Owner, NCVehicleUiKey.Driver, user);
        Dirty(ent);
    }

    private void OnUiClosed(Entity<NCVehicleDriveComponent> ent, ref BoundUIClosedEvent args)
    {
        if (ent.Comp.Driver != args.Actor)
            return;
        ent.Comp.GasHeld = false;
        ent.Comp.BrakeHeld = false;
        ent.Comp.ClutchHeld = false;
        Dirty(ent);
        ent.Comp.SteeringHeld = false;
    }

    private void OnTerminating(Entity<NCVehicleDriveComponent> ent, ref EntityTerminatingEvent args)
        => Evacuate(ent);

    private void OnShutdown(Entity<NCVehicleDriveComponent> ent, ref NCVehicleDriveShutdownEvent args)
        => Evacuate(ent);

    private void Evacuate(Entity<NCVehicleDriveComponent> ent)
    {
        // There is no surviving destination during world teardown. Normal recursive deletion owns that case.
        if (Transform(ent).MapUid is not { } map || TerminatingOrDeleted(map))
            return;
        // Eject before container shutdown so deleting the vehicle cannot delete its driver.
        if (ent.Comp.Driver is { } driver && Exists(driver))
            TryExit(ent, driver, true);
        // Use actual containers, not a prototype that may have been removed by hot reload.
        if (TryComp<ContainerManagerComponent>(ent, out var manager))
            foreach (var (id, seat) in manager.Containers)
                if (id.StartsWith("nc-vehicle-", StringComparison.Ordinal))
                    foreach (var passenger in seat.ContainedEntities.ToArray())
                        TryExit(ent, passenger, true);
    }

    public bool TryToggleBelt(EntityUid uid, EntityUid user)
    {
        if (!_blocker.CanConsciouslyPerformAction(user) ||
            !TryComp<NCVehicleOccupantComponent>(user, out var occupant) || occupant.Vehicle != uid ||
            !TryGetChassis(uid, out var chassis) || !chassis!.Seats.TryGetValue(occupant.Seat, out var seat) || !seat.HasBelt)
            return false;
        occupant.Belted = !occupant.Belted;
        Dirty(user, occupant);
        return true;
    }

    private bool TryGetChassis(EntityUid uid, out NCVehicleChassisPrototype? chassis)
    {
        chassis = null;
        return TryComp<NCVehicleComponent>(uid, out var vehicle) && _prototypes.TryIndex(vehicle.Chassis, out chassis);
    }
}
