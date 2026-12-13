// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Content.Client.Guidebook.Richtext;
using Content.Shared._NC.Bank.Loans;
using Content.Shared._NC.Dispatch;
using Content.Shared._NC.Licenses;
using Content.Shared._NC.Shops;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Prototypes;

namespace Content.Client._NC.Guidebook;

/// <summary>
/// Base for guide tables built from live prototype data, so guide pages never go stale when balance changes.
/// </summary>
public abstract partial class NCGuideTable : BoxContainer, IDocumentTag
{
    [Dependency] private IPrototypeManager _prototypes = default!;

    protected IPrototypeManager Prototypes => _prototypes;

    protected NCGuideTable()
    {
        IoCManager.InjectDependencies(this);
        Orientation = LayoutOrientation.Vertical;
        HorizontalExpand = true;
        Margin = new Thickness(0, 0, 0, 15);
    }

    public bool TryParseTag(Dictionary<string, string> args, [NotNullWhen(true)] out Control? control)
    {
        control = null;
        if (!TryBuild(args))
            return false;
        control = this;
        return true;
    }

    protected abstract bool TryBuild(Dictionary<string, string> args);

    /// <summary>Adds a grid whose first row is the localized header.</summary>
    protected void AddGrid(IReadOnlyList<string> header, IEnumerable<IReadOnlyList<string>> rows)
    {
        var grid = new GridContainer
        {
            Columns = header.Count,
            HorizontalExpand = true,
            HSeparationOverride = 16,
            VSeparationOverride = 2,
        };
        foreach (var cell in header)
            grid.AddChild(new Label { Text = cell, FontColorOverride = Color.FromHex("#58e6d9") });
        foreach (var row in rows)
        {
            foreach (var cell in row)
                grid.AddChild(new Label { Text = cell, ClipText = false });
        }
        AddChild(grid);
    }

    protected void AddLine(string text)
    {
        AddChild(new Label { Text = text });
    }

    protected static string Money(long amount) => Loc.GetString("nc-guide-table-money", ("amount", amount));

    protected static string Hours(TimeSpan time) =>
        Loc.GetString("nc-guide-table-hours", ("hours", Math.Round(time.TotalHours, 1)));

    protected static string Minutes(TimeSpan time) =>
        Loc.GetString("nc-guide-table-minutes", ("minutes", Math.Round(time.TotalMinutes, 1)));

    protected static string Percent(double share) =>
        Loc.GetString("nc-guide-table-percent", ("percent", Math.Round(share * 100)));
}

/// <summary>City Hall licences: price, term and the fine for going without.</summary>
public sealed class NCGuideLicenseTable : NCGuideTable
{
    protected override bool TryBuild(Dictionary<string, string> args)
    {
        var rows = Prototypes.EnumeratePrototypes<NCLicensePrototype>()
            .OrderBy(license => license.Priority)
            .ThenBy(license => license.ID, StringComparer.Ordinal)
            .Select(license => (IReadOnlyList<string>)
            [
                Loc.GetString(license.Name),
                Money(license.Price),
                license.Duration is { } duration
                    ? Hours(duration)
                    : Loc.GetString("nc-guide-table-forever"),
                Money(license.Fine),
            ]);
        AddGrid(
        [
            Loc.GetString("nc-guide-table-license"),
            Loc.GetString("nc-guide-table-price"),
            Loc.GetString("nc-guide-table-term"),
            Loc.GetString("nc-guide-table-fine"),
        ], rows);
        return true;
    }
}

/// <summary>Trauma Team plans: price, response time, term and the autodoc share the plan pays.</summary>
public sealed class NCGuideTraumaPlans : NCGuideTable
{
    protected override bool TryBuild(Dictionary<string, string> args)
    {
        var rows = Prototypes.EnumeratePrototypes<NCTraumaPlanPrototype>()
            .OrderBy(plan => plan.Rank)
            .Select(plan => (IReadOnlyList<string>)
            [
                Loc.GetString(plan.Name),
                Money(plan.Price),
                Minutes(plan.ResponseTime),
                Hours(plan.Duration),
                Percent(plan.AutodocCoverage),
            ]);
        AddGrid(
        [
            Loc.GetString("nc-guide-table-plan"),
            Loc.GetString("nc-guide-table-price"),
            Loc.GetString("nc-guide-table-response"),
            Loc.GetString("nc-guide-table-term"),
            Loc.GetString("nc-guide-table-autodoc"),
        ], rows);
        return true;
    }
}

/// <summary>The bank's loan terms. <c>Id</c> picks the terms prototype; the default terms are used otherwise.</summary>
public sealed class NCGuideLoanTerms : NCGuideTable
{
    protected override bool TryBuild(Dictionary<string, string> args)
    {
        var id = args.GetValueOrDefault("Id", NCLoanTermsPrototype.DefaultId);
        if (!Prototypes.TryIndex<NCLoanTermsPrototype>(id, out var terms))
            return false;

        AddLine(Loc.GetString("nc-guide-table-loan-limit", ("max", terms.MaximumLimit), ("min", terms.MinimumLoan)));
        AddLine(Loc.GetString("nc-guide-table-loan-rate", ("worst", terms.WorstRate), ("best", terms.BestRate)));
        AddLine(Loc.GetString("nc-guide-table-loan-term", ("term", Minutes(terms.Term))));
        AddLine(Loc.GetString("nc-guide-table-loan-salary", ("share", Percent(terms.SalaryShare))));
        AddLine(Loc.GetString("nc-guide-table-loan-cap", ("factor", terms.MaximumOwedFactor)));
        AddLine(Loc.GetString("nc-guide-table-loan-score",
            ("start", terms.StartingScore),
            ("ontime", terms.ScoreRepaidOnTime),
            ("late", terms.ScoreRepaidLate),
            ("overdue", terms.ScoreOverdue),
            ("still", terms.ScoreStillOverdue),
            ("salary", terms.ScoreSalary)));
        return true;
    }
}

/// <summary>A shop catalog by category: item and price. <c>Catalog</c> names the <c>ncShopCatalog</c> prototype.</summary>
public sealed class NCGuideShopCatalog : NCGuideTable
{
    protected override bool TryBuild(Dictionary<string, string> args)
    {
        if (!args.TryGetValue("Catalog", out var id) ||
            !Prototypes.TryIndex<NCShopCatalogPrototype>(id, out var catalog))
        {
            return false;
        }

        var rows = catalog.Entries
            .Where(entry => Prototypes.HasIndex(entry.Item))
            .Select(entry => (Entry: entry,
                Category: Prototypes.TryIndex(entry.Category, out var category) ? category : null))
            .OrderBy(pair => pair.Category?.Priority ?? int.MaxValue)
            .ThenBy(pair => pair.Entry.Price)
            .Select(pair => (IReadOnlyList<string>)
            [
                pair.Category is { } category ? Loc.GetString(category.Name) : string.Empty,
                Prototypes.Index(pair.Entry.Item).Name,
                Money(pair.Entry.Price),
            ]);
        AddGrid(
        [
            Loc.GetString("nc-guide-table-category"),
            Loc.GetString("nc-guide-table-item"),
            Loc.GetString("nc-guide-table-price"),
        ], rows);
        return true;
    }
}
