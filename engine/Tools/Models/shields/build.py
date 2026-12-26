# The shields family (GM3 step 18; Docs/Game/Arms.md, "How it works", step 18): every shield step 13 made, by the
# manager's approved builders (this folder: sh13.py, Roundtable's and the shared kit, and a module per maker of its own
# shapes, dwsh13.py, ctsh13.py, hfsh13.py, hmsh13.py, oush13.py; the garments family's kit beside it, ../garments), exported
# as rigid items with part slots (../garments/wear_slots.py). Run inside Blender 5.2, headless, by Tools/Scripts/make-parts.sh:
#   blender -b --factory-startup -t 8 --python build.py -- <engine folder> <out folder> [path prefix ...]
# writes <out folder>/<path>.glb for each model of the table (those whose path starts with a prefix given):
#   shields/<type>/<maker>/<rarity>-<wood|metal>
# The table, from the forge's data (Assets/Data/data/forge): every shield type, every maker of shields with a builder
# (sh13.SHIELDS dispatches by maker; a maker of shields the builders don't make, BUILT, and that isn't later art, LATER,
# fails the build), the five rarity steps (O3) and both kinds of face (a shield's face is wood or metal: the forge's face part).
# A shield is built as step 13's sh13 builds it at its step, its face of the kind (step 13's sheets had wood at the first
# two steps and metal from rare: sh13.FACE_LADDER; planks on a wooden kite's and tower's face; Hearthforge's, the
# Church's and the Dwarven buckler's faces metal plates whatever the kind), its pieces joined into one mesh in the
# shield socket's frame (sh13's: Y along the forearm, Z out of the face, the top toward +X; the socket's own axes, as the
# humanoid family's stand-in shield, so it sits on socket.shield.L as step 13's wear.py laid it). The face's metal plate
# (sh13's `plate`, the rim's metal on a wooden face in step 13) is the face's slots on a metal face and the rim's on a
# wooden one; every other Part a maker makes for its marks is the rim's (KEYS).
import importlib
import json
import os
import sys
import time

HERE = os.path.dirname(os.path.abspath(__file__))
sys.dont_write_bytecode = True  # no __pycache__ in the repo
MODELS = os.path.normpath(os.path.join(HERE, ".."))
for path in (os.path.join(MODELS, "..", "BlenderReference"), os.path.join(MODELS, "anime"), os.path.join(MODELS, "weapon-parts"),
             os.path.join(MODELS, "garments"), HERE):
    sys.path.insert(0, os.path.normpath(path))

import bpy  # noqa: E402

import make_models as MM  # noqa: E402
import slots as S  # noqa: E402
import wear_slots as WS  # noqa: E402

RARITIES = ["common", "uncommon", "rare", "epic", "legendary"]
KINDS = ["wood", "metal"]
# The makers sh13 builds shields for (its own shapes: Roundtable's; the others' modules); later art: none.
BUILT = ["roundtable", "dwarven", "church-of-talos", "hearthforge", "hellmade", "outlaw"]
LATER = []
# The modules imported anew for each shield (the shields' and the garments' kit they use).
FRESH = ["sh13", "dwsh13", "ctsh13", "hfsh13", "hmsh13", "oush13", "arm13", "fitkit", "marks13", "rt13", "ct13", "hf13", "hm13", "hmroyal13",
         "elt13", "oult13"]
# A metal face's sample (a wooden face's is sh13's first step's oak), the rim's and the grip's (sh13's first step's).
FACE_SAMPLE = {"wood": "oakwood", "metal": "iron"}
SAMPLES = {"rim": "iron", "grip": "boiled-leather"}


def keys(kind):
    return WS.Keys(tiered={"face": "face", "plate": "face" if kind == "metal" else "rim", "rim": "rim", "grip": "grip",
                           "ctlogo": "rim", "hfrim": "rim", "hmplate": "rim", "rune": "rim", "loot": "rim"})


def records(engine, kind):
    folder = os.path.join(engine, "Assets", "Data", "data", "forge", kind)
    return {name[:-5]: json.load(open(os.path.join(folder, name))) for name in sorted(os.listdir(folder)) if name.endswith(".json")}


def table(engine):
    """The family's table: (makers, shield types), in the data's orders."""
    makers = records(engine, "makers")
    armors = records(engine, "armors")
    shielders = [name for _, name in sorted((m["order"], name) for name, m in makers.items() if "shield" in (m.get("armor") or {}).get("categories", []))]
    missing = [name for name in shielders if name not in BUILT and name not in LATER]
    if missing:
        raise SystemExit(f"shields: no builder for the shields of {', '.join(missing)} (build.py BUILT)")
    types = [name for _, name in sorted((a["order"], name) for name, a in armors.items() if a["category"] == "shield")]
    return [name for name in shielders if name in BUILT], types


def shield(path, kind, maker, tier, face):
    """One shield: sh13's at the step, its face of the kind, its pieces joined, exported."""
    WS.begin(MM, keys(face), maker, {"face": FACE_SAMPLE[face], **SAMPLES})
    for name in FRESH:
        sys.modules.pop(name, None)
    importlib.import_module("arm13")
    sh13 = importlib.import_module("sh13")
    sh13.FACE_LADDER[tier] = FACE_SAMPLE[face]      # the face's kind decides the shape (sh13.materials' wooden)
    ims = sh13.SHIELDS[kind](tier, maker=maker)
    objects = [im.build(sharp=34.0) for im in ims if im.f]
    S.joined(objects, "shield")
    S.write(MM, path)


def main():
    argv = sys.argv[sys.argv.index("--") + 1:]
    engine, out, prefixes = argv[0], argv[1], argv[2:]
    importlib.import_module("arm13")    # the cloths and leathers among the forge's threads (the samples' leather)
    makers, types = table(engine)
    started = time.time()
    count = 0
    for kind in types:
        for maker in makers:
            for tier, rarity in enumerate(RARITIES):
                for face in KINDS:
                    path = f"shields/{kind}/{maker}/{rarity}-{face}"
                    if prefixes and not any(path.startswith(p) for p in prefixes):
                        continue
                    shield(os.path.join(out, path + ".glb"), kind, maker, tier, face)
                    count += 1
    print(f"wrote {count} models into {out} in {time.time() - started:.0f} s")


if __name__ == "__main__":
    main()
