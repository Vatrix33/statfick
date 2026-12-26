#!/usr/bin/env bash
# The items' model families: the forged ones' (GM3 step 18; Tools/Models/weapon-parts/, caster-parts/, shields/, garments/;
# Docs/Game/Arms.md, "How it works", step 18), the manager's approved step 9 and step 13 builders, and the things a town
# sells and works with (GM6 steps C3 to C6; Tools/Models/things/; Docs/Game/Towns.md, "How it works"): each family's models
# built in Blender 5.2, headless (Tools/Scripts/blender.sh: $STATVENTURE_BLENDER, the pinned 5.2.0 by default), always with
# 8 threads, and packed, a pack per family (the user's Q138): weapon-parts into Assets/Packs/models-weapons.pak,
# caster-parts into models-casters.pak, shields into models-shields.pak, things into models-things.pak, and the garments (the user's Q190 and Q276: each
# armour a list of its pieces' models, a shape stored once per body whoever wears it, in the pack of the maker that wears
# it first; garments/share.py): the heavy armour a pack per maker and sex, models-garments-<maker>-<sex>.pak, and the
# light armour and the clothing a pack per maker and body, models-garments-light-<maker>-<body>.pak (the
# user's Q339 of 2026-12-21) and models-garments-clothing-<maker>-<body>.pak (the user's Q321 of 2026-12-18), so that no
# pack file is past 50 MB (the manager, 2026-12-14); each model the record at models/<its path> (the packer's model importer, as make-models-pack.sh packs
# Assets/Models), each garment the forge.garment record at models/garments/<maker>/<body>/<type>/<rarity>
# (its .json; the clothing's two by its trim's kind and two by its hood, outfits.py's VARIANTS), each thing's thing.look
# record beside its model.
# Only the packs are committed (the user's Q139): the .glb files are made in a scratch folder of the run's own and
# removed after. On the PC only (no Blender in the cloud: the tests read the packs).
#   make-parts.sh build [family ...]        builds the families (all five by default) and writes their packs (each made
#                                           anew, into a new file put in the old one's place)
#   make-parts.sh check [family ...]        builds them afresh into scratch, packs them there and proves each committed
#                                           pack the same bytes; fails on any difference
#   make-parts.sh glb <folder> [family [path prefix ...]]
#                                           builds the .glb files (and the garments' records) only, into <folder>/<path>
#                                           (kept: for the references' Blender side, for pictures, and for pack); the
#                                           garments' units, each maker's own pieces, into <folder>/units/ first, then
#                                           every unit there shared into <folder>/garments/ (as share does)
#   make-parts.sh units <folder> [path prefix ...]
#                                           builds the garments' units only (into <folder>/units/), a unit at a time for a
#                                           caller that lets its lock go between them; share makes the models of them
#   make-parts.sh share <folder>            makes <folder>/garments/ afresh of every unit in <folder>/units/ (no Blender)
#   make-parts.sh pack [--check] <folder> [family ...]
#                                           packs what glb built into <folder> (every model of each family named: built
#                                           whole; of the garments, each category <folder> holds: a category it hasn't
#                                           keeps its committed packs) as build does, or with --check proves the committed
#                                           packs the same (Blender and the packer apart: the packer's dotnet runs outside
#                                           any lock a caller holds for Blender)
set -euo pipefail
source "$(dirname "$0")/env.sh"
MODELS="$STATVENTURE_SOURCE/Tools/Models"
PACKS="$STATVENTURE_SOURCE/Assets/Packs"
BLENDER_THREADS=8
declare -A PACK_OF=([weapon-parts]=models-weapons [caster-parts]=models-casters [shields]=models-shields [garments]=models-garments [things]=models-things)
ALL_FAMILIES="weapon-parts caster-parts shields garments things"
command="${1:-}"
[ -n "$command" ] && shift

families() {
  if [ $# -eq 0 ]; then
    echo $ALL_FAMILIES
  else
    for family in "$@"; do
      [ -n "${PACK_OF[$family]:-}" ] || { echo "make-parts.sh: no family $family ($ALL_FAMILIES)" >&2; exit 2; }
    done
    echo "$@"
  fi
}

# build_family <family> <folder> [path prefix ...]: the family's .glb files into <folder>/<path>.glb (the garments' units
# built, then shared).
build_family() {
  local family="$1" folder="$2"
  if [ "$family" = garments ]; then
    shift 2
    build_units "$folder/units" "$@"
    share_units "$folder"
  else
    run_family "$@"
  fi
}

# share_units <folder>: the units in <folder>/units made the family's models and records in <folder>/garments.
share_units() {
  python3 "$MODELS/garments/share.py" "$STATVENTURE_SOURCE" "$1/units" "$1"
}

# build_units <folder> [path prefix ...]: the garments' units into <folder>; with no prefix every one, a Blender run per
# unit (a maker's armour of a category on a body, two to ten minutes each; build.py --units lists them).
build_units() {
  local folder="$1" unit units
  shift
  if [ $# -eq 0 ]; then
    units=$(env -u DISPLAY -u WAYLAND_DISPLAY "${BLENDER[@]}" -b --factory-startup --python-exit-code 1 \
        --python "$MODELS/garments/build.py" -- --units "$STATVENTURE_SOURCE" 2>&1 | sed -n 's/^unit //p')
    [ -n "$units" ] || { echo "make-parts.sh: the garments family lists no units (build.py --units)" >&2; exit 1; }
    for unit in $units; do
      run_family garments "$folder" "$unit"
    done
  else
    run_family garments "$folder" "$@"
  fi
}

# run_family <family> <folder> [path prefix ...]: the family's builder in Blender.
run_family() {
  local family="$1" folder="$2" log
  shift 2
  log="$(mktemp "${TMPDIR:-/tmp}/statventure-parts-log.XXXXXX")"
  blender_run "$MODELS/$family/build.py" -- "$STATVENTURE_SOURCE" "$folder" "$@" >"$log"
  grep -v '^wrote .*\.glb$' "$log" || true    # a line a model is too many
  rm -f -- "$log"
}

# types_of <category>: the forge's armour types of a category (heavy, light, clothing), from the data.
types_of() {
  (cd "$STATVENTURE_SOURCE/Assets/Data/data/forge/armors" && grep -l "\"category\": \"$1\"" -- *.json | sed 's/\.json$//' | LC_ALL=C sort)
}

# category_of <pack name>: the garments' category a pack of theirs holds (heavy, light, clothing).
category_of() {
  case "$1" in
    models-garments-light-*) echo light ;;
    models-garments-clothing-*) echo clothing ;;
    *) echo heavy ;;
  esac
}

# packs_of <family> <glb folder>: the family's packs, a line each: the pack's name and the family's folders in it (below
# <glb folder>). A family is one pack but the garments: the heavy a pack per maker and sex (each maker's three bodies of a
# sex), the light and the clothing a pack per maker and body (Q339, Q321): the category's types and its pieces' folder
# (outfits.py's PIECES), the shapes it wears first.
packs_of() {
  local family="$1" glbs="$2" maker sex body category prefix pieces folder folders
  if [ "$family" != garments ]; then
    echo "${PACK_OF[$family]} $family"
    return
  fi
  for maker in $(cd "$glbs/garments" && ls -d -- */ | tr -d / | LC_ALL=C sort); do
    for category in heavy light clothing; do
      case "$category" in
        heavy) prefix=models-garments pieces=pieces ;;
        light) prefix=models-garments-light pieces=pieces-light ;;
        clothing) prefix=models-garments-clothing pieces=pieces-clothing ;;
      esac
      for sex in female male; do
        # (the light's and the clothing's packs a body each, the heavy's the sex's three)
        for body in $([ "$category" != heavy ] && (cd "$glbs/garments/$maker" && { ls -d -- human-"$sex"-*/ 2>/dev/null || true; } | tr -d / | LC_ALL=C sort) || echo "human-$sex-*"); do
          folders=""
          for folder in "$pieces" $(types_of "$category"); do
            # shellcheck disable=SC2086
            folders+=$(cd "$glbs" && { ls -d -- garments/"$maker"/$body/"$folder" 2>/dev/null || true; } | LC_ALL=C sort | tr '\n' ' ')
          done
          [ -n "$folders" ] && echo "$prefix-$maker-$([ "$category" != heavy ] && echo "$body" || echo "$sex") $folders"
        done
      done
    done
  done
}

# pack_family <glb folder> <pack file> <folder ...>: the folders' models and records packed (laid out under models/ in a
# folder of their own, the packer's input).
pack_family() {
  local glbs="$1" pack="$2" input folder
  shift 2
  input="$(mktemp -d "${TMPDIR:-/tmp}/statventure-parts-pack.XXXXXX")"
  for folder in "$@"; do
    mkdir -p "$input/models/$(dirname "$folder")"
    cp -r "$glbs/$folder" "$input/models/$folder"
  done
  dotnet "$STATVENTURE_SOURCE/Tools/Packer/bin/Release/net10.0/Packer.dll" pack "$input" "$pack" >/dev/null </dev/null
  rm -rf -- "$input"
}

# pack_families <write|check> <glb folder> <scratch> family ...: each family's packs from what glb built, written into
# Assets/Packs or proved the committed ones; a garments pack not made any more is removed (write) or reported (check).
pack_families() {
  local mode="$1" glbs="$2" scratch="$3" failed=0 family pack folders old
  shift 3
  # No MSBuild node or build server left behind (one would keep a caller's lock's descriptor for its idle time).
  export MSBUILDDISABLENODEREUSE=1 DOTNET_CLI_USE_MSBUILD_SERVER=0
  dotnet build "$STATVENTURE_SOURCE/Tools/Packer" -c Release -v quiet -nologo -clp:ErrorsOnly -p:UseSharedCompilation=false
  mkdir -p "$PACKS"
  for family in "$@"; do
    [ -d "$glbs/$family" ] || { echo "make-parts.sh: no $family in $glbs (make-parts.sh glb $glbs $family)" >&2; return 1; }
    local made=() categories=" "
    while read -r pack folders; do
      made+=("$pack.pak")
      categories+="$(category_of "$pack") "
      # shellcheck disable=SC2086
      pack_family "$glbs" "$scratch/$pack.pak" $folders
      if [ "$mode" = write ]; then
        mv -f -- "$scratch/$pack.pak" "$PACKS/$pack.pak"
        echo "wrote $PACKS/$pack.pak ($(stat -c %s "$PACKS/$pack.pak") bytes)"
      elif cmp -s "$scratch/$pack.pak" "$PACKS/$pack.pak"; then
        echo "same Assets/Packs/$pack.pak"
        rm -f -- "$scratch/$pack.pak"
      else
        echo "Error: Assets/Packs/$pack.pak isn't what the $family family's scripts make (Tools/Scripts/make-parts.sh build $family)" >&2
        failed=1
      fi
    done < <(packs_of "$family" "$glbs")
    if [ "$family" = garments ]; then
      for old in "$PACKS"/models-garments-*.pak; do
        [ -f "$old" ] || continue
        [[ " ${made[*]} " == *" $(basename "$old") "* ]] && continue
        # (a category the folder doesn't hold keeps its packs: the clothing built alone leaves the armour's)
        [[ "$categories" == *" $(category_of "$(basename "$old" .pak)") "* ]] || continue
        if [ "$mode" = write ]; then
          rm -f -- "$old"
          echo "removed $old (no garments of its category, maker and sex or body)"
        else
          echo "Error: Assets/Packs/$(basename "$old") isn't one the garments family makes" >&2
          failed=1
        fi
      done
    fi
  done
  return "$failed"
}

case "$command" in
  build|check)
    source "$STATVENTURE_SCRIPTS/blender.sh"
    scratch="$(mktemp -d "${TMPDIR:-/tmp}/statventure-parts.XXXXXX")"
    trap 'rm -rf -- "$scratch"' EXIT
    list=$(families "$@")
    for family in $list; do build_family "$family" "$scratch/glb"; done
    # shellcheck disable=SC2086
    pack_families "$([ "$command" = build ] && echo write || echo check)" "$scratch/glb" "$scratch" $list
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
  units)
    [ -n "${1:-}" ] || { echo "units needs a folder" >&2; exit 2; }
    mkdir -p "$1/units"
    folder="$(cd "$1" && pwd)"
    shift
    source "$STATVENTURE_SCRIPTS/blender.sh"
    build_units "$folder/units" "$@"
    ;;
  share)
    [ -d "${1:-}/units" ] || { echo "share needs the folder units built into" >&2; exit 2; }
    share_units "$(cd "$1" && pwd)"
    ;;
  pack)
    mode=write
    [ "${1:-}" = --check ] && { mode=check; shift; }
    [ -n "${1:-}" ] || { echo "pack needs the folder glb built into" >&2; exit 2; }
    folder="$(cd "$1" && pwd)"
    shift
    scratch="$(mktemp -d "${TMPDIR:-/tmp}/statventure-parts.XXXXXX")"
    trap 'rm -rf -- "$scratch"' EXIT
    # shellcheck disable=SC2046
    pack_families "$mode" "$folder" "$scratch" $(families "$@")
    ;;
  *)
    echo "usage: make-parts.sh build [family ...] | check [family ...] | glb <folder> [family [path prefix ...]] | units <folder> [path prefix ...] | share <folder> | pack [--check] <folder> [family ...]" >&2
    exit 2
    ;;
esac
