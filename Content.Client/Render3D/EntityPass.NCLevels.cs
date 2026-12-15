// NC: entities of the Z-levels around the viewer's. Each Night City floor is its own map; the 3D view already draws the
// floors, walls and ceilings of the levels below and above (raymarch.swsl), and this adds what stands on them: their
// sprites are collected from those maps, lifted by the level height and drawn like the viewer's own level. The scene
// depth hides the parts behind a floor or ceiling. Things on another level cannot be clicked.
using System.Numerics;
using Robust.Shared.Map;

namespace Content.Client.Render3D;

public sealed partial class EntityPass
{
    /// <summary>Where each extra level's entities start in <see cref="_query"/>, in order.</summary>
    private readonly List<(int Start, int Level)> _ncLevelRanges = new();

    private void NCQueryLevels(Box2 aabb, IReadOnlyList<(MapId Map, int Level)>? levels)
    {
        _ncLevelRanges.Clear();
        if (levels == null)
            return;

        foreach (var (map, level) in levels)
        {
            if (level == 0 || map == MapId.Nullspace)
                continue;

            _ncLevelRanges.Add((_query.Count, level));
            _spriteTree.QueryAabb(_query, map, aabb);
        }
    }

    /// <summary>The level of the entity at <paramref name="index"/> in <see cref="_query"/>.</summary>
    private int NCLevelAt(int index)
    {
        var level = 0;
        foreach (var (start, rangeLevel) in _ncLevelRanges)
        {
            if (index < start)
                break;
            level = rangeLevel;
        }

        return level;
    }

    private void NCSetLevel(ref EntityDraw3D e, int level, float wallHeight)
    {
        e.NCLevel = level;
        if (level == 0)
            return;

        // farther in height counts as farther when the cap drops entities
        var height = level * wallHeight;
        e.Distance2 += height * height;
    }

    private void NCBeginQuads(ref EntityDraw3D e, float wallHeight)
    {
        _quads.Lift = e.NCLevel * wallHeight;
        if (e.NCLevel != 0)
            _curClickable = false;
    }
}
