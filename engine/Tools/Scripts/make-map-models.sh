#!/usr/bin/env bash
# The world map's models (GM4 step C7; Tools/Models/map/; Docs/Game/World.md, "How it works", C7): the approved
# builders' trees, buildings, landmarks, relics, rocks, ground cover, houses and regions' towns, each at three levels, built in Blender 5.2, headless
# (Tools/Scripts/blender.sh: $STATVENTURE_BLENDER, the pinned 5.2.0 by default), always with 8 threads, and packed into
# Assets/Packs/models-map.pak, each model the record at models/map/<family>/<name>-<level> (the packer's model importer, as
# make-parts.sh packs the forged items' families). Only the pack is committed: the .glb files are made in a scratch folder
# of the run's own (about 15 MB) and removed after. On the PC only (no Blender in the cloud: the tests read the pack). What
# the slots look like, which model a thing on the map has and where the ground opens are records (Assets/World/world/looks
# and models; make-world-pack.sh).
#   make-map-models.sh build                builds the models and writes the pack (made anew, into a new file put in the old
#                                           one's place), then data.pak's game side of the mod check (make-data-pack.sh)
#   make-map-models.sh check                builds them afresh into scratch, packs them there and proves the committed pack
#                                           the same bytes; fails on any difference
#   make-map-models.sh glb <folder> [path prefix ...]
#                                           builds the .glb files only, into <folder>/map/<family>/<name>-<level>.glb (kept),
#                                           those whose path (map/trees/broad-1-near) starts with a prefix given
#   make-map-models.sh sheets [sheet ...]   renders the sheets the engine is held to (Reference/map-scenes.json, written by
#                                           the game's tests, MapModelReferenceTests, with STATVENTURE_MAP_SCENES=write;
#                                           git-ignored, its hash committed) from the models built afresh, into
#                                           Tests/Statventure.Tests/Golden/r3d-map-*.png (and -ink.png): all, or those named
set -euo pipefail
source "$(dirname "$0")/env.sh"
MODELS="$STATVENTURE_SOURCE/Tools/Models/map"
PACK="$STATVENTURE_SOURCE/Assets/Packs/models-map.pak"
BLENDER_THREADS=8
command="${1:-}"
[ -n "$command" ] && shift

# build_glb <folder> [path prefix ...]
build_glb() {
  local folder="$1" log
  shift
  log="$(mktemp "${TMPDIR:-/tmp}/statventure-map-log.XXXXXX")"
  blender_run "$MODELS/build.py" -- "$folder" "$@" >"$log" || { cat "$log" >&2; rm -f -- "$log"; return 1; }
  grep -v '^wrote .*\.glb$' "$log" || true    # a line a model is too many
  rm -f -- "$log"
}

# pack_glb <glb folder> <pack file>: laid out under models/, the packer's input.
pack_glb() {
  local input="$1.pack"
  # No MSBuild node or build server left behind (one would keep a caller's lock's descriptor for its idle time).
  export MSBUILDDISABLENODEREUSE=1 DOTNET_CLI_USE_MSBUILD_SERVER=0
  dotnet build "$STATVENTURE_SOURCE/Tools/Packer" -c Release -v quiet -nologo -clp:ErrorsOnly -p:UseSharedCompilation=false
  mkdir -p "$input/models"
  cp -r "$1/map" "$input/models/map"
  dotnet "$STATVENTURE_SOURCE/Tools/Packer/bin/Release/net10.0/Packer.dll" pack "$input" "$2" >/dev/null </dev/null
}

scratch_folder() {
  scratch="$(mktemp -d "${TMPDIR:-/tmp}/statventure-map.XXXXXX")"
  trap 'rm -rf -- "$scratch"' EXIT
}

case "$command" in
  build|check)
    [ $# -eq 0 ] || { echo "make-map-models.sh $command takes nothing more: the pack is made whole" >&2; exit 2; }
    source "$STATVENTURE_SCRIPTS/blender.sh"
    scratch_folder
    build_glb "$scratch/glb"
    pack_glb "$scratch/glb" "$scratch/models-map.pak"
    if [ "$command" = build ]; then
      mv -f -- "$scratch/models-map.pak" "$PACK"
      echo "wrote $PACK ($(stat -c %s "$PACK") bytes)"
      "$STATVENTURE_SCRIPTS/make-data-pack.sh"
    elif cmp -s "$scratch/models-map.pak" "$PACK"; then
      echo "same Assets/Packs/models-map.pak"
    else
      echo "Error: Assets/Packs/models-map.pak isn't what the map's scripts make (Tools/Scripts/make-map-models.sh build)" >&2
      exit 1
    fi
    ;;
  glb)
    [ -n "${1:-}" ] || { echo "glb needs a folder" >&2; exit 2; }
    mkdir -p "$1"
    folder="$(cd "$1" && pwd)"
    shift
    source "$STATVENTURE_SCRIPTS/blender.sh"
    build_glb "$folder" "$@"
    ;;
  sheets)
    scenes="$STATVENTURE_SOURCE/Tests/Statventure.Tests/Reference/map-scenes.json"
    golden="$STATVENTURE_SOURCE/Tests/Statventure.Tests/Golden"
    [ -f "$scenes" ] || { echo "no $scenes: run the game's tests with STATVENTURE_MAP_SCENES=write (MapModelReferenceTests)" >&2; exit 1; }
    source "$STATVENTURE_SCRIPTS/blender.sh"
    scratch_folder
    build_glb "$scratch/glb" >/dev/null
    python3 - "$scenes" "$scratch/glb" "$scratch/map-scenes.json" <<'PY'
import json, sys
source, models, copy = sys.argv[1:4]
data = json.load(open(source))
data["modelFolder"] = models
json.dump(data, open(copy, "w"))
PY
    blender_run "$STATVENTURE_SOURCE/Tools/BlenderReference/render_scenes.py" -- "$scratch/map-scenes.json" "$golden" "$scratch/glow" "$@"
    python3 "$STATVENTURE_SOURCE/Tools/BlenderReference/compose_glow.py" "$scratch/map-scenes.json" "$golden" "$scratch/glow"
    ;;
  *)
    echo "usage: make-map-models.sh build | check | glb <folder> [path prefix ...] | sheets [sheet ...]" >&2
    exit 2
    ;;
esac
