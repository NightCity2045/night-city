// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Linq;
using System.Text.Json;
using Content.Server._NC.Bank;
using Content.Server._NC.LivingCity.Time;
using Content.Server._NC.Persistence.RoundSnapshot;
using Content.Server.Administration.Logs;
using Content.Server.Database;
using Content.Shared._NC.Bank;
using Content.Shared._NC.Radio;
using Content.Shared.Database;
using Content.Shared.GameTicking;
using Content.Shared.Inventory;
using Content.Shared.Mind;
using Content.Shared.Radio;
using Content.Shared.Radio.Components;
using Content.Shared.Roles.Jobs;
using Content.Shared.Verbs;
using Robust.Shared.Asynchronous;
using Robust.Shared.Containers;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;

namespace Content.Server._NC.Radio;

/// <summary>
/// Corporate ciphers. A corporation's managers change its band's cipher at their finance terminal: the keys in the
/// headsets its staff wear take the new cipher at once, every other key (lost, stolen, sold on the black market)
/// stays on the old one and falls silent on that band. Staff who join later get the current cipher on their keys.
/// The ciphers are kept in the round snapshot's world part <c>radio-ciphers</c>.
/// </summary>
public sealed partial class NCRadioSystem
{
    private const string CipherSection = "radio-ciphers";
    private const string CipherOwnerType = "world";
    private const string CipherOwnerId = "city";
    private const int CipherFormat = 1;

    [Dependency] private IServerDbManager _database = default!;
    [Dependency] private ITaskManager _tasks = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private IAdminLogManager _adminLog = default!;
    [Dependency] private IComponentFactory _factory = default!;
    [Dependency] private NCRoundRestoreContextSystem _restore = default!;
    [Dependency] private NCBankSystem _bank = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private SharedMindSystem _minds = default!;
    [Dependency] private SharedJobSystem _jobs = default!;

    /// <summary>The current cipher of every organization that ever changed it.</summary>
    private readonly Dictionary<string, string> _ciphers = new();

    /// <summary>Organization of each corporate band, from the keys that open it.</summary>
    private readonly Dictionary<string, string> _bandOwners = new();

    /// <summary>Whether an organization has a corporate band whose cipher a manager can change.</summary>
    public bool HasBand(ProtoId<NCBankDepartmentPrototype> department)
    {
        return _bandOwners.ContainsValue(department.Id);
    }

    private void InitializeCiphers()
    {
        SubscribeLocalEvent<NCActiveWorldSessionStartedEvent>(OnSessionStarted);
        SubscribeLocalEvent<NCRoundSnapshotCaptureEvent>(OnSnapshotCapture);
        SubscribeLocalEvent<PlayerSpawnCompleteEvent>(OnPlayerSpawnComplete);
        SubscribeLocalEvent<NCBankTerminalComponent, GetVerbsEvent<AlternativeVerb>>(OnTerminalVerbs);
        SubscribeLocalEvent<PrototypesReloadedEventArgs>(args =>
        {
            if (args.WasModified<EntityPrototype>())
                IndexBands();
        });
        IndexBands();
    }

    private void IndexBands()
    {
        _bandOwners.Clear();
        foreach (var prototype in _prototypes.EnumeratePrototypes<EntityPrototype>())
        {
            if (prototype.Abstract ||
                !prototype.TryGetComponent<NCRadioKeyComponent>(out var key, _factory) ||
                !prototype.TryGetComponent<EncryptionKeyComponent>(out var encryption, _factory))
            {
                continue;
            }

            foreach (var channel in encryption.Channels)
                _bandOwners[channel] = key.Organization;
        }
    }

    #region Persistence

    private void OnSessionStarted(NCActiveWorldSessionStartedEvent args)
    {
        _ciphers.Clear();
        if (_restore.Manifest is not { } manifest)
            return;

        try
        {
            var task = _database.GetNCRoundSnapshotSectionsAsync(manifest.SnapshotId, CipherSection,
                CipherOwnerType, CipherOwnerId);
            _tasks.BlockWaitOnTask(task);
            var section = task.GetAwaiter().GetResult().FirstOrDefault(s => s.FormatVersion == CipherFormat);
            if (section != null && JsonSerializer.Deserialize<Dictionary<string, string>>(section.Payload) is { } saved)
            {
                foreach (var (organization, cipher) in saved)
                    _ciphers[organization] = cipher;
            }
        }
        catch (Exception exception)
        {
            Log.Error($"Could not read the radio ciphers; every key works until a cipher changes: {exception}");
        }
    }

    private void OnSnapshotCapture(NCRoundSnapshotCaptureEvent args)
    {
        args.TryAddSection(CipherSection, CipherOwnerType, CipherOwnerId, CipherFormat, _ciphers.Count,
            JsonSerializer.Serialize(_ciphers));
    }

    #endregion

    #region Checks

    /// <summary>
    /// Whether a radio (a headset) may use a band: always for an ordinary band; for a corporate band, when one of
    /// the keys that open it carries the corporation's current cipher.
    /// </summary>
    private bool HasCurrentCipher(EntityUid radio, string channel)
    {
        if (!_bandOwners.TryGetValue(channel, out var organization) ||
            !TryComp<EncryptionKeyHolderComponent>(radio, out var holder))
        {
            return true;
        }

        var current = _ciphers.GetValueOrDefault(organization);
        foreach (var key in holder.KeyContainer.ContainedEntities)
        {
            if (!TryComp<EncryptionKeyComponent>(key, out var encryption) ||
                !encryption.Channels.Contains(channel))
            {
                continue;
            }

            if (!TryComp<NCRadioKeyComponent>(key, out var cipher) || cipher.Cipher == current)
                return true;
        }

        return false;
    }

    #endregion

    #region Changing the cipher

    private void OnTerminalVerbs(Entity<NCBankTerminalComponent> terminal, ref GetVerbsEvent<AlternativeVerb> args)
    {
        if (!args.CanAccess || !args.CanInteract)
            return;

        var organization = terminal.Comp.Department.Id;
        if (!_bandOwners.ContainsValue(organization) || !_bank.IsManager(args.User, terminal.Comp.Department))
            return;

        var user = args.User;
        args.Verbs.Add(new AlternativeVerb
        {
            Text = Loc.GetString("nc-radio-cipher-change-verb"),
            Act = () => TryChangeCipher(terminal.Comp.Department, user),
            Priority = -1,
        });
    }

    /// <summary>
    /// Gives an organization's band a new cipher: the keys its staff wear move to it and every other key falls
    /// silent there.
    /// </summary>
    public bool TryChangeCipher(ProtoId<NCBankDepartmentPrototype> department, EntityUid? user)
    {
        var organization = department.Id;
        if (!_bandOwners.ContainsValue(organization))
            return false;

        var cipher = $"{_random.Next(0x100000, 0x1000000):X6}";
        _ciphers[organization] = cipher;

        var updated = 0;
        var keys = EntityQueryEnumerator<NCRadioKeyComponent>();
        while (keys.MoveNext(out var key, out var comp))
        {
            if (comp.Organization != organization || WearerOf(key) is not { } wearer || !IsStaff(wearer, department))
                continue;

            comp.Cipher = cipher;
            updated++;
        }

        if (user is { } actor)
            _popup.PopupEntity(() => Loc.GetString("nc-radio-cipher-changed", ("keys", updated)), actor, actor);
        _adminLog.Add(LogType.Action, LogImpact.Medium,
            $"{ToPrettyString(user):user} changed the {organization} radio cipher; {updated} staff keys moved to it");
        return true;
    }

    /// <summary>The person wearing the headset a key sits in, if any.</summary>
    private EntityUid? WearerOf(EntityUid key)
    {
        if (!_containers.TryGetContainingContainer(key, out var slot) ||
            !_containers.TryGetContainingContainer(slot.Owner, out var worn))
        {
            return null;
        }

        return worn.Owner;
    }

    private bool IsStaff(EntityUid body, ProtoId<NCBankDepartmentPrototype> department)
    {
        return _prototypes.TryIndex(department, out var bankDepartment) &&
               bankDepartment.Department is { } departmentId &&
               _prototypes.TryIndex(departmentId, out var prototype) &&
               _minds.TryGetMind(body, out var mindId, out _) &&
               _jobs.MindTryGetJobId(mindId, out var job) && job is { } jobId &&
               prototype.Roles.Contains(jobId);
    }

    /// <summary>Staff joining after a change get the current cipher on the keys they arrive with.</summary>
    private void OnPlayerSpawnComplete(PlayerSpawnCompleteEvent args)
    {
        if (_ciphers.Count == 0 || !_inventory.TryGetSlotEntity(args.Mob, "ears", out var headset) ||
            !TryComp<EncryptionKeyHolderComponent>(headset, out var holder))
        {
            return;
        }

        foreach (var key in holder.KeyContainer.ContainedEntities)
        {
            if (TryComp<NCRadioKeyComponent>(key, out var comp) &&
                _ciphers.TryGetValue(comp.Organization, out var cipher) &&
                IsStaff(args.Mob, comp.Organization))
            {
                comp.Cipher = cipher;
            }
        }
    }

    #endregion
}
