# What the Tailor's room is full of (GM6 step C2): bolts of cloth, finished clothes on their hangers, a dress form, a tall mirror, ribbons,
# paper patterns. All of it made about the origin like the wares, z up, their faces toward -y.
import math

from mathutils import Matrix, Vector

import body
import fitbody
from kit import Shape, X, Y, Z, block, ellipsoid, kit2, lathe, oval, place, plate, rounded, smoothstep, spline_path, sweep, timber, tube
from tones import M, add, mixed

# The cloths, round the colours' circle: (lit, shade).
RAINBOW = [("#6a5fae", "#3e3778"), ("#4a74c0", "#2b4683"), ("#3f97b8", "#275a80"), ("#3fa495", "#26616a"), ("#5fa862", "#36694f"),
    ("#a3b84f", "#646f42"),
    ("#e6c250", "#a07a3c"), ("#ec9a45", "#a55c38"), ("#df6a42", "#943c38"), ("#c93f4a", "#7d2440"), ("#d8628a", "#8b3a66"), ("#a4569c", "#653068")]


def cloth(index, light=0.0):
    """The circle's colour `index` (any number, the circle closes), paler by `light` (0 to 1) or deeper (below 0)."""
    n = len(RAINBOW)
    i = int(math.floor(index)) % n
    f = index - math.floor(index)
    lit, shade = (mixed(a, b, f) for a, b in zip(RAINBOW[i], RAINBOW[(i + 1) % n]))
    if light > 0:
        lit, shade = mixed(lit, "#fdf4e4", light), mixed(shade, "#c4b2bc", light)
    elif light < 0:
        lit, shade = mixed(lit, "#2a2038", -light), mixed(shade, "#1c1628", -light)
    return add(f"cloth-{lit}", lit, shade), (lit, shade)


def bolt(radius, long_, index, light=0.0, seed=0, core=True):
    """A bolt lying along y, its end toward the viewer: the cloth rolled round its stick, turn over turn, a loose end over the front."""
    s = Shape("bolt", seed)
    mat, (lit, shade) = cloth(index, light)
    turn = add(f"cloth-turn-{lit}", mixed(lit, shade, 0.62), mixed(shade, "#241a30", 0.25))
    lie = place(turn=0, tip=90)                                           # the lathe's z becomes -y ... the end that shows is at -long/2
    h = long_ / 2
    lathe(s, [(radius, -h), (radius, h - 0.004), (radius - 0.004, h)], lie, 22, mat, tint=0.0)
    rings = max(3, round(radius / 0.013))
    for k in range(rings):                                                # the turns, seen from the end
        r0, r1 = radius - 0.004 - (radius - 0.022) * k / rings, radius - 0.004 - (radius - 0.022) * (k + 1) / rings
        s.part(0.0, line=False)
        c = 0.0035 * ((k * 7 + seed) % 3 - 1)
        ring = [s.add([lie @ Vector((r * math.cos(2 * math.pi * q / 22) + c, r * math.sin(2 * math.pi * q / 22), h)) for q in range(22)]) for r in
            (r0, r0 - (r0 - r1) * 0.62, r1)]
        for m, a, b in ((mat, ring[0], ring[1]), (turn, ring[1], ring[2])):
            s.bridge(a, b, m)
    if core:
        lathe(s, [(0.020, h - 0.01), (0.018, h + 0.022), (0.0, h + 0.024)], lie, 12, M.wood, tint=0.0)
    return s


def upright(radius, high, index, light=0.0, seed=0):
    """A bolt standing on its end, its cloth's last turn loose."""
    s = Shape("bolt-upright", seed)
    mat, (lit, shade) = cloth(index, light)
    lathe(s, [(radius, 0.0), (radius, high), (radius * 0.35, high + 0.004)], None, 24, mat, tint=0.0)
    lathe(s, [(0.020, high), (0.020, high + 0.05), (0.0, high + 0.05)], None, 10, M.wood, tint=0.0)
    s.part(0.0, smooth=True)
    a0 = 0.6 * seed - 1.6
    rows = []
    for k in range(9):
        t = k / 8
        a = a0 - 0.35 * t
        r = radius + 0.004 + 0.030 * t ** 1.5
        rows.append(s.add([(r * math.cos(a), r * math.sin(a), 0.01), (r * math.cos(a), r * math.sin(a), high - 0.01)]))
    for p, q in zip(rows, rows[1:]):
        s.face([p[0], q[0], q[1], p[1]], mat)
    return s


def garment(kind, index, light=0.0, trim=None, seed=0, high=1.0, wide=1.0, cuff=None):
    """A finished piece on its hanger, the rail at z 0: a gown, a coat, a shirt, a cloak or a tunic, its sleeves hanging, its folds deeper
    toward the hem. `trim` the material of collar, cuffs and hem; `cuff`: how wide the cuffs are, as a share of the sleeve (at a gown's own 1.42 the
    cloth comes through them here and there; the Tailor's are kept so)."""
    s = Shape("garment-" + kind, seed)
    mat, tones = cloth(index, light)
    trim = M.trim if trim is None else trim
    fold = add(f"cloth-fold-{tones[0]}", mixed(*tones, 0.60), mixed(tones[1], "#241a30", 0.28))
    long_, hem, waist, folds = {"gown": (1.18, 0.25, 0.125, 9), "coat": (0.98, 0.215, 0.165, 6), "shirt": (0.66, 0.195, 0.175, 6),
        "cloak": (1.10, 0.30, 0.215, 11), "tunic": (0.78, 0.215, 0.150, 7)}[kind]
    long_ *= high
    shoulder = 0.200
    n, rows = 96, 30

    def half(t):
        """Half the piece's width at the share t of its length."""
        if t < 0.12:                                                      # over the hanger's slope
            return 0.055 + (shoulder - 0.055) * math.sin(math.pi / 2 * t / 0.12) ** 0.85
        u = (t - 0.12) / 0.88
        middle = 0.34
        if kind == "cloak":
            return shoulder + (hem - shoulder) * u ** 0.8
        return shoulder + (waist - shoulder) * smoothstep(0, middle, u) + (hem - waist) * smoothstep(middle * 0.8, 1.0, u)
    rings = []
    p0 = s.rng.uniform(0, 6)
    for i in range(rows + 1):
        t = i / rows
        w = half(t) * wide
        d = 0.030 + 0.040 * smoothstep(0.05, 0.4, t) + 0.020 * t
        ring = []
        for k in range(n):
            a = 2 * math.pi * k / n
            wave = (0.30 * w * smoothstep(0.35, 1.0, t) + 0.012) * 0.42 * math.sin(folds * a + p0 + 0.6 * math.sin(a + t))
            x, y = w * math.sin(a), -d * math.cos(a)
            y += -wave * math.cos(a) * 0.55
            x += wave * 0.22 * math.sin(a)
            ring.append(Vector((x, y, -0.075 - long_ * t + 0.010 * t * math.sin(3 * a + p0))))
        rings.append(ring)
    s.part(0.0, smooth=True)
    ids = [s.add(r) for r in rings]
    for i, (a, b) in enumerate(zip(ids, ids[1:])):
        for k in range(n):
            q = (k + 1) % n
            open_ = kind in ("coat", "cloak") and (k < 1 or k >= n - 1) and i > 2
            edge = i >= rows - 2 or (kind in ("coat", "cloak") and (k < 4 or k >= n - 4) and i > 1)
            s.face([a[k], b[k], b[q], a[q]], M["cloth-dark"] if open_ else trim if edge else mat)
    s.face(ids[0][::-1], M["cloth-dark"])
    # Folds, painted: down the insides, from the waist or the shoulder to the hem.
    for m in range(folds):
        a = ((1.5 * math.pi - p0 + 2 * math.pi * m) / folds) % (2 * math.pi)
        if math.cos(a) < 0.12:
            continue
        k = round(a / (2 * math.pi) * n) % n
        top = 0.42 + 0.14 * (m % 2) if kind != "cloak" else 0.18 + 0.1 * (m % 2)
        s.part(0.0, line=False)
        line = [rings[r][k] for r in range(round(top * rows), rows - 1)]
        half_ = [0.0075 * smoothstep(0, 0.6, j / len(line)) + 0.0006 for j in range(len(line))]
        rows_ = [s.add([p + Vector((-w, -0.003, 0)), p + Vector((w, -0.003, 0))]) for p, w in zip(line, half_)]
        for a_, b_ in zip(rows_, rows_[1:]):
            s.face([a_[0], b_[0], b_[1], a_[1]], fold)
    # Sleeves (none on a cloak), cuffs of the trim.
    if kind != "cloak":
        for side in (-1, 1):
            reach = 0.52 if kind != "gown" else 0.44
            path = [Vector((side * 0.165 * wide, 0.0, -0.105)), Vector((side * 0.225 * wide, -0.012, -0.20)),
                Vector((side * 0.245 * wide, -0.030, -0.34)), Vector((side * (0.235 + 0.02 * (seed % 2)) * wide, -0.045, -0.105 - reach))]
            full = 0.052 if kind != "gown" else 0.046
            tube(s, path, lambda t: full * (0.85 + (0.55 if kind == "gown" else 0.12) * t), 14, mat, 14, tint=0.0, flat=0.72)
            end, before = path[-1], path[-2]
            way = (end - before).normalized()
            tube(s, [end - way * 0.045, end + way * 0.004], full * (cuff or (1.42 if kind == "gown" else 1.02)), 14, trim, 2, tint=0.0, flat=0.76)
    if kind == "cloak":                                                   # a collar of fur, a clasp
        fur = add("fur", "#f1e6d6", "#a897ab")
        for k in range(13):
            a = math.pi * (k / 12 - 0.5)
            s.part(0.0, smooth=True, line=False)
            ellipsoid(s, (0.115 * math.sin(a), -0.050 * math.cos(a) - 0.005, -0.085 - 0.030 * math.cos(a)), X * 0.034, Y * 0.030, Z * 0.034, fur, 12,
                7)
    else:                                                                 # an open neck, its edge of the trim
        tube(s, [(-0.062, -0.028, -0.072), (-0.045, -0.052, -0.125), (0.0, -0.064, -0.165), (0.045, -0.052, -0.125), (0.062, -0.028, -0.072)], 0.010,
            8,
            trim, 16, tint=0.0)
    if kind in ("gown", "tunic"):                                         # a girdle, a row of studs under the neck
        t = 0.12 + 0.88 * 0.34
        w = half(t) * wide
        ring = [(w * 1.02 * math.sin(a), -0.076 * math.cos(a), -0.075 - long_ * t) for a in (2 * math.pi * k / 28 for k in range(29))]
        s.part(0.0, smooth=True)
        sweep(s, [Vector(p) for p in ring], Z, lambda i: oval(0.013, 0.007, 8), mat=trim)
        tube(s, [(0.02, -0.088, -0.075 - long_ * t), (0.030, -0.094, -0.20 - long_ * t), (0.022, -0.10, -0.36 - long_ * t)], 0.0085, 8, trim, 8,
            tint=0.0)
    if kind == "coat":
        for k in range(5):
            s.part(0.0, line=False)
            ellipsoid(s, (0.034, -0.076 - 0.004 * k, -0.24 - 0.085 * k), X * 0.010, Y * 0.006, Z * 0.010, M.trim, 10, 6)
    if kind == "shirt":
        tube(s, [(-0.012, -0.064, -0.17), (0.0, -0.072, -0.24), (0.010, -0.066, -0.17)], 0.004, 6, trim, 8, tint=0.0)
    # The hanger: a turned hook over the rail, a bent yoke of wood.
    tube(s, [(0, 0, -0.078), (0, 0, -0.020), (0.012, 0, 0.012), (0.0, 0, 0.028), (-0.014, 0, 0.018)], 0.0042, 6, M["iron-dark"], 14, tint=0.0)
    return s


def dress_form(room, matrix, mat, name="form", gown=None, build="average"):
    """A dress form on its turned stand; `gown(p)` dresses it as a person is dressed."""
    import people
    p = people.Person("woman", build, ("#ffffff", "#cccccc", "#dddddd"), "tailor")
    p.pieces.clear()
    p.trunk(mat, 0.800, 1.352, 0.004, 40, caps=True)
    if gown:
        gown(p)
    j = p.joints
    arm = lambda s: (Vector((s * 0.30, 0.0, 0.9)), (0, 1, 0), None, None)                                                             # noqa: E731
    p.put(room, people.Pose(**{"hand.L": arm(1), "hand.R": arm(-1)}), matrix, name)
    s = Shape(name + "-stand", 1)
    neck = people.lifted((0, 0, 1.352)).z
    c = Vector((0, j["neck0"].y * 0.6, 0))
    lathe(s, [(0.050, neck - 0.004), (0.054, neck + 0.006), (0.050, neck + 0.016), (0.018, neck + 0.022), (0.014, neck + 0.040),
        (0.026, neck + 0.058),
        (0.018, neck + 0.078), (0.0, neck + 0.082)], place(c.x, c.y, 0), 20, M.wood, tint=0.0)
    lathe(s, [(0.0, 0.17), (0.050, 0.175), (0.050, 0.20), (0.024, 0.23), (0.022, 0.40), (0.034, 0.45), (0.022, 0.50), (0.022, 0.86)],
        place(c.x, c.y, 0), 16,
        M.wood, tint=0.0)
    for k in range(3):
        a = 2 * math.pi * k / 3 + 0.5
        d = Vector((math.cos(a), math.sin(a), 0))
        tube(s, [c + d * 0.03 + Z * 0.19, c + d * 0.13 + Z * 0.16, c + d * 0.21 + Z * 0.05, c + d * 0.27 + Z * 0.022], 0.018, 10, M.wood, 10,
            tint=0.0)
    room.put(s, matrix)
    return p


def mirror(high=1.70, wide=0.52):
    """A tall mirror in its frame on two feet, its top arched; the glass in cool tones with the slanting marks that say glass."""
    s = Shape("mirror", 1)
    glass, streak = add("mirror", "#bcd9de", "#7d9cb8", gloss=0.5), add("mirror-streak", "#e8f6f4", "#a9c3d6", gloss=0.5)
    deep = add("mirror-deep", "#98bccb", "#6485a6", gloss=0.5)
    low, spring, r = 0.20, high - wide / 2, wide / 2
    line = [(-r, low), (r, low), (r, spring)] + [(r * math.cos(math.pi * k / 18), spring + r * math.sin(math.pi * k / 18)) for k in range(1, 18)] + \
        [(-r, spring)]
    s.part(0.0, line=False)
    s.face(s.add([(x, 0.0, z) for x, z in line]), glass)

    def across(a, b, mat, out):
        """A slanting band over the glass, kept inside it."""
        pts = []
        for side in (a, b):
            run = [(x, side + 1.15 * x) for x in (-r + 2 * r * k / 60 for k in range(61))]
            kept = [(x, z) for x, z in run if z > low and (z < spring or math.hypot(x, z - spring) < r)]
            pts.append(kept)
        if len(pts[0]) > 1 and len(pts[1]) > 1:
            s.part(0.0, line=False)
            ids = s.add([(x, -out, z) for x, z in (pts[0][0], pts[0][-1], pts[1][-1], pts[1][0])])
            s.face(ids, mat)
    across(1.02, 1.20, streak, 0.002)
    across(1.25, 1.29, streak, 0.002)
    across(0.52, 0.66, deep, 0.002)
    s.part(0.0, smooth=False)
    path = [Vector((x, 0.0, z)) for x, z in line + line[:1]]
    path = [path[-2].lerp(path[-1], 0.5)] + path[:-1] + [path[-2].lerp(path[-1], 0.5)]
    sweep(s, path, Y, lambda i: [(0.026, 0.020), (-0.020, 0.026), (-0.034, 0.0), (-0.020, -0.026), (0.026, -0.020)], mat=M.trim)
    for side in (-1, 1):
        x = side * (r + 0.075)
        lathe(s, [(0.030, 0.0), (0.032, 0.04), (0.020, 0.07), (0.022, 0.50), (0.032, 0.54), (0.020, 0.58), (0.018, high * 0.62), (0.030, high * 0.64),
            (0.016, high * 0.67), (0.0, high * 0.68)], place(x, 0, 0), 14, M.wood, tint=0.0)
        tube(s, [(x, -0.24, 0.018), (x, -0.10, 0.055), (x, 0.10, 0.055), (x, 0.24, 0.018)], 0.022, 10, M.wood, 12, tint=0.0)
        tube(s, [(x, 0, high * 0.60), (side * (r + 0.02), 0, high * 0.60)], 0.012, 8, M.brass, 2, tint=0.0)
    timber(s, (-r - 0.07, 0, 0.12), (r + 0.07, 0, 0.12), 0.04, 0.05, mat=M.wood, bevel=0.008, tint=0.0)
    crest = [(-0.09, 0.0), (0.09, 0.0), (0.055, 0.050), (0.0, 0.085), (-0.055, 0.050)]
    plate(s, [(x, high + z + 0.012) for x, z in rounded(crest, 0.0, 0.012)], 0.026, place(0, 0, 0), M.trim, tint=0.0, bevel=0.004)
    return s


def ribbon(points, mat, wide=0.016, seed=0, rings=40):
    """A ribbon through points, turning as it goes."""
    s = Shape("ribbon", seed)
    path, share = spline_path([Vector(p) for p in points], rings)
    s.part(0.0, smooth=True)
    sweep(s, path, Y, lambda i: oval(0.0016, wide, 8), mat=mat)
    return s


def reel(high, index, light=0.0, seed=0):
    """A reel of thread or ribbon standing on its flange."""
    s = Shape("reel", seed)
    mat, _ = cloth(index, light)
    r = high * 0.42
    lathe(s, [(0.0, 0.0), (r, 0.0), (r, high * 0.12), (r * 0.55, high * 0.14)], None, 18, M.wood, tint=0.0)
    lathe(s, [(r * 0.62, high * 0.13), (r * 0.90, high * 0.20), (r * 0.92, high * 0.78), (r * 0.62, high * 0.87)], None, 18, mat, tint=0.0)
    lathe(s, [(r * 0.55, high * 0.86), (r, high * 0.88), (r, high), (0.0, high)], None, 18, M.wood, tint=0.0)
    return s


PATTERNS = {
    "sleeve": [(-0.10, 0.0), (-0.115, 0.20), (-0.145, 0.40), (-0.09, 0.47), (0.0, 0.52), (0.09, 0.47), (0.145, 0.40), (0.115, 0.20), (0.10, 0.0)],
    "front": [(-0.12, 0.0), (-0.10, 0.20), (-0.135, 0.36), (-0.09, 0.43), (-0.105, 0.55), (-0.02, 0.58), (0.03, 0.47), (0.10, 0.45), (0.10, 0.0)],
    "skirt": [(-0.22, 0.0), (-0.07, 0.56), (0.07, 0.56), (0.22, 0.0), (0.10, -0.022), (0.0, -0.028), (-0.10, -0.022)],
    "collar": [(-0.17, 0.04), (-0.11, 0.0), (0.0, -0.02), (0.11, 0.0), (0.17, 0.04), (0.14, 0.13), (0.06, 0.09), (0.0, 0.08), (-0.06, 0.09),
        (-0.14, 0.13)],
}


def pattern(kind, seed=0, size=1.0):
    """A paper pattern hanging from its hole, a stitch line drawn round inside its edge and an arrow for the thread's way."""
    s = Shape("pattern-" + kind, seed)
    paper, pen = add("pattern-paper", "#eed9ae", "#a98c78"), add("pattern-pen", "#8a5b4a", "#5a3a42")
    line = [(x * size, z * size) for x, z in PATTERNS[kind]]
    top = max(z for _, z in line) + 0.03
    line = [(x, z - top) for x, z in rounded(line, 0.0, 0.012)]
    s.part(0.0, smooth=False)
    front, behind = s.add([(x, -0.003, z) for x, z in line]), s.add([(x, 0.003, z) for x, z in line])
    s.face(front, paper)
    s.face(behind[::-1], paper)
    s.bridge(behind, front, paper)
    cx, cz = sum(x for x, _ in line) / len(line), sum(z for _, z in line) / len(line)
    inner = [(cx + (x - cx) * 0.86, cz + (z - cz) * 0.90) for x, z in line]
    runs = [(a, b) for a, b in zip(inner, inner[1:] + inner[:1])]
    for (x0, z0), (x1, z1) in runs:
        n = max(1, round(math.hypot(x1 - x0, z1 - z0) / 0.026))
        for k in range(n):
            a, b = (k + 0.15) / n, (k + 0.70) / n
            tube(s, [(x0 + (x1 - x0) * a, -0.0045, z0 + (z1 - z0) * a), (x0 + (x1 - x0) * b, -0.0045, z0 + (z1 - z0) * b)], 0.0022, 4, pen, 2,
                tint=0.0)
    for a, b in (((0, 0.10), (0, -0.10)), ((-0.02, 0.07), (0, 0.10)), ((0.02, 0.07), (0, 0.10))):
        tube(s, [(cx + a[0] * size, -0.0045, cz + a[1] * size), (cx + b[0] * size, -0.0045, cz + b[1] * size)], 0.0022, 4, pen, 2, tint=0.0)
    tube(s, [(cx * 0.4, 0, -0.03), (0, 0, 0.0)], 0.0025, 5, M.rope, 2, tint=0.0)
    return s


def shears(size=0.24):
    """A cutter's shears lying closed along x, on z 0."""
    s = Shape("shears", 1)
    for side in (-1, 1):
        blade = [(0.02, 0.006 * side), (0.12, 0.012 * side), (0.24, 0.0), (0.12, -0.006 * side), (0.02, -0.010 * side)]
        ids = [s.add([(x * size / 0.24, y * size / 0.24, z + 0.004 * side) for x, y in blade]) for z in (0.008, 0.013)]
        s.part(0.0, smooth=False)
        s.face(ids[1] if side < 0 else ids[1][::-1], M.steel)
        s.bridge(ids[0], ids[1], M.steel)
        ring = [Vector((-0.075 + 0.036 * math.cos(a), side * 0.026 + 0.020 * math.sin(a), 0.010)) * (size / 0.24) for a in
            (2 * math.pi * k / 20 for k in range(21))]
        s.part(0.0, smooth=True)
        sweep(s, ring, Z, lambda i: oval(0.0055, 0.0045, 7), mat=M["iron-dark"])
        tube(s, [Vector((-0.042, side * 0.018, 0.010)) * (size / 0.24), Vector((0.02, 0, 0.010)) * (size / 0.24)], 0.006, 7, M["iron-dark"], 2,
            tint=0.0)
    return s


def iron(size=1.0):
    """A pressing iron on its sole: a wedge of iron, a wooden grip on two posts."""
    s = Shape("pressing-iron", 1)
    outline = lambda k: [(-0.075 * k, -0.045 * k), (0.02, -0.045 * k), (0.105 * k, 0.0), (0.02, 0.045 * k),
        (-0.075 * k, 0.045 * k)]           # noqa: E731
    rows = [s.add([(x * size, y * size, z * size) for x, y in outline(k)]) for k, z in ((1.0, 0.0), (1.0, 0.022), (0.86, 0.045))]
    s.part(0.0, smooth=False)
    for a, b in zip(rows, rows[1:]):
        s.bridge(a, b, M.iron)
    s.face(rows[-1], M.iron)
    for x in (-0.045, 0.045):
        tube(s, [(x * size, 0, 0.044 * size), (x * size, 0, 0.088 * size)], 0.006 * size, 7, M["iron-dark"], 2, tint=0.0)
    tube(s, [(-0.066 * size, 0, 0.092 * size), (0.064 * size, 0, 0.092 * size)], 0.013 * size, 10, M.wood, 2, tint=0.0)
    return s


def hat_box(index, light, r=0.16, high=0.17, seed=0):
    s = Shape("hat-box", seed)
    mat, _ = cloth(index, light)
    lid, _ = cloth(index + 5, 0.1)
    lathe(s, [(r, 0.0), (r, high * 0.78)], None, 34, mat, tint=0.0)
    lathe(s, [(r + 0.008, high * 0.72), (r + 0.008, high), (r, high + 0.006), (0.0, high + 0.008)], None, 34, lid, tint=0.0)
    s.part(0.0, smooth=True)
    for q in (0, 90):
        a = math.radians(q + 20 * seed)
        tube(s, [(-r * 1.06 * math.cos(a), -r * 1.06 * math.sin(a), high * 0.5), (-r * 0.9 * math.cos(a), -r * 0.9 * math.sin(a), high + 0.012),
            (r * 0.9 * math.cos(a), r * 0.9 * math.sin(a), high + 0.012), (r * 1.06 * math.cos(a), r * 1.06 * math.sin(a),
                high * 0.5)], 0.004, 6, M.trim, 20,
            tint=0.0)
    return s


def scraps(count, seed=0, spread=0.10):
    """A heap of cuttings: small bent pieces of every colour."""
    s = Shape("scraps", seed)
    for i in range(count):
        a, r = 2.399 * i, spread * math.sqrt((i + 0.5) / count)
        c = Vector((r * math.cos(a), r * math.sin(a), 0.055 * (1 - (r / spread) ** 2) + s.rng.uniform(0, 0.02)))
        mat, _ = cloth(s.rng.uniform(0, 12), s.rng.choice((0.0, 0.0, 0.35)))
        u = Vector((s.r(1), s.r(1), s.r(0.5))).normalized() * s.rng.uniform(0.020, 0.042)
        v = u.cross(Vector((s.r(0.4), s.r(0.4), 1))).normalized() * s.rng.uniform(0.016, 0.034)
        s.part(0.0, smooth=True, line=i % 3 == 0)
        rows = [s.add([c + u * x + v * y + Z * (0.010 * (1 - x * x) + 0.006 * y) for y in (-1, 1)]) for x in (-1, -0.3, 0.4, 1)]
        for p, q in zip(rows, rows[1:]):
            s.face([p[0], q[0], q[1], p[1]], mat)
            s.face([p[0], p[1], q[1], q[0]], mat)
    return s


def chair(seat=0.45):
    """A chair of turned wood, its back to +y."""
    s = Shape("chair", 1)
    for x in (-0.19, 0.19):
        tube(s, [(x, -0.17, 0), (x, -0.17, seat)], 0.019, 10, M.wood, 2, tint=0.0)
        tube(s, [(x, 0.20, 0), (x, 0.17, seat), (x * 1.05, 0.215, seat + 0.50)], 0.019, 10, M.wood, 12, tint=0.0)
        ellipsoid(s, (x * 1.05, 0.216, seat + 0.51), X * 0.026, Y * 0.026, Z * 0.026, M.wood, 12, 8)
        tube(s, [(x, -0.17, 0.17), (x, 0.185, 0.17)], 0.012, 8, M.wood, 2, tint=0.0)
    for y, z in ((-0.17, 0.22), (0.185, 0.22)):
        tube(s, [(-0.19, y, z), (0.19, y, z)], 0.012, 8, M.wood, 2, tint=0.0)
    block(s, (0, 0.0, seat + 0.008), (0.45, 0.42, 0.035), mat=M.wood, bevel=0.010, tint=0.04)
    for z in (seat + 0.20, seat + 0.32, seat + 0.44):
        y = 0.185 + 0.055 * (z - seat) / 0.5
        timber(s, (-0.19, y, z), (0.19, y, z), 0.016, 0.055, mat=M.wood, bevel=0.005, tint=0.0)
    return s


def open_shears(size=0.34, open_=24):
    """A cutter's great shears, open, in the plane of x and y, their pivot at the origin: the blades along +x, the bows along -x."""
    s = Shape("open-shears", 1)
    k = size / 0.34
    for side in (-1, 1):
        m = Matrix.Rotation(math.radians(side * open_ / 2), 4, "Z") @ Matrix.Translation((0, 0, 0.0028 * side * k))
        blade = [(-0.030, -0.013), (0.020, -0.015), (0.100, -0.012), (0.185, 0.0), (0.100, 0.004), (0.020, 0.010), (-0.030, 0.011)]
        s.part(0.0, smooth=False)
        rings = [s.add([m @ Vector((x * k, y * k * side, z * k)) for x, y in blade]) for z in (-0.0024, 0.0024)]
        for ring in rings:
            s.face(ring, M.steel)
        s.bridge(rings[0], rings[1], M.steel)
        bow = [m @ (Vector((-0.115 + 0.040 * math.cos(a), -side * 0.030 + 0.027 * math.sin(a), 0)) * k) for a in
            (2 * math.pi * i / 24 for i in range(25))]
        s.part(0.0, smooth=True)
        sweep(s, bow, Z, lambda i: oval(0.0068 * k, 0.0060 * k, 8), mat=M["iron-dark"])
        tube(s, [m @ (Vector((-0.078, -side * 0.018, 0)) * k), m @ (Vector((-0.020, 0, 0)) * k)], 0.0085 * k, 8, M["iron-dark"], 3, tint=0.0)
    ellipsoid(s, (0, 0, 0), X * 0.010 * k, Y * 0.010 * k, Z * 0.009 * k, M.brass, 12, 7)
    return s
