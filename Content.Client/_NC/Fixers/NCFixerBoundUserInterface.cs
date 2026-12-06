// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Content.Shared._NC.Fixers;
using Content.Shared._NC.Fixers.Story;
using Robust.Client.UserInterface;

namespace Content.Client._NC.Fixers;

public sealed class NCFixerBoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    private NCFixerWindow? _window;

    protected override void Open()
    {
        base.Open();
        _window = this.CreateWindow<NCFixerWindow>();
        _window.SetFixer(Owner);
        _window.OnAccept += slot => SendMessage(new NCFixerAcceptMessage(slot));
        _window.OnAcceptStory += (story, chapter, option) => SendMessage(new NCFixerAcceptStoryMessage(story, chapter, option));
        _window.OnInvite += target => SendMessage(new NCFixerInviteMessage(target));
        _window.OnHireMercenary += mercenary => SendMessage(new NCFixerHireMercenaryMessage(mercenary));
        _window.OnJoinCrew += leader => SendMessage(new NCFixerJoinCrewMessage(leader));
        _window.OnAbandon += () => SendMessage(new NCFixerAbandonMessage());
        _window.OnCollect += () => SendMessage(new NCFixerCollectPaymentMessage());
    }

    /// <summary>The window is personal, so the server sends it to each viewer as a message, not a shared state.</summary>
    protected override void ReceiveMessage(BoundUserInterfaceMessage message)
    {
        base.ReceiveMessage(message);
        if (message is NCFixerUiState fixerState)
            _window?.UpdateState(fixerState);
    }
}
