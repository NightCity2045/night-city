// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Shared._NC.Vehicle.Components;
using Content.Shared._NC.Vehicle.Prototypes;
using Robust.Client.Audio;
using Robust.Client.Graphics;
using Robust.Client.Player;
using Robust.Client.ResourceManagement;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Sources;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Client._NC.Vehicle;

/// <summary>
/// Engine sound. Every running car near the player plays a loop per recorded engine speed of its
/// <see cref="NCVehicleEngineSoundPrototype"/>; each frame the two loops around the networked RPM are blended with an
/// equal-power crossfade and pitched to the exact speed, louder with throttle and RPM. The people in the car hear the
/// interior recordings, everyone else the exterior ones. When the engine stops, the stop sound plays.
/// </summary>
/// <remarks>
/// The loops are the audio manager's own sources rather than audio entities, because their pitch has to follow the
/// engine every frame; this system places the exterior ones at the car and mutes them off the listener's map.
/// </remarks>
public sealed partial class NCVehicleEngineAudioSystem : EntitySystem
{
    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private IAudioManager _audioManager = default!;
    [Dependency] private IResourceCache _resources = default!;
    [Dependency] private IEyeManager _eye = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    private sealed class Engine
    {
        public bool Running;
        public bool Interior;
        public readonly List<IAudioSource> Loops = new();
    }

    private readonly Dictionary<EntityUid, Engine> _engines = new();
    private readonly HashSet<EntityUid> _seen = new();
    private readonly List<EntityUid> _gone = new();

    public override void Shutdown()
    {
        base.Shutdown();
        foreach (var engine in _engines.Values)
            StopLoops(engine);
        _engines.Clear();
    }

    public override void FrameUpdate(float frameTime)
    {
        base.FrameUpdate(frameTime);
        _seen.Clear();
        var local = _player.LocalEntity;
        var occupant = CompOrNull<NCVehicleOccupantComponent>(local);

        var query = EntityQueryEnumerator<NCVehicleDriveComponent, NCVehicleEngineSoundComponent>();
        while (query.MoveNext(out var uid, out var drive, out var sound))
        {
            if (!_prototypes.TryIndex(sound.Sound, out var profile))
                continue;

            _seen.Add(uid);
            if (!_engines.TryGetValue(uid, out var engine))
                _engines[uid] = engine = new Engine();

            var interior = local == drive.Driver || occupant?.Vehicle == uid;
            if (engine.Running && !drive.EngineRunning)
            {
                StopLoops(engine);
                PlayStop(uid, profile, engine.Interior);
            }

            engine.Running = drive.EngineRunning;
            if (!drive.EngineRunning)
                continue;

            if (engine.Interior != interior || engine.Loops.Count == 0)
            {
                StopLoops(engine);
                engine.Interior = interior;
                StartLoops(uid, profile, engine);
            }

            Mix(uid, engine, profile, drive.EngineRpm, drive.Throttle);
        }

        // Cars that left view or were deleted go quiet without a stop sound.
        _gone.Clear();
        foreach (var uid in _engines.Keys)
        {
            if (!_seen.Contains(uid))
                _gone.Add(uid);
        }

        foreach (var uid in _gone)
        {
            StopLoops(_engines[uid]);
            _engines.Remove(uid);
        }
    }

    private void StartLoops(EntityUid car, NCVehicleEngineSoundPrototype profile, Engine engine)
    {
        var layers = engine.Interior ? profile.Interior : profile.Exterior;
        foreach (var layer in layers)
        {
            if (layer.Sound is not SoundPathSpecifier path ||
                !_resources.TryGetResource<AudioResource>(path.Path, out var resource) ||
                _audioManager.CreateAudioSource(resource) is not { } source)
            {
                StopLoops(engine);
                return;
            }

            source.Looping = true;
            source.Global = engine.Interior;
            source.Gain = 0f;
            source.ReferenceDistance = 1f;
            source.RolloffFactor = 1f;
            source.MaxDistance = profile.Range;
            source.StartPlaying();
            engine.Loops.Add(source);
        }
    }

    private void StopLoops(Engine engine)
    {
        foreach (var loop in engine.Loops)
        {
            loop.StopPlaying();
            loop.Dispose();
        }

        engine.Loops.Clear();
    }

    private void PlayStop(EntityUid car, NCVehicleEngineSoundPrototype profile, bool interior)
    {
        var sound = interior ? profile.StopInterior ?? profile.StopExterior : profile.StopExterior;
        if (sound == null)
            return;

        var audioParams = sound.Params.WithMaxDistance(profile.Range);
        if (interior)
            _audio.PlayGlobal(sound, Filter.Local(), false, audioParams);
        else
            _audio.PlayEntity(sound, Filter.Local(), car, false, audioParams);
    }

    /// <summary>Blends the two loops recorded nearest the engine speed and pitches every audible loop to it.</summary>
    private void Mix(EntityUid car, Engine engine, NCVehicleEngineSoundPrototype profile, float rpm, float throttle)
    {
        var layers = engine.Interior ? profile.Interior : profile.Exterior;
        if (layers.Count == 0 || engine.Loops.Count != layers.Count)
            return;

        // Outside the car the engine is heard where the car is, and not at all from another map (Z-level).
        var audible = true;
        if (!engine.Interior)
        {
            var at = _transform.GetMapCoordinates(car);
            audible = at.MapId == _eye.CurrentEye.Position.MapId;
            foreach (var loop in engine.Loops)
                loop.Position = at.Position;
        }

        // Which pair of loops the RPM falls between, and how far along.
        var upper = 0;
        while (upper < layers.Count && layers[upper].Rpm < rpm)
            upper++;

        int lower;
        float blend;
        if (upper == 0)
        {
            lower = 0;
            blend = 0f;
        }
        else if (upper >= layers.Count)
        {
            lower = upper = layers.Count - 1;
            blend = 0f;
        }
        else
        {
            lower = upper - 1;
            blend = (rpm - layers[lower].Rpm) / Math.Max(1f, layers[upper].Rpm - layers[lower].Rpm);
        }

        var top = layers[^1].Rpm;
        var bottom = layers[0].Rpm;
        var speed = Math.Clamp((rpm - bottom) / Math.Max(1f, top - bottom), 0f, 1f);
        var level = profile.IdleVolume + profile.LoadVolume * Math.Clamp(throttle, 0f, 1f) +
                    profile.RpmVolume * speed + (engine.Interior ? profile.InteriorVolume : 0f);

        for (var i = 0; i < layers.Count; i++)
        {
            var loop = engine.Loops[i];
            var weight = i == lower && i == upper ? 1f
                : i == lower ? MathF.Cos(blend * MathF.PI / 2f)
                : i == upper ? MathF.Sin(blend * MathF.PI / 2f)
                : 0f;

            loop.Gain = audible && weight > 0.001f ? weight * MathF.Pow(10f, level / 20f) : 0f;
            loop.Pitch = Math.Clamp(Math.Max(rpm, 1f) / layers[i].Rpm, profile.MinPitch, profile.MaxPitch);
        }
    }
}
