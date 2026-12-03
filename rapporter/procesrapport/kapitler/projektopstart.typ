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

= Projektopstart

#lorem(10)

== Casen

XXX Note: Beskriv vores motivation bag idéen: hvorfor et live heatmap over, hvor deltagerne er til et event (fx en festival), og hvorfor casen gav os en bred faglighed at arbejde med.
Eksempler på bredden: to sprog (Java og C\#), en kø (RabbitMQ), realtid (SignalR), kort (Leaflet), to databaser, en mobil-webapp og et dashboard.
Systemets dele og aktører står i `CLAUDE.md` (afsnit 1) og i C1- og C2-diagrammerne i `docs/architecture/design/`.

== Projektbeskrivelse

#lorem(10)

== Teori & etik

#lorem(10)

=== Teori

XXX Note: Forklar Triple P-modellen med kilde (tilføj den i `kilder.bib`), og brug den på CrowdControl.
Brug modellens egne begreber, som de står i kilden, og vis konkret, hvordan de passer på vores system og de mennesker, det berører (arrangører og deltagere).

=== Etik

XXX Note: Brug de fire videnskabsetiske principper til at diskutere, hvordan folk har det med, at vi samler deres positionsdata ind.
Det er den røde tråd frem til vores undersøgelser: spørgsmålene om data og samtykke i interviews og spørgeskema (næste afsnit) bør udspringe herfra.
Kobl det til GDPR: positioner er persondata, så beskriv grundlaget for behandlingen (aktivt samtykke) og dataminimering.
Vis, hvordan systemet allerede følger op på det (privacy by design): aktivt samtykke før deling (ID-14), information om indsamlede data og opbevaringstid før samtykke (ID-15), stop-knap (ID-18), automatisk stop når eventet slutter (ID-21), et tilfældigt session-ID der aldrig gemmes, rå positioner gemmes aldrig (kun antal deltagere pr. event og zone), og alt slettes automatisk efter 24 måneder (ID-39).
Stories og acceptkriterier står under epic ID-5 i `docs/architecture/analyse/krav/user-stories.md`.

== Undersøgende forarbejde

XXX Note: Beskriv, hvordan vi skabte personaerne: interviewstrategien (hvem vi interviewede, hvorfor og med hvilke spørgsmål), selve interviewene og spørgeskemaundersøgelsen (dataindsamlingen), og hvad resultaterne betød for systemet.
Personaerne bør pege frem mod de to aktører i vores user stories, Arrangør og Deltager (`docs/architecture/analyse/krav/user-stories.md`).
Læg interviewguide, spørgeskema og resultater som bilag.

== Samlet refleksion

#lorem(10)
