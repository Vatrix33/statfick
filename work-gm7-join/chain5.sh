#!/usr/bin/env bash
# chain5.sh: inside one slot: the final run: all classes the step names, then the editor's count. Progress in chain5.at
S=/tmp/claude-0/s/554588943032/scratchpad; W=$S/work-gm7-join; cd $S/wt/magic/engine
unset EDW
export MSBUILDDISABLENODEREUSE=1 DOTNET_CLI_USE_MSBUILD_SERVER=0
source Tools/Scripts/env.sh >/dev/null 2>&1
at() { echo "$(date +%T) $*" >> $W/chain5.at; }
F() { echo "$1" | tr ',' '\n' | sed 's/^/FullyQualifiedName~./' | paste -sd'|'; }
build() { at "build $1"; dotnet build Tests/$1/$1.csproj -c Debug -v q -nologo -clp:NoSummary 2>&1 | grep -E "error" | sort -u > $W/build-$1.log; [ ! -s $W/build-$1.log ]; }
run() { at "tests $1"; bash $S/run1.sh $S/wt/magic $3 $W/$1.log "$(F "$2")"; at "$1: $(grep -E '^ *(Total tests|Passed|Failed|Skipped):' $W/$1.log | tr -s ' ' | tr '\n' ' ')"; }
rm -f $W/chain5.at; at "$(git rev-parse --short HEAD) $(git status --short | wc -l) changed"
build Statventure.Game.Tests || { at "BUILD FAILED"; exit 1; }
run final Battle,Spell,GameSpells,Old,Class,Mind,Mod,Save,Seeded,Record,LibraryRecord,Augmentation,Judgement,RandomPlay,GameSession,StageEffects Statventure.Game.Tests
build Statventure.Tests || { at "EDITOR BUILD FAILED"; exit 1; }
run editor GameLookupTests Statventure.Tests
at CHAIN5ENDED
