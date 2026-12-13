// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Shared._NC.Bank;
using Content.Shared.Database;

namespace Content.Server._NC.Bank;

/// <summary>
/// Raised after money came in to a character account (a deposit, a transfer, a salary, a fixer's pay), so the loan
/// book can take its share. Never raised for the loan's own money.
/// </summary>
[ByRefEvent]
public readonly record struct NCBankIncomeEvent(NCBankAccountRecord Account, NCBankTransactionKind Kind, long Amount);

/// <summary>Bank loans: the money a loan pays out and the repayments the loan book takes.</summary>
public sealed partial class NCBankSystem
{
    private static bool IsIncome(NCBankTransactionKind kind)
    {
        return kind is NCBankTransactionKind.CashDeposit
            or NCBankTransactionKind.TransferIn
            or NCBankTransactionKind.Salary
            or NCBankTransactionKind.FixerPayment
            or NCBankTransactionKind.ServiceRefund
            or NCBankTransactionKind.CleanupBonus
            or NCBankTransactionKind.NewsRoyalty
            or NCBankTransactionKind.ServiceBonus;
    }

    /// <summary>Pays a bank loan out onto the account. The money is new; no fee applies.</summary>
    public bool TryIssueLoan(NCBankAccountRecord account, long amount, string note)
    {
        if (amount <= 0)
            return false;

        Apply(account, NCBankTransactionKind.LoanIssued, amount, 0, null, note);
        _adminLog.Add(LogType.NCBank, LogImpact.Medium, $"Loan of {amount} issued to {account.Number}");
        return true;
    }

    /// <summary>Takes up to the given amount from the account towards a loan. Returns what was taken.</summary>
    public long CollectLoan(NCBankAccountRecord account, long amount, string note)
    {
        var taken = Math.Min(Math.Max(0, amount), account.Balance);
        if (taken <= 0)
            return 0;

        Apply(account, NCBankTransactionKind.LoanRepayment, -taken, 0, null, note);
        _adminLog.Add(LogType.NCBank, LogImpact.Low, $"{taken} taken from {account.Number} towards a loan");
        return taken;
    }
}
