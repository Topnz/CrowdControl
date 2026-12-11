# Benchmark: positions through the whole pipeline, per machine

How many simulated phones one machine can carry through the whole system: the participant
simulator → ingestion-server (`POST /positions`: event lookup in event-db, rate limit, area and
time check) → RabbitMQ (`positions` queue) → processing-server (counting, the 50 m accuracy
filter, history) → the dashboard over SignalR. The same steps are run on each machine, so the
report can compare the hardware. Background and the bottleneck found: `decisions.md` §9.22.

Everything runs on the machine under test, the simulator too, so a result is what that one machine
can carry; real phones would not use its CPU. main-db is the team's Neon database in every run
(it only gets one history row per zone per send interval, never one per position); event-db and
RabbitMQ run in Docker on the machine.

## Setup

1. `docker compose up -d` (RabbitMQ, event-db; `docker compose ps` shows them running).
2. The Api in `lokal` against main-db with the three running demo events (`decisions.md` §9.21):
   Rider's `Api – lokal`, or `dotnet run --project processing-server/src/CrowdControl.Api --launch-profile lokal`.
3. Ingestion in `lokal`, from `ingestion-server/`. With Spring's default of 10 database connections:
   `.\mvnw.cmd -q -pl bootstrap -am spring-boot:run "-Dspring-boot.run.profiles=lokal"`.
   With 40 connections add `"-Dspring-boot.run.arguments=--spring.datasource.hikari.maximum-pool-size=40"`.
4. The dashboard (`dotnet run --project dashboard/src/CrowdControl.Dashboard --launch-profile lokal`),
   with the event's Active Event page open at `?feed=real`.
5. Close other heavy programs, plug in the power, and note the power plan.

The event IDs differ between databases; take them from the Active Event page's address
(`/events/<id>`). On Neon on 2026-12-10: Smukfest `01a260c4-d37b-7076-af13-f073d3a7e170`,
Kærligheden `01a260c4-d3b4-7bd9-9f98-84569fde33ad`, Boldbanerne `01a260c4-d3ed-7314-8452-c1b112bfe488`.

## Runs

The simulator is run in Release from the repository root, in the tester's own terminal (it asks for
the organizer's password). Each phone sends at its event's interval; about 4 % are away at a time
(churn) and 5 % extra invalid positions are sent (`--bad-share`). Positions per second ≈ phones ÷
interval × 1.05.

```
dotnet run -c Release --project tools/participant-simulator/src/CrowdControl.Simulator -- <options>
```

| Run | Options | Phones | Interval | Load asked for |
|---|---|---|---|---|
| R1 | `--event <Boldbanerne>` | ~9,300 (auto) | 60 s | ~155/s |
| R2 | `--event <Kærligheden>` | ~21,400 (auto) | 10 s | ~2,100/s |
| R3 | R2 with ingestion on 40 connections | ~21,400 | 10 s | ~2,100/s |
| R4 | `--all-running --participants 7000` | 21,000 | 30/10/60 s | ~1,050/s |
| R5 | `--all-running --participants N`, raising N until the run breaks | 3 × N | 30/10/60 s | ~0.15 × N/s |

Let each run go for at least 3 minutes, or until it breaks. Wait 2 minutes between runs on the same
event: the last run's phones count until 2 × the interval after their last position.

## What to note

- **Peak** and **held** positions/s from the simulator's status line (every 10 s).
- **Time until it broke:** the first status line where `no answer` is above 0 (ingestion did not
  answer within 10 s), or "held" if it never did.
- `repeated 429` getting 202: positions waited more than 80 % of the interval in a queue (a sign of
  overload, not a rate-limit error).
- CPU % and clock speed (GHz) in Task Manager, Performance: a clock that drops after half a minute
  means the CPU is throttling for heat.
- `positions` in RabbitMQ (<http://localhost:15672>, `crowdcontrol`/`crowdcontrol`): "Ready"
  growing means processing-server cannot keep up; about 0 means the limit is before the queue.
- The dashboard's participant count against the status line's "phones sharing" (it is a little
  higher: a phone that has just left counts for up to 2 × the interval).

## Machines

| | Laptop | Desktop |
|---|---|---|
| CPU | AMD Ryzen 5 7430U, 6 cores / 12 threads, 2.3 GHz base (laptop U series, 15–28 W) | Intel Core i9-12900KF, 8 P-cores + 8 E-cores / 24 threads (125–241 W) |
| RAM | 32 GB (31.4 GB visible, 11.7 GB free before the runs) | 64 GB DDR5-5600 |
| OS | Windows 11 Home | |
| Power | Balanced plan, on mains | |
| Other programs | IntelliJ, Edge, Spotify, Grammarly open | |
| Docker | Docker Desktop (WSL 2) | |
| Tested | 2026-12-10 | not yet |

## Results

| Run | Machine | Connections | Peak /s | Held /s | Broke after | CPU / GHz | RabbitMQ Ready | Notes |
|---|---|---|---|---|---|---|---|---|
| R1 | Laptop | 10 | 162 | ~155 | held (minutes) | not noted | ~0 | 9,283 phones; dashboard ~40 above "phones sharing", as expected |
| R2 | Laptop | 10 | 1,956 | 1,440–1,750 | ~40 s | not noted | 0 (queue empty afterwards) | `no answer` 16,481 within the next 10 s; 84 repeated positions got 202 |
| R3 | Laptop | 40 | 2,201 | fell 2,200 → 1,430 | ~70 s | not noted | not noted | Held longer and higher than R2; falling throughput points to heat throttling or a full CPU |
| R4 | Laptop | 40 | | ~1,050 | held | not noted | not noted | Runs fine (the user's run, 2026-12-10); the level for the exam demo |
| R5 | Laptop | 40 | | | | | | Not run yet |
| R1 | Desktop | 10 | | | | | | |
| R2 | Desktop | 10 | | | | | | |
| R3 | Desktop | 40 | | | | | | |
| R4 | Desktop | 40 | | | | | | |
| R5 | Desktop | 40 | | | | | | |

**Laptop, in short:** it holds about 1,400–1,700 positions per second through the whole pipeline
for minutes, with up to ~2,200 for the first half minute. Kærligheden alone at full size (21,400
phones every 10 s) is too much; all three events at 7,000 phones each (63,000 positions a minute)
run fine.

**Expected on the desktop (estimate, 2026-12-10, to be checked):** about 10,000–15,000 positions
per second, 2–3 times the laptop: its cores are about 3 times as fast together, while RabbitMQ's
queue and processing-server's consumer each use one core. Ingestion's event lookup (four SQL
queries per position, `decisions.md` §9.22) may stop it earlier.
