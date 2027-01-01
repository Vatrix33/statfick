#!/usr/bin/env bash
# Land for a region of Assets/World that lies in the sea (GM4 step B5; Docs/Game/World.md, "How it works", "B5"): grows the
# continent's picture, Assets/World/world/land, by the region's rectangle with a coast by its seed, joined to a coast near it. Every point
# that was land stays as it is, to the byte; it refuses to cover the water of a boat's way, a harbour, a pier or a river's mouth, and
# names every stretch of shore that is inland now. The description beside the picture keeps the region and the seed; to try another seed
# put both files back first (git checkout -- Assets/World/world/land).
#   Tools/Scripts/grow-land.sh <region> <seed>
# Then make-world-pack.sh and make-ground-pack.sh. (A mod's region: packer land --mod.)
set -euo pipefail
source "$(dirname "$0")/env.sh"
[ $# -eq 2 ] || { echo "usage: grow-land.sh <region> <seed>" >&2; exit 2; }
world="$STATVENTURE_SOURCE/Assets/World"
dotnet build "$STATVENTURE_SOURCE/Tools/Packer" -c Release -v quiet -nologo -clp:ErrorsOnly
packer=("dotnet" "$STATVENTURE_SOURCE/Tools/Packer/bin/Release/net10.0/Packer.dll")
# The records as they are now, packed beside, so world.pak needn't be current.
scratch="$(mktemp -d)"
trap 'rm -rf -- "$scratch"' EXIT
"${packer[@]}" pack "$world" "$scratch/world.pak" > /dev/null
"${packer[@]}" land "$scratch" "$world/world/land/continent.land.json" "$1" "$2"
