// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Robust.Shared.Serialization;

namespace Content.Shared._NC.Shops;

[Serializable, NetSerializable]
public enum NCShopUiKey : byte
{
    Key,
}

/// <summary>One line of the shop: catalog index, item prototype, price and what is left this round.</summary>
[Serializable, NetSerializable]
public sealed record NCShopLine(int Index, string Item, int Price, int Stock, bool Vehicle = false);

[Serializable, NetSerializable]
public sealed class NCShopUiState(string catalog, bool hasAccount, long balance, List<NCShopLine> lines, long cash = 0, bool cashOnly = false, string? department = null) : BoundUserInterfaceState
{
    /// <summary>The catalog prototype, for its name.</summary>
    public readonly string Catalog = catalog;
    public readonly bool HasAccount = hasAccount;
    public readonly long Balance = balance;
    public readonly List<NCShopLine> Lines = lines;

    /// <summary>Cash the buyer carries.</summary>
    public readonly long Cash = cash;

    /// <summary>The seller takes cash only (a street vendor has no bank terminal).</summary>
    public readonly bool CashOnly = cashOnly;

    /// <summary>Name of the department whose budget pays (a department's supply machine), else null.</summary>
    public readonly string? Department = department;
}

[Serializable, NetSerializable]
public sealed class NCShopBuyMessage(int index, bool cash = false) : BoundUserInterfaceMessage
{
    public readonly int Index = index;

    /// <summary>Pay in cash from what the buyer carries instead of from the bank account.</summary>
    public readonly bool Cash = cash;
}
