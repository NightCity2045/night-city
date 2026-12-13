// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Content.IntegrationTests.Fixtures;
using Content.Server._NC.Forensics;
using Content.Server._NC.Identity;
using Content.Server._NC.Skill;
using Content.Shared._NC.Fixers;
using Content.Shared._NC.Identity;
using Content.Shared._NC.Skill;
using Content.Shared.DoAfter;
using Content.Shared.Interaction.Events;
using Content.Shared.Mind;
using Content.Shared.Mind.Components;
using Content.Shared.UserInterface;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._NC.Skill;

/// <summary>The law skills only permit: the forensic scanner, the records trace search and surveillance.</summary>
[TestFixture]
public sealed class NCLawSkillTest : GameTest
{
    private EntityUid SpawnCharacter(EntityCoordinates coords, int profile, params string[] learned)
    {
        var minds = Server.System<SharedMindSystem>();
        var person = SEntMan.SpawnEntity("MobHuman", coords);
        SEntMan.EnsureComponent<MindContainerComponent>(person);
        var mind = minds.CreateMind(null).Owner;
        minds.TransferTo(mind, person);
        SEntMan.EnsureComponent<NCCharacterIdentityComponent>(mind).CharacterId = new NCCharacterId(profile);

        if (learned.Length == 0)
            return person;

        var skills = Server.System<NCSkillSystem>();
        var type = typeof(NCSkillSystem).GetNestedType("Progress", BindingFlags.NonPublic)!;
        var progress = Activator.CreateInstance(type, new NCCharacterId(profile))!;
        type.GetProperty("Ready")?.SetValue(progress, true);
        type.GetField("Ready")?.SetValue(progress, true);
        var set = (HashSet<string>) type.GetField("Learned")!.GetValue(progress)!;
        foreach (var skill in learned)
            set.Add(skill);
        var bodies = (System.Collections.IDictionary) typeof(NCSkillSystem)
            .GetField("_bodies", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(skills)!;
        bodies[person] = progress;
        return person;
    }

    [Test]
    public async Task TheLawTreeHasThreeIndependentSkills()
    {
        await Server.WaitAssertion(() =>
        {
            var prototypes = Server.ResolveDependency<IPrototypeManager>();
            foreach (var id in new[] { "NCForensics", "NCRecords", "NCSurveillance" })
            {
                var skill = prototypes.Index<NCSkillPrototype>(id);
                Assert.That(skill.Tree.Id, Is.EqualTo("NCLaw"), id);
                Assert.That(skill.Prerequisites, Is.Empty, id);
            }
        });
    }

    [Test]
    public async Task TheForensicScannerStartsOnlyForForensicsExperts()
    {
        var map = await Pair.CreateTestMap();
        EntityUid scanner = default;
        EntityUid untrained = default;
        EntityUid trained = default;
        EntityUid mob = default;
        await Server.WaitAssertion(() =>
        {
            scanner = SEntMan.SpawnEntity("ForensicScanner", map.GridCoords);
            untrained = SpawnCharacter(map.GridCoords, 900961);
            trained = SpawnCharacter(map.GridCoords, 900962, "NCForensics");
            mob = SEntMan.SpawnEntity("MobHuman", map.GridCoords);
        });

        await Pair.RunTicksSync(10);

        await Server.WaitAssertion(() =>
        {
            bool Allowed(EntityUid user)
            {
                var attempt = new NCForensicScanAttemptEvent(user);
                SEntMan.EventBus.RaiseLocalEvent(scanner, attempt);
                return !attempt.Cancelled;
            }

            Assert.That(Allowed(mob), Is.True, "Mindless mobs are not held to skills.");
            Assert.That(Allowed(trained), Is.True);
            Assert.That(Allowed(untrained), Is.False);
        });
    }

    [Test]
    public async Task TheMonitoringConsoleOpensOnlyForSurveillanceExperts()
    {
        var map = await Pair.CreateTestMap();
        EntityUid console = default;
        EntityUid untrained = default;
        EntityUid trained = default;
        EntityUid mob = default;
        await Server.WaitAssertion(() =>
        {
            console = SEntMan.SpawnEntity("NCComputerPoliceMonitor", map.GridCoords);
            Server.System<Content.Server.Power.EntitySystems.PowerReceiverSystem>().SetNeedsPower(console, false);
            untrained = SpawnCharacter(map.GridCoords, 900971);
            trained = SpawnCharacter(map.GridCoords, 900972, "NCSurveillance");
            mob = SEntMan.SpawnEntity("MobHuman", map.GridCoords);
        });

        await Pair.RunTicksSync(10);

        await Server.WaitAssertion(() =>
        {
            bool Opens(EntityUid user)
            {
                var attempt = new ActivatableUIOpenAttemptEvent(user, true);
                SEntMan.EventBus.RaiseLocalEvent(console, attempt);
                return !attempt.Cancelled;
            }

            Assert.That(Opens(mob), Is.True, "Mindless mobs are not held to skills.");
            Assert.That(Opens(trained), Is.True);
            Assert.That(Opens(untrained), Is.False);
        });
    }

    [Test]
    public async Task TheBugSweeperStartsOnlyForSurveillanceExperts()
    {
        var map = await Pair.CreateTestMap();
        EntityUid sweeper = default;
        EntityUid untrained = default;
        EntityUid trained = default;
        await Server.WaitAssertion(() =>
        {
            sweeper = SEntMan.SpawnEntity("NCBugSweeper", map.GridCoords);
            untrained = SpawnCharacter(map.GridCoords, 900981);
            trained = SpawnCharacter(map.GridCoords, 900982, "NCSurveillance");
        });

        await Pair.RunTicksSync(10);

        await Server.WaitAssertion(() =>
        {
            int Working(EntityUid user) => SEntMan.GetComponent<DoAfterComponent>(user).DoAfters.Count;

            SEntMan.EventBus.RaiseLocalEvent(sweeper, new UseInHandEvent(untrained));
            Assert.That(Working(untrained), Is.Zero, "The untrained cannot sweep.");

            SEntMan.EventBus.RaiseLocalEvent(sweeper, new UseInHandEvent(trained));
            Assert.That(Working(trained), Is.EqualTo(1), "The trained start sweeping.");
        });
    }

    [Test]
    public async Task MissionsNameTheSkillsTheyNeed()
    {
        await Server.WaitAssertion(() =>
        {
            var prototypes = Server.ResolveDependency<IPrototypeManager>();
            var missions = prototypes.EnumeratePrototypes<NCFixerMissionPrototype>().ToList();

            var terminal = missions.First(m => m.Terminal != null);
            Assert.That(NCMissionSkills.Required(terminal).Select(s => s.Id), Does.Contain("NCHacking"));

            var scene = missions.First(m => m.Kind == NCFixerMissionKind.Investigation);
            Assert.That(NCMissionSkills.Required(scene).Select(s => s.Id), Does.Contain("NCForensics"));

            var tail = missions.First(m => m.Kind == NCFixerMissionKind.Tail);
            Assert.That(NCMissionSkills.Required(tail).Select(s => s.Id), Does.Contain("NCSurveillance"));

            var delivery = missions.First(m => m.Kind == NCFixerMissionKind.Delivery && m.Terminal == null && m.Heist == null);
            Assert.That(NCMissionSkills.Required(delivery), Is.Empty);
        });
    }
}
