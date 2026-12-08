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

= Indledning <indledning>

Procesrapporten er udarbejdet i fællesskab af hele gruppen, og dens overvejelser, refleksioner og resultater afspejler derfor gruppens samlede arbejde og fælles læringsproces.
Kun de personlige refleksioner er skrevet af det enkelte gruppemedlem.

Ligesom sidste semester har vi selv afdækket det problem, vores system skal løse.
Udgangspunktet var trængsel på store events, og resultatet er CrowdControl, hvor deltagere frivilligt deler deres position fra telefonen, og arrangøren følger antallet af deltagere i eventets zoner live i et dashboard.
At vi selv har valgt casen, har givet os et stort ejerskab, men også et ansvar for at afgrænse et problem, som vores vejleder fra starten kaldte ambitiøst.

Den faglige kompleksitet har igen været markant højere end semestret før.
Hvor vi sidste semester udviklede et klient-/serversystem, har vi i år udviklet et distribueret system med en mobil webapp, to servere skrevet i henholdsvis Java og C\#, et dashboard og to databaser, der kommunikerer gennem flere forskellige netværksprotokoller.
Det har krævet, at vi ikke kun mestrer de enkelte dele, men forstår, hvordan grænsefladerne mellem dem påvirker hele systemet.

Vi har bygget videre på de arbejdsformer, vi har opbygget gennem de tidligere semestre.
Rollerne som Scrum Master og Product Owner blev fordelt fra projektets start, vi har siddet fysisk samlet på alle projektdage, og kombinationen af Unified Process som overordnet ramme og Scrum som dagligt styringsværktøj har givet et struktureret forløb.
Samtidig er gruppen blevet styrket af et nyt medlem, og vi har brugt kunstig intelligens som et fast værktøj i udviklingen, hvilket begge dele har udfordret os på flere måder.

Rapporten bevæger sig fra samarbejdet i gruppen over projektets forløb til det, vi tager med os videre.
Først reflekterer vi over gruppearbejdet (@gruppearbejde) og projektopstarten (@projektopstart), herunder casen, teori og etik og det undersøgende forarbejde.
Derefter beskrives projektets udførelse med fremdrift, metoder og læringspunkter (@projektudfoerelse), efterfulgt af gruppemedlemmernes personlige refleksioner (@personlige-refleksioner) og vores refleksioner over vejledningen (@vejledning).
Til sidst samles der op i en konklusion (@konklusion) og en række anbefalinger til fremtidige projekter (@anbefalinger).
Bilag henvises til med bogstav og findes i oversigten bagerst i rapporten.
