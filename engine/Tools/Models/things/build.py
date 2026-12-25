# The things a town sells, as models (GM6 steps C3 to C6; samples until the user has chosen: README.md here). Inside Blender 5.2,
# headless, by Tools/Scripts/make-things.sh:
#   blender -b --factory-startup --python build.py -- <out folder> [name or family or "variants" ...]
# Writes <out>/<name>.glb for each thing and <out>/things.json: each one's family, rarity, tones, pose and number of triangles.
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.dont_write_bytecode = True  # no __pycache__ in the repo
sys.path.insert(0, HERE)

import beasts  # noqa: E402
import blooms  # noqa: E402
import fixtures  # noqa: E402
import flasks  # noqa: E402
import ingredients  # noqa: E402
import minerals  # noqa: E402
import plants  # noqa: E402
import supplies  # noqa: E402
import traps  # noqa: E402
import vehicles  # noqa: E402


class Several:
    """The modules that make one family's things together."""

    def __init__(self, *modules):
        self.makers = {name: maker for module in modules for name, maker in module.MAKERS.items()}
        self.NAMES = list(self.makers)
        self.RARITY = {name: rarity for module in modules for name, rarity in module.RARITY.items()}
        self.POSES = {name: pose for module in modules for name, pose in module.POSES.items()}

    def make(self, name):
        return self.makers[name]()


FAMILIES = {"flasks": flasks, "ingredients": Several(ingredients, plants, blooms, beasts, minerals), "supplies": Several(supplies, traps), "vehicles": vehicles, "fixtures": fixtures}


def main(out, wanted):
    os.makedirs(out, exist_ok=True)
    record = os.path.join(out, "things.json")
    known = json.load(open(record)) if os.path.exists(record) else {}
    for family, module in FAMILIES.items():
        others = getattr(module, "VARIANTS", [])
        for name in module.NAMES + others:
            # The variants for the page's questions only when asked for.
            if (wanted or name in others) and name not in wanted and not (family in wanted and name not in others) and not ("variants" in wanted and name in others):
                continue
            thing = module.make(name)
            triangles = thing.write(os.path.join(out, name + ".glb"))
            kind, rarity = module.described(name)[:2] if family == "flasks" else (family, module.RARITY[name])
            known[name] = {"family": "variants" if name in others else family, "order": (module.NAMES + others).index(name), "kind": kind, "rarity": flasks.RARITIES[rarity], "triangles": triangles,
                           "pose": getattr(module, "POSES", {}).get(name) or getattr(module, "POSE", {"yaw": 0, "pitch": 12}), "tones": thing.tones}
            print(f"made {name}: {triangles} triangles")
    with open(record, "w") as f:
        json.dump(known, f, indent=1, sort_keys=True)
    print("wrote", record)


if __name__ == "__main__":
    arguments = sys.argv[sys.argv.index("--") + 1:]
    main(os.path.abspath(arguments[0]), set(arguments[1:]))
