// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Content.Server._NC.Bank;
using Content.Server._NC.LivingCity.Identity;
using Content.Server._NC.LivingCity.Police;
using Content.Server._NC.LivingCity.Time;
using Content.Server._NC.Persistence.RoundSnapshot;
using Content.Server.Database;
using Content.Server.Preferences.Managers;
using Content.Shared._NC.Identity;
using Content.Shared._NC.Persistence.Identity;
using Content.Shared._NC.Licenses;
using Content.Shared._NC.Vehicle.AV.Components;
using Content.Shared._NC.Vehicle.Components;
using Content.Shared.Access.Systems;
using Content.Shared.Explosion.Components;
using Content.Shared.GameTicking;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Inventory;
using Content.Shared.Popups;
using Content.Shared.Shuttles.Components;
using Content.Shared.Tag;
using Content.Shared.Trigger.Components.Triggers;
using Content.Shared.Weapons.Ranged.Components;
using Robust.Server.GameObjects;
using Robust.Shared.Asynchronous;
using Robust.Shared.Containers;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._NC.Licenses;

/// <summary>
/// City Hall licences, after the Night City 2045 sourcebook: automatic, sniper and heavy weapons need a weapons
/// licence, grenades and explosives a demolitions licence, cars a driving licence and AVs a pilot's licence. A licence
/// is bought at the City Hall terminal against the buyer's own SIN or CIN and belongs to the character (a stolen card
/// carries none); it is kept per character in the round snapshot and timed in active world time.
/// </summary>
/// <remarks>
/// Without the licence nothing is blocked; the police finds out. An arrest by the NPC police takes unlicensed guns
/// and explosives away and adds a fine for each kind, and one for driving or flying without a licence this round.
/// The ID scanner lists the licences of the person whose biometrics it reads.
/// </remarks>
public sealed partial class NCLicenseSystem : EntitySystem
{
    public static readonly ProtoId<NCLicensePrototype> Weapons = "NCLicenseWeapons";
    public static readonly ProtoId<NCLicensePrototype> Explosives = "NCLicenseExplosives";
    public static readonly ProtoId<NCLicensePrototype> Driver = "NCLicenseDriver";
    public static readonly ProtoId<NCLicensePrototype> Pilot = "NCLicensePilot";

    private const string SectionType = "licenses";
    private const string OwnerType = "character";
    private const int FormatVersion = 1;
    private const string Issuer = "City Hall";
    private static readonly ProtoId<TagPrototype> GrenadeTag = "Grenade";
    private static readonly ProtoId<TagPrototype> HandGrenadeTag = "HandGrenade";
    private static readonly TimeSpan FineDue = TimeSpan.FromDays(1);
    private static readonly TimeSpan TrafficCheck = TimeSpan.FromSeconds(2);

    [Dependency] private IServerDbManager _database = default!;
    [Dependency] private IServerPreferencesManager _preferences = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private ITaskManager _tasks = default!;
    [Dependency] private NCRoundRestoreContextSystem _restore = default!;
    [Dependency] private NCActiveWorldTimeSystem _worldTime = default!;
    [Dependency] private NCBankSystem _bank = default!;
    [Dependency] private NCPoliceFineRegistrySystem _fines = default!;
    [Dependency] private SharedIdCardSystem _idCards = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedContainerSystem _containers = default!;
    [Dependency] private TagSystem _tags = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private UserInterfaceSystem _ui = default!;

    /// <summary>Licences of every character that entered this round: licence id to expiry ticks (-1: for good).</summary>
    private readonly Dictionary<int, Dictionary<string, long>> _books = new();

    /// <summary>Characters caught driving or flying without a licence this round, by licence.</summary>
    private readonly HashSet<(int Character, string License)> _trafficOffences = new();

    private TimeSpan _nextTrafficCheck;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<PlayerSpawnCompleteEvent>(OnPlayerSpawnComplete);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(_ =>
        {
            _books.Clear();
            _trafficOffences.Clear();
        });
        SubscribeLocalEvent<NCRoundSnapshotCaptureEvent>(OnRoundSnapshotCapture);
        SubscribeLocalEvent<NCLicenseTerminalComponent, BoundUIOpenedEvent>((ent, ref _) => UpdateUi(ent));
        SubscribeLocalEvent<NCLicenseTerminalComponent, NCLicenseBuyMessage>(OnBuy);
    }

    #region Books

    private void OnPlayerSpawnComplete(PlayerSpawnCompleteEvent args)
    {
        if (!_preferences.TryGetSelectedNCCharacterId(args.Player.UserId, out var id) || !id.IsValid)
            return;

        var character = id.Value;
        if (_books.ContainsKey(character))
            return;

        _books[character] = new Dictionary<string, long>();
        LoadBook(character);
    }

    private async void LoadBook(int character)
    {
        if (_restore.Manifest is not { } manifest)
            return;

        Dictionary<string, long>? saved = null;
        try
        {
            var sections = await _database.GetNCRoundSnapshotSectionsAsync(manifest.SnapshotId, SectionType,
                OwnerType, Key(character));
            if (sections is [{ ChunkIndex: 0, FormatVersion: FormatVersion } section])
                saved = JsonSerializer.Deserialize<Dictionary<string, long>>(section.Payload);
        }
        catch (Exception exception)
        {
            Log.Error($"Could not load the licences of character {character}: {exception}");
        }

        if (saved == null)
            return;

        _tasks.RunOnMainThread(() =>
        {
            if (!_books.TryGetValue(character, out var book))
                return;
            foreach (var (license, expires) in saved)
                book.TryAdd(license, expires);
        });
    }

    private void OnRoundSnapshotCapture(NCRoundSnapshotCaptureEvent args)
    {
        foreach (var (character, book) in _books.OrderBy(pair => pair.Key))
        {
            args.TryAddSection(SectionType, OwnerType, Key(character), FormatVersion, book.Count,
                JsonSerializer.Serialize(book));
        }
    }

    private long Now() => _worldTime.TryGetCurrentTime(out _, out var time) ? time.Ticks : 0;

    /// <summary>Whether the character holds the licence and it has not run out.</summary>
    public bool HasLicense(int character, ProtoId<NCLicensePrototype> license)
    {
        return _books.TryGetValue(character, out var book) && book.TryGetValue(license.Id, out var expires) &&
               (expires < 0 || expires > Now());
    }

    /// <summary>Minutes of active world time a held licence has left; -1 for good, 0 when not held.</summary>
    public int MinutesLeft(int character, ProtoId<NCLicensePrototype> license)
    {
        if (!_books.TryGetValue(character, out var book) || !book.TryGetValue(license.Id, out var expires))
            return 0;
        if (expires < 0)
            return -1;
        var left = expires - Now();
        return left <= 0 ? 0 : (int) Math.Ceiling(TimeSpan.FromTicks(left).TotalMinutes);
    }

    /// <summary>The licences a body's character holds now, for the ID scanner.</summary>
    public List<NCLicensePrototype> HeldLicenses(EntityUid body)
    {
        var held = new List<NCLicensePrototype>();
        if (!TryComp<NCPlayerCharacterComponent>(body, out var character) || character.CharacterId <= 0)
            return held;

        foreach (var license in _prototypes.EnumeratePrototypes<NCLicensePrototype>().OrderBy(p => p.Priority))
        {
            if (HasLicense(character.CharacterId, license.ID))
                held.Add(license);
        }
        return held;
    }

    private static string Key(int character) => character.ToString(CultureInfo.InvariantCulture);

    #endregion

    #region What needs a licence

    /// <summary>The licence an item needs to be carried, if any.</summary>
    public ProtoId<NCLicensePrototype>? RequiredLicense(EntityUid item)
    {
        if (TryComp<NCLicensedItemComponent>(item, out var licensed))
            return licensed.License;
        if (TryComp<GunComponent>(item, out var gun) && (gun.AvailableModes & SelectiveFire.FullAuto) != 0)
            return Weapons;
        // Hand and launcher grenades, and charges that are armed by hand, activation or sticking.
        if (_tags.HasAnyTag(item, GrenadeTag, HandGrenadeTag) ||
            HasComp<ExplosiveComponent>(item) &&
            (HasComp<TriggerOnUseComponent>(item) || HasComp<TriggerOnActivateComponent>(item) ||
             HasComp<TriggerOnStuckComponent>(item)))
        {
            return Explosives;
        }
        return null;
    }

    /// <summary>Everything a body carries that needs a licence it lacks, with that licence.</summary>
    public List<(EntityUid Item, ProtoId<NCLicensePrototype> License)> FindUnlicensed(EntityUid body, int character)
    {
        var found = new List<(EntityUid, ProtoId<NCLicensePrototype>)>();
        var pending = new Stack<EntityUid>();
        foreach (var held in _hands.EnumerateHeld(body))
            pending.Push(held);
        var slots = _inventory.GetSlotEnumerator(body);
        while (slots.NextItem(out var item))
            pending.Push(item);

        var seen = new HashSet<EntityUid>();
        while (pending.TryPop(out var item))
        {
            if (!seen.Add(item))
                continue;
            if (RequiredLicense(item) is { } license && !HasLicense(character, license))
                found.Add((item, license));
            if (!TryComp<ContainerManagerComponent>(item, out var containers))
                continue;
            foreach (var container in _containers.GetAllContainers(item, containers))
            {
                foreach (var inner in container.ContainedEntities)
                    pending.Push(inner);
            }
        }
        return found;
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        if (_timing.CurTime < _nextTrafficCheck)
            return;
        _nextTrafficCheck = _timing.CurTime + TrafficCheck;

        var cars = EntityQueryEnumerator<NCVehicleDriveComponent>();
        while (cars.MoveNext(out _, out var drive))
            NoteTraffic(drive.Driver, Driver);

        var pilots = EntityQueryEnumerator<PilotComponent>();
        while (pilots.MoveNext(out var uid, out var pilot))
        {
            if (pilot.Console is { } console && Transform(console).GridUid is { } grid && HasComp<NCAVComponent>(grid))
                NoteTraffic(uid, Pilot);
        }
    }

    private void NoteTraffic(EntityUid? body, ProtoId<NCLicensePrototype> license)
    {
        if (body is not { } driver || !TryComp<NCPlayerCharacterComponent>(driver, out var character) ||
            character.CharacterId <= 0 || HasLicense(character.CharacterId, license))
        {
            return;
        }
        _trafficOffences.Add((character.CharacterId, license.Id));
    }

    #endregion

    #region Arrests

    /// <summary>
    /// What an arrest finds: unlicensed guns and explosives are taken, and each unlicensed kind, as well as driving or
    /// flying without a licence this round, adds its fine, paid on the spot from the account when it can be.
    /// </summary>
    public void ApplyArrest(EntityUid body, int character)
    {
        var offences = new HashSet<string>();
        foreach (var (item, license) in FindUnlicensed(body, character))
        {
            offences.Add(license.Id);
            QueueDel(item);
        }

        foreach (var (offender, license) in _trafficOffences.ToList())
        {
            if (offender != character)
                continue;
            offences.Add(license);
            _trafficOffences.Remove((offender, license));
        }

        foreach (var license in offences)
        {
            if (!_prototypes.TryIndex<NCLicensePrototype>(license, out var prototype) || prototype.Fine <= 0)
                continue;

            var article = Loc.GetString(prototype.Article);
            var paid = _bank.TryGetCharacterAccount(body, out var account) && account.Balance >= prototype.Fine &&
                       _bank.TryPayService(account, "NCPD", prototype.Fine, article, null);
            _popup.PopupEntity(() => Loc.GetString(paid ? "nc-license-arrest-paid" : "nc-license-arrest-unpaid",
                ("article", article), ("fine", prototype.Fine)), body, body, PopupType.MediumCaution);
            if (!paid)
                _ = BookFineAsync(character, article, prototype.Fine);
        }
    }

    private async Task BookFineAsync(int character, string article, long fine)
    {
        try
        {
            await _fines.CreateAsync(NCPartyRef.ForCharacter(new NCCharacterId(character)), article,
                Loc.GetString("nc-license-fine-reason", ("article", article), ("fine", fine)), fine, FineDue,
                NCPartyResolverSystem.NpcPolice, "npc-police");
        }
        catch (Exception exception)
        {
            Log.Error($"Could not book a licence fine for character {character}: {exception}");
        }
    }

    #endregion

    #region Terminal

    /// <summary>
    /// The user's own SIN or CIN: a genuine card naming the person who carries it. A forged or someone else's card
    /// gets no licence.
    /// </summary>
    public bool TryGetHolder(EntityUid user, out int character, out string name)
    {
        character = 0;
        name = string.Empty;
        if (!TryComp<NCPlayerCharacterComponent>(user, out var marker) || marker.CharacterId <= 0 ||
            !_idCards.TryFindIdCard(user, out var card) || HasComp<NCForgedIdComponent>(card) ||
            card.Comp.FullName != Name(user))
        {
            return false;
        }

        character = marker.CharacterId;
        name = card.Comp.FullName!;
        return true;
    }

    private void OnBuy(Entity<NCLicenseTerminalComponent> ent, ref NCLicenseBuyMessage args)
    {
        TryBuy(ent, args.Actor, args.License);
        UpdateUi(ent);
    }

    /// <summary>Buys or renews a licence for the user, paid from their bank account into the city's budget.</summary>
    public bool TryBuy(EntityUid terminal, EntityUid user, string licenseId)
    {
        if (!_prototypes.TryIndex<NCLicensePrototype>(licenseId, out var license))
            return false;

        if (!TryGetHolder(user, out var character, out _) || !_books.TryGetValue(character, out var book))
        {
            _popup.PopupEntity(() => Loc.GetString("nc-license-error-no-id"), terminal, user);
            return false;
        }

        if (license.Duration == null && HasLicense(character, license.ID))
        {
            _popup.PopupEntity(() => Loc.GetString("nc-license-error-held"), terminal, user);
            return false;
        }

        if (!_bank.TryGetCharacterAccount(user, out var account) ||
            !_bank.TryPayPurchase(account, license.Price, Loc.GetString(license.Name), user))
        {
            _popup.PopupEntity(() => Loc.GetString("nc-license-error-funds"), terminal, user);
            return false;
        }

        if (license.Duration is { } duration)
        {
            // A renewal adds to what is left.
            var from = Math.Max(Now(), book.TryGetValue(license.ID, out var old) && old > 0 ? old : 0);
            book[license.ID] = from + duration.Ticks;
        }
        else
        {
            book[license.ID] = -1;
        }

        _popup.PopupEntity(() => Loc.GetString("nc-license-bought", ("license", Loc.GetString(license.Name))), terminal, user);
        return true;
    }

    private void UpdateUi(Entity<NCLicenseTerminalComponent> ent)
    {
        foreach (var actor in _ui.GetActors(ent.Owner, NCLicenseTerminalUiKey.Key).ToList())
        {
            string? holder = TryGetHolder(actor, out var character, out var name) ? name : null;
            var balance = _bank.TryGetCharacterAccount(actor, out var account) ? account.Balance : 0;
            var lines = _prototypes.EnumeratePrototypes<NCLicensePrototype>()
                .OrderBy(license => license.Priority)
                .Select(license => new NCLicenseLine(license.ID, license.Price,
                    holder != null && HasLicense(character, license.ID),
                    holder != null ? MinutesLeft(character, license.ID) : 0))
                .ToList();
            _ui.SetUiState(ent.Owner, NCLicenseTerminalUiKey.Key, new NCLicenseTerminalState(holder, balance, lines));
        }
    }

    #endregion
}
