# SPDX-FileCopyrightText: 2026 Astro
# SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
# SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

guide-entry-nc-jobs = Jobs and Organizations
guide-entry-nc-jobs-ncpd = NCPD
guide-entry-nc-jobs-ncpd-records = NCPD records terminal
guide-entry-nc-jobs-ncpd-scene = Crime scenes
guide-entry-nc-jobs-ncpd-tracking = Surveillance
guide-entry-nc-jobs-ncpd-idscanner = ID scanner
guide-entry-nc-jobs-ncpd-dispatch = Calls, wanted levels and arrests
guide-entry-nc-jobs-medcenter = MedCenter
guide-entry-nc-jobs-trauma = Trauma Team
guide-entry-nc-jobs-corp = Militech and Biotechnica
guide-entry-nc-jobs-contracts = Sales contracts
guide-entry-nc-jobs-biotechnica = Biotechnica production
guide-entry-nc-jobs-zhirafa = Zhirafa
guide-entry-nc-jobs-news = News54
guide-entry-nc-jobs-photos = Press camera and photo grading
guide-entry-nc-jobs-publish = Filing photos and publishing a story
guide-entry-nc-jobs-residents = Residents
guide-entry-nc-jobs-finance = Department finance terminal

## Root

nc-guide-jobs-root-h = [head=1]Jobs and Organizations[/head]
nc-guide-jobs-root-intro = The city runs on its organizations: the police, medicine, Trauma Team, two corporations, the sanitation service and the news network. Each has its own department, jobs, budget and radio band. You pick a job in the lobby. Anyone who would rather work for nobody comes into the city as a [color=#58e6d9]resident[/color].
nc-guide-jobs-root-orgs = [head=2]Organizations and jobs[/head]
    • [textlink="NCPD" link="NCGuideJobsNCPD"] — the police: cadet, officer, sergeant, inspector, lieutenant, commander, chief.
    • [textlink="MedCenter" link="NCGuideJobsMedCenter"] — civilian medicine: chief physician, doctor, coroner, psychologist, medical technician, intern.
    • [textlink="Trauma Team" link="NCGuideJobsTraumaTeam"] — armed medical evacuation: operative and paramedic.
    • [textlink="Militech and Biotechnica" link="NCGuideJobsCorporations"] — corporate field offices: director, operations lead, operatives, netrunners, technicians, riggers and more.
    • [textlink="Zhirafa" link="NCGuideJobsZhirafa"] — the city's sanitation service.
    • [textlink="News54" link="NCGuideJobsNews54"] — the news network: media.
    • [textlink="Residents" link="NCGuideJobsResidents"] — no job, department or salary.
nc-guide-jobs-root-skills = [head=2]Jobs need skills[/head]
    Skills give no bonus; they only permit. Almost every job needs its own skills, and they all fit into a new character's 5 points. Without the skills a job needs:
    • you will not get that job at round start;
    • you cannot join a running round in it — the chat lists what you are missing;
    • the lobby's job list shows it locked.
    Skills are learned before your first round with the [bold]Skills[/bold] button in the character editor. Residents, Zhirafa, News54 and Biotechnica's director and agronomist need none. Each organization's page lists what its jobs need.
nc-guide-jobs-root-pay = [head=2]Budget and salary[/head]
    Every department has an account at the Night City Bank: its budget. Every [bold]30 minutes[/bold] of the round the department pays a salary to all of its staff who are in the game and alive: the money goes to their own account and a chat message tells them. When the budget runs short, the salary is not paid, and the chat says so too.
    The department head sets each job's salary at the [textlink="finance terminal" link="NCGuideJobsFinance"]. The budget is filled by the organization's own work: corporate contracts, MedCenter autodocs, Trauma Team subscriptions and calls, the Zhirafa cleanup depot, News54 stories, and fines the NPC police take on the spot. The rest is added by the administration.
nc-guide-jobs-root-radio = [head=2]Organization radio[/head]
    Each organization has its own headset and band. Put the prefix at the start of the message:
    • [bold]:p[/bold] — NCPD, [bold]:t[/bold] — Trauma Team, [bold]:m[/bold] — MedCenter;
    • [bold]:i[/bold] — Militech, [bold]:b[/bold] — Biotechnica, [bold]:z[/bold] — Zhirafa, [bold]:n[/bold] — News54;
    • [bold]:e[/bold] — 911, the shared emergency channel: NCPD, Trauma Team and MedCenter keys open it;
    • [bold];[/bold] — the city frequency.
    Every organization headset also receives [bold]News54 FM[/bold] ([bold]:r[/bold]), listen only: published stories are read out there. The dispatcher reads out new calls on the NCPD and Trauma Team bands. The Militech and Biotechnica bands are [textlink="ciphered" link="NCGuideJobsCorporations"].

## Finance terminal

nc-guide-jobs-finance-h = [head=1]Department finance terminal[/head]
nc-guide-jobs-finance-what = The [color=#58e6d9]department finance terminal[/color] stands in the organization's office and is marked with an office badge on the city map. NCPD, MedCenter, Trauma Team, Militech, Biotechnica, Zhirafa and News54 each have one. Anyone can open it, but only the department head sees and handles the department account.
nc-guide-jobs-finance-who = [head=2]Who is the department head[/head]
    The job counts, not the card in your hand:
    • NCPD — the NCPD chief;
    • MedCenter — the chief physician;
    • Trauma Team — any Trauma Team operative;
    • Militech and Biotechnica — the director;
    • Zhirafa — any sanitation worker.
    Everyone else is told that only the department manager can use the terminal.
nc-guide-jobs-finance-use = [head=2]What you can do[/head]
    • See the account number, balance, bank fee rate and every department operation this round.
    • Deposit cash: put the bills in the terminal's slot and press [bold]Deposit cash[/bold]. The bank takes its fee at the department's rate.
    • Withdraw cash: enter the amount and press [bold]Withdraw[/bold].
    • Set salaries: in [bold]Salaries per payday[/bold] enter the amount for a job (0 to 100000 €$) and press [bold]Set[/bold]. The amount is kept between rounds and applies from the next payday.
nc-guide-jobs-finance-payday = [head=2]How payday works[/head]
    Payday comes every 30 minutes of the round. The money goes from the budget to the account of every department employee who is in the game, in their own body and alive. When the budget cannot cover the next employee, they get nothing and the chat tells them the department could not pay. Keep enough in the budget for everyone.
    A corporation's director also changes the [textlink="radio cipher" link="NCGuideJobsCorporations"] here, with the terminal's alternative action.

## NCPD

nc-guide-jobs-ncpd-h = [head=1]NCPD[/head]
nc-guide-jobs-ncpd-intro = The Night City Police Department. Its staff patrol the districts, answer calls, keep dossiers and cases and investigate crimes. While you are on NCPD duty the police raises no wanted level against you for gunfire and fights, and the city's NPC officers do not answer your stray hits on them.
nc-guide-jobs-ncpd-ranks = [head=2]Jobs and skills[/head]
    • Cadet — Pistols. Works under the seniors' supervision.
    • Officer, sergeant — Pistols, Driving.
    • Inspector — Pistols, Forensics, Records.
    • Lieutenant, commander, chief — Pistols, Records.
    The NCPD chief is the department head: the budget and the salaries are theirs to manage.
nc-guide-jobs-ncpd-kit = [head=2]What you start with[/head]
    Everyone: an NCPD headset and radio, handcuffs and an [textlink="ID scanner" link="NCGuideJobsNCPDIdScanner"]. Everyone but the cadet: a BudgetArms C-13 9x19mm pistol and a spare magazine.
    Officers, sergeants and lieutenants get evidence bags; sergeants, lieutenants and inspectors a forensic scanner; sergeants and inspectors NCPD GPS trackers and a GPS receiver; inspectors also a box of evidence bags and a bug sweeper. Sergeants and lieutenants carry a door ram.
nc-guide-jobs-ncpd-precinct = [head=2]The precinct[/head]
    The precinct holds the [textlink="NCPD records terminal" link="NCGuideJobsNCPDRecords"], the [textlink="monitoring console" link="NCGuideJobsNCPDTracking"], the NCPD evidence locker, the department finance terminal and the holding cells. The Old Combat Zone, the Hot Zone and the Reclamation Zone are not patrolled: people there do not show on the console and gunfire raises no alert.
nc-guide-jobs-ncpd-pages = [head=2]More[/head]
    • [textlink="Records terminal" link="NCGuideJobsNCPDRecords"] — dossiers, cases, warrants, fines, pawn log.
    • [textlink="Crime scenes" link="NCGuideJobsNCPDScene"] — scanner, casings, evidence bags.
    • [textlink="Surveillance" link="NCGuideJobsNCPDTracking"] — GPS trackers, monitoring console, bug sweeper.
    • [textlink="ID scanner" link="NCGuideJobsNCPDIdScanner"] — checking papers.
    • [textlink="Calls, wanted levels and arrests" link="NCGuideJobsNCPDDispatch"] — dispatch, NPC police, arrests.

## NCPD records

nc-guide-jobs-records-h = [head=1]NCPD records terminal[/head]
nc-guide-jobs-records-what = The terminal keeps the police dossiers of every resident of the city, and they last from round to round. An NCPD card opens it.
nc-guide-jobs-records-search = [head=2]Searching[/head]
    Enter a name or part of one and press [bold]Search[/bold]. The results are split into the people in the city right now and the city registry.
    You can also enter a trace in the same box: a fingerprint, DNA, a gun serial number or a face code from the [textlink="ID scanner" link="NCGuideJobsNCPDIdScanner"], at least 4 characters long. That needs the [bold]Records[/bold] skill; a name search is open to all. The terminal says whose trace it is and finds the owner's dossier at once. For a serial number it names who the gun is registered to; if the gun is not in the register, that is all you learn.
nc-guide-jobs-records-dossier = [head=2]Dossier and police status[/head]
    1. Pick the resident in the list.
    2. On the [bold]Dossier[/bold] tab choose a status: wanted for questioning, suspected, wanted, detained, arrested, imprisoned, paroled, released, missing, armed and dangerous.
    3. Enter the grounds and press [bold]Apply and log[/bold].
    Every change stays in the action history under your name. The [bold]Wanted[/bold] status gives the person a level 3 wanted level with the city's NPC police (see [textlink="Calls, wanted levels and arrests" link="NCGuideJobsNCPDDispatch"]).
nc-guide-jobs-records-cases = [head=2]Cases, warrants and fines[/head]
    • [bold]Cases[/bold]: open a case on the selected resident, link others to it (suspect, victim, witness and so on), add reports — they cannot be changed afterwards — and change the case status.
    • [bold]Warrants[/bold]: issue a questioning, search, detention or arrest warrant, link it to a case and resolve it once it is served.
    • [bold]Fines[/bold]: enter the article and the amount and issue the fine to the selected resident. A fine's status can be changed to contested, voided or overdue. Fines the NPC police could not collect on the spot land here too.
nc-guide-jobs-records-pawn = [head=2]Pawn log[/head]
    The [bold]Pawn log[/bold] button shows every sale to a pawn buyer this round: the time, the buyer, the seller, what was sold, how many and for how much. That is how stolen goods and people fencing things from a crime scene are found.

## NCPD crime scene

nc-guide-jobs-scene-h = [head=1]Working a crime scene[/head]
nc-guide-jobs-scene-tools = [head=2]Tools[/head]
    • The [color=#58e6d9]forensic scanner[/color] reads fingerprints, fibers and DNA, and its [bold]Findings[/bold] section adds what matters to the police: the firing pin marks on a casing, a gun's serial number and its owner in the register, the time of death and wounds on a body, evidence bag seals and hidden trackers. It needs the [bold]Forensics[/bold] skill.
    • An [color=#58e6d9]evidence bag[/color] seals itself with the first thing put into it.
    • The [color=#58e6d9]NCPD evidence locker[/color] at the precinct opens only for NCPD cards.
nc-guide-jobs-scene-steps = [head=2]Step by step[/head]
    1. Do not handle evidence bare-handed without need: your fingerprints stay on it.
    2. Use the scanner on bodies, casings, guns and things people touched. After the scan the scanner's window opens by itself, and the [bold]Print[/bold] button gives you a paper report.
    3. A casing shows the serial number of the gun that fired it and how many minutes ago the shot was.
    4. A body shows how many minutes the person has been dead, what wounds they have, where, and when the last one was dealt.
    5. Put each piece of evidence into its own bag. The bag seals and its label records what is inside, who sealed it, where and when.
    6. Take the bags to the evidence locker.
    7. Run serial numbers, fingerprints and DNA at the [textlink="records terminal" link="NCGuideJobsNCPDRecords"].
nc-guide-jobs-scene-seal = [head=2]The seal[/head]
    Taking the item out of a bag breaks the seal for good: on examination and on the scanner the bag reads "The seal is broken." Such a bag no longer proves that nobody touched the evidence. An empty bag is not sealed, so you can carry it around.
nc-guide-jobs-scene-ballistics = [head=2]Casings and the weapon register[/head]
    Every gun has a serial number, and every casing it ejects carries its marks. A gun bought at the gun store or issued with a job goes into the weapon register under its owner's name. The register remembers the serial until the round ends, even when the gun itself is gone.
    To check a gun, scan the casings first and then the gun with the same scanner. The scanner says whether the firing pin marks match one of the casings it has already read.

## NCPD tracking

nc-guide-jobs-tracking-h = [head=1]Surveillance[/head]
nc-guide-jobs-tracking-tools = A [color=#58e6d9]GPS tracker[/color] is hidden on a person or a vehicle, a [color=#58e6d9]GPS receiver[/color] shows where the trackers paired with it are, and a [color=#58e6d9]bug sweeper[/color] finds and removes someone else's trackers. Planting a tracker, sweeping and opening the monitoring console need the [bold]Surveillance[/bold] skill; anyone can pair a tracker with a receiver.
nc-guide-jobs-tracking-plant = [head=2]Planting a tracker[/head]
    1. Use the tracker on a GPS receiver to pair it. The tracker's code is on its label. A receiver holds up to 4 trackers.
    2. Step right up to a person or a vehicle and use the tracker on them. After 3 seconds, if you did not move and were not hurt, the tracker is hidden. Only you see the message.
    3. Examine the receiver: each tracker is listed with its district, building and floor, or "no signal".
    An [color=#58e6d9]NCPD GPS tracker[/color] also shows itself on the precinct's monitoring console wherever it is.
nc-guide-jobs-tracking-sweep = [head=2]Bug sweeper[/head]
    Use the sweeper on a person or a vehicle, or in hand to check yourself. After 5 seconds, if you did not move, every hidden tracker is pulled out and dropped next to them. The forensic scanner also shows how many transmitters are hidden on a body, but does not remove them.
nc-guide-jobs-tracking-monitor = [head=2]NCPD monitoring console[/head]
    The console shows the city map with every person as a dot. Right-click a dot to see the name and job. How fresh a dot is depends on the district: in the center the position updates every few seconds, elsewhere less often, and in the Old Combat Zone, the Hot Zone and the Reclamation Zone nobody shows at all. The console also shows open NCPD calls and NCPD trackers. It needs an NCPD card and the Surveillance skill.

## NCPD ID scanner

nc-guide-jobs-idscan-h = [head=1]ID scanner[/head]
nc-guide-jobs-idscan-what = The [color=#58e6d9]ID scanner[/color] reads a SIN or CIN card and checks it against its holder's biometrics. Every NCPD employee has one, and anyone can buy one at the hardware store. The scanner learns the true name even of a stranger.
nc-guide-jobs-idscan-how = [head=2]Checking a person[/head]
    1. Step right up to the person.
    2. Use the scanner on them. The scan takes a couple of seconds; the person sees it coming and can step away.
    3. Read the report:
    • which card they hold in hand or in the ID slot and whose name is on it; if the card number is not on record, the card is forged;
    • whose retina it is, or, with the eyes covered, whose fingerprints; with the eyes covered and gloves on, no biometrics can be taken;
    • whether the card belongs to its holder;
    • the licences of the person the biometrics name;
    • the face code, if the face is uncovered. It can be run at the [textlink="records terminal" link="NCGuideJobsNCPDRecords"].

## NCPD dispatch

nc-guide-jobs-dispatch-h = [head=1]Calls, wanted levels and arrests[/head]
nc-guide-jobs-dispatch-program = [head=2]The Dispatch program[/head]
    NCPD PDAs carry the [bold]Dispatch[/bold] program. A new call arrives as a PDA notification, the dispatcher reads it out on the NCPD band, and the call shows in the program and on the city map. Calls come from:
    • residents, through the Emergency program, free of charge for them;
    • gunfire, picked up by sensors in the patrolled districts;
    • wanted alerts, when someone in the city gets a wanted level.
nc-guide-jobs-dispatch-steps = [head=2]Answering a call[/head]
    1. Press [bold]Take[/bold] in the program. The caller learns you are on the way.
    2. Get there. The call is "on scene" as soon as anyone from NCPD is within 3 tiles of the spot; the spot follows the caller.
    3. Deal with it and press [bold]Close[/bold].
    A call nobody takes within 15 minutes closes by itself. A taken call closes after 30 minutes, and an on-scene call after 10 minutes without being closed.
nc-guide-jobs-dispatch-wanted = [head=2]Wanted levels and the NPC police[/head]
    A player gets a wanted level from 1 to 4 for what the police sees in the patrolled districts: gunfire, assaults, killings. While anyone from NCPD is on shift, the wanted level comes to you first as a call. If nobody takes it within [bold]60 seconds[/bold] (or NCPD has nobody on shift at all), an NPC squad for that level goes after the suspect: a patrol, a stronger patrol, an assault team by AV, MaxTac. Once the call is taken the NPC police stays out — the suspect is yours. Every rise in level brings a new call. More on wanted levels in [textlink="The Street" link="NCGuideStreet"].
nc-guide-jobs-dispatch-arrest = [head=2]Arrests[/head]
    1. Cuff the suspect.
    2. Search them; weapons and evidence go into [textlink="evidence bags" link="NCGuideJobsNCPDScene"].
    3. Check their papers with the [textlink="ID scanner" link="NCGuideJobsNCPDIdScanner"].
    4. At the [textlink="records terminal" link="NCGuideJobsNCPDRecords"] set the status to Detained or Arrested with the grounds, and issue a fine if needed.
    When the NPC police makes an arrest, it takes the fine from the account itself (if there is not enough money, it books the fine in the fine registry), sets the status to Arrested, holds the suspect in a precinct cell and then lets them go. Fines paid on the spot go to the NCPD budget.

## MedCenter

nc-guide-jobs-medcenter-h = [head=1]MedCenter[/head]
nc-guide-jobs-medcenter-intro = MedCenter ("Medical" in the department list) is the city's civilian medicine: clinics, the hospital, the morgue. The chief physician runs the department and its budget, doctors treat, the coroner examines the dead and keeps the morgue's records, the psychologist looks after the mind, the medical technician keeps the equipment running and the intern learns under supervision.
nc-guide-jobs-medcenter-skills = [head=2]Jobs and skills[/head]
    • Chief physician — Diagnostics, Surgery I, Surgery II.
    • Doctor — First aid, Diagnostics, Surgery I.
    • Coroner — Diagnostics, Surgery I, Forensics.
    • Psychologist — Diagnostics.
    • Medical technician — Cyber technician.
    • Intern — First aid.
nc-guide-jobs-medcenter-autodoc = [head=2]Autodoc and budget[/head]
    {""}[color=#58e6d9]Autodocs[/color] stand in the clinics. The patient is laid in the pod, the autodoc shows a quote, and the [bold]Pay and treat[/bold] button charges it to the patient's account — or, if that is short, to whoever pressed it. A quote never goes above [bold]2500 €$[/bold], and Trauma Team subscribers pay with their plan's discount (25%, 70% or 90%). The money goes to the MedCenter budget. If the treatment is cut short, the payment comes back. The city's Trauma Team crew also brings patients to free autodocs.
    The autodoc does not touch cyberware, does not give back lost limbs and does not treat drug dependence — that is the doctors' work.
nc-guide-jobs-medcenter-radio = [head=2]Comms[/head]
    MedCenter headset: [bold]:m[/bold] — the MedCenter band, [bold]:e[/bold] — 911, shared with NCPD and Trauma Team.
    How to treat patients is covered in [textlink="Medicine" link="NCDoctor"].

## Trauma Team

nc-guide-jobs-trauma-h = [head=1]Trauma Team[/head]
nc-guide-jobs-trauma-intro = Armed medical evacuation. Trauma Team flies out to its subscribers and to anyone who paid for a one-off call: operatives provide cover, paramedics stabilize.
    • Operative — Tactical weapons, First aid, AV piloting.
    • Paramedic — First aid, Diagnostics.
    Any operative is the department head and handles the budget at the finance terminal.
nc-guide-jobs-trauma-plans = [head=2]Subscriptions[/head]
    Residents subscribe in the PDA [bold]Emergency[/bold] program. One payment keeps a plan for 24 hours of active world time; paying again extends it. Prices are shown in the program.
    • [bold]Silver[/bold] — arrival within 10 minutes, 25% off every autodoc bill.
    • [bold]Gold[/bold] — within 7 minutes, 70% off at the autodoc.
    • [bold]Platinum[/bold] — within 5 minutes, 90% off at the autodoc.
    A subscriber's biomonitor calls Trauma Team by itself when they fall critical or die. Subscribers call for free; without a plan a one-off call is paid up front. Subscriptions and calls go to the Trauma Team budget.
nc-guide-jobs-trauma-calls = [head=2]Taking a call[/head]
    1. A call arrives as a PDA notification and is read out on the Trauma Team band. The [bold]Dispatch[/bold] program (installed on operative and paramedic PDAs) shows where the patient is and what plan they have.
    2. Press [bold]Take[/bold] — the patient learns you are on the way.
    3. Get to them. The call is "on scene" as soon as anyone from Trauma Team is within 3 tiles; the spot follows the patient.
    4. Stabilize, evacuate and press [bold]Close[/bold]. If the crew reached the patient and they are alive or can still be brought back, everyone from Trauma Team near them (within 20 tiles) gets a bonus: [bold]30%[/bold] of the one-off call price between them, shared equally, from the department budget.
    While a call is taken and you are within 20 tiles of the patient, the NPC police gives you no wanted level for shooting and fighting — as with NCPD staff on duty.
    Being late costs money: if the crew misses the plan's arrival time (10 minutes for a one-off call), the client gets one payment back from the Trauma Team budget. If nobody ever reaches a one-off call, it is refunded in full.
nc-guide-jobs-trauma-npc = [head=2]The city crew[/head]
    When Trauma Team has nobody on shift, or a call is not taken within [bold]60 seconds[/bold], the city's NPC crew takes it. Its AV sets down on open ground 5 to 14 tiles from the patient, the medics walk over, say aloud what they are doing, stabilize the patient and fly them to the nearest free clinic autodoc, where a subscriber pays with their plan's discount.
    • Every autodoc is busy — the patient is left stabilized where they lay.
    • The patient cannot pay for the autodoc — they stay in the pod until they pay in its window or a doctor comes.
    • The city has no autodoc at all — the crew treats on the spot at autodoc prices, if the patient can pay.
nc-guide-jobs-trauma-av = [head=2]The Trauma Team AV[/head]
    Trauma Team has its own AV: a Trauma Team card opens its shutters, a 30 mm cannon sits in its nose, and the gunner console needs the AV gunner skill. Flying is covered in [textlink="Transport" link="NCGuideTransport"].
    Comms: [bold]:t[/bold] — the Trauma Team band, [bold]:e[/bold] — 911; operatives also carry a Trauma Team radio.
nc-guide-jobs-trauma-supply = [head=2]Supplies[/head]
    Dressings, blood, defibrillators, ammunition, AV fuel and fans come from the [color=#58e6d9]Trauma Team supply vendomat[/color]. Only a Trauma Team card opens it, the department budget pays for everything, and the goods land straight in your hands. Stock refills every round.
nc-guide-jobs-trauma-subscribers = [head=2]Subscriber console[/head]
    The [color=#58e6d9]subscriber console[/color] lists every subscriber in the city right now: the plan, how long it is still paid for, what the biomonitor reads (stable, bleeding, critical, no life signs) and where they are. The worst off come first, then Platinum, Gold and Silver. A Trauma Team card opens it.

## Corporations

nc-guide-jobs-corp-h = [head=1]Militech and Biotechnica[/head]
nc-guide-jobs-corp-intro = The field offices of two corporations. They earn through [textlink="sales contracts" link="NCGuideJobsCorpContracts"]: staff make or obtain goods and hand them in as a lot. The director is the department head: budget, salaries, supply and the radio cipher.
nc-guide-jobs-corp-militech = [head=2]Militech: jobs and skills[/head]
    • Director, quartermaster — Pistols.
    • Operations lead, operative — Tactical weapons, Pistols.
    • Security specialist — Pistols, Surveillance.
    • Combat medic — First aid, Pistols.
    • Technician — Electronics, Fabrication.
    • Netrunner — Electronics, Hacking.
    • Rigger — Driving, Vehicle repair.
nc-guide-jobs-corp-biotechnica = [head=2]Biotechnica: jobs and skills[/head]
    • Director, agronomist — no skills needed.
    • Operations lead, operative — Tactical weapons, Pistols.
    • Medtech — First aid, Pharmacology, Cyber technician.
    • Paramedic — First aid, Diagnostics.
    • Technician — Fabrication.
    • Netrunner — Electronics, Hacking.
    • Rigger — Driving, Vehicle repair.
nc-guide-jobs-corp-supply = [head=2]Supply[/head]
    The director orders materials and supplies at the [color=#58e6d9]supply terminal[/color], which only the director's card opens.
    1. Pick the lots (no more than 30 per order) and press [bold]Order[/bold]. The cost comes out of the department budget.
    2. A few minutes later (the time shows in the order list) a cargo AV lands on the corporation's cargo landing pad. Staff get a notification and the spot is marked on their city map.
    3. Click the AV: the cargo comes out onto the pad in locked supply crates that a corporation employee's card opens, and the AV flies off.
    Orders last only until the round ends.
nc-guide-jobs-corp-cipher = [head=2]Radio cipher[/head]
    The Militech ([bold]:i[/bold]) and Biotechnica ([bold]:b[/bold]) bands are ciphered. If a corporate key has fallen into the wrong hands — lost, stolen or bought on the black market — the director changes the cipher:
    1. Go to your department's finance terminal.
    2. Choose its alternative action [bold]Change radio cipher[/bold] (Alt+click or the context menu).
    3. The keys in headsets your staff are wearing right now move to the new cipher. Every other key falls silent on that band.
    Staff who come on shift later get keys with the new cipher. The cipher is kept between rounds. The Militech radio works without a key, so a cipher change does not cut it off.

## Sales contracts

nc-guide-jobs-contracts-h = [head=1]Sales contracts[/head]
nc-guide-jobs-contracts-intro = At the start of the round a corporation's sales contract console draws 4 open contracts from the common pool: lots of weapons, gear, finished implants, drug doses and other goods. A contract has no deadline, but it can only be fulfilled in full.
nc-guide-jobs-contracts-accepted = [head=2]What counts[/head]
    • Items of exactly the kind the contract names; a stack counts per unit.
    • Implants only fully assembled, with every part they need; when the contract says so, the assembly must have passed its bench test.
    • Drugs as doses of the right formula in batch packaging, at the stated grade or better; when it says "QC certified", the batch must have passed full quality control.
    The pallet does not count living creatures or anchored things.
nc-guide-jobs-contracts-steps = [head=2]Fulfilling a contract[/head]
    1. Open the sales contract console. Each contract shows how much of each good is already on the pallet and how much is needed, and the reward — how much goes to the department and how much to the corporation.
    2. Put the goods on the [color=#58e6d9]sales pallet[/color] next to the console (no more than 2.5 tiles away), loose or in crates and boxes: contents count too.
    3. Press [bold]Check pallet[/bold] to refresh the count.
    4. When everything is there, press [bold]Fulfil[/bold].
    The goods are taken and a new contract replaces the fulfilled one. Any employee of that corporation can fulfil contracts.
nc-guide-jobs-contracts-money = [head=2]Where the money goes[/head]
    The reward is split in half: one half to the department budget, which pays the salaries, the other to the corporation's own account. No employee is paid the reward personally.
nc-guide-jobs-contracts-wrong = [head=2]What can go wrong[/head]
    • "The pallet does not hold everything the contract asks for" — a partial delivery is not accepted.
    • A stack gives up exactly as many as needed, but a drug package goes whole, even when it holds more doses than required.
    • Items that match no requirement stay on the pallet.
    • With no pallet nearby, the console says so.

## Zhirafa

nc-guide-jobs-zhirafa-h = [head=1]Zhirafa[/head]
nc-guide-jobs-zhirafa-intro = The city's sanitation service. Zhirafa has no other income: the department lives on its staff cleaning up the city. The job is sanitation worker; no skills needed, and you start with a mop in hand. Any worker counts as the department head at the finance terminal. Comms — [bold]:z[/bold].
nc-guide-jobs-zhirafa-depot = [head=2]Cleanup depot[/head]
    The [color=#58e6d9]cleanup depot terminal[/color] and the [color=#58e6d9]cleanup depot pallet[/color] stand together: the pallet no more than 2.5 tiles from the terminal.
    1. Collect trash, casings, abandoned things — anything.
    2. Pile it all on the pallet, loose or in crates and bags.
    3. Open the terminal: it shows how many items are on the pallet, the total, your bonus and the budget's share.
    4. Press [bold]Hand in[/bold]. Everything counted disappears from the pallet.
nc-guide-jobs-zhirafa-pay = [head=2]Pay[/head]
    Every item pays [bold]5 €$[/bold]; a crate or bag counts as an item too, along with every item inside. [bold]30%[/bold] of the total goes to your account as a bonus, [bold]70%[/bold] to the Zhirafa budget, with no bank fee. Only Zhirafa staff can hand in.
nc-guide-jobs-zhirafa-refused = [head=2]What is refused[/head]
    • Living creatures and anchored things — they are not counted.
    • Anything printed on a lathe: it is not paid for and stays on the pallet. Do not put printed things in crates — a crate goes with everything in it.
nc-guide-jobs-zhirafa-mop = [head=2]Mopping[/head]
    The mop pays too: every 10 units of dirt taken off the floor (water does not count) earn the same 5 €$ with the same 30 to 70 split. A remainder under 10 units carries over until the round ends. After a payout a "Floor cleaned" message pops up.

## News54

nc-guide-jobs-news-h = [head=1]News54[/head]
nc-guide-jobs-news-intro = Night City's news network. The job is [bold]Media[/bold]; no skills needed. Media photographs what happens in the city with a press camera, files the shots with the newsroom and publishes stories. A story's royalty goes to the author's own account, the network's share to the News54 budget, which pays the salary.
nc-guide-jobs-news-kit = [head=2]Gear[/head]
    You start with a press camera (around the neck), a News54 headset ([bold]:n[/bold]) and a police scanner: it plays the NCPD band and 911 out loud but cannot transmit on them.
    The hardware store sells press cameras too, but only News54 staff can file photos and publish stories: by job, or with News54 access on a card or PDA in hand or in the ID slot.
nc-guide-jobs-news-fm = [head=2]News54 FM[/head]
    Every published story is read out on [bold]News54 FM[/bold] ([bold]:r[/bold]). Any headset with the common key hears it; nobody can speak on it.
nc-guide-jobs-news-pages = [head=2]More[/head]
    • [textlink="Press camera and photo grading" link="NCGuideJobsNewsPhotos"]
    • [textlink="Filing photos and publishing a story" link="NCGuideJobsNewsPublish"]

## News54 photos

nc-guide-jobs-photos-h = [head=1]Press camera and photo grading[/head]
nc-guide-jobs-photos-camera = [head=2]Taking a photo[/head]
    1. Hold the press camera in hand.
    2. Click a spot no more than 10 tiles away. The camera takes a 9×7 tile frame around that spot, the way you see it.
    3. The photograph lands in your hands at once. Use it in hand to look at it.
    There are 3 seconds between shots. One player can take 40 photos per round; after that the camera's memory is full.
nc-guide-jobs-photos-points = [head=2]What earns points[/head]
    The newsroom counts only what was in the frame and what you could see yourself; you never count.
    • A corpse — 25, a person down — 15. If they have been down for more than 10 minutes, it is old news: half.
    • A fight caught on camera — a person hit within the last 15 seconds — 15.
    • A notorious face — 40.
    • Trauma Team — 12, police — 8: NPCs and players of those departments alike.
    • Fire — 10 for each burning thing.
    • A wanted player — 8 per wanted level.
    • A ganger — 4, plus 10 for the gang when three or more are in the frame.
    One person can count under several headings at once.
nc-guide-jobs-photos-bonus = [head=2]Framing and freshness[/head]
    • The main subject (the one with the most points) right in the center adds up to +30% of its points.
    • Every subject after the first adds +3, no more than +15 in all.
    • A photo filed within 5 minutes is worth everything. After that it loses value and by 30 minutes is worth half.
    • If anyone already filed someone in the frame earlier, that subject's share of the points is worth half.
nc-guide-jobs-photos-grades = [head=2]Grade and value[/head]
    {""}[bold]S[/bold] — 150 points or more, [bold]A[/bold] — 100, [bold]B[/bold] — 60, [bold]C[/bold] — 30, less — [bold]D[/bold]. Each point is worth 2 €$. The grade and the full breakdown show in the newsroom terminal's window once the photo is filed.

## News54 publishing

nc-guide-jobs-publish-h = [head=1]Filing photos and publishing a story[/head]
nc-guide-jobs-publish-file = [head=2]Filing a photo[/head]
    1. Go to the News54 newsroom terminal.
    2. Use a photograph on it. The terminal grades it, files it under your name and takes the print.
    3. The photo appears in the terminal's window with its grade, points, value and breakdown. One you do not need can be removed with [bold]Discard[/bold].
    Each shot can be filed only once, and a blank photo is refused. Filed photos wait for your story until the round ends.
nc-guide-jobs-publish-steps = [head=2]Publishing a story[/head]
    1. Write a headline (required, up to 80 characters) and the text (up to 800 characters).
    2. Tick [bold]In the issue[/bold] on up to three of your filed photos.
    3. Press [bold]Publish[/bold].
    The story goes to the whole city's chat as a News54 bulletin with the announcement sound: the headline, the first 200 characters of the text, links to the photos and [bold]Read[/bold] for the whole article. It is also read out on News54 FM. The byline is the name on your ID card.
nc-guide-jobs-publish-money = [head=2]Money and limits[/head]
    The value of the chosen photos is paid at once: [bold]70%[/bold] to you as a royalty, [bold]30%[/bold] to the News54 budget. A story without photos earns nothing. The same author can publish the next story after 5 minutes.

## Residents

nc-guide-jobs-residents-h = [head=1]Residents[/head]
nc-guide-jobs-residents-intro = A resident is a citizen with no job. They have no department, budget or salary — and no boss either: the role needs no skills, and every point can go wherever you like.
nc-guide-jobs-residents-money = [head=2]Making money[/head]
    • Fixers hand out jobs: deliveries, thefts, hits, talks and much more.
    • The Dealer skills open street fixers in the PDA Dealer program, so their work can be taken from anywhere.
    • Pawn buyers pay cash for goods — 35% to 65% of the street price, depending on whom you go to.
    • Cars, leases and things can be sold to other players.
    • Money can be borrowed at an ATM or from a loan shark, but it must be paid back with interest.
    More in [textlink="The Street" link="NCGuideStreet"] and [textlink="Money" link="NCGuideMoney"].
nc-guide-jobs-residents-limits = [head=2]What a resident cannot do[/head]
    Only the staff of those organizations can fulfil corporate contracts, hand in trash at the Zhirafa depot or file photos with the News54 newsroom. A resident can buy a press camera, but the newsroom will not take their photos.

## Biotechnica production

nc-guide-jobs-bio-h = [head=1]Biotechnica production[/head]
nc-guide-jobs-bio-intro = Biotechnica feeds the city, fuels it and grows donor organs. All of it runs on processing machines: pour the stock in, and while the machine has power it turns it into the product batch by batch. Examine a machine to see what it is doing and what it lacks.
nc-guide-jobs-bio-machines = [head=2]Machines[/head]
    • [color=#58e6d9]Fermenter[/color]: starch mash into wash.
    • [color=#58e6d9]CHOOH2 still[/color]: wash into CHOOH2 canisters.
    • [color=#58e6d9]Protein vat[/color]: nutrient and SCOP culture into protein biomass.
    • [color=#58e6d9]Food processor[/color]: biomass into kibble or SCOP bars (pick which in the machine's menu).
    • [color=#58e6d9]Organ bioreactor[/color]: cell culture, nutrient and growth factor into a donor organ. Only someone who knows pharmacology can choose the organ.
nc-guide-jobs-bio-fuel = [head=2]CHOOH2 fuel[/head]
    1. Plant fuel wheat seeds in a hydroponics tray and harvest the crop.
    2. Grind the bushels in a grinder: you get starch mash.
    3. Pour 100u of mash into the fermenter. A minute later it is wash.
    4. Pour 100u of wash into the still. A minute later a full CHOOH2 canister appears beside it.
    Canisters fuel AVs and cars and fill contracts.
nc-guide-jobs-bio-food = [head=2]Protein food[/head]
    1. Pour nutrient (a jug from supply) and a little SCOP culture (a vial from supply) into the protein vat: a batch takes 30u of nutrient and 2u of culture.
    2. A minute and a half later the vat holds 100u of protein biomass.
    3. Pour the biomass into the food processor and pick kibble or SCOP bars in its menu.
    Kibble and SCOP fill contracts, and the city's grocery vendomats sell them too.
nc-guide-jobs-bio-seeds = [head=2]Licensed seeds[/head]
    Biotechnica seeds give bigger harvests, but the crop gives no new seed: the extractor gets nothing out of it. Residents buy them at the Biotechnica seed vendomat, and all the takings go to the department budget. Biotechnica orders its own seeds at the supply console.
nc-guide-jobs-bio-organs = [head=2]Growing organs[/head]
    1. Pour 10u of cell culture, 30u of nutrient and 5u of growth factor into the bioreactor (all of it comes from supply).
    2. Open the bioreactor's menu and pick the organ: heart, lungs, liver, kidneys, stomach or eyes. This takes the Pharmacology skill.
    3. Four minutes later the organ appears beside the bioreactor. It transplants like any other.
    Organs fill contracts, and MedCenter and Trauma Team arrange their own deals with Biotechnica.
