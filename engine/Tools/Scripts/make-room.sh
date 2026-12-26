#!/usr/bin/env bash
# A shop's room as finished pictures (GM6 steps C1 and C2; Tools/Models/rooms/, its README): Blender (Tools/Scripts/blender.sh, 5.2) builds the
# room with that hour's scene (GM6-164: who is there and what they do) and measures its light, then the system's Python (numpy, scipy, Pillow)
# paints the hour from that and cuts out what moves in it (GM6-115).
#   make-room.sh <room> --out <folder> [--region oak|sandstone|granite|basalt] [--hours day,dusk,night] [--size 2] [--samples 64] [--paint-only]
# <room>: smithy, store, apothecary (the town's), armshall, emporium, laboratory (the castle city's Blacksmith, General Store and Apothecary) or
# tailor; sanctum, hall (the Magic Tower's and the Institute's, GM7 step D8, by day so far): scripts of Tools/Models/rooms. All but smithy and
# armshall need the things family, Tools/Models/things/ or ROOM_THINGS.
# The pictures: <folder>/<room>[-<region>]-<hour>.png, 1280 x 900 times --size; what Blender measured stays in <folder>/passes-<room>-<region>-<hour>/
# (some 700 MB at size 2; --paint-only paints it again without Blender). Beside each picture lies what moves in it: <picture>-moves.png and .json.
# A sample until the user has chosen: nothing here goes into Assets/ or the packs.
set -euo pipefail
source "$(dirname "$0")/env.sh"
ROOMS="$STATVENTURE_SOURCE/Tools/Models/rooms"
usage() { sed -n 's/^#   //p' "$0" >&2; exit 2; }
[ $# -gt 0 ] || usage
room="$1" out="" region=oak hours=day,dusk,night size=2 samples=64 paint_only=""
shift
while [ $# -gt 0 ]; do
  case "$1" in
    --out) out="$2"; shift 2 ;;
    --region) region="$2"; shift 2 ;;
    --hours) hours="$2"; shift 2 ;;
    --size) size="$2"; shift 2 ;;
    --samples) samples="$2"; shift 2 ;;
    --paint-only) paint_only=1; shift ;;
    *) usage ;;
  esac
done
[ -n "$out" ] && [ -f "$ROOMS/$room.py" ] || usage
mkdir -p "$out"
out="$(cd "$out" && pwd)"
export PYTHONDONTWRITEBYTECODE=1
[ -n "$paint_only" ] || source "$STATVENTURE_SCRIPTS/blender.sh"
name="$room"
[ "$region" = oak ] || name="$room-$region"
for hour in ${hours//,/ }; do
  passes="$out/passes-$room-$region-$hour"
  if [ -z "$paint_only" ]; then
    mkdir -p "$passes"
    python3 "$ROOMS/faces.py" "$passes"
    # Another region after the oak one at the same size: only its tones and what stands out of doors are rendered, in a third of the time.
    after=() oak="$out/passes-$room-oak-$hour"
    if [ "$region" != oak ] && grep -q "\"size\": $size\b" "$oak/facts.json" 2>/dev/null; then after=(--after "$oak"); fi
    find "$passes" -name '*.npy' -delete
    blender_run "$ROOMS/make.py" -- "$room" "$passes" --hour "$hour" --region "$region" --size "$size" --samples "$samples" "${after[@]}"
  fi
  python3 "$ROOMS/paint.py" "$passes" "$out" --hours "$hour" --name "$name"
  python3 "$ROOMS/moves.py" "$passes" "$out" --hours "$hour" --name "$name"
done
