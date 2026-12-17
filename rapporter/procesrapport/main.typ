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
  // Kopiér tallet fra GitHub Actions-opsummeringen (se README.)
  antal-tegn: "94.606",
)

#include "kapitler/resume.typ"
#include "kapitler/indledning.typ"
#include "kapitler/gruppearbejde.typ"
#include "kapitler/projektopstart.typ"
#include "kapitler/projektudfoerelse.typ"
#include "kapitler/personlige-refleksioner.typ"
#include "kapitler/vejledning.typ"
#include "kapitler/konklusion.typ"
#include "kapitler/anbefalinger.typ"
// Tegntællingen (scripts/tegn.sh) tæller kun kapitel 1 (Resumé) til og med kapitel 9
// (Anbefalinger): disse to markeringer giver dem den første og den sidste side.
#context [#metadata(locate(<resume>).page()) <tegn-start>]
#context [#metadata(here().page()) <tegn-slut>]
#include "kapitler/bilag.typ"
#include "kapitler/kilder.typ"
