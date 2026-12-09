# SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

nc-radio-ncpd = NCPD
nc-radio-trauma-team = Trauma Team
nc-radio-medcenter = MedCenter
nc-radio-militech = Militech
nc-radio-biotechnica = Biotechnica
nc-radio-zhirafa = Zhirafa
nc-radio-news54 = News54
nc-radio-emergency = 911
nc-radio-news-fm = News54 FM
nc-radio-private-line = Частная линия

ent-NCEncryptionKeyNCPD = ключ шифрования NCPD
    .desc = Открывает полицейскую частоту NCPD и экстренный канал 911.
ent-NCEncryptionKeyTraumaTeam = ключ шифрования Trauma Team
    .desc = Открывает частоту Trauma Team и экстренный канал 911.
ent-NCEncryptionKeyMedCenter = ключ шифрования MedCenter
    .desc = Открывает частоту MedCenter и экстренный канал 911.
ent-NCEncryptionKeyMilitech = ключ шифрования Militech
    .desc = Открывает шифрованную частоту Militech. Шифр можно сменить.
ent-NCEncryptionKeyBiotechnica = ключ шифрования Biotechnica
    .desc = Открывает шифрованную частоту Biotechnica. Шифр можно сменить.
ent-NCEncryptionKeyZhirafa = ключ шифрования Zhirafa
    .desc = Открывает частоту городских служб Zhirafa.
ent-NCEncryptionKeyNews54 = ключ шифрования News54
    .desc = Открывает частоту редакции News54.

ent-NCClothingHeadsetNCPD = гарнитура NCPD
    .desc = Полицейская гарнитура. Диспетчерская не спит.
ent-NCClothingHeadsetTraumaTeam = гарнитура Trauma Team
    .desc = Связь Trauma Team. Каждая секунда на счету.
ent-NCClothingHeadsetMedCenter = гарнитура MedCenter
    .desc = Связь персонала MedCenter.
ent-NCClothingHeadsetMilitech = гарнитура Militech
    .desc = Шифрованная связь полевого офиса Militech.
ent-NCClothingHeadsetBiotechnica = гарнитура Biotechnica
    .desc = Шифрованная связь полевого офиса Biotechnica.
ent-NCClothingHeadsetZhirafa = гарнитура Zhirafa
    .desc = Связь городских служб Zhirafa.
ent-NCClothingHeadsetNews54 = гарнитура News54
    .desc = Редакция прямо в ухе.

nc-radio-news-fm-receive-only = News54 FM работает только на приём.
nc-radio-news-fm-host = News54 FM
nc-radio-news-fm-bulletin = { $headline }. { $text } С вами был { $byline }.

nc-radio-dispatcher = Диспетчер { $service }
nc-radio-dispatcher-ncpd = Диспетчер NCPD
nc-radio-dispatch-incident = Всем постам, происшествие { $id }: { $location }. { $message }
nc-radio-dispatch-wanted = Всем постам, розыск уровня { $level }: { $suspect }, последний раз замечен: { $location }. { $reason }.

nc-radio-cipher-change-verb = Сменить шифр радио
nc-radio-cipher-changed = Новый шифр радио установлен. Ключей сотрудников перешло на него: { $keys }; все остальные ключи замолчали.

nc-private-line-program-name = Частная линия
nc-private-line-hint = Задайте код и сообщите его тем, кто должен вас слышать. Все на одном коде говорят через [bold]:k[/bold], пока КПК в руке или в слоте ID.
nc-private-line-code-placeholder = Код
nc-private-line-set = Настроить
nc-private-line-off = Выкл.
nc-private-line-status-off = Частная линия выключена
nc-private-line-status-on = Линия { $code }
nc-private-line-no-pda = У вас нет КПК, настроенного на частную линию.

ent-NCPrivateLineCartridge = картридж «Частная линия»
    .desc = Программа КПК, превращающая его в рацию на частном коде.
ent-NCPoliceScanner = полицейский сканер
    .desc = Приёмник, настроенный на частоту NCPD и 911. Каждый вызов, каждый наряд — вслух.
ent-NCRadioHandheldNCPD = рация NCPD
    .desc = Портативная рация на частоте NCPD.
ent-NCRadioHandheldTraumaTeam = рация Trauma Team
    .desc = Портативная рация на частоте Trauma Team.
ent-NCRadioHandheldMilitech = рация Militech
    .desc = Портативная рация на частоте Militech.
