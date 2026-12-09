<!-- SPDX-License-Identifier: LicenseRef-OpenSpace-AgentPrompts-Restricted -->

# AGENTS.md

## User Request Scope

- Work only within the scope of the user's request. A question or a request to investigate authorizes diagnosis and an answer. Apply fixes only when the user asks for changes.
- When the user says they handled an issue themselves, stop work on it. Resume edits or run further verification only if they ask.

## How To Use Repo Guidance

At the start of a task:

- Read every file under `.agents/rules/`.
- Read every skill under `.agents/skills/` that matches the request.
- If a nearer subtree `AGENTS.md` exists for the files you are touching, read it as scoped guidance in addition to this file.
- Re-read the relevant rules and skills after context compaction, after `.agents/` changes, or after a long pause. Do not repeatedly reload unchanged guidance for every short follow-up in the same task.
- If the task is large research or a long implementation, keep a temporary scratch file for important findings and delete it before finishing.

Rules are always-on and must always be followed. Skills are loaded by topic.

## Skill Routing

Always load these skills:

- `ss14-naming-conventions`
- `ss14-ecs-prototypes`
- `ss14-upstream-maintenance`

If writing or editing C# gameplay code:

- `ss14-ecs-components`
- `ss14-ecs-entities`
- `ss14-ecs-prototypes`
- `ss14-ecs-systems`
- `ss14-events`
- `ss14-prediction`

If the C# change is large or the task needs reviewable notes:

- `ss14-documentation-writing`

If the code touches hot paths, `Update()`, or frequently raised events:

- `ss14-standard-optimizations`

If the task adds or changes player-facing text:

- `ss14-localization-strings`
- `ss14-localization-code` when the change also touches `Loc.GetString(...)`, `LocId`, popup text, or localized component fields

If the task touches network events, `NetEntity`, replicated state routing, or shared/server/client message flow:

- `ss14-netcode`

If the task touches `Appearance`, `GenericVisualizer`, visual state enums, or sprite-layer toggles:

- `ss14-graphics-generic-visualizer-appearance`

If the task touches sprites, RSI metadata, overlays, shaders, or custom client visual effects:

- `ss14-sprite-overlays-shaders`

If the task adds tests or you need to choose the right test layer:

- `ss14-tests-authoring`

If the task is about learning or explaining SS14 architecture, first features, or where code belongs:

- `ss14-prototype-basics`
- `ss14-ecs-basics`
- `ss14-client-server-shared`

If the task is about bug hunting, VV, logs, breakpoints, or runtime inspection:

- `ss14-debugging-workflow`
- `ss14-common-api-patterns`

If the task touches common gameplay helpers such as entity-system methods, spawning, prototypes, audio, popups, or random:

- `ss14-common-api-patterns`
- `ss14-audio` when the work changes audio routing, sound assets, sound collections, or predicted sound feedback

If the task ports code or assets from another repository, or needs license or attribution guidance:

- `ss14-porting-and-licensing`

If the task is about how to use AI tools effectively in this repo:

- `ss14-ai-workflow`

If the task touches atmospherics, gases, fire, pressure, pipes, atmos devices, or atmos UI:

- `ss14-atmos`

If the task touches transforms, coordinates, grids, maps, anchoring, movement, collision, fixtures, or physics:

- `ss14-transform-physics`

If the task touches PVS, visibility, network interest, PVS filters, PVS overrides, or code that must tolerate entities leaving PVS:

- `ss14-pvs`

If the task edits XAML windows, controls, code-behind, or client UI layout:

- `ss14-ui-xaml`

If the task edits BUI flows, UI keys, BUI state/messages, or `BoundUserInterface` classes:

- `ss14-ui-bui`

If the task edits EUI flows, `BaseEui`, `EuiStateBase`, `EuiMessageBase`, or admin/debug UI sessions:

- `ss14-ui-eui`

If the task touches database models, EF Core contexts, migrations, persistence services, or schema compatibility:

- `ss14-databases-migrations`

If the task touches NPCs, HTN, pathfinding, steering, mob AI, AI debug overlays, or NPC prototypes:

- `ss14-npc-ai`
- `ss14-standard-optimizations` for high-frequency simulation or perception code
- `ss14-transform-physics` when physical movement, city navigation, portals, maps, grids, or Z-levels are involved

If the task touches the world infrastructure under `_NC/LivingCity` (active world time, character party references, police registries):

- `ss14-gameplay-feature`
- `ss14-databases-migrations` when authoritative persistence or schema compatibility is involved

If the task touches the Night City Bank, ATMs, cash, salaries, department budgets, corporate sales contracts or financial UI:

- `ss14-gameplay-feature`
- `ss14-databases-migrations` when accounts, journal, fee rates or salaries are persisted
- `ss14-ui-bui` for ATM, terminal or PDA program BUIs; `ss14-ui-eui` for the admin window

If the task touches police records, the wanted/fine registries, or the NCPD records terminal:

- `ss14-gameplay-feature`
- `ss14-databases-migrations` when records or fines are persisted

If a task spans multiple gameplay/resource areas and you need a broad map first:

- `ss14-gameplay-feature`
- `ss14-prototypes-locale`

If another skill clearly matches the request, load it too.

## Scope

This repository is a large RobustToolbox/SS14-based Night City 2045 overhaul with a clear split between gameplay code, client code, and content data:

- `Content.Shared/`, `Content.Server/`, `Content.Client/`: main shared/server/client content assemblies. Original Night City gameplay belongs under their `_NC/` subtrees.
- `Content.Server.Database/` and `Content.Shared.Database/`: database and persistence projects.
- `Resources/`: prototypes, locale, maps, textures, audio, guidebook/server info, and other content data.
- `Content.Tests/`: NUnit content/unit tests.
- `Content.IntegrationTests/`: NUnit integration tests that boot larger client/server slices.
- `Content.YAMLLinter/`: repository YAML/prototype/content validation tool.

## Working Style

- Make the smallest change that fully solves the task.
- Respect existing folder and system boundaries; do not create new `Misc` buckets.
- Do not mix feature work, bug fixes, refactors, and mapping sweeps unless the task clearly requires it.
- Read nearby systems, prototypes, and tests before introducing a new pattern.
- Prefer expanding an established feature path over inventing a parallel architecture.

## Engine Boundaries

- Do not edit `RobustToolbox/` or other engine-side files unless the task explicitly requires it.
- Prefer fixing gameplay behavior in content code before assuming an engine change is needed.
- For original Night City behavior, use the existing `_NC` folders. When extending inherited upstream behavior, first inspect the actual owner and prefer a narrow hook or patch over copying the subsystem into `_NC`.
- When you must touch an upstream content file, keep the diff narrow and preserve surrounding structure and style.
- When adding or changing NC-specific code in an inherited file outside any `_NC` path, mark it when the surrounding file already uses edit markers or the change would otherwise be hard to distinguish:
  - Single added or changed line: append `// NC` as an inline comment.
  - Multiple lines: wrap with block markers:

```csharp
// NC-Edit-Start
...code here...
// NC-Edit-End
```

- Keep edit-marker ranges as narrow as practical. For files that do not use `//` comments, use the native comment syntax while preserving `NC-Edit-Start`, `NC-Edit-End`, and `NC`.

## Assembly Placement

- Put NC shared data, shared events, networked state, and predicted logic in `Content.Shared/_NC/`.
- Put NC server authority, persistence orchestration, and non-predicted simulation in `Content.Server/_NC/`.
- Put NC visuals, overlays, XAML, and BUI front-ends in `Content.Client/_NC/`.
- Do not make shared projects depend on client-only or server-only projects.

## Night City Architecture

- The old city zone system (`city-zones.yml`, the zone editor, City Connectivity, CityGraph, Room/Portal Graph, zone templates and `NCCityLocation`) was removed together with housing purchase and Fixer missions. Districts and buildings now live in the city atlas (`NCCityAtlasSystem`, prototype `ncCityAtlas` in `Resources/Prototypes/_NC/City/atlas.yml`): building outlines are detected from NavMap walls and doors (`NCCityBuildingIndex`), and the atlas stores only district outlines and building name points. Do not reintroduce the old zone system or per-room markup.
- The city map window (`NCCityMapSystem`, keybind `NCOpenCityMap`) is the player's map: grid, detected buildings, district outlines and names. Admins with the Mapping flag name buildings and draw districts in it; edits autosave to server UserData `/CityAtlas/<id>.yml` and override the prototype until that file is copied into `Resources/Prototypes/_NC/City/`.
- Roles are the Night City organizations' jobs (`Resources/Prototypes/_NC/Roles/`): NCPD, MedCenter (`MedicalNC`), Trauma Team, Militech and Biotechnica field offices, and Zhirafa; residents join as Passenger. They use the vanilla job/department system and job spawn points. The old employment, personnel consoles, payday, the Agent device and the Living City NPC simulation stay removed; the economy is the Night City Bank (`NCBankSystem`, `_NC/Bank`): persistent character and department balances (operation history is kept in memory for the current round only), bank fees on cash deposits and transfers, per-job salaries paid every payday from the department account, ATMs, department finance terminals, the PDA bank program and the `ncbank` admin window. Militech and Biotechnica earn through corporate sales contracts (`NCCorpContractSystem`, `_NC/Corporations`, prototypes `ncCorpSales`/`ncCorpContract`): each round the sales console draws random contracts from the pool (items, finished bench-tested implants, pharmacology doses), employees fulfil them in full from the sales pallet, and the reward is split between the field department and the corporation account. Automatic city/HQ budget funding is not designed yet; budgets are topped up by admins. Fixers (`NCFixerMissionSystem`, `_NC/Fixers`, prototypes `ncFixer`/`ncFixerMission`/`ncFixerEncounter`/`ncMissionOwner`) are fixed NPC objects that give missions (delivery, retrieval, sabotage, elimination, collection, beating — the target must end down but alive; recon — someone has to stand at several points of an owner's ground; laundering — dirty money lands on the taker's account and must be wired to a fee-free shell company account, the rest is taken back on failure; retrievals can spawn a terminal that is hacked for the shard, deliveries can start with goods the fixer hands over, and talks fail the moment the defenders turn on the crew (a fight with a stranger does not end the job); the people at a talk or an escorted recon are its other side, so they treat the crew at worst as neutral and a pit fight the talk sets up may be fought with a blade, not a gun). Police work adds two kinds: a scene (`Investigation`: every `NCMissionClue` prop has to be read with a forensic scanner by the crew and the evidence among them reaches the drop in sealed, unbroken evidence bags) and a tail (`Tail`: the subject walks from the objective past a few stops to a `tailDestination` hideout; a GPS tracker has to be on them when they arrive, and a crew member in their face for too long blows it). A mission with `searchRadius` shows its objective as a circle with an offset centre instead of an exact marker and names only the district. Fixers with an `employer` keep their stories for that employer's staff; the journal shows such a chapter as off duty otherwise. The current fixers are John "Insider" Doe (a net terminal, pays by wire), Vladimir "Vlad" Grigoriev, Tabitha "Jay" Jones, Josie Feng and Pieter Botha (cash in person) and Declan Vance (by wire); the Scavengers gang holds the Hot Zone; fixers give one active mission per character with a time limit, from a personal pool of up to five jobs drawn only from those the character can take (reputation, employer, map) and drawn again after every completed job, places picked from mapped `NCMissionMarker` entities (kind + owner) and named through the city atlas, defenders spawned at guard markers when the mission is taken, payment by dead drop, in person or bank transfer, and a shared street reputation stored per character and shown as a level bar in the character window (mirrored to the body by `NCStreetReputationComponent`). Story lines (`NCStorylineSystem`, `_NC/Fixers/Story`, prototype `ncStoryline`, content in `Resources/Prototypes/_NC/Fixers/Stories/`) chain weight-0 fixer missions into chapters that can sit with different fixers: a chapter with several options is a choice, a job's outcome moves the story on, branches, retries or ends it, story flags remember choices and waits between chapters count active world time. A story runs once per round and nothing is kept between rounds: whoever takes its first job holds it, everyone who works one of its jobs (the crew) joins its team, the team shares the progress and the flags and any member can take the next chapter, and for everyone else the story is gone until the next round (`nc_story_state` is no longer read or written). The `ncstory` admin command shows or sets a team's progress and `reset` frees a story for anyone. A story under way stays in each team member's job window as a journal (`NCStoryJournalComponent`, kept by `NCStorylineSystem.Journal`) that names only the chapter at hand: whom to meet and where (through the city atlas), for a choice every fixer to hear out and where, without giving away what each way is (the player learns that from the scene), how long a wait has left, or that the job is running. A chapter starts with a meeting (`start: Meeting`, the default: opening the fixer's window plays the option's dialogue `scene` and starts a plain chapter's job at once, while a choice or a story's opening ends on buttons) or a call (`start: Call`: the job starts wherever the character is). Scenes, talks and the fixer window are drawn as visual novel dialogue (`Content.Client/_NC/Fixers/Dialogue`): the speaker drawn large from the fixer's optional `portrait` or its own sprite, and the line typed out beside it. A story scene also plays for the crew standing within 7 tiles of the one whose story it is (the crew of the job running now and the one they last finished a job with this round), without its choices and with that character speaking the player's lines. Crews (`NCFixerMissionSystem.Crew`): the player who takes a job leads it and invites up to three others standing at the same fixer, who join from their own fixer window; every member works the job and gains or loses its street reputation and story credit, the reward of a job paid in person or by transfer, with the side objective bonuses earned while it ran, goes to whichever crew member collects it at the fixer (by transfer to their own account from a fixer who pays that way), and each joining member brings more defenders to every guarded place of the job. The fixer window is sent to each viewer as its own message because pools, reputation and crews are personal. Talks (`NCConversationSystem`, `_NC/Fixers/Conversation`, prototype `ncConversation`, mission kind `Talk`) are conversations with an NPC at the objective: each line lands by chance (better with street reputation level) and moves a rapport counter to a goal or a floor, gestures can cost bank money or call out a fighter (who steps in at the place's `Arena` mission marker, else by the partner's table; while the bout is on the partner's people hold still and ignore stray blows from either fighter, and a fighter who gives up has lost), and a line can end the talk or set the guards on the speaker; only the crew of the job can talk to its partner. Hazards (`NCHazardSystem`, `_NC/Combat/Hazards`, prototypes in `Entities/Structures/HotZone/hazards.yml`): harmful air zones (toxic ash, splinter dust, nanite fog) that a breath mask cuts down, ruins that creak and then come down on whoever stays under them, sinkholes that only trigger at a run, live floor plates and blade arms; traps are made safe one by one with a multitool or all at once by hacking their network's control panel. Radiation stays the vanilla `RadiationSource` fallout. Bosses (`NCBossSystem`, `_NC/Combat/Bosses`, component `NCBoss`) fight on top of the normal NPC AI: real cyberware is fitted when they appear and switched on and off by distance to the target (`Cyberware` abilities), and scripted abilities fire on cooldowns or at shares of their endurance (trauma counted from `NCCombatImpactConfirmedEvent`): projectile bursts, swarm clouds, summoned help, lights-out, stealth while out of reach, pounces and lines. Ripper, Skippy and the Diggers live in `Entities/Mobs/Humanoid/Bosses/ripper.yml`. The Hope Reborn campaign (Tales of the RED, adapted in our own words) lives in `Fixers/Stories/`: act 6 "Ripping the Ripper" (`NCStoryHopeRipper`) starts with Josie Feng sending the runner to Marianne Freeman at The Forlorn Hope, then splits into Harry the Shrimp's con (talk at the Redline, Ziggurat sewer map, port crate, the deal in a Marina office, the tunnel sting, the Rocklin vault footage) and Valence's hard way through the Hot Zone (Skippy at the Ashcroft Hotel, then Ripper); a blown con branches into the hard way. Missions can dress their objective's building with props (`props`, placed at `Prop` markers): side objectives (`NCMissionBonus`: rescue a prisoner, bring evidence to the fixer's drop) add to the job's reward (wired to the leader if earned after the job ended) and set story flags for the crew, chained prisoners (`NCShackled`) need their key, loot (`NCMissionLoot`) becomes the finder's once picked up, and Ripper's den adds an escape hatch with a self-destruct charge (`NCSelfDestruct`) that he arms when cornered; mission entities never go into the city map snapshot. Break-ins (`heist` on a terminal retrieval, `NCFixerMissionSystem.Heist`) run on a timeline: Diggers cut a breach wall at the objective, the vault terminal at a prop marker can be hacked from halfway through to silence the alarm and steer the camera, the alarm sounds after the breach and a squad storms in minutes later, and the footage only comes out with the witness in frame. Escorted recon (`partner` + `moments` on a recon job, `NCFixerMissionSystem.Sting`): the partner and escort wait at the first point and follow the leader once met (street NPCs follow a `FollowTarget` blackboard key), each point the partner is led to raises the next conversation moment the crew must talk past, and suspicion at the talk's floor (`lostEffect: Hostile`) turns it into a fight that fails the job. Its places are new mission owners (`hope_owners.yml`, markers in `Entities/Fixers/markers_hope.yml`) that mappers have to place. The NCPD story "A Call at Two" (`NCStoryNCPDTwoAm`, `Fixers/Stories/ncpd_two_am.yml`, inspired by a CD PROJEKT RED short story and retold in our own words) is the precinct's tutorial and belongs to NCPD staff through its contacts Olivia Tran (night dispatcher) and Det. Brian Mercer (diner booth), both `employer: NCPD`: the call (a search circle), the scene (scan and bag the casings into Brian's evidence-locker drop), the morgue, the depot paper trail (the casing serial leads to the NCPD's own depot through the records search), the witness talk, the shop search and seizure, the courier tail, Quill's deck under a Sixth Street ambush, and the diner choice: take Brian's deal (wipe the depot server), go to Internal Affairs (Olivia's dossier to a drop) or lie for Mateo (talk him out of the city). Its places (`ncpd_owners.yml`, markers in `Entities/Fixers/markers_ncpd.yml`) are for mappers to place on the central island. Rentable properties (`NCPropertySystem`, `_NC/Housing`) replace the old housing: mappers place `NCPropertyMarker` entities (id, name, hourly rent) inside apartments, garages, restaurants or clinics; the floor is flood-filled from the marker up to walls and doors, back rooms whose doors all open into it join, and the doors left on the edge lock to per-door key cards. The real estate agency terminal (terms and prices in the `ncRealEstate` prototype) rents vacant properties with rent prepaid in hours of active world time, extends and ends leases, cuts duplicate cards, changes the locks, resells a lease to another character by bank transfer to the seller and marks one lease per character as home, where every role is moved on entering the round (onto a bed inside, else just inside the first door); expiry or cancellation changes the locks and leaves the contents inside. Leases persist in `nc_property`. Shops are NPC vending machines (`NCShopSystem`, `_NC/Shops`, catalogs in `ncShopCatalog` prototypes): every purchase is paid straight from the buyer's bank account (the money leaves the economy), each machine holds a fixed stock that refills every round, every catalog line names a category (`ncShopCategory`) and the window shows one tab per category the shop sells, goods go into the buyer's hands, furniture is sold only as flatpacks (a non-item entry would appear at the nearest `NCShopPickupPoint`). Retail prices stay above what corporate contracts pay per unit; the gun store sells only 9x19mm and 11mm pistols and their ammunition, the cyberware store only non-combat implants; 12mm handguns and revolvers, combat weapons, hand grenades and explosives (frag, shrapnel, incendiary, flashbang, smoke, tear gas, EMP, pipe bomb, C4), combat cyberware, armor, street and clinical pharmacology and flatpacked fabricators are sold only by the black market vendomat (`NCShopBlackMarket`); the one exception is the clothing shop's edgerunner jackets (`NCClothingOuterJacketEdgerunner*`), kevlar-lined outerwear with a glowing collar. Player-run shops are not planned. The guns from the Cyberpunk RED weapon cards (`Entities/Objects/Weapons/Guns/Cards/`, art in `_NC/Objects/Weapons/Guns`) each come with their own magazine that fits any gun of its calibre class; long guns use a 64x32 `big.rsi` at scale 0.7 beside a 32x32 `tiny.rsi`, and exotic ones are never printed. NPC gear (`Loadouts/`, event puppets) arms ordinary NPCs only with 9x19mm and 11mm guns or shotguns; 12mm and heavier guns and rifles are left to elite NPCs (gang bosses, security chiefs, commanders) and bosses. NPCs reload an empty gun in hand from what they carry (`NCNpcReloadSystem`, the NC branch of the upstream `RangedCombatCompound`): a spare magazine swapped in (the empty one drops), or rounds from loose cartridges, boxes and speedloaders into tubes and cylinders. Pawn buyers (`NCPawnSystem`, `_NC/Pawn`) are fixed NPC people, each with its own pallet (`NCPawnPallet`) within a couple of tiles: sellers pile goods on the pallet (crates and bags count with their contents), talk to the buyer and sell, cash is handed over in person and the goods are destroyed; the three buyers pay 35%, 50% and 65% of a street value from the `ncPawnPrices` prototype (explicit prices for mission goods and combat cyberware, 90% of retail for shop goods, material value plus 10% for anything a lathe printed, loose materials by sheet, then categories, else junk; cash, IDs, PDAs, key cards, brains and mobs are refused), condition lowers the price, and every sale goes into a round log shown under the pawn log button of the NCPD records console. Cyberware can be fitted in one step by `NCCyberwareAutoInstallSystem` (`_NC/Medical/Cyberware/AutoInstall`): it fits the hardware an implant depends on (body power bus and cell, neural link, muscle-bone laces, a cyberarm and power drive for arm modules), completes skeletal anchoring and calibrates. It backs the admin-spawned event `NCAutoImplanter` booth and role cyberware presets (`ncCyberwarePreset`, added to a job through `AddComponentSpecial` with `NCCyberwarePreset`), which are fitted once per character after its medical state loads and recorded in `nc_cyberware_preset_grant`; Trauma Team paramedics and operatives get a linear frame Sigma.
- Low-population medicine: the clinic autodoc (`NCAutodocSystem`, `_NC/Medical/Autodoc`, entity `NCAutodoc`) quotes the treatment of the patient lying in it (wounds by severity, infection, foreign bodies, bones, tendons, joints and nerves, organs, blood, systemic burdens, resuscitation), bills the patient's account (else whoever pressed start) into the MedCenter budget, holds the patient while it counts down on power, and mends through the NC medical model, never the vanilla `Damageable` path (NC bodies reject negative damage): wounds are closed and resolved through wound progression so they still scar, bullets come out into the tray with their forensic identity, flesh organs are restored and circulation, cavities, systemic burdens and physiology are reset; cyberware, missing limbs, drugs and dependence and humanity are left alone and the irreversibly dead are refused. Do not use the admin rejuvenate path for gameplay healing. When no Trauma Team player takes a Trauma call (none on shift, or the call stays open past `takeoverDelay`), the city's NPC crew answers it (`NCTraumaResponseSystem`, settings in the `ncTraumaResponse` prototype in `Dispatch/services.yml`): a decorative AV (`NCTraumaDropship`, grown out of the sky by the client) lands on open sky 5 to 14 tiles from the patient after a share of the plan's response time, the crew (`NCMobHumanTraumaNpc*`, NPC faction `NCTraumaTeam`, fights back only) walks over or is brought to the patient when it cannot get there in time, says aloud what it does while it stabilises them on the spot (`NCAutodocSystem.Stabilise`) and flies them to the nearest free autodoc, where the treatment starts with the plan's `autodocCoverage` (Silver none, Gold half, Platinum all). Where the city has no autodoc at all the crew gives the same treatment on the spot at the `fieldPrices` autodoc's prices and time (`TryPayFieldTreatment`/`FieldTreat`); when autodocs exist but all are busy, or the patient cannot pay, the patient stays stabilised where they lay. Mappers have to place autodocs in MedCenter and the clinics.
- Hired guns (`NCFixerMissionSystem.Mercenaries`, prototypes `ncMercenary` in `Fixers/Mercenaries/`, mobs in `Entities/Mobs/Humanoid/Mercenaries/`): the leader of a loud job (delivery, retrieval, sabotage, elimination, collection, beating, plain recon; never talks, tails, scenes, escorted recon or story chapters) rents mercs in the fixer window for the tier's `mercenaryPrice` (II 500, III 1200, IV 2500; tier I none), paid up front from the bank and never refunded; players and mercs together make at most four, and mercs bring no extra guard. Every fixer of the six regulars rents out its own crew (`Fixers/Mercenaries/crews.yml`, mobs `NCMobHumanMerc<Fixer><Role>` in `Mobs/Humanoid/Mercenaries/crews.yml`) in its style, dressed from the street collection with two outfits per role and armed with its brands (Vlad ex-army, Feng triad, Tabitha nomads, Botha scavs, Vance corporate security, Insider net crew); fixers without a crew of their own rent the generic three (`fixers` empty). A merc goes by a street name, first name, "nickname" (localized dataset `NCMercenaryNicknames`) and last name. Each crew has muscle (shotgun), a gunner (SMG, vest) and a medtech (pistol; stabilises a downed crew member twice per job through `NCAutodocSystem.Stabilise` and patches the crew up 30 s after the last blow). Orders are pointing (Shift + middle mouse, `AfterPointedAtEvent` plus the NC `NCPointedAtTileEvent` raised by the upstream `PointingSystem` for tiles): at yourself to be followed, at a crew member to have them guarded, at anyone else to attack, at a tile or object to hold it, at one merc to give the next order to that one alone. Mercs (NPC faction `NCMercenary`, no `NPCRetaliation`) never start a fight: they turn on whoever hits them or the crew (`NCMercenaryEmployerComponent` on crew bodies) and on the job's guards once those raise `NCMissionAlarmEvent` against the crew; friendly fire is let go. Their gear (`NCMercenaryGearComponent`) is refused by pawn buyers and deleted with them about 10 s after the job ends.
- NPC police (`NCPoliceNpcSystem`, `Content.Server/_NC/Police/Npc`, settings in the `ncPoliceResponse` prototype in `Resources/Prototypes/_NC/Police/npc_police.yml`, mobs `NCMobHumanPolice*`, NPC faction `NCPolice`; switched off by the cvar `nc.police.npc_enabled`): every player character has a wanted level 0-4 for the round (alert `NCWanted`), raised only in districts the police covers (`NCPoliceCoverageSystem`) and never for NCPD staff on duty: gunfire 1, hurting someone 1, downing someone 2, a kill or an officer setting the record to Wanted at the terminal 3, any attack on the police 4; hitting one's own hired gun does not count. Out of sight the level drops a step per `decay` (faster outside coverage). The NCPD players hear of it first through a dispatch alert; when none are on shift or nobody takes it within `takeoverDelay`, a squad for the level comes after its `delay` (patrol pair, three officers, an assault team on a decorative NCPD AV, MaxTac on its own AV); the first two order an armed suspect to drop the weapon and cuff an unarmed or downed one, the last two shoot on sight. An arrest cuffs, stabilises a downed suspect, takes the level's fine from the bank account on the spot or issues it unpaid in the fine registry in the NPC police's name (`NCPartyResolverSystem.NpcPolice`), sets the record to Arrested and holds the suspect at an `NCPoliceHoldingCellMarker` for `cellTime` before releasing them at an `NCPoliceReleasePointMarker` (no cell: released in place after a minute). Squads do not follow into uncovered districts and leave when the level is gone. Mappers have to place the cell and release markers in the precinct.
- Street life (`NCStreetLifeSystem`, `Content.Server/_NC/StreetLife`, settings in the `ncStreetLife` prototype in `Resources/Prototypes/_NC/StreetLife/street_life.yml`, mobs `NCMobHumanPedestrian*` and `NCMobHumanStreetVendor*` in `Entities/Mobs/Humanoid/StreetLife/`, NPC faction `NCCivilian`; switched off by the cvar `nc.street_life.enabled`): 4 passers-by around each player and 40 on the server at most, only on the street level and only on open street (the street tiles and doors found by `NCCityBuildingIndex`, no markup). They appear 14 to 22 tiles from players, on the street or at a building's door, stroll to another spot or into a building (gone at the door when no player is close), and are deleted once no player is within 32 tiles; mobs never go into the city snapshot. Each district of the atlas sets the mix of styles (corporate, worker, street kid, techie, nightlife, drifter, each dressed at random from the street collection), the density and whether vendors set up, after the city of 2045: the Old City Center is the Hot Zone around the Arasaka Tower ruins where only scavenger muggers walk (`NCMobHumanStreetScavenger*`, faction `NCScavengers`, `NCStreetLifeSystem.Muggers`: one walks up to a player within 10 tiles and demands 30 to 150 eddies, cash used on it pays it off and it leaves players alone for a while, no cash in time or walking off makes it attack, a drawn gun makes a bold one attack and the rest back off, hurt it fights back), corporate people walk mostly in the Glen (the new civic centre), workers, street kids and drifters everywhere else. They carry a little cash in a pocket, put their hands up at a gun aimed within 4 tiles (a gun used on them then takes the cash), run from gunfire and from whoever hurts them, and say a line when spoken to; robbing one at gunpoint or by going through its pockets is reported to the NPC police (`NCPoliceNpcSystem.ReportCrime`, level 1), hurting or killing one counts like anyone else. Now and then a street vendor sets up against a building and sells from its own `ncShopCatalog` when spoken to. Small street events are planned as a second stage.
- Zhirafa cleaning depot (`NCCleanupSystem`, `_NC/Cleanup`, prototype `ncCleanupRates`, entities `NCCleanupDepotTerminal` and `NCCleanupPallet`): the cleaning service has no other income. Zhirafa staff pile anything on the pallet, the terminal shows the count and its send button pays 5 eddies per entity (crate contents count, mobs and anchored things do not, lathe-printed items are refused and stay) and deletes the goods; 30% goes to the worker's account as a bonus and 70% to the Zhirafa department budget, with no bank fee (`NCBankSystem.TryPayCleanup`). Mopping pays the same way: `SharedAbsorbentSystem` raises `NCPuddleMoppedEvent` with the non-water volume taken off the floor, and the server pays per 10 units, keeping the remainder per worker for the round. Only staff of the rates' department earn. Mappers must place the terminal and the pallet.
- Armor layers add up (`NCArmorRules.Resolve`/`Combine`): a hit loses damage on each layer in turn, so the SP of the three strongest layers covering the zone sum; further layers add nothing. Layers are walked from the outside in (outer clothing and helmets, the armor slot, the jumpsuit, implanted dermal armor); a hit ablates every layer it goes through and the layer that stops it, so armor wears even when it holds. SP is on the doubled scale of the weapons' damage (kevlar 14, light armorjack and helmets 22, plate carrier 26, Trauma Team 32, skinweave 14, subdermal 22).
- Wounds get in the way of fighting for players and NPCs alike (`SharedNCBodyFunctionSystem.Combat`): the body function aggregate carries a networked steadiness (pain, consciousness and motor drugs); below the profile's combat threshold, or with the active hand's grip below the grip threshold, attacks are cancelled, and lesser shaking or a weak weapon hand widen gun spread and slow the fire rate. A confirmed hit whose trauma reaches the stagger threshold makes the body flinch (no attacks for a moment) and slows it (`NCHitStaggerSystem`). Street NPCs (gangs, Sixth Street, corporate security, debtors) run `NCStreetHumanoidHostileCompound` and carry `NCMorale` (`_NC/Combat/Morale`): pain, shock, a body that cannot fight and fallen allies of the same faction add up to stress; enough stress makes them fall back from their attacker and shoot from range, too much breaks them for good — they throw down their weapon and surrender or, for factions that never surrender, run. NPCs do not heal themselves.
- AVs (`NCAVSystem`, `NCAVHullSystem`, `_NC/Vehicle/AV`, prototypes in `Resources/Prototypes/_NC/Vehicle/av.yml`) are small shuttle grids that fly between Z-levels. The spawners `NCAVTraumaTeam`, `NCAVMilitech` and `NCAVCivilian` load a cabin grid (`Resources/Maps/_NC/av_*.yml`) centred on themselves and facing their way, put a pixel-art hull model on it (`NCAVHull`, roof hidden from whoever is aboard, open shutters shown on the hull) and mark the side blast doors as shutters (`NCAVShutter`); clicking the hull from outside opens or closes all shutters for whoever passes its access reader (Trauma Team or Militech ID; the civilian AV opens for anyone). Outsiders do not see the cabin's fixtures. Flight is inertial: forward thrust is strongest, the hull carries momentum against quadratic drag, sideways drift bleeds into the heading, yaw builds and dies slowly; vertical and planar speed carry across level boundaries and the client eases the hull's scale and hull-shaped shadow with altitude. Climbing is blocked by any floor over the footprint on the level above, descending needs open air under the whole footprint, and entering a level only checks walls, windows, doors and other AVs (a falling wreck goes down through walls, windows and doors and smashes them when it hits; only another AV stops it). Landing needs floor under every tile with no wall, window, door or other AV; lower things are destroyed and people under the hull are hurt (`NCFallenOn`) and shoved out. Engine sound: spool-up, a hover loop that swells with speed and climbing, spool-down and touchdown (`Resources/Audio/_NC/Vehicle/AV`). Upkeep (`NCAVSystem.Mechanics`): lift fans (`NCAVLifter`) wear in flight and give lift in proportion to their condition (no lift at `breakDamage`, destroyed a little later), the fans burn CHOOH₂ from the AV fuel tank (`NCAVFuelTank`, refilled by pouring) and give no lift once it is dry, and the pilot console's flight computer (`NCAVAvionics`) weakens control as it is damaged and stops stabilising below half; crashes into obstacles hurt a fan and the avionics, hard landings hurt every fan, and fans and consoles are welded back; spare fans, empty fuel tanks, pilot and gunner consoles (flatpacks) and 30 mm shell boxes are printed at the weapon fabricator. Losing lift is a real crash (`NCAVSystem.Crash`): with too little lift the AV falls faster and faster to the floor of its level (past the controlled descent speed), spins up and loses stabilisation while a stall alarm sounds, and the wreck lurches on (along its way, or any way from a hover) and is carried by that way with little drag, on a straight line while it spins; once it drops through a level boundary it falls one level per `fallLevelTime` (5 s), and the impact counts the whole height as if it had fallen freely: above `crashImpactSpeed` it hurts everyone aboard and under it, smashes even walls under a falling wreck and, above `explodeImpactSpeed`, blows it up (from about the fourth floor). The portable anti-AV EMP emitter (`NCAVEmpEmitter`, `NCAVEmpEmitterSystem`, prototypes in `Vehicle/av_emp.yml`; black market and weapon fabricator) is wrenched down, loaded with a massive battery and switched on: it locks onto any airborne AV within 50 tiles on its level or up to four above, charges and fires a wave that burns out the fans and the flight computer (`NCAVSystem.BurnOut`) and knocks out the power aboard, so the AV falls; every pulse spends the battery. Hits on the cabin's outer walls, windows and doors (`NCAVPlating`, marked by the spawner) carry a share through to a lift fan or, less often, the fuel tank. The pilot panel shows fuel, fans and avionics, and taking the pilot console turns the pilot's view nose up (`NCAVSystem.PilotView`). Trauma Team and Militech AVs carry a 30 mm nose cannon (`NCAVCannonSystem`, placed by the spawner's `extras` as `NCAVGunnerConsole*`): the crew takes the controls at the gunner console (its access reader) and gets `NCAVCannonControls` in hand plus a gunner's view (`NCAVGunnerView`: the hull drawn closed from outside, no field-of-view walls, zoomed out with matching PVS, and the viewport drawn on the aimed level through `NCGetZLevelViewShiftEvent`); the gun system only reads their clicks (every shot attempt is cancelled in `SharedNCAVCannonSystem`) and the server sends a shell from the muzzle, with a tracer, to burst as a small explosion on the first wall, vehicle or body on the line, or, after using the controls in hand to cycle the aimed level, down through open air onto the level below (a floor under the click on the current level takes it instead) or up onto the level above; no shell bursts on the AV's own level within `safeDistance` of its hull. 90 shells, reloaded with `NCAVCannonAmmoBox` at the console. People shoot their own guns out of open shutters across the level as usual.
- Cars (`_NC/Vehicle`, not the AV subfolder; prototypes in `Resources/Prototypes/_NC/Vehicle/`, every model a child of `NCToyotaSupra1996` with its own `ncVehicleChassis`, `ncVehicleHandling` and sprite) are single dynamic bodies driven by virtual tyre forces in `NCVehicleDriveSystem` (shared, predicted; engine, clutch, manual H-gate or automatic, rollover), worn and heated by `NCVehicleConditionSystem`, built from parts in slots (`NCVehicleAssemblySystem`, mass and centre of mass come from the parts, not the fixture) and serviced in the workshop (lift, hoist, bench, scanner, torque wrench). Crashes deform body zones and hurt occupants and pedestrians (`NCVehicleDamageSystem`); keys, registration, sale and theft are in `NCVehicleOwnershipSystem`: a registered car belongs to a character (`NCVehicleAccess.OwnerCharacter`, the body of this round is tied to it the first time the owner is near), keys name the car by its lasting `VehicleId`, a character owns at most three cars (the dealer refuses the fourth before charging through `NCShopPurchaseAttemptEvent`), and a sale between players is paid by bank transfer to the seller (a price of 0 is a gift). Player cars outlive the round (`NCVehicleSnapshotSystem`): every car registered to a character is written to the world part `player-vehicles` of the round snapshot (never to character parts, which would stop their carry-forward) with its installed parts, contents and place, the city snapshot leaves those cars out, and when the next round starts each comes back where it was if the map files are the same and the spot is clear, else it waits in line for a clear car delivery pallet; the car of a dead or wiped character comes back ownerless with every old key revoked; tow cables and the recovery truck pull cars with joints. Steering suits the half-scale city: handling `corneringGrip` (1.9 in the base) multiplies only the tyres' side grip (rollover and side load transfer see the real share), and the lock shrinks with speed to the angle that turns tightest (`speedSteeringMargin`, `NCVehicleDriveMath.SpeedSteeringLimit`). Cars are bought at the car dealer terminal (`NCShopCarDealerTerminal`, catalog `NCShopCarDealer`, civilian models only, stock `-1` never runs out): the shop delivers a vehicle only onto the nearest clear 3x4 delivery pallet (`NCVehicleDeliveryPallet`, an `NCShopPickupPoint` with `vehicles: true`) within 14 tiles, facing the pallet's arrow, charges nothing when there is none or it is occupied, and raises `NCShopGoodsDispensedEvent` so `NCVehicleOwnershipSystem` registers the car to the buyer with the key in hand; mappers place the terminal and the pallet. The chassis fixture matches the body sprite's opaque outline. An empty car at rest is parked (`NCVehicleParkingBrakeSystem`): after a second still it becomes a static body, so walking characters, which shove any dynamic body, stop against it; it turns dynamic again for a driver, a running engine, any joint (tow cable, winch) or a crash by a moving non-person body, and a car on a workshop lift is left to the lift.
- Identity papers follow the Night City 2045 sourcebook: residents carry a SIN card (State Identification Number; `CivilIDCard`), corporate staff of Militech, Biotechnica, Trauma Team and Zhirafa carry CIN cards (Corporate Identification Number, cards under `NCIDCardStandard`), NCPD officers carry NCPD access cards plus warrant cards and badges; issued cards are named through the `nc-sin-card-*`, `nc-cin-card-*` and `nc-ncpd-access-card-*` strings. Character descriptions (the profile's flavor text, shown through the examine detail verb) are on and required: `nc.character_description_min_length` (100 by default, 0 makes it optional) is counted in the character editor, and `NCCharacterDescriptionGate` refuses readying up and joining a running round with a shorter description, telling the player in chat. Player characters are strangers until introduced (`NCAcquaintanceSystem`, `_NC/Identity`): their bodies carry `NCPlayerCharacterComponent`, and `IdentitySystem` names them for everyone by sex and age only (`nc-identity-stranger`, "мужчина молодого возраста"), with the name of an ID card held or in the ID slot in brackets. The "Introduce yourself" verbs (to one person or to everyone nearby) give any name, true or not; each character keeps its own book of names (persisted per character in the round snapshot section `acquaintances`), a second different name waits until the listener accepts it from the examine/verb menu, and the owner's body gets `NCAcquaintancesComponent` (sent only to that player) mapping the bodies around to known names. `Identity.Name(uid, ent, viewer)` returns the known name (plus card) while the face is uncovered (`NCIdentityNames`), so examine and the context menu follow it; chat is rewritten per listener in `ChatSystem` (say, whisper, emote) and on radio receipt (`RadioReceiveEvent.SpeakerName`): a face in sight shows the known name, a covered face is recognised only by voice in speech and radio, emotes never by voice, and unknown people are numbered per listener for the round ("мужской голос молодого возраста (2)"). Ghosts and admins see true names; popups built once for everyone show the stranger's description. Papers can be checked (`NCIdScannerSystem`): the ID scanner (`NCIdScanner`, tools shop, 500; every NCPD job starts with one in the backpack) used on a person reads the card they hold or wear and checks it against their retina, or their fingerprints when the eyes are covered (no biometrics with both covered), saying whose they are and whether the card is theirs, and with the face uncovered gives the character's face code (`NCPlayerCharacterComponent.Faceprint`, stable per character), which the NCPD records search resolves like fingerprints (`NCForensicMatchKind.Face`). A forged SIN card (`NCForgedSINCard`, black market, 1500) takes any name once from its holder and reads like a real card, but the scanner reports its number is not on record.
- City Hall licences (`NCLicenseSystem`, `_NC/Licenses`, prototypes `ncLicense` in `Resources/Prototypes/_NC/Licenses/licenses.yml`, terminal `NCLicenseTerminal` that mappers place at City Hall): weapons (500, 6 hours of active world time, renewals add up), demolitions (1000, 6 hours), driving (100) and pilot's (500), both for good, no exam. A licence belongs to the character, not the card: it is bought from the bank against the buyer's own genuine SIN/CIN (a card whose name is the body's) and kept per character in the round snapshot section `licenses`. Guns with full auto, the sniper, grenade launcher and flamer card bases (`NCLicensedItem`) need the weapons licence, anything tagged `Grenade` the demolitions one; driving a car or piloting an AV without one is noted for the round. Nothing is blocked: an NPC police arrest (`NCPoliceNpcSystem.Arrest` → `NCLicenseSystem.ApplyArrest`) seizes unlicensed guns and explosives and adds each kind's fine, paid on the spot or booked in the fine registry. The ID scanner lists the licences of the person its biometrics name.
- Loans (`NCLoanSystem`, `Content.Server/_NC/Bank/Loans`, bank terms in the `ncLoanTerms` prototype in `Resources/Prototypes/_NC/Bank/loans.yml`, sharks in `Entities/Structures/Loans/`): every character has a credit score 0-100 (starts at 50; +10 for a loan repaid on time, +2 late, -15 when one goes overdue and -10 for every further term, +1 per salary). The bank lends at the ATM, one loan at a time, up to 20000 x (score/100)^2 at 30% down to 5% over a 4-hour term; a quarter of each salary goes to a running loan and, once it is overdue, every income to the account (`NCBankIncomeEvent`, raised by `NCBankSystem.Apply` for deposits, transfers in, salaries, fixer pay, refunds, cleanup bonuses). Loan sharks (`NCLoanShark`, mapper-placed NPC spots like pawn buyers; Lao "Fin" Chen of the Tyger Claws) lend cash in hand to anyone, more than the bank (base + per street reputation level), at a rate set by street reputation level (60% with none down to the 25% floor, +10% for a borrower once late with a shark), over 3 hours, paid back in cash in person; once a shark's loan is overdue, a pair of collectors (`NCMobHumanLoanCollector*`, armed with truncheons so a beating does not kill) comes round a corner out of the debtor's sight, demands the debt (cash used on them pays it), beats down a debtor who refuses or runs, takes the cash they carry towards it and comes back every 15 minutes while it stands. Interest is added every hour of active world time (the rate is reached at the end of the term, a debt never passes 3x what was lent). Books are kept per character in the round snapshot section `loans` (an unloaded book keeps the stored one); a debt dies with its character. Admin command `ncloan <user> [score N | clear]`.
- News54 (`_NC/News`, department `News54`, job `NCMedia` "Media", prototypes in `Roles/Jobs/News54/` and `Entities/Objects/Devices/press.yml`): the media photographs the city with a press camera (`NCPressCamera`, also sold at the tools shop for 600): used on a spot within 10 tiles it makes a photograph (`NCPhotograph`, `NCPhotoComponent.PhotoId`) in hand at once and asks the photographer's client (`NCPhotoCaptureRequestEvent`) to render the 9x7 tile frame around the spot out of the main viewport's own render target (the world as the player sees it, no UI) at the resolution it was rendered at (scaled down only past 1152x896) and upload it as a PNG, so pixel art stays sharp; pictures are shown unfiltered; the server (`NCPhotoSystem`) checks the PNG header and size, keeps the picture for the round only, logs the uploader and records where and when the shot was taken and by whom (`NCPhotoTakenEvent`). A photograph used in hand opens the viewer; clients fetch and cache pictures by id. 40 photographs per player per round. When a shot is taken the newsroom (`NCNewsroomSystem`, grading in the `ncNewsGrading` prototype in `Resources/Prototypes/_NC/News/grading.yml`) notes what in the frame the photographer can see and judges it after The Headliners: bodies, people down, people hit within the last seconds, police and Trauma Team (NPC factions or players of those departments), fire, bosses, wanted players by level and gangers each add points (old bodies count half), the main subject near the centre and a busy frame add more. A photograph used on the newsroom terminal (`NCNewsroomTerminal`, mapper-placed) is filed under the user's character for the next issue: a shot older than 5 minutes loses up to half, subjects someone already filed in an earlier shot count half (their share of the points), and the grade (S/A/B/C/D) and value (2 eddies a point; S from 150 points) show with the full judgement in the terminal window. Only News54 staff file and publish: the job, or News54 access on a card or PDA in hand or in the ID slot (a body with no player character files under itself). In the terminal a story is a headline (80), text (800) and up to three filed photographs: it goes out to everyone's chat as a News54 bulletin with the announcement sound (`NCNewsroomSystem.TryPublish`, built straight with `IChatManager.ChatMessageToAll` so its markup survives), its lead (200 characters) and links drawn by the client markup tag `[ncnewslink="..." link="photo:id|article:id"/]` (`NCNewsLinkTag`): each photograph opens in the viewer and "Read" opens the whole article in the article window (`NCNewsArticleWindow`, articles sent to every client by `NCNewsArticleEvent` and asked for on demand), since inline pictures in chat overlap the lines around them; the photographs leave the material and their value is paid by `NCBankSystem.TryPayNews`, 70% to the author as a royalty (counts as income for loans) and 30% to the News54 budget. One story per author every 5 minutes. Published stories also go to the Discord news webhook (`NCNewsroomSystem.Discord`, the vanilla `discord.news_webhook`, `discord.news_webhook_embed_color` and `discord.news_webhook_send_during_round` cvars: at once by default, or at the round's end when that is off) as an embed with the headline, text and author and the photographs attached as PNG files shown as a gallery (multipart post, since the vanilla `DiscordWebhook` sends JSON only).
- Radio (`NCRadioSystem`, `Content.Server/_NC/Radio`, channels in `Resources/Prototypes/_NC/Radio/channels.yml`, headsets and keys in `Entities/Clothing/Ears/headsets.yml` and `Entities/Objects/Devices/encryption_keys.yml`): every organization has its own band (NCPD `:p`, Trauma Team `:t`, MedCenter `:m`, Militech `:i`, Biotechnica `:b`, Zhirafa `:z`, News54 `:n`) on its own headset (`NCClothingHeadset*`), and the NCPD, Trauma Team and MedCenter keys also open 911 (`:e`); the vanilla channels whose letters these took moved to digits. The common channel is the city frequency (`;`) and CentCom is City Hall. Every common key also hears News54 FM (`:r`), which only receives: the newsroom reads each published story on it. The dispatchers speak through `NCRadioSystem.Broadcast`: every incident announced to a service with a `radioChannel` (`NCDispatchIncidentAnnouncedEvent`) and, when no NCPD player is on shift, every rising wanted level go out on the band. Corporate keys carry a cipher (`NCRadioKey`): a manager changes it with the alternative verb on their department's finance terminal, the keys in headsets worn by its staff move to the new cipher (as do keys of staff who join later), and every other key falls silent on that band; ciphers persist in the world part `radio-ciphers` of the round snapshot. PDAs carry the private line program (`NCPrivateLineCartridge`, preinstalled): a PDA tuned to a code in hand or in the ID slot talks on `:k` with every PDA on the same code. The police scanner (`NCPoliceScanner`) plays the NCPD band and 911 out loud and cannot transmit (black market, and every News54 media starts with one); the black market also sells the vanilla radio jammer and Militech and Biotechnica keys. NCPD, Trauma Team and Militech operatives carry handheld radios on their own band (`NCRadioHandheld*`; a handheld has no key, so a cipher change does not reach it).
- NCPD investigation kit (`_NC/Forensics`): fired cartridges carry the gun's serial (`NCBallisticsSystem`), and a round weapon register (filled by gun store purchases, job spawn and story evidence `NCPresetBallistics`) outlives the guns; the forensic scanner adds findings through `NCForensicFindingsEvent` (casing/gun match, time of death and wounds, bag seals, hidden trackers); the NCPD records search resolves fingerprints, DNA and serials; evidence bags seal on the first item and break for good; GPS trackers hide on people or vehicles, show on paired receivers and, for police trackers, on the NCPD monitor; bug sweepers pull them out.
- Faction standings (`NCFactionStandingSystem`, `_NC/Factions`, prototype `ncFaction` in `Resources/Prototypes/_NC/Factions/factions.yml`): every character has a standing from -100 to 100 with each corporation and gang — a starting value (`default`, or per department of the job) plus what they did to it, saved per character in `nc_faction_standing` and fading back over active world time. Levels are ally, friendly, neutral, wary and hostile; carrying an ID with one of a faction's `memberAccess` accesses makes its guards treat anyone as an ally unless they are hostile. Mission guards and patrols (`NCMissionGuardSystem`) act on that level: allies and friends pass armed, neutral people are warned about a drawn weapon, wary ones are warned on approach and attacked if armed, hostile ones are attacked on sight; the crew of the job a group defends is at best wary, aggressive groups attack anyone short of a friend, and guards stand up for an ally hit near them. Hurting, downing and killing a faction's people (counted from `NCCombatImpactConfirmedEvent`), stealing mission goods in front of its guard and finishing jobs against its places lower the standing; half of each change lands reversed on its enemies and as-is on its friends. NPC gangs and corporate security fight each other through the symmetric hostile lists of their NPC factions (`Resources/Prototypes/_NC/ai_factions.yml`); players stay out of NPC factions. Standings show in the character window.
- `_NC/LivingCity` now holds only world infrastructure that other features depend on: active world time, the police wanted/fine registries, the humanity registry and a character-only party resolver. The old economy (ledger, asset registry, cash handoff, shops), the old bank, the pawn shop, the party directory and fixer reputation were removed; do not restore them, extend the new bank instead. `NCPartyRef` stays as the stored reference format for police records; only character parties resolve. Player inheritance (estates and death succession) was removed; a dead character is simply deleted at the round boundary.
- META (the programmable device runtime, its compiler worker, CitiNet, `.meta`/`.mui`/`.mstyle` sources and META device variants) was removed. Cybereye modes, night vision and neural implants are driven natively from the wearer's context menu. Do not reintroduce META without an explicit request.
- Walls and airlocks come down only with an RCD: the wall deconstruction edges were removed from the `Girder` construction graph, and airlocks carry `NCSealedWiresPanel`, so their service panel cannot be opened for hacking or hand deconstruction.
- Bodies (people, mobs, items) that drop through a level boundary fall one level per `NCSharedZLevelsSystem.LevelFallTime` (5 s) until they land, and the landing hits as hard as a free fall from the same height; jumps, throws, ledges and steps inside a level keep ordinary gravity.
- World state advances only while the round/server world is active. Do not invent offline progression.
- Persistence can be switched off with the `nc_persistence.enabled` cvar (`NCPersistenceModeSystem`, `_NC/Persistence`, read as each round starts): then no NC system reads or writes its stored state — the round snapshot is neither restored nor captured, bodies, possessions, skills, faction standings, street reputation, Trauma plans and preset grants start fresh, and the bank, leases and police records live in memory for the round only (`NCPersistenceResetEvent` tells systems to drop their caches); the stored data waits untouched for when it is turned back on. Bank fee rates and salaries (admin settings) and the active world clock stay stored either way. The host command `ncwipe map|players|all confirm` (`NCPersistenceWipeSystem`) deletes the stored city (the world-owned parts of the round snapshots) or every player character (all profiles and everything kept per character, police records, cases, warrants, fines and their registries; organization accounts stay) — at once in the lobby, otherwise after the running round's snapshot commits.

## ECS Rules

- Keep components data-only. Put gameplay logic in entity systems.
- Prefer entity-system public methods over method events.
- Public entity-system APIs that operate on entities should usually take `Entity<T?>` or `EntityUid` first and call `Resolve(...)` early.
- Prefer `Entity<T?>` over parallel `(EntityUid uid, T component)` parameters when the call site already has the pair.
- Prefer `[Dependency]` fields over ad-hoc `IoCManager.Resolve(...)` inside methods.
- Use `EntityUid?` for optional entities; do not use `EntityUid.Invalid` as a "missing" sentinel.
- Use `sealed`, `abstract`, `static`, or `[Virtual]` on new classes where appropriate.
- Prefer prototypes over enums for in-game content types.
- Use `ProtoId<T>` or `EntProtoId` instead of raw prototype ID strings in data fields and static references.
- Prefer `[DataField]` without string field names on new code unless serializer compatibility or a non-default data name is required.

## Interaction Flow

Use the repo-standard action flow for interactions and state-changing gameplay APIs:

- `OnEvent(...)` is the event entry point.
- `TryDoSomething(...)` is the public action API.
- `CanDoSomething(...)` checks whether the action is allowed.
- `DoSomething(...)` or the execution part of `TryDoSomething(...)` performs the mutation.

More detail lives in `.agents/rules/ss14-interaction-flow.md`.

## Naming

- Event handlers should use `On...` names.
- Public action methods should prefer `Try...`.
- Check methods should prefer `Can...`.
- Dependency fields should use the existing underscore-prefixed style such as `_popup`, `_hands`, `_audio`.
- Use specific `kebab-case` localization IDs.
- Keep new prototype IDs, event names, and component names aligned with nearby conventions rather than inventing new suffixes.

## Prediction And Networking

When a local player action should feel immediate, check whether it should be predicted.

- Predicted systems and their relevant components belong in `Content.Shared/`.
- Shared predicted components should use `NetworkedComponent`, `AutoGenerateComponentState`, and `AutoNetworkedField` where appropriate.
- Dirty networked state every time authoritative data changes. Use `DirtyField(...)` when field deltas make sense.
- Use predicted APIs such as `PopupPredicted`, `PopupClient`, `PlayPredicted`, predicted BUI messages, and predicted spawn/delete helpers instead of server-only equivalents.
- If a shared system needs client/server special cases, keep a shared base plus both server and client concrete systems.
- Never add `NetworkedComponent` to purely server-only or purely client-only components.
- Be careful with predicted randomness and reference-type networked fields.
- Prefer maximum practical prediction support for new player-facing systems instead of adding prediction as after-the-fact cleanup.

## UI

- Prefer XAML over constructing full UIs in C#.
- Keep `.xaml` paired with `.xaml.cs` and the relevant BUI/client system.
- Reuse existing style classes and `FancyWindow` patterns before adding new stylesheet rules.
- Localize all player-visible UI text.
- When the client already has the needed networked component state, prefer reading it instead of duplicating it in separate BUI state objects unless the existing pattern clearly requires both.

## Resources

- When additional sprites or UI images are needed, generated artwork may be used. Match the existing build's visual style and use nearby project assets as references.
- Put prototypes under the most specific existing subtree in `Resources/Prototypes/`.
- If you introduce a new prototype parent tree, put parent prototypes in `base.yml` and variants in sibling files.
- Keep entity prototype field order as `type`, `abstract`, `parent`, `id`, `categories`, `name`, `suffix`, `description`, `components`.
- Do not insert blank lines between `- type:` entries inside a `components:` list.
- Separate prototype blocks with one blank line.
- Prefer `suffix` for spawn-menu distinctions instead of changing prototype `name`.
- Use sound collections/specifiers and sprite specifiers instead of ad-hoc raw asset strings in code when reusable content is intended.
- Keep RSI `meta.json` ordered as `version`, `license`, `copyright`, `size`, `states` with 4-space indentation.

## Localization

- Every player-facing string must be localized.
- Add or update FTL entries under `Resources/Locale/`, starting with `en-US`; add/update matching `ru-RU` entries when the same feature already maintains Russian locale or the change is NC-facing and you can do so without guessing translations.
- Use specific `kebab-case` localization IDs.
- Do not compare localized strings or expose raw enum `ToString()` output to players.
- Treat localization as mandatory work, not optional polish.
- Players pick their own language (en-US or ru-RU) while the server localizes in en-US, so server-built text must be built in the recipient's language (`NCRecipientCultureSystem`, `Content.Server/_NC/Localization`): build text for one player inside `Use(session)`/`For(session, () => ...)`; pass popups as `() => Loc.GetString(...)` (the `Func<string>` overloads of the popup system build them once per language among the recipients); make NPCs speak or emote with `ChatSystem.TrySendLocalizedICMessage`; broadcast on the radio with `NCRadioSystem.Broadcast(channel, () => speaker, () => text)`; group many recipients with `GroupByCulture`. Verb and examine requests and verb execution already run in the requester's language, and the chat wrappers (say, whisper, emote, LOOC, radio) are built per listener. Never capture `ref` event args in such a delegate, and keep side effects out of it (it may run once per language, or not at all).

## Rider MCP

If Rider MCP is available in the environment, prefer it over shell equivalents for search, navigation, edits, and file diagnostics.

Preferred order:

1. Search and navigation: symbol/text/file/tree tools.
2. Reading and diagnostics: file reads, symbol info, file problems.
3. Solution structure: modules, dependencies, run configurations.
4. Edits and refactors: replace text, rename refactorings, reformat.
5. Verification: build the affected project, then run targeted configurations when available.

If Rider MCP is not available, use the normal shell/file tools.

## Testing And Validation

Pick the smallest verification that meaningfully covers the change.

- SDK: `global.json` pins .NET SDK `10.0.100` with `latestFeature` roll-forward.
- Submodules: run `git submodule update --init --recursive` before restore/build/test when `RobustToolbox/` is not initialized; CI also pulls engine updates before building.
- Baseline build: `dotnet restore` then `dotnet build --configuration DebugOpt --no-restore /m`.
- Content tests after build: `dotnet test --no-build --configuration DebugOpt Content.Tests/Content.Tests.csproj -- NUnit.ConsoleOut=0`.
- Integration tests are opt-in for this project: run them only when the user explicitly requests them or approves them after a concrete need is identified.
- Standalone content test run without a prior build: `dotnet test --configuration DebugOpt Content.Tests/Content.Tests.csproj -- NUnit.ConsoleOut=0`.
- YAML/resource edits: `dotnet run --project Content.YAMLLinter/Content.YAMLLinter.csproj -c DebugOpt`. CI builds Release first and then runs `dotnet run --project Content.YAMLLinter/Content.YAMLLinter.csproj --no-build`.
- RSI edits: `python3 RobustToolbox/Schemas/validate_rsis.py Resources/` after initializing the `RobustToolbox` submodule and installing the script dependencies (`pillow` and `jsonschema`).
- Gameplay/UI fixes should ideally be verified in-game; if you cannot do that locally, say so explicitly.
- If code touches prototypes or FTL, run the YAML linter.
- If code touches C#, build the affected project or the repo slice that covers it.
- If code touches the client, run or otherwise verify the client path when possible and call out when runtime verification was not possible.

More detail lives in `.agents/rules/ss14-testing-and-validation.md`.

## PR Expectations

- Keep feature work, bug fixes, refactors, and mapping changes separate when practical.
- Do not force-push or rewrite history unless explicitly asked.
- For player-visible changes, prepare PR-ready changelog text in `:cl:` format when useful, but do not hand-edit generated changelog artifacts unless the task explicitly asks for it.
- If a change is breaking for APIs, namespaces, or prototype IDs, call it out clearly.
