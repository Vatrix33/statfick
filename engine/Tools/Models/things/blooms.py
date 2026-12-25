# Ingredients that bloom, fruit or creep (GM6 step C5): flowers, mushrooms, mosses, fruits, a thorn, a seed.
import math
import random

from mathutils import Matrix, Vector

import growths as G
import kit as W
from flesh import Flesh
from growths import On, bent, blade, rib, zig
from kit import Thing, lerp, star, stroke

K = W.K
SCALE = 0.05


def cap(im, profile, matrix, mats, seg=26):
    """A mushroom's cap: a profile from the hollow's middle out, over the brim and up to the top."""
    K.lathe(im, profile, seg=seg, axis_matrix=matrix, mats=mats)


def frostpine_needle():
    t = Thing("frostpine-needle", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("needle", "#7fb8d8", "#40688f")
    tone("frost", "#f2fbff", "#b2cdea")
    tone("sheath", "#a58a7c", "#645564")
    flat("light", "#d6f2ff")
    flat("mote", "#eefaff", glow=("#bfe8ff", 0.5), airy=True)
    needles, frost, marks = t.piece(sharp=50), t.piece(sharp=20), t.marks()
    foot = Vector((-0.95, 0, 0.16))
    # The frostpine's needles grow in tufts, stiff as wire and white with rime to their tips.
    for i, a in enumerate((2, 13, 24, 35, 46, 57, 68, 79, 91, 104, 118)):
        a, long = math.radians(a), (1.75, 2.15, 2.3, 2.5, 2.35, 2.5, 2.2, 2.25, 1.9, 1.75, 1.35)[i]
        d = Vector((math.cos(a), -0.12 + 0.12 * (i % 2), math.sin(a)))
        side = Vector((-math.sin(a), 0, math.cos(a)))
        line = [foot + d * (long * u) + side * (0.09 * math.sin(math.pi * u) * (1 if i > 5 else -1)) for u in (0.0, 0.3, 0.62)]
        K.tube(needles, line, [0.060, 0.085, 0.066], seg=5, mat="needle", caps=False)
        K.tube(frost, [line[-1] - d * 0.02, foot + d * long], [0.070, 0.004], seg=5, mat="frost", caps=False)
    K.tube(needles, [foot + Vector((-0.30, 0, -0.26)), foot + Vector((-0.05, 0, -0.03)), foot + Vector((0.12, 0, 0.12))], [0.10, 0.17, 0.12], seg=8, mat="sheath")
    for x, z, r in ((0.98, 1.98, 0.14), (-0.86, 1.95, 0.10), (1.30, 0.66, 0.10)):
        for q in (0, 1):
            G.facing(marks, [star(x, z, r, inner=0.30, points=3, turn=math.pi / 2 + math.pi * q)], "mote", y=-0.3 - 0.01 * q)
    return t


def glowcap():
    t = Thing("glowcap", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("cap", "#e8f6e4", "#9fc4c4", glow=("#a8ffd8", 0.16))
    tone("under", "#8effd0", "#4fd0b0", glow=("#5cffc0", 0.75))
    tone("stalk", "#d8dcd0", "#8f9aa4")
    tone("moss", "#4c7a5c", "#2f4c52")
    flat("spot", "#7dffcf", glow=("#5cffc0", 0.8))
    flat("mote", "#c8ffe8", glow=("#7cffd0", 0.9), airy=True)
    caps, stalks, marks = t.piece(sharp=50), t.piece(), t.marks()
    # Three tall bells on thin stalks, lit from under their brims.
    for (x, y), high, r, lean in (((-0.66, 0.10), 1.22, 0.44, -9), ((0.10, 0.0), 1.86, 0.60, 3), ((0.86, -0.12), 0.86, 0.38, 12)):
        top = Vector((x + math.sin(math.radians(lean)) * high * 0.55, y, high))
        K.tube(stalks, bent([(x * 0.55, y, 0.0), (x * 0.85, y, high * 0.4), tuple(top + Vector((0, 0, r * 0.35)))], 8), [0.12, 0.09, 0.075, 0.07, 0.065, 0.06, 0.06, 0.06], seg=8, mat="stalk")
        m = Matrix.Translation(top) @ Matrix.Rotation(math.radians(lean), 4, "Y")
        profile = [(0.0, 0.42), (0.45, 0.34), (0.80, 0.06), (0.96, -0.12), (1.0, -0.06), (0.92, 0.26), (0.78, 0.66), (0.56, 1.02), (0.30, 1.24), (0.0, 1.32)]
        cap(caps, [(a * r, b * r) for a, b in profile], m, ["under"] * 3 + ["cap"] * 6, seg=22)
        for a, h, size in ((-62, 0.44, 0.085), (-24, 0.78, 0.10), (18, 0.36, 0.11), (52, 0.70, 0.075), (-8, 1.08, 0.06), (-38, 0.18, 0.055)):
            q = next(lerp(p0[0], p1[0], (h - p0[1]) / (p1[1] - p0[1])) for p0, p1 in zip(profile[4:], profile[5:]) if p0[1] <= h <= p1[1])
            c = Vector((math.sin(math.radians(a)) * q, -math.cos(math.radians(a)) * q, h))
            n = Vector((c.x, c.y, 0.45)).normalized()
            u = Vector((0, 0, 1)).cross(n).normalized()
            v = n.cross(u)
            ring = marks.add([m @ ((c + n * 0.035 + (u * math.cos(b) + v * math.sin(b) * 1.25) * size) * r) for b in (2 * math.pi * k / 10 for k in range(10))])
            marks.cap(ring, "spot")
    marks.faced = True
    K.lathe(stalks, [(0.0, -0.16), (0.52, -0.14), (0.66, -0.02), (0.44, 0.10), (0.0, 0.16)], seg=16, mat="moss")
    for x, z, r in ((-1.0, 0.72, 0.045), (0.56, 1.44, 0.045), (1.26, 0.52, 0.04), (-0.36, 0.62, 0.04), (-1.12, 1.80, 0.035)):
        G.facing(marks, [W.disc(x, z, r, 10)], "mote", y=-0.4)
    return t


def stormcap():
    t = Thing("stormcap", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("cap", "#5c6fa8", "#374070")
    tone("under", "#dcd6e8", "#9490b4")
    tone("stalk", "#ece4da", "#a79cb0")
    flat("gill", "#8a83aa")
    flat("bolt", "#fff06a", glow=("#ffe23a", 0.7), airy=True)
    caps, stalks, marks = t.piece(sharp=50), t.piece(), t.marks()
    # One broad flat cap like a thundercloud, lightning in it.
    top = Matrix.Translation((0, 0, 0.98))
    profile = [(0.18, 0.0), (0.80, 0.02), (1.24, -0.10), (1.34, -0.04), (1.30, 0.14), (1.06, 0.36), (0.66, 0.54), (0.28, 0.62), (0.0, 0.64)]
    cap(caps, profile, top, ["under"] * 2 + ["cap"] * 6, seg=32)
    for k in range(18):
        a = 2 * math.pi * k / 18
        d, o = Vector((math.cos(a), math.sin(a), 0)), Vector((-math.sin(a), math.cos(a), 0))
        ids = marks.add([top @ (d * 0.3 - o * 0.012 + Vector((0, 0, -0.012))), top @ (d * 1.10 - o * 0.022 + Vector((0, 0, -0.085))),
                top @ (d * 1.10 + o * 0.022 + Vector((0, 0, -0.085))), top @ (d * 0.3 + o * 0.012 + Vector((0, 0, -0.012)))])
        marks.face(ids, "gill")
    K.lathe(stalks, [(0.0, -0.06), (0.30, -0.04), (0.36, 0.10), (0.27, 0.36), (0.22, 0.70), (0.24, 1.0), (0.0, 1.02)], seg=16, mat="stalk")
    K.lathe(stalks, [(0.22, 0.72), (0.36, 0.56), (0.37, 0.51), (0.23, 0.62)], seg=16, mat="under")

    def on(x, z, lift=0.0):
        # The cap from the front: x across, z its height over the brim.
        for (r0, z0), (r1, z1) in zip(profile[4:], profile[5:]):
            if z <= z1 or r1 == 0:
                r = max(lerp(r0, r1, min((z - z0) / (z1 - z0), 1.0)), 0.02)
                break
        x = max(min(x, r * 0.97), -r * 0.97)
        return top @ (Vector((x, -math.sqrt(max(r * r - x * x, 0)), z)) * (1 + lift))
    body = type("Cap", (), {"front": staticmethod(on)})
    W.lay(marks, body, [zig([(-0.92, 0.17), (-0.60, 0.40), (-0.50, 0.22), (-0.14, 0.50), (-0.02, 0.24), (0.34, 0.46), (0.44, 0.20), (0.90, 0.24)], 0.075)], "bolt", 0.02)
    for points in ([(-1.42, 1.62), (-1.20, 1.40), (-1.34, 1.32), (-1.10, 1.08)], [(1.36, 1.72), (1.18, 1.44), (1.34, 1.40), (1.14, 1.12)], [(0.62, 0.62), (0.76, 0.42), (0.62, 0.36), (0.80, 0.10)]):
        G.facing(marks, [zig(points, 0.075)], "bolt", y=-0.5)
    return t


def sunfruit():
    t = Thing("sunfruit", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("fruit", "#ffbe2e", "#d9702e", shine=("#fff6c8", 0.28, 0.6))
    tone("flesh", "#ffe58a", "#f0b04c", glow=("#ffd23a", 0.12))
    tone("crown", "#8fae3e", "#567640")
    flat("ray", "#ff9d2a", glow=("#ffa020", 0.25))
    flat("glint", "#fffbe0", airy=True)
    flat("low", "#ffd86a")
    flat("seed", "#7a4a34")
    fruit, crown, marks = t.piece(sharp=50), t.piece(sharp=60), t.marks()
    c = Vector((-0.46, 0.30, 0.94))
    G.ball(fruit, c, 0.88, "fruit", seg=30, rows=16)
    G.gloss(marks, c, 0.88, low="low")
    # Its crown stands up like rays.
    for k in range(9):
        a = 2 * math.pi * k / 9 + 0.2
        blade(crown, c + Vector((0, 0, 0.84)), (math.cos(a) * 1.25, math.sin(a) * 1.25, 1.0), (-math.cos(a), -math.sin(a), 0.8), 0.74, 0.15, "crown", droop=0.35, steps=4, full=0.3, fold=0.2)
    # A half, cut across: a sun in it.
    m = Matrix.Translation((0.82, -0.46, 0.60)) @ Matrix.Rotation(math.radians(14), 4, "Z") @ Matrix.Rotation(math.radians(78), 4, "X")
    K.lathe(fruit, [(0.0, -0.62), (0.30, -0.58), (0.56, -0.38), (0.70, -0.06), (0.70, 0.0), (0.62, 0.02), (0.0, 0.02)], seg=28, axis_matrix=m, mats=["fruit"] * 4 + ["fruit", "flesh"])
    for k in range(10):
        a = 2 * math.pi * k / 10
        wedge = [(0.12 * math.cos(a), 0.12 * math.sin(a))] + [(0.55 * math.cos(a + q), 0.55 * math.sin(a + q)) for q in (-0.23, -0.12, 0.0, 0.12, 0.23)]
        ids = marks.add([m @ Vector((x, y, 0.035)) for x, y in wedge])
        marks.face(ids, "ray")
        if k % 2:
            ids = marks.add([m @ Vector((0.36 * math.cos(a) + 0.03 * math.cos(b) - 0.0, 0.36 * math.sin(a) + 0.03 * math.sin(b), 0.045)) for b in (math.pi / 3 * j for j in range(6))])
            marks.face(ids, "seed")
    marks.faced = True
    return t


def jungle_orchid():
    t = Thing("jungle-orchid", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("petal", "#ff5fa8", "#b52f86")
    tone("sepal", "#ff9a4a", "#cc5a4c")
    tone("lip", "#ffd23a", "#d98a34")
    tone("throat", "#8a1f5c", "#5a1748")
    tone("stem", "#6aa04a", "#3c6a4c")
    flat("vein", "#ffb6dc")
    flat("spot", "#a3225e")
    petals, lips, stems, marks = t.piece(sharp=60), t.piece(sharp=60), t.piece(), t.marks()
    c = Vector((0.0, -0.10, 1.12))
    for a, long, wide in ((90, 1.02, 0.26), (218, 0.98, 0.25), (322, 0.98, 0.25)):
        a = math.radians(a)
        blade(petals, c + Vector((0, 0.10, 0)), (math.cos(a), -0.05, math.sin(a)), (0, -1, 0), long, wide, "sepal", droop=-0.25, steps=8, full=0.55, power=0.8)
    for s in (-1, 1):
        m = blade(petals, c + Vector((0, 0.02, 0)), (s * 1.0, -0.15, 0.36), (0, -1, 0.05), 1.12, 0.52, "petal", droop=0.25, steps=14, full=0.60, power=0.62, fold=0.12,
                ragged=lambda u: 1 + 0.07 * math.sin(26 * u))
        rib(marks, m, "vein", 0.030, to=0.75)
        for q in (-0.42, 0.42):
            line = [(p + o * w * q, h, o, w) for p, h, o, w in m[1:9]]
            rib(marks, line, "vein", 0.018)
    # The lip: a tongue with a frilled end, spotted, and the dark throat over it.
    m = blade(lips, c + Vector((0, -0.10, -0.02)), (0, -0.55, -0.80), (0, -1, 0.5), 0.92, 0.36, "lip", droop=0.7, steps=12, full=0.72, power=0.55, fold=-0.25,
            ragged=lambda u: 0.72 + 0.28 * u + 0.08 * math.sin(30 * u))
    for i, q in ((3, 0.4), (4, -0.4), (5, 0.35), (6, -0.45), (7, 0.5), (7, -0.1), (8, -0.55), (9, 0.2)):
        p, h, o, w = m[i]
        a = o.cross(h).normalized()
        ids = marks.add([p + o * w * q + h * 0.03 + (o * math.cos(b) + a * math.sin(b)) * 0.045 for b in (math.pi / 3 * j for j in range(6))])
        n = (marks.v[ids[1]] - marks.v[ids[0]]).cross(marks.v[ids[2]] - marks.v[ids[0]])
        marks.face(ids if n.dot(h) > 0 else ids[::-1], "spot")
    G.ball(lips, c + Vector((0, -0.16, 0.05)), 0.17, "throat", seg=14, rows=8, squash=0.85)
    stem = bent([(0.0, 0.18, 1.02), (0.36, 0.26, 0.40), (0.90, 0.22, 0.16), (1.42, 0.10, 0.42), (1.62, 0.0, 0.92)], 14)
    K.tube(stems, stem, [0.075] * 8 + [0.065, 0.06, 0.05, 0.05, 0.045, 0.04], seg=7, mat="stem")
    for i, r, d in ((13, 0.21, (0.1, -0.1, 1)), (11, 0.15, (0.9, -0.1, 0.5))):
        d = Vector(d).normalized()
        K.lathe(petals, [(0.0, 0.0), (r * 0.8, r * 0.7), (r * 0.9, r * 1.2), (r * 0.5, r * 2.1), (0.0, r * 2.6)], seg=12, mat="petal",
                axis_matrix=Matrix.Translation(stem[i]) @ d.to_track_quat("Z", "Y").to_matrix().to_4x4())
    blade(stems, stem[5], (-0.9, -0.35, -0.35), (0, -1, 0.6), 1.15, 0.20, "stem", droop=0.4, steps=9, full=0.5)
    return t


def rime_lotus():
    t = Thing("rime-lotus", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("petal", "#f6fbff", "#a9c2ea")
    tone("petal.in", "#d6ecff", "#8fb0e0", glow=("#a8dcff", 0.10))
    tone("heart", "#8fe4ff", "#55a8e8", glow=("#6fd8ff", 0.65))
    tone("ice", "#b2e2f8", "#6ea2d2", glow=("#8fd0ff", 0.10))
    flat("vein", "#cfe0fa")
    flat("mote", "#f2fbff", glow=("#bfe8ff", 0.6), airy=True)
    petals, ice, marks = t.piece(sharp=60), t.piece(sharp=20), t.marks()
    for count, r, long, wide, up, mat, turn, droop in ((9, 0.16, 1.35, 0.36, 0.22, "petal", 0.0, -0.55), (8, 0.14, 1.12, 0.31, 0.85, "petal", 0.35, -0.45),
            (6, 0.10, 0.86, 0.24, 1.9, "petal.in", 0.1, -0.30)):
        for k in range(count):
            a = 2 * math.pi * (k + turn) / count - math.pi / 2
            d = Vector((math.cos(a), math.sin(a), 0))
            m = blade(petals, d * r + Vector((0, 0, 0.26)), d + Vector((0, 0, up)), Vector((0, 0, 1)) - d * 0.6, long, wide, mat, droop=droop, steps=8, full=0.52, power=0.8, fold=0.32)
            if mat == "petal" and math.sin(a) < 0.3:
                rib(marks, m, "vein", 0.026)
    G.ball(ice, (0, 0, 0.62), 0.24, "heart", seg=16, rows=8)
    # It keeps the cold in: ice grows round its foot.
    rnd = random.Random(4)
    for k in range(11):
        a = 2 * math.pi * (k + 0.3) / 11
        d = Vector((math.cos(a), math.sin(a) * 0.85, 0))
        G.shard(ice, d * 0.55 + Vector((0, 0, 0.02)), d * (1.28 + 0.32 * rnd.random()) + Vector((0, 0, 0.10 + 0.34 * rnd.random())), 0.15, "ice", sides=5, waist=0.45, turn=k)
    for x, z, r in ((-1.02, 1.45, 0.11), (0.98, 1.60, 0.13), (0.30, 1.92, 0.08)):
        G.sparkle(marks, x, z, r, "mote", y=-0.3)
    return t


def cloudbreak_edelweiss():
    t = Thing("cloudbreak-edelweiss", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("petal", "#fffdf4", "#b9b4d6", glow=("#fff4d0", 0.10))
    tone("petal.in", "#f1f1e8", "#aaa8cc")
    tone("heart", "#ffd75a", "#d99a3e", glow=("#ffd24a", 0.40))
    tone("stem", "#a9bfa0", "#6a8a86")
    tone("cloud", "#dfe9fb", "#9fb1dc", glow=("#cfe0ff", 0.12))
    flat("wool", "#e2dff0")
    petals, hearts, clouds, marks = t.piece(sharp=60), t.piece(), t.piece(), t.marks()
    c = Vector((0.0, -0.30, 1.34))
    # A star of woolly petals, long and short by turns, over a scrap of cloud.
    for count, long, wide, mat, turn, y in ((7, 1.10, 0.20, "petal", 0.0, 0.05), (7, 0.80, 0.17, "petal.in", 0.5, -0.02), (5, 0.46, 0.13, "petal", 0.25, -0.10)):
        for k in range(count):
            a = 2 * math.pi * (k + turn) / count + math.pi / 2
            m = blade(petals, c + Vector((0, y, 0)), (math.cos(a), -0.10, math.sin(a)), (0, -1, 0), long * (1 - 0.10 * (k % 2)), wide, mat, droop=-0.12, steps=7, full=0.52, power=0.7, fold=-0.25)
            if long > 0.5:
                rib(marks, m, "wool", 0.020, to=0.8)
    for x, z, r in ((0, 0, 0.17), (0.20, 0.04, 0.11), (-0.18, 0.08, 0.115), (0.07, 0.20, 0.11), (-0.10, -0.17, 0.11), (0.13, -0.16, 0.105), (-0.05, 0.19, 0.09)):
        W.bead(hearts, tuple(c + Vector((x, -0.22, z))), r, "heart")
    K.tube(petals, bent([(0.0, -0.1, 1.3), (0.10, 0.02, 0.70), (0.02, 0.0, 0.10)], 8), 0.085, seg=8, mat="stem")
    for along in ((0.9, -0.3, 0.55), (-0.9, -0.35, 0.45)):
        blade(petals, (0.06, 0.0, 0.42), along, (0, -1, 0.4), 0.72, 0.09, "stem", droop=0.4, steps=6)
    f = Flesh(melt=0.12)
    for x, y, z, r in ((-0.86, 0.0, 0.10, 0.26), (-0.44, -0.05, 0.16, 0.33), (0.04, -0.10, 0.10, 0.34), (0.50, -0.05, 0.18, 0.32), (0.94, 0.0, 0.08, 0.24), (0.0, 0.1, 0.0, 0.28)):
        f.bone((x, y, z), r)
    f.skin(clouds, "cloud", cell=0.11)
    return t


def moonshade_lily():
    t = Thing("moonshade-lily", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("petal", "#5a57a8", "#332f6e")
    tone("inside", "#c9ccf6", "#8186cc", glow=("#aab4ff", 0.22))
    tone("stem", "#4a6a70", "#2e4254")
    tone("stamen", "#fff7d6", "#d9c89a", glow=("#fff0b0", 0.75))
    flat("rib", "#8f8ce0")
    flat("moon", "#f6f4ff", glow=("#c8d0ff", 0.8), airy=True)
    petals, stems, stamens, marks = t.piece(sharp=60), t.piece(sharp=70), t.piece(), t.marks()
    axis = Vector((0.80, -0.62, -0.22)).normalized()
    foot = Vector((-0.42, 0.18, 1.32))
    u = axis.cross(Vector((0, 0, 1))).normalized()
    v = u.cross(axis)
    # A trumpet of six petals, rolled back at the mouth; dark without, silver within.
    seg, rows = 36, 12
    inner, outer = [], []
    for i in range(rows + 1):
        q = i / rows
        ringo, ringi = [], []
        for k in range(seg):
            a = 2 * math.pi * k / seg
            tip = 0.5 + 0.5 * math.cos(6 * a)
            r = 0.10 + 0.26 * q ** 0.7 + 0.66 * max(q - 0.45, 0) ** 1.3 * (0.55 + 0.9 * tip)
            z = 1.35 * q - 0.75 * max(q - 0.62, 0) * (0.2 + tip) * 1.1
            p = foot + axis * z + (u * math.cos(a) + v * math.sin(a)) * r
            ringo.append(p)
            ringi.append(p + axis * (0.035 * (1 - q) + 0.012) - (u * math.cos(a) + v * math.sin(a)) * 0.04 * (1 - q))
        outer.append(petals.add(ringo))
        inner.append(petals.add(ringi))
    for i in range(rows):
        for k in range(seg):
            j = (k + 1) % seg
            petals.face((outer[i][k], outer[i][j], outer[i + 1][j], outer[i + 1][k]), "petal")
            if i > 1:
                petals.face((inner[i][j], inner[i][k], inner[i + 1][k], inner[i + 1][j]), "inside")
    for k in range(seg):
        j = (k + 1) % seg
        petals.face((outer[-1][k], outer[-1][j], inner[-1][j], inner[-1][k]), "inside")
    for k in range(6):
        a = 2 * math.pi * k / 6 + 0.3
        d = u * math.cos(a) + v * math.sin(a)
        line = [foot + axis * 0.35, foot + axis * 0.95 + d * 0.13, foot + axis * 1.42 + d * 0.30]
        K.tube(stamens, line, [0.022, 0.022, 0.020], seg=5, mat="stamen")
        W.bead(stamens, tuple(line[-1]), 0.070, "stamen")
    stem = bent([tuple(foot + axis * 0.05), (-0.78, 0.22, 1.40), (-1.04, 0.16, 1.06), (-0.92, 0.05, 0.50), (-0.62, 0.0, -0.12)], 14)
    K.tube(stems, stem, [0.12, 0.10, 0.085] + [0.075] * 11, seg=8, mat="stem")
    for i, along, long, wide in ((10, (0.95, -0.35, 0.42), 1.35, 0.15), (9, (-0.75, -0.3, 0.62), 0.85, 0.12), (12, (0.9, -0.2, -0.02), 1.0, 0.12)):
        m = blade(stems, stem[i], along, (0, -1, 0.6), long, wide, "stem", droop=0.6, steps=9, full=0.4)
        rib(marks, m, "rib", 0.016)
    crescent = [(1.16 + 0.30 * math.cos(b), 1.94 + 0.30 * math.sin(b)) for b in (math.radians(100 + 200 * k / 14) for k in range(15))]
    crescent += [(1.24 + 0.235 * math.cos(b), 1.94 + 0.235 * math.sin(b)) for b in (math.radians(278 - 176 * k / 12) for k in range(13))]
    G.facing(marks, [crescent], "moon", y=0.4)
    return t


def tufted(flesh, marks, points, mat, size, seed=0, lift=0.012):
    """Moss on a body of flesh: small ticks, each three short strokes like a tuft."""
    rnd = random.Random(seed)
    on = On(flesh)
    for x, z in points:
        for a in (-38, 0, 38):
            a = math.radians(90 + a + rnd.uniform(-8, 8))
            x1, z1 = x + math.cos(a) * size, z + math.sin(a) * size
            W.lay(marks, on, [stroke([(x, z), ((x + x1) / 2, (z + z1) / 2), (x1, z1)], size * 0.30)], mat, lift, fine=1)


def clearwater_moss():
    t = Thing("clearwater-moss", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("moss", "#5fc49a", "#2f827a")
    tone("strand", "#3f9f84", "#24666a")
    tone("stone", "#cdd2dc", "#858eaa")
    tone("water", "#8fd6f2", "#4f9ed4")
    flat("tick", "#b4f0cc")
    flat("ring", "#eafaff")
    moss, strands, stones, water, marks = t.piece(), t.piece(sharp=70), t.piece(), t.piece(sharp=50), t.marks()
    # It holds to a pebble in the stream, and the water combs its long soft strands all one way.
    G.ball(stones, (-1.02, 0.0, 0.34), 0.52, "stone", seg=18, rows=9, squash=0.72)
    G.ball(stones, (-0.52, -0.42, 0.16), 0.26, "stone", seg=14, rows=7, squash=0.7)
    f = Flesh(melt=0.16)
    f.bone((-1.10, 0.0, 0.76), 0.30).bone((-0.78, -0.02, 0.78), 0.32).bone((-0.55, -0.12, 0.56), 0.24)
    f.skin(moss, "moss", cell=0.110)
    tufted(f, marks, ((-1.12, 0.84), (-0.80, 0.92), (-0.62, 0.62)), "tick", 0.12)
    for k, (z, y, up, long) in enumerate(((0.98, 0.10, 0.62, 2.10), (0.90, -0.04, 0.40, 2.55), (0.78, 0.04, 0.24, 2.65), (0.70, -0.16, 0.08, 2.60), (0.54, -0.20, -0.02, 2.35),
            (0.44, -0.30, -0.10, 1.90))):
        start, points = Vector((-0.86, y, z)), []
        for i in range(12):
            u = i / 11
            points.append(start + Vector((long * u, -0.12 * u, up * long * 0.42 * u + 0.13 * math.sin(2 * math.pi * u * 1.1 + 0.5 * k) * u ** 0.6)))
        n = len(points) - 1
        rows = []
        for i, p in enumerate(points):
            d = (points[min(i + 1, n)] - points[max(i - 1, 0)]).normalized()
            o = Vector((-d.z, 0, d.x))
            u = i / n
            w = 0.135 * math.sin(math.pi * min(0.18 + 0.82 * u, 1.0)) ** 0.6 * (1.30 if i % 2 else 0.80)
            rows.append(strands.add([p + o * w * s + Vector((0, -0.05 * (s == 0), 0)) for s in (-1, 0, 1)]))
            if 0 < i < n - 1:
                ids = marks.add([p + o * 0.016 + Vector((0, -0.065, 0)), p - o * 0.016 + Vector((0, -0.065, 0)), points[i + 1] - d * 0.05 + Vector((0, -0.065, 0))])
                marks.face(ids, "tick")
        for a, b in zip(rows, rows[1:]):
            for c in range(2):
                strands.face((a[c], b[c], b[c + 1], a[c + 1]), "moss" if k % 2 == 0 else "strand")
    strands.faced = True
    K.lathe(water, [(0.0, 0.0), (1.62, 0.0), (1.68, 0.03), (1.62, 0.06), (0.0, 0.06)], seg=36, mat="water", axis_matrix=Matrix.Translation((0.05, 0, -0.06)) @ Matrix.Diagonal((1, 0.62, 1, 1)))
    for r0, a0, a1 in ((1.42, 206, 258), (1.40, 288, 338), (0.92, 262, 318)):
        line = [(0.05 + math.cos(math.radians(lerp(a0, a1, k / 6))) * r0, math.sin(math.radians(lerp(a0, a1, k / 6))) * r0 * 0.62) for k in range(7)]
        G.lying(marks, [stroke(line, 0.045)], "ring", lambda x, y: 0.03)
    return t


def stonebloom_lichen():
    t = Thing("stonebloom-lichen", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("stone", "#8d8792", "#5a566c")
    tone("crust", "#dfe3d6", "#a3adac")
    tone("crust.gold", "#e6c25c", "#a98a56")
    flat("cup", "#8c9c8e")
    flat("cup.gold", "#9a6a34")
    stones, crust, marks = t.piece(sharp=18), t.piece(sharp=50), t.marks()
    # A grey crust that flowers over a flat broken stone, in rosettes with a raised frill.
    slab = [(-1.42, 0.10), (-1.10, 0.0), (0.98, 0.0), (1.40, 0.22), (1.30, 0.86), (0.86, 1.32), (0.30, 1.50), (-0.52, 1.36), (-1.20, 0.92)]
    m = Matrix.Rotation(math.radians(-24), 4, "X")
    im = K.IM("stone")
    K.slab(im, slab, 0.62, 0.13, mat="stone", y=0.31)
    stones.merge(im, m)
    rnd = random.Random(8)
    for x, z, r, mat in ((-0.62, 0.72, 0.46, "crust"), (0.30, 0.96, 0.40, "crust"), (0.72, 0.42, 0.36, "crust.gold"), (-0.02, 0.34, 0.28, "crust"),
            (-1.02, 0.34, 0.20, "crust.gold"), (0.98, 0.84, 0.19, "crust")):
        lobes = rnd.randint(6, 8)
        turn, other = rnd.random() * 6, rnd.random() * 6
        seg = lobes * 5

        def ring(q, y, wave=0.0):
            def out(a):
                # Round lobes with narrow bays between, no two alike.
                return r * q * (1 + wave * (abs(math.cos(lobes * a / 2 + turn)) ** 0.6 * 2 - 1.2) + 0.6 * wave * math.sin(2 * a + other) + 0.5 * wave * math.sin(3 * a + turn))
            return [m @ Vector((x + math.cos(a) * out(a), y, z + math.sin(a) * out(a))) for a in (-2 * math.pi * k / seg for k in range(seg))]
        G.stack(crust, [ring(1.0, 0.0, 0.10), ring(1.02, -0.06, 0.12), ring(0.90, -0.115, 0.10), ring(0.66, -0.05, 0.05)], [mat] * 3, end=mat)
        for k in range(7 if r > 0.3 else 4):
            b, size = turn + k * 2.4, r * (0.12 - 0.010 * k)
            q = r * 0.17 * math.sqrt(k) * 1.15
            ids = marks.add([m @ Vector((x + math.cos(b) * q + math.cos(a) * size, -0.075, z + math.sin(b) * q + math.sin(a) * size)) for a in (2 * math.pi * j / 9 for j in range(9))])
            marks.face(ids, "cup.gold" if mat == "crust.gold" else "cup")
    marks.faced = True
    return t


def ember_moss():
    t = Thing("ember-moss", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("rock", "#6a6270", "#403a50")
    tone("moss", "#d9603a", "#8c3444", glow=("#ff6a2a", 0.10))
    tone("tip", "#ffc24a", "#ff8a3a", glow=("#ff9a2a", 0.70))
    flat("crack", "#ff9a3a", glow=("#ff7a1a", 0.9))
    flat("heat", "#ffcf9a", glow=("#ff9a50", 0.3), airy=True)
    rocks, moss, tips, marks = t.piece(sharp=18), t.piece(), t.piece(), t.marks()
    # On a black volcanic rock like a small mountain, its stalks tipped with embers.
    G.rock(rocks, (0.0, 0.0, 0.62), (1.10, 0.80, 0.78), "rock", seed=11, rows=5, seg=8, rough=0.14, base=0.30)
    f = Flesh(melt=0.18)
    for x, y, z, r in ((-0.52, -0.22, 1.02, 0.34), (0.0, -0.18, 1.26, 0.36), (0.46, -0.20, 1.06, 0.32), (0.80, -0.30, 0.74, 0.24), (-0.86, -0.28, 0.68, 0.23)):
        f.bone((x, y, z), r)
    f.skin(moss, "moss", cell=0.115)
    rnd = random.Random(2)
    for x, y, z, a in ((-0.92, -0.35, 0.82, 128), (-0.66, -0.35, 1.22, 112), (-0.36, -0.35, 1.36, 102), (-0.06, -0.35, 1.52, 93), (0.24, -0.35, 1.50, 82),
            (0.52, -0.35, 1.30, 70), (0.80, -0.40, 0.92, 52), (-0.30, -0.52, 1.14, 104), (0.20, -0.52, 1.20, 84), (0.56, -0.50, 0.98, 66), (-0.70, -0.50, 0.88, 120)):
        a, long = math.radians(a), 0.30 + 0.10 * rnd.random()
        q = Vector((x + math.cos(a) * long, y - 0.08, z + math.sin(a) * long))
        K.tube(moss, [(x, y, z), tuple(q)], [0.040, 0.030], seg=5, mat="moss")
        G.ball(tips, q, 0.095, "tip", seg=9, rows=6)
    for points in ([(-0.72, 0.26), (-0.50, 0.44), (-0.34, 0.34), (-0.12, 0.62)], [(0.20, 0.20), (0.34, 0.46), (0.52, 0.36), (0.62, 0.52)]):
        G.facing(marks, [zig(points, 0.05)], "crack", y=-0.92)
    for x, z in ((-0.62, 1.78), (0.14, 2.02), (0.74, 1.74)):
        G.wisp(marks, [(x, z), (x + 0.10, z + 0.13), (x - 0.02, z + 0.27), (x + 0.08, z + 0.42)], 0.05, "heat", y=-0.3)
    return t


def gravecrown_moss():
    t = Thing("gravecrown-moss", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("stone", "#7d7a92", "#4a4766")
    tone("moss", "#d6eec8", "#8db8a8", glow=("#c8ffd0", 0.16))
    tone("steel", "#b9c2d6", "#70789c")
    tone("earth", "#5a4a52", "#3a3040")
    flat("carved", "#4c4866")
    flat("tick", "#8cb89a")
    flat("mote", "#e6ffe0", glow=("#c0ffc8", 0.9), airy=True)
    stones, moss, strands, marks = t.piece(sharp=30), t.piece(), t.piece(sharp=70), t.marks()
    # A soldier's gravestone, leaning a little; the moss lies on it like a crown.
    outline = [(-0.62, 0.0), (0.62, 0.0), (0.62, 1.16)] + [(0.62 * math.cos(a), 1.16 + 0.52 * math.sin(a)) for a in (math.pi * k / 12 for k in range(1, 12))] + [(-0.62, 1.16)]
    m = Matrix.Rotation(math.radians(-6), 4, "Y")
    im = K.IM("stone")
    K.slab(im, outline, 0.36, 0.06, mat="stone")
    stones.merge(im, m)
    K.lathe(stones, [(0.0, -0.12), (1.10, -0.10), (1.02, 0.02), (0.62, 0.13), (0.0, 0.18)], seg=22, mat="earth", axis_matrix=Matrix.Diagonal((1, 0.66, 1, 1)))
    # Two swords crossed, cut into it.
    for s in (-1, 1):
        def at(u, w):
            a = math.radians(90 + 34 * s)
            return (math.cos(a) * u - math.sin(a) * w, 0.66 + math.sin(a) * u + math.cos(a) * w)
        loops = [[at(-0.40, -0.035), at(0.36, -0.035), at(0.46, 0.0), at(0.36, 0.035), at(-0.40, 0.035)], [at(-0.27, -0.13), at(-0.20, -0.13), at(-0.20, 0.13), at(-0.27, 0.13)]]
        for loop in loops:
            ids = marks.add([m @ Vector((x, -0.186 - 0.002 * s, z)) for x, z in loop])
            a, b, c = (marks.v[i] for i in ids[:3])
            marks.face(ids if (b - a).cross(c - a).y < 0 else ids[::-1], "carved")
    marks.faced = True
    f = Flesh(melt=0.14)
    top = [(0.72 * math.cos(a), 1.18 + 0.60 * math.sin(a)) for a in (math.radians(lerp(-4, 184, k / 8)) for k in range(9))]
    for k, (x, z) in enumerate(top):
        p = m @ Vector((x, 0, z))
        f.bone((p.x, -0.06, p.z), 0.20 + 0.07 * math.sin(math.pi * k / 8) + 0.03 * (k % 2), flat=1.35)
    f.skin(moss, "moss", cell=0.105)
    tufted(f, marks, [(p.x, p.z) for p in (m @ Vector((0.72 * math.cos(math.radians(a)), 0, 1.10 + 0.62 * math.sin(math.radians(a)))) for a in (8, 38, 66, 94, 122, 150, 176))], "tick", 0.11, seed=3)
    # Points stand up from it as on a crown, and it hangs down at the sides.
    for a in (28, 59, 90, 121, 152):
        a = math.radians(a)
        p = m @ Vector((0.74 * math.cos(a), -0.05, 1.26 + 0.62 * math.sin(a)))
        blade(strands, p, m.to_3x3() @ Vector((math.cos(a) * 0.55, -0.05, 1)), (0, -1, 0.1), 0.46 if abs(math.cos(a)) < 0.1 else 0.38, 0.105, "moss", droop=0.1, steps=5, full=0.35, fold=-0.3)
    for x, long in ((-0.78, 0.62), (-0.60, 0.42), (0.60, 0.46), (0.80, 0.68)):
        blade(strands, m @ Vector((x, -0.22, 1.16)), (0.05 * (1 if x > 0 else -1), -0.05, -1), (0, -1, 0), long, 0.09, "moss", droop=0.1, steps=6, full=0.4, fold=-0.2)
    for x, z, r in ((-1.10, 1.52, 0.05), (1.02, 1.66, 0.06), (1.20, 0.92, 0.045), (-1.16, 0.80, 0.045)):
        G.facing(marks, [W.disc(x, z, r, 10)], "mote", y=-0.4)
    return t


def abyssal_thorn():
    t = Thing("abyssal-thorn", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("thorn", "#4a4258", "#25213a", shine=("#b79af0", 0.34, 0.6))
    tone("vine", "#5e4a5e", "#352c44")
    tone("rot", "#c25aff", "#8a36c8", glow=("#b040ff", 0.65))
    flat("vein", "#d28aff", glow=("#b040ff", 0.8))
    thorns, vines, rot, marks = t.piece(sharp=50), t.piece(), t.piece(), t.marks()
    stem = bent([(-1.55, 0.05, 0.62), (-0.95, 0.0, 0.20), (-0.20, 0.0, 0.12), (0.55, 0.05, 0.28), (1.10, 0.08, 0.12), (1.52, 0.10, -0.12)], 18)
    K.tube(vines, stem, [0.10 + 0.02 * math.sin(2.2 * k) for k in range(18)], seg=8, mat="vine")

    def thorn(points, r, seg=14):
        line = bent(points, 10)
        rings = []
        for i, p in enumerate(line):
            d = (line[min(i + 1, 9)] - line[max(i - 1, 0)]).normalized()
            o = Vector((d.z, 0, -d.x))
            w = r * (1 - i / 9) ** 0.85 + (0.30 * r * max(1 - i / 1.6, 0))
            rings.append([p + o * math.cos(a) * w + Vector((0, 1, 0)) * math.sin(a) * w * 0.66 for a in (2 * math.pi * k / seg for k in range(seg))])
        made = [thorns.add(q) for q in rings[:-1]]
        thorns.cap(list(reversed(made[0])), "thorn")
        for a, b in zip(made, made[1:]):
            thorns.bridge(a, b, "thorn")
        thorns.fan(made[-1], line[-1], "thorn")
        return line
    # One great hooked thorn, and small ones behind it.
    big = thorn([(-0.42, -0.02, 0.10), (-0.46, -0.06, 0.92), (0.10, -0.10, 1.62), (1.16, -0.16, 1.86)], 0.44, 18)
    thorn([(-1.10, 0.0, 0.26), (-1.24, -0.03, 0.66), (-1.04, -0.05, 1.06)], 0.17)
    thorn([(0.62, 0.02, 0.26), (0.66, -0.02, 0.62), (0.96, -0.05, 0.92)], 0.17)
    thorn([(1.12, 0.06, 0.12), (1.34, 0.02, 0.36), (1.68, 0.0, 0.42)], 0.13)
    thorn([(0.16, 0.0, 0.14), (0.12, -0.03, -0.12), (-0.08, -0.05, -0.34)], 0.13)
    G.drop(rot, big[-1] + Vector((-0.05, 0, 0.0)), 0.13, 0.42, "rot")
    for points in ([(-0.50, 0.44), (-0.40, 0.82), (-0.22, 1.12), (0.10, 1.42)], [(-0.40, 0.82), (-0.18, 0.92), (-0.08, 1.04)], [(-0.22, 1.12), (-0.24, 1.32)]):
        G.facing(marks, [stroke(points, 0.055)], "vein", y=-0.48)
    return t


def heartseed():
    t = Thing("heartseed", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("seed", "#b5503a", "#702c40")
    tone("root", "#8a6248", "#55404a")
    tone("leaf", "#8ed65a", "#3f9358")
    flat("vein", "#d8ff9a")
    flat("light", "#ffc9a0")
    flat("warm", "#ffb24a", glow=("#ff8a2a", 0.9))
    flat("beat", "#ffd08a", glow=("#ffa04a", 0.7), airy=True)
    seed, roots, leaves, marks = t.piece(), t.piece(), t.piece(sharp=70), t.marks()
    f = Flesh(melt=0.16)
    f.bone((-0.38, 0, 1.18), 0.46, (0.0, 0, 0.34), 0.15).bone((0.38, 0, 1.18), 0.46, (0.0, 0, 0.34), 0.15).bone((0, 0, 0.86), 0.44)
    f.skin(seed, "seed", cell=0.115)
    on = On(f)
    # Its light beats through the cracks in its skin.
    for points, wide in (([(0.02, 1.36), (-0.06, 1.08), (0.05, 0.84), (-0.03, 0.56), (0.02, 0.32)], 0.085), ([(-0.05, 1.08), (-0.30, 1.18), (-0.52, 1.10), (-0.66, 1.22)], 0.055),
            ([(0.05, 0.84), (0.30, 0.96), (0.46, 0.90), (0.64, 1.04)], 0.055), ([(-0.02, 0.62), (-0.20, 0.70), (-0.30, 0.66)], 0.04), ([(-0.30, 1.18), (-0.34, 1.36)], 0.035),
            ([(0.30, 0.96), (0.32, 1.18), (0.42, 1.30)], 0.038)):
        W.lay(marks, on, [stroke(points, wide)], "warm", 0.02)
    W.lay(marks, on, [stroke([(-0.74, 1.20), (-0.66, 1.42), (-0.48, 1.55)], 0.06)], "light", 0.02)
    # Roots hold it as in two hands.
    for s in (-1, 1):
        for a in ([(s * 0.05, 0.05, 0.12), (s * 0.50, -0.02, 0.24), (s * 0.90, -0.10, 0.62), (s * 0.98, -0.16, 1.05)],
                [(s * 0.05, 0.02, 0.10), (s * 0.40, -0.10, -0.06), (s * 0.95, -0.12, -0.02), (s * 1.24, -0.10, 0.22)]):
            line = bent(a, 9)
            K.tube(roots, line, [lerp(0.10, 0.018, k / 8) for k in range(9)], seg=7, mat="root")
    K.tube(leaves, bent([(0.0, 0, 1.32), (0.03, -0.02, 1.62), (0.0, -0.04, 1.86)], 5), [0.07, 0.055, 0.05, 0.045, 0.04], seg=7, mat="leaf")
    for s, long in ((-1, 0.78), (1, 0.66)):
        m = blade(leaves, (0.0, -0.04, 1.82), (s * 1.0, -0.3, 0.52), (0, -1, 0.5), long, long * 0.32, "leaf", droop=0.55, steps=9, full=0.45)
        rib(marks, m, "vein", 0.026)
    for s in (-1, 1):
        for r, wide in ((1.28, 0.055), (1.52, 0.045)):
            line = [(s * r * math.cos(math.radians(a)), 1.02 + r * 0.72 * math.sin(math.radians(a))) for a in (-4, 10, 24, 38)]
            G.facing(marks, [stroke(line, wide)], "beat", y=0.3)
    return t


MAKERS = {"frostpine-needle": frostpine_needle, "glowcap": glowcap, "stormcap": stormcap, "sunfruit": sunfruit, "jungle-orchid": jungle_orchid, "rime-lotus": rime_lotus,
          "cloudbreak-edelweiss": cloudbreak_edelweiss, "moonshade-lily": moonshade_lily, "clearwater-moss": clearwater_moss, "stonebloom-lichen": stonebloom_lichen,
          "ember-moss": ember_moss, "gravecrown-moss": gravecrown_moss, "abyssal-thorn": abyssal_thorn, "heartseed": heartseed}
RARITY = {"frostpine-needle": 1, "glowcap": 1, "stormcap": 1, "sunfruit": 1, "jungle-orchid": 1, "rime-lotus": 2, "cloudbreak-edelweiss": 3, "moonshade-lily": 3, "clearwater-moss": 0,
          "stonebloom-lichen": 0, "ember-moss": 1, "gravecrown-moss": 3, "abyssal-thorn": 2, "heartseed": 4}
POSES = {name: {"yaw": 0, "pitch": pitch} for name, pitch in {"frostpine-needle": 6, "glowcap": 4, "stormcap": -7, "sunfruit": 14, "jungle-orchid": 4, "rime-lotus": 26, "cloudbreak-edelweiss": 6,
                                                              "moonshade-lily": 4, "clearwater-moss": 18, "stonebloom-lichen": 12, "ember-moss": 10, "gravecrown-moss": 8,
                                                              "abyssal-thorn": 6, "heartseed": 6}.items()}
