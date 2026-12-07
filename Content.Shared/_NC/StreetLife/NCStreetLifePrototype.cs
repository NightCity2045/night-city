// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Robust.Shared.Prototypes;

namespace Content.Shared._NC.StreetLife;

/// <summary>
/// Street life settings (cvar nc.street_life.enabled): how many passers-by walk around each player, where they
/// appear, who walks each district and what they say.
/// </summary>
[Prototype("ncStreetLife")]
public sealed partial class NCStreetLifePrototype : IPrototype
{
    public static readonly ProtoId<NCStreetLifePrototype> DefaultId = "Default";

    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>Passers-by kept around each player.</summary>
    [DataField]
    public int PerPlayer = 4;

    /// <summary>Passers-by on the whole server at most.</summary>
    [DataField]
    public int MaxTotal = 40;

    /// <summary>Street vendors on the whole server at most; they count toward the players' share.</summary>
    [DataField]
    public int MaxVendors = 4;

    /// <summary>The chance that a newcomer is a vendor rather than a passer-by.</summary>
    [DataField]
    public float VendorChance = 0.12f;

    /// <summary>Newcomers appear no closer than this to any player…</summary>
    [DataField]
    public float SpawnMin = 14f;

    /// <summary>…and no farther than this from the player they come for.</summary>
    [DataField]
    public float SpawnMax = 22f;

    /// <summary>Passers-by this far from every player leave the city; closer ones count toward a player's share.</summary>
    [DataField]
    public float DespawnRange = 32f;

    /// <summary>A passer-by walks this far, more or less, to the next place on its way.</summary>
    [DataField]
    public float WalkMin = 12f;

    [DataField]
    public float WalkMax = 30f;

    /// <summary>The share of walks that end at a building's door, where the passer-by goes inside.</summary>
    [DataField]
    public float GoInsideChance = 0.4f;

    /// <summary>Calm passers-by stroll at this share of their running speed.</summary>
    [DataField]
    public float WalkSpeed = 0.45f;

    /// <summary>Only these city levels have street life (0 is the street level).</summary>
    [DataField]
    public List<int> Levels = new() { 0 };

    /// <summary>Someone aiming a gun this close makes a passer-by put its hands up.</summary>
    [DataField]
    public float ThreatRange = 4f;

    /// <summary>Gunfire this close makes passers-by run.</summary>
    [DataField]
    public float PanicRange = 14f;

    /// <summary>How long hands stay up after the gun is lowered, and how long a passer-by runs.</summary>
    [DataField]
    public TimeSpan HandsUpTime = TimeSpan.FromSeconds(6);

    [DataField]
    public TimeSpan FleeTime = TimeSpan.FromSeconds(20);

    /// <summary>A passer-by says something at most this often.</summary>
    [DataField]
    public TimeSpan LineCooldown = TimeSpan.FromSeconds(4);

    /// <summary>Cash a passer-by carries.</summary>
    [DataField]
    public int CashMin = 5;

    [DataField]
    public int CashMax = 60;

    /// <summary>A mugger goes for players this close.</summary>
    [DataField]
    public float MugRange = 10f;

    /// <summary>After a mugging, paid or not, the mugger leaves players alone this long.</summary>
    [DataField]
    public TimeSpan MugCooldown = TimeSpan.FromMinutes(3);

    /// <summary>How long a mugger waits for the cash before it attacks.</summary>
    [DataField]
    public TimeSpan DemandTime = TimeSpan.FromSeconds(10);

    [DataField]
    public int DemandMin = 30;

    [DataField]
    public int DemandMax = 150;

    /// <summary>The share of muggers that attack a drawn gun instead of backing off.</summary>
    [DataField]
    public float MuggerBoldChance = 0.35f;

    /// <summary>Who walks each district of the city atlas, by district name; the default covers the rest.</summary>
    [DataField]
    public List<NCStreetLifeDistrict> Districts = new();

    [DataField(required: true)]
    public Dictionary<EntProtoId, float> DefaultPedestrians = new();

    /// <summary>Street vendors, by weight.</summary>
    [DataField]
    public Dictionary<EntProtoId, float> Vendors = new();

    /// <summary>What passers-by say: spoken to, afraid of the one talking to them, hands up, running, robbed, hurt.</summary>
    [DataField]
    public List<LocId> CalmLines = new();

    [DataField]
    public List<LocId> FearLines = new();

    [DataField]
    public List<LocId> HandsUpLines = new();

    [DataField]
    public List<LocId> FleeLines = new();

    [DataField]
    public List<LocId> RobbedLines = new();

    [DataField]
    public List<LocId> HurtLines = new();

    [DataField]
    public List<LocId> VendorLines = new();

    /// <summary>What muggers say: walking up, demanding (with $amount), paid, attacking, backing off.</summary>
    [DataField]
    public List<LocId> MugApproachLines = new();

    [DataField]
    public List<LocId> MugDemandLines = new();

    [DataField]
    public List<LocId> MugPaidLines = new();

    [DataField]
    public List<LocId> MugAttackLines = new();

    [DataField]
    public List<LocId> MugBackOffLines = new();
}

[DataDefinition]
public sealed partial class NCStreetLifeDistrict
{
    /// <summary>The district's name in the city atlas.</summary>
    [DataField(required: true)]
    public string Name = string.Empty;

    /// <summary>The share of the usual crowd this district gets (an empty district: 0).</summary>
    [DataField]
    public float Density = 1f;

    /// <summary>Whether street vendors set up here at all.</summary>
    [DataField]
    public bool Vendors = true;

    [DataField(required: true)]
    public Dictionary<EntProtoId, float> Pedestrians = new();
}
