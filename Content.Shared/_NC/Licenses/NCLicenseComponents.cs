// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._NC.Licenses;

/// <summary>
/// An item that needs a licence to carry: sniper and heavy weapons and launchers (automatic guns and grenades are
/// recognised without it).
/// </summary>
[RegisterComponent]
public sealed partial class NCLicensedItemComponent : Component
{
    [DataField(required: true)]
    public ProtoId<NCLicensePrototype> License;
}

/// <summary>The City Hall licence terminal: buys and renews licences against the user's SIN or CIN.</summary>
[RegisterComponent]
public sealed partial class NCLicenseTerminalComponent : Component;

[Serializable, NetSerializable]
public enum NCLicenseTerminalUiKey : byte
{
    Key,
}

/// <summary>One licence as the terminal shows it to the user.</summary>
[Serializable, NetSerializable]
public sealed record NCLicenseLine(string License, int Price, bool Held, int MinutesLeft);

[Serializable, NetSerializable]
public sealed class NCLicenseTerminalState(string? holder, long balance, List<NCLicenseLine> lines) : BoundUserInterfaceState
{
    /// <summary>The name on the user's own valid SIN or CIN, or null when they carry none.</summary>
    public readonly string? Holder = holder;
    public readonly long Balance = balance;
    public readonly List<NCLicenseLine> Lines = lines;
}

[Serializable, NetSerializable]
public sealed class NCLicenseBuyMessage(string license) : BoundUserInterfaceMessage
{
    public readonly string License = license;
}
