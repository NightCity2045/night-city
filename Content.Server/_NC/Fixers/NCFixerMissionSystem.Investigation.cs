// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Linq;
using Content.Server._NC.Forensics;
using Content.Shared._NC.Fixers;
using Content.Shared._NC.Forensics;
using Content.Shared.Mind;

namespace Content.Server._NC.Fixers;

/// <summary>
/// Scene jobs: the job lays out its clues at the objective's building (the scene itself at the objective, the
/// rest at its prop markers). The crew reads every clue with a forensic scanner; the evidence among them goes
/// into evidence bags, and the job is done once every piece of evidence is in the drop, each in a bag whose seal
/// was never broken. A clue that is destroyed, or evidence handed in loose or in a broken bag, fails the job.
/// </summary>
public sealed partial class NCFixerMissionSystem
{
    private void InitializeInvestigation()
    {
        SubscribeLocalEvent<NCMissionClueComponent, NCForensicFindingsEvent>(OnClueScanned);
    }

    private bool TryStartInvestigation(ActiveMission active, NCFixerMissionPrototype mission)
    {
        if (PickMarker(NCMissionMarkerKind.Objective, mission.Owner, null) is not { } objective)
            return false;

        active.Objective = objective;
        if (mission.Item is { } scene)
            active.Item = SpawnMissionEntity(active, scene, Transform(objective).Coordinates);
        return true;
    }

    private void OnClueScanned(Entity<NCMissionClueComponent> ent, ref NCForensicFindingsEvent args)
    {
        if (ent.Comp.Hint is { } hint)
            args.Lines.Add(Loc.GetString(hint));

        if (ent.Comp.Scanned ||
            CompOrNull<NCMissionEntityComponent>(ent)?.Mission is not { } missionId ||
            _active.Values.FirstOrDefault(active => active.Id == missionId) is not { } active ||
            !_minds.TryGetMind(args.User, out var mind, out _) ||
            !Minds(active).Contains(mind))
        {
            return;
        }

        ent.Comp.Scanned = true;
        var clues = Clues(active).ToList();
        Notify(active, () => Loc.GetString("nc-fixer-investigation-progress",
            ("done", clues.Count(clue => clue.Comp.Scanned)), ("total", clues.Count)));
    }

    private IEnumerable<Entity<NCMissionClueComponent>> Clues(ActiveMission active)
    {
        foreach (var uid in active.Spawned)
        {
            if (TryComp<NCMissionClueComponent>(uid, out var clue))
                yield return (uid, clue);
        }
    }

    private void CheckInvestigation(ActiveMission active, NCFixerMissionPrototype mission)
    {
        var name = Loc.GetString(mission.Name);
        var allScanned = true;
        var allIn = true;
        foreach (var (uid, clue) in Clues(active).ToList())
        {
            if (TerminatingOrDeleted(uid))
            {
                Fail(active, mission, Loc.GetString("nc-fixer-mission-item-lost", ("mission", name)));
                return;
            }

            allScanned &= clue.Scanned;
            if (!clue.Evidence)
                continue;

            if (active.Drop is not { } drop || Deleted(drop) || !IsInside(uid, drop))
            {
                allIn = false;
                continue;
            }

            // Handed in: it counts only in a bag sealed at the scene and never opened since.
            if (!TryComp<NCEvidenceBagComponent>(Transform(uid).ParentUid, out var bag) ||
                bag.State != NCEvidenceSealState.Sealed)
            {
                Fail(active, mission, Loc.GetString("nc-fixer-investigation-tainted", ("mission", name)));
                return;
            }
        }

        if (allScanned && allIn)
            Complete(active, mission);
    }
}
