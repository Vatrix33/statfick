# Traps (GM6 step C6) and Camping Supplies (C4's list), the samples. A trap lies on the ground, open, seen from above, its
# trigger in the middle: that is what tells it from everything else in a pack. A common one is iron and springs, a legendary one
# a thing of magic on the same round plate.
import math

from mathutils import Matrix, Vector

import kit as W
from kit import GOLD, SILVER, IRON, Thing, bright, lerp, mix, shade, star, stroke

K = W.K
SCALE = 0.05
RARITY = {"spring-trap": 0, "gravity-well": 4, "camping-supplies": 0}
POSES = {"spring-trap": {"yaw": -14, "pitch": 40}, "gravity-well": {"yaw": 0, "pitch": 24}, "camping-supplies": {"yaw": -16, "pitch": 14}}


def flat_marks(im, loops, mat, place, fine=0.12):
    """A flat shape laid where `place(x, y)` says."""
    points, faces = W.sheet(loops, fine)
    ids = im.add([place(x, y) for x, y in points])
    for f in faces:
        im.face([ids[i] for i in f], mat)


def box(im, size, mat, matrix, bevel=0.03):
    """A box with softened edges about the matrix's origin."""
    x, y, z = (v / 2 for v in size)
    b = min(bevel, x * 0.9, y * 0.9, z * 0.9)
    outline = K.rounded([(-x, -y), (x, -y), (x, y), (-x, y)], b, 2)
    small = [(px * (x - b) / x, py * (y - b) / y) for px, py in outline]
    rings = [[matrix @ Vector((px, py, h)) for px, py in shape] for shape, h in ((small, -z), (outline, -z + b), (outline, z - b), (small, z))]
    K.loft(im, rings, mat=mat, cap_start=mat, cap_end=mat)


def spring_trap():
    t = Thing("spring-trap", SCALE)
    tone = t.tones.tone
    tone("iron", "#9aa0ac", "#5b6072", shine=("#f0f4fa", 0.32, 0.85))
    tone("iron.dark", "#6c7080", "#434558", shine=("#c8cedb", 0.34, 0.85))
    tone("tooth", "#e4e8ee", "#8f96aa", shine=("#ffffff", 0.3, 0.8))
    tone("rust", "#b8663c", "#7a3c38")
    tone("plate", "#c8503c", "#84303c")
    t.tones.flat("sign", "#ffe2b0")
    frame, jaws, springs, plate, chain, marks = t.piece(), t.piece(), t.piece(sharp=30), t.piece(sharp=30), t.piece(), t.marks()
    wide, deep = 1.10, 1.0
    # The base: a hoop on the ground and the bar the springs sit on.
    W.hoop(frame, [(wide * 0.90 * math.cos(2 * math.pi * k / 48), deep * 0.90 * math.sin(2 * math.pi * k / 48), 0.06) for k in range(48)], 0.075, "iron.dark", up=(0, 0, 1))
    box(frame, (3.1, 0.26, 0.09), "iron.dark", Matrix.Translation((0, 0, 0.05)))
    box(frame, (0.24, 1.8, 0.08), "iron.dark", Matrix.Translation((0, 0, 0.05)))
    # The jaws, open wide: half a hoop each, hinged at the springs, their teeth standing up.
    for side in (-1, 1):
        lift = math.radians(15)

        def on(a, r=1.0, up=0.0):
            x, y = wide * 1.10 * math.cos(a) * r, deep * 1.16 * math.sin(a) * r
            return Vector((x, side * (y * math.cos(lift) - up * math.sin(lift)), 0.16 + y * math.sin(lift) + up * math.cos(lift)))
        line = [on(math.pi * k / 40) for k in range(41)]
        rings = []
        for i, p in enumerate(line):
            d = (line[min(i + 1, 40)] - line[max(i - 1, 0)]).normalized()
            up = (on(math.pi * i / 40, up=1.0) - p).normalized()
            out = d.cross(up)
            rings.append([p + out * a * 0.085 + up * b * 0.135 for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
        K.loft(jaws, rings, mat="iron", cap_start="iron", cap_end="iron")
        for k in range(9):
            a = math.pi * (k + 1) / 10
            foot = on(a, up=0.10)
            up = (on(a, up=1.0) - on(a)).normalized()
            d = (on(a + 0.05) - on(a - 0.05)).normalized()
            out = d.cross(up)
            long = 0.50 if k % 2 == 0 else 0.42
            ring = jaws.add([foot + d * x + out * y for x, y in ((-0.135, -0.07), (0.135, -0.07), (0.135, 0.07), (-0.135, 0.07))])
            tip = foot + up * long - (on(a, 1.0) - on(a, 0.82)) * 0.5
            jaws.fan(ring, tip, "tooth")
    # The leaf springs at its two ends: a bent loop of steel each, its eye round the jaws' ends.
    for side in (-1, 1):
        upper = K.curve_points([(1.02, 0.36), (1.32, 0.48), (1.60, 0.40), (1.78, 0.20), (1.64, 0.06), (1.30, 0.03)], 25)
        rings = []
        for i, (x, z) in enumerate(upper):
            half = 0.30 - 0.10 * abs(i / 24 - 0.4)
            (x0, z0), (x1, z1) = upper[max(i - 1, 0)], upper[min(i + 1, 24)]
            n = Vector((-(z1 - z0), 0, x1 - x0)).normalized() * 0.040
            p = Vector((x, 0, z))
            ring = [p + Vector((0, y, 0)) + n * s for y, s in ((-half, -1), (half, -1), (half, 1), (-half, 1))]
            rings.append([Vector((q.x * side, q.y, q.z)) for q in ring])
        K.loft(springs, rings, mat="iron", cap_start="iron", cap_end="iron")
        W.hoop(springs, [(side * (1.10 + 0.0), 0.24 * math.cos(2 * math.pi * k / 20), 0.30 + 0.20 * math.sin(2 * math.pi * k / 20)) for k in range(20)], 0.055, "rust", up=(1, 0, 0))
    # The plate in the middle that springs it: red, with a mark that says so without the colour.
    K.lathe(plate, [(0.0, 0.10), (0.50, 0.10), (0.55, 0.16), (0.50, 0.23), (0.0, 0.25)], seg=36, mat="plate")
    K.lathe(plate, [(0.55, 0.09), (0.64, 0.10), (0.64, 0.17), (0.55, 0.19)], seg=36, mat="iron")
    flat_marks(marks, [W.disc(0, 0, 0.33, 28), W.disc(0, 0, 0.235, 28)], "sign", lambda x, y: Vector((x, y, 0.256)))
    flat_marks(marks, [W.disc(0, 0, 0.11, 16)], "sign", lambda x, y: Vector((x, y, 0.258)))
    # Its chain, and the ring to stake it by.
    links = [(-0.62, -1.12), (-0.84, -1.30), (-1.10, -1.38), (-1.38, -1.34), (-1.64, -1.20)]
    for k, (x, y) in enumerate(links):
        x1, y1 = links[min(k + 1, 4)]
        x0, y0 = links[max(k - 1, 0)]
        d = Vector((x1 - x0, y1 - y0, 0)).normalized()
        s = Vector((-d.y, d.x, 0)) if k % 2 == 0 else Vector((0, 0, 1))
        W.hoop(chain, [Vector((x, y, 0.10)) + d * 0.20 * math.cos(2 * math.pi * i / 18) + s * 0.115 * math.sin(2 * math.pi * i / 18) for i in range(18)], 0.042, "iron.dark", up=d.cross(s))
    W.hoop(chain, [(-1.88 + 0.21 * math.cos(2 * math.pi * i / 28), -1.02 + 0.21 * math.sin(2 * math.pi * i / 28), 0.07) for i in range(28)], 0.055, "rust", up=(0, 0, 1))
    return t


def gravity_well():
    t = Thing("gravity-well", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    t.metal(GOLD)
    tone("slab", "#4a4468", "#2c2846", shine=("#b8b0e8", 0.36, 0.8))
    tone("slab.top", "#3a3458", "#241f3c")
    tone("void", "#1a1230", "#0c0818")
    flat("rim", "#c9a6ff", glow=("#9a5cff", 0.9))
    flat("disk.0", "#fff4d8", glow=("#ffd9a0", 0.9))
    flat("disk.1", "#ffb85c", glow=("#ff9a3c", 0.7))
    flat("disk.2", "#e0649c", glow=("#d04c9c", 0.5))
    flat("disk.3", "#8a54dc", glow=("#7a3ce0", 0.45))
    flat("rune", "#d8b6ff", glow=("#a86cff", 0.8))
    tone("stone", "#8d87a8", "#565078")
    base, gold, stones, core, marks = t.piece(sharp=30), t.piece(), t.piece(sharp=10), t.piece(), t.marks()
    # The round plate on the ground, as every trap's, with the runes that feed it.
    K.lathe(base, [(0.0, 0.0), (1.38, 0.0), (1.50, 0.08), (1.44, 0.20), (1.20, 0.24)], seg=60, mat="slab")
    K.lathe(base, [(1.20, 0.24), (1.10, 0.18), (0.0, 0.14)], seg=60, mat="slab.top")
    K.torus(gold, 1.45, 0.070, GOLD, seg=60, around=10, matrix=Matrix.Translation((0, 0, 0.17)))
    K.torus(gold, 1.12, 0.045, GOLD, seg=60, around=8, matrix=Matrix.Translation((0, 0, 0.20)))
    for k in range(12):
        a = 2 * math.pi * k / 12
        c, s = math.cos(a), math.sin(a)
        sign = [star(0, 0, 0.095, 0.35)] if k % 3 == 0 else [[(-0.035, -0.09), (0.035, -0.09), (0.035, 0.09), (-0.035, 0.09)]] if k % 3 == 1 else [W.disc(0, 0, 0.055, 12)]
        flat_marks(marks, sign, "rune", lambda x, y, c=c, s=s: Vector((c * (1.285 + y) - s * x, s * (1.285 + y) + c * x, 0.238 + 0.0)))
    # Three claws of gold that hold nothing: what they guard hangs between them.
    for k in range(3):
        a = 2 * math.pi * k / 3 + math.pi / 2
        c, s = math.cos(a), math.sin(a)
        line = K.curve_points([(1.42, 0.14), (1.62, 0.46), (1.56, 0.86), (1.28, 1.16)], 15)
        K.tube(gold, [(c * r, s * r, z) for r, z in line], [lerp(0.13, 0.012, (i / 14) ** 1.4) for i in range(15)], seg=12, mat=GOLD)
        K.bead(gold, (c * 1.45, s * 1.45, 0.20), 0.17, GOLD, seg=16)
    # The well: a ball that gives no light back, its rim of bent light, and what falls into it, round and round.
    middle = Vector((0, 0, 1.30))
    r = 0.62
    K.lathe(core, [(math.sin(math.pi * k / 24) * r if 0 < k < 24 else 0.0, -math.cos(math.pi * k / 24) * r) for k in range(25)], seg=48, mat="void", axis_matrix=Matrix.Translation(middle))
    # The light bent round it: a ring that always faces the viewer's side, a little behind the ball's middle.
    ring = [[(math.cos(2 * math.pi * k / 64) * q, math.sin(2 * math.pi * k / 64) * q) for k in range(64)] for q in (r * 1.17, r * 0.90)]
    flat_marks(marks, ring, "rim", lambda x, z: middle + Vector((x, 0.10 - 0.10 * abs(x), z)), fine=0.3)
    tilt = Matrix.Translation(middle) @ Matrix.Rotation(math.radians(-15), 4, "Y") @ Matrix.Rotation(math.radians(-4), 4, "X")

    def arm(start, sweep, r0, r1, wide, mat, lift=0.0):
        """An arm of the whirl: from r0 in to r1 while it goes round by `sweep`."""
        n = 40
        inner, outer = [], []
        for k in range(n + 1):
            u = k / n
            a = math.radians(start + sweep * u)
            q = lerp(r0, r1, u ** 0.8)
            w = wide * math.sin(math.pi * min(max(u ** 0.8, 0.02), 0.985)) ** 0.7
            inner.append(tilt @ Vector(((q - w) * math.cos(a), (q - w) * math.sin(a), lift)))
            outer.append(tilt @ Vector(((q + w) * math.cos(a), (q + w) * math.sin(a), lift)))
        a, b = marks.add(inner), marks.add(outer)
        for k in range(n):
            marks.face((a[k], a[k + 1], b[k + 1], b[k]), mat)
    for k in range(3):
        arm(k * 120, 250, 1.74, 1.02, 0.085, "disk.3", -0.012)
        arm(k * 120 + 48, 240, 1.52, 0.92, 0.075, "disk.2", 0.0)
        arm(k * 120 + 90, 230, 1.26, 0.84, 0.070, "disk.1", 0.012)
    ids = [marks.add([tilt @ Vector((q * math.cos(2 * math.pi * k / 72), q * math.sin(2 * math.pi * k / 72), 0.02)) for k in range(72)]) for q in (0.72, 0.84)]
    for k in range(72):
        j = (k + 1) % 72
        marks.face((ids[0][k], ids[0][j], ids[1][j], ids[1][k]), "disk.0")
    # Stones it has lifted off the ground.
    for x, y, z, q, turn in ((-1.36, -0.50, 0.86, 0.150, 20), (1.42, -0.40, 1.92, 0.125, 65), (-0.98, 0.10, 2.10, 0.095, 40), (0.94, -0.92, 0.72, 0.100, 10), (1.66, 0.0, 1.10, 0.075, 80)):
        m = Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(turn), 4, "Y") @ Matrix.Rotation(math.radians(turn * 1.7), 4, "Z")
        K.lathe(stones, [(0.0, -q * 1.1), (q * 0.8, -q * 0.6), (q, q * 0.2), (q * 0.55, q * 0.9), (0.0, q)], seg=6, mat="stone", axis_matrix=m)
    return t


def camping_supplies():
    t = Thing("camping-supplies", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("canvas", "#c9a566", "#8c6650")
    tone("canvas.dark", "#a8804e", "#6e4e48")
    tone("leather", "#8f5b3d", "#5c3530")
    tone("roll", "#5f8fb0", "#3b5a86")
    tone("roll.end", "#e2d3ae", "#ab9080")
    tone("stripe", "#e8dcc0", "#a99a9c")
    t.metal(GOLD)
    t.metal(IRON)
    tone("lamp", "#fff0a8", "#ffc85a", glow=("#ffb03c", 0.9))
    flat("flame", "#ffffff", glow=("#ffd070", 0.9))
    tone("tin", "#b9c0ca", "#74798c", shine=("#ffffff", 0.32, 0.8))
    flat("stitch", "#f2dfb4")
    sack, straps, roll, metal, lamp, marks = t.piece(sharp=50), t.piece(sharp=40), t.piece(sharp=50), t.piece(), t.piece(), t.marks()

    def section(w, d, z, power=3.6, y=0.0):
        out = []
        for k in range(48):
            a = 2 * math.pi * k / 48
            c, s = math.cos(a), math.sin(a)
            out.append(Vector((math.copysign(abs(c) ** (2 / power), c) * w, y + math.copysign(abs(s) ** (2 / power), s) * d, z)))
        return out
    # The sack, full to bursting, softly square.
    body = [(0.70, 0.40, 0.0), (0.92, 0.54, 0.05), (1.02, 0.62, 0.30), (1.04, 0.64, 0.66), (1.00, 0.60, 1.05), (0.92, 0.54, 1.36), (0.80, 0.46, 1.50), (0.40, 0.2, 1.55)]
    K.loft(sack, [section(w, d, z) for w, d, z in body], mat="canvas", cap_start="canvas", cap_end="canvas")
    # Its flap over the front, cut round at the corners.
    outline = [(-0.90, 1.44), (-0.95, 1.10), (-0.92, 0.86), (-0.74, 0.70), (0.74, 0.70), (0.92, 0.86), (0.95, 1.10), (0.90, 1.44)]

    def front(x, z, lift):
        zs = [(b[2], b[0], b[1]) for b in body]
        for (z0, w0, d0), (z1, w1, d1) in zip(zs, zs[1:]):
            if z0 <= z <= z1:
                u = (z - z0) / (z1 - z0)
                w, d = lerp(w0, w1, u), lerp(d0, d1, u)
                return Vector((x, -d * (1 - min(abs(x / w), 0.98) ** 3.6) ** (1 / 3.6) - lift, z))
        return Vector((x, -lift, z))

    class Front:
        @staticmethod
        def front(x, z, lift=0.0):
            return front(x, min(max(z, 0.02), 1.49), lift)
    rounded = K.rounded(outline, 0.10, 3)
    W.plate(sack, Front, [rounded], "canvas.dark", lift=0.055, side="canvas.dark", sink=0.03)
    # A pocket below, two straps with buckles over both.
    W.plate(sack, Front, [K.rounded([(-0.62, 0.12), (0.62, 0.12), (0.66, 0.54), (-0.66, 0.54)], 0.10, 3)], "canvas", lift=0.085, side="canvas.dark", sink=0.03)
    for x in (-0.42, 0.42):
        W.plate(straps, Front, [[(x - 0.095, 0.30), (x, 0.24), (x + 0.095, 0.30), (x + 0.095, 1.47), (x - 0.095, 1.47)]], "leather", lift=0.115, sink=0.03, fine=0.2)
        W.hoop(metal, [front(x + u * 0.155, 0.58 + v * 0.125, 0.135) for u, v in ((-1, -1), (0, -1), (1, -1), (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0))], 0.032, GOLD)
    for k in range(13):
        x = lerp(-0.80, 0.80, k / 12)
        if min(abs(x - 0.42), abs(x + 0.42)) > 0.13:
            W.lay(marks, Front, [[(x - 0.035, 0.765), (x + 0.035, 0.765), (x + 0.035, 0.787), (x - 0.035, 0.787)]], "stitch", lift=0.062, fine=1)
    # The blanket rolled up on top, wider than the sack, its ends a coil.
    lie = Matrix.Translation((0, -0.04, 1.80)) @ Matrix.Rotation(math.radians(90), 4, "Y")
    q = 0.35
    K.lathe(roll, [(q * 0.90, -1.32), (q, -1.26), (q, 1.26), (q * 0.90, 1.32)], seg=40, mat="roll", axis_matrix=lie)
    for z0, z1 in ((-1.10, -0.98), (-0.90, -0.84), (0.84, 0.90), (0.98, 1.10)):
        K.lathe(roll, [(q - 0.01, z0), (q + 0.012, z0 + 0.01), (q + 0.012, z1 - 0.01), (q - 0.01, z1)], seg=40, mat="stripe", axis_matrix=lie)
    for s in (-1, 1):
        K.lathe(roll, [(0.0, s * 1.31), (q * 0.90, s * 1.32)], seg=40, mat="roll.end", axis_matrix=lie)
        line = [(math.cos(0.42 * k) * q * (0.10 + 0.72 * k / 40), math.sin(0.42 * k) * q * (0.10 + 0.72 * k / 40)) for k in range(41)]
        out = K.ribbon_outline(line, [0.020] * 41)
        points, faces = W.sheet([out], 1)
        ids = marks.add([lie @ Vector((x, y, s * 1.332)) for x, y in points])
        for f in faces:
            marks.face([ids[i] for i in (f if s > 0 else f[::-1])], "roll")
    for x in (-0.42, 0.42):
        W.hoop(straps, [lie @ Vector(((q + 0.025) * math.cos(2 * math.pi * k / 32), (q + 0.025) * math.sin(2 * math.pi * k / 32), x)) for k in range(32)], 0.055, "leather", up=(1, 0, 0))
    # A lantern, lit, hung on its right.
    m = Matrix.Translation((1.36, -0.34, 0.20))
    K.lathe(metal, [(0.0, 0.0), (0.25, 0.0), (0.27, 0.05), (0.22, 0.12), (0.20, 0.14)], seg=28, mat=IRON, axis_matrix=m)
    K.lathe(lamp, [(0.19, 0.13), (0.25, 0.24), (0.25, 0.44), (0.19, 0.55)], seg=28, mat="lamp", axis_matrix=m)
    K.lathe(metal, [(0.20, 0.54), (0.26, 0.56), (0.25, 0.62), (0.12, 0.74), (0.07, 0.80), (0.0, 0.80)], seg=28, mat=IRON, axis_matrix=m)
    for k in range(4):
        a = math.pi / 4 + math.pi / 2 * k
        K.tube(metal, [m @ Vector((math.cos(a) * r, math.sin(a) * r, z)) for r, z in ((0.23, 0.08), (0.275, 0.24), (0.275, 0.44), (0.23, 0.60))], 0.020, seg=6, mat=IRON)
    W.hoop(metal, [m @ Vector((0.17 * math.cos(2 * math.pi * k / 24), 0, 0.94 + 0.17 * math.sin(2 * math.pi * k / 24))) for k in range(24)], 0.024, IRON)
    points, faces = W.sheet([[(0, 0.46), (0.05, 0.36), (0.055, 0.29), (0, 0.23), (-0.055, 0.29), (-0.05, 0.36)]], 1)
    ids = marks.add([m @ Vector((x, -0.262, z)) for x, z in points])
    for f in faces:
        marks.face([ids[i] for i in f], "flame")
    K.tube(straps, [(0.98, -0.30, 1.40), (1.20, -0.34, 1.38), (1.36, -0.34, 1.28)], [0.05, 0.045, 0.04], seg=8, mat="leather")
    # A pan on its left.
    p = Matrix.Translation((-1.20, -0.34, 0.62)) @ Matrix.Rotation(math.radians(-16), 4, "Z") @ Matrix.Rotation(math.radians(90), 4, "X")
    K.lathe(metal, [(0.0, 0.0), (0.38, 0.0), (0.44, 0.03), (0.47, 0.15), (0.43, 0.15), (0.39, 0.06), (0.0, 0.05)], seg=36, mat="tin", axis_matrix=p)
    K.tube(metal, [p @ Vector((0.0, 0.44, 0.10)), p @ Vector((0.0, 0.72, 0.13)), p @ Vector((0.0, 0.94, 0.12))], [0.05, 0.045, 0.06], seg=8, mat=IRON)
    return t


MAKERS = {"spring-trap": spring_trap, "gravity-well": gravity_well, "camping-supplies": camping_supplies}
NAMES = list(MAKERS)


def make(name):
    return MAKERS[name]()
