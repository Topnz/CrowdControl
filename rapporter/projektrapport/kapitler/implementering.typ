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

= Implementering

#lorem(10)

== Implementeringsprincipper

XXX Note: Gennemgå Law of Demeter (LoD), Curly's Law (gør én ting), DRY og KISS, med et konkret eksempel fra koden til hvert princip.
Afhængighedsreglen (alle pile peger indad), som håndhæves af Maven-moduler og .NET-projektreferencer, kan bruges som eksempel på et princip, der ikke kun er en aftale.

== Mobile App

#lorem(10)

== Datavalidering

#lorem(10)

== Købaseret kommunikation

XXX Note: Beskriv den købaserede kommunikation med AMQP og RabbitMQ.
Positioner går fra ingestion-serveren til processing-serveren gennem køen `positions`.
Event-ændringer går den anden vej gennem topic-exchangen `event-changes` (routing keys `event.created`, `event.updated` og `event.deleted`) til ingestion-serverens egen kø `ingestion.event-changes`.
Fortæl, hvad køen giver: de to servere er afkoblet, og ændringer venter i den holdbare kø, hvis ingestion-serveren er nede.
Kontrakten er `contracts/asyncapi/messaging.yaml`.

== Blazor WebAssembly

XXX Note: Dashboardet er en selvstændig statisk side i Blazor WebAssembly (C\# der kører i browseren) med sin egen solution i `dashboard/`.
Skriv lidt om REST: dashboardet henter og ændrer events og zoner over REST (`IEventsApi`, `HttpEventsApi`) efter kontrakten `contracts/openapi/processing-api.yaml`, mens det live heatmap kommer over SignalR.
Under udvikling kan dashboardet køre mod fakes med `?feed=fake`, så det ikke behøver Api'et.

== Entity Framework Core

#lorem(10)
