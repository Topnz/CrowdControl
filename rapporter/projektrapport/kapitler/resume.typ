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

= Resumé <resume>

Store events samler mange mennesker på et lille område, og ulykker i menneskemængder viser, at arrangøren har brug for at vide, hvor mange der er hvor.
Rapporten undersøger, hvordan et kontrol- og oversigtspanel kan give det overblik og understøtte arrangørens beslutninger både i akutte situationer og ved efterfølgende planlægning, samtidig med at deltagernes positionsdata beskyttes.

Svaret er CrowdControl, et distribueret system, hvor deltagerne giver aktivt samtykke og deler deres position fra en mobil-webapp, og hvor arrangøren opretter events og zoner og følger antal deltagere i eventet og i hver zone i et dashboard, både live og bagefter som historik.
Systemet består af fem containere i Java, C\# og JavaScript, der kommunikerer over REST, AMQP gennem RabbitMQ og SignalR, og af to databaser, som ejes af hver sin server.
Positionerne sendes med et tilfældigt session-ID og gemmes aldrig, og kun antal deltagere pr. event og zone gemmes i 24 måneder.

Projektet er gennemført med Unified Process og Scrum.
Kravene bygger på interviews med Smukfest og Roskilde Festival og en spørgeskemaundersøgelse, og use-casen Administrér event følges som gennemgående eksempel fra analyse over design og implementering til test.
Kommunikationen mellem containerne er beskrevet i kontrakter, før koden blev skrevet, og hver server er bygget som ports & adapters, så delene kunne udvikles og testes hver for sig.

Alle 29 user stories er implementeret med én bevidst afvigelse.
Systemet er testet med omkring 760 automatiske tests og systemtests, og en belastningstest viste, at kæden klarer ca. ni gange kravet om 10.000 deltagere.
Konklusionen er, at et panel med antal pr. zone og historik kan understøtte arrangørens beslutninger både akut og ved planlægning, mens deltagernes data beskyttes ved kun at gemme anonyme antal.
Systemet er dog et redskab til crowd management, som ikke erstatter vagternes vurdering på stedet.
Den vigtigste svaghed er, at mobil-appen bliver ved med at sende uden for eventets område, og rapporten anbefaler bl.a., at appen stopper delingen, når positionerne afvises, og at alle forbindelser kører over HTTPS.