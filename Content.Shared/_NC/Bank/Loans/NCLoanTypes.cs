// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._NC.Bank.Loans;

/// <summary>Terms of the bank's loans and how the credit history moves.</summary>
[Prototype("ncLoanTerms")]
public sealed partial class NCLoanTermsPrototype : IPrototype
{
    public const string DefaultId = "Default";

    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>Credit score of a character with no history yet, 0 to 100.</summary>
    [DataField]
    public int StartingScore = 50;

    /// <summary>The largest loan at a perfect score; it falls with the square of the score.</summary>
    [DataField]
    public int MaximumLimit = 20000;

    [DataField]
    public int MinimumLoan = 100;

    /// <summary>Interest over the whole term at a perfect score, in percent.</summary>
    [DataField]
    public int BestRate = 5;

    /// <summary>Interest over the whole term at a score of zero, in percent.</summary>
    [DataField]
    public int WorstRate = 30;

    /// <summary>Active world time to pay the loan back. Interest is added every hour, so the rate is reached at the end.</summary>
    [DataField]
    public TimeSpan Term = TimeSpan.FromHours(1);

    /// <summary>Share of every salary taken towards a running loan.</summary>
    [DataField]
    public float SalaryShare = 0.25f;

    /// <summary>No debt grows past this many times what was lent.</summary>
    [DataField]
    public float MaximumOwedFactor = 3f;

    [DataField]
    public int ScoreRepaidOnTime = 10;

    [DataField]
    public int ScoreRepaidLate = 2;

    [DataField]
    public int ScoreOverdue = -15;

    /// <summary>Taken again for every further term the debt stays unpaid.</summary>
    [DataField]
    public int ScoreStillOverdue = -10;

    [DataField]
    public int ScoreSalary = 1;
}

/// <summary>
/// A loan shark: lends cash in hand to anyone, more than the bank, at a rate set by the borrower's street reputation.
/// Paid back in cash, in person; past the term, collectors come.
/// </summary>
[RegisterComponent]
public sealed partial class NCLoanSharkComponent : Component
{
    [DataField(required: true)]
    public LocId Name;

    /// <summary>Interest over the whole term at the highest street reputation level, in percent.</summary>
    [DataField]
    public int BestRate = 25;

    /// <summary>Interest over the whole term with no street reputation, in percent.</summary>
    [DataField]
    public int WorstRate = 60;

    /// <summary>Added to the rate for a borrower who has been late with this kind before, in percent.</summary>
    [DataField]
    public int LatePenaltyRate = 10;

    [DataField]
    public int BaseLimit = 5000;

    [DataField]
    public int LimitPerLevel = 9000;

    [DataField]
    public int MinimumLoan = 500;

    [DataField]
    public TimeSpan Term = TimeSpan.FromHours(1);

    /// <summary>The muscle sent after a debtor who is late.</summary>
    [DataField]
    public List<EntProtoId> Collectors = new();
}

[Serializable, NetSerializable]
public enum NCLoanSharkUiKey : byte
{
    Key,
}

/// <summary>A borrower's loan and what they could borrow, as a window shows it.</summary>
[Serializable, NetSerializable]
public sealed record NCLoanSummary(
    bool HasLoan,
    long Principal,
    long Owed,
    int RatePercent,
    int MinutesLeft,
    int Score,
    long Limit,
    int OfferRatePercent,
    int MinimumLoan);

[Serializable, NetSerializable]
public sealed class NCLoanSharkUiState(string shark, NCLoanSummary? loan, int cashInHand) : BoundUserInterfaceState
{
    public readonly string Shark = shark;

    /// <summary>Null when the borrower is not someone the shark deals with (no character).</summary>
    public readonly NCLoanSummary? Loan = loan;
    public readonly int CashInHand = cashInHand;
}

[Serializable, NetSerializable]
public sealed class NCLoanBorrowMessage(long amount) : BoundUserInterfaceMessage
{
    public readonly long Amount = amount;
}

/// <summary>Repays a loan: from the account at an ATM, with the cash in hand at a shark.</summary>
[Serializable, NetSerializable]
public sealed class NCLoanRepayMessage(long amount) : BoundUserInterfaceMessage
{
    public readonly long Amount = amount;
}
