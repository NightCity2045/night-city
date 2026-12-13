# SPDX-FileCopyrightText: 2026 Astro
# SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
# SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

## Entry names

guide-entry-nc-combat = Combat
guide-entry-nc-combat-weapons = Weapons and skills
guide-entry-nc-combat-armor = Armour
guide-entry-nc-combat-wounds = Wounds in a fight
guide-entry-nc-combat-explosives = Grenades and explosives
guide-entry-nc-combat-hazards = Hot Zone hazards
guide-entry-nc-combat-bosses = Bosses

## Root

nc-guide-combat-root-h = [head=1]Combat[/head]
nc-guide-combat-root-intro = A gunfight in Night City is short and seldom forgives a mistake. A weapon obeys only someone who knows how to handle it, armour wears with every hit, and a wounded fighter shoots worse or cannot raise a weapon at all. NPC enemies are alive too: they feel pain, fall back and give up.
nc-guide-combat-root-pages = [head=2]In this section[/head]
    • [textlink="Weapons and skills" link="NCGuideCombatWeapons"]: the skills you need, calibres and magazines, where to get a gun, the licence.
    • [textlink="Armour" link="NCGuideCombatArmor"]: how layers add up and how armour wears.
    • [textlink="Wounds in a fight" link="NCGuideCombatWounds"]: pain, grip, staggering and NPC morale.
    • [textlink="Grenades and explosives" link="NCGuideCombatExplosives"]: the skill and the licence.
    • [textlink="Hot Zone hazards" link="NCGuideCombatHazards"]: poisoned air, ruins and traps.
    • [textlink="Bosses" link="NCGuideCombatBosses"]: what to expect from special enemies.
    How to treat wounds is in the [textlink="Medicine" link="NCDoctor"] section. Where to find work worth shooting over is in [textlink="The Street" link="NCGuideStreet"].

## Weapons

nc-guide-combat-weapons-h = [head=1]Weapons and skills[/head]
nc-guide-combat-weapons-skills = [head=2]Skills[/head]
    Skills add nothing; they only [bold]permit[/bold]. Without the right skill you cannot fire a weapon, reload it, work its action or switch its fire mode; you are simply told what you lack. The Weapons tree has six skills:
    • [color=#58e6d9]Pistols[/color]: pistols, revolvers and submachine guns.
    • [color=#58e6d9]Tactical weapons[/color]: rifles and sniper rifles.
    • [color=#58e6d9]Shotguns[/color]: tube and magazine-fed.
    • [color=#58e6d9]Heavy weapons[/color]: grenade launchers and flamethrowers.
    • [color=#58e6d9]Explosives[/color]: arming a grenade or a charge.
    • [color=#58e6d9]Melee[/color]: any blade, club or tool held as a weapon, built-in cyber blades included.
    Fists and a blow with a gun's butt need nothing. How to learn skills is in [textlink="First steps" link="NCGuideStart"].
nc-guide-combat-weapons-mags = [head=2]Calibres and magazines[/head]
    Every gun from the weapon cards comes with its own magazine, with the calibre in its name, for example "Dai Lung Magnum magazine (11mm)". A magazine fits any gun of the same calibre that takes the same kind of magazine: a pistol magazine fits pistols, an SMG magazine fits submachine guns.
    • 9x19mm: pistol and SMG magazines.
    • 11mm: pistol and SMG magazines.
    • 12mm: pistol magazines.
    • 5.56mm: rifle magazines.
    • 7.62mm: sniper magazines.
    • 12 gauge: box magazines for the magazine-fed shotgun.
    Revolvers and tube shotguns are loaded one round at a time. Grenade launchers fire 40mm grenades and are sold empty. A flamethrower throws burning fuel from its own tank.
nc-guide-combat-weapons-where = [head=2]Where to get one[/head]
    • The [color=#58e6d9]gun store vendomat[/color] sells only 9x19mm and 11mm pistols, their magazines and ammunition.
    • The [color=#58e6d9]black market vendomat[/color] sells everything else: 12mm handguns and revolvers, submachine guns, rifles, shotguns, grenade launchers and flamethrowers, grenades, explosives and armour.
    • The [color=#58e6d9]weapon fabricator[/color] prints guns, magazines and ammunition; working it needs the Fabrication skill. It never prints exotics.
    Prices are shown in the shop window.
nc-guide-combat-weapons-license = [head=2]The weapons licence[/head]
    Any gun with automatic fire, sniper rifles, grenade launchers and flamethrowers need a [color=#58e6d9]weapons licence[/color]. The pistols of the gun store vendomat do not.
    The licence is bought at the City Hall licence terminal against your own genuine SIN or CIN card: 500 €$ for 6 hours of active world time, and renewals add up. The licence belongs to the character, not to the card.
    Nothing is blocked without one, but if the NPC police arrest you, unlicensed guns are seized and you are fined 1000 €$.
nc-guide-combat-weapons-police = [head=2]Shooting and the police[/head]
    Shots, wounds and kills where the police work raise your wanted level. How that works is in the [textlink="City" link="NCGuideCity"] section.

## Armour

nc-guide-combat-armor-h = [head=1]Armour[/head]
nc-guide-combat-armor-sp = [head=2]SP and zones[/head]
    Armour protection is measured in [color=#58e6d9]SP[/color], stopping power. Each layer protects only the parts of the body it covers: a kevlar lining and a plate carrier cover the torso, a light armorjack the torso, arms and legs, a helmet the head. Examine armour to see its sections, their condition and their current SP out of the maximum.
nc-guide-combat-armor-layers = [head=2]How layers add up[/head]
    A hit meets the layers from the outside in: outer clothing and the helmet, the armour layer, the jumpsuit, implanted dermal armour.
    • The [bold]three strongest layers[/bold] covering the spot that was hit count, and their SP add up. A fourth layer adds nothing.
    • If the hit's damage is no more than that sum, it is stopped entirely. If it is more, only the rest gets through.
nc-guide-combat-armor-wear = [head=2]Wear[/head]
    Every layer a bullet goes through, and the layer that stops it, lose some SP. So armour wears even when it holds. A section's condition is intact, worn, damaged, critically damaged or destroyed. A layer at zero SP no longer protects.
    The armour field repair kit (printed at the armour fabricator) is used on the armour itself. It raises SP to no more than 75% of the maximum; past that the section has to be replaced.
nc-guide-combat-armor-values = [head=2]How much it holds[/head]
    SP are on the same scale as weapon damage:
    • kevlar lining (edgerunner jackets): 14;
    • light armorjack (ordinary armour vests) and helmets: 22;
    • plate carrier (bulletproof vests): 26;
    • Trauma Team armour: 32;
    • skinweave: 14, subdermal armour: 22 (implants, see [textlink="Cyberware" link="NCGuideCyberware"]).
    Armour is sold by the black market vendomat and printed by the armour fabricator (needs the Fabrication skill). Edgerunner jackets are sold at the clothing shop.

## Wounds

nc-guide-combat-wounds-h = [head=1]Wounds in a fight[/head]
nc-guide-combat-wounds-steady = [head=2]Steadiness[/head]
    The body has a [color=#58e6d9]steadiness[/color]: pain, clouded consciousness and drugs acting on motor control lower it.
    • With overwhelming pain, in a stupor or unconscious you cannot attack at all: "You are hurting too much to fight."
    • Lesser pain and shaking widen the spread and slow the rate of fire.
    Some drugs steady the hand, others do the opposite (see [textlink="Medicine" link="NCDoctor"]).
nc-guide-combat-wounds-grip = [head=2]Grip[/head]
    Each hand holds a weapon only as well as its bones, joints, tendons and nerves allow. If the grip of the working hand is too weak, the attack does not come off: "Your hand won't obey you." Move the weapon to the healthy hand. A weakened hand that still works widens the spread too.
nc-guide-combat-wounds-stagger = [head=2]Staggering[/head]
    A heavy hit (if the damage left after armour is large enough) makes the body [bold]flinch[/bold], unable to attack for a split second, and [bold]stagger[/bold], moving noticeably slower for a short while. This goes for players and NPCs alike.
nc-guide-combat-wounds-morale = [head=2]NPC morale[/head]
    Street NPCs (gangs, Sixth Street, corporate security, debtors) do not fight to the last. Pain, shock, a body that can no longer fight and their own people falling nearby add up to stress.
    • With enough stress an NPC falls back from whoever hurt it and shoots from range.
    • With too much it breaks for good: it throws down its weapon and raises its hands, and those who never surrender run instead.
    NPCs do not heal themselves: a wounded enemy stays wounded.

## Explosives

nc-guide-combat-explosives-h = [head=1]Grenades and explosives[/head]
nc-guide-combat-explosives-skill = [head=2]The skill[/head]
    To [bold]arm[/bold] a grenade or a charge you need the Explosives skill. Without it the arming does not happen and you are told what you lack. Anyone can throw a grenade that is already armed.
nc-guide-combat-explosives-use = [head=2]Throwing a grenade[/head]
    1. Take the grenade in hand.
    2. Activate it in hand (the Z key); the fuse is lit.
    3. Throw it (Ctrl + Q) and get out of the blast.
    The blast hits everyone around, your own people included.
nc-guide-combat-explosives-kinds = [head=2]What there is[/head]
    The black market vendomat sells hand grenades (fragmentation, shrapnel, incendiary, flashbang, smoke, tear gas and EMP), as well as home-made pipe bombs and C4 charges. Grenade launchers take 40mm grenades; firing a launcher needs the Heavy weapons skill.
nc-guide-combat-explosives-license = [head=2]The demolitions licence[/head]
    Hand grenades, 40mm launcher grenades and charges need a [color=#58e6d9]demolitions licence[/color]: 1000 €$ for 6 hours of active world time at the City Hall licence terminal, against your own genuine SIN or CIN card. Nothing is blocked without one, but if the NPC police arrest you, they are seized and you are fined 2000 €$. The launcher itself needs the weapons licence.

## Hot Zone

nc-guide-combat-hazards-h = [head=1]Hot Zone hazards[/head]
nc-guide-combat-hazards-intro = The ruins of the old centre around the shell of the Arasaka Tower, the Hot Zone, and some job sites are dangerous in themselves. The air is poisoned, buildings come down and the locals set traps.
nc-guide-combat-hazards-air = [head=2]Poisoned air[/head]
    Clouds of [color=#58e6d9]toxic ash[/color], [color=#58e6d9]carbon splinter dust[/color] and red [color=#58e6d9]nanite fog[/color] hurt you every second you stay inside. The first touch comes with a warning.
    1. Put a breath mask or a gas mask on your face.
    2. Cross the cloud quickly and do not linger.
    A mask keeps out the ash entirely, lets through a fifth of the dust and half of the nanite fog.
nc-guide-combat-hazards-ruins = [head=2]Unstable ruins[/head]
    The dangerous spot overhead cannot be seen. When you walk under it you hear a scrape and get a warning that something is creaking overhead. You have about two and a half seconds to move a couple of steps away. Whoever is still under the ruin is struck by debris and knocked off their feet. Some ruins come down once, others again five minutes later.
nc-guide-combat-hazards-pit = [head=2]Cracked ground[/head]
    A sinkhole triggers [bold]only at a run[/bold]. Walk across cracked ground (hold Shift). Whoever falls in is hurt and lies down for a few seconds. A sinkhole cannot be disarmed; walk around it or walk across it.
nc-guide-combat-hazards-traps = [head=2]Live plates and blades[/head]
    • A live [color=#58e6d9]floor plate[/color] shocks anyone who steps on it, even at a walk.
    • A [color=#58e6d9]blade arm[/color] slashes everyone who comes right up to it, and strikes again every second and a half.
    Examining a trap shows whether it is live or made safe.
nc-guide-combat-hazards-disarm = [head=2]Making one trap safe[/head]
    You need the Electronics skill and a multitool.
    1. Take the multitool in hand.
    2. Use it on the plate or the blade arm and keep still for about six seconds.
    3. "You make the trap safe" appears. Examining it now says it has been made safe.
nc-guide-combat-hazards-panel = [head=2]Switching every trap off at once[/head]
    The traps of one place are wired to a [color=#58e6d9]trap control panel[/color]. You need the Hacking skill (which needs Electronics).
    1. Walk up to the panel and activate it with a free hand.
    2. Keep still for about eight seconds: moving or being hurt breaks the hack.
    3. The panel goes dark, and every trap on its network is off.

## Bosses

nc-guide-combat-bosses-h = [head=1]Bosses[/head]
nc-guide-combat-bosses-what = [head=2]Who they are[/head]
    Bosses are special enemies of jobs and stories. They fight like ordinary NPCs but have tricks of their own on top. A boss targets the nearest player it can see, or whoever hurt it. Some lie in wait and strike only once someone comes right up to them or hurts them.
nc-guide-combat-bosses-chrome = [head=2]Chrome[/head]
    A boss is fitted with real implants when it appears, and during the fight it switches them on and off depending on how close its target is.
nc-guide-combat-bosses-phases = [head=2]Tricks and phases[/head]
    Some tricks a boss uses on a timer, others once it has taken a certain share of punishment, so the fight changes as the boss weakens. Among them: a burst of projectiles, a swarm around itself, calling in help, putting out the lights around (the boss sees fine in the dark), going unseen while out of reach, and a pounce on a target that did not get away. Tricks often come with a line from the boss.
nc-guide-combat-bosses-tips = [head=2]Getting ready[/head]
    • Go as a crew and bring a medtech, your own or a hired one (see [textlink="Hired guns" link="NCGuideStreetMercenaries"]).
    • Wear the best armour you can and carry spare magazines.
    • Do not stand still: a pounce knocks down only whoever stayed where the boss landed.
