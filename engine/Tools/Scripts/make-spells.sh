#!/usr/bin/env bash
# The spells made from the approved drafts (GM7 step A4; Docs/Game/Magic.md, "How it works", step A4; Tools/Spells/README.md): reads
# Docs/Port-Tasks/12_Spell_Rework/ and old-game/objects/spells.json and writes each spell's head, its record without its parts, into
# Tools/Spells/heads/. It stops, with the file and the line, at anything of a head that it can't read or doesn't use; what a rule line says about
# the parts it keeps word by word, whatever numbers are in it. With --check it changes nothing and fails when a committed file isn't what it
# writes. With --self-test it breaks a copy of the drafts and sees that it stops each time.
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
