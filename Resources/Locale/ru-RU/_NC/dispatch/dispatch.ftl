# SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

## Services and programs

nc-emergency-service-ncpd = NCPD
nc-emergency-service-trauma = Trauma Team
nc-emergency-program-name = Экстренный вызов
nc-dispatch-program-name = Диспетчер

## Incidents

nc-dispatch-notification-header = Диспетчер: {$service}
nc-dispatch-notification-new = #{$id} {$kind}: {$location}, этаж {$z}. {$message}
nc-dispatch-kind-call = Вызов
nc-dispatch-kind-biomonitor = Биомонитор
nc-dispatch-kind-shooting = Стрельба
nc-dispatch-location-building = {$building}, {$district}
nc-dispatch-location-unknown = место не определено
nc-dispatch-map-marker = #{$id} {$kind}
nc-dispatch-message-empty = без подробностей
nc-dispatch-caller-sensor = датчик выстрелов
nc-dispatch-shooting-message = Зафиксирована стрельба.
nc-dispatch-biomonitor-critical = Биомонитор: критическое состояние.
nc-dispatch-biomonitor-dead = Биомонитор: признаков жизни нет.

## Caller messages

nc-dispatch-call-sent = Вызов #{$id} отправлен.
nc-dispatch-call-sent-uncovered = Вызов #{$id} отправлен. Вы вне зоны патрулирования: быстрого ответа не ждите.
nc-dispatch-call-unavailable = Служба недоступна.
nc-dispatch-call-no-signal = Здесь нет связи.
nc-dispatch-call-already = У вас уже есть активный вызов в эту службу.
nc-dispatch-call-cooldown = Подождите, прежде чем звонить снова.
nc-dispatch-call-no-account = У вас нет банковского счёта.
nc-dispatch-call-no-money = На счёте не хватает денег.
nc-dispatch-accepted = Вызов #{$id} принят: едет {$responder}.
nc-dispatch-arrived = Вызов #{$id}: экипаж на месте.
nc-dispatch-closed = Вызов #{$id} закрыт.
nc-dispatch-closed-expired = Вызов #{$id} закрыт: никто не ответил вовремя.
nc-dispatch-closed-cancelled = Вызов #{$id} отменён.
nc-dispatch-refund = Вызов #{$id}: возвращено {$amount} €$.
nc-dispatch-crew-bonus = Премия за эвакуацию: {$amount} €$ на ваш счёт.

## Dispatcher program

nc-dispatch-unavailable = Программа для сотрудников NCPD и Trauma Team.
nc-dispatch-empty = Активных вызовов нет.
nc-dispatch-title = {$service}: вызовы
nc-dispatch-status-open = ждёт
nc-dispatch-status-accepted = принял {$responder}
nc-dispatch-status-on-scene = на месте
nc-dispatch-row-title = #{$id} {$kind}
nc-dispatch-row-age = {$minutes} мин
nc-dispatch-row-location = {$location}, этаж {$z}
nc-dispatch-row-shots = Выстрелов: {$shots}
nc-dispatch-row-caller = {$caller}: {$message}
nc-dispatch-row-plan = Тариф: {$plan}
nc-dispatch-row-uncovered = Вне зоны патрулирования
nc-dispatch-accept = Принять
nc-dispatch-close = Закрыть
nc-dispatch-not-found = Вызова больше нет.
nc-dispatch-already-taken = Этот вызов уже приняли.

## Emergency program

nc-emergency-balance = Баланс счёта: {$balance}
nc-emergency-message-placeholder = Что случилось?
nc-emergency-call = Вызвать
nc-emergency-cancel = Отменить
nc-emergency-price = Цена вызова: {$price}
nc-emergency-free = Вызов бесплатный
nc-emergency-status-open = Вызов #{$id}: ждём экипаж.
nc-emergency-status-accepted = Вызов #{$id}: едет {$responder}.
nc-emergency-status-on-scene = Вызов #{$id}: экипаж на месте.
nc-emergency-cooldown = Следующий вызов через {$seconds} с.

## Trauma Team subscription

nc-trauma-subscription-title = Подписка Trauma Team
nc-trauma-current-plan = Ваш тариф: {$plan}, осталось {$hours} ч {$minutes} мин.
nc-trauma-no-plan = Подписки нет. Бесплатно Trauma Team выезжает только к подписчикам; разовый вызов оплачивается сразу.
nc-trauma-unsubscribe = Отменить подписку
nc-trauma-plan-line = {$plan}: {$price} на {$hours} ч, прибытие за {$minutes} мин
nc-trauma-subscribe = Оформить на {$hours} ч
nc-trauma-subscribed = Trauma Team: тариф {$plan} подключён на {$hours} ч.
nc-trauma-current-plan-pending = Ваш тариф: {$plan}. Срок пойдёт, когда в городе запустятся часы.
nc-trauma-renew = Продлить на {$hours} ч
nc-trauma-renewed = Trauma Team: тариф {$plan} продлён на {$hours} ч.
nc-trauma-expired = Trauma Team: срок тарифа {$plan} истёк.
nc-trauma-unsubscribed = Подписка Trauma Team отменена.
nc-trauma-plan-silver = Серебряный
nc-trauma-plan-silver-desc = Биомонитор, бригада, стабилизация на месте и доставка в автодок клиники; скидка 25% на любой счёт автодока.
nc-trauma-plan-gold = Золотой
nc-trauma-plan-gold-desc = Более быстрая бригада и эвакуация в автодок клиники; скидка 70% на любой счёт автодока.
nc-trauma-plan-platinum = Платиновый
nc-trauma-plan-platinum-desc = Самая быстрая бригада, эвакуация даже под огнём; скидка 90% на любой счёт автодока.

## NCPD monitoring console

ent-NCComputerPoliceMonitor = консоль наблюдения NCPD
    .desc = Полицейская сеть смотрит на город. Каждая точка — человек; насколько она свежая, зависит от района.
ent-NCPoliceMonitorComputerCircuitboard = плата консоли наблюдения NCPD
    .desc = Печатная плата консоли наблюдения NCPD.
ent-NCEmergencyCartridge = картридж экстренного вызова
    .desc = Программа для вызова NCPD и Trauma Team.
ent-NCDispatchCartridge = картридж диспетчера
    .desc = Вызовы NCPD и Trauma Team.
nc-police-monitor-title = Наблюдение NCPD за городом
nc-police-monitor-hint = ПКМ по точке: имя и должность. В OCZ, Hot Zone и Reclamation Zone покрытия нет.
nc-police-monitor-count = Видно: {$count}
nc-police-monitor-no-job = без должности

## Городская NPC-бригада Trauma Team
nc-trauma-npc-crew = экипаж AV Trauma Team
nc-trauma-npc-landed = Рядом садится AV Trauma Team. Бригада идёт к вам.
nc-trauma-npc-stabilising = Медики Trauma Team берутся за пациента.
nc-trauma-npc-no-autodoc = Свободного автодока в клиниках нет. Бригада оставляет вас стабилизированным на месте.
nc-trauma-npc-unpaid = Автодок принял вас, но лечение не оплачено. Оплатите его в окне автодока или дождитесь врача.
nc-trauma-npc-evacuated = Вызов #{$id}: пациента доставили в автодок клиники.
nc-trauma-npc-stabilised = Вызов #{$id}: пациента стабилизировали на месте.
nc-trauma-npc-failed = Вызов #{$id}: бригада Trauma Team выведена из строя. Вызов закрыт.
nc-trauma-npc-lost = Вызов #{$id}: бригада не нашла пациента. Вызов закрыт.
nc-trauma-npc-work-pack = Медик Trauma Team тампонирует раны {$patient} и зажимает сосуды.
nc-trauma-npc-work-iv = Медик Trauma Team ставит {$patient} капельницу.
nc-trauma-npc-work-monitor = Медик Trauma Team следит за пульсом и дыханием {$patient} по монитору.
nc-trauma-npc-work-stable = Состояние {$patient} стабильно. Кровотечение остановлено.
nc-trauma-npc-field-start = Автодоков в городе нет. Бригада лечит вас прямо здесь ({$seconds} с).
nc-trauma-npc-field-unpaid = Автодоков в городе нет, а на вашем счёте не хватает на лечение на месте. Вас оставляют стабилизированным.
nc-trauma-npc-field-clean = Медик Trauma Team промывает и чистит раны {$patient}.
nc-trauma-npc-field-suture = Медик Trauma Team закрывает раны {$patient} степлером и герметиком.
nc-trauma-npc-field-bone = Медик Trauma Team вправляет кости {$patient} и фиксирует их полевой шиной.
nc-trauma-npc-field-blood = Медик Trauma Team вешает над {$patient} пакет синтетической крови.
nc-trauma-npc-field-done = Медик Trauma Team заканчивает с {$patient} и собирает укладку.
nc-trauma-npc-field-done-self = Бригада Trauma Team закончила с вами. Вас подлатали.
nc-trauma-npc-treated = Вызов #{$id}: пациента вылечили на месте.

nc-trauma-subscribers-title = Подписчики Trauma Team
nc-trauma-subscribers-count = Подписчиков в городе: { $count }
nc-trauma-subscribers-empty = Сейчас в городе нет ни одного подписчика.
nc-trauma-subscribers-column-name = Клиент
nc-trauma-subscribers-column-plan = План
nc-trauma-subscribers-column-left = Оплачено
nc-trauma-subscribers-column-condition = Биомонитор
nc-trauma-subscribers-column-location = Где
nc-trauma-subscribers-left = { $hours } ч { $minutes } мин
nc-trauma-subscribers-left-unknown = —
nc-trauma-subscribers-condition-stable = Стабилен
nc-trauma-subscribers-condition-bleeding = Кровотечение
nc-trauma-subscribers-condition-critical = Критическое
nc-trauma-subscribers-condition-dead = Нет признаков жизни
nc-trauma-subscribers-location-building = { $building }, { $district }
nc-trauma-subscribers-location-unknown = Неизвестно

ent-NCComputerTraumaSubscribers = консоль подписчиков Trauma Team
    .desc = Все подписчики в городе: план, оставшееся время и показания биомонитора.
ent-NCTraumaSubscribersComputerCircuitboard = плата консоли подписчиков Trauma Team
    .desc = Печатная плата компьютера для консоли подписчиков Trauma Team.
