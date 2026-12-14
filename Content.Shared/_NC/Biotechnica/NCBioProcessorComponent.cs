// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Content.Shared._NC.Skill;
using Robust.Shared.Prototypes;

namespace Content.Shared._NC.Biotechnica;

/// <summary>
/// A Biotechnica processing machine (fermenter, still, protein vat, food processor, organ bioreactor). Reagents are
/// poured into its solution; while powered it runs batches of the chosen process, or of the first one whose inputs it
/// holds.
/// </summary>
[RegisterComponent]
public sealed partial class NCBioProcessorComponent : Component
{
    [DataField]
    public string Solution = "process";

    [DataField(required: true)]
    public List<ProtoId<NCBioProcessPrototype>> Processes = new();

    /// <summary>
    /// The process picked from the machine's verbs. A machine with a skill runs nothing until someone with the skill
    /// picks one.
    /// </summary>
    [DataField]
    public ProtoId<NCBioProcessPrototype>? Selected;

    /// <summary>Picking a process needs this skill.</summary>
    [DataField]
    public ProtoId<NCSkillPrototype>? RequiredSkill;

    [ViewVariables]
    public ProtoId<NCBioProcessPrototype>? ActiveProcess;

    [ViewVariables]
    public TimeSpan Progress;
}
