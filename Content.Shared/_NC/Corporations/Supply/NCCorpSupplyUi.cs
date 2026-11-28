// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._NC.Corporations.Supply;

[Serializable, NetSerializable]
public enum NCCorpSupplyUiKey : byte
{
    Key,
}

[Serializable, NetSerializable]
public enum NCCorpSupplyOrderStatus : byte
{
    /// <summary>The supplier is packing the order.</summary>
    Preparing,

    /// <summary>Ready, waiting for the landing pad to be free.</summary>
    Waiting,

    /// <summary>The cargo AV is on its way or on the pad.</summary>
    Arrived,
}

[Serializable, NetSerializable]
public sealed record NCCorpSupplyOrderView(int Id, NCCorpSupplyOrderStatus Status, TimeSpan ReadyIn, long Cost, int Packs, int Crates);

[Serializable, NetSerializable]
public sealed class NCCorpSupplyUiState(
    ProtoId<NCCorpSupplyCatalogPrototype> catalog,
    long balance,
    bool padFound,
    List<NCCorpSupplyOrderView> orders) : BoundUserInterfaceState
{
    public readonly ProtoId<NCCorpSupplyCatalogPrototype> Catalog = catalog;
    public readonly long Balance = balance;
    public readonly bool PadFound = padFound;
    public readonly List<NCCorpSupplyOrderView> Orders = orders;
}

/// <summary>Places an order: catalog line index to number of packs.</summary>
[Serializable, NetSerializable]
public sealed class NCCorpSupplyOrderMessage(Dictionary<int, int> packs) : BoundUserInterfaceMessage
{
    public readonly Dictionary<int, int> Packs = packs;
}
