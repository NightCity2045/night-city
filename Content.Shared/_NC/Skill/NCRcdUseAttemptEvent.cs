// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

namespace Content.Shared._NC.Skill;

/// <summary>Raised on an RCD before its build do-after starts so Night City can refuse users without the skill.</summary>
public sealed class NCRcdUseAttemptEvent(EntityUid user) : CancellableEntityEventArgs
{
    public readonly EntityUid User = user;
}
