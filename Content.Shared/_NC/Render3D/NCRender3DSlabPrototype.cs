using Robust.Shared.Prototypes;

namespace Content.Shared._NC.Render3D;

/// <summary>
///     Things drawn from above in the 2D game (cars, AV hulls) that the 3D view extrudes into a solid slab: the sprite is
///     the roof, and every opaque pixel is a column down to the floor, so the sides follow the outline of the picture.
///     The slab turns with the entity. The nearest matching ancestor wins.
/// </summary>
[Prototype("ncRender3DSlab")]
public sealed partial class NCRender3DSlabPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>Entity prototypes (abstract ones included) whose descendants are drawn as this slab.</summary>
    [DataField(required: true)]
    public List<string> Parents = new();

    /// <summary>Height of the roof above the floor, in tiles.</summary>
    [DataField]
    public float Height = 0.45f;
}
