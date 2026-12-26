#!/usr/bin/env bash
# The spells made from the approved drafts (GM7 step A4; Docs/Game/Magic.md, "How it works", step A4; Tools/Spells/README.md): reads
# Docs/Port-Tasks/12_Spell_Rework/ and writes each spell's head, its record without its parts, into Tools/Spells/heads/. It stops, with the
# file and the line, at a number it doesn't use. With --check it changes nothing and fails when a committed file isn't what it writes.
# When it has changed something in Assets/Data/, run make-data-pack.sh.
#   Tools/Scripts/make-spells.sh [--check | --self-test]
set -euo pipefail
source "$(dirname "$0")/env.sh"
usage() { echo "usage: make-spells.sh [--check | --self-test]" >&2; exit 2; }
[ $# -le 1 ] || usage
spells="$STATVENTURE_SOURCE/Tools/Spells"
# -B: no __pycache__ beside the scripts.
case "${1:-}" in
  "" | --check) exec python3 -B "$spells/make.py" "$@" ;;
  --self-test) exec python3 -B "$spells/self_test.py" ;;
  *) usage ;;
esac
