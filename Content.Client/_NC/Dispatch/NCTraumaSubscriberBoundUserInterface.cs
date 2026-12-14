// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Content.Shared._NC.Dispatch;
using Robust.Client.UserInterface;

namespace Content.Client._NC.Dispatch;

public sealed class NCTraumaSubscriberBoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    private NCTraumaSubscriberWindow? _window;

    protected override void Open()
    {
        base.Open();
        _window = this.CreateWindow<NCTraumaSubscriberWindow>();
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);
        if (state is NCTraumaSubscriberUiState subscribers)
            _window?.UpdateState(subscribers);
    }
}
