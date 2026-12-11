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

= Analyse <analyse>

Analysen beskriver det problemområde, systemet skal løse, set fra arrangørens og deltagernes side og uden at tage stilling til, hvordan systemet bygges.
Udgangspunktet er projektbeskrivelsen samt den spørgeskemaundersøgelse og de interviews, der blev gennemført ved projektets opstart og er beskrevet i procesrapporten.
Herudfra opstilles personaer, som danner grundlag for systemets aktører, krav og use cases.
Derefter gennemgås kravene som user stories og ikke-funktionelle krav, efterfulgt af use cases, aktivitetsdiagram, system-sekvensdiagram, ordliste og domænemodel.

Gennem hele rapporten bruges use casen Administrér event som gennemgående eksempel.
Den beskriver, hvordan arrangøren opretter, redigerer og sletter et event, og er dermed en forudsætning for, at deltagerne kan dele deres position, da systemet kun modtager positioner til et oprettet event.
De øvrige use cases og diagrammer findes i bilag (Bilag XXX).

== Personaer <personaer>

XXX Note: Vis de tre personaer fra undersøgelsen: arrangøren (Jonas), en deltager under 35 (Frederik) og en deltager over 35 (Mette); personaerne lægges i bilag.
Personaerne er udgangspunktet for aktørerne Arrangør og Deltager og dermed for use cases.
Arrangøren skal kunne sætte et event op uden hjælp og aflæse overblikket på få sekunder, hvilket fører direkte til Administrér event.
Deltagerne vil kun dele deres position, hvis de er anonyme, og data opbevares sikkert (26 af 54 svar i spørgeskemaet prioriterede anonymitet).
Metoden (spørgeskema og mailinterviews) står i procesrapporten; her vises kun resultatet.

== Krav <krav>

=== Funktionelle krav <funktionelle-krav>
XXX Note: De funktionelle krav er 29 user stories under syv epics (`docs/architecture/analyse/krav/user-stories.md`); vis dem i en tabel med ID, story og epic som i 2. semester.
Fremhæv epic ID-7 Administrér event med acceptkriterier, især ID-13 (opret event) og ID-23 (ændringer når ingestion-serveren inden for 30 sekunder).
=== Ikke-funktionelle krav <ikke-funktionelle-krav>
efter FURPS+ fra `non-functional-requirements.md`: vælg få, fx NFR-F4 (login), NFR-P4 (30 sekunder), NFR-R3 (genstart uden manuelle trin) og NFR-S3 (kontrakter).
SMART-vurdér to-tre krav; ID-23 er et godt eksempel, fordi 30 sekunder er målbart.
Krav markeret "(forslag)" er ikke aftalt og må ikke fremstå som opfyldte.

== Use-cases <use-cases>

XXX Note: Kort intro: syv use cases, én pr. epic, så hver use case samler en gruppe user stories.
Forklar afgrænsningen med boss-, EBP- og størrelsestesten som i 2. semester, med Administrér event som eksempel.

=== Samlet use-casediagram <use-casediagram>

XXX Note: Diagram med aktørerne Arrangør og Deltager og UC1–UC7; System er aktør i UC6 (automatisk sletning efter 24 måneder), og arrangøren er sekundær aktør i UC2 Del position.
Diagrammet ligger ikke i repoet (XXX: find eller tegn det).

=== Use-case beskrivelser <use-case-beskrivelser>

XXX Note: Alle syv i kort format i en tabel; resuméerne står i `user-stories.md`.
UC3 Administrér event i detaljeret format: forudsætning (arrangøren er logget ind), basissekvens med scenarierne opret, redigér og slet, alternative sekvenser (fejl i felterne, ugyldigt område, annullering) og postbetingelse.
Byg den på aktivitetsdiagrammet, så de to stemmer overens; resten af de detaljerede beskrivelser i bilag.

=== Sammenhæng mellem krav og use-cases <krav-og-use-cases>

XXX Note: Tabel over hvilke user stories hver use case dækker, fx UC3: ID-13, ID-23, ID-24, ID-33 og ID-35.
Pointen er, at alle 29 stories er dækket af mindst én use case.
Nævn afvigelsen fra `afvigelser-user-stories.md`: UC2 lister ID-20, som hører under UC5.

== Aktivitetsdiagrammer <aktivitetsdiagrammer>

XXX Note: Vis kun aktivitetsdiagrammet for ID-7 Administrér event; resten i bilag.
Beskriv det som i 2. semester ("Følgende er bemærkelsesværdigt"): beslutningsnoden med tre grene (opret, redigér, slet), valideringsløkkerne tilbage til input, kaldet til ID-8 Administrér Zone, noten om 30 sekunder og slutningen, der viser eventet med eller uden positionsdata.
Tjek ordlyden mod koden: positioner gemmes aldrig, så det, der slettes med eventet, er dets historik, ikke positionsdata.
ID-13 kræver også, at sluttiden ligger i fremtiden; den fejl mangler i diagrammets vagter.

== System-sekvensdiagrammer <ssd>

XXX Note: Vis SSD'et for opret og redigér event (`docs/architecture/analyse/ssd/ssd-opret-rediger-event.puml`) med fokus på opret.
Arrangøren kalder opretEvent(), tegnOmråde(punkter) og gemEvent(navn, start, slut, sendeinterval, område); systemet er én sort boks.
De alternative udfald er fejlteksterne for manglende felter, slut før start, ugyldigt område og et event med samme navn og starttid.
Noten om, at ingestion-serveren modtager positioner inden for 30 sekunder, binder SSD'et til ID-23.

== Ordliste <ordliste>

XXX Note: Systemet er udviklet med engelske navne (kode, dashboard, Jira), men rapporten er på dansk, så ordlisten oversætter som i 2. semester.
Centrale termer: Event, Zone, Area (område), Send interval (sendeinterval), Event Holder (arrangør), Event-Participant (deltager), session-ID, snapshot, ingestion- og processing-server.
Tag kun termer med, som læseren møder i rapporten.

== Domænemodel <domaenemodel>

XXX Note: Begreberne i kundens verden, ikke klasser: Arrangør, Event, Område, Zone, Deltager, Position og historik (antal deltagere pr. event og zone over tid).
Bemærkelsesværdigt: et event har præcis ét område, en zone ligger altid inden for eventets område, og positioner gemmes ikke.
Domænemodellen er udgangspunkt for EER-diagrammet i Design.
Diagrammet ligger ikke i repoet (XXX: find eller tegn det).
