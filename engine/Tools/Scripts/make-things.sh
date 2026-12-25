#!/usr/bin/env bash
# The things a town sells, as models (GM6 steps C3 to C6; Tools/Models/things/, its README): flasks, ingredients, traps,
# Camping Supplies, the carriage, the cauldron, the anvil; built in Blender 5.2, headless (blender.sh). Samples until the user has chosen: into a folder, in no pack.
#   make-things.sh <folder> [name, family or "variants" ...]     builds the .glb files and things.json (their tones, poses, rarities) there
set -euo pipefail
source "$(dirname "$0")/env.sh"
[ -n "${1:-}" ] || { echo "usage: make-things.sh <folder> [name, family or variants ...]" >&2; exit 2; }
mkdir -p "$1"
folder="$(cd "$1" && pwd)"
shift
source "$STATVENTURE_SCRIPTS/blender.sh"
blender_run "$STATVENTURE_SOURCE/Tools/Models/things/build.py" -- "$folder" "$@"
