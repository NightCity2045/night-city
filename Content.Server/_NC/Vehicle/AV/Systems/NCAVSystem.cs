// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Numerics;
using Content.Server._NC.Skill;
using Content.Server._NC.Vehicle.AV.Components;
using Content.Server._NC.ZLevels.Core;
using Content.Server.Shuttles.Components;
using Content.Server.Shuttles.Systems;
using Content.Shared._NC.Skill;
using Content.Shared._NC.Vehicle.AV.Components;
using Content.Shared._NC.ZLevels.Core.Components;
using Content.Shared._NC.ZLevels.Core.EntitySystems;
using Content.Shared.UserInterface;
using Content.Shared.Camera;
using Content.Shared.Doors.Components;
using Content.Shared.Movement.Systems;
using Content.Shared.Power.EntitySystems;
using Content.Shared.Shuttles.Components;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Physics;
using Robust.Shared.Prototypes;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Events;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Timing;

namespace Content.Server._NC.Vehicle.AV.Systems;

/// <summary>
/// Simulates server-authoritative vectored lift for AV grids, including planar movement and Z transitions.
/// </summary>
public sealed partial class NCAVSystem : EntitySystem
{
    private static readonly ProtoId<NCSkillPrototype> PilotSkill = "NCAVPilot"; // NC

    private const float HeightEpsilon = 0.001f;
    private const float TileProbeHalfSize = 0.05f;

    /// <summary>How long an AV is held between maps while it crosses a level boundary, in seconds.</summary>
    private const float LevelTransitionTime = 0.35f;

    [Dependency] private NCSharedZLevelsSystem _zLevels = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private NCSkillSystem _skills = default!; // NC
    [Dependency] private SharedMapSystem _maps = default!;
    [Dependency] private SharedPhysicsSystem _physics = default!;
    [Dependency] private SharedPowerReceiverSystem _power = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private ShuttleSystem _shuttles = default!;
    [Dependency] private NCZGridMotionSystem _gridMotion = default!;
    [Dependency] private IGameTiming _motionTiming = default!;

    [Dependency] private EntityQuery<MapGridComponent> _gridQuery = default!;
    [Dependency] private EntityQuery<PhysicsComponent> _physicsQuery = default!;

    private readonly HashSet<EntityUid> _avs = [];
    private readonly HashSet<EntityUid> _lifters = [];
    private readonly HashSet<EntityUid> _pilots = [];
    private readonly Dictionary<EntityUid, float> _availableLift = [];
    private readonly Dictionary<EntityUid, int> _verticalInput = [];
    private readonly Dictionary<EntityUid, Vector2> _planarInput = [];
    private readonly Dictionary<EntityUid, float> _angularInput = [];
    private readonly Dictionary<EntityUid, int> _pendingTransitions = [];
    private readonly Dictionary<EntityUid, (Vector2 Linear, float Angular)> _carriedVelocity = [];
    private readonly List<(EntityUid Uid, int Offset)> _transitionScratch = [];
    private readonly HashSet<Entity<PhysicsComponent>> _obstacleQuery = [];
    private readonly HashSet<EntityUid> _currentObstacles = [];
    private readonly HashSet<EntityUid> _candidateObstacles = [];
    private List<Entity<MapGridComponent>> _gridScratch = [];

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<NCAVComponent, ComponentStartup>(OnAVStartup);
        SubscribeLocalEvent<NCAVComponent, ComponentShutdown>(OnAVShutdown);
        SubscribeLocalEvent<NCAVComponent, PreventCollideEvent>(OnPreventCollide);
        SubscribeLocalEvent<NCAVLifterComponent, ComponentStartup>(OnLifterStartup);
        SubscribeLocalEvent<NCAVLifterComponent, ComponentShutdown>(OnLifterShutdown);
        SubscribeLocalEvent<NCAVPilotComponent, ComponentStartup>(OnPilotStartup);
        SubscribeLocalEvent<NCAVPilotComponent, ComponentShutdown>(OnPilotShutdown);
        SubscribeLocalEvent<PilotComponent, GetEyePvsScaleEvent>(OnPilotPvsScale);
        SubscribeLocalEvent<NCAVAvionicsComponent, ActivatableUIOpenAttemptEvent>(OnPilotConsoleOpenAttempt); // NC
        SubscribeLocalEvent<PhysicsUpdateBeforeSolveEvent>(OnPhysicsStep);
        InitializeCrash();
    }

    private void OnAVStartup(Entity<NCAVComponent> ent, ref ComponentStartup args)
    {
        if (!_gridQuery.HasComp(ent))
            return;

        _avs.Add(ent);
        EnsureComp<PreventFTLComponent>(ent);

        // A placed AV starts landed. Shuttle movement is enabled only after lift exceeds weight.
        if (!ent.Comp.Airborne && TryComp<ShuttleComponent>(ent, out var shuttle))
        {
            shuttle.Enabled = false;
            _shuttles.Disable(ent);
        }
    }

    private void OnAVShutdown(Entity<NCAVComponent> ent, ref ComponentShutdown args)
    {
        _gridMotion.Cancel(ent);
        _avs.Remove(ent);
        _availableLift.Remove(ent);
        _verticalInput.Remove(ent);
        _planarInput.Remove(ent);
        _angularInput.Remove(ent);
        _pendingTransitions.Remove(ent);
        _carriedVelocity.Remove(ent);
        _fallSpin.Remove(ent);
    }

    private void OnLifterStartup(Entity<NCAVLifterComponent> ent, ref ComponentStartup args) => _lifters.Add(ent);
    private void OnLifterShutdown(Entity<NCAVLifterComponent> ent, ref ComponentShutdown args) => _lifters.Remove(ent);
    // NC: the pilot console opens only for someone with the AV piloting skill.
    private void OnPilotConsoleOpenAttempt(EntityUid uid, NCAVAvionicsComponent avionics, ActivatableUIOpenAttemptEvent args)
    {
        if (args.Cancelled)
            return;

        if (args.Silent ? !_skills.Permits(PilotSkill, args.User) : !_skills.TryUse(PilotSkill, uid, args.User))
            args.Cancel();
    }

    private void OnPilotStartup(Entity<NCAVPilotComponent> ent, ref ComponentStartup args) => _pilots.Add(ent);
    private void OnPilotShutdown(Entity<NCAVPilotComponent> ent, ref ComponentShutdown args) => _pilots.Remove(ent);

    /// <summary>Keeps world updates in range of the AV pilot's zoomed-out view.</summary>
    private void OnPilotPvsScale(Entity<PilotComponent> ent, ref GetEyePvsScaleEvent args)
    {
        if (ent.Comp.Console is not { } console ||
            !TryComp<ShuttleConsoleComponent>(console, out var controls) ||
            Transform(console).GridUid is not { } grid ||
            !HasComp<NCAVComponent>(grid))
            return;

        args.Scale += MathF.Max(0f, MathF.Max(controls.Zoom.X, controls.Zoom.Y) - 1f);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        // Moving a complete grid between maps mutates its transform tree. Do it outside the physics solve callback,
        // where map-change reactions are allowed to update child entities safely.
        _transitionScratch.Clear();
        foreach (var transition in _pendingTransitions)
            _transitionScratch.Add((transition.Key, transition.Value));
        _pendingTransitions.Clear();

        foreach (var (uid, offset) in _transitionScratch)
            ProcessLevelTransition(uid, offset);

        _transitionScratch.Clear();
        foreach (var uid in _avs)
        {
            if (TryComp<NCZGridMotionComponent>(uid, out var motion) && _motionTiming.CurTime >= motion.ArrivesAt)
                _transitionScratch.Add((uid, motion.Direction));
        }
        foreach (var (uid, offset) in _transitionScratch)
            CompleteLevelTransition(uid, offset);

        UpdateAudio();
        UpdateMechanics();
        UpdateBurnouts();
        UpdatePilotViews();
    }

    /// <summary>Updates the vertical input for a pilot only when their console belongs to an AV grid.</summary>
    public void SetPilotInput(EntityUid pilotUid, NCAVButtons button, bool pressed)
    {
        if (!TryComp<PilotComponent>(pilotUid, out var pilot) ||
            pilot.Console is not { } console ||
            Transform(console).GridUid is not { } grid ||
            !HasComp<NCAVComponent>(grid))
        {
            RemComp<NCAVPilotComponent>(pilotUid);
            return;
        }

        var input = EnsureComp<NCAVPilotComponent>(pilotUid);
        input.AV = grid;

        if (pressed)
            input.HeldButtons |= button;
        else
            input.HeldButtons &= ~button;
    }

    private void OnPhysicsStep(ref PhysicsUpdateBeforeSolveEvent args)
    {
        if (args.Prediction || !float.IsFinite(args.DeltaTime) || args.DeltaTime <= 0f)
            return;

        AggregateLift();
        AggregatePilotInput();

        foreach (var uid in _avs)
        {
            if (IsPaused(uid) ||
                !TryComp<NCAVComponent>(uid, out var av) ||
                !_physicsQuery.TryComp(uid, out var body) ||
                !_gridQuery.TryComp(uid, out var grid))
            {
                continue;
            }

            var lift = _availableLift.GetValueOrDefault(uid);
            var input = Math.Clamp(_verticalInput.GetValueOrDefault(uid), -1, 1);
            var liftChanged = !av.AvailableLift.Equals(lift);

            if (liftChanged)
                av.AvailableLift = lift;

            if (_pendingTransitions.ContainsKey(uid) || HasComp<NCZGridMotionComponent>(uid))
            {
                if (liftChanged)
                    Dirty(uid, av);
                continue;
            }

            if (!av.Airborne)
            {
                if (input > 0 && lift > body.Mass * av.Gravity)
                    TakeOff((uid, av), body);
                else
                {
                    EnsureLanded((uid, av), body);
                    if (liftChanged)
                        Dirty(uid, av);
                    continue;
                }
            }

            SimulatePlanar((uid, av), (uid, grid), body, lift, args.DeltaTime);
            SimulateVertical((uid, av), (uid, grid), body, input, lift, args.DeltaTime);
        }
    }

    private void AggregateLift()
    {
        _availableLift.Clear();

        foreach (var uid in _lifters)
        {
            if (!TryComp<NCAVLifterComponent>(uid, out var lifter) ||
                lifter.Lift <= 0f ||
                !float.IsFinite(lifter.Lift))
            {
                continue;
            }

            var xform = Transform(uid);
            if (!xform.Anchored || xform.GridUid is not { } grid || !HasComp<NCAVComponent>(grid) || !_power.IsPowered(uid) ||
                _dry.Contains(grid))
                continue;

            _availableLift[grid] = _availableLift.GetValueOrDefault(grid) + lifter.Lift * FanCondition(uid, lifter);
        }
    }

    private void AggregatePilotInput()
    {
        _verticalInput.Clear();
        _planarInput.Clear();
        _angularInput.Clear();

        // Stale vertical input of people who left an AV console.
        foreach (var uid in _pilots)
        {
            if (!TryComp<NCAVPilotComponent>(uid, out var stale))
                continue;

            if (!TryComp<PilotComponent>(uid, out var seated) || seated.Console is not { } seatedConsole ||
                Transform(seatedConsole).GridUid != stale.AV)
            {
                stale.AV = null;
                stale.HeldButtons = NCAVButtons.None;
            }
        }

        // Every pilot at an AV console steers it, whether or not they have touched the vertical keys yet.
        var pilots = EntityQueryEnumerator<PilotComponent>();
        while (pilots.MoveNext(out var uid, out var pilot))
        {
            if (pilot.Console is not { } console ||
                Transform(console).GridUid is not { } currentGrid ||
                !HasComp<NCAVComponent>(currentGrid))
            {
                continue;
            }

            var av = currentGrid;
            var held = TryComp<NCAVPilotComponent>(uid, out var input) && input.AV == av
                ? input.HeldButtons
                : NCAVButtons.None;

            var direction = 0;
            if ((held & NCAVButtons.Ascend) != 0)
                direction++;
            if ((held & NCAVButtons.Descend) != 0)
                direction--;

            _verticalInput[av] = _verticalInput.GetValueOrDefault(av) + direction;

            // Shuttle input is relative to the console orientation, so rotated cockpits retain intuitive controls.
            var planar = Vector2.Zero;
            if ((pilot.HeldButtons & ShuttleButtons.StrafeLeft) != 0)
                planar.X--;
            if ((pilot.HeldButtons & ShuttleButtons.StrafeRight) != 0)
                planar.X++;
            if ((pilot.HeldButtons & ShuttleButtons.StrafeUp) != 0)
                planar.Y++;
            if ((pilot.HeldButtons & ShuttleButtons.StrafeDown) != 0)
                planar.Y--;

            _planarInput[av] = _planarInput.GetValueOrDefault(av) + Transform(console).LocalRotation.RotateVec(planar);

            var rotation = 0f;
            if ((pilot.HeldButtons & ShuttleButtons.RotateLeft) != 0)
                rotation--;
            if ((pilot.HeldButtons & ShuttleButtons.RotateRight) != 0)
                rotation++;

            _angularInput[av] = _angularInput.GetValueOrDefault(av) + rotation;
        }
    }

    private void SimulatePlanar(
        Entity<NCAVComponent> ent,
        Entity<MapGridComponent> grid,
        PhysicsComponent body,
        float availableLift,
        float deltaTime)
    {
        // Horizontal control comes from tilting the powered lift vector. Partial lift provides proportionally
        // weaker control, while a complete power loss leaves the AV ballistic until it lands.
        var hoverLift = Math.Max(body.Mass * ent.Comp.Gravity, 0.001f);
        var avionics = AvionicsFactor(ent);
        var deficit = LiftDeficit(ent.Comp, body, availableLift);
        // A falling AV has nothing to stabilise it with.
        var stabilised = avionics >= StabilisationThreshold && deficit <= 0f;
        var controlAuthority = Math.Clamp(availableLift / hoverLift, 0f, 1f) * (0.35f + 0.65f * avionics);
        var worldRotation = _transform.GetWorldRotation(ent);

        var planarInput = _planarInput.GetValueOrDefault(ent);
        if (planarInput.LengthSquared() > 1f)
            planarInput = Vector2.Normalize(planarInput);

        // An AV flies on vectored lift and air, not on thrusters in vacuum: thrust is strongest forward, the hull
        // carries its momentum against quadratic drag, sideways drift bleeds into the heading through the turns, and a
        // released stick only stabilises it gently.
        var comp = ent.Comp;
        var maxSpeed = Math.Max(comp.MaxPlanarSpeed, 0.01f);
        var thrust = Math.Max(comp.PlanarAcceleration, 0f) * controlAuthority;
        var localVelocity = (-worldRotation).RotateVec(body.LinearVelocity);
        var localThrust = new Vector2(
            planarInput.X * thrust * comp.StrafeFactor,
            planarInput.Y * thrust * (planarInput.Y < 0 ? comp.ReverseFactor : 1f));
        // Drag balances full forward thrust exactly at the top speed.
        var dragCoefficient = Math.Max(comp.PlanarAcceleration, 0.01f) / (maxSpeed * maxSpeed);
        // A wreck without lift keeps its way much longer: it drops through the air instead of flying against it.
        dragCoefficient *= 1f - (1f - Math.Clamp(comp.FallDragFactor, 0f, 1f)) * deficit;
        var speed = localVelocity.Length();
        var drag = speed > 0f ? -localVelocity * (dragCoefficient * speed) : Vector2.Zero;
        var nextLocalVelocity = localVelocity + (localThrust + drag) * deltaTime;
        // Side slip turns into the heading the faster the AV flies forward.
        var grip = (stabilised ? comp.SideSlipDamping : comp.SideSlipDamping * 0.3f) * Math.Clamp(MathF.Abs(nextLocalVelocity.Y) / maxSpeed + 0.25f, 0f, 1f);
        // A falling wreck has no lift to bite into the air: it keeps its line while it spins.
        if (planarInput.X == 0f && deficit <= 0f)
        {
            var slip = nextLocalVelocity.X * Math.Min(1f, grip * deltaTime);
            nextLocalVelocity.X -= slip;
            nextLocalVelocity.Y += MathF.CopySign(MathF.Abs(slip) * 0.5f, nextLocalVelocity.Y);
        }

        if (planarInput == Vector2.Zero && stabilised)
            nextLocalVelocity = MoveTowards(nextLocalVelocity, Vector2.Zero, Math.Max(comp.IdleDamping, 0f) * deltaTime);
        if (nextLocalVelocity.Length() > maxSpeed * 1.1f)
            nextLocalVelocity = Vector2.Normalize(nextLocalVelocity) * maxSpeed * 1.1f;
        var nextWorldVelocity = worldRotation.RotateVec(nextLocalVelocity);

        // Yaw builds up and dies down slowly; a moving AV turns a little quicker, as its fins bite into the air.
        var angularInput = Math.Clamp(_angularInput.GetValueOrDefault(ent), -1f, 1f);
        var forwardShare = Math.Clamp(MathF.Abs(nextLocalVelocity.Y) / maxSpeed, 0f, 1f);
        var targetAngularVelocity = -angularInput * Math.Max(comp.MaxAngularSpeed, 0f) * (0.75f + 0.25f * forwardShare);
        var angularRate = angularInput == 0f
            ? Math.Max(comp.AngularDamping, 0f) * (stabilised ? 1f : 0.25f)
            : Math.Max(comp.AngularAcceleration, 0f) * controlAuthority;
        var nextAngularVelocity = MoveTowards(body.AngularVelocity, targetAngularVelocity, angularRate * deltaTime);
        // Without lift the hull spins up, the less lift the faster, and the rudder only partly holds it.
        if (deficit > 0f)
        {
            nextAngularVelocity = MoveTowards(nextAngularVelocity, nextAngularVelocity + FallSpin(ent, deficit),
                ent.Comp.FallSpinAcceleration * deficit * deltaTime);
        }

        var requested = nextWorldVelocity;
        ResolveObstacleVelocity(ent, grid, ref nextWorldVelocity, ref nextAngularVelocity, deltaTime);
        // Speed the obstacles took away is the crash; past a scrape it damages the AV.
        Crash(ent, (requested - nextWorldVelocity).Length());
        _physics.SetLinearVelocity(ent, nextWorldVelocity, body: body);
        _physics.SetAngularVelocity(ent, nextAngularVelocity, body: body);
    }

    /// <summary>
    /// Grid fixtures only collide with other grid tiles in Robust. Sweep the occupied AV footprint against hard,
    /// anchored structures so flight ignores the ground plane while walls, windows, and doors remain solid.
    /// </summary>
    private void ResolveObstacleVelocity(
        Entity<NCAVComponent> ent,
        Entity<MapGridComponent> grid,
        ref Vector2 linearVelocity,
        ref float angularVelocity,
        float deltaTime)
    {
        var position = _transform.GetWorldPosition(ent);
        var rotation = _transform.GetWorldRotation(ent);
        var mapId = Transform(ent).MapID;

        CollectFlightObstacles(ent, grid, mapId, position, rotation, _currentObstacles);

        // Resolve rotation separately so turning into a wall does not suppress safe translation away from it.
        if (angularVelocity != 0f &&
            SweepHitsNewObstacle(ent, grid, mapId, position, rotation, Vector2.Zero, angularVelocity, deltaTime))
        {
            angularVelocity = 0f;
        }

        if (linearVelocity == Vector2.Zero ||
            !SweepHitsNewObstacle(ent, grid, mapId, position, rotation, linearVelocity, angularVelocity, deltaTime))
        {
            return;
        }

        // Test world axes independently to let the AV slide along a wall instead of stopping dead on contact.
        var resolvedVelocity = Vector2.Zero;
        var first = MathF.Abs(linearVelocity.X) >= MathF.Abs(linearVelocity.Y)
            ? new Vector2(linearVelocity.X, 0f)
            : new Vector2(0f, linearVelocity.Y);
        var second = linearVelocity - first;

        if (!SweepHitsNewObstacle(ent, grid, mapId, position, rotation, first, angularVelocity, deltaTime))
            resolvedVelocity = first;

        var intermediatePosition = position + resolvedVelocity * deltaTime;
        var intermediateRotation = rotation + angularVelocity * deltaTime;
        if (!SweepHitsNewObstacle(ent, grid, mapId, intermediatePosition, intermediateRotation, second, 0f, deltaTime))
            resolvedVelocity += second;

        linearVelocity = resolvedVelocity;
    }

    private bool SweepHitsNewObstacle(
        Entity<NCAVComponent> ent,
        Entity<MapGridComponent> grid,
        MapId mapId,
        Vector2 position,
        Angle rotation,
        Vector2 linearVelocity,
        float angularVelocity,
        float deltaTime)
    {
        var linearTravel = linearVelocity.Length() * deltaTime;
        var turnRadius = grid.Comp.LocalAABB.Size.Length() * 0.5f;
        var angularTravel = MathF.Abs(angularVelocity) * deltaTime * turnRadius;
        var sweepStep = Math.Max(ent.Comp.CollisionSweepStep, 0.05f);
        var steps = Math.Max(1, (int) MathF.Ceiling(Math.Max(linearTravel, angularTravel) / sweepStep));

        for (var i = 1; i <= steps; i++)
        {
            var fraction = i / (float) steps;
            var samplePosition = position + linearVelocity * deltaTime * fraction;
            var sampleRotation = rotation + angularVelocity * deltaTime * fraction;
            CollectFlightObstacles(ent, grid, mapId, samplePosition, sampleRotation, _candidateObstacles);

            foreach (var obstacle in _candidateObstacles)
            {
                // Existing overlap is ignored so an AV affected by the old bug can still fly back out.
                if (!_currentObstacles.Contains(obstacle))
                    return true;
            }
        }

        return false;
    }

    private void CollectFlightObstacles(
        Entity<NCAVComponent> ent,
        Entity<MapGridComponent> grid,
        MapId mapId,
        Vector2 position,
        Angle rotation,
        HashSet<EntityUid> obstacles)
    {
        obstacles.Clear();
        var inset = Math.Clamp(ent.Comp.CollisionInset, 0f, grid.Comp.TileSize * 0.49f);

        foreach (var tile in _maps.GetAllTiles(grid, grid.Comp))
        {
            var localBounds = _lookup.GetLocalBounds(tile.GridIndices, grid.Comp.TileSize).Enlarged(-inset);
            var worldCenter = position + rotation.RotateVec(localBounds.Center);
            var worldBounds = Box2.CenteredAround(worldCenter, localBounds.Size);
            var rotatedBounds = new Box2Rotated(worldBounds, rotation, worldCenter);

            _obstacleQuery.Clear();
            _lookup.GetEntitiesIntersecting(mapId, rotatedBounds, _obstacleQuery, LookupFlags.Static);

            foreach (var obstacle in _obstacleQuery)
            {
                var obstacleTransform = Transform(obstacle);
                if (obstacle.Owner == ent.Owner ||
                    obstacleTransform.GridUid == ent.Owner ||
                    !obstacleTransform.Anchored ||
                    !obstacle.Comp.CanCollide ||
                    !obstacle.Comp.Hard ||
                    (obstacle.Comp.CollisionLayer & (int) ent.Comp.ObstacleCollisionMask) == 0)
                {
                    continue;
                }

                obstacles.Add(obstacle);
            }
        }
    }

    private static Vector2 MoveTowards(Vector2 current, Vector2 target, float maxDelta)
    {
        var difference = target - current;
        if (difference.LengthSquared() <= maxDelta * maxDelta)
            return target;

        return current + Vector2.Normalize(difference) * maxDelta;
    }

    private static float MoveTowards(float current, float target, float maxDelta)
    {
        if (MathF.Abs(target - current) <= maxDelta)
            return target;

        return current + MathF.CopySign(maxDelta, target - current);
    }

    internal void TakeOff(Entity<NCAVComponent> ent, PhysicsComponent body)
    {
        ent.Comp.Airborne = true;
        ent.Comp.Height = Math.Max(ent.Comp.Height, HeightEpsilon);
        ent.Comp.LandingBlocked = false;

        if (TryComp<ShuttleComponent>(ent, out var shuttle))
        {
            shuttle.Enabled = true;
            _shuttles.Enable(ent, component: body, shuttle: shuttle);
        }

        Dirty(ent, ent.Comp);
    }

    private void EnsureLanded(Entity<NCAVComponent> ent, PhysicsComponent body)
    {
        ent.Comp.LandingBlocked = false;

        if (!TryComp<ShuttleComponent>(ent, out var shuttle) ||
            (!shuttle.Enabled && body.BodyType == BodyType.Static))
        {
            return;
        }

        // Component startup order is not guaranteed when a serialized AV grid loads.
        // Reassert the landed body state if the ordinary shuttle startup enabled it later.
        shuttle.Enabled = false;
        _shuttles.Disable(ent, component: body);
    }

    private void SimulateVertical(
        Entity<NCAVComponent> ent,
        Entity<MapGridComponent> grid,
        PhysicsComponent body,
        int input,
        float availableLift,
        float deltaTime)
    {
        var mass = Math.Max(body.Mass, 0.001f);

        // A blocked-landing warning remains latched until the pilot climbs away or a later landing succeeds.
        if (input > 0)
            ent.Comp.LandingBlocked = false;

        var maxVertical = Math.Max(ent.Comp.MaxVerticalSpeed, 0f);
        var deficit = LiftDeficit(ent.Comp, body, availableLift);
        SetFalling(ent, deficit > 0f);
        if (deficit > 0f)
        {
            // The fans cannot hold it: it falls faster and faster whatever the pilot does, down to the floor of its
            // level; once it drops through a level boundary it falls one level per FallLevelTime.
            var fastest = ent.Comp.FallThroughLevels
                ? LevelFallSpeed(ent.Comp)
                : Math.Max(ent.Comp.MaxFallSpeed, maxVertical);
            ent.Comp.VerticalVelocity = Math.Clamp(
                ent.Comp.VerticalVelocity - Math.Max(ent.Comp.FallAcceleration, 0f) * deficit * deltaTime,
                -fastest,
                maxVertical);
            // Weighted by the missing lift, so a slow fall reaches the impact a free fall of the same height would.
            if (ent.Comp.VerticalVelocity < 0f)
                ent.Comp.FallDistance += -ent.Comp.VerticalVelocity * deltaTime * deficit;
        }
        else
        {
            var targetVelocity = input * maxVertical;
            var desiredAcceleration = (targetVelocity - ent.Comp.VerticalVelocity) * Math.Max(ent.Comp.VerticalResponse, 0f);
            var requestedLift = Math.Max(0f, mass * (ent.Comp.Gravity + desiredAcceleration));
            var actualAcceleration = Math.Min(availableLift, requestedLift) / mass - ent.Comp.Gravity;

            // Fans that catch a fall only brake it as hard as they can.
            var floor = Math.Min(-maxVertical, ent.Comp.VerticalVelocity + Math.Max(ent.Comp.FallAcceleration, 0f) * deltaTime);
            ent.Comp.VerticalVelocity = Math.Clamp(ent.Comp.VerticalVelocity + actualAcceleration * deltaTime, floor, maxVertical);
        }
        ent.Comp.Height += ent.Comp.VerticalVelocity * deltaTime;

        if (ent.Comp.Height >= 1f)
        {
            if (CanEnterAdjacentLevel(grid, 1))
            {
                ent.Comp.Height = 1f - HeightEpsilon;
                ent.Comp.LandingBlocked = false;
                _pendingTransitions[ent] = 1;
            }
            else
            {
                ent.Comp.Height = 1f - HeightEpsilon;
                ent.Comp.VerticalVelocity = Math.Min(0f, ent.Comp.VerticalVelocity);
            }
        }
        else if (ent.Comp.Height <= 0f)
        {
            if (CanLand(grid))
            {
                Land(ent, body);
            }
            else if (!HasAnySupport(grid) && CanEnterAdjacentLevel(grid, -1, wreck: ent.Comp.Falling))
            {
                ent.Comp.Height = HeightEpsilon;
                ent.Comp.LandingBlocked = false;
                _pendingTransitions[ent] = -1;
            }
            else if (ent.Comp.Falling && CanCrashDown(grid))
            {
                // A falling wreck comes down where it is, through whatever stands under it.
                Land(ent, body);
            }
            else
            {
                if (ent.Comp.Falling)
                    CrashOntoAV(ent, ImpactSpeed(ent.Comp));

                ent.Comp.Height = HeightEpsilon;
                ent.Comp.VerticalVelocity = Math.Max(0f, ent.Comp.VerticalVelocity);
                ent.Comp.LandingBlocked = true;
            }
        }

        Dirty(ent, ent.Comp);
    }

    private void ProcessLevelTransition(EntityUid uid, int offset)
    {
        if (!TryComp<NCAVComponent>(uid, out var av) ||
            !av.Airborne ||
            !_gridQuery.TryComp(uid, out var grid) ||
            !CanEnterAdjacentLevel((uid, grid), offset, wreck: av.Falling) ||
            !_gridMotion.TryStart(uid, offset, TimeSpan.FromSeconds(LevelTransitionTime)))
        {
            // Failed: hold height at the boundary instead of slipping through it.
            if (av != null)
            {
                av.VerticalVelocity = 0f;
                av.LandingBlocked = offset < 0;
                Dirty(uid, av);
            }

            return;
        }

        // The grid is unsimulated between maps; it must not drift there unchecked. Its way is kept for the level
        // it comes out on.
        if (_physicsQuery.TryComp(uid, out var body))
        {
            _carriedVelocity[uid] = (body.LinearVelocity, body.AngularVelocity);
            _physics.SetLinearVelocity(uid, Vector2.Zero, body: body);
            _physics.SetAngularVelocity(uid, 0f, body: body);
        }
    }

    private void CompleteLevelTransition(EntityUid uid, int offset)
    {
        if (!TryComp<NCAVComponent>(uid, out var av) || !_gridQuery.TryComp(uid, out var grid))
        {
            _gridMotion.Cancel(uid);
            return;
        }
        var carried = _carriedVelocity.Remove(uid, out var way) ? way : default;
        if (!CanEnterAdjacentLevel((uid, grid), offset, wreck: av.Falling) || !_gridMotion.TryComplete(uid))
        {
            _gridMotion.Cancel(uid);
            av.VerticalVelocity = 0f;
            av.LandingBlocked = offset < 0;
            Dirty(uid, av);
            return;
        }

        // Preserve the continuous altitude convention after crossing a discrete Z-level boundary.
        av.Height = offset > 0 ? HeightEpsilon : 1f - HeightEpsilon;
        if (offset < 0 && av.Falling)
        {
            // From here on the wreck falls one level per FallLevelTime.
            av.FallThroughLevels = true;
            av.VerticalVelocity = Math.Max(av.VerticalVelocity, -LevelFallSpeed(av));
        }

        av.LandingBlocked = false;
        Dirty(uid, av);

        // It comes out on the new level still on its way.
        if (_physicsQuery.TryComp(uid, out var body))
        {
            _physics.SetLinearVelocity(uid, carried.Linear, body: body);
            _physics.SetAngularVelocity(uid, carried.Angular, body: body);
        }
    }

    private void Land(Entity<NCAVComponent> ent, PhysicsComponent body)
    {
        var impactSpeed = ImpactSpeed(ent.Comp);
        var crash = impactSpeed >= ent.Comp.CrashImpactSpeed;
        HardLanding(ent, impactSpeed);
        SetFalling(ent, false);
        ent.Comp.Airborne = false;
        ent.Comp.Height = 0f;
        ent.Comp.VerticalVelocity = 0f;
        ent.Comp.LandingBlocked = false;

        _physics.SetLinearVelocity(ent, Vector2.Zero, body: body);
        _physics.SetAngularVelocity(ent, 0f, body: body);

        if (TryComp<ShuttleComponent>(ent, out var shuttle))
        {
            shuttle.Enabled = false;
            _shuttles.Disable(ent, component: body);
        }
        // A crash hits harder the faster it came down, and a falling wreck smashes even walls under it.
        CrushUnder(ent, crash ? 1f + impactSpeed - ent.Comp.CrashImpactSpeed : 1f, wreck: crash || CannotSetDownCleanly(ent));
        if (crash)
            CrashImpact(ent, impactSpeed);
    }

    private bool CannotSetDownCleanly(EntityUid av)
    {
        return _gridQuery.TryComp(av, out var grid) && !CanLand((av, grid));
    }

    /// <summary>
    /// A landed AV needs floor below every tile of its own grid, and no wall, window, door or other AV there.
    /// Smaller things in the way (lamps, benches, people) do not stop it: they are crushed when it sets down.
    /// </summary>
    private bool CanLand(Entity<MapGridComponent> avGrid)
    {
        var mapId = Transform(avGrid).MapID;

        foreach (var tile in _maps.GetAllTiles(avGrid, avGrid.Comp))
        {
            var world = _transform.ToMapCoordinates(_maps.GridTileToLocal(avGrid, avGrid.Comp, tile.GridIndices));
            if (world.MapId != mapId || !HasClearSupportAt(avGrid, world.Position, mapId))
                return false;
        }

        return true;
    }

    private bool HasClearSupportAt(EntityUid av, Vector2 worldPosition, MapId mapId)
    {
        _gridScratch.Clear();
        var probe = new Box2(worldPosition - new Vector2(TileProbeHalfSize), worldPosition + new Vector2(TileProbeHalfSize));
        _maps.FindGridsIntersecting(mapId, probe, ref _gridScratch, includeMap: true);

        var supported = false;
        foreach (var candidate in _gridScratch)
        {
            if (candidate.Owner == av)
                continue;

            // Never set down on top of another AV.
            if (HasComp<NCAVComponent>(candidate))
                return false;

            if (!_maps.TryGetTileRef(candidate, candidate.Comp, worldPosition, out var tile) || tile.Tile.IsEmpty)
                continue;

            supported = true;
            if (HasTallObstacle(candidate, tile.GridIndices))
                return false;
        }

        return supported;
    }

    /// <summary>Whether any tile of the AV's footprint is over floor on its own level.</summary>
    private bool HasAnySupport(Entity<MapGridComponent> avGrid)
    {
        var mapId = Transform(avGrid).MapID;
        foreach (var tile in _maps.GetAllTiles(avGrid, avGrid.Comp))
        {
            var world = _transform.ToMapCoordinates(_maps.GridTileToLocal(avGrid, avGrid.Comp, tile.GridIndices)).Position;
            if (HasFloorAt(avGrid, world, mapId))
                return true;
        }

        return false;
    }

    private bool HasFloorAt(EntityUid av, Vector2 worldPosition, MapId mapId)
    {
        _gridScratch.Clear();
        var probe = new Box2(worldPosition - new Vector2(TileProbeHalfSize), worldPosition + new Vector2(TileProbeHalfSize));
        _maps.FindGridsIntersecting(mapId, probe, ref _gridScratch, includeMap: true);
        foreach (var candidate in _gridScratch)
        {
            if (candidate.Owner != av && !HasComp<NCAVComponent>(candidate) &&
                _maps.TryGetTileRef(candidate, candidate.Comp, worldPosition, out var tile) && !tile.Tile.IsEmpty)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Climbing passes through the floor of the level above, so any floor there over the footprint is a ceiling.
    /// Descending passes through this level's floor, which must be open under the whole footprint. On the level it
    /// enters, the AV hovers just under its ceiling or just over its floor, so only walls, windows, doors and other
    /// AVs are in its way.
    /// </summary>
    /// <summary>
    /// Whether the AV can move into the level above or below: climbing needs open sky over every tile, descending
    /// needs open air under every tile of this level and no wall, window or door in the way on the level below.
    /// A falling <paramref name="wreck"/> going down is not held up by walls: it comes down through them and smashes
    /// them when it hits; only another AV under it or a floor on this level stops it.
    /// </summary>
    internal bool CanEnterAdjacentLevel(Entity<MapGridComponent> avGrid, int offset, bool wreck = false)
    {
        var currentMap = Transform(avGrid).MapUid;
        if (currentMap is null ||
            !TryComp<NCZMapComponent>(currentMap, out var zMap) ||
            !_zLevels.TryMapOffset((currentMap.Value, zMap), offset, out var targetMap) ||
            !TryComp<MapComponent>(targetMap, out var targetMapComponent))
        {
            return false;
        }

        var currentMapId = Transform(avGrid).MapID;
        foreach (var tile in _maps.GetAllTiles(avGrid, avGrid.Comp))
        {
            var world = _transform.ToMapCoordinates(_maps.GridTileToLocal(avGrid, avGrid.Comp, tile.GridIndices)).Position;
            if (offset < 0 && HasFloorAt(avGrid, world, currentMapId))
                return false;

            _gridScratch.Clear();
            var probe = new Box2(world - new Vector2(TileProbeHalfSize), world + new Vector2(TileProbeHalfSize));
            _maps.FindGridsIntersecting(targetMapComponent.MapId, probe, ref _gridScratch, includeMap: true);

            foreach (var candidate in _gridScratch)
            {
                if (HasComp<NCAVComponent>(candidate))
                    return false;

                if (!_maps.TryGetTileRef(candidate, candidate.Comp, world, out var targetTile) || targetTile.Tile.IsEmpty)
                    continue;

                if (offset > 0 || !wreck && HasTallObstacle(candidate, targetTile.GridIndices))
                    return false;
            }
        }

        return true;
    }

    private bool HasTallObstacle(Entity<MapGridComponent> grid, Vector2i tile)
    {
        var anchored = _maps.GetAnchoredEntitiesEnumerator(grid, grid.Comp, tile);
        while (anchored.MoveNext(out var uid))
        {
            if (IsTall(uid.Value))
                return true;
        }

        return false;
    }

    /// <summary>Walls, windows and doors stand floor to ceiling; everything else is low enough to crush.</summary>
    private bool IsTall(EntityUid uid)
    {
        return _physicsQuery.TryComp(uid, out var physics) && physics.CanCollide && physics.Hard &&
               (HasComp<OccluderComponent>(uid) || HasComp<DoorComponent>(uid) || _tags.HasAnyTag(uid, WallTag, WindowTag));
    }

    private bool HasHardAnchoredObstacle(Entity<MapGridComponent> grid, Vector2i tile)
    {
        var anchored = _maps.GetAnchoredEntitiesEnumerator(grid, grid.Comp, tile);
        while (anchored.MoveNext(out var uid))
        {
            if (_physicsQuery.TryComp(uid, out var physics) && physics.CanCollide && physics.Hard)
                return true;
        }

        return false;
    }

    private void OnPreventCollide(Entity<NCAVComponent> ent, ref PreventCollideEvent args)
    {
        // Tile grids represent the supporting plane in 2D. Ignore only static grid bodies while airborne;
        // anchored walls and dynamic vehicles remain ordinary colliders.
        if (ent.Comp.Airborne && _gridQuery.HasComp(args.OtherEntity) && args.OtherBody.BodyType == BodyType.Static)
            args.Cancelled = true;
    }
}
