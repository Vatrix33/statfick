#!/usr/bin/env bash
# tests.sh <name> <classes> [fix]: without a build
W=/tmp/claude-0/s/554588943032/scratchpad/work-gm7-join; cd $W; rm -f $1.end
if [ "$3" = fix ]; then STATVENTURE_RECORD_FIXTURES=1 bash run.sh $1-fix LibraryRecordLayoutTests; fi
bash run.sh $1 "$2"
echo ALLENDED > $1.end
