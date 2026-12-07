// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.Server._NC.StreetLife;

/// <summary>
/// A passer-by or a street vendor of the street life (<see cref="NCStreetLifeSystem"/>): dressed from its
/// wardrobe when it appears, it walks the streets, puts its hands up at a gun, runs from gunfire and leaves when
/// nobody is near.
/// </summary>
[RegisterComponent, Access(typeof(NCStreetLifeSystem))]
public sealed partial class NCPedestrianComponent : Component
{
    /// <summary>Clothes to pick from, by inventory slot; one item per slot.</summary>
    [DataField]
    public Dictionary<string, List<EntProtoId>> Wardrobe = new();

    /// <summary>The chance that a slot of the wardrobe is worn at all (slots not listed are always worn).</summary>
    [DataField]
    public Dictionary<string, float> WardrobeChance = new();

    /// <summary>A vendor stands at its stall and sells from its shop instead of walking.</summary>
    [DataField]
    public bool Vendor;

    [ViewVariables]
    public NCPedestrianState State;

    [ViewVariables]
    public TimeSpan StateUntil;

    /// <summary>Whom the passer-by fears: the one aiming at it, the shooter it runs from.</summary>
    [ViewVariables]
    public EntityUid? Threat;

    [ViewVariables]
    public MapCoordinates? Destination;

    /// <summary>The walk ends at a door: the passer-by goes inside there.</summary>
    [ViewVariables]
    public bool GoingInside;

    [ViewVariables]
    public TimeSpan NextLine;

    /// <summary>The cash in its pocket, until somebody takes it.</summary>
    [ViewVariables]
    public EntityUid? Wallet;

    /// <summary>Those already reported to the police for robbing it.</summary>
    [ViewVariables]
    public HashSet<EntityUid> Robbers = new();
}

public enum NCPedestrianState : byte
{
    Walking,
    HandsUp,
    Fleeing,
}
