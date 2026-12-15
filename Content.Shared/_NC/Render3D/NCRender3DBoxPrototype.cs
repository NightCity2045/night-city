using Robust.Shared.Prototypes;

namespace Content.Shared._NC.Render3D;

/// <summary>
///     Standing things the 3D view draws as a solid box (crates, lockers, vending machines) instead of a flat card. Their
///     sprite is a three-quarter picture: the top strip shows the lid seen from above, the rest the front. The box takes
///     its front face from the front part and its lid from the top strip; the sides and the back reuse the front art,
///     darker. The nearest matching ancestor wins.
/// </summary>
[Prototype("ncRender3DBox")]
public sealed partial class NCRender3DBoxPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>
    ///     Entity prototypes (abstract ones included, so plain ids rather than <see cref="EntProtoId"/>) whose descendants
    ///     are drawn as this box.
    /// </summary>
    [DataField(required: true)]
    public List<string> Parents = new();

    /// <summary>Share of the sprite's height, from the top, that is the lid seen from above.</summary>
    [DataField]
    public float Top = 0.3f;

    /// <summary>Share of the sprite's width the box takes (the art seldom fills the whole tile).</summary>
    [DataField]
    public float Width = 0.84f;

    /// <summary>Depth of the box, front to back, in tiles.</summary>
    [DataField]
    public float Depth = 0.7f;

    /// <summary>
    ///     Height of the box in tiles. 0 takes it from the picture (the front part of the sprite at one pixel per pixel);
    ///     big three-quarter pictures (a shelf drawn three tiles tall) are squeezed to fit under a one tile ceiling.
    /// </summary>
    [DataField]
    public float Height;
}
