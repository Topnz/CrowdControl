// ============================================================
//  PROCESRAPPORT – hovedfil
//  Her samles kapitlerne. Selve teksten skrives i /kapitler.
//  Navne, vejledere, dato osv. rettes i /faelles/gruppe.typ
// ============================================================

#import "../skabelon/via-rapport.typ": *
#import "../faelles/gruppe.typ": gruppe

#show: via-rapport.with(
  titel: "Procesrapport",
  gruppe: gruppe,
  // Kopiér tallet fra GitHub Actions-opsummeringen (se README)
  antal-tegn: "00.000",
)

#include "kapitler/01-indledning.typ"
#include "kapitler/02-gruppearbejde.typ"
#include "kapitler/03-projektopstart.typ"
#include "kapitler/04-projektudfoerelse.typ"
#include "kapitler/05-personlige-refleksioner.typ"
#include "kapitler/06-vejledning.typ"
#include "kapitler/07-konklusion.typ"


#include "kapitler/08-bilag-kilder.typ"

#tegn-slut() // alt herefter tælles ikke med i antal tegn
