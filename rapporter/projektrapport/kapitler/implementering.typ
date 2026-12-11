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

= Implementering <implementering>

XXX Note: Kort intro: implementeringen vises med udvalgte stykker kode, mest fra opret event, i tre sprog: Java 21 med Spring Boot, C\# med ASP.NET Core og Blazor, og JavaScript uden frameworks.
Opbygning: principper, mobil-appen, datavalidering, købaseret kommunikation, Blazor og Entity Framework Core.

== Implementeringsprincipper <implementeringsprincipper>

XXX Note: Gennemgå Law of Demeter, Curly's Law, DRY og KISS med ét kodeeksempel hver, helst fra opret event.
Eksempler: LoD (EventsController taler kun med EventService, som kun taler med sine porte), Curly's Law (én mappe og service pr. use case, `ManageEvent/`), DRY (samme `Boundary` til eventets område og zonerne) og KISS (områder som nummererede hjørner i almindelig PostgreSQL frem for PostGIS).
Afhængighedsreglen (alle pile peger indad) er et princip, som byggesystemet håndhæver med Maven-moduler og .NET-projektreferencer, ikke kun en aftale.

== Mobile App <mobile-app>

XXX Note: Ren HTML, CSS og JavaScript uden frameworks, serveret af ingestion-serveren; appen har kun samtykke, status og stop.
Rød tråd: når deltageren giver samtykke, henter appen eventets sendeinterval og sluttid med `GET /events/{eventId}`, altså de værdier, arrangøren satte ved opret event.
Vis udsnit af `app.js`: Geolocation API, `POST /positions` med et tilfældigt `sessionId` og stop ved sluttiden (timeren venter højst et døgn ad gangen, fordi `setTimeout` ikke kan vente længere).

== Datavalidering <datavalidering>

XXX Note: Vis lagene i valideringen af opret event: dashboardets felter (fx "End must be after start"), DTO-attributterne, domænet (Event og Boundary validerer sig selv) og EventService (sluttid i fremtiden).
Fejl fra domænet bliver til 400 `ValidationProblemDetails` med feltets navn, så dashboardet kan vise den rigtige tekst.
Vis kantkrydset i `Boundary.HasCrossingEdges` som eksempel på en regel, der kun kan tjekkes i domænet.
Ingestion-serveren validerer positioner i en fast rækkefølge: ukendt event (422), rate limit (429), uden for område eller tidsrum (422).

== Købaseret kommunikation <koebaseret-kommunikation>

XXX Note: Vis koden bag opret event: `RabbitMqEventChangePublisher` publicerer `EventCreated`, efter at eventet er gemt, og Java-siden modtager den i `EventChangeListener`, der kalder `ApplyEventChangeService` og gemmer eventet i event-db.
Designvalg: går RabbitMQ ned, logger processing-serveren fejlen uden at opret event fejler (3 sekunders timeout), og ingestion-serveren indhenter ved næste opstart; der er ingen outbox.
Ugyldige beskeder kasseres, og andre fejl forsøges igen fem gange.
Positioner går den anden vej gennem køen `positions`; kontrakten er `contracts/asyncapi/messaging.yaml`.

== Blazor WebAssembly <blazor>

XXX Note: Dashboardet er en selvstændig statisk side i Blazor WebAssembly (C\# i browseren) med sin egen solution i `dashboard/`, opdelt i Core (porte og UI-logik), Adapters og siderne.
Rød tråd: `EventEditor.razor` er både opret- og redigér-siden; kortet tegnes med Leaflet gennem `MapService` og JavaScript-interop (`map.js`).
Kald til Api'et går gennem porten `IEventsApi` med `HttpEventsApi` som adapter efter `processing-api.yaml`, mens live-tallene kommer over SignalR.
Under udvikling kan dashboardet køre mod fakes med `?feed=fake`, så det ikke behøver Api'et.

== Entity Framework Core <ef-core>

XXX Note: Processing-serveren gemmer i main-db med Entity Framework Core; skemaet laves af migrationer (den første er `InitialGrSchema`), som køres automatisk ved opstart.
Domænet kender ikke EF Core: `EfEventRepository` oversætter `Event` til persistence records (`EventRecords.cs`, `EventRecordMapping.cs`) og tilbage.
Ved opret event giver repository'et eventet et ID og skriver `events` og `event_perimeters` med hjørnenummer; sletning kaskaderer til zoner og historik.
`MainDbModelTests` fejler, hvis modellen ændres uden en migration.
