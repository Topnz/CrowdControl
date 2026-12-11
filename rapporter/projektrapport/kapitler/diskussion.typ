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

XXX Note: Kort intro: diskussionen vurderer systemet mod casen, kravene og de valg, der er truffet, med opret event som eksempel, hvor det giver mening.

== Opfyldelse af casens krav <casens-krav>

XXX Note: Alle 29 user stories er implementeret og stemmer med koden (`afvigelser-user-stories.md`) med én afvigelse: ID-31's AC2, hvor kodeordsskiftet ikke låser resten af dashboardet.
Administrér event er fuldt opfyldt: opret, redigér, liste og slet, og ændringer når ingestion-serveren uden genstart.
Vend tilbage til problemformuleringen: giver systemet arrangøren overblik i akutte situationer og til planlægning (historik), og beskytter det deltagernes data?

== Begrænsninger og udviklingspotentiale <begraensninger>

XXX Note: Mobil-appen bliver ved med at sende, når eventet er slettet, eller deltageren er uden for området; ingestion-serveren afviser positionerne (422), men deltageren får ingen grund til at stoppe.
Omdøbes et kørende event, ignorerer en åben side snapshots, indtil den genindlæses, fordi snapshottet ikke har eventets ID (v1).
Tidskontrollen stoler på telefonens ur, rate limiting ligger i hukommelsen (én ingestion-instans), og ingestion-serveren laver fire SQL-opslag pr. position.
Dashboard og API kører over HTTP i udviklingsmiljøerne; kun mobil-appen kører over HTTPS.

== Opfyldelse af ikke-funktionelle krav <opfyldelse-nfr>

XXX Note: Gå de 18 krav i @tab:nfr igennem: hvilke er verificeret, og hvordan (systemtest, unit-tests, belastningstest eller gennemgang).
NFR-P3 (30 sekunder) hører til opret event og verificeres i systemtesten.
NFR-P1 (10.000 deltagere ved 30 sekunder, ca. 333 positioner pr. sekund) sammenlignes med belastningstesten.
Vær ærlig om krav, der ikke er målt, fx NFR-U1 (skærmbredde) og NFR-U2 (2 sekunder), hvis de ikke testes.

== Crowd Control vs. Crowd Management <crowd-control>

XXX Note: Roskilde Festival skelner med John J. Fruins definitioner mellem crowd management, systematisk planlægning af og tilsyn med menneskemængders bevægelse, og crowd control, begrænsning af gruppers adfærd (Bilag XXX).
Diskutér, at systemet hedder CrowdControl, men i praksis er et redskab til crowd management: det giver arrangøren overblik over antal pr. zone og historik til planlægning, men styrer ikke deltagernes adfærd.
Diskutér også, hvad systemet ikke kan erstatte: vagterne og deres vurdering på stedet.
Brug rådet fra interviewet om, at et system ikke må være mere komplekst, end mennesker kan nå at opfatte og handle på; det forklarer valget af antal pr. zone frem for et heatmap (ID-17).
Tag stilling til, om navnet er misvisende, og overvej at finde Fruins egen tekst til `kilder.bib`.

== Pseudonymitet vs. Anonymitet <pseudonymitet>

XXX Note: Forklar forskellen efter GDPR: pseudonyme data kan stadig føres tilbage til en person og er derfor personoplysninger, mens anonyme data ikke kan og falder uden for forordningen.
Mobil-appen sender positioner med et tilfældigt `sessionId`, altså pseudonymt; positionerne lever kun i processing-serverens hukommelse, mens der tælles, og `sessionId` gemmes aldrig.
Det eneste, der gemmes, er antal deltagere pr. event og zone over tid, hvilket er anonymt, og historikken slettes efter 24 måneder.
Diskutér de svage punkter: en serie positioner med samme `sessionId` kan i princippet afsløre en person (fx hvor vedkommende overnatter), serverne kan se telefonens IP-adresse, og appen bliver ved med at sende uden for området og efter et event er slettet.
Kobl til spørgeskemaet, hvor anonymitet var den højest prioriterede bekymring (26 af 54).

== Samlet vurdering <samlet-vurdering>

XXX Note: Saml op: systemet løser casen inden for projektets rammer, arkitekturen holder, og de vigtigste svagheder er nævnt ovenfor.
Skeln mellem mangler i forhold til kravene (få) og naturlige næste skridt, som behandles i Anbefalinger.
