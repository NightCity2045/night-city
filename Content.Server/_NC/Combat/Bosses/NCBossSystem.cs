// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Numerics;
using Content.Server._NC.Combat.Damage;
using Content.Server._NC.Combat.Hazards;
using Content.Shared._NC.Combat.Hazards;
using Content.Server._NC.Medical.Cyberware.Abilities;
using Content.Server._NC.Medical.Cyberware.AutoInstall;
using Content.Server.Chat.Systems;
using Content.Shared._NC.Combat.Bosses;
using Content.Shared._NC.Medical.Cyberware.Abilities;
using Content.Shared.Chat;
using Content.Shared.Examine;
using Content.Shared.Light.Components;
using Content.Shared.Light.EntitySystems;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.NPC.Systems;
using Content.Shared.Stealth;
using Content.Shared.Stealth.Components;
using Content.Shared.Stunnable;
using Content.Shared.Throwing;
using Content.Shared.Weapons.Ranged.Systems;
using Robust.Server.Audio;
using Robust.Shared.Player;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._NC.Combat.Bosses;

/// <summary>
/// Drives <see cref="NCBossComponent"/> fights on top of the boss's normal combat AI. The boss gets its cyberware
/// fitted when it appears, picks the nearest player it can see (or whoever hurts it), switches its implants on
/// and off as the target closes in or backs off, and fires its scripted abilities on cooldowns and at phase
/// thresholds of the trauma it has taken.
/// </summary>
public sealed partial class NCBossSystem : EntitySystem
{
    private static readonly TimeSpan ThinkInterval = TimeSpan.FromSeconds(0.5);
    private static readonly TimeSpan PounceFlight = TimeSpan.FromSeconds(0.35);

    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private ExamineSystemShared _examine = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private NpcFactionSystem _factions = default!;
    [Dependency] private SharedGunSystem _guns = default!;
    [Dependency] private ThrowingSystem _throwing = default!;
    [Dependency] private SharedStunSystem _stun = default!;
    [Dependency] private SharedStealthSystem _stealth = default!;
    [Dependency] private SharedPoweredLightSystem _lights = default!;
    [Dependency] private ChatSystem _chat = default!;
    [Dependency] private AudioSystem _audio = default!;
    [Dependency] private NCCyberwareAutoInstallSystem _autoInstall = default!;
    [Dependency] private NCCyberwareAbilitySystem _cyberware = default!;
    [Dependency] private NCHazardSystem _hazards = default!;

    private readonly HashSet<Entity<MobStateComponent>> _mobs = new();
    private readonly HashSet<Entity<PoweredLightComponent>> _lightsNearby = new();

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<NCBossComponent, NCCombatImpactConfirmedEvent>(OnHit);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<NCBossComponent>();
        while (query.MoveNext(out var uid, out var boss))
        {
            if (boss.PounceVictim != null && now >= boss.PounceLandsAt)
                LandPounce((uid, boss));

            if (now < boss.NextThink)
                continue;

            boss.NextThink = now + ThinkInterval;
            Think((uid, boss), now);
        }
    }

    /// <summary>Trauma wears the boss down toward its phases; whoever lands it becomes the target.</summary>
    private void OnHit(Entity<NCBossComponent> ent, ref NCCombatImpactConfirmedEvent args)
    {
        ent.Comp.DamageTaken += args.Trauma;
        if (HasComp<ActorComponent>(args.Instigator) && !_mobState.IsIncapacitated(args.Instigator))
            ent.Comp.Target = args.Instigator;
    }

    private void Think(Entity<NCBossComponent> ent, TimeSpan now)
    {
        if (!ent.Comp.ImplantsFitted)
            FitImplants(ent);

        if (_mobState.IsIncapacitated(ent))
        {
            SwitchAllCyberware(ent, false);
            return;
        }

        var target = PickTarget(ent);
        if (!ent.Comp.Engaged && target is { } spotted && Lurking(ent, spotted))
            target = null;

        ent.Comp.Target = target;
        if (target is { } victim && !ent.Comp.Engaged)
            Engage(ent, victim);

        var distance = target is { } t ? Distance(ent, t) : float.MaxValue;
        var remaining = Math.Clamp(1f - ent.Comp.DamageTaken / MathF.Max(1f, ent.Comp.Endurance), 0f, 1f);
        for (var i = 0; i < ent.Comp.Abilities.Count; i++)
        {
            var ability = ent.Comp.Abilities[i];
            switch (ability.Kind)
            {
                case NCBossAbilityKind.Cyberware:
                    SwitchCyberware(ent, ability, target != null && InBand(ability, distance));
                    break;
                case NCBossAbilityKind.Stealth:
                    UpdateStealth(ent, target != null && distance <= ability.Range);
                    break;
                case NCBossAbilityKind.Burst when target is { } burstTarget && InBand(ability, distance) && Ready(ent, i, now):
                    Burst(ent, ability, burstTarget);
                    Cool(ent, i, ability, now);
                    break;
                case NCBossAbilityKind.Pounce when target is { } pounceTarget && InBand(ability, distance) && Ready(ent, i, now):
                    Pounce(ent, ability, pounceTarget, now);
                    Cool(ent, i, ability, now);
                    break;
                case NCBossAbilityKind.Swarm or NCBossAbilityKind.Summon or NCBossAbilityKind.Bark
                    when ent.Comp.Engaged && TryPassThreshold(ent, i, ability, remaining):
                    Trigger(ent, ability, target);
                    break;
                case NCBossAbilityKind.Detonate when ent.Comp.Engaged && TryPassThreshold(ent, i, ability, remaining):
                    Detonate(ent, ability);
                    break;
            }
        }
    }

    #region Targeting

    private EntityUid? PickTarget(Entity<NCBossComponent> ent)
    {
        if (ent.Comp.Target is { } current && Valid(ent, current, ent.Comp.AggroRange * 1.5f))
            return current;

        EntityUid? best = null;
        var bestDistance = float.MaxValue;
        _mobs.Clear();
        _lookup.GetEntitiesInRange(Transform(ent).Coordinates, ent.Comp.AggroRange, _mobs);
        foreach (var mob in _mobs)
        {
            if (!HasComp<ActorComponent>(mob) || !Valid(ent, mob, ent.Comp.AggroRange))
                continue;

            var distance = Distance(ent, mob);
            if (distance < bestDistance)
            {
                best = mob;
                bestDistance = distance;
            }
        }

        return best;
    }

    private bool Valid(EntityUid boss, EntityUid target, float range)
    {
        return !TerminatingOrDeleted(target) && !_mobState.IsIncapacitated(target) &&
               _examine.InRangeUnOccluded(boss, target, range);
    }

    private float Distance(EntityUid a, EntityUid b)
    {
        var from = _transform.GetMapCoordinates(a);
        var to = _transform.GetMapCoordinates(b);
        return from.MapId == to.MapId ? (to.Position - from.Position).Length() : float.MaxValue;
    }

    private static bool InBand(NCBossAbility ability, float distance)
    {
        return distance >= ability.MinRange && distance <= ability.Range;
    }

    /// <summary>
    /// An ambusher stays hidden and lets intruders come close; it only strikes once someone is within reach
    /// or has hurt it.
    /// </summary>
    private bool Lurking(Entity<NCBossComponent> ent, EntityUid target)
    {
        foreach (var ability in ent.Comp.Abilities)
        {
            if (ability.Kind != NCBossAbilityKind.Ambush)
                continue;

            if (ent.Comp.DamageTaken > 0f || Distance(ent, target) <= ability.Range)
                return false;

            if (TryComp<StealthComponent>(ent, out var stealth))
                _stealth.SetVisibility(ent, -0.8f, stealth);
            return true;
        }

        return false;
    }

    /// <summary>The fight starts: the boss marks the target hostile and fires its opening abilities.</summary>
    private void Engage(Entity<NCBossComponent> ent, EntityUid target)
    {
        ent.Comp.Engaged = true;
        _factions.AggroEntity(ent.Owner, target);
        foreach (var ability in ent.Comp.Abilities)
        {
            if (ability.Kind == NCBossAbilityKind.LightsOut)
                LightsOut(ent, ability);
            else if (ability.Kind == NCBossAbilityKind.Bark && ability.Thresholds.Count == 0)
                Say(ent, ability);
            else if (ability.Kind == NCBossAbilityKind.Ambush)
            {
                if (TryComp<StealthComponent>(ent, out var stealth))
                    _stealth.SetVisibility(ent, 1f, stealth);
                Say(ent, ability);
                _audio.PlayPvs(ability.Sound, ent);
            }
        }
    }

    /// <summary>A cornered boss would rather bring the building down on everyone.</summary>
    private void Detonate(Entity<NCBossComponent> ent, NCBossAbility ability)
    {
        EntityUid? nearest = null;
        var best = float.MaxValue;
        var query = EntityQueryEnumerator<NCSelfDestructComponent>();
        while (query.MoveNext(out var uid, out var charge))
        {
            if (charge.Spent || charge.DetonatesAt != null)
                continue;

            var distance = Distance(ent, uid);
            if (distance <= ability.Radius && distance < best)
            {
                nearest = uid;
                best = distance;
            }
        }

        if (nearest is { } found && _hazards.TryArm(found, ent))
            Say(ent, ability);
    }

    #endregion

    #region Cooldowns and phases

    private static bool Ready(Entity<NCBossComponent> ent, int index, TimeSpan now)
    {
        return !ent.Comp.Ready.TryGetValue(index, out var at) || now >= at;
    }

    private static void Cool(Entity<NCBossComponent> ent, int index, NCBossAbility ability, TimeSpan now)
    {
        ent.Comp.Ready[index] = now + ability.Cooldown;
    }

    private static bool TryPassThreshold(Entity<NCBossComponent> ent, int index, NCBossAbility ability, float remaining)
    {
        for (var t = 0; t < ability.Thresholds.Count; t++)
        {
            if (remaining <= ability.Thresholds[t] && ent.Comp.Spent.Add((index, t)))
                return true;
        }

        return false;
    }

    #endregion

    #region Cyberware

    private void FitImplants(Entity<NCBossComponent> ent)
    {
        ent.Comp.ImplantsFitted = true;
        foreach (var implant in ent.Comp.Implants)
        {
            if (!_autoInstall.TryAutoInstall(ent, implant, out var failure))
                Log.Warning($"Boss {ToPrettyString(ent)} could not be fitted with {implant}: {failure}");
        }
    }

    private void SwitchCyberware(Entity<NCBossComponent> ent, NCBossAbility ability, bool enabled)
    {
        if (ability.Module is not { } profile)
            return;

        var query = EntityQueryEnumerator<NCCyberwareAbilityComponent>();
        while (query.MoveNext(out var module, out var comp))
        {
            if (comp.Body == ent.Owner && comp.Profile == profile)
                _cyberware.TrySetEnabled(ent, (module, comp), enabled);
        }
    }

    private void SwitchAllCyberware(Entity<NCBossComponent> ent, bool enabled)
    {
        foreach (var ability in ent.Comp.Abilities)
        {
            if (ability.Kind == NCBossAbilityKind.Cyberware)
                SwitchCyberware(ent, ability, enabled);
        }
    }

    #endregion

    #region Abilities

    /// <summary>A spread of projectiles at the target: a pop-up shotgun arm, a grenade, a thrown bowling ball.</summary>
    private void Burst(Entity<NCBossComponent> ent, NCBossAbility ability, EntityUid target)
    {
        if (ability.Spawn is not { } projectile)
            return;

        var from = _transform.GetMapCoordinates(ent);
        var to = _transform.GetMapCoordinates(target);
        var direction = to.Position - from.Position;
        if (direction.LengthSquared() < 0.01f)
            return;

        direction = Vector2.Normalize(direction);
        var count = Math.Max(1, ability.Count);
        var spread = MathF.PI / 180f * ability.Spread;
        for (var i = 0; i < count; i++)
        {
            var offset = count == 1 ? 0f : -spread / 2 + spread * i / (count - 1);
            offset += (_random.NextFloat() - 0.5f) * spread * 0.15f;
            var shot = Spawn(projectile, from);
            _guns.ShootProjectile(shot, RotateVector(direction, offset), Vector2.Zero, null, ent, ability.Speed);
        }

        _audio.PlayPvs(ability.Sound, ent);
        Say(ent, ability);
    }

    private static Vector2 RotateVector(Vector2 vector, float angle)
    {
        var cos = MathF.Cos(angle);
        var sin = MathF.Sin(angle);
        return new Vector2(vector.X * cos - vector.Y * sin, vector.X * sin + vector.Y * cos);
    }

    /// <summary>The boss leaps at the target and drops it if it is still there when the boss lands.</summary>
    private void Pounce(Entity<NCBossComponent> ent, NCBossAbility ability, EntityUid target, TimeSpan now)
    {
        var from = _transform.GetMapCoordinates(ent);
        var to = _transform.GetMapCoordinates(target);
        var direction = to.Position - from.Position;
        if (direction.LengthSquared() < 0.01f)
            return;

        _throwing.TryThrow(ent, direction, ability.Speed, ent, pushbackRatio: 0f);
        ent.Comp.PounceVictim = target;
        ent.Comp.PounceLandsAt = now + PounceFlight;
        _audio.PlayPvs(ability.Sound, ent);
        Say(ent, ability);
        _pounceKnockdown[ent.Owner] = ability.Knockdown;
    }

    private readonly Dictionary<EntityUid, TimeSpan> _pounceKnockdown = new();

    private void LandPounce(Entity<NCBossComponent> ent)
    {
        var victim = ent.Comp.PounceVictim;
        ent.Comp.PounceVictim = null;
        if (victim is not { } target || TerminatingOrDeleted(target) || Distance(ent, target) > 1.6f)
            return;

        var knockdown = _pounceKnockdown.GetValueOrDefault(ent.Owner, TimeSpan.FromSeconds(2));
        _stun.TryKnockdown(target, knockdown);
    }

    /// <summary>Phase triggers: a swarm released around the boss, others called in, or a line.</summary>
    private void Trigger(Entity<NCBossComponent> ent, NCBossAbility ability, EntityUid? target)
    {
        Say(ent, ability);
        _audio.PlayPvs(ability.Sound, ent);
        if (ability.Kind == NCBossAbilityKind.Bark || ability.Spawn is not { } spawn)
            return;

        var center = Transform(ent).Coordinates;
        for (var i = 0; i < Math.Max(1, ability.Count); i++)
        {
            var angle = _random.NextFloat() * MathF.Tau;
            var distance = ability.Kind == NCBossAbilityKind.Summon
                ? ability.Radius * (0.5f + _random.NextFloat() * 0.5f)
                : _random.NextFloat() * MathF.Min(ability.Radius, 2.5f);
            var spawned = Spawn(spawn, center.Offset(new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * distance));
            if (ability.Kind == NCBossAbilityKind.Summon && target is { } victim)
                _factions.AggroEntity(spawned, victim);
        }
    }

    /// <summary>The lights around go dark; the boss sees fine without them.</summary>
    private void LightsOut(Entity<NCBossComponent> ent, NCBossAbility ability)
    {
        _lightsNearby.Clear();
        _lookup.GetEntitiesInRange(Transform(ent).Coordinates, ability.Radius, _lightsNearby);
        foreach (var light in _lightsNearby)
        {
            _lights.SetState(light, false, light.Comp);
        }

        _audio.PlayPvs(ability.Sound, ent);
        Say(ent, ability);
    }

    /// <summary>Out of reach the boss fades into the dark; close in, it shows itself to strike.</summary>
    private void UpdateStealth(Entity<NCBossComponent> ent, bool striking)
    {
        if (!TryComp<StealthComponent>(ent, out var stealth))
            return;

        _stealth.SetVisibility(ent, striking ? 1f : -0.6f, stealth);
    }

    private void Say(EntityUid boss, NCBossAbility ability)
    {
        if (ability.Line is { } line)
            _chat.TrySendLocalizedICMessage(boss, () => Loc.GetString(line), InGameICChatType.Speak);
    }

    #endregion
}
