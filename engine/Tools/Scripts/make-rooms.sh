#!/usr/bin/env bash
# All of the shops' rooms as finished pictures (GM6 step C2; Docs/Game/Towns.md, "What is left of the rooms"): make-room.sh for every room, hour
# and family, scene by scene: the oak room first, then the others from what Blender measured of it (--after), then what was measured is deleted.
#   make-rooms.sh --out <folder> [--rooms <room>,...] [--hours day,dusk,night] [--regions oak,sandstone,granite,basalt] [--size 1.5] [--samples 32]
# A picture that is there already with what moves in it is kept, so the same command goes on where it was cut off; delete a picture to have
# it anew. A scene needs about 1 GB beside the pictures while it is made, and all 84 take some five hours on four cores.
# <folder>/rooms.txt lists them at the end: their size in pixels and in bytes (another machine's Blender gives other bytes).
# Then make-rooms-pack.sh --moves <folder>.
set -euo pipefail
scripts="$(cd "$(dirname "$0")" && pwd)"
usage() { sed -n 's/^#   //p' "$0" >&2; exit 2; }
out="" rooms=smithy,store,apothecary,tailor,armshall,emporium,laboratory hours=day,dusk,night regions=oak,sandstone,granite,basalt size=1.5 samples=32
while [ $# -gt 0 ]; do
  [ $# -gt 1 ] || usage
  case "$1" in
    --out) out="$2" ;;
    --rooms) rooms="$2" ;;
    --hours) hours="$2" ;;
    --regions) regions="$2" ;;
    --size) size="$2" ;;
    --samples) samples="$2" ;;
    *) usage ;;
  esac
  shift 2
done
[ -n "$out" ] || usage
mkdir -p "$out"
out="$(cd "$out" && pwd)"
picture() { if [ "$2" = oak ]; then echo "$out/$1-$3"; else echo "$out/$1-$2-$3"; fi; }
missing=0
for room in ${rooms//,/ }; do
  for hour in ${hours//,/ }; do
    want=()
    for region in ${regions//,/ }; do
      at="$(picture "$room" "$region" "$hour")"
      { [ -s "$at.png" ] && [ -s "$at-moves.json" ]; } || want+=("$region")
    done
    [ ${#want[@]} -gt 0 ] || continue
    # One other family alone is measured for itself: the oak room before it would take longer.
    [ "${want[*]}" = "${want[0]}" ] || want=(oak $(printf '%s\n' "${want[@]}" | grep -vx oak))
    for region in "${want[@]}"; do
      echo "$(date -u +%T) $room $region $hour"
      if ! "$scripts/make-room.sh" "$room" --out "$out" --region "$region" --hours "$hour" --size "$size" --samples "$samples" > "$out/make-$room-$region-$hour.log" 2>&1; then
        echo "failed: $room $region $hour (make-$room-$region-$hour.log)" >&2
        missing=1
        at="$(picture "$room" "$region" "$hour")"
        rm -f -- "$at.png" "$at-moves.png" "$at-moves.json"
      else
        rm -f -- "$out/make-$room-$region-$hour.log"
      fi
    done
    for region in "${want[@]}"; do rm -rf -- "$out/passes-$room-$region-$hour"; done
  done
done
python3 - "$out" <<'P'
import os, re, sys
from PIL import Image
folder = sys.argv[1]
with open(os.path.join(folder, "rooms.txt"), "w") as listing:
    for name in sorted(os.listdir(folder)):
        if re.fullmatch(r"[a-z-]+-(day|dusk|night)\.png", name):
            path = os.path.join(folder, name)
            width, height = Image.open(path).size
            listing.write(f"{name} {width}x{height} {os.path.getsize(path)}\n")
P
exit $missing
