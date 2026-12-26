# The castle city's Apothecary (GM6 step C2; the old room `apothecaryHall`, Docs/Game/Survey/towns-trade.md, 8.2, was a placeholder: stone, a
# round-topped window, four shelves of glowing bottles, hanging herbs, flagstones, a great cauldron in the middle with green brew, fire and
# steam, a counter with two candles). All of it is here, and nobody else and no animal, as there was none but the one behind the counter.
#
# Not the town's apothecary painted over: this is the round chamber at the top of a tower. The wall bends round the cauldron, slim pillars
# part it into bays, the tall window in the middle one, a niche of shining flasks to either side, their ground painted as a night sky. A star is
# laid into the floor; the cauldron stands at its heart on three round steps and stirs itself. By night the flasks and the brew are the light.
import math

from mathutils import Matrix, Vector

import country
import emporium
import goods
import masonry
import stage
import things
import wares
from kit import Shape, X, Y, Z, block, ellipsoid, lathe, place, rounded, stone, sweep, timber, tube
from room import Room
from stage import spot
from tones import M, OTHER, add, mixed

MIDDLE, ROUND = Vector((-0.25, 5.50, 0)), 4.30                    # the chamber's middle and how far its wall stands from it
TOPMOST = 3.9
ARC = ROUND * math.pi / 6                                         # a bay's length along the wall: twelve of them would go round
WINDOW = (-0.60, 1.108, 0.60, 2.10, 0.60)                          # along the wall from its middle: x is MIDDLE.x more
NICHES = [(side * ARC - 0.84, 0.554, side * ARC + 0.84, 1.98, 0.84) for side in (-1, 1)]
BLIND = [(side * 2 * ARC - 0.70, 0.831, side * 2 * ARC + 0.70, 1.98, 0.70) for side in (-1, 1)]
DEEP = 0.36
BOARDS = (0.88, 1.28, 1.67, 2.05)
POT = Vector((-0.72, 7.05, 0.45))                                 # the cauldron's foot on its steps
UNIT = 0.345                                                      # a unit of the cauldron's model in metres
BREW = POT + Vector((0, 0, 1.56 * UNIT))
COUNTER = (0.86, 2.62, 6.62, 7.20)
HIGH = 0.98
MORTAR = Vector((1.42, 6.86, HIGH))                                # by day: the great one the apprentice pounds in
CANDLES = (Vector((0.98, 7.02, HIGH)), Vector((2.40, 6.96, HIGH)))
GREEN = "#7fd45a"

STONE = {"oak": ("#bfb8a9", "#73738a", "#aea798", "#68677c"), "sandstone": ("#f0d8ab", "#ad8a72", "#e1c695", "#9e7b66"),
    "granite": ("#aebaca", "#626a85", "#9da9ba", "#575e78"), "basalt": ("#8a8193", "#514a61", "#7a7284", "#474056")}
FLOOR = {"oak": (("#aca79c", "#686678"), ("#6f8a8c", "#435668"), ("#d9b765", "#8f6d48")), "sandstone": (("#ecd3a4", "#a58269"),
    ("#58989a", "#386273"),
    ("#e0a04a", "#96633f")), "granite": (("#a3adbc", "#5d647d"), ("#5a6c92", "#384566"), ("#cfd4da", "#868a9e")),
    "basalt": (("#928998", "#574f65"), ("#91403f", "#572a38"), ("#d9b765", "#8f6d48"))}


def on_wall(u, z, out):
    """A place on the round wall: `u` along it from the middle to the right, `out` into the room."""
    a = u / ROUND
    return Vector((MIDDLE.x + (ROUND - out) * math.sin(a), MIDDLE.y + (ROUND - out) * math.cos(a), z))


def turned(u, z, out, turn=0.0, **more):
    """The matrix of a thing that stands before the wall at `u` and looks into the room."""
    p = on_wall(u, z, out)
    return place(p.x, p.y, p.z, turn=-math.degrees(u / ROUND) + turn, **more)


def shell(room):
    ash = M.ashlar
    holes = [BLIND[0], NICHES[0], WINDOW, NICHES[1], BLIND[1]]
    for i, hole in enumerate(holes):
        a = (i - 2.5) * ARC
        masonry.wall(room, f"wall-{i}", on_wall, (a, -0.1, a + ARC, TOPMOST), hole, M["round-joint"], (0.10, DEEP, 0.42, DEEP, 0.10)[i])
    # Between the arches the courses; toward the eye the walls go on straight and plain.
    masonry.ashlar(room, "ashlar", on_wall, (-2.5 * ARC, 0.0, 2.5 * ARC, 3.60), holes, ash, 0.52, 0.277, 0.028, 8, 0.08)
    end = on_wall(2.5 * ARC, 0, 0)
    room.dark(2 * MIDDLE.x - end.x, end.x, -1.0, end.y + 0.02, TOPMOST)
    for i, hole in enumerate(holes):
        masonry.surround(room, f"stones-{i}", on_wall, hole, ash, 0.15, 0.050, 11 + i, 15, sill=None)
    s = Shape("courses", 1)                                               # a string course under the niches' feet, a plinth
    for z, h, d in ((0.515, 0.08, 0.090), (0.12, 0.24, 0.070)):
        n = 34
        for i in range(n):
            u = -2.5 * ARC + 5 * ARC * (i + 0.5) / n
            m = turned(u, z, d / 2 - 0.01)
            block(s, m.translation, (5 * ARC / n - 0.004, d + 0.02, h), mat=ash, bevel=0.012, turn=m.to_3x3(), jitter=0.0)
    room.put(s)
    for i in range(4):                                                    # slim pillars between the bays, their ribs going up to the crown
        u = (i - 1.5) * ARC
        p = on_wall(u, 0, 0.13)
        to = on_wall(u, 0, ROUND * 0.86)
        masonry.pillar(room, p.x, p.y, 0.105, 2.30, ash, f"pillar-{i}", [(to.x, to.y, 4.25)])
    s = Shape("lid")
    s.part(0.0)
    ring = s.add([on_wall(ARC * k / 2, TOPMOST, 0) for k in range(24)])
    s.face(ring, M.beam)
    room.put(s)
    floor(room)


def floor(room):
    """Rings of flags about the chamber's heart, and in them a star of sixteen points in three stones."""
    pale, dark, gold = M["flag-pale"], M["flag-dark"], M["flag-gold"]
    s = Shape("floor-bed")
    s.part(0.0)
    s.face(s.add([Vector((MIDDLE.x + 6 * math.sin(a), MIDDLE.y + 7.6 * math.cos(a),
        -0.014)) for a in (2 * math.pi * k / 40 for k in range(40))][::-1]), M.mortar)
    room.put(s)
    heart = Vector((POT.x, POT.y, 0))
    s = Shape("floor", 5)

    def slab(points, mat, tint=0.0, gap=0.005):
        c = sum(points, Vector((0, 0, 0))) / len(points)
        z = 0.001 + s.r(0.0012)
        s.part(tint + s.r(0.07), smooth=False)
        low = s.add([p + (c - p).normalized() * gap + Z * -0.014 for p in points])
        top = s.add([p + (c - p).normalized() * (gap + 0.008) + Z * z for p in points])
        s.bridge(low, top, mat)
        s.face(top, mat)
    at = lambda r, a: heart + Vector((r * math.sin(a), -r * math.cos(a), 0))                                                             # noqa: E731
    n = 16
    inner, tips, edge = 1.12, (3.15, 2.30), 3.42
    for k in range(n):                                                    # the star: long points and short ones by turns, each of two halves
        a, w = 2 * math.pi * k / n, math.pi / n
        tip = tips[k % 2]
        for side in (-1, 1):
            foot, point, middle = at(inner, a + side * w), at(tip, a), at(inner, a)
            line = [middle, foot, point] if side > 0 else [middle, point, foot]
            slab(line, (gold if side > 0 else M["flag-gold-dark"]) if k % 2 == 0 else (dark if side > 0 else M["flag-dark-deep"]), gap=0.004)
        # The ground between two points of it, out to the ring.
        b = a + 2 * w
        next_ = tips[(k + 1) % 2]
        slab([at(inner, a + w), at(next_, b), at(edge, b), at(edge, a + w), at(edge, a), at(tip, a)], pale)
    count = 40
    for k in range(count):
        a, b = 2 * math.pi * k / count, 2 * math.pi * (k + 1) / count
        slab([at(edge, a), at(edge, b), at(edge + 0.17, b), at(edge + 0.17, a)], dark if k % 2 else gold, gap=0.004)
    for r in range(6):
        r0, r1 = edge + 0.17 + 0.62 * r, edge + 0.17 + 0.62 * (r + 1)
        count = 26 + 5 * r
        for k in range(count):
            a, b = 2 * math.pi * (k + 0.5 * (r % 2)) / count, 2 * math.pi * (k + 1 + 0.5 * (r % 2)) / count
            p = at((r0 + r1) / 2, (a + b) / 2)
            if -7 < p.x < 7 and 1.8 < p.y and (Vector((p.x, p.y,
                    0)) - MIDDLE).length < ROUND + 0.5 or p.y < MIDDLE.y and p.y > 1.8 and abs(p.x) < 4.5:
                slab([at(r0, a), at(r0, b), at(r1, b), at(r1, (a + b) / 2), at(r1, a)], pale if (k + r) % 4 else M["flag-mid"])
    room.put(s)


def window(room):
    """Crown glass: rows of small round panes in lead, here and there one of colour, a sun with its rays in the round head."""
    x0, z0, x1, spring, rise = WINDOW
    x0, x1 = x0 + MIDDLE.x, x1 + MIDDLE.x
    hole = (x0, z0, x1, spring, rise)
    c, y = MIDDLE.x, MIDDLE.y + ROUND + 0.22
    s = Shape("window-frame", 1)
    edge = [Vector((x, y, z)) for x, z in [(x0, z0), (x0, (z0 + spring) / 2)] + masonry.head(hole, 0.0, 34) + [(x1, (z0 + spring) / 2), (x1, z0)]]
    s.part(0.0)
    w, b = 0.032, 0.008
    sweep(s, edge, Y, lambda i: [(w, b - w), (w, w - b), (w - b, w), (b - w, w), (-w, w - b), (-w, b - w), (b - w, -w), (w - b, -w)],
        mat=M["iron-dark"])
    for x in (c - 0.20, c + 0.20):
        timber(s, (x, y, z0), (x, y, spring), 0.030, 0.030, up=Y, mat=M["iron-dark"], bevel=0.005, tint=0.0)
    for z in (z0 + 0.01, (z0 + spring) / 2, spring):
        timber(s, (x0, y, z), (x1, y, z), 0.030, 0.034, mat=M["iron-dark"], bevel=0.005, tint=0.0)
    room.put(s)
    lead = add("lead", "#5b5f6c", "#343747")
    s, g = Shape("crown-lead", 1), Shape("crown-glass", 2)
    colours = [masonry.glass(n, a, b) for n, a, b in (("crown-honey", "#ffd873", "#e0a445"), ("crown-green", "#a4dc94", "#64ac78"),
        ("crown-blue", "#96c6f2", "#5c8cd0"), ("crown-rose", "#f7a08c", "#cc6470"))]
    pale = masonry.glass("crown-pale", "#eaf6e6", "#c2dccb")
    q = 0.0655
    for i in range(3):
        for j in range(8):
            for k in range(3):
                x, z = c - 0.40 + 0.40 * i + (k - 1) * 2 * q * 0.98, z0 + 0.10 + j * 2 * q * 1.0
                if z + q > spring:
                    continue
                ring = [(x + q * 0.94 * math.cos(math.pi * m / 8), z + q * 0.94 * math.sin(math.pi * m / 8)) for m in range(17)]
                tube(s, [(u, y, v) for u, v in ring], 0.0048, 5, lead, 20, tint=0.0)
                pick = (i * 7 + j * 5 + k * 11) % 13
                if pick in (0, 3, 6, 9):
                    masonry.pane(g, [Vector((u, y + 0.008, v)) for u, v in ring[:-1]], colours[(0, 1, 2, 3)[pick // 3]])
                elif pick % 2 == 0:
                    small = [Vector((x + q * 0.34 * math.cos(math.pi * m / 5), y + 0.008,
                        z + q * 0.34 * math.sin(math.pi * m / 5))) for m in range(10)]
                    masonry.pane(g, small, pale)
    # The sun in the head: a round face of gold, its rays by turns gold and blue.
    count, r0, r1 = 13, 0.20, rise - 0.03
    for k in range(count):
        a, b = math.pi * k / count, math.pi * (k + 1) / count
        at = lambda r, t: Vector((c - r * math.cos(t), y + 0.008, spring + 0.018 + r * math.sin(t)))                                      # noqa: E731
        mid = (a + b) / 2
        masonry.pane(g, [at(r0, a), at(r1, mid), at(r0, b)], colours[0])
        masonry.pane(g, [at(r0, a), at(r1, a), at(r1, mid)], colours[2])
        masonry.pane(g, [at(r0, b), at(r1, mid), at(r1, b)], colours[2])
        for u, v in ((at(r0, a), at(r1, mid)), (at(r1, mid), at(r0, b))):
            tube(s, [u - Y * 0.012, v - Y * 0.012], 0.0050, 5, lead, 2, tint=0.0)
    masonry.pane(g, [Vector((c - r0 * math.cos(math.pi * k / 16), y + 0.006, spring + 0.018 + r0 * math.sin(math.pi * k / 16))) for k in range(17)],
        masonry.glass("crown-sun", "#ffe9a0", "#f0bb58"))
    tube(s, [(c - r0 * math.cos(math.pi * k / 16), y - 0.004, spring + 0.018 + r0 * math.sin(math.pi * k / 16)) for k in range(17)], 0.0060, 5, lead,
        24, tint=0.0)
    room.put(g, shadow=False, ink=False)
    room.put(s, ink=False)
    s = Shape("sill", 1)
    block(s, (c, y - 0.17, z0 - 0.045), (x1 - x0 + 0.30, 0.52, 0.09), mat=M.ashlar, bevel=0.014, tint=0.06)
    room.put(s)
    put = lambda shape, x, y_=y - 0.20, **k: room.put(shape, place(x, y_, z0 + 0.002, **k))                                               # noqa: E731
    put(wares.plant(0.44, 0.22, 3, "stem", 0.080, ("herb", M["fresh"]), add("moonflower", "#d8c8ff", "#9080cc")), x1 - 0.18)
    put(wares.plant(0.28, 0.20, 9, "fern", 0.076, (M["fresh"], M["fresh"])), x0 + 0.17)


def niche(room, side):
    """Flasks on four boards that follow the wall, the ground behind them painted as the sky at night."""
    hole = NICHES[(side + 1) // 2]
    u0, z0, u1, spring, rise = hole
    c, r = (u0 + u1) / 2, (u1 - u0) / 2
    back = DEEP - 0.02
    s = Shape("niche-sky", 1)
    line = [(u0 - 0.02, z0 - 0.02)] + masonry.head(hole, 0.02, 30) + [(u1 + 0.02, z0 - 0.02)]
    s.part(0.0, line=False, smooth=True)
    cols = 14
    for k in range(cols):                                                # upright strips, so that it follows the bend
        a, b = u0 - 0.02 + (u1 - u0 + 0.04) * k / cols, u0 - 0.02 + (u1 - u0 + 0.04) * (k + 1) / cols
        up = lambda u: spring + math.sqrt(max(0.0, (r + 0.02) ** 2 - (u - c) ** 2))                                                      # noqa: E731
        s.face(s.add([on_wall(a, z0 - 0.02, -back), on_wall(b, z0 - 0.02, -back), on_wall(b, up(b), -back), on_wall(a, up(a), -back)]),
            M["night-ground"])
    del line
    for i in range(70):
        u = u0 + (u1 - u0) * ((i + 0.5) * 0.7549 % 1)
        z = z0 + (spring + rise - z0) * ((i + 0.5) * 0.5698 % 1)
        span = masonry.width(hole, z, -0.04)
        if not span or not span[0] < u < span[1]:
            continue
        q = 0.020 if i % 5 == 0 else 0.010
        for turn in (0, 90):
            s.part(0.0, line=False, smooth=False)
            a = math.radians(turn)
            d = [(q * math.cos(a), q * math.sin(a)), (-0.26 * q * math.sin(a), 0.26 * q * math.cos(a)), (-q * math.cos(a), -q * math.sin(a)),
                (0.26 * q * math.sin(a), -0.26 * q * math.cos(a))]
            s.face(s.add([on_wall(u + x, z + y, -back + 0.004) for x, y in d]), M["star"])
    room.put(s)
    s = Shape("niche-boards", 1)
    for z in (z0 + 0.018,) + BOARDS:
        span = masonry.width(hole, z, 0.0) or (u0, u1)
        count = 12
        s.part(0.0, smooth=False)
        rows = []
        for out, h in ((0.03, -0.036), (0.03, 0.0), (-back, 0.0), (-back, -0.036)):
            rows.append(s.add([on_wall(span[0] + (span[1] - span[0]) * k / count, z + h, out) for k in range(count + 1)]))
        for a, b in zip(rows, rows[1:] + rows[:1]):
            for k in range(count):
                s.face([a[k], a[k + 1], b[k + 1], b[k]], M["dark-oak"])
    room.put(s)
    from random import Random
    rng = Random(5 + side)
    names = ["potion-of-greater-health", "arcane-draught", "storm-ward", "elixir-of-ascendance", "potion-of-greater-mana", "prismatic-ward",
        "archmages-elixir",
        "phoenix-tonic", "tidal-ward", "emberward-tonic", "elixir-of-kinship", "clarity-draught", "draught-of-haste", "manaflow-tonic",
        "potion-of-health", "potion-of-mana", "swiftwind-draught", "panacea", "viper-flask", "hexing-vial", "mindrot-toxin",
        "deathcap-essence", "stoneskin-potion", "draught-of-vigor"]
    rng.shuffle(names)
    k = 0
    for j, z in enumerate((z0 + 0.018,) + BOARDS):
        span = masonry.width(hole, z + 0.24, -0.02) or masonry.width(hole, z + 0.10, -0.02)
        count = (4, 7, 7, 7, 5)[j]
        for i in range(count):
            u = span[0] + (span[1] - span[0]) * (i + 0.5) / count
            if j == 0:
                colour, lumps = ((("#7f9a4e", "#46603f"), 0), (("#b3402f", "#6d2632"), 16), (("#c9a24a", "#80583c"), 0),
                    (("#6b5a8c", "#3b3259"), 14))[(i + (side
                    > 0)) % 4]
                room.put(wares.jar(0.262, 0.105, colour, 0.74, "cork" if i % 2 else "cloth", lumps, i), turned(u, z, -0.16))
                continue
            if (i + j * 3 + (side > 0)) % 8 == 5:                         # here and there no flask but a crock or a few books
                room.put(wares.crock(0.23, 0.080, add("majolica", "#f1ead8", "#b3a6ae"), add("cobalt", "#4a6a9c", "#2c4070"), True, i),
                    turned(u, z, -0.17))
                continue
            thing = goods.good("flasks", names[k % len(names)], 1.35)
            k += 1
            high = 0.285 * (1.06 if i == count // 2 else 0.92 + 0.07 * (i % 2)) * (1.12 if j == 4 else 1.0)
            room.put(thing.shape(turned(u, z, -0.12 if i % 2 else -0.19) @ goods.stand(thing, 0, 0, 0, high, 6 - 3 * i)))


def blind(room, side):
    """The outer bays: a painted chart of the moon's faces at the left, one of herbs at the right, both only half seen."""
    hole = BLIND[(side + 1) // 2]
    u0, z0, u1, spring, rise = hole
    c = (u0 + u1) / 2
    s = Shape("chart-ground", 1)
    cols = 10
    r = (u1 - u0) / 2
    s.part(0.0, line=False, smooth=True)
    up = lambda u: spring + math.sqrt(max(0.0, (r + 0.02) ** 2 - (u - c) ** 2))                                                          # noqa: E731
    for k in range(cols):
        a, b = u0 - 0.02 + (u1 - u0 + 0.04) * k / cols, u0 - 0.02 + (u1 - u0 + 0.04) * (k + 1) / cols
        s.face(s.add([on_wall(a, z0 - 0.02, -0.085), on_wall(b, z0 - 0.02, -0.085), on_wall(b, up(b), -0.085), on_wall(a, up(a), -0.085)]),
            M["night-ground"])
    for k in range(7):                                                   # the moon grows and wanes on a bow
        a = math.pi * (k + 0.5) / 7
        x, z, q = c - 0.50 * math.cos(a), 1.62 + 0.50 * math.sin(a), 0.062
        s.part(0.0, line=False)
        t = (k - 3) / 3
        edge = [(q * math.sin(b), q * math.cos(b)) for b in (math.pi * m / 12 for m in range(13))]
        sign = 1 if t <= 0 else -1
        inner = [(-q * (1 - 2 * abs(t)) * math.sin(b), q * math.cos(b)) for b in (math.pi * m / 12 for m in range(13))]
        points = [(sign * u, v) for u, v in edge] + [(sign * u, v) for u, v in inner[::-1]]
        ids = s.add([on_wall(x + u, z + v, -0.080) for u, v in points])
        s.face(ids, M["star"])
        s.face(ids[::-1], M["star"])
    room.put(s)
    # Under it a chest of small drawers against the wall, books and a jar on it.
    u = side * 2 * ARC
    m = turned(u, 0, 0)
    here = emporium.Turned(room, m)
    wares.drawers(here, -0.66, 0.66, 0.06, 0.86, -0.04, 0.42, 5, 4)
    top = Shape("drawers-top", 1)
    block(top, (0, -0.25, 0.885), (1.42, 0.52, 0.05), mat=M["dark-oak"], bevel=0.012, tint=0.0)
    here.put(top)
    here.put(wares.books(0.46, 3 + side, True, 0.24), place(-0.24 * side, -0.24, 0.91))
    here.put(wares.hourglass(0.30) if side < 0 else wares.jar(0.28, 0.095, ("#5f8f5a", "#38604c"), 0.8, "cloth", 0, 6),
        place(0.24 * side, -0.26, 0.91))


def cauldron(room, hour):
    """Three round steps, and on them the great cauldron over its fire; the ladle stirs with nobody at it."""
    ash = M.ashlar
    s = Shape("steps", 1)
    heart = Vector((POT.x, POT.y, 0))
    for i, (r, z0, z1) in enumerate(((1.12, 0.0, 0.15), (0.90, 0.15, 0.30), (0.70, 0.30, 0.45))):
        n = (18, 14, 11)[i]
        lathe(s, [(r - 0.03, z0), (r - 0.03, z1 - 0.004), (0.0, z1 - 0.003)], place(*heart), 60, M.mortar, tint=0.0)
        for k in range(n):
            a, b = 2 * math.pi * (k + 0.5 * (i % 2)) / n, 2 * math.pi * (k + 1 + 0.5 * (i % 2)) / n
            q = 0.004 / r
            s.part(s.r(0.10), smooth=False)
            inner = r - 0.30
            ts = [a + q + (b - a - 2 * q) * m / 4 for m in range(5)]
            ring = lambda rr, z: s.add([heart + Vector((rr * math.sin(t), -rr * math.cos(t), z)) for t in ts])                            # noqa: E731
            rows = [ring(r, z0), ring(r, z1 - 0.030), ring(r + 0.022, z1 - 0.026), ring(r + 0.022, z1 - 0.008), ring(r + 0.012, z1), ring(inner, z1)]
            for u, v in zip(rows, rows[1:]):
                for m in range(4):
                    s.face([u[m], u[m + 1], v[m + 1], v[m]], ash)
    room.put(s)
    # A line of gilt signs round the middle step.
    s = Shape("signs", 1)
    marks = [[(-0.5, -1), (0, 1), (0.5, -1)], [(-0.5, 0), (0, 1), (0.5, 0), (0, -1), (-0.5, 0)], [(0, -1), (0, 1), (0.5, 0.3)],
        [(-0.5, 1), (0.5, 1), (-0.5, -1), (0.5, -1)],
        [(-0.5, -1), (-0.5, 1), (0.5, -1), (0.5, 1)]]
    for k in range(26):
        a = 2 * math.pi * k / 26
        t, n_ = Vector((math.cos(a), math.sin(a), 0)), Vector((math.sin(a), -math.cos(a), 0))
        c = heart + n_ * 0.905 + Z * 0.215
        tube(s, [c + t * (u * 0.042) + Z * (v * 0.036) for u, v in marks[k % 5]], 0.0058, 5, M.trim, 12, tint=0.0)
    room.put(s, ink=False)
    here = Matrix.Translation(POT) @ Matrix.Scale(UNIT / 0.05, 4)

    def part(name, matrix=None, make=None, glow=1.0, **more):
        thing = goods.good("fixtures", name, glow, make)
        room.put(thing.shape(here @ (matrix or Matrix.Identity(4))), **more)

    def green(kind):
        def make(module):
            made = getattr(module, kind)()
            module.brew_tones(made, GREEN, 0.85)
            made.name = kind + "-green"
            return made
        return make
    part("cauldron", make=lambda module: module.cauldron(), shadow=True)
    part("cauldron-fire", make=lambda module: module.cauldron_fire(), glow=1.2, shadow=False)
    part("cauldron-brew/green", make=green("cauldron_brew"), shadow=False)
    if hour != "dusk":                                                        # at dusk the apprentice stirs with a longer one
        part("cauldron-ladle", Matrix.Translation((0.010, 0.004, 0)) @ Matrix.Rotation(math.radians(24), 4, "Z"))
    for x, y, size in ((-0.42, -0.30, 0.95), (-0.12, -0.52, 0.62), (0.22, -0.36, 0.80), (-0.60, 0.05, 0.55), (0.02, 0.10, 0.70), (0.50, -0.10, 0.50)):
        part("cauldron-bubble/green", Matrix.Translation((x * 0.05, y * 0.05, 1.56 * 0.05)) @ Matrix.Scale(size * 0.62, 4),
            make=green("cauldron_bubble"),
            shadow=False)


HERBS = (-0.72, 7.30, 2.54, 0.96)                                  # the wheel they hang from: its middle and radius


def hung(room):
    """A wheel of iron on chains over the cauldron, and round it bunches drying in the steam."""
    x, y, z, r = HERBS
    s = Shape("herb-wheel", 1)
    for q, w in ((r, 0.014), (r * 0.52, 0.010)):
        tube(s, [(x + q * math.cos(2 * math.pi * k / 40), y + q * math.sin(2 * math.pi * k / 40), z) for k in range(41)], w, 8, M["iron-dark"], 60,
            tint=0.0)
    for k in range(6):
        a = 2 * math.pi * k / 6 + 0.3
        d = Vector((math.cos(a), math.sin(a), 0))
        tube(s, [Vector((x, y, z)) + d * 0.05, Vector((x, y, z)) + d * r], 0.008, 6, M["iron-dark"], 2, tint=0.0)
        tube(s, [Vector((x, y, z)) + d * r, (x, y, z + 1.3)], 0.006, 5, M["iron-dark"], 2, tint=0.0)
    room.put(s)
    n = 13
    for k in range(n):
        a = 2 * math.pi * (k + 0.25) / n
        kind = ("herb", "herb-flower", "fresh", "herb-dry", "herb")[k % 5]
        room.put(things.bundle(kind, 0.27 + 0.07 * ((k * 5) % 3) / 2, k, 0.085 + 0.012 * (k % 3)),
            place(x + r * math.cos(a), y + r * math.sin(a), z - 0.010,
            turn=30 * k))
    for k in range(3):
        a = 2 * math.pi * k / 3 + 0.9
        room.put(wares.braid(0.30, k), place(x + r * 0.52 * math.cos(a), y + r * 0.52 * math.sin(a), z - 0.01))


def spiral(room, at, size=1.0):
    """The glass: a flask over a small flame, a spiral of glass climbing from it on a stand of brass, a drop falling into a phial."""
    base = place(*at, size=size)
    clear, light = wares.glass()
    s = Shape("glass-stand", 1)
    lathe(s, [(0.0, 0.0), (0.105, 0.0), (0.110, 0.010), (0.095, 0.020), (0.0, 0.022)], base, 26, M.brass, tint=0.0)
    tube(s, [base @ Vector((-0.085, 0.03, 0.01)), base @ Vector((-0.085, 0.03, 0.56))], 0.007 * size, 8, M.brass, 2, tint=0.0)
    for z in (0.20, 0.50):
        tube(s, [base @ Vector((-0.085, 0.03, z)), base @ Vector((0.0, 0.0, z))], 0.005 * size, 6, M.brass, 2, tint=0.0)
    lathe(s, [(0.0, 0.02), (0.030, 0.022), (0.034, 0.050), (0.012, 0.064), (0.0, 0.066)], base, 16, M.copper, tint=0.0)
    room.put(s)
    s = Shape("glass-flame", 1)
    for w, h, mat in ((0.012, 0.055, "flame-mid"), (0.007, 0.034, "flame-in")):
        lathe(s, [(0.0, 0.066), (w * 0.9, 0.076), (w, 0.084), (0.0, 0.066 + h)], base, 12, M[mat], tint=0.0)
    room.put(s, shadow=False)
    s = Shape("glass-flask", 1)
    brew = add("spiral-brew", "#c78cff", "#8a55d8", glow=0.75)
    lathe(s, [(0.0, 0.132), (0.050, 0.140), (0.068, 0.170), (0.066, 0.190), (0.0, 0.192)], base, 26, brew, tint=0.0)
    first = len(s.v)
    body = [(0.0, 0.126), (0.056, 0.134), (0.078, 0.172), (0.066, 0.212), (0.026, 0.240), (0.020, 0.300)]
    wares.back_half(s, body, clear)
    wares.glint(s, body[1:5], light)
    s.moved(base, first)
    line = [Vector((0.046 * math.cos(1.0 + 2 * math.pi * 4.2 * t), 0.046 * math.sin(1.0 + 2 * math.pi * 4.2 * t),
        0.300 + 0.20 * t)) for t in (k / 90 for k in range(91))]
    line = [Vector((0, 0, 0.285))] + line + [Vector((0.075, -0.01, 0.525)), Vector((0.150, -0.02, 0.500)), Vector((0.190, -0.02, 0.420)),
        Vector((0.192, -0.02, 0.330))]
    tube(s, [base @ p for p in line], 0.0088 * size, 8, brew, 220, tint=0.0)
    phial = base @ place(0.192, -0.02, 0.0)
    lathe(s, [(0.0, 0.012), (0.040, 0.014), (0.044, 0.060), (0.0, 0.062)], phial, 20, brew, tint=0.0)
    first = len(s.v)
    body = [(0.0, 0.004), (0.046, 0.008), (0.050, 0.090), (0.026, 0.130), (0.026, 0.170), (0.034, 0.176)]
    wares.back_half(s, body, clear)
    wares.glint(s, body[1:4], light)
    s.moved(phial, first)
    room.put(s, shadow=False)


def candle(room, at, high=0.20):
    s = Shape("candlestick", 1)
    lathe(s, [(0.0, 0.0), (0.060, 0.0), (0.064, 0.008), (0.050, 0.014), (0.016, 0.020), (0.012, 0.080), (0.022, 0.088), (0.022, 0.098), (0.0, 0.098)],
        place(*at), 24, M.brass, tint=0.0)
    lathe(s, [(0.0160, 0.096), (0.0160, high), (0.010, high + 0.005), (0.0, high + 0.003)], place(*at), 16, M.linen, tint=0.0)
    ellipsoid(s, at + Vector((0.014, -0.006, high - 0.030)), X * 0.005, Y * 0.005, Z * 0.024, M.linen, 8, 6)
    room.put(s)
    s = Shape("candle-flame", 1)
    for w, h, mat in ((0.0135, 0.066, "flame-mid"), (0.0080, 0.040, "flame-in")):
        lathe(s, [(0.0, high + 0.007), (w * 0.8, high + 0.015), (w, high + 0.026), (w * 0.5, high + 0.007 + h * 0.65), (0.0, high + 0.007 + h)],
            place(*at), 12, M[mat],
            tint=0.0)
    room.put(s, shadow=False)


def counter(room, hour):
    x0, x1, y0, y1 = COUNTER
    wares.counter(room, x0, x1, y0, y1, HIGH, 4, front=M["shop-paint"], mat=M["dark-oak"])
    for at in CANDLES:
        candle(room, at)
    spiral(room, (2.08, y0 + 0.34, HIGH), 0.86)
    put = lambda shape, x, y, turn=0.0: room.put(shape, place(x, y, HIGH, turn=turn))                                                    # noqa: E731
    put(wares.open_book(0.34, 0.24, 2), 1.24, y0 + 0.17, 6)
    put(wares.mortar(0.092), 2.34, y0 + 0.14, 160)
    if hour == "day":
        s = Shape("great-mortar", 1)
        k = 0.135
        lathe(s, [(k * 0.52, 0.0), (k * 0.56, k * 0.12), (k * 0.44, k * 0.26), (k * 0.62, k * 0.55), (k * 0.86, k * 1.10), (k * 0.92, k * 1.24),
            (k * 0.78, k * 1.24), (k * 0.60, k * 0.80), (0.0, k * 0.50)], place(*MORTAR), 36,
            add("marble", "#eae6e0", "#a59fb2", kind="stone", mark="#d8d3d0", mark_shade="#968fa6", strength=0.6), tint=0.0)
        room.put(s)
    goods.put(room, goods.good("ingredients", "imp-horn"), 1.88, y0 + 0.12, HIGH, 0.15, 14)
    goods.put(room, goods.good("ingredients", "old-growth-amber"), 1.56, y0 + 0.10, HIGH, 0.10, -12)


def sphere(room, at, size=1.0):
    """An armillary sphere of brass on a tall stand: rings within rings, a small sun in the middle."""
    s = Shape("armillary", 1)
    m = place(*at, size=size)
    lathe(s, [(0.0, 0.0), (0.23, 0.0), (0.24, 0.03), (0.10, 0.07), (0.045, 0.12), (0.035, 0.30), (0.062, 0.38), (0.035, 0.46), (0.030, 0.74),
        (0.055, 0.78),
        (0.030, 0.82), (0.0, 0.83)], m, 28, M["dark-oak"], tint=0.0)
    c = Vector((0, 0, 1.20))

    def ring(r, turn, wide, thick, mat, seed=0):
        tilt = m @ Matrix.Translation(c) @ turn
        pts = [tilt @ Vector((r * math.cos(a), r * math.sin(a), 0)) for a in (2 * math.pi * k / 56 for k in range(57))]
        normal = (tilt.to_3x3() @ Z).normalized()
        s.part(0.0, smooth=True)
        w, h = thick * size, wide * size
        sweep(s, pts, normal, lambda i: [(h, -w), (h, w), (-h, w), (-h, -w)], mat=mat)
    rot = lambda a, axis: Matrix.Rotation(math.radians(a), 4, axis)                                                                       # noqa: E731
    ring(0.36, rot(90, "X"), 0.012, 0.012, M.brass)
    ring(0.34, rot(90, "X") @ rot(90, "Y"), 0.012, 0.010, M.brass)
    ring(0.33, rot(23, "Y") @ rot(12, "X"), 0.030, 0.006, M.brass)
    ring(0.27, rot(23, "Y") @ rot(-30, "X"), 0.009, 0.009, M.copper)
    ring(0.20, rot(-14, "Y") @ rot(48, "X"), 0.008, 0.008, M.brass)
    lathe(s, [(0.0, 0.80), (0.016, 0.82), (0.016, 0.86), (0.0, 0.86)], m, 12, M.brass, tint=0.0)
    tube(s, [m @ (c + rot(23, "Y") @ Vector((0, 0, -0.38))), m @ (c + rot(23, "Y") @ Vector((0, 0, 0.42)))], 0.006 * size, 7, M["iron-dark"], 2,
        tint=0.0)
    for r, turn, a, q, mat in ((0.27, rot(23, "Y") @ rot(-30, "X"), 205, 0.030, add("planet-blue", "#6fa8e0", "#3c5fa0", gloss=0.5)),
            (0.20, rot(-14, "Y") @ rot(48, "X"), 300, 0.024, add("planet-red", "#e0704e", "#8c3a44", gloss=0.5)), (0.27,
                rot(23, "Y") @ rot(-30, "X"), 330, 0.018,
            M.white)):
        p = m @ (c + turn.to_3x3() @ Vector((r * math.cos(math.radians(a)), r * math.sin(math.radians(a)), 0)))
        s.part(0.0, smooth=True)
        ellipsoid(s, p, X * q * size, Y * q * size, Z * q * size, mat, 18, 10)
    room.put(s)
    s = Shape("armillary-sun", 1)
    s.part(0.0, smooth=True)
    ellipsoid(s, m @ c, X * 0.070 * size, Y * 0.070 * size, Z * 0.070 * size, add("small-sun", "#ffe08a", "#ffb84e", glow=0.8), 24, 14)
    room.put(s, shadow=False)


def floor_things(room):
    at = spot(128, 560, 5.75)
    sphere(room, (at.x, at.y, 0), 1.06)
    # Books in two leaning heaps with a pair of spectacles' place kept by a quill, front left of the middle.
    at = spot(352, 812, 3.90)
    here = place(at.x, at.y, 0, turn=12)
    z = 0.0
    for i, (wide, thick) in enumerate(((0.44, 0.075), (0.40, 0.060), (0.42, 0.080), (0.34, 0.055))):
        book = wares.book(wide, thick, 0.30, i + 1, i)                    # stood by its maker; here laid on its side
        room.put(book, here @ place(0.02 * (i % 2) - wide / 2, 0.0, z + thick / 2, turn=(4, -7, 5, -12)[i]) @ Matrix.Rotation(math.radians(90), 4,
            "Y"))
        z += thick
    # Great carboys, their light on the floor: right.
    for x, y, d, size, colour in ((1092, 668, 5.05, 1.10, ("#5fc4e8", "#3476b0")), (1212, 756, 4.45, 0.92, ("#c78cff", "#7a4cc0")),
            (1000, 780, 4.25, 0.74, ("#ffb35a", "#c06a3c"))):
        at = spot(x, y, d)
        s = Shape("carboy", 3)
        clear, light = wares.glass()
        body = [(0.13, 0.02), (0.205, 0.10), (0.215, 0.24), (0.165, 0.38), (0.060, 0.46), (0.046, 0.55), (0.056, 0.565)]
        wares.back_half(s, body, clear)
        lathe(s, [(0.13, 0.025), (0.198, 0.10), (0.208, 0.24), (0.172, 0.35), (0.0, 0.35)], None, 34, add("carboy-" + colour[0], *colour, glow=0.60),
            tint=0.0)
        wares.glint(s, body[1:5], light)
        lathe(s, [(0.040, 0.545), (0.047, 0.61), (0.0, 0.612)], None, 16, M.cut, tint=0.0)
        for zr, rr in ((0.045, 0.172), (0.125, 0.222), (0.41, 0.128)):       # hoops and four stays of brass
            tube(s, [(rr * math.cos(2 * math.pi * k / 30), rr * math.sin(2 * math.pi * k / 30), zr) for k in range(31)], 0.009, 7, M.brass, 60,
                tint=0.0)
        for k in range(4):
            a = 2 * math.pi * (k + 0.5) / 4
            line = [(0.172, 0.045), (0.222, 0.125), (0.226, 0.24), (0.190, 0.34), (0.128, 0.41)]
            tube(s, [(r * math.cos(a), r * math.sin(a), z) for r, z in line], 0.008, 6, M.brass, 14, tint=0.0)
        s.moved(place(at.x, at.y, 0, size=size))
        room.put(s)
    # A basket of what came up from the garden.
    at = spot(664, 850, 3.70)
    s = Shape("herb-basket", 4)
    for r in range(6):
        k = 0.80 + 0.20 * (r / 5) ** 0.8
        tube(s, [((0.215 * k + 0.007 * (-1) ** (i + r)) * math.cos(2 * math.pi * i / 28),
            (0.215 * k + 0.007 * (-1) ** (i + r)) * math.sin(2 * math.pi * i / 28),
            0.020 + 0.036 * r) for i in range(29)], 0.019, 7, M.straw if r % 2 else M["straw-old"], 84)
    lathe(s, [(0.0, 0.17), (0.20, 0.18)], None, 24, M["herb"], tint=-0.3)
    for i in range(46):
        a, q = 2.399 * i, 0.17 * math.sqrt((i + 0.5) / 46)
        root = Vector((q * math.cos(a), q * math.sin(a), 0.19))
        wares.leaf(s, root, Vector((math.cos(a) * (0.4 + 3 * q), math.sin(a) * (0.4 + 3 * q), 1.1 - 2.5 * q)), 0.10 + 0.05 * ((i * 0.618) % 1),
            M["fresh"] if i % 3 else M["herb"], 0.62)
        if i % 6 == 0:
            wares.bloom(s, root + Vector((0, -0.02, 0.085)), 0.028, M["moonflower"])
    room.put(s, place(at.x, at.y, 0))


def outside(room):
    """High up: the castle's towers near by, and far below them woods and hills."""
    country.ground(room, (-60, 30, 60, 200), M.meadow, lambda x, y: -11.0, 20, 20)
    emporium.castle(room, Vector((-6.0, 185.0, -2.5)))
    country.wood(room, [(-34 + 3.8 * i, 120 + 4 * math.sin(2.1 * i), -7.5) for i in range(20)], 5.5, 2)
    country.hills(room, (("hill", 190, 9.0, 0.05, 2), ("far-hill", 420, 44, 0.015, 3)), (-0.30, 0.30), (0.0, 0.062))


def way(side, steep):
    """The way a light runs into the room: `side` degrees from straight at the eye toward the left, `steep` degrees down."""
    a, b = math.radians(side), math.radians(steep)
    return Vector((-math.sin(a) * math.cos(b), -math.cos(a) * math.cos(b), -math.sin(b)))


SUNS = {"day": way(-20, 24), "dusk": way(-26, 12), "night": way(-16, 27)}


def lights(hour):
    x0, z0, x1, spring, rise = WINDOW
    c, wall_ = MIDDLE.x, MIDDLE.y + ROUND
    stage.lamp("sky", "AREA", (c, wall_ + 0.12, (z0 + spring + rise * 0.6) / 2), 330, (c + 0.4, 5.0, 0.7), shape="RECTANGLE", size=x1 - x0 - 0.1,
        size_y=1.5)
    stage.sun("day", SUNS["day"], 3.2, 0.6)
    stage.sun("dusk", SUNS["dusk"], 3.2, 0.8)
    stage.sun("moon", SUNS["night"], 3.2, 0.6)
    for x, y in ((-0.38, -0.46), (0.02, -0.56), (0.40, -0.44)):
        stage.lamp("fire", "POINT", POT + Vector((x, y, 0.20)), 13, shadow_soft_size=0.06)
    stage.lamp("brew", "POINT", BREW + Vector((0, -0.02, 0.32)), 62, shadow_soft_size=0.20)
    for at in CANDLES:
        stage.lamp("lamp", "POINT", at + Vector((0, -0.03, 0.27)), 24, shadow_soft_size=0.03)
    stage.lamp("lamp", "POINT", (0.62, 6.0, 1.95), 12, shadow_soft_size=0.25)            # what the hall throws back into her face
    if hour == "dusk":                                                                   # what the great book's pages throw back into his face
        stage.lamp("lamp", "POINT", (0.30, 5.55, 1.30), 9, shadow_soft_size=0.25)
    for hole in NICHES:
        u = (hole[0] + hole[2]) / 2
        a, b = on_wall(u, 1.5, 0.55), on_wall(u, 1.5, -0.3)
        stage.lamp("flasks", "AREA", a, 34, b, shape="RECTANGLE", size=1.3, size_y=1.6)
        stage.lamp("flasks", "AREA", on_wall(u, 1.6, 0.10), 26, on_wall(u, 0.6, 2.4), shape="RECTANGLE", size=1.2, size_y=1.4)
    stage.lamp("fill", "AREA", (-0.6, 0.9, 2.6), 330, (-0.2, 8.0, 1.3), shape="RECTANGLE", size=4.0, size_y=2.0)


def build(region="oak", people=True, hour="night"):
    room = Room(region)
    lit, shade, mark, mark_shade = STONE[region]
    add("ashlar", lit, shade, kind="stone", mark=mark, mark_shade=mark_shade, strength=0.7, other=OTHER.get(region))
    add("round-joint", mixed(lit, shade, 0.50), mixed(shade, "#241a30", 0.18))
    pale, dark, gold = FLOOR[region]
    for name, (a, b), deeper in (("flag-pale", pale, 0.0), ("flag-dark", dark, 0.0), ("flag-dark-deep", dark, 0.30), ("flag-gold", gold, 0.0),
            ("flag-gold-dark", gold, 0.30)):
        a, b = mixed(a, b, deeper), mixed(b, "#241a30", deeper * 0.4)
        add(name, a, b, kind="stone", mark=mixed(a, b, 0.16), mark_shade=mixed(b, "#241a30", 0.10), strength=0.6)
    a, b = (mixed(x, y, 0.28) for x, y in zip(pale, dark))
    add("flag-mid", a, b, kind="stone", mark=mixed(a, b, 0.16), mark_shade=mixed(b, "#241a30", 0.10), strength=0.6)
    add("night-ground", "#31457f", "#202a57")
    add("star", "#ffdf8c", "#d9a95e")
    add("dark-oak", "#6f4a3a", "#3f282c", kind="wood", mark="#5f3e32", mark_shade="#342126", strength=0.7)
    add("shop-paint", "#3f6a72", "#27405a", kind="wood", mark="#375e66", mark_shade="#213750", strength=0.6)
    add("fresh", "#8fbf52", "#4d7f4c")
    del country.panes[:]
    shell(room)
    window(room)
    for side in (-1, 1):
        niche(room, side)
        blind(room, side)
    cauldron(room, hour)
    hung(room)
    counter(room, hour)
    floor_things(room)
    outside(room)
    if people:
        import laboratory_people
        laboratory_people.build(room, hour)
    lights(hour)
    return room


def facts(hour="night"):
    """What the painter must know of the room's shape (README.md)."""
    x0, z0, x1, spring, rise = WINDOW
    candles = [[at.x, at.y, at.z + 0.23, 0.8] for at in CANDLES]
    shining = [on_wall((h[0] + h[2]) / 2, 1.5, 0.2) for h in NICHES]
    green = lambda power: ["#a8f08a", power]                                                                                             # noqa: E731
    grid = [["#ffe07a", "#ffd060", "#ffe07a"], ["#fff6de", "#9cd8ff", "#fff0c8"], ["#ffc0a8", "#fff6de", "#c0f0b0"],
        ["#fff0c8", "#ffe07a", "#9cd8ff"],
        ["#c0f0b0", "#fff6de", "#ffc0a8"]]
    return {"wall": MIDDLE.y + ROUND + 0.10, "sides": [-4.6, 4.1],
        "openings": [{"rect": [x0 + MIDDLE.x, z0, x1 + MIDDLE.x, spring + rise * 0.76], "sky": 1.15, "air": 1.0,
            "bars": {"x": [1 / 3, 2 / 3], "z": [0.36, 0.70],
            "wide": 0.04}, "stain": grid, "much": 0.45}],
        "suns": {k: list(v) for k, v in SUNS.items()},
        "lights": {"fire": {"at": [[POT.x, POT.y - 0.54, POT.z + 0.20, 1.0]], "size": 0.7, "power": 1.3},
            "lamp": {"at": candles, "size": 0.55, "power": 1.6},
            "brew": {"at": [[*(BREW + Vector((0, 0, 0.32))), 1.0]], "size": 0.95, "power": 1.5}, "flasks": {"at": [[*p, 1.0] for p in shining],
                "size": 1.0, "power": 1.1}},
        "halos": [[*c[:3], 0.6, 0.8, "#ffb85c"] for c in candles] + [[*(BREW + Vector((0, -0.2, 0.05))), 1.9, 0.75, "#8ff070"],
            [POT.x, POT.y - 0.54, POT.z + 0.18, 1.2, 0.8, "#ff9a45"]] + [[*p, 1.9, 0.30, "#a9b4ff"] for p in shining],
        "steam": [{"at": [BREW.x - 0.03, BREW.y, BREW.z + 0.06], "high": 185, "wide": 21, "turn": 0.6, "much": 0.50, "tint": "#f3f8df",
            "night": "#a6ee92", "glow": 1.25}],
        "motes": [[POT.x, POT.y - 0.52, POT.z + 0.16, 34, 60, 20, None], [BREW.x, BREW.y - 0.1, BREW.z + 0.05, 38, 190, 30,
            "#a8ff86"]], "dust": [420, 60, 1000, 720],
        "hours": {"day": {"light": {"brew": green(0.18), "flasks": ["#fff0d0", 0.30]}},
            "dusk": {"light": {"brew": green(0.36), "flasks": ["#ffd0b8", 0.34]}, "out": {"from": [-0.62, -0.42, 0.50]}},
            "night": {"light": {"brew": green(0.95), "flasks": ["#b8c4ff", 0.80]}, "floor": 0.80, "air": ["#a9c0ff", 0.30],
                "out": {"shade": ["#5568b8", 0.46], "light": ["#8fa9ea", 0.62]}}},
        "moon": [712, 128, 12.0], "stars": [560, 20, 750, 200], "clouds": [[590, 120, 40, 1],
            [700, 150, 46, 2]], "panes": [list(p) for p in country.panes]}
