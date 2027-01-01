#!/usr/bin/env bash
# all.sh <name> <classes> [fix]: build, then (if it built) the layout run with recording if "fix", then the classes. One at a time; ends with ALLENDED in <name>.end
S=/tmp/claude-0/s/554588943032/scratchpad; W=$S/work-gm7-join; cd $W; rm -f $1.end
bash build.sh
if grep -q "error" build.log; then echo "BUILD FAILED" > $1.end; exit 1; fi
if [ "$3" = fix ]; then STATVENTURE_RECORD_FIXTURES=1 bash run.sh $1-fix LibraryRecordLayoutTests; fi
bash run.sh $1 "$2"
echo ALLENDED > $1.end
