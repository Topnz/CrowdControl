// ============================================================
//  PROCESRAPPORT – hovedfil
//  Her samles kapitlerne. Selve teksten skrives i /kapitler.
//  Navne, vejledere, dato osv. rettes i /faelles/gruppe.typ
//  Kapitlernes rækkefølge er rækkefølgen af #include herunder;
//  numrene på kapitler og figurer følger automatisk med.
// ============================================================

#import "../skabelon/via-rapport.typ": *
#import "../faelles/gruppe.typ": gruppe

#show: via-rapport.with(
  titel: "Procesrapport",
  gruppe: gruppe,
  // Kopiér tallet fra GitHub Actions-opsummeringen (se README)
  antal-tegn: "XXX",
)

#include "kapitler/indledning.typ"
#include "kapitler/gruppearbejde.typ"
#include "kapitler/projektopstart.typ"
#include "kapitler/projektudfoerelse.typ"
#include "kapitler/personlige-refleksioner.typ"
#include "kapitler/vejledning.typ"
#include "kapitler/konklusion.typ"

#tegn-slut() // alt herefter tælles ikke med i antal tegn

#include "kapitler/bilag-kilder.typ"
