// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Shared.Actions;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._NC.Fixers;

/// <summary>
/// The fixer mission the person has taken, shown in their own mission window. The server owns it and keeps it in
/// step with the mission; only the person themselves receives it.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState(true)]
public sealed partial class NCActiveMissionComponent : Component
{
    public override bool SendOnlyToOwner => true;

    [AutoNetworkedField]
    public ProtoId<NCFixerMissionPrototype> Mission;

    [AutoNetworkedField]
    public ProtoId<NCFixerPrototype> Fixer;

    [AutoNetworkedField]
    public NCFixerMissionStatus Status;

    /// <summary>Game time the mission runs out; only meaningful while <see cref="Status"/> is active.</summary>
    [AutoNetworkedField]
    public TimeSpan Deadline;

    [AutoNetworkedField]
    public NCMissionPlace? Objective;

    [AutoNetworkedField]
    public NCMissionPlace? Drop;

    [AutoNetworkedField]
    public string? TargetName;

    [DataField]
    public EntProtoId Action = "NCActionMissionInfo";

    [AutoNetworkedField]
    public EntityUid? ActionEntity;
}

/// <summary>Opens the person's own mission window. Client only.</summary>
public sealed partial class NCOpenMissionInfoEvent : InstantActionEvent;
