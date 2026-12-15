// ============================================================
//  SÅDAN VIRKER TYPST (kort)
//  Overskrifter:  = Kapitel   == Afsnit   === Underafsnit
//  Nyt afsnit:    en tom linje.  *fed*  _kursiv_  `kode`
//  Note til gruppen: skriv XXX i teksten (vises gult).
//
//  Henvis til en overskrift: sæt et label efter den og skriv @label
//    == Metoder <metoder>
//    Som beskrevet i @metoder ...      -> "afsnit 4.2"
//
//  Billede med billedtekst (læg filen i ../billeder/):
//    #figure(
//      image("../billeder/navn.svg"),
//      caption: [Tekst under billedet.],
//    ) <fig:navn>
//    Se @fig:navn ...                  -> "Figur 3.1"
//
//  Kilde: tilføj den i ../kilder.bib og skriv @nøgle
//    ... ifølge @larman2004            -> "(Larman, 2004)"
//
//  Labels skal være unikke i rapporten og skrives uden æ/ø/å.
//  Flere eksempler (tabel, kode) står i rapporter/README.md.
// ============================================================

= Konklusion <konklusion>

Dette kapitel samler op på de centrale erfaringer fra projektperioden, og kapitlet efter omsætter dem til konkrete anbefalinger (@anbefalinger).

Gennem projektet har vi som gruppe opnået et betydeligt læringsudbytte, både fagligt og procesmæssigt.
Et distribueret system med flere selvstændige dele, to programmeringssprog, flere netværksprotokoller og hver sin database har været markant mere komplekst end sidste semesters klient-/serversystem, og det har stillet større krav til vores evne til at planlægge, fordele arbejdet og bevare overblikket over et samlet system.
Vi vurderer, at vi har mødt den udfordring på en måde, vi er stolte af.

Gruppen har fungeret som et velfungerende team gennem hele projektperioden (@gruppearbejde).
Tre af os har bygget videre på en arbejdsform fra de tidligere semestre, og sammen med et nyt medlem har vi skabt en fælles måde at arbejde på, hvor alle har mødt op, taget ansvar og haft ejerskab over både opgaven og samarbejdet.
Vores uenigheder er blevet på konflikttrappens laveste trin, fordi vi har diskuteret sagen og ikke personen.

Projektopstarten gav os en case med både en personlig forankring og en faglig bredde, og det undersøgende forarbejde med interviews med to af landets største festivaler og over 50 svar fra deltagere har givet systemet et grundlag i virkelige behov (@projektopstart).
Samtidig har teori og etik betydet, at deltagernes data og tillid har været et krav til systemet fra begyndelsen.

Procesmæssigt har kombinationen af Unified Process og Scrum igen vist sig at være en stærk ramme (@projektudfoerelse).
Den faste Scrum-rytme har båret fremdriften gennem to vidt forskellige faser, og fælles kontrakter mellem systemets dele har gjort det muligt at udvikle dem parallelt, da vi gik på fuld tid.
Til forskel fra sidste semester har vi arbejdet mere iterativt, hvor analyse, design og test fulgte med gennem hele udviklingen, og vi har lært at bruge versionsstyring, automatisk test og kunstig intelligens som en del af arbejdsgangen.

Ser vi selvkritisk på processen, er der dog et mønster, der går igen gennem hele rapporten: vi har flere gange søgt bekræftelse frem for at blive udfordret.
Vi valgte casen uden at sammenligne den med andre idéer, og vores risikovurdering dækkede processen, men ikke de tekniske risici (@projektopstart).
Ingen user stories blev afvist i et review, da det ikke kom med til et review, fordi vores Product Owner både udviklede og godkendte dem (@scrum), og gennemgangen af hinandens kode foregik oftest mundtligt uden et spor, der kunne dokumentere den (@git-github).
Vejledningen brugte vi mere til at få bekræftet, at vi var på rette spor, end til at få et andet perspektiv på vores valg (@vejledning).

Samlet set har projektet bekræftet, at de arbejdsformer, vi har opbygget gennem tre semestre, udgør et solidt fundament for samarbejde, struktur og fremdrift.
Den vigtigste erkendelse fra dette semester er, at et velfungerende team ikke kun skal være godt til at arbejde sammen, men også til at udfordre sig selv, og at den uafhængige kontrol, som tilliden gør let at springe over, er nødvendig netop fordi tilliden er stor.
