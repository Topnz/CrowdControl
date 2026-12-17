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

Testen følger opret event på alle niveauer, fra unit-tests af domænet til en systemtest i browseren, og slutter med en belastningstest af hele kæden fra telefon til dashboard.
Først beskrives teststrategien i @teststrategi, derefter systemtesten i @systemtest, unit-testene i @unit-tests og belastningstesten i @belastningstest.

== Teststrategi <teststrategi>

Systemet har omkring 760 automatiske testmetoder fordelt på fire niveauer:

- *Unit-tests* af domæne og application-lag med xUnit i C\# og JUnit 5 i Java.
- *Integrationstests* af processing-serverens Api over HTTP med `WebApplicationFactory`, og af repositories og RabbitMQ-adaptere mod rigtige PostgreSQL- og RabbitMQ-containere med Testcontainers.
- *Kontrakttests*, der tjekker DTO'erne på begge sider mod JSON-skemaerne i `contracts/`, så en ændring i den ene container ikke stille bryder den anden.
- *Systemtests*, der køres i hånden i browseren mod hele systemet, én pr. user story (Bilag Q).

Hver udgående port har en fake, fx `FakeEventRepository` med en liste i hukommelsen, så hver del kan testes uden databaser, RabbitMQ eller den anden server.
Alle automatiske tests køres i GitHub Actions ved hver pull request, og kun den del af systemet, der er ændret, bygges og testes.

Testene er skrevet med hjælp fra AI-værktøjet Claude Code.
For at sikre, at de tester det rigtige, bygger de på acceptkriterierne i user stories, de er gennemgået af gruppen, og systemtestene er kørt i hånden mod systemet i Docker.
Til sidst er alle tests gennemgået efter ZOMB+E, hvor hver regel testes med nul, én og mange værdier, grænseværdier og fejltilfælde, og de manglende tilfælde er tilføjet.

== Systemtest <systemtest>

Systemtesten for opret event dækker ID-13 og ID-23 og køres i dashboardet mod processing-serveren, ingestion-serveren og RabbitMQ i Docker.
@tab:systemtest-opret-event viser testcases og testdata, delt i almindelige data, manglende data, ugyldige data og grænseværdier.
Fejlteksterne er dem fra SSD'et i @fig:ssd-opret-event.

#figure(
  table(
    columns: (auto, 1fr, 1fr, auto),
    table.header([Nr.], [Testdata], [Forventet resultat], [Resultat]),
    [1], [Navn "Testfestival", start i morgen 10:00, slut i morgen 22:00, 30 sekunder, område med 4 hjørner], [Eventet oprettes, Active Event-siden vises, og eventet står under Active Events (ID-24)], [Som forventet],
    [2], [Som 1, men uden navn], ["Enter the event's name"; intet sendes], [Som forventet],
    [3], [Som 1, men uden starttid], ["Enter a date and a time for both start and end"], [Som forventet],
    [4], [Som 1, men uden område], ["Draw the event's area with at least 3 points"], [Som forventet],
    [5], [Slut før start], ["End must be after start"; intet sendes], [Som forventet],
    [6], [Start og slut i går], ["End must be after start and in the future"], [Som forventet],
    [7], [Område tegnet som en sløjfe, hvor kanterne krydser], ["The area needs at least 3 points, and its edges must not cross"], [Som forventet],
    [8], [Samme navn og starttid som 1], ["The name is missing, or another event has the same name and start time"], [Som forventet],
    [9], [Grænseværdi: område med præcis 3 hjørner], [Eventet oprettes], [Som forventet],
    [10], [Grænseværdi: start for en time siden, slut om ét minut], [Eventet oprettes, da det ikke er slut], [Som forventet],
    [11], [Efter 1: en position inden for området sendes fra mobil-appen], [Ingestion-serveren svarer 202 inden for 30 sekunder efter oprettelsen, og deltageren tælles i dashboardet (ID-23)], [Som forventet],
  ),
  caption: [Systemtest for opret event.],
) <tab:systemtest-opret-event>

Systemtestene for de øvrige stories findes i Bilag Q.
Hver af dem har en tabel, der sporer acceptkriterierne til de automatiske tests, der dækker dem.

== Unit-tests <unit-tests>

Unit-testene er både black box og white box.
Black box-testene er lavet ud fra reglerne, ikke koden, efter ZOMB+E.
@tab:zombe-boundary viser det for `Boundary`, hvis 20 testmetoder bl.a. dækker konstruktøren.

#figure(
  table(
    columns: (auto, 1fr, 1fr),
    table.header([ZOMB+E], [Testdata], [Forventet]),
    [Zero], [Ingen liste (`null`)], [`ArgumentNullException`],
    [One], [2 hjørner], [`ArgumentException`],
    [Boundary], [Præcis 3 hjørner], [Godkendt],
    [Many], [L-form med 6 hjørner, der vender indad], [Godkendt],
    [Exceptions], [Et hjørne er `null`; en sløjfe, hvor kanterne krydser], [`ArgumentException`, for sløjfen med `ParamName` "area"],
  ),
  caption: [Black box-test af konstruktøren i `Boundary` efter ZOMB+E.],
) <tab:zombe-boundary>

White box-testene er lavet ud fra koden.
`HasCrossingEdges` i @fig:kode-crossing-edges har to løkker og to if-sætninger, og @tab:whitebox-crossing viser, hvilke tests der gennemløber hvad.
Den ydre løkke kan ikke køre nul gange, fordi konstruktøren afviser færre end tre hjørner først.

#figure(
  table(
    columns: (auto, auto, 1fr),
    table.header([Test], [Hjørner], [Gennemløb]),
    [`ThreePoints`], [3, trekant], [Indre løkke 1 gang (kun nabo-grenen med `continue`) og 0 gange],
    [`SameCornersInTheRightOrder`], [4, kvadrat], [Indre løkke flere gange; `SegmentsCross` altid falsk, så metoden returnerer false],
    [`BowTie`], [4, sløjfe], [`SegmentsCross` sand i første sammenligning, så metoden returnerer true],
    [`FiveCornersWhereTheLastEdgesCross`], [5], [Krydset findes først sent i løkkerne],
  ),
  caption: [White box-test af `Boundary.HasCrossingEdges`. Testene hedder `Constructor_<navn>_...` i `BoundaryTests`.],
) <tab:whitebox-crossing>

`EventServiceTests` har 47 testmetoder, der tester servicen med fakes af portene i stedet for mocks.
En fake gemmer det, den får, så testen tjekker tilstanden bagefter, som @fig:kode-test-publish viser: et ugyldigt event må ikke publiceres på RabbitMQ.

#figure(
  ```cs
  [Fact]
  public async Task CreateAsync_Invalid_PublishesNothing()
  {
      DateTime start = DateTime.UtcNow.AddDays(1);
      await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateAsync(
          "Roskilde", start, start.AddHours(-1), 10, Triangle(),
          CancellationToken.None));
      Assert.Empty(_publisher.Created);
  }
  ```,
  caption: [En test fra `EventServiceTests` med `FakeEventChangePublisher`.],
) <fig:kode-test-publish>

Lagene under er testet mod rigtige systemer: `EfEventRepositoryTests` gemmer events i PostgreSQL 17, og `JdbcActiveEventRepositoryTest` gør det samme i Java, begge med Testcontainers.
Det fanger fejl, som en fake ikke kan, fx at databasens unikke indeks afviser samme navn og starttid.

== Belastningstest <belastningstest>

Belastningstesten måler, hvor mange positioner én maskine kan føre gennem hele kæden: deltagersimulatoren sender positioner til ingestion-serveren, der kontrollerer dem og sender dem gennem RabbitMQ til processing-serveren, som tæller dem og sender tallene til dashboardet.
Simulatoren bruger de events, der er oprettet med opret event, og hver simuleret telefon sender med eventets sendeinterval, mens 5 % ekstra ugyldige positioner sendes for at teste afvisningen.
NFR-P1 kræver 10.000 deltagere ved 30 sekunders interval, svarende til ca. 333 positioner pr. sekund.
@tab:belastningstest viser udvalgte kørsler på en bærbar (AMD Ryzen 5 7430U) og en stationær pc (AMD Ryzen 9 7950X3D); procedure og alle kørsler findes i Bilag R.

#figure(
  table(
    columns: (auto, auto, auto, 1fr),
    table.header([Maskine], [Telefoner], [Positioner/s], [Resultat]),
    [Bærbar], [21.000], [ca. 1.050], [Holdt],
    [Bærbar], [21.400], [1.440–1.750], [Brød efter ca. 40 s: ingestion-serveren svarede ikke inden for 10 s],
    [Stationær], [21.400], [ca. 2.090], [Holdt i 4 minutter],
    [Stationær], [60.000], [ca. 2.950], [Holdt; CPU 57–72 %],
    [Stationær], [75.000], [ca. 3.650], [Alle svar korrekte, men køen svingede op til ca. 22.000, så dashboardet var nogle sekunder bagud],
    [Stationær], [90.000], [ca. 4.400], [Køen voksede hurtigere for hvert 10. sekund; maskinens CPU var brugt op],
  ),
  caption: [Udvalgte kørsler af belastningstesten.],
) <tab:belastningstest>

Begge maskiner klarer NFR-P1 med god margen: den bærbare holder ca. fire gange kravet og den stationære ca. ni gange.
På den bærbare var flaskehalsen ingestion-serverens fire SQL-opslag i event-db pr. position, mens processing-serveren på den stationære kom bagud først.
Resultaterne er dog kun et skøn over, hvad én maskine kan bære, fordi simulatoren, Docker og begge servere kører på samme maskine og deler CPU'en.
Rigtige telefoner ville ikke bruge serverens CPU, så systemet vil kunne mere i drift, men omvendt er netværket mellem telefon og server ikke testet.