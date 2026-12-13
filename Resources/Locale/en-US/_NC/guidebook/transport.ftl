# SPDX-FileCopyrightText: 2026 Astro
# SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
# SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

guide-entry-nc-transport = Transport
guide-entry-nc-transport-driving = Behind the wheel
guide-entry-nc-transport-gearbox = Gearbox
guide-entry-nc-transport-road = Parking, crashes and licence
guide-entry-nc-transport-ownership = Keys and ownership
guide-entry-nc-transport-workshop = Workshop: parts
guide-entry-nc-transport-repair = Repair, fluids and tuning
guide-entry-nc-transport-towing = Towing and the recovery truck
guide-entry-nc-transport-av = AV: flying
guide-entry-nc-transport-avupkeep = AV: upkeep and crashes
guide-entry-nc-transport-avcannon = AV cannon
guide-entry-nc-transport-avemp = Anti-AV EMP emitter

## Section root

nc-guide-transport-root-h = [head=1]Transport[/head]
nc-guide-transport-root-intro = In Night City people drive cars and fly [color=#58e6d9]AVs[/color] (aerodynes). A car is bought at the car dealer or claimed when nobody owns it. AVs belong to Trauma Team and Militech, and there are civilian ones too.
nc-guide-transport-root-skills = [head=2]Skills[/head]
    Skills only permit: without the skill the action simply fails. All of them are open for learning from the start.
    • [color=#58e6d9]Driving[/color] (Transport tree) — take the driver's seat. Passengers need no skill.
    • [color=#58e6d9]AV piloting[/color] (Transport tree) — open the AV pilot console.
    • [color=#58e6d9]AV gunner[/color] (Transport tree, needs AV piloting) — take the controls of an AV's nose cannon.
    • [color=#58e6d9]Vehicle repair[/color] (Technique tree) — work in the car workshop, weld AV lift fans and consoles.
    The skill is the ability; the driving licence and the pilot's licence are the law. You can drive and fly without them, but it is noted.
nc-guide-transport-root-pages = [head=2]Pages in this section[/head]
    {""}[textlink="Behind the wheel" link="NCGuideTransportDriving"] — getting in, starting the car and driving it.
    {""}[textlink="Gearbox" link="NCGuideTransportGearbox"] — manual, automatic and sequential.
    {""}[textlink="Parking, crashes and licence" link="NCGuideTransportRoad"] — what happens on the road.
    {""}[textlink="Keys and ownership" link="NCGuideTransportOwnership"] — keys, registration, deals, theft.
    {""}[textlink="Workshop: parts" link="NCGuideTransportWorkshop"] — equipment, removing and fitting parts.
    {""}[textlink="Repair, fluids and tuning" link="NCGuideTransportRepair"] — repair kits, refuelling, righting a car.
    {""}[textlink="Towing and the recovery truck" link="NCGuideTransportTowing"] — the cable and the flatbed.
    {""}[textlink="AV: flying" link="NCGuideTransportAV"] — shutters, pilot console, take-off and landing.
    {""}[textlink="AV: upkeep and crashes" link="NCGuideTransportAVUpkeep"] — fans, fuel, repair, falling.
    {""}[textlink="AV cannon" link="NCGuideTransportAVCannon"] — the gunner console and firing between levels.
    {""}[textlink="Anti-AV EMP emitter" link="NCGuideTransportAVEmp"] — how to bring an AV down.

## Behind the wheel

nc-guide-transport-driving-h = [head=1]Behind the wheel[/head]
nc-guide-transport-driving-enter = [head=2]Getting in[/head]
    1. Walk up to the car. A locked car opens only with its key.
    2. Open the car's context menu (right click) and choose "Take the driver's seat" or "Take the passenger seat".
    3. Without the [color=#58e6d9]Driving[/color] skill the driver's seat is passed over: you take the next free seat, if there is one.
    The driver gets a dashboard at the bottom of the screen. While you are at the wheel it replaces the inventory and the hotbar, and you see farther than on foot.
nc-guide-transport-driving-key = [head=2]The key[/head]
    A registered car starts only with its own [color=#58e6d9]car key[/color] in hand. With the same key in hand you lock and unlock the car: "Lock" or "Unlock" in the context menu. An unclaimed car starts without a key. More in [textlink="Keys and ownership" link="NCGuideTransportOwnership"].
nc-guide-transport-driving-start = [head=2]Starting the engine[/head]
    1. Manual: put the lever in neutral (the N button on the dashboard) or press the clutch all the way. Automatic: selector in P or N.
    2. Hold the key in your hand.
    3. Press the ignition button on the dashboard. The starter cranks for a few seconds; pressing again cancels the start, and pressing it with the engine running stops it.
    If the start is blocked, a popup tells you why: no key, empty tank, engine or driveline parts missing or disconnected, an overheated engine, a flat battery, or the car is on fire.
nc-guide-transport-driving-controls = [head=2]Controls (default keys)[/head]
    • [bold]W[/bold] — throttle, [bold]S[/bold] — brake.
    • [bold]A[/bold] / [bold]D[/bold] — steer left and right. At speed the steering limits its own lock.
    • [bold]Shift[/bold] — clutch (manual and sequential gearboxes).
    • [bold]Space[/bold] — handbrake, while the key is held.
    • [bold]Arrow keys[/bold] — the gear lever. You can also drag the lever along the gates on the dashboard with the mouse.
    • [bold]R[/bold] — reverse.
    The dashboard also has headlights, horn, seat belt and exit, and the "..." button holds the windshield washer. Cars with a siren get a siren button.
nc-guide-transport-driving-exit = [head=2]Getting out[/head]
    Press the exit button on the dashboard or choose "Exit" in the context menu. You can only get out of a car that is standing or barely rolling, and the door must not be against a wall.

## Gearbox

nc-guide-transport-gearbox-h = [head=1]Gearbox[/head]
nc-guide-transport-gearbox-kinds = There are three kinds of gearbox: a [color=#58e6d9]manual[/color] with an H-gate, an [color=#58e6d9]automatic[/color] with a P–R–N–D–L selector, and a [color=#58e6d9]sequential[/color] one that steps through the gears in order. The lever on the dashboard shows which one the car has. The shift hint on the dashboard tells you when to shift up or down.
nc-guide-transport-gearbox-manual = [head=2]Manual: moving off[/head]
    1. Start the engine in neutral and let it rev.
    2. Press and hold [bold]Shift[/bold] (the clutch).
    3. Move the lever into first gear with the arrow keys.
    4. Hold [bold]W[/bold] and release [bold]Shift[/bold] smoothly.
    5. If the handbrake is on, let go of [bold]Space[/bold].
    The other gears go in the same way: clutch, lever, throttle. Without the clutch a gear goes in only when the revs match; otherwise the lever stays where it was and the gearbox wears. At the limiter the power is cut, and long driving at high revs wears the engine. If the revs fall too low, the engine stalls.
nc-guide-transport-gearbox-reverse = [head=2]Manual: reverse[/head]
    1. Stop and select neutral (the N button).
    2. Hold [bold]Shift[/bold].
    3. Press [bold]R[/bold] (the "Reverse" button) — the reverse latch opens.
    4. With the arrow keys move the lever to the rightmost column and down, into the R gate.
    5. Hold [bold]W[/bold] and release [bold]Shift[/bold] smoothly.
nc-guide-transport-gearbox-automatic = [head=2]Automatic[/head]
    1. Start the engine with the selector in P or N.
    2. Press the [bold]down[/bold] arrow to move the selector to D. The order is P → R → N → D → L; the [bold]up[/bold] arrow goes back.
    3. Throttle is [bold]W[/bold], brake is [bold]S[/bold].
    Reverse is the [bold]R[/bold] key or R on the selector. P and R do not engage while moving. An automatic has no clutch.
nc-guide-transport-gearbox-sequential = [head=2]Sequential gearbox[/head]
    The [bold]up[/bold] arrow shifts up, [bold]down[/bold] shifts down, each time with the clutch [bold]Shift[/bold] held. Reverse is [bold]R[/bold] at low speed, also with the clutch.

## Parking, crashes and licence

nc-guide-transport-road-h = [head=1]Parking, crashes and licence[/head]
nc-guide-transport-road-parking = [head=2]Parking[/head]
    An empty car that has stood still for a second puts its own parking brake on: you cannot shove it with your shoulder. It rolls again when someone takes the wheel, starts the engine, hooks a cable on, or another car crashes into it. The trunk opens only from outside, on a car that is standing and unlocked.
nc-guide-transport-road-rollover = [head=2]Rollover[/head]
    A sharp, sustained turn at speed can roll the car. A handbrake slide does not. An overturned car will not drive: it is put back on its wheels in the workshop with an engine hoist — see [textlink="Repair, fluids and tuning" link="NCGuideTransportRepair"].
nc-guide-transport-road-crash = [head=2]Crashes[/head]
    A hit crumples the zone of the body it lands on: front, side, rear, roof or underbody. You can see the deformation when you examine the car, and the parts behind that zone (engine, radiator, wheels) are damaged too.
    The people inside are thrown about. A fastened seat belt and a deployed airbag take some of the blow off. A hard hit dazes: the driver loses the wheel and the pedals for a while.
    A pedestrian who is hit is injured: the legs at low speed, the torso and head at high speed.
    An overheated engine can catch fire. A burning car will not start until the fire is put out.
nc-guide-transport-road-people = [head=2]Putting someone in or pulling them out[/head]
    Someone you are pulling can be put into a free passenger seat: "Put … in the vehicle" in the context menu, 3 seconds. Someone sitting in a stopped car can be pulled out through an unlocked door: "Pull … out", also 3 seconds.
nc-guide-transport-road-license = [head=2]Driving licence[/head]
    The [color=#58e6d9]Driving[/color] skill is the ability; the [color=#58e6d9]driving licence[/color] is the law. You can take the wheel without a licence, but every drive without one is noted until the end of the round. If the city police arrest you, they add a 200 €$ fine for it: taken from your account on the spot or booked in the fine registry.
    The licence is for good. It is bought at the City Hall licence terminal against your own genuine SIN or CIN card; the price is shown at the terminal. See also [textlink="The city" link="NCGuideCity"].

## Keys and ownership

nc-guide-transport-ownership-h = [head=1]Keys and ownership[/head]
nc-guide-transport-ownership-keys = [head=2]The key[/head]
    A car key is tied to the car itself and keeps fitting it in later rounds. Hold it in your hand to unlock, lock and start the car. When the keys are replaced, every old key stops fitting.
nc-guide-transport-ownership-register = [head=2]Registration[/head]
    A car is registered to a character. One character can own at most 3 cars, counting those waiting for a free delivery pallet. An empty unclaimed car can be registered to yourself: "Register this unclaimed car" in the context menu. The key lands in your hand at once.
nc-guide-transport-ownership-deals = [head=2]Buying and selling[/head]
    New cars are sold at the [color=#58e6d9]car dealer terminal[/color]: the car rolls out onto the nearest free car delivery pallet and the key lands in the buyer's hand. A car can be sold or given to another player by bank transfer through the "Ownership and sale" window. There the owner, key in hand, can also press "Replace keys and revoke old keys" if a key is lost or stolen. Details are in the [textlink="Money" link="NCGuideMoney"] section.
nc-guide-transport-ownership-persist = [head=2]Between rounds[/head]
    A registered car outlives the round with its parts, its contents and where it stood. In the next round it stands in the same place if the map has not changed and the spot is clear; otherwise it waits in line for a free delivery pallet. The car of a character who died or was wiped comes back unclaimed, and no old key fits it.
nc-guide-transport-ownership-theft = [head=2]Theft[/head]
    • A locked car is forced open with a crowbar: "Force the door lock", 30 seconds.
    • An unlocked car with its hood open is started without a key using wirecutters: "Hotwire the ignition", 45 seconds.
    Moving or taking damage interrupts it. The thief does not become the owner: the car stays registered to its owner.

## Workshop: parts

nc-guide-transport-workshop-h = [head=1]Workshop: parts[/head]
nc-guide-transport-workshop-skill = Almost all work on a car needs the [color=#58e6d9]Vehicle repair[/color] skill: parts, the lift, changing fluids, repair kits, tuning, righting. Without it you can only open the hood and pour in fuel. The engine must be off and you must stand outside, next to the car. Parts, fluids, CHOOH2 fuel, tools, repair kits and cables are sold at the car dealer terminal.
nc-guide-transport-workshop-equipment = [head=2]Equipment[/head]
    All the equipment is set on the floor and bolted down with a wrench. It works within 3 m of the car.
    • The [color=#58e6d9]vehicle service lift[/color] raises the car so you can reach the underside, the wheels and the suspension.
    • The [color=#58e6d9]engine hoist[/color] is needed to take out or put in the engine, and to put an overturned car back on its wheels.
    • The [color=#58e6d9]vehicle repair workbench[/color] and the [color=#58e6d9]vehicle tyre changer[/color] take apart, assemble and repair removed assemblies.
    • The [color=#58e6d9]vehicle diagnostic console[/color] gives exact measurements of the parts of the nearest car.
nc-guide-transport-workshop-tools = [head=2]Tools[/head]
    • The [color=#58e6d9]mechanic's toolkit[/color] — a wrench for fasteners and a rough look at parts.
    • The [color=#58e6d9]adjustable torque wrench[/color] — for critical fasteners. Before tightening, set the torque with the "−" and "+" buttons in the workshop window: off by more than 10% and the part does not count as secured.
    • [color=#58e6d9]Automotive fasteners[/color] — hold them in your other hand; each point you tighten uses one unit.
    • Instruments for exact measurements: the [color=#58e6d9]vehicle electronic scanner[/color] (electrics), the [color=#58e6d9]compression and pressure test kit[/color] (mechanics), the [color=#58e6d9]chassis alignment and tread gauge[/color] (running gear, tyres and body).
nc-guide-transport-workshop-window = [head=2]The workshop window[/head]
    1. Stop the engine, get out and stand next to the car.
    2. Choose "Vehicle service" in the car's context menu.
    3. At the top, pick a view: engine bay, cooling, lubrication, fuel system, underside and driveline, steering and hydraulics, body panels, cabin equipment, or one of the wheels.
    4. For the engine bay press "Open / close hood"; for the underside and the wheels press "Raise / lower" — a bolted-down lift must stand nearby.
    5. On the right, pick the operation: work on a point, measure, remove, install, fill or drain.
    Work from the side of the car where the part is — the window tells you. The mouse wheel zooms, holding the right mouse button pans the view.
nc-guide-transport-workshop-remove = [head=2]Removing a part[/head]
    1. In "Work on a point" mode, take the right tool and disconnect all the part's lines.
    2. Undo all its fasteners.
    3. Choose "Remove the part" and click the part.
    A part covered by another is freed first; an assembly that other parts hang on comes off last. The engine comes out only with a bolted-down engine hoist nearby.
nc-guide-transport-workshop-install = [head=2]Fitting a part[/head]
    1. Hold a compatible part in your active hand, choose "Install held part" and click the empty mount.
    2. Hold fasteners in your other hand and the right tool in your active hand, and tighten every bolt in "Work on a point" mode. Where a torque is required, use the torque wrench.
    3. Connect the lines: a part cannot be connected until it is secured.
    The car will not start while a required engine or driveline part is removed or disconnected.
nc-guide-transport-workshop-slots = [head=2]What a car is made of[/head]
    • Engine and starting: engine, starter motor, battery, alternator, wiring harness, engine control unit, ignition coils, fuel pump, filter and tank.
    • Cooling and lubrication: radiator, coolant pump, radiator fan, thermostat, hoses, oil pump and filter.
    • Driveline: gearbox, clutch, propeller shaft, differentials, and on all-wheel-drive cars half shafts and a transfer case.
    • Steering and brakes: steering rack, power steering pump, brake master cylinder, lines, calipers, discs and pads.
    • Each wheel: control arm, spring, damper, hub, rim and tyre.
    • Body and cabin: hood, bumpers, headlamps, horn, washer pump, wiper motor, airbags.
    The car's mass and balance add up from the installed parts.

## Repair, fluids and tuning

nc-guide-transport-repair-h = [head=1]Repair, fluids and tuning[/head]
nc-guide-transport-repair-diagnostics = [head=2]Diagnostics[/head]
    In the workshop window choose "Measure / diagnose" and click a part. The mechanic's toolkit shows only a rough estimate. An exact measurement needs the right instrument in hand or a bolted-down diagnostic console nearby ("Diagnose nearest vehicle" in its context menu). Any work on a part makes the old measurement stale.
nc-guide-transport-repair-kits = [head=2]Repair kits[/head]
    Each kit repairs parts of its own category:
    • [color=#58e6d9]vehicle module repair kit[/color] — mechanics;
    • [color=#58e6d9]electrical repair supplies[/color] — electrics;
    • [color=#58e6d9]running gear rebuild supplies[/color] — running gear;
    • [color=#58e6d9]tyre patch kit[/color] and [color=#58e6d9]tyre repair kit[/color] — tyres.
    A kit is used up in one go and brings a part no higher than its own limit (usually 85%). A badly worn part is better replaced.
nc-guide-transport-repair-howto = [head=2]Repairing a part[/head]
    1. Remove the part from the car.
    2. Take it to a bolted-down vehicle repair workbench or tyre changer (within 3 m).
    3. Hold the kit and use it on the part. Or: put the part into the machine (use it on the machine), open the machine and, in "Repair" mode, click the piece to mend.
    4. Do not move until the work is done.
    A dented body is straightened on the car itself: stand at the damaged side of the stopped car near a bolted-down workbench and use [color=#58e6d9]bodywork repair supplies[/color] on it. Each kit straightens the zone closest to you.
nc-guide-transport-repair-fluids = [head=2]Fuel and fluids[/head]
    1. In the workshop window, pick the view of the system you need.
    2. Hold a container of the right fluid: a CHOOH2 fuel canister, or a bottle of engine oil, coolant, brake fluid, transmission oil, power steering fluid or windshield washer fluid.
    3. Choose "Fill selected circuit" and click the highlighted service port.
    Old fluid is drained into a vehicle fluid drain pan with "Drain selected circuit". Anyone can pour in CHOOH2 fuel; the other fluids and draining need the repair skill.
nc-guide-transport-repair-right = [head=2]Righting an overturned car[/head]
    1. Everyone gets out of the overturned car.
    2. Bolt down an engine hoist next to it.
    3. In the workshop window press "Right vehicle" and stay put until the work is done.
nc-guide-transport-repair-tune = [head=2]Tuning[/head]
    Three setups: [color=#58e6d9]Street[/color] (standard), [color=#58e6d9]Economy[/color] (less power, fuel use and heat) and [color=#58e6d9]Sport[/color] (more power, fuel use and heat).
    1. Open the hood. A bolted-down workbench or tyre changer must stand next to the car.
    2. Hold the chassis alignment and tread gauge.
    3. In the workshop window, under "Bench calibration", pick the setup and press "Calibrate at workbench".

## Towing and the recovery truck

nc-guide-transport-towing-h = [head=1]Towing and the recovery truck[/head]
nc-guide-transport-towing-cable = [head=2]Towing cable[/head]
    1. Both cars must be standing still.
    2. With the cable in your active hand, use it on the car that will pull. That picks the first towing eye; using it on the same car again cancels.
    3. Use the cable on the second car. The cable runs from the first car's rear towing eye to the second car's front one; they must be 0.5 to 6 m apart.
    4. Move off gently: a hard jerk snaps the cable.
    The cable comes off when both cars are standing: "Detach towing cable" in the context menu.
nc-guide-transport-towing-truck = [head=2]Recovery truck[/head]
    The [color=#58e6d9]recovery truck[/color] is a flatbed with a cable winch and tie-down straps. The load is an empty car with its engine off, no heavier than the platform can take.
    1. Park the truck with its rear to the car, facing the same way as the car, and stop its engine.
    2. Use the recovery winch cable (or a towing cable) on the truck first, then on the car.
    3. Choose "Start/stop cable winch" — the winch pulls the car in. It runs off the truck's battery.
    4. When the car is pulled right up and lined up, choose "Load the aligned car onto the platform".
    5. Choose "Secure the car with straps". Until the load is secured the truck will not start.
nc-guide-transport-towing-unload = [head=2]Unloading[/head]
    1. Stop the truck's engine.
    2. Choose "Release the straps".
    3. Choose "Unload the car behind the platform". The space behind the truck must be clear.

## AV: flying

nc-guide-transport-av-h = [head=1]AV: flying[/head]
nc-guide-transport-av-intro = An [color=#58e6d9]AV[/color] (aerodyne) is a small flying hull with a cabin that flies between the levels of the city. There are Trauma Team, Militech and civilian AVs. It is held in the air by lift fans that burn CHOOH2 fuel.
nc-guide-transport-av-shutters = [head=2]Shutters[/head]
    From outside, click the AV's hull with an empty hand (or press [bold]E[/bold]) and all the side shutters open or close together. A Trauma Team AV opens for Trauma Team cards, a Militech AV for Militech cards, a civilian one for anyone. From inside the roof is hidden, and from outside you cannot see into the cabin.
nc-guide-transport-av-console = [head=2]Pilot console[/head]
    1. You need the [color=#58e6d9]AV piloting[/color] skill, or the console will not open.
    2. Click the AV pilot console — the flight console opens and your view turns so the AV's nose points up.
    3. To let go of the controls, close the console window.
nc-guide-transport-av-controls = [head=2]Controls (default keys)[/head]
    • [bold]W[/bold] — forward thrust (the strongest), [bold]S[/bold] — backwards (weaker).
    • [bold]A[/bold] / [bold]D[/bold] — sideways (also weaker).
    • [bold]Q[/bold] / [bold]E[/bold] — turn.
    • [bold]Page Up[/bold] — take off and climb, [bold]Page Down[/bold] — descend.
    An AV flies on momentum: it speeds up and slows down gradually, drifts in turns, and its turning builds up and dies away slowly. Releasing the keys only gently bleeds off speed. Its speed carries over when it changes level.
nc-guide-transport-av-levels = [head=2]Take-off and levels[/head]
    1. Check "Lift capacity" on the panel: the available lift must be more than the required lift.
    2. Hold [bold]Page Up[/bold] — the AV lifts off.
    Climbing takes the AV up to the next level, descending takes it down. You cannot climb if even one tile of floor on the level above lies over the hull. You can only go down to the level below where there is open air under the whole hull and no walls, windows, doors or other AVs on that spot below. Walls, windows, doors and other AVs on your own level are obstacles the AV crashes into.
nc-guide-transport-av-landing = [head=2]Landing[/head]
    1. Find a spot with floor under every tile of the hull and no walls, windows, doors or other AVs.
    2. Come down with short presses of [bold]Page Down[/bold], watching the vertical rate.
    3. If the panel shows "Landing blocked", move to a clear spot.
    Anything low under the hull (lamps, benches, railings) is smashed on landing, and people under it are hurt and shoved out. Touching down faster than 0.9 levels per second is a hard landing and damages every fan.
nc-guide-transport-av-panel = [head=2]Panel and licence[/head]
    The pilot panel shows the height between levels, the vertical rate, lift capacity, fuel, the lift fans (how many work and their average condition) and avionics — see [textlink="AV: upkeep and crashes" link="NCGuideTransportAVUpkeep"].
    The skill is the ability; the [color=#58e6d9]pilot's licence[/color] is the law. Anyone sitting at an AV console without a licence is noted until the end of the round, and if the city police arrest them a 1000 €$ fine is added. The licence is for good and is bought at the City Hall licence terminal.

## AV: upkeep and crashes

nc-guide-transport-avupkeep-h = [head=1]AV: upkeep and crashes[/head]
nc-guide-transport-avupkeep-fans = [head=2]Lift fans[/head]
    Fans wear in flight and from crashes, and their lift drops with their condition. At 200 damage a fan gives no lift, at 260 it falls apart. Fans need power to run.
nc-guide-transport-avupkeep-fuel = [head=2]Fuel[/head]
    The fans burn CHOOH2 from the AV fuel tank — the faster and harder you fly, the more. With an empty tank there is no lift at all. To refuel, take a CHOOH2 fuel canister and use it on the tank: the fuel pours in in portions. The tank does not take kindly to bullets.
nc-guide-transport-avupkeep-avionics = [head=2]Avionics[/head]
    The flight computer sits in the pilot console. When damaged it weakens control, and below half condition it stops stabilising the AV: the hull no longer bleeds off speed and spin by itself.
nc-guide-transport-avupkeep-repair = [head=2]Repair[/head]
    1. You need the [color=#58e6d9]Vehicle repair[/color] skill.
    2. Take a lit welder and use it on a fan, the pilot console or a gunner console.
    3. Stay put: a fan takes 6 seconds to weld, a console 5.
    Welding brings the device back to full condition. A fan that fell apart cannot be welded — it is replaced.
nc-guide-transport-avupkeep-parts = [head=2]Spare parts[/head]
    The weapon fabricator (needs the Fabrication skill) prints flatpacked lift fans, empty AV fuel tanks, pilot consoles, Trauma Team and Militech gunner consoles, and 30 mm ammunition boxes. Unpack a flatpack with a screwdriver on a free tile of the cabin. Fill an empty tank with CHOOH2.
nc-guide-transport-avupkeep-hits = [head=2]Hits on the hull[/head]
    About a third of the damage to the cabin's outer walls, windows and doors goes through — to a lift fan or, less often, to the fuel tank.
nc-guide-transport-avupkeep-crash = [head=2]Crashing[/head]
    If the fans cannot hold the weight (broken, the tank is dry, the power aboard is gone), the AV falls:
    • the hull lurches off its course, spins up and stops answering the controls, and a stall alarm sounds;
    • it falls to the floor of its level, and if there is open air under it, it drops further, one level every 5 seconds;
    • the impact counts as a free fall from the whole height. From 2 levels per second everyone aboard and under the hull is hurt, and the wreck smashes even walls. From 4 levels per second (from about the fourth floor) the AV explodes.
    A collision at more than 5 tiles per second damages a random fan and the avionics; a hard landing damages every fan.

## AV cannon

nc-guide-transport-avcannon-h = [head=1]AV cannon[/head]
nc-guide-transport-avcannon-intro = Trauma Team and Militech AVs carry a 30 mm nose cannon, worked from the [color=#58e6d9]AV gunner console[/color]. You need the [color=#58e6d9]AV gunner[/color] skill (it requires AV piloting) and a crew card: Trauma Team operative or command, or Militech.
nc-guide-transport-avcannon-take = [head=2]Firing[/head]
    1. Free a hand.
    2. Click the gunner console (or press [bold]E[/bold]) — the cannon controls appear in your hand, and the view zooms out to show the AV from outside.
    3. Turn on combat mode.
    4. Click on the target; hold the button and the cannon fires a burst.
    To let go, click the console again or step more than 1.5 tiles away from it. Only one gunner can sit at the console.
nc-guide-transport-avcannon-levels = [head=2]Aimed level[/head]
    Use the cannon controls in hand (the [bold]Z[/bold] key) to change the level: own → below → above → own again. The view moves to the chosen level.
    • Own level: the shell flies from the muzzle towards the point and bursts on the first wall, vehicle or person in the way.
    • Below: the shell passes through open air under the point and bursts on the level below. If there is floor under the point on your level, it bursts there.
    • Above: the shell goes up through open sky over the AV and bursts on the level above.
    A shell flies no farther than 28 tiles.
nc-guide-transport-avcannon-safe = [head=2]Safe distance[/head]
    On its own level the cannon will not fire closer than 3.5 tiles to its own AV's hull: the burst would hit you.
nc-guide-transport-avcannon-ammo = [head=2]Ammunition[/head]
    The cannon holds 90 shells; examine the console to see how many are left. To reload, use a 30 mm ammunition box on the gunner console: the cannon is full again and the whole box is used up, however many shells were left. Boxes are printed at the weapon fabricator.

## Anti-AV EMP emitter

nc-guide-transport-avemp-h = [head=1]Anti-AV EMP emitter[/head]
nc-guide-transport-avemp-intro = A portable emitter that burns out the electronics of passing AVs. It and the massive EMP batteries for it are sold by the black market vendomat and printed at the weapon fabricator (needs the Fabrication skill). The emitter is heavy — it takes both hands to carry.
nc-guide-transport-avemp-setup = [head=2]Setting it up[/head]
    1. Put the emitter on the floor and bolt it down with a wrench.
    2. Load a massive EMP battery: use the battery on the emitter.
    3. Switch the emitter on with the [bold]E[/bold] key. It will not switch on unless bolted down, and it switches off the moment it is unbolted.
    From then on it watches the sky by itself. Its lights and examining it show the state: off, armed, no battery, or charging a pulse.
nc-guide-transport-avemp-range = [head=2]Range[/head]
    50 tiles across — on its own level and up to four levels above. It targets any AV in the air, whoever it belongs to. AVs standing on the ground are left alone.
nc-guide-transport-avemp-pulse = [head=2]The pulse[/head]
    Once it locks onto an AV, the emitter charges for 2.5 seconds (the battery cannot be taken out meanwhile) and fires. The pulse hits every AV in range at that moment: the lift fans and the flight computer burn out completely, the power aboard goes out for 90 seconds, the batteries are drained, and the AV falls as if it had lost all lift. The burnt-out fans and console are welded back afterwards — see [textlink="AV: upkeep and crashes" link="NCGuideTransportAVUpkeep"].
nc-guide-transport-avemp-battery = [head=2]Battery[/head]
    One pulse drains the battery completely: the emitter throws out a spent EMP battery, good only for scrap. Load a fresh one for the next shot.
