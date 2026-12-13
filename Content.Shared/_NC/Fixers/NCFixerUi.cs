// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Content.Shared._NC.Fixers.Story;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._NC.Fixers;

[Serializable, NetSerializable]
public enum NCFixerUiKey : byte
{
    Key,
}

public enum NCFixerMissionStatus : byte
{
    Active,
    AwaitingPayment,
}

/// <summary>
/// Where something of a mission is: district and building from the city atlas, and the floor. A search radius
/// above zero hides the building: only "somewhere around here".
/// </summary>
[Serializable, NetSerializable]
public sealed record NCMissionPlace(
    string? District,
    string? Building,
    int Floor,
    ProtoId<NCMissionOwnerPrototype>? Owner,
    int SearchRadius = 0);

[Serializable, NetSerializable]
public sealed record NCFixerOffer(int Slot, ProtoId<NCFixerMissionPrototype> Mission, bool Locked);

[Serializable, NetSerializable]
public sealed record NCFixerActiveMission(
    ProtoId<NCFixerMissionPrototype> Mission,
    ProtoId<NCFixerPrototype> Fixer,
    NCFixerMissionStatus Status,
    TimeSpan TimeLeft,
    NCMissionPlace? Objective,
    NCMissionPlace? Drop,
    string? TargetName,
    bool Leader,
    List<string> Crew);

/// <summary>A player standing at the fixer whom the leader can invite into the crew.</summary>
[Serializable, NetSerializable]
public sealed record NCFixerCrewCandidate(NetEntity Entity, string Name);

/// <summary>An invitation into another player's crew for a job of this fixer.</summary>
[Serializable, NetSerializable]
public sealed record NCFixerCrewInvite(int Leader, string LeaderName, ProtoId<NCFixerMissionPrototype> Mission);

/// <summary>
/// The fixer window of one player. Sent to each viewer on its own, because the job pool, reputation and crew
/// are personal.
/// </summary>
[Serializable, NetSerializable]
public sealed class NCFixerUiState(
    ProtoId<NCFixerPrototype> fixer,
    int greeting,
    bool trustedGreeting,
    int reputation,
    int level,
    List<NCFixerOffer> offers,
    List<NCFixerStoryOffer> story,
    NCFixerActiveMission? active,
    bool activeHere,
    List<NCFixerCrewCandidate> candidates,
    List<NCFixerCrewInvite> invites,
    List<NCFixerMercenaryOffer> mercenaries,
    int mercenarySlots,
    List<string> hiredMercenaries) : BoundUserInterfaceMessage
{
    public readonly ProtoId<NCFixerPrototype> Fixer = fixer;
    public readonly int Greeting = greeting;

    /// <summary>The greeting is taken from the fixer's lines for a runner it already trusts.</summary>
    public readonly bool TrustedGreeting = trustedGreeting;
    public readonly int Reputation = reputation;
    public readonly int Level = level;
    public readonly List<NCFixerOffer> Offers = offers;

    /// <summary>Story chapters this fixer can give the character now, shown above the regular jobs.</summary>
    public readonly List<NCFixerStoryOffer> Story = story;
    public readonly NCFixerActiveMission? Active = active;

    /// <summary>The active mission was given by this fixer, so it can be abandoned or paid out here.</summary>
    public readonly bool ActiveHere = activeHere;

    /// <summary>Leader only: players at the fixer who can be invited into the crew.</summary>
    public readonly List<NCFixerCrewCandidate> Candidates = candidates;

    /// <summary>Crews of this fixer's jobs the viewer was invited into.</summary>
    public readonly List<NCFixerCrewInvite> Invites = invites;

    /// <summary>Leader only, at the job's fixer: hired guns the fixer rents out for this job.</summary>
    public readonly List<NCFixerMercenaryOffer> Mercenaries = mercenaries;

    /// <summary>How many more can join the crew, players or hired guns.</summary>
    public readonly int MercenarySlots = mercenarySlots;

    /// <summary>Names of the hired guns already working this job.</summary>
    public readonly List<string> HiredMercenaries = hiredMercenaries;
}

/// <summary>A hired gun the leader can rent for the job at hand.</summary>
[Serializable, NetSerializable]
public sealed record NCFixerMercenaryOffer(ProtoId<NCMercenaryPrototype> Mercenary, long Price);

/// <summary>The leader rents a hired gun for the job.</summary>
[Serializable, NetSerializable]
public sealed class NCFixerHireMercenaryMessage(ProtoId<NCMercenaryPrototype> mercenary) : BoundUserInterfaceMessage
{
    public readonly ProtoId<NCMercenaryPrototype> Mercenary = mercenary;
}

[Serializable, NetSerializable]
public sealed class NCFixerAcceptMessage(int slot) : BoundUserInterfaceMessage
{
    public readonly int Slot = slot;
}

[Serializable, NetSerializable]
public sealed class NCFixerAbandonMessage : BoundUserInterfaceMessage;

[Serializable, NetSerializable]
public sealed class NCFixerCollectPaymentMessage : BoundUserInterfaceMessage;

/// <summary>The leader invites a player standing at the fixer into the crew of the current job.</summary>
[Serializable, NetSerializable]
public sealed class NCFixerInviteMessage(NetEntity target) : BoundUserInterfaceMessage
{
    public readonly NetEntity Target = target;
}

/// <summary>Joins the crew the viewer was invited into.</summary>
[Serializable, NetSerializable]
public sealed class NCFixerJoinCrewMessage(int leader) : BoundUserInterfaceMessage
{
    public readonly int Leader = leader;
}
