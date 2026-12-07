// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Shared._NC.Fixers;
using Robust.Shared.Prototypes;

namespace Content.Server._NC.Fixers;

/// <summary>A hired gun working a fixer job (<see cref="NCFixerMissionSystem"/>, Mercenaries).</summary>
[RegisterComponent]
public sealed partial class NCMercenaryComponent : Component
{
    /// <summary>The job (active mission id) the merc was hired for.</summary>
    [ViewVariables]
    public int Mission;

    [ViewVariables]
    public ProtoId<NCMercenaryPrototype> Prototype;

    /// <summary>Medtech: stabilisations of downed crew members left for this job.</summary>
    [ViewVariables]
    public int StabilisationsLeft;

    /// <summary>Medtech: the crew member being treated or walked to.</summary>
    [ViewVariables]
    public EntityUid? Patient;

    /// <summary>Medtech: the treatment under way is the light patch-up after a fight, not a stabilisation.</summary>
    [ViewVariables]
    public bool LightTreatment;

    /// <summary>Medtech: when the treatment at hand is done; zero until the medtech reaches the patient.</summary>
    [ViewVariables]
    public TimeSpan WorkUntil;

    /// <summary>Where the merc goes back to once a treatment is over: the person it follows or its post.</summary>
    [ViewVariables]
    public EntityUid? FollowTarget;

    /// <summary>The spot the merc was told to hold, if it holds one rather than following someone.</summary>
    [ViewVariables]
    public Robust.Shared.Map.EntityCoordinates? Post;
}

/// <summary>A crew member of a job with hired guns: their hits and pointed orders reach the mercs.</summary>
[RegisterComponent]
public sealed partial class NCMercenaryEmployerComponent : Component
{
    [ViewVariables]
    public int Mission;
}

/// <summary>Gear a fixer issued to a hired gun: it goes when the job ends and no pawn buyer takes it.</summary>
[RegisterComponent]
public sealed partial class NCMercenaryGearComponent : Component
{
    [ViewVariables]
    public int Mission;
}
