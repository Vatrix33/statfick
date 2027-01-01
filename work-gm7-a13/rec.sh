S=/tmp/claude-0/s/554588943032/scratchpad; W=$S/work-gm7-a13; rm -f $W/rec.log
$S/heavy.sh bash $W/build.sh
grep -q "BUILDENDED 0" $W/build.log || { grep error $W/build.log | sort -u | head > $W/rec.log; echo RUNENDED >> $W/rec.log; exit; }
STATVENTURE_RECORD_FIXTURES=1 $S/heavy.sh bash $S/run1.sh $S/wt/gm7a Statventure.Game.Tests $W/rec.log "FullyQualifiedName~.LibraryRecordLayoutTests"
$S/heavy.sh bash $S/run1.sh $S/wt/gm7a Statventure.Game.Tests $W/broad.log "FullyQualifiedName~.LibraryRecordLayoutTests|FullyQualifiedName~.BattleSpell|FullyQualifiedName~.BattleCastingTests|FullyQualifiedName~.SpellKindsTests|FullyQualifiedName~.OldCasting|FullyQualifiedName~.GameSpellsCastTests|FullyQualifiedName~.BattleStoryTests|FullyQualifiedName~.BattleTextsTests|FullyQualifiedName~.BattleStateTests|FullyQualifiedName~.BattleStateCorrectedTests|FullyQualifiedName~.BattleStatePlayTests"
