// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Server._NC.Bank;
using Content.Server._NC.Shops;
using Content.Shared._NC.Shops;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._NC.Shops;

[TestFixture]
[TestOf(typeof(NCShopSystem))]
[NonParallelizable]
public sealed class NCShopTest : GameTest
{
    public override PoolSettings PoolSettings => new()
    {
        Connected = false,
        Dirty = true,
    };

    /// <summary>Every catalog line is a real entity with a positive price and stock.</summary>
    [Test]
    public async Task CatalogsAreConsistent()
    {
        await Server.WaitAssertion(() =>
        {
            foreach (var catalog in SProtoMan.EnumeratePrototypes<NCShopCatalogPrototype>())
            {
                Assert.That(catalog.Entries, Is.Not.Empty, catalog.ID);
                foreach (var entry in catalog.Entries)
                {
                    Assert.That(SProtoMan.HasIndex<EntityPrototype>(entry.Item), $"{catalog.ID}: {entry.Item}");
                    Assert.That(entry.Price, Is.GreaterThan(0), $"{catalog.ID}: {entry.Item}");
                    Assert.That(entry.Stock, Is.Not.Zero.And.GreaterThanOrEqualTo(-1), $"{catalog.ID}: {entry.Item}");
                    Assert.That(SProtoMan.HasIndex<NCShopCategoryPrototype>(entry.Category), $"{catalog.ID}: {entry.Item}");
                }
            }
        });
    }

    /// <summary>The shop window puts every line under the tab of its category, one tab per category sold.</summary>
    [Test]
    public async Task WindowShowsOneTabPerCategory()
    {
        await Client.WaitAssertion(() =>
        {
            var catalog = CProtoMan.Index<NCShopCatalogPrototype>(new ProtoId<NCShopCatalogPrototype>("NCShopClothing"));
            var lines = catalog.Entries.Select((entry, index) => new NCShopLine(index, entry.Item, entry.Price, entry.Stock)).ToList();
            var window = new Content.Client._NC.Shops.NCShopWindow();
            window.UpdateState(new NCShopUiState(catalog.ID, true, 100000, lines));

            var categories = catalog.Entries.Select(entry => entry.Category.Id).Distinct().Count();
            Assert.That(categories, Is.GreaterThan(1));
            Assert.That(window.Tabs.ChildCount, Is.EqualTo(categories));
            Assert.That(window.Tabs.TabsVisible, Is.True);

            // A shop that sells one kind of thing shows no tab bar.
            var materials = CProtoMan.Index<NCShopCatalogPrototype>(new ProtoId<NCShopCatalogPrototype>("NCShopMaterials"));
            window.UpdateState(new NCShopUiState(materials.ID, true, 100000,
                materials.Entries.Select((entry, index) => new NCShopLine(index, entry.Item, entry.Price, entry.Stock)).ToList()));
            Assert.That(window.Tabs.ChildCount, Is.EqualTo(1));
            Assert.That(window.Tabs.TabsVisible, Is.False);
            window.Close();
        });
    }

    /// <summary>
    /// A purchase updates the open window in place: the same tabs and rows stay, so the list does not scroll back
    /// to the top; only the stock, the buy buttons and the balance change.
    /// </summary>
    [Test]
    public async Task PurchaseUpdatesTheWindowInPlace()
    {
        await Client.WaitAssertion(() =>
        {
            var catalog = CProtoMan.Index<NCShopCatalogPrototype>(new ProtoId<NCShopCatalogPrototype>("NCShopClothing"));
            var lines = catalog.Entries.Select((entry, index) => new NCShopLine(index, entry.Item, entry.Price, entry.Stock)).ToList();
            var window = new Content.Client._NC.Shops.NCShopWindow();
            window.UpdateState(new NCShopUiState(catalog.ID, true, 100000, lines));
            var tab = window.Tabs.GetChild(0);

            var bought = lines.ToList();
            bought[0] = bought[0] with { Stock = bought[0].Stock - 1 };
            window.UpdateState(new NCShopUiState(catalog.ID, true, 100000 - bought[0].Price, bought));

            Assert.That(window.Tabs.GetChild(0), Is.SameAs(tab), "The tab and its scroll position are kept.");
            window.Close();
        });
    }

    /// <summary>
    /// Goods, flatpacked furniture included, go into the buyer's hands; the account pays the price, stock
    /// runs out, and an empty account cannot buy.
    /// </summary>
    [Test]
    public async Task BuyingTakesMoneyAndStock()
    {
        var shops = Server.System<NCShopSystem>();
        var hands = Server.System<Content.Shared.Hands.EntitySystems.SharedHandsSystem>();
        var map = await Pair.CreateTestMap();

        await Server.WaitAssertion(() =>
        {
            var coords = map.GridCoords;
            var groceryUid = SEntMan.SpawnEntity("NCShopGroceriesVendomat", coords);
            var furnitureUid = SEntMan.SpawnEntity("NCShopFurnitureVendomat", coords.Offset(new System.Numerics.Vector2(3, 0)));
            var buyer = SEntMan.SpawnEntity("MobHuman", coords.Offset(new System.Numerics.Vector2(1, 0)));
            var account = new NCBankAccountRecord(990010, "NC-990010", 4250, null, 1000);
            var poor = new NCBankAccountRecord(990011, "NC-990011", 4251, null, 0);

            var grocery = new Entity<NCShopComponent>(groceryUid, SEntMan.GetComponent<NCShopComponent>(groceryUid));
            var furniture = new Entity<NCShopComponent>(furnitureUid, SEntMan.GetComponent<NCShopComponent>(furnitureUid));
            var groceryCatalog = SProtoMan.Index(grocery.Comp.Catalog);
            var furnitureCatalog = SProtoMan.Index(furniture.Comp.Catalog);

            var bread = groceryCatalog.Entries.FindIndex(entry => entry.Item == "FoodBreadPlain");
            var startStock = shops.GetStock(grocery)[bread];
            Assert.That(shops.TryBuy(grocery, buyer, account, bread, out _), Is.True);
            Assert.That(account.Balance, Is.EqualTo(1000 - groceryCatalog.Entries[bread].Price));
            Assert.That(shops.GetStock(grocery)[bread], Is.EqualTo(startStock - 1));
            var held = hands.EnumerateHeld(buyer).Single();
            Assert.That(SEntMan.GetComponent<MetaDataComponent>(held).EntityPrototype?.ID, Is.EqualTo("FoodBreadPlain"));

            Assert.That(shops.TryBuy(grocery, buyer, poor, bread, out var funds), Is.False);
            Assert.That(funds, Is.EqualTo("nc-shop-error-funds"));

            // Furniture comes flatpacked, so it is carried home like any other item.
            var bed = furnitureCatalog.Entries.FindIndex(entry => entry.Item == "NCFurnitureBedFlatpack");
            Assert.That(shops.TryBuy(furniture, buyer, account, bed, out _), Is.True);
            Assert.That(hands.EnumerateHeld(buyer)
                .Select(uid => SEntMan.GetComponent<MetaDataComponent>(uid).EntityPrototype?.ID),
                Does.Contain("NCFurnitureBedFlatpack"));

            var stock = shops.GetStock(furniture);
            stock[bed] = 0;
            Assert.That(shops.TryBuy(furniture, buyer, account, bed, out var soldOut), Is.False);
            Assert.That(soldOut, Is.EqualTo("nc-shop-error-sold-out"));
        });
    }

    /// <summary>
    /// Cash pays exactly the price from what the buyer carries, with no account needed; too little cash refuses
    /// the sale and takes nothing; cars are sold through an account only; a street vendor takes cash only.
    /// </summary>
    [Test]
    public async Task CashPaysTheExactPriceWithoutAnAccount()
    {
        var shops = Server.System<NCShopSystem>();
        var bank = Server.System<NCBankSystem>();
        var map = await Pair.CreateTestMap();

        await Server.WaitAssertion(() =>
        {
            var coords = map.GridCoords;
            var groceryUid = SEntMan.SpawnEntity("NCShopGroceriesVendomat", coords);
            var buyer = SEntMan.SpawnEntity("MobHuman", coords.Offset(new System.Numerics.Vector2(1, 0)));
            var grocery = new Entity<NCShopComponent>(groceryUid, SEntMan.GetComponent<NCShopComponent>(groceryUid));
            var catalog = SProtoMan.Index(grocery.Comp.Catalog);
            var bread = catalog.Entries.FindIndex(entry => entry.Item == "FoodBreadPlain");
            var price = catalog.Entries[bread].Price;
            var startStock = shops.GetStock(grocery)[bread];

            // No cash: refused, nothing taken, stock untouched.
            Assert.That(bank.CountCash(buyer), Is.Zero);
            Assert.That(shops.TryBuyCash(grocery, buyer, bread, out var broke), Is.False);
            Assert.That(broke, Is.EqualTo("nc-shop-error-funds-cash"));
            Assert.That(shops.GetStock(grocery)[bread], Is.EqualTo(startStock));

            // A little less than the price is still refused and nothing is taken.
            bank.GiveCashTo(buyer, price - 1);
            Assert.That(shops.TryBuyCash(grocery, buyer, bread, out _), Is.False);
            Assert.That(bank.CountCash(buyer), Is.EqualTo(price - 1));

            // Enough cash: exactly the price leaves, the goods arrive, no account was involved.
            bank.GiveCashTo(buyer, 100);
            var before = bank.CountCash(buyer);
            Assert.That(shops.TryBuyCash(grocery, buyer, bread, out _), Is.True);
            Assert.That(bank.CountCash(buyer), Is.EqualTo(before - price));
            Assert.That(shops.GetStock(grocery)[bread], Is.EqualTo(startStock - 1));
        });
    }

    [Test]
    public async Task CarsTakeNoCashAndStreetVendorsTakeNothingElse()
    {
        var shops = Server.System<NCShopSystem>();
        var bank = Server.System<NCBankSystem>();
        var map = await Pair.CreateTestMap();

        await Server.WaitAssertion(() =>
        {
            var coords = map.GridCoords;
            var buyer = SEntMan.SpawnEntity("MobHuman", coords.Offset(new System.Numerics.Vector2(1, 0)));
            bank.GiveCashTo(buyer, 1_000_000);
            var account = new NCBankAccountRecord(990012, "NC-990012", 4252, null, 1_000_000);

            var dealerUid = SEntMan.SpawnEntity("NCShopCarDealerTerminal", coords.Offset(new System.Numerics.Vector2(4, 0)));
            var dealer = new Entity<NCShopComponent>(dealerUid, SEntMan.GetComponent<NCShopComponent>(dealerUid));
            var carCatalog = SProtoMan.Index(dealer.Comp.Catalog);
            Assert.That(carCatalog.Entries, Is.Not.Empty);
            var cashBefore = bank.CountCash(buyer);
            Assert.That(shops.TryBuyCash(dealer, buyer, 0, out var cars), Is.False);
            Assert.That(cars, Is.EqualTo("nc-shop-error-cash-vehicle"));
            Assert.That(bank.CountCash(buyer), Is.EqualTo(cashBefore), "A refused car sale takes no cash.");

            var vendorUid = SEntMan.SpawnEntity("NCMobHumanStreetVendorFood", coords.Offset(new System.Numerics.Vector2(2, 0)));
            var vendor = new Entity<NCShopComponent>(vendorUid, SEntMan.GetComponent<NCShopComponent>(vendorUid));
            Assert.That(vendor.Comp.CashOnly, Is.True);
            Assert.That(shops.TryBuy(vendor, buyer, account, 0, out var viaAccount), Is.False);
            Assert.That(viaAccount, Is.EqualTo("nc-shop-error-cash-only"));
            Assert.That(account.Balance, Is.EqualTo(1_000_000));
            Assert.That(shops.TryBuyCash(vendor, buyer, 0, out _), Is.True);
            Assert.That(bank.CountCash(buyer), Is.LessThan(cashBefore));
        });
    }

    /// <summary>The furniture store sells structures only as flatpacks that unpack into a real prototype.</summary>
    [Test]
    public async Task FurnitureComesFlatpacked()
    {
        var prototypes = Server.ResolveDependency<IPrototypeManager>();
        var factory = Server.ResolveDependency<IComponentFactory>();
        var catalog = prototypes.Index<NCShopCatalogPrototype>(new ProtoId<NCShopCatalogPrototype>("NCShopFurniture"));
        foreach (var entry in catalog.Entries)
        {
            var item = prototypes.Index(entry.Item);
            if (!item.TryGetComponent<Content.Shared.Construction.Components.FlatpackComponent>(out var flatpack, factory))
            {
                Assert.That(item.TryGetComponent<Content.Shared.Item.ItemComponent>(out _, factory), Is.True,
                    $"{entry.Item} is neither a flatpack nor a carriable item");
                continue;
            }

            Assert.That(flatpack.Entity, Is.Not.Null, entry.Item.Id);
            Assert.That(prototypes.HasIndex(flatpack.Entity!.Value), Is.True, entry.Item.Id);
        }

        await Task.CompletedTask;
    }
}
