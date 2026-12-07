// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Robust.Shared.Audio;
using Robust.Shared.Prototypes;

namespace Content.Shared._NC.Vehicle.Prototypes;

/// <summary>
/// How an engine sounds: real recordings at a few steady engine speeds, played as loops that the client blends by
/// the engine's RPM and pitches between, with a set heard from inside the car and one heard outside.
/// </summary>
[Prototype("ncVehicleEngineSound")]
public sealed partial class NCVehicleEngineSoundPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>Loops heard outside the car, by the RPM they were recorded at, ascending.</summary>
    [DataField(required: true)]
    public List<NCVehicleEngineSoundLayer> Exterior = new();

    /// <summary>Loops heard by the people in the car, by the RPM they were recorded at, ascending.</summary>
    [DataField(required: true)]
    public List<NCVehicleEngineSoundLayer> Interior = new();

    /// <summary>Heard when the engine dies or is switched off.</summary>
    [DataField]
    public SoundSpecifier? StopExterior;

    [DataField]
    public SoundSpecifier? StopInterior;

    /// <summary>Volume of the engine at idle with no throttle, in decibels.</summary>
    [DataField]
    public float IdleVolume = -6f;

    /// <summary>Added at full throttle: an engine under load is louder than one revving free.</summary>
    [DataField]
    public float LoadVolume = 4f;

    /// <summary>Added from idle up to the top loop's RPM: a fast engine is louder.</summary>
    [DataField]
    public float RpmVolume = 5f;

    /// <summary>Added for the people in the car, who hear the engine through the bulkhead.</summary>
    [DataField]
    public float InteriorVolume = -3f;

    /// <summary>A loop is never pitched outside these bounds of its recorded speed.</summary>
    [DataField]
    public float MinPitch = 0.6f;

    [DataField]
    public float MaxPitch = 1.6f;

    /// <summary>How far away the engine can be heard, in tiles.</summary>
    [DataField]
    public float Range = 24f;
}

[DataDefinition]
public sealed partial class NCVehicleEngineSoundLayer
{
    [DataField(required: true)]
    public float Rpm;

    [DataField(required: true)]
    public SoundSpecifier Sound = default!;
}
