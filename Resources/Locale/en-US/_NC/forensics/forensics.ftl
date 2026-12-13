# Forensic scanner
nc-forensic-scanner-findings = Findings

# Ballistics
nc-ballistics-casing = Spent casing. Firing pin mark of weapon {$serial}, fired about {$minutes} min ago.
nc-ballistics-serial = Weapon serial: {$serial}
nc-ballistics-registered = Registered to {$holder} ({$issuer}).
nc-ballistics-unregistered = Not in the weapon register.
nc-ballistics-issuer-personal = private owner
nc-ballistics-match = Firing pin mark MATCHES a casing scanned with this scanner.

# Post-mortem
nc-postmortem-dead = Dead for about {$minutes} min.
nc-postmortem-no-wounds = No wounds found.
nc-postmortem-ballistic = Gunshot wounds: {$entries} entry, {$exits} exit, {$kept} bullet(s) still inside. Zones: {$zones}.
nc-postmortem-wounds = {$kind}: {$count}. Zones: {$zones}.
nc-postmortem-latest = The last wound was dealt about {$minutes} min ago.
nc-postmortem-kind-ballistic = Gunshot wounds
nc-postmortem-kind-slash = Cuts
nc-postmortem-kind-pierce = Stab wounds
nc-postmortem-kind-blunt = Blunt trauma
nc-postmortem-kind-thermal = Burns
nc-postmortem-kind-electrical = Electrical burns
nc-postmortem-kind-blast = Blast injuries
nc-postmortem-kind-cold = Frostbite
nc-postmortem-kind-pressure = Pressure injuries
nc-postmortem-kind-chemical = Chemical burns
nc-postmortem-kind-amputation = Amputations

# Records lookup
nc-forensic-lookup-fingerprint = The fingerprint belongs to {$name}.
nc-forensic-lookup-dna = The DNA belongs to {$name}.
nc-forensic-lookup-weaponregistered = {$detail}
nc-forensic-lookup-weaponunregistered = {$detail}
nc-forensic-lookup-weapon-detail = {$weapon} {$serial} is registered to {$name} ({$issuer}).
nc-forensic-lookup-weapon-unregistered = {$weapon} {$serial} is not in the weapon register.

# Evidence bags
nc-evidence-bag-sealed = You seal the evidence bag.
nc-evidence-bag-open = The bag is empty and unsealed.
nc-evidence-bag-intact = [color=green]The seal is intact.[/color]
nc-evidence-bag-broken = [color=red]The seal is broken.[/color]
nc-evidence-bag-label = Label: {$contents}. Sealed by {$by} at {$where}, {$time}.
nc-evidence-bag-unknown = unknown

# GPS trackers
nc-gps-tracker-planted = You plant the tracker.
nc-gps-tracker-examine = Code on the label: {$code}.
nc-gps-tracker-contact = Tracker {$code}
nc-gps-tracker-found-on-scan = Transmitters hidden on the body: {$count}.
nc-gps-receiver-paired = Tracker {$code} paired.
nc-gps-receiver-already = That tracker is already paired.
nc-gps-receiver-full = The receiver cannot take more trackers.
nc-gps-receiver-empty = No trackers paired.
nc-gps-receiver-line = {$code}: {$place}
nc-gps-receiver-place = {$district}, {$building}, floor {$floor}
nc-gps-receiver-unknown = unknown district
nc-gps-receiver-street = street
nc-gps-receiver-no-signal = no signal

# Bug sweeper
nc-bug-sweeper-user-start = You run the bug sweeper.
nc-bug-sweeper-start = Someone runs a bug sweeper over you.
nc-bug-sweeper-clean = Nothing found.
nc-bug-sweeper-found = Found and pulled out: {$count}.
