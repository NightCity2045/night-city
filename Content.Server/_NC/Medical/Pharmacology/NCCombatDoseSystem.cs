// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using Content.Server._NC.Combat.Damage;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Systems;
using Content.Shared.Popups;
using Robust.Server.Audio;
using Robust.Shared.Random;

namespace Content.Server._NC.Medical.Pharmacology;

/// <summary>
/// Gangers and corporate guards dose themselves in a fight: hit, they may jam in the drug they carry and fight on
/// with what it does to a body. Only living NPCs dose; the unused dose stays on the body to be looted.
/// </summary>
public sealed partial class NCCombatDoseSystem : EntitySystem
{
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private AudioSystem _audio = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private NCPharmacologySystem _pharmacology = default!;
    [Dependency] private SharedPopupSystem _popup = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<NCCombatDoseComponent, NCCombatImpactConfirmedEvent>(OnImpactConfirmed);
        SubscribeLocalEvent<NCCombatDoseComponent, MobStateChangedEvent>(OnMobStateChanged);
    }

    private void OnImpactConfirmed(Entity<NCCombatDoseComponent> ent, ref NCCombatImpactConfirmedEvent args)
    {
        if (ent.Comp.Charges <= 0 || !_random.Prob(Math.Clamp(ent.Comp.Chance, 0f, 1f)))
            return;

        TryDose((ent, ent.Comp));
    }

    /// <summary>Uses one carried dose. False when none is left, the body is down or the drug does not take.</summary>
    public bool TryDose(Entity<NCCombatDoseComponent?> ent)
    {
        if (!Resolve(ent, ref ent.Comp, false) || ent.Comp.Charges <= 0 || !_mobState.IsAlive(ent))
            return false;

        if (!_pharmacology.ApplyDose(ent, ent.Comp.Drug, ent.Comp.Concentration).Accepted)
            return false;

        ent.Comp.Charges--;
        _audio.PlayPvs(ent.Comp.Sound, ent);
        _popup.PopupEntity(
            () => Loc.GetString("nc-combat-dose-injects", ("user", Content.Shared.IdentityManagement.Identity.Entity(ent, EntityManager))),
            ent,
            PopupType.MediumCaution);
        return true;
    }

    private void OnMobStateChanged(Entity<NCCombatDoseComponent> ent, ref MobStateChangedEvent args)
    {
        if (args.NewMobState != MobState.Dead || ent.Comp.DroppedItem is not { } item)
            return;

        var coordinates = Transform(ent).Coordinates;
        for (var i = 0; i < ent.Comp.Charges; i++)
        {
            if (_random.Prob(Math.Clamp(ent.Comp.DropChance, 0f, 1f)))
                Spawn(item, coordinates);
        }
        ent.Comp.Charges = 0;
    }
}
