#!/usr/bin/env bash
# chain2.sh: inside one slot: builds the tree as it stands, runs the tests nearest to it (r5); if all pass lays the breaks, drives them (mutants.txt) and takes them out again. Progress in chain2.at
S=/tmp/claude-0/s/554588943032/scratchpad; W=$S/work-gm7-join; P=Statventure.Game.Tests; cd $S/wt/magic/engine
unset EDW
export MSBUILDDISABLENODEREUSE=1 DOTNET_CLI_USE_MSBUILD_SERVER=0
source Tools/Scripts/env.sh >/dev/null 2>&1
at() { echo "$(date +%T) $*" >> $W/chain2.at; }
F() { echo "$1" | tr ',' '\n' | sed 's/^/FullyQualifiedName~./' | paste -sd'|'; }
build() { at "build $1"; dotnet build Tests/$P/$P.csproj -c Debug -v q -nologo -clp:NoSummary 2>&1 | grep -E "error" | sort -u > $W/build-$1.log; [ ! -s $W/build-$1.log ]; }
run() { at "tests $1"; bash $S/run1.sh $S/wt/magic $P $W/$1.log "$(F "$2")"; at "$1: $(grep -E '^ *(Total tests|Passed|Failed):' $W/$1.log | tr -s ' ' | tr '\n' ' ')"; }
rm -f $W/chain2.at
build r5 || { at "BUILD FAILED"; exit 1; }
run r5 BattleSpell,BattleState,BattleStory,BattleTexts,OldCasting,SpellKinds,GameSpells,LibraryRecordLayout
grep -q "Test Run Successful" $W/r5.log || { at "R5 HAS FAILURES"; exit 1; }
(cd $W && python3 mutall.py do) >> $W/chain2.at 2>&1 || { at "NOT LAID"; exit 1; }
if build mut; then rm -f $W/mutants.txt; at "driving"; bash $S/run1.sh $S/wt/magic $P $W/mut.log "FullyQualifiedName~.MutDriver"; at "driven: $(wc -l < $W/mutants.txt) lines, $(grep -c NOBODY $W/mutants.txt) by nobody"; else at "MUT BUILD FAILED"; fi
(cd $W && python3 mutall.py undo) >> $W/chain2.at 2>&1
at CHAIN2ENDED
