# CrowdControl – decisions

The reasoning behind decisions that still apply, with the same section numbers as `CLAUDE.md` (a reference such as "§10" here means `CLAUDE.md`). Story history (steps, test runs, PRs, Jira) is not kept here: it is in git, the PRs and `docs/architecture/test/`. Read the section of a story before changing its code.

---

### 1.3 Grid aggregation

`GridAggregator.Add` (`processing-server/src/CrowdControl.Application/MonitorEvent/`):

```csharp
int x = (int)Math.Floor((longitude - _minLon) / _cellSizeLon);
int y = (int)Math.Floor((latitude - _minLat) / _cellSizeLat);
```

- The origin is the south-west corner of the event polygon's bounding box. The cell size is fixed (0.0002° lat × 0.00035° lon, about 22 × 22 m at 55° N), so `x` is "whole cells east of the origin", not a share of the width: a larger event gets more cells, not larger ones, and counts are comparable as density.
- Irregular polygons: cells fully outside never get positions (ingestion rejects them) and are not sent; edge cells only count positions inside the area. Zone counts do not use the grid (`Boundary.Contains` on the exact polygon).
- `LiveEventMonitor` builds a `GridAggregator(Event)` per running event for every snapshot (§9.11).

**Rejected or postponed:**
- **Polar cells** (distance and angle from a centre): their area grows with the distance, so the same count means a different density; an irregular polygon has no natural centre; metres need a projection.
- **Cell centres instead of indices:** keep the indices, they are the cell's identity and avoid rounding; a client computes a centre as `minLon + (x + 0.5) * cellSizeLon`.
- **`x`/`y` → `column`/`row`:** only in HeatmapSnapshot v2, so there is one breaking change.
- **A rotated grid** (angle in the snapshot): only if an angled area actually looks wrong.

Changing the aggregation or the snapshot affects `GridAggregator`, the contract, both sets of DTOs and history: agree on it first.

---

## 9. HeatmapSnapshot v2 (open, background)

`PositionReceived` v1 (Java → Api), as C# uses it:

| Field | Used in C# | Note |
|---|---|---|
| `latitude`, `longitude`, `eventId`, `sessionId` | Yes | One count per participant, at their latest position (§9.11). |
| `accuracy` | Yes | Positions above 50 m (`MaxAccuracyMeters`) are skipped (ID-40). |
| `timestamp` | No | The live window uses the arrival time, so a wrong phone clock cannot keep a participant counted. |
| `zoneIds` | No | C# decides zones itself (`Boundary.Contains`); remove in `PositionReceived.v2`. |

`HeatmapSnapshot.v1` (Api → dashboard): the dashboard uses `timestamp`, `eventName` (to keep its own event's snapshots and key the sidebar circles), `zones` and the sum of `cells` (the event area's total). The grid fields (`minLat`, `minLon`, `cellSize*`, `x`/`y`) are unused since the heatmap dots were removed (ID-20).

Decided: `count` is distinct participants; processing-server alone decides zones; the accuracy threshold is a fixed 50 m. **Open for v2:** `eventId` in the snapshot and `zoneId` per zone; keep `timestamp`/`eventName`; maybe `windowSeconds`; rename `x`/`y`; a `level` per zone (§9.13); whether `cells` stays or the event total is sent directly. A change touches `GridAggregator`/`GridCell`/`ZoneCount`, both DTO sets, `HeatmapSnapshotMapping`, `map.js`, the fake feeds, contract tests and history.

---

### 9.1 Dashboard as its own solution

- **No domain layer in the dashboard:** business rules stay in processing-server, one source of truth.
- **Standalone static site:** serving it from the Api through a copy step was rejected because it couples the builds; so login is token based (§9.15).
- **No project references between `dashboard/` and `processing-server/`:** DTOs on both sides, kept in sync by `contracts/` and contract tests. Code generation (NSwag/Kiota) can be considered if the API grows.
- **Data mode by `?feed=`, not by environment** (§4.1).
- **No stacked PRs:** #22/#23 were merged into their already-merged base branches instead of `main`. If used anyway, merge bottom-up and check each base says `main`.

### 9.2 Events (ID-13, ID-33)

- The repository assigns `Guid.CreateVersion7()` on save; `Id` is `Guid.Empty` until then. `SaveAsync` inserts, `UpdateAsync` updates: `EditAsync` loads the event, calls `Event.Update` (same rules as the constructor, keeps ID and zones) and saves. Building a new `Event` for an edit once gave a new ID and dropped the zones.
- The domain validates itself (`Event`, `Boundary`, `GeoPoint`); DTO attributes repeat the simple rules so the 400 names the field. "End in the future" is in `EventService` (the domain has no clock). "Active" = not ended, so ingestion knows an event before it starts.
- Times arrive as `DateTimeOffset` and are stored in UTC.
- **Keys follow the audience (2026-12-04):** keys over an API are camelCase like the JSON sent; text a user sees is an English sentence, never a key. The DTO attributes still give PascalCase keys (to-do: `SystemTextJsonValidationMetadataProvider`); `HttpEventsApi.NormalizeKeys` handles it today.

### 9.3 Zones (ID-25)

Numbered as `CLAUDE.md` §9.3 and the system tests cite them:

1. One zone per call on its own path; zones are never sent with the event.
2. "Inside" = every corner inside **and** no edge crossing out (corners alone would let a zone stick out of an L-shape). Touching counts as inside, so a zone may be as large as the event.
3. Zones may overlap (e.g. a section in front of a stage inside a larger zone).
4. Names are unique per event ignoring case, because v1 snapshots identify zones by name.
5. `EventService` assigns the zone ID; a zone has no repository of its own.
6. `capacity` is optional (ID-27); it is REST only, not in the event-change messages.
7. Validation messages are English from the domain; the dashboard shows its own text per key.
8. `GET /events/{eventId}` exists so the dashboard can draw zones inside the area.
9. Zones are handled only in processing-server (`Boundary.Contains`); removing `zoneIds` from Java is a separate breaking change.
10. Self-crossing edges are rejected by `Boundary` (ParamName `area`) for events and zones. Only proper crossings; a figure eight touching in a corner is not caught. The rule is in the domain, not in Leaflet options.

### 9.4 main-db (EF Core)

- The Event aggregate is stored through persistence records (`Entities/`, `EventRecordMapping`) because corner order needs a `corner_no` column the domain should not know; history and `Organizer` are mapped directly.
- Alternate keys are unique indexes, not `HasAlternateKey`, since name and start time can be edited. A duplicate (name, start) gives 400 in both persistence modes.
- Compositions cascade on delete. Corners are updated in place by number. `UpdateAsync` adds, updates and deletes zone rows to match the domain event (a deleted zone loses its corners and history by cascade).
- **ID-39:** `DeleteExpiredHistoryService` (run by `ExpiredHistoryCleaner` at startup and daily) deletes history older than 24 months and events whose `end_time` is more than 24 months ago (cascade). Entries exactly 24 months old are kept.
- **History** is recorded from the live counts (§9.19).
- **Demo data:** the exam's Smukfest data (§9.21) replaced the 35 Danish events (2026-12-10).

### 9.5 Ingestion's event-db

1. **Always local docker, never Neon:** it is rebuilt from `GET /events/active` at every start and read on every `POST /positions`; a shared one would mix events from different main-dbs.
2. **Plain PostgreSQL, not PostGIS:** the containment rule stays in the domain once (works in `offline`, tested without a database, same edge rule as C#). PostGIS can come later with a migration.
3. Areas are numbered corners, like main-db. Ingestion logs `event-db: host:port/database` at startup, since both databases have tables with the same names.
- `createOrReplace` replaces the event, area and zones in one transaction (fits `EventCreated`/`EventUpdated`). Ended events are deleted hourly (`EndedEventCleaner`).

### 9.6 Send interval and rate limit (ID-28, ID-29)

- One position per device per **80 % of the event's send interval** (`Event.minTimeBetweenPositions()`); the 20 % is tolerance for network delay. A 422 counts towards the limit, so positions outside the area cannot be sent freely.
- Order in `ReceivePositionService`: unknown event (422, no allowance used), rate limit (429), area and time (422).
- `InMemoryRateLimiter` forgets sessions soon after their next allowed time.
- **Known limits:** in memory, so one ingestion instance; a new session ID gives a new allowance (cannot be prevented while pseudonymous). The dashboard's 10 s minimum is not in `contracts/` or the domain (1 s).

### 9.7 Sharing stops at the end time (ID-21)

`sendPosition()` checks the end time before each send (reliable while the phone pauses timers) and `scheduleEndTimer()` stops at the end. Pitfalls: `setTimeout` cannot wait over 2^31 ms, so the timer waits at most a day at a time (`MAX_END_TIMER_MS`); Java sends up to nine decimals, so `parseTime()` cuts them; an unreadable end time means sharing does not start. The app uses the phone's clock (see ID-41's open question).

### 9.8 Event changes over RabbitMQ (ID-23)

1. **RabbitMQ down:** the publisher logs and does not throw (3 s timeout), the Api still answers; ingestion catches up at its next start. No outbox.
2. Exchange `event-changes` (topic, durable) is declared by both sides with the same arguments, so either may start first. Ingestion's queue `ingestion.event-changes` is durable, bound with `event.*`.
3. Bad messages (invalid JSON, missing field, domain rejects, unknown key) are discarded; other errors are retried 5 times.
4. Java's message DTOs are a copy of `adapter-processing-client`'s, since adapters do not depend on each other.
- **Known limit:** a few-ms race between the startup sync and the queue; a version column would solve it.

### 9.9 Delete an event (ID-35)

- Any event can be deleted, also ended ones, with all its history. No confirmation in the Api; the dashboard asks.
- Fallback for a lost `event.deleted`: `SyncActiveEventsService` reads the stored IDs **before** fetching `GET /events/active` and deletes those the Api did not return (reading first keeps an event arriving through RabbitMQ during the sync; a failed fetch deletes nothing). The demo event is never deleted.

### 9.10 Delete a zone (ID-36)

A zone's history is deleted with it (cascade); the event's history is kept. Zones of ended events can be deleted. Sent as `EventUpdated` (no zone message). Its own 404 title "Zone not found" lets the dashboard tell a deleted zone from a deleted event.

### 9.11 Live counts (ID-26)

- `LiveEventMonitor` keeps each participant's latest position per event in memory (session IDs are never persisted) and builds a new `GridAggregator(event)` per running event for every snapshot, so a new zone counts at once with the participants already inside.
- Window: 2 × the send interval, at least 30 s, by arrival time, so a phone sending every 10 minutes does not drop out between positions.
- `LiveOverviewService` loads unended events at startup and unknown ones on demand (e.g. after an Api restart). `HeatmapBroadcaster` uses a new scope per tick and skips a tick when main-db is down.
- **The 90 % rule (decided 2026-12-09):** stays in the dashboard (`ZoneStatus.LevelFor`) while the snapshot is v1; with v2 the domain `Zone` gives a `level` per zone and the dashboard only colours by it. Rejected: thresholds per event or zone, separate SignalR messages at 90 %.

### 9.12 Dashboard UI

- Every Balsamiq screen is built; Create and Edit Event are one page (`EventEditor.razor`).
- Sidebar order: running then upcoming (next first); Past Events most recently ended first; an event moves when its end passes, without a reload.
- **No default send interval** (decided 2026-12-03); it is set per event (10 s – 10 min, `SendIntervals`).
- Settings shows fixed rules read-only (90 %, 50 m, 24 months, next automatic deletion); keep them in step with the code.
- History: see §9.19.
- Fake data is a made-up Smukfest (`FakeSmukfest`); `?feed=sim` simulates every running event (§9.21). No developer badge or settings card for the data mode (decided 2026-12-03).
- Place search uses GeoNames' DK postcodes (CC BY 4.0, credited in the generated file); DAWA needs a token.
- **Design profile:** page title 2rem with 1rem subtitle; card titles 1.25rem; inputs and buttons 1rem and the same height, `cc-btn--sm` in tables and under the map; hints 12px; a form's buttons fill its width; maps fill their card; sidebar 17.5rem, logo at most 11rem; long lists scroll on their own.
- **Zones table on Edit Event (PR #87):** Add zone sits next to Draw on map in the new zone's row; the actions column is 19rem. **Redraw is part of Edit:** it shows only while a zone is edited, is pressed while drawing and cancels the drawing when pressed again; one Confirm saves name, capacity and any new area in one `PUT`.

### 9.15 Sign in (ID-19)

- JWT bearer (HMAC-SHA256), 120 minutes, claims `sub` and `must_change_password`; `ClockSkew` zero; the hub takes `access_token` only under `/hubs`.
- A fallback policy locks everything but `POST /auth/login` and `GET /events/active` (ingestion's startup sync).
- One organizer account (decided 2026-12-09), created at startup from `Organizer:Accounts` (user secrets) with `MustChangePassword = true`; existing accounts are never changed. To reset it for a test, delete the row in `organizers` and restart the Api.
- A wrong username and a wrong password both give 401 "Wrong username or password"; an unknown user is checked against a dummy hash, so it takes as long.
- The dashboard keeps the session in `sessionStorage` (`cc-session`, per tab); `AuthorizationMessageHandler` adds the token and signs out on a 401.

### 9.16 Edit a zone (ID-34)

`PUT /events/{eventId}/zones/{zoneId}` → 200 `Zone` (not `POST`/201). `Event.EditZone` keeps the zone's ID, so its history follows a rename; the name may be its own but not another zone's (ignoring case). Unknown zone → `ZoneNotFoundException` (404). The dashboard's flow is in §9.12.

### 9.17 Password and sign out (ID-30, ID-31, ID-32)

- **Change password (ID-30):** `POST /auth/change-password` returns a new token (so `must_change_password` is cleared). A wrong current password is a **400** keyed `currentPassword`, not a 401, because the dashboard signs out on a 401 (decided 2026-12-09). `Organizer.ChangePassword` takes the password, not a hash, so the 10-character rule lives in the domain.
- **First login (ID-31, decided 2026-12-10):** nothing is locked and the contract is unchanged. After sign-in with `mustChangePassword`, the dashboard opens Settings, and an amber "!" in the sidebar and an alert on Settings show until the password is changed. This breaks AC2 ("før resten af dashboardet kan bruges"); the team must reword it.
- **Sign out (ID-32):** no Api call (stateless JWT; a copied token stays valid until it expires). `SessionStore.Cleared` stops the live feed and clears the sidebar circles; the same on a 401.

### 9.18 User stories and consent text match the implementation (PR #84, approved by the team 2026-12-10)

`user-stories.md` and the consent text in `mobile-app/index.html` describe what the system does. The team reviewed the texts and the implementation as it is and approved them (2026-12-10); this settles ID-17 (counts, not a heatmap, `CLAUDE.md` §9.13). Jira can be updated with the texts in `user-stories.md`.

| Story / UC | What it says |
|---|---|
| ID-15, ID-16, UC1 | The app sends coordinates, accuracy, time, the event's ID and a pseudonymous session ID (accuracy for ID-40, the event's ID for ingestion). |
| ID-22 | Statuses "Starter deling …", "Deler position" and "Deler ikke". "Deler position" as long as the app sends positions, also when the server does not count them (e.g. outside the area; a message says why); "Deler ikke" when sharing is stopped or no position can be read or sent (`fix/id-22-sharing-status`). |
| ID-20 | Only the event's zones are shown in the overview (every running event's snapshot reaches every dashboard until HeatmapSnapshot v2 has `eventId`). |
| ID-40 | Positions less accurate than 50 m are not counted for the event area or the zones. |
| ID-24 | The sidebar lists events with name and status; time span (tooltip) and zones (event page) can be seen for each event. |
| ID-27 | At 90 % the zone is marked and the sidebar shows a lasting marking at the event (the amber circle) until the count drops. |
| ID-17, UC5 | Participants in the event area and per zone on the map; the server aggregates positions into grid cells, used for the event area's total. |
| ID-41 | Positions outside the area or time span (by the position's timestamp) are rejected and not stored. |
| ID-37, UC6 | Replay of participant counts for the event and its zones (§1.4). |
| ID-39, UC6 | History (counts per event and zone) is deleted after 24 months, and the whole event 24 months after it ended (§9.4). |

**Consent text (`index.html`, ID-15/ID-17):** names the event's ID among the data sent (also in the lead above the button), says positions are sent "med jævne mellemrum, så ofte som arrangøren har valgt for eventet", and that positions are counted, and the counts stored, per event and zone.

`afvigelser-user-stories.md`, `non-functional-requirements.md` (NFR-F1, F2, U3, P3, P6, L2) and `CLAUDE.md` (§1 epic ID-9, §1.3, §1.4) follow these texts.

**Still open:** ID-31's AC2 (§9.17); UC2 lists ID-20; the questions behind ID-22 (should the app stop outside the area?) and ID-41 (phone's clock or server's clock).

### 9.19 History (ID-37, ID-38)

Decided by the user (2026-12-10):
- **Stored once per send interval, with the live rule.** While an event runs, `RecordHistoryService` stores `LiveEventMonitor`'s counts (§9.11) for the event and every zone at the event's start + k × send interval (`HistorySlots`), also 0. History shows what the organizer saw live at that moment. It replaced `ParticipantCounter` (one global 30 s window, a participant counted in every zone they had visited, no entry for an event without positions). The database model (§1.4) did not change.
- Nothing is stored within one window after the Api started, since the monitor starts empty and the counts would drop falsely; History shows a gap instead. The first moment after a start is checked against main-db (`ExistsAsync`), so a restart within an interval does not break the key. After an edited send interval, the next moment after the last stored one is used.
- **No playback.** History chooses a moment with Day, Hour and Time dropdowns (the stored moments of that hour, so a changed interval or a gap shows as it is); **Peak and Peak at are for the chosen day.** No From/To: departs from Balsamiq, accepted by the user. ID-37 and UC6 were reworded to match.
- **Contract:** `GET /events/{eventId}/history?from=&to=` (`EventHistory.v1.json`, entries oldest first with per-zone counts by `zoneId`) and `…/history/peaks?from=&to=` (`HistoryPeaks.v1.json`, the first moment each peak was reached). `from` included, `to` not, so an hour or a day does not overlap the next; 400 when either is missing or `to` is not after `from`, 404 for an unknown event. Zone names and capacities come from the event (no capacity is stored per moment). The dashboard fetches one hour's entries and the day's peaks, never a whole day (8,640 entries at 10 s). `GET /history` and `HeatmapHistory` were removed.
- Dashboard: `HistoryCalendar` builds the days and hours in the browser's time zone (hours stepped in UTC, so 23 or 25 on DST days); on a new day the hour and moment of the day's peak are chosen first. The Peak number is coloured by `HistoryRow.PeakLevel` (amber from 90 %, red over), like the live overview.
- The EF read queries are not covered by an automatic test (integration tests use InMemory); `system-test-id37-38.md` tries them against a real main-db.

### 9.20 Code and docs review (2026-12-10, outside the sprint, PR #93)

- XML docs on every public C# type and member (`GenerateDocumentationFile` not turned on, the user's choice); all public Java has Javadoc; log, exception and contract texts in English.
- Packages pinned to 10.0.16 in both C# solutions (GHSA-rqwp-67g9-2w53), and `Microsoft.Bcl.Cryptography` 10.0.16 in the Api, since JwtBearer brings the vulnerable 10.0.2 (GHSA-jhxf-6qff-p2jg).
- Kept on purpose: `deleteEndedBefore` in Java uses `<` (an event ending exactly at the cut-off is kept until the next hourly run). Known: a point exactly on an edge may count as outside in Java and inside in C# (documented in `Boundary.contains`).
- Drawing: a dashed preview line from the last corner to the mouse and back to the first; a corner can be added on the closing edge.

### 9.21 Demo data for the exam (dev tool, 2026-12-10)

The program is only used by the team for the exam (18 January 2027), so the old catalogue was replaced (decided by the user).
- **One installation owned by Smukfest**, each festival as three events at once: the site ("Smukfest", 40 zones), Kærligheden (24) and Boldbanerne (12), next to each other in Dyrehaven, Skanderborg. Layouts in metres (`DemoLayout`, `DemoZone`); zones are ordered by importance, so a year with fewer zones takes the first.
- **15 events:** 3 running from midnight on the day of seeding until 21 January 2027; 2025 and 2026 ended; 2027 and 2028 upcoming. 2024 is left out: ID-39 would delete it at once.
- **History (`DemoHistory`) as the recorder stores it** (§9.19): one entry per send interval, also 0; daily and weekly curves, stage timetables, rain, a 12-minute outage gap in 2026; each zone with a capacity reaches a chosen share of it (45–108 %), so every capacity level shows. Consistent like real counts (no zone above the event, a front at most 60 % of its stage). Deterministic.
- **Seeding** in one transaction (EF Core for events, Npgsql binary COPY for history), only into an empty main-db and only with `Seed:DemoData = true` (default `false`, so no one fills Neon by accident). The running events get no real history after seeding unless real positions arrive (`?feed=sim` runs in the browser).
- **`?feed=sim`** (`SimulatedHeatmapFeed`) fetches `GET /events` every tick and sends one snapshot per running event; each zone with a capacity follows a profile by its ID (`ProfileFor`: half 40–78 %, a fifth around 90 %, a fifth around 100 %, a tenth around 110 %), swinging every 1.5–5 minutes.

### 9.22 Load test through the whole pipeline (dev tool, 2026-12-10)

`?feed=sim` never touches ingestion, RabbitMQ or processing-server, so the simulator now loads the whole pipeline: up to 300,000 phones, spread by the zones' capacity levels (`CrowdPlan`, the same `ProfileFor` as `?feed=sim`), `--all-running`, and churn (1–7 % away for 2–10 minutes, back with a new `sessionId`; 1 % of sends missed). Runs per machine: `docs/architecture/test/benchmark-pipeline.md`.

**Finding:** ingestion's `ReceivePositionService` calls `ActiveEventRepository.findById` for every position, and `JdbcActiveEventRepository` runs four SQL queries each time. With Spring's 10 connections this capped a laptop at about 1,500 positions/s (40 connections: 2,200 briefly); RabbitMQ and processing-server kept up. **Proposed, not done** (Java, agree with the Java developer): keep active events in memory (updated by `event.*` messages and the startup sync); send positions non-persistent; only if needed later, more consumer concurrency in `RabbitMqPositionConsumer` and counting outside `LiveEventMonitor`'s lock. The exam demo (`--all-running --participants 7000`, 21,000 phones) runs fine on the laptop.

### 9.23 Diagrams split by layer (decided by the user 2026-12-11)

- **Class diagrams, one per layer**, the same in PlantUML and Astah: `klassediagram-ingestion` (one diagram), `-processing-domain`, `-processing-application`, `-processing-infrastructure`, `-processing-api`, `-dashboard-core`, `-dashboard-adapters`, `-dashboard-ui`; `class-diagram.asta` holds the same eight diagrams under the same titles. Each class is defined once; a relation is drawn in the diagram of the class it starts from; classes from other layers are shown by name only, in grey packages. A cross-container note sits on the class on each side.
- **Style:** right-angle lines (`linetype ortho` in `class-style.iuml`, which needs Graphviz; Astah links are right-angled too), short relation labels and notes, implemented interfaces as realizations. Every container has a C3, the mobile app too (`c3-mobile-app.drawio`), and every C1–C3 diagram has a title.
- **C3 dashboard** is three diagrams, one per project: `c3-dashboard-ui.drawio` (pages, services, map.js, composition root), `c3-dashboard-core.drawio` (ports, State, contracts) and `c3-dashboard-adapters.drawio` (real, simulated and fake adapters).
- **Ingestion's startup and sending** are SDs: `sd-ingestion-opstart`, `sd-synkroniser-aktive-events`, `sd-hent-sendeinterval` and `sd-send-position`.
- **Sequence diagrams (2026-12-14):** in folders by topic under `sekvensdiagrammer/` (`event/`, `zone/`, `overvaag/`, `historik/`, `konto/`, `position/`, `synkronisering/`). A flow through both dashboard and processing-server is two SDs, `<name>-dashboard` and `<name>-processing`, joined by a `ref` at the HTTP call. A part shown in its own SD is a `ref`, never repeated: ingestion applying an event change is `sd-event-aendringer`, the startup sync `sd-synkroniser-aktive-events`, the live counts `sd-live-snapshot`.
- **Sunny scenario first (2026-12-14):** in every `alt` of a sequence diagram the success branch comes first and the errors after it, so the main flow reads from the top; guards are mutually exclusive, so the order changes nothing.
- **No database lifeline (2026-12-14):** an SD shows how the classes work together, so a database is not a lifeline; the SQL is a self-message on the repository (`EfEventRepository → EfEventRepository : INSERT events …`). The databases are containers in C2 and are shown in the communication protocols.
- **Report excerpts (2026-12-14):** `sekvensdiagrammer/udsnit/` holds the excerpts shown in the project report: `sd-opret-event-udsnit` joins `sd-opret-event-dashboard` and `-processing` in one diagram (the report follows `gemEvent` through both containers), `sd-send-position-udsnit` is only the sending from `sd-send-position`. They are trimmed to be readable on an A4 page (short names, fewer branches) but must not contradict the full SDs; rendered at `-Sdpi=200` for the report.
