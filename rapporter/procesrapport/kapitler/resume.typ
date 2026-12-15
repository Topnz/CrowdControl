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
= Resumé <resume>

Denne procesrapport reflekterer over, hvordan vi som gruppe på fire har udviklet CrowdControl, et distribueret system, der giver arrangører af store events et live overblik over, hvor mange deltagere der befinder sig i et events zoner, baseret på positioner, som deltagerne frivilligt deler fra deres telefon.

Gruppen har fungeret som et velfungerende team, hvor tre medlemmer byggede videre på en arbejdsform fra tidligere semestre sammen med et nyt medlem.
Personprofiler efter DISC-modellen har givet os et fælles sprog for vores forskelligheder, og uenigheder er blevet håndteret som faglig sparring uden at udvikle sig til konflikter.

Casen udsprang af en konkret oplevelse med trængsel på festivaler og blev valgt, fordi den naturligt krævede et heterogent, distribueret system.
Skriftlige interviews med Smukfest og Roskilde Festival og en spørgeskemaundersøgelse med over 50 svar dannede grundlag for tre personaer, og triple bottom line, de fire videnskabsetiske principper og GDPR har gjort deltagernes data og tillid til et krav til systemet fra starten.

Projektet blev udført med Unified Process som overordnet ramme og Scrum som styringsværktøj, understøttet af Balsamiq, Jira, Git og GitHub samt kunstig intelligens.
Forløbet bestod af en første fase med én projektdag om ugen og en sidste fase på fuld tid, hvor fælles kontrakter mellem systemets dele gjorde det muligt at udvikle dem parallelt.

Rapporten konkluderer, at struktur, engagement og en fast Scrum-rytme har båret projektet, men at vi flere gange har søgt bekræftelse frem for at blive udfordret: i valget af case, i risikovurderingen, i Product Owners dobbelte rolle, i gennemgangen af kode og i vejledningen.
Vi anbefaler derfor at bygge uafhængig kontrol ind i arbejdsgangen, at bruge vejledning til at blive udfordret og at fastholde de arbejdsformer, der har virket.