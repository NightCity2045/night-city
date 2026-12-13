// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Shared._NC.Skill;
using Robust.Shared.Prototypes;

namespace Content.Shared._NC.Medical;

/// <summary>The skills of the medicine tree. They only permit: no skill, no use.</summary>
public static class NCMedicalSkills
{
    /// <summary>Tourniquet, splint, hemostatic gauze, CPR and defibrillation. Manual pressure and a plain bandage need nothing.</summary>
    public static readonly ProtoId<NCSkillPrototype> FirstAid = "NCFirstAid";

    /// <summary>Scanners and the body scanner console.</summary>
    public static readonly ProtoId<NCSkillPrototype> Diagnostics = "NCDiagnostics";

    /// <summary>Opening a surgical field and the wound, vessel, bone, tendon, nerve and foreign body work.</summary>
    public static readonly ProtoId<NCSkillPrototype> SurgeryI = "NCSurgeryI";

    /// <summary>Organs, brain, eyes, transplants and amputations.</summary>
    public static readonly ProtoId<NCSkillPrototype> SurgeryII = "NCSurgeryII";

    /// <summary>Fitting, calibrating, connecting and removing cyberware inside a body.</summary>
    public static readonly ProtoId<NCSkillPrototype> CyberSurgery = "NCCyberSurgery";

    /// <summary>The cyberware workbench: assembly, firmware and service of a module outside a body.</summary>
    public static readonly ProtoId<NCSkillPrototype> CyberTech = "NCCyberTech";

    /// <summary>The pharmacology stations, reactors, quality control and research.</summary>
    public static readonly ProtoId<NCSkillPrototype> Pharmacology = "NCPharmacology";
}
