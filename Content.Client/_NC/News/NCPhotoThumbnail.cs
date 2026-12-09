// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Numerics;
using Content.Shared._NC.News;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Input;

namespace Content.Client._NC.News;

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
