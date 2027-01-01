#!/usr/bin/env bash
# Where the trees, rocks and ruins of the map stand (GM4 step D4; Docs/Assets.md, "Where things stand"): works them out from
# the regions' rules (scatter and features), the things' stances and the baked ground into world/placed, an entry a region, in
# engine/Assets/Packs/scatter.pak, with the packer (Release). The same bytes on every machine and on any number of threads.
# Then data.pak's game side of the mod check is made again (make-data-pack.sh), as after any pack that changes.
# Run it after make-world-pack.sh whenever a region's scatter, features, zones, roads, places or sites changed or a thing's
# stance, and after make-ground-pack.sh. A pack that is out of date does no harm but to the time the game needs to load: it
# works such a region out itself. With --check it changes nothing and fails when the committed places aren't what the rules
# give now.
#   Tools/Scripts/make-scatter-pack.sh [--check]
set -euo pipefail
source "$(dirname "$0")/env.sh"
packs="$STATVENTURE_SOURCE/Assets/Packs"
pack="$packs/scatter.pak"
for needed in world ground; do
  [ -f "$packs/$needed.pak" ] || { echo "make-scatter-pack.sh: no $packs/$needed.pak (make-$needed-pack.sh)" >&2; exit 1; }
done
check=""
if [ "${1:-}" = "--check" ]; then check="--check"; shift; fi
[ $# -eq 0 ] || { echo "usage: make-scatter-pack.sh [--check]" >&2; exit 2; }
dotnet build "$STATVENTURE_SOURCE/Tools/Packer" -c Release -v quiet -nologo -clp:ErrorsOnly
packer=("dotnet" "$STATVENTURE_SOURCE/Tools/Packer/bin/Release/net10.0/Packer.dll")
[ -z "$check" ] || exec "${packer[@]}" strew --check "$packs"
fresh="$pack.$$.tmp"
rm -f -- "$fresh"
trap 'rm -f -- "$fresh"' EXIT
"${packer[@]}" strew "$packs" "$fresh"
mv -f -- "$fresh" "$pack"
"$STATVENTURE_SCRIPTS/make-data-pack.sh"
