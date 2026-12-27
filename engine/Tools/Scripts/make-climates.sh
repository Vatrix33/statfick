#!/usr/bin/env bash
# The climates' numbers (GM4 step A3; Docs/Game/World.md, "The weather"): how many fronts, spells and banks of fog every
# region needs, by season, for the shares of time in Tools/ClimateFit/shares.json, found by simulating the whole continent
# and correcting. It writes only numbers into Assets/World/world/climates/<id>.json: how often a thing comes, by season,
# and how much of the neighbours' fronts a region lets in. What a climate is made of (its spells, its sources' places, its
# rule), and the weathers' own sizes and lengths, are kept by hand and stay. It goes on from the numbers that are there, so
# the same files and table give the same on every machine, and a second run brings them a little nearer. Then the world's
# pack is made again (make-world-pack.sh). About 100 seconds on the PC, 400 MB.
#   Tools/Scripts/make-climates.sh             finds and writes them, and prints what comes out beside the table
#   Tools/Scripts/make-climates.sh --check     only prints it, for the climates as they are
set -euo pipefail
source "$(dirname "$0")/env.sh"
[ $# -eq 0 ] || { [ $# -eq 1 ] && [ "$1" = "--check" ]; } || { echo "usage: make-climates.sh [--check]" >&2; exit 2; }
dotnet build "$STATVENTURE_SOURCE/Tools/ClimateFit" -c Release -v quiet -nologo -clp:ErrorsOnly
dotnet "$STATVENTURE_SOURCE/Tools/ClimateFit/bin/Release/net10.0/ClimateFit.dll" "$STATVENTURE_SOURCE" "$@"
[ $# -gt 0 ] || "$STATVENTURE_SCRIPTS/make-world-pack.sh"
