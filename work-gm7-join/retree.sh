#!/usr/bin/env bash
# retree.sh <name> <fix.py ...>: the fixes laid on a stored tree: <name>.tree becomes the new one
S=/tmp/claude-0/s/554588943032/scratchpad; J=$S/work-gm7-join; cd $S/wt/magic; n=$1; shift; t=$(cat $J/$n.tree); X=$J/x; rm -rf $X; mkdir -p $X/Magic
for f in BattleSpellGuardsTests OldCastingTests; do git show $t:engine/Tests/Statventure.Game.Tests/Magic/$f.cs > $X/Magic/$f.cs; done
for p in "$@"; do python3 $J/$p $X || exit 1; done
export GIT_INDEX_FILE=$J/idx; git read-tree $t
for f in BattleSpellGuardsTests OldCastingTests; do git update-index --cacheinfo 100644,$(git hash-object -w $X/Magic/$f.cs),engine/Tests/Statventure.Game.Tests/Magic/$f.cs; done
git write-tree > $J/$n.tree; rm -f $J/idx; rm -rf $X; cat $J/$n.tree
