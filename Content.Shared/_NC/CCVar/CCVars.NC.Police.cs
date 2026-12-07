// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Robust.Shared.Configuration;

namespace Content.Shared.CCVar;

public sealed partial class CCVars
{
    /// <summary>
    /// The city's NPC police: automatic wanted levels from what the police sees, NPC patrols, assault teams and
    /// MaxTac that answer when no NCPD player does, arrests with a fine and a holding cell. Off, nobody becomes
    /// wanted by themselves and no NPC officer is ever sent; NCPD players keep their terminal and dispatch.
    /// </summary>
    public static readonly CVarDef<bool> NCPoliceNpcEnabled =
        CVarDef.Create("nc.police.npc_enabled", true, CVar.SERVERONLY);
}
