// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Content.Server._NC.LivingCity.Time;
using Content.Server._NC.Persistence.RoundSnapshot;
using Content.Server.Chat.Managers;
using Content.Server.Database;
using Content.Server.Preferences.Managers;
using Content.Shared._NC.Bank;
using Content.Shared._NC.Bank.Loans;
using Content.Shared._NC.Fixers;
using Content.Shared._NC.Identity;
using Content.Shared.GameTicking;
using Robust.Shared.Asynchronous;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._NC.Bank.Loans;

/// <summary>
/// Loans. The bank lends against a credit history: a score from 0 to 100 that sets how much it lends and at what
/// rate, rises with loans paid back and salaries and falls with loans paid late. A quarter of every salary goes to a
/// running bank loan; once it is overdue, everything that comes in to the account goes to it. Loan sharks lend more,
/// in cash, to anyone, at a rate set by street reputation and never under their floor; they are paid back in cash and
/// send collectors after a debtor who is late.
/// </summary>
/// <remarks>
/// Interest is added every hour of active world time, so a loan costs its full rate at the end of its term and less
/// when paid early; it keeps growing while overdue, up to a cap. Every character's book (score and loans) is kept in
/// the round snapshot section <c>loans</c>; a debt dies with its character.
/// </remarks>
public sealed partial class NCLoanSystem : EntitySystem
{
    private const string SectionType = "loans";
    private const string OwnerType = "character";
    private const int FormatVersion = 1;
    private const string BankNote = "loan";
    private static readonly TimeSpan AccrualStep = TimeSpan.FromHours(1);
    private static readonly TimeSpan UpdateInterval = TimeSpan.FromSeconds(5);

    [Dependency] private Content.Server._NC.Localization.NCRecipientCultureSystem _culture = default!;
    [Dependency] private Content.Server._NC.Hints.NCHintSystem _hints = default!;
    [Dependency] private IServerDbManager _database = default!;
    [Dependency] private IServerPreferencesManager _preferences = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private ITaskManager _tasks = default!;
    [Dependency] private IChatManager _chat = default!;
    [Dependency] private NCRoundRestoreContextSystem _restore = default!;
    [Dependency] private NCActiveWorldTimeSystem _worldTime = default!;
    [Dependency] private NCBankSystem _bank = default!;

    private readonly Dictionary<int, LoanBook> _books = new();
    private TimeSpan _nextUpdate;

    public NCLoanTermsPrototype Terms => _prototypes.Index<NCLoanTermsPrototype>(NCLoanTermsPrototype.DefaultId);

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<PlayerSpawnCompleteEvent>(OnPlayerSpawnComplete);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(_ =>
        {
            _books.Clear();
            ClearCollectors();
        });
        SubscribeLocalEvent<NCRoundSnapshotCaptureEvent>(OnRoundSnapshotCapture);
        SubscribeLocalEvent<NCBankIncomeEvent>(OnIncome);
        InitializeShark();
        InitializeCollectors();
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        var now = _timing.CurTime;
        if (now < _nextUpdate)
            return;
        _nextUpdate = now + UpdateInterval;

        if (_worldTime.TryGetCurrentTime(out _, out var world))
        {
            foreach (var (character, book) in _books)
            {
                if (!book.Loaded)
                    continue;
                if (book.Bank is { } bank)
                    Advance(character, book, bank, world.Ticks, isBank: true);
                if (book.Shark is { } shark)
                    Advance(character, book, shark, world.Ticks, isBank: false);
            }
        }

        UpdateCollectors(now);
    }

    #region Books

    /// <summary>A character's credit history and loans. Properties so that it serializes as it is.</summary>
    private sealed class LoanBook
    {
        public int Score { get; set; }
        public Loan? Bank { get; set; }
        public Loan? Shark { get; set; }

        /// <summary>Whether the character has ever been late with a loan shark; sharks charge them more.</summary>
        public bool SharkLate { get; set; }

        [System.Text.Json.Serialization.JsonIgnore]
        public bool Loaded;
    }

    private sealed class Loan
    {
        /// <summary>For a shark's loan, the prototype of the shark who lent it.</summary>
        public string? Lender { get; set; }
        public long Principal { get; set; }
        public long Owed { get; set; }
        public int Rate { get; set; }
        public long Issued { get; set; }
        public long Due { get; set; }
        public long LastAccrual { get; set; }

        /// <summary>Terms (counted from the due date) the loan has already been marked overdue for.</summary>
        public int OverdueTerms { get; set; }
    }

    private void OnPlayerSpawnComplete(PlayerSpawnCompleteEvent args)
    {
        if (!_preferences.TryGetSelectedNCCharacterId(args.Player.UserId, out var id) || !id.IsValid)
            return;

        var character = id.Value;
        if (_books.ContainsKey(character))
            return;

        var book = new LoanBook { Score = Terms.StartingScore };
        _books[character] = book;
        if (_restore.Manifest is not { } manifest)
        {
            book.Loaded = true;
            return;
        }

        LoadBook(character, manifest.SnapshotId);
    }

    private async void LoadBook(int character, Guid snapshotId)
    {
        LoanBook? saved = null;
        var failed = false;
        try
        {
            var sections = await _database.GetNCRoundSnapshotSectionsAsync(snapshotId, SectionType, OwnerType,
                Key(character));
            if (sections is [{ ChunkIndex: 0, FormatVersion: FormatVersion } section])
                saved = JsonSerializer.Deserialize<LoanBook>(section.Payload);
        }
        catch (Exception exception)
        {
            failed = true;
            Log.Error($"Could not load the loans of character {character}: {exception}");
        }

        _tasks.RunOnMainThread(() =>
        {
            if (!_books.TryGetValue(character, out var book))
                return;

            // A book that failed to load stays closed: no new loans, and it is not written over the stored one.
            if (failed)
                return;

            if (saved != null)
            {
                book.Score = Math.Clamp(saved.Score, 0, 100);
                book.Bank = saved.Bank;
                book.Shark = saved.Shark;
                book.SharkLate = saved.SharkLate;
            }

            book.Loaded = true;
        });
    }

    private void OnRoundSnapshotCapture(NCRoundSnapshotCaptureEvent args)
    {
        foreach (var (character, book) in _books.OrderBy(pair => pair.Key))
        {
            // A book that never loaded keeps what the last snapshot had, debts included.
            if (!book.Loaded)
            {
                args.FailSection(SectionType, OwnerType, Key(character), $"Loans of character {character} not loaded");
                continue;
            }

            var loans = (book.Bank != null ? 1 : 0) + (book.Shark != null ? 1 : 0);
            args.TryAddSection(SectionType, OwnerType, Key(character), FormatVersion, loans,
                JsonSerializer.Serialize(book));
        }
    }

    private static string Key(int character) => character.ToString(CultureInfo.InvariantCulture);

    private bool TryGetBook(EntityUid body, out int character, [NotNullWhen(true)] out LoanBook? book)
    {
        character = 0;
        book = null;
        if (!TryComp<NCPlayerCharacterComponent>(body, out var marker) || marker.CharacterId <= 0)
            return false;

        character = marker.CharacterId;
        return _books.TryGetValue(character, out book) && book.Loaded;
    }

    private long Now() => _worldTime.TryGetCurrentTime(out _, out var time) ? time.Ticks : 0;

    #endregion

    #region Interest and overdue

    /// <summary>Adds the hours of interest due since the last accrual and marks a loan overdue past its term.</summary>
    private void Advance(int character, LoanBook book, Loan loan, long now, bool isBank)
    {
        var terms = Terms;
        var term = isBank ? terms.Term : SharkTerm(loan);
        var cap = (long) Math.Ceiling(loan.Principal * terms.MaximumOwedFactor);
        while (now - loan.LastAccrual >= AccrualStep.Ticks)
        {
            loan.LastAccrual += AccrualStep.Ticks;
            var perStep = loan.Principal * loan.Rate / 100.0 * (AccrualStep / term);
            loan.Owed = Math.Min(cap, loan.Owed + (long) Math.Ceiling(perStep));
        }

        if (now < loan.Due + loan.OverdueTerms * term.Ticks)
            return;

        loan.OverdueTerms++;
        if (isBank)
        {
            Score(book, loan.OverdueTerms == 1 ? terms.ScoreOverdue : terms.ScoreStillOverdue);
            Notify(character, () => Loc.GetString("nc-loan-bank-overdue", ("owed", loan.Owed)));
        }
        else
        {
            book.SharkLate = true;
            Notify(character, () => Loc.GetString("nc-loan-shark-overdue", ("owed", loan.Owed)));
        }
    }

    private TimeSpan SharkTerm(Loan loan)
    {
        return loan.Lender != null && _prototypes.TryIndex<EntityPrototype>(loan.Lender, out var prototype) &&
               prototype.TryGetComponent<NCLoanSharkComponent>(out var shark, EntityManager.ComponentFactory)
            ? shark.Term
            : TimeSpan.FromHours(3);
    }

    private static void Score(LoanBook book, int change)
    {
        book.Score = Math.Clamp(book.Score + change, 0, 100);
    }

    private static int MinutesLeft(Loan loan, long now)
    {
        return (int) Math.Floor(TimeSpan.FromTicks(loan.Due - now).TotalMinutes);
    }

    /// <summary>Puts a payment towards a loan; a loan paid in full is closed. Returns whether it closed.</summary>
    private bool Repay(LoanBook book, Loan loan, long amount, bool isBank)
    {
        loan.Owed = Math.Max(0, loan.Owed - amount);
        if (loan.Owed > 0)
            return false;

        if (isBank)
        {
            Score(book, loan.OverdueTerms == 0 ? Terms.ScoreRepaidOnTime : Terms.ScoreRepaidLate);
            book.Bank = null;
        }
        else
        {
            book.Shark = null;
        }

        return true;
    }

    private void Notify(int character, Func<string> message)
    {
        if (TryGetBody(character, out var body) && TryComp<ActorComponent>(body, out var actor))
            _chat.DispatchServerMessage(actor.PlayerSession, _culture.For(actor.PlayerSession, message));
    }

    private bool TryGetBody(int character, out EntityUid body)
    {
        var query = EntityQueryEnumerator<NCPlayerCharacterComponent>();
        while (query.MoveNext(out var uid, out var marker))
        {
            if (marker.CharacterId != character)
                continue;
            body = uid;
            return true;
        }

        body = default;
        return false;
    }

    #endregion

    #region Bank

    /// <summary>The most the bank lends at a credit score.</summary>
    public long BankLimit(int score)
    {
        var share = Math.Clamp(score, 0, 100) / 100.0;
        return (long) (Math.Floor(Terms.MaximumLimit * share * share / 100.0) * 100);
    }

    /// <summary>The bank's rate over a whole term at a credit score, in percent.</summary>
    public int BankRate(int score)
    {
        var terms = Terms;
        return (int) Math.Round(terms.WorstRate - (terms.WorstRate - terms.BestRate) * Math.Clamp(score, 0, 100) / 100.0);
    }

    /// <summary>The user's bank loan and credit for the ATM, or null when their book is not loaded.</summary>
    public NCLoanSummary? GetBankSummary(EntityUid user)
    {
        if (!TryGetBook(user, out _, out var book))
            return null;

        var limit = BankLimit(book.Score);
        var rate = BankRate(book.Score);
        if (book.Bank is not { } loan)
            return new NCLoanSummary(false, 0, 0, 0, 0, book.Score, limit, rate, Terms.MinimumLoan);

        return new NCLoanSummary(true, loan.Principal, loan.Owed, loan.Rate, MinutesLeft(loan, Now()), book.Score,
            limit, rate, Terms.MinimumLoan);
    }

    /// <summary>Takes a bank loan onto the user's account.</summary>
    public bool TryBorrowBank(EntityUid user, long amount, out string? error)
    {
        error = null;
        if (!TryGetBook(user, out _, out var book) || !_bank.TryGetCharacterAccount(user, out var account) ||
            !_worldTime.TryGetCurrentTime(out _, out var world))
        {
            error = "nc-loan-error-unavailable";
            return false;
        }

        if (book.Bank != null)
        {
            error = "nc-loan-error-has-loan";
            return false;
        }

        var terms = Terms;
        if (amount < terms.MinimumLoan || amount > BankLimit(book.Score))
        {
            error = "nc-loan-error-amount";
            return false;
        }

        var now = world.Ticks;
        book.Bank = new Loan
        {
            Principal = amount,
            Owed = amount,
            Rate = BankRate(book.Score),
            Issued = now,
            Due = now + terms.Term.Ticks,
            LastAccrual = now,
        };
        _bank.TryIssueLoan(account, amount, BankNote);
        _hints.TryShow(user, "NCHintLoan"); // NC
        return true;
    }

    /// <summary>Pays a bank loan from the user's account. Returns what was paid.</summary>
    public long TryRepayBank(EntityUid user, long amount)
    {
        if (amount <= 0 || !TryGetBook(user, out _, out var book) || book.Bank is not { } loan ||
            !_bank.TryGetCharacterAccount(user, out var account))
        {
            return 0;
        }

        var paid = _bank.CollectLoan(account, Math.Min(amount, loan.Owed), BankNote);
        Repay(book, loan, paid, isBank: true);
        return paid;
    }

    /// <summary>A quarter of each salary goes to a running bank loan, and all income to an overdue one.</summary>
    private void OnIncome(ref NCBankIncomeEvent args)
    {
        if (args.Account.ProfileId is not { } character || !_books.TryGetValue(character, out var book) ||
            !book.Loaded)
        {
            return;
        }

        if (args.Kind == NCBankTransactionKind.Salary)
            Score(book, Terms.ScoreSalary);

        if (book.Bank is not { } loan)
            return;

        var overdue = loan.OverdueTerms > 0;
        long share;
        if (overdue)
            share = args.Amount;
        else if (args.Kind == NCBankTransactionKind.Salary)
            share = (long) Math.Ceiling(args.Amount * Terms.SalaryShare);
        else
            return;

        var paid = _bank.CollectLoan(args.Account, Math.Min(share, loan.Owed), BankNote);
        if (paid <= 0)
            return;

        var closed = Repay(book, loan, paid, isBank: true);
        Notify(character, () => Loc.GetString(closed ? "nc-loan-bank-garnished-closed" : "nc-loan-bank-garnished",
            ("paid", paid), ("owed", loan.Owed)));
    }

    #endregion

    #region Admin

    /// <summary>A loaded character's book as text, for the admin command.</summary>
    public string? Describe(int character)
    {
        if (!_books.TryGetValue(character, out var book))
            return null;

        var now = Now();
        var text = Loc.GetString("nc-loan-admin-book", ("character", character), ("score", book.Score),
            ("loaded", book.Loaded), ("sharkLate", book.SharkLate));
        if (book.Bank is { } bank)
        {
            text += "\n" + Loc.GetString("nc-loan-admin-loan", ("lender", "bank"), ("principal", bank.Principal),
                ("owed", bank.Owed), ("rate", bank.Rate), ("minutes", MinutesLeft(bank, now)));
        }

        if (book.Shark is { } shark)
        {
            text += "\n" + Loc.GetString("nc-loan-admin-loan", ("lender", shark.Lender ?? "shark"),
                ("principal", shark.Principal), ("owed", shark.Owed), ("rate", shark.Rate),
                ("minutes", MinutesLeft(shark, now)));
        }

        return text;
    }

    public bool TrySetScore(int character, int score)
    {
        if (!_books.TryGetValue(character, out var book) || !book.Loaded)
            return false;
        book.Score = Math.Clamp(score, 0, 100);
        return true;
    }

    /// <summary>Forgives every debt of a loaded character.</summary>
    public bool TryClear(int character)
    {
        if (!_books.TryGetValue(character, out var book) || !book.Loaded)
            return false;
        book.Bank = null;
        book.Shark = null;
        CallOffCollectors(character);
        return true;
    }

    #endregion
}
