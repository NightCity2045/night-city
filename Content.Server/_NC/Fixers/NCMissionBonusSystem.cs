// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Server._NC.Bank;
using Content.Server._NC.Fixers.Story;
using Content.Server.Chat.Managers;
using Content.Shared._NC.Fixers;
using Content.Shared.Interaction;
using Content.Shared.Mobs.Systems;
using Content.Shared.Popups;
using Robust.Server.Player;
using Robust.Shared.Timing;

namespace Content.Server._NC.Fixers;

/// <summary>
/// Side objectives of mission props: a prisoner who gets out alive, evidence that reaches the fixer's dead drop.
/// Each pays the crew leader and sets a story flag for every member, whether or not the main job is still on.
/// Also opens the shackles of chained prisoners with their key.
/// </summary>
public sealed partial class NCMissionBonusSystem : EntitySystem
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(1);

    [Dependency] private Content.Server._NC.Localization.NCRecipientCultureSystem _culture = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPlayerManager _players = default!;
    [Dependency] private IChatManager _chat = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private NCBankSystem _bank = default!;
    [Dependency] private NCStreetReputationSystem _reputation = default!;
    [Dependency] private NCStorylineSystem _stories = default!;
    [Dependency] private NCFixerMissionSystem _missions = default!;

    private TimeSpan _nextCheck;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<NCShackledComponent, InteractUsingEvent>(OnShackleInteractUsing);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        if (_timing.CurTime < _nextCheck)
            return;

        _nextCheck = _timing.CurTime + CheckInterval;
        var query = EntityQueryEnumerator<NCMissionBonusComponent>();
        while (query.MoveNext(out var uid, out var bonus))
        {
            if (bonus.Leader == 0 || TerminatingOrDeleted(uid))
                continue;

            var achieved = bonus.Kind switch
            {
                NCMissionBonusKind.Rescue => Rescued(uid, bonus),
                NCMissionBonusKind.Deliver => Delivered(uid, bonus),
                _ => false,
            };

            if (achieved)
                Award((uid, bonus));
        }
    }

    /// <summary>The prisoner is alive and well away from where they were held.</summary>
    private bool Rescued(EntityUid uid, NCMissionBonusComponent bonus)
    {
        if (bonus.Origin is not { } origin || _mobState.IsDead(uid) || HasComp<NCShackledComponent>(uid))
            return false;

        var position = _transform.GetMapCoordinates(uid);
        return position.MapId != origin.MapId || (position.Position - origin.Position).Length() >= bonus.RescueDistance;
    }

    /// <summary>The evidence sits in the dead drop of the fixer who gave the job.</summary>
    private bool Delivered(EntityUid uid, NCMissionBonusComponent bonus)
    {
        var parent = Transform(uid).ParentUid;
        while (parent.IsValid())
        {
            if (TryComp<NCFixerDeadDropComponent>(parent, out var drop))
                return drop.Fixer == bonus.Fixer;
            parent = Transform(parent).ParentUid;
        }

        return false;
    }

    private void Award(Entity<NCMissionBonusComponent> ent)
    {
        var bonus = ent.Comp;
        // While the job runs the bonus waits with its reward for whoever collects it; earned later, it is wired to the
        // leader.
        if (bonus.Reward > 0 && !_missions.TryAddBonus(bonus.Leader, bonus.Reward))
            _bank.TryPayFixer(bonus.Leader, bonus.Reward, $"bonus:{MetaData(ent).EntityPrototype?.ID}");

        foreach (var profile in bonus.Crew)
        {
            if (bonus.Flag is { } flag)
                _stories.TrySetFlag(profile, flag, true);
        }

        if (bonus.Message is { } message)
            Notify(bonus.Crew, () => Loc.GetString(message, ("reward", bonus.Reward)));

        if (bonus.Kind == NCMissionBonusKind.Deliver)
            QueueDel(ent);
        else
            RemCompDeferred<NCMissionBonusComponent>(ent);
    }

    private void Notify(List<int> crew, Func<string> message)
    {
        foreach (var session in _players.Sessions)
        {
            if (session.AttachedEntity is { } entity &&
                _reputation.TryGetProfile(entity, out var profile) &&
                crew.Contains(profile))
            {
                _chat.DispatchServerMessage(session, _culture.For(session, message));
            }
        }
    }

    private void OnShackleInteractUsing(Entity<NCShackledComponent> ent, ref InteractUsingEvent args)
    {
        if (args.Handled || MetaData(args.Used).EntityPrototype?.ID != ent.Comp.Key.Id)
            return;

        args.Handled = true;
        RemComp<NCShackledComponent>(ent);
        _popup.PopupEntity(() => Loc.GetString("nc-mission-shackles-open"), ent, args.User);
    }
}
