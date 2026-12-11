// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Robust.Shared.Prototypes;

namespace Content.Shared._NC.Skill;

/// <summary>Ids of the law skills (tree <c>NCLaw</c>). Skills only permit: without one the work does not start.</summary>
public static class NCLawSkills
{
    /// <summary>Working the forensic scanner.</summary>
    public static readonly ProtoId<NCSkillPrototype> Forensics = "NCForensics";

    /// <summary>Searching the NCPD records by fingerprint, DNA, gun serial or face.</summary>
    public static readonly ProtoId<NCSkillPrototype> Records = "NCRecords";

    /// <summary>Planting GPS trackers, sweeping for bugs and reading the NCPD monitoring console.</summary>
    public static readonly ProtoId<NCSkillPrototype> Surveillance = "NCSurveillance";
}
