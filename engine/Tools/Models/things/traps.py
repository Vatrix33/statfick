# The other traps (GM6 step C6). As the two in supplies.py they lie on the ground, open, seen from above, what sets them off in the
# middle; a common one is wood, rope and iron, a rarer one carries more magic on the same round ground.
import math

from mathutils import Matrix, Vector

import growths as G
import kit as W
from flesh import Flesh
from growths import bent
from kit import GOLD, IRON, Thing, lerp, star
from supplies import flat_marks

K = W.K
SCALE = 0.05


def about(im, count, make, turn=0.0):
    """The same piece `count` times round the middle: make(k) gives it for the direction +x."""
    for k in range(count):
        im.merge(make(k), Matrix.Rotation(turn + 2 * math.pi * k / count, 4, "Z"))


def piece(draw):
    im = K.IM("part")
    draw(im)
    return im


def tripwire():
    t = Thing("tripwire", SCALE)
    tone = t.tones.tone
    tone("wood", "#b07a4e", "#6e4a4c")
    tone("wood.cut", "#edcf9c", "#ae8a78")
    tone("wire", "#d9dee8", "#8a90a6")
    tone("rope", "#d8b070", "#94704e")
    tone("bell", "#f0c75e", "#a8703a", shine=("#fff3c2", 0.30, 0.7))
    tone("rag", "#d8503c", "#8c303c")
    stakes, wires, bells, rags = t.piece(sharp=40), t.piece(), t.piece(sharp=50), t.piece(sharp=70)
    # Two stakes driven in aslant, the wire tight between them, and the bell that tells.
    for s in (-1, 1):
        m = Matrix.Translation((s * 1.42, 0.10 * s, 0.0)) @ Matrix.Rotation(math.radians(17 * s), 4, "Y")
        K.lathe(stakes, [(0.0, -0.10), (0.15, 0.0), (0.17, 0.5), (0.16, 1.24), (0.19, 1.30), (0.19, 1.40), (0.0, 1.43)], seg=9, axis_matrix=m, mats=["wood"] * 4 + ["wood.cut"] * 2)
        for z in (0.78, 0.86, 0.94):
            W.hoop(wires, [m @ Vector((0.185 * math.cos(a), 0.185 * math.sin(a), z + 0.015 * math.sin(a))) for a in (2 * math.pi * k / 14 for k in range(14))], 0.050, "rope",
                    seg=6, up=m.to_3x3() @ Vector((0, 0, 1)))
        peg = [Vector((s * 1.62, 0.12 * s, 0.86)), Vector((s * 1.98, 0.30 * s, 0.02))]
        K.tube(wires, peg, 0.035, seg=6, mat="rope")
        K.tube(stakes, [peg[1] + Vector((s * -0.05, 0, 0.18)), peg[1] + Vector((s * 0.04, 0, -0.06))], [0.085, 0.03], seg=6, mat="wood")
    line = [Vector((lerp(-1.62, 1.62, u), lerp(-0.12, 0.12, u), 0.86 - 0.05 * math.sin(math.pi * u))) for u in (k / 8 for k in range(9))]
    K.tube(wires, line, 0.034, seg=6, mat="wire")
    m = Matrix.Translation((0.0, -0.02, 0.80)) @ Matrix.Rotation(math.radians(12), 4, "Y")
    K.lathe(bells, [(0.0, -0.16), (0.30, -0.20), (0.40, -0.56), (0.47, -0.62), (0.44, -0.66), (0.34, -0.60), (0.0, -0.52)], seg=22, mat="bell", axis_matrix=m)
    W.hoop(bells, [m @ Vector((0.10 * math.cos(a), 0, -0.10 + 0.10 * math.sin(a))) for a in (2 * math.pi * k / 14 for k in range(14))], 0.035, "bell", seg=6)
    W.bead(bells, tuple(m @ Vector((0, 0, -0.68))), 0.11, "wire")
    for x, a in ((-0.80, -100), (0.82, -82)):
        a = math.radians(a)
        G.blade(rags, (x, -0.03, 0.84), (math.cos(a), -0.06, math.sin(a)), (0, -1, 0), 0.52, 0.13, "rag", droop=0.4, steps=5, full=0.45, power=0.5)
    return t


def sentry_trap():
    t = Thing("sentry-trap", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("wood", "#b8824f", "#744c4c")
    tone("point", "#f2dcae", "#b0907e")
    tone("rope", "#d9b878", "#94744e")
    tone("plate", "#4f86b8", "#34537e")
    t.metal(IRON)
    flat("sign", "#ffe9b8")
    stakes, ropes, plate, marks = t.piece(sharp=40), t.piece(), t.piece(sharp=30), t.marks()
    # A ring of sharpened stakes, all pointing outward from whoever stands in it.
    seg = 8

    def stake(k):
        def draw(im):
            long = 1.10 if k % 2 == 0 else 0.98
            up = math.radians(38 if k % 2 == 0 else 30)
            d = Vector((math.cos(up), 0, math.sin(up)))
            foot = Vector((0.78, 0, 0.04))
            m = Matrix.Translation(foot) @ d.to_track_quat("Z", "Y").to_matrix().to_4x4()
            K.lathe(im, [(0.0, -0.06), (0.125, 0.0), (0.135, long * 0.70), (0.0, long)], seg=seg, axis_matrix=m, mats=["wood", "wood", "point"])
            prop = [foot + d * long * 0.50 + Vector((0, 0, -0.10)), Vector((foot.x + d.x * long * 0.50 + 0.02, 0, -0.02))]
            K.tube(im, prop, 0.06, seg=6, mat="wood")
        return piece(draw)
    about(stakes, 12, stake, turn=math.pi / 12)
    for r, z in ((0.96, 0.27), (0.98, 0.17)):
        W.hoop(ropes, [(r * math.cos(2 * math.pi * k / 48), r * math.sin(2 * math.pi * k / 48), z + 0.02 * math.sin(2 * math.pi * k / 48 * 12)) for k in range(48)], 0.055, "rope", seg=6, up=(0, 0, 1))
    K.lathe(plate, [(0.0, 0.0), (0.62, 0.0), (0.62, 0.10), (0.52, 0.14)], seg=32, mat=IRON)
    K.lathe(plate, [(0.52, 0.12), (0.50, 0.17), (0.0, 0.19)], seg=32, mat="plate")
    # A shield: it is for guarding.
    shield = [(-0.24, 0.24), (0.0, 0.30), (0.24, 0.24), (0.24, 0.0), (0.14, -0.20), (0.0, -0.32), (-0.14, -0.20), (-0.24, 0.0)]
    flat_marks(marks, [shield], "sign", lambda x, y: Vector((x, y * 1.12, 0.205)))
    return t


def smoke_trap():
    t = Thing("smoke-trap", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("clay", "#c2714a", "#7a4048")
    tone("clay.dark", "#8a4c42", "#573440")
    tone("hole", "#40303c", "#2c2232")
    tone("fuse", "#e8d5a4", "#a08a7c")
    tone("smoke", "#cfd3e2", "#8f94b4")
    tone("smoke.dark", "#a6abc6", "#70749a")
    flat("spark", "#fff0a0", glow=("#ffc03a", 0.95), airy=True)
    t.metal(IRON)
    pot, iron, smoke, dark, marks = t.piece(sharp=40), t.piece(sharp=40), t.piece(), t.piece(), t.marks()
    # A squat pot with holes round its shoulder, sunk in an iron ring; the smoke is already coming.
    K.lathe(iron, [(0.0, 0.0), (1.20, 0.0), (1.30, 0.06), (1.28, 0.16), (1.04, 0.20), (0.0, 0.20)], seg=40, mat=IRON)
    body = [(0.0, 0.16), (0.78, 0.18), (0.98, 0.42), (0.98, 0.66), (0.78, 0.96), (0.50, 1.10), (0.42, 1.14), (0.44, 1.24), (0.32, 1.26), (0.28, 1.14), (0.0, 1.10)]
    K.lathe(pot, body, seg=30, axis_matrix=None, mats=["clay.dark", "clay.dark", "clay", "clay", "clay", "clay.dark", "clay.dark", "clay.dark", "hole", "hole"])
    for k in range(9):
        a = math.radians(-90 + 40 * k)
        n = Vector((math.cos(a) * 0.80, math.sin(a) * 0.80, 0.55)).normalized()
        c = Vector((math.cos(a) * 0.895, math.sin(a) * 0.895, 0.82))
        u = Vector((-math.sin(a), math.cos(a), 0))
        v = n.cross(u)
        for r, mat, lift in ((0.150, "clay.dark", 0.015), (0.105, "hole", 0.03)):
            K.lathe(pot, [(r, -0.02), (r, lift), (0.0, lift)], seg=12, mat=mat, axis_matrix=Matrix((( u.x, v.x, n.x, c.x), (u.y, v.y, n.y, c.y), (u.z, v.z, n.z, c.z), (0, 0, 0, 1))))
    f = Flesh(melt=0.16)
    for x, y, z, r in ((0.02, 0.0, 1.42, 0.30), (-0.20, 0.05, 1.76, 0.36), (0.24, 0.05, 1.92, 0.40), (-0.10, 0.1, 2.24, 0.38), (0.56, 0.08, 2.22, 0.26), (-0.56, 0.06, 2.10, 0.26)):
        f.bone((x, y, z), r)
    f.skin(smoke, "smoke", cell=0.125)
    for s in (-1, 1):
        g = Flesh(melt=0.13)
        g.bone((s * 1.04, -0.14, 0.98), 0.17).bone((s * 1.24, -0.12, 1.18), 0.24).bone((s * 1.48, -0.08, 1.38), 0.20).bone((s * 1.26, -0.06, 1.48), 0.17)
        g.skin(dark, "smoke.dark", cell=0.115)
    # Its fuse has caught.
    line = bent([(0.42, -1.12, 0.20), (0.74, -1.24, 0.12), (1.06, -1.20, 0.14), (1.32, -1.06, 0.26)], 9)
    K.tube(iron, [Vector((0.30, -0.86, 0.34))] + line, 0.045, seg=6, mat="fuse")
    p = line[-1]
    G.facing(marks, [star(p.x + 0.05, p.z + 0.06, 0.24, inner=0.42, points=7)], "spark", y=p.y - 0.1)
    return t


def spell_rune_trap():
    t = Thing("spell-rune-trap", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("stone", "#8f8ba6", "#585474")
    tone("stone.top", "#6d6888", "#45415f")
    tone("mirror", "#d8f0ff", "#8fb4e4", shine=("#ffffff", 0.28, 0.5), glow=("#a8d8ff", 0.12))
    t.metal(W.SILVER)
    flat("rune", "#ff9ae8", glow=("#ff5ad8", 0.8))
    flat("rune.in", "#ffe0f8", glow=("#ff9aec", 0.9))
    stone, mirror, marks = t.piece(sharp=20), t.piece(sharp=14), t.marks()
    # A slab with eight sides, its runes alight; what is cast at it strikes the mirror in the middle and goes back.
    ring = lambda r, z, turn=0.5: [Vector((math.cos(a) * r, math.sin(a) * r, z)) for a in (2 * math.pi * (k + turn) / 8 for k in range(8))]
    G.stack(stone, [ring(1.40, 0.0), ring(1.52, 0.06), ring(1.52, 0.22), ring(1.42, 0.30), ring(1.18, 0.30), ring(1.10, 0.24)], ["stone", "stone", "stone", "stone", "stone.top"], "stone", "stone.top")
    for k in range(8):
        a = 2 * math.pi * k / 8 + math.pi / 2
        c, s = math.cos(a), math.sin(a)
        glyphs = ([[(-0.10, -0.12), (0.0, 0.13), (0.10, -0.12), (0.045, -0.12), (0.0, 0.0), (-0.045, -0.12)]], [[(-0.025, -0.13), (0.025, -0.13), (0.025, 0.13), (-0.025, 0.13)],
                [(-0.11, 0.0), (-0.055, 0.0), (-0.055, 0.10), (-0.11, 0.10)], [(0.055, -0.10), (0.11, -0.10), (0.11, 0.0), (0.055, 0.0)]],
                  [W.disc(0, 0, 0.115, 16), W.disc(0, 0, 0.060, 16)], [[(-0.11, 0.10), (0.11, 0.10), (0.11, 0.05), (0.03, 0.05), (0.03, -0.12), (-0.03, -0.12), (-0.03, 0.05), (-0.11, 0.05)]])[k % 4]
        flat_marks(marks, glyphs, "rune", lambda x, y, c=c, s=s: Vector((c * (1.245 + y * 0.9) + s * x, s * (1.245 + y * 0.9) - c * x, 0.315)))
    flat_marks(marks, [W.disc(0, 0, 0.98, 40), W.disc(0, 0, 0.90, 40)], "rune", lambda x, y: Vector((x, y, 0.258)))
    # Three arrows that turn back on themselves.
    for k in range(3):
        turn = 2 * math.pi * k / 3 + 0.5
        q = 0.74
        arc = [(q, math.radians(a)) for a in range(0, 71, 10)]
        band = [((r + 0.045) * math.cos(a + turn), (r + 0.045) * math.sin(a + turn)) for r, a in arc] + [((r - 0.045) * math.cos(a + turn), (r - 0.045) * math.sin(a + turn)) for r, a in reversed(arc)]
        head = [(r * math.cos(a + turn), r * math.sin(a + turn)) for r, a in ((q + 0.17, math.radians(68)), (q - 0.17, math.radians(68)), (q - 0.02, math.radians(94)))]
        flat_marks(marks, [band], "rune.in", lambda x, y: Vector((x, y, 0.262)))
        flat_marks(marks, [head], "rune.in", lambda x, y: Vector((x, y, 0.264)))
    K.lathe(mirror, [(0.46, 0.22), (0.50, 0.34), (0.40, 0.40), (0.34, 0.36)], seg=8, mat=W.SILVER)
    K.gem(mirror, (0, 0, 0.62), 0.42, 8, "mirror", height=0.62, table=0.42)
    return t


def frost_glyph():
    t = Thing("frost-glyph", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("ice", "#bfe6f8", "#74a6d8", glow=("#9fdcff", 0.12))
    tone("ice.top", "#8cc6ea", "#5488c0", glow=("#7fcaff", 0.10))
    tone("shard", "#e6f8ff", "#94c0ea", glow=("#bfeaff", 0.18))
    tone("heart", "#ffffff", "#c8f0ff", glow=("#b0ecff", 0.7))
    flat("glyph", "#ffffff", glow=("#bfeeff", 0.85))
    flat("mote", "#f0fbff", glow=("#bfe8ff", 0.6), airy=True)
    ice, shards, heart, marks = t.piece(sharp=20), t.piece(sharp=16), t.piece(sharp=14), t.marks()
    # Six-armed as a snowflake is: the ice itself has the shape, and the sign lies on it.
    outline = []
    for k in range(6):
        a = math.pi / 3 * k + math.pi / 6
        for r, off in ((0.62, -30), (0.98, -17), (1.06, -20), (1.12, -12), (1.40, -9), (1.62, 0), (1.40, 9), (1.12, 12), (1.06, 20), (0.98, 17)):
            b = a + math.radians(off)
            outline.append((math.cos(b) * r, math.sin(b) * r))
    ring = lambda q, z: [Vector((x * q, y * q, z)) for x, y in outline]
    G.stack(ice, [ring(0.98, 0.0), ring(1.0, 0.06), ring(1.0, 0.13), ring(0.93, 0.19)], ["ice", "ice", "ice"], "ice", None)
    top = ice.add(ring(0.93, 0.19))
    middle = ice.add([Vector((0, 0, 0.19))])[0]
    for k in range(len(outline)):
        ice.face((top[k], top[(k + 1) % len(outline)], middle), "ice.top")
    for k in range(6):
        a = math.pi / 3 * k + math.pi / 6
        c, s = math.cos(a), math.sin(a)
        arm = [[(0.30, -0.035), (1.42, -0.022), (1.42, 0.022), (0.30, 0.035)]]
        for q, long in ((0.72, 0.26), (1.02, 0.20)):
            for side in (-1, 1):
                x0, y0 = q, 0.0
                x1, y1 = q + long * math.cos(math.radians(52)), side * long * math.sin(math.radians(52))
                ox, oy = -side * 0.030 * math.sin(math.radians(52)), 0.030 * math.cos(math.radians(52))
                arm.append([(x0 + ox, y0 + oy), (x1 + ox, y1 + oy), (x1 - ox, y1 - oy), (x0 - ox, y0 - oy)])
        for i, loop in enumerate(arm):
            flat_marks(marks, [loop], "glyph", lambda x, y, c=c, s=s, i=i: Vector((c * x - s * y, s * x + c * y, 0.205 + 0.002 * i)))
        # Ice stands up between the arms.
        b = a + math.pi / 6
        d = Vector((math.cos(b), math.sin(b), 0))
        G.shard(shards, d * 0.78 + Vector((0, 0, 0.02)), d * 1.08 + Vector((0, 0, 0.74)), 0.15, "shard", sides=5, waist=0.45, turn=k)
        o = Vector((-d.y, d.x, 0))
        G.shard(shards, d * 0.80 + o * 0.16 + Vector((0, 0, 0.02)), d * 1.16 + o * 0.30 + Vector((0, 0, 0.40)), 0.10, "shard", sides=5, waist=0.45, turn=k)
    K.gem(heart, (0, 0, 0.50), 0.30, 6, "heart", height=0.9, table=0.3)
    for x, z, r in ((-0.98, 1.42, 0.12), (0.92, 1.56, 0.15), (0.16, 1.44, 0.09)):
        for q in (0, 1):
            G.facing(marks, [star(x, z, r, inner=0.30, points=3, turn=math.pi / 2 + math.pi * q)], "mote", y=-0.2 - 0.01 * q)
    return t


def weighted_net():
    t = Thing("weighted-net", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("rope", "#e6cf9a", "#9c7c6c")
    tone("knot", "#ffd86a", "#c98a3a", glow=("#ffc03a", 0.30))
    tone("weight", "#6e7088", "#434462", shine=("#c8cce4", 0.32, 0.7))
    t.metal(GOLD)
    flat("spark", "#fff6b0", glow=("#ffe05a", 0.95), airy=True)
    ropes, knots, weights, marks = t.piece(), t.piece(), t.piece(), t.marks()
    arms, rings = 10, (0.42, 0.78, 1.12, 1.44)

    def at(r, a):
        """The net's cloth: humped over the ground, its edge drawn in between the weights."""
        a = float(a)
        dip = 0.12 * (r / 1.44) ** 2 * (1 - math.cos(2 * math.pi * a)) / 2
        q = r * (1 - dip)
        b = 2 * math.pi * a / arms - math.pi / 2
        return Vector((math.cos(b) * q * 1.16, math.sin(b) * q * 1.0, 0.10 + 0.52 * (1 - min(q / 1.44, 1.0) ** 1.6)))
    # Slanting meshes: every rope runs from a knot of one ring to the next ring's, half a step on.
    for i, (r0, r1) in enumerate(zip((0.42,) + rings[1:], rings[1:])):
        for k in range(arms):
            for s in (-0.5, 0.5):
                a0, a1 = k + 0.5 * (i % 2), k + 0.5 * (i % 2) + s
                p, q = at(r0, a0), at(r1, a1)
                K.tube(ropes, [p, (p + q) / 2 + Vector((0, 0, -0.025)), q], 0.038, seg=5, mat="rope", caps=False)
    n = arms * 2
    edge = [at(1.44, k / 2 + 0.0) for k in range(n)]
    W.hoop(ropes, [edge[k // 3].lerp(edge[(k // 3 + 1) % n], (k % 3) / 3) for k in range(n * 3)], 0.052, "rope", seg=6, up=(0, 0, 1))
    for i, r in enumerate(rings[:-1]):
        for k in range(arms):
            G.ball(knots, at(r, k + 0.5 * (i % 2)), 0.070, "knot", seg=8, rows=5)
    # Balls of lead on golden rings at its rim.
    half = 0.5 * ((len(rings) - 2) % 2) + 0.5
    for k in range(arms):
        p = at(1.44, k + half)
        d = Vector((p.x, p.y, 0)).normalized()
        c = p + d * 0.20 + Vector((0, 0, 0.06))
        G.ball(weights, c, 0.175, "weight", seg=14, rows=8)
        W.hoop(weights, [p + d * 0.02 + Vector((0, 0, 0.03)) + (d * math.cos(a) + Vector((0, 0, 1)) * math.sin(a)) * 0.085 for a in (2 * math.pi * j / 10 for j in range(10))], 0.030, GOLD, seg=5)
    # In the middle the ring it is thrown by, and what stuns.
    K.torus(weights, 0.40, 0.075, GOLD, seg=28, around=8, matrix=Matrix.Translation((0, 0, 0.60)))
    K.gem(knots, (0, 0, 0.66), 0.26, 6, "knot", height=0.7, table=0.45)
    for x, z, r in ((-0.62, 1.16, 0.14), (0.60, 1.24, 0.17), (0.02, 1.52, 0.11)):
        G.facing(marks, [star(x, z, r, inner=0.40, points=5, turn=math.pi / 2)], "spark", y=-0.3)
    return t


MAKERS = {"tripwire": tripwire, "sentry-trap": sentry_trap, "smoke-trap": smoke_trap, "spell-rune-trap": spell_rune_trap, "frost-glyph": frost_glyph, "weighted-net": weighted_net}
RARITY = {"tripwire": 0, "sentry-trap": 0, "smoke-trap": 1, "spell-rune-trap": 1, "frost-glyph": 2, "weighted-net": 3}
POSES = {"tripwire": {"yaw": -10, "pitch": 24}, "sentry-trap": {"yaw": 0, "pitch": 38}, "smoke-trap": {"yaw": 0, "pitch": 22}, "spell-rune-trap": {"yaw": 0, "pitch": 40},
        "frost-glyph": {"yaw": 0, "pitch": 40},
         "weighted-net": {"yaw": 0, "pitch": 40}}
