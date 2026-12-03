#!/usr/bin/env bash
# Tæller (cirka) antal tegn inkl. mellemrum i rapportens brødtekst:
# fra første kapitel til markøren #tegn-slut() i main.typ.
# Sidehoved og sidetal tælles ikke med.
#
# Brug:  scripts/tegn.sh procesrapport
# Kræver: typst og pdftotext (poppler-utils). Kører automatisk i GitHub Actions.
set -euo pipefail
export LC_ALL=C.UTF-8

rapport="$1"
pdf="pdf/$rapport.pdf"
q() { typst query --root . --font-path fonts "$rapport/main.typ" "$1" --field value --one 2>/dev/null; }

start=$(q "<tegn-start>")
slut=$(q "<tegn-slut>" || echo "")
[ -z "$slut" ] && slut=$(pdfinfo "$pdf" 2>/dev/null | awk '/^Pages:/ {print $2}')

pdftotext -enc UTF-8 -f "$start" -l "$slut" "$pdf" - \
  | awk 'BEGIN{ny=1} /\f/{ny=1; sub(/\f/,"")} { if (ny && $0!="") {ny=0; next} print }' \
  | grep -v -x -E '[[:space:]]*[0-9]+[[:space:]]*' \
  | tr '\n' ' ' | tr -s ' ' | wc -m
