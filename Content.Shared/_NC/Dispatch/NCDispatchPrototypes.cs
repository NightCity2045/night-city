// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Content.Shared._NC.Bank;
using Content.Shared.Roles;
using Robust.Shared.Audio;
using Robust.Shared.Prototypes;

namespace Content.Shared._NC.Dispatch;

/// <summary>
/// A city emergency service residents call from their PDA: NCPD or Trauma Team. Members of
/// <see cref="Department"/> receive its incidents in their dispatcher program and on the city map.
/// </summary>
[Prototype("ncEmergencyService")]
public sealed partial class NCEmergencyServicePrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public LocId Name;

    /// <summary>Job department whose members answer the calls.</summary>
    [DataField(required: true)]
    public ProtoId<DepartmentPrototype> Department;

    /// <summary>The service's radio band, where the dispatcher reads out every new incident.</summary>
    [DataField]
    public ProtoId<Content.Shared.Radio.RadioChannelPrototype>? RadioChannel;

    /// <summary>Bank account paid calls and subscriptions are paid into.</summary>
    [DataField]
    public ProtoId<NCBankDepartmentPrototype>? Account;

    /// <summary>Price of one call for a caller without a subscription. Zero means calls are free.</summary>
    [DataField]
    public long CallPrice;

    /// <summary>
    /// Share of <see cref="CallPrice"/> the crew on scene shares out of the service's account when a member closes a
    /// call the crew reached and the patient is still alive or can be brought back. Zero pays nothing.
    /// </summary>
    [DataField]
    public float CrewBonusShare;

    /// <summary>Arrival target of a paid one-off call; late arrival refunds the call.</summary>
    [DataField]
    public TimeSpan? CallResponseTime;

    /// <summary>Time between two calls of one caller to this service.</summary>
    [DataField]
    public TimeSpan CallCooldown = TimeSpan.FromMinutes(1);

    /// <summary>Whether calls from districts without police coverage are marked as outside the patrol area.</summary>
    [DataField]
    public bool UsesCoverage;
}

/// <summary>
/// A Trauma Team subscription tier. The price is charged when the subscription starts and on every payday from
/// the subscriber's account; a crew arriving later than <see cref="ResponseTime"/> refunds one payment.
/// </summary>
[Prototype("ncTraumaPlan")]
public sealed partial class NCTraumaPlanPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public LocId Name;

    [DataField(required: true)]
    public LocId Description;

    [DataField(required: true)]
    public long Price;

    [DataField(required: true)]
    public TimeSpan ResponseTime;

    /// <summary>How long one payment keeps the plan, in active world time.</summary>
    [DataField]
    public TimeSpan Duration = TimeSpan.FromHours(24);

    /// <summary>
    /// Share of every autodoc bill the subscriber does not pay: at any autodoc, after an NPC crew evacuation and for
    /// a field treatment alike.
    /// </summary>
    [DataField]
    public float AutodocCoverage;

    /// <summary>Higher ranks are listed first in the dispatcher program.</summary>
    [DataField]
    public int Rank;
}

/// <summary>
/// How the city's Trauma Team answers a call when no Trauma Team player takes it: an NPC crew lands a decorative
/// AV near the patient, walks to them, stabilises them and flies them to a free clinic autodoc.
/// </summary>
[Prototype("ncTraumaResponse")]
public sealed partial class NCTraumaResponsePrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>With Trauma Team players on shift, the crew flies only after a call stayed open this long.</summary>
    [DataField]
    public TimeSpan TakeoverDelay = TimeSpan.FromSeconds(60);

    /// <summary>Share of the plan's (or the call's) response time the flight takes.</summary>
    [DataField]
    public float FlightShare = 0.4f;

    [DataField]
    public TimeSpan MinimumFlight = TimeSpan.FromSeconds(45);

    /// <summary>Flight time of a call with no response time of its own.</summary>
    [DataField]
    public TimeSpan DefaultFlight = TimeSpan.FromSeconds(180);

    /// <summary>How far from the patient the AV looks for open sky to land.</summary>
    [DataField]
    public int LandingRadius = 14;

    /// <summary>The AV never comes down closer to the patient than this.</summary>
    [DataField]
    public int LandingMinimum = 5;

    /// <summary>
    /// Where the city has no autodoc at all, the crew treats the patient on the spot at this autodoc's prices and
    /// treatment time.
    /// </summary>
    [DataField]
    public EntProtoId FieldPrices = "NCAutodoc";

    /// <summary>How often the crew says what it is doing while it works on the patient.</summary>
    [DataField]
    public TimeSpan WorkLineInterval = TimeSpan.FromSeconds(8);

    /// <summary>Played on the patient while the crew works.</summary>
    [DataField]
    public SoundSpecifier? WorkSound;

    /// <summary>The crew that steps out of the AV.</summary>
    [DataField(required: true)]
    public List<EntProtoId> Crew = new();

    [DataField(required: true)]
    public EntProtoId Dropship;

    /// <summary>After landing the crew has this long to reach the patient before it is brought to them.</summary>
    [DataField]
    public TimeSpan WalkTimeout = TimeSpan.FromSeconds(45);

    /// <summary>Time the crew spends stabilising the patient on the spot.</summary>
    [DataField]
    public TimeSpan StabiliseTime = TimeSpan.FromSeconds(12);

    /// <summary>Time from boarding to the AV leaving.</summary>
    [DataField]
    public TimeSpan DepartTime = TimeSpan.FromSeconds(3);

    /// <summary>A crew member this close to the patient has reached them.</summary>
    [DataField]
    public float ReachRange = 1.6f;

    /// <summary>Share of the autodoc bill a paid one-off call covers.</summary>
    [DataField]
    public float CallAutodocCoverage;
}
