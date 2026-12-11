// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using System.Numerics;
using Content.Server.NPC;
using Content.Server.NPC.HTN;
using Content.Shared._NC.StreetLife;
using Content.Shared.Interaction;
using Content.Shared.NPC.Systems;
using Content.Shared.Stacks;
using Robust.Shared.Map;
using Robust.Shared.Random;

namespace Content.Server._NC.StreetLife;

/// <summary>
/// Muggers, the scavengers of the Hot Zone: one walks up to a player in reach and demands some cash. Cash handed
/// to it (used on it) pays it off and it leaves; when time runs out, or the player walks off, it attacks. A gun
/// drawn on it makes a bold one attack and the rest back off. Hurt, it fights back.
/// </summary>
public sealed partial class NCStreetLifeSystem
{
    /// <summary>A mugger stops this close to its victim to make its demand.</summary>
    private const float DemandRange = 2f;

    /// <summary>A victim that gets this far away while the mugger waits is chased down.</summary>
    private const float WalkOffRange = 7f;

    /// <summary>A mugger after a victim this far gives up.</summary>
    private const float GiveUpRange = 20f;

    [Dependency] private NpcFactionSystem _factions = default!;
    [Dependency] private SharedStackSystem _stacks = default!;

    private void UpdateMugger(Entity<NCPedestrianComponent> mugger, NCStreetLifePrototype settings, MapCoordinates at,
        TimeSpan now)
    {
        var comp = mugger.Comp;
        var victim = comp.Victim;

        // Lost the victim: back to roaming the ruins.
        if (comp.State is NCPedestrianState.Approaching or NCPedestrianState.Demanding or NCPedestrianState.Attacking &&
            (victim is not { } target || TerminatingOrDeleted(target) || _mobState.IsIncapacitated(target) ||
             Distance(at, target) > GiveUpRange))
        {
            CallOff(mugger, settings, now);
            return;
        }

        // A gun drawn on the mugger: the bold go for it, the rest back off.
        if (comp.State != NCPedestrianState.Attacking && FindAimer(at, settings) is { } aimer)
        {
            if (comp.Bold)
            {
                Attack(mugger, settings, aimer, now);
            }
            else if (comp.State != NCPedestrianState.Fleeing)
            {
                Say(mugger, settings, settings.MugBackOffLines, now, force: true);
                comp.Victim = null;
                comp.NextMugAt = now + settings.MugCooldown;
                Flee(mugger, settings, aimer, now);
            }

            return;
        }

        switch (comp.State)
        {
            case NCPedestrianState.Walking:
                if (now >= comp.NextMugAt && FindVictim(mugger, at, settings) is { } found)
                {
                    comp.Victim = found;
                    comp.Demand = _random.Next(settings.DemandMin, settings.DemandMax + 1);
                    SetState(mugger, NCPedestrianState.Approaching, null, TimeSpan.Zero);
                    Chase(mugger, found);
                    Say(mugger, settings, settings.MugApproachLines, now, force: true);
                    break;
                }

                UpdateWalk(mugger, settings, at, now);
                break;

            case NCPedestrianState.Approaching when Distance(at, victim!.Value) <= DemandRange:
                SetState(mugger, NCPedestrianState.Demanding, null, now + settings.DemandTime);
                _hints.TryShow(victim!.Value, "NCHintMugger"); // NC
                Say(mugger, settings, settings.MugDemandLines, now, force: true, amount: comp.Demand);
                break;

            case NCPedestrianState.Demanding when now >= comp.StateUntil || Distance(at, victim!.Value) > WalkOffRange:
                Attack(mugger, settings, victim!.Value, now);
                break;

            case NCPedestrianState.Fleeing when now >= comp.StateUntil:
                CallOff(mugger, settings, now);
                break;

            case NCPedestrianState.Fleeing:
                UpdateWalk(mugger, settings, at, now);
                break;
        }
    }

    /// <summary>The nearest standing player within reach whom no other mugger is after.</summary>
    private EntityUid? FindVictim(Entity<NCPedestrianComponent> mugger, MapCoordinates at, NCStreetLifePrototype settings)
    {
        EntityUid? victim = null;
        var best = settings.MugRange;
        foreach (var (player, playerAt) in _players)
        {
            if (playerAt.MapId != at.MapId || _mobState.IsIncapacitated(player))
                continue;

            var distance = (playerAt.Position - at.Position).Length();
            if (distance > best || IsMugged(player, mugger))
                continue;

            best = distance;
            victim = player;
        }

        return victim;
    }

    private bool IsMugged(EntityUid player, EntityUid except)
    {
        var query = EntityQueryEnumerator<NCPedestrianComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (uid != except && comp.Mugger && comp.Victim == player)
                return true;
        }

        return false;
    }

    /// <summary>Cash used on a mugger pays it off; a gun pushed at it counts as drawing one.</summary>
    private void OnMuggerUsing(Entity<NCPedestrianComponent> mugger, ref InteractUsingEvent args)
    {
        if (_mobState.IsIncapacitated(mugger) || Settings is not { } settings)
            return;

        var now = _timing.CurTime;
        if (TryComp<StackComponent>(args.Used, out var stack) && stack.StackTypeId == _bank.Configuration.CurrencyStack)
        {
            args.Handled = true;
            Pay(mugger, settings, (args.Used, stack), now);
            return;
        }

        if (!HasComp<Content.Shared.Weapons.Ranged.Components.GunComponent>(args.Used) ||
            mugger.Comp.State == NCPedestrianState.Attacking)
        {
            return;
        }

        args.Handled = true;
        if (mugger.Comp.Bold)
        {
            Attack(mugger, settings, args.User, now);
            return;
        }

        Say(mugger, settings, settings.MugBackOffLines, now, force: true);
        mugger.Comp.Victim = null;
        mugger.Comp.NextMugAt = now + settings.MugCooldown;
        Flee(mugger, settings, args.User, now);
    }

    /// <summary>Takes what it asked for out of the stack; once it has it all, it is satisfied and leaves.</summary>
    private void Pay(Entity<NCPedestrianComponent> mugger, NCStreetLifePrototype settings,
        Entity<StackComponent> cash, TimeSpan now)
    {
        var comp = mugger.Comp;
        if (comp.State is not (NCPedestrianState.Approaching or NCPedestrianState.Demanding) || comp.Demand <= 0)
        {
            Say(mugger, settings, settings.MugApproachLines, now);
            return;
        }

        var taken = Math.Min(comp.Demand, _stacks.GetCount(cash.AsNullable()));
        if (taken <= 0 || !_stacks.TryUse(cash.AsNullable(), taken))
            return;

        comp.Demand -= taken;
        if (comp.Demand > 0)
        {
            // Not enough: a few more seconds to find the rest.
            comp.StateUntil = now + settings.DemandTime;
            Say(mugger, settings, settings.MugDemandLines, now, force: true, amount: comp.Demand);
            return;
        }

        Say(mugger, settings, settings.MugPaidLines, now, force: true);
        CallOff(mugger, settings, now);
    }

    /// <summary>The mugger goes for <paramref name="target"/> with whatever it holds.</summary>
    private void Attack(Entity<NCPedestrianComponent> mugger, NCStreetLifePrototype settings, EntityUid target,
        TimeSpan now)
    {
        mugger.Comp.Victim = target;
        SetState(mugger, NCPedestrianState.Attacking, target, TimeSpan.Zero);
        _factions.AggroEntity(mugger.Owner, target);
        Chase(mugger, target);
        _movementSpeed.RefreshMovementSpeedModifiers(mugger.Owner);
        Say(mugger, settings, settings.MugAttackLines, now, force: true);
    }

    /// <summary>Done with its victim, paid or not: it leaves players alone for a while and roams on.</summary>
    private void CallOff(Entity<NCPedestrianComponent> mugger, NCStreetLifePrototype settings, TimeSpan now)
    {
        if (mugger.Comp.Victim is { } victim)
            _factions.DeAggroEntity(mugger.Owner, victim);

        mugger.Comp.Victim = null;
        mugger.Comp.Demand = 0;
        mugger.Comp.NextMugAt = now + settings.MugCooldown;
        SetState(mugger, NCPedestrianState.Walking, null, TimeSpan.Zero);
        PickDestination(mugger, settings);
    }

    /// <summary>Walks right up to <paramref name="target"/> and keeps after it.</summary>
    private void Chase(Entity<NCPedestrianComponent> mugger, EntityUid target)
    {
        mugger.Comp.Destination = null;
        mugger.Comp.GoingInside = false;
        if (!TryComp<HTNComponent>(mugger, out var htn))
            return;

        _npc.SetBlackboard(mugger, FollowCloseRangeKey, 1.2f, htn);
        _npc.SetBlackboard(mugger, FollowRangeKey, 1.6f, htn);
        _npc.SetBlackboard(mugger, NPCBlackboard.FollowTarget, new EntityCoordinates(target, Vector2.Zero), htn);
    }

    private float Distance(MapCoordinates at, EntityUid other)
    {
        var there = _transform.GetMapCoordinates(other);
        return there.MapId == at.MapId ? (there.Position - at.Position).Length() : float.MaxValue;
    }
}
