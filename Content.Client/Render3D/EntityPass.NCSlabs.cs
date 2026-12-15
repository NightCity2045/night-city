// NC: vehicle slabs. Cars and AV hulls are drawn from above in the 2D game and turn freely, so a standing card (which
// turned to face the camera) showed them as a cut-out on its edge. The ones an ncRender3DSlab prototype names are laid
// flat at their roof height and extruded down to the floor with the voxel strips (EntityPass.NCVoxels.cs): the roof is
// the sprite and the sides follow its outline, the semi-transparent shadow layer is cut away by the alpha test.
using System.Numerics;
using Content.Shared._NC.Render3D;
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

    private bool NCAddSlab(ref EntityDraw3D e, Vector2 pos, Box2 b, Vector2 uvTl, Vector2 uvTr, Vector2 uvBr, Vector2 uvBl)
    {
        var height = MathF.Max(e.NCSlab!.Height, 0.02f);
        var z = e.Z + height;
        var turn = e.NCVoxelRotation;
        Vector3 Corner(float x, float y) => new(pos + turn.RotateVec(new Vector2(x, y)), z);

        return NCTryAddVoxelCard(ref e,
            Corner(b.Left, b.Top), Corner(b.Right, b.Top), Corner(b.Right, b.Bottom), Corner(b.Left, b.Bottom),
            uvTl, uvTr, uvBr, uvBl, pos, Vector3.UnitZ, height, NCSlabMaxPixels);
    }
}
