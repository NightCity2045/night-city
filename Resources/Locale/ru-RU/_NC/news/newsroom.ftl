# SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

nc-newsroom-title = Редакция News54
nc-newsroom-hint = Используйте фотографию на терминале, чтобы сдать её. Дороже всего свежие кадры истории, которую ещё никто не дал.
nc-newsroom-total = Сдано: { $count } фото на { $value } €$
nc-newsroom-empty = Пока ничего не сдано.
nc-newsroom-grade = Оценка { $grade } · { $points } очк. · { $value } €$
nc-newsroom-line = { $reason }: { $points }
nc-newsroom-nothing = В кадре нет ничего, что тянет на новость.
nc-newsroom-discard = Убрать
nc-newsroom-blank = Пустой снимок редакции не нужен.
nc-newsroom-already-filed = Этот кадр уже у редакции.
nc-newsroom-filed = Сдано: оценка { $grade }, стоит { $value } €$.

nc-news-reason-corpse = { $count ->
    [one] Труп
    *[other] Трупы ({ $count })
}
nc-news-reason-corpse-old = { $count ->
    [one] Труп, уже не новость
    *[other] Трупы, уже не новость ({ $count })
}
nc-news-reason-downed = { $count ->
    [one] Человек без сознания
    *[other] Люди без сознания ({ $count })
}
nc-news-reason-downed-old = { $count ->
    [one] Человек без сознания, уже не новость
    *[other] Люди без сознания, уже не новость ({ $count })
}
nc-news-reason-action = Момент схватки ({ $count })
nc-news-reason-police = { $count ->
    [one] Полиция
    *[other] Полиция ({ $count })
}
nc-news-reason-trauma = Trauma Team ({ $count })
nc-news-reason-fire = Огонь ({ $count })
nc-news-reason-boss = { $count ->
    [one] Известное лицо
    *[other] Известные лица ({ $count })
}
nc-news-reason-wanted = В розыске ({ $count })
nc-news-reason-gang = Бандиты ({ $count })
nc-news-reason-gang-crowd = Банда в сборе
nc-news-reason-framing = Главный объект в центре кадра
nc-news-reason-crowd = Насыщенный кадр ({ $count } объектов)
nc-news-reason-stale = Несвежий кадр ({ $count } мин)
nc-news-reason-repeat = Уже сдано раньше (объектов: { $count })

ent-NCNewsroomTerminal = терминал редакции News54
    .desc = Сдавайте сюда снимки. Что пойдёт на первую полосу, решает редакция.

nc-newsroom-staff-only = Сдавать снимки и публиковать здесь могут только сотрудники News54.
nc-newsroom-headline-placeholder = Заголовок
nc-newsroom-text-placeholder = Текст новости…
nc-newsroom-publish = Опубликовать
nc-newsroom-include = В номер
nc-newsroom-selection = Снимки: { $count } / { $maximum } · { $value } €$
nc-newsroom-cooldown = Следующую новость можно выпустить через { $seconds } с.
nc-newsroom-no-headline = У новости должен быть заголовок.
nc-newsroom-published = Опубликовано. Ваш гонорар: { $royalty } €$.

nc-news-byline-staff = редакция News54
nc-news-bulletin = [font size=14][bold][color=#E0403A]NEWS54[/color] · { $headline }[/bold][/font]
    { $lead }
    { $links }
    — [italic]{ $byline }, News54[/italic]
nc-news-link-photo = Фото { $number }
nc-news-link-read = Читать
nc-news-article-title = News54
nc-news-article-byline = Автор: { $byline }, News54
nc-news-discord-author = News54 · { $byline }
nc-news-discord-footer = { $server } · раунд { $round } · { $time }
