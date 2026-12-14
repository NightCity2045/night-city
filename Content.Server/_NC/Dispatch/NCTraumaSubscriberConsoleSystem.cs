// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using System.Linq;
using Content.Server._NC.City.Atlas;
using Content.Server._NC.Medical.Bleeding;
using Content.Shared._NC.Dispatch;
using Content.Shared._NC.Identity;
using Content.Shared._NC.Medical.Physiology;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Robust.Server.GameObjects;
using Robust.Shared.Timing;

namespace Content.Server._NC.Dispatch;

/// <summary>
/// Fills Trauma Team's subscriber console: every player character in the round with a running plan, worst
/// biomonitor reading first, then the better plan, then by name.
/// </summary>
public sealed partial class NCTraumaSubscriberConsoleSystem : EntitySystem
{
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly UserInterfaceSystem _ui = default!;
    [Dependency] private readonly NCDispatchSystem _dispatch = default!;
    [Dependency] private readonly NCCityAtlasSystem _atlas = default!;
    [Dependency] private readonly NCBleedingSystem _bleeding = default!;
    [Dependency] private readonly MobStateSystem _mobState = default!;

    private static readonly TimeSpan Refresh = TimeSpan.FromSeconds(2);
    private TimeSpan _nextRefresh;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<NCTraumaSubscriberConsoleComponent, BoundUIOpenedEvent>(OnOpened);
    }

    private void OnOpened(Entity<NCTraumaSubscriberConsoleComponent> ent, ref BoundUIOpenedEvent args)
    {
        _ui.SetUiState(ent.Owner, NCTraumaSubscriberUiKey.Key, new NCTraumaSubscriberUiState(BuildRows()));
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        if (_timing.CurTime < _nextRefresh)
            return;

        _nextRefresh = _timing.CurTime + Refresh;
        List<NCTraumaSubscriberRow>? rows = null;
        var query = EntityQueryEnumerator<NCTraumaSubscriberConsoleComponent>();
        while (query.MoveNext(out var uid, out _))
        {
            if (!_ui.IsUiOpen(uid, NCTraumaSubscriberUiKey.Key))
                continue;

            rows ??= BuildRows();
            _ui.SetUiState(uid, NCTraumaSubscriberUiKey.Key, new NCTraumaSubscriberUiState(rows));
        }
    }

    /// <summary>The subscribers in the round, worst reading first.</summary>
    public List<NCTraumaSubscriberRow> BuildRows()
    {
        var found = new List<(NCTraumaSubscriberRow Row, float Tier)>();
        var query = EntityQueryEnumerator<NCPlayerCharacterComponent, MobStateComponent>();
        while (query.MoveNext(out var uid, out _, out var mobState))
        {
            if (_dispatch.GetPlan(uid) is not { } plan)
                continue;

            _atlas.GetLocation(uid, out var district, out var building);
            var row = new NCTraumaSubscriberRow(
                Name(uid),
                plan.Name.Id,
                _dispatch.GetPlanRemaining(uid),
                ReadCondition((uid, mobState)),
                district,
                building);
            found.Add((row, plan.AutodocCoverage));
        }

        return found
            .OrderByDescending(entry => entry.Row.Condition)
            .ThenByDescending(entry => entry.Tier)
            .ThenBy(entry => entry.Row.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(entry => entry.Row)
            .ToList();
    }

    private NCTraumaSubscriberCondition ReadCondition(Entity<MobStateComponent> body)
    {
        if (_mobState.IsDead(body, body) ||
            TryComp<NCPhysiologyComponent>(body, out var physiology) && physiology.Irreversible)
        {
            return NCTraumaSubscriberCondition.Dead;
        }

        if (_mobState.IsCritical(body, body))
            return NCTraumaSubscriberCondition.Critical;

        return _bleeding.HasActiveBleeding(body)
            ? NCTraumaSubscriberCondition.Bleeding
            : NCTraumaSubscriberCondition.Stable;
    }
}
