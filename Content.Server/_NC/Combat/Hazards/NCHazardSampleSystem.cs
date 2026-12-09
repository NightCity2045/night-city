// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Shared._NC.Combat.Hazards;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.DoAfter;
using Content.Shared.Examine;
using Content.Shared.FixedPoint;
using Content.Shared.Interaction;
using Content.Shared.Popups;
using Robust.Shared.Timing;

namespace Content.Server._NC.Combat.Hazards;

/// <summary>
/// Drawing rare research stock out of Hot Zone hazards. The draw takes a while and the hazard keeps hurting whoever
/// stands in it, so a sample costs the risk a laboratory would rather not take itself.
/// </summary>
public sealed partial class NCHazardSampleSystem : EntitySystem
{
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedDoAfterSystem _doAfter = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedSolutionContainerSystem _solutions = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<NCHazardSampleComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<NCHazardSampleComponent, InteractUsingEvent>(OnInteractUsing);
        SubscribeLocalEvent<NCHazardSampleComponent, NCHazardSampleDoAfterEvent>(OnDrawn);
        SubscribeLocalEvent<NCHazardSampleComponent, ExaminedEvent>(OnExamined);
    }

    private void OnMapInit(Entity<NCHazardSampleComponent> ent, ref MapInitEvent args)
    {
        ent.Comp.LastRefill = _timing.CurTime;
    }

    private void OnInteractUsing(Entity<NCHazardSampleComponent> ent, ref InteractUsingEvent args)
    {
        if (args.Handled || !_solutions.TryGetRefillableSolution(args.Used, out _, out _))
            return;

        args.Handled = true;
        TryStartDraw(ent, args.User, args.Used);
    }

    /// <summary>Starts drawing a sample into the held container. False when the hazard is spent or the draw cannot start.</summary>
    public bool TryStartDraw(Entity<NCHazardSampleComponent> ent, EntityUid user, EntityUid container)
    {
        Refill(ent);
        if (ent.Comp.Stock < 1f)
        {
            _popup.PopupEntity(() => Loc.GetString("nc-hazard-sample-spent"), ent, user);
            return false;
        }

        var started = _doAfter.TryStartDoAfter(new DoAfterArgs(EntityManager, user, ent.Comp.DrawTime,
            new NCHazardSampleDoAfterEvent(), ent, ent, container)
        {
            BreakOnMove = true,
            NeedHand = true,
        });
        if (started)
            _popup.PopupEntity(() => Loc.GetString("nc-hazard-sample-start"), ent, user);
        return started;
    }

    private void OnDrawn(Entity<NCHazardSampleComponent> ent, ref NCHazardSampleDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled || args.Used is not { } container ||
            !_solutions.TryGetRefillableSolution(container, out var soln, out var solution))
        {
            return;
        }

        args.Handled = true;
        Refill(ent);
        var units = MathF.Min(ent.Comp.UnitsPerDraw, MathF.Min(ent.Comp.Stock, solution.AvailableVolume.Float()));
        if (units < 0.5f)
        {
            _popup.PopupEntity(() => Loc.GetString(ent.Comp.Stock < 1f ? "nc-hazard-sample-spent" : "nc-hazard-sample-full"),
                ent, args.User);
            return;
        }

        if (!_solutions.TryAddReagent(soln.Value, ent.Comp.Reagent, FixedPoint2.New(units), out var accepted))
            return;

        ent.Comp.Stock = MathF.Max(0f, ent.Comp.Stock - accepted.Float());
        _popup.PopupEntity(() => Loc.GetString("nc-hazard-sample-done", ("units", accepted.Float())), ent, args.User);
    }

    private void OnExamined(Entity<NCHazardSampleComponent> ent, ref ExaminedEvent args)
    {
        if (!args.IsInDetailsRange)
            return;

        Refill(ent);
        args.PushMarkup(Loc.GetString(ent.Comp.Stock >= 1f ? "nc-hazard-sample-examine" : "nc-hazard-sample-examine-spent"));
    }

    private void Refill(Entity<NCHazardSampleComponent> ent)
    {
        var now = _timing.CurTime;
        var minutes = (float) (now - ent.Comp.LastRefill).TotalMinutes;
        ent.Comp.LastRefill = now;
        if (minutes > 0f)
            ent.Comp.Stock = MathF.Min(ent.Comp.Capacity, ent.Comp.Stock + minutes * ent.Comp.RefillPerMinute);
    }
}
