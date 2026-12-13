// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Robust.Shared.Configuration;

namespace Content.Shared.CCVar;

public sealed partial class CCVars
{
    /// <summary>
    /// Whether skills are required: guns, blades and arming explosives need their skill. Off, nobody is held to
    /// skills and everything may be used (skills can still be learned, and the Dealer levels still work).
    /// </summary>
    public static readonly CVarDef<bool> NCSkillsEnforced =
        CVarDef.Create("nc.skills.enforced", true, CVar.SERVER | CVar.REPLICATED);
}
