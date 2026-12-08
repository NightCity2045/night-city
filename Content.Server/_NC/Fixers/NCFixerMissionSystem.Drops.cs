// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Linq;
using Content.Shared._NC.Corporations;
using Content.Shared._NC.Fixers;
using Content.Shared.Storage.Components;

namespace Content.Server._NC.Fixers;

/// <summary>
/// Closing a dead drop hands its mission goods over at once, so nobody can open the crate afterwards and take them.
/// Collections are taken piece by piece and remembered until the whole list is in.
/// </summary>
public sealed partial class NCFixerMissionSystem
{
    private void InitializeDrops()
    {
        SubscribeLocalEvent<NCFixerDeadDropComponent, StorageAfterCloseEvent>(OnDropClosed);
    }

    private void OnDropClosed(Entity<NCFixerDeadDropComponent> drop, ref StorageAfterCloseEvent args)
    {
        var taken = false;
        foreach (var active in _active.Values.ToList())
        {
            if (active.Status != NCFixerMissionStatus.Active || active.Drop != drop.Owner ||
                !_prototypes.TryIndex(active.Mission, out var mission))
            {
                continue;
            }

            switch (mission.Kind)
            {
                case NCFixerMissionKind.Delivery:
                case NCFixerMissionKind.Retrieval:
                    if (active.Item is { } item && IsInside(item, drop.Owner))
                    {
                        QueueDel(item);
                        taken = true;
                        Complete(active, mission);
                    }
                    break;
                case NCFixerMissionKind.Collection:
                    taken |= TakeCollection(active, mission, drop.Owner, partial: true);
                    break;
            }
        }

        if (taken && args.User is { } user)
            _popup.PopupEntity(() => Loc.GetString("nc-fixer-drop-taken"), drop.Owner, user);
    }

    /// <summary>
    /// Takes what a collection still needs out of the drop. With <paramref name="partial"/> anything useful is taken
    /// and counted; without it goods are only taken once they finish the list. Completes the mission when the list
    /// is done. Returns whether anything was taken.
    /// </summary>
    private bool TakeCollection(ActiveMission active, NCFixerMissionPrototype mission, EntityUid drop, bool partial)
    {
        if (active.Delivered.Length != mission.Requirements.Count)
            active.Delivered = new int[mission.Requirements.Count];

        var match = _goods.Match(mission.Requirements, _goods.GetContents(drop));
        var take = new List<(NCCorpRequirementProgress Progress, List<(EntityUid Entity, int Units)> Taken)>();
        var gained = new int[mission.Requirements.Count];
        var complete = true;
        var any = false;
        foreach (var (progress, matched) in match)
        {
            var index = progress.Index;
            var remaining = Math.Max(0, progress.Need - active.Delivered[index]);
            var trimmed = new List<(EntityUid Entity, int Units)>();
            foreach (var (entity, units) in matched)
            {
                if (gained[index] >= remaining)
                    break;

                // Item counts can be split off a stack; a dose container is handed over whole.
                var share = mission.Requirements[index] is NCCorpItemRequirement
                    ? Math.Min(units, remaining - gained[index])
                    : units;
                trimmed.Add((entity, share));
                gained[index] += share;
            }

            if (active.Delivered[index] + gained[index] < progress.Need)
                complete = false;
            if (trimmed.Count > 0)
                any = true;
            take.Add((progress, trimmed));
        }

        if (!any && !complete || !partial && !complete)
            return false;

        _goods.Consume(take);
        for (var i = 0; i < gained.Length; i++)
            active.Delivered[i] += gained[i];

        if (complete)
            Complete(active, mission);
        return any;
    }
}
