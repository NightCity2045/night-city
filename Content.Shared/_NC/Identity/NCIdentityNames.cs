// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Shared.Access.Systems;
using Content.Shared.Humanoid;
using Content.Shared.IdentityManagement;
using Content.Shared.IdentityManagement.Components;

namespace Content.Shared._NC.Identity;

/// <summary>
/// How a player character is named to someone else. A stranger is their sex and age ("young man"); someone who has
/// been told a name sees that name while the face is in view. An identity card held or worn shows its name in
/// brackets after either, unless it is the same name.
/// </summary>
public static class NCIdentityNames
{
    /// <summary>Whether the subject is a player character, and so a stranger until introduced.</summary>
    public static bool IsCharacter(EntityUid subject, IEntityManager entities) =>
        entities.HasComponent<NCPlayerCharacterComponent>(subject);

    /// <summary>Sex and age only, as a stranger sees them: "young man", "old woman".</summary>
    public static string Descriptor(EntityUid subject, IEntityManager entities)
    {
        var gender = Robust.Shared.Enums.Gender.Epicene;
        var age = string.Empty;
        if (entities.TryGetComponent<HumanoidProfileComponent>(subject, out var profile))
        {
            gender = profile.Gender;
            age = entities.System<HumanoidProfileSystem>().GetAgeRepresentation(profile.Species, profile.Age);
        }

        return Stranger(gender, age);
    }

    /// <summary>A stranger's description from sex and age.</summary>
    public static string Stranger(Robust.Shared.Enums.Gender gender, string age)
    {
        var person = gender switch
        {
            Robust.Shared.Enums.Gender.Female => Loc.GetString("identity-gender-feminine"),
            Robust.Shared.Enums.Gender.Male => Loc.GetString("identity-gender-masculine"),
            _ => Loc.GetString("identity-gender-person"),
        };
        return Loc.GetString("nc-identity-stranger", ("age", age), ("gender", person)).Trim();
    }

    /// <summary>Sex and age by ear: "male voice", "young female voice".</summary>
    public static string VoiceDescriptor(EntityUid subject, IEntityManager entities)
    {
        var gender = Robust.Shared.Enums.Gender.Epicene;
        var age = string.Empty;
        if (entities.TryGetComponent<HumanoidProfileComponent>(subject, out var profile))
        {
            gender = profile.Gender;
            age = entities.System<HumanoidProfileSystem>().GetAgeRepresentation(profile.Species, profile.Age);
        }

        var voice = gender switch
        {
            Robust.Shared.Enums.Gender.Female => Loc.GetString("nc-identity-voice-feminine"),
            Robust.Shared.Enums.Gender.Male => Loc.GetString("nc-identity-voice-masculine"),
            _ => Loc.GetString("nc-identity-voice-person"),
        };
        return Loc.GetString("nc-identity-voice", ("age", age), ("voice", voice)).Trim();
    }

    /// <summary>The name on an identity card the subject holds or wears in the ID slot, if any.</summary>
    public static string? CardName(EntityUid subject, IEntityManager entities)
    {
        return entities.System<SharedIdCardSystem>().TryFindIdCard(subject, out var card) &&
               !string.IsNullOrWhiteSpace(card.Comp.FullName)
            ? card.Comp.FullName
            : null;
    }

    /// <summary>Whether the subject's face is covered, so nobody can tell who they are by looking.</summary>
    public static bool FaceHidden(EntityUid subject, IEntityManager entities)
    {
        var ev = new SeeIdentityAttemptEvent();
        entities.EventBus.RaiseLocalEvent(subject, ev);
        return ev.Cancelled;
    }

    /// <summary>A name with the card's name in brackets after it, when the card says something else.</summary>
    public static string WithCard(string name, string? card) =>
        card == null || string.Equals(card, name, StringComparison.Ordinal) ? name : $"{name} ({card})";

    /// <summary>The name the viewer knows this body by, whatever the face shows.</summary>
    public static bool TryGetKnownName(EntityUid subject, EntityUid viewer, IEntityManager entities, out string name)
    {
        name = string.Empty;
        return entities.TryGetComponent<NCAcquaintancesComponent>(viewer, out var known) &&
               known.Names.TryGetValue(entities.GetNetEntity(subject), out name!);
    }

    /// <summary>
    /// What a viewer sees the subject as: the known name and card while the face is in view, else nothing, so the
    /// stranger's description applies.
    /// </summary>
    public static bool TryGetSeenName(EntityUid subject, EntityUid viewer, IEntityManager entities, out string name)
    {
        name = string.Empty;
        if (subject == viewer || !IsCharacter(subject, entities) ||
            !TryGetKnownName(subject, viewer, entities, out var known) || FaceHidden(subject, entities))
            return false;

        name = WithCard(known, CardName(subject, entities));
        return true;
    }
}
