// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using System.Linq;
using Content.Server._NC.Vehicle.AV.Components;
using Content.Shared._NC.Vehicle.AV.Components;
using Content.Shared.Access.Systems;
using Content.Shared.Doors.Components;
using Content.Shared.Doors.Systems;
using Content.Shared.Interaction;
using Content.Shared.Popups;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.Map;

namespace Content.Server._NC.Vehicle.AV.Systems;

/// <summary>
/// Puts ready AVs into the world from spawners and works their side shutters from the hull: the shutters open and
/// close together for anyone the hull's access reader lets in.
/// </summary>
public sealed partial class NCAVHullSystem : EntitySystem
{
    [Dependency] private MapLoaderSystem _mapLoader = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedDoorSystem _doors = default!;
    [Dependency] private AccessReaderSystem _access = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private NCAVSystem _av = default!;

    /// <summary>Spawners waiting for the next tick: loading a grid inside map initialisation is not safe.</summary>
    private readonly HashSet<EntityUid> _pending = new();

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<NCAVSpawnerComponent, MapInitEvent>(OnSpawnerMapInit);
        SubscribeLocalEvent<NCAVHullComponent, ActivateInWorldEvent>(OnHullActivated);
    }

    private void OnSpawnerMapInit(Entity<NCAVSpawnerComponent> ent, ref MapInitEvent args)
    {
        _pending.Add(ent);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        if (_pending.Count == 0)
            return;

        foreach (var uid in _pending.ToList())
        {
            _pending.Remove(uid);
            if (TryComp<NCAVSpawnerComponent>(uid, out var spawner) && !TerminatingOrDeleted(uid))
                TrySpawn((uid, spawner), out _);
        }
    }

    /// <summary>Loads the spawner's AV centred on it and facing its way, then removes the spawner.</summary>
    public bool TrySpawn(Entity<NCAVSpawnerComponent> spawner, out EntityUid? av)
    {
        av = null;
        var xform = Transform(spawner);
        if (xform.MapID == MapId.Nullspace)
            return false;

        var (position, rotation) = _transform.GetWorldPositionRotation(xform);
        if (!_mapLoader.TryLoadGrid(xform.MapID, spawner.Comp.Grid, out var grid))
        {
            Log.Error($"Unable to load the AV grid {spawner.Comp.Grid} for {ToPrettyString(spawner)}");
            return false;
        }

        _transform.SetWorldPositionRotation(grid.Value, position - rotation.RotateVec(spawner.Comp.Center), rotation);
        Spawn(spawner.Comp.Hull, new EntityCoordinates(grid.Value, spawner.Comp.Center));
        foreach (var extra in spawner.Comp.Extras)
        {
            var fitting = Spawn(extra.Prototype, new EntityCoordinates(grid.Value, extra.Position));
            _transform.SetLocalRotation(fitting, extra.Rotation);
        }

        var shutters = spawner.Comp.Shutters.Select(id => id.Id).ToHashSet();
        var children = Transform(grid.Value).ChildEnumerator;
        while (children.MoveNext(out var child))
        {
            if (MetaData(child).EntityPrototype?.ID is { } id && shutters.Contains(id))
                EnsureComp<NCAVShutterComponent>(child);
        }

        _av.MarkPlating(grid.Value);
        av = grid.Value;
        QueueDel(spawner);
        return true;
    }

    private void OnHullActivated(Entity<NCAVHullComponent> ent, ref ActivateInWorldEvent args)
    {
        if (args.Handled || !args.Complex)
            return;

        args.Handled = TryToggleShutters(ent, args.User);
    }

    public bool CanToggleShutters(Entity<NCAVHullComponent> hull, EntityUid user, bool quiet = false)
    {
        if (_access.IsAllowed(user, hull))
            return true;

        if (!quiet)
            _popup.PopupEntity(() => Loc.GetString("nc-av-shutters-denied"), hull, user);
        return false;
    }

    /// <summary>Opens every side shutter of the hull's AV, or closes them all when they are already open.</summary>
    public bool TryToggleShutters(Entity<NCAVHullComponent> hull, EntityUid? user)
    {
        if (user is { } person && !CanToggleShutters(hull, person))
            return false;

        if (Transform(hull).GridUid is not { } grid)
            return false;

        var shutters = new List<Entity<DoorComponent>>();
        var query = EntityQueryEnumerator<NCAVShutterComponent, DoorComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out _, out var door, out var xform))
        {
            if (xform.GridUid == grid)
                shutters.Add((uid, door));
        }

        if (shutters.Count == 0)
            return false;

        var open = shutters.Any(door => door.Comp.State == DoorState.Closed);
        foreach (var door in shutters)
        {
            if (open)
                _doors.TryOpen(door, door.Comp);
            else
                _doors.TryClose(door, door.Comp);
        }

        return true;
    }
}
