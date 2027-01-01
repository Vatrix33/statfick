W=/tmp/claude-0/s/554588943032/scratchpad/work-gm7-a6; S=$W/..
F=""; for c in Spell GameSpells Augmentation KnownSpell BattleSpell BattleCasting BattleStatuses BattleReactions BattleElements BattleTexts OldVulcanicCharge OldCasting OldSummons OldTurns RandomPlay GameSessionBattleTests LibraryRecordLayout RaceDataTests; do F="$F|FullyQualifiedName~.$c"; done
bash $S/heavy.sh bash $S/run1.sh $S/wt/gm7b Statventure.Game.Tests $W/fix-run.log "${F:1}"
echo LASTENDED >> $W/fix-run.log
