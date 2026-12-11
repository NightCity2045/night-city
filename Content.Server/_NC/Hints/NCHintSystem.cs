// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Content.Server._NC.Bank;
using Content.Server._NC.News;
using Content.Server._NC.Radio;
using Content.Server._NC.Skill;
using Content.Shared._NC.Hints;
using Content.Shared._NC.Identity;
using Content.Shared._NC.Medical.Bleeding;
using Content.Shared._NC.Medical.Cyberware;
using Content.Shared._NC.Bank;
using Content.Shared.GameTicking;
using Content.Shared.Hands;
using Content.Shared.Inventory;
using Content.Shared.Mind;
using Content.Shared.Radio.Components;
using Content.Shared.Roles;
using Content.Shared.Roles.Jobs;
using Content.Shared.Mobs;
using Content.Shared.UserInterface;
using Robust.Server.Player;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._NC.Hints;

/// <summary>
/// NC: sends new players their hint cards at the moment of a first action. A hint is sent once per player and round;
/// the client remembers across rounds which ones it has already shown.
/// </summary>
public sealed partial class NCHintSystem : EntitySystem
{
    private static readonly TimeSpan SkillPointsAfter = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan SkillPointsCheck = TimeSpan.FromSeconds(30);

    [Dependency] private IPlayerManager _players = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private NCSkillSystem _skills = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private SharedMindSystem _minds = default!;
    [Dependency] private SharedJobSystem _jobs = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private NCBankSystem _bank = default!;
    [Dependency] private NCRadioSystem _radio = default!;

    private readonly HashSet<(NetUserId User, string Hint)> _sent = new();
    private readonly Dictionary<NetUserId, TimeSpan> _spawned = new();
    private TimeSpan _nextCheck;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<NCHintOnOpenComponent, BoundUIOpenedEvent>(OnOpened);
        SubscribeLocalEvent<PlayerSpawnCompleteEvent>(OnSpawn);
        SubscribeLocalEvent<NCPlayerCharacterComponent, MobStateChangedEvent>(OnMobState);
        SubscribeLocalEvent<NCPlayerCharacterComponent, NCBleedingChangedEvent>(OnBleeding);
        SubscribeLocalEvent<NCPlayerCharacterComponent, NCCyberwareInstalledEvent>(OnCyberwareInstalled);
        SubscribeLocalEvent<NCHintOnPickupComponent, GotEquippedHandEvent>(OnPickedUp);
        SubscribeLocalEvent<NCPhotoTakenEvent>(OnPhotoTaken);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRoundRestart);
    }

    /// <summary>Shows the hint to the player controlling the body, unless it was already sent this round.</summary>
    public bool TryShow(EntityUid body, ProtoId<NCHintPrototype> hint)
    {
        if (!_players.TryGetSessionByEntity(body, out var session) || _sent.Contains((session.UserId, hint.Id)) ||
            !IsForStaffOf(body, hint) || !_sent.Add((session.UserId, hint.Id)))
        {
            return false;
        }

        RaiseNetworkEvent(new NCHintShowEvent(hint.Id), session);
        return true;
    }

    /// <summary>A hint with a department list goes only to staff of those departments.</summary>
    private bool IsForStaffOf(EntityUid body, ProtoId<NCHintPrototype> hint)
    {
        if (!_prototypes.TryIndex(hint, out var prototype) || prototype.Departments.Count == 0)
            return true;

        if (!_minds.TryGetMind(body, out var mindId, out _) || !_jobs.MindTryGetJobId(mindId, out var job) ||
            job is not { } jobId || !_jobs.TryGetAllDepartments(jobId, out var departments))
        {
            return false;
        }

        foreach (var department in departments)
        {
            foreach (var wanted in prototype.Departments)
            {
                if (wanted.Id == department.ID)
                    return true;
            }
        }

        return false;
    }

    private void OnOpened(Entity<NCHintOnOpenComponent> ent, ref BoundUIOpenedEvent args)
    {
        TryShow(args.Actor, ent.Comp.Hint);

        // A manager of a corporation whose radio band has a cipher is told where the cipher is changed.
        if (TryComp<NCBankTerminalComponent>(ent, out var terminal) && _radio.HasBand(terminal.Department) &&
            _bank.IsManager(args.Actor, terminal.Department))
        {
            TryShow(args.Actor, "NCHintCipher");
        }
    }

    private void OnPickedUp(Entity<NCHintOnPickupComponent> ent, ref GotEquippedHandEvent args)
    {
        TryShow(args.User, ent.Comp.Hint);
    }

    private void OnPhotoTaken(ref NCPhotoTakenEvent args)
    {
        TryShow(args.Record.PhotographerBody, "NCHintPressCamera");
    }

    private void OnSpawn(PlayerSpawnCompleteEvent args)
    {
        _spawned[args.Player.UserId] = _timing.CurTime;
        TryShow(args.Mob, "NCHintStart");
        if (args.JobId == "Passenger")
            TryShow(args.Mob, "NCHintResident");

        if (_inventory.TryGetSlotEntity(args.Mob, "ears", out var ears) && HasComp<HeadsetComponent>(ears))
            TryShow(args.Mob, "NCHintHeadset");
    }

    private void OnMobState(Entity<NCPlayerCharacterComponent> ent, ref MobStateChangedEvent args)
    {
        if (args.NewMobState == MobState.Dead)
            TryShow(ent, "NCHintDeath");
        else if (args.NewMobState == MobState.Critical)
            TryShow(ent, "NCHintCritical");
    }

    private void OnCyberwareInstalled(Entity<NCPlayerCharacterComponent> ent, ref NCCyberwareInstalledEvent args)
    {
        TryShow(ent, "NCHintImplant");
    }

    private void OnBleeding(Entity<NCPlayerCharacterComponent> ent, ref NCBleedingChangedEvent args)
    {
        if (args.ExternalRate > 0f)
            TryShow(ent, "NCHintBleeding");
    }

    private void OnRoundRestart(RoundRestartCleanupEvent args)
    {
        _sent.Clear();
        _spawned.Clear();
    }

    public override void Update(float frameTime)
    {
        var now = _timing.CurTime;
        if (now < _nextCheck)
            return;

        _nextCheck = now + SkillPointsCheck;

        // The one hint that is about doing nothing: points left unspent a while after joining.
        foreach (var session in _players.Sessions)
        {
            if (session.AttachedEntity is not { } body || !HasComp<NCPlayerCharacterComponent>(body) ||
                !_spawned.TryGetValue(session.UserId, out var joined) || now - joined < SkillPointsAfter ||
                _sent.Contains((session.UserId, "NCHintSkillPoints")) || _skills.UnspentPoints(body) <= 0)
            {
                continue;
            }

            TryShow(body, "NCHintSkillPoints");
        }
    }
}
