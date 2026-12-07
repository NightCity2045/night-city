// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Robust.Shared.Configuration;

namespace Content.Shared.CCVar;

public sealed partial class CCVars
{
    /// <summary>
    /// Street life: passers-by and street vendors who appear on the streets around players and leave when nobody
    /// is near. Off, no new ones appear and those on the streets are taken away.
    /// </summary>
    public static readonly CVarDef<bool> NCStreetLifeEnabled =
        CVarDef.Create("nc.street_life.enabled", true, CVar.SERVERONLY);
}
