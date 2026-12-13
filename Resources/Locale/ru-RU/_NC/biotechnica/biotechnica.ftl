# SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

nc-bio-selected = Выбрано: { $process }.
nc-bio-examine-running = Работает: [color=#58e6d9]{ $process }[/color], готово на { $percent }%.
nc-bio-examine-idle = Простаивает. Для «[color=#58e6d9]{ $process }[/color]» нужно: { $inputs }.
nc-bio-examine-input = { $amount } ед. { $reagent }
nc-bio-examine-pick = Простаивает. Выберите, что выращивать, в меню машины.

nc-bio-process-ferment-wash = Сбраживать сусло
nc-bio-process-distill-chooh2 = Перегонять CHOOH2
nc-bio-process-grow-protein = Растить биомассу SCOP
nc-bio-process-pack-kibble = Фасовать кибл
nc-bio-process-press-scop = Прессовать брикеты SCOP
nc-bio-process-grow-heart = Вырастить сердце
nc-bio-process-grow-lungs = Вырастить лёгкие
nc-bio-process-grow-liver = Вырастить печень
nc-bio-process-grow-kidneys = Вырастить почки
nc-bio-process-grow-stomach = Вырастить желудок
nc-bio-process-grow-eyes = Вырастить глаза

reagent-name-nc-starch-mash = крахмальное сусло
reagent-desc-nc-starch-mash = Молотая топливная пшеница, готовая к брожению.
reagent-name-nc-fermented-wash = брага
reagent-desc-nc-fermented-wash = Сусло, которое переработали дрожжи. Из него перегоняют CHOOH2.
reagent-name-nc-scop-culture = культура SCOP
reagent-desc-nc-scop-culture = Закваска модифицированного штамма, из которого Biotechnica растит белок.
reagent-name-nc-protein-biomass = белковая биомасса
reagent-desc-nc-protein-biomass = Серая, тёплая и питательная. Из неё делают дешёвую еду города.
reagent-name-nc-cell-culture = клеточная культура
reagent-desc-nc-cell-culture = Универсальные донорские клетки, из которых биореактор выращивает орган.

seeds-nc-fuel-wheat-name = топливная пшеница
seeds-nc-fuel-wheat-display-name = стебли топливной пшеницы
seeds-nc-gm-wheat-name = пшеница Biotechnica
seeds-nc-gm-wheat-display-name = стебли пшеницы Biotechnica
seeds-nc-gm-tomato-name = томат Biotechnica
seeds-nc-gm-tomato-display-name = куст томата Biotechnica
seeds-nc-gm-potato-name = картофель Biotechnica
seeds-nc-gm-potato-display-name = куст картофеля Biotechnica
seeds-nc-gm-soybeans-name = соя Biotechnica
seeds-nc-gm-soybeans-display-name = куст сои Biotechnica

ent-NCBioFermenter = ферментёр
    .desc = Сбраживает крахмальное сусло из топливной пшеницы в брагу. Залейте сусло и дайте питание.
ent-NCBioStill = дистиллятор CHOOH2
    .desc = Перегоняет брагу в CHOOH2 и с каждой партии наполняет канистру.
ent-NCBioProteinVat = белковый чан
    .desc = Растит биомассу SCOP из культуры на питательной среде.
ent-NCBioFoodProcessor = пищевой процессор
    .desc = Фасует белковую биомассу в кибл или прессует её в брикеты SCOP.
ent-NCBioOrganBioreactor = биореактор органов
    .desc = Выращивает донорский орган из клеточной культуры, питательной среды и фактора роста. Выбрать орган может только знающий фармакологию.
ent-NCScopCultureVial = флакон культуры SCOP
    .desc = Закваска для белкового чана.
ent-NCCellCultureVial = флакон клеточной культуры
    .desc = Донорские клетки для биореактора органов.
ent-NCFoodKibble = кибл
    .desc = Брикет прессованной белковой биомассы. Дёшево, сытно, безвкусно.
ent-NCFoodScopBar = брикет SCOP
    .desc = Одноклеточный белок, спрессованный во что-то почти похожее на мясо.
ent-NCOrganHumanHeartVat = выращенное сердце
    .desc = Донорское сердце Biotechnica, выращенное в биореакторе.
ent-NCOrganHumanLungsVat = выращенные лёгкие
    .desc = Донорские лёгкие Biotechnica, выращенные в биореакторе.
ent-NCOrganHumanLiverVat = выращенная печень
    .desc = Донорская печень Biotechnica, выращенная в биореакторе.
ent-NCOrganHumanKidneysVat = выращенные почки
    .desc = Донорские почки Biotechnica, выращенные в биореакторе.
ent-NCOrganHumanStomachVat = выращенный желудок
    .desc = Донорский желудок Biotechnica, выращенный в биореакторе.
ent-NCOrganHumanEyesVat = выращенные глаза
    .desc = Донорские глаза Biotechnica, выращенные в биореакторе.
ent-NCSeedsFuelWheat = пакет семян топливной пшеницы
    .desc = Лицензионная пшеница Biotechnica для CHOOH2. Урожай не даёт семян: в следующий раз покупайте снова.
ent-NCSeedsGMWheat = пакет семян пшеницы Biotechnica
    .desc = Лицензионная урожайная пшеница. Урожай не даёт семян.
ent-NCSeedsGMTomato = пакет семян томата Biotechnica
    .desc = Лицензионный урожайный томат. Урожай не даёт семян.
ent-NCSeedsGMPotato = пакет семян картофеля Biotechnica
    .desc = Лицензионный урожайный картофель. Урожай не даёт семян.
ent-NCSeedsGMSoybeans = пакет семян сои Biotechnica
    .desc = Лицензионная урожайная соя. Урожай не даёт семян.
ent-NCFuelWheatBushel = сноп топливной пшеницы
    .desc = Выведена ради крахмала, а не ради хлеба. Перемелите её в сусло.
ent-NCShopBiotechnicaSeedsVendomat = вендомат семян Biotechnica
    .desc = Лицензионные семена для городских садоводов. Каждая покупка уходит Biotechnica.
