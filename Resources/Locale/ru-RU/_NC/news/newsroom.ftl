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
nc-news-reason-repeat = История уже сдана

ent-NCNewsroomTerminal = терминал редакции News54
    .desc = Сдавайте сюда снимки. Что пойдёт на первую полосу, решает редакция.
