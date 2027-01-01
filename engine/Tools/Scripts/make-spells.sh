#!/usr/bin/env bash
# The spells made from the approved drafts (GM7 steps A4 to A6; Docs/Game/Magic.md, "How it works", steps A4 and A5; Tools/Spells/README.md):
# reads Docs/Port-Tasks/12_Spell_Rework/, old-game/objects/spells.json and Tools/Spells/parts/, and what a draft says of a reaction or a status in
# Assets/Data/data/battle/. It writes each spell that has its parts into Assets/Data/data/spells/, and of the others the head, the record without
# its parts, into Tools/Spells/heads/. It stops, with the file and the line, at anything it can't read or doesn't use: every number of a draft gets
# into the record or is named as left out. With --check it changes nothing and fails when a committed file isn't what it writes. With --self-test
# it breaks a copy of the drafts and the parts and sees that it stops each time.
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
