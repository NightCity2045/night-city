// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Content.Shared._NC.RoundManifest;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._NC.RoundManifest;

/// <summary>Builds the manifest tabs of the round-end window from the server's manifest.</summary>
public static class NCRoundManifestTabs
{
    private static readonly Color Heading = Color.FromHex("#62FFF1");
    private static readonly Color Muted = Color.FromHex("#9A9A9A");
    private static readonly Color Gain = Color.FromHex("#7CE38B");
    private static readonly Color Loss = Color.FromHex("#FF7A7A");

    public static IEnumerable<Control> Build(NCRoundManifestEvent manifest)
    {
        yield return Economy(manifest);
        yield return Streets(manifest);
        yield return Services(manifest);
        yield return Obituary(manifest);
        yield return Personal(manifest.Personal);
    }

    #region Tabs

    private static Control Economy(NCRoundManifestEvent manifest)
    {
        var (tab, body) = Tab("nc-manifest-tab-economy");
        var city = manifest.City;
        Section(body, "nc-manifest-city");
        KeyValues(body,
            ("nc-manifest-money-in-bank", Loc.GetString("nc-manifest-money-change",
                ("start", Money(city.BankStart)), ("end", Money(city.BankEnd)), ("delta", Signed(city.BankEnd - city.BankStart)))),
            ("nc-manifest-salaries", Money(city.Salaries)),
            ("nc-manifest-contracts", Money(city.ContractRewards)),
            ("nc-manifest-fixer-rewards", Money(city.FixerRewards)),
            ("nc-manifest-shops", Money(city.ShopSpending)),
            ("nc-manifest-rent", Money(city.Rent)),
            ("nc-manifest-fees", Money(city.Fees)),
            ("nc-manifest-services", Money(city.ServicePayments)),
            ("nc-manifest-admin", Signed(city.AdminNet)));

        Section(body, "nc-manifest-departments");
        var departments = Table(body, "nc-manifest-col-department", "nc-manifest-col-start", "nc-manifest-col-end",
            "nc-manifest-col-delta", "nc-manifest-col-salaries");
        foreach (var d in manifest.Departments)
        {
            Row(departments, d.Name, Money(d.Start), Money(d.End));
            departments.AddChild(DeltaLabel(d.End - d.Start));
            departments.AddChild(Cell(d.SalariesMissed > 0
                ? Loc.GetString("nc-manifest-salaries-missed", ("paid", Money(d.SalariesPaid)), ("missed", d.SalariesMissed))
                : Money(d.SalariesPaid)));
        }

        Section(body, "nc-manifest-corporations");
        var corporations = Table(body, "nc-manifest-col-corporation", "nc-manifest-col-contracts", "nc-manifest-col-office",
            "nc-manifest-col-hq", "nc-manifest-col-supply", "nc-manifest-col-profit");
        foreach (var c in manifest.Corporations)
        {
            Row(corporations, c.Name, c.Contracts.ToString(), Money(c.OfficeRevenue), Money(c.HqRevenue),
                Loc.GetString("nc-manifest-supply-cell", ("orders", c.SupplyOrders), ("amount", Money(c.SupplySpent))));
            corporations.AddChild(DeltaLabel(c.Profit));
        }

        return tab;
    }

    private static Control Streets(NCRoundManifestEvent manifest)
    {
        var (tab, body) = Tab("nc-manifest-tab-streets");
        Section(body, "nc-manifest-fixers");
        if (manifest.Fixers.Count == 0)
            body.AddChild(MutedLabel("nc-manifest-no-fixer-work"));
        else
        {
            var fixers = Table(body, "nc-manifest-col-fixer", "nc-manifest-col-taken", "nc-manifest-col-done",
                "nc-manifest-col-failed", "nc-manifest-col-paid");
            foreach (var f in manifest.Fixers)
                Row(fixers, f.Name, f.Taken.ToString(), f.Completed.ToString(), f.Failed.ToString(), Money(f.Paid));
        }

        Ranking(body, "nc-manifest-top-earners", manifest.TopEarners, true);
        Ranking(body, "nc-manifest-top-mercenaries", manifest.TopMercenaries, true);
        Ranking(body, "nc-manifest-top-reputation", manifest.TopReputation, false);

        Section(body, "nc-manifest-pawn");
        body.AddChild(new Label
        {
            Text = Loc.GetString("nc-manifest-pawn-value", ("count", manifest.City.PawnSales), ("amount", Money(manifest.City.PawnPaid))),
        });
        return tab;
    }

    private static Control Services(NCRoundManifestEvent manifest)
    {
        var (tab, body) = Tab("nc-manifest-tab-services");
        foreach (var s in manifest.Services)
        {
            body.AddChild(new Label { Text = s.Name, FontColorOverride = Heading, Margin = new Thickness(0, 6, 0, 0) });
            KeyValues(body,
                ("nc-manifest-service-incidents", s.Incidents.ToString()),
                ("nc-manifest-service-calls", Loc.GetString("nc-manifest-service-calls-value",
                    ("calls", s.Calls), ("paid", s.PaidCalls), ("subscribers", s.SubscriberCalls))),
                ("nc-manifest-service-biomonitor", s.Biomonitor.ToString()),
                ("nc-manifest-service-shootings", s.Shootings.ToString()),
                ("nc-manifest-service-arrival", s.Arrivals == 0
                    ? "—"
                    : Loc.GetString("nc-manifest-service-arrival-value", ("average", Duration(s.AverageArrival)), ("count", s.Arrivals))),
                ("nc-manifest-service-late", Loc.GetString("nc-manifest-service-late-value", ("late", s.Late), ("refunded", Money(s.Refunded)))),
                ("nc-manifest-service-revenue", Money(s.Revenue)));
        }

        Section(body, "nc-manifest-police-records");
        body.AddChild(new Label
        {
            Text = Loc.GetString("nc-manifest-police-records-value",
                ("fines", manifest.City.FinesIssued), ("amount", Money(manifest.City.FinesAmount)), ("warrants", manifest.City.Warrants)),
        });
        return tab;
    }

    private static Control Obituary(NCRoundManifestEvent manifest)
    {
        var (tab, body) = Tab("nc-manifest-tab-obituary");
        if (manifest.Obituary.Count == 0)
        {
            body.AddChild(MutedLabel("nc-manifest-no-deaths"));
            return tab;
        }

        foreach (var death in manifest.Obituary)
        {
            body.AddChild(new Label { Text = death.Name, FontColorOverride = Heading, Margin = new Thickness(0, 6, 0, 0) });
            body.AddChild(new Label
            {
                Text = Loc.GetString("nc-manifest-death-details",
                    ("job", death.Job.Length > 0 ? death.Job : "—"), ("location", death.Location),
                    ("time", Duration(death.Time)), ("cause", death.Cause)),
                FontColorOverride = Muted,
            });
        }

        return tab;
    }

    private static Control Personal(NCManifestPersonal? personal)
    {
        var (tab, body) = Tab("nc-manifest-tab-personal");
        if (personal == null)
        {
            body.AddChild(MutedLabel("nc-manifest-no-character"));
            return tab;
        }

        body.AddChild(new Label
        {
            Text = personal.Job.Length > 0 ? $"{personal.Name} — {personal.Job}" : personal.Name,
            FontColorOverride = Heading,
        });
        KeyValues(body,
            ("nc-manifest-personal-balance", Loc.GetString("nc-manifest-money-change",
                ("start", Money(personal.Start)), ("end", Money(personal.End)), ("delta", Signed(personal.End - personal.Start)))),
            ("nc-manifest-personal-earned", Money(personal.Earned)),
            ("nc-manifest-personal-spent", Money(personal.Spent)),
            ("nc-manifest-personal-missions", Loc.GetString("nc-manifest-personal-missions-value",
                ("done", personal.MissionsCompleted), ("failed", personal.MissionsFailed), ("rewards", Money(personal.MissionRewards)))),
            ("nc-manifest-personal-reputation", Signed(personal.ReputationDelta)));
        if (personal.Died)
            body.AddChild(new Label { Text = Loc.GetString("nc-manifest-personal-died"), FontColorOverride = Loss });
        return tab;
    }

    #endregion

    #region Building blocks

    private static (Control Tab, BoxContainer Body) Tab(string title)
    {
        var body = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            SeparationOverride = 4,
            Margin = new Thickness(10),
        };
        var scroll = new ScrollContainer { VerticalExpand = true, HScrollEnabled = false };
        scroll.AddChild(body);
        var tab = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            Name = Loc.GetString(title),
        };
        tab.AddChild(scroll);
        return (tab, body);
    }

    private static void Section(BoxContainer body, string title)
    {
        body.AddChild(new Label
        {
            Text = Loc.GetString(title),
            StyleClasses = { "LabelHeading" },
            Margin = new Thickness(0, 8, 0, 2),
        });
    }

    private static void KeyValues(BoxContainer body, params (string Key, string Value)[] rows)
    {
        var grid = new GridContainer { Columns = 2, HSeparationOverride = 16 };
        foreach (var (key, value) in rows)
        {
            grid.AddChild(new Label { Text = Loc.GetString(key), FontColorOverride = Muted });
            grid.AddChild(new Label { Text = value });
        }

        body.AddChild(grid);
    }

    private static GridContainer Table(BoxContainer body, params string[] headers)
    {
        var grid = new GridContainer { Columns = headers.Length, HSeparationOverride = 14 };
        foreach (var header in headers)
            grid.AddChild(new Label { Text = Loc.GetString(header), StyleClasses = { "LabelKeyText" } });
        body.AddChild(grid);
        return grid;
    }

    private static void Row(GridContainer grid, params string[] cells)
    {
        foreach (var cell in cells)
            grid.AddChild(Cell(cell));
    }

    private static Label Cell(string text) => new() { Text = text };

    private static Label DeltaLabel(long delta) => new()
    {
        Text = Signed(delta),
        FontColorOverride = delta > 0 ? Gain : delta < 0 ? Loss : null,
    };

    private static Label MutedLabel(string text) => new() { Text = Loc.GetString(text), FontColorOverride = Muted };

    private static void Ranking(BoxContainer body, string title, List<NCManifestRanking> ranking, bool money)
    {
        Section(body, title);
        if (ranking.Count == 0)
        {
            body.AddChild(new Label { Text = "—", FontColorOverride = Muted });
            return;
        }

        for (var i = 0; i < ranking.Count; i++)
        {
            body.AddChild(new Label
            {
                Text = $"{i + 1}. {ranking[i].Name}: {(money ? Money(ranking[i].Value) : Signed(ranking[i].Value))}",
            });
        }
    }

    private static string Money(long amount) => $"{amount:N0} €$";

    private static string Signed(long amount) => amount >= 0 ? $"+{amount:N0}" : $"{amount:N0}";

    private static string Duration(TimeSpan time) => $"{(int) time.TotalMinutes}:{time.Seconds:00}";

    #endregion
}
