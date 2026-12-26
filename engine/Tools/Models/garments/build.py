# The garments family (GM3 step 18; Docs/Game/Arms.md, "How it works", step 18): every heavy and light armour and clothing
# step 13 made, the whole outfit (the heavy with its helmet, Q65, Q66; the light with the head bare, Q164; the clothing
# with its hood down and up, Q201), on each of the six fit bodies, by the manager's approved builders (this folder: the kit
# fitkit.py and arm13.py, the marks marks13.py, the light armours' frame light13.py, the clothing's cloth13.py, a module
# per maker and category, the weight rules weights.py), exported as skinned pieces with part slots (wear_slots.py), each
# piece of a unit stored once where it repeats (the user's Q190). Run inside Blender 5.2, headless, by
# Tools/Scripts/make-parts.sh:
#   blender -b --factory-startup -t 8 --python build.py -- [--sample] <engine folder> <out folder> [path prefix[@<category>] ...]
#   blender -b --factory-startup --python build.py -- --units <engine folder>
# The second prints the family's units, a maker's armour of a category on a body ("unit garments/<maker>/<body>/@<category>",
# heavy, light or clothing): make-parts.sh builds the family a Blender run per unit (each in a Blender of its own, and the shared
# lock let go between them). The first writes, for each maker, category and body (a prefix given: those a prefix's path
# starts or is started by, of its category when it names one; a unit is built whole, so that its pieces are named as the
# family's, or with --sample only the garments under the prefixes, for a look or a test):
#   <out>/garments/<maker>/<body>/<type>/<rarity><variant>.json   the garment built: its pieces, in step 13's order, and
#                                                                  the body's pieces it takes the place of (hides)
#   <out>/garments/<maker>/<body>/<pieces>/<piece>/<first use>.glb a piece, skinned to the body's skeleton, in the
#                                                                  category's folder (outfits.PIECES)
# A piece is one mesh step 13 builds (an IM or a shell copied from the body), weighted by its rule, in its own .glb with
# the body's skeleton; two pieces of a maker's category on a body whose .glb bytes are the same are one model, named
# after the piece and the garment that uses it first (<type>-<rarity><variant>, the table's order; -2, -3 ... after it when one
# garment has two such of one name). share.py then makes the family's models and forge.garment records of every unit built:
# each shape on a body once whoever wears it, the record naming a garment's own slots (the user's Q276).
#
# The table (outfits.py), from the forge's data (Assets/Data/data/forge): every maker of a category (its armor categories)
# by its module (a maker of the category without one fails the build), every armour type of it, the five rarity steps (O3),
# the six fit bodies (the anime family's mannequins). Each garment is built as step 13's wear.py builds it, in a
# fresh state: the family's modules imported anew for each (they set each other's globals when imported), after the
# body is built; step 13's sample ladder (arm13.LADDER) gives only the slots' own colours (the palette fills them).
import functools
import hashlib
import importlib
import itertools
import json
import os
import sys
import tempfile
import time

HERE = os.path.dirname(os.path.abspath(__file__))
sys.dont_write_bytecode = True  # no __pycache__ in the repo
MODELS = os.path.normpath(os.path.join(HERE, ".."))
for path in (os.path.join(MODELS, "..", "BlenderReference"), os.path.join(MODELS, "anime"), os.path.join(MODELS, "weapon-parts"),
             os.path.join(MODELS, "caster-parts"), HERE):
    sys.path.insert(0, os.path.normpath(path))

import bpy  # noqa: E402

import figure  # noqa: E402  (the anime family: the fit bodies)
import man_head  # noqa: E402
import itemkit as K  # noqa: E402
import make_models as MM  # noqa: E402
import outfits  # noqa: E402
import wear_slots as WS  # noqa: E402
from outfits import MODULES, PIECES, RARITIES  # noqa: E402

# The modules imported anew for each garment: the family's own (they set each other's globals when imported).
FRESH = ["weights", "arm13", "fitkit", "marks13", "rt13", "dw13", "ct13", "ab13", "hf13", "hm13", "hmroyal13", "light13", "elt13", "bblt13",
         "ablt13", "hmlt13", "hflt13", "oult13", "vlt13", "cloth13", "imcl13", "ctcl13", "eltcl13", "bbcl13", "oucl13", "hmcl13", "vpcl13",
         "strap13", "skirtrule13", "tucked13", "rtc13", "ctr13", "dwr13", "abr13", "hmr13", "abltr13", "hmltr13", "eltr13", "oultr13", "bbltr13", "vpltr13"]
KEYS = WS.Keys(fixed={"plates": "plates", "shell": "shell", "lining": "lining", "fittings": "fittings"}, tiered={"rune": "plates"})
# The clothing's: the Church's bolts and clasps are made as on its plate (ct13.materials), in the maker's own colours, which
# are its weave's too.
CLOTH_KEYS = WS.Keys(fixed={"weave": "weave", "lining": "lining", "trim": "trim", "braid": "trim"}, makers={"plates": "weave", "fittings": "weave"})
KEYS_OF = {"heavy": KEYS, "light": KEYS, "clothing": CLOTH_KEYS}
# Each part's first-rung sample material (step 13's arm13.LADDER[0]; light13's, its metals' for the shell; cloth13's): the
# slots' own colours.
SAMPLES = {"plates": "iron", "shell": "iron", "lining": "wool", "fittings": "boiled-leather", "weave": "wool", "trim": "iron"}
# The trim a garment is built with, by its kind (the kind decides the braid, the slots the colour; as the shields' FACE_SAMPLE).
TRIM_SAMPLE = {"fabric": "golden-thread", "metal": "iron"}


# (the man's head is built with every body and asks its measures at a height 900 times for a ring: each once, a fifth of a
# man's unit's time)
man_head.dims = functools.lru_cache(maxsize=None)(man_head.dims)


def fresh():
    for name in FRESH:
        sys.modules.pop(name, None)


def outfit(module_name, kind, tier, name, trim=None, hood=False):
    """Step 13's outfit on the body: [(piece name, object)] bound to the rig, the body's own pieces removed, and the names of
    those it takes the place of (a garment hides them: Elven's women's shorts under a skirt shorter than they are). The
    clothing's with a trim of the kind `trim` and the hood up where `hood`."""
    fresh()
    rig, made = figure.build(name, "full")
    G = importlib.import_module("fitkit")
    G.reset()
    W = importlib.import_module("weights")
    pieces = {o.name: o for o in made}
    W.PIECES.clear()
    W.PIECES.update(pieces)
    W._SKIN.clear()
    if trim:
        C = importlib.import_module("cloth13")
        C.TRIMS[tier] = TRIM_SAMPLE[trim]
        C.HOOD[0] = hood
    module = importlib.import_module(module_name)
    ctx = dict(rig=rig, pieces=pieces, sex=figure.figure_of(name)[0], name=name, copy_of=W.copy_of)
    armour = []
    for part in module.outfit(kind, tier, ctx):
        if "socket" in part:
            raise ValueError(f"{module_name} {kind}: a piece laid on a socket (a shield) isn't a garment's")
        if "obj" in part:
            obj = part["obj"]
        else:
            # (a metal trim's braid a piece of its own after the one it lies on, whose rest is the fabric trim's, stored once)
            braid = C.braid_of(part["im"]) if trim else None
            obj = part["im"].build(sharp=part.get("sharp", 32.0))
            W.bind(obj, rig, part["rule"], part.get("seats"))
            if braid:
                if part.get("seats"):
                    raise ValueError(f"{module_name} {kind}: {obj.name} has seats and a braid, which would ride apart")
                armour.append(obj)
                obj = braid.build(sharp=part.get("sharp", 32.0))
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
    hides = ctx.get("hidden", set())
    if hides - set(pieces):
        raise ValueError(f"{module_name} {kind}: it hides {', '.join(sorted(hides - set(pieces)))}, no pieces of {name}")
    return rig, list(zip(names, armour)), sorted(hides)


def export_piece(rig, obj, name, scratch):
    """One piece with the body's skeleton as .glb bytes: each point with up to eight bones, the largest (the exporter keeps
    four by default; the clothing's long skirts have more about the knees, and four moved them by centimetres; the engine
    takes eight, GM3 step 18)."""
    obj.name = obj.data.name = name
    bpy.context.view_layer.update()
    for o in bpy.context.scene.objects:
        o.select_set(o == obj or o == rig)
    path = os.path.join(scratch, "piece.glb")
    MM.export(path, export_skins=True, use_selection=True, export_influence_nb=8)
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


def unit(out, maker, module_name, category, types, body, wanted, sample=False):
    """A maker's garments of a category on a body: each garment's record and its pieces, each distinct piece once (with
    `sample` only the garments `wanted`)."""
    known = {}            # sha256 of the bytes -> the piece's model path
    files = {}            # model path -> bytes
    garments = []
    with tempfile.TemporaryDirectory() as scratch:
        for kind, (tier, rarity), (end, trim, hood) in itertools.product(types, enumerate(RARITIES), outfits.variants(category)):
            garment = f"garments/{maker}/{body}/{kind}/{rarity}{end}"
            if sample and not wanted(garment):
                continue
            started = time.time()
            WS.begin(MM, KEYS_OF[category], maker, SAMPLES)
            rig, pieces, hides = outfit(module_name, kind, tier, body, trim, hood)
            used, firsts = [], {}
            for name, obj in pieces:
                data = export_piece(rig, obj, name, scratch)
                digest = hashlib.sha256(data).hexdigest()
                if digest not in known:
                    base = piece_name(name)
                    firsts[base] = firsts.get(base, 0) + 1
                    first = f"{kind}-{rarity}{end}" + (f"-{firsts[base]}" if firsts[base] > 1 else "")
                    path = f"garments/{maker}/{body}/{PIECES[category]}/{base}/{first}"
                    known[digest] = path
                    files[path] = data
                used.append("models/" + known[digest])
            garments.append((garment, {"pieces": used} | ({"hides": hides} if hides else {})))
            print(f"garment {maker} {body} {kind} {rarity}{end}: {len(used)} pieces, {time.time() - started:.1f} s", flush=True)
    written = 0
    for path, data in files.items():
        if sample or wanted(path):
            target = os.path.join(out, path + ".glb")
            os.makedirs(os.path.dirname(target), exist_ok=True)
            with open(target, "wb") as f:
                f.write(data)
            written += 1
    for path, garment in garments:
        if wanted(path):
            target = os.path.join(out, path + ".json")
            os.makedirs(os.path.dirname(target), exist_ok=True)
            with open(target, "w", newline="\n") as f:
                json.dump(garment, f, indent=2)
                f.write("\n")
            written += 1
    return written


def main():
    importlib.import_module("arm13")    # the cloths and leathers among the forge's threads (the samples' wool and leather)
    argv = sys.argv[sys.argv.index("--") + 1:]
    if argv[0] == "--units":
        categories, bodies = outfits.table(argv[1])
        for category, makers, _ in categories:
            for maker, _ in makers:
                for body in bodies:
                    print(f"unit garments/{maker}/{body}/@{category}")
        return
    sample = argv[0] == "--sample"
    if sample:
        argv = argv[1:]
        if len(argv) < 3:
            raise SystemExit("garments: --sample needs the path prefixes of the garments to build")
    engine, out = argv[0], argv[1]
    asked = [tuple((arg.split("@", 1) + [None])[:2]) for arg in argv[2:]]          # (path prefix, its category or None)
    categories, bodies = outfits.table(engine)
    for _, category in asked:
        if category is not None and category not in MODULES:
            raise SystemExit(f"garments: no category {category} ({', '.join(MODULES)})")
    started = time.time()
    count = 0
    for category, makers, types in categories:
        prefixes = [p for p, c in asked if c in (None, category)]
        if asked and not prefixes:
            continue
        for maker, module_name in makers:
            for body in bodies:
                root = f"garments/{maker}/{body}/"
                if prefixes and not any(root.startswith(p) or p.startswith(root) for p in prefixes):
                    continue
                count += unit(out, maker, module_name, category, types, body,
                              lambda path: not prefixes or any(path.startswith(p) for p in prefixes) or any(root.startswith(p) for p in prefixes), sample)
    print(f"wrote {count} models and garments into {out} in {time.time() - started:.0f} s")


if __name__ == "__main__":
    main()
