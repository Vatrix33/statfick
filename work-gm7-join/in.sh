#!/usr/bin/env bash
# in.sh <name> <class,class,…> [fix]: inside one slot of heavy.sh: builds the game's tests, records the fixtures if "fix", then runs the classes. Ends with ALLENDED or BUILD FAILED in <name>.end
S=/tmp/claude-0/s/554588943032/scratchpad; W=$S/work-gm7-join; P=Statventure.Game.Tests; cd $S/wt/magic/engine
export MSBUILDDISABLENODEREUSE=1 DOTNET_CLI_USE_MSBUILD_SERVER=0
source Tools/Scripts/env.sh >/dev/null 2>&1
echo "$(date +%T) building" > $W/$1.at
dotnet build Tests/$P/$P.csproj -c Debug -v q -nologo -clp:NoSummary 2>&1 | grep -E "error" | grep -v "warning " | sort -u > $W/build.log
if [ -s $W/build.log ]; then echo "BUILD FAILED" > $W/$1.end; exit 1; fi
F() { echo "$1" | tr ',' '\n' | sed 's/^/FullyQualifiedName~./' | paste -sd'|'; }
echo "$(date +%T) testing" >> $W/$1.at
if [ "$3" = fix ]; then STATVENTURE_RECORD_FIXTURES=1 bash $S/run1.sh $S/wt/magic $P $W/$1-fix.log "$(F LibraryRecordLayoutTests)"; fi
bash $S/run1.sh $S/wt/magic $P $W/$1.log "$(F "$2")"
echo ALLENDED > $W/$1.end
