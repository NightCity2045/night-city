// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Shared._NC.News;
using Robust.Client.UserInterface;

namespace Content.Client._NC.News;

public sealed class NCNewsroomBoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    private NCNewsroomWindow? _window;

    protected override void Open()
    {
        base.Open();
        _window = this.CreateWindow<NCNewsroomWindow>();
        _window.OnDiscard += id => SendMessage(new NCNewsroomDiscardMessage(id));
        _window.OnPublish += (headline, text, photos) => SendMessage(new NCNewsroomPublishMessage(headline, text, photos));
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);
        if (state is NCNewsroomUiState newsroom)
            _window?.UpdateState(newsroom);
    }
}
