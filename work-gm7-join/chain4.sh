#!/usr/bin/env bash
# chain4.sh: inside one slot: lays the breaks with the scratch story, reads the story (story.txt), drives the breaks (mutants.txt), takes all out again. Progress in chain4.at
S=/tmp/claude-0/s/554588943032/scratchpad; W=$S/work-gm7-join; P=Statventure.Game.Tests; cd $S/wt/magic/engine; X=Tests/$P/ScratchStoryTests.cs
unset EDW
export MSBUILDDISABLENODEREUSE=1 DOTNET_CLI_USE_MSBUILD_SERVER=0
source Tools/Scripts/env.sh >/dev/null 2>&1
at() { echo "$(date +%T) $*" >> $W/chain4.at; }
build() { at "build $1"; dotnet build Tests/$P/$P.csproj -c Debug -v q -nologo -clp:NoSummary 2>&1 | grep -E "error" | sort -u > $W/build-$1.log; [ ! -s $W/build-$1.log ]; }
rm -f $W/chain4.at
(cd $W && python3 mutall.py do) >> $W/chain4.at 2>&1 || { at "NOT LAID"; exit 1; }
cp $W/ScratchStoryTests.cs $X
if build mut; then
  at story; bash $S/run1.sh $S/wt/magic $P $W/story.log "FullyQualifiedName~.ScratchStoryTests"
  rm -f $W/mutants.txt; at "driving"; bash $S/run1.sh $S/wt/magic $P $W/mut.log "FullyQualifiedName~.MutDriver"; at "driven: $(wc -l < $W/mutants.txt) lines, $(grep -c NOBODY $W/mutants.txt) by nobody"
else at "MUT BUILD FAILED"; fi
rm -f $X
(cd $W && python3 mutall.py undo) >> $W/chain4.at 2>&1
at CHAIN4ENDED
