// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using System.Linq;
using Content.Shared.Roles;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._NC.Skill;

/// <summary>
/// The skills a character must have learned to take a job. A job without one (residents) needs nothing.
/// </summary>
[Prototype("ncJobSkills")]
public sealed partial class NCJobSkillsPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public ProtoId<JobPrototype> Job;

    [DataField(required: true)]
    public List<ProtoId<NCSkillPrototype>> Skills = new();
}

public static class NCJobSkillRules
{
    /// <summary>The skills the job needs that are not among <paramref name="learned"/>.</summary>
    public static List<ProtoId<NCSkillPrototype>> Missing(IPrototypeManager prototypes, ProtoId<JobPrototype> job,
        IReadOnlyCollection<string> learned)
    {
        var missing = new List<ProtoId<NCSkillPrototype>>();
        foreach (var requirement in prototypes.EnumeratePrototypes<NCJobSkillsPrototype>())
        {
            if (requirement.Job != job)
                continue;

            missing.AddRange(requirement.Skills.Where(skill => !learned.Contains(skill.Id)));
        }

        return missing;
    }

    /// <summary>The skills named in the player's language, joined for a message.</summary>
    public static string Names(IPrototypeManager prototypes, IEnumerable<ProtoId<NCSkillPrototype>> skills) =>
        string.Join(", ", skills.Select(skill => prototypes.TryIndex(skill, out var prototype)
            ? Loc.GetString(prototype.Name)
            : skill.Id));
}

/// <summary>Server to client: the skills of the player's characters by slot, for the lobby's job locks.</summary>
[Serializable, NetSerializable]
public sealed class NCCharacterSkillsEvent(bool enforced, Dictionary<int, string[]> learned) : EntityEventArgs
{
    public bool Enforced { get; } = enforced;
    public Dictionary<int, string[]> Learned { get; } = learned;
}

/// <summary>Client to server: open the skill window for the character in this slot from the lobby.</summary>
[Serializable, NetSerializable]
public sealed class NCOpenLobbySkillsRequestEvent(int slot) : EntityEventArgs
{
    public int Slot { get; } = slot;
}
