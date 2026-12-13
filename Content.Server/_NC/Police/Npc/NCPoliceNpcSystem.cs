// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Linq;
using Content.Server._NC.Bank;
using Content.Server._NC.Dispatch;
using Content.Server._NC.Fixers;
using Content.Server._NC.Identity;
using Content.Server._NC.Medical.Autodoc;
using Content.Server._NC.Radio;
using Content.Shared._NC.Coordinates.Systems;
using Content.Shared._NC.Identity;
using Content.Shared._NC.Police;
using Content.Shared.CCVar;
using Content.Shared.GameTicking;
using Content.Shared.Mind;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Robust.Shared.Configuration;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._NC.Police.Npc;

/// <summary>
/// The city's NPC police (cvar <see cref="CCVars.NCPoliceNpcEnabled"/>). Every character has a wanted level from 0 to 4
/// for the round, raised by what the police sees in the districts it watches: gunfire (1), hurting someone (1), downing
/// someone (2), killing someone or an officer's warrant (3), a hit on the police (2), downing or killing an officer
/// (3), and a rampage of three kills within ten minutes (4). Out of the police's sight the level fades a step at a
/// time, faster outside the watched districts. When no NCPD player takes it, a squad matching the level comes for the
/// character: a patrol that orders an armed suspect to drop the weapon and cuffs an unarmed one, a patrol that shoots
/// the armed, an assault team and MaxTac that open fire on sight. An arrest books a fine (paid on the spot from the
/// account when it can be, else issued) and a status in the NCPD records, and puts the detainee in a holding cell for a
/// while.
/// </summary>
public sealed partial class NCPoliceNpcSystem : EntitySystem
{
    private static readonly TimeSpan UpdateInterval = TimeSpan.FromSeconds(1);

    /// <summary>A hit counts toward downing or killing its victim for this long.</summary>
    private static readonly TimeSpan AttackMemory = TimeSpan.FromSeconds(20);

    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private Content.Server._NC.Hints.NCHintSystem _hints = default!; // NC
    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private SharedMindSystem _minds = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private NCMapCoordinatesSystem _mapCoordinates = default!;
    [Dependency] private NCPoliceCoverageSystem _coverage = default!;
    [Dependency] private NCDispatchSystem _dispatch = default!;
    [Dependency] private Content.Server._NC.Radio.NCRadioSystem _radio = default!;
    [Dependency] private NCBankSystem _bank = default!;
    [Dependency] private NCAutodocSystem _autodoc = default!;

    /// <summary>Wanted characters, by profile.</summary>
    private readonly Dictionary<int, Wanted> _wanted = new();

    /// <summary>Who last hit each body, so its downing or death is put on them.</summary>
    private readonly Dictionary<EntityUid, (EntityUid Attacker, TimeSpan At)> _lastAttacker = new();

    private TimeSpan _nextUpdate;
    private bool _enabled;

    private sealed class Wanted
    {
        public required int Profile;
        public required EntityUid Body;
        public int Level;
        public TimeSpan RaisedAt;
        public TimeSpan LastSeen;
        public Squad? Squad;
        public NCDispatchIncident? Incident;
    }

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRoundRestart);
        Subs.CVar(_config, CCVars.NCPoliceNpcEnabled, OnEnabledChanged, true);
        InitializeCrimes();
    }

    private void OnEnabledChanged(bool enabled)
    {
        _enabled = enabled;
        if (enabled)
            return;

        foreach (var wanted in _wanted.Values.ToList())
            Clear(wanted);
        _wanted.Clear();
    }

    private void OnRoundRestart(RoundRestartCleanupEvent args)
    {
        _wanted.Clear();
        _lastAttacker.Clear();
        _kills.Clear();
        _detentions.Clear();
        _leaving.Clear();
    }

    private NCPoliceResponsePrototype? Settings =>
        _prototypes.TryIndex(NCPoliceResponsePrototype.DefaultId, out var settings) ? settings : null;

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        var now = _timing.CurTime;
        if (now < _nextUpdate)
            return;
        _nextUpdate = now + UpdateInterval;

        UpdateDetentions(now);
        UpdateLeaving(now);
        if (!_enabled || Settings is not { } settings)
            return;

        foreach (var wanted in _wanted.Values.ToList())
            UpdateWanted(wanted, settings, now);
    }

    #region Wanted level

    /// <summary>The character's wanted level (0 when not wanted).</summary>
    public int GetLevel(EntityUid body)
    {
        return TryGetProfile(body, out var profile) && _wanted.TryGetValue(profile, out var wanted) ? wanted.Level : 0;
    }

    /// <summary>
    /// The police saw <paramref name="body"/> do something worth <paramref name="level"/>: the level rises to it, or
    /// the police just takes note again if it already is that high.
    /// </summary>
    public void Raise(EntityUid body, int level, LocId reason)
    {
        if (!_enabled || Settings is not { } settings || !TryGetProfile(body, out var profile) ||
            _graceUntil.TryGetValue(profile, out var grace) && _timing.CurTime < grace ||
            _detentions.Any(detention => detention.Body == body))
        {
            return;
        }

        level = Math.Clamp(level, 1, settings.Levels.Count);
        var now = _timing.CurTime;
        if (!_wanted.TryGetValue(profile, out var wanted))
            _wanted[profile] = wanted = new Wanted { Profile = profile, Body = body };

        wanted.Body = body;
        wanted.LastSeen = now;
        if (level <= wanted.Level)
            return;

        wanted.Level = level;
        wanted.RaisedAt = now;
        _hints.TryShow(body, "NCHintWanted"); // NC
        ShowLevel(wanted, settings);
        _dispatch.Notify(body, () => Loc.GetString("nc-police-wanted-header"),
            () => Loc.GetString("nc-police-wanted-raised", ("level", level), ("reason", Loc.GetString(reason))));

        // The officers on shift hear of it first.
        if (_dispatch.CountMembers(NCDispatchSystem.PoliceService) > 0)
        {
            if (wanted.Incident is { } old && old.Status != Content.Shared._NC.Dispatch.NCDispatchStatus.Closed)
                _dispatch.CloseIncident(old, "nc-police-alert-closed");
            wanted.Incident = _dispatch.RaiseWantedAlert(body, Loc.GetString("nc-police-alert-message",
                ("level", level), ("reason", Loc.GetString(reason))));
        }
        else
        {
            // Nobody on shift to take a call: the dispatcher puts it out on the band for whoever listens.
            _radio.Broadcast(NCRadioSystem.PoliceBand, () => Loc.GetString("nc-radio-dispatcher-ncpd"),
                () => Loc.GetString("nc-radio-dispatch-wanted", ("level", level),
                    ("suspect", Content.Shared.IdentityManagement.Identity.Name(body, EntityManager)),
                    ("location", _dispatch.DescribeLocation(body)), ("reason", Loc.GetString(reason))));
        }
    }

    /// <summary>The character is no longer wanted: the level, the alert and any squad after them go.</summary>
    private void Clear(Wanted wanted)
    {
        wanted.Level = 0;
        if (Settings is { } settings && !TerminatingOrDeleted(wanted.Body))
            _alerts.ClearAlert(wanted.Body, settings.Alert);
        if (wanted.Squad is { } squad)
        {
            // The squad stays while it has anyone else to hunt.
            squad.Members.Remove(wanted.Profile);
            if (squad.Members.Count == 0)
                Dismiss(squad);
        }

        wanted.Squad = null;
        if (wanted.Incident is { } incident && incident.Status != Content.Shared._NC.Dispatch.NCDispatchStatus.Closed)
            _dispatch.CloseIncident(incident, "nc-police-alert-closed");
        wanted.Incident = null;
        _wanted.Remove(wanted.Profile);
    }

    private void ShowLevel(Wanted wanted, NCPoliceResponsePrototype settings)
    {
        if (TerminatingOrDeleted(wanted.Body))
            return;

        if (wanted.Level <= 0)
            _alerts.ClearAlert(wanted.Body, settings.Alert);
        else
            _alerts.ShowAlert(wanted.Body, settings.Alert, (short) wanted.Level);
    }

    private void UpdateWanted(Wanted wanted, NCPoliceResponsePrototype settings, TimeSpan now)
    {
        var body = wanted.Body;
        if (TerminatingOrDeleted(body) || wanted.Level <= 0)
        {
            Clear(wanted);
            return;
        }

        var covered = _mapCoordinates.TryGetCoordinates(body, out var location) && _coverage.IsCovered(location);

        // Out of the police's sight the level fades a step at a time.
        if (now - wanted.LastSeen >= (covered ? settings.Decay : settings.UncoveredDecay))
        {
            wanted.Level--;
            wanted.LastSeen = now;
            if (wanted.Level <= 0)
            {
                _dispatch.Notify(body, () => Loc.GetString("nc-police-wanted-header"), () => Loc.GetString("nc-police-wanted-lost"));
                Clear(wanted);
                return;
            }

            ShowLevel(wanted, settings);
        }

        UpdateResponse(wanted, settings, now, covered);
    }

    #endregion

    private bool TryGetProfile(EntityUid body, out int profile)
    {
        profile = 0;
        if (!_minds.TryGetMind(body, out var mindId, out _) ||
            !TryComp<NCCharacterIdentityComponent>(mindId, out var identity) ||
            !identity.CharacterId.IsValid)
        {
            return false;
        }

        profile = identity.CharacterId.Value;
        return true;
    }

    private bool IsPolice(EntityUid uid)
    {
        return HasComp<NCPoliceOfficerComponent>(uid) || _dispatch.IsMember(uid, NCDispatchSystem.PoliceService);
    }
}
