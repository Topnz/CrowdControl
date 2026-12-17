// ============================================================
//  VIA-RAPPORTSKABELON
//  Fælles layout for proces- og projektrapporten.
//  Normalt behøver I ikke røre denne fil – ret i stedet
//  /faelles/gruppe.typ og kapitelfilerne.
// ============================================================

// Arial bruges hvis den findes (Windows/Mac). Ellers bruges
// Liberation Sans, som har præcis samme mål som Arial, så
// layoutet bliver ens på alle maskiner og i GitHub Actions.
#let skrift = ("Arial", "Liberation Sans")
#let kodeskrift = ("Courier New", "Liberation Mono", "DejaVu Sans Mono")

// Mål aflæst fra sidste semesters Word-rapport, dog med
// Words standardmargen på 2,5 cm i siderne (i stedet for 3 cm)
#let venstre = 2.5cm
#let hoejre = 2.5cm
#let streg-y = 2.7cm // sidehovedets vandrette streg
#let logo-bredde = 1.6cm // logoet i sidehovedet
#let tab = 0.43cm // indrykning pr. overskriftsniveau (ca. 4 mellemrum i Arial 11)
#let top-margen = streg-y + 1.5cm // teksten starter 1,5 cm under stregen
#let bund-margen = 3cm
// Et billede i en figur må højst være så højt, at det og billedteksten
// kan stå på én side (sidens tekstområde minus 2,5 cm til billedteksten).
#let billede-maks-hoejde = 29.7cm - top-margen - bund-margen - 2.5cm

// ------------------------------------------------------------
//  Små hjælpefunktioner I kan bruge i kapitlerne
// ------------------------------------------------------------

// Synlig note til gruppen: skriv XXX direkte i teksten,
// f.eks. "XXX mangler kilde". Det markeres gult (se via-rapport).
// Husk at fjerne dem inden aflevering (GitHub Action advarer).

// Et punkt i bilagslisten:
//   #bilag("A", [Mødereferater (C. Scrum > C.2 Møder)])
#let bilag(bogstav, beskrivelse) = block(below: 1.4em, breakable: false)[
  Bilag #bogstav: \
  #emph(beskrivelse)
]

// ------------------------------------------------------------
//  Forside
// ------------------------------------------------------------
#let forside(titel, gruppe, antal-tegn) = {
  set par(justify: false, spacing: 1.7em)
  set align(center)

  v(2 * 1.7em) // to linjers luft over "VIA University College"
  text(16pt, weight: "bold", gruppe.institution)
  v(3cm - 3 * 1.7em) // tre linjer mindre under den end oprindeligt
  text(16pt, weight: "bold")[#gruppe.projekt - #titel]
  v(2.6cm - 1.7em) // én linje mindre under titlen end oprindeligt

  for (navn, nr) in gruppe.medlemmer [
    #navn (#nr) \
  ]
  v(1.2cm)
  [Vejledere: \ ]
  for v in gruppe.vejledere [#v \ ]

  v(1fr)
  if antal-tegn != none [Antal tegn: #antal-tegn]
  parbreak()
  gruppe.uddannelse
  parbreak()
  gruppe.semester
  parbreak()
  gruppe.dato
  v(0.5cm)
}

// ------------------------------------------------------------
//  Selve skabelonen
// ------------------------------------------------------------
#let via-rapport(
  titel: "Rapport",
  gruppe: (:),
  antal-tegn: none,
  body,
) = {
  set document(
    title: gruppe.projekt + " - " + titel,
    author: gruppe.medlemmer.map(m => m.at(0)),
  )

  // --- Side: A4, sidehoved med logo og streg, sidetal nederst til højre
  set page(
    paper: "a4",
    margin: (top: top-margen, bottom: bund-margen, left: venstre, right: hoejre),
    background: {
      // Tekst i sidehovedet
      place(top + left, dx: venstre, dy: streg-y - 0.6cm,
        box(width: 21cm - venstre - hoejre, height: 0.5cm,
          align(left + bottom, text(9pt)[#gruppe.projekt - #titel])))
      // Streg
      place(top + left, dx: venstre, dy: streg-y,
        line(length: 21cm - venstre - hoejre, stroke: 0.5pt))
      // Logo: højre kant flugter med stregens højre ende, og det står
      // lige over stregen (logoet er næsten kvadratisk, så højde ≈ bredde)
      place(top + left, dx: 21cm - hoejre - logo-bredde,
        dy: streg-y - 0.15cm - logo-bredde,
        image("via-logo.png", width: logo-bredde))
    },
    // Forside og indholdsfortegnelse har intet sidetal (se længere nede)
    footer: none,
    footer-descent: 55%,
  )

  // --- Brødtekst: Arial 11, 1,5 linjeafstand, lige margener, dansk orddeling
  // XXX i teksten er en note til gruppen og markeres gult
  show "XXX": it => highlight(fill: rgb("#ffe08a"), strong(it))

  set text(
    font: skrift, size: 11pt, lang: "da", region: "dk",
    top-edge: "ascender", bottom-edge: "descender",
  )
  set par(justify: true, leading: 0.78em, spacing: 1.88em)

  // --- Overskrifter: "1. Indledning", "2.1 Individuelle bidrag", "4.2.1 Scrum"
  set heading(numbering: (..n) => {
    let n = n.pos()
    if n.len() == 1 { numbering("1.", ..n) } else { numbering("1.1", ..n) }
  })
  show heading: set text(weight: "bold")
  show heading: set par(justify: false)
  show heading: set block(above: 2.4em, below: 1.5em)
  show heading.where(level: 1): set text(14pt)
  show heading.where(level: 2): set text(12pt)
  show heading.where(level: 3): set text(11pt)
  show heading.where(level: 4): set text(11pt, style: "italic")
  show heading.where(level: 5): set text(11pt, style: "italic")
  // Overskrifter rykkes ind (tab, ca. 4 mellemrum) for hvert niveau under
  // kapitlet (2): 2.1 én gang, 2.1.1 to gange osv. Brødteksten står i margenen.
  // Blokken bygges her selv (nummer + titel), da Typst ikke kan indrykke
  // overskriftens egen blok; afstand, skrift og kursiv følger reglerne ovenfor.
  show heading: it => {
    let antal = it.level - 1
    if antal < 1 { return it }
    block(sticky: true, inset: (left: antal * tab), {
      if it.numbering != none {
        counter(heading).display(it.numbering)
        h(0.3em)
      }
      it.body
    })
  }
  // Hvert kapitel starter på en ny side, og figurnumre starter forfra
  show heading.where(level: 1): it => {
    pagebreak(weak: true)
    counter(figure.where(kind: image)).update(0)
    counter(figure.where(kind: table)).update(0)
    counter(figure.where(kind: raw)).update(0)
    it
  }

  // --- Henvisninger til overskrifter: @metoder -> "afsnit 4.2", @indledning -> "kapitel 1"
  show ref: it => {
    let el = it.element
    if el != none and el.func() == heading {
      let n = counter(heading).at(el.location())
      link(el.location())[#if el.level == 1 [kapitel] else [afsnit] #numbering("1.1", ..n)]
    } else { it }
  }

  // --- Figurer og tabeller: "Figur 2.2: ..." i lille kursiv
  set figure(numbering: n => numbering("1.1", counter(heading).get().first(), n))
  set figure.caption(separator: [: ])
  // Billeder i figurer fylder hele tekstbredden, og højden følger bredden.
  // Bliver billedet derved højere end billede-maks-hoejde, gøres det i
  // stedet netop så højt, og bredden følger højden.
  // (Skriv ikke width: eller height: i image(...) – det vinder over reglen.)
  // En flydende figur (placement: top/bottom/auto) springes over: layout()
  // forhindrer den i at flyde, så den sætter selv sin størrelse.
  show figure.where(kind: image): it => if it.placement != none { it } else { layout(plads => {
    let fuld = measure(block(width: plads.width, {
      set image(width: 100%)
      it.body
    }))
    if fuld.height > billede-maks-hoejde {
      set image(height: billede-maks-hoejde)
      it
    } else {
      set image(width: 100%)
      it
    }
  }) }
  // Billedteksten fylder også hele tekstbredden, med lige margener
  show figure.caption: set text(8pt, style: "italic")
  show figure.caption: set par(justify: true)
  show figure.caption: it => block(width: 100%, align(left, it))
  show figure: set block(above: 1.8em, below: 1.8em)
  // Tabeller må knække over flere sider; billedteksten står under, som ved andre figurer
  show figure.where(kind: table): set block(breakable: true)
  show figure.where(kind: raw): set figure(supplement: [Kode])

  // --- Tabeller: tynde streger, 10 pkt, fed overskriftsrække
  set table(stroke: 0.5pt, inset: (x: 6pt, y: 5pt), align: left + horizon)
  show table: set text(10pt)
  show table: set par(justify: false, leading: 0.45em)
  show table.cell.where(y: 0): set text(weight: "bold")
  set table(fill: (_, y) => if y == 0 { luma(235) })

  // --- Kode
  // Kodeblokke er 11 pkt. Kode i teksten får samme størrelse som teksten omkring
  // den: 11 i brødteksten, 10 i tabeller og 8 i billedtekster. 1.25em ophæver
  // Typsts indbyggede 0.8em for raw.
  show raw: set text(font: kodeskrift)
  show raw.where(block: true): set text(size: 11pt)
  show raw.where(block: false): set text(size: 1.25em)
  show raw.where(block: true): set par(justify: false, leading: 0.5em)
  show raw.where(block: true): set align(left)
  show raw.where(block: true): block.with(
    width: 100%, inset: 8pt, radius: 2pt, fill: luma(246),
    stroke: (left: 2pt + luma(200)),
  )

  // --- Lister og links
  set list(indent: 0.6em, body-indent: 0.6em)
  set enum(indent: 0.6em, body-indent: 0.6em)
  // (kun links til hjemmesider bliver blå – ikke henvisninger i rapporten)
  show link: it => if type(it.dest) == str {
    underline(text(fill: rgb("#0563C1"), it))
  } else { it }

  // --- Kildehenvisninger
  set bibliography(style: "apa", title: none)

  // ==========================================================
  //  Forside + indholdsfortegnelse (uden sidetal)
  // ==========================================================
  forside(titel, gruppe, antal-tegn)
  pagebreak()

  {
    show outline.entry: set block(above: 1.05em)
    show outline.entry.where(level: 1): set block(above: 1.05em)
    set outline.entry(fill: repeat([.], gap: 0.1em))
    outline(title: [Indholdsfortegnelse], indent: 0.45cm, depth: 5)
  }

  // ==========================================================
  //  Selve rapporten (arabiske sidetal fra 1)
  // ==========================================================
  set page(
    numbering: "1",
    footer: context align(right, text(9pt, counter(page).display())),
  )
  counter(page).update(1)

  body
}
