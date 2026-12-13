// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Content.Shared._NC.Bank;
using Content.Shared._NC.Corporations;
using Content.Shared._NC.Fixers.Conversation;
using Content.Shared.Roles;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Shared._NC.Fixers;

public enum NCFixerMissionKind : byte
{
    /// <summary>Carry a package from the objective point to a dead drop.</summary>
    Delivery,

    /// <summary>Bring a valuable item (or a target player's PDA) to the fixer's dead drop.</summary>
    Retrieval,

    /// <summary>Destroy an object at the objective point.</summary>
    Sabotage,

    /// <summary>Kill an NPC at the objective point or a target player.</summary>
    Elimination,

    /// <summary>Bring a set of goods to the fixer's dead drop.</summary>
    Collection,

    /// <summary>Beat up an NPC at the objective: down but alive. Killing them fails the job.</summary>
    Beating,

    /// <summary>Scout several points on the owner's ground: someone has to stand at each of them.</summary>
    Recon,

    /// <summary>Dirty money lands on the taker's account and has to be wired on to a shell company in time.</summary>
    Laundering,

    /// <summary>
    /// Talk an NPC at the objective round: win its conversation without anyone drawing a weapon.
    /// </summary>
    Talk,

    /// <summary>
    /// Work a scene: every clue the job places (<see cref="NCMissionClueComponent"/>) has to be read with a
    /// forensic scanner, and the evidence among them has to reach the drop in sealed, unbroken evidence bags.
    /// </summary>
    Investigation,

    /// <summary>
    /// Tail someone: the subject sets off from the objective along a few stops to a hideout. Plant a GPS tracker
    /// on them before they get there and keep your distance; a tail they spot, or one without a tracker, fails.
    /// </summary>
    Tail,
}

public enum NCFixerPayment : byte
{
    /// <summary>Cash appears in the fixer's dead drop.</summary>
    DeadDrop,

    /// <summary>The fixer hands over cash when the taker comes back.</summary>
    InPerson,

    /// <summary>Paid to the taker's bank account.</summary>
    Transfer,

    /// <summary>A corporate job board: paid into the employer's department and corporation accounts.</summary>
    Employer,
}

public enum NCMissionMarkerKind : byte
{
    /// <summary>Where a mission package, item, sabotage target or NPC target appears.</summary>
    Objective,

    /// <summary>Where a temporary dead drop appears for deliveries that do not end at the fixer.</summary>
    DeadDrop,

    /// <summary>Where a guard of the place's owner stands.</summary>
    Guard,

    /// <summary>Where a mission dresses the place: prisoners, evidence, loot, a hatch, a vault terminal.</summary>
    Prop,

    /// <summary>Where a fighter a talk calls out steps in, like the pit at the Redline; without one, they come to the table.</summary>
    Arena,
}

/// <summary>
/// A break-in on a timeline: the breach takes a while, the vault network can be hacked from halfway through
/// (which silences the alarm and lets the crew aim the camera), the alarm goes off soon after the wall is down,
/// and a squad storms the place a few minutes later. The footage only counts if the witness is in the frame.
/// </summary>
[DataDefinition]
public sealed partial class NCHeistSettings
{
    /// <summary>The wall section the Diggers cut through, spawned on the objective marker.</summary>
    [DataField(required: true)]
    public EntProtoId Breach;

    [DataField]
    public TimeSpan BreachTime = TimeSpan.FromMinutes(4);

    /// <summary>Share of the breach after which the vault network is in reach.</summary>
    [DataField]
    public float HackOpensAt = 0.5f;

    [DataField]
    public TimeSpan AlarmDelay = TimeSpan.FromSeconds(60);

    [DataField]
    public TimeSpan SquadDelayMin = TimeSpan.FromMinutes(2);

    [DataField]
    public TimeSpan SquadDelayMax = TimeSpan.FromMinutes(3.5);

    /// <summary>Who answers the alarm.</summary>
    [DataField(required: true)]
    public ProtoId<NCFixerEncounterPrototype> Squad;

    /// <summary>Who climbs through once the wall is down, placed at the vault's prop markers.</summary>
    [DataField]
    public List<EntProtoId> Inside = new();

    /// <summary>The one who has to be on the footage; none means any footage will do.</summary>
    [DataField]
    public EntProtoId? Witness;

    [DataField]
    public float WitnessRange = 6f;
}

/// <summary>Something a mission places at the prop markers of its objective's building when it is taken.</summary>
[DataDefinition]
public sealed partial class NCMissionProp
{
    [DataField(required: true)]
    public EntProtoId Spawn;

    [DataField]
    public int Count = 1;
}

/// <summary>
/// How hard a mission is, shown to the player before taking it. Each tier holds the corridor its random-pool
/// missions must stay in (reward, reputation needed, gained and lost, size of the guard); story missions
/// (weight 0) keep their own pacing. See <see cref="NCMissionTierRules"/>.
/// </summary>
[Prototype("ncMissionTier")]
public sealed partial class NCMissionTierPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>Short label, such as "Tier III · High".</summary>
    [DataField(required: true)]
    public LocId Name;

    /// <summary>What to expect on the ground, such as the kind of guard.</summary>
    [DataField(required: true)]
    public LocId Description;

    [DataField(required: true)]
    public Color Color;

    /// <summary>What a mission of this tier pays.</summary>
    [DataField]
    public NCMissionTierRange Reward = new();

    /// <summary>Street reputation a mission of this tier asks for.</summary>
    [DataField]
    public NCMissionTierRange MinimumReputation = new();

    /// <summary>Street reputation a mission of this tier gives.</summary>
    [DataField]
    public NCMissionTierRange ReputationGain = new();

    /// <summary>Street reputation a mission of this tier takes on failure.</summary>
    [DataField]
    public NCMissionTierRange ReputationLoss = new();

    /// <summary>
    /// Usual size of the guard at one place (the encounter's average roll, before reputation and crew extras).
    /// Missions without an encounter are not checked; a maximum of 0 forbids guards.
    /// </summary>
    [DataField]
    public NCMissionTierRange Defenders = new();

    /// <summary>What a fixer charges up front for one hired gun on a job of this tier; zero offers none.</summary>
    [DataField]
    public long MercenaryPrice;
}

/// <summary>An inclusive range a tier allows for one mission value.</summary>
[DataDefinition]
public sealed partial class NCMissionTierRange
{
    [DataField]
    public long Min;

    [DataField]
    public long Max = long.MaxValue;

    public bool Contains(double value)
    {
        return value >= Min && value <= Max;
    }

    public override string ToString()
    {
        return Max == long.MaxValue ? $"{Min}+" : $"{Min}-{Max}";
    }
}

/// <summary>Who holds a place: a corporation, a gang or nobody. Markers and missions refer to it.</summary>
[Prototype("ncMissionOwner")]
public sealed partial class NCMissionOwnerPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public LocId Name;

    /// <summary>
    /// Defenders who stand at the owner's places even without a mission: they appear when someone wanders up to
    /// an objective and leave once nobody is around. Null keeps the places empty until a mission is taken.
    /// </summary>
    [DataField]
    public ProtoId<NCFixerEncounterPrototype>? Ambient;
}

/// <summary>Defenders spawned around a mission objective when the mission is taken.</summary>
[Prototype("ncFixerEncounter")]
public sealed partial class NCFixerEncounterPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public List<NCFixerEncounterEntry> Entries = new();

    /// <summary>Extra defenders per street reputation level of the taker.</summary>
    [DataField]
    public float ExtraPerLevel = 0.5f;

    /// <summary>What a guard says to someone walking into the post.</summary>
    [DataField]
    public List<LocId> Warnings = new() { "nc-mission-guard-warning-1", "nc-mission-guard-warning-2" };

    /// <summary>What a guard shouts when the group turns hostile.</summary>
    [DataField]
    public List<LocId> Alarms = new() { "nc-mission-guard-alarm-1", "nc-mission-guard-alarm-2" };

    /// <summary>Attacks anyone it sees instead of warning first.</summary>
    [DataField]
    public bool Aggressive;
}

/// <summary>
/// A street patrol: a few of the owners' people walking between their places while a player is on that ground.
/// </summary>
[Prototype("ncMissionPatrol")]
public sealed partial class NCMissionPatrolPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>Whose ground this is: their objective and guard markers are the patrol's waypoints.</summary>
    [DataField(required: true)]
    public List<ProtoId<NCMissionOwnerPrototype>> Owners = new();

    /// <summary>Who walks the patrol.</summary>
    [DataField(required: true)]
    public ProtoId<NCFixerEncounterPrototype> Encounter;

    /// <summary>How many patrols walk at once.</summary>
    [DataField]
    public int Groups = 1;

    /// <summary>A player this close to any waypoint brings the patrol out.</summary>
    [DataField]
    public float ActivationRange = 20f;

    /// <summary>How long a beaten patrol stays away.</summary>
    [DataField]
    public TimeSpan RespawnDelay = TimeSpan.FromMinutes(5);
}

[DataDefinition]
public sealed partial class NCFixerEncounterEntry
{
    [DataField(required: true)]
    public EntProtoId Mob;

    [DataField]
    public int Min = 1;

    [DataField]
    public int Max = 1;
}

/// <summary>A fixer: an NPC players talk to for missions.</summary>
[Prototype("ncFixer")]
public sealed partial class NCFixerPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public LocId Name;

    [DataField]
    public LocId? Description;

    /// <summary>Lines the fixer opens a conversation with; one is picked at random.</summary>
    [DataField]
    public List<LocId> Greetings = new();

    /// <summary>
    /// Lines for a character the fixer already trusts (street reputation at <see cref="TrustedGreetingLevel"/> or
    /// higher); the plain greetings otherwise.
    /// </summary>
    [DataField]
    public List<LocId> TrustedGreetings = new();

    /// <summary>The street reputation level from which the fixer greets a character as someone it knows.</summary>
    public const int TrustedGreetingLevel = 3;

    /// <summary>
    /// Picture shown beside the fixer's lines in dialogue scenes. Without one the fixer's own sprite is drawn
    /// large, taken from the entity prototype with the same id as this fixer.
    /// </summary>
    [DataField]
    public SpriteSpecifier? Portrait;

    [DataField]
    public NCFixerPayment Payment = NCFixerPayment.DeadDrop;

    /// <summary>Whether the Dealer skill can open this fixer's jobs in the PDA program (the six street fixers).</summary>
    [DataField]
    public bool Dealer;

    /// <summary>How many missions the fixer offers each character at once, drawn from the jobs it can take.</summary>
    [DataField]
    public int Offers = 5;

    [DataField]
    public TimeSpan RefreshInterval = TimeSpan.FromMinutes(15);

    /// <summary>
    /// A corporation's internal job board: only employees of this account's department take its jobs.
    /// With <see cref="NCFixerPayment.Employer"/> the reward goes to the employer instead of the taker.
    /// </summary>
    [DataField]
    public ProtoId<NCBankDepartmentPrototype>? Employer;

    /// <summary>Employer payment: the corporation account that receives what the field department does not.</summary>
    [DataField]
    public ProtoId<NCBankDepartmentPrototype>? EmployerCorporation;

    /// <summary>Employer payment: the field department's share of each reward.</summary>
    [DataField]
    public float EmployerShare = 0.5f;
}

/// <summary>One mission of a fixer's pool.</summary>
[Prototype("ncFixerMission")]
public sealed partial class NCFixerMissionPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public ProtoId<NCFixerPrototype> Fixer;

    /// <summary>How hard the mission is, shown in the offer list and the taker's job window.</summary>
    [DataField(required: true)]
    public ProtoId<NCMissionTierPrototype> Tier;

    [DataField(required: true)]
    public NCFixerMissionKind Kind;

    [DataField(required: true)]
    public LocId Name;

    [DataField]
    public LocId? Description;

    [DataField]
    public float Weight = 1f;

    /// <summary>Street reputation the taker needs.</summary>
    [DataField]
    public int MinimumReputation;

    [DataField(required: true)]
    public long Reward;

    [DataField]
    public int ReputationGain = 2;

    [DataField]
    public int ReputationLoss = 3;

    [DataField]
    public TimeSpan TimeLimit = TimeSpan.FromMinutes(30);

    /// <summary>Overrides how the fixer pays for this mission.</summary>
    [DataField]
    public NCFixerPayment? Payment;

    /// <summary>Whose place the objective is in; picks the objective marker.</summary>
    [DataField]
    public ProtoId<NCMissionOwnerPrototype>? Owner;

    /// <summary>Package, valuable item, sabotage target or NPC target spawned at the objective.</summary>
    [DataField]
    public EntProtoId? Item;

    /// <summary>
    /// Retrieval only: a terminal spawned at the objective instead of the item. Hacking it produces the item.
    /// </summary>
    [DataField]
    public EntProtoId? Terminal;

    /// <summary>Deliveries only: the fixer hands the item to the taker instead of it waiting at an objective.</summary>
    [DataField]
    public bool ItemFromFixer;

    /// <summary>The job fails the moment its defenders turn hostile: talks, not a war.</summary>
    [DataField]
    public bool FailOnHostile;

    /// <summary>Recon only: how many points of the owner's ground to scout.</summary>
    [DataField]
    public int ReconPoints = 3;

    /// <summary>Laundering only: the dirty money put on the taker's account.</summary>
    [DataField]
    public long LaunderAmount;

    /// <summary>Laundering only: the shell company account the money has to reach.</summary>
    [DataField]
    public ProtoId<NCBankDepartmentPrototype>? LaunderAccount;

    /// <summary>
    /// Whose dead drop the goods go to, when not the giving fixer's own: one fixer sending the taker to another.
    /// </summary>
    [DataField]
    public ProtoId<NCFixerPrototype>? DropFixer;

    /// <summary>
    /// Placed at the prop markers of the objective's building (in order, wrapping round) when the job is taken.
    /// Props carrying <see cref="NCMissionBonusComponent"/> are side objectives that pay the crew extra.
    /// </summary>
    [DataField]
    public List<NCMissionProp> Props = new();

    /// <summary>
    /// Retrieval with a terminal only: turns the job into a break-in. Diggers cut through a wall at the
    /// objective, the vault terminal sits at a prop marker behind it, and a corporate squad answers the alarm.
    /// </summary>
    [DataField]
    public NCHeistSettings? Heist;

    /// <summary>
    /// Recon only: somebody the crew has to lead past every point, with their escort following the leader.
    /// Each point the partner reaches raises the next of <see cref="Moments"/> in its conversation, and the
    /// job only ends once every moment has been talked past; a fight or a dead partner fails it.
    /// </summary>
    [DataField]
    public EntProtoId? Partner;

    /// <summary>Recon with a partner: the conversation node raised at each point, in the order they are reached.</summary>
    [DataField]
    public List<string> Moments = new();

    /// <summary>
    /// Zero shows the objective (and recon points) as exact markers. Above zero they show as a circle of this
    /// many tiles on the city map, centred somewhere near the place rather than on it, and the job window names
    /// only the district: the crew has to search.
    /// </summary>
    [DataField]
    public float SearchRadius;

    /// <summary>Tail only: whose place the subject heads for at the end of the route.</summary>
    [DataField]
    public ProtoId<NCMissionOwnerPrototype>? TailDestination;

    /// <summary>Tail only: how close the crew can come before the subject starts noticing them.</summary>
    [DataField]
    public float TailSpotRange = 2.5f;

    /// <summary>Tail only: how long in plain view, that close, before the subject makes the tail.</summary>
    [DataField]
    public TimeSpan TailSpotTime = TimeSpan.FromSeconds(8);

    /// <summary>Tail only: how long the subject lingers at the start once the crew shows up, and at each stop.</summary>
    [DataField]
    public TimeSpan TailLinger = TimeSpan.FromSeconds(30);

    /// <summary>Talk only: the conversation the NPC at the objective holds.</summary>
    [DataField]
    public ProtoId<NCConversationPrototype>? Conversation;

    /// <summary>Deliveries only: true sends the package to a dead drop marker instead of the fixer's drop.</summary>
    [DataField]
    public bool DropAtMarker;

    /// <summary>Elimination or retrieval of a player: the target works in one of these departments.</summary>
    [DataField]
    public List<ProtoId<DepartmentPrototype>> TargetDepartments = new();

    /// <summary>Collection only: what to bring.</summary>
    [DataField]
    public List<NCCorpContractRequirement> Requirements = new();

    /// <summary>Defenders spawned at guard markers in the objective's building when the mission is taken.</summary>
    [DataField]
    public ProtoId<NCFixerEncounterPrototype>? Encounter;
}

/// <summary>Street reputation levels shared by all fixers. The prototype with id Default is used.</summary>
[Prototype("ncStreetReputation")]
public sealed partial class NCStreetReputationPrototype : IPrototype
{
    public const string DefaultId = "Default";

    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>Reputation needed for each level, ascending; level 0 starts at 0.</summary>
    [DataField(required: true)]
    public List<int> Thresholds = new();

    [DataField(required: true)]
    public List<LocId> LevelNames = new();

    public int Level(int reputation)
    {
        var level = 0;
        for (var i = 0; i < Thresholds.Count; i++)
        {
            if (reputation >= Thresholds[i])
                level = i;
        }

        return level;
    }
}
