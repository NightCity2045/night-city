// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Shared._NC.Medical.Pharmacology.Lab;
using Content.Shared._NC.Medical.Systemic;
using Robust.Shared.Prototypes;

namespace Content.Shared._NC.Medical.Pharmacology;

/// <summary>
/// Whole-human pharmacokinetic limits and overdose consequences. All rates are content values so medical
/// balance can be tuned without changing the deterministic resolver.
/// </summary>
[Prototype("ncPharmacologyProfile")]
public sealed partial class NCPharmacologyProfilePrototype : IPrototype
{
    [DataField] public float MaximumHumanityRecoveryPerSecond { get; private set; } = 2f / 60f;
    [DataField] public float MaximumCrisisSuppressionPerSecond { get; private set; } = 2f;
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField]
    public bool DefaultForHumans { get; private set; }

    [DataField(required: true)]
    public int ActiveDrugCapacity { get; private set; }

    [DataField(required: true)]
    public TimeSpan ActiveUpdateInterval { get; private set; }

    /// <summary>Cadence while only tolerance, dependence or craving remain, which change slowly.</summary>
    [DataField]
    public TimeSpan DependenceUpdateInterval { get; private set; } = TimeSpan.FromSeconds(30);

    [DataField(required: true)]
    public float MaximumOverdoseBurden { get; private set; }

    [DataField(required: true)]
    public float OverdoseRecoveryPerSecond { get; private set; }

    [DataField(required: true)]
    public float MaximumRecordedCumulativeDose { get; private set; }

    [DataField(required: true)]
    public TimeSpan MaximumRecordedExposureAge { get; private set; }

    [DataField(required: true)]
    public float MinimumPhysiologyMultiplier { get; private set; }

    [DataField(required: true)]
    public float MaximumPhysiologyMultiplier { get; private set; }

    [DataField(required: true)]
    public float MinimumClottingMultiplier { get; private set; }

    [DataField(required: true)]
    public float MaximumClottingMultiplier { get; private set; }

    [DataField(required: true)]
    public float MaximumInteractionMultiplier { get; private set; }

    [DataField(required: true)]
    public float MaximumToxinRecoveryPerSecond { get; private set; }

    [DataField(required: true)]
    public float OverdoseShockAtMaximum { get; private set; }

    [DataField(required: true)]
    public float OverdoseBrainPenaltyAtMaximum { get; private set; }

    [DataField(required: true)]
    public float OverdoseCardiacPenaltyAtMaximum { get; private set; }

    [DataField(required: true)]
    public float OverdoseRespiratoryPenaltyAtMaximum { get; private set; }

    [DataField(required: true)]
    public float OverdoseRhythmInstabilityAtMaximum { get; private set; }

    [DataField(required: true)]
    public float OverdoseArrhythmiaThreshold { get; private set; }

    [DataField(required: true)]
    public float OverdoseMotorControlPenaltyAtMaximum { get; private set; }

    [DataField(required: true)]
    public float OrganDamageThreshold { get; private set; }

    [DataField(required: true)]
    public float LiverDamagePerSecondAtMaximum { get; private set; }

    [DataField(required: true)]
    public float KidneyDamagePerSecondAtMaximum { get; private set; }

    [DataField(required: true)]
    public ProtoId<NCSystemicDamageProfilePrototype> ToxinSystemicProfile { get; private set; }
}

/// <summary>
/// Pairwise deterministic interaction. Both profiles must declare the same rule; semantic tests enforce the
/// symmetry so dictionary iteration order cannot affect the result.
/// </summary>
[DataDefinition]
public sealed partial class NCDrugInteractionRule
{
    [DataField]
    public float TherapeuticMultiplier { get; private set; } = 1f;

    [DataField]
    public float ToxicityMultiplier { get; private set; } = 1f;
}

/// <summary>
/// Pharmacodynamic and clearance profile for one reagent effect. Values at therapeutic concentration are
/// linearly scaled by measured concentration and clamped; overdose is a separate content-defined burden.
/// </summary>
[Prototype("ncDrugProfile")]
public sealed partial class NCDrugProfilePrototype : IPrototype
{
    [DataField] public float HumanityRecoveryPerSecondAtTherapeutic { get; private set; }
    [DataField] public float CrisisSuppressionPerSecondAtTherapeutic { get; private set; }

    /// <summary>
    /// NC: an admin-only compound. Labs never offer it as a core to build on, so it exists only in packs that are
    /// spawned; its formulas should also be <c>Banned</c> so no synthesizer makes them.
    /// </summary>
    [DataField] public bool AdminOnly { get; private set; }

    /// <summary>
    /// NC: admin-only. Once a dose has acted this long (and is still at an effective level), the body gets the full
    /// treatment of a clinic autodoc, once per dose. Null on every ordinary compound.
    /// </summary>
    [DataField] public TimeSpan? FullRestoreAfter { get; private set; }
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public NCDrugCategory Category { get; private set; }

    /// <summary>
    /// The raw material this compound is made from. Empty for compounds that are never produced, such as
    /// withdrawal states.
    /// </summary>
    [DataField]
    public ProtoId<NCPharmaFeedstockPrototype>? Feedstock { get; private set; }

    /// <summary>Other feedstocks the compound can be made from, each with the share of doses it gives.</summary>
    [DataField]
    public Dictionary<ProtoId<NCPharmaFeedstockPrototype>, float> AlternateFeedstocks { get; private set; } = new();

    [DataField(required: true)]
    public float MaximumConcentration { get; private set; }

    [DataField(required: true)]
    public float RemovalConcentration { get; private set; }

    [DataField(required: true)]
    public float MinimumEffectiveConcentration { get; private set; }

    [DataField(required: true)]
    public float TherapeuticConcentration { get; private set; }

    [DataField(required: true)]
    public float ToxicConcentration { get; private set; }

    [DataField(required: true)]
    public float ClearancePerSecond { get; private set; }

    [DataField]
    public float BaselineClearanceFraction { get; private set; }

    [DataField]
    public float LiverClearanceFraction { get; private set; }

    [DataField]
    public float KidneyClearanceFraction { get; private set; }

    [DataField]
    public float AnalgesiaAtTherapeutic { get; private set; }

    [DataField]
    public float SedationAtTherapeutic { get; private set; }

    [DataField]
    public float AnesthesiaAtTherapeutic { get; private set; }

    [DataField]
    public float ArousalAtTherapeutic { get; private set; }

    [DataField]
    public float CardiacOutputMultiplierAtTherapeutic { get; private set; } = 1f;

    [DataField]
    public float RespiratoryTransferMultiplierAtTherapeutic { get; private set; } = 1f;

    [DataField]
    public float OxygenationMultiplierAtTherapeutic { get; private set; } = 1f;

    [DataField]
    public float OxygenCarrierContributionAtTherapeutic { get; private set; }

    [DataField]
    public float BleedingMultiplierAtTherapeutic { get; private set; } = 1f;

    [DataField]
    public float RhythmStabilityAtTherapeutic { get; private set; }

    [DataField]
    public float RhythmInstabilityAtTherapeutic { get; private set; }

    [DataField]
    public float MotorControlMultiplierAtTherapeutic { get; private set; } = 1f;

    [DataField]
    public float AntibioticPowerAtTherapeutic { get; private set; }

    [DataField]
    public float ImmunosuppressionAtTherapeutic { get; private set; }

    [DataField]
    public float ToxinRecoveryPerSecondAtTherapeutic { get; private set; }

    [DataField]
    public float OverdoseBurdenPerSecondAtMaximum { get; private set; }

    [DataField]
    public Dictionary<ProtoId<NCDrugProfilePrototype>, NCDrugInteractionRule> Interactions { get; private set; } = new();

    /// <summary>
    /// False for compounds whose interactions have not been studied. A pair that involves one and declares no
    /// rule is reported to clinicians as unknown instead of compatible.
    /// </summary>
    [DataField]
    public bool InteractionsCharted { get; private set; } = true;

    /// <summary>
    /// Working name of a compound nobody has identified yet. A compound that has one stays unidentified, and its
    /// formulas cannot be developed, until chemical analysis has been done on it.
    /// </summary>
    [DataField]
    public LocId? Codename { get; private set; }

    /// <summary>Fills the <c>code</c> variable of the codename message. Empty for authored compounds.</summary>
    [DataField]
    public string CodenameCode { get; private set; } = string.Empty;

    /// <summary>Tolerance and dependence rules of this compound. Absent for compounds that do not habituate.</summary>
    [DataField]
    public ProtoId<NCDependenceProfilePrototype>? Dependence { get; private set; }

    /// <summary>
    /// How hard the compound is to make, 1 to 4. Zero lets <see cref="NCPharmaComplexity"/> derive it from the
    /// effects. A higher tier needs purer raw material and extra reagents in the synthesis and sells for more.
    /// </summary>
    [DataField]
    public int Tier { get; private set; }

    /// <summary>Beats per minute added to the heart rate at the therapeutic concentration; negative slows it.</summary>
    [DataField]
    public float HeartRateDeltaAtTherapeutic { get; private set; }

    /// <summary>Systolic mmHg added to the blood pressure at the therapeutic concentration.</summary>
    [DataField]
    public float BloodPressureDeltaAtTherapeutic { get; private set; }

    /// <summary>How an overdose of this compound harms the body. Absent means the generic overdose.</summary>
    [DataField]
    public NCDrugOverdoseProfile? Overdose { get; private set; }

    /// <summary>Humanity lost per second at the therapeutic concentration, for compounds that erode the mind.</summary>
    [DataField]
    public float HumanityLossPerSecondAtTherapeutic { get; private set; }

    // Fight effects. One (or zero for the resistance) leaves the body as it is; a combat stimulant pushes past it.

    [DataField]
    public float MovementSpeedMultiplierAtTherapeutic { get; private set; } = 1f;

    [DataField]
    public float MeleeDamageMultiplierAtTherapeutic { get; private set; } = 1f;

    [DataField]
    public float MeleeAttackRateMultiplierAtTherapeutic { get; private set; } = 1f;

    /// <summary>Gun spread multiplier; below one aims tighter, above one shakier.</summary>
    [DataField]
    public float GunSpreadMultiplierAtTherapeutic { get; private set; } = 1f;

    [DataField]
    public float FireRateMultiplierAtTherapeutic { get; private set; } = 1f;

    /// <summary>Share of a hit's trauma that does not make the body flinch, 0 to 0.9.</summary>
    [DataField]
    public float StaggerResistanceAtTherapeutic { get; private set; }

    /// <summary>Multiplier on the trauma that gets past the armor; below one the body takes less.</summary>
    [DataField]
    public float IncomingTraumaMultiplierAtTherapeutic { get; private set; } = 1f;

    // Recovery. Compounds that heal the body instead of only easing it.

    /// <summary>Multiplier on how fast wounds heal; from 2.5 even an open wound closes by itself.</summary>
    [DataField]
    public float WoundHealingMultiplierAtTherapeutic { get; private set; } = 1f;

    /// <summary>Organ capacity restored per second, as a share of the organ, to every damaged organ.</summary>
    [DataField]
    public float OrganRepairPerSecondAtTherapeutic { get; private set; }

    /// <summary>Neural integrity restored per second to every installed implant.</summary>
    [DataField]
    public float CyberwareRepairPerSecondAtTherapeutic { get; private set; }

    /// <summary>
    /// Poisons: organ capacity destroyed per second at the therapeutic concentration, by organ function. Unlike an
    /// overdose this harm comes with an ordinary dose.
    /// </summary>
    [DataField]
    public Dictionary<Content.Shared._NC.Medical.Anatomy.NCOrganFunctionType, float> OrganToxicityPerSecondAtTherapeutic { get; private set; } = new();

    // What the user sees and hears. Street compounds live on these.

    /// <summary>How strongly each visual effect shows at the therapeutic concentration, 0 to 1.</summary>
    [DataField]
    public Dictionary<NCDrugVisualEffect, float> VisualsAtTherapeutic { get; private set; } = new();

    /// <summary>How many times a minute each hallucination strikes at the therapeutic concentration.</summary>
    [DataField]
    public Dictionary<NCDrugHallucination, float> HallucinationsPerMinuteAtTherapeutic { get; private set; } = new();

    /// <summary>
    /// A service agent the dose hands straight to the body's cyberware, such as coolant. It acts once, when the dose
    /// goes in, the way the agent's own reagent does.
    /// </summary>
    [DataField]
    public ProtoId<Content.Shared._NC.Medical.Cyberware.NCCyberwareRepairProfilePrototype>? CyberwareServiceAgent { get; private set; }

    /// <summary>Units of <see cref="CyberwareServiceAgent"/> delivered per unit of concentration dosed.</summary>
    [DataField]
    public float CyberwareServiceUnitsPerConcentration { get; private set; }
}
