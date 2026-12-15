// NC: voxel items. An item's sprite is extruded into columns, one per opaque pixel, like a voxel model made from the
// picture. Nothing is read back from the GPU: besides the front face (the sprite) and a darker back face, every
// boundary between two pixel columns (and between two rows) gets a strip quad across the thickness; entity.swsl
// (kinds 5 and 6) samples the two pixels either side of the strip and draws it only where one is opaque and the other
// not, in the colour of the opaque one, so exactly the side faces of the columns show. The outer edges use a plain
// alpha tested strip of the edge pixels.
using System.Numerics;
using Robust.Client.GameObjects;

namespace Content.Client.Render3D;

public sealed partial class EntityPass
{
    /// <summary>Largest sprite side, in pixels, still drawn as voxels (more would cost too many strips).</summary>
    private const int NCVoxelMaxPixels = 64;

    /// <summary>Minimum voxel depth in tiles (two pixels of a 32 pixel tile).</summary>
    private const float NCVoxelMinThickness = 2f / 32f;

    /// <summary>Strips and the back face sort a little behind the front face of the same item.</summary>
    private const float NCVoxelSortBias = 0.15f;

    private const float NCVoxelShadeU = 0.80f;
    private const float NCVoxelShadeV = 0.64f;
    private const float NCVoxelShadeBack = 0.5f;

    private bool _ncVoxels;

    private bool NCTryAddVoxelCard(ref EntityDraw3D e, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3,
        Vector2 uv0, Vector2 uv1, Vector2 uv2, Vector2 uv3, Vector2 foot, Vector3 normal,
        float slabThickness = -1f, int maxPixels = NCVoxelMaxPixels)
    {
        // a vehicle slab (slabThickness >= 0) is always extruded; items only with the voxel effect on
        if (slabThickness < 0f && (!_ncVoxels || e.Category != EntityCategory.Item || _curTranslucent))
            return false;

        var atlasSize = (float) _atlas.Size;
        // The card's uvs run from the centre of its first pixel to the centre of its last (half a pixel inset, see
        // BuildQuads); the voxels need the whole pixels, so the uvs are pushed back out to the slot edges.
        var spanU = (uv1 - uv0) * atlasSize;
        var spanV = (uv3 - uv0) * atlasSize;
        var w = (int) MathF.Round(spanU.Length()) + 1;
        var h = (int) MathF.Round(spanV.Length()) + 1;
        if (w < 2 || h < 2 || w > maxPixels || h > maxPixels)
            return false;

        var halfU = (uv1 - uv0) / (2f * (w - 1));
        var halfV = (uv3 - uv0) / (2f * (h - 1));
        uv0 = uv0 - halfU - halfV;
        uv1 = uv1 + halfU - halfV;
        uv2 = uv2 + halfU + halfV;
        uv3 = uv3 - halfU + halfV;
        var du = (uv1 - uv0) * atlasSize;
        var dv = (uv3 - uv0) * atlasSize;

        var strips = w + h + 2;
        if (_extraQuads + strips + 1 > MaxExtraQuads)
            return false;

        var thickness = slabThickness >= 0f ? slabThickness : MathF.Max(e.Thickness, NCVoxelMinThickness);
        var off = -normal * thickness;

        // front face: the sprite itself, clickable and outlined like any card
        AddQuad(p0, p1, p2, p3, uv0, uv1, uv2, uv3, foot);

        var outline = _curOutline;
        _curOutline = false;

        // back face: only seen from behind the card
        if (Vector3.Dot(_camPos3 - p0, normal) < 0f)
        {
            AddQuad(p0 + off, p1 + off, p2 + off, p3 + off, uv0, uv1, uv2, uv3, foot,
                NCVoxelShadeBack, pick: false, layer: true, sortBias: NCVoxelSortBias * 2f);
        }

        // Which atlas axis each card direction runs along (5 = atlas x, 6 = atlas y) and whether it runs the same way.
        // A side face shows only from the open side of its column: kinds 5/6 when the camera is on the side of higher
        // atlas coordinates, 7/8 when it is on the lower side (entity.swsl).
        var uAlongX = MathF.Abs(du.X) >= MathF.Abs(du.Y);
        var vAlongX = MathF.Abs(dv.X) >= MathF.Abs(dv.Y);
        var uSign = MathF.Sign(uAlongX ? du.X : du.Y);
        var vSign = MathF.Sign(vAlongX ? dv.X : dv.Y);
        var dirU = p1 - p0;
        var dirV = p3 - p0;

        // strips across u (at column boundaries), running from the top edge (p0-p1) to the bottom edge (p3-p2)
        for (var i = 0; i <= w; i++)
        {
            var t = (float) i / w;
            var a = Vector3.Lerp(p0, p1, t);
            var b = Vector3.Lerp(p3, p2, t);
            var side = Vector3.Dot(_camPos3 - a, dirU); // > 0: the camera is towards higher u
            float kind;
            float tu;
            if (i == 0 || i == w)
            {
                // an outer strip is the face of the edge column itself, seen only from outside
                if (i == 0 ? side > 0f : side < 0f)
                    continue;
                kind = 4f;
                tu = (i == 0 ? 0.5f : w - 0.5f) / w;
            }
            else
            {
                kind = (side * uSign > 0f ? 5f : 7f) + (uAlongX ? 0f : 1f);
                tu = t;
            }

            var ua = Vector2.Lerp(uv0, uv1, tu);
            var ub = Vector2.Lerp(uv3, uv2, tu);
            AddQuad(a, b, b + off, a + off, ua, ub, ub, ua, foot, NCVoxelShadeU, pick: false,
                kind: kind, sortBias: NCVoxelSortBias);
        }

        // strips across v (at row boundaries), running from the left edge (p0-p3) to the right edge (p1-p2)
        for (var j = 0; j <= h; j++)
        {
            var t = (float) j / h;
            var a = Vector3.Lerp(p0, p3, t);
            var b = Vector3.Lerp(p1, p2, t);
            var side = Vector3.Dot(_camPos3 - a, dirV);
            float kind;
            float tv;
            if (j == 0 || j == h)
            {
                if (j == 0 ? side > 0f : side < 0f)
                    continue;
                kind = 4f;
                tv = (j == 0 ? 0.5f : h - 0.5f) / h;
            }
            else
            {
                kind = (side * vSign > 0f ? 5f : 7f) + (vAlongX ? 0f : 1f);
                tv = t;
            }

            var ua = Vector2.Lerp(uv0, uv3, tv);
            var ub = Vector2.Lerp(uv1, uv2, tv);
            AddQuad(a, b, b + off, a + off, ua, ub, ub, ua, foot, NCVoxelShadeV, pick: false,
                kind: kind, sortBias: NCVoxelSortBias);
        }

        _extraQuads += strips + 1;
        _curOutline = outline;
        return true;
    }

    /// <summary>
    ///     A loose item lying on the floor is drawn into the atlas without its rotation, so its pixels stay on the atlas
    ///     grid the voxel strips follow; <see cref="NCVoxelTurn"/> turns its card by that rotation instead.
    /// </summary>
    private void NCSetupVoxel(ref EntityDraw3D e, Box2 local, SpriteComponent sprite, Angle rot)
    {
        e.NCVoxel = false;
        if (!_ncVoxels || e.Category != EntityCategory.Item || sprite.NoRotation || sprite.SnapCardinals)
            return;

        e.NCVoxel = true;
        e.NCVoxelRotation = AtlasBounds.DrawnRotation(rot, sprite.NoRotation, sprite.SnapCardinals);
        e.DrawRotated = false;
        e.Bounds = ReservedBounds(local, sprite, Angle.Zero);
    }

    /// <summary>A card corner (relative to the item's centre) turned by the voxel item's rotation, else unchanged.</summary>
    private static Vector2 NCVoxelTurn(ref EntityDraw3D e, Vector2 offset)
    {
        return e.NCVoxel ? e.NCVoxelRotation.RotateVec(offset) : offset;
    }
}
