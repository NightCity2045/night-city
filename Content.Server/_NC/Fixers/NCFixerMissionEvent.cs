// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Content.Shared._NC.Fixers;
using Robust.Shared.Prototypes;

namespace Content.Server._NC.Fixers;

public enum NCFixerMissionOutcome : byte
{
    Taken,
    Completed,
    Failed,
}

/// <summary>Raised (broadcast) when a character takes, completes or fails a fixer mission.</summary>
public sealed class NCFixerMissionEvent(
    int profileId,
    ProtoId<NCFixerPrototype> fixer,
    ProtoId<NCFixerMissionPrototype> mission,
    NCFixerMissionOutcome outcome,
    long reward) : EntityEventArgs
{
    public readonly int ProfileId = profileId;
    public readonly ProtoId<NCFixerPrototype> Fixer = fixer;
    public readonly ProtoId<NCFixerMissionPrototype> Mission = mission;
    public readonly NCFixerMissionOutcome Outcome = outcome;
    public readonly long Reward = reward;
}
