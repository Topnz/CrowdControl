#import "../../skabelon/via-rapport.typ": *

= Referencer & Bilag

== Referencer

// Kun kilder, I henviser til med @nøgle, kommer med.
// full: true viser alle kilder i filen.
#bibliography("../kilder.bib", full: true)

== Bilag

#bilag("A", [Projektbeskrivelse (A. Projektbeskrivelse)])
#bilag("B", [Use-case beskrivelser, fuldt format (B. Analyse)])
#bilag("C", [Klassediagram i fuld størrelse (C. Design)])
