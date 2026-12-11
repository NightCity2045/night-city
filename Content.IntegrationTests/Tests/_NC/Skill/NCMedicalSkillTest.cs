// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Content.IntegrationTests.Fixtures;
using Content.Server._NC.Identity;
using Content.Server._NC.Medical.Cyberware;
using Content.Server._NC.Medical.Surgery;
using Content.Server._NC.Skill;
using Content.Shared._NC.Identity;
using Content.Shared._NC.Medical.Surgery;
using Content.Shared._NC.Skill;
using Content.Shared._NC.Medical;
using Content.Shared.Mind;
using Content.Shared.Mind.Components;
using Content.Shared.UserInterface;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._NC.Skill;

/// <summary>The medicine skills only permit: first aid, diagnostics, surgery, cyber work and pharmacology.</summary>
[TestFixture]
public sealed class NCMedicalSkillTest : GameTest
{
    private static readonly ProtoId<NCSkillPrototype> NCSurgeryII = "NCSurgeryII";
    private static readonly ProtoId<NCSkillPrototype> NCCyberSurgery = "NCCyberSurgery";
    private static readonly ProtoId<NCSkillPrototype> NCFirstAid = "NCFirstAid";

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

        // The progress of a player is bound from their session; the test binds one by hand.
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
    public async Task TheMedicineTreeHasSevenSkillsAndSurgeryIsAChain()
    {
        await Server.WaitAssertion(() =>
        {
            var prototypes = Server.ResolveDependency<IPrototypeManager>();
            var ids = new[]
            {
                "NCFirstAid", "NCDiagnostics", "NCPharmacology", "NCSurgeryI", "NCSurgeryII", "NCCyberSurgery",
                "NCCyberTech",
            };
            foreach (var id in ids)
                Assert.That(prototypes.Index<NCSkillPrototype>(id).Tree.Id, Is.EqualTo("NCMedicine"), id);

            Assert.That(prototypes.Index<NCSkillPrototype>(NCSurgeryII).Prerequisites.Select(p => p.Id),
                Is.EquivalentTo(new[] { "NCSurgeryI" }));
            Assert.That(prototypes.Index<NCSkillPrototype>(NCCyberSurgery).Prerequisites.Select(p => p.Id),
                Is.EquivalentTo(new[] { "NCSurgeryII" }));
            Assert.That(prototypes.Index<NCSkillPrototype>(NCFirstAid).Prerequisites, Is.Empty);
        });
    }

    [Test]
    public async Task EverySurgeryProcedureMapsToAKnownMedicineSkill()
    {
        await Server.WaitAssertion(() =>
        {
            var prototypes = Server.ResolveDependency<IPrototypeManager>();
            foreach (var procedure in prototypes.EnumeratePrototypes<NCSurgeryProcedurePrototype>())
                Assert.That(prototypes.HasIndex(NCSurgerySystem.SkillFor(procedure.ID)), Is.True, procedure.ID);

            Assert.That(NCSurgerySystem.SkillFor("NCSurgeryDeepWoundTreatment").Id, Is.EqualTo("NCSurgeryI"));
            Assert.That(NCSurgerySystem.SkillFor("NCSurgeryOrganTransplant").Id, Is.EqualTo("NCSurgeryII"));
            Assert.That(NCSurgerySystem.SkillFor("NCSurgeryCyberwareInstallation").Id, Is.EqualTo("NCCyberSurgery"));
        });
    }

    [Test]
    public async Task ThePharmacyConsoleOpensOnlyForPharmacologists()
    {
        var map = await Pair.CreateTestMap();
        EntityUid console = default;
        EntityUid untrained = default;
        EntityUid trained = default;
        EntityUid mob = default;
        await Server.WaitAssertion(() =>
        {
            console = SEntMan.SpawnEntity("NCPharmaRdConsole", map.GridCoords);
            // No power grid in the test map: the console would refuse everyone, so make it need no power.
            Server.System<Content.Server.Power.EntitySystems.PowerReceiverSystem>().SetNeedsPower(console, false);
            untrained = SpawnCharacter(map.GridCoords, 900901);
            trained = SpawnCharacter(map.GridCoords, 900902, "NCPharmacology");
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
    public async Task TheCyberBenchWorksOnlyForTechnicians()
    {
        var map = await Pair.CreateTestMap();
        EntityUid bench = default;
        EntityUid untrained = default;
        EntityUid trained = default;
        EntityUid mob = default;
        await Server.WaitAssertion(() =>
        {
            bench = SEntMan.SpawnEntity("NCCyberwareWorkbench", map.GridCoords);
            untrained = SpawnCharacter(map.GridCoords, 900911);
            trained = SpawnCharacter(map.GridCoords, 900912, "NCCyberTech");
            mob = SEntMan.SpawnEntity("MobHuman", map.GridCoords);
        });

        await Pair.RunTicksSync(5);

        await Server.WaitAssertion(() =>
        {
            var cyber = Server.System<NCCyberwareSystem>();
            Assert.That(cyber.CanOperateWorkbench(bench, mob), Is.True, "Mindless mobs are not held to skills.");
            Assert.That(cyber.CanOperateWorkbench(bench, trained), Is.True);
            Assert.That(cyber.CanOperateWorkbench(bench, untrained), Is.False);
        });
    }

    [Test]
    public async Task TheDefibrillatorNeedsFirstAid()
    {
        var map = await Pair.CreateTestMap();
        EntityUid defib = default;
        EntityUid patient = default;
        EntityUid untrained = default;
        EntityUid trained = default;
        await Server.WaitAssertion(() =>
        {
            defib = SEntMan.SpawnEntity("Defibrillator", map.GridCoords);
            patient = SEntMan.SpawnEntity("MobHuman", map.GridCoords);
            untrained = SpawnCharacter(map.GridCoords, 900921);
            trained = SpawnCharacter(map.GridCoords, 900922, "NCFirstAid");
        });

        await Server.WaitAssertion(() =>
        {
            bool Blocked(EntityUid user)
            {
                var attempt = new NCDefibrillatorUseAttemptEvent(user, patient);
                SEntMan.EventBus.RaiseLocalEvent(defib, attempt);
                return attempt.Cancelled;
            }

            Assert.That(Blocked(untrained), Is.True, "No first aid, no defibrillator.");
            Assert.That(Blocked(trained), Is.False);
        });
    }
}
