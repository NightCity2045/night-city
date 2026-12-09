// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Robust.Shared.Prototypes;

namespace Content.Shared._NC.Shops;

/// <summary>What a shop vending machine sells: items, prices and how many of each it holds per round.</summary>
[Prototype("ncShopCatalog")]
public sealed partial class NCShopCatalogPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public LocId Name;

    [DataField(required: true)]
    public List<NCShopEntry> Entries = new();

    /// <summary>A licensed shop: the guns it sells are registered to the buyer, so NCPD can trace them.</summary>
    [DataField]
    public bool RegistersWeapons;
}

/// <summary>A tab of a shop window: goods of one kind, shown in priority order.</summary>
[Prototype("ncShopCategory")]
public sealed partial class NCShopCategoryPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public LocId Name;

    /// <summary>Lower comes first among a shop's tabs.</summary>
    [DataField]
    public int Priority;
}

[DataDefinition]
public sealed partial class NCShopEntry
{
    [DataField(required: true)]
    public EntProtoId Item;

    /// <summary>The tab the line is shown under.</summary>
    [DataField(required: true)]
    public ProtoId<NCShopCategoryPrototype> Category;

    [DataField(required: true)]
    public int Price;

    /// <summary>How many the machine holds at the start of every round; a negative stock never runs out.</summary>
    [DataField]
    public int Stock = 5;
}
