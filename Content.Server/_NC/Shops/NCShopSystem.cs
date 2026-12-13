// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using System.Linq;
using Content.Server._NC.Bank;
using Content.Shared._NC.Shops;
using Content.Shared._NC.Vehicle.Components;
using Content.Shared.Access.Systems;
using Content.Shared.GameTicking;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Item;
using Content.Shared.Popups;
using Robust.Server.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Physics.Components;
using Robust.Shared.Prototypes;

namespace Content.Server._NC.Shops;

/// <summary>
/// Shop vending machines. Each machine sells its catalog for money taken straight from the buyer's bank account
/// (the money leaves the economy) and holds a fixed stock that refills every round. Small goods go into the
/// buyer's hands; furniture and other big things appear at the nearest pickup point, or in front of the machine.
/// Vehicles are delivered only onto a clear vehicle bay (<see cref="NCShopPickupPointComponent.Vehicles"/>) and
/// raise <see cref="NCShopGoodsDispensedEvent"/> so the vehicle is registered to the buyer.
/// </summary>
public sealed partial class NCShopSystem : EntitySystem
{
    private const float PickupRange = 8f;

    /// <summary>How far a car dealer looks for its delivery bay.</summary>
    private const float VehicleBayRange = 14f;

    [Dependency] private readonly AccessReaderSystem _access = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private IComponentFactory _factory = default!;
    [Dependency] private UserInterfaceSystem _ui = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private NCBankSystem _bank = default!;
    [Dependency] private Content.Server._NC.Forensics.NCBallisticsSystem _ballistics = default!;

    private readonly Dictionary<EntityUid, int[]> _stock = new();

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<NCShopComponent, BoundUIOpenedEvent>((ent, ref _) => UpdateUi(ent));
        SubscribeLocalEvent<NCShopComponent, NCShopBuyMessage>(OnBuy);
        SubscribeLocalEvent<NCShopComponent, ComponentShutdown>((ent, ref _) => _stock.Remove(ent));
        SubscribeLocalEvent<RoundRestartCleanupEvent>(_ => _stock.Clear());
    }

    /// <summary>What is left of each catalog line this round.</summary>
    public int[] GetStock(Entity<NCShopComponent> shop)
    {
        if (!_stock.TryGetValue(shop, out var stock))
        {
            var catalog = _prototypes.Index(shop.Comp.Catalog);
            stock = catalog.Entries.Select(entry => entry.Stock).ToArray();
            _stock[shop] = stock;
        }

        return stock;
    }

    private void OnBuy(Entity<NCShopComponent> ent, ref NCShopBuyMessage args)
    {
        var user = args.Actor;
        string error;
        bool bought;
        if (ent.Comp.Department is { } department)
        {
            bought = TryBuyForDepartment(ent, user, department, args.Index, out error);
        }
        else if (args.Cash)
        {
            bought = TryBuyCash(ent, user, args.Index, out error);
        }
        else if (ent.Comp.CashOnly)
        {
            bought = false;
            error = "nc-shop-error-cash-only";
        }
        else if (!_bank.TryGetCharacterAccount(user, out var account))
        {
            _popup.PopupEntity(() => Loc.GetString("nc-shop-error-no-account"), ent, user);
            return;
        }
        else
        {
            bought = TryBuy(ent, user, account, args.Index, out error);
        }

        if (bought)
            _popup.PopupEntity(() => Loc.GetString("nc-shop-bought"), ent, user);
        else
            _popup.PopupEntity(() => Loc.GetString(error), ent, user);

        UpdateUi(ent);
    }

    /// <summary>Sells one of a catalog line to the user, paid from the given account.</summary>
    public bool TryBuy(Entity<NCShopComponent> shop, EntityUid user, NCBankAccountRecord account, int index, out string error)
    {
        if (shop.Comp.CashOnly)
        {
            error = "nc-shop-error-cash-only";
            return false;
        }

        return TryBuyCore(shop, user, index, false, (price, item) => _bank.TryPayPurchase(account, price, item, user), out error);
    }

    /// <summary>
    /// Hands one of a catalog line to a member of the machine's department, paid from the department budget. Only
    /// those the machine's access reader lets in can buy.
    /// </summary>
    public bool TryBuyForDepartment(Entity<NCShopComponent> shop, EntityUid user,
        ProtoId<Content.Shared._NC.Bank.NCBankDepartmentPrototype> department, int index, out string error)
    {
        if (!_access.IsAllowed(user, shop))
        {
            error = "nc-shop-error-access";
            return false;
        }

        if (!_bank.TryGetDepartmentAccount(department, out var account))
        {
            error = "nc-shop-error-no-budget";
            return false;
        }

        if (!TryBuyCore(shop, user, index, false, (price, item) => _bank.TryPayPurchase(account, price, item, user), out error))
        {
            if (error == "nc-shop-error-funds")
                error = "nc-shop-error-funds-budget";
            return false;
        }

        return true;
    }

    /// <summary>Sells one of a catalog line to the user, paid in cash they carry. Cars are sold only through an account.</summary>
    public bool TryBuyCash(Entity<NCShopComponent> shop, EntityUid user, int index, out string error) =>
        TryBuyCore(shop, user, index, true, (price, _) => _bank.TryPayCash(user, price), out error);

    private bool TryBuyCore(Entity<NCShopComponent> shop, EntityUid user, int index, bool cash,
        Func<int, string, bool> pay, out string error)
    {
        error = string.Empty;
        var catalog = _prototypes.Index(shop.Comp.Catalog);
        var stock = GetStock(shop);
        if (index < 0 || index >= catalog.Entries.Count)
        {
            error = "nc-shop-error-unknown";
            return false;
        }

        var entry = catalog.Entries[index];
        if (cash && IsVehicle(entry.Item))
        {
            error = "nc-shop-error-cash-vehicle";
            return false;
        }

        if (stock[index] == 0)
        {
            error = "nc-shop-error-sold-out";
            return false;
        }

        // A vehicle needs a clear bay; nothing is charged when there is none.
        EntityUid? bay = null;
        if (IsVehicle(entry.Item))
        {
            bay = FindVehicleBay(shop);
            if (bay == null)
            {
                error = "nc-shop-error-no-bay";
                return false;
            }

            if (!IsBayClear(bay.Value))
            {
                error = "nc-shop-error-bay-occupied";
                return false;
            }
        }

        var attempt = new NCShopPurchaseAttemptEvent(user, entry.Item);
        RaiseLocalEvent(ref attempt);
        if (attempt.Error is { } refused)
        {
            error = refused;
            return false;
        }

        if (!pay(entry.Price, entry.Item))
        {
            error = cash ? "nc-shop-error-funds-cash" : "nc-shop-error-funds";
            return false;
        }

        if (shop.Comp.Revenue is { } revenue)
            _bank.PayShopRevenue(revenue, entry.Price, entry.Item);

        // A negative stock never runs out.
        if (stock[index] > 0)
            stock[index]--;
        var goods = bay is { } vehicleBay ? DeliverVehicle(vehicleBay, entry.Item) : Dispense(shop, user, entry.Item);
        var dispensed = new NCShopGoodsDispensedEvent(user);
        RaiseLocalEvent(goods, ref dispensed);
        if (catalog.RegistersWeapons)
            _ballistics.TryRegister(goods, Name(user), Loc.GetString(catalog.Name));
        return true;
    }

    private EntityUid Dispense(EntityUid shop, EntityUid user, EntProtoId item)
    {
        var prototype = _prototypes.Index(item);
        if (prototype.TryGetComponent<ItemComponent>(out _, _factory))
        {
            var goods = Spawn(item, Transform(user).Coordinates);
            _hands.TryPickupAnyHand(user, goods);
            return goods;
        }

        return Spawn(item, GetPickupSpot(shop));
    }

    private bool IsVehicle(EntProtoId item) =>
        _prototypes.Index(item).TryGetComponent<NCVehicleComponent>(out _, _factory);

    /// <summary>The nearest vehicle bay of a car dealer.</summary>
    public EntityUid? FindVehicleBay(EntityUid shop)
    {
        var xform = Transform(shop);
        var origin = _transform.GetWorldPosition(xform);
        EntityUid? best = null;
        var bestDistance = float.MaxValue;
        foreach (var point in _lookup.GetEntitiesInRange<NCShopPickupPointComponent>(xform.Coordinates, VehicleBayRange))
        {
            if (!point.Comp.Vehicles)
                continue;

            var distance = (_transform.GetWorldPosition(point) - origin).LengthSquared();
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = point;
            }
        }

        return best;
    }

    /// <summary>The bay's area in world space: its centre, its half size and its rotation.</summary>
    private (MapCoordinates Centre, System.Numerics.Vector2 Half, Angle Rotation) BayArea(Entity<NCShopPickupPointComponent> bay)
    {
        var (position, rotation) = _transform.GetWorldPositionRotation(bay);
        var centre = position + rotation.RotateVec(bay.Comp.Offset);
        return (new MapCoordinates(centre, Transform(bay).MapID), bay.Comp.Size / 2, rotation);
    }

    /// <summary>Where a vehicle delivered to this bay stands and which way it faces.</summary>
    public bool TryGetBayPlacement(EntityUid bay, out MapCoordinates centre, out Angle rotation)
    {
        centre = MapCoordinates.Nullspace;
        rotation = Angle.Zero;
        if (!TryComp<NCShopPickupPointComponent>(bay, out var point) || !point.Vehicles)
            return false;
        (centre, _, rotation) = BayArea((bay, point));
        return true;
    }

    /// <summary>Whether nothing loose stands on the bay: no vehicle, person or object.</summary>
    public bool IsBayClear(EntityUid bay)
    {
        if (!TryComp<NCShopPickupPointComponent>(bay, out var point))
            return false;

        var (centre, half, rotation) = BayArea((bay, point));
        var box = new Box2Rotated(Box2.CenteredAround(centre.Position, half * 2), rotation, centre.Position);
        foreach (var other in _lookup.GetEntitiesIntersecting(centre.MapId, box))
        {
            if (other == bay || Transform(other).Anchored)
                continue;

            if (TryComp<PhysicsComponent>(other, out var body) && body.CanCollide)
                return false;
        }

        return true;
    }

    /// <summary>Spawns a vehicle on the bay's centre, its nose pointing the bay's way.</summary>
    private EntityUid DeliverVehicle(EntityUid bay, EntProtoId item)
    {
        var (centre, _, rotation) = BayArea((bay, Comp<NCShopPickupPointComponent>(bay)));
        var vehicle = Spawn(item, centre);
        _transform.SetWorldRotation(vehicle, rotation);
        return vehicle;
    }

    /// <summary>The nearest pickup point, or the tile in front of the machine.</summary>
    public EntityCoordinates GetPickupSpot(EntityUid shop)
    {
        var xform = Transform(shop);
        EntityUid? best = null;
        var bestDistance = float.MaxValue;
        var origin = _transform.GetWorldPosition(xform);
        foreach (var point in _lookup.GetEntitiesInRange<NCShopPickupPointComponent>(xform.Coordinates, PickupRange))
        {
            // Vehicle bays take vehicles only.
            if (point.Comp.Vehicles)
                continue;

            var distance = (_transform.GetWorldPosition(point) - origin).LengthSquared();
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = point;
            }
        }

        if (best is { } pickup)
            return Transform(pickup).Coordinates;

        // Machines face south by default; "in front" turns with them.
        var forward = xform.LocalRotation.RotateVec(new System.Numerics.Vector2(0, -1));
        return xform.Coordinates.Offset(forward);
    }

    private void UpdateUi(Entity<NCShopComponent> ent)
    {
        var catalog = _prototypes.Index(ent.Comp.Catalog);
        var stock = GetStock(ent);
        var lines = catalog.Entries
            .Select((entry, index) => new NCShopLine(index, entry.Item, entry.Price, stock[index], IsVehicle(entry.Item)))
            .ToList();

        if (ent.Comp.Department is { } department)
        {
            var hasBudget = _bank.TryGetDepartmentAccount(department, out var budget);
            var name = _bank.GetAccountName(department) ?? department.Id;
            foreach (var actor in _ui.GetActors(ent.Owner, NCShopUiKey.Key).ToList())
            {
                _ui.SetUiState(ent.Owner, NCShopUiKey.Key,
                    new NCShopUiState(catalog.ID, hasBudget, hasBudget ? budget.Balance : 0, lines, 0, false, name));
            }

            return;
        }

        foreach (var actor in _ui.GetActors(ent.Owner, NCShopUiKey.Key).ToList())
        {
            var hasAccount = _bank.TryGetCharacterAccount(actor, out var account);
            _ui.SetUiState(ent.Owner, NCShopUiKey.Key,
                new NCShopUiState(catalog.ID, hasAccount, hasAccount ? account.Balance : 0, lines,
                    _bank.CountCash(actor), ent.Comp.CashOnly));
        }
    }
}
