// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Server.Chat.Managers;
using Content.Server.Preferences.Managers;
using Content.Shared._NC.Preferences;
using Content.Shared.CCVar;
using Content.Shared.Preferences;
using Robust.Shared.Configuration;
using Robust.Shared.Player;

namespace Content.Server._NC.Preferences;

/// <summary>
/// Keeps characters without a description out of the round: readying up and joining a running round both check the
/// selected character, and the player is told in chat what is missing.
/// </summary>
public sealed partial class NCCharacterDescriptionGate : EntitySystem
{
    [Dependency] private Content.Server._NC.Localization.NCRecipientCultureSystem _culture = default!;
    [Dependency] private IServerPreferencesManager _preferences = default!;
    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private IChatManager _chat = default!;

    /// <summary>Whether the player's selected character may enter the round; tells the player when not.</summary>
    public bool CanEnterRound(ICommonSession player)
    {
        var minimum = _config.GetCVar(CCVars.NCCharacterDescriptionMinLength);
        if (minimum <= 0 || !_preferences.TryGetCachedPreferences(player.UserId, out var preferences) ||
            preferences.SelectedCharacter is not HumanoidCharacterProfile profile ||
            NCCharacterDescriptionRules.IsComplete(profile.FlavorText, minimum))
        {
            return true;
        }

        _chat.DispatchServerMessage(player, _culture.For(player, () => Loc.GetString("nc-character-description-required",
            ("length", NCCharacterDescriptionRules.Length(profile.FlavorText)), ("minimum", minimum))));
        return false;
    }
}
