// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Shared._NC.Bank;
using Content.Shared._NC.Medical.Wounds;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._NC.Medical.Autodoc;

/// <summary>
/// A clinic autodoc: the patient lies in it, it quotes a price for what it can mend and, once paid, mends it over
/// time. It closes wounds (they still scar), sets bones, repairs soft tissue and organs, restores blood, clears
/// infection and systemic burdens and brings back a patient still in clinical death. It never touches cyberware,
/// missing limbs, drugs and dependence or humanity, and it refuses the irreversibly dead.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class NCAutodocComponent : Component
{
    /// <summary>The organisation the fee goes to.</summary>
    [DataField]
    public ProtoId<NCBankDepartmentPrototype> Department = "MedicalNC";

    [DataField]
    public long BaseFee = 100;

    [DataField]
    public Dictionary<NCWoundSeverity, long> WoundPrices = new()
    {
        [NCWoundSeverity.Minor] = 10,
        [NCWoundSeverity.Moderate] = 25,
        [NCWoundSeverity.Severe] = 50,
        [NCWoundSeverity.Critical] = 90,
        [NCWoundSeverity.Catastrophic] = 150,
    };

    /// <summary>Per infected wound.</summary>
    [DataField]
    public long InfectionPrice = 30;

    /// <summary>Per bullet or splinter taken out.</summary>
    [DataField]
    public long ForeignBodyPrice = 20;

    /// <summary>Per damaged bone.</summary>
    [DataField]
    public long FracturePrice = 100;

    /// <summary>Per torn tendon, damaged joint or nerve.</summary>
    [DataField]
    public long SoftTissuePrice = 30;

    /// <summary>For a destroyed organ; a damaged one pays its share of the damage.</summary>
    [DataField]
    public long OrganPrice = 150;

    /// <summary>For a full blood volume; a partial loss pays its share.</summary>
    [DataField]
    public long BloodPrice = 300;

    /// <summary>Per systemic burden cleared (toxins, hypoxia, sepsis and the like).</summary>
    [DataField]
    public long SystemicPrice = 50;

    /// <summary>For bringing a patient back from clinical death.</summary>
    [DataField]
    public long RevivalPrice = 500;

    /// <summary>No treatment costs more than this, however many wounds a fight left.</summary>
    [DataField]
    public long MaximumFee = 2500;

    [DataField]
    public TimeSpan BaseDuration = TimeSpan.FromSeconds(20);

    /// <summary>Added for every item of the treatment.</summary>
    [DataField]
    public TimeSpan ItemDuration = TimeSpan.FromSeconds(4);

    [DataField]
    public TimeSpan MaximumDuration = TimeSpan.FromSeconds(120);

    /// <summary>A treatment is running: the patient cannot be taken out.</summary>
    [DataField, AutoNetworkedField]
    public bool Active;

    /// <summary>The patient under treatment.</summary>
    [ViewVariables]
    public EntityUid? Patient;

    /// <summary>Treatment time left; it only runs while the autodoc is powered.</summary>
    [ViewVariables]
    public TimeSpan Remaining;

    [ViewVariables]
    public TimeSpan Duration;

    /// <summary>What was paid, refunded if the treatment is cut short.</summary>
    [ViewVariables]
    public long Paid;
}
