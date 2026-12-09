// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Robust.Shared.Configuration;

namespace Content.Shared.CCVar;

public sealed partial class CCVars
{
    /// <summary>
    /// How many characters the character description (shown when someone examines the character) must have before the
    /// character can enter a round. Zero makes the description optional.
    /// </summary>
    public static readonly CVarDef<int> NCCharacterDescriptionMinLength =
        CVarDef.Create("nc.character_description_min_length", 100, CVar.SERVER | CVar.REPLICATED);
}
