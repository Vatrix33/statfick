#!/bin/bash
S=/tmp/claude-0/s/554588943032/scratchpad; M=$S/work-gm7-d2b
$S/heavy.sh bash $S/run1.sh $S/wt/town Statventure.Game.Tests $M/t1.log "FullyQualifiedName~StageEffectsTests|FullyQualifiedName~SpellSampleRecordTests|FullyQualifiedName~StageEffectRecordTests|FullyQualifiedName~StageDrawingsTests|FullyQualifiedName~BattleLooksFilms|FullyQualifiedName~StageFiguresTests|FullyQualifiedName~BattleStageTests|FullyQualifiedName~BattleStageNumbersTests|FullyQualifiedName~LibraryRecordLayoutTests|FullyQualifiedName~LookDataTests"
$S/heavy.sh python3 -B $M/sample-muts-wind.py > $M/smut.log 2>&1
$S/heavy.sh bash $S/run1.sh $S/wt/town Statventure.Tests $M/t2.log "FullyQualifiedName~SceneTintTests"
echo CHECKED >> $M/smut.log
