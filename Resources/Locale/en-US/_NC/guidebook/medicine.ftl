# SPDX-FileCopyrightText: 2026 Astro
# SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
# SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

# Medicine section of the guidebook. Pages: Resources/ServerInfo/Guidebook/_NC/Medical/.

## Root

nc-guide-med-root-h = [head=1]Medicine[/head]
nc-guide-med-root-intro = Bodies in Night City are modelled honestly: every wound has a place, a depth and a bleeding source, every bone is broken or not, every organ does its own job. Drugs act by their concentration in the blood. You can treat anywhere, but a clinic is easier and safer.
nc-guide-med-root-order = [head=2]Order of care[/head]
    1. Stop heavy external bleeding.
    2. Check breathing, blood, perfusion and heart rhythm.
    3. If the heart has stopped: chest compressions and the defibrillator.
    4. Scan: a handheld analyzer on site, a full scan at the clinic.
    5. Replace blood and fluid.
    6. Dress wounds and splint fractures.
    7. Do the operation needed or put the patient in an autodoc.
    8. Scan again and watch the patient.
nc-guide-med-root-skills = [head=2]Medicine skills[/head]
    Without the skill a tool or a machine simply does not work. Each skill costs one point.
    • [color=#58e6d9]First aid[/color] — hemostatic gauze, tourniquet, splint, chest compressions and the defibrillator. Pressing a wound by hand, a plain bandage, ventilation, an IV, a transfusion and ready doses are open to everyone.
    • [color=#58e6d9]Diagnostics[/color] — the handheld analyzer, the medical scanner and the body scanner console. A plain examine is open to everyone.
    • [color=#58e6d9]Pharmacology[/color] — the pharmacy machines and consoles.
    • [color=#58e6d9]Surgery I[/color] — opening the surgical field, incisions, bleeding, vessels, bones, tendons, nerves, foreign bodies, irrigation, sutures, drainage, autopsy.
    • [color=#58e6d9]Surgery II[/color] (needs Surgery I) — organs, opening the skull, ribs and pelvis, organ removal, amputation, transplants.
    • [color=#58e6d9]Cyber surgery[/color] (needs Surgery II) — everything to do with implants.
    • [color=#58e6d9]Cyber technician[/color] — the cyberware bench.
    The autodoc needs no skill.
nc-guide-med-root-sections = [head=2]Sections[/head]
    {""}[textlink="Diagnostics and triage" link="NCDiagnosticsAndTriage"] — finding out what is wrong.
    {""}[textlink="Wounds and trauma" link="NCWoundsAndTrauma"] — the kinds of injury.
    {""}[textlink="Field treatment" link="NCFieldTreatment"] — bandage, gauze, tourniquet, splint.
    {""}[textlink="Emergency medicine" link="NCEmergencyMedicine"] — compressions, ventilation, blood, defibrillator.
    {""}[textlink="Autodoc" link="NCAutodocGuide"] — paid treatment in a pod.
    {""}[textlink="Surgery" link="NCSurgeryGuide"] — every operation step by step.
    {""}[textlink="Clinical pharmacology" link="NCPharmacologyGuide"] — drugs and how they are made.
    {""}[textlink="Aftercare" link="NCAftercare"] — what to do after treatment.
    {""}[textlink="Quick reference" link="NCDoctorQuickReference"] — short action sequences.
    {""}Implants are in the [textlink="Cyberware" link="NCGuideCyberware"] section.

## Diagnostics

nc-guide-med-diag-h = [head=1]Diagnostics and Triage[/head]
nc-guide-med-diag-analyzer = [head=2]Handheld analyzer[/head]
    Needs the Diagnostics skill.
    1. Hold the health analyzer.
    2. Use it on the patient.
    3. The medical diagnostics window opens.
    The analyzer gives approximate oxygenation, circulating blood, perfusion, pressure, rhythm, pain, shock, consciousness, external bleeding and visible injuries by zone.
nc-guide-med-diag-scanner = [head=2]Full scan[/head]
    Needs the Diagnostics skill.
    1. Put the patient into a medical scanner and close it.
    2. Open the body scanner console next to it.
    3. Choose medical diagnostics.
    The full scan shows exactly every wound, internal bleeding, fractures, organ state, drugs in the blood, implants and open surgical access.
nc-guide-med-diag-tabs = [head=2]The diagnostics window[/head]
    • [color=#58e6d9]Priorities[/color] — threats to life by urgency.
    • [color=#58e6d9]Vitals[/color] — oxygen, blood, perfusion, pressure, rhythm, pain, shock.
    • [color=#58e6d9]Regions[/color] — injury burden and function of body parts.
    • [color=#58e6d9]Wounds[/color] — type, severity, bleeding, contamination, infection, treatment given.
    • [color=#58e6d9]Organs[/color] — integrity and function of internal organs.
    • [color=#58e6d9]Cyberware[/color] — integrity, power, heat, EMP and neural link of implants.
    • [color=#58e6d9]Drugs[/color] — concentrations, effects and toxic burden.
nc-guide-med-diag-triage = [head=2]Who to save first[/head]
    1. Heavy or arterial external bleeding.
    2. No breathing or circulation, severe lack of oxygen.
    3. Internal bleeding, damage to a vital organ, severe shock.
    4. Open fracture, ruptured tendon, nerve or vessel damage.
    5. Stable wounds, infection, pain, planned surgery.
    After every treatment scan again and make sure the readings changed.

## Wounds

nc-guide-med-wounds-h = [head=1]Wounds and Trauma[/head]
nc-guide-med-wounds-types = [head=2]Kinds of trauma[/head]
    • [color=#ff5c5c]Ballistic[/color] — a deep wound, external or internal bleeding, may hit an organ, bone, nerve or tendon. The bullet may stay inside.
    • [color=#ff5c5c]Puncture[/color] — a narrow deep wound that often hits a vessel or organ.
    • [color=#ff5c5c]Slash[/color] — an open wound that cuts vessels, tendons and nerves.
    • [color=#ffcc66]Blunt[/color] — bruises, fractures, internal damage.
    • [color=#ffcc66]Explosive[/color] — several wounds at once and general trauma.
    • [color=#ffcc66]Thermal[/color] — burns or frostbite.
    • [color=#ffcc66]Electrical[/color] — a local wound and heart rhythm trouble.
    • [color=#ffcc66]Chemical[/color] — tissue damage and poisoning.
    • [color=#ffcc66]Barotrauma[/color] — injury from a pressure change.
nc-guide-med-wounds-data = [head=2]What a wound records[/head]
    Body zone and side, depth and severity; open, treated or healed; the bleeding source (capillary, venous, arterial, internal); contamination, infection stage, necrosis; dressing, packing, pressure or tourniquet; healing progress and scar; a foreign body inside and an exit wound.
nc-guide-med-wounds-structures = [head=2]Structural injuries[/head]
    • [color=#58e6d9]Bone[/color] — crack or fracture, displacement, whether it needs fixation.
    • [color=#58e6d9]Joint[/color] — dislocation and restricted movement.
    • [color=#58e6d9]Tendon[/color] — integrity, movement and grip.
    • [color=#58e6d9]Nerve[/color] — sensation, movement, the link to implants.
    • [color=#58e6d9]Organ[/color] — integrity and function.
nc-guide-med-wounds-course = [head=2]How a wound develops[/head]
    1. Dirt in a wound turns into infection.
    2. Infection goes through stages: contaminated, local, deep, organ, systemic, sepsis.
    3. Deep infection causes necrosis — dead tissue.
    4. Movement and new blows can reopen a wound.
    5. A severe wound heals with a scar.
    Suturing a dirty wound does not clean it: the infection stays inside. Irrigate and remove dead tissue first, then suture.

## Field treatment

nc-guide-med-field-h = [head=1]Field Treatment[/head]
nc-guide-med-field-target = [head=2]Choosing the wound[/head]
    1. Pick the body zone on the targeting doll (bottom right of the screen).
    2. Hold the item and use it on the patient.
    3. In automatic mode the item goes on the most dangerous suitable wound.
    4. Check the result with the analyzer or the Wounds tab.
nc-guide-med-field-pressure = [head=2]Pressing a wound[/head]
    No skill needed.
    1. Empty your active hand.
    2. Click the bleeding patient with the empty hand.
    Pressure lowers the bleeding of the chosen wound for a while. It buys time until the bandage.
nc-guide-med-field-gauze = [head=2]Bandage[/head]
    No skill needed. A gauze bandage covers the wound: it stops capillary and venous bleeding and weakens arterial bleeding. The dressing soaks up blood; replace a soaked one.
nc-guide-med-field-packing = [head=2]Hemostatic gauze[/head]
    Needs First aid. Hemostatic gauze (the kit pictured below) is packed into a deep wound: it stops blood better than a bandage.
nc-guide-med-field-tourniquet = [head=2]Tourniquet[/head]
    Needs First aid.
    1. Pick the bleeding arm or leg on the doll.
    2. Use the tourniquet on the patient.
    The tourniquet cuts off the blood below it. The clock runs: without blood the limb suffers ischemia, then severe ischemia. A tourniquet is a stopgap — get the patient to a surgeon or an autodoc as soon as you can.
    To take it off: right-click the patient → "Remove tourniquet: …" (needs First aid). It is eased off slowly and blood returns to the limb — stop the bleeding below it first.
nc-guide-med-field-splint = [head=2]Splint[/head]
    Needs First aid.
    1. Pick the fractured limb on the doll.
    2. Use the field splint on the patient.
    The splint holds the bone and stops movement from hurting it further. The fracture itself is treated by surgery or an autodoc.
nc-guide-med-field-blood = Blood lost from wounds leaves the patient's real blood volume. Once the source is controlled, check blood volume and perfusion and replace the loss — see [textlink="Emergency medicine" link="NCEmergencyMedicine"].

## Emergency

nc-guide-med-emerg-h = [head=1]Emergency Medicine[/head]
nc-guide-med-emerg-order = [head=2]Order[/head]
    1. Stop heavy external bleeding.
    2. Check oxygen, blood, perfusion and rhythm.
    3. If breathing is weak — ventilate.
    4. If there is no circulation — chest compressions.
    5. If the rhythm is shockable — the defibrillator.
    6. Replace blood volume.
    7. Treat the cause: the wound, the organ, the poison.
nc-guide-med-emerg-cpr = [head=2]Chest compressions[/head]
    Needs First aid.
    1. The patient must be lying down.
    2. Empty your active hand.
    3. Click the patient with the empty hand or pick "Perform CPR" in the right-click menu. If the patient has a bleeding wound, the empty hand presses it first — use the menu then.
    4. Stand still while it runs and repeat.
    Compressions keep the blood moving and slow brain death, but do not restart the heart by themselves.
nc-guide-med-emerg-vent = [head=2]Ventilation[/head]
    No skill needed. Use the manual ventilator on a patient who is barely breathing: it breathes for them for a while and raises oxygen.
nc-guide-med-emerg-fluids = [head=2]IV fluids and blood[/head]
    No skill needed.
    • A crystalloid IV bag raises the fluid volume in the vessels.
    • A blood pack or a donor blood bag adds blood and restores oxygen carrying. The blood must suit the patient.
    Use the bag on the patient and scan after the infusion.
nc-guide-med-emerg-defib = [head=2]Defibrillator[/head]
    Needs First aid.
    1. Check the rhythm: a shock only helps an arrest that is [color=#76e69a]shockable[/color].
    2. Hold the defibrillator and use it on the patient.
    3. After the shock check rhythm, oxygen and perfusion again; continue compressions if needed.
nc-guide-med-emerg-states = [head=2]Arrest states[/head]
    • [color=#ffcc66]Clinical death[/color] — the blood has stopped, but the brain can still be saved.
    • [color=#ff5c5c]Brain death[/color] — irreversible. Neither compressions nor an autodoc will help.

## Autodoc

nc-guide-med-autodoc-h = [head=1]Autodoc[/head]
nc-guide-med-autodoc-intro = The autodoc is a treatment pod in clinics and MedCenter. No skills needed: the pod works out what to treat, what it costs and how long it takes.
nc-guide-med-autodoc-steps = [head=2]Getting treated[/head]
    1. Put the patient into the pod (you can lie down yourself).
    2. Open the autodoc: click it or pick "Open autodoc" in the right-click menu.
    3. Read the quote: the treatment lines, the total and the time.
    4. Press "Pay and treat". The patient's account pays; if it is short, yours does. The money goes to the MedCenter budget.
    5. The pod closes and holds the patient while it counts down. Without power treatment pauses.
    6. When the pod opens, scan the patient.
    If treatment is aborted, the payment is refunded.
nc-guide-med-autodoc-what = [head=2]What it treats and what it does not[/head]
    Treats: wounds by severity (they heal with scars), infection, bullets and fragments (they drop into the tray), bones, tendons, joints and nerves, organs, blood loss, poisoning, lack of oxygen and sepsis, and resuscitation.
    Leaves alone: implants, missing limbs, drugs and addiction, humanity. It refuses the hopelessly dead (brain death).
nc-guide-med-autodoc-trauma = [head=2]Trauma Team[/head]
    If no player answers a Trauma Team call, an NPC crew comes: it stabilises the patient on the spot and flies them to the nearest free autodoc, where the plan pays part of the bill (Silver none, Gold half, Platinum all). More in the [textlink="Jobs" link="NCGuideJobs"] section.

## Surgery: root

nc-guide-med-surg-h = [head=1]Surgery[/head]
nc-guide-med-surg-intro = Operations are done in the surgical field window. It shows the patient's real anatomy, and the server checks every action. A table, anesthesia and a sterile room are not required, but without them it is riskier: the patient twitches, the wound gets dirty, the blood flows.
nc-guide-med-surg-skills = [head=2]Skills[/head]
    • [color=#58e6d9]Surgery I[/color] — opening the field, incisions, bleeding, vessels, bones, tendons, nerves, foreign bodies, irrigation, removing dead tissue, sutures, drainage, autopsy.
    • [color=#58e6d9]Surgery II[/color] — organ repair, access through bone (ribs, skull, pelvis), organ removal, amputation, transplants.
    • [color=#58e6d9]Cyber surgery[/color] — implants.
nc-guide-med-surg-pages = [head=2]Basics[/head]
    {""}[textlink="The window and the instruments" link="NCSurgeryFieldGuide"] — controls, depth, what each instrument can do.
    {""}[textlink="Opening and closing access" link="NCSurgeryAccessGuide"] — almost every operation starts and ends with this.
nc-guide-med-surg-ops = [head=2]Operations[/head]
    {""}[textlink="Wounds and bleeding" link="NCSurgeryBleedingGuide"]
    {""}[textlink="Dirty wounds and infection" link="NCSurgeryInfectionGuide"]
    {""}[textlink="Removing bullets and fragments" link="NCSurgeryForeignBodyGuide"]
    {""}[textlink="Fractures" link="NCSurgeryBoneGuide"]
    {""}[textlink="Tendons and nerves" link="NCSurgeryTendonNerveGuide"]
    {""}[textlink="Chest: lungs and heart" link="NCSurgeryChestGuide"]
    {""}[textlink="Abdomen: liver, stomach, kidneys" link="NCSurgeryAbdomenGuide"]
    {""}[textlink="Head: brain, eyes, tongue" link="NCSurgeryHeadGuide"]
    {""}[textlink="Cavity drainage" link="NCSurgeryDrainageGuide"]
    {""}[textlink="Organ removal" link="NCSurgeryRemovalGuide"]
    {""}[textlink="Amputation" link="NCSurgeryAmputationGuide"]
    {""}[textlink="Reattachment, transplants, prostheses" link="NCSurgeryTransplantGuide"]
    {""}[textlink="Autopsy" link="NCSurgeryAutopsyGuide"]
    {""}Installing and servicing implants is in the [textlink="Cyberware" link="NCGuideCyberware"] section.

## Surgery: field and tools

nc-guide-med-surg-field-h = [head=1]The Window and the Instruments[/head]
nc-guide-med-surg-field-open = [head=2]Opening the field[/head]
    Needs Surgery I.
    1. Lay the patient down — an operating table is best — and stand next to them (no more than two tiles away).
    2. Hold any surgical instrument in your active hand.
    3. Click the patient with it or pick "Open surgical field" in the right-click menu.
    The field opens on the side of the body facing you (front, rear, left or right). Clicking a wound switches to its side at once. Front, rear and the flanks are separate operative sites.
nc-guide-med-surg-field-window = [head=2]The window[/head]
    • Left — the patient's body. The zone under the cursor lights up, the selected one is outlined in green.
    • The line above the body says what will happen: "zone: action → target". With no instrument in hand it says so.
    • Right — the modes of the instrument in hand, the depth buttons, attached instruments and the patient's readings: oxygen, perfusion, pain, shock, movement.
    • The instrument's icon follows the cursor.
nc-guide-med-surg-field-controls = [head=2]Controls[/head]
    • [color=#58e6d9]Left click[/color] — apply the selected mode at the point under the cursor. Each action takes a few seconds; moving interrupts it.
    • [color=#58e6d9]Right click[/color] — attach the instrument to the incision: a hemostat clamp, a retractor, a drain. Your hand is freed.
    • The [color=#58e6d9]"Detach: …"[/color] button on the right — take an attached instrument back.
    • [color=#58e6d9]Mouse wheel[/color] or the [color=#58e6d9]depth buttons[/color] — working depth.
    • [color=#58e6d9]"Zoom"[/color] — enlarge the open incision.
    The instrument mode is chosen with a button on the right. Every instrument works at its own depth by itself; depth is chosen for the scalpel's incision.
nc-guide-med-surg-field-depth = [head=2]Depth layers[/head]
    • Head, chest, abdomen, groin: surface → soft tissue → vessels → cavity → internal organ.
    • Arms, hands, legs, feet: surface → soft tissue → vessels.
    An incision goes exactly to the chosen layer. It does not pass through intact bone: on the chest it stops at the ribs, on the head at the skull, in the groin at the pelvis. Only "Access through bone" lets you further.
nc-guide-med-surg-field-tools = [head=2]Instruments and modes[/head]
    • [color=#58e6d9]Scalpel[/color] — incision; removing damaged tissue; foreign body extraction; organ separation; eye and organ repair; autopsy. The laser scalpel does the same.
    • [color=#58e6d9]Hemostat[/color] — bleeding control (attachable); vessel repair; foreign body extraction; organ separation; bone reduction.
    • [color=#58e6d9]Cautery[/color] — cauterizing; bleeding control; field disinfection; organ repair.
    • [color=#58e6d9]Retractor[/color] — tissue retraction (attachable).
    • [color=#58e6d9]Drill[/color] — access through bone; bone reduction; bone fixation.
    • [color=#58e6d9]Surgical saw[/color] — amputation; access through bone; organ separation; bone reduction.
    • [color=#58e6d9]Medicated suture[/color] — sutures; vessels; organs; tendons; nerves; eyes; transplants. Uses one unit per action.
    • [color=#58e6d9]Saline syringe[/color] — irrigation; field disinfection. Uses up the solution.
    • [color=#58e6d9]Surgical drain[/color] — cavity drainage (attachable).
    Instruments suit a mode with different quality: the worse the fit, the weaker one action and the more repeats.
nc-guide-med-surg-field-risks = [head=2]Risks[/head]
    • A moving patient makes the instrument slip. Painkillers, sedation or anesthesia calm them.
    • An unprepared field and a dirty instrument carry dirt into the incision, and infection follows. Disinfect the field before cutting.
    • An incision is a wound: it hurts and bleeds, and an incision into a cavity causes internal bleeding.
    • A cutting instrument used off target injures what lies under it: bone cracks, a tendon tears, an organ is damaged. Do not cut deeper than you need.

## Surgery: access

nc-guide-med-surg-access-h = [head=1]Opening and Closing Access[/head]
nc-guide-med-surg-access-intro = Almost every operation starts with access and ends with closing it. Each zone and side of the body has one operative site: cutting again deepens it rather than making a new one.
nc-guide-med-surg-access-open = [head=2]Opening access[/head]
    1. Hover over the zone you need and check the line above the body.
    2. Saline syringe or cautery, mode "Field disinfection" — left click where you will cut.
    3. Choose the depth the access needs (list below).
    4. Scalpel, mode "Controlled incision" — left click the zone. The access status becomes "INCISED".
    5. Hemostat, mode "Bleeding control" — left click the incision. Repeat until the blood stops. The clamp can be attached with a right click.
    6. Retractor, mode "Tissue retraction" — left click the incision. The edges part, a window opens into the body, status "SOFT TISSUE RETRACTED".
    7. If the target lies under bone (ribs, skull, pelvis): drill or saw, mode "Access through bone" — left click the bone. Needs Surgery II.
    Everything visible in the open window at that depth is now reachable by instruments.
nc-guide-med-surg-access-depth = [head=2]Which depth you need[/head]
    • Arms and legs: tendons, nerves and bones — "soft tissue".
    • Chest: ribs — "vessels", then "Access through bone"; lungs, heart and spine are visible once the ribs are opened.
    • Abdomen: liver, stomach, kidneys, appendix — "cavity".
    • Groin: pelvis — "vessels", then "Access through bone".
    • Head: skull — "vessels", then "Access through bone"; the brain is visible once the skull is opened.
    • Eyes — "vessels". Mouth and tongue — "soft tissue".
    • Vessels in the chest, abdomen and head — "vessels".
nc-guide-med-surg-access-errors = [head=2]If an action fails[/head]
    • "Edges closed" — the incision is deep enough but not retracted: use the retractor.
    • "Incision too shallow" — choose a deeper layer and cut again.
    • "No suitable target" — click the wound, incision or structure more precisely.
    • "The field changed" — the data was refreshed, repeat the action.
nc-guide-med-surg-access-close = [head=2]Closing access[/head]
    1. If you opened bone, close it: drill, mode "Bone fixation", left click the ribs, skull or pelvis. Skin cannot be sutured over opened bone.
    2. Detach attached instruments with the "Detach" buttons on the right. A detached retractor lets the edges close.
    3. Saline syringe, mode "Irrigation" — left click the incision.
    4. Medicated suture, mode "Suturing" — left click the incision. Repeat until the status reads "sutured".
    5. Do a full scan.

## Surgery: bleeding

nc-guide-med-surg-bleed-h = [head=1]Wounds and Bleeding[/head]
nc-guide-med-surg-bleed-suture = [head=2]Suturing a wound[/head]
    Surgery I. An open wound from a bullet, a blade or shrapnel needs no incision.
    1. Open the field and click the wound — the field switches to its side.
    2. If the wound is dirty, irrigate it first (see [textlink="Infection" link="NCSurgeryInfectionGuide"]).
    3. If a bullet is inside, take it out first (see [textlink="Bullets" link="NCSurgeryForeignBodyGuide"]).
    4. Medicated suture, mode "Suturing" — left click the wound. Its external bleeding stops.
nc-guide-med-surg-bleed-stop = [head=2]Stopping bleeding[/head]
    1. Hemostat or cautery, mode "Bleeding control" or "Cauterizing" — left click the wound.
    2. Repeat: every action lowers the bleeding by a share.
    3. At deep access (the "vessels" layer and deeper) it also slows internal bleeding; cautery slows it more, but hurts more and leaves dead tissue.
    4. The hemostat clamp can be left on the wound: right click.
nc-guide-med-surg-bleed-vessel = [head=2]Repairing a vessel[/head]
    If the blood will not stop or the source is a damaged vessel:
    1. Open access to the "vessels" layer (or work through a deep open wound).
    2. Hemostat or suture, mode "Vascular repair" — left click the wound.
    3. Repeat until external and internal bleeding reach zero.
    4. Close the access.

## Surgery: infection

nc-guide-med-surg-infect-h = [head=1]Dirty Wounds and Infection[/head]
nc-guide-med-surg-infect-steps = [head=2]Cleaning a wound[/head]
    Surgery I.
    1. Open the field and click the wound.
    2. Saline syringe, mode "Irrigation" — left click the wound. Removes contamination.
    3. Scalpel, mode "Debridement" — left click the wound. Removes infection and dead tissue.
    4. Irrigate again.
    5. Suture the wound.
    6. Give an antibiotic and watch the infection stage on the scan.
    If the infection is deep, open access to its layer and clean it there.

## Surgery: foreign body

nc-guide-med-surg-fb-h = [head=1]Removing Bullets and Fragments[/head]
nc-guide-med-surg-fb-steps = [head=2]Step by step[/head]
    Surgery I.
    1. The scan shows the depth of the foreign body. On the field it is marked with a bullet icon.
    2. If the wound is open down to that depth, no incision is needed. Otherwise open access to that layer and retract the edges.
    3. Hemostat (best) or scalpel, mode "Foreign body extraction" — left click the bullet icon.
    4. The bullet lands in your hand, or next to the patient if your hands are full.
    5. Stop the bleeding, irrigate and suture.
    The extracted bullet keeps its link to the gun that fired it: hand it to the NCPD as evidence.

## Surgery: bone

nc-guide-med-surg-bone-h = [head=1]Fractures[/head]
nc-guide-med-surg-bone-steps = [head=2]Setting and fixing a bone[/head]
    Surgery I.
    1. The scan confirms the fracture and its zone. Before surgery you can splint it.
    2. Open access to the bone: on a limb the "soft tissue" layer, on the ribs and pelvis "vessels". Stop the blood, retract the edges.
    3. Drill, saw or hemostat, mode "Bone reduction" — left click the bone. The displacement is gone.
    4. Drill, mode "Bone fixation" — left click the bone. The bone is fixed and becomes a crack that will heal.
    5. Irrigate an open fracture.
    6. Close the access and scan.
    A saw or drill that misses the bone injures tissue: click right on the bone.

## Surgery: tendons and nerves

nc-guide-med-surg-tn-h = [head=1]Tendons and Nerves[/head]
nc-guide-med-surg-tn-tendon = [head=2]Repairing a tendon[/head]
    Surgery I. Tendons are in the arms and legs. A ruptured tendon takes away grip and movement.
    1. Open access on the limb to the "soft tissue" layer, stop the blood, retract the edges.
    2. Medicated suture, mode "Tendon repair" — left click the tendon (the pale cord in the incision).
    3. Repeat until the scan no longer shows the tendon as ruptured.
    4. Close the access.
nc-guide-med-surg-tn-nerve = [head=2]Repairing a nerve[/head]
    1. Open access on the limb to the "soft tissue" layer, stop the blood, retract the edges.
    2. Medicated suture, mode "Nerve repair" — left click inside the incision, away from the tendon and the bone.
    3. Repeat until sensation and movement are back on the scan.
    4. Close the access.
    The spinal cord lies behind the ribs: open the chest (see [textlink="Chest" link="NCSurgeryChestGuide"]) and repair the nerve along the spine.

## Surgery: chest

nc-guide-med-surg-chest-h = [head=1]Chest: Lungs and Heart[/head]
nc-guide-med-surg-chest-open = [head=2]Opening the rib cage[/head]
    Surgery II. The heart, lungs and spine are covered by the ribs.
    1. Disinfect the field on the chest.
    2. Depth "vessels", scalpel — an incision on the chest. It stops at the ribs.
    3. Stop the bleeding with the hemostat.
    4. Retractor — part the edges.
    5. Drill (best) or saw, mode "Access through bone" — left click the ribs. Status "ENCASED STRUCTURE OPENED", the lungs and heart are visible.
nc-guide-med-surg-chest-repair = [head=2]Repairing an organ[/head]
    1. Medicated suture or cautery, mode "Organ repair" — left click the lungs or the heart. The highlighted outline shows which organ is under the cursor.
    2. Repeat until the organ's integrity on the scan is full.
    3. Stop the bleeding in the cavity. Drain the collected blood (see [textlink="Drainage" link="NCSurgeryDrainageGuide"]).
nc-guide-med-surg-chest-close = [head=2]Closing the chest[/head]
    1. Drill, mode "Bone fixation" — left click the ribs. The rib cage is closed.
    2. Detach attached instruments.
    3. Irrigate the incision.
    4. Suture the skin with medicated suture.
    5. Full scan.

## Surgery: abdomen

nc-guide-med-surg-abd-h = [head=1]Abdomen: Liver, Stomach, Kidneys[/head]
nc-guide-med-surg-abd-steps = [head=2]Step by step[/head]
    Surgery II. No bone covers the abdominal organs.
    1. Disinfect the field on the abdomen.
    2. Depth "cavity", scalpel — an incision on the abdomen. Status "CAVITY OPENED". Cutting into the cavity causes internal bleeding — keep the hemostat at hand.
    3. Stop the bleeding, part the edges with the retractor.
    4. Medicated suture or cautery, mode "Organ repair" — left click the organ: liver (on the patient's right), stomach (left), kidneys (deeper, at the sides), appendix (lower right).
    5. Repeat until the organ's integrity is full.
    6. Stop the bleeding in the cavity, drain the blood.
    7. Irrigate and suture the incision, scan.

## Surgery: head

nc-guide-med-surg-head-h = [head=1]Head: Brain, Eyes, Tongue[/head]
nc-guide-med-surg-head-brain = [head=2]Brain[/head]
    Surgery II.
    1. Disinfect the field on the head.
    2. Depth "cavity", scalpel — an incision on the head. It stops at the skull.
    3. Stop the bleeding, part the edges.
    4. Drill (best) or saw, mode "Access through bone" — left click the skull. The vault of the skull comes off and the brain is visible.
    5. Medicated suture or cautery, mode "Organ repair" — left click the brain. Repeat until integrity is full.
    6. Drain collected blood.
    7. Drill, mode "Bone fixation" — left click the skull. The skull is closed.
    8. Irrigate, suture, scan.
nc-guide-med-surg-head-eyes = [head=2]Eyes[/head]
    1. Hover over the eyes zone.
    2. Depth "vessels", scalpel — an incision. Stop the blood, part the edges.
    3. Medicated suture (best) or scalpel, mode "Eye repair" — left click the eyes. Repeat until integrity is full.
    4. Suture the incision.
nc-guide-med-surg-head-mouth = [head=2]Mouth and tongue[/head]
    The mouth zone opens at the "soft tissue" layer. The tongue is repaired and removed like any other organ.

## Surgery: drainage

nc-guide-med-surg-drain-h = [head=1]Cavity Drainage[/head]
nc-guide-med-surg-drain-intro = Blood from internal bleeding collects in a cavity — chest, abdomen, pelvis or skull — and presses on the organs. A drain removes it.
nc-guide-med-surg-drain-steps = [head=2]Step by step[/head]
    Surgery I.
    1. Open access into the cavity (chest and skull through "Access through bone"; abdomen with an incision to "cavity") and retract the edges.
    2. Surgical drain, mode "Cavity drainage" — left click inside the cavity. Part of the blood comes out at once.
    3. To keep it draining, attach the drain: right click the incision.
    4. Find and stop the source of the bleeding — the drain does not treat it.
    5. When the scan shows the cavity clear, detach the drain with the "Detach" button and close the access.

## Surgery: organ removal

nc-guide-med-surg-remove-h = [head=1]Organ Removal[/head]
nc-guide-med-surg-remove-steps = [head=2]Step by step[/head]
    Surgery II.
    1. Open access to the organ as you would to repair it (chest and head through bone).
    2. Stop the bleeding around the organ.
    3. Saw, hemostat or scalpel, mode "Organ separation" — left click exactly on the organ. A miss separates nothing.
    4. The organ lands in your hand, or next to the patient if your hands are full.
    5. Repair the vessels, stop the blood, close the access.
    Eyes, tongue, ears and bones are removed the same way. Without a vital organ the patient dies: remove one only for a transplant or when the organ is killing them.

## Surgery: amputation

nc-guide-med-surg-amp-h = [head=1]Amputation[/head]
nc-guide-med-surg-amp-steps = [head=2]Step by step[/head]
    Surgery II. An arm, hand, leg or foot is taken off.
    1. If there is time, put a tourniquet above the spot and give painkillers or anesthesia.
    2. Open the field and hover over the limb.
    3. Surgical saw, mode "Controlled amputation" — left click the limb.
    4. The limb lands in your hand.
    5. The stump bleeds: stop it with the hemostat or cautery and repair the vessels.
    6. Irrigate and suture the stump.
    The removed limb can be reattached, or a prosthesis put in its place.

## Surgery: transplant

nc-guide-med-surg-tx-h = [head=1]Reattachment, Transplants, Prostheses[/head]
nc-guide-med-surg-tx-intro = A transplant puts a separated body part or a prosthesis into an empty place: an arm, hand, leg, foot, eyes, tongue or a bone. Needs Surgery II (Cyber surgery for a cybernetic prosthesis).
nc-guide-med-surg-tx-steps = [head=2]Step by step[/head]
    1. On the targeting doll pick the zone where the body part is missing.
    2. Hold the matching body part or prosthesis and click the patient with it. A message says the graft is staged and the surgical field opens.
    3. Keep the graft in your other hand or next to the patient.
    4. Prepare the site: stop the bleeding from the stump.
    5. Medicated suture, mode "Transplant" — left click the marked site.
    6. Repair vessels and nerves, irrigate and suture.
    7. Scan: check that the limb works. Foreign tissue can be rejected — an immunosuppressant helps it take.
    If staging fails, check that the right zone is picked and that the patient really lacks that body part.

## Surgery: autopsy

nc-guide-med-surg-autopsy-h = [head=1]Autopsy[/head]
nc-guide-med-surg-autopsy-steps = [head=2]Step by step[/head]
    Surgery I.
    1. Open the surgical field on the body.
    2. Choose the depth, scalpel, mode "Forensic dissection" — left click the region. It cuts like an incision.
    3. Retract the edges and look at the wounds, organs and bones in the field; open bones with the drill or saw.
    4. Take bullets out with the hemostat — they are evidence.
    5. Write down the findings and suture the incisions.
    The NCPD forensic scanner also gives the time of death and a description of the wounds.

## Pharmacology

nc-guide-med-pharm-h = [head=1]Clinical Pharmacology[/head]
nc-guide-med-pharm-intro = Drugs enter the blood and act by concentration. The effect depends on the dose and body mass, liver and kidney function, other drugs and elimination time.
nc-guide-med-pharm-steps = [head=2]Giving a drug[/head]
    1. Scan the patient.
    2. Open the Drugs tab.
    3. Check what is already active and the toxic burden.
    4. Give the drug.
    5. Scan again once the state updates.
nc-guide-med-pharm-list = [head=2]Drugs[/head]
    • [color=#58e6d9]Trauma analgesic[/color] — relieves pain, mild sedation. For pain and surgical preparation.
    • [color=#58e6d9]Surgical anesthetic[/color] — analgesia, sedation and anesthesia; suppresses movement and breathing. For deep surgery.
    • [color=#58e6d9]Sedative[/color] — calms and suppresses movement. Keeps the patient still.
    • [color=#58e6d9]Vasopressor[/color] — raises cardiac output. For low perfusion and vascular collapse.
    • [color=#58e6d9]Antiarrhythmic[/color] — steadies the heart rhythm.
    • [color=#58e6d9]Respiratory stimulant[/color] — strengthens breathing and oxygenation when breathing is present but weak.
    • [color=#58e6d9]Broad antibiotic[/color] — stops infection growing in wounds.
    • [color=#58e6d9]Antitoxin[/color] — clears poisons faster.
    • [color=#58e6d9]Procoagulant[/color] — lowers external and internal bleeding.
    • [color=#58e6d9]Stimulant[/color] — alertness, cardiac output, breathing. For depressed consciousness.
    • [color=#58e6d9]Anticoagulant[/color] — increases bleeding. Only for a specific indication.
    • [color=#58e6d9]Vasodilator[/color] — lowers cardiac output. Only for a specific indication.
    • [color=#58e6d9]Immunosuppressant[/color] — suppresses immunity, speeds infection. Helps transplanted tissue take.
    • [color=#58e6d9]Synthetic oxygen carrier[/color] — the blood carries more oxygen.
    • [color=#58e6d9]Cyberware coolant[/color] — spreads through implants and lowers their overheating.
    • [color=#58e6d9]Combat stimulants and the reflex booster[/color] — speed, melee damage, aim and stagger resistance; hard on the heart and habit-forming.
    • [color=#58e6d9]Regeneratives[/color] (accelerant gel, organ restorative, nanites) — faster wound healing, organ repair; nanites also mend implants.
    • [color=#58e6d9]Dermal hardener[/color] — lowers incoming trauma for a while.
    • [color=#58e6d9]Field healer[/color] — a regeneration accelerant and an analgesic in one shot.
    • [color=#58e6d9]Sober-up[/color] — an antitoxin and a stimulant reversal in one shot.
    • [color=#58e6d9]Patches[/color] (analgesic, alertness, antibiotic) — weak but long-lasting.
    • [color=#58e6d9]Tablets[/color] (antibiotic, antitoxin, sedative) — weaker than injections, easy to hand out.
    • [color=#58e6d9]Steady hand drops[/color] — truer aim, slower feet.
    • [color=#ff5c5c]Berserk[/color] — a street combat cocktail: hard hits and no pain, but shaking hands.
    • [color=#ff5c5c]Poisons[/color] (hepato-, cardio-, neuro- and oculotoxin) and [color=#ff5c5c]knockout gas[/color] — destroy an organ or drop a body; antitoxin helps against poisons.
nc-guide-med-pharm-interactions = [head=2]Interactions[/head]
    • Sedative + anesthetic: stronger therapeutic and toxic effects.
    • Analgesic + sedative: higher toxicity.
    • Stimulant or respiratory stimulant + sedative: weaker effect, higher toxicity.
    • Vasopressor + vasodilator: cancel each other.
    • Procoagulant + anticoagulant: cancel each other and raise toxicity.
    Toxic burden worsens shock and impairs the brain, heart and lungs. A damaged liver and kidneys clear drugs more slowly.
nc-guide-med-pharm-more = How drugs are made — from brewing raw material to quality control — is covered on the pages below.

## Aftercare

nc-guide-med-after-h = [head=1]Aftercare[/head]
nc-guide-med-after-watch = [head=2]What to watch[/head]
    Oxygen, blood and perfusion; pressure, rhythm, shock and consciousness; external and internal bleeding; soaked and dirty dressings; infection, necrosis and scars; function of organs, bones, tendons, nerves and joints; drugs and toxic burden; implant power, heat, EMP and neural link.
nc-guide-med-after-dressing = [head=2]After a dressing[/head]
    1. Analyze again.
    2. Check how much blood is still lost.
    3. Watch the dressing soak.
    4. Replace a soaked one or repair the vessel surgically.
nc-guide-med-after-tourniquet = [head=2]After a tourniquet[/head]
    1. Remember when it went on and report it at handoff.
    2. Watch the limb for ischemia.
    3. Get the patient to a surgeon or an autodoc as soon as possible.
    4. Before removing it, stop the bleeding below it, have a bandage and blood ready, then pick "Remove tourniquet" in the right-click menu.
nc-guide-med-after-transfusion = [head=2]After a transfusion[/head]
    1. Scan blood and perfusion again.
    2. Check the compatibility reaction.
    3. Make sure the bleeding is controlled.
nc-guide-med-after-surgery = [head=2]After surgery[/head]
    1. Check that every incision is sutured and no access is left open.
    2. Check external and internal bleeding.
    3. Check that the operated organ or limb works.
    4. Check infection, contamination and necrosis.
    5. Check drugs and toxic burden.
    6. Do another full scan once the state updates.
nc-guide-med-after-handoff = [head=2]Handing the patient over[/head]
    Report: what happened and when, which zones are hurt, where it bleeds, when a tourniquet went on, which drugs were given, how much was transfused, what was done, what was transplanted or installed, and what is still not allowed.

## Quick reference

nc-guide-med-quick-h = [head=1]Quick Reference[/head]
nc-guide-med-quick-bleeding = [head=2]External bleeding[/head]
    1. Pick the zone on the targeting doll.
    2. Empty hand — press the wound.
    3. Bandage — dress it.
    4. Hemostatic gauze — into a deep wound.
    5. Tourniquet — on an arm or leg.
    6. Scan and replace blood.
nc-guide-med-quick-arrest = [head=2]Unconscious or no circulation[/head]
    1. Oxygen, blood, perfusion, rhythm.
    2. Stop external bleeding.
    3. Manual ventilator.
    4. Compressions with an empty hand if there is no perfusion.
    5. Defibrillator if the rhythm is shockable.
    6. Blood or crystalloid.
    7. Scan.
nc-guide-med-quick-fracture = [head=2]Fracture[/head]
    1. Splint.
    2. Full scan.
    3. Surgical field: disinfection → incision → hemostat → retractor → reduction → fixation → irrigation → suture.
    4. Scan.
nc-guide-med-quick-internal = [head=2]Internal trauma[/head]
    1. Medical scanner and body scanner console.
    2. Regions, wounds, organs, implants, drugs.
    3. The operation from the right page of [textlink="Surgery" link="NCSurgeryGuide"], or an autodoc.
    4. Scan.
