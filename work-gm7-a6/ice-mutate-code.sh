#!/usr/bin/env bash
# Breaks the place {more2} in the game's code: the second "more" is the first. Run it through heavy.sh once. The file comes back from a copy, and the tests are built anew after it.
S=/tmp/claude-0/s/554588943032/scratchpad; T=$S/wt/gm7b; F=$T/engine/Game/Statventure.Game.Data/Magic/SpellPlaces.cs; W=$S/work-gm7-a6
cd $T/engine; source Tools/Scripts/env.sh >/dev/null 2>&1; export MSBUILDDISABLENODEREUSE=1 DOTNET_CLI_USE_MSBUILD_SERVER=0
cp $F $W/SpellPlaces.before; trap 'cp $W/SpellPlaces.before $F' EXIT
grep -c "ElementAtOrDefault(second ? 1 : 0)" $F
sed -i 's/ElementAtOrDefault(second ? 1 : 0)/ElementAtOrDefault(0)/' $F
dotnet build Tests/Statventure.Game.Tests -v q --nologo 2>&1 | grep -E " error |Error" | sort -u | head -5
bash $S/run1.sh $T Statventure.Game.Tests $W/code.log "FullyQualifiedName~.SpellPartsTests|FullyQualifiedName~.SpellRecordTests"
grep -E "^  Failed|Total tests" $W/code.log
cp $W/SpellPlaces.before $F
dotnet build Tests/Statventure.Game.Tests -v q --nologo 2>&1 | grep -E " error |Error" | sort -u | head -5
echo CODEENDED
