// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Server._NC.Bank;
using Content.Server._NC.Combat.Morale;
using Content.Server.NPC.HTN;
using Content.Server.NPC.Systems;
using Content.Shared._NC.Fixers;
using Content.Shared._NC.Fixers.Conversation;
using Content.Shared.Mobs.Systems;
using Content.Shared.NPC.Systems;
using Content.Shared.Popups;
using Content.Shared.Verbs;
using Robust.Server.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._NC.Fixers.Conversation;

/// <summary>
/// Runs <see cref="NCConversationPrototype"/> talks. A player opens the talk with the "Talk" verb; every line
/// they pick lands or falls flat by chance, better for a known street name, and moves the rapport counter.
/// Gestures can cost money from the speaker's bank account or call somebody out to fight. The outcome is raised
/// as <see cref="NCConversationEndedEvent"/> so missions can win, fail or start a fight from it. While someone has
/// the talk open, the partner stands still and hears them out instead of walking off.
/// </summary>
public sealed partial class NCConversationSystem : EntitySystem
{
    private const string UiName = "NCConversationBoundUserInterface";
    private static readonly TimeSpan ChallengeCheckInterval = TimeSpan.FromSeconds(0.5);

    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private UserInterfaceSystem _ui = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private NpcFactionSystem _factions = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private NCBankSystem _bank = default!;
    [Dependency] private NCStreetReputationSystem _reputation = default!;
    [Dependency] private NPCSystem _npc = default!;
    [Dependency] private NCMoraleSystem _morale = default!;

    /// <summary>How far from the partner an arena marker can be and still be the pit the partner sends fighters to.</summary>
    private const float ArenaRange = 24f;

    /// <summary>How far from the pit the challenger may wander before the bout counts as walked out on.</summary>
    private const float ChallengeLeaveRange = 12f;

    /// <summary>The partner's people put to sleep while a bout is on, so they keep out of the fight.</summary>
    private readonly Dictionary<EntityUid, List<EntityUid>> _heldCrowd = new();

    private TimeSpan _nextChallengeCheck;

    /// <summary>Partners put to sleep while someone talks to them, to be woken once the talk is left.</summary>
    private readonly HashSet<EntityUid> _held = new();

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<NCConversationComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<NCConversationComponent, GetVerbsEvent<InteractionVerb>>(OnGetVerbs);
        SubscribeLocalEvent<NCConversationComponent, BoundUIOpenedEvent>(OnUiOpened);
        SubscribeLocalEvent<NCConversationComponent, NCConversationChooseMessage>(OnChoose);
        SubscribeLocalEvent<NCConversationComponent, BoundUIClosedEvent>(OnUiClosed);
        SubscribeLocalEvent<NCConversationComponent, ComponentShutdown>(OnShutdown);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        if (_timing.CurTime < _nextChallengeCheck)
            return;

        _nextChallengeCheck = _timing.CurTime + ChallengeCheckInterval;
        var query = EntityQueryEnumerator<NCConversationComponent>();
        while (query.MoveNext(out var uid, out var talk))
        {
            if (talk.Opponent != null)
                CheckChallenge((uid, talk));
            UpdateHold((uid, talk));
        }
    }

    /// <summary>
    /// Keeps the partner in place while someone has the talk open; lets it go once the talk is left, over, or the
    /// partner's people have turned on someone.
    /// </summary>
    private void UpdateHold(Entity<NCConversationComponent> ent)
    {
        var hold = ent.Comp.Outcome == NCConversationOutcome.Open &&
                   !_mobState.IsIncapacitated(ent) &&
                   (_ui.IsUiOpen(ent.Owner, NCConversationUiKey.Key) || ent.Comp.Opponent != null) &&
                   (!TryComp<NCMissionGuardComponent>(ent, out var guard) || guard.Hostile.Count == 0);

        if (hold == _held.Contains(ent))
            return;

        if (!TryComp<HTNComponent>(ent, out var htn))
            return;

        if (hold)
        {
            // Only a partner that was up and about is put down, so only that one is woken again.
            if (!_npc.IsAwake(ent, htn))
                return;

            _npc.SleepNPC(ent, htn);
            _held.Add(ent);
        }
        else
        {
            _held.Remove(ent);
            _npc.WakeNPC(ent, htn);
        }
    }

    private void OnUiClosed(Entity<NCConversationComponent> ent, ref BoundUIClosedEvent args)
    {
        UpdateHold(ent);
    }

    private void OnShutdown(Entity<NCConversationComponent> ent, ref ComponentShutdown args)
    {
        _held.Remove(ent);
        ReleaseCrowd(ent);
    }

    private void OnStartup(Entity<NCConversationComponent> ent, ref ComponentStartup args)
    {
        if (_prototypes.TryIndex(ent.Comp.Conversation, out var conversation))
            ent.Comp.Node = conversation.Start;

        _ui.SetUi(ent.Owner, NCConversationUiKey.Key, new InterfaceData(UiName));
        RefreshAll(ent);
    }

    private void OnGetVerbs(Entity<NCConversationComponent> ent, ref GetVerbsEvent<InteractionVerb> args)
    {
        if (!args.CanAccess || !args.CanInteract || ent.Comp.Outcome != NCConversationOutcome.Open)
            return;

        var user = args.User;
        args.Verbs.Add(new InteractionVerb
        {
            Text = Loc.GetString("nc-conversation-verb"),
            Act = () => TryOpen(ent, user),
            Priority = 2,
        });
    }

    /// <summary>Opens the talk window for the user, if the NPC is willing and able to talk.</summary>
    public bool TryOpen(Entity<NCConversationComponent> ent, EntityUid user)
    {
        if (ent.Comp.Outcome != NCConversationOutcome.Open || _mobState.IsIncapacitated(ent))
            return false;

        var attempt = new NCConversationAttemptEvent(user);
        RaiseLocalEvent(ent, ref attempt);
        if (attempt.Cancelled)
        {
            if (attempt.Reason != null)
                _popup.PopupEntity(attempt.Reason, ent, user);
            return false;
        }

        _ui.OpenUi(ent.Owner, NCConversationUiKey.Key, user);
        return true;
    }

    private void OnUiOpened(Entity<NCConversationComponent> ent, ref BoundUIOpenedEvent args)
    {
        RefreshAll(ent);
        UpdateHold(ent);
    }

    private void OnChoose(Entity<NCConversationComponent> ent, ref NCConversationChooseMessage args)
    {
        TryChoose(ent, args.Actor, args.Option);
    }

    /// <summary>The user says one line of the current node.</summary>
    public bool TryChoose(Entity<NCConversationComponent> ent, EntityUid user, int index)
    {
        if (ent.Comp.Outcome != NCConversationOutcome.Open || ent.Comp.Opponent != null ||
            _mobState.IsIncapacitated(ent) ||
            !_prototypes.TryIndex(ent.Comp.Conversation, out var conversation) ||
            conversation.GetNode(ent.Comp.Node) is not { } node ||
            index < 0 || index >= node.Options.Count)
        {
            return false;
        }

        var option = node.Options[index];
        if (!option.Repeatable && ent.Comp.Used.Contains((node.Id, index)))
            return false;

        if (option.Cost > 0 &&
            (!_bank.TryGetCharacterAccount(user, out var account) ||
             !_bank.TryPayPurchase(account, option.Cost, $"talk:{conversation.ID}", user)))
        {
            _popup.PopupEntity(() => Loc.GetString("nc-conversation-no-money", ("cost", option.Cost)), ent, user);
            return false;
        }

        ent.Comp.Used.Add((node.Id, index));
        if (option.Opponent is { } opponent)
        {
            StartChallenge(ent, user, index, opponent);
            return true;
        }

        var level = _reputation.TryGetProfile(user, out var profile)
            ? _reputation.GetLevel(_reputation.GetReputation(profile))
            : 0;
        var chance = Math.Clamp(option.Chance + level * option.ChancePerLevel, 0f, 1f);
        Resolve(ent, conversation, option, user, _random.Prob(chance));
        return true;
    }

    private void Resolve(
        Entity<NCConversationComponent> ent,
        NCConversationPrototype conversation,
        NCConversationOption option,
        EntityUid user,
        bool landed)
    {
        if (landed)
        {
            ent.Comp.Rapport += option.Rapport;
            ent.Comp.Reply = option.Success;
            ent.Comp.Node = option.Next ?? ent.Comp.Node;
        }
        else
        {
            ent.Comp.Rapport -= option.Penalty;
            ent.Comp.Reply = option.Failure;
            ent.Comp.Node = option.FailNext ?? ent.Comp.Node;
        }

        var effect = landed ? option.Effect : option.FailEffect;
        switch (effect)
        {
            case NCConversationEffect.Win:
                End(ent, conversation, user, NCConversationOutcome.Won);
                return;
            case NCConversationEffect.Lose:
                End(ent, conversation, user, NCConversationOutcome.Lost);
                return;
            case NCConversationEffect.Hostile:
                End(ent, conversation, user, NCConversationOutcome.Hostile);
                return;
        }

        if (ent.Comp.Rapport >= conversation.Goal)
            End(ent, conversation, user, NCConversationOutcome.Won);
        else if (ent.Comp.Rapport <= conversation.FailAt)
            End(ent, conversation, user, conversation.LostEffect == NCConversationEffect.Hostile
                ? NCConversationOutcome.Hostile
                : NCConversationOutcome.Lost);
        else if (!HasChoices(ent.Comp, conversation))
            End(ent, conversation, user, NCConversationOutcome.Lost);
        else
            RefreshAll(ent);
    }

    private void End(
        Entity<NCConversationComponent> ent,
        NCConversationPrototype conversation,
        EntityUid user,
        NCConversationOutcome outcome)
    {
        ent.Comp.Outcome = outcome;
        ent.Comp.Reply = outcome switch
        {
            NCConversationOutcome.Won => conversation.Won ?? ent.Comp.Reply,
            NCConversationOutcome.Lost => conversation.Lost ?? ent.Comp.Reply,
            _ => ent.Comp.Reply,
        };

        var ev = new NCConversationEndedEvent(user, outcome);
        RaiseLocalEvent(ent, ref ev);
        RefreshAll(ent);
    }

    private static bool HasChoices(NCConversationComponent talk, NCConversationPrototype conversation)
    {
        if (conversation.GetNode(talk.Node) is not { } node)
            return false;

        if (node.Wait)
            return true;

        for (var i = 0; i < node.Options.Count; i++)
        {
            if (node.Options[i].Repeatable || !talk.Used.Contains((node.Id, i)))
                return true;
        }

        return false;
    }

    /// <summary>Moves an open talk to another node from outside, such as a job reaching its next step.</summary>
    public bool TrySetNode(Entity<NCConversationComponent?> ent, string node)
    {
        if (!Resolve(ent, ref ent.Comp, false) || ent.Comp.Outcome != NCConversationOutcome.Open ||
            !_prototypes.TryIndex(ent.Comp.Conversation, out var conversation) || conversation.GetNode(node) == null)
        {
            return false;
        }

        ent.Comp.Node = node;
        ent.Comp.Reply = null;
        RefreshAll((ent.Owner, ent.Comp));
        return true;
    }

    /// <summary>Whether the talk is paused at a node that waits for something outside.</summary>
    public bool IsWaiting(Entity<NCConversationComponent?> ent)
    {
        return Resolve(ent, ref ent.Comp, false) &&
               _prototypes.TryIndex(ent.Comp.Conversation, out var conversation) &&
               conversation.GetNode(ent.Comp.Node) is { Wait: true };
    }

    /// <summary>Opens the talk for a user without the verb, when the NPC itself starts talking.</summary>
    public void OpenFor(Entity<NCConversationComponent?> ent, EntityUid user)
    {
        if (Resolve(ent, ref ent.Comp, false) && ent.Comp.Outcome == NCConversationOutcome.Open)
            TryOpen((ent.Owner, ent.Comp), user);
    }

    #region Challenges

    private void StartChallenge(Entity<NCConversationComponent> ent, EntityUid user, int index, EntProtoId opponent)
    {
        // The fighter steps into the pit when the place has one, else up to the partner's table.
        var arena = FindArena(ent);
        var coordinates = arena ?? Transform(ent).Coordinates.Offset(new System.Numerics.Vector2(1.5f, 0f));
        var fighter = Spawn(opponent, coordinates);
        _factions.AggroEntity(fighter, user);
        ent.Comp.Opponent = fighter;
        ent.Comp.Challenger = user;
        ent.Comp.ChallengeOption = index;
        ent.Comp.ChallengeOrigin = coordinates;
        ent.Comp.Reply = null;
        HoldCrowd(ent);
        _popup.PopupEntity(() => Loc.GetString(arena != null ? "nc-conversation-challenge-arena" : "nc-conversation-challenge"),
            fighter, user, PopupType.Medium);
        RefreshAll(ent);
    }

    /// <summary>The nearest arena marker within reach of the partner, on its level.</summary>
    private EntityCoordinates? FindArena(EntityUid partner)
    {
        var origin = _transform.GetMapCoordinates(partner);
        EntityCoordinates? best = null;
        var bestDistance = ArenaRange * ArenaRange;
        var query = EntityQueryEnumerator<NCMissionMarkerComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var marker, out var xform))
        {
            if (marker.Kind != NCMissionMarkerKind.Arena || xform.MapID != origin.MapId)
                continue;

            var distance = (_transform.GetWorldPosition(xform) - origin.Position).LengthSquared();
            if (distance > bestDistance)
                continue;

            bestDistance = distance;
            best = xform.Coordinates;
        }

        return best;
    }

    /// <summary>
    /// A challenge ends when one side goes down, the fighter gives up, or the challenger walks away from the pit.
    /// </summary>
    private void CheckChallenge(Entity<NCConversationComponent> ent)
    {
        if (ent.Comp.Opponent is not { } opponent || ent.Comp.Challenger is not { } challenger)
            return;

        // A fighter who throws down the hammer and gives up has lost the bout.
        var opponentDown = TerminatingOrDeleted(opponent) || _mobState.IsIncapacitated(opponent) ||
                           _morale.GetState(opponent) is NCMoraleState.Surrendered or NCMoraleState.Fleeing;
        var pit = ent.Comp.ChallengeOrigin ?? Transform(ent).Coordinates;
        var challengerDown = TerminatingOrDeleted(challenger) || _mobState.IsIncapacitated(challenger) ||
                             !_transform.InRange(Transform(challenger).Coordinates, pit, ChallengeLeaveRange);
        if (!opponentDown && !challengerDown)
            return;

        var index = ent.Comp.ChallengeOption;
        ent.Comp.Opponent = null;
        ent.Comp.Challenger = null;
        ent.Comp.ChallengeOption = -1;
        ent.Comp.ChallengeOrigin = null;
        if (!TerminatingOrDeleted(opponent))
            _factions.DeAggroEntity(opponent, challenger);
        ReleaseCrowd(ent, opponent, challenger);

        if (!_prototypes.TryIndex(ent.Comp.Conversation, out var conversation) ||
            conversation.GetNode(ent.Comp.Node) is not { } node ||
            index < 0 || index >= node.Options.Count)
        {
            RefreshAll(ent);
            return;
        }

        Resolve(ent, conversation, node.Options[index], challenger, opponentDown && !challengerDown);
    }

    /// <summary>
    /// The partner's people stay where they stand while the bout is on, so they neither wander into the fight nor
    /// join it over a stray blow.
    /// </summary>
    private void HoldCrowd(Entity<NCConversationComponent> ent)
    {
        if (!TryComp<NCMissionGuardComponent>(ent, out var partner))
            return;

        var held = new List<EntityUid>();
        var query = EntityQueryEnumerator<NCMissionGuardComponent, HTNComponent>();
        while (query.MoveNext(out var uid, out var guard, out var htn))
        {
            if (uid == ent.Owner || guard.Mission != partner.Mission || _mobState.IsIncapacitated(uid) ||
                !_npc.IsAwake(uid, htn))
            {
                continue;
            }

            _npc.SleepNPC(uid, htn);
            held.Add(uid);
        }

        _heldCrowd[ent] = held;
    }

    /// <summary>Lets the partner's people go after the bout, forgetting any stray blow from either fighter.</summary>
    private void ReleaseCrowd(Entity<NCConversationComponent> ent, EntityUid? fighter = null, EntityUid? challenger = null)
    {
        if (!_heldCrowd.Remove(ent, out var held))
            return;

        foreach (var uid in held)
        {
            if (TerminatingOrDeleted(uid))
                continue;

            if (fighter is { } f)
                _factions.DeAggroEntity(uid, f);
            if (challenger is { } c)
                _factions.DeAggroEntity(uid, c);
            if (TryComp<HTNComponent>(uid, out var htn))
                _npc.WakeNPC(uid, htn);
        }
    }

    #endregion

    #region Window

    /// <summary>Sets what every talker's window shows; a window opened later gets it too.</summary>
    private void RefreshAll(Entity<NCConversationComponent> ent)
    {
        if (!_prototypes.TryIndex(ent.Comp.Conversation, out var conversation) ||
            conversation.GetNode(ent.Comp.Node) is not { } node)
        {
            return;
        }

        var choices = new List<NCConversationChoice>();
        if (ent.Comp.Outcome == NCConversationOutcome.Open && ent.Comp.Opponent == null)
        {
            for (var i = 0; i < node.Options.Count; i++)
            {
                var option = node.Options[i];
                if (option.Repeatable || !ent.Comp.Used.Contains((node.Id, i)))
                    choices.Add(new NCConversationChoice(i, option.Text.Id, option.Cost, option.Opponent != null));
            }
        }

        _ui.SetUiState(ent.Owner, NCConversationUiKey.Key, new NCConversationState(
            Name(ent),
            node.Line.Id,
            ent.Comp.Reply?.Id,
            ent.Comp.Rapport,
            conversation.Goal,
            choices,
            ent.Comp.Opponent != null,
            ent.Comp.Outcome));
    }

    #endregion
}
