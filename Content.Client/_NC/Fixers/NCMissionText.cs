// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Shared._NC.Fixers;
using Robust.Shared.Prototypes;

namespace Content.Client._NC.Fixers;

/// <summary>Player-facing wording of mission data, shared by the fixer window and the personal mission window.</summary>
public static class NCMissionText
{
    public static string Place(IPrototypeManager prototypes, NCMissionPlace place)
    {
        var owner = place.Owner is { } ownerId && prototypes.TryIndex(ownerId, out var prototype)
            ? Loc.GetString(prototype.Name)
            : Loc.GetString("nc-fixer-place-unknown");
        if (place.SearchRadius > 0)
        {
            return Loc.GetString("nc-fixer-place-area",
                ("district", place.District ?? Loc.GetString("nc-fixer-place-unknown")),
                ("radius", place.SearchRadius),
                ("floor", place.Floor),
                ("owner", owner));
        }

        return Loc.GetString("nc-fixer-place",
            ("district", place.District ?? Loc.GetString("nc-fixer-place-unknown")),
            ("building", place.Building ?? Loc.GetString("nc-fixer-place-unknown")),
            ("floor", place.Floor),
            ("owner", owner));
    }

    /// <summary>The mission's difficulty tier as one line, with the tier's colour.</summary>
    public static bool TryTier(IPrototypeManager prototypes, NCFixerMissionPrototype mission, out string text, out Color color)
    {
        text = string.Empty;
        color = Color.White;
        if (!prototypes.TryIndex(mission.Tier, out var tier))
            return false;

        text = Loc.GetString("nc-mission-tier-line",
            ("tier", Loc.GetString(tier.Name)),
            ("description", Loc.GetString(tier.Description)));
        color = tier.Color;
        return true;
    }

    /// <summary>The skills the mission needs, as one line; false when it needs none.</summary>
    public static bool TrySkills(IPrototypeManager prototypes, NCFixerMissionPrototype mission, out string text)
    {
        text = string.Empty;
        var names = new List<string>();
        foreach (var skill in NCMissionSkills.Required(mission))
        {
            if (prototypes.TryIndex(skill, out var prototype))
                names.Add(Loc.GetString(prototype.Name));
        }

        if (names.Count == 0)
            return false;

        text = Loc.GetString("nc-mission-skills-line", ("skills", string.Join(", ", names)));
        return true;
    }

    /// <summary>Minutes and seconds, never below zero.</summary>
    public static string Clock(TimeSpan left)
    {
        if (left < TimeSpan.Zero)
            left = TimeSpan.Zero;
        return $"{(int) left.TotalMinutes:00}:{left.Seconds:00}";
    }

    public static string TimeLeft(TimeSpan left)
    {
        if (left < TimeSpan.Zero)
            left = TimeSpan.Zero;
        return Loc.GetString("nc-fixer-status-time", ("time", $"{(int) left.TotalMinutes:00}:{left.Seconds:00}"));
    }

    public static string KindName(NCFixerMissionKind kind)
    {
        return kind switch
        {
            NCFixerMissionKind.Delivery => "nc-fixer-kind-delivery",
            NCFixerMissionKind.Retrieval => "nc-fixer-kind-retrieval",
            NCFixerMissionKind.Sabotage => "nc-fixer-kind-sabotage",
            NCFixerMissionKind.Elimination => "nc-fixer-kind-elimination",
            NCFixerMissionKind.Beating => "nc-fixer-kind-beating",
            NCFixerMissionKind.Recon => "nc-fixer-kind-recon",
            NCFixerMissionKind.Laundering => "nc-fixer-kind-laundering",
            NCFixerMissionKind.Talk => "nc-fixer-kind-talk",
            NCFixerMissionKind.Investigation => "nc-fixer-kind-investigation",
            NCFixerMissionKind.Tail => "nc-fixer-kind-tail",
            _ => "nc-fixer-kind-collection",
        };
    }
}
