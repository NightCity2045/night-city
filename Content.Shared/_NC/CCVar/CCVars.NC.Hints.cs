// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Robust.Shared.Configuration;

namespace Content.Shared.CCVar;

public sealed partial class CCVars
{
    /// <summary>Whether the new-player hint cards are shown. A setting of the player's own client.</summary>
    public static readonly CVarDef<bool> NCHintsEnabled =
        CVarDef.Create("nc.hints.enabled", true, CVar.CLIENTONLY | CVar.ARCHIVE);

    /// <summary>Whether the player has been asked once if they want the hints.</summary>
    public static readonly CVarDef<bool> NCHintsAsked =
        CVarDef.Create("nc.hints.asked", false, CVar.CLIENTONLY | CVar.ARCHIVE);
}
