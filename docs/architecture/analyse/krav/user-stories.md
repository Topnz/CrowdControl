ID-5 Håndtér samtykke & privatliv
•	ID-14. Som Deltager, ønsker jeg aktivt at skulle give samtykke, før min position deles, så jeg selv bestemmer over mine data.
o	Beskrivelse: Mobil-appen viser en samtykke-knap. Geolocation API kaldes og positioner sendes først, når deltageren har trykket på knappen. Uden samtykke sendes ingen data.
o	Acceptkriterier: Appen viser en samtykke-knap. Geolocation API kaldes ikke, før der er trykket på knappen. Positionsdata sendes først efter samtykke. Uden samtykke sendes ingen data.
•	ID-15. Som Deltager, ønsker jeg at få at vide, hvilke data der indsamles og hvor længe de gemmes, før jeg giver samtykke, så mit samtykke er informeret.
o	Beskrivelse: Samtykkesiden forklarer kort, at kun position (koordinater, nøjagtighed og tidspunkt), eventets ID og et pseudonymt session-ID sendes, hvad data bruges til, og hvor længe de gemmes. Teksten står over samtykke-knappen.
o	Acceptkriterier: Siden forklarer, hvilke data der indsamles, og hvad de bruges til. Siden oplyser, at kun position (koordinater, nøjagtighed og tidspunkt), eventets ID og et pseudonymt session-ID sendes. Siden oplyser, hvor længe data gemmes. Teksten står over samtykke-knappen.
•	ID-18. Som Deltager, ønsker jeg at kunne stoppe delingen, så jeg kan trække mit samtykke til delingen af mine data tilbage.
o	Beskrivelse: En stop-knap afbryder positionsdelingen med det samme og sletter session-ID'et i browseren. Der sendes ikke flere positioner, før deltageren giver samtykke igen.
o	Acceptkriterier: Stop-knappen stopper delingen med det samme. Session-ID'et slettes i browseren. Der sendes ikke flere positioner, før deltageren giver samtykke igen.
•	ID-21. Som Deltager, ønsker jeg at delinger stopper automatisk, når eventet slutter, så min position ikke deles unødvendigt.
o	Beskrivelse: Appen kender eventets sluttid og stopper selv delingen, når den er nået, også selvom deltageren ikke har trykket stop.
o	Acceptkriterier: Appen kender eventets sluttid. Delingen stopper automatisk, når eventet slutter, også uden at deltageren har trukket sit samtykke tilbage.
•	ID-22. Som Deltager, ønsker jeg at kunne se, om min position bliver delt lige nu, så jeg ved, hvornår jeg bidrager.
o	Beskrivelse: Appen viser en tydelig status ("Starter deling …" / "Deler position" / "Deler ikke"), der opdateres, når delingen starter, stoppes eller fejler. "Deler position" vises, så længe appen sender positioner, også når serveren ikke tæller dem med (fx uden for eventets område); en besked siger da hvorfor. "Deler ikke" vises, når delingen er stoppet, eller når der ikke kan læses eller sendes en position.
o	Acceptkriterier: Appen viser status "Starter deling …", "Deler position" eller "Deler ikke". "Deler position" vises, så længe appen sender positioner, også når serveren ikke tæller dem med. "Deler ikke" vises, når delingen er stoppet, eller når der ikke kan læses eller sendes en position. Status opdateres, når delingen starter, stopper eller fejler.
ID-6 Del position
•	ID-16. Som Deltager, ønsker jeg at dele min position pseudonymt, så jeg bidrager til arrangørens visuelle overblik over deres event, uden at jeg kan identificeres.
o	Beskrivelse: Appen sender kun koordinater, nøjagtighed, tidspunkt, eventets ID og et tilfældigt session-ID. Der sendes og gemmes intet, der kan knyttes til en person, fx navn, IP-adresse eller device-ID.
o	Acceptkriterier: Appen sender kun koordinater, nøjagtighed, tidspunkt, eventets ID og et tilfældigt session-ID. Appen sender eller gemmer ingen oplysninger, der kan knyttes til en person (fx navn, IP-adresse eller device-ID).
•	ID-20. Som Arrangør, ønsker jeg at kunne se antal af deltagere i givne zoner, så det visuelle overblik, ikke bliver forurenet af irrelevante data.
o	Beskrivelse: Overblikket viser kun antal deltagere for de valgte zoner, og kun zoner, der hører til eventet, vises i overblikket.
o	Acceptkriterier: Der vises kun data for de valgte zoner. Kun zoner, der er relevante for eventet, vises i overblikket.
•	ID-28. Som Arrangør, ønsker jeg at én enhed ikke kan sende flere positioner end tilladt, så det visuelle overblik ikke kan manipuleres.
o	Beskrivelse: Ingestion-serveren begrænser, hvor mange positioner et session-ID må sende pr. tidsenhed. Positioner ud over grænsen afvises.
o	Acceptkriterier: Ingestion-serveren håndhæver en grænse for, hvor mange positioner et session-ID må sende pr. tidsenhed. Positioner ud over grænsen afvises.
•	ID-29. Som Arrangør, ønsker jeg at kunne bestemme, hvor ofte der bliver sendt/modtaget positionsdata fra deltagere, så det visuelle overblik ikke bliver forurenet af unødvendige data.
o	Beskrivelse: Arrangøren angiver sendeintervallet for et event i dashboardet. Mobil-appen henter intervallet og sender positioner i det tempo.
o	Acceptkriterier: Arrangøren kan angive sendeintervallet i dashboardet. Mobil-appen henter intervallet for eventet. Mobil-appen sender positioner i det angivne interval.
•	ID-40. Som Arrangør ønsker jeg, at positionsdataen indeholder nøjagtighed i meter, for at jeg korrekt kan vide, om de pågældende data falder inden for en zone, med en vis sandsynlighed, så jeg kan frasortere irrelevante data.
o	Beskrivelse: Hver position har en nøjagtighed i meter fra mobilens Geolocation API. Upræcise positioner frasorteres, før de tælles med, så en position kun tælles i en zone, når den med en vis sandsynlighed ligger der. Arrangøren ser kun samlede tal og aldrig data fra den enkelte enhed, som lovet på samtykkesiden.
o	Acceptkriterier: Positionsdata indeholder nøjagtighed i meter. Data og nøjagtighed for den enkelte enhed vises ikke for arrangøren; nøjagtigheden bruges kun til at frasortere upræcise positioner. Positioner med en nøjagtighed over 50 meter frasorteres og tælles ikke med i antallet for eventets område eller zonerne.
ID-7 Administrér event
•	ID-13. Som Arrangør, ønsker jeg at kunne oprette et event med navn, start- og sluttid og et område tegnet på et kort, så systemet ved, hvor og hvornår der skal indsamles data.
o	Beskrivelse: I dashboardet udfylder arrangøren navn, start- og sluttid og tegner eventets område som en polygon på et kort. Eventet gemmes og bliver kendt af ingestion-serveren.
o	Acceptkriterier: Arrangøren kan angive navn, starttid og sluttid. Sluttiden skal ligge i fremtiden. Arrangøren kan tegne eventets område som en polygon på et kort. Eventet gemmes. Ingestion-serveren kender eventet.
•	ID-23. Som Arrangør, ønsker jeg, at et event, jeg opretter eller redigerer, inden for 30 sekunder modtager positionsdata (hvis inden for givent tidsinterval), så jeg ikke skal vente på noget eller genstarte noget.
o	Beskrivelse: Når et event oprettes eller ændres, sendes ændringen automatisk til ingestion-serveren, som herefter accepterer positioner til eventet uden genstart.
o	Acceptkriterier: Ændringen sendes automatisk til ingestion-serveren. Ingestion-serveren accepterer positioner til eventet uden genstart. Eventet modtager positionsdata inden for 30 sekunder, hvis det er inden for tidsrummet.
•	ID-24. Som Arrangør, ønsker jeg at se en liste over kommende og aktive events, så jeg kan vælge, hvilket event jeg vil overvåge.
o	Beskrivelse: Dashboardet viser en liste over events, der ikke er afsluttet, i sidemenuen med navn og status (kommende/aktiv); tidsrummet vises, når musen holdes over eventet. Eventets side viser tidsrum og zoner. Et klik åbner eventets overblik.
o	Acceptkriterier: Dashboardet viser events, der ikke er afsluttet. Hvert event i listen viser navn og status (kommende eller aktiv). Tidsrum og zoner kan ses for hvert event. Et klik på et event åbner eventets overblik.
•	ID-33. Som Arrangør, ønsker jeg at kunne redigere et events navn, start- og sluttid, samt området, så jeg slipper for at slette og oprette på ny som alternativ.
o	Beskrivelse: Arrangøren kan åbne et eksisterende event og ændre navn, tidsrum og område. Ændringerne gemmes og slår igennem i ingestion-serveren.
o	Acceptkriterier: Arrangøren kan åbne et eksisterende event. Arrangøren kan ændre navn, tidsrum og område. Ændringerne gemmes og slår igennem i ingestion-serveren.
•	ID-35. Som Arrangør, ønsker jeg at kunne slette et event, så jeg kan fjerne aflyste eller fejloprettede events.
o	Beskrivelse: Arrangøren kan slette et event efter at have bekræftet det. Eventet forsvinder fra listen, og ingestion-serveren holder op med at modtage positioner til det.
o	Acceptkriterier: Arrangøren kan slette et event efter bekræftelse. Eventet fjernes fra listen. Ingestion-serveren holder op med at modtage positioner til det slettede event.
ID-8 Administrér zone
•	ID-25. Som Arrangør, ønsker jeg at kunne oprette zoner til mit event, så jeg kan holde styr på, hvor deltagere befinder sig i enkelte zoner.
o	Beskrivelse: Arrangøren tegner en eller flere navngivne zoner (fx "Bøgescenen Sektion A", "Kærligheden Sektion D") inden for eventets område på kortet.
o	Acceptkriterier: Arrangøren kan oprette en eller flere zoner til et event. Hver zone kan få et navn. Zonerne tegnes inden for eventets område på kortet.
•	ID-26. Som Arrangør, ønsker jeg at en zone jeg opretter, straks vises med antal deltagere i det visuelle overblik, så jeg ikke skal vente på noget eller genstarte noget.
o	Beskrivelse: En ny zone dukker op i det live overblik med det aktuelle antal deltagere, uden at siden eller serveren skal genstartes.
o	Acceptkriterier: En ny zone vises i det live overblik straks efter oprettelse. Overblikket viser det aktuelle antal deltagere i zonen. Siden skal ikke genindlæses, og serveren skal ikke genstartes.
•	ID-27. Som Arrangør, ønsker jeg at kunne sætte en maks. begrænsning på antallet af deltagere i en zone og blive underrettet, hvis antallet af deltagere rammer 90% af denne begrænsning, så jeg kan opdage farlige og undgå ophobninger.
o	Beskrivelse: Hver zone kan have en kapacitet. Når antallet af deltagere når 90 % af kapaciteten, markeres zonen, og sidemenuen viser ved eventet, hvor mange zoner der er på mindst 90 % af kapaciteten eller over den, så længe det varer, og zonen markeres tydeligt, når kapaciteten overskrides.
o	Acceptkriterier: En zone kan have en kapacitetsgrænse. Når antallet af deltagere overstiger kapaciteten, markeres zonen tydeligt. Når antallet når 90 % af kapaciteten, markeres zonen, og sidemenuen viser en vedvarende markering ved eventet, indtil antallet falder igen.
o	Note: Notifikationen er den gule cirkel ved eventet i sidebaren, med antallet af zoner på mindst 90 %; den ses på alle sider (besluttet 2026-12-09).
•	ID-34. Som Arrangør, ønsker jeg at kunne redigere zoner i mit event, så jeg kan rette en forkert tegnet zone eller ændre dens kapacitet.
o	Beskrivelse: Arrangøren kan ændre en zones navn, område og kapacitet. Overblikket bruger de nye værdier med det samme.
o	Acceptkriterier: Arrangøren kan ændre zonens navn, område og kapacitet. Overblikket bruger de nye værdier straks efter ændringen.
•	ID-36. Som Arrangør, ønsker jeg at kunne slette zoner fra mit event, så jeg kan fjerne zoner, der ikke længere er relevante.
o	Beskrivelse: Arrangøren kan slette en zone efter at have bekræftet det. Zonen forsvinder fra overblikket.
o	Acceptkriterier: Arrangøren kan slette en zone. Sletningen skal bekræftes. Efter sletning er zonen fjernet fra overblikket.
ID-9 Overvåg event
•	ID-17. Som Arrangør, ønsker jeg at kunne se de nuværende positionsdata i et visuelt overblik, så jeg for det enkelte event samt zoneopdelinger kan se, hvordan deltagermængder bevæger sig rundt.
o	Beskrivelse: Dashboardet viser antal deltagere i eventets område og pr. zone på kortet. Serveren samler positionerne i grid-celler. Det opdateres, hver gang der kommer nye data, uden at siden genindlæses.
o	Acceptkriterier: Positionsdata samles i grid-celler. Grid-data bruges til at vise antal deltagere i hele eventets område i dashboardet. Antal deltagere vises pr. zone. Dashboardet opdaterer sig selv, hver gang der kommer nye data, uden at siden genindlæses.
•	ID-41. Som Arrangør, ønsker jeg, at positionsdata, der ligger udenfor event-området og event-tidsrum, bliver slettet, så kun relevant data vil blive vist i det visuelle overblik.
o	Beskrivelse: Positioner uden for eventets område eller tidsrum frasorteres og indgår ikke i det visuelle overblik. Ingestion-serveren afviser dem, så de hverken sendes videre eller gemmes.
o	Acceptkriterier: Positionsdata uden for eventets område afvises og gemmes ikke. Positionsdata uden for eventets tidsrum (efter positionens tidspunkt) afvises og gemmes ikke. Kun relevante data vises i det visuelle overblik.
ID-10 Se historik
•	ID-37. Som Arrangør, ønsker jeg at kunne se antal deltagere i et event og dets zoner på et valgt tidspunkt, så jeg for det enkelte event samt dets zoner kan se, hvordan deltagermængder har bevæget sig rundt.
o	Beskrivelse: Systemet gemmer antal deltagere i eventet og hver zone én gang pr. sendeinterval, mens eventet kører, efter samme regel som det live overblik. Arrangøren vælger et event og derefter en dag, en time og et tidspunkt i timen (i trin af eventets sendeinterval). Kortet og zonelisten viser antal deltagere på det tidspunkt og det højeste antal på den valgte dag.
o	Acceptkriterier: Antal deltagere i eventet og hver zone gemmes én gang pr. sendeinterval, mens eventet kører. Arrangøren kan vælge et event og et tidspunkt med dag, time og tidspunkt i timen. Arrangøren kan se antal deltagere i eventet som helhed og i hver zone på det valgte tidspunkt, både på kortet og i en liste. Arrangøren kan se det højeste antal på den valgte dag for eventet og hver zone, og hvornår det blev nået.
•	ID-38. Som Arrangør, ønsker jeg at kunne tilgå en historik over allerede afholdte events, så jeg kan se tidligere events' informationer vedr. navn, start- og sluttid og et område tegnet på et kort.
o	Beskrivelse: Dashboardet har en liste over afsluttede events. Arrangøren kan åbne et event og se navn, tidsrum og område på kortet.
o	Acceptkriterier: Dashboardet viser en liste over afsluttede events. Arrangøren kan åbne et afsluttet event. Visningen viser navn, tidsrum og området tegnet på et kort.
•	ID-39. Som Arrangør, ønsker jeg at data automatisk bliver slettet efter 24 måneder, så jeg ikke behøver at lagre unødvendige data.
o	Beskrivelse: Systemet sletter automatisk historik (antal deltagere pr. event og zone), der er ældre end 24 måneder, og hele events, der sluttede for mere end 24 måneder siden, uden at arrangøren skal gøre noget.
o	Acceptkriterier: Historik ældre end 24 måneder slettes automatisk. Et event slettes helt 24 måneder efter, det sluttede. Arrangøren skal ikke gøre noget.
o	Note (fra Jira): Måske kan et snapshot gemmes til sammenligning over årene?
ID-11 Log ind & administrér konto
•	ID-19. Som Arrangør, ønsker jeg at kunne logge ind på en konto, så kun autoriserede personer har adgang til det visuelle overblik.
o	Beskrivelse: Dashboardet kræver login med brugernavn og kodeord. Systemet leveres med én præoprettet arrangørkonto. Uden login er der ingen adgang til dashboard eller API.
o	Acceptkriterier: Dashboardet kræver login. Systemet leveres med én præoprettet arrangørkonto. Uden login er der ingen adgang til dashboardet eller API'et.
o	Note: To kald kræver ikke login: POST /auth/login (man kan ikke være logget ind, før man logger ind) og GET /events/active, som ingestion-serveren henter de aktive events med ved opstart.
•	ID-30. Som Arrangør, ønsker jeg at kunne ændre kodeordet til min konto, så jeg kan beskytte min konto med mit eget personlige kodeord.
o	Beskrivelse: Når arrangøren er logget ind, kan vedkommende skifte kodeord ved at angive det nuværende og et nyt kodeord.
o	Acceptkriterier: Arrangøren skal være logget ind. Arrangøren kan skifte kodeord. Skiftet kræver det nuværende og et nyt kodeord.
•	ID-31. Som Arrangør, ønsker jeg at blive bedt om at ændre det udleverede kodeord ved første login, så kun jeg kender kodeordet til min konto.
o	Beskrivelse: Ved første login sendes arrangøren direkte til en side, hvor kodeordet skal skiftes, før resten af dashboardet kan bruges.
o	Acceptkriterier: Ved første login sendes arrangøren til en side for kodeordsskift. Kodeordet skal skiftes, før resten af dashboardet kan bruges.
•	ID-32. Som Arrangør, ønsker jeg at kunne logge ud af min konto, så uvedkommende ikke kan tilgå overblikket fra den computer, jeg har brugt.
o	Beskrivelse: En log ud-knap afslutter sessionen. Herefter kræver dashboardet login igen.
o	Acceptkriterier: Der er en log ud-knap. Et klik afslutter den aktuelle session. Efter log ud kræver dashboardet login igen.


Use cases
UC1 – Håndtér samtykke & privatliv (ID-5)
•	Aktør: Deltager
•	Summary: Deltageren åbner mobil-appen og kan læse, hvilke data der indsamles (position med nøjagtighed og tidspunkt, eventets ID og et pseudonymt session-ID), og at de gemmes i 24 måneder. Positionen deles først, når deltageren aktivt giver samtykke. Appen viser hele tiden, om positionen deles. Deltageren kan stoppe delingen når som helst, og den stopper automatisk, når eventet slutter.
•	Stories: ID-14, ID-15, ID-18, ID-21, ID-22
UC2 – Del position (ID-6)
•	Aktør: Deltager (primær), Arrangør (sekundær)
•	Summary: Når deltageren har givet samtykke, sender appen sin position pseudonymt i det interval, arrangøren har valgt for eventet. Ingestion-serveren tager kun imod positioner inden for et aktivt events område og tidsrum. Den afviser positioner fra en enhed, der sender oftere end tilladt. De godkendte positioner sendes videre til behandling.
•	Stories: ID-16, ID-20, ID-28, ID-29, ID-40
UC3 – Administrér event (ID-7)
•	Aktør: Arrangør
•	Summary: Arrangøren opretter et event med navn, start- og sluttid, sendeinterval og et område tegnet på et kort. Kommende og aktive events vises i en liste, hvor de kan redigeres eller slettes. Ændringer når ingestion-serveren inden for 30 sekunder, så positioner tages imod eller afvises uden genstart.
•	Stories: ID-13, ID-23, ID-24, ID-33, ID-35
UC4 – Administrér zone (ID-8)
•	Aktør: Arrangør
•	Summary: Arrangøren tegner navngivne zoner inden for et events område og kan give hver zone en maksimal kapacitet. Zoner kan redigeres og slettes. En ny zone vises med det samme i overblikket med antal deltagere. Arrangøren får besked, når en zone når 90 % af sin kapacitet, og zonen markeres, når den er over kapaciteten.
•	Stories: ID-25, ID-26, ID-27, ID-34, ID-36
UC5 – Overvåg event (ID-9)
•	Aktør: Arrangør
•	Summary: Arrangøren vælger et aktivt event og ser antal deltagere i eventets område og pr. zone på kortet. Overblikket opdateres løbende uden at genindlæse siden, så arrangøren kan se, hvordan mængderne bevæger sig, og opdage farlige ophobninger.
•	Stories: ID-17, ID-41
UC6 – Se historik (ID-10)
•	Aktør: Arrangør (primær), System (automatisk sletning)
•	Summary: Arrangøren kan åbne afsluttede events og se navn, tidsrum og område. For et valgt event og tidspunkt kan arrangøren se antal deltagere i eventet og dets zoner, og det højeste antal den dag, for at evaluere flowet. Systemet sletter automatisk historik, der er ældre end 24 måneder, og events, der sluttede for mere end 24 måneder siden.
•	Stories: ID-37, ID-38, ID-39
UC7 – Log ind & administrér konto (ID-11)
•	Aktør: Arrangør
•	Summary: Systemet leveres med én præoprettet arrangørkonto. Arrangøren logger ind for at få adgang til dashboardet og skal skifte det udleverede kodeord ved første login. Bagefter kan arrangøren selv ændre kodeordet og logge ud, så uvedkommende ikke får adgang fra den samme computer.
•	Note: Der er én arrangørkonto. Organizer:Accounts i koden kan rumme flere konti, men det er besluttet, at systemet kun har én.
•	Stories: ID-19, ID-30, ID-31, ID-32
