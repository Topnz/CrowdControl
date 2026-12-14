# System test: the mobile app (ID-14, ID-15, ID-16, ID-18, ID-21, ID-22, ID-29)

A manual test of the participant's side: the mobile app (`mobile-app/index.html`, `app.js`) served
by ingestion, its `GET /events/{eventId}` and `POST /positions`, and the counts that reach the
dashboard. It is run by a person against the real system, not by CI. The app has no automatic
tests (no JavaScript test tool in the repository); the server side it relies on is listed in the
traceability table at the end.

The app is opened with the event's ID in the link: `/?event=<eventId>`. After consent it fetches
the event's send interval and end time, then sends the position at once and again at every
interval until the participant presses **Stop deling** or the event ends. The status under the
buttons is "Starter deling …", "Deler position" or "Deler ikke"; the line below it says why.

| | |
|---|---|
| Stories | ID-14 active consent, ID-15 information before consent, ID-18 stop sharing (epic ID-5); ID-21 sharing stops at the event's end, ID-22 showing whether the position is shared (epic ID-5); ID-16 pseudonymous sharing, ID-29 the send interval (epic ID-6). UC1, UC2. |
| Acceptance criteria | ID-14: a consent button; Geolocation is not called and nothing is sent before it is pressed. ID-15: the page says what is collected, what for and for how long, above the button. ID-16: only coordinates, accuracy, time, the event's ID and a random session ID are sent. ID-18: stop ends sharing at once and deletes the session ID; nothing is sent until consent is given again. ID-21: the app knows the end time and stops by itself. ID-22: the status shows "Starter deling …", "Deler position" or "Deler ikke" and changes when sharing starts, stops or fails. ID-29: the app fetches the event's interval and sends at it. |
| Decisions tested | CLAUDE.md §9.6 (interval from ingestion's `GET /events/{eventId}`; 404 unknown or ended), §9.7 (end time checked before each send and by a timer), §7 (no frameworks, text in Danish) |
| Diagrams | `analyse/ssd/ssd-send-position.puml`, `design/kommunikationsprotokol/positioner/protocol-send-position.puml`, `design/kommunikationsprotokol/positioner/protocol-send-position-fejl.puml`, `design/c4/c4-ingestion-modtag-position.asta` |
| Out of scope | Rate limiting (ID-28), accuracy over 50 m (ID-40) and positions outside the area or time (ID-41) on the server; the open questions about a phone outside the area or after its event is deleted (CLAUDE.md §9.13) |

## 1. Setup

1. Docker Desktop is running. Start `Infrastructure (docker compose)`, `Ingestion – lokal`
   (IntelliJ, via Maven so the app is served), `Api – lokal` and `Dashboard – lokal` (Rider).
2. Create **event A** with request **1** in `processing-server/src/CrowdControl.Api/Events.http`,
   changed so it is running now: `startTime` one hour ago, `endTime` in two hours,
   `sendIntervalSeconds` `15`. Its area is a rectangle around **55.6175, 12.0775**. Add a zone
   `Midten` covering the middle of the area on its Edit event page.
3. Create **event B** the same way but with `endTime` **4 minutes from now** and
   `sendIntervalSeconds` `10` (for TC-10).
4. Use Chrome or Edge on this machine (Geolocation works on `localhost` without HTTPS). Open
   DevTools › More tools › **Sensors** and set *Location* to a custom location: latitude
   `55.6175`, longitude `12.0775`. Keep DevTools open on the **Network** tab.
5. Open the dashboard (`http://localhost:5111/?feed=real`), sign in and open event A's Active Event
   page in another window.

To test on a real phone instead, use the `LAN` mode and the HTTPS link ingestion prints
(Geolocation needs HTTPS off `localhost`), and stand inside the event's area.

## 2. Test cases

Fill in the result column with **OK** or **Fejl** plus a note, and the date and tester at the end.
Text in quotes is the exact Danish text the app shows.

| ID | Steps | Expected result | Story | Result |
|---|---|---|---|---|
| TC-01 Information before consent | Open `http://localhost:8080/?event=<event A's eventId>`. Read the page without pressing anything. | Above the button: what is sent (position, the event's ID, a pseudonymous session ID), why, and that the summed count is kept for 24 months. Below: "Hvad vi indsamler" lists position, accuracy in metres, time, event ID and session ID; "Hvor længe dine data gemmes" says 24 months. | ID-15 | OK. Above the button: position, the event's ID, a pseudonymous session ID, why, and 24 months; "Hvad vi indsamler" lists all five, "Hvor længe dine data gemmes" says 24 months. |
| TC-02 Nothing before consent | Look at the Network tab and the address bar's location icon. | No request to `/events/…` or `/positions`; the browser has not asked for the location. The status says "Deler ikke". | ID-14, ID-22 | OK. No request to `/events/…` or `/positions` and no Geolocation call before consent; "Deler ikke". |
| TC-03 Consent | Press **Jeg accepterer at dele min position**. | "Starter deling …" until the first answer, then "Deler position". The consent button is replaced by **Stop deling**. The Network tab shows `GET /events/<id>` (200) and then `POST /positions` (202). | ID-14, ID-22 | OK. "Starter deling …" then "Deler position"; **Stop deling** replaced the button; `GET /events/<id>` 200, then `POST /positions` 202. |
| TC-04 The payload | Click the `POST /positions` request and look at its payload. | Exactly `sessionId` (a random UUID), `eventId`, `latitude`, `longitude`, `accuracy` and `timestamp`. No name, device ID or other data. | ID-16 | OK. Exactly `sessionId` (UUID), `eventId`, `latitude`, `longitude`, `accuracy`, `timestamp`. |
| TC-05 The send interval | Watch the Network tab for a minute. | A `POST /positions` every 15 s (event A's interval), each with the same `sessionId`. | ID-29 | OK. POSTs at 20:09:16, :31, :46, 20:10:01, all with the same `sessionId`. |
| TC-06 Counted on the dashboard | Look at event A's Active Event page. | "Participants in event area" counts this participant (1 more than before), and `Midten` too. No position or session ID is shown. | ID-16 | OK. "Participants in event area" 0 → 1 and `Midten` 0 → 1; no position or session ID shown. |
| TC-07 Outside the area | In Sensors set the location to `55.6300, 12.0775` (outside). Wait one interval. | `POST /positions` answers 422. The status still says "Deler position"; the line below says "Du er uden for eventets område, eller eventet er ikke aktivt." Set the location back: the next position is 202 and the line is empty. | ID-22 | OK. 422 with "Deler position" and "Du er uden for eventets område, eller eventet er ikke aktivt."; back inside, 202 and the line is empty. |
| TC-08 Stop sharing | Press **Stop deling**. | "Deler ikke" and "Du har stoppet delingen." The consent button is back. No more `POST /positions` (wait two intervals). | ID-18, ID-22 | OK. "Deler ikke" and "Du har stoppet delingen."; consent button back; no POST in 33 s. |
| TC-09 A new session ID | Press the consent button again. | Sharing starts as in TC-03, with a **new** `sessionId` in the payload. | ID-18 | OK. Sharing started again with a new `sessionId`. |
| TC-10 Stops at the end time | Open `http://localhost:8080/?event=<event B's eventId>` in a new tab, give consent and leave the tab open until event B's end time. | Positions every 10 s until the end time; at the end time "Deler ikke" and "Eventet er slut. Delingen er stoppet." without pressing anything. No `POST /positions` after it. | ID-21, ID-29 | OK. A POST every 10 s from 20:08:46 to 20:12:27; at 20:12:30 "Deler ikke" and "Eventet er slut. Delingen er stoppet." without pressing anything; no POST after it. |
| TC-11 Ended event | Reload event B's tab and press the consent button. | `GET /events/<id>` answers 404; "Deler ikke" and "Eventet findes ikke eller er afsluttet." Nothing is sent. | ID-21 | OK. `GET /events/<id>` 404; "Deler ikke" and "Eventet findes ikke eller er afsluttet."; no position read or sent. |
| TC-12 No event in the link | Open `http://localhost:8080/`. | "Linket mangler et event. Brug det link, du har fået af arrangøren." Nothing is sent. | ID-14 | OK. "Linket mangler et event. Brug det link, du har fået af arrangøren."; the button is disabled; nothing sent. |
| TC-13 Location refused | In a new tab on event A, block the location for the site (address bar › Site settings) and press the consent button. | "Deler ikke" and "Du har ikke givet adgang til din position."; the consent button is back. Allow it again afterwards. | ID-22 | OK. "Deler ikke" and "Du har ikke givet adgang til din position."; the consent button is back. |
| TC-14 No position | In Sensors choose *Location unavailable*, give consent. | "Deler ikke" and "Kunne ikke finde din position. Prøver igen."; it tries again at the next interval. Set a location again: "Deler position". | ID-22 | OK. "Deler ikke" and "Kunne ikke finde din position. Prøver igen."; tried again at each interval; with a location again "Deler position" (tested while sharing). |
| TC-15 Ingestion unreachable | While sharing on event A, stop ingestion. Wait one interval. | "Deler ikke" and "Kunne ikke sende din position. Prøver igen." Start ingestion again: after the next interval "Deler position" again. | ID-22 | OK. Ingestion stopped: "Deler ikke" and "Kunne ikke sende din position. Prøver igen."; restarted: 202 at the next interval and "Deler position". |

**Run 2026-12-14** in Chrome with Claude in Chrome. DevTools' Sensors panel cannot be reached from the extension, so `navigator.geolocation` was replaced in the page (before consent) by a stub giving the same positions, *Location unavailable* (`POSITION_UNAVAILABLE`) and a refused location (`PERMISSION_DENIED`); `fetch` was wrapped to log the requests, payloads and answers. Events A and B were created with `POST /events` (start one hour ago; B ending 4 minutes later).

Tested by: iMannys, run with Claude in Chrome · Date: 2026-12-14 · Commit: `9197fda`

## 3. Traceability

The app has no automatic tests; what the server does with its calls is tested in ingestion
(Java) and processing-server.

| Rule | System test | Automatic tests on the server |
|---|---|---|
| Consent first, information above the button (ID-14, ID-15) | TC-01–TC-03, TC-12 | – (app only) |
| Interval and end time from `GET /events/{eventId}` (ID-29, ID-21) | TC-03, TC-05, TC-11 | `GetEventInfoServiceTest.runningEventIsReturned`, `…upcomingEventIsReturned`, `…endedEventIsNotFound`, `…eventIsNotFoundAtItsEndTime`, `…unknownEventIsNotFound`; `EventInfoControllerTest` |
| Only the pseudonymous payload; the session ID is never stored (ID-16) | TC-04, TC-06 | `PosDataTest`, `PositionMessageTests`, `FilteredPositionTest.sessionIdIsKeptOnFilteredPosition`; CLAUDE.md §1.4 (no `sessionId` column in main-db, `MainDbModelTests`) |
| A valid position is counted | TC-06 | `ReceivePositionServiceTest.validPositionIsPublishedWithEventAndZone`, `LiveEventMonitorTests` |
| Outside the area → 422, sharing goes on (ID-22) | TC-07 | `ReceivePositionServiceTest.positionOutsideEventAreaIsRejected` |
| Stop, new session ID (ID-18) | TC-08, TC-09 | – (app only) |
| Stops at the end time (ID-21) | TC-10 | `ReceivePositionServiceTest.positionOutsideEventTimeIsRejected` (a late position is rejected anyway) |
| Status texts on failures (ID-22) | TC-07, TC-13–TC-15 | – (app only) |
