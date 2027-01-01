#!/usr/bin/env bash
# chain11.sh: the classes of the final run whose results the full disk kept out of its log, again
S=/tmp/claude-0/s/554588943032/scratchpad; W=$S/work-gm7-join
F=$(echo BattleClassTriggersTests,BattleElementsRecordTests,BattleNamesTests,BattleSkillsTests,BattleTurnsTests,BattleSpellSummonsTests,SpellNumbersTests,SpellRanksTests,OldRaceFileTests,OldStockTests,BattleOldScreenTests,BattleScreenTests,GameSessionTests | tr ',' '\n' | sed 's/^/FullyQualifiedName~./' | paste -sd'|')
echo "$(date +%T) $(git -C $S/wt/magic rev-parse --short HEAD)" > $W/chain11.at
bash $S/run1.sh $S/wt/magic Statventure.Game.Tests $W/again.log "$F"
echo "$(date +%T) $(grep -E '^ *(Total tests|Passed|Failed|Skipped):' $W/again.log | tr -s ' ' | tr '\n' ' ') CHAIN11ENDED" >> $W/chain11.at
