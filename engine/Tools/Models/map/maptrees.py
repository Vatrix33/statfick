# maptrees.py: the map's trees (GM4 step C6): nine kinds in three shapes and four closed crowns, each at three levels (near, mid, far).
# Units: the old map's local unit (1.4 C), z up, foot at the origin. tree(kind, shape, level) gives an IM of itemkit's; colours by slot name.
import math, os, random, sys
sys.path.insert(0, os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "weapon-parts")))   # itemkit: step 9's kit
from mathutils import Vector
import itemkit as K
from itemkit import IM, MOVE, ROT

COL = dict(
    leaf1=("#8fce55", "#579a3d"), leaf2=("#7abf4c", "#468a3a"), leaf3=("#a6d65c", "#6ba842"), pine1=("#3fa06b", "#226a4b"), pine2=("#35905f", "#1d5d44"), pine3=("#4fae72", "#2b7550"),
    jungle1=("#3fa845", "#1f7238"), jungle2=("#5cbb45", "#2f8438"), jungle3=("#2f9650", "#186340"), palm1=("#86c94a", "#4c9238"), palm2=("#a4d455", "#639f3c"),
    frost1=("#6fb7a8", "#3f7f84"), frost2=("#82c4b6", "#4b8d92"), dusk1=("#3d6c78", "#1f3f55"), dusk2=("#4a7a80", "#28495c"), dusk3=("#55688e", "#303f66"),
    scrub1=("#b9b254", "#848039"), scrub2=("#cfb75a", "#97803a"), scrub3=("#97a852", "#66783a"), snow=("#ffffff", "#b9cfe6"),
    trunk=("#8a5c3c", "#583722"), bark=("#a9835c", "#73523a"), dead1=("#b3a08c", "#776556"), dead2=("#9a8675", "#645447"), char=("#5a4c55", "#30282f"), nut=("#7a4a2c", "#4e2c1a"))
GLOW = dict(ember=("#ffb13b", "#ff6a1f", ("#ff7a20", 1.6)))
KINDS = ("broad", "pine", "jungle", "dead", "ember", "palm", "frost", "dusk", "scrub")
CROWNS = ("broad", "pine", "jungle", "dusk")
SEG = dict(near=9, mid=6, far=5)
SHARP = dict(scrub=100.0)                   # the angle above which an edge is hard and inked; every other kind 50
# What a season does to the slots (GM4-60's approved strengths): the rest stays. Blossom: one broadleaf tree in seven, by the placement's tone.
SEASONS = dict(
    spring=dict(leaf1=("#a9e06a", "#69ad48"), leaf2=("#93d25a", "#579b42"), leaf3=("#bbe672", "#7dba4e"), scrub1=("#a9bf5c", "#74883e"), scrub2=("#bcc865", "#828f44"), scrub3=("#93bd5a", "#5f853c")),
    summer={},
    autumn=dict(leaf1=("#f2a03a", "#b8622a"), leaf2=("#e2603a", "#9c3530"), leaf3=("#f4c64a", "#bf862e"), scrub1=("#c79a4c", "#8c6532"), scrub2=("#d3a552", "#977036"), scrub3=("#b08c4a", "#785a30")),
    winter=dict(leaf1=("#ffffff", "#bcd0e8"), leaf2=("#f4f9ff", "#aec5e0"), leaf3=("#ffffff", "#c4d6ea"), pine1=("#7fb6a6", "#4a7f80"), pine2=("#73ab9d", "#427577"), pine3=("#8cc0ae", "#54898a"),
                dusk1=("#7f9fae", "#4c6a80"), dusk2=("#8babb4", "#547485"), dusk3=("#929fc0", "#5b6a90"),
                scrub1=("#e9eef2", "#aebccb"), scrub2=("#f2f5f8", "#b9c7d4"), scrub3=("#dfe7ec", "#a5b4c3")))
BLOSSOM = dict(leaf1=("#ffc4dc", "#e88bb4"), leaf2=("#ffd6e6", "#ee9dc0"), leaf3=("#ffb6d2", "#df7eaa"))


def lobes(im, balls, level, squash=0.88):
    """Leafy balls (centre, radius, slot) grown together: what lies inside a neighbour is left out."""
    seg, rings = SEG[level], dict(near=5, mid=3, far=3)[level]
    for n, (c, r, mat) in enumerate(balls):
        c = Vector(c)
        pts = []
        for i in range(1, rings):
            t = math.pi * i / rings
            for k in range(seg):
                a = 2 * math.pi * (k + 0.5 * (i % 2)) / seg + n
                w = 1.0 + (0.05 * math.sin(3 * a + 2 * n) if level == "near" else 0.0)
                pts.append(c + Vector((math.sin(t) * math.cos(a) * w, math.sin(t) * math.sin(a) * w, -math.cos(t) * squash)) * r)
        base = im.add(pts)
        low, high = im.add([c + Vector((0, 0, -r * squash)), c + Vector((0, 0, r * squash))])
        faces = []
        for i in range(rings - 2):
            for k in range(seg):
                a0, a1 = base[i * seg + k], base[i * seg + (k + 1) % seg]
                b0, b1 = base[(i + 1) * seg + k], base[(i + 1) * seg + (k + 1) % seg]
                faces += ([(a0, a1, b0), (a1, b1, b0)] if i % 2 else [(a0, a1, b1), (a0, b1, b0)])
        faces += [(base[(k + 1) % seg], base[k], low) for k in range(seg)] + [(base[(rings - 2) * seg + k], base[(rings - 2) * seg + (k + 1) % seg], high) for k in range(seg)]
        for f in faces:
            hidden = any(m != n and all(((im.v[i] - Vector(o)) * Vector((1, 1, 1 / squash)) if False else Vector((im.v[i].x - o[0], im.v[i].y - o[1], (im.v[i].z - o[2]) / squash))).length < q * 0.93 for i in f)
                         for m, (o, q, _) in enumerate(balls))
            if not hidden:
                im.face(f, mat)


def boughs(im, z, r, h, mat, level, turn=0.0, droop=0.10, points=None):
    """One storey of a conifer: a cone whose hem goes in points."""
    n = points or dict(near=8, mid=6, far=5)[level]
    if level == "far":
        ring = im.add([(r * math.cos(turn + 2 * math.pi * k / n), r * math.sin(turn + 2 * math.pi * k / n), z) for k in range(n)])
        im.fan(ring, (0, 0, z + h), mat)
        return
    ring = im.add([(r * q * math.cos(turn + math.pi * k / n), r * q * math.sin(turn + math.pi * k / n), z + dz) for k in range(2 * n) for q, dz in ((1.0, -droop * r) if k % 2 == 0 else (0.76, 0.06 * r),)])
    if level == "near":
        mid = im.add([(r * 0.45 * math.cos(turn + math.pi * k / n), r * 0.45 * math.sin(turn + math.pi * k / n), z + h * 0.46) for k in range(2 * n)])
        im.bridge(ring, mid, mat)
        im.fan(mid, (0, 0, z + h), mat)
    else:
        im.fan(ring, (0, 0, z + h), mat)
    im.fan(ring, (0, 0, z + 0.16 * h), mat, flip=True)


def stem(im, pts, radii, mat, level, seg=None):
    K.tube(im, pts if level != "far" else [pts[0], pts[-1]], radii if level != "far" else [radii[0], radii[-1]], seg=seg or dict(near=6, mid=4, far=3)[level], mat=mat, caps=False)


def frond(im, at, a, length, rise, mat, level):
    """A palm leaf: a folded blade that rises and hangs over."""
    out, side = Vector((math.cos(a), math.sin(a), 0)), Vector((-math.sin(a), math.cos(a), 0))
    steps = dict(near=((0.0, 0.05), (0.35, 0.34), (0.72, 0.28), (1.0, 0.0)), mid=((0.0, 0.05), (0.5, 0.36), (1.0, 0.0)), far=((0.0, 0.05), (0.55, 0.40), (1.0, 0.0)))[level]
    spine = [Vector(at) + out * length * t + Vector((0, 0, rise * math.sin(2.2 * t) - 1.35 * length * 0.42 * t * t)) for t, _ in steps]
    for (p, (_, w)), (q, (_, u)) in zip(zip(spine, steps), zip(spine[1:], steps[1:])):
        for s in (-1, 1):
            a0, b0 = p + side * s * w * length * 0.62 - Vector((0, 0, w * 0.55)), q + side * s * u * length * 0.62 - Vector((0, 0, u * 0.55))
            ids = im.add([p, a0, b0, q])
            im.face((ids[0], ids[1], ids[2], ids[3]) if u else (ids[0], ids[1], ids[3]), mat)


def broad(im, v, level, cols=("leaf1", "leaf2", "leaf3"), trunk="trunk"):
    a, b = cols[v % 3], cols[(v + 1) % 3]
    if v == 0:      # three round heads
        balls = [((0.05, 0.2, 3.35), 1.28, a), ((-1.12, -0.30, 2.35), 1.05, a), ((1.12, -0.20, 2.45), 1.08, a), ((0.0, -0.95, 2.05), 0.92, a)]
        top = 1.7
    elif v == 1:    # tall
        balls = [((0.05, 0.1, 4.15), 1.02, a), ((-0.72, -0.1, 3.05), 1.05, a), ((0.78, 0.0, 2.80), 1.02, a), ((-0.05, -0.80, 2.15), 0.86, a)]
        top = 1.9
    else:           # wide and old
        balls = [((0.1, 0.35, 3.10), 1.35, a), ((-1.70, 0.05, 2.35), 1.02, a), ((1.75, 0.10, 2.50), 1.00, a), ((-0.70, -0.80, 2.05), 0.98, a), ((0.85, -0.75, 2.10), 0.95, a)]
        top = 1.5
    if level == "far":
        c = balls[0]
        balls = [((c[0][0], c[0][1], c[0][2] - (0.75 if v != 1 else 1.05)), c[1] * (1.60 if v == 0 else 1.45 if v == 1 else 1.75), a)]
    elif level == "mid":
        balls = balls[:3]
    stem(im, [(0, 0, 0), (0.05, 0, 0.7), (0, 0, top)], [0.42, 0.28, 0.26], trunk, level)
    lobes(im, balls, level, 0.88 if level != "far" else (0.84, 1.25, 0.68)[v])


def jungle(im, v, level):
    a, b = f"jungle{v % 3 + 1}", f"jungle{(v + 1) % 3 + 1}"
    h = (4.3, 5.0, 3.7)[v]
    stem(im, [(0, 0, 0), (0.18, 0, h * 0.35), (0.05, 0, h * 0.8)], [0.50, 0.26, 0.24], "bark", level)
    flat = [((0.0, 0.1, h), 1.75, a), ((-1.45, -0.2, h - 0.75), 1.20, a), ((1.45, 0, h - 0.95), 1.25, b), ((0.15, -1.0, h - 0.95), 1.05, a), ((0.5, 0.2, h * 0.50), 0.80, b)]
    if v == 1:
        flat = [((0.1, 0, h), 1.55, a), ((-0.95, 0, h - 1.25), 1.25, b), ((1.05, -0.1, h - 1.7), 1.15, a), ((-0.4, -0.5, h - 2.6), 0.85, a)]
    elif v == 2:
        flat = [((-0.9, 0.1, h), 1.45, a), ((1.0, 0, h - 0.25), 1.50, a), ((0.0, -0.75, h - 0.6), 1.15, b), ((-1.9, -0.1, h - 0.7), 0.90, b)]
    if level == "far":
        flat = [((0, 0, h - 0.25), 2.15 if v != 1 else 1.75, a)]
    elif level == "mid":
        flat = flat[:3]
    lobes(im, flat, level, 0.56 if v != 1 else 0.70)


def pine(im, v, level, cols=("pine1", "pine2", "pine3"), wide=1.0, snow=False, droop=0.10, sway=0.0):
    a = cols[v % len(cols)]
    storeys = (((0.75, 1.75, 2.1), (2.0, 1.38, 1.95), (3.2, 0.98, 2.0)), ((0.7, 1.45, 1.9), (1.8, 1.25, 1.8), (2.9, 1.0, 1.7), (3.9, 0.70, 1.7)), ((0.65, 1.95, 1.9), (1.75, 1.45, 2.2)))[v]
    if level == "far":
        z, top = storeys[0][0], storeys[-1][0] + storeys[-1][2]
        storeys = ((z, storeys[0][1], (top - z) * 0.62), (z + (top - z) * 0.40, storeys[0][1] * 0.68, (top - z) * 0.60))
    stem(im, [(0, 0, 0), (0, 0, 1.0)], [0.32, 0.26], "trunk", level)
    for i, (z, r, h) in enumerate(storeys):
        one = IM("s")
        boughs(one, z, r * wide, h, a, level, turn=i * 0.55 + v, droop=droop)
        if snow:        # a white cap over the upper part of every storey, wide enough to show under the next one
            n, t = dict(near=8, mid=6, far=5)[level], i * 0.55 + v
            if level == "far":
                rim = [(r * wide * 0.62, h * 0.38 + 0.07, t + 2 * math.pi * k / n) for k in range(n)]
            else:
                rim = [((0.86, h * 0.12, 0.60, h * 0.40)[0 if k % 2 == 0 else 2] * r * wide, (h * 0.14 if k % 2 == 0 else h * 0.36) + 0.09, t + math.pi * k / n) for k in range(2 * n)]
            one.fan(one.add([(q * math.cos(a_), q * math.sin(a_), z + dz) for q, dz, a_ in rim]), (0, 0, z + h * 1.05), "snow")
        im.merge(one, MOVE(sway * i, 0, 0))


def bare(im, v, level, mat, tips=None):
    trunks = ([(0, 0, 0), (0.14, 0, 1.3), (-0.10, 0, 2.5), (0.22, 0, 3.7)], [(0, 0, 0), (-0.22, 0, 1.1), (0.10, 0, 2.2), (-0.30, 0, 3.2)], [(0, 0, 0), (0.05, 0, 0.9), (0.30, 0, 1.8), (0.25, 0, 2.7)])[v]
    arms = (((-1, 1.55, 1.5, 0.1), (1, 2.15, 1.35, -0.2), (-1, 2.75, 0.85, -0.1), (1, 1.2, 0.8, 0.3)), ((1, 1.2, 1.6, 0.0), (-1, 1.9, 1.3, -0.3), (1, 2.4, 0.9, 0.2)), ((-1, 1.0, 1.35, 0.1), (1, 1.5, 1.45, -0.2), (-1, 1.9, 0.9, 0.3)))[v]
    seg = dict(near=6, mid=4, far=3)[level]
    K.tube(im, trunks if level != "far" else [trunks[0], trunks[2], trunks[3]], [0.46, 0.34, 0.24, 0.07] if level != "far" else [0.46, 0.26, 0.09], seg=seg, mat=mat, caps=False)
    for i, (s, z, l, y) in enumerate(arms if level == "near" else arms[:2] if level == "far" else arms[:3]):
        pts = [(0, 0, z), (s * l * 0.55, y * 0.5, z + 0.30), (s * l, y, z + 1.0)]
        if level == "far":
            pts = [pts[0], pts[2]]
        K.tube(im, pts, [0.20, 0.15, 0.05] if len(pts) == 3 else [0.20, 0.07], seg=max(3, seg - 1), mat=mat, caps=False)
        if level == "near" and i < 2:
            K.tube(im, [(s * l * 0.55, y * 0.5, z + 0.30), (s * l * 1.05, y - 0.35, z + 0.34)], [0.11, 0.04], seg=3, mat=mat, caps=False)
        if tips:
            gem(im, (s * l, y, z + 1.02), 0.27 if level != "far" else 0.32, tips)
    if tips:
        gem(im, (trunks[3][0], trunks[3][1], trunks[3][2] + 0.05), 0.25, tips)


def gem(im, c, r, mat):
    ids = im.add([(c[0] + r, c[1], c[2]), (c[0], c[1] + r, c[2]), (c[0] - r, c[1], c[2]), (c[0], c[1] - r, c[2]), (c[0], c[1], c[2] + 1.5 * r), (c[0], c[1], c[2] - r)])
    for k in range(4):
        im.face((ids[k], ids[(k + 1) % 4], ids[4]), mat)
        im.face((ids[(k + 1) % 4], ids[k], ids[5]), mat)


def palm(im, v, level):
    h, lean = (3.7, 4.4, 3.0)[v], (0.75, -0.55, 1.15)[v]
    pts = [(lean * t * t, 0, h * t) for t in (0, 0.35, 0.7, 1.0)]
    K.tube(im, pts if level == "near" else [pts[0], pts[2], pts[3]] if level == "mid" else [pts[0], pts[3]], ([0.36, 0.23, 0.20, 0.19] if level == "near" else [0.36, 0.21, 0.19] if level == "mid" else [0.36, 0.2]), seg=dict(near=6, mid=4, far=3)[level], mat="bark", caps=False)
    n = dict(near=8, mid=6, far=5)[level]
    for k in range(n):
        frond(im, (lean, 0, h - 0.05), 2 * math.pi * k / n + 0.3 * v + 0.2, (2.05 if k % 2 else 1.85) * (1.08 if level == "far" else 1.0), 0.62 if k % 2 else 0.95, "palm1" if (k + v) % 2 else "palm2", level)
    if level == "near":
        for a in (3.9, 4.9, 5.8):
            gem(im, (lean + 0.26 * math.cos(a), 0.26 * math.sin(a), h - 0.28), 0.17, "nut")


def scrub(im, v, level):
    a, b = f"scrub{v + 1}", f"scrub{(v + 1) % 3 + 1}"
    spots = (((0, 0.1, 1.0, 1.75), (-0.95, -0.15, 0.72, 1.15), (0.92, -0.2, 0.70, 1.10)), ((0, 0, 0.95, 1.55), (0.95, 0.05, 0.62, 0.95)), ((-0.45, 0.1, 0.92, 1.50), (0.60, -0.1, 0.80, 1.25), (-1.35, -0.25, 0.55, 0.80)))[v]
    for i, (x, y, r, h) in enumerate(spots if level != "far" else spots[:1]):
        one = IM("s")
        k = 1.0 if level != "far" else 1.35
        n = dict(near=7, mid=5, far=5)[level]
        slot = a if i != 1 else b
        # a ragged bowl: narrow foot, wide shoulder in points, a low rounded top
        foot = one.add([(0.45 * r * k * math.cos(math.pi * m / n), 0.45 * r * k * math.sin(math.pi * m / n), 0.0) for m in range(2 * n)])
        rim = one.add([(q * r * k * math.cos(math.pi * m / n + i), q * r * k * math.sin(math.pi * m / n + i), z * h) for m in range(2 * n) for q, z in ((1.08, 0.62) if m % 2 == 0 else (0.74, 0.40),)])
        one.bridge(foot, rim, slot)
        if level == "near":
            top = one.add([(q * r * math.cos(math.pi * m / n + i), q * r * math.sin(math.pi * m / n + i), z * h) for m in range(2 * n) for q, z in ((0.52, 0.98) if m % 2 else (0.42, 0.72),)])
            one.bridge(rim, top, slot)
            one.fan(top, (0, 0, 0.80 * h), slot)
        else:
            one.fan(rim, (0, 0, 0.92 * h), slot)
        im.merge(one, MOVE(x, y, 0))


def crown(im, kind, level):
    """A piece of closed forest, about 9 units across: only what shows from above."""
    rnd = random.Random("crown" + kind)
    spots = [(0, 0)] + [(2.75 * math.cos(a), 2.75 * math.sin(a)) for a in (0.2, 1.3, 2.35, 3.4, 4.45, 5.5)]
    for i, (x, y) in enumerate(spots if level != "far" else spots[::2]):
        x, y, up = x + rnd.uniform(-0.25, 0.25), y + rnd.uniform(-0.25, 0.25), rnd.uniform(-0.35, 0.35)
        one = IM("c")
        lv = "mid" if level == "near" else "far"
        big = 1.0 if level != "far" else 1.45
        if kind in ("pine", "dusk"):
            a = f"{kind}{i % 3 + 1}"
            boughs(one, 1.3 + up, 1.95 * big, 2.0 * big, a, lv, turn=i)
            if level != "far":
                boughs(one, 2.5 + up, 1.30 * big, 2.2 * big, a, lv, turn=i + 0.5)
        else:
            a = f"{'leaf' if kind == 'broad' else 'jungle'}{i % 3 + 1}"
            lobes(one, [((0, 0, 2.5 + up), 1.90 * big, a)] + ([((0.95, -0.95, 2.1 + up), 1.15, a)] if level == "near" else []), lv, 0.80 if kind == "broad" else 0.62)
        im.merge(one, MOVE(x, y, 0))


def tree(kind, v, level="near"):
    im = IM(f"{kind}{v}-{level}")
    if kind == "broad": broad(im, v, level)
    elif kind == "pine": pine(im, v, level)
    elif kind == "frost": pine(im, v, level, cols=("frost1", "frost2"), wide=0.90, snow=True)
    elif kind == "dusk": pine(im, v, level, cols=("dusk1", "dusk2", "dusk3"), wide=0.78, droop=0.26, sway=(0.10, -0.08, 0.14)[v])
    elif kind == "jungle": jungle(im, v, level)
    elif kind == "dead": bare(im, v, level, "dead1" if v != 1 else "dead2")
    elif kind == "ember": bare(im, v, level, "char", "ember")
    elif kind == "palm": palm(im, v, level)
    elif kind == "scrub": scrub(im, v, level)
    elif kind.startswith("crown-"): crown(im, kind[6:], level)
    return im


def triangles(im):
    return sum(len(f) - 2 for f in im.f)
