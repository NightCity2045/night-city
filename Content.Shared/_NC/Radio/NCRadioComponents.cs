// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Shared.CartridgeLoader;
using Robust.Shared.GameStates;
using Robust.Shared.Serialization;

namespace Content.Shared._NC.Radio;

/// <summary>
/// A corporate encryption key with a cipher. Once its organization changes the cipher, a key still on the old one
/// falls silent on the organization's band: it neither sends nor receives there.
/// </summary>
[RegisterComponent]
public sealed partial class NCRadioKeyComponent : Component
{
    /// <summary>The bank department whose band this key opens and whose managers change the cipher.</summary>
    [DataField(required: true)]
    public string Organization = string.Empty;

    /// <summary>The cipher the key carries; null for a key that left the factory before any change.</summary>
    [DataField]
    public string? Cipher;
}

/// <summary>
/// The private line of a PDA: a code set in the PDA program. Whoever carries the PDA in hand or in the ID slot
/// speaks on the private line channel to every PDA tuned to the same code and hears them.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class NCPrivateLineComponent : Component
{
    public const int MaximumCode = 24;

    [DataField, AutoNetworkedField]
    public string? Code;
}

/// <summary>The private line PDA program.</summary>
[RegisterComponent]
public sealed partial class NCPrivateLineCartridgeComponent : Component;

[Serializable, NetSerializable]
public sealed class NCPrivateLineUiState(string? code) : BoundUserInterfaceState
{
    public readonly string? Code = code;
}

/// <summary>Tunes the PDA's private line to a code; an empty code switches it off.</summary>
[Serializable, NetSerializable]
public sealed class NCPrivateLineSetMessage(string code) : CartridgeMessageEvent
{
    public readonly string Code = code;
}
