# SPDX-FileCopyrightText: 2026 Astro
# SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0
# SPDX-FileComment: Community Funding Additional Permission applies; see COMMUNITY-FUNDING-PERMISSION.md.

guide-entry-nc-money = Money and Property
guide-entry-nc-money-bank = Bank and ATMs
guide-entry-nc-money-loans = Bank Loans
guide-entry-nc-money-sharks = Loan Sharks and Collectors
guide-entry-nc-money-shops = Shops
guide-entry-nc-money-pawn = Pawn Buyers
guide-entry-nc-money-property = Renting Property
guide-entry-nc-money-cars = Buying and Selling Cars

# Overview

nc-guide-money-root-h = [head=1]Money and Property[/head]
nc-guide-money-root-intro = Almost all of the city's money goes through the [color=#58e6d9]Night City Bank[/color]. Every character has a personal account: the account and the money on it carry over between rounds. [color=#58e6d9]Cash[/color] (eddies, €$) is carried on you — you can hand it over, lose it or have it taken in a robbery.
nc-guide-money-root-earn = [head=2]Where money comes from[/head]
    • Salaries for the staff of the organizations — every 30 minutes, from the department account.
    • Fixer jobs — paid in cash or by transfer to your account.
    • Selling things to pawn buyers — cash only.
    • A bank loan or a loan shark — when you need a lot at once.
nc-guide-money-root-pages = [head=2]Pages in this section[/head]
    • [textlink="Bank and ATMs" link="NCGuideMoneyBank"] — the account, cash, transfers, fees and salaries.
    • [textlink="Bank Loans" link="NCGuideMoneyLoans"] — credit score, limit, interest and overdue loans.
    • [textlink="Loan Sharks and Collectors" link="NCGuideMoneySharks"] — cash on credit and what happens when you are late.
    • [textlink="Shops" link="NCGuideMoneyShops"] — paying, stock, street vendors and the black market.
    • [textlink="Pawn Buyers" link="NCGuideMoneyPawn"] — selling things and how the price is set.
    • [textlink="Renting Property" link="NCGuideMoneyProperty"] — apartments and garages, key cards, lease resale, home.
    • [textlink="Buying and Selling Cars" link="NCGuideMoneyCars"] — the car dealer, keys and deals between players.

# Bank

nc-guide-money-bank-h = [head=1]Bank and ATMs[/head]
nc-guide-money-bank-account = [head=2]Your account[/head]
    The account opens by itself the first time a new character enters a round: it starts with 1000 €$, and 200 €$ in cash is put in your hands — once. The account number (like NC-123456) and the balance are posted to chat every time you enter a round. The account belongs to the character, not to an ID card or PDA.
nc-guide-money-bank-atm = [head=2]ATM[/head]
    ATMs are marked on the city map (their badges show when you zoom in). To deposit cash:
    1. Click the ATM with a stack of cash — it goes into the slot.
    2. Open the ATM and press "Deposit cash". The amount minus the fee goes to your account.
    To withdraw: enter an amount and press "Withdraw" — the cash ends up in your hands. Withdrawals are free. The ATM is also where you take a [textlink="loan" link="NCGuideMoneyLoans"].
nc-guide-money-bank-pda = [head=2]The "Bank" PDA program[/head]
    The program is on every PDA. It shows your account number, balance, fee rate and recent operations. [bold]Transfers are made only here[/bold]: enter the recipient's account number and the amount and press "Send". Before sending you see how much will be charged, fee included.
nc-guide-money-bank-fees = [head=2]Bank fee[/head]
    The bank takes a fee on two operations:
    • cash deposits — the fee is taken out of the deposited amount;
    • transfers — the fee is added on top and charged to the sender.
    The rate depends on the account: personal accounts of residents pay 40% by default, organization accounts 10 to 20%. The administration can change the rates; the current one is always shown at the ATM and in the "Bank" program. Withdrawals, shop purchases, rent, salaries and fixer payments carry no fee. So cash is better spent where it is accepted than paid into the bank.
nc-guide-money-bank-salary = [head=2]Salary[/head]
    Organization staff are paid every 30 minutes of the round, from their department's account to their personal account, with no fee. The amount depends on the job and is set by the head of the department. Only those who are in the game and alive at payday are paid. If the department account is short, the payment is missed and you get a message in chat. Each salary raises your credit score a little.
nc-guide-money-bank-history = [head=2]Operation history[/head]
    The bank remembers the operations of the current round only; a new round starts with a clean history, while the balance stays.
nc-guide-money-bank-terminal = [head=2]Department finance terminal[/head]
    Every organization has its own finance terminal in its office: only the head of the department deposits and withdraws budget money, sets the salaries of the jobs and sees the account history. Work in the organizations is covered in [textlink="Jobs" link="NCGuideJobs"].

# Loans

nc-guide-money-loans-h = [head=1]Bank Loans[/head]
nc-guide-money-loans-intro = The bank lends money onto your account at the ATM, in the "Credit" section. How much and at what rate depends on your [color=#58e6d9]credit score[/color]. You can have only one bank loan at a time.
nc-guide-money-loans-score = [head=2]Credit score[/head]
    The score is a number from 0 to 100. A new character starts at 50, and it is kept between rounds. It changes like this:
    • +1 for every salary received;
    • +10 for a loan repaid on time;
    • +2 for a loan repaid late;
    • −15 when a loan becomes overdue, and another −10 for every further hour it stays overdue.
nc-guide-money-loans-limit = [head=2]How much and at what rate[/head]
    {""}[bold]Limit[/bold] = 20 000 €$ × (score / 100)², rounded down to the hundred. The [bold]rate[/bold] for the whole term falls evenly from 30% at a score of 0 to 5% at a score of 100. For example:
    • score 50 — up to 5000 €$ at 18%;
    • score 80 — up to 12 800 €$ at 10%;
    • score 100 — up to 20 000 €$ at 5%.
    The bank lends no less than 100 €$, and nothing at all at a score of 0. The ATM shows your exact figures.
nc-guide-money-loans-take = [head=2]Taking and repaying a loan[/head]
    1. Open an ATM, enter the amount in the "Credit" section and press "Borrow". The money lands on your account at once.
    2. The term is 60 minutes of city time. City time runs only while a round is on, so the term stands still between rounds.
    3. Repay at any time, in full or in parts: enter the amount and press "Repay". The money is taken from your account.
    While the loan is not overdue, the bank itself takes a quarter of each of your salaries towards it.
nc-guide-money-loans-interest = [head=2]Interest and overdue loans[/head]
    Interest is added once an hour of city time. When the term ends, the debt grows by the loan's rate and the loan becomes overdue. After that every hour adds the same rate again, until the debt reaches three times the amount borrowed.
    While the loan is overdue, [color=#58e6d9]everything that comes in to the account[/color] — cash deposits, transfers, salary, fixer payments and other income — goes straight to paying it off. The debt dies with the character.

# Loan sharks

nc-guide-money-sharks-h = [head=1]Loan Sharks and Collectors[/head]
nc-guide-money-sharks-intro = A [color=#58e6d9]loan shark[/color] stands at their spot and is marked on the city map. They lend cash in hand to anyone — no account and no credit score needed, usually more than the bank, but dearer. They do not touch your bank credit score. You can owe a shark and the bank at the same time, but a shark gives only one loan at a time.
nc-guide-money-sharks-terms = [head=2]Terms[/head]
    The amount and the rate depend on your [textlink="street reputation" link="NCGuideStreet"] (levels 0 to 5):
    • with no reputation — up to 5000 €$ at 60% for the term;
    • every level adds 9000 €$ to the limit and takes 7% off the rate;
    • at the top level — up to 50 000 €$ at 25%.
    They lend no less than 500 €$. Anyone who has ever been late with a shark pays 10% more for good (but never under 25%). The term is 60 minutes of city time. Interest grows as with the bank: when the term ends the debt grows by the rate, and then by the rate again every hour, up to three times the loan.
nc-guide-money-sharks-borrow = [head=2]Taking and repaying[/head]
    1. Talk to the shark, enter the amount and press "Borrow". The cash ends up in your hands.
    2. To repay, take cash in your active hand and press "Pay with cash in hand" in their window — or simply click them with the cash.
    Repayment is in cash and in person only, in parts if you like; they never take more than you owe.
nc-guide-money-sharks-collectors = [head=2]Collectors[/head]
    When the term ends, a message comes from an unknown number. About a minute later two [color=#58e6d9]collectors[/color] with truncheons come round a corner you cannot see and demand the whole debt.
    • You have about 30 seconds: click a collector with cash and it goes towards the debt. As soon as the debt is closed, the collectors leave.
    • Don't pay in time or try to walk away, and they beat you until you go down, then take all the cash you carry towards the debt.
    • While the debt stands, the collectors come back 15 minutes after every visit. Fighting them off or running away only puts off the next one.

# Shops

nc-guide-money-shops-h = [head=1]Shops[/head]
nc-guide-money-shops-intro = The city's shops are vending machines: groceries, alcohol, clothing, furniture, tools, building materials, a pharmacy, guns and implants. They are all marked on the [textlink="city map" link="NCGuideCity"].
nc-guide-money-shops-buy = [head=2]How to buy[/head]
    1. Open the machine. Goods are sorted into category tabs; each line shows the price and how many are left.
    2. Press "Account" — the money is taken from your bank account with no fee. Or "Cash" — exactly the price is taken from the cash you carry: in your hands, clothes and bags.
    3. Small goods go straight into your hands (at your feet if your hands are full). Big things appear at the nearest shop pickup point, or in front of the machine if there is none.
    Furniture is sold as flatpacks — you assemble it yourself.
nc-guide-money-shops-stock = [head=2]Stock[/head]
    Each machine has its own stock for the round. A sold-out line reads "Sold out until next round" and comes back only in a new round.
nc-guide-money-shops-special = [head=2]Guns and implants[/head]
    The gun store machine sells only licensed 9×19 mm and 11 mm pistols and their ammunition. The serial number of a gun bought there is registered to the buyer, and the police can trace it. The implant machine sells only civilian implants, no combat ones. Cars are sold at the car dealer — see [textlink="Buying and Selling Cars" link="NCGuideMoneyCars"].
nc-guide-money-shops-street = [head=2]Street vendors[/head]
    Now and then street vendors set up against the walls of buildings, with food or small goods. Talk to a vendor to see what they sell. They take [bold]cash only[/bold].
nc-guide-money-shops-black = [head=2]Black market[/head]
    The black market vendomat sells what ordinary shops do not: guns heavier than the gun store's pistols, grenades and explosives, armor, combat implants, drugs and other contraband. You pay the same way — from your account or in cash.

# Pawn buyers

nc-guide-money-pawn-h = [head=1]Pawn Buyers[/head]
nc-guide-money-pawn-intro = Pawn buyers stand at their spots in the city, each with a pallet beside them. They are marked on the map. A buyer pays their share of an item's street value:
    • "Golden" Eddie — 35%;
    • the Second Chance buyer — 50%;
    • the back-alley fence — 65%.
nc-guide-money-pawn-sell = [head=2]How to sell[/head]
    1. Pile the goods on the buyer's pallet. Crates and bags count together with their contents.
    2. Talk to the buyer: the window shows the offer for each item and the total.
    3. Press "Sell" on an item or "Sell all". A crate or bag is bought only when empty — unpack it first or sell everything at once.
    4. You are paid in cash, straight into your hands, and the goods are gone.
nc-guide-money-pawn-price = [head=2]How the price is set[/head]
    An item's street value is worked out like this:
    • fixer mission goods and combat implants have a fixed price of their own;
    • goods sold in the city's shops — 90% of the lowest shop price;
    • anything printed on a fabricator — its materials plus 10%;
    • material sheets — by the material;
    • everything else — by category (guns, armor, implants, organs, clothing, food and so on), and whatever fits nowhere goes as junk for a couple of eddies.
    Medicine is valued by what is really in it and never above the shop price. Damaged items, drained batteries and worn organs fetch less.
nc-guide-money-pawn-refused = [head=2]What they refuse[/head]
    A buyer will not take cash, ID cards, PDAs, key cards, brains, living creatures or mercenaries' gear.
nc-guide-money-pawn-log = [head=2]The police log[/head]
    Every sale to any buyer goes into the round log: the time, the buyer, the seller, the item and the sum. The NCPD opens it on the NCPD records terminal with the "Pawn log" button. The seller is written down as they look from the outside: a masked face stays unknown.

# Property

nc-guide-money-property-h = [head=1]Renting Property[/head]
nc-guide-money-property-intro = Apartments, garages and commercial premises are let by the [color=#58e6d9]real estate agency[/color]; its terminal is marked on the city map. The list shows each property's district, building, floor, area, number of doors, hourly rent and status. Payment is from your bank account only, with no fee.
nc-guide-money-property-rent = [head=2]How to rent[/head]
    1. Pick a vacant property and a term: 2, 6, 12 or 24 hours. The hourly rent times the term is charged at once.
    2. You get a key card in your hands for every door of the property.
    3. The term counts in hours of city time, which runs only while a round is on. The lease carries over between rounds.
    You can extend at any time by the same terms — the hours are added to those already paid. You can also end the lease, but prepaid rent is not returned and the locks are changed.
nc-guide-money-property-cards = [head=2]Key cards and locks[/head]
    A locked door lets you in from outside only with a current card for that door — in hand, worn, or in a PDA or wallet. From inside the door always opens. To lock or unlock a door, use the card on it or pick the "Lock" / "Unlock" action; from inside you need no card. An unlocked door opens for anyone.
    • A [bold]duplicate card[/bold] for any door costs 50 €$.
    • [bold]Changing the locks[/bold] costs 250 €$: every old card stops working and you get a new set. Changing the locks also mends a lock broken by a police ram.
    Mind that a locked lock can be picked — quietly, but not quickly.
nc-guide-money-property-resale = [head=2]Reselling a lease[/head]
    1. On your lease, set a price and, if you like, the buyer's account number — then only they can buy it. Press "Offer for resale".
    2. The buyer finds it in the agency list and presses "Buy the lease". The price goes to the seller by bank transfer, with the bank fee on top, paid by the buyer.
    3. The locks change, and the buyer gets new cards and all the prepaid time left.
    Changed your mind — press "Take off the market".
nc-guide-money-property-home = [head=2]Home[/head]
    You can mark one of your leases with the "Enter the round here" button. Then, whatever your job, your character enters the round at home: on a bed inside, or just inside the door if there is no bed. The mark goes when the lease ends or is sold.
nc-guide-money-property-expiry = [head=2]When the term runs out[/head]
    A warning comes to chat 15 minutes before the lease ends. When the prepaid time is up, the lease closes and the locks change. Whatever was left inside stays there, but your cards no longer open the door.

# Cars

nc-guide-money-cars-h = [head=1]Buying and Selling Cars[/head]
nc-guide-money-cars-intro = Cars are sold at the [color=#58e6d9]car dealer terminal[/color]; next to it is the car delivery pallet. The models are sorted into classes: economy, utility, luxury and sport. Prices are in the terminal. It also sells parts, fluids, fuel, tools and cables for the workshop.
nc-guide-money-cars-buy = [head=2]How to buy[/head]
    1. Clear the delivery pallet: no cars, people or things may stand on it.
    2. Pick a car and pay from your account. Cars are not sold for cash.
    3. The car rolls out onto the pallet already registered to you, with the key in your hands.
    If there is no delivery pallet nearby or it is occupied, the purchase does not go through and nothing is charged.
nc-guide-money-cars-limit = [head=2]No more than three[/head]
    A character may own no more than three cars, counting those waiting for a free delivery pallet. The dealer will not sell a fourth.
nc-guide-money-cars-keys = [head=2]Registration and keys[/head]
    The "Ownership and sale" action on a car opens the owner's window. The "Replace keys and revoke old keys" button gives you a new key, and every earlier key stops fitting — useful when a key is lost or stolen. An unclaimed car can be taken with the "Register this unclaimed car" action, if you are still under the limit. All of this is done standing next to a stopped, empty car with the engine off, and replacing the keys needs the key on you.
nc-guide-money-cars-sale = [head=2]Selling to another player[/head]
    1. The owner, holding the key, and the buyer stand next to a stopped, empty car with the engine off.
    2. The owner opens "Ownership and sale", enters a price and presses "Offer handover". A price of 0 is a gift.
    3. The buyer presses "Pay and accept this car" in the same window. The price goes to the owner by bank transfer, with the bank fee on top, paid by the buyer. Both need a bank account.
    4. The buyer gets a new key, and every old key is revoked.
nc-guide-money-cars-persist = [head=2]Your car between rounds[/head]
    A registered car stays with its character, along with its parts and whatever is inside it. In the next round it stands where you left it if the spot is clear; otherwise it waits its turn and rolls out onto a free delivery pallet. The car of a character who died comes back unclaimed, and the old keys no longer fit it. How to drive is covered in [textlink="Transport" link="NCGuideTransport"].
