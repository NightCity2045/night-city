// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Server._NC.Medical.Bleeding;
using Content.Server._NC.Medical.Physiology;
using Content.Server._NC.Medical.Systemic;
using Content.Server._NC.Medical.Wounds;
using Content.Shared._NC.Medical.Anatomy;
using Content.Shared._NC.Medical.Autodoc;
using Content.Shared._NC.Medical.Cyberware;
using Content.Shared._NC.Medical.Emergency;
using Content.Shared._NC.Medical.Physiology;
using Content.Shared._NC.Medical.Surgery;
using Content.Shared._NC.Medical.Systemic;
using Content.Shared._NC.Medical.Treatment;
using Content.Shared._NC.Medical.Wounds;
using Content.Shared.Body;
using Content.Shared.Mobs.Systems;
using Content.Shared.Database;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.Server._NC.Medical.Autodoc;

/// <summary>
/// The autodoc's quote and the treatment itself. It works on the same medical state as the doctors' tools: wounds
/// are closed and healed through wound progression (so they leave the usual scars), organs of flesh are restored
/// and the circulation and systemic state are reset, then physiology is evaluated at once. Cyberware, missing
/// organs, drugs, dependence and humanity are left alone.
/// </summary>
public sealed partial class NCAutodocSystem
{
    private static readonly EntProtoId FallbackForeignBody = "NCExtractedBullet";

    /// <summary>Below this a loss is not worth treating.</summary>
    private const float Threshold = 0.02f;

    private const float BloodThreshold = 0.03f;
    private const float SystemicThreshold = 0.05f;

    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private Content.Server._NC.Dispatch.NCDispatchSystem _dispatch = default!;
    [Dependency] private NCMedicalBodySystem _medicalBodies = default!;
    [Dependency] private NCWoundProgressionSystem _woundProgression = default!;
    [Dependency] private NCBleedingSystem _bleeding = default!;
    [Dependency] private NCCirculationBloodSystem _blood = default!;
    [Dependency] private NCSystemicSystem _systemic = default!;
    [Dependency] private NCPhysiologySystem _physiology = default!;
    [Dependency] private NCPhysiologySchedulerSystem _scheduler = default!;

    /// <summary>What the autodoc would mend in <paramref name="patient"/> and what it would cost.</summary>
    public NCAutodocPlan BuildPlan(Entity<NCAutodocComponent> autodoc, EntityUid patient)
    {
        return BuildPlan(autodoc.Comp, patient);
    }

    /// <summary>The quote for <paramref name="patient"/> at the prices of <paramref name="prices"/>.</summary>
    public NCAutodocPlan BuildPlan(NCAutodocComponent prices, EntityUid patient)
    {
        var plan = new NCAutodocPlan();
        if (!HasComp<NCMedicalBodyComponent>(patient))
        {
            plan.Status = NCAutodocPatientStatus.Unsupported;
            return plan;
        }

        TryComp<NCPhysiologyComponent>(patient, out var physiology);
        if (physiology != null &&
            (physiology.Irreversible || physiology.Consciousness == NCConsciousnessState.BrainDead))
        {
            plan.Status = NCAutodocPatientStatus.Beyond;
            return plan;
        }

        var items = 0;

        void Add(NCAutodocLineKind kind, int count, long price)
        {
            if (count <= 0 || price <= 0)
                return;

            plan.Lines.Add(new NCAutodocLine(kind, count, price));
            plan.Total += price;
            items += count;
        }

        if (TryComp<NCWoundContainerComponent>(patient, out var wounds))
        {
            var bySeverity = new Dictionary<NCWoundSeverity, int>();
            var infected = 0;
            var foreignBodies = 0;
            foreach (var wound in wounds.Wounds.Values)
            {
                bySeverity[wound.Severity] = bySeverity.GetValueOrDefault(wound.Severity) + 1;
                if (wound.Infection > Threshold || wound.InfectionStage != NCInfectionStage.None)
                    infected++;
                if (wound.EmbeddedObjectId != null)
                    foreignBodies++;
            }

            foreach (var (severity, count) in bySeverity)
                Add(WoundLine(severity), count, count * prices.WoundPrices.GetValueOrDefault(severity));
            Add(NCAutodocLineKind.Infection, infected, infected * prices.InfectionPrice);
            Add(NCAutodocLineKind.ForeignBody, foreignBodies, foreignBodies * prices.ForeignBodyPrice);
        }

        var fractures = 0;
        var softTissue = 0;
        var organs = 0;
        var organShare = 0f;
        foreach (var organ in FleshOrgans(patient))
        {
            if (TryComp<NCBoneComponent>(organ, out var bone) && bone.State != NCBoneState.Intact)
                fractures++;
            if (TryComp<NCTendonComponent>(organ, out var tendon) && (tendon.Ruptured || tendon.Integrity < 1f - Threshold))
                softTissue++;
            if (TryComp<NCJointComponent>(organ, out var joint) && (joint.Dislocated || joint.Stability < 1f - Threshold))
                softTissue++;
            if (TryComp<NCNerveComponent>(organ, out var nerve) &&
                (nerve.NeuralIntegrity < 1f - Threshold || nerve.MotorFunction < 1f - Threshold))
            {
                softTissue++;
            }

            var deficit = OrganDeficit(organ);
            if (deficit > Threshold)
            {
                organs++;
                organShare += deficit;
            }
        }

        Add(NCAutodocLineKind.Fracture, fractures, fractures * prices.FracturePrice);
        Add(NCAutodocLineKind.SoftTissue, softTissue, softTissue * prices.SoftTissuePrice);
        Add(NCAutodocLineKind.Organ, organs, (long) Math.Round(organShare * prices.OrganPrice));

        if (TryComp<NCCirculationComponent>(patient, out var circulation))
        {
            var nominal = _physiology.GetProfile(patient).NominalBloodVolume;
            var loss = nominal > 0f ? 1f - circulation.BloodVolume / nominal : 0f;
            if (loss > BloodThreshold)
                Add(NCAutodocLineKind.Blood, 1, (long) Math.Round(Math.Clamp(loss, 0f, 1f) * prices.BloodPrice));
        }

        var burdens = 0;
        foreach (var channel in Enum.GetValues<NCSystemicChannel>())
        {
            if (_systemic.GetBurden(patient, channel) > SystemicThreshold)
                burdens++;
        }

        Add(NCAutodocLineKind.Systemic, burdens, burdens * prices.SystemicPrice);

        if (physiology != null && physiology.Condition is NCPhysiologicalCondition.ClinicalArrest or
                NCPhysiologicalCondition.Dead)
        {
            Add(NCAutodocLineKind.Revival, 1, prices.RevivalPrice);
        }

        if (items == 0)
        {
            plan.Status = NCAutodocPatientStatus.Healthy;
            return plan;
        }

        plan.Lines.Insert(0, new NCAutodocLine(NCAutodocLineKind.Base, 1, prices.BaseFee));
        plan.Total += prices.BaseFee;
        // However many wounds a fight left, a treatment never costs more than the maximum fee.
        if (prices.MaximumFee > 0 && plan.Total > prices.MaximumFee)
        {
            plan.Lines.Add(new NCAutodocLine(NCAutodocLineKind.Cap, 1, prices.MaximumFee - plan.Total));
            plan.Total = prices.MaximumFee;
        }

        // A Trauma Team subscriber pays less at every autodoc, by the plan's discount.
        if (_dispatch.GetPlan(patient) is { AutodocCoverage: > 0 } subscription)
        {
            var share = Math.Clamp(subscription.AutodocCoverage, 0f, 1f);
            var discount = (long) Math.Round(plan.Total * share, MidpointRounding.AwayFromZero);
            if (discount > 0)
            {
                plan.Lines.Add(new NCAutodocLine(NCAutodocLineKind.SubscriberDiscount,
                    (int) Math.Round(share * 100), -discount));
                plan.Total -= discount;
            }
        }
        plan.Status = NCAutodocPatientStatus.Treatable;
        var duration = prices.BaseDuration + prices.ItemDuration * items;
        plan.Duration = duration > prices.MaximumDuration ? prices.MaximumDuration : duration;
        return plan;
    }

    private static NCAutodocLineKind WoundLine(NCWoundSeverity severity)
    {
        return severity switch
        {
            NCWoundSeverity.Minor => NCAutodocLineKind.WoundMinor,
            NCWoundSeverity.Moderate => NCAutodocLineKind.WoundModerate,
            NCWoundSeverity.Severe => NCAutodocLineKind.WoundSevere,
            NCWoundSeverity.Critical => NCAutodocLineKind.WoundCritical,
            _ => NCAutodocLineKind.WoundCatastrophic,
        };
    }

    /// <summary>The organs of flesh in a body; cyberware is the rippers' business.</summary>
    private List<EntityUid> FleshOrgans(EntityUid patient)
    {
        var organs = new List<EntityUid>();
        if (!TryComp<BodyComponent>(patient, out var body) || body.Organs == null)
            return organs;

        foreach (var organ in body.Organs.ContainedEntities)
        {
            if (!HasComp<NCCyberwareComponent>(organ))
                organs.Add(organ);
        }

        return organs;
    }

    private float OrganDeficit(EntityUid organ)
    {
        var deficit = 0f;
        if (TryComp<NCOrganIntegrityComponent>(organ, out var integrity))
        {
            if (integrity.MaxIntegrity > 0f)
                deficit = MathF.Max(deficit, 1f - integrity.CurrentIntegrity / integrity.MaxIntegrity);
            deficit = MathF.Max(deficit, integrity.Necrosis);
        }

        if (TryComp<NCOrganFunctionComponent>(organ, out var function))
        {
            if (function.BaseCapacity > 0f)
                deficit = MathF.Max(deficit, 1f - function.CurrentCapacity / function.BaseCapacity);
            deficit = MathF.Max(deficit, function.Necrosis);
        }

        return Math.Clamp(deficit, 0f, 1f);
    }

    /// <summary>Mends everything the quote covered.</summary>
    private void Treat(Entity<NCAutodocComponent> autodoc, EntityUid patient)
    {
        Treat(Transform(autodoc).Coordinates, patient);
    }

    /// <summary>Mends everything a quote covers; extracted bullets land at <paramref name="tray"/>.</summary>
    private void Treat(EntityCoordinates tray, EntityUid patient)
    {
        if (!TryComp<NCMedicalBodyComponent>(patient, out var medical))
            return;

        if (TryComp<NCWoundContainerComponent>(patient, out var wounds))
        {
            foreach (var wound in wounds.Wounds.Values)
            {
                ExtractForeignBody(tray, wound);
                if (wound.ClosureState == NCWoundClosureState.Open)
                    wound.ClosureState = NCWoundClosureState.Sutured;
                wound.HealingProgress = 1f;
                wound.ReopenStress = 0f;
                wound.Infection = 0f;
                wound.InfectionStage = NCInfectionStage.None;
                wound.Contamination = 0f;
                wound.Necrosis = 0f;
                wound.ExternalBleedRate = 0f;
                wound.InternalBleedRate = 0f;
            }

            // Closed and fully healed wounds resolve into scars on the next progression step.
            _woundProgression.AdvanceBody(patient, TimeSpan.FromSeconds(1));
        }

        foreach (var organ in FleshOrgans(patient))
            RestoreOrgan(organ);

        _bleeding.ResetBody(patient);
        if (wounds != null)
        {
            foreach (var wound in wounds.Wounds.Values)
                _bleeding.SynchronizeWoundSources(patient, wound);
        }

        _blood.ResetCavities(patient);
        _systemic.ResetBody(patient);
        RemComp<NCTreatmentStateComponent>(patient);
        RemComp<NCEmergencyCareStateComponent>(patient);
        _physiology.ResetBody(patient);
        _blood.SynchronizeSolution(patient);
        _medicalBodies.TryMarkDirty((patient, medical), NCMedicalDirtyDomains.All);
        _scheduler.ProcessNow(patient, TimeSpan.Zero);
        _mobState.UpdateMobState(patient);
    }

    /// <summary>Whether the city has any autodoc at all.</summary>
    public bool AnyAutodoc()
    {
        return EntityQueryEnumerator<NCAutodocComponent>().MoveNext(out _, out _);
    }

    /// <summary>
    /// A Trauma crew treats the patient on the spot where the city has no autodoc: the same quote at the prices of
    /// <paramref name="prices"/>, paid from the patient's account after the plan's <paramref name="coverage"/>.
    /// Returns false when there is nothing to treat or nobody pays; then the crew only stabilises.
    /// </summary>
    public bool TryPayFieldTreatment(EntityUid patient, NCAutodocComponent prices, float coverage, out TimeSpan duration)
    {
        duration = TimeSpan.Zero;
        var plan = BuildPlan(prices, patient);
        if (plan.Status != NCAutodocPatientStatus.Treatable)
            return false;

        var price = (long) Math.Round(plan.Total * (1f - Math.Clamp(coverage, 0f, 1f)));
        if (price > 0)
        {
            if (!_bank.TryGetCharacterAccount(patient, out var account) ||
                !_bank.TryPayService(account, prices.Department, price, Loc.GetString("nc-autodoc-field-service"), null))
            {
                return false;
            }
        }

        duration = plan.Duration;
        _adminLog.Add(LogType.Action, LogImpact.Low,
            $"A Trauma crew started a field treatment of {ToPrettyString(patient):patient} for {price}");
        return true;
    }

    /// <summary>Ends a field treatment: mends what an autodoc would; bullets land at <paramref name="tray"/>.</summary>
    public void FieldTreat(EntityUid patient, EntityCoordinates tray)
    {
        Treat(tray, patient);
    }

    /// <summary>
    /// Field stabilisation by a Trauma crew: bleeding wounds are packed shut (not healed), the blood volume is
    /// brought back to a survivable level and a patient still in clinical death is brought back. The patient
    /// still needs a doctor or an autodoc afterwards. The irreversibly dead are left as they are.
    /// </summary>
    public void Stabilise(EntityUid patient, float minimumBlood = 0.7f)
    {
        if (!TryComp<NCMedicalBodyComponent>(patient, out var medical) ||
            TryComp<NCPhysiologyComponent>(patient, out var physiology) &&
            (physiology.Irreversible || physiology.Consciousness == NCConsciousnessState.BrainDead))
        {
            return;
        }

        if (TryComp<NCWoundContainerComponent>(patient, out var wounds))
        {
            foreach (var wound in wounds.Wounds.Values)
            {
                if (wound.ClosureState == NCWoundClosureState.Open)
                    wound.ClosureState = NCWoundClosureState.TemporarilyClosed;
                wound.ExternalBleedRate = 0f;
                wound.InternalBleedRate = 0f;
            }

            _bleeding.ResetBody(patient);
            foreach (var wound in wounds.Wounds.Values)
                _bleeding.SynchronizeWoundSources(patient, wound);
        }

        _blood.ResetCavities(patient);
        if (physiology is { Condition: NCPhysiologicalCondition.ClinicalArrest or NCPhysiologicalCondition.Dead })
        {
            // Back from clinical death: rhythm, oxygenation and blood volume are reset; the wounds remain.
            _physiology.ResetBody(patient);
        }
        else if (TryComp<NCCirculationComponent>(patient, out var circulation))
        {
            var floor = _physiology.GetProfile(patient).NominalBloodVolume * minimumBlood;
            if (circulation.BloodVolume < floor)
                circulation.BloodVolume = floor;
        }

        _blood.SynchronizeSolution(patient);
        _medicalBodies.TryMarkDirty((patient, medical), NCMedicalDirtyDomains.All);
        _scheduler.ProcessNow(patient, TimeSpan.Zero);
        _mobState.UpdateMobState(patient);
    }

    /// <summary>A bullet or splinter comes out into the autodoc's tray, still carrying its forensic identity.</summary>
    private void ExtractForeignBody(EntityCoordinates tray, NCWoundRecord wound)
    {
        if (wound.EmbeddedObjectId is not { } foreignBodyId)
            return;

        var prototype = wound.EmbeddedObjectEntityPrototype ?? FallbackForeignBody;
        if (_prototypes.HasIndex<EntityPrototype>(prototype))
        {
            var extracted = Spawn(prototype, tray);
            var forensic = EnsureComp<NCExtractedForeignBodyComponent>(extracted);
            forensic.ForeignBodyId = foreignBodyId;
            forensic.SourceProjectilePrototype = wound.SourceProjectilePrototype;
        }

        wound.EmbeddedObjectId = null;
        wound.EmbeddedObjectEntityPrototype = null;
    }

    private void RestoreOrgan(EntityUid organ)
    {
        if (TryComp<NCOrganIntegrityComponent>(organ, out var integrity))
        {
            integrity.CurrentIntegrity = MathF.Max(0f, integrity.MaxIntegrity);
            integrity.FunctionalEfficiency = integrity.MaxIntegrity > 0f ? 1f : 0f;
            integrity.Necrosis = 0f;
        }

        if (TryComp<NCOrganFunctionComponent>(organ, out var function))
        {
            function.CurrentCapacity = MathF.Max(0f, function.BaseCapacity);
            function.Necrosis = 0f;
        }

        if (TryComp<NCBoneComponent>(organ, out var bone))
        {
            bone.State = NCBoneState.Intact;
            bone.Stability = 1f;
            bone.Displacement = 0f;
            bone.OpenFracture = false;
            bone.SecondaryDamageRisk = 0f;
            bone.RequiresFixation = false;
            bone.Splinted = false;
            bone.SplintedAt = TimeSpan.Zero;
        }

        if (TryComp<NCTendonComponent>(organ, out var tendon))
        {
            tendon.Integrity = 1f;
            tendon.Ruptured = false;
        }

        if (TryComp<NCJointComponent>(organ, out var joint))
        {
            joint.Stability = 1f;
            joint.Dislocated = false;
            joint.MovementRestriction = 0f;
            joint.Reduced = false;
        }

        if (TryComp<NCNerveComponent>(organ, out var nerve))
        {
            nerve.NeuralIntegrity = 1f;
            nerve.Sensitivity = 1f;
            nerve.MotorFunction = 1f;
        }
    }
}
