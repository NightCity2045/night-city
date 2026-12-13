// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using System.Linq;
using System.Numerics;
using Content.Server._NC.Skill;
using Content.Server._NC.Vehicle.AV.Components;
using Content.Server.Explosion.EntitySystems;
using Content.Shared._NC.Skill;
using Content.Shared._NC.Vehicle.AV.Components;
using Content.Shared._NC.Vehicle.AV.Systems;
using Content.Shared._NC.ZLevels.Core.Components;
using Content.Shared._NC.ZLevels.Core.EntitySystems;
using Content.Shared.Access.Systems;
using Content.Shared.Camera;
using Content.Shared.Movement.Systems;
using Content.Shared.Examine;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Physics;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Physics;
using Robust.Shared.Prototypes;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Timing;

namespace Content.Server._NC.Vehicle.AV.Systems;

/// <summary>
/// The 30 mm nose cannon of Trauma Team and Militech AVs. Across this level a shell flies from the muzzle along the
/// line to the click and bursts on the first wall, vehicle or person in the way; sent down, it passes through open air
/// under the click and bursts on the level below, or on this level's floor if there is one there.
/// </summary>
public sealed partial class NCAVCannonSystem : SharedNCAVCannonSystem
{
    private static readonly ProtoId<NCSkillPrototype> GunnerSkill = "NCAVGunner"; // NC
    private static readonly TimeSpan GunnerCheck = TimeSpan.FromSeconds(0.5);

    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedPhysicsSystem _physics = default!;
    [Dependency] private SharedMapSystem _maps = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private ExplosionSystem _explosions = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private AccessReaderSystem _access = default!;
    [Dependency] private NCSkillSystem _skills = default!; // NC
    [Dependency] private NCSharedZLevelsSystem _zLevels = default!;
    [Dependency] private SharedEyeSystem _eye = default!;
    [Dependency] private SharedContentEyeSystem _contentEye = default!;

    private readonly List<(TimeSpan At, MapCoordinates Where, EntityUid? Cause, EntityUid Console)> _shells = new();
    private TimeSpan _nextCheck;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<NCAVCannonComponent, ActivateInWorldEvent>(OnConsoleActivated);
        SubscribeLocalEvent<NCAVCannonComponent, InteractUsingEvent>(OnConsoleInteractUsing);
        SubscribeLocalEvent<NCAVCannonComponent, ExaminedEvent>(OnConsoleExamined);
        SubscribeLocalEvent<NCAVCannonComponent, ComponentShutdown>(OnConsoleShutdown);
        SubscribeLocalEvent<NCAVGunnerViewComponent, GetEyePvsScaleEvent>(OnGunnerPvsScale);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        var now = _timing.CurTime;

        for (var i = _shells.Count - 1; i >= 0; i--)
        {
            var shell = _shells[i];
            if (shell.At > now)
                continue;

            _shells.RemoveAt(i);
            Burst(shell.Console, shell.Where, shell.Cause);
        }

        if (now < _nextCheck)
            return;

        _nextCheck = now + GunnerCheck;
        var query = EntityQueryEnumerator<NCAVCannonComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var cannon, out var xform))
        {
            if (cannon.Gunner is not { } gunner)
                continue;

            if (TerminatingOrDeleted(gunner) || cannon.HeldControls is not { } held || TerminatingOrDeleted(held) ||
                !_hands.IsHolding(gunner, held) ||
                !_transform.InRange(Transform(gunner).Coordinates, xform.Coordinates, cannon.GunnerRange))
            {
                Release((uid, cannon));
            }
        }
    }

    private void OnConsoleActivated(Entity<NCAVCannonComponent> ent, ref ActivateInWorldEvent args)
    {
        if (args.Handled || !args.Complex)
            return;

        args.Handled = true;
        if (ent.Comp.Gunner == args.User)
        {
            Release(ent);
            return;
        }

        TryTakeControls(ent, args.User);
    }

    /// <summary>Hands the cannon controls to someone with the crew's access sitting down at the console.</summary>
    public bool TryTakeControls(Entity<NCAVCannonComponent> ent, EntityUid user)
    {
        if (ent.Comp.Gunner is { } other && other != user && !TerminatingOrDeleted(other))
        {
            Popup.PopupEntity(() => Loc.GetString("nc-av-cannon-busy"), ent, user);
            return false;
        }

        if (!_access.IsAllowed(user, ent))
        {
            Popup.PopupEntity(() => Loc.GetString("nc-av-cannon-denied"), ent, user);
            return false;
        }

        // NC: the gunner console needs the AV gunner skill.
        if (!_skills.TryUse(GunnerSkill, ent, user))
            return false;

        var controls = Spawn(ent.Comp.Controls, Transform(user).Coordinates);
        if (!_hands.TryPickupAnyHand(user, controls))
        {
            QueueDel(controls);
            Popup.PopupEntity(() => Loc.GetString("nc-av-cannon-hands-full"), ent, user);
            return false;
        }

        var grip = EnsureComp<NCAVCannonControlsComponent>(controls);
        grip.Console = ent;
        Dirty(controls, grip);
        ent.Comp.Gunner = user;
        ent.Comp.HeldControls = controls;
        StartGunnerView(ent, user, controls);
        Popup.PopupEntity(() => Loc.GetString("nc-av-cannon-taken", ("ammo", ent.Comp.Ammo)), ent, user);
        return true;
    }

    /// <summary>
    /// The gunner looks at the AV from outside: the cabin walls stop hiding what is around it, the view zooms out and
    /// loads that much further, and the hull is drawn closed over the cabin.
    /// </summary>
    private void StartGunnerView(Entity<NCAVCannonComponent> ent, EntityUid gunner, EntityUid controls)
    {
        var view = EnsureComp<NCAVGunnerViewComponent>(gunner);
        view.Grid = Transform(ent).GridUid;
        view.Controls = controls;
        view.HadFov = !TryComp<EyeComponent>(gunner, out var eye) || eye.DrawFov;
        Dirty(gunner, view);

        _eye.SetDrawFov(gunner, false, eye);
        _contentEye.SetZoom(gunner, ent.Comp.ViewZoom, ignoreLimits: true);
        _contentEye.UpdatePvsScale(gunner);
    }

    private void StopGunnerView(EntityUid gunner)
    {
        if (TerminatingOrDeleted(gunner) || !TryComp<NCAVGunnerViewComponent>(gunner, out var view))
            return;

        _eye.SetDrawFov(gunner, view.HadFov);
        RemComp(gunner, view);
        _contentEye.ResetZoom(gunner);
        _contentEye.UpdatePvsScale(gunner);
    }

    private void OnGunnerPvsScale(Entity<NCAVGunnerViewComponent> ent, ref GetEyePvsScaleEvent args)
    {
        if (ent.Comp.Grid is not { } grid)
            return;

        var cannons = EntityQueryEnumerator<NCAVCannonComponent, TransformComponent>();
        while (cannons.MoveNext(out _, out var cannon, out var xform))
        {
            if (cannon.Gunner == ent.Owner && xform.GridUid == grid)
            {
                args.Scale += MathF.Max(0f, MathF.Max(cannon.ViewZoom.X, cannon.ViewZoom.Y) - 1f);
                return;
            }
        }
    }

    private void Release(Entity<NCAVCannonComponent> ent)
    {
        if (ent.Comp.Gunner is { } gunner)
            StopGunnerView(gunner);

        if (ent.Comp.HeldControls is { } held && !TerminatingOrDeleted(held))
            QueueDel(held);

        ent.Comp.Gunner = null;
        ent.Comp.HeldControls = null;
    }

    private void OnConsoleShutdown(Entity<NCAVCannonComponent> ent, ref ComponentShutdown args) => Release(ent);

    private void OnConsoleInteractUsing(Entity<NCAVCannonComponent> ent, ref InteractUsingEvent args)
    {
        if (args.Handled || MetaData(args.Used).EntityPrototype?.ID != ent.Comp.AmmoBox.Id)
            return;

        args.Handled = true;
        if (ent.Comp.Ammo >= ent.Comp.MaxAmmo)
        {
            Popup.PopupEntity(() => Loc.GetString("nc-av-cannon-full"), ent, args.User);
            return;
        }

        ent.Comp.Ammo = ent.Comp.MaxAmmo;
        QueueDel(args.Used);
        Popup.PopupEntity(() => Loc.GetString("nc-av-cannon-reloaded", ("ammo", ent.Comp.Ammo)), ent, args.User);
    }

    private void OnConsoleExamined(Entity<NCAVCannonComponent> ent, ref ExaminedEvent args)
    {
        args.PushMarkup(Loc.GetString("nc-av-cannon-examine", ("ammo", ent.Comp.Ammo), ("max", ent.Comp.MaxAmmo)));
    }

    protected override void FireCannon(Entity<NCAVCannonControlsComponent> controls, EntityUid gunner, EntityCoordinates target)
    {
        if (controls.Comp.Console is not { } console || !TryComp<NCAVCannonComponent>(console, out var cannon) ||
            cannon.Gunner != gunner)
            return;

        TryFire((console, cannon), gunner, _transform.ToMapCoordinates(target), controls.Comp.Level);
    }

    /// <summary>
    /// Sends one shell from the muzzle toward a point: across this level (<paramref name="level"/> 0), down to the
    /// level below (-1) or up to the level above (+1).
    /// </summary>
    public bool TryFire(Entity<NCAVCannonComponent> ent, EntityUid? gunner, MapCoordinates target, int level)
    {
        if (Transform(ent).GridUid is not { } grid)
            return false;

        if (ent.Comp.Ammo <= 0)
        {
            _audio.PlayPvs(ent.Comp.EmptySound, ent);
            if (gunner != null)
                Popup.PopupEntity(() => Loc.GetString("nc-av-cannon-empty"), ent, gunner.Value);
            return false;
        }

        var gridXform = Transform(grid);
        var muzzle = Vector2.Transform(ent.Comp.Muzzle, _transform.GetWorldMatrix(gridXform));
        if (target.MapId != gridXform.MapID)
            return false;

        var offset = target.Position - muzzle;
        var distance = offset.Length();
        if (distance < 0.5f)
            return false;

        var direction = offset / distance;
        distance = Math.Min(distance, ent.Comp.Range);
        var aim = muzzle + direction * distance;

        MapCoordinates impact;
        float flight;
        if (level == 0)
        {
            // Across the level: the first wall, vehicle or body on the line catches the shell; the AV's own hull does not.
            var hit = _physics.IntersectRayWithPredicate(gridXform.MapID,
                    new CollisionRay(muzzle, direction, (int) (CollisionGroup.Impassable | CollisionGroup.BulletImpassable)),
                    distance, uid => Transform(uid).GridUid == grid || uid == grid, returnOnFirstHit: false)
                .OrderBy(result => result.Distance)
                .FirstOrDefault();
            var reach = hit.HitEntity.IsValid() ? hit.Distance : distance;
            impact = new MapCoordinates(muzzle + direction * reach, gridXform.MapID);
            flight = reach / Math.Max(ent.Comp.ShellSpeed, 1f);
        }
        else if (level > 0)
        {
            // Up: the shell climbs through the open sky over the AV and bursts on whatever is at the click above.
            impact = new MapCoordinates(aim, gridXform.MapID);
            if (gridXform.MapUid is { } mapUid && TryComp<NCZMapComponent>(mapUid, out var zMap) &&
                _zLevels.TryMapOffset((mapUid, zMap), 1, out var above))
            {
                impact = new MapCoordinates(aim, Transform(above).MapID);
            }

            flight = distance / Math.Max(ent.Comp.ShellSpeed, 1f) + ent.Comp.DropTime;
        }
        else
        {
            // Down: a floor under the click on this level takes the shell; open air lets it through to the level below.
            impact = new MapCoordinates(aim, gridXform.MapID);
            if (!HasFloor(grid, aim, gridXform.MapID) && gridXform.MapUid is { } mapUid &&
                TryComp<NCZMapComponent>(mapUid, out var zMap) &&
                _zLevels.TryMapOffset((mapUid, zMap), -1, out var below) && below is { } lower)
            {
                impact = new MapCoordinates(aim, Transform(lower).MapID);
            }

            flight = distance / Math.Max(ent.Comp.ShellSpeed, 1f) + ent.Comp.DropTime;
        }

        // The gun never bursts a shell next to its own AV: on this level that would hit the hull and everyone aboard.
        if (impact.MapId == gridXform.MapID && NearHull((grid, gridXform), impact.Position, ent.Comp.SafeDistance))
        {
            if (gunner != null)
                Popup.PopupEntity(() => Loc.GetString("nc-av-cannon-too-close"), ent, gunner.Value);
            return false;
        }

        ent.Comp.Ammo--;
        _audio.PlayPvs(ent.Comp.FireSound, new EntityCoordinates(grid, ent.Comp.Muzzle));

        SpawnTracer(ent, muzzle, aim, gridXform.MapID, Math.Min(flight, (aim - muzzle).Length() / Math.Max(ent.Comp.ShellSpeed, 1f)));
        _shells.Add((_timing.CurTime + TimeSpan.FromSeconds(flight), impact, gunner, ent));
        return true;
    }

    /// <summary>Whether a world point lies on the AV's hull or within <paramref name="margin"/> tiles of it.</summary>
    private bool NearHull(Entity<TransformComponent> grid, Vector2 position, float margin)
    {
        if (!TryComp<MapGridComponent>(grid, out var gridComp))
            return false;

        var local = Vector2.Transform(position, _transform.GetInvWorldMatrix(grid.Comp));
        return gridComp.LocalAABB.Enlarged(margin).Contains(local);
    }

    private bool HasFloor(EntityUid av, Vector2 position, MapId mapId)
    {
        var grids = new List<Entity<MapGridComponent>>();
        _maps.FindGridsIntersecting(mapId, Box2.CenteredAround(position, new Vector2(0.1f)), ref grids, includeMap: true);
        foreach (var grid in grids)
        {
            if (grid.Owner != av && _maps.TryGetTileRef(grid, grid.Comp, position, out var tile) && !tile.Tile.IsEmpty)
                return true;
        }

        return false;
    }

    private void SpawnTracer(Entity<NCAVCannonComponent> ent, Vector2 from, Vector2 to, MapId map, float seconds)
    {
        if (seconds <= 0.02f)
            return;

        var tracer = Spawn(ent.Comp.Tracer, new MapCoordinates(from, map));
        var direction = to - from;
        _transform.SetWorldRotation(tracer, direction.ToWorldAngle());
        _physics.SetLinearVelocity(tracer, direction / seconds);
        EnsureComp<Robust.Shared.Spawners.TimedDespawnComponent>(tracer).Lifetime = seconds;
    }

    private void Burst(EntityUid console, MapCoordinates where, EntityUid? cause)
    {
        if (!TryComp<NCAVCannonComponent>(console, out var cannon))
            return;

        _explosions.QueueExplosion(where, cannon.ExplosionType, cannon.ExplosionIntensity, cannon.ExplosionSlope,
            cannon.ExplosionMaxTile, cause, canCreateVacuum: false);
    }
}
