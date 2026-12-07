// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Shared._NC.Vehicle;
using Content.Shared._NC.Vehicle.Components;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;

namespace Content.Server._NC.Vehicle;

/// <summary>
/// One PVS-scoped engine loop per running chassis and one siren loop per switched-on light bar, released on
/// shutdown or component removal.
/// </summary>
public sealed partial class NCVehicleAudioSystem : EntitySystem
{
    [Dependency] private SharedAudioSystem _audio = default!;
    private readonly Dictionary<EntityUid, EntityUid> _loops = new();
    private readonly Dictionary<EntityUid, EntityUid> _sirens = new();

    public override void Initialize()
    {
        SubscribeLocalEvent<NCVehicleDriveComponent, NCVehicleMaintenanceEvent>(OnMaintenance);
        SubscribeLocalEvent<NCVehicleAccessoriesComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<NCVehicleAccessoriesComponent, NCVehicleDriveShutdownEvent>(OnDriveShutdown);
        SubscribeLocalEvent<NCVehicleSirenComponent, NCVehicleSirenChangedEvent>(OnSirenChanged);
        SubscribeLocalEvent<NCVehicleSirenComponent, ComponentShutdown>(OnSirenShutdown);
    }

    private void OnSirenChanged(Entity<NCVehicleSirenComponent> ent, ref NCVehicleSirenChangedEvent args)
    {
        StopSiren(ent);
        if (!args.Active)
            return;
        if (_audio.PlayPvs(ent.Comp.Sound, ent.Owner, ent.Comp.Sound.Params.WithLoop(true)) is { } played)
            _sirens[ent] = played.Entity;
    }

    private void OnSirenShutdown(Entity<NCVehicleSirenComponent> ent, ref ComponentShutdown args) => StopSiren(ent);

    private void StopSiren(EntityUid uid)
    {
        if (_sirens.Remove(uid, out var loop))
            _audio.Stop(loop);
    }

    private void OnMaintenance(Entity<NCVehicleDriveComponent> ent, ref NCVehicleMaintenanceEvent args)
    {
        // A car with a recorded engine sound is played by the client from its RPM.
        if (!ent.Comp.EngineRunning || HasComp<NCVehicleEngineSoundComponent>(ent) ||
            !TryComp<NCVehicleAccessoriesComponent>(ent, out var accessories))
        {
            Stop(ent);
            return;
        }
        if (!_loops.TryGetValue(ent, out var loop) || TerminatingOrDeleted(loop))
        {
            var played = _audio.PlayPvs(accessories.IdleSound, ent.Owner, AudioParams.Default.WithLoop(true));
            if (played == null)
                return;
            loop = played.Value.Entity;
            _loops[ent] = loop;
        }
        _audio.SetVolume(loop, accessories.IdleVolume + (accessories.LoadVolume - accessories.IdleVolume) * ent.Comp.Throttle);
    }

    private void OnShutdown(Entity<NCVehicleAccessoriesComponent> ent, ref ComponentShutdown args) => Stop(ent);
    private void OnDriveShutdown(Entity<NCVehicleAccessoriesComponent> ent, ref NCVehicleDriveShutdownEvent args) => Stop(ent);
    private void Stop(EntityUid uid)
    {
        if (_loops.Remove(uid, out var loop))
            _audio.Stop(loop);
    }
}
