// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Shared.Tools;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._NC.Vehicle.Components;

/// <summary>
/// Physical key authorization and registration. A registered car belongs to a character, not a body: the owner's
/// character id and the car's own id outlive the round, so the car and its keys come back with the next one.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class NCVehicleAccessComponent : Component
{
    [DataField, AutoNetworkedField] public bool Registered;
    /// <summary>The owner's body this round, once they have been near the car; null until then.</summary>
    [DataField, AutoNetworkedField] public new EntityUid? Owner;
    /// <summary>The car's own id, kept across rounds; keys name it.</summary>
    [DataField, AutoNetworkedField] public Guid VehicleId;
    /// <summary>The owning character's profile id, kept across rounds.</summary>
    [DataField] public int? OwnerCharacter;
    /// <summary>The owning character's name when it was registered, shown while the owner is away.</summary>
    [DataField] public string? OwnerName;
    [DataField, AutoNetworkedField] public uint KeyGeneration;
    [DataField, AutoNetworkedField] public bool Hotwired;
    [DataField, AutoNetworkedField] public int SalePrice = -1;
    [DataField, AutoNetworkedField] public uint SaleRevision;
    [DataField] public EntProtoId KeyPrototype = "NCVehicleKey";
    [DataField] public int MaximumSalePrice = 1000000;
    [DataField] public float InteractionRange = 3;
    [DataField] public float MaximumServiceSpeed = 0.1f;
    [DataField] public float BreakLockSeconds = 30;
    [DataField] public float HotwireSeconds = 45;
    [DataField] public ProtoId<ToolQualityPrototype> BreakLockTool = "Prying";
    [DataField] public ProtoId<ToolQualityPrototype> HotwireTool = "Cutting";
}

/// <summary>A carried key names a car by its lasting id and a revocable lock generation, never a prototype.</summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class NCVehicleKeyComponent : Component
{
    [DataField, AutoNetworkedField] public EntityUid? Vehicle;
    /// <summary>The car's lasting id; the entity reference does not survive a round, this does.</summary>
    [DataField, AutoNetworkedField] public Guid VehicleId;
    [DataField, AutoNetworkedField] public uint Generation;
}
