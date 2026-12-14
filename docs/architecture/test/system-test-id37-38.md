# System test: ID-37 and ID-38 History

A manual test of the whole chain behind History: simulated phones through ingestion and RabbitMQ
to processing-server, the counts stored once per send interval in main-db, and the History page
in a browser. It is run by a person against the real system, not by CI. The automatic tests are
listed in the traceability table at the end.

History is the page `Pages/PastEvent.razor` (`/history/{eventId}`), opened from **Past Events** in
the sidebar. It shows the moment chosen with **Day**, **Hour** and **Time**: the participants in
each zone and the whole event at that moment ("Now"), and the day's highest count ("Peak", "Peak
at"), in a list and as labels on the map. When a day is chosen, the page opens the hour of that
day's peak.

| | |
|---|---|
| Stories | ID-37 "Som Arrangør, ønsker jeg at kunne se antal deltagere i et event og dets zoner på et valgt tidspunkt …" and ID-38 "Som Arrangør, ønsker jeg at kunne tilgå en historik over allerede afholdte events …" (epic ID-10, UC6) |
| Acceptance criteria | ID-37 AC1: the counts for the event and each zone are stored once per send interval while the event runs. AC2: the organizer can choose an event and a moment by day, hour and time in the hour. AC3: the counts for the whole event and each zone at that moment are shown on the map and in a list. AC4: the day's highest count for the event and each zone is shown. ID-38 AC1: the dashboard lists ended events. AC2: an ended event can be opened. AC3: the page shows its name, time span and area on a map. |
| Decisions tested | `decisions.md` §9.19 (counts stored with the live rule once per send interval, also 0; nothing stored within one window after the Api started; Day/Hour/Time instead of playback; Peak for the chosen day) and CLAUDE.md §1.4 (counts, never positions or session IDs) |
| Diagrams | `analyse/ssd/ssd-se-historik.puml`, `design/sekvensdiagrammer/historik/sd-se-historik-dashboard.puml`, `design/sekvensdiagrammer/historik/sd-se-historik-processing.puml`, `design/sekvensdiagrammer/historik/sd-gem-historik.puml`, `design/kommunikationsprotokol/historik/protocol-aabn-afsluttet-event.puml`, `design/kommunikationsprotokol/historik/protocol-dagens-hoejeste-antal.puml`, `design/kommunikationsprotokol/historik/protocol-tidspunkter-i-en-time.puml`, `design/c4/c4-processing-historik.asta` |
| Out of scope | Deleting an event from History (ID-35, `system-test-id35-36.md`), deleting history after 24 months (ID-39), the live overview (ID-17, ID-20) |

## 1. Setup

1. Docker Desktop is running. Start `Infrastructure (docker compose)`. Use the local main-db, so
   the simulated festival does not end up in the team's Neon database: the Api logs
   `main-db: localhost:5434/maindb` at startup (README, "Hosted main-db (Neon)").
2. Start `Ingestion – lokal` (IntelliJ), `Api – lokal` and `Dashboard – lokal` (Rider).
3. Run the simulator from the repository root with a short festival that is kept afterwards:

   ```bash
   dotnet run --project tools/participant-simulator/src/CrowdControl.Simulator -- --participants 200 --duration 5m --send-interval 10s --keep
   ```

   The festival starts now and ends after 6 minutes (the duration plus one minute). Note its name
   and `eventId` from the first lines. This is **festival A**. Leave the Api running the whole
   time: history is only stored while the Api runs.
4. Open `http://localhost:5111/?feed=real` and sign in.

## 2. Test cases

Fill in the result column with **OK** or **Fejl** plus a note, and the date and tester at the end.
Text in quotes is the exact English text the page shows.

| ID | Steps | Expected result | AC | Result |
|---|---|---|---|---|
| TC-01 History while it runs | About 2 minutes after the start, open `http://localhost:5111/history/<eventId of festival A>`. | The subtitle ends with "· still running, history so far". **Day** has today, **Hour** the current hour, **Time** moments 10 s apart (`HH:mm:ss`), not the first 30 s after the Api started. | 37 AC1, AC2 | |
| TC-02 Listed under Past Events | Wait until festival A has ended (6 minutes). Look at the sidebar. | Festival A has moved from Active Events to **Past Events**, at the top (most recently ended first). | 38 AC1 | |
| TC-03 Open an ended event | Click festival A under Past Events. | "Fetching data…" briefly, then the page with festival A's name, its start and end ("d MMM yyyy, HH:mm – …") without "still running", the area and the five zones on the map. | 38 AC2, AC3 | |
| TC-04 The peak's hour is chosen | Look at Day, Hour and Time. | Day is the event's first day; Hour is the hour that holds the day's peak; Time is the moment of the event's peak. The map's badge shows that moment. | 37 AC2 | |
| TC-05 Counts at the moment | Look at the list "Zones at HH:mm:ss" and the map. | Each zone has a row with **Now**, **Peak** and **Peak at**; the last row is the event with its total (at most 200). The map labels show the same "Now" counts per zone. | 37 AC3, AC4 | |
| TC-06 Another moment | Choose an earlier **Time**. | The badge, the list's title, "Now" and the map labels change to that moment; "Peak" and "Peak at" stay the same (they are the day's). | 37 AC2, AC3, AC4 | |
| TC-07 Once per send interval | Scroll through **Time**. | The moments are 10 s apart from the event's start (start + k × 10 s), with no gaps while the Api ran and no moment twice. | 37 AC1 | |
| TC-08 Stored as counts only | In main-db, run `select * from history_entries where event_id = '<eventId>' order by timestamp limit 5;` and `select * from zone_history_entries limit 5;`. | Rows hold a time stamp and `participant_count` per event and zone, no coordinates and no session IDs. The moment after the festival ended has no row. | 37 AC1 | |
| TC-09 Peak over capacity | On Edit Event (`/edit-event/<eventId>`) set one zone's max capacity below its peak from TC-05. Open History again. | That zone's row is red; the note says "Peak is the highest count on the chosen day. Zones whose peak went over their capacity are marked in red." | 37 AC4 | |
| TC-10 An hour without data | If the event spans two hours, choose the hour with no moments recorded (or a seeded event's hour outside its run). | "Nothing was recorded in this hour." Time is disabled; the list says the same. | 37 AC2 | |
| TC-11 Unknown event | Open `http://localhost:5111/history/3f2a9c1e-5b7d-4e8a-9c21-7d4e5f6a8b90`. | The page "Event not found": "The event may have been deleted, or the link is wrong." | 38 AC2 | |
| TC-12 Upcoming event | Create an event that starts tomorrow (Create event) and open `/history/<its eventId>`. | "Nothing has been recorded yet: the event has not started." Day, Hour and Time are disabled. | 37 AC2 | |
| TC-13 History cannot be loaded | With History open, stop the Api, then choose another **Day** or **Hour**. | "The history could not be loaded. Please try again later." The page does not crash. Start the Api again. | – | |
| TC-14 Fake data | Open `http://localhost:5111/?feed=fake`, sign in and open an event under Past Events. | Day, Hour and Time are filled from fake history; Now, Peak and Peak at are shown as in TC-04–TC-06. | 37 AC2–AC4 | |

Tested by: · Date: · Commit:

## 3. Traceability

Where each rule is also tested automatically. The page itself has no automatic tests (no bUnit).

| Rule | System test | Integration test (`HistoryEndpointTests`) | Unit tests |
|---|---|---|---|
| Stored once per send interval, at the event's start + k × interval, also 0 (37 AC1) | TC-01, TC-07 | – | `RecordHistoryServiceTests.RecordAsync_EverySecondForTwoMinutes_StoresOncePerSendInterval`, `…_RunningEvent_StoresTheCountsAtTheMomentNotAtTheTick`, `…_NoParticipants_StoresZeroForTheEventAndEveryZone`, `…SlotAt_IsTheStartPlusAWholeNumberOfIntervals` |
| Nothing stored within one window after the Api started; nothing twice | TC-01, TC-07 | – | `RecordHistoryServiceTests.RecordAsync_WithinOneWindowOfTheFirstTick_StoresNothing`, `…_SameMomentTwice_StoresItOnce`, `…_MomentStoredBeforeARestart_IsNotStoredAgain` |
| Only while the event runs | TC-08, TC-12 | – | `RecordHistoryServiceTests.RecordAsync_UpcomingOrEndedEvent_StoresNothing` |
| Counts, not positions (CLAUDE.md §1.4) | TC-08 | – | `MainDbModelTests` |
| The moments of a range and their zones (37 AC2, AC3) | TC-04–TC-06 | `GetHistory_StoredMoments_Returns200MatchingTheContract`, `GetHistory_NothingStored_Returns200WithNoEntries` | `HistoryServiceTests.GetHistoryAsync_*`, `HistorySummaryTests`, `HttpHistoryApiTests` |
| Days and hours in the browser's time zone | TC-01, TC-04, TC-10 | – | `HistoryCalendarTests` |
| The day's peak (37 AC4) | TC-05, TC-06, TC-09 | `GetPeaks_StoredMoments_Returns200MatchingTheContract`, `GetPeaks_NothingStored_SendsEventAsNull` | `HistoryServiceTests.GetPeaksAsync_*`, `HistorySummaryTests` |
| Ended events listed, most recently ended first (38 AC1) | TC-02 | – | `EventListsTests.Split_PutsEndedEventsInPastWithTheMostRecentlyEndedFirst`, `EventListServiceTests` |
| Unknown event, bad range, no token | TC-11 | `UnknownEvent_Returns404EventNotFound`, `MissingFromOrTo_Returns400KeyedByIt`, `ToNotAfterFrom_Returns400KeyedByTo`, `FromNotADate_Returns400KeyedByFrom`, `WithoutToken_Returns401` | `HistoryServiceTests.UnknownEvent_ThrowsEventNotFoundException` |
| The responses match the contract | – | – | `HistoryContractTests` (dashboard) |
| Fake data | TC-14 | – | `FakeHistoryApiTests` |
