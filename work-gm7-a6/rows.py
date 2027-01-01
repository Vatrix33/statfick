import sys
sys.dont_write_bytecode=True
sys.path.insert(0,"/tmp/claude-0/s/554588943032/scratchpad/wt/gm7b/engine/Tools/Spells")
import re, drafts, whole
for d in drafts.read_all():
    if d.element!="ice": continue
    print(f"== {d.name} | T{d.tier} {d.target} {d.action_points}AP {d.mana}M | changed={d.changed} | {d.augments}")
    print("  R:",whole.without_the_old(d.rule))
    if whole.without_the_old(d.rule)!=d.rule: print("  raw:",d.rule)
    if d.reference is not None: print("  ref:",d.reference[re.match(whole.REFERENCE,d.reference).end():], "| all:", d.reference)
    print("  D:",d.description)
    if d.weakening: print("  W:",d.weakening)
