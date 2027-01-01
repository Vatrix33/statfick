"""Single breaks: what Ice's battle tests, its places and the number lists hold. Data first (built tests), then the place in the code (a build)."""
import re, subprocess
from pathlib import Path
S=Path("/tmp/claude-0/s/554588943032/scratchpad"); T=S/"wt/gm7b"; D=T/"engine/Assets/Data/data/spells"; LOG=S/"work-gm7-a6/mut2.log"
ENDS=',\n    {\n      "$type": "spell.end-statuses",\n      "to": "%s",\n      "when": {\n        "status": "frozen"\n      },\n      "statuses": [\n        "frozen"\n      ]\n    }'
LOTS=[
 ("battle",[("glacial-lance",ENDS%"target",""),("rime-spike",ENDS%"target",""),("shatterstorm",ENDS%"all-enemies",""),
            ("winters-needle",'"percent": 15','"percent": 10'),("the-unending-winter",'"status": "frozen"','"status": "chilled",\n      "stacks": 3')],"FullyQualifiedName~.BattleSpellHitsTests"),
 ("shatterstorm alone",[("shatterstorm",ENDS%"all-enemies","")],"FullyQualifiedName~.BattleSpellHitsTests.TheFrozen"),
 ("rime spike alone",[("rime-spike",ENDS%"target","")],"FullyQualifiedName~.BattleSpellHitsTests.TheFrozen"),
 ("needle alone",[("winters-needle",'"percent": 15','"percent": 10')],"FullyQualifiedName~.BattleSpellHitsTests.TheFrozen"),
 ("places",[("dragonbreath-rimefang","{3.chance}","{2.chance}"),("absolute-spear","{3.chance}","{2.chance}"),("frozen-tomb","{turns} turns","{3.turns} turns"),("glacial-lance","{more}","{chance}")],"FullyQualifiedName~.SpellPartsTests"),
 ("a word",[("ice-mirror","an even chance","a fair chance"),("frost-nova","once more","twice more")],"FullyQualifiedName~.SpellPartsTests"),
]
def run(f):
    subprocess.run(["bash",str(S/"run1.sh"),str(T),"Statventure.Game.Tests",str(LOG),f]); return LOG.read_text()
for label,edits,f in LOTS:
    ps=[(D/f"{n}-ice-damage.json" if (D/f"{n}-ice-damage.json").exists() else D/f"{n}-ice-support.json",o,w) for n,o,w in edits]; before={p:p.read_bytes() for p,_,_ in ps}
    try:
        for p,o,w in ps:
            t=p.read_text(); assert t.count(o)==1,(label,p.name,t.count(o)); p.write_text(t.replace(o,w))
        log=run(f)
    finally:
        for p,b in before.items(): p.write_bytes(b)
    print("##",label,"|",re.findall(r"Total tests: \d+",log),"|",sorted(set(re.findall(r"Failed Statventure\.Game\.Tests\.(\S+)",log))),flush=True)
    for m in re.findall(r"Error Message:\n(.*?)\n\s+Stack Trace",log,re.S): print("   ",m[:700].replace("\n","\n    "),flush=True)
print("MUTENDED")
