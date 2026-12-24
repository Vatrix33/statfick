#!/usr/bin/env bash
# Plays the old game's shops in Chromium 152 and captures their windows, and the pack where potions are drunk, in the states
# a player meets (GM6 steps B1 and B5; Docs/Game/Towns.md, "How it works", "Step B1"), at a device scale of 1 and of 1.65:
# Tools/GameReference (a real X11 window with a forced device scale) driven by Reference/town-capture.js.
#   make-town-references.sh                          both scales' references: Golden/town-ui[@1.65].json.gz (markup,
#                                                    boxes, texts, hits) and Golden/town-<state>[@1.65].png, the pictures
#                                                    without the room, the drawings and the parchment's grain (at 1.65
#                                                    not every state's).
#   make-town-references.sh <folder> [<state> ...]   every state, or those named, into a folder instead, with the
#                                                    pictures as a player sees them as well (town-<state>-whole).
# On the PC run it inside a headless compositor with its own Xwayland (it needs X11).
set -euo pipefail
source "$(dirname "$0")/env.sh"
TESTS="$STATVENTURE_SOURCE/Tests/Statventure.Tests"
FOLDER="${1:-}"
[ $# -gt 0 ] && shift
[ -z "$FOLDER" ] || mkdir -p "$FOLDER"
WORK="$(mktemp -d)"
trap 'rm -rf "$WORK"' EXIT
{ python3 -c 'import json, sys; print("window.TOWN_STATES = " + json.dumps(sys.argv[1:]) + ";")' "$@"
  [ -z "$FOLDER" ] || echo "window.TOWN_WHOLE = true;"
  cat "$TESTS/Reference/town-capture.js"; } > "$WORK/capture.js"
# The reference PC's fonts and font settings, the ones the tests act with (SystemFonts.cs, ReferencePlatform.cs), so that every
# machine captures the same: its answers to the generic names, its order for symbols the game's fonts lack, subpixel
# antialiasing and slight hinting.
cat > "$WORK/fonts.conf" <<XML
<?xml version="1.0"?>
<!DOCTYPE fontconfig SYSTEM "urn:fontconfig:fonts.dtd">
<fontconfig>
  <dir>$TESTS/Data/SystemFonts</dir>
  <cachedir>$WORK/fonts</cachedir>
  <match target="pattern"><test name="family"><string>Arial</string></test><edit name="family" mode="assign" binding="same"><string>Liberation Sans</string></edit></match>
  <match target="pattern"><test name="family"><string>Helvetica</string></test><edit name="family" mode="assign" binding="same"><string>Liberation Sans</string></edit></match>
  <match target="pattern"><test name="family"><string>Times New Roman</string></test><edit name="family" mode="assign" binding="same"><string>Liberation Serif</string></edit></match>
  <match target="pattern"><test name="family"><string>serif</string></test><edit name="family" mode="assign" binding="same"><string>Liberation Serif</string></edit></match>
  <match target="pattern"><test name="family"><string>monospace</string></test><edit name="family" mode="assign" binding="same"><string>Noto Sans Mono</string></edit></match>
  <match target="pattern">
    <edit name="family" mode="append_last" binding="strong">
      <string>Adwaita Sans</string>
      <string>Noto Sans Math</string>
      <string>Adwaita Mono</string>
      <string>Noto Emoji</string>
      <string>Noto Sans Symbols 2</string>
      <string>Noto Sans CJK JP</string>
    </edit>
    <edit name="antialias"><bool>true</bool></edit>
    <edit name="hinting"><bool>true</bool></edit>
    <edit name="hintstyle"><const>hintslight</const></edit>
    <edit name="rgba"><const>rgb</const></edit>
    <edit name="lcdfilter"><const>lcddefault</const></edit>
  </match>
</fontconfig>
XML
export FONTCONFIG_FILE="$WORK/fonts.conf"
BAD=0
for SCALE in ${TOWN_SCALES:-1 1.65}; do
  rm -f "$WORK/report.json"
  timeout 1500 "$STATVENTURE_SCRIPTS/chromium.sh" "$STATVENTURE_SOURCE/Tools/GameReference" --ozone-platform=x11 --disable-backgrounding-occluded-windows --focused --scale="$SCALE" --game-folder="$STATVENTURE_OLD_GAME" \
    --script="$WORK/capture.js" --call=townCapture --report="$WORK/report.json" --timeout=1450 >/dev/null 2>&1 || true
  python3 - "$WORK/report.json" "$SCALE" "${FOLDER:-$TESTS/Golden}" "${FOLDER:+whole}" "$STATVENTURE_OLD_GAME" <<'PY' || BAD=1
import gzip, hashlib, json, os, shutil, struct, sys, zlib
from PIL import Image, ImageChops
report_file, scale, folder, whole, old_game = sys.argv[1:]
if not os.path.exists(report_file):
    sys.exit(f"Chromium ended without a report at {scale} (killed for want of memory?)")
report = json.load(open(report_file))
error = report.get("error") or ""
start = error.find("OUT{")
if start < 0:
    sys.exit("the capture failed: " + error[:2000])
data, _ = json.JSONDecoder().raw_decode(error[start + 3:])
failed = data.pop("failed")
# The old game's files that make the windows, as they were (TownReferenceTests).
data["sources"] = {name: hashlib.sha256(open(os.path.join(old_game, name), "rb").read()).hexdigest()
                   for name in ["index.html", "styles.css", "scripts/shop.js", "scripts/reforge.js", "scripts/apothecary.js", "scripts/app.js"]}
at = "" if scale == "1" else "@" + scale
# The states with a picture at 1.65 as well, to see edges between pixels: a list with its details, faded and with a message;
# the rows with two buttons; the anvil with changed parts; a list in the dark; the cauldron; and three small windows. The
# rest would only be large (every state's layout is in the archive at both scales).
also_large = {"smith-bought", "smith-small", "smith-sell-small", "anvil-options-dark", "anvil-poor", "brewing-known", "brewing-small"}
data["pictures"] = [state["name"] for state in data["states"] if whole or scale == "1" or state["name"] in also_large]
# (No time in the archive: the same capture is the same file.)
with open(os.path.join(folder, f"town-ui{at}.json.gz"), "wb") as out, gzip.GzipFile(filename="", fileobj=out, mode="wb", mtime=0) as packed:
    packed.write(json.dumps(data, separators=(",", ":"), ensure_ascii=False).encode())
# A PNG with one filter for all its rows, none or the difference to the pixel on the left, whichever is smaller: a fifth
# less for these flat pictures than what Pillow makes of them.
def save(picture, file):
    width, height = picture.size
    beside = Image.new("RGB", picture.size)
    beside.paste(picture, (1, 0))
    def packed(number, pixels):
        return zlib.compress(b"".join(bytes([number]) + pixels[y * width * 3:(y + 1) * width * 3] for y in range(height)), 9)
    rows = min(packed(0, picture.tobytes()), packed(1, ImageChops.subtract_modulo(picture, beside).tobytes()), key=len)
    chunks = [(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 2, 0, 0, 0)), (b"IDAT", rows), (b"IEND", b"")]
    with open(file, "wb") as out:
        out.write(b"\x89PNG\r\n\x1a\n" + b"".join(struct.pack(">I", len(body)) + kind + body + struct.pack(">I", zlib.crc32(kind + body)) for kind, body in chunks))
for state in data["states"]:
    if state["name"] not in data["pictures"]:
        continue
    size = (0, 0, round(state["width"] * float(scale)), round(state["height"] * float(scale)))
    for taken, kept in [("-flat", ""), ("", "-whole")] if whole else [("-flat", "")]:
        picture = Image.open(os.path.join(report["profile"], f"town-{state['name']}{taken}.png")).convert("RGB")
        save(picture.crop(size), os.path.join(folder, f"town-{state['name']}{kept}{at}.png"))
shutil.rmtree(report["profile"], ignore_errors=True)
print(f"captured {len(data['states'])} states at {scale} with {data['userAgent']}")
if failed:
    sys.exit("FAILED: " + "\n".join(failed))
PY
done
exit $BAD
