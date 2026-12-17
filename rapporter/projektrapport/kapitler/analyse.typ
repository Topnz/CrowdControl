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

= Analyse <analyse>

Analysen beskriver det problemområde, systemet skal løse, set fra arrangørens og deltagernes side og uden at tage stilling til, hvordan systemet bygges.
Udgangspunktet er projektbeskrivelsen (Bilag A) samt de interviews (Bilag B) og den spørgeskemaundersøgelse (Bilag C), der blev gennemført ved projektets opstart og er beskrevet i procesrapporten.
Herudfra opstilles personaer i @personaer, som danner grundlag for systemets aktører, krav og use-cases.
Derefter gennemgås kravene som user stories og ikke-funktionelle krav i @krav, efterfulgt af use-cases i @use-cases, aktivitetsdiagram i @aktivitetsdiagrammer, system-sekvensdiagram i @ssd, ordliste i @ordliste og domænemodel i @domaenemodel.

Gennem hele rapporten bruges use-casen Administrér event som gennemgående eksempel.
Den beskriver, hvordan arrangøren opretter, redigerer og sletter et event, og er dermed en forudsætning for, at deltagerne kan dele deres position, da systemet kun modtager positioner til et oprettet event.
De øvrige use-cases og diagrammer findes i bilag (Bilag F, G, H og I).

== Personaer <personaer>

Personaerne samler resultaterne fra interviewene med to danske festivaler (Bilag B) og spørgeskemaundersøgelsen (Bilag C) i tre fiktive brugere: en arrangør og to deltagere (Bilag D).
Hvordan undersøgelserne blev gennemført, er beskrevet i procesrapporten.
Her bruges personaerne som grundlag for systemets to aktører, Arrangør og Deltager, og dermed for kravene i @krav og use-cases i @use-cases.

Arrangøren Jonas (@fig:persona-jonas) er ansvarlig for sikkerhed og crowd management hos en stor eventarrangør og følger pladsen fra et kontrolrum.
Han arbejder forebyggende, fordi tusindvis af mennesker ikke kan flyttes, når trængslen først er opstået.
Han har derfor brug for et enkelt overblik med tydelige advarsler, der kan aflæses på få sekunder, og for historiske data til at planlægge indretningen af området.
Samtidig skal gæsterne kunne stole på, at de ikke bliver overvåget som enkeltpersoner.
Behovene ligger til grund for kravene om at følge antal deltagere pr. zone live, få besked, når en zone nærmer sig sin kapacitet, og se historikken for et afholdt event.
Før noget af dette er muligt, skal arrangøren dog fortælle systemet, hvor og hvornår der skal indsamles positioner, ved at oprette et event med et område og et tidsrum.

#figure(
  image("../billeder/persona-arrangoer.png", width: 100%),
  caption: [Persona for arrangøren Jonas, bygget på interviews med to danske festivaler (Bilag B og D).],
) <fig:persona-jonas>

Deltagerne er delt i to personaer, fordi svarene viste en tydelig forskel mellem aldersgrupperne.
Frederik på 22 år repræsenterer de 19 respondenter under 35 år.
Han bliver i mængden for ikke at gå glip af noget og føler sig oftere utilpas i trængslen.
Mette på 47 år repræsenterer de 31 respondenter på 35 år og derover.
Hun er en erfaren eventgæst, der trækker sig væk eller tager hjem, når der bliver for mange.
De to personaer er dog enige om, hvad der er vigtigst, når positionsdata indsamles: anonymitet, sikker opbevaring og klarhed om, hvad data bruges til.
Begge vil selv have kontrol over delingen, og appen skal være nem at bruge og må ikke dræne batteriet.
Mette ønsker desuden, at data kun indsamles, mens hun er på eventets område.

Deltagernes ønsker blev til kravene om aktivt samtykke, information om data og opbevaringstid, en stop-knap, automatisk stop ved eventets sluttid, pseudonym deling og afvisning af positioner uden for eventets område og tidsrum (Bilag E).
Ønsket om lavt batteriforbrug hænger sammen med sendeintervallet, som arrangøren fastsætter, når et event oprettes.
Et længere interval sparer batteri, mens et kortere giver et mere aktuelt overblik.
Frederiks ønske om et live-kort over trængsel og vejvisning til steder med bedre plads er ikke en del af systemet, men behandles i @anbefalinger.

== Krav <krav>

Kravene til systemet er udledt af projektbeskrivelsen (Bilag A) og personaerne i @personaer.
De er delt i funktionelle krav, der beskriver, hvad systemet skal kunne, og ikke-funktionelle krav, der beskriver, hvor godt det skal gøre det.
De funktionelle krav er skrevet som user stories i @funktionelle-krav, mens de ikke-funktionelle krav er opstillet efter FURPS+ i @ikke-funktionelle-krav.

=== Funktionelle krav <funktionelle-krav>

De funktionelle krav er formuleret som 29 user stories i formen "Som \<aktør\>, ønsker jeg \<mål\>, så \<begrundelse\>", hvor aktøren er enten Arrangør eller Deltager.
Hver user story har en kort beskrivelse og en række acceptkriterier, som afgør, hvornår den er opfyldt, og som systemtestene i @systemtest bygger på.
User stories er samlet i syv epics, og sammenhængen mellem dem og systemets use-cases gennemgås i @krav-og-use-cases.
Alle user stories med beskrivelse og acceptkriterier findes i Bilag E.

User stories er skrevet med INVEST som rettesnor, hvor en god user story er independent, negotiable, valuable, estimable, small og testable @wake2003.
Kriterierne bruges her til at vurdere rapportens gennemgående eksempel, de user stories, arrangøren bruger til at sætte et event op.
Den centrale er ID-13, hvor arrangøren opretter et event:

#quote(block: true)[
  ID-13. Som Arrangør, ønsker jeg at kunne oprette et event med navn, start- og sluttid og et område tegnet på et kort, så systemet ved, hvor og hvornår der skal indsamles data.
]

Acceptkriterierne kræver, at arrangøren kan angive navn, starttid og sluttid, at sluttiden ligger i fremtiden, og at området kan tegnes som en polygon på et kort.
Desuden skal eventet gemmes, og ingestion-serveren skal kende det.
@tab:invest viser vurderingen af ID-13 efter INVEST.

#figure(
  table(
    columns: (auto, 1fr),
    [Kriterie], [Vurdering af ID-13],
    [Independent], [ID-13 kan udvikles uden de andre user stories om events, men ID-23 bygger videre på den og er derfor afhængig af ID-13.],
    [Negotiable], [User storyen beskriver, hvad arrangøren skal kunne, men ikke hvordan; fx står der intet om, hvordan området gemmes eller sendes til ingestion-serveren.],
    [Valuable], [Uden et event ved systemet ikke, hvor og hvornår der skal indsamles positioner, så user storyen er en forudsætning for resten af systemet.],
    [Estimable], [Omfanget er afgrænset af acceptkriterierne, så holdet kunne vurdere, hvor stor opgaven var.],
    [Small], [User storyen berører både dashboard, processing-server, database og ingestion-server; redigering, sletning og kravet om 30 sekunder står derfor i egne user stories (ID-33, ID-35 og ID-23).],
    [Testable], [Hvert acceptkriterie kan afprøves, fx at et event med en sluttid i fortiden afvises.],
  ),
  caption: [Vurdering af ID-13 efter INVEST.],
) <tab:invest>

Vurderingen viser en afvejning mellem kriterierne.
Ved at placere kravet om 30 sekunder i en selvstændig user story bliver ID-13 mindre, men til gengæld er ID-23 ikke uafhængig:

#quote(block: true)[
  ID-23. Som Arrangør, ønsker jeg, at et event, jeg opretter eller redigerer, inden for 30 sekunder modtager positionsdata (hvis inden for givent tidsinterval), så jeg ikke skal vente på noget eller genstarte noget.
]

ID-23 er et krav til samspillet mellem systemets dele: ændringen skal automatisk nå frem til ingestion-serveren, som derefter skal tage imod positioner til eventet uden genstart.
De to user stories følges gennem resten af rapporten, fra use-casen i @use-case-beskrivelser over designet til testen i @systemtest.


=== Ikke-funktionelle krav <ikke-funktionelle-krav>

De ikke-funktionelle krav er opstillet efter FURPS+, der deler kravene i functionality, usability, reliability, performance og supportability, mens "+" dækker begrænsninger i design, implementering, interfaces og lovgivning @larman2004.
Systemets funktionalitet er beskrevet af user stories i @funktionelle-krav, og @tab:nfr indeholder derfor kun de øvrige kategorier.

Kravene er formuleret med SMART som rettesnor, hvor et krav skal være specific, measurable, achievable, relevant og time-boxed @wake2003.
#cite(<wake2003>, form: "prose") bruger SMART om de opgaver, en user story deles op i, men kriterierne er her overført til de ikke-funktionelle krav, så hvert krav kan måles eller efterprøves.
Hvert krav er desuden knyttet til de user stories, det understøtter.

#figure(
  table(
    columns: (auto, 1fr, auto),
    table.header([ID], [Krav], [Relation]),
    table.cell(colspan: 3)[*U – Usability*],
    [NFR-U1], [Mobil-appen kan bruges på en smartphone-skærm fra 360 px bredde uden zoom og uden at installere noget.], [ID-14],
    [NFR-U2], [Delingsstatus ("Starter deling …", "Deler position" eller "Deler ikke") er synlig hele tiden og opdateres inden for 2 sekunder efter en ændring.], [ID-22],
    [NFR-U3], [Zoner på 90 % af kapaciteten og zoner over kapaciteten markeres med både farve og tekst, så markeringen ikke afhænger af farvesyn.], [ID-27],
    table.cell(colspan: 3)[*R – Reliability*],
    [NFR-R1], [Ingestion-serveren kan modtage positioner, selvom processing-serveren er nede; positionerne venter i en holdbar kø i RabbitMQ og behandles, når processing-serveren er oppe igen.], [ID-16],
    [NFR-R2], [Ingestion-serveren henter alle aktive events ved opstart og holdes opdateret med event-ændringer over RabbitMQ, så den kan genstartes uden manuelle trin.], [ID-23],
    [NFR-R3], [Dashboardets live-forbindelse genopretter automatisk forbindelsen efter et afbrud, uden at siden skal genindlæses.], [ID-17],
    table.cell(colspan: 3)[*P – Performance*],
    [NFR-P1], [Systemet kan håndtere 10.000 samtidige deltagere i ét event med et sendeinterval på 30 sekunder (ca. 333 positioner pr. sekund).], [ID-16, ID-29],
    [NFR-P2], [En position tælles med i dashboardets antal deltagere senest 10 sekunder efter, at den er sendt.], [ID-17],
    [NFR-P3], [Et oprettet eller ændret event modtager positioner inden for 30 sekunder.], [ID-13, ID-23],
    [NFR-P4], [Markeringen ved 90 % af en zones kapacitet vises senest 10 sekunder efter, at grænsen er nået.], [ID-27],
    table.cell(colspan: 3)[*S – Supportability*],
    [NFR-S1], [Afhængighedsreglen, hvor alle afhængigheder peger ind mod domænet, håndhæves af byggesystemet, og domæne- og application-laget har ingen afhængigheder til frameworks.], [–],
    [NFR-S2], [Hver out-port har en fake-implementering, så begge servere kan køre lokalt uden RabbitMQ, databaser eller den anden server.], [–],
    [NFR-S3], [Al kommunikation mellem containerne er beskrevet i kontrakter (OpenAPI, AsyncAPI og JSON Schema), og ændringer i kommunikationen starter i kontrakterne.], [ID-23],
    [NFR-S4], [CI bygger og tester hver del af systemet ved hvert push, og hovedgrenen skal altid kunne bygges.], [–],
    table.cell(colspan: 3)[*+ – Design, interface og lovgivning*],
    [NFR-D1], [Hver server ejer sin egen database, og Java- og C\#-delen deler aldrig database.], [–],
    [NFR-IF1], [Beskeder mellem Java- og C\#-delen følger versionerede JSON Schemas, og en ændring, der ikke er bagudkompatibel, kræver en ny version.], [ID-23],
    [NFR-L1], [Behandlingen af positionsdata overholder GDPR med informeret, aktivt samtykke, som kan trækkes tilbage når som helst.], [ID-14, ID-15, ID-18],
    [NFR-L2], [Historik slettes automatisk efter 24 måneder, og et event slettes helt 24 måneder efter, det sluttede.], [ID-39],
  ),
  caption: [Udvalgte ikke-funktionelle krav efter FURPS+.],
) <tab:nfr>

I det gennemgående eksempel gør NFR-P3 kravet i ID-23 målbart, og det viser, hvordan SMART er brugt.
Kravet er specifikt, fordi det gælder ét forløb: at et oprettet eller ændret event bliver kendt af ingestion-serveren.
Det er målbart og tidsafgrænset, fordi grænsen på 30 sekunder kan måles i en systemtest.
Det er opnåeligt, fordi ændringen sendes videre, så snart eventet er gemt, og relevant, fordi arrangøren ifølge ID-23 hverken vil vente eller genstarte noget.
NFR-R2 understøtter kravet ved at sikre, at ingestion-serveren ikke skal genstartes for at kende et nyt event, og NFR-S3 og NFR-IF1 sikrer, at ændringen sendes mellem serverne efter en fast kontrakt.

SMART er også brugt til at skærpe acceptkriterier, der ikke kan måles.
ID-27 kræver, at en zone over kapaciteten "markeres tydeligt", hvilket ikke kan efterprøves, før det er afgjort, hvad tydeligt betyder.
NFR-U3 gør det målbart ved at kræve både farve og tekst.
Ikke alle acceptkriterier er dog skærpet på denne måde, hvilket diskuteres i @casens-krav, og NFR-P1 efterprøves i belastningstesten i @belastningstest.

== Use-cases <use-cases>

Systemets funktionalitet er samlet i syv use-cases, én for hver epic, så hver use-case samler en gruppe user stories.
Flere af dem dækker både at oprette, redigere og slette det samme, fx et event eller en zone.
Det følger Larmans anbefaling om at samle sådanne CRUD-handlinger i én use-case med navnet "Administrér ..." frem for at lave en use-case for hver handling @larman2004.

Afgrænsningen er vurderet med Larmans tre tests @larman2004.
Administrér event består boss-testen, fordi arrangørens chef vil være tilfreds med svaret "jeg har oprettet eventet til næste uges festival".
Den består EBP-testen, fordi den udføres af én person, ét sted og på én gang, og efterlader systemet i en sammenhængende tilstand.
Den består også størrelsestesten, fordi den består af flere trin og ikke blot er et enkelt skridt i en større handling.

=== Samlet use-casediagram <use-casediagram>

@fig:use-casediagram viser systemets syv use-cases og de to aktører.
Deltageren indgår i Håndtér samtykke & privatliv og Indsamling af data, mens arrangøren indgår i Indsamling af data og de fem use-cases om events, zoner, overvågning, historik og konto.
Indsamling af data deles af begge aktører, fordi deltageren sender sin position, mens arrangøren bestemmer, hvor ofte positionerne sendes.
Administrér zone udvider Administrér event med en «extend»-relation, fordi et event skal eksistere, før der kan oprettes zoner til det.
Kravet om login er vist som en note frem for en include-relation fra hver af arrangørens use-cases, så diagrammet forbliver overskueligt.

#figure(
  image("../billeder/samlet-use-case-diagram.png"),
  caption: [Samlet use-casediagram for CrowdControl.],
) <fig:use-casediagram>

=== Use-case beskrivelser <use-case-beskrivelser>

Use-cases er beskrevet i forskellige formater afhængigt af, hvor vigtige de er @larman2004.
Administrér event er beskrevet i fuldt udfoldet format (fully dressed) i @tab:uc-administrer-event, mens de øvrige use-case beskrivelser findes i Bilag F.

#figure(
  table(
    columns: (auto, 1fr),
    table.header([Use-case], [ID-7 Administrér event]),
    [Resumé], [Arrangøren opretter, redigerer og sletter events. Et event har et navn, et start- og sluttidspunkt, et sendeinterval og et område angivet på et kort. Kommende og aktive events vises i en oversigt, hvorfra de kan redigeres eller slettes. Ændringer i et event træder i kraft inden for 30 sekunder, så positionsdata modtages eller afvises efter eventets nye oplysninger.],
    [Aktører], [Arrangør],
    [Forudsætninger], [Arrangøren er logget ind i systemet.],
    [Postbetingelser], [Eventet er oprettet, ændret eller slettet, og oversigten over events afspejler ændringen.],
    [Basis-sekvens], [
      1. Systemet viser en oversigt over alle kommende og aktive events samt muligheden for at oprette et nyt event.
      2. Arrangøren vælger enten at oprette et nyt event eller vælger et eksisterende event i oversigten og vælger at redigere eller slette det.
      3. Hvis opret event, gå til Scenarie A. Hvis rediger event, gå til Scenarie B. Hvis slet event, gå til Scenarie C.
    ],
    [Scenarie A. \ Opret event], [
      A.1 Systemet viser felter til eventets oplysninger: navn, starttidspunkt, sluttidspunkt og sendeinterval. \
      A.2 Arrangøren udfylder oplysningerne \[ALT 1\]. \
      A.3 Systemet viser et kort. \
      A.4 Arrangøren angiver eventets område på kortet ved at placere mindst tre punkter. Punkterne forbindes i den rækkefølge, de placeres, og danner et lukket område (polygon), hvor kanterne ikke må krydse hinanden \[ALT 3\] \[ALT 5\]. \
      A.5 Arrangøren bekræfter oprettelsen. \
      A.6 Systemet gemmer eventet og tilføjer det til oversigten. Gå til trin 4.
    ],
    [Scenarie B. \ Rediger event], [
      B.1 Systemet viser eventets nuværende oplysninger: navn, starttidspunkt, sluttidspunkt og sendeinterval. \
      B.2 Arrangøren ændrer en eller flere af oplysningerne \[ALT 2\]. \
      B.3 Systemet viser et kort med eventets nuværende område og zoner. \
      B.4 Arrangøren ændrer eventuelt eventets område på kortet ved at flytte, tilføje eller fjerne punkter. Området skal fortsat være et lukket område (polygon) med mindst tre punkter, hvor kanterne ikke må krydse hinanden \[ALT 4\] \[ALT 5\] \[ALT 6\]. \
      B.5 Arrangøren bekræfter ændringerne. \
      B.6 Systemet gemmer ændringerne og opdaterer eventet i oversigten. Gå til trin 4.
    ],
    [Scenarie C. \ Slet event], [
      C.1 Systemet beder arrangøren bekræfte sletningen. \
      C.2 Arrangøren bekræfter sletningen. \
      C.3 Systemet stopper modtagelsen af positionsdata for eventet. \
      C.4 Systemet sletter eventet og eventets positionsdata. \
      C.5 Systemet fjerner eventet fra oversigten. Use-casen slutter.
    ],
    [Basis-sekvens, fortsat], [
      4. Systemet viser eventet med eventuelle positionsdata \[ALT 7\]. Use-casen slutter.
    ],
    [Alternative sekvenser], [
      \[\*ALT 0\] Processen kan annulleres i alle trin med brugerinteraktion. Ingen ændringer gemmes. Use-casen slutter.

      \[ALT 1\] Ved oprettelse valideres oplysningerne. Hvis et påkrævet felt ikke er udfyldt, eller sluttidspunktet ligger før starttidspunktet, vises en fejlbesked, og arrangøren skal rette oplysningerne. Gå til trin A.2.

      \[ALT 2\] Ved redigering valideres de ændrede oplysninger. Hvis et påkrævet felt ikke er udfyldt, eller sluttidspunktet ligger før starttidspunktet, vises en fejlbesked, og arrangøren skal rette oplysningerne. Gå til trin B.2.

      \[ALT 3\] Ved oprettelse valideres området. Hvis der er placeret færre end tre punkter, eller områdets kanter krydser hinanden, vises en fejlbesked, og arrangøren skal rette området. Gå til trin A.4.

      \[ALT 4\] Ved redigering valideres det ændrede område. Hvis området har færre end tre punkter, eller områdets kanter krydser hinanden, vises en fejlbesked, og arrangøren skal rette området. Gå til trin B.4.

      \[ALT 5\] Hvis arrangøren skal tilføje eller ændre zoner på eventet, gå til use-case Administrér zone. Use-casen slutter.

      \[ALT 6\] Hvis der angives et nyt område for eventet, og en eller flere af eventets eksisterende zoner ligger uden for det nye område, afvises ændringen, og der vises en fejlbesked. Gå til trin B.4.

      \[ALT 7\] Hvis eventet ikke er aktivt, vises positionsdata ikke. Use-casen slutter.
    ],
    [Bemærkninger], [Denne use-case dækker krav ID-13, ID-23, ID-24, ID-33 og ID-35.],
  ),
  caption: [Fuldt udfoldet use-case beskrivelse af Administrér event.],
) <tab:uc-administrer-event>

De tre scenarier svarer til user stories om at oprette, redigere og slette et event (ID-13, ID-33 og ID-35), mens oversigten i trin 1 svarer til ID-24, og kravet om 30 sekunder i resuméet svarer til ID-23.
Scenarie A er rapportens gennemgående eksempel.
De alternative sekvenser ALT 1 og ALT 3 beskriver de valideringer, arrangøren møder ved oprettelsen, og de følges videre i system-sekvensdiagrammet i @ssd.
ALT 5 er stedet, hvor use-casen udvides af Administrér zone, som vist med «extend»-relationen i @fig:use-casediagram.

=== Sammenhæng mellem krav og use-cases <krav-og-use-cases>

@tab:krav-use-cases viser, hvilke user stories hver use-case dækker.
Da hver use-case svarer til én epic, dækker de syv use-cases tilsammen alle 29 user stories, og hver user story hører til præcis én use-case.
Det giver sporbarhed fra kravene over use-cases til design og test, så det er muligt at følge en user story gennem hele rapporten.

#figure(
  table(
    columns: (auto, auto, auto, 1fr),
    table.header([Use-case], [Epic], [Aktører], [User stories]),
    [Håndtér samtykke & privatliv], [ID-5], [Deltager], [ID-14, ID-15, ID-18, ID-21, ID-22],
    [Indsamling af data], [ID-6], [Deltager, Arrangør], [ID-16, ID-20, ID-28, ID-29, ID-40],
    [Administrér event], [ID-7], [Arrangør], [ID-13, ID-23, ID-24, ID-33, ID-35],
    [Administrér zone], [ID-8], [Arrangør], [ID-25, ID-26, ID-27, ID-34, ID-36],
    [Overvåg event], [ID-9], [Arrangør], [ID-17, ID-41],
    [Se historik], [ID-10], [Arrangør], [ID-37, ID-38, ID-39],
    [Log ind & administrér konto], [ID-11], [Arrangør], [ID-19, ID-30, ID-31, ID-32],
  ),
  caption: [User stories fordelt på use-cases.],
) <tab:krav-use-cases>

Administrér event dækker de fem user stories, som er nævnt i bemærkningerne i @tab:uc-administrer-event.
Fordelingen er lavet tidligt i projektet og er ikke ændret siden.
Det ses fx ved ID-20, der handler om arrangørens overblik over antal deltagere pr. zone, men ligger under Indsamling af data og ikke under Overvåg event, hvor den med den nuværende forståelse af systemet passer bedre.

== Aktivitetsdiagrammer <aktivitetsdiagrammer>

Aktivitetsdiagrammet i @fig:aktivitet-administrer-event viser forløbet i use-casen Administrér event fra @tab:uc-administrer-event.
Handlingerne er farvet efter, hvem der udfører dem: blå for systemet, grøn for arrangøren og gul for et skift til en anden use-case.
Forudsætningen og postbetingelsen fra use-case-beskrivelsen er vist som noter ved start- og slutknuden.
De øvrige aktivitetsdiagrammer findes i Bilag G.

// Diagrammet fylder en hel side: placement: top lader det flyde til toppen af
// næste side, mens teksten efter det fylder resten af den aktuelle side. Det er
// 6 mm bredere end tekstområdet i hver side (pad med negativ x), så siden er helt
// fuld. Ved 4 mm var der plads til lidt under en linje, og så tabte Typst den
// første linje i det punkt, der blev delt over siderne. width og height skrives
// med vilje her.
#figure(
  pad(x: -0.6cm, image("../billeder/aktivitetsdiagram-administrer-event.png", width: 100%, height: auto)),
  kind: image,
  placement: top,
  caption: [Aktivitetsdiagram for Administrér event.],
) <fig:aktivitet-administrer-event>

Følgende er bemærkelsesværdigt ved diagrammet:

- Efter oversigten deler to beslutningsknuder forløbet i tre grene for opret, redigér og slet, svarende til scenarie A, B og C i use-case-beskrivelsen.
- I grenene for opret og redigér valideres oplysningerne og området hver for sig, og ved en fejl går forløbet i en løkke tilbage til arrangørens handling, svarende til ALT 1–4.
- Før arrangøren bekræfter, kan forløbet skifte til ID-8 Administrér zone, svarende til ALT 5 og «extend»-relationen i use-casediagrammet.
- Noten om, at ændringer træder i kraft inden for 30 sekunder, binder diagrammet til ID-23 og NFR-P3. Den står ved gemningen i redigér-grenen, men kravet gælder også for et nyoprettet event.
- Grenene for opret og redigér samles igen, og eventet vises med eller uden data, afhængigt af om det er aktivt (ALT 7), mens slet-grenen går direkte til slutknuden.
- Muligheden for at annullere er vist som én note frem for en udgang fra hvert trin, så diagrammet forbliver overskueligt.

Grenen for opret event er grundlaget for system-sekvensdiagrammet i @ssd, der viser de samme trin som udveksling mellem arrangøren og systemet.

== System-sekvensdiagrammer <ssd>

Et system-sekvensdiagram (SSD) viser for ét scenarie i en use-case de hændelser, aktøren sender til systemet, og systemets svar @larman2004.
Systemet betragtes som én sort boks, så diagrammet viser, hvad der udveksles, men ikke hvordan systemet når frem til svaret.
SSD'et i @fig:ssd-opret-event viser scenarie A fra @tab:uc-administrer-event, svarende til grenen for opret event i @fig:aktivitet-administrer-event.
De øvrige SSD'er, bl.a. for redigér og slet event og for Send position, findes i Bilag H.

// Som aktivitetsdiagrammet flyder SSD'et til toppen af næste side (placement: top),
// så teksten fylder den aktuelle side først. height er sat, fordi en flydende figur
// springer skabelonens automatiske billedstørrelse over.
#figure(
  image("../billeder/ssd-opret-event.png", height: 21cm),
  kind: image,
  placement: top,
  caption: [System-sekvensdiagram for opret event.],
) <fig:ssd-opret-event>

Følgende er bemærkelsesværdigt ved diagrammet:

- Arrangøren sender tre systemoperationer: opretEvent(), tegnOmråde(punkter) og gemEvent(navn, start, slut, sendeinterval, område). De svarer til trin A.1–A.5 i use-case-beskrivelsen, hvor felterne vises, området tegnes, og oprettelsen bekræftes.
- Oplysningerne fra trin A.2 sendes først med gemEvent, så valideringen sker samlet der. I aktivitetsdiagrammet valideres oplysningerne og området hver for sig. SSD'et er lavet sammen med koden og viser forløbet, som det blev implementeret.
- Alt-blokken har ét gyldigt udfald og syv fejl - altså otte unikke sekvenser samlet i ét SSD, hvor use-case-beskrivelsen har de to alternative sekvenser ALT 1 og ALT 3. Kravet om, at sluttiden ligger i fremtiden, kommer fra acceptkriterierne til ID-13, og kravet om, at to events ikke må have samme navn og starttid, følger af den naturlige nøgle i @eer-gr.
- Fejlteksterne står på engelsk i anførselstegn, præcis som arrangøren ser dem i dashboardet, mens resten af diagrammet er på dansk.
- Forudsætningen om, at arrangøren er logget ind (ID-19), står som en note øverst, og ved det gyldige udfald vises eventet blandt de aktive events, hvilket binder SSD'et til ID-24.

Systemoperationerne er udgangspunktet for sekvensdiagrammet i @sd-opret-event, hvor den sorte boks åbnes, og det vises, hvilke klasser der håndterer gemEvent.

== Ordliste <ordliste>

Use-cases, aktivitetsdiagrammet og SSD'et er på dansk, mens domænemodellen, designet, kildekoden, kontrakterne og dashboardet bruger engelske navne.
Ordlisten i @tab:ordliste er broen mellem de to og viser, hvad et begreb fra analysen hedder og/eller bruges fra designet og frem.
Kun begreber, hvor navnet ændrer sig, er medtaget, så fx event, zone, position og database er udeladt.
Navne fra koden står med kodens stavemåde, og tekst fra dashboardet står, som den vises.

#figure(
  table(
    // Bredderne giver den laveste tabel, uden at det længste ord i en kolonne
    // (Opbevaringstid, ZoneHistoryEntry) stikker ud. Beskrivelsen får resten.
    columns: (2.9cm, 3.7cm, 1fr),
    table.header([Dansk (analyse)], [Engelsk (design og kode)], [Beskrivelse]),
    [Administrér event, Overvåg event, Se historik, Log ind & administrér konto], [`ManageEvent`, `MonitorEvent`, `ViewHistory`, `RecordHistory`, `SignIn`], [Mapperne i processing-serverens Application-lag er opdelt efter analysens use-cases. Se historik er delt i at vise og at gemme historikken.],
    [Antal deltagere], [`participantCount`], [Antal forskellige deltagere i eventets område eller i en zone på et givent tidspunkt.],
    [Arrangør], [`Organizer`], [Den, der opretter, redigerer og overvåger events i dashboardet. Kontoen er oprettet på forhånd.],
    [Deltager], [Participant], [Person til eventet, der deler sin position via mobil-appen.],
    [Eventændring], [`EventCreated`, `EventUpdated`, `EventDeleted`], [Beskeder, processing-serveren sender over RabbitMQ, når et event oprettes, redigeres eller slettes, så ingestion-serveren kender ændringen inden for 30 sekunder (ID-23).],
    [Fejlbesked], [Validation error (HTTP 400)], [Svaret på ugyldige oplysninger, fx i ALT 1–4 i Administrér event. Svaret angiver, hvilket felt der er forkert.],
    [Historik], [`HistoryEntry`, `ZoneHistoryEntry`], [Antal deltagere i et event og dets zoner over tid. Slettes efter 24 måneder.],
    [Højeste antal], ["Peak"], [Det højeste antal deltagere på en dag, vist på History-siden.],
    [Indsamling af data], [Ingestion (ingestion-server)], [Modtagelse og kontrol af deltagernes positioner, før de sendes videre til optælling.],
    [Indstillinger], ["Settings"], [Siden, hvor arrangøren skifter kodeord og ser systemets faste værdier.],
    [Kapacitet], [`capacity`, `ZoneLevel`], [Valgfrit maksimalt antal deltagere i en zone. Ved 90 % vises en advarsel ("Capacity warning", `Warning`), og over kapaciteten markeres zonen (`Over`).],
    [Kodeord], [Password, "Change password"], [Arrangørens hemmelige kode til at logge ind. Skal skiftes ved første login (`MustChangePassword`).],
    [Kommende, aktivt og afsluttet event], [Upcoming, running og ended ("Past Events")], [Et events status ud fra start- og sluttidspunktet.],
    [Kort], [Map (`MapService`, `map.js`, "Draw on map")], [Kortet i dashboardet, hvor områder og zoner tegnes og antal deltagere vises.],
    [Live-opdatering af antal], [`HeatmapSnapshot`, `HeatmapUpdated` (SignalR)], [Antal deltagere i et aktivt event og dets zoner, sendt løbende til dashboardet. Navnet heatmap stammer fra en tidlig idé, men beskeden indeholder antal, ikke et heatmap.],
    [Log ind, log ud], ["Sign in", "Sign out"], [Arrangørens adgang til og afslutning af dashboardet.],
    [Nøjagtighed], [`accuracy`], [Usikkerheden på en position i meter, som telefonen oplyser.],
    [Opbevaringstid], [Retention (`DataRetention`)], [De 24 måneder, historik og afsluttede events gemmes, før `DeleteExpiredHistoryService` sletter dem (ID-39).],
    [Opret, redigér, slet], [Create, update, delete], [Handlingerne i Administrér event og Administrér zone, fx `EventService.CreateAsync`.],
    [Overblik], ["Active Event"], [Siden, hvor arrangøren følger antal deltagere i et aktivt event og dets zoner.],
    [Område], [`Boundary`, `Perimeter`, `area` (REST)], [Eventets eller zonens geografiske afgrænsning: en polygon af mindst tre punkter, hvis kanter ikke krydser hinanden.],
    [Oversigt over events], [Sidebar], [Listen over kommende og aktive events i dashboardets sidemenu.],
    [Pseudonymt session-ID], [`sessionId`], [Tilfældigt ID, som mobil-appen sender med hver position. Det bruges kun til at tælle deltagere og gemmes aldrig.],
    [Punkt], [`GeoPoint`], [Et hjørne i et område eller en zone, angivet med breddegrad og længdegrad (`latitude`, `longitude`).],
    [Samtykke], [Consent], [Deltagerens aktive accept af at dele sin position. Kan trækkes tilbage med stop-knappen.],
    [Sendeinterval], [`sendInterval`], [Hvor ofte mobil-appen sender positionen. Sættes pr. event.],
    [Tidsrum], [`startTime`, `endTime`], [Eventets start- og sluttidspunkt.],
  ),
  caption: [Ordliste fra analysens danske begreber til de engelske navne i design og kode.],
) <tab:ordliste>

== Domænemodel <domaenemodel>

Domænemodellen er analysens sidste del og samler begreberne fra personaerne, kravene, use-cases og SSD'et i én model.
Den viser begreberne i kundens verden og sammenhængen mellem dem, ikke softwareklasser @larman2004.
Modellen er bindeleddet mellem analyse og design, da designet i @design tager udgangspunkt i den.
Ved at bruge domænemodellens navne i designet bliver afstanden mellem kundens begreber og koden lille @larman2004.
Derfor er domænemodellen tegnet med de engelske navne, som ordlisten i @ordliste forbinder med analysens danske begreber.

#figure(
  image("../billeder/domaenemodel.png"),
  caption: [Domænemodel for CrowdControl.],
) <fig:domaenemodel>

#pagebreak()

Følgende er bemærkelsesværdigt ved domænemodellen:

- Event er modellens centrum. En Organizer opretter, redigerer og sletter events, svarende til use-casen Administrér event, og et event indeholder nul til mange zoner.
- Både Event og Zone er afgrænset af en Boundary, som består af mindst tre GeoPoints i den rækkefølge, de er tegnet (\{ordered\}, 3..\*). Det svarer til kravet om mindst tre punkter i ALT 3.
- Noten ved Zone udtrykker reglen om, at eventets område altid skal indeholde alle dets zoner, også når området redigeres, svarende til ALT 6.
- Eventets status (active, past, upcoming) og antal deltagere i en zone er afledte attributter, markeret med "/", da de beregnes frem for at blive angivet.
- Noten ved Position siger, at positioner ikke gemmes, og at en position kun er knyttet til sin deltager, indtil den er talt. Participant har kun attributten HasConsented, så modellen afspejler kravene om samtykke og pseudonymitet.
- HistoryEntry beskriver et event og eventuelt en af dets zoner med et tidspunkt og et antal deltagere og slettes efter 24 måneder (ID-39).
- PastEvent er vist som et selvstændigt begreb, som arrangøren ser historikken for.

Domænemodellen afslutter analysen.
I @design omsættes dens begreber til klasser i processing-serverens domænelag og til entiteter i EER-diagrammet i @eer-gr.
