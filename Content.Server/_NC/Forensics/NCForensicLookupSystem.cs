// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Shared.Forensics.Components;

namespace Content.Server._NC.Forensics;

/// <summary>What a trace found at a scene leads to.</summary>
public enum NCForensicMatchKind : byte
{
    Fingerprint,
    Dna,
    Face,
    WeaponRegistered,
    WeaponUnregistered,
}

/// <summary>
/// The police side of a trace: a fingerprint or DNA string read by a scanner, or a gun's serial number, matched
/// against the people and guns in the city this round. Used by the NCPD records console search.
/// </summary>
public sealed partial class NCForensicLookupSystem : EntitySystem
{
    [Dependency] private NCBallisticsSystem _ballistics = default!;

    /// <summary>
    /// Matches a search against fingerprints, DNA and gun serials. <paramref name="name"/> is the person the trace
    /// belongs to, or for a registered gun the person it is registered to.
    /// </summary>
    public bool TryLookup(string query, out NCForensicMatchKind kind, out string name, out string detail)
    {
        kind = default;
        name = string.Empty;
        detail = string.Empty;
        var trimmed = query.Trim();
        if (trimmed.Length < 4)
            return false;

        var prints = EntityQueryEnumerator<FingerprintComponent>();
        while (prints.MoveNext(out var uid, out var print))
        {
            if (string.Equals(print.Fingerprint, trimmed, StringComparison.OrdinalIgnoreCase))
            {
                kind = NCForensicMatchKind.Fingerprint;
                name = Name(uid);
                return true;
            }
        }

        // A face code from an ID scanner's photo.
        var faces = EntityQueryEnumerator<Content.Shared._NC.Identity.NCPlayerCharacterComponent>();
        while (faces.MoveNext(out var uid, out var face))
        {
            if (face.Faceprint.Length > 0 && string.Equals(face.Faceprint, trimmed, StringComparison.OrdinalIgnoreCase))
            {
                kind = NCForensicMatchKind.Face;
                name = Name(uid);
                return true;
            }
        }

        var dnas = EntityQueryEnumerator<DnaComponent>();
        while (dnas.MoveNext(out var uid, out var dna))
        {
            if (string.Equals(dna.DNA, trimmed, StringComparison.OrdinalIgnoreCase))
            {
                kind = NCForensicMatchKind.Dna;
                name = Name(uid);
                return true;
            }
        }

        // The register first: it remembers guns that no longer exist.
        if (_ballistics.TryGetRegistration(trimmed, out var registration))
        {
            kind = NCForensicMatchKind.WeaponRegistered;
            name = registration.Holder;
            detail = Loc.GetString("nc-forensic-lookup-weapon-detail", ("serial", registration.Serial),
                ("weapon", registration.Weapon), ("name", registration.Holder), ("issuer", registration.Issuer));
            return true;
        }

        if (!_ballistics.TryFindBySerial(trimmed, out var gun))
            return false;

        kind = NCForensicMatchKind.WeaponUnregistered;
        detail = Loc.GetString("nc-forensic-lookup-weapon-unregistered", ("serial", gun.Value.Comp.Serial),
            ("weapon", Name(gun.Value.Owner)));
        return true;
    }
}
