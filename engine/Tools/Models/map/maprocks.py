# maprocks.py: the map's rocks (GM4 step C7, part 2; approved: GM4-93). Units, levels and slots as maprelics.py; z up, the front to the south (-Y).
import math, random
import maptrees as T
from maptrees import K, IM, MOVE, ROT
from mathutils import Matrix, Vector
from maprelics import tuft, heap, cut, rock

# boulder1-3: a region's stone, light, second and dark; bouldertop: what the flat tops show (the stone itself, snow, sand); spoil: the ground thrown up round a thing; gap: the floor of a crack. The sea arch's foam is maplandmarks.py's
COL = dict(boulder1=("#cdc5b6", "#8d8479"), boulder2=("#b8b0a4", "#7c7470"), boulder3=("#968d86", "#655d5f"), bouldertop=("#d9d2c4", "#978e84"), spoil=("#b6cf74", "#87a254"), gap=("#5b5663", "#454050"),
           glass1=("#5a4f6b", "#2f2839"), glass2=("#8a7ca6", "#4a4059"), salt1=("#f3faf3", "#a9c4c2"), salt2=("#dcebe4", "#90adb0"), ledge=("#a5c763", "#6f9148"), stem=("#8fb552", "#5c8240"), stem2=("#a6c65e", "#6f9148"),
           crackfern1=("#8fb552", "#5c8240"), crackfern2=("#a6c65e", "#6f9148"),
           swell=("#a9d468", "#83b552"), pit1=("#a98a63", "#75594a"), pit2=("#8d6f55", "#604a43"), pit3=("#75604f", "#54433f"))


def poly(n, rx, ry, seed, lo=0.86, hi=1.13, a0=None):
    """An uneven n-cornered outline round the origin."""
    rnd = random.Random(seed); a0 = rnd.uniform(0, 6.28) if a0 is None else math.radians(a0)
    k = [rnd.uniform(lo, hi) for _ in range(n)]
    return [(rx * k[i] * math.cos(a0 + 2 * math.pi * i / n), ry * k[i] * math.sin(a0 + 2 * math.pi * i / n)) for i in range(n)]


def hewn(im, M, pts, rows, mats, top, slope=(0.0, 0.0), shift=(0.0, 0.0)):
    """A stone from an outline: rows (size, height[, slope to the east, offset east, offset north]) from the foot up, sized round the outline's middle; mats: one, or one a band; slope: how its top rises to the east and north; shift: how far its top stands off."""
    cx, cy, H = sum(p[0] for p in pts) / len(pts), sum(p[1] for p in pts) / len(pts), rows[-1][1]
    prev = None
    for i, row in enumerate(rows):
        q, z = row[:2]; t = max(0.0, z / H)
        sx, sy, ox, oy = (row[2], 0.0, row[3], row[4]) if len(row) > 2 else (slope[0] * t, slope[1] * t, shift[0] * t, shift[1] * t)
        r = im.add([M @ Vector((cx + (x - cx) * q + ox, cy + (y - cy) * q + oy, z + sx * (x - cx) * q + sy * (y - cy) * q)) for x, y in pts])
        if prev: im.bridge(prev, r, mats if isinstance(mats, str) else mats[i - 1])
        prev = r
    im.cap(prev, top)


def crag(im, x, y, rx, ry, h, level, seed, mat="boulder1", top="bouldertop", q=0.58, shift=(0.0, 0.0), slope=(0.0, 0.0), n=None, turn=0.0, belly=0.42, a0=None):
    """A boulder of few large planes with a flat top."""
    n = n or dict(near=7, mid=6, far=5)[level]
    rows = [(0.95, -0.08), (1.0, h * belly), (q, h)] if level == "near" else [(1.0, -0.08), (q, h)]
    hewn(im, MOVE(x, y, 0) @ ROT("Z", turn), poly(n, rx, ry, seed, a0=a0), rows, mat, top, slope, shift)


def splinter(im, foot, d, length, w, level, turn=0.0, thin=0.55, mats=("glass1", "glass2"), blunt=False):
    """A blade of stone glass or iron: four sides to a point, one of them brighter; blunt: broken off."""
    d = Vector(d).normalized(); a = Vector((math.cos(math.radians(turn)), math.sin(math.radians(turn)), 0)); a = (a - d * a.dot(d)).normalized(); b = d.cross(a); foot = Vector(foot)
    ring = lambda t, q: im.add([foot + d * length * t + a * i * w * q + b * j * w * q * thin for i, j in ((-1, 0), (0, -1), (1, 0), (0.15, 1))])
    rows = [ring(-0.10, 0.62), ring(0.34, 1.0)] if level == "near" else [ring(-0.10, 0.85)]
    if blunt: rows.append(im.add([foot + d * length * t + a * i * w * 0.62 + b * j * w * 0.62 * thin for i, j, t in ((-1, 0, 1.0), (0, -1, 0.86), (1, 0, 0.72), (0.15, 1, 0.92))]))
    face = lambda k: mats[1] if k == 0 else mats[0]
    for p, r in zip(rows, rows[1:]):
        for k in range(4): im.face((p[k], p[(k + 1) % 4], r[(k + 1) % 4], r[k]), face(k))
    if blunt: im.cap(rows[-1], mats[1]); return
    tip = im.add([foot + d * length + a * w * 0.12])[0]
    for k in range(4): im.face((rows[-1][k], rows[-1][(k + 1) % 4], tip), face(k))


def prism(im, foot, d, length, r, level, mats=("salt1", "salt2"), turn=0.0, point=0.30, blunt=False, off=(0.42, 0.18)):
    """A six-sided crystal with a pointed end a little out of the middle."""
    n = dict(near=6, mid=5, far=4)[level]; d = Vector(d).normalized(); a = Vector((1, 0, 0)) if abs(d.x) < 0.9 else Vector((0, 1, 0)); a = (a - d * a.dot(d)).normalized(); b = d.cross(a); foot = Vector(foot)
    ring = lambda t, q: im.add([foot + d * length * t + (a * math.cos(2 * math.pi * k / n + math.radians(turn)) + b * math.sin(2 * math.pi * k / n + math.radians(turn))) * r * q for k in range(n)])
    low, up = ring(-0.1, 0.86), ring(1 - point, 1.0)
    for k in range(n): im.face((low[k], low[(k + 1) % n], up[(k + 1) % n], up[k]), mats[k % 2])
    if blunt: q = ring(1 - point + 0.03, 0.80); im.bridge(up, q, mats[0]); im.cap(q, mats[1]); return
    tip = im.add([foot + d * length + a * r * off[0] + b * r * off[1]])[0]
    for k in range(n): im.face((up[k], up[(k + 1) % n], tip), mats[(k + 1) % 2])


# ---------------------------------------------------------------------------------------------- rocks
def rock_boulder(level):
    """A boulder that has always lain here: a broad flat top, a smaller stone in its lee, grass at its foot."""
    im = IM("rock-1-" + level)
    crag(im, -0.15, 0.10, 1.55, 1.25, 1.75, level, 3, shift=(0.16, 0.06), slope=(-0.10, 0.10))
    if level != "far": crag(im, 1.42, -0.42, 0.72, 0.60, 0.82, level, 8, mat="boulder2", q=0.62, slope=(0.12, 0.0), n=6 if level == "near" else 5)
    if level == "near": crag(im, -1.42, -0.74, 0.34, 0.30, 0.34, level, 12, mat="boulder2", n=5)
    if level != "far": tuft(im, -1.62, -0.18, 0.55, level, 21, mats=("stem", "stem2")); 
    if level == "near": tuft(im, 0.62, -1.18, 0.42, level, 22, mats=("stem", "stem2"), count=4)
    return cut(im)


def rock_split(level):
    """A long stone that frost has split across: the halves have leaned apart, a tuft grows between them."""
    im = IM("rock-2-" + level)
    W, E = [(-2.00, 0.05), (-1.35, -0.78), (-0.42, -0.86), (-0.16, -0.20), (-0.30, 0.72), (-1.25, 0.86)], [(0.10, -0.90), (0.98, -0.84), (1.72, -0.15), (1.36, 0.62), (0.40, 0.80), (0.14, 0.05)]
    if level == "far": W, E = [W[0], W[1], W[2], W[4]], [E[0], E[1], E[2], E[4]]
    rows = lambda h: [(0.97, -0.08), (1.0, h * 0.5), (0.74, h)] if level == "near" else [(1.0, -0.08), (0.74, h)]
    hewn(im, ROT("Z", -8), W, rows(1.62), "boulder1", "bouldertop", slope=(0.30, 0.05), shift=(-0.14, 0.0))
    hewn(im, MOVE(0.22, -0.30, 0) @ ROT("Z", -24), E, rows(0.66), "boulder2", "bouldertop", slope=(-0.16, 0.06), shift=(0.16, -0.05))
    if level != "far":
        tuft(im, 0.02, -0.62, 0.72, level, 31, mats=("stem", "stem2")); crag(im, -1.85, -1.05, 0.44, 0.36, 0.42, level, 33, mat="boulder2", n=5)
    return cut(im)


def rock_lean(level):
    """Three stones: a tall one has slid against its neighbour, a low one lies before them."""
    im = IM("rock-3-" + level)
    n = dict(near=6, mid=5, far=4)[level]
    crag(im, 0.92, 0.12, 1.10, 0.92, 0.98, level, 41, mat="boulder2", q=0.66, slope=(-0.14, 0.06))
    rows = [(0.95, -0.5), (1.0, 1.2), (0.84, 2.45), (0.46, 2.95)] if level == "near" else [(1.0, -0.5), (0.88, 2.35), (0.46, 2.95)] if level == "mid" else [(1.0, -0.5), (0.60, 2.95)]
    hewn(im, MOVE(-0.86, 0.12, 0) @ ROT("Y", 27) @ ROT("X", 4) @ ROT("Z", 12), poly(n, 0.62, 0.98, 46, 0.80, 1.16), rows, "boulder1", "bouldertop", slope=(-0.55, 0.62))
    if level != "far": crag(im, 0.02, -1.08, 0.56, 0.42, 0.42, level, 47, mat="boulder1", q=0.66, n=6 if level == "near" else 5); tuft(im, -1.28, -0.62, 0.56, level, 48, mats=("stem", "stem2"))
    if level == "near": tuft(im, 1.62, -0.48, 0.44, level, 49, mats=("stem", "stem2"), count=4)
    return cut(im)


# ---------------------------------------------------------------------------------------------- shards and crystals
def shard_burst(level):
    """Black splinters driven up through the ground, fanned out from one root, the ground broken round them."""
    im = IM("shard-1-" + level)
    if level != "far": heap(im, 0.05, -0.05, 1.45, 1.10, 0.34, "spoil", level, 51, seg=8 if level == "near" else 6, rows=((1.0, 0.0), (0.62, 0.8)) if level == "near" else ((1.0, 0.0),))
    S = (((0.05, 0.10, 0), (0.10, 0.02, 1), 3.55, 0.52, 20), ((-0.42, 0.0, 0), (-0.52, 0.02, 1), 2.55, 0.42, -15), ((0.62, 0.02, 0), (0.62, 0.10, 1), 2.05, 0.40, 40), ((0.98, -0.30, 0), (0.34, -0.10, 1), 1.45, 0.28, 5), ((-0.98, 0.12, 0), (-0.80, 0.18, 1), 1.10, 0.25, 30))
    for f, d, l, w, t in S[:dict(near=5, mid=4, far=3)[level]]: splinter(im, f, d, l, w, level, t)
    return cut(im)


def shard_fallen(level):
    """One great splinter that came down slantwise: it stands where it struck, its broken end beside it, the earth heaped up on the far side."""
    im = IM("shard-2-" + level)
    if level != "far": heap(im, 0.55, 0.22, 1.35, 1.05, 0.62, "spoil", level, 61, seg=8 if level == "near" else 6, rows=((1.0, 0.0), (0.60, 0.8)) if level == "near" else ((1.0, 0.0),), top=(0.10, 0.10))
    splinter(im, (0.30, 0.0, -0.1), (-0.72, -0.05, 1), 3.15, 0.62, level, 10, thin=0.60, blunt=True)
    splinter(im, (-1.55, -0.92, 0.16), (-1.0, 0.42, 0.10), 1.35, 0.36, level, 90, thin=0.62)
    if level != "far":
        splinter(im, (1.12, -0.42, 0), (0.70, -0.30, 1), 1.15, 0.28, level, 30)
    if level == "near": crag(im, 0.20, -1.02, 0.34, 0.28, 0.32, level, 64, mat="glass1", top="glass2", n=5)
    return cut(im)


def crystal_cluster(level):
    """Salt crystals grown out of the pan, the tallest a little out of the middle."""
    im = IM("crystal-1-" + level)
    if level != "far": crag(im, 0.05, 0.05, 1.20, 0.92, 0.42, level, 71, mat="salt2", top="salt2", q=0.80)
    S = (((-0.18, 0.12, 0.1), (-0.08, 0.05, 1), 2.75, 0.44, 10), ((0.55, 0.05, 0.1), (0.42, 0.02, 1), 1.95, 0.36, 40), ((-0.72, -0.10, 0.1), (-0.60, -0.08, 1), 1.55, 0.31, 0), ((0.14, -0.55, 0.1), (0.16, -0.50, 1), 1.15, 0.28, 20), ((0.98, -0.42, 0.0), (0.85, -0.45, 1), 0.85, 0.20, 0))
    for f, d, l, r, t in S[:dict(near=5, mid=4, far=3)[level]]: prism(im, f, d, l, r, level, turn=t)
    return cut(im)


def crystal_broken(level):
    """A thick crystal broken through: the stump stands, the upper part lies before it, small ones have grown round its foot since."""
    im = IM("crystal-2-" + level)
    prism(im, (0.35, 0.30, -0.1), (0.14, 0.05, 1), 1.75, 0.62, level, turn=15, point=0.16, blunt=True)
    prism(im, (0.62, -0.72, 0.36), (-1.0, -0.30, 0.03), 1.95, 0.47, level, turn=12, point=0.24, off=(-0.30, 0.80))
    if level != "far": prism(im, (1.12, 0.18, 0), (0.62, -0.10, 1), 1.15, 0.27, level, turn=30); prism(im, (-0.36, 0.42, 0), (-0.50, 0.10, 1), 1.05, 0.25, level, turn=10)
    if level == "near": prism(im, (1.10, -0.42, 0), (0.75, -0.50, 1), 0.72, 0.18, level)
    return cut(im)


# ---------------------------------------------------------------------------------------------- spires
def spire_needle(level):
    """A needle of layered rock: the layers dip to the west, the soft ones have worn back, the point is broken off aslant; a lower rib still leans on it."""
    im = IM("spire-1-" + level)
    pts = poly(dict(near=7, mid=6, far=5)[level], 1.75, 1.30, 83, 0.82, 1.16)
    N = [(1.12, -0.1, 0, 0, 0), (0.98, 1.55, -0.20, 0.00, 0.02), (0.80, 1.72, -0.20, 0.04, 0.02), (0.88, 2.20, -0.20, -0.04, 0.02), (0.74, 4.05, -0.24, 0.20, 0.06), (0.56, 4.22, -0.24, 0.24, 0.06), (0.63, 4.62, -0.24, 0.18, 0.06), (0.46, 6.55, -0.26, 0.42, 0.10), (0.30, 8.05, 1.05, 0.62, 0.12)]
    if level == "near": rows, mats = N, ["boulder1", "boulder2", "boulder3", "boulder1", "boulder2", "boulder3", "boulder1", "boulder1"]
    elif level == "mid": rows, mats = [N[0], N[1], N[2], N[4], N[5], N[8]], ["boulder1", "boulder3", "boulder1", "boulder3", "boulder1"]
    else: rows, mats = [N[0], N[4], N[8]], ["boulder1", "boulder1"]
    hewn(im, MOVE(-0.35, 0.2, 0), pts, rows, mats, "bouldertop")
    rib = dict(near=[(1.10, -0.1, 0, 0, 0), (0.96, 1.30, -0.20, -0.06, 0.02), (0.80, 1.44, -0.20, -0.06, 0.02), (0.62, 2.75, 0.55, -0.22, 0.06)], mid=[(1.10, -0.1, 0, 0, 0), (0.62, 2.75, 0.55, -0.22, 0.06)], far=[(1.10, -0.1, 0, 0, 0), (0.62, 2.75, 0.55, -0.22, 0.06)])[level]
    hewn(im, MOVE(1.42, -0.12, 0), poly(dict(near=6, mid=5, far=4)[level], 0.98, 0.86, 85, 0.86, 1.12), rib, ["boulder2", "boulder3", "boulder2"] if level == "near" else "boulder2", "bouldertop")
    if level != "far": crag(im, -1.55, -1.00, 0.74, 0.56, 0.70, level, 88, mat="boulder2", n=6 if level == "near" else 5, slope=(0.12, 0))
    if level == "near": crag(im, -0.72, -1.50, 0.34, 0.28, 0.32, level, 89, mat="boulder1", n=5)
    return cut(im)


def spire_twin(level):
    """Two needles on one foot: the taller has lost its point, the lower stands away from it."""
    im = IM("spire-2-" + level)
    n = dict(near=6, mid=5, far=4)[level]
    tall = dict(near=[(1.12, -0.1, 0, 0, 0), (0.95, 1.8, -0.18, -0.06, 0.02), (0.80, 1.98, -0.18, -0.06, 0.02), (0.88, 2.4, -0.18, -0.12, 0.02), (0.68, 4.6, -0.22, -0.14, 0.08), (0.54, 4.78, -0.22, -0.12, 0.08), (0.50, 6.6, 0.55, -0.30, 0.10)], mid=[(1.12, -0.1, 0, 0, 0), (0.95, 1.8, -0.18, -0.06, 0.02), (0.84, 2.3, -0.18, -0.10, 0.02), (0.68, 4.6, -0.22, -0.14, 0.08), (0.54, 4.85, -0.22, -0.12, 0.08), (0.50, 6.6, 0.55, -0.30, 0.10)], far=[(1.12, -0.1, 0, 0, 0), (0.52, 6.6, 0.55, -0.30, 0.10)])[level]
    low = dict(near=[(1.12, -0.1, 0, 0, 0), (0.94, 1.35, -0.18, 0.10, 0.02), (0.76, 1.50, -0.18, 0.12, 0.02), (0.84, 1.90, -0.18, 0.12, 0.02), (0.52, 3.6, -0.22, 0.46, 0.04), (0.20, 4.6, 0.9, 0.62, 0.04)], mid=[(1.12, -0.1, 0, 0, 0), (0.94, 1.35, -0.18, 0.10, 0.02), (0.82, 1.85, -0.18, 0.12, 0.02), (0.20, 4.6, 0.9, 0.62, 0.04)], far=[(1.12, -0.1, 0, 0, 0), (0.22, 4.6, 0.9, 0.62, 0.04)])[level]
    mt = dict(near=["boulder1", "boulder3", "boulder2", "boulder1", "boulder2", "boulder1"], mid=["boulder1", "boulder3", "boulder1", "boulder3", "boulder1"], far=["boulder1"])[level]
    ml = dict(near=["boulder2", "boulder3", "boulder1", "boulder2", "boulder2"], mid=["boulder2", "boulder3", "boulder2"], far=["boulder2"])[level]
    hewn(im, MOVE(-0.72, 0.25, 0), poly(n, 1.32, 1.20, 92, 0.90, 1.10), tall, mt, "bouldertop", slope=(0.42, 0.12), shift=(-0.28, 0.10))
    hewn(im, MOVE(1.05, -0.12, 0), poly(n, 1.05, 0.95, 95, 0.90, 1.10), low, ml, "bouldertop", shift=(0.72, 0.0))
    if level != "far": crag(im, -0.10, -1.35, 0.66, 0.52, 0.60, level, 97, mat="boulder2", n=6 if level == "near" else 5)
    if level == "near": crag(im, 2.12, -0.95, 0.42, 0.36, 0.42, level, 98, mat="boulder1", n=5); crag(im, -2.12, -0.62, 0.40, 0.36, 0.36, level, 99, mat="boulder1", n=5)
    return cut(im)


# ---------------------------------------------------------------------------------------------- cliffs
def cliff_long(level):
    """A long step in the ground in two layers: the lower juts out in blunt noses, the upper has worn back from it; part of the edge has come down in the middle."""
    im = IM("cliff-1-" + level)
    L = [(-6.1, 0.30), (-5.0, -0.55), (-3.4, -0.30), (-2.5, -1.15), (-0.9, -0.85), (-0.3, 0.05), (1.0, 0.00), (1.7, -0.95), (3.6, -1.20), (4.5, -0.35), (6.0, 0.05), (5.4, 1.15), (0.0, 1.95), (-5.2, 1.35)]
    U = [(-4.9, 0.85), (-4.0, 0.10), (-2.4, -0.20), (-1.3, 0.35), (0.4, 0.75), (1.9, -0.15), (3.3, -0.05), (4.4, 0.70), (3.6, 1.75), (0.2, 2.30), (-3.8, 1.95)]
    if level != "near": L, U = ([L[i] for i in ((0, 1, 3, 4, 5, 6, 7, 8, 10, 12) if level == "mid" else (0, 1, 3, 5, 8, 10, 12))], [U[i] for i in ((0, 1, 2, 4, 5, 7, 9, 10) if level == "mid" else (0, 2, 4, 5, 7, 9))])
    f = Matrix.Identity(4)
    hewn(im, f, L, [(1.02, -0.08), (1.0, 0.80), (0.975, 1.35)] if level == "near" else [(1.02, -0.08), (0.98, 1.35)], ["boulder1", "boulder1"] if level == "near" else "boulder1", "bouldertop", slope=(0.02, 0.0))
    hewn(im, f, U, [(1.0, 1.1, 0, 0, 0), (0.985, 2.05, 0.02, 0, 0), (0.94, 2.70, 0.03, 0, 0)] if level == "near" else [(1.0, 1.1, 0, 0, 0), (0.95, 2.70, 0.03, 0, 0)], "boulder2", "ledge")
    if level != "far":
        crag(im, 0.15, -0.95, 0.86, 0.66, 0.95, level, 104, mat="boulder1", n=6 if level == "near" else 5, slope=(0.2, 0.1)); crag(im, 1.05, -1.75, 0.50, 0.42, 0.50, level, 106, mat="boulder2", n=5)
    if level == "near":
        crag(im, -0.62, -1.80, 0.36, 0.30, 0.34, level, 107, mat="boulder2", n=5); tuft(im, -4.55, -0.85, 0.62, level, 109, mats=("stem", "stem2"))
        g = IM("g"); tuft(g, 0, 0, 0.62, level, 110, mats=("stem", "stem2"), count=4); im.merge(g, MOVE(-2.9, 0.75, 2.62))
    return cut(im)


def cliff_steps(level):
    """A rock step that comes down in two stairs to the east, a great block broken off and slid from it."""
    im = IM("cliff-2-" + level)
    def bench(pts, h, seed, mat, top="bouldertop"):
        rows = [(1.03, -0.08), (1.0, h * 0.62), (0.93, h)] if level == "near" else [(1.03, -0.08), (0.94, h)]
        hewn(im, Matrix.Identity(4), pts, rows, mat, top, slope=(0.0, 0.03))
    A = [(-5.4, 0.1), (-4.2, -0.75), (-2.9, -0.45), (-1.9, -1.05), (-0.7, -0.55), (-0.5, 1.2), (-2.2, 2.1), (-4.6, 1.7)]
    B = [(-0.9, -0.50), (0.3, -1.00), (1.4, -0.45), (2.2, -0.80), (2.7, 0.35), (1.6, 1.6), (-0.7, 1.7)]
    C = [(2.2, -0.45), (3.4, -0.95), (4.8, -0.30), (5.3, 0.55), (4.0, 1.25), (2.2, 1.2)]
    pick = (lambda p, k: p) if level == "near" else (lambda p, k: [p[i] for i in k[0]]) if level == "mid" else (lambda p, k: [p[i] for i in k[1]])
    bench(pick(A, ((0, 1, 3, 4, 5, 7), (0, 1, 3, 5, 7))), 3.05, 1, "boulder1", "ledge" if level != "far" else "bouldertop")
    bench(pick(B, ((0, 1, 3, 4, 5, 6), (0, 1, 3, 5, 6))), 2.00, 2, "boulder2", "bouldertop")
    bench(pick(C, ((0, 1, 2, 3, 5), (0, 1, 3, 5))), 1.05, 3, "boulder1", "bouldertop")
    n = dict(near=5, mid=4, far=4)[level]
    if level != "far":
        hewn(im, MOVE(-0.55, -1.85, 0.05) @ ROT("Z", 24) @ ROT("Y", 16), [(-0.72, -0.5), (0.66, -0.56), (0.74, 0.46), (-0.60, 0.52)], [(1.0, -0.3), (0.96, 0.95)] if level == "mid" else [(1.0, -0.3), (1.0, 0.85), (0.86, 0.98)], "boulder2", "bouldertop")
        crag(im, 3.55, -1.55, 0.50, 0.42, 0.48, level, 116, mat="boulder2", n=5)
    if level == "near": crag(im, -2.75, -1.50, 0.40, 0.34, 0.36, level, 117, mat="boulder1", n=5); g = IM("g"); tuft(g, 0, 0, 0.62, level, 118, mats=("stem", "stem2")); im.merge(g, MOVE(-3.4, 0.35, 3.05)); tuft(im, 1.35, -1.15, 0.52, level, 119, mats=("stem", "stem2"), count=4)
    return cut(im)


# ---------------------------------------------------------------------------------------------- crevasses and the small crater: the ground isn't opened for them
def crevasse_ice(level):
    """A crevasse: the ice has parted along a jagged line that runs out in a point at both ends, and where it ends a shorter one has opened beside it. The snow swells a little towards the gaps and has no edge outside; the northern lip is the higher, so its wall shows. The ground isn't opened for them."""
    im = IM("crevasse-1-" + level)
    # the northern lip from the west to the east: x, y, how wide the gap is, the lip's height, how far the swell reaches to the north and to the south
    A = [(-5.20, -1.75, 0.00, 0.03, 0.0, 0.0), (-3.90, -1.50, 0.26, 0.16, 0.9, 0.8), (-3.35, -0.72, 0.46, 0.32, 1.4, 1.1), (-1.90, -0.78, 0.66, 0.48, 1.8, 1.4), (-1.35, 0.08, 0.74, 0.56, 1.7, 1.5), (0.15, -0.04, 0.64, 0.46, 1.4, 1.4), (0.62, 0.52, 0.46, 0.34, 0.9, 1.1), (1.90, 0.40, 0.26, 0.18, 0.7, 0.8), (3.30, 0.95, 0.00, 0.03, 0.0, 0.0)]
    B = [(0.90, 1.95, 0.00, 0.03, 0.0, 0.0), (2.05, 2.02, 0.32, 0.24, 1.0, 0.6), (2.45, 2.55, 0.44, 0.34, 1.1, 0.8), (3.65, 2.48, 0.28, 0.20, 0.9, 0.8), (4.95, 3.00, 0.00, 0.03, 0.0, 0.0)]
    if level == "mid": A, B = [A[k] for k in (0, 2, 3, 4, 5, 6, 8)], [B[k] for k in (0, 1, 2, 4)]
    if level == "far": A, B = [A[k] for k in (0, 2, 4, 6, 8)], [B[k] for k in (0, 2, 4)]
    for N in (A, B):                                          # both lips low enough that the gap shows from every side
        rim = [(x, y, 0.03 + (h - 0.03) * 0.74, -0.7 if k == 0 else 0.7 if k == len(N) - 1 else -0.1, n or (0.1 if k else -0.1)) for k, (x, y, w, h, n, s) in enumerate(N)] + [(x + 0.12, y - 1.18 * w, 0.03 + 0.30 * w, 0.1, -s) for x, y, w, h, n, s in reversed(N[1:-1])]
        r, q, f = im.add([(x + a, y + b, -0.06) for x, y, h, a, b in rim]), im.add([(x, y, h) for x, y, h, a, b in rim]), im.add([(x, y, 0.03) for x, y, h, a, b in rim])
        im.bridge(r, q, "swell"); im.bridge(q, f, "boulder2"); im.cap(f, "gap")
    return cut(im)


# the split ground's joints: M the main crack from the west to the east, N and S the outline, the others where joints meet inside
JOINT = dict(M0=(-4.3, -1.05), M1=(-2.75, -0.35), M2=(-1.55, -0.80), U1=(-0.65, -0.22), M3=(0.35, 0.42), M4=(1.55, 0.12), M5=(2.65, 0.95), M6=(4.2, 1.05), P1=(-0.55, 1.55), P2=(1.05, 1.75), P3=(2.25, 1.95), W1=(-2.75, -1.45), V1=(-0.95, -1.65), V2=(1.75, -1.25), V3=(2.95, -0.45),
             N0=(-4.15, 0.45), Q=(-3.30, 1.30), N1=(-3.05, 2.60), N2=(-1.25, 2.25), N3=(-0.30, 3.45), N4=(1.30, 2.60), N45=(2.10, 3.35), N5=(2.65, 2.65), N6=(4.05, 2.35), S0=(-3.35, -1.95), S01=(-4.15, -1.90), S1=(-2.05, -2.30), S12=(-1.35, -3.05), S2=(-0.35, -2.40), S23=(0.55, -3.45), S3=(1.25, -2.75), S4=(2.75, -2.85), S5=(4.15, -1.45), S6=(4.0, -0.10))
WIDE = {("M0", "M1"): 0.22, ("M1", "M2"): 0.40, ("M2", "U1"): 0.50, ("U1", "M3"): 0.52, ("M3", "M4"): 0.44, ("M4", "M5"): 0.36, ("M5", "M6"): 0.18}
PIECES = dict(near="M0 M1 Q N0,M1 M2 U1 M3 P1 N2 N1 Q,P1 P2 N4 N3 N2,M3 M4 P2 P1,M4 M5 P3 P2,P2 P3 N5 N45 N4,M5 M6 N6 N5 P3,S0 W1 M1 M0 S01,S0 S1 V1 U1 M2 M1 W1,S1 S12 S2 V1,S2 S23 S3 V2 M4 M3 U1 V1,V2 V3 M5 M4,V3 S6 M6 M5,S3 S4 S5 S6 V3 V2",
              mid="M0 M1 M2 U1 M3 P1 N2 N1 N0,P1 P2 N4 N3 N2,M3 M4 P2 P1,M4 M5 P3 N5 N45 N4 P2,M5 M6 N6 N5 P3,S01 S1 V1 U1 M2 M1 M0,S1 S12 S2 V1,S2 S23 S3 V2 M4 M3 U1 V1,V2 V3 M5 M4,S3 S4 S5 S6 M6 M5 V3 V2",
              far="M0 U1 M3 N2 N1,M3 M4 N4 N3 N2,M4 M6 N6 N4,S01 S2 M3 U1 M0,S2 S3 S5 M6 M4 M3")
EDGE = dict(N0=0.08, Q=0.10, N3=0.07, N4=0.08, N45=0.06, S0=0.07, S12=0.06, S2=0.08, S5=0.07, S6=0.09)                              # where the outline stands out of the ground; elsewhere it has sunk in


def piece(names, thin):
    """The outline of a piece between the joints' middles, drawn in by half of each joint's width."""
    pts, n, o = [JOINT[k] for k in names], len(names), []
    for a, b in zip(names, names[1:] + names[:1]):
        rim = lambda k: k in ("M0", "M6") or k[0] in "NSQ"
        o.append(WIDE.get((a, b)) or WIDE.get((b, a)) or (0.0 if rim(a) and rim(b) else 0.42 if a[0] in "MU" and b[0] in "MU" else thin))
    side, res = 1 if sum(p[0] * q[1] - q[0] * p[1] for p, q in zip(pts, pts[1:] + pts[:1])) > 0 else -1, []
    for k in range(n):
        p, a, b = pts[k], pts[k - 1], pts[(k + 1) % n]
        l1, l2 = math.dist(p, a), math.dist(b, p); n1, n2 = ((a[1] - p[1]) / l1 * side, (p[0] - a[0]) / l1 * side), ((p[1] - b[1]) / l2 * side, (b[0] - p[0]) / l2 * side)
        o1, o2, det = o[k - 1] / 2, o[k] / 2, n1[0] * n2[1] - n1[1] * n2[0]
        res.append((p[0] + (o1 * n2[1] - o2 * n1[1]) / det, p[1] + (n1[0] * o2 - n2[0] * o1) / det) if abs(det) > 0.12 else (p[0] + n1[0] * (o1 + o2) / 2, p[1] + n1[1] * (o1 + o2) / 2))
    return res


def crevasse_blocks(level):
    """Bare rock that frost has parted: many-sided pieces of unlike sizes, their joints meeting in threes, one main crack right through; outside the pieces sink into the ground, two lie apart. Stems grow in the crack."""
    im, rnd = IM("crevasse-2-" + level), random.Random(141)
    for names in PIECES[level].split(","):
        names = names.split(); pts, n, h = piece(names, 0.09), len(names), 0.24 + rnd.uniform(0.0, 0.12)
        top = [EDGE.get(k, -0.13) if k[0] in "NSQ" else -0.02 if k in ("M0", "M6") else h + rnd.uniform(-0.03, 0.03) for k in names]
        up, lo = im.add([(a, b, t) for (a, b), t in zip(pts, top)]), im.add([(a, b, -0.14) for a, b in pts])
        for k in range(n):
            m = (k + 1) % n
            if top[k] > 0 or top[m] > 0: im.face((lo[k], lo[m], up[m], up[k]), "boulder2")
        im.cap(up, "bouldertop")
    ring = [(-4.1, -1.0), (-3.0, 1.0), (-1.1, 1.9), (1.2, 2.2), (2.6, 2.2), (4.0, 1.0), (3.4, -0.3), (1.5, -2.0), (-0.5, -2.0), (-2.6, -1.7)]
    if level == "far": ring = [(-3.9, -1.0), (0.2, 1.5), (3.6, 1.1), (0.6, -1.6)]
    r = im.add([(x, y, -0.05) for x, y in ring]); q = im.add([(x * 0.84, y * 0.84, 0.05) for x, y in ring]); im.bridge(r, q, "gap"); im.cap(q, "gap")
    if level != "far":
        tuft(im, -0.98, -0.42, 0.62, level, 125, mats=("crackfern1", "crackfern2"), count=4); tuft(im, 2.02, 0.48, 0.58, level, 126, mats=("crackfern1", "crackfern2"), count=4)
        hewn(im, MOVE(-4.75, -2.95, 0) @ ROT("Z", 25) @ ROT("Y", -5), poly(5, 0.62, 0.46, 143), [(1.0, -0.2), (0.95, 0.08)], "boulder2", "bouldertop")
    if level == "near": hewn(im, MOVE(5.05, -0.95, 0) @ ROT("X", 5), poly(5, 0.44, 0.36, 144), [(1.0, -0.2), (0.95, 0.07)], "boulder2", "bouldertop")
    im.moved(ROT("Z", 13))
    return cut(im)


def crater(level):
    """A small old crater: thrown-up earth in a ragged ring, broken open to the south-east where stones have rolled out, clods round it; grass has come back on the rim and inside."""
    im, n = IM("crater-1-" + level), dict(near=13, mid=9, far=7)[level]
    rnd = random.Random(137)
    k, up = [rnd.uniform(0.86, 1.14) for _ in range(n)], [rnd.uniform(0.60, 1.35) for _ in range(n)]
    ang = [2 * math.pi * i / n + 0.2 for i in range(n)]
    gap = [max(0.0, math.cos(a - math.radians(-48))) ** 8 for a in ang]
    ring = lambda q, z, r=1.0, x=0.0, y=0.0: im.add([(1.90 * q * (1 + (k[i] - 1) * r) * math.cos(ang[i]) - 0.10 + x, 1.60 * q * (1 + (k[i] - 1) * r) * math.sin(ang[i]) + 0.10 + y, z * (1 - 0.92 * gap[i]) * up[i] if z > 0.1 else z) for i in range(n)])
    r = [ring(1.46, -0.05, 1.3), ring(1.06, 0.62), ring(0.88, 0.50, 1.2), ring(0.60, 0.04, 0.8, 0.14, -0.10)] if level == "near" else [ring(1.46, -0.05, 1.3), ring(1.00, 0.62), ring(0.60, 0.04, 0.8, 0.14, -0.10)]
    for a, b, m in zip(r, r[1:], ("pit1", "pit1", "pit2") if level == "near" else ("pit1", "pit2")): im.bridge(a, b, m)
    im.cap(r[-1], "pit3")
    if level != "far":
        crag(im, 1.72, -1.48, 0.46, 0.38, 0.46, level, 133, mat="boulder2", n=5); tuft(im, -0.70, 0.30, 0.50, level, 136, mats=("stem", "stem2"), count=4)
        crag(im, -2.75, -1.35, 0.34, 0.28, 0.26, level, 138, mat="pit1", top="pit1", n=5)
    if level == "near": crag(im, 2.45, -1.75, 0.28, 0.24, 0.26, level, 134, mat="boulder1", n=5); crag(im, 2.85, 0.72, 0.26, 0.24, 0.22, level, 139, mat="pit1", top="pit1", n=5); tuft(im, -2.35, 0.45, 0.52, level, 135, mats=("stem", "stem2")); tuft(im, 1.15, 1.85, 0.44, level, 137, mats=("stem", "stem2"), count=4)
    return cut(im)


# ---------------------------------------------------------------------------------------------- the Hollow Tors
def slabs(im, M, stack, level, seed, base_n=None, z=0.0, top="ledge", odd=0):
    """Weathered slabs on one another: (x, y, rx, ry, thickness, turn) or (outline, thickness), hard-edged, a dark worn joint between them."""
    n = base_n or dict(near=7, mid=6, far=4)[level]
    for i, e in enumerate(stack):
        if len(e) == 2: pts, h, N = e[0], e[1], M @ MOVE(0, 0, z)
        else: x, y, rx, ry, h, turn = e; pts = poly(n, rx, ry, seed + i, 0.86, 1.12); N = M @ MOVE(x, y, z) @ ROT("Z", turn)
        last = i == len(stack) - 1
        rows = [(0.93, -0.06), (1.0, h * 0.22), (0.99, h * 0.80), (0.92, h)] if level == "near" else [(0.95, -0.06), (1.0, h * 0.6), (0.92, h)] if level == "mid" else [(1.0, -0.06), (0.94, h)]
        hewn(im, N, pts, rows, "boulder1" if (i + odd) % 2 == 0 else "boulder2", top if last else "bouldertop", slope=(0.03 * (-1) ** i, 0.02))
        z += h
        if level == "near" and not last:
            hewn(im, M @ MOVE(0, 0, z) if len(e) == 2 else N @ MOVE(0, 0, h), pts, [(0.80, -0.05), (0.80, 0.13)], "boulder3", "boulder3"); z += 0.10
    return z


def tor_stack(level):
    """A tor as high as a house: thick and thin slabs on one another, two piles that share their lowest layers, grass on the flat top."""
    im = IM("tor-1-" + level)
    f = Matrix.Identity(4)
    base = [(-2.75, -0.35), (-1.60, -1.55), (0.35, -1.75), (1.55, -1.25), (3.05, -1.05), (3.45, 0.35), (2.10, 1.50), (-0.40, 1.75), (-2.35, 1.10)]
    second = [(-2.30, -0.45), (-1.10, -1.45), (0.60, -1.35), (1.50, -0.80), (2.75, -0.55), (2.80, 0.55), (0.60, 1.45), (-1.70, 1.15)]
    if level == "far": base, second = [base[i] for i in (0, 1, 4, 5, 7)], None
    z = slabs(im, f, ((base, 1.05), (second, 0.55)) if second else ((base, 1.6),), level, 140, top="bouldertop")
    A = ((-0.55, 0.05, 1.70, 1.42, 1.25, 0), (-0.40, 0.10, 1.90, 1.50, 0.50, 20), (-0.62, 0.05, 1.55, 1.30, 1.15, 50), (-0.42, 0.08, 1.78, 1.42, 0.62, 10)) if level != "far" else ((-0.55, 0.05, 1.80, 1.45, 3.6, 10),)
    if level == "near": hewn(im, f, [(-1.9, -0.9), (0.6, -1.0), (0.8, 0.9), (-1.7, 1.0)], [(0.84, z - 0.05), (0.84, z + 0.12)], "boulder3", "boulder3"); z += 0.10
    t = slabs(im, f, A, level, 141, z=z)
    slabs(im, f, ((1.95, 0.05, 0.98, 0.88, 0.95, 0), (2.02, 0.05, 1.08, 0.92, 0.45, 40)) if level != "far" else ((1.95, 0.05, 1.0, 0.9, 1.4, 0),), level, 151, base_n=dict(near=6, mid=5, far=4)[level], z=z, odd=1)
    if level != "far": crag(im, -2.72, -1.62, 0.66, 0.52, 0.60, level, 156, mat="boulder2", n=6 if level == "near" else 5)
    if level == "near":
        crag(im, 1.55, -2.10, 0.46, 0.38, 0.42, level, 157, mat="boulder1", n=5); tuft(im, 2.42, -1.75, 0.52, level, 158, mats=("stem", "stem2"))
        g = IM("g"); tuft(g, 0, 0, 0.62, level, 159, mats=("stem", "stem2")); im.merge(g, MOVE(-0.05, 0.40, t - 0.04))
    return cut(im)


def tor_balance(level):
    """A tor whose uppermost block is broader than what carries it; it hasn't fallen yet."""
    im = IM("tor-2-" + level)
    A = ((-0.55, 0.15, 1.95, 1.60, 1.05, 0), (-0.40, 0.18, 1.45, 1.20, 0.60, 25), (-0.62, 0.18, 1.05, 0.92, 1.45, 5), (0.10, 0.10, 2.25, 1.50, 1.05, 12))
    if level == "far": A = ((-0.55, 0.15, 1.95, 1.60, 1.05, 0), (-0.55, 0.18, 1.10, 0.95, 2.20, 25), (0.10, 0.10, 2.25, 1.50, 1.05, 12))
    slabs(im, Matrix.Identity(4), A, level, 161)
    slabs(im, MOVE(2.55, 0.45, 0) @ ROT("Y", 6), ((0, 0, 1.20, 1.02, 0.95, 0), (0.12, 0.0, 0.96, 0.84, 0.50, 30)) if level != "far" else ((0, 0, 1.15, 0.95, 1.45, 0),), level, 171, base_n=dict(near=7, mid=5, far=4)[level])
    if level != "far": crag(im, 0.95, -1.42, 0.66, 0.54, 0.62, level, 176, mat="boulder2", n=6 if level == "near" else 5)
    if level == "near": crag(im, -2.35, -0.92, 0.42, 0.36, 0.38, level, 177, mat="boulder1", n=5); tuft(im, 2.72, -0.62, 0.50, level, 178, mats=("stem", "stem2")); tuft(im, -1.05, -1.62, 0.48, level, 179, mats=("stem", "stem2"), count=4)
    return cut(im)


def sea_arch(level):
    """A piece of the tableland's edge that the sea has cut through: the same slabs as the tors, each reaching further over the gap, a broad foot to the west, a thin one to the east, grass on top; a stump of the next arch beside it."""
    im = IM("arch-1-" + level)
    f = Matrix.Identity(4)
    n = dict(near=7, mid=5, far=4)[level]
    W = ((-3.15, 0.0, 2.05, 1.95, 1.20, 0), (-2.95, 0.05, 1.80, 1.65, 0.70, 25), (-2.85, 0.0, 2.05, 1.75, 1.30, 5), (-2.45, 0.0, 2.30, 1.75, 0.75, 15))
    E = ((2.95, 0.0, 1.35, 1.50, 1.20, 10), (2.85, 0.05, 1.10, 1.25, 0.70, 0), (2.80, 0.0, 1.25, 1.35, 1.30, 30), (2.35, 0.0, 1.65, 1.45, 0.75, 5))
    if level == "far": W, E = ((-3.0, 0.0, 2.15, 1.85, 4.0, 0),), ((2.85, 0.0, 1.35, 1.40, 4.0, 10),)
    z = slabs(im, f, W, level, 201, base_n=n, top="bouldertop"); slabs(im, f, E, level, 211, base_n=n, top="bouldertop", odd=1)
    D1 = [(-4.75, -0.55), (-3.10, -1.75), (-0.70, -1.45), (1.30, -1.70), (3.30, -1.35), (4.05, -0.10), (3.20, 1.30), (0.10, 1.60), (-3.30, 1.70)]
    D2 = [(-4.30, -0.30), (-2.70, -1.35), (-0.30, -1.55), (1.90, -1.20), (3.05, 0.10), (1.90, 1.25), (-2.40, 1.45)]
    if level == "far": D1, D2 = None, [(-4.6, -0.4), (-2.9, -1.65), (1.6, -1.55), (3.9, -0.1), (2.2, 1.45), (-3.0, 1.55)]
    t = slabs(im, f, ((D1, 0.95), (D2, 0.60)) if D1 else ((D2, 1.6),), level, 221, z=z - 0.02)
    slabs(im, MOVE(6.55, 0.55, 0), ((0, 0, 1.30, 1.10, 1.15, 0), (-0.10, 0.05, 1.02, 0.90, 0.60, 25), (0.02, 0.05, 1.15, 0.95, 0.90, 50)) if level != "far" else ((0, 0, 1.2, 1.0, 2.6, 0),), level, 183, base_n=dict(near=6, mid=5, far=4)[level], top="bouldertop")
    if level != "far":
        for x, y, rx, ry, a in ((-3.15, 0.0, 2.05, 1.95, 200), (2.95, 0.0, 1.35, 1.50, 215), (6.55, 0.55, 1.30, 1.10, 205)): foam(im, x, y, rx, ry, a, level)
        crag(im, 0.35, 1.05, 0.62, 0.50, 0.42, level, 186, mat="boulder3", top="boulder2", n=5)
    if level == "near": g = IM("g"); tuft(g, 0, 0, 0.70, level, 187, mats=("stem", "stem2")); im.merge(g, MOVE(-2.5, 0.35, t - 0.05)); g = IM("h"); tuft(g, 0, 0, 0.52, level, 188, mats=("stem", "stem2"), count=4); im.merge(g, MOVE(1.4, 0.1, t - 0.02))
    return cut(im)


def foam(im, x, y, rx, ry, start, level):
    """White water at a foot in the sea: two uneven crescents, the longer on the weather side."""
    for a0, span, q, w in ((start, 150, 1.16, 0.34), (start + 195, 80, 1.14, 0.26)):
        n = 6 if level == "near" else 4
        out, inn = [], []
        for i in range(n + 1):
            t = i / n; a = math.radians(a0 + span * t); b = w * math.sin(math.pi * t) * (1.25 if i % 2 else 0.85)
            out.append((x + (rx * q + b) * math.cos(a), y + (ry * q + b) * math.sin(a), 0.03)); inn.append((x + rx * q * 0.93 * math.cos(a), y + ry * q * 0.93 * math.sin(a), 0.03))
        o, k = im.add(out), im.add(inn)
        for i in range(n): im.face((o[i], o[i + 1], k[i + 1], k[i]), "foam")


ROCKS = {"rock-1": rock_boulder, "rock-2": rock_split, "rock-3": rock_lean, "shard-1": shard_burst, "shard-2": shard_fallen, "crystal-1": crystal_cluster, "crystal-2": crystal_broken,
         "spire-1": spire_needle, "spire-2": spire_twin, "cliff-1": cliff_long, "cliff-2": cliff_steps, "crevasse": crevasse_ice, "split-ground": crevasse_blocks, "crater": crater,
         "tor-1": tor_stack, "tor-2": tor_balance, "sea-arch": sea_arch}
