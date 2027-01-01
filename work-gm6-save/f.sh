#!/usr/bin/env bash
# f.sh <log> : the messages of the failed tests, shortly
awk '/^  Failed /{p=1} p{print} /Stack Trace/{c=5} c>0{c--; if(c==0){p=0}} ' $1 | grep -a -v "InvokeMethod\|^\[xUnit" | sed -E 's#/tmp/claude-0/s/[0-9]+/scratchpad/wt/c1/engine/Tests/##g' | cut -c1-${2:-700}
