// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

namespace Content.Server._NC.Dispatch;

/// <summary>What an emergency service did this round, for the round-end manifest.</summary>
public sealed class NCDispatchRoundStats
{
    public int Incidents;
    public int Calls;
    public int PaidCalls;
    public int SubscriberCalls;
    public int Biomonitor;
    public int Shootings;
    public int Arrivals;
    public TimeSpan ArrivalTime;
    public int Late;
    public long Refunded;

    public TimeSpan AverageArrival => Arrivals == 0 ? TimeSpan.Zero : ArrivalTime / Arrivals;
}
