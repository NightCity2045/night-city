// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Content.Shared.Chat;

namespace Content.Server.Chat.Systems;

public sealed partial class ChatSystem
{
    /// <summary>
    /// Says, whispers or emotes a localized line: each listener reads it in their own language.
    /// </summary>
    /// <param name="render">Builds the line in the current localization culture, e.g. <c>() => Loc.GetString(id)</c>.</param>
    public void TrySendLocalizedICMessage(
        EntityUid source,
        Func<string> render,
        InGameICChatType desiredType,
        ChatTransmitRange range = ChatTransmitRange.Normal,
        bool hideLog = false,
        string? nameOverride = null,
        bool checkRadioPrefix = true,
        bool ignoreActionBlocker = false)
    {
        var message = render();
        NCLocalizedText = render;
        try
        {
            TrySendInGameICMessage(source, message, desiredType, range, hideLog, nameOverride: nameOverride,
                checkRadioPrefix: checkRadioPrefix, ignoreActionBlocker: ignoreActionBlocker);
        }
        finally
        {
            NCLocalizedText = null;
        }
    }

    /// <summary>Takes the localized line of the message being sent, so nested sends do not reuse it.</summary>
    private Func<string>? NCTakeLocalizedText()
    {
        var localized = NCLocalizedText;
        NCLocalizedText = null;
        return localized;
    }
}
