// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Content.IntegrationTests.Fixtures;
using Content.Server._NC.Bank;
using Content.Server._NC.Fixers;
using Content.Server._NC.Identity;
using Content.Server.NPC;
using Content.Server.NPC.HTN;
using Content.Shared._NC.Fixers;
using Content.Shared._NC.Identity;
using Content.Shared.Mind;
using Content.Shared.Mind.Components;
using Content.Shared.Pointing;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._NC.Fixers;

/// <summary>Hired guns: paid up front, issued gear, steered by pointing and gone with the job.</summary>
[TestFixture]
[TestOf(typeof(NCFixerMissionSystem))]
[NonParallelizable]
public sealed class NCMercenaryTest : GameTest
{
    public override PoolSettings PoolSettings => new()
    {
        Connected = false,
        Dirty = true,
        Destructive = true,
    };

    private EntityUid SpawnLeader(NCBankSystem bank, EntityCoordinates coords, int profile, out NCBankAccountRecord account)
    {
        var minds = Server.System<SharedMindSystem>();
        var leader = SEntMan.SpawnEntity("MobHuman", coords);
        SEntMan.EnsureComponent<MindContainerComponent>(leader);
        var mind = minds.CreateMind(null).Owner;
        minds.TransferTo(mind, leader);
        SEntMan.EnsureComponent<NCCharacterIdentityComponent>(mind).CharacterId = new NCCharacterId(profile);

        account = new NCBankAccountRecord(profile, $"NC-{profile}", profile, null, 0);
        var byProfile = (Dictionary<int, NCBankAccountRecord>) typeof(NCBankSystem)
            .GetField("_byProfile", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(bank)!;
        byProfile[profile] = account;
        return leader;
    }

    [Test]
    public async Task HiredGunIsPaidSteeredAndLeavesWithTheJob()
    {
        var missions = Server.System<NCFixerMissionSystem>();
        var bank = Server.System<NCBankSystem>();
        await PoolManager.WaitUntil(Server, () => bank.Ready);
        var tier = SProtoMan.Index<NCMissionTierPrototype>("NCMissionTierLow");
        var savedPrice = tier.MercenaryPrice;
        var map = await Pair.CreateTestMap();
        Entity<NCFixerComponent> fixer = default;
        EntityUid leader = default;
        EntityUid merc = default;
        EntityUid gun = default;

        try
        {
            await Server.WaitAssertion(() =>
            {
                // The test job is a Low one, which normally takes no mercs: price it for the test.
                tier.MercenaryPrice = 500;
                var coords = map.GridCoords;
                var fixerUid = SEntMan.SpawnEntity("NCFixerVlad", coords);
                SEntMan.SpawnEntity("NCMissionMarkerDeadDropNeutral", coords.Offset(new System.Numerics.Vector2(4, 0)));
                leader = SpawnLeader(bank, coords, 900401, out var account);
                fixer = new Entity<NCFixerComponent>(fixerUid, SEntMan.GetComponent<NCFixerComponent>(fixerUid));

                Assert.That(missions.TrySetOffer("NCFixerVlad", leader, 0, "NCFixerVladPush"), Is.True);
                Assert.That(missions.TryAccept(fixer, 0, leader), Is.True);
                Assert.That(missions.TryHireMercenary(fixer, leader, "NCMercVladGunner"), Is.False, "No money, no gun.");

                account.Balance = 2000;
                // A story chapter (weight 0) takes no hired guns.
                var job = SProtoMan.Index<NCFixerMissionPrototype>("NCFixerVladPush");
                var weight = job.Weight;
                job.Weight = 0;
                Assert.That(missions.TryHireMercenary(fixer, leader, "NCMercVladGunner"), Is.False,
                    "Story chapters are the crew's own.");
                job.Weight = weight;

                Assert.That(missions.TryHireMercenary(fixer, leader, "NCMercVladGunner"), Is.True);
                Assert.That(account.Balance, Is.EqualTo(1500));

                merc = SEntMan.EntityQuery<NCMercenaryComponent>().Single().Owner;
                Assert.That(SEntMan.GetComponent<MetaDataComponent>(merc).EntityName, Does.Contain("\""),
                    "A merc goes by a street name with a nickname.");
                Assert.That(missions.TryHireMercenary(fixer, leader, "NCMercGunner"), Is.False,
                    "Vlad rents out his own crew, not the generic one.");
                Assert.That(SEntMan.HasComponent<NCMercenaryEmployerComponent>(leader), Is.True);
                gun = SEntMan.EntityQuery<NCMercenaryGearComponent>()
                    .Select(gear => gear.Owner)
                    .First(uid => SEntMan.GetComponent<MetaDataComponent>(uid).EntityPrototype?.ID == "NCWeaponSMGCityReaper");

                // Three more can join; two mercs and a player would still fit, a fifth would not.
                Assert.That(missions.TryHireMercenary(fixer, leader, "NCMercVladMuscle"), Is.True);
                Assert.That(missions.TryHireMercenary(fixer, leader, "NCMercVladMedtech"), Is.True);
                Assert.That(missions.TryHireMercenary(fixer, leader, "NCMercVladMuscle"), Is.False, "Four at most.");

                // Pointing at one of the mercs, then at the ground: that merc alone holds the spot.
                var pointing = new AfterPointedAtEvent(merc);
                SEntMan.EventBus.RaiseLocalEvent(leader, ref pointing);
                var post = map.GridCoords.Offset(new System.Numerics.Vector2(2, 2));
                var tile = new Content.Shared._NC.Pointing.NCPointedAtTileEvent(post);
                SEntMan.EventBus.RaiseLocalEvent(leader, ref tile);
                var blackboard = SEntMan.GetComponent<HTNComponent>(merc).Blackboard;
                Assert.That(blackboard.TryGetValue<EntityCoordinates>(NPCBlackboard.FollowTarget, out var target, SEntMan),
                    Is.True);
                Assert.That(target, Is.EqualTo(post));

                var abandon = new NCFixerAbandonMessage { Actor = leader };
                SEntMan.EventBus.RaiseLocalEvent(fixer.Owner, abandon);
                Assert.That(missions.TryGetActiveMission(900401, out _, out _), Is.False, "The job is called off.");
            });

            await Pair.RunSeconds(13);

            await Server.WaitAssertion(() =>
            {
                Assert.That(SEntMan.Deleted(merc), Is.True, "The merc leaves with the job.");
                Assert.That(SEntMan.Deleted(gun), Is.True, "The fixer takes its gear back.");
                Assert.That(SEntMan.HasComponent<NCMercenaryEmployerComponent>(leader), Is.False);
            });
        }
        finally
        {
            tier.MercenaryPrice = savedPrice;
        }
    }
}
