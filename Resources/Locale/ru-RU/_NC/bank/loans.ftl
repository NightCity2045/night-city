# SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

nc-loan-section = Кредит
nc-loan-unavailable = Банк ещё проверяет вашу историю.
nc-loan-score = Кредитный рейтинг: { $score } / 100
nc-loan-owed = Долг: { $owed } €$ (взято { $principal } €$ под { $rate }%)
nc-loan-due = Вернуть через { $minutes } мин
nc-loan-overdue = Просрочено на { $minutes } мин
nc-loan-offer = Доступно: { $min }–{ $limit } €$ под { $rate }% за срок
nc-loan-no-offer = С таким рейтингом кредит не выдаётся.
nc-loan-borrow = Взять
nc-loan-repay = Погасить
nc-loan-repay-cash = Отдать наличные из руки

nc-loan-error-unavailable = Сейчас оформить кредит нельзя.
nc-loan-error-has-loan = Сначала погасите текущий кредит.
nc-loan-error-amount = Такую сумму не выдают.
nc-loan-bank-issued = На счёт зачислено { $amount } €$.
nc-loan-bank-repaid = В счёт кредита внесено { $amount } €$.
nc-loan-bank-overdue = [color=#E05050]Банк: кредит просрочен. Долг { $owed } €$; все поступления на счёт идут в его погашение.[/color]
nc-loan-bank-garnished = Банк: в счёт кредита списано { $paid } €$, осталось { $owed } €$.
nc-loan-bank-garnished-closed = Банк: списано { $paid } €$, кредит погашен.

nc-loan-shark-tyger-claws = Лао «Плавник» Чен
nc-loan-shark-hint = Наличные сразу, без вопросов. Вернуть наличными, лично, пока не вышло время.
nc-loan-shark-error-has-loan = «Ты мне ещё должен. Сначала верни».
nc-loan-shark-lent = «{ $amount } эдди. У тебя { $minutes } минут. Не заставляй меня кого-то посылать».
nc-loan-shark-no-debt = «Ты мне ничего не должен. Пока».
nc-loan-shark-paid = Отдано { $paid } €$, долг ещё { $owed } €$.
nc-loan-shark-paid-off = Отдано { $paid } €$. Долг закрыт.
nc-loan-shark-overdue = [color=#E05050]Сообщение с неизвестного номера: «Время вышло. { $owed } эдди. Мы идём».[/color]

nc-loan-collector-demand = Плавник передаёт привет. { $amount } эдди, сейчас.
nc-loan-collector-attack = Неправильный ответ.
nc-loan-collector-took = { $amount } эдди. Насчёт остального Плавник с тобой свяжется.
nc-loan-collector-nothing = Пустые карманы. Мы вернёмся.
nc-loan-collector-paid = Приятно иметь с тобой дело.

nc-loan-admin-book = Персонаж { $character }: рейтинг { $score }, загружен { $loaded }, просрочка у ростовщика { $sharkLate }
nc-loan-admin-loan = { $lender }: взято { $principal }, долг { $owed }, ставка { $rate }%, { $minutes } мин до срока

cmd-ncloan-desc = Показывает или меняет кредиты и кредитный рейтинг текущего персонажа игрока.
cmd-ncloan-help = Использование: ncloan <user> | ncloan <user> score <0-100> | ncloan <user> clear
cmd-ncloan-error-args = Использование: ncloan <user> | ncloan <user> score <0-100> | ncloan <user> clear
cmd-ncloan-error-no-character = { $username } не играет персонажем.
cmd-ncloan-error-not-loaded = Кредиты персонажа не загружены.
cmd-ncloan-hint-user = <user>

ent-NCLoanSharkTygerClaws = Лао «Плавник» Чен
    .desc = Деньги «Тигриных когтей». Даёт в долг всем, улыбается всем, ничего не забывает.
ent-NCMobHumanLoanCollectorTygerClaws = коллектор (Тигриные когти)
    .desc = Выбивает долги для «Тигриных когтей». С дубинкой и без терпения.
    .suffix = Коллектор
