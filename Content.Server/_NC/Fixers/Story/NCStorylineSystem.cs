// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Linq;
using Content.Server._NC.LivingCity.Time;
using Content.Server.Chat.Managers;
using Content.Shared._NC.Fixers;
using Content.Shared._NC.Fixers.Story;
using Content.Shared._NC.Persistence.Time;
using Content.Shared.GameTicking;
using Robust.Server.Player;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._NC.Fixers.Story;

/// <summary>
/// Walks crews through <see cref="NCStorylinePrototype"/> stories within a round. Each chapter is an ordinary fixer
/// mission taken from the story block of a fixer window; its outcome moves the story to the next chapter, a branch,
/// a retry or an ending. A story runs once per round: whoever takes its first job holds it with their crew, everyone
/// who works one of its jobs joins that team, and the team shares the progress and the story flags; for everyone
/// else the story is gone until the next round. Nothing is kept between rounds. Waits between chapters count
/// active world time only.
/// </summary>
public sealed partial class NCStorylineSystem : EntitySystem
{
    private static readonly TimeSpan ReadyCheckInterval = TimeSpan.FromSeconds(10);

    [Dependency] private Content.Server._NC.Localization.NCRecipientCultureSystem _culture = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private IPlayerManager _players = default!;
    [Dependency] private IChatManager _chat = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private NCFixerMissionSystem _missions = default!;
    [Dependency] private NCStreetReputationSystem _reputation = default!;
    [Dependency] private NCActiveWorldTimeSystem _worldTime = default!;

    /// <summary>The stories begun this round, by story id.</summary>
    private readonly Dictionary<string, StoryRun> _runs = new();

    /// <summary>Story flags each character gained this round, for the stories they may start.</summary>
    private readonly Dictionary<int, HashSet<string>> _flags = new();

    private TimeSpan _nextReadyCheck;
    private bool _validated;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<NCFixerCollectStoryOffersEvent>(OnCollectOffers);
        SubscribeLocalEvent<NCFixerComponent, NCFixerAcceptStoryMessage>(OnAcceptStory);
        SubscribeLocalEvent<NCFixerMissionEvent>(OnMissionEvent);
        SubscribeLocalEvent<PrototypesReloadedEventArgs>(OnPrototypesReloaded);
        SubscribeLocalEvent<NCFixerOpenedEvent>(OnFixerOpened);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRoundRestart);
        SubscribeNetworkEvent<NCStorySceneChoiceEvent>(OnSceneChoice);
    }

    private void OnRoundRestart(RoundRestartCleanupEvent args)
    {
        _runs.Clear();
        _flags.Clear();
        _pitched.Clear();
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        if (!_validated)
        {
            _validated = true;
            Validate();
        }

        UpdateJournals();
        if (_timing.CurTime < _nextReadyCheck)
            return;

        _nextReadyCheck = _timing.CurTime + ReadyCheckInterval;
        AnnounceReadyChapters();
    }

    #region Offers

    private void OnCollectOffers(NCFixerCollectStoryOffersEvent args)
    {
        if (!_reputation.TryGetProfile(args.User, out var profileId) || Now() is not { } now)
            return;

        // A corporate or precinct contact keeps its stories for its own people.
        if (!_missions.CanWorkFor(args.Fixer, args.User))
            return;

        var reputation = _reputation.GetReputation(profileId);
        foreach (var story in _prototypes.EnumeratePrototypes<NCStorylinePrototype>().OrderBy(value => value.ID))
        {
            if (!TryGetOpenChapter(story, profileId, reputation, now, out var chapter, out var number, out var flags))
                continue;

            for (var index = 0; index < chapter.Options.Count; index++)
            {
                var option = chapter.Options[index];
                if (_prototypes.TryIndex(option.Mission, out var mission) &&
                    mission.Fixer == args.Fixer &&
                    FlagsAllow(flags, option.RequiredFlags, option.ForbiddenFlags))
                {
                    args.Offers.Add(new NCFixerStoryOffer(story.ID, chapter.Id, index, number));
                }
            }
        }
    }

    /// <summary>
    /// The chapter the character can take now: its team's current one once the wait is over and nobody in the
    /// team is working it, or the first chapter of a story nobody has begun this round. The flags are the ones the
    /// chapter's options are checked against.
    /// </summary>
    private bool TryGetOpenChapter(
        NCStorylinePrototype story,
        int profileId,
        int reputation,
        NCActiveWorldTime now,
        out NCStoryChapter chapter,
        out int number,
        out HashSet<string> flags)
    {
        chapter = default!;
        number = 1;
        if (_runs.TryGetValue(story.ID, out var run))
        {
            flags = run.Flags;
            if (!run.Team.Contains(profileId) || run.Status != StoryStatus.Active || run.Working ||
                now.Ticks < run.AvailableAt || story.GetChapter(run.Chapter) is not { } current)
            {
                return false;
            }

            chapter = current;
            number = run.Number;
            return true;
        }

        flags = ProfileFlags(profileId);
        if (story.Chapters.Count == 0 || reputation < story.MinimumReputation ||
            !FlagsAllow(flags, story.RequiredFlags, story.ForbiddenFlags))
        {
            return false;
        }

        chapter = story.Chapters[0];
        return true;
    }

    private void OnAcceptStory(Entity<NCFixerComponent> ent, ref NCFixerAcceptStoryMessage args)
    {
        TryAcceptChapter(ent, args.Actor, args.Storyline, args.Chapter, args.Option);
        _missions.UpdateUi(ent);
    }

    /// <summary>
    /// Gives the user the job of one option of the story chapter this fixer can give it now. Taking the first job
    /// of a story nobody has begun this round makes it the user's team's story.
    /// </summary>
    public bool TryAcceptChapter(
        Entity<NCFixerComponent> fixer,
        EntityUid user,
        ProtoId<NCStorylinePrototype> storyId,
        string chapterId,
        int optionIndex)
    {
        if (!_reputation.TryGetProfile(user, out var profileId) ||
            Now() is not { } now ||
            !_prototypes.TryIndex(storyId, out var story) ||
            !TryGetOpenChapter(story, profileId, _reputation.GetReputation(profileId), now, out var chapter, out _, out var flags) ||
            chapter.Id != chapterId ||
            optionIndex < 0 || optionIndex >= chapter.Options.Count)
        {
            return false;
        }

        var option = chapter.Options[optionIndex];
        if (!FlagsAllow(flags, option.RequiredFlags, option.ForbiddenFlags))
            return false;

        // The story is claimed before the job starts, so the job's own start sees it as this team's.
        var begun = !_runs.ContainsKey(story.ID);
        if (begun)
        {
            var run = new StoryRun { Chapter = chapter.Id, AvailableAt = now.Ticks };
            run.Team.Add(profileId);
            run.Flags.UnionWith(ProfileFlags(profileId));
            _runs[story.ID] = run;
        }

        if (!_missions.TryAcceptMission(fixer, option.Mission, user))
        {
            if (begun)
                _runs.Remove(story.ID);
            return false;
        }

        SyncTeam(_runs[story.ID]);
        return true;
    }

    #endregion

    #region Outcomes

    private void OnMissionEvent(NCFixerMissionEvent args)
    {
        if (Now() is not { } now || FindRun(args.Mission) is not { } found)
            return;

        var (story, run, chapter) = found;
        if (args.Outcome == NCFixerMissionOutcome.Taken)
        {
            // Everyone who works a job of the story is on its team from then on.
            run.Team.Add(args.ProfileId);
            run.Working = true;
            SyncTeam(run);
            return;
        }

        // The whole crew reports the same outcome; the first report moves the story.
        if (!run.Working)
            return;

        run.Working = false;
        var taken = chapter.Options.First(option => option.Mission == args.Mission);
        if (args.Outcome == NCFixerMissionOutcome.Completed)
            Advance(story, run, taken, now);
        else
            Fail(story, run, taken, now);

        SyncTeam(run);
    }

    /// <summary>The story begun this round whose current chapter gives this job.</summary>
    private (NCStorylinePrototype Story, StoryRun Run, NCStoryChapter Chapter)? FindRun(
        ProtoId<NCFixerMissionPrototype> mission)
    {
        foreach (var (storyId, run) in _runs)
        {
            if (run.Status == StoryStatus.Active &&
                _prototypes.TryIndex<NCStorylinePrototype>(storyId, out var story) &&
                story.GetChapter(run.Chapter) is { } chapter &&
                chapter.Options.Any(option => option.Mission == mission))
            {
                return (story, run, chapter);
            }
        }

        return null;
    }

    private void Advance(NCStorylinePrototype story, StoryRun run, NCStoryOption option, NCActiveWorldTime now)
    {
        AddFlags(run, option.SetFlags);
        string Name() => Loc.GetString(story.Name);
        if (option.Next is { } nextId && story.GetChapter(nextId) is { } next)
        {
            MoveTo(run, next, now);
            MessageTeam(run, () => next.Delay > TimeSpan.Zero
                ? Loc.GetString("nc-story-chapter-done-wait", ("story", Name()))
                : Loc.GetString("nc-story-chapter-done", ("story", Name()), ("fixers", FixerNames(next))));
            return;
        }

        run.Status = StoryStatus.Completed;
        MessageTeam(run, () => option.Ending is { } ending
            ? Loc.GetString(ending)
            : Loc.GetString("nc-story-completed", ("story", Name())));
        if (option.Ending is { } endingScene)
            NarrateTeam(run, story, endingScene);
    }

    private void Fail(NCStorylinePrototype story, StoryRun run, NCStoryOption option, NCActiveWorldTime now)
    {
        AddFlags(run, option.FailFlags);
        string Name() => Loc.GetString(story.Name);
        switch (option.OnFail)
        {
            case NCStoryFailure.Branch when option.FailNext is { } failId && story.GetChapter(failId) is { } branch:
                MoveTo(run, branch, now);
                MessageTeam(run, () => option.FailText is { } branchText
                    ? Loc.GetString(branchText)
                    : Loc.GetString("nc-story-chapter-failed-branch", ("story", Name())));
                if (option.FailText is { } branchScene)
                    NarrateTeam(run, story, branchScene);
                break;
            case NCStoryFailure.End:
                run.Status = StoryStatus.Ended;
                MessageTeam(run, () => option.FailText is { } endText
                    ? Loc.GetString(endText)
                    : Loc.GetString("nc-story-ended", ("story", Name())));
                if (option.FailText is { } endScene)
                    NarrateTeam(run, story, endScene);
                break;
            default:
                run.AvailableAt = now.Advance(option.RetryDelay).Ticks;
                run.Pending = option.RetryDelay > TimeSpan.Zero;
                MessageTeam(run, () => Loc.GetString("nc-story-chapter-retry", ("story", Name())));
                break;
        }
    }

    private static void MoveTo(StoryRun run, NCStoryChapter chapter, NCActiveWorldTime now)
    {
        run.Chapter = chapter.Id;
        run.Number++;
        run.AvailableAt = now.Advance(chapter.Delay).Ticks;
        run.Pending = chapter.Delay > TimeSpan.Zero;
    }

    /// <summary>A story's flags land on the story and on everyone in its team, for the stories they start next.</summary>
    private void AddFlags(StoryRun run, List<string> flags)
    {
        if (flags.Count == 0)
            return;

        run.Flags.UnionWith(flags);
        foreach (var member in run.Team)
            ProfileFlags(member).UnionWith(flags);
    }

    /// <summary>Tells the team whose chapter wait just ended which fixer is waiting for them.</summary>
    private void AnnounceReadyChapters()
    {
        if (Now() is not { } now)
            return;

        foreach (var (storyId, run) in _runs)
        {
            if (!run.Pending || run.Status != StoryStatus.Active || now.Ticks < run.AvailableAt ||
                !_prototypes.TryIndex<NCStorylinePrototype>(storyId, out var story) ||
                story.GetChapter(run.Chapter) is not { } chapter)
            {
                continue;
            }

            run.Pending = false;
            MessageTeam(run, () => Loc.GetString("nc-story-chapter-ready",
                ("story", Loc.GetString(story.Name)),
                ("fixers", FixerNames(chapter))));
        }
    }

    #endregion

    #region Admin

    /// <summary>A readable summary of the stories a character is on the team of this round, and its flags.</summary>
    public IReadOnlyList<string> Describe(int profileId)
    {
        var lines = _runs
            .Where(pair => pair.Value.Team.Contains(profileId))
            .OrderBy(pair => pair.Key)
            .Select(pair => $"{pair.Key}: {pair.Value.Status} {pair.Value.Chapter} #{pair.Value.Number}" +
                            $"{(pair.Value.Working ? " (working)" : string.Empty)} (available at " +
                            $"{TimeSpan.FromTicks(pair.Value.AvailableAt)}), team {string.Join(", ", pair.Value.Team.Order())}")
            .ToList();
        lines.Add($"flags: {string.Join(", ", ProfileFlags(profileId).Order())}");
        return lines;
    }

    /// <summary>Kept for tests: there is no stored state to load any more.</summary>
    public void LoadEmptyState(int profileId)
    {
        ProfileFlags(profileId);
    }

    /// <summary>Puts a character's team on a chapter of a story, open right away, adding the character to it.</summary>
    public bool TrySetChapter(int profileId, ProtoId<NCStorylinePrototype> storyId, string chapterId)
    {
        if (!_prototypes.TryIndex(storyId, out var story) || story.GetChapter(chapterId) == null || Now() is not { } now)
            return false;

        if (!_runs.TryGetValue(story.ID, out var run))
        {
            run = new StoryRun();
            run.Flags.UnionWith(ProfileFlags(profileId));
            _runs[story.ID] = run;
        }

        run.Team.Add(profileId);
        run.Chapter = chapterId;
        run.Status = StoryStatus.Active;
        run.AvailableAt = now.Ticks;
        run.Pending = false;
        run.Working = false;
        SyncTeam(run);
        return true;
    }

    /// <summary>Forgets this round's run of a story the character is on the team of, so anyone can start it again.</summary>
    public bool TryResetStory(int profileId, ProtoId<NCStorylinePrototype> storyId)
    {
        if (!_runs.TryGetValue(storyId.Id, out var run) || !run.Team.Contains(profileId))
            return false;

        _runs.Remove(storyId.Id);
        SyncTeam(run);
        return true;
    }

    public bool TrySetFlag(int profileId, string flag, bool value)
    {
        if (string.IsNullOrWhiteSpace(flag))
            return false;

        if (value)
            ProfileFlags(profileId).Add(flag);
        else
            ProfileFlags(profileId).Remove(flag);

        // A flag set for someone working a story (a side objective, an admin) counts for that story too.
        foreach (var run in _runs.Values)
        {
            if (!run.Team.Contains(profileId))
                continue;

            if (value)
                run.Flags.Add(flag);
            else
                run.Flags.Remove(flag);
        }

        return true;
    }

    #endregion

    #region Helpers

    private NCActiveWorldTime? Now()
    {
        return _worldTime.TryGetCurrentTime(out _, out var now) ? now : null;
    }

    private HashSet<string> ProfileFlags(int profileId)
    {
        if (!_flags.TryGetValue(profileId, out var flags))
            _flags[profileId] = flags = new HashSet<string>();
        return flags;
    }

    private static bool FlagsAllow(HashSet<string> flags, List<string> required, List<string> forbidden)
    {
        return required.All(flags.Contains) && !forbidden.Any(flags.Contains);
    }

    private string FixerNames(NCStoryChapter chapter)
    {
        var names = chapter.Options
            .Select(option => _prototypes.TryIndex(option.Mission, out var mission) &&
                              _prototypes.TryIndex(mission.Fixer, out var fixer)
                ? Loc.GetString(fixer.Name)
                : null)
            .OfType<string>()
            .Distinct();
        return string.Join(", ", names);
    }

    /// <summary>The bodies of the team members in the game now, with their sessions.</summary>
    private IEnumerable<(ICommonSession Session, EntityUid Body, int Profile)> TeamInGame(StoryRun run)
    {
        foreach (var session in _players.Sessions)
        {
            if (session.AttachedEntity is { } body &&
                _reputation.TryGetProfile(body, out var profile) &&
                run.Team.Contains(profile))
            {
                yield return (session, body, profile);
            }
        }
    }

    private void MessageTeam(StoryRun run, Func<string> message)
    {
        foreach (var (session, _, _) in TeamInGame(run).ToList())
            _chat.DispatchServerMessage(session, _culture.For(session, message));
    }

    private void OnPrototypesReloaded(PrototypesReloadedEventArgs args)
    {
        if (args.WasModified<NCStorylinePrototype>() || args.WasModified<NCFixerMissionPrototype>())
            Validate();
    }

    /// <summary>Logs broken story links at load, before a player walks into them.</summary>
    private void Validate()
    {
        var owners = new Dictionary<string, string>();
        foreach (var story in _prototypes.EnumeratePrototypes<NCStorylinePrototype>())
        {
            if (story.Chapters.Count == 0)
                Log.Error($"Story {story.ID} has no chapters.");

            var ids = new HashSet<string>();
            foreach (var chapter in story.Chapters)
            {
                if (!ids.Add(chapter.Id))
                    Log.Error($"Story {story.ID} has two chapters {chapter.Id}.");
                if (chapter.Options.Count == 0)
                    Log.Error($"Story {story.ID} chapter {chapter.Id} has no options.");

                foreach (var option in chapter.Options)
                {
                    if (!_prototypes.TryIndex(option.Mission, out var mission))
                    {
                        Log.Error($"Story {story.ID} chapter {chapter.Id} uses missing mission {option.Mission}.");
                        continue;
                    }

                    if (mission.Weight > 0)
                        Log.Warning($"Story mission {mission.ID} also has weight {mission.Weight} in its fixer's random pool.");
                    if (owners.TryGetValue(mission.ID, out var other) && other != $"{story.ID}/{chapter.Id}")
                        Log.Error($"Mission {mission.ID} is used by both {other} and {story.ID}/{chapter.Id}.");
                    owners[mission.ID] = $"{story.ID}/{chapter.Id}";

                    if (option.Next is { } next && story.GetChapter(next) == null)
                        Log.Error($"Story {story.ID} chapter {chapter.Id} leads to missing chapter {next}.");
                    if (option.OnFail == NCStoryFailure.Branch &&
                        (option.FailNext is not { } failNext || story.GetChapter(failNext) == null))
                    {
                        Log.Error($"Story {story.ID} chapter {chapter.Id} branches on failure to a missing chapter.");
                    }
                }

                if (chapter.Options.GroupBy(option => option.Mission).Any(group => group.Count() > 1))
                    Log.Error($"Story {story.ID} chapter {chapter.Id} uses one mission for two options.");
            }
        }
    }

    #endregion

    private enum StoryStatus : byte
    {
        Active,
        Completed,
        Ended,
    }

    /// <summary>One story as it runs this round.</summary>
    private sealed class StoryRun
    {
        public string Chapter = string.Empty;
        public StoryStatus Status = StoryStatus.Active;

        /// <summary>Active world ticks from which the chapter is offered.</summary>
        public long AvailableAt;

        /// <summary>The chapter's place in the team's walk through the story, shown as its number.</summary>
        public int Number = 1;

        /// <summary>The chapter is waiting and the team has not yet been told it is open.</summary>
        public bool Pending;

        /// <summary>Someone in the team is working the chapter's job now.</summary>
        public bool Working;

        /// <summary>Everyone who has worked a job of the story this round.</summary>
        public readonly HashSet<int> Team = new();

        /// <summary>The story's flags: the team's choices and what they did on the way.</summary>
        public readonly HashSet<string> Flags = new();
    }
}
