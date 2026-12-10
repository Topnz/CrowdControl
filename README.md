# CrowdControl

CrowdControl gives the organizer of an event, such as a festival, a live overview of where the participants are. Participants who consent share their position from their phone, without any name or account. The organizer sees in a dashboard how many participants are in the event area and in each zone (for example a stage), is warned when a zone reaches 90 % of its capacity, and can look back at the counts after the event. Only counts are stored, never the positions themselves, and they are deleted after 24 months.

## Project facts

- **Group:** Group 1
- **Supervisors:** Jan Munch Pedersen (JPA) and Troels Mortensen (TRMO)
- **Method:** Scrum sprints within the Unified Process; user stories and sprints in Jira
- **Reports:** the project report and the process report (Danish, written in Typst) are in [`rapporter/`](rapporter/README.md) and are built to PDF by GitHub Actions

## Contents

- [Project facts](#project-facts)
- [About the project](#about-the-project)
- [System overview](#system-overview)
- [Repository map](#repository-map)
- [Running it](#running-it)
  - [Quick look: the dashboard with fake data](#quick-look-the-dashboard-with-fake-data)
  - [The whole system on one machine](#the-whole-system-on-one-machine)
  - [Tests](#tests)

## About the project

CrowdControl is the semester project of group 1 in **SEP3, "Semesterprojekt: Heterogene Systemer"**, Software Engineering, 3rd semester, VIA University College, autumn 2026. The course asks for a distributed, heterogeneous system built in Java and C# with several network protocols. The analysis, design and the reasoning behind them are in the project report; this README is a guide to the code and how to run it.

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
