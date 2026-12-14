# CrowdControl – developer guide

How the team runs, tests and troubleshoots CrowdControl day to day. The short version for running the system is in the [README](../README.md#running-it). Everyone has the same run configurations in IntelliJ, Rider and VS Code; pick them in the dropdown next to the green run button.

## Contents

- [Modes](#modes)
- [Configurations](#configurations)
- [Links](#links)
- [Simulated festival (participant simulator)](#simulated-festival-participant-simulator)
- [First time](#first-time)
- [Sign-in (ID-19)](#sign-in-id-19)
- [Hosted main-db (Neon)](#hosted-main-db-neon)
- [Ingestion's event-db](#ingestions-event-db)
- [Troubleshooting](#troubleshooting)

## Modes

| Mode | What it does | Needs |
|---|---|---|
| **offline** | Runs without RabbitMQ and event-db. Ingestion keeps events in memory and logs the positions instead of passing them on. The dashboard shows fake data. | The Api still uses main-db, so start `Infrastructure (docker compose)` if you run the Api |
| **lokal** | The whole system on your own machine, reachable from `localhost` only. | Docker (started automatically) |
| **LAN** | Like `lokal`, but others can open links: the mobile app through a Cloudflare tunnel (HTTPS) and the dashboard through your LAN IP. | Docker (started automatically) and `cloudflared` |

The mobile app uses the Geolocation API, which browsers only allow on `https://` or `localhost`. That is why the mobile link in LAN mode goes through a Cloudflare tunnel and not straight to your IP. The tunnel link is public and changes at every start.

## Configurations

| Configuration | IntelliJ | Rider | VS Code |
|---|---|---|---|
| `Infrastructure (docker compose)` | ✓ | ✓ | task `docker compose up` |
| `Ingestion – offline` / `lokal` / `LAN` | ✓ | – | ✓ |
| `Api – offline` / `lokal` / `LAN` (REST + SignalR on port 5262, no UI) | – | ✓ (`processing-server/`) | ✓ |
| `Dashboard – offline` / `lokal` / `LAN` (the dashboard on port 5111; `offline` uses fake data, `lokal`/`LAN` need the Api running) | – | ✓ (`dashboard/`) | ✓ |
| `Alt – lokal` / `Alt – LAN` (ingestion + Api + dashboard together) | – | – | ✓ |

IntelliJ cannot run .NET and Rider cannot run Maven. Run ingestion from IntelliJ and the Api and dashboard from Rider, or everything from VS Code.

The Api and the dashboard are two separate solutions. In Rider, open `processing-server/CrowdControl.Processing.sln` and `dashboard/CrowdControl.Dashboard.sln` in two windows and start `Api – …` in one and `Dashboard – …` in the other, in the same mode. The dashboard calls the Api on the same host name, port 5262 (`ApiBaseUrl` in `dashboard/src/CrowdControl.Dashboard/wwwroot/appsettings.json`). The Api does not serve the dashboard.

## Links

Every application prints its links in the console once it has started:

```
Mobile app (this machine): http://localhost:8080/?event=00000000-0000-0000-0000-000000000001
Mobile app (public link via Cloudflare tunnel): https://<random>.trycloudflare.com/?event=...      (LAN only)
API (this machine):        http://localhost:5262
API (LAN):                 http://192.168.x.x:5262                                                  (LAN only)
Dashboard (this machine):  http://localhost:5111
Dashboard (LAN):           http://192.168.x.x:5111                                                  (LAN only)
Dashboard with fake data:  http://localhost:5111/?feed=fake   (no Api needed)
Simulator (this machine):  dotnet run --project tools/participant-simulator/src/CrowdControl.Simulator --
Simulator (LAN):           dotnet run --project … -- --api http://192.168.x.x:5262 --ingestion http://192.168.x.x:8080   (LAN only)
```

The dashboard's dev server cannot print links of its own (it only prints `Now listening on`), so the Api prints the dashboard's links too.

**Fake data:** opening the dashboard with `?feed=fake` (http://localhost:5111/?feed=fake) makes it use fake data instead of the Api: a made-up Smukfest with five stages as zones and events in every state (upcoming, running, ended), the same on every load. `Dashboard – offline` opens that address by itself, so it runs without the Api and docker. Without `?feed=fake` the dashboard always uses the real Api. (The launch profile's environment cannot choose this: .NET 10 fixes a standalone WebAssembly app's environment when it is built.)

The RabbitMQ management UI is at http://localhost:15672 (user and password: `crowdcontrol`).

## Simulated festival (participant simulator)

`tools/participant-simulator/` is a console app that plays a festival's phones, so the whole pipeline can be tested without opening the mobile app on real phones. It sends positions to ingestion's `POST /positions` exactly as `mobile-app/app.js` does, so they go through every check (rate limit, area and time), RabbitMQ, processing-server and history.

It needs ingestion in `lokal` or `LAN` (not `offline`, which only logs positions), the Api in the same mode, and docker. From the repository root:

```bash
dotnet run --project tools/participant-simulator/src/CrowdControl.Simulator
```

In VS Code, the compound **Alt – simuleret festival** starts docker, ingestion, the Api and the dashboard in `lokal` and the simulator with its defaults (`Simulator – festival` alone starts only the simulator). In Rider, run the command above in a terminal, or add options after `--`, e.g. `-- --participants 500 --duration 30m`.

The Api needs a signed-in organizer (ID-19), so the simulator signs in first: with `organizer` (or `--username <name>`) and the password from the environment variable `CROWDCONTROL_PASSWORD`, or typed when it asks (not shown). The password is never a command-line option, so it does not end up in the shell's history.

What it does:

1. Waits up to 3 minutes for the Api and ingestion to answer, so it can be started together with them, then signs in.
2. Creates a festival, "Simuleret festival <date> <time>": the made-up Smukfest in Skanderborg Dyrehave also used by the dashboard's fake data, with its five stages as zones and capacities chosen so that one zone is around 90 % (amber), one is over capacity (red) and one has no capacity. It started a minute ago and lasts `--duration`.
3. Waits until ingestion knows the event (`event.created` over RabbitMQ, ID-23), and reads the send interval and end time from ingestion like the mobile app does.
4. Lets the participants walk between the stages and send at the event's interval, each with its own `sessionId`. A status line every 10 s shows, per kind, how many answers were the expected ones.
5. Stops at the event's end time (ID-21) or on Ctrl+C, deletes the festival (ID-35) and waits until ingestion no longer knows it (`event.deleted`). A second Ctrl+C quits without deleting.

Options (`--help` lists them):

| Option | Default | Meaning |
|---|---|---|
| `--api <url>` | `http://localhost:5262` | processing-server |
| `--ingestion <url>` | `http://localhost:8080` | ingestion-server |
| `--participants <n>` | 200 | simulated phones, 1–10000 |
| `--duration <time>` | `2h` | the festival's length, e.g. `30m` |
| `--send-interval <time>` | `10s` | the festival's send interval |
| `--bad-share <share>` | `0.05` | invalid positions per valid one, e.g. `0.2` or `20%` |
| `--event <id>` | – | send to an existing event instead; it is not deleted |
| `--keep` | – | keep the festival afterwards (delete it in the dashboard) |

**Invalid positions** (`--bad-share`) each hit one check, and the status line counts the expected answer:

| Kind | Expected answer |
|---|---|
| outside the area | 422 |
| the same position sent again at once | 429 (rate limit, ID-28) |
| accuracy 80 m | 202; processing-server drops it before counting (ID-40) |
| timestamp before the event's start | 422 (ID-41) |

It ends with "Every answer was the expected one." and exit code 0; exit code 3 means some answers were not the expected ones (a check behaves differently), 1 that the pipeline was not reachable.

**What to look at:** Active Event in the dashboard shows the participants in the event area and per zone, coloured against the zones' capacities, without reloading (ID-17, ID-26, ID-27). History is stored once per send interval and can be seen on the event's History page after it has ended (ID-37/38); run with `--keep` to look at it afterwards, or query main-db directly:

```sql
select timestamp, participant_count from history_entries where event_id = '<eventId>' order by timestamp;
```

**From a teammate's PC.** The simulator can run on another PC and send to the PC that runs the system:

1. On the host PC, start docker, `Ingestion – LAN` and `Api – LAN`. Both then listen on the network (the Api on 5262, ingestion on 8080).
2. The Api prints `Simulator (LAN):` with the command for each of the host's LAN addresses. Run it on the other PC from its own clone of the repository (it needs the .NET 10 SDK, not Java or docker).
3. On Windows, the host must allow Java and the Api through the firewall for private networks (Windows asks at the first start; if it was declined, allow `java.exe` and `CrowdControl.Api.exe` in "Allow an app through Windows Firewall").

Both PCs must be on the same network. School and public networks often block traffic between devices; use a phone's hotspot then. The Cloudflare tunnel does not help, since it only covers ingestion and the simulator also needs the Api.

## First time

1. **Install the tools:**
   - The **.NET 10 SDK** (`winget install Microsoft.DotNet.SDK.10`). With only SDK 9, every C# project fails with `NETSDK1045`.
   - **Docker Desktop** (`winget install Docker.DockerDesktop`) for `lokal` and `LAN`. Start it once and accept the terms before the first run.
   - **`cloudflared`** (LAN only):
     - Windows: `winget install --id Cloudflare.cloudflared`
     - macOS: `brew install cloudflared`
     - Linux: see [Cloudflare's download page](https://developers.cloudflare.com/cloudflare-one/connections/connect-networks/downloads/)

     Without `cloudflared`, ingestion still starts but prints a warning instead of a tunnel link.

   Restart your IDE and terminals afterwards, so they get the new `PATH`.
2. **Delete old, local configurations**, so only the shared ones are left. For example `IngestionServerApplication`, `ingestion-server [-pl,bootstrap...]`, `CrowdControl.Api: http/https/local` or `CrowdControl.Dashboard: http/https`. Do it under *Edit Configurations…*: the shared ones have *Store as project file* ticked, so delete those that do not.
3. **VS Code:** install the recommended extensions (C# and Docker) when VS Code suggests them. Java extensions are not needed, because ingestion runs through Maven.
4. **Windows firewall:** the first time you run `Api – LAN` or `Dashboard – LAN`, Windows asks whether the program may use the network. Allow it for private networks, otherwise others cannot open the dashboard.

## Sign-in (ID-19)

The dashboard and the Api need a signed-in organizer; only ingestion's `GET /events/active` and `POST /auth/login` are open. There is no sign-up: the account is created when the Api starts, from configuration that must **never** go into `appsettings.json` or git. Each developer sets it once in user secrets (in their own terminal, from the repository root):

```bash
dotnet user-secrets set "Organizer:Accounts:0:Username" "organizer" --project processing-server/src/CrowdControl.Api
dotnet user-secrets set "Organizer:Accounts:0:InitialPassword" "<a password of your own>" --project processing-server/src/CrowdControl.Api
dotnet user-secrets set "Jwt:SigningKey" "<at least 32 random characters>" --project processing-server/src/CrowdControl.Api
```

- The account is created with a hashed password the first time the Api starts against a database without it; an existing account is never changed, so changing `InitialPassword` later has no effect on it.
- Without `Jwt:SigningKey` (or with one under 32 bytes) the Api does not start. Tokens last `Jwt:LifetimeMinutes` (120, in `appsettings.json`).
- The dashboard keeps the token in the tab's `sessionStorage`, so closing the tab signs out. With `?feed=fake` it does not ask the Api: the username `organizer` with any password signs in.
- Manual requests: `processing-server/src/CrowdControl.Api/Auth.http` signs in and keeps the token for `Events.http`.

## Hosted main-db (Neon)

By default the Api uses docker's main-db (`ConnectionStrings:MainDb` in the Api's `appsettings.json`). To use a hosted PostgreSQL such as [Neon](https://neon.tech) instead, set the connection string locally. It contains a password, so it must **never** go into `appsettings.json` or git.

1. **Create the database (once per team, already done):** a Neon project in an EU region (e.g. *AWS Europe Central 1 – Frankfurt*), since the data is about participants in the EU. Name the database e.g. `maindb`.
2. **Copy the connection string:** in Neon, *Connect* → turn **Connection pooling off** (the direct connection, which Neon recommends for schema migrations; the Api runs them at startup) → copy the `postgresql://…` URL. The Api accepts the URL as it is, and also the `Host=…;Password=…` format.
3. **Set it on your machine** (from the repo root), either as a user secret:

   ```bash
   dotnet user-secrets set "ConnectionStrings:MainDb" "postgresql://…" --project processing-server/src/CrowdControl.Api
   ```

   or from any folder with the Api's user secrets ID instead of `--project`:

   ```bash
   dotnet user-secrets set "ConnectionStrings:MainDb" "postgresql://…" --id d0927609-eee8-4d73-90ba-85a6780428e0
   ```

   or as the environment variable `ConnectionStrings__MainDb`. Both work in all three modes. Note: in `offline` the user secret wins over the environment variable (the Api adds user secrets last there), so setting `ConnectionStrings__MainDb` to docker's main-db does **not** keep an `offline` Api away from Neon; remove the user secret first. Remove it again with `dotnet user-secrets remove "ConnectionStrings:MainDb" --project processing-server/src/CrowdControl.Api`.
4. **Start the Api.** It creates the tables in Neon (EF Core migrations) and logs which database it uses, e.g. `main-db: ep-….neon.tech:5432/maindb`. docker's main-db is then not needed; RabbitMQ and event-db still are in `lokal` and `LAN`.

Every Api that starts against the database runs the migrations. If the whole team shares one Neon database, only start it from a branch whose migrations are on `main`, or give each developer a [Neon branch](https://neon.tech/docs/introduction/branching) of their own.

## Ingestion's event-db

Ingestion keeps a copy of the active events in docker's event-db (plain PostgreSQL 17 on host port 5433, database `eventdb`; created by Flyway at startup). It is rebuilt from the Api at every start, and ended events are deleted automatically once an hour (ID-39), so it never holds anything that must be kept. It always runs in docker, also when the Api uses Neon. At startup ingestion logs which database it uses, e.g. `event-db: localhost:5433/eventdb`.

If an old event-db volume from before the switch from PostGIS still exists, recreate it with an empty volume: `docker compose rm -sf event-db`, `docker volume rm crowdcontrol_event-db-data`, `docker compose up -d`.

`./mvnw clean verify` in `ingestion-server/` and `dotnet test` in `processing-server/` need Docker running: `JdbcActiveEventRepositoryTest` and the `Ef*RepositoryTests` start their own `postgres:17` container, and the `RabbitMq*Tests` a `rabbitmq:4` container (Testcontainers). `offline` still runs without Docker.

## Troubleshooting

- **Port 8080, 5262 or 5111 is in use:** another instance is already running, e.g. from another IDE or terminal. Stop it first.
- **The Api fails at startup with `password authentication failed for user "crowdcontrol"`:** the Api reaches another PostgreSQL instead of docker's main-db. main-db listens on host port 5434 (not 5432, which a PostgreSQL installed directly on Windows often uses). Check that main-db was recreated after pulling (`docker compose up -d` does it) and that nothing else uses port 5434.
- **The counts stay at 0:** ingestion runs in `offline`, so positions are only logged. Use `lokal` or `LAN`, or open the dashboard with `?feed=fake`.
- **The dashboard loads but the map never updates, or shows "An unhandled error has occurred":** the Api is not running, or runs in another mode than the dashboard. Start `Api – …` in the same mode, or open the dashboard with `?feed=fake` to use fake data.
- **http://localhost:5262 shows 404:** expected. The Api only serves REST and SignalR; the dashboard is on port 5111.
- **The tunnel lives on after stopping:** if ingestion was killed hard, `cloudflared` can keep running. Stop the `cloudflared` process manually.
