#!/bin/bash
# after.sh name...: flashes counted, the film made, and the raw frames gone but for a small copy of every picture (jpg) to look at
cd /tmp/claude-0/s/554588943032/scratchpad/work-gm7-d2b
for f in "$@"; do STEP=2 nice python3 flash.py $f | tee -a flash-wind.txt; nice python3 film.py $f; mkdir -p small/$f; python3 - "$f" <<'P'
import sys,glob
from PIL import Image
for p in glob.glob(f"raw/{sys.argv[1]}/[0-9]*.png"): Image.open(p).convert("RGB").save(p.replace("raw/","small/").replace(".png",".jpg"),quality=88)
P
rm -rf raw/$f; done
