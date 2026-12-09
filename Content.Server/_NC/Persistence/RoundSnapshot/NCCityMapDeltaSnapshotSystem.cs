// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Content.Server.Database;
using Content.Server.Maps;
using Content.Shared.Maps;
using Content.Server._NC.LivingCity.Time;
using Content.Server._NC.ZLevels.Core.Components;
using Content.Shared._NC.Coordinates;
using Content.Shared._NC.ZLevels.Elevators;
using Content.Shared._NC.Coordinates.Systems;
using Content.Shared.Mobs.Components;
using Content.Shared.Tag;
using Robust.Server.GameObjects;
using Robust.Shared.Asynchronous;
using Robust.Shared.ContentPack;
using Robust.Shared.EntitySerialization;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Map.Events;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Server._NC.Persistence.RoundSnapshot;

/// <summary>
/// Replaces the non-wall roots of the mapper-authored city with the last committed round state.
/// Mapper walls remain untouched, so destroyed walls return from the baseline map every round.
/// The delta is only applied onto the exact map files it was captured from: once a mapper changes any level of the
/// city, the snapshot's roots (doors, property markers, furniture) would land on the wrong layout, so the new
/// baseline is used instead.
/// </summary>
/// <remarks>
/// All roots are written as one entity document, so references between them (button links, device networks)
/// survive the round trip. A delta that would remove most of the city is never applied. A failed capture keeps the
/// previous city state without failing the rest of the world snapshot.
/// </remarks>
public sealed partial class NCCityMapDeltaSnapshotSystem : EntitySystem
{
    [Dependency] private Content.Server._NC.Medical.Cyberware.NCCyberwareSystem _cyberwareWorld = default!;
    private const string SectionType = "city-map-delta";
    private const string OwnerType = "world";
    private const string OwnerId = "city";
    private const int FormatVersion = 2;
    private const int MaximumRoots = 65_536;
    private const int MaximumEntities = 262_144;

    /// <summary>Characters per section; UTF-8 needs at most four bytes per character, keeping a chunk under 12 MB.</summary>
    private const int CharactersPerChunk = 3 * 1024 * 1024;

    /// <summary>A delta that would bring back less than this share of the baseline roots is treated as damaged.</summary>
    private const float MinimumRestoredShare = 0.5f;

    /// <summary>Below this many baseline roots the share check is skipped (test maps, tiny stations).</summary>
    private const int ShareCheckMinimumRoots = 64;

    private const string MapLoaderSawmill = "system.map_loader";
    private static readonly ProtoId<TagPrototype> WallTag = "Wall";

    [Dependency] private IServerDbManager _database = default!;
    [Dependency] private IGameMapManager _gameMaps = default!;
    [Dependency] private ITaskManager _tasks = default!;
    [Dependency] private IResourceManager _resources = default!;
    [Dependency] private ILogManager _logs = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private IComponentFactory _componentFactory = default!;
    [Dependency] private MapLoaderSystem _loader = default!;
    [Dependency] private NCMapCoordinatesSystem _coordinates = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private TagSystem _tags = default!;
    [Dependency] private NCRoundRestoreContextSystem _restore = default!;

    private readonly List<EntityUid> _roots = [];
    private bool _serializing;
    private bool _restoring;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<NCActiveWorldSessionStartedEvent>(OnSessionStarted);
        SubscribeLocalEvent<NCRoundSnapshotCaptureEvent>(OnRoundSnapshotCapture);
        SubscribeLocalEvent<BeforeEntityReadEvent>(OnBeforeEntityRead, after: [typeof(MapMigrationSystem)]);
        _loader.OnIsSerializable += OnIsSerializable;
    }

    public override void Shutdown()
    {
        _loader.OnIsSerializable -= OnIsSerializable;
        base.Shutdown();
    }

    private void OnSessionStarted(NCActiveWorldSessionStartedEvent args)
    {
        // Round start is already a loading boundary. Blocking here prevents players or simulations from observing
        // the clean baseline between deletion of its dynamic roots and application of the committed delta.
        var manifest = _restore.Manifest;
        if (manifest == null)
            return;

        var selectedMap = _gameMaps.GetSelectedMap()?.ID ?? string.Empty;
        if (!string.Equals(manifest.MapId, selectedMap, StringComparison.Ordinal))
        {
            Log.Warning($"Skipped city delta for map '{manifest.MapId}' while '{selectedMap}' is loaded.");
            return;
        }

        var mapHash = GetSelectedMapHash();
        if (mapHash.Length == 0 || !string.Equals(manifest.MapHash, mapHash, StringComparison.Ordinal))
        {
            Log.Warning($"Skipped city delta {manifest.SnapshotId}: the map files changed since it was captured " +
                        $"('{manifest.MapHash}' -> '{mapHash}'); the mapper baseline will be used.");
            return;
        }

        IReadOnlyList<NCRoundSnapshotSectionData> sections;
        try
        {
            var sectionsTask = _database.GetNCRoundSnapshotSectionsAsync(manifest.SnapshotId, SectionType, OwnerType, OwnerId);
            _tasks.BlockWaitOnTask(sectionsTask);
            sections = sectionsTask.GetAwaiter().GetResult();
        }
        catch (Exception exception)
        {
            // Keep the mapper baseline intact when persistence is unavailable at the load boundary.
            Log.Error($"Could not read the city map delta; the mapper baseline will be used: {exception}");
            return;
        }

        if (sections.Count == 0)
            return;

        if (sections.Any(section => section.FormatVersion != FormatVersion))
        {
            // Earlier deltas were written root by root and lost every link between roots; never restore them.
            Log.Warning($"Skipped city delta {manifest.SnapshotId}: it was saved in an outdated format.");
            return;
        }

        if (!TryReadDocument(sections, out var document, out var error))
        {
            Log.Error($"City map delta {manifest.SnapshotId} was not applied: {error}");
            return;
        }

        CollectEligibleRoots(_roots);
        var savedRoots = document.Levels.Sum(level => level.Roots.Count);
        if (_roots.Count >= ShareCheckMinimumRoots && savedRoots < _roots.Count * MinimumRestoredShare)
        {
            Log.Warning($"Skipped city delta {manifest.SnapshotId}: it restores {savedRoots} of " +
                        $"{_roots.Count} city objects, which looks like a damaged save.");
            return;
        }

        if (!TryApply(document, out error))
            Log.Error($"City map delta {manifest.SnapshotId} was not applied: {error}");
    }

    /// <summary>
    /// SHA-256 over every map file of the selected game map: the depth-0 map and each Z-level above and below,
    /// in load order. Empty when no map is selected or a file cannot be read, which never matches a snapshot.
    /// </summary>
    public string GetSelectedMapHash()
    {
        if (_gameMaps.GetSelectedMap() is not { } map)
            return string.Empty;

        var paths = new List<ResPath> { map.MapPath };
        foreach (var station in map.Stations.Values)
        {
            if (!station.StationComponentOverrides.TryGetComponent<NCStationZLevelsComponent>(_componentFactory,
                    out var zLevels))
                continue;

            paths.AddRange(zLevels.MapsBelow);
            paths.AddRange(zLevels.MapsAbove);
        }

        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[81_920];
        foreach (var path in paths)
        {
            if (!_resources.TryContentFileRead(path, out var stream))
            {
                Log.Warning($"Could not read map file '{path}' to hash map '{map.ID}'.");
                return string.Empty;
            }

            using (stream)
            {
                hash.AppendData(Encoding.UTF8.GetBytes($"{path}\0"));
                int read;
                while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
                    hash.AppendData(buffer, 0, read);
            }
        }

        return Convert.ToHexStringLower(hash.GetHashAndReset());
    }

    private void OnBeforeEntityRead(BeforeEntityReadEvent args)
    {
        // Map migrations drop prototypes that should no longer stand loose on mapper files, such as suit hoods.
        // A saved round still holds live ones attached to their suits; dropping them would leave the suit's toggle
        // pointing at a deleted entity. Only prototypes that no longer exist are dropped from a restored city.
        if (_restoring)
            args.DeletedPrototypes.RemoveWhere(id => _prototypes.HasIndex<EntityPrototype>(id));
    }

    private void OnRoundSnapshotCapture(NCRoundSnapshotCaptureEvent args)
    {
        // A city that cannot be saved keeps its previous state. It must never stop characters, money or medical
        // state from being saved with the rest of the snapshot.
        string payload;
        int entityCount;
        try
        {
            if (!TryCapture(out var document, out entityCount, out var error))
            {
                args.FailSection(SectionType, OwnerType, OwnerId, $"City map delta capture failed: {error}");
                return;
            }

            payload = JsonSerializer.Serialize(document);
        }
        catch (Exception exception)
        {
            args.FailSection(SectionType, OwnerType, OwnerId, $"City map delta capture threw: {exception}");
            return;
        }

        var chunkIndex = 0;
        for (var start = 0; start < payload.Length || chunkIndex == 0; start += CharactersPerChunk)
        {
            var length = Math.Min(CharactersPerChunk, payload.Length - start);
            args.TryAddSection(SectionType, OwnerType, OwnerId, FormatVersion,
                chunkIndex == 0 ? entityCount : 0, payload.Substring(start, length), chunkIndex);
            chunkIndex++;
        }
    }

    private bool TryCapture(out CityMapDeltaDocument document, out int entityCount, out string error)
    {
        document = default!;
        entityCount = 0;
        error = string.Empty;

        CollectEligibleRoots(_roots);
        if (_roots.Count > MaximumRoots)
        {
            error = $"root limit {MaximumRoots} was exceeded";
            return false;
        }

        // Each z-level is written as its own document so it can be loaded straight onto its map.
        var levels = new Dictionary<(Guid NetworkId, int Z), (List<CityMapRootEntry> Entries, HashSet<EntityUid> Roots)>();
        var marked = new List<EntityUid>();
        var index = 0;
        try
        {
            foreach (var root in _roots)
            {
                if (!_coordinates.TryGetCoordinates(root, out var coordinates))
                    continue;

                entityCount += CountSerializableTree(root);
                if (entityCount > MaximumEntities)
                {
                    error = $"entity limit {MaximumEntities} was exceeded";
                    return false;
                }

                var key = (coordinates.NetworkId.Value, coordinates.Z);
                if (!levels.TryGetValue(key, out var level))
                {
                    level = ([], []);
                    levels.Add(key, level);
                }

                level.Entries.Add(new CityMapRootEntry(
                    index,
                    coordinates.Position.X,
                    coordinates.Position.Y,
                    (float) _transform.GetWorldRotation(root).Theta,
                    Transform(root).Anchored));
                EnsureComp<NCCityMapDeltaRootComponent>(root).Index = index++;
                level.Roots.Add(root);
                marked.Add(root);
            }

            var sawmill = _logs.GetSawmill(MapLoaderSawmill);
            var previousLevel = sawmill.Level;
            _serializing = true;
            try
            {
                // The loader lists every root it serializes at info level; for a whole city that is megabytes of log.
                sawmill.Level = LogLevel.Warning;
                var options = SerializationOptions.Default with
                {
                    MissingEntityBehaviour = MissingEntityBehaviour.Ignore,
                    EntityExceptionBehaviour = EntityExceptionBehaviour.IgnoreEntityAndChildren,
                    ErrorOnOrphan = false,
                    LogAutoInclude = null,
                };

                var documents = new List<CityMapLevelDocument>(levels.Count);
                foreach (var ((networkId, z), level) in levels)
                {
                    using var writer = new StringWriter();
                    if (!_loader.TrySaveGeneric(level.Roots, writer, out _, options))
                    {
                        error = $"level {networkId}/{z} could not be serialized";
                        return false;
                    }

                    documents.Add(new CityMapLevelDocument(networkId, z, level.Entries, writer.ToString()));
                }

                document = new CityMapDeltaDocument(FormatVersion, documents);
                return true;
            }
            finally
            {
                sawmill.Level = previousLevel;
                _serializing = false;
            }
        }
        finally
        {
            foreach (var root in marked)
            {
                if (!TerminatingOrDeleted(root))
                    RemComp<NCCityMapDeltaRootComponent>(root);
            }
        }
    }

    private bool TryApply(CityMapDeltaDocument document, out string error)
    {
        error = string.Empty;
        var results = new List<LoadResult>(document.Levels.Count);
        var loaded = new List<(EntityUid Root, CityMapRootEntry Entry, MapCoordinates Coordinates)>();
        var loadedSet = new HashSet<EntityUid>();
        var expected = 0;

        bool Fail(string reason, out string failure)
        {
            foreach (var result in results)
                _loader.Delete(result);
            failure = reason;
            return false;
        }

        var sawmill = _logs.GetSawmill(MapLoaderSawmill);
        var previousLevel = sawmill.Level;
        try
        {
            sawmill.Level = LogLevel.Warning;
            _restoring = true;
            foreach (var level in document.Levels)
            {
                var placements = new Dictionary<int, CityMapRootEntry>(level.Roots.Count);
                foreach (var entry in level.Roots)
                {
                    if (!float.IsFinite(entry.X) || !float.IsFinite(entry.Y) || !float.IsFinite(entry.Rotation) ||
                        !placements.TryAdd(entry.Index, entry))
                    {
                        return Fail("a root record is invalid", out error);
                    }
                }

                expected += placements.Count;
                if (placements.Count == 0)
                    continue;

                var origin = new NCMapCoordinates(new NCZNetworkId(level.NetworkId), default, level.Z);
                if (level.NetworkId == Guid.Empty || string.IsNullOrWhiteSpace(level.EntityYaml) ||
                    !_coordinates.TryResolve(origin, out var levelOrigin))
                {
                    return Fail($"level {level.NetworkId}/{level.Z} cannot be resolved", out error);
                }

                // Loading onto the level's map lets every entity start up in the world instead of in null-space,
                // where construction and machine startup logic does not work.
                var options = MapLoadOptions.Default with
                {
                    MergeMap = levelOrigin.MapId,
                    DeserializationOptions = DeserializationOptions.Default with
                    {
                        // References to entities outside the city (stations, players) are dropped by design.
                        LogInvalidEntities = false,
                    },
                };
                using var reader = new StringReader(level.EntityYaml);
                if (!_loader.TryLoadGeneric(reader, "city map delta", out var result, options))
                    return Fail($"level {level.NetworkId}/{level.Z} could not be loaded", out error);
                results.Add(result);

                if (result.Maps.Count != 0 || result.Grids.Count != 0)
                    return Fail("the entity document contains maps or grids", out error);

                foreach (var uid in result.Entities)
                {
                    if (!TryComp<NCCityMapDeltaRootComponent>(uid, out var marker))
                        continue;

                    if (!placements.TryGetValue(marker.Index, out var entry) ||
                        !_cyberwareWorld.CanUseRestoredWorldTree(uid))
                    {
                        return Fail($"root {ToPrettyString(uid)} is not a valid city root", out error);
                    }

                    var stable = new NCMapCoordinates(new NCZNetworkId(level.NetworkId), new(entry.X, entry.Y), level.Z);
                    if (!_coordinates.TryResolve(stable, out var mapCoordinates))
                        return Fail($"coordinate {level.NetworkId}/{level.Z}/{entry.X},{entry.Y} cannot be resolved", out error);

                    loaded.Add((uid, entry, mapCoordinates));
                    loadedSet.Add(uid);
                }
            }
        }
        catch (Exception exception)
        {
            return Fail($"loading threw {exception}", out error);
        }
        finally
        {
            _restoring = false;
            sawmill.Level = previousLevel;
        }

        if (loaded.Count < expected)
            Log.Warning($"City map delta restores {loaded.Count} of {expected} saved roots; the rest failed to save.");

        CollectEligibleRoots(_roots);
        foreach (var root in _roots)
        {
            if (!loadedSet.Contains(root) && Exists(root))
                Del(root);
        }

        foreach (var (root, entry, mapCoordinates) in loaded)
        {
            RemComp<NCCityMapDeltaRootComponent>(root);
            if (TerminatingOrDeleted(root))
                continue;

            _transform.SetMapCoordinates(root, mapCoordinates);
            _transform.SetWorldRotation(root, new Angle(entry.Rotation));
            if (entry.Anchored && !Transform(root).Anchored)
                _transform.AnchorEntity(root);
        }
        return true;
    }

    private void CollectEligibleRoots(List<EntityUid> roots)
    {
        roots.Clear();
        var query = EntityQueryEnumerator<TransformComponent>();
        while (query.MoveNext(out var uid, out var transform))
        {
            // Things never saved with a map (observers, admin ghosts) cannot be roots of a level either.
            if (TerminatingOrDeleted(uid) || IsOwnedElsewhere(uid) || IsWall(uid) ||
                MetaData(uid).EntityPrototype?.MapSavable == false ||
                HasComp<MapComponent>(uid) || HasComp<MapGridComponent>(uid) ||
                !IsMapOrGrid(transform.ParentUid) || !_coordinates.TryGetCoordinates(uid, out _))
            {
                continue;
            }
            roots.Add(uid);
        }
    }

    private bool IsMapOrGrid(EntityUid uid) => HasComp<MapComponent>(uid) || HasComp<MapGridComponent>(uid);

    // Mission entities belong to a job of this round; loot leaves the job once somebody picks it up.
    private bool IsOwnedElsewhere(EntityUid uid) =>
        HasComp<ActorComponent>(uid) ||
        HasComp<NCElevatorCabinPartComponent>(uid) ||
        HasComp<MobStateComponent>(uid) ||
        HasComp<Content.Shared._NC.Fixers.NCMissionEntityComponent>(uid) ||
        // NC: a car registered to a character is saved with the players' cars, not with the city.
        TryComp<Content.Shared._NC.Vehicle.Components.NCVehicleAccessComponent>(uid, out var car) &&
        Content.Server._NC.Vehicle.NCVehicleSnapshotSystem.IsPlayerVehicle(car);

    private bool IsWall(EntityUid uid) => _tags.HasTag(uid, WallTag);

    private int CountSerializableTree(EntityUid root)
    {
        var count = 0;
        var pending = new Stack<EntityUid>();
        pending.Push(root);
        while (pending.TryPop(out var uid))
        {
            if (IsOwnedElsewhere(uid) || IsWall(uid))
                continue;
            count++;
            var children = Transform(uid).ChildEnumerator;
            while (children.MoveNext(out var child))
                pending.Push(child);
        }
        return count;
    }

    private void OnIsSerializable(Entity<MetaDataComponent> entity, ref bool serializable)
    {
        if (_serializing && serializable && (IsOwnedElsewhere(entity.Owner) || IsWall(entity.Owner)))
            serializable = false;
    }

    private static bool TryReadDocument(
        IReadOnlyList<NCRoundSnapshotSectionData> sections,
        out CityMapDeltaDocument document,
        out string error)
    {
        document = default!;
        error = string.Empty;
        try
        {
            var payload = new StringBuilder();
            var expected = 0;
            foreach (var section in sections.OrderBy(value => value.ChunkIndex))
            {
                if (section.ChunkIndex != expected++)
                {
                    error = $"chunk {expected - 1} is missing";
                    return false;
                }
                payload.Append(section.Payload);
            }

            var parsed = JsonSerializer.Deserialize<CityMapDeltaDocument>(payload.ToString());
            if (parsed is not { Version: FormatVersion, Levels: not null } ||
                parsed.Levels.Any(level => level.Roots == null) ||
                parsed.Levels.Sum(level => level.Roots.Count) > MaximumRoots)
            {
                error = "the document is corrupt";
                return false;
            }

            document = parsed;
            return true;
        }
        catch (JsonException exception)
        {
            error = exception.Message;
            return false;
        }
    }

    private sealed record CityMapDeltaDocument(
        int Version,
        List<CityMapLevelDocument> Levels);

    private sealed record CityMapLevelDocument(
        Guid NetworkId,
        int Z,
        List<CityMapRootEntry> Roots,
        string EntityYaml);

    private sealed record CityMapRootEntry(
        int Index,
        float X,
        float Y,
        float Rotation,
        bool Anchored);
}
