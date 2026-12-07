using Content.Shared.Administration;
using Robust.Shared.Console;

namespace Content.Server.GameTicking.Commands;

[AnyCommand]
public sealed partial class ToggleReadyCommand : LocalizedEntityCommands
{
    [Dependency] private GameTicker _gameTicker = default!;

    public override string Command => "toggleready";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length != 1)
        {
            shell.WriteError(Loc.GetString("shell-need-exactly-one-argument"));
            return;
        }

        if (shell.Player is not { } player)
        {
            shell.WriteError(Loc.GetString("shell-only-players-can-run-this-command"));
            return;
        }

        if (_gameTicker.RunLevel != GameRunLevel.PreRoundLobby)
        {
            shell.WriteError(Loc.GetString("shell-can-only-run-from-pre-round-lobby"));
            return;
        }

        if (!bool.TryParse(args[0], out var ready))
        {
            shell.WriteError(Loc.GetString("shell-argument-must-be-boolean"));
            return;
        }

        // NC-Edit-Start: a character without a description cannot be readied up.
        if (ready && !EntityManager.System<Content.Server._NC.Preferences.NCCharacterDescriptionGate>().CanEnterRound(player))
            return;
        // NC-Edit-End
        _gameTicker.ToggleReady(player, ready);
    }
}
