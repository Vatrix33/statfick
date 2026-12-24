#!/usr/bin/env bash
# The packages end to end, as a player and a modder use them (M12 step 8, made the game's by GM1 step 11;
# Docs/Packaging.md, "How it works", step 8; Docs/Game/Foundation.md, "How it works", step 11):
#   Tools/Scripts/end-to-end.sh [--publish] --version <v> [--work <folder>]
#   Tools/Scripts/end-to-end.sh [--work <folder>] <stat-fick-<v>-linux.tar.gz> <statventure-editor-<v>-linux.tar.gz>
# With --version, the four archives of that version in release/: made first with --publish (publish.sh, which checks
# them), else checked first with check-packages.sh (the Windows two checked, the Linux two run); with two archives
# named, those (the caller's check). Then the two Linux archives unpacked and their programs started headless (cage on
# wlroots' headless backend at 2400 x 2400, else Xvfb; the user's displays unset), on a scratch per-user folder,
# OpenAL Soft on its null device: the game's first start (the splash, the start screen in its approved look with
# Continue greyed, no theme started), its settings screen (--open settings), About, its crashes (the crash file and the
# crash window), a second start while the first runs; the editor's first start ("Where is Stat Fick?"), --game, the
# remembered folder, a game of another version refused; the editor's mod (its in-process flow, GameFolderModTests)
# checked and mounted by the packaged game and in its mod list; a character, a setting, a character file and a mod of an
# unknown kind made through the game's parts (the game's in-process PlayerFolderTests), then with that mod and one whose
# index has a byte flipped both left out and named, Continue enabled and run (--run continue: the slot written back on
# quit), the character file loaded into a new slot (--run load-character=<file>), the good mod switched off; both
# programs' logs (one per run, the version and commit first; after eleven runs ten kept; no game run starts a theme).
# Then GM2's new hero's flow (GM2 step 13) on a per-user folder of its own, for each playable race with looks the shipped
# data has (the human with each of its presets, every other race with its last: the plan the game's in-process
# HeroFlowPlanTests makes of the unpacked packs): the packaged game driven by --do as a player drives it (GM2-P48), a new
# character, the empty name refused, the race chosen in the carousel, a roll, the preset, another build and colour in the
# maker, Begin, the sheet; Continued in Dev Mode for a level up and a point (nothing gives EXP in GM2), Continued again
# outside it (the same hero, look and points); Dev Mode's carousel of every race with an enemy-only race's empty panel; the
# maker refusing an enemy-only race in Dev Mode and outside it. Then GM3's forge and equip (GM3 step 17) on a per-user
# folder of its own: a human hero made, in Dev Mode a longsword forged in the item catalogue and put in the hand from
# the inventory, the sheet's slot judged by the approved rarity colours, the sword still worn when opened again, a full
# plate forged and put on. Then GM6's day in a town (GM6 step D1), in Dev Mode on a per-user folder of its own: a purchase at
# the blacksmith's, the tailor's, the general store and the Apothecary's, a favorite sold after its question, a reforge, a
# recipe learnt, a potion brewed and drunk, a battle begun over an open shop, the purse reckoned after from shop to shop.
# Every stage read from the game's log.
# The two in-process tests are built from this tree with the packages' version. One line per expectation, "ok" or
# "FAIL"; it fails if any fails. Its pictures and logs stay in <work>/run/ (by default $STATVENTURE_CACHE/end-to-end/;
# <work>/build and <work>/other-build keep its two builds for the next run). Linux only, never the player's real
# folders (compared before and after; the character file stays in <work>/run/files). Not part of test.sh, and
# release.sh doesn't run it (Q27: the release runs no tests); run it before a release. Needs python3 with Pillow, and
# cage with wlr-randr (or xvfb-run).
set -euo pipefail
source "$(dirname "$0")/env.sh"
usage() {
  echo "usage: end-to-end.sh [--publish] --version <v> [--work <folder>] | end-to-end.sh [--work <folder>] <stat-fick linux archive> <statventure-editor linux archive>" >&2
  exit 2
}
publish=0
version=""
work="$STATVENTURE_CACHE/end-to-end"
archives=()
while [ $# -gt 0 ]; do
  case "$1" in
    --publish) publish=1; shift ;;
    --version) version="${2:-}"; [ -n "$version" ] || usage; shift 2 ;;
    --work) work="${2:-}"; [ -n "$work" ] || usage; shift 2 ;;
    -*) usage ;;
    *) archives+=("$(cd "$(dirname "$1")" && pwd -P)/$(basename "$1")"); shift ;;
  esac
done
if [ -n "$version" ]; then
  [ ${#archives[@]} -eq 0 ] || usage
  if [ "$publish" = 1 ]; then
    "$STATVENTURE_SCRIPTS/publish.sh" --version "$version"
  else
    "$STATVENTURE_SCRIPTS/check-packages.sh" --version "$version"
  fi
  archives=("$STATVENTURE_REPO/release/stat-fick-$version-linux.tar.gz" "$STATVENTURE_REPO/release/statventure-editor-$version-linux.tar.gz")
else
  [ "$publish" = 0 ] && [ ${#archives[@]} -eq 2 ] || usage
fi
cd "$STATVENTURE_SOURCE"
# (The in-process flow's build compiles the shaders the engine embeds, as every build of the engine does: GM2-P51.)
mkdir -p "$work"
exec python3 -I "$STATVENTURE_SOURCE/Tools/Packaging/end_to_end.py" --work "$(cd "$work" && pwd -P)" "${archives[@]}"
