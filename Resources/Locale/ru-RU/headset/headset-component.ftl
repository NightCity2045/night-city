# Chat window radio wrap (prefix and postfix)
# NC: the same arguments the code passes (no language label); the quotes come from the chat manager
chat-radio-message-wrap = [color={$color}]{$channel} [bold]{$name}[/bold] {$verb}, [font={$fontType} size={$fontSize}]{ chat-manager-speech-double-quote-begin }{$message}{ chat-manager-speech-double-quote-end }[/font][/color]
chat-radio-message-wrap-bold = [color={$color}]{$channel} [bold]{$name}[/bold] {$verb}, [font={$fontType} size={$fontSize}][bold]{ chat-manager-speech-double-quote-begin }{$message}{ chat-manager-speech-double-quote-end }[/bold][/font][/color]
# NC: the channel arrives already localized, so it is shown as is
examine-headset-default-channel =
    Канал, использующийся этой гарнитурой по умолчанию - [color={ $color }]{ $channel }[/color].
# NC: the common channel is the city frequency, CentCom is City Hall
chat-radio-common = Городская частота
chat-radio-centcom = Администрация города
chat-radio-command = Командование
chat-radio-engineering = Инженерный
chat-radio-medical = Медицинский
chat-radio-science = Научный
chat-radio-security = Безопасность
chat-radio-service = Сервисный
chat-radio-supply = Снабжение
chat-radio-syndicate = Синдикат
chat-radio-freelance = Наемный
# not headset but whatever
chat-radio-handheld = Портативный
chat-radio-binary = Бинарный
