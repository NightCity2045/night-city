# SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

nc-corp-supply-title = Supply terminal
nc-corp-supply-hint = Pick packs and order. The cargo AV brings them to the corporation's landing pad; click it there to unload.
nc-corp-supply-balance = Department account: {$balance}
nc-corp-supply-clear = Clear
nc-corp-supply-order = Order
nc-corp-supply-orders = Orders
nc-corp-supply-no-orders = No orders.
nc-corp-supply-total = Total: {$total} ({$packs}/{$maximum} packs)
nc-corp-supply-pack-name = {$name} ×{$amount}
nc-corp-supply-order-line = #{$id}: {$packs} packs in {$crates} crates, {$cost}. {$status}
nc-corp-supply-status-preparing = Packing, {$minutes}:{$seconds}
nc-corp-supply-status-waiting = Waiting for the landing pad to be free.
nc-corp-supply-status-arrived = The cargo AV is at the landing pad.
nc-corp-supply-order-note = Supply order #{$id}
nc-corp-supply-ordered = Order #{$id} placed. Delivery in about {$minutes} min.
nc-corp-supply-unavailable = The supplier is unavailable.
nc-corp-supply-no-access = Only the corporation head can order supplies.
nc-corp-supply-empty = The order is empty.
nc-corp-supply-too-large = The order is too large.
nc-corp-supply-no-pad = The corporation has no landing pad: the cargo AV has nowhere to land.
nc-corp-supply-no-money = Not enough money on the department account.
nc-corp-supply-unloaded = Order #{$id} unloaded.
nc-corp-supply-notification-header = Supply: {$corporation}
nc-corp-supply-landed = The cargo AV with order #{$id} landed: {$location}. Unload it.
nc-corp-supply-map-marker = Cargo #{$id}

nc-corp-supply-category-materials = Materials
nc-corp-supply-category-equipment = Equipment
nc-corp-supply-category-medical = Medical supplies
nc-corp-supply-category-pharma-raw = Pharmaceutical raw stock
nc-corp-supply-category-pharma-reagents = Laboratory reagents
nc-corp-supply-category-pharma-packaging = Drug packaging
nc-corp-supply-category-agriculture = Agriculture

ent-NCCorpSupplyConsoleBase = supply terminal
    .desc = Orders materials and supplies for the field office. The delivery comes by cargo AV.
ent-NCCorpSupplyPadBase = cargo landing pad
    .desc = A 5x5 pad of cargo pallets where the corporation's cargo AV sets down.
ent-NCCorpSupplyShipBase = cargo AV
    .desc = A corporate cargo AV. Click it to unload the delivery onto the pad.
ent-NCCorpSupplyCrateMilitech = Militech supply crate
    .desc = A locked crate from a Militech supplier.
ent-NCCorpSupplyCrateBiotechnica = Biotechnica supply crate
    .desc = A locked crate from a Biotechnica supplier.
