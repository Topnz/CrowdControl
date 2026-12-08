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

= Refleksioner over vejledning <vejledning>

Gennem projektet har vi arbejdet minimalt med vejledning.
Ud over godkendelsen af casen og vores første arkitektur, som foregik over mail i opstartsfasen (@casen), havde vi to egentlige vejledninger: fremvisningen af et _minimum viable product_ i den første fase og et online møde i begyndelsen af den sidste fase.
Begge gav os så få kommentarer, at vi vurderede, at vi var på rette spor og ikke havde behov for mere vejledning.
Kapitlet reflekterer over de to vejledninger (@samarbejde-vejleder) og over, hvad vi ville gøre anderledes fremover (@fremadrettet-praksis).

== Samarbejde med vejleder <samarbejde-vejleder>

I løbet af de første sprints med én projektdag om ugen skulle vi fremvise et minimum viable product, der viste, at det centrale i systemet virkede.
For os betød det hele kæden fra deltager til arrangør: en deltager kunne acceptere at dele sin position på sin telefon, positionen blev modtaget og behandlet af serveren i Java, og den blev vist på et kort i dashboardet.
Det var netop den del af systemet, vi var mest usikre på, fordi den gik på tværs af flere selvstændige dele, sprog og netværksprotokoller, og fordi den var forudsætningen for alt det, systemet ellers skulle kunne.
Vejlederen havde kun få kommentarer til fremvisningen.

Valget af, hvad vores minimum viable product skulle indeholde, var refleksivt set et af de vigtigste valg i projektet.
Ved at bygge den tyndeste mulige forbindelse gennem hele systemet først, frem for at gøre én del færdig ad gangen, fik vi tidligt afprøvet den del af projektet, vejlederen havde kaldt ambitiøs (@casen), og det fundament, de senere sprints byggede videre på (@fremdrift).

I den første uge af den sidste fase havde vi et online møde med vejlederen, som blev holdt på vejlederens initiativ.
Her talte vi om vores proces, og vi havde kun få spørgsmål, som snarere var en bekræftelse af antagelser, vi allerede havde gjort os, end egentlige problemer.
Igen fik vi få eller ingen kommentarer.

På baggrund af de to vejledninger havde vi ro i maven og så ikke noget behov for flere vejledningsmøder.
Sammenlignet med de tidligere semestre, hvor vi brugte vejledning til en bred vifte af spørgsmål, afspejler det, at vi som gruppe er blevet mere selvstændige og i højere grad kan løse problemerne selv.

Refleksivt set kan det dog diskuteres, om vi tolkede de få kommentarer rigtigt.
At vejlederen ikke havde meget at indvende, er ikke nødvendigvis det samme som, at der ikke var noget at forbedre, men kan også skyldes, at vi ikke spurgte til det.
Vi kom til begge vejledninger med få spørgsmål og brugte dem mere til at få bekræftet, at vi var på rette spor, end til at blive udfordret.
Der var flere emner, hvor en vejleder kunne have givet os et andet perspektiv, f.eks. de tekniske risici, vi ikke havde med i vores risikovurdering (@projektbeskrivelse), og den dobbelte rolle, vores Product Owner fik i udviklingen (@scrum).

== Fremadrettet praksis <fremadrettet-praksis>

Fremadrettet vil vi bruge vejledning mere aktivt og især bruge den til at blive udfordret, ikke kun bekræftet.
Det betyder, at vi vil forberede os til vejledningerne med spørgsmål om det, vi er mindst sikre på, og om de valg, vi har truffet, frem for kun om det, vi allerede tror, vi har styr på.
Et velfungerende projekt har ikke mindre brug for vejledning, men er i en bedre position til at stille de rigtige spørgsmål, og det er netop dér, vejledningen kan løfte arbejdet fra godt til bedre.