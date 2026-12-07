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

= Projektopstart <projektopstart>

Dette kapitel reflekterer over opstartsfasen af projektet og de første grundlæggende byggesten, som det videre arbejde hviler på.
Projektopstarten strakte sig fra gruppedannelsen over idéudviklingen til projektbeskrivelsen, og den har lagt både den faglige retning og den fælles forståelse af, hvilket problem vi ville løse.

Kapitlet følger den rækkefølge, opstarten forløb i.
Først beskrives, hvordan casen opstod, og hvorfor vi valgte den (@casen), og derefter arbejdet med projektbeskrivelsen og problemformuleringen (@projektbeskrivelse).
Herefter præsenteres den teori og de etiske overvejelser, der har ligget til grund for projektet, særligt i forhold til, at systemet indsamler deltagernes positionsdata (@teori-etik).
Det leder videre til det undersøgende forarbejde, hvor interviews med festivalarrangører og en spørgeskemaundersøgelse dannede grundlag for vores personaer (@undersoegende-forarbejde).
Til sidst samles der op i en samlet refleksion over opstartsfasen (@samlet-refleksion-projektopstart).

== Casen <casen>

Idéen til projektet opstod gennem en brainstorm, hvor et gruppemedlem fortalte om sine erfaringer med trængsel på festivaler.
Oplevelsen af at stå i en tæt menneskemængde uden overblik gav anledning til en diskussion om, hvorvidt arrangøren selv havde et bedre overblik end deltagerne.
Det blev udgangspunktet for vores case: et system, hvor deltagere frivilligt deler deres position, og hvor arrangøren får et live overblik over, hvor mange deltagere der befinder sig i eventets forskellige zoner.
At festivaler går igen som eksempel gennem projektet, skyldes netop denne oprindelse, selvom systemet lige så vel kan anvendes til koncerter, sportsbegivenheder og andre store events.

Vi overvejede ikke for alvor andre idéer.
Casen fangede hele gruppen fra starten, og da vi fremlagde den for vores vejleder, blev den godkendt med kommentaren: "_Jeg synes det lyder meget ambitiøst; men ellers er det et fint projekt, som I gerne må arbejde videre med._" (Bilag D).
Refleksivt set kunne en mere systematisk sammenligning af flere idéer have styrket begrundelsen for valget, men den fælles begejstring for casen har til gengæld givet et stærkt ejerskab og en motivation, som har båret projektet.

Valget af casen var samtidig et bevidst fagligt valg.
Semesterprojektets formål og krav er at udvikle og dokumentere et distribueret system, og vi ledte derfor efter et problem, der naturligt krævede et heterogent system frem for et system, hvor distributionen blev tilføjet for kravets skyld.
Det gør vores case, fordi den består af flere selvstændige dele med hver deres ansvar: en mobil-webapp, hvor deltageren giver samtykke og deler sin position, en server i Java, der modtager og validerer positionerne, en server i C\#, der behandler dem, og et dashboard, hvor arrangøren følger eventet på et kort.
Delene kommunikerer gennem flere netværksprotokoller, herunder REST over HTTP, beskeder gennem en beskedkø med AMQP (RabbitMQ) og realtidsopdateringer over WebSocket (SignalR), og hver server ejer sin egen database - dette blev præsenteret med et C2 diagram der skulle godkendes af vores vejleder (Bilag E).
Casen dækker dermed mange af de emner, vi har arbejdet med i semestrets kurser, og har givet os en bred faglighed at arbejde med.

Vejlederens kommentar om, at projektet var ambitiøst, tog vi til os som en opmærksomhed snarere end en advarsel.
Et system med så mange dele stiller krav til, at arkitekturen er velovervejet, og at vi kan argumentere for valgene mellem de forskellige tekniske løsninger, frem for at vælge dem, fordi de er nye og spændende.
Det betød i praksis, at vi tidligt måtte prioritere, hvad systemet skulle kunne først, og hvordan de enkelte dele kunne udvikles parallelt uden at vente på hinanden.

Samlet set har casen givet os et projekt, der både har en personlig forankring i en konkret oplevelse og en faglig bredde, som har udfordret os på tværs af hele semestrets pensum.
Samtidig rækker casen ud over det tekniske, fordi den handler om deltagernes sikkerhed på store events og om, hvordan deres positionsdata håndteres, hvilket har givet os et holistisk blik på projektet og omverdenen, som vi uddyber i @teori-etik.

== Projektbeskrivelse <projektbeskrivelse>

Med casen på plads gik vi i gang med projektbeskrivelsen, som skulle omsætte idéen til et afgrænset problem (Bilag F).
Arbejdet bestod især af at beskrive problemfeltet, formulere en problemformulering og vurdere de risici, der kunne true projektet, og det er disse tre dele, afsnittet reflekterer over.

Problemfeltet tog udgangspunkt i, at store events samler mange mennesker på et afgrænset område, og at tidligere ulykker i menneskemængder viser, hvad det kan koste, når arrangøren mangler overblik.
Samtidig stod det tidligt klart, at positionsdata er persondata, og at et system som vores derfor ikke kun er et teknisk spørgsmål, men også et spørgsmål om deltagernes samtykke og privatliv.
Det endte med følgende problemformulering:

#quote(block: true)[
  _Hvilke udfordringer er der forbundet med at skabe realtidsoverblik over persontæthed til store events, og hvordan kan et kontrol- og oversigtspanel understøtte arrangørens beslutninger både i akutte situationer og ved efterfølgende optimering af pladsen, samtidig med at der stilles krav til beskyttelse af deltagernes positionsdata?_
]

Problemformuleringen blev uddybet med fire underspørgsmål om arrangørernes behov, om hvordan frivilligt delte positioner kan blive til et visuelt overblik, om balancen mellem databeskyttelse og præcision, og om hvad der gør panelet intuitivt i både normale situationer og nødsituationer (Bilag F).

Problemformuleringen tog et par omgange, før vi var tilfredse med den.
Det sværeste var ikke at finde det, vi ville undersøge, men at gøre spørgsmålet snævert nok.
Casen rummer mange interessante retninger, og de første udkast forsøgte at favne for mange af dem på én gang, fra sikkerhed og evakuering til indretning af pladsen og deltagernes privatliv.
Hver omgang handlede derfor om at skære fra og samle spørgsmålet om arrangørens overblik og beskyttelsen af deltagernes data.
Refleksivt set kan man stadig se spor af den brede start i den endelige formulering, som dækker både akutte situationer og efterfølgende optimering af pladsen.
Det er to forskellige behov, der i systemet bliver til henholdsvis et live overblik og en historik, og det har gjort projektet større, end en snævrere formulering ville have gjort.

Problemformuleringen har til gengæld vist sig robust over for de ændringer, projektet har gennemgået.
Undervejs ændrede vi f.eks. det visuelle overblik fra et heatmap med prikker til antal deltagere pr. zone, men fordi problemformuleringen spørger efter et _retvisende og anvendeligt_ overblik frem for en bestemt visualisering, kunne ændringen rummes inden for den samme ramme.
Det har vist os værdien af at formulere problemet ud fra behovet frem for ud fra løsningen.

I projektbeskrivelsen vurderede vi også fire risici ud fra sandsynlighed og konsekvens: tab af data, mangel på relevante personer at interviewe, at vores arbejdsform ikke blev fulgt konsekvent, og at manglende struktur i projektets faser kunne give forsinkelser.
Ingen af dem indtraf.
Den risiko, vi var mest bekymrede for i forhold til vores undersøgelser, var at mangle nogen at interviewe, og her virkede risikoreduktionen, fordi vi kontaktede bredt og endte med flere skriftlige interviews med festivalarrangører og over 50 svar på vores spørgeskema (@undersoegende-forarbejde).
Refleksivt set var risikovurderingen dog præget af risici i processen frem for i produktet.
C2-diagrammet viste allerede i opstarten, hvor mange dele og protokoller systemet ville bestå af (@casen), men risici som et for stort omfang eller problemer med at få delene til at tale sammen kom ikke med i risikovurderingen, selvom det er dér, et distribueret system typisk er mest sårbart.
At de ikke blev et problem, skyldes snarere den måde, vi indrettede arbejdet på, end at vi havde forudset dem, hvilket vi vender tilbage til i XXX (henvisning til Metoder).

Projektbeskrivelsen indeholdt også en tidsplan, men den viste sig hurtigt at være for grov, og vi erstattede den senere med en mere detaljeret plan, som beskrives i XXX (henvisning til Fremdrift).

Samlet set har projektbeskrivelsen givet projektet en fælles retning og et problem, som hele gruppen kunne stå inde for.
Processen med problemformuleringen lærte os, at det at afgrænse er lige så vigtigt som at finde et godt problem, og risikovurderingen viste os, at vi med fordel kunne have tænkt de tekniske risici med fra starten.

== Teori & etik <teori-etik>

Fordi CrowdControl handler om menneskers sikkerhed og samtidig indsamler deres positioner, har teori og etik ikke kun været en ramme om projektet, men noget, der har påvirket både vores undersøgelser og selve systemet.
Afsnittet præsenterer først den teori, vi har brugt til at se projektet i et bredere perspektiv, herunder FN's Verdensmål (@teori).
Derefter diskuteres de etiske overvejelser ved at indsamle positionsdata, både i vores egne undersøgelser og i det system, vi har udviklet (@etik).

=== Teori <teori>

Til at se projektet i et bredere perspektiv end det tekniske har vi brugt _triple bottom line_, som vi har arbejdet med i undervisningen.
Triple bottom line er en bæredygtighedsramme, der vurderer en løsning ud fra tre dimensioner: _people_, _planet_ og _profit_, hvor den sidste også kaldes _prosperity_ @jonker-ibm-tbl.
Pointen er, at en løsning ikke kun skal vurderes på sin økonomiske værdi, men også på, hvad den betyder for de mennesker, den berører, og for miljøet.

I vores projekt har _people_ været den centrale dimension, og den har haft to sider.
Den ene side er, at vi med systemet gerne vil beskytte mennesker: arrangøren skal have et overblik, der kan understøtte beslutninger om at sende personale derhen, hvor der er trængsel, så deltagerne er mere sikre.
Den anden side er, at overblikket bygger på deltagernes egne positioner, og at de derfor også skal beskyttes mod den måde, deres data bliver brugt på.
Det er netop i spændingen mellem de to sider, at projektets etiske spørgsmål opstår, og det har gjort GDPR og databrug til et gennemgående tema i projektet, som vi uddyber i @etik.

_Planet_ er den dimension, hvor vores bidrag er mindst direkte.
Den kommer især til udtryk i, at historikken skal kunne bruges til at indrette pladsen bedre ved næste event, og i, at systemet kun indsamler og gemmer det nødvendige: mobilen sender kun sin position med det interval, arrangøren har valgt for eventet, og der gemmes kun antal deltagere frem for alle positioner.
Refleksivt set er det dog en sidegevinst af vores fokus på deltagernes data snarere end et bevidst miljøvalg, og _prosperity_ har vi kun berørt indirekte gennem arrangørens drift.
Modellen har altså i praksis fungeret som et redskab til at holde fokus på _people_ frem for som en ligevægtig vurdering af alle tre dimensioner.

Triple bottom line hænger tæt sammen med FN's Verdensmål.
Vores case knytter sig især til mål 11 om bæredygtige byer og lokalsamfund, hvor delmål 11.7 handler om adgang til sikre og inkluderende offentlige rum @verdensmaal-11, og mål 3 om sundhed og trivsel @verdensmaal-3, fordi trængsel på store events i værste fald kan føre til ulykker.
Verdensmålene har givet os et sprog for, hvorfor projektet er relevant ud over semesterets tekniske krav, men vi er også bevidste om, at et studieprojekt som vores kun kan være et lille bidrag til dem.

=== Etik <etik>

Systemet bygger på, at deltagere deler deres position, og positionsdata er persondata.
Vi har derfor brugt de fire videnskabsetiske principper, respekt for autonomi, at gøre godt, ikke at skade og retfærdighed @videnskabsetik-principper, til at diskutere, hvordan vi kan indsamle data på en måde, som deltagerne kan have tillid til.

Principperne har først og fremmest påvirket vores egne undersøgelser.
Vi interviewede sikkerhedsansvarlige fra Smukfest og Roskilde Festival skriftligt over mail, så de selv kunne bestemme, hvad de ville svare på, og begge gav lov til, at vi nævner dem i rapporten (Bilag H).
Smukfest gav samtidig lov til at bruge svarene på betingelse af, at materialet slettes efter projektet, hvilket vi har noteret og vil overholde.
Et spørgeskema delte vi i flere opslag på Facebook, hvor vi bad om hjælp og kort beskrev, hvad vi lavede, og vi spurgte ikke efter navne, så vi kunne holde alle svar anonyme. (Bilag G).

Vi respondenterne spørgsmål om selve dataindsamlingen, fordi vi ikke ville gå ud fra, at de var trygge ved den.
Af de 53, der svarede, var 29 villige eller meget villige til at dele anonyme positionsdata, 15 var lidt eller nogenlunde villige, og 7 var slet ikke villige (Bilag G).
Det viser, at der er en betydelig interesse, men også, at tilliden ikke kan tages for givet.
Det samme pegede interviewet med Roskilde Festival på: deltagerne vil formentlig acceptere at dele deres position, men kun hvis de har tillid til, at data ikke bruges til at overvåge dem som enkeltpersoner (Bilag H).

Principperne har også formet systemet, og her har databeskyttelsesforordningen (GDPR) været den konkrete ramme @gdpr2016.
Vi har forsøgt at bygge databeskyttelsen ind i systemet fra starten, såkaldt _privacy by design_, frem for at tilføje den til sidst.
Respekten for deltagerens autonomi kommer til udtryk i, at deling kun sker efter et aktivt samtykke, at deltageren får at vide, hvilke data der indsamles, og hvor længe de opbevares, før de giver samtykke, og at deling kan stoppes med én knap.
Princippet om ikke at skade kommer til udtryk i dataminimering: positionerne sendes med et tilfældigt session-ID, som aldrig gemmes, de rå positioner gemmes aldrig, og det eneste, der gemmes, er antal deltagere pr. event og zone, som slettes automatisk efter 24 måneder.
Delingen stopper også af sig selv, når eventet slutter.

Spørgeskemaet bekræftede, at det var de rigtige ting at fokusere på.
Anonymitet og sikker dataopbevaring var de hyppigste svar på, hvad der er vigtigst, når positionsdata indsamles, valgt af 26 ud af 54 hver, efterfulgt af klarhed om, hvad data bruges til (16), og at positionen kun sendes, mens man er på eventets område (14) (Bilag G).
Refleksivt set er netop det sidste et punkt, hvor systemet endnu ikke lever helt op til forventningen.
Forlader en deltager eventets område uden at stoppe delingen, bliver mobilen ved med at sende sin position, som serveren afviser og ikke gemmer.
Data går altså ikke videre, men positionen forlader stadig telefonen uden et formål.
Det har lært os, at privacy by design ikke er opfyldt, fordi principperne står i kravene, men først, når hver situation i systemet er tænkt igennem.

Princippet om retfærdighed rejser et spørgsmål, vi ikke kan løse teknisk.
Overblikket bygger kun på de deltagere, der vælger at dele, og ud fra spørgeskemaet må vi forvente, at en del ikke vil.
Det er rigtigt, at ingen skal presses til at dele for at deltage, men det betyder også, at tallene på dashboardet er et udsnit og ikke hele mængden, hvilket arrangøren skal være bevidst om, når de træffer beslutninger på baggrund af dem.

Samlet set har teorien givet os et blik for, at projektet handler om mennesker før teknik, og etikken har haft en konkret betydning for både vores undersøgelser og systemets krav.
Samtidig viser manglerne i spørgeskemaets samtykke og de åbne spørgsmål om deling uden for området og om et overblik, der kun bygger på dem, der deler, at etiske overvejelser ikke er noget, man gør færdig i opstarten, men noget, der skal følge med gennem hele projektet.

== Undersøgende forarbejde <undersoegende-forarbejde>

For at systemet skulle bygge på de behov, arrangører og deltagere faktisk har, og ikke kun på vores egne antagelser, lavede vi et undersøgende forarbejde, inden kravene blev endeligt fastlagte.
Forarbejdet bestod af skriftlige interviews med flere festivaler og en spørgeskemaundersøgelse blandt deltagere, og resultaterne blev samlet i tre personaer.
Afsnittet beskriver først vores valg af interviewform (@interviewform), derefter selve dataindsamlingen (@dataindsamling) og til sidst, hvordan personaerne blev til, og hvad de har betydet for systemet (@personaer).

=== Valg af interviewform <interviewform>

Interviews kan groft inddeles i tre former alt efter, hvor fastlagte spørgsmålene er @nngroup-interviews.
I det strukturerede interview stilles de samme spørgsmål i samme rækkefølge til alle, hvilket gør svarene lette at sammenligne, men giver lidt plads til at forfølge noget uventet.
I det semistrukturerede interview arbejder man ud fra en interviewguide med emner og spørgsmål, men kan stille opfølgende spørgsmål og ændre rækkefølgen undervejs.
Det ustrukturerede interview minder mest om en samtale, hvor intervieweren kun har få eller ingen forberedte spørgsmål, og hvor respondenten i højere grad sætter retningen.

Vi valgte overvejende den strukturerede form til både interviews og spørgeskema.
Interviewene med festivalerne foregik skriftligt over mail med de samme spørgsmål, inddelt i temaer om arrangementet, trængsel og flow i dag, hvad de gør i dag, og vores idé (Bilag H).
Det var et bevidst valg, fordi de sikkerhedsansvarlige på store festivaler har travlt, og en skriftlig henvendelse gjorde det muligt for dem at svare, når det passede dem.
Samtidig gav den strukturerede form os svar, der kunne sammenlignes på tværs af flere festivaler, og som var dokumenteret fra starten.
Spørgeskemaet var ligeledes struktureret med faste svarmuligheder, suppleret af enkelte åbne spørgsmål om deltagernes udfordringer, og hvad de gør, når det bliver for tætpakket (Bilag G).

=== Dataindsamling <dataindsamling>

Vi kontaktede sikkerhedsansvarlige hos Smukfest og Roskilde Festival, som begge svarede grundigt og gav lov til, at vi nævner dem i rapporten (Bilag H).
Svarene gav os et indblik i, hvordan store festivaler allerede arbejder med trængsel, bl.a. med kameraovervågning, tælleanlæg og flowpersonale, og at de arbejder forebyggende, fordi man ikke kan flytte tusindvis af mennesker, når trængslen først er opstået.

To pointer fra interviewene har haft særlig betydning for projektet.
Den første var Roskilde Festivals skelnen mellem _crowd management_, som handler om systematisk planlægning af og tilsyn med menneskemængders bevægelse, og _crowd control_, som handler om at begrænse gruppers adfærd (Bilag H).
Selvom vores system hedder CrowdControl, er det i praksis et redskab til crowd management, fordi det giver arrangøren overblik og grundlag for planlægning frem for at styre deltagernes adfærd.
Refleksivt set havde vi valgt navnet, før vi kendte forskellen, og det viser, at forarbejdet ikke kun gav os svar på vores spørgsmål, men også udfordrede den måde, vi selv forstod casen på.
Den anden pointe var Smukfests råd om, at det eneste, der ikke flytter sig med teknologien, er menneskers evne til at nå at opfatte, fortolke og handle på det, systemerne viser, og at kompleksiteten i et system derfor skal afspejle dem, der skal bruge det (Bilag H).

Refleksivt set viste den strukturerede form også sine begrænsninger.
Fordi spørgsmålene lå fast, kunne vi ikke stille opfølgende spørgsmål.
Et semistruktureret interview havde givet os mulighed for at gå i dybden med netop de svar, der overraskede os, som skellet mellem crowd management og crowd control, og ideelt  ville vi i dag kombinere den skriftlige form med en kort opfølgende samtale.

Spørgeskemaet delte vi i opslag på Facebook og fik 56 besvarelser (Bilag G).
Det gav os hurtigt mange svar, men også en skæv fordeling.
Af de 50 respondenter, der oplyste deres alder, var 31 på 35 år eller derover, mange kom fra Horsens- og Skanderborg-området, og et flertal havde deltaget som frivillige (hovedsageligt på baggrund af Facebook-grupperne vores opslag blev delt i).
Det afspejler snarere vores egne netværk og det lokale festivalmiljø end det typiske festivalpublikum, og resultaterne kan derfor ikke generaliseres til alle deltagere.
Vi har forsøgt at tage højde for det ved at dele deltagerne op i to aldersgrupper i stedet for at lægge alle svar sammen, så de yngre deltageres svar ikke druknede i flertallet.

=== Personaer <personaer>

Resultaterne blev samlet i tre fiktive personaer: en arrangør og to deltagere (Bilag I).
Selve personaerne og analysen af dem præsenteres i projektrapporten, mens vi her fokuserer på, hvordan de blev til, og hvad de har betydet for projektet.

Arrangørpersonaen bygger på de to interviews og er en ansvarlig for sikkerhed og crowd management, der arbejder forebyggende og har brug for et overblik, der kan aflæses på få sekunder, samt historiske data til at planlægge indretningen af pladsen.
Deltagerne blev delt i to personaer, fordi svarene viste en tydelig forskel mellem aldersgrupperne.
Blandt de yngre respondenter følte 8 ud af 16 sig ofte utilpas i trængslen mod 6 ud af 31 blandt de ældre, og hvor de yngre ofte bliver i mængden for ikke at gå glip af noget, trækker de ældre sig typisk væk eller tager hjem.
Til gengæld var de to grupper enige om, hvad der er vigtigst, når positionsdata indsamles: anonymitet, sikker opbevaring og klarhed om, hvad data bruges til.

Personaerne blev grundlaget for de to aktører i vores user stories, _Arrangør_ og _Deltager_, og de har påvirket systemet på flere konkrete punkter.
Deltagerpersonaernes krav til anonymitet, kontrol over delingen og lavt batteriforbrug blev til kravene om aktivt samtykke, en stop-knap og et sendeinterval, som arrangøren fastsætter pr. event (@etik).
Arrangørpersonaens behov for historiske data blev til kravet om historik.
Undervejs ændrede vi desuden dashboardet fra et heatmap med prikker til antal deltagere pr. zone, fordi et konkret tal gav bedre mening i lyset af usikkerheden i positionerne, og fordi det er mere anonymt for den enkelte deltager.
Ændringen kom ikke direkte fra forarbejdet, men den ligger i tråd med både deltagernes ønske om anonymitet og arrangørens behov for et overblik, der kan aflæses hurtigt.

Refleksivt set har personaerne også vist os, hvor systemet ikke rækker.
Den yngre deltagerpersona ønsker et live-kort over trængsel og vejvisning til den hurtigste rute, men vores problemformulering retter sig mod arrangøren, og deltageren bruger derfor kun systemet til at give samtykke og dele sin position.
Arrangørpersonaen ønsker at kunne måle densitet i personer pr. m², hvilket kræver en præcision, som frivilligt delte positioner fra en del af deltagerne ikke kan give.
Personaerne har altså ikke kun gjort os klogere på, hvad vi skulle bygge, men også tvunget os til at være bevidste om, hvad vi valgte ikke at bygge, og hvorfor.

Samlet set har det undersøgende forarbejde givet projektet et grundlag i virkelige behov, og interviewene med to af landets største festivaler har givet os en indsigt, vi ikke kunne have fået på anden vis.
Samtidig har den strukturerede form og spørgeskemaets skæve fordeling lært os, at måden, data indsamles på, har lige så stor betydning for resultatet som de spørgsmål, man stiller.

== Samlet refleksion <samlet-refleksion-projektopstart>

Projektopstarten har givet os et stærkt fundament for det videre arbejde.
Casen udsprang af en konkret oplevelse og fangede hele gruppen fra starten, problemformuleringen gav en fælles retning, og interviewene med to af landets største festivaler og over 50 svar fra deltagere gav projektet et grundlag i virkelige behov frem for vores egne antagelser.
Samtidig har teori og etik betydet, at deltagernes data og tillid har været et krav til systemet fra begyndelsen og ikke noget, der blev tilføjet til sidst.

Ser vi kritisk på opstarten, går det dog igen, at vi ofte valgte det, der føltes rigtigt eller var praktisk, frem for det, der var mest systematisk.
Vi sammenlignede ikke flere idéer, før vi valgte casen, risikovurderingen tog kun højde for risici i processen og ikke i det tekniske, og den skriftlige interviewform gav ikke plads til opfølgende spørgsmål.
Ingen af valgene har skadet projektet, men det skyldes i flere tilfælde snarere held og gruppens engagement end vores fremgangsmåde.

Hvis vi skulle starte forfra, ville vi derfor fastholde den fælles begejstring for casen og forarbejdet med rigtige brugere, men supplere dem med en mere bevidst metode: en kort sammenligning af idéer, en risikovurdering, der også dækker de tekniske risici i et distribueret system, og en opfølgende samtale efter de skriftlige interviews.

Den vigtigste læring fra opstarten er måske, at forarbejdet ikke kun skal bekræfte idéen, men også udfordre den.
Det var netop de svar, vi ikke havde forventet, som skellet mellem crowd management og crowd control og rådet om, at et system ikke må være mere komplekst, end mennesker kan nå at handle på, der gav os mest.
Med det fundament gik vi videre til selve udførelsen af projektet, som beskrives i @projektudfoerelse.
