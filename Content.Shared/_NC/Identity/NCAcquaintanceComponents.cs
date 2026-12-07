// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Robust.Shared.GameStates;

namespace Content.Shared._NC.Identity;

/// <summary>
/// On the body of a player character. Others see such a body as a stranger ("young man") unless they have been told
/// a name; nothing about the character is sent to clients, only that the body is a character.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class NCPlayerCharacterComponent : Component
{
    /// <summary>Server only: the character's profile id.</summary>
    [ViewVariables]
    public int CharacterId;
}

/// <summary>
/// On a player character's body: the names this character knows the people around by, keyed by their bodies. Only
/// the owning player receives it.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class NCAcquaintancesComponent : Component
{
    public override bool SendOnlyToOwner => true;

    [AutoNetworkedField]
    public Dictionary<NetEntity, string> Names = new();
}
