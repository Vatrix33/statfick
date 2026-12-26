# The castle city's General Store (GM6 step C2; the old room `grandEmporium`, Docs/Game/Survey/towns-trade.md, 8.2): "Goods for the road", as a great
# trading house has them. Kept from the old picture: walls of board, the round-topped window, shelves up to the rafters on both sides, a shelf
# of glowing potions, the ladder with the shop's boy on it, a beam hung with things, planks, the long counter with scales, ledger, coins and a
# candle, the merchant in cap and beard, a customer to whom something is shown, a porter, sacks, a barrel, crates. No animal, as there was none.
#
# Not the town's store painted over: that one is a wall of shelves seen from the front, this one a nave. The shelves run into the depth on both
# sides, and at its end stands the window with the castle on its hill; the light comes from there toward us and catches the merchant from
# behind. Lanterns of coloured paper hang under the ties of the roof: by night they are the room's own sky.
import math

from mathutils import Matrix, Vector

import clothes
import country
import goods
import masonry
import stage
import things
import wares
from kit import Shape, X, Y, Z, block, ellipsoid, lathe, place, plate, sweep, timber, tube
from room import Room
from stage import spot
from tones import M, add, mixed

WALL, LEFT, RIGHT, EAVES = 15.0, -4.75, 3.20, 3.55
WINDOW = (-2.50, 1.02, -0.10, 2.36, 1.20)                         # its round top reaches 3.56
DEEP = 0.46                                                       # the side shelves
NEAR, END, BAYS = 7.30, 14.50, 6                                  # where they begin and end, and in how many bays
TOPS = (0.52, 0.96, 1.38, 1.80, 2.22, 2.66, 3.06)
COUNTER = (-1.98, 0.72, 6.98, 7.60)
HIGH = 0.98
CANDLE = Vector((-1.68, 7.22, HIGH))
NIGHT_CANDLE = Vector((-1.24, 7.14, HIGH))                        # by night beside the ledger
LADDER = (Vector((1.98, 9.62, 0.0)), Vector((2.66, 9.80, 2.86)))
LANTERNS = [((-3.30, 9.2, 2.36), 0.17, "rose"), ((-2.62, 9.2, 2.50), 0.13, "gold"), ((1.62, 9.2, 2.46), 0.16, "jade"),
    ((2.20, 9.2, 2.26), 0.13, "plum"),
    ((-2.96, 11.6, 2.62), 0.16, "jade"), ((-0.20, 11.6, 2.78), 0.15, "rose"), ((0.72, 11.6, 2.56), 0.18, "gold"), ((1.52, 11.6, 2.74), 0.14, "blue"),
    ((-3.86, 7.4, 2.24), 0.12, "blue"), ((1.02, 9.2, 2.62), 0.11, "gold")]
LATE = (5, 6, 7)                                                  # which of them still burn by night: over the counter's end, small and few
PAPER = {"rose": ("#ff8a72", "#e85d5c"), "gold": ("#ffd070", "#f2a344"), "jade": ("#8fdcaa", "#4fae86"), "plum": ("#d59af0", "#a067cc"),
    "blue": ("#8fc4ff", "#5b8fe0")}

BOARD = {"oak": ("#d9b98c", "#8f7068"), "sandstone": ("#ecd09a", "#ad8568"), "granite": ("#bfb3a4", "#766c74"), "basalt": ("#ab9285", "#6b5859")}
PLANK = {"oak": ("#b57f50", "#6c4639", "#9d6c43", "#5c3a32"), "sandstone": ("#cf9d62", "#865c42", "#bb8a52", "#754f3a"),
    "granite": ("#9a7a60", "#5b4540", "#866a53", "#4d3a38"), "basalt": ("#866253", "#503a3c", "#725145", "#432f34")}


def back(x, z, out):
    return Vector((x, WALL - out, z))


class Turned:
    """A room seen from one of its side walls: what is put there is made as if that wall were the back one, at y 0."""

    def __init__(self, room, matrix):
        self.room, self.matrix = room, matrix

    def put(self, shape, matrix=None, **more):
        return self.room.put(shape, self.matrix @ (matrix or Matrix.Identity(4)), **more)


LEFT_WALL = Matrix.Translation((LEFT, 0, 0)) @ Matrix.Rotation(math.pi / 2, 4, "Z")          # along the wall +x is the room's +y
RIGHT_WALL = Matrix.Translation((RIGHT, 0, 0)) @ Matrix.Rotation(-math.pi / 2, 4, "Z")        # and here the room's -y


def shell(room):
    board = M["warm-board"]
    masonry.wall(room, "wall-back", back, (LEFT - 0.05, -0.1, RIGHT + 0.05, 5.2), WINDOW, board, 0.34)
    for side, x, sign in (("left", LEFT, 1), ("right", RIGHT, -1)):
        room.backing(f"wall-{side}", lambda y, z, out, x=x, sign=sign: Vector((x + sign * (out - 0.02), y, z)), (-1.0, 0, WALL, 5.2), [], M.beam)
        s = Shape(f"boards-{side}", 2)
        for i in range(18):
            z = 0.10 + 0.205 * i
            timber(s, (x, 4.0, z), (x, WALL, z), 0.03, 0.198, mat=board, bevel=0.005, vary=0.09, wobble=0.002)
        room.put(s)
    s = Shape("boards-back", 3)
    n = 38
    for i in range(n):
        x = LEFT + (RIGHT - LEFT) * (i + 0.5) / n
        w = (RIGHT - LEFT) / n
        top = masonry.width(WINDOW, 2.36, 0.10)
        if top[0] < x < top[1]:                                           # under the window and over it
            for a, b in ((0.0, WINDOW[1] - 0.05), (WINDOW[3] + WINDOW[4] - 0.02, 4.6)):
                timber(s, (x, WALL - 0.012, a), (x, WALL - 0.012, b), w - 0.007, 0.026, up=Y, mat=board, bevel=0.005, vary=0.09)
        else:
            timber(s, (x, WALL - 0.012, 0.0), (x, WALL - 0.012, 4.6), w - 0.007, 0.026, up=Y, mat=board, bevel=0.005, vary=0.09)
    room.put(s)
    # Posts, the eaves' beams, the ties across the room with their curved braces.
    s = Shape("frame", 1)
    for x in (LEFT + 0.10, WINDOW[0] - 0.24, WINDOW[2] + 0.24, RIGHT - 0.10):
        timber(s, (x, WALL - 0.08, 0), (x, WALL - 0.08, 4.6), 0.19, 0.15, up=Y, mat=M.beam, bevel=0.018, vary=0.03)
    timber(s, (LEFT, WALL - 0.06, 0.12), (RIGHT, WALL - 0.06, 0.12), 0.10, 0.24, mat=M.beam, vary=0.0)
    for y in (6.0, 9.2, 11.6, 13.9):
        z = {6.0: 3.0, 9.2: 3.02, 11.6: 3.22, 13.9: 3.42}[y]
        timber(s, (LEFT, y, z), (RIGHT, y, z), 0.20, 0.24, mat=M.beam, bevel=0.028, wobble=0.010, vary=0.0)
        for side, x in ((1, LEFT + DEEP + 0.02), (-1, RIGHT - DEEP - 0.02)):
            s.part(0.0, smooth=False)
            line = [Vector((x + side * 0.75 * (1 - math.cos(q)), y, z - 0.75 + 0.70 * math.sin(q))) for q in (math.pi / 2 * k / 8 for k in range(9))]
            sweep(s, line, Y, lambda i: [(-0.05, -0.06), (0.05, -0.06), (0.05, 0.06), (-0.05, 0.06)], mat=M.beam)
    room.put(s)
    room.dark(LEFT - 0.1, RIGHT + 0.1, -1.0, WALL + 0.5, 5.2, ("near",))
    room.planks(LEFT, RIGHT, WALL, M["floor-plank"], 4, (0.20, 0.28))


def window(room):
    """The great window: an arch of oak, its panes between bars, a fan in its head; a deep sill with plants and a spyglass."""
    x0, z0, x1, spring, r = WINDOW
    c = (x0 + x1) / 2
    y = WALL + 0.18
    s = Shape("window-frame", 1)
    edge = [Vector((x, y, z)) for x, z in [(x0, z0), (x0, (z0 + spring) / 2)] + masonry.head(WINDOW, 0.0, 34) + [(x1, (z0 + spring) / 2), (x1, z0)]]
    s.part(0.0)
    w, b = 0.060, 0.012
    sweep(s, edge, Y, lambda i: [(w, b - w), (w, w - b), (w - b, w), (b - w, w), (-w, w - b), (-w, b - w), (b - w, -w), (w - b, -w)], mat=M.beam)
    for k in range(1, 6):
        x = x0 + (x1 - x0) * k / 6
        timber(s, (x, y, z0), (x, y, spring), 0.050 if k in (2, 4) else 0.026, 0.050, up=Y, mat=M.beam, bevel=0.006, tint=0.0)
    for k in range(4):
        z = z0 + 0.02 + (spring - z0 - 0.02) * k / 3
        timber(s, (x0, y, z), (x1, y, z), 0.05, 0.060 if k in (0, 3) else 0.026, mat=M.beam, bevel=0.006, tint=0.0)
    for k in range(1, 8):                                                 # the fan
        a = math.pi * k / 8
        tube(s, [(c - 0.36 * math.cos(a), y, spring + 0.36 * math.sin(a)), (c - r * math.cos(a), y, spring + r * math.sin(a))], 0.014, 7, M.beam, 2,
            tint=0.0)
    for q in (0.36, 0.80):
        tube(s, [(c - q * math.cos(math.pi * k / 24), y, spring + q * math.sin(math.pi * k / 24)) for k in range(25)], 0.017, 7, M.beam, 30, tint=0.0)
    room.put(s)
    s = Shape("window-case", 1)                                           # its case toward the room, with a keystone of wood
    case = [Vector((x, WALL - 0.045, z)) for x, z in [(x0 - 0.06, z0), (x0 - 0.06, spring)] + masonry.head(WINDOW, 0.06,
        34)[1:-1] + [(x1 + 0.06, spring),
        (x1 + 0.06, z0)]]
    s.part(0.0, smooth=False)
    sweep(s, case, Y, lambda i: [(-0.055, -0.03), (0.055, -0.03), (0.075, 0.0), (0.055, 0.03), (-0.055, 0.03)], mat=M["shop-paint"])
    block(s, (c, WALL - 0.07, spring + r + 0.08), (0.20, 0.12, 0.26), mat=M["shop-paint"], bevel=0.018, tint=0.04)
    timber(s, (x0 - 0.26, WALL - 0.05, z0 - 0.045), (x1 + 0.26, WALL - 0.05, z0 - 0.045), 0.52, 0.08, mat=M.wood, bevel=0.014, tint=0.0)
    room.put(s)
    put = lambda shape, x, **k: room.put(shape, place(x, WALL - 0.10, z0, **k))                                                          # noqa: E731
    put(wares.plant(0.52, 0.26, 3, "leafy", 0.105, ("herb", "herb"), M.red), x0 + 0.24)
    put(wares.plant(0.60, 0.30, 5, "fern", 0.110, ("herb", "herb")), x1 - 0.26)


def filled(turned, a, b, z, high, seed, kind, wall=0.0):
    """One board of a side shelf between a and b, `high` free over it, stocked by what the seed says: rows of one kind of ware, as a big house
    has them; `kind` says which."""
    import random
    rng = random.Random(seed * 7919 + 13)
    y = wall - DEEP * 0.52
    front = wall - DEEP + 0.13
    width = b - a
    tall = min(high - 0.05, 0.36)
    put = lambda shape, x, y_=y, dz=0.0, **k: turned.put(shape, place(x, y_, z + dz, **k))                                               # noqa: E731
    row = lambda n: [a + width * (i + 0.5) / n for i in range(n)]                                                                         # noqa: E731
    sweets = [("#d8423e", "#86253a"), ("#f0b63c", "#a96c33"), ("#6aa84c", "#3a6748"), ("#8a5530", "#52303a"), ("#f1e0b8", "#b59a92"),
        ("#7a5aa8", "#47336e")]
    tins = [("#a8413c", "#642638"), ("#3f7f78", "#28505a"), ("#c08a34", "#7a4c33"), ("#5c6f9c", "#364069"), ("#8c3b4a", "#54243c"),
        ("#5f8a56", "#38564c")]
    if kind == 0:
        for i, x in enumerate(row(5)):
            put(wares.jar(tall * 0.86, 0.088, sweets[(i + seed) % 6], rng.uniform(0.55, 0.85), "tin", 12, i), x, front + 0.05)
    elif kind == 1:
        for i, x in enumerate(row(3)):
            put(wares.folded(max(3, int(tall / 0.062)), width / 3 * 0.92, 0.32, 0.058, seed + i,
                [(seed + i) % 6, (seed + i + 2) % 6, (seed + i + 3) % 6]), x)
    elif kind == 2:
        put(wares.books(width * 0.92, seed), (a + b) / 2, front + 0.10)
    elif kind == 3:
        for i, x in enumerate(row(4)):
            put(wares.crock(tall * (0.80 + 0.14 * (i % 2)), 0.108, M.glaze if (i + seed) % 2 else add("salt-glaze", "#cfc6b8", "#8b8294"),
                None if (i + seed) % 2 else add("cobalt", "#4a6a9c", "#2c4070")), x, front + 0.05)
    elif kind == 4:
        for i, x in enumerate(row(6)):
            put(wares.tin(tall * (0.55 + 0.13 * (i % 3)), 0.072, tins[(i + seed) % 6], i, i % 3 == 1), x, front + 0.04)
    elif kind == 5:
        for i, x in enumerate(row(6)):
            for k in range(2 if i % 3 else 1):
                hue = (seed * 1.7 + i * 0.8) % 12
                turned.put(clothes.bolt(0.068, 0.34, hue, 0.05 * k, seed + i), place(x + 0.03 * k, y, z + 0.068 + 0.125 * k, roll=40 * i))
    elif kind == 6:
        put(wares.crate_box(width * 0.42, 0.34, tall * 0.55, seed, M.red), a + width * 0.24)
        put(wares.crate_box(width * 0.34, 0.30, tall * 0.36, seed + 1), a + width * 0.24, dz=tall * 0.56)
        put(things.basket(0.145, 0.13, 1), a + width * 0.70, front + 0.10)
    elif kind == 7:
        for i, x in enumerate(row(3)):
            iron, glass = things.lantern(tall / 0.34 * 0.86, seed + i)
            for part, shadow in ((iron, True), (glass, False)):
                turned.put(part, place(x, front + 0.08, z + tall * 0.96, turn=25 * i), shadow=shadow)
    else:
        put(wares.kettle(tall * 0.72, 0.118, M.copper, 1), a + width * 0.20, front + 0.06, turn=10)
        put(things.pot(0.115, tall * 0.55, 3, M["iron-dark"], True), a + width * 0.52, front + 0.06)
        put(wares.kettle(tall * 0.62, 0.105), a + width * 0.82, front + 0.06, turn=160)


def shelves(room):
    for side, matrix, sign in (("left", LEFT_WALL, 1), ("right", RIGHT_WALL, -1)):
        turned = Turned(room, matrix)
        x0, x1 = sorted((sign * NEAR, sign * END))
        bays = wares.shelves(turned, x0, x1, 0.0, TOPS, 0.0, DEEP, BAYS, M["shop-paint"], name=f"shelves-{side}")
        bays = bays if sign > 0 else bays[::-1]
        for i, (a, b) in enumerate(bays):
            for j, (z, over) in enumerate(zip(TOPS, TOPS[1:] + (3.46,))):
                if j == 0 and i > 3:
                    continue
                if side == "right" and j in (2, 3) and i in (0, 1):       # the potions, glowing
                    names = ["potion-of-health", "arcane-draught", "storm-ward", "potion-of-mana", "emberward-tonic", "tidal-ward",
                        "potion-of-greater-health",
                        "prismatic-ward", "elixir-of-kinship", "draught-of-haste"]
                    for k in range(5):
                        name = names[(k + 5 * (j == 3) + 3 * i) % 10]
                        thing = goods.good("flasks", name, 1.25)
                        x = a + (b - a) * (k + 0.5) / 5
                        turned.put(thing.shape(goods.stand(thing, x, -DEEP + 0.15, z, 0.30, 8 - 4 * k)))
                    continue
                filled(turned, a, b, z, over - z, i + 7 * j + (31 if side == "right" else 0), (4 * i + 2 * j + (5 if side == "right" else 0)) % 9)
        # Gilt letters' stand-ins: a carved crest over every second bay.
        for i, (a, b) in enumerate(bays):
            s = Shape("crest", i)
            c = (a + b) / 2
            shape = [(-0.20, 0.0), (0.20, 0.0), (0.15, 0.07), (0.07, 0.09), (0.0, 0.16), (-0.07, 0.09), (-0.15, 0.07)]
            plate(s, shape, 0.03, place(c, -DEEP - 0.03, TOPS[-1] + 0.10), M.trim, tint=0.0, bevel=0.006)
            turned.put(s)


def paper_lantern(size, colour, seed=0, burning=True):
    """A lantern of coloured paper, ribbed, its caps of wood, a tassel under it; its middle at 0."""
    s = Shape("paper-lantern", seed)
    lit, shade = PAPER[colour]
    paper = add("paper-" + colour, lit, shade, glow=0.85) if burning else add("paper-out-" + colour, mixed(lit, "#e8dccb", 0.25), shade)
    ribs = 7
    s.part(0.0, smooth=True)
    profile = []
    for k in range(ribs * 4 + 1):
        t = k / (ribs * 4)
        a = math.pi * (0.10 + 0.80 * t)
        profile.append((size * (math.sin(a) ** 0.72) * (1 - 0.045 * (0.5 + 0.5 * math.cos(2 * math.pi * k / 4))), -size * 1.12 * math.cos(a)))
    lathe(s, profile, None, 26, paper, tint=0.0)
    r = size * 0.42
    for z, q in ((-size * 1.09, -1), (size * 1.09, 1)):
        lathe(s, [(0.0, z - 0.014), (r, z - 0.014), (r, z + 0.014), (0.0, z + 0.014)], None, 18, M["leather-dark"], tint=0.0)
    lathe(s, [(0.0, -size * 1.16), (0.012, -size * 1.20), (0.010, -size * 1.30), (0.020, -size * 1.36), (0.015, -size * 1.78), (0.0, -size * 1.78)],
        None, 10,
        M.trim, tint=0.0)
    return s


def burning(hour):
    """The numbers of the lanterns that burn: by night, when the shop is shut, three of them."""
    return LATE if hour == "night" else tuple(range(len(LANTERNS)))


def hung(room, hour):
    """Under the ties: the lanterns, a ship under sail, a rug, herbs and a row of pans."""
    s = Shape("cords", 1)
    for i, (at, size, colour) in enumerate(LANTERNS):
        at = Vector(at)
        lit = i in burning(hour)
        room.put(paper_lantern(size, colour, round(at.x * 10), lit), place(*at), shadow=not lit)
        tube(s, [at + Z * size * 1.1, (at.x, at.y, 3.3)], 0.004, 5, M.rope, 2, tint=0.0)
    room.put(s, ink=False)
    ship(room, place(-1.55, 9.2, 2.30, turn=-24, roll=-4, size=0.92))
    for i, (x, y) in enumerate(((-3.72, 11.6), (-2.30, 11.6), (2.24, 11.6))):
        room.put(things.bundle(("herb", "herb-flower", "herb-dry")[i], 0.40, i, 0.10), place(x, y, 3.08))


def ship(room, matrix):
    """A model of a trading ship, three masts under full sail, hung on two cords: what the house is proud of."""
    s = Shape("ship", 1)
    n, rows = 26, 7
    grid = []
    for j in range(rows):
        v = j / (rows - 1)
        row = []
        for i in range(n + 1):
            u = 2 * i / n - 1
            half = 0.115 * (1 - abs(u) ** 2.6) ** 0.75 * (0.25 + 0.75 * v ** 0.55)
            sheer = 0.075 * u * u + (0.05 if u < -0.72 else 0.0)
            row.append((u * 0.46 * (0.86 + 0.14 * v), half, -0.13 + 0.15 * v + sheer * v))
        grid.append(row)
    for side in (-1, 1):
        ids = [s.add([(x, side * y, z) for x, y, z in row]) for row in grid]
        for j, (a, b) in enumerate(zip(ids, ids[1:])):
            s.part(0.0, smooth=True)
            for i in range(n):
                f = [a[i], a[i + 1], b[i + 1], b[i]]
                s.face(f if side < 0 else f[::-1], (M.wood, M.wood, M["leather-dark"], M.wood, M.trim, M.cloth)[j])
    s.part(0.0, smooth=False)
    deck = grid[-2]
    s.face(s.add([(x, -y, z) for x, y, z in deck] + [(x, y, z) for x, y, z in deck[::-1]]), M["floor-plank"])
    cream, stripe = add("sail", "#fbf0d8", "#bfaab0"), M.cloth
    for x, high, wide in ((0.22, 0.44, 0.20), (-0.02, 0.54, 0.24), (-0.26, 0.40, 0.18)):
        tube(s, [(x, 0, -0.02), (x, 0, high + 0.04)], 0.007, 7, M.wood, 2, tint=0.0)
        for k, (low, top, w) in enumerate(((0.07, 0.52, 1.0), (0.55, 0.92, 0.74))):
            z0, z1 = low * high, top * high
            tube(s, [(x + 0.012, -wide * w * 0.62, z1), (x + 0.012, wide * w * 0.62, z1)], 0.005, 6, M.wood, 2, tint=0.0)
            s.part(0.0, smooth=True)
            grid_ = [s.add([(x + 0.014 + 0.060 * math.sin(math.pi * v) * (1 - (2 * q - 1) ** 2 * 0.5), wide * w * (q - 0.5) * (1.0 + 0.14 * (1 - v)),
                z0 + (z1 - z0) * v) for q in (0, 0.25, 0.5, 0.75, 1)]) for v in (0, 0.25, 0.5, 0.75, 1)]
            for a, b in zip(grid_, grid_[1:]):
                for i in range(4):
                    s.face([a[i], a[i + 1], b[i + 1], b[i]], stripe if k == 0 and i in (1, 2) and x == -0.02 else cream)
        s.part(0.0, line=False)
        flag = [(x, 0, high + 0.04), (x - 0.07, 0.01, high + 0.025), (x, 0, high + 0.008)]
        s.face(s.add(flag), M.cloth)
        s.face(s.add(flag[::-1]), M.cloth)
    tube(s, [(0.42, 0, 0.09), (0.62, 0, 0.17)], 0.007, 7, M.wood, 2, tint=0.0)
    jib = [(0.60, 0, 0.165), (0.24, 0, 0.42), (0.36, 0.02, 0.10)]
    s.part(0.0, line=False)
    s.face(s.add(jib), cream)
    s.face(s.add(jib[::-1]), cream)
    room.put(s, matrix)
    s = Shape("ship-cords", 1)
    for x in (-0.36, 0.34):
        p = matrix @ Vector((x, 0, 0.05))
        tube(s, [p, (p.x, p.y, 3.3)], 0.0035, 5, M.rope, 2, tint=0.0)
    room.put(s, ink=False)


def ladder(room):
    a, b = LADDER
    s = Shape("ladder", 1)
    side = Vector((0, 0.21, 0))
    for q in (-1, 1):
        timber(s, a + side * q, b + side * q * 0.86, 0.030, 0.062, up=X, mat=M.wood, bevel=0.007, tint=0.0)
    for k in range(9):
        p = a.lerp(b, 0.09 + 0.098 * k)
        tube(s, [p - side * 0.97, p + side * 0.97], 0.016, 9, M.wood, 2, tint=0.0)
    # The rail it runs on along the shelves, its two hooks.
    tube(s, [(b.x + 0.04, NEAR, b.z + 0.02), (b.x + 0.04, END, b.z + 0.02)], 0.013, 8, M.brass, 2, tint=0.0)
    room.put(s)


def counter(room, hour):
    x0, x1, y0, y1 = COUNTER
    wares.counter(room, x0, x1, y0, y1, HIGH, 6, front=M["shop-paint"], mat=M["dark-oak"])
    top = lambda x, y=y0 + 0.18, turn=0.0, z=HIGH: place(x, y, z, turn=turn)                                                              # noqa: E731
    room.put(wares.scales(0.36), top(-1.30, y0 + 0.36, 8))
    room.put(wares.open_book(0.34, 0.24, 1), top(-0.92, y0 + 0.19, 8))
    dish, flame = things.candle()
    at = NIGHT_CANDLE if hour == "night" else CANDLE
    room.put(dish, place(*at, size=1.1))
    room.put(flame, place(*at, size=1.1), shadow=False)
    s = Shape("coins", 1)
    for i, (dx, dy, n) in enumerate(((0, 0, 7), (0.045, 0.02, 4), (0.02, -0.04, 2), (0.09, -0.02, 3), (-0.05, -0.03, 1), (0.13, 0.03, 1))):
        for k in range(n):
            lathe(s, [(0.0, 0.006 * k), (0.017, 0.006 * k), (0.017, 0.006 * k + 0.005), (0.0, 0.006 * k + 0.005)], place(dx + s.r(0.002), dy, 0), 14,
                M.brass, vary=0.1)
    room.put(s, top(-0.58, y0 + 0.10))
    for i, (x, colour) in enumerate(((0.40, ("#d8423e", "#86253a")), (0.58, ("#f0b63c", "#a96c33")))):
        room.put(wares.jar(0.23, 0.076, colour, 0.75, "tin", 14, i), top(x, y0 + 0.40))
    # What is being shown: a well of gravity on its cushion.
    s = Shape("cushion", 1)
    s.part(0.0, smooth=True)
    ellipsoid(s, (0, 0, 0.034), X * 0.185, Y * 0.13, Z * 0.040, add("velvet", "#6a3f86", "#3d2456"), 30, 12)
    for q in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
        ellipsoid(s, (0.165 * q[0], 0.090 * q[1], 0.030), X * 0.018, Y * 0.018, Z * 0.018, M.brass, 10, 6)
    room.put(s, top(0.02, y0 + 0.20))
    goods.put(room, goods.good("supplies", "gravity-well", 1.0), 0.02, y0 + 0.19, HIGH + 0.062, 0.36, 0, 16, "wide")


def globe(room, at, size=1.0):
    """A globe on its turned stand, seas and lands and a ring of brass."""
    s = Shape("globe", 2)
    m = place(*at, size=size)
    lathe(s, [(0.0, 0.0), (0.17, 0.0), (0.175, 0.03), (0.06, 0.06), (0.035, 0.12), (0.055, 0.24), (0.035, 0.34), (0.03, 0.44), (0.05, 0.47),
        (0.0, 0.48)], m, 24,
        M.wood, tint=0.0)
    c, r = Vector((0, 0, 0.74)), 0.235
    sea, land = add("globe-sea", "#5f9fb8", "#335d82", gloss=0.5), add("globe-land", "#d9b56a", "#92693f")
    s.part(0.0, smooth=True)
    ellipsoid(s, m @ c, X * r * size, Y * r * size, Z * r * size, sea, 36, 20)
    for k, (turn, up, wide, high) in enumerate(((-28, 24, 34, 20), (22, 30, 22, 16), (12, -18, 26, 24), (-52, -8, 16, 26), (54, 4, 18, 20),
            (-14, 58, 24, 10))):
        s.part(0.0, smooth=True, line=False)
        ring = []
        for q in range(22):
            a = 2 * math.pi * q / 22
            w = 1 + 0.22 * math.sin(3 * a + k) + 0.12 * math.sin(5 * a + 2 * k)
            u, v = math.radians(turn + wide * w * math.cos(a) * 0.5), math.radians(up + high * w * math.sin(a) * 0.5)
            ring.append(m @ (c + Vector((math.sin(u) * math.cos(v), -math.cos(u) * math.cos(v), math.sin(v))) * (r + 0.003)))
        u, v = math.radians(turn), math.radians(up)
        middle = s.add([m @ (c + Vector((math.sin(u) * math.cos(v), -math.cos(u) * math.cos(v), math.sin(v))) * (r + 0.006))])[0]
        ids = s.add(ring)
        for q in range(22):
            s.face([middle, ids[q], ids[(q + 1) % 22]], land)
    tilt = Matrix.Translation(c) @ Matrix.Rotation(math.radians(22), 4, "Y")
    ring = [m @ (tilt @ Vector(((r + 0.030) * math.cos(a), 0, (r + 0.030) * math.sin(a)))) for a in (2 * math.pi * k / 40 for k in range(41))]
    s.part(0.0, smooth=True)
    sweep(s, ring, Y, lambda i: [(0.008 * size, -0.012 * size), (0.008 * size, 0.012 * size), (-0.008 * size, 0.012 * size),
        (-0.008 * size, -0.012 * size)],
        mat=M.brass)
    room.put(s)


GLASS_AT = Vector((-1.4512, 6.90, 0.0))


def spyglass_stands(hour):
    """How the spyglass is set: (its turn, how much higher than at dusk, how far from upright): by day drawn up for the captain's eye."""
    return {"day": (-10, 0.470, 81), "dusk": (24, 0.0, 66), "night": (125, 0.0, 66)}[hour]


def eyepiece(hour):
    """Where one looks into the spyglass, and the way one looks."""
    turn, up, lean = spyglass_stands(hour)
    m = place(*GLASS_AT, turn=turn) @ place(0, 0, 1.23 + up) @ Matrix.Rotation(math.radians(lean), 4, "Y")
    return m @ Vector((0, 0, -0.40)), m.to_3x3() @ Z


def spyglass(room, at, turn=0.0, up=0.0, lean=66):
    """A long spyglass of brass on three legs, drawn `up` so much, `lean` degrees from upright."""
    s = Shape("spyglass", 1)
    m = place(*at, turn=turn)
    for k in range(3):
        a = 2 * math.pi * k / 3 + 0.4
        tube(s, [m @ Vector((0.30 * math.cos(a), 0.30 * math.sin(a), 0)), m @ Vector((0.02 * math.cos(a), 0.02 * math.sin(a), 1.12 + up))], 0.017, 9,
            M.wood, 2, tint=0.0)
    lathe(s, [(0.0, 1.08 + up), (0.045, 1.09 + up), (0.045, 1.14 + up), (0.02, 1.17 + up), (0.0, 1.18 + up)], m, 16, M.brass, tint=0.0)
    lie = m @ place(0, 0, 1.23 + up, tip=0) @ Matrix.Rotation(math.radians(lean), 4, "Y")
    for z0, z1, r, mat in ((-0.40, -0.10, 0.030, M.brass), (-0.12, 0.20, 0.040, M["leather"]), (0.18, 0.50, 0.050, M.brass)):
        lathe(s, [(0.0, z0), (r, z0), (r * 1.12, z0 + 0.012), (r, z0 + 0.024), (r, z1 - 0.024), (r * 1.12, z1 - 0.012), (r, z1), (0.0, z1)], lie, 22,
            mat, tint=0.0)
    lathe(s, [(0.0, 0.502), (0.042, 0.501)], lie, 20, add("lens", "#bfe2ea", "#6f9cc0", gloss=0.8), tint=0.0)
    room.put(s)


def spice(room, at, wide, high, colour, seed):
    """An open sack with a cone of ground spice on it and a small scoop."""
    room.put(wares.sack(high, wide, colour, 0.0, seed), place(*at))
    s = Shape("cone", seed)
    lit, shade = colour
    mat = add(f"spice-{lit}", lit, shade)
    lathe(s, [(wide * 0.84, high - 0.035), (wide * 0.55, high + wide * 0.30), (wide * 0.20, high + wide * 0.66), (0.0, high + wide * 0.76)],
        place(*at), 34, mat,
        tint=0.0)
    room.put(s)


CRATES = [(0.42, 0.0, 0), (1.18, 0.0, 0), (0.42, 0.52, 1), (1.18, 0.52, 1)]      # those the porter brings: along the pile, high, which row


def crates(room, hour):
    """The pile at the counter's end: by day the porter has set three of them down, by night all four lie there. Returns where it begins, how
    far from the eye and how high it is."""
    x, y = 0.84, 6.98
    for i, (dx, z, _) in enumerate(CRATES):
        if hour == "day" and i == 2:
            continue
        room.put(wares.crate_box(0.735, 0.54, 0.515, 11 + i, None), place(x + dx - 0.04, y, z, turn=(1, -2, -1, 1.5)[i]))
    return x, y, 1.040


def floor_things(room, hour):
    at = spot(150, 604, 5.6)
    globe(room, (at.x, at.y, 0), 1.12)
    spyglass(room, (at.x + 0.62, at.y + 1.30, 0), *spyglass_stands(hour))
    # The spices: four sacks with their cones, front right.
    for i, (x, y, d, wide, high, colour) in enumerate(((1096, 610, 5.30, 0.25, 0.46, ("#d8572e", "#8c3232")),
        (1226, 640, 4.95, 0.25, 0.46, ("#efb630", "#a86c2e")),
            (1020, 712, 4.42, 0.23, 0.38, ("#8f9e3c", "#54623c")), (1176, 770, 4.05, 0.24, 0.38, ("#a5482f", "#643033")))):
        at = spot(x, y, d)
        spice(room, (at.x, at.y, 0), wide, high, colour, i + 1)
    # A long carpet that leads in from the front to the counter.
    at = spot(640, 700, 4.7)
    room.put(wares.rug(2.3, 1.15), place(at.x, at.y, 0.0, turn=3))
    # Rolled carpets leaning in a corner of the counter, a chest, the barrel with walking sticks and umbrellas' cousins.
    at = spot(64, 850, 3.6)
    room.put(things.barrel(0.62, 0.25, False, 5), place(at.x, at.y, 0, turn=40))
    for i in range(5):
        a = 2.399 * i
        room.put(clothes.upright(0.050, 0.80 + 0.07 * (i % 3), 1.5 + 2.3 * i, 0.08, i), place(at.x + 0.12 * math.cos(a), at.y + 0.12 * math.sin(a),
            0.14,
            tip=-7 * math.sin(a), roll=7 * math.cos(a)))
    at = spot(400, 846, 3.6)
    room.put(wares.trunk(0.62, 0.38, 0.36), place(at.x, at.y, 0, turn=11))
    at = spot(842, 838, 3.62)
    base = place(at.x, at.y, 0, turn=-9)
    room.put(things.crate(0.50, 0.34, 0.20, 4), base)
    s = Shape("oranges", 4)
    orange = add("orange", "#f39a35", "#b05a30")
    for i in range(15):
        x, y = -0.17 + 0.085 * (i % 5) + 0.02 * (i // 5 % 2), -0.09 + 0.085 * (i // 5)
        s.part(vary=0.08, smooth=True)
        ellipsoid(s, (x, y, 0.205 + 0.012 * ((i * 3) % 2)), X * 0.044, Y * 0.044, Z * 0.042, orange, 16, 10)
        s.part(0.0, line=False)
        ellipsoid(s, (x + 0.004, y - 0.010, 0.246 + 0.012 * ((i * 3) % 2)), X * 0.007, Y * 0.007, Z * 0.003, M.herb, 6, 4)
    room.put(s, base)


def outside(room):
    """The castle on its hill over the roofs of the city."""
    t = country.tones()
    country.ground(room, (-40, 17, 30, 130), M.meadow, lambda x, y: -7.4 + 0.02 * max(0, y - 40), 40, 40)
    for x, y, z, turn, wide, tile, seed in ((-10.2, 44, -7.4, 12, 5.4, "tile", 1), (-4.4, 48, -7.0, -6, 5.2, "tile-old", 2), (1.4, 46, -7.3, 9, 5.0,
            "tile", 3), (-14.4, 58, -6.6, -4, 6.0, "tile-old", 4), (-8.4, 62, -6.2, 5, 5.4, "tile", 5), (-1.6, 64, -6.6, -8, 5.6, "tile-old", 6)):
        country.house(room, (x, y, z), turn, wide, 7.0, 2.6, 2, 2.9, seed, tile=tile)
    s = Shape("castle-hill", 2)
    s.part(0.0, smooth=True)
    rows = []
    for j in range(9):
        v = j / 8
        rows.append(s.add([(-24.0 + 78 * (i / 30 - 0.5) * (1.25 - 0.62 * v), 226 - 14 * v + 9 * math.cos(math.pi * (i / 30 - 0.5)) * (v - 1),
            -10 + 13.6 * v + 0.9 * math.sin(5 * v + i * 0.7)) for i in range(31)]))
    for a, b in zip(rows, rows[1:]):
        s.bridge(a, b, M.hill, closed=False)
    room.put(s, ink=False)
    castle(room, Vector((-24.5, 210.0, 3.0)))
    country.wood(room, [(-40 + 4.2 * i, 118 + 4 * math.sin(2.1 * i), -5.5) for i in range(14)], 6.5, 2)
    country.hills(room, (("hill", 260, 9.0, 0.05, 2), ("far-hill", 460, 40, 0.015, 3)), (-0.45, 0.15), (-0.045, 0.062))
    del t


def castle(room, at):
    """Walls, five towers with blue caps, a keep with its flag."""
    s = Shape("castle", 1)
    wall_, cap = add("castle-wall", "#f2e6cf", "#a99bb4", figure=0.5), add("castle-cap", "#5b7fb4", "#3c5286", figure=0.5)
    dark = add("castle-window", "#7a6f8c", "#4d4768", figure=0.5)
    for x, y, r, high, top in ((-8.0, 0.0, 1.35, 7.5, 3.4), (-3.6, 2.0, 1.25, 11.5, 4.0), (0.6, 1.0, 1.9, 15.5, 5.0), (4.6, 2.5, 1.2, 10.5, 3.8),
            (8.4, 0.0, 1.35, 7.0, 3.2)):
        m = Matrix.Translation(at + Vector((x, y, 0)))
        lathe(s, [(r, -2.0), (r, high - 0.9), (r * 1.22, high - 0.5), (r * 1.22, high + 0.3)], m, 20, wall_, tint=0.0)
        lathe(s, [(r * 1.36, high + 0.2), (r * 0.62, high + top * 0.55), (0.0, high + top)], m, 20, cap, tint=0.0)
        tube(s, [m @ Vector((0, 0, high + top - 0.2)), m @ Vector((0, 0, high + top + 1.1))], 0.07, 5, dark, 2, tint=0.0)
        s.part(0.0, line=False)
        s.face(s.add([m @ Vector(p) for p in ((0.05, 0, high + top + 1.1), (1.25, 0, high + top + 0.8), (0.05, 0, high + top + 0.45))]),
            M["roof-far"])
        for k, z in enumerate((high * 0.45, high * 0.75)):
            s.part(0.0, line=False)
            c = m @ Vector((0.3 * (-1) ** k, -r * 1.03, z))
            s.face(s.add([c + Vector(p) for p in ((-0.22, 0, -0.55), (0.22, 0, -0.55), (0.22, 0, 0.35), (0, 0, 0.62), (-0.22, 0, 0.35))]), dark)
            country.panes.append((c.x, c.y, c.z, 0.4, 0.8))
    for x0, x1, high in ((-8.0, -3.6, 4.6), (-3.6, 4.6, 6.4), (4.6, 8.4, 4.4)):
        block(s, at + Vector(((x0 + x1) / 2, 1.2, high / 2 - 1)), (x1 - x0, 0.9, high + 2), mat=wall_, bevel=0.03, tint=0.0)
        n = round((x1 - x0) / 0.95)
        for i in range(n):
            block(s, at + Vector((x0 + (x1 - x0) * (i + 0.5) / n, 0.95, high + 0.25)), (0.52, 0.5, 0.55), mat=wall_, bevel=0.02, tint=0.0)
    room.put(s, ink=False)


def way(side, steep):
    """The way a light runs into the room: `side` degrees from straight at the eye toward the left, `steep` degrees down."""
    a, b = math.radians(side), math.radians(steep)
    return Vector((-math.sin(a) * math.cos(b), -math.cos(a) * math.cos(b), -math.sin(b)))


SUNS = {"day": way(-22, 21), "dusk": way(-19, 10), "night": way(-14, 25)}


def lights(hour):
    x0, z0, x1, spring, r = WINDOW
    c = (x0 + x1) / 2
    stage.lamp("sky", "AREA", (c, WALL + 0.02, (z0 + spring + r * 0.7) / 2), 520, (c + 0.8, 7.0, 0.8), shape="RECTANGLE", size=x1 - x0 - 0.1,
        size_y=2.1)
    stage.sun("day", SUNS["day"], 3.2, 0.6)
    stage.sun("dusk", SUNS["dusk"], 3.2, 0.8)
    stage.sun("moon", SUNS["night"], 3.2, 0.6)
    for at, size, _ in (LANTERNS[i] for i in burning(hour)):
        stage.lamp("lamp", "POINT", at, 900 * size * size * (0.6 if hour == "night" else 1.0), shadow_soft_size=size * 0.8)
    if hour == "night":
        stage.lamp("lamp", "POINT", NIGHT_CANDLE + Vector((0, -0.03, 0.26)), 60, shadow_soft_size=0.03)
        for at, power in (((-0.80, 6.70, 1.35), 14), ((0.95, 6.10, 1.75), 7)):                # what the page throws back; a little for the sleeper
            stage.lamp("lamp", "POINT", at, power, shadow_soft_size=0.30)
    else:
        stage.lamp("lamp", "POINT", CANDLE + Vector((0, -0.03, 0.26)), 14, shadow_soft_size=0.03)
        stage.lamp("lamp", "POINT", (-0.2, 5.0, 2.75), 64, shadow_soft_size=0.25)              # one more lantern, over the picture's edge
        for at, power in (((0.22, 5.90, 1.36), 10), ((-1.55, 5.30, 1.80), 9), ((-0.30, 6.55, 1.75), 9)):              # light on their faces
            stage.lamp("lamp", "POINT", at, power, shadow_soft_size=0.30)
    stage.lamp("fill", "AREA", (-0.6, 0.4, 2.6), 460, (-0.6, 11.0, 1.4), shape="RECTANGLE", size=5.0, size_y=2.2)


def build(region="oak", people=True, hour="dusk"):
    room = Room(region)
    lit, shade = BOARD[region]
    add("warm-board", lit, shade, kind="wood", mark=mixed(lit, shade, 0.16), mark_shade=mixed(shade, "#241a30", 0.12), strength=0.6)
    import tones as t
    lit, shade = t.REGIONS[region]["paint"][:2]
    add("shop-paint", mixed(lit, "#2f5a78", 0.45), mixed(shade, "#1f3558", 0.45), kind="wood", mark=mixed(lit, "#274d69", 0.55),
        mark_shade=mixed(shade, "#1a2d4c",
        0.55), strength=0.6)
    lit, shade, mark, mark_shade = PLANK[region]
    add("floor-plank", lit, shade, kind="wood", mark=mark, mark_shade=mark_shade, strength=0.8)
    add("dark-oak", "#7a4e3a", "#45292c", kind="wood", mark="#693f30", mark_shade="#392226", strength=0.7)
    del country.panes[:]
    shell(room)
    window(room)
    shelves(room)
    hung(room, hour)
    ladder(room)
    counter(room, hour)
    floor_things(room, hour)
    outside(room)
    if people:
        import emporium_people
        emporium_people.build(room, hour)
    lights(hour)
    return room


def facts(hour="dusk"):
    """What the painter must know of the room's shape (README.md)."""
    x0, z0, x1, spring, r = WINDOW
    hanging = [LANTERNS[i] for i in burning(hour)]
    lamps_ = [[*at, 6.0 * size] for at, size, _ in hanging] + [[CANDLE.x, CANDLE.y, CANDLE.z + 0.23, 0.5], [-0.2, 5.0, 2.75, 1.0]]
    if hour == "night":
        lamps_ = [[*at, 3.0 * size] for at, size, _ in hanging] + [[NIGHT_CANDLE.x, NIGHT_CANDLE.y, NIGHT_CANDLE.z + 0.23, 1.0]]
    candle = NIGHT_CANDLE if hour == "night" else CANDLE
    return {"wall": WALL + 0.10, "sides": [LEFT, RIGHT],
        "openings": [{"rect": [x0 + 0.05, z0, x1 - 0.05, spring + r * 0.72], "sky": 1.6, "air": 1.0,
            "bars": {"x": [1 / 3, 2 / 3], "z": [0.62], "wide": 0.07}}],
        "suns": {k: list(v) for k, v in SUNS.items()},
        "lights": {"lamp": {"at": lamps_, "size": 0.62, "power": 1.5}},
        "halos": [[*at, 5.0 * size, 0.9, PAPER[colour][0]] for at, size, colour in hanging] + [[candle.x, candle.y, candle.z + 0.23, 0.6, 0.7,
            "#ffb85c"]],
        "dust": [420, 60, 1200, 720],
        "hours": {"dusk": {"out": {"from": [-0.62, -0.42, 0.50]}}, "night": {"out": {"shade": ["#5568b8", 0.46], "light": ["#8fa9ea", 0.62]},
            "air": ["#a9c0ff", 0.22]}},
        "moon": [520, 62, 12.0], "stars": [440, 0, 684, 160],
        "clouds": [[470, 116, 60, 1], [640, 74, 46, 2], [560, 150, 40, 3]], "panes": [list(p) for p in country.panes]}
