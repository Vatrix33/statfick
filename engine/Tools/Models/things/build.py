# The things a town sells, as models (GM6 steps C4 to C6; samples until the user has chosen: README.md here). Inside Blender 5.2,
# headless, by Tools/Scripts/make-things.sh:
#   blender -b --factory-startup --python build.py -- <out folder> [name ...]
# Writes <out>/<name>.glb for each thing and <out>/things.json: each one's family, rarity, tones, pose and number of triangles.
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.dont_write_bytecode = True  # no __pycache__ in the repo
sys.path.insert(0, HERE)

import flasks  # noqa: E402
import ingredients  # noqa: E402
import supplies  # noqa: E402

FAMILIES = {"flasks": flasks, "ingredients": ingredients, "supplies": supplies}


def main(out, wanted):
    os.makedirs(out, exist_ok=True)
    record = os.path.join(out, "things.json")
    known = json.load(open(record)) if os.path.exists(record) else {}
    for family, module in FAMILIES.items():
        for name in module.NAMES:
            if wanted and name not in wanted and family not in wanted:
                continue
            thing = module.make(name)
            triangles = thing.write(os.path.join(out, name + ".glb"))
            rarity = module.FLASKS[name][1] if family == "flasks" else module.RARITY[name]
            known[name] = {"family": family, "rarity": flasks.RARITIES[rarity], "triangles": triangles,
                           "pose": getattr(module, "POSES", {}).get(name) or getattr(module, "POSE", {"yaw": 0, "pitch": 12}), "tones": thing.tones}
            print(f"made {name}: {triangles} triangles")
    with open(record, "w") as f:
        json.dump(known, f, indent=1, sort_keys=True)
    print("wrote", record)


if __name__ == "__main__":
    arguments = sys.argv[sys.argv.index("--") + 1:]
    main(os.path.abspath(arguments[0]), set(arguments[1:]))
