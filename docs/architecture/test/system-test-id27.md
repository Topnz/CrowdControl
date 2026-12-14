# System test: ID-27 Zone capacity

A manual test of the whole chain for zone capacities: the capacity set in the dashboard, saved by
the Api, sent in every heatmap snapshot, and shown by the dashboard as colours on Active Event
and as circles in the sidebar. It is run by a person against the real system, not by CI. The
automatic tests are listed in the traceability table at the end.

The capacity is set on the Edit event page (`/edit-event/{eventId}`, "Max capacity (optional)",
with "Notify at 90 %" next to it). From then on, every snapshot carries each zone's capacity and
count. The dashboard decides the level (`ZoneStatus.LevelFor`): below 90 % **Ok**, from 90 % up
to and including the capacity **Warning** (amber), above the capacity **Over** (red), and no
level for a zone without a capacity. The sidebar shows, next to each running event, an amber
circle with the number of nearly full zones and a red one with the number over capacity, on
every page (`CapacityBadgeService`, `NavMenu.razor`).

| | |
|---|---|
| Story | ID-27 "Som Arrangør, ønsker jeg at kunne sætte en maks. begrænsning på antallet af deltagere i en zone …" (epic ID-8, UC4) |
| Acceptance criteria | AC1: a zone can have a capacity. AC2: when the number of participants exceeds the capacity, the zone is clearly marked. AC3: when the number reaches 90 % of the capacity, the organizer gets a notification in the dashboard. |
| Decisions tested | §9.3 in `CLAUDE.md`: 6 (optional `capacity`); §9.11 (counts are current participants); §9.13 "Where the 90 % rule lives" (still open: the rule is in the dashboard) |
| Diagrams | `analyse/ssd/ssd-zonekapacitet.puml`, `design/sekvensdiagrammer/zone/sd-zonekapacitet.puml` (ID-206, ID-203); setting the capacity: `ssd-opret-zone`, `ssd-rediger-zone` |
| Out of scope | Drawing and editing the zone itself (ID-25, ID-34), history (ID-37/38) |

## 1. Setup

1. Start `Infrastructure (docker compose)`, `Ingestion – lokal`, `Api – lokal` and
   `Dashboard – lokal` (preferably against the local main-db, not Neon).
2. Start the participant simulator with its own festival and 200 participants, in your own
   terminal (it asks for the organizer's password, or reads `CROWDCONTROL_PASSWORD`):
   `dotnet run --project tools/participant-simulator/src/CrowdControl.Simulator -- --duration 15m --bad-share 0`.
   It creates "Simuleret festival …" with five stages whose capacities are a share of the
   participants (`Simulation/Festival.cs`); with 200 participants:

   | Zone | Capacity | Expected level |
   |---|---|---|
   | Bøgescenerne | 34 | about 90 % (amber; may move between Ok, Warning and Over as people walk) |
   | Teltet | 24 | Over (red) |
   | Stjernescenen | 60 | Ok |
   | The Hood | 44 | Ok |
   | Udsigten | none | no level |

3. Sign in on `http://localhost:5111/?feed=real` and wait for the festival to appear under
   "Active Events" in the sidebar.

## 2. Test cases

Fill in the result column with **OK** or **Fejl** plus a note, and the date and tester at the end.
Text in quotes is the exact English text the page shows. Counts move as the simulated people
walk, so read the count and capacity on the page together and check the level against them.

| ID | Steps | Expected result | AC | Result |
|---|---|---|---|---|
| TC-01 Capacities are saved | Open Edit Event for the festival. | The zones table shows each zone's max capacity as in the table in §1 (`–` for Udsigten) and "Notify at" 90 % rounded up, e.g. `31 participants` for 34 and `22 participants` for 24. | AC1 || OK: 34/24/60/44/– with notify at `31`, `22`, `54`, `40 participants` and `–` |
| TC-02 Over capacity is marked | Open Active Event for the festival and look at Teltet. | The zone is red in the list and on the map, with "Over capacity" and "N / 24 participants (P %)", where N > 24 and P = N/24 rounded. | AC2 || OK: red, "Over capacity", "31 / 24 participants (129 %)"; the map label is red too |
| TC-03 Red circle in the sidebar | Look at the festival in the sidebar; hover the red circle. | A red circle with the number of zones over capacity (at least 1); its tooltip says e.g. "1 zone over capacity". It matches the number of red zones on Active Event. | AC2 || OK: red circle `1`, tooltip "1 zone over capacity" |
| TC-04 Nearly full is notified | On Edit Event, set Stjernescenen's capacity to the count Active Event shows for it divided by 0.95, rounded (e.g. `32` for a count of 30), and **Confirm**. Back on Active Event, look at Stjernescenen. | Within a few seconds, without reloading: the zone is amber in the list and on the map with its percentage (90–100 %), and the sidebar has an amber circle whose tooltip says "N zone(s) at 90 % of capacity or more". | AC3 || OK: capacity `30` for a count of 28; within one snapshot amber with "90 %" and "27 / 30 participants" (exactly 90 %), amber circle "1 zone at 90 % of capacity or more"; at 87 % the colour and circle went away again |
| TC-05 Below 90 % | Look at The Hood (or set its capacity to twice its count). | No colour; the list shows its percentage and "N / 44 participants"; it is not in either circle. | AC2, AC3 || OK: The Hood "70 %", "31 / 44 participants", no colour; Stjernescenen at 60 the same ("47 %") |
| TC-06 No capacity | Look at Udsigten. | No colour, no percentage; "N participants"; it is not in either circle, however many people are there. | AC1 || OK: Udsigten "22 participants", no percentage, no colour |
| TC-07 Circles on every page | Open Home, then Settings, then another event, while the simulator runs. | The festival's circles stay in the sidebar and keep changing with the counts on every page, without reloading. | AC3 || OK: on Home and Settings the circles changed between red only and amber + red without reloading |
| TC-08 Removing the capacity | On Edit Event, empty Teltet's capacity and **Confirm**. | On Active Event Teltet loses its red colour and shows "N participants"; the red circle goes down by one (and disappears at 0). | AC1 || OK: Teltet "26 participants" without colour; the red circle disappeared |
| TC-09 After the event | Stop the simulator (Ctrl+C); it deletes the festival. | The festival and its circles disappear from the sidebar. | – || OK for the circles (gone at once). The festival itself stayed in the sidebar until the page was reloaded: the event list does not follow deletions made elsewhere (not ID-27) |

Tested by: Claude Code in Chrome (lokal: docker, ingestion, Api and dashboard in `lokal`, 200 simulated participants; the user signed in) · Date: 2026-12-09 · Commit: `0901982` (code unchanged since; the test file after it)

## 3. Traceability

Where each rule is also tested automatically. The pages themselves have no automatic tests (no bUnit).

| Rule | System test | Integration / contract tests | Unit tests |
|---|---|---|---|
| A zone can have a capacity, at least 1, or none (AC1) | TC-01, TC-06, TC-08 | `ZoneEndpointTests.CreateZone_WithCapacity_ReturnsAndKeepsTheCapacity`, `CreateZone_WithoutCapacity_SendsCapacityNull`, `EditZoneEndpointTests.EditZone_WithoutCapacity_RemovesIt`, `EditZone_CapacityZero_Returns400WithCapacity`, `EventContractTests.EditZoneRequestWithCapacityZero_IsRejectedByContract` | `ZoneTests.Constructor_CapacityBelowOne_Throws`, `Constructor_NoCapacity_GivesNull` |
| The capacity is in every snapshot | TC-02–TC-05 | `HeatmapSnapshotContractTests` | `GridAggregatorTests.GetSnapshot_ZoneWithCapacity_GivesItsCapacityAndCount`, `GetSnapshot_ZoneWithoutCapacity_GivesNullCapacity`, `LiveEventMonitorTests` |
| Over the capacity is red (AC2) | TC-02, TC-03 | – | `ZoneStatusTests.Level_FollowsTheShareOfTheCapacity`, `CapacityBadgesTests.From_CountsEachZoneInOneCircleAtMost` |
| From 90 % up to the capacity is amber (AC3) | TC-04, TC-07 | – | `ZoneStatusTests.Level_FollowsTheShareOfTheCapacity` (450/500, 500/500, 1/1, 7/7), `NotifyAt_IsTheFirstCountAtWarning` |
| No level without a count or a capacity | TC-06 | – | `ZoneStatusTests.LevelFor_WithoutCountOrCapacity_IsNone`, `ZoneWithoutCapacity_HasACountButNoLevelOrPercent` |
| Circles per event, updated only when they change | TC-03, TC-07, TC-09 | – | `CapacityBadgesTests.Update_IsTrueOnlyWhenTheCountsChange`, `Update_KeepsEachEventsCountsApart`, `For_IsZeroBeforeTheEventsFirstSnapshot` |
