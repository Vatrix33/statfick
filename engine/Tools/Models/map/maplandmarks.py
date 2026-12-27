# maplandmarks.py: the map's landmarks (GM4 step C6), first the built ones. Units, levels and slots as mapplaces.py; sizes after the old map's drawings (lighthouse 8 high, wreck 8 long, bridge 14 x 4.4, pyramid 125 wide).
import math, random
import maptrees as T, mapplaces as P
from maptrees import K, IM, MOVE
from mapplaces import box, gable, quad, tower, flag, dome, ROT, Matrix, Vector

COL = dict(rock1=("#b9b2aa", "#7e7880"), rock2=("#a39c98", "#6b6672"), white=("#fffaf0", "#cbbfc4"), band=("#e5514a", "#a02f3c"), lamp=("#5f6a80", "#3c4458"),
           sand1=("#f8dfa2", "#c99f62"), sand2=("#efd190", "#ba8f55"), sand3=("#e3c07c", "#a87f4b"), cap=("#ffd65c", "#d6922c"), lapis=("#3f7fc8", "#274f8e"),
           wood1=("#8a6246", "#573a2e"), wood2=("#a57a56", "#6c4a38"), rib=("#6e4c38", "#432c26"), rag=("#e9dfc8", "#a89a90"),
           old1=("#d9d3c0", "#948f8e"), old2=("#c5c0b0", "#827e82"), moss=("#8fb562", "#5f8250"), verdigris=("#6fbfa2", "#3f8478"), bronze=("#d9a04a", "#94622e"),
           shallow=("#9fe3e6", "#7cc7d6"), deep=("#5fb6d0", "#4595b8"), roofu1=("#d98a6a", "#a05a4e"), roofu2=("#b9a08e", "#857470"), roofu1wet=("#8fa9a2", "#6f8f94"), roofu2wet=("#8fb0b2", "#6f949f"),
           tor1=("#e6e2d6", "#aaa5a6"), tor2=("#cfc9bd", "#918b91"), tor3=("#b4aca6", "#77707c"), poolb=("#7fd8ee", "#4aa0cc"), foam=("#f4fdff", "#bfe3f2"), abyss=("#2b2f4a", "#1b1d33"),
           ore1=("#d08a5c", "#96573f"), ore2=("#b3694a", "#7a4038"), ore3=("#7d5058", "#523441"), ore4=("#e3aa76", "#a9704f"), turf1=("#b6cf68", "#839c4c"), turf2=("#a3bd5c", "#728b45"),
           rift1=("#5b4668", "#3c2d4a"), rift2=("#43304f", "#2a1d36"), rift3=("#5c2338", "#3c1628"), shard1=("#4a3a66", "#291f3f"), shard2=("#8c62c0", "#553a82"),
           lavarock1=("#5f525a", "#3a3038"), lavarock2=("#4c4048", "#2d252d"), crust1=("#54454a", "#372c33"), crust2=("#6a5250", "#44343a"), ember2=("#d8552a", "#a03a24"))
GLOW = dict(lava2=("#ff8f36", "#ec5f28", ("#ff6a22", 1.1)), heart=("#ff5a4a", "#d82a4a", ("#ff3a4a", 1.4)), lava=("#ffb03a", "#ff7a28", ("#ff8a2a", 1.5)))


def boulder(im, x, y, z, r, mat, seed, level, flat=0.7):
    rnd, seg = random.Random(seed), dict(near=7, mid=6, far=5)[level]
    rings = []
    for h, q in ((0.0, 1.0), (0.45, 0.92), (0.85, 0.52)):
        rings.append(im.add([(x + r * q * rnd.uniform(0.84, 1.12) * math.cos(2 * math.pi * k / seg), y + r * q * rnd.uniform(0.84, 1.12) * math.sin(2 * math.pi * k / seg), z + r * flat * h) for k in range(seg)]))
    for a, b in zip(rings, rings[1:]): im.bridge(a, b, mat)
    im.fan(rings[-1], (x, y, z + r * flat), mat)


def lighthouse(level):
    """The lighthouse of the Sunward Coast: white with red bands on its rock, a keeper's house, the lamp lit."""
    im, seg = IM("lighthouse-" + level), dict(near=12, mid=8, far=6)[level]
    for i, (x, y, r) in enumerate(((0, 0, 2.6), (-2.3, 0.5, 1.5), (2.2, 0.7, 1.6), (1.1, -1.7, 1.2), (-1.4, -1.6, 1.1))):
        if level != "far" or i < 3: boulder(im, x, y, -0.1, r, "rock1" if i % 2 == 0 else "rock2", 30 + i, level, 0.5)
    z0, H, n = 1.15, 6.4, 5
    rad = lambda t: 1.28 - 0.46 * t
    for i in range(n):
        a, b = i / n, (i + 1) / n
        K.lathe(im, [(rad(a), H * a), (rad(b), H * b)], seg=seg, mat="white" if i % 2 == 0 else "band", axis_matrix=MOVE(0, 0, z0))
    K.lathe(im, [(0.82, 0.0), (1.22, 0.18), (1.22, 0.42), (0.0, 0.42)] if level != "far" else [(1.15, 0.0), (1.15, 0.4), (0.0, 0.4)], seg=seg, mat="lamp", axis_matrix=MOVE(0, 0, z0 + H))
    K.lathe(im, [(0.62, 0.0), (0.62, 1.0)], seg=8 if level == "near" else 6, mat="window", axis_matrix=MOVE(0, 0, z0 + H + 0.42))
    K.lathe(im, [(0.98, 0.0), (0.0, 1.05)], seg=seg, mat="band", axis_matrix=MOVE(0, 0, z0 + H + 1.4))
    if level != "far":
        T.gem(im, (0, 0, z0 + H + 2.62), 0.2, "cap")
        quad(im, MOVE(0, 0, z0), 0, 0, 0.62, 1.05, 1.27, "door", True)
        quad(im, MOVE(0, 0, z0), 0, 3.0, 0.36, 0.5, 1.09, "window", True)
        P.house(im, 2.1, 0.8, 1.9, 1.4, "roof1", 0, 1.35, level)
    return im


def pyramid(level):
    """The great pyramid of the Crimson Divide: stepped courses of sandstone, a gilded cap, a stair to its gate between two obelisks, two queens' pyramids beside it. Its base is less deep than wide, so that it stands as a pyramid in the upright view."""
    im = IM("pyramid-" + level)
    Q = ((-1, -1), (1, -1), (1, 1), (-1, 1))
    def pyr(x, y, half, deep, high, steps, cap):
        prev = None
        for i in range(steps):
            t0, t1 = 1 - i / steps, 1 - (i + 0.62) / steps
            z0, z1 = high * i / steps, high * (i + 1) / steps
            a = im.add([(x + sx * half * t0, y + sy * deep * t0, z0) for sx, sy in Q])
            m = "cap" if i >= steps - cap else ("sand1", "sand2", "sand1", "sand3")[i % 4]
            if prev: im.bridge(prev, a, "sand1" if m != "cap" else "cap")
            if i < steps - 1:
                b = im.add([(x + sx * half * t1, y + sy * deep * t1, z1) for sx, sy in Q]); im.bridge(a, b, m)
            else: im.fan(a, (x, y, z1), m); b = a
            prev = b
    S = dict(near=14, mid=8, far=5)[level]
    H, D, W = 66.0, 27.0, 52.0
    pyr(0, 0, W, D, H, S, dict(near=2, mid=1, far=1)[level])
    for x, y, h in ((-66, -16, 17), (66, -16, 17)): pyr(x, y, h, h * 0.52, h * 1.3, dict(near=6, mid=4, far=2)[level], 1 if level != "far" else 0)
    g = 0.34                                                   # the gate's height, as a share of the pyramid's
    y = -D * (1 - g)
    n = dict(near=12, mid=6, far=1)[level]
    for i in range(n):
        y0, y1 = -D - 7.0 + (y + D + 5.0) * i / n, y
        box(im, 0, (y0 + y1) / 2, H * g * i / n, 9.0, y1 - y0, H * g / n, "old1")
    z = H * g
    box(im, 0, y - 0.4, z, 15.0, 5.0, 10.5, "sand1"); box(im, 0, y - 0.4, z + 10.5, 17.4, 6.4, 1.9, "lapis")
    quad(im, MOVE(0, 0, 0), 0, z, 6.0, 7.2, -y + 3.0, "door")
    if level != "far":
        box(im, 0, y - 0.4, z + 12.4, 18.6, 7.2, 0.9, "cap"); T.gem(im, (0, y - 3.8, z + 11.4), 1.15, "cap")
        for sx in (-1, 1):
            quad(im, MOVE(0, 0, 0), sx * 5.0, z + 1.5, 1.3, 5.6, -y + 3.0, "lapis")
            K.lathe(im, [(2.6, 0.0), (2.6, 1.6), (1.9, 1.6), (1.3, 19.0)], seg=4, mat="sand1", axis_matrix=MOVE(sx * 15.0, -D - 7.0, 0) @ ROT("Z", 45))
            K.lathe(im, [(1.3, 0.0), (0.0, 3.2)], seg=4, mat="cap", axis_matrix=MOVE(sx * 15.0, -D - 7.0, 19.0) @ ROT("Z", 45))
    return im


def wreck(level):
    """A ship thrown on the rocks: the keel with its bare ribs at one end, planking at the other, a broken mast with a rag of sail."""
    im = IM("wreck-" + level)
    b = IM("hull")
    n = dict(near=9, mid=6, far=3)[level]
    prof = lambda t: (1.30 * math.sin(math.pi * (0.10 + 0.80 * t)) ** 0.7, 1.55 + 0.75 * (2 * t - 1) ** 2)
    def section(t, inset=0.0):
        w, h = prof(t); x = -4.0 + 8.0 * t
        return [(x, -w + inset, h), (x, -w * 0.88 + inset, h * 0.45), (x, 0, 0.0), (x, w * 0.88 - inset, h * 0.45), (x, w - inset, h)]
    cut = 0.58
    rows = [b.add(section(cut * i / n)) for i in range(n + 1)]
    for r, s in zip(rows, rows[1:]): b.bridge(r, s, "wood1", closed=False)
    ins = [b.add(section(cut * i / n, 0.16)) for i in range(n + 1)]
    for r, s in zip(ins, ins[1:]): b.bridge(s, r, "rib", closed=False)
    b.cap(rows[0], "wood1")
    if level != "far":
        for i, t in enumerate((0.62, 0.70, 0.78, 0.86, 0.94) if level == "near" else (0.66, 0.80, 0.93)):
            p = section(t)
            up = (1.45, 1.15, 1.6, 0.9, 1.3)[i]                   # each rib as it broke: the ends at different heights, bowed inward
            p[0] = (p[0][0], p[0][1] * 0.86, p[0][2] * up); p[4] = (p[4][0], p[4][1] * 0.86, p[4][2] * (2.5 - up))
            K.tube(b, p[:1] + [(p[1][0], p[1][1] * 1.12, p[1][2] * 1.25)] + p[1:4] + [(p[3][0], p[3][1] * 1.12, p[3][2] * 1.25)] + p[4:], [0.09, 0.14, 0.15, 0.16, 0.15, 0.14, 0.09], seg=4, mat="wood2")
        K.tube(b, [(0.6, 0, 0.0), (4.1, 0, 0.12), (4.6, 0, 1.6)], 0.17, seg=4, mat="wood1")
        ids = b.add([(-3.9, -0.7, 1.50), (-1.4, -1.05, 1.18), (-1.4, 1.05, 1.18), (-3.9, 0.7, 1.50)]); b.face(ids, "wood2")
    K.tube(b, [(-0.9, 0, 0.3), (-0.5, 0.1, 4.4)], [0.20, 0.14], seg=5 if level == "near" else 3, mat="wood2")
    if level != "far":
        K.tube(b, [(-1.9, -0.35, 3.75), (1.1, 0.25, 3.25)], 0.10, seg=4, mat="wood2")
        ids = b.add([(-1.8, -0.36, 3.70), (0.9, 0.18, 3.25), (0.55, 0.10, 1.9), (-0.25, -0.10, 2.35), (-0.75, -0.2, 1.65), (-1.35, -0.3, 2.6)]); b.face(ids, "rag")
    im.merge(b, MOVE(0, 0.2, 0.05) @ ROT("X", -16) @ ROT("Y", 6))
    for i, (x, y, r) in enumerate(((-3.2, -1.1, 0.9), (2.4, 1.3, 1.1), (3.8, -0.5, 0.7))):
        if level != "far" or i == 1: boulder(im, x, y, -0.05, r, "rock2" if i else "rock1", 60 + i, level, 0.8)
    return im


def bridge(level, spans=3, length=14.0):
    """A stone bridge of round arches along x, 4.4 wide, humped a little; the road runs over it."""
    im, W = IM("bridge-" + level), 2.2
    m = dict(near=8, mid=5, far=3)[level]
    top = lambda x: 1.75 + 0.85 * math.cos(math.pi * x / length)
    L, span = length / 2, length / spans
    for side in (-1, 1):
        for s in range(spans):
            x0, xm = -L + span * s, -L + span * (s + 0.5)
            r = span * 0.5 - 0.42
            arc = [(xm - r * math.cos(math.pi * k / m), side * W, min(1.35, r * 0.95) * math.sin(math.pi * k / m)) for k in range(m + 1)]
            low, high = im.add([(x0, side * W, 0)] + arc + [(x0 + span, side * W, 0)]), None
            high = im.add([(p.x, side * W, top(p.x)) for p in [im.v[i] for i in low]])
            for a in range(len(low) - 1):
                f = (low[a], low[a + 1], high[a + 1], high[a])
                im.face(f if side < 0 else tuple(reversed(f)), "stone")
            if side > 0:                                       # the arch's underside
                far = im.add([(im.v[i].x, -W, im.v[i].z) for i in low])
                for a in range(1, len(low) - 2): im.face((low[a], low[a + 1], far[a + 1], far[a]), "stone2")
    n = dict(near=14, mid=7, far=4)[level]
    xs = [-L + length * k / n for k in range(n + 1)]
    for y0, y1, z0, z1, mat in ((-W, W, 0.0, 0.0, "court"),):
        a, b = im.add([(x, y0, top(x)) for x in xs]), im.add([(x, y1, top(x)) for x in xs])
        im.bridge(a, b, mat, closed=False)
    for side in (-1, 1):                                       # parapets and lamp posts
        o, i2 = side * (W + 0.12), side * (W - 0.34)
        A = [im.add([(x, y, top(x) + z) for x in xs]) for y, z in ((o, -0.35), (o, 0.62), (i2, 0.62), (i2, 0.0))]
        for a, b in zip(A, A[1:]): im.bridge(a, b, "stone2", closed=False)
        for x in ((-L, L) if level != "far" else ()):
            box(im, x, side * (W - 0.1), 0, 0.95, 0.85, top(x) + 1.25, "stone"); T.gem(im, (x, side * (W - 0.1), top(x) + 1.65), 0.30, "window")
    return im


def causeway(level):
    """One piece, 16 long, of the 446 long bridge to the Institute's island: two low arches, a level road, a lamp at its left end. Laid end to end."""
    im, W, L = IM("causeway-" + level), 2.5, 8.0
    m = dict(near=7, mid=4, far=2)[level]
    for side in (-1, 1):
        for s0 in (-L, 0.0):
            xm, r = s0 + 4.0, 3.3
            low = im.add([(s0, side * W, -0.3)] + [(xm - r * math.cos(math.pi * k / m), side * W, -0.3 + 1.75 * math.sin(math.pi * k / m)) for k in range(m + 1)] + [(s0 + 8.0, side * W, -0.3)])
            high = im.add([(im.v[i].x, side * W, 2.0) for i in low])
            for a in range(len(low) - 1):
                f = (low[a], low[a + 1], high[a + 1], high[a]); im.face(f if side < 0 else tuple(reversed(f)), "stone")
            if side > 0:
                far = im.add([(im.v[i].x, -W, im.v[i].z) for i in low])
                for a in range(1, len(low) - 2): im.face((low[a], low[a + 1], far[a + 1], far[a]), "stone2")
        o, i2 = side * (W + 0.15), side * (W - 0.35)
        A = [im.add([(x, y, 2.0 + z) for x in (-L, L)]) for y, z in ((o, -0.25), (o, 0.6), (i2, 0.6), (i2, 0.0))]
        for a, b in zip(A, A[1:]): im.bridge(a, b, "stone2", closed=False)
        if level != "far":
            K.tube(im, [(-L, side * W, 1.6), (-L, side * W, 4.4)], 0.16, seg=4, mat="lamp", caps=False); T.gem(im, (-L, side * W, 4.7), 0.42, "star")
            box(im, 0, side * W, -0.3, 0.9, 0.9, 2.4, "stone")
    im.face(im.add([(-L, -W, 2.0), (L, -W, 2.0), (L, W, 2.0), (-L, W, 2.0)]), "court")
    return im


def belltower(level):
    """A bell tower of the drowned capital: worn stone with a tide line, a green bronze bell under its arches, a broken verdigris dome; water stands round its foot."""
    im = IM("belltower-" + level)
    seg = dict(near=12, mid=8, far=5)[level]
    box(im, 0, 0, -0.2, 3.0, 2.8, 1.5, "moss"); box(im, 0, 0, 1.3, 2.7, 2.5, 5.0, "old1"); box(im, 0, 0, 6.3, 3.2, 3.0, 0.45, "old2")
    for x in (-1.15, 1.15):
        for y in (-1.05, 1.05): box(im, x, y, 6.75, 0.55, 0.55, 2.3, "old1")
    box(im, 0, 0, 9.05, 3.2, 3.0, 0.45, "old2")
    dome(im, 0, 0, 9.5, 1.42, level, "verdigris", 1.25)
    if level != "far":
        K.lathe(im, [(0.80, 0.0), (0.62, 0.35), (0.46, 1.05), (0.0, 1.35)], seg=seg, mat="bronze", axis_matrix=MOVE(0, -0.1, 7.15))
        T.gem(im, (0, 0, 11.5), 0.26, "cap")
        for z in (2.6, 4.5): quad(im, MOVE(0, 0, 0), 0, z, 0.62, 0.95, 1.27, "door", True)
        for i, (x, y) in enumerate(((-2.1, -0.9), (1.9, -1.3), (2.2, 0.8))): box(im, x, y, -0.2, 0.9, 0.7, 0.55, "old2", 25 * i)
    else: box(im, 0, 0, 6.75, 1.3, 1.2, 2.3, "bronze")
    return im


def seagate(level):
    """The Sea Gate of the Low City: the great harbour arch between two towers, one of them broken."""
    im = IM("seagate-" + level)
    for sx, h in ((-1, 10.5), (1, 8.2)):
        box(im, sx * 6.4, 0, -0.2, 4.4, 4.0, 1.6, "moss"); box(im, sx * 6.4, 0, 1.4, 4.0, 3.6, h - 1.4, "old1")
        box(im, sx * 6.4, 0, h, 4.6, 4.2, 0.6, "old2")
        if level != "far":
            for z in (3.4, 6.0): quad(im, MOVE(sx * 6.4, 0, 0), 0, z, 0.8, 1.2, 1.82, "door", True)
    K.lathe(im, [(3.2, -0.05), (0.0, 3.4)], seg=4, mat="verdigris", axis_matrix=MOVE(-6.4, 0, 11.1) @ ROT("Z", 45))
    if level != "far":
        for x, y, h in ((5.0, -1.3, 1.6), (7.4, 1.2, 0.9), (7.8, -1.2, 0.5)): box(im, x, y, 8.8, 1.1, 1.0, h, "old1")
    m = dict(near=10, mid=6, far=4)[level]                       # the arch
    for y0, sgn in ((-1.2, -1), (1.2, 1)):
        inner = im.add([(-4.4 * math.cos(math.pi * k / m), y0, 2.4 + 4.4 * math.sin(math.pi * k / m)) for k in range(m + 1)])
        outer = im.add([(-4.4 * math.cos(math.pi * k / m), y0, 8.4) for k in range(m + 1)])
        for k in range(m):
            f = (inner[k], inner[k + 1], outer[k + 1], outer[k]); im.face(f if sgn < 0 else tuple(reversed(f)), "old1")
        if sgn < 0: keep = (inner, outer)
        else:
            im.bridge(inner, keep[0], "old2", closed=False); im.bridge(keep[1], outer, "old2", closed=False)
    box(im, 0, 0, 8.4, 9.4, 3.0, 0.7, "old2")
    if level != "far":
        K.lathe(im, [(1.05, 0.0), (1.05, 0.35), (0.0, 0.35)], seg=12 if level == "near" else 7, mat="verdigris", axis_matrix=MOVE(0, -1.25, 7.55) @ ROT("X", 90))
        T.gem(im, (0, -1.75, 7.35), 0.38, "cap")
        for x in (-3.0, 0.0, 2.2): box(im, x, 0, 9.1, 0.9, 1.2, 0.8, "old1")
    return im


def milestone(level):
    im = IM("milestone-" + level)
    box(im, 0, 0, 0, 1.2, 0.9, 0.35, "old2")
    K.lathe(im, [(0.52, 0.0), (0.46, 1.5), (0.26, 1.95), (0.0, 2.05)], seg=dict(near=8, mid=6, far=4)[level], mat="old1", axis_matrix=MOVE(0, 0, 0.35))
    if level == "near": box(im, 0, -0.44, 1.0, 0.5, 0.12, 0.6, "lapis")
    return im


def drowned(level):
    """A drowned quarter, 30 across: paved streets shimmering under clear water, roofs of which only the upper half stands dry, open walls, a stair turret. Tiles beside others of its kind."""
    im, rnd = IM("drowned-" + level), random.Random(9)
    def flat(x0, y0, x1, y1, z, mat): im.face(im.add([(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)]), mat)
    flat(-15, -15, 15, 15, 0.02, "deep")
    for a in (-15.0, 0.0, 15.0):                                # streets, 3 wide, at the edges half of it
        w = 1.6
        flat(max(-15, a - w), -15, min(15, a + w), 15, 0.05, "shallow"); flat(-15, max(-15, a - w), 15, min(15, a + w), 0.06, "shallow")
    for bx in (-7.5, 7.5):
        for by in (-7.5, 7.5):                                 # four blocks, each four wings round a court
            for k, (dx, dy, w, d, turn) in enumerate(((0.0, 4.1, 11.4, 3.2, 0), (0.0, -4.1, 11.4, 3.2, 0), (-4.1, 0.0, 4.9, 3.2, 90), (4.1, 0.0, 4.9, 3.2, 90))):
                x, y, tone = bx + dx, by + dy, ("roofu1", "roofu2")[(k + int(bx > 0) + 2 * int(by > 0)) % 2]
                gone = rnd.random() < 0.22
                hw, hd = (w / 2, d / 2) if turn == 0 else (d / 2, w / 2)
                flat(x - hw, y - hd, x + hw, y + hd, 0.08 + 0.01 * k, tone + "wet")
                if gone:
                    for q in (-1, 1):
                        if turn == 0: box(im, x, y + q * (hd - 0.25), 0, w, 0.5, 0.35 + 0.4 * rnd.random(), "old1")
                        else: box(im, x + q * (hw - 0.25), y, 0, 0.5, w, 0.35 + 0.4 * rnd.random(), "old1")
                else:
                    cut = rnd.uniform(0.0, 0.35) * w if rnd.random() < 0.5 else 0.0
                    ox = cut / 2 * rnd.choice((-1, 1))
                    gable(im, x + (ox if turn == 0 else 0), y + (0 if turn == 0 else ox), 0.02, w - cut - 0.3, d * 0.62, 1.05, tone, "old1", turn, 0.0)
                    if level == "near" and k < 2: box(im, x + rnd.uniform(-3.5, 3.5), y + 0.3, 0.2, 0.7, 0.7, 1.6, "old2")
    if level != "far":
        tower(im, 2.6, 2.6, 0.95, 4.2, None, level, None, "old1", True)
        for x, y in ((-1.0, -2.4), (0.9, -9.5), (9.0, 1.0), (-9.4, -0.8)): box(im, x, y, 0, 0.7, 0.6, 0.3, "old2", 30 * x)
    return im


def rough(im, R, S, prof, n, seed, mats, wob=0.07):
    """Rings of an uneven round: prof = (radius share, height, how uneven); mats between them. Returns the rings."""
    rnd = random.Random(seed)
    w = [rnd.uniform(-1, 1) for _ in range(n)]; w2 = [rnd.uniform(-1, 1) for _ in range(n)]
    rings = []
    for q, z, u in prof:
        rings.append(im.add([(R * (q + wob * u * w[k]) * math.cos(2 * math.pi * k / n), R * S * (q + wob * u * w[k]) * math.sin(2 * math.pi * k / n), z + 0.35 * u * w2[k]) for k in range(n)]))
    for a, b, m in zip(rings, rings[1:], mats): im.bridge(a, b, m)
    return rings


def sinkhole(kind, level):
    """A round hole in the Hollow Tors' stone, 20 in radius: a pale lip, two bands of rock with a ledge, below it a garden, a pool, or the Gulp, where a river falls into the dark."""
    im = IM(f"sinkhole-{kind}-{level}")
    n, R, S = dict(near=30, mid=18, far=11)[level], 20.0, 0.86
    deep = 13.0 if kind == "gulp" else 9.0
    r = rough(im, R, S, [(1.13, -0.05, 1.0), (1.05, 0.85, 1.0), (0.97, 0.7, 1.0), (0.94, -deep * 0.42, 0.9), (0.87, -deep * 0.46, 1.1), (0.84, -deep, 0.8)], n, 4, ["tor1", "tor1", "tor2", "tor1", "tor3"])
    floor = {"garden": "green", "water": "poolb", "gulp": "abyss"}[kind]
    im.fan(r[-1], (0, 0, -deep), floor)
    rnd = random.Random(8)
    def under(model, x, y, s=1.0): im.merge(model, MOVE(x, y, -deep) @ Matrix.Scale(s, 4))
    if kind == "garden":
        if level != "far":
            pond = im.add([(5.5 + 4.2 * math.cos(2 * math.pi * k / 10), 3.5 + 2.6 * math.sin(2 * math.pi * k / 10), -deep + 0.5) for k in range(10)]); im.fan(pond, (5.5, 3.5, -deep + 0.5), "poolb")
        for i, (x, y) in enumerate(((-9, 6), (-4, 9), (2, 10.5), (-11, 0), (-5.5, 3), (11, 7.5), (12.5, 0.5), (-9.5, -5.5), (7, -3.5), (0, -1.5))):
            if level == "near" or i % (2 if level == "mid" else 3) == 0: under(T.tree("broad", i % 3, "mid" if level == "near" else "far"), x, y, rnd.uniform(0.85, 1.2))
    elif kind == "water":
        if level != "far":
            for x, y, w in ((-5, 4, 6), (4, 7, 5), (6, 0, 7)): im.face(im.add([(x - w / 2, y, -deep + 0.45), (x, y - 0.35, -deep + 0.45), (x + w / 2, y, -deep + 0.45), (x, y + 0.35, -deep + 0.45)]), "foam")
        for i, (x, y, q) in enumerate(((-11, 5, 1.7), (9.5, 8.5, 1.4), (12, 2, 1.0))): 
            if level != "far": b = IM("b"); boulder(b, 0, 0, 0, q, "tor1", 70 + i, level); under(b, x, y)
    else:                                                      # the river comes in from the north-east and falls
        A = im.add([(4.4, 25.0, 0.95), (11.0, 25.0, 0.95), (9.6, 15.4, 1.05), (3.6, 15.4, 1.05)]); im.face(A, "poolb")
        c = dict(near=6, mid=4, far=2)[level]                   # strands of blue and white
        for k in range(c):
            x0, x1 = 3.6 + 6.0 * k / c, 3.6 + 6.0 * (k + 1) / c
            p = [im.add([(x0 + (x0 - 6.6) * f, y, z), (x1 + (x1 - 6.6) * f, y, z)]) for y, z, f in ((15.4, 1.05, 0.0), (13.2, -0.8, 0.02), (11.6, -deep * 0.5, 0.10), (10.6, -deep + 0.4, 0.22))]
            for u, v in zip(p, p[1:]): im.face((v[0], v[1], u[1], u[0]), "foam" if k % 2 else "poolb")
        pool = im.add([(6.6 + 6.6 * math.cos(2 * math.pi * k / 12), 8.4 + 3.8 * math.sin(2 * math.pi * k / 12), -deep + 0.45) for k in range(12)]); im.fan(pool, (6.6, 8.4, -deep + 0.45), "poolb")
        if level != "far":
            for i, (x, y, q) in enumerate(((3.0, 9.6, 1.1), (5.0, 8.9, 1.5), (7.0, 8.7, 1.8), (9.0, 9.0, 1.5), (10.6, 9.7, 1.0))): boulder(im, x, y, -deep + 0.4, q, "foam", 50 + i, level, 0.9)
    if level == "near":                                        # stones and bushes on the lip, creepers down the wall
        for i in range(7):
            a = 2 * math.pi * (i + rnd.random() * 0.7) / 7
            boulder(im, R * 1.10 * math.cos(a), R * S * 1.10 * math.sin(a), 0.2, rnd.uniform(0.7, 1.4), "tor1" if i % 2 else "tor2", 90 + i, level)
        for a in (62, 88, 131, 38) if kind != "gulp" else (118, 142):
            x, y, w, h = R * 0.955 * math.cos(math.radians(a)), R * S * 0.955 * math.sin(math.radians(a)), rnd.uniform(1.4, 2.4), rnd.uniform(3.0, 6.0)
            im.face(im.add([(x - w / 2, y - 0.5, 0.7), (x + w / 2, y - 0.5, 0.7), (x + w * 0.3, y - 0.9, 0.7 - h), (x - w * 0.1, y - 0.9, 0.3 - h * 1.2), (x - w * 0.4, y - 0.9, 0.7 - h * 0.7)]), "green")
    return im


def crater(kind, level):
    """A pit where a star fell, 20 in radius: a raised rim of rust-red earth and a bowl; fresh: a star shard glowing in it; old: grown over, with a pond."""
    im, n, R, S = IM(f"crater-{kind}-{level}"), dict(near=28, mid=17, far=10)[level], 20.0, 0.86
    old = kind == "old"
    a, b = ("turf1", "turf2") if old else ("ore1", "ore2")
    r = rough(im, R, S, [(1.20, -0.05, 0.6), (1.02, 1.7, 1.3), (0.93, 1.5, 1.2), (0.66, -2.4, 0.7), (0.34, -4.6, 0.4)], n, 12, [a, a, b, a if old else "ore3"], 0.06)
    im.fan(r[-1], (0, 0, -4.7), "poolb" if old else "ore3")
    rnd = random.Random(3)
    if not old:
        T.gem(im, (0, 0.4, -2.6), 2.1, "star")
        if level != "far":
            for i, (x, y, q) in enumerate(((-2.8, -0.9, 0.9), (2.7, -1.0, 1.1), (1.5, 2.4, 0.8))): T.gem(im, (x, y, -3.9), q, "star")
            for k in range(6 if level == "near" else 3):          # cracks of light in the bowl
                t = 2 * math.pi * (k + rnd.random() * 0.5) / (6 if level == "near" else 3); c, s = math.cos(t), math.sin(t)
                im.face(im.add([(R * 0.30 * c - 0.35 * s, R * S * 0.30 * s + 0.35 * c, -4.35), (R * 0.30 * c + 0.35 * s, R * S * 0.30 * s - 0.35 * c, -4.35), (R * 0.60 * c, R * S * 0.60 * s, -2.45)]), "star")
    if level != "far":
        for i in range(8 if level == "near" else 4):
            t = 2 * math.pi * (i + rnd.random() * 0.6) / (8 if level == "near" else 4)
            if old and i % 2: im.merge(T.tree("scrub", i % 3, "mid" if level == "near" else "far"), MOVE(R * 1.08 * math.cos(t), R * S * 1.08 * math.sin(t), 0.9))
            else: boulder(im, R * 1.05 * math.cos(t), R * S * 1.05 * math.sin(t), 1.1, rnd.uniform(0.8, 1.6), "iron" if not old else "rock1", 40 + i, level)
    return im


def firstpit(level):
    """The First Pit, 134 in radius: seven terraces dug down round the first fallen star, a road winding to the bottom, cranes on the ledges, the star's core glowing below. Ironfall stands on its rim."""
    im, n, R, S = IM("firstpit-" + level), dict(near=56, mid=30, far=16)[level], 134.0, 0.80
    steps, deep = dict(near=7, mid=5, far=3)[level], 46.0
    prof, mats = [(1.09, -0.05, 0.4), (1.02, 3.2, 0.7), (0.985, 2.8, 0.7)], ["ore1", "ore1"]
    for i in range(steps):
        q, z = 0.985 - 0.70 * (i + 0.35) / steps, -deep * (i + 1) / steps
        prof += [(q, z, 0.35), (0.985 - 0.70 * (i + 1) / steps, z - 0.4, 0.35)]
        mats += [("ore2", "ore1", "ore4")[i % 3], ("ore4", "ore3", "ore1")[i % 3]]
    r = rough(im, R, S, prof, n, 21, mats, 0.030)
    im.fan(r[-1], (0, 0, -deep - 0.6), "ore3")
    m = dict(near=70, mid=34, far=0)[level]                     # the winding road
    def spot(q, a):
        i = max(0.0, min(steps - 0.001, (0.985 - q) / 0.70 * steps)); k = int(i)
        return (R * q * math.cos(a), R * S * q * math.sin(a), -deep * (k + 1) / steps + 0.5)
    for k in range(steps if m else 0):                         # a ramp down each wall, one further round than the last, with a cart on some
        q1, q0 = 0.985 - 0.70 * (k + 0.05) / steps, 0.985 - 0.70 * (k + 0.95) / steps
        z1, z0 = (0.4 if k == 0 else -deep * k / steps), -deep * (k + 1) / steps
        a, da = math.radians(58 + 37 * k * (1 if k % 2 else -1.0) + (180 if k % 3 == 2 else 0)), math.radians(17)
        at = lambda q, t, z: (R * q * math.cos(t), R * S * q * math.sin(t), z)
        w = 0.026
        f = im.add([at(q1, a, z1 + 0.3), at(q1 - w, a, z1 + 0.3), at(q0 + 0.055, a + da, z0 + 0.4), at(q0 + 0.055 - w, a + da, z0 + 0.4), at(q1, a, z0), at(q1 - w, a, z0)])
        im.face((f[0], f[1], f[3], f[2]), "court"); im.face((f[1], f[5], f[3]), "ore2"); im.face((f[0], f[2], f[4]), "ore2")
    T.gem(im, (0, 0, -deep + 7.0), 11.0, "star")
    if level != "far":
        for x, y, q in ((-13, -4, 5.0), (12, -5, 6.0), (8, 9, 4.0), (-9, 8, 4.5)): T.gem(im, (x, y, -deep + 1.5), q, "star")
        for k, (a, q) in enumerate(((100, 0.80), (152, 0.60), (28, 0.70), (118, 0.47))):  # cranes
            x, y, z = spot(q, math.radians(a)); d = 1 if x < 0 else -1
            K.tube(im, [(x, y, z), (x, y, z + 15)], 0.8, seg=4, mat="beam", caps=False); K.tube(im, [(x - 4 * d, y, z + 11), (x + 13 * d, y - 2, z + 16)], 0.65, seg=4, mat="beam", caps=False)
            K.tube(im, [(x + 12 * d, y - 2, z + 15.6), (x + 12 * d, y - 2, z + 6)], 0.22, seg=3, mat="iron", caps=False); box(im, x + 12 * d, y - 2, z + 3.4, 3.4, 2.6, 2.6, "plank"); box(im, x, y, z, 5, 3.6, 2.4, "roof1")
        for k, (a, q) in enumerate(((-60, 0.80), (200, 0.80), (75, 0.62), (170, 0.45))):
            x, y, z = spot(q, math.radians(a)); P.house(im, 0, 0, 0.01, 0.01, "roof1", 0, 0.01, "far") if False else gable(im, x, y, z + 3.2, 7.0, 4.6, 3.0, "roof2", "wall1", 10 * k, 0.6); box(im, x, y, z, 7.0, 4.6, 3.2, "wall1", 10 * k)
    return im


RIFT = []


def in_rift(x, y):
    """Whether a point lies inside the chasm's rim (only once rift() was built)."""
    if not RIFT: return False
    for ((x0, y0), (x1, y1)), (h0, h1) in zip(zip(RIFT[0], RIFT[0][1:]), zip(RIFT[1], RIFT[1][1:])):
        if x0 <= x <= x1:
            t = (x - x0) / (x1 - x0); d, h = y - (y0 + (y1 - y0) * t), h0 + (h1 - h0) * t
            return -h * 1.05 < d < h * 1.22
    return False


def rift(level):
    """The Abyssal Rift of Gloamfen, 300 long: a jagged chasm, violet-black, a red glow at its bottom, black crystals leaning over its edges, side cracks running out."""
    im, rnd = IM("rift-" + level), random.Random(77)
    N, L = 36, 150.0                                            # one path for all levels, each taking every first, second or fourth point of it
    path = [(-L + 2 * L * k / N, 11 * math.sin(k * 11.66 / N + 0.4) + rnd.uniform(-4, 4) * (0 < k < N)) for k in range(N + 1)]
    wide = [max(0.0, 21 * math.sin(math.pi * k / N) ** 0.65 * rnd.uniform(0.72, 1.25)) if 0 < k < N else 0.0 for k in range(N + 1)]
    step = dict(near=1, mid=2, far=4)[level]
    mid, half, n = path[::step], wide[::step], N // step
    RIFT[:] = [mid, half]
    def row(q, z, j=0.0): 
        up = im.add([(x, y + h * q + rnd.uniform(-j, j) * (h > 0), z * min(1.0, h / 9)) for (x, y), h in zip(mid, half)]); dn = im.add([(x, y - h * q * 0.9 + rnd.uniform(-j, j) * (h > 0), z * min(1.0, h / 9)) for (x, y), h in zip(mid, half)])
        return up, dn
    rows = [row(1.55, 0.06, 1.6), row(1.10, 1.9, 1.2), row(0.92, 1.3, 0.8), row(0.66, -13.0, 0.8), row(0.40, -24.0, 0.4), row(0.0, -28.0)]
    for (a, b), (c, d), m in zip(rows, rows[1:], ("rift1", "rift1", "rift2", "rift3", "heart")):
        im.bridge(a, c, m, closed=False); im.bridge(d, b, m, closed=False)
    count = dict(near=34, mid=16, far=7)[level]                   # the crystals
    for i in range(count):
        k = rnd.randrange(2, n - 1); (x, y), h = mid[k], half[k]; side = 1 if i % 3 else -1
        q = rnd.uniform(3.0, 8.5) * (1.0 if side > 0 else 0.7); lean = rnd.uniform(-22, 22)
        K.lathe(im, [(q * 0.20, -0.6), (q * 0.27, q * 0.55), (0.0, q * 1.35)], seg=5 if level == "near" else 4, mat="shard1" if i % 4 else "shard2", axis_matrix=MOVE(x + rnd.uniform(-4, 4), y + side * (h * 1.18 + rnd.uniform(0, 4)), 0.6) @ ROT("Y", lean))
    if level != "far":
        for i in range(11 if level == "near" else 6):             # side cracks, glowing thinly
            k = 2 + round((n - 4) * (i + 0.5) / (11 if level == "near" else 6)); (x, y), h = mid[k], half[k]; s = 1 if i % 2 else -1
            p, w = [(x, y + s * h * 1.3)], 1.6
            for _ in range(3): p.append((p[-1][0] + rnd.uniform(-7, 7), p[-1][1] + s * rnd.uniform(4, 9)))
            for m, (u, v) in enumerate(zip(p, p[1:])): im.face(im.add([(u[0] - w * (1 - m / 3), u[1], 0.12), (u[0] + w * (1 - m / 3), u[1], 0.12), (v[0] + w * (1 - (m + 1) / 3), v[1], 0.12), (v[0] - w * (1 - (m + 1) / 3) - 0.05, v[1], 0.12)]), "heart" if m == 0 else "rift2")
    return im


def lavalake(level):
    """The lake of fire in Cinder Isle's caldera, 130 wide: molten, with plates of dark crust drifting on it and a rim of black rock."""
    im, n, R, S = IM("lavalake-" + level), dict(near=40, mid=22, far=12)[level], 62.0, 0.86
    r = rough(im, R, S, [(1.16, -0.1, 0.8), (1.06, 5.0, 1.6), (0.98, 4.0, 1.4), (0.93, -1.2, 0.8)], n, 31, ["lavarock1", "lavarock1", "lavarock2"], 0.05)
    im.fan(im.add([(im.v[i].x * 1.02, im.v[i].y * 1.02, -1.2) for i in r[-1]]), (0, 0, -1.2), "lava")
    rnd = random.Random(14)
    spots = P.scatter(rnd, dict(near=22, mid=13, far=6)[level], R * 0.80, S, 4.0, dict(near=16.5, mid=20, far=27)[level])
    for i, (x, y) in enumerate(spots):
        q, m = rnd.uniform(5.0, 8.2) * dict(near=1.0, mid=1.25, far=1.8)[level], dict(near=7, mid=6, far=5)[level]
        a = [2 * math.pi * k / m + rnd.uniform(-0.25, 0.25) for k in range(m)]; w = [q * rnd.uniform(0.75, 1.15) for _ in a]
        ring = im.add([(x + e * 1.32 * math.cos(t), y + e * 1.32 * 0.8 * math.sin(t), -1.12) for t, e in zip(a, w)]); im.cap(ring, "lava2")
        lo, hi = (im.add([(x + e * f * math.cos(t), y + e * f * 0.8 * math.sin(t), z) for t, e in zip(a, w)]) for f, z in ((1.0, -1.05), (0.90, -0.30)))
        im.bridge(lo, hi, "ember2" if level != "far" else "crust1"); im.cap(hi, "crust1" if i % 3 else "crust2")
    if level != "far":
        for i, (x, y, h) in enumerate(((9, 4, 13), (14, 2, 8), (4, 1, 6), (-31, 12, 7), (31, -14, 5))):                                             # black needles out of the fire
            K.lathe(im, [(h * 0.34, -1.2), (h * 0.20, h * 0.5), (0.0, h)], seg=6 if level == "near" else 5, mat="lavarock1", axis_matrix=MOVE(x, y, 0) @ ROT("Y", (-6, 9, -12, 5, -5)[i]))
        for i in range(12 if level == "near" else 6):
            t = 2 * math.pi * i / (12 if level == "near" else 6) + rnd.random() * 0.4; q = rnd.uniform(2.5, 5.5)
            K.lathe(im, [(q * 0.55, -0.5), (q * 0.36, q * 0.7), (0.0, q * 1.5)], seg=5, mat="lavarock1" if i % 2 else "lavarock2", axis_matrix=MOVE(R * 1.07 * math.cos(t), R * S * 1.07 * math.sin(t), 3.6) @ ROT("Y", rnd.uniform(-14, 14)))
    return im


PLACES = {"lighthouse": lighthouse, "pyramid": pyramid, "wreck": wreck, "bridge": bridge, "belltower": belltower, "seagate": seagate, "milestone": milestone, "drowned": drowned, "firstpit": firstpit, "rift": rift, "lavalake": lavalake, "causeway": causeway,
          **{f"sink-{k}": (lambda level, k=k: sinkhole(k, level)) for k in ("garden", "water", "gulp")}, **{f"crater-{k}": (lambda level, k=k: crater(k, level)) for k in ("fresh", "old")}}
HOLES = {"sink-garden": (20, 0.86), "sink-water": (20, 0.86), "sink-gulp": (20, 0.86), "crater-fresh": (20, 0.86), "crater-old": (20, 0.86), "firstpit": (134, 0.80), "lavalake": (62, 0.86)}   # where the ground opens
P.COL.update(COL)
P.GLOW.update(GLOW)
P.PLACES.update(PLACES)
