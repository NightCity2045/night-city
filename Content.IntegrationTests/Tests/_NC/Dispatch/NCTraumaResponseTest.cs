// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Content.IntegrationTests.Fixtures;
using Content.Server._NC.Dispatch;
using Content.Server._NC.ZLevels.Core;
using Content.Server.Atmos.Components;
using Content.Server.Atmos.EntitySystems;
using Content.Server.Gravity;
using Content.Shared.Atmos;
using Content.Shared.Gravity;
using Content.Server.Power.Components;
using Content.Shared._NC.ActionResolution;
using Content.Shared._NC.Dispatch;
using Content.Server._NC.Identity;
using Content.Shared._NC.Identity;
using Content.Shared._NC.Medical.Autodoc;
using Content.Shared._NC.Medical.Trauma;
using Content.Shared._NC.Medical.Wounds;
using Content.Shared.Buckle.Components;
using Content.Shared.Damage;
using Content.Shared.FixedPoint;
using Content.Shared.Mind;
using Content.Shared.Mind.Components;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.IntegrationTests.Tests._NC.Dispatch;

[TestFixture]
[TestOf(typeof(NCTraumaResponseSystem))]
[NonParallelizable]
public sealed class NCTraumaResponseTest : GameTest
{
    private static readonly ProtoId<NCTraumaResponsePrototype> DefaultTraumaResponse = "Default";

    public override PoolSettings PoolSettings => new()
    {
        Connected = false,
        Dirty = true,
    };

    /// <summary>
    /// With no Trauma Team player on shift, a subscriber's biomonitor call is answered by the NPC crew: the AV
    /// lands, the crew reaches the patient, the call is closed and the patient ends up in a free autodoc whose
    /// treatment the Platinum plan pays.
    /// </summary>
    [Test]
    public async Task NpcCrewFliesSubscriberToAutodoc()
    {
        var dispatch = Server.System<NCDispatchSystem>();
        var mobState = Server.System<MobStateSystem>();
        var settings = SProtoMan.Index<NCTraumaResponsePrototype>(DefaultTraumaResponse);
        var saved = (settings.FlightShare, settings.MinimumFlight, settings.WalkTimeout, settings.StabiliseTime,
            settings.DepartTime);
        var map = await CreateCityMap();
        EntityUid patient = default;
        EntityUid autodoc = default;

        try
        {
            await Server.WaitAssertion(() =>
            {
                settings.FlightShare = 0f;
                settings.MinimumFlight = TimeSpan.Zero;
                settings.WalkTimeout = TimeSpan.Zero;
                settings.StabiliseTime = TimeSpan.Zero;
                settings.DepartTime = TimeSpan.Zero;

                autodoc = SEntMan.SpawnEntity("NCAutodoc", map.GridCoords.Offset(new Vector2(20, 0)));
                SEntMan.RemoveComponent<ApcPowerReceiverComponent>(autodoc);

                patient = SpawnPerson(map.GridCoords.Offset(new Vector2(2, 0)), 900301);
                Wound(patient);
                dispatch.SetPlan(900301, "Platinum");
                mobState.ChangeMobState(patient, MobState.Critical);
                Assert.That(dispatch.GetIncidents().Count(i => i.Service == NCDispatchSystem.TraumaService),
                    Is.EqualTo(1));
            });

            var rate = Server.ResolveDependency<IGameTiming>().TickRate;
            await Server.WaitRunTicks(rate * 8);

            await Server.WaitAssertion(() =>
            {
                Assert.Multiple(() =>
                {
                    Assert.That(dispatch.GetIncidents().Any(i => i.Service == NCDispatchSystem.TraumaService),
                        Is.False, "The call is closed once the patient is flown away.");
                    Assert.That(SEntMan.GetComponent<BuckleComponent>(patient).BuckledTo, Is.EqualTo(autodoc));
                    Assert.That(SEntMan.GetComponent<NCAutodocComponent>(autodoc).Active, Is.True,
                        "Platinum pays the whole bill, so the treatment starts at once.");
                    Assert.That(SEntMan.EntityQuery<NCTraumaDropshipComponent>().Any(), Is.False,
                        "The AV has left.");
                });

                dispatch.SetPlan(900301, null);
            });
        }
        finally
        {
            (settings.FlightShare, settings.MinimumFlight, settings.WalkTimeout, settings.StabiliseTime,
                settings.DepartTime) = saved;
        }
    }

    /// <summary>
    /// With no autodoc anywhere in the city the crew treats the patient on the spot: the wound is gone and the AV
    /// came down away from the patient.
    /// </summary>
    [Test]
    public async Task NpcCrewTreatsOnTheSpotWithoutAutodocs()
    {
        var dispatch = Server.System<NCDispatchSystem>();
        var mobState = Server.System<MobStateSystem>();
        var transform = Server.System<SharedTransformSystem>();
        var settings = SProtoMan.Index<NCTraumaResponsePrototype>(DefaultTraumaResponse);
        var saved = (settings.FlightShare, settings.MinimumFlight, settings.WalkTimeout, settings.StabiliseTime,
            settings.DepartTime);
        var map = await CreateCityMap();
        EntityUid patient = default;
        var landedFar = false;

        try
        {
            await Server.WaitAssertion(() =>
            {
                settings.FlightShare = 0f;
                settings.MinimumFlight = TimeSpan.Zero;
                settings.WalkTimeout = TimeSpan.Zero;
                settings.StabiliseTime = TimeSpan.Zero;
                settings.DepartTime = TimeSpan.FromSeconds(60);

                foreach (var existing in SEntMan.EntityQuery<NCAutodocComponent>().Select(c => c.Owner).ToList())
                    SEntMan.DeleteEntity(existing);

                patient = SpawnPerson(map.GridCoords.Offset(new Vector2(2, 0)), 900302);
                // The test map has no air: keep the vacuum from wounding the patient while the crew works.
                SEntMan.RemoveComponent<BarotraumaComponent>(patient);
                Wound(patient);
                dispatch.SetPlan(900302, "Platinum");
                mobState.ChangeMobState(patient, MobState.Critical);
            });

            var rate = Server.ResolveDependency<IGameTiming>().TickRate;
            for (var second = 0; second < 60; second++)
            {
                await Server.WaitRunTicks(rate);
                await Server.WaitPost(() =>
                {
                    var patientAt = transform.GetMapCoordinates(patient);
                    foreach (var dropship in SEntMan.EntityQuery<NCTraumaDropshipComponent>().Select(c => c.Owner))
                    {
                        var at = transform.GetMapCoordinates(dropship);
                        if ((at.Position - patientAt.Position).Length() >= settings.LandingMinimum - 0.5f)
                            landedFar = true;
                    }
                });
            }

            await Server.WaitAssertion(() =>
            {
                Assert.Multiple(() =>
                {
                    Assert.That(landedFar, Is.True, "The AV comes down away from the patient.");
                    Assert.That(SEntMan.GetComponent<NCWoundContainerComponent>(patient).Wounds, Is.Empty,
                        "The crew treats the wound on the spot.");
                    Assert.That(dispatch.GetIncidents().Any(i => i.Service == NCDispatchSystem.TraumaService),
                        Is.False);
                });

                dispatch.SetPlan(900302, null);
            });
        }
        finally
        {
            (settings.FlightShare, settings.MinimumFlight, settings.WalkTimeout, settings.StabiliseTime,
                settings.DepartTime) = saved;
        }
    }

    /// <summary>The crew walks up to the patient's side before it starts work, not a few tiles short.</summary>
    [Test]
    public async Task NpcCrewWalksUpToThePatient()
    {
        var dispatch = Server.System<NCDispatchSystem>();
        var mobState = Server.System<MobStateSystem>();
        var transform = Server.System<SharedTransformSystem>();
        var settings = SProtoMan.Index<NCTraumaResponsePrototype>(DefaultTraumaResponse);
        var saved = (settings.FlightShare, settings.MinimumFlight, settings.WalkTimeout, settings.StabiliseTime);
        var map = await CreateCityMap();
        EntityUid patient = default;
        float? closest = null;

        try
        {
            await Server.WaitAssertion(() =>
            {
                settings.FlightShare = 0f;
                settings.MinimumFlight = TimeSpan.Zero;
                // Long enough that the crew is never brought over: it has to walk.
                settings.WalkTimeout = TimeSpan.FromMinutes(5);
                settings.StabiliseTime = TimeSpan.FromMinutes(5);

                Server.System<GravitySystem>().EnableGravity(map.Grid, SEntMan.EnsureComponent<GravityComponent>(map.Grid));
                var moles = new float[Atmospherics.AdjustedNumberOfGases];
                moles[(int) Gas.Oxygen] = 21.824779f;
                moles[(int) Gas.Nitrogen] = 82.10312f;
                Server.System<AtmosphereSystem>().SetMapAtmosphere(map.MapUid, false,
                    new GasMixture(moles, Atmospherics.T20C));

                patient = SpawnPerson(map.GridCoords.Offset(new Vector2(11, 0)), 900303);
                SEntMan.RemoveComponent<BarotraumaComponent>(patient);
                Wound(patient);
                dispatch.SetPlan(900303, "Platinum");
                mobState.ChangeMobState(patient, MobState.Critical);
            });

            var rate = Server.ResolveDependency<IGameTiming>().TickRate;
            for (var second = 0; second < 45 && closest == null; second++)
            {
                await Server.WaitRunTicks(rate);
                await Server.WaitPost(() =>
                {
                    if (!dispatch.GetIncidents().Any(i => i.Service == NCDispatchSystem.TraumaService &&
                                                         i.Status == NCDispatchStatus.OnScene))
                    {
                        return;
                    }

                    var patientAt = transform.GetMapCoordinates(patient).Position;
                    closest = SEntMan.EntityQuery<MetaDataComponent>()
                        .Where(meta => meta.EntityPrototype?.ID.StartsWith("NCMobHumanTraumaNpc") == true)
                        .Select(meta => (transform.GetMapCoordinates(meta.Owner).Position - patientAt).Length())
                        .DefaultIfEmpty(float.MaxValue)
                        .Min();
                });
            }

            await Server.WaitAssertion(() =>
            {
                Assert.That(closest, Is.Not.Null, "The crew reaches the patient on foot.");
                Assert.That(closest, Is.LessThanOrEqualTo(settings.ReachRange + 0.1f),
                    "Someone of the crew stands at the patient's side when the work starts.");
                dispatch.SetPlan(900303, null);
            });
        }
        finally
        {
            (settings.FlightShare, settings.MinimumFlight, settings.WalkTimeout, settings.StabiliseTime) = saved;
        }
    }

    /// <summary>A test map placed in a Z-network, so people on it have city coordinates.</summary>
    private async Task<Robust.UnitTesting.Pool.TestMapData> CreateCityMap()
    {
        var map = await Pair.CreateTestMap();
        await Server.WaitPost(() =>
        {
            var maps = Server.System<SharedMapSystem>();
            var plating = Server.ResolveDependency<ITileDefinitionManager>()["Plating"].TileId;
            for (var x = -4; x <= 26; x++)
            {
                for (var y = -4; y <= 4; y++)
                    maps.SetTile(map.Grid, new Vector2i(x, y), new Tile(plating));
            }

            var zLevels = Server.System<NCZLevelsSystem>();
            var network = zLevels.CreateMapNetwork();
            Assert.That(zLevels.TryAddMapsIntoNetwork(network, new Dictionary<EntityUid, int> { [map.MapUid] = 0 }), Is.True);
        });

        return map;
    }

    private EntityUid SpawnPerson(EntityCoordinates coords, int profile)
    {
        var minds = Server.System<SharedMindSystem>();
        var person = SEntMan.SpawnEntity("MobHuman", coords);
        SEntMan.EnsureComponent<MindContainerComponent>(person);
        var mind = minds.CreateMind(null).Owner;
        minds.TransferTo(mind, person);
        SEntMan.EnsureComponent<NCCharacterIdentityComponent>(mind).CharacterId = new NCCharacterId(profile);
        return person;
    }

    /// <summary>A slash on the left arm, so the autodoc has something to treat.</summary>
    private void Wound(EntityUid body)
    {
        var request = new NCCombatTraumaRequest(
            NCActionResolutionId.New(),
            1,
            1,
            body,
            null,
            null,
            null,
            "NCZoneArmLeft",
            "ArmLeft",
            "SlashingImpact",
            new DamageSpecifier(),
            FixedPoint2.New(6f),
            FixedPoint2.Zero,
            FixedPoint2.New(6f),
            FixedPoint2.Zero,
            Vector2.Zero,
            Vector2.UnitX,
            NCTraumaFlags.ArmorPenetrated,
            0f,
            TimeSpan.Zero);
        var trauma = new NCCombatTraumaRequestedEvent(request);
        SEntMan.EventBus.RaiseLocalEvent(body, ref trauma);
        Assert.That(trauma.Applied, Is.True);
        Assert.That(SEntMan.GetComponent<NCWoundContainerComponent>(body).Wounds, Is.Not.Empty);
    }
}
