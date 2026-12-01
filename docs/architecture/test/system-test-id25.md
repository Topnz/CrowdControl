# System test: ID-25 Create zones

A manual test of the whole chain for creating zones: the dashboard in a browser, the Api over
HTTP, and the domain rules in processing-server. It is run by a person against the real system,
not by CI. The automatic tests below it are listed in the traceability table at the end.

| | |
|---|---|
| Story | ID-25 "Som Arrangør, ønsker jeg at kunne oprette zoner til mit event …" (epic ID-8, UC4) |
| Acceptance criteria | AC1: the organizer can create one or more zones for an event. AC2: each zone can get a name. AC3: the zones are drawn inside the event's area on the map. |
| Decisions tested | §9.3 in `CLAUDE.md`: 2 (inside = corners inside and no edge crossing out; the edge counts as inside), 3 (zones may overlap), 4 (unique names ignoring case), 10 (edges must not cross) |
| Diagrams | `analyse/ssd/ssd-opret-zone.puml`, `design/sekvensdiagrammer/sd-opret-zone.puml`, `design/kommunikationsprotokol/protocol-opret-zone.puml`, `design/c4/c4-processing-opret-zone.drawio` |
| Out of scope | Zone counts on the live overview (ID-26), capacity (ID-27), editing and deleting zones (ID-34, ID-36) |

## 1. Setup

1. Docker Desktop is running. Start `Infrastructure (docker compose)` and check with
   `docker compose ps` that main-db shows `0.0.0.0:5434->5432`. Preferably use the local
   main-db, so the test events do not end up in the team's Neon database: the Api logs
   `main-db: localhost:5434/maindb` at startup. If it logs a `neon.tech` host, the
   `ConnectionStrings:MainDb` user secret points to Neon (README, "Hosted main-db (Neon)").
2. Start `Api – lokal` (Rider, `processing-server/`). The Api listens on `http://localhost:5262`.
3. Start `Dashboard – lokal` (Rider, `dashboard/`). The dashboard runs on `http://localhost:5111`.
4. Create the test event with request **1** in `processing-server/src/CrowdControl.Api/Events.http`
   ("Roskilde Festival", a rectangle). If its end time has passed, move the dates forward.
   Copy `eventId` from the response into `@eventId` at request 9. If the event already exists
   from an earlier run, the Api answers 400 ("An event with this name and start time already
   exists"); then take its `eventId` from request 8 (`GET /events/active`).
5. For TC-07, also create the L-shaped event below (same file, a new request, or any HTTP client)
   and note its `eventId`:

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
6. Open `http://localhost:5111/events/{eventId}/zones` with the rectangle's ID. The page has no
   link in the menu yet; it moves into Edit Event with ID-33.

The Api stores events and zones in main-db (`Persistence:Mode = Database`, the default). With
`Seed:DemoData` an empty main-db also gets demo events; they do not affect these tests. To start
again from an empty database, run `docker compose down -v` and repeat the setup.

## 2. Test cases

Fill in the result column with **OK** or **Fejl** plus a note, and the date and tester at the end.
Text in quotes is the exact Danish text the page shows.

| ID | Steps | Expected result | AC | Result |
|---|---|---|---|---|
| TC-01 Show event | Open the page for the rectangle (setup step 6). | The heading is "Zoner – Roskilde Festival". The map zooms to the event; its area is grey and dashed. The list says "Eventet har ingen zoner endnu." | AC3 | |
| TC-02 Create a zone | Click "Tegn zone". Click 4 corners inside the grey area. Click "Færdig". Type `Bøgescenen Sektion A`. Click "Gem zone". | While drawing, the page says "Klik zonens hjørner på kortet, og tryk "Færdig"." After "Færdig": "Zone med 4 hjørner tegnet. Giv den et navn, og gem den." After saving: "Zonen "Bøgescenen Sektion A" er oprettet." The zone is drawn in blue with its name and appears in the list. | AC1, AC2, AC3 | |
| TC-03 More than one zone | Draw and save a second zone `Kærligheden Sektion D` elsewhere in the area. | Both zones are on the map and in the list. | AC1 | |
| TC-04 Overlapping zones | Draw a zone `Foran scenen` that partly covers `Bøgescenen Sektion A`, and save it. | It is created. Both zones are drawn on top of each other. | AC1 (decision 3) | |
| TC-05 Name taken | Draw a new zone inside the area and name it `BØGESCENEN SEKTION A` (other letters). Save. | It is not created. Under the name field: "Der findes allerede en zone med det navn." The drawn zone is still on the map, so the name can be changed and saved again. | AC2 (decision 4) | |
| TC-06 Outside the area | Draw a zone with one corner clearly outside the grey area. Name it `Udenfor`. Save. | It is not created. The page says "Zonen skal ligge inden for eventets område, og dens kanter må ikke krydse hinanden. Tegn den igen." | AC3 (decision 2) | |
| TC-07 Across the missing corner of an L | Open the page for the L-shaped event. Draw a triangle: one corner near the top of the west arm, one near the east end of the south arm, one in the bottom-left. All corners are inside, but the edge between the first two cuts across the missing north-east corner. Name it `Over hjørnet`. Save. | It is not created; the same message as TC-06. A triangle drawn fully inside one arm is created. | AC3 (decision 2) | |
| TC-08 Bow tie | On the rectangle, click 4 corners in the order top-left, bottom-right, top-right, bottom-left, so two edges cross. Name it `Sløjfe`. Save. | It is not created; the same message as TC-06. | AC3 (decision 10) | |
| TC-09 Too few corners | Click "Tegn zone", click 2 corners, click "Færdig". | The page says "En zone skal have mindst 3 hjørner." Drawing continues; a third corner and "Færdig" work. | AC3 | |
| TC-10 Cancel | Draw a zone, click "Færdig", then "Annullér". | The drawn zone and the name field disappear. Nothing is saved: reloading the page shows the same zones as before. | AC1 | |
| TC-11 After a page reload | Reload the page (F5). | The event and all zones created so far are shown again; they come from the Api. | AC1 | |
| TC-12 Unknown event | Open `http://localhost:5111/events/3f2a9c1e-5b7d-4e8a-9c21-7d4e5f6a8b90/zones`. | The page "Eventet findes ikke" with "Eventet er måske blevet slettet, eller linket er forkert." and a link "Tilbage til forsiden". | – | |
| TC-13 Api down when loading | Stop the Api. Reload the zone page. | "Eventet kunne ikke hentes. Kører Api'et?" The page does not crash. | – | |
| TC-14 Api down when saving | Start the Api and repeat setup steps 4 and 6. Draw a zone. Stop the Api. Click "Gem zone". | "Zonen kunne ikke gemmes. Prøv igen." The drawn zone is kept. | – | |
| TC-15 Zones survive an Api restart | Start the Api again and open the page with the same `eventId`. | The event and all its zones are shown, with the same names; they are stored in main-db. | AC1 | |
| TC-16 Ingestion-server sees the zones | With the Api running and zones created, run request **8** (`GET /events/active`) in `Events.http`. | The event has its zones in `zones` with `zoneId`, `name` and `area`. Ingestion-server reads this list at its own startup. | – | |

Tested by: ______________________ Date: ____________ Commit: ____________

## 3. Traceability

Where each rule is also tested automatically (`processing-server/tests/`, `dashboard/tests/`).
TC-01, TC-02 and TC-09–TC-14 test the page itself, which has no automatic tests (there is no bUnit).

| Rule | System test | Integration test (`ZoneEndpointTests`) | Unit tests |
|---|---|---|---|
| A zone is created and returned with an ID (AC1, AC2) | TC-02, TC-03 | `CreateZone_ValidZone_Returns201WithLocationAndTheZone` | `EventServiceTests`, `EventTests.AddZone_ZoneInsideTheArea_IsAdded`, `ZoneTests` |
| The event shows its zones | TC-11, TC-16 | `GetEvent_AfterCreatingAZone_ContainsTheZone` | `EventContractTests` |
| Zones may overlap (decision 3) | TC-04 | `CreateZone_OverlappingZoneAndTheWholeArea_AreBothCreated` | `EventTests.AddZone_OverlappingZones_AreBothAdded`, `GridAggregatorTests.Add_PositionWhereTwoZonesOverlap_CountsInBothZones` |
| Unique names ignoring case (decision 4) | TC-05 | `CreateZone_NameAlreadyUsedIgnoringCase_Returns400WithName` | `EventTests.AddZone_NameAlreadyUsedIgnoringCase_ThrowsWithName`, `FakeEventsApiTests` |
| Inside the event's area (AC3, decision 2) | TC-06, TC-07 | `CreateZone_ZoneOutsideTheEvent_Returns400WithArea` | `BoundaryTests.ContainsBoundary_*`, `EventTests.AddZone_ZoneOutsideTheArea_*` |
| The edge counts as inside (decision 2) | – (cannot be clicked exactly; request 13 in `Events.http`) | `CreateZone_OverlappingZoneAndTheWholeArea_AreBothCreated` | `BoundaryTests.ContainsPoint_OnEdgeOrCorner_IsTrue`, `GridAggregatorTests.Add_PositionOnTheZonesEdge_CountsInZone` |
| Edges must not cross (decision 10) | TC-08 | `CreateZone_ZoneShapedLikeABowTie_Returns400WithArea` | `BoundaryTests.Constructor_BowTie_ThrowsWithArea`, `EventServiceTests` |
| At least 3 corners | TC-09 | `CreateZone_TwoCorners_Returns400` | `BoundaryTests.Constructor_TwoPoints_Throws` |
| Unknown event gives 404 | TC-12 | `CreateZone_UnknownEvent_Returns404`, `GetEvent_UnknownEvent_Returns404` | `EventServiceTests`, `HttpEventsApiTests` |
| Errors per field reach the page | TC-05, TC-06 | – | `HttpEventsApiTests` (key normalization), `ApiValidationExceptionTests` |
| `/events/active` still works next to `/events/{eventId:guid}` | TC-16 | `GetActiveEvents_StillWorksNextToTheEventRoute` | – |
