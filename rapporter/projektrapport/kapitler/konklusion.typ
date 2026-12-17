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

Rapporten har undersøgt, hvilke udfordringer der er ved at skabe realtidsoverblik over persontæthed til store events, og hvordan et kontrol- og oversigtspanel kan understøtte arrangørens beslutninger, samtidig med at deltagernes positionsdata beskyttes (@indledning).

Den største udfordring er at føre positioner fra mange telefoner gennem et heterogent system og samtidig holde dem pseudonyme.
CrowdControl løser det med to servere i Java og C\#, der kun kender hinanden gennem kontrakterne i `contracts/`, og med ports & adapters inde i hver server, så hver del kan udvikles og testes for sig.
En anden udfordring er, at serverne skal være enige om, hvilke events der er aktive.
Det er løst ved, at hver ændring sendes over RabbitMQ, så et oprettet event modtager positioner inden for 30 sekunder.

I akutte situationer understøttes arrangøren af Active Event, som viser antal deltagere i eventet og i hver zone uden genindlæsning og markerer zoner på 90~% af kapaciteten og derover med farve og tekst.
Til efterfølgende planlægning gemmes antallene én gang pr. sendeinterval, og History viser antallet på et valgt tidspunkt og dagens højeste antal pr. zone.
Antal pr. zone er valgt frem for et heatmap, fordi et tal kan aflæses på et øjeblik og ikke viser enkeltpersoner.

Positionsdata beskyttes med aktivt samtykke, en stop-knap og automatisk stop ved eventets sluttid.
Positionerne sendes med et pseudonymt session-ID og gemmes aldrig, og kun anonyme antal gemmes i 24 måneder.
Mens der indsamles, er data dog pseudonyme og ikke anonyme, og mobil-appen sender videre uden for eventets område, hvilket er systemets vigtigste svaghed.

Alle 29 user stories er implementeret med én bevidst afvigelse i ID-31.
Systemet er testet med omkring 760 automatiske tests, systemtests i browseren og en belastningstest, hvor kæden klarede ca. ni gange kravet om 10.000 deltagere.

Problemformuleringen er dermed besvaret: et panel med antal pr. zone og historik kan understøtte arrangøren både akut og ved planlægning, og deltagernes data kan beskyttes ved kun at gemme antal.
Systemet er dog et redskab til crowd management og erstatter ikke personalets vurdering på stedet.