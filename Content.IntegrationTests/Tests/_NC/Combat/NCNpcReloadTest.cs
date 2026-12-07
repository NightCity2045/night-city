// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using System.Collections.Generic;
using Content.Shared.Weapons.Ranged;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Server._NC.Combat.Guns;
using Content.Server.Gravity;
using Content.Shared.Gravity;
using Content.Shared.Maps;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Inventory;
using Content.Shared.Weapons.Ranged.Components;
using Content.Shared.Weapons.Ranged.Events;
using Content.Shared.Weapons.Ranged.Systems;
using Robust.Shared.Containers;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;

namespace Content.IntegrationTests.Tests._NC.Combat;

/// <summary>NPCs reload the gun in their hands from the ammunition they carry.</summary>
[TestFixture]
public sealed class NCNpcReloadTest : GameTest
{
    [SidedDependency(Side.Server)] private NCNpcReloadSystem _reload = default!;
    [SidedDependency(Side.Server)] private SharedHandsSystem _hands = default!;
    [SidedDependency(Side.Server)] private InventorySystem _inventory = default!;
    [SidedDependency(Side.Server)] private ItemSlotsSystem _itemSlots = default!;
    [SidedDependency(Side.Server)] private SharedGunSystem _gun = default!;
    [SidedDependency(Side.Server)] private SharedContainerSystem _containers = default!;

    [Test]
    public async Task EmptyMagazineIsSwappedForTheSpare()
    {
        var map = await Pair.CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var npc = Armed(map.GridCoords, "NCWeaponPistolLexington", "NCMagazineLexington", out var gun, out var spare);

            // Shoot the gun dry: the magazine is empty and nothing is chambered.
            Assert.That(_itemSlots.TryGetSlot(gun, SharedGunSystem.MagazineSlot, out var slot), Is.True);
            var old = slot!.Item!.Value;
            _gun.SetBallisticUnspawned((old, SEntMan.GetComponent<BallisticAmmoProviderComponent>(old)), 0);
            if (_itemSlots.TryGetSlot(gun, SharedGunSystem.ChamberSlot, out var chamber) && chamber.Item is { } round)
                SEntMan.DeleteEntity(round);
            Assert.That(Ammo(gun), Is.Zero);

            Assert.That(_reload.TryGetEmptyGun(npc, out var empty), Is.True);
            Assert.That(empty, Is.EqualTo(gun));
            Assert.That(_reload.TryFindReload(npc, gun, out var source), Is.True);
            Assert.That(source, Is.EqualTo(spare), "The spare in the pocket, not the empty one in the gun.");

            Assert.That(_reload.TryReload(npc), Is.True);
            Assert.That(slot.Item, Is.EqualTo(spare), "The spare magazine is in the gun.");
            Assert.That(Ammo(gun), Is.GreaterThan(0));
            Assert.That(SEntMan.Deleted(old), Is.False, "The empty magazine is dropped, not destroyed.");
            Assert.That(_containers.IsEntityInContainer(old), Is.False);

            // Nothing left to reload with.
            Assert.That(_reload.TryFindReload(npc, gun, out _), Is.False);
        });
    }

    /// <summary>A live NPC runs the reload branch of its combat plan on its own and chambers a round after.</summary>
    [Test]
    public async Task NpcReloadsByItself()
    {
        var map = await Pair.CreateTestMap();
        EntityUid gun = default;
        await Server.WaitAssertion(() =>
        {
            var maps = Server.System<SharedMapSystem>();
            var plating = Server.ResolveDependency<ITileDefinitionManager>()["Plating"].TileId;
            for (var x = -3; x <= 3; x++)
            {
                for (var y = -3; y <= 3; y++)
                    maps.SetTile(map.Grid, new Vector2i(x, y), new Tile(plating));
            }

            Server.System<GravitySystem>().EnableGravity(map.Grid, SEntMan.EnsureComponent<GravityComponent>(map.Grid));

            var npc = SEntMan.SpawnEntity("NCMobHumanPolicePatrol", map.GridCoords);
            Assert.That(_hands.GetActiveItem(npc), Is.Not.Null);
            gun = _hands.GetActiveItem(npc)!.Value;
            Assert.That(_itemSlots.TryGetSlot(gun, SharedGunSystem.MagazineSlot, out var slot), Is.True);
            var old = slot!.Item!.Value;
            _gun.SetBallisticUnspawned((old, SEntMan.GetComponent<BallisticAmmoProviderComponent>(old)), 0);
            if (_itemSlots.TryGetSlot(gun, SharedGunSystem.ChamberSlot, out var chamber) && chamber.Item is { } round)
                SEntMan.DeleteEntity(round);
            Assert.That(Ammo(gun), Is.Zero);
        });

        await Pair.RunSeconds(5);

        await Server.WaitAssertion(() =>
        {
            Assert.That(Ammo(gun), Is.GreaterThan(0), "The NPC put its spare magazine in.");
            Assert.That(_gun.GetChamberEntity(gun), Is.Not.Null, "and racked a round into the chamber.");
        });
    }

    [Test]
    public async Task TubeShotgunIsFilledFromABox()
    {
        var map = await Pair.CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var npc = Armed(map.GridCoords, "NCWeaponShotgunRapidAssault", "NCBox12Gauge", out var gun, out var box);
            var tube = SEntMan.GetComponent<BallisticAmmoProviderComponent>(gun);
            var taken = new List<(EntityUid? Entity, IShootable Shootable)>();
            SEntMan.EventBus.RaiseLocalEvent(gun, new TakeAmmoEvent(tube.Capacity, taken, map.GridCoords, null));
            foreach (var (shell, _) in taken)
            {
                if (shell != null)
                    SEntMan.DeleteEntity(shell);
            }

            Assert.That(Ammo(gun), Is.Zero);
            var boxRounds = Ammo(box);

            Assert.That(_reload.TryReload(npc), Is.True);
            Assert.That(Ammo(gun), Is.EqualTo(tube.Capacity), "The tube is filled up.");
            Assert.That(Ammo(box), Is.EqualTo(boxRounds - tube.Capacity), "The shells came out of the box.");
        });
    }

    [Test]
    public async Task RevolverIsReloadedFromLooseRoundsInABox()
    {
        var map = await Pair.CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var npc = Armed(map.GridCoords, "NCWeaponPistolNomad357", "NCBox12mm", out var gun, out _);
            var cylinder = SEntMan.GetComponent<RevolverAmmoProviderComponent>(gun);
            for (var i = 0; i < cylinder.Capacity; i++)
                cylinder.Chambers[i] = null;
            Assert.That(Ammo(gun), Is.Zero);

            Assert.That(_reload.TryReload(npc), Is.True);
            Assert.That(Ammo(gun), Is.EqualTo(cylinder.Capacity), "Every chamber is loaded.");
        });
    }

    [Test]
    public async Task LoadedGunIsLeftAlone()
    {
        var map = await Pair.CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var npc = Armed(map.GridCoords, "NCWeaponPistolLexington", "NCMagazineLexington", out _, out _);
            Assert.That(_reload.TryGetEmptyGun(npc, out _), Is.False);
            Assert.That(_reload.TryReload(npc), Is.False);
        });
    }

    /// <summary>A person with the gun in hand and the spare ammunition in a pocket.</summary>
    private EntityUid Armed(EntityCoordinates coords, string gunId, string spareId, out EntityUid gun, out EntityUid spare)
    {
        var npc = SEntMan.SpawnEntity("MobHuman", coords);
        Assert.That(_inventory.TryEquip(npc, SEntMan.SpawnEntity("ClothingUniformJumpsuitColorBlack", coords), "jumpsuit",
            force: true), Is.True);
        gun = SEntMan.SpawnEntity(gunId, coords);
        spare = SEntMan.SpawnEntity(spareId, coords);
        Assert.That(_hands.TryPickupAnyHand(npc, gun), Is.True);
        Assert.That(_inventory.TryEquip(npc, spare, "pocket1", force: true), Is.True);
        return npc;
    }

    private int Ammo(EntityUid uid)
    {
        var ev = new GetAmmoCountEvent();
        SEntMan.EventBus.RaiseLocalEvent(uid, ref ev);
        return ev.Count;
    }
}
