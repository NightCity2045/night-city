// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Linq;
using Content.Shared._NC.Bank.Loans;
using Content.Shared._NC.Fixers;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Popups;
using Content.Shared.Stacks;
using Robust.Server.GameObjects;

namespace Content.Server._NC.Bank.Loans;

/// <summary>Loan sharks: cash loans priced by street reputation, paid back in cash in person.</summary>
public sealed partial class NCLoanSystem
{
    private static readonly Robust.Shared.Prototypes.ProtoId<NCStreetReputationPrototype> ReputationId = "Default";

    [Dependency] private UserInterfaceSystem _ui = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedStackSystem _stacks = default!;
    [Dependency] private SharedPopupSystem _popup = default!;

    private void InitializeShark()
    {
        SubscribeLocalEvent<NCLoanSharkComponent, BoundUIOpenedEvent>((ent, ref _) => UpdateShark(ent));
        SubscribeLocalEvent<NCLoanSharkComponent, NCLoanBorrowMessage>(OnSharkBorrow);
        SubscribeLocalEvent<NCLoanSharkComponent, NCLoanRepayMessage>(OnSharkRepay);
        SubscribeLocalEvent<NCLoanSharkComponent, InteractUsingEvent>(OnSharkUsing);
    }

    /// <summary>The borrower's street reputation level and the highest level there is.</summary>
    private (int Level, int Top) StreetLevel(EntityUid user)
    {
        if (!_prototypes.TryIndex(ReputationId, out var reputation))
            return (0, 1);

        var points = TryComp<NCStreetReputationComponent>(user, out var street) ? street.Reputation : 0;
        return (reputation.Level(points), Math.Max(1, reputation.Thresholds.Count - 1));
    }

    /// <summary>What a shark charges this borrower over a whole term, in percent; never under its floor.</summary>
    public int SharkRate(NCLoanSharkComponent shark, EntityUid user, bool late)
    {
        var (level, top) = StreetLevel(user);
        var rate = shark.WorstRate - (shark.WorstRate - shark.BestRate) * level / (double) top;
        return Math.Max(shark.BestRate, (int) Math.Round(rate) + (late ? shark.LatePenaltyRate : 0));
    }

    public long SharkLimit(NCLoanSharkComponent shark, EntityUid user)
    {
        return shark.BaseLimit + (long) shark.LimitPerLevel * StreetLevel(user).Level;
    }

    private NCLoanSummary? SharkSummary(Entity<NCLoanSharkComponent> shark, EntityUid user)
    {
        if (!TryGetBook(user, out _, out var book))
            return null;

        var rate = SharkRate(shark.Comp, user, book.SharkLate);
        var limit = SharkLimit(shark.Comp, user);
        if (book.Shark is not { } loan)
            return new NCLoanSummary(false, 0, 0, 0, 0, book.Score, limit, rate, shark.Comp.MinimumLoan);

        return new NCLoanSummary(true, loan.Principal, loan.Owed, loan.Rate, MinutesLeft(loan, Now()), book.Score,
            limit, rate, shark.Comp.MinimumLoan);
    }

    private void UpdateShark(Entity<NCLoanSharkComponent> shark)
    {
        foreach (var actor in _ui.GetActors(shark.Owner, NCLoanSharkUiKey.Key).ToList())
        {
            _ui.SetUiState(shark.Owner, NCLoanSharkUiKey.Key,
                new NCLoanSharkUiState(Loc.GetString(shark.Comp.Name), SharkSummary(shark, actor), CashInHand(actor)));
        }
    }

    private int CashInHand(EntityUid user)
    {
        return _hands.GetActiveItem(user) is { } held && TryComp<StackComponent>(held, out var stack) &&
               stack.StackTypeId == _bank.Configuration.CurrencyStack
            ? stack.Count
            : 0;
    }

    private void OnSharkBorrow(Entity<NCLoanSharkComponent> shark, ref NCLoanBorrowMessage args)
    {
        TryBorrowShark(shark, args.Actor, args.Amount);
        UpdateShark(shark);
    }

    /// <summary>Takes a shark's loan: cash into the borrower's hands.</summary>
    public bool TryBorrowShark(Entity<NCLoanSharkComponent> shark, EntityUid user, long amount)
    {
        if (!TryGetBook(user, out _, out var book) || !_worldTime.TryGetCurrentTime(out _, out var world))
        {
            _popup.PopupEntity(() => Loc.GetString("nc-loan-error-unavailable"), shark, user);
            return false;
        }

        if (book.Shark != null)
        {
            _popup.PopupEntity(() => Loc.GetString("nc-loan-shark-error-has-loan"), shark, user);
            return false;
        }

        if (amount < shark.Comp.MinimumLoan || amount > SharkLimit(shark.Comp, user) || amount > int.MaxValue)
        {
            _popup.PopupEntity(() => Loc.GetString("nc-loan-error-amount"), shark, user);
            return false;
        }

        var now = world.Ticks;
        book.Shark = new Loan
        {
            Lender = MetaData(shark).EntityPrototype?.ID,
            Principal = amount,
            Owed = amount,
            Rate = SharkRate(shark.Comp, user, book.SharkLate),
            Issued = now,
            Due = now + shark.Comp.Term.Ticks,
            LastAccrual = now,
        };
        _bank.GiveCashTo(user, (int) amount);
        _popup.PopupEntity(() => Loc.GetString("nc-loan-shark-lent", ("amount", amount),
            ("minutes", (int) shark.Comp.Term.TotalMinutes)), shark, user, PopupType.Medium);
        return true;
    }

    private void OnSharkRepay(Entity<NCLoanSharkComponent> shark, ref NCLoanRepayMessage args)
    {
        if (_hands.GetActiveItem(args.Actor) is { } held && TryComp<StackComponent>(held, out var stack))
            TryPayCash(shark, args.Actor, (held, stack));
        UpdateShark(shark);
    }

    private void OnSharkUsing(Entity<NCLoanSharkComponent> shark, ref InteractUsingEvent args)
    {
        if (args.Handled || !TryComp<StackComponent>(args.Used, out var stack))
            return;

        args.Handled = TryPayCash(shark, args.User, (args.Used, stack));
        UpdateShark(shark);
    }

    /// <summary>Puts cash from a stack towards the payer's shark loan, as much as is owed.</summary>
    private bool TryPayCash(EntityUid receiver, EntityUid payer, Entity<StackComponent> cash)
    {
        if (cash.Comp.StackTypeId != _bank.Configuration.CurrencyStack)
            return false;

        if (!TryGetBook(payer, out var character, out var book) || book.Shark is not { } loan)
        {
            _popup.PopupEntity(() => Loc.GetString("nc-loan-shark-no-debt"), receiver, payer);
            return false;
        }

        var paid = Math.Min(loan.Owed, _stacks.GetCount(cash.AsNullable()));
        if (paid <= 0 || !_stacks.TryUse(cash.AsNullable(), (int) paid))
            return false;

        var closed = Repay(book, loan, paid, isBank: false);
        _popup.PopupEntity(() => Loc.GetString(closed ? "nc-loan-shark-paid-off" : "nc-loan-shark-paid",
            ("paid", paid), ("owed", loan.Owed)), receiver, payer, PopupType.Medium);
        if (closed)
            CallOffCollectors(character);
        return true;
    }
}
