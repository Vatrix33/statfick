#!/usr/bin/env bash
# list.sh: the names of the tests of the final run
S=/tmp/claude-0/s/554588943032/scratchpad; cd $S/wt/magic/engine; source Tools/Scripts/env.sh >/dev/null 2>&1
export MSBUILDDISABLENODEREUSE=1 DOTNET_CLI_USE_MSBUILD_SERVER=0
F=$(echo Battle,Spell,GameSpells,Old,Class,Mind,Mod,Save,Seeded,Record,LibraryRecord,Augmentation,Judgement,RandomPlay,GameSession,StageEffects | tr ',' '\n' | sed 's/^/FullyQualifiedName~./' | paste -sd'|')
dotnet test Tests/Statventure.Game.Tests --no-build --list-tests --filter "$F" > $S/work-gm7-join/list.txt 2>&1; echo LISTENDED >> $S/work-gm7-join/list.txt
