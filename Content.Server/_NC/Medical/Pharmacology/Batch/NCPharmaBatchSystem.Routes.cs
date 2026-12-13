// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Linq;
using Content.Server._NC.Persistence.RoundSnapshot;
using Content.Shared._NC.Medical.Pharmacology;
using Content.Shared._NC.Medical.Pharmacology.Batch;
using Content.Shared._NC.Medical.Pharmacology.Lab;
using Content.Shared.Chemistry.Reaction;
using Content.Shared.Chemistry.Reagent;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Server._NC.Medical.Pharmacology.Batch;

/// <summary>
/// What the laboratory knows of the hand-made routes (routes.yml). A route is secret: its steps are learned by brewing
/// them (the first brew of a step is written in the journal), and a drug's analyses give hints, the names of its
/// intermediates from a chemical analysis and the temperature of its last step from a study in tissue. The research
/// console shows the route of a formula as far as it is known. Knowledge is the whole city's and survives restarts.
/// </summary>
public sealed partial class NCPharmaBatchSystem
{
    public const string RoutesSectionType = "pharma-routes";

    /// <summary>Reactions of a route step are named after what they make: NCPharmaMake + the reagent.</summary>
    private const string RouteStepPrefix = "NCPharmaMake";

    /// <summary>The reagent group of everything a route makes; the guidebook does not list it.</summary>
    public const string RouteReagentGroup = "NCPharma";

    private readonly Dictionary<string, NCPharmaRouteLevel> _routes = new();

    /// <summary>Route step reactions by id, and the reagent each makes.</summary>
    private readonly Dictionary<string, string> _routeSteps = new();

    /// <summary>The step that makes each route reagent.</summary>
    private readonly Dictionary<string, ReactionPrototype> _routeMakers = new();

    private void InitializeRoutes()
    {
        SubscribeLocalEvent<NCReactionOccurredEvent>(OnReactionOccurred);
        _prototypes.PrototypesReloaded += OnRoutePrototypesReloaded;
        BuildRoutes();
    }

    private void ShutdownRoutes()
    {
        _prototypes.PrototypesReloaded -= OnRoutePrototypesReloaded;
    }

    private void OnRoutePrototypesReloaded(PrototypesReloadedEventArgs args)
    {
        if (args.WasModified<ReactionPrototype>() || args.WasModified<ReagentPrototype>())
            BuildRoutes();
    }

    private void BuildRoutes()
    {
        _routeSteps.Clear();
        _routeMakers.Clear();
        foreach (var reaction in _prototypes.EnumeratePrototypes<ReactionPrototype>())
        {
            if (!reaction.ID.StartsWith(RouteStepPrefix, StringComparison.Ordinal))
                continue;

            var made = "NCPharma" + reaction.ID[RouteStepPrefix.Length..];
            if (!reaction.Products.ContainsKey(made))
                continue;

            _routeSteps[reaction.ID] = made;
            _routeMakers[made] = reaction;
        }
    }

    /// <summary>The crude a drug's route ends in: what the extractor reads for its raw material.</summary>
    public string? CrudeOf(ProtoId<NCDrugProfilePrototype> compound)
    {
        return _prototypes.TryIndex(compound, out var drug) &&
               drug.Feedstock is { } feedstockId &&
               _prototypes.TryIndex(feedstockId, out var feedstock)
            ? feedstock.Broth.Id
            : null;
    }

    /// <summary>Every reagent a drug's route makes on the way, the crude first, each once.</summary>
    public List<string> RouteOf(ProtoId<NCDrugProfilePrototype> compound)
    {
        var result = new List<string>();
        if (CrudeOf(compound) is { } crude)
            CollectRoute(crude, result);
        return result;
    }

    private void CollectRoute(string reagent, List<string> into)
    {
        if (into.Contains(reagent) || !_routeMakers.TryGetValue(reagent, out var step))
            return;

        into.Add(reagent);
        foreach (var input in step.Reactants.Keys)
            CollectRoute(input.Id, into);
    }

    public NCPharmaRouteLevel GetRouteLevel(string reagent) => _routes.GetValueOrDefault(reagent);

    /// <summary>What the laboratory knows of every route reagent, for the research console.</summary>
    public NCPharmaRouteKnowledge[] BuildRouteKnowledge()
    {
        return _routes
            .Where(entry => entry.Value != NCPharmaRouteLevel.Unknown)
            .OrderBy(entry => entry.Key, StringComparer.Ordinal)
            .Select(entry => new NCPharmaRouteKnowledge(entry.Key, entry.Value))
            .ToArray();
    }

    /// <summary>Raises what is known of a reagent; knowledge never goes down.</summary>
    private bool Learn(string reagent, NCPharmaRouteLevel level)
    {
        if (GetRouteLevel(reagent) >= level)
            return false;

        _routes[reagent] = level;
        return true;
    }

    /// <summary>
    /// An analysis of a drug hints at its route: a chemical analysis names the intermediates it is made of, a study in
    /// tissue shows the temperature of the last step.
    /// </summary>
    private void LearnRouteFromAnalysis(ProtoId<NCDrugProfilePrototype> compound, NCAnalysisTier performed)
    {
        var route = RouteOf(compound);
        if (route.Count == 0)
            return;

        if ((performed & NCAnalysisTier.Chemical) != 0)
        {
            foreach (var reagent in route)
                Learn(reagent, NCPharmaRouteLevel.Named);
        }

        if ((performed & (NCAnalysisTier.InVitro | NCAnalysisTier.InVivo)) != 0)
            Learn(route[0], NCPharmaRouteLevel.Window);
    }

    /// <summary>The first time a route step is brewed anywhere in the city, the laboratory writes it down.</summary>
    private void OnReactionOccurred(ref NCReactionOccurredEvent args)
    {
        if (!_routeSteps.TryGetValue(args.Reaction.ID, out var made) || !Learn(made, NCPharmaRouteLevel.Brewed))
            return;

        AddJournal(NCPharmaJournalKind.RouteBrewed, FormulaOfRouteReagent(made) ?? string.Empty, string.Empty,
            Brewer(args.Solution.Owner), made);
    }

    /// <summary>The formula whose notebook a route step belongs to: the first one whose drug's route uses it.</summary>
    private string? FormulaOfRouteReagent(string reagent)
    {
        foreach (var formula in AllFormulas.OrderBy(formula => formula.ID, StringComparer.Ordinal))
        {
            if (RouteOf(formula.Compound).Contains(reagent))
                return formula.ID;
        }

        return null;
    }

    /// <summary>Who holds the beaker a step was brewed in, as far as the journal can tell.</summary>
    private string Brewer(EntityUid solution)
    {
        var holder = solution;
        for (var depth = 0; depth < 3 && holder.IsValid(); depth++)
        {
            if (HasComp<ActorComponent>(holder))
                return Name(holder);
            holder = Transform(holder).ParentUid;
        }

        return "-";
    }

    private void CaptureRoutes(NCRoundSnapshotCaptureEvent args)
    {
        var records = _routes
            .Where(entry => entry.Value != NCPharmaRouteLevel.Unknown)
            .OrderBy(entry => entry.Key, StringComparer.Ordinal)
            .Select(entry => new NCPharmaRouteSnapshot { Reagent = entry.Key, Level = (byte) entry.Value })
            .ToArray();
        AddSimpleSection(args, RoutesSectionType, records);
    }

    private void RestoreRoutes(Guid snapshotId)
    {
        foreach (var record in ReadSimpleSection<NCPharmaRouteSnapshot>(snapshotId, RoutesSectionType))
        {
            if (!_prototypes.HasIndex<ReagentPrototype>(record.Reagent) ||
                record.Level > (byte) NCPharmaRouteLevel.Brewed)
            {
                continue;
            }

            _routes[record.Reagent] = (NCPharmaRouteLevel) record.Level;
        }
    }
}

public sealed class NCPharmaRouteSnapshot
{
    public string Reagent { get; set; } = string.Empty;
    public byte Level { get; set; }
}
