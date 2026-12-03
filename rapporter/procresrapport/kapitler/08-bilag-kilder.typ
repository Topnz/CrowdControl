#import "../../skabelon/via-rapport.typ": *

= Bilag & Kilder

Alle bilag refererer til den afleverede mappe "Main Project Folder". #lorem(25)

== Bilag

// Tilføj bilag med #bilag("bogstav", [beskrivelse og placering])
#bilag("A", [Mødereferater, Alle (C. Scrum & Projekt Håndtering > C.2 Møder)])
#bilag("B", [Mødereferater, Sprint Planning (C. Scrum & Projekt Håndtering > C.2 Møder)])
#bilag("C", [Gruppekontrakt (D. Materiale)])

== Kilder

// Kilderne hentes fra kilder.bib. Kun de kilder, I henviser til
// med @nøgle i teksten, kommer med. Vil I have alle med, så
// tilføj  full: true  i parentesen.
#bibliography("../kilder.bib")
