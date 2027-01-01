#!/usr/bin/env bash
# Drives the current game through its screens in the Stat Fick test client and stores each
# screen's markup, environment and measured layout as Tests/Statventure.Tests/Golden/game-ui.json.gz,
# with a copy of the game's stylesheet in Tests/Statventure.Tests/Data/Game/styles.css, driven by the committed
# capture script Reference/game-capture.js (the test client renders offscreen; on the PC run it headless all the same).
#   make-game-references.sh [ui|map] [--out <folder>]
# ui (the default): the game's screens; map: the old map window's states, as game-ui-map.json.gz (GM4 step A4).
# --out writes everything into a folder instead, to compare with what is committed.
set -euo pipefail
source "$(dirname "$0")/env.sh"
TESTS="$STATVENTURE_SOURCE/Tests/Statventure.Tests"
GAME="$STATVENTURE_OLD_GAME"
SET=ui OUT="$TESTS/Golden" STYLES="$TESTS/Data/Game/styles.css"
while [ $# -gt 0 ]; do
  case "$1" in
    ui | map) SET="$1"; shift ;;
    --out) mkdir -p "$2"; OUT="$(cd "$2" && pwd)"; STYLES="$OUT/styles.css"; shift 2 ;;
    *) echo "usage: make-game-references.sh [ui|map] [--out <folder>]" >&2; exit 2 ;;
  esac
done
STEM=game-ui; [ "$SET" = ui ] || STEM="game-ui-$SET"
# The map's set paints every tile whole: Chromium else reuses an old tile and paints only what changed into it, by how the
# threads meet, and the edges of a mark that moved or changed come out in two ways.
WHOLE=(); [ "$SET" = ui ] || WHOLE=(--disable-partial-raster)
REPORT="$(mktemp -d)/report.json"
timeout 400 "$STATVENTURE_SCRIPTS/chromium.sh" "$GAME/test-client" --script="$TESTS/Reference/game-capture.js" --call="${SET}Capture" --report="$REPORT" --timeout=370 "${WHOLE[@]}" >/dev/null 2>&1 || true
cp "$GAME/styles.css" "$STYLES"
python3 - "$REPORT" "$OUT/$STEM.json.gz" "$OUT" <<'PY'
import gzip, json, os, sys
from PIL import Image
report = json.load(open(sys.argv[1]))
error = report.get("error") or ""
start = error.find("OUT")
if start < 0:
    sys.exit("the capture failed: " + error[:2000])
data, _ = json.JSONDecoder().raw_decode(error[start + 3:])
# No name and no time in the gzip header: two runs give the same bytes.
with open(sys.argv[2], "wb") as raw, gzip.GzipFile("", "wb", fileobj=raw, mtime=0) as out:
    out.write(json.dumps(data, separators=(",", ":")).encode())
# The screenshots the capture took of each state.
profile = report.get("profile", "")
for state in data["states"]:
    source = os.path.join(profile, "ui-" + state["name"] + ".png")
    if os.path.exists(source):
        Image.open(source).convert("RGBA").crop((0, 0, state["width"], state["height"])).save(os.path.join(sys.argv[3], "game-" + state["name"] + ".png"))
print("captured", [s["name"] for s in data["states"]], "with", data["userAgent"])
PY
