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

= Indledning <indledning>

XXX Note: Start med problemfeltet: store events samler mange mennesker på et lille område, og ulykker i menneskemængder viser, hvad det koster, når arrangøren mangler overblik.
Positionsdata er persondata, så løsningen skal også beskytte deltagerne (GDPR).
Citér problemformuleringen fra projektbeskrivelsen (Bilag XXX) som blokcitat, som i 2. semester.
Præsentér CrowdControl kort, og giv en læsevejledning: rapporten følger use-casen Administrér event fra krav til test, så læseren møder den samme funktion i hvert kapitel.
