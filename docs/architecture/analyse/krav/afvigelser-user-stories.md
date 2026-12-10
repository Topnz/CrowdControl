# Afvigelser mellem user stories og programmet

Gennemgang af alle 32 user stories og acceptkriterier i `user-stories.md` mod koden på `main`
(commit `be2efdb`), 2026-12-10, efter sprint 5 og PR #84. Teamet har godkendt teksterne i
`user-stories.md` og implementeringen, som den er (2026-12-10).

## A. Ikke implementeret

| Story | Acceptkriterium | I koden |
|---|---|---|
| **ID-37** Historik over tid | Omformuleret i sprint 6 (2026-12-10): antal gemmes én gang pr. sendeinterval; arrangøren vælger dag, time og tidspunkt og ser antal på tidspunktet og dagens højeste antal for eventet og hver zone. | Under arbejde på `feature/id-37-38-history`: kontrakten er skrevet (`GET /events/{eventId}/history` og `…/history/peaks`), Api'et og dashboardets dropdowns mangler. Mod det rigtige Api siger siden stadig "History is not available yet"; kun `?feed=fake` har data. |

## B. Implementeret, men afviger fra acceptkriterierne

1. **ID-31, AC2** ("Kodeordet skal skiftes, før resten af dashboardet kan bruges"): intet låses
   (besluttet af brugeren 2026-12-10). Efter første login åbnes Settings, og en påmindelse vises,
   indtil kodeordet er skiftet, men resten af dashboardet kan bruges i mellemtiden. AC2 skal
   omformuleres med teamet (`decisions.md` §9.17).

## C. Story- og use case-tekst, der ikke passer til trufne beslutninger

- **UC2** lister ID-20, selvom ID-20 handler om arrangørens overblik og ikke om at dele position
  (det hører under UC5).

## D. Stemmer med koden

ID-13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 32, 33, 34, 35, 36, 38, 39,
40 og 41, og ID-31 bortset fra AC2.

Åbne spørgsmål bag nogle af dem (`CLAUDE.md` §9 og §9.13):

- **ID-22:** uden for eventets område viser appen "Deler position" med en besked om, at positionen
  ikke tælles med, og bliver ved med at sende i sit interval. Om den skal stoppe, er et åbent
  teamspørgsmål.
- **ID-41:** tidstjekket bruger positionens tidspunkt fra telefonen, ikke serverens ur.
- **ID-20:** Api'et sender alle igangværende events' snapshots til alle dashboards; siden viser kun
  sit eget events zoner. Kun HeatmapSnapshot v2 med `eventId` kan ændre det.
