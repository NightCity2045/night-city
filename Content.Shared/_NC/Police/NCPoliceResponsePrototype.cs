// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Shared.Alert;
using Robust.Shared.Prototypes;

namespace Content.Shared._NC.Police;

/// <summary>
/// The city's NPC police (cvar nc.police.npc_enabled): how a wanted level grows and fades and who answers each
/// level when no NCPD player does.
/// </summary>
[Prototype("ncPoliceResponse")]
public sealed partial class NCPoliceResponsePrototype : IPrototype
{
    public static readonly ProtoId<NCPoliceResponsePrototype> DefaultId = "Default";

    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>The HUD alert that shows the wanted level (severity = level).</summary>
    [DataField(required: true)]
    public ProtoId<AlertPrototype> Alert;

    /// <summary>Out of the police's sight a wanted level drops one step after this long.</summary>
    [DataField]
    public TimeSpan Decay = TimeSpan.FromMinutes(3);

    /// <summary>Outside the districts the police watches a level drops this much faster.</summary>
    [DataField]
    public TimeSpan UncoveredDecay = TimeSpan.FromSeconds(90);

    /// <summary>With NCPD players on shift, the NPC police moves only after this long without one of them taking it.</summary>
    [DataField]
    public TimeSpan TakeoverDelay = TimeSpan.FromSeconds(60);

    /// <summary>A squad that has not seen the suspect for this long gives up and leaves.</summary>
    [DataField]
    public TimeSpan SearchTime = TimeSpan.FromMinutes(3);

    /// <summary>Officers see the suspect this far, walls permitting.</summary>
    [DataField]
    public float SightRange = 12f;

    /// <summary>Warned to drop a weapon, the suspect has this long before the officers open fire.</summary>
    [DataField]
    public TimeSpan WarningTime = TimeSpan.FromSeconds(4);

    /// <summary>How long a released detainee has before the police can stop them again for the same thing.</summary>
    [DataField]
    public TimeSpan ReleaseGrace = TimeSpan.FromSeconds(30);

    /// <summary>The handcuffs officers put on.</summary>
    [DataField]
    public EntProtoId Handcuffs = "Handcuffs";

    /// <summary>Wanted levels 1 to 4, in order.</summary>
    [DataField(required: true)]
    public List<NCPoliceResponseLevel> Levels = new();
}

[DataDefinition]
public sealed partial class NCPoliceResponseLevel
{
    /// <summary>Who comes.</summary>
    [DataField(required: true)]
    public List<EntProtoId> Squad = new();

    /// <summary>Time from the alert to the squad's arrival.</summary>
    [DataField]
    public TimeSpan Delay = TimeSpan.FromSeconds(30);

    /// <summary>A decorative AV the squad comes down in; null comes on foot from out of sight.</summary>
    [DataField]
    public EntProtoId? Dropship;

    /// <summary>
    /// Officers open fire on sight. Otherwise they order an armed suspect to drop the weapon, shoot only when they do
    /// not, and cuff an unarmed one.
    /// </summary>
    [DataField]
    public bool Lethal;

    /// <summary>The fine for the arrest.</summary>
    [DataField]
    public long Fine;

    /// <summary>Time in the holding cell.</summary>
    [DataField]
    public TimeSpan CellTime = TimeSpan.FromMinutes(2);

    /// <summary>The article the arrest is booked under.</summary>
    [DataField(required: true)]
    public LocId Article;
}
