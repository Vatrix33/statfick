#!/usr/bin/env bash
# Plays the old game's shops in Chromium 152 and captures their windows, and the pack where potions are drunk, in the states
# a player meets (GM6 steps B1 and B5; Docs/Game/Towns.md, "How it works", "Step B1"), at a device scale of 1 and of 1.65:
# capture-windows.sh driven by Reference/town-capture.js.
#   make-town-references.sh                          both scales' references: Golden/town-ui[@1.65].json.gz (markup,
#                                                    boxes, texts, hits) and Golden/town-<state>[@1.65].png, the pictures
#                                                    without the room, the drawings and the parchment's grain (at 1.65
#                                                    not every state's).
#   make-town-references.sh <folder> [<state> ...]   every state, or those named, into a folder instead, with the
#                                                    pictures as a player sees them as well (town-<state>-whole).
# On the PC run it inside a headless compositor with its own Xwayland (it needs X11).
set -euo pipefail
# The states with a picture at 1.65 as well, to see edges between pixels: a list with its details, faded and with a message;
# the rows with two buttons; the anvil with changed parts; a list in the dark; the cauldron; and three small windows. The
# rest would only be large (every state's layout is in the archive at both scales).
LARGE="smith-bought smith-small smith-sell-small anvil-options-dark anvil-poor brewing-known brewing-small"
exec bash "$(dirname "$0")/capture-windows.sh" town \
  "index.html styles.css scripts/shop.js scripts/reforge.js scripts/apothecary.js scripts/app.js" "$LARGE" "$@"
