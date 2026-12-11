// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Shared._NC.Skill;
using Robust.Shared.Prototypes;

namespace Content.Shared._NC.Fixers;

/// <summary>The skills a mission needs from its crew, read off its data; the pool is not filtered by them.</summary>
public static class NCMissionSkills
{
    public static List<ProtoId<NCSkillPrototype>> Required(NCFixerMissionPrototype mission)
    {
        var skills = new List<ProtoId<NCSkillPrototype>>();
        if (mission.Terminal != null || mission.Heist != null)
            skills.Add(NCTechSkills.Hacking);
        if (mission.Kind == NCFixerMissionKind.Investigation)
            skills.Add(NCLawSkills.Forensics);
        if (mission.Kind == NCFixerMissionKind.Tail)
            skills.Add(NCLawSkills.Surveillance);
        return skills;
    }
}
