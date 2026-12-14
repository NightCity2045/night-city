// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

namespace Content.Shared._NC.Medical.Pharmacology;

/// <summary>
/// How a compound kills when there is too much of it. Every weight scales one channel of the shared overdose
/// response; a compound without a profile overdoses the old, generic way (every channel at one, no psychosis).
/// An opioid weighs on breathing, a stimulant on the heart, a dissociative on the brain and the mind.
/// </summary>
[DataDefinition]
public sealed partial class NCDrugOverdoseProfile
{
    /// <summary>Breathing and oxygen uptake fail.</summary>
    [DataField]
    public float Respiratory = 1f;

    /// <summary>Cardiac output falls and the rhythm turns unstable, up to a shockable arrest.</summary>
    [DataField]
    public float Cardiac = 1f;

    /// <summary>Brain function and motor control fail: confusion, seizures, coma.</summary>
    [DataField]
    public float Neurological = 1f;

    /// <summary>Circulatory shock.</summary>
    [DataField]
    public float Shock = 1f;

    /// <summary>Liver damage while the overdose lasts.</summary>
    [DataField]
    public float Hepatic = 1f;

    /// <summary>Kidney damage while the overdose lasts.</summary>
    [DataField]
    public float Renal = 1f;

    /// <summary>The mind breaks: humanity is lost while the overdose lasts.</summary>
    [DataField]
    public float Psychosis;

    public static readonly NCDrugOverdoseProfile Generic = new();

    public bool IsValid() =>
        Valid(Respiratory) && Valid(Cardiac) && Valid(Neurological) && Valid(Shock) &&
        Valid(Hepatic) && Valid(Renal) && Valid(Psychosis);

    private static bool Valid(float value) => float.IsFinite(value) && value is >= 0f and <= 4f;
}

/// <summary>
/// Overdose channel weights of a whole body: the profiles of the compounds that built the overdose, weighted by how
/// much of it each one caused.
/// </summary>
public readonly record struct NCOverdoseWeights(
    float Respiratory,
    float Cardiac,
    float Neurological,
    float Shock,
    float Hepatic,
    float Renal,
    float Psychosis)
{
    public static readonly NCOverdoseWeights Generic = new(1f, 1f, 1f, 1f, 1f, 1f, 0f);
}

/// <summary>
/// Effects of the active compounds that reach beyond the original physiology modifiers: heart rate and blood pressure,
/// the overdose make-up and what the overdose does to the mind. Neutral when nothing is active.
/// </summary>
public readonly record struct NCDrugEffects(
    float HeartRateDelta,
    float BloodPressureDelta,
    NCOverdoseWeights Overdose,
    float HumanityLossPerSecond,
    float WoundHealingMultiplier = 1f,
    float OrganRepairPerSecond = 0f,
    float CyberwareRepairPerSecond = 0f)
{
    public static readonly NCDrugEffects Neutral = new(0f, 0f, NCOverdoseWeights.Generic, 0f);
}

/// <summary>Fight effects of the active compounds before they are published to the body.</summary>
public readonly record struct NCDrugFightEffects(
    float MovementSpeed,
    float MeleeDamage,
    float MeleeAttackRate,
    float GunSpread,
    float FireRate,
    float StaggerResistance,
    float IncomingTrauma)
{
    public static readonly NCDrugFightEffects Neutral = new(1f, 1f, 1f, 1f, 1f, 0f, 1f);
}

/// <summary>
/// How hard a compound is to make. The stronger and the more unusual its effect, the higher the tier: a higher tier
/// asks for purer raw material, extra reagents in the synthesis and sells for more.
/// </summary>
public static class NCPharmaComplexity
{
    public const int MinimumTier = 1;
    public const int MaximumTier = 4;

    /// <summary>
    /// Tier of a compound: the one its prototype names, else the one its effects earn. Healing the body and making it
    /// fight better than it can weigh the most; plain symptom relief the least.
    /// </summary>
    public static int ResolveTier(NCDrugProfilePrototype drug)
    {
        if (drug.Tier is >= MinimumTier and <= MaximumTier)
            return drug.Tier;

        var score = Score(drug);
        return score switch
        {
            < 1.0f => 1,
            < 2.0f => 2,
            < 3.2f => 3,
            _ => 4,
        };
    }

    /// <summary>Weighted strength of everything the compound does at its therapeutic concentration.</summary>
    public static float Score(NCDrugProfilePrototype drug)
    {
        var score = 0f;
        score += drug.AnalgesiaAtTherapeutic * 0.8f;
        score += drug.SedationAtTherapeutic * 0.6f;
        score += drug.AnesthesiaAtTherapeutic * 1.6f;
        score += drug.ArousalAtTherapeutic * 0.8f;
        score += MathF.Abs(drug.CardiacOutputMultiplierAtTherapeutic - 1f) * 2.5f;
        score += MathF.Abs(drug.RespiratoryTransferMultiplierAtTherapeutic - 1f) * 2.5f;
        score += MathF.Abs(drug.OxygenationMultiplierAtTherapeutic - 1f) * 2.5f;
        score += drug.OxygenCarrierContributionAtTherapeutic * 6f;
        score += MathF.Abs(drug.BleedingMultiplierAtTherapeutic - 1f) * 1.4f;
        score += drug.RhythmStabilityAtTherapeutic * 2f;
        score += drug.AntibioticPowerAtTherapeutic * 1.1f;
        score += drug.ImmunosuppressionAtTherapeutic * 1.8f;
        score += drug.ToxinRecoveryPerSecondAtTherapeutic * 0.9f;
        score += drug.HumanityRecoveryPerSecondAtTherapeutic * 60f * 1.5f;
        score += drug.CrisisSuppressionPerSecondAtTherapeutic * 1.5f;
        score += MathF.Abs(drug.HeartRateDeltaAtTherapeutic) / 60f;
        // Making a body fight or heal better than it can is the hardest chemistry of all.
        score += MathF.Max(0f, drug.MovementSpeedMultiplierAtTherapeutic - 1f) * 12f;
        score += MathF.Max(0f, drug.MeleeDamageMultiplierAtTherapeutic - 1f) * 6f;
        score += MathF.Max(0f, drug.MeleeAttackRateMultiplierAtTherapeutic - 1f) * 6f;
        score += MathF.Max(0f, 1f - drug.GunSpreadMultiplierAtTherapeutic) * 6f;
        score += MathF.Max(0f, drug.FireRateMultiplierAtTherapeutic - 1f) * 6f;
        score += drug.StaggerResistanceAtTherapeutic * 4f;
        score += MathF.Max(0f, 1f - drug.IncomingTraumaMultiplierAtTherapeutic) * 10f;
        score += MathF.Max(0f, drug.WoundHealingMultiplierAtTherapeutic - 1f) * 1.2f;
        score += drug.OrganRepairPerSecondAtTherapeutic * 600f;
        score += drug.CyberwareRepairPerSecondAtTherapeutic * 400f;
        foreach (var toxicity in drug.OrganToxicityPerSecondAtTherapeutic.Values)
            score += toxicity * 300f;
        return score;
    }

    /// <summary>
    /// Purity the raw material must have before a compound of this tier will synthesise. Catalysts and stabilisers belong
    /// to the hand-made route now (routes.yml), so the synthesizer asks for nothing else.
    /// </summary>
    public static float MinimumInputPurity(int tier) => Math.Clamp(tier, MinimumTier, MaximumTier) switch
    {
        1 => 0f,
        2 => 0.85f,
        3 => 0.93f,
        _ => 0.97f,
    };

    /// <summary>Street value of one dose of a compound of the given tier at full strength and quality.</summary>
    public static float BaseDosePrice(int tier) => Math.Clamp(tier, MinimumTier, MaximumTier) switch
    {
        1 => 12f,
        2 => 35f,
        3 => 90f,
        _ => 220f,
    };
}
