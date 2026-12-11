// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Linq;
using System.Numerics;
using Content.Server._NC.Combat.Damage;
using Content.Server._NC.Medical.Autodoc;
using Content.Server._NC.Medical.Bleeding;
using Content.Server.NPC;
using Content.Server.NPC.HTN;
using Content.Shared._NC.Fixers;
using Content.Shared.Dataset;
using Content.Shared.Random.Helpers;
using Content.Shared._NC.Medical.Wounds;
using Content.Shared._NC.Pointing;
using Content.Shared.Mind;
using Content.Shared.Mobs.Components;
using Content.Shared.NPC.Systems;
using Content.Shared.Pointing;
using Content.Shared.Popups;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.Server._NC.Fixers;

/// <summary>
/// Hired guns. The leader of a combat job rents them from the job's fixer for a fixed price set by the job's tier,
/// paid up front; players and mercs together make at most <see cref="MaximumCrew"/>. Mercs follow the crew and
/// take orders by pointing (Shift + middle mouse): at yourself to follow, at a crew member to guard them, at anyone
/// else to attack, at a tile or an object to hold there, at one of the mercs to give the next order to that merc
/// alone. They fight back whoever hits them or the crew and join the fight once the job's guards turn on the crew,
/// but never start it themselves. A medtech stabilises downed crew members a few times per job and patches the
/// crew up after a fight. Their gear is the fixer's: it goes with them when the job ends and no pawn buyer takes it.
/// </summary>
public sealed partial class NCFixerMissionSystem
{
    private static readonly TimeSpan MercenaryUpdateInterval = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan MercenaryLeaveDelay = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan MercenarySelectionTime = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan MercenaryTreatmentTime = TimeSpan.FromSeconds(6);

    /// <summary>The medtech patches the crew up once nobody has fought for this long.</summary>
    private static readonly TimeSpan MercenaryLullTime = TimeSpan.FromSeconds(30);

    /// <summary>The medtech patches one crew member up at most this often.</summary>
    private static readonly TimeSpan MercenaryPatchCooldown = TimeSpan.FromMinutes(2);

    /// <summary>Mercs this far from the one giving an order do not hear it.</summary>
    private const float MercenaryOrderRange = 15f;

    /// <summary>A medtech goes to a downed crew member this close.</summary>
    private const float MercenaryMedicRange = 15f;

    private const float MercenaryReach = 1.6f;

    /// <summary>Blood a patch-up after a fight brings the patient back to.</summary>
    private const float MercenaryPatchBlood = 0.85f;

    /// <summary>A merc holding a post walks onto it and stays within this of it.</summary>
    private const float PostCloseRange = 0.5f;
    private const float PostRange = 1f;

    private const string FollowCloseRangeKey = "FollowCloseRange";
    private const string FollowRangeKey = "FollowRange";

    /// <summary>Jobs mercs can work: loud ones. Talks, tails and scenes need a quiet hand.</summary>
    private static readonly HashSet<NCFixerMissionKind> MercenaryKinds =
    [
        NCFixerMissionKind.Delivery,
        NCFixerMissionKind.Retrieval,
        NCFixerMissionKind.Sabotage,
        NCFixerMissionKind.Elimination,
        NCFixerMissionKind.Collection,
        NCFixerMissionKind.Beating,
        NCFixerMissionKind.Recon,
    ];

    [Dependency] private NpcFactionSystem _factions = default!;
    [Dependency] private NCAutodocSystem _autodoc = default!;
    [Dependency] private NCBleedingSystem _bleeding = default!;
    [Dependency] private MetaDataSystem _metaData = default!;

    private static readonly ProtoId<LocalizedDatasetPrototype> MercenaryNicknames = "NCMercenaryNicknames";

    private readonly List<(EntityUid Merc, int Mission, TimeSpan At)> _leavingMercenaries = new();
    private readonly Dictionary<EntityUid, (EntityUid Merc, TimeSpan Until)> _mercenarySelection = new();
    private TimeSpan _nextMercenaryUpdate;

    private void InitializeMercenaries()
    {
        SubscribeLocalEvent<NCFixerComponent, NCFixerHireMercenaryMessage>(OnHireMercenary);
        SubscribeLocalEvent<NCMercenaryComponent, NCCombatImpactConfirmedEvent>(OnMercenaryHit);
        SubscribeLocalEvent<NCMercenaryEmployerComponent, NCCombatImpactConfirmedEvent>(OnEmployerHit);
        SubscribeLocalEvent<NCMercenaryEmployerComponent, AfterPointedAtEvent>(OnEmployerPointed);
        SubscribeLocalEvent<NCMercenaryEmployerComponent, NCPointedAtTileEvent>(OnEmployerPointedAtTile);
        SubscribeLocalEvent<NCMissionAlarmEvent>(OnMissionAlarm);
    }

    #region Hiring

    private void OnHireMercenary(Entity<NCFixerComponent> ent, ref NCFixerHireMercenaryMessage args)
    {
        TryHireMercenary(ent, args.Actor, args.Mercenary);
        UpdateUi(ent);
    }

    /// <summary>What this fixer rents out for the leader's job now, and how many more can join the crew.</summary>
    private List<NCFixerMercenaryOffer> GetMercenaryOffers(Entity<NCFixerComponent> fixer, ActiveMission active,
        out int slots)
    {
        var offers = new List<NCFixerMercenaryOffer>();
        slots = MercenarySlots(active);
        if (active.Status != NCFixerMissionStatus.Active || MercenaryPrice(active) is not { } price)
            return offers;

        foreach (var mercenary in MercenariesOf(fixer.Comp.Fixer))
            offers.Add(new NCFixerMercenaryOffer(mercenary.ID, price));

        return offers;
    }

    /// <summary>The fixer's own crew of hired guns, or the generic one for a fixer without a crew.</summary>
    private List<NCMercenaryPrototype> MercenariesOf(ProtoId<NCFixerPrototype> fixer)
    {
        var all = _prototypes.EnumeratePrototypes<NCMercenaryPrototype>().OrderBy(m => m.Order).ToList();
        var own = all.Where(m => m.Fixers.Contains(fixer)).ToList();
        return own.Count > 0 ? own : all.Where(m => m.Fixers.Count == 0).ToList();
    }

    /// <summary>A street name for the merc: first name, a nickname in quotes, last name.</summary>
    private void GiveStreetName(EntityUid merc)
    {
        if (!_prototypes.TryIndex(MercenaryNicknames, out var nicknames))
            return;

        var name = Name(merc);
        var nickname = Loc.GetString(_random.Pick(nicknames));
        var split = name.IndexOf(' ');
        _metaData.SetEntityName(merc, split > 0
            ? Loc.GetString("nc-merc-street-name", ("first", name[..split]), ("nickname", nickname), ("last", name[(split + 1)..]))
            : Loc.GetString("nc-merc-street-name-single", ("name", name), ("nickname", nickname)));
    }

    private static int MercenarySlots(ActiveMission active)
    {
        return Math.Max(0, MaximumCrew - 1 - active.Crew.Count - active.Mercenaries.Count);
    }

    /// <summary>The price of one merc for the job, or null when the job takes none (quiet kinds, story chapters).</summary>
    private long? MercenaryPrice(ActiveMission active)
    {
        // Story chapters (weight 0) are the crew's own to play: no hired guns. A job taken through the PDA hires no NPC guns.
        if (active.Remote ||
            !_prototypes.TryIndex(active.Mission, out var mission) ||
            mission.Weight <= 0 ||
            !MercenaryKinds.Contains(mission.Kind) ||
            mission.Partner != null ||
            !_prototypes.TryIndex(mission.Tier, out var tier) ||
            tier.MercenaryPrice <= 0)
        {
            return null;
        }

        return tier.MercenaryPrice;
    }

    /// <summary>The leader of a job of this fixer rents a hired gun for it.</summary>
    public bool TryHireMercenary(Entity<NCFixerComponent> fixer, EntityUid leader, ProtoId<NCMercenaryPrototype> id)
    {
        if (!CanHireMercenary(fixer, leader, id, out var price) ||
            !_reputation.TryGetProfile(leader, out var profile) ||
            !_active.TryGetValue(profile, out var active) ||
            !_prototypes.TryIndex(id, out var prototype) ||
            !_bank.TryGetCharacterAccount(leader, out var account) ||
            !_bank.TryPayPurchase(account, price, Loc.GetString(prototype.Name), leader))
        {
            return false;
        }

        var offset = new Vector2(_random.NextFloat(-1f, 1f), _random.NextFloat(-1f, 1f));
        var merc = Spawn(prototype.Mob, Transform(fixer).Coordinates.Offset(offset));
        var comp = EnsureComp<NCMercenaryComponent>(merc);
        comp.Mission = active.Id;
        comp.Prototype = id;
        comp.StabilisationsLeft = prototype.Stabilisations;
        MarkMercenaryGear(merc, active.Id);
        GiveStreetName(merc);

        active.Mercenaries.Add(merc);
        EnsureEmployers(active);
        Follow(merc, leader);
        Bark(merc, "nc-merc-bark-hired");
        return true;
    }

    public bool CanHireMercenary(Entity<NCFixerComponent> fixer, EntityUid leader, ProtoId<NCMercenaryPrototype> id,
        out long price)
    {
        price = 0;
        string? error = null;
        if (!_reputation.TryGetProfile(leader, out var profile) || !_active.TryGetValue(profile, out var found) ||
            found.Fixer != fixer.Comp.Fixer)
        {
            error = "nc-merc-no-job";
        }
        else if (found.Status != NCFixerMissionStatus.Active)
            error = "nc-merc-no-job";
        else if (MercenaryPrice(found) is not { } cost)
            error = "nc-merc-not-this-job";
        else if (!MercenariesOf(fixer.Comp.Fixer).Any(m => m.ID == id))
            error = "nc-merc-not-offered";
        else if (MercenarySlots(found) <= 0)
            error = "nc-merc-crew-full";
        else if (!_bank.TryGetCharacterAccount(leader, out var account) || account.Balance < cost)
            error = "nc-merc-no-money";
        else
        {
            price = cost;
        }

        if (error == null)
            return true;

        _popup.PopupEntity(() => Loc.GetString(error), fixer, leader);
        return false;
    }

    /// <summary>Everything the merc carries is the fixer's: it vanishes with the job and pawn buyers refuse it.</summary>
    private void MarkMercenaryGear(EntityUid merc, int mission)
    {
        var stack = new Stack<EntityUid>();
        var children = Transform(merc).ChildEnumerator;
        while (children.MoveNext(out var child))
            stack.Push(child);

        while (stack.TryPop(out var item))
        {
            if (HasComp<MobStateComponent>(item))
                continue;

            EnsureComp<NCMercenaryGearComponent>(item).Mission = mission;
            var inner = Transform(item).ChildEnumerator;
            while (inner.MoveNext(out var child))
                stack.Push(child);
        }
    }

    /// <summary>Every crew member's hits and orders reach the job's mercs.</summary>
    private void EnsureEmployers(ActiveMission active)
    {
        foreach (var body in CrewBodies(active))
            EnsureComp<NCMercenaryEmployerComponent>(body).Mission = active.Id;
    }

    private IEnumerable<EntityUid> CrewBodies(ActiveMission active)
    {
        foreach (var mind in Minds(active))
        {
            if (CompOrNull<MindComponent>(mind)?.OwnedEntity is { } body && !TerminatingOrDeleted(body))
                yield return body;
        }
    }

    private ActiveMission? MissionById(int id)
    {
        foreach (var active in _active.Values)
        {
            if (active.Id == id)
                return active;
        }

        return null;
    }

    #endregion

    #region Fighting

    private void OnMercenaryHit(Entity<NCMercenaryComponent> ent, ref NCCombatImpactConfirmedEvent args)
    {
        if (MissionById(ent.Comp.Mission) is { } active)
            Engage(active, args.Instigator);
    }

    private void OnEmployerHit(Entity<NCMercenaryEmployerComponent> ent, ref NCCombatImpactConfirmedEvent args)
    {
        if (MissionById(ent.Comp.Mission) is { } active)
            Engage(active, args.Instigator);
    }

    /// <summary>The job's guards turned on a crew member: the mercs and the guards are at war.</summary>
    private void OnMissionAlarm(ref NCMissionAlarmEvent args)
    {
        if (MissionById(args.Mission) is not { Mercenaries.Count: > 0 } active ||
            !CrewBodies(active).Contains(args.Offender))
        {
            return;
        }

        active.LastFight = _timing.CurTime;
        var query = EntityQueryEnumerator<NCMissionGuardComponent>();
        while (query.MoveNext(out var guard, out var guardComp))
        {
            if (guardComp.Mission != args.Mission)
                continue;

            foreach (var merc in active.Mercenaries)
            {
                if (TerminatingOrDeleted(merc))
                    continue;

                _factions.AggroEntity(merc, guard);
                _factions.AggroEntity(guard, merc);
            }
        }
    }

    /// <summary>Someone hit the crew or a merc: every merc of the job turns on them. Friendly fire is let go.</summary>
    private void Engage(ActiveMission active, EntityUid attacker)
    {
        active.LastFight = _timing.CurTime;
        if (active.Mercenaries.Contains(attacker) || CrewBodies(active).Contains(attacker) ||
            !HasComp<MobStateComponent>(attacker))
        {
            return;
        }

        foreach (var merc in active.Mercenaries)
        {
            if (!TerminatingOrDeleted(merc))
                _factions.AggroEntity(merc, attacker);
        }
    }

    #endregion

    #region Orders

    private void OnEmployerPointed(Entity<NCMercenaryEmployerComponent> ent, ref AfterPointedAtEvent args)
    {
        if (MissionById(ent.Comp.Mission) is not { Mercenaries.Count: > 0 } active)
            return;

        var pointed = args.Pointed;
        var now = _timing.CurTime;

        // Pointing at one of the mercs picks that merc alone for the next order.
        if (active.Mercenaries.Contains(pointed))
        {
            _mercenarySelection[ent.Owner] = (pointed, now + MercenarySelectionTime);
            Bark(pointed, "nc-merc-bark-selected");
            return;
        }

        var mercs = OrderedMercenaries(ent.Owner, active);
        if (mercs.Count == 0)
            return;

        if (pointed == ent.Owner || CrewBodies(active).Contains(pointed))
        {
            foreach (var merc in mercs)
                Follow(merc, pointed);
            Bark(mercs[0], pointed == ent.Owner ? "nc-merc-bark-follow" : "nc-merc-bark-guard");
            return;
        }

        if (HasComp<MobStateComponent>(pointed))
        {
            if (_mobState.IsIncapacitated(pointed))
                return;

            active.LastFight = now;
            foreach (var merc in mercs)
                _factions.AggroEntity(merc, pointed);
            Bark(mercs[0], "nc-merc-bark-attack");
            return;
        }

        Hold(mercs, Transform(pointed).Coordinates);
    }

    private void OnEmployerPointedAtTile(Entity<NCMercenaryEmployerComponent> ent, ref NCPointedAtTileEvent args)
    {
        if (MissionById(ent.Comp.Mission) is not { Mercenaries.Count: > 0 } active)
            return;

        var mercs = OrderedMercenaries(ent.Owner, active);
        if (mercs.Count > 0)
            Hold(mercs, args.Coordinates);
    }

    /// <summary>The mercs an order reaches: the one picked a moment ago, else every merc in earshot.</summary>
    private List<EntityUid> OrderedMercenaries(EntityUid commander, ActiveMission active)
    {
        if (_mercenarySelection.Remove(commander, out var selection) && selection.Until >= _timing.CurTime &&
            active.Mercenaries.Contains(selection.Merc) && CanTakeOrders(selection.Merc))
        {
            return [selection.Merc];
        }

        var from = _transform.GetMapCoordinates(commander);
        return active.Mercenaries
            .Where(CanTakeOrders)
            .Where(merc =>
            {
                var at = _transform.GetMapCoordinates(merc);
                return at.MapId == from.MapId && (at.Position - from.Position).Length() <= MercenaryOrderRange;
            })
            .ToList();
    }

    private bool CanTakeOrders(EntityUid merc)
    {
        return !TerminatingOrDeleted(merc) && !_mobState.IsIncapacitated(merc);
    }

    private void Hold(List<EntityUid> mercs, EntityCoordinates post)
    {
        foreach (var merc in mercs)
        {
            if (TryComp<NCMercenaryComponent>(merc, out var comp))
            {
                comp.FollowTarget = null;
                comp.Post = post;
            }

            HoldPost(merc, post);
        }

        Bark(mercs[0], "nc-merc-bark-hold");
    }

    /// <summary>Walks to the post and stays on it, however close it was pointed.</summary>
    private void HoldPost(EntityUid merc, EntityCoordinates post)
    {
        SetFollowRanges(merc, PostCloseRange, PostRange);
        SetFollowTarget(merc, post);
    }

    private void Follow(EntityUid merc, EntityUid target)
    {
        if (TryComp<NCMercenaryComponent>(merc, out var comp))
        {
            comp.FollowTarget = target;
            comp.Post = null;
        }

        SetFollowRanges(merc, null, null);
        SetFollowTarget(merc, new EntityCoordinates(target, Vector2.Zero));
    }

    private void SetFollowTarget(EntityUid merc, EntityCoordinates target)
    {
        if (TryComp<HTNComponent>(merc, out var htn))
            _npc.SetBlackboard(merc, NPCBlackboard.FollowTarget, target, htn);
    }

    /// <summary>How close the merc walks up to its follow target and how far it may drift; null for the defaults.</summary>
    private void SetFollowRanges(EntityUid merc, float? close, float? range)
    {
        if (!TryComp<HTNComponent>(merc, out var htn))
            return;

        if (close is { } closeRange)
            _npc.SetBlackboard(merc, FollowCloseRangeKey, closeRange, htn);
        else
            htn.Blackboard.Remove<float>(FollowCloseRangeKey);

        if (range is { } followRange)
            _npc.SetBlackboard(merc, FollowRangeKey, followRange, htn);
        else
            htn.Blackboard.Remove<float>(FollowRangeKey);
    }

    private void Bark(EntityUid merc, LocId line)
    {
        _popup.PopupEntity(() => Loc.GetString(line), merc, PopupType.Small);
    }

    #endregion

    #region Medtech and leaving

    private void UpdateMercenaries()
    {
        var now = _timing.CurTime;
        if (now < _nextMercenaryUpdate)
            return;
        _nextMercenaryUpdate = now + MercenaryUpdateInterval;

        for (var i = _leavingMercenaries.Count - 1; i >= 0; i--)
        {
            var (merc, mission, at) = _leavingMercenaries[i];
            if (now < at)
                continue;

            if (!TerminatingOrDeleted(merc))
                QueueDel(merc);
            DeleteMercenaryGear(mission);
            _leavingMercenaries.RemoveAt(i);
        }

        foreach (var active in _active.Values)
        {
            if (active.Mercenaries.Count == 0)
                continue;

            active.Mercenaries.RemoveAll(merc => TerminatingOrDeleted(merc));
            EnsureEmployers(active);
            foreach (var merc in active.Mercenaries)
            {
                if (TryComp<NCMercenaryComponent>(merc, out var comp) &&
                    _prototypes.TryIndex(comp.Prototype, out var prototype) && prototype.Stabilisations > 0 &&
                    !_mobState.IsIncapacitated(merc))
                {
                    UpdateMedtech(active, (merc, comp), now);
                }
            }
        }
    }

    /// <summary>A medtech walks to a downed crew member and stabilises them, or patches the crew up after a fight.</summary>
    private void UpdateMedtech(ActiveMission active, Entity<NCMercenaryComponent> medtech, TimeSpan now)
    {
        var comp = medtech.Comp;
        if (comp.Patient is { } patient)
        {
            if (TerminatingOrDeleted(patient))
            {
                EndTreatment(medtech);
                return;
            }

            if (!InReach(medtech, patient, MercenaryReach))
                return;

            if (comp.WorkUntil == TimeSpan.Zero)
            {
                comp.WorkUntil = now + MercenaryTreatmentTime;
                Bark(medtech, comp.LightTreatment ? "nc-merc-bark-patching" : "nc-merc-bark-stabilising");
                return;
            }

            if (now < comp.WorkUntil)
                return;

            if (comp.LightTreatment)
            {
                _autodoc.Stabilise(patient, MercenaryPatchBlood);
                active.PatchedUp[patient] = now;
            }
            else
            {
                _autodoc.Stabilise(patient);
                comp.StabilisationsLeft--;
            }

            Bark(medtech, "nc-merc-bark-treated");
            EndTreatment(medtech);
            return;
        }

        foreach (var body in CrewBodies(active))
        {
            if (comp.StabilisationsLeft > 0 && _mobState.IsIncapacitated(body) &&
                InReach(medtech, body, MercenaryMedicRange))
            {
                StartTreatment(medtech, body, light: false);
                return;
            }
        }

        if (now - active.LastFight < MercenaryLullTime)
            return;

        foreach (var body in CrewBodies(active))
        {
            if (_mobState.IsIncapacitated(body) ||
                active.PatchedUp.TryGetValue(body, out var last) && now - last < MercenaryPatchCooldown ||
                !InReach(medtech, body, MercenaryMedicRange) ||
                !NeedsPatchUp(body))
            {
                continue;
            }

            StartTreatment(medtech, body, light: true);
            return;
        }
    }

    private bool NeedsPatchUp(EntityUid body)
    {
        if (_bleeding.HasActiveBleeding(body))
            return true;

        return TryComp<NCWoundContainerComponent>(body, out var wounds) &&
               wounds.Wounds.Values.Any(wound => wound.ClosureState == NCWoundClosureState.Open);
    }

    private void StartTreatment(Entity<NCMercenaryComponent> medtech, EntityUid patient, bool light)
    {
        medtech.Comp.Patient = patient;
        medtech.Comp.LightTreatment = light;
        medtech.Comp.WorkUntil = TimeSpan.Zero;
        // Kneel by the patient, not the usual following distance away.
        SetFollowRanges(medtech, 1f, 1.4f);
        SetFollowTarget(medtech, new EntityCoordinates(patient, Vector2.Zero));
        Bark(medtech, light ? "nc-merc-bark-coming-patch" : "nc-merc-bark-coming");
    }

    private void EndTreatment(Entity<NCMercenaryComponent> medtech)
    {
        medtech.Comp.Patient = null;
        medtech.Comp.WorkUntil = TimeSpan.Zero;
        SetFollowRanges(medtech, null, null);
        if (medtech.Comp.FollowTarget is { } back && !TerminatingOrDeleted(back))
            SetFollowTarget(medtech, new EntityCoordinates(back, Vector2.Zero));
        else if (medtech.Comp.Post is { } post)
            HoldPost(medtech, post);
    }

    private bool InReach(EntityUid from, EntityUid to, float range)
    {
        var a = _transform.GetMapCoordinates(from);
        var b = _transform.GetMapCoordinates(to);
        return a.MapId == b.MapId && (a.Position - b.Position).Length() <= range;
    }

    /// <summary>The job is over: the mercs say goodbye and leave, and the fixer takes its gear back.</summary>
    private void DismissMercenaries(ActiveMission active)
    {
        var leaveAt = _timing.CurTime + MercenaryLeaveDelay;
        foreach (var merc in active.Mercenaries)
        {
            if (TerminatingOrDeleted(merc))
                continue;

            if (TryComp<HTNComponent>(merc, out var htn))
                htn.Blackboard.Remove<EntityCoordinates>(NPCBlackboard.FollowTarget);
            if (!_mobState.IsIncapacitated(merc))
                Bark(merc, "nc-merc-bark-leaving");
            _leavingMercenaries.Add((merc, active.Id, leaveAt));
        }

        // The gear of mercs who fell during the job goes too.
        if (active.Mercenaries.Count == 0)
            DeleteMercenaryGear(active.Id);
        active.Mercenaries.Clear();

        var employers = EntityQueryEnumerator<NCMercenaryEmployerComponent>();
        while (employers.MoveNext(out var uid, out var employer))
        {
            if (employer.Mission == active.Id)
                RemCompDeferred<NCMercenaryEmployerComponent>(uid);
        }
    }

    private void DeleteMercenaryGear(int mission)
    {
        var query = EntityQueryEnumerator<NCMercenaryGearComponent>();
        while (query.MoveNext(out var uid, out var gear))
        {
            if (gear.Mission == mission)
                QueueDel(uid);
        }
    }

    #endregion
}
