// NC: solid boxes. Crates, lockers and vending machines are three-quarter pictures in the 2D game: a strip at the top is
// the lid seen from above, the rest is the front. Drawn as a flat card they look like cardboard cut-outs, so the ones an
// ncRender3DBox prototype names are built as a box instead: the front face from the front part of the sprite, the lid from
// the top strip, the back from the front art and the sides from the columns at its edges, all darker. Only the faces
// turned towards the camera are added, so the painter's sort never has to order the inside of a box.
using System.Numerics;
using Content.Shared._NC.Render3D;
using Robust.Client.GameObjects;
using Robust.Shared.Maths;
using Robust.Shared.Prototypes;

namespace Content.Client.Render3D;

public sealed partial class EntityPass
{
    private const float NCBoxShadeLid = 0.92f;
    private const float NCBoxShadeSide = 0.7f;
    private const float NCBoxShadeBack = 0.55f;

    /// <summary>Share of the sprite's width the side faces take their art from, next to the edge.</summary>
    private const float NCBoxSideArt = 0.14f;

    private bool _ncBoxes;
    private readonly Dictionary<string, NCRender3DBoxPrototype?> _ncBoxCache = new();
    private Dictionary<string, NCRender3DBoxPrototype>? _ncBoxParents;

    /// <summary>Marks a standing object as a box when a rule names it. Returns false to leave it to the card path.</summary>
    private bool NCSetupBox(ref EntityDraw3D e, SpriteComponent sprite, TransformComponent xform, Angle rot, Vector2 facing)
    {
        if (!_ncBoxes || e.Category != EntityCategory.Object || NCBoxFor(e.Uid) is not { } box)
            return false;

        // a box is a box whether it is anchored or dragged around: without a wall to face it faces the way it is turned
        if (facing == Vector2.Zero)
            facing = FixedFacingFor(sprite, xform, rot);
        if (facing == Vector2.Zero)
            facing = rot.RotateVec(-Vector2.UnitY);

        e.NCBox = box;
        e.FixedFacing = Vector2.Normalize(facing);
        e.DrawDirection = Direction.South;
        return true;
    }

    private NCRender3DBoxPrototype? NCBoxFor(EntityUid uid)
    {
        if (!_entMan.TryGetComponent(uid, out MetaDataComponent? meta) || meta.EntityPrototype is not { } proto)
            return null;
        if (_ncBoxCache.TryGetValue(proto.ID, out var cached))
            return cached;

        if (_ncBoxParents == null)
        {
            _ncBoxParents = new Dictionary<string, NCRender3DBoxPrototype>();
            foreach (var rule in _protos.EnumeratePrototypes<NCRender3DBoxPrototype>())
            {
                foreach (var parent in rule.Parents)
                    _ncBoxParents[parent] = rule;
            }
        }

        NCRender3DBoxPrototype? found = null;
        foreach (var (ancestorId, _) in _protos.EnumerateAllParents<EntityPrototype>(proto.ID, includeSelf: true))
        {
            if (_ncBoxParents.TryGetValue(ancestorId, out var rule))
            {
                found = rule;
                break;
            }
        }

        _ncBoxCache[proto.ID] = found;
        return found;
    }

    private void NCAddBox(ref EntityDraw3D e, Vector2 origin, Box2 b, Vector2 uvTl, Vector2 uvTr, Vector2 uvBr, Vector2 uvBl)
    {
        var box = e.NCBox!;
        var f = e.FixedFacing;
        var along = new Vector2(-f.Y, f.X);
        var top = Math.Clamp(box.Top, 0f, 0.9f);
        var width = Math.Clamp(box.Width, 0.1f, 1f);
        var halfW = b.Width * width * 0.5f;
        var halfD = MathF.Max(box.Depth, 0.05f) * 0.5f;
        var zb = e.Z;
        var zt = e.Z + (box.Height > 0f ? box.Height : b.Height * (1f - top));

        // The picture may sit off the entity's origin (furniture two tiles wide is drawn with an offset): the box stands
        // under the middle of the picture, its front part below and its lid above, in the frame of the way it faces.
        var offset = _atlasOffset ? Vector2.Zero : e.Sprite.Offset;
        var pos = origin + along * (b.Center.X + offset.X) - f * (b.Center.Y + offset.Y);

        // a point of the sprite picture: u across (0 left, 1 right), v down (0 top, 1 bottom)
        Vector2 Uv(float u, float v) => uvTl + (uvTr - uvTl) * u + (uvBl - uvTl) * v;
        var u0 = 0.5f - width * 0.5f;
        var u1 = 0.5f + width * 0.5f;

        var front = pos + f * halfD;
        var back = pos - f * halfD;
        var fl = front - along * halfW;
        var fr = front + along * halfW;
        var bl = back - along * halfW;
        var br = back + along * halfW;
        var cam = new Vector2(_camPos3.X, _camPos3.Y);

        bool Faces(Vector2 at, Vector2 normal) => Vector2.Dot(cam - at, normal) > 0f;

        if (Faces(front, f))
        {
            AddQuad(new Vector3(fl, zt), new Vector3(fr, zt), new Vector3(fr, zb), new Vector3(fl, zb),
                Uv(u0, top), Uv(u1, top), Uv(u1, 1f), Uv(u0, 1f), pos);
        }

        if (Faces(back, -f))
        {
            AddQuad(new Vector3(br, zt), new Vector3(bl, zt), new Vector3(bl, zb), new Vector3(br, zb),
                Uv(u0, top), Uv(u1, top), Uv(u1, 1f), Uv(u0, 1f), pos, NCBoxShadeBack);
        }

        if (Faces(fl, -along))
        {
            AddQuad(new Vector3(bl, zt), new Vector3(fl, zt), new Vector3(fl, zb), new Vector3(bl, zb),
                Uv(u0 + NCBoxSideArt, top), Uv(u0, top), Uv(u0, 1f), Uv(u0 + NCBoxSideArt, 1f), pos, NCBoxShadeSide);
        }

        if (Faces(fr, along))
        {
            AddQuad(new Vector3(fr, zt), new Vector3(br, zt), new Vector3(br, zb), new Vector3(fr, zb),
                Uv(u1, top), Uv(u1 - NCBoxSideArt, top), Uv(u1 - NCBoxSideArt, 1f), Uv(u1, 1f), pos, NCBoxShadeSide);
        }

        if (top > 0.01f && _camPos3.Z > zt)
        {
            // the lid: the far edge of the strip is the back of the box
            AddQuad(new Vector3(bl, zt), new Vector3(br, zt), new Vector3(fr, zt), new Vector3(fl, zt),
                Uv(u0, 0f), Uv(u1, 0f), Uv(u1, top), Uv(u0, top), pos, NCBoxShadeLid);
        }

        if (_fxShadows && !_curTranslucent && e.Distance2 < ShadowRange * ShadowRange)
            AddShadow(ref e);
    }
}
