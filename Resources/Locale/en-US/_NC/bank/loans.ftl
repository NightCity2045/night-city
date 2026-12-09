# SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

nc-loan-section = Credit
nc-loan-unavailable = The bank is still checking your history.
nc-loan-score = Credit score: { $score } / 100
nc-loan-owed = Owed: { $owed } €$ (borrowed { $principal } €$ at { $rate }%)
nc-loan-due = Due in { $minutes } min
nc-loan-overdue = Overdue by { $minutes } min
nc-loan-offer = Available: { $min }–{ $limit } €$ at { $rate }% over the term
nc-loan-no-offer = No loan is available at this score.
nc-loan-borrow = Borrow
nc-loan-repay = Repay
nc-loan-repay-cash = Pay with cash in hand

nc-loan-error-unavailable = The loan cannot be arranged right now.
nc-loan-error-has-loan = Pay off your current loan first.
nc-loan-error-amount = That amount is not on offer.
nc-loan-bank-issued = { $amount } €$ credited to your account.
nc-loan-bank-repaid = { $amount } €$ paid towards your loan.
nc-loan-bank-overdue = [color=#E05050]Bank: your loan is overdue. { $owed } €$ owed; everything that comes in to your account goes to it.[/color]
nc-loan-bank-garnished = Bank: { $paid } €$ taken towards your loan, { $owed } €$ left.
nc-loan-bank-garnished-closed = Bank: { $paid } €$ taken, your loan is paid off.

nc-loan-shark-tyger-claws = Lao "Fin" Chen
nc-loan-shark-hint = Cash in hand, no questions. Pay back in cash, in person, before the time runs out.
nc-loan-shark-error-has-loan = "You still owe me. Pay first."
nc-loan-shark-lent = "{ $amount } eddies. You have { $minutes } minutes. Don't make me send anyone."
nc-loan-shark-no-debt = "You don't owe me anything. Yet."
nc-loan-shark-paid = { $paid } €$ paid, { $owed } €$ still owed.
nc-loan-shark-paid-off = { $paid } €$ paid. The debt is settled.
nc-loan-shark-overdue = [color=#E05050]A message from an unknown number: "Time's up. { $owed } eddies. We're coming."[/color]

nc-loan-collector-demand = Fin sends his regards. { $amount } eddies, now.
nc-loan-collector-attack = Wrong answer.
nc-loan-collector-took = { $amount } eddies. Fin will be in touch about the rest.
nc-loan-collector-nothing = Empty pockets. We'll be back.
nc-loan-collector-paid = Pleasure doing business.

nc-loan-admin-book = Character { $character }: score { $score }, loaded { $loaded }, late with a shark { $sharkLate }
nc-loan-admin-loan = { $lender }: borrowed { $principal }, owed { $owed }, rate { $rate }%, { $minutes } min to the due date

cmd-ncloan-desc = Shows or changes the loans and credit score of a player's current character.
cmd-ncloan-help = Usage: ncloan <user> | ncloan <user> score <0-100> | ncloan <user> clear
cmd-ncloan-error-args = Usage: ncloan <user> | ncloan <user> score <0-100> | ncloan <user> clear
cmd-ncloan-error-no-character = { $username } is not playing a character.
cmd-ncloan-error-not-loaded = The character's loans are not loaded.
cmd-ncloan-hint-user = <user>
