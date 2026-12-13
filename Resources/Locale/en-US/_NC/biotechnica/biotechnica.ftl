# SPDX-License-Identifier: PolyForm-Noncommercial-1.0.0

nc-bio-selected = Set to: { $process }.
nc-bio-examine-running = Working: [color=#58e6d9]{ $process }[/color], { $percent }% done.
nc-bio-examine-idle = Idle. For [color=#58e6d9]{ $process }[/color] it needs: { $inputs }.
nc-bio-examine-input = { $amount }u { $reagent }
nc-bio-examine-pick = Idle. Pick what to grow from the machine's menu.

nc-bio-process-ferment-wash = Ferment the mash
nc-bio-process-distill-chooh2 = Distil CHOOH2
nc-bio-process-grow-protein = Grow SCOP biomass
nc-bio-process-pack-kibble = Pack kibble
nc-bio-process-press-scop = Press SCOP bars
nc-bio-process-grow-heart = Grow a heart
nc-bio-process-grow-lungs = Grow lungs
nc-bio-process-grow-liver = Grow a liver
nc-bio-process-grow-kidneys = Grow kidneys
nc-bio-process-grow-stomach = Grow a stomach
nc-bio-process-grow-eyes = Grow eyes

reagent-name-nc-starch-mash = starch mash
reagent-desc-nc-starch-mash = Ground fuel wheat, ready for the fermenter.
reagent-name-nc-fermented-wash = fermented wash
reagent-desc-nc-fermented-wash = Mash the yeast has worked through. The still turns it into CHOOH2.
reagent-name-nc-scop-culture = SCOP culture
reagent-desc-nc-scop-culture = A starter of the engineered strain Biotechnica grows its protein from.
reagent-name-nc-protein-biomass = protein biomass
reagent-desc-nc-protein-biomass = Grey, warm and nourishing. What the city's cheap food is made of.
reagent-name-nc-cell-culture = cell culture
reagent-desc-nc-cell-culture = Universal donor cells that the bioreactor grows into an organ.

seeds-nc-fuel-wheat-name = fuel wheat
seeds-nc-fuel-wheat-display-name = fuel wheat stalks
seeds-nc-gm-wheat-name = Biotechnica wheat
seeds-nc-gm-wheat-display-name = Biotechnica wheat stalks
seeds-nc-gm-tomato-name = Biotechnica tomato
seeds-nc-gm-tomato-display-name = Biotechnica tomato plant
seeds-nc-gm-potato-name = Biotechnica potato
seeds-nc-gm-potato-display-name = Biotechnica potato plant
seeds-nc-gm-soybeans-name = Biotechnica soybeans
seeds-nc-gm-soybeans-display-name = Biotechnica soybean plant

ent-NCBioFermenter = fermenter
    .desc = Turns starch mash from fuel wheat into wash. Pour the mash in and keep it powered.
ent-NCBioStill = CHOOH2 still
    .desc = Distils fermented wash into CHOOH2 and fills a canister for every batch.
ent-NCBioProteinVat = protein vat
    .desc = Grows SCOP biomass from a culture on nutrient.
ent-NCBioFoodProcessor = food processor
    .desc = Packs protein biomass as kibble or presses it into SCOP bars.
ent-NCBioOrganBioreactor = organ bioreactor
    .desc = Grows a donor organ from cell culture, nutrient and growth factor. Choosing what to grow takes pharmacology.
ent-NCScopCultureVial = SCOP culture vial
    .desc = A starter culture for the protein vat.
ent-NCCellCultureVial = cell culture vial
    .desc = Donor cells for the organ bioreactor.
ent-NCFoodKibble = kibble
    .desc = A brick of pressed protein biomass. Cheap, filling, tasteless.
ent-NCFoodScopBar = SCOP bar
    .desc = Single-cell protein pressed into something that almost passes for meat.
ent-NCOrganHumanHeartVat = vat-grown heart
    .desc = A Biotechnica donor heart, grown in a bioreactor.
ent-NCOrganHumanLungsVat = vat-grown lungs
    .desc = Biotechnica donor lungs, grown in a bioreactor.
ent-NCOrganHumanLiverVat = vat-grown liver
    .desc = A Biotechnica donor liver, grown in a bioreactor.
ent-NCOrganHumanKidneysVat = vat-grown kidneys
    .desc = Biotechnica donor kidneys, grown in a bioreactor.
ent-NCOrganHumanStomachVat = vat-grown stomach
    .desc = A Biotechnica donor stomach, grown in a bioreactor.
ent-NCOrganHumanEyesVat = vat-grown eyes
    .desc = Biotechnica donor eyes, grown in a bioreactor.
ent-NCSeedsFuelWheat = packet of fuel wheat seeds
    .desc = Biotechnica's licensed wheat for CHOOH2. The crop gives no seed: next season, buy again.
ent-NCSeedsGMWheat = packet of Biotechnica wheat seeds
    .desc = A licensed high-yield wheat. The crop gives no seed.
ent-NCSeedsGMTomato = packet of Biotechnica tomato seeds
    .desc = A licensed high-yield tomato. The crop gives no seed.
ent-NCSeedsGMPotato = packet of Biotechnica potato seeds
    .desc = A licensed high-yield potato. The crop gives no seed.
ent-NCSeedsGMSoybeans = packet of Biotechnica soybean seeds
    .desc = A licensed high-yield soybean. The crop gives no seed.
ent-NCFuelWheatBushel = fuel wheat bushel
    .desc = Engineered for starch, not for bread. Grind it into mash.
ent-NCShopBiotechnicaSeedsVendomat = Biotechnica seed vendomat
    .desc = Licensed seeds for the city's growers. Every purchase goes to Biotechnica.
