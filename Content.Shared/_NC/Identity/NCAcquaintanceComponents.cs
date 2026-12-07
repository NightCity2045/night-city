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

    /// <summary>Server only: the code a photo of this face gives, the same from round to round.</summary>
    [ViewVariables]
    public string Faceprint = string.Empty;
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

/// <summary>
/// A portable ID scanner, as sold at City Hall: used on a person, it reads the identity card they hold or wear and
/// matches it against their retina (eyes uncovered) or fingerprints (bare hands) in the NorCal database, and takes a
/// face code the NCPD records search resolves while the face is uncovered.
/// </summary>
[RegisterComponent]
public sealed partial class NCIdScannerComponent : Component
{
    [DataField]
    public TimeSpan ScanTime = TimeSpan.FromSeconds(2.5);

    [DataField]
    public float Range = 1.5f;
}

/// <summary>
/// A forged SIN card from the street: blank until its first owner writes a name into it, after which it reads like
/// any other SIN card. The NorCal database has no record of its number, so an ID scanner gives it away.
/// </summary>
[RegisterComponent]
public sealed partial class NCForgedIdComponent : Component
{
    [DataField]
    public bool Named;
}

[Serializable, Robust.Shared.Serialization.NetSerializable]
public sealed partial class NCIdScanDoAfterEvent : Content.Shared.DoAfter.SimpleDoAfterEvent;
