// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

namespace Content.Shared._NC.Preferences;

/// <summary>
/// The character description is how others see a character up close; a character cannot enter a round without one.
/// </summary>
public static class NCCharacterDescriptionRules
{
    /// <summary>Length of the description as it counts: surrounding blanks do not.</summary>
    public static int Length(string? description) => description?.Trim().Length ?? 0;

    /// <summary>Whether the description is long enough to play the character.</summary>
    public static bool IsComplete(string? description, int minimumLength) =>
        minimumLength <= 0 || Length(description) >= minimumLength;
}
