// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Shared._NC.Identity;
using Robust.Shared.Network;
using System.Threading.Tasks;

namespace Content.Server.Preferences.Managers;

public partial interface IServerPreferencesManager
{
    bool TryGetSelectedNCCharacterId(NetUserId userId, out NCCharacterId characterId);

    /// <summary>The persistent character in one of the player's slots.</summary>
    bool TryGetNCCharacterId(NetUserId userId, int slot, out NCCharacterId characterId);

    /// <summary>Every persistent character of the player, by slot.</summary>
    IReadOnlyDictionary<int, NCCharacterId> GetNCCharacterIds(NetUserId userId);
    Task ReloadNCPersistentCharactersAsync(NetUserId userId);
}
