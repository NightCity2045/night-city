// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using System.Numerics;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._NC.City.Map;

/// <summary>Which toggle of the city map a place belongs to.</summary>
[Serializable, NetSerializable]
public enum NCMapPlaceLayer : byte
{
    Shops,
    Services,
    Organizations,
    Underworld,
}

/// <summary>
/// A kind of place shown on the city map (a gun store, a fixer, an office): its name, the layer it is toggled
/// with and the glyph it is drawn with.
/// </summary>
[Prototype("ncMapPlaceKind")]
public sealed partial class NCMapPlaceKindPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>What the place is, also its label when the place has none of its own.</summary>
    [DataField(required: true)]
    public LocId Name;

    [DataField(required: true)]
    public NCMapPlaceLayer Layer;

    /// <summary>One or two characters drawn on the place's badge.</summary>
    [DataField(required: true)]
    public string Glyph = "?";

    [DataField]
    public Color Color = Color.White;

    /// <summary>A small, common place (a cash machine) shown only once the map is zoomed in.</summary>
    [DataField]
    public bool Detail;
}

/// <summary>Marks an entity as a place on the city map, so everyone finds the shop, the fixer or the office.</summary>
[RegisterComponent]
public sealed partial class NCMapPlaceComponent : Component
{
    [DataField(required: true)]
    public ProtoId<NCMapPlaceKindPrototype> Kind;

    /// <summary>The place's own label (an office's organization); without one the entity's name, or the kind's.</summary>
    [DataField]
    public LocId? Label;

    /// <summary>Label with the entity's own name (a fixer, a buyer) rather than the kind's.</summary>
    [DataField]
    public bool UseName;
}

/// <summary>
/// A place sent with the city map snapshot. <see cref="Label"/> is a locale id resolved by the client;
/// <see cref="Name"/> is a proper name shown as is; with neither, the kind's name labels it.
/// </summary>
[Serializable, NetSerializable]
public sealed record NCCityMapPlace(string Kind, string Label, string Name, string NetworkId, int Z, Vector2 Position);
