"""The last form of the test of the order: all its spells the other way round, one without the longer turns, then the unbroken ones. Run it through heavy.sh once."""
import importlib.util, json, re
s=importlib.util.spec_from_file_location("o","/tmp/claude-0/s/554588943032/scratchpad/work-gm7-a6/ice-mutate-order.py"); o=importlib.util.module_from_spec(s); s.loader.exec_module(o)
names={"Ocean's Mercy","Ocean Without Shores","Phoenix Renewal","Restoration Tide","Tideborn Refuge","Purifying Spring","Cryostasis","Freezing Spray"}; c={}
for p in o.D.glob("*.json"):
    d=json.loads(p.read_text())
    if d["name"] in names:
        # Heal, Mana, cure: two steps to turn it round.
        if d["name"]=="Ocean Without Shores": d["parts"][0],d["parts"][2]=d["parts"][2],d["parts"][0]; c[p]=(d["name"],"heal/cure",d)
        else: c[p]=(d["name"],*list(o.swaps(d))[-1 if d["name"]=="Cryostasis" else 0])
assert len(c)==8; o.lot("last",c)
p=o.D/"permafrost-torrent-ice-damage.json"; b=p.read_bytes(); t=b.decode(); assert t.count('"moreTurns": 2')==1
try: p.write_text(t.replace('"moreTurns": 2','"moreTurns": 1')); log=o.run("FullyQualifiedName~.BattleSpellHitsTests")
finally: p.write_bytes(b)
print("## permafrost one turn:",re.findall(r"Total tests: \d+",log),sorted(set(re.findall(r"Failed Statventure\.Game\.Tests\.([^\[\n]+)",log))),flush=True)
log=o.run("FullyQualifiedName~.SpellPartsTests|FullyQualifiedName~.BattleSpellHelpTests|FullyQualifiedName~.BattleSpellHitsTests"); print("unbroken:",re.findall(r"(?:Total tests|Passed|Failed): \d+",log)); print("MUTENDED")
