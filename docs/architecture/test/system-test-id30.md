# System test: ID-30 Change password

A manual test of the whole chain for changing the password: the Settings page in the dashboard,
`POST /auth/change-password` in the Api, the new hash in main-db, and signing in with the new
password afterwards. It is run by a person against the real system, not by CI. The automatic
tests are listed in the traceability table at the end.

The organizer fills in "Current password", "New password" and "Repeat new password" under
Settings and clicks **Change password**. The page checks the fields first and sends nothing if
one is wrong. The Api checks the current password and the rule (at least 10 characters),
stores the new hash, clears `must_change_password` and answers with a new token, which the
dashboard keeps, so the organizer stays signed in. A wrong current password is a 400, not a
401, so it does not sign the organizer out (decided 2026-12-09).

| | |
|---|---|
| Story | ID-30 "Som Arrangør, ønsker jeg at kunne ændre kodeordet til min konto, så jeg kan beskytte min konto med mit eget personlige kodeord." (epic ID-11, UC7) |
| Acceptance criteria | AC1: the organizer must be signed in. AC2: the organizer can change the password. AC3: the change needs the current and a new password. |
| Decisions tested | §9.15 in `CLAUDE.md` (JWT, one account); the 400 for a wrong current password (ID-30 step 2); no technical terms in text the user sees (§10, 2026-12-09) |
| Diagrams | `analyse/ssd/ssd-skift-kodeord.puml` (ID-227) |
| Out of scope | Being sent to Settings at first login (ID-31), signing out (ID-32) |

## 1. Setup

**The test changes the account's password.** Do not run it against Neon or a main-db others use:
everyone else would lose access. Use a database of its own on the local main-db container.

1. Start `Infrastructure (docker compose)` and create a test database:
   `docker compose exec main-db psql -U crowdcontrol -d postgres -c "create database id30test"`.
2. Start the Api in `lokal` with that database and a test account in the environment (they win
   over user secrets in `Development`), e.g. in Git Bash from `processing-server/`:
   `ConnectionStrings__MainDb="Host=localhost;Port=5434;Database=id30test;Username=crowdcontrol;Password=crowdcontrol" Organizer__Accounts__0__Username=organizer Organizer__Accounts__0__InitialPassword=id30-start-pw dotnet run --project src/CrowdControl.Api --launch-profile lokal`.
   Check that the Api logs `main-db: localhost:5434/id30test`.
3. Start `Dashboard – lokal` and open `http://localhost:5111/?feed=real`.
4. Afterwards: stop the Api and drop the database
   (`… psql -U crowdcontrol -d postgres -c "drop database id30test"`).

## 2. Test cases

Fill in the result column with **OK** or **Fejl** plus a note, and the date and tester at the end.
Text in quotes is the exact English text the page shows. "Start password" is `id30-start-pw`.

| ID | Steps | Expected result | AC | Result |
|---|---|---|---|---|
| TC-01 Signed in only | In a new tab, open `http://localhost:5111/settings`. | The Sign In page opens instead of Settings. After signing in with `organizer` and the start password, Settings opens with "Change password". | AC1 || OK: `/settings` opened Sign In (`returnUrl=/settings`); after signing in, Settings with "Change password" |
| TC-02 Fields are checked first | On Settings, click **Change password** with all fields empty. Then fill in the current password, `123456789` (9 characters) as new and repeat it. Then a valid new password and a different repeat. | Empty: "Enter your current password" and "At least 10 characters". 9 characters: "At least 10 characters". Different repeat: "The passwords do not match". No request to `/auth/change-password` is sent (browser's Network tab). | AC3 || OK: empty → "Enter your current password" and "At least 10 characters"; 9 characters → "At least 10 characters"; different repeat → "The passwords do not match"; no request to `/auth/change-password` |
| TC-03 Wrong current password | Current `wrong-password`, new and repeat `id30-new-password`. Click **Change password**. | "The current password is wrong" under Current password. The organizer stays on Settings, signed in (the sidebar's events still load). The Api answered 400. | AC3, AC1 || OK: "The current password is wrong" under Current password; POST answered 400; still on Settings, signed in |
| TC-04 The password is changed | Current: the start password; new and repeat `id30-new-password`. Click **Change password**. | A green "Your password has been changed"; the fields are emptied; still signed in. The `cc-session` entry in sessionStorage has a new token and `MustChangePassword` false. | AC2 || OK: POST 200; green "Your password has been changed"; fields emptied; `MustChangePassword` in `cc-session` went from `true` to `false` |
| TC-05 Only the new password signs in | Open a new tab (sessionStorage is per tab) on `http://localhost:5111/sign-in`. Sign in with the start password, then with `id30-new-password`. | Start password: "Wrong username or password". New password: the dashboard opens. | AC2 || OK: start password → "Wrong username or password"; new password → Home ("Welcome back, organizer") |
| TC-06 Saved in main-db | Restart the Api (same command). Sign in with `id30-new-password` in a new tab. Look at the row: `… psql -U crowdcontrol -d id30test -c "select username, must_change_password from organizers"`. | Signing in works after the restart (the seeder does not overwrite an existing account). The row shows `must_change_password` = `f`. | AC2 || OK: after restarting the Api, the start password stayed on Sign In and the new one opened Settings; the row: `organizer | f` |
| TC-07 Changing again needs the new current password | On Settings, current: the start password, new and repeat `id30-third-password`. Then current `id30-new-password`, same new. | First: "The current password is wrong". Second: "Your password has been changed". | AC3 || OK: start password as current → "The current password is wrong"; the new one → "Your password has been changed" |
| TC-08 Expired session | In DevTools, replace the token in the `cc-session` entry of sessionStorage with `x`. On Settings, try to change the password with valid fields. | The Sign In page opens (the Api answered 401). Nothing is changed. | AC1 || OK: with the token replaced by `x`, the page opened Sign In; afterwards the fourth password did not sign in and the third did, so nothing was changed |
| TC-09 The system cannot be reached | Sign in, open Settings, stop the Api. Change the password with valid fields. | A red "Could not change the password. Please try again later." The page does not crash, and the text names no part of the system. | – || OK: red "Could not change the password. Please try again later."; no Blazor error banner; the fields kept |
| TC-10 Fake data | Open `http://localhost:5111/?feed=fake`, sign in with `organizer` and any password, change the password from it to `fake-new-password`, then try again with the old one as current. | First: "Your password has been changed". Second: "The current password is wrong" (the fake remembers the new password until the page is reloaded). | – || OK: first "Your password has been changed", then "The current password is wrong"; the Api still accepted the third password, so the fake answered. Note: `?feed=fake` is remembered in localStorage (`crowdcontrol.feed`); open `?feed=real` afterwards |

Tested by: Claude Code in Chrome (lokal: docker main-db with its own database `id30test`, dropped afterwards; Api and dashboard in `lokal`) · Date: 2026-12-09 · Commit: `0d13932` · 10/10 OK

## 3. Traceability

Where each rule is also tested automatically. The pages themselves have no automatic tests (no bUnit).

| Rule | System test | Integration / contract tests | Unit tests |
|---|---|---|---|
| Signed in only (AC1) | TC-01, TC-08 | `ChangePasswordEndpointTests.ChangePassword_WithoutToken_Returns401AndKeepsThePassword`, `AuthApiTests.ChangePassword_Http_401_ReturnsNull` | – |
| The password is changed and saved, and `mustChangePassword` cleared (AC2) | TC-04–TC-06 | `ChangePasswordEndpointTests.ChangePassword_RightCurrentPassword_Returns200WithATokenWithoutMustChangePassword`, `ChangePassword_RightCurrentPassword_OnlyTheNewPasswordSignsIn`, `InMemoryOrganizerRepositoryTests` | `OrganizerTests.ChangePassword_ValidPassword_StoresItsHash`, `ChangePassword_ValidPassword_ClearsMustChangePassword`, `ChangePasswordServiceTests.ChangePassword_RightCurrentPassword_SavesTheNewHash`, `…GivesANewTokenWithoutMustChangePassword` |
| The current password is needed (AC3); a wrong one is a 400 | TC-03, TC-07 | `ChangePasswordEndpointTests.ChangePassword_WrongCurrentPassword_Returns400KeyedCurrentPasswordAndKeepsThePassword`, `ChangePassword_EmptyCurrentPassword_Returns400KeyedCurrentPassword`, `AuthApiTests.ChangePassword_Http_400WrongCurrentPassword_ThrowsKeyedCurrentPassword` | `ChangePasswordServiceTests.ChangePassword_WrongCurrentPassword_GivesNullAndSavesNothing` |
| At least 10 characters | TC-02 | `ChangePasswordEndpointTests.ChangePassword_TooShortNewPassword_Returns400KeyedNewPasswordAndKeepsThePassword`, `LoginContractTests.ChangePasswordRequest_EmptyCurrentOrShortNewPassword_IsRejectedByTheContractToo` (Api), `ChangePasswordRequest_ShortNewPassword_IsRejectedByContract` (dashboard), `AuthApiTests.ChangePassword_Http_400NewPasswordInPascalCase_IsKeyedNewPassword` | `OrganizerTests.ChangePassword_TooShort_ThrowsAndKeepsTheOldPassword`, `ChangePassword_ExactlyMinLength_IsAccepted`, `ChangePasswordServiceTests.ChangePassword_TooShortNewPassword_ThrowsAndSavesNothing` |
| The request matches the contract | – | `LoginContractTests.ChangePasswordRequest_MatchesContract` (Api and dashboard) | – |
| Fake data behaves like the Api | TC-10 | `AuthApiTests.ChangePassword_Fake_ThenOnlyTheNewPasswordSignsIn`, `…WrongCurrentPasswordAfterAChange_ThrowsKeyedCurrentPassword`, `…TooShortNewPassword_ThrowsKeyedNewPassword` | – |
