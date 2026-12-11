// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Content.Server._NC.Skill;
using Content.Shared._NC.Hints;
using Content.Shared._NC.Identity;
using Content.Shared._NC.Medical.Bleeding;
using Content.Shared._NC.Medical.Cyberware;
using Content.Shared.GameTicking;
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
public sealed class NCHintSystem : EntitySystem
{
    private static readonly TimeSpan SkillPointsAfter = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan SkillPointsCheck = TimeSpan.FromSeconds(30);

    [Dependency] private IPlayerManager _players = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private NCSkillSystem _skills = default!;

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
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRoundRestart);
    }

    /// <summary>Shows the hint to the player controlling the body, unless it was already sent this round.</summary>
    public bool TryShow(EntityUid body, ProtoId<NCHintPrototype> hint)
    {
        if (!_players.TryGetSessionByEntity(body, out var session) || !_sent.Add((session.UserId, hint.Id)))
            return false;

        RaiseNetworkEvent(new NCHintShowEvent(hint.Id), session);
        return true;
    }

    private void OnOpened(Entity<NCHintOnOpenComponent> ent, ref BoundUIOpenedEvent args)
    {
        TryShow(args.Actor, ent.Comp.Hint);
    }

    private void OnSpawn(PlayerSpawnCompleteEvent args)
    {
        _spawned[args.Player.UserId] = _timing.CurTime;
        TryShow(args.Mob, "NCHintStart");
        if (args.JobId == "Passenger")
            TryShow(args.Mob, "NCHintResident");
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
