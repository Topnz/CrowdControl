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
Positionerne sendes gennem en message queue, `positions`, fra ingestion-serveren til processing-serveren, mens ændringer af events udgives med producer-consumer på exchangen `event-changes`, så processing-serveren ikke ved, hvem der lytter.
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
    [Distribueret, heterogent system], [Syv dele på forskellige maskiner, flere programmeringssprog og tre netværksprotokoller], [Passer fuldt ud. Heterogeniteten håndteres med kontrakterne i `contracts/` og med middleware.],
    [Client-server], [Mobil-app og dashboard er klienter; serverne er også klienter af databaserne og af hinanden], [Passer, men processing-serveren sender også uopfordret til dashboardet.],
    [Remote invocation], [Request-reply over HTTP fra mobil-appen og dashboardet], [Passer, hvor en klient venter på et svar.],
    [Indirekte kommunikation], [Message queue `positions` og producer-consumer på `event-changes`], [Passer mellem serverne og giver afkobling i rum og tid.],
    [Mobil kode], [Dashboardet som WebAssembly og mobil-appen som HTML og JavaScript], [Passer. Begge hentes fra en server og kører i browseren.],
    [Lagdeling og 3-tier], [Platform, middleware og applikation; præsentation, logik og data], [Passer i grove træk, men dashboardet er ikke en tynd klient.],
    [Proxy], [`HttpEventsApi` bag `IEventsApi` i dashboardet], [Passer og føres videre som ports & adapters inde i containerne.],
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
Der er tegnet fire komponentdiagrammer: ét for hver server og to for dashboardet, hvor det ene viser siderne og det andet Core og Adapters.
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
  placement: auto,
  caption: [Udsnit af C3-diagrammet for ingestion-serveren med komponenterne bag opret event og Send Position.],
) <fig:c3-ingestion>

Følgende er bemærkelsesværdigt ved udsnittet i @fig:c3-ingestion:

- Opret event slutter her. `EventChangeListener` har sin egen kø, `ingestion.event-changes`, bundet til exchangen `event-changes`, og kalder `ApplyEventChangeService`, som gemmer eventet med dets zoner i event-db gennem `JdbcActiveEventRepository`. Derefter accepterer ingestion-serveren positioner til eventet (ID-23).
- Send Position begynder her. `PositionController` modtager positionen og kalder `ReceivePositionService`, som finder eventet, begrænser antallet af positioner pr. deltager med en in-memory-adapter og lader domænet afgøre, om positionen ligger inden for eventets område og tidsrum. Godkendte positioner sendes gennem `RabbitPositionPublisher` til køen `positions`.
- Dashboardets to komponentdiagrammer findes i Bilag J. Her ses proxyen fra @arkitektur: `HttpEventsApi` implementerer porten `IEventsApi`, og `FakeEventsApi` implementerer den samme port, så dashboardet kan køre uden processing-serveren.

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
- `EventService.CreateAsync(name, startTime, endTime, sendInterval, geoPoints)` er systemoperationen `gemEvent(navn, start, slut, sendeinterval, område)` fra SSD'et i @fig:ssd-opret-event, nu med kodens navne og typer.
- `Event` indeholder nul til mange `Zone` som komposition, vist med en fyldt rombe, så zonerne kun findes som en del af deres event. Det svarer til relationen contains i domænemodellen i @fig:domaenemodel.
- UML-notationen viser synligheden med + for public og - for private, operationer i grænseflader i kursiv og statiske operationer understreget, fx `EventMapping.ToDto`. Stereotyperne «ApiController», «interface» og «exception» angiver klassernes rolle.
- Udsnittet udelader pakken `Application.MonitorEvent` med `ILiveEventMonitor` og noterne om statuskoder og sletning, som findes i det fulde diagram i Bilag J.

== Kommunikation <kommunikation>

XXX Note: Kort intro: containerne taler sammen på tre måder, valgt efter behov: REST til forespørgsler, AMQP til beskeder, der må vente, og SignalR til live-opdateringer.
Opret event bruger de to første (REST fra dashboardet og AMQP til ingestion-serveren); SignalR hører til live-overblikket.

=== Remote Invocation- & Contract-Based Communication <remote-invocation>

XXX Note: Remote invocation: en container kalder en anden og venter på svar, fx dashboardets `POST /events` og ingestion-serverens `GET /events/active` ved opstart.
Contract-based: kommunikationen er beskrevet i `contracts/` før koden (contract-first), så Java- og C\#-siden kan bygges hver for sig mod fakes.
Diskutér prisen: DTO'erne findes på begge sider uden fælles kode og holdes ens af kontrakttests.

==== Kommunikationskontrakter <kontrakter>

XXX Note: `contracts/` har OpenAPI til REST (`ingestion-api.yaml`, `processing-api.yaml`), AsyncAPI til beskeder (`messaging.yaml`, `dashboard.yaml`) og JSON Schema til selve beskederne.
Vis `CreateEventRequest` og `EventCreated` som eksempel; kontrakttests på begge sider tjekker, at DTO'erne passer til skemaerne.
Ændringer i kommunikationen mellem containerne starter altid i `contracts/`.

=== Kommunikationsprotokoller <protokoller>

XXX Note: Kort intro til de tre protokoller, og hvorfor hver er valgt; detaljerne står i underafsnittene.

==== RabbitMQ/AMQP <rabbitmq>

XXX Note: Ved opret event publicerer processing-serveren `EventCreated` på topic-exchangen `event-changes` med routing key `event.created`; ingestion-serverens kø `ingestion.event-changes` lytter på `event.*`.
Positioner går den anden vej gennem køen `positions`.
Køen afkobler serverne: er ingestion-serveren nede, venter ændringen i den holdbare kø, og ved opstart henter den alle aktive events.
Det er det, der opfylder ID-23 (ændringer når ingestion-serveren inden for 30 sekunder uden genstart).

==== SignalR <signalr>

XXX Note: Afviger fra den røde tråd: SignalR bruges ikke ved opret event, men til live-overblikket.
Processing-serveren sender et snapshot (`HeatmapUpdated`) pr. aktivt event over en WebSocket, så dashboardet opdaterer antal uden at genindlæse siden (ID-17, ID-26).
Forbindelsen kræver login (token via `accessTokenFactory`) og er beskrevet i `contracts/asyncapi/dashboard.yaml`.

==== APIs <apis>

XXX Note: Systemet har to REST-API'er: ingestion-serverens (positioner og eventinfo til mobil-appen) og processing-serverens (login, events, zoner og historik til dashboardet).

===== REST/RESTful <rest>

XXX Note: Brug opret event: `POST /events` med `CreateEventRequest` giver 201 Created med `Location: /events/{eventId}`, 400 med `ValidationProblemDetails` ved ugyldige data og 401 uden login.
Ressourcer er substantiver (`/events/{eventId}/zones`), og HTTP-metoden bærer handlingen (GET, POST, PUT, DELETE).
Diskutér, hvor RESTful API'et er: stateless med token, ressourcer og statuskoder, men uden hypermedia.

===== OpenAPI <openapi>

XXX Note: `processing-api.yaml` beskriver `POST /events` med request, svar og fejl; vis et kort udsnit.
Fortæl, hvad specifikationen bruges til: kontrakten mellem dashboard og server, grundlag for kontrakttests og dokumentation.

=== Kommunikationsdiagrammer <kommunikationsdiagrammer>

XXX Note: Vis protokoldiagrammet `protocol-event-changes.puml` for opret event: `POST /events` giver 201, derefter `basic.publish` på `event-changes`, `basic.deliver` til ingestion-serveren og `basic.ack`.
Fejludfaldet (400) og ingestion-serverens `GET /events/active` ved opstart står i samme diagram.
Til Send Position passer `protocol-send-position.puml`; resten af protokollerne i bilag.

== Persistens <persistens>

XXX Note: Sammenlign Java og C\#: hver service ejer sin egen PostgreSQL-database og sine egne migrationer, og begge gemmer et område som nummererede hjørner (`corner_no`) med `ON DELETE CASCADE`.
Ingestion-serveren bruger JDBC og Flyway mod event-db, processing-serveren Entity Framework Core mod main-db.
Opret event skriver i begge: først main-db, derefter event-db, når ingestion-serveren modtager `EventCreated`.
event-db er kun en kopi af de aktive events og kører lokalt i Docker; main-db har events, zoner og historik og er hostet på Neon.

=== EER- og GR-diagrammer <eer-gr>

XXX Note: EER: Organizer, Event (naturlig nøgle navn og starttid som {PPK}), Zone (svag entitet), HistoryEntry og ZoneHistoryEntry; historikken er antal deltagere, aldrig positioner eller grid-celler.
GR: tabellerne i main-db med surrogatnøgler (fx `event_id`) og fremmednøgler; et område er nummererede hjørner (`event_perimeters`, `zone_boundaries`).
Forklar, hvorfor navn og starttid er unik (samme navn kan gå igen år efter år), og at opret event derfor afviser to events med samme navn og starttid.
Diagrammer: `docs/architecture/design/Databasediagrammer/`.

=== Cloud-baseret datapersistens <cloud>

XXX Note: main-db er hostet på Neon (PostgreSQL i skyen), så hele gruppen arbejder mod de samme data; event-db kører lokalt i Docker, fordi den kun er en kopi.
Forbindelsesstrengen ligger i user secrets, aldrig i repoet, fordi den indeholder kodeordet.
Diskutér fordele (fælles demodata, ingen opsætning) og ulemper (afhængighed af netværk og en ekstern udbyder); der gemmes kun antal, ikke persondata.

== Sekvensdiagrammer <sekvensdiagrammer>

XXX Note: Kort intro: sekvensdiagrammerne viser, hvordan klasserne samarbejder inde i systemet, modsat SSD'et, hvor systemet var én sort boks.
To eksempler: opret event (den røde tråd) og Send Position (systemets live-del); resten i bilag.

=== Opret event <sd-opret-event>

XXX Note: `sd-opret-rediger-event.puml` med fokus på opret: EventEditor.razor, HttpEventsApi, EventsController, EventService, Event, EfEventRepository, RabbitMqEventChangePublisher, RabbitMQ og ingestion-serveren.
Bemærk, hvor valideringen sker: felterne i dashboardet, DTO-attributterne, domænet (slut efter start, mindst 3 punkter, kanter krydser ikke) og EventService (sluttid i fremtiden).
Eventet får sit ID (`Guid.CreateVersion7()`) først, når det gemmes.
Sammenlign med SSD'et: gemEvent(...) svarer her til hele kæden fra siden til databasen og køen.

=== Send Position <sd-send-position>

XXX Note: `sd-send-position.puml` viser deltagerens vej fra samtykke til svar: mobil-appen henter eventet og sender `POST /positions`, og ingestion-serveren tjekker event, rate limit, område og tidsrum, før positionen publiceres til køen `positions`.
Optællingen og live-opdateringen i processing-serveren står i `sd-overvaag-zoner.puml`; opstarten i `sd-ingestion-opstart.puml` og `sd-synkroniser-aktive-events.puml`.
Vælges, fordi det viser systemets kerne, som opret event ikke dækker; bind de to sammen: positioner tages kun imod for et event, der er oprettet og nået frem til ingestion-serveren.

== Balsamiq <balsamiq>

XXX Note: Balsamiq-mockuppen er måldesignet for dashboardet (`docs/architecture/design/balsamiq/board.png`); vis skærmen Create / Edit Event ved siden af den færdige side.
Beskriv GUI'en fra en udviklers perspektiv: én side (`EventEditor.razor`) til både opret og redigér, kortet tegnet med Leaflet og de fejltekster, der står i SSD'et.
Udseendet bygger på Material Dashboard (MIT) med farve kun for betydning: grøn, gul ved 90 % og rød over kapacitet og ved destruktive handlinger.
Dashboardet er på engelsk som mockuppen, mobil-appen på dansk, fordi deltagerne er danske.

== SOLID og GRASP <solid-grasp>

XXX Note: Vis med opret event, hvor principperne følges, og nævn ærligt, hvor de brydes, som i 2. semester.
SOLID: DIP (EventService kender kun IEventRepository og IEventChangePublisher), OCP (EF Core, in-memory og fakes kan skiftes uden at ændre servicen), SRP (EventsController oversætter kun HTTP) og ISP (små porte).
GRASP: Information Expert (Event og Boundary validerer sig selv), Creator (EventService opretter Event), Controller (EventService som use-case-controller), Indirection og Low Coupling (RabbitMQ mellem serverne) og Protected Variations (`contracts/`).
Find mindst ét konkret brud i koden, fx at processing-serveren samler mange ansvar, eller at DTO'erne findes to steder.
