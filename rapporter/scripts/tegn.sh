#!/usr/bin/env bash
# Tæller (cirka) antal tegn inkl. mellemrum i rapportens kapitel 1 (Resumé) til og med
# kapitel 9 (Anbefalinger). Forside, indholdsfortegnelse, sidehoved, sidefod, bilag og
# kilder tælles ikke med.
#
# Siderne findes med typst query: main.typ markerer kapitel 1's første side med <tegn-start>
# og kapitel 9's sidste side med <tegn-slut>. Bilag og Kilder starter altid på en ny side.
# På hver side læses kun tekstområdet mellem sidehovedets streg og sidetallet.
# Flere mellemrum og linjeskift i træk tæller som ét mellemrum.
#
# Brug (fra rapporter/, efter at PDF'en er bygget til pdf/):  scripts/tegn.sh procesrapport
# Kræver: typst og pdftotext fra poppler-utils. Kører automatisk i GitHub Actions.
set -euo pipefail
export LC_ALL=C.UTF-8

rapport="$1"
pdf="pdf/$rapport.pdf"

side() {
  typst query --root . --font-path fonts --ignore-system-fonts \
    "$rapport/main.typ" "<$1>" --field value --one
}
start=$(side tegn-start)
slut=$(side tegn-slut)

# Tekstområdet i punkter på en A4-side (595 x 842, -r 72 gør 1 pixel = 1 punkt):
# sidehovedets streg ligger 77 pt fra toppen, og brødteksten starter 119 pt fra toppen;
# brødteksten slutter 85 pt fra bunden (757 pt), og sidetallet står ca. 800 pt fra toppen.
# Beskæringen fra 95 til 775 pt har luft til begge sider.
pdftotext -enc UTF-8 -r 72 -x 0 -y 95 -W 596 -H 680 -f "$start" -l "$slut" "$pdf" - \
  | tr '\n\f' '  ' | tr -s ' ' | wc -m
