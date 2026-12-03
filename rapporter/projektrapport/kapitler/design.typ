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

= Design

#lorem(10)

== Klassediagrammer

#lorem(10)

=== Model

#lorem(10)

=== GUI (View + ViewModel)

#lorem(10)

=== Database / persistens

#lorem(10)

=== Netværksklasser

#lorem(10)

== Klient/Server (sockets & protokoldiagrammer)

#lorem(10)

== Database (EER-diagram, GR-diagram)

#lorem(10)

== GUI-design

#lorem(10)

== Designprincipper (GRASP, SOLID)

#lorem(10)

== Designmønstre (MVVM, Observer, etc.)

#lorem(10)

== Sekvensdiagrammer

#lorem(10)
