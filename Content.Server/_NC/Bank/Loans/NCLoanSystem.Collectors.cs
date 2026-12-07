// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Linq;
using System.Numerics;
using Content.Server.Chat.Systems;
using Content.Server.Examine;
using Content.Server.NPC;
using Content.Server.NPC.HTN;
using Content.Server.NPC.Systems;
using Content.Shared._NC.Bank.Loans;
using Content.Shared.Chat;
using Content.Shared.Interaction;
using Content.Shared.Inventory;
using Content.Shared.Maps;
using Content.Shared.Mobs.Systems;
using Content.Shared.NPC.Systems;
using Content.Shared.Physics;
using Content.Shared.Stacks;
using Robust.Shared.Containers;
using Robust.Shared.Map;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Server._NC.Bank.Loans;

/// <summary>Marks an NPC sent by a loan shark to collect from a debtor. Cash used on it goes to the debt.</summary>
[RegisterComponent]
public sealed partial class NCLoanCollectorComponent : Component
{
    [ViewVariables]
    public int Character;
}

/// <summary>
/// Collectors: once a shark's loan is overdue, a pair of the shark's muscle comes round a corner the debtor cannot
/// see, walks up and demands the debt. Cash handed over pays it; refusing, running or stalling gets the debtor
/// beaten down, and the collectors then take whatever cash the debtor carries towards the debt and leave. They come
/// back while the debt stands.
/// </summary>
public sealed partial class NCLoanSystem
{
    private const string FollowCloseRangeKey = "FollowCloseRange";
    private const string FollowRangeKey = "FollowRange";
    private const float DemandRange = 2.5f;
    private const float WalkOffRange = 8f;
    private const float GiveUpRange = 40f;
    private static readonly TimeSpan DemandTime = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan RevisitDelay = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan LostDelay = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan FirstVisitDelay = TimeSpan.FromMinutes(1);

    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private TurfSystem _turf = default!;
    [Dependency] private ExamineSystem _examine = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private NPCSystem _npc = default!;
    [Dependency] private NpcFactionSystem _factions = default!;
    [Dependency] private ChatSystem _chatSystem = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private SharedContainerSystem _containers = default!;

    private enum VisitState : byte
    {
        Approaching,
        Demanding,
        Attacking,
        Leaving,
    }

    private sealed class Visit
    {
        public EntityUid Debtor;
        public readonly List<EntityUid> Collectors = new();
        public VisitState State;
        public TimeSpan StateUntil;
    }

    private readonly Dictionary<int, Visit> _visits = new();
    private readonly Dictionary<int, TimeSpan> _nextVisit = new();

    private void InitializeCollectors()
    {
        SubscribeLocalEvent<NCLoanCollectorComponent, InteractUsingEvent>(OnCollectorUsing);
    }

    private void ClearCollectors()
    {
        _visits.Clear();
        _nextVisit.Clear();
    }

    private void UpdateCollectors(TimeSpan now)
    {
        foreach (var (character, book) in _books)
        {
            if (!book.Loaded || book.Shark is not { OverdueTerms: > 0 } loan || _visits.ContainsKey(character))
                continue;

            if (!_nextVisit.TryGetValue(character, out var next))
            {
                _nextVisit[character] = now + FirstVisitDelay;
                continue;
            }

            if (now < next || !TryGetBody(character, out var debtor) || !HasComp<ActorComponent>(debtor) ||
                _mobState.IsIncapacitated(debtor))
            {
                continue;
            }

            Deploy(character, debtor, loan, now);
        }

        foreach (var (character, visit) in _visits.ToList())
            UpdateVisit(character, visit, now);
    }

    private void Deploy(int character, EntityUid debtor, Loan loan, TimeSpan now)
    {
        var collectors = loan.Lender != null && _prototypes.TryIndex<EntityPrototype>(loan.Lender, out var lender) &&
                         lender.TryGetComponent<NCLoanSharkComponent>(out var shark, EntityManager.ComponentFactory)
            ? shark.Collectors
            : [];
        if (collectors.Count == 0)
        {
            _nextVisit[character] = now + RevisitDelay;
            return;
        }

        var center = _transform.GetMapCoordinates(debtor);
        if ((FindHiddenTile(center, 8, 16, debtor) ?? FindHiddenTile(center, 5, 16, null)) is not { } exit)
        {
            _nextVisit[character] = now + LostDelay;
            return;
        }

        var visit = new Visit { Debtor = debtor, State = VisitState.Approaching };
        foreach (var proto in collectors)
        {
            var collector = Spawn(proto, exit);
            EnsureComp<NCLoanCollectorComponent>(collector).Character = character;
            if (TryComp<HTNComponent>(collector, out var htn))
            {
                _npc.SetBlackboard(collector, FollowCloseRangeKey, 1.2f, htn);
                _npc.SetBlackboard(collector, FollowRangeKey, 1.6f, htn);
                _npc.SetBlackboard(collector, NPCBlackboard.FollowTarget,
                    new EntityCoordinates(debtor, Vector2.Zero), htn);
            }

            visit.Collectors.Add(collector);
        }

        _visits[character] = visit;
    }

    private void UpdateVisit(int character, Visit visit, TimeSpan now)
    {
        visit.Collectors.RemoveAll(c => TerminatingOrDeleted(c));
        var standing = visit.Collectors.Where(c => !_mobState.IsIncapacitated(c)).ToList();
        var debtor = visit.Debtor;
        var loan = _books.TryGetValue(character, out var book) ? book.Shark : null;

        if (visit.State == VisitState.Leaving)
        {
            if (now >= visit.StateUntil)
                EndVisit(character, visit, now + RevisitDelay);
            return;
        }

        // Beaten off: the shark sends someone else later.
        if (standing.Count == 0)
        {
            EndVisit(character, visit, now + RevisitDelay);
            return;
        }

        if (TerminatingOrDeleted(debtor) || _mobState.IsDead(debtor) || loan == null ||
            Distance(standing[0], debtor) > GiveUpRange)
        {
            Leave(visit, standing, loan == null ? "nc-loan-collector-paid" : null, now);
            _nextVisit[character] = now + LostDelay;
            return;
        }

        var nearest = standing.Min(c => Distance(c, debtor));
        switch (visit.State)
        {
            case VisitState.Approaching when nearest <= DemandRange:
                visit.State = VisitState.Demanding;
                visit.StateUntil = now + DemandTime;
                Say(standing[0], "nc-loan-collector-demand", loan.Owed);
                break;

            case VisitState.Demanding when now >= visit.StateUntil || nearest > WalkOffRange:
                visit.State = VisitState.Attacking;
                Say(standing[0], "nc-loan-collector-attack", loan.Owed);
                foreach (var collector in standing)
                    _factions.AggroEntity(collector, debtor);
                break;

            case VisitState.Attacking when _mobState.IsIncapacitated(debtor):
                foreach (var collector in visit.Collectors)
                    _factions.DeAggroEntity(collector, debtor);

                var taken = TakeCash(debtor, loan.Owed);
                if (taken > 0 && book != null)
                    Repay(book, loan, taken, isBank: false);
                Say(standing[0], taken > 0 ? "nc-loan-collector-took" : "nc-loan-collector-nothing", taken);
                Leave(visit, standing, null, now);
                break;
        }
    }

    /// <summary>Takes up to the amount in cash from everything the body carries. Returns what was taken.</summary>
    private long TakeCash(EntityUid body, long amount)
    {
        var pending = new Stack<EntityUid>();
        foreach (var held in _hands.EnumerateHeld(body))
            pending.Push(held);
        var slots = _inventory.GetSlotEnumerator(body);
        while (slots.NextItem(out var item))
            pending.Push(item);

        long taken = 0;
        var seen = new HashSet<EntityUid>();
        while (taken < amount && pending.TryPop(out var item))
        {
            if (!seen.Add(item))
                continue;

            if (TryComp<StackComponent>(item, out var stack) &&
                stack.StackTypeId == _bank.Configuration.CurrencyStack)
            {
                var take = (int) Math.Min(amount - taken, stack.Count);
                if (take > 0 && _stacks.TryUse((item, stack), take))
                    taken += take;
            }

            if (!TryComp<ContainerManagerComponent>(item, out var containers))
                continue;
            foreach (var container in _containers.GetAllContainers(item, containers))
            {
                foreach (var inner in container.ContainedEntities)
                    pending.Push(inner);
            }
        }

        return taken;
    }

    private void Leave(Visit visit, List<EntityUid> standing, LocId? line, TimeSpan now)
    {
        if (line is { } said && standing.Count > 0)
            Say(standing[0], said, 0);

        foreach (var collector in visit.Collectors)
        {
            _factions.DeAggroEntity(collector, visit.Debtor);
            if (TryComp<HTNComponent>(collector, out var htn))
                htn.Blackboard.Remove<EntityCoordinates>(NPCBlackboard.FollowTarget);
        }

        visit.State = VisitState.Leaving;
        visit.StateUntil = now + TimeSpan.FromSeconds(8);
    }

    /// <summary>Collectors still standing vanish; the fallen stay where they lie.</summary>
    private void EndVisit(int character, Visit visit, TimeSpan next)
    {
        foreach (var collector in visit.Collectors)
        {
            if (!TerminatingOrDeleted(collector) && !_mobState.IsIncapacitated(collector))
                QueueDel(collector);
        }

        _visits.Remove(character);
        _nextVisit[character] = next;
    }

    /// <summary>The debt is settled: any collectors on their way go home.</summary>
    private void CallOffCollectors(int character)
    {
        _nextVisit.Remove(character);
        if (!_visits.TryGetValue(character, out var visit) || visit.State == VisitState.Leaving)
            return;

        var standing = visit.Collectors.Where(c => !TerminatingOrDeleted(c) && !_mobState.IsIncapacitated(c)).ToList();
        Leave(visit, standing, "nc-loan-collector-paid", _timing.CurTime);
    }

    private void OnCollectorUsing(Entity<NCLoanCollectorComponent> collector, ref InteractUsingEvent args)
    {
        if (args.Handled || _mobState.IsIncapacitated(collector) ||
            !TryComp<StackComponent>(args.Used, out var stack))
        {
            return;
        }

        args.Handled = TryPayCash(collector, args.User, (args.Used, stack));
    }

    private void Say(EntityUid speaker, LocId line, long amount)
    {
        _chatSystem.TrySendInGameICMessage(speaker, Loc.GetString(line, ("amount", amount)),
            InGameICChatType.Speak, ChatTransmitRange.Normal);
    }

    private float Distance(EntityUid from, EntityUid to)
    {
        var a = _transform.GetMapCoordinates(from);
        var b = _transform.GetMapCoordinates(to);
        return a.MapId == b.MapId ? (a.Position - b.Position).Length() : float.MaxValue;
    }

    /// <summary>A walkable tile between the two distances from the centre, out of the watcher's sight.</summary>
    private EntityCoordinates? FindHiddenTile(MapCoordinates center, int minimum, int radius, EntityUid? hiddenFrom)
    {
        var mapUid = _map.GetMapOrInvalid(center.MapId);
        if (!mapUid.IsValid())
            return null;

        for (var ring = minimum; ring <= radius; ring++)
        {
            for (var dx = -ring; dx <= ring; dx++)
            {
                for (var dy = -ring; dy <= ring; dy++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != ring)
                        continue;

                    var world = center.Position + new Vector2(dx, dy);
                    if (!_map.TryFindGridAt(mapUid, world, out var gridUid, out var grid) ||
                        !_map.TryGetTileRef(gridUid, grid, world, out var tile) ||
                        tile.Tile.IsEmpty ||
                        _turf.IsTileBlocked(gridUid, tile.GridIndices, CollisionGroup.Impassable, grid))
                    {
                        continue;
                    }

                    var coordinates = _map.GridTileToLocal(gridUid, grid, tile.GridIndices);
                    if (hiddenFrom is { } watcher &&
                        _examine.InRangeUnOccluded(watcher, _transform.ToMapCoordinates(coordinates), radius + 2))
                    {
                        continue;
                    }

                    return coordinates;
                }
            }
        }

        return null;
    }
}
