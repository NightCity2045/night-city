// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Linq;
using Content.Server._NC.Bank;
using Content.Server.Administration.Logs;
using Content.Server.Power.EntitySystems;
using Content.Shared._NC.Medical.Anatomy;
using Content.Shared._NC.Medical.Autodoc;
using Content.Shared._NC.Medical.Physiology;
using Content.Server._NC.Medical.Persistence;
using Content.Shared.Buckle.Components;
using Content.Shared.Database;
using Content.Shared.Popups;
using Robust.Server.GameObjects;
using Robust.Shared.Map;

namespace Content.Server._NC.Medical.Autodoc;

/// <summary>
/// Runs clinic autodocs: quotes the treatment of the patient lying in one, takes the payment, counts the treatment
/// time while the machine has power and mends the body at the end (see <see cref="NCAutodocComponent"/>).
/// </summary>
public sealed partial class NCAutodocSystem : SharedNCAutodocSystem
{
    private static readonly TimeSpan UiRefreshInterval = TimeSpan.FromSeconds(1);

    [Dependency] private IAdminLogManager _adminLog = default!;
    [Dependency] private UserInterfaceSystem _ui = default!;
    [Dependency] private PowerReceiverSystem _power = default!;
    [Dependency] private NCBankSystem _bank = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    /// <summary>Who paid a running treatment, so a cut-short treatment can be refunded.</summary>
    private readonly Dictionary<EntityUid, NCBankAccountRecord> _payers = new();

    private TimeSpan _uiRefreshLeft;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<NCAutodocComponent, BoundUIOpenedEvent>(OnUiOpened);
        SubscribeLocalEvent<NCAutodocComponent, NCAutodocStartMessage>(OnStartMessage);
        SubscribeLocalEvent<NCAutodocComponent, StrappedEvent>(OnStrapped);
        SubscribeLocalEvent<NCAutodocComponent, UnstrappedEvent>(OnUnstrapped);
        SubscribeLocalEvent<NCAutodocComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<NCMedicalBodyComponent, NCMedicalRestoreCompletedEvent>(OnMedicalRestored);
    }

    /// <summary>
    /// A character carried over from the last round bleeding out or in clinical death comes back stabilised, as
    /// if the city's medics had got them off the street in between. The wounds stay to be treated.
    /// </summary>
    private void OnMedicalRestored(Entity<NCMedicalBodyComponent> body, ref NCMedicalRestoreCompletedEvent args)
    {
        _mobState.UpdateMobState(body);
        var dying = _mobState.IsIncapacitated(body) ||
                    TryComp<NCPhysiologyComponent>(body, out var physiology) &&
                    physiology.Condition is NCPhysiologicalCondition.Critical or NCPhysiologicalCondition.ClinicalArrest
                        or NCPhysiologicalCondition.Dead;
        if (!dying)
            return;

        Stabilise(body);
        Log.Info($"Stabilised {ToPrettyString(body)}, who came back from the last round dying.");
    }

    private void OnUiOpened(Entity<NCAutodocComponent> ent, ref BoundUIOpenedEvent args)
    {
        UpdateUi(ent);
    }

    private void OnStrapped(Entity<NCAutodocComponent> ent, ref StrappedEvent args)
    {
        UpdateUi(ent);
    }

    private void OnUnstrapped(Entity<NCAutodocComponent> ent, ref UnstrappedEvent args)
    {
        if (ent.Comp.Active && ent.Comp.Patient == args.Buckle.Owner)
            Abort(ent);

        UpdateUi(ent);
    }

    private void OnShutdown(Entity<NCAutodocComponent> ent, ref ComponentShutdown args)
    {
        if (ent.Comp.Active)
            Abort(ent);
    }

    private void OnStartMessage(Entity<NCAutodocComponent> ent, ref NCAutodocStartMessage args)
    {
        if (GetPatient(ent) is { } patient)
            TryStartTreatment(ent, patient, args.Actor);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        var elapsed = TimeSpan.FromSeconds(frameTime);
        _uiRefreshLeft -= elapsed;
        var refresh = _uiRefreshLeft <= TimeSpan.Zero;
        if (refresh)
            _uiRefreshLeft = UiRefreshInterval;

        var query = EntityQueryEnumerator<NCAutodocComponent>();
        while (query.MoveNext(out var uid, out var autodoc))
        {
            if (!autodoc.Active)
                continue;

            var ent = new Entity<NCAutodocComponent>(uid, autodoc);
            if (autodoc.Patient is not { } patient || TerminatingOrDeleted(patient) || GetPatient(ent) != patient)
            {
                Abort(ent);
                continue;
            }

            // Without power the treatment waits.
            if (_power.IsPowered(uid))
                autodoc.Remaining -= elapsed;

            if (autodoc.Remaining <= TimeSpan.Zero)
            {
                Finish(ent, patient);
                continue;
            }

            if (refresh)
                UpdateUi(ent);
        }
    }

    /// <summary>The medical body lying in the autodoc, if any.</summary>
    public EntityUid? GetPatient(Entity<NCAutodocComponent> autodoc)
    {
        if (!TryComp<StrapComponent>(autodoc, out var strap))
            return null;

        foreach (var buckled in strap.BuckledEntities)
        {
            if (HasComp<NCMedicalBodyComponent>(buckled))
                return buckled;
        }

        return null;
    }

    /// <summary>
    /// A powered, empty autodoc that is not treating anyone, the nearest one on <paramref name="near"/>'s map if
    /// there is one there.
    /// </summary>
    public Entity<NCAutodocComponent>? FindFreeAutodoc(MapCoordinates near)
    {
        Entity<NCAutodocComponent>? best = null;
        var bestDistance = float.MaxValue;
        var query = EntityQueryEnumerator<NCAutodocComponent, StrapComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var autodoc, out var strap, out var xform))
        {
            if (autodoc.Active || strap.BuckledEntities.Count > 0 || !_power.IsPowered(uid))
                continue;

            var at = _transform.GetMapCoordinates(uid, xform);
            var distance = at.MapId == near.MapId ? (at.Position - near.Position).Length() : float.MaxValue / 2;
            if (best != null && distance >= bestDistance)
                continue;

            best = (uid, autodoc);
            bestDistance = distance;
        }

        return best;
    }

    /// <summary>
    /// Pays and starts the treatment of <paramref name="patient"/>. The patient's own account pays first; when it
    /// cannot, the <paramref name="payer"/> (whoever pressed start) does. <paramref name="coverage"/> is the share
    /// someone else already covers, such as a Trauma Team plan.
    /// </summary>
    public bool TryStartTreatment(Entity<NCAutodocComponent> autodoc, EntityUid patient, EntityUid? payer,
        float coverage = 0f)
    {
        if (!CanStartTreatment(autodoc, patient, payer, out var plan))
            return false;

        var price = (long) Math.Round(plan.Total * (1f - Math.Clamp(coverage, 0f, 1f)));
        NCBankAccountRecord? account = null;
        if (price > 0)
        {
            account = PickAccount(patient, payer, price);
            if (account == null)
            {
                if (payer is { } user)
                    Popup.PopupEntity(() => Loc.GetString("nc-autodoc-no-money", ("price", price)), autodoc, user);
                return false;
            }

            if (!_bank.TryPayService(account, autodoc.Comp.Department, price, Loc.GetString("nc-autodoc-service"),
                    payer))
            {
                if (payer is { } user)
                    Popup.PopupEntity(() => Loc.GetString("nc-autodoc-no-money", ("price", price)), autodoc, user);
                return false;
            }
        }

        autodoc.Comp.Active = true;
        autodoc.Comp.Patient = patient;
        autodoc.Comp.Duration = plan.Duration;
        autodoc.Comp.Remaining = plan.Duration;
        autodoc.Comp.Paid = price;
        if (account != null)
            _payers[autodoc] = account;
        else
            _payers.Remove(autodoc);
        Dirty(autodoc);

        _adminLog.Add(LogType.Action, LogImpact.Low,
            $"{ToPrettyString(payer):user} started an autodoc treatment of {ToPrettyString(patient):patient} for {price} on {ToPrettyString(autodoc):autodoc}");
        Popup.PopupEntity(() => Loc.GetString("nc-autodoc-started"), autodoc);
        UpdateUi(autodoc);
        return true;
    }

    public bool CanStartTreatment(Entity<NCAutodocComponent> autodoc, EntityUid patient, EntityUid? user,
        out NCAutodocPlan plan)
    {
        plan = BuildPlan(autodoc, patient);
        string? error = null;
        if (autodoc.Comp.Active)
            error = "nc-autodoc-busy";
        else if (GetPatient(autodoc) != patient)
            error = "nc-autodoc-no-patient";
        else if (!_power.IsPowered(autodoc))
            error = "nc-autodoc-no-power";
        else if (plan.Status == NCAutodocPatientStatus.Beyond)
            error = "nc-autodoc-beyond";
        else if (plan.Status != NCAutodocPatientStatus.Treatable)
            error = "nc-autodoc-healthy";

        if (error == null)
            return true;

        if (user != null)
            Popup.PopupEntity(() => Loc.GetString(error), autodoc, user.Value);
        return false;
    }

    private NCBankAccountRecord? PickAccount(EntityUid patient, EntityUid? payer, long price)
    {
        if (_bank.TryGetCharacterAccount(patient, out var own) && own.Balance >= price)
            return own;

        if (payer is { } user && user != patient && _bank.TryGetCharacterAccount(user, out var other) &&
            other.Balance >= price)
        {
            return other;
        }

        return null;
    }

    private void Finish(Entity<NCAutodocComponent> autodoc, EntityUid patient)
    {
        Treat(autodoc, patient);
        Stop(autodoc);
        _adminLog.Add(LogType.Action, LogImpact.Low,
            $"{ToPrettyString(autodoc):autodoc} finished treating {ToPrettyString(patient):patient}");
        Popup.PopupEntity(() => Loc.GetString("nc-autodoc-finished"), autodoc);
    }

    /// <summary>The treatment was cut short: the payment goes back.</summary>
    private void Abort(Entity<NCAutodocComponent> autodoc)
    {
        if (autodoc.Comp.Paid > 0 && _payers.TryGetValue(autodoc, out var account))
            _bank.RefundService(autodoc.Comp.Department, account, autodoc.Comp.Paid, Loc.GetString("nc-autodoc-service"));

        if (!TerminatingOrDeleted(autodoc))
            Popup.PopupEntity(() => Loc.GetString("nc-autodoc-aborted"), autodoc);
        Stop(autodoc);
    }

    private void Stop(Entity<NCAutodocComponent> autodoc)
    {
        autodoc.Comp.Active = false;
        autodoc.Comp.Patient = null;
        autodoc.Comp.Remaining = TimeSpan.Zero;
        autodoc.Comp.Paid = 0;
        _payers.Remove(autodoc);
        if (TerminatingOrDeleted(autodoc))
            return;

        Dirty(autodoc);
        UpdateUi(autodoc);
    }

    private void UpdateUi(Entity<NCAutodocComponent> autodoc)
    {
        if (!_ui.IsUiOpen(autodoc.Owner, NCAutodocUiKey.Key))
            return;

        var patient = autodoc.Comp.Active ? autodoc.Comp.Patient : GetPatient(autodoc);
        var plan = patient is { } body ? BuildPlan(autodoc, body) : NCAutodocPlan.Empty;
        var name = patient is { } named ? Content.Shared.IdentityManagement.Identity.Name(named, EntityManager) : string.Empty;
        _ui.SetUiState(autodoc.Owner, NCAutodocUiKey.Key, new NCAutodocUiState(
            plan.Status,
            name,
            plan.Lines,
            plan.Total,
            plan.Duration,
            _power.IsPowered(autodoc),
            autodoc.Comp.Active,
            autodoc.Comp.Remaining));
    }
}

/// <summary>What the autodoc would do for a patient and what it costs.</summary>
public sealed class NCAutodocPlan
{
    public static readonly NCAutodocPlan Empty = new() { Status = NCAutodocPatientStatus.Empty };

    public NCAutodocPatientStatus Status;
    public List<NCAutodocLine> Lines = new();
    public long Total;
    public TimeSpan Duration;
}
