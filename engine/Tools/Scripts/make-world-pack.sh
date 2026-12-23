#!/usr/bin/env bash
# The world pack (GM4 step A5; Docs/Assets.md, "The world's records"): packs engine/Assets/World, the world as its entries'
# JSON forms at their paths (world/regions, links, climates, weather, seasons, covers, continent: written from the old game's modules by the
# game's tests' converter, STATVENTURE_WORLD_DATA=write, and filled by hand since) and the land's description with its grey
# picture (world/land, imported), into engine/Assets/Packs/world.pak with the packer (Release), which knows the game's
# record kinds. Made anew each time, into a new file put in the old one's place, so the same folder gives the same bytes on
# every machine; the game's tests hold the committed pack to that (WorldDataTests). Then data.pak's game side of the mod
# check is made again (make-data-pack.sh), as after any pack that changes.
#   Tools/Scripts/make-world-pack.sh
set -euo pipefail
source "$(dirname "$0")/env.sh"
[ $# -eq 0 ] || { echo "usage: make-world-pack.sh" >&2; exit 2; }
world="$STATVENTURE_SOURCE/Assets/World"
packs="$STATVENTURE_SOURCE/Assets/Packs"
pack="$packs/world.pak"
[ -d "$world" ] || { echo "make-world-pack.sh: no folder $world" >&2; exit 1; }
dotnet build "$STATVENTURE_SOURCE/Tools/Packer" -c Release -v quiet -nologo -clp:ErrorsOnly
mkdir -p "$packs"
fresh="$pack.$$.tmp"
rm -f -- "$fresh"
trap 'rm -f -- "$fresh"' EXIT
dotnet "$STATVENTURE_SOURCE/Tools/Packer/bin/Release/net10.0/Packer.dll" pack "$world" "$fresh"
mv -f -- "$fresh" "$pack"
"$STATVENTURE_SCRIPTS/make-data-pack.sh"
