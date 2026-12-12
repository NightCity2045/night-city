// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Globalization;
using System.Linq;
using System.Text.Json;
using Content.Server._NC.Persistence.RoundSnapshot;
using Content.Server.Administration;
using Content.Server.Database;
using Content.Server.Preferences.Managers;
using Content.Shared._NC.Identity;
using Content.Shared.Examine;
using Content.Shared.GameTicking;
using Content.Shared.IdentityManagement;
using Content.Shared.Mobs.Systems;
using Content.Shared.Popups;
using Content.Shared.Verbs;
using Robust.Shared.Asynchronous;
using Robust.Shared.Player;
using Robust.Shared.Utility;

namespace Content.Server._NC.Identity;

/// <summary>
/// Who knows whom. Every player character is a stranger to everyone else ("young man") until they introduce
/// themselves, and they may give any name, true or not, so the same person can go by different names with different
/// people. A known face is named the way the viewer was told; behind a mask the face says nothing and only the voice
/// gives a known person away when they speak. Unknown voices and faces are told apart by a number each listener gives
/// them in the order they first came across them this round.
/// </summary>
/// <remarks>
/// What a character knows is kept per character in the round snapshot, so introductions last from round to round.
/// A second introduction under another name does not overwrite the first: the viewer sees it when examining the
/// person and may choose to remember the new name.
/// </remarks>
public sealed partial class NCAcquaintanceSystem : EntitySystem
{
    private const string SectionType = "acquaintances";
    private const string OwnerType = "character";
    private const int FormatVersion = 1;
    private const int MaximumNameLength = 32;
    private const float IntroduceRange = 2.5f;
    private const float IntroduceAllRange = 5f;
    private const float FaceRange = 10f;

    [Dependency] private Content.Server._NC.Localization.NCRecipientCultureSystem _culture = default!;
    [Dependency] private Content.Server._NC.Hints.NCHintSystem _hints = default!;
    [Dependency] private IServerDbManager _database = default!;
    [Dependency] private IServerPreferencesManager _preferences = default!;
    [Dependency] private ITaskManager _tasks = default!;
    [Dependency] private NCRoundRestoreContextSystem _restore = default!;
    [Dependency] private QuickDialogSystem _dialogs = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private ExamineSystemShared _examine = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private IdentitySystem _identity = default!;

    /// <summary>What each character knows, for every character that entered this round.</summary>
    private readonly Dictionary<int, AcquaintanceBook> _books = new();

    /// <summary>The number a listener gave an unknown person, by (listener, subject) character.</summary>
    private readonly Dictionary<(int Listener, int Subject), int> _numbers = new();
    private readonly Dictionary<int, int> _nextNumber = new();

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<PlayerSpawnCompleteEvent>(OnPlayerSpawnComplete);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRoundRestart);
        SubscribeLocalEvent<NCRoundSnapshotCaptureEvent>(OnRoundSnapshotCapture);
        SubscribeLocalEvent<NCPlayerCharacterComponent, GetVerbsEvent<InteractionVerb>>(OnVerbs);
        SubscribeLocalEvent<NCPlayerCharacterComponent, ExaminedEvent>(OnExamined);
        SubscribeLocalEvent<NCPlayerCharacterComponent, ComponentShutdown>((_, _, _) => RefreshAll());
    }

    #region Characters and books

    private void OnPlayerSpawnComplete(PlayerSpawnCompleteEvent args)
    {
        if (!_preferences.TryGetSelectedNCCharacterId(args.Player.UserId, out var characterId) || !characterId.IsValid)
            return;

        var character = characterId.Value;
        var marker = EnsureComp<NCPlayerCharacterComponent>(args.Mob);
        marker.CharacterId = character;
        marker.Faceprint = Faceprint(character);
        Dirty(args.Mob, marker);
        EnsureComp<NCAcquaintancesComponent>(args.Mob);
        _identity.QueueIdentityUpdate(args.Mob);

        if (!_books.ContainsKey(character))
        {
            // Introductions made before the saved book arrives are kept on top of it.
            _books[character] = new AcquaintanceBook();
            LoadBook(character);
        }

        RefreshAll();
    }

    private async void LoadBook(int character)
    {
        if (_restore.Manifest is not { } manifest)
            return;

        AcquaintanceBook? saved = null;
        try
        {
            var sections = await _database.GetNCRoundSnapshotSectionsAsync(manifest.SnapshotId, SectionType,
                OwnerType, Key(character));
            if (sections is [{ ChunkIndex: 0, FormatVersion: FormatVersion } section])
                saved = JsonSerializer.Deserialize<AcquaintanceBook>(section.Payload);
        }
        catch (Exception exception)
        {
            Log.Error($"Could not load who character {character} knows: {exception}");
        }

        if (saved == null)
            return;

        _tasks.RunOnMainThread(() =>
        {
            if (!_books.TryGetValue(character, out var book))
                return;
            foreach (var (other, name) in saved.Known)
                book.Known.TryAdd(other, name);
            foreach (var (other, name) in saved.Pending)
            {
                if (!book.Known.TryGetValue(other, out var known) || known != name)
                    book.Pending.TryAdd(other, name);
            }
            RefreshAll();
        });
    }

    private void OnRoundRestart(RoundRestartCleanupEvent args)
    {
        _books.Clear();
        _numbers.Clear();
        _nextNumber.Clear();
    }

    private void OnRoundSnapshotCapture(NCRoundSnapshotCaptureEvent args)
    {
        // Only characters who entered this round are written; the others are carried forward as they were.
        foreach (var (character, book) in _books.OrderBy(pair => pair.Key))
        {
            args.TryAddSection(SectionType, OwnerType, Key(character), FormatVersion,
                book.Known.Count + book.Pending.Count, JsonSerializer.Serialize(book));
        }
    }

    private bool TryGetCharacter(EntityUid body, out int character)
    {
        character = 0;
        if (!TryComp<NCPlayerCharacterComponent>(body, out var marker) || marker.CharacterId <= 0)
            return false;
        character = marker.CharacterId;
        return true;
    }

    private AcquaintanceBook? BookOf(EntityUid body) =>
        TryGetCharacter(body, out var character) && _books.TryGetValue(character, out var book) ? book : null;

    /// <summary>Rebuilds what every character sees everyone around as.</summary>
    private void RefreshAll()
    {
        var bodies = new List<(EntityUid Body, int Character)>();
        var query = EntityQueryEnumerator<NCPlayerCharacterComponent>();
        while (query.MoveNext(out var uid, out var marker))
        {
            if (!TerminatingOrDeleted(uid) && marker.CharacterId > 0)
                bodies.Add((uid, marker.CharacterId));
        }

        foreach (var (viewer, character) in bodies)
        {
            if (!TryComp<NCAcquaintancesComponent>(viewer, out var known) ||
                !_books.TryGetValue(character, out var book))
                continue;

            var names = new Dictionary<NetEntity, string>();
            foreach (var (subject, subjectCharacter) in bodies)
            {
                if (subject != viewer && book.Known.TryGetValue(subjectCharacter, out var name))
                    names[GetNetEntity(subject)] = name;
            }

            if (names.Count == known.Names.Count && names.All(pair =>
                    known.Names.TryGetValue(pair.Key, out var old) && old == pair.Value))
                continue;

            known.Names = names;
            Dirty(viewer, known);
        }
    }

    #endregion

    #region Introductions

    private void OnVerbs(Entity<NCPlayerCharacterComponent> ent, ref GetVerbsEvent<InteractionVerb> args)
    {
        if (!args.CanInteract || !TryGetCharacter(args.User, out _) || !TryComp<ActorComponent>(args.User, out var actor))
            return;

        var user = args.User;
        var session = actor.PlayerSession;
        if (args.Target == user)
        {
            args.Verbs.Add(new InteractionVerb
            {
                Text = Loc.GetString("nc-identity-introduce-all-verb"),
                Icon = new SpriteSpecifier.Texture(new ResPath("/Textures/Interface/VerbIcons/information.svg.192dpi.png")),
                Act = () => AskName(session, user, null),
            });
            return;
        }

        if (!args.CanAccess)
            return;

        var target = args.Target;
        args.Verbs.Add(new InteractionVerb
        {
            Text = Loc.GetString("nc-identity-introduce-verb"),
            Icon = new SpriteSpecifier.Texture(new ResPath("/Textures/Interface/VerbIcons/information.svg.192dpi.png")),
            Act = () => AskName(session, user, target),
        });

        if (BookOf(user) is { } book && TryGetCharacter(target, out var subject) &&
            book.Pending.TryGetValue(subject, out var pending))
        {
            args.Verbs.Add(new InteractionVerb
            {
                Text = Loc.GetString("nc-identity-accept-verb", ("name", pending)),
                Act = () => TryAcceptName(user, target),
            });
        }
    }

    private void AskName(ICommonSession session, EntityUid user, EntityUid? target)
    {
        // A short prompt: the dialog puts the prompt and the field in one row, a long prompt leaves the field tiny.
        var realName = MetaData(user).EntityName;
        using var culture = _culture.Use(session);
        _dialogs.OpenDialog<string>(session,
            Loc.GetString("nc-identity-introduce-dialog-title", ("name", realName)),
            Loc.GetString("nc-identity-introduce-prompt"),
            name =>
            {
                if (target is { } single)
                    TryIntroduce(user, [single], name);
                else
                    TryIntroduce(user, FindAudience(user), name);
            });
    }

    /// <summary>Everyone around who can see or hear the user well enough to catch a name.</summary>
    private List<EntityUid> FindAudience(EntityUid user)
    {
        var audience = new List<EntityUid>();
        foreach (var other in _lookup.GetEntitiesInRange<NCPlayerCharacterComponent>(Transform(user).Coordinates,
                     IntroduceAllRange))
        {
            if (other.Owner != user && _examine.InRangeUnOccluded(user, other.Owner, IntroduceAllRange))
                audience.Add(other.Owner);
        }
        return audience;
    }

    /// <summary>Whether a name can be given to the listener: both are characters, close, awake and in sight.</summary>
    public bool CanIntroduce(EntityUid user, EntityUid listener, float range)
    {
        return user != listener && TryGetCharacter(user, out _) && BookOf(listener) != null &&
               !_mobState.IsIncapacitated(listener) && !_mobState.IsIncapacitated(user) &&
               _examine.InRangeUnOccluded(user, listener, range);
    }

    /// <summary>
    /// Gives a name, true or not, to the listeners. A listener who already knows the user by another name keeps it
    /// and is told the new one; they can choose to remember it when examining the user.
    /// </summary>
    public bool TryIntroduce(EntityUid user, IReadOnlyList<EntityUid> listeners, string name)
    {
        name = FormattedMessage.RemoveMarkupPermissive(name).Trim();
        if (name.Length == 0 || name.Length > MaximumNameLength)
        {
            _popup.PopupEntity(() => Loc.GetString("nc-identity-introduce-invalid", ("max", MaximumNameLength)), user, user);
            return false;
        }

        if (!TryGetCharacter(user, out var character))
            return false;

        var range = listeners.Count == 1 ? IntroduceRange : IntroduceAllRange;
        var told = 0;
        foreach (var listener in listeners)
        {
            if (!CanIntroduce(user, listener, range) || BookOf(listener) is not { } book)
                continue;

            told++;
            var stranger = Content.Shared.IdentityManagement.Identity.Name(user, EntityManager, listener);
            if (!book.Known.TryGetValue(character, out var old))
            {
                book.Known[character] = name;
                book.Pending.Remove(character);
                _popup.PopupEntity(() => Loc.GetString("nc-identity-introduced-to-you", ("who", stranger), ("name", name)),
                    user, listener);
            }
            else if (old != name)
            {
                book.Pending[character] = name;
                _popup.PopupEntity(() => Loc.GetString("nc-identity-renamed-to-you", ("old", old), ("name", name)),
                    user, listener);
            }
        }

        if (told == 0)
        {
            _popup.PopupEntity(() => Loc.GetString("nc-identity-introduce-nobody"), user, user);
            return false;
        }

        _popup.PopupEntity(() => Loc.GetString("nc-identity-introduced", ("name", name)), user, user);
        RefreshAll();
        return true;
    }

    /// <summary>Remembers the name the subject gave last instead of the one the viewer knew them by.</summary>
    public bool TryAcceptName(EntityUid viewer, EntityUid subject)
    {
        if (BookOf(viewer) is not { } book || !TryGetCharacter(subject, out var character) ||
            !book.Pending.Remove(character, out var name))
            return false;

        book.Known[character] = name;
        _popup.PopupEntity(() => Loc.GetString("nc-identity-accepted", ("name", name)), subject, viewer);
        RefreshAll();
        return true;
    }

    private void OnExamined(Entity<NCPlayerCharacterComponent> ent, ref ExaminedEvent args)
    {
        // NC: the first stranger a player looks at gets the hint about introductions.
        if (args.Examiner != ent.Owner && HasComp<NCPlayerCharacterComponent>(args.Examiner))
            _hints.TryShow(args.Examiner, "NCHintStranger");

        if (BookOf(args.Examiner) is not { } book || ent.Comp.CharacterId <= 0)
            return;

        if (book.Pending.TryGetValue(ent.Comp.CharacterId, out var pending))
            args.PushMarkup(Loc.GetString("nc-identity-examine-pending", ("name", FormattedMessage.EscapeText(pending))));
    }

    #endregion

    #region Names in chat

    /// <summary>
    /// How a listener hears or sees a player character in chat: by the name they were told when they can see the
    /// face or, for speech, hear the voice; else as a numbered stranger ("young man (2)", "male voice (1)").
    /// Null when nothing changes: the subject is not a character, the listener is not one (ghosts keep true names),
    /// or the listener is the subject.
    /// </summary>
    /// <param name="voice">Whether the subject is heard (speech, radio) rather than only seen (emotes).</param>
    /// <param name="faceInSight">Whether the listener could see the subject's face from where they are.</param>
    public string? ChatName(EntityUid subject, EntityUid listener, bool voice, bool faceInSight)
    {
        if (subject == listener || !TryGetCharacter(subject, out var subjectCharacter) ||
            !TryGetCharacter(listener, out var listenerCharacter) ||
            !_books.TryGetValue(listenerCharacter, out var book))
        {
            return null;
        }

        book.Known.TryGetValue(subjectCharacter, out var known);
        var faceSeen = faceInSight && !NCIdentityNames.FaceHidden(subject, EntityManager);
        if (faceSeen)
        {
            var card = NCIdentityNames.CardName(subject, EntityManager);
            return known != null
                ? NCIdentityNames.WithCard(known, card)
                : NCIdentityNames.WithCard(Numbered(NCIdentityNames.Descriptor(subject, EntityManager),
                    listenerCharacter, subjectCharacter), card);
        }

        if (voice)
        {
            return known ?? Numbered(NCIdentityNames.VoiceDescriptor(subject, EntityManager), listenerCharacter,
                subjectCharacter);
        }

        return Numbered(NCIdentityNames.Descriptor(subject, EntityManager), listenerCharacter, subjectCharacter);
    }

    /// <summary>
    /// The radio message a listener reads: the speaker's true voice named the way this listener knows it, else as a
    /// numbered voice.
    /// </summary>
    public string RadioWrapped(Content.Server.Radio.RadioReceiveEvent args, EntityUid listener)
    {
        using var culture = _culture.Use(listener);
        var wrapped = args.ChatMsg.Message.WrappedMessage;
        var heard = args.SpeakerName is { Length: > 0 }
            ? ChatName(args.MessageSource, listener, voice: true, faceInSight: false)
            : null;
        if (args.NCWrap != null && (heard != null || !_culture.InServerCulture))
            return args.NCWrap(heard != null ? FormattedMessage.EscapeText(heard) : null);

        if (args.SpeakerName is not { Length: > 0 } original || heard == null)
            return wrapped;

        var at = wrapped.IndexOf(original, StringComparison.Ordinal);
        return at < 0
            ? wrapped
            : wrapped[..at] + FormattedMessage.EscapeText(heard) + wrapped[(at + original.Length)..];
    }

    /// <summary>Whether the listener has the subject's face in sight.</summary>
    public bool FaceInSight(EntityUid subject, EntityUid listener) =>
        _examine.InRangeUnOccluded(listener, subject, FaceRange);

    private string Numbered(string description, int listener, int subject)
    {
        if (!_numbers.TryGetValue((listener, subject), out var number))
        {
            number = _nextNumber.GetValueOrDefault(listener) + 1;
            _nextNumber[listener] = number;
            _numbers[(listener, subject)] = number;
        }

        return Loc.GetString("nc-identity-numbered", ("name", description), ("number", number));
    }

    #endregion

    private static string Key(int character) => character.ToString(CultureInfo.InvariantCulture);

    /// <summary>The face code of a character: the same in every round, unique to the character.</summary>
    public static string Faceprint(int character)
    {
        var hash = System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes($"nc-face:{character.ToString(CultureInfo.InvariantCulture)}"));
        var hex = Convert.ToHexString(hash);
        return $"FC-{hex[..4]}-{hex[4..8]}";
    }

    /// <summary>Names a character was told, by the other character's id, and later names not yet accepted.</summary>
    private sealed class AcquaintanceBook
    {
        public Dictionary<int, string> Known { get; set; } = new();
        public Dictionary<int, string> Pending { get; set; } = new();
    }
}
