// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using System.Linq;
using Content.Server._NC.Bank;
using Content.Shared._NC.Bank;
using Content.Shared._NC.Cleanup;
using Content.Shared._NC.Pawn;
using Content.Shared.FixedPoint;
using Content.Shared.GameTicking;
using Content.Shared.Mind;
using Content.Shared.Mobs.Components;
using Content.Shared.Popups;
using Content.Shared.Roles;
using Content.Shared.Roles.Jobs;
using Robust.Server.Audio;
using Robust.Server.GameObjects;
using Robust.Shared.Audio;
using Robust.Shared.Containers;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;
using Robust.Shared.Physics.Components;

namespace Content.Server._NC.Cleanup;

/// <summary>
/// The city cleaning service's pay. A depot terminal counts what lies on the depot pallets beside it and, on a button
/// press, pays <see cref="NCCleanupRatesPrototype.PricePerItem"/> for every item and takes all of it away. Dirt mopped
/// off the floor is paid the same way by volume. Either way the department's staff earn it: a share goes to the
/// worker's account as a bonus and the rest to the department budget.
/// </summary>
public sealed partial class NCCleanupSystem : EntitySystem
{
    private static readonly SoundSpecifier SendSound = new SoundPathSpecifier("/Audio/Effects/kaching.ogg");
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(1);

    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private UserInterfaceSystem _ui = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private SharedContainerSystem _containers = default!;
    [Dependency] private SharedMindSystem _minds = default!;
    [Dependency] private SharedJobSystem _jobs = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private AudioSystem _audio = default!;
    [Dependency] private NCBankSystem _bank = default!;
    [Dependency] private Content.Server._NC.Hints.NCHintSystem _hints = default!;

    /// <summary>Dirt mopped by each worker that has not yet added up to a paid item.</summary>
    private readonly Dictionary<EntityUid, FixedPoint2> _dirt = new();

    private TimeSpan _nextRefresh;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<NCCleanupDepotComponent, BoundUIOpenedEvent>((ent, ref _) => UpdateUi(ent));
        SubscribeLocalEvent<NCCleanupDepotComponent, NCCleanupSendMessage>(OnSend);
        SubscribeLocalEvent<NCPuddleMoppedEvent>(OnPuddleMopped);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(_ => _dirt.Clear());
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        if (_timing.CurTime < _nextRefresh)
            return;

        _nextRefresh = _timing.CurTime + RefreshInterval;
        var query = EntityQueryEnumerator<NCCleanupDepotComponent>();
        while (query.MoveNext(out var uid, out var depot))
        {
            if (_ui.IsUiOpen(uid, NCCleanupUiKey.Key))
                UpdateUi((uid, depot));
        }
    }

    private bool TryPay(NCCleanupRatesPrototype rates, EntityUid user, long total, string note, out long bonus)
    {
        bonus = 0;
        if (!_bank.TryGetCharacterAccount(user, out var account) ||
            !_bank.TryPayCleanup(rates.Department, user, account, total, rates.BonusShare, note, out bonus))
        {
            return false;
        }

        _hints.TryShow(user, "NCHintCleanupPay"); // NC
        return true;
    }

    #region Staff

    /// <summary>Whether the user holds one of the jobs of the department these rates pay.</summary>
    public bool IsCleaner(EntityUid user, NCCleanupRatesPrototype rates)
    {
        return _prototypes.TryIndex(rates.Department, out var bankDepartment) &&
               bankDepartment.Department is { } departmentId &&
               _prototypes.TryIndex(departmentId, out var department) &&
               _minds.TryGetMind(user, out var mindId, out _) &&
               _jobs.MindTryGetJobId(mindId, out var job) &&
               job is { } jobId &&
               department.Roles.Contains(jobId);
    }

    #endregion

    #region Depot

    /// <summary>The depot pallets that serve a terminal.</summary>
    public HashSet<Entity<NCCleanupPalletComponent>> GetPallets(Entity<NCCleanupDepotComponent> depot)
    {
        return _lookup.GetEntitiesInRange<NCCleanupPalletComponent>(Transform(depot).Coordinates, depot.Comp.PalletRange);
    }

    /// <summary>
    /// Everything lying on the pallets, contents of crates and bags included, never mobs or fixtures. What a lathe
    /// printed is refused (printing paper for pay would be free money) and stays where it lies.
    /// </summary>
    public List<EntityUid> GetGoods(IEnumerable<Entity<NCCleanupPalletComponent>> pallets)
    {
        var goods = new List<EntityUid>();
        var seen = new HashSet<EntityUid>();
        foreach (var pallet in pallets)
        {
            foreach (var entity in _lookup.GetEntitiesIntersecting(pallet, LookupFlags.Dynamic | LookupFlags.Sundries))
            {
                // Sounds, effects and markers lie on the pallet too; only physical things are goods.
                if (entity != pallet.Owner && HasComp<PhysicsComponent>(entity) &&
                    !HasComp<Robust.Shared.Audio.Components.AudioComponent>(entity))
                    Collect(entity, goods, seen);
            }
        }

        return goods;
    }

    private void Collect(EntityUid entity, List<EntityUid> goods, HashSet<EntityUid> seen)
    {
        if (!seen.Add(entity) || HasComp<MobStateComponent>(entity) || Transform(entity).Anchored)
            return;

        if (!HasComp<NCPrintedItemComponent>(entity))
            goods.Add(entity);

        if (!TryComp<ContainerManagerComponent>(entity, out var manager))
            return;

        foreach (var container in _containers.GetAllContainers(entity, manager))
        {
            foreach (var contained in container.ContainedEntities)
                Collect(contained, goods, seen);
        }
    }

    private void OnSend(Entity<NCCleanupDepotComponent> ent, ref NCCleanupSendMessage args)
    {
        TrySend(ent, args.Actor);
        UpdateUi(ent);
    }

    /// <summary>Pays for everything on the pallets and takes it away.</summary>
    public bool TrySend(Entity<NCCleanupDepotComponent> depot, EntityUid user)
    {
        if (!CanSend(depot, user, out var rates, out var goods))
            return false;

        var total = (long) goods.Count * rates.PricePerItem;
        if (!TryPay(rates, user, total, "depot", out var bonus))
        {
            _popup.PopupEntity(() => Loc.GetString("nc-bank-offline"), depot, user);
            return false;
        }

        // A container goes with its contents, which are in the list as well.
        foreach (var item in goods)
        {
            if (!TerminatingOrDeleted(item))
                QueueDel(item);
        }

        _audio.PlayPvs(SendSound, depot);
        _popup.PopupEntity(() => Loc.GetString("nc-cleanup-sent",
            ("count", goods.Count),
            ("bonus", bonus),
            ("budget", total - bonus)), depot, user);
        return true;
    }

    /// <summary>Checks the user may hand in and that there is something to hand in; changes nothing.</summary>
    public bool CanSend(
        Entity<NCCleanupDepotComponent> depot,
        EntityUid user,
        out NCCleanupRatesPrototype rates,
        out List<EntityUid> goods,
        bool quiet = false)
    {
        goods = new List<EntityUid>();
        if (!_prototypes.TryIndex(depot.Comp.Rates, out var found))
        {
            rates = default!;
            return false;
        }

        rates = found;
        if (!IsCleaner(user, rates))
        {
            if (!quiet)
                _popup.PopupEntity(() => Loc.GetString("nc-cleanup-not-staff"), depot, user);
            return false;
        }

        var pallets = GetPallets(depot);
        if (pallets.Count == 0)
        {
            if (!quiet)
                _popup.PopupEntity(() => Loc.GetString("nc-cleanup-no-pallet"), depot, user);
            return false;
        }

        goods = GetGoods(pallets);
        if (goods.Count == 0)
        {
            if (!quiet)
                _popup.PopupEntity(() => Loc.GetString("nc-cleanup-nothing"), depot, user);
            return false;
        }

        return true;
    }

    private void UpdateUi(Entity<NCCleanupDepotComponent> ent)
    {
        if (!_prototypes.TryIndex(ent.Comp.Rates, out var rates))
            return;

        var actor = _ui.GetActors(ent.Owner, NCCleanupUiKey.Key).Select(uid => (EntityUid?) uid).FirstOrDefault();
        var pallets = GetPallets(ent);
        var items = GetGoods(pallets).Count;
        var total = (long) items * rates.PricePerItem;
        var bonus = (long) Math.Round(total * Math.Clamp(rates.BonusShare, 0f, 1f), MidpointRounding.AwayFromZero);

        _ui.SetUiState(ent.Owner, NCCleanupUiKey.Key, new NCCleanupUiState(
            pallets.Count > 0,
            actor != null && IsCleaner(actor.Value, rates),
            items,
            rates.PricePerItem,
            total,
            bonus,
            total - bonus));
    }

    #endregion

    #region Mopping

    private void OnPuddleMopped(ref NCPuddleMoppedEvent args)
    {
        if (args.Volume <= FixedPoint2.Zero ||
            !_prototypes.TryIndex<NCCleanupRatesPrototype>(NCCleanupRatesPrototype.DefaultId, out var rates) ||
            rates.PuddleUnitVolume <= FixedPoint2.Zero ||
            !IsCleaner(args.User, rates))
        {
            return;
        }

        var dirt = _dirt.GetValueOrDefault(args.User) + args.Volume;
        var items = (int) (dirt / rates.PuddleUnitVolume).Float();
        _dirt[args.User] = dirt - rates.PuddleUnitVolume * items;
        if (items <= 0)
            return;

        var total = (long) items * rates.PricePerItem;
        if (!TryPay(rates, args.User, total, "mop", out var bonus))
        {
            // Without an account to credit the dirt stays unpaid for later.
            _dirt[args.User] = dirt;
            return;
        }

        _popup.PopupEntity(() => Loc.GetString("nc-cleanup-mopped", ("bonus", bonus), ("budget", total - bonus)),
            args.User, args.User);
    }

    #endregion
}
