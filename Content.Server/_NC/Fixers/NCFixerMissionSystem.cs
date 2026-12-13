// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Content.Shared._NC.Skill; // NC
using Content.Server._NC.Skill; // NC
using System.Linq;
using Content.Server._NC.Factions;
using Content.Server._NC.Bank;
using Content.Shared.Mind.Components;
using Content.Server._NC.City.Atlas;
using Content.Server._NC.Corporations;
using Content.Server.Chat.Managers;
using Content.Server.GameTicking;
using Content.Shared._NC.City.Map;
using Content.Shared._NC.Coordinates.Systems;
using Content.Shared._NC.Fixers;
using Content.Shared._NC.Fixers.Conversation;
using Content.Shared.DoAfter;
using Content.Shared.GameTicking;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Humanoid;
using Content.Shared.Inventory;
using Content.Shared.Mind;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.PDA;
using Content.Shared.Popups;
using Content.Shared.Roles;
using Content.Shared.Roles.Jobs;
using Content.Shared.Storage.Components;
using Content.Shared.Storage.EntitySystems;
using Robust.Server.GameObjects;
using Robust.Server.Player;
using Robust.Shared.Map;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._NC.Fixers;

/// <summary>
/// Fixer missions. Every fixer offers a few missions drawn from its pool; a player takes one at a time, and it
/// is finished by whoever does the work, but the reward and the street reputation go to the taker.
/// Mission places come from mapped markers; the city atlas names their district and building.
/// </summary>
public sealed partial class NCFixerMissionSystem : EntitySystem
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan CleanupInterval = TimeSpan.FromSeconds(5);
    private const float CleanupPlayerRange = 12f;
    private const float ReconRange = 2f;

    [Dependency] private Content.Server._NC.Localization.NCRecipientCultureSystem _culture = default!;
    [Dependency] private NCSkillSystem _skills = default!; // NC
    [Dependency] private Content.Server._NC.Hints.NCHintSystem _hints = default!; // NC
    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPlayerManager _players = default!;
    [Dependency] private IChatManager _chat = default!;
    [Dependency] private UserInterfaceSystem _ui = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedMindSystem _minds = default!;
    [Dependency] private NCFactionStandingSystem _factionStanding = default!;
    [Dependency] private SharedJobSystem _jobs = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private SharedEntityStorageSystem _entityStorage = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedDoAfterSystem _doAfter = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private NCMapCoordinatesSystem _mapCoordinates = default!;
    [Dependency] private NCCityAtlasSystem _atlas = default!;
    [Dependency] private NCBankSystem _bank = default!;
    [Dependency] private NCCorpContractSystem _goods = default!;
    [Dependency] private NCStreetReputationSystem _reputation = default!;
    [Dependency] private NCMissionGuardSystem _guards = default!;
    [Dependency] private NCAmbientDefenseSystem _ambient = default!;

    private readonly Dictionary<(ProtoId<NCFixerPrototype> Fixer, int Profile), OfferList> _offers = new();
    private readonly Dictionary<int, ActiveMission> _active = new();
    private readonly Dictionary<(EntityUid Fixer, EntityUid Viewer), (int Index, bool Trusted)> _greetings = new();
    private readonly List<EntityUid> _cleanup = new();
    private int _nextMissionId = 1;
    private TimeSpan _nextCheck;
    private TimeSpan _nextCleanup;

    /// <summary>One character's pool of jobs at one fixer.</summary>
    private sealed class OfferList
    {
        public readonly List<ProtoId<NCFixerMissionPrototype>?> Missions = new();
        public TimeSpan NextRefresh;
    }

    private sealed class ActiveMission
    {
        public int Id;
        public ProtoId<NCFixerMissionPrototype> Mission;
        public ProtoId<NCFixerPrototype> Fixer;
        public int ProfileId;
        public EntityUid Mind;
        public TimeSpan Deadline;

        /// <summary>Taken through the Dealer PDA program: no hired guns, paid by transfer to the leader the moment it is done. Player crew still joins at the fixer.</summary>
        public bool Remote;
        public NCFixerMissionStatus Status = NCFixerMissionStatus.Active;
        public EntityUid? Objective;
        public EntityUid? Item;
        public EntityUid? Drop;
        public EntityUid? Target;
        public EntityUid? Terminal;
        public string? TargetName;
        public readonly List<EntityUid> ReconTargets = new();
        public readonly HashSet<EntityUid> ReconVisited = new();
        public string? LaunderTarget;
        public long Laundered;

        /// <summary>Side objective bonuses earned while the job runs, paid out with its reward.</summary>
        public long BonusOwed;
        public readonly List<EntityUid> Spawned = new();

        /// <summary>The body currently carrying this mission's window and action.</summary>
        /// <summary>Mind to the body that carries the job window, for the leader and every member.</summary>
        public readonly Dictionary<EntityUid, EntityUid> InfoBodies = new();

        public readonly List<CrewMember> Crew = new();

        /// <summary>Profiles the leader invited who have not joined yet.</summary>
        public readonly HashSet<int> Invited = new();

        /// <summary>Places the job holds: no usual defenders come out there while it is on.</summary>
        public readonly List<EntityUid> Claims = new();

        /// <summary>Every place the job guards, so joining members can bring reinforcements there.</summary>
        public readonly List<(ProtoId<NCFixerEncounterPrototype> Encounter, EntityUid Place)> EncounterPlaces = new();

        /// <summary>Escorted recon: the partner and escort follow the leader.</summary>
        public bool Escorting;

        /// <summary>Break-in jobs: the timeline of the breach, alarm and squad.</summary>
        public HeistState? Heist;

        /// <summary>Search areas: how far each area's centre sits from the real place, chosen once per place.</summary>
        public readonly Dictionary<EntityUid, System.Numerics.Vector2> AreaOffsets = new();

        /// <summary>Tails: where the subject is on its route and how close it is to making the crew.</summary>
        public TailState? Tail;

        /// <summary>Collection only: units already handed over in the drop, per requirement.</summary>
        public int[] Delivered = [];

        /// <summary>Hired guns working this job; they count toward the crew size but bring no extra guard.</summary>
        public readonly List<EntityUid> Mercenaries = new();

        /// <summary>Last time the crew or its hired guns traded blows; the medtech patches up after a lull.</summary>
        public TimeSpan LastFight;

        /// <summary>When the medtech last patched up each crew member.</summary>
        public readonly Dictionary<EntityUid, TimeSpan> PatchedUp = new();
    }

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<NCFixerComponent, BoundUIOpenedEvent>(OnUiOpened);
        SubscribeLocalEvent<NCFixerComponent, NCFixerAcceptMessage>(OnAccept);
        SubscribeLocalEvent<NCFixerComponent, NCFixerAbandonMessage>(OnAbandon);
        SubscribeLocalEvent<NCFixerComponent, NCFixerCollectPaymentMessage>(OnCollectPayment);
        SubscribeLocalEvent<NCFixerComponent, NCFixerInviteMessage>(OnInvite);
        SubscribeLocalEvent<NCFixerComponent, NCFixerJoinCrewMessage>(OnJoinCrew);
        SubscribeLocalEvent<NCConversationComponent, NCConversationAttemptEvent>(OnConversationAttempt);
        SubscribeLocalEvent<NCConversationComponent, NCConversationEndedEvent>(OnConversationEnded);
        SubscribeLocalEvent<MobStateComponent, NCCityMapCollectMarkersEvent>(OnCollectMarkers);
        SubscribeLocalEvent<NCMissionTerminalComponent, ActivateInWorldEvent>(OnTerminalActivated);
        SubscribeLocalEvent<NCMissionTerminalComponent, NCMissionHackDoAfterEvent>(OnTerminalHacked);
        SubscribeLocalEvent<NCBankTransferredEvent>(OnBankTransferred);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRoundRestart);
        InitializeDrops();
        InitializeProps();
        InitializeInvestigation();
        InitializeTiers();
        InitializeMercenaries();
    }

    private void OnRoundRestart(RoundRestartCleanupEvent args)
    {
        _offers.Clear();
        _active.Clear();
        _leavingMercenaries.Clear();
        _mercenarySelection.Clear();
        _crewOf.Clear();
        _lastCrew.Clear();
        _greetings.Clear();
        _cleanup.Clear();
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        UpdateTiers();
        UpdateMercenaries();
        var now = _timing.CurTime;
        if (now >= _nextCheck)
        {
            _nextCheck = now + CheckInterval;
            foreach (var mission in _active.Values.ToList())
            {
                if (mission.Status == NCFixerMissionStatus.Active)
                    CheckMission(mission, now);
            }

            foreach (var mission in _active.Values.ToList())
                SyncMissionInfo(mission);

            var fixers = EntityQueryEnumerator<NCFixerComponent>();
            while (fixers.MoveNext(out var uid, out var fixer))
            {
                if (_ui.IsUiOpen(uid, NCFixerUiKey.Key))
                    UpdateUi((uid, fixer));
            }
        }

        if (now >= _nextCleanup)
        {
            _nextCleanup = now + CleanupInterval;
            RunCleanup();
        }
    }

    #region Offers

    /// <summary>
    /// The missions a fixer offers this character: a pool of up to the fixer's offer count, drawn only from jobs
    /// the character can take now (staff of the employer, enough street reputation, and a map that has what the
    /// job needs). An empty slot is filled on the next look; a completed job, or the fixer's refresh interval,
    /// draws the whole pool again.
    /// </summary>
    public IReadOnlyList<ProtoId<NCFixerMissionPrototype>?> GetOffers(ProtoId<NCFixerPrototype> fixer, EntityUid user)
    {
        if (!_reputation.TryGetProfile(user, out var profileId) || !CanWorkFor(fixer, user))
            return [];

        var offers = GetOfferList(fixer, profileId);
        var reputation = _reputation.GetReputation(profileId);
        ProtoId<NCFixerMissionPrototype>? current = TryGetMission(profileId, out var active) ? (ProtoId<NCFixerMissionPrototype>?) active.Mission : null;
        for (var slot = 0; slot < offers.Missions.Count; slot++)
        {
            offers.Missions[slot] ??= Draw(fixer, offers.Missions, current, user, reputation);
        }

        return offers.Missions;
    }

    /// <summary>Puts a specific mission of the fixer into one of the character's offer slots.</summary>
    public bool TrySetOffer(ProtoId<NCFixerPrototype> fixer, EntityUid user, int slot, ProtoId<NCFixerMissionPrototype> mission)
    {
        if (!_reputation.TryGetProfile(user, out var profileId) ||
            !_prototypes.TryIndex(mission, out var prototype) || prototype.Fixer != fixer)
        {
            return false;
        }

        var offers = GetOfferList(fixer, profileId);
        if (slot < 0 || slot >= offers.Missions.Count)
            return false;

        offers.Missions[slot] = mission;
        return true;
    }

    private OfferList GetOfferList(ProtoId<NCFixerPrototype> fixer, int profileId)
    {
        var now = _timing.CurTime;
        var prototype = _prototypes.Index(fixer);
        if (!_offers.TryGetValue((fixer, profileId), out var offers) || now >= offers.NextRefresh)
        {
            offers = new OfferList { NextRefresh = now + prototype.RefreshInterval };
            _offers[(fixer, profileId)] = offers;
        }

        while (offers.Missions.Count < prototype.Offers)
        {
            offers.Missions.Add(null);
        }

        return offers;
    }

    private ProtoId<NCFixerMissionPrototype>? Draw(
        ProtoId<NCFixerPrototype> fixer,
        List<ProtoId<NCFixerMissionPrototype>?> taken,
        ProtoId<NCFixerMissionPrototype>? current,
        EntityUid user,
        int reputation)
    {
        var pool = _prototypes.EnumeratePrototypes<NCFixerMissionPrototype>()
            .Where(mission => mission.Fixer == fixer && mission.Weight > 0 &&
                              reputation >= mission.MinimumReputation &&
                              !taken.Contains(mission.ID) && current?.Id != mission.ID &&
                              IsAvailable(mission, user))
            .ToList();
        if (pool.Count == 0)
            return null;

        var roll = _random.NextFloat() * pool.Sum(mission => mission.Weight);
        foreach (var mission in pool)
        {
            roll -= mission.Weight;
            if (roll <= 0)
                return mission.ID;
        }

        return pool[^1].ID;
    }

    /// <summary>Whether the map has what the mission needs: markers, a drop and, for player targets, a target.</summary>
    private bool IsAvailable(NCFixerMissionPrototype mission, EntityUid? taker)
    {
        if (mission.TargetDepartments.Count > 0)
        {
            if (PickPlayerTarget(mission, taker) == null)
                return false;
        }
        else if (mission.Kind == NCFixerMissionKind.Delivery && mission.ItemFromFixer)
        {
            if (mission.Item == null)
                return false;
        }
        else if (mission.Kind == NCFixerMissionKind.Recon)
        {
            if (PickMarker(NCMissionMarkerKind.Objective, mission.Owner, null) == null)
                return false;
        }
        else if (mission.Kind == NCFixerMissionKind.Investigation)
        {
            if (PickMarker(NCMissionMarkerKind.Objective, mission.Owner, null) == null)
                return false;
        }
        else if (mission.Kind == NCFixerMissionKind.Tail)
        {
            if (mission.Item == null || mission.TailDestination is not { } hideout ||
                PickMarker(NCMissionMarkerKind.Objective, mission.Owner, null) == null ||
                PickMarker(NCMissionMarkerKind.Objective, hideout, null) == null)
            {
                return false;
            }
        }
else if (mission.Kind == NCFixerMissionKind.Laundering)
        {
            if (mission.LaunderAmount <= 0 || mission.LaunderAccount is not { } shell || !_bank.TryGetDepartmentAccount(shell, out _))
                return false;
        }
        else if (mission.Kind != NCFixerMissionKind.Collection &&
                 (mission.Item == null || PickMarker(NCMissionMarkerKind.Objective, mission.Owner, null) == null))
        {
            return false;
        }

        return mission.Kind switch
        {
            NCFixerMissionKind.Delivery when mission.DropAtMarker => PickMarker(NCMissionMarkerKind.DeadDrop, DropOwner(mission), null) != null,
            NCFixerMissionKind.Delivery or NCFixerMissionKind.Retrieval or NCFixerMissionKind.Collection or
                NCFixerMissionKind.Investigation => FindFixerDrop(mission.DropFixer ?? mission.Fixer) != null,
            _ => true,
        };
    }

    #endregion

    #region Places

    private EntityUid? PickMarker(NCMissionMarkerKind kind, ProtoId<NCMissionOwnerPrototype>? owner, EntityUid? avoid)
    {
        var candidates = new List<EntityUid>();
        var query = EntityQueryEnumerator<NCMissionMarkerComponent>();
        while (query.MoveNext(out var uid, out var marker))
        {
            if (marker.Kind == kind && (owner == null || marker.Owner == owner) && uid != avoid)
                candidates.Add(uid);
        }

        return candidates.Count == 0 ? null : _random.Pick(candidates);
    }

    /// <summary>Goods the fixer hands over go to a buyer on the mission owner's ground; other drops are anyone's.</summary>
    private static ProtoId<NCMissionOwnerPrototype>? DropOwner(NCFixerMissionPrototype mission)
    {
        return mission.ItemFromFixer ? mission.Owner : null;
    }

    /// <summary>
    /// Whether the user may take this fixer's jobs: anyone for a street fixer, only the employer's staff for a
    /// corporate job board.
    /// </summary>
    public bool CanWorkFor(ProtoId<NCFixerPrototype> fixer, EntityUid user)
    {
        if (!_prototypes.TryIndex(fixer, out var prototype) || prototype.Employer is not { } employer)
            return true;

        return _prototypes.TryIndex(employer, out var account) &&
               account.Department is { } departmentId &&
               _prototypes.TryIndex(departmentId, out var department) &&
               _minds.TryGetMind(user, out var mindId, out _) &&
               _jobs.MindTryGetJobId(mindId, out var job) &&
               job is { } jobId &&
               department.Roles.Contains(jobId);
    }

    private EntityUid? FindFixerDrop(ProtoId<NCFixerPrototype> fixer)
    {
        var query = EntityQueryEnumerator<NCFixerDeadDropComponent>();
        while (query.MoveNext(out var uid, out var drop))
        {
            if (drop.Fixer == fixer)
                return uid;
        }

        return null;
    }

    /// <summary>The job a character is working now, alone or in a crew, and how far it is.</summary>
    public bool TryGetCurrentMission(
        int profileId,
        out ProtoId<NCFixerMissionPrototype> mission,
        out NCFixerMissionStatus status)
    {
        mission = default;
        status = default;
        if (!TryGetMission(profileId, out var active))
            return false;

        mission = active.Mission;
        status = active.Status;
        return true;
    }

    /// <summary>The fixer of this prototype standing on the map, if any.</summary>
    public Entity<NCFixerComponent>? FindFixer(ProtoId<NCFixerPrototype> fixer)
    {
        var query = EntityQueryEnumerator<NCFixerComponent>();
        while (query.MoveNext(out var uid, out var component))
        {
            if (component.Fixer == fixer)
                return (uid, component);
        }

        return null;
    }

    /// <summary>Where a fixer stands, named through the city atlas.</summary>
    public NCMissionPlace? DescribeFixer(ProtoId<NCFixerPrototype> fixer) =>
        FindFixer(fixer) is { } found ? Describe(found.Owner) : null;

    /// <summary>The job's objective as the crew sees it: a search area names the district only.</summary>
    private NCMissionPlace? DescribeObjective(ActiveMission active)
    {
        var objective = Describe(active.Objective);
        if (objective != null && _prototypes.TryIndex(active.Mission, out var mission) && mission.SearchRadius > 0f)
            objective = objective with { Building = null, SearchRadius = (int) MathF.Ceiling(mission.SearchRadius) };
        return objective;
    }

    private NCMissionPlace? Describe(EntityUid? place)
    {
        if (place is not { } uid || Deleted(uid) || !_mapCoordinates.TryGetCoordinates(uid, out var coordinates))
            return null;

        _atlas.GetLocation(uid, out var district, out var building);
        var owner = TryComp<NCMissionMarkerComponent>(uid, out var marker) ? marker.Owner : (ProtoId<NCMissionOwnerPrototype>?) null;
        return new NCMissionPlace(district, building, coordinates.Z, owner);
    }

    /// <summary>A random living player of one of the mission's target departments, never the taker.</summary>
    private EntityUid? PickPlayerTarget(NCFixerMissionPrototype mission, EntityUid? taker)
    {
        var roles = new HashSet<ProtoId<JobPrototype>>();
        foreach (var department in mission.TargetDepartments)
        {
            if (_prototypes.TryIndex(department, out var prototype))
                roles.UnionWith(prototype.Roles);
        }

        var candidates = new List<EntityUid>();
        foreach (var session in _players.Sessions)
        {
            if (session.AttachedEntity is not { } mob || mob == taker ||
                !_minds.TryGetMind(session, out var mindId, out var mind) || mind.OwnedEntity != mob ||
                _mobState.IsDead(mob) ||
                !_jobs.MindTryGetJobId(mindId, out var job) || job is not { } jobId || !roles.Contains(jobId))
            {
                continue;
            }

            if (mission.Kind == NCFixerMissionKind.Retrieval && GetPda(mob) == null)
                continue;

            candidates.Add(mob);
        }

        return candidates.Count == 0 ? null : _random.Pick(candidates);
    }

    private EntityUid? GetPda(EntityUid mob)
    {
        return _inventory.TryGetSlotEntity(mob, "id", out var item) && HasComp<PdaComponent>(item) ? item : null;
    }

    #endregion

    #region Taking a mission

    private void OnAccept(Entity<NCFixerComponent> ent, ref NCFixerAcceptMessage args)
    {
        TryAccept(ent, args.Slot, args.Actor);
        UpdateUi(ent);
    }

    /// <summary>Gives the user the mission in an offer slot of this fixer.</summary>
    public bool TryAccept(Entity<NCFixerComponent> fixer, int slot, EntityUid user, bool remote = false)
    {
        if (!_reputation.TryGetProfile(user, out var profileId))
            return false;

        // Outsiders have no pool at a corporate board; say why instead of failing silently.
        if (!CanWorkFor(fixer.Comp.Fixer, user))
        {
            _popup.PopupEntity(() => Loc.GetString("nc-fixer-not-employee"), remote ? user : fixer.Owner, user);
            return false;
        }

        var offers = GetOffers(fixer.Comp.Fixer, user);
        if (slot < 0 || slot >= offers.Count || offers[slot] is not { } missionId ||
            !TryAcceptMission(fixer, missionId, user, remote))
        {
            return false;
        }

        if (_offers.TryGetValue((fixer.Comp.Fixer, profileId), out var list))
            list.Missions[slot] = null;
        return true;
    }

    /// <summary>
    /// Gives the user one specific mission of this fixer, whether it comes from the offer pool or from a story.
    /// </summary>
    public bool TryAcceptMission(Entity<NCFixerComponent> fixer, ProtoId<NCFixerMissionPrototype> missionId, EntityUid user,
        bool remote = false)
    {
        // A remote job speaks to the taker, not to a fixer who may be across the city.
        var at = remote ? user : fixer.Owner;
        if (!_reputation.TryGetProfile(user, out var profileId) ||
            !_minds.TryGetMind(user, out var mindId, out _) ||
            !_prototypes.TryIndex(missionId, out var mission) ||
            mission.Fixer != fixer.Comp.Fixer)
        {
            return false;
        }

        if (TryGetMission(profileId, out _))
        {
            _popup.PopupEntity(() => Loc.GetString("nc-fixer-already-busy"), at, user);
            return false;
        }

        if (!CanWorkFor(fixer.Comp.Fixer, user))
        {
            _popup.PopupEntity(() => Loc.GetString("nc-fixer-not-employee"), at, user);
            return false;
        }

        if (_reputation.GetReputation(profileId) < mission.MinimumReputation)
        {
            _popup.PopupEntity(() => Loc.GetString("nc-fixer-not-trusted"), at, user);
            return false;
        }

        var active = new ActiveMission
        {
            Id = _nextMissionId++,
            Mission = missionId,
            Fixer = fixer.Comp.Fixer,
            ProfileId = profileId,
            Mind = mindId,
            Deadline = _timing.CurTime + mission.TimeLimit,
            Remote = remote,
        };

        if (!TryStart(active, mission, user))
        {
            Cleanup(active);
            _popup.PopupEntity(() => Loc.GetString("nc-fixer-mission-unavailable"), at, user);
            return false;
        }

        _active[profileId] = active;
        RaiseLocalEvent(new NCFixerMissionEvent(profileId, active.Fixer, active.Mission, NCFixerMissionOutcome.Taken, 0));
        SyncMissionInfo(active);
        Notify(active, () => Loc.GetString("nc-fixer-mission-taken", ("mission", Loc.GetString(mission.Name))));
        _hints.TryShow(user, "NCHintMissionTaken"); // NC
        return true;
    }

    private bool TryStart(ActiveMission active, NCFixerMissionPrototype mission, EntityUid taker)
    {
        if (mission.TargetDepartments.Count > 0)
        {
            if (PickPlayerTarget(mission, taker) is not { } target)
                return false;

            active.Target = target;
            active.TargetName = Name(target);
            if (mission.Kind == NCFixerMissionKind.Retrieval)
                active.Item = GetPda(target);
        }
        else if (mission.Kind == NCFixerMissionKind.Delivery && mission.ItemFromFixer)
        {
            // The fixer hands the goods over: straight into the taker's hands, or at their feet.
            if (mission.Item is not { } cargo)
                return false;

            active.Item = SpawnMissionEntity(active, cargo, Transform(taker).Coordinates);
            _hands.TryPickupAnyHand(taker, active.Item.Value);
        }
        else if (mission.Kind == NCFixerMissionKind.Recon)
        {
            if (!TryStartRecon(active, mission, taker))
                return false;
        }
        else if (mission.Kind == NCFixerMissionKind.Laundering)
        {
            if (!TryStartLaundering(active, mission))
                return false;
        }
        else if (mission.Kind == NCFixerMissionKind.Investigation)
        {
            if (!TryStartInvestigation(active, mission))
                return false;
        }
        else if (mission.Kind == NCFixerMissionKind.Tail)
        {
            if (!TryStartTail(active, mission))
                return false;
        }
        else if (mission.Kind == NCFixerMissionKind.Retrieval && mission.Terminal is { } heistTerminal &&
                 mission.Heist is { } heist)
        {
            if (!TryStartHeist(active, mission, heist, heistTerminal))
                return false;
        }
        else if (mission.Kind == NCFixerMissionKind.Retrieval && mission.Terminal is { } terminal)
        {
            // The item does not exist yet: it comes out of the terminal once someone hacks it.
            if (PickMarker(NCMissionMarkerKind.Objective, mission.Owner, null) is not { } objective)
                return false;

            active.Objective = objective;
            active.Terminal = SpawnMissionEntity(active, terminal, Transform(objective).Coordinates);
            EnsureComp<NCMissionTerminalComponent>(active.Terminal.Value);
        }
        else if (mission.Kind != NCFixerMissionKind.Collection)
        {
            if (mission.Item is not { } item ||
                PickMarker(NCMissionMarkerKind.Objective, mission.Owner, null) is not { } objective)
            {
                return false;
            }

            active.Objective = objective;
            active.Item = SpawnMissionEntity(active, item, Transform(objective).Coordinates);
            if (mission.Kind == NCFixerMissionKind.Talk)
            {
                if (mission.Conversation is not { } conversation)
                    return false;

                active.Target = active.Item;
                AddComp(active.Item.Value, new NCConversationComponent { Conversation = conversation });
                _guards.MakeGuard(active.Item.Value, active.Id,
                    mission.Encounter is { } talkEncounter ? _prototypes.Index(talkEncounter) : null);
            }
            else if (mission.Kind is NCFixerMissionKind.Elimination or NCFixerMissionKind.Beating)
            {
                active.Target = active.Item;
                _guards.MakeGuard(active.Item.Value, active.Id,
                    mission.Encounter is { } targetEncounter ? _prototypes.Index(targetEncounter) : null);
            }
        }

        switch (mission.Kind)
        {
            case NCFixerMissionKind.Delivery when mission.DropAtMarker:
                if (PickMarker(NCMissionMarkerKind.DeadDrop, DropOwner(mission), active.Objective) is not { } dropMarker)
                    return false;
                active.Drop = SpawnMissionEntity(active, "NCFixerMissionDeadDrop", Transform(dropMarker).Coordinates);
                // Goods handed over by the fixer have no objective: the buyers wait around the drop.
                if (mission.ItemFromFixer && mission.Encounter is { } buyers)
                    SpawnEncounter(active, buyers, dropMarker, taker);
                break;
            case NCFixerMissionKind.Delivery or NCFixerMissionKind.Retrieval or NCFixerMissionKind.Collection or
                NCFixerMissionKind.Investigation:
                active.Drop = FindFixerDrop(mission.DropFixer ?? mission.Fixer);
                if (active.Drop == null)
                    return false;
                break;
        }

        // The objective holds only what the mission puts there, whether or not it is guarded. Recon is the
        // exception: its points are someone's ground, and the people usually standing there are the danger.
        if (mission.Kind != NCFixerMissionKind.Recon && active.Objective is { } claimed)
            Claim(active, claimed);
        if (mission.Kind != NCFixerMissionKind.Recon && mission.Encounter is { } encounter && active.Objective is { } place)
            SpawnEncounter(active, encounter, place, taker);

        SpawnProps(active, mission);
        return true;
    }

    private EntityUid SpawnMissionEntity(ActiveMission active, EntProtoId prototype, EntityCoordinates coordinates)
    {
        var uid = Spawn(prototype, coordinates);
        EnsureComp<NCMissionEntityComponent>(uid).Mission = active.Id;
        active.Spawned.Add(uid);
        return uid;
    }

    /// <summary>Spawns the defenders at guard markers of the objective's owner in the same building, on nearby floors.</summary>
    private void SpawnEncounter(ActiveMission active, ProtoId<NCFixerEncounterPrototype> encounterId, EntityUid objective, EntityUid taker)
    {
        if (!_prototypes.TryIndex(encounterId, out var encounter))
            return;

        active.EncounterPlaces.Add((encounterId, objective));
        // Only the mission's defenders hold the place: whoever usually stands there leaves.
        Claim(active, objective);

        var level = _reputation.TryGetProfile(taker, out var profile) ? _reputation.GetLevel(_reputation.GetReputation(profile)) : 0;
        var extra = (int) MathF.Floor(level * encounter.ExtraPerLevel);
        active.Spawned.AddRange(_guards.SpawnDefenders(objective, encounter, active.Id, extra));
    }

    private void Claim(ActiveMission active, EntityUid place)
    {
        if (active.Claims.Contains(place))
            return;

        active.Claims.Add(place);
        _ambient.Claim(place);
    }

    private string Name(EntityUid uid)
    {
        return MetaData(uid).EntityName;
    }

    #endregion

    #region Progress

    private void CheckMission(ActiveMission active, TimeSpan now)
    {
        if (!_prototypes.TryIndex(active.Mission, out var mission))
        {
            Finish(active);
            return;
        }

        if (now >= active.Deadline)
        {
            Fail(active, mission, Loc.GetString("nc-fixer-mission-expired", ("mission", Loc.GetString(mission.Name))));
            return;
        }

        if ((mission.FailOnHostile || mission.Kind == NCFixerMissionKind.Talk) && AnyGuardHostileToCrew(active))
        {
            Fail(active, mission, Loc.GetString("nc-fixer-mission-hostile", ("mission", Loc.GetString(mission.Name))));
            return;
        }

        switch (mission.Kind)
        {
            case NCFixerMissionKind.Recon:
                CheckRecon(active, mission);
                break;
            case NCFixerMissionKind.Delivery:
            case NCFixerMissionKind.Retrieval:
                UpdateHeist(active, mission, now);
                if (active.Item is { } item && active.Drop is { } drop && !Deleted(drop) && IsInside(item, drop))
                {
                    QueueDel(item);
                    Complete(active, mission);
                }
                else if (active.Item is { } lost && Deleted(lost) ||
                         active.Item == null && active.Terminal is { } terminal && TerminatingOrDeleted(terminal))
                {
                    Fail(active, mission, Loc.GetString("nc-fixer-mission-item-lost", ("mission", Loc.GetString(mission.Name))));
                }
                break;
            case NCFixerMissionKind.Sabotage:
                if (active.Item is not { } targetObject || TerminatingOrDeleted(targetObject))
                    Complete(active, mission);
                break;
            case NCFixerMissionKind.Elimination:
                if (active.Target is not { } target || TerminatingOrDeleted(target) || _mobState.IsDead(target))
                    Complete(active, mission);
                break;
            case NCFixerMissionKind.Beating:
                if (active.Target is not { } victim || TerminatingOrDeleted(victim) || _mobState.IsDead(victim))
                    Fail(active, mission, Loc.GetString("nc-fixer-mission-target-killed", ("mission", Loc.GetString(mission.Name))));
                else if (_mobState.IsCritical(victim))
                    Complete(active, mission);
                break;
            case NCFixerMissionKind.Talk:
                // The conversation decides the outcome; a dead or downed partner ends the talks.
                if (active.Target is not { } partner || TerminatingOrDeleted(partner) || _mobState.IsIncapacitated(partner))
                    Fail(active, mission, Loc.GetString("nc-fixer-mission-talk-partner-lost", ("mission", Loc.GetString(mission.Name))));
                break;
            case NCFixerMissionKind.Investigation:
                CheckInvestigation(active, mission);
                break;
            case NCFixerMissionKind.Tail:
                CheckTail(active, mission, now);
                break;
            case NCFixerMissionKind.Collection:
                // Closing the drop hands goods over piece by piece; an open drop holding the rest finishes the list.
                if (active.Drop is { } collectionDrop && !Deleted(collectionDrop))
                    TakeCollection(active, mission, collectionDrop, partial: false);
                break;
        }
    }

    private bool IsInside(EntityUid item, EntityUid container)
    {
        if (TerminatingOrDeleted(item))
            return false;

        var parent = Transform(item).ParentUid;
        while (parent.IsValid())
        {
            if (parent == container)
                return true;
            if (HasComp<MobStateComponent>(parent))
                return false;
            parent = Transform(parent).ParentUid;
        }

        return false;
    }

    private void Complete(ActiveMission active, NCFixerMissionPrototype mission)
    {
        // The whole crew earns the reputation and a fresh pool drawn with it. Whoever of the crew collects the reward at
        // the fixer gets it, in cash or by transfer to their own account, so a dead leader does not take the money along.
        // A job against the people who hold the objective costs the crew standing with them.
        if (mission.Kind is NCFixerMissionKind.Retrieval or NCFixerMissionKind.Sabotage or
                NCFixerMissionKind.Elimination or NCFixerMissionKind.Beating or NCFixerMissionKind.Recon &&
            CompOrNull<NCMissionMarkerComponent>(active.Objective)?.Owner is { } owner)
        {
            _factionStanding.RecordJob(Profiles(active).ToList(), owner);
        }

        foreach (var profile in Profiles(active).ToList())
        {
            var leader = profile == active.ProfileId;
            RaiseLocalEvent(new NCFixerMissionEvent(profile, active.Fixer, mission.ID, NCFixerMissionOutcome.Completed,
                leader ? mission.Reward : 0, leader));
            _reputation.AddReputation(profile, mission.ReputationGain);
            _offers.Remove((active.Fixer, profile));
        }

        var payment = active.Remote ? NCFixerPayment.Transfer : mission.Payment ?? _prototypes.Index(active.Fixer).Payment;
        var name = Loc.GetString(mission.Name);
        var reward = mission.Reward + active.BonusOwed;

        // Taken through the PDA: the wire goes out the moment the job is done, no trip to the fixer and no fee.
        if (active.Remote && _bank.TryPayFixer(active.ProfileId, reward, mission.ID))
        {
            Notify(active, () => Loc.GetString("nc-fixer-mission-paid-remote", ("mission", name), ("reward", reward)));
            Finish(active);
            return;
        }

        var fixer = _prototypes.Index(active.Fixer);
        if (payment == NCFixerPayment.Employer && fixer.Employer is { } employer &&
            _bank.TryPayContract(employer, fixer.EmployerCorporation ?? employer, reward, fixer.EmployerShare, mission.ID, null))
        {
            Notify(active, () => Loc.GetString("nc-fixer-mission-paid-employer", ("mission", name), ("reward", reward)));
            Finish(active);
            return;
        }

        if (payment == NCFixerPayment.DeadDrop && FindFixerDrop(active.Fixer) is { } drop)
        {
            var cash = _bank.SpawnCash(Transform(drop).Coordinates, (int) reward);
            if (!_entityStorage.Insert(cash, drop))
                _transform.SetCoordinates(cash, Transform(drop).Coordinates);
            Notify(active, () => Loc.GetString("nc-fixer-mission-paid-drop", ("mission", name), ("reward", reward)));
            Finish(active);
            return;
        }

        // In person and by transfer, or when the other ways were not possible: the fixer pays whoever of the crew
        // comes back for it.
        active.Status = NCFixerMissionStatus.AwaitingPayment;
        Notify(active, () => Loc.GetString(payment == NCFixerPayment.Transfer
            ? "nc-fixer-mission-collect-transfer"
            : "nc-fixer-mission-come-back", ("mission", name)));
        Cleanup(active);
        SyncMissionInfo(active);
    }

    private void Fail(ActiveMission active, NCFixerMissionPrototype mission, string message)
    {
        foreach (var profile in Profiles(active).ToList())
        {
            RaiseLocalEvent(new NCFixerMissionEvent(profile, active.Fixer, mission.ID, NCFixerMissionOutcome.Failed, 0,
                profile == active.ProfileId));
            _reputation.AddReputation(profile, -mission.ReputationLoss);
        }

        Notify(active, () => message);
        if (mission.Kind == NCFixerMissionKind.Laundering && active.LaunderTarget != null)
            TakeBackLaundering(active, mission);

        Finish(active);
    }

    private void Finish(ActiveMission active)
    {
        DismissMercenaries(active);
        _active.Remove(active.ProfileId);
        foreach (var place in active.Claims)
            _ambient.Release(place);
        active.Claims.Clear();
        ClearMissionInfo(active);
        ForgetCrew(active);
        Cleanup(active);
    }

    private void Cleanup(ActiveMission active)
    {
        foreach (var uid in active.Spawned)
        {
            if (!Deleted(uid))
                _cleanup.Add(uid);
        }

        active.Spawned.Clear();
    }

    /// <summary>Deletes leftover mission entities once no player is close enough to see it happen.</summary>
    private void RunCleanup()
    {
        for (var i = _cleanup.Count - 1; i >= 0; i--)
        {
            var uid = _cleanup[i];
            if (TerminatingOrDeleted(uid))
            {
                _cleanup.RemoveAt(i);
                continue;
            }

            // Loot somebody picked up is theirs now; it stays wherever they leave it.
            if (TryComp<NCMissionLootComponent>(uid, out var loot) && loot.Taken)
            {
                _cleanup.RemoveAt(i);
                continue;
            }

            if (IsHeldByPlayer(uid) || PlayerNearby(uid))
                continue;

            QueueDel(uid);
            _cleanup.RemoveAt(i);
        }
    }

    private bool IsHeldByPlayer(EntityUid uid)
    {
        var parent = Transform(uid).ParentUid;
        while (parent.IsValid())
        {
            if (HasComp<ActorComponent>(parent))
                return true;
            parent = Transform(parent).ParentUid;
        }

        return false;
    }

    private bool PlayerNearby(EntityUid uid)
    {
        var position = _transform.GetMapCoordinates(uid);
        foreach (var session in _players.Sessions)
        {
            if (session.AttachedEntity is not { } mob)
                continue;

            var other = _transform.GetMapCoordinates(mob);
            if (other.MapId == position.MapId && (other.Position - position.Position).Length() < CleanupPlayerRange)
                return true;
        }

        return false;
    }

    private void Notify(ActiveMission active, Func<string> message)
    {
        foreach (var mindId in Minds(active))
        {
            if (TryComp<MindComponent>(mindId, out var mind) && mind.UserId is { } userId &&
                _players.TryGetSessionById(userId, out var session))
            {
                _chat.DispatchServerMessage(session, _culture.For(session, message));
            }
        }
    }

    #endregion

    #region Terminals

    private void OnTerminalActivated(Entity<NCMissionTerminalComponent> ent, ref ActivateInWorldEvent args)
    {
        if (args.Handled || !args.Complex)
            return;

        args.Handled = true;
        TryStartHack(ent, args.User);
    }

    /// <summary>Starts hacking a mission terminal. Anyone can do it; the shard goes to whoever finishes.</summary>
    public bool TryStartHack(Entity<NCMissionTerminalComponent> ent, EntityUid user)
    {
        if (ent.Comp.Hacked || FindMissionByTerminal(ent) is not { } hackMission)
        {
            _popup.PopupEntity(() => Loc.GetString("nc-mission-terminal-empty"), ent, user);
            return false;
        }

        if (!CanHackHeist(hackMission, user, ent))
            return false;

        // NC: hacking a mission terminal needs hacking.
        if (!_skills.TryUse(NCTechSkills.Hacking, ent, user))
            return false;

        if (!_doAfter.TryStartDoAfter(new DoAfterArgs(EntityManager, user, ent.Comp.HackTime, new NCMissionHackDoAfterEvent(), ent, ent)
            {
                BreakOnMove = true,
                BreakOnDamage = true,
                NeedHand = true,
            }))
        {
            return false;
        }

        _popup.PopupEntity(() => Loc.GetString("nc-mission-terminal-hacking"), ent, user);
        return true;
    }

    private void OnTerminalHacked(Entity<NCMissionTerminalComponent> ent, ref NCMissionHackDoAfterEvent args)
    {
        if (args.Handled || args.Cancelled)
            return;

        args.Handled = true;
        CompleteHack(ent, args.User);
    }

    /// <summary>Finishes a hack: the mission's item comes out of the terminal into the hacker's hands.</summary>
    public bool CompleteHack(Entity<NCMissionTerminalComponent> ent, EntityUid user)
    {
        if (ent.Comp.Hacked || FindMissionByTerminal(ent) is not { } active ||
            !_prototypes.TryIndex(active.Mission, out var mission) || mission.Item is not { } item)
        {
            return false;
        }

        if (!TryFinishHeistHack(active, mission, ent, user))
            return false;

        ent.Comp.Hacked = true;
        active.Item = SpawnMissionEntity(active, item, Transform(ent).Coordinates);
        _hands.TryPickupAnyHand(user, active.Item.Value);
        _popup.PopupEntity(() => Loc.GetString("nc-mission-terminal-hacked"), ent, user);
        return true;
    }

    private ActiveMission? FindMissionByTerminal(EntityUid terminal)
    {
        foreach (var active in _active.Values)
        {
            if (active.Terminal == terminal && active.Status == NCFixerMissionStatus.Active)
                return active;
        }

        return null;
    }

    #endregion

    #region Fixer conversation

    private void OnAbandon(Entity<NCFixerComponent> ent, ref NCFixerAbandonMessage args)
    {
        // A member walks away alone; only the leader can call the whole job off.
        if (_reputation.TryGetProfile(args.Actor, out var memberProfile) &&
            _crewOf.TryGetValue(memberProfile, out var leaderProfile) &&
            _active.TryGetValue(leaderProfile, out var crewJob) &&
            crewJob.Fixer == ent.Comp.Fixer)
        {
            TryLeaveCrew(memberProfile, args.Actor);
        }
        else if (_reputation.TryGetProfile(args.Actor, out var profileId) &&
            _active.TryGetValue(profileId, out var active) &&
            active.Fixer == ent.Comp.Fixer &&
            active.Status == NCFixerMissionStatus.Active &&
            _prototypes.TryIndex(active.Mission, out var mission))
        {
            Fail(active, mission, Loc.GetString("nc-fixer-mission-abandoned", ("mission", Loc.GetString(mission.Name))));
        }

        UpdateUi(ent);
    }

    private void OnCollectPayment(Entity<NCFixerComponent> ent, ref NCFixerCollectPaymentMessage args)
    {
        TryCollectPayment(ent, args.Actor);
        UpdateUi(ent);
    }

    /// <summary>
    /// Pays the reward, with the bonuses earned on the way, to whoever of the crew comes back to the fixer who gave
    /// the job first: by transfer to their own account from a fixer who pays that way, else in cash. The crew sorts
    /// the money out between themselves.
    /// </summary>
    public bool TryCollectPayment(Entity<NCFixerComponent> ent, EntityUid user)
    {
        if (!_reputation.TryGetProfile(user, out var profileId) ||
            !TryGetMission(profileId, out var active) ||
            active.Fixer != ent.Comp.Fixer ||
            active.Status != NCFixerMissionStatus.AwaitingPayment ||
            !_prototypes.TryIndex(active.Mission, out var mission))
        {
            return false;
        }

        var reward = mission.Reward + active.BonusOwed;
        var payment = active.Remote ? NCFixerPayment.Transfer : mission.Payment ?? _prototypes.Index(active.Fixer).Payment;
        if (payment == NCFixerPayment.Transfer && _bank.TryPayFixer(profileId, reward, mission.ID))
        {
            _popup.PopupEntity(() => Loc.GetString("nc-fixer-paid-transfer", ("reward", reward)), ent, user);
        }
        else
        {
            _bank.GiveCashTo(user, (int) reward);
            _popup.PopupEntity(() => Loc.GetString("nc-fixer-paid-in-person", ("reward", reward)), ent, user);
        }

        Finish(active);
        return true;
    }

    /// <summary>
    /// Adds a side objective's bonus to the reward of the leader's running job, so it goes to whoever collects the
    /// reward. False when that job is over.
    /// </summary>
    public bool TryAddBonus(int leaderProfile, long amount)
    {
        if (amount <= 0 || !_active.TryGetValue(leaderProfile, out var active))
            return false;

        active.BonusOwed += amount;
        return true;
    }

    /// <summary>The status of a character's current mission, if it has one.</summary>
    public bool TryGetActiveMission(int profileId, out ProtoId<NCFixerMissionPrototype> mission, out NCFixerMissionStatus status)
    {
        mission = default;
        status = default;
        if (!TryGetMission(profileId, out var active))
            return false;

        mission = active.Mission;
        status = active.Status;
        return true;
    }

    /// <summary>Entities spawned for a character's current mission: the item or target first, then defenders.</summary>
    public IReadOnlyList<EntityUid> GetMissionEntities(int profileId)
    {
        return TryGetMission(profileId, out var active) ? active.Spawned : [];
    }

    private void OnUiOpened(Entity<NCFixerComponent> ent, ref BoundUIOpenedEvent args)
    {
        // Each viewer is greeted by their own standing: a trusted runner hears the lines for someone the fixer knows.
        var fixer = _prototypes.Index(ent.Comp.Fixer);
        _reputation.TryGetProfile(args.Actor, out var profile);
        var trusted = fixer.TrustedGreetings.Count > 0 &&
                      _reputation.GetLevel(_reputation.GetReputation(profile)) >= NCFixerPrototype.TrustedGreetingLevel;
        var greetings = trusted ? fixer.TrustedGreetings.Count : fixer.Greetings.Count;
        _greetings[(ent.Owner, args.Actor)] = (greetings > 0 ? _random.Next(greetings) : 0, trusted);
        UpdateUi(ent);
        RaiseLocalEvent(new NCFixerOpenedEvent(ent, args.Actor));
    }

    public void UpdateUi(Entity<NCFixerComponent> ent)
    {
        foreach (var actor in _ui.GetActors(ent.Owner, NCFixerUiKey.Key).ToList())
        {
            _reputation.TryGetProfile(actor, out var profileId);
            var reputation = _reputation.GetReputation(profileId);
            var offers = GetOffers(ent.Comp.Fixer, actor);
            var lines = new List<NCFixerOffer>();
            for (var slot = 0; slot < offers.Count; slot++)
            {
                // Reputation lost after the pool was drawn locks a job until the next draw.
                if (offers[slot] is { } id && _prototypes.TryIndex(id, out var prototype))
                    lines.Add(new NCFixerOffer(slot, id, reputation < prototype.MinimumReputation));
            }

            var story = new NCFixerCollectStoryOffersEvent(ent.Comp.Fixer, actor);
            RaiseLocalEvent(story);

            NCFixerActiveMission? current = null;
            var here = false;
            var candidates = new List<NCFixerCrewCandidate>();
            if (TryGetMission(profileId, out var active))
            {
                here = active.Fixer == ent.Comp.Fixer;
                var leader = active.ProfileId == profileId;
                var crew = Minds(active)
                    .Select(mind => CompOrNull<MindComponent>(mind)?.OwnedEntity)
                    .OfType<EntityUid>()
                    .Select(Name)
                    .ToList();
                current = new NCFixerActiveMission(
                    active.Mission,
                    active.Fixer,
                    active.Status,
                    active.Status == NCFixerMissionStatus.Active ? active.Deadline - _timing.CurTime : TimeSpan.Zero,
                    DescribeObjective(active),
                    Describe(active.Drop),
                    active.TargetName,
                    leader,
                    crew);
                if (here && leader)
                    candidates = GetCandidates(ent, actor, active);
            }

            var invites = current == null ? GetInvites(ent, actor, profileId) : new List<NCFixerCrewInvite>();
            var mercenaries = new List<NCFixerMercenaryOffer>();
            var mercenarySlots = 0;
            var hired = new List<string>();
            if (current != null && TryGetMission(profileId, out var hiring))
            {
                hired = hiring.Mercenaries.Where(merc => !TerminatingOrDeleted(merc)).Select(Name).ToList();
                if (here && current.Leader)
                    mercenaries = GetMercenaryOffers(ent, hiring, out mercenarySlots);
            }

            // The pool, reputation and crew are personal, so each viewer gets its own window.
            _ui.ServerSendUiMessage(ent.Owner, NCFixerUiKey.Key, new NCFixerUiState(
                ent.Comp.Fixer,
                _greetings.GetValueOrDefault((ent.Owner, actor)).Index,
                _greetings.GetValueOrDefault((ent.Owner, actor)).Trusted,
                reputation,
                _reputation.GetLevel(reputation),
                lines,
                story.Offers,
                current,
                here,
                candidates,
                invites,
                mercenaries,
                mercenarySlots,
                hired), actor);
        }
    }

    /// <summary>Shows the taker where the mission objective and drop are on the city map.</summary>
    private void OnCollectMarkers(Entity<MobStateComponent> ent, ref NCCityMapCollectMarkersEvent args)
    {
        if (!_reputation.TryGetProfile(ent, out var profileId) ||
            !TryGetMission(profileId, out var active) ||
            active.Status != NCFixerMissionStatus.Active ||
            !_prototypes.TryIndex(active.Mission, out var mission))
        {
            return;
        }

        // Player targets are hunted, not tracked: only mapped places get a marker.
        if (active.ReconTargets.Count > 0 && mission.Kind != NCFixerMissionKind.Tail)
        {
            foreach (var point in active.ReconTargets)
            {
                if (!active.ReconVisited.Contains(point))
                    AddMarker(args.Markers, point, "nc-fixer-map-recon", active, mission.SearchRadius);
            }
        }
        else
        {
            // A tail shows only where the subject starts: following them is the job.
            AddMarker(args.Markers, active.Objective, "nc-fixer-map-objective", active, mission.SearchRadius);
        }

        AddMarker(args.Markers, active.Drop, "nc-fixer-map-drop");
    }

    private void AddMarker(
        List<Content.Shared._NC.City.Map.NCCityMapMarker> markers,
        EntityUid? place,
        string label,
        ActiveMission? active = null,
        float searchRadius = 0f)
    {
        if (place is not { } uid || Deleted(uid) || !_mapCoordinates.TryGetCoordinates(uid, out var coordinates))
            return;

        var position = coordinates.Position;
        var area = searchRadius > 0f && active != null;
        if (area)
            position += AreaOffset(active!, uid, searchRadius);

        markers.Add(new Content.Shared._NC.City.Map.NCCityMapMarker(
            Loc.GetString(label),
            coordinates.NetworkId.ToString(),
            coordinates.Z,
            position,
            true,
            area ? searchRadius : 0f));
    }

    /// <summary>
    /// Where a search area's centre sits relative to the real place: picked once, anywhere up to two thirds of
    /// the radius away, so the place is inside the circle but not given away by its centre.
    /// </summary>
    private System.Numerics.Vector2 AreaOffset(ActiveMission active, EntityUid place, float radius)
    {
        if (!active.AreaOffsets.TryGetValue(place, out var offset))
        {
            var angle = _random.NextFloat() * MathF.Tau;
            var distance = MathF.Sqrt(_random.NextFloat()) * radius * 2f / 3f;
            offset = new System.Numerics.Vector2(MathF.Cos(angle), MathF.Sin(angle)) * distance;
            active.AreaOffsets[place] = offset;
        }

        return offset;
    }

    #endregion
}
