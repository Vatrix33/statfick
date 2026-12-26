# The hall of the Institute of Magic on its island (GM7 step D8; the old room `mageHall`, Docs/Game/Survey/magic-towers.md, 9, was a placeholder:
# marble pillars, three tall windows, a desk, a cabinet of robes, a slate with a glowing sign). Bright where the Tower is dark: white stone, three
# windows up to the vault, and behind them the lake with its far shore.
#
# The Institute stands in one place, so its stone, wood and cloth are its own and no region changes them.
import math

from mathutils import Matrix, Vector

import clothes
import country
import emporium
import emporium_people
import magic
import masonry
import stage
import things
import wares
from kit import Shape, X, Y, Z, block, ellipsoid, lathe, oval, place, spline_path, sweep, timber, tube
from room import Room
from stage import spot
from tones import M, add, mixed

WALL = 11.0                                                       # the back wall
LEFT, RIGHT = -4.85, 4.35
TOPMOST = 5.2
WINDOWS = [(c - 0.56, 0.82, c + 0.56, 2.32, 0.56) for c in (-1.66, 0.02, 1.70)]
PIERS = (-2.50, -0.82, 0.86, 2.54)
DESK = (-0.74, 0.50, 7.95, 8.52)
HIGH = 0.79
LAMP = Vector((0.28, 8.32, HIGH))
CABINET = (-3.62, -2.02, 8.55, 9.10)                              # left, right, front, back
SLATE, TURNED = Vector((1.00, 7.32, 1.51)), 32                    # its middle, and how far it is turned to the class
SIGN = "holy"
PALM, SMALL = Vector((2.300, 7.180, 0.915)), 0.110                  # the pupil's palm, and how high over it his small sign stands
LAKE = -3.4                                                       # how far under the hall's floor the water lies


def back(x, z, out):
    return Vector((x, WALL - out, z))


def tones():
    add("hall-stone", "#dcd4c9", "#938ba4", kind="stone", mark="#cdc4b8", mark_shade="#857d98", strength=0.7)
    add("hall-wall", "#cfc6be", "#877f99")
    add("hall-joint", "#a69da6", "#736a85")
    add("hall-trim-stone", "#eee7dc", "#a59db4", kind="stone", mark="#e0d8cb", mark_shade="#978fa8", strength=0.5)
    add("hall-wood", "#a9704a", "#64403a", kind="wood", mark="#925d3d", mark_shade="#553432", strength=0.8)
    add("hall-beam", "#83533c", "#4b2f32", kind="wood", mark="#6f4533", mark_shade="#3e272b", strength=0.8)
    add("hall-cloth", "#3f6db4", "#294478")
    add("hall-gold", "#ecc868", "#a97a3e", gloss=0.8)
    add("hall-tile", "#d9d2ca", "#928ba2", kind="stone", mark="#cbc3bb", mark_shade="#847d96", strength=0.6)
    add("hall-tile-blue", "#aab8c8", "#707c98", kind="stone", mark="#9babbd", mark_shade="#646f8b", strength=0.6)
    add("hall-star", "#4d74ae", "#324b7c", kind="stone", mark="#446aa4", mark_shade="#2b4271", strength=0.6)
    add("cloth-dark", "#4a3a4e", "#2b2138")                                # the inside of a garment that hangs
    add("lake", "#7cc4e2", "#4a93c2", figure=0.5)
    add("lake-light", "#d2f0f8", "#8cc6e2", figure=0.5)


def shell(room):
    white, trim = M["hall-stone"], M["hall-trim-stone"]
    lines = [LEFT - 0.05, PIERS[1], PIERS[2], RIGHT + 0.05]
    for i, (hole, a, b) in enumerate(zip(WINDOWS, lines, lines[1:])):
        masonry.wall(room, f"wall-{i}", back, (a, -0.1, b, TOPMOST), hole, M["hall-wall"], 0.46)
        masonry.surround(room, f"window-stones-{i}", back, hole, trim, 0.15, 0.055, 3 + i, 15, sill=0.20)
    masonry.ashlar(room, "ashlar", back, (LEFT, 0.0, RIGHT, 3.90), WINDOWS, white, 0.86, 0.37, 0.008, 4, vary=0.08)
    side = lambda x, sign: (lambda y, z, out: Vector((x + sign * out, y, z)))  # noqa: E731
    for name, x, sign in (("left", LEFT, 1), ("right", RIGHT, -1)):
        room.backing(f"wall-{name}", side(x, sign), (-1.0, 0, WALL, TOPMOST), [], M["hall-wall"])
        masonry.ashlar(room, f"ashlar-{name}", side(x, sign), (6.4, 0.0, WALL, 3.90), [], white, 0.86, 0.37, 0.008, 6, vary=0.08)
    s = Shape("courses", 1)
    for z, h, d in ((0.66, 0.07, 0.06), (0.15, 0.30, 0.05)):
        block(s, ((LEFT + RIGHT) / 2, WALL - d / 2 + 0.01, z), (RIGHT - LEFT, d + 0.02, h), mat=trim, bevel=0.012, tint=0.0)
    room.put(s)
    room.dark(LEFT - 0.05, RIGHT + 0.05, -1.0, WALL + 0.6, TOPMOST, ("near", "left", "right"))
    s = Shape("vault", 1)                                                 # over the picture's edge: it keeps the daylight out
    s.part(0.0)
    s.face(s.add([(LEFT, -1.0, TOPMOST), (LEFT, WALL + 0.6, TOPMOST), (RIGHT, WALL + 0.6, TOPMOST), (RIGHT, -1.0, TOPMOST)]), white)
    room.put(s)
    for i, x in enumerate(PIERS):                                         # slender pillars between the windows, their ribs up into the vault
        way_ = 1 if i > 1 else -1
        masonry.pillar(room, x, WALL - 0.17, 0.090, 2.46, trim, f"pier-{i}", [(x - 0.84, WALL - 0.25, 4.2), (x + 0.84, WALL - 0.25, 4.2),
            (x - way_ * 0.2, WALL - 2.6, 4.9)])
    floor(room)


def floor(room):
    """Square slabs of white and pale blue marble, a great star laid into them."""
    s = Shape("floor-bed")
    s.part(0.0)
    s.face(s.add([(LEFT, -1.0, -0.014), (RIGHT, -1.0, -0.014), (RIGHT, WALL + 0.5, -0.014), (LEFT, WALL + 0.5, -0.014)]), M["hall-joint"])
    room.put(s)
    s, size = Shape("floor-slabs", 5), 0.66
    for i in range(-8, 8):
        for j in range(3, 18):
            x, y = size * i - 0.10, size * j
            if y > WALL + 0.2:
                continue
            q, z = 0.003, 0.0012 + s.r(0.001)
            mat = M["hall-tile"] if (i + j) % 2 else M["hall-tile-blue"]
            s.part(s.r(0.05), smooth=False)
            low = s.add([(x + q, y + q, -0.014), (x + size - q, y + q, -0.014), (x + size - q, y + size - q, -0.014), (x + q, y + size - q, -0.014)])
            q += 0.006
            top = s.add([(x + q, y + q, z), (x + size - q, y + q, z), (x + size - q, y + size - q, z), (x + q, y + size - q, z)])
            s.bridge(low, top, mat)
            s.face(top, mat)
    room.put(s)
    # In the middle a star of eight points in a double ring, blue marble and gold.
    s, c = Shape("floor-star", 1), Vector((-0.06, 5.30, 0))
    at = lambda r, a, z: c + Vector((r * math.sin(a), -r * math.cos(a), z))  # noqa: E731

    def disc(r0, r1, z, mat, n=72):
        s.part(0.0, smooth=False)
        turns = [2 * math.pi * k / n for k in range(n)]
        if r0 == 0:
            s.face(s.add([at(r1, a, z) for a in turns]), mat)
        else:
            s.bridge(s.add([at(r1, a, z) for a in turns]), s.add([at(r0, a, z) for a in turns]), mat)
    blue, deep, pale, gold = M["hall-tile-blue"], M["hall-star"], M["hall-tile"], M["hall-gold"]
    for r, z, mat in ((1.36, 0.0030, gold), (1.33, 0.0036, deep), (1.20, 0.0042, gold), (1.18, 0.0048, pale)):
        disc(0, r, z, mat)
    for turn, long_, z in ((math.pi / 4, 0.78, 0.0056), (0.0, 1.14, 0.0064)):
        for k in range(4):
            a = turn + math.pi / 2 * k
            tip, near = at(long_, a, z), 0.30 if turn == 0.0 else 0.26
            for side, mat in ((-1, deep), (1, blue)):
                s.part(0.0, smooth=False)
                corner = at(near, a + side * math.pi / 4, z)
                s.face(s.add([c + Z * z, corner, tip] if side < 0 else [c + Z * z, tip, corner]), mat)
    disc(0, 0.11, 0.0072, gold, 32)
    room.put(s)


def windows(room):
    """Clear panes in white bars, and a fan of pale blue and gold in each head."""
    y = WALL + 0.24
    pale, lead = M["hall-trim-stone"], add("lead", "#8a8f9e", "#555a70")
    tint = [masonry.glass("fan-blue", "#a8d4f6", "#6f9fd4"), masonry.glass("fan-gold", "#ffe6a4", "#e2b566")]
    s, g = Shape("bars", 1), Shape("fans", 1)
    for hole in WINDOWS:
        x0, z0, x1, spring, rise = hole
        c = (x0 + x1) / 2
        line = [Vector((x, y, z)) for x, z in [(x0, z0), (x0, (z0 + spring) / 2)] + masonry.head(hole, 0.0, 30) + [(x1, (z0 + spring) / 2), (x1, z0)]]
        s.part(0.0, smooth=False)
        sweep(s, line, Vector((0, -1, 0)), lambda i: [(0.05, -0.02), (0.02, -0.05), (-0.05, -0.05), (-0.05, 0.05), (0.02, 0.05), (0.05, 0.02)],
            mat=pale)
        timber(s, (c, y, z0), (c, y, spring), 0.042, 0.06, up=Y, mat=pale, bevel=0.010, tint=0.0)
        timber(s, (x0, y, spring), (x1, y, spring), 0.050, 0.07, mat=pale, bevel=0.010, tint=0.0)
        for k in range(1, 4):
            z = z0 + (spring - z0) * k / 4
            tube(s, [(x0, y, z), (x1, y, z)], 0.0095, 6, lead, 2, tint=0.0)
        for x in ((x0 + c) / 2, (x1 + c) / 2):
            tube(s, [(x, y, z0), (x, y, spring)], 0.0080, 6, lead, 2, tint=0.0)
        r0, r1 = 0.17, 0.515
        at = lambda r, a: Vector((c - r * math.cos(a), y + 0.004, spring + r * math.sin(a)))  # noqa: E731, B023
        for k in range(6):
            a, b = math.pi * k / 6, math.pi * (k + 1) / 6
            ring = [a + (b - a) * q / 5 for q in range(6)]
            masonry.pane(g, [at(r0, t) for t in ring] + [at(r1, t) for t in ring[::-1]], tint[k % 2])
            if k:
                tube(s, [at(r0, a) - Y * 0.01, at(r1 + 0.02, a) - Y * 0.01], 0.0095, 6, lead, 2, tint=0.0)
        masonry.pane(g, [at(r0, math.pi * k / 12) for k in range(13)], tint[1])
        tube(s, [at(r0, math.pi * k / 14) - Y * 0.01 for k in range(15)], 0.0095, 6, lead, 22, tint=0.0)
        block(s, (c, WALL - 0.02, z0 - 0.029), (x1 - x0 + 0.22, 0.52, 0.07), mat=pale, bevel=0.012, tint=0.0)
    room.put(g, shadow=False, ink=False)
    room.put(s)
    room.put(wares.plant(0.40, 0.24, 4, "stem", 0.085, ("herb", "herb"), add("hall-bloom", "#f6f0ff", "#b8a4dc")),
        place(WINDOWS[0][2] - 0.22, WALL - 0.08, WINDOWS[0][1] + 0.008))
    room.put(wares.plant(0.34, 0.30, 6, "leafy", 0.085, ("herb", "herb")), place(WINDOWS[2][0] + 0.24, WALL - 0.08, WINDOWS[2][1] + 0.008))


GLOBES = [Vector((PIERS[k], WALL - 0.40, 2.20)) for k in (1, 3)]          # mages' lights on the two pillars that nothing stands before: lit at dusk


def globes(room, lit):
    for i, at in enumerate(GLOBES):
        s = Shape(f"bracket-{i}", 1)
        gold = M["hall-gold"]
        tube(s, [(at.x, WALL - 0.25, at.z - 0.24), (at.x, WALL - 0.36, at.z - 0.26), (at.x, at.y, at.z - 0.20), (at.x, at.y, at.z - 0.10)], 0.012, 8,
            gold, 14, tint=0.0)
        lathe(s, [(0.0, -0.125), (0.022, -0.115), (0.052, -0.080), (0.060, -0.062), (0.050, -0.060), (0.0, -0.075)], place(*at), 20, gold, tint=0.0)
        room.put(s)
        s = Shape(f"globe-{i}", 1)
        s.part(0.0, smooth=True)
        mat = add("globe-lit", "#fff4cc", "#ffe39a", glow=1.0) if lit else add("globe-dull", "#eef3f4", "#aab4cc", gloss=0.8)
        ellipsoid(s, at, X * 0.078, Y * 0.078, Z * 0.078, mat, 24, 14)
        room.put(s, shadow=not lit)


def slate(room):
    """The teacher's slate on its stand: a circle and its lines in chalk, and in their middle the sign itself, drawn in light."""
    turn = place(SLATE.x, SLATE.y, 0, turn=TURNED)
    wide, z0, z1 = 0.98, 1.00, 2.02
    s = Shape("slate-stand", 1)
    wood = M["hall-wood"]
    for x in (-wide / 2 - 0.05, wide / 2 + 0.05):
        timber(s, turn @ Vector((x, 0, 0.05)), turn @ Vector((x, 0, z1 + 0.06)), 0.050, 0.060, up=turn.to_3x3() @ Y, mat=wood, bevel=0.010, tint=0.0)
        timber(s, turn @ Vector((x, -0.28, 0.035)), turn @ Vector((x, 0.28, 0.035)), 0.060, 0.070, mat=wood, bevel=0.012, tint=0.0)
        ellipsoid(s, turn @ Vector((x, 0, z1 + 0.09)), X * 0.032, Y * 0.032, Z * 0.036, M["hall-gold"], 14, 8)
    timber(s, turn @ Vector((-wide / 2 - 0.05, 0, 0.30)), turn @ Vector((wide / 2 + 0.05, 0, 0.30)), 0.045, 0.060, mat=wood, bevel=0.010, tint=0.0)
    for z in (z0 - 0.025, z1 + 0.025):
        timber(s, turn @ Vector((-wide / 2 - 0.02, 0, z)), turn @ Vector((wide / 2 + 0.02, 0, z)), 0.052, 0.052, mat=wood, bevel=0.010, tint=0.0)
    block(s, turn @ Vector((0, -0.055, z0 - 0.055)), (wide * 0.92, 0.075, 0.018), turn.to_3x3(), wood, bevel=0.005, tint=0.0)      # for the chalk
    for k, x in enumerate((-0.32, -0.25, 0.30)):
        tube(s, [turn @ Vector((x, -0.055, z0 - 0.036)), turn @ Vector((x + 0.050, -0.050, z0 - 0.036))], 0.0075, 7,
            add("chalk", "#f8f4ec", "#b9b2c4"), 2,
            tint=0.0)
    room.put(s)
    s = Shape("slate", 1)
    dark = add("slate", "#3f4d5e", "#262f42", kind="stone", mark="#485769", mark_shade="#2c364a", strength=0.8)
    block(s, turn @ Vector((0, 0, (z0 + z1) / 2)), (wide, 0.026, z1 - z0), turn.to_3x3(), dark, bevel=0.003, tint=0.0)
    chalk = add("chalk-line", "#b9c6cf", "#7d8aa0")
    at = lambda x, z: turn @ Vector((x, -0.0145, (z0 + z1) / 2 + z))  # noqa: E731
    ring = lambda r, n=48: [(r * math.sin(2 * math.pi * k / n), r * math.cos(2 * math.pi * k / n)) for k in range(n)]  # noqa: E731
    magic.ribbon(s, ring(0.430), 0.007, at, chalk, True)
    magic.ribbon(s, ring(0.395), 0.004, at, chalk, True)
    for a in (0, 60):
        magic.ribbon(s, [(0.395 * math.sin(math.radians(a + 120 * k)), 0.395 * math.cos(math.radians(a + 120 * k))) for k in range(3)], 0.005, at,
            chalk, True)
    room.put(s)
    s = Shape("slate-sign", 1)
    out = lambda x, z: turn @ Vector((x, -0.030, (z0 + z1) / 2 + z))  # noqa: E731
    magic.sign(s, SIGN, 0.0245, out, magic.light(SIGN), 1.75)
    room.put(s, shadow=False, ink=False)


def slate_at(x, z, out=0.030):
    """A place on the slate (from its middle), in the room."""
    return place(SLATE.x, SLATE.y, 0, turn=TURNED) @ Vector((x, -out, SLATE.z + z))


def cabinet(room):
    """The cabinet of robes, its doors open: white ones for those who come new, and the masters' colours."""
    x0, x1, y0, y1 = CABINET
    wood, beam, high = M["hall-wood"], M["hall-beam"], 2.20
    s = Shape("cabinet", 1)
    c, w, d = (x0 + x1) / 2, x1 - x0, y1 - y0
    block(s, (c, y1 - 0.012, high / 2 + 0.05), (w, 0.024, high - 0.05), mat=beam, bevel=0.004, tint=0.0)
    for x in (x0 + 0.025, x1 - 0.025):
        block(s, (x, (y0 + y1) / 2, high / 2 + 0.05), (0.050, d, high - 0.05), mat=wood, bevel=0.008, tint=0.0)
    block(s, (c, (y0 + y1) / 2, 0.14), (w, d, 0.12), mat=wood, bevel=0.010, tint=0.0)
    block(s, (c, (y0 + y1) / 2 - 0.01, high + 0.03), (w + 0.05, d + 0.04, 0.06), mat=wood, bevel=0.012, tint=0.0)
    block(s, (c, (y0 + y1) / 2 - 0.02, high + 0.085), (w + 0.13, d + 0.09, 0.05), mat=M["hall-gold"], bevel=0.012, tint=0.0)
    block(s, (c, (y0 + y1) / 2 - 0.01, high + 0.13), (w + 0.07, d + 0.05, 0.05), mat=wood, bevel=0.014, tint=0.0)
    for x in (x0 + 0.07, x1 - 0.07):
        for y in (y0 + 0.07, y1 - 0.07):
            lathe(s, [(0.0, 0.0), (0.030, 0.004), (0.045, 0.030), (0.040, 0.060), (0.048, 0.085), (0.0, 0.085)], place(x, y, 0), 14, wood, tint=0.0)
    rail = 1.93
    tube(s, [(x0 + 0.05, (y0 + y1) / 2, rail), (x1 - 0.05, (y0 + y1) / 2, rail)], 0.013, 8, M["hall-gold"], 2, tint=0.0)
    room.put(s)
    for side, hinge, turn in ((-1, x0 + 0.02, -112), (1, x1 - 0.02, 118)):
        m = place(hinge, y0 - 0.005, 0.20, turn=turn)
        s = Shape(f"cabinet-door-{side}", 1)
        wide = w / 2 - 0.02
        mid = Vector((-side * wide / 2, 0, (high - 0.20) / 2))
        block(s, m @ mid, (wide, 0.030, high - 0.20), m.to_3x3(), wood, bevel=0.006, tint=0.0)
        for z, h in ((0.42, 0.66), (1.36, 1.02)):
            for out in (-0.019, 0.019):
                block(s, m @ Vector((-side * wide / 2, out, z)), (wide - 0.15, 0.010, h), m.to_3x3(), beam, bevel=0.004, tint=0.0)
        room.put(s)
    # Seven robes: three white for the new ones, four in the elements' colours.
    white = ("#fbf7ef", "#bdb2c8")
    robes = [(white, "hall-cloth"), (white, "hall-gold"), (("#4a74c0", "#2b4683"), "hall-gold"), (white, "hall-cloth"),
        (("#c94a4a", "#7d2840"), "hall-gold"),
        (("#4f9a6a", "#2c5a50"), "hall-gold"), (("#7a5cb0", "#443674"), "hall-gold")]
    for k, ((lit, shade), trim) in enumerate(robes):
        kept = clothes.garment("gown", 0, 0.0, M[trim], k + 3, 1.12, 0.96, 1.56)
        plain, tones_ = clothes.cloth(0, 0.0)
        swap = dict(zip((plain, f"cloth-fold-{tones_[0]}"), robe_tones(lit, shade)))
        kept.m = [swap.get(m, m) for m in kept.m]
        room.put(kept, place(x0 + 0.20 + (w - 0.40) * k / 6, (y0 + y1) / 2, rail, turn=(-52, -46, -56, -48, -54, -47, -53)[k]))
    here = emporium.Turned(room, place(c, 0, high + 0.155))
    here.put(clothes.hat_box(1, 0.35, 0.17, 0.17, 2), place(-0.48, y0 + 0.28, 0))
    here.put(magic.tomes(0.34, 0.24, 5), place(0.42, y0 + 0.26, 0))


def desk(room, hour):
    """The hall's desk before the middle window: a book lying open, letters, ink and a quill, a tray of small flasks, the lamp for the evening."""
    x0, x1, y0, y1 = DESK
    wood, beam, gold = M["hall-wood"], M["hall-beam"], M["hall-gold"]
    s = Shape("desk", 1)
    block(s, ((x0 + x1) / 2, (y0 + y1) / 2, HIGH - 0.022), (x1 - x0 + 0.08, y1 - y0 + 0.08, 0.044), mat=wood, bevel=0.012, tint=0.0)
    for a, b in ((x0, x0 + 0.40), (x1 - 0.40, x1)):
        block(s, ((a + b) / 2, (y0 + y1) / 2, 0.40), (b - a, y1 - y0, 0.68), mat=wood, bevel=0.010, tint=0.0)
        for k in range(3):
            z = 0.62 - 0.205 * k
            block(s, ((a + b) / 2, y0 - 0.006, z), (b - a - 0.06, 0.020, 0.175), mat=beam, bevel=0.006, tint=0.0)
            ellipsoid(s, ((a + b) / 2, y0 - 0.024, z), X * 0.016, Y * 0.014, Z * 0.016, gold, 12, 7)
    block(s, ((x0 + x1) / 2, y0 + 0.10, 0.62), (x1 - x0 - 0.80, 0.030, 0.24), mat=beam, bevel=0.006, tint=0.0)
    room.put(s)
    room.put(wares.open_book(0.44, 0.28, 3), place(-0.18, y0 + 0.22, HIGH + 0.002, turn=6))
    s = Shape("letters", 2)
    paper, ink_ = add("paper", "#f8f1df", "#b9aab6"), add("ink-mark", "#6a6078", "#443c58")
    for k, (x, y, turn) in enumerate(((0.10, 0.18, -14), (0.13, 0.21, 9), (0.11, 0.19, -3))):
        m = place(x + 0.02, y0 + y, HIGH + 0.003 + 0.003 * k, turn=turn)
        block(s, m.translation, (0.21, 0.28, 0.0025), m.to_3x3(), paper, bevel=0.0, tint=0.0)
    for k in range(7):
        s.part(0.0, line=False)
        a, b = m @ Vector((-0.075, 0.10 - 0.030 * k, 0.0022)), m @ Vector((0.075 - 0.02 * (k % 3), 0.10 - 0.030 * k, 0.0022))
        s.face(s.add([a - Y * 0.003, b - Y * 0.003, b + Y * 0.003, a + Y * 0.003]), ink_)
    lathe(s, [(0.0, 0.0), (0.034, 0.0), (0.038, 0.012), (0.034, 0.040), (0.016, 0.048), (0.016, 0.058), (0.021, 0.060), (0.0, 0.056)],
        place(0.33, y0 + 0.14, HIGH), 18, add("ink-glass", "#3f5c8c", "#26355e", gloss=0.8), tint=0.0)
    room.put(s)
    emporium_people.quill(room, Vector((0.33, y0 + 0.14, HIGH + 0.045)), Vector((0.425, y0 + 0.17, HIGH + 0.29)))
    for k, (x, colour, level) in enumerate(((-0.62, ("#d8504a", "#8c2c40"), 0.7), (-0.53, ("#5fb87a", "#2f7058"), 0.55),
            (-0.45, ("#6a8fe0", "#3a4f9c"), 0.8))):
        room.put(wares.jar(0.13 + 0.02 * (k % 2), 0.034, colour, level, "cork", 0, k), place(x, y0 + 0.20 + 0.03 * (k % 2), HIGH))
    room.put(magic.tomes(0.20, 0.20, 12), place(-0.56, y1 - 0.12, HIGH))
    lamp(room, hour != "day")
    cup = Shape("cup", 1)
    lathe(cup, [(0.0, 0.0), (0.024, 0.0), (0.026, 0.004), (0.037, 0.045), (0.040, 0.066), (0.036, 0.066), (0.032, 0.050), (0.0, 0.048)],
        place(*CUP), 20, add("cup", "#f4f0ec", "#aaa4ba", gloss=0.6), tint=0.0)
    lathe(cup, [(0.0, 0.0), (0.050, 0.004), (0.062, 0.012), (0.058, 0.013), (0.0, 0.006)], place(*CUP), 22, M["hall-cloth"], tint=0.0)
    tube(cup, [CUP + Vector((-0.036, 0, 0.054)), CUP + Vector((-0.062, 0, 0.045)), CUP + Vector((-0.056, 0, 0.022)),
        CUP + Vector((-0.030, 0, 0.016))],
        0.0045, 7, add("cup", "#f4f0ec", "#aaa4ba", gloss=0.6), 12, tint=0.0)
    room.put(cup)
    # The chair behind it.
    room.put(clothes.chair(0.46), place(-0.08, y1 + 0.42, 0, turn=184, size=1.06))


CUP = Vector((-0.36, 8.34, HIGH))


def lamp(room, lit):
    """A reading lamp: a foot and a stem of brass, a shade of green glass."""
    s = Shape("lamp", 1)
    gold = M["hall-gold"]
    lathe(s, [(0.0, 0.0), (0.070, 0.0), (0.072, 0.012), (0.034, 0.026), (0.012, 0.045), (0.011, 0.20), (0.030, 0.215), (0.032, 0.235), (0.0, 0.240)],
        place(*LAMP), 24, gold, tint=0.0)
    room.put(s)
    s = Shape("lamp-shade", 1)
    mat = add("lamp-shade-lit", "#9be8a4", "#58c07c", glow=1.0) if lit else add("lamp-shade", "#4f9a6c", "#2b5c52", gloss=0.9)
    lathe(s, [(0.022, 0.345), (0.060, 0.330), (0.096, 0.290), (0.112, 0.245), (0.106, 0.245), (0.090, 0.285), (0.056, 0.322), (0.022, 0.336)],
        place(*LAMP),
        26, mat, tint=0.0)
    room.put(s, shadow=not lit)
    if lit:
        s = Shape("lamp-light", 1)
        s.part(0.0, smooth=True)
        ellipsoid(s, LAMP + Z * 0.262, X * 0.030, Y * 0.030, Z * 0.040, M["flame-in"], 14, 8)
        room.put(s, shadow=False)


def bench(room):
    """The low bench the smaller students sit on."""
    s = Shape("students-bench", 1)
    m = STUDENTS
    block(s, m @ Vector((0, 0, SEAT - 0.019)), (1.12, 0.30, 0.038), m.to_3x3(), M["hall-wood"], bevel=0.010, tint=0.0)
    for x in (-0.44, 0.44):
        block(s, m @ Vector((x, 0, (SEAT - 0.038) / 2)), (0.045, 0.24, SEAT - 0.038), m.to_3x3(), M["hall-beam"], bevel=0.010, tint=0.0)
    room.put(s)


SEAT = 0.30
STUDENTS = place(2.44, 7.70, 0, turn=-42)


def crest():
    """The Institute's own crest (old-game/scripts/forge-art.js, LOGOS), for a banner: a star over an open book with two lines on each page. In
    small pieces, since the cloth waves. (0, 0) is the crest's middle, 1 the banner's width."""
    size = 0.036
    at = lambda x, y: (x * size, (14.0 - y) * size)  # noqa: E731
    on = lambda a, b, t: (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t)  # noqa: E731
    heart, tips, inner = (0.0, 4.6), ((0.0, -0.8), (5.0, 4.6), (0.0, 10.0), (-5.0, 4.6)), ((1.3, 3.3), (1.3, 5.9), (-1.3, 5.9), (-1.3, 3.3))
    star = [[on(heart, tips[k], q / 5), on(inner[k - side], tips[k], q / 5), on(inner[k - side], tips[k], (q + 1) / 5),
        on(heart, tips[k], (q + 1) / 5)]
        for k in range(4) for side in (0, 1) for q in range(5)]
    pages, columns = [], (0.45, 1.9, 3.6, 5.3, 7.0, 8.7, 10.5)
    bulge = lambda x: -1.7 * 4 * (x / 10.5) * (1 - x / 10.5)     # noqa: E731
    for side in (-1, 1):
        for k, (a, b) in enumerate(zip(columns, columns[1:])):
            inside = 0 < k < 5
            for top, foot in (((12.4, 15.4), (16.4, 19.2), (20.2, 23.4)) if inside else ((12.4, 23.4),)):
                pages.append([(side * a, top + bulge(a)), (side * b, top + bulge(b)), (side * b, foot + bulge(b)), (side * a, foot + bulge(a))])
    return [[at(*q) for q in piece] for piece in star + pages]


def hangings(room):
    masonry.banner(room, (3.42, WALL - 0.14, 2.86), place(), 0.62, 1.60, crest(), 2, M["hall-cloth"])
    at = spot(1158, 560, 8.7)                                              # a laurel behind the class: the pupil's small sign stands before it
    room.put(wares.plant(1.15, 0.60, 9, "leafy", 0.19, ("herb", "herb")), place(at.x, at.y, 0))
    at = spot(66, 640, 7.4)
    room.put(wares.plant(0.95, 0.52, 11, "fern", 0.17, ("herb", "herb")), place(at.x, at.y, 0))


def robe_tones(lit, shade):
    """A robe's cloth and the tone of its folds."""
    return add(f"robe-{lit}", lit, shade), add(f"robe-fold-{lit}", mixed(lit, shade, 0.60), mixed(shade, "#241a30", 0.28))


def bandage_basket(room, here):
    """The healer's basket: rolled bandages, herbs in flower, a flask of salve."""
    room.put(things.basket(0.23, 0.19, 2, False), here)
    linen, turn_ = add("bandage", "#fdf8ec", "#bcb0c4"), add("bandage-turn", "#d6cab8", "#978ca4")
    s = Shape("bandages", 3)
    lathe(s, [(0.0, 0.115), (0.205, 0.125)], here, 24, M["straw-old"], tint=-0.3)
    for k, (x, y, z, turn, tip) in enumerate(((-0.105, -0.080, 0.165, -12, 62), (0.005, -0.115, 0.160, 4, 66), (0.110, -0.070, 0.165, 16, 60),
            (-0.050, 0.005, 0.180, 6, 40), (0.062, 0.020, 0.180, -8, 44), (0.000, -0.050, 0.262, 64, 90), (-0.135, 0.040, 0.165, 0, 20))):
        m = here @ place(x, y, z, turn=turn, tip=tip)
        r, h = 0.050 + 0.004 * (k % 3), 0.050
        lathe(s, [(0.0, -h), (r, -h), (r, h - 0.004), (r - 0.004, h)], m, 20, linen, tint=0.0)
        rings = 4
        for q in range(rings):                                            # its turns, seen from the end
            a, b = (r - 0.004) * (1 - q / rings), (r - 0.004) * (1 - (q + 1) / rings)
            ids = [s.add([m @ Vector((v * math.cos(2 * math.pi * j / 20), v * math.sin(2 * math.pi * j / 20), h)) for j in range(20)])
                for v in (a, b + (a - b) * 0.30, b + 0.0005)]
            s.part(0.0, line=False)
            s.bridge(ids[0], ids[1], linen)
            s.bridge(ids[1], ids[2], turn_)
    room.put(s)
    s, fresh = Shape("basket-herbs", 5), add("fresh", "#7fb04c", "#43683f")
    for i in range(20):
        a, q = 0.5 + 0.115 * i, 0.10 + 0.07 * ((i * 0.618) % 1)
        root = here @ Vector((q * math.cos(a) * 1.05, q * math.sin(a), 0.165))
        wares.leaf(s, root, Vector((math.cos(a) * 0.55, math.sin(a) * 0.45, 1.0)), 0.13 + 0.05 * ((i * 0.37) % 1),
            fresh if i % 3 else M["herb"], 0.60)
        if i % 4 == 1:
            wares.bloom(s, root + Vector((0.02 * math.cos(a), -0.02, 0.145)), 0.026, add("hall-bloom", "#f6f0ff", "#b8a4dc"))
    room.put(s)
    room.put(wares.jar(0.17, 0.042, ("#e6a03c", "#9c5a34"), 0.75, "cork", 0, 3), here @ place(0.150, 0.055, 0.130, tip=-4, roll=8))


def robe_crate(room, here):
    """An open crate with folded robes for the new ones."""
    room.put(things.crate(0.56, 0.38, 0.21, 6), here)
    white = ("#fbf7ef", "#bdb2c8")
    piles = (((white, "hall-cloth"), (white, "hall-gold"), (("#4a74c0", "#2b4683"), "hall-gold"), (white, "hall-cloth")),
        ((white, "hall-gold"), (("#c94a4a", "#7d2840"), "hall-gold"), (white, "hall-cloth"), (white, "hall-gold")))
    for side, pile in zip((-1, 1), piles):
        z = 0.035
        for k, ((lit, shade), trim) in enumerate(pile):
            kept = wares.folded(1, 0.235, 0.31, 0.066, 3 * k + side + 2, (1,))
            high = kept.high
            cloth_, _ = robe_tones(lit, shade)
            kept.m = [cloth_] * len(kept.m)
            lies = here @ place(side * 0.130 + 0.004 * (k % 2), 0.004 * (k % 3), z, turn=(1.5, -2, 1, -1)[k] * side)
            room.put(kept, lies)
            s = Shape("robe-trim", 9 * k + side)                          # its hem along the front fold, and on the topmost its collar
            tube(s, [lies @ Vector((-0.106 + 0.0212 * q, -0.1575, high * 0.5)) for q in range(11)], 0.0085, 8, M[trim], tint=0.0)
            if k == len(pile) - 1:
                neck = [(-0.062, 0.120), (-0.052, 0.070), (-0.026, 0.020), (0.0, -0.012), (0.026, 0.020), (0.052, 0.070), (0.062, 0.120)]
                path, _ = spline_path([lies @ Vector((x, y, high - 0.002)) for x, y in neck], 25)
                tube(s, path, 0.0085, 8, M[trim], tint=0.0)
                tube(s, [lies @ Vector((0, -0.012 - 0.026 * q, high - 0.003)) for q in range(6)], 0.0050, 7, M[trim], tint=0.0)
            room.put(s)
            z += high
    return z


def satchel(room, here):
    """The class's books and a satchel that leans on them, its strap on the floor."""
    z = 0.0
    for i, (wide, thick) in enumerate(((0.34, 0.056), (0.31, 0.044), (0.33, 0.060), (0.27, 0.040))):
        room.put(wares.book(wide, thick, 0.24, i + 1, i), here @ place(0.13 + 0.015 * (i % 2) - wide / 2, 0.02, z + thick / 2, turn=(3, -6, 7, -10)[i])
            @ Matrix.Rotation(math.radians(90), 4, "Y"))
        z += thick
    s = Shape("satchel", 1)
    hide, edge = add("satchel", "#a8683e", "#643b36"), M["leather-dark"]
    m = here @ place(0.385, -0.150, 0.004, turn=16, tip=-13)
    flat = m.to_3x3()
    wide, high, deep = 0.33, 0.25, 0.095
    block(s, m @ Vector((0, 0, high / 2)), (wide, deep, high), flat, hide, bevel=0.016, tint=0.0)
    block(s, m @ Vector((0, -deep / 2 - 0.004, high * 0.66)), (wide + 0.012, 0.012, high * 0.70), flat, hide, bevel=0.005, tint=0.06)      # its flap
    block(s, m @ Vector((0, -0.002, high + 0.003)), (wide + 0.012, deep + 0.014, 0.012), flat, hide, bevel=0.005, tint=0.06)
    block(s, m @ Vector((0, -deep / 2 - 0.0085, high * 0.335)), (wide + 0.014, 0.006, 0.012), flat, edge, bevel=0.002, tint=0.0)
    for x in (-0.095, 0.095):
        block(s, m @ Vector((x, -deep / 2 - 0.013, high * 0.36)), (0.026, 0.007, 0.115), flat, edge, bevel=0.002, tint=0.0)
        block(s, m @ Vector((x, -deep / 2 - 0.018, high * 0.40)), (0.040, 0.006, 0.030), flat, M["hall-gold"], bevel=0.002, tint=0.0)
    ends = [m @ Vector((side * (wide / 2 + 0.006), 0, high * 0.86)) for side in (-1, 1)]
    path, _ = spline_path([ends[1], ends[1] + Vector((0.050, -0.02, -0.07))]
        + [here @ Vector((x, y, 0.012)) for x, y in ((0.62, -0.17), (0.56, -0.34), (0.36, -0.36), (0.24, -0.27))], 40)
    s.part(0.0, smooth=True)
    sweep(s, path, [Vector((0.0, 1.0, 0.25))] * 40, lambda i: oval(0.0045, 0.0135, 8), mat=edge)
    room.put(s)


def floor_things(room):
    """What stands in front, where the window's panels lie over it, clear of the star: each belongs to someone in the hall."""
    at = spot(118, 662, 4.82)
    bandage_basket(room, place(at.x, at.y, 0, turn=20))
    at = spot(236, 852, 3.36)
    robe_crate(room, place(at.x, at.y, 0, turn=11))
    at = spot(1016, 812, 3.58)
    satchel(room, place(at.x, at.y, 0, turn=-10))


def outside(room):
    """The lake far below, bands of light on it, a sail, the other shore with its woods and hills."""
    s = Shape("lake", 4)
    s.part(0.0, smooth=False)
    s.face(s.add([(-160, 30, LAKE), (160, 30, LAKE), (190, 330, LAKE), (-190, 330, LAKE)]), M["lake"])
    for k in range(120):                                                  # one thing with the water, so that what stands before it keeps its line
        y = 78 + 240 * (k / 120) ** 1.5
        x = s.rng.uniform(-0.24, 0.25) * y
        w, h = s.rng.uniform(0.010, 0.036) * y, 0.0022 * y * y / 78 * s.rng.uniform(0.7, 1.5)
        s.part(0.0, smooth=False, line=False)
        s.face(s.add([(x - w, y, LAKE + 0.02), (x - w * 0.3, y - h, LAKE + 0.02), (x + w, y - h * 0.2, LAKE + 0.02),
            (x + w * 0.4, y + h, LAKE + 0.02)]),
            M["lake-light"])
    room.put(s)
    sail(room, Vector((6.4, 142, LAKE)), 5.6)
    sail(room, Vector((-36.0, 226, LAKE)), 5.6)
    country.ground(room, (-170, 286, 170, 420), M.meadow, lambda x, y: LAKE + 0.5 + 0.03 * (y - 286), 20, 8, "shore")
    country.wood(room, [(-96 + 7.4 * i, 296 + 6 * math.sin(2.1 * i), LAKE) for i in range(27)], 8.0, 2)
    country.hills(room, (("hill", 330, 17.0, 0.035, 2), ("far-hill", 560, 52, 0.012, 3)), (-0.32, 0.32), (0.0, 0.062))


def sail(room, at, high):
    s = Shape("sail", 1)
    hull, cloth = add("boat", "#9a5c3c", "#5f3a38", figure=0.5), add("sail", "#fffaf0", "#cfc4d8", figure=0.5)
    s.part(0.0, smooth=False)
    w = high * 0.34
    a = s.add([at + Vector(p) for p in ((-w, 0, 0.75), (w * 1.1, 0, 0.85), (w * 0.72, 0, 0.0), (-w * 0.72, 0, 0.0))])
    s.face(a, hull)
    s.part(0.0, smooth=False)
    s.face(s.add([at + Vector(p) for p in ((0.05, -0.1, high + 0.6), (0.05, -0.1, 1.15), (-w * 0.95, -0.1, 1.25), (-w * 0.45, -0.1, high * 0.62))]),
        cloth)
    s.part(-0.1, smooth=False)
    s.face(s.add([at + Vector(p) for p in ((0.16, -0.1, high * 0.94), (w * 0.95, -0.1, 1.05), (0.16, -0.1, 1.15))]), cloth)
    tube(s, [at + Vector((0.10, 0, 0.6)), at + Vector((0.10, 0, high + 0.9))], 0.07, 5, hull, 2, tint=0.0)
    room.put(s)


def way(side, steep):
    """The way a light runs into the room: `side` degrees from straight at the eye toward the left, `steep` degrees down."""
    a, b = math.radians(side), math.radians(steep)
    return Vector((-math.sin(a) * math.cos(b), -math.cos(a) * math.cos(b), -math.sin(b)))


# By day so that whole windows with their bars fall on the free floor, before the desk and between those who stand there.
SUNS = {"day": way(-17, 22), "dusk": way(27, 13), "night": way(10, 25)}


def lights(hour):
    for x0, z0, x1, spring, rise in WINDOWS:
        stage.lamp("sky", "AREA", ((x0 + x1) / 2, WALL + 0.05, (z0 + spring + rise * 0.6) / 2), 150, ((x0 + x1) / 2 - 0.4, 6.0, 0.7),
            shape="RECTANGLE",
            size=x1 - x0 - 0.05, size_y=spring - z0 + rise * 0.5)
    stage.sun("day", SUNS["day"], 3.2, 0.2)
    stage.sun("dusk", SUNS["dusk"], 3.2, 0.8)
    stage.sun("moon", SUNS["night"], 3.2, 0.6)
    # The sign's light is the group `fire`, which breathes in the finished picture (moves.py); its colour is the room's own (facts).
    stage.lamp("fire", "POINT", slate_at(0.0, 0.0, 0.22), 26, shadow_soft_size=0.12)
    if hour == "day":                                                     # the small sign's, on the pupil's palm and face
        stage.lamp("fire", "POINT", PALM + Vector((0, -0.06, SMALL)), 2.2, shadow_soft_size=0.05)
    if hour == "dusk":
        for at in GLOBES:
            stage.lamp("lamp", "POINT", at + Vector((0, -0.12, 0)), 40, shadow_soft_size=0.08)
    if hour != "day":
        stage.lamp("lamp", "POINT", LAMP + Vector((0, -0.03, 0.235)), 40, shadow_soft_size=0.04)
        stage.lamp("lamp", "POINT", LAMP + Vector((-0.10, -0.25, 0.42)), 14, shadow_soft_size=0.12)
    stage.lamp("fill", "AREA", (-0.4, 0.4, 2.7), 420, (0.0, 11.0, 1.4), shape="RECTANGLE", size=5.0, size_y=2.2)
    stage.lamp("fill", "AREA", (2.2, 4.6, 2.3), 60, (2.0, 7.7, 1.40), shape="RECTANGLE", size=1.4, size_y=0.8)     # the class's faces
    stage.lamp("fill", "AREA", (-1.3, 4.4, 2.2), 60, (-1.6, 7.3, 1.20), shape="RECTANGLE", size=1.4, size_y=0.8)   # the healer's


def build(region="oak", people=True, hour="day"):
    room = Room(region)
    tones()
    del country.panes[:]
    shell(room)
    windows(room)
    globes(room, hour == "dusk")
    cabinet(room)
    desk(room, hour)
    slate(room)
    bench(room)
    hangings(room)
    floor_things(room)
    outside(room)
    if people:
        import hall_people
        hall_people.build(room, hour)
    lights(hour)
    return room


def facts(hour="day"):
    """What the painter must know of the room's shape (README.md)."""
    sign_at = slate_at(0.0, 0.0, 0.10)
    lit, deep = magic.ELEMENTS[SIGN]
    grid = [["#cfe6ff", "#ffeab0", "#cfe6ff"], ["#fff6de"] * 3, ["#fff6de"] * 3, ["#fff6de"] * 3, ["#fff6de"] * 3]
    openings = [{"rect": [x0, z0, x1, spring + rise * 0.72], "sky": 0.8, "air": 0.8, "bars": {"x": [0.5], "z": [0.80], "wide": 0.04}, "stain": grid,
        "much": 0.2} for x0, z0, x1, spring, rise in WINDOWS]
    burning = [] if hour == "day" else [[*(LAMP + Vector((0, 0, 0.26))), 1.0]]
    if hour == "dusk":
        burning += [[*at, 0.8] for at in GLOBES]
    much = {"day": 0.8, "dusk": 1.0, "night": 1.2}[hour]
    motes = [[sign_at.x, sign_at.y, sign_at.z - 0.05, 46, 92, 30, lit]]
    if hour == "day":                                                     # and a few over the pupil's hand
        motes.append([PALM.x, PALM.y, PALM.z + SMALL * 0.6, 9, 34, 9, lit])
    told = {"wall": WALL + 0.10, "sides": [LEFT - 0.2, RIGHT + 0.2], "openings": openings, "suns": {k: list(v) for k, v in SUNS.items()},
        "lights": {"fire": {"at": [[*sign_at, 1.0]], "size": 0.7, "power": 1.4}},
        "halos": [[*sign_at, 0.85, 0.9 * much, deep]] + [[*p[:3], 0.7, 0.7, "#ffd98a"] for p in burning],
        "steam": [{"at": [CUP.x, CUP.y, CUP.z + 0.066], "high": 58, "wide": 5.5, "turn": 0.6, "much": 0.50}] if hour == "day" else [],
        "motes": motes, "dust": [300, 60, 1000, 740],
        # White stone and white cloth: the sun lies on them as a warm tone below white, not as holes in the picture.
        "hours": {"day": {"light": {"fire": ["#ffdc7c", 0.80], "day": ["#ffd98c", 1.40]}, "beam": 0.22, "floor": 0.72, "air": ["#fff0cc", 0.55]},
            "dusk": {"light": {"fire": ["#ffd878", 0.80]}},
            "night": {"light": {"fire": ["#ffd070", 0.75]}, "floor": 0.70, "air": ["#a9c0ff", 0.34]}},
        "moon": [702, 148, 15.0], "stars": [440, 0, 960, 240], "clouds": [[486, 168, 46, 1], [716, 120, 52, 2], [930, 176, 44, 3]],
        "panes": [list(p) for p in country.panes]}
    if hour == "day":
        import hall_people
        small = PALM + Z * SMALL
        told["fine"] = [list(f) for f in hall_people.FINE]
        told["lights"]["fire"]["at"].append([*small, 0.10])
        told["halos"].append([*small, 0.55, 1.5, deep])
    if burning:
        told["lights"]["lamp"] = {"at": burning, "size": 0.7, "power": 1.6}
    return told
