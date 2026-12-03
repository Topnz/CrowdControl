// ============================================================
//  PROJEKTRAPPORT – hovedfil
//  Her samles kapitlerne. Selve teksten skrives i /kapitler.
//  Navne, vejledere, dato osv. rettes i /faelles/gruppe.typ
// ============================================================

#import "../skabelon/via-rapport.typ": *
#import "../faelles/gruppe.typ": gruppe

#show: via-rapport.with(
  titel: "Projektrapport",
  gruppe: gruppe,
  // Kopiér tallet fra GitHub Actions-opsummeringen (se README)
  antal-tegn: "00.000",
)

#include "kapitler/01-resume.typ"
#include "kapitler/02-indledning.typ"
#include "kapitler/03-analyse.typ"
#include "kapitler/04-design.typ"
#include "kapitler/05-implementering.typ"
#include "kapitler/06-test.typ"
#include "kapitler/07-diskussion.typ"
#include "kapitler/08-konklusion.typ"
#include "kapitler/09-anbefalinger.typ"

#tegn-slut() // alt herefter tælles ikke med i antal tegn

#include "kapitler/10-referencer-bilag.typ"
