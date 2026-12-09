// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Content.Server.GameTicking;
using Content.Shared._NC.News;
using Content.Shared.CCVar;
using Content.Shared.GameTicking;
using Robust.Server;
using Robust.Shared.Configuration;

namespace Content.Server._NC.News;

/// <summary>
/// Published News54 stories go to the Discord news webhook (<c>discord.news_webhook</c>, the same one station news
/// uses): the headline, text and author as an embed with the story's photographs attached, shown as a gallery.
/// With <c>discord.news_webhook_send_during_round</c> off (it is on by default) they wait for the round's end.
/// </summary>
public sealed partial class NCNewsroomSystem
{
    /// <summary>Embeds sharing this link are shown by Discord as one post with a gallery of their images.</summary>
    private const string GalleryLink = "https://news54.nc/";

    private static readonly HttpClient DiscordHttp = new();

    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IBaseServer _baseServer = default!;
    [Dependency] private GameTicker _ticker = default!;

    private sealed record DiscordStory(int Id, string Headline, string Text, string Byline, TimeSpan Time,
        List<byte[]> Photos);

    private readonly List<DiscordStory> _discordQueue = new();
    private string _newsWebhook = string.Empty;
    private Color _newsWebhookColor = Color.FromHex("#E0403A");
    private bool _newsWebhookDuringRound;

    private void InitializeDiscord()
    {
        Subs.CVar(_cfg, CCVars.DiscordNewsWebhook, value => _newsWebhook = value, true);
        Subs.CVar(_cfg, CCVars.DiscordNewsWebhookEmbedColor, value =>
        {
            if (Color.TryFromHex(value, out var color))
                _newsWebhookColor = color;
        }, true);
        Subs.CVar(_cfg, CCVars.DiscordNewsWebhookSendDuringRound, value => _newsWebhookDuringRound = value, true);
        SubscribeLocalEvent<RoundEndMessageEvent>(OnRoundEndMessage);
    }

    /// <summary>Sends a published story to the webhook now, or queues it for the round's end.</summary>
    private void PostToDiscord(NCNewsArticleEvent article)
    {
        if (string.IsNullOrWhiteSpace(_newsWebhook))
            return;

        var photos = new List<byte[]>();
        foreach (var id in article.PhotoIds)
        {
            if (_photos.TryGetRecord(id, out var record) && record.Image is { Length: > 0 } image)
                photos.Add(image);
        }

        var story = new DiscordStory(article.Id, article.Headline, article.Text, article.Byline,
            _ticker.RoundDuration(), photos);
        if (_newsWebhookDuringRound)
            _ = SendToDiscord(story);
        else
            _discordQueue.Add(story);
    }

    private async void OnRoundEndMessage(RoundEndMessageEvent args)
    {
        var stories = _discordQueue.ToList();
        _discordQueue.Clear();
        foreach (var story in stories)
        {
            await SendToDiscord(story);
            await Task.Delay(TimeSpan.FromSeconds(1)); // Discord rate limits webhooks.
        }
    }

    private async Task SendToDiscord(DiscordStory story)
    {
        var url = _newsWebhook;
        if (string.IsNullOrWhiteSpace(url))
            return;

        try
        {
            var link = $"{GalleryLink}{_ticker.RoundId}/{story.Id}";
            var embeds = new JsonArray();
            var first = new JsonObject
            {
                ["title"] = Trim(story.Headline, 256),
                ["description"] = Trim(story.Text, 4000),
                ["url"] = link,
                ["color"] = _newsWebhookColor.ToArgb() & 0xFFFFFF,
                ["author"] = new JsonObject { ["name"] = Trim(Loc.GetString("nc-news-discord-author",
                    ("byline", story.Byline)), 256) },
                ["footer"] = new JsonObject { ["text"] = Loc.GetString("nc-news-discord-footer",
                    ("server", _baseServer.ServerName),
                    ("round", _ticker.RoundId),
                    ("time", story.Time.ToString(@"hh\:mm\:ss"))) },
            };
            embeds.Add(first);

            using var form = new MultipartFormDataContent();
            for (var i = 0; i < story.Photos.Count; i++)
            {
                var file = $"photo{i + 1}.png";
                var image = new JsonObject { ["url"] = $"attachment://{file}" };
                if (i == 0)
                    first["image"] = image;
                else
                    embeds.Add(new JsonObject { ["url"] = link, ["image"] = image });

                var content = new ByteArrayContent(story.Photos[i]);
                content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
                form.Add(content, $"files[{i}]", file);
            }

            var payload = new JsonObject { ["embeds"] = embeds };
            form.Add(new StringContent(payload.ToJsonString(), System.Text.Encoding.UTF8, "application/json"),
                "payload_json");

            var response = await DiscordHttp.PostAsync(url, form);
            if (!response.IsSuccessStatusCode)
            {
                Log.Error($"News54 Discord webhook refused story {story.Id}: {(int) response.StatusCode} " +
                          await response.Content.ReadAsStringAsync());
            }
        }
        catch (Exception exception)
        {
            Log.Error($"Could not send News54 story {story.Id} to Discord: {exception}");
        }
    }

    private static string Trim(string text, int limit)
    {
        return text.Length <= limit ? text : text[..(limit - 1)] + "…";
    }
}
