# t.sh <filter> [log]: builds and runs some tests; prints how they went
S=/tmp/claude-0/s/554588943032/scratchpad; W=$S/work-gm7-a13; L=$W/${2:-t}.log; rm -f $L
bash $W/b.sh > $W/b.out; cat $W/b.out
grep -q "BUILDENDED 0" $W/b.out || { echo RUNENDED > $L; exit; }
[ -n "$REC" ] && { cd $S/wt/gm7a/engine/Tests/Statventure.Game.Tests/Data/Records; for f in $REC; do rm -f Layouts/$f.txt; done; rm -f Fixtures/battle.state/every-part.* Fixtures/spell/every-part.*; export STATVENTURE_RECORD_FIXTURES=1
  $S/heavy.sh bash $S/run1.sh $S/wt/gm7a Statventure.Game.Tests $W/rec.log "FullyQualifiedName~.LibraryRecordLayoutTests"; unset STATVENTURE_RECORD_FIXTURES; }
$S/heavy.sh bash $S/run1.sh $S/wt/gm7a Statventure.Game.Tests $L "$1"
