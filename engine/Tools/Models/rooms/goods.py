# What the shops sell, in their rooms (GM6 step C2): the things family's own models (Tools/Models/things: flasks, ingredients, traps,
# Camping Supplies, the cauldron, the horse carriage), put on the rooms' shelves as they are, so that a bottle on the wall and the bottle
# in its row are the same one. Their scripts are run, not their packs: nothing is built twice.
#
# Glass there is a shell of which only the far side is drawn. A picture has one eye, so here the near side is simply left out.
import importlib
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

import stage
from kit import Shape
from tones import add

HERE = os.path.dirname(os.path.abspath(__file__))
THINGS = os.environ.get("ROOM_THINGS") or os.path.normpath(os.path.join(HERE, "..", "things"))
_modules, _made = {}, {}


def module(name):
    """A script of the things family. Both families have a `kit`: each keeps its own."""
    if name not in _modules:
        ours = {n: sys.modules.pop(n) for n in ("kit",) if n in sys.modules}
        theirs = {n: m for n, m in _modules.items()}
        sys.modules.update({("kit" if n == "things-kit" else n): m for n, m in theirs.items()})
        sys.path.insert(0, THINGS)
        try:
            _modules[name] = importlib.import_module(name)
            _modules["things-kit"] = sys.modules["kit"]
        finally:
            sys.path.remove(THINGS)
            sys.modules.pop("kit", None)
            sys.modules.update(ours)
    return _modules[name]


class Good:
    """A thing of that family taken over: its pieces as points and faces with the rooms' materials, its box."""

    def __init__(self, thing, glow=1.0):
        self.name, self.pieces, self.mats = thing.name, [], {}
        for slot, tone in thing.tones.items():
            shine = tone.get("shine")
            more = {"gloss": 0.9 * shine[2]} if shine else {}
            if tone.get("glow"):
                more["glow"] = min(0.85, tone["glow"][1] * glow)
            if tone.get("glow") and tone["glow"][1] >= 0.7 and tone["lit"] == tone["shadow"]:
                more["glow"] = 1.0
            key = f"{slot}/{tone['lit']}/{tone['shadow']}/{more.get('gloss', 0):.2f}/{more.get('glow', 0):.2f}"
            self.mats[slot] = add(key, tone["lit"], tone["shadow"], **more)
        for im, sharp, inside, plain in thing.pieces:
            if not im.f:
                continue
            names = list(dict.fromkeys(im.m))
            bm = bmesh.new()
            points = [bm.verts.new(p * thing.scale) for p in im.v]
            for f, m in zip(im.f, im.m):
                if len(set(f)) > 2:
                    try:
                        bm.faces.new([points[i] for i in dict.fromkeys(f)]).material_index = names.index(m)
                    except ValueError:
                        pass                                              # the same face twice
            bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
            bmesh.ops.dissolve_degenerate(bm, dist=1e-7, edges=bm.edges)
            if not getattr(im, "faced", False):
                bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
            if sharp < 180:
                split = [e for e in bm.edges if len(e.link_faces) == 2 and e.calc_face_angle(0.0) > sharp * 0.01745]
                if split:
                    bmesh.ops.split_edges(bm, edges=split)
            bm.verts.index_update()
            self.pieces.append(([v.co.copy() for v in bm.verts], [tuple(v.index for v in f.verts) for f in bm.faces],
                [self.mats[names[f.material_index]] for f in bm.faces], inside, plain))
            bm.free()
        box = [p for piece in self.pieces for p in piece[0]]
        self.low = Vector([min(p[i] for p in box) for i in range(3)])
        self.high = Vector([max(p[i] for p in box) for i in range(3)])

    def shape(self, matrix=None, lines=True):
        """The thing standing at the matrix, as a Shape whose points are already the room's. `lines` False: ink only round it."""
        matrix = matrix or Matrix.Identity(4)
        eye = Vector((0, 0, stage.EYE))
        s = Shape(self.name)
        for points, faces, mats, inside, plain in self.pieces:
            s.part(0.0, smooth=True, line=lines and not plain)
            placed = [matrix @ p for p in points]
            first = len(s.v)
            s.v.extend(tuple(p) for p in placed)
            for f, m in zip(faces, mats):
                if inside:
                    a, b, c = placed[f[0]], placed[f[1]], placed[f[2]]
                    if (b - a).cross(c - a).dot(eye - a) > 0:
                        continue
                s.face([i + first for i in f], m)
        return s


def good(family, name, glow=1.0, make=None):
    """A thing by its family's script and its name, taken over once."""
    key = (family, name, glow)
    if key not in _made:
        theirs = module(family)
        making = make or (lambda script: script.make(name) if hasattr(script, "make") else script.MAKERS[name]())
        _made[key] = Good(making(theirs), glow)
    return _made[key]


def stand(thing, x, y, z, size, turn=0.0, tip=0.0, by="high"):
    """The matrix that stands a thing on (x, y, z), so that it is `size` metres high (`by` "high") or wide ("wide")."""
    far = thing.high - thing.low
    k = size / (far.z if by == "high" else far.x)
    middle = (thing.high + thing.low) / 2
    return (Matrix.Translation((x, y, z)) @ Matrix.Rotation(turn * 0.0174533, 4, "Z") @ Matrix.Rotation(tip * 0.0174533, 4, "X")
            @ Matrix.Scale(k, 4) @ Matrix.Translation((-middle.x, -middle.y, -thing.low.z)))


def put(room, thing, x, y, z, size, turn=0.0, tip=0.0, by="high", lines=True):
    """A thing on a shelf or a table: `size` high (or wide), its foot at (x, y, z)."""
    s = thing.shape(stand(thing, x, y, z, size, turn, tip, by), lines)
    room.put(s)
    return s


def free():
    """The scene without what the things' scripts left in it."""
    for block in [m for m in bpy.data.materials if m.name.startswith("item-")]:
        bpy.data.materials.remove(block)
