// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Shared._NC.Skill; // NC
using Content.Server._NC.Skill; // NC
using Content.Server.Electrocution;
using Content.Shared._NC.Combat.Hazards;
using Content.Shared.Atmos.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.DoAfter;
using Content.Shared.Examine;
using Content.Shared.Interaction;
using Content.Shared.Inventory;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Popups;
using Content.Shared.StepTrigger.Systems;
using Content.Shared.Stunnable;
using Content.Shared.Tools.Systems;
using Content.Shared.Verbs;
using Robust.Server.Audio;
using Robust.Shared.Timing;

namespace Content.Server._NC.Combat.Hazards;

/// <summary>
/// Hot Zone and trap hazards: harmful air, ruins that come down, sinkholes, live floor plates and blade arms.
/// Traps can be made safe one by one with a multitool or all at once from their network's control panel.
/// </summary>
public sealed partial class NCHazardSystem : EntitySystem
{
    private static readonly string[] DisarmQualities = [SharedToolSystem.PulseQuality];

    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private NCSkillSystem _skills = default!; // NC
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedStunSystem _stun = default!;
    [Dependency] private ElectrocutionSystem _electrocution = default!;
    [Dependency] private SharedToolSystem _tools = default!;
    [Dependency] private SharedDoAfterSystem _doAfter = default!;
    [Dependency] private AudioSystem _audio = default!;

    private readonly HashSet<Entity<MobStateComponent>> _mobs = new();

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<NCPitfallComponent, StepTriggeredOffEvent>(OnPitfallStep);
        SubscribeLocalEvent<NCPitfallComponent, StepTriggerAttemptEvent>(OnStepAttempt);
        SubscribeLocalEvent<NCShockTrapComponent, StepTriggeredOffEvent>(OnShockStep);
        SubscribeLocalEvent<NCShockTrapComponent, StepTriggerAttemptEvent>(OnStepAttempt);
        SubscribeLocalEvent<NCTrapComponent, InteractUsingEvent>(OnTrapInteractUsing);
        SubscribeLocalEvent<NCTrapComponent, NCTrapDisarmDoAfterEvent>(OnTrapDisarmed);
        SubscribeLocalEvent<NCTrapComponent, ExaminedEvent>(OnTrapExamined);
        SubscribeLocalEvent<NCTrapControlComponent, ActivateInWorldEvent>(OnControlActivated);
        SubscribeLocalEvent<NCTrapControlComponent, NCTrapControlHackDoAfterEvent>(OnControlHacked);
        SubscribeLocalEvent<NCSelfDestructComponent, GetVerbsEvent<InteractionVerb>>(OnSelfDestructVerbs);
        SubscribeLocalEvent<NCSelfDestructComponent, InteractUsingEvent>(OnSelfDestructInteractUsing);
        SubscribeLocalEvent<NCSelfDestructComponent, NCSelfDestructDisarmDoAfterEvent>(OnSelfDestructDisarmed);
        SubscribeLocalEvent<NCSelfDestructComponent, ExaminedEvent>(OnSelfDestructExamined);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        var now = _timing.CurTime;
        UpdateZones(now);
        UpdateCollapses(now);
        UpdateBlades(now);
        UpdateSelfDestructs(now);
    }

    #region Air

    private void UpdateZones(TimeSpan now)
    {
        var query = EntityQueryEnumerator<NCHazardZoneComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var zone, out var xform))
        {
            if (now < zone.NextTick)
                continue;

            zone.NextTick = now + zone.Interval;
            _mobs.Clear();
            _lookup.GetEntitiesInRange(xform.Coordinates, zone.Radius, _mobs);
            foreach (var mob in _mobs)
            {
                if (_mobState.IsDead(mob))
                    continue;

                var factor = IsMasked(mob) ? zone.MaskedFactor : 1f;
                if (factor <= 0f)
                    continue;

                _damageable.TryChangeDamage(mob.Owner, zone.Damage * factor, interruptsDoAfters: false, origin: uid);
                if (zone.Warning is { } warning && zone.Warned.Add(mob))
                    _popup.PopupEntity(() => Loc.GetString(warning), mob, mob, PopupType.MediumCaution);
            }
        }
    }

    /// <summary>A breath mask or gas mask on the face keeps the worst of the air out.</summary>
    private bool IsMasked(EntityUid mob)
    {
        return _inventory.TryGetSlotEntity(mob, "mask", out var mask) && HasComp<BreathToolComponent>(mask);
    }

    #endregion

    #region Collapses

    private void UpdateCollapses(TimeSpan now)
    {
        var query = EntityQueryEnumerator<NCCollapseHazardComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var collapse, out var xform))
        {
            if (collapse.Spent || now < collapse.ArmedAt)
                continue;

            _mobs.Clear();
            _lookup.GetEntitiesInRange(xform.Coordinates, collapse.Radius, _mobs);
            if (collapse.FallsAt == null)
            {
                if (!AnyoneAlive(_mobs))
                    continue;

                // Somebody walked under it: it creaks, and they have a moment to get clear.
                collapse.FallsAt = now + collapse.Warning;
                _audio.PlayPvs(collapse.CreakSound, uid);
                foreach (var mob in _mobs)
                {
                    _popup.PopupEntity(() => Loc.GetString("nc-hazard-collapse-warning"), mob, mob, PopupType.LargeCaution);
                }

                continue;
            }

            if (now < collapse.FallsAt)
                continue;

            collapse.FallsAt = null;
            _audio.PlayPvs(collapse.FallSound, uid);
            foreach (var mob in _mobs)
            {
                if (_mobState.IsDead(mob))
                    continue;

                _damageable.TryChangeDamage(mob.Owner, collapse.Damage, origin: uid);
                _stun.TryKnockdown(mob.Owner, collapse.Knockdown);
                _popup.PopupEntity(() => Loc.GetString("nc-hazard-collapse-hit"), mob, mob, PopupType.LargeCaution);
            }

            if (collapse.Rubble is { } rubble)
                Spawn(rubble, xform.Coordinates);

            if (collapse.Rearm <= TimeSpan.Zero)
                collapse.Spent = true;
            else
                collapse.ArmedAt = now + collapse.Rearm;
        }
    }

    private bool AnyoneAlive(HashSet<Entity<MobStateComponent>> mobs)
    {
        foreach (var mob in mobs)
        {
            if (!_mobState.IsDead(mob))
                return true;
        }

        return false;
    }

    #endregion

    #region Floor traps

    private void OnStepAttempt<T>(Entity<T> ent, ref StepTriggerAttemptEvent args) where T : IComponent
    {
        if (TryComp<NCTrapComponent>(ent, out var trap) && trap.Disarmed)
            return;

        args.Continue = true;
    }

    private void OnPitfallStep(Entity<NCPitfallComponent> ent, ref StepTriggeredOffEvent args)
    {
        if (!HasComp<MobStateComponent>(args.Tripper))
            return;

        _audio.PlayPvs(ent.Comp.FallSound, ent);
        _damageable.TryChangeDamage(args.Tripper, ent.Comp.Damage, origin: ent);
        _stun.TryKnockdown(args.Tripper, ent.Comp.Knockdown);
        _popup.PopupEntity(() => Loc.GetString("nc-hazard-pitfall"), args.Tripper, args.Tripper, PopupType.LargeCaution);
    }

    private void OnShockStep(Entity<NCShockTrapComponent> ent, ref StepTriggeredOffEvent args)
    {
        if (TryComp<NCTrapComponent>(ent, out var trap) && trap.Disarmed)
            return;

        _electrocution.TryDoElectrocution(args.Tripper, ent, ent.Comp.ShockDamage, ent.Comp.ShockTime, true);
    }

    #endregion

    #region Blades

    private void UpdateBlades(TimeSpan now)
    {
        var query = EntityQueryEnumerator<NCBladeTrapComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var blade, out var xform))
        {
            if (now < blade.NextSwing || TryComp<NCTrapComponent>(uid, out var trap) && trap.Disarmed)
                continue;

            _mobs.Clear();
            _lookup.GetEntitiesInRange(xform.Coordinates, blade.Reach, _mobs);
            if (!AnyoneAlive(_mobs))
                continue;

            blade.NextSwing = now + blade.Interval;
            _audio.PlayPvs(blade.SwingSound, uid);
            foreach (var mob in _mobs)
            {
                if (!_mobState.IsDead(mob))
                    _damageable.TryChangeDamage(mob.Owner, blade.Damage, origin: uid);
            }
        }
    }

    #endregion

    #region Self-destruct

    private void OnSelfDestructVerbs(Entity<NCSelfDestructComponent> ent, ref GetVerbsEvent<InteractionVerb> args)
    {
        if (!args.CanAccess || !args.CanInteract || ent.Comp.Spent || ent.Comp.DetonatesAt != null)
            return;

        var user = args.User;
        args.Verbs.Add(new InteractionVerb
        {
            Text = Loc.GetString("nc-hazard-self-destruct-arm"),
            Act = () => TryArm(ent.Owner, user),
            Priority = -1,
        });
    }

    /// <summary>Starts the countdown. Whoever arms it had better be fast on their feet.</summary>
    public bool TryArm(Entity<NCSelfDestructComponent?> ent, EntityUid? user)
    {
        if (!Resolve(ent, ref ent.Comp) || ent.Comp.Spent || ent.Comp.DetonatesAt != null)
            return false;

        var now = _timing.CurTime;
        ent.Comp.DetonatesAt = now + ent.Comp.Countdown;
        ent.Comp.NextWarning = now;
        _audio.PlayPvs(ent.Comp.AlarmSound, ent);
        return true;
    }

    private void OnSelfDestructExamined(Entity<NCSelfDestructComponent> ent, ref ExaminedEvent args)
    {
        if (!args.IsInDetailsRange || ent.Comp.Spent)
            return;

        args.PushMarkup(ent.Comp.DetonatesAt is { } at
            ? Loc.GetString("nc-hazard-self-destruct-armed", ("seconds", (int) Math.Max(0, (at - _timing.CurTime).TotalSeconds)))
            : Loc.GetString("nc-hazard-self-destruct-idle"));
    }

    private void OnSelfDestructInteractUsing(Entity<NCSelfDestructComponent> ent, ref InteractUsingEvent args)
    {
        if (args.Handled || ent.Comp.Spent || ent.Comp.DetonatesAt == null ||
            !_tools.HasQuality(args.Used, SharedToolSystem.PulseQuality))
        {
            return;
        }

        // NC: the same multitool work needs electronics.
        if (!_skills.TryUse(NCTechSkills.Electronics, args.Used, args.User))
        {
            args.Handled = true;
            return;
        }

        args.Handled = _tools.UseTool(args.Used, args.User, ent, ent.Comp.DisarmTime, DisarmQualities,
            new NCSelfDestructDisarmDoAfterEvent(), out _);
    }

    private void OnSelfDestructDisarmed(Entity<NCSelfDestructComponent> ent, ref NCSelfDestructDisarmDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled || ent.Comp.Spent)
            return;

        args.Handled = true;
        ent.Comp.DetonatesAt = null;
        _popup.PopupEntity(() => Loc.GetString("nc-hazard-self-destruct-disarmed"), ent, args.User, PopupType.Large);
    }

    private void UpdateSelfDestructs(TimeSpan now)
    {
        var query = EntityQueryEnumerator<NCSelfDestructComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var charge, out var xform))
        {
            if (charge.Spent || charge.DetonatesAt is not { } at)
                continue;

            _mobs.Clear();
            _lookup.GetEntitiesInRange(xform.Coordinates, charge.Radius, _mobs);
            if (now >= charge.NextWarning && now < at)
            {
                charge.NextWarning = now + TimeSpan.FromSeconds(10);
                var seconds = (int) Math.Ceiling((at - now).TotalSeconds);
                foreach (var mob in _mobs)
                {
                    _popup.PopupEntity(() => Loc.GetString("nc-hazard-self-destruct-countdown", ("seconds", seconds)),
                        mob, mob, PopupType.LargeCaution);
                }
            }

            if (now < at)
                continue;

            // Both wings come down: everyone still inside is crushed, whoever armed it included.
            charge.Spent = true;
            charge.DetonatesAt = null;
            _audio.PlayPvs(charge.BlastSound, uid);
            foreach (var mob in _mobs)
            {
                _damageable.TryChangeDamage(mob.Owner, charge.Damage, origin: uid);
                _stun.TryKnockdown(mob.Owner, charge.Knockdown);
                _popup.PopupEntity(() => Loc.GetString("nc-hazard-collapse-hit"), mob, mob, PopupType.LargeCaution);
            }

            if (charge.Rubble is { } rubble)
            {
                var random = new System.Random(uid.Id);
                for (var i = 0; i < charge.RubbleCount; i++)
                {
                    var angle = random.NextDouble() * Math.Tau;
                    var distance = random.NextDouble() * charge.Radius * 0.8;
                    Spawn(rubble, xform.Coordinates.Offset(new System.Numerics.Vector2(
                        (float) (Math.Cos(angle) * distance), (float) (Math.Sin(angle) * distance))));
                }
            }
        }
    }

    #endregion

    #region Disarming

    private void OnTrapExamined(Entity<NCTrapComponent> ent, ref ExaminedEvent args)
    {
        if (args.IsInDetailsRange)
            args.PushMarkup(Loc.GetString(ent.Comp.Disarmed ? "nc-hazard-trap-disarmed" : "nc-hazard-trap-live"));
    }

    private void OnTrapInteractUsing(Entity<NCTrapComponent> ent, ref InteractUsingEvent args)
    {
        if (args.Handled || ent.Comp.Disarmed || !_tools.HasQuality(args.Used, SharedToolSystem.PulseQuality))
            return;

        // NC: disarming a trap with a multitool needs electronics.
        if (!_skills.TryUse(NCTechSkills.Electronics, args.Used, args.User))
        {
            args.Handled = true;
            return;
        }

        args.Handled = _tools.UseTool(args.Used, args.User, ent, ent.Comp.DisarmTime, DisarmQualities,
            new NCTrapDisarmDoAfterEvent(), out _);
    }

    private void OnTrapDisarmed(Entity<NCTrapComponent> ent, ref NCTrapDisarmDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled)
            return;

        args.Handled = true;
        ent.Comp.Disarmed = true;
        _popup.PopupEntity(() => Loc.GetString("nc-hazard-trap-disarm-done"), ent, args.User);
    }

    private void OnControlActivated(Entity<NCTrapControlComponent> ent, ref ActivateInWorldEvent args)
    {
        if (args.Handled || !args.Complex)
            return;

        args.Handled = true;
        if (ent.Comp.Hacked)
        {
            _popup.PopupEntity(() => Loc.GetString("nc-hazard-control-already"), ent, args.User);
            return;
        }

        // NC: hacking a trap network's control panel needs hacking.
        if (!_skills.TryUse(NCTechSkills.Hacking, ent, args.User))
            return;

        if (_doAfter.TryStartDoAfter(new DoAfterArgs(EntityManager, args.User, ent.Comp.HackTime,
                new NCTrapControlHackDoAfterEvent(), ent, ent)
            {
                BreakOnMove = true,
                BreakOnDamage = true,
                NeedHand = true,
            }))
        {
            _popup.PopupEntity(() => Loc.GetString("nc-hazard-control-hacking"), ent, args.User);
        }
    }

    private void OnControlHacked(Entity<NCTrapControlComponent> ent, ref NCTrapControlHackDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled)
            return;

        args.Handled = true;
        ent.Comp.Hacked = true;
        var query = EntityQueryEnumerator<NCTrapComponent>();
        while (query.MoveNext(out _, out var trap))
        {
            if (trap.Network == ent.Comp.Network)
                trap.Disarmed = true;
        }

        _popup.PopupEntity(() => Loc.GetString("nc-hazard-control-hacked"), ent, args.User);
    }

    #endregion
}
