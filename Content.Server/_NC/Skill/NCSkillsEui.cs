// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Linq;
using Content.Server.EUI;
using Content.Shared._NC.Skill;
using Content.Shared.Administration;
using Content.Shared.Eui;
using Robust.Shared.Console;

namespace Content.Server._NC.Skill;

public sealed class NCSkillsEui(NCSkillSystem skills) : BaseEui
{
    private bool _buying;

    public override void Opened() => StateDirty();
    public override void Closed() => skills.CloseWindow(Player);
    public override EuiStateBase GetNewState() => skills.GetState(Player);

    public override async void HandleMessage(EuiMessageBase msg)
    {
        base.HandleMessage(msg);
        if (msg is not NCLearnSkillMessage learn || _buying)
            return;

        _buying = true;
        var success = await skills.Learn(Player, learn.Skill);
        _buying = false;
        if (!IsShutDown)
            SendMessage(new NCLearnSkillResult(success));
    }
}

/// <summary>The skill window opened from the character editor for one character, outside the round.</summary>
public sealed class NCLobbySkillsEui(NCSkillSystem skills, Content.Shared._NC.Identity.NCCharacterId character) : BaseEui
{
    private bool _busy;

    public Content.Shared._NC.Identity.NCCharacterId Character { get; } = character;

    public override void Opened() => StateDirty();
    public override void Closed() => skills.CloseLobbyWindow(Player);
    public override EuiStateBase GetNewState() => skills.GetLobbyState(Character);

    public override async void HandleMessage(EuiMessageBase msg)
    {
        base.HandleMessage(msg);
        if (_busy)
            return;

        switch (msg)
        {
            case NCLearnSkillMessage learn:
                _busy = true;
                var success = await skills.LearnInLobby(Character, learn.Skill);
                _busy = false;
                if (!IsShutDown)
                    SendMessage(new NCLearnSkillResult(success));
                break;

            case NCResetSkillsMessage:
                _busy = true;
                await skills.ResetInLobby(Character);
                _busy = false;
                if (!IsShutDown)
                    StateDirty();
                break;
        }
    }
}

/// <summary>
/// <c>ncskills</c> opens the player's skills. Admins with the Server flag (and the host console) also use
/// <c>ncskills enforced [true|false]</c> to show or switch <c>nc.skills.enforced</c>, and
/// <c>ncskills level|give|take &lt;player&gt; ...</c> to set a character's level or grant and take back skills.
/// </summary>
[AnyCommand]
public sealed partial class NCSkillsCommand : IConsoleCommand
{
    private const string EnforcedArgument = "enforced";
    private const string LevelArgument = "level";
    private const string GiveArgument = "give";
    private const string TakeArgument = "take";
    private const string AllSkills = "all";

    [Dependency] private IEntityManager _entities = default!;
    [Dependency] private Robust.Shared.Configuration.IConfigurationManager _config = default!;
    [Dependency] private Content.Server.Administration.Managers.IAdminManager _admins = default!;
    [Dependency] private Content.Server.Administration.Logs.IAdminLogManager _adminLog = default!;
    [Dependency] private Robust.Server.Player.IPlayerManager _players = default!;
    [Dependency] private Robust.Shared.Prototypes.IPrototypeManager _prototypes = default!;

    public string Command => "ncskills";
    public string Description => Loc.GetString("nc-skill-open-command");
    public string Help => Loc.GetString("nc-skill-command-help");

    public async void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length == 0)
        {
            if (shell.Player is { } player)
                _entities.System<NCSkillSystem>().OpenWindow(player);
            return;
        }

        // The host console may always; a player needs the Server admin flag.
        if (shell.Player is { } admin && !_admins.HasAdminFlag(admin, AdminFlags.Server))
        {
            shell.WriteError(Loc.GetString("nc-skill-command-no-permission"));
            return;
        }

        switch (args[0])
        {
            case EnforcedArgument when args.Length == 1:
                shell.WriteLine(Loc.GetString("nc-skill-command-enforced",
                    ("enforced", _config.GetCVar(Content.Shared.CCVar.CCVars.NCSkillsEnforced))));
                return;

            case EnforcedArgument when args.Length == 2 && bool.TryParse(args[1], out var enforced):
                _config.SetCVar(Content.Shared.CCVar.CCVars.NCSkillsEnforced, enforced);
                Log(shell, $"set nc.skills.enforced to {enforced}");
                shell.WriteLine(Loc.GetString("nc-skill-command-enforced", ("enforced", enforced)));
                return;

            case LevelArgument when args.Length == 3 && int.TryParse(args[2], out var level):
            {
                if (!TryGetTarget(shell, args[1], out var target))
                    return;

                var done = await _entities.System<NCSkillSystem>().TrySetLevel(target, level);
                Report(shell, done, $"set the skill level of {target.Name} to {level}",
                    Loc.GetString("nc-skill-command-level-done", ("player", target.Name), ("level", level)));
                return;
            }

            case GiveArgument or TakeArgument when args.Length == 3:
            {
                if (!TryGetTarget(shell, args[1], out var target))
                    return;

                var skills = _entities.System<NCSkillSystem>();
                var give = args[0] == GiveArgument;
                var ids = args[2] == AllSkills
                    ? _prototypes.EnumeratePrototypes<NCSkillPrototype>().Select(skill => skill.ID).ToList()
                    : [args[2]];
                var changed = 0;
                foreach (var id in ids)
                {
                    if (give ? await skills.TryGrantSkill(target, id) : await skills.TryTakeSkill(target, id))
                        changed++;
                }

                Report(shell, changed > 0, $"{(give ? "granted" : "took back")} {args[2]} ({changed}) for {target.Name}",
                    Loc.GetString(give ? "nc-skill-command-give-done" : "nc-skill-command-take-done",
                        ("player", target.Name), ("count", changed)));
                return;
            }
        }

        shell.WriteError(Help);
    }

    private bool TryGetTarget(IConsoleShell shell, string name, out Robust.Shared.Player.ICommonSession target)
    {
        if (_players.TryGetSessionByUsername(name, out target!))
            return true;

        shell.WriteError(Loc.GetString("nc-skill-command-no-player", ("player", name)));
        return false;
    }

    private void Report(IConsoleShell shell, bool done, string log, string message)
    {
        if (!done)
        {
            shell.WriteError(Loc.GetString("nc-skill-command-failed"));
            return;
        }

        Log(shell, log);
        shell.WriteLine(message);
    }

    private void Log(IConsoleShell shell, string what)
    {
        _adminLog.Add(Content.Shared.Database.LogType.AdminCommands, Content.Shared.Database.LogImpact.High,
            $"{shell.Player?.Name ?? "Server"} {what}");
    }

    public CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        return args.Length switch
        {
            1 => CompletionResult.FromOptions([EnforcedArgument, LevelArgument, GiveArgument, TakeArgument]),
            2 when args[0] == EnforcedArgument => CompletionResult.FromOptions(["true", "false"]),
            2 => CompletionResult.FromHintOptions(CompletionHelper.SessionNames(players: _players),
                Loc.GetString("nc-skill-command-player-hint")),
            3 when args[0] == LevelArgument => CompletionResult.FromOptions(
                Enumerable.Range(1, NCSkillProgression.MaxLevel).Select(level => level.ToString())),
            3 when args[0] is GiveArgument or TakeArgument => CompletionResult.FromOptions(
                _prototypes.EnumeratePrototypes<NCSkillPrototype>().Select(skill => skill.ID).Append(AllSkills)),
            _ => CompletionResult.Empty,
        };
    }
}
