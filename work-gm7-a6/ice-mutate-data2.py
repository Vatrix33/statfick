"""Breaks every Ice record in lots (one break in each), runs the built tests once for a lot, and looks whether each spell is named by the test that should. Puts every file back."""
import copy, glob, json, re, subprocess, sys
from pathlib import Path
S=Path("/tmp/claude-0/s/554588943032/scratchpad"); T=S/"wt/gm7b"; LOG=S/"work-gm7-a6/mut.log"
FILES=sorted(p for p in map(Path,glob.glob(str(T/"engine/Assets/Data/data/spells/*-ice-*.json"))))
WHOM={"target":"all-enemies","all-enemies":"random-enemy","random-enemy":"all-enemies","self":"all-allies","all-allies":"self","ally":"self"}
def hit(p): return p["$type"]=="spell.damage"
def last(d): return next((p for p in reversed(d["parts"]) if not hit(p)),d["parts"][-1])
def whom(d):
    p=last(d)
    if p.get("to")=="ally" and sum(q.get("to")=="ally" for q in d["parts"])==1: return None
    if "to" in p: p["to"]=WHOM[p["to"]]; return "whom"
def walk(o):
    if isinstance(o,dict):
        yield o
        for v in o.values(): yield from walk(v)
    elif isinstance(o,list):
        for v in o: yield from walk(v)
def what(d):
    for o in walk(d["parts"]):
        if o.get("status")=="chilled" and o.get("$type")=="spell.status": o["status"]="soaked"; return "another status"
        if o.get("status")=="frozen" and o.get("$type") in("spell.status","spell.change-status"): o["status"]="shocked"; return "another status"
        if o.get("statuses"): o["statuses"]=["soaked"]; return "another status"
        if o.get("elements"): o["elements"]=["earth"]; return "another element"
        if o.get("target") in("armor","speed","evasion"): o["target"]={"armor":"evasion","evasion":"armor","speed":"luck"}[o["target"]]; return "another number of them"
        if o.get("$type")=="effect.spell-power-percent": o["element"]="fire"; return "another element"
def when(d):
    for p in d["parts"]:
        for o in walk(p):
            if o is not p and "when" in o and o.get("$type") is None: continue
            if o.get("$type") and o.get("when"): del o["when"]; return "no condition"
    for o in walk(d["parts"]):
        if o.get("more") and "when" in o["more"][0]: o["more"][0].pop("when"); return "more for everybody"
    if len(d["parts"])>1: d["parts"]=d["parts"][::-1]; return "the other way round"
    for o in walk(d["parts"]):
        if o.get("attackKinds"): o["attackKinds"]=["ranged"]; return "other attacks"
        if o.get("at"): o["at"]={"turn-start":"casts","struck":"hits","hits":"struck","ends":"turn-start"}[o["at"]]; return "another moment"
def number(d):
    for o in walk(d["parts"][::-1]):
        for k in ("chance","amount","turns","percent","uses","stacks","moreTurns","maxHpPercent","catchPercent","bossResistsPercent","maxHpOfPower"):
            if isinstance(o.get(k),(int,float)) and not(k=="percent" and o[k]==100): o[k]+=1 if o[k]>0 else -1; return f"{k} by one"
def places(d):
    swaps={"Dragonbreath - Rimefang":("{3.chance}","{chance}"),"Absolute Spear":("{3.chance}","{chance}")}
LOTS={"whom":(whom,"ItDoesWhatTheSurveyFound"),"what":(what,"ItDoesWhatTheSurveyFound"),"when":(when,"ItDoesWhatTheSurveyFound"),"number":(number,"ItDoesWhatTheSurveyFound")}
# Run it through heavy.sh once: it holds the slot. What the loader itself refuses is put back and told, and the lot runs again without it.
def run():
    subprocess.run(["bash",str(S/"run1.sh"),str(T),"Statventure.Game.Tests",str(LOG),"FullyQualifiedName~.SpellPartsTests"]); return LOG.read_text()
if __name__=="__main__":
  for lot in sys.argv[1:] or LOTS:
    change,test=LOTS[lot]; before={p:p.read_bytes() for p in FILES}; did={}; refused=[]
    try:
        for p in FILES:
            d=json.loads(before[p]); told=change(d)
            if told: did[p]=(d["name"],told); p.write_text(json.dumps(d,indent=2,ensure_ascii=False)+"\n")
        while True:
            log=run(); bad={T/"engine/Assets/Data/data/spells"/f"{m}.json" for m in re.findall(r"data/spells/([\w-]+)\.json: ",log)}&did.keys()
            if not bad: break
            for p in bad: refused.append(did.pop(p)[0]+": "+re.search(rf"{p.stem}\.json: (.*)",log)[1][:140]); p.write_bytes(before[p])
    finally:
        for p,b in before.items(): p.write_bytes(b)
    (S/f"work-gm7-a6/mut-{lot}.log").write_text(log)
    block=re.search(rf"Failed \S+\.{test} .*?Stack Trace",log,re.S); block=block[0] if block else ""
    unseen=[f"{n} ({w})" for n,w in did.values() if f"\n{n}: " not in block]
    others=sorted({l.split(": ")[0] for l in block.splitlines()[3:] if ": " in l}-{n for n,_ in did.values()})
    print("##",lot,"|",len(did),"broken |",re.findall(r"Total tests: \d+",log),"| failed:",sorted(set(re.findall(r"Failed Statventure\.Game\.Tests\.(\S+)",log))),"\n   unseen:",unseen,"\n   others named:",others,"\n   refused by the loader:",refused,flush=True)
print("MUTENDED")
