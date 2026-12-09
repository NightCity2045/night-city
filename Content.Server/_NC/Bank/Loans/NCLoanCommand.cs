// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Server.Administration;
using Content.Shared._NC.Identity;
using Content.Shared.Administration;
using Robust.Server.Player;
using Robust.Shared.Console;

namespace Content.Server._NC.Bank.Loans;

/// <summary>
/// Shows or changes the loans of a player's current character: <c>ncloan user</c>, <c>ncloan user score 0-100</c>,
/// <c>ncloan user clear</c> (forgives every debt).
/// </summary>
[AdminCommand(AdminFlags.Admin)]
public sealed partial class NCLoanCommand : LocalizedEntityCommands
{
    [Dependency] private IPlayerManager _players = default!;
    [Dependency] private NCLoanSystem _loans = default!;

    public override string Command => "ncloan";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length < 1)
        {
            shell.WriteError(Loc.GetString("cmd-ncloan-error-args"));
            return;
        }

        if (!_players.TryGetSessionByUsername(args[0], out var session))
        {
            shell.WriteError(Loc.GetString("parse-session-fail", ("username", args[0])));
            return;
        }

        if (session.AttachedEntity is not { } entity ||
            !EntityManager.TryGetComponent<NCPlayerCharacterComponent>(entity, out var marker) ||
            marker.CharacterId <= 0)
        {
            shell.WriteError(Loc.GetString("cmd-ncloan-error-no-character", ("username", args[0])));
            return;
        }

        var character = marker.CharacterId;
        var done = args.Length switch
        {
            1 => true,
            3 when args[1] == "score" && int.TryParse(args[2], out var score) => _loans.TrySetScore(character, score),
            2 when args[1] == "clear" => _loans.TryClear(character),
            _ => (bool?) null,
        };

        if (done == null)
        {
            shell.WriteError(Loc.GetString("cmd-ncloan-error-args"));
            return;
        }

        if (done == false)
            shell.WriteError(Loc.GetString("cmd-ncloan-error-not-loaded"));

        if (_loans.Describe(character) is { } text)
            shell.WriteLine(text);
    }

    public override CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        return args.Length switch
        {
            1 => CompletionResult.FromHintOptions(CompletionHelper.SessionNames(players: _players),
                Loc.GetString("cmd-ncloan-hint-user")),
            2 => CompletionResult.FromOptions(new[] { "score", "clear" }),
            _ => CompletionResult.Empty,
        };
    }
}
