// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Globalization;
using System.Linq;
using System.Text.Json;
using Content.Server._NC.Persistence.RoundSnapshot;
using Content.Server._NC.Skill;
using Content.Server.Database;
using Content.Server.Preferences.Managers;
using Content.Shared._NC.Fixers;
using Content.Shared._NC.Fixers.Dealer;
using Content.Shared._NC.Skill;
using Content.Shared.CartridgeLoader;
using Content.Shared.GameTicking;
using Content.Shared.PDA;
using Content.Shared.Popups;
using Robust.Server.GameObjects;
using Robust.Shared.Asynchronous;
using Robust.Shared.Prototypes;

namespace Content.Server._NC.Fixers.Dealer;

/// <summary>
/// The Dealer skill (Business tree, levels I to VI): each level lets a character open one more of the street fixers
/// and take that fixer's jobs from the PDA program, from anywhere, as solo jobs paid by transfer. The fixer of a slot
/// is picked once and is kept for the character for good (round snapshot section <c>dealer-slots</c>).
/// </summary>
public sealed partial class NCDealerSystem : EntitySystem
{
    private const string SectionType = "dealer-slots";
    private const string OwnerType = "character";
    private const int FormatVersion = 1;

    /// <summary>The skill ids of Dealer I to VI in order; the number learned is the number of slots.</summary>
    public static readonly ProtoId<NCSkillPrototype>[] Levels =
    [
        "NCDealer1", "NCDealer2", "NCDealer3", "NCDealer4", "NCDealer5", "NCDealer6",
    ];

    [Dependency] private IServerDbManager _database = default!;
    [Dependency] private IServerPreferencesManager _preferences = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private ITaskManager _tasks = default!;
    [Dependency] private NCRoundRestoreContextSystem _restore = default!;
    [Dependency] private NCSkillSystem _skills = default!;
    [Dependency] private NCFixerMissionSystem _fixers = default!;
    [Dependency] private NCStreetReputationSystem _reputation = default!;
    [Dependency] private CartridgeLoaderSystem _cartridgeLoader = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private UserInterfaceSystem _ui = default!;

    /// <summary>The fixers each character that entered this round has chosen, in the order picked.</summary>
    private readonly Dictionary<int, List<string>> _choices = new();

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<PlayerSpawnCompleteEvent>(OnPlayerSpawnComplete);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(_ => _choices.Clear());
        SubscribeLocalEvent<NCRoundSnapshotCaptureEvent>(OnRoundSnapshotCapture);
        SubscribeLocalEvent<NCDealerCartridgeComponent, CartridgeUiReadyEvent>(OnCartridgeReady);
        SubscribeLocalEvent<NCDealerCartridgeComponent, CartridgeMessageEvent>(OnCartridgeMessage);
    }

    #region Kept choices

    private void OnPlayerSpawnComplete(PlayerSpawnCompleteEvent args)
    {
        if (!_preferences.TryGetSelectedNCCharacterId(args.Player.UserId, out var id) || !id.IsValid)
            return;

        var character = id.Value;
        if (_choices.ContainsKey(character))
            return;

        _choices[character] = new List<string>();
        LoadChoices(character);
    }

    private async void LoadChoices(int character)
    {
        if (_restore.Manifest is not { } manifest)
            return;

        List<string>? saved = null;
        try
        {
            var sections = await _database.GetNCRoundSnapshotSectionsAsync(manifest.SnapshotId, SectionType,
                OwnerType, Key(character));
            if (sections is [{ ChunkIndex: 0, FormatVersion: FormatVersion } section])
                saved = JsonSerializer.Deserialize<List<string>>(section.Payload);
        }
        catch (Exception exception)
        {
            Log.Error($"Could not load the dealer choices of character {character}: {exception}");
        }

        if (saved == null)
            return;

        _tasks.RunOnMainThread(() =>
        {
            if (!_choices.TryGetValue(character, out var list))
                return;
            foreach (var fixer in saved)
            {
                if (!list.Contains(fixer))
                    list.Add(fixer);
            }
        });
    }

    private void OnRoundSnapshotCapture(NCRoundSnapshotCaptureEvent args)
    {
        foreach (var (character, list) in _choices.OrderBy(pair => pair.Key))
        {
            if (list.Count == 0)
                continue;

            args.TryAddSection(SectionType, OwnerType, Key(character), FormatVersion, list.Count,
                JsonSerializer.Serialize(list));
        }
    }

    private static string Key(int character) => character.ToString(CultureInfo.InvariantCulture);

    #endregion

    #region Rules

    /// <summary>How many fixers the user's Dealer levels open.</summary>
    public int GetSlots(EntityUid user)
    {
        var slots = 0;
        foreach (var level in Levels)
        {
            if (_skills.HasSkill(user, level))
                slots++;
        }

        return slots;
    }

    /// <summary>The fixers the user's character has chosen, in the order picked.</summary>
    public IReadOnlyList<string> GetChosen(EntityUid user)
    {
        return _reputation.TryGetProfile(user, out var profile) && _choices.TryGetValue(profile, out var list)
            ? list
            : [];
    }

    /// <summary>Whether this fixer can be given a Dealer slot: one of the street fixers, not yet chosen, with a free slot.</summary>
    public bool CanChoose(EntityUid user, ProtoId<NCFixerPrototype> fixer)
    {
        return _prototypes.TryIndex(fixer, out var prototype) && prototype.Dealer &&
               _reputation.TryGetProfile(user, out _) &&
               !GetChosen(user).Contains(fixer.Id) &&
               GetChosen(user).Count < GetSlots(user);
    }

    /// <summary>Puts a fixer into a free slot of the user's character. The choice cannot be taken back.</summary>
    public bool TryChoose(EntityUid user, ProtoId<NCFixerPrototype> fixer)
    {
        if (!CanChoose(user, fixer) || !_reputation.TryGetProfile(user, out var profile))
            return false;

        if (!_choices.TryGetValue(profile, out var list))
            _choices[profile] = list = new List<string>();

        list.Add(fixer.Id);
        return true;
    }

    /// <summary>
    /// Takes the job in an offer slot of a chosen fixer for the user, as a remote job: solo, paid by transfer.
    /// </summary>
    public bool TryAccept(EntityUid user, ProtoId<NCFixerPrototype> fixer, int slot)
    {
        if (!GetChosen(user).Contains(fixer.Id) || FindFixer(fixer) is not { } entity)
            return false;

        return _fixers.TryAccept(entity, slot, user, remote: true);
    }

    private Entity<NCFixerComponent>? FindFixer(ProtoId<NCFixerPrototype> fixer)
    {
        var query = EntityQueryEnumerator<NCFixerComponent>();
        while (query.MoveNext(out var uid, out var component))
        {
            if (component.Fixer == fixer)
                return (uid, component);
        }

        return null;
    }

    #endregion

    #region PDA program

    private void OnCartridgeReady(EntityUid uid, NCDealerCartridgeComponent component, CartridgeUiReadyEvent args)
    {
        var actor = _ui.GetActors(args.Loader.Owner, PdaUiKey.Key).Select(uid => (EntityUid?) uid).FirstOrDefault();
        UpdateCartridge(args.Loader, actor);
    }

    private void OnCartridgeMessage(EntityUid uid, NCDealerCartridgeComponent component, CartridgeMessageEvent args)
    {
        var loader = GetEntity(args.LoaderUid);
        switch (args)
        {
            case NCDealerChooseMessage choose:
                if (!TryChoose(args.Actor, choose.Fixer))
                    _popup.PopupEntity(() => Loc.GetString("nc-dealer-cannot-choose"), args.Actor, args.Actor);
                break;
            case NCDealerAcceptMessage accept:
                TryAccept(args.Actor, accept.Fixer, accept.Slot);
                break;
            default:
                return;
        }

        if (!Deleted(loader))
            UpdateCartridge(loader, args.Actor);
    }

    private void UpdateCartridge(EntityUid loader, EntityUid? actor)
    {
        if (actor == null || !_reputation.TryGetProfile(actor.Value, out var profile))
        {
            _cartridgeLoader.UpdateCartridgeUiState(loader, new NCDealerCartridgeUiState(false, 0, [], [], null, false));
            return;
        }

        var user = actor.Value;
        var slots = GetSlots(user);
        var reputation = _reputation.GetReputation(profile);
        var fixers = new List<NCDealerFixerView>();
        foreach (var id in GetChosen(user))
        {
            ProtoId<NCFixerPrototype> fixer = id;
            var offers = new List<NCFixerOffer>();
            var pool = _fixers.GetOffers(fixer, user);
            for (var slot = 0; slot < pool.Count; slot++)
            {
                if (pool[slot] is { } mission && _prototypes.TryIndex(mission, out var prototype))
                    offers.Add(new NCFixerOffer(slot, mission, reputation < prototype.MinimumReputation));
            }

            fixers.Add(new NCDealerFixerView(fixer, offers));
        }

        var choices = new List<ProtoId<NCFixerPrototype>>();
        if (fixers.Count < slots)
        {
            choices.AddRange(_prototypes.EnumeratePrototypes<NCFixerPrototype>()
                .Where(prototype => prototype.Dealer && !GetChosen(user).Contains(prototype.ID))
                .OrderBy(prototype => prototype.ID, StringComparer.Ordinal)
                .Select(prototype => new ProtoId<NCFixerPrototype>(prototype.ID)));
        }

        ProtoId<NCFixerMissionPrototype>? active = null;
        var awaiting = false;
        if (_fixers.TryGetActiveMission(profile, out var mission, out var status))
        {
            active = mission;
            awaiting = status == NCFixerMissionStatus.AwaitingPayment;
        }

        _cartridgeLoader.UpdateCartridgeUiState(loader,
            new NCDealerCartridgeUiState(true, slots, fixers, choices, active, awaiting));
    }

    #endregion
}
