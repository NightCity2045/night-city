// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Robust.Shared.Map;

namespace Content.Shared._NC.Pointing;

/// <summary>Raised on a person who pointed at a floor tile (Shift + middle mouse) rather than at an entity.</summary>
[ByRefEvent]
public readonly record struct NCPointedAtTileEvent(EntityCoordinates Coordinates);
