#!/usr/bin/env bash
# Plays the old game's windows of magic in Chromium 152 and captures them in the states a player meets: the Magic Tower with
# its rune circle, the Institute of Magic, the spell book, a companion's spells and the twelve Tier 10 scenes (GM7 step C1;
# Docs/Game/Magic.md, "How it works", "Step C1"), at a device scale of 1 and of 1.65: capture-windows.sh driven by
# Reference/magic-capture.js.
#   make-magic-references.sh                          both scales' references: Golden/magic-ui[@1.65].json.gz (markup,
#                                                     boxes, texts, hits) and Golden/magic-<state>[@1.65].png, the
#                                                     pictures without the room, the drawings of goods and the parchment's
#                                                     grain (at 1.65 not every state's).
#   make-magic-references.sh <folder> [<state> ...]   every state, or those named, into a folder instead, with the
#                                                     pictures as a player sees them as well (magic-<state>-whole).
# On the PC run it inside a headless compositor with its own Xwayland (it needs X11).
set -euo pipefail
# The states with a picture at 1.65 as well, to see edges between pixels: a list with a faded row and a message, the rune
# circle with a golden slot, and the spell book, large and small.
LARGE="tower-spells-learned fitting-narrow book-details book-small"
# What the windows are made by, and what writes their words and numbers: the names, effects and prices of pieces, runes and
# spells, the places' names, and on a companion's sheet the reckoned power, the kin and the class shown first.
SOURCES="index.html styles.css scripts/magic-tower.js scripts/shop.js scripts/shop-engine.js scripts/reforge.js
  scripts/forge-engine.js scripts/forge-art.js scripts/companions.js scripts/companion-sheet-details.js scripts/combat.js
  scripts/tier10-cinematics.js scripts/app.js scripts/world-engine.js objects/spells.json objects/races.json classes/Warrior.json"
exec bash "$(dirname "$0")/capture-windows.sh" magic "$SOURCES" "$LARGE" "$@"
