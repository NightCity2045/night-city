// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Server._NC.Medical.Autodoc;
using Content.Shared._NC.Medical.Pharmacology;
using Content.Shared.Popups;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._NC.Medical.Pharmacology;

/// <summary>Which doses of a full-restore compound have already been spent on this body.</summary>
[RegisterComponent, Access(typeof(NCPharmaFullRestoreSystem))]
public sealed partial class NCPharmaFullRestoreComponent : Component
{
    /// <summary>The administration time of the last dose that has done its work, per compound.</summary>
    [DataField]
    public Dictionary<ProtoId<NCDrugProfilePrototype>, TimeSpan> Spent = new();
}

/// <summary>
/// Admin-only compounds with <see cref="NCDrugProfilePrototype.FullRestoreAfter"/>: once a dose has acted that long,
/// the body gets the same full treatment a clinic autodoc gives (<see cref="NCAutodocSystem.FieldTreat"/>), through the
/// NC medical model, once per dose. Bullets come out at the patient's feet.
/// </summary>
public sealed partial class NCPharmaFullRestoreSystem : EntitySystem
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(1);

    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private NCAutodocSystem _autodoc = default!;
    [Dependency] private SharedPopupSystem _popup = default!;

    private TimeSpan _nextCheck;

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        if (_timing.CurTime < _nextCheck)
            return;
        _nextCheck = _timing.CurTime + CheckInterval;

        var query = EntityQueryEnumerator<NCPharmacologyComponent>();
        while (query.MoveNext(out var body, out var pharmacology))
        {
            foreach (var (id, exposure) in pharmacology.ActiveDrugs)
            {
                if (!_prototypes.TryIndex(id, out var drug) || drug.FullRestoreAfter is not { } after ||
                    exposure.Concentration < drug.MinimumEffectiveConcentration ||
                    _timing.CurTime - exposure.LastAdministration < after)
                {
                    continue;
                }

                var spent = EnsureComp<NCPharmaFullRestoreComponent>(body);
                if (spent.Spent.TryGetValue(id, out var done) && done == exposure.LastAdministration)
                    continue;

                spent.Spent[id] = exposure.LastAdministration;
                _autodoc.FieldTreat(body, Transform(body).Coordinates);
                _popup.PopupEntity(() => Loc.GetString("nc-pharma-full-restore-done"), body, body);
                // FieldTreat changes the body; the next drug waits for the next check.
                break;
            }
        }
    }
}
