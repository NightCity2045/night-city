// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using System.Linq;
using System.Threading.Tasks;
using Content.Server.Chat.Managers;
using Content.Server.Database;
using Content.Server.GameTicking;
using Content.Server.GameTicking.Events;
using Content.Server.Station.Events;
using Content.Shared._NC.Identity;
using Content.Shared._NC.Skill;
using Content.Shared.Roles;
using Robust.Shared.Enums;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Server._NC.Skill;

/// <summary>
/// Skills from the lobby: the character editor opens the skill window for a character in a slot, a character that has
/// never played may take its skills back, and every job but the resident's needs the skills of its
/// <see cref="NCJobSkillsPrototype"/> (round start, a job picked by priority and a job picked to join a running round).
/// </summary>
public sealed partial class NCSkillSystem
{
    [Dependency] private IChatManager _chat = default!;
    [Dependency] private Content.Server._NC.Localization.NCRecipientCultureSystem _culture = default!;
    [Dependency] private ISharedPlayerManager _players = default!;

    private readonly Dictionary<ICommonSession, NCLobbySkillsEui> _lobbyWindows = new();

    private void InitializeLobby()
    {
        SubscribeLocalEvent<PlayerJoinedLobbyEvent>(OnJoinedLobby);
        SubscribeNetworkEvent<NCOpenLobbySkillsRequestEvent>(OnOpenLobbySkills);
        SubscribeLocalEvent<GetDisallowedJobsEvent>(OnGetDisallowedJobs);
        SubscribeLocalEvent<StationJobsGetCandidatesEvent>(OnStationJobsGetCandidates);
    }

    #region Lobby window

    private void OnJoinedLobby(PlayerJoinedLobbyEvent args)
    {
        _ = LoadCharactersAsync(args.PlayerSession);
    }

    /// <summary>Loads the progress of every character of the player, then tells the client what each has learned.</summary>
    private async Task LoadCharactersAsync(ICommonSession session)
    {
        var loads = new List<Task>();
        foreach (var id in _preferences.GetNCCharacterIds(session.UserId).Values)
        {
            var progress = GetOrCreateProgress(id);
            if (!progress.Ready && !progress.Loading)
                loads.Add(LoadProgress(progress));
        }

        await Task.WhenAll(loads);
        _tasks.RunOnMainThread(() => SendCharacterSkills(session));
    }

    private Progress GetOrCreateProgress(NCCharacterId id)
    {
        if (!_characters.TryGetValue(id, out var progress))
        {
            progress = new Progress(id);
            _characters.Add(id, progress);
        }

        return progress;
    }

    /// <summary>The skills of the player's characters by slot, for the lobby's job locks.</summary>
    private void SendCharacterSkills(ICommonSession session)
    {
        if (session.Status == SessionStatus.Disconnected)
            return;

        var learned = new Dictionary<int, string[]>();
        foreach (var (slot, id) in _preferences.GetNCCharacterIds(session.UserId))
        {
            if (_characters.TryGetValue(id, out var progress) && progress.Ready)
                learned[slot] = progress.Learned.ToArray();
        }

        RaiseNetworkEvent(new NCCharacterSkillsEvent(_enforced, learned), session);
    }

    private void SendCharacterSkills(NCCharacterId id)
    {
        foreach (var session in _players.Sessions)
        {
            if (_preferences.GetNCCharacterIds(session.UserId).Values.Contains(id))
                SendCharacterSkills(session);
        }
    }

    private void OnOpenLobbySkills(NCOpenLobbySkillsRequestEvent msg, EntitySessionEventArgs args)
    {
        var session = args.SenderSession;
        // A player in the round learns from the in-game window, on the character they play.
        if (session.AttachedEntity != null || _lobbyWindows.ContainsKey(session) ||
            !_preferences.TryGetNCCharacterId(session.UserId, msg.Slot, out var id))
        {
            return;
        }

        var progress = GetOrCreateProgress(id);
        if (!progress.Ready && !progress.Loading)
            Track(LoadThenRefresh(progress));

        var window = new NCLobbySkillsEui(this, id);
        _lobbyWindows.Add(session, window);
        _eui.OpenEui(window, session);
    }

    private async Task LoadThenRefresh(Progress progress)
    {
        await LoadProgress(progress);
        _tasks.RunOnMainThread(() =>
        {
            RefreshLobby(progress.Id);
            SendCharacterSkills(progress.Id);
        });
    }

    internal void CloseLobbyWindow(ICommonSession player) => _lobbyWindows.Remove(player);

    private void RefreshLobby(NCCharacterId id)
    {
        foreach (var window in _lobbyWindows.Values)
        {
            if (window.Character == id)
                window.StateDirty();
        }
    }

    /// <summary>The character is out in a round right now: its skills are learned from the in-game window.</summary>
    private bool InRound(Progress progress) => progress.Body is { } body && !TerminatingOrDeleted(body);

    /// <summary>A character that has never played may still take its skills back and choose again.</summary>
    private static bool CanReset(Progress progress) =>
        progress.Ready && !progress.Dead && progress.ActiveTicks == 0 && progress.SurvivedRounds == 0 &&
        progress.Learned.Count > 0;

    internal NCSkillsState GetLobbyState(NCCharacterId id)
    {
        if (!_characters.TryGetValue(id, out var progress) || !progress.Ready || progress.Dead)
            return new NCSkillsState(-1, []);

        return new NCSkillsState(NCSkillProgression.Experience(progress.ActiveTicks), progress.Learned.ToArray(),
            CanReset(progress) && !InRound(progress));
    }

    internal async Task<bool> LearnInLobby(NCCharacterId id, string skill)
    {
        if (!_characters.TryGetValue(id, out var progress) || InRound(progress) || !CanLearn(progress, skill))
            return false;

        var task = SaveProgress(progress, skill);
        Track(task);
        var saved = await task;
        if (saved)
        {
            RefreshLobby(id);
            SendCharacterSkills(id);
        }

        return saved;
    }

    internal async Task<bool> ResetInLobby(NCCharacterId id)
    {
        if (!_characters.TryGetValue(id, out var progress) || InRound(progress) || !CanReset(progress) ||
            progress.Writing)
        {
            return false;
        }

        progress.Writing = true;
        try
        {
            var snapshot = new NCSkillProgressData(progress.ActiveTicks, [], progress.SurvivedRounds,
                progress.LastSurvivedRound);
            if (_persistence.Enabled && !await _database.SaveNCSkillProgressAsync(progress.Id, snapshot))
                return false;

            progress.Learned.Clear();
            UpdatePermissions(progress);
        }
        finally
        {
            progress.Writing = false;
        }

        RefreshLobby(id);
        SendCharacterSkills(id);
        return true;
    }

    #endregion

    #region Job requirements

    /// <summary>
    /// The skills the character still needs for the job. Nothing when skills are not enforced, or while the
    /// character's progress has not loaded yet (a database hiccup must not lock a player out of every job).
    /// </summary>
    public List<ProtoId<NCSkillPrototype>> GetMissingJobSkills(NCCharacterId id, ProtoId<JobPrototype> job)
    {
        if (!_enforced || !_characters.TryGetValue(id, out var progress) || !progress.Ready)
            return [];

        return NCJobSkillRules.Missing(_prototypes, job, progress.Learned);
    }

    /// <summary>Whether the player's selected character may take the job; tells the player in chat when not.</summary>
    public bool CanTakeJob(ICommonSession player, ProtoId<JobPrototype> job)
    {
        if (!_preferences.TryGetSelectedNCCharacterId(player.UserId, out var id))
            return true;

        var missing = GetMissingJobSkills(id, job);
        if (missing.Count == 0)
            return true;

        _chat.DispatchServerMessage(player, _culture.For(player, () => Loc.GetString("nc-skill-job-missing",
            ("job", _prototypes.TryIndex(job, out var named) ? named.LocalizedName : job.Id),
            ("skills", NCJobSkillRules.Names(_prototypes, missing)))));
        return false;
    }

    private void OnGetDisallowedJobs(ref GetDisallowedJobsEvent ev)
    {
        if (!_preferences.TryGetSelectedNCCharacterId(ev.Player.UserId, out var id))
            return;

        foreach (var requirement in _prototypes.EnumeratePrototypes<NCJobSkillsPrototype>())
        {
            if (GetMissingJobSkills(id, requirement.Job).Count > 0)
                ev.Jobs.Add(requirement.Job);
        }
    }

    private void OnStationJobsGetCandidates(ref StationJobsGetCandidatesEvent ev)
    {
        if (!_preferences.TryGetSelectedNCCharacterId(ev.Player, out var id))
            return;

        ev.Jobs.RemoveAll(job => GetMissingJobSkills(id, job).Count > 0);
    }

    #endregion
}
