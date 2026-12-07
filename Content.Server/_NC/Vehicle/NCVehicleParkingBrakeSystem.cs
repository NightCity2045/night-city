// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Shared._NC.Vehicle.Components;
using Content.Shared.Mobs.Components;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Events;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Timing;

namespace Content.Server._NC.Vehicle;

/// <summary>
/// A parked car stands on its wheels like a wall stands on the floor. Walking characters are kinematic bodies that
/// shove any dynamic body out of their way however heavy it is, so an empty car at rest is turned into a static body:
/// people walk into it and stop. It becomes dynamic again the moment anything should move it: someone takes the wheel,
/// the engine runs, a tow cable or winch is hooked on, or another vehicle or heavy body crashes into it.
/// A car on a workshop lift is left to the lift.
/// </summary>
public sealed partial class NCVehicleParkingBrakeSystem : EntitySystem
{
    /// <summary>How long an empty car has to stand still before it is parked.</summary>
    private static readonly TimeSpan SettleTime = TimeSpan.FromSeconds(1);

    /// <summary>How long a car knocked loose by a crash stays free to roll before it can park again.</summary>
    private static readonly TimeSpan ImpactGrace = TimeSpan.FromSeconds(3);

    private const float RestSpeed = 0.05f;
    private const float RestAngularSpeed = 0.05f;

    /// <summary>Closing speed of a non-person body that knocks a parked car loose.</summary>
    private const float ImpactSpeed = 1f;

    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedPhysicsSystem _physics = default!;

    /// <summary>Cars this system made static; a static car it did not park (a lift) is never touched.</summary>
    private readonly HashSet<EntityUid> _parked = new();

    private readonly Dictionary<EntityUid, TimeSpan> _restingSince = new();
    private readonly Dictionary<EntityUid, TimeSpan> _looseUntil = new();

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<NCVehicleDriveComponent, StartCollideEvent>(OnCollide);
    }

    /// <summary>Whether this system holds the car parked as a static body.</summary>
    public bool IsParked(EntityUid uid) => _parked.Contains(uid);

    /// <summary>Lets a parked car roll again right away, for whatever is about to move it.</summary>
    public void Release(EntityUid uid)
    {
        if (!_parked.Remove(uid))
            return;

        _restingSince.Remove(uid);
        if (!TryComp<PhysicsComponent>(uid, out var body) || body.BodyType != BodyType.Static)
            return;

        _physics.SetBodyType(uid, BodyType.Dynamic, body: body);
        _physics.WakeBody(uid, body: body);
    }

    private void OnCollide(Entity<NCVehicleDriveComponent> ent, ref StartCollideEvent args)
    {
        if (!_parked.Contains(ent) || !args.OtherFixture.Hard || HasComp<MobStateComponent>(args.OtherEntity) ||
            args.OtherBody.BodyType == BodyType.Static)
        {
            return;
        }

        if (args.OtherBody.LinearVelocity.Length() < ImpactSpeed)
            return;

        // A car or a heavy body crashed into it: from the next tick the contact pushes it like any other dynamic
        // body. The body type is not changed here, in the middle of the physics contact pass.
        _looseUntil[ent] = _timing.CurTime + ImpactGrace;
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        var now = _timing.CurTime;
        // Deleted cars are dropped here; the drive system already owns the vehicle's shutdown event.
        _parked.RemoveWhere(uid => TerminatingOrDeleted(uid));
        var query = EntityQueryEnumerator<NCVehicleDriveComponent, PhysicsComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var drive, out var body, out var xform))
        {
            if (TryComp<NCVehicleAssemblyComponent>(uid, out var assembly) && assembly.Lift != null)
            {
                // The lift owns the body type now; when it lets go the car comes down dynamic.
                _parked.Remove(uid);
                _restingSince.Remove(uid);
                continue;
            }

            // A car that comes back from a saved round still stands static: it is parked, not on a lift.
            if (body.BodyType == BodyType.Static)
                _parked.Add(uid);

            if (IsHeld(uid, drive, now))
            {
                _restingSince.Remove(uid);
                Release(uid);
                continue;
            }

            if (_parked.Contains(uid) || body.BodyType != BodyType.Dynamic || !body.CanCollide ||
                xform.MapUid == null)
            {
                continue;
            }

            if (body.LinearVelocity.Length() > RestSpeed || Math.Abs(body.AngularVelocity) > RestAngularSpeed ||
                drive.HandbrakeApplication < 0.99f)
            {
                _restingSince.Remove(uid);
                continue;
            }

            if (!_restingSince.TryGetValue(uid, out var since))
            {
                _restingSince[uid] = now;
                continue;
            }

            if (now - since < SettleTime)
                continue;

            _restingSince.Remove(uid);
            _physics.SetLinearVelocity(uid, System.Numerics.Vector2.Zero, body: body);
            _physics.SetAngularVelocity(uid, 0f, body: body);
            _physics.SetBodyType(uid, BodyType.Static, body: body);
            _parked.Add(uid);
        }
    }

    /// <summary>Whether something should be able to move the car: a driver, a running engine, a cable or a crash.</summary>
    private bool IsHeld(EntityUid uid, NCVehicleDriveComponent drive, TimeSpan now)
    {
        if (drive.Driver != null || drive.EngineRunning || drive.Cranking || drive.PendingShift != null)
            return true;

        if (TryComp<JointComponent>(uid, out var joints) && joints.JointCount > 0)
            return true;

        if (_looseUntil.TryGetValue(uid, out var loose))
        {
            if (now < loose)
                return true;

            _looseUntil.Remove(uid);
        }

        return false;
    }
}
