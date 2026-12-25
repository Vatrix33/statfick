# What fills a shop's shelves, counter, beams and floor (GM6 step C2): jars, crocks, tins, blankets, books, boxes, kettles, sacks, hams,
# scales, a stove; for the Apothecary drawers, a mortar, a still, plants. Each stands on z = 0 with its middle at the origin and its face
# toward -y, unless it says that it hangs from there. The goods with a row in the shops come from goods.py.
import math

from mathutils import Matrix, Vector

import kit
from kit import Curve1, Shape, X, Y, Z, block, ellipsoid, lathe, oval, place, plate, spline_path, sweep, timber, tube
from tones import M, add

BLANKETS = [("#c0463c", "#772936"), ("#3f6ea6", "#274273"), ("#e0b257", "#99703c"), ("#5d8c5a", "#35564c"), ("#8b5a8f", "#533763"),
    ("#f0e2c4", "#b7a0a0")]
SPINES = [("#8c3b39", "#542333"), ("#3e5f8c", "#263960"), ("#5b7a4a", "#364c40"), ("#b58a45", "#74502f"), ("#6d4a78", "#412d54"),
    ("#a8623c", "#653530"),
          ("#ddc89c", "#9a8073")]


def blanket(i):
    return add(f"blanket-{i % 6}", *BLANKETS[i % 6])


def spine(i):
    return add(f"spine-{i % 7}", *SPINES[i % 7])


def glass():
    return add("ware-glass", "#d5e9e6", "#93b3bf", gloss=0.6), add("ware-glint", "#ffffff", "#dfeef2")


def back_half(s, profile, mat, seg=24):
    """The far side of a glass: what is in it stands before it."""
    s.part(0.0, smooth=True)
    rings = [s.add([Vector((r * math.cos(math.pi * k / seg), r * math.sin(math.pi * k / seg), z)) for k in range(seg + 1)]) for r, z in profile]
    for r0, r1 in zip(rings, rings[1:]):
        s.bridge(r0, r1, mat, closed=False)


def glint(s, profile, mat, at=232, wide=11, out=0.0015):
    """A strip of light down a round body's near side, at an angle (270 is straight at the viewer)."""
    s.part(0.0, smooth=True, line=False)
    rows = []
    for i, (r, z) in enumerate(profile):
        k = math.sin(math.pi * (i + 0.35) / (len(profile) - 0.3)) ** 0.6
        a0, a1 = math.radians(at - wide * k / 2), math.radians(at + wide * k / 2)
        rows.append(s.add([Vector(((r + out) * math.cos(a), (r + out) * math.sin(a), z)) for a in (a0, a1)]))
    for r0, r1 in zip(rows, rows[1:]):
        s.bridge(r0, r1, mat, closed=False)


def jar(high=0.24, wide=0.075, full=("#c8463a", "#7f2733"), level=0.78, lid="cork", lumps=0, seed=0):
    """A glass jar: what is in it, the glass round it, a cork, a tin lid or a cloth tied over it."""
    s = Shape("jar", seed)
    clear, light = glass()
    fill = add(f"fill-{full[0]}", *full)
    body = [(wide * 0.86, 0.0), (wide, high * 0.05), (wide, high * 0.70), (wide * 0.92, high * 0.80), (wide * 0.70, high * 0.87),
        (wide * 0.70, high * 0.93)]
    back_half(s, body, clear)
    inner = [(wide * 0.80, 0.004), (wide * 0.93, high * 0.05), (wide * 0.93, high * min(level, 0.72))]
    lathe(s, inner, None, 24, fill, tint=0.0)
    if lumps:                                                             # beans, sweets, roots: their round tops over the rim of the fill
        for i in range(lumps):
            a, r = 2.399 * i, wide * 0.86 * math.sqrt((i + 0.4) / lumps)
            s.part(vary=0.14, smooth=True)
            ellipsoid(s, Vector((r * math.cos(a), r * math.sin(a), inner[-1][1] + s.r(0.004))), X * wide * 0.24, Y * wide * 0.24, Z * wide * 0.20,
                fill, 10, 6)
        for i in range(lumps * 2):                                        # and pressed against the glass
            a = math.radians(200 + 140 * ((i * 0.7549) % 1))              # two shares that never fall in step: no string of beads
            s.part(vary=0.12, smooth=True)
            ellipsoid(s, Vector((wide * 0.88 * math.cos(a), wide * 0.88 * math.sin(a),
                high * 0.08 + (inner[-1][1] - high * 0.10) * ((i * 0.5698) % 1))),
                X * wide * 0.22, Y * wide * 0.10, Z * wide * 0.19, fill, 10, 6)
    s.part(0.0, smooth=True)
    ring = [(wide * 0.70, high * 0.90), (wide * 0.78, high * 0.905), (wide * 0.78, high * 0.935), (wide * 0.70, high * 0.94)]
    lathe(s, ring, None, 22, clear, tint=0.0)
    if lid == "cork":
        lathe(s, [(wide * 0.66, high * 0.90), (wide * 0.70, high * 1.02), (wide * 0.62, high * 1.04), (0.0, high * 1.04)], None, 18,
            add("cork", "#cda072", "#94644a"), tint=0.0)
    elif lid == "tin":
        lathe(s, [(wide * 0.84, high * 0.90), (wide * 0.86, high * 0.99), (wide * 0.72, high * 1.03), (0.0, high * 1.035)], None, 22, M.steel,
            tint=0.0)
    else:
        cloth = blanket(seed)
        rim = [(wide * (0.98 + 0.10 * math.sin(7 * 2 * math.pi * k / 42)),
            high * (0.86 - 0.02 * math.cos(7 * 2 * math.pi * k / 42))) for k in range(42)]
        s.part(0.0, smooth=True)
        rings = [s.add([Vector((r * math.cos(2 * math.pi * k / 42), r * math.sin(2 * math.pi * k / 42), z)) for k, (r, z) in enumerate(rim)])]
        for r, z in ((0.74, 0.92), (0.76, 1.00), (0.50, 1.03)):
            rings.append(s.add([Vector((wide * r * math.cos(2 * math.pi * k / 42), wide * r * math.sin(2 * math.pi * k / 42),
                high * z)) for k in range(42)]))
        for a, b in zip(rings, rings[1:]):
            s.bridge(a, b, cloth)
        s.fan(rings[-1], Vector((0, 0, high * 1.04)), cloth)
        lathe(s, [(wide * 0.78, high * 0.915), (wide * 0.80, high * 0.93), (wide * 0.78, high * 0.945)], None, 20, M.rope, tint=0.0)
    glint(s, body[1:4], light)
    return s


def crock(high=0.22, wide=0.09, mat=None, band=None, lid=True, seed=0):
    """A stoneware crock with a band of glaze and a lid with a knob."""
    s = Shape("crock", seed)
    mat = M.clay if mat is None else mat
    body = [(wide * 0.78, 0.0), (wide * 0.98, high * 0.12), (wide * 1.02, high * 0.45), (wide * 0.92, high * 0.76), (wide * 0.80, high * 0.84),
        (wide * 0.86, high * 0.88)]
    lathe(s, body, None, 28, mat, tint=0.0)
    if band is not None:
        lathe(s, [(wide * 1.012, high * 0.34), (wide * 1.030, high * 0.36), (wide * 1.030, high * 0.52), (wide * 1.004, high * 0.54)], None, 28,
            band, tint=0.0)
    if lid:
        lathe(s, [(wide * 0.90, high * 0.875), (wide * 0.92, high * 0.90), (wide * 0.60, high * 0.955), (wide * 0.15, high * 0.965),
            (wide * 0.22, high * 0.99),
            (wide * 0.20, high * 1.03), (0.0, high * 1.04)], None, 24, mat, tint=0.05)
    return s


def tin(high=0.17, wide=0.07, colour=("#3f7f78", "#28505a"), seed=0, square=False):
    """A painted tin with a paper label and a lid."""
    s = Shape("tin", seed)
    paint, paper = add(f"tin-{colour[0]}", *colour, gloss=0.4), add("label", "#f6ead0", "#c4ab96")
    if square:
        block(s, (0, 0, high * 0.44), (wide * 2, wide * 1.4, high * 0.88), mat=paint, bevel=0.006, tint=0.0)
        block(s, (0, 0, high * 0.93), (wide * 2.05, wide * 1.45, high * 0.14), mat=paint, bevel=0.006, tint=0.10)
        s.part(0.0)
        s.face(s.add([Vector((x * wide * 0.72, -wide * 0.7 - 0.002, high * z)) for x, z in ((-1, 0.18), (1, 0.18), (1, 0.70), (-1, 0.70))]), paper)
    else:
        lathe(s, [(wide * 0.97, 0.0), (wide, 0.006), (wide, high * 0.84), (wide * 0.98, high * 0.86)], None, 26, paint, tint=0.0)
        lathe(s, [(wide * 1.03, high * 0.84), (wide * 1.03, high * 0.96), (wide * 0.95, high), (0.0, high)], None, 26, paint, tint=0.10)
        glint(s, [(wide * 1.003, high * z) for z in (0.16, 0.30, 0.50, 0.66)], paper, 268, 96, 0.001)
    return s


def folded(count=4, wide=0.40, deep=0.26, thick=0.052, seed=0, colours=None):
    """Folded blankets on top of each other, their folds to the front, a stripe or two woven in."""
    s = Shape("blankets", seed)
    z = 0.0
    for i in range(count):
        mat = blanket(colours[i % len(colours)] if colours else seed * 3 + i * 2 + i // 3)
        t = thick * s.rng.uniform(0.85, 1.15)
        w, d = wide * s.rng.uniform(0.94, 1.02) / 2, deep / 2
        dx = s.r(0.008)
        layers = 2
        for k in range(layers):                                           # each blanket: two bent layers, one over the other
            h = t / layers
            zz = z + h * k
            s.part(0.05 * k, smooth=True)
            outline = [(d, 0.0), (-d + h * 0.5, 0.0)] + [(-d + h * 0.5 - h * 0.5 * math.sin(math.pi * q / 6),
                h * 0.5 - h * 0.5 * math.cos(math.pi * q / 6))
                for q in range(1, 6)] + [(-d + h * 0.5, h * 0.97), (d, h * 0.97)]
            n = 14
            rings = []
            for j in range(n + 1):
                u = j / n * 2 - 1
                sag = -0.006 * (1 - u * u) * (i / max(count, 1)) + 0.0016 * math.sin(9 * u + i)
                ends = 1 - 0.35 * max(0, abs(u) - 0.94) / 0.06
                rings.append(s.add([Vector((dx + u * w, y, zz + h * 0.5 + (v - h * 0.5) * ends + sag)) for y, v in outline]))
            for r0, r1 in zip(rings, rings[1:]):
                s.bridge(r0, r1, mat, closed=False)
            for r in (rings[0], rings[-1]):
                s.face(r, mat)
        if i % 2 == 0:                                                    # the stripes, over the folds
            stripe = blanket(5 if mat != blanket(5) else 0)
            for u in (-0.62, -0.50, 0.50, 0.62):
                s.part(0.0, smooth=True, line=False)
                ring = [[Vector((dx + (u + e) * w, y * 1.0 - 0.0022 * (y < 0), zz_ + (v - h * 0.5) * 1.06 + h * 0.5)) for y, v in outline[1:-1]]
                    for zz_ in (z, z + h) for e in (-0.030, 0.030)]
                for a, b in ((0, 1), (2, 3)):
                    s.bridge(s.add(ring[a]), s.add(ring[b]), stripe, closed=False)
        z += t
    s.high = z
    return s


def coil(radius=0.13, rope=0.013, turns=4, mat=None, seed=0):
    """A coil of rope lying flat."""
    s = Shape("coil", seed)
    n = 26 * turns
    line = [Vector(((radius + 0.004 * math.sin(5 * a)) * math.cos(a), (radius + 0.004 * math.sin(4 * a)) * math.sin(a),
        rope + (a / (2 * math.pi)) * rope * 1.75))
        for a in (2 * math.pi * turns * k / n for k in range(n + 1))]
    s.part(0.0, smooth=True)
    sweep(s, line, Z, lambda i: oval(rope, rope, 8), mat=M.rope if mat is None else mat)
    return s


def hung_coil(length=0.42, wide=0.17, rope=0.012, loops=5, mat=None, seed=0):
    """A coil hanging from a peg at the origin, bound round its waist."""
    s = Shape("hung-coil", seed)
    mat = M.rope if mat is None else mat
    for k in range(loops):
        u = k / max(loops - 1, 1) * 2 - 1
        long_, w = length * s.rng.uniform(0.92, 1.05), wide * (0.55 + 0.45 * abs(u)) * (1 if u > 0 else -1)
        pts = [Vector((0.012 * u, 0.0, 0.0)), Vector((w * 0.42, -0.012 * k, -long_ * 0.32)), Vector((w * 0.5, -0.012 * k, -long_ * 0.72)),
            Vector((0.0, -0.012 * k, -long_)), Vector((-w * 0.5, -0.012 * k, -long_ * 0.72)), Vector((-w * 0.42, -0.012 * k, -long_ * 0.32)),
            Vector((0.012 * u, 0.0, 0.0))]
        tube(s, pts, rope, 8, mat, 40, vary=0.10)
    return s


def book(high=0.20, thick=0.035, deep=0.14, cover=0, seed=0):
    """A book standing, its spine to the front, two raised bands and a gilt title."""
    s = Shape("book", seed)
    mat = spine(cover)
    w = thick / 2
    outline = [(w, deep / 2), (w, -deep / 2 + 0.012), (w * 0.72, -deep / 2 + 0.003), (0, -deep / 2), (-w * 0.72, -deep / 2 + 0.003),
        (-w, -deep / 2 + 0.012), (-w, deep / 2)]
    s.part(0.0)
    a, b = s.add([Vector((x, y, 0)) for x, y in outline]), s.add([Vector((x, y, high)) for x, y in outline])
    s.bridge(a, b, mat)
    s.face(b, mat)
    for z in (0.22, 0.80):
        s.part(0.12)
        r0 = s.add([Vector((x * 1.02, y - 0.002, high * z - 0.004)) for x, y in outline[1:-1]])
        r1 = s.add([Vector((x * 1.02, y - 0.002, high * z + 0.004)) for x, y in outline[1:-1]])
        s.bridge(r0, r1, M.trim, closed=False)
    return s


def books(wide=0.40, seed=0, lean=True, high=0.21):
    """A row of books, the last one leaning."""
    s = Shape("books", seed)
    x = -wide / 2
    i = seed
    while x < wide / 2 - 0.03:
        t = s.rng.uniform(0.024, 0.052)
        h = high * s.rng.uniform(0.78, 1.08)
        last = x + t > wide / 2 - 0.09
        b = book(h, t, 0.15, i * 3 + i // 2, i)
        s.take(b, place(x + t / 2 + (0.022 if last and lean else 0), 0, 0, roll=-13 if last and lean else 0))
        x += t + 0.002
        i += 1
        if last and lean:
            break
    return s


def open_book(wide=0.36, deep=0.24, seed=0):
    """A big book lying open, its lines written, a ribbon."""
    s = Shape("open-book", seed)
    page, line, cover = add("page", "#f8eed6", "#c2aaa4"), add("page-ink", "#8d7060", "#6b5358"), spine(0)
    block(s, (0, 0, 0.008), (wide * 1.04, deep * 1.05, 0.012), mat=cover, bevel=0.003, tint=0.0)
    for side in (-1, 1):
        s.part(0.0, smooth=True)
        rows = []
        for k in range(9):
            u = k / 8
            x = side * (0.004 + u * wide / 2)
            z = 0.014 + 0.030 * math.sin(math.pi * min(1, u * 1.15 + 0.08)) ** 0.7 * (1 - 0.35 * u)
            rows.append(s.add([Vector((x, y, z)) for y in (-deep / 2, deep / 2)]) + s.add([Vector((x, -deep / 2, 0.012))]))
        for a, b in zip(rows, rows[1:]):
            s.bridge(a[:2], b[:2], page, closed=False)
            s.face((a[0], b[0], b[2], a[2]), page)
        for j in range(7):
            y = deep * (0.36 - 0.115 * j)
            s.part(0.0, line=False)
            pts = []
            for k in range(1, 8 - (j % 3 == 2)):
                u = k / 8 * 0.94 + 0.02
                z = 0.016 + 0.030 * math.sin(math.pi * min(1, u * 1.15 + 0.08)) ** 0.7 * (1 - 0.35 * u)
                pts.append((side * (0.004 + u * wide / 2), z))
            a = s.add([Vector((x, y - 0.003, z)) for x, z in pts])
            b = s.add([Vector((x, y + 0.003, z)) for x, z in pts])
            s.bridge(a, b, line, closed=False)
    return s


def scroll(length=0.34, radius=0.024, seed=0, ribbon=0):
    """A rolled map tied with a ribbon, lying along x (stand it up with `roll` 90)."""
    s = Shape("scroll", seed)
    paper = add("scroll", "#f0deb4", "#b39278")
    turn = place(roll=90)
    lathe(s, [(radius * 0.4, -length / 2 + 0.004), (radius, -length / 2), (radius, length / 2), (radius * 0.4, length / 2 - 0.004)], turn, 16, paper,
        tint=0.0)
    lathe(s, [(radius * 1.10, -0.012), (radius * 1.10, 0.012)], turn, 16, blanket(ribbon), tint=0.0)
    return s


def crate_box(wide=0.34, deep=0.24, high=0.20, seed=0, label=None):
    """A nailed box of boards with a painted mark."""
    s = Shape("box", seed)
    rows = max(2, round(high / 0.085))
    for i in range(rows):
        block(s, (0, 0, high * (i + 0.5) / rows), (wide, deep, high / rows - 0.004), mat=M.wood, bevel=0.005)
    for side in (-1, 1):
        block(s, (side * (wide / 2 - 0.022), -deep / 2 - 0.006, high / 2), (0.036, 0.014, high * 0.99), mat=M.wood, bevel=0.004)
    if label is not None:
        s.part(0.0, line=False)
        y = -deep / 2 - 0.0035
        s.face(s.add([Vector((x * high * 0.26, y, high * 0.5 + z * high * 0.26)) for x, z in ((0, -1), (1, 0), (0, 1), (-1, 0))]), label)
    return s


def trunk(wide=0.52, deep=0.30, high=0.30, colour=None, seed=0):
    """A travelling trunk: a rounded lid, leather straps, brass corners and a lock."""
    s = Shape("trunk", seed)
    mat = M.leather if colour is None else colour
    low = high * 0.62
    block(s, (0, 0, low / 2), (wide, deep, low), mat=mat, bevel=0.010, tint=0.0)
    s.part(0.05, smooth=False)
    n = 10
    outline = [(-deep / 2, low + 0.004)] + [(-deep / 2 * math.cos(math.pi * k / n),
        low + 0.004 + (high - low) * math.sin(math.pi * k / n) ** 0.7) for k in range(1,
        n)] + [(deep / 2, low + 0.004)]
    a, b = (s.add([Vector((x, y, z)) for y, z in outline]) for x in (-wide / 2, wide / 2))
    s.bridge(a, b, mat, closed=False)
    s.face(a, mat)
    s.face(b, mat)
    for x in (-wide * 0.30, wide * 0.30):
        s.part(0.0)
        a, b = (s.add([Vector((x + e, y * 1.012, z + 0.004)) for y, z in [(-deep / 2 - 0.004, 0.0)] + outline]) for e in (-0.018, 0.018))
        s.bridge(a, b, M["leather-dark"], closed=False)
        block(s, (x, -deep / 2 - 0.010, low * 0.90), (0.048, 0.010, 0.038), mat=M.brass, bevel=0.003, tint=0.0)
    block(s, (0, -deep / 2 - 0.008, low * 0.94), (0.060, 0.012, 0.070), mat=M.brass, bevel=0.005, tint=0.0)
    for x in (-1, 1):
        for z in (0.02, low - 0.02):
            block(s, (x * (wide / 2 - 0.018), -deep / 2 - 0.003, z), (0.044, 0.010, 0.044), mat=M.brass, bevel=0.003, tint=0.0)
    return s


def kettle(high=0.20, wide=0.11, mat=None, seed=0):
    """A round kettle with a spout to the left and a bail over it."""
    s = Shape("kettle", seed)
    mat = M.copper if mat is None else mat
    lathe(s, [(wide * 0.78, 0.0), (wide * 0.98, high * 0.10), (wide, high * 0.30), (wide * 0.82, high * 0.56), (wide * 0.44, high * 0.68)], None, 28,
        mat, tint=0.0)
    lathe(s, [(wide * 0.46, high * 0.67), (wide * 0.44, high * 0.72), (wide * 0.12, high * 0.78), (wide * 0.13, high * 0.84), (0, high * 0.86)],
        None, 20, mat, tint=0.08)
    tube(s, [(-wide * 0.86, 0, high * 0.26), (-wide * 1.35, 0, high * 0.38), (-wide * 1.50, 0, high * 0.60), (-wide * 1.78, 0, high * 0.70)],
        lambda t: wide * (0.24 - 0.13 * t), 12, mat, 16, tint=0.0)
    tube(s, [(-wide * 0.62, 0, high * 0.60), (-wide * 0.55, 0, high * 0.98), (0, 0, high * 1.10), (wide * 0.55, 0, high * 0.98),
        (wide * 0.62, 0, high * 0.60)],
        0.0065, 8, M.iron, 26)
    return s


def pan(radius=0.11, handle=0.22, seed=0, mat=None):
    """A frying pan hanging from its handle's end at the origin, its inside to the viewer."""
    s = Shape("pan", seed)
    mat = M["iron-dark"] if mat is None else mat
    turn = place(0, 0, -handle - radius, tip=90)
    lathe(s, [(0.0, -0.004), (radius * 0.82, -0.004), (radius * 0.98, 0.028), (radius * 1.02, 0.030), (radius * 0.86, -0.012), (0.0, -0.012)], turn,
        30, mat, tint=0.0)
    timber(s, (0, -0.012, -handle - 0.006), (0, -0.004, -0.020), 0.024, 0.009, up=Y, mat=mat, bevel=0.003, tint=0.05)
    lathe(s, [(0.014, -0.004), (0.020, -0.004), (0.020, 0.004), (0.014, 0.004)], place(0, -0.004, -0.004, tip=90), 14, mat, tint=0.05, closed=True)
    return s


def sack(high=0.42, wide=0.24, full=("#e6cf9c", "#a98663"), lumps=0.0, seed=0, colour=("#cdae7c", "#896650"), heap=0.08):
    """An open sack, its rim rolled down, full to the top; `lumps`: the size of what is in it (0: flour, meal)."""
    s = Shape("sack", seed)
    cloth, fill = add(f"sack-{colour[0]}", *colour, kind="stone", mark=colour[0], mark_shade=colour[1], strength=0.3), add(f"fill-{full[0]}", *full)
    n = 48
    p = s.rng.uniform(0, 6)

    def ring(r, z, crease):
        out = []
        for k in range(n):
            a = 2 * math.pi * k / n
            f = 1 + crease * (0.6 * math.sin(5 * a + p) + 0.4 * math.sin(9 * a + 2 * p))
            out.append(Vector((r * f * math.cos(a), r * f * math.sin(a) * 0.88, z)))
        return s.add(out)
    s.part(0.0, smooth=True)
    rows = [ring(wide * r, high * z, c) for r, z, c in ((0.60, 0.0, 0.06), (0.92, 0.035, 0.05), (1.04, 0.20, 0.030), (1.06, 0.42, 0.028),
        (0.98, 0.66, 0.035),
        (0.90, 0.84, 0.040))]
    for a, b in zip(rows, rows[1:]):
        s.bridge(a, b, cloth)
    s.part(0.10, smooth=True)
    rows = [ring(wide * r, high * z, 0.032) for r, z in ((0.93, 0.79), (1.03, 0.80), (1.06, 0.86), (1.02, 0.94), (0.94, 0.965), (0.86, 0.93),
        (0.84, 0.86))]
    for a, b in zip(rows, rows[1:]):
        s.bridge(a, b, cloth)
    s.part(0.0, smooth=True)
    top = high * 0.88
    rows = [ring(wide * 0.88 * r, top + heap * (1 - r * r), 0.02) for r in (1.0, 0.8, 0.55, 0.3)]
    for a, b in zip(rows, rows[1:]):
        s.bridge(a, b, fill)
    s.fan(rows[-1], Vector((0, 0, top + heap)), fill)
    if lumps:
        count = int((wide * 0.86 / lumps) ** 2 * 1.5)
        for i in range(count):
            a, r = 2.399 * i, math.sqrt((i + 0.5) / count)
            s.part(vary=0.16, smooth=True)
            c = Vector((wide * 0.84 * r * math.cos(a), wide * 0.74 * r * math.sin(a), top + heap * (1 - r * r) + s.r(lumps * 0.25)))
            ellipsoid(s, c, X * lumps, Y * lumps * 0.86, Z * lumps * 0.80, fill, 12, 7)
    return s


def ham(length=0.40, seed=0):
    """A smoked ham in its string, hanging from the origin."""
    s = Shape("ham", seed)
    skin, bone = add("ham", "#b5603f", "#6c3334", kind="stone", mark="#a45236", mark_shade="#5f2c30", strength=0.6, gloss=0.25), add("bone",
        "#f2e4c6", "#b9a095")
    size = Curve1([(0, 0.020), (0.16, 0.030), (0.34, 0.056), (0.60, 0.096), (0.82, 0.092), (0.95, 0.055), (1, 0.010)])
    tube(s, [(0, 0, -0.10), (0.012, 0, -0.10 - length * 0.4), (0.020, 0, -0.10 - length * 0.75), (0.005, 0, -0.10 - length)], lambda t: size(t), 22,
        skin, 30, tint=0.0)
    tube(s, [(0, 0, -0.03), (0, 0, -0.12)], 0.017, 10, bone, 4, tint=0.0)
    tube(s, [(0, 0, 0.0), (0, 0, -0.05)], 0.004, 6, M.rope, 3)
    for z in (0.42, 0.62, 0.80):
        r = size(z) * 1.03
        lathe(s, [(r, -0.0035), (r + 0.0035, 0), (r, 0.0035)], place(0.015, 0, -0.10 - length * z, roll=6), 22, M.rope, tint=0.0)
    return s


def sausages(count=5, seed=0, drop=0.16, link=0.115):
    """Sausages on their string: links hanging in a garland from the origin along x."""
    s = Shape("sausages", seed)
    skin = add("sausage", "#b04a38", "#6b2834", gloss=0.5)
    total = count * link
    half = total * 0.42
    pts = [Vector((-half + 2 * half * i / count, 0, -drop * 4 * (i / count) * (1 - i / count) - 0.01)) for i in range(count + 1)]
    for a, b in zip(pts, pts[1:]):
        middle = (a + b) / 2 - Z * 0.010
        size = Curve1([(0, 0.004), (0.07, 0.013), (0.20, 0.022), (0.5, 0.024), (0.80, 0.022), (0.93, 0.013), (1, 0.004)])
        tube(s, [a, middle, b], lambda t, size=size: size(t), 14, skin, 20, vary=0.08)
    return s


def braid(length=0.42, seed=0):
    """A plait of garlic hanging from the origin."""
    s = Shape("garlic", seed)
    skin, stalk = add("garlic", "#f4ead9", "#b9a3ae"), M["straw-old"]
    tube(s, [(0, 0, 0), (0.006, 0, -length * 0.5), (0, 0, -length)], 0.012, 8, stalk, 14)
    for i in range(12):
        z = -0.07 - (length - 0.09) * i / 11
        a = math.radians(270 + (62 if i % 2 else -62) * (0.4 + 0.6 * ((i * 0.37) % 1)))
        c = Vector((0.036 * math.cos(a), 0.030 * math.sin(a), z))
        lathe(s, [(0.004, 0.034), (0.010, 0.020), (0.027, 0.006), (0.030, -0.006), (0.020, -0.020), (0.0, -0.023)][::-1], Matrix.Translation(c), 14,
            skin, vary=0.10)
    return s


def scales(high=0.36, seed=0):
    """A shopkeeper's balance: a pillar, a beam, two pans on their chains, one a little lower."""
    s = Shape("scales", seed)
    lathe(s, [(0.075, 0.0), (0.078, 0.012), (0.050, 0.026), (0.016, 0.040), (0.011, 0.06), (0.011, high * 0.90), (0.018, high * 0.93),
        (0.014, high * 0.97), (0.0, high)], None,
        24, M.brass, tint=0.0)
    tip = math.radians(5)
    a, b = Vector((-0.17 * math.cos(tip), -0.004, high * 0.91 - 0.17 * math.sin(tip))), Vector((0.17 * math.cos(tip), -0.004,
        high * 0.91 + 0.17 * math.sin(tip)))
    tube(s, [a, a.lerp(b, 0.5) + Z * 0.014, b], lambda t: 0.0055 + 0.004 * math.sin(math.pi * t), 8, M.brass, 14, tint=0.0)
    for end in (a, b):
        down = high * 0.52
        for k in range(3):
            t = 2 * math.pi * k / 3 + 0.5
            tube(s, [end, end + Vector((0.066 * math.cos(t), 0.066 * math.sin(t), -down))], 0.0018, 5, M.brass, 2)
        lathe(s, [(0.0, -0.022), (0.046, -0.014), (0.070, 0.0), (0.073, 0.002), (0.050, -0.010), (0.0, -0.016)], Matrix.Translation(end - Z * down),
            22, M.brass, tint=0.04)
    return s


def stove(room, at, turn=0.0):
    """A pot-bellied iron stove on its feet, its door's grid aglow, the pipe up into the ceiling. Returns where its fire is."""
    base = place(at[0], at[1], 0, turn=turn)
    s = Shape("stove", 1)
    iron, dark = M["iron-dark"], M.iron
    lathe(s, [(0.24, 0.20), (0.27, 0.22), (0.27, 0.27), (0.23, 0.30), (0.20, 0.36), (0.255, 0.48), (0.285, 0.62), (0.270, 0.76), (0.215, 0.88),
        (0.205, 0.93), (0.275, 0.95), (0.285, 0.97),
        (0.285, 1.00), (0.0, 1.005)], base, 40, iron, tint=0.0)
    for z in (0.315, 0.905):
        lathe(s, [(0.222, z - 0.018), (0.240, z - 0.012), (0.240, z + 0.012), (0.222, z + 0.018)], base, 36, dark, tint=0.0)
    for k in range(4):
        a = math.radians(45 + 90 * k)
        c, d = math.cos(a), math.sin(a)
        tube(s, [base @ Vector((0.20 * c, 0.20 * d, 0.23)), base @ Vector((0.29 * c, 0.29 * d, 0.16)), base @ Vector((0.27 * c, 0.27 * d, 0.05)),
            base @ Vector((0.31 * c, 0.31 * d, 0.008))], lambda t: 0.034 - 0.014 * t, 10, dark, 14, tint=0.0)
    room.put(s)
    glow = Shape("stove-glow", 1)
    glow.part(0.0)
    n = 16

    def on(u, v, out):                                                    # the belly's front, u and v over the door
        z = 0.62 + v * 0.115
        r = 0.285 - 0.35 * (z - 0.62) ** 2 * 6 + out
        a = math.radians(270) + u * 0.125 / r
        return base @ Vector((r * math.cos(a), r * math.sin(a), z))
    rim = [(math.cos(2 * math.pi * k / n), math.sin(2 * math.pi * k / n)) for k in range(n)]
    glow.fan(glow.add([on(0.80 * u, 0.80 * v, 0.006) for u, v in rim]), on(0, 0, 0.010), M["flame-mid"])
    room.put(glow, shadow=False)
    s = Shape("stove-door", 1)
    s.part(0.0)
    rows = [s.add([on(k * u, k * v, o) for u, v in rim]) for k, o in ((1.06, 0.0), (1.02, 0.024), (0.82, 0.026), (0.78, 0.008))]
    for a, b in zip(rows, rows[1:]):
        s.bridge(a, b, dark)
    for u in (-0.42, 0.0, 0.42):
        h = 0.80 * math.sqrt(1 - (u / 0.86) ** 2)
        tube(s, [on(u, -h, 0.020), on(u, 0, 0.024), on(u, h, 0.020)], 0.010, 8, dark, 8, tint=0.0)
    tube(s, [on(1.04, 0.2, 0.02), on(1.20, 0.1, 0.05), on(1.24, -0.25, 0.05)], 0.009, 8, M.steel, 8, tint=0.0)
    room.put(s)
    return base


def stool(high=0.46, wide=0.17, seed=0):
    """A three-legged stool."""
    s = Shape("stool", seed)
    lathe(s, [(0.0, high - 0.035), (wide * 0.95, high - 0.035), (wide, high - 0.026), (wide, high - 0.008), (wide * 0.94, high),
        (0.0, high - 0.004)], None, 28, M.wood, tint=0.04)
    for k in range(3):
        a = math.radians(30 + 120 * k)
        timber(s, (wide * 0.60 * math.cos(a), wide * 0.60 * math.sin(a), high - 0.03), (wide * 1.05 * math.cos(a), wide * 1.05 * math.sin(a), 0),
            0.036, 0.036, mat=M.wood)
    return s


def broom(high=1.25, seed=0):
    """A besom standing on its twigs."""
    s = Shape("broom", seed)
    tube(s, [(0, 0, high * 0.26), (0.006, 0, high * 0.6), (0, 0, high)], 0.013, 10, M.wood, 14)
    for i in range(26):
        a, r = 2.399 * i, math.sqrt((i + 0.5) / 26)
        foot = Vector((0.085 * r * math.cos(a), 0.055 * r * math.sin(a), 0.0 + 0.02 * s.rng.random()))
        top = Vector((0.026 * r * math.cos(a), 0.024 * r * math.sin(a), high * 0.31))
        tube(s, [foot, foot.lerp(top, 0.55) + Vector((0.016 * r * math.cos(a), 0, 0)), top], 0.0058, 5, M["straw-old"] if i % 3 else M.bark, 6,
            vary=0.16)
    for z in (0.23, 0.275):
        lathe(s, [(0.038 if z > 0.25 else 0.050, high * z - 0.008), (0.042 if z > 0.25 else 0.054, high * z),
            (0.038 if z > 0.25 else 0.050, high * z + 0.008)], None, 14, M.rope,
            tint=0.0)
    return s


def snowshoe(long_=0.62, wide=0.22, seed=0):
    """A snowshoe hanging from its toe at the origin: a bent frame, a net."""
    s = Shape("snowshoe", seed)
    half = Curve1([(0, 0.02), (0.05, 0.42), (0.18, 0.86), (0.36, 1.0), (0.62, 0.72), (0.85, 0.22), (1, 0.04)])
    rim = [Vector((half(t) * wide / 2, 0, -t * long_)) for t in (k / 26 for k in range(27))]
    tube(s, rim + [Vector((-p.x, 0, p.z)) for p in rim[::-1]], 0.0095, 8, M.wood, 90)
    net = M.rope
    for i in range(1, 9):
        t = 0.08 + 0.62 * i / 9
        w = half(t) * wide / 2
        tube(s, [Vector((-w, 0.002, -t * long_)), Vector((w, 0.002, -t * long_))], 0.0022, 5, net, 2)
    for i in range(-3, 4):
        x = i * wide * 0.12
        ts = [t for t in (k / 60 for k in range(61)) if half(t) * wide / 2 > abs(x)]
        tube(s, [Vector((x, 0.004, -min(ts) * long_)), Vector((x * 0.7, 0.004, -min(max(ts), 0.74) * long_))], 0.0022, 5, net, 2)
    for t in (0.26, 0.60):
        w = half(t) * wide / 2
        timber(s, (-w, 0, -t * long_), (w, 0, -t * long_), 0.022, 0.012, mat=M.wood, bevel=0.003)
    return s


def stick(high=1.05, seed=0, crook=True):
    """A walking stick on its tip, its head bent."""
    s = Shape("stick", seed)
    end = [(0, 0, high * 0.92), (0.02, 0, high * 0.99), (0.07, 0, high), (0.105, 0, high * 0.955)] if crook else [(0, 0, high)]
    tube(s, [(0, 0, 0), (0.004, 0, high * 0.5)] + end, 0.0125, 10, M.wood, 36)
    return s


def boot(size=1.0, mat=None, seed=0):
    """A boot standing, its toe to the left and front."""
    s = Shape("boot", seed)
    mat = M.leather if mat is None else mat
    leg = Curve1([(0, 0.046), (0.25, 0.048), (0.6, 0.050), (1, 0.062)])
    tube(s, [(0, 0, 0.045), (0, 0, 0.13), (0.004, 0, 0.22), (0.006, 0, 0.30)], lambda t: leg(t) * size, 18, mat, 14, tint=0.0)
    foot = Curve1([(0, 0.034), (0.3, 0.046), (0.62, 0.044), (0.86, 0.042), (1, 0.014)])
    tube(s, [(0.035, 0, 0.045), (-0.03, 0, 0.050), (-0.10, 0, 0.040), (-0.165, 0, 0.034)], lambda t: foot(t) * size, 18, mat, 16, tint=0.0, flat=0.86)
    plate(s, [(x, y) for x, y in ((0.052, -0.026), (0.052, 0.026), (-0.02, 0.036), (-0.10, 0.044), (-0.17, 0.028), (-0.182, 0.0), (-0.17, -0.028),
        (-0.10, -0.044),
        (-0.02, -0.036))], 0.020, place(0, 0, 0.008, tip=-90), M["leather-dark"], tint=0.0)
    lathe(s, [(0.060 * size, 0.27), (0.068 * size, 0.275), (0.069 * size, 0.305), (0.060 * size, 0.31)], None, 18, M["leather-dark"], tint=0.0)
    return s


def rug(wide=1.9, deep=1.2, seed=0):
    """A woven rug in the region's cloth and trim, its fringe at both ends (left and right)."""
    s = Shape("rug", seed)
    cream = add("rug-cream", "#efdfbb", "#ac9290")
    bands = [(1.0, M.cloth), (0.90, M.trim), (0.86, M.cloth), (0.70, cream), (0.665, M.cloth)]
    n = 40
    for i, (k, mat) in enumerate(bands):
        s.part(0.0, smooth=True, line=i == 0)
        w, d = wide / 2 * (1 - (1 - k) * deep / wide), deep / 2 * k
        up = 0.010 + 0.0008 * i
        rows = []
        for j in range(9):
            y = -d + 2 * d * j / 8
            rows.append(s.add([Vector((-w + 2 * w * q / n, y + 0.008 * math.sin(4 * (-w + 2 * w * q / n)),
                up + 0.004 * math.sin(7 * (-w + 2 * w * q / n) + 2 * y))) for q in range(n + 1)]))
        for a, b in zip(rows, rows[1:]):
            s.bridge(a, b, mat, closed=False)
    for x in range(-3, 4):                                               # a row of lozenges down the middle
        for k, mat in ((1.0, M.trim), (0.55, cream)):
            s.part(0.0, line=False)
            c = Vector((x * wide * 0.105, 0, 0.0185 if k == 1 else 0.0195))
            s.face(s.add([c + Vector((dx * wide * 0.043 * k, dy * deep * 0.20 * k, 0)) for dx, dy in ((1, 0), (0, 1), (-1, 0), (0, -1))]), mat)
    for side in (-1, 1):
        for i in range(34):
            y = deep / 2 * (i / 33 * 2 - 1) * 0.98
            timber(s, (side * wide / 2, y, 0.007), (side * (wide / 2 + 0.05 + s.r(0.012)), y + s.r(0.010), 0.004), 0.010, 0.006, mat=cream,
                bevel=0.001, rings=2)
    return s


def shelves(room, x0, x1, z0, tops, wall, deep=0.30, uprights=4, back=None, cornice=True, name="shelves", crown=0.10):
    """A wall of shelves: `tops` the heights of its boards, posts between its bays, boards behind. Returns the bays' (x0, x1)."""
    s = Shape(name, 1)
    front = wall - deep
    back = M.wood if back is None else back
    top = tops[-1]
    n = max(3, round((x1 - x0) / 0.17))
    s.part(-0.3)
    s.face(s.add([(x0, wall - 0.012, z0), (x1, wall - 0.012, z0), (x1, wall - 0.012, top), (x0, wall - 0.012, top)]), M.beam)
    for i in range(n):                                                    # the boards behind, darker by their place
        x = x0 + (x1 - x0) * (i + 0.5) / n
        timber(s, (x, wall - 0.020, z0), (x, wall - 0.020, top), (x1 - x0) / n - 0.006, 0.018, up=Y, mat=back, bevel=0.003, vary=0.07)
    xs = [x0 + (x1 - x0) * i / uprights for i in range(uprights + 1)]
    for x in xs:
        timber(s, (x, (front + wall) / 2, z0), (x, (front + wall) / 2, top), 0.045, deep, up=Y, mat=M.beam, bevel=0.007, vary=0.05)
    for z in tops:
        timber(s, (x0 - 0.02, (front + wall) / 2, z - 0.016), (x1 + 0.02, (front + wall) / 2, z - 0.016), deep + 0.02, 0.032, mat=M.beam,
            bevel=0.006, vary=0.05, wobble=0.002)
    if cornice:
        for i, (dy, dz, h) in enumerate(((0.03, 0.010, 0.05), (0.055, 0.048, 0.036))):
            timber(s, (x0 - 0.05 - dy, front - dy / 2 + 0.03, top + dz), (x1 + 0.05 + dy, front - dy / 2 + 0.03, top + dz), 0.10 + dy, h, mat=M.beam,
                bevel=0.010, vary=0.04)
    room.put(s)
    return [(a + 0.030, b - 0.030) for a, b in zip(xs, xs[1:])]


def counter(room, x0, x1, y0, y1, high=0.95, panels=5, name="counter", mat=None, front=None):
    """A shop's counter: a thick worn top, panelled front between posts, a foot board."""
    mat = M.wood if mat is None else mat
    s = Shape(name, 1)
    timber(s, (x0 - 0.05, (y0 + y1) / 2 - 0.02, high - 0.032), (x1 + 0.05, (y0 + y1) / 2 - 0.02, high - 0.032), y1 - y0 + 0.12, 0.064, mat=mat,
        bevel=0.014, wobble=0.003, vary=0.0)
    room.put(s)
    s = Shape(name + "-front", 1)
    block(s, ((x0 + x1) / 2, (y0 + y1) / 2 + 0.03, (high - 0.07) / 2), (x1 - x0, y1 - y0 - 0.06, high - 0.07), mat=M.beam, bevel=0.004, tint=-0.05)
    xs = [x0 + (x1 - x0) * i / panels for i in range(panels + 1)]
    for x in xs:
        timber(s, (x, y0 + 0.01, 0.08), (x, y0 + 0.01, high - 0.07), 0.085, 0.045, up=Y, mat=M.beam, bevel=0.008, vary=0.05)
    for z, h in ((0.055, 0.11), (high - 0.105, 0.075)):
        timber(s, (x0 - 0.04, y0 + 0.005, z), (x1 + 0.04, y0 + 0.005, z), 0.05, h, mat=M.beam, bevel=0.008, vary=0.04)
    for a, b in zip(xs, xs[1:]):
        k = max(2, round((b - a) / 0.14))
        for i in range(k):
            x = a + 0.04 + (b - a - 0.08) * (i + 0.5) / k
            timber(s, (x, y0 + 0.030, 0.10), (x, y0 + 0.030, high - 0.13), (b - a - 0.08) / k - 0.004, 0.020, up=Y,
                mat=mat if front is None else front, bevel=0.004, vary=0.10)
    room.put(s)


def drawers(room, x0, x1, z0, z1, wall, deep, cols, rows, seed=1, name="drawers"):
    """A chest of small drawers, each with a paper label and a brass knob; one or two not quite shut."""
    s = Shape(name, seed)
    front = wall - deep
    block(s, ((x0 + x1) / 2, (front + wall) / 2 + 0.02, (z0 + z1) / 2), (x1 - x0, deep - 0.04, z1 - z0), mat=M.beam, bevel=0.004, tint=-0.08)
    paper, line = add("label", "#f6ead0", "#c4ab96"), add("page-ink", "#8d7060", "#6b5358")
    w, h = (x1 - x0) / cols, (z1 - z0) / rows
    for r in range(rows):
        for c in range(cols):
            x, z = x0 + w * (c + 0.5), z0 + h * (r + 0.5)
            out = s.rng.choice((0, 0, 0, 0, 0, 0, 0.012, 0.05))
            y = front + 0.014 - out
            block(s, (x, y, z), (w - 0.016, 0.030, h - 0.016), mat=M.wood, bevel=0.007, vary=0.12)
            if out > 0.03:
                block(s, (x, y + 0.03, z - 0.004), (w - 0.026, 0.06, h - 0.026), mat=M.beam, bevel=0.002, tint=-0.1)
            y -= 0.0165
            s.part(0.0)
            s.face(s.add([Vector((x + u * w * 0.24, y, z + h * (0.20 + v * 0.13))) for u, v in ((-1, -1), (1, -1), (1, 1), (-1, 1))]), paper)
            s.part(0.0, line=False)
            s.face(s.add([Vector((x + u * w * 0.15 * s.rng.uniform(0.7, 1.1), y - 0.001, z + h * (0.20 + v * 0.028))) for u,
                v in ((-1, -1), (1, -1), (1, 1), (-1, 1))]), line)
            lathe(s, [(0.0, 0.0), (0.006, 0.0), (0.006, 0.012), (0.013, 0.018), (0.013, 0.026), (0.0, 0.031)], place(x, y, z - h * 0.16, tip=90), 12,
                M.brass, tint=0.0)
    room.put(s)


def mortar(size=0.10, mat=None, seed=0):
    """A mortar with its pestle leaning in it."""
    s = Shape("mortar", seed)
    mat = add("marble", "#eae6e0", "#a59fb2", kind="stone", mark="#d8d3d0", mark_shade="#968fa6", strength=0.6) if mat is None else mat
    lathe(s, [(size * 0.52, 0.0), (size * 0.56, size * 0.12), (size * 0.44, size * 0.26), (size * 0.62, size * 0.55), (size * 0.86, size * 1.10),
        (size * 0.92, size * 1.24),
        (size * 0.78, size * 1.24), (size * 0.60, size * 0.80), (0.0, size * 0.62)], None, 30, mat, tint=0.0)
    tube(s, [(size * 0.10, 0, size * 0.75), (size * 0.75, -size * 0.1, size * 1.55), (size * 1.15, -size * 0.15, size * 2.05)],
        lambda t: size * (0.20 - 0.09 * min(1, t * 1.6) + 0.05 * max(0,
        t - 0.8) * 5), 12, mat, 16, tint=0.06)
    return s


def hourglass(high=0.24, seed=0):
    """An hourglass in its frame, half run."""
    s = Shape("hourglass", seed)
    clear, light = glass()
    sand = add("sand", "#ecc274", "#a9753f")
    r = high * 0.23
    for z in (0.0, high * 0.93):
        lathe(s, [(0.0, z), (r * 1.35, z), (r * 1.40, z + high * 0.02), (r * 1.35, z + high * 0.07), (0.0, z + high * 0.07)], None, 22, M.wood,
            tint=0.0)
    for k in range(3):
        a = math.radians(30 + 120 * k)
        tube(s, [(r * 1.18 * math.cos(a), r * 1.18 * math.sin(a), high * 0.05), (r * 1.18 * math.cos(a), r * 1.18 * math.sin(a), high * 0.95)],
            0.007, 8, M.brass, 4)
    body = [(r * 0.9, high * 0.08), (r, high * 0.16), (r * 0.8, high * 0.34), (r * 0.12, high * 0.50), (r * 0.8, high * 0.66), (r, high * 0.84),
        (r * 0.9, high * 0.92)]
    back_half(s, body, clear)
    lathe(s, [(r * 0.86, high * 0.085), (r * 0.93, high * 0.16), (r * 0.5, high * 0.27), (0.0, high * 0.33)], None, 22, sand, tint=0.0)
    lathe(s, [(0.004, high * 0.50), (r * 0.60, high * 0.62), (r * 0.72, high * 0.68), (0.0, high * 0.68)], None, 22, sand, tint=0.0)
    return s


def still(room, at, turn=0.0, brew=("#7fd06a", "#3f7f5a"), size=1.0):
    """A copper still over a little flame: the round pot, its swan's neck, the worm's cask, a flask that takes the drops."""
    base = place(at[0], at[1], at[2], turn=turn, size=size)
    s = Shape("still", 1)
    for k in range(3):                                                    # its trivet
        a = math.radians(90 + 120 * k)
        tube(s, [base @ Vector((0.10 * math.cos(a), 0.10 * math.sin(a), 0.115)), base @ Vector((0.125 * math.cos(a), 0.125 * math.sin(a), 0.0))],
            0.007, 8, M["iron-dark"], 3)
    lathe(s, [(0.105, 0.110), (0.115, 0.112), (0.115, 0.122), (0.105, 0.124)], base, 28, M["iron-dark"], tint=0.0)
    lathe(s, [(0.05, 0.118), (0.105, 0.135), (0.135, 0.185), (0.128, 0.240), (0.085, 0.290), (0.052, 0.305)], base, 34, M.copper, tint=0.0)
    lathe(s, [(0.058, 0.298), (0.062, 0.306), (0.058, 0.318), (0.048, 0.330), (0.055, 0.375), (0.040, 0.420), (0.022, 0.440)], base, 28, M.copper,
        tint=0.06)
    neck = [(0, 0, 0.425), (0.012, 0, 0.480), (0.085, 0, 0.505), (0.200, 0, 0.430), (0.300, 0, 0.330)]
    tube(s, [base @ Vector(p) for p in neck], lambda t: (0.021 - 0.009 * t) * size, 12, M.copper, 30, tint=0.03)
    room.put(s)
    flame = Shape("still-flame", 1)
    for w, h, mat in ((0.022, 0.085, "flame-out"), (0.014, 0.055, "flame-in")):
        lathe(flame, [(0.0, 0.028), (w * 0.8, 0.036), (w, 0.050), (w * 0.55, 0.030 + h * 0.62), (0.0, 0.030 + h)], base, 12, M[mat], tint=0.0)
    room.put(flame, shadow=False)
    s = Shape("still-lamp", 1)
    lathe(s, [(0.045, 0.0), (0.050, 0.010), (0.038, 0.028), (0.0, 0.032)], base, 20, M.brass, tint=0.0)
    room.put(s)
    s = Shape("still-flask", 1)
    clear, light = glass()
    fill = add(f"brewing-{brew[0]}", *brew, glow=0.55)
    here = base @ place(0.325, 0, 0)
    body = [(0.050, 0.0), (0.088, 0.018), (0.098, 0.065), (0.080, 0.110), (0.030, 0.145), (0.024, 0.215), (0.030, 0.222)]
    first = len(s.v)
    back_half(s, body, clear)
    lathe(s, [(0.046, 0.003), (0.082, 0.020), (0.091, 0.065), (0.088, 0.082), (0.0, 0.082)], None, 28, fill, tint=0.0)
    glint(s, body[1:4], light)
    s.moved(here, first)
    room.put(s)
    return base


def plant(high=0.32, wide=0.20, seed=0, kind="leafy", pot=0.085, colours=("herb", "herb"), flower=None):
    """A plant in a clay pot: `kind` leafy (broad leaves), fern (long bent fronds), stem (upright with leaves in pairs)."""
    s = Shape("plant", seed)
    lathe(s, [(pot * 0.66, 0.0), (pot * 0.90, pot * 1.30), (pot * 1.04, pot * 1.32), (pot * 1.06, pot * 1.62), (pot * 0.92, pot * 1.63),
        (pot * 0.88, pot * 1.45), (0.0, pot * 1.42)], None, 26, M.clay,
        tint=0.0)
    foot = pot * 1.45
    mats = [M[c] if isinstance(c, str) else c for c in colours]
    if kind == "stem":
        for i in range(7):
            a, r = 2.399 * i, pot * 0.55 * math.sqrt(i / 7)
            root = Vector((r * math.cos(a), r * math.sin(a), foot))
            tip = root + Vector((wide * 0.55 * math.cos(a) * (0.4 + r / pot), wide * 0.4 * math.sin(a), (high - foot) * s.rng.uniform(0.72, 1.0)))
            tube(s, [root, root.lerp(tip, 0.5) + Z * 0.02, tip], 0.0035, 6, mats[0], 8)
            for j in range(5):
                at = root.lerp(tip, 0.28 + 0.17 * j)
                for side in (-1, 1):
                    way = Vector((side * math.cos(a + 0.9 * j), 0.5 * math.sin(a + 0.9 * j), 0.45))
                    leaf(s, at, way, wide * 0.24 * (1.1 - 0.12 * j), mats[(i + j) % len(mats)])
            if flower is not None and i % 2 == 0:
                bloom(s, tip, wide * 0.13, flower)
    elif kind == "fern":
        for i in range(17):
            a = 2.399 * i
            up = 0.35 + 0.65 * ((i * 0.618) % 1)
            tip = Vector((wide * math.cos(a) * (1.15 - 0.4 * up), wide * 0.7 * math.sin(a), foot + (high - foot) * up * 0.8))
            blade(s, Vector((0, 0, foot)), Vector((tip.x * 0.5, tip.y * 0.5, foot + (high - foot) * (0.4 + 0.6 * up))), tip, wide * 0.13,
                mats[i % len(mats)])
    else:
        for i in range(19):
            a = 2.399 * i
            up = ((i * 0.618) % 1)
            at = Vector((wide * 0.55 * math.cos(a) * (1 - 0.5 * up), wide * 0.40 * math.sin(a) * (1 - 0.5 * up),
                foot + (high - foot) * (0.10 + 0.72 * up)))
            tube(s, [Vector((0, 0, foot)), at], 0.003, 5, mats[0], 3)
            leaf(s, at, Vector((math.cos(a), 0.8 * math.sin(a), 0.35 + 0.5 * up)), wide * 0.42, mats[i % len(mats)], broad=0.62)
        if flower is not None:
            for i in range(5):
                a = 2.399 * i + 0.5
                bloom(s, Vector((wide * 0.55 * math.cos(a) * (i / 5), -0.05 * i / 5, high * (0.82 + 0.05 * (i % 3)))), wide * 0.17, flower)
    return s


def leaf(s, at, way, length, mat, broad=0.42):
    """A leaf from its foot along `way`, folded a little along its middle."""
    way = way.normalized()
    side = way.cross(Z)
    side = X if side.length < 0.1 else side.normalized()
    up = side.cross(way)
    s.part(vary=0.14, smooth=True)
    rows = []
    for k, w in ((0.0, 0.05), (0.22, 0.72), (0.45, 1.0), (0.72, 0.66), (0.90, 0.26), (1.0, 0.02)):
        c = at + way * length * k - up * length * 0.22 * k * k
        half = length * broad * w / 2
        rows.append(s.add([c + side * half + up * half * 0.35, c, c - side * half + up * half * 0.35]))
    for a, b in zip(rows, rows[1:]):
        s.bridge(a, b, mat, closed=False)


def blade(s, a, b, c, wide, mat):
    """A long bent leaf from a over b to c."""
    path, share = spline_path([a, b, c], 12)
    side = (c - a).cross(Z)
    side = X if side.length < 0.02 else side.normalized()
    s.part(vary=0.14, smooth=True)
    rows = [s.add([p + side * wide * w, p - Z * wide * 0.2 * w, p - side * wide * w]) for p,
        w in ((p, 0.5 * math.sin(math.pi * min(1, t * 0.92 + 0.08)) ** 0.7) for p, t in zip(path,
        share))]
    for r0, r1 in zip(rows, rows[1:]):
        s.bridge(r0, r1, mat, closed=False)


def bloom(s, at, size, mat):
    """A small flower: five petals and an eye, its face to the viewer."""
    for k in range(5):
        a = math.radians(90 + 72 * k)
        s.part(vary=0.08, smooth=True)
        ellipsoid(s, at + Vector((size * 0.52 * math.cos(a), -0.004, size * 0.52 * math.sin(a))), X * size * 0.36, Y * size * 0.12, Z * size * 0.36,
            mat, 10, 6)
    s.part(0.0, smooth=True)
    ellipsoid(s, at + Vector((0, -size * 0.14, 0)), X * size * 0.24, Y * size * 0.14, Z * size * 0.24, M.trim, 10, 6)
