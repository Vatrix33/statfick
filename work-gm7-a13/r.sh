# r.sh [log]: the failures of a run, short
W=/tmp/claude-0/s/554588943032/scratchpad/work-gm7-a13; L=$W/${1:-t}.log
grep -A14 -E "^\s+Failed " $L | grep -vE "RuntimeMethodHandle|InterpretedInvoke|RuntimeMethodInfo|^--|MethodBaseInvoker|Stack Trace|Error Message" | sed "s#/tmp/claude.*Statventure.Game.Tests/##; s#Statventure.Game.Tests\.##g" | cut -c1-${2:-260} | head -${3:-90}; grep -E "Total tests|Passed:|Failed:|RUNENDED" $L
