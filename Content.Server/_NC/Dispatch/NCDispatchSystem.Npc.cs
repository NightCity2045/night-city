// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Shared._NC.Dispatch;
using Robust.Shared.Prototypes;

namespace Content.Server._NC.Dispatch;

/// <summary>Hooks for crews that are not players: the NPC Trauma Team service answers through these.</summary>
public sealed partial class NCDispatchSystem
{
    /// <summary>Service members on shift able to answer: alive, conscious and placed in the city.</summary>
    public int CountMembers(ProtoId<NCEmergencyServicePrototype> service)
    {
        CollectMembers();
        var count = 0;
        foreach (var (_, memberService, _) in _members)
        {
            if (memberService == service)
                count++;
        }

        return count;
    }

    /// <summary>A crew that is not a player takes an open incident.</summary>
    public bool TryAcceptForCrew(NCDispatchIncident incident, string responderName)
    {
        if (incident.Status != NCDispatchStatus.Open)
            return false;

        incident.Status = NCDispatchStatus.Accepted;
        incident.Responder = null;
        incident.ResponderName = responderName;
        incident.Changed = _timing.CurTime;
        _dirty = true;
        TellCaller(incident, Loc.GetString("nc-dispatch-accepted", ("id", incident.Id), ("responder", responderName)));
        return true;
    }

    /// <summary>A crew that is not a player reached the place.</summary>
    public void MarkArrived(NCDispatchIncident incident)
    {
        if (incident.Arrived || incident.Status == NCDispatchStatus.Closed)
            return;

        var now = _timing.CurTime;
        incident.Status = NCDispatchStatus.OnScene;
        incident.Arrived = true;
        var stats = GetRoundStats(incident.Service);
        stats.Arrivals++;
        stats.ArrivalTime += now - incident.Created;
        incident.Changed = now;
        _dirty = true;
        TellCaller(incident, Loc.GetString("nc-dispatch-arrived", ("id", incident.Id)));
    }

    /// <summary>
    /// The police sensors flag a wanted person: an NCPD incident that follows them, for the officers on shift to
    /// take before the NPC police does.
    /// </summary>
    public NCDispatchIncident? RaiseWantedAlert(EntityUid subject, string message)
    {
        if (!_mapCoordinates.TryGetCoordinates(subject, out var location))
            return null;

        var incident = CreateIncident(PoliceService, NCDispatchIncidentKind.Call, subject, location,
            Loc.GetString("nc-dispatch-caller-sensor"), message);
        incident.Subject = subject;
        Announce(incident);
        return incident;
    }

    /// <summary>Closes an incident on behalf of a crew that is not a player.</summary>
    public void CloseIncident(NCDispatchIncident incident, LocId reason)
    {
        Close(incident, reason);
    }
}
