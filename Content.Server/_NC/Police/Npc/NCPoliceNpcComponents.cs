// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

namespace Content.Server._NC.Police.Npc;

/// <summary>An NPC officer sent after a wanted character (<see cref="NCPoliceNpcSystem"/>).</summary>
[RegisterComponent]
public sealed partial class NCPoliceOfficerComponent : Component
{
    /// <summary>Profile of the character the officer was sent after.</summary>
    [ViewVariables]
    public int Suspect;
}

/// <summary>Mapper-placed: where the NPC police puts the people it arrests.</summary>
[RegisterComponent]
public sealed partial class NCPoliceHoldingCellComponent : Component;

/// <summary>Mapper-placed: where a detainee walks out once their time in the cell is up.</summary>
[RegisterComponent]
public sealed partial class NCPoliceReleasePointComponent : Component;
