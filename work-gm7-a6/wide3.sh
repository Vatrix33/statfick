#!/usr/bin/env bash
# wide2.sh <log>: the affected tests of the merged tree, already built: every test of spells and battles but those that draw the stage.
W=/tmp/claude-0/s/554588943032/scratchpad/work-gm7-a6; S=$W/..
F=""; for c in SpellDataTests SpellRecordTests SpellKindsTests SpellDraftTests SpellPartsTests GameSpellsCastTests AugmentationTests SpellTextTests SpellNumbersTests SpellRanksTests KnownSpellTests SpellLearningTests BattleSpell BattleCasting BattleStat BattleStatuses BattleElements BattleReactions BattleBlows BattleClass BattleItems BattleStory BattleTexts OldVulcanicCharge OldCasting OldSummons OldItems OldStory MagicShops OldMagicShop MagicReference StockMaker OldStock LibraryRecordLayout RaceDataTests LookDataTests EntryList Judgement RandomPlay Mind OldMind OldTurns OldBlows OldClasses OldRewards BattleGuards BattleTurns BattleWeather BattleEvents BattleSkill GameSession; do F="$F|FullyQualifiedName~.$c"; done
bash $S/heavy.sh bash $S/run1.sh $S/wt/gm7b Statventure.Game.Tests $W/$1 "${F:1}"
echo LASTENDED >> $W/$1
