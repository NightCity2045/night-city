// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Server._NC.Bank;
using Content.Server._NC.Fixers;
using Content.Server._NC.Identity;
using Content.Server._NC.LivingCity.Police;
using Content.Server._NC.RoundManifest;
using Content.Shared._NC.Identity;
using Content.Shared.Mind;
using Content.Shared.Mind.Components;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Network;

namespace Content.IntegrationTests.Tests._NC.RoundManifest;

[TestFixture]
[TestOf(typeof(NCRoundManifestSystem))]
[NonParallelizable]
public sealed class NCRoundManifestTest : GameTest
{
    public override PoolSettings PoolSettings => new()
    {
        Connected = false,
        Dirty = true,
    };

    [Test]
    public async Task ManifestCollectsTheRound()
    {
        var manifestSystem = Server.System<NCRoundManifestSystem>();
        var bank = Server.System<NCBankSystem>();
        await PoolManager.WaitUntil(Server, () => bank.Ready);
        var map = await Pair.CreateTestMap();

        await Server.WaitAssertion(() =>
        {
            // A fixer job taken and done, a fine, and a character who dies.
            SEntMan.EventBus.RaiseEvent(EventSource.Local,
                new NCFixerMissionEvent(900301, "NCFixerVlad", "NCFixerVladPushSixthStreet", NCFixerMissionOutcome.Taken, 0));
            SEntMan.EventBus.RaiseEvent(EventSource.Local,
                new NCFixerMissionEvent(900301, "NCFixerVlad", "NCFixerVladPushSixthStreet", NCFixerMissionOutcome.Completed, 1500));
            SEntMan.EventBus.RaiseEvent(EventSource.Local, new NCPoliceFineIssuedEvent(250));

            var minds = Server.System<SharedMindSystem>();
            var victim = SEntMan.SpawnEntity("MobHuman", map.GridCoords);
            SEntMan.EnsureComponent<MindContainerComponent>(victim);
            var mind = minds.CreateMind(null).Owner;
            minds.TransferTo(mind, victim);
            SEntMan.EnsureComponent<NCCharacterIdentityComponent>(mind).CharacterId = new NCCharacterId(900302);
            Server.System<MobStateSystem>().ChangeMobState(victim, MobState.Dead);

            var manifest = manifestSystem.BuildManifest();
            Assert.That(manifest.Departments.Select(d => d.Name), Is.Not.Empty);
            Assert.That(manifest.Corporations, Has.Count.EqualTo(2), "Militech and Biotechnica.");
            Assert.That(manifest.Services, Has.Count.EqualTo(2), "NCPD and Trauma Team.");
            var vlad = manifest.Fixers.Single();
            Assert.That((vlad.Taken, vlad.Completed, vlad.Paid), Is.EqualTo((1, 1, 1500L)));
            Assert.That(manifest.City.FixerRewards, Is.EqualTo(1500));
            Assert.That((manifest.City.FinesIssued, manifest.City.FinesAmount), Is.EqualTo((1, 250L)));
            Assert.That(manifest.Obituary.Select(d => d.Name),
                Does.Contain(SEntMan.GetComponent<MetaDataComponent>(victim).EntityName));
            Assert.That(manifestSystem.BuildPersonal(new NetUserId(System.Guid.NewGuid())), Is.Null,
                "Someone who played no character gets no personal summary.");

            // Discord: within its limits, and never a personal summary.
            var embeds = manifestSystem.BuildEmbeds(manifest);
            Assert.That(embeds.Count, Is.LessThanOrEqualTo(10));
            foreach (var embed in embeds)
            {
                Assert.That(embed.Fields, Has.Count.LessThanOrEqualTo(25));
                Assert.That(embed.Fields.All(field => field.Value.Length <= 1024));
            }
        });
    }
}
