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

    /// <summary>Height of the slab's underside above the floor, in tiles: the gap a car's body leaves over the road.</summary>
    [DataField]
    public float Clearance;

    /// <summary>Draws the wheels of a car's handling under the slab, the steered ones turned with the steering.</summary>
    [DataField]
    public bool Wheels;

    /// <summary>Height of a wheel, in tiles (a car of the half-scale city is drawn smaller than its tyres' real size).</summary>
    [DataField]
    public float WheelHeight = 0.26f;

    /// <summary>Length of a wheel along the car, in tiles.</summary>
    [DataField]
    public float WheelLength = 0.36f;

    /// <summary>Width of a tyre, in tiles.</summary>
    [DataField]
    public float WheelWidth = 0.16f;
}
