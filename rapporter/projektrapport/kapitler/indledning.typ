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

Store events som festivaler og koncerter samler mange mennesker på  mindre områder, og bliver menneskemængden for tæt, kan det koste liv.
Den 30. juni 2000 omkom ni mennesker under en koncert på Roskilde Festivals Orange Scene, fordi presset blandt publikum blev så stort, at flere blev mast eller ikke kunne få luft @dr2020.
Festivalerne arbejder derfor forebyggende med trængsel, fordi tusindvis af mennesker ikke kan flyttes, når trængslen først er opstået (Bilag B).
Det kræver, at arrangøren ved, hvor mange der er hvor, mens eventet foregår.

Deltagernes telefoner kan give det overblik, men en position er en personoplysning, og behandlingen skal derfor overholde GDPR @gdpr2016.
Projektet tager udgangspunkt i følgende problemformulering fra projektbeskrivelsen (Bilag A):

#quote(block: true)[
  _Hvilke udfordringer er der forbundet med at skabe realtidsoverblik over persontæthed til store events, og hvordan kan et kontrol- og oversigtspanel understøtte arrangørens beslutninger både i akutte situationer og ved efterfølgende optimering af pladsen, samtidig med at der stilles krav til beskyttelse af deltagernes positionsdata?_
]

Svaret er CrowdControl, et distribueret system, hvor deltagerne frivilligt deler deres position fra en mobil webapp, og hvor arrangøren i et dashboard ser antal deltagere i eventet og i hver zone, både mens eventet foregår, og bagefter som historik.
Positionerne modtages og kontrolleres af en server i Java og tælles af en server i C\#, og de to servere kommunikerer gennem RabbitMQ.

Rapporten følger systemet fra krav til test: kravene i @analyse, arkitektur og design i @design, udvalgte dele af koden i @implementering og testen i @test, og til sidst diskussionen, konklusionen og anbefalingerne i @diskussion, @konklusion og @anbefalinger.
Use-casen Administrér event går igen i hvert kapitel, så læseren møder den samme funktion fra krav til test, og Send Position bruges som eksempel på den del af systemet, der kører live.
Projektets arbejdsproces er beskrevet i procesrapporten, og bilagene er listet i @bilag.