# CrowdControl – projektkontekst

Denne fil samler arkitektur, beslutninger og opsætning for CrowdControl-projektet (SEP3). It is loaded in every session, so it keeps only what still applies; the detailed history of each story (steps, manual checks, test runs) and the original setup notes are in `docs/architecture/decisions.md`, with the same section numbers. New story notes go there; add only a short summary of lasting decisions here.

> **Next session – start here (updated 2026-12-09). Claude must mention this box in the first reply of a session and update or remove it as the items are done:**
>
> **Sprint 5 (7–10 Dec 2026): ID-27, ID-34, ID-19, ID-30, ID-31 and ID-32** (told by the user, 2026-12-07; all six still "To Do" in Jira on 2026-12-09). History (ID-37/38) stays on the backlog. Every other story counts as done or backlog and is not brought up (§10). Sprint 4's notes are in `docs/architecture/decisions.md` §9.14; what is still left there is under "Left from sprint 4" below. Jira's subtasks for sprint 5 are not known here: ask the user for them before starting a story. Developer setup (Neon, machine state) is in §4.2.
>
> **First in every session:** `git fetch`, then merge `origin/main` into the branch you work on, then `git log --stat <last checked>..origin/main -- processing-server/src dashboard/src ingestion-server mobile-app contracts`, and for each new commit check whether it changes something a diagram describes (controllers, endpoints, services, ports, pages, components, `contracts/`, tables, RabbitMQ messages); add those to the story's list before going on. Last checked against main at `fd1df69` (2026-12-09: ID-34, ID-19, ID-27, ID-30 and ID-32 merged; their diagrams are done).
>
> **Branches:** code goes on its own branch per story from `main` (§9.1: do not stack them; to try two together, merge them into a local branch that is never pushed). Diagrams for a story go on the same branch as its code, or on their own docs branch if the code is merged. The PR names the story.
>
> **Diagram rules (decided by the user 2026-12-03, still apply):** diagrams show only finished stories and the current sprint, nothing dashed for backlog stories. For each diagram, read the code it describes, list every difference, show the list to the user, then fix step by step; the code is the truth (if the code looks wrong, say so and leave the diagram). Danish text with code names in code spelling, quoted UI text in English (§10). Render every changed PlantUML file (`java -DPLANTUML_LIMIT_SIZE=16384 -jar <plantuml.jar> -tpng -o <scratchpad> <file>.puml`; without the flag the class diagram is cut off at 4096 px; the jar comes with the PlantUML plugin of Rider or IntelliJ) and drawio file (draw.io's `-x -f png` export) into the scratchpad and look at the PNG; commit PNGs only where the folder already has them. **Astah files (`.asta`) are edited with the Astah API** of an installed Astah Professional (a small Java program run with Astah's JRE: `ProjectAccessor.open`, `TransactionManager`, `BasicModelEditor`, `save`; delete the `.asta.bak` it leaves) and rendered with `astah-command -image all`. **C4 level 4 (code) is drawn in Astah as UML class diagrams** (decided 2026-12-04). **Both class diagrams are kept and must match** (decided 2026-12-04): `klassediagram-system.puml` and `class-diagram.asta`. **The EER and GR diagrams follow the team's notation standards** (natural keys `{PK}`/`{PPK}` in the EER, keys and `{FK}` as constraints in the GR) and mirror main-db, not the code: change only what the database has changed, never the notation, and ask the user before anything that touches keys, weak entities or multiplicities. Login (ID-19/30/31/32) adds to `organizers`, so check both before changing them.
>
> **Sprint 5 plan, step by step per story (approved by the user 2026-12-09; Jira subtask IDs in brackets). Order: ID-34 (done) → ID-19 (done) → ID-27 (done) → ID-30 (done) → ID-32 (done) → ID-31.** Tick steps off here as they are done.
>
> **ID-34 edit a zone: done, PR #77 merged 2026-12-09.** ID-238/212/197 can go to Done in Jira. `EditZoneEndpointTests` uses `CreateSignedInClient()` since main was merged into ID-19.
>
> **ID-27 zone capacity: done, PR #79 merged 2026-12-09** (`system-test-id27.md` 9/9 OK; UC4 names the 90 % warning, the sidebar's amber circle is the notification, the 90 % rule stays in the dashboard until HeatmapSnapshot v2, §9.13). ID-202/208/203/205/206/207 can go to Done in Jira.
>
> **ID-30 change password: done, PR #80 merged 2026-12-09.** ID-227/232/225/200/228/226 can go to Done in Jira. Steps as they were done:
> 1. ✔ SSD `ssd-skift-kodeord.puml` (ID-227), 2026-12-09.
> 2. ✔ Contract: `ChangePasswordRequest.v1.json` (`currentPassword` min 1, `newPassword` min 10; the repeat is checked only in the dashboard) and `POST /auth/change-password` (200 with a new `LoginResponse` so `must_change_password` is cleared; 400 for a broken rule **and for a wrong current password**, keyed `currentPassword`; 401 only for a missing or expired token). **Decided by the user 2026-12-09:** a wrong current password is a 400, not a 401, because `AuthorizationMessageHandler` signs the organizer out on a 401 to a request with a token.
> 3. ✔ Domain: `Organizer.ChangePassword(newPassword, hash)` checks the rule (`Organizer.MinPasswordLength = 10`, ArgumentException with ParamName `newPassword`), stores `hash(newPassword)` and clears `MustChangePassword`; it takes the password, not a hash, so the rule lives in the domain without depending on `IPasswordHasher`. `OrganizerTests` (7 tests).
> 4. ✔ Database (ID-232): `IOrganizerRepository.UpdateAsync` (throws `InvalidOperationException` for an unknown username) with `EfOrganizerRepository` (loads the row, `SetValues`, saves) and `InMemoryOrganizerRepository` (now stores and returns copies, like a database); no migration (`MainDbModelTests` pass). `InMemoryOrganizerRepositoryTests` (3). The EF version has no automatic test (no repository runs against PostgreSQL in the C# tests): the system test in step 7 checks it against main-db.
> 5. ✔ Processing server (ID-225): `ChangePasswordService.ChangePasswordAsync(username, currentPassword, newPassword)` in `Application/SignIn/` returns a `SignedIn` with a new token, null for a wrong current password or an unknown account, and lets the domain's `ArgumentException` (`newPassword`) through; `AuthController.ChangePassword` (`[AllowAnonymous]` moved from the class to `Login`; the organizer is `User.Identity.Name`, the token's sub) answers 200 / `ValidationProblem` keyed `currentPassword` or `newPassword`; `ChangePasswordRequestDto` (`[Required]`, `[MinLength(10)]`); requests 9–12 in `Auth.http`; `ChangePasswordServiceTests` (5). Note for step 6: a 400 from `[MinLength]` is keyed `NewPassword` (PascalCase, the known to-do in §9), so `HttpAuthApi` must compare keys ignoring case, like `HttpEventsApi`.
> 6. ✔ Dashboard (ID-200): `ChangePasswordRequestDto` in Core; `IAuthApi.ChangePasswordAsync` (null on 401, `ApiValidationException` on 400 with keys normalized by `HttpEventsApi.NormalizeKeys`); `FakeAuthApi` remembers a changed password until the page is reloaded (then Sign In and the next change need it); `AuthService.ChangePasswordAsync` keeps the new token in the session; `Settings.razor` checks the fields, sends, and shows "Your password has been changed" (green), "The current password is wrong" / "At least 10 characters" under the field, or "Could not change the password. Please try again later." (red); the button is disabled while sending. Not yet tried in a browser (step 7's system test).
> 7. ✔ Tests (ID-228): `ChangePasswordEndpointTests` (6), contract tests on both sides (Api 3, dashboard 2), `AuthApiTests` for `HttpAuthApi`/`FakeAuthApi` (8); counts: processing-server Domain 82, Application 110, Api 155; dashboard 252. `system-test-id30.md` 10/10 OK on 2026-12-09 (own database `id30test` on the docker main-db, dropped afterwards, so no shared account changed).
> 8. ✔ SD `sd-skift-kodeord.puml` (ID-226); both class diagrams (`ChangePasswordService`, `Organizer.ChangePassword`/`MinPasswordLength`, `UpdateAsync`, `AuthController.ChangePassword`, both `ChangePasswordRequestDto`s, `IAuthApi.ChangePasswordAsync` with `<<throws>>`, `FakeAuthApi`, `AuthService`, the Settings label, the DTO note; in the `.asta` neighbours were moved and the Api package widened so nothing overlaps); `sd-log-ind`'s fake note says a changed password is needed until the page is reloaded; UC7 unchanged (it already says the organizer can change the password).
> 9. ✔ Draft PR #80, merged 2026-12-09.
>
> **ID-32 sign out: done, PR #81 merged 2026-12-09.** ID-234/201/235/233/236 and ID-230 can go to Done in Jira. Steps as they were done:
> 1. ✔ SSD `ssd-log-ud.puml` (ID-234), 2026-12-09.
> 2. ✔ Dashboard (ID-201), 2026-12-09: `NavMenu.SignOutAsync` (the "Sign Out?" dialog, busy text "Signing out…") → `AuthService.SignOutAsync` (renamed from `ClearAsync`) → `SessionStore.ClearAsync`, then `/sign-in` without a return address. No Api call (stateless JWT; a copied token stays valid until it expires). `SessionStore.Cleared` (an event, so the store still depends on nothing; a constructor dependency would make a cycle in `?feed=sim`) makes `CapacityBadgeService` stop the feed and forget the circles, so nothing live arrives after sign-out; it starts again after the next sign-in. **Decided by the user 2026-12-09:** the same applies when the Api answers 401 (`SessionExpirationNotifier`). New on the port: `IHeatmapFeed.StopAsync` (restartable; `DisposeAsync` calls it); `CapacityBadges.Clear`. Dashboard tests 257.
> 3. ✔ ID-230 "Implementer Authentication og Authorization med JSON Web Tokens (Dashboard og Processing)": done with ID-19 (§9.15), nothing left (the user, 2026-12-09); can go to Done in Jira.
> 4. ✔ Tests (ID-235): the unit tests came with step 2 (dashboard 257); `system-test-id32.md` 8/8 OK on 2026-12-09 in Chrome (own database `id32test` on the docker main-db, dropped afterwards). The hub's WebSocket was watched: it closes at sign-out and on a 401, and a new one opens after signing in again.
> 5. ✔ SD `sd-log-ud.puml` (ID-233); the 401 branch in `sd-log-ind`/`sd-skift-kodeord` and the note in `sd-zonekapacitet` point to it; both class diagrams (`IHeatmapFeed.StopAsync`, `CapacityBadges.Clear`, `SessionStore.Cleared`, `AuthService.SignOutAsync`, NavMenu → AuthService, CapacityBadgeService → SessionStore; in the `.asta` `Cleared` is the root class `event Func` with the type modifier `<Task>`, because Astah's `event Func` template has two parameters); C3 dashboard; UC7 unchanged (ID-236: it already says the organizer can sign out).
> 6. ✔ Draft PR #81, merged 2026-12-09.
>
> **ID-31 change the password at first login** (`feat/id-31-first-login` from `main`, started 2026-12-09):
> **Decided by the user 2026-12-10:** nothing is locked. The password is changed on Settings, and a notification (like the 90 % circles) shows until it is; the Api gets no 403 policy and the contract does not change. This breaks ID-31's AC2 ("Kodeordet skal skiftes, før resten af dashboardet kan bruges"): reword it with the team (`user-stories.md` is not changed until then).
> 1. ✔ SSD `ssd-foerste-login.puml` (ID-219), 2026-12-10 (its UI texts are proposals until the user approves them).
> 2. ✔ Dashboard (ID-199), 2026-12-10: `ReturnUrls.AfterSignIn(returnUrl, mustChangePassword)` opens Settings whatever was asked for (AC1); `AuthService.MustChangePasswordAsync` and `SessionChanged` (raised after signing in and after a change); the sidebar shows an amber "!" circle after Settings ("Change your password"), Settings an amber alert first in its grid ("You are still using the password you were given. Choose your own password."; at the top because Change password is in the last card); both go away after the change. `FakeAuthApi` answers `MustChangePassword` true until the password is changed (decided by the user 2026-12-10). Dashboard tests 262.
> 3. ✔ Tests (ID-220): the unit tests came with step 2 (dashboard 262); `system-test-id31.md` 8/8 OK on 2026-12-10 in Chrome (own database `id31test` on the docker main-db, dropped afterwards), incl. that the Api answers 201/204 with a `mustChangePassword` token (nothing locked) and that the flag survives an Api restart.
> 4. ✔ SD `sd-foerste-login.puml` (ID-218); `sd-log-ind` opens Settings via `AfterSignIn(returnUrl, mustChangePassword)`; both class diagrams (`ReturnUrls.SettingsPage` and the overload, `AuthService.SessionChanged`/`MustChangePasswordAsync`, the NavMenu and Settings labels; in the `.asta` the Core package was widened by 140 and `SignInAddress`/`SessionExpirationNotifier` moved down 15); C3 dashboard (SignIn, MainLayout, AuthService, FakeAuthApi; row 1 is 40 taller); UC7 unchanged (ID-224: it already says the given password is changed at first login).
> 5. ✔ Draft PR #82, 2026-12-10. When it is merged: ID-219/199/220/218/224 can go to Done in Jira, and sprint 5 is done; tell the team AC2 must be reworded.
>
> **ID-19 sign in: done, PR #78 merged 2026-12-09** (what was built and decided: `decisions.md` §9.15, summary in §9.15 below). ID-237/198/231/213 can go to Done in Jira.
>
> **Every branch:** `dotnet build` + `dotnet test` in `processing-server/` and `dashboard/` (check the counts went up), render each changed `.puml`, run the story's system test in a browser.
>
> **Left from sprint 4** (details in `docs/architecture/decisions.md` §9.14):
> - **PR #71 (`docs/review`) and PR #73 (`fix/id-25-draw-mode-pressed`) are merged (2026-12-07).** System tests run on 2026-12-07: ID-20 10/10 OK; ID-25 18/18 OK (TC-05 failed at first and passed again after PR #73, which writes `aria-pressed`/`aria-expanded` as `"true"`/`"false"` so the selected drawing mode and collapsed sidebar lists are styled).
> - Jira: ID-20 and ID-26 can be set to Done (code, tests, diagrams and system tests are in place); tell the team that counts are participants now, not positions added up, and that the capacity toasts became the sidebar's circles.
> - Clicked through in a browser by no one yet: ID-35's Delete event (Active Event, Edit Event, History) and ID-36's Delete zone (Active Event, Edit Event). Try the mobile app against `Ingestion – offline` for ID-29 (sends at the interval).
> - Open team decisions and questions are in §9.13 (ID-17 after the heatmap dots, sharing outside the area, a phone that keeps sharing after its event is deleted, the consent text's grid cells). Do not change ID-17, UC5 or §1.3/§1.4 until the team has decided.

---

## 1. Systemet (fra C2-diagrammet)

CrowdControl viser et live overblik over, hvor deltagere befinder sig til et event (fx en festival): antal deltagere pr. zone og i eventets område.

**Personer / aktører** (in C2 and in English: Event-Participant and Event Holder)

- **Deltager** – deltager i eventet, giver samtykke og deler sin position via mobil-appen.
- **Arrangør** – medarbejder hos arrangøren, der overvåger eventet og opretter events/zoner i dashboardet.

**Én arrangør pr. system (single-tenant).** Hver installation tilhører én arrangør. Ingen kunder/organisationer og ingen brugeradministration: udviklerne opretter arrangørens konto (seedet med hashet kodeord, ikke i repoet), og arrangøren skal ændre kodeordet ved første login.

**Containere**

| Container | Teknologi | Ansvar |
|---|---|---|
| Mobile app | JavaScript, HTML (mobilbrowser) | Læser position via Geolocation API i eventets interval og sender den pseudonymt. Serveres som statisk indhold af ingestion-server. |
| Ingestion-server | Java, Spring Boot | Modtager positioner, validerer dem mod aktive events og eventområder, rate-limiter og publicerer til køen. Serverer mobil-appen. |
| Event-database | PostgreSQL | Kopi af aktive events: ID, tidsrum og område. Ejes af ingestion-server. Ended events are deleted automatically (ID-39, §9.5). |
| Message broker | RabbitMQ | Kø med positioner (Java → C#) og exchange med event-ændringer (C# → Java). |
| Processing-server | C#, ASP.NET Core | Login, events, aggregation into grid cells, history, zones. Offers REST + SignalR only; it does not serve the dashboard. |
| Main Database | PostgreSQL | organizers, events, zones, history entries (§1.4). Ejes af processing-server. |
| Dashboard | C# Blazor WebAssembly | Live overview and an admin panel for events and zones. A standalone static site (port 5111), in its own solution `dashboard/`. |

**Kommunikation**

| Fra → Til | Hvad | Protokol |
|---|---|---|
| Mobile app → Ingestion-server | Sender positioner; henter statisk indhold og `GET /events/{eventId}` | REST, JSON/HTTPS |
| Ingestion-server → Event-database | Læser/skriver aktive events og eventområder | JDBC, SQL |
| Ingestion-server → RabbitMQ → Processing-server | Positioner (`positions`-kø) | AMQP |
| Processing-server → RabbitMQ → Ingestion-server | EventCreated / EventUpdated / EventDeleted (`event-changes`) | AMQP |
| Ingestion-server → Processing-server | Henter aktive events ved opstart | REST, JSON/HTTPS |
| Processing-server → Main Database | Læser/skriver bruger, events, zoner, historik | EF Core, SQL |
| Processing-server → Dashboard | Pusher live-opdateringer | SignalR, WebSocket |
| Dashboard → Processing-server | `GET /heatmap`, `/events`, `/events/{eventId}/zones`; history is planned (`HeatmapHistory` is still TODO, ID-37/38) | REST, JSON/HTTPS |

**Epics** (Jira-projekt `ID`; stories, acceptkriterier og use case-resuméer i `docs/architecture/analyse/krav/user-stories.md`)

| Epic | Stories | Indhold |
|---|---|---|
| ID-5 Håndtér samtykke & privatliv | ID-14, 15, 18, 21, 22 | Aktivt samtykke; information om data og opbevaringstid; stop deling; automatisk stop ved eventets slut; vis om positionen deles. |
| ID-6 Del position | ID-16, 20, 28, 29, 40 | Pseudonym deling; antal deltagere pr. zone; arrangøren bestemmer sendeintervallet; rate limiting pr. enhed; nøjagtighed i meter. |
| ID-7 Administrér event | ID-13, 23, 24, 33, 35 | Opret/redigér/slet event; liste over kommende og aktive events; et ændret event modtager positioner inden for 30 sekunder. |
| ID-8 Administrér zone | ID-25, 26, 27, 34, 36 | Opret/redigér/slet zoner; kapacitet med notifikation ved 90 % og markering ved overskridelse; ny zone vises straks med antal. |
| ID-9 Overvåg event | ID-17, 41 | Live overblik (grid-celler) og antal pr. zone uden genindlæsning; positioner uden for område og tidsrum afvises af ingestion. |
| ID-10 Se historik | ID-37, 38, 39 | Liste over afholdte events; afspil zonetal for et tidsinterval; automatisk sletning efter 24 måneder. |
| ID-11 Log ind & administrér konto | ID-19, 30, 31, 32 | Log ind (præoprettet konto, ingen adgang uden login); skift kodeord ved første login; ændre kodeord; log ud. |

Konsekvenser for arkitekturen:

- Ingestion-server rejects positions outside an active event's area and time span. It sends `sessionId`, the position, `accuracy` and `eventId` on.
- **Zones are handled only in processing-server (decided 2026-12-01):** `Boundary.Contains` in the C# domain decides which zones a position lies in. Java still looks up zones and sends `zoneIds` in `PositionReceived.v1` (required there); C# ignores it. Removing it is a breaking change (`PositionReceived.v2`, then Java's `FilteredPosition`, `PosData`, `Event.zonesContaining`), to agree with the Java developer.
- The mobile app gets the send interval and end time from ingestion's `GET /events/{eventId}` (ID-29, ID-21).
- Raw positions are never persisted; only participant counts per event and zone (§1.4), deleted after 24 months, and an event is deleted completely 24 months after it ended (§9.4). Opbevaringstiden står som fast tekst på samtykkesiden.

### 1.1 Begreber

| Begreb | Betydning |
|---|---|
| Event | Navn, start- og sluttid, et område (polygon) og et sendeinterval. Status: kommende, aktiv eller afsluttet. |
| Zone | Navngivent delområde inden for eventets område med valgfri kapacitet. Notifikation ved 90 %, markering over kapaciteten. |
| Sendeinterval | Hvor ofte mobil-appen sender positionen. Sættes pr. event. |
| Samtykke | Aktiv accept; trækkes tilbage med stop-knappen og ophører ved eventets sluttid. |
| Position | Koordinater, nøjagtighed i meter og tidspunkt, sendt med et tilfældigt session-ID. |
| Historik | Antal deltagere i eventet og zonerne over tid; slettes efter 24 måneder. |

### 1.2 Use cases

UC1–UC7, én pr. epic (resuméer i `user-stories.md`). Deltager: UC1, UC2. Arrangør: UC2 (sekundær), UC3 Administrér event, UC4 Administrér zone, UC5 Overvåg event, UC6 Se historik, UC7 Log ind & administrér konto. System: UC6 (sletning efter 24 måneder). UC3 is started fully dressed in `user-stories.md`.

### 1.3 Heatmap grid

`GridAggregator.Add` (`Application/MonitorEvent/`): `x = floor((lon - minLon) / cellSizeLon)`, `y = floor((lat - minLat) / cellSizeLat)`. The origin is the south-west corner of the event polygon's bounding box; the cell size is **fixed** (0.0002° lat × 0.00035° lon, about 22 × 22 m at 55° N), so a larger event gets more cells, not larger ones, and counts are comparable as density. Cells outside an irregular polygon never get positions and are not sent. Zone counts do not use the grid (`Boundary.Contains`). Keep the indices (not cell centres); rename `x`/`y` to `column`/`row` only in HeatmapSnapshot v2. Polar cells were rejected. Changing the aggregation or the snapshot affects the contract, both sets of DTOs and history, so agree on it first. Reasoning and alternatives: `decisions.md` §1.3.

### 1.4 History is stored as participant counts, not grid cells (team decision, recorded 2026-12-01)

**Grid cells are not stored in the database.** History (ID-37, ID-38, ID-39) consists of history entries: the number of participants in an event, and in each of its zones, at a given timestamp.

- **`HistoryEntry`**: a weak entity of `Event`. Key: the event's key + `timestamp`. Attribute: `participantCount`.
- **`ZoneHistoryEntry`**: a weak entity of `Zone`. Key: the zone's key + `timestamp`. Attribute: `participantCount`.
- Do **not** suggest storing grid cells (`x`, `y`, `count`) or a `cell` attribute on `HistoryEntry`.
- The live view (ID-17) still uses grid cells in `GridAggregator` and the SignalR snapshot; only the database stores counts.
- **`participantCount` is the number of distinct participants** (by `sessionId`), not positions. **`sessionId` is never persisted**; it lives only in memory in processing-server while counting.
- **`PositionReceived` v1 stays as it is**; `zoneIds` is not used (history decides zones with `Boundary.Contains`, §9.4).

The EER and GR diagrams follow this model: `Organizer`, `Event` (natural key `name` + `startTime` as `{PPK}` in the EER), `Zone` (weak, `name {PPK}`), `HistoryEntry` and `ZoneHistoryEntry`. Surrogate keys such as `event_id` appear only in the GR diagram.

### 1.5 Dashboard mockup (Balsamiq)

The team's Balsamiq mockup is the **target design for the finished dashboard** (Balsamiq Cloud, project **SEP3**, board "New board 1", <https://balsamiq.cloud/svx64zp/p4fmaj5/rA310>, readable with the Balsamiq MCP tools). Export and screen-by-screen description: `docs/architecture/design/balsamiq/board.png` and `README.md` there. The pages in `dashboard/src/CrowdControl.Dashboard/Pages/` follow its screens. Points still open against it:

- History needs zone counts over time (Now, Peak, Peak at); `HeatmapHistory` is still `TODO` (ID-37/38).
- A participant count for the whole event area is today the sum of the snapshot's `cells`.
- Read-only values in Settings (90 %, 50 m, 24 months, time zone, next automatic deletion) must match the fixed values in the code.
- Password rule "at least 10 characters" (ID-30). ID-31 has no screen on the board.
- There is no default send interval (decided 2026-12-03); it is set per event only.
- **The dashboard's UI is English, like the mockup (§10).** Copy the labels as they are.

### 1.6 Visual style: clean and minimal

`docs/architecture/design/balsamiq/material-dashboard.png` (Creative Tim's free Material Dashboard, MIT) decides **how it looks**: light grey page, the sidebar as a floating white card, content in white cards (radius 0.5rem, thin `#e5e5e5` border), small uppercase table headers, tabular numbers. Active nav item: light grey with bold text. **Colour only for meaning:** green for good numbers, amber at 90 % of capacity, red for over capacity and destructive actions.

- **Stylesheets** in `wwwroot/index.html`, in this order: `lib/material-dashboard/css/material-dashboard.min.css` (includes Bootstrap 5.3.3; its utilities may be used; its JS is not; keep `LICENSE.md` next to it), `css/theme.css` (our look, wins), `css/app.css` (Blazor UI and page helpers).
- **`theme.css`:** design tokens as `--cc-*` variables and components with the prefix `cc-`. **Pitfall:** Material Dashboard styles bare elements, so element defaults are written as `.cc-app :where(h1)`, not `:where(.cc-app) h1`.
- **Dark theme:** `wwwroot/js/theme.js` sets `data-theme`/`data-bs-theme` (system choice until the user picks one in Settings, kept in `localStorage` `cc-theme`). **A new colour goes in as a token with a value in both blocks**, never as a fixed colour in a rule. Map tiles are inverted in dark mode; the logo has a dark copy.
- **Fonts and icons are self-hosted**, with their licences next to them (must stay): Inter 4.1 (`wwwroot/fonts/inter/InterVariable.woff2`, SIL OFL) and Material Symbols Rounded (`wwwroot/fonts/material-symbols/`, Apache 2.0; one static instance, weight 400). An icon is its name as text: `<span class="material-symbols-rounded" aria-hidden="true">add</span>`.

---

## 2. Grundprincip: uafhængigt arbejde via Dependency Inversion

D'et i SOLID er *Dependency Inversion*: kode afhænger af abstraktioner (interfaces), ikke af konkrete implementeringer. Målet er, at alle kan arbejde uafhængigt af hinanden på tre niveauer:

1. **Mellem containerne** – fælles kontrakter i `contracts/` (contract-first); hver side bygger mod en fake af den anden.
2. **Inde i hver container** – Ports & Adapters; hver adapter er sit eget modul.
3. **Frontends mod backends** – mobil-appen og dashboardet udvikles mod fakes.

**Afhængighedsreglen:** alle pile peger indad: `domain ← application ← adapters ← bootstrap (composition root)`. `domain` har ingen afhængigheder; `application` afhænger kun af `domain` og definerer porte; hver adapter afhænger kun af `application` plus sin egen teknologi; kun `bootstrap` (Java) / `Api` (C#) kender alle moduler. Reglen håndhæves af byggesystemet (Maven-moduler / .NET project references).

**Hver service ejer sin egen database og sine egne migrationer** (Java: Flyway til event-db; C#: EF Core til main-db).

---

## 3. Repo-struktur (monorepo)

| Folder | Content |
|---|---|
| `contracts/` | The **only** thing shared across containers: `openapi/` (`ingestion-api.yaml`, `processing-api.yaml`), `asyncapi/` (`messaging.yaml`, `dashboard.yaml`), `schemas/` (`signalr/`, `rabbitMQ/`, `rest/`, `shared/common.v1.json`) |
| `ingestion-server/` | Java 21, Spring Boot 4.1.1, Maven multi-module (§5) |
| `processing-server/` | C# solution `CrowdControl.Processing.sln` (§6) |
| `dashboard/` | C# solution `CrowdControl.Dashboard.sln`: `Core ← Adapters ← Dashboard` (§6.4) |
| `mobile-app/` | Plain HTML/JS/CSS, no build tool (§7) |
| `tools/participant-simulator/` | Dev tool, own solution (§4.1) |
| `docs/architecture/` | `analyse/` (krav, ssd), `design/` (balsamiq, c1–c4, klassediagram, sekvensdiagrammer, kommunikationsprotokol, Databasediagrammer), `test/` (written system tests), `styles/` (PlantUML styles), `decisions.md` |
| root | `docker-compose.yml` (RabbitMQ, main-db 5434, event-db 5433; user/password `crowdcontrol`), `.run/`, `.vscode/`, `README.md` |

There are no project references between `dashboard/` and `processing-server/`: the DTOs exist on both sides, kept in sync by `contracts/` and contract tests on both sides. Java adapters lie flat with the prefix `adapter-`.

---

## 4. IDE-opsætning

- `ingestion-server/` in IntelliJ; `processing-server/` and `dashboard/` each in their own Rider window. Udviklingsmiljøet er Windows (Maven med `.\mvnw.cmd` fra `ingestion-server/`); this machine is Linux (`./mvnw`).
- Both C# solutions target `net10.0`, so the **.NET 10 SDK** is required (SDK 9 gives `NETSDK1045`; check `TargetFramework` in new projects).

### 4.1 Kørsel (fælles run-konfigurationer)

Alle har de samme konfigurationer; de ligger i git og må ikke laves lokalt i stedet (detaljer og fejlfinding i `README.md`).

| Tilstand | Ingestion (Spring-profil) | Api (launch-profil → miljø) | Docker compose |
|---|---|---|---|
| `offline` | `offline`: in-memory fakes, ingen RabbitMQ/event-db | `offline` → `Offline`: ingen RabbitMQ (main-db bruges stadig) | Nej |
| `lokal` | `lokal`: rigtig infrastruktur, kun `127.0.0.1` | `lokal` → `Development`, `localhost:5262` | Ja |
| `LAN` | `lan`: Cloudflare quick tunnel med HTTPS-link (Geolocation kræver HTTPS) | `lan` → `Development`, `0.0.0.0:5262` | Ja |

- **IntelliJ:** root `.run/` (Maven `-pl bootstrap -am spring-boot:run`). **Rider:** `processing-server/.run/` and `dashboard/.run/` (Rider only sees the `.run/` next to the open solution). **VS Code:** `.vscode/launch.json` + `tasks.json`, with compounds `Alt – lokal`/`Alt – LAN`. The `launchSettings.json` files only contain the three profiles (Api 5262, dashboard 5111); do not add `http`/`https` profiles.
- **Dashboard** (port 5111) calls the Api via `ApiBaseUrl` in `wwwroot/appsettings.json` (`http://{host}:5262`); the Api allows its origin via CORS (`Dashboard:Origins`).
- **Data modes:** `?feed=fake` (fake data, no Api), `?feed=sim` (`SimulatedHeatmapFeed` in a real event's area) or `?feed=real`, remembered across navigation. Not chosen by environment: .NET 10 fixes a standalone WASM app's environment at build time, so `IsEnvironment(...)` in the dashboard is always `Development`.
- **Storage in the Api:** `Persistence:Mode` = `Database` (default, EF Core against main-db) or `InMemory`. A hosted PostgreSQL (**Neon**, §4.2) is used when `ConnectionStrings:MainDb` is set in user secrets or the environment, never in `appsettings.json`; the Api logs `main-db: host:port/database` at startup. **Pitfall:** in `Offline`, user secrets win over environment variables, so `Api – offline` writes to Neon when a Neon secret is set; to test against docker, run `lokal` with `ConnectionStrings__MainDb` set and check the logged host. Manual requests: `processing-server/src/CrowdControl.Api/Events.http`.
- **Participant simulator:** `dotnet run --project tools/participant-simulator/src/CrowdControl.Simulator` (`-- --help` lists options) needs ingestion and the Api in `lokal`/`LAN`. It creates a "Simuleret festival", lets `--participants` phones (default 200) send at the event's interval, adds `--bad-share` invalid positions, and deletes the festival at the end unless `--keep`/`--event <id>`. Exit code 3: a check answered differently; 1: a server was not reachable. From a teammate's PC: host in `LAN`, use the `Simulator (LAN):` line the Api prints.
- Startup links are printed by `bootstrap/…/startup/` (Java) and `Api/StartupLinks.cs` (C#, also the dashboard's links). New applications must print their link too.

### 4.2 Developer setup

**Neon (team's main-db):** if the Api logs `main-db: localhost:5434/maindb` instead of a `….neon.tech` host, or the user asks about the database, suggest connecting to Neon. Each developer runs this once in their own terminal, with the team's Neon URL in place of the placeholder:

```bash
dotnet user-secrets set "ConnectionStrings:MainDb" "postgresql://<user>:<password>@<host>.neon.tech/neondb?sslmode=require&channel_binding=require" --id d0927609-eee8-4d73-90ba-85a6780428e0
```

The URL contains the password: it must **never** be written in this file, in git or in the chat; tell the user to paste it only into their own terminal (keep the quotes, the URL contains `&`). Use Neon's direct connection, not the pooler. Check with `dotnet user-secrets list --id …` (own terminal only).

**Tools for diagrams:** the PlantUML jar comes with Rider's plugin (Linux: `~/.local/share/JetBrains/Rider2026.2/plantuml4idea/lib/plantuml-mit-*.jar`; Windows: `%APPDATA%/JetBrains/Rider2026.2/plugins/plantuml4idea/lib/`). Astah Professional (Windows, `C:/Program Files/astah-professional`): run an API program with `"$A/jre/bin/java" -Xshare:off -cp "$A/astah-api.jar;$A/astah-pro.jar" Edit.java <file>.asta`, render with `astah-command.bat -image all -f <file>.asta -t png -o <scratchpad>`.

**Build pitfall:** with Rider open on the same solution, `dotnet build`/`test` can hang or crash ("Internal CLR error") and run an old DLL. Run `dotnet build-server shutdown`, build with `-nodeReuse:false -p:UseSharedCompilation=false`, then `dotnet test --no-build`, and check that the test count changed as expected.

**Machine state** (one developer's Windows machine): .NET 10 SDK, Docker Desktop and `gh` are installed; Docker's `bin` may be missing from an older terminal's PATH. Everyone must have run `docker compose up -d` once after main-db moved to port 5434 (check `docker compose ps`: `0.0.0.0:5434->5432`).

---

## 5. Ingestion-server (Java)

Maven multi-module: `domain`, `application`, `adapter-rest-in`, `adapter-rabbit-in`, `adapter-rabbit-out`, `adapter-persistence-jdbc` (JDBC + Flyway migrations in `src/main/resources/db/migration/`), `adapter-processing-client`, `adapter-in-memory` (fakes for `offline`), `bootstrap`.

- The parent pom has **no** `<dependencies>` and **no** `spring-boot-maven-plugin`; internal module versions come from `<dependencyManagement>`. Only `bootstrap` has `spring-boot-maven-plugin`. Spring Boot 4 has split starters (e.g. `spring-boot-starter-webmvc`), each with its own `-test` starter.
- **Packages:** `dk.crowdcontrol.ingestion` (Application class in `bootstrap`, so component scanning finds all modules), then `.domain`, `.application` (`.port.in`, `.port.out`, `.service`), `.adapter.rest`, `.adapter.rabbit`, `.adapter.persistence`, `.adapter.processing`, `.adapter.inmemory`. No shared packages between modules.
- **Domain:** `Event`, `Boundary`, `Zone`, `GeoPoint`, `Position`, `FilteredPosition`, `SessionId`. **In-ports:** `ReceivePositionUseCase`, `ApplyEventChangeUseCase`, `GetEventInfoUseCase`, `SyncActiveEventsUseCase`, `DeleteEndedEventsUseCase`. **Out-ports:** `PositionPublisher`, `ActiveEventRepository`, `ActiveEventSource`, `RateLimiter`.
- Services have **no** Spring annotations; they are wired as `@Bean`s in `bootstrap` (`UseCaseConfig`). Profiles choose the implementation (`@Profile("!offline")` real adapter, `@Profile("offline")` fake). The `offline` profile also excludes DataSource/JDBC/Flyway/Rabbit autoconfiguration (`application-offline.properties`).
- `./mvnw clean verify` needs Docker (Testcontainers `postgres:17` in `JdbcActiveEventRepositoryTest`).

---

## 6. Processing-server (C#)

Projects: `CrowdControl.Domain`, `CrowdControl.Application` (one folder per use case, with its ports: `ManageEvent/`, `MonitorEvent/`, `RecordHistory/`, …), `CrowdControl.Infrastructure.Persistence` (EF Core, migrations), `CrowdControl.Infrastructure.Messaging` (RabbitMQ), `CrowdControl.Api` (host, REST, SignalR, `Program.cs`, `Contracts/` DTOs + `ToDto()`); tests `Domain.Tests`, `Application.Tests`, `Api.IntegrationTests`. References follow §2.

- `Application` knows no DTOs: it returns its own model (`HeatmapSnapshot`, `GridCell`, `ZoneCount`), and the Api maps it to DTOs that must match `contracts/` (contract tests).
- Each Infrastructure project exposes an extension method (`AddPersistence`, `AddRabbitMqMessaging`, `AddFakeMessaging`), so `Program.cs` stays thin. `Offline` and `Testing` use `AddFakeMessaging` (no positions received).
- Main ports: `IEventRepository` (`SaveAsync` new, `UpdateAsync` changes, `DeleteAsync`, …), `IEventChangePublisher`, `ILiveEventMonitor`, `IHistoryRepository`.
- **EF migrations:** `dotnet tool restore`, then `dotnet dotnet-ef migrations add <Navn> --project src/CrowdControl.Infrastructure.Persistence --startup-project src/CrowdControl.Api`. The Api runs `Database.Migrate()` at startup in Development/Offline. `MainDbModelTests` fail when a configuration changes without a migration.
- Integration tests use `WebApplicationFactory<Program>` (`ApiFactory`) in the environment `Testing` with `Persistence:Mode = InMemory`.

### 6.4 Dashboard (C#)

A client, so no domain layer (business rules stay in processing-server); ports & adapters on a small scale:

- **`CrowdControl.Dashboard.Core`** (no packages): `Contracts/` (DTOs written against `contracts/`), `Ports/` (`IHeatmapFeed`, `IEventsApi`, provisional `IHistoryApi`, `IAuthApi`), `State/` (UI state and pure UI logic: `EventLists`, `ZoneStatus`, `CapacityBadges`, `HistorySummary`, `SendIntervals`, `DataRetention`, …).
- **`CrowdControl.Dashboard.Adapters`**: real adapters (`SignalRHeatmapFeed`, `HttpEventsApi`, `HttpAuthApi`, `AuthorizationMessageHandler`), a fake per port (`FakeHeatmapFeed`, `FakeEventsApi`, `FakeHistoryApi`, `FakeAuthApi`, `FakeSmukfest`), `ApiAddress`, `AddHeatmapFeed()`/`AddEventsApi()`/`AddHistoryApi()`. Must run in WebAssembly.
- **`CrowdControl.Dashboard`**: Blazor WASM (Pages, Components, Layout, `Services/MapService` with JS interop to `map.js`); `Program.cs` is the composition root.

New Api calls from the dashboard become a port in Core, a real adapter and a fake in Adapters, and start in `contracts/` (§10). No automatic page tests (no bUnit).

---

## 7. Mobile-app

- Only a place where the participant consents to sharing their geolocation; to be embedded in another system later.
- `index.html` (information about data and 24-month retention, consent button, stop button, sharing status), `app.js` (`GET /events/{eventId}` on consent, then Geolocation API → `POST /positions` at the event's interval with a pseudonymous `sessionId`; stops at the end time), `styles.css` (no inline CSS). No frameworks, no build tool.
- `ingestion-server/bootstrap/pom.xml` copies `mobile-app/` to `static/` (`maven-resources-plugin:copy-resources`), so run ingestion via Maven (`spring-boot:run`) for the app to be served.
- The payload must follow `contracts/openapi/ingestion-api.yaml`.

---

## 8. Git and CI

- The repo root is `CrowdControl/`. `.run/` (both places) and `.vscode/launch.json`, `tasks.json`, `extensions.json` are in git; `dist/` must **not** be ignored (vendored libraries).
- CI path filters: `processing-server/**`, `dashboard/**`, `ingestion-server/**`, `tools/participant-simulator/**` build their own part; `contracts/**` builds all four.

---

## 9. Decisions that still apply

Short summaries; the full notes per story (steps, manual checks, test runs) are in `docs/architecture/decisions.md` under the same number.

**Open to-dos (not in a sprint; only when a story needs them, §10):**
- **Fields in `contracts/`** still missing: `HeatmapHistory` (ID-37/38), HeatmapSnapshot v2.
- **HeatmapSnapshot v2:** open decisions are `eventId` in the snapshot and `zoneId` per zone, keep `timestamp`/`eventName`, maybe `windowSeconds`, rename `x`/`y` to `column`/`row`, a `level` per zone (the 90 % rule moves to processing-server, §9.13), and whether `cells` stays (depends on ID-17, §9.13). Remove `zoneIds` in `PositionReceived.v2`. Background: `decisions.md` §9.
- Make acceptance criteria measurable (SMART).
- Central package management (`Directory.Packages.props` in both C# solutions).
- Open question: grid aggregation in `Domain` or `Application` (§3 used to say Domain; it is in `Application/MonitorEvent/`).
- Open question (ID-41): the time check trusts the phone's `timestamp`, not the server's clock.
- Dashboard: `map.fitBounds` to the data; show a status instead of crashing when the Api is down.
- Validation keys in camelCase (`SystemTextJsonValidationMetadataProvider`); `HttpEventsApi` normalizes them today.
- Docker (optional): a `dashboard` service serving the published output.

### 9.1 Dashboard as its own solution

The dashboard is a standalone static site; the Api offers REST + SignalR only and allows the dashboard's origin via CORS, so **login must be token based**: JWT bearer in the Api, `[Authorize]` on controllers and the hub, the token sent in `Authorization` and via SignalR's `accessTokenFactory`. Avoid stacked PRs (#22/#23 merged into their base branches instead of `main`).

### 9.2 Events (ID-13, ID-33)

- IDs are given when an event is saved (`Guid.CreateVersion7()`); `SaveAsync` is for new events, `UpdateAsync` for changes (`Event.Update` keeps ID and zones).
- The domain validates itself on construction (`Event`, `Boundary`, `GeoPoint`); DTO attributes repeat the simple rules so the 400 names the field. "The end time must be in the future" is checked in `EventService`. "Active" means not ended yet.
- `PUT /events/{eventId}` has no `id` in the body. Routes use `{eventId:guid}`.
- Validation messages are English; keys that travel over an API are camelCase; text a user sees is a sentence, never a key (decided 2026-12-04).

### 9.3 Zones (ID-25)

1. Own endpoint, one zone per call: `POST /events/{eventId}/zones` → 201 `Zone`; ID-34/36 are `PUT`/`DELETE /events/{eventId}/zones/{zoneId}`. Zones are never sent in `POST`/`PUT /events`.
2. "Inside the event area" = every corner inside **and** no edge crosses the event's edges; touching counts as inside.
3. Zones may overlap; a participant then counts in both.
4. Zone names are unique within an event, ignoring case (the snapshot identifies zones by name).
5. `EventService` gives the zone its ID; a zone is saved as part of its event.
6. Capacity came with ID-27 (optional `capacity`).
7. Validation messages are English from the domain; the dashboard shows its own text per key.
8. `GET /events/{eventId}` exists so the dashboard can draw zones inside the area.
9. Zones are handled only in processing-server (`Boundary.Contains`, §1).
10. Edges of an area must not cross each other (event and zone; `Boundary` rejects it with ParamName `area`).

A missing event gives `EventNotFoundException` → 404 ProblemDetails "Event not found".

### 9.4 main-db (EF Core)

- Tables follow the GR diagram: `organizers`, `events`, `event_perimeters`, `zones`, `zone_boundaries`, `history_entries`, `zone_history_entries` (migration `InitialGrSchema`).
- The Event aggregate is stored through persistence records (`Entities/`, `EventRecordMapping`) with a `corner_no` column; history and `Organizer` are mapped directly. Alternate keys are unique indexes (name + start time can be edited). Compositions cascade on delete. `UpdateAsync` adds, updates and deletes zone rows to match the domain event.
- **ID-39:** `DeleteExpiredHistoryService` (run by `ExpiredHistoryCleaner` at startup and daily) deletes history older than 24 months and events that ended more than 24 months ago (cascade).
- **Zones in history:** `RecordHistoryService` reads each event's zones per window and counts a participant in a zone if one of their positions is inside it; every zone gets an entry each window, also 0. Positions for events not in main-db are skipped.
- **Demo data:** `MainDbSeeder` fills an **empty** main-db once (Development/Offline, `Database` mode, `Seed:DemoData = true`); 35 Danish events (`Seeding/DemoCatalogue.cs`). On shared Neon, whoever starts first against an empty database seeds it for the team.

### 9.5 Ingestion's event-db

- `JdbcActiveEventRepository` stores the active events in event-db (`V1__create_active_events.sql`); `DeleteEndedEventsService` (via `EndedEventCleaner`) deletes ended events hourly.
- event-db always runs in docker, never on Neon. Plain PostgreSQL, not PostGIS: the containment rule stays in the domain. Areas are numbered corners. Ingestion logs `event-db: host:port/database` at startup.

### 9.6 Send interval and rate limit (ID-28, ID-29)

- Ingestion's `GET /events/{eventId}` gives `EventInfo` (200 upcoming/running, 404 unknown/ended, 400 not a UUID); `app.js` starts sharing only after it.
- A device may get one position through per **80 % of the event's send interval**; a 422 counts towards the limit. Order in `ReceivePositionService`: unknown event (422), rate limit (429), area and time (422).
- The limit is in memory (one ingestion instance) and a new session ID gives a new allowance (cannot be prevented while pseudonymous). The dashboard's 10 s minimum is not in `contracts/` or the domain (1 s).

### 9.7 Sharing stops at the end time (ID-21)

`app.js` checks the end time before each send and has an end timer. **Pitfalls:** `setTimeout` cannot wait more than 2^31 ms, so the timer waits at most a day at a time (`MAX_END_TIMER_MS`); Java sends up to nine decimals, so `parseTime()` cuts them; an unreadable end time means sharing does not start.

### 9.8 Event changes over RabbitMQ (ID-23)

- `EventService` publishes after saving via `IEventChangePublisher`: create → `event.created`, edit / add zone / delete zone → `event.updated` (whole event), delete → `event.deleted`. Exchange `event-changes` (topic, durable, declared by both sides); ingestion's queue `ingestion.event-changes` (durable, `event.*`).
- RabbitMQ down: the publisher logs and does not throw (3 s timeout); ingestion catches up at its next start. No outbox. Bad messages are discarded; other errors are retried 5 times.
- Known: a few-ms race between startup sync and the queue.

### 9.9 Delete an event (ID-35)

`DELETE /events/{eventId}` → 204 / 404; cascade removes everything incl. history; any event can be deleted, also ended ones; no confirmation in the Api (the dashboard asks). Ingestion's startup sync deletes stored events the Api no longer returns (IDs read before the fetch; the demo event is kept).

### 9.10 Delete a zone (ID-36)

`DELETE /events/{eventId}/zones/{zoneId}` → 204; 404 "Event not found" or "Zone not found" (`ZoneNotFoundException`). Sent as `EventUpdated`. The zone's history is deleted with it; the event's history is kept. Zones of ended events can be deleted.

### 9.11 Live counts (ID-26)

- `LiveEventMonitor` (singleton) keeps each participant's latest position per event in memory and builds a new `GridAggregator(event)` per running event for every snapshot, so counts are **current participants**, and a new zone counts at once.
- Window: 2 × the event's send interval, at least 30 s, using arrival time (not the phone's `timestamp`). Upcoming events give no snapshot; running events without positions give 0.
- `EventService` calls `ILiveEventMonitor.EventChanged`/`EventDeleted` after every change. `HeatmapBroadcaster` sends one `HeatmapUpdated` per running event; `GET /heatmap` returns the last snapshot sent.
- Dashboard: `ZoneStatus.IsFor` keeps only the page's event's snapshots; `ZonesDiffer` refetches the event when zone names change.
- Limits: renaming a running event makes an open Active Event page ignore snapshots until reloaded (no `eventId` in v1); counts restart at 0 after an Api restart.

### 9.12 Dashboard pages

Every Balsamiq screen is built. Create and Edit Event are one page (`EventEditor.razor`, `/create-event`, `/edit-event/{id}`); Active Event `/events/{id}`; History `/history/{id}` (`PastEvent.razor`, provisional `IHistoryApi`, only `FakeHistoryApi` answers; against the real Api it says history is not available); Settings; Sign In (`AuthLayout`, ID-19). Sidebar order: running then upcoming events; Past Events most recently ended first; an event moves when its end time passes. Fake data is a made-up Smukfest (`FakeSmukfest`). The quick guide on Home and ID-27 disagree (reaches capacity vs. 90 %). Full UI notes and the design profile: `decisions.md` §9.12.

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
- **Where the 90 % rule lives (decided by the user 2026-12-09):** it stays in the dashboard (`ZoneStatus.LevelFor`, used by the colours and `CapacityBadges`) while the snapshot is v1. With HeatmapSnapshot v2 it moves to processing-server: the domain `Zone` gives the level for a count, each zone in the snapshot gets a `level` (`none`/`ok`/`warning`/`over`), and the dashboard only colours by it. Rejected: a threshold set per event or zone, and separate SignalR messages when a zone crosses 90 % (no story asks for them).
- **The consent text still promises grid cells:** "Positionerne tælles sammen i felter på et kort (et "heatmap")" and "Det sammentalte antal personer pr. felt og zone … gemmes i 24 måneder". History stores counts per event and zone, not per cell (§1.4), and ID-20 removes the cells from the map. Rewrite it with ID-15 when the snapshot question (HeatmapSnapshot v2) is settled.


### 9.15 Sign in (ID-19)

JWT bearer (§9.1): `POST /auth/login` gives a token for 120 minutes with the claims `sub` and `must_change_password`; a fallback policy locks every endpoint and the hub except `POST /auth/login` and `GET /events/active` (ingestion's startup sync, decided 2026-12-09). One organizer account (decided 2026-12-09), created at startup from `Organizer:Accounts` with `MustChangePassword = true`; `Organizer:Accounts` and `Jwt:SigningKey` (at least 32 bytes) only in user secrets or the environment, and the Api does not start without the key. The dashboard keeps the session in `sessionStorage` (`cc-session`), `MainLayout` guards every page but `/sign-in`, and a 401 opens Sign In. The simulator signs in with `--username` and `CROWDCONTROL_PASSWORD`. Details: `decisions.md` §9.15.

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
- **The dashboard's UI text is English (team decision, 2026-12-02):** labels, buttons, messages and page titles, worded as in the Balsamiq mockup (§1.5). Danish text still in the dashboard (e.g. the messages on `EventZones.razor`) is translated when its page is rebuilt. **Text a user sees never names the system's parts** (decided by the user 2026-12-09): no "Api", "Is the Api running?", servers or other technical terms the organizer cannot know about; say what failed and what to do ("Could not change the password. Please try again later."). Older texts that break this (e.g. "Is the Api running?" on Sign In, Delete event/zone, Edit Event, Home, Active Event, History) are fixed only when the user agrees on it (§10, sprint scope); the user said to leave them for later (2026-12-09), on a branch of their own after ID-30. The mobile app's text stays Danish, since the participants are Danish.
- **All new documentation is written in English:** Javadoc, XML doc comments, code comments, README files, descriptions in `contracts/`, and new text in this file. Existing Danish text is not translated unless someone asks; when a Danish comment is rewritten anyway, write the new version in English. User-facing text in the apps (e.g. the consent page) follows the users' language and is not covered by this rule.
- **Exception: analysis and design diagrams are always in Danish** (decided 2026-12-01): SSDs, sequence diagrams (SD), communication protocols, C1–C4, class diagrams and other diagrams in `docs/architecture/`. This covers titles, labels, messages, notes and legends, e.g. "Arrangør", "Deltager", `gemZone(navn)`. Class, method, endpoint and field names from the code (`EventService.AddZoneAsync`, `POST /events/{eventId}/zones`, `zoneId`) keep their code spelling. Quoted UI text (dialog texts, error messages, labels) is quoted in English, exactly as the dashboard shows it (decided 2026-12-04). The rule for English above still applies to code, `contracts/`, README files and this file.
