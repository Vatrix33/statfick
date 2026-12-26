#!/usr/bin/env bash
# The map's ground (GM4 step B5; Docs/Assets.md, "The map's tiles"): bakes the continent out of world.pak's records and land
# and the regions' ground (Assets/Ground) into its tiles, world/tiles, in engine/Assets/Packs/ground.pak, with the packer
# (Release). The bake takes about 15 s on eight threads and 1.6 GB, the whole script 90 s and 2.4 GB; the same bytes on
# every machine and on any number of threads. It names the places on land where a region's picture has no ground (they take
# the nearest it has): a new region with a hole in its picture shows there. Then data.pak's game side of the mod check is
# made again (make-data-pack.sh), as after any pack that changes.
# Run it after make-world-pack.sh whenever the land, a region's place, roads, places or sites (they keep their region's ground), its
# river, its colours' names, the borders or world/tiling changed, and after make-old-ground.sh. With --check it changes
# nothing and fails when the committed tiles aren't what the bake makes now.
#   Tools/Scripts/make-ground-pack.sh [--check]
set -euo pipefail
source "$(dirname "$0")/env.sh"
ground="$STATVENTURE_SOURCE/Assets/Ground"
packs="$STATVENTURE_SOURCE/Assets/Packs"
pack="$packs/ground.pak"
[ -f "$packs/world.pak" ] || { echo "make-ground-pack.sh: no $packs/world.pak (make-world-pack.sh)" >&2; exit 1; }
check=""
if [ "${1:-}" = "--check" ]; then check="--check"; shift; fi
[ $# -eq 0 ] || { echo "usage: make-ground-pack.sh [--check]" >&2; exit 2; }
dotnet build "$STATVENTURE_SOURCE/Tools/Packer" -c Release -v quiet -nologo -clp:ErrorsOnly
packer=("dotnet" "$STATVENTURE_SOURCE/Tools/Packer/bin/Release/net10.0/Packer.dll")
[ -z "$check" ] || exec "${packer[@]}" bake --check "$packs" "$ground"
fresh="$pack.$$.tmp"
rm -f -- "$fresh"
trap 'rm -f -- "$fresh"' EXIT
"${packer[@]}" bake "$packs" "$ground" "$fresh"
mv -f -- "$fresh" "$pack"
"$STATVENTURE_SCRIPTS/make-data-pack.sh"
