// ============================================================
//  SÅDAN VIRKER TYPST (kort)
//  Overskrifter:  = Kapitel   == Afsnit   === Underafsnit
//  Nyt afsnit:    en tom linje.  *fed*  _kursiv_  `kode`
//  Note til gruppen: skriv XXX i teksten (vises gult).
//
//  Henvis til en overskrift: sæt et label efter den og skriv @label
//    == Metoder <metoder>
//    Som beskrevet i @metoder ...      -> "afsnit 4.2"
//
//  Billede med billedtekst (læg filen i ../billeder/):
//    #figure(
//      image("../billeder/navn.svg"),
//      caption: [Tekst under billedet.],
//    ) <fig:navn>
//    Se @fig:navn ...                  -> "Figur 3.1"
//
//  Kilde: tilføj den i ../kilder.bib og skriv @nøgle
//    ... ifølge @larman2004            -> "(Larman, 2004)"
//
//  Labels skal være unikke i rapporten og skrives uden æ/ø/å.
//  Flere eksempler (tabel, kode) står i rapporter/README.md.
// ============================================================

= Diskussion <diskussion>

Diskussionen vurderer systemet mod problemformuleringen, kravene og de valg, der er truffet undervejs.
Kravene vurderes i @casens-krav og @opfyldelse-nfr, og de kendte begrænsninger samles i @begraensninger.
Derefter diskuteres to spørgsmål fra analysen i @crowd-control og @pseudonymitet: hvad systemet egentlig er til, og hvor anonyme deltagernes data er.

== Opfyldelse af casens krav <casens-krav>

Problemformuleringen spørger, hvordan et kontrol- og oversigtspanel kan understøtte arrangørens beslutninger i akutte situationer og ved efterfølgende planlægning, samtidig med at deltagernes positionsdata beskyttes (@indledning).
Systemet svarer på de tre dele sådan:

- *Akutte situationer:* Active Event viser antal deltagere i eventet og i hver zone, opdateret hvert 3. sekund, og zoner på 90~% af kapaciteten eller derover markeres med farve og tekst.
- *Planlægning:* History viser antallet på et valgt tidspunkt og dagens højeste antal pr. zone, så arrangøren kan se, hvor og hvornår der var trængsel.
- *Databeskyttelse:* kun antal deltagere gemmes, og de slettes efter 24 måneder (@pseudonymitet).

Alle 29 user stories er implementeret, og en gennemgang af koden mod acceptkriterierne fandt én afvigelse.
I ID-31 skal kodeordet skiftes, før resten af dashboardet kan bruges, men systemet viser i stedet en påmindelse, indtil det er skiftet.
Afvigelsen er et bevidst valg, og acceptkriteriet bør omformuleres.
Administrér event er opfyldt helt: events kan oprettes, redigeres, vises i en liste og slettes, og en ændring når ingestion-serveren uden genstart (ID-23).

Som nævnt i @ikke-funktionelle-krav er ikke alle acceptkriterier målbare.
ID-26 kræver fx, at en ny zone vises "straks", og ID-27, at en zone over kapaciteten markeres "tydeligt".
ID-27 er gjort målbart af NFR-U3 og NFR-P4, men for ID-26 siger kravet ikke, hvad "straks" er, selvom zonen i praksis vises ved næste snapshot inden for 3 sekunder.
Systemet opfylder altså casen, men nogle stories er godkendt ud fra et skøn frem for en måling.

== Opfyldelse af ikke-funktionelle krav <opfyldelse-nfr>

@tab:nfr-opfyldelse viser, hvordan de 18 ikke-funktionelle krav fra @tab:nfr er efterprøvet, og fire af dem er ikke målt.
NFR-P1 holdes med god margen, da den stationære pc klarede ca. ni gange kravet (@belastningstest).
Kravene om arkitekturen holdes af byggesystemet: projektreferencer i C\# og Maven-moduler i Java gør, at domænet ikke kan bygges, hvis det afhænger af et framework (NFR-S1).
Positionskøen i RabbitMQ er holdbar, og beskederne er persistente (NFR-R1), og dashboardets SignalR-forbindelse genopretter sig selv (NFR-R3).
NFR-S4 er kun delvist opfyldt, fordi CI kører ved pull requests og ved push til hovedgrenen, ikke ved hvert push.

#figure(
  table(
    columns: (auto, 1fr),
    table.header([Efterprøvet ved], [Krav]),
    [Automatiske tests], [NFR-U3 (`ZoneStatusTests`, `CapacityBadgesTests`), NFR-R2 (`SyncActiveEventsServiceTest`), NFR-S3 og NFR-IF1 (kontrakttests), NFR-L2 (`DeleteExpiredHistoryServiceTests`)],
    [Belastningstest], [NFR-P1],
    [Systemtest], [NFR-P3 (testcase 11 i @tab:systemtest-opret-event), NFR-L1],
    [Byggesystem og gennemgang], [NFR-S1, NFR-S2, NFR-S4, NFR-D1, NFR-R1, NFR-R3],
    [Ikke målt], [NFR-U1, NFR-U2, NFR-P2, NFR-P4],
  ),
  caption: [Efterprøvning af de ikke-funktionelle krav.],
) <tab:nfr-opfyldelse>

Processing-serveren sender et snapshot hvert 3. sekund, så designet giver plads til de 10 sekunder i NFR-P2 og NFR-P4, men tiden fra en position sendes, til den vises, er ikke målt, og ved ca. 3.650 positioner pr. sekund kom dashboardet nogle sekunder bagud.
NFR-U1 og NFR-U2 om mobil-appens skærmbredde og status er ikke testet systematisk.

== Begrænsninger og udviklingspotentiale <begraensninger>

Følgende begrænsninger er kendt:

- *Deling uden formål:* mobil-appen sender videre, når deltageren er uden for eventets område, eller eventet er slettet. Ingestion-serveren afviser positionerne (422), men appen stopper ikke.
- *Omdøbte events:* snapshottet (version 1) har ikke eventets ID, så en åben side ignorerer snapshots fra et kørende event, der omdøbes, indtil siden genindlæses.
- *Telefonens ur:* tidskontrollen bruger positionens tidspunkt fra telefonen, ikke serverens ur.
- *Én ingestion-server:* rate limiting ligger i hukommelsen, og hver position koster fire SQL-opslag i event-db, hvilket var flaskehalsen på den bærbare (@belastningstest).
- *Live antal i hukommelsen:* processing-serveren holder de seneste positioner i hukommelsen, så antallene starter fra 0 efter en genstart.
- *HTTP:* dashboardet og processing-serverens API kører over HTTP i udviklingsmiljøerne, og kun mobil-appen kører over HTTPS.

Ingen af begrænsningerne forhindrer use-casen Administrér event, og de fleste kan løses uden at ændre arkitekturen.
Omdøbningen kræver en ny version af snapshottet, men fordi kontrakterne er versionerede, kan den indføres uden at bryde den gamle.
Forslag til løsninger står i @anbefalinger.

== Crowd Control vs. Crowd Management <crowd-control>

Roskilde Festival skelner med John J. Fruins definitioner mellem _crowd management_, systematisk planlægning af og tilsyn med menneskemængders bevægelse, og _crowd control_, begrænsning af gruppers adfærd (Bilag B).
Systemet hedder CrowdControl, men det styrer ikke deltagernes adfærd: det viser arrangøren, hvor mange der er hvor, og gemmer historik til planlægning.
Det er derfor et redskab til crowd management, og navnet er strengt taget misvisende, da det blev valgt, før skellet var kendt.

Systemet erstatter heller ikke vagterne.
Det kan vise, at en zone er ved at blive fuld, men det er stadig mennesker på stedet, der vurderer situationen og handler.
Smukfest pegede på, at et system ikke må være mere komplekst, end mennesker kan nå at opfatte og handle på (Bilag B).
Det taler for valget af antal pr. zone frem for et heatmap (ID-17): et tal og en farve kan aflæses på et øjeblik, mens et heatmap skal fortolkes.

Systemet er altså et crowd management-redskab, og det passer til problemformuleringen, som handler om at understøtte arrangørens beslutninger, ikke om at styre deltagerne.

== Pseudonymitet vs. Anonymitet <pseudonymitet>

GDPR skelner mellem pseudonyme og anonyme data @gdpr2016.
Pseudonyme data kan føres tilbage til en person med ekstra oplysninger og er derfor stadig personoplysninger, mens anonyme data ikke kan og falder uden for forordningen.

Mobil-appen sender positioner med et tilfældigt `sessionId`, som browseren laver ved samtykket og sletter, når delingen stopper, så positionerne er pseudonyme.
Processing-serveren holder kun hver deltagers seneste position i hukommelsen i op til to sendeintervaller, og `sessionId` gemmes aldrig.
Det eneste, der gemmes, er antal deltagere pr. event og zone, som er anonymt og slettes efter 24 måneder.
Samtykketeksten kalder også selv session-ID'et pseudonymt og kun det sammentalte antal anonymt, så den ikke lover mere, end systemet holder.

Der er dog svage punkter:

- Positioner med samme `sessionId` kan i princippet afsløre en person, fx hvor vedkommende opholder sig længe, så længe delingen varer.
- Positionskøen er holdbar for at opfylde NFR-R1, så positioner kan ligge på RabbitMQ's disk, indtil processing-serveren har behandlet dem. Her trækker pålidelighed og dataminimering i hver sin retning.
- Serverne ser telefonens IP-adresse, som gør det lettere at føre positionerne tilbage til en person.
- Appen sender positioner uden for området og efter sletning (@begraensninger), selvom 14 af 54 i spørgeskemaet lagde vægt på, at positionen kun sendes på eventets område (Bilag C).

Systemet er altså pseudonymt, mens der indsamles, og anonymt i det, der gemmes.
Anonymitet var det hyppigste svar i spørgeskemaet på, hvad der er vigtigst ved indsamling af positionsdata (26 af 54), så forskellen skal forklares tydeligt for deltagerne, og de svage punkter bør lukkes, før systemet tages i brug.

== Samlet vurdering <samlet-vurdering>

Systemet løser casen: arrangøren får live antal pr. zone til akutte situationer og historik til planlægning, og kun anonyme antal gemmes.
Manglerne i forhold til kravene er få: én afvigelse i ID-31 og fire ikke-funktionelle krav, der ikke er målt.
De største svagheder er ikke brud på kravene, men at appen sender positioner uden formål, og at enkelte acceptkriterier ikke er målbare.
De behandles som næste skridt i @anbefalinger.