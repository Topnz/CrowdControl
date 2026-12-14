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

= Bilag <bilag>

// Tilføj bilag med #bilag("bogstav", [beskrivelse og placering]), f.eks.
// #bilag("A", [Mødereferater (C. Scrum > C.2 Møder)])

Alle bilag refererer til den afleverede mappe ”Main Project Folder”, hvor f.eks. ”(2. Analyse > 2.3 Personaer)” refererer til mappen 2.3 Personaer, der ligger i mappen 2. Analyse, hvor pågældende fil(er) ligger.

#bilag("A", [Projekt- og casebeskrivelse (1. Projekt- & Case Beskrivelse)])
#bilag("B", [Skriftlige interviews med Smukfest og Roskilde Festival (2. Analyse > 2.3 Personaer > 2.3.1 Interviews m. festivaller)])
#bilag("C", [Spørgeskemaundersøgelse samt svar (2. Analyse > 2.3 Personaer > 2.3.2 Spørgeundersøgelse)])
#bilag("D", [Personaer: Arrangør, Deltager under 35 og Deltager 35+ (2. Analyse > 2.3 Personaer)])
#bilag("E", [User stories med acceptkriterier (2. Analyse > 2.4 User stories)])
#bilag("F", [Use-casediagram og use-case beskrivelser (2. Analyse > 2.1 Use-cases)])
#bilag("G", [Aktivitetsdiagrammer (2. Analyse > 2.2 Aktivitetsdiagrammer)])
#bilag("H", [System-sekvensdiagrammer (2. Analyse > 2.5 System Sekvens Diagrammer)])
#bilag("I", [Domænemodel (2. Analyse > 2.6 Domæne Model)])
#bilag("J", [C1-, C2-, C3- og C4-diagrammer (3. Design > 3.3 C1-, C2-, C3- og C4-diagrammer)])
#bilag("K", [Klassediagrammer (3. Design > 3.2 Klassediagrammer)])
#bilag("L", [Kommunikationskontrakter og kommunikationsprotokoller (3. Design > 3.5 Kommunikationsprotokoller)])
#bilag("M", [EER- og GR-diagrammer (3. Design > 3.6 EER- & GR-diagrammer)])
#bilag("N", [Sekvensdiagrammer (3. Design > 3.4 Sekvensdiagrammer)])
#bilag("O", [Link til Balsamiq-skitser af dashboardet, samlet tavle (3. Design > 3.1 Balsamiq)])
#bilag("P", [Kildekode (5. Implementation > 5.1 Solution)])
#bilag("Q", [Systemtests (4. Test > 4.1 Systemtest)])
#bilag("R", [Belastningstest (4. Test > 4.3 Belastningstest)])