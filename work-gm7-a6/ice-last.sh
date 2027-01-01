#!/usr/bin/env bash
# In one slot: the last single breaks, the place broken in the code, then the unbroken tree's wider run.
W=/tmp/claude-0/s/554588943032/scratchpad/work-gm7-a6; S=$W/..
python3 -u $W/ice-mutate-more2.py > $W/ice-mutate-more2.out 2>&1
bash $W/ice-mutate-code.sh > $W/ice-mutate-code.out 2>&1
F=""; for c in SpellDataTests SpellRecordTests SpellKindsTests SpellDraftTests SpellPartsTests GameSpellsCastTests AugmentationTests SpellTextTests SpellNumbersTests SpellRanksTests KnownSpellTests SpellLearningTests BattleSpell BattleCasting BattleStatuses BattleElements OldVulcanicCharge OldCasting MagicShops OldMagicShop StockMaker OldStock LibraryRecordLayout RaceDataTests LookDataTests EntryList; do F="$F|FullyQualifiedName~.$c"; done
bash $S/run1.sh $S/wt/gm7b Statventure.Game.Tests $W/wide.log "${F:1}"
echo LASTENDED >> $W/wide.log
