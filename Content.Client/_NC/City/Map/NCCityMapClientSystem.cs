// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Globalization;
using System.IO;
using System.Numerics;
using Content.Shared._NC.City.Map;
using Content.Shared.Input;
using Robust.Client.Player;
using Robust.Shared.ContentPack;
using Robust.Shared.Input.Binding;
using Robust.Shared.Utility;

namespace Content.Client._NC.City.Map;

/// <summary>
/// NC: Opens the city map window from its keybind, feeds it the server's cartography and live position, and
/// forwards admin markup edits to the server. The player's own marks are kept on their machine (user data),
/// one file for every city network.
/// </summary>
public sealed partial class NCCityMapClientSystem : EntitySystem
{
    public const int MaximumMarks = 100;
    public const int MaximumMarkLength = 40;
    private static readonly ResPath MarksPath = new("/nc_city_map_marks.txt");

    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private IResourceManager _resources = default!;

    private NCCityMapWindow? _window;
    private List<NCCityMapMark>? _marks;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeNetworkEvent<NCCityMapSnapshotEvent>(OnSnapshot);
        SubscribeNetworkEvent<NCCityMapTrackingEvent>(OnTracking);
        SubscribeNetworkEvent<NCCityMapEditResultEvent>(OnEditResult);

        // The bind must handle the input: an unhandled key function is sent to the server as a predicted input
        // command and replayed on every prediction tick until acknowledged, which would toggle the window repeatedly.
        CommandBinds.Builder
            .Bind(ContentKeyFunctions.NCOpenCityMap, InputCmdHandler.FromDelegate(_ => ToggleWindow()))
            .Register<NCCityMapClientSystem>();
    }

    public override void Shutdown()
    {
        base.Shutdown();
        CommandBinds.Unregister<NCCityMapClientSystem>();
        _window?.Close();
        _window = null;
    }

    public void ToggleWindow()
    {
        if (_window is { IsOpen: true })
        {
            _window.Close();
            return;
        }

        if (_player.LocalEntity is not { } user)
            return;

        _window = new NCCityMapWindow();
        EntityManager.System<Content.Client._NC.Hints.NCHintClientSystem>().Show("NCHintMap"); // NC
        _window.OnClose += OnWindowClosed;
        _window.OnNameBuilding += (position, name) => RaiseNetworkEvent(new NCCityMapNameBuildingRequestEvent(position, name));
        _window.OnSaveDistrict += (id, name, vertices) => RaiseNetworkEvent(new NCCityMapSaveDistrictRequestEvent(id, name, vertices));
        _window.OnDeleteDistrict += id => RaiseNetworkEvent(new NCCityMapDeleteDistrictRequestEvent(id));
        _window.OnMarksChanged += SaveMarks;
        _window.SetMarks(_marks ??= LoadMarks());
        _window.SetSource(CompOrNull<TransformComponent>(user)?.GridUid);
        _window.OpenCentered();
        RaiseNetworkEvent(new NCCityMapOpenRequestEvent());
    }

    private void OnWindowClosed()
    {
        _window = null;
        RaiseNetworkEvent(new NCCityMapCloseRequestEvent());
    }

    private void OnSnapshot(NCCityMapSnapshotEvent args)
    {
        if (_window == null)
            return;

        _window.SetSource(_player.LocalEntity is { } user ? CompOrNull<TransformComponent>(user)?.GridUid : null);
        _window.ApplySnapshot(args);
    }

    private void OnEditResult(NCCityMapEditResultEvent args)
    {
        _window?.ShowEditResult(args);
    }

    private void OnTracking(NCCityMapTrackingEvent args)
    {
        if (_window == null)
            return;

        _window.SetSource(_player.LocalEntity is { } user ? CompOrNull<TransformComponent>(user)?.GridUid : null);
        _window.ApplyTracking(args);
    }

    #region Own marks

    private List<NCCityMapMark> LoadMarks()
    {
        var marks = new List<NCCityMapMark>();
        try
        {
            if (!_resources.UserData.Exists(MarksPath))
                return marks;

            using var reader = _resources.UserData.OpenText(MarksPath);
            while (reader.ReadLine() is { } line && marks.Count < MaximumMarks)
            {
                var parts = line.Split('\t');
                if (parts.Length != 5 ||
                    !int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var z) ||
                    !float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var x) ||
                    !float.TryParse(parts[3], NumberStyles.Float, CultureInfo.InvariantCulture, out var y))
                {
                    continue;
                }

                marks.Add(new NCCityMapMark(parts[0], z, new Vector2(x, y), parts[4]));
            }
        }
        catch (Exception exception)
        {
            Log.Warning($"Could not read the city map marks: {exception.Message}");
        }

        return marks;
    }

    private void SaveMarks()
    {
        if (_marks == null)
            return;

        try
        {
            using var writer = _resources.UserData.OpenWriteText(MarksPath);
            foreach (var mark in _marks)
            {
                var label = mark.Label.Replace('\t', ' ').Replace('\n', ' ').Replace('\r', ' ');
                // An explicit array: the params-span overload would use an InlineArray the sandbox rejects.
                writer.WriteLine(string.Join('\t', new[]
                {
                    mark.NetworkId.ToString(),
                    mark.Z.ToString(CultureInfo.InvariantCulture),
                    mark.Position.X.ToString("0.##", CultureInfo.InvariantCulture),
                    mark.Position.Y.ToString("0.##", CultureInfo.InvariantCulture),
                    label,
                }));
            }
        }
        catch (Exception exception)
        {
            Log.Warning($"Could not save the city map marks: {exception.Message}");
        }
    }

    #endregion
}
