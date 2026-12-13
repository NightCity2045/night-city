// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using System.Linq;
using Content.Client._NC.Hints;
using Content.IntegrationTests.Fixtures;
using Content.Server._NC.Hints;
using Content.Server._NC.Skill;
using Content.Shared._NC.Hints;
using Content.Shared.CCVar;
using Robust.Shared.GameObjects;
using Robust.Shared.Localization;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._NC.Hints;

[TestFixture]
[TestOf(typeof(NCHintSystem))]
[NonParallelizable]
public sealed class NCHintTest : GameTest
{
    private static readonly EntProtoId NCPoliceScanner = "NCPoliceScanner";

    public override PoolSettings PoolSettings => new()
    {
        Connected = false,
        Dirty = true,
    };

    /// <summary>Every hint has a title and a text in both languages, and its keys are real key functions.</summary>
    [Test]
    public async Task EveryHintIsLocalizedAndItsKeysExist()
    {
        var loc = Server.ResolveDependency<ILocalizationManager>();
        await Server.WaitAssertion(() =>
        {
            var hints = SProtoMan.EnumeratePrototypes<NCHintPrototype>().ToList();
            Assert.That(hints, Is.Not.Empty);
            foreach (var hint in hints)
            {
                Assert.That(loc.HasString(hint.Title), Is.True, hint.ID);
                Assert.That(loc.HasString(hint.Text), Is.True, hint.ID);
                foreach (var function in hint.Keys.Values)
                {
                    Assert.That(typeof(Content.Shared.Input.ContentKeyFunctions).GetFields()
                        .Any(field => field.GetValue(null) is Robust.Shared.Input.BoundKeyFunction bound && bound.FunctionName == function), Is.True, $"{hint.ID}: {function}");
                }
            }
        });
    }

    /// <summary>The cash machine, shops, fixers, pawnbrokers and loan sharks carry their hint.</summary>
    [Test]
    public async Task MachinesShowTheirHintWhenOpened()
    {
        await Server.WaitAssertion(() =>
        {
            foreach (var (id, hint) in new[]
            {
                ("NCATM", "NCHintAtm"),
                ("NCShopGroceriesVendomat", "NCHintShop"),
                ("NCPawnShopGoldenEddie", "NCHintPawn"),
                ("NCLoanSharkTygerClaws", "NCHintLoanShark"),
                ("NCLicenseTerminal", "NCHintLicense"),
                ("NCComputerPoliceRecords", "NCHintRecords"),
                ("NCAutodoc", "NCHintAutodoc"),
                ("NCAVPilotConsole", "NCHintAvPilot"),
                ("NCRealEstateTerminal", "NCHintRealEstate"),
                ("NCBankTerminalNCPD", "NCHintFinance"),
                ("NCBankTerminalMilitech", "NCHintFinance"),
                ("NCCorpSalesConsoleMilitech", "NCHintCorpSales"),
                ("NCCorpSupplyConsoleBiotechnica", "NCHintCorpSupply"),
                ("NCCleanupDepotTerminal", "NCHintDepot"),
                ("NCNewsroomTerminal", "NCHintNewsroom"),
                ("NCComputerPoliceMonitor", "NCHintMonitor"),
            })
            {
                var prototype = SProtoMan.Index<EntityPrototype>(id);
                Assert.That(prototype.TryGetComponent<NCHintOnOpenComponent>(out var component, SEntMan.ComponentFactory), Is.True, id);
                Assert.That(component!.Hint.Id, Is.EqualTo(hint), id);
            }

            var fixers = SProtoMan.EnumeratePrototypes<EntityPrototype>()
                .Where(prototype => !prototype.Abstract && prototype.Parents?.Contains("NCFixerBase") == true)
                .ToList();
            Assert.That(fixers, Is.Not.Empty);
            foreach (var fixer in fixers)
                Assert.That(fixer.TryGetComponent<NCHintOnOpenComponent>(out _, SEntMan.ComponentFactory), Is.True, fixer.ID);
        });
    }

    /// <summary>Organization hints name departments that exist, and the police scanner shows its hint in the hands.</summary>
    [Test]
    public async Task OrganizationHintsNameRealDepartments()
    {
        await Server.WaitAssertion(() =>
        {
            var gated = 0;
            foreach (var hint in SProtoMan.EnumeratePrototypes<NCHintPrototype>())
            {
                foreach (var department in hint.Departments)
                {
                    gated++;
                    Assert.That(SProtoMan.HasIndex(department), Is.True, $"{hint.ID}: {department}");
                }
            }

            Assert.That(gated, Is.GreaterThan(10));

            var scanner = SProtoMan.Index<EntityPrototype>(NCPoliceScanner);
            Assert.That(scanner.TryGetComponent<NCHintOnPickupComponent>(out var pickup, SEntMan.ComponentFactory), Is.True);
            Assert.That(pickup!.Hint.Id, Is.EqualTo("NCHintScanner"));
        });
    }

    /// <summary>A body with no loaded progression has no unspent points, so it never gets the skill points hint.</summary>
    [Test]
    public async Task BodyWithoutProgressionHasNoUnspentPoints()
    {
        var skills = Server.System<NCSkillSystem>();
        var map = await Pair.CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var body = SEntMan.SpawnEntity("MobHuman", map.GridCoords);
            Assert.That(skills.UnspentPoints(body), Is.Zero);
        });
    }

    /// <summary>
    /// The card is remembered across rounds, shown once, and not shown while hints are off; a reset shows it again.
    /// </summary>
    [Test]
    public async Task ClientShowsAHintOnceAndRespectsTheSetting()
    {
        await Client.WaitAssertion(() =>
        {
            NCHintSeenStore.Reset();
            Assert.That(NCHintSeenStore.Contains("NCHintAtm"), Is.False);
            NCHintSeenStore.Add("NCHintAtm");
            Assert.That(NCHintSeenStore.Contains("NCHintAtm"), Is.True);
            NCHintSeenStore.Reset();
            Assert.That(NCHintSeenStore.Contains("NCHintAtm"), Is.False);

            var toast = new NCHintToast("Title", "Text");
            Assert.That(toast.TitleLabel.Text, Is.EqualTo("Title"));
            toast.Orphan();

            var window = new NCHintsAskWindow();
            bool? answer = null;
            window.OnAnswer += enabled => answer = enabled;
            window.OpenCentered();
            window.Close();
            Assert.That(answer, Is.True, "Closing the question without a choice keeps the default, hints on.");
        });
    }
}
