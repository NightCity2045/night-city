ent-NCIDCardStandard = base CIN card
    .desc = A Corporate Identification Number card. It works as a SIN in Night City and also carries the holder's employment record and certifications.

ent-CivilIDCard = SIN card
    .desc = A State Identification Number card: name, address, records, licenses and the holder's biometrics on one chip. Without it there is no legal job, vehicle or lease.

# Biotechnica
ent-BiotechnicaIDCard = Biotechnica CIN card
    .desc = { ent-NCIDCardStandard.desc }
ent-BiotechnicaBotanistIDCard = Biotechnica botanist CIN card
    .desc = { ent-NCIDCardStandard.desc } Smells like fertilizer.
ent-BiotechnicaChiefIDCard = Biotechnica chief CIN card
    .desc = A card confirming the status and authority of the company's leadership.
ent-BiotechnicaMedTechIDCard = Biotechnica med tech CIN card
    .desc = { ent-NCIDCardStandard.desc }
ent-BiotechnicaNetrunnerIDCard = Biotechnica netrunner CIN card
    .desc = { ent-NCIDCardStandard.desc }
ent-BiotechnicaOperativeIDCard = Biotechnica operative CIN card
    .desc = { ent-NCIDCardStandard.desc }
ent-BiotechnicaOperativeLeadIDCard = Biotechnica operative lead CIN card
    .desc = { ent-NCIDCardStandard.desc } Issued to those who command a squad in the field.
ent-BiotechnicaParamedicIDCard = Biotechnica paramedic CIN card
    .desc = { ent-NCIDCardStandard.desc }
ent-BiotechnicaRiggerIDCard = Biotechnica rigger CIN card
    .desc = { ent-NCIDCardStandard.desc }
ent-BiotechnicaTechIDCard = Biotechnica tech CIN card
    .desc = { ent-NCIDCardStandard.desc }

# Militech
ent-MilitechIDCard = Militech CIN card
    .desc = { ent-NCIDCardStandard.desc }
ent-MilitechChiefIDCard = Militech chief CIN card
    .desc = A card confirming the status and authority of the company's leadership.
ent-MilitechCombatMedicIDCard = Militech combat medic CIN card
    .desc = { ent-NCIDCardStandard.desc }
ent-MilitechNetrunnerIDCard = Militech netrunner CIN card
    .desc = { ent-NCIDCardStandard.desc }
ent-MilitechOperativeIDCard = Militech operative CIN card
    .desc = { ent-NCIDCardStandard.desc } Scuffed, just like its owner.
ent-MilitechOperativeLeadIDCard = Militech operative lead CIN card
    .desc = { ent-NCIDCardStandard.desc } Issued to those who command a squad in the field.
ent-MilitechQuartermasterIDCard = Militech quartermaster CIN card
    .desc = { ent-NCIDCardStandard.desc }
ent-MilitechRiggerIDCard = Militech rigger CIN card
    .desc = { ent-NCIDCardStandard.desc }
ent-MilitechSecuritySpecialistIDCard = Militech security specialist CIN card
    .desc = { ent-NCIDCardStandard.desc }
ent-MilitechTechIDCard = Militech tech CIN card
    .desc = { ent-NCIDCardStandard.desc }

# NCPD
ent-NCPDWarrantCard = NCPD warrant card
    .desc = A senior NCPD warrant card. It proves your authority to command. Not an access card.
ent-NCPDBadgeSilver = NCPD silver badge
    .desc = A standard silver NCPD badge. Polished to a shine, but still smells like cheap precinct coffee.
ent-NCPDBadgeSilverGold = NCPD silver badge with gold trim
    .desc = A silver NCPD badge with gold lettering. A clear sign you've survived long enough to earn a desk.

ent-NCPDWarrantCardBrown = NCPD brown warrant card
    .desc = A brown NCPD warrant card. It proves your authority to investigate. Not an access card.

ent-NCPDWarrantCardPurple = NCPD purple warrant card
    .desc = A purple NCPD warrant card. It proves your authority to command. Not an access card.

ent-NCPDCadetAccesCard = NCPD cadet access card
    .desc = A card that grants access to various NCPD facilities.
ent-NCPDOfficerAccesCard = NCPD officer access card
    .desc = { ent-NCPDCadetAccesCard.desc }
ent-NCPDSergeantAccesCard = NCPD sergeant access card
    .desc = { ent-NCPDCadetAccesCard.desc }
ent-NCPDInspectorAccesCard = NCPD inspector access card
    .desc = { ent-NCPDCadetAccesCard.desc }
ent-NCPDLieutenantAccesCard = NCPD lieutenant access card
    .desc = { ent-NCPDCadetAccesCard.desc }
ent-NCPDCommanderAccesCard = NCPD precinct commander access card
    .desc = { ent-NCPDCadetAccesCard.desc }
ent-NCPDChiefAccesCard = NCPD chief access card
    .desc = { ent-NCPDCadetAccesCard.desc }

# Trauma Team
ent-TraumaTeamIDCard = Trauma Team CIN card
    .desc = { ent-NCIDCardStandard.desc }
ent-TraumaTeamChiefIDCard = Trauma Team chief CIN card
    .desc = A card confirming the status and authority of the company's leadership.
ent-TraumaTeamOperativeIDCard = Trauma Team operative CIN card
    .desc = { ent-NCIDCardStandard.desc }
ent-TraumaTeamParamedicIDCard = Trauma Team paramedic CIN card
    .desc = { ent-NCIDCardStandard.desc } The blood's already been wiped off. Mostly.

# Zhirafa
ent-ZhirafaIDCard = Zhirafa CIN card
    .desc = { ent-NCIDCardStandard.desc }
ent-ZhirafaJanitorIDCard = Zhirafa janitor CIN card
    .desc = { ent-NCIDCardStandard.desc } The only one here nobody wants to steal.
ent-ZhirafaChiefIDCard = Zhirafa chief CIN card
    .desc = A card confirming the status and authority of the company's leadership.

# Names the cards take once issued to someone.
nc-sin-card-owner-name = SIN card{ $jobSuffix }
nc-sin-card-owner-full-name = { $fullName }'s SIN card{ $jobSuffix }
nc-cin-card-owner-name = CIN card{ $jobSuffix }
nc-cin-card-owner-full-name = { $fullName }'s CIN card{ $jobSuffix }
nc-ncpd-access-card-owner-name = NCPD access card{ $jobSuffix }
nc-ncpd-access-card-owner-full-name = { $fullName }'s NCPD access card{ $jobSuffix }

# News54
ent-News54IDCard = News54 CIN card
    .desc = { ent-NCIDCardStandard.desc }
ent-NCMediaIDCard = News54 media CIN card
    .desc = { ent-NCIDCardStandard.desc }
