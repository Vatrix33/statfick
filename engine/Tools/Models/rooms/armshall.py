# The castle city's Blacksmith (GM6 step C2; the old room `armsHall`, Docs/Game/Survey/towns-trade.md, 8.2): "Arms and armour" as a great house of
# the craft sells them. Kept from the old picture: a hall of stone with pointed arches, the forge behind the largest of them with the smith and
# the sparks, arms in recesses, two suits of armour, two banners, two chandeliers, pillars, flagstones, the long counter with the one who looks
# along a blade. The arms are the game's own (arms.py): what hangs here is what the shop sells and a hero wears.
#
# Not the town's smithy painted over: the fire is a room away and glows through the arch like a stage; the day comes high from the right
# through three lancets of coloured glass and lays their colours on the floor; pillars stand before it all to left and right.
import math

from mathutils import Matrix, Vector

import arms
import country
import masonry
import stage
import things
import wares
from kit import Shape, X, Y, Z, block, bricks, chain, ellipsoid, lathe, place, rounded, sweep, timber, tube
from room import Room
from stage import spot
from tones import M, OTHER, add, mixed

WALL, LEFT, RIGHT = 12.0, -5.6, 5.0
TOPMOST = 4.4                                                     # higher than the picture sees
ARCH = (-3.40, 0.0, -1.16, 1.50, 1.46)                            # the way to the forge
NICHE = (-0.12, 0.26, 1.40, 1.98, 0.96)                           # the recess with the finest suit
LANCETS = [(1.78, 1.22, 2.38, 2.16, 0.56), (2.72, 1.22, 3.40, 2.46, 0.66), (3.74, 1.22, 4.34, 2.16, 0.56)]
THICK, NICHED = 0.50, 0.62
FAR = 17.0                                                        # the forge's back wall
FIRE = Vector((-3.62, 15.75, 1.06))
ANVIL = Vector((-2.86, 13.95, 0.0))
WORK = ANVIL + Vector((0.02, -0.02, 0.875))
COUNTER = (0.42, 3.05, 6.86, 7.50)
HIGH = 0.98
CANDLE = Vector((2.72, 7.10, HIGH))
NIGHT_CANDLE = Vector((0.98, 7.06, HIGH))                         # by night before the helm the keeper polishes
TUB = Vector((-2.22, 13.05, 0.0))                                 # where the quench stands when it is used
REGION = "oak"
LIGHTS = (Vector((-0.92, 8.7, 2.50)), Vector((1.42, 8.7, 2.50)))

STONE = {"oak": ("#ccbda4", "#877a84", "#bcab91", "#7a6d78"), "sandstone": ("#efd3a0", "#ad8468", "#e0c08a", "#9d755c"),
    "granite": ("#b9c2cf", "#6b7189", "#a8b1bf", "#5f647c"), "basalt": ("#8d8491", "#544b60", "#7d7482", "#494155")}
FLOOR = {"oak": (("#c3b5a2", "#7b6c70"), ("#a3958c", "#655963")), "sandstone": (("#ecd0a0", "#a67f66"), ("#d3a878", "#8c6654")),
    "granite": (("#a8b0bd", "#626880"), ("#868fa1", "#4e546c")), "basalt": (("#918893", "#564d60"), ("#6e5058", "#473242"))}


def back(x, z, out):
    return Vector((x, WALL - out, z))


def shell(room):
    ash = M.ashlar
    lines = [LEFT - 0.05, (ARCH[2] + NICHE[0]) / 2, (NICHE[2] + LANCETS[0][0]) / 2, (LANCETS[0][2] + LANCETS[1][0]) / 2,
        (LANCETS[1][2] + LANCETS[2][0]) / 2,
        RIGHT + 0.05]
    holes = [ARCH, NICHE] + LANCETS
    for i, (hole, a, b) in enumerate(zip(holes, lines, lines[1:])):
        masonry.wall(room, f"wall-{i}", back, (a, -0.1, b, TOPMOST), hole, M["hall-joint"], THICK if hole is not NICHE else NICHED)
    masonry.ashlar(room, "ashlar", back, (LEFT, 0.0, RIGHT, 3.90), holes, ash, 0.92, 0.39, 0.010, 4, vary=0.16)
    masonry.surround(room, "arch-stones", back, ARCH, ash, 0.24, 0.085, 3, 17)
    inner = (ARCH[0] + 0.0, 0.0, ARCH[2], ARCH[3], ARCH[4])
    s = Shape("arch-roll", 1)                                              # a round moulding in the arch's corner
    line = [(inner[0] + 0.035, 0.0), (inner[0] + 0.035, inner[3])] + masonry.head(inner, -0.035, 30)[1:-1] + [(inner[2] - 0.035, inner[3]),
        (inner[2] - 0.035, 0.0)]
    s.part(0.04, smooth=True)
    sweep(s, [back(x, z, -0.02) for x, z in line], Y, lambda i: [(0.045 * math.cos(2 * math.pi * k / 12),
        0.045 * math.sin(2 * math.pi * k / 12)) for k in
        range(12)], mat=ash)
    room.put(s)
    masonry.surround(room, "niche-stones", back, NICHE, ash, 0.17, 0.055, 5, 13)
    for i, hole in enumerate(LANCETS):
        masonry.surround(room, f"lancet-stones-{i}", back, hole, ash, 0.13, 0.045, 7 + i, 11, sill=0.20)
    # A string course along the wall under the windows, a plinth at its foot.
    s = Shape("courses", 1)
    for z, h, d in ((0.88, 0.075, 0.07), (0.16, 0.32, 0.05)):
        for a, b in ((LEFT, ARCH[0] - 0.30), (ARCH[2] + 0.30, NICHE[0] - 0.24), (NICHE[2] + 0.24, RIGHT)):
            n = max(1, round((b - a) / 0.9))
            for k in range(n):
                u, v = a + (b - a) * k / n, a + (b - a) * (k + 1) / n
                block(s, ((u + v) / 2, WALL - d / 2 + 0.01, z), (v - u - 0.008, d + 0.02, h), mat=ash, bevel=0.012, jitter=0.002)
    room.put(s)
    side = lambda x, sign: (lambda y, z, out: Vector((x + sign * out, y, z)))                                                          # noqa: E731
    for name, x, sign in (("left", LEFT, 1), ("right", RIGHT, -1)):
        room.backing(f"wall-{name}", side(x, sign), (-1.0, 0, WALL, TOPMOST), [], M["hall-joint"])
        masonry.ashlar(room, f"ashlar-{name}", side(x, sign), (6.4, 0.0, WALL, 3.90), [], ash, 0.92, 0.39, 0.010, 6, vary=0.16)
    room.dark(LEFT - 0.05, RIGHT + 0.05, -1.0, WALL + 0.6, TOPMOST, ("near", "left", "right"))
    masonry.pillar(room, -3.16, 8.15, 0.235, 2.72, ash, "pillar-left", [(-3.16, 11.9, 4.3), (-0.4, 9.2, 4.6), (-5.5, 9.4, 4.3)])
    masonry.pillar(room, 3.40, 8.55, 0.235, 2.72, ash, "pillar-right", [(3.40, 11.9, 4.3), (0.9, 9.4, 4.6), (4.95, 9.6, 4.3)])
    # The floor: large flags by turns pale and dark, laid square, with a dark band before the counter and to the arch.
    s = Shape("floor-bed")
    s.part(0.0)
    s.face(s.add([(LEFT, -1.0, -0.014), (RIGHT, -1.0, -0.014), (RIGHT, FAR, -0.014), (LEFT, FAR, -0.014)]), M.mortar)
    room.put(s)
    s = Shape("floor-flags", 5)
    size = 0.62
    for i in range(-10, 9):
        for j in range(3, 21):
            x, y = size * i, size * j
            if y > WALL + 0.5:
                continue
            q = 0.005
            mat = M["flag-pale"] if (i + j) % 2 else M["flag-dark"]
            z = 0.0015 + s.r(0.002)
            s.part(s.r(0.09), smooth=False)
            low = s.add([(x + q, y + q, -0.014), (x + size - q, y + q, -0.014), (x + size - q, y + size - q, -0.014), (x + q, y + size - q, -0.014)])
            q += 0.010
            top = s.add([(x + q, y + q, z), (x + size - q, y + q, z), (x + size - q, y + size - q, z + s.r(0.001)), (x + q, y + size - q, z)])
            s.bridge(low, top, mat)
            s.face(top, mat)
    room.put(s)


def windows(room):
    rose, gold, blue, green = (masonry.glass(n, a, b) for n, a, b in (("glass-rose", "#f0685c", "#b03a52"), ("glass-gold", "#ffcf4e", "#d9963a"),
        ("glass-blue", "#5b9df0", "#3a63bc"), ("glass-green", "#6cc884", "#3a8c66")))
    field = [masonry.glass("glass-pale", "#f4f8dc", "#c9dcc0"), masonry.glass("glass-straw", "#fbeeb6", "#dcc68e"),
        masonry.glass("glass-mist", "#dcf0ee", "#a9cad6")]
    dark = masonry.glass("glass-night", "#2f4f9c", "#22377a")
    swords = [([(x * 2.1, z * 2.1 + 0.28) for x, z in part], m) for part, m in zip(masonry.sword_badge(0, 0, 1.0), (field[2], gold, gold))]
    anvil = [([(-0.62, 0.30), (0.40, 0.30), (0.40, 0.06), (0.16, 0.0), (0.12, -0.26), (0.34, -0.42), (-0.34, -0.42), (-0.12, -0.26), (-0.14, 0.0),
        (-0.38, 0.06)], gold)]
    shield = [([(-0.42, 0.44), (0.42, 0.44), (0.42, 0.0), (0.24, -0.34), (0.0, -0.56), (-0.24, -0.34), (-0.42, 0.0)], rose),
        ([(-0.09, 0.44), (0.09, 0.44),
        (0.09, -0.46), (0.0, -0.56), (-0.09, -0.46)], gold)]
    for i, (hole, badge) in enumerate(zip(LANCETS, (shield, swords, anvil))):
        masonry.stained(room, f"glass-{i}", hole, WALL + 0.26, [(rose, blue, gold, blue), (blue, rose, gold, rose), (rose, blue, gold, blue)][i],
            field,
            (dark, badge), 0.120, 0.075)
    del green


def forge(room, hour):
    """The room behind the arch: a hearth of brick under a wide hood, the fire, the bellows' pipe, tools on the wall, the quench."""
    lime = M["forge-lime"]
    room.backing("forge-back", lambda x, z, out: Vector((x, FAR - out, z)), (-6.2, 0, -0.4, TOPMOST), [], lime)
    for x in (-6.2, -0.4):
        room.backing("forge-side", lambda y, z, out, x=x: Vector((x, y, z)), (WALL + THICK, 0, FAR, TOPMOST), [], lime)
    s = Shape("forge-lid")
    s.part(0.0)
    s.face(s.add([(-6.2, WALL + 0.4, TOPMOST), (-0.4, WALL + 0.4, TOPMOST), (-0.4, FAR, TOPMOST), (-6.2, FAR, TOPMOST)]), M.beam)
    room.put(s)
    masonry.ashlar(room, "forge-wall", lambda x, z, out: Vector((x, FAR - out, z)), (-5.0, 0.0, -0.6, 3.1), [], M["forge-stone"], 0.52, 0.26, 0.02, 9)
    cx, half, front, top = FIRE.x, 0.98, 15.15, 0.86
    face = lambda x, z, out: Vector((x, front - out, z))                                                                               # noqa: E731
    s = Shape("hearth", 1)
    block(s, (cx, (front + FAR) / 2, top / 2), (2 * half - 0.04, FAR - front, top), mat=M.mortar, bevel=0.01, tint=0.0)
    block(s, (cx, (front + FAR) / 2 - 0.03, top + 0.02), (2 * half + 0.12, FAR - front + 0.06, 0.09), mat=M.ashlar, bevel=0.016, tint=0.0)
    room.put(s)
    s = Shape("hearth-bricks", 2)
    bricks(s, (cx - half, 0.0, cx + half, top - 0.03), face, 0.24, 0.078, mat=M.brick, depth=0.022)
    bricks(s, (front, 0.0, FAR, top - 0.03), lambda y, z, out: Vector((cx + half - 0.02 + out, y, z)), 0.24, 0.078, mat=M.brick, depth=0.022)
    room.put(s)
    # The hood on two corbels, its band of iron.
    s = Shape("hood", 1)
    low = [(cx - half, front + 0.02), (cx + half, front + 0.02), (cx + half, FAR), (cx - half, FAR)]
    high = [(cx - 0.34, FAR - 0.62), (cx + 0.34, FAR - 0.62), (cx + 0.34, FAR), (cx - 0.34, FAR)]
    s.part(0.0, smooth=False)
    a = s.add([(x, y, 1.72) for x, y in low])
    b = s.add([(x, y, 3.4) for x, y in high])
    s.bridge(a, b, M["forge-stone"])
    block(s, (cx, front + 0.05, 1.70), (2 * half + 0.10, 0.16, 0.13), mat=M.ashlar, bevel=0.014, tint=0.03)
    for side in (-1, 1):
        block(s, (cx + side * (half - 0.02), (front + FAR) / 2 + 0.05, 1.70), (0.14, FAR - front, 0.13), mat=M.ashlar, bevel=0.014, tint=0.0)
        block(s, (cx + side * (half - 0.09), front + 0.12, 1.30), (0.18, 0.24, 0.80), mat=M.ashlar, bevel=0.014, tint=-0.03)
    room.put(s)
    # The coals and the flames.
    s, hot = Shape("coals", 3), Shape("embers", 4)
    for i in range(90):
        a, r = 2.399 * i, math.sqrt((i + 0.5) / 90)
        c = Vector((cx + 0.62 * r * math.cos(a), 15.80 + 0.36 * r * math.sin(a), top + 0.075 + 0.10 * (1 - r * r) + s.r(0.015)))
        q = s if (i * 7) % 5 > 1 else hot
        q.part(vary=0.12)
        size = s.rng.uniform(0.040, 0.066)
        ellipsoid(q, c, X * size, Y * size, Z * size * 0.8, M.coal if q is s else (M.ember if i % 2 else M["flame-mid"]), 8, 5)
    room.put(s)
    room.put(hot, shadow=False)
    for i in range(15):
        a, r = 2.399 * i, math.sqrt((i + 0.5) / 15)
        x, y, h = 0.46 * r * math.cos(a), 0.22 * r * math.sin(a), 0.62 * (1 - 0.55 * r * r)
        for k, (mat, scale) in enumerate((("flame-out", 1.0), ("flame-mid", 0.70), ("flame-in", 0.42))):
            room.put(things.flame(h * scale, 0.22 * scale * (1 - 0.3 * r), 0.05 * math.sin(3 * i), mat, i, 1 if i % 2 else -1),
                place(cx + x, 15.74 + y - 0.02 * k, top + 0.13), shadow=False)
    # Tools on the wall beside the hood, a beam with horseshoes' cousins: blanks of blades.
    s = Shape("tool-rail", 1)
    timber(s, (-2.40, FAR - 0.06, 1.98), (-0.90, FAR - 0.06, 1.98), 0.05, 0.09, mat=M.beam, bevel=0.01, tint=0.0)
    for i in range(7):
        x = -2.28 + 0.215 * i
        tube(s, [(x, FAR - 0.09, 1.98), (x, FAR - 0.16, 2.00)], 0.010, 6, M["iron-dark"], 2, tint=0.0)
        if i % 3 == 2:
            block(s, (x, FAR - 0.13, 1.62), (0.055, 0.018, 0.66), mat=M.steel, bevel=0.006, tint=0.0)
        else:
            tube(s, [(x, FAR - 0.13, 1.96), (x, FAR - 0.13, 1.40)], 0.014, 8, M.wood if i % 3 else M["iron-dark"], 2, tint=0.0)
            block(s, (x, FAR - 0.13, 1.94), (0.17, 0.07, 0.075), mat=M.iron, bevel=0.012, tint=0.0)
    room.put(s)
    room.put(things.anvil(1), place(ANVIL.x, ANVIL.y, 0, turn=6))
    room.put(things.barrel(0.72, 0.30, True, 4), place(*TUB) if hour == "night" else place(-1.72, 15.2, 0))
    room.put(things.bucket(2), place(-3.80, 14.15, 0, size=1.0))
    s = Shape("step", 1)                                                    # the sill of the arch
    block(s, ((ARCH[0] + ARCH[2]) / 2, WALL + 0.22, 0.02), (ARCH[2] - ARCH[0], 0.60, 0.05), mat=M.ashlar, bevel=0.012, tint=0.05)
    room.put(s)


def hung_arms(room):
    """The recess with the finest pieces on the region's cloth, and the walls to its sides."""
    s = Shape("niche-cloth", 1)
    x0, z0, x1, spring, rise = NICHE
    deep = NICHED - 0.012
    s.part(0.0, line=False)
    s.face(s.add([back(x, z, -deep) for x, z in [(x0, z0)] + masonry.head(NICHE, 0.0, 24) + [(x1, z0)]]), M.cloth)
    for k in range(9):                                                    # a woven pattern of small lozenges
        for j in range(16):
            x, z = x0 + (x1 - x0) * (k + 0.5 + 0.5 * (j % 2)) / 9, z0 + 0.12 + 0.165 * j
            span = masonry.width(NICHE, z, -0.05)
            if span and span[0] < x < span[1]:
                s.part(0.0, line=False)
                s.face(s.add([back(x + a, z + b, 0.004 - deep) for a, b in ((0, -0.034), (0.022, 0), (0, 0.034), (-0.022, 0))]), M["cloth-mark"])
    room.put(s)
    cx = (x0 + x1) / 2
    y = WALL + NICHED - 0.10
    put = lambda thing, x, z, roll=0.0, y_=y, **k: room.put(thing.shape(place(x, y_, z, roll=roll, **k)))                                 # noqa: E731
    # Round the suit that stands here: a greatsword to either side, axe and mace beside them, a crown of daggers over its helm.
    for side, kind, tier, maker, roll in ((-1, "greatsword", 3, "elven", 14), (1, "zweihander", 3, "roundtable", -14)):
        put(arms.weapon(kind, tier, maker), cx + side * 0.40, 1.02, roll, y)
    for side, kind, maker in ((-1, "axe", "dwarven"), (1, "mace", "hearthforge")):
        put(arms.weapon(kind, 3, maker), cx + side * 0.62, 1.44, 0, y - 0.04)
    for i, roll in enumerate((-46, -16, 16, 46)):
        a = math.radians(roll)
        put(arms.weapon("dagger", 2 + i % 2, ("elven", "roundtable")[i % 2]), cx + 0.24 * math.sin(a), 2.36 + 0.13 * math.cos(a), roll, y)
    # Left of the arch: long arms upright in a rack against the wall, bows over them.
    s = Shape("long-rack", 1)
    a, b = LEFT + 0.10, ARCH[0] - 0.42
    for z in (0.34, 1.22):
        timber(s, (a, WALL - 0.16, z), (b, WALL - 0.16, z), 0.05, 0.08, mat=M.wood, bevel=0.010, tint=0.0)
    for x in (a + 0.04, b - 0.04):
        timber(s, (x, WALL - 0.12, 0.0), (x, WALL - 0.12, 1.42), 0.07, 0.07, up=Y, mat=M.wood, bevel=0.010, tint=0.0)
    room.put(s)
    for i, (kind, tier, maker) in enumerate((("spear", 2, "elven"), ("greataxe", 2, "dwarven"), ("lance", 1, "roundtable"),
        ("greathammer", 2, "dwarven"),
            ("spear", 3, "roundtable"), ("greataxe", 1, "roundtable"))):
        thing = arms.weapon(kind, tier, maker)
        x = a + 0.20 + (b - a - 0.36) * i / 5
        room.put(thing.shape(place(x, WALL - 0.24, 0.05 - thing.low.z * 1.0, tip=-3, roll=1.5 * ((i * 2) % 3 - 1))))
    # Between the recess and the lancets, and beyond them: bows.
    for x, z, kind, maker, roll in ((1.61, 1.86, "longbow", "elven", 0), (3.57, 1.90, "warbow", "elven", 0)):
        put(arms.weapon(kind, 2, maker), x, z, roll, WALL - 0.07)


def suits(room):
    """Two suits of armour on their plinths: at the arch, and in the recess, where the finest one stands."""
    from people import Pose
    stand = lambda left, right: Pose(hips=(0, 0, 0), trunk=(0, 0, 0), head=(0, 0, 0), **{"hand.L": left, "hand.R": right,                # noqa: E731
        "foot.L": ((0.11, 0.0, 0.100), (0.15, -1, 0), 14), "foot.R": ((-0.11, 0.0, 0.100), (-0.15, -1, 0), -14)})
    rest = ((0.10, -0.300, 0.90), (0.9, 0.2, -0.3), (-0.35, -0.25, -0.90), (-0.88, 0.0, 0.40))
    for x, y, foot, turn, maker, tier in ((-3.93, 11.35, 0.26, 10, "church-of-talos", 2), ((NICHE[0] + NICHE[2]) / 2, WALL + 0.20, NICHE[1] + 0.14, 2,
            "roundtable", 3)):
        s = Shape("plinth", 1)
        if y < WALL:
            block(s, (x, y, 0.05), (0.80, 0.70, 0.10), mat=M.ashlar, bevel=0.012, tint=0.0)
            block(s, (x, y, 0.17), (0.68, 0.58, 0.18), mat=M.ashlar, bevel=0.014, tint=0.04)
        else:
            block(s, (x, y, NICHE[1] + 0.07), (0.72, 0.52, 0.14), mat=M.ashlar, bevel=0.014, tint=0.04)
        room.put(s)
        suit = arms.armour(maker, "full-plate", tier)
        mirror = lambda q: tuple((-v[0], *v[1:]) for v in q)                                                                           # noqa: E731
        pose = stand(rest, mirror(rest))
        matrix = place(x, y, foot, turn=turn)
        p, bones = arms.suit_on_stand(room, matrix, suit, pose, f"suit-{maker}", 1.05)
        grip = matrix @ ((p.held(bones, "L").translation + p.held(bones, "R").translation) / 2)
        sword = arms.weapon("greatsword", 2, "roundtable")
        room.put(sword.shape(Matrix.Translation(Vector((grip.x, grip.y, foot + sword.high.z))) @ place(turn=turn) @ Matrix.Rotation(math.pi, 4, "Y")))


def counter(room, hour):
    x0, x1, y0, y1 = COUNTER
    wares.counter(room, x0, x1, y0, y1, HIGH, 5, front=M["dark-oak"], mat=M.wood)
    top = lambda x, y=y0 + 0.20, turn=0.0, z=HIGH: place(x, y, z, turn=turn)                                                              # noqa: E731
    # A runner of cloth over it, on it a blade to be looked at; the ledger, coins in a dish, a candle.
    s = Shape("counter-cloth", 1)
    a, b = x0 + 0.52, x0 + 1.42
    s.part(0.0, smooth=True)
    rows = [[(a, y1, HIGH + 0.004), (b, y1, HIGH + 0.004)], [(a, y0 - 0.080, HIGH + 0.005), (b, y0 - 0.080, HIGH + 0.005)],
        [(a, y0 - 0.095, HIGH - 0.010), (b, y0 - 0.095, HIGH - 0.010)], [(a, y0 - 0.098, HIGH - 0.30), (b, y0 - 0.098, HIGH - 0.30)],
        [(a, y0 - 0.098, HIGH - 0.345), (b, y0 - 0.098, HIGH - 0.345)]]
    ids = [s.add(r) for r in rows]
    for i, (p, q) in enumerate(zip(ids, ids[1:])):
        s.face([p[0], q[0], q[1], p[1]], M.trim if i == 3 else M.cloth)
    room.put(s)
    blade = arms.weapon("rapier", 3, "elven")
    room.put(blade.shape(place((a + b) / 2 - 0.36, y0 + 0.13, HIGH + 0.035, turn=0) @ Matrix.Rotation(math.radians(90), 4, "Y")
        @ Matrix.Rotation(math.radians(90), 4, "Z")))
    room.put(wares.open_book(0.34, 0.24, 1), top(2.18, y0 + 0.20, -6))
    room.put(wares.scales(0.30), top(0.70, y0 + 0.34, 8))
    dish, flame = things.candle()
    at = NIGHT_CANDLE if hour == "night" else CANDLE
    room.put(dish, place(*at))
    room.put(flame, place(*at), shadow=False)
    s = Shape("coins", 1)
    for i, (dx, dy, n) in enumerate(((0, 0, 6), (0.045, 0.02, 4), (0.02, -0.04, 2), (0.09, -0.02, 3), (-0.05, -0.03, 1), (0.13, 0.03, 1))):
        for k in range(n):
            lathe(s, [(0.0, 0.006 * k), (0.017, 0.006 * k), (0.017, 0.006 * k + 0.005), (0.0, 0.006 * k + 0.005)], place(dx + s.r(0.002), dy, 0), 14,
                M.brass, vary=0.1)
    room.put(s, top(1.92, y0 + 0.10))


def floor_things(room):
    # Swords in a long stand at the front left, shields leaning against it.
    at = spot(236, 700, 5.6)
    here = place(at.x, at.y, 0, turn=16)
    s = Shape("sword-stand", 1)
    for side in (-1, 1):
        timber(s, (side * 0.62, 0, 0), (side * 0.62, 0, 0.92), 0.075, 0.075, up=Y, mat=M.wood, bevel=0.012, tint=0.0)
        timber(s, (side * 0.62, -0.26, 0.035), (side * 0.62, 0.26, 0.035), 0.09, 0.07, mat=M.wood, bevel=0.012, tint=0.0)
        ellipsoid(s, (side * 0.62, 0, 0.95), X * 0.046, Y * 0.046, Z * 0.046, M.trim, 16, 10)
    for z, d in ((0.76, 0.10), (0.16, 0.16)):
        timber(s, (-0.62, 0, z), (0.62, 0, z), d, 0.055, mat=M.wood, bevel=0.010, tint=0.0)
    room.put(s, here)
    for i, (kind, tier, maker) in enumerate((("longsword", 1, "roundtable"), ("rapier", 2, "roundtable"), ("longsword", 2, "elven"),
        ("longsword", 3, "hearthforge"),
            ("rapier", 2, "elven"), ("longsword", 2, "dwarven"))):
        thing = arms.weapon(kind, tier, maker)
        room.put(thing.shape(here @ place(-0.47 + 0.188 * i, -0.01, 0.17 + thing.high.z, tip=2,
            turn=14 * ((i * 5) % 3 - 1)) @ Matrix.Rotation(math.pi, 4, "Y")))
    room.put(arms.shield("kite-shield", 2, "roundtable").shape(here @ place(0.40, -0.31, 0.45, tip=-16, size=1.0) @ arms.SHIELD_UP))
    # A chest with mail and helms, open; a stand of arrows; a rolled banner: front right.
    at = spot(1010, 772, 4.30)
    here = place(at.x, at.y, 0, turn=-12)
    room.put(things.crate(0.62, 0.42, 0.30, 7), here)
    s = Shape("packing", 6)
    for i in range(120):
        x, y, a = s.rng.uniform(-0.27, 0.27), s.rng.uniform(-0.17, 0.17), s.rng.uniform(0, math.pi)
        tube(s, [(x - 0.05 * math.cos(a), y - 0.05 * math.sin(a), 0.24 + s.r(0.01)), (x, y, 0.27 + s.rng.uniform(0, 0.03)),
            (x + 0.05 * math.cos(a), y + 0.05 * math.sin(a), 0.24)], 0.0034, 4, M.straw, 4, vary=0.16)
    room.put(s, here, ink=False)
    room.put(arms.shield("buckler", 2, "dwarven").shape(here @ place(-0.12, -0.02, 0.36, tip=-52, turn=8, size=1.0) @ arms.SHIELD_UP))
    room.put(arms.weapon("mace", 2, "dwarven").shape(here @ place(0.16, 0.02, 0.33, tip=80, turn=62)))
    at = spot(1196, 700, 4.9)
    room.put(things.barrel(0.66, 0.24, False, 3), place(at.x, at.y, 0))
    for i in range(16):
        a, r = 2.399 * i, 0.17 * math.sqrt((i + 0.5) / 16)
        s = Shape("shaft", i)
        high = 1.02 + 0.10 * ((i * 7) % 5) / 5
        tube(s, [(0, 0, 0.1), (0, 0, high)], 0.0095, 7, M.wood, 2, vary=0.1)
        feather = (M.white, M.cloth, M.herb)[i % 3]
        for k in range(3):
            q = 2 * math.pi * k / 3 + i
            d = Vector((math.cos(q), math.sin(q), 0))
            s.part(0.0, line=False)
            pts = [Vector((0, 0, high - 0.03)), d * 0.030 + Z * (high - 0.045), d * 0.032 + Z * (high - 0.15), Vector((0, 0, high - 0.19))]
            s.face(s.add(pts), feather)
            s.face(s.add(pts[::-1]), feather)
        room.put(s, place(at.x + r * math.cos(a), at.y + r * math.sin(a), 0, tip=-26 * r * math.sin(a), roll=26 * r * math.cos(a)))
    # A grindstone in its frame, left of the middle.
    at = spot(492, 812, 3.95)
    here = place(at.x, at.y, 0, turn=-24)
    s = Shape("grindstone", 1)
    stone_ = M["flag-pale"]
    lathe(s, [(0.0, -0.045), (0.225, -0.045), (0.235, -0.036), (0.235, 0.036), (0.225, 0.045), (0.0, 0.045)], place(0, 0, 0.46, roll=90), 48, stone_,
        tint=0.03)
    tube(s, [(-0.24, 0, 0.46), (0.20, 0, 0.46)], 0.016, 10, M["iron-dark"], 2, tint=0.0)
    tube(s, [(0.20, 0, 0.46), (0.22, 0, 0.36)], 0.013, 8, M["iron-dark"], 2, tint=0.0)
    tube(s, [(0.20, 0, 0.36), (0.32, 0, 0.36)], 0.018, 10, M.wood, 2, tint=0.0)
    for side in (-1, 1):
        for y in (-0.24, 0.24):
            timber(s, (side * 0.12, y, 0.0), (side * 0.12, y * 0.62, 0.44), 0.05, 0.05, up=Y, mat=M.wood, bevel=0.008, tint=0.0)
        timber(s, (side * 0.12, -0.30, 0.42), (side * 0.12, 0.30, 0.42), 0.05, 0.06, mat=M.wood, bevel=0.008, tint=0.0)
    for y in (-0.27, 0.27):
        timber(s, (-0.14, y, 0.42), (0.14, y, 0.42), 0.05, 0.05, mat=M.wood, bevel=0.008, tint=0.0)
    room.put(s, here)


def lamps(room, hour):
    global SPOTS
    SPOTS = []
    for i, at in enumerate(LIGHTS):
        SPOTS += masonry.chandelier(room, at.x, at.y, at.z, 0.42, 8, i, lit=hour != "night")        # by night the rings are out
    badge = masonry.sword_badge(-0.10, 0.02, 1.0, 38) + masonry.sword_badge(0.10, 0.02, 1.0, -38)
    anvil = [[(-0.27, 0.10), (0.20, 0.10), (0.20, 0.01), (0.07, -0.03), (0.06, -0.12), (0.16, -0.19), (-0.16, -0.19), (-0.06, -0.12), (-0.06, -0.03),
        (-0.15, 0.01)]]
    masonry.banner(room, (-3.16, 7.86, 2.24), place(turn=6), 0.42, 1.30, badge, 1)
    masonry.banner(room, (3.40, 8.26, 2.24), place(turn=-8), 0.42, 1.30, anvil, 2)


SPOTS = []


def way(side, steep):
    """The way a light runs into the room: `side` degrees from straight at the eye toward the left, `steep` degrees down."""
    a, b = math.radians(side), math.radians(steep)
    return Vector((-math.sin(a) * math.cos(b), -math.cos(a) * math.cos(b), -math.sin(b)))


SUNS = {"day": way(31, 22), "dusk": way(27, 10), "night": way(24, 27)}


def lights(hour):
    for (x0, z0, x1, spring, rise), power in zip(LANCETS, (85, 120, 85)):
        stage.lamp("sky", "AREA", ((x0 + x1) / 2, WALL + 0.05, (z0 + spring + rise * 0.6) / 2), power, ((x0 + x1) / 2 - 1.2, 6.0, 0.7),
            shape="RECTANGLE",
            size=x1 - x0 - 0.05, size_y=spring - z0 + rise * 0.5)
    stage.sun("day", SUNS["day"], 3.2, 0.6)
    stage.sun("dusk", SUNS["dusk"], 3.2, 0.8)
    stage.sun("moon", SUNS["night"], 3.2, 0.6)
    stage.lamp("fire", "POINT", FIRE + Vector((0.05, -0.35, 0.20)), 130, shadow_soft_size=0.12)
    stage.lamp("fire", "AREA", ((ARCH[0] + ARCH[2]) / 2 - 0.3, 13.0, 1.5), 60, (-1.4, 7.0, 0.4), shape="RECTANGLE", size=1.2, size_y=1.4)
    if hour == "night":
        stage.lamp("iron", "POINT", TUB + Vector((0.15, -0.20, 1.05)), 12, shadow_soft_size=0.04)
        stage.lamp("lamp", "POINT", NIGHT_CANDLE + Vector((0, -0.03, 0.24)), 60, shadow_soft_size=0.03)
        stage.lamp("lamp", "POINT", (1.25, 6.60, 1.55), 22, shadow_soft_size=0.30)               # what the counter throws back into his face
    else:
        if hour == "day":
            stage.lamp("iron", "POINT", WORK + Vector((-0.02, -0.06, 0.12)), 12, shadow_soft_size=0.04)
        for at in LIGHTS:
            stage.lamp("lamp", "POINT", at + Vector((0, 0, -0.08)), 120, shadow_soft_size=0.22)
        stage.lamp("lamp", "POINT", (-0.5, 4.6, 2.9), 130, shadow_soft_size=0.35)                # a third ring, over the picture's edge
        stage.lamp("lamp", "POINT", CANDLE + Vector((0, -0.03, 0.24)), 12, shadow_soft_size=0.03)
        # What the counter throws back into the keeper's face.
        stage.lamp("lamp", "POINT", (1.20, 6.55, 1.62), 30, shadow_soft_size=0.30)
        if hour == "dusk":                                                                       # the same for the two guards
            for at, power in (((-0.45, 5.10, 1.75), 16), ((0.62, 6.30, 1.60), 14)):
                stage.lamp("lamp", "POINT", at, power, shadow_soft_size=0.30)
    stage.lamp("fill", "AREA", (-0.6, 0.4, 2.6), 420, (0.0, 11.0, 1.4), shape="RECTANGLE", size=5.0, size_y=2.2)


def tones(region):
    lit, shade, mark, mark_shade = STONE[region]
    add("hall-joint", mixed(lit, shade, 0.55), mixed(shade, "#241a30", 0.18))
    add("ashlar", lit, shade, kind="stone", mark=mark, mark_shade=mark_shade, strength=0.7, other=OTHER.get(region))
    add("forge-stone", mixed(lit, "#7a5a50", 0.42), mixed(shade, "#3a2830", 0.42), kind="stone", mark=mixed(mark, "#6a4a42", 0.45),
        mark_shade=mixed(mark_shade, "#33232a", 0.45), strength=0.7)
    add("forge-lime", mixed(lit, "#6a4c46", 0.55), mixed(shade, "#33232a", 0.55))
    for name, (a, b) in zip(("flag-pale", "flag-dark"), FLOOR[region]):
        add(name, a, b, kind="stone", mark=mixed(a, b, 0.16), mark_shade=mixed(b, "#241a30", 0.10), strength=0.6)
    add("dark-oak", "#6f4a3a", "#3f282c", kind="wood", mark="#5f3e32", mark_shade="#342126", strength=0.7)
    import tones as t
    cloth = t.REGIONS[region]["cloth"]
    add("cloth-mark", mixed(cloth[0], "#ffffff", 0.16), mixed(cloth[1], "#ffffff", 0.08))


def build(region="oak", people=True, hour="day"):
    global REGION
    REGION = region
    room = Room(region)
    tones(region)
    del country.panes[:]
    shell(room)
    windows(room)
    forge(room, hour)
    hung_arms(room)
    suits(room)
    counter(room, hour)
    lamps(room, hour)
    floor_things(room)
    if people:
        import armshall_people
        armshall_people.build(room, hour)
    lights(hour)
    return room


def facts(hour="day"):
    """What the painter must know of the room's shape (README.md)."""
    x, y, z = FIRE
    candle = NIGHT_CANDLE if hour == "night" else CANDLE
    candles = [[candle.x, candle.y, candle.z + 0.21, 0.5]]
    rings = [[at.x, at.y, at.z, 1.0] for at in LIGHTS] + [[-0.5, 4.6, 2.9, 1.0]]
    if hour == "night":
        candles[0][3], rings = 1.0, []
    grid = [["#ff6f58", "#74acff", "#ffca45"], ["#74acff", "#fff2c8", "#74acff"], ["#ffca45", "#6a8cf0", "#ff6f58"],
        ["#74acff", "#fff2c8", "#74acff"],
        ["#ff6f58", "#ffca45", "#ff6f58"]]
    openings = [{"rect": [x0, z0, x1, spring + rise * 0.72], "sky": 0.7, "air": 1.0, "bars": {"x": [], "z": [0.33, 0.66], "wide": 0.03},
        "stain": grid,
        "much": 0.85} for x0, z0, x1, spring, rise in LANCETS]
    told = {"wall": WALL + 0.10, "sides": [LEFT - 0.2, RIGHT + 0.2], "openings": openings, "suns": {k: list(v) for k, v in SUNS.items()},
        "lights": {"fire": {"at": [[x, y - 0.35, z + 0.20, 1.0], [-2.4, 13.0, 1.5, 0.30]], "size": 1.3, "power": 1.5},
            "iron": {"at": [[*WORK, 1.0]], "size": 0.5, "power": 1.3}, "lamp": {"at": rings + candles, "size": 0.80, "power": 1.7}},
        "halos": [[*p, 0.30, 0.42, "#ffb85c"] for p in SPOTS] + [[*candles[0][:3], 0.6, 0.7, "#ffb85c"], [x, y - 0.4, z + 0.2, 1.6, 0.9, "#ff9a45"],
            [*WORK, 0.7, 0.8, "#ffb85c"]],
        "work": list(WORK), "motes": [[x, y - 0.3, z + 0.1, 26, 70, 22, None]], "dust": [360, 120, 1240, 760],
        "hours": {"day": {"light": {"fire": ["#ff9a45", 0.80]}}, "night": {"air": ["#a9c0ff", 0.26]}},
        "moon": [-50, -50, 1.0], "stars": [-20, -20, -10, -10], "clouds": [], "panes": []}
    if hour != "day":                                                     # no iron on the anvil: its glow and its sparks belong to the day
        del told["work"], told["halos"][-1], told["lights"]["iron"]
    if hour == "night":
        dip = TUB + Vector((0.10, -0.10, 0.80))
        told["lights"]["iron"] = {"at": [[*dip, 1.0]], "size": 0.5, "power": 1.3}
        told["halos"].append([*dip, 0.9, 0.9, "#ffb85c"])
        told["steam"] = [{"at": [TUB.x, TUB.y - 0.32, 0.74], "high": 200, "wide": 36, "turn": 0.5, "much": 1.05, "tint": "#fff1e0",
            "night": "#ffcf9c", "glow": 1.5}]
    return told
