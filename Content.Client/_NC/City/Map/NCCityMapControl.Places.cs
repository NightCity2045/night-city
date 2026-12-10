// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using System.Linq;
using System.Numerics;
using Content.Shared._NC.City.Map;
using Robust.Client.Graphics;
using Robust.Shared.Prototypes;

namespace Content.Client._NC.City.Map;

/// <summary>A mark the player put on their own map, kept on their machine.</summary>
public sealed record NCCityMapMark(string NetworkId, int Z, Vector2 Position, string Label);

/// <summary>
/// NC: Places of the city on the map (shops, services, offices, fixers) drawn as glyph badges and the player's
/// own marks. Labels show on hover, and for every place once the map is zoomed in to buildings.
/// </summary>
public sealed partial class NCCityMapControl
{
    private const float BadgeRadius = 6.5f;
    private const float PickRadius = 10f;
    private static readonly Color MarkColor = Color.FromHex("#7CFF6B");

    [Dependency] private IPrototypeManager _prototypes = default!;

    private readonly List<NCCityMapPlace> _places = [];
    private readonly List<NCCityMapMark> _marks = [];
    private readonly HashSet<NCMapPlaceLayer> _hiddenLayers = [];
    private bool _marksVisible = true;
    private Vector2? _hover;

    public void SetPlaces(IEnumerable<NCCityMapPlace> places)
    {
        _places.Clear();
        _places.AddRange(places);
    }

    public void SetMarks(IEnumerable<NCCityMapMark> marks)
    {
        _marks.Clear();
        _marks.AddRange(marks);
    }

    public void SetLayerVisible(NCMapPlaceLayer layer, bool visible)
    {
        if (visible)
            _hiddenLayers.Remove(layer);
        else
            _hiddenLayers.Add(layer);
    }

    public void SetMarksVisible(bool visible)
    {
        _marksVisible = visible;
    }

    /// <summary>The city network and floor shown now, for a new mark.</summary>
    public (string NetworkId, int Z) CurrentFloor => (_networkId, _z);

    /// <summary>The player's own mark under a click, if any.</summary>
    public NCCityMapMark? FindMark(Vector2 mapPoint)
    {
        var screen = MapToScreen(mapPoint);
        NCCityMapMark? found = null;
        var best = PickRadius;
        foreach (var mark in _marks)
        {
            if (mark.NetworkId != _networkId || mark.Z != _z)
                continue;

            var distance = (MapToScreen(mark.Position) - screen).Length();
            if (distance > best)
                continue;

            best = distance;
            found = mark;
        }

        return found;
    }

    protected override void MouseExited()
    {
        base.MouseExited();
        _hover = null;
    }

    private void DrawPlaces(DrawingHandleScreen handle, MapLod lod)
    {
        object? hovered = null;
        var hoverDistance = PickRadius;
        var labelled = new List<(Vector2 At, string Text, Color Color)>();

        foreach (var place in _places)
        {
            if (place.NetworkId != _networkId ||
                !_prototypes.TryIndex<NCMapPlaceKindPrototype>(place.Kind, out var kind) ||
                _hiddenLayers.Contains(kind.Layer) ||
                kind.Detail && lod != MapLod.Buildings)
            {
                continue;
            }

            var at = MapToScreen(place.Position);
            if (!IsInCanvas(at))
                continue;

            var otherFloor = place.Z != _z;
            var color = kind.Color.WithAlpha(otherFloor ? 0.45f : 1f);
            DrawBadge(handle, at, kind.Glyph, color);

            var text = PlaceLabel(place, kind);
            if (otherFloor)
                text += $" // Z {place.Z:+0;-0;0}";

            if (_hover is { } pointer && (pointer - at).Length() is var distance && distance < hoverDistance)
            {
                hoverDistance = distance;
                hovered = (at, text, color);
            }
            else if (lod == MapLod.Buildings && _labelsVisible && !otherFloor)
            {
                labelled.Add((at, text, color));
            }
        }

        if (_marksVisible)
        {
            foreach (var mark in _marks)
            {
                if (mark.NetworkId != _networkId)
                    continue;

                var at = MapToScreen(mark.Position);
                if (!IsInCanvas(at))
                    continue;

                var otherFloor = mark.Z != _z;
                var color = MarkColor.WithAlpha(otherFloor ? 0.45f : 1f);
                DrawMarkPin(handle, at, color);
                var text = otherFloor ? $"{mark.Label} // Z {mark.Z:+0;-0;0}" : mark.Label;
                if (_hover is { } pointer && (pointer - at).Length() is var distance && distance < hoverDistance)
                {
                    hoverDistance = distance;
                    hovered = (at, text, color);
                }
                else if (_labelsVisible && !otherFloor)
                {
                    labelled.Add((at, text, color));
                }
            }
        }

        foreach (var (at, text, color) in labelled)
            DrawPlaceLabel(handle, at, text, color, avoidOverlap: true);

        if (hovered is (Vector2 hoverAt, string hoverText, Color hoverColor))
            DrawPlaceLabel(handle, hoverAt, hoverText, hoverColor, avoidOverlap: false);
    }

    private string PlaceLabel(NCCityMapPlace place, NCMapPlaceKindPrototype kind)
    {
        if (place.Label.Length > 0 && Loc.TryGetString(place.Label, out var label))
            return label;
        if (place.Name.Length > 0)
            return place.Name;
        return Loc.GetString(kind.Name);
    }

    private void DrawBadge(DrawingHandleScreen handle, Vector2 at, string glyph, Color color)
    {
        handle.DrawCircle(at, BadgeRadius + 1.5f, CanvasColor.WithAlpha(0.9f));
        handle.DrawCircle(at, BadgeRadius, color.WithAlpha(color.A * 0.85f));
        var size = handle.GetDimensions(_smallFont, glyph, 1f);
        handle.DrawString(_smallFont, at - size / 2f, glyph, CanvasColor);
    }

    private static void DrawMarkPin(DrawingHandleScreen handle, Vector2 at, Color color)
    {
        // A diamond, unlike the round place badges.
        var top = at + new Vector2(0f, -7f);
        var right = at + new Vector2(5f, 0f);
        var bottom = at + new Vector2(0f, 7f);
        var left = at + new Vector2(-5f, 0f);
        handle.DrawPrimitives(DrawPrimitiveTopology.TriangleList, new[] { top, right, bottom, top, bottom, left }, color);
    }

    private void DrawPlaceLabel(DrawingHandleScreen handle, Vector2 at, string text, Color color, bool avoidOverlap)
    {
        var size = handle.GetDimensions(_smallFont, text, 1f);
        var origin = at + new Vector2(BadgeRadius + 4f, -size.Y / 2f);
        var rect = new UIBox2(origin - new Vector2(3f, 2f), origin + size + new Vector2(3f, 2f));
        if (avoidOverlap)
        {
            if (OverlapsExistingLabel(rect))
                return;
            _labelRects.Add(rect);
        }

        handle.DrawRect(rect, CanvasColor.WithAlpha(0.85f));
        handle.DrawString(_smallFont, origin, text, color.WithAlpha(1f));
    }
}
