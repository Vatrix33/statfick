# The game's own arms and armour in the rooms (GM6 step C2, the castle city's Blacksmith): the weapon parts', the shields' and the garments'
# approved builders (Tools/Models/weapon-parts, shields, garments) are run and what they make is taken over, as goods.py does with the things
# family. So a longsword on the wall is the longsword the shop sells, and a suit on its stand or on a customer is the suit a hero wears.
import importlib
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

import goods
import people
from kit import kit2
from tones import add

HERE = os.path.dirname(os.path.abspath(__file__))
MODELS = os.path.normpath(os.path.join(HERE, ".."))
for folder in ("weapon-parts", "garments", "shields"):               # after our own: names of ours keep their meaning
    path = os.path.join(MODELS, folder)
    if path not in sys.path:
        sys.path.append(path)
sys.path.append(os.path.normpath(os.path.join(MODELS, "..", "BlenderReference")))
METAL = ("edge", "steel", "steel.edge", "trim", "gem", "metal", "metal.edge")
_made = {}


def _tone(name, K, kind="metal"):
    """An item material by its name as a tone of the things family's form: its two colours, its glow, whether it shines."""
    lit, shadow = K.TONES[name]
    role = name.split("/")[-1]
    tone = {"lit": lit, "shadow": shadow}
    if role in METAL or (role == "body" and kind == "metal"):
        tone["shine"] = ("#ffffff", 0.3, 0.75)
    if name in K.GLOW:
        tone["glow"] = K.GLOW[name]
    return tone


class _Thing:
    """What goods.Good takes: a name, its tones, its pieces, its scale."""

    def __init__(self, name, pieces, tones):
        self.name, self.pieces, self.tones, self.scale = name, pieces, tones, 1.0


def weapon(kind, tier=2, maker="roundtable"):
    """A weapon joined from its parts, its main hand's middle at the origin, its head up; a thing to `put` or `shape` (goods.Good)."""
    key = (kind, tier, maker)
    if key not in _made:
        W, K = importlib.import_module("weapons"), importlib.import_module("itemkit")
        pieces, tones = [], {}
        for part, own in W.weapon(kind, tier, (maker,) * 3 if isinstance(maker, str) else maker, key=f"room-{kind}-{tier}-{maker}"):
            for im, sharp in part.pieces:
                if im.f:
                    pieces.append((im.moved(own), sharp, False, False))
                    tones.update({m: _tone(m, K, part.kind) for m in dict.fromkeys(im.m)})
        _made[key] = goods.Good(_Thing(kind, pieces, tones))
    return _made[key]


def shield(kind, tier=2, maker="roundtable"):
    """A shield: its forearm's way along y, its face toward z, its top toward +x (the shields family's frame)."""
    key = ("shield", kind, tier, maker)
    if key not in _made:
        importlib.import_module("arm13")
        sh, K = importlib.import_module("sh13"), importlib.import_module("itemkit")
        pieces, tones = [], {}
        for im in sh.SHIELDS[kind](tier, maker=maker):
            if im.f:
                pieces.append((im, 34.0, False, False))
                tones.update({m: _tone(m, K) for m in dict.fromkeys(im.m)})
        _made[key] = goods.Good(_Thing(kind, pieces, tones))
    return _made[key]


# A shield upright, its face toward the viewer (-y): its top (+x) up, its face (+z) toward -y.
SHIELD_UP = Matrix(((0, 1, 0, 0), (0, 0, -1, 0), (1, 0, 0, 0), (0, 0, 0, 1))) @ Matrix.Rotation(0.0, 4, "Z")

MODULES = {"roundtable": "rt13", "dwarven": "dw13", "church-of-talos": "ct13", "abyss": "ab13", "hearthforge": "hf13", "hellmade": "hm13"}


def armour(maker="roundtable", kind="full-plate", tier=2, body="human-male-average"):
    """A suit of armour as pieces for a person of that body: (its name, points as built, faces, their materials' names, the points' bones)."""
    key = ("armour", maker, kind, tier, body)
    if key not in _made:
        before = set(bpy.data.objects)
        spec = importlib.util.spec_from_file_location("garments_build", os.path.join(MODELS, "garments", "build.py"))
        build = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(build)
        rig, pieces = build.outfit(MODULES[maker], kind, tier, body)
        K = importlib.import_module("itemkit")
        out = []
        for name, obj in pieces:
            bm = bmesh.new()
            bm.from_mesh(obj.data)
            groups = {g.index: g.name for g in obj.vertex_groups}
            split = [e for e in bm.edges if len(e.link_faces) == 2 and e.calc_face_angle(0.0) > 0.60]
            if split:
                bmesh.ops.split_edges(bm, edges=split)
            bm.verts.index_update()
            layer = bm.verts.layers.deform.active
            points = [obj.matrix_world @ v.co for v in bm.verts]
            bones = [{groups[i]: w for i, w in v[layer].items() if w > 1e-4} for v in bm.verts]
            slots = [m.name for m in obj.data.materials]
            named = {m: n for n, m in ((n, mat.name) for n, mat in K.MATERIALS.items() if mat)}
            faces = [tuple(v.index for v in f.verts) for f in bm.faces]
            mats = [named.get(slots[f.material_index], slots[f.material_index]) for f in bm.faces]
            bm.free()
            out.append((name, points, faces, mats, bones))
        for obj in [o for o in bpy.data.objects if o not in before]:
            bpy.data.objects.remove(obj, do_unlink=True)
        tones = {m: _tone(m, K) for piece in out for m in dict.fromkeys(piece[3])}
        _made[key] = (out, tones)
    return _made[key]


def wear(person, suit, without=()):
    """Puts a suit on a person of its body: all its pieces but those whose names hold one of `without` (a helm)."""
    pieces, tones = suit
    numbers = {}
    for name, tone in tones.items():
        more = {"gloss": 0.7} if tone.get("shine") else {}
        if tone.get("glow"):
            more["glow"] = min(0.85, tone["glow"][1])
        numbers[name] = add(f"arms-{name}-{tone['lit']}", tone["lit"], tone["shadow"], figure=1.0, **more)
    for name, points, faces, mats, bones in pieces:
        if any(part in name for part in without):
            continue
        mb = kit2.MB(name)
        slots = sorted(set(mats))
        mb.v, mb.f, mb.m, mb.w = list(points), list(faces), [slots.index(m) for m in mats], list(bones)
        mb.built = True                                               # its points are the figure's as it stands, not as modelled
        person.add(mb, [numbers[m] for m in slots], None)
    return [p[0] for p in pieces]


def suit_on_stand(room, matrix, suit, pose, name="suit", size=1.0, body=("man", "average")):
    """An empty suit upright on its stand, its gauntlets as `pose` has them."""
    p = people.Person(*body, ("#ffffff", "#cccccc", "#dddddd"), "tailor", size)
    p.pieces.clear()
    wear(p, suit)
    return p, p.put(room, pose, matrix, name)


def lay(good, matrix):
    """A weapon or a shield as a Shape at a matrix (size 1: the game's metres)."""
    return good.shape(matrix)


def upright(x, y, z, turn=0.0, tip=0.0, roll=0.0, size=1.0):
    """A matrix as kit.place's, with size: here so that a wall's rows read alike."""
    from kit import place
    return place(x, y, z, turn, tip, roll, size)


__all__ = ["weapon", "shield", "armour", "wear", "suit_on_stand", "lay", "SHIELD_UP", "Vector"]
