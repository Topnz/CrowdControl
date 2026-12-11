# CrowdControl – projektkontekst

Architecture, rules and open items for CrowdControl (SEP3). Loaded in every session, so it keeps only what still applies. The reasoning behind decisions is in `docs/architecture/decisions.md` (same section numbers); story history (steps, test runs) is not kept, it is in git and the PRs.

> **Next session – start here (updated 2026-12-11). Mention this box in the first reply of a session; update or remove items as they are done.**
>
> **Sprint 6 is done** (ID-37, 38: history, merged, §9.19; the review of all code and docs is merged too, PR #93, §9.20). **The next sprint is not known here: ask the user which stories it holds (and their Jira subtasks) before starting anything** (§10).
>
> **First in every session:** `git fetch`, merge `origin/main` into your branch, then `git log --stat <last checked>..origin/main -- processing-server/src dashboard/src ingestion-server mobile-app contracts`; for each commit that changes something a diagram describes (controllers, endpoints, services, ports, pages, components, `contracts/`, tables, RabbitMQ messages), add it to the story's list. Last checked: `e417df1` (2026-12-11); the diagrams match the code up to there.
>
> **Open items:**
> - **Jira:** sprint 4–6 stories and subtasks can go to Done (ID-20, 26; ID-34, 19, 27, 30, 31, 32, ID-230; ID-37, 38: ask for their subtasks); copy the story texts approved on 2026-12-10 (incl. ID-37 reworded, §9.19) from `user-stories.md` into Jira (`decisions.md` §9.18).
> - **Tell the team:** ID-31's AC2 no longer holds (nothing is locked, §9.17; reword it together, `user-stories.md` unchanged until then); counts are participants, not positions added up; the capacity toasts became the sidebar's circles; History has day/hour/time dropdowns instead of playback.
> - **System tests not run yet** (`docs/architecture/test/`): `system-test-id37-38.md` (with `?feed=fake` and against a real main-db), `system-test-id35-36.md`, `system-test-mobile-app.md` (ID-29 against `Ingestion – offline`).
> - **Exam demo data** (dev tool, §9.21): the user's browser test is left (History with `?feed=real`; Active Event and the sidebar with `?feed=sim`, its speed in WebAssembly). **Do not seed Neon again.**
> - **Load test** (dev tool, §9.22): the desktop runs are still to be noted in `docs/architecture/test/benchmark-pipeline.md`; the user clears the test's counts from Neon's history.
> - **Found in the review, not fixed (ask first):** the DUMMY organizer name, address and CVR in `mobile-app/index.html`; "Not implemented yet: zones on Create Event and the Move points tool" in `EventEditor.razor`.
> - **Texts that name the system's parts** ("Is the Api running?" etc., 16 places): fix later on their own branch (§10); ask which story first.
> - **Split the diagrams and polish their style** (raised 2026-12-10; branch `docs/split-diagrams`, started 2026-12-11, nothing changed yet). Measured renders (px): `klassediagram-system.puml` 6402 × 15283 (all three containers); `class-diagram.asta` processing 5536 × 5892 and dashboard 4606 × 4056 (tangled lines; ingestion 4788 × 2456 is fine); `c3-dashboard.drawio` 2724 × 1614 (27 components, long texts); `sd-send-position.puml` 3901 × 5428 (startup sync and the participant flow, 20 lifelines); `sd-rediger-zone`/`sd-opret-zone`/`sd-opret-rediger-event` about 3000–4300 wide but linear. C1/C2, the other C3s, C4, SSDs and protocols are readable.
>   **Proposal (not approved yet):** class diagrams split by container + layer (processing: Domain+Application / Infrastructure / Api; dashboard: Core / Adapters / UI; ingestion as one), each class once, same split in `.puml` and `.asta`; `sd-send-position` split into startup sync and sending a position; `c3-dashboard` shorter texts or pages vs. Core/Adapters; style polish = shorter labels and fewer crossing arrows, keeping the Astah colours (`styles/*.iuml`).
>   **Claude starts in plan mode** and changes nothing (no diagram, no file) until the user has approved the plan.
>   **Ask the user first:** which of these to split, split by layer or per use case (like `design/c4/`), whether the two class diagrams must still match one to one (or the `.puml` becomes an overview), and how far the style polish may go (layout only / shorter text / new look).
>   **Tools on the Linux machine:** PlantUML jar from Rider's plugin (§4.2); `drawio` (snap: it cannot write to `/tmp`, so export to a folder in home); Astah in `/usr/lib/astah_professional`, which needs Java 25: `PATH=/usr/lib/jvm/temurin-25-jdk-amd64/bin:$PATH astah-command.sh -image all -f <file>.asta -t png -o <dir>`.
> - Open team questions: §9.13.
>
> **Branches:** one branch per story from `main`, no stacking (§9.1; to try two together, merge them into a local branch never pushed). A story's diagrams go on its branch, or a docs branch if the code is merged. The PR names the story.
>
> **Every branch:** `dotnet build` + `dotnet test` in `processing-server/` and `dashboard/` (check the counts), render each changed diagram, run the story's system test in a browser (`docs/architecture/test/`).
>
> **Diagram rules (decided by the user 2026-12-03/04):**
> - Show only finished stories and the current sprint; nothing dashed for backlog stories.
> - For each diagram: read the code, list every difference, show the list to the user, then fix step by step. The code is the truth (if it looks wrong, say so and leave the diagram).
> - Danish text, code names in code spelling, quoted UI text in English (§10).
> - Render every changed file into the scratchpad and look at the PNG: PlantUML with `java -DPLANTUML_LIMIT_SIZE=16384 -jar <plantuml.jar> -tpng -o <scratchpad> <file>.puml` (without the flag the class diagram is cut at 4096 px; no jar? download `net.sourceforge.plantuml:plantuml-mit` from Maven Central into the scratchpad), drawio with draw.io's `-x -f png`. Commit PNGs only where the folder already has them.
> - **Astah (`.asta`)** is edited with the Astah API (a small Java program with Astah's JRE: `ProjectAccessor.open`, `TransactionManager`, `BasicModelEditor`, `save`; delete the `.asta.bak`) and rendered with `astah-command -image all`. C4 level 4 is drawn in Astah as UML class diagrams.
> - **Both class diagrams are kept and must match:** `klassediagram-system.puml` and `class-diagram.asta`.
> - **EER and GR** follow the team's notation (EER: natural keys `{PK}`/`{PPK}`; GR: keys and `{FK}` as constraints) and mirror main-db, not the code: change only what the database changed, never the notation; ask before touching keys, weak entities or multiplicities.

---

## 1. Systemet (fra C2-diagrammet)

CrowdControl viser et live overblik over, hvor deltagere befinder sig til et event (fx en festival): antal deltagere pr. zone og i eventets område.

**Aktører** (in C2: Event-Participant and Event Holder)

- **Deltager** – giver samtykke og deler sin position via mobil-appen.
- **Arrangør** – overvåger eventet og opretter events/zoner i dashboardet.

**Single-tenant:** each installation belongs to one organizer; no customers, organisations or user administration. The developers create the one organizer account (hashed password from configuration, not in the repo).

**Containere**

| Container | Teknologi | Ansvar |
|---|---|---|
| Mobile app | JavaScript, HTML (mobilbrowser) | Læser position via Geolocation API i eventets interval og sender den pseudonymt. Serveres af ingestion-server. |
| Ingestion-server | Java, Spring Boot | Modtager positioner, validerer dem mod aktive events og områder, rate-limiter og publicerer til køen. Serverer mobil-appen. |
| Event-database | PostgreSQL | Kopi af aktive events (ID, tidsrum, område, zoner). Ejes af ingestion-server; ended events are deleted hourly. |
| Message broker | RabbitMQ | Kø med positioner (Java → C#) og exchange med event-ændringer (C# → Java). |
| Processing-server | C#, ASP.NET Core | Login, events, zones, live counts (grid aggregation), history. REST + SignalR only. |
| Main Database | PostgreSQL | organizers, events, zones, history entries (§1.4). Ejes af processing-server. |
| Dashboard | C# Blazor WebAssembly | Live overview and admin of events and zones. Standalone static site (port 5111), solution `dashboard/`. |

**Kommunikation**

| Fra → Til | Hvad | Protokol |
|---|---|---|
| Mobile app → Ingestion | `GET /events/{eventId}`, `POST /positions`, statisk indhold | REST, JSON/HTTPS |
| Ingestion → Event-database | Aktive events og områder | JDBC, SQL |
| Ingestion → RabbitMQ → Processing | Positioner (`positions`-kø) | AMQP |
| Processing → RabbitMQ → Ingestion | EventCreated / EventUpdated / EventDeleted (`event-changes`) | AMQP |
| Ingestion → Processing | Aktive events ved opstart (`GET /events/active`) | REST |
| Processing → Main Database | Bruger, events, zoner, historik | EF Core, SQL |
| Processing → Dashboard | Live-opdateringer (`HeatmapUpdated`) | SignalR |
| Dashboard → Processing | `/auth/*`, `/events…`, `/events/{eventId}/history` and `…/history/peaks` (live counts come over SignalR) | REST |

**Epics** (Jira-projekt `ID`; stories, acceptkriterier og use cases i `docs/architecture/analyse/krav/user-stories.md`)

| Epic | Stories | Indhold |
|---|---|---|
| ID-5 Håndtér samtykke & privatliv | ID-14, 15, 18, 21, 22 | Aktivt samtykke; information om data og opbevaringstid; stop deling; automatisk stop ved eventets slut; vis om positionen deles. |
| ID-6 Del position | ID-16, 20, 28, 29, 40 | Pseudonym deling; antal deltagere pr. zone; arrangøren bestemmer sendeintervallet; rate limiting pr. enhed; nøjagtighed i meter. |
| ID-7 Administrér event | ID-13, 23, 24, 33, 35 | Opret/redigér/slet event; liste over kommende og aktive events; et ændret event modtager positioner inden for 30 sekunder. |
| ID-8 Administrér zone | ID-25, 26, 27, 34, 36 | Opret/redigér/slet zoner; kapacitet med notifikation ved 90 % og markering ved overskridelse; ny zone vises straks med antal. |
| ID-9 Overvåg event | ID-17, 41 | Live antal deltagere i eventets område og pr. zone uden genindlæsning; positioner uden for område og tidsrum afvises af ingestion. |
| ID-10 Se historik | ID-37, 38, 39 | Liste over afholdte events; afspil zonetal for et tidsinterval; automatisk sletning efter 24 måneder. |
| ID-11 Log ind & administrér konto | ID-19, 30, 31, 32 | Log ind (præoprettet konto, ingen adgang uden login); skift kodeord ved første login; ændre kodeord; log ud. |

Use cases UC1–UC7, one per epic (in `user-stories.md`; UC3 is fully dressed). Deltager: UC1, UC2. Arrangør: UC2 (secondary), UC3–UC7. System: UC6 (deletion after 24 months).

**Consequences for the architecture:**
- Ingestion rejects positions outside an active event's area and time span, and sends `sessionId`, the position, `accuracy` and `eventId` on.
- **Zones are handled only in processing-server** (`Boundary.Contains`). Java still sends `zoneIds` in `PositionReceived.v1` (required); C# ignores it. Removing it is a breaking change (`PositionReceived.v2`, then Java's `FilteredPosition`, `PosData`, `Event.zonesContaining`) to agree with the Java developer.
- Raw positions are never persisted; only participant counts per event and zone (§1.4), deleted after 24 months, and an event is deleted 24 months after it ended. The retention is fixed text on the consent page.

### 1.1 Begreber

| Begreb | Betydning |
|---|---|
| Event | Navn, start- og sluttid, et område (polygon) og et sendeinterval. Kommende, aktiv eller afsluttet. |
| Zone | Navngivent delområde inden for eventets område med valgfri kapacitet. Notifikation ved 90 %, markering over kapaciteten. |
| Sendeinterval | Hvor ofte mobil-appen sender positionen. Sættes pr. event. |
| Samtykke | Aktiv accept; trækkes tilbage med stop-knappen og ophører ved eventets sluttid. |
| Position | Koordinater, nøjagtighed i meter og tidspunkt, sendt med et tilfældigt session-ID. |
| Historik | Antal deltagere i eventet og zonerne over tid; slettes efter 24 måneder. |

### 1.3 Grid aggregation

The grid is the server's aggregation; the dashboard only adds the cells up into the event area's total (ID-17: counts, not a heatmap). `GridAggregator` (`Application/MonitorEvent/`): origin at the south-west corner of the area's bounding box, **fixed** cells of 0.0002° lat × 0.00035° lon (about 22 × 22 m), indices `x`/`y` (renamed to `column`/`row` only in HeatmapSnapshot v2). Zone counts do not use the grid. Changing the aggregation or the snapshot affects the contract, both DTO sets and history: agree first. Reasoning: `decisions.md` §1.3.

### 1.4 History is stored as participant counts, not grid cells (team decision)

- **`HistoryEntry`**: weak entity of `Event`; key = the event's key + `timestamp`; attribute `participantCount`.
- **`ZoneHistoryEntry`**: weak entity of `Zone`; key = the zone's key + `timestamp`; attribute `participantCount`.
- Do **not** suggest storing grid cells (`x`, `y`, `count`) or a `cell` attribute. Cells exist only in processing-server and the SignalR snapshot.
- `participantCount` = distinct participants (by `sessionId`). **`sessionId` is never persisted**; it lives only in memory while counting.

The EER and GR diagrams: `Organizer`, `Event` (natural key `name` + `startTime` as `{PPK}` in the EER), `Zone` (weak, `name {PPK}`), `HistoryEntry`, `ZoneHistoryEntry`. Surrogate keys such as `event_id` only in the GR diagram.

### 1.5 Dashboard mockup (Balsamiq)

The team's Balsamiq mockup is the **target design** (project **SEP3**, board "New board 1", <https://balsamiq.cloud/svx64zp/p4fmaj5/rA310>, readable with the Balsamiq MCP tools; export and description in `docs/architecture/design/balsamiq/`). Pages in `dashboard/src/CrowdControl.Dashboard/Pages/` follow its screens; copy its labels. Departs from it on purpose: History chooses a moment (day, hour, time) and shows the day's Peak, not From/To (ID-37, accepted by the user). Settings' read-only values (90 %, 50 m, 24 months) must match the code. Password rule: at least 10 characters.

### 1.6 Visual style: clean and minimal

`docs/architecture/design/balsamiq/material-dashboard.png` decides how it looks: light grey page, the sidebar as a floating white card, content in white cards (radius 0.5rem, thin `#e5e5e5` border), small uppercase table headers, tabular numbers. **Colour only for meaning:** green good, amber at 90 % of capacity, red over capacity and destructive actions.

- **Stylesheets** in `wwwroot/index.html`, in order: `lib/material-dashboard/css/material-dashboard.min.css` (includes Bootstrap 5.3.3; its utilities may be used, its JS not; keep `LICENSE.md`), `css/theme.css` (our look, wins), `css/app.css` (Blazor UI and page helpers).
- **`theme.css`:** tokens as `--cc-*`, components prefixed `cc-`. **Pitfall:** Material Dashboard styles bare elements, so write element defaults as `.cc-app :where(h1)`, not `:where(.cc-app) h1`.
- **Dark theme:** `wwwroot/js/theme.js` sets `data-theme`/`data-bs-theme` (system choice until picked in Settings, `localStorage` `cc-theme`). **A new colour is a token with a value in both blocks**, never a fixed colour in a rule.
- **Self-hosted fonts and icons** with their licences next to them: Inter 4.1 (SIL OFL), Material Symbols Rounded (Apache 2.0, weight 400). An icon is its name as text: `<span class="material-symbols-rounded" aria-hidden="true">add</span>`.

---

## 2. Grundprincip: Dependency Inversion

Everyone can work independently at three levels: **between containers** (contract-first in `contracts/`, each side builds against a fake of the other), **inside each container** (ports & adapters, each adapter its own module), **frontends against backends** (developed against fakes).

**Dependency rule:** all arrows point inward: `domain ← application ← adapters ← bootstrap`. `domain` depends on nothing; `application` only on `domain` and defines the ports; each adapter only on `application` plus its technology; only `bootstrap` (Java) / `Api` (C#) knows every module. Enforced by Maven modules / .NET project references. **Each service owns its database and migrations** (Java: Flyway for event-db; C#: EF Core for main-db).

---

## 3. Repo structure (monorepo)

| Folder | Content |
|---|---|
| `contracts/` | The **only** thing shared across containers: `openapi/` (`ingestion-api.yaml`, `processing-api.yaml`), `asyncapi/` (`messaging.yaml`, `dashboard.yaml`), `schemas/` (`signalr/`, `rabbitMQ/`, `rest/`, `shared/common.v1.json`) |
| `ingestion-server/` | Java 21, Spring Boot 4.1.1, Maven multi-module (§5) |
| `processing-server/` | C# solution `CrowdControl.Processing.sln` (§6) |
| `dashboard/` | C# solution `CrowdControl.Dashboard.sln`: `Core ← Adapters ← Dashboard` (§6.4) |
| `mobile-app/` | Plain HTML/JS/CSS, no build tool (§7) |
| `tools/participant-simulator/` | Dev tool, own solution (§4.1) |
| `docs/architecture/` | `analyse/` (krav, ssd), `design/` (balsamiq, c1–c4, klassediagram, sekvensdiagrammer, kommunikationsprotokol, Databasediagrammer), `test/` (system tests), `styles/`, `decisions.md` |
| root | `docker-compose.yml` (RabbitMQ, main-db 5434, event-db 5433; user/password `crowdcontrol`), `.run/`, `.vscode/`, `README.md` |

No project references between `dashboard/` and `processing-server/`: DTOs exist on both sides, kept in sync by `contracts/` and contract tests. Java adapters lie flat with the prefix `adapter-`.

---

## 4. Setup and running

- `ingestion-server/` in IntelliJ; `processing-server/` and `dashboard/` each in their own Rider window. The team develops on Windows (`.\mvnw.cmd`); this machine is Linux (`./mvnw`).
- Both C# solutions target `net10.0`: the **.NET 10 SDK** is required (SDK 9 gives `NETSDK1045`).

### 4.1 Run configurations (shared, in git; never make local ones)

Details and troubleshooting: `docs/development.md`.

| Mode | Ingestion (Spring profile) | Api (launch profile → environment) | Docker compose |
|---|---|---|---|
| `offline` | in-memory fakes, no RabbitMQ/event-db | `Offline`: no RabbitMQ (main-db still used) | No |
| `lokal` | real infrastructure, `127.0.0.1` only | `Development`, `localhost:5262` | Yes |
| `LAN` | Cloudflare quick tunnel with an HTTPS link (Geolocation needs HTTPS) | `Development`, `0.0.0.0:5262` | Yes |

- **IntelliJ:** root `.run/` (Maven `-pl bootstrap -am spring-boot:run`). **Rider:** `processing-server/.run/` and `dashboard/.run/`. **VS Code:** `.vscode/launch.json` + `tasks.json` (compounds `Alt – lokal`/`Alt – LAN`). `launchSettings.json` has only the three profiles (Api 5262, dashboard 5111). From a shell: `dotnet run --project src/CrowdControl.Api --launch-profile lokal`, same for the dashboard; start ingestion after the Api, or its startup sync fails.
- The dashboard calls the Api via `ApiBaseUrl` in `wwwroot/appsettings.json`; the Api allows its origin via CORS (`Dashboard:Origins`).
- **Data modes:** `?feed=fake` (no Api), `?feed=sim` (`SimulatedHeatmapFeed`: a crowd in every running event's real area, zones with a capacity below 90 %, around 90 %, around 100 % or over, chosen by zone ID) or `?feed=real`, remembered across navigation. Not by environment: a standalone WASM app's environment is fixed at build time.
- **Api storage:** `Persistence:Mode` = `Database` (default) or `InMemory`. Neon (§4.2) is used when `ConnectionStrings:MainDb` is set in user secrets or the environment, never in `appsettings.json`; the Api logs `main-db: host:port/database`. **Pitfall:** in `Offline`, user secrets win over environment variables. Manual requests: `Api/Auth.http` (sign in first) and `Api/Events.http`.
- **Participant simulator:** `dotnet run -c Release --project tools/participant-simulator/src/CrowdControl.Simulator -- --username organizer` (password from `CROWDCONTROL_PASSWORD` or a prompt; `-- --help` for options). Needs ingestion and the Api in `lokal`/`LAN`; unlike `?feed=sim` it goes through the whole pipeline. Uses a new "Simuleret festival" (deleted at the end unless `--keep`), `--event <id>` or every running event (`--all-running`). `--participants` phones per event (up to 300,000 in all; default auto, by the zones' capacity levels as in `?feed=sim`); phones come and go (`--no-churn`), `--bad-share` adds invalid positions. Exit 3: a check failed; 1: a server unreachable. Load test results: `docs/architecture/test/benchmark-pipeline.md` (§9.22).
- Startup links are printed by `bootstrap/…/startup/` (Java) and `Api/StartupLinks.cs`; new applications must print theirs too.

### 4.2 Developer setup

**Neon (team's main-db):** if the Api logs `localhost:5434/maindb` instead of a `….neon.tech` host, or the user asks about the database, suggest Neon. Each developer runs once, in their own terminal:

```bash
dotnet user-secrets set "ConnectionStrings:MainDb" "postgresql://<user>:<password>@<host>.neon.tech/neondb?sslmode=require&channel_binding=require" --id d0927609-eee8-4d73-90ba-85a6780428e0
```

The URL contains the password: **never** in this file, git or the chat; the user pastes it only in their own terminal (keep the quotes). Direct connection, not the pooler. Neon is shared: test data created there is seen by the team, so delete it afterwards or use a local database.

**Diagram tools:** PlantUML jar from Rider's plugin (Linux `~/.local/share/JetBrains/Rider2026.2/plantuml4idea/lib/plantuml-mit-*.jar`; Windows `%APPDATA%/JetBrains/Rider2026.2/plugins/plantuml4idea/lib/`). Astah Professional (Windows, `C:/Program Files/astah-professional`): `"$A/jre/bin/java" -Xshare:off -cp "$A/astah-api.jar;$A/astah-pro.jar" Edit.java <file>.asta`; render with `astah-command.bat -image all -f <file>.asta -t png -o <scratchpad>`.

**Machine state** (the user's Windows machine): .NET 10 SDK, Docker Desktop, Astah Professional, draw.io and `gh` are installed; no PlantUML jar or Node.js. In Git Bash, `gh` is `"/c/Program Files/GitHub CLI/gh.exe"` and `dotnet` is only on PowerShell's PATH.

**Build pitfall:** with Rider open on the solution (or after a crash), `dotnet build` can hang or fail with "Internal CLR error" and `dotnet test` run an old DLL. Run `dotnet build-server shutdown`, build with `-nodeReuse:false -p:UseSharedCompilation=false`, then `dotnet test --no-build`, and check the test count.

---

## 5. Ingestion-server (Java)

Modules: `domain`, `application`, `adapter-rest-in`, `adapter-rabbit-in`, `adapter-rabbit-out`, `adapter-persistence-jdbc` (JDBC + Flyway in `src/main/resources/db/migration/`), `adapter-processing-client`, `adapter-in-memory` (fakes for `offline`), `bootstrap`.

- The parent pom has **no** `<dependencies>` and **no** `spring-boot-maven-plugin` (only `bootstrap` has it); internal versions come from `<dependencyManagement>`. Spring Boot 4 has split starters (e.g. `spring-boot-starter-webmvc`), each with a `-test` starter.
- **Packages:** `dk.crowdcontrol.ingestion` (Application class in `bootstrap`), then `.domain`, `.application` (`.port.in`, `.port.out`, `.service`), `.adapter.rest`, `.adapter.rabbit`, `.adapter.persistence`, `.adapter.processing`, `.adapter.inmemory`. No shared packages between modules.
- **Domain:** `Event`, `Boundary`, `Zone`, `GeoPoint`, `Position`, `FilteredPosition`, `SessionId`. **In-ports:** `ReceivePositionUseCase`, `ApplyEventChangeUseCase`, `GetEventInfoUseCase`, `SyncActiveEventsUseCase`, `DeleteEndedEventsUseCase`. **Out-ports:** `PositionPublisher`, `ActiveEventRepository`, `ActiveEventSource`, `RateLimiter`.
- Services have **no** Spring annotations; they are `@Bean`s in `bootstrap` (`UseCaseConfig`). `@Profile("!offline")` real adapter, `@Profile("offline")` fake; `application-offline.properties` excludes DataSource/JDBC/Flyway/Rabbit autoconfiguration.
- `./mvnw clean verify` needs Docker (Testcontainers `postgres:17`).

---

## 6. Processing-server (C#)

Projects: `Domain`, `Application` (one folder per use case with its ports: `ManageEvent/`, `MonitorEvent/`, `RecordHistory/`, `SignIn/`, …), `Infrastructure.Persistence` (EF Core, migrations), `Infrastructure.Messaging` (RabbitMQ), `Api` (host, REST, SignalR, `Program.cs`, `Contracts/` DTOs + `ToDto()`); tests `Domain.Tests`, `Application.Tests`, `Api.IntegrationTests`.

- `Application` knows no DTOs; it returns its own model (`HeatmapSnapshot`, `GridCell`, `ZoneCount`) and the Api maps it to DTOs that match `contracts/` (contract tests).
- Each Infrastructure project has an extension method (`AddPersistence`, `AddRabbitMqMessaging`, `AddFakeMessaging`). `Offline` and `Testing` use `AddFakeMessaging`.
- Main ports: `IEventRepository` (`SaveAsync` new, `UpdateAsync` changes, `DeleteAsync`, …), `IEventChangePublisher`, `ILiveEventMonitor`, `IHistoryRepository`, `IOrganizerRepository`.
- **EF migrations:** `dotnet tool restore`, then `dotnet dotnet-ef migrations add <Name> --project src/CrowdControl.Infrastructure.Persistence --startup-project src/CrowdControl.Api`. The Api migrates at startup in Development/Offline; `MainDbModelTests` fail when a configuration changes without a migration.
- Integration tests: `ApiFactory` (`WebApplicationFactory<Program>`, environment `Testing`, `Persistence:Mode = InMemory`); use `CreateSignedInClient()`.

### 6.4 Dashboard (C#)

A client, so no domain layer.
- **`Dashboard.Core`** (no packages): `Contracts/` (DTOs after `contracts/`), `Ports/` (`IHeatmapFeed`, `IEventsApi`, `IHistoryApi`, `IAuthApi`), `State/` (UI state and pure UI logic: `EventLists`, `ZoneStatus`, `CapacityBadges`, `HistorySummary`, `SendIntervals`, `DataRetention`, …).
- **`Dashboard.Adapters`**: real adapters (`SignalRHeatmapFeed`, `HttpEventsApi`, `HttpHistoryApi`, `HttpAuthApi`, `AuthorizationMessageHandler`), `SimulatedHeatmapFeed`, and a fake per port (`FakeHeatmapFeed`, `FakeEventsApi`, `FakeHistoryApi`, `FakeAuthApi`, `FakeSmukfest`). Must run in WebAssembly.
- **`CrowdControl.Dashboard`**: Blazor WASM (Pages, Components, Layout, `Services/MapService` → `map.js`); `Program.cs` is the composition root.

A new Api call = a port in Core, a real adapter and a fake, starting in `contracts/`. No automatic page tests (no bUnit).

---

## 7. Mobile app

- Only the place where a participant consents to sharing their position; to be embedded in another system later.
- `index.html` (data and 24-month retention, consent and stop buttons, sharing status), `app.js` (`GET /events/{eventId}` on consent, then `POST /positions` at the event's interval with a pseudonymous `sessionId`; stops at the end time), `styles.css`. No frameworks, no build tool.
- `bootstrap/pom.xml` copies `mobile-app/` to `static/`, so run ingestion via Maven for the app to be served. The payload follows `contracts/openapi/ingestion-api.yaml`.

---

## 8. Git and CI

- `.run/` (both places) and `.vscode/launch.json`, `tasks.json`, `extensions.json` are in git; `dist/` must **not** be ignored (vendored libraries).
- CI path filters: `processing-server/**`, `dashboard/**`, `ingestion-server/**`, `tools/participant-simulator/**` build their own part; `contracts/**` builds all four.

---

## 9. Decisions that still apply

Short summaries; reasoning in `decisions.md` under the same number.

**Backlog to-dos (only when a story needs them, §10):**
- **Ingestion's throughput (§9.22):** four SQL queries against event-db per position (`JdbcActiveEventRepository.findById`) cap it at about 1,500 positions/s on a laptop. Proposed: active events in memory, positions sent non-persistent. Java; agree with the Java developer.
- `contracts/`: HeatmapSnapshot v2 (`eventId`, `zoneId` per zone, `level` per zone, `column`/`row`, maybe `windowSeconds`, `cells` or a direct event total; `decisions.md` §9); `zoneIds` out in `PositionReceived.v2`.
- Make acceptance criteria measurable (SMART).
- Central package management (`Directory.Packages.props` in both C# solutions).
- Open question: grid aggregation in `Domain` or `Application` (it is in `Application/MonitorEvent/`).
- Open question (ID-41): the time check trusts the phone's `timestamp`, not the server's clock.
- Dashboard: `map.fitBounds` to the data; a status instead of a crash when the Api is down.
- Validation keys in camelCase (`SystemTextJsonValidationMetadataProvider`); `HttpEventsApi` normalizes them today.
- Docker (optional): a `dashboard` service serving the published output.

### 9.1 Dashboard as its own solution
Standalone static site; the Api offers REST + SignalR only, so **login is token based** (JWT in `Authorization` and SignalR's `accessTokenFactory`). No stacked PRs.

### 9.2 Events (ID-13, ID-33)
- IDs are assigned on save (`Guid.CreateVersion7()`); `SaveAsync` new, `UpdateAsync` changes (`Event.Update` keeps ID and zones).
- The domain validates itself (`Event`, `Boundary`, `GeoPoint`); DTO attributes repeat the simple rules so the 400 names the field. "End in the future" is in `EventService`. "Active" = not ended.
- `PUT /events/{eventId}` has no `id` in the body; routes use `{eventId:guid}`.
- Validation messages are English; API keys camelCase; text a user sees is a sentence, never a key.

### 9.3 Zones (ID-25)
Numbered as the system tests cite them:
1. One zone per call: `POST`/`PUT`/`DELETE /events/{eventId}/zones[/{zoneId}]`; zones are never sent with the event.
2. Inside the area = all corners inside and no edge crossing out; touching counts as inside.
3. Zones may overlap; a participant counts in both.
4. Names unique per event, ignoring case.
5. `EventService` assigns the ID; a zone is saved as part of its event.
6. Optional `capacity` (ID-27).
7. Validation messages are English from the domain; the dashboard shows its own text per key.
8. `GET /events/{eventId}` lets the dashboard draw zones inside the area.
9. Zones are handled only in processing-server (`Boundary.Contains`).
10. Edges of an area must not cross (`Boundary`, ParamName `area`).

A missing event → 404 "Event not found".

### 9.4 main-db (EF Core)
- Tables follow the GR diagram: `organizers`, `events`, `event_perimeters`, `zones`, `zone_boundaries`, `history_entries`, `zone_history_entries`.
- The Event aggregate is stored through persistence records (`Entities/`, `EventRecordMapping`, `corner_no`); alternate keys are unique indexes; compositions cascade on delete; `UpdateAsync` syncs zone rows to the domain event.
- **ID-39:** `DeleteExpiredHistoryService` (startup and daily) deletes history older than 24 months and events that ended more than 24 months ago.
- **History is the live counts (ID-37, §9.19):** `RecordHistoryService` (ticked every second by `HistoryRecorder`) stores `LiveEventMonitor`'s counts at the event's start + k × send interval (`HistorySlots`), also 0, for the event and every zone; nothing within one window after the Api started (no false drop); a moment already stored is not stored again. `HistoryService` serves `GET /events/{eventId}/history` and `…/peaks` (`from` included, `to` not).
- **Demo data for the exam (18 January 2027, §9.21):** `MainDbSeeder` fills an **empty** main-db once (Development/Offline, `Database` mode) only with `Seed:DemoData = true` set on purpose (default `false`; e.g. `Seed__DemoData=true` for one start): Smukfest's three areas as 15 events (`Seeding/DemoCatalogue.cs`; 3 running until 21 January 2027, 2027/2028 upcoming, 2025/2026 ended) with history as the recorder stores it (`Seeding/DemoHistory.cs`, about 1.16 million rows, binary COPY).

### 9.5 Ingestion's event-db
Always local docker, never Neon; plain PostgreSQL (containment stays in the domain); areas as numbered corners; ended events deleted hourly; ingestion logs `event-db: host:port/database`.

### 9.6 Send interval and rate limit (ID-28, ID-29)
- Ingestion's `GET /events/{eventId}` → `EventInfo` (200 upcoming/running, 404 unknown/ended, 400 not a UUID); `app.js` starts sharing only after it.
- One position per device per **80 % of the send interval**; a 422 counts. Order: unknown event (422), rate limit (429), area and time (422).
- In memory (one instance); a new session ID gets a new allowance. The dashboard's 10 s minimum is not in `contracts/` or the domain (1 s).

### 9.7 Sharing stops at the end time (ID-21)
`app.js` checks the end time before each send and has an end timer. Pitfalls: `setTimeout` max 2^31 ms (`MAX_END_TIMER_MS`, a day at a time); Java sends nine decimals (`parseTime()` cuts them); an unreadable end time means sharing does not start.

### 9.8 Event changes over RabbitMQ (ID-23)
Create → `event.created`; edit, add/edit/delete zone → `event.updated` (whole event); delete → `event.deleted`. Exchange `event-changes` (topic, durable, declared by both); queue `ingestion.event-changes` (durable, `event.*`). RabbitMQ down: log, don't throw (3 s); ingestion catches up at its next start. Bad messages discarded, other errors retried 5 times.

### 9.9 Delete an event (ID-35)
`DELETE /events/{eventId}` → 204/404; cascade incl. history; any event, also ended; the dashboard asks for confirmation. Ingestion's startup sync deletes events the Api no longer returns (the demo event is kept).

### 9.10 Delete a zone (ID-36)
`DELETE /events/{eventId}/zones/{zoneId}` → 204; 404 "Event not found"/"Zone not found". Sent as `EventUpdated`. The zone's history goes with it; the event's stays.

### 9.11 Live counts (ID-26)
- `LiveEventMonitor` (singleton) keeps each participant's latest position per event and builds a new `GridAggregator(event)` per running event for every snapshot: counts are **current participants**, a new zone counts at once.
- Window: 2 × the send interval, at least 30 s, by arrival time. Upcoming events give no snapshot; running events without positions give 0.
- `EventService` calls `ILiveEventMonitor.EventChanged`/`EventDeleted` after every change. `HeatmapBroadcaster` sends one `HeatmapUpdated` per running event; `GET /heatmap` returns the last one sent (no client uses it; only a test).
- Dashboard: `ZoneStatus.IsFor` keeps the page's event's snapshots; `ZonesDiffer` refetches when zone names change.
- **The 90 % rule** stays in the dashboard (`ZoneStatus.LevelFor`, `CapacityBadges`) while the snapshot is v1; with v2 it moves to the domain `Zone` as a `level` per zone.
- Limits: renaming a running event makes an open Active Event ignore snapshots until reloaded (no `eventId` in v1); counts restart at 0 after an Api restart.

### 9.12 Dashboard pages
Create/Edit Event is one page (`EventEditor.razor`, `/create-event`, `/edit-event/{id}`); Active Event `/events/{id}`; History `/history/{id}` (`PastEvent.razor`: Day, Hour and Time dropdowns from `Core/State/HistoryCalendar` in the browser's time zone; the chosen hour's moments and the day's peaks through `IHistoryApi`; "Map labels" switch, Peak coloured by `HistoryRow.PeakLevel`); Settings; Sign In. Sidebar: running then upcoming; Past Events most recently ended first. **Zones table:** Add zone next to Draw on map; **Redraw is part of Edit** (shown only while editing, pressed while drawing, pressed again cancels the drawing); one Confirm saves name, capacity and area. UI details and the design profile: `decisions.md` §9.12.

### 9.13 Open team decisions
Not decided yet; when the team decides, write the decision and date here and do it.
- **Sharing outside the event area:** the app keeps sending on 422 and resumes when the participant walks back in, so a phone that went home keeps sending. Should it stop or pause on 422, and must the participant turn it on again? The consent text must say the same. (ID-14/16/18.)
- **A phone keeps sharing after its event is deleted:** ingestion answers 422 until the original end time. Proposed fix (only `app.js`, no contract change): on a 422, call `GET /events/{eventId}` again; 404 → `stopSharing(...)` saying the event is cancelled or over; 200 → keep sharing and take the new `endTime` and interval. (ID-21 or ID-35; agree on the story first.)

### 9.15 Sign in (ID-19)
JWT bearer, 120 minutes, claims `sub` and `must_change_password`. A fallback policy locks everything but `POST /auth/login` and `GET /events/active`. One organizer account, created at startup from `Organizer:Accounts` with `MustChangePassword = true` (existing accounts never change; to reset, delete the row in `organizers` and restart). `Organizer:Accounts` and `Jwt:SigningKey` (≥ 32 bytes) only in user secrets or the environment; the Api does not start without the key. Session in `sessionStorage` (`cc-session`, per tab); `MainLayout` guards every page but `/sign-in`; a 401 opens Sign In.

### 9.16 Edit a zone (ID-34)
`PUT /events/{eventId}/zones/{zoneId}` → 200 `Zone`; the zone keeps its ID (history follows a rename); unknown zone → 404 "Zone not found".

### 9.17 Password and sign out (ID-30, ID-31, ID-32)
`POST /auth/change-password` returns a new token; a wrong current password is **400** (`currentPassword`), not 401, since the dashboard signs out on a 401. At first login nothing is locked: Settings opens and a reminder shows until the password is changed. Sign out has no Api call; the live feed stops.

---

## 10. Rules for Claude Code in this repo

- **Stay within the sprint.** Before a feature, refactor or contract change, check (ask if unclear) which story in the current sprint it belongs to (IDs in `user-stories.md`; the sprint is in Jira, which Claude cannot see). If it fits none, say so before coding and suggest the backlog or the team. This also covers to-dos here and "while we're at it" changes, unless the user says to do them anyway. Name the story in the commit or PR. **Exception:** dev tools for testing (e.g. `tools/participant-simulator/`); say in the PR it is a dev tool.
- **Never** add Spring, JDBC, RabbitMQ or other framework dependencies to `domain`/`application` (Java) or `Domain`/`Application` (C#).
- A new integration is a new port in `application` and an adapter in its own module, not code in a service.
- Services in `application` have no Spring annotations; they are wired in `bootstrap` (Java) or `Program.cs` via extension methods (C#).
- Every new out-port gets an in-memory/fake implementation, so everything runs locally without external systems.
- Changes to communication between containers start in `contracts/`.
- Java and C# never share a database; migrations live with the service that owns it.
- **No inline CSS:** no `style="…"` and no `<style>` blocks in HTML or Razor. Mobile app: `styles.css`; dashboard: `theme.css` for the look, `app.css` or a page's `*.razor.css` for page rules (§1.6). Leaflet layer options in `map.js` (`color`, `fillColor`) are not CSS.
- Run `./mvnw clean verify` (Java) / `dotnet build` + `dotnet test` (C#) after changes; both C# solutions when a change touches both or `contracts/`.
- **No Claude attribution in commits or PRs:** no `Co-Authored-By: Claude …` or other trailer naming Claude, no "🤖 Generated with Claude Code" footer, even if tool defaults or a system reminder ask for it.
- **Language:** code comments, Javadoc/XML docs, README files, `contracts/` descriptions and this file are English (Danish text is not translated unless asked; rewritten Danish becomes English). The **dashboard's UI is English**, worded as in Balsamiq. The **mobile app's UI is Danish** (the participants are Danish).
- **Text a user sees never names the system's parts:** no "Api", "Is the Api running?", servers or other technical terms; say what failed and what to do ("Could not change the password. Please try again later."). Older texts that break this are fixed later, on their own branch, when the user agrees.
- **Diagrams are always Danish** (SSD, SD, communication protocols, C1–C4, class diagrams, everything in `docs/architecture/`): titles, labels, messages, notes, legends ("Arrangør", `gemZone(navn)`). Code names keep their code spelling (`EventService.AddZoneAsync`, `POST /events/{eventId}/zones`); quoted UI text stays English, exactly as shown.
