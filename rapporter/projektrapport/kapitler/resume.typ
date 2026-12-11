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

= Resumé <resume>

XXX Note: Skrives til sidst, på ca. en halv side som i 2. semester.
Hvad systemet er (live antal deltagere pr. event og zone til store events), og hvordan det er bygget: fem containere i Java, C\# og JavaScript, der taler sammen over REST, AMQP og SignalR.
Metode: Unified Process og Scrum; analyse, design, implementering og test følger use-casen Administrér event som gennemgående eksempel.
Resultat: alle 29 user stories er implementeret, og hvad testene og belastningstesten viser.
Konklusionen på problemformuleringen i én eller to sætninger.
