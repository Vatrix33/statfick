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

# The worn families' own roles beside step 9's: `strap`, a light armour's belt, baldric and straps (the fittings' material
# unless it is a metal, else plain brown leather, STRAP), and `keel`, the shaded half of Abyss's keeled scales (a metal's
# body toward its shadow, another material's deep): step 13's light13.py and ablt13.py resolve both by the part's material.
WORN_ROLES = ["strap", "keel"]
ROLES = S.ROLES + WORN_ROLES
STRAP = ("#6a442c", "#3a2418")
# The roles whose colours are the maker's, whatever the part's material (step 9's Part.m).
MAKERS_ROLES = ["trim", "gem", "wrap", "rune", "accent", "bloom", "dark", "bone", "feather", "silk", "finery"]
DESIGN = re.compile(r"^[a-z]{2}\.[a-z][a-z-]*$")
# The armour remakes' own colours named by their module's pieces (step 13's oultr13 and vpltr13: olr., vpr.), as the
# maker's design colours under its code: by their own names but where the maker has that name for another colour (the
# Vampiric clothing's red cord and its heels, which have no highlight) or as a role (Outlaw's wrap); the Vampiric wrist
# lace is the clothing's lace, the same colours.
RENAMED = {"olr.vial-green": "ol.vial-green", "olr.vial-amber": "ol.vial-amber", "olr.cork": "ol.cork", "olr.bronze": "ol.bronze",
           "olr.wrap": "ol.leg-wrap", "vpr.cord": "vp.lacing-cord", "vpr.busk": "vp.busk", "vpr.lace": "vp.lace", "vpr.heel": "vp.heel-shine"}
_samples = {}


class WornPart(S.SlotPart):
    """step 9's SlotPart with the worn families' own roles kept as slots too (WORN_ROLES)."""

    def m(self, role):
        if role not in WORN_ROLES:
            return super().m(role)
        name = f"{self.key}/{role}"
        if name not in K.MATERIALS:
            metal = F.METALS.get(self.material_id)
            if role == "strap":
                tones = STRAP if metal else K.TONES[super().m("body")]
            elif metal:
                tones = (F._toward(metal["lit"], metal["shadow"], 0.55), F._scaled(metal["shadow"], 0.84))
            else:
                tones = K.TONES[super().m("deep")]
            K.material(name, *tones)
        return name


class Keys:
    """Which item part a step 13 Part's key stands for: `fixed` {key: part}, `tiered` {key without its rarity digit: part}
    (the shields' keys carry the step: face0 ... face4); `makers` {key: part}, a Part the item hasn't, standing for that one in
    the maker's own colours alone (MAKERS_ROLES: the same on every part)."""

    def __init__(self, fixed=None, tiered=None, makers=None):
        self.fixed, self.tiered, self.makers = dict(fixed or {}), dict(tiered or {}), dict(makers or {})

    def slot(self, key, role):
        """The slot of a Part's role: `<part>/<role>`, or `-/<role>`, no part's (the family's tests refuse it on a piece), for
        a material's own colour of a Part the item hasn't."""
        if key in self.makers:
            return f"{self.makers[key] if role in MAKERS_ROLES else '-'}/{role}"
        return f"{self.part_of(key)}/{role}"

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
        return KEYS.slot(key, role)
    if name in RENAMED:
        return RENAMED[name]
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
    part_class, F.Part = F.Part, WornPart
    out = {}
    try:
        for part, material in samples.items():
            if material not in F.METALS and material not in F.WOODS and material not in F.THREADS:
                raise ValueError(f"the sample material {material} is no material of the forge's tables")
            made = WornPart(f"sample-{part}", maker, material, 0)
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
            colour = tones[slot][0] if "/" in slot and not slot.startswith("-/") else lit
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
    `samples` {part: its first-rung material}), its Parts as WornPart."""
    global KEYS
    KEYS = keys
    tones = sample_tones(maker, samples)
    K.reset()
    MM.reset()
    K.MAKE = _slot_material(tones)
    F.Part = WornPart
