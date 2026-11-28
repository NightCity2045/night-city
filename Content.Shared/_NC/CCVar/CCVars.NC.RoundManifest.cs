// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Robust.Shared.Configuration;

namespace Content.Shared.CCVar;

public sealed partial class CCVars
{
    /// <summary>
    /// Discord webhook the Night City round-end manifest is posted to. Empty disables it. Keep the URL secret: anyone
    /// who has it can post to the channel.
    /// </summary>
    public static readonly CVarDef<string> NCDiscordManifestWebhook =
        CVarDef.Create("nc.discord_manifest_webhook", string.Empty, CVar.SERVERONLY | CVar.CONFIDENTIAL);
}
