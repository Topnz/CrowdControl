# Dashboard mockup (Balsamiq)

`board.png` is an export of the team's Balsamiq mockup of the **finished dashboard**: the target design for the end product, not a description of what is built today. Build dashboard pages towards it, and agree on deviations in the team.

- Source: Balsamiq Cloud, space and project **SEP3**, board "New board 1" (<https://balsamiq.cloud/svx64zp/p4fmaj5/rA310>). The board is the source of truth; export `board.png` again when it changes.
- The space also has a project **"CrowdControl – Dashboard"** with 12 separate boards (Home, Active Event, Create / Edit Event, Settings, History, Login + First Login, Dialogs & Notifications). Ask the team before relying on it; the SEP3 board is the agreed mockup.
- **Visual style:** the mockup is a wireframe, so it does not decide colours or typography. `material-dashboard.png` (a screenshot of Creative Tim's free "Material Dashboard", MIT; source: <https://github.com/creativetimofficial/material-dashboard-free>, demo: <https://demos.creative-tim.com/material-dashboard-free/pages/dashboard.html>) shows the look the team wants: clean and minimal. It is implemented in `dashboard/src/CrowdControl.Dashboard/wwwroot/css/theme.css`, on top of Material Dashboard's own CSS; see CLAUDE.md §1.6.
- The UI text in the mockup is English, and so is the dashboard's (team decision, 2026-12-02, CLAUDE.md §10): copy the labels as they are.

## Screens

### Template (every page)

Sidebar with the logo "CrowdControl" and "version 1.0.0", and three sections:

- **DASHBOARD**: "Active Events" with a `+` (create event) and a list of upcoming and running events.
- **HISTORY**: "Past Events" with a list of finished events.
- **PROFILE**: Settings, Sign Out.

### Pop-ups (confirmation dialogs, Cancel + red button)

| Dialog | Text |
|---|---|
| Delete event | "Delete "Friday Bar Week 44"? The event and its zones are removed from the list, and no more positions are received for it. This cannot be undone." |
| Delete zone | "Delete zone "Lounge"? The zone disappears from the live overview straight away. Positions in the area still count in the heatmap." |
| Sign out | "Sign Out? Are you sure, that you wish to sign out?" |

### Dashboard / Home

- "Welcome back, organizer" and a "+ Create event" button.
- Three counters: **Active right now** (2 events), **Upcoming** (4 events), **Past** (4 events).
- **Quick guide** in five steps: create an event (name, start/end time, send interval, area on the map), add zones with an optional max capacity, participants give consent in the app, monitor live (notification at 90 % of a zone's capacity), review history.
- **Privacy by design**: totals per zone only, never a single device; participants are pseudonymous (coordinates, time, accuracy and a random session ID); positions less accurate than 50 m are not counted; aggregated data is deleted after 24 months.

### Active Event – Overview

- Header: event name, date and time span, send interval, number of zones. Buttons: **Edit event**, **+ Add zone**, **Delete event** (red).
- Status line: "Live – updated 3 s ago" and "Participants in event area: 812".
- Map with the event area (dashed), the heatmap and each zone drawn with its name and count (e.g. "Hall A 452/500").
- Zone list "Zones (3)": per zone the count against capacity, a percentage and a progress bar, with Edit and Delete. A zone over capacity is red and says "Over capacity" (e.g. Lounge 64 / 60 participants, 107 %). "+ Add zone" at the bottom.

### Create / Edit Event

- Form: **Event name\***, **Start\*** and **End\*** (date picker + `hh:mm`), **Send interval\*** (dropdown, "30 seconds"; "How often participants' phones send a position. Extra positions from one device are rejected."). Validation message under End: "End must be after start". Buttons: Cancel, **Create event**.
- Map with the tools **Draw event area**, **Draw zone**, **Move points**, **Clear** and the hint "Click on the map to add points".
- **Zones** table: Zone name, Max capacity (optional), Notify at 90 % (computed, e.g. "450 participants"), actions Redraw / Edit / Delete. A new row has "Draw on map". "+ Add zone" with the hint "Zones must be drawn inside the event area. New zones show in the live overview straight away."
- Sticky note: Edit event, Add zone and Edit zone use **the same window**: title "Edit event", breadcrumb "… › Edit", fields pre-filled with the event's values, the map shows the saved area and zones, buttons Cancel · Save changes · Delete event (red).

### Settings

- **Dashboard**:
  - Capacity warning at "90 % of zone capacity", read-only ("Fixed by the requirement – shown for information").
  - Default send interval (dropdown, "Pre-filled when you create an event – can be changed per event"). **Left out on purpose (decided 2026-12-03):** the send interval is only set per event, in Create/Edit Event, not globally.
  - Time zone "Europe/Copenhagen".
- **Data filtering (read only)**: positions less accurate than 50 m are not counted; positions outside the event area or time are rejected; one device can send at most one position per send interval. In Balsamiq it is part of the Dashboard card. **In the dashboard (2026-12-03):** its own card, the rate limit reworded ("faster than the event's send interval allows", since the limit is 80 % of it) and three more points: zone edges and overlapping zones, the heatmap's 22 × 22 m squares, and zones added during an event.
- **History**: "Delete aggregated heatmap data after 24 months" (automatic) and "Next automatic deletion: Company Dating Spring 2025 – 14 Mar 2027".
- **Profile**:
  - Username, read-only ("The system comes with one pre-created organizer account").
  - Change password: Current password, New password ("At least 10 characters"), Repeat new password (validation: "The passwords do not match"), and a **Change password** button.
- **Save settings** button at the bottom. Left out with the default send interval, since it was the only setting to save.

### History (past event)

- Time selection: **From** (date + time), **To** (date + time), **Show** (the moment to display, a dropdown) and **Load**.
- Map of the heatmap and zones at the chosen moment ("14 Mar · 12:35").
- Table "Zones at 12:35": Zone, **Now**, **Peak**, **Peak at**, and a **Whole event** row. "Zones that went over capacity are marked in red."

### Sign In

Logo, Username, Password, error state "Wrong username or password", **Sign in** button. The board has no screen for changing the password at first login (ID-31).

## Screens and user stories

| Screen | Stories |
|---|---|
| Sidebar, Home | ID-24 (list of upcoming and active events) |
| Active Event – Overview | ID-17, ID-20, ID-26, ID-27 (90 % notification, over-capacity marking) |
| Create / Edit Event | ID-13, ID-33, ID-35, ID-29 (send interval), ID-25, ID-34, ID-36 |
| Pop-ups | ID-35, ID-36, ID-32 |
| Settings | ID-29, ID-40, ID-41, ID-28, ID-39, ID-30 |
| History | ID-37, ID-38 |
| Sign In | ID-19 (ID-31 is missing on the board) |
