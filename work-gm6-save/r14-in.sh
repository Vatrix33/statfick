#!/usr/bin/env bash
# the editor's tests of the game's library, one class at a time (each copies the packs); GamePartTests needs 6.3 GB at once and is left out
S=/tmp/claude-0/s/554588943032/scratchpad; W=$S/work-gm6-save
: > $W/r14.out
for c in GameLookupTests GameApplicationTests WorldKindTests ForgeKindTests ItemKindTests RaceKindTests GameScreenTests EditorProgramTests; do
  free=$(df --output=avail -BM /tmp | tail -1 | tr -dc 0-9)
  [ $free -lt 4500 ] && { echo "$c: left out, only $free MB free" >> $W/r14.out; continue; }
  bash $S/heavy.sh bash $S/run1.sh $S/wt/c1 Statventure.Tests $W/r14-$c.log "FullyQualifiedName~.Editor.Game.$c"
  echo "$c ($free MB free): $(grep -a -E '^\s+(Passed|Failed):|Total tests' $W/r14-$c.log | tr -s ' \n' ' ')" >> $W/r14.out
done
echo R14ENDED >> $W/r14.out
