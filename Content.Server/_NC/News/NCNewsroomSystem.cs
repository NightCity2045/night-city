// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Linq;
using Content.Server._NC.Bank;
using Content.Server.Administration.Logs;
using Content.Server.Chat.Managers;
using Content.Shared.Access.Systems;
using Content.Shared.Chat;
using Content.Shared.Database;
using Robust.Server.Audio;
using Robust.Shared.Audio;
using Robust.Shared.Player;
using Robust.Shared.Utility;
using System.Numerics;
using Content.Server._NC.Combat.Damage;
using Content.Server._NC.Police.Npc;
using Content.Server._NC.Radio;
using Content.Server.Examine;
using Content.Shared._NC.Combat.Bosses;
using Content.Shared._NC.Identity;
using Content.Shared._NC.News;
using Content.Shared.Atmos.Components;
using Content.Shared.GameTicking;
using Content.Shared.Humanoid;
using Content.Shared.Interaction;
using Content.Shared.Mind;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.NPC.Components;
using Content.Shared.NPC.Systems;
using Content.Shared.Popups;
using Content.Shared.Roles;
using Content.Shared.Roles.Jobs;
using Robust.Server.GameObjects;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._NC.News;

/// <summary>
/// The News54 newsroom. The server notes who and what is in every press photograph the moment it is taken (only
/// what the photographer can actually see), so the picture itself is never trusted. A photograph used on the newsroom
/// terminal is filed and judged in the manner of The Headliners: points for every subject worth a story (bodies,
/// people down, a fight in progress, police, Trauma Team, fire, bosses, wanted people, gangs), more for a well
/// centred main subject and a crowd, less for old news, a stale shot or a story someone already filed. Filed
/// photographs wait for the next issue.
/// </summary>
public sealed partial class NCNewsroomSystem : EntitySystem
{
    [Dependency] private Content.Server._NC.Localization.NCRecipientCultureSystem _culture = default!;
    [Dependency] private Robust.Server.Player.IPlayerManager _players = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private ExamineSystem _examine = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private NpcFactionSystem _factions = default!;
    [Dependency] private SharedMindSystem _minds = default!;
    [Dependency] private SharedJobSystem _jobs = default!;
    [Dependency] private NCPoliceNpcSystem _police = default!;
    [Dependency] private NCPhotoSystem _photos = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private UserInterfaceSystem _ui = default!;
    [Dependency] private Content.Shared.Access.Systems.AccessReaderSystem _accessReader = default!;
    [Dependency] private IChatManager _chat = default!;
    [Dependency] private IAdminLogManager _adminLog = default!;
    [Dependency] private AudioSystem _audio = default!;
    [Dependency] private NCBankSystem _bank = default!;
    [Dependency] private SharedIdCardSystem _idCards = default!;
    [Dependency] private Content.Server._NC.Radio.NCRadioSystem _radio = default!;

    /// <summary>What the server saw in a photograph when it was taken.</summary>
    private sealed class Shot
    {
        public EntityUid? Main;

        /// <summary>Every subject worth a story in the frame, with what it alone scored.</summary>
        public readonly Dictionary<EntityUid, int> Subjects = new();
        public int Points;
        public readonly List<NCNewsScoreLine> Lines = new();
    }

    /// <summary>A photograph filed at the newsroom.</summary>
    public sealed record FiledPhoto(int PhotoId, int Points, int Value, string Grade, List<NCNewsScoreLine> Lines);

    private readonly Dictionary<int, Shot> _shots = new();
    private readonly Dictionary<int, List<FiledPhoto>> _filed = new();
    private readonly HashSet<EntityUid> _covered = new();
    private readonly Dictionary<EntityUid, TimeSpan> _lastHit = new();
    private readonly Dictionary<EntityUid, TimeSpan> _downSince = new();
    private readonly Dictionary<int, TimeSpan> _nextStory = new();
    private readonly Dictionary<int, NCNewsArticleEvent> _articles = new();
    private int _nextArticle = 1;

    /// <summary>The bulletin's text in chat; its own markup colours the masthead.</summary>
    private static readonly Color BulletinColor = Color.FromHex("#D8D8D8");

    public NCNewsGradingPrototype Grading => _prototypes.Index<NCNewsGradingPrototype>(NCNewsGradingPrototype.DefaultId);

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<NCPhotoTakenEvent>(OnPhotoTaken);
        SubscribeLocalEvent<HumanoidProfileComponent, NCCombatImpactConfirmedEvent>(OnImpact);
        SubscribeLocalEvent<MobStateChangedEvent>(OnMobStateChanged);
        SubscribeLocalEvent<NCNewsroomTerminalComponent, InteractUsingEvent>(OnTerminalUsing);
        SubscribeLocalEvent<NCNewsroomTerminalComponent, BoundUIOpenedEvent>((ent, ref _) => UpdateUi(ent));
        SubscribeLocalEvent<NCNewsroomTerminalComponent, NCNewsroomDiscardMessage>(OnDiscard);
        SubscribeLocalEvent<NCNewsroomTerminalComponent, NCNewsroomPublishMessage>(OnPublish);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(_ =>
        {
            _shots.Clear();
            _filed.Clear();
            _covered.Clear();
            _lastHit.Clear();
            _downSince.Clear();
            _nextStory.Clear();
            _articles.Clear();
        });
        SubscribeNetworkEvent<NCNewsArticleRequestEvent>(OnArticleRequest);
        InitializeDiscord();
    }

    #region Events in the city

    private void OnImpact(Entity<HumanoidProfileComponent> ent, ref NCCombatImpactConfirmedEvent args)
    {
        _lastHit[ent] = _timing.CurTime;
    }

    private void OnMobStateChanged(MobStateChangedEvent args)
    {
        if (args.NewMobState == MobState.Alive)
            _downSince.Remove(args.Target);
        else if (args.OldMobState == MobState.Alive || !_downSince.ContainsKey(args.Target))
            _downSince[args.Target] = _timing.CurTime;
    }

    #endregion

    #region Judging the frame

    private void OnPhotoTaken(ref NCPhotoTakenEvent args)
    {
        _shots[args.Record.Id] = Judge(args.Record);
    }

    private Shot Judge(NCPhotoSystem.PhotoRecord record)
    {
        var grading = Grading;
        var shot = new Shot();
        var now = record.Taken;
        var center = record.Center.Position;
        var box = Box2.CenteredAround(center, record.Frame);
        var sight = (record.Frame.Length() / 2f) + 12f;
        var tally = new Dictionary<string, (int Count, int Points)>();
        var best = 0;
        var bestDistance = 0f;
        var subjects = 0;
        var gang = 0;

        void Add(string reason, int points)
        {
            var line = tally.GetValueOrDefault(reason);
            tally[reason] = (line.Count + 1, line.Points + points);
        }

        foreach (var uid in _lookup.GetEntitiesIntersecting(record.Center.MapId, box))
        {
            if (uid == record.PhotographerBody || TerminatingOrDeleted(uid) ||
                Exists(record.PhotographerBody) && !_examine.InRangeUnOccluded(record.PhotographerBody, uid, sight))
            {
                continue;
            }

            var points = 0;
            if (TryComp<FlammableComponent>(uid, out var flammable) && flammable.OnFire)
            {
                points += grading.Fire;
                Add("fire", grading.Fire);
            }

            if (HasComp<MobStateComponent>(uid))
            {
                var old = _downSince.TryGetValue(uid, out var since) && now - since > grading.OldNews;
                if (_mobState.IsDead(uid))
                {
                    var corpse = old ? grading.Corpse / 2 : grading.Corpse;
                    points += corpse;
                    Add(old ? "corpse-old" : "corpse", corpse);
                }
                else if (_mobState.IsIncapacitated(uid))
                {
                    var downed = old ? grading.Downed / 2 : grading.Downed;
                    points += downed;
                    Add(old ? "downed-old" : "downed", downed);
                }

                if (_lastHit.TryGetValue(uid, out var hit) && now - hit <= grading.ActionWindow)
                {
                    points += grading.Action;
                    Add("action", grading.Action);
                }

                if (HasComp<NCBossComponent>(uid))
                {
                    points += grading.Boss;
                    Add("boss", grading.Boss);
                }

                if (IsIn(uid, grading.PoliceFactions, grading.PoliceDepartments))
                {
                    points += grading.Police;
                    Add("police", grading.Police);
                }

                if (IsIn(uid, grading.TraumaFactions, grading.TraumaDepartments))
                {
                    points += grading.Trauma;
                    Add("trauma", grading.Trauma);
                }

                if (HasComp<NCPlayerCharacterComponent>(uid) && _police.GetLevel(uid) is > 0 and var level)
                {
                    points += level * grading.WantedPerLevel;
                    Add("wanted", level * grading.WantedPerLevel);
                }

                if (grading.GangFactions.Count > 0 && _factions.IsMemberOfAny(uid, grading.GangFactions))
                {
                    gang++;
                    points += grading.Gang;
                    Add("gang", grading.Gang);
                }
            }

            if (points <= 0)
                continue;

            subjects++;
            shot.Subjects[uid] = points;
            var distance = (_lookup.GetWorldAABB(uid).Center - center).Length();
            if (points > best || points == best && distance < bestDistance)
            {
                best = points;
                bestDistance = distance;
                shot.Main = uid;
            }
        }

        foreach (var (reason, line) in tally.OrderByDescending(pair => pair.Value.Points))
            shot.Lines.Add(new NCNewsScoreLine(reason, line.Count, line.Points));

        if (shot.Main != null)
        {
            // The main subject in the middle of the frame makes the picture.
            var reach = Math.Min(record.Frame.X, record.Frame.Y) / 2f;
            var framing = (int) Math.Round(best * grading.CenterBonus * (1f - Math.Clamp(bestDistance / reach, 0f, 1f)));
            if (framing > 0)
                shot.Lines.Add(new NCNewsScoreLine("framing", 1, framing));
        }

        var crowd = Math.Min(grading.MaximumCrowdBonus, Math.Max(0, subjects - 1) * grading.ExtraSubject);
        if (crowd > 0)
            shot.Lines.Add(new NCNewsScoreLine("crowd", subjects, crowd));
        if (gang >= grading.CrowdSize)
            shot.Lines.Add(new NCNewsScoreLine("gang-crowd", gang, grading.GangCrowd));

        shot.Points = shot.Lines.Sum(line => line.Points);
        return shot;
    }

    /// <summary>A member of one of the NPC factions, or a player working for one of the departments.</summary>
    private bool IsIn(EntityUid uid, List<ProtoId<Content.Shared.NPC.Prototypes.NpcFactionPrototype>> factions,
        List<ProtoId<DepartmentPrototype>> departments)
    {
        if (factions.Count > 0 && HasComp<NpcFactionMemberComponent>(uid) && _factions.IsMemberOfAny(uid, factions))
            return true;

        if (departments.Count == 0 || !_minds.TryGetMind(uid, out var mindId, out _) ||
            !_jobs.MindTryGetJobId(mindId, out var job) || job is not { } jobId)
        {
            return false;
        }

        foreach (var department in departments)
        {
            if (_prototypes.TryIndex(department, out var prototype) && prototype.Roles.Contains(jobId))
                return true;
        }

        return false;
    }

    #endregion

    #region Filing

    private void OnTerminalUsing(Entity<NCNewsroomTerminalComponent> terminal, ref InteractUsingEvent args)
    {
        if (args.Handled || !TryComp<NCPhotoComponent>(args.Used, out var photo))
            return;

        args.Handled = true;
        TryFile(terminal, args.User, (args.Used, photo));
    }

    /// <summary>Files a photograph under the user's name: it is judged, kept for the next issue and the print is taken.</summary>
    public bool TryFile(Entity<NCNewsroomTerminalComponent> terminal, EntityUid user, Entity<NCPhotoComponent> photo)
    {
        var filer = FilerKey(user);
        if (!IsStaff(user))
        {
            _popup.PopupEntity(() => Loc.GetString("nc-newsroom-staff-only"), terminal, user);
            return false;
        }

        var id = photo.Comp.PhotoId;
        if (!_photos.TryGetRecord(id, out var record) || record.Image is not { Length: > 0 } ||
            !_shots.TryGetValue(id, out var shot))
        {
            _popup.PopupEntity(() => Loc.GetString("nc-newsroom-blank"), terminal, user);
            return false;
        }

        var filed = _filed.GetValueOrDefault(filer);
        if (_filed.Values.Any(list => list.Any(entry => entry.PhotoId == id)))
        {
            _popup.PopupEntity(() => Loc.GetString("nc-newsroom-already-filed"), terminal, user);
            return false;
        }

        var grading = Grading;
        var lines = new List<NCNewsScoreLine>(shot.Lines);
        var points = (float) shot.Points;

        // A stale shot is worth less.
        var age = _timing.CurTime - record.Taken;
        var freshness = 1f;
        if (age > grading.FreshFor)
        {
            var span = Math.Max(1.0, (grading.StaleAfter - grading.FreshFor).TotalSeconds);
            var share = Math.Clamp((age - grading.FreshFor).TotalSeconds / span, 0.0, 1.0);
            freshness = 1f - (float) share * (1f - grading.StaleShare);
        }

        if (freshness < 1f)
        {
            var lost = (int) Math.Round(points * (1f - freshness));
            points -= lost;
            lines.Add(new NCNewsScoreLine("stale", (int) age.TotalMinutes, -lost));
        }

        // Subjects someone already filed are old news: their share of the shot is worth less.
        var repeated = shot.Subjects.Where(pair => _covered.Contains(pair.Key)).ToList();
        var subjectPoints = shot.Subjects.Values.Sum();
        if (repeated.Count > 0 && subjectPoints > 0)
        {
            var share = repeated.Sum(pair => pair.Value) / (float) subjectPoints;
            var lost = (int) Math.Round(points * share * (1f - grading.RepeatShare));
            points -= lost;
            lines.Add(new NCNewsScoreLine("repeat", repeated.Count, -lost));
        }

        var total = Math.Max(0, (int) Math.Round(points));
        var entry = new FiledPhoto(id, total, total * grading.PointValue, grading.Grade(total), lines);
        if (filed == null)
            _filed[filer] = filed = new List<FiledPhoto>();
        filed.Add(entry);
        foreach (var subject in shot.Subjects.Keys)
            _covered.Add(subject);

        QueueDel(photo);
        _popup.PopupEntity(() => Loc.GetString("nc-newsroom-filed", ("grade", entry.Grade), ("value", entry.Value)),
            terminal, user, PopupType.Medium);
        UpdateUi(terminal);
        return true;
    }

    /// <summary>The photographs a character has filed for the next issue.</summary>
    public IReadOnlyList<FiledPhoto> GetFiled(int character)
    {
        return _filed.TryGetValue(character, out var list) ? list : [];
    }

    /// <summary>Takes filed photographs out of a character's material, as they go to print. Returns those found.</summary>
    public List<FiledPhoto> TakeFiled(int character, IEnumerable<int> photoIds)
    {
        var taken = new List<FiledPhoto>();
        if (!_filed.TryGetValue(character, out var list))
            return taken;

        foreach (var id in photoIds.Distinct())
        {
            var index = list.FindIndex(entry => entry.PhotoId == id);
            if (index < 0)
                continue;
            taken.Add(list[index]);
            list.RemoveAt(index);
        }

        return taken;
    }

    private void OnDiscard(Entity<NCNewsroomTerminalComponent> terminal, ref NCNewsroomDiscardMessage args)
    {
        TakeFiled(FilerKey(args.Actor), [args.PhotoId]);
        UpdateUi(terminal);
    }

    private void UpdateUi(Entity<NCNewsroomTerminalComponent> terminal)
    {
        foreach (var actor in _ui.GetActors(terminal.Owner, NCNewsroomUiKey.Key).ToList())
        {
            var filer = FilerKey(actor);
            var filed = GetFiled(filer);
            var lines = filed
                .Select(entry => new NCNewsPhotoLine(entry.PhotoId, entry.Grade, entry.Points, entry.Value, entry.Lines))
                .ToList();
            var cooldown = _nextStory.TryGetValue(filer, out var next)
                ? Math.Max(0, (int) Math.Ceiling((next - _timing.CurTime).TotalSeconds))
                : 0;
            _ui.SetUiState(terminal.Owner, NCNewsroomUiKey.Key,
                new NCNewsroomUiState(lines, lines.Sum(l => l.Value), IsStaff(actor), cooldown));
        }
    }

    #endregion

    #region Publishing

    /// <summary>
    /// Whether the person works for News54: their job is in the department, or they carry News54 access (a News54
    /// card or PDA in hand or in the ID slot).
    /// </summary>
    public bool IsStaff(EntityUid user)
    {
        var grading = Grading;
        if (_accessReader.FindAccessTags(user).Contains(grading.StaffAccess))
            return true;

        return _minds.TryGetMind(user, out var mindId, out _) && _jobs.MindTryGetJobId(mindId, out var job) &&
               job is { } jobId && _prototypes.TryIndex(grading.Department, out var department) &&
               department.Roles.Contains(jobId);
    }

    /// <summary>
    /// Whose material a filing goes into: the character's, or for a body that is no player character (an admin's
    /// spawned body) the body's own, as a negative key.
    /// </summary>
    private int FilerKey(EntityUid user)
    {
        return TryComp<NCPlayerCharacterComponent>(user, out var character) && character.CharacterId > 0
            ? character.CharacterId
            : -(int) user.Id;
    }

    private void OnPublish(Entity<NCNewsroomTerminalComponent> terminal, ref NCNewsroomPublishMessage args)
    {
        TryPublish(terminal, args.Actor, args.Headline, args.Text, args.PhotoIds);
        UpdateUi(terminal);
    }

    /// <summary>
    /// Publishes a story to the whole city: the headline, the text and the chosen filed photographs go out as a
    /// News54 bulletin in everyone's chat, the photographs leave the author's material and their value is paid out,
    /// most of it to the author and the rest to the News54 budget.
    /// </summary>
    public bool TryPublish(EntityUid terminal, EntityUid user, string headline, string text, List<int> photoIds)
    {
        var filer = FilerKey(user);
        if (!IsStaff(user))
        {
            _popup.PopupEntity(() => Loc.GetString("nc-newsroom-staff-only"), terminal, user);
            return false;
        }

        var now = _timing.CurTime;
        if (_nextStory.TryGetValue(filer, out var next) && now < next)
        {
            _popup.PopupEntity(() => Loc.GetString("nc-newsroom-cooldown",
                ("seconds", (int) Math.Ceiling((next - now).TotalSeconds))), terminal, user);
            return false;
        }

        headline = Clean(headline, NCNewsLimits.MaximumHeadline);
        text = Clean(text, NCNewsLimits.MaximumText);
        var chosen = photoIds.Distinct().Take(NCNewsLimits.MaximumPhotos).ToList();
        if (headline.Length == 0)
        {
            _popup.PopupEntity(() => Loc.GetString("nc-newsroom-no-headline"), terminal, user);
            return false;
        }

        var filed = GetFiled(filer);
        if (chosen.Any(id => filed.All(entry => entry.PhotoId != id)))
            return false;

        var grading = Grading;
        var photos = TakeFiled(filer, chosen);
        _nextStory[filer] = now + grading.PublishCooldown;

        var byline = _idCards.TryFindIdCard(user, out var card) && !string.IsNullOrWhiteSpace(card.Comp.FullName)
            ? card.Comp.FullName!
            : Loc.GetString("nc-news-byline-staff");

        // The whole story goes to every client for the article window; the chat gets the lead and links to it.
        var article = new NCNewsArticleEvent(_nextArticle++, headline, text, byline,
            photos.Select(photo => photo.PhotoId).ToList());
        _articles[article.Id] = article;
        RaiseNetworkEvent(article);
        PostToDiscord(article);

        // The bulletin's frame and links are built in each reader's language.
        var lead = text.Length > NCNewsLimits.LeadLength ? text[..NCNewsLimits.LeadLength].TrimEnd() + "…" : text;
        var plain = $"{headline}: {text}";
        var first = true;
        foreach (var (language, readers) in _culture.GroupByCulture(_players.Sessions))
        {
            using var culture = _culture.Use(language);
            var links = new List<string>();
            for (var i = 0; i < article.PhotoIds.Count; i++)
                links.Add(Link(Loc.GetString("nc-news-link-photo", ("number", i + 1)), $"photo:{article.PhotoIds[i]}"));
            links.Add(Link(Loc.GetString("nc-news-link-read"), $"article:{article.Id}"));

            var wrapped = Loc.GetString("nc-news-bulletin",
                ("headline", FormattedMessage.EscapeText(headline)),
                ("lead", FormattedMessage.EscapeText(lead)),
                ("links", string.Join("  ", links)),
                ("byline", FormattedMessage.EscapeText(byline)));
            _chat.ChatMessageToMany(ChatChannel.Radio, plain, wrapped, default, false, first,
                readers.Select(reader => reader.Channel), BulletinColor);
            first = false;
        }
        _radio.Broadcast(NCRadioSystem.NewsFm, () => Loc.GetString("nc-radio-news-fm-host"),
            () => Loc.GetString("nc-radio-news-fm-bulletin", ("headline", headline), ("text", text), ("byline", byline)));
        if (grading.PublishSound is { } sound)
            _audio.PlayGlobal(sound, Filter.Broadcast(), true, AudioParams.Default.WithVolume(-2f));

        var value = photos.Sum(photo => photo.Value);
        long royalty = 0;
        if (value > 0 && _bank.TryGetCharacterAccount(user, out var account))
            _bank.TryPayNews(grading.BankDepartment, account, value, grading.AuthorShare, headline, out royalty);

        _popup.PopupEntity(() => Loc.GetString("nc-newsroom-published", ("royalty", royalty)), terminal, user,
            PopupType.Medium);
        _adminLog.Add(LogType.Chat, LogImpact.Medium,
            $"{ToPrettyString(user):player} published News54 story \"{headline}\" with photographs [{string.Join(", ", chosen)}]: {text}");
        return true;
    }

    /// <summary>A clickable News54 link in the chat bulletin, drawn by the client's link tag.</summary>
    private static string Link(string label, string target)
    {
        return $"[{NCNewsLimits.LinkTag}=\"{label.Replace("\"", "'")}\" link=\"{target}\"/]";
    }

    private void OnArticleRequest(NCNewsArticleRequestEvent args, EntitySessionEventArgs session)
    {
        if (_articles.TryGetValue(args.Id, out var article))
            RaiseNetworkEvent(article, session.SenderSession);
    }

    /// <summary>One line of plain text, trimmed to the limit; markup is escaped when the bulletin is built.</summary>
    private static string Clean(string value, int limit)
    {
        value = value.Replace("\r", string.Empty).Trim();
        return value.Length > limit ? value[..limit] : value;
    }

    #endregion
}
