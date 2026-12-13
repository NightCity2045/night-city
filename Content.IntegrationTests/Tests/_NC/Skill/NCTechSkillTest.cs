// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Content.IntegrationTests.Fixtures;
using Content.Server._NC.Skill;
using Content.Shared._NC.Identity;
using Content.Shared._NC.Skill;
using Content.Shared.Interaction;
using Content.Shared.Mind;
using Content.Shared.Mind.Components;
using Content.Shared.UserInterface;
using Content.Server._NC.Identity;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._NC.Skill;

/// <summary>The technique skills only permit: electronics, hacking, vehicle repair, fabrication and construction.</summary>
[TestFixture]
public sealed class NCTechSkillTest : GameTest
{
    private static readonly ProtoId<NCSkillPrototype> NCHacking = "NCHacking";
    private static readonly ProtoId<NCSkillPrototype> NCElectronics = "NCElectronics";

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
    public async Task TheTechTreeHasFiveSkillsAndHackingNeedsElectronics()
    {
        await Server.WaitAssertion(() =>
        {
            var prototypes = Server.ResolveDependency<IPrototypeManager>();
            foreach (var id in new[] { "NCElectronics", "NCHacking", "NCVehicleRepair", "NCFabrication", "NCConstruction" })
                Assert.That(prototypes.Index<NCSkillPrototype>(id).Tree.Id, Is.EqualTo("NCTech"), id);

            Assert.That(prototypes.Index<NCSkillPrototype>(NCHacking).Prerequisites.Select(p => p.Id),
                Is.EquivalentTo(new[] { "NCElectronics" }));
            Assert.That(prototypes.Index<NCSkillPrototype>(NCElectronics).Prerequisites, Is.Empty);
        });
    }

    [Test]
    public async Task TheFabricatorsOpenOnlyForFabricators()
    {
        var map = await Pair.CreateTestMap();
        EntityUid machine = default;
        EntityUid untrained = default;
        EntityUid trained = default;
        EntityUid mob = default;
        await Server.WaitAssertion(() =>
        {
            machine = SEntMan.SpawnEntity("NCWeaponFabricator", map.GridCoords);
            Server.System<Content.Server.Power.EntitySystems.PowerReceiverSystem>().SetNeedsPower(machine, false);
            untrained = SpawnCharacter(map.GridCoords, 900921);
            trained = SpawnCharacter(map.GridCoords, 900922, "NCFabrication");
            mob = SEntMan.SpawnEntity("MobHuman", map.GridCoords);
        });

        await Pair.RunTicksSync(10);

        await Server.WaitAssertion(() =>
        {
            bool Opens(EntityUid user)
            {
                var attempt = new ActivatableUIOpenAttemptEvent(user, true);
                SEntMan.EventBus.RaiseLocalEvent(machine, attempt);
                return !attempt.Cancelled;
            }

            Assert.That(Opens(mob), Is.True, "Mindless mobs are not held to skills.");
            Assert.That(Opens(trained), Is.True);
            Assert.That(Opens(untrained), Is.False);
        });
    }

    [Test]
    public async Task TheRcdWorksOnlyForBuilders()
    {
        var map = await Pair.CreateTestMap();
        EntityUid rcd = default;
        EntityUid untrained = default;
        EntityUid trained = default;
        EntityUid mob = default;
        await Server.WaitAssertion(() =>
        {
            rcd = SEntMan.SpawnEntity("RCD", map.GridCoords);
            untrained = SpawnCharacter(map.GridCoords, 900931);
            trained = SpawnCharacter(map.GridCoords, 900932, "NCConstruction");
            mob = SEntMan.SpawnEntity("MobHuman", map.GridCoords);
        });

        await Pair.RunTicksSync(10);

        await Server.WaitAssertion(() =>
        {
            bool Allowed(EntityUid user)
            {
                var attempt = new NCRcdUseAttemptEvent(user);
                SEntMan.EventBus.RaiseLocalEvent(rcd, attempt);
                return !attempt.Cancelled;
            }

            Assert.That(Allowed(mob), Is.True, "Mindless mobs are not held to skills.");
            Assert.That(Allowed(trained), Is.True);
            Assert.That(Allowed(untrained), Is.False);
        });
    }

    [Test]
    public async Task WeldingAnAvPartNeedsVehicleRepair()
    {
        var map = await Pair.CreateTestMap();
        EntityUid fan = default;
        EntityUid welder = default;
        EntityUid untrained = default;
        EntityUid trained = default;
        await Server.WaitAssertion(() =>
        {
            fan = SEntMan.SpawnEntity("NCAVLifter", map.GridCoords);
            welder = SEntMan.SpawnEntity("Welder", map.GridCoords);
            untrained = SpawnCharacter(map.GridCoords, 900941);
            trained = SpawnCharacter(map.GridCoords, 900942, "NCVehicleRepair");
        });

        await Pair.RunTicksSync(10);

        await Server.WaitAssertion(() =>
        {
            var skills = Server.System<NCSkillSystem>();
            Assert.That(skills.Permits(NCTechSkills.VehicleRepair, trained), Is.True);
            Assert.That(skills.Permits(NCTechSkills.VehicleRepair, untrained), Is.False);

            var ev = new InteractUsingEvent(untrained, welder, fan, new EntityCoordinates(fan, 0, 0));
            SEntMan.EventBus.RaiseLocalEvent(fan, ev);
            Assert.That(ev.Handled, Is.True, "The untrained are stopped before the welding starts.");
        });
    }

    [Test]
    public async Task TheSkillsAreOffWhenEnforcementIsOff()
    {
        var map = await Pair.CreateTestMap();
        EntityUid untrained = default;
        await Server.WaitAssertion(() => untrained = SpawnCharacter(map.GridCoords, 900951));
        await Pair.RunTicksSync(10);

        var cfg = Server.ResolveDependency<Robust.Shared.Configuration.IConfigurationManager>();
        try
        {
            await Server.WaitPost(() => cfg.SetCVar(Content.Shared.CCVar.CCVars.NCSkillsEnforced, false));
            await Server.WaitAssertion(() =>
            {
                var skills = Server.System<NCSkillSystem>();
                Assert.That(skills.Permits(NCTechSkills.Hacking, untrained), Is.True);
                Assert.That(skills.Permits(NCTechSkills.VehicleRepair, untrained), Is.True);
            });
        }
        finally
        {
            await Server.WaitPost(() => cfg.SetCVar(Content.Shared.CCVar.CCVars.NCSkillsEnforced, true));
        }
    }
}
