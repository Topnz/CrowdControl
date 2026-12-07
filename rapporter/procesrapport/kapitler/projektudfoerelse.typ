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

= Projektudførelse <projektudfoerelse>

Dette kapitel reflekterer over, hvordan vi har udført projektet, med fokus på fremdrift, de metoder og værktøjer, vi har anvendt, samt de faglige og sociale læringspunkter, projektet har givet os.

Projektperioden har haft to vidt forskellige faser.
I den første fase havde vi én fast projektdag om ugen ved siden af semestrets øvrige undervisning, mens vi i de sidste uger arbejdede på projektet på fuld tid.
Det har stillet krav til, at vores metoder både kunne bære et langsomt forløb med lange pauser mellem projektdagene og et intensivt forløb, hvor mange dele af systemet blev udviklet parallelt.
Her har vi kunnet bygge videre på erfaringerne fra sidste semester, hvor Unified Process og Scrum også dannede rammen om arbejdet, men et distribueret system med flere servere, sprog og databaser har udfordret os på nye måder.

Overordnet har vi fulgt en fast struktur gennem hele projektet.
Unified Process har dannet den overordnede ramme om projektets faser, mens Scrum har styret det daglige arbejde i sprints, understøttet af Balsamiq til at skitsere dashboardet, Jira til at holde styr på opgaverne og Git og GitHub til versionsstyring.

Kapitlet bevæger sig fra projektets forløb over de metoder, der har båret det, til det, vi har lært af det.
Først beskrives projektets fremdrift, og hvordan tempoet ændrede sig undervejs (@fremdrift).
Derefter reflekteres der over de anvendte metoder og værktøjer: Unified Process (@unified-process), Scrum (@scrum), Balsamiq (@balsamiq), Jira (@jira) og Git og GitHub (@git-github).
Til sidst samles der op på de faglige og sociale læringspunkter, projektet har givet os (@projekt-laeringspunkter).

== Fremdrift <fremdrift>

Projektets fremdrift har været styret af en fast Scrum-rytme gennem hele perioden, men tempoet har ændret sig markant fra den første fase med én projektdag om ugen i uge 43 til 48, til den sidste fase fra uge 49, hvor vi arbejdede på fuld tid frem til afleveringen den 18. december.

Ligesom på sidste semester fulgte vi Scrum som styringsværktøj fra projektperiodens start.
Hver projektdag begyndte kl. 9:10 med et Daily Scrum, hvor alle fortalte, hvad de havde arbejdet på, og efterfølgende hvad de havde fokus på den pågældende dag.
Da vi sad fysisk samlet på alle projektdage, var meget af det, der normalt deles til et Daily Scrum, allerede kendt af gruppen.
Mødet havde alligevel en klar funktion, fordi det gav et fast fælles startpunkt på dagen og plads til at samle op på afhængigheder mellem opgaverne, som i et system med så mange dele let kunne blive overset i løbet af dagen.
Opgaverne til hvert sprint blev oprettet i Jira og knyttet til de enkelte user stories, hvilket vi beskriver nærmere i @jira.

Tidsplanen i projektbeskrivelsen viste sig hurtigt at være for grov (@projektbeskrivelse), og vi erstattede den derfor med en detaljeret sprinttidsplan med et fast dagsprogram (@fig:scrum-tidsplan).
I den første fase strakte sprint 1 og 2 sig hver over tre onsdage, mens sprintene fra uge 49 blev afkortet til tre arbejdsdage, så vi i alt nåede syv sprints.
Hvert sprint sluttede med review og retrospektiv om formiddagen efterfulgt af planlægningen af det næste sprint om eftermiddagen samme dag, så der ikke opstod dødtid mellem sprintene, og weekenderne var markeret som frivilligt arbejde.

#figure(
  image("../billeder/scrum_tidsplan.png", width: 100%),
  caption: [Sprinttidsplan for projektperioden med Daily Scrum, review, retrospektiv og planlægning for alle syv sprints (Bilag J).],
) <fig:scrum-tidsplan>

At tidsplanen var bygget op omkring sprints frem for omkring faser og afleveringer, gjorde den til et redskab, vi faktisk brugte i hverdagen.
Den fortalte os ikke kun, hvornår noget skulle være færdigt, men også hvordan den enkelte dag var struktureret, og den faste rytme blev især værdifuld, da vi gik på fuld tid.

For at følge fremdriften brugte vi, som på sidste semester, et burnup chart udarbejdet på baggrund af data fra Jira.
Det viser den akkumulerede mængde afsluttede user stories opgjort i timer over sprintenes arbejdsdage, sammenholdt med en trendlinje for den forventede lineære fremdrift (@fig:burnup).

#figure(
  image("../billeder/WIP_burnup_chart.png", width: 100%),
  caption: [Sprint burnup chart over afsluttede user stories opgjort i timer pr. arbejdsdag. Datapunkterne (orange) viser den faktiske fremdrift, mens trendlinjen (blå) viser den forventede lineære fremdrift. Udarbejdet i Excel på baggrund af data fra Jira (Bilag J).XXX],
) <fig:burnup>

Kurven er trappeformet, fordi en user story først tæller med, når den er helt færdig, og flere stories ofte blev færdige samtidig ved slutningen af et sprint.
I de første sprints ligger fremdriften under trendlinjen.
Det skyldes dels, at vi kun havde én projektdag om ugen, hvor en del af dagen gik med at finde tilbage til, hvor vi slap, og dels, at meget af arbejdet i den periode var de fælles kontrakter mellem systemets dele, arkitekturen og opsætningen af de enkelte servere.
Det arbejde afsluttede ikke i sig selv nogen user stories, men det er ikke et udtryk for manglende fremdrift.
Det var en investering i et fundament, der gjorde det muligt at udvikle systemets dele parallelt, da vi gik på fuld tid, og kurven indhentede da også trendlinjen kort efter skiftet.
Det samme mønster ses i vores versionsstyring, hvor aktiviteten var lav gennem november og steg kraftigt fra uge 49, hvor vi på enkelte dage lavede over 50 commits.

Refleksivt set viser forløbet, at vi har kunnet bruge vores erfaringer fra sidste semester, hvor den faste Scrum-rytme også var det, der bar fremdriften.
Samtidig var den første fase en udfordring, fordi én projektdag om ugen gav en anden rytme end de sammenhængende sprints, vi havde til sidst.
Havde vi i den periode brugt projektdagene mere målrettet på at afslutte små, hele user stories ved siden af fundamentet, kunne vi have fået en jævnere fremdrift og et tidligere billede af, om planen holdt.
Det høje tempo i de sidste uger betød også, at meget arbejde blev lavet på kort tid af den enkelte, hvilket øgede risikoen for, at viden samlede sig hos få, som vi beskriver i @individuelle-bidrag.

Samlet set vurderer vi, at den tætte fysiske tilstedeværelse, den faste Scrum-rytme og en tidsplan bygget op omkring sprints har haft stor positiv betydning for vores fremdrift.
Den daglige opsamling sikrede, at ingen opgaver stod stille uden, at det blev opdaget, og at vi løbende havde et fælles billede af, hvor projektet befandt sig, også i den intensive slutfase.

== Metoder <metoder>

I dette afsnit reflekteres der over de metoder og værktøjer, vi har anvendt i projektets udførelse.
Ligesom på sidste semester har vi arbejdet inden for rammen af Unified Process kombineret med Scrum som styringsværktøj, og derudover har vi brugt Balsamiq til at skitsere dashboardet, Jira til at styre vores sprints og Git og GitHub til versionsstyring.

=== Unified Process <unified-process>

Unified Process (UP) har fungeret som den overordnede ramme for projektets faser (@fig:unified-process).
Modellen viser, hvordan vægten mellem disciplinerne forskydes gennem faserne _inception_, _elaboration_, _construction_ og _transition_, og at alle discipliner er i spil i hver iteration, blot i forskellig grad @wikipedia-up.

#figure(
  image("../billeder/unified_process.png", width: 100%),
  caption: [Iterative Development: Unified Process-modellen over disciplinerne og deres vægt i de fire faser @wikipedia-up.],
) <fig:unified-process>

Inception-fasen faldt sammen med projektopstarten, hvor projektbeskrivelsen, problemformuleringen og det undersøgende forarbejde gav os en forståelse af problemet og de centrale krav (@projektopstart).
I elaboration-fasen, som svarede til de første sprints med én projektdag om ugen, gik en stor del af tiden med krav, analyse og design: user stories og use cases, systemets arkitektur beskrevet med C4-modellen og de fælles kontrakter mellem systemets dele - og vigtigst af alt den tekniske kerne infrastruktur der skulle fremvises.
Det afspejler modellens kurver, hvor disse discipliner topper tidligt, og det gav os et fælles billede af systemets dele og deres kommunikation, før vi for alvor begyndte at implementere.

Med overgangen til fuld tid i uge 49 gik vi ind i construction-fasen, og arbejdet skiftede markant mod implementering og test.
Her oplevede vi den største forskel fra sidste semester.
Dengang fulgte vi faserne i en overvejende fremadrettet bevægelse, hvor analyse og design var afsluttet, før implementeringen begyndte.
I dette semester arbejdede vi mere iterativt, fordi hver user story fik sine egne opgaver til analyse, design, implementering og test, f.eks. et systemsekvensdiagram, et sekvensdiagram og tests til den enkelte story (@fig:jira-board).
Analyse og design fortsatte altså gennem hele construction-fasen, som modellen også viser, og diagrammerne blev opdateret, når koden ændrede sig.
Det var nødvendigt i et distribueret system, hvor en ændring i én del ofte påvirker kontrakterne og dermed de andre dele, men det betød også, at en story først var færdig, når både kode, tests og diagrammer passede sammen.

Testdisciplinen fulgte modellen tættere end sidste semester, hvor de dybdegående tests blev lavet til sidst.
I dette semester blev unit- og integrationstests skrevet sammen med koden og lavet parallelt ved hver ændring, og systemtests blev skrevet til de enkelte stories, når de var færdige.
Til at teste hele systemet under realistiske forhold udviklede vi desuden en simulator, der lader et stort antal deltagere dele deres position på samme tid.

Transition-fasen fik ligesom sidste semester en anden karakter, da vi ikke havde en ekstern kunde at overdrage systemet til.
I stedet brugte vi fasen på test, finpudsning og dokumentation samt proces- og projektrapporten.

Refleksivt set har UP været en god ramme for projektet, og modellens forskudte discipliner afspejler vores faktiske arbejde mere præcist end sidste semester.
Den iterative arbejdsform har dog en pris, fordi det kræver disciplin at holde diagrammer og kode i overensstemmelse, og vi har flere gange måttet bruge tid på at rette diagrammer, der ikke længere passede til koden.

=== Scrum <scrum>

Scrum har været vores arbejdsstruktur i det daglige arbejde, og vi gennemførte i alt syv sprints med Sprint Planning, Daily Scrums og afsluttende Sprint Review og Sprint Retrospective @scrumguide2020.
Rollerne som Scrum Master og Product Owner blev fordelt fra projektets start (@gruppearbejde), og møderne er dokumenteret i referater (Bilag B).

Sprint Planning blev brugt til at gennemgå product backloggen og vælge de user stories, der skulle med i sprintet.
Product Owner havde ansvaret for at prioritere backloggen, mens Scrum Master faciliterede mødet og sikrede, at opgaverne blev brudt ned og fordelt.
Fordi systemet består af flere selvstændige dele, var en vigtig del af planlægningen at finde stories, der kunne udvikles parallelt uden at vente på hinanden, og her gjorde de fælles kontrakter mellem delene det muligt at arbejde på hver sin side af en grænseflade samtidig.

Sprint Review skulle give os mulighed for at vurdere det færdige arbejde op imod de enkelte user stories' acceptkriterier.
I praksis udviklede vi en fælles forståelse af, at en story først var færdig, når koden var gennemgået og godkendt, tests og diagrammer var på plads, og den var testet mod acceptkriterierne i en systemtest.

En udfordring viste sig i, at Scrum-disciplinen ikke altid blev holdt.
En user story om kapacitet på zoner blev påbegyndt og færdiggjort, før den var en del af et sprint, fordi den lå i naturlig forlængelse af arbejdet med zoner, og fordi der var tid til den.
Selve resultatet var godt, men arbejdet gik uden om Sprint Planning.
Det har lært os, at en fast rytme ikke er nok i sig selv, og at det også kræver disciplin at lade være med at lave det, der ikke er planlagt, selv når det føles som det rigtige at gøre.

Sprint Retrospective var ligesom sidste semester det møde, der havde størst betydning for samarbejdet, og her blev de forslag, der var størst enighed om, omsat til konkrete handlinger.
Nogle handlede om arbejdsmiljøet.
Da vi gik på fuld tid, sad vi mange timer i små grupperum, hvor det blev varmt og luften dårlig, og efter et retrospektiv sørgede vi for større lokaler, hvilket gjorde de lange dage mere holdbare.
Andre handlede om selve planlægningen.
I de første sprints på fuld tid oplevede vi, at vi kunne nå mere, end vi havde regnet med, og vi øgede derfor omfanget af de senere sprints fra omkring 90 til 105 timer.
Det viser, at retrospektivet ikke kun var en snak om, hvordan vi havde det, men et sted, hvor vi justerede både rammerne og vores estimater ud fra erfaring.

Refleksivt set har Scrum givet os en disciplin, der har haft betydning for både kvaliteten af produktet og processen, og den faste rytme betød, at vi sjældent var i tvivl om, hvad der skulle ske, og hvornår.
Rytmen var dog sværere at holde i den første fase, hvor der gik en uge mellem projektdagene, og hvor et sprint på tre onsdage strakte sig over næsten tre uger.
Her mistede Daily Scrum og de korte sprints noget af deres funktion, fordi der var langt mellem møderne, og meget kunne nå at ændre sig i mellemtiden.

=== Balsamiq <balsamiq>

Til at skitsere dashboardet brugte vi Balsamiq, hvor vi samlede alle dashboardets skærmbilleder på én fælles tavle (Bilag K) @balsamiq-wireframes.
Hvor vi sidste semester brugte Figma, valgte vi i dette semester Balsamiq, fordi dets bevidst skitseagtige udtryk holder fokus på indhold og struktur frem for farver og detaljer, hvilket passede til, at vi først og fremmest skulle blive enige om, hvad arrangøren skulle kunne se og gøre.

#figure(
  image("../billeder/balsamiq_active_event.png", width: 100%),
  caption: [Skitse af dashboardets side for et aktivt event med zoner, kapacitet og antal deltagere, lavet i Balsamiq (Bilag K).],
) <fig:balsamiq>

Skitserne blev målet for det færdige dashboard, og siderne i dashboardet følger skitsernes skærmbilleder, også ned til teksterne på knapper og overskrifter (@fig:balsamiq).
Ligesom med Figma sidste semester var den største styrke det fælles ejerskab til designet.
Alle kunne se, hvordan dashboardet skulle se ud, og diskutere til- og fravalg, inden der blev skrevet kode, hvilket mindskede misforståelser, særligt fordi dashboardet blev udviklet sideløbende med den server, det henter data fra.

Refleksivt set viste skitserne sig dog også at være et øjebliksbillede.
Skitsen af et aktivt event viser f.eks. deltagerne som prikker på kortet, men undervejs valgte vi at vise antal deltagere pr. zone i stedet (@personaer), og her måtte vi bevidst afvige fra skitsen.
Det har lært os, at en skitse er et fælles udgangspunkt og ikke en kontrakt, og at den bør opdateres, når vi træffer beslutninger, der ændrer den.

=== Jira <jira>

Jira har været vores primære værktøj til at styre sprintene, og vi brugte det fuldt ud fra projektets første dag @atlassian-jira.
User stories blev samlet under epics, der svarer til systemets use cases, og i hvert sprint blev de valgte stories brudt ned i konkrete opgaver, som kunne tildeles, opdateres og flyttes, efterhånden som arbejdet skred frem (@fig:jira-board).

#figure(
  image("../billeder/jira_board_sprint_5.png", width: 100%),
  caption: [Udsnit af Jira-boardet fra sprint 5 for en user story om login. Opgaverne er fordelt i kolonnerne "To Do", "In Progress", "In Review" og "Done" og omfatter både implementering, diagrammer og tests.],
) <fig:jira-board>

Udsnittet viser, hvordan en user story om login er brudt ned i opgaver, der dækker hele vejen fra analyse og design over implementering til test.
Det gav os et overblik over, hvem der arbejdede på hvad, og hvad der manglede, før en story var færdig, og kolonnen "In Review" sikrede, at ingen opgave blev flyttet til "Done", før den var vist til en anden (@git-github).

Vi oplevede, ligesom sidste semester, Jira som et aktivt og nyttigt værktøj.
I den sidste fase, hvor mange opgaver på tværs af systemets dele var i gang samtidig, gav det os et fælles overblik over afhængigheder og prioriteringer.
I den første fase havde det en anden, men lige så vigtig funktion: fordi der gik en uge mellem projektdagene, var boardet det sted, hvor vi kunne se, hvor vi slap, og det gjorde det lettere at komme i gang igen.
Refleksivt set var det en styrke, at vi brugte Jira konsekvent fra starten, fordi værktøjet først for alvor giver værdi, når alle kan stole på, at det afspejler det faktiske arbejde.

=== Git og GitHub <git-github>

Til versionsstyring har vi brugt Git med et fælles repository på GitHub, hvor alle systemets dele ligger samlet, sammen med de fælles kontrakter mellem dem, diagrammerne og rapporterne.
Det betød, at en ændring i en kontrakt og de ændringer i serverne og dashboardet, den krævede, kunne laves og gennemgås samlet.

Vi arbejdede med en fast arbejdsgang, hvor hver user story blev udviklet på sin egen gren ud fra hovedgrenen og flettet tilbage gennem en pull request, der nævnte den story, den hørte til.
I praksis foregik gennemgangen dog oftest mundtligt, når vi sad sammen, og kun få pull requests blev godkendt formelt på GitHub, før forfatteren selv flettede dem ind.
Ved hver ændring byggede og testede GitHub automatisk de dele af systemet, ændringen berørte, og gennem projektet har vi flettet omkring 100 pull requests ind fordelt på omkring 500 commits XXX.

Arbejdsgangen har haft betydning for både kvaliteten og samarbejdet.
Den automatiske bygning og test betød, at fejl blev opdaget, før de nåede hovedgrenen, og gennemgangen af hinandens pull requests var en af de vigtigste måder, vi delte viden på tværs af systemets dele (@individuelle-bidrag).

Refleksivt set måtte vi dog lære arbejdsgangen undervejs.
Tidligt i projektet byggede vi grene oven på hinanden, så en pull request blev flettet ind i en anden gren i stedet for hovedgrenen, og ændringerne derfor ikke kom med, hvor vi troede.
Det lærte os at holde hver story på sin egen gren direkte ud fra hovedgrenen, hvilket har gjort historikken lettere at følge og ændringerne lettere at gennemgå.
Den uformelle gennemgang passede til, at vi sad samlet, men den efterlader ikke noget spor, og vi kan derfor ikke dokumentere, at alle ændringer er set af mere end én person.
I et fremtidigt projekt ville vi kræve en godkendelse på GitHub, før en pull request kan flettes ind, så kvalitetskontrollen ikke afhænger af, at vi husker den.
Samtidig har vi været pragmatiske, hvor arbejdsgangen ikke gav værdi: rapporterne skrives direkte på hovedgrenen, fordi en pull request for hver tekstændring gav mere besvær end kvalitet.

== Projektets læringspunkter <projekt-laeringspunkter>

=== Faglige læringspunkter <faglige-laeringspunkter>

=== Sociale læringspunkter <sociale-laeringspunkter>
