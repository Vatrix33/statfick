import json,re,sys
sys.dont_write_bytecode=True
sys.path.insert(0,"/tmp/claude-0/s/554588943032/scratchpad/wt/gm7b/engine/Tools/Spells")
import drafts, make, whole
heads,spells,kept=make.make(wholes=make.read_parts())
def short(p):
    if isinstance(p,dict):
        t=p.get("$type","").replace("spell.","").replace("effect.","")
        return t+"{"+", ".join(f"{k}={short(v)}" for k,v in p.items() if k!="$type")+"}"
    if isinstance(p,list): return "["+"; ".join(short(x) for x in p)+"]"
    return str(p)
for d in drafts.read_all():
    if d.element!="ice": continue
    id,s=next((i,s) for i,s in spells.items() if s["name"]==d.name)
    print(f"== {d.name} | {id} | {d.target}")
    print("  R:",whole.without_the_old(d.rule))
    for i,p in enumerate(s["parts"],1): print(f"   {i}.",short(p))
    print("  T:",s["description"])
