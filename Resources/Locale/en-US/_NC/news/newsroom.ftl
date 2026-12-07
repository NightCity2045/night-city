# SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

nc-newsroom-title = News54 newsroom
nc-newsroom-hint = Use a photograph on the terminal to file it. Fresh shots of a story nobody has run pay best.
nc-newsroom-total = Filed: { $count } photographs, worth { $value } €$
nc-newsroom-empty = Nothing filed yet.
nc-newsroom-grade = Grade { $grade } · { $points } pts · { $value } €$
nc-newsroom-line = { $reason }: { $points }
nc-newsroom-nothing = Nothing worth a story in the frame.
nc-newsroom-discard = Discard
nc-newsroom-blank = The desk can't use a blank print.
nc-newsroom-already-filed = That shot is already on the desk.
nc-newsroom-filed = Filed: grade { $grade }, worth { $value } €$.

nc-news-reason-corpse = { $count ->
    [one] A body
    *[other] Bodies ({ $count })
}
nc-news-reason-corpse-old = { $count ->
    [one] A body, old news
    *[other] Bodies, old news ({ $count })
}
nc-news-reason-downed = { $count ->
    [one] A person down
    *[other] People down ({ $count })
}
nc-news-reason-downed-old = { $count ->
    [one] A person down, old news
    *[other] People down, old news ({ $count })
}
nc-news-reason-action = Caught in the act ({ $count })
nc-news-reason-police = { $count ->
    [one] Police
    *[other] Police ({ $count })
}
nc-news-reason-trauma = Trauma Team ({ $count })
nc-news-reason-fire = Fire ({ $count })
nc-news-reason-boss = { $count ->
    [one] A notorious face
    *[other] Notorious faces ({ $count })
}
nc-news-reason-wanted = Wanted ({ $count })
nc-news-reason-gang = Gangers ({ $count })
nc-news-reason-gang-crowd = A gang in force
nc-news-reason-framing = Main subject well framed
nc-news-reason-crowd = Busy frame ({ $count } subjects)
nc-news-reason-stale = Stale shot ({ $count } min old)
nc-news-reason-repeat = Story already filed
