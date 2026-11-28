// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using System.Linq;
using System.Numerics;
using Content.Server._NC.Bank;
using Content.Server._NC.Dispatch;
using Content.Shared._NC.City.Map;
using Content.Shared._NC.Coordinates.Systems;
using Content.Shared._NC.Corporations;
using Content.Shared._NC.Corporations.Supply;
using Content.Shared.Access.Systems;
using Content.Shared.GameTicking;
using Content.Shared.Interaction;
using Content.Shared.Mind.Components;
using Content.Shared.Popups;
using Content.Shared.Storage.Components;
using Content.Shared.Storage.EntitySystems;
using Robust.Server.GameObjects;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._NC.Corporations;

/// <summary>
/// Corporate supply orders. The corporation head orders goods at the supply terminal, paid from the field
/// department account. When the order is packed a cargo AV flies to the corporation's landing pad and waits
/// there until someone unloads it with a click: the goods come out in locked corporation crates on the pad and
/// the AV flies away. Orders live for the current round only.
/// </summary>
public sealed partial class NCCorpSupplySystem : EntitySystem
{
    private static readonly TimeSpan UpdateInterval = TimeSpan.FromSeconds(1);

    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private UserInterfaceSystem _ui = default!;
    [Dependency] private AccessReaderSystem _access = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedEntityStorageSystem _storage = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private Robust.Shared.Audio.Systems.SharedAudioSystem _audio = default!;
    [Dependency] private NCMapCoordinatesSystem _mapCoordinates = default!;
    [Dependency] private NCBankSystem _bank = default!;
    [Dependency] private NCCorpContractSystem _contracts = default!;
    [Dependency] private NCDispatchSystem _dispatch = default!;

    private readonly List<Order> _orders = new();
    private int _nextId = 1;
    private TimeSpan _nextUpdate;

    public sealed class Order
    {
        public int Id;
        public ProtoId<NCCorpSupplyCatalogPrototype> Catalog;
        public ProtoId<NCCorpSalesPrototype> Corporation;
        public readonly List<(int Entry, int Packs)> Lines = new();
        public long Cost;
        public TimeSpan ReadyAt;
        public NCCorpSupplyOrderStatus Status;
        public EntityUid? Ship;
        public EntityUid? Pad;

        public int Packs => Lines.Sum(line => line.Packs);
    }

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<NCCorpSupplyConsoleComponent, BoundUIOpenedEvent>((ent, ref _) => UpdateUi(ent));
        SubscribeLocalEvent<NCCorpSupplyConsoleComponent, NCCorpSupplyOrderMessage>(OnOrder);
        SubscribeLocalEvent<NCCorpSupplyShipComponent, InteractHandEvent>(OnShipInteract);
        SubscribeLocalEvent<MindContainerComponent, NCCityMapCollectMarkersEvent>(OnCollectMarkers);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(_ =>
        {
            _orders.Clear();
            _nextId = 1;
        });
    }

    /// <summary>Orders not unloaded yet, oldest first.</summary>
    public IReadOnlyList<Order> GetOrders()
    {
        return _orders;
    }

    #region Ordering

    private void OnOrder(Entity<NCCorpSupplyConsoleComponent> ent, ref NCCorpSupplyOrderMessage args)
    {
        TryOrder(ent, args.Actor, args.Packs);
        UpdateUi(ent);
    }

    /// <summary>Places an order at a supply terminal and pays it from the field department account.</summary>
    public bool TryOrder(Entity<NCCorpSupplyConsoleComponent> console, EntityUid user, Dictionary<int, int> packs, bool quiet = false)
    {
        if (!CanOrder(console, user, packs, out var cost, quiet))
            return false;

        var catalog = _prototypes.Index(console.Comp.Catalog);
        var sales = _prototypes.Index(catalog.Corporation);
        var order = new Order
        {
            Id = _nextId++,
            Catalog = catalog.ID,
            Corporation = catalog.Corporation,
            Cost = cost,
            ReadyAt = _timing.CurTime + catalog.LeadTime,
            Status = NCCorpSupplyOrderStatus.Preparing,
        };

        foreach (var (entry, count) in packs.OrderBy(pair => pair.Key))
        {
            if (count > 0)
                order.Lines.Add((entry, count));
        }

        if (!_bank.TryGetDepartmentAccount(sales.Department, out var account) ||
            !_bank.TryPayPurchase(account, cost, Loc.GetString("nc-corp-supply-order-note", ("id", order.Id)), user))
        {
            return false;
        }

        _orders.Add(order);
        if (!quiet)
        {
            _popup.PopupEntity(Loc.GetString("nc-corp-supply-ordered",
                ("id", order.Id),
                ("minutes", (int) Math.Ceiling(catalog.LeadTime.TotalMinutes))), console, user);
        }

        return true;
    }

    public bool CanOrder(Entity<NCCorpSupplyConsoleComponent> console, EntityUid user, Dictionary<int, int> packs, out long cost, bool quiet = false)
    {
        cost = 0;
        string? error = null;
        if (!_prototypes.TryIndex(console.Comp.Catalog, out var catalog) ||
            !_prototypes.TryIndex(catalog.Corporation, out var sales))
        {
            error = "nc-corp-supply-unavailable";
        }
        else if (!_access.IsAllowed(user, console))
            error = "nc-corp-supply-no-access";
        else if (packs.Values.Sum() <= 0 || packs.Any(pair => pair.Value < 0 || pair.Key < 0 || pair.Key >= catalog.Entries.Count))
            error = "nc-corp-supply-empty";
        else if (packs.Values.Sum() > catalog.MaximumPacks)
            error = "nc-corp-supply-too-large";
        else if (!HasPad(catalog.Corporation))
            error = "nc-corp-supply-no-pad";
        else
        {
            foreach (var (entry, count) in packs)
                cost += catalog.Entries[entry].Price * count;

            if (!_bank.TryGetDepartmentAccount(sales.Department, out var account))
                error = "nc-corp-supply-unavailable";
            else if (account.Balance < cost)
                error = "nc-corp-supply-no-money";
        }

        if (error == null)
            return true;

        if (!quiet)
            _popup.PopupEntity(Loc.GetString(error), console, user);
        return false;
    }

    private bool HasPad(ProtoId<NCCorpSalesPrototype> corporation)
    {
        var query = EntityQueryEnumerator<NCCorpSupplyPadComponent>();
        while (query.MoveNext(out _, out var pad))
        {
            if (pad.Corporation == corporation)
                return true;
        }

        return false;
    }

    private void UpdateUi(Entity<NCCorpSupplyConsoleComponent> console)
    {
        if (!_prototypes.TryIndex(console.Comp.Catalog, out var catalog) ||
            !_prototypes.TryIndex(catalog.Corporation, out var sales))
        {
            return;
        }

        var now = _timing.CurTime;
        var balance = _bank.TryGetDepartmentAccount(sales.Department, out var account) ? account.Balance : 0;
        var orders = _orders
            .Where(order => order.Corporation == catalog.Corporation)
            .Select(order => new NCCorpSupplyOrderView(
                order.Id,
                order.Status,
                order.ReadyAt > now ? order.ReadyAt - now : TimeSpan.Zero,
                order.Cost,
                order.Packs,
                CrateCount(order, catalog)))
            .ToList();

        _ui.SetUiState(console.Owner, NCCorpSupplyUiKey.Key,
            new NCCorpSupplyUiState(catalog.ID, balance, HasPad(catalog.Corporation), orders));
    }

    private static int CrateCount(Order order, NCCorpSupplyCatalogPrototype catalog)
    {
        return (order.Packs + catalog.CrateCapacity - 1) / Math.Max(1, catalog.CrateCapacity);
    }

    #endregion

    #region Delivery

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        var now = _timing.CurTime;
        if (now < _nextUpdate)
            return;

        _nextUpdate = now + UpdateInterval;
        var changed = false;
        foreach (var order in _orders.ToArray())
        {
            switch (order.Status)
            {
                case NCCorpSupplyOrderStatus.Preparing when now >= order.ReadyAt:
                    order.Status = NCCorpSupplyOrderStatus.Waiting;
                    changed = true;
                    goto case NCCorpSupplyOrderStatus.Waiting;
                case NCCorpSupplyOrderStatus.Waiting:
                    changed |= TryDispatch(order, now);
                    break;
                case NCCorpSupplyOrderStatus.Arrived:
                    changed |= UpdateShip(order, now);
                    break;
            }
        }

        if (changed)
            RefreshConsoles();
    }

    /// <summary>Sends the cargo AV to a free pad of the corporation.</summary>
    private bool TryDispatch(Order order, TimeSpan now)
    {
        if (!_prototypes.TryIndex(order.Catalog, out var catalog))
            return false;

        var query = EntityQueryEnumerator<NCCorpSupplyPadComponent>();
        while (query.MoveNext(out var pad, out var comp))
        {
            if (comp.Corporation != order.Corporation ||
                _orders.Any(other => other.Pad == pad && other.Status == NCCorpSupplyOrderStatus.Arrived))
            {
                continue;
            }

            var ship = Spawn(catalog.Ship, _transform.GetMapCoordinates(pad));
            var shipComp = EnsureComp<NCCorpSupplyShipComponent>(ship);
            shipComp.Phase = NCCorpSupplyShipPhase.Arriving;
            shipComp.PhaseStart = now;
            Dirty(ship, shipComp);
            _audio.PlayPvs(shipComp.LandingSound, ship);
            order.Ship = ship;
            order.Pad = pad;
            order.Status = NCCorpSupplyOrderStatus.Arrived;
            return true;
        }

        return false;
    }

    private bool UpdateShip(Order order, TimeSpan now)
    {
        if (order.Ship is not { } ship || TerminatingOrDeleted(ship) ||
            !TryComp<NCCorpSupplyShipComponent>(ship, out var comp))
        {
            // The AV was removed by an admin: try again.
            order.Status = NCCorpSupplyOrderStatus.Waiting;
            order.Ship = null;
            order.Pad = null;
            return true;
        }

        switch (comp.Phase)
        {
            case NCCorpSupplyShipPhase.Arriving when now - comp.PhaseStart >= NCCorpSupplyShipComponent.ArrivalTime:
                SetPhase((ship, comp), NCCorpSupplyShipPhase.Landed, now);
                AnnounceLanding(order);
                return true;
            case NCCorpSupplyShipPhase.Unloading when now - comp.PhaseStart >= NCCorpSupplyShipComponent.UnloadTime:
                if (_prototypes.TryIndex(order.Catalog, out var catalog))
                    SpawnCrates(order, catalog, Transform(ship).Coordinates);
                _audio.PlayPvs(comp.UnloadSound, ship);
                _audio.PlayPvs(comp.TakeoffSound, ship);
                SetPhase((ship, comp), NCCorpSupplyShipPhase.Departing, now);
                return true;
            case NCCorpSupplyShipPhase.Departing when now - comp.PhaseStart >= NCCorpSupplyShipComponent.DepartureTime:
                QueueDel(ship);
                _orders.Remove(order);
                return true;
        }

        return false;
    }

    private void SetPhase(Entity<NCCorpSupplyShipComponent> ship, NCCorpSupplyShipPhase phase, TimeSpan now)
    {
        ship.Comp.Phase = phase;
        ship.Comp.PhaseStart = now;
        Dirty(ship);
    }

    private void OnShipInteract(Entity<NCCorpSupplyShipComponent> ent, ref InteractHandEvent args)
    {
        if (args.Handled)
            return;

        args.Handled = TryUnload(ent, args.User);
    }

    /// <summary>
    /// Unloads a landed cargo AV: it opens its cargo doors, the crates come out onto the pad after
    /// <see cref="NCCorpSupplyShipComponent.UnloadTime"/> and it flies away.
    /// </summary>
    public bool TryUnload(Entity<NCCorpSupplyShipComponent> ship, EntityUid? user)
    {
        var order = _orders.FirstOrDefault(order => order.Ship == ship.Owner);
        if (ship.Comp.Phase != NCCorpSupplyShipPhase.Landed || order == null ||
            !_prototypes.TryIndex(order.Catalog, out var catalog))
        {
            return false;
        }

        SetPhase(ship, NCCorpSupplyShipPhase.Unloading, _timing.CurTime);
        _audio.PlayPvs(ship.Comp.DoorsSound, ship);
        if (user != null)
            _popup.PopupEntity(Loc.GetString("nc-corp-supply-unloaded", ("id", order.Id)), ship, user.Value);
        RefreshConsoles();
        return true;
    }

    /// <summary>Crate positions on the 5x5 pad, from the middle outward.</summary>
    private static readonly Vector2[] CrateOffsets = BuildCrateOffsets();

    private static Vector2[] BuildCrateOffsets()
    {
        var offsets = new List<Vector2>();
        for (var x = -2; x <= 2; x++)
        {
            for (var y = -2; y <= 2; y++)
                offsets.Add(new Vector2(x, y));
        }

        return offsets.OrderBy(offset => offset.LengthSquared()).ThenBy(offset => offset.X).ThenBy(offset => offset.Y).ToArray();
    }

    private void SpawnCrates(Order order, NCCorpSupplyCatalogPrototype catalog, Robust.Shared.Map.EntityCoordinates center)
    {
        EntityUid? crate = null;
        var inCrate = 0;
        var crates = 0;
        foreach (var (entry, packs) in order.Lines)
        {
            var line = catalog.Entries[entry];
            for (var pack = 0; pack < packs; pack++)
            {
                if (crate == null || inCrate >= catalog.CrateCapacity)
                {
                    crate = Spawn(catalog.Crate, center.Offset(CrateOffsets[crates++ % CrateOffsets.Length]));
                    inCrate = 0;
                }

                inCrate++;
                for (var i = 0; i < line.Amount; i++)
                {
                    var item = Spawn(line.Item, Transform(crate.Value).Coordinates);
                    if (!_storage.Insert(item, crate.Value))
                        _transform.SetCoordinates(item, Transform(crate.Value).Coordinates);
                }
            }
        }
    }

    private void AnnounceLanding(Order order)
    {
        if (!_prototypes.TryIndex(order.Corporation, out var sales))
            return;

        var location = Loc.GetString("nc-dispatch-location-unknown");
        if (order.Pad is { } pad)
            location = _dispatch.DescribeLocation(pad);

        var header = Loc.GetString("nc-corp-supply-notification-header", ("corporation", Loc.GetString(sales.Name)));
        var text = Loc.GetString("nc-corp-supply-landed", ("id", order.Id), ("location", location));
        var query = EntityQueryEnumerator<MindContainerComponent>();
        while (query.MoveNext(out var uid, out var mind))
        {
            if (mind.HasMind && _contracts.IsEmployee(uid, order.Corporation))
                _dispatch.Notify(uid, header, text);
        }
    }

    #endregion

    /// <summary>Corporation staff see where their cargo AV is on the city map.</summary>
    private void OnCollectMarkers(Entity<MindContainerComponent> ent, ref NCCityMapCollectMarkersEvent args)
    {
        foreach (var order in _orders)
        {
            if (order.Status != NCCorpSupplyOrderStatus.Arrived || order.Pad is not { } pad ||
                !_contracts.IsEmployee(ent, order.Corporation) ||
                !_mapCoordinates.TryGetCoordinates(pad, out var at))
            {
                continue;
            }

            args.Markers.Add(new NCCityMapMarker(
                Loc.GetString("nc-corp-supply-map-marker", ("id", order.Id)),
                at.NetworkId.ToString(),
                at.Z,
                at.Position,
                true));
        }
    }

    private void RefreshConsoles()
    {
        var query = EntityQueryEnumerator<NCCorpSupplyConsoleComponent>();
        while (query.MoveNext(out var uid, out var console))
        {
            if (_ui.IsUiOpen(uid, NCCorpSupplyUiKey.Key))
                UpdateUi((uid, console));
        }
    }
}
