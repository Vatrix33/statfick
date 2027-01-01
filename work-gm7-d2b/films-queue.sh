#!/bin/bash
# films-queue.sh <step> <pattern>...: takes films of the built tests, a slot for each pattern
S=/tmp/claude-0/s/554588943032/scratchpad; W=$S/work-gm7-d2b; step=$1; shift
LOG=${LOG:-$W/tmp/fq.log}
export STATVENTURE_BATTLE_LOOKS=$W/raw STATVENTURE_BATTLE_LOOKS_STEP=$step
for p in "$@"; do
  STATVENTURE_BATTLE_LOOKS_ONLY="$p" $S/heavy.sh bash $S/run1.sh $S/wt/town Statventure.Game.Tests $LOG "FullyQualifiedName~BattleLooksFilms.Spells"
  echo "$(date +%H:%M) $p $(grep -cE '^  Passed ' $LOG) $(grep -E '^  Failed' -A3 $LOG | head -4)"
done
echo QUEUEDONE
