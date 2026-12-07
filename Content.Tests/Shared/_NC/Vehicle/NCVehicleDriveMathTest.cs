// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System;
using System.Numerics;
using Content.Shared._NC.Vehicle;
using NUnit.Framework;

namespace Content.Tests.Shared._NC.Vehicle;

[TestFixture]
[TestOf(typeof(NCVehicleDriveMath))]
public sealed class NCVehicleDriveMathTest
{
    [Test]
    public void PedestrianImpactRequiresMovingChassis()
    {
        Assert.That(NCVehicleDamageMath.PedestrianImpact(0, 2.5f, 1), Is.Zero);
        Assert.That(NCVehicleDamageMath.PedestrianImpact(2.5f, 2.5f, 1), Is.Zero);
        Assert.That(NCVehicleDamageMath.PedestrianImpact(4, 2.5f, 0.75f), Is.EqualTo(3));
    }

    [Test]
    public void CircularSteeringCrossesTheAngleSeamAndCanAccumulateSeveralTurns()
    {
        var total = 0f;
        var previous = Vector2.UnitX;
        for (var i = 1; i <= 144; i++)
        {
            var angle = i * MathF.Tau / 48;
            var next = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            total += NCVehicleDriveMath.WheelDragAngle(previous, next);
            previous = next;
        }
        Assert.That(total, Is.EqualTo(3 * MathF.Tau).Within(0.0001f));
        Assert.That(NCVehicleDriveMath.WheelDragAngle(Vector2.UnitY, Vector2.UnitX), Is.EqualTo(-MathF.PI / 2));
        Assert.That(NCVehicleDriveMath.WheelDragAngle(Vector2.Zero, Vector2.UnitX), Is.Zero);
    }

    [Test]
    public void ManualLeverMustCrossNeutralAndCannotMoveSidewaysInGear()
    {
        Assert.That(NCVehicleDriveMath.MoveLever(0, -1, 1, 0, 3), Is.EqualTo((0, -1)));
        Assert.That(NCVehicleDriveMath.MoveLever(0, -1, 0, 1, 3), Is.EqualTo((0, 0)));
        Assert.That(NCVehicleDriveMath.MoveLever(0, 0, 0, 1, 3), Is.EqualTo((0, 1)));
        Assert.That(NCVehicleDriveMath.MoveLever(0, 0, -1, 0, 3), Is.EqualTo((0, 0)));
    }

    [Test]
    public void AccelerationTransfersLoadRearwardWithoutCreatingWeight()
    {
        var moment = new Vector2(0, -2000);
        var front = NCVehicleDriveMath.NormalLoad(new Vector2(1, 1), 4, 4, 0, 10000, moment, 4);
        var rear = NCVehicleDriveMath.NormalLoad(new Vector2(1, -1), 4, 4, 0, 10000, moment, 4);
        Assert.That(front, Is.EqualTo(2000));
        Assert.That(rear, Is.EqualTo(3000));
        Assert.That(2 * (front + rear), Is.EqualTo(10000));
    }

    [TestCase(0f)]
    [TestCase(0.01f)]
    [TestCase(-0.01f)]
    [TestCase(30f)]
    [TestCase(-30f)]
    public void FreeWheelConvergesToRoadSpeed(float roadSpeed)
    {
        var omega = 0f;
        for (var i = 0; i < 2000; i++)
            omega = NCVehicleDriveMath.WheelSpeed(omega, roadSpeed, 0.31f, 1.4f, 0, 0, 5500, 2, 0.005f);
        Assert.That(omega * 0.31f, Is.EqualTo(roadSpeed).Within(0.001f));
    }

    [TestCase(100f)]
    [TestCase(-100f)]
    public void StationaryBrakingDoesNotReverseWheel(float initial)
    {
        var omega = initial;
        for (var i = 0; i < 100; i++)
        {
            var next = NCVehicleDriveMath.WheelSpeed(omega, 0, 0.31f, 1.4f, 0, 2000, 5500, 2, 0.005f);
            Assert.That(Math.Abs(next), Is.LessThanOrEqualTo(Math.Abs(omega)));
            Assert.That(next * initial, Is.GreaterThanOrEqualTo(0));
            omega = next;
        }
        Assert.That(omega, Is.Zero);
    }

    [Test]
    public void CombinedGripPreservesDirectionWithinFrictionCircle()
    {
        var force = NCVehicleDriveMath.LimitGrip(new Vector2(3000, 4000), 1000);
        Assert.That(force.X, Is.EqualTo(600).Within(0.001));
        Assert.That(force.Y, Is.EqualTo(800).Within(0.001));
        Assert.That(NCVehicleDriveMath.LimitGrip(Vector2.Zero, 0), Is.EqualTo(Vector2.Zero));
    }

    [Test]
    public void HandbrakeGripEllipseReducesLateralForceAndPreservesLongitudinalLimit()
    {
        var lateral = NCVehicleDriveMath.LimitGripEllipse(new Vector2(2000, 0), 1000, 0.3f);
        var longitudinal = NCVehicleDriveMath.LimitGripEllipse(new Vector2(0, 2000), 1000, 0.3f);
        Assert.That(lateral.X, Is.EqualTo(300).Within(0.001f));
        Assert.That(longitudinal.Y, Is.EqualTo(1000).Within(0.001f));
    }

    [Test]
    public void TorqueCurveInterpolatesAndClampsEndpoints()
    {
        Vector2[] points = [new(0, 100), new(1000, 200), new(2000, 0)];
        Assert.That(NCVehicleDriveMath.Curve(points, 500), Is.EqualTo(150));
        Assert.That(NCVehicleDriveMath.Curve(points, 1500), Is.EqualTo(100));
        Assert.That(NCVehicleDriveMath.Curve(points, -1), Is.EqualTo(100));
        Assert.That(NCVehicleDriveMath.Curve(points, 3000), Is.Zero);
    }

    [Test]
    public void RolloverRiskRequiresSpeedAndIgnoresHandbrakeDrift()
    {
        Assert.That(NCVehicleDriveMath.IsRolloverRisk(15, 8, 5, 14, 0, 0.1f), Is.True);
        Assert.That(NCVehicleDriveMath.IsRolloverRisk(15, 4, 5, 14, 0, 0.1f), Is.False);
        Assert.That(NCVehicleDriveMath.IsRolloverRisk(15, 8, 5, 14, 0.5f, 0.1f), Is.False);
    }

    [Test]
    public void ControlSequenceRejectsDuplicatesAndAcceptsWraparound()
    {
        Assert.That(NCVehicleControlSystem.Newer(1, 1), Is.False);
        Assert.That(NCVehicleControlSystem.Newer(9, 10), Is.False);
        Assert.That(NCVehicleControlSystem.Newer(0, uint.MaxValue), Is.True);
        Assert.That(NCVehicleControlSystem.Newer(uint.MaxValue, 0), Is.False);
    }

    [Test]
    public void HighRpmWearStartsGraduallyAndIsCapped()
    {
        Assert.That(NCVehicleDriveMath.HighRpmWearMultiplier(6000, 7000, 0.9f, 12), Is.Zero);
        Assert.That(NCVehicleDriveMath.HighRpmWearMultiplier(6650, 7000, 0.9f, 12), Is.EqualTo(0.25f).Within(0.001f));
        Assert.That(NCVehicleDriveMath.HighRpmWearMultiplier(7000, 7000, 0.9f, 12), Is.EqualTo(1).Within(0.001f));
        Assert.That(NCVehicleDriveMath.HighRpmWearMultiplier(14000, 7000, 0.9f, 12), Is.EqualTo(12));
    }

    [Test]
    public void CrashDamageIsProgressiveBelowCatastrophicSpeed()
    {
        Assert.That(NCVehicleDamageMath.ModuleConditionLoss(100000, 10000, 1, 10, 15, 0.45f), Is.EqualTo(0.45f));
        Assert.That(NCVehicleDamageMath.ModuleConditionLoss(100000, 10000, 1, 16, 15, 0.45f), Is.EqualTo(10));
        Assert.That(NCVehicleDamageMath.OccupantTrauma(10, 1, 3, 2.5f, 60), Is.EqualTo(17.5f));
        Assert.That(NCVehicleDamageMath.OccupantTrauma(10, 0.55f * 0.75f, 3, 2.5f, 60), Is.EqualTo(2.8125f));
    }

    [Test]
    public void SteeringLockShrinksWithSpeedToTheGripLimit()
    {
        // Walking pace keeps the full lock; a margin of zero switches the limit off.
        Assert.That(NCVehicleDriveMath.SpeedSteeringLimit(0.8f, 0.3f, 2.2f, 18f, 1.15f), Is.EqualTo(0.8f));
        Assert.That(NCVehicleDriveMath.SpeedSteeringLimit(0.8f, 12, 2.2f, 18f, 0), Is.EqualTo(0.8f));
        // At 10 m/s and 18 m/s^2 of side grip the tightest circle wants about 0.38 rad, plus the margin.
        var limited = NCVehicleDriveMath.SpeedSteeringLimit(0.8f, 10, 2.2f, 18f, 1.15f);
        Assert.That(limited, Is.EqualTo(MathF.Atan(2.2f * 18f / 100f) * 1.15f).Within(1e-5f));
        Assert.That(NCVehicleDriveMath.SpeedSteeringLimit(0.8f, 14, 2.2f, 18f, 1.15f), Is.LessThan(limited));
    }
}
