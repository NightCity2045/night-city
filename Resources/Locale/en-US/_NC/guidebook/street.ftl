# SPDX-FileCopyrightText: 2026 Astro
# SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
# SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

## Entry names

guide-entry-nc-street = The Street: Fixers and Jobs
guide-entry-nc-street-fixers = Fixers
guide-entry-nc-street-job-kinds = Kinds of jobs
guide-entry-nc-street-crews = Crews
guide-entry-nc-street-mercenaries = Hired guns
guide-entry-nc-street-reputation = Street reputation
guide-entry-nc-street-talks = Talks
guide-entry-nc-street-stories = Story lines
guide-entry-nc-street-dealer = The Dealer program

## Root

nc-guide-street-root-h = [head=1]The Street: Fixers and Jobs[/head]
nc-guide-street-root-intro = The street feeds those willing to take a risk. Work comes from [color=#58e6d9]fixers[/color], the go-betweens who link clients with people who get things done. A finished job pays in money and in [color=#58e6d9]street reputation[/color], and reputation opens bigger and more dangerous work.
nc-guide-street-root-pages = [head=2]In this section[/head]
    • [textlink="Fixers" link="NCGuideStreetFixers"]: where to find them, how to take a job and how to get paid.
    • [textlink="Kinds of jobs" link="NCGuideStreetJobKinds"]: what each kind of job asks of you.
    • [textlink="Crews" link="NCGuideStreetCrews"]: working a job together with other players.
    • [textlink="Hired guns" link="NCGuideStreetMercenaries"]: renting fighters and giving them orders.
    • [textlink="Street reputation" link="NCGuideStreetReputation"]: levels, gains and losses.
    • [textlink="Talks" link="NCGuideStreetTalks"]: talking someone round instead of shooting them.
    • [textlink="Story lines" link="NCGuideStreetStories"]: chains of jobs with choices.
    • [textlink="The Dealer program" link="NCGuideStreetDealer"]: fixers' jobs straight from your PDA.
    How to fight and survive on a job is in the [textlink="Combat" link="NCGuideCombat"] section.

## Fixers

nc-guide-street-fixers-h = [head=1]Fixers[/head]
nc-guide-street-fixers-who = [head=2]Who fixers are[/head]
    A fixer is a go-between: they find the clients and pick the hands from whoever comes to them. Fixers do not wander the city; each one has a fixed place. Some sit there in person, others answer through a net terminal.
    The street fixers' places are shown to everyone on the city map (the M key): the [color=#58e6d9]"Fixer"[/color] badge in the Underworld layer. To talk, walk up to the fixer and activate them; the window with their jobs opens.
    There are closed job boards too: a corporate console or a contact at the precinct gives work only to staff of their own organization (see [textlink="Working for an organization" link="NCGuideJobs"]).
nc-guide-street-fixers-pool = [head=2]The job list[/head]
    Every fixer shows you a [bold]personal list of up to five jobs[/bold]. Only jobs you can take right now make it in: enough reputation, the right employer, and the places the job needs exist in the city. The list is drawn again after every finished job and every 15 minutes.
    A job card shows the kind of work, the [color=#58e6d9]tier[/color], the pay, the time limit in minutes, whose ground it is on and which skills the crew will need.
    The tier tells you what to expect on site:
    • Tier I: no guard, usually 800-2000 €$.
    • Tier II: a small guard post, usually 2000-3500 €$.
    • Tier III: a stronghold or an armed target, usually 4000-6500 €$.
    • Tier IV: professional security, usually 8000-15000 €$.
nc-guide-street-fixers-take = [head=2]Taking and working a job[/head]
    1. Open the fixer's window and press [color=#58e6d9]"Take it"[/color] on the job you want.
    2. Your character gets the [color=#58e6d9]"Current job"[/color] action button: what to do, where to go and how much time is left.
    3. The city map (M) marks the target ("Job") and the "Dead drop" where the goods go.
    4. Get the work done before time runs out.
    5. Collect your pay; how depends on the fixer (see below).
    A character can have [bold]only one job at a time[/bold], their own or one they were invited into. The clock starts when the job is taken. If time runs out, the goods are lost or a target that had to stay alive dies, the job fails. You can drop a job with "Drop the job" at the same fixer, but that is a failure too and costs reputation.
nc-guide-street-fixers-drop = [head=2]The dead drop[/head]
    The dead drop is a crate next to the fixer. To hand goods over, open the crate, put the item inside and close it: the fixer takes their due the moment it closes. For some deliveries a drop appears elsewhere in the city; it is shown on the map.
nc-guide-street-fixers-pay = [head=2]Payment[/head]
    • [color=#58e6d9]Through the drop[/color]: cash appears in the fixer's dead drop as soon as the job is done.
    • [color=#58e6d9]In person[/color]: come back to the fixer and press "Collect payment"; they count out the cash.
    • [color=#58e6d9]By transfer[/color]: come back to the fixer and press "Collect payment"; the money goes to your bank account with no fee.
    Any crew member can collect in person or by transfer. The sum includes bonuses for side objectives. Corporate boards do not pay the people who did the job; they pay the department and the corporation.

## Kinds of jobs

nc-guide-street-kinds-h = [head=1]Kinds of jobs[/head]
nc-guide-street-kinds-goods = [head=2]Delivery, retrieval, collection[/head]
    {""}[color=#58e6d9]Delivery[/color]. Pick the package up on site and take it to the drop. Sometimes the fixer hands you the goods themselves and the buyers wait at a drop across the city. If the package is destroyed, the job fails.
    {""}[color=#58e6d9]Retrieval[/color]. Bring a valuable item to the fixer's drop. Often the item does not exist yet: a [bold]terminal[/bold] stands on site, and only whoever hacks it gets the data out, which needs the Hacking skill. Walk up and activate the terminal, keep still while the hack runs, and the shard drops into your hand.
    {""}[color=#58e6d9]Collection[/color]. Bring a set of goods from a list to the drop. You can hand them over in parts: every time the crate is closed, whatever fits the list counts.
nc-guide-street-kinds-force = [head=2]Sabotage, elimination, beating[/head]
    {""}[color=#58e6d9]Sabotage[/color]. Destroy the named object on site.
    {""}[color=#58e6d9]Elimination[/color]. The target has to die. Sometimes the target is another player rather than an NPC; such targets are not marked on the map.
    {""}[color=#58e6d9]Beating[/color]. The target has to end up in critical condition but alive. Kill them and the job fails: the dead pay no debts.
nc-guide-street-kinds-quiet = [head=2]Recon, laundering, talk[/head]
    {""}[color=#58e6d9]Recon[/color]. Several points on someone's ground are marked on the map. Someone from the crew has to stand at each one. The people who usually stand there are seldom glad of visitors.
    {""}[color=#58e6d9]Laundering[/color]. "Dirty" money lands on your account. Wire the whole sum to the shell company account named in the job before time runs out; that transfer carries no fee. Your pay for the job comes separately. Fail, and the fixer's people take back from your account everything that never reached the company.
    {""}[color=#58e6d9]Talk[/color]. Talk the person on site round. How it works is on the [textlink="Talks" link="NCGuideStreetTalks"] page.
nc-guide-street-kinds-police = [head=2]Scenes and tails[/head]
    These jobs come mostly from police contacts. A [color=#58e6d9]scene[/color]: read every clue with a forensic scanner and hand the evidence in, in intact sealed bags. A [color=#58e6d9]tail[/color]: get a GPS tracker onto the subject before they reach their hideout, and do not let them spot you. The details are in [textlink="Working for an organization" link="NCGuideJobs"].
nc-guide-street-kinds-search = [head=2]Search circles[/head]
    Sometimes there is no exact place: the city map shows the target as a [bold]circle[/bold] whose centre is shifted away from the real spot, and the job window names only the district. You have to search inside the circle.
nc-guide-street-kinds-extra = [head=2]Side objectives and skills[/head]
    The site may hold a prisoner worth getting out alive or evidence worth taking to the fixer's drop. Such [color=#58e6d9]side objectives[/color] add money to the pay. A chained prisoner is freed with their own key. Valuables you pick up on site are yours to keep.
    The job card names the skills you cannot do without: Hacking for terminals, Forensics for scenes, Surveillance for tails. One crew member with the skill is enough.

## Crews

nc-guide-street-crews-h = [head=1]Crews[/head]
nc-guide-street-crews-lead = [head=2]The leader and the crew[/head]
    Whoever takes a job [color=#58e6d9]leads[/color] it. The leader can bring in up to three more players: a crew is at most four people, hired guns included.
nc-guide-street-crews-invite = [head=2]Putting a crew together[/head]
    1. The leader takes the job and stays at the fixer.
    2. The player being invited walks up to the same fixer (no further than three tiles). They must not have a job of their own.
    3. In the fixer's window the leader sees the "Invite into the crew" list and presses "Invite" next to the name.
    4. The invited player opens the same fixer's window and presses "Join".
    You can leave a crew at the fixer with "Leave the crew"; the job goes on without you. If the leader drops the job, it fails for everyone.
nc-guide-street-crews-share = [head=2]What is shared[/head]
    Every crew member sees the job on the map and in the "Current job" window, works towards it and gains or loses street reputation along with everyone else. If the fixer pays in person or by transfer, the money goes to whichever crew member comes for it first; you split it between yourselves.
nc-guide-street-crews-guards = [head=2]More people, more guards[/head]
    Every player who joins the crew brings [bold]extra guards[/bold] to every guarded place of the job. The crew is stronger, but so is the welcome.

## Hired guns

nc-guide-street-mercs-h = [head=1]Hired guns[/head]
nc-guide-street-mercs-hire = [head=2]How to hire[/head]
    The leader of a loud job can hire fighters in the same fixer's window. The price per fighter depends on the job's tier and is taken from the bank account at once; it is never refunded.
    • Tier I: no hired guns.
    • Tier II: 500 €$.
    • Tier III: 1200 €$.
    • Tier IV: 2500 €$.
    Players and hired guns together make at most four. Hired guns are not offered for talks, scenes, tails, laundering or story chapters, nor for jobs taken through the PDA.
nc-guide-street-mercs-roles = [head=2]Who you get[/head]
    Each street fixer rents out a crew of their own in their own style; the others rent a common set. The roles are the same:
    • [color=#58e6d9]Booster muscle[/color]: a shotgun; goes in first and ties the enemy up up close.
    • [color=#58e6d9]Solo gunner[/color]: a submachine gun and a vest; keeps their distance.
    • [color=#58e6d9]Medtech[/color]: a pistol and a trauma kit; twice per job gets a downed crew member back on their feet, and patches up wounds half a minute after a fight.
nc-guide-street-mercs-orders = [head=2]Orders[/head]
    Orders are given by pointing: [bold]Shift + middle mouse button[/bold]. Hired guns within 15 tiles hear the order, and any crew member can give one.
    • At yourself: follow you.
    • At a crew member: guard them.
    • At anyone else: attack.
    • At a spot or an object: hold that point.
    • At one of the hired guns: the next order (within 5 seconds) goes to that one alone.
nc-guide-street-mercs-behaviour = [head=2]How they behave[/head]
    Hired guns never start a fight. They go for whoever hits them or a crew member, and join the fight against the job's guards as soon as those turn on the crew. A stray hit on your own side is let go.
    Their gear belongs to the fixer: pawn buyers refuse it, and it disappears with the fighters shortly after the job ends.

## Reputation

nc-guide-street-rep-h = [head=1]Street reputation[/head]
nc-guide-street-rep-what = [head=2]What it is[/head]
    Street reputation is one for all fixers and stays with your character between rounds. It is shown in the character window (the U key): your level and a bar to the next one.
nc-guide-street-rep-levels = [head=2]Levels[/head]
    • 0: nobody
    • 10: familiar face
    • 25: one of us
    • 50: reliable
    • 100: pro
    • 200: legend
nc-guide-street-rep-change = [head=2]How it changes[/head]
    A finished job gives reputation to everyone in the crew; a failed one takes it away. The higher the tier, the bigger both the gain and the loss.
    Reputation opens jobs: tier II work usually asks for 10 points or more, tier III for 25, tier IV for 50. Fixers recognise people they trust, and in talks a known name convinces more easily.
    But known names also get a warmer welcome: every level of the leader's brings more guards to the job's site.
nc-guide-street-rep-factions = [head=2]Standing with factions[/head]
    Retrieval, sabotage, elimination, beating and recon on someone's ground sour the crew's standing with the owner of that place, and part of the change reaches the owner's friends and enemies. Your standing decides how guards treat you: let you pass, warn you or open fire. More in the [textlink="City" link="NCGuideCity"] section.

## Talks

nc-guide-street-talks-h = [head=1]Talks[/head]
nc-guide-street-talks-what = [head=2]What they are[/head]
    Some jobs (most often story jobs) are settled with words: the person on site has to be impressed, won over or bargained with. Only the crew of that job can talk to them.
nc-guide-street-talks-steps = [head=2]How a talk goes[/head]
    1. Walk up to the person and pick [color=#58e6d9]"Talk"[/color] in the context menu. While the window is open, they stand and listen.
    2. The window shows [color=#58e6d9]"Impression: X of Y"[/color] and the lines you can say.
    3. Every line may land or fall flat; it is a matter of chance. A line that lands raises the impression, one that falls flat lowers it. The chance usually grows with every level of street reputation.
    4. Once the impression reaches the goal, the talk is won and the job is done.
nc-guide-street-talks-gestures = [head=2]Gestures[/head]
    • A line with a price ("... (N eb)") takes the money from your bank account whether it lands or not. Without the money on the account you cannot say it.
    • A line marked "(a fight)" calls out a fighter. They step into a nearby arena, or up to the person's table if there is none. Put them down or make them give up and the line has landed; go down yourself or walk far from the fight and it has not. While the bout is on, the person's people hold still and ignore stray blows, but a blow on the person themselves is not forgiven.
nc-guide-street-talks-fail = [head=2]How to ruin it[/head]
    • The impression sinks to the floor: the talk is lost, and in some talks it turns straight into a shoot-out.
    • You run out of lines: the talk is lost.
    • Some lines end the talk at once or set the guards on the speaker.
    • The person's people treat the crew as outsiders at worst: they warn you about a drawn weapon and open fire if you keep it out or come closer with it. Once the guards turn on the crew, the job fails.
    • The person goes down or dies: the talk is over and the job fails.

## Story lines

nc-guide-street-stories-h = [head=1]Story lines[/head]
nc-guide-street-stories-what = [head=2]What they are[/head]
    A story line is a chain of special jobs split into [color=#58e6d9]chapters[/color]. Chapters may be given by different fixers and contacts. They never show up in the usual job list: a chapter comes when the story reaches it.
nc-guide-street-stories-start = [head=2]A meeting or a call[/head]
    A chapter starts with a [bold]meeting[/bold], where you go to the fixer and a dialogue scene opens, or with a [bold]call[/bold], where the job starts wherever you are. Scenes are shown as a dialogue with the speaker's portrait. The crew sees a story scene too if they stand close, within 7 tiles.
nc-guide-street-stories-choice = [head=2]Choices[/head]
    Sometimes several people offer the chapter at once. Hear them out and decide whose job to take; nobody tells you in advance where each way leads. The outcome of a job moves the story too: it goes on, turns aside, lets you try again or ends. The story remembers your decisions. There may be waits between chapters, and the wait only counts while the city is alive.
nc-guide-street-stories-team = [head=2]One story, one team[/head]
    Each story is played [bold]once per round[/bold]. Whoever takes its first job holds it. Everyone who works one of its jobs joins its team: they share the progress, and any of them can take the next chapter. For everyone else the story is closed until the next round. Nothing is kept between rounds.
    Some stories belong to an organization: only its staff can play them, and off duty the chapter waits.
nc-guide-street-stories-journal = [head=2]The journal[/head]
    While a story is under way it stays in the "Current job" window as a journal. It names only the step at hand: whom to meet and where (for a choice, everyone worth hearing out), how long the wait still is, or that the job is already running.

## Dealer

nc-guide-street-dealer-h = [head=1]The Dealer program[/head]
nc-guide-street-dealer-what = [head=2]What it is[/head]
    {""}[color=#58e6d9]Dealer[/color] is a PDA program, already installed next to the bank program. With it you take street fixers' jobs from anywhere in the city, without walking over and without a signal.
nc-guide-street-dealer-skill = [head=2]The skill[/head]
    You need the Dealer skill from the Business tree. It has six levels, Dealer I to Dealer VI; each costs one point and needs the one before. Each level opens one more fixer. How to learn skills is in [textlink="First steps" link="NCGuideStart"].
nc-guide-street-dealer-pick = [head=2]Opening a fixer[/head]
    1. Open the Dealer program on your PDA.
    2. Pick a fixer for a free slot. Only street fixers can be opened; story contacts, corporate boards and the police are not offered.
    3. Confirm. [bold]The choice is for good[/bold]: the slot belongs to the character and the fixer cannot be changed.
nc-guide-street-dealer-remote = [head=2]Remote jobs[/head]
    • The list is the same one the fixer would show you in person.
    • The one-job-at-a-time rule still applies.
    • A remote job is never a story chapter and comes without NPC hired guns. Players can be invited into the crew only at the fixer themselves.
    • The pay arrives by transfer to your account the moment the job is done, with no fee, however the fixer usually pays. If the transfer fails, the money waits at the fixer.
