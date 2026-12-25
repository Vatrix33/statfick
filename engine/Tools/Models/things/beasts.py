# Ingredients that come from beasts, giants and the dead (GM6 step C5): feathers, scales, a fang, fat, marrow, blood, venom, ashes.
import math
import random

from mathutils import Matrix, Vector

import growths as G
import kit as W
from flesh import Flesh
from growths import On, bent, blade, zig
from kit import Thing, lerp, stroke

K = W.K
SCALE = 0.05


def griffon_down():
    t = Thing("griffon-down", SCALE)
    tone = t.tones.tone
    tone("down", "#fff4dc", "#d2b9b8")
    tone("down.gold", "#f0c274", "#b98264")
    tone("fluff", "#fffaf0", "#d8c4ca")
    tone("quill", "#d8a878", "#977068")
    vane, fluff, quill = t.piece(sharp=70), t.piece(sharp=70), t.piece()

    def feather(points, wide, barbs, long, y):
        """A breast feather: short, broad and bent, its lower half all loose wisps, where a flight feather is bare."""
        line = [p + Vector((0, y, 0)) for p in bent(points, 31)]
        G.feather(vane, None, line, wide, lambda u: "down.gold" if u > 0.84 else "down", quill, cuts=((0.62, 1, 0.8), (0.74, -1, 0.7)), full=0.62, thick=0.050, bend=0.10)
        for k in range(barbs):
            u = lerp(0.10, 0.50, k / (barbs - 1))
            i = round(u * 30)
            d = (line[i + 1] - line[i - 1]).normalized()
            o = Vector((d.z, 0, -d.x))
            for s in (-1, 1):
                far = long * (0.62 + 0.38 * math.sin(math.pi * (0.2 + 0.7 * k / (barbs - 1)))) * (1.12 if (k + (s > 0)) % 2 else 0.86)
                blade(fluff, line[i] + Vector((0, -0.05 - 0.004 * k, 0)), o * s + d * lerp(-0.25, 0.45, k / (barbs - 1)) + Vector((0, -0.10, 0)), (0, -1, 0), far, 0.066, "fluff",
                        droop=0.25, steps=7, full=0.55, power=0.6, side=-s * (0.95 if k % 2 else 1.5), across=(-1, 1))
    feather([(-0.62, 0, -0.42), (-0.42, 0, 0.36), (0.02, 0, 1.16), (0.78, 0, 1.72)], 0.66, 9, 0.88, 0.0)
    feather([(0.74, 0, -0.34), (0.86, 0, 0.0), (1.10, 0, 0.36), (1.50, 0, 0.58)], 0.28, 5, 0.36, -0.2)
    return t


def harpy_feather():
    t = Thing("harpy-feather", SCALE)
    tone = t.tones.tone
    tone("vane", "#a9714a", "#6a4450")
    tone("bar", "#5f3f48", "#3e2b3c")
    tone("tip", "#e8c48e", "#a98474")
    tone("quill", "#f0e0c0", "#ab9890")
    vane, quill = t.piece(sharp=70), t.piece()
    line = bent([(-1.38, 0, -0.02), (-0.60, 0, 0.62), (0.30, 0, 1.28), (1.30, 0, 1.86)], 37)
    # Barred dark and light as a hawk's, with splits where the wind has torn it.
    G.feather(vane, None, line, 0.50, lambda u: "tip" if u > 0.90 else "bar" if (u * 7.2) % 1.0 > 0.62 else "vane", quill,
            cuts=((0.40, 1, 0.75), (0.68, -1, 0.7), (0.54, -1, 0.45), (0.80, 1, 0.55)), full=0.50, thick=0.060)
    return t


def stormfeather():
    t = Thing("stormfeather", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("vane", "#7da7dc", "#40599c")
    tone("edge", "#eef6ff", "#a6bbe6", glow=("#bfe0ff", 0.18))
    tone("quill", "#fff2b0", "#d9b25a", glow=("#ffe26a", 0.45))
    flat("bolt", "#fff06a", glow=("#ffe23a", 0.8), airy=True)
    vane, quill, marks = t.piece(sharp=40), t.piece(), t.marks()
    # Stiff as a blade and shaped like one: its edge notched like a bolt's.
    line = bent([(1.42, 0, -0.18), (0.86, 0, 0.62), (-0.10, 0, 1.42), (-1.50, 0, 1.86)], 25)
    n = 24
    rows = []
    for i, p in enumerate(line):
        u = i / n
        d = (line[min(i + 1, n)] - line[max(i - 1, 0)]).normalized()
        o = Vector((d.z, 0, -d.x))
        v = max((u - 0.16) / 0.84, 0.0)
        w = 0.62 * math.sin(math.pi * v ** 1.2) ** 0.7 if 0 < v < 1 else 0.0
        saw = (v * 5.0) % 1.0
        left, right = w * (0.42 + 0.58 * (1 - saw)), w * 0.62
        rows.append(vane.add([p + o * left + d * left * 0.55, p + o * left * 0.70 + d * left * 0.38 + Vector((0, -0.02, 0)), p,
                p - o * right * 0.75 + d * right * 0.45 + Vector((0, 0.03, 0)), p - o * right + d * right * 0.6 + Vector((0, 0.05, 0))]))
    for i in range(4, n):
        a, b = rows[i], rows[i + 1]
        for k, mat in enumerate(("edge", "vane", "vane", "edge")):
            vane.face((a[k], a[k + 1], b[k + 1], b[k]), mat)
    vane.faced = True
    K.tube(quill, [p + Vector((0, -0.03, 0)) for p in line[:-1]], [lerp(0.075, 0.012, i / 23) for i in range(24)], seg=6, mat="quill")
    for points in ([(-0.86, 0.92), (-0.62, 0.66), (-0.78, 0.60), (-0.46, 0.18)], [(0.62, 1.70), (0.80, 1.42), (0.58, 1.40), (0.86, 1.02)], [(1.16, 1.30), (1.26, 1.08), (1.12, 1.06), (1.30, 0.80)]):
        G.facing(marks, [zig(points, 0.060)], "bolt", y=-0.3)
    return t


def wolf_fang():
    t = Thing("wolf-fang", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("fang", "#fbf3e2", "#bfa9a8")
    tone("root", "#d9b287", "#93695f")
    tone("gum", "#b5525a", "#77344a")
    flat("line", "#cdb3a4", airy=True)
    flat("light", "#ffffff", airy=True)
    im, marks = t.piece(sharp=60), t.marks()
    # One tooth, long and bent back, with the root it was drawn by.
    n, seg = 22, 24
    line = bent([(-0.98, 0.0, 1.72), (-0.52, 0, 1.66), (0.26, 0, 1.22), (0.74, 0, 0.46), (0.80, 0, -0.34)], n + 1)

    def wide(u):
        return 0.52 * (math.sin(math.pi / 2 * (0.22 + 0.78 * u / 0.42)) if u < 0.42 else max(1 - (u - 0.42) / 0.58, 0.0) ** 0.72)
    across = []
    for i in range(n + 1):
        d = (line[min(i + 1, n)] - line[max(i - 1, 0)]).normalized()
        across.append(Vector((d.z, 0, -d.x)))

    def at(i, a):
        """The skin at a step of the line; the steps bow, so that the gum's edge does: it stands higher in front."""
        i = min(max(i + 1.6 * math.sin(math.pi * i / n) * (0.4 + math.sin(a)), 0), n)
        k = min(int(i), n - 1)
        p, o, r = line[k].lerp(line[k + 1], i - k), across[k].lerp(across[k + 1], i - k), wide(i / n)
        return p + o * math.cos(a) * r + Vector((0, 1, 0)) * math.sin(a) * r * 0.80
    made = [im.add([at(i, 2 * math.pi * k / seg) for k in range(seg)]) for i in range(n)]
    im.cap(list(reversed(made[0])), "root")
    for i, (a, b) in enumerate(zip(made, made[1:])):
        im.bridge(a, b, "root" if i < 8 else "gum" if i < 10 else "fang")
    im.fan(made[-1], line[-1], "fang")
    for q, i0, i1, wide_, mat in ((0.36, 12, 18, 0.055, "line"), (0.08, 13, 17, 0.045, "line"), (-0.62, 11, 16, 0.050, "light")):
        row = [line[i] + across[i] * q * wide(i / n) for i in range(i0, i1 + 1, 2)]
        G.facing(marks, [stroke([(p.x, p.z) for p in row], wide_)], mat, y=-0.46)
    return t


def bear_fat():
    t = Thing("bear-fat", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("fat", "#fbeec4", "#cfae92", shine=("#ffffff", 0.40, 0.75))
    tone("cloth", "#8a5a44", "#583a46")
    tone("string", "#d8b070", "#94704e")
    tone("shaving", "#fff6d8", "#d8bca0")
    flat("paw", "#a8744e")
    fat, cloth, marks = t.piece(sharp=40), t.piece(sharp=40), t.marks()
    # Rendered and set in a mould, a bear's paw pressed into it; a curl is shaved off its top.
    outline = K.rounded([(-1.05, 0.04), (1.05, 0.04), (0.98, 1.26), (-0.98, 1.26)], 0.24, 4)
    m = Matrix.Rotation(math.radians(16), 4, "Z")
    im = K.IM("loaf")
    K.slab(im, outline, 0.95, 0.12, mat="fat")
    fat.merge(im, m)
    for x, z, r, q, turn in ((0.0, 0.46, 0.31, 0.72, 0.0), (-0.42, 0.78, 0.115, 1.35, 0.35), (-0.15, 0.95, 0.12, 1.4, 0.1), (0.15, 0.95, 0.12, 1.4, -0.1), (0.42, 0.78, 0.115, 1.35, -0.35)):
        ids = marks.add([m @ Vector((px, -0.488, pz)) for px, pz in W.disc(x, z, r, 18, squash=q, turn=turn)])
        marks.face(ids, "paw")
    for x, z, a in ((-0.52, 1.00, 0.4), (-0.18, 1.19, 0.1), (0.18, 1.19, -0.1), (0.52, 1.00, -0.4)):
        ids = marks.add([m @ Vector((x + u * math.cos(a) - w * math.sin(a), -0.488, z + u * math.sin(a) + w * math.cos(a))) for u, w in ((-0.035, -0.05), (0.035, -0.05), (0.0, 0.10))])
        marks.face(ids, "paw")
    marks.faced = True
    points = []
    for k in range(40):
        a = 2 * math.pi * k / 40
        r = 1.42 + 0.14 * math.cos(4 * a) + 0.05 * math.sin(7 * a)
        points.append(m @ Vector((math.cos(a) * r, math.sin(a) * r * 0.72, 0.0)))
    rim = cloth.add([p + Vector((0, 0, -0.02 + 0.10 * abs(math.sin(4 * 2 * math.pi * k / 40)))) for k, p in enumerate(points)])
    inner = cloth.add([Vector((p.x * 0.8, p.y * 0.8, 0.03)) for p in points])
    low = cloth.add([p * 0.97 + Vector((0, 0, -0.09)) for p in points])
    cloth.cap(inner, "cloth")
    cloth.bridge(rim, inner, "cloth")
    cloth.bridge(low, rim, "cloth")
    cloth.cap(list(reversed(low)), "cloth")
    # The curl.
    curl = [m @ Vector((0.34 + 0.06 * a + math.cos(a) * (0.24 - 0.030 * a), 0, 1.36 + math.sin(a) * (0.24 - 0.030 * a))) for a in (k * 0.62 - 1.6 for k in range(12))]
    a = fat.add([p + m @ Vector((0, -0.26, 0)) for p in curl])
    b = fat.add([p + m @ Vector((0, 0.26, 0)) for p in curl])
    c = fat.add([Vector((p.x * 0.985, p.y, p.z + 0.05)) + m @ Vector((0, -0.26, 0)) for p in curl])
    d = fat.add([Vector((p.x * 0.985, p.y, p.z + 0.05)) + m @ Vector((0, 0.26, 0)) for p in curl])
    for i in range(11):
        fat.face((a[i], a[i + 1], b[i + 1], b[i]), "shaving")
        fat.face((c[i + 1], c[i], d[i], d[i + 1]), "shaving")
        fat.face((a[i + 1], a[i], c[i], c[i + 1]), "shaving")
        fat.face((b[i], b[i + 1], d[i + 1], d[i]), "shaving")
    return t


def scute(im, outline, matrix, mats, bulge, thick=0.10, shares=(1.0, 0.94, 0.72, 0.46, 0.2), centre=(0.0, 0.0)):
    """A scale: a plate of any outline, bulging toward the viewer, in bands of colour from its rim inward. Its height at a share of the way out."""
    cx, cz = centre

    def ring(q, y):
        return [matrix @ Vector((cx + (x - cx) * q, y, cz + (z - cz) * q)) for x, z in outline]

    def high(q):
        return -bulge * (1 - q ** 2.2) - thick / 2
    im.cap(im.add(ring(0.94, thick / 2 - bulge * 0.4)[::-1]), mats[0])
    back = im.add(ring(1.0, thick / 2))
    first = im.add(ring(1.0, -thick / 2))
    im.bridge(back, first, mats[0])
    im.bridge(im.add(ring(0.94, thick / 2 - bulge * 0.4)), back, mats[0])
    last = first
    for i, q in enumerate(shares[1:]):
        now = im.add(ring(q, high(q)))
        im.bridge(last, now, mats[min(i, len(mats) - 1)])
        last = now
    im.cap(last, mats[-1])
    return high


def merfolk_scale():
    t = Thing("merfolk-scale", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("rim", "#3fb8c0", "#2b6f98")
    tone("mid", "#8fe0d4", "#5a9cc0")
    tone("heart", "#ffd6ea", "#b79ad0")
    tone("drop", "#d6f8ff", "#7cc4ec")
    flat("line", "#4aa0b8")
    flat("glint", "#ffffff", airy=True)
    scales, drops, marks = t.piece(sharp=50), t.piece(), t.marks()
    # Three in a strip, as they lay on the tail, each over the root of the next. Fan-shaped, with the rings of its years; pearly
    # in the middle.
    fan = []
    for k in range(29):
        a = math.radians(lerp(-8, 188, k / 28))
        fan.append((math.cos(a) * 0.98, 0.86 + math.sin(a) * 0.80 + 0.035 * abs(math.sin(k * math.pi / 4))))
    fan += [(-0.62, 0.34), (-0.26, 0.0), (0.26, 0.0), (0.62, 0.34)]
    fan = fan[::-1]
    for x, y, z, turn, size in ((-0.36, 0.50, 0.92, 62, 0.74), (0.22, 0.25, 0.54, 57, 0.92), (0.98, 0.0, 0.06, 50, 1.10)):
        m = Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(turn), 4, "Y").inverted() @ Matrix.Rotation(math.radians(10), 4, "X") @ Matrix.Scale(size, 4)
        high = scute(scales, fan, m, ["rim", "mid", "mid", "heart"], 0.26, centre=(0.0, 0.62), shares=(1.0, 0.90, 0.72, 0.50, 0.25))
        for q in (0.80, 0.62):
            line = [(math.cos(a) * 0.98 * q, 0.62 + 0.24 * q + math.sin(a) * 0.80 * q) for a in (math.radians(lerp(14, 166, k / 12)) for k in range(13))]
            wide = 0.022
            ids = [marks.add([m @ Vector((px * k, high(q * k) - 0.012, 0.86 + (pz - 0.86) * k)) for px, pz in line]) for k in (1 - wide, 1 + wide)]
            for i in range(12):
                marks.face((ids[0][i], ids[1][i], ids[1][i + 1], ids[0][i + 1]), "line")
    # The shine lies on the foremost, along its upper edge.
    for a0, a1, wide in ((84, 136, 0.040), (144, 153, 0.034)):
        rows = []
        for k in range(13):
            a, w = math.radians(lerp(a0, a1, k / 12)), wide * math.sin(math.pi * min(max(k / 12, 0.06), 0.94)) ** 0.6
            px, pz = math.cos(a) * 0.98 * 0.84, 0.82 + math.sin(a) * 0.80 * 0.84
            rows.append(marks.add([m @ Vector((px * q, high(0.84 * q) - 0.022, 0.86 + (pz - 0.86) * q)) for q in (1 - w, 1 + w)]))
        for a, b in zip(rows, rows[1:]):
            marks.face((a[0], a[1], b[1], b[0]), "glint")
    G.drop(drops, (-0.80, -0.30, 0.34), 0.15, 0.42, "drop")
    G.drop(drops, (-0.36, -0.30, 0.02), 0.10, 0.28, "drop")
    return t


def wyrm_scale():
    t = Thing("wyrm-scale", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("rim", "#ff9a3a", "#e2602a", glow=("#ff7a1a", 0.45))
    tone("plate", "#a33a42", "#5c263e")
    tone("plate.dark", "#642536", "#432036")
    tone("keel", "#e08a4c", "#94503e")
    flat("heat", "#ffcf9a", glow=("#ff9a50", 0.3), airy=True)
    flat("ring", "#6e2a3c", airy=True)
    scale, marks = t.piece(sharp=20), t.marks()
    # Thick as a shield and roofed like one, a keel down its middle, ending in a point; warm at its edge.
    half = [(0.0, -0.36), (0.36, 0.06), (0.72, 0.58), (0.94, 1.12), (0.98, 1.60), (0.62, 1.78), (0.30, 2.02), (0.0, 1.88)]
    outline = half + [(-x, z) for x, z in half[-2:0:-1]]
    m = Matrix.Rotation(math.radians(24), 4, "Z") @ Matrix.Rotation(math.radians(-11), 4, "Y")
    middle = 1.02

    def ring(q, y):
        return [m @ Vector((x * q, y, middle + (z - middle) * q)) for x, z in outline]
    G.stack(scale, [ring(0.96, 0.24), ring(1.0, 0.12), ring(1.0, 0.0), ring(0.88, -0.08), ring(0.84, -0.04)], ["plate.dark", "rim", "rim", "plate.dark"], "plate.dark")
    # Its two sides rise from the edge to the keel.
    foot = scale.add(ring(0.84, -0.04))
    top, low = scale.add([m @ Vector((0.0, -0.46, 1.50))])[0], scale.add([m @ Vector((0.0, -0.34, 0.30))])[0]
    count = len(outline)
    for k in range(count):
        a, b = foot[k], foot[(k + 1) % count]
        z = (outline[k][1] + outline[(k + 1) % count][1]) / 2
        scale.face((a, b, top if z > 0.9 else low), "plate")
    for k in (3, count - 3):
        scale.face((foot[k], top, low), "plate")
    keel = [(0.05, -0.36, -0.10), (0.10, -0.56, 0.44), (0.12, -0.68, 1.10), (0.10, -0.64, 1.52), (0.04, -0.30, 1.74)]
    K.loft(scale, [[m @ Vector((-w, y + 0.24, z)), m @ Vector((0, y, z)), m @ Vector((w, y + 0.24, z))] for w, y, z in keel], mat="keel", cap_start="keel", cap_end="keel")
    # The rings of its years, along the lower edge on both sides.
    for s in (-1, 1):
        for q in (0.62, 0.40):
            row = [m @ Vector((s * x, y, z)) for x, y, z in ((0.18, -0.38 + 0.10 * q, 1.02 - 1.06 * q), (0.60 * q + 0.06, -0.30 + 0.14 * q, 1.02 - 0.55 * q),
                    (0.86 * q + 0.04, -0.34 + 0.26 * q, 1.02 + 0.06 * q), (0.90 * q + 0.02, -0.40 + 0.30 * q, 1.02 + 0.44 * q))]
            G.facing(marks, [stroke([(p.x, p.z) for p in row], 0.045)], "ring", y=min(p.y for p in row) - 0.08)
    for x, z in ((-1.24, 1.10), (1.26, 1.36), (0.98, 2.06)):
        G.wisp(marks, [(x, z), (x + 0.10, z + 0.14), (x - 0.02, z + 0.28), (x + 0.08, z + 0.44)], 0.05, "heat", y=-0.3)
    return t


def siren_pearl():
    t = Thing("siren-pearl", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("shell", "#b98ac8", "#735a98")
    tone("mother", "#f4b6d6", "#b07ab8")
    tone("pearl", "#fbfcff", "#b9c0ee", shine=("#ffffff", 0.24, 0.6), glow=("#d6e4ff", 0.16))
    flat("glint", "#ffffff", airy=True)
    flat("low", "#ffd0ec")
    flat("groove", "#dbbfe0")
    flat("song", "#c8e6ff", glow=("#a0d0ff", 0.6), airy=True)
    shells, pearls, marks = t.piece(sharp=30), t.piece(), t.marks()
    hinge = Vector((0.0, 0.52, 0.36))
    ribs = 9

    def valve(tilt, over, under, size, hollow):
        """A fan with ribs, `hollow` like a dish (or humped), turned up about its hinge."""
        m = Matrix.Translation(hinge) @ Matrix.Rotation(math.radians(tilt), 4, "X")
        columns, rows = ribs * 4, 7
        grids = []
        for lift in (0.0, 0.07):
            grid = []
            for i in range(rows + 1):
                q = 0.10 + 0.90 * i / rows
                row = []
                for k in range(columns + 1):
                    a = math.radians(lerp(-78, 78, k / columns))
                    wave = 0.5 + 0.5 * math.cos(2 * math.pi * k / 4)
                    r = size * q * (1 + 0.055 * wave * q) * (0.80 + 0.20 * math.cos(a))
                    dish = hollow * (1 - (2 * q - 1.0) ** 2) * (1 - 0.35 * (a / 1.36) ** 2)
                    row.append(m @ Vector((math.sin(a) * r * 1.12, -math.cos(a) * r, -dish + lift + 0.10 * wave * q)))
                grid.append(shells.add(row))
            grids.append(grid)
        low, high = grids
        for i in range(rows):
            for k in range(columns):
                shells.face((low[i][k], low[i + 1][k], low[i + 1][k + 1], low[i][k + 1]), under)
                shells.face((high[i][k + 1], high[i + 1][k + 1], high[i + 1][k], high[i][k]), over)
        for k in range(columns):
            shells.face((low[rows][k], high[rows][k], high[rows][k + 1], low[rows][k + 1]), "shell")
        for k in (0, columns):
            for i in range(rows):
                shells.face((low[i][k], low[i + 1][k], high[i + 1][k], high[i][k]), "shell")
        return m
    valve(4, "mother", "shell", 1.30, 0.46)
    valve(-112, "shell", "mother", 1.36, -0.40)
    c = Vector((0.0, -0.16, 0.50))
    G.ball(pearls, c, 0.44, "pearl", seg=24, rows=12)
    G.gloss(marks, c, 0.44, low="low")
    # Its song.
    for s in (-1, 1):
        for r, wide in ((0.98, 0.050), (1.20, 0.045), (1.42, 0.040)):
            line = [(s * (0.30 + r * math.cos(math.radians(a))), 0.86 + r * 0.80 * math.sin(math.radians(a))) for a in (4, 17, 30, 43)]
            G.facing(marks, [stroke(line, wide)], "song", y=-0.9)
    return t


def giant_marrow():
    t = Thing("giant-marrow", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("bone", "#f0e4c8", "#ac9a96")
    tone("cut", "#fff6e0", "#cdb8aa")
    tone("marrow", "#d8485a", "#8e2a4c", shine=("#ffd0c8", 0.30, 0.6), glow=("#ff5a5a", 0.10))
    flat("crack", "#a8948c")
    flat("bubble", "#ff9a94")
    bone, cut, marrow, marks = t.piece(), t.piece(sharp=40), t.piece(), t.marks()
    axis = Vector((-0.80, -0.52, -0.28)).normalized()
    m = Matrix.Translation((-0.62, -0.42, 0.62)) @ axis.to_track_quat("Z", "Y").to_matrix().to_4x4()
    # Thick as a tree: the knuckle at one end, sawn through at the other, and the marrow welling out.
    f = Flesh(melt=0.22)
    f.bone(tuple(m @ Vector((0, 0, -0.35))), 0.46, tuple(m @ Vector((0, 0, -1.55))), 0.40)
    end = m @ Vector((0, 0, -1.80))
    f.bone(tuple(end + Vector((0.02, 0.0, 0.34))), 0.44).bone(tuple(end + Vector((0.16, -0.10, -0.32))), 0.42)
    f.skin(bone, "bone", cell=0.125)
    seg = 24
    ring = lambda r, z, w=0.0: [m @ Vector((math.cos(a) * r, math.sin(a) * r, z + w * math.sin(3 * a) + w * 0.6 * math.sin(5 * a + 1))) for a in (2 * math.pi * k / seg for k in range(seg))]
    G.stack(cut, [ring(0.455, -0.46), ring(0.50, -0.05, 0.03), ring(0.47, 0.0, 0.04), ring(0.34, 0.0, 0.03), ring(0.32, -0.16)], ["bone", "cut", "cut", "cut"], end="cut")
    K.lathe(marrow, [(0.33, -0.12), (0.34, 0.02), (0.27, 0.13), (0.14, 0.18), (0.0, 0.19)], seg=20, mat="marrow", axis_matrix=m)
    lip = m @ Vector((0, 0, 0.06))
    down = bent([tuple(lip + Vector((-0.06, -0.02, -0.16))), tuple(lip + Vector((-0.12, -0.05, -0.42))), tuple(lip + Vector((-0.10, -0.05, -0.66)))], 6)
    K.tube(marrow, down, [0.20, 0.17, 0.13, 0.11, 0.12, 0.13], seg=12, mat="marrow")
    f2 = Flesh(melt=0.12)
    f2.bone(tuple(lip + Vector((-0.12, -0.10, -0.80))), 0.20).bone(tuple(lip + Vector((0.22, -0.16, -0.84))), 0.15).bone(tuple(lip + Vector((-0.42, -0.10, -0.84))), 0.13)
    f2.skin(marrow, "marrow", cell=0.085)
    on = On(f)
    for points in ([(0.16, 1.02), (0.30, 0.86), (0.40, 0.92), (0.60, 0.72)],):
        W.lay(marks, on, [zig(points, 0.030)], "crack", 0.02)
    return t


def bone_dust():
    t = Thing("bone-dust", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("dust", "#ddd0b4", "#9c8c8c")
    tone("bone", "#f6eedc", "#b3a4a4")
    flat("dark", "#4e3f4c")
    flat("grain", "#fff8e4", airy=True)
    dust, bones, marks = t.piece(), t.piece(), t.marks()
    at = G.heap(dust, "dust", 1.50, 0.86, seed=4, deep=0.66, peak=0.9)
    # A small skull sunk in it to the cheeks, and the ends of two ribs.
    c = Vector((-0.30, -0.30, 0.98))
    f = Flesh(melt=0.10)
    f.bone(tuple(c), 0.46).bone(tuple(c + Vector((0, -0.12, -0.10))), 0.42).bone(tuple(c + Vector((0, -0.24, -0.40))), 0.24, flat=0.9)
    f.bone(tuple(c + Vector((-0.26, -0.24, -0.24))), 0.13).bone(tuple(c + Vector((0.26, -0.24, -0.24))), 0.13)
    f.skin(bones, "bone", cell=0.095)
    on = On(f)
    for s in (-1, 1):
        W.lay(marks, on, [W.disc(c.x + s * 0.18, c.z - 0.14, 0.125, 16, squash=0.92)], "dark", 0.02, fine=0.08)
    W.lay(marks, on, [[(c.x - 0.045, c.z - 0.37), (c.x + 0.045, c.z - 0.37), (c.x, c.z - 0.26)]], "dark", 0.02, fine=0.08)
    for x0, z0, lean in ((0.62, 0.42, 1), (0.98, 0.20, 1)):
        line = bent([(x0, -0.10, z0), (x0 + 0.20 * lean, -0.14, z0 + 0.52), (x0 + 0.02, -0.18, z0 + 0.98), (x0 - 0.34, -0.20, z0 + 1.20)], 9)
        K.tube(bones, line, [0.09, 0.085, 0.08, 0.08, 0.075, 0.07, 0.065, 0.06, 0.05], seg=8, mat="bone")
    rnd = random.Random(1)
    for k in range(16):
        x, y = rnd.uniform(-1.2, 1.2), rnd.uniform(-0.75, -0.35)
        z = at(x, y)
        if z > 0.03:
            G.lying(marks, [W.disc(x, y, 0.030, 6)], "grain", lambda px, py: at(px, py) + 0.03, fine=1)
    return t


def vampire_ash():
    t = Thing("vampire-ash", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("ash", "#6c6676", "#3a3448")
    tone("fang", "#fbf4ea", "#c0b2bc")
    flat("bat", "#2c2338", glow=("#7a2a5a", 0.12))
    flat("rim", "#c04a78", glow=("#c03a70", 0.55))
    flat("eye", "#ff5a6a", glow=("#ff3a50", 0.95))
    ash, fangs, marks = t.piece(), t.piece(), t.marks()
    G.heap(ash, "ash", 1.45, 0.70, seed=6, deep=0.66, peak=0.8)
    # What is left of it: two fangs, and the shape of a bat in the ash that will not settle.
    for x in (-0.40, 0.02):
        line = bent([(x, -0.62, 0.70), (x - 0.03, -0.82, 0.42), (x + 0.02, -0.86, 0.10)], 6)
        K.tube(fangs, line, [0.13, 0.13, 0.115, 0.09, 0.055, 0.008], seg=10, mat="fang")
    wing = [(0.0, 1.30), (0.10, 1.46), (0.17, 1.66), (0.22, 1.48), (0.46, 1.60), (0.86, 1.98), (1.24, 2.02), (1.40, 1.56), (1.18, 1.62), (1.02, 1.28), (0.80, 1.40), (0.60, 1.08),
            (0.40, 1.24), (0.22, 1.02), (0.10, 0.74)]
    bat = wing[1:] + [(-x, z) for x, z in wing[:0:-1]]
    k = 0.88
    bat = [(x * k - 0.05, 0.10 + z * k) for x, z in bat]
    grown = K.inset(bat if K.area(bat) > 0 else bat[::-1], -0.05)
    G.facing(marks, [grown], "rim", y=-0.10, fine=0.3)
    G.facing(marks, [bat], "bat", y=-0.14, fine=0.3)
    for x in (-0.075, 0.075):
        G.facing(marks, [W.disc(x - 0.05, 1.42, 0.038, 8)], "eye", y=-0.2)
    for x, z, r in ((-0.90, 0.86, 0.05), (0.72, 0.92, 0.05), (1.10, 0.70, 0.035), (-1.22, 1.06, 0.035)):
        G.facing(marks, [W.disc(x, z, r, 8)], "rim", y=-0.3)
    return t


def phoenix_ash():
    t = Thing("phoenix-ash", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("ash", "#b8a8a4", "#74626e")
    tone("hot", "#ffc04a", "#ff8a3a", glow=("#ff9a2a", 0.75))
    tone("vane", "#ff8a3a", "#d8483a", glow=("#ff6a2a", 0.22))
    tone("vane.tip", "#ffd85a", "#ff9a3a", glow=("#ffc03a", 0.45))
    tone("quill", "#fff0b0", "#ffc060", glow=("#ffe080", 0.5))
    flat("eye", "#c02a4a")
    flat("eye.in", "#ffe88a", glow=("#ffd050", 0.7))
    flat("spark", "#ffd06a", glow=("#ff9a2a", 0.95), airy=True)
    ash, vane, quill, marks = t.piece(), t.piece(sharp=70), t.piece(), t.marks()
    at = G.heap(ash, "ash", 1.46, 0.62, seed=6, deep=0.66, peak=0.8)
    # Stirred, it shows the fire within; one feather has not burnt.
    for points in ([(-0.92, -0.42), (-0.62, -0.56), (-0.30, -0.46), (-0.04, -0.62)], [(0.26, -0.44), (0.52, -0.58), (0.92, -0.38)], [(-0.58, -0.26), (-0.36, -0.30), (-0.18, -0.24)]):
        G.lying(marks, [stroke(points, 0.10)], "hot", lambda x, y: at(x, y) + 0.05)
    line = bent([(-0.10, 0, 0.42), (-0.02, 0, 1.00), (0.20, 0, 1.62), (0.70, 0, 2.18)], 25)
    G.feather(vane, None, line, 0.52, lambda u: "vane.tip" if u > 0.80 else "vane", quill, cuts=((0.36, 1, 0.8), (0.50, -1, 0.7), (0.66, 1, 0.6)), full=0.60, thick=0.055)
    p = line[17]
    G.facing(marks, [W.disc(p.x, p.z, 0.20, 16, squash=1.35, turn=-0.5)], "eye", y=-0.10)
    G.facing(marks, [W.disc(p.x, p.z, 0.105, 14, squash=1.35, turn=-0.5)], "eye.in", y=-0.13)
    for x, z, r in ((-0.92, 1.02, 0.055), (-0.60, 1.52, 0.045), (1.02, 1.14, 0.055), (1.24, 0.78, 0.040), (-1.16, 0.70, 0.040), (0.72, 0.86, 0.040)):
        G.sparkle(marks, x, z, r * 1.7, "spark", y=-0.4, inner=0.5)
    return t


def dragon_blood():
    t = Thing("dragon-blood", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    t.metal(W.GOLD)
    tone("black", "#4a4152", "#2c2738")
    tone("blood", "#ff4a32", "#c0242e", glow=("#ff5a1a", 0.40))
    tone("ruby", "#e0344a", "#8a1c40")
    flat("fire", "#ffcf4a", glow=("#ffb02a", 0.85))
    flat("smoke", "#e8b8a4", airy=True)
    cup, blood, marks = t.piece(sharp=40), t.piece(), t.marks()
    # In a cup of black iron on a dragon's foot; it smokes.
    K.lathe(cup, [(0.0, 0.62), (0.34, 0.66), (0.70, 0.86), (0.90, 1.18), (0.94, 1.44)], seg=30, mat="black")
    K.lathe(cup, [(0.93, 1.40), (1.00, 1.42), (1.02, 1.50), (0.96, 1.56), (0.86, 1.52), (0.84, 1.40), (0.0, 1.38)], seg=30, mat="gold")
    K.lathe(cup, [(0.0, 0.30), (0.17, 0.30), (0.13, 0.42), (0.24, 0.50), (0.13, 0.58), (0.34, 0.70), (0.0, 0.70)], seg=16, mat="gold")
    for a in (-150, -90, -30, 60, 120):
        a = math.radians(a)
        d = Vector((math.cos(a), math.sin(a) * 0.9, 0))
        line = [d * 0.05 + Vector((0, 0, 0.36)), d * 0.42 + Vector((0, 0, 0.30)), d * 0.68 + Vector((0, 0, 0.10)), d * 0.88 + Vector((0, 0, -0.04))]
        K.tube(cup, line, [0.12, 0.13, 0.10, 0.012], seg=8, mat="gold")
    for a in (-90, -38, -142):
        a = math.radians(a)
        d = Vector((math.cos(a), math.sin(a), 0))
        K.gem(cup, tuple(d * 0.84 + Vector((0, 0, 1.12))), 0.14, 6, "ruby", axis_matrix=(d + Vector((0, 0, -0.35))).to_track_quat("Z", "Y").to_matrix().to_4x4())
    disc = [Vector((math.cos(a) * 0.86, math.sin(a) * 0.86, 1.47)) for a in (2 * math.pi * k / 30 for k in range(30))]
    blood.cap(blood.add(disc), "blood")
    a = math.radians(-64)
    o, s = Vector((math.cos(a), math.sin(a), 0)), Vector((-math.sin(a), math.cos(a), 0))
    path = bent([(0.76, 0, 1.50), (0.98, 0, 1.57), (1.08, 0, 1.46), (1.04, 0, 1.18), (0.90, 0, 0.86)], 11)
    K.loft(blood, [[o * (p.x + 0.07 * math.cos(b)) + Vector((0, 0, p.z + 0.05 * math.cos(b) * (i < 4))) + s * math.sin(b) * lerp(0.26, 0.09,
            min(i / 7, 1.0)) for b in (2 * math.pi * k / 10 for k in range(10))] for i, p in enumerate(path)], mat="blood", cap_start="blood", cap_end="blood")
    W.bead(blood, tuple(o * 0.92 + Vector((0, 0, 0.84))), 0.125, "blood")
    for points, wide in (([(-0.58, -0.10), (-0.30, 0.34), (0.16, 0.30)], 0.11), ([(-0.20, -0.42), (0.16, -0.20), (0.52, -0.14)], 0.09), ([(0.36, 0.36), (0.56, 0.20)], 0.07)):
        G.lying(marks, [stroke(points, wide)], "fire", lambda x, y: 1.50)
    for x, z, k in ((-0.42, 1.74, 1.0), (0.10, 1.86, 1.35), (0.52, 1.72, 0.9)):
        G.wisp(marks, [(x, z), (x + 0.16 * k, z + 0.20 * k), (x - 0.10 * k, z + 0.42 * k), (x + 0.08 * k, z + 0.68 * k)], 0.085 * k, "smoke", y=-0.1)
    return t


def lamia_venom():
    t = Thing("lamia-venom", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("bronze", "#c98a4a", "#7c4c48", shine=("#ffe4b0", 0.32, 0.6))
    tone("snake", "#4f9a8c", "#2c5a68")
    tone("belly", "#e6dca0", "#a8a084")
    tone("venom", "#d8f04a", "#94c02e", glow=("#c0f02a", 0.45))
    tone("fang", "#ffffff", "#c8c8d8")
    tone("tongue", "#f05a7a", "#b03a5c")
    flat("eye", "#ffe04a", glow=("#ffd02a", 0.6))
    flat("pupil", "#2a2030")
    flat("band", "#2f6f70")
    flat("ring", "#f4ffb0")
    bowl, snake, venom, marks = t.piece(sharp=40), t.piece(), t.piece(), t.marks()
    # A shallow bronze dish; the snake round its foot is its handle, and lets the drops fall.
    K.lathe(bowl, [(0.0, 0.06), (0.46, 0.06), (0.40, 0.18), (0.28, 0.28), (0.66, 0.40), (1.04, 0.62), (1.12, 0.72), (1.04, 0.74), (0.90, 0.64), (0.0, 0.58)], seg=30,
            mat="bronze", axis_matrix=Matrix.Translation((-0.22, 0, 0)))
    venom.cap(venom.add([Vector((-0.22 + math.cos(a) * 0.96, math.sin(a) * 0.96, 0.69)) for a in (2 * math.pi * k / 28 for k in range(28))]), "venom")
    line = bent([(-0.92, -0.20, 0.06), (-0.40, -0.62, 0.05), (0.40, -0.60, 0.05), (0.98, -0.10, 0.10), (1.18, 0.24, 0.52), (1.02, 0.20, 1.06), (1.16, 0.06, 1.52),
            (0.92, -0.06, 1.90), (0.44, -0.12, 1.92)], 44)
    n = len(line) - 1
    wide = [0.03 + 0.13 * min(i / 14, 1.0) - 0.02 * max((i - 30) / 14, 0) for i in range(n + 1)]
    seg = 12
    rows = []
    for i, p in enumerate(line):
        d = (line[min(i + 1, n)] - line[max(i - 1, 0)]).normalized()
        a = (Vector((0, 1, 0)) - d * d.y).normalized()
        b = d.cross(a)
        rows.append(snake.add([p + (a * math.cos(q) + b * math.sin(q)) * wide[i] for q in (2 * math.pi * k / seg for k in range(seg))]))
    # Its belly is pale: the segments that look to the inside of its curve.
    for i in range(n):
        snake.bridge(rows[i], rows[i + 1], "snake", mats=["snake"] + ["belly"] * 4 + ["snake"] * 7 if i > 21 else None)
    snake.cap(list(reversed(rows[0])), "snake")
    head = line[-1]
    h = Flesh(melt=0.08)
    h.bone(tuple(head + Vector((0.02, 0, 0.0))), 0.18, tuple(head + Vector((-0.30, -0.03, -0.02))), 0.15, flat=1.25).bone(tuple(head + Vector((-0.36, -0.03, -0.06))), 0.13,
            tuple(head + Vector((-0.54, -0.04, -0.12))), 0.10, flat=1.3)
    h.skin(snake, "snake", cell=0.065)
    jaw = Flesh(melt=0.06).bone(tuple(head + Vector((-0.06, -0.02, -0.18))), 0.08, tuple(head + Vector((-0.34, -0.03, -0.42))), 0.06, flat=1.4)
    jaw.skin(snake, "belly", cell=0.055)
    for y in (-0.11, 0.05):
        q = head + Vector((-0.50, y, -0.16))
        K.tube(snake, [q, q + Vector((0.02, 0, -0.14)), q + Vector((0.07, 0, -0.26))], [0.034, 0.028, 0.004], seg=6, mat="fang")
    on = On(h)
    W.lay(marks, on, [W.disc(head.x - 0.30, head.z + 0.05, 0.055, 12)], "eye", 0.014, fine=1)
    W.lay(marks, on, [W.disc(head.x - 0.30, head.z + 0.05, 0.045, 10, squash=0.34, turn=math.pi / 2)], "pupil", 0.022, fine=1)
    for z, r, long in ((1.52, 0.075, 0.24), (1.14, 0.055, 0.17)):
        G.drop(venom, (head.x - 0.44, -0.18, z), r, long, "venom")
    for r in (0.13, 0.26):
        ring = [Vector((head.x - 0.44, -0.18, 0)) + Vector((math.cos(a) * r, math.sin(a) * r * 0.9, 0.715)) for a in (2 * math.pi * k / 18 for k in range(18))]
        a, b = marks.add(ring), marks.add([Vector((head.x - 0.44 + (p.x - head.x + 0.44) * 1.22, -0.18 + (p.y + 0.18) * 1.22, p.z)) for p in ring])
        for k in range(18):
            marks.face((a[k], b[k], b[(k + 1) % 18], a[(k + 1) % 18]), "ring")
    marks.faced = True
    return t


MAKERS = {"griffon-down": griffon_down, "harpy-feather": harpy_feather, "stormfeather": stormfeather, "wolf-fang": wolf_fang, "bear-fat": bear_fat,
        "merfolk-scale": merfolk_scale, "wyrm-scale": wyrm_scale,
          "siren-pearl": siren_pearl, "giant-marrow": giant_marrow, "bone-dust": bone_dust, "vampire-ash": vampire_ash, "phoenix-ash": phoenix_ash, "dragon-blood": dragon_blood, "lamia-venom": lamia_venom}
RARITY = {"griffon-down": 0, "harpy-feather": 0, "stormfeather": 2, "wolf-fang": 0, "bear-fat": 0, "merfolk-scale": 1, "wyrm-scale": 2, "siren-pearl": 2, "giant-marrow": 2, "bone-dust": 1,
          "vampire-ash": 2, "phoenix-ash": 3, "dragon-blood": 3, "lamia-venom": 2}
POSES = {name: {"yaw": 0, "pitch": pitch} for name, pitch in {"griffon-down": 4, "harpy-feather": 4, "stormfeather": 4, "wolf-fang": 4, "bear-fat": 14, "merfolk-scale": 4,
        "wyrm-scale": 6, "siren-pearl": 18,
                                                              "giant-marrow": 8, "bone-dust": 14, "vampire-ash": 14, "phoenix-ash": 14, "dragon-blood": 18, "lamia-venom": 18}.items()}
