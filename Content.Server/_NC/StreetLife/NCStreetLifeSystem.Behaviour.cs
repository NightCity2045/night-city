// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using System.Numerics;
using Content.Server._NC.Combat.Damage;
using Content.Server._NC.Combat.Guns;
using Content.Server._NC.Police.Npc;
using Content.Server.NPC;
using Content.Server.NPC.HTN;
using Content.Server.Weapons.Ranged.Systems;
using Content.Shared._NC.Shops;
using Content.Shared._NC.StreetLife;
using Content.Shared.Chat;
using Content.Shared.CombatMode;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Movement.Systems;
using Content.Shared.Strip.Components;
using Robust.Shared.Map;
using Robust.Shared.Player;
using Robust.Shared.Random;

namespace Content.Server._NC.StreetLife;

/// <summary>
/// How passers-by behave: they stroll, put their hands up when a gun is aimed at them close by and hand their cash
/// over to the one aiming, run from gunfire and from whoever hurts them, and say a line when spoken to. Robbing
/// one, at gunpoint or by going through its pockets, is reported to the police.
/// </summary>
public sealed partial class NCStreetLifeSystem
{
    private const int RobberyWanted = 1;
    private const float FleeDistance = 18f;

    [Dependency] private GunSystem _gun = default!;
    [Dependency] private SharedCombatModeSystem _combatMode = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedUserInterfaceSystem _ui = default!;
    [Dependency] private NCPoliceNpcSystem _police = default!;

    private readonly Dictionary<EntityUid, TimeSpan> _walkStarted = new();

    private void InitializeBehaviour()
    {
        SubscribeLocalEvent<NCPedestrianComponent, RefreshMovementSpeedModifiersEvent>(OnRefreshSpeed);
        SubscribeLocalEvent<NCPedestrianComponent, InteractHandEvent>(OnInteractHand,
            before: [typeof(Content.Shared.Interaction.InteractionPopupSystem)]);
        SubscribeLocalEvent<NCPedestrianComponent, InteractUsingEvent>(OnInteractUsing);
        SubscribeLocalEvent<NCPedestrianComponent, NCCombatImpactConfirmedEvent>(OnImpact);
        SubscribeLocalEvent<NCPedestrianComponent, ComponentShutdown>((uid, _, _) => _walkStarted.Remove(uid));
        SubscribeLocalEvent<NCGunFiredEvent>(OnGunFired);
        SubscribeLocalEvent<ActorComponent, StrippableDoAfterEvent>(OnStripped);
    }

    private void UpdateBehaviour(NCStreetLifePrototype settings, TimeSpan now)
    {
        foreach (var (uid, at) in _pedestrians)
        {
            if (TerminatingOrDeleted(uid) || !TryComp<NCPedestrianComponent>(uid, out var comp) ||
                _mobState.IsIncapacitated(uid))
            {
                continue;
            }

            var pedestrian = new Entity<NCPedestrianComponent>(uid, comp);
            if (comp.Mugger)
            {
                UpdateMugger(pedestrian, settings, at, now);
                continue;
            }

            // A gun aimed close by: hands up, and they stay up while it is.
            if (FindAimer(at, settings) is { } aimer)
            {
                if (comp.State != NCPedestrianState.HandsUp)
                {
                    SetState(pedestrian, NCPedestrianState.HandsUp, aimer, now + settings.HandsUpTime);
                    _hints.TryShow(aimer, "NCHintHandsUp"); // NC
                    Say(pedestrian, settings, settings.HandsUpLines, now, force: true);
                }
                else
                {
                    comp.Threat = aimer;
                    comp.StateUntil = now + settings.HandsUpTime;
                }

                continue;
            }

            switch (comp.State)
            {
                case NCPedestrianState.HandsUp when now >= comp.StateUntil:
                    // The gun is down: get away from it.
                    Flee(pedestrian, settings, comp.Threat, now);
                    break;

                case NCPedestrianState.Fleeing when now >= comp.StateUntil:
                    SetState(pedestrian, NCPedestrianState.Walking, null, TimeSpan.Zero);
                    if (comp.Vendor)
                        StandStill(pedestrian, true);
                    else
                        PickDestination(pedestrian, settings);
                    break;

                case NCPedestrianState.Fleeing:
                case NCPedestrianState.Walking when !comp.Vendor:
                    UpdateWalk(pedestrian, settings, at, now);
                    break;
            }
        }
    }

    private void UpdateWalk(Entity<NCPedestrianComponent> pedestrian, NCStreetLifePrototype settings,
        MapCoordinates at, TimeSpan now)
    {
        var comp = pedestrian.Comp;
        if (comp.Destination is not { } destination || destination.MapId != at.MapId)
        {
            PickDestination(pedestrian, settings);
            return;
        }

        // A passer-by that ended up inside a building (a short cut through a lobby, a door left open) does not
        // stay to stand about: it heads for the nearest door and is gone there.
        if (comp.State == NCPedestrianState.Walking && !comp.GoingInside && !IsOnStreet(at))
        {
            var mapUid = _map.GetMapOrInvalid(at.MapId);
            if (mapUid.IsValid() && FindNearestEntrance(_atlas.GetBuildings(mapUid), at) is { } door)
            {
                GoTo(pedestrian, door, true);
                return;
            }
        }

        var arrived = (destination.Position - at.Position).Length() <= ArrivalRange;
        var stuck = _walkStarted.TryGetValue(pedestrian, out var started) && now - started > WalkTimeout;
        if (!arrived && !stuck)
            return;

        // At a door with nobody right beside it: it goes inside and is gone. One that cannot get to its door
        // in time is gone too once it is out of everyone's way, rather than wandering into the building.
        if (comp.GoingInside && comp.State == NCPedestrianState.Walking &&
            (arrived || !IsOnStreet(at)) && NearestPlayer(at) > GoInsideClearance)
        {
            QueueDel(pedestrian);
            return;
        }

        if (comp.State == NCPedestrianState.Fleeing)
            Flee(pedestrian, settings, comp.Threat, now);
        else
            PickDestination(pedestrian, settings);
    }

    /// <summary>Somewhere to walk to: a door to go in at, or a spot farther along the street.</summary>
    private void PickDestination(Entity<NCPedestrianComponent> pedestrian, NCStreetLifePrototype settings)
    {
        var at = _transform.GetMapCoordinates(pedestrian);
        var mapUid = _map.GetMapOrInvalid(at.MapId);
        if (!mapUid.IsValid())
            return;

        var index = _atlas.GetBuildings(mapUid);
        MapCoordinates? destination = null;
        var inside = false;
        if (_random.Prob(settings.GoInsideChance))
        {
            destination = FindEntrance(index, at, settings.WalkMin, settings.WalkMax, 0f);
            inside = destination != null;
        }

        destination ??= FindStreet(index, at, settings.WalkMin, settings.WalkMax, 0f);
        if (destination is not { } target)
            return;

        GoTo(pedestrian, target, inside);
    }

    private void GoTo(Entity<NCPedestrianComponent> pedestrian, MapCoordinates target, bool inside)
    {
        pedestrian.Comp.Destination = target;
        pedestrian.Comp.GoingInside = inside;
        _walkStarted[pedestrian] = _timing.CurTime;
        if (!TryComp<HTNComponent>(pedestrian, out var htn))
            return;

        _npc.SetBlackboard(pedestrian, FollowCloseRangeKey, 0.6f, htn);
        _npc.SetBlackboard(pedestrian, FollowRangeKey, 1f, htn);
        _npc.SetBlackboard(pedestrian, NPCBlackboard.FollowTarget, _transform.ToCoordinates(target), htn);
    }

    /// <summary>Runs from <paramref name="threat"/> (or anywhere, without one) for a while.</summary>
    private void Flee(Entity<NCPedestrianComponent> pedestrian, NCStreetLifePrototype settings, EntityUid? threat,
        TimeSpan now)
    {
        var at = _transform.GetMapCoordinates(pedestrian);
        var mapUid = _map.GetMapOrInvalid(at.MapId);
        if (!mapUid.IsValid())
            return;

        Vector2? away = null;
        if (threat is { } from && !TerminatingOrDeleted(from))
        {
            var direction = at.Position - _transform.GetMapCoordinates(from).Position;
            if (direction.LengthSquared() > 0.01f)
                away = direction;
        }

        var wasFleeing = pedestrian.Comp.State == NCPedestrianState.Fleeing;
        SetState(pedestrian, NCPedestrianState.Fleeing, threat,
            wasFleeing ? pedestrian.Comp.StateUntil : now + settings.FleeTime);

        var index = _atlas.GetBuildings(mapUid);
        if (FindStreet(index, at, FleeDistance * 0.5f, FleeDistance, 0f, away) is { } target)
            GoTo(pedestrian, target, false);
    }

    private void SetState(Entity<NCPedestrianComponent> pedestrian, NCPedestrianState state, EntityUid? threat,
        TimeSpan until)
    {
        var comp = pedestrian.Comp;
        var changed = comp.State != state;
        comp.State = state;
        comp.Threat = threat;
        comp.StateUntil = until;
        if (!changed)
            return;

        StandStill(pedestrian, state == NCPedestrianState.HandsUp);
        _movementSpeed.RefreshMovementSpeedModifiers(pedestrian.Owner);
        if (state == NCPedestrianState.HandsUp)
            _chat.TrySendLocalizedICMessage(pedestrian, () => Loc.GetString("nc-street-emote-hands-up"), InGameICChatType.Emote);
    }

    /// <summary>Stops where it is (hands up, at a stall) or walks on.</summary>
    private void StandStill(Entity<NCPedestrianComponent> pedestrian, bool still)
    {
        if (!TryComp<HTNComponent>(pedestrian, out var htn))
            return;

        // A vendor keeps to its stall unless running.
        still |= pedestrian.Comp.Vendor && pedestrian.Comp.State != NCPedestrianState.Fleeing;
        if (still)
            _npc.SetBlackboard(pedestrian, StandStillKey, true, htn);
        else
            htn.Blackboard.Remove<bool>(StandStillKey);
        _htn.Replan(htn);
    }

    private void OnRefreshSpeed(Entity<NCPedestrianComponent> ent, ref RefreshMovementSpeedModifiersEvent args)
    {
        // Only a calm stroll is slow; running, chasing and fighting go at full speed.
        if (ent.Comp.State != NCPedestrianState.Walking || Settings is not { } settings)
            return;

        args.ModifySpeed(settings.WalkSpeed, settings.WalkSpeed);
    }

    /// <summary>The nearest player aiming a gun (combat mode, gun in hand) within reach, if any.</summary>
    private EntityUid? FindAimer(MapCoordinates at, NCStreetLifePrototype settings)
    {
        EntityUid? aimer = null;
        var best = settings.ThreatRange;
        foreach (var (player, playerAt) in _players)
        {
            if (playerAt.MapId != at.MapId)
                continue;

            var distance = (playerAt.Position - at.Position).Length();
            if (distance > best || !IsAiming(player))
                continue;

            best = distance;
            aimer = player;
        }

        return aimer;
    }

    private bool IsAiming(EntityUid player)
    {
        return _combatMode.IsInCombatMode(player) && _gun.TryGetGun(player, out var gun) && gun.Owner != player &&
               !_mobState.IsIncapacitated(player);
    }

    #region Reactions

    /// <summary>Spoken to with an empty hand: a line, or the vendor's goods.</summary>
    private void OnInteractHand(Entity<NCPedestrianComponent> ent, ref InteractHandEvent args)
    {
        if (args.Handled || _mobState.IsIncapacitated(ent) || Settings is not { } settings)
            return;

        args.Handled = true;
        var now = _timing.CurTime;
        if (ent.Comp.Mugger)
        {
            Say(ent, settings, ent.Comp.State == NCPedestrianState.Walking ? settings.MugApproachLines : settings.MugDemandLines,
                now, amount: ent.Comp.Demand);
            return;
        }

        if (ent.Comp.Vendor && ent.Comp.State == NCPedestrianState.Walking)
        {
            Say(ent, settings, settings.VendorLines, now);
            _ui.TryOpenUi(ent.Owner, NCShopUiKey.Key, args.User);
            return;
        }

        var lines = ent.Comp.State switch
        {
            NCPedestrianState.HandsUp => settings.HandsUpLines,
            NCPedestrianState.Fleeing => settings.FleeLines,
            _ when _police.GetLevel(args.User) >= 2 => settings.FearLines,
            _ => settings.CalmLines,
        };
        Say(ent, settings, lines, now);
    }

    /// <summary>A gun pushed at a passer-by with its hands up gets its cash.</summary>
    private void OnInteractUsing(Entity<NCPedestrianComponent> ent, ref InteractUsingEvent args)
    {
        if (!args.Handled && ent.Comp.Mugger)
        {
            OnMuggerUsing(ent, ref args);
            return;
        }

        if (args.Handled || !HasComp<Content.Shared.Weapons.Ranged.Components.GunComponent>(args.Used) ||
            _mobState.IsIncapacitated(ent) || Settings is not { } settings)
        {
            return;
        }

        args.Handled = true;
        var now = _timing.CurTime;
        if (ent.Comp.State != NCPedestrianState.HandsUp)
        {
            SetState(ent, NCPedestrianState.HandsUp, args.User, now + settings.HandsUpTime);
            Say(ent, settings, settings.HandsUpLines, now, force: true);
            return;
        }

        if (ent.Comp.Wallet is not { } wallet || TerminatingOrDeleted(wallet) ||
            !_inventory.TryUnequip(ent.Owner, "pocket1", out var taken, silent: true, force: true) || taken != wallet)
        {
            Say(ent, settings, settings.HandsUpLines, now, force: true);
            return;
        }

        ent.Comp.Wallet = null;
        _hands.PickupOrDrop(args.User, wallet);
        Say(ent, settings, settings.RobbedLines, now, force: true);
        ReportRobbery(ent, args.User);
    }

    /// <summary>Going through a passer-by's pockets is robbery too.</summary>
    private void OnStripped(Entity<ActorComponent> ent, ref StrippableDoAfterEvent args)
    {
        if (args.Cancelled || args.InsertOrRemove || args.Target is not { } target ||
            !TryComp<NCPedestrianComponent>(target, out var pedestrian) || Settings is not { } settings)
        {
            return;
        }

        if (!_mobState.IsIncapacitated(target))
            Say((target, pedestrian), settings, settings.RobbedLines, _timing.CurTime, force: true);
        ReportRobbery((target, pedestrian), ent);
    }

    private void ReportRobbery(Entity<NCPedestrianComponent> victim, EntityUid robber)
    {
        if (victim.Comp.Robbers.Add(robber))
            _police.ReportCrime(robber, RobberyWanted, "nc-police-crime-robbery");
    }

    private void OnImpact(Entity<NCPedestrianComponent> ent, ref NCCombatImpactConfirmedEvent args)
    {
        if (Settings is not { } settings || _mobState.IsIncapacitated(ent))
            return;

        var now = _timing.CurTime;
        if (ent.Comp.Mugger)
        {
            if (ent.Comp.State != NCPedestrianState.Attacking)
                Attack(ent, settings, args.Instigator, now);
            return;
        }

        Say(ent, settings, settings.HurtLines, now, force: true);
        Flee(ent, settings, args.Instigator, now);
    }

    /// <summary>Gunfire sends everyone near it running.</summary>
    private void OnGunFired(NCGunFiredEvent args)
    {
        if (!_enabled || Settings is not { } settings || TerminatingOrDeleted(args.User))
            return;

        var from = _transform.GetMapCoordinates(args.User);
        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<NCPedestrianComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var comp, out var xform))
        {
            // Muggers live with gunfire; everyone else runs from it.
            if (uid == args.User || comp.Mugger || comp.State == NCPedestrianState.Fleeing ||
                _mobState.IsIncapacitated(uid))
                continue;

            var at = _transform.GetMapCoordinates(uid, xform);
            if (at.MapId != from.MapId || (at.Position - from.Position).Length() > settings.PanicRange)
                continue;

            Say((uid, comp), settings, settings.FleeLines, now);
            Flee((uid, comp), settings, args.User, now);
        }
    }

    private void Say(Entity<NCPedestrianComponent> pedestrian, NCStreetLifePrototype settings, List<LocId> lines,
        TimeSpan now, bool force = false, int amount = 0)
    {
        if (lines.Count == 0 || !force && now < pedestrian.Comp.NextLine)
            return;

        pedestrian.Comp.NextLine = now + settings.LineCooldown;
        var line = _random.Pick(lines);
        _chat.TrySendLocalizedICMessage(pedestrian, () => Loc.GetString(line, ("amount", amount)), InGameICChatType.Speak);
    }

    #endregion
}
