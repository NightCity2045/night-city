// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;
using Content.IntegrationTests.Fixtures;
using Content.Server._NC.Identity;
using Content.Server._NC.Skill;
using Content.Server._NC.Vehicle;
using Content.Server._NC.Vehicle.AV.Systems;
using Content.Shared._NC.Identity;
using Content.Shared._NC.Skill;
using Content.Shared._NC.Vehicle.Components;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Mind;
using Content.Shared.Mind.Components;
using Content.Shared.UserInterface;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._NC.Skill;

/// <summary>The transport skills only permit: the driver's seat, the AV pilot console and the gunner console need theirs.</summary>
[TestFixture]
public sealed class NCTransportSkillTest : GameTest
{
    private static readonly ProtoId<NCSkillPrototype> NCDriving = "NCDriving";
    private static readonly ProtoId<NCSkillPrototype> NCAVPilot = "NCAVPilot";
    private static readonly ProtoId<NCSkillPrototype> NCAVGunner = "NCAVGunner";

    private EntityUid SpawnCharacter(EntityCoordinates coords, int profile, params string[] learned)
    {
        var minds = Server.System<SharedMindSystem>();
        var person = SEntMan.SpawnEntity("MobHuman", coords);
        SEntMan.EnsureComponent<MindContainerComponent>(person);
        var mind = minds.CreateMind(null).Owner;
        minds.TransferTo(mind, person);
        SEntMan.EnsureComponent<NCCharacterIdentityComponent>(mind).CharacterId = new NCCharacterId(profile);

        if (learned.Length == 0)
            return person;

        // The progress of a player is bound from their session; the test binds one by hand.
        var skills = Server.System<NCSkillSystem>();
        var type = typeof(NCSkillSystem).GetNestedType("Progress", BindingFlags.NonPublic)!;
        var progress = Activator.CreateInstance(type, new NCCharacterId(profile))!;
        type.GetProperty("Ready")?.SetValue(progress, true);
        type.GetField("Ready")?.SetValue(progress, true);
        var set = (HashSet<string>) type.GetField("Learned")!.GetValue(progress)!;
        foreach (var skill in learned)
            set.Add(skill);
        var bodies = (System.Collections.IDictionary) typeof(NCSkillSystem)
            .GetField("_bodies", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(skills)!;
        bodies[person] = progress;
        return person;
    }

    [Test]
    public async Task TheTransportTreeIsOpenFromTheStartAndGunnerNeedsPiloting()
    {
        await Server.WaitAssertion(() =>
        {
            var prototypes = Server.ResolveDependency<IPrototypeManager>();
            foreach (var id in new[] { "NCDriving", "NCAVPilot", "NCAVGunner" })
            {
                var skill = prototypes.Index<NCSkillPrototype>(id);
                Assert.That(skill.Tree.Id, Is.EqualTo("NCTransport"));
            }

            Assert.That(prototypes.Index<NCSkillPrototype>(NCDriving).Prerequisites, Is.Empty);
            Assert.That(prototypes.Index<NCSkillPrototype>(NCAVPilot).Prerequisites, Is.Empty);
            Assert.That(prototypes.Index<NCSkillPrototype>(NCAVGunner).Prerequisites.Select(p => p.Id),
                Is.EquivalentTo(new[] { "NCAVPilot" }));
        });
    }

    [Test]
    public async Task TheDriverSeatNeedsDrivingButPassengersNeedNothing()
    {
        var map = await Pair.CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var car = SEntMan.SpawnEntity("NCToyotaSupra1996", map.GridCoords);
            if (SEntMan.TryGetComponent<Content.Shared.Lock.LockComponent>(car, out var carLock) && carLock.Locked)
                Server.System<Content.Shared.Lock.LockSystem>().Unlock(car, null, carLock);

            var untrained = SpawnCharacter(map.GridCoords, 900801);
            SEntMan.AddComponent<ActorComponent>(untrained);
            var seats = Server.System<NCVehicleOccupantSystem>();
            Assert.That(seats.TryEnterAny(car, untrained, new[] { "driver", "passenger" }), Is.True,
                "Without driving the next seat is taken.");
            Assert.That(SEntMan.GetComponent<NCVehicleOccupantComponent>(untrained).Seat, Is.EqualTo("passenger"));
            Assert.That(SEntMan.GetComponent<NCVehicleDriveComponent>(car).Driver, Is.Null);
            SEntMan.RemoveComponent<ActorComponent>(untrained);

            var skills = Server.System<NCSkillSystem>();
            var trained = SpawnCharacter(map.GridCoords, 900802, "NCDriving");
            Assert.That(skills.Permits("NCDriving", trained), Is.True);
            Assert.That(skills.Permits("NCDriving", untrained), Is.False);
        });
    }

    [Test]
    public async Task ThePilotConsoleOpensOnlyForPilots()
    {
        var map = await Pair.CreateTestMap();
        EntityUid console = default;
        EntityUid untrained = default;
        EntityUid pilot = default;
        EntityUid mob = default;
        await Server.WaitAssertion(() =>
        {
            console = SEntMan.SpawnEntity("NCAVPilotConsole", map.GridCoords);
            untrained = SpawnCharacter(map.GridCoords, 900811);
            pilot = SpawnCharacter(map.GridCoords, 900812, "NCAVPilot");
            mob = SEntMan.SpawnEntity("MobHuman", map.GridCoords);
        });

        // Let the console's power state settle: an unpowered console refuses everyone.
        await Pair.RunTicksSync(10);

        await Server.WaitAssertion(() =>
        {
            bool Opens(EntityUid user)
            {
                var attempt = new ActivatableUIOpenAttemptEvent(user, true);
                SEntMan.EventBus.RaiseLocalEvent(console, attempt);
                return !attempt.Cancelled;
            }

            Assert.That(Opens(mob), Is.True, "Mindless mobs are not held to skills, so the console itself is open.");
            Assert.That(Opens(pilot), Is.True);
            Assert.That(Opens(untrained), Is.False, "No skill, no flight console.");
        });
    }

    [Test]
    public async Task TheGunnerConsoleNeedsTheGunnerSkill()
    {
        var map = await Pair.CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var console = SEntMan.SpawnEntity("NCAVGunnerConsoleMilitech", map.GridCoords);
            var cannons = Server.System<NCAVCannonSystem>();
            var cannon = (console, SEntMan.GetComponent<Content.Server._NC.Vehicle.AV.Components.NCAVCannonComponent>(console));
            var hands = Server.System<SharedHandsSystem>();

            var untrained = SpawnCharacter(map.GridCoords, 900821);
            var id = SEntMan.SpawnEntity("MilitechOperativeIDCard", map.GridCoords);
            Assert.That(hands.TryPickupAnyHand(untrained, id), Is.True);
            Assert.That(cannons.TryTakeControls(cannon, untrained), Is.False, "Access alone is not enough.");

            var gunner = SpawnCharacter(map.GridCoords, 900822, "NCAVPilot", "NCAVGunner");
            var gunnerId = SEntMan.SpawnEntity("MilitechOperativeIDCard", map.GridCoords);
            Assert.That(hands.TryPickupAnyHand(gunner, gunnerId), Is.True);
            Assert.That(cannons.TryTakeControls(cannon, gunner), Is.True);
        });
    }
}
