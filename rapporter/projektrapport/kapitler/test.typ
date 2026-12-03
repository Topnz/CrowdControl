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

= Test

#lorem(10)

== Teststrategi

XXX Note: Vær ærlig om, at AI (Claude Code) er brugt til at skrive tests, og beskriv, hvordan vi har kontrolleret dem: at de bygger på acceptkriterierne i user stories, at vi har gennemgået dem, og at vi har tjekket i hånden mod docker.
Testtyperne i projektet: unit-tests af domæne og application, integrationstests af Api'et over HTTP (`WebApplicationFactory`), kontrakttests på begge sider mod `contracts/`, Testcontainers mod PostgreSQL i Java, og CI i GitHub Actions.

== Systemtest

#lorem(10)

== Unit-tests

XXX Note: Java bruger JUnit 5 (`junit-jupiter`).
C\#s modstykke er xUnit, som bruges i alle C\#-testprojekter (fx `CrowdControl.Domain.Tests` og `CrowdControl.Application.Tests`).
