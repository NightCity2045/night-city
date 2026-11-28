// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Robust.Shared.Serialization;

namespace Content.Shared._NC.RoundManifest;

/// <summary>
/// Money that moved through the city this round. Organization names are localization ids, jobs and causes of death
/// prototype ids, so every player reads the manifest in their own language.
/// </summary>
[Serializable, NetSerializable]
public sealed record NCManifestCity(
    long BankStart,
    long BankEnd,
    long Salaries,
    long Fees,
    long ShopSpending,
    long Rent,
    long ContractRewards,
    long FixerRewards,
    long ServicePayments,
    long AdminNet,
    int PawnSales,
    long PawnPaid,
    int FinesIssued,
    long FinesAmount,
    int Warrants);

[Serializable, NetSerializable]
public sealed record NCManifestDepartment(string Name, long Start, long End, long SalariesPaid, int SalariesMissed);

[Serializable, NetSerializable]
public sealed record NCManifestCorporation(string Name, int Contracts, long OfficeRevenue, long HqRevenue, int SupplyOrders, long SupplySpent)
{
    public long Profit => OfficeRevenue + HqRevenue - SupplySpent;
}

[Serializable, NetSerializable]
public sealed record NCManifestFixer(string Name, int Taken, int Completed, int Failed, long Paid);

[Serializable, NetSerializable]
public sealed record NCManifestRanking(string Name, long Value);

[Serializable, NetSerializable]
public sealed record NCManifestService(
    string Name,
    int Incidents,
    int Calls,
    int PaidCalls,
    int SubscriberCalls,
    int Biomonitor,
    int Shootings,
    int Arrivals,
    TimeSpan AverageArrival,
    int Late,
    long Refunded,
    long Revenue);

/// <summary>A death: <see cref="Job"/> is a job prototype id, <see cref="Cause"/> a damage type id, both may be empty.</summary>
[Serializable, NetSerializable]
public sealed record NCManifestDeath(string Name, string Job, string Location, TimeSpan Time, string Cause);

/// <summary>One player's own round: only that player receives it.</summary>
[Serializable, NetSerializable]
public sealed record NCManifestPersonal(
    string Name,
    string Job,
    long Start,
    long End,
    long Earned,
    long Spent,
    int MissionsCompleted,
    int MissionsFailed,
    long MissionRewards,
    int ReputationDelta,
    bool Died);

/// <summary>The Night City round-end manifest, sent to every player with their own summary.</summary>
[Serializable, NetSerializable]
public sealed class NCRoundManifestEvent(
    int roundId,
    NCManifestCity city,
    List<NCManifestDepartment> departments,
    List<NCManifestCorporation> corporations,
    List<NCManifestFixer> fixers,
    List<NCManifestRanking> topEarners,
    List<NCManifestRanking> topMercenaries,
    List<NCManifestRanking> topReputation,
    List<NCManifestService> services,
    List<NCManifestDeath> obituary,
    NCManifestPersonal? personal) : EntityEventArgs
{
    public readonly int RoundId = roundId;
    public readonly NCManifestCity City = city;
    public readonly List<NCManifestDepartment> Departments = departments;
    public readonly List<NCManifestCorporation> Corporations = corporations;
    public readonly List<NCManifestFixer> Fixers = fixers;
    public readonly List<NCManifestRanking> TopEarners = topEarners;
    public readonly List<NCManifestRanking> TopMercenaries = topMercenaries;
    public readonly List<NCManifestRanking> TopReputation = topReputation;
    public readonly List<NCManifestService> Services = services;
    public readonly List<NCManifestDeath> Obituary = obituary;
    public readonly NCManifestPersonal? Personal = personal;

    public NCRoundManifestEvent WithPersonal(NCManifestPersonal? personal)
    {
        return new NCRoundManifestEvent(RoundId, City, Departments, Corporations, Fixers, TopEarners, TopMercenaries,
            TopReputation, Services, Obituary, personal);
    }
}
