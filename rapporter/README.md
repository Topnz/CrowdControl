# Rapporter (Typst)

Proces- og projektrapporten til CrowdControl. Begge bruger samme skabelon, som er bygget efter layoutet fra sidste semesters procesrapport. Den har sidehoved med VIA-logo og streg, forside, indholdsfortegnelse med romertal og Arial 11 med 1,5 linjeafstand.

```
rapporter/
├── faelles/gruppe.typ          ← navne, studienumre, vejledere, dato (ret her først)
├── skabelon/via-rapport.typ    ← layoutet (normalt ikke nødvendigt at røre)
├── procesrapport/
│   ├── main.typ                ← samler kapitlerne + "antal tegn" til forsiden
│   ├── kapitler/01-…typ        ← her skriver I
│   ├── billeder/
│   └── kilder.bib
├── projektrapport/             ← samme opbygning
├── fonts/                      ← Liberation Sans/Mono (samme mål som Arial/Courier New)
└── scripts/tegn.sh             ← tegntælling (bruges af GitHub Actions)
```

PDF'erne bygges af `.github/workflows/rapporter.yml` i repo-roden.

## Kom i gang

1. Installér udvidelsen **Tinymist Typst** i VS Code (`myriad-dreamin.tinymist`).
2. Åbn `rapporter/procesrapport/main.typ` og klik på forhåndsvisningsikonet øverst til højre (eller `Ctrl+K V`).
3. Når I skriver i en kapitelfil, skal forhåndsvisningen stadig vise hele rapporten. Åbn `main.typ` og kør kommandoen **"Typst: Pin the main file to the currently opened document"** (`Ctrl+Shift+P`). Så følger forhåndsvisningen med, mens I skriver i kapitlerne.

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
| Figur | se `procesrapport/kapitler/02-gruppearbejde.typ` |
| Tabel | se `projektrapport/kapitler/03-analyse.typ` |
| Kode | se `projektrapport/kapitler/05-implementering.typ` |
| Bilag | `#bilag("A", [Beskrivelse (mappe > undermappe)])` |
| Note til gruppen | `#todo[Mangler kilde]` (vises gult og giver en advarsel i GitHub) |
| Tegnene `<` `>` `#` `@` `*` `_` | skriv `\<`, `\>`, `\#`, `\@`, `\*`, `\_` |

Figurer og tabeller nummereres automatisk pr. kapitel (Figur 2.1, Tabel 3.1), og indholdsfortegnelsen opdaterer sig selv. Billeder henvises relativt til kapitelfilen, f.eks. `image("../billeder/klassediagram.svg")`.

## Arbejdsgang i Git

- **Skriv én sætning pr. linje.** PDF'en ser ens ud, men diffs bliver lette at læse, og merge-konflikter forsvinder næsten.
- Rapportarbejde i sin egen branch (f.eks. `docs/procesrapport-gruppearbejde`) og merge via pull request, ligesom koden. Brug kommentarer i PR'en til feedback i stedet for track changes.
- Hver person har sit eget afsnit i "Personlige refleksioner", så I aldrig redigerer de samme linjer.
- Billeder lægges i rapportens `billeder/`-mappe. Brug SVG eller PNG, og helst SVG til diagrammer, fordi de forbliver skarpe.

## GitHub Actions

Workflowet `rapporter` kører kun, når noget i `rapporter/` ændres:

- **Hent PDF'erne:** fanen *Actions* → seneste `rapporter`-kørsel → *Artifacts* → `rapporter`.
- **Antal tegn:** står i kørslens opsummering. Kopiér tallet ind i `antal-tegn:` i `main.typ`, så kommer det på forsiden. Tællingen går fra kapitel 1 til `#tegn-slut()` i `main.typ`. Det er et estimat, så tjek jeres uddannelses regler for, hvad der tæller med.
- **Aflevering:** *Actions* → *rapporter* → *Run workflow*, og skriv et navn, f.eks. `aflevering-1`. Så oprettes et tag og en Release med præcis de PDF'er, I afleverede.

## Skrifttyper

Skabelonen bruger Arial, hvis den er installeret (Windows/Mac). Ellers bruges Liberation Sans fra `fonts/`, som har nøjagtig de samme mål, så sideskift bliver ens lokalt og på GitHub. En advarsel om `unknown font family: arial` er derfor helt ufarlig.
