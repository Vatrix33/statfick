# skirtrule13.py: the light armours' skirts on the robe rule (GM3 step 13, the manager's scratch). The user's answer
# (2026-12-20) Q334 "Fix all four": on the light frame's rules (the skirt halves "side-skirt", the panels before and behind
# "hanging") the striding thighs carried the trousers out through the front of the vest's skirts (up to 59 mm, 100+ points
# a pose); the vest's skirts, the tunic's skirt under them and what hangs on them (Abyss's claws, Elven's tails and the
# sash's ends, Outlaw's torn tunic) all on "robe" drape over the thighs together (under 8 mm). Used by abltr13, eltr13,
# oultr13 and vpltr13 (Hearthforge, Hellmade and Boreal Bolt were clear already).
# (GM3 step 18: the manager's step 13 module as approved, its environment switches constants at their own values.)

RULE = "robe"
FROM = ("side-skirt", "hanging")


def robed(parts):
    return [dict(p, rule=RULE) if "im" in p and p.get("rule") in FROM else p for p in parts]
