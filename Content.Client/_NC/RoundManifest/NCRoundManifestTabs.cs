// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using System.Linq;
using System.Numerics;
using Content.Shared._NC.RoundManifest;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Roles;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Prototypes;

namespace Content.Client._NC.RoundManifest;

/// <summary>
/// Builds the Night City part of the round-end window: a summary card in the round information tab and styled
/// tabs (cards, stat tiles and tables) for the full manifest. Every row is a fixed-width horizontal box, so long
/// values clip instead of running into the next block.
/// </summary>
public sealed class NCRoundManifestTabs(IPrototypeManager prototypes)
{
    private static readonly Color CardBackground = Color.FromHex("#141820");
    private static readonly Color CardBorder = Color.FromHex("#2C3442");
    private static readonly Color TileBackground = Color.FromHex("#1C222D");
    private static readonly Color HeaderBackground = Color.FromHex("#232A37");
    private static readonly Color RowBackground = Color.FromHex("#181D26");
    private static readonly Color Text = Color.FromHex("#DCE3EA");
    private static readonly Color Muted = Color.FromHex("#8A93A0");
    private static readonly Color Gain = Color.FromHex("#6EE7A0");
    private static readonly Color Loss = Color.FromHex("#FF7A7A");
    private static readonly Color Cyan = Color.FromHex("#62FFF1");
    private static readonly Color Amber = Color.FromHex("#FFCF66");
    private static readonly Color Red = Color.FromHex("#FF5A72");
    private static readonly Color Blue = Color.FromHex("#6E9BFF");
    private static readonly Color Grey = Color.FromHex("#9AA3B0");

    #region Summary card

    /// <summary>The short summary shown in the round information tab.</summary>
    public Control Summary(NCRoundManifestEvent manifest)
    {
        var city = manifest.City;
        var (card, body) = Card("nc-manifest-summary-title", Cyan);
        card.Margin = new Thickness(0, 12, 0, 0);

        body.AddChild(TileRow(
            Tile("nc-manifest-money-in-bank", Money(city.BankEnd), Delta(city.BankEnd - city.BankStart)),
            Tile("nc-manifest-salaries", Money(city.Salaries)),
            Tile("nc-manifest-contracts", Money(city.ContractRewards))));
        body.AddChild(TileRow(
            Tile("nc-manifest-fixer-rewards", Money(city.FixerRewards)),
            Tile("nc-manifest-fees", Money(city.Fees)),
            Tile("nc-manifest-summary-deaths", manifest.Obituary.Count.ToString())));

        foreach (var corporation in manifest.Corporations)
        {
            body.AddChild(KeyValue(Loc.GetString(corporation.Name),
                Loc.GetString("nc-manifest-summary-corporation", ("contracts", corporation.Contracts)),
                Signed(corporation.Profit) + " €$", ColorOf(corporation.Profit)));
        }

        if (manifest.TopEarners.FirstOrDefault() is { } richest)
            body.AddChild(KeyValue(Loc.GetString("nc-manifest-summary-richest"), richest.Name, "+" + Money(richest.Value), Gain));
        if (manifest.TopMercenaries.FirstOrDefault() is { } mercenary)
            body.AddChild(KeyValue(Loc.GetString("nc-manifest-summary-mercenary"), mercenary.Name, Money(mercenary.Value), Amber));

        body.AddChild(new Label
        {
            Text = Loc.GetString("nc-manifest-summary-hint"),
            FontColorOverride = Muted,
            StyleClasses = { "LabelSubText" },
            Margin = new Thickness(0, 6, 0, 0),
        });
        return card;
    }

    #endregion

    public IEnumerable<Control> Build(NCRoundManifestEvent manifest)
    {
        yield return Economy(manifest);
        yield return Streets(manifest);
        yield return Services(manifest);
        yield return Obituary(manifest);
        yield return Personal(manifest.Personal);
    }

    #region Tabs

    private Control Economy(NCRoundManifestEvent manifest)
    {
        var (tab, page) = Tab("nc-manifest-tab-economy");
        var city = manifest.City;

        var (cityCard, cityBody) = Card("nc-manifest-city", Cyan);
        cityBody.AddChild(TileRow(
            Tile("nc-manifest-money-in-bank", Money(city.BankEnd), Delta(city.BankEnd - city.BankStart)),
            Tile("nc-manifest-salaries", Money(city.Salaries)),
            Tile("nc-manifest-contracts", Money(city.ContractRewards))));
        cityBody.AddChild(TileRow(
            Tile("nc-manifest-fixer-rewards", Money(city.FixerRewards)),
            Tile("nc-manifest-shops", Money(city.ShopSpending)),
            Tile("nc-manifest-rent", Money(city.Rent))));
        cityBody.AddChild(TileRow(
            Tile("nc-manifest-fees", Money(city.Fees)),
            Tile("nc-manifest-services", Money(city.ServicePayments)),
            Tile("nc-manifest-admin", Signed(city.AdminNet) + " €$")));
        page.AddChild(cityCard);

        var (departmentsCard, departmentsBody) = Card("nc-manifest-departments", Blue);
        var departments = new Table(departmentsBody,
            ("nc-manifest-col-department", 0, false), ("nc-manifest-col-start", 105, true), ("nc-manifest-col-end", 105, true),
            ("nc-manifest-col-delta", 85, true), ("nc-manifest-col-salaries", 105, true));
        foreach (var d in manifest.Departments)
        {
            departments.Row(
                (Loc.GetString(d.Name), null), (Money(d.Start), null), (Money(d.End), null),
                (Signed(d.End - d.Start), ColorOf(d.End - d.Start)),
                (d.SalariesMissed > 0
                    ? Loc.GetString("nc-manifest-salaries-missed", ("paid", Money(d.SalariesPaid)), ("missed", d.SalariesMissed))
                    : Money(d.SalariesPaid), d.SalariesMissed > 0 ? Loss : null));
        }

        page.AddChild(departmentsCard);

        var (corporationsCard, corporationsBody) = Card("nc-manifest-corporations", Red);
        var corporations = new Table(corporationsBody,
            ("nc-manifest-col-corporation", 0, false), ("nc-manifest-col-contracts", 70, true), ("nc-manifest-col-office", 90, true),
            ("nc-manifest-col-hq", 90, true), ("nc-manifest-col-supply", 95, true), ("nc-manifest-col-profit", 85, true));
        foreach (var c in manifest.Corporations)
        {
            corporations.Row(
                (Loc.GetString(c.Name), null), (c.Contracts.ToString(), null), (Money(c.OfficeRevenue), null),
                (Money(c.HqRevenue), null), (Loc.GetString("nc-manifest-supply-cell", ("orders", c.SupplyOrders), ("amount", Money(c.SupplySpent))), null),
                (Signed(c.Profit), ColorOf(c.Profit)));
        }

        page.AddChild(corporationsCard);
        return tab;
    }

    private Control Streets(NCRoundManifestEvent manifest)
    {
        var (tab, page) = Tab("nc-manifest-tab-streets");

        var (fixersCard, fixersBody) = Card("nc-manifest-fixers", Amber);
        if (manifest.Fixers.Count == 0)
            fixersBody.AddChild(MutedLine("nc-manifest-no-fixer-work"));
        else
        {
            var fixers = new Table(fixersBody,
                ("nc-manifest-col-fixer", 0, false), ("nc-manifest-col-taken", 70, true), ("nc-manifest-col-done", 85, true),
                ("nc-manifest-col-failed", 85, true), ("nc-manifest-col-paid", 100, true));
            foreach (var f in manifest.Fixers)
            {
                fixers.Row((Loc.GetString(f.Name), null), (f.Taken.ToString(), null), (f.Completed.ToString(), Gain),
                    (f.Failed.ToString(), f.Failed > 0 ? Loss : null), (Money(f.Paid), null));
            }
        }

        page.AddChild(fixersCard);

        var columns = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Horizontal, SeparationOverride = 8 };
        columns.AddChild(RankingCard("nc-manifest-top-earners", manifest.TopEarners, true, Gain));
        columns.AddChild(RankingCard("nc-manifest-top-mercenaries", manifest.TopMercenaries, true, Amber));
        columns.AddChild(RankingCard("nc-manifest-top-reputation", manifest.TopReputation, false, Cyan));
        page.AddChild(columns);

        var (pawnCard, pawnBody) = Card("nc-manifest-pawn", Grey);
        pawnBody.AddChild(TileRow(
            Tile("nc-manifest-pawn-sales", manifest.City.PawnSales.ToString()),
            Tile("nc-manifest-pawn-paid", Money(manifest.City.PawnPaid))));
        page.AddChild(pawnCard);
        return tab;
    }

    private Control Services(NCRoundManifestEvent manifest)
    {
        var (tab, page) = Tab("nc-manifest-tab-services");
        foreach (var s in manifest.Services)
        {
            var accent = s.Name.Contains("ncpd") ? Blue : Red;
            var (card, body) = Card(Loc.GetString(s.Name), accent, localized: false);
            body.AddChild(TileRow(
                Tile("nc-manifest-service-incidents", s.Incidents.ToString()),
                Tile("nc-manifest-service-shootings", s.Shootings.ToString()),
                Tile("nc-manifest-service-biomonitor", s.Biomonitor.ToString())));
            body.AddChild(TileRow(
                Tile("nc-manifest-service-calls", Loc.GetString("nc-manifest-service-calls-short",
                    ("calls", s.Calls), ("paid", s.PaidCalls), ("subscribers", s.SubscriberCalls))),
                Tile("nc-manifest-service-arrival", s.Arrivals == 0 ? "—" : Duration(s.AverageArrival),
                    s.Arrivals == 0 ? null : Loc.GetString("nc-manifest-service-arrivals", ("count", s.Arrivals))),
                Tile("nc-manifest-service-late", s.Late.ToString(),
                    s.Refunded > 0 ? Loc.GetString("nc-manifest-service-refunded", ("amount", Money(s.Refunded))) : null)));
            body.AddChild(TileRow(Tile("nc-manifest-service-revenue", Money(s.Revenue))));
            page.AddChild(card);
        }

        var (recordsCard, recordsBody) = Card("nc-manifest-police-records", Blue);
        recordsBody.AddChild(TileRow(
            Tile("nc-manifest-police-fines", manifest.City.FinesIssued.ToString()),
            Tile("nc-manifest-police-fines-amount", Money(manifest.City.FinesAmount)),
            Tile("nc-manifest-police-warrants", manifest.City.Warrants.ToString())));
        page.AddChild(recordsCard);
        return tab;
    }

    private Control Obituary(NCRoundManifestEvent manifest)
    {
        var (tab, page) = Tab("nc-manifest-tab-obituary");
        var (card, body) = Card("nc-manifest-tab-obituary", Grey);
        if (manifest.Obituary.Count == 0)
            body.AddChild(MutedLine("nc-manifest-no-deaths"));

        var first = true;
        foreach (var death in manifest.Obituary)
        {
            if (!first)
                body.AddChild(Divider());
            first = false;

            var header = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Horizontal };
            header.AddChild(new Label { Text = "✝ " + death.Name, FontColorOverride = Text, HorizontalExpand = true, ClipText = true });
            header.AddChild(new Label { Text = Duration(death.Time), FontColorOverride = Muted });
            body.AddChild(header);
            body.AddChild(new Label
            {
                Text = Loc.GetString("nc-manifest-death-details",
                    ("job", JobName(death.Job)),
                    ("location", death.Location.Length > 0 ? death.Location : Loc.GetString("nc-dispatch-location-unknown")),
                    ("cause", CauseName(death.Cause))),
                FontColorOverride = Muted,
                ClipText = true,
            });
        }

        page.AddChild(card);
        return tab;
    }

    private Control Personal(NCManifestPersonal? personal)
    {
        var (tab, page) = Tab("nc-manifest-tab-personal");
        if (personal == null)
        {
            var (emptyCard, emptyBody) = Card("nc-manifest-tab-personal", Cyan);
            emptyBody.AddChild(MutedLine("nc-manifest-no-character"));
            page.AddChild(emptyCard);
            return tab;
        }

        var title = personal.Job.Length > 0 ? $"{personal.Name} — {JobName(personal.Job)}" : personal.Name;
        var (card, body) = Card(title, Cyan, localized: false);
        body.AddChild(TileRow(
            Tile("nc-manifest-personal-balance", Money(personal.End), Delta(personal.End - personal.Start)),
            Tile("nc-manifest-personal-earned", Money(personal.Earned), color: Gain),
            Tile("nc-manifest-personal-spent", Money(personal.Spent), color: Loss)));
        body.AddChild(TileRow(
            Tile("nc-manifest-personal-missions", Loc.GetString("nc-manifest-personal-missions-short",
                ("done", personal.MissionsCompleted), ("failed", personal.MissionsFailed))),
            Tile("nc-manifest-personal-rewards", Money(personal.MissionRewards)),
            Tile("nc-manifest-personal-reputation", Signed(personal.ReputationDelta), color: ColorOf(personal.ReputationDelta))));
        if (personal.Died)
        {
            body.AddChild(new Label
            {
                Text = Loc.GetString("nc-manifest-personal-died"),
                FontColorOverride = Loss,
                Margin = new Thickness(0, 4, 0, 0),
            });
        }

        page.AddChild(card);
        return tab;
    }

    #endregion

    #region Building blocks

    private static (Control Tab, BoxContainer Page) Tab(string title)
    {
        var page = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            SeparationOverride = 10,
            Margin = new Thickness(8),
        };
        var scroll = new ScrollContainer { VerticalExpand = true, HScrollEnabled = false };
        scroll.AddChild(page);
        var tab = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Vertical, Name = Loc.GetString(title) };
        tab.AddChild(scroll);
        return (tab, page);
    }

    private static (PanelContainer Card, BoxContainer Body) Card(string title, Color accent, bool localized = true)
    {
        var card = new PanelContainer
        {
            PanelOverride = new StyleBoxFlat
            {
                BackgroundColor = CardBackground,
                BorderColor = CardBorder,
                BorderThickness = new Thickness(1),
            },
        };
        var column = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Vertical };
        card.AddChild(column);

        var header = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            SeparationOverride = 8,
            Margin = new Thickness(0, 0, 0, 2),
        };
        header.AddChild(new PanelContainer
        {
            MinSize = new Vector2(4, 0),
            PanelOverride = new StyleBoxFlat { BackgroundColor = accent },
        });
        header.AddChild(new Label
        {
            Text = (localized ? Loc.GetString(title) : title).ToUpperInvariant(),
            FontColorOverride = accent,
            StyleClasses = { "LabelKeyText" },
            Margin = new Thickness(0, 6, 0, 6),
        });
        column.AddChild(header);
        column.AddChild(new PanelContainer
        {
            MinSize = new Vector2(0, 1),
            PanelOverride = new StyleBoxFlat { BackgroundColor = CardBorder },
        });

        var body = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            SeparationOverride = 6,
            Margin = new Thickness(10, 8, 10, 10),
        };
        column.AddChild(body);
        return (card, body);
    }

    private static BoxContainer TileRow(params Control[] tiles)
    {
        var row = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Horizontal, SeparationOverride = 6 };
        foreach (var tile in tiles)
            row.AddChild(tile);
        return row;
    }

    /// <summary>A stat tile: a muted caption over the value, with an optional coloured note under it.</summary>
    private static Control Tile(string caption, string value, string? note = null, Color? noteColor = null, Color? color = null)
    {
        var tile = new PanelContainer
        {
            HorizontalExpand = true,
            PanelOverride = new StyleBoxFlat { BackgroundColor = TileBackground },
        };
        var column = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            Margin = new Thickness(8, 5, 8, 6),
        };
        column.AddChild(new Label
        {
            Text = Loc.GetString(caption),
            FontColorOverride = Muted,
            StyleClasses = { "LabelSubText" },
            ClipText = true,
        });
        column.AddChild(new Label
        {
            Text = value,
            FontColorOverride = color ?? Text,
            StyleClasses = { "LabelBig" },
            ClipText = true,
        });
        if (note != null)
        {
            column.AddChild(new Label
            {
                Text = note,
                FontColorOverride = noteColor ?? Muted,
                StyleClasses = { "LabelSubText" },
                ClipText = true,
            });
        }

        tile.AddChild(column);
        return tile;
    }

    private static Control Tile(string caption, string value, (string Text, Color Color) delta)
    {
        return Tile(caption, value, delta.Text, delta.Color);
    }

    private static Control KeyValue(string key, string value, string? right = null, Color? rightColor = null)
    {
        var row = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Horizontal, SeparationOverride = 8 };
        row.AddChild(new Label { Text = key, FontColorOverride = Muted, MinWidth = 170, SetWidth = 170, ClipText = true });
        row.AddChild(new Label { Text = value, FontColorOverride = Text, HorizontalExpand = true, ClipText = true });
        if (right != null)
            row.AddChild(new Label { Text = right, FontColorOverride = rightColor ?? Text });
        return row;
    }

    private static Control Divider() => new PanelContainer
    {
        MinSize = new Vector2(0, 1),
        Margin = new Thickness(0, 2),
        PanelOverride = new StyleBoxFlat { BackgroundColor = CardBorder },
    };

    private static Label MutedLine(string text) => new() { Text = Loc.GetString(text), FontColorOverride = Muted };

    private static Control RankingCard(string title, List<NCManifestRanking> ranking, bool money, Color accent)
    {
        var (card, body) = Card(title, accent);
        card.HorizontalExpand = true;
        if (ranking.Count == 0)
            body.AddChild(new Label { Text = "—", FontColorOverride = Muted });

        for (var i = 0; i < ranking.Count; i++)
        {
            var row = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Horizontal, SeparationOverride = 6 };
            row.AddChild(new Label { Text = $"{i + 1}.", FontColorOverride = i == 0 ? accent : Muted, MinWidth = 18 });
            row.AddChild(new Label { Text = ranking[i].Name, FontColorOverride = Text, HorizontalExpand = true, ClipText = true });
            row.AddChild(new Label
            {
                Text = money ? Money(ranking[i].Value) : Signed(ranking[i].Value),
                FontColorOverride = accent,
            });
            body.AddChild(row);
        }

        return card;
    }

    /// <summary>A table of fixed-width columns; a width of 0 makes the column take the remaining space.</summary>
    private sealed class Table
    {
        private readonly BoxContainer _body;
        private readonly (string Header, int Width, bool Right)[] _columns;
        private int _rows;

        public Table(BoxContainer parent, params (string Header, int Width, bool Right)[] columns)
        {
            _columns = columns;
            _body = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Vertical };
            parent.AddChild(_body);
            _body.AddChild(Line(columns.Select(c => (Loc.GetString(c.Header), (Color?) Muted)).ToArray(), HeaderBackground));
        }

        public void Row(params (string Text, Color? Color)[] cells)
        {
            _body.AddChild(Line(cells, _rows++ % 2 == 0 ? RowBackground : CardBackground));
        }

        private PanelContainer Line((string Text, Color? Color)[] cells, Color background)
        {
            var panel = new PanelContainer { PanelOverride = new StyleBoxFlat { BackgroundColor = background } };
            var row = new BoxContainer
            {
                Orientation = BoxContainer.LayoutOrientation.Horizontal,
                SeparationOverride = 8,
                Margin = new Thickness(6, 3),
            };
            for (var i = 0; i < _columns.Length && i < cells.Length; i++)
            {
                var (_, width, right) = _columns[i];
                var label = new Label
                {
                    Text = cells[i].Text,
                    FontColorOverride = cells[i].Color ?? Text,
                    ClipText = true,
                    Align = right ? Label.AlignMode.Right : Label.AlignMode.Left,
                };
                if (width > 0)
                {
                    label.MinWidth = width;
                    label.SetWidth = width;
                }
                else
                {
                    label.HorizontalExpand = true;
                    label.MinWidth = 110;
                }

                row.AddChild(label);
            }

            panel.AddChild(row);
            return panel;
        }
    }

    private string JobName(string job)
    {
        return prototypes.TryIndex<JobPrototype>(job, out var prototype) ? prototype.LocalizedName : "—";
    }

    private string CauseName(string cause)
    {
        return prototypes.TryIndex<DamageTypePrototype>(cause, out var type)
            ? type.LocalizedName
            : Loc.GetString("nc-manifest-cause-unknown");
    }

    private static Color? ColorOf(long value) => value > 0 ? Gain : value < 0 ? Loss : null;

    private static (string Text, Color Color) Delta(long delta) => (Signed(delta) + " €$", ColorOf(delta) ?? Muted);

    private static string Money(long amount) => $"{amount:N0} €$";

    private static string Signed(long amount) => amount >= 0 ? $"+{amount:N0}" : $"{amount:N0}";

    private static string Duration(TimeSpan time) => $"{(int) time.TotalMinutes}:{time.Seconds:00}";

    #endregion
}
