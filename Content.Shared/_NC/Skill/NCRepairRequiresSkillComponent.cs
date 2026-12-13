// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Robust.Shared.Prototypes;

namespace Content.Shared._NC.Skill;

/// <summary>
/// An entity whose normal tool repair (a <c>Repairable</c> mended with its quality tool) needs a skill, such as
/// the lift fans and consoles of an AV. Checked by <c>NCSkillSystem</c>.
/// </summary>
[RegisterComponent]
public sealed partial class NCRepairRequiresSkillComponent : Component
{
    [DataField(required: true)]
    public ProtoId<NCSkillPrototype> Skill;
}
