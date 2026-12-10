// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Content.IntegrationTests.Fixtures;
using Content.Server._NC.Identity;
using Content.Server._NC.Skill;
using Content.Shared._NC.Identity;
using Content.Shared._NC.Skill;
using Content.Shared.Interaction.Events;
using Content.Shared.Mind;
using Content.Shared.Mind.Components;
using Content.Shared.Throwing;
using Content.Shared.Weapons.Melee.Events;
using Content.Shared.Weapons.Ranged.Components;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._NC.Skill;

/// <summary>Skills only permit: weapons, blades and explosives need their skill, fists and mindless mobs do not.</summary>
[TestFixture]
public sealed class NCWeaponSkillTest : GameTest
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
    public async Task BladesAreForTheTrainedAndFistsAreForEveryone()
    {
        var map = await Pair.CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var untrained = SpawnCharacter(map.GridCoords, 900701);
            var trained = SpawnCharacter(map.GridCoords, 900702, "NCMelee");
            var mob = SEntMan.SpawnEntity("MobHuman", map.GridCoords);
            var blade = SEntMan.SpawnEntity("Machete", map.GridCoords);

            bool Swing(EntityUid weapon, EntityUid user)
            {
                var attempt = new AttemptMeleeEvent(user);
                SEntMan.EventBus.RaiseLocalEvent(weapon, ref attempt);
                return !attempt.Cancelled;
            }

            Assert.That(Swing(blade, untrained), Is.False, "No skill, no blade.");
            Assert.That(Swing(blade, trained), Is.True);
            Assert.That(Swing(blade, mob), Is.True, "Mindless mobs are not held to skills.");
            Assert.That(Swing(untrained, untrained), Is.True, "Fists need no skill.");
        });
    }

    [Test]
    public async Task TheCvarTurnsSkillRequirementsOff()
    {
        var map = await Pair.CreateTestMap();
        EntityUid untrained = default;
        EntityUid blade = default;
        await Server.WaitAssertion(() =>
        {
            untrained = SpawnCharacter(map.GridCoords, 900791);
            blade = SEntMan.SpawnEntity("Machete", map.GridCoords);
        });

        bool Swing()
        {
            var attempt = new AttemptMeleeEvent(untrained);
            SEntMan.EventBus.RaiseLocalEvent(blade, ref attempt);
            return !attempt.Cancelled;
        }

        await Server.WaitAssertion(() => Assert.That(Swing(), Is.False, "Enforced by default."));
        await Server.WaitPost(() => Server.CfgMan.SetCVar(Content.Shared.CCVar.CCVars.NCSkillsEnforced, false));
        await Server.WaitAssertion(() => Assert.That(Swing(), Is.True, "Off, nobody is held to skills."));
        await Server.WaitPost(() => Server.CfgMan.SetCVar(Content.Shared.CCVar.CCVars.NCSkillsEnforced, true));
        await Server.WaitAssertion(() => Assert.That(Swing(), Is.False));
    }

    [Test]
    public async Task ExplosivesNeedTheirSkillToArmButNotToThrow()
    {
        var map = await Pair.CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var untrained = SpawnCharacter(map.GridCoords, 900703);
            var trained = SpawnCharacter(map.GridCoords, 900704, "NCExplosives");
            var grenade = SEntMan.SpawnEntity("ExGrenade", map.GridCoords);

            bool Throw(EntityUid user)
            {
                var attempt = new ThrowItemAttemptEvent(user);
                SEntMan.EventBus.RaiseLocalEvent(grenade, ref attempt);
                return !attempt.Cancelled;
            }

            bool Armed(EntityUid user)
            {
                // The grenade is armed by the use in hand; an untrained hand gets nothing.
                var bomb = SEntMan.SpawnEntity("ExGrenade", map.GridCoords);
                SEntMan.EventBus.RaiseLocalEvent(bomb, new UseInHandEvent(user));
                return SEntMan.HasComponent<Content.Shared.Trigger.Components.ActiveTimerTriggerComponent>(bomb);
            }

            Assert.That(Throw(untrained), Is.True, "Throwing needs no skill.");
            Assert.That(Armed(untrained), Is.False, "An untrained hand cannot arm it.");
            Assert.That(Armed(trained), Is.True);
        });
    }

    [Test]
    public async Task EveryGunNeedsItsClassSkill()
    {
        var map = await Pair.CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var wanted = new Dictionary<string, string>
            {
                ["NCWeaponPistolLexington"] = "NCPistols",
                ["NCWeaponSMGMilitechViper"] = "NCPistols",
                ["NCWeaponRifleMilitechAjax"] = "NCTacticalWeapons",
                ["NCWeaponShotgunMilitechBulldog"] = "NCShotguns",
                ["NCWeaponLauncherCowboyU56"] = "NCHeavyWeapons",
            };
            foreach (var (gunId, skill) in wanted)
            {
                var gun = SEntMan.SpawnEntity(gunId, map.GridCoords);
                Assert.That(SEntMan.GetComponent<NCRequiredSkillComponent>(gun).Skill.Id, Is.EqualTo(skill), gunId);

                var untrained = SpawnCharacter(map.GridCoords, 900710 + wanted.Keys.ToList().IndexOf(gunId));
                Assert.That(NCWeaponUseAttemptEvent.CanUse(SEntMan, gun, untrained), Is.False, gunId);
            }

            // None of the card guns is left without a skill.
            var protos = Server.ResolveDependency<IPrototypeManager>();
            var factory = SEntMan.ComponentFactory;
            foreach (var prototype in protos.EnumeratePrototypes<EntityPrototype>())
            {
                if (prototype.Abstract || !prototype.ID.StartsWith("NCWeapon") ||
                    !prototype.TryGetComponent<GunComponent>(out _, factory))
                {
                    continue;
                }

                Assert.That(prototype.TryGetComponent<NCRequiredSkillComponent>(out _, factory), Is.True, prototype.ID);
            }
        });
    }
}
