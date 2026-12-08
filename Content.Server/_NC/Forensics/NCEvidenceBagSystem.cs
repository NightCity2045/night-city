// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Server._NC.City.Atlas;
using Content.Shared._NC.Forensics;
using Content.Shared.Examine;
using Content.Shared.Hands.Components;
using Content.Shared.Popups;
using Robust.Server.GameObjects;
using Robust.Shared.Containers;
using Robust.Shared.Timing;

namespace Content.Server._NC.Forensics;

/// <summary>
/// Chain of custody for evidence bags: the first item seals the bag with who, where and when; taking it out
/// breaks the seal, which stays broken. The label shows on examine and on a forensic scan.
/// </summary>
public sealed partial class NCEvidenceBagSystem : EntitySystem
{
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedContainerSystem _containers = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private AppearanceSystem _appearance = default!;
    [Dependency] private NCCityAtlasSystem _atlas = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<NCEvidenceBagComponent, EntInsertedIntoContainerMessage>(OnInserted);
        SubscribeLocalEvent<NCEvidenceBagComponent, EntRemovedFromContainerMessage>(OnRemoved);
        SubscribeLocalEvent<NCEvidenceBagComponent, ExaminedEvent>(OnExamined);
        SubscribeLocalEvent<NCEvidenceBagComponent, NCForensicFindingsEvent>(OnScanned);
    }

    private void OnInserted(Entity<NCEvidenceBagComponent> ent, ref EntInsertedIntoContainerMessage args)
    {
        if (ent.Comp.State != NCEvidenceSealState.Open || TerminatingOrDeleted(ent))
            return;

        // The one holding the bag is the one sealing it.
        var sealer = _containers.TryGetContainingContainer(ent.Owner, out var holder) &&
                     HasComp<HandsComponent>(holder.Owner)
            ? Name(holder.Owner)
            : null;
        _atlas.GetLocation(ent, out var district, out var building);

        ent.Comp.State = NCEvidenceSealState.Sealed;
        ent.Comp.SealedBy = sealer;
        ent.Comp.SealedWhere = building ?? district;
        ent.Comp.SealedAt = _timing.CurTime;
        ent.Comp.Contents = Name(args.Entity);
        Dirty(ent);
        _appearance.SetData(ent, NCEvidenceBagVisuals.State, ent.Comp.State);
        if (holder != null)
            _popup.PopupEntity(() => Loc.GetString("nc-evidence-bag-sealed"), ent, holder.Owner);
    }

    private void OnRemoved(Entity<NCEvidenceBagComponent> ent, ref EntRemovedFromContainerMessage args)
    {
        if (ent.Comp.State != NCEvidenceSealState.Sealed || TerminatingOrDeleted(ent))
            return;

        ent.Comp.State = NCEvidenceSealState.Broken;
        Dirty(ent);
        _appearance.SetData(ent, NCEvidenceBagVisuals.State, ent.Comp.State);
    }

    private void OnExamined(Entity<NCEvidenceBagComponent> ent, ref ExaminedEvent args)
    {
        if (!args.IsInDetailsRange)
            return;

        foreach (var line in Label(ent.Comp))
            args.PushMarkup(line);
    }

    private void OnScanned(Entity<NCEvidenceBagComponent> ent, ref NCForensicFindingsEvent args)
    {
        args.Lines.AddRange(Label(ent.Comp));
    }

    private IEnumerable<string> Label(NCEvidenceBagComponent bag)
    {
        switch (bag.State)
        {
            case NCEvidenceSealState.Open:
                yield return Loc.GetString("nc-evidence-bag-open");
                yield break;
            case NCEvidenceSealState.Broken:
                yield return Loc.GetString("nc-evidence-bag-broken");
                break;
            default:
                yield return Loc.GetString("nc-evidence-bag-intact");
                break;
        }

        yield return Loc.GetString("nc-evidence-bag-label",
            ("contents", bag.Contents ?? Loc.GetString("nc-evidence-bag-unknown")),
            ("by", bag.SealedBy ?? Loc.GetString("nc-evidence-bag-unknown")),
            ("where", bag.SealedWhere ?? Loc.GetString("nc-evidence-bag-unknown")),
            ("time", $"{(int) bag.SealedAt.TotalHours:00}:{bag.SealedAt.Minutes:00}"));
    }
}
