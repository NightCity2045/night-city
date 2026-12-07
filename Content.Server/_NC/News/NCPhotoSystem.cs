// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Server.Administration.Logs;
using Content.Shared._NC.Identity;
using Content.Shared._NC.News;
using Content.Shared.Database;
using Content.Shared.GameTicking;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Interaction.Events;
using Content.Shared.Popups;
using Robust.Server.Audio;
using Robust.Shared.Map;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Timing;

namespace Content.Server._NC.News;

/// <summary>
/// Press photographs. A camera used on a spot in sight makes a photograph at once and asks the photographer's client
/// for the picture: the client renders what its player sees around the spot and uploads it as a JPEG, which the
/// server checks and keeps for the round. Anyone holding the photograph can look at it.
/// </summary>
/// <remarks>
/// The picture comes from the player's client, so a modified client could send anything: every upload is in the
/// admin log with its uploader, and <see cref="TryErase"/> blanks a photograph. Who and what was in the frame is
/// recorded by the server when the shot is taken, for the newsroom to judge.
/// </remarks>
public sealed partial class NCPhotoSystem : EntitySystem
{
    /// <summary>Photographs one player can take in a round.</summary>
    private const int PhotosPerRound = 40;

    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IAdminLogManager _adminLog = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private AudioSystem _audio = default!;

    /// <summary>A photograph taken this round.</summary>
    public sealed class PhotoRecord
    {
        public int Id;
        public NetUserId Photographer;
        public EntityUid PhotographerBody;
        public int Character;
        public MapCoordinates Center;
        public System.Numerics.Vector2 Frame;
        public TimeSpan Taken;
        public byte[]? Image;
    }

    private readonly Dictionary<int, PhotoRecord> _photos = new();
    private readonly Dictionary<NetUserId, int> _taken = new();
    private int _nextId = 1;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<NCPressCameraComponent, AfterInteractEvent>(OnCameraUsed);
        SubscribeLocalEvent<NCPhotoComponent, UseInHandEvent>(OnPhotoUsed);
        SubscribeNetworkEvent<NCPhotoUploadEvent>(OnUpload);
        SubscribeNetworkEvent<NCPhotoRequestEvent>(OnRequest);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(_ =>
        {
            _photos.Clear();
            _taken.Clear();
        });
    }

    public bool TryGetRecord(int id, out PhotoRecord record) => _photos.TryGetValue(id, out record!);

    #region Taking

    private void OnCameraUsed(Entity<NCPressCameraComponent> camera, ref AfterInteractEvent args)
    {
        if (args.Handled)
            return;

        args.Handled = TryTakePhoto(camera, args.User, args.ClickLocation);
    }

    /// <summary>Takes a photograph of the frame around <paramref name="target"/>.</summary>
    public bool TryTakePhoto(Entity<NCPressCameraComponent> camera, EntityUid user, EntityCoordinates target)
    {
        if (!TryComp<ActorComponent>(user, out var actor))
            return false;

        var now = _timing.CurTime;
        if (now < camera.Comp.NextShot)
            return false;

        var center = _transform.ToMapCoordinates(target);
        var from = _transform.GetMapCoordinates(user);
        if (center.MapId != from.MapId || (center.Position - from.Position).Length() > camera.Comp.Range)
        {
            _popup.PopupEntity(Loc.GetString("nc-photo-too-far"), user, user);
            return false;
        }

        var session = actor.PlayerSession;
        var taken = _taken.GetValueOrDefault(session.UserId);
        if (taken >= PhotosPerRound)
        {
            _popup.PopupEntity(Loc.GetString("nc-photo-out-of-film"), user, user);
            return false;
        }

        _taken[session.UserId] = taken + 1;
        camera.Comp.NextShot = now + camera.Comp.Cooldown;
        Dirty(camera);

        var record = new PhotoRecord
        {
            Id = _nextId++,
            Photographer = session.UserId,
            PhotographerBody = user,
            Character = TryComp<NCPlayerCharacterComponent>(user, out var character) ? character.CharacterId : 0,
            Center = center,
            Frame = camera.Comp.Frame,
            Taken = now,
        };
        _photos[record.Id] = record;

        var photo = Spawn(camera.Comp.Photo, Transform(user).Coordinates);
        EnsureComp<NCPhotoComponent>(photo).PhotoId = record.Id;
        Dirty(photo, Comp<NCPhotoComponent>(photo));
        _hands.PickupOrDrop(user, photo);

        _audio.PlayPvs(camera.Comp.Sound, camera);
        RaiseNetworkEvent(new NCPhotoCaptureRequestEvent(record.Id, GetNetCoordinates(target), camera.Comp.Frame),
            session);
        var shot = new NCPhotoTakenEvent(record);
        RaiseLocalEvent(ref shot);
        return true;
    }

    private void OnUpload(NCPhotoUploadEvent message, EntitySessionEventArgs args)
    {
        if (!_photos.TryGetValue(message.PhotoId, out var record) || record.Image != null ||
            record.Photographer != args.SenderSession.UserId)
        {
            return;
        }

        if (message.Image.Length == 0 || message.Image.Length > NCPhotoLimits.MaximumBytes || !IsPicture(message.Image))
        {
            Log.Warning($"{args.SenderSession} sent an invalid picture for photograph {message.PhotoId}");
            return;
        }

        record.Image = message.Image;
        _adminLog.Add(LogType.Action, LogImpact.Low,
            $"{args.SenderSession:player} uploaded the picture of photograph {record.Id} ({message.Image.Length} bytes)");
    }

    /// <summary>
    /// Whether the bytes are a JPEG no larger than a photograph: the start and end markers are there and the frame
    /// header's size fits.
    /// </summary>
    private static bool IsPicture(byte[] bytes)
    {
        if (bytes.Length < 4 || bytes[0] != 0xFF || bytes[1] != 0xD8 || bytes[^2] != 0xFF || bytes[^1] != 0xD9)
            return false;

        var i = 2;
        while (i + 9 < bytes.Length)
        {
            if (bytes[i] != 0xFF)
                return false;

            var marker = bytes[i + 1];
            var length = (bytes[i + 2] << 8) | bytes[i + 3];
            // Start of frame (baseline, extended or progressive): precision, height, width.
            if (marker is 0xC0 or 0xC1 or 0xC2)
            {
                var height = (bytes[i + 5] << 8) | bytes[i + 6];
                var width = (bytes[i + 7] << 8) | bytes[i + 8];
                return width is > 0 and <= NCPhotoLimits.Width * 2 && height is > 0 and <= NCPhotoLimits.Height * 2;
            }

            if (length < 2)
                return false;
            i += 2 + length;
        }

        return false;
    }

    /// <summary>Blanks a photograph's picture, for admins removing an unfit upload.</summary>
    public bool TryErase(int id)
    {
        if (!_photos.TryGetValue(id, out var record))
            return false;
        record.Image = Array.Empty<byte>();
        return true;
    }

    #endregion

    #region Viewing

    private void OnPhotoUsed(Entity<NCPhotoComponent> photo, ref UseInHandEvent args)
    {
        if (args.Handled || !TryComp<ActorComponent>(args.User, out var actor))
            return;

        args.Handled = true;
        RaiseNetworkEvent(new NCPhotoShowEvent(photo.Comp.PhotoId), actor.PlayerSession);
    }

    private void OnRequest(NCPhotoRequestEvent message, EntitySessionEventArgs args)
    {
        // A picture still on its way up is sent once it arrives; until then the viewer shows it developing.
        if (!_photos.TryGetValue(message.PhotoId, out var record) || record.Image == null)
            return;

        RaiseNetworkEvent(new NCPhotoDataEvent(record.Id, record.Image), args.SenderSession);
    }

    #endregion
}

/// <summary>Raised when a press photograph is taken, before its picture arrives.</summary>
[ByRefEvent]
public readonly record struct NCPhotoTakenEvent(NCPhotoSystem.PhotoRecord Record);
