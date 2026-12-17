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

Implementeringen vises med udvalgte stykker kode, mest fra opret event, der er rapportens gennemgående eksempel.
Systemet er skrevet i tre sprog: ingestion-serveren i Java 21 med Spring Boot, processing-serveren og dashboardet i C\# med ASP.NET Core og Blazor, og mobil-appen i JavaScript uden frameworks.
Først beskrives de principper, koden er skrevet efter, i @implementeringsprincipper.
Derefter følger mobil-appen i @mobile-app, valideringen af data i @datavalidering, kommunikationen gennem RabbitMQ i @koebaseret-kommunikation, dashboardet i @blazor og persistensen med Entity Framework Core i @ef-core.
Den fulde kildekode findes i Bilag P.

== Implementeringsprincipper <implementeringsprincipper>

Ud over SOLID og GRASP fra @solid-grasp er koden skrevet efter fire principper, der handler om de enkelte klasser og metoder.
Hvert princip vises med et eksempel fra opret event, og afsnittet slutter med de steder, hvor koden ikke følger dem.

*Law of Demeter.*
Et objekt bør kun kalde metoder på sig selv, sine felter, sine parametre og de objekter, det selv opretter, og ikke række gennem ét objekt for at nå et andet @lieberherr1989.
`EventsController` taler kun med `EventService`, og `EventService` taler kun med sine porte og det `Event`, den arbejder på.
Når en zone tilføjes, kalder servicen derfor `existingEvent.AddZone(zone)` og lader eventet selv kontrollere, at zonen ligger inden for området og har et unikt navn, i stedet for at hente eventets område og zoner og kontrollere dem selv.

*Curly's Law.*
En variabel, en klasse eller en mappe skal betyde én ting og kun én ting @atwood2007.
I processing-serverens application-lag har hver use-case sin egen mappe med sin service og sine porte: `ManageEvent`, `MonitorEvent`, `RecordHistory`, `SignIn` og `ViewHistory`.
Koden bag opret event findes derfor i `ManageEvent`, og en ændring af den rører ikke historikken eller login.

*Don't Repeat Yourself (DRY).*
Hver viden skal have én entydig repræsentation i systemet @hunt1999.
@fig:kode-event-validate viser, at reglerne for et event står ét sted, i `Event.Validate`, som både konstruktøren og `Update` kalder, så opret og redigér altid validerer ens.
På samme måde bruges `Boundary` både til eventets område og til zonerne, så reglerne for et polygon, fx at kanterne ikke må krydse hinanden, kun findes én gang i processing-serveren.

#figure(
  ```cs
  public Event(string name, DateTime startTime, DateTime endTime,
      int sendInterval, Boundary perimeter)
  {
      Validate(name, startTime, endTime, sendInterval, perimeter);
      ...
  }

  public void Update(string name, DateTime startTime, DateTime endTime,
      int sendInterval, Boundary perimeter)
  {
      Validate(name, startTime, endTime, sendInterval, perimeter);
      ...
  }

  private static void Validate(string name, DateTime startTime, DateTime endTime,
      int sendInterval, Boundary perimeter)
  {
      ...
      if (endTime <= startTime)
      {
          throw new ArgumentException("End time must be after start time",
              nameof(endTime));
      }
      ...
  }
  ```,
  caption: [Forkortet udsnit af `Event.cs`: konstruktøren og `Update` bruger den samme validering.],
) <fig:kode-event-validate>

*Keep It Simple, Stupid (KISS).*
Den enkleste løsning, der opfylder kravene, foretrækkes.
Områderne gemmes som nummererede hjørner i almindelige tabeller, som @fig:kode-event-perimeters viser, i stedet for som geometri med PostgreSQL-udvidelsen PostGIS.
Om et punkt ligger i et område, afgøres i domænet af `Boundary.Contains`, som kan unit-testes uden en database.
Det er nok, fordi et event kun har få zoner, og ingen forespørgsel skal finde events ud fra en position, da telefonen sender eventets ID med.

#figure(
  ```sql
  CREATE TABLE event_perimeters (
      event_id  uuid             NOT NULL REFERENCES events (id) ON DELETE CASCADE,
      corner_no integer          NOT NULL,
      latitude  double precision NOT NULL,
      longitude double precision NOT NULL,
      PRIMARY KEY (event_id, corner_no)
  );
  ```,
  caption: [Udsnit af ingestion-serverens migration `V1__create_active_events.sql`: eventets område som nummererede hjørner.],
) <fig:kode-event-perimeters>

*Omvendt afhængighed (Dependency Inversion)*
Moduler på højt niveau må ikke afhænge af moduler på lavt niveau; begge skal afhænge af abstraktioner @martin2003.
Application-laget indeholder use-casene, fx opret event, og definerer de porte, de har brug for, såsom `IEventRepository`, mens adapterne udenfor implementerer dem med databasen og RabbitMQ.
Reglen fra @arkitektur om, at alle afhængigheder peger indad mod domænet, er ikke kun en aftale, men håndhæves af Maven.
@fig:kode-application-pom viser, at ingestion-serverens application-modul kun afhænger af domain-modulet, så en service, der importerer fx Spring eller JDBC, ikke kan oversættes.
På samme måde refererer processing-serverens `CrowdControl.Application.csproj` kun til `CrowdControl.Domain`, og domænet refererer ikke til noget.

#figure(
  ```xml
  <dependencies>
      <dependency>
          <groupId>dk.crowdcontrol</groupId>
          <artifactId>domain</artifactId>
      </dependency>
      <dependency>
          <groupId>org.junit.jupiter</groupId>
          <artifactId>junit-jupiter</artifactId>
          <scope>test</scope>
      </dependency>
  </dependencies>
  ```,
  caption: [Afhængighederne i ingestion-serverens `application/pom.xml`.],
) <fig:kode-application-pom>

Koden følger ikke principperne alle steder.
Følgende brud er fundet:

- *Law of Demeter.* For at svare 404 for en ukendt zone, før zonens værdier valideres, rækker `EventService.EditZoneAsync` ind i eventets zoner med `existingEvent.Zones.All(...)`. En metode på `Event`, der svarer på, om zonen findes, ville rette det.
- *Curly's Law.* `ReceivePositionService`, der tager imod positionerne fra køen, ligger med sin port direkte i application-lagets rod i stedet for i sin egen mappe som de andre use-cases.
- *DRY.* Kravet om, at sluttiden ligger i fremtiden, står både i `CreateAsync` og `EditAsync`. Desuden findes `Boundary` både i Java og i C\#, fordi begge servere skal afgøre, om en position ligger i eventets område. Det kan ikke undgås med to sprog, men de to versioner er ikke helt ens: Javas `Boundary` bruger standardbibliotekets `Path2D`, hvor et punkt præcis på kanten kan tælle som udenfor, mens processing-serveren tæller det som indenfor. Forskellen er langt mindre end en telefons nøjagtighed og er dokumenteret i koden.

Samlet set følger koden bag opret event principperne, og bruddene er små og lokale.
De to første kan rettes med få linjer, mens den dobbelte `Boundary` er en pris for, at systemet er heterogent.

== Mobil App <mobile-app>

Mobil-appen er én HTML-side med CSS og JavaScript uden frameworks eller byggeværktøj, som ingestion-serveren serverer som statisk indhold.
Den har kun det, deltageren skal bruge: information om data og opbevaring, samtykke, status og stop, som @fig:mobil-app viser.
Eventets ID står i linket, som arrangøren deler, fx `/?event=<id>`.

#figure(
  image("../billeder/impl_sharing_position_udsnit.png", width: 50%),
  caption: [Mobil-appen, mens den deler positionen.],
) <fig:mobil-app>

Når deltageren trykker "Jeg accepterer", henter appen eventet med `GET /events/{eventId}`, så den sender så ofte, som arrangøren valgte ved opret event (ID-29), og ved, hvornår eventet slutter (ID-21).
@fig:kode-app-samtykke viser, hvad der sker derefter.

#figure(
  ```js
  sessionId = crypto.randomUUID();
  endTime = eventInfo.endTime;
  showStopButton(true);
  sendPosition();
  timer = setInterval(sendPosition, eventInfo.intervalMs);
  scheduleEndTimer();
  ```,
  caption: [Udsnit af `app.js`: delingen starter efter samtykket.],
) <fig:kode-app-samtykke>

Følgende er bemærkelsesværdigt ved koden:

- `sessionId` laves tilfældigt i browseren og findes kun i hukommelsen, så det siger intet om personen og bliver nyt ved næste samtykke (ID-16, ID-18).
- `sendPosition` henter positionen med Geolocation API'ets `getCurrentPosition` og sender koordinaterne, nøjagtigheden i meter (ID-40) og tidspunktet med `POST /positions`.
- Delingen stopper ved sluttiden på to måder: `sendPosition` tjekker sluttiden før hver afsendelse, og `scheduleEndTimer` stopper delingen præcis ved sluttiden. `setTimeout` kan højst vente ca. 24 døgn, så timeren venter højst et døgn ad gangen og sætter sig selv igen.
- Geolocation API'et virker kun over HTTPS, så på telefonerne blev appen testet gennem en Cloudflare-tunnel, som ses i adresselinjen i @fig:mobil-app.
- Afviser serveren en position, fx uden for området, viser appen årsagen på dansk og bliver ved med at sende, så deltageren tælles igen, når vedkommende går ind i området.

Appen er så lille, at et framework ville tilføje mere, end det sparer.
Prisen er, at JavaScript-koden ikke har automatiske tests og kun er testet med systemtesten i Bilag Q.

== Datavalidering <datavalidering>

Opret event valideres i flere lag, som @tab:validering viser.

#figure(
  table(
    columns: (auto, 1fr, auto),
    table.header([Lag], [Kontrollerer], [Ved fejl]),
    [`EventEditor.razor`], [Navn, start og slut udfyldt, slut efter start, område tegnet], [Tekst ved feltet; intet sendes],
    [`CreateEventRequestDto`], [`[Required]` på navn, `[Range(1, ...)]` på sendeinterval, `[MinLength(3)]` på området], [400 før controlleren kaldes],
    [`EventService`], [Slut i fremtiden, da reglen kræver det aktuelle tidspunkt], [`ArgumentException`, 400],
    [`Event` og `Boundary`], [Navn, slut efter start, sendeinterval mindst 1, mindst tre hjørner, ingen krydsende kanter], [`ArgumentException`, 400],
    [main-db], [Unikt navn og starttid], [Unikt indeks, 400],
  ),
  caption: [Valideringen af opret event.],
) <tab:validering>

Dashboardet gentager de simple regler, så arrangøren får svar uden at vente på serveren, mens domænet er det eneste lag, der altid gælder, uanset hvem der kalder.
En regel, der kun findes i domænet, er, at områdets kanter ikke må krydse hinanden som en sløjfe, fordi "inden for" så ikke har en klar betydning.
@fig:kode-crossing-edges viser, at hver kant sammenlignes med alle kanter, der ikke er dens naboer.

#figure(
  ```cs
  private static bool HasCrossingEdges(List<GeoPoint> points)
  {
      int count = points.Count;
      for (int first = 0; first < count; first++)
      {
          for (int second = first + 2; second < count; second++)
          {
              if (first == 0 && second == count - 1)
              {
                  continue; // the first and the last edge are neighbours
              }
              if (SegmentsCross(points[first], points[(first + 1) % count],
                      points[second], points[(second + 1) % count]))
              {
                  return true;
              }
          }
      }
      return false;
  }
  ```,
  caption: [`Boundary.HasCrossingEdges`, let forkortet.],
) <fig:kode-crossing-edges>

En brudt regel kastes som `ArgumentException`, hvor `ParamName` er feltets navn i JSON, fx `endTime` eller `area`.
`EventsController` lægger den i en `ValidationProblemDetails` med feltet som nøgle, og dashboardet slår nøglen op og viser sin egen engelske tekst ved det rigtige felt, fx "End must be after start and in the future".

Positionerne valideres i ingestion-serveren.
@fig:kode-receive-position viser de tre kontroller i den rækkefølge, som er begrundet i @sd-send-position.
Om positionen er præcis nok (højst 50 meter, ID-40), afgøres først i processing-serveren, før den tælles.

#figure(
  ```java
  Event event = activeEventRepository.findById(eventId)
      .orElseThrow(() -> new OutsideActiveEventException(...));      // 422
  if (!rateLimiter.allow(position.getSessionId(), event.minTimeBetweenPositions()))
    throw new RateLimitExceededException();                          // 429
  FilteredPosition filteredPosition = FilteredPosition.from(event, position)
      .orElseThrow(() -> new OutsideActiveEventException(...));      // 422
  positionPublisher.publish(filteredPosition);
  ```,
  caption: [Forkortet udsnit af ingestion-serverens `ReceivePositionService.receivePosition`.],
) <fig:kode-receive-position>

Valideringen i flere lag giver hurtige svar i dashboardet og data, der altid er gyldige i domænet.
Prisen er, at nogle regler står flere steder, og at dashboardets tekster skal holdes ens med SSD'et i hånden.

== Købaseret kommunikation <koebaseret-kommunikation>

Begreberne bag RabbitMQ er beskrevet i @rabbitmq, så afsnittet viser koden, der sender et nyt event fra processing-serveren til ingestion-serveren.
@fig:kode-publish viser afsendelsen i `RabbitMqEventChangePublisher`, der kaldes, efter at eventet er gemt.

#figure(
  ```cs
  BasicProperties properties = new BasicProperties
  {
      ContentType = "application/json",
      DeliveryMode = DeliveryModes.Persistent
  };
  ...
  try
  {
      IChannel channel = await GetChannelAsync(ct);
      await channel.BasicPublishAsync(_options.EventChangesExchange, routingKey,
          mandatory: false, properties, body, ct);
  }
  catch (Exception e)
  {
      await CloseAsync();
      logger.LogError(e, "Could not publish {RoutingKey} for event {EventId}; "
          + "ingestion-server gets it at its next start", routingKey, eventId);
  }
  ```,
  caption: [Forkortet udsnit af `RabbitMqEventChangePublisher.PublishAsync`.],
) <fig:kode-publish>

Beskeden sendes som persistent, så den overlever en genstart af RabbitMQ.
Fejl kastes ikke videre: forbindelsen har en timeout på 3 sekunder, og fejlen logges, så opret event lykkes, selvom RabbitMQ er nede.
Ingestion-serveren henter så eventet ved sin næste opstart med `GET /events/active`.

På Java-siden modtager `EventChangeListener` beskeden fra køen `ingestion.event-changes`, som @fig:kode-listener viser.
Listeneren er en adapter, der kun oversætter beskeden til domænet og kalder porten `ApplyEventChangeUseCase`, som gemmer eventet i event-db.
En ugyldig besked afvises med `AmqpRejectAndDontRequeueException` og kasseres, mens andre fejl, fx at event-db er nede, forsøges igen op til fem gange med voksende pause, sat op i `application.properties`.

#figure(
  ```java
  @RabbitListener(queues = "${crowdcontrol.rabbitmq.event-changes-queue}")
  public void onMessage(Message message)
  {
    String routingKey = message.getMessageProperties().getReceivedRoutingKey();
    switch (routingKey == null ? "" : routingKey)
    {
      case CREATED, UPDATED ->
      {
        Event event = EventMessageMapper.toDomain(
            jsonMapper.readValue(message.getBody(), EventMessage.class));
        applyEventChangeUseCase.eventCreatedOrUpdated(event);
      }
      ...
    }
  }
  ```,
  caption: [Forkortet udsnit af ingestion-serverens `EventChangeListener`.],
) <fig:kode-listener>

Positionerne går den anden vej gennem køen `positions` efter samme mønster, med `RabbitPositionPublisher` i Java og `RabbitMqPositionConsumer` i C\#.
Der er bevidst ingen outbox, hvor beskeden gemmes i main-db sammen med eventet og sendes bagefter.
Det holder koden enkel, men et event, der oprettes, mens RabbitMQ er nede, når først frem til ingestion-serveren ved dens næste opstart, og i det tilfælde holdes de 30 sekunder i ID-23 ikke.

== Blazor WebAssembly <blazor>

Dashboardet er skrevet i Blazor WebAssembly, hvor C\#-koden kører i browseren, og serveres som en statisk side uden egen server.
Solutionen `dashboard/` er delt i tre projekter efter samme ports & adapters som serverne: `Dashboard.Core` med DTO'er, porte og UI-logik uden pakker, `Dashboard.Adapters` med de rigtige adaptere og en fake for hver port, og `CrowdControl.Dashboard` med siderne.

Kortet tegnes med JavaScript-biblioteket Leaflet.
`MapService` kalder `map.js` gennem JavaScript-interop med `IJSRuntime.InvokeVoidAsync`, og når arrangøren lukker et polygon, kalder `map.js` tilbage til metoden `OnPolygonCompleted`, der er markeret `[JSInvokable]`.
Live-tallene kommer gennem porten `IHeatmapFeed`, som `SignalRHeatmapFeed` implementerer.
Med parameteren `feed` i adressen, `fake`, `sim` eller `real`, vælger `Program.cs` fakes, simulerede deltagere eller de rigtige adaptere, så dashboardet kan udvikles og vises uden serverne.

Siden til opret og redigér, `EventEditor.razor`, kender kun porten `IEventsApi`, som @fig:kode-editor-create viser.
Adapteren `HttpEventsApi` sender requesten med `PostAsJsonAsync` til `POST /events` og oversætter et 400 til feltfejl.

#figure(
  ```cs
  EventDto created = await EventsApi.CreateEventAsync(new CreateEventRequestDto
  {
      Name = name.Trim(),
      StartTime = Start!.Value,
      EndTime = End!.Value,
      SendIntervalSeconds = sendInterval,
      Area = area!
  });
  Navigation.NavigateTo($"events/{created.EventId}");
  ```,
  caption: [Udsnit af `EventEditor.razor`: et nyt event oprettes gennem porten `IEventsApi`.],
) <fig:kode-editor-create>

@fig:impl-edit-event viser den færdige side, som følger mockuppen i @fig:balsamiq-create-event med få afvigelser:

- Opret og redigér er én side med ruterne `/create-event` og `/edit-event/{id}`.
- Zoner tilføjes først, når eventet er oprettet, så zonetabellen findes kun på Edit event, og Redraw er en del af Edit i tabellen.
- Knappen "Move points" i værktøjslinjen er ikke implementeret og står gråt. Den bagvedliggende logik er dog implementeret andetsteds.
- Et søgefelt til by eller postnummer er tilføjet, så kortet hurtigt kan flyttes til eventets sted.
- History vælger dag, time og tidspunkt i stedet for From og To, så arrangøren ser de gemte tidspunkter.

#figure(
  image("../billeder/impl_edit_event.png", width: 100%),
  caption: [Edit event i det færdige dashboard.],
) <fig:impl-edit-event>

Blazor gør det muligt at skrive dashboardet i samme sprog som processing-serveren, men DTO'erne kan alligevel ikke deles, fordi de to solutions er adskilte, som nævnt i @solid-grasp-brud.
Den første indlæsning er desuden tungere end en almindelig side, fordi .NET-runtimen skal hentes til browseren.

== Entity Framework Core <ef-core>

Processing-serveren gemmer i main-db med Entity Framework Core og PostgreSQL-driveren Npgsql.
Domæneklasserne kender ikke EF Core, så tabellerne er beskrevet for persistence records, som `EventRecordMapping` oversætter til og fra domænet (@persistens).
@fig:kode-event-configuration viser konfigurationen af tabellen `events`.

#figure(
  ```cs
  builder.ToTable("events");
  builder.HasKey(e => e.Id);
  builder.Property(e => e.Id).ValueGeneratedNever();
  builder.Property(e => e.Name).IsRequired();
  builder.HasIndex(e => new { e.Name, e.StartTime }).IsUnique();

  builder.HasMany(e => e.Perimeter)
      .WithOne()
      .HasForeignKey(corner => corner.EventId)
      .OnDelete(DeleteBehavior.Cascade);
  ```,
  caption: [Forkortet udsnit af `EventRecordConfiguration.Configure`.],
) <fig:kode-event-configuration>

Følgende er bemærkelsesværdigt ved konfigurationen:

- `ValueGeneratedNever` betyder, at databasen ikke laver ID'et. `EfEventRepository.SaveAsync` giver eventet et tidsordnet ID med `Guid.CreateVersion7()`, før det gemmes.
- Den naturlige nøgle fra EER-diagrammet, navn og starttid, er et unikt indeks og ikke en alternativ nøgle, fordi EF Core aldrig lader en alternativ nøgle ændre sig, mens arrangøren må redigere både navn og starttid (ID-33).
- `OnDelete(DeleteBehavior.Cascade)` gør, at hjørner, zoner og historik slettes sammen med eventet (ID-35).

Skemaet laves af migrationer, som EF Core genererer ud fra konfigurationen, og den første, `InitialGrSchema`, opretter tabellerne fra GR-diagrammet.
Api'et kører `Database.Migrate()` ved opstart, så både Neon og en lokal database altid har det nyeste skema, og testen `MainDbModelTests.Migrations_MatchTheModel` fejler, hvis konfigurationen ændres uden en ny migration.
Med `Persistence:Mode = InMemory` bruges `InMemoryEventRepository` i stedet, fx i integrationstestene.

EF Core sparer den håndskrevne SQL, som Flyway og `JdbcClient` kræver i ingestion-serveren, men persistence records giver et ekstra lag af mapping.
Det er valgt, så domænet kan holdes fri for EF Core, som afhængighedsreglen kræver.