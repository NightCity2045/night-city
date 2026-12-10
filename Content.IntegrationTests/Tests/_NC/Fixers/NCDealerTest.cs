// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;
using Content.IntegrationTests.Fixtures;
using Content.Server._NC.Bank;
using Content.Server._NC.Fixers;
using Content.Server._NC.Fixers.Dealer;
using Content.Server._NC.Identity;
using Content.Server._NC.Skill;
using Content.Shared._NC.Fixers;
using Content.Shared._NC.Identity;
using Content.Shared.Mind;
using Content.Shared.Mind.Components;
using Content.Shared.Storage.EntitySystems;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;

namespace Content.IntegrationTests.Tests._NC.Fixers;

/// <summary>The Dealer skill: fixers opened once, their jobs taken from anywhere and paid by transfer.</summary>
[TestFixture]
[TestOf(typeof(NCDealerSystem))]
[NonParallelizable]
public sealed class NCDealerTest : GameTest
{
    public override PoolSettings PoolSettings => new()
    {
        Connected = false,
        Dirty = true,
        Destructive = true,
    };

    private EntityUid SpawnDealer(NCBankSystem bank, EntityCoordinates coords, int profile, out NCBankAccountRecord account,
        params string[] learned)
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

        if (learned.Length == 0)
            return person;

        // The progress of a player is bound from their session; the test binds one by hand.
        var skills = Server.System<NCSkillSystem>();
        var type = typeof(NCSkillSystem).GetNestedType("Progress", BindingFlags.NonPublic)!;
        var progress = Activator.CreateInstance(type, new NCCharacterId(profile))!;
        type.GetField("Ready")!.SetValue(progress, true);
        var set = (HashSet<string>) type.GetField("Learned")!.GetValue(progress)!;
        foreach (var skill in learned)
            set.Add(skill);
        var bodies = (System.Collections.IDictionary) typeof(NCSkillSystem)
            .GetField("_bodies", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(skills)!;
        bodies[person] = progress;
        return person;
    }

    [Test]
    public async Task SlotsFollowTheSkillAndTheChoiceIsKept()
    {
        var bank = Server.System<NCBankSystem>();
        var dealer = Server.System<NCDealerSystem>();
        await PoolManager.WaitUntil(Server, () => bank.Ready);
        var map = await Pair.CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var plain = SpawnDealer(bank, map.GridCoords, 900801, out _);
            var one = SpawnDealer(bank, map.GridCoords, 900802, out _, "NCDealer1");
            var two = SpawnDealer(bank, map.GridCoords, 900803, out _, "NCDealer1", "NCDealer2");

            Assert.That(dealer.GetSlots(plain), Is.EqualTo(0));
            Assert.That(dealer.GetSlots(one), Is.EqualTo(1));
            Assert.That(dealer.GetSlots(two), Is.EqualTo(2));

            Assert.That(dealer.TryChoose(plain, "NCFixerVlad"), Is.False, "No skill, no slot.");
            Assert.That(dealer.TryChoose(one, "NCFixerMilitechOps"), Is.False, "A corporate board is not a street fixer.");
            Assert.That(dealer.TryChoose(one, "NCFixerVlad"), Is.True);
            Assert.That(dealer.TryChoose(one, "NCFixerFeng"), Is.False, "One level, one fixer.");
            Assert.That(dealer.GetChosen(one), Is.EqualTo(new[] { "NCFixerVlad" }));

            Assert.That(dealer.TryChoose(two, "NCFixerVlad"), Is.True);
            Assert.That(dealer.TryChoose(two, "NCFixerVlad"), Is.False, "The same fixer cannot take two slots.");
            Assert.That(dealer.TryChoose(two, "NCFixerFeng"), Is.True);
        });
    }

    [Test]
    public async Task RemoteJobTakesNoMercenariesAndIsPaidByTransferWithoutAFee()
    {
        var bank = Server.System<NCBankSystem>();
        var dealer = Server.System<NCDealerSystem>();
        var missions = Server.System<NCFixerMissionSystem>();
        await PoolManager.WaitUntil(Server, () => bank.Ready);
        var map = await Pair.CreateTestMap();
        EntityUid user = default;
        NCBankAccountRecord account = default!;
        var profile = 900811;
        long reward = 0;

        await Server.WaitAssertion(() =>
        {
            var coords = map.GridCoords;
            // The fixer stands far from the player; Vlad pays in person, but a remote job is wired.
            SEntMan.SpawnEntity("NCFixerVlad", coords.Offset(new Vector2(60, 0)));
            SEntMan.SpawnEntity("NCMissionMarkerDeadDropNeutral", coords.Offset(new Vector2(4, 0)));
            user = SpawnDealer(bank, coords, profile, out account, "NCDealer1");

            Assert.That(dealer.TryAccept(user, "NCFixerVlad", 0), Is.False, "A fixer that was not opened gives nothing.");
            Assert.That(dealer.TryChoose(user, "NCFixerVlad"), Is.True);
            Assert.That(missions.TrySetOffer("NCFixerVlad", user, 0, "NCFixerVladPush"), Is.True);
            Assert.That(dealer.TryAccept(user, "NCFixerVlad", 0), Is.True, "Taken from across the city.");
            Assert.That(missions.TryGetActiveMission(profile, out var mission, out var status), Is.True);
            Assert.That(status, Is.EqualTo(NCFixerMissionStatus.Active));
            reward = SProtoMan.Index<NCFixerMissionPrototype>(mission).Reward;

            // Player crew can still be invited, at the fixer; hired guns are not offered for a remote job.
            var fixerUid = SEntMan.EntityQuery<NCFixerComponent>().Select(c => c.Owner).First();
            var fixer = new Entity<NCFixerComponent>(fixerUid, SEntMan.GetComponent<NCFixerComponent>(fixerUid));
            var mate = SpawnDealer(bank, SEntMan.GetComponent<TransformComponent>(fixerUid).Coordinates, 900812, out _);
            Assert.That(missions.TryInvite(fixer, user, mate), Is.True, "A remote job can still take a player crew.");
            var mercenary = SProtoMan.EnumeratePrototypes<NCMercenaryPrototype>().First().ID;
            Assert.That(missions.CanHireMercenary(fixer, user, mercenary, out _), Is.False, "No hired guns for a remote job.");

            var spawned = missions.GetMissionEntities(profile);
            var brick = spawned.First(uid => SEntMan.GetComponent<MetaDataComponent>(uid).EntityPrototype?.ID == "NCMissionDrugBrick");
            var drop = spawned.First(uid => SEntMan.HasComponent<NCFixerDeadDropComponent>(uid));
            Assert.That(Server.System<SharedEntityStorageSystem>().Insert(brick, drop), Is.True);
        });

        await Pair.RunSeconds(2);

        await Server.WaitAssertion(() =>
        {
            Assert.That(missions.TryGetActiveMission(profile, out _, out _), Is.False, "Paid and closed on the spot.");
            Assert.That(account.Balance, Is.EqualTo(reward), "The whole reward arrives, no fee.");
        });
    }
}
