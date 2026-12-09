# System test: ID-32 Sign out

A manual test of signing out in the dashboard: the **Sign Out** button in the sidebar, the
"Sign Out?" dialog, the Sign In page afterwards, and that the live data stops. It is run by a
person against the real system, not by CI. The automatic tests are listed in the traceability
table at the end.

Signing out forgets the session (`cc-session` in sessionStorage) and opens Sign In without a
return address. The Api is not called: the token is a JWT the Api does not keep, so a copy taken
before signing out stays valid until it expires (at most 2 hours). Forgetting the session also
stops the live feed (`SessionStore.Cleared` → `CapacityBadgeService` → `IHeatmapFeed.StopAsync`),
so nothing live reaches the page after sign-out; the sidebar starts it again after the next
sign-in. The same happens when the Api answers 401 to a request with a token (decided by the
user 2026-12-09).

| | |
|---|---|
| Story | ID-32 "Som Arrangør, ønsker jeg at kunne logge ud af min konto, så uvedkommende ikke kan tilgå overblikket fra den computer, jeg har brugt." (epic ID-11, UC7) |
| Acceptance criteria | AC1: there is a sign-out button. AC2: a click ends the current session. AC3: after signing out, the dashboard requires signing in again. |
| Decisions tested | §9.15 in `CLAUDE.md` (JWT, the guard); no Api call on sign-out; the feed stops when the session ends, also on a 401 (ID-32 step 2) |
| Diagrams | `analyse/ssd/ssd-log-ud.puml` (ID-234) |
| Out of scope | Signing in (ID-19), changing the password (ID-30/31) |

## 1. Setup

Signing out changes no data, but signing in needs an account whose password you know. Use a
database of its own on the local main-db container, so the test does not depend on the team's
account.

1. Start `Infrastructure (docker compose)` and create a test database:
   `docker compose exec main-db psql -U crowdcontrol -d postgres -c "create database id32test"`.
2. Start the Api in `lokal` with that database and a test account in the environment, e.g. in
   Git Bash from `processing-server/`:
   `ConnectionStrings__MainDb="Host=localhost;Port=5434;Database=id32test;Username=crowdcontrol;Password=crowdcontrol" Organizer__Accounts__0__Username=organizer Organizer__Accounts__0__InitialPassword=id32-start-pw Seed__DemoData=false dotnet run --project src/CrowdControl.Api --launch-profile lokal`.
   Check that the Api logs `main-db: localhost:5434/id32test`.
3. Create a running event with a zone (Create Event and Add zone, or `Events.http`), so the hub
   sends snapshots for it.
4. Start `Dashboard – lokal` and open `http://localhost:5111/sign-in?feed=real`.
5. **To see the live connection:** in DevTools, Network → WS, the connection to
   `/hubs/heatmap` and its Messages. (The test run below counted the hub's WebSocket messages
   with a small script in the console instead, run on the Sign In page before signing in.)
6. Afterwards: stop the Api and drop the database
   (`… psql -U crowdcontrol -d postgres -c "drop database id32test"`).

## 2. Test cases

Fill in the result column with **OK** or **Fejl** plus a note, and the date and tester at the end.
Text in quotes is the exact English text the page shows. "Start password" is `id32-start-pw`.

| ID | Steps | Expected result | AC | Result |
|---|---|---|---|---|
| TC-01 The button and the dialog | Sign in with `organizer` and the start password. Open the running event from the sidebar. Click **Sign Out** at the bottom of the sidebar. | A dialog "Sign Out?" with "Are you sure, that you wish to sign out?", **Cancel** and a red **Sign Out**. | AC1 || OK: the dialog with that title and text, Cancel and a red Sign Out |
| TC-02 Cancel | Click **Cancel**. | The dialog closes; the same event page stays open, signed in, and the live connection keeps receiving snapshots. | – || OK: same page; `cc-session` kept; the hub connection stayed open (10 → 13 messages in 7 s) |
| TC-03 Sign out | Open the dialog again and click **Sign Out**. | The Sign In page opens at `/sign-in` (no `returnUrl`). The `cc-session` entry in sessionStorage is gone. | AC2 || OK: `/sign-in` without `returnUrl`; `cc-session` gone |
| TC-04 Login is required again | Press the browser's Back button. Then type `http://localhost:5111/settings` and the event's address `/events/{id}`. | Each time the Sign In page opens instead (with a `returnUrl` for the page asked for). No page of the dashboard is shown. | AC3 || OK: Back → Sign In (`returnUrl` = the event); `/settings` → Sign In (`returnUrl=/settings`); `/events/{id}` → Sign In (`returnUrl` = the event) |
| TC-05 The live data stops | In TC-03, watch the `/hubs/heatmap` connection for 10 seconds after signing out. | The connection is closed, no more snapshots arrive, and no new connection is opened. | AC2 || OK: the connection closed (readyState 3) at sign-out; 16 messages at sign-out and still 16 ten seconds later; no new connection, also not after Back |
| TC-06 Signing in again starts the feed again | On the same page load (no reload): sign in, sign out, wait, sign in again. | After signing in again Home opens (not the page from before), and a new hub connection opens and receives snapshots; the old one stays closed. | AC3 || OK: Home opened; connection 1 closed at sign-out with no messages afterwards; connection 2 opened after the second sign-in and received snapshots |
| TC-07 Expired session stops the feed too | Signed in on Home, replace the token in `cc-session` with `x` in DevTools, then click **Settings** in the sidebar. | The Sign In page opens with `returnUrl=/settings` (the Api answered 401 to the event list). `cc-session` is gone and the hub connection is closed with no more snapshots. | AC2 || OK: Sign In with `returnUrl=/settings`; `cc-session` gone; connection 2 closed (8 messages before and 8 messages 8 s later) |
| TC-08 Fake data | Open `http://localhost:5111/sign-in?feed=fake`, sign in with `organizer` and any password, and look at the sidebar's circles for the demo event. Sign out, then sign in again. | Signing out opens Sign In. After signing in again the circles come back (the fake feed started again). | AC2, AC3 || OK: circles "1 zone at 90 % of capacity or more" and "1 zone over capacity"; sign-out → `/sign-in`, `cc-session` gone; after signing in again the same circles. Note: open `?feed=real` afterwards (`?feed=fake` is remembered in localStorage) |

Blazor's error banner did not appear in any test case.

Tested by: Claude Code in Chrome (lokal: docker main-db with its own database `id32test`, dropped afterwards; Api and dashboard in `lokal`) · Date: 2026-12-09 · Commit: `234f6f6` · 8/8 OK

## 3. Traceability

Where each rule is also tested automatically. The pages and the services in the Blazor project
(`AuthService`, `CapacityBadgeService`, `SessionStore`) have no automatic tests (no bUnit, and the
test project references only Core and Adapters), so the chain from the button to the stopped feed
is tested only here.

| Rule | System test | Integration / contract tests | Unit tests |
|---|---|---|---|
| A sign-out button with a confirmation (AC1) | TC-01, TC-02 | – | – |
| Signing out ends the session (AC2) | TC-03 | – | – |
| Login is required again (AC3) | TC-04 | – | – |
| A 401 ends the session and stops the feed | TC-07 | `AuthorizationMessageHandlerTests.Unauthorized_WithToken_SignsOut`, `Unauthorized_WithoutToken_DoesNotSignOut` (the handler's part, ID-19) | – |
| The live feed stops and can start again | TC-05–TC-08 | – | `FakeHeatmapFeedTests.StopAsync_StopsSnapshots_AndStartAsyncStartsThemAgain`, `StopAsync_NotStarted_DoesNothing`, `SimulatedHeatmapFeedTests.StopAsync_StopsSnapshots_AndStartAsyncStartsThemAgain`, `SignalRHeatmapFeedTests.StopAsync_AndStartAgain_DoesNotThrow` |
| The circles of the last session are forgotten | TC-08 | – | `CapacityBadgesTests.Clear_ForgetsEveryEventsCounts` |
