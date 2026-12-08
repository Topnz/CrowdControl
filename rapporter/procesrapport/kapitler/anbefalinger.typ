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

= Anbefalinger <anbefalinger>

På baggrund af projektets erfaringer har vi samlet en række anbefalinger til fremtidige projekter.
Nogle handler om at fastholde det, der har virket, og andre om at rette op på det mønster, vi beskriver i @konklusion.

Vi anbefaler at bygge uafhængig kontrol ind i arbejdsgangen frem for at lade den afhænge af, at vi husker den.
Konkret betyder det, at en pull request skal godkendes af et andet gruppemedlem på GitHub, før den kan flettes ind, at Product Owner ikke selv godkender de stories, Product Owner har været med til at udvikle, og at en story først er færdig, når den har en skrevet systemtest mod sine acceptkriterier.

Vi anbefaler desuden at bruge vejledning til at blive udfordret og ikke kun bekræftet.
Det kræver, at vi forbereder os med spørgsmål om det, vi er mindst sikre på, og om de valg, vi har truffet, og at vi opsøger vejledning løbende, også når projektet går godt.

I projektopstarten anbefaler vi at bruge lidt mere tid på metoden.
En kort sammenligning af flere idéer vil styrke begrundelsen for den valgte case, og risikovurderingen bør dække de tekniske risici i et distribueret system, som et for stort omfang og integrationen mellem systemets dele, og ikke kun risici i processen.
I vores undersøgelser bør et spørgeskema fortsat altid have en kort introduktion, der fortæller, hvad svarene bruges til, og beholde at besvarelsen er anonym, og skriftlige interviews bør følges op af en kort samtale, så der er plads til opfølgende spørgsmål.

Når projektet har perioder med få projektdage, anbefaler vi at bruge dem på at afslutte små, hele user stories ved siden af fundamentet.
Det giver en jævnere fremdrift og et tidligere signal om, hvorvidt planen holder.
I den forbindelse vil vi fastholde det, der virkede for os: at bygge et minimum viable product, der går gennem hele systemet, så tidligt som muligt, og at beskrive grænsefladerne mellem systemets dele i fælles kontrakter, før delene implementeres.

Vi anbefaler også at bygge vidensdeling ind i arbejdsgangen, så ingen del af systemet kun kendes af én person, og at holde øje med balancen mellem kvalitet og fremdrift, så vi ikke bruger mere tid på detaljer, end de står mål med.
Kunstig intelligens bør fortsat bruges til afgrænsede opgaver, hvor resultatet kan kontrolleres, og med en klar forventning om, at vi selv kan forklare og stå inde for det, den har lavet.

Endelig anbefaler vi at fastholde de arbejdsformer, der har båret dette projekt: at sidde fysisk samlet, at holde en fast Scrum-rytme med en tidsplan bygget op omkring sprints, at bruge Jira konsekvent fra første dag og at bruge retrospektivet til både samarbejdet, estimaterne og de praktiske rammer.

Samlet set tager vi et stærkt erfaringsgrundlag med os videre.
De arbejdsformer og den gruppekultur, vi har opbygget gennem tre semestre, er et aktiv, og den næste udvikling for os er at gøre den kultur lige så god til at udfordre som til at samarbejde.
