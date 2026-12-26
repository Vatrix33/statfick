#!/usr/bin/env python3
# The garments' shared pieces (GM3 step 18, batch 2b; the user's Q276 of 2026-12-16; Docs/Game/Arms.md, "How it works", step
# 18): what build.py made, a folder of each maker's own pieces a unit, into the family's models and records, each shape
# on a body stored once whoever wears it. Plain Python (no Blender), run by Tools/Scripts/make-parts.sh:
#   share.py <engine folder> <units folder> <out folder>
# reads <units>/garments/<maker>/<body>/<type>/<rarity><variant>.json (the garments built, each its pieces' models in order
# and the body's pieces it hides) and the pieces' .glb files, and writes <out>/garments/ afresh:
#   <out>/garments/<maker>/<body>/<type>/<rarity><variant>.json   the garment, a forge.garment record: each piece's model and, where a
#                                                        slot of the model is another of the garment's, its slots; the
#                                                        body's pieces it takes the place of, which the figure leaves out
#                                                        while it is worn (hides: batch 2c, the manager's answer)
#   <out>/garments/<maker>/<body>/<pieces>/<piece>/<first use>.glb   a shape, at the path build.py gave it in the garment
#                                                        that uses it first (outfits.garments' order)
# Two pieces are one shape when their .glb files differ in nothing but what the game replaces (shape_of): the materials' names
# (the slots: the record names the garment's own) and their colours (the palette fills every slot), and the mesh's name.
# The points, normals, weights, faces, the faces' split into materials and the skeleton are the same bytes, so no
# garment's look changes. The first use owns the shape: a maker or a category added after never moves an earlier one's.
import hashlib
import json
import os
import shutil
import struct
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.dont_write_bytecode = True  # no __pycache__ in the repo
sys.path.insert(0, HERE)

import outfits  # noqa: E402

RECORD = {"forge.garment": 3, "forge.garment.piece": 1}
MODELS = "models/"


def shape_of(data):
    """A piece's shape (a digest of its .glb without its materials' names and colours and its mesh's name) and its slots, its
    materials' names in their order."""
    magic, version, _, length, kind = struct.unpack_from("<4sIII4s", data)
    if magic != b"glTF" or version != 2 or kind != b"JSON":
        raise ValueError("not a binary glTF 2 file")
    gltf = json.loads(data[20:20 + length])
    slots = [m["name"] for m in gltf["materials"]]
    if len(set(slots)) != len(slots):
        raise ValueError(f"two materials of one slot ({', '.join(slots)})")
    for material in gltf["materials"]:
        del material["name"]
        material.get("pbrMetallicRoughness", {}).pop("baseColorFactor", None)
    for mesh in gltf["meshes"]:
        mesh.pop("name", None)
    for node in gltf["nodes"]:
        if "mesh" in node:
            node.pop("name", None)
    digest = hashlib.sha256(json.dumps(gltf, sort_keys=True, separators=(",", ":")).encode())
    digest.update(data[20 + length:])
    return digest.digest(), slots


def share(garments, piece):
    """The garments with each shape once: `garments` [(path, [its pieces' paths])] in the family's order, `piece(path)` a
    piece's bytes. Returns ([(path, [(the model's path, {its slot: the garment's slot})])], the models' paths in order)."""
    shapes = {}           # (body, shape) -> (path, slots)
    known = {}            # a piece's path -> its model and slots
    models, out = [], []
    for path, pieces in garments:
        worn = []
        for name in pieces:
            if name not in known:
                shape, slots = shape_of(piece(name))
                key = (name.split("/")[2], shape)
                if key not in shapes:
                    shapes[key] = (name, slots)
                    models.append(name)
                model, own = shapes[key]
                known[name] = (model, {a: b for a, b in zip(own, slots) if a != b})
            worn.append(known[name])
        if len({model for model, _ in worn}) != len(worn):
            raise ValueError(f"{path}: one shape twice")
        out.append((path, worn))
    return out, models


def main(engine, units, out):
    hiding = {}           # a garment's path -> the body's pieces it hides

    def lists(path):
        with open(os.path.join(units, path + ".json")) as f:
            garment = json.load(f)
        if garment.get("hides"):
            hiding[path] = garment["hides"]
        return [name.removeprefix(MODELS) for name in garment["pieces"]]

    def glb(path):
        with open(os.path.join(units, path + ".glb"), "rb") as f:
            return f.read()
    built = [(path, lists(path)) for path in outfits.garments(engine) if os.path.exists(os.path.join(units, path + ".json"))]
    if not built:
        raise SystemExit(f"garments: none built in {units}")
    garments, models = share(built, glb)
    shutil.rmtree(os.path.join(out, "garments"), ignore_errors=True)
    for path in models:
        target = os.path.join(out, path + ".glb")
        os.makedirs(os.path.dirname(target), exist_ok=True)
        try:
            os.link(os.path.join(units, path + ".glb"), target)      # the same file, not its bytes again, where the disk can
        except OSError:
            shutil.copyfile(os.path.join(units, path + ".glb"), target)
    for path, worn in garments:
        target = os.path.join(out, path + ".json")
        os.makedirs(os.path.dirname(target), exist_ok=True)
        with open(target, "w", newline="\n") as f:
            json.dump({"$types": RECORD, "pieces": [{"model": MODELS + model} | ({"slots": slots} if slots else {}) for model, slots in worn]}
                      | ({"hides": hiding[path]} if path in hiding else {}), f, indent=2)
            f.write("\n")
    pieces = {name for _, names in built for name in names}
    print(f"shared {len(pieces)} pieces of {len(garments)} garments as {len(models)} models into {out}")
    if hiding:
        print(f"{len(hiding)} of them hide pieces of the body ({', '.join(sorted({name for names in hiding.values() for name in names}))})")


if __name__ == "__main__":
    if len(sys.argv) != 4:
        raise SystemExit("share.py <engine folder> <units folder> <out folder>")
    main(*sys.argv[1:])
