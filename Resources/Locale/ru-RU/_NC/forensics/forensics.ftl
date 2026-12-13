# Сканер криминалиста
nc-forensic-scanner-findings = Заключения

# Баллистика
nc-ballistics-casing = Стреляная гильза. След бойка оружия {$serial}, выстрел около {$minutes} мин назад.
nc-ballistics-serial = Серийный номер оружия: {$serial}
nc-ballistics-registered = Зарегистрировано на {$holder} ({$issuer}).
nc-ballistics-unregistered = В реестре оружия не значится.
nc-ballistics-issuer-personal = частный владелец
nc-ballistics-match = След бойка СОВПАДАЕТ с гильзой, отсканированной этим сканером.

# Осмотр тела
nc-postmortem-dead = Мёртв около {$minutes} мин.
nc-postmortem-no-wounds = Ран не найдено.
nc-postmortem-ballistic = Огнестрельные раны: входных {$entries}, выходных {$exits}, пуль внутри: {$kept}. Зоны: {$zones}.
nc-postmortem-wounds = {$kind}: {$count}. Зоны: {$zones}.
nc-postmortem-latest = Последняя рана нанесена около {$minutes} мин назад.
nc-postmortem-kind-ballistic = Огнестрельные раны
nc-postmortem-kind-slash = Резаные раны
nc-postmortem-kind-pierce = Колотые раны
nc-postmortem-kind-blunt = Тупые травмы
nc-postmortem-kind-thermal = Ожоги
nc-postmortem-kind-electrical = Электроожоги
nc-postmortem-kind-blast = Взрывные травмы
nc-postmortem-kind-cold = Обморожения
nc-postmortem-kind-pressure = Баротравмы
nc-postmortem-kind-chemical = Химические ожоги
nc-postmortem-kind-amputation = Ампутации

# Поиск по базе
nc-forensic-lookup-fingerprint = Отпечаток принадлежит: {$name}.
nc-forensic-lookup-dna = ДНК принадлежит: {$name}.
nc-forensic-lookup-weaponregistered = {$detail}
nc-forensic-lookup-weaponunregistered = {$detail}
nc-forensic-lookup-weapon-detail = {$weapon} {$serial} зарегистрировано на {$name} ({$issuer}).
nc-forensic-lookup-weapon-unregistered = {$weapon} {$serial} в реестре оружия не значится.

# Пакеты для улик
nc-evidence-bag-sealed = Вы запечатываете пакет для улик.
nc-evidence-bag-open = Пакет пуст и не запечатан.
nc-evidence-bag-intact = [color=green]Пломба цела.[/color]
nc-evidence-bag-broken = [color=red]Пломба сорвана.[/color]
nc-evidence-bag-label = Бирка: {$contents}. Опечатал {$by}, {$where}, {$time}.
nc-evidence-bag-unknown = неизвестно

# GPS-трекеры
nc-gps-tracker-planted = Вы прикрепляете трекер.
nc-gps-tracker-examine = Код на этикетке: {$code}.
nc-gps-tracker-contact = Трекер {$code}
nc-gps-tracker-found-on-scan = Скрытых передатчиков на теле: {$count}.
nc-gps-receiver-paired = Трекер {$code} привязан.
nc-gps-receiver-already = Этот трекер уже привязан.
nc-gps-receiver-full = Приёмник не может принять больше трекеров.
nc-gps-receiver-empty = Нет привязанных трекеров.
nc-gps-receiver-line = {$code}: {$place}
nc-gps-receiver-place = {$district}, {$building}, этаж {$floor}
nc-gps-receiver-unknown = неизвестный район
nc-gps-receiver-street = улица
nc-gps-receiver-no-signal = нет сигнала

# Детектор жучков
nc-bug-sweeper-user-start = Вы проводите детектором жучков.
nc-bug-sweeper-start = Кто-то проводит по вам детектором жучков.
nc-bug-sweeper-clean = Ничего не найдено.
nc-bug-sweeper-found = Найдено и извлечено: {$count}.

ent-NCEvidenceBag = пакет для улик
    .desc = Прозрачный пакет с зип-замком и биркой. Первое, что в него положат, его запечатывает; достанешь — пломбы больше нет.
ent-NCBoxEvidenceBags = коробка пакетов для улик
    .desc = Коробка пакетов для улик NCPD.
ent-NCLockerEvidenceNCPD = шкаф вещдоков NCPD
    .desc = Опечатанные пакеты кладут сюда, и здесь они остаются. Открывается только картами NCPD.
ent-NCGpsTracker = GPS-трекер
    .desc = Магнитная шайба с короткой антенной. Прилепи на человека или его машину, привяжи приёмник — и ты знаешь, где он.
ent-NCGpsTrackerPolice = GPS-трекер NCPD
    .desc = Табельный магнитный трекер NCPD. Кроме привязанных приёмников он передаёт себя на консоль слежения участка, где бы ни был.
ent-NCGpsReceiver = GPS-приёмник
    .desc = Ручной приёмник. Коснись им трекера, чтобы привязать; на экране видно, где каждый привязанный трекер.
ent-NCBugSweeper = детектор жучков
    .desc = Радиочастотный щуп. Проведи над человеком или машиной — найдёт всё, что на них спрятано и передаёт.
