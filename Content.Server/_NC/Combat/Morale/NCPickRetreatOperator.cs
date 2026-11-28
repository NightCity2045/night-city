// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using Content.Server.NPC;
using Content.Server.NPC.HTN.PrimitiveTasks;
using Content.Server.NPC.Pathfinding;
using Robust.Shared.Map;

namespace Content.Server._NC.Combat.Morale;

/// <summary>
/// Picks a reachable spot away from the NPC's threat and stores it with its path for a following MoveTo.
/// Fails when no threat is close, so a retreating NPC goes back to shooting once it has room.
/// </summary>
public sealed partial class NCPickRetreatOperator : HTNOperator
{
    private static readonly float[] Angles = [0f, 35f, -35f, 70f, -70f, 110f, -110f];

    private NCMoraleSystem _morale = default!;
    private PathfindingSystem _pathfinding = default!;
    private SharedTransformSystem _transform = default!;

    /// <summary>Multiplies the morale's retreat distance, both for how close a threat counts and how far to run.</summary>
    [DataField]
    public float DistanceMultiplier = 1f;

    [DataField]
    public string TargetCoordinates = "TargetCoordinates";

    [DataField]
    public string PathfindKey = NPCBlackboard.PathfindKey;

    public override void Initialize(IEntitySystemManager sysManager)
    {
        base.Initialize(sysManager);
        _morale = sysManager.GetEntitySystem<NCMoraleSystem>();
        _pathfinding = sysManager.GetEntitySystem<PathfindingSystem>();
        _transform = sysManager.GetEntitySystem<SharedTransformSystem>();
    }

    public override async Task<(bool Valid, Dictionary<string, object>? Effects)> Plan(NPCBlackboard blackboard,
        CancellationToken cancelToken)
    {
        var owner = blackboard.GetValue<EntityUid>(NPCBlackboard.Owner);
        if (!_morale.TryGetMorale(owner, out var morale))
            return (false, null);

        var distance = morale.Comp.RetreatDistance * DistanceMultiplier;
        if (_morale.GetThreat(morale, distance) is not { } threat)
            return (false, null);

        var start = _transform.GetMoverCoordinates(owner);
        var away = GetAwayDirection(start, threat);
        foreach (var step in new[] { distance, distance * 0.6f })
        {
            foreach (var angle in Angles)
            {
                var offset = new Angle(MathHelper.DegreesToRadians(angle)).RotateVec(away) * step;
                var end = start.Offset(offset);
                var path = await _pathfinding.GetPath(owner, start, end, 1f, cancelToken,
                    _pathfinding.GetFlags(blackboard));
                if (path.Result != PathResult.Path)
                    continue;

                return (true, new Dictionary<string, object>
                {
                    { TargetCoordinates, end },
                    { PathfindKey, path },
                });
            }
        }

        return (false, null);
    }

    /// <summary>The direction from the threat to the NPC, in the NPC's parent frame.</summary>
    private Vector2 GetAwayDirection(EntityCoordinates start, EntityUid threat)
    {
        var local = _transform.WithEntityId(_transform.GetMoverCoordinates(threat), start.EntityId);
        var away = start.Position - local.Position;
        return away.LengthSquared() > 0.01f ? Vector2.Normalize(away) : new Vector2(0f, 1f);
    }
}
