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

= Anbefalinger <anbefalinger>

XXX Note: Hvis systemet skulle udgives: lad deltagerne se i appen, hvor der er plads, så de selv spreder sig; diskutér risikoen for, at alle går mod den samme zone, og at appen så skal hente data.
Stop delingen i mobil-appen, når eventet er slettet eller slut (tjek eventet igen ved 422).
Hold de aktive events i hukommelsen i ingestion-serveren for at fjerne flaskehalsen fra belastningstesten.
Brug HTTPS overalt, og indfør HeatmapSnapshot v2 med eventets ID, så de kendte begrænsninger forsvinder.
