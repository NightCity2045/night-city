# SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

nc-identity-stranger = { $gender } { $age }
nc-identity-voice = { $voice } { $age }
nc-identity-voice-masculine = мужской голос
nc-identity-voice-feminine = женский голос
nc-identity-voice-person = голос
nc-identity-numbered = { $name } ({ $number })

nc-identity-introduce-verb = Представиться
nc-identity-introduce-all-verb = Представиться всем рядом
nc-identity-introduce-title = Представиться
nc-identity-introduce-dialog-title = Представиться (настоящее имя: { $name })
nc-identity-introduce-prompt = Имя:
nc-identity-introduce-invalid = Имя должно быть длиной от 1 до { $max } символов.
nc-identity-introduce-nobody = Рядом нет никого, кто расслышал бы ваше имя.
nc-identity-introduced = Вы представились как { $name }.
nc-identity-introduced-to-you = { CAPITALIZE($who) } представляется: { $name }.
nc-identity-renamed-to-you = Человек, которого вы знаете как { $old }, теперь называет себя { $name }. Осмотрите его, чтобы запомнить новое имя.
nc-identity-accept-verb = Запомнить как { $name }
nc-identity-accepted = Теперь вы знаете этого человека как { $name }.
nc-identity-examine-pending = [color=#B0B0B0]Представлялся вам как [bold]{ $name }[/bold].[/color]

nc-id-scanner-target = Кто-то сканирует вашу карту и глаза.
nc-id-scanner-header = [bold]База идентификации NorCal[/bold]
nc-id-scanner-card = Карта: { $card } — [bold]{ $name }[/bold]
nc-id-scanner-card-blank = имя не вписано
nc-id-scanner-card-no-record = [color=#E3A59F]Номер карты в базе не значится.[/color]
nc-id-scanner-no-card = [color=#B0B0B0]Удостоверения личности при себе нет.[/color]
nc-id-scanner-no-biometrics = [color=#E3A59F]Биометрию снять не удалось: глаза и руки закрыты.[/color]
nc-id-scanner-retina = Сетчатка по базе: [bold]{ $name }[/bold]
nc-id-scanner-fingerprints = Отпечатки по базе: [bold]{ $name }[/bold]
nc-id-scanner-match = [color=#8FD18F]Карта принадлежит владельцу.[/color]
nc-id-scanner-mismatch = [color=#E3A59F]Карта не принадлежит владельцу.[/color]
nc-id-scanner-face = Код лица: [bold]{ $code }[/bold]
nc-forged-id-title = Поддельная карта SIN
nc-forged-id-prompt = Имя, которое впишете в карту (только один раз):
nc-forged-id-named = Теперь на карте значится: { $name }.
nc-forged-id-blank = [color=#B0B0B0]Поле имени пустое.[/color]
nc-forensic-lookup-face = Лицо принадлежит: {$name}.
ent-NCIdScanner = ID-сканер
    .desc = Читает карты SIN и CIN и сверяет их с сетчаткой или отпечатками владельца по базе идентификации NorCal. Заодно снимает код лица, который NCPD может пробить по базе.
ent-NCForgedSINCard = карта SIN
    .suffix = Поддельная
    .desc = Карта государственного идентификационного номера. Эта пустая: тот, кто её держит, может один раз вписать любое имя.
