// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Shared._NC.News;

namespace Content.Client._NC.News;

/// <summary>Keeps the round's News54 articles and opens them in the article window.</summary>
public sealed partial class NCNewsSystem : EntitySystem
{
    private readonly Dictionary<int, NCNewsArticleEvent> _articles = new();
    private NCNewsArticleWindow? _window;
    private int? _waiting;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeNetworkEvent<NCNewsArticleEvent>(OnArticle);
    }

    public override void Shutdown()
    {
        base.Shutdown();
        _window?.Close();
    }

    private void OnArticle(NCNewsArticleEvent article)
    {
        _articles[article.Id] = article;
        if (_waiting == article.Id)
        {
            _waiting = null;
            Open(article);
        }
    }

    /// <summary>Opens an article; one this client missed is asked for and opens when it arrives.</summary>
    public void ShowArticle(int id)
    {
        if (_articles.TryGetValue(id, out var article))
        {
            Open(article);
            return;
        }

        _waiting = id;
        RaiseNetworkEvent(new NCNewsArticleRequestEvent(id));
    }

    private void Open(NCNewsArticleEvent article)
    {
        if (_window == null)
        {
            _window = new NCNewsArticleWindow();
            _window.OnClose += () => _window = null;
        }

        _window.Show(article, EntityManager.System<NCPhotoSystem>());
    }
}
