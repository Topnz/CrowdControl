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

XXX Note: Bilag som i 2. semester, med sti til mappen i afleveringen: projektbeskrivelse, user stories og use cases, personaer, aktivitetsdiagrammer, SSD'er, C4- og klassediagrammer, sekvensdiagrammer, kommunikationsprotokoller, EER og GR, systemtests og belastningstest.
Brug `#bilag("A", [...])`, og henvis til dem fra teksten som (Bilag A).
