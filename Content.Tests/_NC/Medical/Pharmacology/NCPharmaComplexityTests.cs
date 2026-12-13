// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
using System.Reflection;
using Content.Server._NC.Medical.Pharmacology.Batch;
using Content.Shared._NC.Medical.Pharmacology;
using Content.Shared._NC.Medical.Pharmacology.Batch;
using Content.Shared._NC.Medical.Physiology;
using NUnit.Framework;

#pragma warning disable RA0039 // Unit tests build data objects directly, without loading a server.
namespace Content.Tests._NC.Medical.Pharmacology;

[TestFixture]
public sealed class NCPharmaComplexityTests
{
    private static NCDrugProfilePrototype Drug(int tier = 0, float analgesia = 0f, float carrier = 0f)
    {
        var drug = new NCDrugProfilePrototype();
        Set(drug, nameof(NCDrugProfilePrototype.Tier), tier);
        Set(drug, nameof(NCDrugProfilePrototype.AnalgesiaAtTherapeutic), analgesia);
        Set(drug, nameof(NCDrugProfilePrototype.OxygenCarrierContributionAtTherapeutic), carrier);
        return drug;
    }

    private static void Set(object target, string property, object value) =>
        target.GetType().GetProperty(property, BindingFlags.Instance | BindingFlags.Public)!
            .SetValue(target, value);

    private static readonly NCPharmaQuality Clean = new(5f, 0.99f, 0.99f, 0.99f, 0.95f);
    private static readonly NCPharmaQuality Dirty = new(5f, 0.6f, 0.5f, 0.6f, 0.6f);

    [Test]
    public void ExplicitTierWinsAndStrongerEffectsEarnHigherTiers()
    {
        Assert.That(NCPharmaComplexity.ResolveTier(Drug(tier: 3)), Is.EqualTo(3));
        Assert.That(NCPharmaComplexity.ResolveTier(Drug(analgesia: 0.5f)), Is.EqualTo(1),
            "plain pain relief is easy to make");
        Assert.That(NCPharmaComplexity.ResolveTier(Drug(carrier: 0.6f)), Is.GreaterThanOrEqualTo(3),
            "carrying oxygen like blood is hard to make");
    }

    [Test]
    public void HigherTiersAskForPurerMaterialAndCostMore()
    {
        for (var tier = NCPharmaComplexity.MinimumTier; tier < NCPharmaComplexity.MaximumTier; tier++)
        {
            Assert.That(NCPharmaComplexity.MinimumInputPurity(tier + 1),
                Is.GreaterThan(NCPharmaComplexity.MinimumInputPurity(tier)));
            Assert.That(NCPharmaComplexity.BaseDosePrice(tier + 1),
                Is.GreaterThan(NCPharmaComplexity.BaseDosePrice(tier)));
        }
    }

    [Test]
    public void DoseValueFollowsTierQualityAndLaboratoryRecord()
    {
        var easy = new[] { Drug(tier: 1) };
        var hard = new[] { Drug(tier: 4) };

        var easyClean = NCPharmaBatchSystem.DoseValue(easy, 5f, Clean, 0f, NCPharmaQcState.Certified);
        var hardClean = NCPharmaBatchSystem.DoseValue(hard, 5f, Clean, 0f, NCPharmaQcState.Certified);
        var hardDirty = NCPharmaBatchSystem.DoseValue(hard, 5f, Dirty, 0f, NCPharmaQcState.Certified);
        var hardRejected = NCPharmaBatchSystem.DoseValue(hard, 5f, Clean, 0f, NCPharmaQcState.Rejected);
        var hardWeak = NCPharmaBatchSystem.DoseValue(hard, 10f, Clean, 0f, NCPharmaQcState.Certified);

        Assert.Multiple(() =>
        {
            Assert.That(hardClean, Is.GreaterThan(easyClean * 10f), "a hard compound is worth far more");
            Assert.That(hardDirty, Is.LessThan(hardClean * 0.5f), "a dirty batch loses most of its value");
            Assert.That(hardRejected, Is.LessThan(hardClean * 0.5f), "a rejected batch is worth little");
            Assert.That(hardWeak, Is.LessThan(hardClean), "a dose below its strength is worth less");
            Assert.That(NCPharmaBatchSystem.DoseValue([], 5f, Clean, 0f, NCPharmaQcState.Certified), Is.Zero);
        });
    }

    [Test]
    public void RestingVitalsAreNormalAndArrestHasNone()
    {
        var (rate, systolic, diastolic) = NCHeartRateMath.Resolve(false, 1f, 1f, 0f, 0f, 0f, 0f);
        Assert.That(rate, Is.EqualTo(NCHeartRateMath.RestingHeartRate).Within(0.5f));
        Assert.That(systolic, Is.EqualTo(NCHeartRateMath.RestingSystolic).Within(1f));
        Assert.That(diastolic, Is.LessThan(systolic));

        Assert.That(NCHeartRateMath.Resolve(true, 1f, 1f, 0f, 0f, 30f, 30f), Is.EqualTo((0f, 0f, 0f)));
    }

    [Test]
    public void BloodLossAndCompoundsMoveTheNumbers()
    {
        var (bleedingRate, bleedingPressure, _) = NCHeartRateMath.Resolve(false, 0.6f, 0.8f, 0.3f, 0.2f, 0f, 0f);
        Assert.That(bleedingRate, Is.GreaterThan(100f), "a bleeding body compensates with a fast heart");
        Assert.That(bleedingPressure, Is.LessThan(100f), "and its pressure falls");

        var (stimulatedRate, _, _) = NCHeartRateMath.Resolve(false, 1f, 1f, 0f, 0f, 40f, 0f);
        Assert.That(stimulatedRate, Is.GreaterThan(NCHeartRateMath.TachycardiaRate));

        var (_, pushedPressure, _) = NCHeartRateMath.Resolve(false, 1f, 1.2f, 0f, 0f, 0f, 45f);
        Assert.That(pushedPressure, Is.GreaterThan(NCHeartRateMath.HypertensiveSystolic));
    }

    [Test]
    public void ExtremeRatesEndInArrestOrFailingOutput()
    {
        Assert.That(NCHeartRateMath.TachycardiaInstability(60f), Is.Zero, "a fast heart is not yet unstable");
        Assert.That(NCHeartRateMath.TachycardiaInstability(200f), Is.GreaterThanOrEqualTo(NCHeartRateMath.DrugArrestInstability),
            "a heart driven to 270 fibrillates");
        Assert.That(NCHeartRateMath.BradycardiaOutputFactor(-20f), Is.EqualTo(1f), "a slow heart still compensates");
        Assert.That(NCHeartRateMath.BradycardiaOutputFactor(-60f), Is.Zero, "at 12 bpm nothing moves");
    }
}
