// ============================================================
//  PROJEKTRAPPORT – hovedfil
//  Her samles kapitlerne. Selve teksten skrives i /kapitler.
//  Navne, vejledere, dato osv. rettes i /faelles/gruppe.typ
//  Kapitlernes rækkefølge er rækkefølgen af #include herunder;
//  numrene på kapitler og figurer følger automatisk med.
// ============================================================

#import "../skabelon/via-rapport.typ": *
#import "../faelles/gruppe.typ": gruppe

#show: via-rapport.with(
  titel: "Projektrapport",
  gruppe: gruppe,
  // Kopiér tallet fra GitHub Actions-opsummeringen (se README)
  antal-tegn: "119.438",
)

#include "kapitler/resume.typ"
#include "kapitler/indledning.typ"
#include "kapitler/analyse.typ"
#include "kapitler/design.typ"
#include "kapitler/implementering.typ"
#include "kapitler/test.typ"
#include "kapitler/diskussion.typ"
#include "kapitler/konklusion.typ"
#include "kapitler/anbefalinger.typ"
// Tegntællingen (scripts/tegn.sh) tæller kun kapitel 1 (Resumé) til og med kapitel 9
// (Anbefalinger): disse to markeringer giver dem den første og den sidste side.
#context [#metadata(locate(<resume>).page()) <tegn-start>]
#context [#metadata(here().page()) <tegn-slut>]
#include "kapitler/bilag.typ"
#include "kapitler/kilder.typ"
