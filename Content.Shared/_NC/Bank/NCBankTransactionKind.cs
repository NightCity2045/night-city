// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

namespace Content.Shared._NC.Bank;

/// <summary>
/// What a bank history line records.
/// </summary>
public enum NCBankTransactionKind : byte
{
    OpeningBalance,
    CashDeposit,
    CashWithdrawal,
    TransferOut,
    TransferIn,
    Salary,
    AdminGrant,
    AdminWithdrawal,
    SalaryMissed,
    ContractReward,
    FixerPayment,
    Rent,
    Purchase,
    ServicePayment,
    ServiceRefund,
    CleanupBonus,
    CleanupIncome,
    LoanIssued,
    LoanRepayment,
    NewsRoyalty,
    NewsIncome,
    /// <summary>A service pays its crew a bonus for a job done (a Trauma evacuation).</summary>
    ServiceBonus,
    /// <summary>A shop that sells for an organization pays the takings into its budget (Biotechnica seeds).</summary>
    ShopRevenue,
}
