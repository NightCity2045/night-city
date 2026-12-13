// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using System.Linq;
using Content.Server._NC.Bank;
using Content.Server._NC.Identity;
using Content.Server._NC.LivingCity.Time;
using Content.Server._NC.Persistence;
using Content.Shared._NC.Dispatch;
using Content.Shared._NC.Persistence.Time;
using Content.Shared.GameTicking;
using Content.Shared.Mobs;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Server._NC.Dispatch;

/// <summary>
/// Trauma Team subscriptions. One payment keeps a plan for its duration (24 hours of active world time); paying again
/// extends it, and it simply runs out when nobody renews it. A subscriber's biomonitor calls Trauma by itself when
/// they fall critical or die, and a crew arriving after the plan's response time refunds one payment. Without a
/// subscription a call to Trauma is a paid one-off.
/// </summary>
public sealed partial class NCDispatchSystem
{
    [Dependency] private NCActiveWorldTimeSystem _worldTime = default!;

    private static readonly TimeSpan PlanExpiryCheckInterval = TimeSpan.FromSeconds(10);

    /// <summary>A character's plan. A null deadline starts counting once active world time is available.</summary>
    private sealed record TraumaSubscription(ProtoId<NCTraumaPlanPrototype> Plan, NCActiveWorldTime? PaidUntil);

    [Dependency] private NCPersistenceModeSystem _persistence = default!;

    private readonly Dictionary<int, TraumaSubscription> _plans = new();
    private TimeSpan _nextPlanExpiryCheck;

    /// <summary>How close to the patient a Trauma member has to be to count as working the call.</summary>
    public const float TraumaCallRange = 20f;

    /// <summary>
    /// Whether a Trauma member is working a Trauma call: one is taken (accepted or on scene) and the member is near
    /// its patient. The NPC police books no crime against them meanwhile, as it does not for NCPD on duty.
    /// </summary>
    public bool IsOnTraumaCall(EntityUid uid)
    {
        if (!IsMember(uid, TraumaService) || !_mapCoordinates.TryGetCoordinates(uid, out var at))
            return false;

        foreach (var incident in _incidents)
        {
            if (incident.Service == TraumaService &&
                incident.Status is NCDispatchStatus.Accepted or NCDispatchStatus.OnScene &&
                IsNearCall(incident, at))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsNearCall(NCDispatchIncident incident, Content.Shared._NC.Coordinates.NCMapCoordinates at)
    {
        return at.NetworkId == incident.Location.NetworkId && Math.Abs(at.Z - incident.Location.Z) <= 1 &&
               (at.Position - incident.Location.Position).Length() <= TraumaCallRange;
    }

    /// <summary>
    /// A call a member closes after the crew reached the patient, with the patient alive or still able to be brought
    /// back, pays the crew on scene the service's <see cref="NCEmergencyServicePrototype.CrewBonusShare"/> of the
    /// call price out of the service's account, shared equally.
    /// </summary>
    private void PayCrewBonus(NCDispatchIncident incident)
    {
        if (!incident.Arrived || incident.Subject is not { } patient || TerminatingOrDeleted(patient) ||
            TryComp<Content.Shared._NC.Medical.Physiology.NCPhysiologyComponent>(patient, out var physiology) &&
            physiology.Irreversible ||
            !_prototypes.TryIndex(incident.Service, out var service) || service.Account is not { } department ||
            service.CrewBonusShare <= 0 || service.CallPrice <= 0)
        {
            return;
        }

        CollectMembers();
        var crew = new List<(EntityUid Uid, NCBankAccountRecord Account)>();
        foreach (var (uid, member, at) in _members)
        {
            if (member == incident.Service && uid != patient && IsNearCall(incident, at) &&
                _bank.TryGetCharacterAccount(uid, out var account))
            {
                crew.Add((uid, account));
            }
        }

        if (crew.Count == 0)
            return;

        var total = (long) Math.Round(service.CallPrice * Math.Clamp(service.CrewBonusShare, 0f, 1f),
            MidpointRounding.AwayFromZero);
        var each = total / crew.Count;
        if (each <= 0)
            return;

        foreach (var (uid, account) in crew)
        {
            var paid = _bank.PayServiceBonus(department, account, each, incident.Service.Id);
            if (paid > 0)
                _popup.PopupEntity(() => Loc.GetString("nc-dispatch-crew-bonus", ("amount", paid)), uid, uid);
        }
    }

    private void InitializeTrauma()
    {
        SubscribeLocalEvent<PlayerSpawnCompleteEvent>(OnPlayerSpawnComplete);
        SubscribeLocalEvent<MobStateChangedEvent>(OnMobStateChanged);
        SubscribeLocalEvent<NCPersistenceResetEvent>(_ => _plans.Clear());
    }

    private async void OnPlayerSpawnComplete(PlayerSpawnCompleteEvent args)
    {
        if (!_preferences.TryGetSelectedNCCharacterId(args.Player.UserId, out var characterId) || !characterId.IsValid)
            return;

        var profileId = characterId.Value;
        // Without persistence nobody starts the round with a plan.
        if (!_persistence.Enabled)
            return;

        try
        {
            var stored = await _db.GetNCTraumaSubscriptionAsync(profileId);
            // Rows saved before plans expired carry no deadline; they get a full period from now.
            if (stored != null && _prototypes.HasIndex<NCTraumaPlanPrototype>(stored.PlanId))
            {
                _plans.TryAdd(profileId, new TraumaSubscription(stored.PlanId,
                    stored.PaidUntil > 0 ? new NCActiveWorldTime(stored.PaidUntil) : null));
            }
        }
        catch (Exception exception)
        {
            Log.Error($"Unable to load the Trauma subscription of profile {profileId}: {exception}");
        }
    }

    private bool TryGetProfile(EntityUid user, out int profileId)
    {
        profileId = 0;
        if (!_minds.TryGetMind(user, out var mindId, out _) ||
            !TryComp<NCCharacterIdentityComponent>(mindId, out var identity) ||
            !identity.CharacterId.IsValid)
        {
            return false;
        }

        profileId = identity.CharacterId.Value;
        return true;
    }

    /// <summary>The Trauma plan of the character a person plays, if subscribed.</summary>
    public NCTraumaPlanPrototype? GetPlan(EntityUid user)
    {
        return TryGetProfile(user, out var profileId) ? GetPlan(profileId) : null;
    }

    public NCTraumaPlanPrototype? GetPlan(int profileId)
    {
        return _plans.TryGetValue(profileId, out var subscription) && !IsExpired(subscription) &&
               _prototypes.TryIndex(subscription.Plan, out var prototype)
            ? prototype
            : null;
    }

    /// <summary>How long the character's paid period still runs, or null without a plan or a running clock.</summary>
    public TimeSpan? GetPlanRemaining(EntityUid user)
    {
        if (!TryGetProfile(user, out var profileId) ||
            !_plans.TryGetValue(profileId, out var subscription) ||
            subscription.PaidUntil is not { } paidUntil ||
            !_worldTime.TryGetCurrentTime(out _, out var now))
        {
            return null;
        }

        var left = paidUntil.Elapsed - now.Elapsed;
        return left > TimeSpan.Zero ? left : TimeSpan.Zero;
    }

    private bool IsExpired(TraumaSubscription subscription)
    {
        return subscription.PaidUntil is { } paidUntil &&
               _worldTime.TryGetCurrentTime(out _, out var now) &&
               paidUntil <= now;
    }

    /// <summary>Plans offered to residents, best first.</summary>
    public IEnumerable<NCTraumaPlanPrototype> GetPlans()
    {
        return _prototypes.EnumeratePrototypes<NCTraumaPlanPrototype>().OrderByDescending(plan => plan.Rank);
    }

    /// <summary>
    /// Pays for one period of a plan. The same plan is extended by a period; another plan replaces the current one
    /// and starts a fresh period, the rest of the old one is not paid back.
    /// </summary>
    public bool TrySubscribe(EntityUid user, ProtoId<NCTraumaPlanPrototype> planId, bool quiet = false)
    {
        if (!CanSubscribe(user, planId, quiet) ||
            !TryGetProfile(user, out var profileId) ||
            !_bank.TryGetCharacterAccount(user, out var account))
        {
            return false;
        }

        var plan = _prototypes.Index(planId);
        var service = _prototypes.Index(TraumaService);
        if (!_bank.TryPayService(account, service.Account!.Value, plan.Price, Loc.GetString(plan.Name), user))
            return false;

        var renewing = GetPlan(profileId)?.ID == plan.ID;
        NCActiveWorldTime? paidUntil = null;
        if (_worldTime.TryGetCurrentTime(out _, out var now))
        {
            var from = renewing && _plans[profileId].PaidUntil is { } current && current > now ? current : now;
            paidUntil = from.Advance(plan.Duration);
        }

        SetPlan(profileId, plan.ID, paidUntil);
        if (!quiet)
        {
            _popup.PopupEntity(() => Loc.GetString(renewing ? "nc-trauma-renewed" : "nc-trauma-subscribed",
                ("plan", Loc.GetString(plan.Name)),
                ("hours", (int) Math.Round(plan.Duration.TotalHours))), user, user);
        }
        return true;
    }

    public bool CanSubscribe(EntityUid user, ProtoId<NCTraumaPlanPrototype> planId, bool quiet = false)
    {
        string? error = null;
        if (!_prototypes.TryIndex(planId, out var plan) ||
            !_prototypes.TryIndex(TraumaService, out var service) || service.Account == null)
        {
            error = "nc-dispatch-call-unavailable";
        }
        else if (!TryGetProfile(user, out _) || !_bank.TryGetCharacterAccount(user, out var account))
            error = "nc-dispatch-call-no-account";
        else if (account.Balance < plan.Price)
            error = "nc-dispatch-call-no-money";

        if (error == null)
            return true;

        if (!quiet)
            _popup.PopupEntity(() => Loc.GetString(error), user, user);
        return false;
    }

    /// <summary>Ends the subscription. Nothing is paid back.</summary>
    public bool TryUnsubscribe(EntityUid user, bool quiet = false)
    {
        if (!TryGetProfile(user, out var profileId) || !_plans.ContainsKey(profileId))
            return false;

        SetPlan(profileId, null);
        if (!quiet)
            _popup.PopupEntity(() => Loc.GetString("nc-trauma-unsubscribed"), user, user);
        return true;
    }

    /// <summary>
    /// Sets a character's plan without any payment. Without a deadline the plan runs for one period from now. Used by
    /// subscriptions, admins and tests.
    /// </summary>
    public void SetPlan(int profileId, ProtoId<NCTraumaPlanPrototype>? plan, NCActiveWorldTime? paidUntil = null)
    {
        if (plan is { } value)
        {
            if (paidUntil == null && _prototypes.TryIndex(value, out var prototype) &&
                _worldTime.TryGetCurrentTime(out _, out var now))
            {
                paidUntil = now.Advance(prototype.Duration);
            }

            _plans[profileId] = new TraumaSubscription(value, paidUntil);
        }
        else
        {
            _plans.Remove(profileId);
        }

        _dirty = true;
        PersistPlan(profileId, plan?.Id, paidUntil?.Ticks ?? 0);
    }

    private async void PersistPlan(int profileId, string? plan, long paidUntil)
    {
        if (!_persistence.Enabled)
            return;

        try
        {
            await _db.SetNCTraumaSubscriptionAsync(profileId, plan, paidUntil);
        }
        catch (Exception exception)
        {
            Log.Error($"Unable to save the Trauma subscription of profile {profileId}: {exception}");
        }
    }

    /// <summary>
    /// Starts the clock of plans loaded without a deadline and ends the plans whose paid period ran out, telling the
    /// subscriber when they are in the city.
    /// </summary>
    private void UpdatePlanExpiry(TimeSpan curTime)
    {
        if (curTime < _nextPlanExpiryCheck || !_worldTime.TryGetCurrentTime(out _, out var now))
            return;
        _nextPlanExpiryCheck = curTime + PlanExpiryCheckInterval;

        List<int>? expired = null;
        foreach (var (profileId, subscription) in _plans.ToList())
        {
            if (subscription.PaidUntil == null)
            {
                if (_prototypes.TryIndex(subscription.Plan, out var plan))
                    SetPlan(profileId, subscription.Plan, now.Advance(plan.Duration));
                continue;
            }

            if (subscription.PaidUntil <= now)
                (expired ??= []).Add(profileId);
        }

        if (expired == null)
            return;

        var players = new Dictionary<int, ICommonSession>();
        var query = EntityQueryEnumerator<ActorComponent>();
        while (query.MoveNext(out var uid, out var actor))
        {
            if (TryGetProfile(uid, out var profileId))
                players[profileId] = actor.PlayerSession;
        }

        foreach (var profileId in expired)
        {
            var planId = _plans[profileId].Plan;
            SetPlan(profileId, null);
            if (players.TryGetValue(profileId, out var session) && _prototypes.TryIndex(planId, out var plan))
                _chat.DispatchServerMessage(session, _culture.For(session, () => Loc.GetString("nc-trauma-expired", ("plan", Loc.GetString(plan.Name)))));
        }
    }

    /// <summary>The biomonitor of a subscriber calls Trauma when they fall critical or die.</summary>
    private void OnMobStateChanged(MobStateChangedEvent args)
    {
        if (args.NewMobState is not (MobState.Critical or MobState.Dead) ||
            GetPlan(args.Target) is not { } plan ||
            _incidents.Any(incident => incident.Service == TraumaService && incident.Subject == args.Target) ||
            !_mapCoordinates.TryGetCoordinates(args.Target, out var location))
        {
            return;
        }

        var message = Loc.GetString(args.NewMobState == MobState.Dead
            ? "nc-dispatch-biomonitor-dead"
            : "nc-dispatch-biomonitor-critical");
        var incident = CreateIncident(TraumaService, NCDispatchIncidentKind.Biomonitor, args.Target, location,
            Name(args.Target), message);
        incident.Subject = args.Target;
        incident.Caller = args.Target;
        incident.Client = _bank.TryGetCharacterAccount(args.Target, out var account) ? account : null;
        incident.Plan = plan.ID;
        incident.Deadline = incident.Created + plan.ResponseTime;
        Announce(incident);
    }

    /// <summary>What a late crew pays back: one payment of the plan, or the one-off price.</summary>
    private long LateRefund(NCDispatchIncident incident)
    {
        if (incident.Plan is { } planId && _prototypes.TryIndex(planId, out var plan))
            return plan.Price;

        return incident.Paid;
    }
}
