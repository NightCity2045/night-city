// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using System.Linq;
using System.Text;
using Content.Server.Discord;
using Content.Shared._NC.RoundManifest;
using Content.Shared.CCVar;

namespace Content.Server._NC.RoundManifest;

/// <summary>Posts the manifest to a Discord channel as embeds. Personal summaries are never posted.</summary>
public sealed partial class NCRoundManifestSystem
{
    private const int MaximumEmbedsPerMessage = 10;
    private const int MaximumFieldValue = 1000;

    private async void SendToDiscord(NCRoundManifestEvent manifest)
    {
        var url = _cfg.GetCVar(CCVars.NCDiscordManifestWebhook);
        if (string.IsNullOrWhiteSpace(url))
            return;

        try
        {
            var webhook = await _discord.GetWebhook(url);
            if (webhook is not { } data)
                return;

            var embeds = BuildEmbeds(manifest);
            for (var i = 0; i < embeds.Count; i += MaximumEmbedsPerMessage)
            {
                var payload = new WebhookPayload
                {
                    Username = Loc.GetString("nc-manifest-discord-username"),
                    Content = i == 0 ? Loc.GetString("nc-manifest-discord-title", ("round", manifest.RoundId)) : null,
                    Embeds = embeds.Skip(i).Take(MaximumEmbedsPerMessage).ToList(),
                };
                await _discord.CreateMessage(data.ToIdentifier(), payload);
            }
        }
        catch (Exception exception)
        {
            Log.Error($"Unable to post the round manifest to Discord: {exception}");
        }
    }

    public List<WebhookEmbed> BuildEmbeds(NCRoundManifestEvent manifest)
    {
        var embeds = new List<WebhookEmbed>();
        var city = manifest.City;

        embeds.Add(Embed("nc-manifest-tab-economy", 0x62FFF1,
            Field("nc-manifest-money-in-bank", Loc.GetString("nc-manifest-money-change",
                ("start", Money(city.BankStart)), ("end", Money(city.BankEnd)), ("delta", Signed(city.BankEnd - city.BankStart)))),
            Field("nc-manifest-salaries", Money(city.Salaries)),
            Field("nc-manifest-contracts", Money(city.ContractRewards)),
            Field("nc-manifest-fixer-rewards", Money(city.FixerRewards)),
            Field("nc-manifest-shops", Money(city.ShopSpending)),
            Field("nc-manifest-rent", Money(city.Rent)),
            Field("nc-manifest-fees", Money(city.Fees)),
            Field("nc-manifest-services", Money(city.ServicePayments)),
            Field("nc-manifest-pawn", Loc.GetString("nc-manifest-pawn-value", ("count", city.PawnSales), ("amount", Money(city.PawnPaid))))));

        if (manifest.Departments.Count > 0)
        {
            embeds.Add(Embed("nc-manifest-departments", 0x4777C8, manifest.Departments.Select(d => Field(Loc.GetString(d.Name),
                Loc.GetString("nc-manifest-department-value",
                    ("start", Money(d.Start)), ("end", Money(d.End)), ("delta", Signed(d.End - d.Start)),
                    ("salaries", Money(d.SalariesPaid)), ("missed", d.SalariesMissed)), raw: true)).ToArray()));
        }

        if (manifest.Corporations.Count > 0)
        {
            embeds.Add(Embed("nc-manifest-corporations", 0xE34A4A, manifest.Corporations.Select(c => Field(Loc.GetString(c.Name),
                Loc.GetString("nc-manifest-corporation-value",
                    ("contracts", c.Contracts), ("office", Money(c.OfficeRevenue)), ("hq", Money(c.HqRevenue)),
                    ("orders", c.SupplyOrders), ("supply", Money(c.SupplySpent)), ("profit", Signed(c.Profit))), raw: true)).ToArray()));
        }

        var streets = new List<WebhookEmbedField>();
        foreach (var fixer in manifest.Fixers)
        {
            streets.Add(Field(Loc.GetString(fixer.Name), Loc.GetString("nc-manifest-fixer-value",
                ("taken", fixer.Taken), ("done", fixer.Completed), ("failed", fixer.Failed), ("paid", Money(fixer.Paid))), raw: true));
        }

        streets.Add(Field("nc-manifest-top-earners", Ranking(manifest.TopEarners, true)));
        streets.Add(Field("nc-manifest-top-mercenaries", Ranking(manifest.TopMercenaries, true)));
        streets.Add(Field("nc-manifest-top-reputation", Ranking(manifest.TopReputation, false)));
        embeds.Add(Embed("nc-manifest-tab-streets", 0xFFCF66, streets.ToArray()));

        var services = manifest.Services.Select(s => Field(Loc.GetString(s.Name), ServiceText(s), raw: true)).ToList();
        services.Add(Field("nc-manifest-police-records", Loc.GetString("nc-manifest-police-records-value",
            ("fines", city.FinesIssued), ("amount", Money(city.FinesAmount)), ("warrants", city.Warrants))));
        embeds.Add(Embed("nc-manifest-tab-services", 0xFF5A72, services.ToArray()));

        var obituary = new StringBuilder();
        foreach (var death in manifest.Obituary)
            obituary.AppendLine(DeathText(death));
        embeds.Add(new WebhookEmbed
        {
            Title = Loc.GetString("nc-manifest-tab-obituary"),
            Color = 0x8A8C91,
            Description = Clip(obituary.Length == 0 ? Loc.GetString("nc-manifest-no-deaths") : obituary.ToString(), 4000),
            Fields = new List<WebhookEmbedField>(),
        });

        return embeds;
    }

    public string ServiceText(NCManifestService s)
    {
        return Loc.GetString("nc-manifest-service-value",
            ("incidents", s.Incidents), ("calls", s.Calls), ("paid", s.PaidCalls), ("subscribers", s.SubscriberCalls),
            ("biomonitor", s.Biomonitor), ("shootings", s.Shootings), ("arrivals", s.Arrivals),
            ("average", Duration(s.AverageArrival)), ("late", s.Late), ("refunded", Money(s.Refunded)),
            ("revenue", Money(s.Revenue)));
    }

    public string DeathText(NCManifestDeath death)
    {
        var job = _prototypes.TryIndex<Content.Shared.Roles.JobPrototype>(death.Job, out var jobPrototype) ? jobPrototype.LocalizedName : "—";
        var cause = _prototypes.TryIndex<Content.Shared.Damage.Prototypes.DamageTypePrototype>(death.Cause, out var type)
            ? type.LocalizedName
            : Loc.GetString("nc-manifest-cause-unknown");
        var location = death.Location.Length > 0 ? death.Location : Loc.GetString("nc-dispatch-location-unknown");
        return Loc.GetString("nc-manifest-death-line",
            ("name", death.Name), ("job", job), ("location", location), ("time", Duration(death.Time)), ("cause", cause));
    }

    private string Ranking(List<NCManifestRanking> ranking, bool money)
    {
        if (ranking.Count == 0)
            return "—";

        var text = new StringBuilder();
        for (var i = 0; i < ranking.Count; i++)
            text.AppendLine($"{i + 1}. {ranking[i].Name}: {(money ? Money(ranking[i].Value) : Signed(ranking[i].Value))}");
        return text.ToString();
    }

    private WebhookEmbed Embed(string title, int color, params WebhookEmbedField[] fields)
    {
        return new WebhookEmbed
        {
            Title = Loc.GetString(title),
            Color = color,
            Fields = fields.Take(25).ToList(),
        };
    }

    private WebhookEmbedField Field(string name, string value, bool raw = false)
    {
        return new WebhookEmbedField
        {
            Name = raw ? name : Loc.GetString(name),
            Value = Clip(value, MaximumFieldValue),
            Inline = false,
        };
    }

    private static string Clip(string text, int length)
    {
        return text.Length <= length ? text : text[..(length - 1)] + "…";
    }

    public static string Money(long amount) => $"{amount:N0} €$";

    public static string Signed(long amount) => amount >= 0 ? $"+{amount:N0}" : $"{amount:N0}";

    public static string Duration(TimeSpan time) => $"{(int) time.TotalMinutes}:{time.Seconds:00}";
}
