// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using System.Numerics;
using Content.Shared._NC.Corporations.Supply;
using Robust.Client.GameObjects;
using Robust.Shared.Timing;

namespace Content.Client._NC.Corporations;

/// <summary>
/// Animates the cargo AV: it comes down from above the pad growing out of the sky, hovers while it waits to be
/// unloaded, and climbs away. The shadow stays on the pad and sharpens as the AV gets closer.
/// </summary>
public sealed partial class NCCorpSupplyShipVisualSystem : EntitySystem
{
    /// <summary>How high above the pad, in tiles, the AV appears and disappears.</summary>
    private const float FlightHeight = 9f;

    private static readonly NCCorpSupplyVisualLayers[] FlyingLayers =
    [
        NCCorpSupplyVisualLayers.Body,
        NCCorpSupplyVisualLayers.Livery,
        NCCorpSupplyVisualLayers.Fans,
        NCCorpSupplyVisualLayers.Doors,
        NCCorpSupplyVisualLayers.Glow,
        NCCorpSupplyVisualLayers.Lights,
    ];

    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SpriteSystem _sprite = default!;

    public override void FrameUpdate(float frameTime)
    {
        base.FrameUpdate(frameTime);
        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<NCCorpSupplyShipComponent, SpriteComponent>();
        while (query.MoveNext(out var uid, out var ship, out var sprite))
        {
            // Height: 1 is high in the sky, 0 is on the pad.
            var height = ship.Phase switch
            {
                NCCorpSupplyShipPhase.Arriving => 1f - Ease(Progress(now, ship.PhaseStart, NCCorpSupplyShipComponent.ArrivalTime)),
                NCCorpSupplyShipPhase.Departing => Ease(Progress(now, ship.PhaseStart, NCCorpSupplyShipComponent.DepartureTime)),
                _ => 0f,
            };

            // A slow hover while it waits on the pad.
            var hover = ship.Phase is NCCorpSupplyShipPhase.Landed or NCCorpSupplyShipPhase.Unloading
                ? MathF.Sin((float) (now - ship.PhaseStart).TotalSeconds * 1.6f) * 0.04f
                : 0f;

            var ent = (uid, sprite);
            var lift = new Vector2(0f, height * FlightHeight + 0.12f + hover);
            var scale = Vector2.One * (1f + height * 0.5f);
            var alpha = 1f - height * 0.85f;
            foreach (var layer in FlyingLayers)
            {
                if (!_sprite.LayerMapTryGet(ent, layer, out var index, false))
                    continue;

                _sprite.LayerSetOffset(ent, index, lift);
                _sprite.LayerSetScale(ent, index, scale);
                var color = sprite[index].Color;
                _sprite.LayerSetColor(ent, index, color.WithAlpha(alpha));
            }

            // Fans spin up in flight and idle on the pad; the cargo doors stand open while it unloads.
            var flying = ship.Phase is NCCorpSupplyShipPhase.Arriving or NCCorpSupplyShipPhase.Departing;
            SetState(ent, NCCorpSupplyVisualLayers.Fans, flying ? "fans" : "fans-idle");
            _sprite.LayerSetVisible(ent, NCCorpSupplyVisualLayers.Doors, ship.Phase == NCCorpSupplyShipPhase.Unloading);

            // Downwash raises dust from the pad when the AV is close to it.
            var dust = flying ? Math.Clamp(1f - height / 0.6f, 0f, 1f) : 0f;
            _sprite.LayerSetVisible(ent, NCCorpSupplyVisualLayers.Dust, dust > 0f);
            _sprite.LayerSetColor(ent, NCCorpSupplyVisualLayers.Dust, Color.White.WithAlpha(dust));
            _sprite.LayerSetScale(ent, NCCorpSupplyVisualLayers.Dust, Vector2.One * (0.8f + dust * 0.4f));

            _sprite.LayerSetScale(ent, NCCorpSupplyVisualLayers.Shadow, Vector2.One * (1f - height * 0.4f));
            _sprite.LayerSetColor(ent, NCCorpSupplyVisualLayers.Shadow, Color.White.WithAlpha(1f - height * 0.9f));
        }
    }

    private void SetState(Entity<SpriteComponent> ent, NCCorpSupplyVisualLayers key, string state)
    {
        if (!_sprite.LayerMapTryGet(ent.AsNullable(), key, out var index, false) ||
            ent.Comp[index] is not SpriteComponent.Layer layer ||
            layer.State.Name == state)
        {
            return;
        }

        _sprite.LayerSetRsiState(ent.AsNullable(), index, state);
    }

    private static float Progress(TimeSpan now, TimeSpan start, TimeSpan duration)
    {
        return Math.Clamp((float) ((now - start).TotalSeconds / duration.TotalSeconds), 0f, 1f);
    }

    /// <summary>Slows down near the pad.</summary>
    private static float Ease(float t)
    {
        return 1f - (1f - t) * (1f - t);
    }
}
