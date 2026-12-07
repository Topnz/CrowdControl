# Afvigelser mellem user stories og programmet

Gennemgang af alle 32 user stories og acceptkriterier i `user-stories.md` mod koden på `main`
(commit `80d5a9b`, efter PR #69 og #70), 2026-12-07. Intet er rettet; punkterne i B og C er
for det meste beslutninger for teamet.

## A. Ikke implementeret

Ingen af dem er i sprint 4.

| Story | Acceptkriterium | I koden |
|---|---|---|
| **ID-19** Log ind | Dashboardet kræver login. Der er én præoprettet konto. Uden login er der ingen adgang til dashboard eller API. | Sign In-siden lukker alle ind med et hvilket som helst brugernavn og kodeord. Api'et har ingen `[Authorize]`, og arrangørkontoen bliver ikke seedet. |
| **ID-30** Skift kodeord | Arrangøren kan skifte kodeord med det nuværende og et nyt. | Settings tjekker felterne, men sender intet ("sign-in is not built"). |
| **ID-31** Skift ved første login | Arrangøren sendes til en side for kodeordsskift. | Der er ingen side og intet flag. |
| **ID-32** Log ud | Et klik afslutter sessionen. | Dialogen åbner Sign In, men der logges ikke noget ud. |
| **ID-34** Redigér zoner | Arrangøren kan ændre navn, område og kapacitet. | Knapperne Edit og Redraw gør intet, og der er intet `PUT …/zones/{zoneId}`. Kapacitet kan kun sættes, når zonen oprettes. |
| **ID-37** Historik over tid | Arrangøren kan vælge interval, afspille og bladre i heatmappet og se zonetallene. | Api'et har ingen `/history`-endpoint, og `HeatmapHistory` er stadig `TODO` i kontrakten. Mod det rigtige Api siger siden "History is not available yet"; kun `?feed=fake` har data. Siden kan bladre ("Show"), men ikke afspille, og den viser zonetal, ikke et heatmap. |

## B. Implementeret, men afviger fra acceptkriterierne

1. **ID-17 Live heatmap:** kriteriet "Grid-data bruges til at vise heatmappet" holder ikke længere.
   Prikkerne blev fjernet i PR #65, og cellerne bruges nu kun til summen "Event area N".
   Spørgsmålet er en åben teambeslutning (§9.13 i `CLAUDE.md`).
2. **ID-27 Kapacitet:** kriteriet siger "arrangøren får en notifikation" ved 90 %. Efter PR #70 er der
   ingen notifikation længere, kun tal i cirkler i sidemenuen. Teamet skal afgøre, om det tæller som
   en notifikation. 90 %-reglen bliver desuden afgjort i dashboardet, selvom §9.1 siger, at
   forretningsregler hører til i processing-server.
3. **ID-20, AC2** ("Kun zoner, der er relevante for eventet, sendes til overblikket"): hvert
   snapshot indeholder kun sit eget events zoner. Men Api'et sender alle igangværende events'
   snapshots til alle dashboards, og siden sorterer dem fra på eventets navn. Andre events' data når
   altså frem til browseren. Kun HeatmapSnapshot v2 med `eventId` kan løse det helt.
4. **ID-24 Eventliste:** kriteriet siger, at hvert event i listen viser navn, tidsrum, zoner og
   status. Sidemenuen viser kun navn og status (prik for live eller kommende); tidsrummet står kun i
   tooltip, og zonerne står kun på eventets egen side. Det blev besluttet 2026-12-04, at dashboardet
   som helhed opfylder kriteriet, men teksten i storyen siger stadig noget andet.
5. **ID-15, ID-16 og ID-40 modsiger hinanden:**
   - ID-15 og ID-16 siger, at der *kun* sendes position (og tidspunkt) og session-ID.
   - Appen sender også `accuracy`, som ID-40 kræver, og `eventId`.
   - Samtykkesidens fulde tekst nævner nøjagtighed og tidspunkt, men den korte tekst over knappen
     siger "kun din position og et pseudonymt session-ID".
6. **ID-15, samtykketeksten passer ikke til systemet:**
   - Den lover, at positioner "tælles sammen i felter på et kort (et heatmap)", men kortet viser ikke
     længere felter.
   - Den siger, at antal personer "pr. felt og zone" gemmes i 24 måneder, men historikken gemmer pr.
     event og zone (§1.4).
   - Den siger, at der sendes "med få sekunders mellemrum", men intervallet kan være op til 10
     minutter.
7. **ID-22 Status:**
   - Ved 422 (uden for området) viser appen "Deler ikke", men den bliver ved med at sende positioner
     i sit interval.
   - Status siger altså "Deler ikke", mens telefonen stadig sender. Det er det åbne teamspørgsmål om
     deling uden for området.
   - Appen har desuden en tredje status, "Starter deling …", som storyen ikke nævner.
8. **ID-41 Tidsrum:** tidstjekket i `Event.accepts` bruger telefonens `timestamp` og ikke serverens
   ur. En telefon med forkert ur kan derfor få positioner uden for tidsrummet godkendt (åbent
   spørgsmål i §9). Live-tællingen bruger dog serverens modtagetid.

## C. Story- og use case-tekst, der ikke passer til trufne beslutninger

- **ID-39** siger, at "aggregerede heatmapdata" slettes. Koden sletter historik (antal pr. event og
  zone) og sletter desuden hele eventet med zoner 24 måneder efter, det sluttede. Det blev besluttet
  2026-12-01, men storyen er ikke opdateret.
- **ID-37** og **UC6** siger "afspille heatmappet". Historik gemmer antal, ikke celler (§1.4), så der
  er intet heatmap at afspille.
- **UC4** siger "besked, når en zone er *over* sin kapacitet", mens ID-27 siger ved 90 %.
- **UC5** og epic ID-9 siger "ser et heatmap" (samme sag som ID-17).
- **UC2** lister ID-20, selvom ID-20 handler om arrangørens overblik og ikke om at dele position
  (det hører under UC5).

## D. Stemmer med koden

ID-13, 14, 18, 21, 23, 25, 26, 28, 29, 33, 35, 36, 38 og 40 (50 m-filteret virker, før der tælles,
både live og i historik), plus ID-16 og ID-41 bortset fra punkterne ovenfor.
