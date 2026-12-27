# mapground.py: what covers the map's ground (GM4 step C7, part 2; approved: GM4-94): grass, flowers, reeds, drifts, a dune, a pool. Units, levels and slots as maprelics.py; z up, the front to the south (-Y).
import math, random
from maptrees import K, IM, MOVE, ROT
from mathutils import Matrix, Vector
from maprelics import cut
from maprocks import poly, crag

COL = dict(grass1=("#6fae4a", "#4c8a3a"), grass2=("#88c257", "#5f9c43"), seed=("#dcd58a", "#a89c56"), petal1=("#fffbe8", "#d9d2c8"), petal2=("#ffd84f", "#d79c35"), bloomheart=("#f5b638", "#bd7f2a"), spike1=("#f58aa8", "#c25c80"), spike2=("#ffb9ca", "#dd8aa4"), leaf=("#6fae4a", "#4c8a3a"),
           reed1=("#a9b25a", "#76803f"), reed2=("#c6c670", "#8f8f4c"), cat=("#8a5a38", "#5a3826"), plume=("#ece2bd", "#b9a981"), drift=("#ffffff", "#b4c9e4"), dune=("#fbe9b8", "#d3a868"),
           pool1=("#3f8f8a", "#2c6b6c"), pool2=("#74bfae", "#4d9488"), glint=("#d8f3ea", "#a5d5ca"), bank=("#8fbb5a", "#648c44"), shore1=("#cdc5b6", "#8d8479"), shore2=("#b8b0a4", "#7c7470"), shoretop=("#d9d2c4", "#978e84"))
# Slots drawn without ink lines: all but the pool's, as the grass and flowers of the approved pictures (at true size a line is as wide as a blade), and the light on its water.
PLAIN = {"grass1", "grass2", "seed", "petal1", "petal2", "bloomheart", "spike1", "spike2", "leaf", "reed1", "reed2", "cat", "plume", "drift", "dune", "glint"}


def blade(im, x, y, side, h, lean, w, mat, bent=True, turn=0.0):
    """A blade of grass from (x, y): side: the way it leans in degrees (0 east, 90 north), lean: how far its tip stands off; bent: it curves over."""
    a = math.radians(side); out = Vector((math.cos(a), math.sin(a), 0)); foot = Vector((x, y, -0.04))
    ring = lambda c, r: im.add([c + Vector((r * math.cos(a + t + turn), r * math.sin(a + t + turn), 0)) for t in (math.pi / 3, math.pi, 5 * math.pi / 3)])
    low = ring(foot, w)
    if bent: m = ring(foot + out * lean * 0.34 + Vector((0, 0, h * 0.62)), w * 0.74); im.bridge(low, m, mat); low = m
    im.fan(low, foot + out * lean + Vector((0, 0, h)), mat)


def grass_tuft(level):
    """A tuft of short grass: three blades that count and two small ones."""
    im = IM("tuft-1-" + level)
    B = ((0.02, 0.05, 78, 1.45, 0.16, 0.17, "grass1"), (-0.14, 0.0, 172, 1.10, 0.66, 0.17, "grass1"), (0.17, -0.02, 6, 1.15, 0.62, 0.17, "grass2"), (-0.06, -0.12, 214, 0.70, 0.50, 0.13, "grass2"), (0.12, -0.12, -38, 0.66, 0.46, 0.13, "grass1"))
    for x, y, s, h, l, w, m in B[:5 if level == "near" else 3]: blade(im, x, y, s, h, l, w * (1.0 if level == "near" else 1.15), m, level == "near")
    return cut(im)


def grass_long(level):
    """Long grass that the wind has combed to the east, two stalks in seed standing over it."""
    im = IM("tuft-2-" + level)
    B = ((-0.42, 0.05, 20, 1.20, 0.72, 0.15, "grass1"), (-0.14, 0.14, 40, 1.55, 0.62, 0.16, "grass2"), (0.10, -0.02, 8, 1.35, 0.92, 0.16, "grass1"), (0.36, 0.05, -12, 1.05, 0.95, 0.15, "grass2"), (-0.24, -0.15, -20, 0.80, 0.72, 0.14, "grass1"), (0.18, -0.16, -35, 0.72, 0.70, 0.13, "grass2"), (-0.52, -0.04, 160, 0.70, 0.42, 0.13, "grass2"))
    for x, y, s, h, l, w, m in B[:7 if level == "near" else 4]: blade(im, x, y, s, h, l, w * (1.0 if level == "near" else 1.15), m, level == "near")
    if level == "near":
        for x, y, s, h, l in ((-0.20, 0.10, 25, 1.75, 0.60), (0.16, 0.10, 18, 1.98, 0.86)):
            a = math.radians(s); tip = Vector((x + l * math.cos(a), y + l * math.sin(a), h)); blade(im, x, y, s, h, l, 0.055, "grass1", False)
            spindle(im, tip - Vector((0.10, 0.02, 0.22)), tip + Vector((0.20, 0.05, 0.22)), 0.105, "seed", 4)
    return cut(im)


def spindle(im, a, b, r, mat, n=5, at=0.45):
    """A thickened stalk end: pointed at both ends, thickest at `at` of its length."""
    a, b = Vector(a), Vector(b); d = (b - a).normalized(); u = d.cross(Vector((0, 1, 0))).normalized(); v = d.cross(u); c = a.lerp(b, at)
    ring = im.add([c + (u * math.cos(2 * math.pi * k / n) + v * math.sin(2 * math.pi * k / n)) * r for k in range(n)]); im.fan(ring, a, mat, True); im.fan(ring, b, mat)


def bloom(im, x, y, z, r, level, mat, tilt=(0.0, -0.35), turn=0.0, stem=True):
    """An open flower that looks up and a little to the south: petals round a heart."""
    n = 6 if level == "near" else 4; e = Vector((1, 0, tilt[0])).normalized(); f = Vector((0, 1, -tilt[1])).normalized(); c = Vector((x, y, z)); up = e.cross(f).normalized()
    if level == "near":
        rim = []                                              # petals: the rim goes in between two of them
        for k in range(2 * n): a = math.pi * k / n + turn; q = r * (1.0 if k % 2 == 0 else 0.62); rim.append(c + (e * math.cos(a) + f * math.sin(a)) * q + up * 0.05)
        im.fan(im.add(rim), c, mat)
        h = im.add([c + (e * math.cos(2 * math.pi * k / 5 + 0.4) + f * math.sin(2 * math.pi * k / 5 + 0.4)) * r * 0.36 + up * 0.05 for k in range(5)]); im.fan(h, c + up * 0.13, "bloomheart")
        if stem: blade(im, x, y + 0.02, 90, z, 0.0, 0.05, "leaf", False)
    else: im.cap(im.add([c + (e * math.cos(math.pi * k / 2 + turn) + f * math.sin(math.pi * k / 2 + turn)) * r * 1.05 for k in range(4)]), mat)


def flowers_meadow(level):
    """Open meadow flowers in a loose patch over a few low leaves."""
    im = IM("flowers-1-" + level)
    F = ((-0.62, 0.18, 0.62, 0.37, "petal1", 0.2), (0.30, 0.42, 0.72, 0.39, "petal1", 0.6), (0.02, -0.30, 0.52, 0.36, "petal1", 0.0), (0.86, -0.12, 0.50, 0.34, "petal1", 0.4), (-0.74, -0.52, 0.40, 0.30, "petal2", 0.1), (1.02, 0.62, 0.44, 0.28, "petal2", 0.3))
    for x, y, z, r, m, t in F[:dict(near=6, mid=5, far=4)[level]]: bloom(im, x, y, z, r, level, m, turn=t)
    if level != "far":
        for x, y, s, h, l in ((-0.30, 0.10, 150, 0.52, 0.50), (0.42, 0.05, 20, 0.55, 0.52), (0.10, 0.12, 95, 0.60, 0.30), (-0.34, -0.40, 230, 0.36, 0.40), (0.52, -0.38, -35, 0.36, 0.42))[:5 if level == "near" else 2]: blade(im, x, y, s, h, l, 0.13, "leaf", False)
    return cut(im)


def flowers_tall(level):
    """Tall flower spikes: bells in tiers round a stalk, paler towards the tip, over broad leaves."""
    im = IM("flowers-2-" + level)
    S = ((0.06, 0.16, 0.08, 2.00, 0.29), (-0.56, -0.04, -0.14, 1.58, 0.26), (0.60, -0.10, 0.16, 1.40, 0.25), (-0.10, -0.46, -0.03, 1.10, 0.22))
    n = dict(near=5, mid=4, far=3)[level]
    for i, (x, y, l, h, r) in enumerate(S[:dict(near=4, mid=3, far=2)[level]]):
        at = lambda z: Vector((x + l * z / h, y, z)); ring = lambda z, q: im.add([at(z) + Vector((math.cos(2 * math.pi * k / n + 0.3 + i), math.sin(2 * math.pi * k / n + 0.3 + i), 0)) * r * q for k in range(n)])
        if level == "near":
            for a, b, q, p, m in ((0.36, 0.60, 1.0, 0.42, "spike1"), (0.55, 0.78, 0.82, 0.30, "spike1")): im.bridge(ring(h * a, q), ring(h * b, p), m)
            im.fan(ring(h * 0.73, 0.60), at(h), "spike2"); blade(im, x, y, 0, h * 0.62, l * 0.62, 0.055, "leaf", False)
        else: im.fan(ring(h * 0.30, 1.35), at(h * 1.04), "spike1")
    if level != "far":
        for x, y, s, h, l in ((-0.24, 0.02, 160, 0.62, 0.66), (0.26, 0.0, 12, 0.60, 0.70), (0.02, -0.24, 250, 0.42, 0.46), (0.36, -0.30, -40, 0.42, 0.52))[:4 if level == "near" else 2]: blade(im, x, y, s, h, l, 0.18, "leaf", False)
    return cut(im)


def reeds_cattail(level):
    """Reeds at the water's edge: upright blades, brown cattails over them at unlike heights."""
    im = IM("reeds-1-" + level)
    B = ((-0.62, 0.05, 158, 1.75, 0.50, 0.15, "reed1"), (-0.30, 0.16, 118, 2.35, 0.26, 0.16, "reed2"), (0.08, 0.10, 60, 2.10, 0.22, 0.16, "reed1"), (0.46, 0.08, 32, 2.30, 0.46, 0.16, "reed2"), (0.74, -0.04, 10, 1.60, 0.62, 0.15, "reed1"), (-0.10, -0.18, 230, 1.25, 0.38, 0.14, "reed1"), (0.30, -0.20, -50, 1.15, 0.42, 0.14, "reed2"))
    for x, y, s, h, l, w, m in B[:dict(near=7, mid=5, far=3)[level]]: blade(im, x, y, s, h, l, w * (1.0 if level == "near" else 1.2), m, level == "near")
    for x, y, l, h, r in ((-0.08, 0.0, -0.10, 2.95, 0.155), (0.34, -0.05, 0.16, 2.50, 0.145), (-0.52, -0.08, -0.22, 2.15, 0.14))[:dict(near=3, mid=2, far=1)[level]]:
        n = 5 if level == "near" else 4; blade(im, x, y, 0, h + 0.36, l * 1.14, 0.06, "reed1", False)
        a, b = Vector((x + l * 0.74, y, h - 0.80)), Vector((x + l, y, h - 0.06)); ring = lambda c, q: im.add([c + Vector((math.cos(2 * math.pi * k / n), math.sin(2 * math.pi * k / n), 0)) * r * q for k in range(n)])
        p, q = ring(a, 0.9), ring(b, 0.9); im.bridge(p, q, "cat"); im.cap(q, "cat")
    return cut(im)


def plume(im, at, size, level, side=0.0):
    """A reed's plume: one soft tuft that nods over from the stalk's end, thickest a third of the way along."""
    at = Vector(at); a = math.radians(side); e, f = Vector((math.cos(a), math.sin(a), 0)), Vector((-math.sin(a), math.cos(a), 0))
    S = {"near": ((0.24, 0.20, 0.17), (0.60, 0.17, 0.14)), "mid": ((0.34, 0.20, 0.19),), "far": ((0.34, 0.18, 0.22),)}[level]
    prev, first = None, None
    for t, z, w in S:
        c = at + (e * t + Vector((0, 0, z))) * size; r = im.add([c + f * w * size, c - f * w * size, c + Vector((0, 0, w * size * 0.9))])
        if prev: im.bridge(prev, r, "plume")
        prev, first = r, first or r
    im.fan(first, at - e * 0.05, "plume", True); im.fan(prev, at + (e * 1.02 + Vector((0, 0, -0.16))) * size, "plume")


def reeds_plume(level):
    """A stand of tall reeds bowed to the east, a pale plume hanging from each."""
    im = IM("reeds-2-" + level)
    S = ((-0.46, 0.12, 0.42, 2.50), (0.04, 0.18, 0.58, 2.95), (0.46, 0.0, 0.62, 2.30), (-0.16, -0.14, 0.48, 1.98))
    for x, y, l, h in S[:dict(near=4, mid=3, far=2)[level]]:
        blade(im, x, y, 4, h, l, 0.075, "reed1", False); plume(im, (x + l * 0.96, y, h * 0.95), 0.92 + 0.10 * math.sin(7 * x), level, 26 * math.sin(9 * x + 1))
    B = ((-0.66, 0.04, 150, 1.45, 0.46, 0.15, "reed2"), (-0.30, 0.10, 60, 1.85, 0.40, 0.16, "reed1"), (0.24, 0.06, 25, 1.65, 0.62, 0.16, "reed2"), (0.62, 0.0, 5, 1.20, 0.78, 0.15, "reed1"), (0.04, -0.20, -40, 1.05, 0.50, 0.14, "reed2"), (-0.40, -0.16, 220, 0.95, 0.44, 0.14, "reed1"))
    for x, y, s, h, l, w, m in B[:dict(near=6, mid=4, far=2)[level]]: blade(im, x, y, s, h, l, w * (1.0 if level == "near" else 1.2), m, level == "near")
    return cut(im)


def ridge(im, crest, mat, wind, lee, level):
    """What the wind heaps up: a crest (x, y, height) that ends in a point on the ground at both ends; wind, lee: how far its two sides reach out for a unit of height, the windy one to the west, the steep one to the east."""
    ends = [im.add([(c[0], c[1], -0.05)])[0] for c in (crest[0], crest[-1])]
    R = [im.add([(x - h * wind, y - h * wind * 0.22, -0.05), (x, y, h), (x + h * lee, y + h * lee * 0.10, -0.05)]) for x, y, h in crest[1:-1]]
    for a, b in zip(R, R[1:]):
        for k in (0, 1): im.face((a[k], a[k + 1], b[k + 1], b[k]), mat)
    for k in (0, 1): im.face((ends[0], R[0][k + 1], R[0][k]), mat); im.face((ends[1], R[-1][k], R[-1][k + 1]), mat)


def drift_one(level):
    """A snowdrift: a long low crest that swings with the wind, white towards the west, blue behind."""
    im = IM("snowdrift-1-" + level)
    C = [(-2.05, 2.05, 0), (-1.05, 1.72, 0.40), (-0.35, 1.05, 0.62), (-0.10, 0.25, 0.70), (0.35, -0.50, 0.64), (1.20, -1.10, 0.50), (2.00, -1.38, 0.30), (3.00, -1.45, 0)]
    if level != "near": C = [C[k] for k in ((0, 1, 2, 4, 5, 7) if level == "mid" else (0, 2, 4, 7))]
    ridge(im, C, "drift", 1.05, 1.20, level); return cut(im)


def drift_two(level):
    """Two drifts one behind the other, the second shorter, and a ripple before them."""
    im = IM("snowdrift-2-" + level)
    A = [(-2.55, 1.20, 0), (-1.70, 0.98, 0.36), (-1.02, 0.35, 0.54), (-0.72, -0.40, 0.52), (-0.10, -1.05, 0.38), (0.85, -1.42, 0)]
    B = [(0.05, 1.42, 0), (0.80, 1.18, 0.34), (1.32, 0.58, 0.46), (1.72, -0.08, 0.32), (2.55, -0.42, 0)]
    D = [(-2.35, -0.70, 0), (-1.85, -1.10, 0.24), (-1.35, -1.62, 0.22), (-0.70, -1.90, 0)]
    if level != "near": A, B = [A[k] for k in ((0, 1, 2, 4, 5) if level == "mid" else (0, 2, 3, 5))], [B[k] for k in ((0, 1, 2, 4) if level == "mid" else (0, 2, 4))]
    for C in (A, B, D)[:dict(near=3, mid=2, far=2)[level]]: ridge(im, C, "drift", 1.05, 1.20, level)
    return cut(im)


def dune(level):
    """Dunes: a long winding crest, light towards the wind, dark on the steep side; a second one leaves it, a low one follows."""
    im = IM("dune-1-" + level)
    A = [(-5.60, 4.10, 0), (-4.10, 3.70, 0.85), (-2.85, 2.55, 1.40), (-2.20, 1.10, 1.55), (-0.95, 0.10, 1.65), (0.75, -0.35, 1.50), (1.90, -1.35, 1.55), (2.45, -2.75, 1.25), (3.60, -3.75, 0.70), (5.20, -4.10, 0)]
    B = [(-0.35, 4.15, 0), (0.85, 3.70, 0.65), (1.85, 2.70, 0.95), (2.75, 1.65, 0.95), (4.05, 1.05, 0.70), (5.60, 0.95, 0)]
    D = [(-4.55, -0.90, 0), (-3.70, -1.45, 0.50), (-3.05, -2.45, 0.62), (-2.00, -3.20, 0.45), (-0.80, -3.45, 0)]
    if level == "mid": A, B, D = [A[k] for k in (0, 1, 2, 4, 5, 6, 7, 9)], [B[k] for k in (0, 1, 3, 4, 5)], [D[k] for k in (0, 1, 2, 4)]
    if level == "far": A, B, D = [A[k] for k in (0, 2, 4, 6, 9)], [B[k] for k in (0, 2, 5)], [D[k] for k in (0, 2, 4)]
    for C, w, l in ((A, 1.30, 1.15), (B, 1.30, 1.15), (D, 1.30, 1.15)): ridge(im, C, "dune", w, l, level)
    return cut(im)


def pool(level):
    """Standing water: a broad pool with shallow bays, a light strip along its shore, two stones at its edge, a streak of sky on it. The ground only just rises round it."""
    im = IM("pool-1-" + level)
    P = [(2.42, 0.28), (2.16, 0.86), (1.52, 1.22), (0.86, 1.18), (0.30, 1.44), (-0.52, 1.52), (-1.18, 1.20), (-1.62, 0.78), (-2.22, 0.50), (-2.46, -0.10), (-2.14, -0.72), (-1.52, -0.98), (-0.92, -1.42), (-0.08, -1.56), (0.72, -1.36), (1.12, -0.98), (1.72, -0.86), (2.22, -0.36)]
    if level == "mid": P = [P[k] for k in (0, 1, 2, 4, 5, 7, 8, 9, 10, 12, 13, 14, 16)]
    if level == "far": P = [P[k] for k in (0, 2, 5, 8, 10, 13, 16)]
    def grown(d, z, wave=0.0):                                 # the outline moved out by d along its own normals
        r, m = [], len(P)
        for k in range(m):
            (ax, ay), (bx, by) = P[k - 1], P[(k + 1) % m]; tx, ty = bx - ax, by - ay; l = math.hypot(tx, ty); q = d + wave * math.sin(2.3 * k + 0.5); r.append((P[k][0] + ty / l * q, P[k][1] - tx / l * q, z))
        return im.add(r)
    a, b, c = grown(0.62, -0.05, 0.16), grown(0.02, 0.10), grown(-0.02, 0.045)
    im.bridge(a, b, "bank"); im.bridge(b, c, "bank")
    if level != "far": d = grown(-0.17, 0.05, 0.07); im.bridge(c, d, "pool2"); c = d
    im.cap(c, "pool1")
    if level != "far":
        for x, y, l in ((-0.62, 0.38, 0.86),): im.face(im.add([(x - l, y - 0.03, 0.08), (x - 0.1, y - 0.08, 0.08), (x + l, y + 0.03, 0.08), (x + 0.1, y + 0.08, 0.08)]), "glint")
        crag(im, 1.62, 1.12, 0.54, 0.42, 0.58, level, 212, mat="shore1", top="shoretop", n=5)
    if level == "near": crag(im, 2.32, 0.88, 0.32, 0.27, 0.30, level, 213, mat="shore2", top="shoretop", n=5)
    return cut(im)


GROUND = {"tuft-1": grass_tuft, "tuft-2": grass_long, "flowers-1": flowers_meadow, "flowers-2": flowers_tall, "reeds-1": reeds_cattail, "reeds-2": reeds_plume,
          "snowdrift-1": drift_one, "snowdrift-2": drift_two, "dune": dune, "pool": pool}
