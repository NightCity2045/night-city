// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

namespace Content.Shared._NC.Medical;

/// <summary>
/// Raised on a defibrillator before a zap do-after starts so Night City can refuse users who lack the skill.
/// </summary>
public sealed class NCDefibrillatorUseAttemptEvent(EntityUid user, EntityUid target) : CancellableEntityEventArgs
{
    public readonly EntityUid User = user;
    public readonly EntityUid Target = target;
}
