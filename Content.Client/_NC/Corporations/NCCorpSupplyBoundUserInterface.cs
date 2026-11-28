// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Content.Shared._NC.Corporations.Supply;
using Robust.Client.UserInterface;

namespace Content.Client._NC.Corporations;

public sealed class NCCorpSupplyBoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    private NCCorpSupplyWindow? _window;

    protected override void Open()
    {
        base.Open();
        _window = this.CreateWindow<NCCorpSupplyWindow>();
        _window.OnOrder += packs => SendMessage(new NCCorpSupplyOrderMessage(packs));
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);
        if (state is NCCorpSupplyUiState supply)
            _window?.UpdateState(supply);
    }
}
