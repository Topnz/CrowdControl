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

Anbefalingerne bygger på begrænsningerne i @diskussion og er delt i, hvad der bør gøres før brug, hvad der gør systemet mere robust, og hvad der kan tilføjes ved en udgivelse.

*Før systemet tages i brug* anbefales følgende:

- *Stop delingen, når den ikke har et formål.* Svarer ingestion-serveren 422, kan mobil-appen hente eventet igen med `GET /events/{eventId}` og stoppe delingen ved 404, fordi eventet er slettet eller slut, og ellers fortsætte med eventets nye sluttid og sendeinterval. Det kræver kun en ændring i mobil-appen. For deltagere uden for området bør det afgøres, om delingen skal holde pause eller stoppe, og samtykketeksten skal sige det samme.
- *HTTPS overalt.* Dashboardet og processing-serverens API bør også køre over HTTPS, da login-tokenet ellers sendes ukrypteret, for SignalR endda i forbindelsens URL.
- *Mål de sidste krav.* NFR-P2 og NFR-P4 kan måles ved at lade simulatoren notere, hvornår en position sendes, og sammenligne med dashboardet. Vage acceptkriterier som "straks" i ID-26 bør gøres målbare efter SMART.

*For at gøre systemet mere robust* anbefales følgende:

- *Aktive events i hukommelsen.* Ingestion-serveren kan holde de aktive events i hukommelsen og opdatere dem ud fra event-ændringerne over RabbitMQ, så de fire SQL-opslag pr. position forsvinder. Det fjerner flaskehalsen fra belastningstesten på den bærbare.
- *Flere ingestion-servere.* Rate limiting skal i et fælles lager, før der kan køre flere ingestion-servere, og tidskontrollen bør bruge serverens ur.
- *Version 2 af snapshottet.* Med eventets ID og hver zones ID og niveau kan et omdøbt event følges, hvert dashboard kan nøjes med sit eget event, og reglen om 90~% kan flyttes til domænet. Version 1 kan køre videre, indtil begge sider er opdateret.
*Hvis systemet udgives*, kunne deltagerne se i mobil-appen, hvor der er plads, så de selv spreder sig.
Det kræver, at appen henter antal, og da alle kan gå mod den samme ledige zone, bør den kun vise et groft niveau, fx ledig, næsten fuld og fuld, når arrangøren vælger det.
Funktionen ændrer også systemets rolle fra crowd management mod crowd control, fordi deltagerne påvirkes direkte (@crowd-control).