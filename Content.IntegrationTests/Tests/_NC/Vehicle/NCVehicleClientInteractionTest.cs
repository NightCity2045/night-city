// SPDX-FileCopyrightText: 2026 Astro
// SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
// SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

using System.Threading.Tasks;
using System.Numerics;
using System.Collections.Generic;
using System.Linq;
using Content.Client._NC.Vehicle;
using Content.IntegrationTests.Tests.Interaction;
using Content.Server._NC.Vehicle;
using Content.Shared._NC.Vehicle;
using Content.Shared._NC.Vehicle.Components;
using Robust.Client.UserInterface;
using Robust.Client.Input;
using Robust.Shared.Input;
using Robust.Shared.Map;
using Robust.Shared.Physics.Components;
using Content.Shared.Hands.EntitySystems;
using Robust.Shared.GameObjects;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Localization;
using Robust.Shared.Maths;

namespace Content.IntegrationTests.Tests._NC.Vehicle;

[TestFixture]
public sealed class NCVehicleClientInteractionTest : InteractionTest
{
    // The driver's seat needs the Driving skill; these tests are about the car, not the skill.
    public override async Task DoSetup()
    {
        await base.DoSetup();
        await Server.WaitPost(() => Server.CfgMan.SetCVar(Content.Shared.CCVar.CCVars.NCSkillsEnforced, false));
    }

    protected override string PlayerPrototype => "MobHuman";

    [TestCase(false)]
    [TestCase(true)]
    public async Task IgnitionButtonStartsEngineThroughTheClientPanel(bool registered)
    {
        try
        {
            var car = await SpawnEntity("NCToyotaSupra1996", SEntMan.GetCoordinates(TargetCoords));
            Target = SEntMan.GetNetEntity(car);
            EntityUid key = default;
            await Server.WaitAssertion(() =>
            {
                // Give all four tyres a real road for the subsequent launch, including the run-out area.
                var tiles = new List<(Vector2i, Tile)>();
                for (var x = -5; x <= 5; x++)
                for (var y = -5; y <= 20; y++)
                    tiles.Add((new Vector2i(x, y), new Tile(TileMan[Plating].TileId)));
                MapSystem.SetTiles(MapData.Grid, tiles);
                if (!registered)
                    return;
                Assert.That(Server.System<NCVehicleOwnershipSystem>().TryRegister(car, SPlayer), Is.True);
                var hands = Server.System<SharedHandsSystem>();
                key = hands.EnumerateHeld(SPlayer).Single(uid => SEntMan.HasComponent<NCVehicleKeyComponent>(uid));
                Assert.That(hands.TryDrop(SPlayer, key), Is.True);
            });
            await Server.WaitAssertion(() => Assert.That(Server.System<NCVehicleOccupantSystem>().TryEnter(car, SPlayer), Is.True));
            await RunTicks(5);
            if (registered)
            {
                await ClickControl(GetControlFromField<Button>("Ignition", GetDriverHud()));
                await RunSeconds(1);
                await Server.WaitAssertion(() =>
                {
                    var drive = SEntMan.GetComponent<NCVehicleDriveComponent>(car);
                    Assert.That(drive.EngineRunning || drive.Cranking, Is.False);
                    Assert.That(Server.System<NCVehicleControlSystem>().CanStartEngine(car, SPlayer, out var reason), Is.False);
                    Assert.That(reason, Is.EqualTo((LocId) "nc-vehicle-start-key"));
                });
                await Client.WaitAssertion(() => Assert.That(
                    GetControlFromField<RichTextLabel>("EngineStatus", GetDriverHud()).Text,
                    Is.EqualTo(Client.ResolveDependency<ILocalizationManager>().GetString("nc-vehicle-start-key"))));
                await Server.WaitAssertion(() => Assert.That(Server.System<SharedHandsSystem>().TryPickupAnyHand(SPlayer, key), Is.True));
                await RunTicks(5);
            }
            // Exercise the actual button and predicted BUI delivery, rather than invoking the control system.
            await ClickControl(GetControlFromField<Button>("Ignition", GetDriverHud()));
            await RunSeconds(2);
            await Server.WaitAssertion(() =>
            {
                var drive = SEntMan.GetComponent<NCVehicleDriveComponent>(car);
                Assert.That(drive.EngineRunning, Is.True,
                    $"RPM={drive.EngineRpm}, cranking={drive.Cranking}, assembly={drive.AssemblyReady}, gear={drive.Gear}");
                Assert.That(drive.EngineRpm, Is.GreaterThan(300));
            });
            await Client.WaitAssertion(() => Assert.That(
                CEntMan.GetComponent<NCVehicleDriveComponent>(ToClient(Target.Value)).EngineRunning, Is.True));

            await Client.WaitPost(() =>
            {
                InputManager.KeyDown(new KeyEventArgs(Keyboard.Key.Shift, false, false, false, true, false, 0));
                InputManager.KeyDown(new KeyEventArgs(Keyboard.Key.Left, false, false, false, true, false, 0));
            });
            try
            {
                // The lever rests in the middle gate: left, then up, is first gear.
                await RunTicks(10);
                await Client.WaitPost(() =>
                {
                    InputManager.KeyUp(new KeyEventArgs(Keyboard.Key.Left, false, false, false, false, false, 0));
                    InputManager.KeyDown(new KeyEventArgs(Keyboard.Key.Up, false, false, false, true, false, 0));
                    InputManager.KeyDown(new KeyEventArgs(Keyboard.Key.W, false, false, false, true, false, 0));
                });
                await RunSeconds(1);
                await Client.WaitPost(() => InputManager.KeyUp(new KeyEventArgs(Keyboard.Key.Shift, false, false, false, false, false, 0)));
                await RunSeconds(2);
                await Server.WaitAssertion(() =>
                {
                    var drive = SEntMan.GetComponent<NCVehicleDriveComponent>(car);
                    Assert.That(drive.Gear, Is.EqualTo(1));
                    Assert.That(drive.Clutch, Is.Zero);
                    Assert.That(drive.EngineRunning, Is.True);
                    Assert.That(SEntMan.GetComponent<PhysicsComponent>(car).LinearVelocity.Y, Is.GreaterThan(1));
                });
            }
            finally
            {
                await Client.WaitPost(() =>
                {
                    foreach (var keyCode in new[] { Keyboard.Key.Shift, Keyboard.Key.Left, Keyboard.Key.Up, Keyboard.Key.W })
                        InputManager.KeyUp(new KeyEventArgs(keyCode, false, false, false, false, false, 0));
                });
            }
        }
        catch (Exception error)
        {
            TestContext.Error.WriteLine(error);
            throw;
        }
    }

    [Test]
    public async Task SimultaneousClutchAndGateKeysEngageFirstThroughTheClientPanel()
    {
        var car = await SpawnEntity("NCToyotaSupra1996", SEntMan.GetCoordinates(TargetCoords));
        Target = SEntMan.GetNetEntity(car);
        await Server.WaitAssertion(() => Assert.That(Server.System<NCVehicleOccupantSystem>().TryEnter(car, SPlayer), Is.True));
        await RunTicks(5);
        await Client.WaitAssertion(() =>
        {
            InputManager.KeyDown(new KeyEventArgs(Keyboard.Key.Shift, false, false, false, true, false, 0));
            InputManager.KeyDown(new KeyEventArgs(Keyboard.Key.Left, false, false, false, true, false, 0));
        });
        // The lever rests in the middle gate: left, then up, is first gear, with the clutch held throughout.
        await RunTicks(10);
        await Client.WaitPost(() => InputManager.KeyDown(new KeyEventArgs(Keyboard.Key.Up, false, false, false, true, false, 0)));
        try
        {
            // Hold actual key bindings across frames: this exercises aggregation, BUI delivery and authority.
            await RunTicks(30);
            await Server.WaitAssertion(() =>
            {
                var d = SEntMan.GetComponent<NCVehicleDriveComponent>(car);
                Assert.That(d.Gear, Is.EqualTo(1), $"col={d.LeverColumn} row={d.LeverRow} shift={d.ShiftStatus} pending={d.PendingShift} clutchHeld={d.ClutchHeld} clutch={d.Clutch} driver={d.Driver} lastInput={d.LastInput} auth={d.Authority}");
            });
            await Client.WaitAssertion(() => Assert.That(CEntMan.GetComponent<NCVehicleDriveComponent>(ToClient(Target.Value)).Gear, Is.EqualTo(1)));
        }
        finally
        {
            await Client.WaitPost(() =>
            {
                InputManager.KeyUp(new KeyEventArgs(Keyboard.Key.Up, false, false, false, true, false, 0));
                InputManager.KeyUp(new KeyEventArgs(Keyboard.Key.Left, false, false, false, true, false, 0));
                InputManager.KeyUp(new KeyEventArgs(Keyboard.Key.Shift, false, false, false, false, false, 0));
            });
        }
    }

    [Test]
    public async Task DriverGetsPredictedChassisAndContentOnlySteeringControl()
    {
        var car = await SpawnEntity("NCToyotaSupra1996", SEntMan.GetCoordinates(TargetCoords));
        Target = SEntMan.GetNetEntity(car);
        await Server.WaitAssertion(() => Assert.That(Server.System<NCVehicleOccupantSystem>().TryEnter(car, SPlayer), Is.True));
        await RunTicks(5);
        var clientCar = ToClient(Target.Value);
        await Client.WaitAssertion(() =>
        {
            Assert.That(CEntMan.GetComponent<NCVehicleDriveComponent>(clientCar).Driver, Is.EqualTo(CPlayer));
            Assert.That(CEntMan.GetComponent<PhysicsComponent>(clientCar).Predict, Is.True);
            Assert.That(CUiSys.IsUiOpen(clientCar, NCVehicleUiKey.Driver), Is.True);
        });
        var wheel = GetControlFromField<NCVehicleSteeringWheel>("Steering", GetDriverHud());
        var point = wheel.Size / 2 + new Vector2(40, 0);
        var screen = new ScreenCoordinates(wheel.GlobalPixelPosition + point * wheel.UIScale, wheel.Window!.Id);
        await Client.DoGuiEvent(wheel, new GUIBoundKeyEventArgs(EngineKeyFunctions.UIClick, BoundKeyState.Down,
            screen, true, point, point * wheel.UIScale));
        await Client.WaitAssertion(() => Assert.That(wheel.Held, Is.True));
        await Client.DoGuiEvent(wheel, new GUIBoundKeyEventArgs(EngineKeyFunctions.EscapeMenu, BoundKeyState.Down,
            screen, false, point, point * wheel.UIScale));
        await Client.WaitAssertion(() => Assert.That(wheel.Held, Is.False));
        await Server.WaitAssertion(() =>
        {
            var occupants = Server.System<NCVehicleOccupantSystem>();
            Assert.That(occupants.TryToggleBelt(car, SPlayer), Is.True);
            var drive = SEntMan.GetComponent<NCVehicleDriveComponent>(car);
            drive.PendingShift = NCVehicleDriverAction.GearUp;
            drive.ShiftStatus = NCVehicleShiftStatus.WaitingForClutch;
            Assert.That(occupants.TryExit(car, SPlayer), Is.True);
            Assert.That(drive.PendingShift, Is.Null, "A subsequent driver must not inherit a queued shift.");
        });
        await RunTicks(5);
        await Server.WaitAssertion(() => Assert.That(SEntMan.HasComponent<NCVehicleOccupantComponent>(SPlayer), Is.False,
            "A stationary driver must be able to leave in one action even while belted."));
        await Client.WaitAssertion(() =>
        {
            Assert.That(CEntMan.GetComponent<NCVehicleDriveComponent>(clientCar).Driver, Is.Null);
            Assert.That(CUiSys.IsUiOpen(clientCar, NCVehicleUiKey.Driver), Is.False);
        });
    }

    private NCVehicleDriverHud GetDriverHud()
    {
        var ui = Client.ResolveDependency<IUserInterfaceManager>();
        foreach (var root in new Control[] { ui.StateRoot, ui.ActiveScreen, ui.WindowRoot })
        {
            if (root == null)
                continue;
            var found = FindHud(root);
            if (found != null)
                return found;
        }

        Assert.Fail($"No driver HUD under the state root, the active screen or the window root; UI open on the client: " +
                    $"{CUiSys.IsUiOpen(CEntMan.GetEntity(Target!.Value), NCVehicleUiKey.Driver)}");
        return null!;
    }

    private static NCVehicleDriverHud FindHud(Control parent)
    {
        if (parent is NCVehicleDriverHud hud)
            return hud;
        foreach (var child in parent.Children)
        {
            if (FindHud(child) is { } found)
                return found;
        }

        return null;
    }
}
