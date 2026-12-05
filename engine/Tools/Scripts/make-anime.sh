#!/usr/bin/env bash
# The anime family's Blender scripts (GM3 step 2; Tools/Models/anime/; Docs/Game/Arms.md, "How it works", step 2), in
# Blender 5.2, headless (Tools/Scripts/blender.sh: $STATVENTURE_BLENDER, the pinned 5.2.0 by default; never the Flatpak's
# 5.3), always with 8 threads. On the PC only (no Blender in the cloud: the tests use what is committed).
#   make-anime.sh build [name ...]    builds the models manifest.json names (all by default) into their places,
#                                     Assets/Models/anime/
#   make-anime.sh check [name ...]    builds them into a scratch folder and proves each equals what is committed (byte
#                                     for byte); fails on any difference
#   make-anime.sh render --out <folder> --name <stem> --model <glb> [study.py's options]
#                                     renders a model of the family in the look study's toon look, as the manager's
#                                     sheets of the fit bodies were drawn (study.py: --hair <glb>, --views, --scale,
#                                     --clip <name>@<seconds>, --sway <degrees>) into <folder>/<stem>-<view>.png
set -euo pipefail
source "$(dirname "$0")/env.sh"
ANIME="$STATVENTURE_SOURCE/Tools/Models/anime"
BLENDER_THREADS=8
command="${1:-}"
[ -n "$command" ] && shift

case "$command" in
  build)
    source "$STATVENTURE_SCRIPTS/blender.sh"
    blender_run "$ANIME/build.py" -- "$STATVENTURE_SOURCE" "$@"
    ;;
  check)
    source "$STATVENTURE_SCRIPTS/blender.sh"
    scratch="$(mktemp -d "${TMPDIR:-/tmp}/statventure-anime-check.XXXXXX")"
    trap 'rm -rf "$scratch"' EXIT
    blender_run "$ANIME/build.py" -- "$STATVENTURE_SOURCE" --check "$scratch" "$@"
    ;;
  render)
    out="" pass=()
    while [ $# -gt 0 ]; do
      case "$1" in
        --out) out="$2"; shift 2 ;;
        --model|--hair) pass+=("$1" "$(cd "$(dirname "$2")" && pwd)/$(basename "$2")"); shift 2 ;;
        *) pass+=("$1"); shift ;;
      esac
    done
    [ -n "$out" ] || { echo "render needs --out <folder>" >&2; exit 2; }
    mkdir -p "$out"
    out="$(cd "$out" && pwd)"
    source "$STATVENTURE_SCRIPTS/blender.sh"
    blender_run "$ANIME/study.py" -- --out "$out" "${pass[@]}"
    ;;
  *)
    echo "usage: make-anime.sh build [name ...] | check [name ...] | render --out <folder> --name <stem> --model <glb> [options]" >&2
    exit 2
    ;;
esac
