// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Server._NC.Dispatch;
using Content.Server.Radio;
using Content.Server.Radio.EntitySystems;
using Content.Shared.Popups;
using Content.Shared.Radio;
using Robust.Shared.Prototypes;

namespace Content.Server._NC.Radio;

/// <summary>Marks the short-lived speaker the city's dispatchers and News54 FM talk through.</summary>
[RegisterComponent]
public sealed partial class NCRadioBroadcasterComponent : Component;

/// <summary>
/// Night City radio on top of the upstream radio: the dispatchers read out new incidents and rising wanted levels on
/// their service's band, News54 FM only receives (the newsroom reads its bulletins there), corporate bands go silent
/// for keys on an old cipher (<see cref="NCRadioSystem"/> ciphers part) and PDAs carry private lines.
/// </summary>
public sealed partial class NCRadioSystem : EntitySystem
{
    public static readonly ProtoId<RadioChannelPrototype> NewsFm = "NCNewsFM";
    public static readonly ProtoId<RadioChannelPrototype> PoliceBand = "NCPD";
    public static readonly ProtoId<RadioChannelPrototype> PrivateLine = "NCPrivateLine";

    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private RadioSystem _radio = default!;
    [Dependency] private Content.Server._NC.Hints.NCHintSystem _hints = default!;
    [Dependency] private MetaDataSystem _meta = default!;
    [Dependency] private SharedPopupSystem _popup = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<RadioSendAttemptEvent>(OnSendAttempt);
        SubscribeLocalEvent<RadioReceiveAttemptEvent>(OnReceiveAttempt);
        SubscribeLocalEvent<NCDispatchIncidentAnnouncedEvent>(OnIncidentAnnounced);
        InitializeCiphers();
        InitializePrivateLines();
    }

    private void OnSendAttempt(ref RadioSendAttemptEvent args)
    {
        if (args.Cancelled)
            return;

        // News54 FM is a broadcast: nobody but the newsroom's transmitter speaks on it.
        if (args.Channel.ID == NewsFm && !HasComp<NCRadioBroadcasterComponent>(args.RadioSource))
        {
            args.Cancelled = true;
            var holder = Transform(args.RadioSource).ParentUid;
            if (holder.IsValid())
                _popup.PopupEntity(() => Loc.GetString("nc-radio-news-fm-receive-only"), holder, holder);
            return;
        }

        if (!HasCurrentCipher(args.RadioSource, args.Channel.ID))
            args.Cancelled = true;
    }

    private void OnReceiveAttempt(ref RadioReceiveAttemptEvent args)
    {
        if (args.Cancelled)
            return;

        if (args.Channel.ID == PrivateLine && !SameLine(args.RadioSource, args.RadioReceiver) ||
            !HasCurrentCipher(args.RadioReceiver, args.Channel.ID))
        {
            args.Cancelled = true;
        }
    }

    #region Dispatchers

    /// <summary>
    /// Says a line on a band in the name of <paramref name="speaker"/>, as the city's dispatchers and News54 FM do:
    /// everyone listening on the band hears it, wherever they are. Both are built again in each listener's language.
    /// </summary>
    public void Broadcast(ProtoId<RadioChannelPrototype> channel, Func<string> speaker, Func<string> message)
    {
        var text = message();
        if (!_prototypes.TryIndex(channel, out var band) || string.IsNullOrWhiteSpace(text))
            return;

        var voice = Spawn(null, Robust.Shared.Map.MapCoordinates.Nullspace);
        _meta.SetEntityName(voice, speaker());
        EnsureComp<NCRadioBroadcasterComponent>(voice);
        _radio.SendRadioMessage(voice, text, band, voice, localizedMessage: message, localizedSpeaker: speaker);
        QueueDel(voice);
    }

    private void OnIncidentAnnounced(ref NCDispatchIncidentAnnouncedEvent args)
    {
        var incident = args.Incident;
        if (!_prototypes.TryIndex(incident.Service, out var service) || service.RadioChannel is not { } channel)
            return;

        Broadcast(channel, () => Loc.GetString("nc-radio-dispatcher", ("service", Loc.GetString(service.Name))),
            () => Loc.GetString("nc-radio-dispatch-incident",
                ("id", incident.Id),
                ("location", incident.LocationText),
                ("message", incident.Message)));
    }

    #endregion
}
