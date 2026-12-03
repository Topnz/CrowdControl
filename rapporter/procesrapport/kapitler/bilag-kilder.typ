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

= Bilag & Kilder

#lorem(10)

== Bilag

// Tilføj bilag med #bilag("bogstav", [beskrivelse og placering]), f.eks.
// #bilag("A", [Mødereferater (C. Scrum > C.2 Møder)])

#lorem(10)

== Kilder

// Kilderne hentes fra kilder.bib. Kun de kilder, I henviser til
// med @nøgle i teksten, kommer med. Vil I have alle med, så
// tilføj  full: true  i parentesen.
#bibliography("../kilder.bib")
