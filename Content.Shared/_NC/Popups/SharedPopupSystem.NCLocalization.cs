// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using Robust.Shared.Map;
using Robust.Shared.Player;

namespace Content.Shared.Popups;

// NC: popups whose text is built by a delegate, so the server can build it in each recipient's language. The client
// shows the text built in its own language.
public abstract partial class SharedPopupSystem
{
    public virtual void PopupEntity(Func<string> message, EntityUid uid, PopupType type = PopupType.Small) =>
        PopupEntity(message(), uid, type);

    public virtual void PopupEntity(Func<string> message, EntityUid uid, EntityUid? recipient, PopupType type = PopupType.Small) =>
        PopupEntity(message(), uid, recipient, type);

    public virtual void PopupEntity(Func<string> message, EntityUid uid, ICommonSession recipient, PopupType type = PopupType.Small) =>
        PopupEntity(message(), uid, recipient, type);

    public virtual void PopupEntity(Func<string> message, EntityUid uid, Filter filter, bool recordReplay, PopupType type = PopupType.Small) =>
        PopupEntity(message(), uid, filter, recordReplay, type);

    public virtual void PopupCoordinates(Func<string> message, EntityCoordinates coordinates, PopupType type = PopupType.Small) =>
        PopupCoordinates(message(), coordinates, type);

    public virtual void PopupCoordinates(Func<string> message, EntityCoordinates coordinates, EntityUid? recipient, PopupType type = PopupType.Small) =>
        PopupCoordinates(message(), coordinates, recipient, type);

    public virtual void PopupCursor(Func<string> message, EntityUid? recipient, PopupType type = PopupType.Small) =>
        PopupCursor(message(), recipient, type);
}
