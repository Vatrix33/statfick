#!/usr/bin/env bash
# The data pack (GM2-P4; Docs/Game/Hero.md, "How it works", step 1): packs engine/Assets/Data, the game's data as its
# entries' JSON forms at their paths (data/races/<id>.json: the races, written from the old game's races.json by the
# game's tests' converter, STATVENTURE_RACE_DATA=write), into engine/Assets/Packs/data.pak with the packer (Release),
# which knows the game's record kinds. The pack is made anew each time (into a new file, then put in the old one's
# place: no stored bytes taken over from it), so the same folder gives the same bytes on every machine; the game's
# tests hold the committed pack to that (RaceDataTests).
# Since GM3 step 18's batch 2a it also writes the mod check's game side (the user's Q196; Docs/Assets.md, "The mod
# check's game side, shipped"), Assets/Data/data/mods/game-results.json, made over every game pack in Assets/Packs as the
# game mounts them (data.pak's own entry left out of its hash), and packs again until it holds what the packs give: run it
# after any pack changes. With --check it changes nothing and fails when data.pak's game side isn't what the packs give
# now (a pack or a check changed); the game's tests check the same (GameCheckResultsTests).
#   Tools/Scripts/make-data-pack.sh [--check]
set -euo pipefail
source "$(dirname "$0")/env.sh"
data="$STATVENTURE_SOURCE/Assets/Data"
packs="$STATVENTURE_SOURCE/Assets/Packs"
pack="$packs/data.pak"
results="$data/data/mods/game-results.json"
[ -d "$data" ] || { echo "make-data-pack.sh: no folder $data" >&2; exit 1; }
dotnet build "$STATVENTURE_SOURCE/Tools/Packer" -c Release -v quiet -nologo -clp:ErrorsOnly
packer=("dotnet" "$STATVENTURE_SOURCE/Tools/Packer/bin/Release/net10.0/Packer.dll")
if [ "${1:-}" = "--check" ]; then
  exec "${packer[@]}" game-results --check "$packs"
fi
[ $# -eq 0 ] || { echo "usage: make-data-pack.sh [--check]" >&2; exit 2; }
mkdir -p "$packs" "$(dirname "$results")"
fresh="$pack.$$.tmp"
made="$results.$$.tmp"
rm -f -- "$fresh" "$made"
trap 'rm -f -- "$fresh" "$made"' EXIT
pack_data() {
  "${packer[@]}" pack "$data" "$fresh"
  mv -f -- "$fresh" "$pack"
}
pack_data
# The game side over the packs as they are now; packed again while it changes (its own entry is outside what it hashes
# and nothing reads it, so once is enough; three times at most).
for _ in 1 2 3; do
  "${packer[@]}" game-results "$packs" "$made"
  if [ -f "$results" ] && cmp -s "$made" "$results"; then
    rm -f -- "$made"
    exit 0
  fi
  mv -f -- "$made" "$results"
  pack_data
done
echo "make-data-pack.sh: the game side still changes after packing it three times" >&2
exit 1
