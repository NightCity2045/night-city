// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Content.IntegrationTests.Fixtures;
using Content.Server._NC.Skill;
using Content.Shared._NC.Identity;
using Content.Shared._NC.Skill;
using Content.Shared.CCVar;
using Content.Shared.Roles;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._NC.Skill;

/// <summary>Every job but the resident's needs its skills, and a new character can afford them.</summary>
[TestFixture]
[TestOf(typeof(NCJobSkillsPrototype))]
public sealed class NCJobSkillsTest : GameTest
{
    private static readonly ProtoId<JobPrototype> Officer = "NCPDOfficer";
    private static readonly ProtoId<JobPrototype> Cadet = "NCPDCadet";
    private static readonly ProtoId<JobPrototype> Resident = "Passenger";

    [Test]
    public async Task ANewCharacterCanAffordTheSkillsOfAnyJob()
    {
        await Server.WaitAssertion(() =>
        {
            var prototypes = Server.ResolveDependency<IPrototypeManager>();
            var startingPoints = NCSkillProgression.Points(0, 0);
            var jobs = new HashSet<ProtoId<JobPrototype>>();
            foreach (var requirement in prototypes.EnumeratePrototypes<NCJobSkillsPrototype>())
            {
                Assert.That(jobs.Add(requirement.Job), Is.True, $"{requirement.Job} has two skill requirements");

                // The skills with everything they need before them must fit in the starting points.
                var needed = new HashSet<string>();
                var pending = new Stack<string>(requirement.Skills.Select(skill => skill.Id));
                while (pending.TryPop(out var id))
                {
                    if (!needed.Add(id))
                        continue;

                    foreach (var prerequisite in prototypes.Index<NCSkillPrototype>(id).Prerequisites)
                        pending.Push(prerequisite.Id);
                }

                Assert.That(needed, Has.Count.LessThanOrEqualTo(startingPoints),
                    $"{requirement.Job} needs {string.Join(", ", needed)}, more than a new character's {startingPoints} points");
            }

            Assert.That(jobs, Does.Not.Contain(Resident), "Residents need no skills.");
        });
    }

    [Test]
    public async Task MissingSkillsAreCountedPerCharacter()
    {
        const int profile = 991401;
        await Server.WaitAssertion(() =>
        {
            var skills = Server.System<NCSkillSystem>();
            AddProgress(skills, profile, "NCPistols");
            var id = new NCCharacterId(profile);

            Assert.Multiple(() =>
            {
                Assert.That(skills.GetMissingJobSkills(id, Cadet), Is.Empty);
                Assert.That(skills.GetMissingJobSkills(id, Officer).Select(skill => skill.Id),
                    Is.EquivalentTo(new[] { "NCDriving" }));
                Assert.That(skills.GetMissingJobSkills(id, Resident), Is.Empty);
                Assert.That(skills.GetMissingJobSkills(new NCCharacterId(profile + 1), Officer), Is.Empty,
                    "A character whose skills have not loaded is not locked out.");
            });
        });

        Server.CfgMan.SetCVar(CCVars.NCSkillsEnforced, false);
        try
        {
            await Server.WaitAssertion(() =>
                Assert.That(Server.System<NCSkillSystem>().GetMissingJobSkills(new NCCharacterId(profile), Officer),
                    Is.Empty, "With skills not enforced no job needs anything."));
        }
        finally
        {
            Server.CfgMan.SetCVar(CCVars.NCSkillsEnforced, true);
        }
    }

    private static void AddProgress(NCSkillSystem skills, int profile, params string[] learned)
    {
        var type = typeof(NCSkillSystem).GetNestedType("Progress", BindingFlags.NonPublic)!;
        var progress = Activator.CreateInstance(type, new NCCharacterId(profile))!;
        type.GetField("Ready")!.SetValue(progress, true);
        var set = (HashSet<string>) type.GetField("Learned")!.GetValue(progress)!;
        foreach (var skill in learned)
            set.Add(skill);

        var characters = (System.Collections.IDictionary) typeof(NCSkillSystem)
            .GetField("_characters", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(skills)!;
        characters[new NCCharacterId(profile)] = progress;
    }
}
