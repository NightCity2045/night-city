// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.IO;
using System.Numerics;
using Content.Client.Viewport;
using Content.Shared._NC.News;
using Robust.Client.Graphics;
using Robust.Shared.Graphics;
using Robust.Client.State;
using Robust.Shared.Timing;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace Content.Client._NC.News;

/// <summary>
/// Press photographs on the client: renders the frame the server asks for out of what the player sees and uploads it,
/// keeps the pictures it has seen for the round and shows them in the photograph viewer.
/// </summary>
public sealed partial class NCPhotoSystem : EntitySystem
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(2);

    /// <summary>Pictures are pixel art: drawn larger, their pixels stay square instead of blurring.</summary>
    private static readonly TextureLoadParameters Sharp = new()
    {
        SampleParameters = new TextureSampleParameters { Filter = false },
        Srgb = true,
    };

    [Dependency] private IStateManager _states = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    private readonly Dictionary<int, Texture?> _pictures = new();
    private readonly Dictionary<int, TimeSpan> _requested = new();
    private NCPhotoWindow? _window;

    /// <summary>Raised when a picture arrives, for anything else showing photographs.</summary>
    public event Action<int>? PictureArrived;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeNetworkEvent<NCPhotoCaptureRequestEvent>(OnCaptureRequest);
        SubscribeNetworkEvent<NCPhotoDataEvent>(OnData);
        SubscribeNetworkEvent<NCPhotoShowEvent>(OnShow);
    }

    public override void Shutdown()
    {
        base.Shutdown();
        _window?.Close();
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        if (_window is not { IsOpen: true } window || window.PhotoId is not { } id || _pictures.ContainsKey(id))
            return;

        // Still developing: ask again now and then.
        Request(id);
    }

    /// <summary>The picture of a photograph if it is here; asks the server for it otherwise.</summary>
    public Texture? GetPicture(int id)
    {
        if (_pictures.TryGetValue(id, out var texture))
            return texture;

        Request(id);
        return null;
    }

    private void Request(int id)
    {
        var now = _timing.RealTime;
        if (_requested.TryGetValue(id, out var at) && now - at < RetryDelay)
            return;

        _requested[id] = now;
        RaiseNetworkEvent(new NCPhotoRequestEvent(id));
    }

    #region Capture

    private void OnCaptureRequest(NCPhotoCaptureRequestEvent message)
    {
        if (_states.CurrentState is not IMainViewportState game)
            return;

        var viewport = game.Viewport.Viewport;
        var center = _transform.ToMapCoordinates(GetCoordinates(message.Center));
        var half = message.Frame / 2f;
        viewport.Screenshot(source =>
        {
            using (source)
            {
                // World corners of the frame to pixels of the rendered world (the viewport's own texture, no UI).
                if (!Matrix3x2.Invert(viewport.GetLocalToScreenMatrix(), out var screenToLocal))
                    return;

                var worldToPixel = viewport.GetWorldToScreenMatrix() * screenToLocal;
                var min = new Vector2(float.MaxValue);
                var max = new Vector2(float.MinValue);
                foreach (var corner in new[]
                         {
                             center.Position + new Vector2(-half.X, -half.Y), center.Position + new Vector2(half.X, -half.Y),
                             center.Position + new Vector2(-half.X, half.Y), center.Position + new Vector2(half.X, half.Y),
                         })
                {
                    var pixel = Vector2.Transform(corner, worldToPixel);
                    min = Vector2.Min(min, pixel);
                    max = Vector2.Max(max, pixel);
                }

                var left = Math.Clamp((int) MathF.Floor(min.X), 0, source.Width - 1);
                var top = Math.Clamp((int) MathF.Floor(min.Y), 0, source.Height - 1);
                var right = Math.Clamp((int) MathF.Ceiling(max.X), left + 1, source.Width);
                var bottom = Math.Clamp((int) MathF.Ceiling(max.Y), top + 1, source.Height);

                // The frame keeps the pixels it was rendered with: no rescaling, and PNG so pixel art stays sharp.
                var width = right - left;
                var height = bottom - top;
                var scale = Math.Min(1f, Math.Min((float) NCPhotoLimits.MaximumWidth / width,
                    (float) NCPhotoLimits.MaximumHeight / height));
                using var picture = source.Clone(context =>
                {
                    context.Crop(new Rectangle(left, top, width, height));
                    if (scale < 1f)
                        context.Resize(Math.Max(1, (int) (width * scale)), Math.Max(1, (int) (height * scale)));
                });
                using var stream = new MemoryStream();
                picture.SaveAsPng(stream);
                var bytes = stream.ToArray();

                _pictures[message.PhotoId] = Texture.LoadFromImage(picture, loadParameters: Sharp);
                RaiseNetworkEvent(new NCPhotoUploadEvent(message.PhotoId, bytes));
                PictureArrived?.Invoke(message.PhotoId);
                _window?.Refresh(this);
            }
        });
    }

    #endregion

    #region Viewing

    private void OnData(NCPhotoDataEvent message)
    {
        Texture? texture = null;
        if (message.Image.Length > 0)
        {
            try
            {
                using var stream = new MemoryStream(message.Image);
                using var image = Image.Load<Rgba32>(stream);
                texture = Texture.LoadFromImage(image, loadParameters: Sharp);
            }
            catch (Exception exception)
            {
                Log.Warning($"Could not read the picture of photograph {message.PhotoId}: {exception.Message}");
            }
        }

        _pictures[message.PhotoId] = texture;
        PictureArrived?.Invoke(message.PhotoId);
        _window?.Refresh(this);
    }

    private void OnShow(NCPhotoShowEvent message)
    {
        ShowPhoto(message.PhotoId);
    }

    /// <summary>Opens the photograph viewer on a photograph.</summary>
    public void ShowPhoto(int id)
    {
        if (_window == null)
        {
            _window = new NCPhotoWindow();
            _window.OnClose += () => _window = null;
        }

        _window.Show(this, id);
    }

    /// <summary>Whether the photograph's picture never developed (none came, or it was erased).</summary>
    public bool IsBlank(int id) => _pictures.TryGetValue(id, out var texture) && texture == null;

    #endregion
}
