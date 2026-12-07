// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Numerics;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._NC.News;

/// <summary>
/// A press camera. Used on a spot in sight, it takes a real photograph of the frame around it: the photographer's
/// client renders what they see there and uploads it, and a photograph with that picture lands in their hands.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class NCPressCameraComponent : Component
{
    [DataField]
    public TimeSpan Cooldown = TimeSpan.FromSeconds(3);

    [DataField, AutoNetworkedField]
    public TimeSpan NextShot;

    /// <summary>How far from the photographer the frame's centre may be, in tiles.</summary>
    [DataField]
    public float Range = 10f;

    /// <summary>The frame in tiles; the picture keeps its proportions.</summary>
    [DataField]
    public Vector2 Frame = new(9, 7);

    [DataField]
    public SoundSpecifier Sound = new SoundPathSpecifier("/Audio/Misc/camera_snap.ogg");

    [DataField]
    public EntProtoId Photo = "NCPhotograph";
}

/// <summary>A photograph: a picture held by the server for the round, shown when the photograph is looked at.</summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class NCPhotoComponent : Component
{
    [DataField, AutoNetworkedField]
    public int PhotoId;
}

public static class NCPhotoLimits
{
    /// <summary>Size of a photograph's thumbnail in the newsroom and in chat.</summary>
    public const int Width = 288;
    public const int Height = 224;

    /// <summary>
    /// The largest picture the server takes: the frame is kept at the resolution the world was rendered at, so a
    /// zoomed-in or scaled-up view gives a bigger one; anything larger is scaled down to fit.
    /// </summary>
    public const int MaximumWidth = 1152;
    public const int MaximumHeight = 896;

    /// <summary>The largest picture the server takes, encoded as PNG.</summary>
    public const int MaximumBytes = 768 * 1024;
}

/// <summary>Server to photographer: render the frame around this spot and upload it for the photograph.</summary>
[Serializable, NetSerializable]
public sealed class NCPhotoCaptureRequestEvent(int photoId, NetCoordinates center, Vector2 frame) : EntityEventArgs
{
    public readonly int PhotoId = photoId;
    public readonly NetCoordinates Center = center;
    public readonly Vector2 Frame = frame;
}

/// <summary>Photographer to server: the picture of a photograph, PNG encoded.</summary>
[Serializable, NetSerializable]
public sealed class NCPhotoUploadEvent(int photoId, byte[] image) : EntityEventArgs
{
    public readonly int PhotoId = photoId;
    public readonly byte[] Image = image;
}

/// <summary>Client to server: send me the picture of this photograph.</summary>
[Serializable, NetSerializable]
public sealed class NCPhotoRequestEvent(int photoId) : EntityEventArgs
{
    public readonly int PhotoId = photoId;
}

/// <summary>Server to client: the picture of a photograph; empty when it never developed.</summary>
[Serializable, NetSerializable]
public sealed class NCPhotoDataEvent(int photoId, byte[] image) : EntityEventArgs
{
    public readonly int PhotoId = photoId;
    public readonly byte[] Image = image;
}

/// <summary>Server to client: open the photograph viewer on this photograph.</summary>
[Serializable, NetSerializable]
public sealed class NCPhotoShowEvent(int photoId) : EntityEventArgs
{
    public readonly int PhotoId = photoId;
}
