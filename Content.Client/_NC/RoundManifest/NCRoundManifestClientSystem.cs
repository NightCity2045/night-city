// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Content.Client.RoundEnd;
using Content.Shared._NC.RoundManifest;
using Robust.Client.UserInterface;

namespace Content.Client._NC.RoundManifest;

/// <summary>
/// Adds the Night City manifest tabs to the round-end window: economy, streets, services, obituary and the
/// player's own round. The manifest and the window can arrive in either order.
/// </summary>
public sealed partial class NCRoundManifestClientSystem : EntitySystem
{
    [Dependency] private IUserInterfaceManager _ui = default!;
    [Dependency] private Robust.Shared.Prototypes.IPrototypeManager _prototypes = default!;

    private NCRoundManifestEvent? _manifest;
    private RoundEndSummaryWindow? _filled;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeNetworkEvent<NCRoundManifestEvent>(OnManifest);
        _ui.GetUIController<RoundEndSummaryUIController>().WindowOpened += OnWindowOpened;
    }

    public override void Shutdown()
    {
        base.Shutdown();
        _ui.GetUIController<RoundEndSummaryUIController>().WindowOpened -= OnWindowOpened;
    }

    private void OnManifest(NCRoundManifestEvent args)
    {
        _manifest = args;
        if (_ui.GetUIController<RoundEndSummaryUIController>().Window is { } window)
            Fill(window);
    }

    private void OnWindowOpened(RoundEndSummaryWindow window)
    {
        Fill(window);
    }

    private void Fill(RoundEndSummaryWindow window)
    {
        if (_manifest == null || _manifest.RoundId != window.RoundId || _filled == window)
            return;

        _filled = window;
        var tabs = new NCRoundManifestTabs(_prototypes);
        window.AddToSummary(tabs.Summary(_manifest));
        foreach (var tab in tabs.Build(_manifest))
            window.AddTab(tab);
    }
}
