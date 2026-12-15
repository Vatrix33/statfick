# The worn families' slots (GM3 step 18; Docs/Game/Arms.md, "How it works", step 18): what an armour piece's or a
# shield's materials become in its .glb, the game's palette filling each (Game/Statventure.Game/Figures/ItemPalettes.cs:
# ItemPalettes.Worn, through ItemFigures.Armour and Shield). Shared by the garments and shields families' build.py; the export of slots and the
# Part with roles kept as slots are the weapon-parts family's (slots.py).
#
# - Every Part step 13 makes is keyed by one of the item's parts or stands for one (KEYS): its `<key>/<role>` material
#   becomes the slot `<part>/<role>` (the role one of step 9's, ItemPalettes.Roles), filled by the palette from that part's
#   own material and the item's maker at its rarity, as step 9's Part.m colours a role. Roles step 9 resolves by the
#   part's material when building (`metal`, `metal.edge`, `hold`) stay slots of their own (slots.SlotPart).
# - The makers' design colours, step 13's fixed materials named `<maker code>.<name>` (rt.tabard, dw.gold, hm.cape, ...),
#   stay slots of that name, filled from the maker of that code's tone of that name (the manager's ruling of 2026-12-14:
#   keyed by the code, so Dwarven's gold studs on every maker's shields stay Dwarven's gold).
# - A slot's own colour in the .glb (drawn where no palette fills it) is the same whatever the piece's rarity, so a piece
#   that repeats is the same bytes: a part slot's is its role's for the part's first-rung sample material (SAMPLES) by the
#   maker, a design colour's its own lit tone.
import re

import bpy

import forge as F
import itemkit as K
import slots as S

ROLES = S.ROLES
DESIGN = re.compile(r"^[a-z]{2}\.[a-z][a-z-]*$")
_samples = {}


class Keys:
    """Which item part a step 13 Part's key stands for: `fixed` {key: part}, `tiered` {key without its rarity digit: part}
    (the shields' keys carry the step: face0 ... face4)."""

    def __init__(self, fixed=None, tiered=None):
        self.fixed, self.tiered = dict(fixed or {}), dict(tiered or {})

    def part_of(self, key):
        if key in self.fixed:
            return self.fixed[key]
        m = re.fullmatch(r"([a-z]+)([0-4])", key)
        if m and m.group(1) in self.tiered:
            return self.tiered[m.group(1)]
        raise ValueError(f"the Part key {key} stands for no part of the item (wear_slots.Keys)")


KEYS = None       # the family's Keys, set by begin()


def slot_of(name):
    """The slot a step 13 material's name stands for: `<part>/<role>` or a design colour `<code>.<name>`."""
    if "/" in name:
        key, role = name.split("/", 1)
        if role not in ROLES:
            raise ValueError(f"the material {name} has no role the palette knows ({role})")
        return f"{KEYS.part_of(key)}/{role}"
    if DESIGN.match(name):
        return name
    raise ValueError(f"the material {name} is neither a part's role nor a maker's design colour")


def sample_tones(maker, samples):
    """Each part slot's own tones for the maker: {"<part>/<role>": (lit, shadow)} of each role step 9's Part gives the
    part's sample material at the first rung (a role the maker has no tone for left out). Resets the kit's materials."""
    cached = (maker, tuple(sorted(samples.items())))
    if cached in _samples:
        return _samples[cached]
    K.reset()
    make, K.MAKE = K.MAKE, (lambda name, lit, shadow: None)
    part_class, F.Part = F.Part, S.SlotPart
    out = {}
    try:
        for part, material in samples.items():
            if material not in F.METALS and material not in F.WOODS and material not in F.THREADS:
                raise ValueError(f"the sample material {material} is no material of the forge's tables")
            made = S.SlotPart(f"sample-{part}", maker, material, 0)
            for role in ROLES:
                try:
                    name = made.m(role)
                except KeyError:          # a role of the maker's style it hasn't (bone, feather ...)
                    continue
                out[f"{part}/{role}"] = K.TONES[name]
    finally:
        K.MAKE, F.Part = make, part_class
        K.reset()
    _samples[cached] = out
    return out


def _slot_material(tones):
    def make(name, lit, shadow):
        slot = slot_of(name)
        material = bpy.data.materials.get(slot)
        if material is None:
            colour = tones[slot][0] if "/" in slot else lit
            material = bpy.data.materials.new(slot)
            material.use_nodes = True
            principled = next(n for n in material.node_tree.nodes if n.bl_idname == "ShaderNodeBsdfPrincipled")
            principled.inputs["Base Color"].default_value = (*K.hexc(colour), 1)
            principled.inputs["Roughness"].default_value = 1.0
            principled.inputs["Metallic"].default_value = 0.0
            material["hatch"] = 0
            material.use_backface_culling = False
        return material
    return make


def begin(MM, keys, maker, samples):
    """A new scene for one model of `maker`'s: nothing in it, step 13's materials made as slots (`keys` the family's,
    `samples` {part: its first-rung material}), its Parts as SlotPart."""
    global KEYS
    KEYS = keys
    tones = sample_tones(maker, samples)
    K.reset()
    MM.reset()
    K.MAKE = _slot_material(tones)
    F.Part = S.SlotPart
