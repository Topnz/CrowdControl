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

= Design

#lorem(10)

== C4-modellen

#lorem(10)

=== C1 - Systemkontekst

XXX Note: Diskutér arkitekturstilen ud fra tre begreber: 3-tier-arkitektur, distribueret system og microservices.
Argumentér for, hvor godt hvert begreb passer, frem for blot at påstå det.
Systemet er distribueret: det er delt i containere, der kører hver for sig og taler sammen over netværket (REST, AMQP og SignalR).
Hver service ejer sin egen database og deler kun kontrakter (`contracts/`), hvilket peger mod microservices.
Kæden dashboard, processing-server, main-db ligner til gengæld 3-tier (præsentation, logik, data).
Diagram: `docs/architecture/design/c1/c1-systemkontekst.drawio` med personerne Event-Participant og Event Holder.

=== C2 - Containere

XXX Note: Gennemgå containerne: dashboard (Blazor WebAssembly), ingestion-server (Java, Spring Boot), processing-server (C\#, ASP.NET Core) og mobil-appen (HTML og JavaScript, serveret af ingestion-serveren).
C2 har også RabbitMQ, event-db (ingestion-serverens kopi af de aktive events) og main-db (processing-serverens database, hostet på Neon), så de bør med.
Hvem der taler med hvem, og med hvilken protokol, står i tabellen i `CLAUDE.md` (afsnit 1).
Diagram: `docs/architecture/design/c2/c2-containere.drawio`.

=== C3 - Komponenter

XXX Note: Vis modulopbygningen i hver container, cirka 30 komponenter i alt.
Containerne er bygget som ports & adapters: domæne og application kender ingen frameworks, og hver adapter (RabbitMQ, database, REST, statisk indhold, UI) er sit eget Maven-modul eller .NET-projekt, så afhængighedsreglen håndhæves af byggesystemet.
Diagrammer: `c3-ingestion-server.drawio`, `c3-processing-server.drawio` og `c3-dashboard.drawio` i `docs/architecture/design/c3/`.
Kortet i dashboardet er Leaflet med kortfliser fra OpenStreetMap (`map.js`), ikke Google Maps API.

=== C4 & UML - Kode

XXX Note: Vis 1 til 3 moduler på kodeniveau.
AMQP er et godt valg, fordi begge ender allerede er tegnet: `c4-ingestion-modtag-position.drawio` viser vejen fra `POST /positions` til `RabbitPositionPublisher`, og `c4-processing-aggregering.drawio` viser `RabbitMqPositionConsumer` og aggregeringen til grid-celler.
Det tredje C4-diagram er `c4-processing-opret-zone.drawio`; alle ligger i `docs/architecture/design/c4/`.
Klassediagrammet for hele systemet er `docs/architecture/design/klassediagram/klassediagram-system.puml`.

== Kommunikation

#lorem(10)

=== Remote Invocation- & Contract-Based Communication

#lorem(10)

==== Kommunikationskontrakter

#lorem(10)

=== Kommunikationsprotokoller

#lorem(10)

==== RabbitMQ/AMQP

#lorem(10)

==== SignalR

#lorem(10)

==== APIs

#lorem(10)

===== REST/RESTful

#lorem(10)

===== OpenAPI

#lorem(10)

=== Kommunikationsdiagrammer

#lorem(10)

== Persistens

XXX Note: Sammenlign Java og C\#.
Ligheder: hver service ejer sin egen PostgreSQL-database og sine egne migrationer, og begge gemmer et område som nummererede hjørner (`corner_no`) og sletter et events hjørner og zoner med `ON DELETE CASCADE`.
Forskelle: ingestion-serveren bruger JDBC og Flyway mod event-db (`adapter-persistence-jdbc`, `V1__create_active_events.sql`), mens processing-serveren bruger Entity Framework Core med migrations mod main-db (`Infrastructure.Persistence`, hvor persistence records som `EventRecord` mappes til domænet).
event-db er kun en kopi af de aktive events og kører altid lokalt i docker; main-db har events, zoner og historik og er hostet på Neon (næste afsnit om cloud).

=== EER- og GR-diagrammer

#lorem(10)

=== Cloud-baseret datapersistens

#lorem(10)

== Sekvensdiagrammer

#lorem(10)

=== Send Position

#lorem(10)

== Balsamiq

#lorem(10)

== SOLID og GRASP

#lorem(10)
