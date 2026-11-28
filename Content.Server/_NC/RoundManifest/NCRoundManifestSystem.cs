// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using System.Linq;
using Content.Server._NC.Bank;
using Content.Server._NC.Dispatch;
using Content.Server._NC.Fixers;
using Content.Server._NC.Identity;
using Content.Server._NC.LivingCity.Police;
using Content.Server._NC.Pawn;
using Content.Server.Discord;
using Content.Server.GameTicking;
using Content.Server.Preferences.Managers;
using Content.Shared._NC.Bank;
using Content.Shared._NC.Corporations;
using Content.Shared._NC.Fixers;
using Content.Shared._NC.RoundManifest;
using Content.Shared.CCVar;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Prototypes;
using Content.Shared.GameTicking;
using Content.Shared.Mind;
using Content.Shared.Mobs;
using Content.Shared.Roles;
using Content.Shared.Roles.Jobs;
using Robust.Server.Player;
using Robust.Shared.Configuration;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;

namespace Content.Server._NC.RoundManifest;

/// <summary>
/// The Night City round-end manifest: the city's money, departments, corporations, fixer work, NCPD and Trauma
/// Team, and an obituary. A short summary goes into the round information text, the full manifest into tabs of the
/// round-end window (each player also gets their own round), and the same report to a Discord channel when
/// <see cref="CCVars.NCDiscordManifestWebhook"/> is set.
/// </summary>
public sealed partial class NCRoundManifestSystem : EntitySystem
{
    private const int TopCount = 3;

    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private IPlayerManager _players = default!;
    [Dependency] private IServerPreferencesManager _preferences = default!;
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private DiscordWebhook _discord = default!;
    [Dependency] private GameTicker _ticker = default!;
    [Dependency] private SharedMindSystem _minds = default!;
    [Dependency] private SharedJobSystem _jobs = default!;
    [Dependency] private Content.Shared.Damage.Systems.DamageableSystem _damageable = default!;
    [Dependency] private NCBankSystem _bank = default!;
    [Dependency] private NCDispatchSystem _dispatch = default!;
    [Dependency] private NCStreetReputationSystem _reputation = default!;
    [Dependency] private NCPawnSystem _pawn = default!;

    private readonly Dictionary<int, (string Name, string Job)> _characters = new();
    private readonly Dictionary<NetUserId, int> _profiles = new();
    private readonly Dictionary<string, (int Taken, int Completed, int Failed, long Paid)> _fixers = new();
    private readonly Dictionary<int, (int Completed, int Failed, long Rewards)> _missions = new();
    private readonly Dictionary<EntityUid, (int Profile, NCManifestDeath Death)> _deaths = new();
    private readonly HashSet<string> _warrants = new();
    private int _fines;
    private long _fineAmount;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<PlayerSpawnCompleteEvent>(OnPlayerSpawnComplete);
        SubscribeLocalEvent<NCFixerMissionEvent>(OnFixerMission);
        SubscribeLocalEvent<NCPoliceFineIssuedEvent>(OnFineIssued);
        SubscribeLocalEvent<NCPoliceWantedPersistedEvent>(OnWanted);
        SubscribeLocalEvent<MobStateChangedEvent>(OnMobStateChanged);
        SubscribeLocalEvent<RoundEndTextAppendEvent>(OnRoundEndText);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRoundRestart);
    }

    private void OnRoundRestart(RoundRestartCleanupEvent args)
    {
        _characters.Clear();
        _profiles.Clear();
        _fixers.Clear();
        _missions.Clear();
        _deaths.Clear();
        _warrants.Clear();
        _fines = 0;
        _fineAmount = 0;
    }

    #region Collecting

    private void OnPlayerSpawnComplete(PlayerSpawnCompleteEvent args)
    {
        if (!_preferences.TryGetSelectedNCCharacterId(args.Player.UserId, out var characterId) || !characterId.IsValid)
            return;

        var job = args.JobId is { } jobId && _prototypes.TryIndex<JobPrototype>(jobId, out var prototype)
            ? prototype.LocalizedName
            : string.Empty;
        _characters[characterId.Value] = (Name(args.Mob), job);
        _profiles[args.Player.UserId] = characterId.Value;
    }

    private void OnFixerMission(NCFixerMissionEvent args)
    {
        var fixer = _fixers.GetValueOrDefault(args.Fixer.Id);
        var mission = _missions.GetValueOrDefault(args.ProfileId);
        switch (args.Outcome)
        {
            case NCFixerMissionOutcome.Taken:
                fixer.Taken++;
                break;
            case NCFixerMissionOutcome.Completed:
                fixer.Completed++;
                fixer.Paid += args.Reward;
                mission.Completed++;
                mission.Rewards += args.Reward;
                break;
            case NCFixerMissionOutcome.Failed:
                fixer.Failed++;
                mission.Failed++;
                break;
        }

        _fixers[args.Fixer.Id] = fixer;
        _missions[args.ProfileId] = mission;
    }

    private void OnFineIssued(NCPoliceFineIssuedEvent args)
    {
        _fines++;
        _fineAmount += args.Amount;
    }

    private void OnWanted(NCPoliceWantedPersistedEvent args)
    {
        _warrants.Add(args.Record.Snapshot.WantedId.ToString());
    }

    /// <summary>Characters who die enter the obituary; one who is brought back leaves it again.</summary>
    private void OnMobStateChanged(MobStateChangedEvent args)
    {
        if (args.NewMobState != MobState.Dead)
        {
            if (args.OldMobState == MobState.Dead)
                _deaths.Remove(args.Target);
            return;
        }

        if (!_minds.TryGetMind(args.Target, out var mindId, out _) ||
            !TryComp<NCCharacterIdentityComponent>(mindId, out var identity) ||
            !identity.CharacterId.IsValid)
        {
            return;
        }

        var job = _jobs.MindTryGetJobName(mindId, out var name) ? name : string.Empty;
        _deaths[args.Target] = (identity.CharacterId.Value, new NCManifestDeath(
            Name(args.Target),
            job,
            _dispatch.DescribeLocation(args.Target),
            _ticker.RoundDuration(),
            DescribeCause(args.Target)));
    }

    private string DescribeCause(EntityUid body)
    {
        if (!TryComp<DamageableComponent>(body, out var damageable))
            return Loc.GetString("nc-manifest-cause-unknown");

        var damage = _damageable.GetAllDamage((body, damageable));
        if (damage.DamageDict.Count == 0)
            return Loc.GetString("nc-manifest-cause-unknown");

        var worst = damage.DamageDict.MaxBy(pair => pair.Value);
        if (worst.Value <= 0 || !_prototypes.TryIndex<DamageTypePrototype>(worst.Key, out var type))
            return Loc.GetString("nc-manifest-cause-unknown");

        return type.LocalizedName;
    }

    #endregion

    #region Building

    /// <summary>Builds the common manifest of the round so far, without a personal summary.</summary>
    public NCRoundManifestEvent BuildManifest()
    {
        var accounts = _bank.GetLoadedAccounts().ToList();
        var characters = accounts.Where(account => account.ProfileId != null).ToList();

        long Sum(IEnumerable<NCBankAccountRecord> list, NCBankTransactionKind kind) =>
            list.Sum(account => _bank.GetRoundTally(account, kind).Sum);

        var city = new NCManifestCity(
            accounts.Sum(_bank.GetRoundStartBalance),
            accounts.Sum(account => account.Balance),
            Sum(characters, NCBankTransactionKind.Salary),
            _bank.RoundFees,
            -Sum(characters, NCBankTransactionKind.Purchase),
            -Sum(accounts, NCBankTransactionKind.Rent),
            Sum(accounts, NCBankTransactionKind.ContractReward),
            _fixers.Values.Sum(fixer => fixer.Paid),
            Sum(accounts.Where(account => account.Department != null), NCBankTransactionKind.ServicePayment),
            Sum(accounts, NCBankTransactionKind.AdminGrant) + Sum(accounts, NCBankTransactionKind.AdminWithdrawal),
            _pawn.Entries.Count,
            _pawn.Entries.Sum(entry => (long) entry.Payout),
            _fines,
            _fineAmount,
            _warrants.Count);

        var departments = new List<NCManifestDepartment>();
        foreach (var department in _prototypes.EnumeratePrototypes<NCBankDepartmentPrototype>().OrderBy(d => d.ID))
        {
            if (department.Department == null || !_bank.TryGetDepartmentAccount(department.ID, out var account))
                continue;

            departments.Add(new NCManifestDepartment(
                _bank.GetDepartmentName(account) ?? department.ID,
                _bank.GetRoundStartBalance(account),
                account.Balance,
                -_bank.GetRoundTally(account, NCBankTransactionKind.Salary).Sum,
                _bank.GetRoundTally(account, NCBankTransactionKind.SalaryMissed).Count));
        }

        var corporations = new List<NCManifestCorporation>();
        foreach (var sales in _prototypes.EnumeratePrototypes<NCCorpSalesPrototype>().OrderBy(s => s.ID))
        {
            if (!_bank.TryGetDepartmentAccount(sales.Department, out var office))
                continue;

            var hq = _bank.TryGetDepartmentAccount(sales.Corporation, out var hqAccount)
                ? _bank.GetRoundTally(hqAccount, NCBankTransactionKind.ContractReward).Sum
                : 0;
            var contracts = _bank.GetRoundTally(office, NCBankTransactionKind.ContractReward);
            var supply = _bank.GetRoundTally(office, NCBankTransactionKind.Purchase);
            corporations.Add(new NCManifestCorporation(Loc.GetString(sales.Name), contracts.Count, contracts.Sum, hq,
                supply.Count, -supply.Sum));
        }

        var fixers = new List<NCManifestFixer>();
        foreach (var (id, stats) in _fixers.OrderByDescending(pair => pair.Value.Completed))
        {
            var name = _prototypes.TryIndex<NCFixerPrototype>(id, out var fixer) ? Loc.GetString(fixer.Name) : id;
            fixers.Add(new NCManifestFixer(name, stats.Taken, stats.Completed, stats.Failed, stats.Paid));
        }

        var earners = characters
            .Select(account => (account.ProfileId!.Value, account.Balance - _bank.GetRoundStartBalance(account)))
            .Where(pair => pair.Item2 > 0 && _characters.ContainsKey(pair.Item1))
            .OrderByDescending(pair => pair.Item2)
            .Take(TopCount)
            .Select(pair => new NCManifestRanking(_characters[pair.Item1].Name, pair.Item2))
            .ToList();

        var mercenaries = _missions
            .Where(pair => pair.Value.Rewards > 0 && _characters.ContainsKey(pair.Key))
            .OrderByDescending(pair => pair.Value.Rewards)
            .Take(TopCount)
            .Select(pair => new NCManifestRanking(_characters[pair.Key].Name, pair.Value.Rewards))
            .ToList();

        var reputation = _reputation.GetRoundDeltas()
            .Where(pair => pair.Value > 0 && _characters.ContainsKey(pair.Key))
            .OrderByDescending(pair => pair.Value)
            .Take(TopCount)
            .Select(pair => new NCManifestRanking(_characters[pair.Key].Name, pair.Value))
            .ToList();

        var services = new List<NCManifestService>();
        foreach (var service in _prototypes.EnumeratePrototypes<Content.Shared._NC.Dispatch.NCEmergencyServicePrototype>().OrderBy(s => s.ID))
        {
            var stats = _dispatch.GetRoundStats(service.ID);
            var revenue = service.Account is { } accountId && _bank.TryGetDepartmentAccount(accountId, out var account)
                ? _bank.GetRoundTally(account, NCBankTransactionKind.ServicePayment).Sum
                : 0;
            services.Add(new NCManifestService(Loc.GetString(service.Name), stats.Incidents, stats.Calls, stats.PaidCalls,
                stats.SubscriberCalls, stats.Biomonitor, stats.Shootings, stats.Arrivals, stats.AverageArrival,
                stats.Late, stats.Refunded, revenue));
        }

        var obituary = _deaths
            .Where(pair => !TerminatingOrDeleted(pair.Key))
            .Select(pair => pair.Value.Death)
            .OrderBy(death => death.Time)
            .ToList();

        return new NCRoundManifestEvent(_ticker.RoundId, city, departments, corporations, fixers, earners, mercenaries,
            reputation, services, obituary, null);
    }

    /// <summary>A player's own round: their character's money, fixer work and reputation.</summary>
    public NCManifestPersonal? BuildPersonal(NetUserId user)
    {
        if (!_profiles.TryGetValue(user, out var profile) || !_characters.TryGetValue(profile, out var character))
            return null;

        long start = 0, end = 0, earned = 0, spent = 0;
        if (_bank.TryGetProfileAccount(profile, out var account))
        {
            start = _bank.GetRoundStartBalance(account);
            end = account.Balance;
            foreach (var kind in Enum.GetValues<NCBankTransactionKind>())
            {
                var sum = _bank.GetRoundTally(account, kind).Sum;
                if (sum > 0)
                    earned += sum;
                else
                    spent -= sum;
            }
        }

        var missions = _missions.GetValueOrDefault(profile);
        return new NCManifestPersonal(
            character.Name,
            character.Job,
            start,
            end,
            earned,
            spent,
            missions.Completed,
            missions.Failed,
            missions.Rewards,
            _reputation.GetRoundDeltas().GetValueOrDefault(profile),
            _deaths.Values.Any(death => death.Profile == profile));
    }

    #endregion

    #region Round end

    private void OnRoundEndText(RoundEndTextAppendEvent args)
    {
        var manifest = BuildManifest();
        AppendSummary(args, manifest);

        foreach (var session in _players.Sessions)
            RaiseNetworkEvent(manifest.WithPersonal(BuildPersonal(session.UserId)), session);

        SendToDiscord(manifest);
    }

    private void AppendSummary(RoundEndTextAppendEvent args, NCRoundManifestEvent manifest)
    {
        var city = manifest.City;
        args.AddLine(Loc.GetString("nc-manifest-text-header"));
        args.AddLine(Loc.GetString("nc-manifest-text-money",
            ("start", city.BankStart), ("end", city.BankEnd), ("delta", city.BankEnd - city.BankStart)));
        args.AddLine(Loc.GetString("nc-manifest-text-flows",
            ("salaries", city.Salaries), ("contracts", city.ContractRewards), ("fixers", city.FixerRewards),
            ("fees", city.Fees)));

        foreach (var corporation in manifest.Corporations)
        {
            args.AddLine(Loc.GetString("nc-manifest-text-corporation",
                ("name", corporation.Name), ("contracts", corporation.Contracts), ("profit", corporation.Profit)));
        }

        if (manifest.TopEarners.FirstOrDefault() is { } richest)
            args.AddLine(Loc.GetString("nc-manifest-text-richest", ("name", richest.Name), ("amount", richest.Value)));
        if (manifest.TopMercenaries.FirstOrDefault() is { } mercenary)
            args.AddLine(Loc.GetString("nc-manifest-text-mercenary", ("name", mercenary.Name), ("amount", mercenary.Value)));

        args.AddLine(Loc.GetString("nc-manifest-text-deaths", ("count", manifest.Obituary.Count)));
        args.AddLine(Loc.GetString("nc-manifest-text-tabs"));
        args.AddLine(string.Empty);
    }

    #endregion
}
