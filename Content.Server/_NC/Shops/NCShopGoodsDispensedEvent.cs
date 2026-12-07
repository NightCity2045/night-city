// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

namespace Content.Server._NC.Shops;

/// <summary>Raised on goods a shop has just sold and handed out, so their own systems can tie them to the buyer.</summary>
[ByRefEvent]
public readonly record struct NCShopGoodsDispensedEvent(EntityUid Buyer);

/// <summary>
/// Raised before a shop charges for goods; a handler that sets <see cref="Error"/> (a locale id) stops the sale.
/// </summary>
[ByRefEvent]
public record struct NCShopPurchaseAttemptEvent(EntityUid Buyer, Robust.Shared.Prototypes.EntProtoId Item)
{
    public string? Error;
}
