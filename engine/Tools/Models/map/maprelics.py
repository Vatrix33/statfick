# maprelics.py: the map's relics (GM4 step C7, part 2; approved: GM4-83, GM4-84, GM4-88, GM4-89). Units, levels and slots as maptrees.py; z up, the front to the south (-Y).
import math, random
import maptrees as T
from maptrees import K, IM, MOVE, ROT
from mathutils import Matrix, Vector

COL = dict(steel1=("#dbe3ec", "#8e98b0"), steel2=("#b4bfce", "#737d97"), rust=("#b9774f", "#7c4a3a"), guard=("#e0a94e", "#99652f"), grip=("#a8473f", "#6d2a34"),
           rag1=("#e2604f", "#a0333c"), earth1=("#a97a52", "#74503c"), blade1=("#a9b856", "#71813c"), blade2=("#c2bd62", "#8a8444"),
           slab1=("#d6d2c8", "#928d96"), slab2=("#c0bbb4", "#7e7985"), gravemoss=("#a9cb6c", "#6c9354"), poppy=("#e5533f", "#a32f39"),
           bone1=("#fbf3df", "#c3b29c"), bone2=("#eee0c2", "#ae9a84"), drift1=("#fae9bb", "#d8b87c"),
           pole=("#9c7150", "#643f33"), board1=("#a9825f", "#6c4b3c"), board2=("#94704f", "#5c4034"), rim=("#7b5942", "#4b332b"), iron2=("#7f8799", "#4d5266"), cord=("#e6cf95", "#a5875a"),
           rag2=("#5b86c4", "#38578f"), rag3=("#ece0c6", "#ab9b8e"), field=("#cf4a42", "#8a2c38"), flag1=("#d2493f", "#8c2b37"),
           carved1=("#ddd2b8", "#978c88"), carved2=("#c9bca2", "#83777a"), carved3=("#9d9088", "#6d6268"), growth1=("#7cbc4e", "#468a40"), growth2=("#9ad058", "#5fa045"), wild1=("#6fb548", "#3f803a"), wild2=("#8dc652", "#549440"),
           ring1=("#c9c6bf", "#87828d"), ring2=("#b5b0ab", "#746f7b"), ringmoss=("#9cc761", "#5f8c4c"), dry1=("#a9b856", "#71813c"), dry2=("#c2bd62", "#8a8444"), turf=("#b3b85f", "#7d8344"), barrow=("#a97a52", "#74503c"), greencopper=("#6fc3a4", "#3c8578"), leafy=("#8fce55", "#579a3d"))


def tuft(im, x, y, size, level, seed, mats=("blade1", "blade2"), count=None):
    """A tuft of broad grass blades that lean outward; a blade is a three-sided spike, bent once near."""
    rnd = random.Random(seed)
    n = count or dict(near=5, mid=4, far=2)[level]
    for i in range(n):
        a = 2 * math.pi * i / n + rnd.uniform(-0.35, 0.35)
        out = Vector((math.cos(a), math.sin(a) * 0.8, 0))
        h, w = size * rnd.uniform(0.75, 1.15), size * (0.20 if level == "near" else 0.21 if level == "mid" else 0.30)
        foot, lean = Vector((x, y, -0.05)) + out * size * 0.16, size * rnd.uniform(0.35, 0.6)
        mat = mats[i % len(mats)]
        def ring(c, r):
            return im.add([c + Vector((r * math.cos(a + t), r * math.sin(a + t), 0)) for t in (math.pi / 3, math.pi, 5 * math.pi / 3)])
        low, tip = ring(foot, w), foot + out * lean + Vector((0, 0, h))
        if level == "near":
            mid = ring(foot + out * lean * 0.30 + Vector((0, 0, h * 0.55)), w * 0.80)
            im.bridge(low, mid, mat); low = mid
        im.fan(low, tip, mat)


def heap(im, x, y, rx, ry, h, mat, level, seed, seg=None, rows=None, z=-0.04, top=(0, 0)):
    """A low heap of earth or sand: an uneven oval that rises to a rounded top; top: how far that stands from the middle, so that one side is gentle and the other steep."""
    rnd, n = random.Random(seed), seg or dict(near=11, mid=8, far=6)[level]
    k = [rnd.uniform(0.88, 1.12) for _ in range(n)]
    rows = rows or dict(near=((1.0, 0.0), (0.72, 0.62), (0.36, 0.95)), mid=((1.0, 0.0), (0.60, 0.80)), far=((1.0, 0.0),))[level]
    prev = None
    for q, t in rows:
        r = im.add([(x + top[0] * t + rx * q * k[i] * math.cos(2 * math.pi * i / n), y + top[1] * t + ry * q * k[i] * math.sin(2 * math.pi * i / n), z + h * t) for i in range(n)])
        if prev: im.bridge(prev, r, mat)
        prev = r
    im.fan(prev, (x + top[0], y + top[1], z + h), mat)


def cut(im, z=-0.015):
    """What is under the ground is taken away, so that no edge runs on below it."""
    v, f, m = im.v, im.f, im.m
    out, at = IM(im.name), {}
    def keep(key, p):
        if key not in at: at[key] = out.add([p])[0]
        return at[key]
    for face, mat in zip(f, m):
        ring = []
        for i, j in zip(face, face[1:] + face[:1]):
            a, b = v[i], v[j]
            if a.z >= z: ring.append(keep(i, a))
            if (a.z >= z) != (b.z >= z):
                p, q = (i, j) if i < j else (j, i)
                t = (z - v[p].z) / (v[q].z - v[p].z); ring.append(keep((p, q), v[p] + (v[q] - v[p]) * t))
        ring = [k for n, k in enumerate(ring) if k != ring[n - 1]]
        if len(ring) >= 3: out.face(ring, mat)
    im.v, im.f, im.m = out.v, out.f, out.m
    return im


def poppy(im, x, y, z, size, lean=(0, 0)):
    """A field poppy on its stalk: an open red cup, one colour all through (a pale flower with a dark heart looks like an eye)."""
    top = Vector((x + lean[0], y + lean[1], z))
    K.tube(im, [(x, y, 0.0), tuple(top)], [0.035, 0.03], seg=3, mat="blade1", caps=False)
    cup = im.add([top + Vector((size * q * math.cos(a), size * q * math.sin(a), size * 0.75 * q)) for a, q in ((2 * math.pi * k / 10 + 0.25, 1.0 if k % 2 else 0.80) for k in range(10))])
    im.fan(cup, tuple(top), "poppy")


# ---------------------------------------------------------------------------------------------- a sword left in the ground
def sword(level):
    """A great sword left standing: notched on both edges, leaning, rust where it goes into the turned earth, a red rag tied round the grip, grass grown at its foot."""
    im, s = IM("weapon-1-" + level), IM("s")
    W, B = 0.37, 2.20                                      # the blade's half width at the guard and its length above the ground
    # stations up the blade: height, left edge, right edge (the notches are bites out of an edge)
    rows = dict(near=((-0.5, 0.30, 0.30), (0.42, 0.33, 0.33), (0.66, 0.34, 0.34), (0.80, 0.34, 0.17), (1.00, 0.35, 0.35), (1.22, 0.35, 0.35), (1.36, 0.19, 0.35), (1.50, 0.36, 0.36), (B, W, W)),
                mid=((-0.5, 0.30, 0.30), (0.55, 0.34, 0.34), (0.80, 0.35, 0.15), (1.08, 0.35, 0.35), (B, W, W)), far=((-0.4, 0.34, 0.34), (B, W + 0.03, W + 0.03)))[level]
    t, f = 0.10, 0.125                                     # half the blade's thickness, half the fuller's width
    prev = None
    for i, (z, l, r) in enumerate(rows):
        tilt = 0.10 if i == 1 and level != "far" else 0.0   # the rust's edge runs aslant
        if level == "far": ring = [(-l, 0, z), (0, -t * 1.5, z), (r, 0, z), (0, t * 1.5, z)]
        else: ring = [(-l, 0, z + tilt), (-f, -t, z + tilt * 0.4), (f, -t, z - tilt * 0.4), (r, 0, z - tilt), (f, t, z - tilt * 0.4), (-f, t, z + tilt * 0.4)]
        ring = s.add(ring)
        if prev:
            rusty = i == 1 and level != "far"
            s.bridge(prev, ring, mats=["rust"] * 6 if rusty else ["steel1"] * 4 if level == "far" else ["steel1", "steel2", "steel1", "steel1", "steel2", "steel1"])
        prev = ring
    # the guard: arms that bend toward the blade, thicker at their ends
    if level == "far":
        b = s.add([(-0.98, 0, B - 0.05), (0, -0.20, B), (0.98, 0, B - 0.05), (0, 0.20, B)]); c = s.add([(-0.92, 0, B + 0.26), (0, -0.16, B + 0.32), (0.92, 0, B + 0.26), (0, 0.16, B + 0.32)])
        s.bridge(b, c, "guard"); s.face(c, "guard")
    else:
        arm = [(-1.02, 0, B - 0.10), (-0.60, 0, B + 0.08), (0, 0, B + 0.12), (0.60, 0, B + 0.08), (1.02, 0, B - 0.10)]
        rad = [0.18, 0.14, 0.19, 0.14, 0.18]
        if level == "mid": arm, rad = [arm[0], arm[2], arm[4]], [0.17, 0.18, 0.17]
        K.tube(s, arm, rad, seg=dict(near=6, mid=4)[level], mat="guard")
    # the grip, wound in three turns, and the pommel
    g0, g1 = B + 0.22, B + 1.08
    if level == "near":
        prof, n = [], 3
        for i in range(n): prof += [(0.125, (g1 - g0) * i / n), (0.165, (g1 - g0) * (i + 0.86) / n)]
        K.lathe(s, prof + [(0.12, g1 - g0)], seg=6, mat="grip", axis_matrix=MOVE(0, 0, g0))
        K.lathe(s, [(0.0, 0.0), (0.17, 0.05), (0.27, 0.22), (0.17, 0.40), (0.0, 0.46)], seg=6, mat="guard", axis_matrix=MOVE(0, 0, g1 - 0.04))
    elif level == "mid":
        K.tube(s, [(0, 0, g0), (0, 0, g1)], [0.14, 0.15], seg=4, mat="grip", caps=False); T.gem(s, (0, 0, g1 + 0.14), 0.25, "guard")
    else:
        K.tube(s, [(0, 0, g0), (0, 0, g1 + 0.05)], [0.16, 0.16], seg=3, mat="grip", caps=False); s.fan(s.add([(0.27 * math.cos(a), 0.27 * math.sin(a), g1) for a in (0.5, 2.6, 4.7)]), (0, 0, g1 + 0.42), "guard")
    M = MOVE(0, 0, 0) @ ROT("Y", 13) @ ROT("X", -5) @ ROT("Z", -14)
    im.merge(s, M)
    if level != "far":                                     # the rag: a knot and two tails that blow to the east
        at = M @ Vector((0, 0, g1 - 0.16))
        K.lathe(im, [(0.0, -0.13), (0.22, -0.10), (0.24, 0.08), (0.0, 0.13)], seg=6 if level == "near" else 4, mat="rag1", axis_matrix=Matrix.Translation(at) @ ROT("Y", 13))
        tails = (((0.10, 0.02, 0.10), (0.48, 0.17, 0.17), (0.86, 0.02, 0.17), (1.30, 0.12, 0.19)), ((0.10, -0.06, 0.09), (0.40, -0.10, 0.14), (0.66, -0.34, 0.15), (0.94, -0.42, 0.15)))
        for i, tail in enumerate(tails if level == "near" else tails[:1]):
            if level == "mid": tail = (tail[0], tail[1], tail[3])
            y = -0.10 - 0.12 * i
            up = im.add([at + Vector((u, y - 0.10 * u, z + q)) for u, z, q in tail] )
            low = im.add([at + Vector((u - (0.20 if n == len(tail) - 1 else 0), y - 0.10 * u - 0.10, z - q)) for n, (u, z, q) in enumerate(tail)])
            im.bridge(low, up, "rag1", closed=False)
    if level != "far":
        heap(im, 0.02, 0.0, 0.78, 0.58, 0.20, "earth1", level, 5, seg=8 if level == "near" else 6, rows=((1.0, 0.0), (0.62, 0.55)) if level == "near" else ((1.0, 0.0),))
        for i, (x, y, q) in enumerate(((-0.62, -0.18, 0.80), (0.58, -0.32, 0.62), (0.50, 0.34, 0.60))):
            if level == "near" or i < 2: tuft(im, x, y, q, level, 11 + i, count=3 if i == 2 else None)
    else: tuft(im, -0.42, -0.10, 0.85, level, 11); tuft(im, 0.45, -0.18, 0.62, level, 12)
    return cut(im)


# ---------------------------------------------------------------------------------------------- a grave
def grave(level):
    """An old headstone on the battlefield: sunk to one side, a corner broken off and lying before it, pale moss grown over its shoulder, the earth before it settled, three poppies."""
    im, s = IM("grave-1-" + level), IM("s")
    w, h, d = 0.74, 1.72, 0.25                               # half the width, the height to the arch's spring, half the depth
    arch = dict(near=7, mid=4, far=3)[level]
    top = [(w * math.cos(math.pi * k / arch), h + 0.62 * math.sin(math.pi * k / arch)) for k in range(arch + 1)]          # from the east round to the west
    if level != "far":                                      # the broken corner: the east shoulder is gone
        gone = dict(near=2, mid=1)[level]
        top = [(w, h - 0.22), (w - 0.19, h - 0.06), (w - 0.17, h + 0.20)] + top[gone + (0 if level == "near" else 1):] if level == "near" else [(w, h - 0.22), (w - 0.24, h + 0.14)] + top[2:]
    out = [(-w * 1.02, -0.4), (w * 1.02, -0.4)] + top        # counter-clockwise from the west foot, seen from the south
    n, b = len(out), (0.09 if level == "near" else 0.0)
    c = (0.0, 0.9)
    front_in = [(x - math.copysign(min(abs(x), b), x), z - (b if z > h - 0.05 else 0.0)) for x, z in out]
    fo, bo = s.add([(x, -d + b, z) for x, z in out]), s.add([(x, d, z) for x, z in out])
    if b:
        fi = s.add([(x, -d, z) for x, z in front_in]); s.bridge(fo, fi, "slab1"); s.cap(fi, "slab1")
    else: s.cap(fo, "slab1")
    s.bridge(bo, fo, "slab2" if level == "near" else "slab1"); s.cap(list(reversed(bo)), "slab2" if level == "near" else "slab1")
    # the moss: a lumpy patch over the west shoulder that leaves the crown bare, and more that climbs from the ground
    count = dict(near=6, mid=4, far=3)[level]
    a1 = math.pi * dict(near=0.54, mid=0.54, far=0.54)[level]
    rim = [(-w, h - 0.34)] if level != "far" else []
    rim += [(w * math.cos(math.pi + (a1 - math.pi) * k / (count - 1)), h + 0.62 * math.sin(math.pi + (a1 - math.pi) * k / (count - 1))) for k in range(count)]
    thick = dict(near=(0.03, 0.09, 0.06, 0.10, 0.07, 0.08, 0.02), mid=(0.03, 0.10, 0.08, 0.09, 0.03), far=(0.08, 0.10, 0.03))[level]
    hang = dict(near=(0.03, 0.40, 0.72, 0.44, 0.46, 0.20, 0.03), mid=(0.04, 0.62, 0.50, 0.26, 0.04), far=(0.55, 0.46, 0.06))[level]
    behind = dict(near=(0.3, 0.55, 0.40, 0.50, 0.15, -0.15, -0.8), mid=(0.3, 0.5, 0.4, 0.0, -0.7), far=(0.4, 0.3, -0.6))[level]
    F, B2, hem = [], [], []
    for (x, z), m, q, k in zip(rim, thick, hang, behind):
        n = Vector((x / w, 0, max(0.0, z - h) / 0.62)).normalized()
        top_ = Vector((x, 0, z)) + n * m
        F.append(top_ + Vector((0, -d - 0.06, 0))); B2.append(top_ + Vector((0, (d + 0.06) * k, 0)))
        hem.append(Vector((x, -d - (0.03 if q > 0.1 else 0.02), z)) - n * q * (0.45 if x < -0.5 else 0.15) - Vector((0, 0, q * 0.60)))
    front, back = s.add(F), s.add(B2)
    s.bridge(s.add(hem), front, "gravemoss", closed=False); s.bridge(front, back, "gravemoss", closed=False)
    if level != "far":
        y0 = -d - 0.02
        climb = [(-w - 0.05, 0.0), (-0.12, 0.0), (-0.26, 0.40), (-0.44, 0.34), (-0.50, 0.78), (-0.64, 0.70), (-w - 0.05, 1.04)] if level == "near" else [(-w - 0.04, 0.0), (-0.14, 0.0), (-0.48, 0.62), (-w - 0.04, 0.98)]
        s.fan(s.add([(x, y0, z) for x, z in climb]), (-w + 0.16, y0 - 0.10, 0.30), "gravemoss")
        side = s.add([(-w - 0.05, y0, 0.0), (-w - 0.05, y0, 1.04 if level == "near" else 0.98), (-w - 0.05, 0.10, 0.62), (-w - 0.05, 0.16, 0.0)]); s.face(tuple(reversed(side)), "gravemoss")
    if level == "near":                                      # a small one low on the east side
        a = s.add([(w - 0.34, y0, 0.18), (w + 0.04, y0 + 0.02, 0.18), (w + 0.04, y0 + 0.02, 0.56), (w - 0.14, y0, 0.62)])
        s.fan(a, (w - 0.14, y0 - 0.08, 0.36), "gravemoss")
    M = MOVE(0, 0.42, 0) @ ROT("Y", -8) @ ROT("X", 9) @ ROT("Z", -16)
    im.merge(s, M)
    heap(im, 0.02, -0.52, 0.98, 0.84, 0.36, "earth1", level, 3, seg=dict(near=11, mid=7, far=6)[level], top=(0, 0.10))
    if level != "far":
        chip = IM("chip")                                    # the corner that broke off
        a, b2 = chip.add([(-0.26, -0.18, 0), (0.24, -0.20, 0), (0.30, 0.16, 0), (-0.14, 0.22, 0)]), chip.add([(-0.20, -0.14, 0.24), (0.12, -0.16, 0.34), (0.20, 0.10, 0.28), (-0.10, 0.16, 0.20)])
        chip.bridge(a, b2, "slab2"); chip.face(b2, "slab1")
        im.merge(chip, MOVE(1.18, -0.42, -0.04) @ ROT("Z", 24))
        tuft(im, -0.98, 0.10, 0.72, level, 21); tuft(im, 0.98, 0.30, 0.60, level, 22)
    if level == "near":
        tuft(im, -0.84, -1.02, 0.46, level, 23, count=4)
        for x, y0, z, q in ((-0.56, -0.74, 0.70, 0.25), (-0.30, -0.98, 0.56, 0.21), (-0.70, -1.10, 0.46, 0.18)): poppy(im, x, y0, z, q, (0.05, -0.05))
    elif level == "far": tuft(im, -0.92, 0.05, 0.75, level, 21)
    return cut(im)


# ---------------------------------------------------------------------------------------------- the ribs of a great beast
def vee(im, pts, radius, side, mat):
    """A bone from afar: two faces that meet in a ridge, open behind. side: -1 or 1 a rib's ridge outward, 0 the backbone's upward."""
    pts, rows = [Vector(p) for p in pts], []
    for i, p in enumerate(pts):
        t = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
        across = t.cross(Vector((1, 0, 0)) if side else Vector((0, 1, 0))).normalized() if side == 0 else Vector((1, 0, 0))
        r_ = radius[i]
        ridge_, a, b = (p + Vector((0, 0, r_)), p + Vector((0, -r_, -0.35 * r_)), p + Vector((0, r_, -0.35 * r_))) if side == 0 else (p + Vector((0.1 * r_, side * r_ * 0.7, 0.25 * r_)), p - across * r_, p + across * r_)
        rows.append(im.add([a, ridge_, b]))
    for q, w_ in zip(rows, rows[1:]): im.bridge(q, w_, mat, closed=False)


def ribs_back(level):
    """The ribs of a great beast that lay down and never got up: the backbone rises out of the sand and sinks into it again, the ribs come down on both sides, one is broken and its end lies in the sand, and the sand has drifted over the tail's half."""
    im, one = IM("ribcage-1-" + level), IM("bones")
    seg = dict(near=7, mid=5, far=3)[level]
    n = dict(near=6, mid=5, far=4)[level]
    ridge = lambda t: Vector((-3.9 + 7.8 * t, 0.35 * math.sin(3.2 * t - 0.4), 3.10 * max(0.0, math.sin(math.pi * (0.045 + 0.92 * t))) ** 0.62 - 0.55 - 6.0 * max(0.0, t - 0.90) - 8.0 * max(0.0, 0.10 - t)))
    # the backbone: knuckle and waist in turn, a blunt spur swept back on each knuckle
    m = dict(near=12, mid=6, far=4)[level]
    if level == "near":
        pts, rad = [], []
        for i in range(m + 1):
            q = 1.12 - 0.50 * i / m + 0.12 * math.sin(math.pi * i / m)
            if i: pts.append(ridge((i - 0.5) / m)); rad.append(0.19 * q)
            pts.append(ridge(i / m)); rad.append(0.34 * q)
        K.tube(one, pts, rad, seg=seg, mat="bone1", caps=False)
    elif level == "far": vee(one, [Vector((*ridge(q).xy, 0.35 * r)) if q in (0.0, 1.0) else ridge(q) for q, r in ((0.0, 0.44), (0.26, 0.40), (0.62, 0.32), (1.0, 0.20))], [0.44, 0.40, 0.32, 0.20], 0, "bone1")
    else: K.tube(one, [ridge(i / m) for i in range(m + 1)], [(0.36 - 0.15 * i / m) * (1 if level == "mid" else 1.15) for i in range(m + 1)], seg=seg, mat="bone1", caps=False)
    if level != "far":
        for i in range(2, m - 1) if level == "near" else range(1, m):                 # none at the ends, where a spur would look like an ear
            p, d = ridge(i / m), (ridge(min(1, i / m + 0.03)) - ridge(max(0, i / m - 0.03))).normalized()
            up, q = Vector((-d.z, 0, d.x)), 1.02 - 0.42 * i / m + 0.16 * math.sin(math.pi * i / m)
            foot = [p + (d * u + Vector((0, v, 0)) + up * 0.18) * q for u, v in ((-0.20, -0.10), (0.20, -0.10), (0.20, 0.10), (-0.20, 0.10))]
            tip = [p + (d * (0.24 + u) + Vector((0, v, 0)) + up * 0.62) * q for u, v in ((-0.08, -0.05), (0.08, -0.05), (0.08, 0.05), (-0.08, 0.05))]
            if level == "near": a, b = one.add(foot), one.add(tip); one.bridge(a, b, "bone1"); one.face(b, "bone1")
            else: one.fan(one.add([foot[0], foot[1], (foot[2] + foot[3]) / 2]), sum(tip, Vector()) / 4, "bone1")
    for i in range(n):
        u = i / (n - 1)
        t = 0.17 + 0.60 * u
        p = ridge(t); wide = 0.80 + 1.05 * math.sin(math.pi * (0.16 + 0.68 * u))
        for side in (1, -1):
            path = [p + Vector((0, side * 0.10, -0.02)), p + Vector((0.34, side * wide * 0.56, -p.z * 0.08)), p + Vector((0.66, side * wide * 0.94, -p.z * 0.36)), Vector((p.x + 0.72, side * wide * 1.04, p.z * 0.26)), Vector((p.x + 0.62, side * wide * 0.90, -0.35))]
            rad = [0.12, 0.175, 0.215, 0.205, 0.16]
            if side < 0 and i == dict(near=3, mid=2, far=-1)[level]: path, rad = path[:3] + [path[2] + Vector((0.06, 0.02, -0.45))], [0.15, 0.20, 0.20, 0.11]
            if level == "mid": path, rad = [path[0]] + path[2:], [rad[0] * 1.2] + rad[2:]
            elif level == "far":
                if side < 0 or i in (1, 2): vee(one, [path[0], path[2], Vector((path[4].x, path[4].y, 0.0))], [0.20, 0.30, 0.26], side, "bone1" if side < 0 else "bone2")
                continue
            K.tube(one, path, rad, seg=seg, mat="bone1" if side < 0 else "bone2", caps=level != "far")
    im.merge(one, ROT("Z", 6))
    if level != "far":                                     # the end of the broken rib
        K.tube(im, [(-2.15, -2.45, 0.02), (-1.55, -2.72, 0.17), (-0.90, -2.82, 0.20), (-0.30, -2.66, 0.12)][0 if level == "near" else 1:], [0.13, 0.19, 0.18, 0.07][0 if level == "near" else 1:], seg=seg, mat="bone1")
    # the sand: soft slopes that meet the ground without an edge, over the feet of the last ribs and both ends of the backbone
    soft = dict(near=((1.0, 0.0), (0.70, 0.40), (0.36, 0.82)), mid=((1.0, 0.0), (0.58, 0.50)), far=((1.0, 0.0),))[level]
    if level != "far":
        heap(im, 1.75, 0.70, 2.80, 2.10, 1.05, "drift1", level, 8, seg=dict(near=12, mid=8)[level], rows=soft, top=(1.10, 0.0))
        heap(im, 1.70, -1.55, 2.05, 1.05, 0.50, "drift1", level, 14, seg=dict(near=10, mid=6)[level], rows=soft, top=(1.0, 0.0))
        heap(im, -3.90, -0.60, 1.55, 1.35, 0.74, "drift1", level, 9, seg=dict(near=10, mid=7)[level], rows=soft, top=(0.42, 0.0))
    return cut(im)



# ---------------------------------------------------------------------------------------------- shared parts
def rock(im, x, y, rx, ry, h, mat, level, seed, seg=None, z=-0.05, top=0.62, tilt=(0.0, 0.0), sheer=(0.0, 0.0)):
    """A worn stone: an uneven ring at the ground, one at its belly, a smaller one round its flat top. tilt: the top's slope to the east and north; sheer: how far the top stands off the foot."""
    rnd, n = random.Random(seed), seg or dict(near=7, mid=5, far=4)[level]
    a0, k = rnd.uniform(0, 6.28), [rnd.uniform(0.86, 1.13) for _ in range(n)]
    prev = None
    for q, t in dict(near=((0.94, 0.0), (1.0, 0.45), (top, 1.0)), mid=((1.0, 0.0), (top, 1.0)), far=((1.0, 0.0), (top, 1.0)))[level]:
        ring = []
        for i in range(n):
            a = a0 + 2 * math.pi * i / n
            u, v = rx * q * k[i] * math.cos(a), ry * q * k[i] * math.sin(a)
            ring.append((x + u + sheer[0] * t, y + v + sheer[1] * t, z + h * t + (tilt[0] * u + tilt[1] * v) * t))
        ring = im.add(ring)
        if prev: im.bridge(prev, ring, mat)
        prev = ring
    im.cap(prev, mat)


def block(im, M, sx, sy, sz, mat, bevel=0.0, taper=1.0, top=None, foot=False):
    """A squared stone or board that stands on M's origin; bevel: the cut of its upper edges; taper: its top's size to its foot's."""
    def ring(kx, ky, z): return im.add([M @ Vector((a * kx, b * ky, z)) for a, b in ((-0.5, -0.5), (0.5, -0.5), (0.5, 0.5), (-0.5, 0.5))])
    low, up = ring(sx, sy, 0), ring(sx * taper, sy * taper, sz - bevel)
    im.bridge(low, up, mat)
    if bevel: q = ring(sx * taper - 2 * bevel, sy * taper - 2 * bevel, sz); im.bridge(up, q, top or mat); up = q
    im.cap(up, top or mat)
    if foot: im.cap(list(reversed(low)), mat)


def beam(im, a, b, w, h, mat, up=(0, 0, 1)):
    """A squared timber from a to b, w wide and h high."""
    a, b = Vector(a), Vector(b)
    d = (b - a).normalized(); s = d.cross(Vector(up)).normalized(); u = s.cross(d)
    r = [im.add([p + s * i * w / 2 + u * j * h / 2 for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))]) for p in (a, b)]
    im.bridge(r[0], r[1], mat); im.cap(list(reversed(r[0])), mat); im.cap(r[1], mat)


def rag(im, at, level, mat, tilt=0.0, size=1.0, tails=None):
    """A strip of cloth knotted round a pole; its tails blow to the east."""
    K.lathe(im, [(0.0, -0.13 * size), (0.22 * size, -0.10 * size), (0.24 * size, 0.08 * size), (0.0, 0.13 * size)], seg=6 if level == "near" else 4, mat=mat, axis_matrix=Matrix.Translation(at) @ ROT("Y", tilt))
    tails = tails or (((0.10, 0.02, 0.10), (0.48, 0.17, 0.17), (0.86, 0.02, 0.17), (1.30, 0.12, 0.19)), ((0.10, -0.06, 0.09), (0.40, -0.10, 0.14), (0.66, -0.34, 0.15), (0.94, -0.42, 0.15)))
    for i, tail in enumerate(tails if level == "near" else tails[:1]):
        if level == "mid": tail = (tail[0], tail[1], tail[3])
        y = -0.10 - 0.12 * i
        up = im.add([at + Vector((u, y - 0.10 * u, z + q)) * size for u, z, q in tail])
        low = im.add([at + Vector((u - (0.20 if n == len(tail) - 1 else 0), y - 0.10 * u - 0.10, z - q)) * size for n, (u, z, q) in enumerate(tail)])
        im.bridge(low, up, mat, closed=False)


def spearhead(im, at, d, length, width, mat, level, neck=0.0):
    """A leaf-shaped head on a pole's end, four-sided and flattened."""
    q = Vector((0, 0, 1)).rotation_difference(d).to_matrix().to_4x4()
    M = Matrix.Translation(at) @ q @ Matrix.Diagonal((1.0, 0.55, 1.0, 1.0))
    if level == "far": K.lathe(im, [(width, 0.0), (0.0, length)], seg=3, mat=mat, axis_matrix=M)
    else: K.lathe(im, [(width * 0.45, -length * 0.12), (width, length * 0.30), (0.0, length)], seg=4, mat=mat, axis_matrix=M)


# ---------------------------------------------------------------------------------------------- a halberd
def halberd(level):
    """A halberd wedged upright between stones: its edge chipped, its pole mended with cord, a blue rag, the other army's colour."""
    im, s = IM("weapon-2-" + level), IM("s")
    H = 2.72                                               # the head's middle
    n = dict(near=6, mid=4, far=3)[level]
    K.tube(s, [(0.0, 0, -0.4), (0.05, 0, 1.2), (0.0, 0, H - 0.3)] if level == "near" else [(0, 0, -0.3), (0, 0, H - 0.3 if level == "mid" else H + 0.3)], 0.125 if level != "far" else 0.15, seg=n, mat="pole", caps=False)
    blade = dict(near=[(-0.10, -0.26), (-0.52, -0.28), (-0.92, -0.84), (-1.10, -0.62), (-1.19, -0.42), (-1.11, -0.33), (-1.23, -0.24), (-1.29, 0.06), (-1.24, 0.40), (-1.12, 0.70), (-0.90, 0.96), (-0.52, 0.34), (-0.10, 0.30)],
                 mid=[(-0.10, -0.28), (-0.46, -0.32), (-0.98, -0.82), (-1.24, 0.02), (-0.92, 0.92), (-0.48, 0.40), (-0.10, 0.34)], far=[(-0.10, -0.32), (-1.02, -0.86), (-1.24, 0.04), (-0.94, 0.94), (-0.10, 0.36)])[level]
    hook = [(0.10, 0.28), (0.10, -0.24), (0.46, -0.10), (1.00, -0.30), (0.62, 0.22)]
    if level == "near":
        K.slab(s, [(x, H + z) for x, z in blade], 0.22, 0.095, "steel1", face="steel2"); K.slab(s, [(x, H + z) for x, z in hook], 0.20, 0.07, "steel1", face="steel2")
    else:
        for shape in (blade, hook) if level == "mid" else (blade,):
            c = (sum(x for x, z in shape) / len(shape), H + sum(z for x, z in shape) / len(shape))
            f = s.add([(x, 0, H + z) for x, z in shape])
            if K.area(shape) < 0: f = f[::-1]
            s.fan(f, (c[0], -0.12, c[1]), "steel1"); s.fan(f[::-1], (c[0], 0.12, c[1]), "steel2")
    if level != "far": K.tube(s, [(0, 0, H - 0.46), (0, 0, H + 0.46)], 0.20, seg=n, mat="steel2")
    K.lathe(s, [(0.14, H + 0.40), (0.23, H + 0.68), (0.0, H + 1.62)] if level != "far" else [(0.21, H + 0.2), (0.0, H + 1.6)], seg=4 if level != "far" else 3, mat="steel1")
    if level == "near":
        for z in (1.02, 1.20, 1.38): K.lathe(s, [(0.13, z - 0.10), (0.19, z), (0.13, z + 0.10)], seg=6, mat="cord", axis_matrix=MOVE(0.045, 0, 0) @ ROT("Y", 4))
    elif level == "mid": K.tube(s, [(0, 0, 0.95), (0, 0, 1.45)], 0.18, seg=4, mat="cord", caps=False)
    M = ROT("Y", -9) @ ROT("X", -6) @ ROT("Z", -16)
    im.merge(s, M)
    if level != "far": rag(im, M @ Vector((0, 0, H - 0.72)), level, "rag2", -9)
    for i, (x, y, rx, ry, h) in enumerate(((-0.42, -0.30, 0.44, 0.34, 0.46), (0.40, -0.20, 0.36, 0.32, 0.36), (0.10, 0.38, 0.46, 0.30, 0.42))):
        if level == "near" or i < (2 if level == "mid" else 1): rock(im, x, y, rx, ry, h, "slab2" if i else "slab1", level, 31 + i, seg=6 if level == "near" else 5 if level == "mid" else 4, tilt=(0.15, -0.25))
    tuft(im, 0.72, -0.44, 0.60, level, 34, count=3 if level != "far" else 2)
    if level == "near": tuft(im, -0.86, 0.12, 0.66, level, 35, count=4)
    return cut(im)


# ---------------------------------------------------------------------------------------------- spears set together, a shield before them
def stack(level):
    """Three spears leaned together and bound, a painted shield against them: set down for one night and never taken up again. One spear has lost its head, an arrow stands in the shield. The heads stand at unlike heights: two alike above the shield looked like a hare's ears."""
    im, n = IM("weapon-3-" + level), dict(near=6, mid=4, far=3)[level]
    knot = Vector((0.10, 0.10, 2.20))
    for i, (foot, off, over) in enumerate((((-1.10, 0.05, -0.1), (0.12, 0.00, -0.30), 0.72), ((0.10, 0.92, -0.1), (-0.12, 0.16, 0), 1.45), ((1.12, -0.25, -0.1), (-0.05, -0.12, 0), 0.42))):
        foot, at = Vector(foot), knot + Vector(off)
        d = (at - foot).normalized(); end = at + d * over
        K.tube(im, [foot, end], 0.115 if level != "far" else 0.15, seg=n, mat="pole", caps=i == 2 and level != "far")
        if i < 2: spearhead(im, end, d, 0.92, 0.24, "steel1", level)
        elif level == "near": im.fan(im.add([end + Vector(q) for q in ((-0.10, -0.06, -0.03), (0.09, -0.07, 0.02), (0.0, 0.11, 0.0))]), end + d * 0.34 + Vector((0.05, 0, 0)), "board1")
    if level != "far": K.lathe(im, [(0.20, -0.20), (0.30, -0.06), (0.30, 0.08), (0.20, 0.20)], seg=n, mat="cord", axis_matrix=Matrix.Translation(knot))
    s = IM("shield")
    out = [(-0.86, 0.92), (-0.90, 0.10), (-0.60, -0.62), (0.0, -1.18), (0.60, -0.62), (0.90, 0.10), (0.86, 0.92), (0.0, 1.04)]
    if level == "near":
        K.slab(s, out, 0.20, 0.10, "iron2", face="field")
        for q in ([(-0.76, 0.34), (0.32, -0.76), (0.51, -0.57), (0.66, -0.24), (-0.40, 0.84), (-0.76, 0.81)],): s.cap(s.add([(x, -0.112, z) for x, z in q]), "rag3")
    else:
        f = s.add([(x, 0, z) for x, z in out]); s.cap(f, "field"); s.cap(s.add([(x, 0.02, z) for x, z in out])[::-1], "pole")
        if level == "mid": s.cap(s.add([(-0.80, -0.05, 0.30), (0.40, -0.05, -0.80), (0.72, -0.05, -0.30), (-0.40, -0.05, 0.92)]), "rag3")
    M = MOVE(-0.42, -0.72, 1.00) @ ROT("X", -23) @ ROT("Y", -7) @ ROT("Z", -12)
    im.merge(s, M)
    if level == "near":
        a, d = M @ Vector((0.34, -0.10, 0.40)), Vector((-0.30, -0.80, 0.42)).normalized()
        K.tube(im, [a, a + d * 1.0], 0.05, seg=4, mat="pole", caps=False)
        side = d.cross(Vector((0, 0, 1))).normalized(); high = side.cross(d)
        for t in (90, 210, 330):
            u = side * math.cos(math.radians(t)) + high * math.sin(math.radians(t))
            im.face(im.add([a + d * 0.66, a + d * 1.06, a + d * 1.14 + u * 0.18, a + d * 0.78 + u * 0.18]), "rag3")
    tuft(im, -1.46, -0.36, 0.68, level, 41, count=None if level != "far" else 2)
    if level != "far": tuft(im, 1.16, -0.44, 0.60, level, 42, count=3)
    if level == "near": tuft(im, 0.42, 1.02, 0.55, level, 43, count=3)
    return cut(im)


# ---------------------------------------------------------------------------------------------- loose bones
def bone(im, a, b, r, level, mat, ends=(1.0, 1.0)):
    """A long bone: a waisted shaft with two knobs at each end."""
    a, b = Vector(a), Vector(b)
    d = (b - a).normalized(); s = d.cross(Vector((0, 0, 1))).normalized(); L = (b - a).length
    if level == "far": K.tube(im, [a, a.lerp(b, 0.5), b], [r * 2.0, r * 1.1, r * 2.0], seg=3, mat=mat, caps=False); return
    if level == "mid": K.tube(im, [a, a + d * L * 0.20, b - d * L * 0.20, b], [r * 2.1 * ends[0], r * 1.1, r * 1.1, r * 2.1 * ends[1]], seg=5, mat=mat); return
    K.tube(im, [a, a + d * L * 0.16, a.lerp(b, 0.5), b - d * L * 0.16, b], [r * 1.7 * ends[0], r * 1.08, r * 0.98, r * 1.08, r * 1.7 * ends[1]], seg=7, mat=mat, caps=False)
    for p, e, o in ((a, ends[0], -1), (b, ends[1], 1)):
        for side in (-1, 1):
            c = p + s * side * r * 1.05 * e + d * o * r * 0.35
            K.lathe(im, [(0.0, -1.0), (0.80, -0.55), (1.0, 0.10), (0.72, 0.68), (0.0, 1.0)], seg=7, mat=mat, axis_matrix=Matrix.Translation(c) @ Vector((0, 0, 1)).rotation_difference(d * o).to_matrix().to_4x4() @ Matrix.Scale(r * 1.38 * e, 4))


def bones_long(level):
    """Loose bones as the wind has uncovered them: one end of a long bone rests on another, a rib and a knuckle lie by, the earth still holds one end."""
    im = IM("bones-1-" + level)
    bone(im, (-1.16, 0.02, 0.10), (0.86, 0.62, 0.20), 0.165, level, "bone1", (1.05, 1.0))
    if level == "far": bone(im, (0.98, -0.80, 0.12), (-0.92, -0.26, 0.12), 0.145, level, "bone1", (1.05, 1.0))       # an open angle: resting on the middle it was a slanted cross
    else: bone(im, (0.98, -0.72, 0.15), (-0.10, 0.12, 0.44), 0.145, level, "bone1", (1.05, 1.0))
    rib = [(-1.10, 0.62, 0.02), (-0.82, 0.94, 0.22), (-0.36, 1.14, 0.34), (0.10, 1.16, 0.28), (0.44, 1.04, 0.10)]
    if level != "far": K.tube(im, rib if level == "near" else rib[::2], [0.10, 0.14, 0.155, 0.14, 0.09] if level == "near" else [0.12, 0.17, 0.11], seg=6 if level == "near" else 4, mat="bone2", reference=(0, 0, 1))
    if level == "near": rock(im, -0.30, -0.70, 0.19, 0.16, 0.24, "bone2", level, 55, seg=6, tilt=(0.3, -0.2))
    if level != "far": heap(im, -1.20, 0.02, 0.62, 0.50, 0.24, "drift1", level, 51, seg=8 if level == "near" else 6, rows=((1.0, 0.0), (0.62, 0.55)) if level == "near" else ((1.0, 0.0),))
    return cut(im)


def bones_flank(level):
    """A beast's flank: a stretch of backbone on the ground, the ribs of one side still bent up and over from it, one of them broken short, a long bone before them."""
    im = IM("bones-2-" + level)
    back = lambda t: Vector((-1.45 + 2.9 * t, 0.78 - 0.26 * (2 * t - 1) ** 2, 0.18 + 0.10 * math.sin(math.pi * t)))
    m = dict(near=6, mid=3, far=2)[level]
    if level == "near":
        pts, rad = [], []
        for i in range(m + 1):
            if i: pts.append(back((i - 0.5) / m)); rad.append(0.12)
            pts.append(back(i / m)); rad.append(0.21 - 0.06 * i / m)
        K.tube(im, pts, rad, seg=7, mat="bone1")
    else: K.tube(im, [back(i / m) for i in range(m + 1)], [0.22 - 0.06 * i / m for i in range(m + 1)], seg=dict(mid=5, far=3)[level], mat="bone1", caps=level == "mid")
    n = dict(near=4, mid=4, far=3)[level]
    for i in range(n):
        t = (i + 0.45) / n
        p, h, r = back(t), 0.62 + 0.36 * math.sin(math.pi * (0.15 + 0.75 * t)), 0.50 + 0.14 * math.sin(math.pi * t)
        end = 100 if i == dict(near=2, mid=2, far=9)[level] else 172
        turn = [math.radians(end * k / dict(near=5, mid=3, far=2)[level]) for k in range(dict(near=5, mid=3, far=2)[level] + 1)]
        path = [Vector((p.x + 0.16 * a, p.y - r + r * math.cos(a), 0.14 + h * math.sin(a))) for a in turn]
        k = len(path) - 1
        rad = [0.10 + 0.075 * math.sin(math.pi * (0.15 + 0.70 * j / k)) for j in range(k + 1)]
        if level == "far": vee(im, path, [0.14, 0.18, 0.13], -1, "bone1"); continue
        K.tube(im, path, rad if level == "near" else [q * 1.1 for q in rad], seg=6 if level == "near" else 4, mat="bone1", reference=(1, 0, 0))
    bone(im, (-1.22, -0.86, 0.13), (0.24, -1.18, 0.15), 0.135, level, "bone1")
    if level != "far": heap(im, 1.26, 0.46, 0.66, 0.50, 0.28, "drift1", level, 52, seg=8 if level == "near" else 6, rows=((1.0, 0.0), (0.62, 0.55)) if level == "near" else ((1.0, 0.0),))
    return cut(im)


# ---------------------------------------------------------------------------------------------- a broken grave
def grave_broken(level):
    """A gabled headstone broken across: the stump still stands, someone has stood the upper half against it. A young shoot has come up in the break."""
    im, s, f = IM("grave-2-" + level), IM("stump"), IM("half")
    w, d = 0.70, 0.23
    def plate(m, out, inner):
        fo, bo = m.add([(x, -d + inner, z) for x, z in out]), m.add([(x, d, z) for x, z in out])
        if inner: fi = m.add([(x, -d, z) for x, z in K.inset(out, inner)]); m.bridge(fo, fi, "slab1"); m.cap(fi, "slab1")
        else: m.cap(fo, "slab1")
        m.bridge(bo, fo, "slab2"); m.cap(bo[::-1], "slab2")
    b = 0.08 if level == "near" else 0.0
    plate(s, dict(near=[(-w, -0.3), (w, -0.3), (w, 0.62), (0.28, 0.88), (-0.02, 0.72), (-0.34, 1.12), (-w, 1.02)], mid=[(-w, -0.3), (w, -0.3), (w, 0.66), (-0.34, 1.14), (-w, 1.06)], far=[(-w, -0.2), (w, -0.2), (w, 0.66), (-w, 1.12)])[level], b)
    plate(f, dict(near=[(-w, 0.10), (-0.40, -0.02), (-0.06, 0.16), (0.34, -0.06), (w, 0.04), (w, 1.10), (0.0, 1.66), (-w, 1.10)], mid=[(-w, 0.08), (0.34, -0.06), (w, 0.04), (w, 1.10), (0.0, 1.66), (-w, 1.10)], far=[(-w, 0), (w, 0), (w, 1.10), (0.0, 1.66), (-w, 1.10)])[level], b)
    S, F = MOVE(-0.40, 0.66, 0) @ ROT("Y", -5) @ ROT("X", -3) @ ROT("Z", -14), MOVE(0.42, 0.00, 0.03) @ ROT("Y", 6) @ ROT("X", -21) @ ROT("Z", -15)
    im.merge(s, S); im.merge(f, F)
    heap(im, 0.20, -0.62, 1.16, 0.88, 0.46, "earth1", level, 61, seg=dict(near=11, mid=7, far=6)[level], top=(0.10, 0.22))
    if level != "far":                                     # moss: over the stump's west shoulder and at the half's foot
        rim_, hang = [(-w - 0.03, 0.56), (-w, 1.05), (-0.54, 1.12), (-0.34, 1.15)], [(-w - 0.03, 0.42), (-0.62, 0.48), (-0.48, 0.76), (-0.34, 0.98)]
        a, b2, g = [im.add([S @ Vector((x, y, z)) for x, z in q]) for q, y in ((rim_, -d - 0.05), (rim_, d * 0.6), (hang, -d - 0.02))]
        im.bridge(g, a, "gravemoss", closed=False); im.bridge(a, b2, "gravemoss", closed=False)
        q = im.add([F @ Vector((x, -d - 0.02, z)) for x, z in ((0.10, 0.0), (w + 0.03, 0.02), (w + 0.03, 0.66), (0.56, 0.52), (0.42, 0.30))]); im.fan(q, F @ Vector((0.52, -d - 0.10, 0.26)), "gravemoss")
        tuft(im, -1.24, 0.32, 0.70, level, 62); tuft(im, 1.36, 0.04, 0.62, level, 63, count=4 if level == "near" else 3)
    else: tuft(im, -1.2, 0.25, 0.75, level, 62)
    if level == "near": tuft(im, -0.92, -0.92, 0.50, level, 64, count=4); tuft(im, 0.86, -1.22, 0.42, level, 65, count=3)
    if level != "far":                                     # the shoot: a stalk and its leaves
        root = S @ Vector((-0.06, 0.0, 0.74))
        if level == "near": K.tube(im, [root, root + Vector((-0.05, -0.02, 0.50)), root + Vector((0.04, -0.06, 0.92))], [0.06, 0.05, 0.03], seg=4, mat="blade1", caps=False)
        for z, a, q in ((0.42, 195, 0.52), (0.54, 15, 0.50), (0.78, 150, 0.46), (0.90, 40, 0.42)) if level == "near" else ((0.45, 200, 0.62), (0.45, 20, 0.62)):
            a = math.radians(a); o = Vector((math.cos(a), math.sin(a) * 0.8, 0.42)); p = root + Vector((0.0, -0.04, z)); v = o.cross(Vector((0, 0, 1))).normalized()
            l = im.add([p, p + o * q * 0.55 + v * q * 0.36, p + o * q * 1.15, p + o * q * 0.55 - v * q * 0.36]); im.face(l, "leafy")
    return cut(im)


# ---------------------------------------------------------------------------------------------- a banner
def banner(level):
    """A regiment's banner, torn to two tails and still flying: someone has come back and heaped stones round its pole."""
    im, s = IM("banner-1-" + level), IM("s")
    H, n = 4.55, dict(near=6, mid=4, far=3)[level]
    K.tube(s, [(0, 0, -0.2), (0, 0, H)], 0.13 if level != "far" else 0.16, seg=n, mat="pole", caps=False)
    if level != "far": K.lathe(s, [(0.13, H - 0.10), (0.24, H + 0.02), (0.20, H + 0.16), (0.0, H + 0.62)], seg=6 if level == "near" else 4, mat="guard")
    # the cloth: columns from the pole outward (how far out, its top, its bottom, its billow to the south)
    rows = dict(near=((0.08, H - 0.22, H - 2.10, 0.00), (0.62, H - 0.16, H - 2.04, -0.26), (1.20, H - 0.36, H - 2.20, 0.10), (1.75, H - 0.44, H - 2.22, -0.16)),
                mid=((0.08, H - 0.22, H - 2.10, 0.00), (0.80, H - 0.18, H - 2.06, -0.24), (1.70, H - 0.44, H - 2.22, 0.06)), far=((0.08, H - 0.2, H - 2.1, 0), (1.6, H - 0.4, H - 2.2, -0.1)))[level]
    cols = []
    for u, t, b_, y in rows:
        z = [t, t - (t - b_) * 0.42, b_] if level != "far" else [t, b_]
        cols.append(s.add([(u, y - 0.05 * k, q) for k, q in enumerate(z)]))
    for a, b_ in zip(cols, cols[1:]): s.bridge(a, b_, "flag1", closed=False)
    last = cols[-1]
    if level == "far": s.face(s.add([s.v[last[0]], (2.7, 0.1, H - 0.7), (1.7, -0.05, H - 1.25)]), "flag1"); s.face(s.add([s.v[last[1]], (1.7, -0.05, H - 1.25), (2.3, 0.1, H - 2.25)]), "flag1")
    else:                                                  # the two tails: the upper long, the lower torn short
        t0, t1, t2 = [s.v[i].copy() for i in last]
        a = s.add([(2.30, 0.02, H - 0.34), (2.18, 0.0, H - 0.92)]); s.face((last[0], a[0], a[1], last[1]), "flag1")
        tip = s.add([(3.02, -0.18, H - 0.66)])[0]; s.face((a[0], tip, a[1]), "flag1")
        if level == "near":
            q = s.add([(2.02, 0.0, H - 1.62), (2.36, -0.06, H - 2.18), (2.02, 0.02, H - 2.06), (1.92, -0.06, H - 2.42)]); s.face((last[1], q[0], q[1]), "flag1"); s.face((last[1], q[1], q[2], last[2]), "flag1"); s.face((last[2], q[2], q[3]), "flag1")
        else: q = s.add([(2.30, 0.0, H - 2.16)]); s.face((last[1], q[0], last[2]), "flag1")
    M = ROT("Y", 7) @ ROT("X", -4) @ ROT("Z", -14)
    im.merge(s, M)
    for i, (x, y, rx, ry, h) in enumerate(((-0.50, -0.26, 0.46, 0.38, 0.52), (0.36, -0.46, 0.50, 0.40, 0.44), (0.56, 0.24, 0.40, 0.36, 0.50), (-0.18, 0.46, 0.50, 0.36, 0.56), (-0.02, -0.12, 0.36, 0.30, 0.82))):
        if level == "near" or i in ((0, 1, 4) if level == "mid" else (0,)): rock(im, x, y, rx, ry, h, "slab1" if i in (0, 4) else "slab2", level, 71 + i, seg=6 if level == "near" else 5 if level == "mid" else 4, tilt=(0.2, -0.25))
    tuft(im, -0.98, -0.10, 0.70, level, 76)
    if level != "far": tuft(im, 1.02, -0.30, 0.58, level, 77, count=3)
    return cut(im)


# ---------------------------------------------------------------------------------------------- a long mound
def mound(level):
    """An old barrow, opened once more for the many dead of one day: steep, ringed with kerb stones, its door closed with a great slab between two posts; turf has grown over its back, a broken spear with a strip of cloth stands on top."""
    im = IM("mound-1-" + level)
    rnd, n = random.Random(83), dict(near=16, mid=10, far=6)[level]
    k, H, prev = [rnd.uniform(0.95, 1.05) for _ in range(n)], 1.72, None
    rows = dict(near=((1.0, 1.0, 0.0, "barrow"), (0.95, 0.92, 0.24, "barrow"), (0.76, 0.62, 0.74, "turf"), (0.44, 0.26, 0.97, "turf")), mid=((1.0, 1.0, 0.0, "barrow"), (0.94, 0.90, 0.26, "barrow"), (0.62, 0.42, 0.90, "turf")), far=((1.0, 1.0, 0.0, "turf"), (0.72, 0.54, 0.86, "turf")))[level]
    for j, (qx, qy, t, mat) in enumerate(rows):
        lap = lambda i: (0.0, 0.16, 0.02, -0.07, 0.10, 0.26, 0.05, -0.06, 0.12, 0.0, 0.20, 0.04, -0.05, 0.02, -0.08, 0.05)[i] if level == "near" and j == 1 else 0.0          # the turf's ragged hem
        ring = im.add([(2.75 * qx * k[i] * math.cos(2 * math.pi * i / n), 1.55 * qy * k[i] * math.sin(2 * math.pi * i / n) + 0.20 + 0.10 * t, H * (t + lap(i)) - 0.04) for i in range(n)])
        if prev: im.bridge(prev, ring, mat)
        prev = ring
    im.fan(prev, (-0.1, 0.32, H), "turf")
    # the kerb: low stones that touch, all round but for the door; the ones behind only near
    kerb = ((-62, 0.62, 0.40, 0.62), (-42, 0.36, 0.30, 0.34), (-22, 0.56, 0.42, 0.72), (2, 0.40, 0.52, 0.40), (24, 0.34, 0.34, 0.24), (52, 0.62, 0.34, 0.44), (96, 0.44, 0.30, 0.30), (128, 0.70, 0.36, 0.58), (158, 0.38, 0.36, 0.26),
            (180, 0.44, 0.58, 0.80), (203, 0.40, 0.34, 0.36), (221, 0.60, 0.42, 0.66), (242, 0.34, 0.28, 0.28))
    for i, (a, rx, ry, h) in enumerate(kerb):
        if level == "mid" and i in (1, 4, 6, 8, 10, 12) or level == "far" and i not in (2, 9, 11): continue
        a = math.radians(a)
        rock(im, 2.90 * math.cos(a), 1.70 * math.sin(a) + 0.20, rx, ry, h, "slab1" if i % 3 else "slab2", level, 300 + i, seg=6 if level == "near" else 5 if level == "mid" else 3, tilt=(0.25 * math.cos(3.0 * i), -0.3))
    # the door: two posts, a lintel, the slab that closes it
    D = MOVE(0.0, -1.42, 0.0) @ ROT("Z", -10)
    if level == "far": block(im, D @ MOVE(0, 0.1, 0) @ ROT("X", -12), 1.5, 0.5, 1.35, "slab1", taper=0.9)
    else:
        b = 0.07 if level == "near" else 0.0
        for x, turn, h in ((-0.68, 4, 1.14), (0.70, -5, 1.06)): block(im, D @ MOVE(x, 0.10, -0.05) @ ROT("Y", turn) @ ROT("X", -6), 0.40, 0.46, h, "slab2", bevel=b, taper=0.88)
        block(im, D @ MOVE(0.02, 0.14, 1.06) @ ROT("Y", 3) @ ROT("X", -4), 2.02, 0.62, 0.36, "slab1", bevel=b, taper=0.95)
        block(im, D @ MOVE(0.04, -0.12, -0.05) @ ROT("Y", -4) @ ROT("X", -14), 0.98, 0.24, 1.04, "slab1", bevel=b, taper=0.86)
        a, d = Vector((-1.05, 0.34, H * 0.86)), Vector((-0.16, -0.04, 1.0)).normalized()
        K.tube(im, [a, a + d * 1.75], 0.11, seg=dict(near=6, mid=4)[level], mat="pole", caps=False)
        spearhead(im, a + d * 1.75, d, 0.80, 0.22, "steel1", level); rag(im, a + d * 1.32, level, "rag3", -9, 0.9)
        for i, (x, y, z, q) in enumerate(((0.80, 0.10, 1.52, 0.60), (-1.62, -0.42, 1.00, 0.52), (1.50, -0.52, 1.10, 0.56), (1.10, -1.72, 0.0, 0.62), (-1.10, -1.78, 0.0, 0.58))):
            if level == "near" or i in (0, 3):
                g = IM("tuft"); tuft(g, 0, 0, q, level, 91 + i, count=4 if level == "near" else 3, mats=("dry1", "dry2")); im.merge(g, MOVE(x, y, z))
    return cut(im)


# ---------------------------------------------------------------------------------------------- a broken cart
def cartwheel(im, M, r, level, whole=True):
    """A spoked wheel about M's Z axis; near: a squared rim, six spokes and the hub; far: a flat ring of three-sided segments."""
    n, w, t = dict(near=12, mid=8, far=6)[level], 0.17, 0.10
    def ring(q, z): return im.add([M @ Vector((q * math.cos(2 * math.pi * k / n), q * math.sin(2 * math.pi * k / n), z)) for k in range(n)])
    if level == "far": im.bridge(ring(r, 0), ring(r - 0.30, 0), "rim"); return
    a, b, c, d = ring(r, -t), ring(r, t), ring(r - w, t), ring(r - w, -t)
    im.bridge(a, b, "rim"); im.bridge(b, c, "rim"); im.bridge(d, a, "rim")
    if level == "near": im.bridge(c, d, "rim")
    for k in range(6 if level == "near" else 3):
        p = 2 * math.pi * (k + 0.3) / (6 if level == "near" else 3) / (1 if level == "near" else 2)
        if level == "near":
            if not whole and k == 1: continue
            K.tube(im, [M @ Vector((0.10 * math.cos(p), 0.10 * math.sin(p), 0)), M @ Vector(((r - w) * math.cos(p), (r - w) * math.sin(p), 0))], 0.065, seg=4, mat="board1", caps=False)
        else:
            u = Vector((math.cos(p), math.sin(p), 0)); v = Vector((-u.y, u.x, 0)) * 0.08
            im.face(im.add([M @ (u * -(r - w) - v), M @ (u * (r - w) - v), M @ (u * (r - w) + v), M @ (u * -(r - w) + v)]), "board1")
    if level == "near": K.lathe(im, [(0.0, -0.20), (0.19, -0.17), (0.19, 0.17), (0.0, 0.20)], seg=6, mat="iron2", axis_matrix=M)


def cart(level):
    """A carter's two-wheeled cart that got no further: one wheel has come off and lies before it, the load side has gone down, the shafts stand up in the air, one snapped; a barrel has rolled out."""
    im, s = IM("cart-1-" + level), IM("s")
    L, W, z0, h = 3.3, 1.75, 0.0, 0.66
    M = ROT("Z", 6) @ ROT("X", 17) @ ROT("Y", -15)
    if level == "far":                                     # an open box, a shaft, the two wheels
        q = s.add([(a * L / 2, b * W / 2, z) for z in (0.0, h) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
        s.face(q[:4], "board1"); s.bridge(q[:4], q[4:], mats=["board1", "board2", "board2", "board1"])
        K.tube(s, [(1.4, 0.52, -0.1), (L / 2 + 2.3, 0.4, 0.16)], 0.15, seg=3, mat="rim", caps=False)
        cartwheel(s, MOVE(-0.2, W / 2 + 0.2, -0.24) @ ROT("X", 90), 0.88, level); s.moved(M)
        im.merge(s, MOVE(0, 0.62, -0.03 - min(p.z for p in s.v))); cartwheel(im, MOVE(0.98, -1.38, 0.18) @ ROT("X", 9) @ ROT("Y", 7), 0.88, level)
        return cut(im)
    planks = 4 if level == "near" else 1
    for i in range(planks):
        w = W / planks; y = -W / 2 + w * (i + 0.5)
        beam(s, (-L / 2 + (0.12 if i == 2 else 0), y, 0), (L / 2 - (0.14 if i == 1 else 0), y, 0), w * (0.97 if planks > 1 else 1), 0.12, "board1" if i % 2 == 0 else "board2")
    if level == "near":
        for z in (0.24, 0.55): beam(s, (-L / 2, W / 2, z), (L / 2, W / 2, z), 0.10, 0.27, "board2" if z < 0.3 else "board1")
        beam(s, (-L / 2, -W / 2, 0.24), (L / 2, -W / 2, 0.24), 0.10, 0.27, "board1"); beam(s, (0.10, -W / 2, 0.55), (L / 2, -W / 2, 0.55), 0.10, 0.27, "board2")
        for z in (0.24, 0.55): beam(s, (-L / 2, -W / 2, z), (-L / 2, W / 2, z), 0.10, 0.27, "board1" if z < 0.3 else "board2")
        beam(s, (L / 2, -W / 2, 0.24), (L / 2, W / 2, 0.24), 0.10, 0.27, "board2")
        for x in (-L / 2, 0.05, L / 2):
            for y in (-W / 2 - 0.08, W / 2 + 0.08): beam(s, (x, y, -0.10), (x, y, 0.82), 0.15, 0.15, "rim", up=(1, 0, 0))
    else:
        beam(s, (-L / 2, W / 2, 0.36), (L / 2, W / 2, 0.36), 0.12, 0.62, "board2"); beam(s, (-L / 2, -W / 2, 0.26), (L / 2, -W / 2, 0.26), 0.12, 0.42, "board1")
        beam(s, (-L / 2, -W / 2, 0.30), (-L / 2, W / 2, 0.30), 0.12, 0.50, "board2"); beam(s, (L / 2, -W / 2, 0.2), (L / 2, W / 2, 0.2), 0.12, 0.3, "board2")
    # the shafts, from under the bed forward: the north one whole, the south one snapped
    n = 5 if level == "near" else 3
    K.tube(s, [(0.4, 0.52, -0.12), (L / 2 + 0.6, 0.52, -0.04), (L / 2 + 2.35, 0.40, 0.16)], 0.11, seg=n, mat="rim", caps=level == "near")
    K.tube(s, [(0.4, -0.52, -0.12), (L / 2 + 0.85, -0.52, 0.0)], 0.11, seg=n, mat="rim", caps=False); s.fan(s.add([(L / 2 + 0.85, -0.52 + 0.10 * math.cos(a), 0.10 * math.sin(a)) for a in (0.3, 2.4, 4.5)]), (L / 2 + 1.22, -0.46, 0.10), "board1")
    if level == "near": K.tube(s, [(-0.2, -W / 2 - 0.42, -0.24), (-0.2, W / 2 + 0.42, -0.24)], 0.10, seg=5, mat="iron2")
    cartwheel(s, MOVE(-0.2, W / 2 + 0.28, -0.24) @ ROT("X", 90), 0.88, level)
    s.moved(M); im.merge(s, MOVE(0.0, 0.62, -0.03 - min(p.z for p in s.v)))      # it rests on what hangs lowest
    cartwheel(im, MOVE(0.98, -1.38, 0.20) @ ROT("X", 9) @ ROT("Y", 7), 0.88, level, False)
    B = MOVE(-1.35, -1.42, 0.40) @ ROT("Z", 28) @ ROT("Y", 90)          # the barrel, rolled out
    K.lathe(im, [(0.0, -0.50), (0.32, -0.50), (0.42, 0.0), (0.32, 0.50), (0.0, 0.50)] if level == "mid" else [(0.0, -0.46), (0.28, -0.46), (0.32, -0.54), (0.40, -0.24), (0.42, 0.0), (0.40, 0.24), (0.32, 0.54), (0.28, 0.46), (0.0, 0.46)], seg=9 if level == "near" else 6, axis_matrix=B,
            mats=["board2", "board1", "board1", "board2"] if level == "mid" else ["board2", "rim", "iron2", "board1", "board1", "iron2", "rim", "board2"])
    tuft(im, -2.05, 0.10, 0.60, level, 101, count=3); tuft(im, 1.95, 0.05, 0.62, level, 102, count=4 if level == "near" else 3)
    return cut(im)


# ---------------------------------------------------------------------------------------------- a ring of seven stones
def patch(im, N, x, w_, y0, z, drop, back, mat):
    """Moss that has crept over a stone's upper edge: ragged on top and where it hangs down the front, a little thicker at the edge."""
    u = (0.0, 0.16, 0.34, 0.52, 0.72, 0.88, 1.0)
    top_ = im.add([N @ Vector((x + w_ * q, y0 + back * b, z + 0.02)) for q, b in zip(u, (0.45, 0.62, 0.74, 0.70, 0.98, 0.84, 0.30))])
    edge = im.add([N @ Vector((x + w_ * q, y0 - 0.05, z + 0.03)) for q in u])
    low = im.add([N @ Vector((x + w_ * q, y0 - 0.02, z - drop * b)) for q, b in zip(u, (0.34, 0.60, 0.66, 0.36, 0.86, 1.0, 0.20))])
    im.bridge(low, edge, mat, closed=False); im.bridge(edge, top_, mat, closed=False)


def standing(im, M, w, d, h, mat, level, seed):
    """A standing stone: a slab of uneven outline, broadest below its middle, its top aslant."""
    rnd, n = random.Random(seed), dict(near=6, mid=5, far=3)[level]
    a0 = 0.4 if n == 6 else 0.7
    k = [rnd.uniform(0.86, 1.12) for _ in range(n)]
    slope = rnd.uniform(0.10, 0.22) * (1 if seed % 2 else -1)
    prev = None
    for q, t in dict(near=((0.94, -0.12), (1.0, 0.34), (0.90, 0.76), (0.62, 1.0)), mid=((1.0, -0.1), (0.94, 0.60), (0.66, 1.0)), far=((1.15, 0.0), (0.80, 1.0)))[level]:
        ring = []
        for i in range(n):
            a = a0 + 2 * math.pi * i / n
            x, y = w * q * k[i] * math.cos(a), d * q * k[i] * math.sin(a)
            ring.append(M @ Vector((x, y, h * t + (slope * x / w * h if t > 0.7 else 0) * 0.8)))
        ring = im.add(ring)
        if prev: im.bridge(prev, ring, mat)
        prev = ring
    im.cap(prev, mat)


def stones(level):
    """Seven stones in a ring, older than any road: two at the back still carry their lintel, one has fallen outward, moss on the west sides."""
    im = IM("stones-1-" + level)
    at = ((62, 2.20, 0.52, 0.42), (118, 2.20, 0.56, 0.44), (166, 1.95, 0.62, 0.40), (214, 1.30, 0.64, 0.42), (262, 1.70, 0.52, 0.40), (316, 0, 0, 0), (12, 1.50, 0.66, 0.42))
    for i, (a, h, w, d) in enumerate(at):
        x, y = 3.0 * math.cos(math.radians(a)), 2.55 * math.sin(math.radians(a))
        if not h:                                          # the fallen one
            if level == "far": q = IM("fallen"); rock(q, 0, 0, 0.50, 1.10, 0.6, "ring2", level, 121, seg=3, z=0.0); im.merge(q, MOVE(x + 0.65, y + 0.35, 0) @ ROT("Z", -68))
            else: standing(im, MOVE(x - 0.15, y + 0.05, 0.26) @ ROT("Z", -68) @ ROT("X", 82), 0.50, 0.36, 1.75, "ring2", level, 118)
            continue
        turn = a - 90 if i > 1 else 0
        standing(im, MOVE(x, y, 0) @ ROT("Z", (turn if abs(math.cos(math.radians(turn))) > 0.5 else turn * 0.6) - 12) @ (ROT("X", (0, 0, -4, 6, -5, 0, 4)[i]) @ ROT("Y", (0, 0, 5, -8, 3, 0, 7)[i]) if level != "far" else MOVE(0, 0, 0)), w, d, h, "ring1" if i % 2 == 0 else "ring2", level, 111 + i)
    x0, x1, y = 3.0 * math.cos(math.radians(118)), 3.0 * math.cos(math.radians(62)), 2.55 * math.sin(math.radians(62))
    lint = IM("lintel")
    M = MOVE((x0 + x1) / 2 - 0.1, y, 2.13) @ ROT("Y", 3) @ ROT("Z", -6)
    if level == "far": block(im, MOVE((x0 + x1) / 2 - 0.1, y, 2.2) @ ROT("Z", -6), 3.9, 0.95, 0.55, "ring1")
    else: block(im, M, 3.9, 0.98, 0.58, "ring1", bevel=0.10)
    if level != "far":
        patch(im, M, -1.90, 1.55, -0.46, 0.58, 0.50, 0.80, "ringmoss")
        for i, (x, y_, q) in enumerate(((-3.0, 0.30, 0.55), (-2.55, -1.90, 0.62), (0.35, -2.72, 0.52), (2.45, 1.0, 0.60), (1.10, -2.10, 0.50))):
            if level == "near" or i < 3: tuft(im, x + 0.45, y_ - 0.1, q, level, 132 + i, mats=("wild1", "wild2"), count=4 if level == "near" else 3)
    return cut(im) if level != "far" else im


# ---------------------------------------------------------------------------------------------- the ancient people's stones
def plinth(im, M, sx, sy, sz, mat, level, chip=None, top=None):
    """A squared foot with cut upper edges; chip: the corner (0 south-west, 1 south-east, 2 north-east, 3 north-west) that is broken away."""
    c = [(-0.5, -0.5), (0.5, -0.5), (0.5, 0.5), (-0.5, 0.5)]
    def ring(inset_, z, bite=0.0):
        out = []
        for i, (a, b) in enumerate(c):
            x, y = a * (sx - 2 * inset_), b * (sy - 2 * inset_)
            if i == chip and level == "near":
                p, q = c[i - 1], c[(i + 1) % 4]
                out += [M @ Vector((x + (p[0] - a) * bite, y + (p[1] - b) * bite, z)), M @ Vector((x + (p[0] - a + q[0] - a) * bite * 0.55, y + (p[1] - b + q[1] - b) * bite * 0.55, z)), M @ Vector((x + (q[0] - a) * bite, y + (q[1] - b) * bite, z))]
            else: out.append(M @ Vector((x, y, z)))
        return im.add(out)
    b = min(0.10, sz * 0.25)
    r = [ring(0, 0, 0.02), ring(0, sz * 0.45, 0.10), ring(0, sz - b, 0.34), ring(b, sz, 0.40)] if level == "near" and chip is not None else [ring(0, 0), ring(0, sz - b), ring(b, sz)] if level != "far" else [ring(0, 0), ring(0, sz)]
    for p, q in zip(r, r[1:]): im.bridge(p, q, mat)
    im.cap(r[-1], top or mat)


def step(im, M, r, h, level):
    """The low eight-sided step under a round foot: square corners stand up behind the shaft from the map's camera, like a chair's back."""
    n, b = 8 if level != "far" else 5, 0.07
    ring = lambda q, z: im.add([M @ Vector((q * math.cos(2 * math.pi * (k + 0.5) / n - math.radians(103)), q * math.sin(2 * math.pi * (k + 0.5) / n - math.radians(103)), z)) for k in range(n)])
    g = [ring(r, 0), ring(r, h - b), ring(r - b, h)] if level == "near" else [ring(r, 0), ring(r, h)]
    for p, q in zip(g, g[1:]): im.bridge(p, q, "carved3")
    im.cap(g[-1], "carved1")


def obelisk(level):
    """An obelisk of the ancient people: leaning a little, a corner bitten out, its copper tip gone green; a few worn lines run round it, all that is left of its carving."""
    im, s = IM("obelisk-1-" + level), IM("s")
    R0, R1, z0, z1 = 0.66, 0.42, 0.62, 5.05
    r = lambda z: R0 + (R1 - R0) * (z - z0) / (z1 - z0)
    def ring(z, bite=0.0, q=1.0):
        h = r(z) * q
        if level != "near": return s.add([(-h, -h, z), (h, -h, z), (h, h, z), (-h, h, z)])
        return s.add([(-h, -h, z), (h - bite, -h, z), (h - bite * 0.75, -h + bite * 0.75, z), (h, -h + bite, z), (h, h, z), (-h, h, z)])
    if level == "near":
        rows = [(z0 - 0.1, 0.02, 1, "carved1"), (1.42, 0.02, 1, "carved1"), (1.47, 0.02, 0.93, "carved3"), (1.58, 0.02, 0.93, "carved3"), (1.63, 0.02, 1, "carved3"), (1.74, 0.02, 1, "carved1"), (1.80, 0.30, 1, "carved1"), (2.02, 0.42, 1, "carved1"), (2.50, 0.02, 1, "carved1"),
                (4.30, 0.02, 1, "carved1"), (4.35, 0.02, 0.92, "carved3"), (4.45, 0.02, 0.92, "carved3"), (4.50, 0.02, 1, "carved3"), (z1, 0.02, 1, "carved1")]
    elif level == "mid": rows = [(z0 - 0.1, 0, 1, "carved1"), (1.40, 0, 1, "carved1"), (1.62, 0, 1, "carved3"), (4.28, 0, 1, "carved1"), (4.48, 0, 1, "carved3"), (z1, 0, 1, "carved1")]
    else: rows = [(0.3, 0, 1, "carved1"), (z1, 0, 1, "carved1")]
    prev = None
    for z, bite, q, mat in rows:
        g = ring(z, bite, q)
        if prev: s.bridge(prev, g, mat)
        prev = g
    if level != "far":
        h = R1 + 0.012
        g, g1 = [s.add([(-h, -h, z), (h, -h, z), (h, h, z), (-h, h, z)]) for z in (z1 - 0.12, z1 + 0.02)]; s.bridge(g, g1, "greencopper"); s.fan(g1, (0, 0, 6.0), "greencopper")
    else: s.fan(prev, (0, 0, 6.05), "greencopper")
    M = ROT("Y", 3.5) @ ROT("X", -2) @ ROT("Z", -13)
    im.merge(s, M)
    P = ROT("Y", 1.5) @ ROT("Z", -13)
    plinth(im, P @ MOVE(0, -0.05, -0.10), 1.60, 1.46, 0.78, "carved3", level, 1, top="carved1")
    overgrow(im, level, ((-1.02, -0.80, 0.72, 0.50, 0.44), (1.16, 0.20, 0.70, 0.86, 0.52), (0.66, -1.02, 0.46, 0.30, 0.24)), 141)
    return cut(im)


def overgrow(im, level, heaps, seed):
    """What has gathered at an old stone's foot: moss and grass in the jungle, blown sand and dry grass in the deserts (growth and wild take their tones from the region's look)."""
    for i, (x, y, rx, ry, h) in enumerate(heaps):
        if level == "far" and i: continue
        heap(im, x, y, rx, ry, h, "growth1", level, seed + i, seg=dict(near=9, mid=6, far=5)[level], rows=dict(near=((1.0, 0.0), (0.66, 0.60)), mid=((1.0, 0.0),), far=((1.0, 0.0),))[level])
        if level != "far" and i < 2: tuft(im, x + rx * 0.5, y - ry * 0.75, 0.68, level, seed + 5 + i, mats=("wild1", "wild2"), count=4 if level == "near" else 3)


def column_whole(level):
    """A column that still carries its head: its three drums have slipped a little on one another, a corner of the capital is gone, something grows on top."""
    im, s, n = IM("column-1-" + level), IM("s"), dict(near=10, mid=7, far=5)[level]
    drums = ((0.42, 1.52, 0.0, 0.0, 0.50, 0.485), (1.52, 2.62, 0.05, -0.03, 0.48, 0.465), (2.62, 3.66, -0.04, 0.02, 0.46, 0.44))
    if level == "far": K.lathe(s, [(0.54, 0.2), (0.47, 3.7)], seg=n, mat="carved1")
    for z0, z1, x, y, a, b in drums if level != "far" else ():
        K.lathe(s, [(a * 0.90, z0), (a, z0 + 0.06), (b, z1 - 0.06), (b * 0.90, z1)] if level == "near" else [(a, z0), (b, z1)], seg=n, mat="carved1", axis_matrix=MOVE(x, y, 0))
    if level != "far": K.lathe(s, [(0.61, 0.22), (0.62, 0.36), (0.51, 0.48)], seg=n, mat="carved1")
    if level == "near": K.lathe(s, [(0.40, 3.62), (0.48, 3.70), (0.44, 3.78), (0.50, 3.98), (0.50, 4.04)], seg=n, mat="carved2")
    elif level == "mid": K.lathe(s, [(0.40, 3.64), (0.52, 4.04)], seg=n, mat="carved2")
    plinth(s, ROT("Z", -13) @ MOVE(0, 0, 4.00 if level != "far" else 3.7), 1.06, 0.86, 0.32 if level != "far" else 0.5, "carved1", level, 1)
    im.merge(s, ROT("Y", 5) @ ROT("X", -3))
    step(im, MOVE(0, 0, -0.06), 0.80, 0.34, level)
    if level != "far":
        T_ = ROT("Y", 5) @ ROT("X", -3)
        q = T_ @ Vector((-0.12, 0.06, 4.34))
        g = IM("top"); tuft(g, 0, 0, 0.50, level, 151, mats=("wild1", "wild2"), count=4 if level == "near" else 3); im.merge(g, Matrix.Translation(q))
    overgrow(im, level, ((-0.86, -0.56, 0.66, 0.48, 0.38), (0.88, 0.10, 0.58, 0.72, 0.42)), 152)
    return cut(im)


def column_broken(level):
    """A column broken off above a man's height; a drum lies where it rolled, the square head before it."""
    im, n = IM("column-2-" + level), dict(near=10, mid=7, far=5)[level]
    r = 0.52
    ring = lambda q, z: im.add([(-0.55 + q * math.cos(2 * math.pi * k / n), 0.35 + q * math.sin(2 * math.pi * k / n), z if not callable(z) else z(k)) for k in range(n)])
    jag = [1.75, 1.92, 2.25, 2.10, 2.42, 2.18, 1.88, 2.02, 1.62, 1.50]
    top = lambda k: jag[k * 10 // n] if level != "far" else 1.6 + 0.6 * (k in (2, 3))
    a, b_ = ring(r * 1.04, 0.2), ring(r, top); im.bridge(a, b_, "carved1"); im.fan(b_, (-0.55, 0.35, 1.72), "carved2")
    if level != "far": K.lathe(im, [(0.63, 0.22), (0.64, 0.36), (0.54, 0.48)], seg=n, mat="carved1", axis_matrix=MOVE(-0.55, 0.35, 0))
    step(im, MOVE(-0.55, 0.35, -0.06), 0.80, 0.34, level)
    for i, (x, y, z, yaw, L, tip) in enumerate(((1.12, -0.42, 0.44, 24, 1.10, 90),)):
        M = MOVE(x, y, z) @ ROT("Z", yaw) @ ROT("Y", tip)
        K.lathe(im, [(0.0, -L / 2), (r * 0.90, -L / 2), (r, -L / 2 + 0.07), (r, L / 2 - 0.07), (r * 0.90, L / 2), (0.0, L / 2)] if level == "near" else [(0.0, -L / 2), (r, -L / 2), (r, L / 2), (0.0, L / 2)], seg=n, axis_matrix=M, mats=["carved2", "carved2", "carved1", "carved2", "carved2"] if level == "near" else ["carved2", "carved1", "carved2"])
    if level != "far":                                     # its head, face down on one edge
        plinth(im, MOVE(0.10, -1.30, 0.02) @ ROT("Z", 34) @ ROT("X", -16) @ ROT("Y", 7), 1.16, 0.96, 0.36, "carved1", level, 1, top="carved2")
    overgrow(im, level, ((-1.42, -0.20, 0.70, 0.62, 0.44), (1.50, 0.25, 0.80, 0.62, 0.40)), 161)
    return cut(im)


def head(im, M, level):
    """A worn stone head: planes that meet in a ridge down its middle, no eyes and no mouth left; hair close to the skull, cut at the neck."""
    if level == "far": K.lathe(im, [(0.24, 0.0), (0.46, 0.46), (0.26, 0.90)], seg=4, mats=["carved1", "carved2"], axis_matrix=M @ ROT("Z", 45)); im.cap(list(range(len(im.v) - 4, len(im.v))), "carved2"); return
    def ring(x, f, b, z, nod=0.0): return im.add([M @ Vector((p[0], p[1], z + nod * p[1])) for p in ((0, -f), (x * 0.74, -f * 0.70), (x, -f * 0.05), (x * 0.78, b * 0.80), (0, b), (-x * 0.78, b * 0.80), (-x, -f * 0.05), (-x * 0.74, -f * 0.70))])
    rows = [ring(0.15, 0.27, 0.15, 0.0), ring(0.27, 0.41, 0.26, 0.16), ring(0.32, 0.42, 0.34, 0.46), ring(0.31, 0.38, 0.34, 0.66)]
    for a, b in zip(rows, rows[1:]): im.bridge(a, b, "carved1")
    r = [ring(0.36, 0.42, 0.40, 0.65), ring(0.35, 0.40, 0.39, 0.78), ring(0.19, 0.21, 0.22, 0.93)]
    im.bridge(rows[-1], r[0], "carved2")
    for a, b in zip(r, r[1:]): im.bridge(a, b, "carved2")
    im.cap(r[-1], "carved2")
    if level == "near":                                      # the hair at the back of the neck
        a = im.add([M @ Vector(p) for p in ((-0.33, 0.02, 0.50), (-0.29, 0.34, 0.50), (0.29, 0.34, 0.50), (0.33, 0.02, 0.50))]); b = im.add([M @ Vector(p) for p in ((-0.30, 0.06, 0.02), (-0.26, 0.36, -0.04), (0.26, 0.36, -0.04), (0.30, 0.06, 0.02))])
        im.bridge(b, a, "carved2"); im.face(b[::-1], "carved2")


def statue_bowl(level):
    """The bowl-bearer: a robed figure of the ancient people holds out a wide copper bowl for the rain; the jungle has planted it."""
    im, s, n = IM("statue-1-" + level), IM("s"), dict(near=12, mid=7, far=5)[level]
    rows = dict(near=((0.66, 0.86, 0.70), (0.86, 0.82, 0.66), (1.60, 0.62, 0.50), (2.24, 0.50, 0.38), (2.72, 0.58, 0.38), (3.02, 0.58, 0.34), (3.20, 0.36, 0.26), (3.32, 0.19, 0.19)), mid=((0.66, 0.86, 0.70), (2.20, 0.50, 0.40), (2.98, 0.60, 0.38), (3.30, 0.20, 0.20)), far=((0.6, 0.86, 0.70), (3.2, 0.52, 0.36)))[level]
    prev = None
    for z, a, b in rows:
        fold = lambda k: 1.0 if level != "near" or z > 2.0 else (1.06 if k % 2 else 0.86)
        g = s.add([(a * fold(k) * math.cos(2 * math.pi * k / n - math.pi / 2), b * fold(k) * math.sin(2 * math.pi * k / n - math.pi / 2), z) for k in range(n)])
        if prev: s.bridge(prev, g, "carved1")
        prev = g
    s.cap(prev, "carved1")
    head(s, MOVE(0, 0.0, 3.24) @ ROT("X", -14) @ Matrix.Scale(1.08, 4), level)
    c = Vector((0, -0.94, 2.40))
    for x in (-1, 1):
        if level != "far": K.tube(s, [(x * 0.48, 0.02, 2.90), (x * 0.74, -0.30, 2.36), (x * 0.44, -0.86, 2.40)], [0.21, 0.20, 0.12], seg=6 if level == "near" else 4, mat="carved1", reference=(1, 0, 0))
    K.lathe(s, [(0.0, -0.34), (0.26, -0.30), (0.54, -0.04), (0.62, 0.14), (0.50, 0.14), (0.0, 0.06)] if level == "near" else [(0.0, -0.34), (0.62, 0.12), (0.0, 0.08)], seg=9 if level == "near" else 6 if level == "mid" else 4, mats=["greencopper"] * 4 + ["growth1"] if level == "near" else ["greencopper", "growth1"], axis_matrix=Matrix.Translation(c))
    if level != "far":
        g = IM("plant"); tuft(g, 0, 0, 0.74, level, 171, mats=("wild1", "wild2"), count=5 if level == "near" else 3); s.merge(g, Matrix.Translation(c + Vector((0, 0, 0.12))))
        for x, y0, l in ((-0.30, -0.54, 0.80), (0.16, -0.62, 1.25)) if level == "near" else ((0.10, -0.60, 1.2),):          # what hangs over the rim
            p = c + Vector((x, y0, 0.16)); a = s.add([p + Vector((-0.13, 0.08, 0.02)), p + Vector((0.13, 0.08, 0.02))]); b = s.add([p + Vector((-0.15, -0.08, -l * 0.5)), p + Vector((0.12, -0.08, -l * 0.45))]); e = s.add([p + Vector((0.02, -0.03, -l))])
            s.face((a[0], b[0], b[1], a[1]), "wild2"); s.face((b[0], e[0], b[1]), "wild2")
        rock(s, -0.46, 0.06, 0.30, 0.34, 0.18, "growth2", level, 172, z=2.92, seg=6 if level == "near" else 5, top=0.6, tilt=(0.5, 0))   # moss on the west shoulder
    im.merge(s, ROT("Y", 3) @ ROT("X", -1) @ ROT("Z", -13))
    P = ROT("Y", 1.5) @ ROT("Z", -13)
    plinth(im, P @ MOVE(0, -0.05, -0.06), 1.84, 1.52, 0.78, "carved3", level, 1, top="carved1")
    overgrow(im, level, ((-1.16, -0.80, 0.86, 0.60, 0.58), (1.20, 0.30, 0.70, 0.86, 0.66), (0.55, -1.25, 0.60, 0.40, 0.28)), 173)
    return cut(im)


def statue_seat(level):
    """The seated one: a ruler of the ancient people, robed to the ground, one hand on the knee, the other round a copper staff whose head is broken off; the seat's back has lost a corner, the sand has come over the robe's hem and higher on the lee side."""
    im, s = IM("statue-2-" + level), IM("s")
    near = level == "near"
    b = 0.08 if near else 0.0
    if level == "far":
        block(s, MOVE(0, 0.62, 0), 2.1, 1.3, 2.0, "carved3"); block(s, MOVE(0, -0.55, 0), 1.45, 1.5, 1.72, "carved2", taper=0.92, top="carved1"); block(s, MOVE(0, 0.30, 1.6), 1.0, 0.7, 1.40, "carved1", taper=1.25)
        head(s, MOVE(0, 0.28, 2.94), level)
    else:
        block(s, MOVE(0, 0.50, -0.1), 2.30, 1.70, 1.42, "carved3", bevel=b, top="carved2")                     # the seat
        back = [(-0.98, 1.2), (0.98, 1.2), (0.98, 2.02), (0.62, 2.14), (0.50, 2.46), (-0.98, 2.62)] if near else [(-0.98, 1.2), (0.98, 1.2), (0.98, 2.02), (0.50, 2.46), (-0.98, 2.62)]
        f, r = s.add([(x, 0.94, z) for x, z in back]), s.add([(x, 1.34, z) for x, z in back]); s.cap(f, "carved3"); s.cap(r[::-1], "carved3"); s.bridge(f, r, "carved2")
        # the robe: from the hem over the knees to the lap, a fold between the knees
        def robe(x, y0, y1, z, fold): return s.add([(-x, y1, z), (-x, y0 + 0.20, z), (-x * 0.70, y0 + 0.02, z), (-x * 0.32, y0 + fold, z), (x * 0.32, y0 + fold, z), (x * 0.70, y0 + 0.02, z), (x, y0 + 0.20, z), (x, y1, z)])
        rows = [robe(0.90, -1.46, 0.3, -0.1, 0.12), robe(0.80, -1.28, 0.3, 0.80, 0.07), robe(0.76, -1.20, 0.3, 1.50, 0.0), robe(0.68, -1.00, 0.3, 1.80, 0.0)] if near else [robe(0.90, -1.46, 0.3, -0.1, 0.12), robe(0.76, -1.20, 0.3, 1.50, 0.0), robe(0.68, -1.00, 0.3, 1.80, 0.0)]
        for a, c in zip(rows, rows[1:]): s.bridge(a, c, "carved2" if c is not rows[-1] else "carved1")
        s.cap(rows[-1], "carved1")
        sect = [(1.70, 0.62, 0.43), (1.78, 0.61, 0.42), (1.96, 0.59, 0.40), (1.965, 0.55, 0.365), (2.14, 0.54, 0.36), (2.72, 0.74, 0.40), (3.02, 0.64, 0.35), (3.20, 0.24, 0.22)] if near else [(1.62, 0.60, 0.42), (2.80, 0.72, 0.40), (3.18, 0.26, 0.24)]
        prev = None
        for z, a, c in sect:
            g = s.add([(x * a, 0.42 + y * c, z) for x, y in ((0, -1.05), (0.62, -0.86), (1, 0), (0.6, 0.9), (-0.6, 0.9), (-1, 0), (-0.62, -0.86))])
            if prev: s.bridge(prev, g, "carved3" if near and 1.7 < z < 1.97 else "carved1")
            prev = g
        s.cap(prev, "carved1")
        head(s, MOVE(0, 0.40, 3.12) @ ROT("X", -8) @ Matrix.Scale(1.12, 4), level)
        m = 6 if near else 4
        K.tube(s, [(-0.62, 0.40, 2.90), (-0.88, 0.16, 2.26), (-0.90, -0.92, 2.14)], [0.24, 0.23, 0.15], seg=m, mat="carved1", reference=(1, 0, 0))
        K.tube(s, [(0.62, 0.40, 2.90), (0.86, 0.24, 2.24), (0.50, -0.86, 1.94)], [0.24, 0.23, 0.15], seg=m, mat="carved1", reference=(1, 0, 0))
        q = K.tube(s, [(-0.92, -1.02, -0.1), (-0.92, -1.02, 3.05)], 0.125, seg=m, mat="greencopper", caps=False)          # the staff, its head broken off
        for n, k in enumerate(q[1]): s.v[k].z += (0.0, 0.16, 0.34, 0.20, 0.05, -0.08)[n]
        s.fan(q[1], (-0.92, -1.02, 3.02), "greencopper")
    im.merge(s, ROT("Y", 3) @ ROT("X", -2) @ ROT("Z", -15))
    if level != "far":                                     # the corner of the back, fallen into the sand
        rock(im, 1.72, -1.02, 0.42, 0.30, 0.40, "carved3", level, 186, seg=6 if near else 5, tilt=(0.3, -0.2))
        if near: rock(im, 1.16, -1.62, 0.20, 0.17, 0.20, "carved2", level, 187, seg=5)
    soft = dict(near=((1.0, 0.0), (0.70, 0.45), (0.36, 0.85)), mid=((1.0, 0.0), (0.58, 0.55)), far=((1.0, 0.0),))[level]
    heap(im, 1.30, 0.30, 1.20, 1.45, 0.95, "growth1", level, 181, seg=dict(near=11, mid=8, far=5)[level], rows=soft, top=(-0.25, 0.2))
    if level != "far":
        heap(im, -0.45, -1.30, 1.25, 0.66, 0.46, "growth1", level, 182, seg=dict(near=10, mid=7)[level], rows=soft, top=(0.1, 0.2))
        tuft(im, -1.72, -0.72, 0.62, level, 183, mats=("wild1", "wild2"), count=4 if near else 3)
    return cut(im)


RELICS = {"weapon-1": sword, "weapon-2": halberd, "weapon-3": stack, "bones-1": bones_long, "bones-2": bones_flank, "grave-1": grave, "grave-2": grave_broken, "ribcage": ribs_back,
          "banner": banner, "mound": mound, "cart": cart, "stones": stones, "obelisk": obelisk, "column-1": column_whole, "column-2": column_broken, "statue-bowl": statue_bowl, "statue-seated": statue_seat}
