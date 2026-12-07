# System test: ID-25 Create zones

A manual test of the whole chain for creating zones: the dashboard in a browser, the Api over
HTTP, and the domain rules in processing-server. It is run by a person against the real system,
not by CI. The automatic tests below it are listed in the traceability table at the end.

Zones are created on the Edit event page (`Pages/EventEditor.razor`, `/edit-event/{eventId}`),
since the event must be saved first. Active Event's "Add zone" opens the same page with
`?zone=new`, which starts drawing a zone at once.

| | |
|---|---|
| Story | ID-25 "Som Arrangør, ønsker jeg at kunne oprette zoner til mit event …" (epic ID-8, UC4) |
| Acceptance criteria | AC1: the organizer can create one or more zones for an event. AC2: each zone can get a name. AC3: the zones are drawn inside the event's area on the map. |
| Decisions tested | §9.3 in `CLAUDE.md`: 2 (inside = corners inside and no edge crossing out; the edge counts as inside), 3 (zones may overlap), 4 (unique names ignoring case), 10 (edges must not cross) |
| Diagrams | `analyse/ssd/ssd-opret-zone.puml`, `design/sekvensdiagrammer/sd-opret-zone.puml`, `design/kommunikationsprotokol/protocol-opret-zone.puml`, `design/c4/c4-processing-opret-zone.asta` |
| Out of scope | Zone counts on the live overview (ID-20, ID-26), capacity (ID-27: leave "Max capacity" empty), editing zones (ID-34), deleting zones (ID-36) |

## 1. Setup

1. Docker Desktop is running. Start `Infrastructure (docker compose)` and check with
   `docker compose ps` that main-db shows `0.0.0.0:5434->5432`. Preferably use the local
   main-db, so the test events do not end up in the team's Neon database: the Api logs
   `main-db: localhost:5434/maindb` at startup. If it logs a `neon.tech` host, the
   `ConnectionStrings:MainDb` user secret points to Neon (README, "Hosted main-db (Neon)").
2. Start `Api – lokal` (Rider, `processing-server/`). The Api listens on `http://localhost:5262`.
3. Start `Dashboard – lokal` (Rider, `dashboard/`). The dashboard runs on `http://localhost:5111`.
   Open it with `?feed=real` once, so the dashboard uses the real Api and not a remembered
   `sim` or `fake` mode.
4. Create the test event with request **1** in `processing-server/src/CrowdControl.Api/Events.http`
   ("Roskilde Festival", a rectangle). If its end time has passed, move the dates forward.
   Copy `eventId` from the response into `@eventId` at request 9. If the event already exists
   from an earlier run, the Api answers 400 ("An event with this name and start time already
   exists"); then take its `eventId` from request 8 (`GET /events/active`).
5. For TC-08, also create the L-shaped event below (same file, a new request, or any HTTP client)
   and note its `eventId`. Move the dates forward if they have passed.

   ```json
   POST http://localhost:5262/events
   {
     "name": "L-formet plads",
     "startTime": "2026-12-01T10:00:00Z",
     "endTime": "2026-12-31T22:00:00Z",
     "sendIntervalSeconds": 10,
     "area": [
       { "latitude": 55.6150, "longitude": 12.0700 },
       { "latitude": 55.6200, "longitude": 12.0700 },
       { "latitude": 55.6200, "longitude": 12.0775 },
       { "latitude": 55.6175, "longitude": 12.0775 },
       { "latitude": 55.6175, "longitude": 12.0850 },
       { "latitude": 55.6150, "longitude": 12.0850 }
     ]
   }
   ```

   The area is an L: a west arm and a south arm. The north-east corner is missing.
6. Open `http://localhost:5111/edit-event/{eventId}` with the rectangle's ID, or click the event
   under Active Events in the sidebar and then "Edit event".

The Api stores events and zones in main-db (`Persistence:Mode = Database`, the default). With
`Seed:DemoData` an empty main-db also gets demo events; they do not affect these tests. To start
again from an empty database, run `docker compose down -v` and repeat the setup.

## 2. Test cases

Fill in the result column with **OK** or **Fejl** plus a note, and the date and tester at the end.
Text in quotes is the exact English text the page shows.

| ID | Steps | Expected result | AC | Result |
|---|---|---|---|---|
| TC-01 Show event | Open the page for the rectangle (setup step 6). | "Fetching data…" until the event has loaded. The heading is "Edit event" with "Change Roskilde Festival, its area and its zones." The map zooms to the event; its area is grey and dashed. The card is titled "Zones (0)". | AC3 | OK. Title text and "Zones (0)" shown; the area is drawn dashed and the map zooms to it. |
| TC-02 Create a zone | Click "Draw zone". Click 4 corners inside the grey area. Type `Bøgescenen Sektion A` in "Zone name". Click "Add zone". | While drawing, the hint under the map says "Click on the map to add the zone's points, then give it a name and press Add zone." After saving: "Zone "Bøgescenen Sektion A" is saved." The zone is drawn on the map with its name and is the first row of the table; the title says "Zones (1)". | AC1, AC2, AC3 | OK. Hint text as expected; "Zone "Bøgescenen Sektion A" is saved.", "Zones (1)", row and map label. |
| TC-03 More than one zone | Draw and add a second zone `Kærligheden Sektion D` elsewhere in the area. | Both zones are on the map and in the table, the newest first; "Zones (2)". | AC1 | OK. Newest zone first in the table. |
| TC-04 Overlapping zones | Draw a zone `Foran scenen` that partly covers `Bøgescenen Sektion A`, and add it. | It is saved. Both zones are drawn on top of each other. | AC1 (decision 3) | OK. Overlapping zone saved, "Zones (3)". |
| TC-05 From Active Event | Open the rectangle's Active Event page (`/events/{eventId}`) and click "Add zone". | Edit event opens with `?zone=new`, drawing a zone has already started ("Draw zone" is selected), and the cursor is in "Zone name". | AC1 | Fejl. `?zone=new`, drawing has started (the zone hint is shown) and the cursor is in "Zone name", but "Draw zone" does not look selected: `aria-pressed="@(mode == DrawingMode.Zone)"` in `EventEditor.razor` renders `aria-pressed=""` when true and no attribute when false, so `[aria-pressed="true"]` in `theme.css` never matches. The same holds for "Draw event area". Fix: `? "true" : "false"`, as the "Map labels" switch does. |
| TC-06 Name taken | Draw a new zone inside the area and name it `BØGESCENEN SEKTION A` (other letters). Click "Add zone". | It is not saved. Under the name field: "The name is missing, or the event already has a zone with that name". The drawn zone is kept, so the name can be changed and added again without drawing it again. | AC2 (decision 4) | OK. "BØGESCENEN SEKTION A" rejected with the name message; renamed to "Hjørnet" and saved without drawing again. |
| TC-07 Outside the area | Draw a zone with one corner clearly outside the grey area. Name it `Udenfor`. Click "Add zone". | It is not saved. The page says "The zone must lie inside the event's saved area, and its edges must not cross. Draw it again." Drawing starts again; the name is kept. | AC3 (decision 2) | OK. Area message shown, the name is kept, nothing saved. |
| TC-08 Across the missing corner of an L | Open Edit event for the L-shaped event. Draw a triangle: one corner near the top of the west arm, one near the east end of the south arm, one in the bottom-left. All corners are inside, but the edge between the first two cuts across the missing north-east corner. Name it `Over hjørnet`. Add it. | It is not saved; the same message as TC-07. A triangle drawn fully inside one arm is saved. | AC3 (decision 2) | OK. A zone across the L's inner corner is rejected; one in the arm is saved. |
| TC-09 Bow tie | On the rectangle, click 4 corners in the order top-left, bottom-right, top-right, bottom-left, so two edges cross. Name it `Sløjfe`. Add it. | It is not saved; the same message as TC-07. | AC3 (decision 10) | OK. Bow tie rejected with the area message. |
| TC-10 Too few corners | Click "Draw zone", click 2 corners, type a name and click "Add zone". | "Draw the zone with at least 3 points." Drawing continues; a third corner and "Add zone" save the zone. | AC3 | OK. "Draw the zone with at least 3 points.", then saved after the third point. |
| TC-11 No name, no drawing | (a) Draw a zone and click "Add zone" with an empty name. (b) Click "Clear", then "Add zone" without drawing. | (a) Under the name field: "Enter the zone's name"; the drawing is kept. (b) "Press Draw zone and draw the zone on the map first." Nothing is sent to the Api in either case. | AC2 | OK. (a) "Enter the zone's name", (b) "Press Draw zone and draw the zone on the map first."; nothing saved. |
| TC-12 Clear | Draw a zone, then click "Clear". | The drawn corners disappear and drawing stops. Nothing is saved: reloading the page shows the same zones as before. | AC1 | OK. Clear removes the drawing and nothing is saved. |
| TC-13 After a page reload | Reload the page (F5). | The event and all zones added so far are shown again; they come from the Api. | AC1 | OK. All five zones after a reload. |
| TC-14 Unknown event | Open `http://localhost:5111/edit-event/3f2a9c1e-5b7d-4e8a-9c21-7d4e5f6a8b90`. | The page "Event not found" with "The event may have been deleted, or the link is wrong." and a button "Back to Home". | – | OK. "Event not found" with the text and "Back to Home". |
| TC-15 Api down when loading | Stop the Api. Reload Edit event. | "The event could not be fetched. Is the Api running?" The page does not crash. | – | OK. "The event could not be fetched. Is the Api running?", no unhandled error. |
| TC-16 Api down when saving | Start the Api and open Edit event again. Draw a zone and name it. Stop the Api. Click "Add zone". | "The zone could not be saved. Is the Api running?" The drawn zone and the name are kept. | – | OK. "The zone could not be saved. Is the Api running?"; the name and the drawn corners are kept. |
| TC-17 Zones survive an Api restart | Start the Api again and reload Edit event. | The event and all its zones are shown, with the same names; they are stored in main-db. | AC1 | OK. After the Api restart the page shows the five saved zones, not the failed one. |
| TC-18 Ingestion-server sees the zones | With the Api running and zones created, run request **8** (`GET /events/active`) in `Events.http`. | The event has its zones in `zones` with `zoneId`, `name` and `area`. Ingestion-server gets them through `event.updated` (ID-23) and at its own startup. | – | OK. `GET /events/active` has the five zones (`zoneId`, `name`, `area`, `capacity`), and event-db's `zones` has the same five names. |

Tested by: automated run in headless Firefox (WebDriver), on request · Date: 2026-12-07 · Commit: `a567ed3` (docs/review; the code is `main` at `80d5a9b`). Docker in `lokal`, Api logged `main-db: localhost:5434/maindb`, ingestion and dashboard in `lokal`.

## 3. Traceability

Where each rule is also tested automatically (`processing-server/tests/`, `dashboard/tests/`).
TC-01, TC-02, TC-05 and TC-10–TC-16 test the page itself, which has no automatic tests (there is no bUnit).

| Rule | System test | Integration test (`ZoneEndpointTests`) | Unit tests |
|---|---|---|---|
| A zone is created and returned with an ID (AC1, AC2) | TC-02, TC-03 | `CreateZone_ValidZone_Returns201WithLocationAndTheZone` | `EventServiceTests`, `EventTests.AddZone_ZoneInsideTheArea_IsAdded`, `ZoneTests` |
| The event shows its zones | TC-13, TC-17, TC-18 | `GetEvent_AfterCreatingAZone_ContainsTheZone` | `EventContractTests` |
| Zones may overlap (decision 3) | TC-04 | `CreateZone_OverlappingZoneAndTheWholeArea_AreBothCreated` | `EventTests.AddZone_OverlappingZones_AreBothAdded`, `GridAggregatorTests.Add_PositionWhereTwoZonesOverlap_CountsInBothZones` |
| Unique names ignoring case (decision 4) | TC-06 | `CreateZone_NameAlreadyUsedIgnoringCase_Returns400WithName` | `EventTests.AddZone_NameAlreadyUsedIgnoringCase_ThrowsWithName`, `FakeEventsApiTests` |
| Inside the event's area (AC3, decision 2) | TC-07, TC-08 | `CreateZone_ZoneOutsideTheEvent_Returns400WithArea` | `BoundaryTests.ContainsBoundary_*`, `EventTests.AddZone_ZoneOutsideTheArea_*` |
| The edge counts as inside (decision 2) | – (cannot be clicked exactly; request 13 in `Events.http`) | `CreateZone_OverlappingZoneAndTheWholeArea_AreBothCreated` | `BoundaryTests.ContainsPoint_OnEdgeOrCorner_IsTrue`, `GridAggregatorTests.Add_PositionOnTheZonesEdge_CountsInZone` |
| Edges must not cross (decision 10) | TC-09 | `CreateZone_ZoneShapedLikeABowTie_Returns400WithArea` | `BoundaryTests.Constructor_BowTie_ThrowsWithArea`, `EventServiceTests` |
| At least 3 corners | TC-10 | `CreateZone_TwoCorners_Returns400` | `BoundaryTests.Constructor_TwoPoints_Throws` |
| Unknown event gives 404 | TC-14 | `CreateZone_UnknownEvent_Returns404`, `GetEvent_UnknownEvent_Returns404` | `EventServiceTests`, `HttpEventsApiTests` |
| Errors per field reach the page | TC-06, TC-07 | – | `HttpEventsApiTests` (key normalization), `ApiValidationExceptionTests` |
| `/events/active` still works next to `/events/{eventId:guid}` | TC-18 | `GetActiveEvents_StillWorksNextToTheEventRoute` | – |
