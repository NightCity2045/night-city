# SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

## Services and programs

nc-emergency-service-ncpd = NCPD
nc-emergency-service-trauma = Trauma Team
nc-emergency-program-name = Emergency
nc-dispatch-program-name = Dispatch

## Incidents

nc-dispatch-notification-header = Dispatch: {$service}
nc-dispatch-notification-new = #{$id} {$kind}: {$location}, floor {$z}. {$message}
nc-dispatch-kind-call = Call
nc-dispatch-kind-biomonitor = Biomonitor
nc-dispatch-kind-shooting = Shooting
nc-dispatch-location-building = {$building}, {$district}
nc-dispatch-location-unknown = unknown location
nc-dispatch-map-marker = #{$id} {$kind}
nc-dispatch-message-empty = no details
nc-dispatch-caller-sensor = gunshot sensor
nc-dispatch-shooting-message = Gunfire detected.
nc-dispatch-biomonitor-critical = Biomonitor: critical condition.
nc-dispatch-biomonitor-dead = Biomonitor: no vital signs.

## Caller messages

nc-dispatch-call-sent = Call #{$id} sent.
nc-dispatch-call-sent-uncovered = Call #{$id} sent. You are outside the patrol area: do not count on a quick response.
nc-dispatch-call-unavailable = The service is unavailable.
nc-dispatch-call-no-signal = No signal here.
nc-dispatch-call-already = You already have an active call to this service.
nc-dispatch-call-cooldown = Wait before calling again.
nc-dispatch-call-no-account = You have no bank account.
nc-dispatch-call-no-money = Not enough money on your account.
nc-dispatch-accepted = Call #{$id} taken: {$responder} is on the way.
nc-dispatch-arrived = Call #{$id}: the crew is on scene.
nc-dispatch-closed = Call #{$id} is closed.
nc-dispatch-closed-expired = Call #{$id} is closed: nobody answered it in time.
nc-dispatch-closed-cancelled = Call #{$id} is called off.
nc-dispatch-refund = Call #{$id}: {$amount} €$ refunded.
nc-dispatch-crew-bonus = Evacuation bonus: {$amount} €$ to your account.

## Dispatcher program

nc-dispatch-unavailable = This program is for NCPD and Trauma Team staff.
nc-dispatch-empty = No active incidents.
nc-dispatch-title = {$service}: incidents
nc-dispatch-status-open = waiting
nc-dispatch-status-accepted = taken by {$responder}
nc-dispatch-status-on-scene = on scene
nc-dispatch-row-title = #{$id} {$kind}
nc-dispatch-row-age = {$minutes} min
nc-dispatch-row-location = {$location}, floor {$z}
nc-dispatch-row-shots = Shots: {$shots}
nc-dispatch-row-caller = {$caller}: {$message}
nc-dispatch-row-plan = Plan: {$plan}
nc-dispatch-row-uncovered = Outside the patrol area
nc-dispatch-accept = Take
nc-dispatch-close = Close
nc-dispatch-not-found = The incident is gone.
nc-dispatch-already-taken = Someone already took this incident.

## Emergency program

nc-emergency-balance = Account balance: {$balance}
nc-emergency-message-placeholder = What happened?
nc-emergency-call = Call
nc-emergency-cancel = Call off
nc-emergency-price = Call price: {$price}
nc-emergency-free = Free call
nc-emergency-status-open = Call #{$id}: waiting for a crew.
nc-emergency-status-accepted = Call #{$id}: {$responder} is on the way.
nc-emergency-status-on-scene = Call #{$id}: the crew is on scene.
nc-emergency-cooldown = Next call in {$seconds} s.

## Trauma Team subscription

nc-trauma-subscription-title = Trauma Team subscription
nc-trauma-current-plan = Your plan: {$plan}, {$hours} h {$minutes} min left.
nc-trauma-no-plan = No subscription. Trauma Team only answers subscribers for free; a one-off call is paid up front.
nc-trauma-unsubscribe = Cancel subscription
nc-trauma-plan-line = {$plan}: {$price} for {$hours} h, arrival within {$minutes} min
nc-trauma-subscribe = Subscribe for {$hours} h
nc-trauma-subscribed = Trauma Team: {$plan} plan active for {$hours} h.
nc-trauma-current-plan-pending = Your plan: {$plan}. Its period starts once the city clock runs.
nc-trauma-renew = Renew for {$hours} h
nc-trauma-renewed = Trauma Team: {$plan} plan extended by {$hours} h.
nc-trauma-expired = Trauma Team: your {$plan} plan has run out.
nc-trauma-unsubscribed = Trauma Team subscription cancelled.
nc-trauma-plan-silver = Silver
nc-trauma-plan-silver-desc = Biomonitor, crew, stabilization on site and a flight to a clinic autodoc; every autodoc bill is 25% off.
nc-trauma-plan-gold = Gold
nc-trauma-plan-gold-desc = Faster crew and evacuation to a clinic autodoc; every autodoc bill is 70% off.
nc-trauma-plan-platinum = Platinum
nc-trauma-plan-platinum-desc = The fastest crew, evacuation even under fire; every autodoc bill is 90% off.

## NCPD monitoring console

ent-NCComputerPoliceMonitor = NCPD city monitoring console
    .desc = The police network's view of the city. Every dot is a person; how fresh it is depends on the district.
ent-NCPoliceMonitorComputerCircuitboard = NCPD city monitoring console board
    .desc = A computer printed circuit board for an NCPD city monitoring console.
ent-NCEmergencyCartridge = emergency cartridge
    .desc = A program to call NCPD and Trauma Team.
ent-NCDispatchCartridge = dispatch cartridge
    .desc = NCPD and Trauma Team incidents.
nc-police-monitor-title = NCPD city monitoring
nc-police-monitor-hint = Right click a dot: name and job. No coverage in OCZ, the Hot Zone and the Reclamation Zone.
nc-police-monitor-count = Seen: {$count}
nc-police-monitor-no-job = no job

## The city's NPC Trauma Team crew
nc-trauma-npc-crew = Trauma Team AV crew
nc-trauma-npc-landed = A Trauma Team AV comes down nearby. The crew is on its way to you.
nc-trauma-npc-stabilising = Trauma Team medics get to work on the patient.
nc-trauma-npc-no-autodoc = No clinic autodoc is free. The crew leaves you stabilised where you lie.
nc-trauma-npc-unpaid = The autodoc holds you, but the treatment is not paid. Pay from its window, or wait for a doctor.
nc-trauma-npc-evacuated = Call #{$id}: the patient is flown to a clinic autodoc.
nc-trauma-npc-stabilised = Call #{$id}: the patient is stabilised on the spot.
nc-trauma-npc-failed = Call #{$id}: the Trauma Team crew is down. The call is closed.
nc-trauma-npc-lost = Call #{$id}: the crew found no patient. The call is closed.
nc-trauma-npc-work-pack = The Trauma medic packs {$patient}'s wounds and clamps the bleeders.
nc-trauma-npc-work-iv = The Trauma medic runs an IV line into {$patient}'s arm.
nc-trauma-npc-work-monitor = The Trauma medic checks {$patient}'s pulse and breathing on the monitor.
nc-trauma-npc-work-stable = {$patient} is stable. The bleeding is stopped.
nc-trauma-npc-field-start = There is no autodoc in the city. The crew treats you right here ({$seconds} s).
nc-trauma-npc-field-unpaid = There is no autodoc in the city, and your account cannot pay for treatment here. You are left stabilised.
nc-trauma-npc-field-clean = The Trauma medic flushes and cleans {$patient}'s wounds.
nc-trauma-npc-field-suture = The Trauma medic closes {$patient}'s wounds with a staple gun and sealant.
nc-trauma-npc-field-bone = The Trauma medic sets {$patient}'s bones and fixes them with a field brace.
nc-trauma-npc-field-blood = The Trauma medic hangs a bag of synthblood over {$patient}.
nc-trauma-npc-field-done = The Trauma medic finishes with {$patient} and packs up the kit.
nc-trauma-npc-field-done-self = The Trauma crew is done with you. You are patched up.
nc-trauma-npc-treated = Call #{$id}: the patient is treated on the spot.

nc-trauma-subscribers-title = Trauma Team subscribers
nc-trauma-subscribers-count = Subscribers in the city: { $count }
nc-trauma-subscribers-empty = No subscriber is in the city right now.
nc-trauma-subscribers-column-name = Client
nc-trauma-subscribers-column-plan = Plan
nc-trauma-subscribers-column-left = Paid for
nc-trauma-subscribers-column-condition = Biomonitor
nc-trauma-subscribers-column-location = Location
nc-trauma-subscribers-left = { $hours }h { $minutes }m
nc-trauma-subscribers-left-unknown = —
nc-trauma-subscribers-condition-stable = Stable
nc-trauma-subscribers-condition-bleeding = Bleeding
nc-trauma-subscribers-condition-critical = Critical
nc-trauma-subscribers-condition-dead = No life signs
nc-trauma-subscribers-location-building = { $building }, { $district }
nc-trauma-subscribers-location-unknown = Unknown

ent-NCComputerTraumaSubscribers = Trauma Team subscriber console
    .desc = Every subscriber in the city: plan, time left and what their biomonitor reads.
ent-NCTraumaSubscribersComputerCircuitboard = Trauma Team subscriber console board
    .desc = A computer printed circuit board for a Trauma Team subscriber console.
