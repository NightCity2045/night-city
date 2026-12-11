// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

namespace Content.Server._NC.Forensics;

/// <summary>Raised on a forensic scanner before it starts a scan; cancelled when the user may not work it.</summary>
public sealed class NCForensicScanAttemptEvent(EntityUid user) : CancellableEntityEventArgs
{
    public readonly EntityUid User = user;
}
