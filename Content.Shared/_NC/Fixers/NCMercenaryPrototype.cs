// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Robust.Shared.Prototypes;

namespace Content.Shared._NC.Fixers;

/// <summary>
/// A hired gun a fixer rents out to the leader of a job for its duration. The price comes from the job's tier
/// (<see cref="NCMissionTierPrototype.MercenaryPrice"/>); the merc follows the crew's pointed orders and leaves
/// when the job ends.
/// </summary>
[Prototype("ncMercenary")]
public sealed partial class NCMercenaryPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public LocId Name;

    [DataField(required: true)]
    public LocId Description;

    /// <summary>The NPC that is spawned by the fixer.</summary>
    [DataField(required: true)]
    public EntProtoId Mob;

    /// <summary>Fixers who rent this merc out; empty means every fixer.</summary>
    [DataField]
    public List<ProtoId<NCFixerPrototype>> Fixers = new();

    /// <summary>
    /// A medtech: stabilises a downed crew member this many times per job and patches the crew up once the fight
    /// is over. Zero for fighters.
    /// </summary>
    [DataField]
    public int Stabilisations;

    /// <summary>Listed first in the fixer window.</summary>
    [DataField]
    public int Order;
}
