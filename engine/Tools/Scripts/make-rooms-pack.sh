#!/usr/bin/env bash
# The shops' rooms as a pack of their own (GM6 step C2; Docs/Game/Towns.md): the pictures make-room.sh painted, as JPEGs of 1920 x 1350
# (quality 90, the colours not halved) at ui/images/rooms/<room>-<family>-<hour>.jpg in engine/Assets/Packs/rooms.pak.
#   make-rooms-pack.sh [--fresh] [--moves] <picture or folder of pictures> ...
# <picture>: <room>[-<region>]-<hour>.png as make-room.sh names it (no region: oak), 1920 x 1350 or larger in the same shape; of a room
# given twice the last one counts. The pack's other pictures stay as they are; --fresh begins a new pack.
# --moves: with their fire, sparks, steam and light moving (GM6-115), from the <picture>-moves.png and .json that lie beside them. Without it these
# pictures stand still in the game, whatever the pack had for them before: a new picture has nothing of the old one's.
# Only the pack is kept, no picture beside it: it comes from here with the system's Python (Pillow) and the packer. The same pictures give
# the same pack with the same Pillow; another one's JPEG library may write other bytes.
# After it, as after every pack that changes: make-data-pack.sh.
set -euo pipefail
source "$(dirname "$0")/env.sh"
usage() { sed -n 's/^#   //p' "$0" >&2; exit 2; }
fresh="" moves=()
while [ $# -gt 0 ]; do
  case "$1" in
    --fresh) fresh=1; shift ;;
    --moves) moves=(--moves); shift ;;
    *) break ;;
  esac
done
[ $# -gt 0 ] || usage
pack="$STATVENTURE_SOURCE/Assets/Packs/rooms.pak"
work="$(mktemp -d "${TMPDIR:-/tmp}/rooms-pack.XXXXXX")"
trap 'rm -rf -- "$work"' EXIT
mkdir -p "$work/new/ui/images/rooms" "$(dirname "$pack")"
PYTHONDONTWRITEBYTECODE=1 python3 "$STATVENTURE_SOURCE/Tools/Models/rooms/pictures.py" "${moves[@]}" "$work/new/ui/images/rooms" "$@"
dotnet build "$STATVENTURE_SOURCE/Tools/Packer" -c Release -v quiet -nologo -clp:ErrorsOnly
packer=("dotnet" "$STATVENTURE_SOURCE/Tools/Packer/bin/Release/net10.0/Packer.dll")
if [ -n "$fresh" ] || [ ! -f "$pack" ]; then
  "${packer[@]}" pack "$work/new" "$work/rooms.pak"
else
  "${packer[@]}" extract "$pack" "$work/all"
  for picture in "$work/new/ui/images/rooms/"*.jpg; do
    name="$(basename "$picture" .jpg)"
    rm -f -- "$work/all/ui/images/rooms/$name-moves.png" "$work/all/ui/images/rooms/$name-moves.json"
  done
  cp -r -- "$work/new/." "$work/all"
  "${packer[@]}" pack "$work/all" "$work/rooms.pak"
fi
# Beside the old one first, so that it is replaced whole.
cp -- "$work/rooms.pak" "$pack.$$.tmp"
mv -f -- "$pack.$$.tmp" "$pack"
