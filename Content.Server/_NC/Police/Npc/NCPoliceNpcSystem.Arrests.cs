// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Linq;
using Content.Server._NC.Licenses;
using Content.Server._NC.LivingCity.Identity;
using Content.Server._NC.LivingCity.Police;
using Content.Server.Administration.Logs;
using Content.Shared._NC.Identity;
using Content.Shared._NC.Persistence.Identity;
using Content.Shared._NC.Police;
using Content.Shared.Buckle;
using Content.Shared.Buckle.Components;
using Content.Shared.Cuffs;
using Content.Shared.Cuffs.Components;
using Content.Shared.Database;
using Content.Shared.Database._NC.Police;
using Content.Shared.Movement.Pulling.Components;
using Content.Shared.Movement.Pulling.Systems;
using Content.Shared.Popups;
using Robust.Shared.Random;

namespace Content.Server._NC.Police.Npc;

/// <summary>
/// Arrests: cuffs, the fine (paid on the spot from the account when it can be, else issued in the NCPD's name), the
/// status in the NCPD records, and time in a holding cell. Without a mapped cell the detainee is let go where they
/// were arrested after a minute.
/// </summary>
public sealed partial class NCPoliceNpcSystem
{
    private static readonly TimeSpan NoCellTime = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan FineDue = TimeSpan.FromDays(1);
    private const string PoliceDepartment = "NCPD";

    [Dependency] private IAdminLogManager _adminLog = default!;
    [Dependency] private SharedCuffableSystem _cuffs = default!;
    [Dependency] private SharedBuckleSystem _buckle = default!;
    [Dependency] private PullingSystem _pulling = default!;
    [Dependency] private NCPoliceRecordsSystem _records = default!;
    [Dependency] private NCLicenseSystem _licenses = default!;
    [Dependency] private NCPoliceFineRegistrySystem _fines = default!;

    private sealed record Detention(EntityUid Body, TimeSpan ReleaseAt, List<EntityUid> Cuffs);

    private readonly List<Detention> _detentions = new();

    /// <summary>After release the police lets the character be for a moment.</summary>
    private readonly Dictionary<int, TimeSpan> _graceUntil = new();

    private bool IsCuffed(EntityUid body)
    {
        return TryComp<CuffableComponent>(body, out var cuffable) && cuffable.CuffedHandCount > 0;
    }

    private void Arrest(Wanted wanted, NCPoliceResponsePrototype settings, NCPoliceResponseLevel level, EntityUid officer)
    {
        var body = wanted.Body;
        var now = _timing.CurTime;
        _hints.TryShow(body, "NCHintArrest"); // NC
        var cuffs = new List<EntityUid>();
        if (!IsCuffed(body) && HasComp<CuffableComponent>(body))
        {
            var cuff = Spawn(settings.Handcuffs, Transform(body).Coordinates);
            if (_cuffs.TryAddNewCuffs(body, officer, cuff))
                cuffs.Add(cuff);
            else
                QueueDel(cuff);
        }

        // Nobody is left to bleed out in the back of the van.
        if (_mobState.IsIncapacitated(body))
            _autodoc.Stabilise(body);

        var article = Loc.GetString(level.Article);
        var paid = Book(wanted, level, article);
        _licenses.ApplyArrest(body, wanted.Profile);

        var cell = PickCell();
        var cellTime = cell != null ? level.CellTime : NoCellTime;
        if (cell is { } cellUid)
            MoveTo(body, Transform(cellUid).Coordinates);

        _detentions.Add(new Detention(body, now + cellTime, cuffs));
        _graceUntil[wanted.Profile] = now + cellTime + settings.ReleaseGrace;
        _adminLog.Add(LogType.Action, LogImpact.Medium,
            $"The NPC police arrested {ToPrettyString(body):player} at wanted level {wanted.Level} ({article}, fine {level.Fine})");

        _popup.PopupEntity(() => Loc.GetString("nc-police-arrested-others", ("suspect", Name(body))), body,
            Robust.Shared.Player.Filter.PvsExcept(body), true, PopupType.Medium);
        _dispatch.Notify(body, () => Loc.GetString("nc-police-wanted-header"), () => Loc.GetString(
            paid ? "nc-police-arrested-paid" : "nc-police-arrested-unpaid",
            ("article", article),
            ("fine", level.Fine),
            ("minutes", (int) Math.Ceiling(cellTime.TotalMinutes))));

        Clear(wanted);
    }

    /// <summary>
    /// Fines the arrest and books it in the NCPD records. Returns whether the fine was paid on the spot.
    /// </summary>
    private bool Book(Wanted wanted, NCPoliceResponseLevel level, string article)
    {
        var paid = false;
        if (level.Fine > 0 && _bank.TryGetCharacterAccount(wanted.Body, out var account) &&
            account.Balance >= level.Fine)
        {
            paid = _bank.TryPayService(account, PoliceDepartment, level.Fine, article, null);
        }

        var character = new NCCharacterId(wanted.Profile);
        var reason = Loc.GetString("nc-police-record-reason", ("article", article), ("fine", level.Fine));
        _ = BookAsync(character, article, reason, paid ? 0 : level.Fine);
        return paid;
    }

    private async Task BookAsync(NCCharacterId character, string article, string reason, long unpaidFine)
    {
        try
        {
            if (unpaidFine > 0)
            {
                await _fines.CreateAsync(NCPartyRef.ForCharacter(character), article, reason, unpaidFine, FineDue,
                    NCPartyResolverSystem.NpcPolice, "npc-police");
            }

            var record = await _records.PersistStatusAsync(character, NCPoliceOperationalStatus.Arrested, reason, null,
                Loc.GetString("nc-police-npc-issuer"));
            if (record != null)
                _records.ApplyCommittedStatus(record);
        }
        catch (Exception exception)
        {
            Log.Error($"Unable to book an NPC police arrest of character {character}: {exception}");
        }
    }

    private EntityUid? PickCell()
    {
        var cells = new List<EntityUid>();
        var query = EntityQueryEnumerator<NCPoliceHoldingCellComponent>();
        while (query.MoveNext(out var uid, out _))
            cells.Add(uid);

        return cells.Count == 0 ? null : _random.Pick(cells);
    }

    private void MoveTo(EntityUid body, Robust.Shared.Map.EntityCoordinates coordinates)
    {
        if (TryComp<BuckleComponent>(body, out var buckle) && buckle.BuckledTo != null)
            _buckle.Unbuckle((body, buckle), null);
        if (TryComp<PullableComponent>(body, out var pullable) && pullable.BeingPulled)
            _pulling.TryStopPull(body, pullable);
        _transform.SetCoordinates(body, coordinates);
    }

    private void UpdateDetentions(TimeSpan now)
    {
        for (var i = _detentions.Count - 1; i >= 0; i--)
        {
            var detention = _detentions[i];
            if (now < detention.ReleaseAt)
                continue;

            _detentions.RemoveAt(i);
            Release(detention);
        }
    }

    /// <summary>Time is up: the cuffs come off and the detainee walks out at the release point, if there is one.</summary>
    private void Release(Detention detention)
    {
        var body = detention.Body;
        if (TerminatingOrDeleted(body))
            return;

        foreach (var cuff in detention.Cuffs)
        {
            if (TerminatingOrDeleted(cuff))
                continue;

            if (_cuffs.GetAllCuffs(body).Contains(cuff))
                _cuffs.Uncuff(body, null, cuff);
            QueueDel(cuff);
        }

        var exits = new List<EntityUid>();
        var query = EntityQueryEnumerator<NCPoliceReleasePointComponent>();
        while (query.MoveNext(out var uid, out _))
            exits.Add(uid);
        if (exits.Count > 0)
            MoveTo(body, Transform(_random.Pick(exits)).Coordinates);

        _popup.PopupEntity(() => Loc.GetString("nc-police-released"), body, body, PopupType.Medium);
    }
}
