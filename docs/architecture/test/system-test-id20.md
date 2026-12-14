# System test: ID-20 Participant counts in the event's zones

A manual test of the whole chain behind the live overview: simulated phones through ingestion and
RabbitMQ to processing-server, the snapshot over SignalR, and Active Event in a browser. It is run
by a person against the real system, not by CI. The automatic tests behind it are listed in the
traceability table at the end.

| | |
|---|---|
| Story | ID-20 "Som Arrangør, ønsker jeg at kunne se antal af deltagere i givne zoner, så det visuelle overblik, ikke bliver forurenet af irrelevante data." (epic ID-6, UC2/UC5) |
| Acceptance criteria | AC1: only data for the chosen zones is shown. AC2: only zones that belong to the event are sent to the overview. |
| Also tested | The map's labels: each zone's name with its count below it, "Event area N", and the "Map labels" switch (remembered in the browser). The heatmap dots are gone since PR #65. |
| Diagrams | `analyse/ssd/ssd-overvaag-zoner.puml`, `design/sekvensdiagrammer/overvaag/sd-overvaag-zoner.puml`, `design/sekvensdiagrammer/overvaag/sd-live-snapshot.puml`, `design/c4/c4-processing-aggregering.asta`, `design/c4/c4-dashboard-overvaag-zoner.asta` |
| Out of scope | A zone created during the event (ID-26, `sd-ny-zone-live`), capacity and its badges (ID-27), history (ID-37/38) |

## 1. Setup

1. Docker Desktop is running. Start `Infrastructure (docker compose)`. Preferably use the local
   main-db, so the simulated festivals do not end up in the team's Neon database: the Api logs
   `main-db: localhost:5434/maindb` at startup (`docs/development.md`, "Hosted main-db (Neon)").
2. Start `Ingestion – lokal` (IntelliJ), `Api – lokal` and `Dashboard – lokal` (Rider).
3. Run the simulator from the repository root, and keep it running:

   ```bash
   dotnet run --project tools/participant-simulator/src/CrowdControl.Simulator -- --participants 200
   ```

   It creates "Simuleret festival <time>" (an area with five stages as zones) and lets 200 phones
   send positions. Note the event's name from its first lines. This is **festival A**.
4. Open `http://localhost:5111/` (no `?feed=`, so the dashboard uses the real Api) and open
   festival A under Active Events.

## 2. Test cases

Fill in the result column with **OK** or **Fejl** plus a note, and the date and tester at the end.
Text in quotes is the exact English text the dashboard shows.

| ID | Steps | Expected result | AC | Result |
|---|---|---|---|---|
| TC-01 Counts for the event | Wait up to 10 s on festival A's page. | The status says "Live – updated N s ago" with N at most about 3. "Participants in event area" says **200**. Each of the five zones in the list has a count; together they are at most 200 plus participants standing where zones overlap. | AC1 | OK. "Live – updated 0 s ago", 200 participants; five zones with counts (sum 139). |
| TC-02 Labels on the map | Look at the map. | Every zone has a label with its name on the first line and its count on the second, e.g. "Stjernescenen" over "38/500" (with capacity) or "38" (without). The zones are coloured by level. Above the area's northernmost corner: "Event area 200". No dots or grid cells are drawn. | AC1 | OK. Two-line labels such as "Bøgescenerne" over "32/34" and "Udsigten" over "24"; Bøgescenerne amber at 94 %, Teltet red over capacity; "Event area 200"; no dots or cells. |
| TC-03 Counts follow the crowd | Wait a minute and watch the zone counts. | The zone counts and labels change without a reload as the simulated participants move. "Event area" stays at 200. | AC1 | OK. Labels changed within a minute; the area stayed at 200 in every sample. |
| TC-04 A second event on top of the first | In a second terminal, start another simulator with `--participants 50` (**festival B**, the same area and the same zone names). Open festival B in a second browser tab. | Festival A's tab keeps showing 200 in "Participants in event area" and "Event area 200"; festival B's tab shows 50 and "Event area 50". Each zone list shows only its own event's five zones, with counts from its own participants, although B's participants stand in A's zones. | AC1, AC2 | OK. A: 200 and "Event area 200"; B: 50 and "Event area 50"; each lists its own five zones, B's counts add up to at most 50. |
| TC-05 Snapshots from other events are ignored | In the browser's DevTools (Network › WS) on festival A's tab, watch the `HeatmapUpdated` messages for a while. | Messages arrive for both festivals (one per running event). A's page only changes on messages with A's `eventName`; each message's `zones` lists only that event's own zones. | AC2 | OK. Read from the hub with a separate SignalR client instead of DevTools: 20 messages in 12 s from all five running events, each with only its own zones; A's page stayed at 200. |
| TC-06 Hide the labels | On festival A's tab, click the "Map labels" switch. | All zone labels and "Event area 200" disappear. The zones keep their colours and can still be clicked (the map zooms to the zone). The zone list and the status line are unchanged. | – | OK. Zone labels and "Event area" hidden (`cc-map--labels-hidden`), zones keep their colours, clicking a zone zooms in (16 → 17), list and status unchanged. |
| TC-07 The choice is remembered | Reload the page (F5), then open festival B. | The switch is still off and no labels are shown, on both events. Switch it on again: the labels come back in the middle of their zones, with the latest counts. | – | OK. After a reload the switch is off on A and on B; switched on, the labels come back centred (at most 1 px off) with current counts. |
| TC-08 Toggle quickly | Click the switch on and off several times quickly. | The labels are always centred in their zones (not shifted towards the lower right corner). | – | OK. Eight quick clicks; the labels are centred (at most 1 px off). |
| TC-09 A wave of participants | Stop festival B's simulator. Start one more with `--event <festival A's eventId> --participants 600` and stop it again after about a minute. | "Participants in event area" goes from 200 to 800 within a few seconds of the wave starting, and back to 200 about 30 s after it stops (the live window, `LiveEventMonitor.MinimumWindow`). It never shows more than the phones that are sending. | AC1 | OK. 200 → 800 within 14 s of starting the simulator (including its start-up), never above 800, back to 200 34 s after it stopped. |
| TC-10 Not running | Stop all simulators with Ctrl+C. They delete their festivals. | No more snapshots arrive for the deleted festivals: "updated N s ago" on their tabs keeps growing, and after the next navigation they are gone from Active Events. No counts from them appear on any other event's page. | AC2 | OK. The simulators deleted their festivals; A's tab went from "updated 16 s ago" to "updated 22 s ago", both festivals were gone from Active Events after navigating, and Roskilde Festival's page showed 0. |

Tested by: automated run in headless Firefox (WebDriver), on request · Date: 2026-12-07 · Commit: `a567ed3` (docs/review; the code is `main` at `80d5a9b`). Docker in `lokal`, Api logged `main-db: localhost:5434/maindb`, ingestion and dashboard in `lokal`.

### Earlier run

On 2026-12-04 the count in the event area was checked against the Api in `lokal` with the
simulator (before this document was written): 200 simulated phones gave exactly 200; 1000 phones
plus a wave of 600 on the same event gave 1000 → 1600 → 1000, never more than the phones, and it
dropped about 30 s after the wave stopped. That run covered TC-01 and TC-09; all ten cases were
run on 2026-12-07 (results above).

## 3. Traceability

Where each rule is also tested automatically (`processing-server/tests/`, `dashboard/tests/`).
TC-02 and TC-06–TC-08 test the map in the browser (`map.js`), which has no automatic tests.

| Rule | System test | Unit tests |
|---|---|---|
| One snapshot per running event, with its own positions | TC-04, TC-05 | `LiveEventMonitorTests.TakeSnapshots_OneSnapshotPerRunningEvent_WithItsOwnPositions` |
| A snapshot has only its own event's zones (AC2) | TC-04, TC-05 | `LiveEventMonitorTests.TakeSnapshots_TwoRunningEvents_EachSnapshotHasOnlyItsOwnZones` |
| A participant counts only in their own event, also inside another event's zone (AC1) | TC-04 | `LiveEventMonitorTests.TakeSnapshots_ParticipantInsideAnotherEventsZone_CountsOnlyInTheirOwnEvent` |
| The page ignores other events' snapshots | TC-05 | `ZoneStatusTests.IsFor_ComparesTheEventNameIgnoringCase` |
| The page lists only the event's own zones, found by name (AC1) | TC-01, TC-04 | `ZoneStatusTests.For_SnapshotWithAZoneTheEventDoesNotHave_ListsOnlyTheEventsZones`, `ZoneStatusTests.For_FindsTheCountByNameIgnoringCase` |
| A participant counts once, at their latest position | TC-01, TC-03 | `LiveEventMonitorTests.TakeSnapshots_ParticipantWithSeveralPositions_CountsOnceWhereTheyAreNow`, `TakeSnapshots_CalledAgain_DoesNotAddUp` |
| Participants drop out after the window | TC-09 | `LiveEventMonitorTests.TakeSnapshots_PositionOlderThanTheWindow_IsNoLongerCounted`, `WindowFor_LongSendInterval_IsTwoIntervals` |
| Ended and deleted events give no snapshot | TC-10 | `LiveEventMonitorTests.TakeSnapshots_EndedEvent_GivesNoSnapshotAndLaterPositionsAreIgnored`, `EventDeleted_GivesNoSnapshot` |
| "Event area N" is the sum of the cells | TC-01, TC-02 | `EventAreaCountTests` |
| A zone's label: name, then "count/capacity" or "count", and its level | TC-02 | `ZoneLabelTests` |
