# The part models' export (GM3 step 18; Docs/Game/Arms.md, "How it works", step 18): a part step 9's builders made (the
# manager's forge.py Part, its pieces IM meshes) written as a .glb whose materials are role slots, the game's palette
# filling each from the part's own material and maker (Game/Statventure.Game/Figures/ItemPalettes.cs). Shared by the
# weapon-parts and caster-parts families' build.py.
#
# - Every material a builder asks for becomes the slot its name stands for (slot_of): `<key>/<role>` the role (step 9's
#   roles, ItemPalettes.Roles), a staff's stone's tones `stone.<tone>`, its pyrite flecks `stone.fleck`, an ink `ink`, the
#   script's cut `groove`, a faint glow `rune.faint`, the Vampiric rose's glow `rose.glow`, the Elven setting's living wood
#   `living-wood`. Each slot's own colour is the lit tone the builder gave it (the sample material's), unhatched (GM3-P16)
#   and double-sided (as step 9's cel materials and the anime family's slots, GM3-P49).
# - Roles step 9 resolves by the part's material at build time stay slots of their own, so the palette resolves them by
#   the game's material: `metal` and `metal.edge` (the material if a metal, else iron), `hold` (the material if a wood,
#   else the maker's wrap) and a blade's plain flats `body.plain` (SlotPart).
# - A part's pieces are joined into one mesh in the item's frame (Blender's object axes: the origin the grip, Y along the
#   weapon, Z its edge's way, X across the flat; step 9's TO_ITEM), its join points and nodes empties under it.
import os

import bpy
from mathutils import Matrix

import forge as F
import itemkit as K

TO_ITEM = Matrix(((0, 1, 0, 0), (0, 0, 1, 0), (1, 0, 0, 0), (0, 0, 0, 1)))     # builders' (x, y, z) -> the item's (y, z, x)
RARITIES = ["common", "uncommon", "rare", "epic", "legendary"]                 # the ladder's five steps (O3), step 9's tiers 0-4
ROLES = ["body", "body.plain", "edge", "deep", "inlay", "trim", "gem", "wrap", "steel", "steel.edge", "metal", "metal.edge", "hold", "rune",
         "accent", "bloom", "dark", "bone", "feather", "silk", "finery"]
CASTER_SLOTS = ["stone.table", "stone.a", "stone.b", "stone.c", "stone.dome", "stone.fleck", "ink", "groove", "rune.faint", "rose.glow",
                "living-wood"]
SLOTS = ROLES + CASTER_SLOTS

_Part = F.Part


class SlotPart(_Part):
    """step 9's Part, its roles resolved by material kept as slots of their own (`metal`, `metal.edge`, `hold`, a plain
    body's `body.plain`); every other role as step 9 makes it."""

    def m(self, role):
        if role in ("metal", "metal.edge", "hold") or (role == "body" and self.plain_body):
            slot = "body.plain" if role == "body" else role
            name = f"{self.key}/{slot}"
            if name not in K.MATERIALS:
                lit, shadow = K.TONES[_Part.m(self, role)]
                K.material(name, lit, shadow)
            return name
        return _Part.m(self, role)


def slot_of(name):
    """The slot a material's name (step 9's: `<part key>/<role>`, `stone/<stone>/<grade>/<tone>`, `stone/pyrite`,
    `ink/<ink>/<strength>`) stands for."""
    if name.startswith("stone/"):
        return "stone.fleck" if name == "stone/pyrite" else "stone." + name.split("/")[3]
    if name.startswith("ink/"):
        return "ink"
    role = name.split("/", 1)[1]
    slot = {"rune-faint": "rune.faint", "rose-glow": "rose.glow"}.get(role, role)
    if slot not in SLOTS:
        raise ValueError(f"the material {name} is no slot the palette knows ({slot})")
    return slot


def slot_material(name, lit, shadow):
    """itemkit's material maker for an export (K.MAKE): the slot's material, made once a scene."""
    slot = slot_of(name)
    material = bpy.data.materials.get(slot)
    if material is None:
        material = bpy.data.materials.new(slot)
        material.use_nodes = True
        principled = next(n for n in material.node_tree.nodes if n.bl_idname == "ShaderNodeBsdfPrincipled")
        principled.inputs["Base Color"].default_value = (*K.hexc(lit), 1)
        principled.inputs["Roughness"].default_value = 1.0
        principled.inputs["Metallic"].default_value = 0.0
        material["hatch"] = 0
        material.use_backface_culling = False
    return material


def begin(MM):
    """A new scene for one model: nothing in it, step 9's materials made as slots, its parts as SlotPart."""
    K.reset()
    MM.reset()
    K.MAKE = slot_material
    F.Part = SlotPart


def objects_of(parts, matrix=TO_ITEM):
    """The parts' pieces as objects: [(Part, its own matrix)] under `matrix`."""
    objects = []
    for part, own in parts:
        for im, sharp in part.pieces:
            if im.f:
                objects.append(im.build(sharp=sharp, matrix=matrix @ own))
    return objects


def joined(objects, name):
    """The objects as one mesh object (their transforms applied), named `name`."""
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    if len(objects) > 1:
        bpy.ops.object.join()
    obj = bpy.context.view_layer.objects.active
    obj.name = name
    obj.data.name = name
    return obj


def write(MM, path, skinned=False):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    MM.export(path, export_skins=True) if skinned else MM.export(path)
