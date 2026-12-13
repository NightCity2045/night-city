// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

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
/// <c>ncskills</c> opens the player's skills. <c>ncskills enforced [true|false]</c> shows or switches the
/// <c>nc.skills.enforced</c> cvar for admins with the Server flag, from their own console without <c>&gt;</c>.
/// </summary>
[AnyCommand]
public sealed partial class NCSkillsCommand : IConsoleCommand
{
    private const string EnforcedArgument = "enforced";

    [Dependency] private IEntityManager _entities = default!;
    [Dependency] private Robust.Shared.Configuration.IConfigurationManager _config = default!;
    [Dependency] private Content.Server.Administration.Managers.IAdminManager _admins = default!;
    [Dependency] private Content.Server.Administration.Logs.IAdminLogManager _adminLog = default!;

    public string Command => "ncskills";
    public string Description => Loc.GetString("nc-skill-open-command");
    public string Help => Loc.GetString("nc-skill-command-help");

    public void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length == 0)
        {
            if (shell.Player is { } player)
                _entities.System<NCSkillSystem>().OpenWindow(player);
            return;
        }

        if (args[0] != EnforcedArgument || args.Length > 2)
        {
            shell.WriteError(Help);
            return;
        }

        // The host console may always; a player needs the Server admin flag.
        if (shell.Player is { } admin && !_admins.HasAdminFlag(admin, AdminFlags.Server))
        {
            shell.WriteError(Loc.GetString("nc-skill-command-no-permission"));
            return;
        }

        if (args.Length == 1)
        {
            shell.WriteLine(Loc.GetString("nc-skill-command-enforced",
                ("enforced", _config.GetCVar(Content.Shared.CCVar.CCVars.NCSkillsEnforced))));
            return;
        }

        if (!bool.TryParse(args[1], out var enforced))
        {
            shell.WriteError(Help);
            return;
        }

        _config.SetCVar(Content.Shared.CCVar.CCVars.NCSkillsEnforced, enforced);
        _adminLog.Add(Content.Shared.Database.LogType.AdminCommands, Content.Shared.Database.LogImpact.High,
            $"{shell.Player?.Name ?? "Server"} set nc.skills.enforced to {enforced}");
        shell.WriteLine(Loc.GetString("nc-skill-command-enforced", ("enforced", enforced)));
    }

    public CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        return args.Length switch
        {
            1 => CompletionResult.FromOptions([EnforcedArgument]),
            2 when args[0] == EnforcedArgument => CompletionResult.FromOptions(["true", "false"]),
            _ => CompletionResult.Empty,
        };
    }
}
