#!/usr/bin/env bash
# mrun.sh: builds the tree with the switches and tries them all; mutants.txt
S=/tmp/claude-0/s/554588943032/scratchpad; W=$S/work-gm7-a13
rm -f $W/mut.log $W/mutants.txt
$S/heavy.sh bash $W/build.sh
if grep -q "BUILDENDED 0" $W/build.log; then $S/heavy.sh bash $S/run1.sh $S/wt/gm7a Statventure.Game.Tests $W/mut.log "FullyQualifiedName~.MutantsTests|FullyQualifiedName~.ScratchStoryTests"; else grep "error" $W/build.log | sort -u | head -20 > $W/mut.log; echo RUNENDED >> $W/mut.log; fi
