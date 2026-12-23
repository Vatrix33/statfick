# The map's models (GM4 step C7; Docs/Game/World.md, "How it works", C7): everything that stands on the world map, made by
# the manager's approved step C6 builders (this folder: maptrees.py, mapplaces.py, maplandmarks.py, on step 9's kit
# ../weapon-parts/itemkit.py), exported as .glb with colour slots. Run inside Blender 5.2, headless, by
# Tools/Scripts/make-map-models.sh:
#   blender -b --factory-startup -t 8 --python build.py -- <out folder> [path prefix ...]
# writes <out folder>/<path>.glb for each model of the table (those whose path starts with a prefix given) and prints its
# triangles:
#   map/<family>/<name>-<level>          level near, mid or far: a model a level
#
# - A model is as its builder makes it: in the old map's local unit (1.4 C), upright, its foot at the origin, its front to
#   the south (Blender's -Y, the game's +Z). Nothing is leaned here: that is the map's camera's (GM4-32).
# - Its materials are its slots: the names the builders ask for (leaf1, roof1, stone ...). What a slot looks like in a
#   region and a season is the game's data (the records at world/looks); a slot's own colour is the builder's lit tone.
# - A settlement's planted trees and its lawn have slots of their own (GARDEN): a region's look colours a town's gardens
#   (approved on the castle and the town), never the wild woods of the same region, approved in the plain greens.
# - The edges are hard where the approved pictures had them hard: those pictures leaned the models before the builder's kit
#   turned an angle into a hard edge, so the angle is taken there and the points stay where they were (built). So are the
#   normals and the cut of a bent quad: drawn leaned, light and shadow part on a round wall where they did in the pictures.
# - What moves on the map (GM4-37) is a node of its own, turning about its own origin: MOVING.
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.dont_write_bytecode = True  # no __pycache__ in the repo
sys.path.insert(0, HERE)
sys.path.insert(0, os.path.normpath(os.path.join(HERE, "..", "..", "BlenderReference")))

import bpy  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

import make_models as MM  # noqa: E402
import maptrees as T  # noqa: E402
import mapplaces as P  # noqa: E402
import maplandmarks as L  # noqa: E402,F401  (adds its models and colours to mapplaces')
from maptrees import IM, K  # noqa: E402

LEVELS = ("near", "mid", "far")
# The approved pictures' camera (placesheet.py, treesheet.py): 50 degrees down, heights drawn at 0.85.
LEAN = Matrix.Diagonal((1.0, 1 / math.sin(math.radians(50.0)), 0.85 / math.cos(math.radians(50.0)), 1.0))
SHARP = 40.0        # the angle a place's edges are hard above; a tree's 50, a bush's 100 (maptrees.SHARP)
BUILDINGS = ("castle", "town", "church", "institute", "hearth", "ferry", "wagon")
# The slots a settlement's garden has instead of the woods'; a slot's own colour stays that of the one it stands for.
GARDEN = {"leaf1": "garden1", "leaf2": "garden2", "leaf3": "garden3", "green": "lawn"}
GARDENS = ("castle", "town")
# A model's moving part: (its node's name, the slot its faces have, and no other's, the point it turns about).
MOVING = {"town": ("sails", "sail", (9.6, 4.35, 3.75))}


def slot_material(name, lit, shadow):
    """itemkit's material maker for an export (K.MAKE): the slot's material, flat, unhatched and double-sided."""
    material = bpy.data.materials.new(name)
    principled = next(n for n in material.node_tree.nodes if n.bl_idname == "ShaderNodeBsdfPrincipled")
    principled.inputs["Base Color"].default_value = (*K.hexc(lit), 1)
    principled.inputs["Roughness"].default_value = 1.0
    principled.inputs["Metallic"].default_value = 0.0
    material["hatch"] = 0
    material.use_backface_culling = False
    return material


def table():
    """The models: [(path without its level, build(level) -> IM, the angle its edges are hard above)]."""
    out = []
    for kind in T.KINDS:
        out += [(f"map/trees/{kind}-{v + 1}", lambda level, k=kind, v=v: T.tree(k, v, level), T.SHARP.get(kind, 50.0)) for v in range(3)]
    out += [(f"map/trees/crown-{kind}", lambda level, k=kind: T.tree("crown-" + k, 0, level), 50.0) for kind in T.CROWNS]
    for name in P.PLACES:
        family = "buildings" if name in BUILDINGS else "landmarks"
        out.append((f"map/{family}/{name}", lambda level, n=name: P.place(n, level), SHARP))
    return out


def split(im, slot):
    """The faces with the slot and the rest, as two meshes."""
    a, b = IM(slot), IM(im.name)
    a.v, b.v = [p.copy() for p in im.v], [p.copy() for p in im.v]
    for face, mat in zip(im.f, im.m):
        (a if mat == slot else b).face(face, mat)
    return a, b


def drop_loose(im):
    used = sorted({i for face in im.f for i in face})
    at = {old: new for new, old in enumerate(used)}
    im.v, im.f = [im.v[i] for i in used], [tuple(at[i] for i in face) for face in im.f]
    return im


def built(im, name, sharp, origin=(0, 0, 0)):
    """The mesh as an object, as the pictures' leaned one was drawn: its bent quads cut where that one's were, its normals
    (hard and smooth) those that the map's lean turns into that one's, its points as the builder's from the origin given."""
    leaned = im.moved(LEAN).build(sharp=sharp)
    source = leaned.data
    upright = Matrix.Translation(-Vector(origin)) @ LEAN.inverted()
    back = LEAN.to_3x3().transposed()
    triangles = list(source.loop_triangles)
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata([upright @ v.co for v in source.vertices], [], [tuple(t.vertices) for t in triangles])
    for material in source.materials:
        mesh.materials.append(material)
    mesh.polygons.foreach_set("material_index", [t.material_index for t in triangles])
    normals = [(back @ source.corner_normals[loop].vector).normalized() for t in triangles for loop in t.loops]
    own = mesh.attributes.new("custom_normal", "FLOAT_VECTOR", "CORNER")
    own.data.foreach_set("vector", [x for n in normals for x in n])
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    bpy.data.objects.remove(leaned)
    bpy.data.meshes.remove(source)
    obj.location = origin
    return obj


def model(path, make, level, sharp):
    K.reset()
    MM.reset()
    K.MAKE = slot_material
    for name, colour in {**T.COL, **P.COL}.items():
        K.material(name, *colour)
    for name, (lit, shadow, glow) in {**T.GLOW, **P.GLOW}.items():
        K.material(name, lit, shadow, glow=glow)
    for slot, garden in GARDEN.items():
        K.material(garden, *{**T.COL, **P.COL}[slot])
    name = os.path.basename(path)
    im = make(level)
    if name in GARDENS:
        im.m = [GARDEN.get(slot, slot) for slot in im.m]
    triangles = T.triangles(im)
    if name in MOVING:
        node, slot, origin = MOVING[name]
        part, im = split(im, slot)
        whole = built(drop_loose(im), name, sharp)
        built(drop_loose(part), node, sharp, origin).parent = whole
    else:
        built(drop_loose(im), name, sharp)
    for material in list(bpy.data.materials):
        if not material.users:
            bpy.data.materials.remove(material)
    return triangles


def main():
    argv = sys.argv[sys.argv.index("--") + 1:]
    out, prefixes = argv[0], argv[1:]
    for path, make, sharp in table():
        for level in LEVELS:
            name = f"{path}-{level}"
            if prefixes and not any(name.startswith(p) for p in prefixes):
                continue
            triangles = model(path, make, level, sharp)
            file = os.path.join(out, name + ".glb")
            os.makedirs(os.path.dirname(file), exist_ok=True)
            MM.export(file)
            print("model", name, triangles)


if __name__ == "__main__":
    main()
