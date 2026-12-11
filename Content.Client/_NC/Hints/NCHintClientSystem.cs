// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Content.Shared._NC.Hints;
using Content.Shared.CCVar;
using Robust.Client.Input;
using Robust.Client.Player;
using Robust.Client.UserInterface;
using Robust.Shared.Configuration;
using Robust.Shared.Input;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;
using static Robust.Client.UserInterface.Controls.LayoutContainer;

namespace Content.Client._NC.Hints;

/// <summary>
/// NC: shows the new-player hint cards one at a time in a corner of the screen, never twice, with no timer on the
/// player. On first join it asks once whether hints are wanted. Hints come from the server (<see cref="NCHintShowEvent"/>)
/// or from client-side actions through <see cref="Show"/>.
/// </summary>
public sealed partial class NCHintClientSystem : EntitySystem
{
    private static readonly TimeSpan CardTime = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan CardGap = TimeSpan.FromSeconds(1);

    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IInputManager _input = default!;
    [Dependency] private IUserInterfaceManager _ui = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private IGameTiming _timing = default!;

    private readonly Queue<string> _queue = new();
    private NCHintToast? _toast;
    private NCHintsAskWindow? _ask;
    private TimeSpan _hideAt;
    private TimeSpan _nextAt;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeNetworkEvent<NCHintShowEvent>(OnShow);
        SubscribeLocalEvent<LocalPlayerAttachedEvent>(OnAttached);
    }

    public override void Shutdown()
    {
        base.Shutdown();
        _toast?.Orphan();
        _toast = null;
        _ask?.Close();
        _ask = null;
    }

    /// <summary>Queues a hint for the player. Nothing happens when hints are off or the hint was already shown.</summary>
    public void Show(string hint)
    {
        if (_cfg.GetCVar(CCVars.NCHintsAsked) && !_cfg.GetCVar(CCVars.NCHintsEnabled))
            return;

        if (!_prototypes.HasIndex<NCHintPrototype>(hint) || NCHintSeenStore.Contains(hint) || _queue.Contains(hint))
            return;

        _queue.Enqueue(hint);
    }

    private void OnShow(NCHintShowEvent args) => Show(args.Hint);

    private void OnAttached(LocalPlayerAttachedEvent args)
    {
        if (_cfg.GetCVar(CCVars.NCHintsAsked) || _ask != null)
            return;

        _ask = new NCHintsAskWindow();
        _ask.OnAnswer += enabled =>
        {
            _cfg.SetCVar(CCVars.NCHintsEnabled, enabled);
            _cfg.SetCVar(CCVars.NCHintsAsked, true);
            _cfg.SaveToFile();
            _ask = null;
            if (!enabled)
                _queue.Clear();
        };
        _ask.OpenCentered();
    }

    public override void FrameUpdate(float frameTime)
    {
        base.FrameUpdate(frameTime);

        var now = _timing.RealTime;
        if (_toast != null)
        {
            if (now < _hideAt)
                return;

            _toast.Orphan();
            _toast = null;
            _nextAt = now + CardGap;
        }

        // Nothing is shown until the first-join question is answered, and never over it.
        if (_queue.Count == 0 || now < _nextAt || !_cfg.GetCVar(CCVars.NCHintsAsked))
            return;

        var id = _queue.Dequeue();
        if (!_prototypes.TryIndex<NCHintPrototype>(id, out var hint) || NCHintSeenStore.Contains(id))
            return;

        var arguments = new List<(string, object)>();
        foreach (var (name, function) in hint.Keys)
        {
            var key = _input.TryGetKeyBinding(new BoundKeyFunction(function), out var binding)
                ? binding.GetKeyString()
                : Loc.GetString("nc-hint-key-unbound");
            arguments.Add((name, key));
        }

        _toast = new NCHintToast(Loc.GetString(hint.Title), Loc.GetString(hint.Text, arguments.ToArray()));
        _ui.WindowRoot.AddChild(_toast);
        SetAnchorPreset(_toast, LayoutPreset.TopLeft);
        SetMarginLeft(_toast, 14);
        SetMarginTop(_toast, 180);
        SetGrowHorizontal(_toast, GrowDirection.End);
        _hideAt = now + CardTime;
        NCHintSeenStore.Add(id);
    }
}
