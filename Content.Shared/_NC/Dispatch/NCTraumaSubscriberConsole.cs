// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Robust.Shared.Serialization;

namespace Content.Shared._NC.Dispatch;

/// <summary>
/// Trauma Team's subscriber console: every subscriber in the city this round with the plan, the time left on it,
/// the biomonitor's reading and where they are.
/// </summary>
[RegisterComponent]
public sealed partial class NCTraumaSubscriberConsoleComponent : Component;

[Serializable, NetSerializable]
public enum NCTraumaSubscriberUiKey : byte
{
    Key,
}

/// <summary>What the subscriber's biomonitor reads, worst last.</summary>
[Serializable, NetSerializable]
public enum NCTraumaSubscriberCondition : byte
{
    Stable,
    Bleeding,
    Critical,
    Dead,
}

[Serializable, NetSerializable]
public sealed record NCTraumaSubscriberRow(
    string Name,
    string PlanName,
    TimeSpan? Remaining,
    NCTraumaSubscriberCondition Condition,
    string? District,
    string? Building);

[Serializable, NetSerializable]
public sealed class NCTraumaSubscriberUiState(List<NCTraumaSubscriberRow> rows) : BoundUserInterfaceState
{
    public readonly List<NCTraumaSubscriberRow> Rows = rows;
}
