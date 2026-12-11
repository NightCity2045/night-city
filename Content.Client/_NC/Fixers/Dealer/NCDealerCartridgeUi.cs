// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Content.Client.UserInterface.Fragments;
using Content.Shared._NC.Fixers.Dealer;
using Content.Shared.CartridgeLoader;
using Robust.Client.UserInterface;

namespace Content.Client._NC.Fixers.Dealer;

public sealed partial class NCDealerCartridgeUi : UIFragment
{
    private NCDealerCartridgeUiFragment? _fragment;

    public override Control GetUIFragmentRoot()
    {
        return _fragment!;
    }

    public override void Setup(BoundUserInterface userInterface, EntityUid? fragmentOwner)
    {
        _fragment = new NCDealerCartridgeUiFragment();
        _fragment.OnChoose += fixer =>
            userInterface.SendMessage(new CartridgeUiMessage(new NCDealerChooseMessage(fixer)));
        _fragment.OnAccept += (fixer, slot) =>
            userInterface.SendMessage(new CartridgeUiMessage(new NCDealerAcceptMessage(fixer, slot)));
    }

    public override void UpdateState(BoundUserInterfaceState state)
    {
        if (state is NCDealerCartridgeUiState dealerState)
            _fragment?.UpdateState(dealerState);
    }
}
