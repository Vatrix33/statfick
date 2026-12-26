# The things that stand and hang in the rooms (GM6 step C1), for the smithy and the six rooms after it: each function makes one as a
# kit.Shape at the origin, in metres, its foot (or the nail it hangs on) at z = 0, its front to the camera (-y). The room puts it in its
# place (kit.place). Materials are tones.M's.
import math

from mathutils import Matrix, Vector

import kit
from kit import Curve1, Shape, X, Y, Z, block, chain, ellipsoid, lathe, loft, place, plate, timber, tube
from tones import M, add


def box_ring(x0, x1, half_y, z, corner):
    """A rectangle's outline with cut corners, level at z."""
    c = corner
    return [(x0 + c, -half_y, z), (x1 - c, -half_y, z), (x1, -half_y + c, z), (x1, half_y - c, z), (x1 - c, half_y, z), (x0 + c, half_y, z),
            (x0, half_y - c, z), (x0, -half_y + c, z)]


def anvil(seed=0):
    """A smith's anvil on its stump, the horn to the left, its face at 0.84 m."""
    s = Shape("anvil", seed)
    lathe(s, [(0.265, 0.0), (0.285, 0.03), (0.262, 0.14), (0.255, 0.30), (0.262, 0.45), (0.258, 0.485), (0.245, 0.50)], mat=M.bark, seg=26, vary=0.02)
    s.part(0.0)
    top = s.add([(0.246 * math.cos(2 * math.pi * k / 26), 0.246 * math.sin(2 * math.pi * k / 26), 0.501) for k in range(26)])
    s.fan(top, (0, 0, 0.503), M.cut)
    for z in (0.10, 0.40):
        lathe(s, [(0.272, z - 0.022), (0.279, z - 0.018), (0.279, z + 0.018), (0.272, z + 0.022)], mat=M["iron-dark"], seg=26)
    base = 0.50
    # The body: a wide foot, a narrow waist, the long top.
    rows = [(-0.150, 0.150, 0.115, 0.000, 0.020), (-0.150, 0.150, 0.115, 0.045, 0.020), (-0.105, 0.105, 0.075, 0.075, 0.018),
            (-0.075, 0.080, 0.058, 0.130, 0.016), (-0.080, 0.090, 0.058, 0.175, 0.016), (-0.125, 0.150, 0.066, 0.215, 0.014),
            (-0.165, 0.250, 0.068, 0.245, 0.012), (-0.170, 0.290, 0.068, 0.262, 0.010), (-0.170, 0.290, 0.068, 0.322, 0.010)]
    loft(s, [box_ring(x0, x1, y, base + z, c) for x0, x1, y, z, c in rows], M.iron, tint=0.0)
    # Its face, polished by use, and the step before the horn.
    s.part(0.0)
    loft(s, [box_ring(-0.166, 0.286, 0.066, base + 0.322, 0.010), box_ring(-0.166, 0.286, 0.066, base + 0.336, 0.012)], M.steel, tint=-0.05)
    horn = Curve1([(0, 0.056), (0.35, 0.049), (0.7, 0.031), (0.92, 0.014), (1, 0.004)])
    points = [(-0.160 - 0.27 * t, 0, base + 0.318 - horn(t) * 0.92 + 0.012 * t * t) for t in (i / 12 for i in range(13))]
    tube(s, points, lambda t: horn(t), seg=16, mat=M.iron, rings=18, tint=0.05)
    for x, y in ((-0.13, -0.10), (0.13, -0.10)):
        lathe(s, [(0.010, 0), (0.012, 0.02), (0.006, 0.026)], place(x, y, base + 0.045), 8, M["iron-dark"])
    return s


def hammer(length=0.40, head=(0.150, 0.052, 0.056), metal=None, handle=None, seed=0):
    """A smith's hammer: the handle up +z from the hand's end at 0, its head across x at the top, the face toward -x."""
    s = Shape("hammer", seed)
    metal, handle = M.iron if metal is None else metal, M.wood if handle is None else handle
    size = Curve1([(0, 0.0165), (0.12, 0.0185), (0.35, 0.0150), (0.75, 0.0130), (1, 0.0145)])
    tube(s, [(0, 0, length * i / 6) for i in range(7)], lambda t: size(t), seg=10, mat=handle, rings=12, flat=0.8)
    long_, wide, high = head
    z = length - high * 0.25
    q = 0.010
    rows = []
    for x, k in ((-long_ * 0.50, 0.88), (-long_ * 0.47, 1.0), (-long_ * 0.24, 1.0), (-long_ * 0.17, 0.82), (long_ * 0.17, 0.82), (long_ * 0.26, 0.96),
                 (long_ * 0.52, 0.40)):
        w, h = wide / 2 * (k if x < long_ * 0.5 else 1.0), high / 2 * k
        rows.append([(x, -w + q, z - h), (x, w - q, z - h), (x, w, z - h + q * k), (x, w, z + h - q * k), (x, w - q, z + h), (x, -w + q, z + h),
                     (x, -w, z + h - q * k), (x, -w, z - h + q * k)])
    loft(s, rows, metal, tint=0.0)
    return s


def tongs(length=0.52, open_=0.10, jaws=0.16, seed=0, metal=None):
    """Smith's tongs hanging by their rivet, handles down: jaws up from 0, `open_` the handles' gap at the end."""
    s = Shape("tongs", seed)
    metal = M["iron-dark"] if metal is None else metal
    for side in (-1, 1):
        tube(s, [(side * open_ / 2, 0, -length), (side * open_ * 0.42, side * 0.004, -length * 0.6), (side * 0.014, side * 0.006, -0.06),
            (-side * 0.012, side * 0.006, 0.0),
                 (-side * 0.030, 0, jaws * 0.35), (-side * 0.022, 0, jaws * 0.8), (-side * 0.008, 0, jaws)],
             lambda t: 0.0085 if t < 0.7 else 0.0105, seg=8, mat=metal, rings=22)
    lathe(s, [(0.014, -0.014), (0.014, 0.014)], place(tip=90), 10, metal)
    return s


def horseshoe(size=0.13, seed=0, metal=None):
    """A horseshoe, its opening down, hung by its bow."""
    s = Shape("horseshoe", seed)
    metal = M.iron if metal is None else metal
    outer, inner = [], []
    for i in range(23):
        a = math.radians(-52 + 284 * i / 22)
        wide = 0.24 - 0.07 * abs(i - 11) / 11
        c, d = math.cos(a), math.sin(a)
        k = 1.0 if d > 0 else 1.0 + 0.16 * abs(d)
        outer.append((c * size / 2 * (1 - 0.10 * max(-d, 0)), d * size / 2 * k))
        inner.append((c * size / 2 * (1 - wide * 1.45) * (1 - 0.10 * max(-d, 0)), d * size / 2 * k * (1 - wide * 1.45)))
    s.part(0.0)
    half = 0.006
    rows = [s.add([(x, y, z) for x, z in line]) for line, y in ((outer, -half), (inner, -half), (inner, half), (outer, half))]
    for r0, r1 in zip(rows, rows[1:] + rows[:1]):
        s.bridge(r0, r1, metal, closed=False)
    s.face([rows[0][0], rows[1][0], rows[2][0], rows[3][0]], metal)
    s.face([rows[3][-1], rows[2][-1], rows[1][-1], rows[0][-1]], metal)
    for i in (4, 7, 15, 18):
        (x0, z0), (x1, z1) = outer[i], inner[i]
        ellipsoid(s, ((x0 + x1) / 2, -half - 0.0005, (z0 + z1) / 2), X * 0.0055, Z * 0.0055, Y * 0.002, M.coal, 8, 4)
    return s


def barrel(height=0.90, wide=0.29, water=True, seed=0):
    """A cooper's barrel, open, its staves apart, three pairs of hoops, water to a hand under its rim."""
    s = Shape("barrel", seed)
    count = 17
    bulge = Curve1([(0, 0.86), (0.25, 0.97), (0.5, 1.0), (0.75, 0.97), (1, 0.86)])
    rows = 9
    for k in range(count):
        a0, a1 = 2 * math.pi * (k + 0.03) / count, 2 * math.pi * (k + 0.97) / count
        tone = s.part(vary=0.13)
        start = s.rng.uniform(0, 40)
        lift = s.r(0.006)
        rings = []
        for i in range(rows):
            t = i / (rows - 1)
            r, z = wide * bulge(t), height * t + (lift if i == rows - 1 else 0)
            ring = [(r * math.cos(a), r * math.sin(a), z) for a in (a0, (a0 * 2 + a1) / 3, (a0 + 2 * a1) / 3, a1)]
            ring += [((r - 0.024) * math.cos(a), (r - 0.024) * math.sin(a), z) for a in (a1, a0)]
            rings.append(s.add(ring))
        for i in range(rows - 1):
            for j in range(6):
                n = (j + 1) % 6
                u0, u1, v0, v1 = start + height * i / (rows - 1), start + height * (i + 1) / (rows - 1), j * 0.035, (j + 1) * 0.035
                s.face((rings[i][j], rings[i][n], rings[i + 1][n], rings[i + 1][j]), M.wood, ((u0, v0), (u0, v1), (u1, v1), (u1, v0)))
        s.marks.append((len(s.f), s.number, tone + 0.12, False))
        s.face(rings[-1], M.wood)
    for t in (0.07, 0.20, 0.36, 0.64, 0.80, 0.93):
        r0, r1 = wide * bulge(t - 0.02), wide * bulge(t + 0.02)
        z0, z1 = height * t - 0.018, height * t + 0.018
        lathe(s, [(r0 - 0.002, z0), (r0 + 0.007, z0 + 0.002), (r1 + 0.007, z1 - 0.002), (r1 - 0.002, z1)], mat=M["iron-dark"], seg=36)
    if water:
        s.part(0.0)
        z, r = height - 0.075, wide * 0.87
        ring = s.add([(r * math.cos(2 * math.pi * k / 32), r * math.sin(2 * math.pi * k / 32), z) for k in range(32)])
        s.fan(ring, (0, 0, z), M.water)
    return s


def bucket(seed=0):
    """A small bucket of staves with an iron bail."""
    s = Shape("bucket", seed)
    for k in range(12):
        a0, a1 = 2 * math.pi * (k + 0.04) / 12, 2 * math.pi * (k + 0.96) / 12
        s.part(vary=0.13)
        rings = [s.add([(r * math.cos(a), r * math.sin(a), z) for a in (a0, a1)] + [((r - 0.014) * math.cos(a), (r - 0.014) * math.sin(a),
            z) for a in (a1, a0)])
                 for r, z in ((0.105, 0), (0.135, 0.26))]
        s.bridge(rings[0], rings[1], M.wood)
        s.face(rings[1], M.wood)
    for r, z in ((0.112, 0.05), (0.131, 0.21)):
        lathe(s, [(r, z - 0.012), (r + 0.005, z - 0.01), (r + 0.007, z + 0.01), (r + 0.002, z + 0.012)], mat=M["iron-dark"], seg=24)
    tube(s, [(-0.14, 0, 0.24), (-0.11, -0.05, 0.34), (0, -0.07, 0.39), (0.11, -0.05, 0.34), (0.14, 0, 0.24)], 0.005, 6, M.iron, 16)
    s.part(0.0)
    ring = s.add([(0.115 * math.cos(2 * math.pi * k / 20), 0.115 * math.sin(2 * math.pi * k / 20), 0.21) for k in range(20)])
    s.fan(ring, (0, 0, 0.21), M.water)
    return s


def lantern(size=1.0, seed=0, lit=True):
    """A lantern of iron and glass hanging from its ring at z = 0: a cap, four stays, a candle's light in the glass. Returns the
    iron's shape and the glass's (which throws no shadow and is not lit)."""
    iron, glass = Shape("lantern", seed), Shape("lantern-glass", seed)
    m, dark = place(size=size), M["iron-dark"]
    tube(iron, [(0.028 * math.cos(a), 0, -0.030 + 0.028 * math.sin(a)) for a in (2 * math.pi * k / 16 for k in range(17))], 0.004, 6, dark, 20)
    lathe(iron, [(0.000, -0.055), (0.018, -0.060), (0.022, -0.078), (0.040, -0.092), (0.086, -0.128), (0.092, -0.134), (0.084, -0.140),
        (0.0, -0.140)], seg=24, mat=dark)
    lathe(iron, [(0.0, -0.318), (0.080, -0.318), (0.088, -0.326), (0.088, -0.340), (0.070, -0.348), (0.0, -0.350)], seg=24, mat=dark)
    for k in range(4):
        a = math.radians(45 + 90 * k)
        x, y = 0.072 * math.cos(a), 0.072 * math.sin(a)
        tube(iron, [(x, y, -0.325), (x, y, -0.135)], 0.0045, 6, dark)
    for z in (-0.200, -0.262):
        lathe(iron, [(0.073, z - 0.0035), (0.077, z), (0.073, z + 0.0035)], seg=24, mat=dark)
    lathe(glass, [(0.060, -0.318), (0.064, -0.300), (0.064, -0.160), (0.058, -0.140)], seg=20, mat=M["lantern-glass"])
    if lit:
        lathe(glass, [(0.004, -0.262), (0.017, -0.248), (0.013, -0.225), (0.004, -0.196), (0.0, -0.185)], place(y=-0.066), 10, M["flame-in"])
    return iron.moved(m), glass.moved(m)


def unlit(glass):
    """A lantern's glass (lantern() with `lit` False) where no candle burns behind it: grey, a pale mark on it."""
    glass.m = [add("lantern-dark", "#8d9cab", "#454d66")] * len(glass.m)
    glass.part(0.0, smooth=True, line=False)
    rows = [glass.add([(r * math.cos(a), r * math.sin(a), z) for a in (math.radians(232 + 26 * k / 4) for k in range(5))])
        for r, z in ((0.0612, -0.306), (0.0652, -0.296), (0.0652, -0.170), (0.0618, -0.158))]
    for a, b in zip(rows, rows[1:]):
        glass.bridge(a, b, add("ware-glint", "#ffffff", "#dfeef2"), closed=False)
    return glass


def candle(seed=0):
    """A stub of tallow in a clay dish, burning: the dish and candle, and its flame."""
    s, flame = Shape("candle", seed), Shape("candle-flame", seed)
    lathe(s, [(0.0, 0.0), (0.045, 0.0), (0.058, 0.014), (0.052, 0.016), (0.040, 0.008), (0.0, 0.008)], mat=M.clay, seg=20)
    lathe(s, [(0.018, 0.008), (0.019, 0.06), (0.017, 0.085), (0.010, 0.082), (0.0, 0.082)], mat=M.linen, seg=14)
    lathe(flame, [(0.002, 0.086), (0.009, 0.098), (0.007, 0.115), (0.0, 0.140)], mat=M["flame-in"], seg=10)
    return s, flame


def pear(length, wide, tail=0.10):
    """The outline of a bellows' board, the nozzle's end at +x: (x, y) round."""
    half = Curve1([(0, 0.0), (0.02, 0.36), (0.07, 0.66), (0.18, 0.92), (0.32, 1.0), (0.46, 0.96), (0.66, 0.74), (0.86, 0.38), (1, 0.16)])
    count = 26
    up = [(-length / 2 + length * (i / count) ** 1.5, wide / 2 * half((i / count) ** 1.5)) for i in range(count + 1)]
    return up + [(x, -y) for x, y in up[::-1]][:-1]


def bellows(length=1.25, wide=0.62, open_=0.44, folds=6, seed=0):
    """A great bellows seen from its side, its nozzle to the right at (length / 2 + 0.3, 0, 0): two boards, the leather's folds between,
    nailed bands, a third board in the middle."""
    s = Shape("bellows", seed)
    outline = pear(length, wide)

    def ring(level, inset, y_scale=1.0):
        """The outline at a level between the lower board (0) and the upper (1): the boards open toward the tail."""
        points = []
        for x, y in outline:
            t = (length / 2 - x) / length                       # 0 at the nozzle, 1 at the tail
            z = (level - 0.5) * open_ * min(1.0, 0.16 + 0.95 * t)
            d = max(math.hypot(x, y), 1e-6)
            points.append((x * (1 - inset / d), y * (1 - inset / d) * y_scale, z))
        return points
    for i in range(folds):
        a, b = i / folds, (i + 1) / folds
        s.part(0.06 if i % 2 else 0.0, smooth=False)
        rows = [s.add(ring(a + 0.02, 0.040)), s.add(ring((a + b) / 2, 0.004)), s.add(ring(b - 0.02, 0.040))]
        s.bridge(rows[0], rows[1], M.leather)
        s.bridge(rows[1], rows[2], M["leather"])
    for level, up in ((0.0, -1), (0.5, 0), (1.0, 1)):
        s.part(0.02 * up)
        lower, upper = ring(level, -0.018), ring(level, -0.018)
        thick = 0.020
        a = s.add([(x, y, z + (up - 1) * thick) for x, y, z in lower])
        b = s.add([(x, y, z + (up + 1) * thick) for x, y, z in upper])
        s.bridge(a, b, M.wood)
        s.face(a[::-1], M.wood)
        s.face(b, M.wood)
    for level, z in ((0.0, 0.004), (1.0, -0.004)):
        for x, y, h in ring(level, -0.024)[1::3]:
            ellipsoid(s, (x, y, h + z), X * 0.009, Y * 0.009, Z * 0.009, M.brass, 8, 4)
    # The nozzle and its collar; the tail's handle.
    size = Curve1([(0, 0.060), (0.2, 0.052), (0.5, 0.034), (1, 0.026)])
    tube(s, [(length / 2 - 0.05 + 0.40 * i / 6, 0, -0.012 * i / 6) for i in range(7)], lambda t: size(t), 14, M["iron-dark"], 12)
    block(s, (length / 2 - 0.02, 0, 0), (0.10, 0.17, 0.15), mat=M.beam, bevel=0.012)
    timber(s, (-length / 2 + 0.06, 0, -open_ * 0.5 - 0.02), (-length / 2 - 0.24, 0, -open_ * 0.5 - 0.055), 0.06, 0.035, mat=M.beam)
    return s


def heater(wide=0.46, high=0.58, seed=0):
    """A knight's shield: the field in the region's cloth colour, a chevron of its trim, a steel rim with rivets."""
    s = Shape("heater", seed)

    def outline(k):
        w, h = wide / 2 * k, high * k
        curve = Curve1([(0, w), (0.35, w * 0.98), (0.62, w * 0.80), (0.84, w * 0.42), (1, 0.0)])
        right = [(curve(i / 10), high * 0.42 - h * (i / 10) - (1 - k) * high * 0.42) for i in range(11)]
        return right + [(-x, z) for x, z in right[-2::-1]]

    def bowed(x, z, out):
        return Vector((x, -out + 0.55 * x * x, z))
    s.part(0.0, smooth=True)
    rim = [s.add([bowed(x, z, o) for x, z in outline(k)]) for k, o in ((1.0, 0.0), (1.0, 0.030), (0.90, 0.036), (0.885, 0.024))]
    for r0, r1 in zip(rim, rim[1:]):
        s.bridge(r0, r1, M.steel)
    s.part(0.0, smooth=True)
    field = [s.add([bowed(x, z, o) for x, z in outline(k)]) for k, o in ((0.888, 0.024), (0.6, 0.026), (0.3, 0.027))]
    for r0, r1 in zip(field, field[1:]):
        s.bridge(r0, r1, M.cloth)
    s.fan(field[-1], bowed(0, high * 0.10, 0.027), M.cloth)
    for side in (-1, 1):
        s.part(0.0)
        n = 6
        low = s.add([bowed(side * wide * 0.415 * i / n, high * 0.115 - high * 0.27 * i / n, 0.034) for i in range(n + 1)])
        up = s.add([bowed(side * wide * 0.425 * i / n, high * 0.255 - high * 0.27 * i / n, 0.034) for i in range(n + 1)])
        s.bridge(low, up, M.trim, closed=False)
    for i in (0, 5, 8, 12, 15, 20):
        x, z = outline(0.945)[i]
        ellipsoid(s, bowed(x, z, 0.036), X * 0.010, Z * 0.010, Y * 0.006, M.brass, 8, 4)
    return s


def round_shield(wide=0.50, seed=0):
    """A round shield of boards with an iron rim and boss."""
    s = Shape("round-shield", seed)
    r = wide / 2
    edges = [-r, -r * 0.62, -r * 0.22, r * 0.18, r * 0.60, r]
    for x0, x1 in zip(edges, edges[1:]):
        s.part(vary=0.10)
        a, b = x0 + 0.002, x1 - 0.002
        n = 6
        top = [(a + (b - a) * i / n, math.sqrt(max(r * r - (a + (b - a) * i / n) ** 2, 0.0))) for i in range(n + 1)]
        start = s.rng.uniform(0, 9)
        up = s.add([(x, -0.012 + 0.25 * (x * x + z * z), z) for x, z in top])
        mid = s.add([(x, -0.012 + 0.25 * x * x, 0) for x, z in top])
        down = s.add([(x, -0.012 + 0.25 * (x * x + z * z), -z) for x, z in top])
        for i in range(n):
            for one, two, z0, z1 in ((down, mid, -1, 0), (mid, up, 0, 1)):
                s.face((one[i], one[i + 1], two[i + 1], two[i]), M.wood,
                       ((start + z0 * r, top[i][0]), (start + z0 * r, top[i + 1][0]), (start + z1 * r, top[i + 1][0]), (start + z1 * r, top[i][0])))
    lathe(s, [(r + 0.004, -0.02), (r + 0.010, 0.000), (r + 0.004, 0.014), (r - 0.026, 0.012), (r - 0.030, 0.002)],
        place(tip=90) @ Matrix.Scale(1, 4), 40, M.iron)
    lathe(s, [(0.090, 0.004), (0.088, 0.016), (0.064, 0.022), (0.056, 0.046), (0.034, 0.066), (0.0, 0.074)], place(tip=90), 24, M.iron)
    for k in range(12):
        a = 2 * math.pi * (k + 0.5) / 12
        ellipsoid(s, ((r - 0.010) * math.cos(a), -0.016, (r - 0.010) * math.sin(a)), X * 0.008, Z * 0.008, Y * 0.006, M.steel, 8, 4)
    return s


def sword(length=0.98, blade_wide=0.052, guard=0.22, seed=0, grip=None):
    """A sword standing on its point at z = 0, its flat to the camera."""
    s = Shape("sword", seed)
    hilt = length * 0.80
    rows = []
    for z, k in ((0.0, 0.03), (0.05, 0.52), (0.12, 0.78), (hilt * 0.6, 0.92), (hilt, 1.0)):
        w = blade_wide / 2 * k
        rows.append([(-w, 0, z), (0, -0.0055 * min(1, k * 1.2), z), (w, 0, z), (0, 0.0055 * min(1, k * 1.2), z)])
    loft(s, rows, M.steel, tint=0.0)
    timber(s, (-guard / 2, 0, hilt + 0.012), (guard / 2, 0, hilt + 0.012), 0.022, 0.024, mat=M.brass, bevel=0.006, wobble=0, rings=2, tint=0.0)
    tube(s, [(0, 0, hilt + 0.02), (0, 0, length - 0.03)], 0.0145, 10, M.leather if grip is None else grip, 4)
    ellipsoid(s, (0, 0, length - 0.012), X * 0.024, Y * 0.016, Z * 0.022, M.brass, 14, 8)
    return s


def pole_arm(kind="spear", length=1.95, seed=0):
    """A spear, a halberd or a war axe on its shaft, standing on its butt."""
    s = Shape(kind, seed)
    tube(s, [(0, 0, 0), (0, 0, length * 0.5), (0, 0, length)], 0.0155, 10, M.wood, 8)
    if kind == "spear":
        rows = [(0.0, 0.020), (0.05, 0.022), (0.09, 0.046), (0.18, 0.034), (0.30, 0.002)]
        loft(s, [[(-w, 0, length - 0.03 + z), (0, -0.010 * min(1, w * 40), length - 0.03 + z), (w, 0, length - 0.03 + z),
            (0, 0.010 * min(1, w * 40), length - 0.03 + z)]
                 for z, w in rows], M.steel, tint=0.0)
    else:
        blade = [(0.018, 0.095), (0.060, 0.110), (0.150, 0.175), (0.185, 0.080), (0.190, -0.010), (0.170, -0.100), (0.135, -0.165), (0.060, -0.060),
            (0.018, -0.050)]
        if kind == "halberd":
            loft(s, [[(-w, 0, length + z), (0, -0.008, length + z), (w, 0, length + z), (0, 0.008, length + z)] for z,
                w in ((-0.05, 0.016), (0.03, 0.020), (0.26, 0.001))],
                 M.steel, tint=0.0)
        plate(s, blade[::-1], 0.012, place(z=length - 0.16), M.steel, tint=0.0, bevel=0.012, edge=0.10)
        if kind == "halberd":
            plate(s, [(-0.015, 0.035), (-0.120, -0.040), (-0.015, -0.030)], 0.012, place(z=length - 0.15), M.steel, tint=0.0)
        else:
            plate(s, [(-0.015, 0.035), (-0.075, 0.045), (-0.080, -0.035), (-0.015, -0.030)], 0.030, place(z=length - 0.15), M.iron, tint=0.0)
        lathe(s, [(0.022, length - 0.23), (0.024, length - 0.22), (0.024, length - 0.06), (0.020, length - 0.05)], mat=M.iron, seg=12)
    return s


def mace(length=0.70, seed=0):
    """A flanged mace, head up."""
    s = Shape("mace", seed)
    tube(s, [(0, 0, 0), (0, 0, length)], 0.013, 10, M.iron, 4)
    tube(s, [(0, 0, 0.02), (0, 0, 0.17)], 0.018, 10, M.leather, 4)
    for k in range(7):
        turn = Matrix.Rotation(2 * math.pi * k / 7, 4, "Z")
        plate(s, [(0.010, -0.075), (0.045, -0.040), (0.056, 0.010), (0.030, 0.060), (0.010, 0.065)][::-1], 0.008, place(z=length - 0.05) @ turn,
            M.steel, tint=0.0)
    ellipsoid(s, (0, 0, length + 0.028), X * 0.014, Y * 0.014, Z * 0.022, M.steel, 10, 6)
    return s


def rack(wide=0.86, high=1.02, seed=0):
    """A stand for weapons: two posts on feet, a rail with rests above, a trough below."""
    s = Shape("rack", seed)
    for side in (-1, 1):
        timber(s, (side * wide / 2, 0, 0.0), (side * wide / 2, 0, high), 0.060, 0.060, up=Y, mat=M.wood, bevel=0.010)
        timber(s, (side * wide / 2, -0.20, 0.030), (side * wide / 2, 0.20, 0.030), 0.070, 0.060, mat=M.wood, bevel=0.012)
    timber(s, (-wide / 2 - 0.05, -0.035, high - 0.12), (wide / 2 + 0.05, -0.035, high - 0.12), 0.045, 0.075, mat=M.wood)
    timber(s, (-wide / 2, -0.06, 0.14), (wide / 2, -0.06, 0.14), 0.14, 0.05, mat=M.wood)
    for i in range(6):
        x = -wide / 2 + wide * (i + 0.5) / 6
        tube(s, [(x, -0.06, high - 0.12), (x, -0.13, high - 0.105)], 0.010, 8, M.beam)
    return s


def rail(wide, seed=0):
    """A board on the wall with wooden pegs, for tools: its middle at 0, pegs every 0.13 m."""
    s = Shape("rail", seed)
    timber(s, (-wide / 2, -0.018, 0), (wide / 2, -0.018, 0), 0.036, 0.095, mat=M.beam, bevel=0.010)
    count = max(2, round(wide / 0.13))
    for i in range(count):
        x = -wide / 2 + wide * (i + 0.5) / count
        tube(s, [(x, -0.03, 0), (x, -0.095, 0.018)], 0.0095, 8, M.wood)
    return s


def bundle(kind="herb", length=0.36, seed=0, wide=0.10):
    """A bunch of herbs tied and hung head down from 0."""
    s = Shape("bundle", seed)
    leaf = M[kind]
    tube(s, [(0, 0, 0.03), (0, 0, -0.05)], 0.0035, 6, M.rope)
    lathe(s, [(0.018, -0.052), (0.024, -0.060), (0.024, -0.078), (0.018, -0.086)], mat=M.rope, seg=12)
    count = 15
    for i in range(count):
        a = 2 * math.pi * i * 0.381966
        out = wide * math.sqrt((i + 0.5) / count)
        x, y = out * math.cos(a), out * math.sin(a) * 0.7
        tip = length * s.rng.uniform(0.75, 1.0) - out * 0.4
        s.part(vary=0.16)
        points = [Vector((x * 0.10, y * 0.10, 0.0 - 0.01)), Vector((x * 0.16, y * 0.16, -0.08)),
            Vector((x * 0.75, y * 0.75, -0.08 - (tip - 0.08) * 0.5)),
                  Vector((x + s.r(0.012), y, -tip))]
        path, share = kit.spline_path(points, 9)
        kit.sweep(s, path, Vector((math.cos(a), math.sin(a), 0.1)),
                  lambda k: kit.oval(0.0035 + 0.006 * math.sin(math.pi * share[k]) ** 0.8,
                      0.004 + 0.021 * math.sin(math.pi * min(1, share[k] * 1.02)) ** 1.3, 8), mat=leaf)
    if kind != "straw":
        for i in range(9):
            a = 2 * math.pi * i * 0.61
            out = wide * 0.75 * math.sqrt((i + 0.5) / 9)
            ellipsoid(s, (out * math.cos(a), out * math.sin(a) * 0.7 - 0.012, -length * s.rng.uniform(0.62, 0.96)), X * 0.011, Y * 0.011, Z * 0.014,
                      M["herb-flower"] if kind == "herb" and seed % 2 else leaf, 8, 5)
    return s


def scythe(seed=0):
    """A scythe standing on its butt, leaning is the room's affair: a bent snath with two grips, the blade out to the right at the top."""
    s = Shape("scythe", seed)
    tube(s, [(0.02, 0, 0), (-0.02, 0, 0.5), (0.03, 0, 1.0), (0.02, 0, 1.45), (-0.04, 0, 1.68)], 0.0165, 10, M.wood, 24)
    for z in (0.72, 1.12):
        tube(s, [(0.01, 0, z), (0.02, -0.12, z + 0.02)], 0.012, 8, M.beam)
    n = 14
    back, edge = [], []
    for i in range(n + 1):
        t = i / n
        x, z = -0.05 + 0.60 * t, 1.69 + 0.10 * math.sin(math.pi * t * 0.62) - 0.26 * t * t
        wide = 0.070 * (1 - t) ** 0.55 + 0.002
        back.append((x, z))
        edge.append((x - 0.10 * wide, z - wide))
    s.part(0.0)
    a, b, c = (s.add([(x, y, z) for x, z in line]) for line, y in ((back, -0.006), (edge, 0.0), (back, 0.006)))
    s.bridge(a, b, M.steel, closed=False)
    s.bridge(b, c, M.steel, closed=False)
    s.bridge(c, a, M["iron-dark"], closed=False)
    lathe(s, [(0.022, 1.60), (0.024, 1.62), (0.022, 1.69)], place(x=-0.018), 10, M["iron-dark"])
    return s


def fork(seed=0):
    """A hay fork standing on its butt, three tines up."""
    s = Shape("fork", seed)
    tube(s, [(0, 0, 0), (0.01, 0, 0.7), (0, 0, 1.40)], 0.0155, 10, M.wood, 12)
    lathe(s, [(0.021, 1.33), (0.023, 1.34), (0.018, 1.44)], mat=M["iron-dark"], seg=10)
    for x in (-0.085, 0.0, 0.085):
        tube(s, [(0, 0, 1.42), (x * 0.9, 0, 1.47), (x, -0.012, 1.58), (x * 0.95, 0.0, 1.80)],
            lambda t: 0.008 * (1 - 0.75 * max(0, t - 0.5) * 2) + 0.0008, 8, M.iron, 14)
    return s


def log(length=0.62, radius=0.075, seed=0):
    """A split log or a round one, its cut end to the camera."""
    s = Shape("log", seed)
    wedge = s.rng.random() < 0.45
    seg = 40
    p1, p2 = s.rng.uniform(0, 6), s.rng.uniform(0, 6)
    shape_ = [1 + 0.035 * math.sin(2 * 2 * math.pi * i / seg + p1) + 0.022 * math.sin(5 * 2 * math.pi * i / seg + p2) for i in range(seg)]

    def ring(y, k):
        points = []
        for i in range(seg):
            a = 2 * math.pi * i / seg
            r = radius * k * shape_[i]
            x, z = r * math.cos(a), r * math.sin(a)
            if wedge and z > radius * 0.18:
                z = radius * 0.18 * k + (z - radius * 0.18 * k) * 0.08
            points.append((x, y, z))
        return points
    s.part(vary=0.12, smooth=True)
    start = s.rng.uniform(0, 20)
    rows = [s.add(ring(y, 1.0)) for y in (0.004, length / 3, 2 * length / 3, length)]
    for i in range(3):
        for k in range(seg):
            n = (k + 1) % seg
            u0, u1, v0, v1 = start + i * length / 3, start + (i + 1) * length / 3, k * 0.0117, (k + 1) * 0.0117
            top = wedge and rows and (s.v[rows[0][k]][2] > radius * 0.10 and s.v[rows[0][n]][2] > radius * 0.10)
            s.face((rows[i][k], rows[i][n], rows[i + 1][n], rows[i + 1][k]), M.cut if top else M.bark, ((u0, v0), (u0, v1), (u1, v1), (u1, v0)))
    tone = s.rng.uniform(-0.08, 0.08)
    last = s.add(ring(0.0, 0.95))
    s.bridge(rows[0], last, M.bark)
    for i, k in enumerate((0.74, 0.55, 0.36, 0.17)):               # its rings
        s.part(tone + (0.05 if i % 2 else -0.07), smooth=False)
        s.number -= 1 if i else 0                                  # one part: no ink between two rings
        s.marks[-1] = (len(s.f), s.number, tone + (0.05 if i % 2 else -0.07), False)
        nxt = s.add(ring(-0.001, k))
        s.bridge(last, nxt, M.cut)
        last = nxt
    s.fan(last, (0, -0.001, 0), M.cut)
    return s


def stump(radius=0.24, high=0.40, seed=0):
    """A chopping block: a cut trunk with its roots' swelling and old axe marks."""
    s = Shape("stump", seed)
    seg = 30
    lumps = [s.r(0.035) for _ in range(seg)]

    def ring(z, k, spread=0.0):
        return [((radius * k + spread * (1 + 0.5 * math.sin(5 * 2 * math.pi * i / seg))) * (1 + lumps[i]) * math.cos(2 * math.pi * i / seg),
                 (radius * k + spread * (1 + 0.5 * math.sin(5 * 2 * math.pi * i / seg))) * (1 + lumps[i]) * math.sin(2 * math.pi * i / seg), z)
                for i in range(seg)]
    s.part(0.0, smooth=True)
    rows = [s.add(ring(z, k, sp)) for z, k, sp in ((0, 1.0, 0.045), (0.05, 1.0, 0.022), (0.13, 1.0, 0.004), (high * 0.6, 0.99, 0),
        (high - 0.012, 1.0, 0), (high, 0.965, 0))]
    start = 3.0
    for i in range(len(rows) - 1):
        for k in range(seg):
            n = (k + 1) % seg
            z0, z1 = high * i / 5, high * (i + 1) / 5
            s.face((rows[i][k], rows[i][n], rows[i + 1][n], rows[i + 1][k]), M.bark, ((start + z0, k * 0.05), (start + z0, k * 0.05 + 0.05),
                (start + z1, k * 0.05 + 0.05), (start + z1, k * 0.05)))
    last = rows[-1]
    number = s.number + 1
    for i, k in enumerate((0.93, 0.80, 0.66, 0.52, 0.38, 0.24, 0.10)):
        s.number = number
        s.marks.append((len(s.f), number, 0.05 if i % 2 else -0.06, False))
        nxt = s.add(ring(high + 0.0005, k))
        s.bridge(last, nxt, M.cut)
        last = nxt
    s.fan(last, (0, 0, high + 0.0005), M.cut)
    for x, y, turn, size in ((0.06, -0.10, 20, 0.07), (-0.05, -0.04, -35, 0.09), (0.02, 0.07, 70, 0.06), (-0.11, 0.03, 10, 0.05)):
        block(s, (x, y, high + 0.0008), (size, 0.006, 0.002), Matrix.Rotation(math.radians(turn), 3, "Z"), M.bark, bevel=0.0005, tint=-0.05)
    return s


def axe(length=0.66, seed=0):
    """A felling axe: the handle up +z from its butt at 0, the head at the top, its edge toward -x."""
    s = Shape("axe", seed)
    size = Curve1([(0, 0.020), (0.08, 0.0155), (0.5, 0.0145), (1, 0.017)])
    tube(s, [(0.012, 0, 0), (-0.006, 0, length * 0.25), (0.010, 0, length * 0.6), (0, 0, length)], lambda t: size(t), 10, M.wood, 16, flat=1.25)
    z = length - 0.045
    rows = []
    for x, h0, h1, t in ((0.040, -0.030, 0.032, 0.020), (0.0, -0.032, 0.034, 0.022), (-0.045, -0.030, 0.034, 0.014), (-0.105, -0.052, 0.046, 0.007),
            (-0.150, -0.085, 0.060, 0.0012)):
        rows.append([(x, -t, z + h0), (x, t, z + h0), (x, t, z + h1), (x, -t, z + h1)])
    loft(s, rows[:4], M.iron, tint=0.0)
    loft(s, rows[3:], M.steel, tint=0.0)
    return s


def jug(high=0.24, seed=0, mat=None):
    """A clay jug with a handle, a glazed band round its belly."""
    s = Shape("jug", seed)
    clay = M.clay if mat is None else mat
    k = high / 0.24
    lathe(s, [(0.0, 0), (0.050 * k, 0), (0.058 * k, 0.010 * k), (0.080 * k, 0.065 * k)], mat=clay, seg=24)
    lathe(s, [(0.080 * k, 0.065 * k), (0.086 * k, 0.100 * k), (0.080 * k, 0.130 * k)], mat=M.glaze, seg=24)
    lathe(s, [(0.080 * k, 0.130 * k), (0.056 * k, 0.175 * k), (0.038 * k, 0.200 * k), (0.040 * k, 0.232 * k), (0.047 * k, 0.240 * k),
        (0.036 * k, 0.236 * k), (0.030 * k, 0.200 * k)],
          mat=clay, seg=24)
    tube(s, [(0.038 * k, 0, 0.215 * k), (0.085 * k, 0, 0.222 * k), (0.104 * k, 0, 0.175 * k), (0.076 * k, 0, 0.128 * k)], 0.0085 * k, 8, clay, 14)
    return s


def pot(wide=0.10, high=0.12, seed=0, mat=None, lid=False):
    """A round pot or crock."""
    s = Shape("pot", seed)
    clay = M.clay if mat is None else mat
    lathe(s, [(0.0, 0), (wide * 0.62, 0), (wide * 0.92, high * 0.22), (wide, high * 0.52), (wide * 0.86, high * 0.82), (wide * 0.76, high * 0.90),
        (wide * 0.86, high), (wide * 0.74, high * 0.98),
              (wide * 0.66, high * 0.85)], mat=clay, seg=22)
    if lid:
        lathe(s, [(wide * 0.88, high), (wide * 0.60, high * 1.12), (wide * 0.16, high * 1.18), (wide * 0.20, high * 1.30), (0.0, high * 1.34)],
            mat=clay, seg=22)
    return s


def basket(wide=0.19, high=0.17, seed=0, filled=True):
    """A round basket woven of withies, with a hoop handle; apples and a loaf in it if it is `filled`."""
    s = Shape("basket", seed)
    rows, seg = 7, 22
    for r in range(rows):
        z = high * (r + 0.5) / rows
        k = 0.80 + 0.20 * (r / (rows - 1)) ** 0.8
        s.part(0.06 if r % 2 else -0.05, smooth=True)
        ring = []
        for i in range(seg):
            a = 2 * math.pi * i / seg
            wave = 1 + (0.030 if (i + r) % 2 else -0.030)
            c = Vector((math.cos(a), math.sin(a), 0))
            ring.append(s.add([c * wide * k * wave + c * 0.010 * math.cos(b) + Z * (z + high / rows * 0.55 * math.sin(b))
                for b in (2 * math.pi * j / 6 for j in range(6))]))
        for i in range(seg):
            s.bridge(ring[i], ring[(i + 1) % seg], M.straw)
    tube(s, [((wide + 0.004) * math.cos(a), (wide + 0.004) * math.sin(a), high) for a in (2 * math.pi * k / 24 for k in range(25))], 0.013, 8,
        M["straw-old"], 40)
    tube(s, [(-wide, 0, high * 0.9), (-wide * 0.86, 0, high + 0.13), (0, 0, high + 0.22), (wide * 0.86, 0, high + 0.13), (wide, 0, high * 0.9)],
        0.0105, 8, M["straw-old"], 26)
    if not filled:
        return s
    for x, y, z, r, mat in ((-0.075, -0.06, 0.0, 0.047, "red"), (0.020, -0.095, 0.004, 0.046, "red"), (-0.020, 0.01, 0.022, 0.047, "herb"),
            (0.085, -0.02, 0.006, 0.045, "red")):
        s.part(vary=0.08)
        ellipsoid(s, (x, y, high + z), X * r, Y * r, Z * r * 0.92, M[mat], 14, 8)
        tube(s, [(x, y, high + z + r * 0.8), (x + 0.004, y, high + z + r * 1.25)], 0.003, 6, M.bark)
    s.part(0.0, smooth=True)
    ellipsoid(s, (0.05, 0.075, high + 0.03), X * 0.10 + Y * 0.02, Y * 0.045, Z * 0.045, M.cut, 18, 10)
    return s


def straws(area, count, seed=0, lift=0.004, long_=(0.06, 0.20)):
    """Loose straw over (x0, y0, x1, y1) of a floor."""
    s = Shape("straws", seed)
    x0, y0, x1, y1 = area
    for _ in range(count):
        x, y, a, half = s.rng.uniform(x0, x1), s.rng.uniform(y0, y1), s.rng.uniform(0, math.pi), s.rng.uniform(*long_) / 2
        s.part(vary=0.15)
        d, w = Vector((math.cos(a), math.sin(a), 0)) * half, Vector((-math.sin(a), math.cos(a), 0)) * 0.0032
        bend = Vector((s.r(0.02), s.r(0.02), s.rng.uniform(0.0, 0.012)))
        p = Vector((x, y, lift))
        points = s.add([p - d - w, p - w + bend, p + d - w, p + d + w, p + w + bend, p - d + w])
        s.face((points[0], points[1], points[4], points[5]), M.straw)
        s.face((points[1], points[2], points[3], points[4]), M.straw)
    return s


def flame(high=0.40, wide=0.10, lean=0.0, mat="flame-out", seed=0, turns=1.0):
    """A tongue of fire: a leaf standing on its broad end, its point curling."""
    s = Shape("flame", seed)
    s.part(0.0, smooth=True)
    bend = [(0, 0, 0), (lean * 0.15 - 0.10 * wide * turns, 0, high * 0.30), (lean * 0.45 + 0.22 * wide * turns, 0, high * 0.62), (lean, 0, high)]
    path, share = kit.spline_path([Vector(p) for p in bend], 20)
    size = Curve1([(0, 0.62), (0.16, 1.0), (0.34, 0.86), (0.62, 0.42), (0.86, 0.13), (1, 0.01)])
    kit.sweep(s, path, Y, lambda i: kit.oval(wide * 0.10 * size(share[i]), wide / 2 * size(share[i]), 12), mat=M[mat])
    return s


def wheel(radius=0.36, spokes=8, seed=0):
    """A cart wheel in want of its tyre: hub, spokes, felloes with their joints, half its iron on. Flat in the x-z plane, its middle at 0."""
    s = Shape("wheel", seed)
    r0, r1, half = radius * 0.80, radius, 0.030
    parts = spokes // 2 * 2
    for k in range(parts):
        a0, a1 = 2 * math.pi * (k + 0.012) / parts, 2 * math.pi * (k + 0.988) / parts
        s.part(vary=0.12)
        rows, start = [], s.rng.uniform(0, 9)
        for i in range(8):
            a = a0 + (a1 - a0) * i / 7
            c, d = math.cos(a), math.sin(a)
            rows.append(s.add([(r * c, y, r * d) for r, y in ((r0, -half + 0.006), (r0 + 0.008, -half), (r1 - 0.006, -half), (r1, -half + 0.006),
                (r1, half), (r0, half))]))
        for i in range(7):
            for j in range(6):
                n = (j + 1) % 6
                u = start + i * 0.05
                s.face((rows[i][j], rows[i + 1][j], rows[i + 1][n], rows[i][n]), M.wood, ((u, j * 0.03), (u + 0.05, j * 0.03),
                    (u + 0.05, j * 0.03 + 0.03), (u, j * 0.03 + 0.03)))
        s.face(rows[0], M.wood)
        s.face(rows[-1][::-1], M.wood)
    for k in range(spokes):
        a = 2 * math.pi * (k + 0.5) / spokes
        d = Vector((math.cos(a), 0, math.sin(a)))
        tube(s, [d * radius * 0.17, d * radius * 0.5, d * radius * 0.82], lambda t: 0.019 - 0.006 * math.sin(math.pi * t), 10, M.wood, 10, flat=1.0)
    lathe(s, [(0.0, -0.085), (0.030, -0.085), (0.034, -0.080), (0.040, -0.078), (0.056, -0.050), (0.066, -0.020), (0.066, 0.05)],
        place(tip=90) @ Matrix.Scale(-1, 4, Z), 22, M.wood)
    lathe(s, [(0.043, -0.079), (0.049, -0.074), (0.055, -0.060), (0.050, -0.058)], place(tip=90) @ Matrix.Scale(-1, 4, Z), 22, M["iron-dark"])
    s.part(0.0, smooth=True)
    rows = []
    for i in range(27):
        a = math.radians(28 + 196 * i / 26)
        rows.append(s.add([(r * math.cos(a), y, r * math.sin(a)) for r, y in ((r1 - 0.002, -half - 0.004), (r1 + 0.010, -half - 0.004),
            (r1 + 0.010, half + 0.004), (r1 - 0.002, half + 0.004))]))
    for r_0, r_1 in zip(rows, rows[1:]):
        s.bridge(r_1, r_0, M.iron)
    s.face(rows[0], M.iron)
    s.face(rows[-1][::-1], M.iron)
    return s


def crate(wide=0.52, deep=0.34, high=0.24, seed=0):
    """An open crate of boards on two battens; its foot at 0, long side to the camera."""
    s = Shape("crate", seed)
    t = 0.018
    for y in (-deep / 2, deep / 2):
        for i in range(2):
            z = high * (i + 0.5) / 2 + 0.03
            timber(s, (-wide / 2, y, z), (wide / 2, y, z), t, high / 2 - 0.008, mat=M.wood, bevel=0.005, wobble=0.002)
    for x in (-wide / 2 + t / 2, wide / 2 - t / 2):
        for i in range(2):
            z = high * (i + 0.5) / 2 + 0.03
            timber(s, (x, -deep / 2 + t / 2, z), (x, deep / 2 - t / 2, z), t, high / 2 - 0.008, mat=M.wood, bevel=0.005, wobble=0.002)
    for x in (-wide / 2 + 0.045, wide / 2 - 0.045):
        timber(s, (x, -deep / 2 - t * 0.9, 0.03), (x, -deep / 2 - t * 0.9, high + 0.03), 0.05, t, up=Y, mat=M.wood, bevel=0.005, wobble=0)
        for z in (0.07, 0.11, high - 0.05, high - 0.01):
            ellipsoid(s, (x, -deep / 2 - t * 1.45, z), X * 0.006, Z * 0.006, Y * 0.003, M["iron-dark"], 8, 4)
    timber(s, (-wide / 2, 0, 0.022), (wide / 2, 0, 0.022), deep - t, 0.018, mat=M.beam, wobble=0)
    return s
