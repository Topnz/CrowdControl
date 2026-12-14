# System test: ID-35 and ID-36 Delete an event and delete a zone

A manual test of the whole chain for deleting: the dashboard in a browser, the Api over HTTP,
main-db, the `event.deleted`/`event.updated` messages over RabbitMQ, and ingestion, which stops
accepting positions for a deleted event. It is run by a person against the real system, not by
CI. The automatic tests are listed in the traceability table at the end.

**Delete event** (`Components/DeleteEventButton.razor`) is on Active Event, Edit Event and History;
**Delete** on a zone (`Components/DeleteZoneButton.razor`) is in the zone lists of Active Event and
Edit Event. Both open a dialog (`Components/ConfirmDialog.razor`) with **Cancel** and a red confirm
button; nothing is deleted before it is confirmed.

| | |
|---|---|
| Stories | ID-35 "Som Arrangør, ønsker jeg at kunne slette et event …" (epic ID-7, UC3) and ID-36 "Som Arrangør, ønsker jeg at kunne slette zoner fra mit event …" (epic ID-8, UC4) |
| Acceptance criteria | ID-35 AC1: the organizer can delete an event after confirming. AC2: the event is removed from the list. AC3: ingestion stops receiving positions for the deleted event. ID-36 AC1: the organizer can delete a zone. AC2: the deletion must be confirmed. AC3: after the deletion the zone is gone from the overview. |
| Decisions tested | CLAUDE.md §9.9 (`DELETE /events/{eventId}` → 204/404, cascade incl. history, ended events can be deleted, the dashboard asks) and §9.10 (`DELETE /events/{eventId}/zones/{zoneId}` → 204, sent as `event.updated`, the zone's history deleted, the event's kept) |
| Diagrams | `analyse/ssd/ssd-slet-event.puml`, `analyse/ssd/ssd-slet-zone.puml`, `design/sekvensdiagrammer/event/sd-slet-event.puml`, `design/sekvensdiagrammer/zone/sd-slet-zone.puml`, `design/sekvensdiagrammer/synkronisering/sd-event-aendringer.puml`, `design/kommunikationsprotokol/events/protocol-slet-event.puml` |
| Out of scope | A phone that keeps sending after its event is deleted (open team question, CLAUDE.md §9.13), creating and editing zones (ID-25, ID-34) |

## 1. Setup

1. Docker Desktop is running. Start `Infrastructure (docker compose)`. Use the local main-db, so
   the test events do not end up in the team's Neon database: the Api logs
   `main-db: localhost:5434/maindb` at startup.
2. Start `Ingestion – lokal` (IntelliJ), `Api – lokal` and `Dashboard – lokal` (Rider).
3. Start a simulated festival that is kept, in a terminal you leave open:

   ```bash
   dotnet run --project tools/participant-simulator/src/CrowdControl.Simulator -- --participants 100 --keep
   ```

   Note its name and `eventId`. This is **festival A** (running, five stages as zones).
4. Start a second one in another terminal, with a short duration, and let it end:
   `… -- --participants 20 --duration 1m --send-interval 5s --keep`. This is **festival B**
   (ended after 2 minutes, with history).
5. Open `http://localhost:5111/?feed=real` and sign in. Create **festival C** on Create event
   (any area, starting tomorrow) and add two zones on its Edit event page: `Zone 1` and `Zone 2`.

## 2. Test cases

Fill in the result column with **OK** or **Fejl** plus a note, and the date and tester at the end.
Text in quotes is the exact English text the page shows.

| ID | Steps | Expected result | AC | Result |
|---|---|---|---|---|
| TC-01 The zone dialog | On festival A's Active Event page, click **Delete** on one zone. | A dialog "Delete zone?" with "Delete zone "<name>"? The zone disappears from the live overview straight away. Participants in the area still count in the event area's total." and the buttons **Cancel** and **Delete zone**. | 36 AC2 | OK. "Delete zone?" with "Delete zone "Udsigten"? The zone disappears from the live overview straight away. Participants in the area still count in the event area's total." and **Cancel** / **Delete zone** (red). |
| TC-02 Cancel keeps the zone | Click **Cancel**. Open the dialog again and press Escape. | The dialog closes both times; the zone is still in the list and on the map. Reloading shows it too. | 36 AC2 | OK. Cancel and Escape both closed the dialog; Udsigten stayed in the list and on the map, also after reloading. |
| TC-03 Delete a zone on Active Event | Open the dialog again and click **Delete zone**. | The button says "Deleting…" briefly. The zone disappears from the list and the map at once; the next snapshots no longer have it. "Participants in event area" stays about the same. | 36 AC1, AC3 | OK. "Deleting…" shown; Udsigten gone from the list ("Zones (4)") and the map at once; "Participants in event area" stayed 99. |
| TC-04 Delete a zone on Edit Event | Open festival C's Edit event page and click **Delete** on `Zone 1`, then **Delete zone**. | The row and the zone on the map disappear; `Zone 2` is kept. Reloading shows only `Zone 2`. | 36 AC1, AC3 | OK. Row and map shape gone at once (green "Zone "…" is deleted."); `Zone 2` kept; after reloading only `Zone 2`. |
| TC-05 Ingestion gets the change | In event-db (port 5433), run `select name from zones z join events e on e.id = z.event_id where e.id = '<festival A's eventId>';` | The deleted zone is gone from festival A; the other zones are there (sent as `event.updated`). | 36 AC3 | OK. event-db has Bøgescenerne, Stjernescenen, Teltet and The Hood for festival A; Udsigten is gone. |
| TC-06 The zone's history is deleted | Delete one zone of festival B on its Edit event page. Then in main-db count `zone_history_entries` for that zone ID and `history_entries` for festival B. | The zone has no rows left; the event's own history is still there. | 36 | OK. Teltet (festival B) deleted: its `zone_history_entries` 12 → 0; festival B's `history_entries` stayed 12, the other zones' 48. |
| TC-07 Zone deleted in another tab | Open festival C's Edit event page in two tabs. Delete `Zone 2` in tab 1. In tab 2, delete `Zone 2` too. | Tab 2 also removes the zone without an error (an already deleted zone counts as deleted). | 36 AC1 | OK. Tab 2 removed `Zone 2` with "Zone "Zone 2" is deleted." and no error. |
| TC-08 The event dialog | On festival C's Edit event page, click **Delete event**. | A dialog "Delete event?" with "Delete "<name>"? The event and its zones are removed from the list, and no more positions are received for it. This cannot be undone." and **Cancel** / **Delete event**. Click **Cancel**: nothing is deleted. | 35 AC1 | OK. Dialog text exactly as expected; **Cancel** closed it and `GET /events/{eventId}` still answered 200. |
| TC-09 Delete an upcoming event | Open the dialog again and click **Delete event**. | Home opens; festival C is gone from Active Events in the sidebar. `http://localhost:5111/edit-event/<its eventId>` shows "Event not found". | 35 AC1, AC2 | OK. Home opened; festival C gone from Active Events; `/edit-event/<id>` shows "Event not found". |
| TC-10 Delete a running event | On festival A's Active Event page, click **Delete event** and confirm. | Home opens; festival A is gone from the sidebar. The simulator's status line shows that valid positions no longer get 202 (the "valid 202" count falls behind and its last status is 422). | 35 AC2, AC3 | OK. Home opened; festival A gone from the sidebar; the simulator went from "valid 202: 4878/4885" to "4891/4979 (last other answer: 422)". |
| TC-11 Ingestion forgets it | Open `http://localhost:8080/events/<festival A's eventId>` (ingestion's `GET /events/{eventId}`). In event-db, `select count(*) from events where id = '<eventId>';`. | 404, and the count is 0 (`event.deleted`). | 35 AC3 | OK. Ingestion answered 404 ("does not exist or has ended"); `count(*)` in event-db is 0. |
| TC-12 Delete an ended event from History | Open festival B under Past Events, click **Delete event** and confirm. | Home opens; festival B is gone from Past Events. In main-db its `history_entries` and `zone_history_entries` are gone too (cascade). | 35 AC1, AC2 | OK. Home opened; festival B gone from Past Events; in main-db the event, its 12 `history_entries` and its 48 `zone_history_entries` are gone. |
| TC-13 Deleted in another tab | Create another event, open its Active Event page in two tabs, delete it in tab 1, then delete it in tab 2. | Tab 2 opens Home without an error (an already deleted event counts as deleted). | 35 AC1 | OK. Tab 2 opened Home without an error. |
| TC-14 The system cannot be reached | Create another event, open Edit event, stop the Api, click **Delete event** and confirm. | The dialog stays open with "The event could not be deleted. Is the Api running?"; nothing is deleted when the Api runs again. (The wording is on the list of texts to fix, CLAUDE.md §10.) | 35 | OK. With the Api stopped the dialog stayed open with "The event could not be deleted. Is the Api running?"; after restarting the Api the event was still in main-db. |
| TC-15 Fake data | Open `http://localhost:5111/?feed=fake`, sign in, delete a zone and an ended event. | Both disappear as in TC-03 and TC-12; reloading brings the fake data back. | 35, 36 | OK. Zone Bøgescenerne (Smukfest 2026 (fake), 5 → 4 zones) and Friday Bar Week 42 deleted; reloading brought both back. |
| TC-16 Stop the simulators | Press Ctrl+C in both terminals. | They stop; the deleted festivals are not created again. | – | OK. Festival A's simulator stopped (process ended instead of Ctrl+C); B's had stopped by itself at its end. Nothing was created again. |

**Run 2026-12-14** against a fresh local main-db (`localhost:5434/systest`). Festival C and the events for TC-13 and TC-14 were created with `POST /events` and `POST /events/{eventId}/zones` (as in `Events.http`) instead of drawing them. Festival B was run with `--send-interval 5s`: 5 of 233 valid positions got 429 (the 80 % rule leaves 1 s for timing jitter), so the simulator ended with exit 3; that does not affect these tests.

Tested by: iMannys, run with Claude in Chrome · Date: 2026-12-14 · Commit: `9197fda`

## 3. Traceability

Where each rule is also tested automatically. The pages themselves have no automatic tests (no bUnit).

| Rule | System test | Integration tests (`DeleteEventEndpointTests`, `DeleteZoneEndpointTests`) | Unit tests |
|---|---|---|---|
| Delete an event → 204, gone from the lists (35 AC1, AC2) | TC-09, TC-10, TC-12 | `DeleteEvent_ExistingEvent_Returns204WithoutBodyAndTheEventIsGone`, `DeleteEvent_ExistingEvent_IsGoneFromBothListsAndTheOtherEventIsKept` | `EventServiceTests.DeleteAsync_ExistingEvent_DeletesItAndPublishesDeleted`, `…_EndedEvent_IsDeleted`, `HttpEventsApiTests.DeleteEventAsync_204_SendsDelete`, `FakeEventsApiTests.DeleteEventAsync_EndedEvent_IsGoneAfterwards` |
| Cascade incl. history | TC-12 | – | `InMemoryEventRepositoryTests.DeleteAsync_EventWithHistory_DeletesTheEventAndItsHistoryOnly` |
| Ingestion forgets the event (35 AC3) | TC-10, TC-11 | – | `ApplyEventChangeServiceTest.eventDeleted_knownEvent_isRemoved`, `EventChangeListenerTest.onMessage_eventDeleted_removesTheEvent`, `JdbcActiveEventRepositoryTest.delete_removesTheEventWithItsCornersAndZones` |
| The live overview forgets the event | TC-10 | – | `LiveEventMonitorTests.EventDeleted_GivesNoSnapshot`, `EventServiceTests.DeleteAsync_ExistingEvent_TellsTheLiveOverview` |
| Unknown or already deleted event | TC-13 | `DeleteEvent_Twice_SecondTimeReturns404`, `DeleteEvent_UnknownEvent_Returns404ProblemDetails`, `DeleteEvent_IdThatIsNotAGuid_Returns404` | `EventServiceTests.DeleteAsync_UnknownId_*`, `…_DeletedTwice_*`, `HttpEventsApiTests.DeleteEventAsync_404_ThrowsEventNotFound` |
| The Api cannot be reached | TC-14 | – | `HttpEventsApiTests.DeleteEventAsync_500_ThrowsHttpRequestException` |
| Delete a zone → 204, only that zone (36 AC1, AC3) | TC-03, TC-04 | `DeleteZone_ExistingZone_Returns204WithoutBodyAndOnlyThatZoneIsGone`, `DeleteZone_ExistingZone_IsGoneFromBothLists`, `DeleteZone_ThenEditTheEvent_KeepsTheRemainingZone`, `DeleteZone_ThenCreateAZoneWithTheSameName_Returns201` | `EventServiceTests.DeleteZoneAsync_ExistingZone_RemovesItSavesAndPublishesUpdatedWithoutIt`, `…_ZoneOfAnEndedEvent_IsDeleted`, `HttpEventsApiTests.DeleteZoneAsync_204_SendsDeleteForTheZone`, `FakeEventsApiTests.DeleteZoneAsync_RemovesOnlyThatZone` |
| Ingestion gets the zone change (36 AC3) | TC-05 | – | `EventServiceTests.DeleteZoneAsync_ExistingZone_RemovesItSavesAndPublishesUpdatedWithoutIt`, `ApplyEventChangeServiceTest` |
| Unknown or already deleted zone | TC-07 | `DeleteZone_Twice_SecondTimeReturns404ZoneNotFound`, `DeleteZone_UnknownZone_Returns404ZoneNotFound`, `DeleteZone_ZoneOfAnotherEvent_Returns404AndKeepsTheZone`, `DeleteZone_UnknownEvent_Returns404EventNotFound`, `DeleteZone_ZoneIdThatIsNotAGuid_Returns404` | `EventServiceTests.DeleteZoneAsync_Unknown*`, `…_ZoneOfAnotherEvent_ThrowsZoneNotFound`, `HttpEventsApiTests.DeleteZoneAsync_404*`, `FakeEventsApiTests.DeleteZoneAsync_*` |
| Confirmation first (35 AC1, 36 AC2) | TC-01, TC-02, TC-08 | – | – (page only) |
