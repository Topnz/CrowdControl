# CrowdControl

CrowdControl gives the organizer of an event, such as a festival, a live overview of where the participants are. Participants who consent share their position from their phone, without any name or account. The organizer sees in a dashboard how many participants are in the event area and in each zone (for example a stage), is warned when a zone reaches 90 % of its capacity, and can look back at the counts after the event. Only counts are stored, never the positions themselves, and they are deleted after 24 months.

## Contents

- [About the project](#about-the-project)
- [Problem and solution](#problem-and-solution)
- [Architecture](#architecture)
  - [Containers](#containers)
  - [Communication](#communication)
  - [Design principles](#design-principles)
- [Repository map](#repository-map)
- [Running it](#running-it)
  - [Quick look: the dashboard with fake data](#quick-look-the-dashboard-with-fake-data)
  - [The whole system on one machine](#the-whole-system-on-one-machine)
  - [Tests](#tests)

## About the project

CrowdControl is the semester project of group CrowdControl in **SEP3, "Semesterprojekt: Heterogene Systemer"**, Software Engineering, 3rd semester, VIA University College, autumn 2026. The course asks for a distributed, heterogeneous system built in Java and C# with several network protocols, analysed and designed with the C4 model and UML, and developed with a well-defined method.

| | |
|---|---|
| Group | Alexander Sejer Vilhelmsen, Oscar Holm Nielsen, Peter Christian Schjermer Egeberg, Tobias Elkjær Flugt |
| Supervisors | Jan Munch Pedersen (JPA), Troels Mortensen (TRMO) |
| Method | Scrum sprints within the Unified Process; user stories and sprints in Jira |
| Reports | The project report and the process report (Danish, written in Typst) are in [`rapporter/`](rapporter/README.md) and are built to PDF by GitHub Actions |

## Problem and solution

At large events the organizer has little overview of how the crowd is spread out, so crowded areas are noticed late. CrowdControl lets participants share their position voluntarily and turns those positions into participant counts that the organizer can act on.

There are two actors:

- **Participant:** opens the mobile web app from a link, reads what is shared and for how long it is kept, and gives active consent. The phone then sends its position at the event's send interval with a random session ID, until the participant presses stop or the event ends.
- **Organizer:** signs in to the dashboard, creates events with an area and a send interval, draws zones with an optional capacity, follows the counts live and looks at the history of past events.

The requirements are written as user stories grouped into seven use cases (UC1–UC7), one per epic. Stories, acceptance criteria and use case summaries are in [`docs/architecture/analyse/krav/user-stories.md`](docs/architecture/analyse/krav/user-stories.md).

| Use case | Actor |
|---|---|
| UC1 Manage consent and privacy | Participant |
| UC2 Share position | Participant |
| UC3 Manage event | Organizer |
| UC4 Manage zone | Organizer |
| UC5 Monitor event | Organizer |
| UC6 View history (and automatic deletion after 24 months) | Organizer, system |
| UC7 Sign in and manage account | Organizer |

Privacy is part of the design: sharing needs active consent, the phone is identified only by a random session ID, positions outside the event's area and time are rejected at the door, raw positions are never written to a database, and history is deleted automatically after 24 months.

## Architecture

The diagrams are in Danish and are in [`docs/architecture/design/`](docs/architecture/design/): C1 (system context), C2 (containers), C3 (components of each server and the dashboard), C4 (code, as UML class diagrams per use case), the full class diagram, sequence diagrams, communication protocols, and the EER and relational database diagrams. System sequence diagrams are in [`docs/architecture/analyse/ssd/`](docs/architecture/analyse/ssd/). The reasoning behind the larger decisions is in [`docs/architecture/decisions.md`](docs/architecture/decisions.md).

### Containers

| Container | Technology | Responsibility |
|---|---|---|
| Mobile app | HTML, CSS and JavaScript in the phone's browser | Consent; reads the position with the Geolocation API and sends it at the event's interval |
| Ingestion server | Java 21, Spring Boot | Receives positions, rejects those outside an active event's area and time span, rate-limits each phone, and passes the rest on. Serves the mobile app |
| Event database | PostgreSQL | Ingestion's copy of the active events |
| Message broker | RabbitMQ | Positions from Java to C#, and event changes from C# to Java |
| Processing server | C#, ASP.NET Core | Sign-in, events and zones, live counting, history. REST and SignalR |
| Main database | PostgreSQL (EF Core) | Organizer, events, zones and history |
| Dashboard | C#, Blazor WebAssembly | The organizer's live overview and administration of events and zones |

### Communication

| From → to | What | Protocol |
|---|---|---|
| Mobile app → ingestion | Positions; the event's send interval and end time | REST, JSON over HTTPS |
| Ingestion → processing (via RabbitMQ) | Accepted positions | AMQP |
| Processing → ingestion (via RabbitMQ) | Events created, changed and deleted | AMQP |
| Ingestion → processing | The active events at startup | REST, JSON |
| Dashboard → processing | Sign-in, events, zones, history | REST, JSON, JWT bearer token |
| Processing → dashboard | Live counts | SignalR (WebSocket) |
| Ingestion → event database | Active events | JDBC, SQL |
| Processing → main database | Everything the processing server stores | EF Core, SQL |

### Design principles

- **Contract first.** Everything that crosses a container boundary is described in [`contracts/`](contracts/) before it is built: OpenAPI for REST, AsyncAPI for RabbitMQ and SignalR, and JSON Schema for each message. Java and C# share no code; the C# sides test their DTOs against the schemas.
- **Ports and adapters (dependency inversion).** Each server has a domain and an application layer without framework dependencies, ports defined by the application layer, and one adapter per technology (REST, RabbitMQ, database). All dependencies point inwards, and the build (Maven modules, .NET project references) enforces it. Every external dependency has a fake, so each part can be developed and run on its own.
- **Each service owns its database** and its migrations: Flyway in Java, EF Core in C#.
- **Counting in one place.** The processing server decides which zones a position lies in and counts distinct participants, both live and for history.

## Repository map

| Folder | Content |
|---|---|
| [`contracts/`](contracts/) | OpenAPI, AsyncAPI and JSON Schema contracts between the containers |
| [`ingestion-server/`](ingestion-server/) | Java, Maven multi-module (`domain`, `application`, one module per adapter, `bootstrap`) |
| [`processing-server/`](processing-server/) | C# solution: `Domain`, `Application`, `Infrastructure.Persistence`, `Infrastructure.Messaging`, `Api`, and tests |
| [`dashboard/`](dashboard/) | C# Blazor WebAssembly solution: `Core`, `Adapters`, `Dashboard` |
| [`mobile-app/`](mobile-app/) | The participants' web app, served by the ingestion server |
| [`tools/participant-simulator/`](tools/participant-simulator/) | A console app that plays hundreds of phones, for testing the whole system |
| [`docs/architecture/analyse/`](docs/architecture/analyse/) | User stories, use cases and system sequence diagrams |
| [`docs/architecture/design/`](docs/architecture/design/) | C1–C4, class, sequence, protocol and database diagrams, and the Balsamiq mockup |
| [`docs/architecture/test/`](docs/architecture/test/) | Written system tests for the user stories |
| [`docs/development.md`](docs/development.md) | The developer guide: IDE run configurations, LAN mode, hosted database, simulator, troubleshooting |
| [`rapporter/`](rapporter/) | Project and process report |
| `docker-compose.yml` | RabbitMQ, main database and event database for local runs |

## Running it

Everything below runs from a terminal at the repository root. The team uses shared run configurations in IntelliJ, Rider and VS Code instead; they, LAN mode (phones on the same network) and troubleshooting are described in [`docs/development.md`](docs/development.md).

### Quick look: the dashboard with fake data

Needs only the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```bash
dotnet run --project dashboard/src/CrowdControl.Dashboard --launch-profile offline
```

Open http://localhost:5111/?feed=fake and sign in as `organizer` with any password. The dashboard then uses built-in fake data (a made-up festival with five stages as zones, and events that are upcoming, running and ended) instead of the servers.

### The whole system on one machine

Needs the .NET 10 SDK, Java 21 (JDK) and Docker.

1. **Set the organizer account and the token key** (once; stored in .NET user secrets, never in git):

   ```bash
   dotnet user-secrets set "Organizer:Accounts:0:Username" "organizer" --project processing-server/src/CrowdControl.Api
   dotnet user-secrets set "Organizer:Accounts:0:InitialPassword" "<a password of your own>" --project processing-server/src/CrowdControl.Api
   dotnet user-secrets set "Jwt:SigningKey" "<at least 32 random characters>" --project processing-server/src/CrowdControl.Api
   ```

2. **Start RabbitMQ and the two databases:**

   ```bash
   docker compose up -d
   ```

3. **Start the three applications**, each in its own terminal from the repository root:

   ```bash
   # Ingestion server (port 8080); on Windows use .\mvnw.cmd
   cd ingestion-server && ./mvnw -pl bootstrap -am spring-boot:run -Dspring-boot.run.profiles=lokal

   # Processing server (port 5262)
   dotnet run --project processing-server/src/CrowdControl.Api --launch-profile lokal

   # Dashboard (port 5111)
   dotnet run --project dashboard/src/CrowdControl.Dashboard --launch-profile lokal
   ```

   The first start of the processing server creates the tables and fills the empty main database with demo events, some of them running.

4. **Open the dashboard** at http://localhost:5111 and sign in as `organizer` with the password from step 1. The dashboard reminds you to change it on Settings.

5. **Make participants move.** The participant simulator creates a festival and lets 200 simulated phones send positions through the whole chain (ingestion, RabbitMQ, processing, dashboard). It signs in as `organizer` and asks for the password, or reads it from `CROWDCONTROL_PASSWORD`:

   ```bash
   dotnet run --project tools/participant-simulator/src/CrowdControl.Simulator
   ```

   The festival appears under Active Events with live counts per zone. Stop it with Ctrl+C; it deletes the festival again (`-- --help` lists the options, e.g. `-- --keep`). The mobile app itself is at the link the ingestion server prints at startup; a real phone needs HTTPS for its location, which LAN mode provides (see the developer guide).

Stop everything with Ctrl+C in each terminal and `docker compose down`.

### Tests

```bash
dotnet test processing-server/CrowdControl.Processing.sln
dotnet test dashboard/CrowdControl.Dashboard.sln
cd ingestion-server && ./mvnw clean verify    # needs Docker (Testcontainers)
```

The manual system tests are in [`docs/architecture/test/`](docs/architecture/test/).
