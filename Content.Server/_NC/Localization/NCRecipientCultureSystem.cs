// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using System.Collections;
using System.Globalization;
using System.Reflection;
using Content.Shared.CCVar;
using Content.Shared.Localizations;
using Robust.Shared.Configuration;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Server._NC.Localization;

/// <summary>
/// The server localizes in one culture, but players pick their own language. Text built for one player (a verb list,
/// an examine reply, a popup or chat line) is built inside <see cref="Use(ICommonSession?)"/>, which switches the
/// localization manager to that player's culture until the scope is disposed. Text for many players is built once per
/// culture among them (<see cref="GroupByCulture"/>).
/// </summary>
/// <remarks>
/// The engine caches entity names and descriptions in one cache that is not keyed by culture, so each culture gets its
/// own cache, swapped in with the culture. Runs on the main thread only.
/// </remarks>
public sealed partial class NCRecipientCultureSystem : EntitySystem
{
    [Dependency] private ILocalizationManager _loc = default!;
    [Dependency] private INetConfigurationManager _netConfig = default!;

    private readonly Dictionary<string, CultureInfo> _cultures = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<CultureInfo, object> _entityCaches = new();
    private FieldInfo? _entityCacheField;
    private CultureInfo _serverCulture = CultureInfo.InvariantCulture;

    public override void Initialize()
    {
        base.Initialize();

        _serverCulture = _loc.DefaultCulture ?? CultureInfo.GetCultureInfo(ContentLocalizationManager.DefaultCultureName);
        for (var type = _loc.GetType(); type != null && _entityCacheField == null; type = type.BaseType)
            _entityCacheField = type.GetField("_entityCache", BindingFlags.Instance | BindingFlags.NonPublic);

        if (_entityCacheField == null || !typeof(IDictionary).IsAssignableFrom(_entityCacheField.FieldType))
        {
            _entityCacheField = null;
            Log.Warning("Entity localization cache not found; entity names keep the server language per recipient.");
        }

        SubscribeLocalEvent<PrototypesReloadedEventArgs>(OnPrototypesReloaded);
    }

    private void OnPrototypesReloaded(PrototypesReloadedEventArgs args)
    {
        if (!args.WasModified<EntityPrototype>())
            return;

        foreach (var cache in _entityCaches.Values)
            ((IDictionary) cache).Clear();
    }

    /// <summary>The culture the server localizes in outside any scope.</summary>
    public CultureInfo ServerCulture => _serverCulture;

    /// <summary>Whether text is being built in the server's own culture right now.</summary>
    public bool InServerCulture => _loc.DefaultCulture?.Name == _serverCulture.Name;

    /// <summary>The culture the player's client is set to, else the server's.</summary>
    public CultureInfo CultureOf(ICommonSession? session)
    {
        if (session?.Channel is not { } channel)
            return _serverCulture;

        return CultureOf(channel);
    }

    public CultureInfo CultureOf(INetChannel channel)
    {
        string name;
        try
        {
            name = _netConfig.GetClientCVar(channel, CCVars.NCClientCulture);
        }
        catch (Exception)
        {
            return _serverCulture;
        }

        if (_cultures.TryGetValue(name, out var cached))
            return cached;

        var culture = _serverCulture;
        if (ContentLocalizationManager.ValidateCultureName(name) is { } valid)
        {
            var candidate = CultureInfo.GetCultureInfo(valid);
            if (_loc.HasCulture(candidate))
                culture = candidate;
        }

        _cultures[name] = culture;
        return culture;
    }

    /// <summary>The culture of the player controlling the entity, else the server's.</summary>
    public CultureInfo CultureOf(EntityUid? recipient) =>
        TryComp(recipient, out ActorComponent? actor) ? CultureOf(actor.PlayerSession) : _serverCulture;

    /// <summary>Localizes in the player's language until the scope is disposed.</summary>
    public Scope Use(ICommonSession? session) => Use(CultureOf(session));

    /// <summary>Localizes in the language of the player controlling the entity until the scope is disposed.</summary>
    public Scope Use(EntityUid? recipient) => Use(CultureOf(recipient));

    /// <summary>Localizes in the culture until the scope is disposed.</summary>
    public Scope Use(CultureInfo culture)
    {
        var previous = _loc.DefaultCulture;
        if (previous == null || previous.Name == culture.Name || !_loc.HasCulture(culture))
            return default;

        Switch(previous, culture);
        return new Scope(this, previous);
    }

    /// <summary>Text built for the player in their language.</summary>
    public string For(ICommonSession? session, Func<string> render)
    {
        using var _ = Use(session);
        return render();
    }

    /// <summary>Text built in the language of the player controlling the entity.</summary>
    public string For(EntityUid? recipient, Func<string> render)
    {
        using var _ = Use(recipient);
        return render();
    }

    /// <summary>Splits players by the culture text has to be built in for them.</summary>
    public Dictionary<CultureInfo, List<ICommonSession>> GroupByCulture(IEnumerable<ICommonSession> sessions)
    {
        var groups = new Dictionary<CultureInfo, List<ICommonSession>>();
        foreach (var session in sessions)
        {
            var culture = CultureOf(session);
            if (!groups.TryGetValue(culture, out var list))
                groups[culture] = list = new List<ICommonSession>();
            list.Add(session);
        }

        return groups;
    }

    private void Switch(CultureInfo from, CultureInfo to)
    {
        if (_entityCacheField != null)
        {
            var current = _entityCacheField.GetValue(_loc);
            if (current != null)
                _entityCaches[from] = current;

            if (!_entityCaches.TryGetValue(to, out var next))
            {
                next = Activator.CreateInstance(_entityCacheField.FieldType)!;
                _entityCaches[to] = next;
            }

            _entityCacheField.SetValue(_loc, next);
        }

        _loc.DefaultCulture = to;
    }

    /// <summary>Restores the culture that was in use before <see cref="Use(CultureInfo)"/>.</summary>
    public readonly struct Scope : IDisposable
    {
        private readonly NCRecipientCultureSystem? _system;
        private readonly CultureInfo? _previous;

        internal Scope(NCRecipientCultureSystem system, CultureInfo previous)
        {
            _system = system;
            _previous = previous;
        }

        public void Dispose()
        {
            if (_system == null || _previous == null || _system._loc.DefaultCulture is not { } current)
                return;

            _system.Switch(current, _previous);
        }
    }
}
