// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using Content.Server._NC.Persistence.RoundSnapshot;
using Content.Server._NC.Shops;
using Content.Server.Database;
using Content.Shared._NC.Identity;
using Content.Shared._NC.Coordinates;
using Content.Shared._NC.Coordinates.Systems;
using Content.Server._NC.LivingCity.Time;
using Content.Shared._NC.Shops;
using Content.Shared._NC.Vehicle.Assembly;
using Content.Shared._NC.Vehicle.Components;
using Content.Shared._NC.Vehicle.Prototypes;
using Content.Shared.GameTicking;
using Content.Shared.Mobs.Components;
using Robust.Server.GameObjects;
using Robust.Shared.Asynchronous;
using Robust.Shared.EntitySerialization;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Physics.Components;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._NC.Vehicle;

/// <summary>
/// Keeps the players' cars between rounds. At the end of a round every car registered to a character is written to
/// one world part of the round snapshot (never the characters' own parts: a character who sits a round out must
/// still carry their body and belongings forward), with its installed parts, its contents and where it stood.
/// The city snapshot leaves these cars out, so none comes back twice.
/// </summary>
/// <remarks>
/// When the next round starts each car goes back where it was left if the map files are the same and the spot is
/// clear. Otherwise it waits in line for a clear car delivery pallet and rolls out there. A car whose owner has died
/// or been wiped comes back ownerless, free for anyone to register, and every old key stops fitting it.
/// </remarks>
public sealed partial class NCVehicleSnapshotSystem : EntitySystem
{
    private const string SectionType = "player-vehicles";
    private const string OwnerType = "world";
    private const string OwnerId = "vehicles";
    private const int FormatVersion = 1;
    private const int MaximumVehicles = 1024;
    private const int MaximumEntitiesPerVehicle = 512;
    private static readonly TimeSpan QueueInterval = TimeSpan.FromSeconds(2);

    [Dependency] private IServerDbManager _database = default!;
    [Dependency] private ITaskManager _tasks = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private MapLoaderSystem _loader = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private NCMapCoordinatesSystem _coordinates = default!;
    [Dependency] private NCRoundRestoreContextSystem _restore = default!;
    [Dependency] private NCCityMapDeltaSnapshotSystem _city = default!;
    [Dependency] private NCVehicleAssemblySystem _assembly = default!;
    [Dependency] private NCVehicleFootprintSystem _footprint = default!;
    [Dependency] private NCShopSystem _shops = default!;

    /// <summary>Cars of this world waiting for a clear delivery pallet, oldest first.</summary>
    private readonly List<VehicleDocument> _queue = [];
    private TimeSpan _nextQueueCheck;
    private bool _capturing;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<NCActiveWorldSessionStartedEvent>(OnSessionStarted,
            after: [typeof(NCCityMapDeltaSnapshotSystem)]);
        // Owners who die this round are known only once the character lifecycle has had its say.
        SubscribeLocalEvent<NCRoundSnapshotCaptureEvent>(OnRoundSnapshotCapture,
            after: [typeof(NCCharacterLifecycleSnapshotSystem)]);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(_ => _queue.Clear());
        _loader.OnIsSerializable += OnIsSerializable;
    }

    public override void Shutdown()
    {
        _loader.OnIsSerializable -= OnIsSerializable;
        base.Shutdown();
    }

    /// <summary>A car registered to a character is kept by this system, never by the city snapshot.</summary>
    public static bool IsPlayerVehicle(NCVehicleAccessComponent access) =>
        access.Registered && access.OwnerCharacter != null;

    /// <summary>How many of a character's cars are still waiting for a delivery pallet.</summary>
    public int CountQueued(int character) => _queue.Count(document => document.Owner == character);

    #region Capture

    private void OnRoundSnapshotCapture(NCRoundSnapshotCaptureEvent args)
    {
        var mapHash = _city.GetSelectedMapHash();
        var documents = new List<VehicleDocument>();
        var query = EntityQueryEnumerator<NCVehicleAccessComponent>();
        while (query.MoveNext(out var uid, out var access))
        {
            if (!IsPlayerVehicle(access) || TerminatingOrDeleted(uid))
                continue;

            if (documents.Count + _queue.Count >= MaximumVehicles)
            {
                Log.Error($"Player car limit {MaximumVehicles} reached; {ToPrettyString(uid)} is not saved this round.");
                break;
            }

            if (TryCapture((uid, access), mapHash, out var document, out var error))
                documents.Add(document);
            else
                Log.Error($"Could not save {ToPrettyString(uid)}: {error}");
        }

        documents.AddRange(_queue);
        var index = 0;
        foreach (var document in documents)
        {
            // The car of a character who died this round comes back ownerless.
            var saved = document.Owner is { } owner && args.DeletedCharacterIds.Contains(owner)
                ? document with { Owner = null, OwnerName = null }
                : document;
            args.TryAddSection(SectionType, OwnerType, OwnerId, FormatVersion, saved.EntityCount,
                JsonSerializer.Serialize(saved), index++);
        }
    }

    private bool TryCapture(Entity<NCVehicleAccessComponent> car, string mapHash, out VehicleDocument document,
        out string error)
    {
        document = default!;
        error = string.Empty;
        if (!_coordinates.TryGetCoordinates(car, out var place))
        {
            error = "its position is not on a city level";
            return false;
        }

        var parts = new List<SavedPart>();
        if (TryComp<NCVehicleAssemblyComponent>(car, out var assembly) && assembly.Initialized)
        {
            foreach (var (slot, part) in assembly.Installed)
            {
                parts.Add(new SavedPart(slot, part.Prototype.Id, part.Condition, part.Connected, part.Fastened,
                    part.StoredCharge, part.WorkPoints, part.PointTorque));
            }
        }

        var count = CountTree(car);
        if (count > MaximumEntitiesPerVehicle)
        {
            error = $"it holds more than {MaximumEntitiesPerVehicle} entities";
            return false;
        }

        using var writer = new StringWriter();
        var options = SerializationOptions.Default with
        {
            MissingEntityBehaviour = MissingEntityBehaviour.Ignore,
            ErrorOnOrphan = false,
            LogAutoInclude = null,
        };
        _capturing = true;
        try
        {
            if (!_loader.TrySaveGeneric([car.Owner], writer, out _, options))
            {
                error = "it could not be serialized";
                return false;
            }
        }
        finally
        {
            _capturing = false;
        }

        document = new VehicleDocument(FormatVersion, car.Comp.VehicleId, car.Comp.OwnerCharacter,
            car.Comp.OwnerName, place.NetworkId.Value, place.Position.X, place.Position.Y, place.Z,
            _transform.GetWorldRotation(car).Theta, mapHash, count, parts, writer.ToString());
        return true;
    }

    /// <summary>People never ride along in a saved car: players are saved with their own bodies.</summary>
    private void OnIsSerializable(Entity<MetaDataComponent> entity, ref bool serializable)
    {
        if (!_capturing || !serializable)
            return;
        if (HasComp<ActorComponent>(entity.Owner) || HasComp<MobStateComponent>(entity.Owner))
            serializable = false;
    }

    private int CountTree(EntityUid root)
    {
        var count = 0;
        var pending = new Stack<EntityUid>();
        pending.Push(root);
        while (pending.TryPop(out var uid))
        {
            if (HasComp<MobStateComponent>(uid))
                continue;
            count++;
            var children = Transform(uid).ChildEnumerator;
            while (children.MoveNext(out var child))
                pending.Push(child);
        }
        return count;
    }

    #endregion

    #region Restore

    private void OnSessionStarted(NCActiveWorldSessionStartedEvent args)
    {
        _queue.Clear();
        if (_restore.Manifest is not { } manifest)
            return;

        List<VehicleDocument> documents;
        try
        {
            var task = _database.GetNCRoundSnapshotSectionsAsync(manifest.SnapshotId, SectionType, OwnerType, OwnerId);
            _tasks.BlockWaitOnTask(task);
            documents = task.GetAwaiter().GetResult()
                .Where(section => section.FormatVersion == FormatVersion)
                .Select(section => JsonSerializer.Deserialize<VehicleDocument>(section.Payload))
                .OfType<VehicleDocument>()
                .ToList();
        }
        catch (Exception exception)
        {
            Log.Error($"Could not read the players' cars; none come back this round: {exception}");
            return;
        }

        if (documents.Count == 0)
            return;

        var living = FindLivingOwners(documents);
        var mapHash = _city.GetSelectedMapHash();
        foreach (var saved in documents)
        {
            var document = saved.Owner is { } owner && !living.Contains(owner)
                ? saved with { Owner = null, OwnerName = null }
                : saved;

            if (mapHash.Length == 0 || document.MapHash != mapHash ||
                !_coordinates.TryResolve(new NCMapCoordinates(new NCZNetworkId(document.NetworkId),
                    new Vector2(document.X, document.Y), document.Z), out var place) ||
                !TrySpawn(document, place, new Angle(document.Rotation), requireClear: true))
            {
                _queue.Add(document);
            }
        }

        if (_queue.Count > 0)
            Log.Info($"{_queue.Count} player cars wait for a clear delivery pallet.");
    }

    /// <summary>Owners whose characters still exist; the rest have died or been wiped.</summary>
    private HashSet<int> FindLivingOwners(List<VehicleDocument> documents)
    {
        var living = new HashSet<int>();
        foreach (var owner in documents.Select(document => document.Owner).OfType<int>().Distinct())
        {
            try
            {
                var task = _database.GetNCCharacterPartyProjectionAsync(new NCCharacterId(owner));
                _tasks.BlockWaitOnTask(task);
                if (task.GetAwaiter().GetResult() != null)
                    living.Add(owner);
            }
            catch (Exception exception)
            {
                // When the database cannot answer, the owner keeps the car.
                Log.Warning($"Could not check car owner {owner}: {exception}");
                living.Add(owner);
            }
        }
        return living;
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        if (_queue.Count == 0 || _timing.CurTime < _nextQueueCheck)
            return;

        _nextQueueCheck = _timing.CurTime + QueueInterval;
        var bays = EntityQueryEnumerator<NCShopPickupPointComponent>();
        while (_queue.Count > 0 && bays.MoveNext(out var bay, out var point))
        {
            if (!point.Vehicles || !_shops.IsBayClear(bay) ||
                !_shops.TryGetBayPlacement(bay, out var centre, out var rotation))
            {
                continue;
            }

            var document = _queue[0];
            _queue.RemoveAt(0);
            if (!TrySpawn(document, centre, rotation, requireClear: false))
                Log.Error($"Player car {document.VehicleId} could not be loaded and is lost.");
        }
    }

    /// <summary>Loads a saved car at a place, unless the place is taken and it has to be clear.</summary>
    private bool TrySpawn(VehicleDocument document, MapCoordinates place, Angle rotation, bool requireClear)
    {
        using var reader = new StringReader(document.EntityYaml);
        if (!_loader.TryLoadGeneric(reader, $"player car {document.VehicleId}", out var result, MapLoadOptions.Default) ||
            result.Maps.Count != 0 || result.Grids.Count != 0 || result.Orphans.Count != 1)
        {
            foreach (var root in result?.RootNodes ?? [])
            {
                if (Exists(root))
                    Del(root);
            }
            return false;
        }

        var car = result.Orphans.Single();
        if (requireClear && !IsClear(car, place, rotation))
        {
            Del(car);
            return false;
        }

        _transform.SetMapCoordinates(car, place);
        _transform.SetWorldRotation(car, rotation);
        ApplyParts(car, document.Parts);
        if (TryComp<NCVehicleAccessComponent>(car, out var access))
        {
            access.Owner = null;
            if (document.Owner == null && access.Registered)
            {
                // Its owner is gone: anyone may register it, and no old key fits any more.
                access.Registered = false;
                access.OwnerCharacter = null;
                access.OwnerName = null;
                access.KeyGeneration++;
                access.SalePrice = -1;
            }
            Dirty(car, access);
        }
        return true;
    }

    private void ApplyParts(EntityUid car, List<SavedPart> parts)
    {
        if (parts.Count == 0)
            return;

        var installed = new Dictionary<string, NCVehicleInstalledPart>();
        foreach (var part in parts)
        {
            installed[part.Slot] = new NCVehicleInstalledPart(new ProtoId<NCVehiclePartPrototype>(part.Prototype),
                part.Condition, part.Connected, part.Fastened, part.StoredCharge, part.WorkPoints, part.PointTorque);
        }

        var assembly = EnsureComp<NCVehicleAssemblyComponent>(car);
        assembly.Installed = installed;
        assembly.Initialized = true;
        if (!_assembly.TryRebuild(car))
            Log.Warning($"Restored parts of {ToPrettyString(car)} do not make a valid car; it keeps them for repair.");
    }

    /// <summary>Whether the car's footprint at a place holds nothing loose but itself.</summary>
    private bool IsClear(EntityUid car, MapCoordinates place, Angle rotation)
    {
        if (!_footprint.TryGetHalfExtents(car, out var half))
            half = new Vector2(1, 2);

        var box = new Box2Rotated(Box2.CenteredAround(place.Position, half * 2), rotation, place.Position);
        foreach (var other in _lookup.GetEntitiesIntersecting(place.MapId, box))
        {
            if (other == car || HasComp<MapGridComponent>(other) || HasComp<MapComponent>(other))
                continue;

            // Walls, furniture, cars, people and loose things all block a car; floor decals do not.
            if (TryComp<PhysicsComponent>(other, out var body) && body.CanCollide && body.Hard)
                return false;
        }
        return true;
    }

    #endregion

    private sealed record SavedPart(
        string Slot,
        string Prototype,
        float Condition,
        bool Connected,
        bool Fastened,
        float? StoredCharge,
        Dictionary<string, bool>? WorkPoints,
        Dictionary<string, float>? PointTorque);

    private sealed record VehicleDocument(
        int Version,
        Guid VehicleId,
        int? Owner,
        string? OwnerName,
        Guid NetworkId,
        float X,
        float Y,
        int Z,
        double Rotation,
        string MapHash,
        int EntityCount,
        List<SavedPart> Parts,
        string EntityYaml);
}
