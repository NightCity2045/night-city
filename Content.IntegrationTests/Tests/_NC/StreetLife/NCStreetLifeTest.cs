// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Content.IntegrationTests.Fixtures;
using Content.Server._NC.Identity;
using Content.Server._NC.Police.Npc;
using Content.Server._NC.StreetLife;
using Content.Server._NC.ZLevels.Core;
using Content.Server.Gravity;
using Content.Shared._NC.Identity;
using Content.Shared._NC.StreetLife;
using Content.Shared.CCVar;
using Content.Shared.CombatMode;
using Content.Shared.Gravity;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Inventory;
using Content.Shared.Maps;
using Content.Shared.Mind;
using Content.Shared.Pinpointer;
using Content.Shared.Stacks;
using Robust.Shared.Configuration;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._NC.StreetLife;

/// <summary>Passers-by come out around a player, dressed and with cash, react to a gun and leave when nobody is near.</summary>
[TestFixture]
public sealed class NCStreetLifeTest : GameTest
{
    public override PoolSettings PoolSettings => new()
    {
        Connected = true,
        Dirty = true,
    };

    [Test]
    public async Task PassersByComeAroundAPlayerAndLeave()
    {
        var settings = SProtoMan.Index<NCStreetLifePrototype>(NCStreetLifePrototype.DefaultId);
        var savedChance = settings.VendorChance;
        var map = await CreateCityMap();
        EntityUid player = default;

        try
        {
            await Server.WaitPost(() =>
            {
                settings.VendorChance = 0f;
                player = AttachPlayer(map.GridCoords, 900601);
            });

            await Pair.RunSeconds(8);

            await Server.WaitAssertion(() =>
            {
                var transform = Server.System<SharedTransformSystem>();
                var inventory = Server.System<InventorySystem>();
                var at = transform.GetMapCoordinates(player).Position;
                var pedestrians = SEntMan.EntityQuery<NCPedestrianComponent>().Select(p => p.Owner).ToList();
                Assert.That(pedestrians, Has.Count.EqualTo(settings.PerPlayer), "Four passers-by per player.");
                foreach (var pedestrian in pedestrians)
                {
                    var distance = (transform.GetMapCoordinates(pedestrian).Position - at).Length();
                    Assert.That(distance, Is.LessThanOrEqualTo(settings.DespawnRange));
                    Assert.That(inventory.TryGetSlotEntity(pedestrian, "jumpsuit", out _), Is.True, "Dressed.");
                    Assert.That(inventory.TryGetSlotEntity(pedestrian, "pocket1", out var cash) &&
                                SEntMan.HasComponent<StackComponent>(cash), Is.True, "Cash in the pocket.");
                }

                // The player leaves for another map: nobody is near the passers-by any more.
                Server.System<SharedMapSystem>().CreateMap(out var elsewhere);
                transform.SetMapCoordinates(player, new MapCoordinates(Vector2.Zero, elsewhere));
            });

            await Pair.RunSeconds(3);

            await Server.WaitAssertion(() =>
                Assert.That(SEntMan.EntityQuery<NCPedestrianComponent>().Any(), Is.False, "They leave the city."));
        }
        finally
        {
            settings.VendorChance = savedChance;
        }
    }

    [Test]
    public async Task AimedGunRaisesHandsAndRobberyIsReported()
    {
        var settings = SProtoMan.Index<NCStreetLifePrototype>(NCStreetLifePrototype.DefaultId);
        var saved = (settings.VendorChance, settings.PerPlayer);
        var map = await CreateCityMap();
        EntityUid player = default;
        EntityUid pedestrian = default;
        EntityUid gun = default;

        try
        {
            await Server.WaitPost(() =>
            {
                settings.VendorChance = 0f;
                settings.PerPlayer = 1;
                player = AttachPlayer(map.GridCoords, 900602);
            });

            await Pair.RunSeconds(3);

            await Server.WaitPost(() =>
            {
                pedestrian = SEntMan.EntityQuery<NCPedestrianComponent>().Single().Owner;
                Server.System<SharedTransformSystem>().SetCoordinates(pedestrian,
                    map.GridCoords.Offset(new Vector2(2, 0)));
                gun = SEntMan.SpawnEntity("NCWeaponPistolLexington", map.GridCoords);
                Assert.That(Server.System<SharedHandsSystem>().TryPickupAnyHand(player, gun), Is.True);
                Server.System<SharedCombatModeSystem>().SetInCombatMode(player, true);
            });

            await Pair.RunSeconds(2);

            await Server.WaitAssertion(() =>
            {
                var comp = SEntMan.GetComponent<NCPedestrianComponent>(pedestrian);
                Assert.That(comp.State, Is.EqualTo(NCPedestrianState.HandsUp), "A gun aimed close by: hands up.");

                var wallet = comp.Wallet;
                Assert.That(wallet, Is.Not.Null);
                Server.System<SharedInteractionSystem>().InteractUsing(player, gun, pedestrian,
                    SEntMan.GetComponent<TransformComponent>(pedestrian).Coordinates, checkCanInteract: false);

                Assert.That(Server.System<SharedHandsSystem>().IsHolding(player, wallet), Is.True,
                    "The cash is handed over at gunpoint.");
                Assert.That(Server.System<NCPoliceNpcSystem>().GetLevel(player), Is.EqualTo(1),
                    "The robbery is reported to the police.");
            });
        }
        finally
        {
            (settings.VendorChance, settings.PerPlayer) = saved;
        }
    }

    [Test]
    public async Task VendorSellsAndPasserByTalks()
    {
        var map = await CreateCityMap();
        await Server.WaitAssertion(() =>
        {
            var player = AttachPlayer(map.GridCoords, 900604);
            var vendor = SEntMan.SpawnEntity("NCMobHumanStreetVendorFood", map.GridCoords.Offset(new Vector2(1, 0)));
            var passerBy = SEntMan.SpawnEntity("NCMobHumanPedestrianCorpo", map.GridCoords.Offset(new Vector2(-1, 0)));
            var interaction = Server.System<SharedInteractionSystem>();
            var ui = Server.System<SharedUserInterfaceSystem>();

            interaction.InteractHand(player, vendor);
            Assert.That(ui.IsUiOpen(vendor, Content.Shared._NC.Shops.NCShopUiKey.Key, player), Is.True,
                "Speaking to a vendor opens its goods.");

            interaction.InteractHand(player, passerBy);
            Assert.That(ui.IsUiOpen(passerBy, Content.Shared.Strip.Components.StrippingUiKey.Key, player), Is.False,
                "Speaking to a passer-by is talk, not a search.");
        });
    }

    [Test]
    public async Task MuggerDemandsCashAndLeavesWhenPaid()
    {
        var settings = SProtoMan.Index<NCStreetLifePrototype>(NCStreetLifePrototype.DefaultId);
        var saved = settings.PerPlayer;
        var map = await CreateCityMap();
        EntityUid player = default;
        EntityUid mugger = default;

        try
        {
            await Server.WaitPost(() =>
            {
                settings.PerPlayer = 0;
                player = AttachPlayer(map.GridCoords, 900605);
                mugger = SEntMan.SpawnEntity("NCMobHumanStreetScavengerBlade", map.GridCoords.Offset(new Vector2(5, 0)));
            });

            await Pair.RunSeconds(5);

            await Server.WaitAssertion(() =>
            {
                var comp = SEntMan.GetComponent<NCPedestrianComponent>(mugger);
                Assert.That(comp.State, Is.EqualTo(NCPedestrianState.Demanding), "The scavenger walks up and demands.");
                Assert.That(comp.Victim, Is.EqualTo(player));
                var demand = comp.Demand;
                Assert.That(demand, Is.GreaterThan(0));

                var cash = Server.System<Content.Server._NC.Bank.NCBankSystem>().SpawnCash(map.GridCoords, 500);
                Server.System<SharedInteractionSystem>().InteractUsing(player, cash, mugger,
                    SEntMan.GetComponent<TransformComponent>(mugger).Coordinates, checkCanInteract: false);

                Assert.That(SEntMan.GetComponent<StackComponent>(cash).Count, Is.EqualTo(500 - demand),
                    "It takes what it asked for and no more.");
                Assert.That(comp.State, Is.EqualTo(NCPedestrianState.Walking), "Paid, it leaves.");
                Assert.That(comp.Victim, Is.Null);
            });
        }
        finally
        {
            settings.PerPlayer = saved;
        }
    }

    [Test]
    public async Task MuggerAttacksWhenNotPaidAndBacksOffFromAGun()
    {
        var settings = SProtoMan.Index<NCStreetLifePrototype>(NCStreetLifePrototype.DefaultId);
        var saved = (settings.PerPlayer, settings.DemandTime);
        var map = await CreateCityMap();
        EntityUid player = default;
        EntityUid mugger = default;
        EntityUid timid = default;

        try
        {
            await Server.WaitPost(() =>
            {
                settings.PerPlayer = 0;
                settings.DemandTime = TimeSpan.FromSeconds(1);
                player = AttachPlayer(map.GridCoords, 900606);
                mugger = SEntMan.SpawnEntity("NCMobHumanStreetScavengerBlade", map.GridCoords.Offset(new Vector2(5, 0)));
            });

            await Pair.RunSeconds(7);

            await Server.WaitAssertion(() =>
            {
                Assert.That(SEntMan.GetComponent<NCPedestrianComponent>(mugger).State,
                    Is.EqualTo(NCPedestrianState.Attacking), "Not paid in time: it attacks.");

                // Another one walks up to a player with a gun drawn: an ordinary scavenger backs off.
                SEntMan.DeleteEntity(mugger);
                timid = SEntMan.SpawnEntity("NCMobHumanStreetScavengerBlade", map.GridCoords.Offset(new Vector2(-3, 0)));
                var gun = SEntMan.SpawnEntity("NCWeaponPistolLexington", map.GridCoords);
                Assert.That(Server.System<SharedHandsSystem>().TryPickupAnyHand(player, gun), Is.True);
                Server.System<SharedCombatModeSystem>().SetInCombatMode(player, true);
            });

            await Pair.RunSeconds(2);

            await Server.WaitAssertion(() =>
                Assert.That(SEntMan.GetComponent<NCPedestrianComponent>(timid).State,
                    Is.EqualTo(NCPedestrianState.Fleeing), "A drawn gun makes it back off."));
        }
        finally
        {
            (settings.PerPlayer, settings.DemandTime) = saved;
        }
    }

    [Test]
    public async Task CvarSwitchesStreetLifeOff()
    {
        var config = Server.ResolveDependency<IConfigurationManager>();
        var map = await CreateCityMap();
        try
        {
            await Server.WaitPost(() => AttachPlayer(map.GridCoords, 900603));
            await Pair.RunSeconds(3);
            await Server.WaitAssertion(() =>
            {
                Assert.That(SEntMan.EntityQuery<NCPedestrianComponent>().Any(), Is.True);
                config.SetCVar(CCVars.NCStreetLifeEnabled, false);
            });

            await Pair.RunSeconds(2);
            await Server.WaitAssertion(() =>
                Assert.That(SEntMan.EntityQuery<NCPedestrianComponent>().Any(), Is.False,
                    "Off, the passers-by are taken away and none come."));
        }
        finally
        {
            await Server.WaitPost(() => config.SetCVar(CCVars.NCStreetLifeEnabled, true));
        }
    }

    /// <summary>The test player's character, standing at the given place.</summary>
    private EntityUid AttachPlayer(EntityCoordinates coords, int profile)
    {
        var minds = Server.System<SharedMindSystem>();
        var session = Server.PlayerMan.Sessions.Single();
        var body = SEntMan.SpawnEntity("MobHuman", coords);
        var mind = minds.CreateMind(session.UserId).Owner;
        SEntMan.EnsureComponent<NCCharacterIdentityComponent>(mind).CharacterId = new NCCharacterId(profile);
        minds.TransferTo(mind, body);
        return body;
    }

    /// <summary>An open paved square in a Z-network, with gravity and a nav map, so it reads as street.</summary>
    private async Task<Robust.UnitTesting.Pool.TestMapData> CreateCityMap()
    {
        var map = await Pair.CreateTestMap();
        await Server.WaitPost(() =>
        {
            SEntMan.EnsureComponent<NavMapComponent>(map.Grid);
            var maps = Server.System<SharedMapSystem>();
            var plating = Server.ResolveDependency<ITileDefinitionManager>()["Plating"].TileId;
            var tiles = new List<(Vector2i, Tile)>();
            for (var x = -30; x <= 30; x++)
            {
                for (var y = -30; y <= 30; y++)
                    tiles.Add((new Vector2i(x, y), new Tile(plating)));
            }

            maps.SetTiles(map.Grid, tiles);
            Server.System<GravitySystem>().EnableGravity(map.Grid, SEntMan.EnsureComponent<GravityComponent>(map.Grid));

            var zLevels = Server.System<NCZLevelsSystem>();
            var network = zLevels.CreateMapNetwork();
            Assert.That(zLevels.TryAddMapsIntoNetwork(network, new Dictionary<EntityUid, int> { [map.MapUid] = 0 }), Is.True);
        });

        return map;
    }
}
