#!/usr/bin/env bash
# b.sh [project]: builds a test project of the tree; prints the errors shortly
cd /tmp/claude-0/s/554588943032/scratchpad/wt/c1/engine; L=/tmp/claude-0/s/554588943032/scratchpad/work-gm6-save/build.log
MSBUILDDISABLENODEREUSE=1 DOTNET_CLI_USE_MSBUILD_SERVER=0 timeout 1500 /tmp/claude-0/s/554588943032/scratchpad/heavy.sh dotnet build Tests/${1:-Statventure.Game.Tests} -v q --nologo > $L 2>&1
grep -E "error|Build succeeded|Warnung|Elapsed" $L | sed -E 's#/tmp/claude-0/s/[0-9]+/scratchpad/wt/c1/engine/##g; s# \[.*csproj\]##' | sort -u | cut -c1-260; echo BUILDENDED
