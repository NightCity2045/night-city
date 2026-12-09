// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Diagnostics.CodeAnalysis;
using Content.Shared._NC.News;
using JetBrains.Annotations;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.RichText;
using Robust.Shared.Input;
using Robust.Shared.Utility;

namespace Content.Client._NC.News;

/// <summary>
/// A clickable link in a News54 chat bulletin: <c>[ncnewslink="Photo 1" link="photo:12"/]</c> opens the photograph,
/// <c>link="article:3"</c> the whole article.
/// </summary>
[UsedImplicitly]
public sealed partial class NCNewsLinkTag : IMarkupTagHandler
{
    private static readonly Color LinkColor = Color.FromHex("#FF6A5E");
    private static readonly Color HoverColor = Color.FromHex("#FFA59D");

    [Dependency] private IEntityManager _entities = default!;

    public string Name => NCNewsLimits.LinkTag;

    public bool TryCreateControl(MarkupNode node, [NotNullWhen(true)] out Control? control)
    {
        control = null;
        if (!node.Value.TryGetString(out var text) ||
            !node.Attributes.TryGetValue("link", out var linkParameter) ||
            !linkParameter.TryGetString(out var link) ||
            link.Split(':') is not [var kind, var rawId] ||
            !int.TryParse(rawId, out var id))
        {
            return false;
        }

        var label = new Label
        {
            Text = $"[{text}]",
            FontColorOverride = LinkColor,
            MouseFilter = Control.MouseFilterMode.Stop,
            DefaultCursorShape = Control.CursorShape.Hand,
            Margin = new Thickness(0, 0, 6, 0),
        };
        label.OnMouseEntered += _ => label.FontColorOverride = HoverColor;
        label.OnMouseExited += _ => label.FontColorOverride = LinkColor;
        label.OnKeyBindDown += args =>
        {
            if (args.Function != EngineKeyFunctions.UIClick)
                return;

            if (kind == "photo")
                _entities.System<NCPhotoSystem>().ShowPhoto(id);
            else if (kind == "article")
                _entities.System<NCNewsSystem>().ShowArticle(id);
            args.Handle();
        };

        control = label;
        return true;
    }
}
