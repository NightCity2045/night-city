// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using System.Linq;
using System.Numerics;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Server._NC.Combat.Morale;
using Content.Server._NC.Combat.Stagger;
using Content.Shared._NC.Medical.Function;
using Content.Shared._NC.Medical.Physiology;
using Content.Shared.ActionBlocker;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Systems;
using Content.Shared.Weapons.Ranged.Components;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;

namespace Content.IntegrationTests.Tests._NC.Combat;

/// <summary>Wounds get in the way of fighting, and street NPCs fall back, run or surrender when they break.</summary>
[TestFixture]
public sealed class NCWoundedCombatTest : GameTest
{
    [SidedDependency(Side.Server)] private SharedNCBodyFunctionSystem _function = default!;
    [SidedDependency(Side.Server)] private ActionBlockerSystem _blocker = default!;
    [SidedDependency(Side.Server)] private SharedHandsSystem _hands = default!;
    [SidedDependency(Side.Server)] private SharedMapSystem _maps = default!;
    [SidedDependency(Side.Server)] private NCHitStaggerSystem _stagger = default!;
    [SidedDependency(Side.Server)] private NCMoraleSystem _morale = default!;
    [SidedDependency(Side.Server)] private MobStateSystem _mobState = default!;

    private static readonly NCBodyFunctionAggregate Healthy = new(1f, 1f, 1f, 1f, 1f, 1f);

    [Test, RunOnSide(Side.Server)]
    public void FailingWeaponHandStopsAttacks()
    {
        var body = Spawn("MobHuman", Coords());
        Assert.That(_blocker.CanAttack(body), Is.True);

        _function.SetAggregate(body, Healthy with { LeftGrip = 0.05f, RightGrip = 0.05f });
        Assert.That(_blocker.CanAttack(body), Is.False);

        _function.SetAggregate(body, Healthy);
        Assert.That(_blocker.CanAttack(body), Is.True);
    }

    [Test, RunOnSide(Side.Server)]
    public void OverwhelmingPainStopsAttacksButSeverePainDoesNot()
    {
        var body = Spawn("MobHuman", Coords());
        _function.SetAggregate(body, Healthy with { Steadiness = 0.2f });
        Assert.That(_blocker.CanAttack(body), Is.False);

        _function.SetAggregate(body, Healthy with { Steadiness = 0.68f });
        Assert.That(_blocker.CanAttack(body), Is.True);
    }

    [Test, RunOnSide(Side.Server)]
    public void ShakingWidensSpreadAndSlowsFire()
    {
        var coords = Coords();
        var body = Spawn("MobHuman", coords);
        var gun = Spawn("NCWeaponPistolStreetmaster", coords);
        Assert.That(_hands.TryPickupAnyHand(body, gun), Is.True);
        var component = SComp<GunComponent>(gun);
        var spread = component.MaxAngleModified.Theta;
        var rate = component.FireRateModified;

        _function.SetAggregate(body, Healthy with { Steadiness = 0.5f });
        Assert.That(component.MaxAngleModified.Theta, Is.GreaterThan(spread * 2));
        Assert.That(component.FireRateModified, Is.LessThan(rate));

        _hands.TryDrop(body, gun);
        Assert.That(component.MaxAngleModified.Theta, Is.EqualTo(spread).Within(1e-6));
    }

    [Test, RunOnSide(Side.Server)]
    public void HeavyHitMakesTheBodyFlinch()
    {
        var body = Spawn("MobHuman", Coords());
        Assert.That(_stagger.TryStagger(body, 3f), Is.False);
        Assert.That(_blocker.CanAttack(body), Is.True);

        Assert.That(_stagger.TryStagger(body, 25f), Is.True);
        Assert.That(_blocker.CanAttack(body), Is.False, "a heavy hit stops attacks for a moment");
        Assert.That(_function.CanFight(body, out _, ignoreFlinch: true), Is.True);
    }

    [Test, RunOnSide(Side.Server)]
    public void HurtGangerFallsBackThenSurrendersAndDropsTheGun()
    {
        var coords = Coords();
        var ganger = Spawn("NCMobHumanGangTygerClawsGanger", coords);
        var morale = Morale(ganger);
        var physiology = SComp<NCPhysiologyComponent>(ganger);
        Assert.That(morale.Comp.State, Is.EqualTo(NCMoraleState.Steady));

        physiology.PainLevel = NCPainLevel.Severe;
        _morale.UpdateMorale(morale);
        Assert.That(morale.Comp.State, Is.EqualTo(NCMoraleState.Retreating));

        var knife = Spawn("CombatKnife", coords);
        foreach (var held in _hands.EnumerateHeld(ganger).ToArray())
            _hands.TryDrop(ganger, held);
        Assert.That(_hands.TryPickupAnyHand(ganger, knife), Is.True);

        physiology.PainLevel = NCPainLevel.Excruciating;
        physiology.ShockStage = NCShockStage.Compensated;
        _morale.UpdateMorale(morale);
        Assert.That(morale.Comp.State, Is.EqualTo(NCMoraleState.Surrendered));
        Assert.That(_hands.IsHolding(ganger, knife), Is.False, "the weapon is thrown down");
        Assert.That(_blocker.CanAttack(ganger), Is.False);
        Assert.That(_hands.TryPickupAnyHand(ganger, knife), Is.False, "a surrendered NPC does not rearm");

        physiology.PainLevel = NCPainLevel.None;
        physiology.ShockStage = NCShockStage.None;
        _morale.UpdateMorale(morale);
        Assert.That(morale.Comp.State, Is.EqualTo(NCMoraleState.Surrendered), "breaking is for good");
    }

    [Test, RunOnSide(Side.Server)]
    public void MaelstromRunsInsteadOfSurrendering()
    {
        var ganger = Spawn("NCMobHumanGangMaelstromGanger", Coords());
        var morale = Morale(ganger);
        var physiology = SComp<NCPhysiologyComponent>(ganger);
        physiology.PainLevel = NCPainLevel.Excruciating;
        _morale.UpdateMorale(morale);
        Assert.That(morale.Comp.State, Is.EqualTo(NCMoraleState.Retreating), "Maelstrom keeps shooting through pain");

        physiology.ShockStage = NCShockStage.Moderate;
        physiology.PainLevel = NCPainLevel.Overwhelming;
        _morale.UpdateMorale(morale);
        Assert.That(morale.Comp.State, Is.EqualTo(NCMoraleState.Fleeing));
    }

    [Test, RunOnSide(Side.Server)]
    public void FallenAlliesShakeTheGang()
    {
        var coords = Coords();
        var first = Spawn("NCMobHumanGangBozosGanger", coords);
        var second = Spawn("NCMobHumanGangBozosGanger", coords.Offset(new Vector2(1, 0)));
        var stranger = Spawn("NCMobHumanGangMaelstromGanger", coords.Offset(new Vector2(0, 1)));

        _mobState.ChangeMobState(first, MobState.Critical);
        Assert.That(Morale(second).Comp.AlliesDown, Is.EqualTo(1));
        Assert.That(Morale(stranger).Comp.AlliesDown, Is.Zero, "another gang does not care");
    }

    /// <summary>Street NPCs plan with the morale-aware HTN without errors while facing a hostile.</summary>
    [Test]
    public async Task StreetNpcPlansWithMorale()
    {
        var map = await Pair.CreateTestMap();
        await Server.WaitPost(() =>
        {
            var ganger = SEntMan.SpawnEntity("NCMobHumanGangTygerClawsGanger", map.GridCoords);
            SEntMan.SpawnEntity("NCMobHumanGangMaelstromGanger", map.GridCoords.Offset(new Vector2(2, 0)));
            SComp<NCPhysiologyComponent>(ganger).PainLevel = NCPainLevel.Severe;
        });
        await RunTicksSync(120);
    }

    private Entity<NCMoraleComponent> Morale(EntityUid uid) => (uid, SComp<NCMoraleComponent>(uid));

    private EntityUid Spawn(string prototype, EntityCoordinates coords) => SEntMan.SpawnEntity(prototype, coords);

    private EntityCoordinates Coords()
    {
        _maps.CreateMap(out var map);
        return new EntityCoordinates(_maps.GetMap(map), Vector2.Zero);
    }
}
