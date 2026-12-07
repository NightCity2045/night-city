// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Shared._NC.Vehicle.Prototypes;
using Robust.Shared.Prototypes;

namespace Content.Shared._NC.Vehicle.Components;

/// <summary>The car's engine sound, played by the client from the networked engine speed and throttle.</summary>
[RegisterComponent]
public sealed partial class NCVehicleEngineSoundComponent : Component
{
    [DataField(required: true)]
    public ProtoId<NCVehicleEngineSoundPrototype> Sound;
}
