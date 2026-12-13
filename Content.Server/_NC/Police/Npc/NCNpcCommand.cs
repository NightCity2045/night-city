// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Content.Server.Administration;
using Content.Server.Administration.Logs;
using Content.Shared.Administration;
using Content.Shared.CCVar;
using Content.Shared.Database;
using Robust.Shared.Configuration;
using Robust.Shared.Console;

namespace Content.Server._NC.Police.Npc;

/// <summary>
/// <c>ncnpc police|streetlife [true|false]</c>: shows or switches the NPC police (<c>nc.police.npc_enabled</c>)
/// and street life (<c>nc.street_life.enabled</c>) from an admin's own console, without <c>&gt;</c>.
/// </summary>
[AdminCommand(AdminFlags.Server)]
public sealed partial class NCNpcCommand : IConsoleCommand
{
    private const string Police = "police";
    private const string StreetLife = "streetlife";

    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private IAdminLogManager _adminLog = default!;

    public string Command => "ncnpc";
    public string Description => Loc.GetString("nc-npc-command-desc");
    public string Help => Loc.GetString("nc-npc-command-help");

    public void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        CVarDef<bool>? cvar = args.Length > 0 ? args[0] switch
        {
            Police => CCVars.NCPoliceNpcEnabled,
            StreetLife => CCVars.NCStreetLifeEnabled,
            _ => null,
        } : null;

        if (cvar == null || args.Length > 2)
        {
            shell.WriteError(Help);
            return;
        }

        if (args.Length == 2)
        {
            if (!bool.TryParse(args[1], out var enabled))
            {
                shell.WriteError(Help);
                return;
            }

            _config.SetCVar(cvar, enabled);
            _adminLog.Add(LogType.AdminCommands, LogImpact.High,
                $"{shell.Player?.Name ?? "Server"} set {cvar.Name} to {enabled}");
        }

        shell.WriteLine(Loc.GetString("nc-npc-command-state",
            ("what", args[0]), ("enabled", _config.GetCVar(cvar))));
    }

    public CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        return args.Length switch
        {
            1 => CompletionResult.FromOptions([Police, StreetLife]),
            2 => CompletionResult.FromOptions(["true", "false"]),
            _ => CompletionResult.Empty,
        };
    }
}
