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

// Mål aflæst fra sidste semesters Word-rapport
#let venstre = 3cm
#let hoejre = 3cm
#let streg-y = 2.7cm // sidehovedets vandrette streg

// ------------------------------------------------------------
//  Små hjælpefunktioner I kan bruge i kapitlerne
// ------------------------------------------------------------

// Synlig note til gruppen, f.eks. #todo[Mangler kilde]
// Husk at fjerne dem inden aflevering (GitHub Action advarer).
#let todo(tekst) = highlight(fill: rgb("#ffe08a"))[*TODO:* #tekst]

// Et punkt i bilagslisten:
//   #bilag("A", [Mødereferater (C. Scrum > C.2 Møder)])
#let bilag(bogstav, beskrivelse) = block(below: 1.4em, breakable: false)[
  Bilag #bogstav: \
  #emph(beskrivelse)
]

// Markerer hvor tegntællingen slutter (sæt den lige før bilag/kilder).
// Tællingen starter automatisk efter indholdsfortegnelsen.
#let tegn-slut() = context [#metadata(here().page()) <tegn-slut>]

// ------------------------------------------------------------
//  Forside
// ------------------------------------------------------------
#let forside(titel, gruppe, antal-tegn) = {
  set par(justify: false, spacing: 1.7em)
  set align(center)

  text(14pt, weight: "bold", gruppe.institution)
  v(3cm)
  text(14pt, weight: "bold")[#gruppe.projekt - #titel]
  v(2.6cm)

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
    margin: (top: 5.0cm, bottom: 3cm, left: venstre, right: hoejre),
    background: {
      // Tekst i sidehovedet
      place(top + left, dx: venstre, dy: streg-y - 0.6cm,
        box(width: 21cm - venstre - hoejre, height: 0.5cm,
          align(left + bottom, text(7pt)[#gruppe.projekt - #titel])))
      // Streg
      place(top + left, dx: venstre, dy: streg-y,
        line(length: 21cm - venstre - hoejre, stroke: 0.5pt))
      // Logo (stikker lidt ud i højre margen – ligesom i Word-versionen)
      place(top + left, dx: 17cm, dy: 0.6cm,
        image("via-logo.png", width: 1.95cm))
    },
    footer: context align(right, text(7pt, counter(page).display())),
    footer-descent: 55%,
  )

  // --- Brødtekst: Arial 11, 1,5 linjeafstand, lige margener, dansk orddeling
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
  show figure.caption: set text(8pt, style: "italic")
  show figure.caption: set par(justify: false)
  show figure.caption: it => align(left, it)
  show figure: set block(above: 1.8em, below: 1.8em)
  show figure.where(kind: table): set figure.caption(position: top)
  show figure.where(kind: raw): set figure(supplement: [Kode])

  // --- Tabeller: tynde streger, 10 pkt, fed overskriftsrække
  set table(stroke: 0.5pt, inset: (x: 6pt, y: 5pt), align: left + horizon)
  show table: set text(10pt)
  show table: set par(justify: false, leading: 0.45em)
  show table.cell.where(y: 0): set text(weight: "bold")
  set table(fill: (_, y) => if y == 0 { luma(235) })

  // --- Kode
  show raw: set text(font: kodeskrift, size: 9pt)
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
  //  Forside + indholdsfortegnelse (romertal)
  // ==========================================================
  set page(numbering: "i")
  forside(titel, gruppe, antal-tegn)
  pagebreak()

  {
    show outline.entry: set block(above: 1.05em)
    show outline.entry.where(level: 1): set block(above: 1.05em)
    set outline.entry(fill: repeat([.], gap: 0.1em))
    outline(title: [Indholdsfortegnelse], indent: 0.45cm, depth: 3)
  }

  // ==========================================================
  //  Selve rapporten (arabiske sidetal fra 1)
  // ==========================================================
  set page(numbering: "1")
  counter(page).update(1)
  context [#metadata(here().page()) <tegn-start>]

  body
}
