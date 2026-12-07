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

#bilag("A", [DISC-profiler (mappe > undermappe > XXX)])
#bilag("B", [Scrum Møder (mappe > undermappe > XXX)])
#bilag("C", [Udarbejdelse af fremmødetabel > XXX])
#bilag("D", [Mail fra Jan der godkender vores projekt XXX])
#bilag("E", [C2 Diagram Jan skulle godkende i opstartsfasen via mail XXX])
#bilag("F", [Projekt- og casebeskrivelse (mappe > undermappe > XXX)])
#bilag("G", [Spørgeskemaundersøgelse, resultater (mappe > undermappe > XXX)])
#bilag("H", [Skriftlige interviews med Smukfest og Roskilde Festival (mappe > undermappe > XXX)])
#bilag("I", [Personaer: Arrangør, Deltager under 35 og Deltager 35+ (mappe > undermappe > XXX)])
#bilag("J", [Sprinttidsplan og burnup chart (mappe > undermappe > XXX)])
#bilag("K", [Balsamiq-skitser af dashboardet, samlet tavle (mappe > undermappe > XXX)])
