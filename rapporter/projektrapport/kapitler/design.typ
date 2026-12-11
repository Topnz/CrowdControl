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

XXX Note: Kort intro: designet omsætter analysen til et distribueret system med fem containere og to databaser.
Kapitlet følger opret event gennem arkitekturen, C4-niveauerne, kommunikationen og persistensen; Send Position bruges, hvor systemets live-del skal vises.
Opbygning: arkitektur, C4, kommunikation, persistens, sekvensdiagrammer, GUI og designprincipper.

Designet tager udgangspunkt i domænemodellen i @fig:domaenemodel, som er analysens slutpunkt.
Begreberne Event, Zone, Boundary, GeoPoint, Organizer og HistoryEntry går igen som klasser i processing-serverens domænelag og som entiteter i EER-diagrammet i @eer-gr.
Enkelte begreber har ændret sig undervejs, fordi forståelsen af systemet er blevet bedre:

- Position findes kun i ingestion-serverens domænelag, hvor positionerne kontrolleres, og Participant findes kun som et `sessionId` under optællingen, da hverken positioner eller deltagere gemmes.
- PastEvent er ikke et selvstændigt begreb, men et Event, hvis sluttid er passeret.
- HistoryEntry er delt i HistoryEntry og ZoneHistoryEntry, så historikken for eventet og for zonerne gemmes hver for sig.

== Arkitektur <arkitektur>

XXX Note: Diskutér, hvor godt tre begreber passer, frem for blot at påstå dem: microservices, heterogent (distribueret) system og 3-tier.
Heterogent: containerne kører hver for sig, er skrevet i Java, C\# og JavaScript og taler sammen med REST, AMQP og SignalR.
Microservices: hver service ejer sin database og deler kun kontrakter (`contracts/`), men processing-serveren samler login, events, zoner, optælling og historik, så det er få, grove services.
3-tier: dashboard, processing-server og main-db svarer til præsentation, logik og data; inde i hver container er arkitekturen ports & adapters med afhængighedsreglen håndhævet af byggesystemet.
Opret event viser det hele: dashboard, processing-server og main-db, og videre over RabbitMQ til ingestion-serveren og event-db.

== C4-modellen <c4-modellen>

XXX Note: Kort om C4: fire niveauer, der zoomer ind fra systemet som helhed til koden.
C1–C3 er tegnet i draw.io og C4 i Astah som UML-klassediagrammer; alle ligger i `docs/architecture/design/`.

=== C1 - Systemkontekst <c1>

XXX Note: Vis systemet som én boks med personerne og de systemer, det taler med.
Personerne Event-Participant og Event Holder svarer til aktørerne Deltager og Arrangør fra analysen.
Diagram: `docs/architecture/design/c1/c1-systemkontekst.drawio`.

=== C2 - Containere <c2>

XXX Note: Gennemgå containerne: dashboard (Blazor WebAssembly), ingestion-server (Java, Spring Boot), processing-server (C\#, ASP.NET Core) og mobil-appen (HTML og JavaScript, serveret af ingestion-serveren).
C2 har også RabbitMQ, event-db (ingestion-serverens kopi af de aktive events) og main-db (processing-serverens database, hostet på Neon).
Følg opret event på diagrammet: dashboard til processing-server og main-db, derefter RabbitMQ til ingestion-server og event-db.
Diagram: `docs/architecture/design/c2/c2-containere.drawio`.

=== C3 - Komponenter <c3>

XXX Note: Vis modulopbygningen i hver container, cirka 30 komponenter i alt.
Containerne er bygget som ports & adapters: domæne og application kender ingen frameworks, og hver adapter (RabbitMQ, database, REST, statisk indhold, UI) er sit eget Maven-modul eller .NET-projekt.
Fremhæv komponenterne bag opret event i processing-serveren: Api (EventsController), Application (ManageEvent), Domain og adapterne til persistens og RabbitMQ.
Kortet i dashboardet er Leaflet med kortfliser fra OpenStreetMap (`map.js`), ikke Google Maps API.
Diagrammer: `c3-ingestion-server.drawio`, `c3-processing-server.drawio`, `c3-dashboard-ui.drawio` og `c3-dashboard-core-adapters.drawio` i `docs/architecture/design/c3/`.

=== C4 & UML - Kode <c4>

XXX Note: Vis ét til to moduler på kodeniveau som UML-klassediagrammer tegnet i Astah.
Rød tråd: `c4-processing-administrer-event.asta` viser Administrér event i processing-serveren: controller, service, domæne og porte med adaptere.
Til Send Position passer `c4-ingestion-modtag-position.asta` (fra `POST /positions` til RabbitMQ).
Klassediagrammerne for hele systemet, delt op pr. container og lag (`klassediagram-*.puml` og `class-diagram.asta`, som holdes ens), ligger i bilag.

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
