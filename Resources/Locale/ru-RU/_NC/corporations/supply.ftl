# SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

nc-corp-supply-title = Терминал снабжения
nc-corp-supply-hint = Выберите партии и закажите. Грузовой AV привезёт их на посадочную площадку корпорации; разгрузите его там кликом.
nc-corp-supply-balance = Счёт отдела: {$balance}
nc-corp-supply-clear = Очистить
nc-corp-supply-order = Заказать
nc-corp-supply-orders = Заказы
nc-corp-supply-no-orders = Заказов нет.
nc-corp-supply-total = Итого: {$total} ({$packs}/{$maximum} партий)
nc-corp-supply-pack-name = {$name} ×{$amount}
nc-corp-supply-order-line = #{$id}: партий {$packs}, ящиков {$crates}, {$cost}. {$status}
nc-corp-supply-status-preparing = Комплектуется, {$minutes}:{$seconds}
nc-corp-supply-status-waiting = Ждёт, пока освободится площадка.
nc-corp-supply-status-arrived = Грузовой AV на посадочной площадке.
nc-corp-supply-order-note = Заказ снабжения #{$id}
nc-corp-supply-ordered = Заказ #{$id} оформлен. Доставка примерно через {$minutes} мин.
nc-corp-supply-unavailable = Поставщик недоступен.
nc-corp-supply-no-access = Заказывать снабжение может только глава корпорации.
nc-corp-supply-empty = Заказ пуст.
nc-corp-supply-too-large = Слишком большой заказ.
nc-corp-supply-no-pad = У корпорации нет посадочной площадки: грузовому AV некуда сесть.
nc-corp-supply-no-money = На счёте отдела не хватает денег.
nc-corp-supply-unloaded = Заказ #{$id} разгружен.
nc-corp-supply-notification-header = Снабжение: {$corporation}
nc-corp-supply-landed = Грузовой AV с заказом #{$id} сел: {$location}. Разгрузите его.
nc-corp-supply-map-marker = Груз #{$id}

nc-corp-supply-category-materials = Материалы
nc-corp-supply-category-equipment = Снаряжение
nc-corp-supply-category-medical = Медикаменты
nc-corp-supply-category-pharma-raw = Фармацевтическое сырьё
nc-corp-supply-category-pharma-reagents = Лабораторные реагенты
nc-corp-supply-category-pharma-packaging = Тара для препаратов
nc-corp-supply-category-agriculture = Сельское хозяйство

ent-NCCorpSupplyConsoleBase = терминал снабжения
    .desc = Заказ материалов и расходников для отделения. Доставка грузовым AV.
ent-NCCorpSupplyPadBase = грузовая посадочная площадка
    .desc = Площадка 5x5 из грузовых поддонов, куда садится грузовой AV корпорации.
ent-NCCorpSupplyShipBase = грузовой AV
    .desc = Корпоративный грузовой AV. Кликните, чтобы выгрузить доставку на площадку.
ent-NCCorpSupplyCrateMilitech = ящик снабжения Militech
    .desc = Запертый ящик от поставщика Militech.
ent-NCCorpSupplyCrateBiotechnica = ящик снабжения Biotechnica
    .desc = Запертый ящик от поставщика Biotechnica.
