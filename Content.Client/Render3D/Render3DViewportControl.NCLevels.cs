// NC: Night City Z-levels in the 3D view. Every floor of the city is its own map; this finds the maps one level
// below and one and two levels above the camera's and captures the floor of the level below, so the raymarch can
// show holes, balconies, building fronts over the street and open sky where no floor above covers it.
using Content.Client._NC.ZLevels.Core;
using Content.Shared._NC.ZLevels.Core.Components;
using Content.Shared.CCVar;
using Robust.Client.Graphics;
using Robust.Shared.Map;

namespace Content.Client.Render3D;

public sealed partial class Render3DViewportControl
{
    private static readonly int[] NCLevelOffsets = { 1, -1, 2 };

    private readonly List<(MapId Map, int Level)> _ncLevels = new();
    private GroundLayer? _ncGroundBelow;
    private NCClientZLevelsSystem? _ncZLevels;
    private SharedMapSystem? _ncMaps;

    /// <summary>True when the camera's map belongs to a network of Z-levels.</summary>
    private bool _ncLevelsActive;

    private bool _ncBelowCaptured;

    /// <summary>Fills <see cref="_ncLevels"/> with the maps around <paramref name="map"/>.</summary>
    private void NCUpdateLevels(MapId map)
    {
        _ncLevels.Clear();
        _ncLevelsActive = false;
        if (!_cfg.GetCVar(CCVars.Render3DNCLevels))
            return;

        _ncZLevels ??= _entMan.System<NCClientZLevelsSystem>();
        _ncMaps ??= _entMan.System<SharedMapSystem>();

        var mapUid = _ncMaps.GetMapOrInvalid(map);
        if (!_entMan.TryGetComponent(mapUid, out NCZMapComponent? zMap))
            return;

        _ncLevelsActive = true;
        foreach (var offset in NCLevelOffsets)
        {
            if (_ncZLevels.TryMapOffset((mapUid, zMap), offset, out _, out var mapComp))
                _ncLevels.Add((mapComp.MapId, offset));
        }
    }

    /// <summary>Renders the 2D view of the level below into its own ground capture.</summary>
    private void NCRenderBelow(MapCoordinates position, int radius)
    {
        _ncBelowCaptured = false;
        MapId below = MapId.Nullspace;
        foreach (var (map, level) in _ncLevels)
        {
            if (level == -1)
                below = map;
        }

        if (below == MapId.Nullspace)
            return;

        _ncGroundBelow ??= new GroundLayer(_clyde, _overlays);
        _ncGroundBelow.SetRadius(radius);
        // no field of view: it would be cast from a point on a floor the player is not standing on
        _ncGroundBelow.Render(new MapCoordinates(position.Position, below), null, drawFov: false);
        _ncBelowCaptured = _ncGroundBelow.GroundTexture != null;
    }

    private void NCSetLevelParams(ShaderInstance sh, GroundLayer ground)
    {
        var below = _ncBelowCaptured ? _ncGroundBelow : null;
        if (below?.GroundTexture is { } tex)
            sh.SetParameter("groundTexB", tex);
        else if (ground.GroundTexture is { } fallback)
            sh.SetParameter("groundTexB", fallback);

        if (below?.LightTarget?.Texture is { } light)
            sh.SetParameter("lightTexB", light);
        else if (ground.LightTarget?.Texture is { } fallbackLight)
            sh.SetParameter("lightTexB", fallbackLight);

        var g = below ?? ground;
        sh.SetParameter("groundParamsB", new System.Numerics.Vector4(g.Center.X, g.Center.Y, g.WorldSize, 1f / g.WorldSize));
        sh.SetParameter("levelParams", new System.Numerics.Vector4(_ncLevelsActive ? 1f : 0f, below != null ? 1f : 0f, 0f, 0f));
        sh.SetParameter("skyColor", new Color(0.075f, 0.06f, 0.13f));
    }

    private void NCDisposeLevels()
    {
        _ncGroundBelow?.Dispose();
        _ncGroundBelow = null;
    }
}
