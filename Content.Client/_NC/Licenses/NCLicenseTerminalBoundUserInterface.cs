// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Shared._NC.Licenses;
using Robust.Client.UserInterface;

namespace Content.Client._NC.Licenses;

public sealed class NCLicenseTerminalBoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    private NCLicenseTerminalWindow? _window;

    protected override void Open()
    {
        base.Open();
        _window = this.CreateWindow<NCLicenseTerminalWindow>();
        _window.OnBuy += license => SendMessage(new NCLicenseBuyMessage(license));
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);
        if (state is NCLicenseTerminalState terminal)
            _window?.UpdateState(terminal);
    }
}
