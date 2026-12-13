// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Robust.Shared.Serialization;

namespace Content.Shared._NC.Medical.Autodoc;

[Serializable, NetSerializable]
public enum NCAutodocUiKey : byte
{
    Key,
}

/// <summary>One line of the autodoc's quote.</summary>
[Serializable, NetSerializable]
public enum NCAutodocLineKind : byte
{
    Base,
    WoundMinor,
    WoundModerate,
    WoundSevere,
    WoundCritical,
    WoundCatastrophic,
    Infection,
    ForeignBody,
    Fracture,
    SoftTissue,
    Organ,
    Blood,
    Systemic,
    Revival,
    /// <summary>Takes the total down to the autodoc's maximum fee.</summary>
    Cap,
    /// <summary>The Trauma Team subscriber's discount; the count is the percent.</summary>
    SubscriberDiscount,
}

[Serializable, NetSerializable]
public sealed record NCAutodocLine(NCAutodocLineKind Kind, int Count, long Price);

[Serializable, NetSerializable]
public enum NCAutodocPatientStatus : byte
{
    /// <summary>Nobody lies in the autodoc.</summary>
    Empty,

    /// <summary>Something that is not a patient lies in it.</summary>
    Unsupported,

    /// <summary>Irreversibly dead: the autodoc cannot help.</summary>
    Beyond,

    /// <summary>Nothing the autodoc mends is wrong.</summary>
    Healthy,

    /// <summary>The quote can be paid and started.</summary>
    Treatable,
}

[Serializable, NetSerializable]
public sealed class NCAutodocUiState(
    NCAutodocPatientStatus status,
    string patientName,
    List<NCAutodocLine> lines,
    long total,
    TimeSpan duration,
    bool powered,
    bool running,
    TimeSpan remaining) : BoundUserInterfaceState
{
    public readonly NCAutodocPatientStatus Status = status;
    public readonly string PatientName = patientName;
    public readonly List<NCAutodocLine> Lines = lines;
    public readonly long Total = total;
    public readonly TimeSpan Duration = duration;
    public readonly bool Powered = powered;
    public readonly bool Running = running;
    public readonly TimeSpan Remaining = remaining;
}

/// <summary>Pay the quote and start the treatment.</summary>
[Serializable, NetSerializable]
public sealed class NCAutodocStartMessage : BoundUserInterfaceMessage;
