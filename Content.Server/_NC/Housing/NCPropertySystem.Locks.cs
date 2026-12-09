// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Shared._NC.Housing;
using Content.Shared.DoAfter;
using Content.Shared.Doors.Components;
using Content.Shared.Doors.Systems;
using Content.Shared.Examine;
using Content.Shared.Interaction;
using Content.Shared.Popups;
using Content.Shared.Verbs;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Random;
using Robust.Shared.Utility;

namespace Content.Server._NC.Housing;

/// <summary>
/// Property door locks. A door is locked or unlocked: a current key card turns the lock from outside, the latch turns
/// it from inside without one, and an unlocked door opens to anybody. A lockpick opens a locked door quietly and
/// slowly; a police ram breaks the lock loudly, and a broken lock stays open until the locks are changed.
/// </summary>
public sealed partial class NCPropertySystem
{
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedDoAfterSystem _doAfter = default!;
    [Dependency] private SharedDoorSystem _doors = default!;

    private static readonly SoundSpecifier LockSound = new SoundPathSpecifier("/Audio/Machines/boltsdown.ogg");
    private static readonly SoundSpecifier UnlockSound = new SoundPathSpecifier("/Audio/Machines/boltsup.ogg");

    private void InitializeLocks()
    {
        SubscribeLocalEvent<NCPropertyDoorComponent, GetVerbsEvent<AlternativeVerb>>(OnDoorVerbs);
        SubscribeLocalEvent<NCPropertyDoorComponent, InteractUsingEvent>(OnDoorInteractUsing);
        SubscribeLocalEvent<NCPropertyDoorComponent, ExaminedEvent>(OnDoorExamined);
        SubscribeLocalEvent<NCPropertyDoorComponent, NCLockpickDoAfterEvent>(OnLockpicked);
        SubscribeLocalEvent<NCPropertyDoorComponent, NCDoorRamDoAfterEvent>(OnRammed);
    }

    /// <summary>A new key version: every door of the property is locked again and a broken lock is replaced.</summary>
    private void ChangeLocks(NCPropertyLease lease)
    {
        lease.KeyVersion++;
        if (!_properties.TryGetValue(lease.PropertyId, out var property))
            return;

        foreach (var (door, _) in property.Doors)
        {
            if (!TryComp<NCPropertyDoorComponent>(door, out var component))
                continue;

            component.Locked = true;
            component.Broken = false;
            component.Blows = 0;
            Dirty(door, component);
        }
    }

    #region Locking

    /// <summary>Whether the user can turn this lock: a current key from outside, the latch from inside.</summary>
    public bool CanToggleLock(EntityUid user, Entity<NCPropertyDoorComponent> door)
    {
        return !door.Comp.Broken &&
               _properties.TryGetValue(door.Comp.PropertyId, out var property) &&
               CanOpen(user, property, door.Comp.DoorKey);
    }

    /// <summary>Locks or unlocks a property door. False when the lock is broken or the user cannot turn it.</summary>
    public bool TrySetLocked(EntityUid user, Entity<NCPropertyDoorComponent> door, bool locked)
    {
        if (!CanToggleLock(user, door))
        {
            _popup.PopupEntity(() => Loc.GetString(door.Comp.Broken ? "nc-property-lock-broken" : "nc-property-lock-no-key"),
                door, user);
            return false;
        }

        if (door.Comp.Locked == locked)
            return false;

        door.Comp.Locked = locked;
        Dirty(door);
        _audio.PlayPvs(locked ? LockSound : UnlockSound, door, AudioParams.Default.WithVolume(-4f));
        _popup.PopupEntity(() => Loc.GetString(locked ? "nc-property-lock-locked" : "nc-property-lock-unlocked"), door, user);
        return true;
    }

    private void OnDoorVerbs(Entity<NCPropertyDoorComponent> ent, ref GetVerbsEvent<AlternativeVerb> args)
    {
        if (!args.CanAccess || !args.CanInteract || !CanToggleLock(args.User, ent))
            return;

        var user = args.User;
        var lockIt = !ent.Comp.Locked;
        args.Verbs.Add(new AlternativeVerb
        {
            Text = Loc.GetString(lockIt ? "nc-property-lock-verb" : "nc-property-unlock-verb"),
            Icon = new SpriteSpecifier.Texture(new ResPath(lockIt
                ? "/Textures/Interface/VerbIcons/lock.svg.192dpi.png"
                : "/Textures/Interface/VerbIcons/unlock.svg.192dpi.png")),
            Act = () => TrySetLocked(user, ent, lockIt),
        });
    }

    private void OnDoorInteractUsing(Entity<NCPropertyDoorComponent> ent, ref InteractUsingEvent args)
    {
        if (args.Handled)
            return;

        if (HasComp<NCPropertyCardComponent>(args.Used))
        {
            args.Handled = true;
            TrySetLocked(args.User, ent, !ent.Comp.Locked);
        }
        else if (TryComp<NCLockpickComponent>(args.Used, out var pick))
        {
            args.Handled = true;
            TryStartLockpick(args.User, ent, (args.Used, pick));
        }
        else if (TryComp<NCDoorRamComponent>(args.Used, out var ram))
        {
            args.Handled = true;
            TryStartRam(args.User, ent, (args.Used, ram));
        }
    }

    private void OnDoorExamined(Entity<NCPropertyDoorComponent> ent, ref ExaminedEvent args)
    {
        if (!args.IsInDetailsRange)
            return;

        args.PushMarkup(Loc.GetString(ent.Comp.Broken
            ? "nc-property-lock-examine-broken"
            : ent.Comp.Locked
                ? "nc-property-lock-examine-locked"
                : "nc-property-lock-examine-unlocked"));
    }

    #endregion

    #region Breaking in

    /// <summary>Starts picking a locked door. False when there is nothing to pick or the attempt cannot start.</summary>
    public bool TryStartLockpick(EntityUid user, Entity<NCPropertyDoorComponent> door, Entity<NCLockpickComponent> pick)
    {
        if (!IsSecured(door))
        {
            _popup.PopupEntity(() => Loc.GetString("nc-property-break-not-locked"), door, user);
            return false;
        }

        var started = _doAfter.TryStartDoAfter(new DoAfterArgs(EntityManager, user, pick.Comp.Time,
            new NCLockpickDoAfterEvent(), door, door, pick)
        {
            BreakOnMove = true,
            BreakOnDamage = true,
            NeedHand = true,
        });
        if (started)
        {
            _audio.PlayPvs(pick.Comp.Sound, door, AudioParams.Default.WithVolume(-8f).WithMaxDistance(3f));
            _popup.PopupEntity(() => Loc.GetString("nc-property-lockpick-start"), door, user);
        }

        return started;
    }

    private void OnLockpicked(Entity<NCPropertyDoorComponent> ent, ref NCLockpickDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled || args.Used is not { } used ||
            !TryComp<NCLockpickComponent>(used, out var pick))
        {
            return;
        }

        args.Handled = true;
        if (!IsSecured(ent))
            return;

        if (_random.Prob(Math.Clamp(pick.SuccessChance, 0f, 1f)))
        {
            ent.Comp.Locked = false;
            Dirty(ent);
            ReleaseBolts(ent);
            _audio.PlayPvs(UnlockSound, ent, AudioParams.Default.WithVolume(-8f).WithMaxDistance(3f));
            _popup.PopupEntity(() => Loc.GetString("nc-property-lockpick-done"), ent, args.User);
            return;
        }

        if (_random.Prob(Math.Clamp(pick.BreakChance, 0f, 1f)))
        {
            _popup.PopupEntity(() => Loc.GetString("nc-property-lockpick-snapped"), ent, args.User, PopupType.MediumCaution);
            QueueDel(used);
            return;
        }

        _popup.PopupEntity(() => Loc.GetString("nc-property-lockpick-failed"), ent, args.User);
    }

    /// <summary>Starts ramming a locked door. False when the lock is already open or broken.</summary>
    public bool TryStartRam(EntityUid user, Entity<NCPropertyDoorComponent> door, Entity<NCDoorRamComponent> ram)
    {
        if (!IsSecured(door))
        {
            _popup.PopupEntity(() => Loc.GetString("nc-property-break-not-locked"), door, user);
            return false;
        }

        return _doAfter.TryStartDoAfter(new DoAfterArgs(EntityManager, user, ram.Comp.BlowTime,
            new NCDoorRamDoAfterEvent(), door, door, ram)
        {
            BreakOnMove = true,
            BreakOnDamage = true,
            NeedHand = true,
        });
    }

    private void OnRammed(Entity<NCPropertyDoorComponent> ent, ref NCDoorRamDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled || args.Used is not { } used ||
            !TryComp<NCDoorRamComponent>(used, out var ram))
        {
            return;
        }

        args.Handled = true;
        if (ent.Comp.Broken)
            return;

        ent.Comp.Blows++;
        if (ent.Comp.Blows < ram.Blows)
        {
            _audio.PlayPvs(ram.BlowSound, ent, AudioParams.Default.WithVolume(4f).WithMaxDistance(20f));
            _popup.PopupEntity(() => Loc.GetString("nc-property-ram-blow"), ent, PopupType.LargeCaution);
            args.Repeat = true;
            return;
        }

        ent.Comp.Broken = true;
        ent.Comp.Locked = false;
        Dirty(ent);
        ReleaseBolts(ent);
        _audio.PlayPvs(ram.BreakSound, ent, AudioParams.Default.WithVolume(4f).WithMaxDistance(20f));
        _popup.PopupEntity(() => Loc.GetString("nc-property-ram-broken"), ent, PopupType.LargeCaution);
    }

    /// <summary>Whether a break-in has something to open: the property lock is shut or the airlock bolts are down.</summary>
    private bool IsSecured(Entity<NCPropertyDoorComponent> door)
    {
        return door.Comp.Locked && !door.Comp.Broken || _doors.IsBolted(door);
    }

    /// <summary>A picked or rammed door gives up its bolts too.</summary>
    private void ReleaseBolts(EntityUid door)
    {
        if (TryComp<DoorBoltComponent>(door, out var bolts))
            _doors.TrySetBoltDown((door, bolts), false);
    }

    #endregion
}
