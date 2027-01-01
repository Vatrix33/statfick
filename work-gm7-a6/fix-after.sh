W=/tmp/claude-0/s/554588943032/scratchpad/work-gm7-a6
until grep -q ALLENDED $W/f2.out 2>/dev/null; do sleep 3; done
grep -q " 0 Error" $W/f2.out && ! grep -q "Failed:" $W/f2.log || { echo "F2 BAD" > $W/ice-mutate-order.out; exit; }
/tmp/claude-0/s/554588943032/scratchpad/heavy.sh python3 -u $W/ice-mutate-order.py > $W/ice-mutate-order.out 2>&1
echo MUTENDED >> $W/ice-mutate-order.out
