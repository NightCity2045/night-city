# SPDX-FileCopyrightText: 2026 Astro
# SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
# SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

guide-entry-nc-cyberware = Cyberware
guide-entry-nc-cyberware-install = Installing, calibrating, removing
guide-entry-nc-cyberware-service = Power, cooling, repair
guide-entry-nc-cyberware-fabrication = Production and the bench
guide-entry-nc-cyberware-skeletal = Skeletal reinforcement and linear frames
guide-entry-nc-cyberware-dermal = Dermal and subdermal armor
guide-entry-nc-cyberware-internal = Medical implants
guide-entry-nc-cyberware-arms = Cyberarms and arm modules
guide-entry-nc-cyberware-neural = Neural implants
guide-entry-nc-cyberware-optics = Cyberoptics
guide-entry-nc-cyberware-humanity = Humanity and cyberpsychosis
guide-entry-nc-cyberware-autoimplanter = Auto-implanter and starting chrome

## Overview

nc-guide-cyberware-root-h = [head=1]Cyberware[/head]
nc-guide-cyberware-root-intro = Chrome means implants, cyberarms, cyberoptics and armor under the skin. Every piece is a real item: you buy or print it, prepare it on a bench, and a surgeon fits it into the body through the surgical field window. Installed chrome stays in the character's body together with its condition and charge. Every kind of chrome costs [color=#58e6d9]humanity[/color].
nc-guide-cyberware-root-buy = [head=2]Where to get it[/head]
    • The [color=#58e6d9]cyberware store[/color] (cyberware vendomat) sells only peaceful chrome: modular cybereyes, the neural link, the neural chip socket, the biomonitor, the implanted autoinjector, the circulatory assist pump, civilian cyberarms and peaceful arm modules — the tool mount, the surgical module, the hidden compartment and the quick-release wrist.
    • The [color=#58e6d9]black market[/color] sells combat chrome: Sandevistan, Kerenzikov, the Mantis blade, the forearm blade, claws, the monowire, the integrated pistol, the impact hand and subdermal armor. It also sells flatpacks of the implant fabricator and the cyberware workbench.
    • The [color=#58e6d9]implant fabricator[/color] prints everything else: empty frames and parts, the body power bus, muscle and bone lace, linear frames, dermal armor and the surgical tools for chrome.
    Prices are shown in the shop window. Bought chrome is ready to install; printed chrome has to be assembled and prepared on a bench.
nc-guide-cyberware-root-skills = [head=2]Skills[/head]
    • [color=#58e6d9]Cyber surgery[/color] (needs Surgery II) — installing, connection stages, calibration, disconnection, service and removal of implants in the surgical field window.
    • [color=#58e6d9]Surgery II[/color] — bone access (ribs, skull, pelvis) for deep implants, organ separation, amputation and transplants: this is how cyberarms and cybereyes go in.
    • [color=#58e6d9]Cyber technician[/color] — working at the cyberware service bench.
    • [color=#58e6d9]Fabrication[/color] — printing at the implant fabricator.
    • [color=#58e6d9]Diagnostics[/color] — scanners and the "Cyberware" tab.
    Anyone can use installed chrome. The cyberarm panel and cybereye modules are serviced without a skill.
nc-guide-cyberware-root-pages = [head=2]Pages in this section[/head]
    • [textlink="Installing, calibrating, removing" link="NCCyberwareMedicine"] — the general procedure for any implant.
    • [textlink="Power, cooling, repair" link="NCGuideCyberwareService"] — the body battery, overheating, EMP, repairs.
    • [textlink="Production and the bench" link="NCCyberwareProductionGuide"] — printing, assembly, firmware, testing, preparation.
    • [textlink="Skeletal reinforcement and linear frames" link="NCGuideCyberwareSkeletal"] — anchors, connection, load test.
    • [textlink="Dermal and subdermal armor" link="NCDermalArmorGuide"] — mounting, distribution, fixation, check.
    • [textlink="Medical implants" link="NCInternalMedicalGuide"] — the biomonitor and the autoinjector.
    • [textlink="Cyberarms and arm modules" link="NCCyberarmsGuide"] — arm transplant, assembly, modules.
    • [textlink="Neural implants" link="NCGuideCyberwareNeural"] — neural link, Sandevistan, Kerenzikov.
    • [textlink="Cyberoptics" link="NCGuideCyberwareOptics"] — cybereyes, modes, night vision, radar.
    • [textlink="Humanity and cyberpsychosis" link="NCCyberpsychosisGuide"] — the price of chrome and what to do in an episode.
    • [textlink="Auto-implanter and starting chrome" link="NCGuideCyberwareAutoImplanter"] — the event booth and chrome that comes with a job.
    The basics of operating (field window, incision, bleeding, retraction, sutures) are in the [textlink="Surgery" link="NCSurgeryGuide"] section.

## Installing

nc-guide-cyberware-install-h = [head=1]Installing, calibrating, removing[/head]
nc-guide-cyberware-install-tools = [head=2]What you need[/head]
    • The Cyber surgery skill and a patient ready for an operation: pain relief or anesthesia, a clean field — all as in the [textlink="Surgery" link="NCSurgeryGuide"] section.
    • A [color=#58e6d9]multitool[/color] can only "Mount or extract an implant". A [color=#58e6d9]cyberware service probe[/color] can do that and everything else: calibration, disconnection, connection stages. Frame anchors need a [color=#58e6d9]skeletal mounting driver[/color].
    • An implant ready to install: a printed one has "ready to install" in its name.
    Cyberarms and cybereyes go in by transplant, arm modules through the arm panel: see their own pages.
nc-guide-cyberware-install-deps = [head=2]What has to be fitted first[/head]
    • Almost all chrome runs on the [color=#58e6d9]body power bus[/color] with a charged battery. Only dermal armor, muscle and bone lace, the bus itself and the nutritional bioconverter work without power.
    • Sandevistan, Kerenzikov and the neural chip socket work only through a calibrated [color=#58e6d9]neural link[/color].
    • Linear frame Sigma needs one fully integrated muscle and bone lace, Beta needs two.
    • Arm modules go into a cyberarm. The rocket module needs an armored arm with a reinforced drive.
nc-guide-cyberware-install-where = [head=2]Where and how deep[/head]
    The percentage is the working depth in the field window, the layer is in brackets.
    • Chest, 28% ("soft tissue"): Skinweave, subdermal armor (38%), biomonitor.
    • Abdomen, 40% (at least "vascular"): implanted autoinjector.
    • Chest, 50%, through the ribs: thoracic motion radar.
    • Head, 50%, through the skull: neural chip socket.
    • Chest, 68–72% ("cavity"), through the ribs: muscle and bone lace, body power bus, nutritional bioconverter, circulatory assist pump.
    • Head, 74% ("cavity"), through the skull: neural link, Kerenzikov.
    • Chest, 80% ("internal organ"), through the ribs: linear frame, Sandevistan.
    "Through the ribs" and "through the skull" mean: do "Bone access" first (Surgery II).
nc-guide-cyberware-install-steps = [head=2]Installing step by step[/head]
    1. On the "Targeting" doll pick the zone from the list above (not "Automatic").
    2. Take the implant in hand and click the patient with it. If it fits, a message says so and the surgical field window opens. "Does not fit" means the wrong zone, an occupied place, or an implant that does not go there.
    3. Move the implant to your other hand or put it down next to the patient.
    4. Open access in that zone to the required depth, stop the bleeding and retract the edges. For deep implants open the bone.
    5. Take a multitool or a service probe, pick the "Mount or extract an implant" mode and left-click the implant's place in the open window.
    6. Read the message under the field (below) and do what it asks.
    7. Close access: close the bone, irrigate and suture the incision.
nc-guide-cyberware-install-after = [head=2]What the message after mounting means[/head]
    • No message — the implant calibrated itself and works.
    • "Hardware mounted… perform a separate functional test" — calibration is needed (below). You can close access and calibrate later.
    • "Implant mounted. Complete the regional surgical steps…" — the implant has connection stages. A mark "implant — stage" appears in the window in the zone where the stage is done. The order of stages is on the frame, dermal armor and medical implant pages.
    • "Factory preparation required" — the implant was not prepared on a bench, nothing was mounted.
    • "Functional test failed: …" — the implant is in but does not work. The message names the reason: no charge, overheating, EMP, weak neural signal, a missing part.
nc-guide-cyberware-install-calibrate = [head=2]Calibration[/head]
    Needed by every implant with neural control: the neural link, Sandevistan, Kerenzikov, the chip socket, linear frames, cyberarms and arm modules.
    1. Open access to the implant as for mounting. The working depth must be no shallower than the implant.
    2. Service probe, "Functional test and calibration" mode — left-click the implant. If the implant had stages, click in the zone of its first stage: the chest for frames and Sandevistan, the head for the neural link, Kerenzikov and the chip socket.
    3. Calibration spends a little body battery charge. It passes only if every stage is done, there is power, the implant has cooled down and is not knocked out by EMP, all its parts are in place, its condition is at least 50%, and the neural link it depends on is itself calibrated and working.
    Calibration is lost after a new connection stage, a neural disconnection, removal or transplant.
nc-guide-cyberware-install-remove = [head=2]Removal and disconnection[/head]
    1. Make sure no other implant is staged for the operation, otherwise the mode will mount it instead of extracting.
    2. Open access to the implant (for an implant with stages, in the zone of its first stage).
    3. Multitool or probe, "Mount or extract an implant" mode — left-click the implant. It ends up in your hand.
    4. Close access.
    A removed implant loses its connection stages and calibration, and everything except arm modules also loses its factory preparation: prepare it on a bench again before the next install.
    The probe's "Disconnect neural interface" mode leaves the implant in the body but cuts its link to the nervous system. It does not work until calibrated again.

## Service

nc-guide-cyberware-service-h = [head=1]Power, cooling, repair[/head]
nc-guide-cyberware-service-power = [head=2]Power[/head]
    The [color=#58e6d9]body power bus[/color] sits in the chest and holds two batteries: the main one and the [color=#58e6d9]life-support reserve[/color]. The reserve feeds only vital chrome. Any standard battery fits — for example one from the hardware store. If the bus cannot carry the load of all the chrome, some of it gets no power.
    The [color=#58e6d9]nutritional bioconverter[/color] (also the chest) recharges the main battery from nutrition while the character is fed above a protected threshold. It cannot charge an empty slot.
nc-guide-cyberware-service-cell = [head=2]Replacing the body battery[/head]
    1. Open access in the chest to the "cavity" layer and open the ribs — the bus sits at 72%.
    2. Take the battery in your active hand, right-click the patient and choose "Insert main body battery" or "Insert life-support reserve".
    3. To take a battery out, choose "Remove main body battery" or "Remove life-support reserve" in the same menu.
    4. Close the ribs and the incision.
nc-guide-cyberware-service-heat = [head=2]Heat, EMP and blows[/head]
    • Working chrome heats up. An overheated implant weakens, then shuts down, and severe overheating damages it.
    • The [color=#58e6d9]cyberware coolant agent syringe[/color] (sold by the NanoMed Plus) is injected like any medicine: the agent in the blood cools the hottest implants.
    • EMP switches electronics off for a while and can damage the neural interface. Calibration fails until it wears off.
    • Blows and bullets damage the implants under the wound.
nc-guide-cyberware-service-kit = [head=2]Repair inside the body[/head]
    The [color=#58e6d9]cyberware service kit[/color] is a consumable with 10 uses. The cyberware store sells it and the body battery.
    1. Open access to the implant as for calibration.
    2. Take the kit, "Local cyberware service" mode — left-click the implant.
    3. One use repairs the housing, cools it and restores the neural interface, or, if the housing is intact, repairs one damaged part. If there is nothing to repair, the kit is not spent.
    A missing or destroyed part cannot be replaced inside the body: only on the bench.
nc-guide-cyberware-service-bench = [head=2]Repair on the bench[/head]
    This repairs items built from parts. Muscle and bone lace and dermal armor have no parts — only the kit repairs them.
    1. Remove the implant and put it on the cyberware service bench (Cyber technician skill).
    2. Take steel sheets and click the bench with them: every sheet repairs the first damaged node.
    3. Take a destroyed part out through right-click on the bench → "Eject" and insert a new one.
    4. Repairs reset the test and preparation: test the assembly and prepare the item again, then install it.
    Permanent damage lowers the condition ceiling, and nothing repairs above it. Examining the bench shows the condition, the ceiling and the nominal value.
nc-guide-cyberware-service-scan = [head=2]Checking the condition[/head]
    A scanner (Diagnostics skill), "Cyberware" tab: place, condition, power, heat, EMP effects, neural link and unfinished connection stages of every implant.

## Production

nc-guide-cyberware-prod-h = [head=1]Production and the bench[/head]
nc-guide-cyberware-prod-gear = [head=2]Equipment[/head]
    • The [color=#58e6d9]implant fabricator[/color] (Fabrication skill) prints frames, parts, unprepared implants, the power bus, firmware cards, sterile preparation packs, the service probe and the mounting driver. Its board is printed by the circuit imprinter, and building the machine takes 4 manipulators. The black market sells a ready flatpack.
    • The [color=#58e6d9]cyberware service bench[/color] (Cyber technician skill) is built from the construction menu: 12 steel sheets, 4 glass sheets, 6 cables and a screwdriver. The black market has a flatpack.
    • Put a charged battery into the bench: flashing, testing and preparation all spend its charge.
nc-guide-cyberware-prod-assemble = [head=2]An item built from parts[/head]
    This is how neural implants, cybereyes, medical implants, linear frames and arm modules are made.
    1. Take the empty frame and click the bench with it.
    2. Click the bench with the parts one by one — each goes into its own socket. Examining the bench shows which parts are missing.
    3. Click the bench with the standard firmware card.
    4. Right-click the bench → "Test assembly".
    5. Click the bench with a sterile preparation pack and stay next to it while the preparation runs (8 seconds for frame Sigma, 12 for Beta). The pack is used up.
    6. Right-click the bench → "Remove cyberware from bench". The item's name now says "ready to install".
nc-guide-cyberware-prod-simple = [head=2]An item without parts[/head]
    Muscle and bone lace, Skinweave and subdermal armor are printed whole but unprepared.
    1. Put the item on the bench.
    2. Click the bench with a sterile preparation pack and wait until it finishes.
    3. Take the item off the bench.
nc-guide-cyberware-prod-test = [head=2]When the test fails[/head]
    • A required part is missing.
    • The frame or any part is below 90% condition.
    • No firmware was written, or a blocking one was.
    • A medical implant has a controller with the wrong firmware.
    • The item is overheated or still knocked out by EMP.
    • The bench has no battery or too little charge: frame Sigma spends 50 units on the test and as much again on preparation, Beta 150 each.
    Any change of a part, new firmware or a repair resets the test and the preparation.
nc-guide-cyberware-prod-arms = [head=2]Cyberarms and service records[/head]
    A cyberarm frame needs no sterile preparation: assemble it from the actuator, controller, sensor interface, mounting cuff and casing, and it is ready for transplant.
    A blank sheet of paper used on a bench holding an item becomes a service record: serial number, firmware, condition, heat and test result.

## Skeleton

nc-guide-cyberware-skel-h = [head=1]Skeletal reinforcement and linear frames[/head]
nc-guide-cyberware-skel-what = [head=2]What they do[/head]
    • The [color=#58e6d9]Grafted Muscle and Bone Lace[/color] cuts bone trauma by a quarter and removes part of the slowdown from a heavy hardsuit. It needs no power or calibration.
    • The [color=#58e6d9]implanted linear frame Sigma[/color] removes more of the hardsuit slowdown, [color=#58e6d9]Beta[/color] even more. A frame needs power, calibration and integrated lace: one set for Sigma, two for Beta. Under load in a hardsuit it drains charge and heats up.
    Tools: the skeletal mounting driver ("Secure frame anchors" mode) and the service probe ("Integrate graft / connect frame drive", "Frame load test").
nc-guide-cyberware-skel-lace = [head=2]Muscle and bone lace[/head]
    1. Pick the "Chest" zone and stage the lace for the operation.
    2. Open the chest to the "cavity" layer and open the ribs.
    3. "Mount or extract an implant" mode — left-click its place in the chest.
    4. Service probe, "Integrate graft / connect frame drive" mode — left-click the mark "Muscle and bone reinforcement — Integrate torso graft".
    5. In each arm and leg open access to the "vascular" layer (58%) and click that limb's integration mark in the same mode. Limbs go in any order, but after the torso.
    6. Close every access. No calibration is needed.
    A second lace (for Beta) takes the second place in the chest and has its own marks.
nc-guide-cyberware-skel-sigma = [head=2]Frame Sigma[/head]
    Beforehand: the lace is fully integrated, the power bus with a charged battery is in, the frame is assembled and prepared.
    1. Pick the "Chest" zone, stage the frame, open the chest to the "internal organ" layer (80%) and open the ribs.
    2. "Mount or extract an implant" mode — left-click the frame's place.
    3. Mounting driver, "Secure frame anchors" mode — left-click the mark in the chest (spinal anchors).
    4. Groin: access to the "cavity" layer, open the pelvis. Same mode — left-click the mark (pelvic anchors).
    5. Each arm and leg: access to the "vascular" layer, service probe, "Integrate graft / connect frame drive" mode — left-click the mark.
    6. In the chest: service probe, "Functional test and calibration" mode — left-click the frame.
    7. Close the bones and every incision.
nc-guide-cyberware-skel-beta = [head=2]Frame Beta[/head]
    Everything as for Sigma, but reinforced anchors are added between steps 4 and 5: the chest again, "Secure frame anchors" (reinforced spinal anchors), then the groin, "Secure frame anchors" (reinforced pelvic anchors).
    After calibration the frame stays off until it passes a test: in the chest at 80% pick the probe's "Frame load test" mode and click the frame. The test spends body battery charge.
nc-guide-cyberware-skel-errors = [head=2]If a stage does not go through[/head]
    • A mark always shows the next stage in that zone. The tool mode must match it.
    • "Complete the preceding installation stages…" — an earlier stage is not done, or the lace is not integrated.
    • "The attachment structure is… too damaged, displaced or needs fixation" — the bone under the anchor is broken or displaced, or soft tissue and organs are below half integrity. Treat that first.
    • If the limb or bone a stage was connected to is later removed, that stage is reset and calibration has to be redone.

## Dermal armor

nc-guide-cyberware-dermal-h = [head=1]Dermal and subdermal armor[/head]
nc-guide-cyberware-dermal-what = [head=2]What it is[/head]
    • [color=#58e6d9]Skinweave torso[/color] — SP 14 on the chest, abdomen and groin.
    • [color=#58e6d9]Subdermal armor[/color] — SP 22 on the whole body: head, eyes, mouth, torso, arms, hands, legs, feet.
    The body has a single dermal armor place, so only one of the two can be fitted. It needs no power, neural link or calibration, and EMP does not switch it off. It is the innermost armor layer: it adds up with clothing and a vest. Penetrations lower its SP and condition, and removal does not restore them.
    The black market sells subdermal armor. Armor printed at the fabricator is prepared on a bench before installation.
nc-guide-cyberware-dermal-steps = [head=2]Installing step by step[/head]
    Depth: Skinweave 28%, subdermal armor 38%; both are the "soft tissue" layer. Do not open bone.
    1. Pick the "Chest" zone and click the patient with the implant.
    2. Open access to the "soft tissue" layer in the chest, the abdomen and the groin. Stop the bleeding and retract the edges in all three.
    3. Service probe, "Mount dermal implant" mode — left-click the dermal armor place on the right side of the chest.
    4. "Distribute dermal protection" mode — left-click the mark in the chest, then in the abdomen, then in the groin. Strictly in this order.
    5. "Fix dermal matrix" mode — left-click the mark in the chest.
    6. Subdermal armor only: "Check dermal plates" mode — left-click the mark in the chest.
    7. Close all three incisions. Protection switches on after the last stage.
nc-guide-cyberware-dermal-errors = [head=2]If it does not work[/head]
    • "Complete the preceding dermal installation stage" — the order of step 4 was broken.
    • "The regional tissue must be repaired before integration" — the zone is below half integrity. Treat it.
    • To take the armor out: access in the chest, "Mount or extract an implant" mode — left-click it. It is prepared on a bench again before the next install.

## Medical implants

nc-guide-cyberware-internal-h = [head=1]Medical implants[/head]
nc-guide-cyberware-internal-what = [head=2]What they are[/head]
    • The [color=#58e6d9]biomonitor[/color] (chest, 28%) reads oxygen, perfusion, pain and blood volume. The autoinjector's automatic mode and the cybereyes' AR mode work from its readings.
    • The [color=#58e6d9]implanted autoinjector[/color] (abdomen, 40%) injects whatever is loaded in its cartridge into the blood. It does not create medicine.
    • The [color=#58e6d9]circulatory assist pump[/color] (chest, through the ribs) has no stages: it is simply mounted.
    All of them need the body power bus with a charged battery. No neural link or probe calibration is needed.
nc-guide-cyberware-internal-build = [head=2]Assembly[/head]
    The cyberware store sells the biomonitor and the autoinjector ready. A printed housing is assembled on the bench: the biomonitor housing takes a biomonitor controller and medical sensors; the autoinjector housing takes an autoinjector controller and a medical dosing pump. A blank controller or one with basic firmware will not do: the test fails. Then firmware, test and preparation as on the production page.
nc-guide-cyberware-internal-steps = [head=2]Installing step by step[/head]
    1. Pick the zone: "Chest" for the biomonitor, "Abdomen" for the autoinjector. Click the patient with the implant.
    2. Open access: to the "soft tissue" layer for the biomonitor, to the "vascular" layer for the autoinjector. Retract the edges.
    3. "Mount or extract an implant" mode — left-click the implant's place.
    4. Service probe, "Secure medical implant" mode — left-click the implant's mark.
    5. "Connect sensors or delivery line" mode — left-click the mark.
    6. "Check medical connections" mode — left-click the mark.
    7. Close access. After the third stage the implant switches on by itself if it has power.
nc-guide-cyberware-internal-monitor = [head=2]Biomonitor[/head]
    The wearer right-clicks themselves and picks "Biomonitor: read indicators", or presses the "Toggle biomonitor" action button.
nc-guide-cyberware-internal-injector = [head=2]Autoinjector[/head]
    The wearer does everything through the right-click menu on themselves.
    1. Fill a medical implant cartridge (up to 30 units) with medicine using ordinary chemistry glassware.
    2. Holding it, pick "Autoinjector: load held cartridge". The implant's chamber must be empty. You can drain it into an empty cartridge in hand: "Autoinjector: drain into held empty cartridge".
    3. Cycle the settings: dose 1–5 u, interval 30–300 s, cartridge limit 5–30 u, condition (oxygen below, perfusion below, pain above) and threshold 10–90. "Autoinjector: show settings" shows the current ones.
    4. "Autoinjector: inject one dose" injects by hand. "Autoinjector: toggle automatic mode" injects by itself when the condition triggers; it only turns on with a working biomonitor.
    Any settings change and a new load turn automatic mode off. Manual and automatic injections share one limit and interval. Without power there is no injection.

## Cyberarms

nc-guide-cyberware-arms-h = [head=1]Cyberarms and arm modules[/head]
nc-guide-cyberware-arms-what = [head=2]What they are[/head]
    {""}[color=#58e6d9]Civilian[/color] and [color=#58e6d9]armored[/color] cyberarms, left and right. A new arm already has a mechanical hand. It needs the body power bus with a charged battery and calibration; no neural link. The cyberware store sells civilian arms, armored ones are printed.
    A printed arm frame is assembled on the bench from an actuator, a controller, a sensor interface, a mounting cuff and a casing. For the rocket module an armored arm gets a reinforced cyberarm drive instead of the actuator.
nc-guide-cyberware-arms-install = [head=2]Arm transplant[/head]
    1. Amputate the natural arm (Surgery II, the [textlink="Amputation" link="NCSurgeryAmputationGuide"] page).
    2. On the "Targeting" doll pick the missing arm and click the patient with the cyberarm. The side must match.
    3. Attach it by transplant like any limb (the [textlink="Transplants and Prostheses" link="NCSurgeryTransplantGuide"] page).
    4. Take a service probe, right-click the patient → "Open … panel" (2 s), then "Calibrate …" with the arm's name (4 s), then "Close … panel" (2 s).
nc-guide-cyberware-arms-room = [head=2]Modules and room[/head]
    An arm has a hand mount, a wrist socket and forearm bays, with a total module volume of 4. Each kind of module fits only once per arm.
    • Volume 0: quick-release wrist.
    • Volume 1: impact hand, retractable claws, tool mount, surgical module, hidden compartment.
    • Volume 2: forearm blade, monowire, integrated pistol.
    • Volume 3: Mantis blade.
    • Volume 4: rocket module — only an armored arm with a reinforced drive.
nc-guide-cyberware-arms-modules = [head=2]Fitting a module[/head]
    No skill is needed. The module must be ready to install.
    1. Take a service probe, right-click the wearer → "Open … panel" (2 s). While the panel is open, the arm's modules are folded and do not work.
    2. Take the module, right-click the wearer → "Install …: … bay N" (4 s).
    3. Probe again → "Calibrate …" with the module's name (4 s).
    4. "Close … panel" (2 s).
    To take a module out — "Remove …" with the panel open, and it ends up in your hand. The arm's own parts are changed the same way: "Insert part …" and "Remove part …". Moving or taking damage interrupts the work.
    If the arm has a working quick-release wrist, hand modules (impact hand, claws, tool mount, surgical module) are fitted, removed and calibrated without the panel, 1 second each.
nc-guide-cyberware-arms-use = [head=2]Using them[/head]
    Every module gives a "Toggle …" action button. The hand of that arm must be free. The integrated pistol takes a pistol magazine, the rocket module one rocket. The hidden compartment holds items up to small size. The surgical module can incise, stop bleeding, retract tissue and suture.

## Neural implants

nc-guide-cyberware-neural-h = [head=1]Neural implants[/head]
nc-guide-cyberware-neural-what = [head=2]What there is[/head]
    • The [color=#58e6d9]neural link Mk.1[/color] — head, 74%. The base for the rest: without a calibrated neural link they do not work.
    • The [color=#58e6d9]Kerenzikov controller[/color] — head, 74%. Gives a chance to dodge an attack, up to 15%, at most once a second.
    • The [color=#58e6d9]Sandevistan controller[/color] — chest, 80%. A short motor overdrive: 6 seconds, then 30 seconds to recover.
    • The [color=#58e6d9]neural chip socket[/color] — head, 50%. There are no chips for it yet.
    All of them need power and calibration. The neural link is fitted and calibrated first.
nc-guide-cyberware-neural-steps = [head=2]Installing step by step[/head]
    1. Pick the zone: "Head" (neural link, Kerenzikov, chip socket) or "Chest" (Sandevistan). Click the patient with the implant.
    2. Open access to the "cavity" layer ("internal organ" for Sandevistan) and open the skull or the ribs (Surgery II).
    3. "Mount or extract an implant" mode — left-click the implant's place.
    4. Service probe on the implant's mark, in turn: "Secure medical implant", "Connect sensors or delivery line", "Check medical connections".
    5. "Functional test and calibration" mode — left-click the implant.
    6. Close the bone and the incision.
    The head and the brain under the stages must be at least half intact. "Neural signal is too weak" — the neural link is not calibrated, or the implant's own neural interface is damaged.
nc-guide-cyberware-neural-use = [head=2]Using them[/head]
    • Sandevistan is switched on with an action button. Heat and recovery are shown on screen. At 85% heat it switches itself off. Every overdrive adds neural stress.
    • Kerenzikov works by itself while enabled: on your feet, conscious, and not during Sandevistan. Switch it off and on with its action button or in the right-click menu on yourself: "Disable: …" / "Enable: …".
    • "Diagnostics: …" in the right-click menu on yourself shows the implant's heat and recovery.

## Cyberoptics

nc-guide-cyberware-optics-h = [head=1]Cyberoptics[/head]
nc-guide-cyberware-optics-what = [head=2]Modular cybereyes[/head]
    They replace both eyes. The frame holds a controller, a light-sensitive matrix, a neural interface and a power unit, plus three module places and a decorative shell. The cyberware store sells eyes without modules; modules are printed at the fabricator. The eyes need the body power bus.
    They go in as an organ: remove the natural eyes by organ separation, pick the "Eyes" zone, click the patient with the cybereyes and attach them by transplant (Surgery II, the [textlink="Surgery" link="NCSurgeryGuide"] section). Then, with the "Eyes" access still open (the "vessels" layer, 44%), use the cyberware service probe (Cyber surgery) on the eyes for "Secure medical implant", "Connect sensors or delivery line" and "Check medical connections" in turn. Suture the access and check the scanner's "Cyberware" tab.
nc-guide-cyberware-optics-modules = [head=2]Modules[/head]
    • Low-light amplifier — night vision. It needs at least some light around: in complete darkness it does not help.
    • Infrared module — warm living beings within 6 tiles show as marks if nothing stands between you.
    • Telescope module — the view is twice as wide while you stand still.
    • Anti-flash — switched on separately, protects from flashes.
    • Recording module — snapshots into the eye's memory, viewed through "Optical memory".
    • AR module — biomonitor readings over the view. Needs a biomonitor.
    • Radar display — shows the data of the thoracic motion radar.
    Each kind of module fits only once per pair of eyes.
nc-guide-cyberware-optics-swap = [head=2]Changing a module[/head]
    No skill is needed, and it cannot be done on yourself.
    1. Open access in the "Eyes" zone no shallower than the "vascular" layer (44%), retract the edges and stop the bleeding. The field must be clean.
    2. Hold a multitool or a service probe and the module.
    3. Right-click the patient → "Install … in …: Option N" (5 s). To take one out — "Remove … from …".
    4. Close access.
    Eyes outside the body get their modules on the bench, like any assembly.
nc-guide-cyberware-optics-modes = [head=2]Modes and night vision[/head]
    The wearer opens the right-click menu on themselves: there is an "eyes: mode" entry for each installed module, plus "Clear optical modes". Picking a mode again switches it off. A mode loads the eyes: they need power and a normal temperature.
nc-guide-cyberware-optics-radar = [head=2]Thoracic motion radar[/head]
    It goes into the chest at 50% through the ribs, with the same stages as medical implants: "Secure medical implant", "Connect sensors or delivery line", "Check medical connections". It calibrates itself. The "Movement radar" mode switches it on for 5 seconds, then 10 seconds to recharge: within 6 tiles it shows whoever is moving, even behind a wall. A radar shielding panel hides whoever is behind it. There is also a handheld motion radar, switched on in hand.

## Humanity

nc-guide-cyberware-humanity-h = [head=1]Humanity and cyberpsychosis[/head]
nc-guide-cyberware-humanity-what = [head=2]Humanity[/head]
    Everyone has up to 100 humanity. Chrome puts a constant [color=#58e6d9]burden[/color] on it: the humanity limit is 100 minus the burden. A new kind of chrome also takes a one-off amount of humanity when installed. Chrome of one kind in one body part counts once, by the heaviest piece.
    • 0 — medical replacements: cybereyes, cyberheart, circulatory pump.
    • 1 (one-off −2) — neural link, biomonitor, autoinjector, chip socket, thoracic radar.
    • 3 (one-off −6) — cyberarms, arm modules, Skinweave, muscle and bone lace.
    • 8 (one-off −12) — Sandevistan, Kerenzikov.
    • 10 (one-off −16) — subdermal armor, linear frames.
    Examine yourself to see your numbers: humanity, burden and neural stress.
nc-guide-cyberware-humanity-stress = [head=2]Neural stress[/head]
    Stress (0–100) grows from pain not covered by painkillers, shock, overdose, working chrome, overheated chrome under load, Sandevistan overdrive, damage to neural interfaces (EMP, blows) and a burden over 100. The lower the humanity, the faster. Some street drugs take humanity directly.
    Stress falls at rest: good oxygen and perfusion, no shock or pain, chrome not overloaded. The neural stabilizer and help from another person speed it up.
nc-guide-cyberware-humanity-stages = [head=2]Stages[/head]
    Episodes happen only to people with chrome. The risk adds up stress, lost humanity and exhaustion; if it stays high for 8 seconds, the stage goes up.
    • [color=#58e6d9]Overload[/color] — warnings, chrome works fully.
    • [color=#58e6d9]Dissociation[/color] — chrome works at 85%. Phantom footsteps and silhouettes, recognition errors — only you see them. A weapon reflex warning: in 4 seconds a blade may deploy by itself. Disable combat enhancements.
    • [color=#58e6d9]Acute episode[/color] — chrome at 65%, enhanced modes blocked. Lasts no longer than 90 seconds.
    • [color=#58e6d9]Recovery[/color] — 2 minutes with no new episode.
    You always stay in control: the system never shoots or strikes for you. Others examining you see tense, uncoordinated movements.
nc-guide-cyberware-humanity-self = [head=2]Helping yourself[/head]
    1. Get out of danger, treat wounds, relieve pain.
    2. Right-click yourself → "Neural stability". The window has "Disable combat enhancements" (suppresses the reflex for 30 seconds), "Allow grounding assistance" or "Decline grounding assistance", "Reduce visual effects", "Mute phantom sounds".
    3. Rest without using chrome.
nc-guide-cyberware-humanity-help = [head=2]Helping someone else[/head]
    1. Stand right next to a conscious person.
    2. Right-click them → "Help regain orientation".
    3. Stay next to them without moving for 8 seconds.
    This takes away a little stress and holds its growth back for 30 seconds. It can be repeated after a minute. If the person declined help, the entry is not there.
nc-guide-cyberware-humanity-treat = [head=2]Treatment[/head]
    • The [color=#58e6d9]neural stabilizer[/color] suppresses acute stress but does not return humanity.
    • The [color=#58e6d9]neural adaptation restorative[/color] slowly returns humanity up to the limit.
    • The [color=#58e6d9]combined neural support[/color] does both, more weakly.
    Pharmacologists make them (the [textlink="Medicine" link="NCDoctor"] section). An overdose lowers the benefit. Removing chrome raises the limit but not humanity itself: only the restorative brings it back. The scanner shows the real state, whatever you think you see.

## Auto-implanter

nc-guide-cyberware-auto-h = [head=1]Auto-implanter and starting chrome[/head]
nc-guide-cyberware-auto-booth = [head=2]Auto-implanter[/head]
    A sealed booth the administration places at events. No surgeon is needed.
    1. Click the booth. A window opens with a search field and groups: "Neural", "Optics", "Internal systems", "Skeleton and dermal", "Arm modules", "Cyberlimbs".
    2. Pick an implant and press "Install".
    The booth immediately fits the implant into whoever uses it, along with everything it needs: a power bus with a charged body battery, a neural link, muscle and bone lace, a cyberarm (right one first) and a reinforced drive for heavy modules. Connection stages, calibration and the load test are done by themselves. A replaced natural arm or organ is gone. Humanity is paid as usual.
    If it fails, the booth says why: no free place, nothing to replace, the power could not be fitted, or calibration failed.
nc-guide-cyberware-auto-preset = [head=2]Starting chrome[/head]
    Some jobs come with chrome. The Trauma Team Paramedic and the Trauma Team Operative get a linear frame Sigma with everything it needs. It is fitted once per character, after the body loads in the round, and remembered: later rounds do not fit it again.
