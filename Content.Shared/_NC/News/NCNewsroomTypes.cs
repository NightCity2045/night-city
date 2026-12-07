// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Shared.NPC.Prototypes;
using Content.Shared.Roles;
using Robust.Shared.Audio;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._NC.News;

/// <summary>
/// How the newsroom judges a photograph, after The Headliners: what is in the frame and worth a story, how well the
/// main subject is framed, how fresh the shot is when filed and whether the story is already covered.
/// </summary>
[Prototype("ncNewsGrading")]
public sealed partial class NCNewsGradingPrototype : IPrototype
{
    public const string DefaultId = "Default";

    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField] public int Corpse = 40;
    [DataField] public int Downed = 25;

    /// <summary>A person hit within <see cref="ActionWindow"/> before the shot: a fight caught on camera.</summary>
    [DataField] public int Action = 20;
    [DataField] public TimeSpan ActionWindow = TimeSpan.FromSeconds(15);

    [DataField] public int Police = 10;
    [DataField] public int Trauma = 15;
    [DataField] public int Fire = 15;
    [DataField] public int Boss = 50;
    [DataField] public int WantedPerLevel = 10;
    [DataField] public int Gang = 5;

    /// <summary>Added once when at least <see cref="CrowdSize"/> gang members are in one frame.</summary>
    [DataField] public int GangCrowd = 15;
    [DataField] public int CrowdSize = 3;

    /// <summary>A body dead or down for longer than this is old news: its points are halved.</summary>
    [DataField] public TimeSpan OldNews = TimeSpan.FromMinutes(10);

    /// <summary>Added for every subject past the first, up to <see cref="MaximumCrowdBonus"/>.</summary>
    [DataField] public int ExtraSubject = 5;
    [DataField] public int MaximumCrowdBonus = 25;

    /// <summary>The main subject's points are multiplied by up to 1 + this when it sits in the middle of the frame.</summary>
    [DataField] public float CenterBonus = 0.4f;

    /// <summary>Filed within this time of the shot, a photograph is worth everything.</summary>
    [DataField] public TimeSpan FreshFor = TimeSpan.FromMinutes(5);

    /// <summary>By this age a photograph is worth only <see cref="StaleShare"/>.</summary>
    [DataField] public TimeSpan StaleAfter = TimeSpan.FromMinutes(30);
    [DataField] public float StaleShare = 0.5f;

    /// <summary>A story someone has already filed is worth this share.</summary>
    [DataField] public float RepeatShare = 0.5f;

    /// <summary>Eddies the newsroom pays per point.</summary>
    [DataField] public int PointValue = 5;

    /// <summary>Points needed for S, A, B and C; anything less is D.</summary>
    [DataField] public List<int> GradeThresholds = new() { 120, 80, 50, 25 };

    /// <summary>The department whose staff file and publish.</summary>
    [DataField] public ProtoId<DepartmentPrototype> Department = "News54";

    /// <summary>Carrying this access (a News54 card or PDA) also makes someone staff.</summary>
    [DataField] public ProtoId<Content.Shared.Access.AccessLevelPrototype> StaffAccess = "News54_General";

    /// <summary>The bank account the network's share of a story goes to.</summary>
    [DataField] public string BankDepartment = "News54";

    /// <summary>The author's share of a story's value; the rest goes to the department budget.</summary>
    [DataField] public float AuthorShare = 0.7f;

    /// <summary>Time between two stories by the same author.</summary>
    [DataField] public TimeSpan PublishCooldown = TimeSpan.FromMinutes(5);

    [DataField] public SoundSpecifier? PublishSound = new SoundPathSpecifier("/Audio/Announcements/announce.ogg");

    [DataField] public List<ProtoId<NpcFactionPrototype>> PoliceFactions = new();
    [DataField] public List<ProtoId<DepartmentPrototype>> PoliceDepartments = new();
    [DataField] public List<ProtoId<NpcFactionPrototype>> TraumaFactions = new();
    [DataField] public List<ProtoId<DepartmentPrototype>> TraumaDepartments = new();
    [DataField] public List<ProtoId<NpcFactionPrototype>> GangFactions = new();

    public string Grade(int points)
    {
        string[] letters = ["S", "A", "B", "C"];
        for (var i = 0; i < GradeThresholds.Count && i < letters.Length; i++)
        {
            if (points >= GradeThresholds[i])
                return letters[i];
        }

        return "D";
    }
}

/// <summary>The News54 newsroom terminal: photographs used on it are filed, judged and kept for the next issue.</summary>
[RegisterComponent]
public sealed partial class NCNewsroomTerminalComponent : Component;

[Serializable, NetSerializable]
public enum NCNewsroomUiKey : byte
{
    Key,
}

/// <summary>One line of a photograph's judgement: why, how many and how many points.</summary>
[Serializable, NetSerializable]
public sealed record NCNewsScoreLine(string Reason, int Count, int Points);

[Serializable, NetSerializable]
public sealed record NCNewsPhotoLine(int PhotoId, string Grade, int Points, int Value, List<NCNewsScoreLine> Lines);

[Serializable, NetSerializable]
public sealed class NCNewsroomUiState(List<NCNewsPhotoLine> photos, int total, bool staff, int cooldownSeconds)
    : BoundUserInterfaceState
{
    public readonly List<NCNewsPhotoLine> Photos = photos;
    public readonly int Total = total;

    /// <summary>Whether the user works for News54 and may file and publish.</summary>
    public readonly bool Staff = staff;

    /// <summary>Seconds until the user may publish again; 0 when they may now.</summary>
    public readonly int CooldownSeconds = cooldownSeconds;
}

/// <summary>Publishes a story: a headline, its text and up to <see cref="NCNewsLimits.MaximumPhotos"/> filed photographs.</summary>
[Serializable, NetSerializable]
public sealed class NCNewsroomPublishMessage(string headline, string text, List<int> photoIds) : BoundUserInterfaceMessage
{
    public readonly string Headline = headline;
    public readonly string Text = text;
    public readonly List<int> PhotoIds = photoIds;
}

public static class NCNewsLimits
{
    public const int MaximumPhotos = 3;
    public const int MaximumHeadline = 80;
    public const int MaximumText = 800;

    /// <summary>The chat markup tag that shows a photograph: <c>[ncphoto=12/]</c>.</summary>
    public const string PhotoTag = "ncphoto";
}

[Serializable, NetSerializable]
public sealed class NCNewsroomDiscardMessage(int photoId) : BoundUserInterfaceMessage
{
    public readonly int PhotoId = photoId;
}
