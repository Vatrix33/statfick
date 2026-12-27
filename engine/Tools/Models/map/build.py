# The map's models (GM4 step C7; Docs/Game/World.md, "How it works", C7): everything that stands on the world map, made by
# the approved builders of this folder on step 9's kit (../weapon-parts/itemkit.py): step C6's trees, places and landmarks
# (maptrees.py, mapplaces.py, maplandmarks.py) and step C7's small ones (maprelics.py, maprocks.py, mapground.py,
# mapbuildings.py) and the regions' towns (maptowns.py), exported as .glb with colour slots. Run inside Blender 5.2, headless, by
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
# - A slot's name is its colour, for every model there is: a look that colours "stone2" colours it on the castle and on a
#   rock alike. So a name is one builder's alone, or the one approved last would repaint the other (check_slots stops the
#   build and names both).
# - A settlement's planted trees and its lawn have slots of their own (GARDEN): a region's look colours a town's gardens
#   (approved on the castle and the town), never the wild woods of the same region, approved in the plain greens.
# - The edges are hard where the approved pictures had them hard: those pictures leaned the models before the builder's kit
#   turned an angle into a hard edge, so the angle is taken there and the points stay where they were (built). So are the
#   normals and the cut of a bent quad: drawn leaned, light and shadow part on a round wall where they did in the pictures.
# - What moves on the map (GM4-37) is a node of its own, turning about its own origin: MOVING.
# - What the approved pictures drew without ink lines (grass, a field, the light on a pool) has none: by its slot (PLAIN), a
#   whole model or a node of its own, "plain", with the custom property ink = 0 (Docs/Renderer-3D.md).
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
import maplandmarks as L  # noqa: E402  (adds its models and colours to mapplaces')
import maprelics as RELICS  # noqa: E402
import maprocks as ROCKS  # noqa: E402
import mapground as GROUND  # noqa: E402
import mapbuildings as HOUSES  # noqa: E402
import maptowns as TOWNS  # noqa: E402
import maptones as TONES  # noqa: E402
from maptrees import IM, K  # noqa: E402

LEVELS = ("near", "mid", "far")
# The approved pictures' camera (placesheet.py, treesheet.py): 50 degrees down, heights drawn at 0.85.
LEAN = Matrix.Diagonal((1.0, 1 / math.sin(math.radians(50.0)), 0.85 / math.cos(math.radians(50.0)), 1.0))
# The angle an edge is hard above, as its picture had it: a place's, a relic's, a rock's; a tree's is 50, a bush's 100 (maptrees.SHARP).
SHARP = 40.0
SHARP_HOUSES = 30.0  # a house's, the other small buildings' and a region's own town's
BUILDINGS = ("castle", "town", "church", "institute", "hearth", "ferry", "wagon")
# The slots a settlement's garden has instead of the woods'; a slot's own colour stays that of the one it stands for.
GARDEN = {"leaf1": "garden1", "leaf2": "garden2", "leaf3": "garden3", "green": "lawn"}
GARDENS = ("castle", "town", *TOWNS.SETTLEMENTS)
# A model's moving part: (its node's name, the slots its faces have, and no other's, the point it turns about).
MOVING = {**{town: ("sails", {"sail"}, (9.6, 4.35, 3.75)) for town in ("town", *TOWNS.MILLS)}, "windmill": ("sails", {"lattice", "millspar"}, (0.0, -1.55, 5.05))}
PLAIN = GROUND.PLAIN | HOUSES.PLAIN     # the slots without ink lines


def check_slots():
    """Each slot is one builder's, no slot drawn without ink is step C6's, and every tone of maptones.py is a slot of the small models."""
    small = {"maprelics.py": RELICS.COL, "maprocks.py": ROCKS.COL, "mapground.py": GROUND.COL, "mapbuildings.py": HOUSES.COL, "maptowns.py": TOWNS.COL}
    marks = {**L.COL, **L.GLOW}     # mapplaces' tables hold them too
    approved = {"maptrees.py": {**T.COL, **T.GLOW}, "mapplaces.py": {slot: c for slot, c in {**P.COL, **P.GLOW}.items() if slot not in marks}, "maplandmarks.py": marks}
    owner, wrong = {}, []
    for file, colours in {**approved, **small}.items():
        for slot, colour in colours.items():
            if slot in owner:
                wrong.append(f"slot {slot} is {owner[slot][0]}'s {owner[slot][1]} and {file}'s {colour}: its name is its colour for all models, so one builder says it: name the other anew, or leave it out if it is the same")
            owner.setdefault(slot, (file, colour))
            if slot in PLAIN and file in approved:
                wrong.append(f"slot {slot} is {file}'s and drawn without ink")
    tables = [*TONES.LOOKS.items(), *TONES.GROUNDS.items(), *TONES.SEASONS.items(), ("PAVEMENT", TONES.PAVEMENT), ("BLUE", TONES.BLUE)]
    wrong += [f"maptones.py, {name}: no small model has a slot {slot}" for name, tones in tables for slot in tones if not any(slot in c for c in small.values())]
    if wrong:
        raise ValueError("\n".join(wrong))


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
    for family, makers, sharp in (("relics", RELICS.RELICS, SHARP), ("rocks", ROCKS.ROCKS, SHARP), ("ground", GROUND.GROUND, SHARP),
                                  ("houses", HOUSES.HOUSES, SHARP_HOUSES), ("buildings", HOUSES.BUILDINGS, SHARP_HOUSES), ("towns", TOWNS.SETTLEMENTS, SHARP_HOUSES)):
        out += [(f"map/{family}/{name}", make, sharp) for name, make in makers.items()]
    return out


def split(im, slots):
    """The faces with one of the slots and the rest, as two meshes."""
    a, b = IM("part"), IM(im.name)
    a.v, b.v = [p.copy() for p in im.v], [p.copy() for p in im.v]
    for face, mat in zip(im.f, im.m):
        (a if mat in slots else b).face(face, mat)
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
    for name, colour in {**T.COL, **P.COL, **RELICS.COL, **ROCKS.COL, **GROUND.COL, **HOUSES.COL, **TOWNS.COL}.items():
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
    parts = []
    if name in MOVING:
        node, slots, origin = MOVING[name]
        part, im = split(im, slots)
        parts.append((node, part, origin))
    if not PLAIN.issuperset(im.m):
        part, im = split(im, PLAIN)
        if part.f:
            parts.append(("plain", part, (0, 0, 0)))
    whole = built(drop_loose(im), name, sharp)
    if PLAIN.issuperset(im.m):
        whole["ink"] = 0
    for node, part, origin in parts:
        child = built(drop_loose(part), node, sharp, origin)
        child.parent = whole
        if node == "plain":
            child["ink"] = 0
    for material in list(bpy.data.materials):
        if not material.users:
            bpy.data.materials.remove(material)
    return triangles


def main():
    argv = sys.argv[sys.argv.index("--") + 1:]
    out, prefixes = argv[0], argv[1:]
    check_slots()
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
