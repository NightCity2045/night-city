// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using Content.Shared._NC.News;
using JetBrains.Annotations;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.RichText;
using Robust.Shared.Input;
using Robust.Shared.Utility;

namespace Content.Client._NC.News;

/// <summary>
/// Draws a press photograph inline, as in a News54 bulletin in chat: <c>[ncphoto=12/]</c>. The picture is fetched
/// from the server the first time; clicking it opens the photograph viewer.
/// </summary>
[UsedImplicitly]
public sealed partial class NCPhotoTag : IMarkupTagHandler
{
    [Dependency] private IEntityManager _entities = default!;

    public string Name => NCNewsLimits.PhotoTag;

    public bool TryCreateControl(MarkupNode node, [NotNullWhen(true)] out Control? control)
    {
        control = null;
        if (!node.Value.TryGetLong(out var value) || value is not { } id || id is <= 0 or > int.MaxValue)
            return false;

        control = new NCPhotoThumbnail(_entities.System<NCPhotoSystem>(), (int) id);
        return true;
    }
}

/// <summary>A photograph's picture at half size that fills in when it arrives and opens the viewer when clicked.</summary>
public sealed class NCPhotoThumbnail : TextureRect
{
    private readonly NCPhotoSystem _photos;
    private readonly int _id;

    public NCPhotoThumbnail(NCPhotoSystem photos, int id)
    {
        _photos = photos;
        _id = id;
        Stretch = StretchMode.KeepAspectCentered;
        SetSize = new Vector2(NCPhotoLimits.Width / 2f, NCPhotoLimits.Height / 2f);
        Margin = new Thickness(0, 4, 6, 4);
        MouseFilter = MouseFilterMode.Stop;
        DefaultCursorShape = CursorShape.Hand;
        ToolTip = Loc.GetString("nc-photo-open-tooltip");
        Texture = _photos.GetPicture(_id);
    }

    protected override void EnteredTree()
    {
        base.EnteredTree();
        _photos.PictureArrived += OnPictureArrived;
        Texture = _photos.GetPicture(_id);
    }

    protected override void ExitedTree()
    {
        base.ExitedTree();
        _photos.PictureArrived -= OnPictureArrived;
    }

    private void OnPictureArrived(int id)
    {
        if (id == _id)
            Texture = _photos.GetPicture(_id);
    }

    protected override void KeyBindDown(GUIBoundKeyEventArgs args)
    {
        base.KeyBindDown(args);
        if (args.Function != EngineKeyFunctions.UIClick)
            return;

        _photos.ShowPhoto(_id);
        args.Handle();
    }
}
