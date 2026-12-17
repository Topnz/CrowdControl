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

= Design <design>

Designet beskriver, hvordan systemet bygges, så det opfylder kravene og use-cases fra @analyse.
Hvor analysen betragtede systemet som én sort boks, åbner designet boksen og deler systemet op i fem containere og to databaser, der kører hver for sig og kommunikerer over netværket.

Designet tager udgangspunkt i domænemodellen i @fig:domaenemodel, som er analysens slutpunkt.
Begreberne Event, Zone, Boundary, GeoPoint, Organizer og HistoryEntry går igen som klasser i processing-serverens domænelag og som entiteter i EER-diagrammet i @eer-gr.
Enkelte begreber har ændret sig undervejs, fordi forståelsen af systemet er blevet bedre:

- Position findes kun i ingestion-serverens domænelag, hvor positionerne kontrolleres, og Participant findes kun som et `sessionId` under optællingen, da hverken positioner eller deltagere gemmes.
- PastEvent er ikke et selvstændigt begreb, men et Event, hvis sluttid er passeret.
- HistoryEntry er delt i HistoryEntry og ZoneHistoryEntry, så historikken for eventet og for zonerne gemmes hver for sig.

Som i analysen er Administrér event det gennemgående eksempel, og kapitlet følger opret event fra dashboardet gennem processing-serveren til main-db og videre over RabbitMQ til ingestion-serveren og event-db.
Send Position bruges, hvor systemets live-del skal vises, da det er her, deltagernes positioner bliver til antal deltagere i dashboardet.

Først diskuteres arkitekturen i @arkitektur, hvorefter systemet beskrives på fire niveauer med C4-modellen i @c4-modellen.
Derefter følger kommunikationen mellem containerne i @kommunikation, persistensen i @persistens og sekvensdiagrammerne i @sekvensdiagrammer, der viser, hvordan klasserne samarbejder.
Kapitlet slutter med brugergrænsefladen i @balsamiq og de designprincipper, der ligger bag, i @solid-grasp.
De diagrammer, der ikke er vist i kapitlet, findes i bilag (Bilag J, K, L, M, N og O).

== Arkitektur <arkitektur>

Arkitekturen er beskrevet ud fra den arkitekturmodel, #cite(<coulouris2012>, form: "prose") bruger til distribuerede systemer.
Modellen beskriver et system ud fra, hvilke enheder der kommunikerer, hvordan de kommunikerer, hvilke roller de har, og hvor de er placeret, samt hvilke arkitektoniske mønstre og hvilken middleware systemet bygger på @coulouris2012.
Afsnittet gennemgår CrowdControl i den rækkefølge, diskuterer, hvor godt begreberne passer, og argumenterer for de valg, der er truffet.
@tab:arkitektur-begreber samler gennemgangen til sidst.

*Et distribueret og heterogent system.*
Et distribueret system består af komponenter på computere forbundet i et netværk, som kun koordinerer deres handlinger ved at udveksle beskeder @coulouris2012.
CrowdControl passer på definitionen: mobil-appen kører på deltagerens telefon, dashboardet i arrangørens browser, og de to servere, message brokeren og de to databaser kører hver for sig, så den eneste forbindelse mellem dem er beskeder over netværket.
#cite(<coulouris2012>, form: "prose") fremhæver heterogenitet som en af de største udfordringer ved distribuerede systemer, og CrowdControl er heterogent på flere af de punkter, bogen nævner.
Delene er skrevet i forskellige programmeringssprog (Java, C\# og JavaScript), kører på forskellige platforme (JVM, .NET, WebAssembly i browseren og en mobilbrowser) og kommunikerer med flere netværksprotokoller (HTTP, AMQP og WebSocket gennem SignalR).
Heterogeniteten håndteres, som bogen anbefaler, med offentliggjorte grænseflader og fælles standarder, der også gør systemet åbent for nye dele @coulouris2012.
Den eneste del, containerne deler, er kontrakterne i `contracts/`, som beskrives i @kommunikation.

*Kommunikerende enheder og roller.*
Systemet har to grupper af enheder, der kommunikerer: klienter, som er mobil-appen og dashboardet, og servere, som er ingestion-serveren og processing-serveren.
Rollerne følger client-server-modellen, hvor en server også kan være klient af andre servere @coulouris2012.
Processing-serveren er klient af main-db, og ingestion-serveren er klient af både event-db og processing-serveren, som den henter de aktive events fra ved opstart.
At positionerne modtages af én server og tælles af en anden, er et bevidst valg og ikke kun en følge af kravet om både Java og C\#.
Ingestion-serveren skal modtage mange små beskeder fra op til 10.000 telefoner (NFR-P1), svare hurtigt og afvise ugyldige positioner, mens processing-serveren betjener én arrangør med events, zoner, optælling og historik.
Opdelingen tager dermed højde for to af bogens udfordringer: skalerbarhed, da hver server kan skaleres efter sin egen belastning, og fejlhåndtering, da modtagelsen kan fortsætte, selvom processing-serveren er nede (NFR-R1) @coulouris2012.
Prisen er mere kommunikation og en kopi af de aktive events, som skal holdes opdateret.
Opdelingen bliver kaldt microservices, men med kun to servere, hvor processing-serveren samler det meste af logikken, er det mere præcist en tjeneste fordelt på få servere med hver sin database (NFR-D1).

*Kommunikationsparadigmer.*
#cite(<coulouris2012>, form: "prose") skelner mellem interprocess-kommunikation, remote invocation og indirekte kommunikation, og CrowdControl bruger de to sidste.
Remote invocation bruges som request-reply over HTTP, når mobil-appen sender positioner til ingestion-serveren, og når dashboardet opretter og henter events hos processing-serveren.
Mellem serverne bruges indirekte kommunikation gennem RabbitMQ, hvor afsender og modtager er afkoblet i rum og tid: de kender ikke hinanden og behøver ikke at køre samtidig @coulouris2012.
Positionerne sendes gennem en message queue, `positions`, fra ingestion-serveren til processing-serveren, mens ændringer af events udgives med publish-subscribe på exchangen `event-changes`, så processing-serveren ikke ved, hvem der lytter.
Afkoblingen giver NFR-R1 og NFR-R2 og gør det muligt at opfylde ID-23, da et nyt event når ingestion-serveren uden genstart.
Mod dashboardet sender processing-serveren antal deltagere over SignalR, så siden opdateres uden at blive genindlæst (ID-17).
Protokollerne beskrives i @kommunikation.

*Arkitektoniske mønstre.*
Systemet bygger på lagdeling, hvor hvert lag bruger det underliggende lag uden at kende dets detaljer @coulouris2012.
Nederst ligger platformen med styresystem og netværk, derover middleware som Spring Boot, ASP.NET Core, RabbitMQ, SignalR og Entity Framework Core, og øverst applikationerne.
Middlewaren skjuler en stor del af heterogeniteten, så fx Java- og C\#-delen kan udveksle beskeder gennem RabbitMQ uden at kende hinandens sprog.
Set fra arrangøren er dashboardet, processing-serveren og main-db en 3-tier-arkitektur med præsentation, applikationslogik og data på hver sin tier @coulouris2012, og mobil-appen, ingestion-serveren og event-db følger samme mønster.

Inde i hver container er lagdelingen ført videre som ports & adapters: domænet og use-casene ligger i midten og taler med omverdenen gennem porte, som adaptere implementerer for hver teknologi.
Afhængighederne peger kun indad mod domænet, og det håndhæves af Maven-moduler i Java og projektreferencer i C\#, så domænet ikke kan oversættes, hvis det refererer til fx Entity Framework eller RabbitMQ.
Hver udgående port har desuden en fake-implementering, så en server kan køre og testes uden den anden server, RabbitMQ eller databaserne (NFR-S2).
Det er samme idé som proxyen i dashboardet: en grænseflade, der kan implementeres både af en adapter til den rigtige tjeneste og af en fake.

*Opret event gennem arkitekturen.*
Opret event berører alle begreberne.
Arrangøren udfylder eventet i dashboardet, som gennem sin proxy sender det med request-reply til processing-serveren.
Her validerer domænet eventet, application-laget gemmer det i main-db gennem en port, og et `EventCreated` udgives på `event-changes`.
Ingestion-serveren modtager beskeden gennem sin egen adapter og opdaterer sin kopi i event-db, hvorefter den accepterer positioner til eventet.
Forløbet beskrives på de fire C4-niveauer i @c4-modellen og som sekvensdiagram i @sd-opret-event.

#figure(
  table(
    columns: (auto, 1fr, 1fr),
    table.header([Begreb], [I CrowdControl], [Vurdering]),
    [Distribueret, heterogent system],
    [Syv dele på forskellige maskiner, flere programmeringssprog og tre netværksprotokoller],
    [Passer fuldt ud. Heterogeniteten håndteres med kontrakterne i `contracts/` og med middleware.],

    [Client-server],
    [Mobil-app og dashboard er klienter; serverne er også klienter af databaserne og af hinanden],
    [Passer, men processing-serveren sender også uopfordret til dashboardet.],

    [Remote invocation],
    [Request-reply over HTTP fra mobil-appen og dashboardet],
    [Passer, hvor en klient venter på et svar.],

    [Indirekte kommunikation],
    [Message queue `positions` og publish-subscribe på `event-changes`],
    [Passer mellem serverne og giver afkobling i rum og tid.],

    [Mobil kode],
    [Dashboardet som WebAssembly og mobil-appen som HTML og JavaScript],
    [Passer. Begge hentes fra en server og kører i browseren.],

    [Lagdeling og 3-tier],
    [Platform, middleware og applikation; præsentation, logik og data],
    [Passer i grove træk, men dashboardet er ikke en tynd klient.],

    [Proxy],
    [`HttpEventsApi` bag `IEventsApi` i dashboardet],
    [Passer og føres videre som ports & adapters inde i containerne.],
  ),
  caption: [Begreber fra arkitekturmodellen anvendt på CrowdControl.],
) <tab:arkitektur-begreber>

== C4-modellen <c4-modellen>

Systemets arkitektur er dokumenteret med C4-modellen, der beskriver et softwaresystem på fire niveauer, som zoomer ind fra systemet som helhed til koden @brown-c4.
Niveauerne er systemkontekst (C1), containere (C2), komponenter (C3) og kode (C4), og hvert niveau henvender sig til en anden læser, fra kunden, der kun skal se systemets omgivelser, til udvikleren, der skal se klasserne.
C4-modellen er uafhængig af notation, men kræver, at hvert element har en type og en kort beskrivelse, og at hver pil fortæller, hvad der sendes, og med hvilken teknologi @brown-c4.
Det gør modellen velegnet til et heterogent system, da protokollerne fra @arkitektur står direkte på pilene.
C1–C3 er tegnet i draw.io, mens C4 er tegnet som UML-klassediagrammer i Astah.
Diagrammerne på C3- og C4-niveau er store, så afsnittet viser kun udsnit med de dele, opret event går igennem.
Alle diagrammerne findes i fuld størrelse i Bilag J.

=== C1 - Systemkontekst <c1>

Systemkontekstdiagrammet i @fig:c1 viser CrowdControl som én boks sammen med de personer, der bruger systemet, og de eksterne systemer, det afhænger af @brown-c4.
Personerne Deltager og Arrangør er de samme som aktørerne i @use-cases, og systemet er den samme sorte boks som i SSD'et i @ssd.
Deltageren giver samtykke og deler sin position fra mobilen, mens arrangøren logger ind, opretter events og zoner og overvåger eventet.

#figure(
  image("../billeder/c1-systemkontekst.png"),
  caption: [C1-diagram: systemkontekst for CrowdControl.],
) <fig:c1>

#pagebreak()

Følgende er bemærkelsesværdigt ved diagrammet:

- CrowdControl afhænger kun af få eksterne systemer: OpenStreetMap leverer kortfliserne, og unpkg leverer kortbiblioteket Leaflet til dashboardet.
- Cloudflare quick tunnel bruges kun under udvikling, når mobil-appen skal testes på en rigtig telefon. Telefonens Geolocation API kræver HTTPS, og tunnelen giver et offentligt HTTPS-link til den lokale ingestion-server.
- Beskrivelsen af CrowdControl nævner, at der er én installation pr. arrangør. Systemet har derfor ingen kunder, organisationer eller brugeradministration, kun én arrangørkonto.

=== C2 - Containere <c2>

Containerdiagrammet i @fig:c2 åbner den blå boks fra C1 og viser de containere, CrowdControl består af.
En container er i C4-modellen en applikation eller et datalager, der skal køre, for at systemet virker @brown-c4.
CrowdControl har syv containere: mobil-appen, ingestion-serveren, message brokeren, processing-serveren og dashboardet samt de to databaser, event-db og main-db.
Hver container kører i sin egen proces, så diagrammet viser direkte de dele af det distribuerede system, der er beskrevet i @arkitektur.

#figure(
  image("../billeder/c2-containere.png", width: 100%),
  placement: auto,
  caption: [C2-diagram: containere i CrowdControl.],
) <fig:c2>

Følgende er bemærkelsesværdigt ved diagrammet:

- Heterogeniteten ses på containerne og pilene. Containerne er skrevet i JavaScript, Java og C\#, og pilene viser REST over HTTPS, AMQP, SignalR over WebSocket, JDBC og Entity Framework Core.
- Opret event følger pilene fra arrangøren til dashboardet og med REST til processing-serveren, som gemmer eventet i main-db og udgiver `EventCreated` med AMQP. Message brokeren leverer ændringen til ingestion-serveren, som gemmer sin kopi i event-db.
- Send Position går den modsatte vej: mobil-appen sender positionen med REST til ingestion-serveren, som udgiver `PositionReceived` gennem message brokeren til processing-serveren. Processing-serveren sender derefter antal deltagere til dashboardet med SignalR.
- Ingestion-serveren henter de aktive events fra processing-serveren ved opstart. Det er den eneste direkte forbindelse mellem de to servere, og den sikrer, at event-db er opdateret, selvom en besked er gået tabt, mens ingestion-serveren var nede.
- Hver server ejer sin egen database (NFR-D1). Main-db er hostet i skyen, hvilket beskrives i @cloud, mens event-db kører lokalt hos ingestion-serveren.

=== C3 - Komponenter <c3>

Komponentdiagrammerne zoomer ind i én container ad gangen.
En komponent er i C4-modellen en gruppe af relateret funktionalitet bag en veldefineret grænseflade, og den kan ikke udgives alene, da det er containeren, der udgives @brown-c4.
Der er udarbejdet seks komponentdiagrammer: ét for hver server, ét for mobilapplikationen samt tre for dashboardet, der hver især repræsenterer projekterne Core, Adapters og Pages.
Komponenterne følger ports & adapters fra @arkitektur, og typen i firkantede parenteser angiver det modul eller projekt, komponenten ligger i, samt den port, den implementerer.
Det grønne domæne kender ingen frameworks, mens hver adapter ligger i sit eget Maven-modul eller .NET-projekt.

#figure(
  image("../billeder/c3-processing-server-udsnit.png", width: 100%),
  placement: auto,
  caption: [Udsnit af C3-diagrammet for processing-serveren med komponenterne bag opret event og Send Position.],
) <fig:c3-processing>

Følgende er bemærkelsesværdigt ved udsnittet i @fig:c3-processing:

- `EventsController` i Api modtager eventet fra dashboardet og kalder `EventService` i Application, som er komponenten for use-casen Administrér event.
- `EventService` gemmer eventet gennem porten `IEventRepository`, som `EfEventRepository` implementerer med Entity Framework Core mod main-db. Derefter udgiver den ændringen gennem `IEventChangePublisher`, som `RabbitMqEventChangePublisher` implementerer mod exchangen `event-changes`, og til sidst giver den `LiveEventMonitor` besked, så et nyt event straks indgår i overblikket.
- `InMemoryEventRepository` og `LoggingEventChangePublisher` er alternativer til de to adaptere, så processing-serveren kan køre uden database og RabbitMQ i integrationstests og i Offline-tilstand (NFR-S2).
- Venstre søjle viser Send Position: `RabbitMqPositionConsumer` læser køen `positions` og giver positionerne videre til `ReceivePositionService`, som lægger dem i `LiveEventMonitor`, hvor deltagerne tælles.

#figure(
  image("../billeder/c3-ingestion-server-udsnit.png", width: 100%),
  // bottom, så det sidste punkt om Figur 4.3 står over figuren og ikke under den.
  placement: bottom,
  caption: [Udsnit af C3-diagrammet for ingestion-serveren med komponenterne bag opret event og Send Position.],
) <fig:c3-ingestion>

#pagebreak()

Følgende er bemærkelsesværdigt ved udsnittet i @fig:c3-ingestion:

- Opret event slutter her. `EventChangeListener` har sin egen kø, `ingestion.event-changes`, bundet til exchangen `event-changes`, og kalder `ApplyEventChangeService`, som gemmer eventet med dets zoner i event-db gennem `JdbcActiveEventRepository`. Derefter accepterer ingestion-serveren positioner til eventet (ID-23).
- Send Position begynder her. `PositionController` modtager positionen og kalder `ReceivePositionService`, som finder eventet, begrænser antallet af positioner pr. deltager med en in-memory-adapter og lader domænet afgøre, om positionen ligger inden for eventets område og tidsrum. Godkendte positioner sendes gennem `RabbitPositionPublisher` til køen `positions`.
- Dashboardets tre komponentdiagrammer findes i Bilag J. I diagrammet for Adapters ses proxyen fra @arkitektur: `HttpEventsApi` implementerer porten `IEventsApi`, og `FakeEventsApi` implementerer den samme port, så dashboardet kan køre uden processing-serveren.

=== C4 & UML - Kode <c4>

Kodeniveauet viser klasserne i en komponent.
C4-modellen anbefaler kun at tegne det for de vigtigste eller mest komplekse komponenter, fx som UML-klassediagrammer @brown-c4.
Der er derfor tegnet syv C4-diagrammer i Astah, ét for hver central use-case, og @fig:c4-processing viser et udsnit af diagrammet for Administrér event i processing-serveren.
Klassediagrammerne for hele systemet, delt op pr. container og lag, findes i Bilag K.

#figure(
  image("../billeder/c4-processing-administrer-event-udsnit.png", width: 100%),
  placement: auto,
  caption: [Udsnit af C4-diagrammet for Administrér event i processing-serveren.],
) <fig:c4-processing>

Følgende er bemærkelsesværdigt ved udsnittet:

- Pakkerne svarer til processing-serverens projekter Api, Application, Infrastructure og Domain, så diagrammet viser lagdelingen fra @arkitektur på klasseniveau.
- `EventService` kender kun grænsefladerne `IEventRepository` og `IEventChangePublisher`. Implementeringerne i Infrastructure realiserer dem, vist med stiplede pile med hul trekant, så pilene peger fra Infrastructure mod Application, som afhængighedsreglen kræver.
// Ikke lige margen og ikke delt over to sider: koden kan ikke deles, så lige margen giver store huller.
- #block(breakable: false)[#set par(justify: false); `EventService.CreateAsync(name, startTime, endTime, sendInterval, geoPoints)` er systemoperationen `gemEvent(navn, start, slut, sendeinterval, område)` fra SSD'et i @fig:ssd-opret-event, nu med kodens navne og typer.]
- `Event` indeholder nul til mange `Zone` som komposition, vist med en fyldt rombe, så zonerne kun findes som en del af deres event. Det svarer til relationen contains i domænemodellen i @fig:domaenemodel.
- UML-notationen viser synligheden med + for public og - for private, operationer i grænseflader i kursiv og statiske operationer understreget, fx `EventMapping.ToDto`. Stereotyperne «ApiController», «interface» og «exception» angiver klassernes rolle.
- Udsnittet udelader pakken `Application.MonitorEvent` med `ILiveEventMonitor` og noterne om statuskoder og sletning, som findes i det fulde diagram i Bilag J.

== Kommunikation <kommunikation>

Containerne i @c2 kommunikerer på tre måder, og hver måde er valgt efter, hvad kommunikationen skal kunne.
REST over HTTP bruges, når en container skal have svar med det samme, AMQP gennem RabbitMQ, når en besked godt må vente på modtageren, og SignalR, når processing-serveren skal sende nye tal til dashboardet, uden at dashboardet spørger.
Opret event bruger de to første: dashboardet sender eventet til processing-serveren med REST, og processing-serveren sender ændringen videre til ingestion-serveren med AMQP.
SignalR hører til live-overblikket og beskrives derfor med Send Position.
Afsnittet beskriver først, hvordan kommunikationen er fastlagt i kontrakter, derefter de tre protokoller og til sidst kommunikationsdiagrammerne.

=== Remote Invocation- & Contract-Based Communication <remote-invocation>

Ved remote invocation kalder en proces en operation i en anden proces og venter på svaret, og den enkleste form er en request-reply-protokol, hvor HTTP er et eksempel @coulouris2012.
CrowdControl bruger request-reply, når dashboardet opretter et event med `POST /events`, når mobil-appen sender en position med `POST /positions`, og når ingestion-serveren henter de aktive events med `GET /events/active` ved opstart.
Prisen er, at afsender og modtager skal køre på samme tid, så remote invocation bruges kun, hvor afsenderen har brug for svaret.
Ved opret event skal dashboardet vide, om eventet blev gemt eller afvist, så arrangøren kan rette fejlen med det samme.

Kommunikationen er desuden kontraktbaseret.
Coulouris et al. (2012) beskriver, hvordan et interface fastlægger, hvad en klient kan kalde, og hvordan et interface definition language gør det muligt for programmer skrevet i forskellige sprog at kalde hinanden.
I CrowdControl har kontrakterne i `contracts/` den rolle mellem Java, C\# og JavaScript.
De blev skrevet før koden (contract-first), så hver side kunne bygges for sig mod en fake af den anden, og de er det eneste, containerne deler (NFR-S3).
Data sendes som JSON, som fungerer som systemets fælles eksterne datarepræsentation: hver side omsætter sine egne objekter til og fra JSON, så ingen af dem behøver at kende den andens sprog @coulouris2012.
Prisen er, at de samme DTO'er findes i flere sprog uden fælles kode, og at det derfor kræver test at holde dem ens.

==== Kommunikationskontrakter <kontrakter>

@tab:kontrakter viser kontrakterne.
OpenAPI beskriver de to REST-API'er, AsyncAPI beskriver de beskedbaserede kanaler, og JSON Schema beskriver indholdet af hver request og besked @openapi2021 @asyncapi2023.
OpenAPI- og AsyncAPI-filerne henviser til de samme skemafiler, så fx `Event` fra `shared/common.v1.json` kun er beskrevet ét sted, selvom det både er svaret på `POST /events` og indholdet af `EventCreated`.

#figure(
  table(
    columns: (auto, auto, 1fr),
    table.header([Fil i `contracts/`], [Format], [Beskriver]),
    [`openapi/ingestion-api.yaml`],
    [OpenAPI 3.1],
    [Mobil-appen til ingestion-serveren: `GET /events/{eventId}` og `POST /positions`.],

    [`openapi/processing-api.yaml`],
    [OpenAPI 3.1],
    [Dashboardet og ingestion-serveren til processing-serveren: login, events, zoner, historik og `GET /events/active`.],

    [`asyncapi/messaging.yaml`],
    [AsyncAPI 3.0],
    [RabbitMQ mellem serverne: køen `positions` og exchangen `event-changes`.],

    [`asyncapi/dashboard.yaml`], [AsyncAPI 3.0], [SignalR fra processing-serveren til dashboardet: `HeatmapUpdated`.],
    [`schemas/`],
    [JSON Schema],
    [Indholdet af requests og beskeder, fx `CreateEventRequest.v1.json` og `EventCreated.v1.json`, med fælles typer i `shared/common.v1.json`.],
  ),
  caption: [Kommunikationskontrakterne i `contracts/`.],
) <tab:kontrakter>

Skemaerne er versionerede, og en ændring, der ikke er bagudkompatibel, kræver en ny version (NFR-IF1).
Et eksempel er feltet `zoneIds` i `PositionReceived.v1`: processing-serveren finder selv zonerne og bruger ikke feltet, men det er påkrævet i skemaet, så det kan først fjernes i en `PositionReceived.v2`, som skal aftales med Java-siden.
Processing-serveren og dashboardet har kontrakttests, der tjekker deres DTO'er mod skemaerne, så en test fejler, hvis et felt omdøbes eller skifter type, uden at kontrakten er rettet.
Java-siden tester med JSON skrevet efter kontrakterne.
Kontrakterne gjorde det muligt at udvikle Java- og C\#-delen parallelt, men de skal rettes sammen med koden, da kun deltager-simulatorens test læser en af OpenAPI-filerne, mens resten af testene tjekker skemaerne.

=== Kommunikationsprotokoller <protokoller>

Systemet bruger tre protokoller mellem containerne, og hver dækker et behov, de andre ikke dækker godt.
HTTP med REST giver request-reply, AMQP giver indirekte kommunikation gennem RabbitMQ, og SignalR giver push fra processing-serveren til dashboardet.
De tre protokoller er en del af systemets heterogenitet fra @arkitektur, og de er beskrevet i hver deres kontrakt i @tab:kontrakter.

==== RabbitMQ/AMQP <rabbitmq>

Ved indirekte kommunikation går beskederne gennem et mellemled, så afsender og modtager ikke behøver at kende hinanden (space uncoupling) eller køre på samme tid (time uncoupling) @coulouris2012.
Coulouris et al. (2012) beskriver to former, som CrowdControl bruger begge: en message queue, hvor hver besked hentes af én modtager, og publish-subscribe, hvor en besked sendes til alle, der abonnerer på emnet.
RabbitMQ implementerer AMQP, hvor en afsender publicerer til en exchange, der ud fra en routing key lægger beskeden i de køer, der er bundet til den @rabbitmq-amqp.

Positionerne bruger en message queue.
Ingestion-serveren publicerer hver godkendt position som `PositionReceived` til den holdbare kø `positions`, og processing-serveren henter dem derfra.
Er processing-serveren nede, venter positionerne i køen, og ingestion-serveren kan blive ved med at tage imod dem (NFR-R1).

Event-ændringerne bruger publish-subscribe.
Ved opret event publicerer processing-serveren `EventCreated` på topic-exchangen `event-changes` med routing key `event.created`, efter at eventet er gemt i main-db.
Ingestion-serverens kø `ingestion.event-changes` er bundet med `event.*` og modtager derfor også `event.updated` og `event.deleted`.
Processing-serveren ved ikke, hvem der lytter, så en ny modtager kan binde sin egen kø til exchangen, uden at processing-serveren ændres, hvilket gør systemet åbent for udvidelser.
Beskeden indeholder hele eventet med zoner, så ingestion-serveren blot erstatter sin kopi.
RabbitMQ leverer en besked igen, indtil modtageren har kvitteret med `basic.ack`, så en besked kan nå frem mere end én gang.
Det gør ingen skade, fordi det giver samme resultat at gemme det samme event igen, og operationen dermed er idempotent i Coulouris et al.'s (2012) forstand.

Fejl håndteres på begge sider.
Er RabbitMQ nede, logger processing-serveren fejlen, og svaret til dashboardet ændres ikke, fordi eventet allerede er gemt.
Ingestion-serveren får ændringen ved næste opstart, når den henter alle aktive events (NFR-R2).
Fejler det at gemme en ændring i event-db, prøver ingestion-serveren igen op til fem gange med voksende pause, mens en besked, der aldrig kan læses, kasseres.

==== SignalR <signalr>

SignalR bruges ikke ved opret event, men i live-overblikket, hvor dashboardet viser antal deltagere pr. zone uden at genindlæse siden (ID-17, ID-26).
Med request-reply skulle dashboardet spørge processing-serveren igen og igen, så i stedet holder dashboardet en forbindelse åben, som processing-serveren sender over.
SignalR er ASP.NET Cores bibliotek til den slags push og forhandler selv transporten: WebSocket, hvis browseren og netværket tillader det, ellers Server-Sent Events eller long polling @microsoft-signalr.

Hvert tredje sekund sender processing-serveren et `HeatmapUpdated` pr. kørende event til alle dashboards, der er forbundet til hubben `/hubs/heatmap`, og dashboardet beholder dem, der gælder det event, siden viser.
Kommunikationen ligner publish-subscribe, men uden mellemled: et dashboard, der ikke er forbundet, får ikke de snapshots, det gik glip af.
Det er bevidst, fordi kun de nyeste tal har betydning, og et ældre snapshot alligevel ville være forældet.
Forbindelsen kræver login, og fordi en browser ikke kan sætte headere på en WebSocket, sendes JWT som parameter i forbindelsens URL.
Afbrydes forbindelsen, genopretter dashboardet den selv (NFR-R3).
Beskeden er beskrevet i `asyncapi/dashboard.yaml` og `schemas/signalr/HeatmapSnapshot.v1.json`.

==== APIs <apis>

Systemet har to REST-API'er.
Ingestion-serverens API bruges af mobil-appen til at hente sendeinterval og sluttid for et event og til at sende positioner.
Processing-serverens API bruges af dashboardet til login, events, zoner og historik og af ingestion-serveren til at hente de aktive events ved opstart.
Alle kald til processing-serveren undtagen login og `GET /events/active` kræver et gyldigt token.

===== REST <rest>

REST er en arkitekturstil for web-ressourcer, hvor hver ressource har en URL, og klienten bruger et lille, fast sæt af operationer (GET, POST, PUT og DELETE) til at hente og ændre dem @coulouris2012.
CrowdControls API'er følger stilen: ressourcerne er substantiver som `/events/{eventId}/zones/{zoneId}`, og HTTP-metoden bærer handlingen, så en zone oprettes med `POST`, rettes med `PUT` og slettes med `DELETE` på samme sti.

Opret event er `POST /events` med en `CreateEventRequest` som JSON.
Er eventet gyldigt, svarer processing-serveren 201 Created med det gemte event og headeren `Location: /events/{eventId}`, der peger på den nye ressource.
Er data ugyldige, svarer den 400 Bad Request med `ValidationProblemDetails`, hvor fejlene står under feltets navn, så dashboardet kan vise beskeden ved det rigtige felt.
Uden gyldigt token svarer den 401 Unauthorized.
Statuskoderne bærer resultatet i hele systemet: `POST /positions` svarer 202 Accepted, fordi positionen er taget imod, men først tælles senere, og en afvist position giver 404, 422 eller 429 alt efter årsagen.

API'erne er stateless: hvert kald har sit token med, og serveren gemmer ingen session, så hvert kald kan behandles for sig.
API'erne er dog ikke fuldt RESTful, da svarene ikke indeholder links til de næste mulige handlinger ud over `Location`.
Klienterne kender i stedet stierne fra kontrakten, hvilket er nok, når dashboardet og serveren udvikles af samme gruppe.

===== OpenAPI <openapi>

OpenAPI er en sproguafhængig måde at beskrive et HTTP-API på, med stier, metoder, requests, svar og fejl @openapi2021.
@fig:openapi-opret-event viser, hvordan `processing-api.yaml` beskriver `POST /events`.
Request og svar henviser til skemaerne i `schemas/`, så OpenAPI-filen beskriver API'ets form, mens skemaerne beskriver data.

#figure(
  ```yaml
  post:
    requestBody:
      content:
        application/json:
          schema:
            $ref: '../schemas/rest/CreateEventRequest.v1.json'
    responses:
      '201':
        headers:
          Location:  # the link to the new event
        content:
          application/json:
            schema:
              $ref: '../schemas/shared/common.v1.json#/$defs/Event'
      '400':
        description: "Name empty, endTime not in the future, ..."
  ```,
  caption: [Forkortet udsnit af `processing-api.yaml`: `POST /events`.],
) <fig:openapi-opret-event>

Specifikationen bruges til tre ting.
Den er kontrakten mellem dashboardet og processing-serveren, så dashboardet kunne bygges mod en fake, før endpointet fandtes.
Den er grundlaget for kontrakttestene, der tjekker DTO'erne mod de skemaer, den henviser til.
Og den er dokumentationen af API'et, så et nyt gruppemedlem kan se alle endpoints ét sted.

=== Kommunikationsprotokoller <kommunikationsdiagrammer>

Kommunikationsdiagrammerne er sekvensdiagrammer, hvor linjerne er containerne, og hver besked viser protokol, metode eller operation og indhold.
Fyldte pile er synkrone HTTP-kald, åbne pile er asynkrone AMQP-beskeder, og stiplede pile er svar.
@fig:protokol-opret-event viser opret event.

#figure(
  image("../billeder/protokol-opret-event.png", width: 100%),
  caption: [Kommunikationsdiagram for opret event.],
) <fig:protokol-opret-event>

Følgende er bemærkelsesværdigt ved @fig:protokol-opret-event:

- Trin 1–2 er request-reply mellem dashboardet og processing-serveren med de svar, der er beskrevet i @rest.
- Trin 2.1–2.3 er den indirekte del: `basic.publish` til exchangen, `basic.deliver` til ingestion-serverens kø og `basic.ack`, når ændringen er gemt i event-db.
- Ved ugyldige data publiceres intet, så ingestion-serveren kender kun events, der er gemt i main-db.
- Noten viser fejlhåndteringen fra @rabbitmq: er RabbitMQ nede, henter ingestion-serveren eventet ved næste opstart med `GET /events/active`, som har sit eget diagram i Bilag L.

Send Position i @fig:protokol-send-position starter med, at ingestion-serveren sender selve mobil-appen til telefonen som mobil kode.
Når deltageren giver samtykke, henter appen eventets sendeinterval og sluttid og sender derefter en position pr. sendeinterval.
Ingestion-serveren publicerer positionen til køen `positions` og svarer 202 Accepted, så telefonen ikke venter på, at processing-serveren har talt den med.
Fejlsvarene og resten af diagrammerne findes i Bilag L.

#figure(
  image("../billeder/protokol-send-position.png", width: 100%),
  caption: [Kommunikationsdiagram for Send Position.],
) <fig:protokol-send-position>

== Persistens <persistens>

Systemet har to databaser, én til hver server, fordi hver server ejer sine egne data, og Java- og C\#-delen aldrig deler database (NFR-D1).
Afsnittet sammenligner først, hvordan de to servere gemmer data, derefter EER- og GR-diagrammerne for main-db og til sidst, hvorfor main-db ligger i skyen.

Begge databaser er PostgreSQL, men de har forskellige roller.
Main-db er systemets hukommelse med arrangørkontoen, events, zoner og historik.
Event-db er kun en kopi af de aktive events, som ingestion-serveren bruger til at kontrollere hver position uden at spørge processing-serveren.
Event-db er dermed en replika af en del af main-db, og som ved andre replikaer er de to kun ens efter et øjeblik @coulouris2012: ved opret event gemmes eventet først i main-db og kommer først i event-db, når ingestion-serveren har modtaget `EventCreated`.
Det korte øjeblik er acceptabelt, fordi kravet giver et nyt event 30 sekunder til at modtage positioner (NFR-P3).
@tab:persistens sammenligner de to servere.

#figure(
  table(
    columns: (auto, 1fr, 1fr),
    table.header([], [Ingestion-server (Java)], [Processing-server (C\#)]),
    [Database],
    [event-db: kopi af de aktive events med områder og zoner],
    [main-db: arrangørkonto, alle events, zoner og historik],

    [Adgang], [JDBC med Springs `JdbcClient` og håndskrevet SQL], [Entity Framework Core med Npgsql],
    [Migrationer],
    [Flyway med SQL-filen `V1__create_active_events.sql`],
    [EF Core-migrationer genereret fra C\#-konfigurationen (`InitialGrSchema`)],

    [Domæne og tabeller],
    [`JdbcActiveEventRepository` omsætter rækker til domæneobjekter],
    [Persistence records (`EventRecords`) omsættes til og fra domænet af `EventRecordMapping`],

    [Sletning],
    [Afsluttede events slettes hver time],
    [Historik ældre end 24 måneder og events, der sluttede for over 24 måneder siden, slettes dagligt (ID-39)],

    [Kører], [Lokalt i Docker], [I skyen på Neon eller lokalt i Docker],
  ),
  caption: [Persistens i de to servere.],
) <tab:persistens>

De to servere bruger forskellige værktøjer, men samme principper.
Begge gemmer et område som nummererede hjørner i deres egen tabel (`event_perimeters` og `zone_boundaries` med `corner_no`), og begge sletter med `ON DELETE CASCADE`, så et slettet event tager sine hjørner og zoner med.
Begge ejer deres migrationer, så skemaet ligger i git sammen med koden, der bruger det.
Databasen ligger bag en port i begge servere, `ActiveEventRepository` i Java og `IEventRepository` i C\#, og har en in-memory-implementering ved siden af, så serverne kan køre uden database (NFR-S2).
I C\# er tabellerne desuden holdt adskilt fra domænet: `Event` og `Zone` kender ikke Entity Framework, og mappingen til tabellerne ligger i Infrastructure-laget, så afhængighedsreglen fra @arkitektur holder (NFR-S1).

Ingen af databaserne gemmer positioner.
Main-db gemmer kun antal deltagere pr. event og zone over tid, og deltagernes pseudonyme session-ID'er gemmes aldrig i en database, men findes kun i serverens hukommelse, mens der tælles.
Det holder mængden af persondata nede (NFR-L1), og historikken slettes automatisk efter 24 måneder (NFR-L2).

=== EER- og GR-diagrammer <eer-gr>

EER-diagrammet i @fig:eer tager udgangspunkt i domænemodellen fra @fig:domaenemodel.
Begreberne Organizer, Event og Zone er de samme, mens Participant og Position ikke gemmes og derfor ikke er med.
Historikken er kommet til som de to svage entiteter EventHistoryEntry og ZoneHistoryEntry, der hver har et tidspunkt og et antal deltagere.

#figure(
  image("../billeder/eer-diagram.png", width: 75%),
  caption: [EER-diagram for main-db.],
) <fig:eer>

#pagebreak()

Følgende er bemærkelsesværdigt ved EER-diagrammet:

- Event har den naturlige nøgle navn og starttid, markeret med `{PPK}` på begge attributter. Det samme navn kan gå igen hvert år, fx en festival, men to events med samme navn kan ikke starte på samme tidspunkt.
- Zone er en svag entitet af Event, og navnet er dens delnøgle, så to zoner i samme event ikke kan have samme navn.
- Området er en flerværdiattribut (`perimeter [3..*] {ordered}`) med længde- og breddegrad, fordi et område er en polygon med mindst tre hjørner i en bestemt rækkefølge.
- Kapaciteten er valgfri (`[0..1]`), og `/status` er afledt af start- og sluttid, så den gemmes ikke.
- Organizer har ingen relation til de andre entiteter, fordi hver installation kun har én arrangør.

GR-diagrammet i @fig:gr viser tabellerne i main-db, som de er oprettet af migrationen.

#figure(
  image("../billeder/gr-diagram.png", width: 100%),
  caption: [GR-diagram for main-db.],
) <fig:gr>

Følgende er bemærkelsesværdigt ved GR-diagrammet:

- Event og Zone har fået surrogatnøglen `id`, og de naturlige nøgler er bevaret som unikke indekser: navn og starttid for Event og event og navn for Zone. ID'et bruges i URL'er, i beskederne på RabbitMQ og i event-db, så et event kan omdøbes (ID-33) uden at ændre nøglen eller fremmednøglerne, og en omdøbt zone beholder sin historik (ID-34).
- Flerværdiattributten for området er blevet til tabellerne EventPerimeter og ZoneBoundary med nøglen ejerens `id` og `corner_no`, der også bevarer hjørnernes rækkefølge.
- De svage historikentiteter har en sammensat nøgle af ejerens `id` og `timestamp`, så et tidspunkt kun gemmes én gang pr. event og zone.

Opret event bruger det unikke indeks på navn og starttid.
Findes der allerede et event med samme navn og starttid, afviser databasen rækken, og `EfEventRepository` omsætter fejlen til 400 Bad Request med beskeden "An event with this name and start time already exists", så arrangøren får samme slags svar som ved andre ugyldige data.

=== Cloud-baseret datapersistens <cloud>

Cloud computing er tjenester til lagring og beregning, der leveres over internettet, så brugeren ikke selv skal drive maskinerne @coulouris2012.
Main-db ligger hos Neon, der tilbyder PostgreSQL som en serverless tjeneste i skyen @neon.
Da det er almindelig PostgreSQL, er koden den samme som mod en lokal database, og kun forbindelsesstrengen er forskellig.
Forbindelsesstrengen indeholder kodeordet og ligger derfor i hvert gruppemedlems user secrets og aldrig i git.

Fordelen er, at hele gruppen arbejder mod de samme data: et event, som ét gruppemedlem opretter, kan de andre se, uden at nogen skal sætte en database op.
Det gør det også muligt at lægge demodata til eksamen ét sted.
Ulempen er, at main-db afhænger af netværket og af en ekstern udbyder, og at hvert kald til databasen går over internettet.
Fælles data betyder også, at testdata skal slettes igen, fordi resten af gruppen ser dem.
Da main-db kun indeholder antal deltagere og arrangørens kodeord som hash, ligger der kun få persondata i skyen.

Event-db ligger ikke i skyen.
Den er kun en kopi, som ingestion-serveren kan genskabe fra processing-serveren ved opstart, og den slås op for hver position, der modtages.
Hvert opslag over internettet ville gøre modtagelsen af positioner langsommere, så en lokal database passer bedre til den rolle.

== Sekvensdiagrammer <sekvensdiagrammer>

I SSD'et i @fig:ssd-opret-event var systemet én sort boks, der svarede på systemoperationer.
Sekvensdiagrammerne åbner boksen og viser, hvilke objekter i hvilke containere der samarbejder, når en systemoperation udføres.
Afsnittet viser to eksempler: opret event, der er projektets gennemgående eksempel, og Send Position, der er systemets kerne.
Begge diagrammer er store, så kapitlet viser et forkortet udsnit af hvert; de fulde diagrammer og resten af sekvensdiagrammerne findes i Bilag N.

=== Opret event <sd-opret-event>

@fig:sd-opret-event viser, hvad der sker, når arrangøren klikker "Create event".
Linjerne er samlet i bokse efter container, så det ses, hvor et kald krydser netværket.
Fuldt optrukne pile er kald, stiplede pile er svar, og et kryds markerer en exception, der afbryder forløbet.
Rammerne `alt` viser alternative forløb.

Systemoperationen gemEvent(navn, start, slut, sendeinterval, område) fra SSD'et svarer til hele kæden fra `EventEditor.razor` gennem `HttpEventsApi`, `EventsController` og `EventService` til databasen og RabbitMQ.
Den bliver til `EventService.CreateAsync` med de samme parametre, så sporet fra analysen kan følges helt ind i koden.

#figure(
  image("../billeder/sd-opret-event-udsnit.png", width: 100%),
  placement: auto,
  caption: [Samlet udsnit af sekvensdiagrammerne for opret event i dashboardet og processing-serveren.],
) <fig:sd-opret-event>

Følgende er bemærkelsesværdigt ved udsnittet i @fig:sd-opret-event:

- Data valideres fire steder. Dashboardet tjekker felterne, før noget sendes, så arrangøren får svar med det samme. Attributterne på DTO'en giver 400, før controlleren kaldes. `EventService` tjekker, at sluttiden er i fremtiden, fordi reglen kræver det aktuelle tidspunkt, som domænet ikke kender. Og `Event` validerer sig selv, så slut efter start, mindst tre punkter og kanter, der ikke krydser, gælder, uanset hvem der opretter eventet.
- Eventet får først sit ID, når `EfEventRepository` gemmer det, med `Guid.CreateVersion7()`. Det er derfor kun gemte events, der publiceres og vises.
- Brudte regler sendes tilbage som en `ArgumentException` med feltets navn, som controlleren gør til 400 med `ValidationProblemDetails`, og dashboardet viser fejlteksten ved det rigtige felt. Det gælder også et event med samme navn og starttid, som databasens unikke indeks afviser.
- Når eventet er gemt, publicerer `EventService` det på RabbitMQ og giver `LiveEventMonitor` besked, så det live overblik bruger det nye event med det samme, før svaret 201 Created sendes.
- Udsnittet udelader kortet (`MapService`), fejlen, når processing-serveren ikke kan nås, og ingestion-serverens modtagelse af beskeden, som er vist i kommunikationsdiagrammet i @fig:protokol-opret-event.

=== Send Position <sd-send-position>

Send Position er valgt, fordi det viser den del af systemet, som opret event ikke dækker: deltagernes positioner.
@fig:sd-send-position viser ingestion-serverens behandling af en position, mens samtykket og hentningen af sendeintervallet og stop af delingen findes i det fulde diagram i Bilag N.

#figure(
  image("../billeder/sd-send-position-udsnit.png", width: 92%),
  placement: auto,
  caption: [Udsnit af sekvensdiagrammet for Send Position: afsendelsen af en position.],
) <fig:sd-send-position>

Følgende er bemærkelsesværdigt ved udsnittet i @fig:sd-send-position:

- De to use-cases hænger sammen: `ReceivePositionService` slår eventet op i `ActiveEventRepository`, der læser event-db. En position bliver derfor kun taget imod for et event, der er oprettet og nået frem til ingestion-serveren med `EventCreated`.
- Kontrollerne sker i en fast rækkefølge: først om eventet findes (422), så rate limit (429) og til sidst område og tidsrum (422). Rate limit tjekkes før området, så også positioner, der bliver afvist, tæller med, og en telefon ikke kan sende ubegrænset mange ugyldige positioner (ID-28).
- Grænsen er 80 % af sendeintervallet, så de sidste 20 % giver plads til forsinkelser i netværket, og en position, der kommer lidt for tidligt, ikke bliver afvist.
- Servicen kender ikke HTTP. Den kaster exceptions, som `RestExceptionHandler` omsætter til statuskoder med `ProblemDetail`, så valideringen kan testes uden en webserver.

Telefonen får 202 Accepted, så snart positionen er publiceret. Optællingen sker senere i processing-serveren og er vist i sekvensdiagrammet for live-snapshots i Bilag N.

// Figuren for Send Position flyder; flush placerer den, før 4.6 begynder.
#place.flush()

== Balsamiq <balsamiq>

Brugergrænsefladen er designet som en mockup i Balsamiq, et værktøj til at tegne skitser af skærmbilleder, før noget bliver bygget @balsamiq-wireframes.
Mockuppen er måldesignet for dashboardet.
Den bestemmer, hvilke sider der findes, hvad de indeholder, og hvilke tekster arrangøren ser, men ikke farver og skrifttyper.
Den samlede tavle findes i Bilag O, og @tab:balsamiq-skaerme viser dens skærme og de user stories, de dækker.

#figure(
  table(
    columns: (auto, 1fr, 8.5em),
    table.header([Skærm], [Indhold], [User stories]),
    [Skabelon (alle sider)], [Sidebar med aktive og kommende events, afholdte events og profil], [ID-24],
    [Dashboard / Home], [Velkomst, antal events og en kort vejledning], [ID-24],
    [Active Event – Overview], [Kort med eventets område og zonerne, antal deltagere og zonernes kapacitet], [ID-17, ID-20, ID-26, ID-27],
    [Create / Edit Event], [Eventets oplysninger, område og zoner i ét vindue], [ID-13, ID-25, ID-29, ID-33, ID-34, ID-36],
    [History], [Antal deltagere i eventet og zonerne på et valgt tidspunkt], [ID-37, ID-38],
    [Settings], [Systemets faste regler og skift af kodeord], [ID-28, ID-30, ID-39, ID-40, ID-41],
    [Sign In og dialoger], [Log ind og bekræftelse af sletning og log ud], [ID-19, ID-32, ID-35, ID-36],
  ),
  caption: [Skærmene i Balsamiq-mockuppen.],
) <tab:balsamiq-skaerme>

Skærmen Create / Edit Event i @fig:balsamiq-create-event er den, arrangøren bruger til at oprette et event.

#figure(
  image("../billeder/balsamiq-create-event.png", width: 100%),
  placement: auto,
  caption: [Balsamiq-mockuppen af Create / Edit Event.],
) <fig:balsamiq-create-event>

Følgende er bemærkelsesværdigt ved skærmen:

- Skærmen svarer til SSD'et i @fig:ssd-opret-event. Felterne og kortet er systemets svar på opretEvent(), værktøjet "Draw event area" er tegnOmråde(punkter), og knappen "Create event" er gemEvent.
- Fejlteksterne fra SSD'et står under det felt, de handler om, som "End must be after start" under End. Dashboardet er på engelsk ligesom mockuppen, mens mobil-appen er på dansk.
- Opret og redigér er samme vindue, som den gule note viser. Ved redigér hedder siden "Edit event", felterne er udfyldt, og kortet viser det gemte område og zonerne. Det giver én side at bygge og den samme validering i begge tilfælde (ID-13 og ID-33).
- Sendeintervallet vælges i en liste med en forklaring om, at ekstra positioner fra samme enhed bliver afvist. Arrangøren kan derfor se, at intervallet i ID-29 også er grænsen for rate limit i ID-28.
- Zonerne tilføjes i en tabel under formularen. Kolonnen "Notify at 90 %" regnes ud fra kapaciteten, så arrangøren kan se, hvornår der kommer en notifikation (ID-27), og hjælpeteksten siger, at zoner skal tegnes inden for eventets område.

Da mockuppen er en skitse, er udseendet valgt eftefølgende udenom skitsen.
Dashboardet bygger på Material Dashboard, en gratis skabelon til administrationssider under MIT-licensen @material-dashboard, og er holdt rent og enkelt.
Farve bruges kun, når den betyder noget: grøn er godt, gul er 90~% af en zones kapacitet, og rød er over kapaciteten eller en handling, der sletter noget, som knapperne "Delete event" og "Delete zone" i mockuppens dialoger.
Hvordan mockuppen er blevet til de færdige sider, og hvor de afviger fra den, beskrives i @blazor.

== SOLID og GRASP <solid-grasp>

Designet er vurderet med to sæt principper.
SOLID er fem principper for objektorienteret design, der gør klasserne lette at ændre og teste @martin2003, og GRASP er Larmans mønstre for, hvilken klasse der skal have hvilket ansvar @larman2004.
Afsnittet viser principperne med opret event i processing-serveren, som klasserne er vist i @fig:c4-processing, og slutter med de steder, hvor designet bryder dem.

=== SOLID <solid>

- *Single Responsibility.* Hver klasse har én grund til at ændre sig. `EventsController` oversætter kun mellem HTTP og use-casen, `EventService` styrer forløbet, `Event` holder reglerne, og `EfEventRepository` gemmer eventet. En ændring af databasen rører derfor kun repository'et.
- *Open/Closed.* `EventService` kan bruges med nye implementeringer af sine porte uden at blive ændret. `EfEventRepository` og `InMemoryEventRepository` implementerer `IEventRepository`, og `RabbitMqEventChangePublisher` og `LoggingEventChangePublisher` implementerer `IEventChangePublisher`, så den samme service kører med main-db, i hukommelsen og uden RabbitMQ.
- *Liskov Substitution.* Implementeringerne kan bruges i hinandens sted, fordi porten beskriver, hvad de lover. `IEventChangePublisher` må fx ikke kaste en exception, da eventet allerede er gemt, når det publiceres. Er RabbitMQ nede, logger `RabbitMqEventChangePublisher` derfor fejlen ligesom `LoggingEventChangePublisher`, og `EventService` opfører sig ens med begge.
- *Interface Segregation.* Portene er delt efter use-case: `ManageEvent` har `IEventRepository` og `IEventChangePublisher`, `MonitorEvent` har `ILiveEventMonitor`, og `RecordHistory` har `IHistoryRepository`. En service afhænger kun af portene til de use-cases, den indgår i.
- *Dependency Inversion.* `EventService` kender kun grænsefladerne. Application-laget definerer portene, og Infrastructure implementerer dem, så afhængighederne peger indad mod domænet, som afhængighedsreglen i @arkitektur kræver.

=== GRASP <grasp>

- *Information Expert.* Ansvaret ligger hos den klasse, der har oplysningerne. `Event` kender sit område og sine zoner og afgør derfor selv, om en ny zone ligger inden for området og har et unikt navn. `Boundary` afgør, om dens kanter krydser hinanden, og om et punkt eller en anden `Boundary` ligger inden for den.
- *Creator.* `EventService` opretter `Boundary` og `Event`, fordi den har de data, de skal oprettes med, direkte fra requesten.
- *Controller.* `EventService` er use-case-controller for Administrér event. Den modtager systemoperationen gemEvent fra SSD'et gennem `EventsController` og fordeler arbejdet til domænet og portene, mens `EventsController` hører til præsentationslaget og ingen regler har.
- *Pure Fabrication.* `EventService` og `EfEventRepository` findes ikke i domænemodellen. De er opfundet for at holde domæneklasserne fri for forløbsstyring og database, så domæneklasserne har høj samhørighed.
- *Indirection og Low Coupling.* Portene ligger mellem servicen og teknologien, og RabbitMQ ligger mellem de to servere, så processing-serveren ikke ved, hvem der lytter på `event-changes`.
- *Protected Variations.* Kontrakterne i `contracts/` er stabile grænseflader mellem containerne. Den ene side kan ændres indvendigt uden at påvirke den anden, så længe kontrakten holder.

=== Brud på principperne <solid-grasp-brud>

Designet følger ikke principperne alle steder.
Følgende brud er fundet i koden bag opret event, ordnet efter det princip, de bryder:

- *Single Responsibility.* `EventService` håndterer både Administrér event og Administrér zone og har dermed to grunde til at ændre sig. Det er valgt, fordi zonerne er en del af eventet og gemmes med det, så begge use-cases henter, ændrer og gemmer det samme `Event`. Bliver servicen større, bør den deles i to.
- *Interface Segregation.* Porten `IEventRepository` bruges af flere services. Den har fx metoden `DeleteEndedBeforeAsync`, som kun bruges af den daglige sletning efter 24 måneder (`DeleteExpiredHistoryService`, ID-39), men `EventService` afhænger alligevel af den. En særskilt port til sletningen ville rette det.
- *Creator.* `Event` indeholder sine zoner og burde derfor selv oprette dem, men `EventService` opretter `Zone` og giver den sit ID, før den lægges i eventet.
- *Dependency Inversion.* `EventsController` afhænger af klassen `EventService` og ikke af en grænseflade. Api-projektet er dog det yderste lag, der kender alle de andre, og controlleren testes gennem integrationstests mod hele serveren i stedet for med en fake.
- *Protected Variations.* Mønsteret har en pris: DTO'erne findes både i processing-serveren og i dashboardet, da de to solutions ikke deler kode. Kontrakterne og testene mod JSON-skemaerne holder dem ens, men en ændring skal laves to steder.
