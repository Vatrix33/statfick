# The garments family (GM3 step 18; Docs/Game/Arms.md, "How it works", step 18): every heavy armour step 13 made, the
# whole outfit with its helmet (Q65, Q66), on each of the six fit bodies, by the manager's approved builders (this
# folder: the kit fitkit.py and arm13.py, the marks marks13.py, a module per maker, the weight rules weights.py),
# exported as skinned pieces with part slots (wear_slots.py), each piece stored once per body where it repeats (the
# user's Q190). Run inside Blender 5.2, headless, by Tools/Scripts/make-parts.sh:
#   blender -b --factory-startup -t 8 --python build.py -- <engine folder> <out folder> [path prefix ...]
#   blender -b --factory-startup --python build.py -- --units <engine folder>
# The second prints the family's units, a maker on a body ("unit garments/<maker>/<body>/"): make-parts.sh builds the
# family a Blender run per unit (each in a Blender of its own, and the shared lock let go between them). The first
# writes, for each maker and body (a prefix given: those a prefix's path starts or is started by):
#   <out>/garments/<maker>/<body>/<type>/<rarity>.json           the garment, a forge.garment record: its pieces' models
#   <out>/garments/<maker>/<body>/pieces/<piece>/<first use>.glb  a piece, skinned to the body's skeleton
# A piece is one mesh step 13 builds (an IM or a shell copied from the body), weighted by its rule, in its own .glb with
# the body's skeleton; two pieces of a maker on a body whose .glb bytes are the same are one model, named after the piece
# and the garment that uses it first (<type>-<rarity>, the table's order; -2, -3 ... after it when one garment has two
# such of one name). A garment lists its pieces in step 13's order.
#
# The table, from the forge's data (Assets/Data/data/forge): every maker of heavy armour (its armor categories) by its
# module (MODULES; a maker of heavy armour without one fails the build), every heavy armour type, the five rarity steps
# (O3), the six fit bodies (the anime family's mannequins). Each garment is built as step 13's wear.py builds it, in a
# fresh state: the family's modules imported anew for each (they set each other's globals when imported), after the
# body is built; step 13's sample ladder (arm13.LADDER) gives only the slots' own colours (the palette fills them).
import hashlib
import importlib
import json
import os
import sys
import tempfile
import time

HERE = os.path.dirname(os.path.abspath(__file__))
sys.dont_write_bytecode = True  # no __pycache__ in the repo
MODELS = os.path.normpath(os.path.join(HERE, ".."))
for path in (os.path.join(MODELS, "..", "BlenderReference"), os.path.join(MODELS, "anime"), os.path.join(MODELS, "weapon-parts"), HERE):
    sys.path.insert(0, os.path.normpath(path))

import bpy  # noqa: E402

import figure  # noqa: E402  (the anime family: the fit bodies)
import itemkit as K  # noqa: E402
import make_models as MM  # noqa: E402
import wear_slots as WS  # noqa: E402

RARITIES = ["common", "uncommon", "rare", "epic", "legendary"]
# The makers' modules (step 13's): a maker of heavy armour in the data needs one.
MODULES = {"roundtable": "rt13", "dwarven": "dw13", "church-of-talos": "ct13", "abyss": "ab13", "hearthforge": "hf13", "hellmade": "hm13"}
# The modules imported anew for each garment: the family's own (they set each other's globals when imported).
FRESH = ["weights", "arm13", "fitkit", "marks13", "rt13", "dw13", "ct13", "ab13", "hf13", "hm13", "hmroyal13"]
KEYS = WS.Keys(fixed={"plates": "plates", "lining": "lining", "fittings": "fittings"}, tiered={"rune": "plates"})
# Each part's first-rung sample material (step 13's arm13.LADDER[0]): the slots' own colours.
SAMPLES = {"plates": "iron", "lining": "wool", "fittings": "boiled-leather"}
GARMENT_RECORD = {"forge.garment": 1}


def records(engine, kind):
    folder = os.path.join(engine, "Assets", "Data", "data", "forge", kind)
    return {name[:-5]: json.load(open(os.path.join(folder, name))) for name in sorted(os.listdir(folder)) if name.endswith(".json")}


def table(engine):
    """The family's table: (makers [(id, module)], heavy types, bodies), in the data's orders."""
    makers = records(engine, "makers")
    armors = records(engine, "armors")
    heavy = sorted((m["order"], name) for name, m in makers.items() if "heavy" in (m.get("armor") or {}).get("categories", []))
    missing = [name for _, name in heavy if name not in MODULES]
    if missing:
        raise SystemExit(f"garments: no builder for the heavy armour of {', '.join(missing)} (build.py MODULES)")
    types = [name for _, name in sorted((a["order"], name) for name, a in armors.items() if a["category"] == "heavy")]
    manifest = json.load(open(os.path.join(MODELS, "anime", "manifest.json")))
    bodies = [m["name"].split("/", 1)[1] for m in manifest["models"] if m["name"].startswith("mannequins/")]
    return [(name, MODULES[name]) for _, name in heavy], types, bodies


def fresh():
    for name in FRESH:
        sys.modules.pop(name, None)


def outfit(module_name, kind, tier, name):
    """Step 13's outfit on the body: [(piece name, object)] bound to the rig, the body's own pieces removed."""
    fresh()
    rig, made = figure.build(name, "full")
    G = importlib.import_module("fitkit")
    G.reset()
    W = importlib.import_module("weights")
    pieces = {o.name: o for o in made}
    W.PIECES.clear()
    W.PIECES.update(pieces)
    W._SKIN.clear()
    module = importlib.import_module(module_name)
    ctx = dict(rig=rig, pieces=pieces, sex=figure.figure_of(name)[0], name=name, copy_of=W.copy_of)
    armour = []
    for part in module.outfit(kind, tier, ctx):
        if "socket" in part:
            raise ValueError(f"{module_name} {kind}: a piece laid on a socket (a shield) isn't a garment's")
        if "obj" in part:
            obj = part["obj"]
        else:
            obj = part["im"].build(sharp=part.get("sharp", 32.0))
            W.bind(obj, rig, part["rule"])
        armour.append(obj)
    # Blender's ".001" after a name a piece shares with another of the outfit
    names = [obj.name[:-4] if obj.name[-4:-3] == "." and obj.name[-3:].isdigit() else obj.name for obj in armour]
    for obj in made:
        bpy.data.objects.remove(obj, do_unlink=True)
    # The body's springs (its colliders, the bust's chains: springs.write's bone properties) are the body's alone (the
    # engine takes colliders from the body, and a worn chain at a bone the body has is the body's): not in the pieces.
    for bone in rig.data.bones:
        for key in ("colliders", "spring", "limit"):
            if key in bone:
                del bone[key]
    for i, obj in enumerate(armour):
        obj.name = obj.data.name = f"piece-{i}"
    return rig, list(zip(names, armour))


def export_piece(rig, obj, name, scratch):
    """One piece with the body's skeleton as .glb bytes."""
    obj.name = obj.data.name = name
    bpy.context.view_layer.update()
    for o in bpy.context.scene.objects:
        o.select_set(o == obj or o == rig)
    path = os.path.join(scratch, "piece.glb")
    MM.export(path, export_skins=True, use_selection=True)
    with open(path, "rb") as f:
        data = f.read()
    bpy.data.objects.remove(obj, do_unlink=True)
    return data


def piece_name(name):
    """A piece's name as a path's (lower case; a name the paths can't hold fails)."""
    out = name.lower()
    if not all(c.isascii() and (c.islower() or c.isdigit() or c in "-_.") for c in out) or out.endswith("."):
        raise ValueError(f"the piece {name} can't be named in a path")
    return out


def unit(out, maker, module_name, types, body, wanted):
    """A maker's garments on a body: each garment's record and its pieces, each distinct piece once."""
    known = {}            # sha256 of the bytes -> the piece's model path
    files = {}            # model path -> bytes
    garments = []
    with tempfile.TemporaryDirectory() as scratch:
        for kind in types:
            for tier, rarity in enumerate(RARITIES):
                started = time.time()
                WS.begin(MM, KEYS, maker, SAMPLES)
                rig, pieces = outfit(module_name, kind, tier, body)
                used, firsts = [], {}
                for name, obj in pieces:
                    data = export_piece(rig, obj, name, scratch)
                    digest = hashlib.sha256(data).hexdigest()
                    if digest not in known:
                        base = piece_name(name)
                        firsts[base] = firsts.get(base, 0) + 1
                        first = f"{kind}-{rarity}" + (f"-{firsts[base]}" if firsts[base] > 1 else "")
                        path = f"garments/{maker}/{body}/pieces/{base}/{first}"
                        known[digest] = path
                        files[path] = data
                    used.append("models/" + known[digest])
                garments.append((f"garments/{maker}/{body}/{kind}/{rarity}", used))
                print(f"garment {maker} {body} {kind} {rarity}: {len(used)} pieces, {time.time() - started:.1f} s", flush=True)
    written = 0
    for path, data in files.items():
        if wanted(path):
            target = os.path.join(out, path + ".glb")
            os.makedirs(os.path.dirname(target), exist_ok=True)
            with open(target, "wb") as f:
                f.write(data)
            written += 1
    for path, used in garments:
        if wanted(path):
            target = os.path.join(out, path + ".json")
            os.makedirs(os.path.dirname(target), exist_ok=True)
            with open(target, "w", newline="\n") as f:
                json.dump({"$types": GARMENT_RECORD, "pieces": used}, f, indent=2)
                f.write("\n")
            written += 1
    return written


def main():
    importlib.import_module("arm13")    # the cloths and leathers among the forge's threads (the samples' wool and leather)
    argv = sys.argv[sys.argv.index("--") + 1:]
    if argv[0] == "--units":
        makers, _, bodies = table(argv[1])
        for maker, _ in makers:
            for body in bodies:
                print(f"unit garments/{maker}/{body}/")
        return
    engine, out, prefixes = argv[0], argv[1], argv[2:]
    makers, types, bodies = table(engine)
    started = time.time()
    count = 0
    for maker, module_name in makers:
        for body in bodies:
            root = f"garments/{maker}/{body}/"
            if prefixes and not any(root.startswith(p) or p.startswith(root) for p in prefixes):
                continue
            count += unit(out, maker, module_name, types, body,
                          lambda path: not prefixes or any(path.startswith(p) for p in prefixes) or any(root.startswith(p) for p in prefixes))
    print(f"wrote {count} models and garments into {out} in {time.time() - started:.0f} s")


if __name__ == "__main__":
    main()
