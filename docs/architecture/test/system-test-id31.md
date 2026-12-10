# System test: ID-31 Change the password at first login

A manual test of the first sign-in with the password the developers gave the organizer: Settings
opens, a reminder shows until the password is changed, and nothing else is locked. It is run by
a person against the real system, not by CI. The automatic tests are listed in the traceability
table at the end.

The account is created with `must_change_password = true` (`OrganizerAccountSeeder`, ID-19), and
the token's `mustChangePassword` says so. While it is true, signing in opens Settings, whatever
page was asked for, and two reminders show: an amber "!" circle after **Settings** in the sidebar
and an amber message at the top of Settings. Changing the password (ID-30) clears the flag; the
reminders go away at once, and the next sign-in opens the page asked for. **Nothing is locked**
meanwhile (decided by the user 2026-12-10): every page works and the Api answers as usual.

| | |
|---|---|
| Story | ID-31 "Som Arrangør, ønsker jeg at blive bedt om at ændre det udleverede kodeord ved første login, så kun jeg kender kodeordet til min konto." (epic ID-11, UC7) |
| Acceptance criteria | AC1: at the first sign-in the organizer is sent to a page for changing the password. AC2: the password must be changed before the rest of the dashboard can be used. **AC2 is not met on purpose:** the user decided on 2026-12-10 that nothing is locked, only reminded; the team rewords AC2. |
| Decisions tested | Nothing locked, a reminder like the 90 % circles (2026-12-10); Settings after signing in with the given password; the fake asks for a change until the password is changed |
| Diagrams | `analyse/ssd/ssd-foerste-login.puml` (ID-219) |
| Out of scope | The change itself and its rules (ID-30, `system-test-id30.md`), signing out (ID-32) |

## 1. Setup

**The test changes the account's password.** Do not run it against Neon or a main-db others use.
Use a database of its own on the local main-db container: a new database gives a new account
with `must_change_password = true`.

1. Start `Infrastructure (docker compose)` and create a test database:
   `docker compose exec main-db psql -U crowdcontrol -d postgres -c "create database id31test"`.
2. Start the Api in `lokal` with that database and a test account in the environment, e.g. in
   Git Bash from `processing-server/`:
   `ConnectionStrings__MainDb="Host=localhost;Port=5434;Database=id31test;Username=crowdcontrol;Password=crowdcontrol" Organizer__Accounts__0__Username=organizer Organizer__Accounts__0__InitialPassword=id31-given-pw Seed__DemoData=false dotnet run --project src/CrowdControl.Api --launch-profile lokal`.
   Check that the Api logs `main-db: localhost:5434/id31test`, and that
   `… psql -U crowdcontrol -d id31test -c "select username, must_change_password from organizers"`
   shows `organizer | t`.
3. Start `Dashboard – lokal`.
4. Afterwards: stop the Api and drop the database
   (`… psql -U crowdcontrol -d postgres -c "drop database id31test"`).

## 2. Test cases

Fill in the result column with **OK** or **Fejl** plus a note, and the date and tester at the end.
Text in quotes is the exact English text the page shows. "Given password" is `id31-given-pw`.

| ID | Steps | Expected result | AC | Result |
|---|---|---|---|---|
| TC-01 First sign-in opens Settings | Open `http://localhost:5111/create-event?feed=real`. Sign In opens; sign in with `organizer` and the given password. | Settings opens, not Create event. | AC1 || OK: Sign In had `returnUrl=/create-event?feed=real`; after signing in `/settings` opened |
| TC-02 The reminders | Look at Settings and the sidebar (dark and light theme). | At the top of Settings an amber "You are still using the password you were given. Choose your own password." After **Settings** in the sidebar an amber circle with "!" and the hover text "Change your password". `cc-session` has `MustChangePassword` true. | AC1 || OK: both shown, amber in both themes; `MustChangePassword` true |
| TC-03 Nothing is locked | Click Home, then Create event in the sidebar. Create and delete an event with the session's token (DevTools or `Events.http`). | Both pages load without an error, and the sidebar lists the events ("No active or upcoming events", not "Could not load events"). The circle stays after Settings. The Api answers 201 and 204. | – (AC2 not met on purpose) || OK: Home and Create event loaded without errors; the circle stayed; POST /events 201, DELETE 204 |
| TC-04 Again at the next sign-in | Sign out, then sign in again with the given password. | Settings opens again with both reminders. | AC1 || OK: Sign Out → `/sign-in`; signing in again → `/settings` with the message and the circle |
| TC-05 Changing the password ends the reminders | On Settings, change the password: current the given password, new and repeat `id31-own-password`. | "Your password has been changed"; the message and the circle disappear at once, without a reload. `cc-session` has `MustChangePassword` false. | AC1 || OK: green notice; message and circle gone; no reload (a marker set in the page survived); `MustChangePassword` false |
| TC-06 The next sign-in opens the page asked for | Sign out, open `http://localhost:5111/create-event`, sign in first with the given password, then with `id31-own-password`. | Given password: "Wrong username or password". New password: Create event opens, with no circle. | AC1 || OK: the given password → "Wrong username or password"; the new one → `/create-event`, no circle |
| TC-07 Saved in main-db | Look at the row (`select username, must_change_password from organizers`). Restart the Api (same command), clear the session and sign in with `id31-own-password`. | The row shows `organizer | f`. After the restart no reminder (the seeder does not overwrite an existing account). | AC1 || OK: `organizer | f`; after the restart Settings without the message, no circle, `MustChangePassword` false |
| TC-08 Fake data | Open `http://localhost:5111/sign-in?feed=fake`, sign in with `organizer` and any password. Change the password to `fake-own-password`, sign out and in with it. Then reload the page and sign in with any password. | First: Settings with both reminders. After the change: both gone; signing in again opens Home without them. After the reload: the reminders are back (the fake forgets a change when the page is reloaded). | – || OK: Settings with both reminders; gone after the change; Home without them; after reloading Settings with both again. Note: open `?feed=real` afterwards (`?feed=fake` is remembered in localStorage) |

Blazor's error banner did not appear in any test case.

Tested by: Claude Code in Chrome (lokal: docker main-db with its own database `id31test`, dropped afterwards; Api and dashboard in `lokal`) · Date: 2026-12-10 · Commit: `541f7a9` · 8/8 OK

## 3. Traceability

Where each rule is also tested automatically. The pages have no automatic tests (no bUnit), and
the test project does not reference the Blazor project, so the reminders in the sidebar and on
Settings are tested only here.

| Rule | System test | Integration / contract tests | Unit tests |
|---|---|---|---|
| A new account must change the password it was given | TC-01, TC-07 | `JwtTokenIssuerTests.Issue_GivesTheUsernameMustChangePasswordAndTheLifetime`, `LoginContractTests.LoginResponse_FromApi_MatchesContractAndIsRead` (dashboard) (ID-19) | `OrganizerAccountSeederTests.CreateMissing_NewAccount_IsSavedHashedAndMustChangePassword`, `SignInSessionTests.From_KeepsTheTrimmedUsernameTokenAndFlags` (ID-19) |
| Settings opens after signing in with the given password, whatever was asked for | TC-01, TC-04 | – | `ReturnUrlsTests.AfterSignIn_MustChangePassword_OpensSettings` |
| After the change, the page asked for opens | TC-06 | – | `ReturnUrlsTests.AfterSignIn_PasswordChangedAlready_OpensTheReturnUrl` |
| The change clears the flag | TC-05, TC-07 | `ChangePasswordEndpointTests.ChangePassword_RightCurrentPassword_Returns200WithATokenWithoutMustChangePassword` (ID-30) | `OrganizerTests.ChangePassword_ValidPassword_ClearsMustChangePassword` (ID-30) |
| Nothing is locked | TC-03 | – | – |
| Fake data asks for a change until the password is changed | TC-08 | `AuthApiTests.Fake_SignIn_BeforeAChange_MustChangePassword_AndAfterItNot` | – |
