#!/usr/bin/env bash
# chain10.sh: RandomPlay again (the disk was full at the first go)
S=/tmp/claude-0/s/554588943032/scratchpad; W=$S/work-gm7-join
echo "$(date +%T) $(git -C $S/wt/magic rev-parse --short HEAD) random" > $W/chain10.at
bash $S/run1.sh $S/wt/magic Statventure.Game.Tests $W/random.log "FullyQualifiedName~.RandomPlay"
echo "$(date +%T) $(grep -E '^ *(Total tests|Passed|Failed|Skipped):' $W/random.log | tr -s ' ' | tr '\n' ' ') CHAIN10ENDED" >> $W/chain10.at
