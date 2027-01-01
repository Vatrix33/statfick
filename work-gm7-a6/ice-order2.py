"""Pairs of parts in one list of a whole spell, for the same ones, where the order can change what comes of them."""
import json, pathlib, sys
root = pathlib.Path("Assets/Data/data/spells")
def lists(parts, at=""):
    yield at, parts
    for i, p in enumerate(parts):
        for f in ("while", "then"):
            if isinstance(p.get(f), list): yield from lists(p[f], f"{at}[{i}].{f}")
k = lambda p: p["$type"].removeprefix("spell.")
name = lambda p: p.get("status") or "+".join(p.get("statuses", [])) or k(p)
out = []
for f in sorted(root.glob("*.json")):
    r = json.loads(f.read_text())
    for at, ps in lists(r.get("parts", [])):
        rest = [p for p in ps if k(p) not in ("lasting", "trigger", "damage", "field", "turn-meter", "charge")]
        if len(rest) > 1: out.append((r["element"], r["name"], at, " > ".join(f"{k(p)}:{name(p)}({p.get('to','-')})" + (" when" + json.dumps(p["when"]) if "when" in p else "") for p in rest)))
for o in out: print(*o)
print(len(out))
