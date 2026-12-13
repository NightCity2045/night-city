// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Content.Shared.Chemistry.Reagent;
using Content.Shared.FixedPoint;
using Robust.Shared.Prototypes;

namespace Content.Shared._NC.Biotechnica;

/// <summary>
/// One batch a Biotechnica processing machine runs: it takes the inputs out of the machine's solution and, after
/// <see cref="Time"/> on power, puts the outputs back into it and/or drops the product next to the machine.
/// </summary>
[Prototype("ncBioProcess")]
public sealed partial class NCBioProcessPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public LocId Name;

    /// <summary>Reagents one batch takes from the machine.</summary>
    [DataField(required: true)]
    public Dictionary<ProtoId<ReagentPrototype>, FixedPoint2> Inputs = new();

    /// <summary>Reagents one batch puts back into the machine.</summary>
    [DataField]
    public Dictionary<ProtoId<ReagentPrototype>, FixedPoint2> Outputs = new();

    /// <summary>What one batch drops next to the machine, if anything.</summary>
    [DataField]
    public EntProtoId? Product;

    [DataField]
    public int ProductCount = 1;

    [DataField]
    public TimeSpan Time = TimeSpan.FromSeconds(60);
}
