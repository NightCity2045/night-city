// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Content.Server._NC.Localization;
using Content.Shared.Popups;
using Robust.Shared.Map;
using Robust.Shared.Player;

namespace Content.Server.Popups;

// NC: popups built in each recipient's language: once per language among the recipients.
public sealed partial class PopupSystem
{
    [Dependency] private NCRecipientCultureSystem _ncCulture = default!;

    public override void PopupEntity(Func<string> message, EntityUid uid, PopupType type = PopupType.Small)
    {
        var filter = Filter.Empty().AddPlayersByPvs(uid, entityManager: EntityManager, playerMan: _player, cfgMan: _cfg);
        PopupEntity(message, uid, filter, false, type);
    }

    public override void PopupEntity(Func<string> message, EntityUid uid, EntityUid? recipient, PopupType type = PopupType.Small)
    {
        if (TryComp(recipient, out ActorComponent? actor))
            PopupEntity(message, uid, actor.PlayerSession, type);
    }

    public override void PopupEntity(Func<string> message, EntityUid uid, ICommonSession recipient, PopupType type = PopupType.Small)
    {
        using var culture = _ncCulture.Use(recipient);
        PopupEntity(message(), uid, recipient, type);
    }

    public override void PopupEntity(Func<string> message, EntityUid uid, Filter filter, bool recordReplay, PopupType type = PopupType.Small)
    {
        var first = true;
        foreach (var (language, sessions) in _ncCulture.GroupByCulture(filter.Recipients))
        {
            using var culture = _ncCulture.Use(language);
            PopupEntity(message(), uid, Filter.Empty().AddPlayers(sessions), recordReplay && first, type);
            first = false;
        }
    }

    public override void PopupCoordinates(Func<string> message, EntityCoordinates coordinates, PopupType type = PopupType.Small)
    {
        var mapPos = _transform.ToMapCoordinates(coordinates);
        var filter = Filter.Empty().AddPlayersByPvs(mapPos, entManager: EntityManager, playerMan: _player, cfgMan: _cfg);
        foreach (var (language, sessions) in _ncCulture.GroupByCulture(filter.Recipients))
        {
            using var culture = _ncCulture.Use(language);
            PopupCoordinates(message(), coordinates, Filter.Empty().AddPlayers(sessions), false, type);
        }
    }

    public override void PopupCoordinates(Func<string> message, EntityCoordinates coordinates, EntityUid? recipient, PopupType type = PopupType.Small)
    {
        if (!TryComp(recipient, out ActorComponent? actor))
            return;

        using var culture = _ncCulture.Use(actor.PlayerSession);
        PopupCoordinates(message(), coordinates, actor.PlayerSession, type);
    }

    public override void PopupCursor(Func<string> message, EntityUid? recipient, PopupType type = PopupType.Small)
    {
        if (!TryComp(recipient, out ActorComponent? actor))
            return;

        using var culture = _ncCulture.Use(actor.PlayerSession);
        PopupCursor(message(), actor.PlayerSession, type);
    }
}
