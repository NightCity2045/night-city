// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Content.Shared._NC.Fixers;
using Content.Shared._NC.Fixers.Conversation;

namespace Content.Server._NC.Fixers;

/// <summary>
/// Crews: the player who takes a job is its leader and can bring up to three others in. The leader invites a
/// player standing at the same fixer; the invited player joins from their own fixer window. Every member works
/// the job, sees it on the map and in the job window, and gains or loses street reputation with it; the money
/// goes to whoever of the crew collects it at the fixer. Each member who joins brings more defenders to every place
/// the job guards. Members leave at the fixer; the leader abandoning the job ends it for the whole crew.
/// </summary>
public sealed partial class NCFixerMissionSystem
{
    public const int MaximumCrew = 4;
    private const float CrewInviteRange = 3f;

    /// <summary>Extra defenders a joining member brings, as a share of an encounter's usual size.</summary>
    private const float CrewDefenderShare = 0.5f;

    /// <summary>Crew member profile to the leader's profile, whose job they work.</summary>
    private readonly Dictionary<int, int> _crewOf = new();

    private sealed record CrewMember(int ProfileId, EntityUid Mind);

    /// <summary>Who each character last finished a job with this round, kept for the story scenes after it.</summary>
    private readonly Dictionary<int, HashSet<int>> _lastCrew = new();

    /// <summary>
    /// The characters this one works a job with now, as leader or member, and the ones it finished its last job
    /// with this round: a crew that has just started the next chapter alone is still the same crew. The character
    /// itself is not among them.
    /// </summary>
    public void GetCrewmates(int profileId, HashSet<int> crewmates)
    {
        crewmates.Clear();
        if (TryGetMission(profileId, out var active))
            crewmates.UnionWith(Profiles(active));
        if (_lastCrew.TryGetValue(profileId, out var last))
            crewmates.UnionWith(last);
        crewmates.Remove(profileId);
    }

    /// <summary>The job a character works, as its leader or as a crew member.</summary>
    /// <summary>
    /// Whether the people of <paramref name="group"/> are the other side of the job rather than its opponents: the
    /// partner and the people around them in a talk, or the partner and the escort of an escorted recon. The crew has
    /// to walk right up to them.
    /// </summary>
    public bool IsCounterpart(int group)
    {
        if (group < 0)
            return false;

        foreach (var active in _active.Values)
        {
            if (active.Id != group)
                continue;

            return _prototypes.TryIndex(active.Mission, out var mission) &&
                   (mission.Kind == NCFixerMissionKind.Talk || mission.Partner != null);
        }

        return false;
    }

    /// <summary>Whether someone works the job whose defenders form <paramref name="group"/>.</summary>
    public bool IsCrew(int group, EntityUid user)
    {
        if (group < 0 || !_minds.TryGetMind(user, out var mind, out _))
            return false;

        foreach (var active in _active.Values)
        {
            if (active.Id == group)
                return Minds(active).Contains(mind);
        }

        return false;
    }

    private bool TryGetMission(int profileId, [NotNullWhen(true)] out ActiveMission? active)
    {
        if (_active.TryGetValue(profileId, out active))
            return true;

        if (_crewOf.TryGetValue(profileId, out var leader) && _active.TryGetValue(leader, out active))
            return true;

        active = null;
        return false;
    }

    private static IEnumerable<int> Profiles(ActiveMission active)
    {
        yield return active.ProfileId;
        foreach (var member in active.Crew)
        {
            yield return member.ProfileId;
        }
    }

    private static IEnumerable<EntityUid> Minds(ActiveMission active)
    {
        yield return active.Mind;
        foreach (var member in active.Crew)
        {
            yield return member.Mind;
        }
    }

    /// <summary>Players at the fixer the leader can invite now.</summary>
    private List<NCFixerCrewCandidate> GetCandidates(Entity<NCFixerComponent> fixer, EntityUid leader, ActiveMission active)
    {
        var candidates = new List<NCFixerCrewCandidate>();
        if (active.Status != NCFixerMissionStatus.Active || active.Crew.Count + 1 + active.Mercenaries.Count >= MaximumCrew)
            return candidates;

        foreach (var session in _players.Sessions)
        {
            if (session.AttachedEntity is not { } other || other == leader ||
                !CanJoin(fixer, other, active, requireInvite: false))
            {
                continue;
            }

            candidates.Add(new NCFixerCrewCandidate(GetNetEntity(other), Name(other)));
        }

        return candidates;
    }

    /// <summary>Invitations of this fixer's crews that the user can accept now.</summary>
    private List<NCFixerCrewInvite> GetInvites(Entity<NCFixerComponent> fixer, EntityUid user, int profileId)
    {
        var invites = new List<NCFixerCrewInvite>();
        foreach (var active in _active.Values)
        {
            if (active.Fixer == fixer.Comp.Fixer && active.Invited.Contains(profileId) &&
                CanJoin(fixer, user, active, requireInvite: true))
            {
                var leaderName = CompOrNull<Content.Shared.Mind.MindComponent>(active.Mind)?.OwnedEntity is { } body
                    ? Name(body)
                    : string.Empty;
                invites.Add(new NCFixerCrewInvite(active.ProfileId, leaderName, active.Mission));
            }
        }

        return invites;
    }

    private bool CanJoin(Entity<NCFixerComponent> fixer, EntityUid user, ActiveMission active, bool requireInvite)
    {
        return active.Status == NCFixerMissionStatus.Active &&
               active.Crew.Count + 1 + active.Mercenaries.Count < MaximumCrew &&
               _reputation.TryGetProfile(user, out var profileId) &&
               !TryGetMission(profileId, out _) &&
               (!requireInvite || active.Invited.Contains(profileId)) &&
               !_mobState.IsIncapacitated(user) &&
               CanWorkFor(fixer.Comp.Fixer, user) &&
               _transform.InRange(Transform(user).Coordinates, Transform(fixer).Coordinates, CrewInviteRange);
    }

    private void OnInvite(Entity<NCFixerComponent> ent, ref NCFixerInviteMessage args)
    {
        if (GetEntity(args.Target) is { Valid: true } target)
            TryInvite(ent, args.Actor, target);
        UpdateUi(ent);
    }

    /// <summary>The leader of a job of this fixer invites a player standing at the fixer into the crew.</summary>
    public bool TryInvite(Entity<NCFixerComponent> fixer, EntityUid leader, EntityUid target)
    {
        if (!_reputation.TryGetProfile(leader, out var leaderProfile) ||
            !_active.TryGetValue(leaderProfile, out var active) ||
            active.Fixer != fixer.Comp.Fixer ||
            active.Remote ||
            target == leader ||
            !CanJoin(fixer, target, active, requireInvite: false) ||
            !_reputation.TryGetProfile(target, out var targetProfile))
        {
            return false;
        }

        active.Invited.Add(targetProfile);
        _popup.PopupEntity(() => Loc.GetString("nc-fixer-crew-invited", ("leader", Name(leader))), target, target);
        _popup.PopupEntity(() => Loc.GetString("nc-fixer-crew-invite-sent", ("member", Name(target))), fixer, leader);
        return true;
    }

    private void OnJoinCrew(Entity<NCFixerComponent> ent, ref NCFixerJoinCrewMessage args)
    {
        TryJoinCrew(ent, args.Actor, args.Leader);
        UpdateUi(ent);
    }

    /// <summary>Joins the crew of a job of this fixer the user was invited into.</summary>
    public bool TryJoinCrew(Entity<NCFixerComponent> fixer, EntityUid user, int leaderProfile)
    {
        if (!_active.TryGetValue(leaderProfile, out var active) ||
            active.Fixer != fixer.Comp.Fixer ||
            !CanJoin(fixer, user, active, requireInvite: true) ||
            !_reputation.TryGetProfile(user, out var profileId) ||
            !_minds.TryGetMind(user, out var mindId, out _))
        {
            return false;
        }

        active.Invited.Remove(profileId);
        active.Crew.Add(new CrewMember(profileId, mindId));
        _crewOf[profileId] = leaderProfile;
        ShareBonuses(active, profileId);
        ReinforceForCrew(active);
        SyncMissionInfo(active);
        RaiseLocalEvent(new NCFixerMissionEvent(profileId, active.Fixer, active.Mission, NCFixerMissionOutcome.Taken, 0, leader: false));
        Notify(active, () => Loc.GetString("nc-fixer-crew-joined", ("member", Name(user))));
        return true;
    }

    /// <summary>A crew member leaves the job; it goes on for the rest of the crew.</summary>
    private bool TryLeaveCrew(int profileId, EntityUid user)
    {
        if (!_crewOf.Remove(profileId, out var leader) || !_active.TryGetValue(leader, out var active))
            return false;

        active.Crew.RemoveAll(member => member.ProfileId == profileId);
        SyncMissionInfo(active);
        Notify(active, () => Loc.GetString("nc-fixer-crew-left", ("member", Name(user))));
        _popup.PopupEntity(() => Loc.GetString("nc-fixer-crew-you-left"), user, user);
        return true;
    }

    /// <summary>Each new member brings more defenders to every place the job guards.</summary>
    private void ReinforceForCrew(ActiveMission active)
    {
        foreach (var (encounterId, place) in active.EncounterPlaces)
        {
            if (TerminatingOrDeleted(place) || !_prototypes.TryIndex(encounterId, out var encounter))
                continue;

            var usual = encounter.Entries.Sum(entry => (entry.Min + entry.Max) / 2f);
            var extra = Math.Max(1, (int) MathF.Ceiling(usual * CrewDefenderShare));
            active.Spawned.AddRange(_guards.SpawnDefenders(place, encounter, active.Id, extra, includeUsual: false));
        }
    }

    private ActiveMission? FindMissionByTarget(EntityUid target)
    {
        foreach (var active in _active.Values)
        {
            if (active.Target == target)
                return active;
        }

        return null;
    }

    /// <summary>Only the crew working the job gets to talk to its partner; anybody else is brushed off.</summary>
    private void OnConversationAttempt(Entity<NCConversationComponent> ent, ref NCConversationAttemptEvent args)
    {
        if (FindMissionByTarget(ent) is not { } active)
            return;

        if (_reputation.TryGetProfile(args.User, out var profileId) && Profiles(active).Contains(profileId))
            return;

        args.Cancelled = true;
        args.Reason = Loc.GetString("nc-fixer-talk-stranger");
    }

    private void OnConversationEnded(Entity<NCConversationComponent> ent, ref NCConversationEndedEvent args)
    {
        if (FindMissionByTarget(ent) is not { } active ||
            active.Status != NCFixerMissionStatus.Active ||
            !_prototypes.TryIndex(active.Mission, out var mission))
        {
            return;
        }

        var name = Loc.GetString(mission.Name);
        switch (args.Outcome)
        {
            case NCConversationOutcome.Won:
                Complete(active, mission);
                break;
            case NCConversationOutcome.Lost:
                Fail(active, mission, Loc.GetString("nc-fixer-mission-talk-lost", ("mission", name)));
                break;
            case NCConversationOutcome.Hostile:
                _guards.Alarm(active.Id, args.User);
                Fail(active, mission, Loc.GetString("nc-fixer-mission-hostile", ("mission", name)));
                break;
        }
    }

    private void ForgetCrew(ActiveMission active)
    {
        // Remember the crew as it finished, so it can watch the next story scene together.
        var profiles = Profiles(active).ToHashSet();
        foreach (var profile in profiles)
        {
            var others = new HashSet<int>(profiles);
            others.Remove(profile);
            _lastCrew[profile] = others;
        }

        foreach (var member in active.Crew)
        {
            _crewOf.Remove(member.ProfileId);
        }

        active.Invited.Clear();
    }
}
