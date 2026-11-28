// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._NC.Corporations.Supply;

/// <summary>Supply terminal: the corporation head orders goods here. Who may use it is set by its access reader.</summary>
[RegisterComponent]
public sealed partial class NCCorpSupplyConsoleComponent : Component
{
    [DataField(required: true)]
    public ProtoId<NCCorpSupplyCatalogPrototype> Catalog;
}

/// <summary>A 5x5 landing pad where the corporation's cargo AV sets down.</summary>
[RegisterComponent]
public sealed partial class NCCorpSupplyPadComponent : Component
{
    [DataField(required: true)]
    public ProtoId<NCCorpSalesPrototype> Corporation;
}

[Serializable, NetSerializable]
public enum NCCorpSupplyShipPhase : byte
{
    Arriving,
    Landed,

    /// <summary>The cargo doors are open and the crates come out.</summary>
    Unloading,
    Departing,
}

/// <summary>
/// The cargo AV over a landing pad. It flies in, waits until someone unloads it with a click, and flies away.
/// The client animates the flight from <see cref="Phase"/> and <see cref="PhaseStart"/>.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class NCCorpSupplyShipComponent : Component
{
    public static readonly TimeSpan ArrivalTime = TimeSpan.FromSeconds(5);
    public static readonly TimeSpan DepartureTime = TimeSpan.FromSeconds(4);
    public static readonly TimeSpan UnloadTime = TimeSpan.FromSeconds(2);

    [DataField]
    public SoundSpecifier? LandingSound;

    [DataField]
    public SoundSpecifier? DoorsSound;

    [DataField]
    public SoundSpecifier? UnloadSound;

    [DataField]
    public SoundSpecifier? TakeoffSound;

    [DataField, AutoNetworkedField]
    public NCCorpSupplyShipPhase Phase;

    [DataField, AutoNetworkedField]
    public TimeSpan PhaseStart;
}

[Serializable, NetSerializable]
public enum NCCorpSupplyVisualLayers : byte
{
    Shadow,
    Dust,
    Body,
    Livery,
    Fans,
    Doors,
    Glow,
    Lights,
}
