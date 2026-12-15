// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Content.Shared._NC.Vehicle.AV.Components;
using Robust.Client.GameObjects;

namespace Content.Client.Render3D;

/// <summary>
///     NC: an AV seen from outside is its hull (an extruded slab in the entity pass); its cabin grid is left out of the
///     tile world then, as the 2D view hides the cabin under the hull, so the cabin's walls do not stand in its place.
/// </summary>
public sealed partial class TileWorldSystem
{
    private bool NCHiddenGrid(EntityUid grid)
    {
        var hulls = EntityQueryEnumerator<NCAVHullComponent, SpriteComponent, TransformComponent>();
        while (hulls.MoveNext(out _, out _, out var sprite, out var xform))
        {
            if (xform.GridUid == grid)
                return sprite.Visible;
        }

        return false;
    }
}
