# The part families' table (GM3 step 18): which part models the game can ask for, read from the forge's data
# (Assets/Data/data/forge), and their paths (the game's rule: Game/Statventure.Game/Figures/PartModelPaths.cs, which
# the game's tests hold to the packs). Plain Python; build.py's runner (run) too.
import json
import os
import sys
import time

RARITIES = ["common", "uncommon", "rare", "epic", "legendary"]
GRADES = {1: "lesser", 2: "regular", 3: "greater"}


def join_of(role):
    """The point of the main part another part joins at (ItemFigures.JoinOf)."""
    return "join." + role


class Forge:
    """The forge's tables as their JSON files."""

    def __init__(self, engine):
        folder = os.path.join(engine, "Assets", "Data", "data", "forge")
        self.kinds = {kind: self._records(folder, kind) for kind in ("shapes", "makers", "materials", "weapons", "stones", "inks")}

    @staticmethod
    def _records(folder, kind):
        path = os.path.join(folder, kind)
        return {name[:-5]: json.load(open(os.path.join(path, name))) for name in sorted(os.listdir(path)) if name.endswith(".json")}

    def roles(self, shape):
        s = self.kinds["shapes"][shape]
        return [s["role"]] + ([s["alsoRole"]] if "alsoRole" in s else [])

    def makers_of(self, shape, only=None):
        """The makers who can make a weapon part of the shape (FE's partOptions over every material and rarity, and the
        masterworks' materials too): a material of the shape's role the maker works, the maker taking the role; only
        `only` if the type has one maker."""
        roles = set(self.roles(shape))
        out = set()
        for material in self.kinds["materials"].values():
            weapon = material.get("weapon")
            if not weapon or not roles & set(weapon["roles"]):
                continue
            for maker in weapon["makers"]:
                if roles & set(self.kinds["makers"][maker]["roles"]) and (only is None or maker == only):
                    out.add(maker)
        return sorted(out)

    def weapon_types(self):
        """The weapon types that aren't casters, by id."""
        return [kind for kind, w in self.kinds["weapons"].items() if not w.get("caster")]

    def weapon_parts(self):
        """Every weapon part model: (type, part index, shape, maker, rarity step, the club's body's kind or None)."""
        out = []
        for kind in self.weapon_types():
            weapon = self.kinds["weapons"][kind]
            for index, shape in enumerate(weapon["shapes"]):
                if shape is None:
                    continue
                for maker in self.makers_of(shape, weapon.get("onlyMaker")):
                    for tier in range(5):
                        for material_kind in (("metal", "wood") if kind == "club" and index == 0 else (None,)):
                            out.append((kind, index, shape, maker, tier, material_kind))
        return out


def part_path(kind, shape, maker, tier, material_kind=None):
    """A weapon part's model: weapon-parts/<type>/<shape>/<maker>/<rarity>[-<kind>]."""
    return f"weapon-parts/{kind}/{shape}/{maker}/{RARITIES[tier]}" + (f"-{material_kind}" if material_kind else "")


ROLES = {}   # each weapon type's parts' roles (its shapes' first roles), filled by run()


def run(models):
    """build.py's main: <engine folder> <out folder> [path prefix ...]; each model of models(engine) whose path starts
    with a prefix (all without one) built into <out folder>/<path>.glb."""
    argv = sys.argv[sys.argv.index("--") + 1:]
    engine, out, prefixes = argv[0], argv[1], argv[2:]
    forge = Forge(engine)
    for kind, weapon in forge.kinds["weapons"].items():
        ROLES[kind] = [forge.roles(shape)[0] if shape else None for shape in weapon["shapes"]]
    started = time.time()
    count = 0
    for path, build in models(engine):
        if prefixes and not any(path.startswith(p) for p in prefixes):
            continue
        build(os.path.join(out, path + ".glb"))
        count += 1
    print(f"wrote {count} models into {out} in {time.time() - started:.0f} s")
