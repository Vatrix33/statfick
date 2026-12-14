#!/usr/bin/env bash
# The forged items' part families (GM3 step 18; Tools/Models/weapon-parts/, Tools/Models/caster-parts/; Docs/Game/Arms.md,
# "How it works", step 18): the manager's approved step 9 builders, each family's models built in Blender 5.2, headless
# (Tools/Scripts/blender.sh: $STATVENTURE_BLENDER, the pinned 5.2.0 by default), always with 8 threads, and packed, a pack
# per family (the user's Q138): weapon-parts into Assets/Packs/models-weapons.pak, caster-parts into
# Assets/Packs/models-casters.pak, each model the record at models/<its path> (the packer's model importer, as
# make-models-pack.sh packs Assets/Models). Only the packs are committed (the user's Q139): the .glb files are made in a
# scratch folder of the run's own and removed after. On the PC only (no Blender in the cloud: the tests read the packs).
#   make-parts.sh build [family ...]        builds the families (both by default) and writes their packs (each made
#                                           anew, into a new file put in the old one's place)
#   make-parts.sh check [family ...]        builds them afresh into scratch, packs them there and proves each committed
#                                           pack the same bytes; fails on any difference
#   make-parts.sh glb <folder> [family [path prefix ...]]
#                                           builds the .glb files only, into <folder>/<path>.glb (kept: for the
#                                           references' Blender side and for pictures)
set -euo pipefail
source "$(dirname "$0")/env.sh"
MODELS="$STATVENTURE_SOURCE/Tools/Models"
PACKS="$STATVENTURE_SOURCE/Assets/Packs"
BLENDER_THREADS=8
declare -A PACK_OF=([weapon-parts]=models-weapons [caster-parts]=models-casters)
command="${1:-}"
[ -n "$command" ] && shift

families() {
  if [ $# -eq 0 ]; then
    echo weapon-parts caster-parts
  else
    for family in "$@"; do
      [ -n "${PACK_OF[$family]:-}" ] || { echo "make-parts.sh: no family $family (weapon-parts, caster-parts)" >&2; exit 2; }
    done
    echo "$@"
  fi
}

# build_family <family> <folder> [path prefix ...]: the family's .glb files into <folder>/<path>.glb.
build_family() {
  local family="$1" folder="$2" log
  shift 2
  log="$(mktemp "${TMPDIR:-/tmp}/statventure-parts-log.XXXXXX")"
  blender_run "$MODELS/$family/build.py" -- "$STATVENTURE_SOURCE" "$folder" "$@" >"$log"
  grep -v '^wrote .*\.glb$' "$log" || true    # a line a model is too many
  rm -f -- "$log"
}

# pack_family <family> <glb folder> <pack file>: the family's models packed (laid out under models/ in a folder of
# their own, the packer's input).
pack_family() {
  local family="$1" glbs="$2" pack="$3" input
  input="$(mktemp -d "${TMPDIR:-/tmp}/statventure-parts-pack.XXXXXX")"
  mkdir -p "$input/models"
  cp -r "$glbs/$family" "$input/models/"
  dotnet "$STATVENTURE_SOURCE/Tools/Packer/bin/Release/net10.0/Packer.dll" pack "$input" "$pack"
  rm -rf -- "$input"
}

case "$command" in
  build|check)
    source "$STATVENTURE_SCRIPTS/blender.sh"
    # No MSBuild node or build server left behind: run under the shared Blender lock, one would keep its descriptor and
    # hold the lock for its idle time.
    export MSBUILDDISABLENODEREUSE=1 DOTNET_CLI_USE_MSBUILD_SERVER=0
    dotnet build "$STATVENTURE_SOURCE/Tools/Packer" -c Release -v quiet -nologo -clp:ErrorsOnly -p:UseSharedCompilation=false
    scratch="$(mktemp -d "${TMPDIR:-/tmp}/statventure-parts.XXXXXX")"
    trap 'rm -rf -- "$scratch"' EXIT
    failed=0
    for family in $(families "$@"); do
      build_family "$family" "$scratch/glb"
      pack="${PACK_OF[$family]}"
      if [ "$command" = build ]; then
        mkdir -p "$PACKS"
        pack_family "$family" "$scratch/glb" "$scratch/$pack.pak"
        mv -f -- "$scratch/$pack.pak" "$PACKS/$pack.pak"
        echo "wrote $PACKS/$pack.pak ($(stat -c %s "$PACKS/$pack.pak") bytes)"
      else
        pack_family "$family" "$scratch/glb" "$scratch/$pack.pak"
        if cmp -s "$scratch/$pack.pak" "$PACKS/$pack.pak"; then
          echo "same Assets/Packs/$pack.pak"
        else
          echo "Error: Assets/Packs/$pack.pak isn't what the $family family's scripts make (Tools/Scripts/make-parts.sh build $family)" >&2
          failed=1
        fi
      fi
    done
    exit "$failed"
    ;;
  glb)
    [ -n "${1:-}" ] || { echo "glb needs a folder" >&2; exit 2; }
    mkdir -p "$1"
    folder="$(cd "$1" && pwd)"
    shift
    source "$STATVENTURE_SCRIPTS/blender.sh"
    if [ $# -eq 0 ]; then
      for family in $(families); do build_family "$family" "$folder"; done
    else
      family="$(families "$1")"
      shift
      build_family "$family" "$folder" "$@"
    fi
    ;;
  *)
    echo "usage: make-parts.sh build [family ...] | check [family ...] | glb <folder> [family [path prefix ...]]" >&2
    exit 2
    ;;
esac
