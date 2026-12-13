// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using System.Linq;
using Content.Server._NC.Skill;
using Content.Server.Power.EntitySystems;
using Content.Shared._NC.Biotechnica;
using Content.Shared._NC.Medical.Pharmacology.Lab;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.Chemistry.Components;
using Content.Shared.Examine;
using Content.Shared.FixedPoint;
using Content.Shared.Popups;
using Content.Shared.Verbs;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._NC.Biotechnica;

/// <summary>
/// Runs the batches of Biotechnica processing machines: inputs come out of the machine's solution, and after the
/// batch time on power the outputs go back into it and the product drops next to the machine.
/// </summary>
public sealed partial class NCBioProcessorSystem : EntitySystem
{
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly IPrototypeManager _prototypes = default!;
    [Dependency] private readonly SharedSolutionContainerSystem _solutions = default!;
    [Dependency] private readonly PowerReceiverSystem _power = default!;
    [Dependency] private readonly SharedAppearanceSystem _appearance = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;
    [Dependency] private readonly NCSkillSystem _skills = default!;

    private static readonly TimeSpan Tick = TimeSpan.FromSeconds(1);
    private TimeSpan _nextTick;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<NCBioProcessorComponent, ExaminedEvent>(OnExamined);
        SubscribeLocalEvent<NCBioProcessorComponent, GetVerbsEvent<AlternativeVerb>>(OnGetVerbs);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        if (_timing.CurTime < _nextTick)
            return;

        _nextTick = _timing.CurTime + Tick;
        var query = EntityQueryEnumerator<NCBioProcessorComponent>();
        while (query.MoveNext(out var uid, out var processor))
        {
            Step((uid, processor), Tick);
        }
    }

    /// <summary>Advances the machine by <paramref name="elapsed"/>; finishes a batch when its time is reached.</summary>
    public void Step(Entity<NCBioProcessorComponent> ent, TimeSpan elapsed)
    {
        var process = _power.IsPowered(ent) && TryGetSolution(ent, out var solution)
            ? FindProcess(ent, solution)
            : null;

        if (process == null)
        {
            SetRunning(ent, null);
            return;
        }

        if (ent.Comp.Running != process.ID)
            SetRunning(ent, process.ID);

        ent.Comp.Progress += elapsed;
        if (ent.Comp.Progress < process.Time)
            return;

        ent.Comp.Progress = TimeSpan.Zero;
        Finish(ent, process);
    }

    private void Finish(Entity<NCBioProcessorComponent> ent, NCBioProcessPrototype process)
    {
        if (!_solutions.TryGetSolution(ent.Owner, ent.Comp.Solution, out var solutionEnt, out _))
            return;

        foreach (var (reagent, amount) in process.Inputs)
        {
            _solutions.RemoveReagent(solutionEnt.Value, reagent, amount);
        }

        foreach (var (reagent, amount) in process.Outputs)
        {
            _solutions.TryAddReagent(solutionEnt.Value, reagent, amount, out _);
        }

        if (process.Product is { } product)
        {
            var coords = Transform(ent).Coordinates;
            for (var i = 0; i < process.ProductCount; i++)
            {
                Spawn(product, coords);
            }
        }
    }

    private NCBioProcessPrototype? FindProcess(Entity<NCBioProcessorComponent> ent, Solution solution)
    {
        if (ent.Comp.Selected is { } selected)
            return _prototypes.TryIndex(selected, out var chosen) && CanRun(chosen, solution) ? chosen : null;

        if (ent.Comp.RequiredSkill != null)
            return null;

        foreach (var id in ent.Comp.Processes)
        {
            if (_prototypes.TryIndex(id, out var process) && CanRun(process, solution))
                return process;
        }

        return null;
    }

    /// <summary>The machine holds every input of the batch and has room for what it gives back.</summary>
    public static bool CanRun(NCBioProcessPrototype process, Solution solution)
    {
        foreach (var (reagent, amount) in process.Inputs)
        {
            if (solution.GetTotalPrototypeQuantity(reagent.Id) < amount)
                return false;
        }

        var added = process.Outputs.Values.Aggregate(FixedPoint2.Zero, (sum, amount) => sum + amount);
        var removed = process.Inputs.Values.Aggregate(FixedPoint2.Zero, (sum, amount) => sum + amount);
        return added - removed <= solution.AvailableVolume;
    }

    private bool TryGetSolution(Entity<NCBioProcessorComponent> ent, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out Solution? solution)
    {
        solution = null;
        return _solutions.TryGetSolution(ent.Owner, ent.Comp.Solution, out _, out solution);
    }

    private void SetRunning(Entity<NCBioProcessorComponent> ent, ProtoId<NCBioProcessPrototype>? process)
    {
        if (ent.Comp.Running == process)
            return;

        ent.Comp.Running = process;
        ent.Comp.Progress = TimeSpan.Zero;
        _appearance.SetData(ent, NCLabMachineVisuals.Working, process != null);
    }

    /// <summary>Picks the batch the machine runs; a machine with a skill needs it from the user.</summary>
    public bool TrySelect(Entity<NCBioProcessorComponent> ent, ProtoId<NCBioProcessPrototype> process, EntityUid user)
    {
        if (!ent.Comp.Processes.Contains(process))
            return false;

        if (ent.Comp.RequiredSkill is { } skill && !_skills.TryUse(skill, ent, user))
            return false;

        ent.Comp.Selected = process;
        SetRunning(ent, null);
        var name = _prototypes.Index(process).Name;
        _popup.PopupEntity(() => Loc.GetString("nc-bio-selected", ("process", Loc.GetString(name))), ent, user);
        return true;
    }

    private void OnGetVerbs(Entity<NCBioProcessorComponent> ent, ref GetVerbsEvent<AlternativeVerb> args)
    {
        if (!args.CanAccess || !args.CanInteract || ent.Comp.Processes.Count < 2 && ent.Comp.RequiredSkill == null)
            return;

        var user = args.User;
        var priority = 0;
        foreach (var id in ent.Comp.Processes)
        {
            if (!_prototypes.TryIndex(id, out var process))
                continue;

            var target = id;
            args.Verbs.Add(new AlternativeVerb
            {
                Text = Loc.GetString(process.Name),
                Category = VerbCategory.SelectType,
                Priority = priority--,
                Disabled = ent.Comp.Selected == id,
                Act = () => TrySelect(ent, target, user),
            });
        }
    }

    private void OnExamined(Entity<NCBioProcessorComponent> ent, ref ExaminedEvent args)
    {
        if (!args.IsInDetailsRange)
            return;

        using (args.PushGroup(nameof(NCBioProcessorComponent)))
        {
            if (ent.Comp.Running is { } running && _prototypes.TryIndex(running, out var process))
            {
                var percent = (int) Math.Clamp(ent.Comp.Progress / process.Time * 100, 0, 100);
                args.PushMarkup(Loc.GetString("nc-bio-examine-running",
                    ("process", Loc.GetString(process.Name)), ("percent", percent)));
                return;
            }

            if (ent.Comp.Selected == null && ent.Comp.RequiredSkill != null)
            {
                args.PushMarkup(Loc.GetString("nc-bio-examine-pick"));
                return;
            }

            var shown = ent.Comp.Selected is { } selected ? new List<ProtoId<NCBioProcessPrototype>> { selected } : ent.Comp.Processes;
            foreach (var id in shown)
            {
                if (!_prototypes.TryIndex(id, out var idle))
                    continue;

                var inputs = string.Join(", ", idle.Inputs.Select(input =>
                    Loc.GetString("nc-bio-examine-input",
                        ("reagent", _prototypes.TryIndex(input.Key, out var reagent) ? reagent.LocalizedName : input.Key.Id),
                        ("amount", input.Value))));
                args.PushMarkup(Loc.GetString("nc-bio-examine-idle", ("process", Loc.GetString(idle.Name)), ("inputs", inputs)));
            }
        }
    }
}
