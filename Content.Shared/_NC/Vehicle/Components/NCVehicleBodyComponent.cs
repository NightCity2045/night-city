// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Numerics;
using Content.Shared._NC.Combat.Physical;
using Content.Shared.Damage;
using Content.Shared.Damage.Prototypes;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._NC.Vehicle.Components;

/// <summary>Independent crumple zones; there is deliberately no combined vehicle hit-point pool.</summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState(raiseAfterAutoHandleState: true)]
public sealed partial class NCVehicleBodyComponent : Component
{
    [DataField(required: true)] public Dictionary<string, NCVehicleBodyZone> Zones = new();
    [DataField, AutoNetworkedField] public Dictionary<string, float> Deformation = new();
    [DataField, AutoNetworkedField] public bool AirbagsDeployed;
    [AutoNetworkedField] public bool Burning;
    [DataField] public float WeaponEnergyPerDamage = 2000;
    [DataField] public float PedestrianTransfer = 1;
    /// <summary>Minimum chassis point speed that can count as the vehicle striking a pedestrian.</summary>
    [DataField] public float MinimumPedestrianImpactSpeed = 2.5f;
    [DataField] public float AirbagDeltaV = 7;
    [DataField] public float AirbagTransfer = 0.65f;
    [DataField] public float ModerateImpactDeltaV = 8;
    [DataField] public float SevereImpactDeltaV = 15;
    [DataField] public float CatastrophicDeltaV = 15;
    [DataField] public float MaximumModuleDamagePerImpact = 0.45f;
    [DataField] public float RolloverAcceleration = 14;
    [DataField] public float RolloverMinimumSpeed = 5;
    [DataField] public float RolloverGraceSeconds = 0.35f;
    [DataField] public float RolloverHandbrakeThreshold = 0.1f;
    [DataField] public float FireIgnitionTemperature = 423.15f;
    [DataField] public float FirePartWearPerSecond = 0.005f;
    [DataField] public HashSet<string> FireDamageSlots = new();
    [DataField] public DamageSpecifier CabinFireDamage = new();
    [DataField] public ProtoId<DamageTypePrototype> PenetratingDamageType = "Piercing";
    [DataField(required: true)] public float MinimumImpactSpeed;
    [DataField(required: true)] public float BeltTransfer;
    [DataField(required: true)] public float UnbeltedTransfer;
    [DataField(required: true)] public float InjuryThreshold;
    [DataField(required: true)] public float TraumaPerDeltaV;
    [DataField(required: true)] public float MaximumTrauma;

    /// <summary>How occupants are hurt by a crash into the front of the vehicle.</summary>
    [DataField] public ProtoId<NCBodyImpactPatternPrototype> FrontInjury = "NCCrashFront";
    [DataField] public ProtoId<NCBodyImpactPatternPrototype> RearInjury = "NCCrashRear";
    [DataField] public ProtoId<NCBodyImpactPatternPrototype> LeftInjury = "NCCrashLeft";
    [DataField] public ProtoId<NCBodyImpactPatternPrototype> RightInjury = "NCCrashRight";
    /// <summary>How occupants are hurt when the vehicle lands from a height.</summary>
    [DataField] public ProtoId<NCBodyImpactPatternPrototype> LandingInjury = "NCCrashLanding";
    /// <summary>How occupants are hurt when the roof strikes a ceiling.</summary>
    [DataField] public ProtoId<NCBodyImpactPatternPrototype> RoofInjury = "NCCrashRoof";

    /// <summary>Squared landing speed the suspension soaks up without harm; a one-floor drop is about 19.6.</summary>
    [DataField] public float LandingThreshold = 25;
    /// <summary>Share of the landing energy taken by the underbody; the rest goes into the suspension.</summary>
    [DataField] public float LandingUnderbodyShare = 0.4f;
    /// <summary>Landing energy that wears a suspension part out completely.</summary>
    [DataField] public float LandingSuspensionCapacity = 4000;
    /// <summary>Share of a vertical jolt that reaches the occupants; seat belts do not help against it.</summary>
    [DataField] public float VerticalTransfer = 1.6f;
    [DataField] public string LandingZone = "underbody";
    /// <summary>How much harder than a falling person the vehicle hits whoever it lands on.</summary>
    [DataField] public float FallOnTargetMultiplier = 6;
    [DataField] public string RoofZone = "roof";

    /// <summary>Delta-V reaching an occupant that leaves them dazed, unable to drive for a moment.</summary>
    [DataField] public float DazeDeltaV = 9;
    [DataField] public float DazeSecondsPerDeltaV = 0.25f;
    [DataField] public float MaximumDazeSeconds = 5;

    /// <summary>How a pedestrian is hurt; the stages climb from the legs to the torso and head with speed.</summary>
    [DataField] public ProtoId<NCBodyImpactPatternPrototype> PedestrianInjury = "NCPedestrianHit";
    [DataField] public float PedestrianInjuryThreshold = 1.5f;
    [DataField] public float PedestrianTraumaPerDeltaV = 4;
    [DataField] public float PedestrianMaximumTrauma = 120;
    /// <summary>Delta-V that takes a pedestrian off their feet.</summary>
    [DataField] public float PedestrianKnockdownDeltaV = 3;
    [DataField] public float PedestrianKnockdownSecondsPerDeltaV = 0.4f;
    [DataField] public float PedestrianMaximumKnockdownSeconds = 6;
    /// <summary>Tiles a pedestrian is thrown along the hit per unit of delta-V.</summary>
    [DataField] public float PedestrianThrowPerDeltaV = 0.25f;
    [DataField] public float PedestrianMaximumThrow = 5;
}

[DataDefinition]
public sealed partial class NCVehicleBodyZone
{
    [DataField(required: true)] public LocId Name;
    [DataField(required: true)] public Vector2 Position;
    [DataField(required: true)] public float EnergyCapacity;
    [DataField(required: true)] public float ModuleEnergyCapacity;
    [DataField] public bool Exterior = true;
    [DataField] public HashSet<string> ProtectedSlots = new();
    [DataField] public float CabinDamageTransfer;
    [DataField] public HashSet<string> ExposedSeats = new();
}
