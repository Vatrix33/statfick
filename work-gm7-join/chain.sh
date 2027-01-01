#!/usr/bin/env bash
# chain.sh: inside one slot: the merge's tests; then GM7-103 b laid on and tested; then a barrier's end laid on and tested. The tree after each: s1.tree, s2.tree, s3.tree (ids of git's). What it does in chain.at
S=/tmp/claude-0/s/554588943032/scratchpad; W=$S/work-gm7-join; P=Statventure.Game.Tests; cd $S/wt/magic/engine
unset EDW
export MSBUILDDISABLENODEREUSE=1 DOTNET_CLI_USE_MSBUILD_SERVER=0
source Tools/Scripts/env.sh >/dev/null 2>&1
at() { echo "$(date +%T) $*" >> $W/chain.at; }
F() { echo "$1" | tr ',' '\n' | sed 's/^/FullyQualifiedName~./' | paste -sd'|'; }
build() { at "build $1"; dotnet build Tests/$P/$P.csproj -c Debug -v q -nologo -clp:NoSummary 2>&1 | grep -E "error" | sort -u > $W/build-$1.log; [ ! -s $W/build-$1.log ] || { at "BUILD FAILED $1"; exit 1; }; }
run() { at "tests $1"; bash $S/run1.sh $S/wt/magic $P $W/$1.log "$(F "$2")"; at "$1: $(grep -E '^ *(Total tests|Passed|Failed):' $W/$1.log | tr -s ' ' | tr '\n' ' ')"; }
# The tree as it stands, as an object of git's, by an index of its own: the real one isn't touched.
shot() { cp "$(git rev-parse --git-path index)" $W/idx; GIT_INDEX_FILE=$W/idx git add -u . && GIT_INDEX_FILE=$W/idx git write-tree > $W/$1.tree; rm -f $W/idx; }
rm -f $W/chain.at
build r2; run r2 BattleSpell,BattleState,BattleStory,BattleTexts,BattleCasting,OldCasting,OldSummons,SpellKinds,GameSpells,LibraryRecordLayout,Judgement; shot s1
(cd $W && python3 p1.py && python3 pt1.py) 2>> $W/chain.at || { at "P1 FAILED"; exit 1; }
build r3; run r3 BattleSpellGuards,BattleSpellCharges,BattleStory,OldCasting; shot s2
(cd $W && python3 p2.py && python3 p3.py && python3 pt2.py) 2>> $W/chain.at || { at "P2 FAILED"; exit 1; }
build r4; run r4 BattleSpell,BattleState,BattleStory,SpellKinds,GameSpells; shot s3
at CHAINENDED
