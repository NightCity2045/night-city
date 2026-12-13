// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using System.Linq;
using System.Numerics;
using Content.Server._NC.Bank;
using Content.Server._NC.City.Atlas;
using Content.Server.Chat.Systems;
using Content.Server.NPC.HTN;
using Content.Server.NPC.Systems;
using Content.Shared._NC.Coordinates;
using Content.Shared._NC.Coordinates.Systems;
using Content.Shared._NC.StreetLife;
using Content.Shared.CCVar;
using Content.Shared.GameTicking;
using Content.Shared.Inventory;
using Content.Shared.Maps;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Movement.Systems;
using Content.Shared.Physics;
using Robust.Server.Player;
using Robust.Shared.Configuration;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._NC.StreetLife;

/// <summary>
/// Street life (cvar <see cref="CCVars.NCStreetLifeEnabled"/>): a few passers-by walk the streets around every
/// player, more in busy districts and fewer in empty ones, with now and then a street vendor among them. They
/// appear out of the player's sight on open street or at a building's door, stroll from place to place or into a
/// building, and leave once no player is near. Nothing of them is kept: they are never saved with the city.
/// </summary>
public sealed partial class NCStreetLifeSystem : EntitySystem
{
    private static readonly TimeSpan UpdateInterval = TimeSpan.FromSeconds(1);

    /// <summary>A walk that has not ended after this long is given up for another.</summary>
    private static readonly TimeSpan WalkTimeout = TimeSpan.FromSeconds(60);

    private const float ArrivalRange = 1.2f;

    /// <summary>A passer-by does not vanish through a door while a player stands this close.</summary>
    private const float GoInsideClearance = 2f;

    private const int PlacementTries = 40;

    private const string StandStillKey = "NCStandStill";
    private const string FollowCloseRangeKey = "FollowCloseRange";
    private const string FollowRangeKey = "FollowRange";

    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private Content.Server._NC.Hints.NCHintSystem _hints = default!; // NC
    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private TurfSystem _turf = default!;
    [Dependency] private NCMapCoordinatesSystem _mapCoordinates = default!;
    [Dependency] private NCCityAtlasSystem _atlas = default!;
    [Dependency] private NPCSystem _npc = default!;
    [Dependency] private HTNSystem _htn = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private NCBankSystem _bank = default!;
    [Dependency] private ChatSystem _chat = default!;
    [Dependency] private MovementSpeedModifierSystem _movementSpeed = default!;

    private TimeSpan _nextUpdate;
    private bool _enabled;

    private readonly List<(EntityUid Uid, MapCoordinates At)> _players = new();
    private readonly List<(EntityUid Uid, MapCoordinates At)> _pedestrians = new();

    public override void Initialize()
    {
        base.Initialize();
        Subs.CVar(_config, CCVars.NCStreetLifeEnabled, OnEnabledChanged, true);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(_ => _nextUpdate = TimeSpan.Zero);
        InitializeBehaviour();
    }

    private void OnEnabledChanged(bool enabled)
    {
        _enabled = enabled;
        if (enabled)
            return;

        var query = EntityQueryEnumerator<NCPedestrianComponent>();
        while (query.MoveNext(out var uid, out _))
            QueueDel(uid);
    }

    private NCStreetLifePrototype? Settings =>
        _prototypes.TryIndex(NCStreetLifePrototype.DefaultId, out var settings) ? settings : null;

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        var now = _timing.CurTime;
        if (!_enabled || now < _nextUpdate || Settings is not { } settings)
            return;
        _nextUpdate = now + UpdateInterval;

        CollectPlayers();
        CollectPedestrians();
        Despawn(settings);
        Populate(settings);
        UpdateBehaviour(settings, now);
    }

    #region Who is where

    private void CollectPlayers()
    {
        _players.Clear();
        var query = EntityQueryEnumerator<ActorComponent, MobStateComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out _, out _, out var xform))
        {
            if (xform.MapUid != null)
                _players.Add((uid, _transform.GetMapCoordinates(uid, xform)));
        }
    }

    private void CollectPedestrians()
    {
        _pedestrians.Clear();
        var query = EntityQueryEnumerator<NCPedestrianComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out _, out var xform))
            _pedestrians.Add((uid, _transform.GetMapCoordinates(uid, xform)));
    }

    private float NearestPlayer(MapCoordinates at)
    {
        var best = float.MaxValue;
        foreach (var (_, player) in _players)
        {
            if (player.MapId == at.MapId)
                best = Math.Min(best, (player.Position - at.Position).Length());
        }

        return best;
    }

    #endregion

    #region Coming and going

    /// <summary>Passers-by nobody is near leave the city, the living and the dead alike.</summary>
    private void Despawn(NCStreetLifePrototype settings)
    {
        for (var i = _pedestrians.Count - 1; i >= 0; i--)
        {
            var (uid, at) = _pedestrians[i];
            if (NearestPlayer(at) <= settings.DespawnRange)
                continue;

            QueueDel(uid);
            _pedestrians.RemoveAt(i);
        }
    }

    /// <summary>Every player short of their share of passers-by gets one more, up to the server's limit.</summary>
    private void Populate(NCStreetLifePrototype settings)
    {
        foreach (var (player, at) in _players.OrderBy(_ => _random.Next()))
        {
            if (_pedestrians.Count >= settings.MaxTotal)
                return;

            if (!_mapCoordinates.TryGetCoordinates(player, out var cityAt) || !settings.Levels.Contains(cityAt.Z))
                continue;

            // Someone indoors brings no passers-by: they would be spawned around a hospital or an office full
            // of staff and walk in to stand about there.
            if (!IsOnStreet(at))
                continue;

            var district = GetDistrict(settings, cityAt);
            var share = (int) MathF.Round(settings.PerPlayer * (district?.Density ?? 1f));
            var near = _pedestrians.Count(p => p.At.MapId == at.MapId &&
                                               (p.At.Position - at.Position).Length() <= settings.DespawnRange);
            if (near >= share)
                continue;

            if (TrySpawn(settings, at, cityAt, district) is { } pedestrian)
                _pedestrians.Add((pedestrian, _transform.GetMapCoordinates(pedestrian)));
        }
    }

    private NCStreetLifeDistrict? GetDistrict(NCStreetLifePrototype settings, NCMapCoordinates at)
    {
        if (!_atlas.TryGetDistrict(at, out var district))
            return null;

        return settings.Districts.FirstOrDefault(d => d.Name == district.Name);
    }

    private EntityUid? TrySpawn(NCStreetLifePrototype settings, MapCoordinates around, NCMapCoordinates cityAround,
        NCStreetLifeDistrict? district)
    {
        var mapUid = _map.GetMapOrInvalid(around.MapId);
        if (!mapUid.IsValid())
            return null;

        var index = _atlas.GetBuildings(mapUid);
        if (index.Street.Count == 0)
            return null;

        var vendors = _pedestrians.Count(p => CompOrNull<NCPedestrianComponent>(p.Uid)?.Vendor == true);
        var vendor = settings.Vendors.Count > 0 && vendors < settings.MaxVendors && (district?.Vendors ?? true) &&
                     _random.Prob(settings.VendorChance);

        MapCoordinates? place;
        if (vendor)
            place = FindStallSpot(index, around, settings);
        else if (_random.Prob(settings.GoInsideChance))
            place = FindEntrance(index, around, settings.SpawnMin, settings.SpawnMax, settings.SpawnMin) ??
                    FindStreet(index, around, settings.SpawnMin, settings.SpawnMax, settings.SpawnMin);
        else
            place = FindStreet(index, around, settings.SpawnMin, settings.SpawnMax, settings.SpawnMin);

        if (place is not { } spot)
            return null;

        var table = vendor ? settings.Vendors : district?.Pedestrians ?? settings.DefaultPedestrians;
        if (table.Count == 0 || !TryPick(table, out var prototype))
            return null;

        var pedestrian = Spawn(prototype, spot);
        if (!TryComp<NCPedestrianComponent>(pedestrian, out var comp))
        {
            Log.Error($"Street life prototype {prototype} has no {nameof(NCPedestrianComponent)}");
            QueueDel(pedestrian);
            return null;
        }

        Dress((pedestrian, comp), settings);
        if (comp.Vendor)
            StandStill((pedestrian, comp), true);
        else
            PickDestination((pedestrian, comp), settings);

        _movementSpeed.RefreshMovementSpeedModifiers(pedestrian);
        return pedestrian;
    }

    private bool TryPick(Dictionary<EntProtoId, float> table, out EntProtoId picked)
    {
        picked = default;
        var total = table.Values.Sum();
        if (total <= 0)
            return false;

        var roll = _random.NextFloat() * total;
        foreach (var (prototype, weight) in table)
        {
            picked = prototype;
            roll -= weight;
            if (roll <= 0)
                break;
        }

        return true;
    }

    /// <summary>Clothes from the wardrobe, slot by slot, and a little cash in a pocket.</summary>
    private void Dress(Entity<NCPedestrianComponent> pedestrian, NCStreetLifePrototype settings)
    {
        var coords = Transform(pedestrian).Coordinates;

        // The jumpsuit first: pockets and belts hang on it.
        foreach (var (slot, items) in pedestrian.Comp.Wardrobe.OrderBy(pair => pair.Key == "jumpsuit" ? 0 : 1))
        {
            if (items.Count == 0 ||
                pedestrian.Comp.WardrobeChance.TryGetValue(slot, out var chance) && !_random.Prob(chance))
            {
                continue;
            }

            var item = Spawn(_random.Pick(items), coords);
            if (!_inventory.TryEquip(pedestrian, item, slot, silent: true, force: true))
                QueueDel(item);
        }

        if (pedestrian.Comp.HandItems.Count > 0)
        {
            var held = Spawn(_random.Pick(pedestrian.Comp.HandItems), coords);
            if (!_hands.TryPickupAnyHand(pedestrian, held))
                QueueDel(held);
        }

        if (pedestrian.Comp.Mugger)
            pedestrian.Comp.Bold = _random.Prob(settings.MuggerBoldChance);

        if (settings.CashMax <= 0)
            return;

        var cash = _bank.SpawnCash(coords, _random.Next(settings.CashMin, settings.CashMax + 1));
        if (_inventory.TryEquip(pedestrian, cash, "pocket1", silent: true, force: true))
            pedestrian.Comp.Wallet = cash;
        else
            QueueDel(cash);
    }

    #endregion

    #region Places

    /// <summary>A free street tile between <paramref name="min"/> and <paramref name="max"/> from the centre and
    /// no closer than <paramref name="clearance"/> to any player.</summary>
    private MapCoordinates? FindStreet(NCCityBuildingIndex index, MapCoordinates center, float min, float max,
        float clearance, Vector2? away = null)
    {
        for (var i = 0; i < PlacementTries; i++)
        {
            var angle = away is { } direction
                ? MathF.Atan2(direction.Y, direction.X) + _random.NextFloat(-0.9f, 0.9f)
                : _random.NextFloat(0f, MathF.Tau);
            var distance = _random.NextFloat(min, max);
            var position = center.Position + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * distance;
            var tile = new Vector2i((int) MathF.Floor(position.X), (int) MathF.Floor(position.Y));
            if (!index.Street.Contains(tile))
                continue;

            var spot = new MapCoordinates(new Vector2(tile.X + 0.5f, tile.Y + 0.5f), center.MapId);
            if (NearestPlayer(spot) >= clearance && IsFree(spot))
                return spot;
        }

        return null;
    }

    /// <summary>Whether the spot is out on the street rather than inside a building.</summary>
    private bool IsOnStreet(MapCoordinates at)
    {
        var mapUid = _map.GetMapOrInvalid(at.MapId);
        if (!mapUid.IsValid())
            return false;

        var tile = new Vector2i((int) MathF.Floor(at.Position.X), (int) MathF.Floor(at.Position.Y));
        return !_atlas.GetBuildings(mapUid).TileToBuilding.ContainsKey(tile);
    }

    /// <summary>The door nearest to the spot, from the street side.</summary>
    private MapCoordinates? FindNearestEntrance(NCCityBuildingIndex index, MapCoordinates at)
    {
        Vector2i? best = null;
        var bestDistance = float.MaxValue;
        foreach (var tile in index.Entrances)
        {
            var distance = (new Vector2(tile.X + 0.5f, tile.Y + 0.5f) - at.Position).LengthSquared();
            if (distance >= bestDistance)
                continue;

            bestDistance = distance;
            best = tile;
        }

        return best is { } door ? new MapCoordinates(new Vector2(door.X + 0.5f, door.Y + 0.5f), at.MapId) : null;
    }

    /// <summary>A street tile at a building's door, as a passer-by would step out of or into it.</summary>
    private MapCoordinates? FindEntrance(NCCityBuildingIndex index, MapCoordinates center, float min, float max,
        float clearance)
    {
        // Doors are grouped by the building behind them and a building is picked first, so a big building with
        // many doors draws no more passers-by than a small one.
        var byBuilding = new Dictionary<int, List<Vector2i>>();
        foreach (var tile in index.Entrances)
        {
            var distance = (new Vector2(tile.X + 0.5f, tile.Y + 0.5f) - center.Position).Length();
            if (distance < min || distance > max)
                continue;

            var building = BuildingBehind(index, tile);
            if (!byBuilding.TryGetValue(building, out var doors))
                byBuilding[building] = doors = new List<Vector2i>();
            doors.Add(tile);
        }

        var candidates = new List<Vector2i>();
        var buildings = byBuilding.Values.ToList();
        _random.Shuffle(buildings);
        foreach (var doors in buildings)
            candidates.Add(_random.Pick(doors));

        foreach (var tile in candidates.Take(PlacementTries))
        {
            var spot = new MapCoordinates(new Vector2(tile.X + 0.5f, tile.Y + 0.5f), center.MapId);
            if (NearestPlayer(spot) >= clearance && IsFree(spot))
                return spot;
        }

        return null;
    }

    /// <summary>The building whose door the street tile stands at; -1 when none is found beside it.</summary>
    private static int BuildingBehind(NCCityBuildingIndex index, Vector2i tile)
    {
        for (var radius = 1; radius <= 2; radius++)
        {
            foreach (var offset in new[] { new Vector2i(radius, 0), new Vector2i(-radius, 0), new Vector2i(0, radius), new Vector2i(0, -radius) })
            {
                if (index.TileToBuilding.TryGetValue(tile + offset, out var building))
                    return building;
            }
        }

        return -1;
    }

    /// <summary>A street tile against a building, where a vendor sets up out of the way.</summary>
    private MapCoordinates? FindStallSpot(NCCityBuildingIndex index, MapCoordinates center, NCStreetLifePrototype settings)
    {
        for (var i = 0; i < PlacementTries; i++)
        {
            if (FindStreet(index, center, settings.SpawnMin, settings.SpawnMax, settings.SpawnMin) is not { } spot)
                continue;

            var tile = new Vector2i((int) MathF.Floor(spot.Position.X), (int) MathF.Floor(spot.Position.Y));
            if (index.TileToBuilding.ContainsKey(tile + new Vector2i(1, 0)) ||
                index.TileToBuilding.ContainsKey(tile + new Vector2i(-1, 0)) ||
                index.TileToBuilding.ContainsKey(tile + new Vector2i(0, 1)) ||
                index.TileToBuilding.ContainsKey(tile + new Vector2i(0, -1)))
            {
                return spot;
            }
        }

        return null;
    }

    private bool IsFree(MapCoordinates spot)
    {
        var mapUid = _map.GetMapOrInvalid(spot.MapId);
        return _map.TryFindGridAt(mapUid, spot.Position, out var gridUid, out var grid) &&
               _map.TryGetTileRef(gridUid, grid, spot.Position, out var tile) &&
               !tile.Tile.IsEmpty &&
               !_turf.IsTileBlocked(gridUid, tile.GridIndices, CollisionGroup.Impassable, grid);
    }

    #endregion
}
