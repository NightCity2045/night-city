// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Shared._NC.Fixers;
using Robust.Client.Player;

namespace Content.Client._NC.Fixers;

/// <summary>Opens the local player's own mission window from its action and keeps it current.</summary>
public sealed partial class NCMissionInfoSystem : EntitySystem
{
    [Dependency] private IPlayerManager _player = default!;

    private NCMissionInfoWindow? _window;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<NCActiveMissionComponent, NCOpenMissionInfoEvent>(OnOpen);
        SubscribeLocalEvent<NCActiveMissionComponent, AfterAutoHandleStateEvent>(OnState);
        SubscribeLocalEvent<NCActiveMissionComponent, ComponentRemove>(OnRemove);
    }

    public override void Shutdown()
    {
        base.Shutdown();
        _window?.Close();
    }

    private void OnOpen(Entity<NCActiveMissionComponent> ent, ref NCOpenMissionInfoEvent args)
    {
        if (args.Handled || _player.LocalEntity != ent.Owner)
            return;
        args.Handled = true;

        if (_window is { IsOpen: true })
        {
            _window.Close();
            return;
        }

        _window ??= CreateWindow();
        _window.UpdateState(ent.Comp);
        _window.OpenCentered();
    }

    private void OnState(Entity<NCActiveMissionComponent> ent, ref AfterAutoHandleStateEvent args)
    {
        if (_player.LocalEntity == ent.Owner && _window is { IsOpen: true })
            _window.UpdateState(ent.Comp);
    }

    private void OnRemove(Entity<NCActiveMissionComponent> ent, ref ComponentRemove args)
    {
        if (_player.LocalEntity == ent.Owner && _window is { IsOpen: true })
            _window.UpdateState(null);
    }

    private NCMissionInfoWindow CreateWindow()
    {
        var window = new NCMissionInfoWindow();
        window.OnClose += () => _window = null;
        return window;
    }
}
