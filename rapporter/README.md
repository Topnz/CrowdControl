# Rapporter (Typst)

Proces- og projektrapporten til CrowdControl. Begge bruger samme skabelon, som er bygget efter layoutet fra sidste semesters procesrapport. Den har sidehoved med VIA-logo og streg, forside, indholdsfortegnelse og Arial 11 med 1,5 linjeafstand. Forside og indholdsfortegnelse har ingen sidetal; sidetallene starter med 1 ved første kapitel.

```
rapporter/
├── faelles/gruppe.typ          ← navne, studienumre, vejledere, dato (ret her først)
├── skabelon/via-rapport.typ    ← layoutet (normalt ikke nødvendigt at røre)
├── procesrapport/
│   ├── main.typ                ← samler kapitlerne + "antal tegn" til forsiden
│   ├── kapitler/….typ          ← her skriver I (ét kapitel pr. fil)
│   ├── billeder/
│   └── kilder.bib
├── projektrapport/             ← samme opbygning
├── fonts/                      ← Liberation Sans/Mono (samme mål som Arial/Courier New)
└── scripts/tegn.sh             ← tegntælling (bruges af GitHub Actions)
```

PDF'erne bygges af `.github/workflows/rapporter.yml` i repo-roden.

Kapitelfilerne har ingen numre i navnet. Rækkefølgen er rækkefølgen af `#include`-linjerne i `main.typ`: flyt en linje for at flytte et kapitel, så følger kapitel-, afsnits- og figurnumre automatisk med. Et nyt kapitel er en ny fil i `kapitler/` plus en `#include`-linje.

## Kom i gang

1. Installér udvidelsen **Tinymist Typst** i VS Code (`myriad-dreamin.tinymist`).
2. Åbn `rapporter/procesrapport/main.typ` og klik på forhåndsvisningsikonet øverst til højre (eller `Ctrl+K V`).
3. Når I skriver i en kapitelfil, skal forhåndsvisningen stadig vise hele rapporten. Åbn `main.typ` og kør kommandoen **"Typst: Pin the main file to the currently opened document"** (`Ctrl+Shift+P`). Så følger forhåndsvisningen med, mens I skriver i kapitlerne.
4. Stavekontrol på dansk: installér **Code Spell Checker** (`streetsidesoftware.code-spell-checker`) og **Danish - Code Spell Checker** (`streetsidesoftware.code-spell-checker-danish`). `rapporter/cspell.json` slår dansk og engelsk til for rapportfilerne, så "hedder" og "gammel" ikke markeres som fejl. Uden den danske udvidelse kender stavekontrollen kun engelsk.

Fra terminalen (hvis Typst CLI er installeret), stående i `rapporter/`:

```bash
typst watch --root . procesrapport/main.typ pdf/procesrapport.pdf
```

`--root .` er nødvendig, fordi kapitlerne henter skabelonen fra `../skabelon`.

## Snydeark

| Det vil I have | Skriv |
|---|---|
| Nyt afsnit | en tom linje |
| Kapitel / afsnit / underafsnit | `= Titel`, `== Titel`, `=== Titel` |
| Fed / kursiv | `*fed*`, `_kursiv_` |
| Punktliste / nummereret liste | `- punkt`, `+ punkt` |
| Fyldtekst | `#lorem(50)` |
| Kildehenvisning | `@meyer2014` (nøglen fra `kilder.bib`) |
| Henvis til afsnit | `== Metoder <metoder>` og så `@metoder` → "afsnit 4.2" |
| Figur | se eksemplet under tabellen |
| Tabel | se eksemplet under tabellen |
| Kode | se eksemplet under tabellen |
| Bilag | `#bilag("A", [Beskrivelse (mappe > undermappe)])` |
| Note til gruppen | `XXX Mangler kilde` (XXX vises gult og giver en advarsel i GitHub) |
| Tegnene `<` `>` `#` `@` `*` `_` | skriv `\<`, `\>`, `\#`, `\@`, `\*`, `\_` |

Figurer og tabeller nummereres automatisk pr. kapitel (Figur 2.1, Tabel 3.1), og indholdsfortegnelsen opdaterer sig selv. Billeder henvises relativt til kapitelfilen, f.eks. `image("../billeder/klassediagram.svg")`. Et billede i en `#figure` fylder automatisk hele tekstbredden, og højden følger bredden. Ville billedet derved blive højere end en side, gøres det i stedet så højt, at det og billedteksten netop kan stå på én side, og bredden følger højden. Skriv derfor ikke `width:` eller `height:` i `image(...)`; det slår reglen fra.

Figur med billedtekst. `<fig:usecase>` er et label, så `@fig:usecase` i teksten bliver til "Figur 3.1":

```typst
#figure(
  image("../billeder/use-case.svg"),
  caption: [Samlet use-case diagram.],
) <fig:usecase>
```

Tabel. `columns` angiver kolonnebredder (`auto` = så smal som muligt, `1fr` = resten af pladsen). Første række bliver automatisk fed med grå baggrund, og billedteksten står under tabellen. En lang tabel knækker over flere sider; skriv overskriftsrækken i `table.header(...)`, så den gentages øverst på hver side:

```typst
#figure(
  table(
    columns: (auto, 1fr, auto),
    table.header([ID], [Krav], [Prioritet]),
    [K1], [Som arrangør vil jeg kunne oprette et event.], [Høj],
  ),
  caption: [Udvalgte funktionelle krav.],
) <tab:krav>
```

Kode med syntaksfremhævning. Skriv sproget efter de tre backticks (`java`, `csharp`, `sql` …). Uden `#figure` får koden intet nummer:

````typst
#figure(
  ```csharp
  public interface IPositionSource { }
  ```,
  caption: [Porten for positioner.],
) <kode:port>
````

## Arbejdsgang i Git

- **Skriv én sætning pr. linje.** PDF'en ser ens ud, men diffs bliver lette at læse, og merge-konflikter forsvinder næsten.
- Rapportarbejde i sin egen branch (f.eks. `docs/procesrapport-gruppearbejde`) og merge via pull request, ligesom koden. Brug kommentarer i PR'en til feedback i stedet for track changes.
- Hver person har sit eget afsnit i "Personlige refleksioner", så I aldrig redigerer de samme linjer.
- Billeder lægges i rapportens `billeder/`-mappe. Brug SVG eller PNG, og helst SVG til diagrammer, fordi de forbliver skarpe.

## GitHub Actions

Workflowet `rapporter` kører kun, når noget i `rapporter/` ændres:

- **Hent PDF'erne:** fanen *Actions* → seneste `rapporter`-kørsel → *Artifacts* → `rapporter`.
- **Antal tegn:** står i kørslens opsummering. Kopiér tallet ind i `antal-tegn:` i `main.typ` i stedet for `"XXX"`, så kommer det på forsiden. Indtil da giver `XXX` en advarsel i Actions, så det ikke bliver glemt. Tællingen tager kun kapitel 1 (Resumé) til og med kapitel 9 (Anbefalinger) med, i begge rapporter. Forside, indholdsfortegnelse, sidehoved, sidefod, bilag og kilder tælles ikke. Siderne findes med markeringerne `<tegn-start>` og `<tegn-slut>` i `main.typ`, så de skal blive stående efter `anbefalinger.typ`. Flere mellemrum eller linjeskift i træk tæller som ét mellemrum, og tekst inde i billeder (PNG) tælles ikke. Det er et estimat fra `pdftotext`.
- **Aflevering:** *Actions* → *rapporter* → *Run workflow*, og skriv et navn, f.eks. `aflevering-1`. Så oprettes et tag og en Release med præcis de PDF'er, I afleverede.

## Skrifttyper

Skabelonen bruger Arial, hvis den er installeret (Windows/Mac). Ellers bruges Liberation Sans fra `fonts/`, som har nøjagtig de samme mål, så sideskift bliver ens lokalt og på GitHub. En advarsel om `unknown font family: arial` er derfor helt ufarlig.
