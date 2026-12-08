// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Linq;
using Content.Server._NC.Licenses;
using Content.Server.Administration;
using Content.Shared._NC.Identity;
using Content.Shared.Access.Components;
using Content.Shared.Access.Systems;
using Content.Shared.DoAfter;
using Content.Shared.Examine;
using Content.Shared.Forensics.Components;
using Content.Shared.Humanoid;
using Content.Shared.IdentityManagement.Components;
using Content.Shared.Interaction;
using Content.Shared.Interaction.Events;
using Content.Shared.Inventory;
using Content.Shared.Popups;
using Robust.Shared.Player;
using Robust.Shared.Utility;

namespace Content.Server._NC.Identity;

/// <summary>
/// Identity papers in use. The ID scanner reads the card a person holds or wears and checks it against the NorCal
/// database by their retina, or their fingerprints when the eyes are covered: whose biometrics these are, whether the
/// card is theirs, whether its number is on record at all. With the face uncovered it also takes a face code that the
/// NCPD records search resolves to a name. A forged SIN card is blank until its first owner writes a name into it.
/// </summary>
public sealed partial class NCIdScannerSystem : EntitySystem
{
    private const int MaximumNameLength = 32;

    [Dependency] private SharedDoAfterSystem _doAfter = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private ExamineSystemShared _examine = default!;
    [Dependency] private SharedIdCardSystem _idCards = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private QuickDialogSystem _dialogs = default!;
    [Dependency] private NCLicenseSystem _licenses = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<NCIdScannerComponent, AfterInteractEvent>(OnAfterInteract);
        SubscribeLocalEvent<NCIdScannerComponent, NCIdScanDoAfterEvent>(OnScanned);
        SubscribeLocalEvent<NCForgedIdComponent, UseInHandEvent>(OnForgedUse);
        SubscribeLocalEvent<NCForgedIdComponent, ExaminedEvent>(OnForgedExamined);
    }

    #region Scanner

    private void OnAfterInteract(Entity<NCIdScannerComponent> ent, ref AfterInteractEvent args)
    {
        if (args.Handled || !args.CanReach || args.Target is not { } target || target == args.User ||
            !HasComp<HumanoidProfileComponent>(target))
        {
            return;
        }

        args.Handled = TryStartScan(ent, args.User, target);
    }

    /// <summary>Starts scanning a person; they see it coming and can step away.</summary>
    public bool TryStartScan(Entity<NCIdScannerComponent> scanner, EntityUid user, EntityUid target)
    {
        var started = _doAfter.TryStartDoAfter(new DoAfterArgs(EntityManager, user, scanner.Comp.ScanTime,
            new NCIdScanDoAfterEvent(), scanner, target, scanner)
        {
            BreakOnMove = true,
            BreakOnDamage = true,
            NeedHand = true,
            DistanceThreshold = scanner.Comp.Range,
        });
        if (started)
            _popup.PopupEntity(() => Loc.GetString("nc-id-scanner-target"), target, target, PopupType.Medium);
        return started;
    }

    private void OnScanned(Entity<NCIdScannerComponent> ent, ref NCIdScanDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled || args.Target is not { } target)
            return;

        args.Handled = true;
        _examine.SendExamineTooltip(args.User, target, Report(target), false, false);
    }

    /// <summary>What the scanner shows: the card, whose biometrics these are, whether they match, the face code.</summary>
    public FormattedMessage Report(EntityUid target)
    {
        var message = new FormattedMessage();
        message.AddMarkupOrThrow(Loc.GetString("nc-id-scanner-header"));

        string? cardName = null;
        var forged = false;
        if (_idCards.TryFindIdCard(target, out var card))
        {
            cardName = string.IsNullOrWhiteSpace(card.Comp.FullName) ? null : card.Comp.FullName;
            forged = HasComp<NCForgedIdComponent>(card);
            message.PushNewline();
            message.AddMarkupOrThrow(Loc.GetString("nc-id-scanner-card",
                ("card", FormattedMessage.EscapeText(Name(card))),
                ("name", FormattedMessage.EscapeText(cardName ?? Loc.GetString("nc-id-scanner-card-blank")))));
            if (forged)
            {
                message.PushNewline();
                message.AddMarkupOrThrow(Loc.GetString("nc-id-scanner-card-no-record"));
            }
        }
        else
        {
            message.PushNewline();
            message.AddMarkupOrThrow(Loc.GetString("nc-id-scanner-no-card"));
        }

        var eyesCovered = EyesCovered(target);
        var gloved = Gloved(target);
        message.PushNewline();
        if (eyesCovered && gloved)
        {
            message.AddMarkupOrThrow(Loc.GetString("nc-id-scanner-no-biometrics"));
            return message;
        }

        // The database knows who the body really is.
        var trueName = Name(target);
        message.AddMarkupOrThrow(Loc.GetString(eyesCovered ? "nc-id-scanner-fingerprints" : "nc-id-scanner-retina",
            ("name", FormattedMessage.EscapeText(trueName))));

        if (cardName != null)
        {
            message.PushNewline();
            message.AddMarkupOrThrow(Loc.GetString(!forged && cardName == trueName
                ? "nc-id-scanner-match"
                : "nc-id-scanner-mismatch"));
        }

        // City Hall licences belong to the person the biometrics name, not to the card.
        if (HasComp<NCPlayerCharacterComponent>(target))
        {
            var licenses = _licenses.HeldLicenses(target);
            message.PushNewline();
            message.AddMarkupOrThrow(licenses.Count == 0
                ? Loc.GetString("nc-id-scanner-licenses-none")
                : Loc.GetString("nc-id-scanner-licenses",
                    ("licenses", string.Join(", ", licenses.Select(license => Loc.GetString(license.Name))))));
        }

        if (!NCIdentityNames.FaceHidden(target, EntityManager) &&
            TryComp<NCPlayerCharacterComponent>(target, out var character) && character.Faceprint.Length > 0)
        {
            message.PushNewline();
            message.AddMarkupOrThrow(Loc.GetString("nc-id-scanner-face",
                ("code", FormattedMessage.EscapeText(character.Faceprint))));
        }

        return message;
    }

    /// <summary>Whether something over the eyes keeps a retina scan out.</summary>
    private bool EyesCovered(EntityUid target)
    {
        var ev = new SeeIdentityAttemptEvent();
        RaiseLocalEvent(target, ev);
        return (ev.TotalCoverage & IdentityBlockerCoverage.EYES) != 0;
    }

    /// <summary>Whether gloves keep the fingerprints out.</summary>
    private bool Gloved(EntityUid target) =>
        _inventory.TryGetSlotEntity(target, "gloves", out var gloves) && HasComp<FingerprintMaskComponent>(gloves);

    #endregion

    #region Forged cards

    private void OnForgedUse(Entity<NCForgedIdComponent> ent, ref UseInHandEvent args)
    {
        if (args.Handled || ent.Comp.Named || !TryComp<ActorComponent>(args.User, out var actor))
            return;

        args.Handled = true;
        var user = args.User;
        _dialogs.OpenDialog<string>(actor.PlayerSession, Loc.GetString("nc-forged-id-title"),
            Loc.GetString("nc-forged-id-prompt"), name => TryNameForgedCard(ent, user, name));
    }

    /// <summary>Writes a name into a blank forged card, once.</summary>
    public bool TryNameForgedCard(Entity<NCForgedIdComponent> card, EntityUid user, string name)
    {
        name = FormattedMessage.RemoveMarkupPermissive(name).Trim();
        if (card.Comp.Named || TerminatingOrDeleted(card) || !TryComp<IdCardComponent>(card, out var id))
            return false;

        if (name.Length == 0 || name.Length > MaximumNameLength)
        {
            _popup.PopupEntity(() => Loc.GetString("nc-identity-introduce-invalid", ("max", MaximumNameLength)), card, user);
            return false;
        }

        if (!_idCards.TryChangeFullName(card, name, id, user))
            return false;

        card.Comp.Named = true;
        _popup.PopupEntity(() => Loc.GetString("nc-forged-id-named", ("name", name)), card, user);
        return true;
    }

    private void OnForgedExamined(Entity<NCForgedIdComponent> ent, ref ExaminedEvent args)
    {
        if (!ent.Comp.Named)
            args.PushMarkup(Loc.GetString("nc-forged-id-blank"));
    }

    #endregion
}
