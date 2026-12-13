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

[AnyCommand]
public sealed partial class NCSkillsCommand : IConsoleCommand
{
    [Dependency] private IEntityManager _entities = default!;

    public string Command => "ncskills";
    public string Description => Loc.GetString("nc-skill-open-command");
    public string Help => Command;

    public void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (shell.Player is { } player)
            _entities.System<NCSkillSystem>().OpenWindow(player);
    }
}
