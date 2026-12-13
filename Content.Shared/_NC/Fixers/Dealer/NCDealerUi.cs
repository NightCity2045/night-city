// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Content.Shared.CartridgeLoader;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._NC.Fixers.Dealer;

/// <summary>
/// The PDA Dealer program: the fixers a character opened with the Dealer skill, and their job pools, so jobs can be
/// taken from anywhere.
/// </summary>
[RegisterComponent]
public sealed partial class NCDealerCartridgeComponent : Component;

/// <summary>One fixer the character opened: its job pool as the fixer itself offers it.</summary>
[Serializable, NetSerializable]
public sealed record NCDealerFixerView(ProtoId<NCFixerPrototype> Fixer, List<NCFixerOffer> Offers);

[Serializable, NetSerializable]
public sealed class NCDealerCartridgeUiState(
    bool available,
    int slots,
    List<NCDealerFixerView> fixers,
    List<ProtoId<NCFixerPrototype>> choices,
    ProtoId<NCFixerMissionPrototype>? activeMission,
    bool awaitingPayment) : BoundUserInterfaceState
{
    /// <summary>False when the holder has no character that can use the program.</summary>
    public readonly bool Available = available;

    /// <summary>Fixers the Dealer skill levels allow in total.</summary>
    public readonly int Slots = slots;

    /// <summary>The fixers already chosen, in the order they were picked.</summary>
    public readonly List<NCDealerFixerView> Fixers = fixers;

    /// <summary>The fixers that can still be chosen for a free slot.</summary>
    public readonly List<ProtoId<NCFixerPrototype>> Choices = choices;

    public readonly ProtoId<NCFixerMissionPrototype>? ActiveMission = activeMission;
    public readonly bool AwaitingPayment = awaitingPayment;
}

/// <summary>Picks a fixer for a free slot. The choice is kept for good.</summary>
[Serializable, NetSerializable]
public sealed class NCDealerChooseMessage(ProtoId<NCFixerPrototype> fixer) : CartridgeMessageEvent
{
    public readonly ProtoId<NCFixerPrototype> Fixer = fixer;
}

[Serializable, NetSerializable]
public sealed class NCDealerAcceptMessage(ProtoId<NCFixerPrototype> fixer, int slot) : CartridgeMessageEvent
{
    public readonly ProtoId<NCFixerPrototype> Fixer = fixer;
    public readonly int Slot = slot;
}
