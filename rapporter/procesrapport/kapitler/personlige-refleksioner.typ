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

// Hvert gruppemedlem skriver sin egen refleksion.
// Tip: arbejd i hver jeres branch, så I aldrig redigerer samme linjer.

= Personlige refleksioner <personlige-refleksioner>

I dette afsnit kommer alle gruppens medlemmer med vores personlige refleksion over, hvordan vores arbejde har fungeret, og hvordan vi hver især føler, at vi har bidraget til gruppen, samt hvad man kunne gøre for at være endnu mere effektive i gruppearbejdet.

== Alexander <alexander>
I dette semester har jeg for første gang haft rollen som Product Owner. Her havde jeg ansvaret for overblikket i Jira. Ud over min rolle som Product Owner lå mit arbejde i analyse, kvalitetssikring gennem test samt implementering af databaserne og dele af C\#. 

I starten oplevede jeg en smule imposter-syndrom i rollen. Jeg var usikker på hvordan man reelt anvendte teorien som Product Owner i praksis. Derudover var jeg nervøs for at gøre noget forkert, der kunne påvirke vores projekt negativt. Peter, som havde rollen sidste semester, "mentorerede" mig og hjalp mig på rette spor med bl.a. opgaveinddelingen på de forskellige user stories, og det fik mig til at falde bedre på plads. Sidste semester skrev jeg, at jeg ville arbejde med min tendens til at undervurdere mine egne bidrag. Den tendens har jeg stadig, og det er noget, jeg vil fortsætte med at arbejde med.

Sidste semester satte jeg mig som mål at styrke mine implementeringskompetencer. Jeg har helt sikkert kodet mere i dette projekt, bl.a. med databaserne og dele af C\#. Teorien om databaser var lidt forglemt fra sidste semester, og jeg skulle lige grave den frem igen. Dette semester har jeg oplevet implementeringen mere som noget, der skulle gøres, hvoraf min kompetenceudvikling er kommet i anden række.

Arbejdet med test og kvalitetssikring har lært mig, at det nogle gange kræver mange iterationer at nå frem til lige præcis det produkt, vi gerne vil have. Et eksempel er vores heatmap, hvor vi udskiftede prikkerne med zoner, der viser antallet af deltagere. Det har vist mig, at kvalitetssikring ikke kun handler om, at koden virker, men også om, at produktet løser den opgave, der er opstillet.

Min DISC-profil er mest blå, og det har været både en styrke og en udfordring. Styrken har været, at mit arbejde er blevet detaljeret og grundigt. Udfordringen har ligesom sidste semester været, at det ikke altid har været lige til at finde balancen mellem grundighed og den fleksibilitet, der er nødvendig, når man arbejder agilt.

Gruppearbejdet har været, som jeg forventede, da jeg allerede havde arbejdet sammen med to af gruppemedlemmerne før, og det fjerde gruppemedlem passede godt ind. Jeg har overordnet været meget glad for min gruppe og deres indflydelse, både fagligt og socialt. Noget, jeg selv vil arbejde med, er min reaktion, når jeg har brug for at stoppe. Jeg har været god til at sige, når jeg ikke kunne mere den dag, men når resten af gruppen er fortsat med at arbejde, har jeg fået skyldfølelse over det, selvom de har sagt, at det er helt okay. Det vil jeg arbejde med fremadrettet, da det at sige fra kun hjælper, hvis jeg også selv kan acceptere det.

Fagligt har projektet haft stor relevans for mig. Projektets store omfang har betydet, at vi har skullet anvende meget af det, vi har lært i undervisningen, i praksis. Den erfaring tager jeg med mig til næste semester, sammen med erfaringen fra rollen som Product Owner. Jeg er ikke sikker på, at rollen er noget for mig fremadrettet, men jeg er glad for at have prøvet den og for den erfaring, den har givet mig.

== Oscar <oscar>

Projekt perioden startede med at finde nogen at lave projektet med, hvor jeg kom ind i en gruppe af medstuderende, der i forvejen har lavet de sidste to semesterprojekter sammen.
Resultatet af det kan ende i at prøve at komme ind i en allerede velfungerende gruppe, hvor man skal prøve at passe ind.
Her har gruppen taget i mod mig med åbne arme.
Da vi alle har en meget blå profil, har det betydet at vi tænker på ca. samme måde og dermed også har nogenlunde den samme arbejdsform, så nervøsiteten omkring at passe ind forsvandt.

Sidste semesterprojektet nævnte jeg, at i det fremtidige projekter ville jeg vælge opgaver jeg er mindre tryg i.
Hvilket jeg har gjort i dette projekt ved f.eks. at lave meget af kort logikken, samt noget af kommunikationen til processing server, som jeg først lærte om dette semester.

I løbet af dette semester har jeg lært en masse nyt omkring kommunikationsprotokoller, som tydeligt ses i omfanget af dette projekt.
Her lærte jeg vigtigheden i at opdele programmet, så hver person kan lave hvert sit uden at påvirke noget andet.

Min profil er meget blå, som betyder at jeg nemt kan komme til at fokusere for meget på små ting, hvilket har gjort at jeg nogle gange har lavet noget der ikke helt giver mening for selve projektet.
Dermed ville jeg i fremtiden være mere opmærksom på helt præcis, hvad der skal laves, så det ikke kun er mig der er tilfreds med det jeg laver, men gruppen.

== Peter <peter>

Under semesterprojektet har jeg til forskel fra det tidligere semester ikke haft rollen som Product Owner.
Det har været en anden følelse end sidste semester, men stadig en følelse, hvor vi som gruppe alle har haft indflydelse på retningen af projektet med user stories og at godkende hinandens arbejde.
Jeg har stadig kunne bruge min erfaring fra sidste semester til at hjælpe med at tilføje opgaver til de enkelte user stories når det handler om implementation af koden.

Selve gruppearbejdet har jeg ligesom de tidligere semestre fortsat haft en rigtig positiv oplevelse.
Vi fortsatte i dette semesterprojekt med Scrum og Unified Process arbejdsformen, som fungerede meget godt i sidste semester, hvilket det fortsat gjorde i dette semesterprojekt.
Alle i gruppen kendte til arbejdsformen, hvilket gjorde at vi kunne køre på uden usikkerheder i hvordan vi arbejder.
Scrum fra sidste semester blev også fulgt mere konsekvent, hvor i dette semester har vi kunne plukke til og fra, hvor det passede, for at fjerne unødvendige processer som ellers ville have sænket produktiviteten.
Det syntes jeg har fungeret virkelig godt for mig, og har gjort at jeg kunne fokusere en stor del af min energi på projektet i stedet for arbejdsformen.

I min sidste personlige refleksion skrev jeg at en stor del af mit arbejde sidste semester havde et stort fokus på design og implementation.
Det har jeg også haft dette semester, men alligevel sad vi alle fælles om bl.a. analyse delen.
Vi gik to og to sammen og fik derved sparring på det vi lavede, samt at de andre i gruppen skulle tjekke arbejdet igennem efterfølgende.
Det følte jeg fungerede meget godt, og gjorde at vi var fælles om det og at det ikke bare var en enkelt person der skulle gøre det.
Den måde at arbejde på vil jeg helt klart tage med i min næste semestergruppe.

Jeg er meget stolt af at vi besluttede inden vi gik i gang med det helt store implementations arbejde at sætte en god struktur med mapper for vores projekt.
Den blev bygget ud fra C2 diagrammet, som har gjort at det har været overskueligt at se de forskellige elementer for vores projekt.
Det har været super dejligt også at have en fornemmelse for, hvor langt man er i projektet. Det vil jeg også helt klart tage med til næste semesterprojekt.

Dertil vil jeg sige at mit læringsudbytte fra dette semesterprojekt har været utroligt stort.
En af grundene har været det meget store omfang projektet har haft, som har gjort, at vi har skulle bruge en del nye teknologier.
Mange af teknologierne kom fra undervisningen, men nogle få var nogen vi selv tilføjede på grund af projektets omfang.
Det er en helt anden ting at skulle anvende teknologierne i det store omfang vores projekt havde, end at skulle lære dem i undervisningen.
Det har jeg fået en stor læring ud af, samt processen i at bruge teknologierne har jeg nydt meget.
Den eneste ting jeg vil være opmærksom på til de kommende semestre er at omfanget også kan have en negativ indflydelse på gruppearbejdet.
Et stort omfang ville betyde at alle i gruppen skal lægge ekstra timer i projektarbejdet, hvilket ikke er sikkert at alle har.
Derfor vil jeg til de næste projekter være sikker på at alle er med på det ekstra arbejde der skal lægges i projektet, hvis gruppen vælger et stort omfang til semesterprojektet.

Med alt taget i betragtning er jeg super glad for min gruppe og det produkt vi har endt med dette semester.
Det har været hårdt, men også meget lærerigt og spændende at skulle lægge ekstra timer og arbejde i semesterprojektet.
Jeg har fået mange gode erfaringer, som jeg vil tage med til de næste semestre.

== Tobias <tobias>

Semesterprojektet på 3. semester har været det mest ambitiøse projekt, jeg har været en del af.
Hvor vi sidste semester byggede et klient-/serversystem, har vi denne gang bygget et distribueret system med flere servere, to programmeringssprog og flere netværksprotokoller, og det har krævet et helt andet overblik over, hvordan delene spiller sammen.
Samtidig har projektet haft en personlig forankring for mig, fordi casen voksede ud af en snak om trængsel på festivaler, som jeg selv har oplevet flere gange.

Jeg havde igen rollen som Scrum Master, og den passer mig stadig godt.
Sidste semester skrev jeg, at jeg var bevidst om, at rollen kan trække i retning af at ville styre for meget, og det har også været mit fokus i år.
Med et nyt medlem i gruppen har det været vigtigt for mig, at vores arbejdsform ikke blot blev videreført, fordi den virkede for de tre af os, der kendte den, men at den blev en, alle kunne se sig selv i.
Jeg har forsøgt at facilitere frem for at styre, og jeg oplever, at gruppen har taget godt imod det, ikke mindst fordi engagementet kom fra alle, så rollen sjældent handlede om at skubbe på.

Fagligt har jeg holdt fast i at opsøge det, jeg ikke allerede havde styr på.
Jeg har haft fokus på det visuelle udtryk, skitserne i Balsamiq og frontenden i både mobil-appen og dashboardet, og samtidig arbejdet med den grundlæggende infrastruktur i kommunikationen mellem systemets dele og med Java-delen.
Det har været en bred vifte, og særligt at få en position fra en telefon hele vejen gennem serverne og frem på et kort i dashboardet til vores minimum viable product var en milepæl, fordi det var første gang, jeg så hele systemet hænge sammen.
Det har givet mig en forståelse af distribuerede systemer, som jeg ikke tror, jeg kunne have fået ved kun at arbejde i én del.

Ser jeg kritisk på min egen indsats, er der især to ting, jeg tager med mig.
Den første er, at jeg som Scrum Master selv har været med til at bryde den disciplin, jeg skulle værne om.
Arbejdet med kapacitet på zoner blev påbegyndt, før det var en del af et sprint, og jeg var en af dem, der arbejdede på det.
Det føltes som det rigtige at gøre, fordi det lå i forlængelse af det, vi allerede lavede, men det gik uden om planlægningen, og det er netop den slags beslutninger, Scrum Masteren skal hjælpe gruppen med at tage i fællesskab.
Den anden er balancen mellem kvalitet og fremdrift.
Min røde profil gør, at jeg er utålmodig efter resultater, men jeg har også selv brugt mere tid på detaljer, særligt i det visuelle udtryk, end de stod mål med, og det har lært mig, at den balance ikke kun er noget, jeg skal holde de andre op på, men også mig selv.

Gruppen har igen fungeret rigtig godt, og det har betydet endnu mere, når arbejdsdagene blev lange og intensive.
At vi kunne tage noget så praktisk som varme og dårlig luft i grupperummene op i et retrospektiv og finde større lokaler, er et lille eksempel på noget, jeg sætter stor pris på: at ingen ting er for små til at blive sagt højt.
Det bekræfter det, jeg skrev sidste semester, at et godt arbejdsmiljø ikke er en luksus, men en forudsætning for et resultat, man er stolt af.

Fremadrettet vil jeg fortsætte med at opsøge det, jeg ikke kan endnu, men jeg vil også blive bedre til at udfordre, ikke kun facilitere.
Dette projekt har vist mig, at en gruppe med stor tillid let kommer til at søge bekræftelse frem for at blive udfordret, og som Scrum Master har jeg et særligt ansvar for at skabe plads til de spørgsmål, der er ubehagelige at stille, også når alt går godt.

Sidst, men ikke mindst, vil jeg takke hele gruppen for endnu et semester, hvor jeg har glædet mig til at møde ind hver dag, og jeg håber, at de har haft lige så meget glæde af samarbejdet med mig, som jeg har haft af samarbejdet med dem.
