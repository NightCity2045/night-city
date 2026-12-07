// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Shared._NC.Bank;
using Content.Shared.Database;
using Robust.Shared.Prototypes;

namespace Content.Server._NC.Bank;

/// <summary>News54 pays for published stories.</summary>
public sealed partial class NCBankSystem
{
    /// <summary>
    /// Pays for a published story: <paramref name="authorShare"/> of the total goes to the author as a royalty and the
    /// rest to the department budget. The money comes from the network's sales; no bank fee applies.
    /// </summary>
    /// <returns>True when paid. Nothing is paid when the department has no account.</returns>
    public bool TryPayNews(
        ProtoId<NCBankDepartmentPrototype> department,
        NCBankAccountRecord author,
        long total,
        float authorShare,
        string story,
        out long royalty)
    {
        royalty = 0;
        if (total <= 0 || !_byDepartment.TryGetValue(department, out var departmentAccount))
            return false;

        royalty = (long) Math.Round(total * Math.Clamp(authorShare, 0f, 1f), MidpointRounding.AwayFromZero);
        Apply(author, NCBankTransactionKind.NewsRoyalty, royalty, 0, null, story);
        Apply(departmentAccount, NCBankTransactionKind.NewsIncome, total - royalty, 0, null, story);
        _adminLog.Add(LogType.NCBank, LogImpact.Low,
            $"Story \"{story}\" paid {royalty} to {author.Number} and {total - royalty} to {departmentAccount.Number}");
        return true;
    }
}
