// NC: vehicle slabs. Cars and AV hulls are drawn from above in the 2D game and turn freely, so a standing card (which
// turned to face the camera) showed them as a cut-out on its edge. The ones an ncRender3DSlab prototype names are laid
// flat at their roof height and extruded down to the floor with the voxel strips (EntityPass.NCVoxels.cs): the roof is
// the sprite and the sides follow its outline, the semi-transparent shadow layer is cut away by the alpha test.
using System.Numerics;
using Content.Shared._NC.Render3D;
using Content.Shared._NC.Vehicle.Components;
using Robust.Client.GameObjects;
using Robust.Shared.Maths;
using Robust.Shared.Prototypes;

namespace Content.Client.Render3D;

public sealed partial class EntityPass
{
    /// <summary>Largest picture side, in pixels, extruded as a slab (an AV hull is 320).</summary>
    private const int NCSlabMaxPixels = 352;

    private readonly Dictionary<string, NCRender3DSlabPrototype?> _ncSlabCache = new();
    private Dictionary<string, NCRender3DSlabPrototype>? _ncSlabParents;

    private bool NCSetupSlab(ref EntityDraw3D e, Box2 local, SpriteComponent sprite, Angle rot)
    {
        if (NCSlabFor(e.Uid) is not { } slab)
            return false;

        // drawn into the atlas unturned, so the pixels stay on the grid the strips follow; the slab is turned instead
        e.NCSlab = slab;
        e.NCVoxelRotation = AtlasBounds.DrawnRotation(rot, sprite.NoRotation, sprite.SnapCardinals);
        e.DrawRotated = false;
        e.DrawDirection = Direction.South;
        e.Bounds = ReservedBounds(local, sprite, Angle.Zero);
        e.Z = 0f;
        return true;
    }

    private NCRender3DSlabPrototype? NCSlabFor(EntityUid uid)
    {
        if (!_entMan.TryGetComponent(uid, out MetaDataComponent? meta) || meta.EntityPrototype is not { } proto)
            return null;
        if (_ncSlabCache.TryGetValue(proto.ID, out var cached))
            return cached;

        if (_ncSlabParents == null)
        {
            _ncSlabParents = new Dictionary<string, NCRender3DSlabPrototype>();
            foreach (var rule in _protos.EnumeratePrototypes<NCRender3DSlabPrototype>())
            {
                foreach (var parent in rule.Parents)
                    _ncSlabParents[parent] = rule;
            }
        }

        NCRender3DSlabPrototype? found = null;
        foreach (var (ancestorId, _) in _protos.EnumerateAllParents<EntityPrototype>(proto.ID, includeSelf: true))
        {
            if (_ncSlabParents.TryGetValue(ancestorId, out var rule))
            {
                found = rule;
                break;
            }
        }

        _ncSlabCache[proto.ID] = found;
        return found;
    }

    /// <summary>Opacity of a tyre's sides. A tyre is drawn as a flat dark quad (the contact shadow kind with its uv
    /// at the centre), not from the car's picture, whose middle can glow.</summary>
    private const float NCWheelAlpha = 0.95f;

    /// <summary>Opacity of a tyre's tread seen from above, a little greyer than its sides.</summary>
    private const float NCWheelTreadAlpha = 0.85f;

    private bool NCAddSlab(ref EntityDraw3D e, Vector2 pos, Box2 b, Vector2 uvTl, Vector2 uvTr, Vector2 uvBr, Vector2 uvBl)
    {
        var slab = e.NCSlab!;
        var clearance = MathF.Max(slab.Clearance, 0f);
        var height = MathF.Max(slab.Height - clearance, 0.02f);
        var z = e.Z + clearance + height;
        var turn = e.NCVoxelRotation;
        Vector3 Corner(float x, float y) => new(pos + turn.RotateVec(new Vector2(x, y)), z);

        // the wheels are drawn first, so the body covers the part of them under it
        if (slab.Wheels)
            NCAddWheels(ref e, slab);

        var savedZ = e.Z;
        e.Z += clearance;
        var drawn = NCTryAddVoxelCard(ref e,
            Corner(b.Left, b.Top), Corner(b.Right, b.Top), Corner(b.Right, b.Bottom), Corner(b.Left, b.Bottom),
            uvTl, uvTr, uvBr, uvBl, pos, Vector3.UnitZ, height, NCSlabMaxPixels);
        e.Z = savedZ;

        if (drawn && clearance > 0f && _fxShadows && !_curTranslucent && e.Distance2 < ShadowRange * ShadowRange)
            AddShadow(ref e);
        return drawn;
    }

    /// <summary>
    ///     The wheels of the car's handling, where the physics has them, as dark boxes standing on the floor; the steered
    ///     ones turn with the steering the drive replicates.
    /// </summary>
    private void NCAddWheels(ref EntityDraw3D e, NCRender3DSlabPrototype slab)
    {
        if (!_entMan.TryGetComponent(e.Uid, out NCVehicleDriveComponent? drive) ||
            !_protos.TryIndex(drive.Handling, out var handling))
        {
            return;
        }

        var turn = e.NCVoxelRotation;
        var zb = e.Z;
        var zt = e.Z + MathF.Max(slab.WheelHeight, 0.02f);
        var halfL = slab.WheelLength * 0.5f;
        var halfW = slab.WheelWidth * 0.5f;
        var cam = new Vector2(_camPos3.X, _camPos3.Y);
        var uv = Vector2.Zero;
        var outline = _curOutline;
        _curOutline = false;

        foreach (var wheel in handling.Wheels)
        {
            var heading = turn + new Angle(wheel.Steered ? drive.Steering * handling.SteeringAngle : 0f);
            var fwd = heading.RotateVec(Vector2.UnitY);
            var side = new Vector2(fwd.Y, -fwd.X);
            var c = e.Pos + turn.RotateVec(wheel.Position);

            var fl = c + fwd * halfL - side * halfW;
            var fr = c + fwd * halfL + side * halfW;
            var bl = c - fwd * halfL - side * halfW;
            var br = c - fwd * halfL + side * halfW;

            void Face(Vector2 a, Vector2 bb, Vector2 normal)
            {
                if (Vector2.Dot(cam - (a + bb) * 0.5f, normal) <= 0f)
                    return;
                AddQuad(new Vector3(a, zt), new Vector3(bb, zt), new Vector3(bb, zb), new Vector3(a, zb),
                    uv, uv, uv, uv, c, alpha: NCWheelAlpha, pick: false, kind: 2f, sortBias: NCVoxelSortBias * 4f);
            }

            Face(fr, br, side);
            Face(bl, fl, -side);
            Face(fl, fr, fwd);
            Face(br, bl, -fwd);
            if (_camPos3.Z > zt)
            {
                AddQuad(new Vector3(bl, zt), new Vector3(br, zt), new Vector3(fr, zt), new Vector3(fl, zt),
                    uv, uv, uv, uv, c, alpha: NCWheelTreadAlpha, pick: false, kind: 2f, sortBias: NCVoxelSortBias * 4f);
            }
        }

        _curOutline = outline;
    }
}
