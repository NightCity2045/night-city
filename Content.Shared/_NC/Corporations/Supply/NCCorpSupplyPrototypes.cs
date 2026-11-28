// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Robust.Shared.Prototypes;

namespace Content.Shared._NC.Corporations.Supply;

/// <summary>
/// What a corporation can order from its suppliers. Orders are paid from the field department account and come
/// by cargo AV to the corporation's landing pad after <see cref="LeadTime"/>.
/// </summary>
[Prototype("ncCorpSupplyCatalog")]
public sealed partial class NCCorpSupplyCatalogPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public ProtoId<NCCorpSalesPrototype> Corporation;

    /// <summary>Locked crate the goods are packed in; only the corporation's staff open it.</summary>
    [DataField(required: true)]
    public EntProtoId Crate;

    /// <summary>The cargo AV in the corporation's livery.</summary>
    [DataField(required: true)]
    public EntProtoId Ship;

    /// <summary>Packs one crate holds.</summary>
    [DataField]
    public int CrateCapacity = 6;

    /// <summary>Most packs in one order.</summary>
    [DataField]
    public int MaximumPacks = 30;

    [DataField]
    public TimeSpan LeadTime = TimeSpan.FromMinutes(3);

    [DataField(required: true)]
    public List<NCCorpSupplyEntry> Entries = [];
}

/// <summary>One line of a supply catalog: a pack of <see cref="Amount"/> items for <see cref="Price"/>.</summary>
[DataDefinition]
public sealed partial class NCCorpSupplyEntry
{
    [DataField(required: true)]
    public EntProtoId Item;

    [DataField]
    public int Amount = 1;

    [DataField(required: true)]
    public long Price;

    [DataField(required: true)]
    public LocId Category;
}
