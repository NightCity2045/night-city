// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Client.UserInterface.Fragments;
using Content.Shared._NC.Radio;
using Content.Shared.CartridgeLoader;
using Robust.Client.UserInterface;

namespace Content.Client._NC.Radio;

/// <summary>The private line PDA program: tunes the PDA to a code shared with whoever should hear.</summary>
public sealed partial class NCPrivateLineCartridgeUi : UIFragment
{
    private NCPrivateLineCartridgeUiFragment? _fragment;

    public override Control GetUIFragmentRoot()
    {
        return _fragment!;
    }

    public override void Setup(BoundUserInterface userInterface, EntityUid? fragmentOwner)
    {
        _fragment = new NCPrivateLineCartridgeUiFragment();
        _fragment.OnSet += code =>
            userInterface.SendMessage(new CartridgeUiMessage(new NCPrivateLineSetMessage(code)));
    }

    public override void UpdateState(BoundUserInterfaceState state)
    {
        if (state is NCPrivateLineUiState line)
            _fragment?.UpdateState(line);
    }
}
