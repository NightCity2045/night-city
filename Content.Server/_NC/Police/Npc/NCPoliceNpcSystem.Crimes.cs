// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Server._NC.Combat.Damage;
using Content.Server._NC.Dispatch;
using Content.Server._NC.Fixers;
using Content.Server._NC.Combat.Guns;
using Content.Server.NPC.Systems;
using Content.Shared.CombatMode;
using Content.Shared.Damage.Systems;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.NPC.Prototypes;
using Robust.Shared.Prototypes;
using Content.Shared.Database._NC.Police;

namespace Content.Server._NC.Police.Npc;

/// <summary>What raises a wanted level: only what happens where the police watches, and only by player characters.</summary>
public sealed partial class NCPoliceNpcSystem
{
    private static readonly ProtoId<NpcFactionPrototype> CivilianFaction = "NCCivilian";

    /// <summary>Kills within <see cref="RampageWindow"/> that make a rampage (wanted level 4).</summary>
    private const int RampageKills = 3;

    private static readonly TimeSpan RampageWindow = TimeSpan.FromMinutes(10);

    /// <summary>When each character killed lately, by profile.</summary>
    private readonly Dictionary<int, List<TimeSpan>> _kills = new();

    private void InitializeCrimes()
    {
        SubscribeLocalEvent<NCGunFiredEvent>(OnGunFired);
        SubscribeLocalEvent<MobStateComponent, NCCombatImpactConfirmedEvent>(OnImpact);
        SubscribeLocalEvent<MobStateChangedEvent>(OnMobStateChanged);
        SubscribeLocalEvent<NCPoliceStatusCommittedEvent>(OnStatusCommitted);
        SubscribeLocalEvent<NCPoliceOfficerComponent, DamageChangedEvent>(OnOfficerDamaged,
            after: [typeof(NPCRetaliationSystem)]);
        SubscribeLocalEvent<NCPoliceOfficerComponent, DisarmedEvent>(OnOfficerDisarmed,
            after: [typeof(NPCRetaliationSystem)]);
    }

    /// <summary>A stray hit from an NCPD officer on duty is friendly fire: the NPC officer does not turn on them.</summary>
    private void OnOfficerDamaged(Entity<NCPoliceOfficerComponent> officer, ref DamageChangedEvent args)
    {
        if (args.DamageIncreased && args.Origin is { } origin)
            ForgiveColleague(officer, origin);
    }

    private void OnOfficerDisarmed(Entity<NCPoliceOfficerComponent> officer, ref DisarmedEvent args)
    {
        ForgiveColleague(officer, args.Source);
    }

    private void ForgiveColleague(EntityUid officer, EntityUid attacker)
    {
        if (_dispatch.IsMember(attacker, NCDispatchSystem.PoliceService))
            _factions.DeAggroEntity(officer, attacker);
    }

    private void OnGunFired(NCGunFiredEvent args)
    {
        if (CanBeBooked(args.User))
            Raise(args.User, 1, "nc-police-crime-gunfire");
    }

    private void OnImpact(Entity<MobStateComponent> target, ref NCCombatImpactConfirmedEvent args)
    {
        var attacker = args.Instigator;
        if (!_enabled || attacker == target.Owner)
            return;

        _lastAttacker[target] = (attacker, _timing.CurTime);
        if (!CanBeBooked(attacker) || IsOwnMercenary(attacker, target))
            return;

        if (IsPolice(target))
            Raise(attacker, 2, "nc-police-crime-assault-police");
        else
            Raise(attacker, 1, "nc-police-crime-assault");
    }

    private void OnMobStateChanged(MobStateChangedEvent args)
    {
        if (!_enabled || args.NewMobState is not (MobState.Critical or MobState.Dead) ||
            !_lastAttacker.TryGetValue(args.Target, out var hit) ||
            _timing.CurTime - hit.At > AttackMemory)
        {
            return;
        }

        var attacker = hit.Attacker;
        if (!CanBeBooked(attacker) || IsOwnMercenary(attacker, args.Target))
            return;

        var police = IsPolice(args.Target);
        if (args.NewMobState == MobState.Dead && CountsTowardsRampage(args.Target, police) &&
            CountKill(attacker) >= RampageKills)
            Raise(attacker, 4, "nc-police-crime-rampage");
        else if (police)
            Raise(attacker, 3, "nc-police-crime-assault-police");
        else if (args.NewMobState == MobState.Dead)
            Raise(attacker, 3, "nc-police-crime-murder");
        else
            Raise(attacker, 2, "nc-police-crime-downed");
    }

    /// <summary>
    /// Whether this death is the kind of killing that makes a rampage: police, other player characters and civilians.
    /// Gangers, guards and bosses of a job are what the missions ask for, so they never do.
    /// </summary>
    private bool CountsTowardsRampage(EntityUid victim, bool police)
    {
        return police || TryGetProfile(victim, out _) || _factions.IsMember(victim, CivilianFaction);
    }

    /// <summary>
    /// Notes a kill and returns how many the character made within <see cref="RampageWindow"/>. Level 4 (MaxTac) is for
    /// a cyberpsycho on a rampage, not for one dead officer.
    /// </summary>
    private int CountKill(EntityUid attacker)
    {
        if (!TryGetProfile(attacker, out var profile))
            return 0;

        var now = _timing.CurTime;
        if (!_kills.TryGetValue(profile, out var kills))
            _kills[profile] = kills = new List<TimeSpan>();

        kills.RemoveAll(at => now - at > RampageWindow);
        kills.Add(now);
        return kills.Count;
    }

    /// <summary>An officer marked a character wanted at the terminal: level 3.</summary>
    private void OnStatusCommitted(NCPoliceStatusCommittedEvent args)
    {
        if (!_enabled || args.UpdatedBy == null ||
            args.Status != NCPoliceOperationalStatus.Wanted)
        {
            return;
        }

        var query = EntityQueryEnumerator<MobStateComponent>();
        while (query.MoveNext(out var uid, out _))
        {
            if (TryGetProfile(uid, out var profile) && profile == args.Character.Value)
            {
                Raise(uid, 3, "nc-police-crime-warrant");
                return;
            }
        }
    }

    /// <summary>
    /// Someone saw <paramref name="suspect"/> commit a crime worth <paramref name="level"/>: the wanted level rises
    /// if the suspect is a player character off NCPD duty where the police watches.
    /// </summary>
    public void ReportCrime(EntityUid suspect, int level, LocId reason)
    {
        if (CanBeBooked(suspect))
            Raise(suspect, level, reason);
    }

    /// <summary>A player character, not on NCPD duty nor working a Trauma call, where the police watches.</summary>
    private bool CanBeBooked(EntityUid uid)
    {
        return _enabled &&
               TryGetProfile(uid, out _) &&
               !_dispatch.IsMember(uid, NCDispatchSystem.PoliceService) &&
               !_dispatch.IsOnTraumaCall(uid) &&
               _mapCoordinates.TryGetCoordinates(uid, out var location) &&
               _coverage.IsCovered(location);
    }

    /// <summary>Hitting one's own hired gun is friendly fire, not a crime.</summary>
    private bool IsOwnMercenary(EntityUid attacker, EntityUid target)
    {
        return TryComp<NCMercenaryComponent>(target, out var merc) &&
               TryComp<NCMercenaryEmployerComponent>(attacker, out var employer) &&
               employer.Mission == merc.Mission;
    }
}
