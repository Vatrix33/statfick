# The Magic Tower's sanctum (GM7 step D8; the old room `archmageSanctum`, Docs/Game/Survey/magic-towers.md, 9, was a placeholder: a tall leaded
# window with a rose over it, bookcases with a gallery, two pillars, an orrery, a glowing circle, a bench with rune stones, a rack of staffs, a
# lectern, floating candles and books). All of it is here, in the round chamber at the top of a tower: dark stone, books to the ceiling to both
# sides of the window, and the gallery that runs along them.
#
# It is built in all four families: stone, wood, beams, cloth and trim are the region's own (tones.REGIONS), the dark stone is drawn from it
# (`dimmed`). Only magic has colours of its own (magic.py).
import math

from mathutils import Matrix, Vector

import country
import emporium
import magic
import masonry
import stage
import things
import wares
from kit import Shape, X, Y, Z, block, ellipsoid, lathe, place, smoothstep, sweep, timber, tube
from room import Room
from stage import spot
from tones import M, OTHER, REGIONS, add, mixed

MIDDLE, ROUND = Vector((-0.22, 5.30, 0)), 4.80                    # the chamber's middle and how far its wall stands from it
TOPMOST = 4.5
BAY = 1.30                                                        # half the window's bay along the wall
WINDOW = (-0.74, 0.92, 0.74, 1.88, 1.12)                          # along the wall from its middle
CASE, DEEP = 0.72, 0.30                                           # a bookcase's width along the wall and its depth
GALLERY, OUT = 2.00, 0.66                                         # the gallery's floor and how far it stands out
HEART, REACH = Vector((-0.02, 5.98, 0)), 1.18                      # the magic circle's middle and its radius
BENCH = (-3.22, -1.42, 6.62, 7.20)
HIGH = 0.80
CARVED = Vector((-2.36, 6.86, HIGH + 0.035))                       # the stone the carver works on, on its bag of sand
LECTERN = Vector((1.58, 7.28, 0))                                  # the readers stand by it: moved, it takes them along
ORRERY = Vector((1.86, 8.35, 2.42))
RACK = 3.95                                                       # where the staffs stand, along the wall
OUT_RACK = 0.84                                                   # and how far out: clear of the gallery's edge (OUT + 0.03) over them
BLUE = "magic-water"
# The candles in the air by the picture's points and their distance; the first three burn at every hour.
CANDLES = ((990, 192, 7.00), (1046, 166, 7.40), (1086, 122, 8.00), (62, 262, 6.90), (118, 205, 7.60), (330, 236, 7.40), (452, 232, 8.30),
    (524, 176, 7.90), (742, 212, 8.60), (786, 132, 8.90), (842, 108, 8.40), (1190, 44, 8.60))
BOOKS = ((548, 338, 7.60, 14, 50, -6), (478, 92, 8.05, -12, 46, 9))                    # open in the air: x, y, depth, turn, tip, roll
STAFFS = (("ruby", "hellmade", "hellmade", "fire"), ("sapphire", "church-of-talos", "church-of-talos", "lightning"),
    ("jade", "elven", "elven", "nature"), ("obsidian", "vampiric", "plain", "dark"),
    ("lapis-lazuli", "institute-of-magic", "dwarven", "ice"), ("topaz", "church-of-talos", "church-of-talos", "holy"))


def dimmed(colour, high):
    """A tone drawn toward the violet of the shadows until it is no brighter than `high` (0 to 255): a dark land's stone needs less of it."""
    for k in range(20):
        made = mixed(colour, "#2a2438", k * 0.05)
        r, g, b = (int(made[i:i + 2], 16) for i in (1, 3, 5))
        if 0.30 * r + 0.59 * g + 0.11 * b <= high:
            break
    return made


def on_wall(u, z, out):
    """A place on the round wall: `u` along it from the middle to the right, `out` into the room."""
    a = u / ROUND
    return Vector((MIDDLE.x + (ROUND - out) * math.sin(a), MIDDLE.y + (ROUND - out) * math.cos(a), z))


def turned(u, z, out, turn=0.0, **more):
    """The matrix of a thing that stands before the wall at `u` and looks into the room."""
    p = on_wall(u, z, out)
    return place(p.x, p.y, p.z, turn=-math.degrees(u / ROUND) + turn, **more)


def band(s, profile, u0, u1, mat, tint=0.0, line=True):
    """A ledge that follows the wall: its section (out, z), from u0 to u1."""
    n = max(2, round(abs(u1 - u0) / 0.16))
    s.part(tint, smooth=False, line=line)
    rows = [s.add([on_wall(u0 + (u1 - u0) * k / n, z, out) for k in range(n + 1)]) for out, z in profile]
    for a, b in zip(rows, rows[1:] + rows[:1]):
        s.bridge(a, b, mat, closed=False)
    for k in (0, n):
        s.face([row[k] for row in (rows if k else rows[::-1])], mat)


def shell(room):
    ash = M["sanctum-stone"]
    u1 = BAY + 0.02
    masonry.wall(room, "wall", on_wall, (-u1, -0.1, u1, TOPMOST), WINDOW, M["sanctum-joint"], 0.44)
    masonry.ashlar(room, "ashlar", on_wall, (-u1, 0.0, u1, 3.60), [WINDOW], ash, 0.50, 0.277, 0.028, 8, 0.10, 0.10)
    masonry.surround(room, "stones", on_wall, WINDOW, M["sanctum-pale"], 0.16, 0.055, 11, 15, sill=None)
    s = Shape("wall-behind", 1)                                           # behind the bookcases, never seen: it keeps the daylight out
    for side in (-1, 1):
        s.part(0.0)
        n = 22
        rows = [s.add([on_wall(side * (BAY + 5.0 * k / n), z, 0.0) for k in range(n + 1)]) for z in (-0.1, TOPMOST)]
        s.bridge(rows[0], rows[1], M.beam, closed=False)
    s.part(0.0)
    s.face(s.add([on_wall(ROUND * math.pi * k / 12, TOPMOST, 0) for k in range(24)]), M.beam)
    room.put(s)
    end = on_wall(ROUND * math.pi / 2 - 0.05, 0, 0)
    room.dark(2 * MIDDLE.x - end.x, end.x, -1.0, end.y + 0.02, TOPMOST)
    for side in (-1, 1):                                                  # two pillars, their ribs going up to the crown
        p = on_wall(side * (BAY + 0.06), 0, 0.42)
        to = on_wall(side * BAY, 0, ROUND * 0.86)
        masonry.pillar(room, p.x, p.y, 0.135, 2.86, M["sanctum-pale"], f"pillar-{side}", [(to.x, to.y, 4.42)])
    s = Shape("plinth", 1)
    band(s, [(0.0, 0.0), (0.09, 0.0), (0.09, 0.20), (0.06, 0.24), (0.0, 0.24)], -BAY + 0.1, BAY - 0.1, ash)
    room.put(s)
    floor(room)


def floor(room):
    """Rings of dark flags about the circle's heart, the circle itself laid out in one round of darker stone."""
    s = Shape("floor-bed")
    s.part(0.0)
    s.face(s.add([Vector((MIDDLE.x + 6 * math.sin(a), MIDDLE.y + 7.6 * math.cos(a),
        -0.014)) for a in (2 * math.pi * k / 40 for k in range(40))][::-1]), M["sanctum-joint"])
    room.put(s)
    s = Shape("floor", 5)
    at = lambda r, a: HEART + Vector((r * math.sin(a), -r * math.cos(a), 0))                                                             # noqa: E731

    def slab(points, mat, gap=0.005):
        c = sum(points, Vector((0, 0, 0))) / len(points)
        s.part(s.r(0.08), smooth=False)
        low = s.add([p + (c - p).normalized() * gap + Z * -0.014 for p in points])
        top = s.add([p + (c - p).normalized() * (gap + 0.008) + Z * (0.001 + s.r(0.0010)) for p in points])
        s.bridge(low, top, mat)
        s.face(top, mat)
    ring = lambda r, a, b, n=4: [at(r, a + (b - a) * k / n) for k in range(n + 1)]                                                       # noqa: E731
    inner = REACH + 0.10
    for r0, r1, count in ((0.0, 0.46, 1), (0.46, inner, 12)):
        for k in range(count):
            a, b = 2 * math.pi * k / count, 2 * math.pi * (k + 1) / count
            slab(ring(r1, a, b, 40)[:-1] if count == 1 else ring(r0, a, b) + ring(r1, a, b)[::-1], M["flag-deep"])
    for k in range(24):
        a, b = 2 * math.pi * k / 24, 2 * math.pi * (k + 1) / 24
        slab(ring(inner, a, b) + ring(inner + 0.16, a, b)[::-1], M["sanctum-pale"])
    r0, r = inner + 0.16, 0
    while r0 < 6.4:
        r1, count = r0 + 0.52, round(2 * math.pi * (r0 + 0.26) / 0.72)
        for k in range(count):
            a, b = 2 * math.pi * (k + 0.5 * (r % 2)) / count, 2 * math.pi * (k + 1 + 0.5 * (r % 2)) / count
            p = at((r0 + r1) / 2, (a + b) / 2)
            round_ = (Vector((p.x, p.y, 0)) - MIDDLE).length < ROUND + 0.4
            if p.y > 1.7 and (round_ or p.y < MIDDLE.y and abs(p.x) < 4.9):
                slab(ring(r0, a, b) + ring(r1, a, b)[::-1], M["flag-dark"] if (k * 5 + r * 3) % 7 else M["flag-mid"])
        r0, r = r1, r + 1
    room.put(s)


def circle(room):
    """The blue circle in the floor: rings, the twelve elements' signs between them, and four triangles that make a star of twelve points."""
    s = Shape("circle", 1)
    blue, pale = magic.light("water"), magic.light("ice")
    flat = lambda x, y: HEART + Vector((x, y, 0.006))                                                                                    # noqa: E731
    round_ = lambda r, n=96: [(r * math.cos(2 * math.pi * k / n), r * math.sin(2 * math.pi * k / n)) for k in range(n)]                  # noqa: E731
    for r, wide, mat in ((REACH, 0.030, blue), (REACH - 0.055, 0.010, pale), (REACH * 0.72, 0.022, blue), (REACH * 0.27, 0.016, blue)):
        magic.ribbon(s, round_(r), wide, flat, mat, True)
    inner = REACH * 0.72
    for k in range(4):                                                    # four triangles, a corner under every sign
        corners = [math.radians(30 * k + 120 * q) for q in range(3)]
        magic.ribbon(s, [(inner * math.sin(a), inner * math.cos(a)) for a in corners], 0.012, flat, blue, True)
    for k, element in enumerate(magic.SIGNS):
        a = 2 * math.pi * k / 12
        c = Vector((math.sin(a), -math.cos(a), 0)) * REACH * 0.845
        turn_ = Matrix.Rotation(a, 3, "Z")
        magic.sign(s, element, 0.0078, lambda x, z, c=c, turn_=turn_: HEART + c + turn_ @ Vector((x, z, 0.006)), pale, 2.2)
    room.put(s, shadow=False, ink=False)


def window(room):
    """A tall pointed window: two lancets of small lozenges, some of them tinted, and over them a rose with a petal for each element."""
    u0, z0, u1, spring, rise = WINDOW
    c, y = MIDDLE.x, MIDDLE.y + ROUND + 0.20
    hole = (c + u0, z0, c + u1, spring, rise)
    pale = M["sanctum-pale"]
    s = Shape("tracery", 1)
    line = [Vector((x, y, z)) for x, z in [(hole[0], z0), (hole[0], (z0 + spring) / 2)] + masonry.head(hole, 0.0, 34)
        + [(hole[2], (z0 + spring) / 2), (hole[2], z0)]]
    section = lambda w, d: [(d, -w * 0.4), (d * 0.4, -w), (-d, -w), (-d, w), (d * 0.4, w), (d, w * 0.4)]                                # noqa: E731
    s.part(0.0, smooth=False)
    sweep(s, line, Vector((0, -1, 0)), lambda i: section(0.045, 0.05), mat=pale)
    half = (u1 - u0) / 2
    lancets = [(c - half + 0.02, z0, c - 0.022, 1.47, 0.52), (c + 0.022, z0, c + half - 0.02, 1.47, 0.52)]
    timber(s, (c, y, z0), (c, y, 1.62), 0.055, 0.09, up=Y, mat=pale, bevel=0.012, tint=0.0)
    for lancet in lancets:
        s.part(0.0, smooth=False)
        sweep(s, [Vector((x, y, z)) for x, z in masonry.head(lancet, 0.0, 26)], Vector((0, -1, 0)), lambda i: section(0.026, 0.040), mat=pale)
    middle, r = Vector((c, y, 2.375)), 0.375
    ring = lambda q, out=0.0, n=40: [middle + Vector((q * math.sin(2 * math.pi * k / n), -out, q * math.cos(2 * math.pi * k / n)))       # noqa: E731
        for k in range(n + 1)]
    s.part(0.0, smooth=False)
    sweep(s, ring(r + 0.012), Vector((0, -1, 0)), lambda i: section(0.030, 0.045), mat=pale, cap_start=False, cap_end=False)
    room.put(s)
    lead = add("lead", "#5b5f6c", "#343747")
    s, g = Shape("window-lead", 1), Shape("window-glass", 2)
    for k, element in enumerate(magic.SIGNS):                             # the rose: petals with round ends about a heart of gold
        a, w = 2 * math.pi * k / 12, math.pi / 12 * 0.93
        at = lambda q, t: middle + Vector((q * math.sin(t), 0.004, q * math.cos(t)))                                                     # noqa: E731
        out = [at(0.300 + 0.050 * math.cos(math.pi / 2 * v), a + w * v) for v in (-1, -0.75, -0.5, -0.25, 0, 0.25, 0.5, 0.75, 1)]
        petal = [at(0.115, a - w * 0.8), *out, at(0.115, a + w * 0.8)]
        lit, shade = magic.ELEMENTS[element]
        masonry.pane(g, petal, masonry.glass("rose-" + element, lit, shade))
        tube(s, [p - Y * 0.010 for p in petal + petal[:1]], 0.0050, 5, lead, 34, tint=0.0)
    masonry.pane(g, ring(0.098, 0.0, 24)[:-1], masonry.glass("rose-heart", "#ffe9a0", "#f0bb58"))
    tube(s, ring(0.100, 0.010, 24), 0.0060, 5, lead, 40, tint=0.0)
    tints = [masonry.glass(n, a, b) for n, a, b in (("tint-honey", "#ffe3a0", "#e0b060"), ("tint-sky", "#b6dcf6", "#7aa6d8"),
        ("tint-rose", "#f6c0b4", "#cc8088"), ("tint-leaf", "#c4e6b8", "#84b88c"))]
    cell = 0.128
    for side, lancet in enumerate(lancets):
        x0, _, x1, spring_, rise_ = lancet
        cx, top = (x0 + x1) / 2, spring_ + rise_
        for i in range(-20, 20):
            for j in range(-20, 20):
                px, pz = cx + (i + j) * cell / 2, z0 + 0.06 + (i - j) * cell * 0.72
                if not z0 - cell < pz < top + cell or (i * 7 + j * 11 + side * 3) % 9 not in (0, 4):
                    continue
                kept = []
                for x, z in ((px - cell / 2, pz), (px, pz - cell * 0.72), (px + cell / 2, pz), (px, pz + cell * 0.72)):
                    span = masonry.width(lancet, min(max(z, z0), top - 0.002))
                    if span:
                        kept.append((min(max(x, span[0]), span[1]), min(max(z, z0), top)))
                if len(kept) == 4 and max(k[0] for k in kept) - min(k[0] for k in kept) > 0.02:
                    masonry.pane(g, [Vector((x, y + 0.004, z)) for x, z in kept], tints[(i + 2 * j) % 4])
        for way_ in (1, -1):
            for i in range(-24, 34):
                start = cx + cell / 2 + i * cell - way_ * 0.06 * 0.5 / 0.72
                points = [(start + way_ * (z - z0) * 0.5 / 0.72, z) for z in (z0 + (top - z0) * k / 80 for k in range(81))]
                kept = [p for p in points for span in (masonry.width(lancet, p[1]),) if span and span[0] < p[0] < span[1]]
                if len(kept) > 2:
                    tube(s, [Vector((x, y - 0.006, z)) for x, z in (kept[0], kept[-1])], 0.0040, 4, lead, 2, tint=0.0)
        for z in (z0 + 0.30, z0 + 0.60):
            tube(s, [(x0, y - 0.02, z), (x1, y - 0.02, z)], 0.0080, 6, M["iron-dark"], 2, tint=0.0)
    room.put(g, shadow=False, ink=False)
    room.put(s, ink=False)
    # What is left of the head round the rose: stone.
    s = Shape("spandrels", 1)
    s.part(-0.03, line=False)
    outer = masonry.head(hole, -0.01, 60)
    top_of = lambda x: next((z for l in lancets if l[0] <= x <= l[2] for z in [_top(l, x)]), 1.47)                                      # noqa: E731, E741
    for (xa, za), (xb, zb) in zip(outer, outer[1:]):
        if xb <= xa:
            continue
        n = 24
        for q in range(n):
            lo = lambda x, z1, k: top_of(x) + (z1 - top_of(x)) * k / n                                                                   # noqa: E731
            quad = [(xa, lo(xa, za, q)), (xb, lo(xb, zb, q)), (xb, lo(xb, zb, q + 1)), (xa, lo(xa, za, q + 1))]
            mx, mz = sum(p[0] for p in quad) / 4, sum(p[1] for p in quad) / 4
            if math.hypot(mx - c, mz - middle.z) > r + 0.004:
                s.face(s.add([Vector((x, y + 0.012, z)) for x, z in quad]), pale)
    room.put(s, ink=False)
    s = Shape("sill", 1)
    block(s, (c, y - 0.17, z0 - 0.045), (u1 - u0 + 0.34, 0.54, 0.09), mat=pale, bevel=0.014, tint=0.04)
    room.put(s)
    # On the sill: a pot of moonflowers, a small ball of glass on its foot.
    room.put(wares.plant(0.36, 0.20, 3, "stem", 0.076, ("herb", "herb"), add("moonflower", "#d8c8ff", "#9080cc")),
        place(c + 0.52, y - 0.22, z0 + 0.002))
    crystal(room, (c - 0.46, y - 0.22, z0 + 0.002), 0.115, ("#c9a2ff", "#7a4cc8"))


def _top(lancet, x):
    """A lancet's height at x."""
    low, high = lancet[3], lancet[3] + lancet[4]
    for _ in range(30):
        mid = (low + high) / 2
        span = masonry.width(lancet, mid)
        low, high = (mid, high) if span and span[0] <= x <= span[1] else (low, mid)
    return low


def crystal(room, at, r, colour, name="crystal"):
    """A seer's ball on a foot of brass, a slow light in it."""
    s = Shape("ball-foot", 1)
    lathe(s, [(0.0, 0.0), (r * 0.78, 0.0), (r * 0.80, 0.012), (r * 0.42, 0.030), (r * 0.36, 0.050), (r * 0.62, 0.075), (r * 0.58, 0.082),
        (0.0, 0.070)], place(*at), 26, M.brass, tint=0.0)
    room.put(s)
    s = Shape("ball", 1)
    c = Vector(at) + Z * (0.062 + r * 0.95)
    s.part(0.0, smooth=True)
    ellipsoid(s, c, X * r, Y * r, Z * r, add(name + "-" + colour[0], *colour, glow=0.55, gloss=0.9), 30, 18)
    room.put(s)
    s = Shape("ball-light", 1)
    s.part(0.0, smooth=True, line=False)
    ellipsoid(s, c + Vector((-0.30 * r, -0.86 * r, 0.42 * r)), X * r * 0.15, Y * r * 0.05, Z * r * 0.10,
        add("ware-glint", "#ffffff", "#dfeef2"), 10, 6)
    room.put(s, shadow=False, ink=False)


def bookcases(room):
    """Four cases to each side under the gallery and four on it, each turned to the chamber's middle, full to the last board but for what a
    mage puts down among the books."""
    low, high = (0.14, 0.52, 0.90, 1.26, 1.60, 1.90), (GALLERY + 0.05, 2.42, 2.80, 3.18, 3.56)
    wide = CASE * (ROUND - DEEP) / ROUND - 0.010
    odd = 0
    for side in (-1, 1):
        for k in range(4):
            u = side * (BAY + 0.20 + CASE * (k + 0.5))
            here = emporium.Turned(room, turned(u, 0, 0.0))
            for floor_, tops in ((0.0, low), (GALLERY, high)):
                wares.shelves(here, -wide / 2, wide / 2, floor_, tops, 0.0, DEEP, 1, M.beam, False, f"case-{side}-{k}-{floor_:.0f}")
                for j, (z, over) in enumerate(zip(tops, tops[1:])):
                    if z > 3.1:                                            # over the picture's edge
                        continue
                    odd += 1
                    seed = 3 + odd * 7
                    space = wide - 0.085
                    pick = odd % 9
                    if pick == 4:                                          # scrolls in a heap
                        for q, (x, up) in enumerate(((-0.17, 0), (-0.09, 0), (-0.01, 0), (0.07, 0), (-0.13, 1), (-0.05, 1), (0.03, 1), (-0.09, 2))):
                            here.put(wares.scroll(0.24, 0.036, seed + q, q), place(x - 0.06, -0.16, z + 0.038 + 0.062 * up, turn=90))
                        here.put(magic.tomes(0.16, 0.26, seed), place(space / 2 - 0.09, -0.17, z))
                    elif pick == 8:
                        here.put(magic.tomes(space * 0.52, 0.27, seed), place(-space * 0.24, -0.17, z))
                        shape = (wares.hourglass(0.25), wares.jar(0.23, 0.070, ("#5f8fc4", "#37507f"), 0.8, "cork", 0, seed),
                            wares.crock(0.22, 0.075, None, None, True, seed))[odd // 9 % 3]
                        here.put(shape, place(space * 0.28, -0.17, z))
                    else:
                        tall = min(over - z - 0.075, 0.30) * (0.94 + 0.05 * (odd % 3))
                        here.put(magic.tomes(space, tall, seed), place(0, -0.17, z))


def gallery(room):
    """The gallery that runs along the upper books: boards on brackets, a rail of iron and wood, and the ladder that leans on it."""
    s = Shape("gallery", 1)
    ends = [(-BAY - 0.16, -BAY - 3.4), (BAY + 0.16, BAY + 3.4)]
    for a, b in ends:
        band(s, [(0.0, GALLERY - 0.075), (OUT - 0.02, GALLERY - 0.075), (OUT - 0.02, GALLERY - 0.030), (OUT + 0.03, GALLERY - 0.024),
            (OUT + 0.03, GALLERY), (0.0, GALLERY)], a, b, M.beam)
        band(s, [(OUT - 0.018, GALLERY - 0.066), (OUT - 0.010, GALLERY - 0.066), (OUT - 0.010, GALLERY - 0.040), (OUT - 0.018, GALLERY - 0.040)],
            a, b, M.trim, line=False)
        band(s, [(OUT - 0.10, GALLERY + 0.545), (OUT - 0.02, GALLERY + 0.545), (OUT - 0.005, GALLERY + 0.565), (OUT - 0.02, GALLERY + 0.585),
            (OUT - 0.10, GALLERY + 0.585), (OUT - 0.115, GALLERY + 0.565)], a, b, M.wood)
        side = 1 if b > 0 else -1
        for k in range(5):                                                # brackets where two cases meet
            u = side * (BAY + 0.20 + CASE * k)
            p, q = on_wall(u, 1.62, DEEP + 0.005), on_wall(u, GALLERY - 0.080, OUT - 0.06)
            timber(s, p - Z * 0.03, q, 0.050, 0.060, up=on_wall(u, 0, 1) - on_wall(u, 0, 0), mat=M.beam, bevel=0.010)
            newel = on_wall(u, 0, OUT - 0.06)
            timber(s, (newel.x, newel.y, GALLERY), (newel.x, newel.y, GALLERY + 0.60), 0.048, 0.048, up=Y, mat=M.wood, bevel=0.008)
            ellipsoid(s, (newel.x, newel.y, GALLERY + 0.632), X * 0.034, Y * 0.034, Z * 0.034, M.trim, 14, 8)
    room.put(s)
    s = Shape("rail", 1)
    iron = M["iron-dark"]
    for a, b in ends:
        for z in (GALLERY + 0.07, GALLERY + 0.42):
            tube(s, [on_wall(a + (b - a) * k / 20, z, OUT - 0.06) for k in range(21)], 0.0075, 6, iron, 60, tint=0.0)
        side = 1 if b > 0 else -1
        for k in range(4 * 4):                                            # two bars bent to a lancet, a ring over it
            u = side * (BAY + 0.20 + CASE * (k + 0.5) / 4)
            if u * side > abs(b):
                continue
            w = CASE / 8 - 0.012
            for q in (-1, 1):
                points = [on_wall(u + q * w * m, z, OUT - 0.06) for m, z in ((1.0, GALLERY + 0.02), (1.0, GALLERY + 0.20), (0.62, GALLERY + 0.33),
                    (0.0, GALLERY + 0.42))]
                tube(s, points, 0.0065, 6, iron, 12, tint=0.0)
            tube(s, [on_wall(u + 0.036 * math.cos(2 * math.pi * m / 14), GALLERY + 0.485 + 0.036 * math.sin(2 * math.pi * m / 14), OUT - 0.06)
                for m in range(15)], 0.0060, 5, iron, 24, tint=0.0)
    room.put(s)
    s = Shape("ladder", 1)
    u = -(BAY + 0.20 + CASE * 1.12)
    foot, top = 1.34, OUT + 0.02
    lean = lambda x, z: on_wall(u + x, z, foot + (top - foot) * z / GALLERY)                                                            # noqa: E731
    for q in (-0.21, 0.21):
        timber(s, lean(q, 0.0), lean(q, GALLERY + 0.30), 0.040, 0.070, up=on_wall(u, 0, 1) - on_wall(u, 0, 0), mat=M.wood, bevel=0.008)
    for k in range(8):
        z = 0.24 + 0.26 * k
        tube(s, [lean(-0.20, z), lean(0.20, z)], 0.0165, 9, M.wood, 2, tint=0.05)
    room.put(s)


def orrery(room, at, size=1.0):
    """The heavens in brass on a chain from the vault: a sun of light, six worlds on their rings, a great ring about them with its marks."""
    s = Shape("orrery", 1)
    c = Vector(at)
    lean = Matrix.Rotation(math.radians(24), 3, "X") @ Matrix.Rotation(math.radians(-9), 3, "Y")

    def ring(r, turn, wide, thick, mat):
        points = [c + turn @ Vector((r * math.cos(a), r * math.sin(a), 0)) * size for a in (2 * math.pi * k / 72 for k in range(73))]
        s.part(0.0, smooth=True)
        w, h = thick * size, wide * size
        sweep(s, points, (turn @ Z).normalized(), lambda i: [(h, -w), (h, w), (-h, w), (-h, -w)], mat=mat, cap_start=False, cap_end=False)
    ring(0.560, lean, 0.026, 0.008, M.brass)
    for k in range(24):
        a = 2 * math.pi * k / 24
        p, q = (c + lean @ Vector((r * math.cos(a), r * math.sin(a), 0)) * size for r in (0.569, 0.590 if k % 2 else 0.606))
        tube(s, [p, q], 0.0045 * size, 5, M.brass, 2, tint=0.0)
    ring(0.545, Matrix.Rotation(math.radians(90), 3, "X") @ Matrix.Rotation(math.radians(38), 3, "Y"), 0.010, 0.010, M.brass)
    tube(s, [c - Z * 0.40 * size, c + Z * 0.86 * size], 0.0085 * size, 8, M["iron-dark"], 2, tint=0.0)
    lathe(s, [(0.0, -0.47), (0.016, -0.45), (0.030, -0.415), (0.016, -0.385), (0.0, -0.375)], place(*c, size=size), 14, M.brass, tint=0.0)
    lathe(s, [(0.0, 0.52), (0.026, 0.54), (0.044, 0.58), (0.026, 0.62), (0.0, 0.64)], place(*c, size=size), 18, M.brass, tint=0.0)
    worlds = ((0.150, 205, 0.020, ("#c9b8a6", "#7d6a72")), (0.215, 25, 0.028, ("#f0c98a", "#a9764e")), (0.285, 292, 0.033, ("#6fb0e4", "#3a63a4")),
        (0.350, 158, 0.026, ("#e0704e", "#8c3a44")), (0.425, 338, 0.056, ("#e8b98a", "#a06a5c")), (0.500, 218, 0.044, ("#ead79a", "#a58258")))
    for i, (r, turn, q, colour) in enumerate(worlds):
        tilt = lean @ Matrix.Rotation(math.radians((-7, 5, -3, 6, -4, 3)[i]), 3, "X") @ Matrix.Rotation(math.radians((4, -6, 5, 2, -5, 4)[i]), 3, "Y")
        ring(r, tilt, 0.0050, 0.0055, M.brass if i % 2 else M.copper)
        a = math.radians(turn)
        p = c + tilt @ Vector((r * math.cos(a), r * math.sin(a), 0)) * size
        s.part(0.0, smooth=True)
        ellipsoid(s, p, X * q * size, Y * q * size, Z * q * size, add(f"world-{i}", *colour, gloss=0.4), 20, 12)
        if i == 5:                                                        # the one with a ring of its own
            points = [p + lean @ Matrix.Rotation(math.radians(20), 3, "Y") @ Vector((0.078 * math.cos(b), 0.078 * math.sin(b), 0)) * size
                for b in (2 * math.pi * k / 32 for k in range(33))]
            s.part(0.0, smooth=True)
            sweep(s, points, Z, lambda i: [(0.002, -0.013), (0.002, 0.013), (-0.002, 0.013), (-0.002, -0.013)], mat=M.trim, cap_start=False,
                cap_end=False)
    for k in range(3):
        a = 2 * math.pi * k / 3 + 0.5
        p = c + lean @ Vector((0.560 * math.cos(a), 0.560 * math.sin(a), 0)) * size
        tube(s, [p, c + Z * 0.60 * size], 0.0055 * size, 5, M["iron-dark"], 2, tint=0.0)
    tube(s, [c + Z * 0.62 * size, (c.x, c.y, TOPMOST)], 0.010, 6, M["iron-dark"], 2, tint=0.0)
    room.put(s)
    s = Shape("orrery-sun", 1)
    s.part(0.0, smooth=True)
    ellipsoid(s, c, X * 0.074 * size, Y * 0.074 * size, Z * 0.074 * size, add("orrery-sun", "#ffeaa6", "#ffc058", glow=1.0), 24, 14)
    room.put(s, shadow=False)


def bench(room):
    """The runecarver's bench: finished stones in a rack that shine, blanks in a tray, his irons in a row, a bag of sand under the work."""
    x0, x1, y0, y1 = BENCH
    wares.counter(room, x0, x1, y0, y1, HIGH, 4, "bench", M.wood, M.beam)
    y = y0 + 0.16
    names = ("fire", "ice", "nature", "lightning", "dark", "holy")
    for k, element in enumerate(names):                                   # three to each side of the work
        x = (x0 + 0.13 + 0.215 * k) if k < 3 else (x1 - 0.56 + 0.205 * (k - 3))
        magic.rune_stone(room, place(x, y + 0.02 * (k % 2), HIGH + 0.004, turn=(-9, 5, -3, 8, -6, 10)[k], tip=-14), element, 0.175, k)
    s = Shape("sand-bag", 1)
    s.part(0.0, smooth=True)
    hide = M["leather-dark"]
    ellipsoid(s, (CARVED.x, CARVED.y, HIGH + 0.030), X * 0.165, Y * 0.125, Z * 0.036, hide, 24, 10)
    tube(s, [(CARVED.x + 0.150, CARVED.y - 0.02, HIGH + 0.036), (CARVED.x + 0.200, CARVED.y - 0.05, HIGH + 0.050)], 0.022, 9, hide, 4, tint=0.05)
    room.put(s)
    s = Shape("irons", 1)                                                 # his other chisels on a folded cloth
    block(s, (x1 - 0.30, y1 - 0.16, HIGH + 0.006), (0.40, 0.20, 0.010), mat=M.cloth, bevel=0.003, tint=0.0)
    for k in range(5):
        a = Vector((x1 - 0.44 + 0.070 * k, y1 - 0.22, HIGH + 0.020))
        tube(s, [a, a + Y * 0.075], 0.0110, 8, M.wood, 2, tint=0.0)
        tube(s, [a + Y * 0.075, a + Y * 0.150], 0.0055, 7, M.steel, 2, tint=0.0)
    room.put(s)
    s = Shape("raw-stones", 1)                                            # a box of blanks beside the bench
    here = place(x1 + 0.36, y1 + 0.52, 0, turn=-8)
    room.put(things.crate(0.54, 0.40, 0.25, 4), here)
    stone_ = add("rune-stone", "#8b8c9c", "#4b4c62", kind="stone", mark="#7b7c8e", mark_shade="#424358", strength=0.6)
    for k, (x, y, z, turn_, tip) in enumerate(((-0.17, 0.09, 0.235, 10, 8), (0.01, 0.10, 0.240, -20, -6), (0.18, 0.09, 0.235, 35, 10),
            (-0.17, -0.08, 0.235, -30, -8), (0.00, -0.09, 0.230, 15, 10), (0.17, -0.09, 0.240, -10, -10), (-0.088, 0.03, 0.312, 25, 14),
            (0.074, 0.02, 0.316, -35, -12), (0.21, -0.02, 0.300, 60, 24), (-0.01, 0.00, 0.372, 8, 9))):
        m = here @ place(x, y, z, turn=turn_, tip=tip)
        s.part(0.05 * (k % 3 - 1), smooth=True)
        ellipsoid(s, m.translation, *(m.to_3x3() @ q for q in (X * 0.088, Y * 0.070, Z * 0.044)), stone_, 18, 10)
    room.put(s)


def rack_places():
    """Where the staffs' stones shine: [(place, element)]."""
    out = []
    m = turned(RACK, 0, OUT_RACK)
    for k, (stone, maker, handle, element) in enumerate(STAFFS):
        _, heart = magic.staff(stone, 3, maker, handle, "oakwood", _ink(element))
        out.append((m @ _stand(k) @ heart, element))
    return out


def _ink(element):
    return {"fire": "red-ink", "lightning": "light-blue-ink", "nature": "light-green-ink", "dark": "black-ink", "ice": "cyan-ink",
        "holy": "golden-ink"}[element]


def _stand(k):
    size = 1.13 + 0.035 * ((k * 2) % 3)
    return place(-0.385 + 0.154 * k, 0.0, 0.125 + 0.42 * size, turn=0, tip=-1, size=size)


def staffs(room):
    """A rack before the books with six spell staffs, as the Tower sells them, each with a stone of another element."""
    here = emporium.Turned(room, turned(RACK, 0, OUT_RACK))
    s = Shape("staff-rack", 1)
    for x in (-0.50, 0.50):
        timber(s, (x, 0.03, 0.0), (x, 0.06, 1.30), 0.060, 0.060, up=Y, mat=M.wood, bevel=0.010)
        ellipsoid(s, (x, 0.06, 1.335), X * 0.040, Y * 0.040, Z * 0.040, M.trim, 14, 8)
        timber(s, (x, -0.20, 0.035), (x, 0.22, 0.035), 0.070, 0.070, mat=M.wood, bevel=0.010)
    for z, y, wide in ((0.095, 0.0, 0.20), (0.62, 0.045, 0.05), (1.18, 0.056, 0.05)):
        timber(s, (-0.53, y, z), (0.53, y, z), wide, 0.050, mat=M.wood, bevel=0.010)
    here.put(s)
    for k, (stone, maker, handle, element) in enumerate(STAFFS):
        thing, _ = magic.staff(stone, 3, maker, handle, "oakwood", _ink(element))
        room.put(thing.shape(here.matrix @ _stand(k)))
    for at, element in rack_places():                                     # the light in their stones, bolder than a stone that size would show it
        s = Shape("staff-light", 1)
        s.part(0.0, smooth=True)
        ellipsoid(s, at, X * 0.041, Y * 0.041, Z * 0.047, magic.light(element), 16, 10)
        room.put(s, shadow=False)


def lectern(room):
    """A lectern of the region's wood with a foot like a claw, the great book open on it toward the one who reads."""
    s = Shape("lectern", 1)
    m = Matrix.Translation(LECTERN) @ place(turn=-104)
    lathe(s, [(0.0, 0.0), (0.21, 0.0), (0.22, 0.035), (0.15, 0.065), (0.060, 0.095), (0.045, 0.14), (0.062, 0.20), (0.040, 0.30), (0.036, 0.66),
        (0.058, 0.74), (0.040, 0.80), (0.036, 0.94), (0.0, 0.95)], m, 26, M.wood, tint=0.0)
    lathe(s, [(0.0655, 0.185), (0.0700, 0.200), (0.0655, 0.215)], m, 26, M.trim, tint=0.0)
    lathe(s, [(0.0610, 0.725), (0.0655, 0.740), (0.0610, 0.755)], m, 26, M.trim, tint=0.0)
    top = m @ place(0, 0, 0.985, tip=31)
    block(s, top.translation, (0.66, 0.47, 0.030), top.to_3x3(), M.wood, bevel=0.008, tint=0.03)
    block(s, top @ Vector((0, -0.228, 0.034)), (0.66, 0.022, 0.046), top.to_3x3(), M.trim, bevel=0.006, tint=0.0)
    room.put(s)
    room.put(magic.laboratory_people.great_book(168), top @ place(0, 0.0, 0.036))


def floor_things(room):
    """What stands in front, where the window's panels lie over it: a globe, books in a heap, a cushion of the region's cloth."""
    at = spot(120, 716, 4.40)
    emporium.globe(room, (at.x, at.y, 0), 0.72)
    at = spot(1080, 806, 3.75)
    here, z = place(at.x, at.y, 0, turn=-14), 0.0
    for i, (wide, thick) in enumerate(((0.36, 0.062), (0.32, 0.050), (0.34, 0.066), (0.28, 0.045), (0.30, 0.050))):
        room.put(wares.book(wide, thick, 0.25, i + 2, i), here @ place(0.02 * (i % 2) - wide / 2, 0.0, z + thick / 2, turn=(4, -7, 5, -12, 8)[i])
            @ Matrix.Rotation(math.radians(90), 4, "Y"))
        z += thick
    room.put(wares.scroll(0.42, 0.030, 3, 0), here @ place(0.36, -0.10, 0.032, turn=34))
    room.put(wares.scroll(0.36, 0.028, 5, 2), here @ place(0.44, 0.10, 0.030, turn=62))
    at = spot(384, 858, 3.40)
    room.put(wares.open_book(0.44, 0.30, 4), place(at.x, at.y, 0.0, turn=-16))


def candles(hour):
    """Where the candles stand in the air and whether each burns: by day the three at the reader's book, from dusk on all of them."""
    for k, (x, y, depth) in enumerate(CANDLES):
        yield k, spot(x, y, depth), 0.15 + 0.03 * ((k * 5) % 3), k < 3 or hour != "day"


def in_the_air(room, hour):
    for k, at, high, lit in candles(hour):
        magic.candle(room, at, high, k, lit)
    for x, y, depth, turn, tip, roll in BOOKS:
        magic.book(room, spot(x, y, depth), turn, tip, roll, 0.86)


def outside(room):
    """High over the land: woods and hills far below."""
    country.ground(room, (-70, 30, 70, 220), M.meadow, lambda x, y: -11.0 + 11.5 * smoothstep(95, 200, y), 20, 20)
    country.wood(room, [(-34 + 3.8 * i, 120 + 4 * math.sin(2.1 * i), -7.5) for i in range(20)], 5.5, 2)
    country.hills(room, (("hill", 190, 9.0, 0.05, 2), ("far-hill", 420, 44, 0.015, 3)), (-0.30, 0.30), (0.0, 0.062))


def way(side, steep):
    """The way a light runs into the room: `side` degrees from straight at the eye toward the left, `steep` degrees down."""
    a, b = math.radians(side), math.radians(steep)
    return Vector((-math.sin(a) * math.cos(b), -math.cos(a) * math.cos(b), -math.sin(b)))


SUNS = {"day": way(-18, 24), "dusk": way(-27, 13), "night": way(-14, 26)}


def lights(hour):
    u0, z0, u1, spring, rise = WINDOW
    c, wall_ = MIDDLE.x, MIDDLE.y + ROUND
    stage.lamp("sky", "AREA", (c, wall_ + 0.02, (z0 + spring + rise * 0.6) / 2), 360, (c + 0.3, 5.0, 0.7), shape="RECTANGLE", size=u1 - u0 - 0.1,
        size_y=1.6)
    stage.sun("day", SUNS["day"], 3.2, 0.2)
    stage.sun("dusk", SUNS["dusk"], 3.2, 0.8)
    stage.sun("moon", SUNS["night"], 3.2, 0.6)
    # Magic's light is the group `fire`, which breathes in the finished picture (moves.py); its colour is the room's own (facts).
    for k in range(6):
        a = 2 * math.pi * k / 6
        stage.lamp("fire", "POINT", HEART + Vector((REACH * 0.72 * math.sin(a), REACH * 0.72 * math.cos(a), 0.14)), 9, shadow_soft_size=0.16)
    for at, _ in rack_places():
        stage.lamp("staffs", "POINT", at + Vector((-0.06, -0.12, 0.02)), 2.2, shadow_soft_size=0.05)
    for x in (BENCH[0] + 0.35, BENCH[1] - 0.35):
        stage.lamp("staffs", "POINT", (x, BENCH[2] - 0.05, HIGH + 0.16), 3.0, shadow_soft_size=0.12)
    for _, at, high, lit in candles(hour):
        if lit:
            stage.lamp("lamp", "POINT", at + Vector((0, -0.05, high / 2 + 0.05)), 15 if hour == "day" else 11, shadow_soft_size=0.03)
    stage.lamp("lamp", "POINT", ORRERY + Vector((0, -0.12, -0.02)), 9, shadow_soft_size=0.08)
    stage.lamp("fill", "AREA", (-0.6, 0.9, 2.6), 380, (-0.2, 8.0, 1.3), shape="RECTANGLE", size=4.0, size_y=2.0)
    stage.lamp("fill", "AREA", LECTERN + Vector((0.57, -2.72, 2.3)), 46, LECTERN + Vector((0.07, 0.28, 1.45)), shape="RECTANGLE", size=1.4,
        size_y=0.8)                                                       # the readers' faces
    stage.lamp("fill", "AREA", (-1.6, 4.9, 1.9), 34, (-2.3, 7.5, 1.05), shape="RECTANGLE", size=1.2, size_y=0.8)   # the carver's


def build(region="oak", people=True, hour="day"):
    room = Room(region)
    rows = REGIONS[region]
    lit, shade, more = rows["stone"]
    marks = more["mark"], more["mark_shade"]
    add("sanctum-stone", dimmed(lit, 112), dimmed(shade, 66), kind="stone", mark=dimmed(marks[0], 100), mark_shade=dimmed(marks[1], 58),
        strength=0.7, other=OTHER.get(region))
    add("sanctum-joint", dimmed(shade, 72), dimmed(shade, 44))
    add("sanctum-pale", dimmed(lit, 150), dimmed(shade, 86), kind="stone", mark=dimmed(marks[0], 138), mark_shade=dimmed(marks[1], 78), strength=0.6)
    lit, shade, more = rows["flag"]
    for name, light_, dark in (("flag-mid", 128, 74), ("flag-dark", 106, 62), ("flag-deep", 74, 48)):
        add(name, dimmed(lit, light_), dimmed(shade, dark), kind="stone", mark=dimmed(more["mark"], light_ - 11),
            mark_shade=dimmed(more["mark_shade"], dark - 7), strength=0.6)
    del country.panes[:]
    shell(room)
    window(room)
    bookcases(room)
    gallery(room)
    circle(room)
    orrery(room, ORRERY)
    bench(room)
    staffs(room)
    lectern(room)
    floor_things(room)
    in_the_air(room, hour)
    outside(room)
    if people:
        import sanctum_people
        sanctum_people.build(room, hour)
    lights(hour)
    return room


def boy_hands():
    """Where the boy's hands lie on the upper edge of the lectern's board."""
    along, edge = Vector((0.242, 0.970, 0)), LECTERN + Vector((0.205, -0.050, 1.108))
    return edge - along * 0.235, edge + along * 0.020


def facts(hour="day"):
    """What the painter must know of the room's shape (README.md)."""
    u0, z0, u1, spring, rise = WINDOW
    c = MIDDLE.x
    burning = [[at.x, at.y, at.z + high / 2 + 0.045, 0.8] for _, at, high, lit in candles(hour) if lit]
    tops = rack_places()
    stones = [[x, BENCH[2], HIGH + 0.10, 0.8] for x in (BENCH[0] + 0.35, BENCH[1] - 0.35)]
    warm = ["#fff6de", "#ffe9b0", "#cfe4f8"]
    grid = [["#ffd0c0", "#fff0b8", "#c8e4ff"], ["#d8f0c0", "#fff6de", "#e8d0ff"], warm, warm[::-1], warm]
    much = {"day": 0.75, "dusk": 0.95, "night": 1.25}[hour]
    air = [[HEART.x, HEART.y, 0.05, 250, 330, 44, "#8fd0ff"], [HEART.x + 0.2, HEART.y + 0.3, 0.7, 150, 170, 18, "#cfeaff"]]
    for x, y, depth, *_ in BOOKS:
        p = spot(x, y, depth)
        air.append([p.x, p.y, p.z - 0.10, 44, 66, 13, "#a9d8ff"])
    if hour == "day":
        air.append([CARVED.x + 0.02, CARVED.y - 0.06, CARVED.z + 0.06, 26, 44, 16, "#9fe0ff"])
    return {"wall": MIDDLE.y + ROUND + 0.10, "sides": [-4.9, 4.5], "fine": [[*at, 0.10, 0.6] for at in boy_hands()] if hour == "day" else [],
        "openings": [{"rect": [c + u0, z0, c + u1, spring + rise * 0.72], "sky": 1.1, "air": 1.0,
            "bars": {"x": [0.5], "z": [0.42], "wide": 0.05}, "stain": grid, "much": 0.35}],
        "suns": {k: list(v) for k, v in SUNS.items()},
        "lights": {"fire": {"at": [[HEART.x, HEART.y, 0.16, 1.0]], "size": 1.1, "power": 1.4},
            "lamp": {"at": burning + [[*ORRERY, 0.6]], "size": 0.55, "power": 1.5},
            "staffs": {"at": [[*at, 0.6] for at, _ in tops] + stones, "size": 0.5, "power": 1.2}},
        "halos": [[*f[:3], 0.6, 0.8, "#ffb85c"] for f in burning]
            + [[*ORRERY, 0.9, 0.7, "#ffcf70"], [HEART.x, HEART.y, 0.04, 2.6, 0.55 * much, "#5fb4ff"]]
            + [[*at, 0.42, 1.25 * much, magic.ELEMENTS[element][1]] for at, element in tops],
        "steam": [], "motes": air, "dust": [420, 60, 1000, 720],
        "hours": {"day": {"light": {"fire": ["#6fb8ff", 0.42], "staffs": ["#c8d8ff", 0.22], "lamp": ["#ffc66e", 0.26]}},
            "dusk": {"light": {"fire": ["#6aa8ff", 0.62], "staffs": ["#c0c8ff", 0.36]}, "out": {"from": [-0.62, -0.42, 0.50]}},
            "night": {"light": {"fire": ["#5f9cff", 0.95], "staffs": ["#a8b8ff", 0.60], "lamp": ["#ffb856", 0.85]}, "floor": 0.80,
                "air": ["#a9c0ff", 0.30], "out": {"shade": ["#5568b8", 0.46], "light": ["#8fa9ea", 0.62]}}},
        "moon": [606, 236, 15.0], "stars": [540, 0, 780, 300], "clouds": [[585, 200, 40, 1], [722, 232, 46, 2]],
        "panes": [list(p) for p in country.panes]}
