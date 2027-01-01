"""Two neighbouring parts of every list of every Ice spell the other way round (not the hit), one pair of each spell in a lot: which test names the spell. Then the same for the other elements' spells that the new test names,
and single breaks for the battle tests. Puts every file back. Run it through heavy.sh once."""
import copy, glob, json, re, subprocess, sys
from pathlib import Path
S=Path("/tmp/claude-0/s/554588943032/scratchpad"); T=S/"wt/gm7b"; D=T/"engine/Assets/Data/data/spells"; LOG=S/"work-gm7-a6/mut-order.log"
def run(f):
    subprocess.run(["bash",str(S/"run1.sh"),str(T),"Statventure.Game.Tests",str(LOG),f]); return LOG.read_text()
def lists(parts,at="parts"):
    yield at,parts
    for i,p in enumerate(parts):
        for f in ("while","then"):
            if isinstance(p.get(f),list): yield from lists(p[f],f"{at}[{i}].{f}")
def swaps(d):
    """Each (what, record) with two neighbours swapped."""
    for n,(at,ps) in enumerate(lists(d["parts"])):
        for i in range(len(ps)-1):
            if ps[i]["$type"]=="spell.damage": continue
            e=copy.deepcopy(d); q=list(lists(e["parts"]))[n][1]; q[i],q[i+1]=q[i+1],q[i]
            yield f'{at} {ps[i]["$type"][6:]}/{ps[i+1]["$type"][6:]}',e
def lot(label,changes):
    before={p:p.read_bytes() for p in changes}; refused=[]
    try:
        for p,(name,what,e) in changes.items(): p.write_text(json.dumps(e,indent=2,ensure_ascii=False)+"\n")
        while True:
            log=run("FullyQualifiedName~.SpellPartsTests")
            bad={D/f"{m}.json" for m in re.findall(r"data/spells/([\w-]+)\.json: ",log)}&changes.keys()
            if not bad: break
            for p in bad: refused.append(changes.pop(p)[0]+": "+re.search(rf"{p.stem}\.json: (.*)",log)[1][:140]); p.write_bytes(before[p])
    finally:
        for p,b in before.items(): p.write_bytes(b)
    (S/f"work-gm7-a6/mut-order-{label}.log").write_text(log)
    blocks={m[1]:m[0] for m in re.finditer(r"Failed Statventure\.Game\.Tests\.SpellPartsTests\.(\S+) .*?Stack Trace",log,re.S)}
    print("##",label,"|",len(changes),"broken |",re.findall(r"Total tests: \d+|Passed: \d+|Failed: \d+",log),sorted(blocks),flush=True)
    print("   refused by the loader:",refused)
    for name,what,_ in changes.values():
        print("  ",name,"|",what,"|",[t for t,b in blocks.items() if re.search(rf"^{re.escape(name)}\b",b,re.M) or f'"{name}"' in b],flush=True)
if __name__=="__main__":
    ice={p:list(swaps(json.loads(p.read_text()))) for p in sorted(D.glob("*-ice-*.json"))}
    for k in range(max(map(len,ice.values()))):
        lot(f"ice{k+1}",{p:(e[k][1]["name"],*e[k]) for p,e in ice.items() if len(e)>k})
    names=["Ocean's Mercy","Phoenix Renewal","Restoration Tide","Tideborn Refuge","Purifying Spring","Turn to Stone"]
    others={}
    for p in D.glob("*.json"):
        d=json.loads(p.read_text())
        if d["name"] in names: others[p]=(d["name"],*next(swaps(d)))
    lot("others",others)
    for file in ("cryostasis-ice-support","purifying-spring-water-support","rime-spike-ice-damage","freezing-spray-ice-damage","permafrost-torrent-ice-damage"):
        p=D/f"{file}.json"; b=p.read_bytes(); d=json.loads(b); what,e=list(swaps(d))[-1]
        try: p.write_text(json.dumps(e,indent=2,ensure_ascii=False)+"\n"); log=run("FullyQualifiedName~.BattleSpellHelpTests|FullyQualifiedName~.BattleSpellHitsTests")
        finally: p.write_bytes(b)
        print("## battle:",file,what,re.findall(r"Total tests: \d+",log),sorted(set(re.findall(r"Failed Statventure\.Game\.Tests\.([^\[\n]+)",log))),[m[:200] for m in re.findall(r"Error Message:\n(.*?)\n\s+Stack Trace",log,re.S)],flush=True)
    log=run("FullyQualifiedName~.SpellPartsTests|FullyQualifiedName~.BattleSpellHelpTests|FullyQualifiedName~.BattleSpellHitsTests"); print("unbroken:",re.findall(r"(?:Total tests|Passed|Failed): \d+",log)); print("MUTENDED")
