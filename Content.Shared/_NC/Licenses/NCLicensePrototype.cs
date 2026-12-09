// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Robust.Shared.Prototypes;

namespace Content.Shared._NC.Licenses;

/// <summary>
/// A licence City Hall issues against a SIN or CIN: weapons, explosives, driving, flying. It belongs to the
/// character, not to the card, and lasts for <see cref="Duration"/> of active world time (none: for good).
/// </summary>
[Prototype("ncLicense")]
public sealed partial class NCLicensePrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public LocId Name;

    [DataField(required: true)]
    public LocId Description;

    [DataField(required: true)]
    public int Price;

    /// <summary>How long a licence lasts in active world time; null for good.</summary>
    [DataField]
    public TimeSpan? Duration;

    /// <summary>The fine added at an arrest for carrying or using what this licence covers without it.</summary>
    [DataField]
    public int Fine = 500;

    /// <summary>The article the fine is booked under.</summary>
    [DataField(required: true)]
    public LocId Article;

    [DataField]
    public int Priority;
}
