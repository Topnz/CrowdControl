# CrowdControl – projektkontekst

Denne fil samler arkitektur, beslutninger og opsætning for CrowdControl-projektet (SEP3). Den er skrevet til at ligge i repo-roden som `CLAUDE.md`, så Claude Code automatisk læser den.

> **Next session – start here (updated 2026-12-07). Claude must mention this box in the first reply of a session and update or remove it as the items are done:**
>
> **Sprint 5 (7–10 Dec 2026): ID-27, ID-34, ID-19, ID-30, ID-31 and ID-32** (told by the user, 2026-12-07). History (ID-37/38) stays on the backlog. Every other story counts as done or backlog and is not brought up (§10). Sprint 4's notes (ID-20, ID-24, ID-26, ID-29, ID-35, ID-36 and the docs review) are in §9.14; what is still left there is listed under "Left from sprint 4" below. Jira's subtasks for sprint 5 are not known here: ask the user for them before starting a story. Developer setup (Neon, machine state) is in §4.2.
>
> **First in every session:** `git fetch`, `git merge origin/main`, then `git log --stat <last checked>..origin/main -- processing-server/src dashboard/src ingestion-server mobile-app contracts`, and for each new commit check whether it changes something a diagram describes (controllers, endpoints, services, ports, pages, components, `contracts/`, tables, RabbitMQ messages); add those to the story's list before going on. Last checked against main at `277045b` (2026-12-07: PR #72 deleted `EventZones.razor`, which no diagram shows).
>
> **Branches:** code goes on its own branch per story from `main` (§9.1: do not stack them; to try two together, merge them into a local branch that is never pushed). Diagrams for a story go on the same branch as its code, or on their own docs branch if the code is merged. The PR names the story.
>
> **Diagram rules (decided by the user 2026-12-03, still apply):** diagrams show only finished stories and the current sprint, nothing dashed for backlog stories. For each diagram, read the code it describes, list every difference, show the list to the user, then fix step by step; the code is the truth (if the code looks wrong, say so and leave the diagram). Danish text with code names in code spelling, quoted UI text in English (§10). Render every changed PlantUML file (`java -DPLANTUML_LIMIT_SIZE=16384 -jar <plantuml.jar> -tpng -o <scratchpad> <file>.puml`; without the flag the class diagram is cut off at 4096 px; the jar comes with the PlantUML plugin of Rider or IntelliJ) and drawio file (draw.io's `-x -f png` export) into the scratchpad and look at the PNG; commit PNGs only where the folder already has them. **Astah files (`.asta`) are edited with the Astah API** of an installed Astah Professional (a small Java program run with Astah's JRE: `ProjectAccessor.open`, `TransactionManager`, `BasicModelEditor`, `save`; delete the `.asta.bak` it leaves) and rendered with `astah-command -image all`. **C4 level 4 (code) is drawn in Astah as UML class diagrams** (decided 2026-12-04). **Both class diagrams are kept and must match** (decided 2026-12-04): `klassediagram-system.puml` and `class-diagram.asta`. **The EER and GR diagrams follow the team's notation standards** (natural keys `{PK}`/`{PPK}` in the EER, keys and `{FK}` as constraints in the GR) and mirror main-db, not the code: change only what the database has changed, never the notation, and ask the user before anything that touches keys, weak entities or multiplicities. Login (ID-19/30/31/32) adds to `organizers`, so check both before changing them.
>
> **ID-27: zone capacity (sprint 5; code merged in PR #66 and #70).** A zone has an optional `capacity` (`CreateZoneRequest.v1`, `Zone` in `common.v1.json`; REST only, not in the event-changes messages). The dashboard sets it in the event form with a computed "Notify at 90 %" (`ZoneStatus.NotifyAt`); Active Event's zone list and the map's labels are amber from 90 % and red with "Over capacity" over it; the sidebar shows two circles next to each running event (orange: zones at 90 % or more; red: zones over capacity; hidden at 0; `Core/State/CapacityBadges`, `Services/CapacityBadgeService`). The simulator gives the stages capacities as a share of `--participants`. Diagrams updated for it on 2026-12-07 (both class diagrams, `c3-dashboard`, `c4-processing-opret-zone`, `ssd-opret-zone`, `sd-opret-zone`, `protocol-opret-zone`, `sd-ny-zone-live`). Left:
> - Check the acceptance criteria against the code with the user: is the sidebar's orange circle "en notifikation i dashboardet"? Nothing tells the organiser while they are on another page than the sidebar's, and nothing is heard.
> - The quick guide on Home says a zone notifies "when it reaches its capacity", but ID-27 notifies at 90 % (§9.12): one of them must change.
> - Its own SSD/SD and a written system test, if the team wants them (sprint 4's stories had SSD, SD and C4 as Jira subtasks).
> - Team questions: where the 90 % rule lives (§9.13), and tell the team ID-27 was started outside the sprint.
> - Editing a zone's capacity is ID-34.
>
> **ID-34: edit a zone (sprint 5; not started).** Criteria: the organiser can change a zone's name, area and capacity, and the overview uses the new values at once. Today: `PUT /events/{eventId}/zones/{zoneId}` is only promised in `processing-api.yaml` (the path exists for `DELETE`, ID-36; §9.3 decision 1); the Redraw and Edit buttons in Edit Event's zones table and Edit on Active Event's zone list do nothing (`EventEditor.razor`, `ActiveEvent.razor`, comments "ID-34"); `protocol-event-changes.puml` still draws editing a zone as planned. Steps, as for ID-25/36: contract first (`EditZoneRequest.v1.json`, `PUT` with 200/400/404), domain (`Event.UpdateZone` with the same rules as `AddZone`: inside the area, unique name ignoring case, at least 3 corners, no crossing edges; capacity optional), `EventService.EditZoneAsync` (→ `UpdateAsync`, `PublishUpdatedAsync`, `ILiveEventMonitor.EventChanged`, so "at once" holds as in ID-26), controller, `IEventsApi.EditZoneAsync` with `HttpEventsApi` and `FakeEventsApi`, then the dashboard. Renaming a zone changes the name the snapshot uses (v1 has no zone IDs, §9), so check that Active Event follows a renamed zone (`ZoneStatus.ZonesDiffer` refetches the event). Agree in the team whether history (`zone_history_entries`) keeps a renamed zone's entries (it does, by `zone_id`).
>
> **Login: ID-19 (sign in), ID-31 (change the password at first login), ID-30 (change the password), ID-32 (sign out) (sprint 5; not started).** Today:
> - main-db has `organizers` (`Organizer`: `Username` as key, `PasswordHash`, `MustChangePassword`), but no account is seeded and nothing reads the table (§9, "Seed arrangørkontoen"; §9.4).
> - Nothing in the Api or the dashboard is protected. The plan from §9.1: JWT bearer in the Api (`Microsoft.AspNetCore.Authentication.JwtBearer`), `[Authorize]` on the controllers and the hub; the dashboard keeps the token and sends it in `Authorization` and through SignalR's `accessTokenFactory`. The dashboard is a standalone static site on another origin, so there are no cookies (§9.1).
> - The dashboard has the look only: `SignIn.razor` (`/sign-in`, `AuthLayout`) opens Home when both fields are filled in; the sidebar's "Sign Out?" dialog opens Sign In; Settings' "Change password" checks the fields (current filled in, at least 10 characters, the same twice) and saves nothing; the username "organizer" is a placeholder (§9.12).
> - Decisions to take with the team before code, starting in `contracts/`: the endpoints (e.g. `POST /auth/login`, `POST /auth/change-password`; sign-out can be client-only with a short-lived token), the token's lifetime and where the dashboard keeps it, the password hash (ASP.NET Core's `PasswordHasher<T>` needs no extra package), how the account and its first password reach a new installation (configuration or user secrets, never the repository; `MustChangePassword = true`), and that ingestion's `GET /events/active` (startup sync) must stay reachable without a user, e.g. with its own key or by leaving that endpoint open. The mobile app talks to ingestion only and is not affected.
> - ID-31 blocks the rest of the dashboard until the password is changed: the dashboard needs a guard on every page, and the Api should refuse other calls while `MustChangePassword` is set.
> - Diagrams to come: C1/C2 ("Logger ind" on the Arrangør edge was removed from C1 on 2026-12-07 until login exists), `c3-dashboard` (Sign In and Settings were left out until they are coded, decided by the user 2026-12-07), the class diagrams, the EER/GR only if `organizers` changes, plus SSD/SD/protocols for signing in.
>
> **Left from sprint 4** (details in §9.14):
> - **PR #71 (`docs/review`)**: every docs review item done, ready for review, not merged (the user decides when). System tests run on 2026-12-07: ID-20 10/10 OK, ID-25 17/18 (TC-05 Fejl, fixed by PR #73).
> - **PR #73** (`fix/id-25-draw-mode-pressed`, ID-25): `aria-pressed`/`aria-expanded` as `"true"`/`"false"`, so the selected drawing mode and collapsed sidebar lists are styled. Open; after the merge, run ID-25's TC-05 again and update `system-test-id25.md`.
> - Jira: ID-20 and ID-26 can be set to Done (code, tests, diagrams and system tests are in place); tell the team that counts are participants now, not positions added up, and that the capacity toasts became the sidebar's circles.
> - Clicked through in a browser by no one yet: ID-35's Delete event (Active Event, Edit Event, History) and ID-36's Delete zone (Active Event, Edit Event). Try the mobile app against `Ingestion – offline` for ID-29 (sends at the interval).
> - Open team decisions and questions are in §9.13 (ID-17 after the heatmap dots, sharing outside the area, a phone that keeps sharing after its event is deleted, where the 90 % rule lives, the consent text's grid cells). Do not change ID-17, UC5 or §1.3/§1.4 until the team has decided.

---

## 1. Systemet (fra C2-diagrammet)

CrowdControl viser et live heatmap over, hvor deltagere befinder sig til et event (fx en festival).

**Personer**

- **Event-Participant** – deltager i eventet, giver samtykke og deler sin position via mobil-appen.
- **Event Holder** – medarbejder hos arrangøren, der overvåger eventet og opretter events/zoner i dashboardet.

**Én arrangør pr. system (single-tenant).** Hver installation tilhører én arrangør. Der er ingen kunder/organisationer og ingen brugeradministration i systemet: udviklerne opretter arrangørens konto (seedet via EF Core-migration med hashet kodeord), og arrangøren skal ændre kodeordet ved første login.

**Containere**

| Container | Teknologi | Ansvar |
|---|---|---|
| Mobile app | JavaScript, HTML (mobilbrowser) | Læser position via Geolocation API i et givent interval og sender den pseudonymt. Serveres som statisk indhold af ingestion-server. |
| Ingestion-server | Java, Spring Boot | Modtager positioner, validerer dem mod aktive events og eventområder, rate-limiter og publicerer til køen. Serverer mobil-appen. |
| Event-database | PostgreSQL | Kopi af aktive events: ID, tidsrum og område. Ejes af ingestion-server. Ended events are deleted automatically (ID-39, §9.5). |
| Message broker | RabbitMQ | Kø med positioner (Java → C#) og exchange med event-ændringer (C# → Java). |
| Processing-server | C#, ASP.NET Core | Login, events, aggregation into grid cells, history, zones. Offers REST + SignalR only; it does not serve the dashboard. |
| Main Database | PostgreSQL | Tabeller: users (arrangørens konto), events, heatmap, zones. Ejes af processing-server. |
| Dashboard | C# Blazor WebAssembly | Live heatmap and an admin panel for creating zones etc. A standalone static site (its own dev server locally, port 5111), in its own solution `dashboard/`. |

**Kommunikation**

| Fra → Til | Hvad | Protokol |
|---|---|---|
| Mobile app → Ingestion-server | Sender positioner | REST, JSON/HTTPS |
| Mobile app → Ingestion-server | Henter statisk indhold | HTTPS |
| Ingestion-server → Event-database | Læser/skriver aktive events og eventområder | JDBC, SQL |
| Ingestion-server → RabbitMQ | Publicerer positioner | AMQP |
| RabbitMQ → Processing-server | Leverer positioner | AMQP |
| Processing-server → RabbitMQ | Publicerer EventCreated / EventUpdated / EventDeleted | AMQP |
| RabbitMQ → Ingestion-server | Leverer event-ændringer | AMQP |
| Ingestion-server → Processing-server | Henter aktive events ved opstart | REST, JSON/HTTPS |
| Processing-server → Main Database | Læser/skriver bruger, events, zoner, heatmap | EF Core, SQL |
| Processing-server → Dashboard | Pusher live-opdateringer | SignalR, WebSocket |
| Dashboard → Processing-server | Fetches the current heatmap snapshot (`GET /heatmap`) | REST, JSON/HTTPS |
| Dashboard → Processing-server | Lists, creates, edits and deletes events and zones (`/events`, `/events/{eventId}/zones`) | REST, JSON/HTTPS |
| Dashboard → Processing-server | Henter historik (planned: `HeatmapHistory` is still TODO, ID-37/38) | REST, JSON/HTTPS |

**Aktører**

- **Arrangør** – står for at afholde et event og vil have visuelle oversigter over, hvor deltagerne befinder sig på bestemte tidspunkter.
- **Deltager** – deltager i et event og ønsker den bedst mulige oplevelse ved eventet.

**Epics** (Jira-projekt `ID`; stories, acceptkriterier og use case-resuméer i `docs/architecture/analyse/krav/user-stories.md`. I user stories hedder Event Holder "Arrangør" og Event-Participant "Deltager")

| Epic | Stories | Indhold |
|---|---|---|
| ID-5 Håndtér samtykke & privatliv | ID-14, 15, 18, 21, 22 | Aktivt samtykke; information om indsamlede data og opbevaringstid før samtykke; stop deling; automatisk stop når eventet slutter; vis om positionen deles lige nu. |
| ID-6 Del position | ID-16, 20, 28, 29, 40 | Pseudonym deling; antal deltagere vises kun for eventets zoner; arrangøren bestemmer sendeintervallet; rate limiting pr. enhed; nøjagtighed i meter på hver position, så upræcise data kan frasorteres. |
| ID-7 Administrér event | ID-13, 23, 24, 33, 35 | Opret/redigér/slet event; liste over kommende og aktive events (med navn, tidsrum, zoner og status); et oprettet/redigeret event modtager positioner inden for 30 sekunder. |
| ID-8 Administrér zone | ID-25, 26, 27, 34, 36 | Opret/redigér/slet zoner; maks. antal deltagere pr. zone med notifikation, når antallet når 90 % af kapaciteten, og markering ved overskridelse; ny zone vises straks med antal deltagere. |
| ID-9 Overvåg event | ID-17, 41 | Live heatmap (positioner samlet i grid-celler) og antal deltagere pr. zone, opdateret ved hver ny data uden genindlæsning; positioner uden for eventets område og tidsrum afvises af ingestion-server. |
| ID-10 Se historik | ID-37, 38, 39 | Liste over afholdte events (navn, tidsrum, område på kort); afspil heatmap og zonetal for et valgt tidsinterval; automatisk sletning af aggregerede data efter 24 måneder. |
| ID-11 Log ind & administrér konto | ID-19, 30, 31, 32 | Log ind (præoprettet konto, ingen adgang til dashboard eller API uden login); skift kodeord ved første login; ændre kodeord (kræver nuværende kodeord); log ud. |

Konsekvenser for arkitekturen:

- Ingestion-server rejects positions outside an active event's area and time span, so they are never sent to processing-server. It sends `sessionId`, the position and `eventId` on.
- **Zones are handled only in processing-server (decided 2026-12-01).** Zones are created there, and processing-server alone decides which zones a position lies in (`Boundary.Contains` in the C# domain), and counts them and checks capacity. Ingestion-server does not need the zones.
  - Until the cleanup is done, Java still looks up the zones (`Event.zonesContaining`, `FilteredPosition`) and sends `zoneIds` in `PositionReceived.v1`, where the field is required. C# ignores it.
  - The cleanup is a breaking contract change and is not part of ID-25 (best with ID-26, agree with the Java developer): `PositionReceived.v2` without `zoneIds`, then remove the zone lookup from Java (`FilteredPosition`, `PosData`, `Event.zonesContaining`) and `ZoneIds` from the C# `PositionReceived`.
- Sendeinterval og eventets sluttid skal kunne hentes af mobil-appen (via ingestion-server), da appen skal sende i det valgte interval og stoppe automatisk. Done for the interval with `GET /events/{eventId}` (ID-29, §9.6); stopping at the end time is ID-21.
- Hver position har nøjagtighed i meter (`accuracy` fra Geolocation API), som sendes med hele vejen til processing-server, så upræcise positioner kan frasorteres før zone-optælling (ID-40).
- Raw positions are not persisted. Only participant counts per event and zone at a timestamp are stored (history entries, §1.4, not grid cells), and they are deleted automatically after 24 months (fast opbevaringstid, ikke konfigurerbar). An event is deleted completely, with its zones, 24 months after it ended (§9.4). Opbevaringstiden står som fast tekst på samtykkesiden.

### 1.1 Begreber

| Begreb | Betydning |
|---|---|
| Event | Et arrangement med navn, start- og sluttid, et område tegnet som polygon på et kort og et sendeinterval. Status: kommende, aktiv eller afsluttet. |
| Zone | Et navngivent delområde inden for et events område (fx "Bøgescenen Sektion A") med en valgfri kapacitet (maks. antal deltagere). Arrangøren får en notifikation, når antallet når 90 % af kapaciteten, og zonen markeres, når kapaciteten overskrides. |
| Sendeinterval | Hvor ofte mobil-appen sender deltagerens position. Sættes af arrangøren pr. event. |
| Samtykke | Deltagerens aktive accept af positionsdeling. Kan trækkes tilbage med stop-knappen (session-ID'et slettes i browseren) og ophører automatisk ved eventets sluttid. |
| Position | Koordinater, nøjagtighed i meter og tidspunkt, sendt pseudonymt med et tilfældigt session-ID. Aggregerede data er anonyme. |
| Historik | Aggregerede positionsdata (antal deltagere i eventet og zonerne over tid), som slettes efter 24 måneder. |

### 1.2 Use cases

Én use case pr. epic (UC1–UC7, resuméer og stories i `docs/architecture/analyse/krav/user-stories.md`):

- **Deltager:** UC1 Håndtér samtykke & privatliv, UC2 Del position (primær).
- **Arrangør:** UC2 Del position (sekundær), UC3 Administrér event, UC4 Administrér zone, UC5 Overvåg event, UC6 Se historik (primær), UC7 Log ind & administrér konto.
- **System:** UC6 Se historik (automatisk sletning efter 24 måneder).

**UC3 Administrér event (ID-7)**, fully dressed (påbegyndt):

- *Aktør:* Arrangør.
- *Basis-sekvens:* Systemet viser en liste over kommende og aktive events samt "Opret nyt event". Arrangøren vælger at oprette et nyt event eller åbne et eksisterende.
- *Scenarie A, opret nyt event:*
  1. Systemet viser felter til navn, start- og sluttid.
  2. Arrangøren udfylder felterne.
  3. Systemet viser et kort.
  4. Arrangøren tegner eventets område som en polygon ved at vælge hjørnerne.
  5. Systemet gemmer eventet.

### 1.3 Heatmap grid: how it works and what was considered (2026-10-28)

**How positions become cells** (`GridAggregator.Add` in `processing-server/src/CrowdControl.Application/MonitorEvent/`):

```csharp
int x = (int)Math.Floor((longitude - _minLon) / _cellSizeLon);
int y = (int)Math.Floor((latitude - _minLat) / _cellSizeLat);
```

- The origin is the south-west corner of the event polygon's bounding box (the smallest latitude and longitude of its corners). The maximum is not used.
- The cell size is **fixed**: `cellSizeLat` 0.0002° and `cellSizeLon` 0.00035°, about 22 × 22 m at 55° N (a degree of longitude is shorter than a degree of latitude there, which the larger `cellSizeLon` compensates for).
- So `x` is "how many whole cells east of the origin", **not a percentage** of the polygon's width. A percentage would be `(longitude - minLon) / (maxLon - minLon)` and would make cells grow with the event. Here a larger event gets more cells, not larger cells, so the counts in all cells are comparable as density. Example: a position 100 m east and 50 m north of the origin is cell (floor(100/22), floor(50/22)) = (4, 2), however large the event is.
- The `GridAggregator(string eventName)` constructor puts the origin at (0, 0) and is no longer used by the Api: since ID-26, `LiveEventMonitor` builds a `GridAggregator(Event)` per running event for every snapshot (§9.11), so indices like `x = 35922` are gone.

**Polygons with irregular shapes** (L-shaped, rotated, jagged):

- The grid covers the polygon's bounding box, so some cells lie fully or partly outside the polygon.
- Cells fully outside never get positions: ingestion rejects positions outside the event's area, and a snapshot only contains cells with at least one position. Those cells are never sent or drawn.
- Cells on the polygon's edge only count the positions that are inside the area. The edge looks stepped at the cell resolution (about 22 m); a smaller cell size gives a finer edge.
- Zone counts do not depend on the grid at all: `Boundary.Contains` (in the C# domain; it was `PolygonHelper.IsInside` before ID-25) tests each position against the zone's exact polygon, whatever its shape.

**Alternatives considered:**

- **Polar coordinates (distance and angle from the event's centre)** were suggested for irregular polygons and **rejected**:
  - Rings and sectors give cells whose area grows with the distance from the centre, so the same count means a different density depending on where the cell is. The centre looks empty and the edge looks full at the same density. A heatmap shows density, so it needs equal-area cells (squares or hexagons).
  - An irregular polygon has no natural centre. For a long or L-shaped area, rings around a centre fit the shape worse than squares, and polar cells stick out of the polygon just as much.
  - Distances in metres need a projection from latitude/longitude.
- **Sending each cell's centre (latitude/longitude) instead of its indices:** **keep the indices.**
  - `(x, y)` is the cell's identity. Doubles have rounding problems when finding "the same cell" in two snapshots. (This point used to argue that history stores cells; it does not, see §1.4.)
  - The server counts in indices anyway; the snapshot shows the grid as it is.
  - The client can compute a cell's centre or corners in one line (`minLon + (x + 0.5) * cellSizeLon`, see `map.js`). If that becomes a burden, `HeatmapSnapshot.v2` can send the centre as well as the indices.
- **Renaming `x`/`y` to `column`/`row`:** the contract describes them as "Column index" and "Row index", but renaming the JSON fields breaks the contract. Do it in `HeatmapSnapshot.v2` together with `eventId` and `zoneId` (section 9), so there is one breaking change instead of two. Until then `GridCell` and the DTOs keep `X`/`Y`, so the Application model, the DTOs and the contract use the same names. Local loop variables can be named `column`/`row` (as in `FakeHeatmapFeed`).
- **A rotated grid:** if an event area lies at an angle (rows of stalls and stages not aligned north/south), the grid can be rotated along the polygon's main axis, with the angle sent in the snapshot (`rotation`). The cells stay equal-area squares. Only worth doing if it actually looks wrong on the map.

Changing the aggregation or the snapshot affects `GridAggregator`, the contract (a new version), both sets of DTOs and history, so agree on it first.

### 1.4 History is stored as participant counts, not grid cells (team decision, recorded 2026-12-01)

**Grid cells are not stored in the database.** History (ID-37, ID-38, ID-39) consists of "snapshots" (history entries): the number of participants in an event, and in each of its zones, at a given timestamp.

- **`HistoryEntry`**: a weak entity of `Event`. Key: the event's key + `timestamp`. Attribute: `participantCount`.
- **`ZoneHistoryEntry`**: a weak entity of `Zone`. Key: the zone's key + `timestamp`. Attribute: `participantCount`.
- ID-38 plays these counts back over time. ID-39 deletes history entries older than 24 months.
- Do **not** suggest storing grid cells (`x`, `y`, `count`) or a `cell` attribute on `HistoryEntry`. Earlier text in this file that says history stores grid cells is outdated.
- **The live heatmap keeps grid cells** (ID-17): `GridAggregator` and the snapshot over SignalR still use them. Only the database stores counts instead of cells.
- **`participantCount` is the number of distinct participants** inside the event (`HistoryEntry`) or a zone (`ZoneHistoryEntry`) at a timestamp, not the number of positions. A participant is counted once per window by `sessionId`.
- **`sessionId` is never persisted.** It may only live in memory in processing-server while counting; main-db only gets `participant_count`.
- **`PositionReceived` v1 stays as it is.** `eventId` is the history FK, `latitude`/`longitude` feed the live grid and the zone lookup, `sessionId` is used for distinct counting, `accuracy` for the 50 m filter (ID-40) and `timestamp` for the window. `zoneIds` is **not** used (ID-25, decision 9, 2026-12-01): history decides the zones itself with `Boundary.Contains` (§9.4), and `zoneIds` is removed in v2.

The EER and GR diagrams for main-db (made for ID-39) follow this model: `Organizer`, `Event` (natural key `name` + `startTime` as `{PPK}` in the EER, since EER only lists natural keys), `Zone` (weak, `name {PPK}`), `HistoryEntry` and `ZoneHistoryEntry`. Surrogate keys such as `event_id` are only introduced when mapping to the relational schema/GR diagram.

### 1.5 Dashboard mockup (Balsamiq, added 2026-12-01)

The team's Balsamiq mockup is the **target design for the finished dashboard**. It shows the end product, not what exists today. Source: Balsamiq Cloud, project **SEP3**, board "New board 1" (<https://balsamiq.cloud/svx64zp/p4fmaj5/rA310>, readable with the Balsamiq MCP tools). An export is in `docs/architecture/design/balsamiq/board.png`, and the screen-by-screen description with the mapping to user stories is in `docs/architecture/design/balsamiq/README.md`. The project "CrowdControl – Dashboard" in the same space has 12 older/separate boards; the SEP3 board is the one the team pointed to.

**Screens:** a shared sidebar (DASHBOARD › Active Events with `+`, HISTORY › Past Events, PROFILE › Settings / Sign Out); Home (counters for active, upcoming and past events, quick guide, privacy text); Active Event – Overview (live map, participants in the event area, zone list with count/capacity, % and red "Over capacity"); Create/Edit Event (one window for the event and its zones: form, map drawing tools, zones table); Settings (dashboard, read-only data filtering, history, profile/password); History (From/To/Show, map at a moment, zone table with Now/Peak/Peak at); Sign In; confirmation pop-ups for deleting an event or a zone and signing out. The Blazor pages in `dashboard/src/CrowdControl.Dashboard/Pages/` follow these screens.

**What the mockup implies beyond today's code and `contracts/`** (each still needs its own story and team agreement, §10):

- **Counts are participants, not positions** ("Participants in event area: 812", "452 / 500 participants"). Done in ID-26: `count` is the number of participants at their latest position (§9.11).
- **History needs zone counts over time**: Now, Peak and Peak at per zone and for the whole event, at a chosen moment. The fields of `HeatmapHistory` are still `TODO` (ID-37/38).
- **A participant count for the whole event area**, not only per zone and per cell, in the live snapshot.
- **Zones are created and edited in the Create/Edit Event window**, with optional max capacity and a computed "Notify at 90 %". Creating zones is ID-25 (§9.3); capacity is ID-27.
- ~~**Settings has a "Default send interval"**~~ Left out (decided 2026-12-03): the send interval is only set per event, in Create/Edit Event. No global setting and no endpoint for it.
- **"Live – updated 3 s ago"** uses the snapshot's `timestamp` (decision 5 in §9).
- **Read-only values shown in Settings** (90 %, 50 m, 24 months, the time zone, "next automatic deletion") must match the fixed values in the code; they are shown, not configured.
- **Password rule "at least 10 characters"** for ID-30. ID-31 (change password at first login) has no screen on the board.
- **Delete confirmations** state the consequences: a deleted event stops receiving positions; a deleted zone disappears from the overview but its positions still count in the heatmap.
- **The dashboard's UI is English, like the mockup (team decision, 2026-12-02, §10).** Copy the labels as they are.
- **The sidebar (Balsamiq "Templates") is in `Layout/NavMenu.razor`:** the logo (`wwwroot/img/crowdcontrol-logo.svg`) links to Home, the `+` next to Active Events goes to `/create-event`, and Settings goes to `/settings`. Sign Out opens the "Sign Out?" dialog, which leads to `/sign-in`; it signs nothing out until login exists (ID-19, ID-32).

### 1.6 Visual style: clean and minimal (added 2026-12-01)

The Balsamiq mockup (§1.5) decides **what** is on each screen; `docs/architecture/design/balsamiq/material-dashboard.png` decides **how it looks**. It is a screenshot of Creative Tim's free "Material Dashboard" (Bootstrap 5.3, MIT license; source: <https://github.com/creativetimofficial/material-dashboard-free>, live demo: <https://demos.creative-tim.com/material-dashboard-free/pages/dashboard.html>). The team wants the finished dashboard to look like it, with a **clean, minimalistic look**:

- Light grey page background; the sidebar is a floating white card with rounded corners and a margin to the viewport edges.
- Active nav item: light grey with bold text, the same for Settings and the events (decided 2026-12-03; it used to be Material Dashboard's dark gradient); other nav items are plain text with a light hover.
- Content in white cards with rounded corners (0.5rem), a thin `#e5e5e5` border and an almost invisible shadow. Stat cards have a label, a large number and a small dark icon tile on the right.
- A breadcrumb top bar without a background, and a page title with a muted subtitle.
- Small uppercase grey table headers, thin row borders, tabular numbers.
- Colour only for meaning: green for good numbers, amber at 90 % of a zone's capacity (ID-27), red for over capacity and destructive actions (Delete event/zone). Everything else is neutral greys and the dark accent.

**The stylesheets (in use since 2026-12-02, team decision).** `wwwroot/index.html` links, in this order:
1. `lib/material-dashboard/css/material-dashboard.min.css`: Material Dashboard 3 v3.2.0's compiled CSS (441 KB, MIT, `LICENSE.md` next to it, which must stay there), from `assets/css/` in the repository above. It includes Bootstrap 5.3.3, so it replaced the Blazor template's `lib/bootstrap/`. Its classes (Bootstrap utilities such as `d-flex` or `mt-3`, and its own components) may be used where `theme.css` has nothing. Its JavaScript (`assets/js/`: sidebar toggles, scrollbars, Chart.js) is not used; Blazor does that work.
2. `css/theme.css`: CrowdControl's own look, which wins where both style the same thing.
3. `css/app.css`: Blazor's validation, error and loading UI, and page helpers such as `.event-map`.

**Icons:** Material Symbols Rounded, the icon font Material Dashboard uses, self-hosted like Inter: `wwwroot/fonts/material-symbols/MaterialSymbolsRounded.woff2` (375 KB, one static instance: weight 400, not filled, 24 px), from Google Fonts / <https://github.com/google/material-design-icons> (Apache 2.0, `LICENSE.txt` next to it). `theme.css` declares it with `@font-face`. An icon is its name as text: `<span class="material-symbols-rounded" aria-hidden="true">add</span>`; the names are on <https://fonts.google.com/icons>. A filled or bolder variant needs another file.

**`theme.css`** contains:
- Design tokens as CSS variables (`--cc-*`). The values are taken from Material Dashboard's compiled CSS: Inter, text `#262626`/`#737373`, page `#f5f5f5`, borders `#e5e5e5`/`#d4d4d4`, radius 0.375rem/0.5rem, the dark gradient `#42424a → #191919`, and success `#4caf50`, warning `#fb8c00`, danger `#f44335`, info `#1a73e8`. The rules and class names are our own.
- Components with the prefix `cc-`: layout and sidebar, nav, cards and stat cards, buttons, forms (including Blazor's `invalid` and `validation-message`), tables, badges, capacity bars, zone items, the map's drawing tools, alerts, confirmation dialogs, toasts, sign-in, and empty/loading states.
- The prefix keeps it from clashing with Material Dashboard's and Bootstrap's classes.
- **Pitfall:** Material Dashboard styles bare elements (e.g. `h1 { font-size: 3rem }`), so element defaults in `theme.css` are written as `.cc-app :where(h1)` (the specificity of one class), not `:where(.cc-app) h1` (zero), or Material Dashboard wins.

**Dark theme (2026-12-04, branch `feat/dark-mode`, not part of a user story; the user asked for it).** Settings › Dashboard has a "Dark mode" on/off switch (`cc-switch`, a `button` with `role="switch"`). `wwwroot/js/theme.js`, loaded in `<head>` before the page is drawn, sets `data-theme` and `data-bs-theme` on `<html>`: the system's choice (`prefers-color-scheme`) until the user picks one, which is remembered in `localStorage` (`cc-theme`). `theme.css` has a `:root[data-theme="dark"]` block that gives the `--cc-*` tokens dark values (the dark accent turns light). **A new colour goes in as a token with a value in both blocks**, never as a fixed colour in a rule. The map's OpenStreetMap tiles are inverted in dark mode (only `.leaflet-tile-pane`, so area, zones and heatmap keep their colours), and the logo has a light copy, `img/crowdcontrol-logo-dark.svg`, swapped with `cc-logo--light`/`cc-logo--dark`. Not tried in a browser by Claude (the Chrome extension was not connected).

**How it is used:** `MainLayout` gives every page the `cc-app cc-layout` frame with `cc-sidebar` and `cc-main`. The template's `MainLayout.razor.css` and `NavMenu.razor.css` are deleted, and its look is removed from `app.css`. The pages move to the `cc-` classes one at a time (see the next-session box).

**Font:** Inter 4.1 is self-hosted, so the dashboard does not depend on a font CDN. Inter 4.1 is self-hosted, so the dashboard does not depend on a font CDN. It is a single variable file covering all weights, `wwwroot/fonts/inter/InterVariable.woff2` (352 KB), from <https://github.com/rsms/inter>, under SIL OFL 1.1 (`LICENSE.txt` next to it, which must stay there). `theme.css` declares it with `@font-face` as `InterVariable`. There is no italic file, so the browser slants the regular one. To update the font, take `web/InterVariable.woff2` and `LICENSE.txt` from a newer release zip.

---

## 2. Grundprincip: uafhængigt arbejde via Dependency Inversion

D'et i SOLID er *Dependency Inversion*: kode afhænger af abstraktioner (interfaces), ikke af konkrete implementeringer. *Dependency Injection* er værktøjet, der leverer implementeringen udefra. Målet er, at alle kan arbejde uafhængigt af hinanden på tre niveauer:

1. **Mellem containerne** – Java og C# må ikke vente på hinanden. Løses med fælles kontrakter i `contracts/` (contract-first). Hver side bygger mod en fake af den anden.
2. **Inde i hver container** – Ports & Adapters (hexagonal arkitektur). Hver adapter er sit eget modul, så den, der laver RabbitMQ, ikke træder på den, der laver databasen.
3. **Frontends mod backends** – mobil-appen og dashboardet udvikles mod fakes/mocks.

**Afhængighedsreglen:** alle pile peger indad.

```
domain  ←  application  ←  adapters  ←  bootstrap (composition root)
```

- `domain` har ingen afhængigheder (ingen Spring, ingen JDBC, ingen RabbitMQ).
- `application` afhænger kun af `domain` og definerer porte (interfaces).
- Hver adapter afhænger kun af `application` plus sin egen teknologi.
- Kun `bootstrap` (Java) / `Api` (C#) kender alle moduler og laver DI-wiringen.

Reglen håndhæves af byggesystemet (Maven-moduler / .NET project references), ikke kun af aftale. Hvis nogen importerer en Spring-klasse i `domain` eller `application`, skal compileren fejle.

**Hver service ejer sin egen database og sine egne migrationer.** Java: Flyway til Event-database. C#: EF Core migrations til Main Database. Ingen delt database.

---

## 3. Repo-struktur (monorepo)

```
CrowdControl/
├── CLAUDE.md
├── README.md
├── docker-compose.yml               # RabbitMQ + main-db + event-db (both postgres:17)
├── .gitignore  .editorconfig
├── docs/architecture/
│   ├── analyse/
│   │   ├── krav/                    # user-stories.md, non-functional-requirements.md
│   │   └── ssd/                     # systemsekvensdiagrammer
│   ├── design/
│   │   ├── balsamiq/                # dashboard mockup (board.png + README.md, §1.5) and the
│   │   │                            # visual reference material-dashboard.png (§1.6)
│   │   ├── c1/                      # systemkontekst (drawio)
│   │   ├── c2/                      # containere (drawio)
│   │   ├── c3/                      # komponenter pr. container (drawio)
│   │   ├── c4/                      # kode, klassediagrammer pr. komponent (drawio)
│   │   ├── klassediagram/           # hele systemet (PlantUML)
│   │   ├── sekvensdiagrammer/
│   │   ├── kommunikationsprotokol/  # HTTP- og AMQP-protokoller (PlantUML)
│   │   └── Databasediagrammer/      # EER and GR diagrams for main-db (drawio, §1.4)
│   ├── test/                        # written system tests (system-test-id20.md, system-test-id25.md)
│   └── styles/                      # fælles PlantUML-stil (Astah-farver): astah-style.iuml
│                                    # (sekvens), class-style.iuml (klasser)
│
├── contracts/                       # Det ENESTE der deles på tværs af containere
│   ├── openapi/
│   │   ├── ingestion-api.yaml       # POST /positions            (mobil → Java)
│   │   └── processing-api.yaml      # GET/POST /events, GET /events/active, GET/PUT/DELETE /events/{eventId},
│   │                                # POST /events/{eventId}/zones, DELETE …/zones/{zoneId}, /heatmap, /history (→ C#)
│   ├── asyncapi/
│   │   ├── messaging.yaml           # positions-kø + event-exchange
│   │   └── dashboard.yaml           # SignalR hub /hubs/heatmap (C# → dashboard)
│   └── schemas/
│       ├── signalr/                 # messages pushed to the dashboard
│       │   └── HeatmapSnapshot.v1.json
│       ├── rabbitMQ/                # beskeder på køen/exchangen
│       │   ├── PositionReceived.v1.json
│       │   ├── EventCreated.v1.json
│       │   ├── EventUpdated.v1.json
│       │   └── EventDeleted.v1.json
│       ├── rest/                    # request bodies for the REST APIs
│       │   ├── CreateEventRequest.v1.json   # POST /events (dashboard → C#, ID-13)
│       │   ├── CreateZoneRequest.v1.json    # POST /events/{eventId}/zones (dashboard → C#, ID-25)
│       │   └── EditEventRequest.v1.json     # PUT /events/{eventId} (dashboard → C#, ID-33)
│       └── shared/
│           └── common.v1.json       # GeoPoint, Polygon, Zone, Event (AMQP + REST)
│
├── mobile-app/                      # plain HTML/JS/CSS, no build tool
│   ├── index.html                   # samtykke-knap
│   ├── styles.css                   # the page's styling
│   └── app.js                       # GET /events/{eventId}, then Geolocation API → POST /positions
│
├── ingestion-server/                # Java 21, Spring Boot 4.1.1, Maven multi-module
│   ├── pom.xml                      # parent, packaging=pom
│   ├── mvnw  mvnw.cmd  .mvn/
│   ├── domain/
│   ├── application/
│   ├── adapter-rest-in/             # @RestController POST /positions
│   ├── adapter-rabbit-in/           # lytter på EventCreated/Updated/Deleted
│   ├── adapter-rabbit-out/          # RabbitPositionPublisher
│   ├── adapter-persistence-jdbc/    # JDBC + Flyway-migrationer til event-db (§9.5)
│   ├── adapter-processing-client/   # REST: hent aktive events ved opstart
│   ├── adapter-in-memory/           # fakes af alle out-porte til lokal kørsel
│   └── bootstrap/                   # @SpringBootApplication + @Configuration
│                                    # pom'en pakker mobile-app/ som static/
│
├── processing-server/               # C#, .NET solution (åbnes i Rider)
│   ├── CrowdControl.Processing.sln
│   ├── .run/                        # Rider: Infrastructure (docker compose), Api – offline/lokal/LAN
│   ├── src/
│   │   ├── CrowdControl.Domain/                     # grid-aggregering, entiteter
│   │   ├── CrowdControl.Application/                # use cases + interfaces; MonitorEvent/ holds
│   │   │                                            # GridAggregator and the snapshot model
│   │   ├── CrowdControl.Infrastructure.Persistence/ # EF Core + migrationer (main-db)
│   │   ├── CrowdControl.Infrastructure.Messaging/   # RabbitMQ consumer/publisher
│   │   └── CrowdControl.Api/                        # host: REST, SignalR hub, Program.cs,
│   │                                                # Contracts/ (DTOs + ToDto()), StartupLinks
│   └── tests/
│       ├── CrowdControl.Domain.Tests/
│       ├── CrowdControl.Application.Tests/
│       └── CrowdControl.Api.IntegrationTests/
│
├── dashboard/                       # C#, .NET solution (opened in Rider), standalone static site
│   ├── CrowdControl.Dashboard.sln
│   ├── .run/                        # Rider: Dashboard – offline/lokal/LAN
│   ├── src/
│   │   ├── CrowdControl.Dashboard.Core/     # no packages: Contracts/ (DTOs per contracts/),
│   │   │                                    # Ports/ (IHeatmapFeed, IEventsApi, IHistoryApi),
│   │   │                                    # State/ (EventLists, ZoneStatus, HistorySummary, …)
│   │   ├── CrowdControl.Dashboard.Adapters/ # SignalRHeatmapFeed, HttpEventsApi, a fake per port
│   │   │                                    # (FakeHeatmapFeed, FakeEventsApi, FakeHistoryApi,
│   │   │                                    # FakeSmukfest), UnavailableHistoryApi, ApiAddress,
│   │   │                                    # AddHeatmapFeed()/AddEventsApi()/AddHistoryApi()
│   │   └── CrowdControl.Dashboard/          # Blazor WASM: Pages, Components, Layout, Services/MapService,
│   │                                        # wwwroot (map.js, lib/material-dashboard, css/theme.css); Program.cs = composition root
│   └── tests/
│       └── CrowdControl.Dashboard.Tests/    # contract tests + FakeHeatmapFeedTests
│
└── tools/
    └── participant-simulator/           # dev tool: simulated phones through the whole pipeline (§4.1)
        ├── CrowdControl.Simulator.sln   # own solution, no references to the others
        ├── src/CrowdControl.Simulator/  # console app, no packages: Contracts/ (DTOs after contracts/),
        │                                # Simulation/ (Festival, Participant, InvalidPositions, FestivalRun, …)
        └── tests/CrowdControl.Simulator.Tests/   # contract tests (JSON schemas + ingestion-api.yaml fields),
                                                  # movement, invalid kinds, send schedule, options
```

The dashboard follows the dependency rule `Core ← Adapters ← Dashboard`, enforced by project references. It has no domain layer: business rules stay in processing-server. There are no project references between `dashboard/` and `processing-server/`; the DTOs exist on both sides, and `contracts/` keeps them in sync (contract tests on both sides).

Java-adapterne ligger fladt med `adapter-`-præfiks (ikke i en `adapters/`-undermappe). Det er nemmere i IntelliJ, og de sorteres sammen alfabetisk.


---

## 4. IDE-opsætning

- Roden `CrowdControl/` er oprettet i IntelliJ som **Empty Project** med git-repository.
- `ingestion-server/` er tilføjet via **File → New → Module → Spring Boot** (Maven, Java 21, JDK liberica-21, groupId `dk.crowdcontrol`).
- IntelliJ kan ikke arbejde ordentligt med C#. `processing-server/` åbnes i **Rider** (`CrowdControl.Processing.sln`). Begge IDE'er peger på samme repo.
- `dashboard/` is its own solution (`CrowdControl.Dashboard.sln`) and is opened in a second Rider window.
- Udviklingsmiljøet er Windows. Maven køres med `.\mvnw.cmd` fra `ingestion-server/`.
- Both C# solutions target `net10.0`, so the **.NET 10 SDK** must be installed (`dotnet --list-sdks`). With only SDK 9, every project fails with `NETSDK1045`. `dotnet new classlib` on a machine with SDK 9 also defaults to `net9.0`, so check `TargetFramework` in new projects.

### 4.1 Kørsel (fælles run-konfigurationer)

Alle har de samme konfigurationer ved den grønne startknap. De ligger i git og må ikke laves lokalt i stedet (detaljer og fejlfinding i `README.md`).

| Tilstand | Ingestion (Spring-profil) | Api (launch-profil → miljø) | Docker compose |
|---|---|---|---|
| `offline` | `offline`: in-memory fakes, ingen RabbitMQ/event-db | `offline` → `Offline`: ingen RabbitMQ (main-db bruges stadig til migrationer) | Nej |
| `lokal` | `lokal`: rigtig infrastruktur, binder kun til `127.0.0.1` | `lokal` → `Development`, `localhost:5262` | Ja, startes før |
| `LAN` | `lan`: starter en Cloudflare quick tunnel (`cloudflared`) og printer et offentligt HTTPS-link. HTTPS er krævet af Geolocation API | `lan` → `Development`, `0.0.0.0:5262`, printer et link pr. LAN-IP | Ja, startes før |

- **IntelliJ:** `.run/` i roden (`Infrastructure (docker compose)`, `Ingestion – offline/lokal/LAN` som Maven-konfigurationer med `-pl bootstrap -am spring-boot:run`; `-am`, så søskendemoduler bygges med i stedet for at blive hentet fra `~/.m2`).
- **Rider:** `processing-server/.run/` (`Infrastructure (docker compose)` with `../docker-compose.yml`, `Api – offline/lokal/LAN`) and `dashboard/.run/` (`Dashboard – offline/lokal/LAN`). Rider only sees the `.run/` next to the open solution, so the docker configuration exists in both the root `.run/` and `processing-server/.run/`, and the Api and the dashboard are started from two Rider windows (a compound cannot span two solutions). The `launchSettings.json` of the Api and the dashboard only contain the three profiles (Api on 5262, dashboard on 5111); do not add `http`/`https` profiles.
- **VS Code:** `.vscode/launch.json` + `tasks.json` (de eneste filer i `.vscode/`, der er i git). Compounds `Alt – lokal` og `Alt – LAN` starter ingestion, Api og dashboard sammen. They build the Api once first (preLaunchTask) and start it with the built output; the dashboard builds itself, since the two solutions no longer share any project.
- **Dashboard** (`Dashboard – …`, port 5111) is a standalone static site and the only way to open the dashboard; the Api serves REST + SignalR only. It calls the Api via `ApiBaseUrl` in `wwwroot/appsettings.json` (`http://{host}:5262`, `{host}` = the host name the dashboard was opened on). The Api allows the dashboard's origin via CORS (`Dashboard:Origins`; all origins in Development/Offline).
- **Fake data:** the dashboard uses `FakeHeatmapFeed` when it is opened with `?feed=fake` (http://localhost:5111/?feed=fake), and the real Api otherwise. `Dashboard – offline` opens that address (`launchUrl`), so it runs without the Api and docker. The launch profile's environment cannot make this choice: .NET 10 fixes a standalone WebAssembly app's environment at build time (`WasmApplicationEnvironmentName`, written into `dotnet.js`), so `ASPNETCORE_ENVIRONMENT` never reaches the browser and `IsEnvironment(...)` in the dashboard's `Program.cs` is always `Development` during development.
- **Storage in the Api:** `Persistence:Mode` in the Api's `appsettings.json` chooses the repositories. `Database` (the default since 2026-12-01, in all three modes) uses the EF Core repositories (`EfEventRepository`, `EfHistoryRepository`) against main-db (§9.4), so docker's main-db must be running. `InMemory` keeps events and history in memory, so they are lost when the Api restarts. A hosted PostgreSQL such as **Neon** is used when `ConnectionStrings:MainDb` is set in user secrets (the Api has a `UserSecretsId`; loaded in Development and Offline) or as the environment variable `ConnectionStrings__MainDb`; never in `appsettings.json`. `MainDbConnectionString.Normalize` accepts both Npgsql's format and Neon's `postgresql://` URL, and the Api logs `main-db: host:port/database` at startup. Use Neon's direct connection (recommended for migrations), not the pooler. Steps in `README.md` ("Hosted main-db (Neon)"). Added for ID-39 (2026-12-01); the team's Neon project exists since 2026-12-01. The environment variable only wins in `Development`: in `Offline`, `Program.cs` adds user secrets after the environment variables, so a Neon user secret cannot be overridden there, and `Api – offline` writes to Neon (a test event was created there by mistake on 2026-12-02 and deleted). To test against docker's main-db with a Neon secret set, start the Api in `lokal` with `ConnectionStrings__MainDb` set and check the logged host. `MainDbContext` and `Database.Migrate()` are registered in both modes, so the tables are created in main-db either way. Manual requests for the event endpoints are in `processing-server/src/CrowdControl.Api/Events.http`.
- **Participant simulator (`tools/participant-simulator/`, added 2026-12-03):** a dev tool for testing the whole pipeline without real phones. `dotnet run --project tools/participant-simulator/src/CrowdControl.Simulator` (options after `--`, `--help` lists them) needs ingestion and the Api in `lokal` or `LAN` and docker. It waits up to 3 minutes for both, creates "Simuleret festival <time>" (the dashboard's made-up Smukfest area with its five stages as zones), waits up to 30 s until ingestion knows it (ID-23), lets `--participants` phones (default 200) send at the event's interval, and stops at the end time (ID-21) or on Ctrl+C, then deletes the festival (ID-35) unless `--keep` or `--event <id>` (an existing event) is given. `--bad-share` (default 0.05 per valid send) adds invalid positions that each hit one check: outside the area (422), the same position again at once (429, ID-28), 80 m accuracy (202, dropped in C#, ID-40), a timestamp before the start (422, ID-41). The status line counts expected answers per kind; exit code 3 means a check answered differently, 1 that a server was not reachable. In VS Code: `Simulator – festival` and the compound `Alt – simuleret festival` (everything in `lokal` plus the simulator). **From a teammate's PC:** the host runs ingestion and the Api in `LAN` (both listen on all interfaces), and the Api prints `Simulator (LAN):` with `--api`/`--ingestion` for each LAN IP; the other PC needs only the .NET 10 SDK. Same network only (the Cloudflare tunnel covers ingestion but not the Api). In the dashboard only heatmap cells show (zones say "No data yet" until HeatmapSnapshot v2); zone counts and history are in main-db (README has the query). Times from ingestion have up to nine decimals, so the simulator reads them with `IngestionTime.Parse`.
- Links are printed at startup by `bootstrap/…/startup/` (Java) and `Api/StartupLinks.cs` (C#: the Api's address and the dashboard's, each also per LAN IP, plus the fake-data link and the simulator command). The dashboard's dev server (`WebAssembly.DevServer`) cannot be extended and only prints `Now listening on`, which is why the Api prints the dashboard's links. New applications must print their link too.

---

### 4.2 Developer setup (moved from the next-session box, 2026-12-04)

**Neon (team's main-db, set up 2026-12-01):** if the Api logs `main-db: localhost:5434/maindb` (docker) instead of a `….neon.tech` host, or the user asks about the database, suggest connecting to Neon. Each developer runs this once in their own terminal, from any folder, with the team's Neon URL in place of the placeholder:

```bash
dotnet user-secrets set "ConnectionStrings:MainDb" "postgresql://<user>:<password>@<host>.neon.tech/neondb?sslmode=require&channel_binding=require" --id d0927609-eee8-4d73-90ba-85a6780428e0
```

The URL contains the password: it is shared privately in the team or copied from the Neon console (Connect, connection pooling off). It must **never** be written in this file, in git or in the chat; tell the user to paste it only into their own terminal. Keep the quotes, since the URL contains `&`. Check with `dotnet user-secrets list --id d0927609-eee8-4d73-90ba-85a6780428e0` (prints the password, own terminal only), then start the Api and look for the `neon.tech` host in the log. Details in README ("Hosted main-db (Neon)").

Machine state (one developer's Windows machine; others may differ): the .NET 10 SDK, Docker Desktop and `gh` (logged in as iMannys) are installed. Docker's `bin` folder may be missing from the PATH of an older terminal; restart the terminal or IDE. The Windows service `postgresql-x64-18` is stopped and set to Manual; since main-db moved to port 5434 it no longer conflicts, so it can be started again if needed.

## 5. Ingestion-server (Java) – Maven multi-module

### 5.1 Parent-pom (`ingestion-server/pom.xml`)

```xml
<?xml version="1.0" encoding="UTF-8"?>
<project xmlns="http://maven.apache.org/POM/4.0.0"
         xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance"
         xsi:schemaLocation="http://maven.apache.org/POM/4.0.0 https://maven.apache.org/xsd/maven-4.0.0.xsd">
    <modelVersion>4.0.0</modelVersion>

    <parent>
        <groupId>org.springframework.boot</groupId>
        <artifactId>spring-boot-starter-parent</artifactId>
        <version>4.1.1</version>
        <relativePath/>
    </parent>

    <groupId>dk.crowdcontrol</groupId>
    <artifactId>ingestion-server</artifactId>
    <version>0.0.1-SNAPSHOT</version>
    <packaging>pom</packaging>
    <name>ingestion-server</name>

    <properties>
        <java.version>21</java.version>
    </properties>

    <modules>
        <module>domain</module>
        <module>application</module>
        <module>adapter-rest-in</module>
        <module>adapter-rabbit-in</module>
        <module>adapter-rabbit-out</module>
        <module>adapter-persistence-jdbc</module>
        <module>adapter-processing-client</module>
        <module>adapter-in-memory</module>
        <module>bootstrap</module>
    </modules>

    <dependencyManagement>
        <dependencies>
            <dependency><groupId>dk.crowdcontrol</groupId><artifactId>domain</artifactId><version>${project.version}</version></dependency>
            <dependency><groupId>dk.crowdcontrol</groupId><artifactId>application</artifactId><version>${project.version}</version></dependency>
            <dependency><groupId>dk.crowdcontrol</groupId><artifactId>adapter-rest-in</artifactId><version>${project.version}</version></dependency>
            <dependency><groupId>dk.crowdcontrol</groupId><artifactId>adapter-rabbit-in</artifactId><version>${project.version}</version></dependency>
            <dependency><groupId>dk.crowdcontrol</groupId><artifactId>adapter-rabbit-out</artifactId><version>${project.version}</version></dependency>
            <dependency><groupId>dk.crowdcontrol</groupId><artifactId>adapter-persistence-jdbc</artifactId><version>${project.version}</version></dependency>
            <dependency><groupId>dk.crowdcontrol</groupId><artifactId>adapter-processing-client</artifactId><version>${project.version}</version></dependency>
            <dependency><groupId>dk.crowdcontrol</groupId><artifactId>adapter-in-memory</artifactId><version>${project.version}</version></dependency>
        </dependencies>
    </dependencyManagement>
</project>
```

Parent-pom'en har **ingen** `<dependencies>` og **ingen** `spring-boot-maven-plugin`. Versioner på Spring-artefakter arves fra `spring-boot-starter-parent`; interne moduler får version fra `<dependencyManagement>`.

### 5.2 Hvert moduls dependencies

Hvert modul har `<parent>` = `dk.crowdcontrol:ingestion-server:0.0.1-SNAPSHOT`. Spring Boot 4 har opdelte starters (fx `spring-boot-starter-webmvc`, ikke `-web`) med hver sin `-test`-starter.

| Modul | Main-dependencies | Test-dependencies |
|---|---|---|
| `domain` | *(ingen)* | `org.junit.jupiter:junit-jupiter` |
| `application` | `domain` | `org.junit.jupiter:junit-jupiter` |
| `adapter-rest-in` | `application`, `spring-boot-starter-webmvc`, `spring-boot-starter-validation` | `spring-boot-starter-webmvc-test`, `spring-boot-starter-validation-test` |
| `adapter-rabbit-in` | `application`, `spring-boot-starter-amqp` | `spring-boot-starter-amqp-test` |
| `adapter-rabbit-out` | `application`, `spring-boot-starter-amqp` | `spring-boot-starter-amqp-test` |
| `adapter-persistence-jdbc` | `application`, `spring-boot-starter-jdbc`, `spring-boot-starter-flyway`, `org.flywaydb:flyway-database-postgresql`, `org.postgresql:postgresql` (scope runtime) | `spring-boot-starter-jdbc-test`, `spring-boot-starter-flyway-test`, `spring-boot-testcontainers`, `org.testcontainers:testcontainers-postgresql`, `org.testcontainers:testcontainers-junit-jupiter` |
| `adapter-processing-client` | `application`, `spring-boot-starter-restclient` | – |
| `adapter-in-memory` | `application`, `spring-boot-starter` | `org.junit.jupiter:junit-jupiter` |
| `bootstrap` | `application`, alle `adapter-*`, `spring-boot-starter` | `spring-boot-starter-test` |

Kun `bootstrap` har dette i sin pom, så kun det modul bygges til en kørbar jar:

```xml
<build>
    <plugins>
        <plugin>
            <groupId>org.springframework.boot</groupId>
            <artifactId>spring-boot-maven-plugin</artifactId>
        </plugin>
    </plugins>
</build>
```

Flyway-migrationer ligger i `adapter-persistence-jdbc/src/main/resources/db/migration/`. De kommer med på classpath, og Spring Boot finder dem automatisk.

### 5.3 Pakkestruktur

`@SpringBootApplication` scanner kun sin egen pakke og underpakker. Application-klassen skal derfor ligge øverst, og hvert modul har sin egen underpakke (ingen delte pakker mellem moduler):

| Pakke | Modul |
|---|---|
| `dk.crowdcontrol.ingestion` | Application-klassen i `bootstrap` |
| `dk.crowdcontrol.ingestion.domain` | `domain` |
| `dk.crowdcontrol.ingestion.application` | `application` (fx `.port.in`, `.port.out`, `.service`) |
| `dk.crowdcontrol.ingestion.adapter.rest` | `adapter-rest-in` |
| `dk.crowdcontrol.ingestion.adapter.rabbit` | `adapter-rabbit-in` / `adapter-rabbit-out` (brug evt. `.in` / `.out`) |
| `dk.crowdcontrol.ingestion.adapter.persistence` | `adapter-persistence-jdbc` |
| `dk.crowdcontrol.ingestion.adapter.processing` | `adapter-processing-client` |
| `dk.crowdcontrol.ingestion.adapter.inmemory` | `adapter-in-memory` |

### 5.4 Domæne og porte

- **Domain:** `Event`, `Boundary`, `Zone`, `GeoPoint`, `Position`, `FilteredPosition`, `SessionId`
- **In-porte:** `ReceivePositionUseCase`, `ApplyEventChangeUseCase`, `GetEventInfoUseCase`, `SyncActiveEventsUseCase`, `DeleteEndedEventsUseCase`
- **Out-porte:** `PositionPublisher`, `ActiveEventRepository`, `ActiveEventSource`, `RateLimiter`
- **Services:** `ReceivePositionService`, `ApplyEventChangeService`, `GetEventInfoService`, `SyncActiveEventsService`, `DeleteEndedEventsService`

`ActiveEventSource` dækker både "hent aktive events fra C# ved opstart" (REST-adapter) og "lyt på ændringer" (Rabbit-adapter), med en in-memory-fake til lokal kørsel.

### 5.5 Eksempel: port, service og wiring

Porten ligger i `application` og ejes af den, der bruger den:

```java
public interface PositionPublisher {
    void publish(Position position);
}

public class ReceivePositionService implements ReceivePositionUseCase {
    private final ActiveEventRepository events;
    private final PositionPublisher publisher;
    private final RateLimiter rateLimiter;

    public ReceivePositionService(ActiveEventRepository events,
                                  PositionPublisher publisher,
                                  RateLimiter rateLimiter) {
        this.events = events;
        this.publisher = publisher;
        this.rateLimiter = rateLimiter;
    }

    @Override
    public void receive(Position p) {
        if (!rateLimiter.allow(p.sessionId())) throw new RateLimitExceeded();
        if (!events.isInsideActiveEvent(p))   throw new OutsideActiveEvent();
        publisher.publish(p);
    }
}
```

Servicen har **ingen** Spring-annotationer. Wiringen sker i `bootstrap`:

```java
@Configuration
class UseCaseConfig {
    @Bean
    ReceivePositionUseCase receivePosition(ActiveEventRepository e,
                                           PositionPublisher p,
                                           RateLimiter r) {
        return new ReceivePositionService(e, p, r);
    }
}
```

Profiler afgør, hvilken implementering der bruges:

```java
// adapter-rabbit-out
@Component @Profile("!offline")
class RabbitPositionPublisher implements PositionPublisher { ... }

// adapter-in-memory
@Component @Profile("offline")
class LoggingPositionPublisher implements PositionPublisher { ... }
```

Med `--spring.profiles.active=offline` skal Java-serveren kunne køre helt uden RabbitMQ, event-db og C#-serveren. Bemærk: `offline`-profilen skal også slå DataSource- og Flyway-autokonfiguration fra (fx via `spring.autoconfigure.exclude` i `application-offline.properties`), ellers forsøger Boot at forbinde til databasen ved opstart. Tjek de præcise klassenavne for Spring Boot 4, da autokonfigurationerne er flyttet til nye pakker.

---

## 6. Processing-server (C#) – .NET solution

### 6.1 Oprettelse med `dotnet` CLI

Kør fra `CrowdControl/processing-server`:

```bash
dotnet new sln -n CrowdControl.Processing --format sln

dotnet new classlib    -n CrowdControl.Domain                     -o src/CrowdControl.Domain
dotnet new classlib    -n CrowdControl.Application                -o src/CrowdControl.Application
dotnet new classlib    -n CrowdControl.Infrastructure.Persistence -o src/CrowdControl.Infrastructure.Persistence
dotnet new classlib    -n CrowdControl.Infrastructure.Messaging   -o src/CrowdControl.Infrastructure.Messaging
dotnet new web         -n CrowdControl.Api                        -o src/CrowdControl.Api

dotnet new xunit -n CrowdControl.Domain.Tests          -o tests/CrowdControl.Domain.Tests
dotnet new xunit -n CrowdControl.Application.Tests     -o tests/CrowdControl.Application.Tests
dotnet new xunit -n CrowdControl.Api.IntegrationTests  -o tests/CrowdControl.Api.IntegrationTests

dotnet sln add src/*/*.csproj tests/*/*.csproj
```

### 6.2 Project references (følger afhængighedsreglen)

```bash
dotnet add src/CrowdControl.Application reference src/CrowdControl.Domain
dotnet add src/CrowdControl.Infrastructure.Persistence reference src/CrowdControl.Application
dotnet add src/CrowdControl.Infrastructure.Messaging   reference src/CrowdControl.Application
dotnet add src/CrowdControl.Api reference \
  src/CrowdControl.Application \
  src/CrowdControl.Infrastructure.Persistence \
  src/CrowdControl.Infrastructure.Messaging
```

`Application` does not know any DTOs: `GridAggregator` (in `Application/MonitorEvent/`, one folder per use case) returns its own model (`HeatmapSnapshot`, `GridCell`, `ZoneCount`). The Api maps it with `ToDto()` to its own DTOs in `Api/Contracts/`, which must match `contracts/schemas/signalr/HeatmapSnapshot.v1.json` (checked by `HeatmapSnapshotContractTests`). The Api does not serve the dashboard; it offers REST + SignalR only and allows the dashboard's origin via CORS.

### 6.3 Porte og composition root

Hvert Infrastructure-projekt eksponerer en extension-metode (`AddPersistence`, `AddRabbitMqMessaging`, `AddFakeMessaging`), så `Program.cs` forbliver tyndt.

```csharp
// Application (ports live next to their use case, one folder per use case)
public interface IReceivePositionUseCase { Task HandleAsync(PositionReceived position, CancellationToken ct); }
// ManageEvent/
public interface IEventRepository      { Task SaveAsync(Event e, CancellationToken ct); Task UpdateAsync(Event e, CancellationToken ct);
                                         Task<bool> DeleteAsync(Guid id, CancellationToken ct); … }
public interface IEventChangePublisher { Task PublishCreatedAsync(Event e, CancellationToken ct);
                                         Task PublishUpdatedAsync(Event e, CancellationToken ct);
                                         Task PublishDeletedAsync(Guid eventId, CancellationToken ct); }
// MonitorEvent/
public interface ILiveEventMonitor     { void EventChanged(Event e); void EventDeleted(Guid eventId); }
// RecordHistory/
public interface IHistoryRepository    { Task<int> DeleteOlderThanAsync(DateTime cutoff, CancellationToken ct); … }

// Api/Program.cs  (composition root, shortened)
builder.Services.AddPersistence(builder.Configuration);
builder.Services.AddSignalR();
builder.Services.AddSingleton<LiveEventMonitor>();
builder.Services.AddSingleton<ILiveEventMonitor>(sp => sp.GetRequiredService<LiveEventMonitor>());
builder.Services.AddHostedService<HeatmapBroadcaster>();   // sends HeatmapUpdated over the hub
builder.Services.AddHostedService<HistoryRecorder>();
builder.Services.AddSingleton<IReceivePositionUseCase, ReceivePositionService>();
builder.Services.AddScoped<EventService>();

if (builder.Environment.IsEnvironment("Offline") || builder.Environment.IsEnvironment("Testing"))
    builder.Services.AddFakeMessaging();      // LoggingEventChangePublisher; no positions are received
else
    builder.Services.AddRabbitMqMessaging(builder.Configuration);   // RabbitMqPositionConsumer + publisher
```

Arkitekturtests kan tilføjes med NetArchTest (C#) og ArchUnit (Java).

### 6.4 Dashboard (C#) – .NET solution

The dashboard is its own solution in `dashboard/` (structure in section 3). It is a client, so it has no domain layer; it has ports & adapters on a small scale instead:

- **`CrowdControl.Dashboard.Core`**: a plain classlib with **no packages**. `Contracts/` holds the DTOs, written by hand against `contracts/`; `Ports/` holds the interfaces the UI depends on (today `IHeatmapFeed` and `IEventsApi` (list, create, get, edit and delete events, create and delete zones; ID-13/24/25/33/35/36) and the provisional `IHistoryApi` (ID-37/38, §9 next-session box); later e.g. `IAuthApi`). UI state and pure UI logic go in `State/`: today `EventLists` (the sidebar's lists, ID-24) , `ZoneStatus` (a zone's count and level) and `HistorySummary` (History's Now/Peak table); later e.g. the 90 % notification.
- **`CrowdControl.Dashboard.Adapters`**: implementations of the ports (`SignalRHeatmapFeed`, and a fake per port such as `FakeHeatmapFeed`), plus `ApiAddress`. Packages: `Microsoft.AspNetCore.SignalR.Client` and `Microsoft.Extensions.DependencyInjection.Abstractions`. Must run in WebAssembly (no server libraries).
- **`CrowdControl.Dashboard`**: the Blazor WASM project (pages, layout, `MapService` with the JS interop to `map.js`). `Program.cs` is the composition root: `AddHeatmapFeed(api, useFake)` picks the fake when the page address has `?feed=fake` (section 4.1).

```csharp
// Core/Ports
public interface IHeatmapFeed : IAsyncDisposable
{
    event Func<HeatmapSnapshotDto, Task>? SnapshotReceived;
    Task StartAsync(CancellationToken cancellationToken = default);
}

// Dashboard/Program.cs  (composition root)
builder.Services.AddHeatmapFeed(api, sp => FakeFeedRequested(sp.GetRequiredService<NavigationManager>().Uri));
builder.Services.AddScoped<MapService>();
```

New Api calls from the dashboard become a port in Core, a real adapter and a fake in Adapters, and start in `contracts/` (section 10).

The layout and screens follow the Balsamiq mockup (§1.5), and the styling follows §1.6 (`wwwroot/css/theme.css` on top of Material Dashboard).

---

## 7. Mobile-app

- "Appen" er udelukkende et sted, hvor brugeren accepterer at dele sin geolocation. Den skal på sigt embeddes i et andet system.
- Kun `index.html` (information om indsamlede data og opbevaringstid på 24 måneder, samtykke-knap, stop-knap, status for deling) og `app.js` (Geolocation API → `POST /positions` i det interval, arrangøren har valgt, med et pseudonymt `sessionId`; stopper automatisk ved eventets sluttid). The styling is in `styles.css`, linked from `index.html`; no inline CSS (§10). Ingen frameworks, intet build-værktøj (ingen npm/Vite).
- `ingestion-server/bootstrap/pom.xml` kopierer `mobile-app/` til `static/` med `maven-resources-plugin:copy-resources` (fase `process-resources`), så siden serveres af ingestion-server uden et manuelt kopi-trin. Bevidst ikke som `<resource>`, da IntelliJ så viser mappen som `mobile-app [bootstrap]`. Kør derfor ingestion-server via Maven (`spring-boot:run`) eller med "Delegate IDE build/run actions to Maven" slået til, hvis mobil-appen skal serveres.
- Payloaden i `app.js` skal følge `contracts/openapi/ingestion-api.yaml`.

---

## 8. Root `.gitignore`

```
.idea/  *.iml  .vs/  .vscode/*  *.user  *.DotSettings.user
!.vscode/launch.json  !.vscode/tasks.json  !.vscode/extensions.json
target/  bin/  obj/  TestResults/  node_modules/
.env
```

`.run/` (begge steder) og de tre `.vscode/`-filer skal være i git (afsnit 4.1).

Note: `dist/` must **not** be ignored, so a vendored library that keeps its files under `dist/` can be committed as it is (the dashboard's former `lib/bootstrap/dist/` was one; Material Dashboard now lives in `lib/material-dashboard/css/`).

Git-repoet skal ligge i `CrowdControl/` (roden), ikke inde i `ingestion-server/`. Den `.gitignore`, Initializr lavede i `ingestion-server/`, må gerne blive liggende.

CI uses path filters: `processing-server/**` only builds the Api solution, `dashboard/**` only the dashboard solution, `ingestion-server/**` only the Java part, and `tools/participant-simulator/**` only the simulator (`simulator.yml`). `contracts/**` builds all four.

---

## 9. Status og næste skridt

**Gjort**

- [x] Rodprojekt `CrowdControl/` oprettet i IntelliJ som Empty Project med git.
- [x] `ingestion-server/` genereret med Spring Initializr (Spring Boot 4.1.1, Maven, Java 21, groupId `dk.crowdcontrol`) med starters: amqp, flyway, jdbc, validation, webmvc, flyway-database-postgresql, postgresql + tilhørende test-starters.

- [x] `ingestion-server/pom.xml` omskrevet til parent-pom (afsnit 5.1); de ni moduler oprettet med dependencies jf. afsnit 5.2.
- [x] `IngestionServerApplication` flyttet til `bootstrap/` i pakken `dk.crowdcontrol.ingestion`; tomme pakker lagt jf. afsnit 5.3.
- [x] `offline`-profil (`bootstrap/src/main/resources/application-offline.properties`, hed tidligere `local`) slår DataSource-, JDBC-, Flyway- og Rabbit-autokonfiguration fra. `contextLoads()` kører med `@ActiveProfiles("offline")`.
- [x] `.\mvnw.cmd clean verify` er grøn. Root `.gitignore` er oprettet, og første commit er lavet på `main`.
- [x] `processing-server/` oprettet jf. afsnit 6 (`dotnet new sln --format sln`, da .NET 10 ellers laver `.slnx`). (`Api` served the dashboard until it was moved to `dashboard/`, see 9.1.) Launch-profilen `offline` sætter miljøet `Offline` (hed tidligere `local`/`Local`). `dotnet build` + `dotnet test` er grønne.
- [x] `contracts/` med skabeloner: OpenAPI (`POST /positions`, `GET /events/active`, `GET /history`), AsyncAPI (`positions`-kø, `event-changes`-exchange) og JSON-schemas uden felter.
- [x] `docker-compose.yml`: RabbitMQ (5672, UI 15672), main-db (5434, `maindb`), event-db (5433, `eventdb`; PostgreSQL since 2026-12-02, was PostGIS, §9.5). Bruger/password: `crowdcontrol`. Forbindelserne står i Java `application.properties` og C# `appsettings.json`.
- [x] `mobile-app/` (afsnit 7).
- [x] EF Core i `Infrastructure.Persistence`: Npgsql-provider, snake_case-navne, tom `MainDbContext`, `AddPersistence(IConfiguration)` og `Configurations/` til `IEntityTypeConfiguration<T>`. `Api` kører `Database.Migrate()` ved opstart i Development/Offline. `dotnet-ef` er lokalt værktøj (`processing-server/dotnet-tools.json`; kør `dotnet tool restore`). Ny migration: `dotnet dotnet-ef migrations add <Navn> --project src/CrowdControl.Infrastructure.Persistence --startup-project src/CrowdControl.Api`.
- [x] CI: `.github/workflows/ingestion-server.yml`, `processing-server.yml` og `dashboard.yml` (GitHub Actions) med path-filtre; `contracts/**` triggers all three. `mvnw` er markeret eksekverbar i git.
- [x] Fælles run-konfigurationer for IntelliJ, Rider og VS Code med tilstandene `offline`, `lokal` og `LAN` (afsnit 4.1). Spring-profilen `local` og C#-miljøet `Local` er omdøbt til `offline`/`Offline`. Kørselsvejledning i `README.md`.

**Næste skridt**

- [ ] **Fields in `contracts/`.** Mostly agreed in PR #9: `GET /events/{eventId}` (`EventInfo` with `endTime` and `sendIntervalSeconds` for the mobile app), `POST /positions`, `PositionReceived`, `EventCreated`/`EventUpdated` and `Event`/`Zone`/`Polygon` in `common.v1.json`. `POST /events` (ID-13) was added in PR #33, see §9.2. Still missing: the snapshot changes (HeatmapSnapshot v2 below), deleting events is done (`DELETE /events/{eventId}`, ID-35, §9.9; editing, `PUT /events/{eventId}`, was added for ID-33), editing zones (ID-34; creating zones and `GET /events/{eventId}` were added for ID-25, §9.3, deleting them for ID-36, §9.10), login and passwords (ID-30/31/32), and the fields of `HeatmapHistory` (still `TODO` in `processing-api.yaml`, ID-37/38).
- [ ] Gør acceptkriterierne i `docs/architecture/analyse/krav/user-stories.md` målbare (SMART), fx tærsklen for upræcise positioner (ID-40).
- [x] C1–C4 i drawio og klassediagram for hele systemet i PlantUML (`docs/architecture/design/`). Den gamle `c2.drawio`/`c2.png` og `class-diagram.drawio` er slettet. C4-diagrammerne bruger drawio's C4-elementer med ortogonale (90°) pile: personer `mxgraph.c4.person2` (#6b6477), softwaresystem #3c6bb3, containere #5b9bd5, komponenter #dae8fc, domæne #d5e8d4, eksterne systemer #999999. Planlagte dele tegnes stiplet grå (#eef1f6/#8c9ab3). Sekvens-, protokol- og klassediagrammer laves i PlantUML.
- [ ] Seed arrangørkontoen via EF Core-migration (hashet kodeord fra konfiguration, ikke i repoet; flag for skift ved første login).
- [ ] Reload Maven i IntelliJ og åbn `CrowdControl.Processing.sln` i Rider.
- [x] **Flyt dashboardet til egen mappe/solution (`dashboard/`), se afsnit 9.1.**
- [x] **Moved main-db's host port from 5432 to 5434 (2026-10-29):** a PostgreSQL installed directly on Windows (e.g. the service `postgresql-x64-18`) also uses 5432, so the Api connected to it instead of docker's main-db and failed with `28P01: password authentication failed for user "crowdcontrol"`. Only the host port changed (`"5434:5432"` in `docker-compose.yml`, `Port=5434` in the Api's `appsettings.json`); the container port stays 5432, and event-db (5433) and ingestion are not affected. Merged in PR #29. **Everyone must run `docker compose up -d` once after pulling**, so main-db is recreated with the new port mapping; until then it still listens on 5432 and the Api (now on 5434) cannot connect. Check with `docker compose ps` that main-db shows `0.0.0.0:5434->5432`. The data in the volume is kept.
- [ ] **Central package management:** add a `Directory.Packages.props` to both `processing-server/` and `dashboard/` (separate small PR), so `Microsoft.AspNetCore.*` versions (10.0.13 today) cannot drift apart between the two solutions.
- [ ] **Open question: where does grid aggregation belong?** §3 says `CrowdControl.Domain` holds grid aggregation, but `GridAggregator` lives in `Application/MonitorEvent/`. Decide whether the aggregation rule moves to `Domain` (history does not store grid cells, see §1.4) or whether §3 should be corrected. (The polygon geometry already moved to `Domain` in ID-25: `Boundary.Contains`.)
- [ ] **Open question: the time check trusts the client's clock (ID-41).** `Event.accepts` (`ingestion-server/domain/.../Event.java`) checks the position's `timestamp` from the mobile app against the event's start and end time, not the server's clock. A client can send a timestamp inside the event even when the server's time is outside it, and the position is accepted. Options: check against the server's time when the position is received, or only accept a small difference between `timestamp` and the server's time (e.g. a few seconds plus the send interval). Requires a change in the domain and possibly in `contracts/` (what `timestamp` means), so agree on it in the team first.
- [ ] **HeatmapSnapshot v2 (to-do, no deadline; best done once events and zones exist in the Api).** v1 deliberately describes the snapshot as the Api sends it today, so the dashboard move stayed a pure move. Reviewed on 2026-10-29: a lot is sent along the chain Java → Api → dashboard and never used.

  *Java → Api (`PositionReceived` on the `positions` queue).* Updated for ID-26 (§9.11): `ReceivePositionService` passes the position to `LiveEventMonitor.Add(eventId, sessionId, point, arrival time)` and to history's `ParticipantCounter`:

  | Field | Used in C#? | Consequence |
  |---|---|---|
  | `latitude`, `longitude` | Yes | – |
  | `sessionId` | Yes (since ID-26) | `count` is the number of **participants**: each counts once, at their latest position. |
  | `timestamp` | No | The live window uses the time the Api received the position, so a wrong phone clock cannot keep a participant counted. Counts no longer add up: a participant drops out when their latest position is older than 2 × the send interval (at least 30 s). |
  | `eventId` | Yes (since ID-26) | One `GridAggregator(Event)` per running event and snapshot, with its origin in the event area's south-west corner. |
  | `zoneIds` | No | Java looks up the zones, but C# ignores them and computes them again (`Boundary.Contains`). Decided: C# alone decides (decision 2 below); `zoneIds` is removed in `PositionReceived.v2`. |
  | `accuracy` | Yes | `ReceivePositionService` skips positions above `MaxAccuracyMeters` (50 m, fixed) before counting (ID-40). |

  *Api → dashboard (`HeatmapSnapshot.v1` over SignalR and `GET /heatmap`).* Checked against the code on 2026-12-07: since the heatmap dots were removed (PR #65, ID-20), `map.js` uses no snapshot field, and `minLat`, `minLon`, `cellSizeLat`, `cellSizeLon` and each cell's `x`/`y` are not used by the dashboard. `cells` is only summed into the event area's total (`EventAreaCount`). Active Event shows `timestamp` ("updated N s ago") and the zone counts with their level (`zones`, `ZoneStatus`); `eventName` keeps only the page's own event's snapshots (`ZoneStatus.IsFor`, ID-26) and keys the sidebar's capacity circles (`CapacityBadges`, ID-27). Whether `cells` and the grid fields stay in v2 depends on the ID-17 decision (§9.13).

  *Decisions for v2* (`contracts/schemas/signalr/HeatmapSnapshot.v2.json`):
  1. ~~**What does `count` mean?**~~ Decided (2026-12-01, §1.4): the number of distinct participants (`sessionId`s) at a timestamp, for the event and each zone. The window length is still open for history; live counts use 2 × the send interval, at least 30 s (ID-26, §9.11).
  2. ~~**Who decides which zones a position is in?**~~ Decided 2026-12-01: processing-server alone (§1). `zoneIds` is removed from `PositionReceived` in v2, and Java stops looking up zones. Zone history follows it too (§9.4), so nothing in C# reads `zoneIds` any more.
  3. **`eventId` in the snapshot and `zoneId` on each `ZoneCount`,** so the dashboard tells events and zones apart by ID instead of by name. The aggregator per event exists since ID-26 (§9.11), so only the contract change is left; it would also let `GET /heatmap` pick an event.
  4. ~~**Threshold for `accuracy`**~~ Decided in ID-40: a fixed 50 m in C#. A value per event would need a field in `contracts/`.
  5. **Keep `timestamp` and `eventName`?** They are cheap and useful (e.g. "last updated at …"), but then the dashboard should show them.
  6. **Maybe `windowSeconds`** in the snapshot, so the dashboard can say what the count covers.
  7. **Rename `x`/`y` to `column`/`row`** (see §1.3). Done in v2 so there is one breaking change instead of two.

  Changing the snapshot affects `GridAggregator`/`GridCell`/`ZoneCount` in Application, both sets of DTOs (Api and dashboard), `HeatmapSnapshotMapping`, `map.js`, `FakeHeatmapFeed`, the contract tests on both sides, and history (ID-38), so agree on it in the team first.

### 9.1 Dashboard moved out of processing-server (done 2026-10-28)

The dashboard is its own container in C2, but it used to live in `CrowdControl.Processing.sln`, was served by the Api, and shared its DTOs with the Api through the C# project `CrowdControl.Shared` instead of `contracts/`. It now lives in its own solution `dashboard/` (sections 3, 4.1 and 6.4). Done in PR #19 (contract), #25 (decouple `Application` from `Shared`, move to `dashboard/`), #26 (Core/Adapters/UI) and the documentation PR after it.

**Decisions that still apply:**

- **No domain layer in the dashboard.** It is a client; business rules (grid aggregation, capacity, the 90 % threshold, validation) stay in processing-server, so there is one source of truth.
- **The dashboard is a standalone static site.** The Api offers REST + SignalR only and allows the dashboard's origin via CORS. Serving the published output from the Api through a copy step (as Maven does with `mobile-app/`) was rejected because it couples the builds again. Consequence: login must be token based (see below).
- **No project references between `dashboard/` and `processing-server/`.** The DTOs exist on both sides on purpose; `contracts/schemas/signalr/HeatmapSnapshot.v1.json` keeps them in sync, and both sides have a contract test against it. Code generation (NSwag/Kiota) can be considered when the API grows.
- **Fake data is chosen with `?feed=fake`, not the environment** (section 4.1).

**Still open from the move:**

- [ ] **Login (ID-30/31/32):** JWT bearer in the Api (`Microsoft.AspNetCore.Authentication.JwtBearer`). The dashboard keeps the token and sends it in the `Authorization` header and via `accessTokenFactory` to SignalR. The hub and controllers get `[Authorize]`.
- [ ] **Docker (optional):** a `dashboard` service in `docker-compose.yml` (e.g. nginx) that serves the `dotnet publish` output.
- [ ] **Map zooms to the data** (`map.fitBounds` on the grid's bounds on the first snapshot). Today every map opens on the whole of Denmark (`denmarkBounds` in `map.js`), so an event is small until you zoom in.
- [ ] **Show a status instead of crashing when the Api cannot be reached.** Today `SignalRHeatmapFeed.StartAsync` throws, and Blazor shows "An unhandled error has occurred".

**Lesson about stacked PRs:** #22 and #23 were stacked (`main ← #19 ← #22 ← #23`) and merged within 30 seconds. They went into their already-merged base branches instead of `main`, and #25 had to land them. Avoid stacked PRs. If you use them anyway, merge bottom-up, delete each branch before merging the next, and check that the next PR's base says `main`.

### 9.2 ID-13: create an event (done 2026-11-10)

`POST /events` and `GET /events/active` in processing-server, merged in PR #33 (the PR description has the full list of changes). Contract: `contracts/schemas/rest/CreateEventRequest.v1.json`, and the 201 returns `Event` from `common.v1.json`.

**Decisions that still apply:**

- **IDs are given when an event is saved.** The repository calls `Event.AssignId(Guid.CreateVersion7())`; `Id` is `Guid.Empty` until then, so `EventService` saves before it reads `Id`.
- **`SaveAsync` is for new events, `UpdateAsync` for changes (fixed 2026-12-01).** `EventService.EditAsync` fetches the stored event, calls `Event.Update(...)` and saves it with `IEventRepository.UpdateAsync`. Before the fix, it built a new `Event`, assigned the old ID and called `SaveAsync`. `SaveAsync` assigned a new ID, so `PUT /events/{id}` always returned 500, and the new `Event` would have dropped the zones. `Event.Update` validates with the same rules as the constructor and keeps the ID and the zones. The test fake `FakeEventRepository` now behaves like the real repository; it used to upsert in `SaveAsync`, which hid the bug. `Event.Update` rejects a new area that leaves zones outside (ID-25), and `PUT /events/{eventId}` is in `processing-api.yaml` with `EditEventRequest.v1.json` (ID-33, 2026-12-02).
- **The domain validates itself on construction:** `Event` (name, end after start, interval >= 1), `Boundary` (at least 3 points) and `GeoPoint` (latitude ±90, longitude ±180). The DTOs repeat the simple rules with attributes, so the 400 names the exact field.
- **"The end time must be in the future"** is checked in `EventService`, because the domain does not know the current time. An event that has started but not ended can be created.
- **"Active" means not ended yet** (upcoming and running), so ingestion-server knows an event before it starts.
- **`sendIntervalSeconds` is sent by the arrangør for now**, since `Event` in the contract requires it (ID-29 is a separate story).
- The request uses `DateTimeOffset`, so a time with an offset (`+01:00`) is converted to UTC.

**Follow-ups:**

- [x] **ID-23: publish `EventCreated`** (done 2026-12-02, §9.8). Before, ingestion-server only learned about a new event via `GET /events/active` at its own startup. ID-13's last acceptance criterion ("Ingestion-serveren kender eventet") is met that way; without a restart needs an `IEventPublisher` port with a fake and a RabbitMQ adapter in C#, and a listener in Java's `adapter-rabbit-in`. The contract (`EventCreated.v1.json`, `messaging.yaml`) is already complete.
- [x] **`GET /events/{eventId}`** in `processing-api.yaml` and `EventsController` (done in ID-25, §9.3).
- [x] **Create Event awaits `IEventsApi.CreateEventAsync`** (2026-12-02, branch `fix/id-13-create-event`). `IEventFeed.CreateEvent` was `async void`, so a failed `POST /events` terminated the WebAssembly runtime, and it had no fake. Now `HttpEventsApi` turns 400 into `ApiValidationException`, `FakeEventsApi` creates events in memory with the Api's rules (end in the future and after the start, unique name and start time), and `CreateEvent.razor` shows Danish text per key and only navigates to `/` after a 201. Not tried in a browser yet. After review (PR #49): a double click sends one request (`saving` is set before the first `await`, as in `EditEvent.razor`), the drawn area is only cleared when the error is about the area, every other failure shows a message, `$.` JSON-path keys are normalized in `HttpEventsApi`, and `map.js` removes the old drawing layer before drawing again. After PR #48 and #49, `IEventFeed` and `EventFeed` were deleted: all event calls go through `IEventsApi`.
- [x] **EF Core repositories and a migration** for events, zones and history (2026-12-01, §9.4). `Persistence:Mode` defaults to `Database`.
- [x] **`Zone` has an `Id`** and `EventMapping` sends the event's zones (done in ID-25, §9.3).
- [x] **Team decisions (decided by the user, 2026-12-04):**
  - "The end time must be in the future" is now one of ID-13's acceptance criteria in `user-stories.md`.
  - Validation messages are **English**, like the rest of the dashboard (§10).
  - **Keys follow the audience:** keys that travel over an API (`errors` in a 400, JSON fields) are camelCase, so they match the JSON that was sent (`name`, `endTime`, `area[1].latitude`). Text a user sees is a readable English sentence, never a key. Today the DTO attributes still give `Name`/`Area[1].Latitude`; switching them with `SystemTextJsonValidationMetadataProvider` is on the backlog (§9.12).

### 9.3 ID-25: create zones (done, merged in PR #37 on 2026-12-01)

The roadmap is the team doc "Køreplan: ID-25 Opret zoner" (<https://claude.ai/artifact/2JkDpomS1xmYKFNy5cUf1i>). The user wants to go **one step at a time**: explain the step, get an OK, code only that step, explain what was done, and stop.

| Step | What | Status |
|---|---|---|
| 0 | Fix `EditAsync`/`SaveAsync` so an event with zones can be saved again (§9.2) | Done, on `main` (72e3371) |
| 1 | Decisions (below) | Done |
| 2 | Contract: `CreateZoneRequest.v1.json`, `POST /events/{eventId}/zones`, `GET /events/{eventId}` | Done, merged in PR #37. Nothing reads the new schema until the contract tests in step 4/5. |
| 3 | Domain: `Zone` with ID and validation, `Boundary` containment, `Event.AddZone` rules | Done, merged in PR #37. `Zone(id, name, boundary, capacity?)` is immutable; `Boundary.Contains(GeoPoint)` (ray casting moved from the deleted `PolygonHelper`, on the edge = inside) and `Boundary.Contains(Boundary)` (corners + no crossing edges); `Event.AddZone` throws `ArgumentException` with ParamName `area`/`name`; `Event.Update` rejects an area that leaves a zone outside. `GridAggregator` uses `Boundary.Contains`. |
| 4 | Application + Api: `EventService.AddZoneAsync`, `UpdateAsync`, controller, mapping (`Zones` in `EventMapping`), tests, `Events.http` | Done, merged in PR #37. `EventNotFoundException` (Application) → 404 ProblemDetails (title "Event not found"), also for `PUT /events/{id}`, which used to give 400. Routes use `{eventId:guid}`, so `/events/active` still works. Not tried over HTTP yet (Docker was not running): run requests 9–14 in `Events.http`. The dashboard got `Core/Ports/EventNotFoundException` and `Pages/EventNotFound.razor` (`/events/not-found`) for step 5; neither is used yet. |
| 5 | Dashboard, split in three: 5a port + adapter + fake, 5b map drawing inside the event area, 5c `ZonesPanel` (where it goes is still to agree; `EditEvent.razor` belongs to ID-33) | 5a done, merged in PR #37: `IEventsApi` (`GetEventAsync`, `CreateZoneAsync`), `HttpEventsApi` (404 → `EventNotFoundException`, 400 → `ApiValidationException` with keys normalized to camelCase, e.g. `name`, `area`), `FakeEventsApi` (demo event `DemoEventId` on top of the fake heatmap; "inside" only checked against the bounding box), `AddEventsApi` with the same `?feed=fake` switch, DTOs and contract tests. `EventNotFoundException` is caught by `EventZones.razor` (5b). 5b done, merged in PR #37: temporary page `Pages/EventZones.razor` (`/events/{eventId}/zones`, moves into Edit Event with ID-33) shows the area (grey, dashed) and zones (blue, named) via `showEvent` in `map.js` + `MapService.ShowEventAsync`, zooms to the area, and draws a new zone with the existing `polygonDrawing` (nothing is saved yet). Fixed in `map.js`: `finishDrawing` no longer repeats the first corner (contract `Polygon`), which also affects Create Event (ID-13). 5c done, merged in PR #37: `EventZones.razor` lists the zones, and a drawn zone gets a name field and "Gem zone" (`CreateZoneAsync`); after 201 the returned zone is added and the map redrawn (no new GET). Errors: `name`/`area` are shown in Danish by the page (decision 7), other keys with the Api's text; 404 goes to `/events/not-found`; other failures show "Zonen kunne ikke gemmes". No automatic tests of pages (no bUnit). Tried locally with `?feed=fake` (2026-12-01); not yet against the real Api (needs Docker). |

**Decisions (agreed 2026-12-01):**

1. **Own endpoint, one zone per call:** `POST /events/{eventId}/zones` returns 201 with `Zone` from `common.v1.json`. Zones are not sent in `POST`/`PUT /events`. ID-34/36 become `PUT`/`DELETE /events/{eventId}/zones/{zoneId}`.
2. **"Inside the event area"** means every corner of the zone lies inside the event's polygon **and** no edge of the zone crosses an edge of the event's polygon. Checking only the corners would let a zone stick out of an L-shaped area. **Touching counts as inside:** a corner exactly on the area's edge, or a zone edge running along it, is accepted, so a zone may be as large as the whole event; only an edge that actually crosses out is rejected.
3. **Zones may overlap** each other (e.g. a section in front of a stage inside a larger zone). A participant then counts in both. Remove the overlap part of the `TODO` in `Event.AddZone`.
4. **Zone names are unique within an event, ignoring case** ("Hall A" and "hall a" are duplicates), because the snapshot only identifies zones by name today (`ZoneCount.Name`).
5. **`EventService` gives the zone its ID** (`Guid.CreateVersion7()`) when it creates it; a zone is saved as part of its event and has no repository of its own.
6. **Capacity waits for ID-27.** `CreateZoneRequest` has `additionalProperties: false`, so adding `capacity` later is a visible contract change.
7. **Validation messages** are English from the domain, as in ID-13 (decided 2026-12-04, §9.2). The dashboard shows Danish text per key on `EventZones.razor` ("name" → the name is taken, "area" → outside the event; the page prevents the other causes), with the Api's text for other keys. That is a variant of "the dashboard translates by key" from §9.2, not a team decision.
8. **`GET /events/{eventId}`** is added in the same contract change, because the dashboard needs the event's area to draw zones inside it (step 5).
9. **Zones are handled only in processing-server** (§1): `Boundary.Contains(GeoPoint)` in the C# domain is the one rule for "the position lies in the zone". Removing `zoneIds` and Java's zone lookup is a separate, breaking change outside ID-25.
10. **The edges of an area must not cross each other** (agreed 2026-12-01), for both an event's area (ID-13) and a zone (ID-25): `Boundary`'s constructor rejects a bow tie with ParamName `area`, so the Api answers 400. Only a proper crossing counts; edges that only touch (a figure eight meeting in a corner) are not caught. The rule is in the domain, not in Leaflet: a drawing option (Leaflet.draw `allowIntersection`, Geoman `allowSelfIntersection`) would only help in the browser and is not used; it can be added later as help while drawing. `FakeEventsApi` does not check it.

**After the merge with Edit Event (2026-12-01).** A teammate's Edit-Event work (ID-33, `4fc1cac`) reached main while ID-25 was in progress. The merge (`b526a07`) kept ID-25's `EventService`/`EventsController` and fixed main's build. Follow-ups for whoever owns `EditEvent.razor` (agree in the team):
- Main sent zones inside `POST`/`PUT /events` (`required Zones` in the request DTOs). That broke the build and the contract, and the Api never read them, so the field was removed. Zones are created with `POST /events/{eventId}/zones` (decision 1): `EditEvent.razor`'s "Add zone" only adds to a local list and saves nothing. It can use `IEventsApi.CreateZoneAsync`, or the content of `EventZones.razor` can move into Edit Event as a component.
- **Done (2026-12-02, branch `fix/id-33-save-event`):** "Save Event" awaits `IEventsApi.EditEventAsync` (`PUT /events/{eventId}`) instead of `IEventFeed.EditEvent`. That method was `async void`, so a failed request terminated the WebAssembly runtime, and it had no fake, so `?feed=fake` still called the real Api. The page now shows validation errors, a 404 goes to `/events/not-found`, "Api down" shows a message, and `FakeEventsApi` edits the demo event in memory. `EditEvent` is removed from `IEventFeed`; `CreateEvent` there is still `async void` (ID-13). Tried end to end against Neon: the changed send interval reached ingestion's event-db through `event.updated`. `PUT /events/{eventId}` is now in `processing-api.yaml` with `contracts/schemas/rest/EditEventRequest.v1.json`, checked by contract tests on both sides. The body has no `id` (removed 2026-12-02 before the contract reached main): the event is identified by `eventId` in the path only, and the route has `:guid` like the others, so a path that is not a GUID gives 404. After review: Edit Event converts the Api's UTC times to local time for `datetime-local` (saving used to shift them by the UTC offset), shows Danish text per validation key, and `FakeEventsApi` rejects an end time in the past like the Api. The page has a drawing mode (area or zone): "Save Event" finishes an area edit in progress and sends the new area, also without "Save Area", and "Add zone" saves the drawn zone at once with `IEventsApi.CreateZoneAsync` (Danish text for `name`/`area`, like `EventZones.razor`). The capacity field is not sent until ID-27. Not tried in a browser yet.
- `map.js` `changePolygonDrawing` used to have three bugs (`foreach`, `polygondrawing`, `onMapClickMarker`); they are fixed, and Edit Event uses it to move the saved corners (next-session box).

**Diagrams and tests (2026-12-01, PR #43).**
- **Diagrams (Danish, §10):**
  - new: `ssd/ssd-opret-zone.puml`, `sekvensdiagrammer/sd-opret-zone.puml`, `kommunikationsprotokol/protocol-opret-zone.puml` and `c4/c4-processing-opret-zone.drawio` (now `.asta`, 2026-12-07);
  - updated: C2, both C3s, `c4-processing-aggregering.drawio` (`PolygonHelper` removed) and `klassediagram-system.puml`.
  - C1 is unchanged.
  - The C3/C4 of processing-server show `EfEventRepository` as the default repository. The history classes from §9.4 are not in the C3/C4 or the class diagram yet.
- **Integration tests:** `ZoneEndpointTests` calls the real Api over HTTP with `WebApplicationFactory<Program>` (`ApiFactory`).
  - The environment `Testing` skips RabbitMQ and the main-db migration/seeding (`Program.cs`).
  - `ApiFactory` sets `Persistence:Mode = InMemory`, so the tests need no database.
  - `ContractSchemas` registers `common.v1.json` once for all contract tests.
- **System test:** `docs/architecture/test/system-test-id25.md` is a written specification with 18 cases (rewritten 2026-12-07 for `EventEditor.razor`) and traceability to the automatic tests. Run on 2026-12-07: 17 OK, TC-05 Fejl (see the next-session box).

### 9.4 EF Core mapping of the GR diagram (2026-12-01)

main-db follows the GR diagram (§1.4): `organizers`, `events`, `event_perimeters`, `zones`, `zone_boundaries`, `history_entries`, `zone_history_entries`. Migration `InitialGrSchema` in `Infrastructure.Persistence/Migrations/`.

**Decisions:**

- **The Event aggregate is stored through persistence records** (`Infrastructure.Persistence/Entities/`: `EventRecord`, `EventPerimeterRecord`, `ZoneRecord`, `ZoneBoundaryRecord`), mapped to and from the domain in `EventRecordMapping`. Reason: the corners' order needs a real `corner_no` column, which the domain should not know about, and the domain needs no EF constructors. `HistoryEntry`, `ZoneHistoryEntry` and `Organizer` are flat and mapped directly.
- **PKs are named `id`** (snake_case of `Id`); FKs are `event_id`/`zone_id`.
- **Alternate keys are unique indexes**, not `HasAlternateKey`, since EF Core never lets alternate key values change and name/start time can be edited (ID-33). A duplicate (name, start time) gives a 400 in both `Database` and `InMemory` mode.
- **Compositions cascade:** deleting an event deletes its perimeter, zones and history; deleting a zone deletes its boundary and history.
- **Corners are updated in place by number** when an event is edited, so EF Core updates rows instead of deleting and inserting the same key.
- **`SaveAsync` inserts, `UpdateAsync` updates** (the split from §9.2, merged from main on 2026-12-01). `UpdateAsync` loads the stored rows and copies the domain event onto them (`EventRecordMapping.CopyFrom`); both translate a duplicate (name, start time) into a 400.
- **The repository follows the domain event's zones (changed in ID-36, §9.10).** `UpdateAsync` adds, updates and deletes zone rows so they match the event (`EventRecordMapping.CopyFrom`); a deleted zone loses its boundary and history through the cascade. Editing an event never deletes zones, because `EventService.EditAsync` loads the event with all its zones and `Event.Update` keeps them. Before ID-36, zones missing from the event were kept.
- `history_entries.timestamp` and `zone_history_entries.timestamp` have an index for ID-39's delete query.
- `MainDbModelTests` fail when a configuration changes without a new migration.

**ID-39 delete job (done 2026-12-01):** `DeleteExpiredHistoryService` (Application) deletes event and zone history entries older than 24 months through `IHistoryRepository.DeleteOlderThanAsync` (EF: `ExecuteDeleteAsync`). `ExpiredHistoryCleaner` (Api) runs it at startup and then once a day. Entries exactly 24 months old are kept. **Events that ended more than 24 months ago are deleted completely (decided 2026-12-01, replaces the earlier decision to keep them):** the same service calls `IEventRepository.DeleteEndedBeforeAsync`, and `ON DELETE CASCADE` removes the event's perimeter, zones, zone boundaries and history. The age counts from `end_time`, so a long event is not deleted while it is still within 24 months of its end. Until an event is deleted, it and its zones are kept for history playback (ID-37/38). Besides this job, events are only deleted through `DELETE /events/{eventId}` (ID-35, §9.9), which uses the same cascade.

**Not done:** seeding the organizer account. Zones created with `POST /events/{eventId}/zones` (ID-25, §9.3) are stored through `UpdateAsync`, so real events now get `zone_history_entries`.

**Zones in history follow ID-25's decision 9 (2026-12-01, ID-38):** `ParticipantCounter` keeps the window's positions per event and `sessionId` in memory. At the end of the window, `RecordHistoryService` reads each event's zones from `IEventRepository` (one lookup per event per window) and counts a participant in a zone when at least one of their positions in the window is inside it (`Boundary.Contains`, on the edge counts as inside). The live counts use the same rule. Consequences:
- A zone created during an event is counted from the next window, without ingestion knowing it (ID-23 not needed for this).
- Every zone of the event gets an entry each window, also with 0 participants, so playback (ID-38) can tell "empty" from "no data". Events without positions in the window get no entry.
- Positions for an event that is not in main-db (e.g. ingestion's demo event) are skipped. Before, they made the FK fail and the whole window was lost.

**Demo data (2026-12-01):** `MainDbSeeder` (`Infrastructure.Persistence/Seeding/`) fills an **empty** main-db at startup (after `Migrate()`, Development/Offline, `Persistence:Mode = Database`, `Seed:DemoData = true` in `appsettings.json`). It only runs when the `events` table is empty, so it seeds once and never touches real data; set `Seed:DemoData` to `false` to stop it, also after deleting all events. Content (`Seeding/DemoCatalogue.cs`, 2026-12-02): 35 real Danish events at their real venues, with made-up areas, zones, capacities and counts. **5 running** (Boligmessen in Bella Center, Copenhagen Tech Summit in Forum, Foodexpo in MCH Herning, Copenhagen Games in Royal Arena, Odense Havnefest), placed around the time of seeding; **20 ended**, each at its last real date before seeding (Roskilde Festival, Smukfest, Northside, Tinderbox, Copenhell, Folkemødet, Distortion, Aalborg Karneval, Ferie for alle, Bogforum, Aarhus Festuge, Kulturnatten, Copenhagen Pride, Tønder, Skagen, Jelling, Heartland, Langelandsfestival, Odense Blomsterfestival, Vig), so they ended within a year and ID-39 keeps them; **10 upcoming**, the first ten again at their next date (named with the year, e.g. "Roskilde Festival 2027"). Every event has 2–5 zones; some go over their capacity. History entries every 5 minutes (about 100,000 rows) follow the time of day in Danish time (festivals busiest in the evening, expos at midday), so the first start against an empty Neon takes a while. Neon and event-db were emptied completely on 2026-12-02 (team decision) and seeded with this catalogue. Built through the domain, so it follows the same rules as the Api. The organizer account is not seeded (separate to-do). On the shared Neon database, whoever starts the Api first against an empty database seeds it for the whole team.

### 9.5 Ingestion's event-db (ID-39, 2026-12-02)

`JdbcActiveEventRepository` (`adapter-persistence-jdbc`) stores ingestion's copy of the active events in event-db, with the tables from `V1__create_active_events.sql`: `events`, `event_perimeters`, `zones`, `zone_boundaries`. `InMemoryActiveEventRepository` is now only used with `offline`. `DeleteEndedEventsService` (Application) deletes events whose `end_time` has passed, through `ActiveEventRepository.deleteEndedBefore`; `EndedEventCleaner` (bootstrap) runs it at startup and then every `crowdcontrol.cleanup.interval` (1 h). An event that ends exactly at the cut-off is kept, like in C#. `ON DELETE CASCADE` removes the event's corners, zones and zone corners.

**Decisions:**

1. **event-db always runs in docker, never on Neon.** It is rebuilt from `GET /events/active` at every start, every `POST /positions` looks an event up, so it must be local, and a shared event-db would mix events from developers whose Apis use different main-dbs.
2. **Plain PostgreSQL instead of PostGIS** (`postgres:17`, the same image as main-db, but its own container, port 5433, database and volume). The rule "the position lies in the event's area" stays in the domain (`Event.accepts`, `Boundary.contains`), so it exists once, works in `offline` and is tested without a database. Moving it into SQL (`ST_Covers`) would duplicate it and risk a different edge rule than C# ("on the edge = inside"). PostGIS can be added later with a new migration if a spatial query is needed. Changes NFR-I4 and C2/C3 (team's OK needed).
3. **Areas are stored as numbered corners** (`corner_no` from 0), the same shape as main-db (§9.4). Zones are read back ordered by ID; their order has no meaning.
4. **Ingestion logs `event-db: host:port/database` at startup** (`EventDbLogger`, not with `offline`), since main-db and event-db have tables with the same names and a wrong port would otherwise go unnoticed.

**Notes:**

- `createOrReplace` replaces the whole event, its area and zones in one transaction, which fits `EventCreated`/`EventUpdated` (both carry the whole event). ID-23's listener uses it and `delete` directly (§9.8).
- **Solved in ID-35 (§9.9):** an event deleted in the Api while ingestion is down waits as `EventDeleted` in the durable queue; if the message was lost (RabbitMQ down when publishing), `SyncActiveEventsService` removes the event at the next start, since `GET /events/active` no longer returns it.
- `./mvnw clean verify` needs Docker: `JdbcActiveEventRepositoryTest` runs against `postgres:17` with Testcontainers (GitHub Actions' `ubuntu-latest` has Docker).
- The demo event (`DemoEventSeeder`) is written to event-db in `lokal`/`LAN` and gets new times at every start.

### 9.6 ID-28 and ID-29: rate limit and send interval (2026-12-02)

Coded on branch `feat/id-28-29-send-interval`, in four steps.

**ID-29: the mobile app sends at the event's interval.**
- The organiser sets the interval in the event form (`EventEditor.razor`, a dropdown from 10 s to 10 min, `Core/State/SendIntervals`).
- `GET /events/{eventId}` in ingestion-server (`EventInfoController` → `GetEventInfoUseCase` → `GetEventInfoService`) returns `EventInfo` from `ingestion-api.yaml`. Upcoming and running events give 200; unknown or ended events (at or after the end time) give 404 (`EventNotFoundException`); an ID that is not a UUID gives 400.
- `app.js` fetches it on consent (`fetchSendInterval`) and only then creates the session ID and starts `setInterval` with `sendIntervalSeconds`. 404 shows "Eventet findes ikke eller er afsluttet." and does not start sharing; other failures show the usual error text. The fixed `INTERVAL_MS = 5000` is gone.

**ID-28: the rate limit follows the event's interval.**
- **Decided 2026-12-02:** a device may get one position through per **80 % of the event's send interval** (`Event.minTimeBetweenPositions()`, e.g. 8 s for 10 s). The 20 % is tolerance for network delay. A position rejected with 422 (outside the area or time span) **counts towards the limit**, so a client cannot send positions outside the area as often as it likes. NFR-F7 and the 429 description in `ingestion-api.yaml` say the same.
- `ReceivePositionService` now looks up the event first (unknown event: 422, without using the allowance), then asks `RateLimiter.allow(sessionId, minTimeBetween)` (429), then checks area and time (422).
- `InMemoryRateLimiter` stores the earliest time of each session's next allowed position and removes passed entries at most once a minute (`CLEANUP_INTERVAL`), so session IDs are forgotten soon after they stop mattering. The setting `crowdcontrol.rate-limit.min-interval` is removed.

**Known limits (for the report, not bugs):**
- ~~Ingestion only knows events from its startup~~: solved by ID-23 (§9.8); a new event is known in under a second.
- The limit is in memory, so it only holds with one ingestion-server.
- A client can make a new session ID at any time and get a new allowance. This cannot be prevented while sharing is pseudonymous (ID-16).
- The consent text in `index.html` says positions are sent "med få sekunders mellemrum", which does not fit a long interval (ID-15).

**Diagrams** (Danish, §10). Updated: `sekvensdiagrammer/sd-send-position.puml`, `kommunikationsprotokol/protocol-send-position.puml`, `protocol-send-position-fejl.puml`, `klassediagram/klassediagram-system.puml` (not rendered; no PlantUML on the machine), `c4/c4-ingestion-modtag-position.drawio` (now `.asta`, 2026-12-07) and `kommunikationsprotokol/protocol-overview.puml`.

### 9.7 ID-21: sharing stops when the event ends (2026-12-02)

Only `mobile-app/app.js` changes; ingestion-server already sends `endTime` in `GET /events/{eventId}` (§9.6). The consent text in `index.html` already promised "Delingen stopper automatisk, når eventet slutter" (NFR-L3); now the app keeps that promise.

- `fetchEventInfo()` (was `fetchSendInterval()`) returns the interval and the end time. On consent the app keeps `endTime`; if the phone's clock is already past it (the server said 200, but the clocks differ), sharing does not start.
- Sharing stops with "Eventet er slut. Delingen er stoppet." in two ways: `sendPosition()` checks the end time before reading the position (the check to rely on, since phones pause timers while the screen is off), and `scheduleEndTimer()` stops exactly at the end time. `stopSharing()` clears both.
- **Pitfalls, keep them:**
  - `setTimeout` cannot wait longer than 2^31 ms (about 24.8 days) and runs at once if asked to, so the end-time timer waits at most one day at a time and sets itself again (`MAX_END_TIMER_MS`). The demo event lasts 30 days.
  - Java sends times with up to nine decimals (`…:24.413632500Z`), but JavaScript only promises to read three, so `parseTime()` cuts the rest off. An end time that cannot be read means sharing does not start, since it could not stop by itself.
  - The app uses the phone's clock, like the server's time check of `timestamp` (open question under ID-41, §9).
- **To try it:** start ingestion with a short demo event, `.\mvnw.cmd -pl bootstrap -am spring-boot:run "-Dspring-boot.run.profiles=offline" "-Dspring-boot.run.arguments=--crowdcontrol.demo-event.duration=3m"`, open `http://localhost:8080/?event=00000000-0000-0000-0000-000000000001`, consent, and wait: the app should show the message, the consent button should be back, and DevTools should show no more `POST /positions`. Not tried in a browser yet (2026-12-02).
- Diagrams updated: `sekvensdiagrammer/sd-send-position.puml` (stores `endTime`, the check in the loop, `opt` "eventet slutter"), `kommunikationsprotokol/protocol-send-position.puml` and `protocol-overview.puml`.

### 9.8 ID-23: event changes over RabbitMQ (2026-12-02)

`EventService` publishes every change after it is saved, through the port `IEventChangePublisher` (Application): `CreateAsync` → `event.created`, `EditAsync` and `AddZoneAsync` → `event.updated` with the whole event and its zones (`EventChangeMessage`, checked against `EventCreated.v1.json`/`EventUpdated.v1.json` by `EventChangeMessageContractTests`). `RabbitMqEventChangePublisher` (Infrastructure.Messaging) sends them on the `event-changes` exchange; `LoggingEventChangePublisher` is the fake for `Offline` and the integration tests (`AddFakeMessaging`). In ingestion, `EventChangeListener` (`adapter-rabbit-in`) reads its own queue and calls `ApplyEventChangeUseCase` (`ApplyEventChangeService` → `ActiveEventRepository.createOrReplace`/`delete`). Measured locally: a new event accepts positions 0.8 s after `POST /events` (ID-23 asks for 30 s).

**Decisions:**

1. **RabbitMQ down when publishing:** the publisher logs the error and does not throw, so the Api still answers 201/200 (the event is saved in main-db); ingestion gets the event at its next start (`GET /events/active`). It gives up after 3 s (`RequestedConnectionTimeout`), so a request never hangs. No outbox.
2. **Exchange `event-changes`:** topic, durable, declared by both sides with the same arguments, so either may start first.
3. **Queue `ingestion.event-changes`:** ingestion's own, durable, bound with `event.*`, so changes made while ingestion is down wait in the queue.
4. **`event.deleted`** is published by `DELETE /events/{eventId}` (ID-35, §9.9). C#'s ID-39 job does not publish it, since ingestion deletes ended events itself (§9.5).
5. **Bad messages are discarded:** invalid JSON, a missing field, data the domain rejects or an unknown routing key give `AmqpRejectAndDontRequeueException`. Other errors (e.g. event-db down) are retried 5 times with a growing pause (`spring.rabbitmq.listener.simple.retry.*`), then dropped; the next start's sync fetches the event again.
6. **Java's message DTOs are a copy** of `adapter-processing-client`'s (`EventMessage` etc.), since adapters do not depend on each other; `contracts/` keeps them the same.

**Known limits (not solved):**

- **Race at startup:** if an event changes while ingestion runs its startup sync, the sync's older copy can overwrite the newer one from the queue. The window is a few milliseconds and the next change fixes it; a version or `updated_at` column would solve it.
- A change published while RabbitMQ is down reaches ingestion only at its next start (decision 1).

### 9.9 ID-35: delete an event (2026-12-03)

Backend in PR #55 (branch `feat/id-35-delete-event`); the dashboard part (Delete event with a confirmation on Active Event, Edit Event and History) in PR #59.

- **Contract:** `DELETE /events/{eventId}` in `processing-api.yaml`: 204 without a body, 404 ProblemDetails ("Event not found"); the route has `:guid` like the others. `messaging.yaml` says when `event.deleted` is published. `EventDeleted.v1.json` is unchanged (`eventId` only).
- **C#:** `EventsController.DeleteEvent` → `EventService.DeleteAsync` → `IEventRepository.DeleteAsync` (`Task<bool>`), then `IEventChangePublisher.PublishDeletedAsync` (routing key `event.deleted`, body `EventChangeMessage.SerializeDeleted`). Nothing is published for an unknown ID.
  - `EfEventRepository`: one `ExecuteDeleteAsync`; `ON DELETE CASCADE` removes the perimeter, zones, zone boundaries and all history (checked by `MainDbModelTests.ForeignKey_CascadesOnDelete`).
  - `InMemoryEventRepository` gets the same `InMemoryHistoryRepository` instance (`AddInMemoryRepositories`) and deletes the event's and its zones' history too (`DeleteForEvent`), so both modes behave the same.
- **Ingestion:** `EventChangeListener` already handled `event.deleted` (ID-23). New fallback for a lost message: `SyncActiveEventsService.sync()` reads the stored IDs (`ActiveEventRepository.findAllIds()`) **before** it fetches `GET /events/active`, and deletes the ones the Api did not return. Reading first keeps an event that arrives through RabbitMQ during the sync; a failed fetch deletes nothing. The demo event is passed in as a local event (`UseCaseConfig`) and is never deleted, since `ActiveEventSync` and `DemoEventSeeder` have no fixed order.

**Decisions (2026-12-03):**

1. **Any event can be deleted, also ended ones**, with all their history. The dashboard therefore also needs a Delete event button on History (`PastEvent.razor`), which Balsamiq does not show.
2. **No confirmation in the Api.** The dashboard asks first ("Delete event?", Balsamiq); `DELETE` deletes at once and cannot be undone.
3. **Two PRs:** ID-35 first, then ID-36 (delete a zone) from main after the merge.

**Diagrams** (Danish, §10). New: `analyse/ssd/ssd-slet-event.puml`, `sekvensdiagrammer/sd-slet-event.puml` (the RabbitMQ path and the sync fallback), `kommunikationsprotokol/protocol-slet-event.puml`. Updated: `klassediagram-system.puml` (now also with `IEventChangePublisher`), `protocol-overview.puml` and `protocol-event-changes.puml`. Rendered without errors with the PlantUML jar from Rider's plugin (`~/.local/share/JetBrains/Rider2026.2/plantuml4idea/lib/plantuml-mit-*.jar`, `java -jar … -tpng`). `protocol-event-changes.puml` is in English (against §10) and still calls ID-23 planned; not fixed here.

**Checked by hand (2026-12-03)** in `lokal` with docker, Api (logged `main-db: localhost:5434/maindb`) and ingestion: a running event with a zone and history; `POST /positions` gave 202 before `DELETE` and 422 ("findes ikke") after; `DELETE` 204, then 404 for `GET` and a second `DELETE`, and the event was gone from `GET /events/active`; main-db had no rows left in `events`, `event_perimeters`, `zones`, `zone_boundaries`, `history_entries` or `zone_history_entries` for it, and event-db had neither the event nor its zones (ingestion logged "deleted from processing-server"). Fallback: with RabbitMQ stopped, `DELETE` still gave 204 at once and the Api logged the publish error; event-db kept the event until ingestion was restarted, when the startup sync removed it and kept the demo event. To repeat it, `sessionId` in `POST /positions` must be a UUID (anything else gives 400).

### 9.10 ID-36: delete a zone (2026-12-03)

Backend in PR #56 (branch `feat/id-36-delete-zone`); the dashboard part (Delete zone with a confirmation on Active Event and Edit Event) in PR #59.

- **Contract:** `DELETE /events/{eventId}/zones/{zoneId}` in `processing-api.yaml` (new `ZoneId` parameter): 204 without a body; 404 ProblemDetails with the title "Event not found" or "Zone not found". `messaging.yaml` says a deleted zone is sent as `EventUpdated` (whole event without the zone); there is no zone message.
- **Domain:** `Event.RemoveZone(zoneId)` returns `bool`. A zone of another event is never found, and the name is free again afterwards.
- **Application/Api:** `EventService.DeleteZoneAsync`: `GetExistingAsync` (`EventNotFoundException`) → `RemoveZone` (false → `ZoneNotFoundException`, new) → `UpdateAsync` → `PublishUpdatedAsync`. `EventsController.DeleteZone` with `ZoneNotFound(...)`, its own 404 title, so the dashboard can tell a deleted event from a deleted zone. `Events.http` requests 20–23.
- **Persistence:** `EventRecordMapping.CopyFrom` removes zone records missing from the domain event; EF Core deletes them as orphans (the FK is required), and `ON DELETE CASCADE` removes their boundaries and `zone_history_entries`. In memory, `InMemoryEventRepository.UpdateAsync` calls `InMemoryHistoryRepository.DeleteZonesNotIn` with every stored event's zones (the stored object is usually the changed instance, so old and new cannot be compared).
- **Ingestion:** no change. `event.updated` → `createOrReplace` replaces the zone list in event-db (`createOrReplace_existingEvent_replacesFieldsAndZones` covers it); a lost message is repaired by the startup sync. Live counts: `RecordHistoryService` reads the zones every window, so a deleted zone is not counted from the next window.

**Decisions (2026-12-03):**

1. **A zone's history is deleted with the zone** (the existing cascade, no migration). The event's own `history_entries` are kept, so "positions in the area still count in the heatmap" (Balsamiq) holds.
2. **Zones of ended events can be deleted**, like events (§9.9).
3. **No confirmation in the Api**; the dashboard asks first ("Delete zone?").

**Tests:** domain (`RemoveZone`), Application (`DeleteZoneAsync`, also an ended event and a zone of another event), HTTP (`DeleteZoneEndpointTests`, including that `PUT` afterwards keeps the remaining zones), `EventRecordMappingTests` (the old test "keeps the stored zone" was replaced, since the rule changed) and the in-memory history.

**Diagrams** (Danish, §10). New: `ssd-slet-zone.puml`, `sd-slet-zone.puml`, `protocol-slet-zone.puml`. Updated: `klassediagram-system.puml` and `protocol-event-changes.puml` (only editing a zone, ID-34, is still planned there). Rendered without errors.

**Checked by hand (2026-12-03)** in `lokal` with docker, Api (logged `main-db: localhost:5434/maindb`) and ingestion: an event with two zones and history entries inserted with SQL for the event and both zones. Requests 20–23 gave 204 (no body), `GET` with only the remaining zone, 404 "Zone not found" and 404 "Event not found". In main-db the deleted zone's corners and `zone_history_entries` were gone, while the remaining zone's history and the event's `history_entries` were kept; event-db had only the remaining zone (ingestion logged "updated from processing-server").

**Build pitfall on this machine (2026-12-03):** with Rider open on the same solution, `dotnet build`/`dotnet test` can hang or crash ("Internal CLR error"), and `dotnet test` may then run an old DLL. Run `dotnet build-server shutdown`, build with `-nodeReuse:false -p:UseSharedCompilation=false`, then `dotnet test --no-build`, and check that the test count changed as expected.

---

### 9.11 ID-26: a new zone shows at once with its participant count (2026-12-03)

Branch `feat/id-26-live-zone-counts`, in five steps (one commit each). Before, the real Api had one global `GridAggregator("Positioner fra køen")` without zones, so every zone showed "No data yet", and counts were positions that added up forever.

- **`LiveEventMonitor`** (Application, singleton) keeps each participant's latest position per event in memory (session IDs are never persisted, §1.4). `TakeSnapshots(now)` builds one `HeatmapSnapshot` per running event with a **new `GridAggregator(event)` every time**, so cells and zones count participants now, and a zone created a moment ago is counted with the participants already inside it. `GridAggregator` copies the event's zone list, so a zone added while a snapshot is built cannot put the counts out of step.
  - **Window:** a participant counts while their latest position is at most 2 × the event's send interval old, at least 30 s (`LiveEventMonitor.WindowFor`, `MinimumWindow`), so a phone that sends every 10 minutes does not disappear between positions. The arrival time is used, not the phone's `timestamp`.
  - Upcoming events give no snapshot; a running event without positions gives counts of 0, so a new zone shows "0", not "No data yet". Ended, deleted and unknown events (`Ignore`, e.g. ingestion's demo event, which is not in main-db) are dropped.
- **`ILiveEventMonitor`**: `EventService` calls `EventChanged(event)` after create, edit, add zone and delete zone, and `EventDeleted(id)` after delete, next to `IEventChangePublisher`. That is what makes a new zone immediate.
- **`LiveOverviewService`** (Application, scoped): at startup it loads all events that have not ended (`GetActiveAsync`), and on every tick it loads events the monitor has positions for but does not know (e.g. after an Api restart). **`HeatmapBroadcaster`** uses a new DI scope per tick, as `HistoryRecorder` does, sends one `HeatmapUpdated` per running event to all dashboards, and logs and skips a tick when main-db is down. `GET /heatmap` returns the last snapshot sent, whichever event it is (fixed by v2's `eventId`).
- **Contract:** `HeatmapSnapshot.v1` keeps its fields; the descriptions in `HeatmapSnapshot.v1.json`, `dashboard.yaml` and `processing-api.yaml` now say counts are current participants and that there is one message per running event.
- **Dashboard:** `ZoneStatus.IsFor` (the snapshot's `eventName` is the page's event, ignoring case), `ZonesDiffer` and `ZoneNamesKey`. `ActiveEvent.razor` ignores other events' snapshots, and when the zone names differ (a zone created or deleted in another tab) fetches the event again, once per set of names and one fetch at a time, and redraws the zones. `FakeHeatmapFeed` takes the demo event from `FakeEventsApi` (step 4), so a zone created in fake mode gets the people in its cells; a teammate is working on fake mode separately.
- **Known limits:** renaming a running event elsewhere makes an open Active Event page ignore the new snapshots until it is reloaded (v1 has no `eventId`); counts are in memory, so they start from 0 after an Api restart and only hold with one Api instance.
- **Diagrams** (Danish, §10): new `sekvensdiagrammer/sd-ny-zone-live.puml`; updated `klassediagram-system.puml`, `c4/c4-processing-aggregering.drawio` (new boxes `LiveEventMonitor` and `LiveOverviewService` in the MonitorEvent package) and `c3/c3-processing-server.drawio`. Not rendered: this machine has no PlantUML jar (§9.9 used Rider's plugin on another machine).
- **Checked over HTTP against docker on 2026-12-03** (`lokal`, Api with `ConnectionStrings__MainDb` set to docker's main-db and the log showing `localhost:5434/maindb`, ingestion synced 15 events, positions sent with `POST /positions` to ingestion, snapshots read with `GET /heatmap`):
  - Before any position, a running seeded event (Odense Havnefest) got a snapshot with all four zones at 0.
  - A new running event, 3 participants through ingestion → RabbitMQ → Api, then a zone around two of them: the zone was in the snapshot **0.4 s** after `POST /events/{id}/zones`, with count 2 (NFR-P5: 5 s).
  - The same two participants sending again: the zone still counted 2 and the cells 3.
  - Deleting the zone removed it from the snapshot; deleting the event stopped its snapshots, and ingestion then answered 422.
  - Builds and tests: processing-server 70 + 88 + 102, dashboard 108, `mvnw clean verify` green.
- **Not tried in a browser yet:** Active Event against the real Api (no fake), including a second tab that should get a zone created in the first tab without a reload.

### 9.12 Backlog notes moved from the next-session box (2026-12-04)

The next-session box only covers sprint 4 since 2026-12-04. These notes were in it on 2026-12-03 and concern stories outside the sprint or the backlog; only pick them up when a story in the current sprint needs them (§10). The sprint 4 parts of them (ID-29 in the ID-28/29 note) are in the box.

**Dashboard UI (2026-12-03).** Everything below is merged: PR #50 (layout and every page but Create/Edit Event), PR #52 (Create/Edit Event, the town search, the shared design profile, the Settings rework and zone focus on Active Event) and PR #53 (Settings: GPS accuracy points, wider value fields). Left: click every page through once in a browser (not done yet, both with `?feed=fake` and against the real Api), zones on Create Event, and four of the five team questions in PR #50's description (history contract ID-37/38, HeatmapSnapshot v2, 90 % or "reaches its capacity", the rewritten `ActiveEvent.razor`/`PastEvent.razor`). The fifth, the default send interval, was removed on 2026-12-03 (the interval is only set per event); tell the team. Team decisions: the dashboard uses `theme.css` on top of Material Dashboard's own CSS, and all dashboard text is English, as in Balsamiq (§1.6, §10). Built one page at a time; step 1 (layout and sidebar) is committed. Step 2 (ID-24): `GET /events` lists every event with its zones, also ended ones, in no particular order (`processing-api.yaml`, `EventsController.ListEvents`, `IEventRepository.GetAllAsync`); the dashboard splits and sorts them. Step 3 (ID-24): the sidebar's lists (`IEventsApi.GetEventsAsync`, `Core/State/EventLists` for the split, order and next change, `FakeEventsApi` with events in every state, one ending 2 minutes after the page opens). `Services/EventListService` (scoped, shared by the sidebar and Home) loads the list at startup and after every navigation, and splits it again at the next start or end time. Step 4: Home after Balsamiq (welcome, Create event, three counters from the same lists, Quick guide, Privacy by design); Quick guide and Privacy by design were rewritten to five points each of about the same length (2026-12-02, at the user's request; the promises follow §1 and §1.4, e.g. raw positions are never stored, sharing stops when the event ends). The quick guide says a zone notifies "when it reaches its capacity", but ID-27 notifies at 90 %: agree in the team which one to change. Step 5: Active Event (`Pages/ActiveEvent.razor`, `/events/{id}`) after Balsamiq: details, live status ("updated N s ago", participants = the sum of the snapshot's cells, one per participant since ID-26), the map with area, zones and heatmap (only while the event runs), and the zone list with count/capacity, % and a `<progress>` bar (amber from 90 %, red over capacity). Counts come from the snapshot by zone name (`Core/State/ZoneStatus`), since v1 has no zone IDs; the real Api sends the event's zones since ID-26 (§9.11). Edit event and Add zone link to the existing pages; Delete event and the zones' Delete work since PR #59 (ID-35/36), the zones' Edit waits for ID-34. **Fake data is a made-up Smukfest** (`Adapters/FakeSmukfest.cs`: five stages from lex.dk as zones in Skanderborg Dyrehave; area, positions and capacities invented), shared by `FakeEventsApi` and `FakeHeatmapFeed`, whose cells add up to the zone counts. Step 6: History (`Pages/PastEvent.razor`, `/history/{id}`) after Balsamiq: From/To/Load, Show (a moment, the range's busiest first), the map with the zones' counts then (no heatmap: history stores counts, not cells, §1.4) and the table Zone/Now/Peak/Peak at with a Whole event row and red rows for zones that went over capacity (`Core/State/HistorySummary`). **The history DTOs and `IHistoryApi` are provisional** (`Core/Contracts/EventHistoryDto.cs`): `HeatmapHistory` is still TODO in `processing-api.yaml`, so only `FakeHistoryApi` answers (entries every 5 minutes, busiest in the evening, the same numbers on every load; ended "Smukfest 2025 (fake)" for it); against the real Api, `UnavailableHistoryApi` makes the page say history is not available yet. Agree on the contract (ID-37/38) and start there before the Api implements it; the proposal is per entry: timestamp, participantCount and per zone zoneId, name, capacity, participantCount. Step 7: Settings (`Pages/Settings.razor`) after Balsamiq. The fixed rules are shown read-only and must match the code: 90 % (`ZoneStatus.WarningShare`), 50 m (`ReceivePositionService.MaxAccuracyMeters`), 24 months (`Core/State/DataRetention`, which also computes "Next automatic deletion" from the event list: the event that ended first, 24 months after its end). The time zone is the browser's. Four cards stacked in one column (Dashboard, Data filtering, History, Profile; Balsamiq has Data filtering inside Dashboard, the user chose four). Data filtering lists the rules in the code (50 m, area and time, the rate limit, zone edges and overlap, 22 × 22 m squares, zones added during an event) and two points that are not code rules but what phone GPS allows: typically 5–15 m off, so zone counts are estimates, and zones of at least about 20 × 20 m; keep them in step if a minimum zone size or a stricter accuracy rule is agreed (ID-40). **There is no default send interval (decided 2026-12-03 by the user):** the interval is only set per event in the event form, so Settings has no "Default send interval" and no "Save settings". Nothing is saved: "Change password" checks the fields (current filled in, at least 10 characters, the same twice) and then says sign-in is not built (ID-30); the username "organizer" is a placeholder until the account is seeded. Step 8: Sign In (`Pages/SignIn.razor`, `/sign-in`, own layout `Layout/AuthLayout.razor` without the sidebar) after Balsamiq, only the look: both fields must be filled in, then it opens Home, and the card says that sign-in is not built yet (ID-19); "Wrong username or password" waits for the Api. Sign Out in the sidebar opens Balsamiq's "Sign Out?" dialog (`cc-dialog`, Escape or Cancel closes it), whose Sign Out opens Sign In; nothing is signed out (ID-32). Every Balsamiq screen is now built, Create/Edit Event last (below). Active events link to `/events/{id}` (`ActiveEvent.razor`), past events to `/history/{id}` (`PastEvent.razor`); both pages load the event by its ID. Sort order (decided): Active Events shows running events first, then upcoming events with the next one at the top; Past Events shows the most recently ended first. An event moves to Past Events when its end time passes, without a reload. Buttons may be shown without working yet. Active Event and History show a large "Fetching data…" instead of the map until the event has loaded. Create Event (step 1 of 3, 2026-12-02) is rebuilt after Balsamiq: name, start and end as date + time ("End must be after start" as soon as both are set), send interval as a dropdown (`Core/State/SendIntervals`: 10 s to 10 min, pre-selected "30 seconds (Recommended)"), the map with Draw event area and Clear (Draw zone and Move points shown but disabled), Undo last point, English error texts per field; after 201 it opens the new event's page. The 10 s minimum is only in the dashboard: `contracts/` and the domain still accept 1 s, and raising it is a contract change for the team (ID-29). **Create and Edit Event are one page** (`Pages/EventEditor.razor`, routes `/create-event` and `/edit-event/{id}`, 2026-12-02), as Balsamiq's sticky note says; `CreateEvent.razor` and `EditEvent.razor` are gone. Edit fills in the event, shows "Fetching data…" until it has loaded, shows the saved area and zones, and has Cancel (back to the event), Save changes (`PUT`, then the event's page) and Delete event (ID-35, PR #59). Draw event area makes the saved corners movable (click a corner, then its new place; `changePolygonDrawing` in `map.js`, now with clickable corners). The Zones card (edit only) lists the zones and adds one with Draw on map + a name + Add zone (`POST /events/{id}/zones` at once); capacity is shown disabled until ID-27, Redraw/Edit do nothing yet (ID-34), Delete works (ID-36, PR #59). Active Event's Add zone opens `/edit-event/{id}?zone=new`, which starts drawing a zone; `EventZones.razor` is no longer linked. Not tried in a browser yet. Next: zones on Create Event (saved one by one after the event). Tell the owners of the old `CreateEvent.razor` (ID-13) and `EditEvent.razor` (ID-33) that they were merged into `EventEditor.razor`. The map's toolbar has a searchable town/postcode field (`Components/PlaceSearch.razor`, a `datalist`): picking "8000 Aarhus C" or pressing Enter zooms to the postcode's centre. The list is `Core/State/DanishPostcodes.Data.cs`, generated once from GeoNames' `DK.zip` (CC BY 4.0; the credit is in the generated file's header, not in the UI, by the user's choice; postcodes below 1000 left out); DAWA needs a token now (401). Every map now opens on the whole of Denmark (`denmarkBounds` in `map.js`). **Design profile (2026-12-02, the same on every page, in `theme.css`):** page titles 2rem with a 1rem subtitle, the header's buttons level with its last line; card titles 1.25rem bold; labels 1rem bold; inputs and buttons 1rem and the same height, `cc-btn--sm` (14px) in lists, tables and under the map; hints and field errors 12px; darker hovers (`--cc-hover`, `--cc-hover-strong`, `--cc-hover-soft`); a form's buttons across its width (`cc-actions--fill`, a third button on its own row); maps fill their card (a `ResizeObserver` in `map.js` calls `invalidateSize`); the sidebar is 17.5rem with a larger logo and no visible scrollbar, and Active/Past Events scroll on their own after 10 events; Active Event's zone list scrolls after 3 zones (`cc-zone-list`), so the map keeps its size. Home: counters without icons, Quick guide and Privacy by design numbered "1." to "5." and stretched to the window's height (`cc-home`).

**ID-23: event changes go over RabbitMQ (PR #46, 2026-12-02).** Creating or editing an event, or adding a zone, reaches ingestion in under a second without a restart (§9.8). This also meets ID-33's criterion "slår igennem i ingestion-serveren". `event.deleted` is published since ID-35 (§9.9).

**ID-28 and ID-29 (rate limit and send interval) are merged (PR #45, 2026-12-02)** (§9.6). **ID-21 (sharing stops when the event ends) is merged (PR #47, 2026-12-02)** (§9.7). Left for all three: try the mobile app in a browser against `Ingestion – offline` (for ID-21 with a short demo event, see §9.7), and look at the updated diagrams (PlantUML preview, draw.io), since they were not rendered.

**ID-39: events are now deleted completely 24 months after they ended (PR #42, 2026-12-01).** This replaces the earlier team decision to keep events forever (§9.4), so tell the team: past events disappear from the history list (ID-37) after 24 months. Not tried against a real main-db yet. To try it, insert an event with SQL whose `end_time` is more than 24 months ago (`POST /events` rejects an end time in the past), add a zone and a history entry, restart the Api, and check that the event, its zones and history are gone and the log says `Slettede 1 events …`.

**ID-25 (create zones) is merged (PR #37, 2026-12-01)**, and so are its diagrams and tests (PR #43, §9.3 "Diagrams and tests"). The written system test `docs/architecture/test/system-test-id25.md` was run on 2026-12-07 (17 of 18 OK). The follow-ups for Edit Event (ID-33) after the merge with main are in §9.3 ("After the merge with Edit Event"); tell whoever owns `EditEvent.razor`.

**Dashboard UI:** the Balsamiq mockup of the finished dashboard is the target design for every dashboard page (§1.5, `docs/architecture/design/balsamiq/`). The visual style (clean, minimal, like `material-dashboard.png`) is in §1.6, with the stylesheet `wwwroot/css/theme.css` (in use since 2026-12-02). Check both before building or changing a page.

**Participant simulator (mode 4 of the test modes, merged in PR #60, 2026-12-03).** `tools/participant-simulator/` is a dev tool, not tied to a story: simulated phones send through ingestion's `POST /positions` like the mobile app, so the whole pipeline (rate limit, area/time check, RabbitMQ, processing-server, history) is tested without real phones, also from a teammate's PC against the host in `LAN` (§4.1). Tried against docker in `lokal` and over the LAN IP on one PC, and from a second PC on 2026-12-03 (three runs: 200, 200 and 10,000 participants); not yet through VS Code's compound. **Part B (merged in PR #62, 2026-12-03):** `?feed=real|sim|fake` is remembered across navigation (`DataModes`, `CurrentDataMode`, `DataModeAddress`) and shown in the address on event pages; the live status says "Not connected" while the Api is down. `sim` uses `SimulatedHeatmapFeed`: a fixed crowd in the open event's real area and zones (from the Api), which the page names with `IHeatmapFeed.Follow(eventId)`. **No badge in the sidebar and no Developer card in Settings (decided by the user, 2026-12-03).** Built and tested (161 tests); `sim` and `fake` open running events in a browser (2026-12-03). Left: talk to the teammate working in `dashboard/`, then Part C (docs). The plan is in the session's plan file; ask the user for it if needed.

**To-dos (backlog):**
- **HeatmapSnapshot v2:** agree on what the snapshot sent to the dashboard over SignalR should contain, and use the fields Java already sends. Seven decisions, with the background, are in §9 ("HeatmapSnapshot v2").
- Dashboard (9.1): `map.fitBounds` on the first snapshot, so the map zooms to the data.
- Central package management (`Directory.Packages.props`, see §9).
- Validation keys in camelCase (decision 3 in §9.2): switch the DTO keys with `SystemTextJsonValidationMetadataProvider`, so `errors` uses the JSON names (`name`, `area[1].latitude`) like the domain's `endTime`. `HttpEventsApi` normalizes them today.

### 9.13 Open team decisions

Questions the whole team has to decide. They are written down here so everyone can see them; nothing below is decided yet. When the team has decided, write the decision and the date here, and do what it says.

**ID-17 after the heatmap dots (raised 2026-12-04).** Since PR #65 (ID-20), the live map in the dashboard shows participant counts instead of heatmap dots: each zone's count against its capacity, and the event area's total. ID-17 was accepted with:

- *Beskrivelse:* "Dashboardet viser et heatmap over eventets område, hvor positioner er samlet i grid-celler, og antal deltagere pr. zone."
- *Acceptkriterium:* "Grid-data bruges til at vise heatmappet over eventets område i dashboardet." (`docs/architecture/analyse/krav/user-stories.md`, ID-17)

The server still aggregates positions into grid cells (`GridAggregator`, `cells` in HeatmapSnapshot v1), but the dashboard only adds them up into the event area's total, so that criterion no longer holds. Removing the dots was decided for ID-20, but ID-17 is a story the team accepted, and the report, UC5 and system tests may rely on a heatmap, so the team decides:

- **Yes, counts instead of a heatmap:** rewrite ID-17's description and acceptance criteria (participants per zone and in the whole event area), UC5's summary and epic ID-9 in §1 ("ser et heatmap"), §1.3 (the grid stays as the server's aggregation, but the dashboard no longer draws it) and §1.4 ("The live heatmap keeps grid cells" → the cells only exist in the server and the snapshot). The consent text in the mobile app ("felter på et kort (et heatmap)") should follow. Later, HeatmapSnapshot v2 can send the event total directly and maybe drop `cells` (a contract change).
- **No, keep a heatmap:** bring the dots back, e.g. as a layer that can be switched on and off on the map, and reopen ID-20.

**Raised in sprint 4, not decided yet (moved from the next-session box, 2026-12-07; raised by the user 2026-12-04 and 2026-12-07):**

- **Sharing outside the event area.** Today the mobile app keeps sending at its interval when the participant leaves the area: ingestion answers 422, the app shows "Du er uden for eventets område, eller eventet er ikke aktivt." and sharing resumes by itself when they walk back in (`showResponse` in `app.js`). The consent page says positions are shared "mens du er på eventet" and that sharing only stops with "Stop deling" or when the event ends, so a phone that has gone home still sends its position to ingestion. Decide whether the app should stop (or pause) on 422 and whether the participant must then turn sharing on again, and make the consent text say the same. Belongs to ID-14/16/18 (not in sprint 4).
- **A phone keeps sharing after its event is deleted** (found 2026-12-07). When an event is deleted (ID-35), ingestion answers 422 to its positions, but `app.js` keeps sending at the interval until the event's original end time or "Stop deling", and shows "Du er uden for eventets område, eller eventet er ikke aktivt.", so the participant has no reason to stop. Nothing is stored or shown, but positions with `sessionId` are still sent without purpose, against the consent text's "Delingen stopper automatisk, når eventet slutter". **Proposed fix (not made; only `mobile-app/app.js`, no contract change):** on a 422 from `POST /positions`, call ingestion's `GET /events/{eventId}` again (`fetchEventInfo()`); 404 (deleted or ended) → `stopSharing(...)` with a message that the event is cancelled or over; 200 → keep sharing as today, and take the new `endTime` and interval, so a changed end time is followed too. The phone stops at most one send interval after the deletion. Belongs to ID-21 (or ID-35); not in sprint 4, so agree on the story first.
- **Where the 90 % rule lives:** ID-27's notification is decided in the dashboard (`CapacityBadges`, with the same rule as the colours), but §9.1 says business rules such as the 90 % threshold stay in processing-server. Moving it needs a contract change (e.g. a level per zone in HeatmapSnapshot v2).
- **The consent text still promises grid cells:** "Positionerne tælles sammen i felter på et kort (et "heatmap")" and "Det sammentalte antal personer pr. felt og zone … gemmes i 24 måneder". History stores counts per event and zone, not per cell (§1.4), and ID-20 removes the cells from the map. Rewrite it with ID-15 when the snapshot question (HeatmapSnapshot v2) is settled.

### 9.14 Sprint 4 notes moved from the next-session box (2026-12-07)

Sprint 4 (2–7 Dec) was ID-20, ID-26, ID-24, ID-29, ID-35 and ID-36, plus the docs review on `docs/review` (PR #71). These notes were in the next-session box until sprint 5 started; what is still left is listed in the box under "Left from sprint 4".

**Work happens on branch `docs/review`** (taken over by the user from a teammate on 2026-12-04; PR #71, every docs review item done and marked ready for review on 2026-12-07, not merged). It holds the docs review only. **Code goes on its own branch per story from `main` (2026-12-04, so code is not held back by the docs review and the PRs stay readable).** Do not stack them (§9.1); to try two together, merge them into a local branch that is never pushed. The first two, ID-20's dots (PR #65) and ID-27's capacity (PR #66), were merged on 2026-12-04. **First in every session:** `git fetch`, `git merge origin/main`, then `git log --stat <last checked>..origin/main -- processing-server/src dashboard/src ingestion-server mobile-app contracts`, and for each new commit check whether it changes something a diagram below describes (controllers, endpoints, services, ports, pages, components, `contracts/`, tables, RabbitMQ messages); add those to the story's list before going on. Last checked against main at `80d5a9b` (2026-12-07: PR #69 (ID-20 labels switch and tests) and #70 (ID-27 sidebar circles) on top of #65–#67. Both class diagrams, `c3-dashboard`, `c4-processing-opret-zone`, `c4-processing-administrer-event`, `ssd-opret-zone`, `sd-opret-zone`, `protocol-opret-zone` and `sd-ny-zone-live` were updated for them (`15b9560`, `1286868`, `17c0a82`); all rendered and checked).

**Diagram rules (docs review, decided by the user 2026-12-03):** diagrams show only finished stories and sprint 4, nothing dashed for backlog stories (login ID-19/30–32, ID-34, ID-37/38, ID-91). **ID-27 is drawn although it is not in the sprint, since it is merged (decided by the user, 2026-12-07).** For each diagram, read the code it describes, list every difference, show the list to the user, then fix step by step; the code is the truth (if the code looks wrong, say so and leave the diagram). Danish text with code names in code spelling (§10). Render every changed PlantUML file (`java -DPLANTUML_LIMIT_SIZE=16384 -jar <plantuml.jar> -tpng -o <scratchpad> <file>.puml`; without the flag the class diagram is cut off at 4096 px. The jar comes with the PlantUML plugin of Rider or IntelliJ: on iMannys' machine `C:/Users/Bruger/AppData/Roaming/JetBrains/Rider2026.2/plugins/plantuml4idea/lib/plantuml-mit-1.2026.8.jar`, where `-testdot` finds Graphviz, checked 2026-12-04) and drawio file (`"/c/Program Files/draw.io/draw.io.exe" -x -f png -s 1.2 -o <out>.png <file>.drawio`) into the scratchpad and look at the PNG; commit PNGs only where the folder already has them. Already done on the branch: CLAUDE.md/README (`5b4c799`), C2 (`7b251c5`), the three C3s (`84138fe`, `3e90b55`, `80b3112`); 2026-12-04: delete event/zone SSDs and SDs (`e217d96`), create zone SSD and SD on `EventEditor.razor` (`7f64bef`), `protocol-event-changes` in Danish, EER/GR diagrams. **Astah files (`.asta`) are edited with the Astah API** of the installed Astah Professional 12 (licensed, `C:/Program Files/astah-professional`): a small Java program run with its JRE, `"$A/jre/bin/java" -Xshare:off -cp "$A/astah-api.jar;$A/astah-pro.jar" Edit.java <file>.asta` (`ProjectAccessor.open`, `TransactionManager`, `BasicModelEditor`, `save`; delete the `.asta.bak` it leaves). Render with `astah-command.bat -image all -f <file>.asta -t png -o <scratchpad>` and look at the PNG. **The EER and GR diagrams follow the team's notation standards** (natural keys `{PK}`/`{PPK}` in the EER, keys and `{FK}` as constraints in the GR): they mirror the database (main-db), not the code (e.g. `EventHistoryEntry` in the EER on purpose), so change only what the database has changed, never the notation, and ask the user before anything that touches keys, weak entities or multiplicities. The EER/GR `.asta` files were updated on 2026-12-04 in step with the drawio versions (Danish relationship names; GR: Zone's `event_id {PPK}{FK}` like the other weak entities, decided by the user). **C4 level 4 (code) is drawn in Astah as UML class diagrams, not in drawio's C4 style (decided by the user, 2026-12-04):** all four C4s are now `.asta` (2026-12-07; the drawio files are deleted). **Both class diagrams are kept and must match** (decided 2026-12-04): `klassediagram-system.puml` and `class-diagram.asta`. On 2026-12-04 the puml was checked against the code and the `.asta` was rebuilt from it with the Astah API (one class diagram per container, packages as frames, interfaces in box notation; Astah creates type classes such as `Guid` in the model by itself). The layout is generated, so tidy it in Astah if needed. The PR names each diagram's story and says it is a docs review.

**The branch stays open until all docs changes are done, then it is merged** (decided by the user, 2026-12-04): push to it, do not merge it before.

**ID-20: participant counts in the given zones (To Do in Jira; the sprint's main open story).** Jira subtasks: implementation ID-168 and use case description ID-156 in review (ND); tests ID-167, SSD ID-169, SD ID-170 and C4 ID-171 to do. Today: the Api sends one snapshot per running event with only its own zones (ID-26), Active Event ignores other events' snapshots, the zone list shows count/capacity with a level, the map's zone labels say "Name count/capacity" coloured by level (`updateZoneLabels`), and PR #58 (`e835a1e` and after) groups the heatmap dots per zone so clicking a zone shows only its dots (`selectZone`, `toggleHeatmapZone`). Look and texts follow §1.5/§1.6 (Balsamiq, `theme.css`). Left:
- **Heatmap dots removed (merged in PR #65 on 2026-12-04; decided by the user 2026-12-03):** no dots or grid cells on the live map; `map.js` lost the dot drawing (`renderHeatmap`, per-zone dot layers, `toggleHeatmapZone`, `isPointInsideZone`, `clearHeatmap`) and got `updateAreaLabel`, `MapService` lost `RenderHeatmapAsync`/`ClearHeatmapAsync`/`AddHeatmapFeed` and got `UpdateAreaLabelAsync`. Zones keep "Name count/capacity" coloured by `ZoneStatus`'s level; the event area has a neutral label "Event area N" above its northernmost corner, shown while the event runs. Tried in a browser by the user with the simulator (2026-12-04). Left: the team must decide on ID-17 (§9.13). The UI texts that still mentioned the heatmap (Settings' 22 × 22 m squares and "heatmap data", Home's quick guide, now "90 % of its capacity", the Delete zone dialog) were reworded in PR #67 (2026-12-04). Whether `cells` stays in the snapshot is HeatmapSnapshot v2 (backlog, §9); until then the event total is the sum of `cells`.
- ~~**Check "Participants in event area"**~~ Done 2026-12-04 against today's Api: 200 simulated phones gave exactly 200; 1000 + a wave of 600 gave 1000 → 1600 → 1000, never more than the phones, and it dropped about 30 s after the wave stopped.
- **ID-17 after the dots: open team decision, in §9.13 (merged to main in PR #68 so the whole team sees it).** Do not change ID-17, UC5 or §1.3/§1.4 until the team has decided; then follow what §9.13 says for the answer.
- **Tests (ID-167), merged in PR #69 (2026-12-07):** two `LiveEventMonitorTests` (two running events: each snapshot has only its own zones; a participant inside another event's zone counts only in their own event), `ZoneStatusTests.For_SnapshotWithAZoneTheEventDoesNotHave_ListsOnlyTheEventsZones`, and `ZoneLabel`/`EventAreaCount` moved to `Core/State` with `ZoneLabelTests`/`EventAreaCountTests`. The same branch has the "Map labels" switch on Active Event (hides zone and area labels, remembered in `localStorage` `cc-map-labels`, `window.mapLabels` in `map.js`) and two-line zone labels (name, then count). Written system test: `docs/architecture/test/system-test-id20.md` (10 cases; all run and OK on 2026-12-07).
- Diagrams (2026-12-07, on this branch): SSD (ID-169) `ssd-overvaag-zoner` (now with the labels and the switch), SD (ID-170) `sd-overvaag-zoner`, C4 (ID-171) as Astah class diagrams `c4-dashboard-overvaag-zoner.asta` (new) and `c4-processing-aggregering.asta` (replaces the drawio; checked against the code). They draw the switch and the two-line labels (merged in PR #69).
- **ID-27 changed in PR #70 (merged 2026-12-07):** the capacity toasts on Active Event are replaced by two circles next to each running event in the sidebar (orange: zones at 90 % or more; red: zones over capacity; hidden at 0), `Core/State/CapacityBadges` + `Services/CapacityBadgeService`; `CapacityAlerts` is deleted. Tell the team.

**ID-26: a new zone shows at once with its count (To Do in Jira; code merged in PR #61, §9.11).** Tests: `LiveEventMonitorTests`, `LiveOverviewServiceTests`. Diagrams, all checked against the code and rendered: `sd-ny-zone-live` (2026-12-04), `ssd-overvaag-zoner` and `protocol-live-overblik` (shared with ID-20), C3, and the C4 `c4-processing-aggregering.asta` (redrawn in Astah, 2026-12-07). **Tried in a browser against the real Api on 2026-12-07** (`main` at `80d5a9b`, Api on Neon, simulator with 200 participants, two tabs on Active Event): a zone "Østsiden test" created through Add zone in tab 1 appeared in tab 2 without a reload ("6 zones", "Zones (6)", the map label "Østsiden test" over "116", "116 participants" in the list, not "No data yet"), and tab 1's Active Event showed it with 117. All three acceptance criteria hold. Left: Done in Jira, and tell the team: counts are participants now, not positions added up.

**ID-24: list of upcoming and active events (Done in Jira; PR #50).** `GET /events`, `EventLists`, `EventListService`, the sidebar. Tests: `EventListsTests`, `ListEvents_*` in `ZoneEndpointTests`, `GetAllAsync_*` in `EventServiceTests`. `ssd-se-eventliste`, `sd-se-eventliste` and `protocol-se-eventliste` are made (2026-12-04). The C4 for event management, `c4-processing-administrer-event` (shared with ID-35/36), is made too. The class diagrams have `ListEvents`/`GetAllAsync` (2026-12-04). The acceptance criterion (name, time span, zones and status per event) is met by the dashboard as a whole: the list shows name and status and opens the event, whose page shows its time span, status and zones (clarified by the user, 2026-12-04).

**ID-29: the organiser sets the send interval (Done in Jira; PR #45, §9.6).** Tests: `InMemoryRateLimiterTest`, `EventInfoControllerTest`, `GetEventInfoServiceTest`, `SendIntervalsTests`. Diagrams, all checked against the code and rendered (2026-12-07): `ssd-send-position` (fetching the event's info on consent, stop and end), `sd-send-position` (event-db's `JdbcActiveEventRepository` outside `offline`, the sync's delete of missing events, the app's error branches), `protocol-send-position`, `protocol-send-position-fejl` (a 400 is Spring's default error JSON, not ProblemDetail; checked against a running ingestion) and `c4-ingestion-modtag-position.asta`. Left: the organiser setting the interval gets a note in the SSD for create/edit event, not its own SSD/SD (decided by the user, 2026-12-04), but there is no such SSD yet (ID-13/33); try the mobile app in a browser against `Ingestion – offline` and check that it sends at the interval. The dashboard's 10 s minimum is not in `contracts/` or the domain (1 s): a contract change, ask the team.

**ID-35: delete an event (Done in Jira; PR #55 backend, #59 dashboard, §9.9).** Tests: `DeleteEventEndpointTests`, Application and ingestion sync tests. Diagrams: `ssd-slet-event`, `sd-slet-event`, `protocol-slet-event`. C4: `c4-processing-administrer-event.asta` (redrawn in Astah, 2026-12-07). Left: click it through in a browser (Active Event, Edit Event, History).

**ID-36: delete a zone (Done in Jira; PR #56 backend, #59 dashboard, §9.10).** Tests: `DeleteZoneEndpointTests`, domain, Application and mapping tests. Diagrams: `ssd-slet-zone`, `sd-slet-zone`, `protocol-slet-zone`. C4: `c4-processing-administrer-event.asta` (redrawn in Astah, 2026-12-07). Left: click it through in a browser (Active Event's zone list, Edit Event's zones table).

**Docs review on this branch, other diagrams** (not tied to a sprint 4 story, but part of this branch's PR; from the review of 2026-12-03):
- ~~Rewrite `system-test-id25.md`~~ Done 2026-12-07: 18 cases on Edit event (`EventEditor.razor`) with its English texts; run on 2026-12-07: 17 OK, TC-05 Fejl ("Draw zone" is never shown as selected: `aria-pressed="@(bool)"` in `EventEditor.razor` renders `""` or nothing, not `"true"`/`"false"`; a code fix for the team, not on this branch). `EventZones.razor` (and its CSS `.event-map`/`.page-error`) is deleted on branch `chore/id-25-delete-event-zones` from `main` (PR #72).
- ~~Redraw the drawio C4s in Astah~~ Done 2026-12-07: all four C4s are `.asta`, checked against the code and rendered.
- ~~PR #62's test modes in `c3-dashboard`~~ Done 2026-12-07: `SimulatedHeatmapFeed`, `DataModeAddress`, `DataMode`/`CurrentDataMode` in State, `IsConnected`/`Follow(eventId)`, and `PastEvent` with Delete event (ID-35). History's data (`IHistoryApi`, ID-37/38), Settings and Sign In are left out until they are coded (decided by the user, 2026-12-07).
- ~~§9's snapshot table and C1~~ Done 2026-12-07: the Java → Api table matches the code; the Api → dashboard text is rewritten (no grid field is used since PR #65). C1: no heatmap any more (counts per zone and event area), no login yet (ID-19), unpkg CDN added.

**ID-27: zone capacity (backlog, started early at the user's request; merged in PR #66 on 2026-12-04).** Optional `capacity` on `CreateZoneRequest.v1` and on `Zone` in `common.v1.json` (REST only, not in the event-changes messages; ingestion's startup sync tolerates it). Api: `CreateZoneRequestDto.Capacity`, `ZoneDto.Capacity`, `EventService.AddZoneAsync(…, capacity, ct)`. Dashboard: the capacity field and "Notify at 90 %" (`ZoneStatus.NotifyAt`) in the event form, a toast on Active Event when a zone reaches 90 % or goes over (`Core/State/CapacityAlerts`), capacities in the fakes. Simulator: stage capacities as a share of `--participants`. Tested by the user in a browser together with ID-20 with 1000 participants plus a wave of 600 on and off (2026-12-04). The toasts (`CapacityAlerts`) were replaced by the sidebar's circles in PR #70. Diagrams updated 2026-12-07 (see the last-checked line). Left: tell the team ID-27 was started outside the sprint; editing a zone's capacity is ID-34.

---

## 10. Regler for Claude Code i dette repo

- **Stay within the sprint (Scrum / Unified Process).** Before starting a feature, refactor or contract change, Claude must check, and ask if it is not clear, which user story in the current sprint the work belongs to (story IDs such as ID-17 are in `docs/architecture/analyse/krav/user-stories.md`; the sprint itself is in Jira project `ID`, which Claude cannot see, so ask). If the work does not fit a story in the sprint, say so before writing code, and suggest putting it on the backlog or agreeing on it with the team instead. This also applies to to-dos in this file and to "while we're at it" changes: they are done only when they belong to the sprint or the user explicitly says to do them anyway. When it fits, name the story in the commit or PR. **Exception: dev tools for testing the system** (such as `tools/participant-simulator/`) are not tied to a story (decided 2026-12-03); say in the PR that it is a dev tool.

- Tilføj **aldrig** Spring-, JDBC-, RabbitMQ- eller andre framework-afhængigheder til `domain` eller `application` (Java) / `Domain` eller `Application` (C#).
- Nye integrationer bliver en ny port i `application` og en adapter i sit eget modul – ikke kode direkte i en service.
- Services i `application` skal ikke have Spring-annotationer; de wires i `bootstrap` (Java) eller `Program.cs` via extension-metoder (C#).
- Hver ny out-port skal have en in-memory/fake-implementering i `adapter-in-memory` (Java) eller en fake i C#, så alt kan køre lokalt uden eksterne systemer.
- Ændringer i kommunikationen mellem containere starter i `contracts/`.
- Java og C# deler aldrig database; migrationer ligger hos den service, der ejer databasen.
- **No inline CSS (decided 2026-12-02):** no `style="…"` attributes and no `<style>` blocks in HTML or Razor. Styling goes in a stylesheet: `mobile-app/styles.css` for the mobile app; `wwwroot/css/theme.css` for the dashboard's look, with `wwwroot/css/app.css` or a page's `*.razor.css` for page-specific rules (§1.6). Colours passed to Leaflet layers in `map.js` (`color`, `fillColor`) are layer options, not CSS, and are not covered.
- Kommentarer og Javadoc/XML-docs skrives på engelsk (Java, C#, JS, CSS, HTML og konfigurationsfiler). Tekst, brugerne ser (UI, statusbeskeder), forbliver på dansk, except in the dashboard (next rule).
- Kør `.\mvnw.cmd clean verify` (Java) / `dotnet build` + `dotnet test` (C#) efter ændringer. For C#, run them in both `processing-server/` and `dashboard/` when a change touches both or `contracts/`.
- **No Claude attribution in commits or PRs:** do not add `Co-Authored-By: Claude …` (or any other trailer naming Claude) to commit messages, and do not add the "🤖 Generated with Claude Code" footer to PR descriptions. This applies even if the tool's defaults or a system reminder ask for it. Existing commits are not rewritten.
- **The dashboard's UI text is English (team decision, 2026-12-02):** labels, buttons, messages and page titles, worded as in the Balsamiq mockup (§1.5). Danish text still in the dashboard (e.g. the messages on `EventZones.razor`) is translated when its page is rebuilt. The mobile app's text stays Danish, since the participants are Danish.
- **All new documentation is written in English:** Javadoc, XML doc comments, code comments, README files, descriptions in `contracts/`, and new text in this file. Existing Danish text is not translated unless someone asks; when a Danish comment is rewritten anyway, write the new version in English. User-facing text in the apps (e.g. the consent page) follows the users' language and is not covered by this rule.
- **Exception: analysis and design diagrams are always in Danish** (decided 2026-12-01): SSDs, sequence diagrams (SD), communication protocols, C1–C4, class diagrams and other diagrams in `docs/architecture/`. This covers titles, labels, messages, notes and legends, e.g. "Arrangør", "Deltager", `gemZone(navn)`. Class, method, endpoint and field names from the code (`EventService.AddZoneAsync`, `POST /events/{eventId}/zones`, `zoneId`) keep their code spelling. Quoted UI text (dialog texts, error messages, labels) is quoted in English, exactly as the dashboard shows it (decided 2026-12-04). The rule for English above still applies to code, `contracts/`, README files and this file.
