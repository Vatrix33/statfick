W=/tmp/claude-0/s/554588943032/scratchpad/work-gm7-a6
bash $W/ice-build.sh f3
grep -q " 0 Error" $W/f3.out || { echo "F3 BAD" > $W/ice-mutate-order2.out; exit; }
/tmp/claude-0/s/554588943032/scratchpad/heavy.sh python3 -u $W/ice-mutate-order2.py > $W/ice-mutate-order2.out 2>&1
echo MUTENDED >> $W/ice-mutate-order2.out
cd /tmp/claude-0/s/554588943032/scratchpad/wt/gm7b && git status --short engine/Assets > $W/f3.assets
bash $W/wide3.sh wide-fix.log
