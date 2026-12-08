// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Shared._NC.Vehicle.AV.Components;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.Examine;
using Content.Shared.Interaction;
using Content.Shared.Popups;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Containers;

namespace Content.Shared._NC.Vehicle.AV.Systems;

/// <summary>
/// Switching the anti-AV EMP emitter on and off, its status lights and its battery slot. Locking onto AVs and the
/// pulse itself are the server's.
/// </summary>
public abstract partial class SharedNCAVEmpEmitterSystem : EntitySystem
{
    [Dependency] protected SharedAppearanceSystem Appearance = default!;
    [Dependency] protected SharedAudioSystem Audio = default!;
    [Dependency] protected ItemSlotsSystem ItemSlots = default!;
    [Dependency] protected SharedPopupSystem Popup = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<NCAVEmpEmitterComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<NCAVEmpEmitterComponent, ActivateInWorldEvent>(OnActivate);
        SubscribeLocalEvent<NCAVEmpEmitterComponent, AnchorStateChangedEvent>(OnAnchorChanged);
        SubscribeLocalEvent<NCAVEmpEmitterComponent, EntInsertedIntoContainerMessage>(OnBatteryInserted);
        SubscribeLocalEvent<NCAVEmpEmitterComponent, EntRemovedFromContainerMessage>(OnBatteryRemoved);
        SubscribeLocalEvent<NCAVEmpEmitterComponent, ExaminedEvent>(OnExamined);
    }

    private void OnStartup(Entity<NCAVEmpEmitterComponent> ent, ref ComponentStartup args) => UpdateAppearance(ent);

    private void OnActivate(Entity<NCAVEmpEmitterComponent> ent, ref ActivateInWorldEvent args)
    {
        if (args.Handled || !args.Complex)
            return;

        args.Handled = true;
        TryToggle(ent, args.User);
    }

    /// <summary>Switches a bolted-down emitter on or off.</summary>
    public bool TryToggle(Entity<NCAVEmpEmitterComponent> ent, EntityUid? user)
    {
        if (!CanToggle(ent, user))
            return false;

        SetEnabled(ent, !ent.Comp.Enabled);
        Audio.PlayPredicted(ent.Comp.ToggleSound, ent, user);
        if (user != null)
        {
            Popup.PopupEntity(() => Loc.GetString(ent.Comp.Enabled ? "nc-av-emp-armed" : "nc-av-emp-disarmed"),
                ent, user.Value);
        }

        return true;
    }

    public bool CanToggle(Entity<NCAVEmpEmitterComponent> ent, EntityUid? user, bool quiet = false)
    {
        if (ent.Comp.Enabled || Transform(ent).Anchored)
            return true;

        if (!quiet && user != null)
            Popup.PopupEntity(() => Loc.GetString("nc-av-emp-not-anchored"), ent, user.Value);
        return false;
    }

    /// <summary>Arms or disarms the emitter; disarming drops a charging lock.</summary>
    public void SetEnabled(Entity<NCAVEmpEmitterComponent> ent, bool enabled)
    {
        if (!enabled)
            SetCharging(ent, false, TimeSpan.Zero);

        if (ent.Comp.Enabled == enabled)
            return;

        ent.Comp.Enabled = enabled;
        Dirty(ent);
        UpdateAppearance(ent);
    }

    /// <summary>Starts or drops the charge of a pulse; the battery stays locked in while it charges.</summary>
    protected void SetCharging(Entity<NCAVEmpEmitterComponent> ent, bool charging, TimeSpan end)
    {
        if (ent.Comp.Charging == charging && (!charging || ent.Comp.ChargeEnd == end))
            return;

        ent.Comp.Charging = charging;
        ent.Comp.ChargeEnd = charging ? end : TimeSpan.Zero;
        Dirty(ent);
        ItemSlots.SetLock(ent, ent.Comp.BatterySlot, charging);
        UpdateAppearance(ent);
    }

    /// <summary>The massive battery in the slot, if there is one.</summary>
    public EntityUid? GetBattery(Entity<NCAVEmpEmitterComponent> ent)
    {
        return ItemSlots.GetItemOrNull(ent, ent.Comp.BatterySlot);
    }

    public NCAVEmpEmitterState GetState(Entity<NCAVEmpEmitterComponent> ent)
    {
        if (!ent.Comp.Enabled)
            return NCAVEmpEmitterState.Off;
        if (ent.Comp.Charging)
            return NCAVEmpEmitterState.Charging;

        return GetBattery(ent) == null ? NCAVEmpEmitterState.NoBattery : NCAVEmpEmitterState.Armed;
    }

    protected void UpdateAppearance(Entity<NCAVEmpEmitterComponent> ent)
    {
        Appearance.SetData(ent, NCAVEmpEmitterVisuals.State, GetState(ent));
        Appearance.SetData(ent, NCAVEmpEmitterVisuals.Battery, GetBattery(ent) != null);
    }

    private void OnAnchorChanged(Entity<NCAVEmpEmitterComponent> ent, ref AnchorStateChangedEvent args)
    {
        if (!args.Anchored)
            SetEnabled(ent, false);
    }

    private void OnBatteryInserted(Entity<NCAVEmpEmitterComponent> ent, ref EntInsertedIntoContainerMessage args)
    {
        if (args.Container.ID == ent.Comp.BatterySlot)
            UpdateAppearance(ent);
    }

    private void OnBatteryRemoved(Entity<NCAVEmpEmitterComponent> ent, ref EntRemovedFromContainerMessage args)
    {
        if (args.Container.ID != ent.Comp.BatterySlot)
            return;

        SetCharging(ent, false, TimeSpan.Zero);
        UpdateAppearance(ent);
    }

    private void OnExamined(Entity<NCAVEmpEmitterComponent> ent, ref ExaminedEvent args)
    {
        if (!args.IsInDetailsRange)
            return;

        var state = GetState(ent) switch
        {
            NCAVEmpEmitterState.Armed => "nc-av-emp-examine-armed",
            NCAVEmpEmitterState.Charging => "nc-av-emp-examine-charging",
            NCAVEmpEmitterState.NoBattery => "nc-av-emp-examine-no-battery",
            _ => "nc-av-emp-examine-off",
        };
        args.PushMarkup(Loc.GetString(state));
        if (!Transform(ent).Anchored)
            args.PushMarkup(Loc.GetString("nc-av-emp-examine-not-anchored"));
    }
}
