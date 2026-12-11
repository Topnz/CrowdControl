#!/usr/bin/env bash
# Tæller (cirka) antal tegn inkl. mellemrum i hele rapporten:
# forside, indholdsfortegnelse, sidehoveder, sidetal, kapitler, bilag og kilder.
# Flere mellemrum og linjeskift i træk tæller som ét mellemrum.
#
# Brug:  scripts/tegn.sh procesrapport
# Kræver: pdftotext (poppler-utils). Kører automatisk i GitHub Actions.
set -euo pipefail
export LC_ALL=C.UTF-8

pdf="pdf/$1.pdf"
pdftotext -enc UTF-8 "$pdf" - | tr '\n\f' '  ' | tr -s ' ' | wc -m
