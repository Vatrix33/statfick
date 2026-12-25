# Ingredients that grow (GM6 step C5): each whole, as it was picked, in the shape its text gives it.
import math
import random

from mathutils import Matrix, Vector

import growths as G
import kit as W
from flesh import Flesh
from growths import bent, blade, leaf, rib
from kit import Thing, lerp, shade

K = W.K
SCALE = 0.05


def cane(im, matrix, long, r, nodes, turn=0.0):
    """A hollow stalk cut at both ends, thicker at its nodes."""
    profile = [(0.0, 0.30), (r * 0.70, 0.30), (r * 0.70, 0.02), (r, 0.0)]
    mats = ["inside", "inside", "cut"]
    for z in nodes:
        profile += [(r * 0.97, z - 0.07), (r * 1.20, z - 0.02), (r * 1.20, z + 0.03), (r, z + 0.08)]
        mats += ["cane", "node", "node", "node"]
    profile += [(r * 0.95, long), (r * 0.6, long + 0.02), (r * 0.6, long - 0.2), (0.0, long - 0.2)]
    mats += ["cane", "cut", "inside", "inside"]
    K.lathe(im, profile, seg=16, mat="cane", axis_matrix=matrix, mats=mats)


def riverreed():
    t = Thing("riverreed", SCALE)
    tone = t.tones.tone
    tone("cane", "#b9c95c", "#6d8a4c")
    tone("node", "#8ea04a", "#566e44")
    tone("cut", "#f3eebf", "#b9b48a")
    tone("inside", "#4f5a34", "#343c30")
    tone("leaf", "#6fae58", "#3b7652")
    tone("tie", "#d9b36a", "#9a7250")
    t.tones.flat("vein", "#cfe59a")
    canes, leaves, ties, marks = t.piece(sharp=40), t.piece(sharp=70), t.piece(), t.marks()
    # Three hollow lengths tied together, their open ends toward the viewer.
    along = Vector((0.80, 0.62, 0.42)).normalized()
    base = Matrix.Translation((-1.36, -0.62, 0.46)) @ along.to_track_quat("Z", "Y").to_matrix().to_4x4()
    for x, y, z, long, r, nodes in ((0.0, 0.0, 0.0, 2.7, 0.25, (0.95, 2.05)), (0.42, 0.20, 0.28, 2.95, 0.23, (0.75, 1.9)), (0.44, -0.24, -0.10, 2.3, 0.21, (1.15, 1.95))):
        cane(canes, base @ Matrix.Translation((x, y, z)), long, r, nodes)
    middle = base @ Vector((0.27, 0.0, 1.42))
    quat = along.to_track_quat("Z", "Y").to_matrix()
    for q in (-0.07, 0.07):
        W.hoop(ties, [middle + quat @ Vector((0.56 * math.cos(2 * math.pi * k / 24), 0.50 * math.sin(2 * math.pi * k / 24), q)) for k in range(24)], 0.055, "tie", up=along)
    m = blade(leaves, base @ Vector((0.42, 0.2, 2.1)), (0.30, -0.2, 1), (-1, -0.6, 0.3), 1.25, 0.13, "leaf", droop=-0.9, steps=8, full=0.3)
    rib(marks, m, "vein", 0.016)
    m = blade(leaves, base @ Vector((0.1, 0.0, 0.95)), (-0.45, -0.3, 0.9), (0.6, -0.8, 0.5), 0.95, 0.12, "leaf", droop=0.9, steps=8, full=0.3)
    rib(marks, m, "vein", 0.016)
    return t


def grubroot():
    t = Thing("grubroot", SCALE)
    tone = t.tones.tone
    tone("root", "#d8a47c", "#95606a")
    tone("cut", "#ffe9a8", "#d2ab7c")
    t.tones.flat("ring", "#a8705c")
    tone("shoot", "#a5c86a", "#5c8c5c")
    skin, cut, shoots, marks = t.piece(), t.piece(sharp=50), t.piece(sharp=70), t.marks()
    f = Flesh(melt=0.13)
    bones = [((-0.95, 0, 0.62), 0.38, (-0.10, 0, 0.72), 0.42), ((-0.10, 0, 0.72), 0.42, (0.80, 0, 0.60), 0.33), ((-0.78, 0, 0.70), 0.30, (-1.12, -0.05, 1.28), 0.24),
             ((-0.05, 0.0, 0.85), 0.32, (0.16, -0.06, 1.46), 0.24), ((0.80, 0, 0.60), 0.30, (1.24, -0.04, 0.98), 0.23), ((0.35, -0.10, 0.55), 0.28, (0.52, -0.22, 0.10), 0.22),
             ((-0.55, -0.10, 0.50), 0.26, (-0.72, -0.20, 0.08), 0.20)]
    for a, ra, b, rb in bones:
        f.bone(a, ra, b, rb)
    f.skin(skin, "root", cell=0.108)
    # The rings round its fingers, and the end where it was broken off, pale and wet.
    for (ax, ay, az), ra, (bx, by, bz), rb in bones[2:]:
        d = Vector((bx - ax, 0, bz - az)).normalized()
        o = Vector((d.z, 0, -d.x))
        for u in (0.55, 0.82):
            p = Vector((lerp(ax, bx, u), 0, lerp(az, bz, u)))
            r = lerp(ra, rb, u)
            line = [f.onto(p + o * (r * q) + d * (-0.05 * (1 - q * q)) + Vector((0, -1.2, 0)), 0.010, toward=(0, 1, 0)) for q in (-0.8, -0.4, 0.0, 0.4, 0.8)]
            a = marks.add([p + d * 0.018 * (1 - (i - 2) ** 2 / 5) for i, p in enumerate(line)])
            b = marks.add([p - d * 0.018 * (1 - (i - 2) ** 2 / 5) for i, p in enumerate(line)])
            for i in range(4):
                marks.face((b[i], b[i + 1], a[i + 1], a[i]), "ring")
    for x, z, r in ((-0.30, 0.86, 0.06), (0.30, 0.62, 0.05), (-0.62, 0.52, 0.05), (0.02, 0.42, 0.04)):
        W.lay(marks, type("Skin", (), {"front": staticmethod(lambda x, z, lift=0: f.onto((x, -1.2, z), lift, toward=(0, 1, 0)))}), [W.disc(x, z, r, 10, squash=0.6)], "ring", 0.012, fine=1)
    marks.faced = True
    m = Matrix.Translation((-1.24, -0.06, 0.58)) @ Vector((-1, -0.75, -0.1)).to_track_quat("Z", "Y").to_matrix().to_4x4()
    K.lathe(cut, [(0.31, -0.12), (0.33, 0.02), (0.27, 0.05), (0.0, 0.05)], seg=20, mat="cut", axis_matrix=m, mats=["root", "root", "cut"])
    for p, d, long in (((0.17, -0.06, 1.62), (0.15, -0.2, 1), 0.40), ((-1.16, -0.05, 1.46), (-0.3, -0.2, 1), 0.30)):
        for s in (-1, 1):
            blade(shoots, p, (d[0] + s * 0.5, d[1], d[2]), (0, -1, 0.4), long, 0.10, "shoot", droop=0.3, steps=5)
    return t


def oakbark():
    t = Thing("oakbark", SCALE)
    tone = t.tones.tone
    tone("bark", "#a3785a", "#654550")
    tone("bark.dark", "#5f4344", "#40303c")
    tone("wood", "#ecc58e", "#b0826c")
    tone("leaf", "#c98f3e", "#8a5640")
    t.tones.flat("vein", "#f0c878")
    slab, leaves, marks = t.piece(sharp=38), t.piece(sharp=70), t.marks()
    # A curled slab off an old trunk: deep ridges along it, its pale inner side at the ends, torn.
    columns, rows = 27, 13
    grooves = [0.0 if k % 4 == 1 else 1.0 for k in range(columns + 1)]
    lean = Matrix.Translation((0.0, 0.0, 0.42)) @ Matrix.Rotation(math.radians(-15), 4, "Y") @ Matrix.Rotation(math.radians(30), 4, "Z")

    def at(i, k, inner):
        u, v = i / rows, k / columns
        end = 0.13 * math.sin(k * 1.9) + 0.10 * math.sin(k * 0.8 + 1)
        x = lerp(-1.34 - end, 1.34 + 0.12 * math.sin(k * 2.7 + 2) + 0.08 * math.sin(k * 1.1), u)
        shift = 2.2 * math.sin(u * 5 + 0.6) / columns
        a = math.radians(lerp(-104, 74, v)) + (shift if 0 < k < columns else 0)
        r = 0.66 if inner else 0.80 + 0.12 * grooves[k] + 0.03 * math.sin(i * 2.1 + k)
        return lean @ Vector((x, math.sin(a) * r * 0.95, math.cos(a) * r - 0.1))
    outer = [slab.add([at(i, k, False) for k in range(columns + 1)]) for i in range(rows + 1)]
    inner = [slab.add([at(i, k, True) for k in range(columns + 1)]) for i in range(rows + 1)]
    for i in range(rows):
        for k in range(columns):
            slab.face((outer[i][k], outer[i][k + 1], outer[i + 1][k + 1], outer[i + 1][k]), "bark" if grooves[k] and grooves[k + 1] else "bark.dark")
            slab.face((inner[i][k + 1], inner[i][k], inner[i + 1][k], inner[i + 1][k + 1]), "wood")
        for k in (0, columns):
            slab.face((outer[i][k], outer[i + 1][k], inner[i + 1][k], inner[i][k]), "wood")
    for i in (0, rows):
        for k in range(columns):
            slab.face((outer[i][k], outer[i][k + 1], inner[i][k + 1], inner[i][k]), "wood")
    # An oak's leaf beside it says which tree.
    m = blade(leaves, (0.30, -1.15, 0.02), (1.0, -0.10, 0.55), (0, -1, 0.35), 1.45, 0.46, "leaf", droop=0.35, steps=28, full=0.60, power=0.7,
            ragged=lambda u: 0.66 + 0.34 * math.cos(2 * math.pi * (u * 4.2 - 0.62)))
    rib(marks, m, "vein", 0.026)
    return t


def mire_bulb():
    t = Thing("mire-bulb", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("bulb", "#a77bb4", "#5f4a86")
    tone("bulb.low", "#d9c9a4", "#93808a")
    tone("neck", "#8fae5a", "#4f7450")
    tone("root", "#cdb48c", "#86706c")
    tone("sap", "#d6ea4a", "#8fb23a", glow=("#b8e030", 0.25))
    flat("line", "#7a5794")
    flat("glint", "#f3e6ff", airy=True)
    bulb, shoots, roots, sap, marks = t.piece(), t.piece(sharp=70), t.piece(), t.piece(), t.marks()
    profile = [(0.0, 0.10), (0.30, 0.12), (0.72, 0.26), (0.98, 0.55), (1.02, 0.82), (0.84, 1.14), (0.50, 1.38), (0.30, 1.56), (0.24, 1.72)]
    body = W.Revolved(profile, per=4)
    curve = W.thinned(body.curve, 0.012)
    seg = 30
    rings = []
    for r, z in curve:
        rings.append([Vector((math.cos(a) * r * (1 + 0.035 * math.cos(6 * a)), math.sin(a) * r * 0.92 * (1 + 0.035 * math.cos(6 * a)), z)) for a in (2 * math.pi * k / seg for k in range(seg))])
    made = [bulb.add(r) for r in rings]
    for (a, za), (b, zb) in zip(zip(made, curve), zip(made[1:], curve[1:])):
        z = (za[1] + zb[1]) / 2
        bulb.bridge(a, b, "bulb.low" if z < 0.46 else "bulb" if z < 1.44 else "neck")
    bulb.cap(list(reversed(made[0])), "bulb.low")
    bulb.cap(made[-1], "neck")
    for x in (-0.62, -0.22, 0.24, 0.64):
        line = [body.front(x * body.half(z) / 1.02, z, 0.02) for z in (0.58, 0.8, 1.0, 1.2, 1.36)]
        a, b = (marks.add([p + Vector((s * 0.022 * math.sin(math.pi * (i + 0.4) / 4.8), 0, 0)) for i, p in enumerate(line)]) for s in (-1, 1))
        for i in range(4):
            marks.face((a[i], b[i], b[i + 1], a[i + 1]), "line")
    marks.faced = True
    W.lay(marks, body, [W.stroke([(-0.72, 0.78), (-0.66, 0.98), (-0.52, 1.14)], 0.055)], "glint", 0.03)
    for along, long, wide in (((-0.55, -0.1, 1), 0.86, 0.20), ((0.62, -0.05, 1), 0.98, 0.20), ((0.05, 0.1, 1), 1.02, 0.19)):
        blade(shoots, (along[0] * 0.2, 0, 1.62), along, (-along[0], -1, 0.5), long, wide, "neck", droop=0.35, steps=8, full=0.35, fold=0.5)
    rnd = random.Random(5)
    for k in range(9):
        a = math.pi * (1.05 + 0.9 * k / 8)
        x, y = math.cos(a), math.sin(a)
        out = 0.95 + 0.35 * rnd.random()
        K.tube(roots, [(x * 0.28, y * 0.28, 0.20), (x * 0.55, y * 0.52, 0.05), (x * out, y * out * 0.8, 0.0 - 0.10 * rnd.random())], [0.06, 0.045, 0.012], seg=6, mat="root")
    # Its sap has burst out at the side.
    line = [body.front(x, z, 0.02) for x, z in ((0.40, 0.98), (0.46, 0.80), (0.45, 0.62), (0.43, 0.46))]
    W.bead(sap, tuple(line[0]), 0.13, "sap")
    K.tube(sap, line, [0.09, 0.10, 0.08, 0.06], seg=10, mat="sap")
    G.drop(sap, line[-1] + Vector((0, 0, 0.10)), 0.12, 0.34, "sap")
    return t


def dune_thistle():
    t = Thing("dune-thistle", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("head", "#a9b47c", "#66785e")
    tone("spine", "#f2ecc4", "#b9ab8c")
    tone("tuft", "#c25ac8", "#7a3492")
    tone("tuft.light", "#f09ae0", "#b35cb8")
    tone("leaf", "#8fb08a", "#527a70")
    tone("milk", "#ffffff", "#c9d2dc")
    flat("vein", "#dcecc4")
    head, spines, tuft, leaves, milk, marks = t.piece(), t.piece(), t.piece(sharp=60), t.piece(sharp=70), t.piece(), t.marks()
    c = Vector((0.16, 0, 1.16))
    m = Matrix.Translation(c) @ Matrix.Rotation(math.radians(12), 4, "Y")
    K.lathe(head, [(0.0, -0.48), (0.28, -0.44), (0.50, -0.18), (0.52, 0.06), (0.40, 0.32), (0.28, 0.42), (0.0, 0.42)], seg=22, mat="head", axis_matrix=m)
    for row, (z, r, lift) in enumerate(((-0.26, 0.45, -0.25), (0.0, 0.53, 0.1), (0.24, 0.45, 0.5))):
        for k in range(12):
            a = 2 * math.pi * (k + 0.5 * (row % 2)) / 12
            d = Vector((math.cos(a), math.sin(a), lift)).normalized()
            p = Vector((math.cos(a) * (r - 0.04), math.sin(a) * (r - 0.04), z))
            K.tube(spines, [m @ p, m @ (p + d * 0.34)], [0.055, 0.004], seg=5, mat="spine", caps=False)
    for ring, (count, out, long, mat) in enumerate(((15, 0.52, 0.72, "tuft"), (11, 0.30, 0.80, "tuft.light"), (6, 0.10, 0.80, "tuft"))):
        for k in range(count):
            a = 2 * math.pi * (k + 0.3 * ring) / count
            d = Vector((math.cos(a) * out, math.sin(a) * out, 1)).normalized()
            p = Vector((math.cos(a) * 0.24 * (1 - 0.3 * ring), math.sin(a) * 0.24 * (1 - 0.3 * ring), 0.34))
            K.tube(tuft, [m @ p, m @ (p + d * long * 0.6), m @ (p + d * long + Vector((math.cos(a), math.sin(a), 0)) * 0.07)], [0.05, 0.085, 0.006], seg=5, mat=mat, caps=False)
    stem = bent([(0.10, 0, 0.74), (-0.04, -0.02, 0.36), (-0.34, -0.05, -0.02), (-0.72, -0.10, -0.24)], 10)
    K.tube(leaves, stem, 0.095, seg=8, mat="leaf")
    leaves2 = t.piece(sharp=70)
    for i, along, long in ((5, (-1, -0.25, 0.42), 1.10), (4, (1, -0.30, 0.10), 1.25)):
        leaf(leaves2, marks, stem[i], along, (0, -1, 0.5), long, 0.34, droop=0.35, teeth=5, bite=0.66, full=0.45)
    # The cooling milk where the stem was cut.
    end = stem[-1]
    d = (stem[-1] - stem[-2]).normalized()
    K.lathe(milk, [(0.0, -0.02), (0.10, -0.02), (0.10, 0.03), (0.0, 0.05)], seg=12, mat="milk", axis_matrix=Matrix.Translation(end) @ d.to_track_quat("Z", "Y").to_matrix().to_4x4())
    G.drop(milk, end + Vector((-0.04, -0.03, 0.02)), 0.10, 0.30, "milk")
    return t


def spirit_dew():
    t = Thing("spirit-dew", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("leaf", "#3f8a78", "#225560")
    tone("leaf.under", "#6fb494", "#3c7a74")
    tone("dew", "#c6f6ff", "#7cc4ec", glow=("#8fe6ff", 0.40))
    flat("vein", "#86cfae")
    flat("glint", "#ffffff", airy=True)
    flat("low", "#f4ffff", glow=("#b8f4ff", 0.5))
    flat("mote", "#e6fdff", glow=("#9fefff", 0.9), airy=True)
    leaves, dew, marks = t.piece(sharp=70), t.piece(), t.marks()
    # One broad leaf, hollow like a hand, with the dawn's dew in it.
    rows, n = [], 18
    for i in range(n + 1):
        u = i / n
        x = lerp(-1.62, 1.50, u)
        w = 0.98 * math.sin(math.pi * u ** 0.86) ** 0.62
        lift = 0.62 * (abs(u - 0.46) / 0.54) ** 2.4
        rows.append(leaves.add([Vector((x, -k * w * 0.80 - 0.02, 0.18 + lift + 0.34 * w * abs(k) ** 2.2)) for k in (1, 0.72, 0.36, 0, -0.36, -0.72, -1)]))
    for a, b in zip(rows, rows[1:]):
        for k in range(6):
            leaves.face((a[k], b[k], b[k + 1], a[k + 1]), "leaf")
    leaves.faced = True
    K.tube(leaves, [(-1.55, -0.02, 0.76), (-1.76, -0.04, 0.92), (-1.90, -0.06, 1.16)], [0.06, 0.055, 0.075], seg=7, mat="leaf")

    def floor(x, y):
        u = (x + 1.62) / 3.12
        w = 0.98 * math.sin(math.pi * u ** 0.86) ** 0.62
        return 0.18 + 0.62 * (abs(u - 0.46) / 0.54) ** 2.4 + 0.34 * w * min(abs(y + 0.02) / (0.80 * w), 1.0) ** 2.2
    for x0, y0, x1, y1, wide in ((-1.5, -0.02, 1.35, -0.02, 0.030), (-0.9, -0.05, -0.50, -0.62, 0.018), (-0.25, -0.05, 0.2, -0.68, 0.018), (0.45, -0.05, 0.86, -0.55, 0.018),
            (-0.9, 0.0, -0.5, 0.6, 0.018), (0.45, 0.0, 0.86, 0.5, 0.018)):
        line = [Vector((lerp(x0, x1, k / 8), lerp(y0, y1, k / 8), 0)) for k in range(9)]
        o = Vector((-(y1 - y0), x1 - x0, 0)).normalized()
        a, b = (marks.add([Vector((q.x, q.y, floor(q.x, q.y) + 0.030)) for q in (p + o * s * wide * (1.1 - k / 8) for k, p in enumerate(line))]) for s in (-1, 1))
        for k in range(8):
            marks.face((a[k], a[k + 1], b[k + 1], b[k]), "vein")
    for x, y, r in ((-0.20, -0.10, 0.46), (0.58, -0.22, 0.31), (-0.80, -0.20, 0.25), (0.20, -0.56, 0.17)):
        c = Vector((x, y, floor(x, y) + r * 0.84))
        G.ball(dew, c, r, "dew", seg=W.around(r), rows=max(8, W.around(r) // 2), squash=0.92)
        G.gloss(marks, c, r, size=(1, 1, 0.92), low="low")
    for x, z, r in ((-0.62, 1.42, 0.13), (0.28, 1.62, 0.09), (0.92, 1.28, 0.11), (-1.08, 1.20, 0.07)):
        G.sparkle(marks, x, z, r, "mote", y=-0.2)
    return t


def satyrs_laurel():
    t = Thing("satyrs-laurel", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("leaf", "#4f9450", "#275c54", shine=("#c8f0b4", 0.30, 0.6))
    tone("leaf.young", "#7dba58", "#3f7e58")
    tone("stem", "#9a7448", "#604a48")
    tone("berry", "#3c3a6e", "#25234a", shine=("#c8d0ff", 0.30, 0.6))
    tone("band", "#e9dcc0", "#ab9698")
    flat("vein", "#bfe39a")
    leaves, stems, berries, marks = t.piece(sharp=70), t.piece(), t.piece(), t.marks()
    # Half a wreath: one sprig bent round, its leaves in pairs along it.
    line = [Vector((-math.cos(a) * 1.30, 0.03 * math.sin(5 * a), 0.22 + math.sin(a) * 1.10)) for a in (math.radians(lerp(-24, 196, k / 22)) for k in range(23))]
    K.tube(stems, line, [lerp(0.075, 0.03, k / 22) for k in range(23)], seg=7, mat="stem")
    for i in range(2, 22, 3):
        d = (line[min(i + 1, 22)] - line[i - 1]).normalized()
        o = Vector((-d.z, 0, d.x))
        for s in (-1, 1):
            long = lerp(0.86, 0.60, i / 22) * (0.80 if s < 0 else 1.0)
            m = blade(leaves, line[i], d * 0.85 + o * s * 0.75 + Vector((0, -0.25 - 0.10 * (i % 2), 0)), (0.1 * s, -1, 0.15), long, long * 0.235,
                    "leaf" if i < 17 else "leaf.young", droop=0.25, steps=8, full=0.48, power=0.95, fold=0.25)
            rib(marks, m, "vein", 0.024)
    m = blade(leaves, line[-1], (line[-1] - line[-3]) + Vector((0, -0.1, 0)), (0, -1, 0.1), 0.56, 0.13, "leaf.young", droop=0.2, steps=8)
    rib(marks, m, "vein", 0.02)
    for i, s in ((6, -1), (6.5, -1), (12, -1), (12.6, -1), (17, -1)):
        k = int(i)
        p = line[k].lerp(line[min(k + 1, 22)], i - k)
        d = (line[min(k + 1, 22)] - line[k - 1]).normalized()
        o = Vector((-d.z, 0, d.x))
        W.bead(berries, tuple(p + o * s * 0.25 + Vector((0, -0.20, 0))), 0.12, "berry")
    # The ribbon the satyrs bind it with.
    p, d = line[1], (line[2] - line[0]).normalized()
    for q in (-0.05, 0.07):
        W.hoop(berries, [p + d * q + (Vector((0, 1, 0)) * math.sin(b) + Vector((-d.z, 0, d.x)) * math.cos(b)) * 0.115 for b in (2 * math.pi * k / 12 for k in range(12))], 0.055, "band", seg=6, up=d)
    return t


def nightshade():
    t = Thing("nightshade", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("berry", "#43315e", "#241c40", shine=("#e6d8ff", 0.26, 0.6))
    tone("calyx", "#a5c07a", "#5f845e")
    tone("leaf", "#5f8466", "#345258")
    tone("stem", "#7c6480", "#4d3e60")
    tone("petal", "#a06ad8", "#6a3fa0")
    tone("petal.light", "#c79cf0", "#8c62c4")
    tone("cone", "#ffd34a", "#d08c3a")
    flat("vein", "#a2c89a")
    flat("glint", "#f4ecff", airy=True)
    flat("low", "#8a68c0")
    stems, leaves, berries, calyx, flowers, marks = t.piece(), t.piece(sharp=70), t.piece(), t.piece(sharp=60), t.piece(sharp=60), t.marks()
    arch = bent([(-1.45, 0.05, 0.75), (-0.85, 0.02, 1.42), (0.0, 0, 1.66), (0.80, 0, 1.52), (1.30, 0, 1.18)], 17)
    K.tube(stems, arch, [lerp(0.085, 0.035, k / 16) for k in range(17)], seg=7, mat="stem")
    # Black berries, each hung in a pale star: the star tells them from every other berry.
    for i, r, down in ((4, 0.37, 0.62), (8, 0.42, 0.86), (12, 0.35, 0.58)):
        p = arch[i]
        c = p + Vector((0, -0.10, -down - 0.16))
        K.tube(stems, [p, p + Vector((0.04, -0.06, -down * 0.4)), c + Vector((0, 0, r * 0.9))], [0.035, 0.03, 0.045], seg=6, mat="stem")
        G.ball(berries, c, r, "berry", seg=20, rows=10)
        G.gloss(marks, c, r, low="low")
        for k in range(5):
            a = 2 * math.pi * k / 5 - math.pi / 2 + 0.2 * (i % 3)
            blade(calyx, c + Vector((0, 0, r * 0.98)), (math.cos(a), math.sin(a), 0.18), (0, 0, 1), r * 1.65, r * 0.30, "calyx", droop=0.75, steps=6, full=0.35, fold=0.1)
    for i, along, long in ((3, (-1.0, -0.3, -0.35), 0.80), (6, (-0.2, -0.3, 1), 0.72), (11, (0.75, -0.3, 0.9), 0.84), (14, (1.0, -0.3, -0.3), 0.62)):
        m = blade(leaves, arch[i], along, (0, -1, 0.5), long, long * 0.34, "leaf", droop=0.5, steps=9, full=0.38)
        rib(marks, m, "vein", 0.022)
    c = arch[-1] + Vector((0.12, -0.24, -0.20))
    for k in range(5):
        a = math.pi / 2 + 2 * math.pi * k / 5
        m = blade(flowers, c, (math.cos(a), -0.12, math.sin(a)), (0, -1, 0), 0.46, 0.15, "petal", droop=-0.5, steps=6, full=0.4, fold=0.1)
        rib(marks, m, "petal.light", 0.04, to=0.7)
    K.lathe(flowers, [(0.0, 0.0), (0.09, 0.0), (0.07, 0.14), (0.0, 0.24)], seg=10, mat="cone", axis_matrix=Matrix.Translation(c + Vector((0, 0.02, 0))) @ K.ROT("X", 90))
    return t


def treant_heartwood():
    t = Thing("treant-heartwood", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    for k, c in enumerate(("#8a4b3a", "#a8603f", "#c98148")):
        tone(f"wood.{k}", c, shade(c, 0.58))
    tone("bark", "#6b5a56", "#43394a")
    tone("core", "#b8ff8a", "#66d070", glow=("#6cff7a", 0.65))
    flat("grain", "#6e3838", airy=True)
    splints, bark, core, marks = t.piece(sharp=22), t.piece(sharp=22), t.piece(sharp=30), t.marks()
    # A splinter as long as a hand, split along the grain; the living core still shines in the cleft.
    m = Matrix.Translation((0, 0, 1.0)) @ Matrix.Rotation(math.radians(58), 4, "Y")

    def splint(im, x, y, r, z0, z1, tip0, tip1, mat, flat_=1.0, turn=0.4):
        rings = []
        for z, k in ((z0, 0.70), (lerp(z0, z1, 0.45), 1.0), (z1, 0.78)):
            rings.append([m @ Vector((x + math.cos(a) * r * k, y + math.sin(a) * r * k * flat_, z + 0.05 * math.sin(3 * a + x * 9))) for a in (turn + 2 * math.pi * i / 6 for i in range(6))])
        made = [im.add(q) for q in rings]
        im.fan(made[0], m @ Vector((x * 1.05, y, z0 - tip0)), mat, flip=True)
        im.bridge(made[0], made[1], mat)
        im.bridge(made[1], made[2], mat)
        im.fan(made[2], m @ Vector((x * 0.9, y, z1 + tip1)), mat)
    splint(splints, 0.0, 0.16, 0.36, -1.05, 1.05, 0.40, 0.78, "wood.0")
    splint(splints, -0.30, -0.04, 0.27, -0.92, 0.70, 0.62, 0.46, "wood.1", turn=0.1)
    splint(splints, 0.31, -0.04, 0.25, -0.62, 1.08, 0.32, 0.46, "wood.2", turn=0.7)
    splint(splints, -0.13, 0.32, 0.20, -1.25, 0.35, 0.35, 0.80, "wood.1")
    splint(bark, 0.50, 0.12, 0.16, -0.95, 0.42, 0.28, 0.30, "bark", 1.6)
    splint(core, 0.02, -0.16, 0.115, -0.80, 0.80, 0.46, 0.50, "core")
    for x, y, z0, z1 in ((-0.34, -0.305, -0.60, 0.10), (-0.24, -0.300, -0.20, 0.55), (0.34, -0.285, -0.20, 0.45), (0.28, -0.285, 0.35, 0.95)):
        a = marks.add([m @ Vector((x + s * 0.014, y, lerp(z0, z1, k / 3))) for k in range(4) for s in (-1, 1)])
        for k in range(3):
            marks.face((a[2 * k], a[2 * k + 1], a[2 * k + 3], a[2 * k + 2]), "grain")
    return t


def dryad_sap():
    t = Thing("dryad-sap", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("bark", "#94705a", "#5a4454")
    tone("wood", "#f0cf9a", "#b98d74")
    tone("wood.dark", "#cf9a68", "#946458")
    tone("sap", "#ffb52a", "#d9742a", band=0.24, shine=("#fff4c0", 0.24, 0.6))
    tone("sap.top", "#ffcb4a", "#f0982e")
    tone("leaf", "#7cc25a", "#3d8458")
    flat("vein", "#c8ee9a")
    flat("light", "#fff0a8")
    log, sap, leaves, marks = t.piece(sharp=26), t.piece(), t.piece(sharp=70), t.marks()
    # A short round of a branch, hollowed out to catch it; it runs over, thick as honey.
    seg = 26

    def ring(r, z, rough=0.0):
        return [Vector((math.cos(a) * r * (1 + rough * (1 if k % 2 else -1)), math.sin(a) * r * (1 + rough * (1 if k % 2 else -1)),
                z + 0.03 * math.sin(3 * a) * (z > 0.5))) for k, a in ((k, 2 * math.pi * k / seg) for k in range(seg))]
    G.stack(log, [ring(1.02, 0.0, 0.03), ring(0.96, 0.18, 0.035), ring(0.94, 0.80, 0.035), ring(0.98, 1.02, 0.03), ring(0.90, 1.05), ring(0.80, 1.05), ring(0.74, 1.03), ring(0.70, 0.80)],
           ["bark", "bark", "bark", "wood", "wood.dark", "wood", "wood.dark"], "bark", "wood.dark")
    sap.cap(sap.add(ring(0.76, 1.04)), "sap.top")
    for a, wide, down in ((-118, 0.20, 0.50), (-84, 0.27, 0.86), (-52, 0.15, 0.34)):
        a = math.radians(a)
        o, s = Vector((math.cos(a), math.sin(a), 0)), Vector((-math.sin(a), math.cos(a), 0))
        path = bent([(0.66, 1.07), (0.92, 1.10), (1.04, 1.00), (1.03, 1.0 - down * 0.5), (1.03, 1.02 - down)], 11)
        K.loft(sap, [[o * (p.x + 0.075 * math.cos(b) * (0.4 if i > 3 else 0)) + Vector((0, 0,
                p.y + 0.075 * math.cos(b) * (1 if i <= 3 else 0))) + s * math.sin(b) * wide * lerp(1.35, 0.55, min(i / 7, 1.0) ** 0.8)
                      for b in (2 * math.pi * k / 10 for k in range(10))] for i, p in enumerate(Vector((q[0], q[1])) for q in path)], mat="sap", cap_start="sap", cap_end="sap")
        W.bead(sap, tuple(o * 1.05 + Vector((0, 0, 1.02 - down))), wide * 0.74, "sap")
    G.lying(marks, [W.stroke([(-0.52, -0.05), (-0.42, 0.26), (-0.12, 0.42)], 0.07)], "light", lambda x, y: 1.08)
    twig = bent([(0.74, 0.30, 0.96), (0.96, 0.28, 1.34), (1.02, 0.20, 1.70)], 6)
    K.tube(log, twig, [0.075, 0.06, 0.055, 0.05, 0.04, 0.03], seg=6, mat="bark")
    for along, long in (((-0.95, -0.3, 0.62), 0.78), ((0.85, -0.4, 0.45), 0.74), ((0.05, -0.2, 1.0), 0.68)):
        m = blade(leaves, twig[-1], along, (0, -1, 0.4), long, long * 0.32, "leaf", droop=0.5, steps=8, full=0.45)
        rib(marks, m, "vein", 0.024)
    return t


def bogbean():
    t = Thing("bogbean", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("pod", "#7f9a4e", "#475f48")
    tone("pod.in", "#d6dc98", "#94a070")
    tone("bean", "#9a4f5e", "#5e2c4c", shine=("#ffd8d0", 0.30, 0.6))
    tone("stalk", "#8a7a4e", "#56504a")
    flat("eye", "#ffe9c4")
    flat("glint", "#ffe6de", airy=True)
    pod, beans, marks = t.piece(sharp=60), t.piece(), t.marks()
    # A fat pod split open along its seam, three beans in it, one fallen out.
    m = Matrix.Translation((0.05, 0, 0.84)) @ Matrix.Rotation(math.radians(-14), 4, "Y")
    n, seg = 24, 9
    outer, inner = [], []
    for i in range(n + 1):
        u = i / n
        x = lerp(-1.60, 1.60, u)
        w = max(math.sin(math.pi * u), 0.0) ** 0.62 * (0.52 + 0.07 * math.cos((u - 0.5) * 6 * math.pi))
        dip = 0.26 * (2 * u - 1) ** 2
        ring = lambda r: [m @ Vector((x, math.cos(a) * r * 0.92 - 0.02, dip - math.sin(a) * r * 1.05 + 0.10)) for a in (math.radians(lerp(-28, 208, k / (seg - 1))) for k in range(seg))]
        outer.append(pod.add(ring(w + 0.02)))
        inner.append(pod.add(ring(w * 0.86)))
    for i in range(n):
        for k in range(seg - 1):
            pod.face((outer[i][k], outer[i][k + 1], outer[i + 1][k + 1], outer[i + 1][k]), "pod")
            pod.face((inner[i][k + 1], inner[i][k], inner[i + 1][k], inner[i + 1][k + 1]), "pod.in")
        for k in (0, seg - 1):
            pod.face((outer[i][k], outer[i + 1][k], inner[i + 1][k], inner[i][k]), "pod")
    K.tube(pod, [m @ Vector(p) for p in ((1.52, 0, 0.32), (1.74, 0, 0.48), (1.84, 0, 0.70))], [0.07, 0.06, 0.075], seg=7, mat="stalk")

    def bean(c, turn, size=1.0):
        f = Flesh(melt=0.10)
        q = Matrix.Translation(c) @ Matrix.Rotation(math.radians(turn), 4, "Y")
        for x, z, r in ((-0.20, -0.05, 0.30), (0.0, 0.05, 0.27), (0.20, -0.05, 0.30)):
            f.bone(tuple(q @ Vector((x * size, 0, z * size))), r * size)
        f.skin(beans, "bean", cell=0.105)
        def on(x, z, lift=0.012):
            p = q @ Vector((x * size, 0, z * size))
            return f.onto((p.x, p.y - 1.2, p.z), lift, toward=(0, 1, 0))
        body = type("Body", (), {"front": staticmethod(lambda x, z, lift=0: on(x, z, lift))})
        W.lay(marks, body, [W.disc(0.0, -0.13, 0.095, 12, squash=0.62)], "eye", 0.014, fine=1)
        W.lay(marks, body, [W.stroke([(-0.32, 0.02), (-0.26, 0.13), (-0.14, 0.18)], 0.035)], "glint", 0.014, fine=1)
    for x, turn in ((-0.86, 8), (0.0, -4), (0.84, -14)):
        p = m @ Vector((x, -0.12, 0.26 * (x / 1.6) ** 2 + 0.24))
        bean(p, turn)
    bean(Vector((-0.92, -0.72, 0.02)), 24, 0.86)
    return t


MAKERS = {"riverreed": riverreed, "grubroot": grubroot, "oakbark": oakbark, "mire-bulb": mire_bulb, "dune-thistle": dune_thistle, "spirit-dew": spirit_dew,
          "satyrs-laurel": satyrs_laurel, "nightshade": nightshade, "treant-heartwood": treant_heartwood, "dryad-sap": dryad_sap, "bogbean": bogbean}
RARITY = {"riverreed": 0, "grubroot": 0, "oakbark": 0, "mire-bulb": 0, "dune-thistle": 0, "spirit-dew": 0, "satyrs-laurel": 1, "nightshade": 1, "treant-heartwood": 1, "dryad-sap": 1, "bogbean": 1}
POSES = {name: {"yaw": 0, "pitch": pitch} for name, pitch in {"riverreed": 10, "grubroot": 12, "oakbark": 16, "mire-bulb": 10, "dune-thistle": 8, "spirit-dew": 32, "satyrs-laurel": 6,
                                                              "nightshade": 6, "treant-heartwood": 6, "dryad-sap": 24, "bogbean": 34}.items()}
