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

= Test <test>

XXX Note: Kort intro: testen følger opret event på alle niveauer, fra unit-tests af domænet til en systemtest i browseren, og slutter med en belastningstest af hele kæden.

== Teststrategi <teststrategi>

XXX Note: Vær ærlig om, at AI (Claude Code) er brugt til at skrive tests, og beskriv, hvordan de er kontrolleret: de bygger på acceptkriterierne i user stories, de er gennemgået, og der er tjekket i hånden mod docker.
Testtyperne: unit-tests af domæne og application, integrationstests af Api'et over HTTP (`WebApplicationFactory`), kontrakttests på begge sider mod `contracts/`, Testcontainers mod PostgreSQL i Java og CI i GitHub Actions.
Fakes for hver port gør det muligt at teste hver del uden RabbitMQ, databaser eller den anden server.

== Systemtest <systemtest>

XXX Note: Vis systemtesten for opret event (ID-13, ID-23) som tabel med testcases og testdata som i 2. semester; resten af systemtestene i bilag (`docs/architecture/test/`).
Dæk almindelige data, tomme felter, ugyldige data (slut før start, kanter krydser, samme navn og starttid) og grænseværdier (præcis 3 punkter, sluttid lige nu).
Én testcase bør vise ID-23: eventet tager imod positioner inden for 30 sekunder, fx med deltagersimulatoren eller mobil-appen.

== Unit-tests <unit-tests>

XXX Note: Java bruger JUnit 5 og C\# xUnit; vis udvalgte tests fra opret event.
Black box efter ZOMB+E: `BoundaryTests` (20 testmetoder) dækker konstruktøren med 0, 2, 3 og mange punkter, null-punkter og en sløjfeform med krydsende kanter; `EventTests` (26) dækker eventets regler.
Whitebox: `Boundary.HasCrossingEdges` har to løkker og en if, så vis testcases for løkkerne (0, 1 og mange gennemløb) og if'ens true- og false-gren.
`EventServiceTests` (47) bruger fakes af portene (`FakeEventRepository`, `FakeEventChangePublisher`) frem for mocks, så servicen testes uden database og RabbitMQ.
Nævn kort integrations- og kontrakttests, fx `EventContractTests` og `JdbcActiveEventRepositoryTest` med Testcontainers.

== Belastningstest <belastningstest>

XXX Note: Deltagersimulatoren (`tools/participant-simulator`) sender positioner gennem hele kæden (ingestion-server, RabbitMQ, processing-server og dashboard) til events oprettet med Administrér event.
Kør 50.000 deltagere på den stationære pc (Intel Core i9-12900KF, 64 GB RAM), og notér CPU-forbrug, positioner pr. sekund, og om noget brød sammen; det er 5.000 positioner pr. sekund ved 10 sekunders interval og ca. 1.700 ved 30 sekunder.
Sammenlign med laptoppen (AMD Ryzen 5 7430U), der holdt ca. 1.400–1.700 positioner pr. sekund; flaskehalsen var ingestion-serverens fire SQL-opslag pr. position.
Vær ærlig om, at simulatoren kører på samme maskine og selv bruger CPU, og sammenlign med NFR-P1 (10.000 deltagere ved 30 sekunder).
Procedure og resultater: `docs/architecture/test/benchmark-pipeline.md`.
