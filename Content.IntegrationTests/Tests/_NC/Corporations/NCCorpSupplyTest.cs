// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using System.Collections.Generic;
using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Server._NC.Bank;
using Content.Server._NC.Corporations;
using Content.Shared._NC.Corporations;
using Content.Shared._NC.Corporations.Supply;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Lock;
using Content.Shared.Storage.Components;
using Robust.Shared.GameObjects;
using Robust.Shared.Timing;

namespace Content.IntegrationTests.Tests._NC.Corporations;

[TestFixture]
[TestOf(typeof(NCCorpSupplySystem))]
[NonParallelizable]
public sealed class NCCorpSupplyTest : GameTest
{
    public override PoolSettings PoolSettings => new()
    {
        Connected = false,
        Dirty = true,
    };

    [Test]
    public async Task CatalogsAreConsistent()
    {
        await Server.WaitAssertion(() =>
        {
            foreach (var catalog in SProtoMan.EnumeratePrototypes<NCCorpSupplyCatalogPrototype>())
            {
                Assert.That(SProtoMan.HasIndex(catalog.Corporation), catalog.ID);
                Assert.That(SProtoMan.HasIndex(catalog.Crate), catalog.ID);
                Assert.That(SProtoMan.HasIndex(catalog.Ship), catalog.ID);
                Assert.That(catalog.CrateCapacity, Is.GreaterThan(0), catalog.ID);
                foreach (var entry in catalog.Entries)
                {
                    Assert.That(SProtoMan.TryIndex(entry.Item, out var item) && !item.Abstract, $"{catalog.ID}: {entry.Item}");
                    Assert.That(entry.Price, Is.GreaterThan(0), $"{catalog.ID}: {entry.Item}");
                    Assert.That(entry.Amount, Is.GreaterThan(0), $"{catalog.ID}: {entry.Item}");
                }
            }

            foreach (var sales in SProtoMan.EnumeratePrototypes<NCCorpSalesPrototype>())
            {
                Assert.That(SProtoMan.EnumeratePrototypes<NCCorpSupplyCatalogPrototype>().Any(c => c.Corporation == sales.ID),
                    $"{sales.ID} has a supply catalog");
            }
        });
    }

    /// <summary>A supply crate fits in the back of the corporations' cargo vans.</summary>
    [TestCase("NCVehicleMilitechCargoVan2045", "NCCorpSupplyCrateMilitech")]
    [TestCase("NCVehicleBiotechnicaReeferVan2045", "NCCorpSupplyCrateBiotechnica")]
    public async Task SupplyCratesFitTheCargoVans(string van, string crate)
    {
        var map = await Pair.CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var storage = Server.System<Content.Shared.Storage.EntitySystems.SharedEntityStorageSystem>();
            var vehicle = SEntMan.SpawnEntity(van, map.GridCoords);
            var box = SEntMan.SpawnEntity(crate, map.GridCoords);
            Assert.That(storage.CanInsert(box, vehicle), Is.True);
            SEntMan.DeleteEntity(vehicle);
            SEntMan.DeleteEntity(box);
        });
    }

    /// <summary>
    /// The head orders steel, the department pays, the cargo AV lands on the pad, a click unloads two locked crates
    /// and the AV flies away.
    /// </summary>
    [Test]
    public async Task OrderFliesInAndUnloads()
    {
        var supply = Server.System<NCCorpSupplySystem>();
        var bank = Server.System<NCBankSystem>();
        var timing = Server.ResolveDependency<IGameTiming>();
        await PoolManager.WaitUntil(Server, () => bank.Ready);
        var map = await Pair.CreateTestMap();
        EntityUid console = default;
        EntityUid pad = default;
        EntityUid head = default;
        EntityUid clerk = default;
        long start = 0;

        await Server.WaitAssertion(() =>
        {
            Assert.That(bank.TryGetDepartmentAccount("Militech", out var account), Is.True);
            start = account.Balance;
            pad = SEntMan.SpawnEntity("NCCorpSupplyPadMilitech", map.GridCoords);
            console = SEntMan.SpawnEntity("NCCorpSupplyConsoleMilitech", map.GridCoords);
            head = SEntMan.SpawnEntity("MobHuman", map.GridCoords);
            clerk = SEntMan.SpawnEntity("MobHuman", map.GridCoords);
            var card = SEntMan.SpawnEntity("MilitechChiefIDCard", map.GridCoords);
            Assert.That(Server.System<SharedHandsSystem>().TryPickupAnyHand(head, card), Is.True);

            var terminal = new Entity<NCCorpSupplyConsoleComponent>(console, SEntMan.GetComponent<NCCorpSupplyConsoleComponent>(console));
            var order = new Dictionary<int, int> { [0] = 7 };
            Assert.That(supply.TryOrder(terminal, clerk, order, quiet: true), Is.False, "Only the head's access orders.");
            Assert.That(supply.TryOrder(terminal, head, order), Is.True);

            var catalog = SProtoMan.Index<NCCorpSupplyCatalogPrototype>("Militech");
            Assert.That(account.Balance, Is.EqualTo(start - catalog.Entries[0].Price * 7), "Paid from the department account.");
            var placed = supply.GetOrders().Single();
            Assert.That(placed.Status, Is.EqualTo(NCCorpSupplyOrderStatus.Preparing));
            placed.ReadyAt = timing.CurTime;
        });

        await Pair.RunSeconds(2);
        EntityUid ship = default;
        await Server.WaitAssertion(() =>
        {
            var placed = supply.GetOrders().Single();
            Assert.That(placed.Status, Is.EqualTo(NCCorpSupplyOrderStatus.Arrived));
            Assert.That(placed.Pad, Is.EqualTo(pad));
            ship = placed.Ship!.Value;
            Assert.That(SEntMan.GetComponent<NCCorpSupplyShipComponent>(ship).Phase, Is.EqualTo(NCCorpSupplyShipPhase.Arriving));
        });

        await Pair.RunSeconds(6);
        await Server.WaitAssertion(() =>
        {
            var comp = SEntMan.GetComponent<NCCorpSupplyShipComponent>(ship);
            Assert.That(comp.Phase, Is.EqualTo(NCCorpSupplyShipPhase.Landed));
            Assert.That(supply.TryUnload((ship, comp), clerk), Is.True);
            Assert.That(comp.Phase, Is.EqualTo(NCCorpSupplyShipPhase.Unloading), "The cargo doors open first.");
        });

        await Pair.RunSeconds(3);
        await Server.WaitAssertion(() =>
        {
            Assert.That(SEntMan.GetComponent<NCCorpSupplyShipComponent>(ship).Phase, Is.EqualTo(NCCorpSupplyShipPhase.Departing));

            var crates = new List<EntityUid>();
            var query = SEntMan.EntityQueryEnumerator<EntityStorageComponent, MetaDataComponent>();
            while (query.MoveNext(out var uid, out _, out var meta))
            {
                if (meta.EntityPrototype?.ID == "NCCorpSupplyCrateMilitech")
                    crates.Add(uid);
            }

            Assert.That(crates, Has.Count.EqualTo(2), "Seven packs make two crates of six.");
            Assert.That(crates.Sum(crate => SEntMan.GetComponent<EntityStorageComponent>(crate).Contents.ContainedEntities.Count), Is.EqualTo(7));
            Assert.That(crates.All(crate => SEntMan.GetComponent<LockComponent>(crate).Locked), "Supply crates arrive locked.");
        });

        await Pair.RunSeconds(5);
        await Server.WaitAssertion(() =>
        {
            Assert.That(SEntMan.Deleted(ship), "The cargo AV flew away.");
            Assert.That(supply.GetOrders(), Is.Empty);
        });
    }
}
