# System test: ID-34 Edit zones

A manual test of the whole chain for editing a zone: the dashboard in a browser, the Api over
HTTP, the domain rules in processing-server and the live overview. It is run by a person against
the real system, not by CI. The automatic tests are listed in the traceability table at the end.

Zones are edited on the Edit event page (`Pages/EventEditor.razor`, `/edit-event/{eventId}`), in
the zones table: **Edit** turns the row's name and capacity into inputs and shows **Redraw**,
which makes the zone's corners movable on the map (pressed again, it cancels the drawing and keeps
the name and capacity). **Confirm** (the Edit button) saves the name, capacity and any new area
together with one `PUT /events/{eventId}/zones/{zoneId}`. Active Event's **Edit** on a zone opens Edit Event.

| | |
|---|---|
| Story | ID-34 "Som Arrangør, ønsker jeg at kunne redigere zoner i mit event …" (epic ID-8, UC4) |
| Acceptance criteria | AC1: the organizer can change a zone's name, area and capacity. AC2: the overview uses the new values right after the change. |
| Decisions tested | §9.3 in `CLAUDE.md`: 1 (`PUT` on the zone's path), 2 (inside the event's area), 4 (unique names ignoring case; a zone keeps its own name), 10 (edges must not cross); `decisions.md` §9.16 |
| Diagrams | `analyse/ssd/ssd-rediger-zone.puml`, `design/sekvensdiagrammer/zone/sd-rediger-zone-dashboard.puml`, `design/sekvensdiagrammer/zone/sd-rediger-zone-processing.puml` (ID-210, ID-209) |
| Out of scope | Creating zones (ID-25), deleting zones (ID-36), the capacity colours themselves (ID-27) |

## 1. Setup

1. Start `Infrastructure (docker compose)`, `Api – lokal` and `Dashboard – lokal` as in
   `system-test-id25.md` §1, steps 1–3 (preferably against the local main-db, not Neon). Open
   the dashboard with `?feed=real` once.
2. Create the test event with request **1** in `processing-server/src/CrowdControl.Api/Events.http`
   ("Roskilde Festival"). Its start time must be in the past and its end time in the future for
   TC-07 (a running event); move the dates if needed.
3. On `http://localhost:5111/edit-event/{eventId}` create two zones as in ID-25: `Orange Scene`
   (max capacity `500`) and `Arena`, both inside the area.
4. For TC-07, start the participant simulator against the event:
   `dotnet run --project tools/participant-simulator/src/CrowdControl.Simulator -- --event <eventId>`
   (an existing event is never deleted by the simulator; `--keep` is only for a festival it creates).

## 2. Test cases

Fill in the result column with **OK** or **Fejl** plus a note, and the date and tester at the end.
Text in quotes is the exact English text the page shows.

| ID | Steps | Expected result | AC | Result |
|---|---|---|---|---|
| TC-01 Rename a zone | In the row `Orange Scene` click **Edit**, change the name to `Orange Stage`, click **Confirm**. | "Zone "Orange Stage" is saved." The row and the map label show `Orange Stage`; reloading the page shows it too. | AC1 || OK: message shown, row and map label `Orange Stage`, also after a reload |
| TC-02 Change the capacity | **Edit** on `Orange Stage`, set max capacity to `1000`, **Confirm**. | The row shows `1,000` and "Notify at" `900 participants`. | AC1 || OK: `1,000` and `900 participants` |
| TC-03 Remove the capacity | **Edit**, empty the capacity field, **Confirm**. | The row shows `–` for capacity and notify at. | AC1 || OK: `–` in both columns |
| TC-04 Redraw the area | **Edit** on `Arena`, click **Redraw**, move a corner inside the event's area, **Confirm**. | **Redraw** shows as pressed while drawing. "Zone "Arena" is saved." The zone is drawn with the new corner and no corner handles are left on the map; reloading the page shows the same shape. | AC1 || OK (2026-12-10): Redraw pressed while drawing; message shown, new shape drawn, no handles left; the Api has the new corners |
| TC-05 Name of another zone | **Edit** on `Arena`, type `orange stage`, **Confirm**. | "The name is missing, or the event already has a zone with that name." The row stays in edit mode; nothing is saved. | AC1 || OK: message shown, row stays in edit mode; the Api still has `Arena` |
| TC-06 Area outside the event | **Edit** on `Arena`, **Redraw**, move a corner outside the grey area, **Confirm**. | "The zone must lie inside the event's saved area, and its edges must not cross." The row stays in edit mode and the drawing stays open to be corrected; nothing is saved. | AC1 || OK (2026-12-10): message shown; the row stays in edit mode, Redraw stays pressed and the drawing is open again |
| TC-07 The overview follows at once | With the simulator running, open Active Event in a second tab. In Edit Event, rename `Arena` to `Arena Nord` and redraw it smaller. | Within the next snapshot (a few seconds) Active Event's zone list and map show `Arena Nord` with a count for the new area, without reloading. | AC2 || OK: `Arena Nord` shown at once; its count went from 65 to 23 after the smaller drawing, without reloading |
| TC-08 Zone deleted meanwhile | Open Edit Event in two tabs. Delete `Arena Nord` in tab 1. In tab 2, **Edit** it and **Confirm**. | "Zone "Arena Nord" no longer exists." The row and the zone on the map disappear in tab 2. | – || OK: message shown, row and zone on the map disappear |
| TC-09 Ingestion-server sees the change | Run request **8** (`GET /events/active`) in `Events.http`. | The event's `zones` has the new names, areas and capacities. Ingestion's event-db has the same names and corners (table `zones` and `zone_boundaries`; it keeps no capacity), sent as `event.updated`. | AC2 || OK: request 8 and event-db have `Orange Stage` and `Arena Nord` with the same corners |
| TC-10 Redrawn zone deleted meanwhile | Create a zone `Temp` inside the area. Open Edit Event in two tabs. In tab 2 click **Edit** and **Redraw** on `Temp` and move a corner. In tab 1 delete `Temp`. In tab 2 click **Confirm**. | "Zone "Temp" no longer exists." The row and the zone on the map disappear in tab 2, no corner handles are left, and the drawing is not opened again. | – || OK (2026-12-10): message shown, row and zone on the map disappear, no handles, the drawing is not reopened |
| TC-11 Name and area in one Confirm | **Edit** on `Orange Stage`, change the name to `Orange Scene`, click **Redraw**, move a corner inside the area, **Confirm**. | The name is still `Orange Scene` after Redraw. "Zone "Orange Scene" is saved." Both the new name and the new shape are saved; reloading shows both. | AC1 || OK (2026-12-10): the name stayed `Orange Scene` after Redraw; one Confirm saved both; the Api has the new name and corners |
| TC-12 Cancel the drawing | **Edit** on `Orange Scene`, change the capacity to `500`, click **Redraw**, move a corner, click **Redraw** again, **Confirm**. | After the second Redraw the corner handles are gone, the zone has its saved shape and the capacity field still says `500`. After Confirm the capacity is `500` and the shape is unchanged. | AC1 || OK (2026-12-10): handles gone and the saved shape back after the second Redraw, capacity field still `500`; after Confirm the Api has capacity 500 and the same corners as before |

Tested by: Claude Code in Chrome (lokal: docker, ingestion, Api and dashboard in `lokal`, 200 simulated participants) · Date: 2026-12-09 · Commit: `fbc2608` (plus the test-file commits after it)

PR #87 (branch `fix/add-zone-button-placement`) made Redraw part of Edit and saves everything with one Confirm, so TC-04, TC-06 and TC-10 changed and TC-11 and TC-12 are new.

Rerun on 2026-12-10 by Claude Code in Chrome (Api, ingestion and dashboard in `lokal`, main-db on Neon; commit `6eda4c6`): TC-01–TC-12 OK. TC-07 was run afterwards against the simulator's own "Simuleret festival" (`--username organizer`, 200 participants): in Edit Event "The Hood" was renamed "The Hood Nord" and redrawn smaller in one Confirm; Active Event in a second tab showed `The Hood Nord` within the next snapshot and its count went from 32 to 10, without reloading. Deviations from §1: the event was "Roskilde Festival (systemtest ID-34)" from 2026-12-09 to 2026-12-12, created with its zones through the Api and deleted afterwards; in TC-08 and TC-10 the zone was deleted through the Api instead of in a second tab (the same request). Found: in a 960 px wide window, the zones table's actions column is too narrow for Draw on map + Add zone and for Redraw + Confirm + Delete, so the buttons stick out past the card's right edge.

## 3. Traceability

Where each rule is also tested automatically. The page itself has no automatic tests (no bUnit).

| Rule | System test | Integration test (`EditZoneEndpointTests`) | Unit tests |
|---|---|---|---|
| Name, area and capacity are changed, the ID kept (AC1) | TC-01–TC-04, TC-11, TC-12 | `EditZone_NewNameAreaAndCapacity_Returns200WithTheZoneAndGetShowsIt`, `EditZone_WithoutCapacity_RemovesIt` | `EventTests.EditZone_NewNameAreaAndCapacity_ReplacesTheZoneKeepingItsId`, `EventServiceTests.EditZoneAsync_ExistingZone_*`, `FakeEventsApiTests` |
| Stored in main-db in place (history kept by `zone_id`) | TC-01, TC-04 (reload) | – | `EventRecordMappingTests.CopyFrom_ZoneEdited_UpdatesTheSameZoneRecord` |
| A zone keeps its own name | TC-01 | `EditZone_OwnNameInOtherCase_Returns200` | `EventTests.EditZone_SameNameInOtherCase_IsAllowed` |
| Unique names ignoring case (decision 4) | TC-05 | `EditZone_NameOfAnotherZone_Returns400WithNameAndKeepsTheZone` | `EventTests.EditZone_NameOfAnotherZone_*`, `EventServiceTests.EditZoneAsync_NameTaken_*` |
| Inside the event's area (decision 2) | TC-06 | `EditZone_AreaOutsideTheEvent_Returns400WithArea` | `EventTests.EditZone_AreaOutsideTheEvent_*` |
| Capacity at least 1 | – | `EditZone_CapacityZero_Returns400WithCapacity` | `EventContractTests.EditZoneRequestWithCapacityZero_*` |
| The live overview and ingestion get the change (AC2) | TC-07, TC-09 | – | `EventServiceTests.EditZoneAsync_ExistingZone_SavesPublishesAndTellsTheLiveOverview` |
| Unknown zone or event gives 404 | TC-08, TC-10 | `EditZone_UnknownZone_*`, `EditZone_ZoneOfAnotherEvent_*`, `EditZone_UnknownEvent_*` | `EventServiceTests.EditZoneAsync_Unknown*`, `HttpEventsApiTests.EditZoneAsync_404*` |
| `PUT`, not `POST` (decision 1) | – | `EditZone_WithPost_Returns405` | `HttpEventsApiTests.EditZoneAsync_200_SendsPutForTheZoneAndReturnsIt` |
| The request matches the contract | – | – | `EventContractTests.EditZoneRequest_*` |
