// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Robust.Shared.Prototypes;

namespace Content.Shared._NC.Shops;

/// <summary>
/// A shop vending machine: sells its catalog for money taken straight from the buyer's bank account. The stock
/// refills every round.
/// </summary>
[RegisterComponent]
public sealed partial class NCShopComponent : Component
{
    [DataField(required: true)]
    public ProtoId<NCShopCatalogPrototype> Catalog;

    /// <summary>The seller takes cash only, no bank account (street vendors).</summary>
    [DataField]
    public bool CashOnly;
}

/// <summary>Mapping marker where a nearby shop puts goods too big to hand over, like furniture.</summary>
[RegisterComponent]
public sealed partial class NCShopPickupPointComponent : Component
{
    /// <summary>
    /// A vehicle bay: only vehicles are delivered here and only here. The area must be clear before the sale goes
    /// through, and the vehicle stands at its centre facing the bay's way.
    /// </summary>
    [DataField]
    public bool Vehicles;

    /// <summary>Size of the area that must be clear, in tiles, in the bay's own frame.</summary>
    [DataField]
    public System.Numerics.Vector2 Size;

    /// <summary>Centre of that area from the entity, in its own frame.</summary>
    [DataField]
    public System.Numerics.Vector2 Offset;
}
