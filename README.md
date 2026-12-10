# CrowdControl

CrowdControl gives the organizer of an event, such as a festival, a live overview of where the participants are. Participants who consent share their position from their phone, without any name or account. The organizer sees in a dashboard how many participants are in the event area and in each zone (for example a stage), is warned when a zone reaches 90 % of its capacity, and can look back at the counts after the event. Only counts are stored, never the positions themselves, and they are deleted after 24 months.

## Contents

- [About the project](#about-the-project)
- [System overview](#system-overview)
- [Repository map](#repository-map)
- [Running it](#running-it)
  - [Quick look: the dashboard with fake data](#quick-look-the-dashboard-with-fake-data)
  - [The whole system on one machine](#the-whole-system-on-one-machine)
  - [Data modes: real, sim and fake](#data-modes-real-sim-and-fake)
  - [Tests](#tests)

## About the project

CrowdControl is group 1's project in SEP3, "Semesterprojekt: Heterogene Systemer", on the 3rd semester of Software Engineering at VIA University College, autumn 2026. The task was to build a heterogeneous, distributed system: several parts written in Java and C# that run on their own and talk to each other over more than one network protocol.

CrowdControl is our answer to that task. A Java server receives the participants' positions, a C# server counts them and keeps the history, and a C# dashboard shows the organizer the result live. The analysis, design and the reasons behind our choices are in the project report. This README explains where things are in the code and how to start the system.

## System overview

| Part | Technology | Role |
|---|---|---|
| Mobile app | HTML, CSS, JavaScript | The participant's consent and position sharing |
| Ingestion server | Java 21, Spring Boot | Receives and validates positions; serves the mobile app |
| Processing server | C#, ASP.NET Core | Sign-in, events, zones, live counts and history |
| Dashboard | C#, Blazor WebAssembly | The organizer's live overview and administration |
| RabbitMQ | | Positions and event changes between Java and C# |
| Event database, main database | PostgreSQL | One database per server |

The parts talk over REST, AMQP (RabbitMQ) and SignalR. The contracts between them are in [`contracts/`](contracts/), and the diagrams (in Danish) are in [`docs/architecture/`](docs/architecture/).

## Repository map

| Folder | Content |
|---|---|
| [`contracts/`](contracts/) | OpenAPI, AsyncAPI and JSON Schema contracts between the containers |
| [`ingestion-server/`](ingestion-server/) | Java, Maven multi-module: `domain`, `application`, one module per adapter, and `bootstrap`, the main module that holds the Spring Boot application, wires the others together and is the one that is started |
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
   # Ingestion server (port 8080), started through its main module bootstrap; on Windows use .\mvnw.cmd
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

### Data modes: real, sim and fake

The dashboard's address chooses where its data comes from, so each part can be shown without starting all of it. The choice is remembered in the browser until another one is given.

| Address | Events and zones | Live counts | Needs |
|---|---|---|---|
| http://localhost:5111/?feed=real | From the processing server | From real positions (phones or the participant simulator) | The whole system |
| http://localhost:5111/?feed=sim | From the processing server | Made up in the dashboard for the open event | Only the processing server |
| http://localhost:5111/?feed=fake | Made up in the dashboard | Made up in the dashboard | Nothing; any password signs in as `organizer` |

### Tests

```bash
dotnet test processing-server/CrowdControl.Processing.sln
dotnet test dashboard/CrowdControl.Dashboard.sln
cd ingestion-server && ./mvnw clean verify    # needs Docker (Testcontainers)
```

The manual system tests are in [`docs/architecture/test/`](docs/architecture/test/).
