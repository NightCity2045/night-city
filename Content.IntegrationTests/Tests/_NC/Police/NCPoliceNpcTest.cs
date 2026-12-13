// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Collections.Generic;
using Content.Server.Gravity;
using Content.Shared.Gravity;
using System.Linq;
using System.Numerics;
using System.Reflection;
using Content.IntegrationTests.Fixtures;
using Content.Server._NC.Bank;
using Content.Server.Atmos.EntitySystems;
using Content.Shared.Atmos;
using Content.Server._NC.Identity;
using Content.Server._NC.Police.Npc;
using Content.Server._NC.ZLevels.Core;
using Content.Shared._NC.Identity;
using Content.Shared._NC.Police;
using Content.Shared.CCVar;
using Content.Shared.Cuffs.Components;
using Content.Shared.CombatMode;
using Content.Shared.Mind;
using Content.Shared.NPC.Systems;
using Content.Shared.Roles;
using Content.Shared.Mind.Components;
using Robust.Shared.Configuration;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;
using Robust.Shared.Timing;

namespace Content.IntegrationTests.Tests._NC.Police;

[TestFixture]
[TestOf(typeof(NCPoliceNpcSystem))]
[NonParallelizable]
public sealed class NCPoliceNpcTest : GameTest
{
    public override PoolSettings PoolSettings => new()
    {
        Connected = false,
        Dirty = true,
        Destructive = true,
    };

    /// <summary>
    /// An unarmed wanted character is cuffed by the patrol that comes for them, fined on the spot, put in the holding
    /// cell and let out at the release point when the time is up.
    /// </summary>
    [Test]
    public async Task PatrolArrestsAnUnarmedSuspect()
    {
        var police = Server.System<NCPoliceNpcSystem>();
        var bank = Server.System<NCBankSystem>();
        var transform = Server.System<SharedTransformSystem>();
        await PoolManager.WaitUntil(Server, () => bank.Ready);
        var settings = SProtoMan.Index(NCPoliceResponsePrototype.DefaultId);
        var level = settings.Levels[0];
        var saved = (level.Delay, level.CellTime);
        var map = await CreateCityMap();
        EntityUid suspect = default;
        EntityUid cell = default;
        EntityUid exit = default;
        NCBankAccountRecord account = default!;

        try
        {
            await Server.WaitAssertion(() =>
            {
                level.Delay = TimeSpan.Zero;
                level.CellTime = TimeSpan.FromSeconds(5);
                cell = SEntMan.SpawnEntity("NCPoliceHoldingCellMarker", map.GridCoords.Offset(new Vector2(22, 3)));
                exit = SEntMan.SpawnEntity("NCPoliceReleasePointMarker", map.GridCoords.Offset(new Vector2(25, -3)));
                suspect = SpawnCharacter(bank, map.GridCoords.Offset(new Vector2(2, 0)), 900501, out account);
                account.Balance = 1000;

                police.Raise(suspect, 1, "nc-police-crime-gunfire");
                Assert.That(police.GetLevel(suspect), Is.EqualTo(1));
            });

            var rate = Server.ResolveDependency<IGameTiming>().TickRate;
            var arrested = false;
            for (var second = 0; second < 40 && !arrested; second++)
            {
                await Server.WaitRunTicks(rate);
                await Server.WaitPost(() =>
                    arrested = SEntMan.GetComponent<CuffableComponent>(suspect).CuffedHandCount > 0);
            }

            await Server.WaitAssertion(() =>
            {
                Assert.That(arrested, Is.True, "The patrol cuffs the unarmed suspect.");
                Assert.That(police.GetLevel(suspect), Is.Zero, "An arrest clears the wanted level.");
                Assert.That(account.Balance, Is.EqualTo(1000 - level.Fine), "The fine is taken on the spot.");
                var at = transform.GetMapCoordinates(suspect).Position;
                var cellAt = transform.GetMapCoordinates(cell).Position;
                Assert.That((at - cellAt).Length(), Is.LessThan(1f), "The detainee is put in the holding cell.");
            });

            await Server.WaitRunTicks(rate * 7);

            await Server.WaitAssertion(() =>
            {
                Assert.That(SEntMan.GetComponent<CuffableComponent>(suspect).CuffedHandCount, Is.Zero,
                    "The cuffs come off when the time is up.");
                var at = transform.GetMapCoordinates(suspect).Position;
                var exitAt = transform.GetMapCoordinates(exit).Position;
                Assert.That((at - exitAt).Length(), Is.LessThan(1f), "The detainee walks out at the release point.");
            });
        }
        finally
        {
            (level.Delay, level.CellTime) = saved;
        }
    }

    /// <summary>Two wanted characters standing together are handled by one squad, not one squad each.</summary>
    [Test]
    public async Task NeighbouringSuspectsShareOneSquad()
    {
        var police = Server.System<NCPoliceNpcSystem>();
        var bank = Server.System<NCBankSystem>();
        await PoolManager.WaitUntil(Server, () => bank.Ready);
        var settings = SProtoMan.Index(NCPoliceResponsePrototype.DefaultId);
        var level = settings.Levels[0];
        var savedDelay = level.Delay;
        var map = await CreateCityMap();

        try
        {
            await Server.WaitAssertion(() =>
            {
                level.Delay = TimeSpan.Zero;
                var first = SpawnCharacter(bank, map.GridCoords.Offset(new Vector2(2, 0)), 900511, out _);
                var second = SpawnCharacter(bank, map.GridCoords.Offset(new Vector2(3, 1)), 900512, out _);
                police.Raise(first, 1, "nc-police-crime-gunfire");
                police.Raise(second, 1, "nc-police-crime-gunfire");
            });

            var rate = Server.ResolveDependency<IGameTiming>().TickRate;
            await Server.WaitRunTicks(rate * 5);

            await Server.WaitAssertion(() =>
            {
                var officers = SEntMan.EntityQuery<NCPoliceOfficerComponent>().Count();
                Assert.That(officers, Is.EqualTo(level.Squad.Count), "One squad comes for both of them.");
            });
        }
        finally
        {
            level.Delay = savedDelay;
        }
    }

    /// <summary>With the cvar off nobody becomes wanted, and turning it off drops the wanted levels.</summary>
    /// <summary>An NCPD player's stray blow on an NPC officer is friendly fire; anyone else's is fought back.</summary>
    [Test]
    public async Task OfficersForgiveColleaguesButNotOthers()
    {
        var map = await CreateCityMap();
        await Server.WaitAssertion(() =>
        {
            var minds = Server.System<SharedMindSystem>();
            var factions = Server.System<NpcFactionSystem>();
            var officer = SEntMan.SpawnEntity("NCMobHumanPolicePatrol", map.GridCoords);
            SEntMan.EnsureComponent<NCPoliceOfficerComponent>(officer);

            var colleague = SEntMan.SpawnEntity("MobHuman", map.GridCoords.Offset(new Vector2(1, 0)));
            var mind = minds.CreateMind(null).Owner;
            minds.TransferTo(mind, colleague);
            SEntMan.EnsureComponent<NCCharacterIdentityComponent>(mind).CharacterId = new NCCharacterId(900503);
            Server.System<SharedRoleSystem>().MindAddJobRole(mind, jobPrototype: "NCPDOfficer");
            var stranger = SEntMan.SpawnEntity("MobHuman", map.GridCoords.Offset(new Vector2(-1, 0)));

            var shove = new DisarmedEvent(officer, colleague, 0f);
            SEntMan.EventBus.RaiseLocalEvent(officer, ref shove);
            shove = new DisarmedEvent(officer, stranger, 0f);
            SEntMan.EventBus.RaiseLocalEvent(officer, ref shove);

            var hostiles = factions.GetNearbyHostiles(officer, 5f).ToList();
            Assert.That(hostiles, Does.Not.Contain(colleague), "An NCPD officer on duty is not turned on.");
            Assert.That(hostiles, Does.Contain(stranger), "A stranger who shoves an officer is.");
        });
    }

    [Test]
    public async Task CvarSwitchesThePoliceOff()
    {
        var police = Server.System<NCPoliceNpcSystem>();
        var bank = Server.System<NCBankSystem>();
        var config = Server.ResolveDependency<IConfigurationManager>();
        await PoolManager.WaitUntil(Server, () => bank.Ready);
        var map = await CreateCityMap();

        await Server.WaitAssertion(() =>
        {
            var suspect = SpawnCharacter(bank, map.GridCoords, 900502, out _);
            police.Raise(suspect, 2, "nc-police-crime-downed");
            Assert.That(police.GetLevel(suspect), Is.EqualTo(2));

            config.SetCVar(CCVars.NCPoliceNpcEnabled, false);
            Assert.That(police.GetLevel(suspect), Is.Zero, "Switching off drops every wanted level.");
            police.Raise(suspect, 3, "nc-police-crime-murder");
            Assert.That(police.GetLevel(suspect), Is.Zero, "Off, nobody becomes wanted.");
            config.SetCVar(CCVars.NCPoliceNpcEnabled, true);
        });
    }

    /// <summary>A test map placed in a Z-network, so people on it have city coordinates.</summary>
    private async Task<Robust.UnitTesting.Pool.TestMapData> CreateCityMap()
    {
        var map = await Pair.CreateTestMap();
        await Server.WaitPost(() =>
        {
            var maps = Server.System<SharedMapSystem>();
            var plating = Server.ResolveDependency<ITileDefinitionManager>()["Plating"].TileId;
            for (var x = -4; x <= 30; x++)
            {
                for (var y = -6; y <= 6; y++)
                    maps.SetTile(map.Grid, new Vector2i(x, y), new Tile(plating));
            }

            // Gravity, so officers walk instead of drifting off the grid.
            var gravity = SEntMan.EnsureComponent<GravityComponent>(map.Grid);
            Server.System<GravitySystem>().EnableGravity(map.Grid, gravity);

            // Air on the map: officers and suspects breathe.
            var moles = new float[Atmospherics.AdjustedNumberOfGases];
            moles[(int) Gas.Oxygen] = 21.824779f;
            moles[(int) Gas.Nitrogen] = 82.10312f;
            Server.System<AtmosphereSystem>().SetMapAtmosphere(map.MapUid, false, new GasMixture(moles, Atmospherics.T20C));

            var zLevels = Server.System<NCZLevelsSystem>();
            var network = zLevels.CreateMapNetwork();
            Assert.That(zLevels.TryAddMapsIntoNetwork(network, new Dictionary<EntityUid, int> { [map.MapUid] = 0 }), Is.True);
        });

        return map;
    }

    private EntityUid SpawnCharacter(NCBankSystem bank, EntityCoordinates coords, int profile, out NCBankAccountRecord account)
    {
        var minds = Server.System<SharedMindSystem>();
        var person = SEntMan.SpawnEntity("MobHuman", coords);
        SEntMan.EnsureComponent<MindContainerComponent>(person);
        var mind = minds.CreateMind(null).Owner;
        minds.TransferTo(mind, person);
        SEntMan.EnsureComponent<NCCharacterIdentityComponent>(mind).CharacterId = new NCCharacterId(profile);

        account = new NCBankAccountRecord(profile, $"NC-{profile}", profile, null, 0);
        var byProfile = (Dictionary<int, NCBankAccountRecord>) typeof(NCBankSystem)
            .GetField("_byProfile", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(bank)!;
        byProfile[profile] = account;
        return person;
    }
}
