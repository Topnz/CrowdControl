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

#import "../../skabelon/via-rapport.typ": *

= Bilag

// Tilføj bilag med #bilag("bogstav", [beskrivelse og placering]), f.eks.
// #bilag("A", [Mødereferater (C. Scrum > C.2 Møder)])

Alle bilag refererer til den afleverede mappe ”Main Project Folder”, hvor f.eks. ”(C. Scrum & Projekt Håndtering > C.2 Scrum Møder & Tidsplaner > Sprint Retrospective)”, refererer til mappen Sprint Retrospective, der ligger i mappen C.2 Scrum Møder & Tidsplaner, som ligger i C. Scrum & Projekt Håndtering, hvor pågældende fil(er) ligger.

#bilag("A", [DISC-profiler (D. Bilag > D.2 DISC-profiler)])
#bilag("B", [Scrum Møder (C. Scrum & Projekt Håndtering > C.2 Scrum Møder og Tidsplaner)])
#bilag("C", [Scrum fremmøde tabel lavet i Excel (C. Scrum & Projekt Håndtering > C.2 Scrum Møder og Tidsplaner)])
#bilag("D", [Godkendelse af projektet af vejleder (D. Bilag > D.3 Korrespondance m. vejleder)])
#bilag("E", [C2 opstarts-diagram samt godkendelse af vejleder (D. Bilag > D.3 Korrespondance m. vejleder)])
#bilag("F", [Projekt- og casebeskrivelse (1. Projekt- & Case Beskrivelse)])
#bilag("G", [Spørgeundersøgelse samt svar (2. Analyse > 2.3 Personaer > 2.3.2 Spørgeskemaundersøgelse)])
#bilag("H", [Skriftlige interviews med Smukfest og Roskilde Festival (2. Analyse > 2.3 Personaer > 2.3.1 interviews m. festivaller)]) XXX - TOM MAPPE
#bilag("I", [Personaer: Arrangør, Deltager under 35 og Deltager 35+ (2. Analyse > 2.3 Personaer)]) XXX - TOM MAPPE
#bilag("J", [Sprinttidsplan og burnup chart (C. Scrum & Projekt Håndtering > C.2 Scrum MØder & Tidsplaner)])
#bilag("K", [Link til Balsamiq-skitser af dashboardet, samlet tavle (3. Design > 3.1 Balsamiq)])
