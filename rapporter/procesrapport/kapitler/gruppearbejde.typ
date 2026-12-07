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

= Gruppearbejde <gruppearbejde>

Dette kapitel fokuserer på gruppens samlede samarbejde gennem projektperioden med inddragelse af individuelle bidrag, personprofiler, konflikthåndtering samt en professionel tilgang til at arbejde sammen som team.

Gruppen har bestået af fire medlemmer, hvoraf tre har arbejdet sammen gennem både første og andet semester i SEP, mens det fjerde medlem var nyt i gruppen, men på forhånd kendte et af de øvrige medlemmer fra samme gymnasiumklasse.
Udgangspunktet var derfor en kerne med en indarbejdet arbejdsform og fælles erfaringer, som skulle rumme et nyt medlem med egne vaner og forventninger til samarbejdet.
Det har krævet, at vi ikke tog vores måde at arbejde på for givet, men at vi fælles skabte en ny måde at arbejde på, hvor alle i gruppen følte sig hjemme, hvilket går igen i flere af kapitlets afsnit.

Overordnet har gruppen fungeret som et tæt og velfungerende team.
Rollerne som Scrum Master og Product Owner blev fordelt fra projektets start, og vi har siddet fysisk samlet alle arbejdsdage.
Det har betydet, at vi løbende har haft føling med hinandens arbejde, og at samarbejdet er foregået på kryds og tværs af systemets dele - nogle gange i mindre konstellationer og andre gange individuelt, alt efter opgavens karakter.

Kapitlet bevæger sig fra et overordnet perspektiv til en mere detaljeret analyse af samarbejdet.
Først beskrives fordelingen af ansvar og bidrag (@individuelle-bidrag), og hvordan gruppens personprofiler har præget samarbejdet (@personprofiler).
Derefter analyseres, hvordan uenigheder er blevet håndteret (@konflikthaandtering), og hvordan vi har arbejdet professionelt med fokus på aktiv deltagelse og kendetegnene ved et velfungerende team (@professionel-tilgang).
Til sidst samles der op i en vurdering af gruppearbejdet som helhed (@samlet-vurdering-gruppearbejde).
Analysen tager udgangspunkt i konkrete situationer fra projektet og forholder sig både til det, der fungerede, og til det, vi kunne have gjort bedre.

== Individuelle bidrag <individuelle-bidrag>

I projektperioden har alle fire gruppemedlemmer bidraget aktivt og ligeværdigt gennem hele forløbet.
Vi har fordelt projektets områder mellem os som ansvarsområder med en tovholder, men tovholderrollen skal forstås som et udtryk for, hvem der bar det primære overblik og ansvar inden for et givent område, og ikke som en eksklusiv ejendomsret til opgaven.
Vi har bevidst forsøgt at arbejde på tværs af hele systemet, så alle i gruppen fik en ejerfornemmelse for alle dele af projektet og koden, og ikke kun for deres eget område.

Ét gruppemedlem havde fokus på design, særligt det visuelle udtryk og skitserne i Balsamiq, og stod for implementeringen af frontend i både mobil-appen og dashboardet.
Samme gruppemedlem arbejdede desuden med den grundlæggende infrastruktur i kommunikationen mellem systemets dele og med Java-delen.
Et andet gruppemedlem havde hovedansvaret for infrastrukturen, især i Java, for databaserne på både Java- og C\#-siden og for mange af kontrakterne, som systemets dele kommunikerer igennem.
Et tredje gruppemedlem var gruppens Product Owner og havde hovedansvaret for analysen, overblikket i Jira og kvalitetssikringen gennem test, og arbejdede samtidig med databaserne og dele af C\#.
Det fjerde gruppemedlem implementerede hovedsageligt C\#-delen med forretningslogikken og den matematik, der ligger bag at vise data på kortet, og arbejdede desuden med analysen.

På tværs af disse områder opstod der naturligt tætte koblinger, særligt mellem Java-delen, C\#-delen og kontrakterne imellem dem, som krævede løbende sparring og fælles beslutninger.
Her oplevede vi, at det at fastlægge kontrakterne mellem systemets dele tidligt gjorde det muligt at arbejde parallelt uden at vente på hinanden, fordi hver del kunne udvikles op imod en aftalt grænseflade.
Det betød også, at en ændring i en kontrakt aldrig var én persons beslutning, men noget, der skulle afstemmes med dem, det berørte.

Bagsiden af tydelige tovholderområder er, at viden kan samle sig hos den, der har skrevet koden.
Selvom vi arbejdede på tværs, var der dele af systemet, som nogle i gruppen kendte bedre end andre, og det mærkede vi især, når enkelte gruppemedlemmer arbejder selvstændigt uden altid at have hundrede procent afstemt deres arbejde med resten af gruppens medlemmer.
Det har vi forsøgt at modvirke ved at gennemgå hinandens pull requests - som blev gjort mundtligt, eller at forklare ændringer efter Daily Scrum, hvor vi derved sikrede at alle var med i ændringerne og de bagvedliggende overvejelser.

Ser man på ansvarsfordelingen gennem linsen af vores personprofiler, som beskrives nærmere i @personprofiler, giver fordelingen god mening.
Det er dog vigtigt at understrege, at ingen ansvarsområder blev fordelt på baggrund af personprofil; drivkraften var i højere grad faglig interesse og kompetence, og profilerne afspejler snarere en naturlig tendens end en bevidst tildeling.

== Personprofiler <personprofiler>

I gruppen har vi arbejdet med DISC-profiler for at opnå en bedre forståelse af hinandens arbejdsstil og præferencer i samarbejdet.
DISC opdeler overordnet adfærd i fire typer, rød, gul, grøn og blå, hvor hver farve har sine styrker på en god dag og sine faldgruber på en dårlig dag @trendmogensen.
Ved at samle vores individuelle profiler i en fælles model, et teamhjul, som vi har arbejdet med i SEP2-undervisningen, fik vi et visuelt overblik over, hvordan vi som gruppe er sammensat:

#figure(
  image("../billeder/DISC-profiler.png", width: 50%),
  caption: [Teamhjul med forbogstaver for gruppens medlemmer, placeret ud fra deres personlige DISC-personprofiltest (Bilag A).],
) <fig:disc>

@fig:disc viser, at gruppen består af én rød profil med fokus på drivkraft og resultater, én profil mellem rød og blå, der kombinerer kontrol med analytisk sans, samt to profiler mellem blå og grøn med fokus på struktur, grundighed og stabile relationer.
Gruppens tyngdepunkt ligger dermed i den blå del af modellen, trukket mod henholdsvis rød og grøn.
Vi har gennem projektet oplevet, at vi som mennesker passer bemærkelsesværdigt godt ind i vores farver, og at profilerne har kunnet forklare mange af de mønstre, vi har set i samarbejdet.

Vi brugte bevidst profilerne, da Scrum-rollerne skulle fordeles.
Rollen som Scrum Master gik til den røde profil, der på en god dag beskrives som målrettet, handlekraftig og resultatorienteret @trendmogensen, hvilket passer til en rolle, der skal holde tempoet i sprintene og sikre, at møderne bliver afholdt.
På en dårlig dag kan den røde profil dog opleves som dominerende og utålmodig @trendmogensen, hvilket står i kontrast til Scrum Masterens rolle som facilitator frem for leder, og det har derfor været et opmærksomhedspunkt i rollen.
Rollen som Product Owner gik til en blå/grøn profil, hvis metodiske og systematiske tilgang passer til at prioritere backloggen og vurdere user stories op imod deres acceptkriterier, mens den grønne, hensynsfulde side har gjort det naturligt at afvise en user story på en måde, der ikke opleves som kritik af den, der har lavet den.
Hele gruppen var enige om, at det var gode valg, og fordelingen af rollerne har ikke været til diskussion på noget tidspunkt i projektet.

Dette semester har vi arbejdet meget intensivt med lange arbejdsdage og et stort fokus på høj kvalitet, hvilket afspejler gruppens blå tyngdepunkt, der på en god dag er eksakt, disciplineret og detaljeorienteret @trendmogensen.
Bagsiden har været, at vi til tider har brugt for meget tid på minimale detaljer i forhold til den fremdrift, de skabte, hvilket svarer til den blå profils dårlige dag, hvor den kan opleves som langsom @trendmogensen.
Det blev især tydeligt for den røde profil, hvis fokus på resultater og fremdrift naturligt står i kontrast til den blå profils behov for, at tingene er gennemarbejdede og korrekte, før de betragtes som færdige @erikson2019.


Det er ligeledes værd at bemærke, at ingen i gruppen har gul som primær farve.
Den gule profil beskrives som idérig, entusiastisk og kontaktsøgende @trendmogensen, og dens fravær kan være med til at forklare, at vores fokus i højere grad har ligget på detaljer og kvalitet end på f.eks. at præsentere arbejdet udadtil, brainstorme nye idéer, eller at skabe energi på sene dage.

Vi er samtidig bevidste om, at DISC er en forenkling.
Profilerne bygger på en selvvurdering, og ifølge teorien indeholder vi ikke kun én farve, men mere eller mindre af alle farver, ligesom der hverken findes en rigtig eller en forkert personprofil @trendmogensen.
Vi har derfor brugt modellen som et fælles sprog til at forstå og tale om vores forskelle, og ikke som en fast kasse, den enkelte skulle passe ind i.

== Konflikthåndtering <konflikthaandtering>

I projektperioden har vi ikke oplevet konflikter i gruppen.
Det betyder ikke, at vi altid har været enige, men at vores uenigheder udelukkende har været af faglig karakter og er blevet håndteret som faglig sparring frem for som konflikter.
For at beskrive, hvor vores uenigheder har befundet sig, tager vi udgangspunkt i konflikttrappen, som viser, hvordan en uoverensstemmelse kan trappes op eller ned gennem syv trin @skoleforaeldre2017.

#figure(
  image("../billeder/konflikttrappen.png"),
  caption: [Konflikttrappen. Modellen viser syv trin, hvorpå en uoverensstemmelse enten kan trappes op (venstre side) eller ned (højre side) @skoleforaeldre2017.],
) <fig:konflikttrappen>

Som @fig:konflikttrappen viser, er trappens første trin en almindelig uoverensstemmelse, hvor parterne ikke vil det samme, mens det andet trin er personificering, hvor problemet ikke længere handler om sagen, men om personen bag @skoleforaeldre2017.
Vores uenigheder har konsekvent befundet sig på det første trin.
De har primært handlet om terminologi, om tekniske strukturvalg i systemet og om systemets visuelle udtryk, altså spørgsmål, hvor der naturligt kan være flere gyldige svar.

Det er værd at reflektere over, hvorfor uenighederne aldrig bevægede sig op ad trappen, for det skete ikke af sig selv.
En central årsag er, at vi har holdt diskussionerne på problemet og ikke på personen bag udsagnet.
Når vi så forskelligt på en løsning, brugte vi tiden på at forstå, hvorfor vi så tingene forskelligt, frem for at forsvare vores egen holdning.
Gennem den dialog fandt vi typisk frem til en fælles løsning, fordi det ene ståsted viste sig at være mere fagligt velbegrundet end det andet, og det var dermed argumenterne og ikke personerne, der afgjorde udfaldet.
Det svarer til trappens nedtrapning, hvor det første trin netop er at nå frem til konkrete aftaler @skoleforaeldre2017, og fordi vi aldrig nåede trin to, var der aldrig behov for at gå længere ned ad trappen end dertil.

Vi er samtidig bevidste om, at fraværet af konflikter ikke i sig selv er et kvalitetsstempel.
En gruppe med et blåt og grønt tyngdepunkt, som beskrevet i @personprofiler, kan have en tendens til at undgå konfrontation, og uenigheder, der aldrig bliver sagt højt, kan ligne enighed.
Vores vurdering er dog, at det ikke har været tilfældet hos os, netop fordi de faglige uenigheder løbende er blevet taget op og diskuteret åbent.
Når en løsning blev valgt, fordi den var fagligt bedst underbygget, var det samtidig vigtigt, at det var argumentet og ikke den mest erfarne i gruppen, der vandt, så alle fortsat følte sig trygge ved at byde ind.

Samlet set vurderer vi, at vores evne til at holde uenighederne på trappens laveste trin skyldes en fælles forståelse af, at faglig uenighed er en naturlig og konstruktiv del af et samarbejde, og at den bedste løsning findes ved at tale om sagen og ikke om personen.

== Professionel tilgang i gruppearbejdet <professionel-tilgang>

I projektet har vi arbejdet med en professionel tilgang, hvor personligt ansvar, engagement og et godt samarbejde har været gruppens fokuspunkter.
Afsnittet belyser tilgangen fra to vinkler.
Først ser vi på den enkeltes aktive deltagelse, både i form af fremmøde og i form af engagement i det daglige arbejde (@aktiv-deltagelse).
Derefter vurderer vi gruppen som helhed ud fra teorien om det velfungerende team, hvor både opgaven og det sociale fællesskab skal prioriteres for, at et team kan fungere over tid (@velfungerende-team).
Tilsammen tegner de to vinkler et billede af en gruppe, hvor den professionelle tilgang ikke har været noget, der skulle håndhæves udefra, men noget, der er kommet fra den enkelte.

=== Aktiv deltagelse <aktiv-deltagelse>

Alle gruppemedlemmer har deltaget aktivt gennem hele projektperioden.
Vi har haft en klar fælles forventning om, at alle mødte op til både arbejdsdage og planlagte møder, særligt vores sprintaktiviteter, og for at understøtte dette har vi dokumenteret fremmødet til vores Scrum-møder (Bilag B).

#figure(
  image("../billeder/fremmoede_scrum.png"),
  caption: [Fremmøde til Scrum-discipliner opgjort i henholdsvis Sprint Planning, Sprint Review og Sprint Retrospective over projektets syv sprints. Se Bilag B for mødereferater og Bilag C for de data, figuren er udarbejdet på baggrund af.],
) <fig:fremmoede>

Som @fig:fremmoede viser, har alle gruppemedlemmer deltaget i stort set alle Scrum-møder, og de få fravær skyldes sygedage.

Fremmøde er dog kun den ene side af aktiv deltagelse.
For os har det været lige så vigtigt, at man ikke blot var fysisk til stede, men også mentalt til stede, når man mødte op.
Vi har ikke oplevet dage, hvor nogen mødte op uden at have noget at lave, og alle har bidraget til projektet hver eneste arbejdsdag.
Det har været muligt, fordi den enkelte selv har taget ansvar for at finde den næste opgave, når en opgave var løst, frem for at vente på at få den tildelt.

Det mest centrale for os er, at engagementet er kommet indefra.
Der har ikke på noget tidspunkt været behov for, at nogen skulle skubbe andre i gang eller følge op på, om arbejdet blev lavet.
Det har også haft betydning for Scrum Master-rollen, som beskrevet i @personprofiler, da rollen har kunnet handle om at facilitere og skabe struktur frem for at kontrollere og drive de andre fremad.

=== Det velfungerende team <velfungerende-team>

For at vurdere gruppen som helhed tager vi udgangspunkt i Michael A. Wests model over teamets dobbelte dimensioner, som den beskrives af Evovia @langagergaard-evovia.
Modellen inddeler teams efter, hvor højt de prioriterer opgaven (opgave-fokus) og det sociale fællesskab (social-fokus), hvilket giver fire teamtyper.
Type A er det velfungerende team med høj opgaveeffektivitet, god psykisk trivsel og lang levetid, mens type B er det hyggelige team med lav opgaveeffektivitet, type C det dårligt fungerende team, og type D det kolde, effektive team, som løser opgaven, men har kort levetid @langagergaard-evovia.
Ifølge artiklen afhænger et teams effektivitet af tre ting: teamets evne til at nå sine opgaverelaterede mål, den psykiske trivsel i teamet, og teamets levedygtighed @langagergaard-evovia. Vi har nået vores opgaverelaterede mål gennem en stabil fremdrift i sprintene, mens trivslen er blevet fastholdt gennem fælles frokost, gåture og ikke faglig snak under vores arbejde.

Ud fra teorien har hvert gruppemedlem vurderet, hvor de oplever, at de selv placerer sig i modellen:

#figure(
  image("../billeder/det_velfungerende_team.png"),
  caption: [Gruppemedlemmernes egen placering i modellen over opgave-fokus og social-fokus, markeret med forbogstaver. Modellen er gengivet efter Evovia @langagergaard-evovia.],
) <fig:velfungerende-team>

@fig:velfungerende-team viser, at vi alle har placeret os i type A, det velfungerende team.
Placeringerne inden for feltet afspejler samtidig vores personprofiler fra @personprofiler: de røde profiler ligger med det højeste opgave-fokus, mens de blå/grønne profiler ligger tættere på det sociale.
Det giver god mening, at gruppen samlet set ligger i type A, netop fordi profilerne trækker i hver sin retning og dermed balancerer hinanden.


Det er dog værd at reflektere over, at modellen bygger på en selvvurdering, og at vi har placeret os selv i det felt, der beskrives som det ideelle.
Samtidig har vi dette semester arbejdet meget intensivt med lange dage og et stort fokus på kvalitet, og en gruppe med højt opgave-fokus risikerer at glide mod det kolde, effektive team, hvis det sociale fokus ikke bliver fastholdt.
Vores vurdering er, at det ikke er sket, men at det har krævet en bevidst indsats for at holde balancen, og at det er en balance, vi skal være opmærksomme på i kommende projekter.

== Samlet vurdering af gruppearbejdet <samlet-vurdering-gruppearbejde>

Set over hele projektperioden har gruppen fungeret på et niveau, vi er stolte af, både fagligt og socialt.
De foregående afsnit tegner tilsammen et billede af en gruppe, der ikke blot har leveret et resultat, men som har gjort det på en måde, hvor alle har taget ejerskab over både opgaven og samarbejdet.

Udgangspunktet med en indarbejdet kerne og et nyt medlem kunne have skabt en gruppe med et indre og et ydre lag.
I stedet har vi skabt en fælles arbejdsform, hvor ansvaret har været fordelt gennem tovholderområder, mens arbejdet er foregået på tværs af hele systemet, som beskrevet i @individuelle-bidrag.
Det er ikke kommet af sig selv, men er et resultat af, at alle har mødt op, både fysisk og mentalt, og selv har taget ansvar for den næste opgave, som beskrevet i @aktiv-deltagelse.

Vores forskelligheder har samtidig været en styrke.
Personprofilerne har givet os et fælles sprog for, hvorfor vi arbejder forskelligt, og de har hjulpet os med at fordele Scrum-rollerne, så de passede til de mennesker, der skulle udfylde dem (@personprofiler).
Den røde profils fokus på fremdrift og de blå og grønne profilers fokus på kvalitet og relationer har trukket i hver sin retning, og det er netop den balance, der placerer gruppen i det velfungerende team (@velfungerende-team).
At vores uenigheder konsekvent er blevet på konflikttrappens første trin, ser vi som et udtryk for den samme balance: vi har diskuteret sagen og ikke personen, og argumenterne har afgjort udfaldet (@konflikthaandtering).

Ser vi selvkritisk på forløbet, er der særligt to ting, vi tager med os.
Den første er balancen mellem kvalitet og fremdrift.
Vores blå tyngdepunkt har givet et højt kvalitetsniveau, men har også betydet, at vi til tider har brugt for meget tid på detaljer, der ikke stod mål med den fremdrift, de skabte.
Den anden er deling af viden.
Når et gruppemedlem har arbejdet selvstændigt uden at afstemme sit arbejde fuldt ud med resten af gruppen, har viden samlet sig hos den enkelte, og selvom gennemgang af pull requests og opfølgning efter Daily Scrum har modvirket det, er det noget, vi fremadrettet vil prioritere tidligere i processen.
Ingen af de to ting har udfordret samarbejdet som sådan, men de viser, at et velfungerende team også kræver en bevidst indsats for at blive ved med at være det.

Samlet set er vores vurdering, at gruppen har fungeret som et velfungerende team gennem hele projektperioden.
Det skyldes ikke, at vi har undgået udfordringer, men at vi har haft et fundament af ansvar, åbenhed og gensidig respekt, som har gjort det muligt at håndtere dem, når de opstod.

