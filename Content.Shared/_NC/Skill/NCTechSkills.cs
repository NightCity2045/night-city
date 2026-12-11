// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Robust.Shared.Prototypes;

namespace Content.Shared._NC.Skill;

/// <summary>The skills of the technique tree. They only permit: no skill, no use.</summary>
public static class NCTechSkills
{
    /// <summary>Disarming traps and charges with a multitool.</summary>
    public static readonly ProtoId<NCSkillPrototype> Electronics = "NCElectronics";

    /// <summary>Hacking mission terminals and the control panels of trap networks.</summary>
    public static readonly ProtoId<NCSkillPrototype> Hacking = "NCHacking";

    /// <summary>Repairing and servicing cars and welding AV fans and consoles.</summary>
    public static readonly ProtoId<NCSkillPrototype> VehicleRepair = "NCVehicleRepair";

    /// <summary>Weapon, armor and implant fabricators.</summary>
    public static readonly ProtoId<NCSkillPrototype> Fabrication = "NCFabrication";

    /// <summary>Working an RCD.</summary>
    public static readonly ProtoId<NCSkillPrototype> Construction = "NCConstruction";
}
