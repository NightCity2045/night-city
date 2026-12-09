// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using System.Linq;
using Content.Server._NC.Factions;
using Content.Server.Chat.Systems;
using Content.Shared._NC.Factions;
using Content.Server._NC.Combat.Damage;
using Content.Shared._NC.Fixers;
using Content.Shared._NC.Fixers.Conversation;
using Content.Shared.Chat;
using Content.Shared.Damage.Systems;
using Content.Shared.Examine;
using Content.Shared.Hands;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Mobs.Systems;
using Content.Shared.NPC.Components;
using Content.Shared.NPC.Systems;
using Content.Shared.Weapons.Melee;
using Content.Shared.Weapons.Ranged.Components;
using Content.Shared.Mind.Components;
using Content.Shared._NC.Coordinates.Systems;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._NC.Fixers;

/// <summary>
/// Guards treat people by their standing with the guards' faction (<see cref="NCFactionStandingSystem"/>):
/// allies and friends pass, even armed; a neutral person drawing a weapon is warned and attacked if they keep it out
/// or come close; wary guards warn anyone walking up and attack drawn weapons at once; hostile people are attacked on
/// sight. The crew of the job a group defends is at best wary, unless the group is the other side of a talk or an
/// escorted recon: there the crew comes to talk, so it is treated by its standing but at worst as neutral (only a
/// drawn weapon worries them), and only a hostile standing starts a fight. Aggressive groups attack anyone short of a
/// friend. Hurting anyone or anything of the group, or taking a mission item in view of a guard, turns the whole
/// group hostile to that person; allies who are attacked near a guard are defended. A group is a mission's
/// defenders, or (with a negative id) people standing at a place or walking a patrol without one.
/// </summary>
public sealed partial class NCMissionGuardSystem : EntitySystem
{
    private static readonly TimeSpan ScanInterval = TimeSpan.FromSeconds(0.5);
    private const float PostRange = 24f;
    private const int PostFloorRange = 2;

    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private ChatSystem _chat = default!;
    [Dependency] private ExamineSystemShared _examine = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private NpcFactionSystem _factions = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private NCMapCoordinatesSystem _mapCoordinates = default!;
    [Dependency] private NCFactionStandingSystem _standing = default!;
    [Dependency] private NCFixerMissionSystem _missions = default!;

    /// <summary>How far a guard looks out for an ally under attack.</summary>
    private const float DefendRange = 8f;

    private TimeSpan _nextScan;
    private readonly HashSet<Entity<MindContainerComponent>> _nearby = new();

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<NCMissionEntityComponent, DamageDealtEvent>(OnDamaged);
        SubscribeLocalEvent<NCMissionEntityComponent, NCCombatImpactConfirmedEvent>(OnHit);
        SubscribeLocalEvent<NCMissionEntityComponent, GotEquippedHandEvent>(OnPickedUp);
        SubscribeLocalEvent<NCFactionStandingComponent, NCCombatImpactConfirmedEvent>(OnCharacterHit);
    }

    /// <summary>How a guard treats someone, from their standing with its faction and the job the guard defends.</summary>
    public NCFactionAttitude GetAttitude(Entity<NCMissionGuardComponent> guard, EntityUid person)
    {
        // Guards outside any faction keep the old suspicion: warn first, attack drawn weapons.
        var attitude = _standing.TryGetFaction(guard, out var faction)
            ? _standing.GetAttitude(person, faction.ID)
            : NCFactionAttitude.Wary;
        if (_missions.IsCrew(guard.Comp.Mission, person))
        {
            // The crew came to talk and has to walk right up to them: only a drawn weapon worries them, and only a
            // hostile standing starts a fight, even with an aggressive group.
            if (_missions.IsCounterpart(guard.Comp.Mission))
                return attitude == NCFactionAttitude.Wary ? NCFactionAttitude.Neutral : attitude;

            // The crew came against this group.
            if (attitude > NCFactionAttitude.Wary)
                attitude = NCFactionAttitude.Wary;
        }

        if (guard.Comp.Aggressive && attitude <= NCFactionAttitude.Neutral)
            attitude = NCFactionAttitude.Hostile;
        return attitude;
    }

    /// <summary>Guards close by stand up for one of their allies who is attacked.</summary>
    private void OnCharacterHit(Entity<NCFactionStandingComponent> ent, ref NCCombatImpactConfirmedEvent args)
    {
        var attacker = args.Instigator;
        if (attacker == ent.Owner || TerminatingOrDeleted(attacker))
        {
            return;
        }

        var victim = _transform.GetMapCoordinates(ent);
        var query = EntityQueryEnumerator<NCMissionGuardComponent, TransformComponent>();
        while (query.MoveNext(out var guardUid, out var guard, out var xform))
        {
            if (xform.MapID != victim.MapId ||
                (_transform.GetWorldPosition(xform) - victim.Position).Length() > DefendRange ||
                _mobState.IsIncapacitated(guardUid) ||
                GetAttitude((guardUid, guard), ent) != NCFactionAttitude.Ally ||
                IsOnSameSide((guardUid, guard), attacker) ||
                !_examine.InRangeUnOccluded(guardUid, ent.Owner, DefendRange))
            {
                continue;
            }

            if (TryComp<MindContainerComponent>(attacker, out var mind) && mind.HasMind)
                Alarm(guard.Mission, attacker);
            else
                _factions.AggroEntity(guardUid, attacker);
        }
    }

    /// <summary>Friendly fire between the guard's own people and allies does not start a fight.</summary>
    private bool IsOnSameSide(Entity<NCMissionGuardComponent> guard, EntityUid other)
    {
        if (_factions.IsEntityFriendly(guard.Owner, other))
            return true;

        return TryComp<MindContainerComponent>(other, out var mind) && mind.HasMind &&
               GetAttitude(guard, other) == NCFactionAttitude.Ally;
    }

    /// <summary>Makes a spawned mob a guard of the mission with the encounter's lines.</summary>
    public void MakeGuard(EntityUid mob, int mission, NCFixerEncounterPrototype? encounter)
    {
        var guard = EnsureComp<NCMissionGuardComponent>(mob);
        guard.Mission = mission;
        if (encounter != null)
        {
            guard.Warnings = encounter.Warnings.ToList();
            guard.Alarms = encounter.Alarms.ToList();
            guard.Aggressive = encounter.Aggressive;
        }

        EnsureComp<FactionExceptionComponent>(mob);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        var now = _timing.CurTime;
        if (now < _nextScan)
            return;

        _nextScan = now + ScanInterval;
        var query = EntityQueryEnumerator<NCMissionGuardComponent>();
        while (query.MoveNext(out var guardUid, out var guard))
        {
            if (_mobState.IsIncapacitated(guardUid))
                continue;

            _nearby.Clear();
            _lookup.GetEntitiesInRange(Transform(guardUid).Coordinates, guard.WarnRange, _nearby);
            foreach (var (player, mindContainer) in _nearby)
            {
                if (!mindContainer.HasMind || HasComp<NCMissionGuardComponent>(player) ||
                    _mobState.IsIncapacitated(player) ||
                    guard.Hostile.Contains(player) ||
                    !_examine.InRangeUnOccluded(guardUid, player, guard.WarnRange))
                {
                    continue;
                }

                // A fight in the pit the talk set up is with fists or blades; a gun still worries them.
                var armed = HoldsWeapon(player, melee: !InChallenge(guard.Mission, player));
                var close = _examine.InRangeUnOccluded(guardUid, player, guard.CloseRange);
                switch (GetAttitude((guardUid, guard), player))
                {
                    case NCFactionAttitude.Hostile:
                        Alarm(guard.Mission, player);
                        break;
                    case NCFactionAttitude.Wary:
                        if (armed)
                            Alarm(guard.Mission, player);
                        else
                            WarnThenAlarm(guardUid, guard, player, now, close);
                        break;
                    case NCFactionAttitude.Neutral:
                        // Only a drawn weapon worries them; putting it away ends the matter.
                        if (armed)
                            WarnThenAlarm(guardUid, guard, player, now, true);
                        else
                            guard.Warned.Remove(player);
                        break;
                    default:
                        guard.Warned.Remove(player);
                        break;
                }
            }
        }
    }

    /// <summary>
    /// Spawns an encounter's defenders at the guard posts that serve a place (posts of the place's owner, or the
    /// place itself when there are none) and makes them one group.
    /// </summary>
    /// <param name="includeUsual">False spawns only the extra defenders, to reinforce a place already guarded.</param>
    public List<EntityUid> SpawnDefenders(EntityUid place, NCFixerEncounterPrototype encounter, int group, int extra = 0,
        bool includeUsual = true)
    {
        var owner = CompOrNull<NCMissionMarkerComponent>(place)?.Owner;
        var posts = new List<EntityUid>();
        var query = EntityQueryEnumerator<NCMissionMarkerComponent>();
        while (query.MoveNext(out var uid, out var marker))
        {
            if (marker.Kind == NCMissionMarkerKind.Guard && (owner == null || marker.Owner == owner) && IsNearby(place, uid))
                posts.Add(uid);
        }

        var mobs = new List<EntProtoId>();
        foreach (var entry in includeUsual ? encounter.Entries : new List<NCFixerEncounterEntry>())
        {
            var amount = _random.Next(entry.Min, entry.Max + 1);
            for (var i = 0; i < amount; i++)
                mobs.Add(entry.Mob);
        }

        for (var i = 0; i < extra && encounter.Entries.Count > 0; i++)
            mobs.Add(_random.Pick(encounter.Entries).Mob);

        var spawned = new List<EntityUid>();
        var count = 0;
        foreach (var mob in mobs)
        {
            var at = posts.Count > 0
                ? Transform(posts[count++ % posts.Count]).Coordinates
                : Transform(place).Coordinates.Offset(new System.Numerics.Vector2(_random.Next(-2, 3), _random.Next(-2, 3)));
            spawned.Add(SpawnGuard(mob, at, group, encounter));
        }

        return spawned;
    }

    /// <summary>Spawns one member of a group.</summary>
    public EntityUid SpawnGuard(EntProtoId mob, EntityCoordinates at, int group, NCFixerEncounterPrototype? encounter)
    {
        var uid = Spawn(mob, at);
        EnsureComp<NCMissionEntityComponent>(uid).Mission = group;
        MakeGuard(uid, group, encounter);
        return uid;
    }

    /// <summary>Moves a group's members over to another group (a mission taking over people already there).</summary>
    public void Regroup(IEnumerable<EntityUid> members, int group)
    {
        foreach (var uid in members)
        {
            if (TryComp<NCMissionGuardComponent>(uid, out var guard))
                guard.Mission = group;
            if (TryComp<NCMissionEntityComponent>(uid, out var entity))
                entity.Mission = group;
        }
    }

    /// <summary>
    /// Whether a guard post serves a place: on the city network, within range on the plan and a couple of floors
    /// up or down; off the network, on the same map and within range.
    /// </summary>
    public bool IsNearby(EntityUid place, EntityUid post, float range = PostRange, int floors = PostFloorRange)
    {
        if (TerminatingOrDeleted(place) || TerminatingOrDeleted(post))
            return false;

        if (_mapCoordinates.TryGetCoordinates(place, out var origin) &&
            _mapCoordinates.TryGetCoordinates(post, out var coordinates))
        {
            return coordinates.NetworkId == origin.NetworkId &&
                   Math.Abs(coordinates.Z - origin.Z) <= floors &&
                   (coordinates.Position - origin.Position).Length() <= range;
        }

        var a = _transform.GetMapCoordinates(place);
        var b = _transform.GetMapCoordinates(post);
        return a.MapId == b.MapId && (a.Position - b.Position).Length() <= range;
    }

    /// <summary>Warns someone once; after the guard's patience runs out, attacks them if <paramref name="provoking"/>.</summary>
    private void WarnThenAlarm(EntityUid guardUid, NCMissionGuardComponent guard, EntityUid player, TimeSpan now,
        bool provoking)
    {
        if (!guard.Warned.TryGetValue(player, out var warnedAt))
        {
            guard.Warned[player] = now;
            Say(guardUid, guard.Warnings);
            return;
        }

        if (provoking && now - warnedAt > guard.Patience)
            Alarm(guard.Mission, player);
    }

    private bool HoldsWeapon(EntityUid player, bool melee = true)
    {
        foreach (var held in _hands.EnumerateHeld(player))
        {
            if (HasComp<GunComponent>(held) || melee && HasComp<MeleeWeaponComponent>(held))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Whether the player is fighting a challenge the talk partner of this group set up, like a bout in the pit for
    /// Ripper: the group watches the fight instead of minding the weapon.
    /// </summary>
    private bool InChallenge(int mission, EntityUid player)
    {
        var query = EntityQueryEnumerator<NCConversationComponent, NCMissionGuardComponent>();
        while (query.MoveNext(out _, out var conversation, out var guard))
        {
            if (guard.Mission == mission && conversation.Challenger == player && conversation.Opponent != null)
                return true;
        }

        return false;
    }

    /// <summary>NC bodies take hits through the trauma pipeline, which reports them with this event instead.</summary>
    private void OnHit(Entity<NCMissionEntityComponent> ent, ref NCCombatImpactConfirmedEvent args)
    {
        if (args.Instigator != ent.Owner &&
            TryComp<MindContainerComponent>(args.Instigator, out var mind) && mind.HasMind &&
            !IsStrayBlow(ent, args.Instigator))
            Alarm(ent.Comp.Mission, args.Instigator);
    }

    private void OnDamaged(Entity<NCMissionEntityComponent> ent, ref DamageDealtEvent args)
    {
        if (args.Origin is { } origin && origin != ent.Owner &&
            TryComp<MindContainerComponent>(origin, out var mind) && mind.HasMind &&
            !IsStrayBlow(ent, origin))
            Alarm(ent.Comp.Mission, origin);
    }

    /// <summary>
    /// A blow the challenger lands on the crowd during a bout the talk set up is a stray one: it does not turn the
    /// group on them. Hitting the partner they talk to still does.
    /// </summary>
    private bool IsStrayBlow(Entity<NCMissionEntityComponent> hit, EntityUid attacker)
    {
        return !HasComp<NCConversationComponent>(hit) && InChallenge(hit.Comp.Mission, attacker);
    }

    /// <summary>Taking a mission item in front of a guard is theft.</summary>
    private void OnPickedUp(Entity<NCMissionEntityComponent> ent, ref GotEquippedHandEvent args)
    {
        var query = EntityQueryEnumerator<NCMissionGuardComponent>();
        while (query.MoveNext(out var guardUid, out var guard))
        {
            if (guard.Mission == ent.Comp.Mission && !_mobState.IsIncapacitated(guardUid) &&
                _examine.InRangeUnOccluded(guardUid, args.User, guard.WarnRange))
            {
                Alarm(ent.Comp.Mission, args.User);
                _standing.RecordTheft(args.User, guardUid);
                return;
            }
        }
    }

    /// <summary>Turns every guard of the mission hostile to the player.</summary>
    public void Alarm(int mission, EntityUid player)
    {
        var alarm = new NCMissionAlarmEvent(mission, player);
        RaiseLocalEvent(ref alarm);
        var shouted = false;
        var query = EntityQueryEnumerator<NCMissionGuardComponent>();
        while (query.MoveNext(out var guardUid, out var guard))
        {
            if (guard.Mission != mission || !guard.Hostile.Add(player))
                continue;

            _factions.AggroEntity(guardUid, player);
            if (!shouted && !_mobState.IsIncapacitated(guardUid))
            {
                Say(guardUid, guard.Alarms);
                shouted = true;
            }
        }
    }

    private void Say(EntityUid guard, List<LocId> lines)
    {
        if (lines.Count == 0)
            return;

        var line = _random.Pick(lines);
        _chat.TrySendLocalizedICMessage(guard, () => Loc.GetString(line), InGameICChatType.Speak);
    }
}

/// <summary>A mission's guards turned on <paramref name="Offender"/>; the job's hired guns join the fight.</summary>
[ByRefEvent]
public readonly record struct NCMissionAlarmEvent(int Mission, EntityUid Offender);
