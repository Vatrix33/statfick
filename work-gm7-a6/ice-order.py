"""Every list of two or more parts in the whole spells, in its order, with whom each is for."""
import json, sys, pathlib
root = pathlib.Path(sys.argv[1]); only = sys.argv[2:]
def short(p):
    k = p["$type"].removeprefix("spell.")
    e = p.get("effect", {})
    return f'{k}{"/" + e.get("$type","").removeprefix("effect.") if e else ""}({p.get("to","-")}{", " + p["status"] if "status" in p else ""}{", " + "+".join(p["statuses"]) if "statuses" in p else ""}{", when " + json.dumps(p["when"]) if "when" in p else ""}{", at " + p["at"] if "at" in p else ""})'
def lists(parts, at):
    if len(parts) > 1: yield at, parts
    for i, p in enumerate(parts):
        for f in ("while", "then", "parts"):
            if isinstance(p.get(f), list): yield from lists(p[f], f"{at}[{i}].{f}")
for f in sorted(root.glob("*.json")):
    r = json.loads(f.read_text())
    if only and r.get("element") not in only: continue
    for at, ps in lists(r.get("parts", []), ""):
        print(r["name"], at or ".", " > ".join(short(p) for p in ps))
