# The ingredients (GM6 step C5), the samples: a herb, a berry, a mineral, a piece of a monster, and a liquid. Each is the thing
# its name and text say, whole, as it was found: never in a flask, so that none is taken for a potion (a liquid lies in an open
# clay bowl). What is rare has its own light; there is no finish as the flasks have it, since nobody made these.
import math

from mathutils import Matrix, Vector

import kit as W
from kit import Puffed, Thing, bright, disc, glint, lay, lerp, mix, shade, star, stroke

K = W.K
SCALE = 0.05
RARITY = {"meadowmint": 0, "redcap-berry": 0, "imp-horn": 1, "troll-blood": 1, "old-growth-amber": 2}
POSES = {"meadowmint": {"yaw": 0, "pitch": 8}, "redcap-berry": {"yaw": 0, "pitch": 12}, "imp-horn": {"yaw": 0, "pitch": 6},
         "troll-blood": {"yaw": 0, "pitch": 26}, "old-growth-amber": {"yaw": 0, "pitch": 10}}


def leaf(im, marks, base, along, up, length, width, mat="leaf", vein="vein", droop=0.6, fold=0.22, teeth=9, bite=0.13, full=0.42):
    """A toothed leaf from its foot `base`, growing `along`, its upper face toward `up`; it bends down toward its tip, its
    halves folded up from the middle rib. `full`: how far along it is widest."""
    base, t = Vector(base), Vector(along).normalized()
    n = (Vector(up) - Vector(up).dot(t) * t).normalized()
    s = t.cross(n)
    steps = teeth * 4
    middle, rows = [], []
    p = base.copy()
    for i in range(steps + 1):
        u = i / steps
        turn = droop * u
        d = t * math.cos(turn) - n * math.sin(turn)
        up_here = n * math.cos(turn) + t * math.sin(turn)
        if i:
            p = p + d * (length / steps)
        x = u ** (math.log(0.5) / math.log(full))          # its widest at `full`
        w = width * math.sin(math.pi * min(max(x, 0.0), 1.0)) ** 0.82
        tooth = 1 - bite * (((u * teeth) % 1.0) if 0.06 < u < 0.97 else 0.5)
        w *= tooth
        middle.append((p.copy(), up_here))
        rows.append([p + s * (w * k) + up_here * (fold * w * abs(k) ** 1.4) for k in (-1, -0.55, 0, 0.55, 1)])
    made = [im.add(row) for row in rows]
    for a, b in zip(made, made[1:]):
        for k in range(4):
            im.face((a[k], a[k + 1], b[k + 1], b[k]), mat)
    # The middle rib and its side veins, painted just over the upper face.
    lift = 0.012

    def strip(points, wide):
        a = marks.add([q + s * wide * (1 - i / len(points)) for i, q in enumerate(points)])
        b = marks.add([q - s * wide * (1 - i / len(points)) for i, q in enumerate(points)])
        for i in range(len(points) - 1):
            marks.face((a[i], a[i + 1], b[i + 1], b[i]), vein)
    strip([q + h * (lift + 0.01) for q, h in middle[1:-3]], width * 0.055)
    for i in range(teeth // 2 + 1, steps - teeth, 5):
        for side in (0, 1):
            root, tip = rows[i][2], rows[min(i + 4, steps)][0 if side == 0 else 4]
            h = middle[i][1]
            a, b = root + h * (lift + 0.004), root.lerp(tip, 0.72) + h * (lift + 0.02)
            q = marks.add([a + t * width * 0.035, a - t * width * 0.035, b])
            marks.face(tuple(q), vein)
    im.faced = marks.faced = True


def meadowmint():
    t = Thing("meadowmint", SCALE)
    tone = t.tones.tone
    tone("leaf", "#5cc272", "#2b8268")
    tone("leaf.young", "#93dc7c", "#4aa468")
    tone("stem", "#7fae5a", "#4c7a50")
    tone("twine", "#d9bd8c", "#a07c54")
    t.tones.flat("vein", "#b4ecb0")
    tone("flower", "#c9a6ec", "#8d6cc4")
    leaves, marks, stems, tie = t.piece(sharp=70), t.marks(), t.piece(), t.piece()
    # Three sprigs from one knot, fanned out; on each the leaves stand in pairs, each pair across the one below, smaller upward.
    for turn, tall, near, order in ((-50, 1.42, 0.10, 0), (52, 1.38, 0.06, 1), (1, 1.62, -0.10, 0)):
        a = math.radians(turn)
        line = [Vector((math.sin(a * (0.35 + 0.65 * u)) * tall * u, near * (1 + u), 0.32 + math.cos(a * (0.35 + 0.65 * u)) * tall * u)) for u in (k / 12 for k in range(13))]
        K.tube(stems, [Vector((-0.10 * math.sin(a), near * 0.4, -0.22))] + line, [0.055] + [lerp(0.055, 0.028, k / 12) for k in range(13)], seg=8, mat="stem")
        for pair, (u, size) in enumerate(((0.34, 1.02), (0.64, 0.84), (0.88, 0.60))):
            p = line[round(u * 12)]
            t_up = (line[min(round(u * 12) + 1, 12)] - line[round(u * 12) - 1]).normalized()
            side = Vector((t_up.z, 0, -t_up.x))
            for s in (-1, 1):
                if (pair + order) % 2 == 0:
                    along, up, long = side * s + t_up * 0.42 + Vector((0, -0.12, 0)), Vector((0, -1, 0.55)), size
                else:
                    along, up, long = side * s * 0.72 + t_up * 0.62 + Vector((0, -0.55, 0)), Vector((-s * 0.1, -0.9, 0.6)), size * 0.86
                leaf(leaves, marks, p, along, up, long, long * 0.40, "leaf" if pair < 2 else "leaf.young", droop=0.55)
        top = line[-1]
        for k in range(4):                                  # the young leaves at the tip, about the flower
            b = math.radians(-60 + 40 * k)
            leaf(leaves, marks, top - Vector((0, 0, 0.03)), (math.sin(b + a) * 0.9, -0.35, math.cos(b + a)), (0, -1, 0.3), 0.40, 0.15, "leaf.young", droop=0.3, teeth=5)
    for z in (0.0, 0.09, 0.18):
        K.torus(tie, 0.155, 0.05, "twine", seg=20, around=8, matrix=Matrix.Translation((0, 0.02, z + 0.02)))
    K.tube(tie, [(0.08, -0.13, 0.1), (0.24, -0.22, 0.02), (0.30, -0.24, -0.20)], [0.035, 0.035, 0.026], seg=8, mat="twine")
    K.tube(tie, [(0.04, -0.14, 0.1), (0.08, -0.25, -0.02), (0.02, -0.26, -0.24)], [0.035, 0.035, 0.026], seg=8, mat="twine")
    return t


def redcap_berry():
    t = Thing("redcap-berry", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("berry", "#e8323e", "#9c1c48", band=0.26)
    tone("cap", "#8c2440", "#561638")
    tone("leaf", "#5fae58", "#2e7a5c")
    tone("stem", "#8a7a48", "#5a5040")
    flat("vein", "#a9dc94")
    flat("glint", "#fff2ea")
    flat("glow.low", "#ff8a78")
    berries, caps, leaves, stems, marks = t.piece(), t.piece(sharp=50), t.piece(sharp=70), t.piece(), t.marks()
    knot = Vector((0.06, 0.10, 1.62))
    for (x, y, z, r), lean in (((-0.62, -0.10, 0.56, 0.56), 10), ((0.58, -0.22, 0.50, 0.52), -14), ((0.02, 0.34, 0.92, 0.50), 0)):
        c = Vector((x, y, z))
        # A round berry, a little deeper than wide, drawn in where its stalk goes in.
        axis = Matrix.Translation(c) @ Matrix.Rotation(math.radians(lean), 4, "Y")
        profile = []
        for k in range(25):
            a = math.pi * k / 24
            rr, zz = math.sin(a) * r, -math.cos(a) * r * 1.02
            if a > 2.4:
                zz -= (a - 2.4) ** 2 * 0.42 * r
            profile.append((rr if 0 < k < 24 else 0.0, zz))
        K.lathe(berries, profile, seg=40, mat="berry", axis_matrix=axis)
        # Its red cap: five pointed sepals lying over the top, dark, the tips curling up.
        for k in range(6):
            a = 2 * math.pi * k / 6 + 0.35 + x
            rows = []
            for i in range(9):
                u = i / 8
                b = lerp(0.12, 0.92, u)
                rad = r * (1.02 + 0.10 * u ** 3)
                w = 0.26 * r * math.sin(math.pi * min(u * 0.80 + 0.22, 1.0)) ** 0.8
                mid = Vector((math.sin(b) * math.cos(a) * rad, math.sin(b) * math.sin(a) * rad, math.cos(b) * rad * 0.96))
                across = Vector((-math.sin(a), math.cos(a), 0))
                rows.append(caps.add([axis @ (mid + across * w * s + Vector((0, 0, 0.02))) for s in (-1, 0, 1)]))
            for p, q in zip(rows, rows[1:]):
                for i in range(2):
                    caps.face((p[i], p[i + 1], q[i + 1], q[i]), "cap")
        crown = axis @ Vector((0, 0, r * 0.88))
        K.tube(stems, [crown, crown.lerp(knot, 0.45) + Vector((x * 0.14, 0, 0.10)), knot], [0.055, 0.045, 0.05], seg=8, mat="stem")

        def on(a, h, out=1.012):
            a, h = math.radians(a), math.radians(h)
            return c + Vector((math.cos(h) * math.sin(a), -math.cos(h) * math.cos(a), math.sin(h) * 1.02)) * r * out
        # Its glints: a bent window and a dot, and the light that gathers low on the other side.
        for spots, mat in ((([(-58, 6), (-55, 20), (-47, 31), (-36, 37)], 9), "glint"), (([(-59, -9), (-58, -3)], 7), "glint"), (([(10, -52), (30, -44), (45, -30), (53, -14)], 7), "glow.low")):
            line, wide = spots
            line = K.curve_points(line, 9)
            out = K.ribbon_outline(line, [wide / 2 * math.sin(math.pi * min(max(i / 8, 0.08), 0.92)) ** 0.6 for i in range(9)])
            points, faces = W.sheet([out], 12)
            ids = marks.add([on(px, pz) for px, pz in points])
            for f in faces:
                a, b, d = (marks.v[ids[i]] for i in f)
                turn = (b - a).cross(d - a).dot((a - c)) > 0
                marks.face([ids[i] for i in (f if turn else f[::-1])], mat)
    marks.faced = True
    K.tube(stems, [knot + Vector((0, 0, -0.03)), knot + Vector((0.03, 0, 0.16)), knot + Vector((0.12, 0.02, 0.36))], [0.07, 0.065, 0.085], seg=10, mat="stem")
    for along, up, long in (((-1.0, -0.20, 0.22), (0.1, -0.75, 0.8), 1.12), ((1.0, -0.25, 0.12), (-0.1, -0.75, 0.8), 1.06), ((0.35, 0.5, 0.8), (0, -1, 0.4), 0.62)):
        leaf(leaves, marks, knot, along, up, long, long * 0.40, droop=0.75, teeth=8)
    return t


def imp_horn():
    t = Thing("imp-horn", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    # From burnt black at the root to the live red of its point: light against dark along its length.
    ramp = ["#4c3340", "#5c3442", "#743844", "#94403f", "#bb4f3a", "#e0703a", "#f6a052"]
    for k, c in enumerate(ramp):
        tone(f"horn.{k}", c, shade(c, 0.58), shine=(bright(c, 0.55), 0.34, 0.75))
    tone("bone", "#ecd9b4", "#b7937c")
    tone("core", "#ff9a3c", "#e0552c", glow=("#ff7a2c", 0.55))
    flat("ember", "#ffc05a", glow=("#ff8a2c", 0.7))
    tone("smoke", "#d8d2a0", "#a9a27c")
    im, inner, marks = t.piece(sharp=26), t.piece(), t.marks()
    # A small horn that curls once and a half in on itself, thick at the root, ringed.
    count = 132
    line, wide = [], []
    for k in range(count + 1):
        u = k / count
        a = math.radians(lerp(-62, 392, u ** 0.92))
        far = lerp(1.04, 0.16, u ** 0.80)
        line.append(Vector((-math.cos(a) * far * 1.10, -0.52 * u ** 1.3, math.sin(a) * far + 0.95)))
        ring = (u ** 0.86 * 14) % 1.0
        swell = 1.0 + (0.17 * (1 - ring) ** 1.3 if u < 0.86 else 0.0)
        wide.append(max(lerp(0.40, 0.03, u ** 0.86) * swell, 0.012))
    rings = []
    for i, p in enumerate(line):
        d = (line[min(i + 1, count)] - line[max(i - 1, 0)]).normalized()
        a = (Vector((0, 1, 0)) - d * d.y).normalized()
        b = d.cross(a)
        rings.append(im.add([p + (a * math.cos(2 * math.pi * k / 22) + b * math.sin(2 * math.pi * k / 22)) * wide[i] for k in range(22)]))
    for i in range(count):
        im.bridge(rings[i], rings[i + 1], f"horn.{min(int(int((i / count) ** 0.86 * 14) / 2), 6)}")
    im.fan(rings[-1], line[-1], "horn.6")
    # Where it broke off: a ragged rim of bone, and the fire that still sits in it.
    root, d = line[0], (line[0] - line[2]).normalized()
    a = Vector((0, 1, 0))
    b = d.cross(a)

    def at(angle, r, out):
        return root + (a * math.cos(angle) + b * math.sin(angle)) * r + d * out
    ragged = [0.10 + 0.07 * math.sin(k * 2.3) + 0.05 * math.sin(k * 5.1) for k in range(22)]
    outer = inner.add([at(2 * math.pi * k / 22, wide[0] * 1.03, -0.02) for k in range(22)])
    rim = inner.add([at(2 * math.pi * k / 22, wide[0] * 0.92, ragged[k]) for k in range(22)])
    lip = inner.add([at(2 * math.pi * k / 22, wide[0] * 0.66, ragged[k] * 0.7) for k in range(22)])
    deep = inner.add([at(2 * math.pi * k / 22, wide[0] * 0.58, -0.10) for k in range(22)])
    inner.bridge(outer, rim, "bone")
    inner.bridge(rim, lip, "bone")
    inner.bridge(lip, deep, "core")
    inner.fan(deep, at(0, 0, -0.10), "core")
    # Sparks off it.
    for x, z, r in ((-0.86, -0.36, 0.075), (-0.62, -0.60, 0.050), (-1.02, -0.62, 0.038), (-0.34, -0.50, 0.036)):
        points, faces = W.sheet([star(x, z + 0.42, r, inner=0.45)], 1)
        ids = marks.add([Vector((px, -0.30, pz)) for px, pz in points])
        for f in faces:
            marks.face([ids[i] for i in f], "ember")
    return t


def old_growth_amber():
    t = Thing("old-growth-amber", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("amber.far", "#ffb42e", "#e07a1c", band=0.5, glow=("#ff9a1e", 0.20))
    tone("amber.deep", "#d9691a", "#b14a1e")
    tone("bark", "#8c6248", "#583c40")
    tone("bark.pale", "#b08a62", "#7a5a50")
    tone("moss", "#86b852", "#4a8454")
    flat("glint", "#fff6d4")
    flat("light", "#ffd873")
    tone("body", "#5a2c22", "#38202a")
    tone("wing", "#ffe9b0", "#f2b860")
    tone("alive", "#d8ff6a", "#a8e83e", glow=("#b8ff3a", 1.0))
    flat("vein", "#d98a3a")

    def reach(d):
        a, h = math.atan2(d.x, -d.y), math.asin(max(-1.0, min(1.0, d.z)))
        r = 1.0 + 0.09 * math.sin(2 * a + 0.7) * math.cos(h) + 0.07 * math.sin(3 * h + 0.9 + a) + 0.05 * math.sin(4 * a - 2 * h) * math.cos(h)
        # Longer than high, its back flatter.
        return r / math.sqrt((d.x / 1.26) ** 2 + (d.y / 0.74) ** 2 + (d.z / 0.92) ** 2)
    lump = Puffed(reach, centre=(0, 1.0), rings=44, seg=72)
    shell = t.far_side()
    lump.skin(shell, "amber.far")
    marks = t.marks()
    glint(marks, lump, "glint", 116, 166, 0.80, 0.060, lift=0.006)
    glint(marks, lump, "glint", 174, 183, 0.80, 0.045, lift=0.006)
    glint(marks, lump, "light", -62, -12, 0.80, 0.075, lift=0.006)
    # Bubbles and an old flow in it.
    for x, z, r in ((0.78, 1.38, 0.060), (0.60, 1.56, 0.036), (-0.74, 0.70, 0.045), (0.92, 1.14, 0.030)):
        lay(marks, lump, [disc(x, z, r, 14)], "light", lift=-0.10)
    # The firefly that is still alive in it: its light is the one thing that shines.
    fly, wings = t.piece(), t.piece(sharp=70)
    m = Matrix.Translation((0.02, -0.16, 0.98)) @ Matrix.Rotation(math.radians(-24), 4, "Y")

    def egg(z, r, long, mat, seg=20):
        K.lathe(fly, [(math.sin(math.pi * k / 12) * r if 0 < k < 12 else 0.0, z - math.cos(math.pi * k / 12) * long) for k in range(13)], seg=seg, mat=mat, axis_matrix=m)
    egg(-0.30, 0.185, 0.27, "alive")
    egg(0.02, 0.185, 0.19, "body")
    egg(0.26, 0.13, 0.12, "body")
    for s in (-1, 1):
        for spread, long, wide, y in ((62, 0.74, 0.21, -0.02), (104, 0.54, 0.16, 0.03)):
            a = math.radians(spread)
            root = Vector((s * 0.08, y - 0.08, 0.06))
            d = Vector((s * math.sin(a), -0.10, math.cos(a)))
            across = Vector((s * math.cos(a), 0, -math.sin(a)))
            line = [root + d * long * u for u in (k / 12 for k in range(13))]
            left = wings.add([m @ (p + across * wide * math.sin(math.pi * (k / 12) ** 0.7) ** 0.8) for k, p in enumerate(line)])
            right = wings.add([m @ (p - across * wide * 0.55 * math.sin(math.pi * (k / 12) ** 0.7) ** 0.8) for k, p in enumerate(line)])
            for i in range(12):
                wings.face((left[i], left[i + 1], right[i + 1], right[i]), "wing")
        K.tube(fly, [m @ Vector((s * 0.05, -0.02, 0.35)), m @ Vector((s * 0.12, -0.05, 0.50)), m @ Vector((s * 0.24, -0.06, 0.56))], [0.022, 0.018, 0.022], seg=6, mat="body")
        for z in (0.10, -0.02, -0.12):
            K.tube(fly, [m @ Vector((s * 0.12, -0.12, z)), m @ Vector((s * 0.30, -0.22, z - 0.05)), m @ Vector((s * 0.36, -0.20, z - 0.18))], [0.020, 0.018, 0.012], seg=6, mat="body")
    # The bark it grew on: a slab under it, with a little moss.
    bark = t.piece(sharp=30)
    rings = []
    for k in range(15):
        u = k / 14
        x = lerp(-1.24, 1.20, u)
        swell = math.sin(math.pi * min(max(u, 0.05), 0.95)) ** 0.42
        ring = []
        for i in range(18):
            a = 2 * math.pi * i / 18
            r = 1 + 0.11 * math.sin(5 * a + k * 0.9) + 0.07 * math.sin(3 * a - k * 1.7)
            ring.append(Vector((x + 0.05 * math.sin(3 * a), math.cos(a) * 0.62 * swell * r, 0.12 + 0.16 * math.sin(math.pi * u + 2.6) * 0.5 + math.sin(a) * 0.24 * swell * r)))
        rings.append(ring)
    K.loft(bark, rings, mat="bark", cap_start="bark.pale", cap_end="bark.pale")
    ridges = t.piece()
    for x0, x1, y, z in ((-0.95, -0.1, -0.60, 0.20), (-0.55, 0.62, -0.66, 0.06), (0.2, 1.0, -0.58, 0.22)):
        K.tube(ridges, [(lerp(x0, x1, k / 6), y - 0.02 * math.sin(k), z + 0.025 * math.sin(k * 2.0)) for k in range(7)], [0.012, 0.05, 0.06, 0.05, 0.055, 0.045, 0.012], seg=8, mat="bark.pale")
    moss = t.piece()
    for x, y, z, r in ((-1.02, -0.34, 0.32, 0.15), (-0.86, -0.46, 0.30, 0.13), (-1.10, -0.20, 0.22, 0.12), (0.98, -0.36, 0.30, 0.13), (1.10, -0.24, 0.22, 0.10)):
        K.bead(moss, (x, y, z), r, "moss", seg=14)
    return t


def troll_blood():
    t = Thing("troll-blood", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("clay", "#b98662", "#7c5150")
    tone("clay.dark", "#8a5a4a", "#583a42")
    tone("clay.in", "#a3745a", "#6e4a4c")
    tone("blood", "#338054", "#1a5048", band=0.26, shine=("#d6ffd0", 0.22, 0.6))
    tone("blood.top", "#3d9462", "#246650")
    flat("blood.light", "#9ae08c")
    bowl, paint, blood, marks = t.piece(sharp=40), t.piece(sharp=60), t.piece(), t.marks()
    # An open bowl, thumbed out of clay.
    K.lathe(bowl, [(0.0, 0.0), (0.62, 0.0), (0.66, 0.06), (0.60, 0.12), (0.98, 0.34), (1.24, 0.66), (1.30, 0.86), (1.24, 0.90), (1.16, 0.84), (1.12, 0.74), (0.0, 0.66)], seg=48, mat="clay")
    for k in range(16):                                    # a painted band of teeth round it
        a = 2 * math.pi * k / 16
        da = math.pi / 16 * 0.86

        def on(b, z):
            r = lerp(0.98, 1.24, (z - 0.34) / 0.32) + 0.012
            return Vector((math.cos(b) * r, math.sin(b) * r, z))
        ids = marks.add([on(a - da, 0.60), on(a, 0.61), on(a + da, 0.60), on(a, 0.40)])
        marks.face((ids[0], ids[3], ids[2], ids[1]), "clay.dark")
    K.lathe(blood, [(0.0, 0.93), (0.60, 0.925), (1.00, 0.90), (1.19, 0.865)], seg=48, mat="blood.top")
    # It is thick: it hangs over the lip, and closes what was cut: a cross of new skin rises in it.
    for a, long, r in ((-116, 0.66, 0.110), (-107, 0.40, 0.085), (-64, 0.50, 0.095)):
        c, s = math.cos(math.radians(a)), math.sin(math.radians(a))
        line = K.curve_points([(0.96, 0.76), (1.12, 0.82), (1.26, 0.865), (1.35, 0.79), (1.34 - 0.16 * long, 0.84 - long * 0.6), (1.32 - 0.40 * long, 0.84 - long)], 16)
        K.tube(blood, [(c * q, s * q, z) for q, z in line], [r * (1.15 - 0.35 * math.sin(math.pi * k / 15)) for k in range(16)], seg=12, mat="blood")
        K.bead(blood, (c * line[-1][0], s * line[-1][0], line[-1][1]), r * 1.18, "blood", seg=14)
    for x, y, r in ((-0.36, 0.10, 0.20), (0.30, -0.26, 0.15), (0.46, 0.26, 0.12), (-0.62, -0.28, 0.10)):
        K.lathe(blood, [(r * math.cos(b), 0.91 + r * 0.8 * math.sin(b)) for b in (math.pi / 2 * k / 6 for k in range(6))] + [(0.0, 0.91 + r * 0.8)], seg=20, mat="blood", axis_matrix=Matrix.Translation((x, y, 0)))
    for x0, y0, x1, y1 in ((-0.95, -0.30, -0.30, -0.62), (0.20, 0.55, 0.80, 0.42)):
        line = [(lerp(x0, x1, k / 8), lerp(y0, y1, k / 8) - 0.10 * math.sin(math.pi * k / 8)) for k in range(9)]
        out = stroke(line, 0.030)
        points, faces = W.sheet([out], 0.2)
        ids = marks.add([Vector((x, y, 0.935)) for x, y in points])
        for f in faces:
            marks.face([ids[i] for i in f], "blood.light")
    return t


MAKERS = {"meadowmint": meadowmint, "redcap-berry": redcap_berry, "imp-horn": imp_horn, "old-growth-amber": old_growth_amber, "troll-blood": troll_blood}
NAMES = list(MAKERS)


def make(name):
    return MAKERS[name]()
