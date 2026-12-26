# The town's Apothecary (GM6 step C2; the old room `apothecaryShop`, Docs/Game/Survey/towns-trade.md, 8.2, was a placeholder: plaster, a window, a
# shelf of glowing bottles, hanging herbs, a lantern, a small cauldron with green brew, a counter with a candle). Kept from it: what stands
# there and about where. "Potions and poisons": the flasks on the shelves, the cauldron, its fire and its brew are the things family's own
# (goods.py), the same that the window's rows and its Brewing page show.
#
# Another plan than the other rooms': a round-headed window with leaded panes over the herb garden, and before it, on a round hearth of brick,
# the cauldron, so that its steam stands in the light. To the left a niche full of flasks in a wall that stands forward; to the right the
# chest of small drawers with the still, the hourglass and the jars. By night the brew lights the room from below, green against the candles.
import math

from mathutils import Matrix, Vector

import country
import goods
import stage
import things
import wares
from kit import Shape, X, Y, Z, block, chain, ellipsoid, lathe, place, rounded, stone, sweep, timber, tube
from room import Room
from stage import spot
from tones import M, add, mixed

WALL, LEFT, RIGHT, CEILING = 7.60, -3.10, 2.60, 2.64
FORWARD, EDGE = 6.42, -1.50                                       # the wall with the niche: how near it stands, where it ends
NICHE = (-2.86, 0.42, -1.74, 1.80)                                # x0, z0, x1, and where its round head begins
BOARDS = (0.80, 1.16, 1.50, 1.84)
WINDOW = (-1.36, 0.98, -0.04, 1.76)                               # the same
POT = Vector((-0.50, 5.95, 0.50))                                 # the cauldron's foot on its hearth
UNIT = 0.27                                                       # a unit of the cauldron's model in metres
BREW = POT + Vector((0, 0, 1.56 * UNIT))
LAMP = Vector((1.19, 5.90, 2.33))
CHEST = (0.50, 2.52)
TOP = 0.96                                                        # the chest's worktop
CANDLES = (Vector((1.13, 7.24, TOP)), Vector((1.50, 4.50, 0.80)))
GREEN = "#7fd45a"

LIME = {"oak": ("#dfe2c0", "#8f9c90", "#cfd3ad", "#828f86"), "sandstone": ("#f3e4bd", "#b39a82", "#e8d4a5", "#a58c76"),
    "granite": ("#d3dcd8", "#85909f", "#c0cac8", "#778292"), "basalt": ("#ad9d96", "#766674", "#9d8d88", "#695968")}
TILES = {"oak": (("#c67c55", "#7d4540"), ("#ecdcb8", "#a08c86")), "sandstone": (("#4f9a94", "#345f6c"), ("#f5e6c0", "#b39a86")),
         "granite": (("#6f7f99", "#434c69"), ("#d9d9d2", "#8f8d9c")), "basalt": (("#7d3f3c", "#4c2a34"), ("#847b87", "#524a5d"))}


def back(x, z, out):
    return Vector((x, WALL - out, z))


def near(x, z, out):
    return Vector((x, FORWARD - out, z))


def head(x0, x1, spring, seg=26, more=0.0):
    """A round head's points from the left spring over the top to the right one."""
    r, c = (x1 - x0) / 2, (x0 + x1) / 2
    return [(c - (r + more) * math.cos(math.pi * k / seg), spring + (r + more) * math.sin(math.pi * k / seg)) for k in range(seg + 1)]


def arched(room, name, at, rect, hole, mat, deep):
    """A wall over `rect` with one round-headed opening, and the opening's reveal, `deep`."""
    s = Shape(name)
    x0, z0, x1, z1 = rect
    a, low, b, spring = hole
    over = head(a, b, spring)
    s.part(0.0)
    quad = lambda *corners: s.face(s.add([at(x, z, 0) for x, z in corners]), mat)                                                      # noqa: E731
    steps = lambda p, q: [p + (q - p) * i / max(1, round((q - p) / 0.55)) for i in range(max(1, round((q - p) / 0.55)) + 1)]              # noqa: E731
    for p, q in ((x0, a), (b, x1)):
        if q - p > 1e-4:
            for u, v in zip(steps(p, q), steps(p, q)[1:]):
                quad((u, z0), (v, z0), (v, z1), (u, z1))
    if low > z0:
        quad((a, z0), (b, z0), (b, low), (a, low))
    for (u, zu), (v, zv) in zip(over, over[1:]):
        quad((u, zu), (v, zv), (v, z1), (u, z1))
    line = [(a, low)] + over + [(b, low)]
    for (u, zu), (v, zv) in zip(line, line[1:] + line[:1]):
        s.part(-0.03, smooth=False, line=False)
        s.face(s.add([at(u, zu, 0), at(v, zv, 0), at(v, zv, -deep), at(u, zu, -deep)]), mat)
    return room.put(s)


def surround(room, name, at, hole, mat, wide=0.125, depth=0.026, seed=0):
    """Dressed stones round a round-headed opening: the jambs' long and short, the head's wedges with a keystone."""
    s = Shape(name, seed)
    x0, z0, x1, spring = hole
    n = max(3, round((spring - z0) / 0.17))
    for side, edge in ((-1, x0), (1, x1)):
        for i in range(n):
            a, b = z0 + (spring - z0) * i / n, z0 + (spring - z0) * (i + 1) / n
            w = wide * (1.35 if i % 2 else 0.95)
            u, v = sorted((edge, edge + side * w))
            stone(s, rounded([(u + 0.004, a + 0.004), (v - 0.004, a + 0.004), (v - 0.004, b - 0.004), (u + 0.004, b - 0.004)], 0.0, 0.016, 2), at,
                depth, mat, vary=0.10, tilt=0.004)
    c, r = (x0 + x1) / 2, (x1 - x0) / 2
    count = 11
    for i in range(count):
        key = i == count // 2
        a, b = (math.pi * (i + e) / count for e in (0.03, 0.97))
        far = r + wide * (1.45 if key else 1.0)
        outline = [(c - r * math.cos(a), spring + r * math.sin(a)), (c - far * math.cos(a), spring + far * math.sin(a)),
                   (c - far * math.cos((a + b) / 2), spring + far * math.sin((a + b) / 2)), (c - far * math.cos(b), spring + far * math.sin(b)),
                   (c - r * math.cos(b), spring + r * math.sin(b)), (c - r * math.cos((a + b) / 2), spring + r * math.sin((a + b) / 2))]
        stone(s, rounded(outline, 0.0, 0.014, 2), at, depth * (1.5 if key else 1.0), mat, vary=0.10, tilt=0.004)
    return room.put(s)


def shell(room):
    lime = M["lime"]
    arched(room, "wall-back", back, (EDGE - 0.02, -0.1, RIGHT + 0.05, 2.9), WINDOW, lime, 0.30)
    arched(room, "wall-near", near, (LEFT - 0.05, -0.1, EDGE, 2.9), NICHE, lime, 0.30)
    room.backing("wall-turn", lambda y, z, out: Vector((EDGE + out, y, z)), (FORWARD, 0, WALL, 2.9), [], lime)
    room.backing("wall-left", lambda y, z, out: Vector((LEFT + out, y, z)), (-1.0, 0, FORWARD, 2.9), [], lime)
    room.backing("wall-right", lambda y, z, out: Vector((RIGHT - out, y, z)), (-1.0, 0, WALL, 2.9), [], lime)
    room.dark(LEFT - 0.05, RIGHT + 0.05, -1.0, WALL + 0.40, 2.9)
    surround(room, "window-stones", back, WINDOW, M.stone, 0.13, 0.030, 3)
    surround(room, "niche-stones", near, NICHE, M.stone, 0.12, 0.026, 4)
    # Timber: a post at every corner, a rail along the foot, the beams overhead.
    s = Shape("frame", 1)
    timber(s, (EDGE + 0.01, FORWARD - 0.02, 0), (EDGE + 0.01, FORWARD - 0.02, 2.6), 0.15, 0.15, up=Y, mat=M.beam, vary=0.03)
    for x in (0.24, RIGHT - 0.05):
        timber(s, (x, WALL - 0.02, 0), (x, WALL - 0.02, 2.6), 0.15, 0.10, up=Y, mat=M.beam, vary=0.03)
    timber(s, (LEFT, FORWARD - 0.03, 2.52), (EDGE + 0.08, FORWARD - 0.03, 2.52), 0.12, 0.19, mat=M.beam, vary=0.0)
    timber(s, (EDGE, WALL - 0.03, 2.54), (RIGHT, WALL - 0.03, 2.54), 0.12, 0.18, mat=M.beam, vary=0.0)
    timber(s, (EDGE, WALL - 0.02, 0.08), (RIGHT, WALL - 0.02, 0.08), 0.05, 0.16, mat=M.beam, vary=0.0)
    timber(s, (LEFT, FORWARD - 0.02, 0.08), (EDGE, FORWARD - 0.02, 0.08), 0.05, 0.16, mat=M.beam, vary=0.0)
    timber(s, (RIGHT - 0.02, 2.0, 0.08), (RIGHT - 0.02, WALL, 0.08), 0.05, 0.16, mat=M.beam, vary=0.0)
    timber(s, (LEFT, 6.05, 2.55), (RIGHT, 6.05, 2.55), 0.19, 0.20, mat=M.beam, bevel=0.025, wobble=0.012, vary=0.0)
    room.put(s)
    room.joists(LEFT + 0.1, RIGHT, 2.5, WALL, CEILING + 0.03, wide=0.12, high=0.13, apart=0.70)
    # The floor: tiles by turns red and pale, laid cornerwise, their edges worn.
    s = Shape("grout")
    s.part(0.0)
    s.face(s.add([(LEFT, -1.0, -0.012), (RIGHT, -1.0, -0.012), (RIGHT, WALL, -0.012), (LEFT, WALL, -0.012)]), M.mortar)
    room.put(s)
    s = Shape("tiles", 5)
    size = 0.40
    half = size / math.sqrt(2)
    for i in range(-16, 17):
        for j in range(0, 36):
            for k, shift in ((0, 0.0), (1, half)):
                x, y = 2 * half * i + shift, 2 * half * j + shift - 0.6
                if not (LEFT - half < x < RIGHT + half and 2.2 < y < WALL + half):
                    continue
                q = half - 0.006
                tint = s.r(0.10)
                s.part(tint, smooth=False)
                low = s.add([(x, y - q, -0.012), (x + q, y, -0.012), (x, y + q, -0.012), (x - q, y, -0.012)])
                e, z = q - 0.012, 0.002 + s.r(0.0022)
                top = s.add([(x, y - e, z), (x + e, y, z + s.r(0.0015)), (x, y + e, z), (x - e, y, z + s.r(0.0015))])
                s.bridge(low, top, M["tile-red"] if k else M["tile-pale"])
                s.face(top, M["tile-red"] if k else M["tile-pale"])
    room.put(s)


def window(room):
    """Two lights and a round head in a frame of oak, leaded in lozenges; in the head a ring of coloured panes about a leaf."""
    x0, z0, x1, spring = WINDOW
    c, r = (x0 + x1) / 2, (x1 - x0) / 2
    y = WALL + 0.16
    s = Shape("window-frame", 1)
    edge = [Vector((x, y, z)) for x, z in [(x0, z0), (x0, (z0 + spring) / 2)] + head(x0, x1, spring, 34) + [(x1, (z0 + spring) / 2), (x1, z0)]]
    s.part(0.0)
    w, b = 0.035, 0.008                                                   # one bent piece: segments laid over each other would fight for the picture
    sweep(s, edge, Y, lambda i: [(w, b - w), (w, w - b), (w - b, w), (b - w, w), (-w, w - b), (-w, b - w), (b - w, -w), (w - b, -w)], mat=M.beam)
    timber(s, (c, y, z0), (c, y, spring), 0.060, 0.060, up=Y, mat=M.beam, bevel=0.008, tint=0.0)
    timber(s, (x0, y, spring), (x1, y, spring), 0.060, 0.055, mat=M.beam, bevel=0.008, tint=0.0)
    timber(s, (x0, y, z0 + 0.02), (x1, y, z0 + 0.02), 0.08, 0.06, mat=M.beam, bevel=0.008, tint=0.0)
    room.put(s)
    s = Shape("sill", 1)
    timber(s, (x0 - 0.18, WALL + 0.02, z0 - 0.022), (x1 + 0.18, WALL + 0.02, z0 - 0.022), 0.46, 0.050, mat=M.wood, bevel=0.012, tint=0.0)
    room.put(s)
    inside = lambda x, z: x0 < x < x1 and z0 < z and (z < spring or math.hypot(x - c, z - spring) < r)                                    # noqa: E731
    s = Shape("lead", 1)
    lead = add("lead", "#5b5f6c", "#343747")
    for way in (1, -1):
        for i in range(-9, 26):
            start = x0 + 0.155 * i if way > 0 else x1 - 0.155 * i
            line = [(start + way * 0.70 * (z - z0), z) for z in (z0 + 1.5 * k / 160 for k in range(161))]
            runs = [[]]                                                   # the lozenges stop at the ring of coloured panes
            for p in line:
                if inside(*p) and (p[1] < spring or math.hypot(p[0] - c, p[1] - spring) > 0.362):
                    runs[-1].append(p)
                elif runs[-1]:
                    runs.append([])
            for kept in runs:
                if len(kept) > 3:
                    tube(s, [(kept[0][0], y, kept[0][1]), (kept[-1][0], y, kept[-1][1])], 0.0046, 5, lead, 2, tint=0.0)
    for radius in (0.36, 0.215):
        tube(s, [(c - radius * math.cos(math.pi * k / 24), y, spring + radius * math.sin(math.pi * k / 24)) for k in range(25)], 0.0065, 6, lead, 30,
            tint=0.0)
    count = 7
    for k in range(count + 1):
        a = math.pi * k / count
        tube(s, [(c - 0.215 * math.cos(a), y, spring + 0.215 * math.sin(a)), (c - 0.36 * math.cos(a), y, spring + 0.36 * math.sin(a))], 0.0055, 6,
            lead, 2, tint=0.0)
    room.put(s, ink=False)
    # The coloured glass: out of doors as the painter sees it, so that it shines with the sky of its hour.
    s = Shape("stained", 1)
    toward = Vector((-0.62, -0.42, 0.66)).normalized()
    colours = [add("pane-honey", "#ffd45e", "#e0a23c", figure=0.5), add("pane-green", "#7fce6c", "#4c9a5c", figure=0.5),
        add("pane-rose", "#f0836a", "#c4505c", figure=0.5)]
    pale = add("pane-pale", "#e9f6cf", "#bfdcae", figure=0.5)

    def pane(points, mat):
        s.part(0.0, line=False)
        ids = s.add([Vector((x, y + 0.010, z)) for x, z in points])
        for q in ids:
            s.normals[q] = toward
        s.face(ids, mat)
    for k in range(count):
        a, b = math.pi * (k + 0.03) / count, math.pi * (k + 0.97) / count
        ring = [(c - q * math.cos(t), spring + q * math.sin(t)) for q, ts in ((0.215, (a, (a + b) / 2, b)), (0.36, (b, (a + b) / 2, a))) for t in ts]
        pane(ring, colours[(0, 1, 2, 0, 2, 1, 0)[k]])
    pane([(c - 0.215 * math.cos(math.pi * k / 16), spring + 0.012 + 0.205 * math.sin(math.pi * k / 16)) for k in range(17)], pale)
    leaf = [(0.0, 0.030), (0.052, 0.075), (0.060, 0.120), (0.0, 0.185), (-0.060, 0.120), (-0.052, 0.075)]
    s.part(0.0, line=False)
    ids = s.add([Vector((c + x, y + 0.006, spring + z)) for x, z in leaf])
    for q in ids:
        s.normals[q] = toward
    s.face(ids, colours[1])
    room.put(s, shadow=False, ink=False)
    # On the sill, against the light: herbs in pots, and three flasks that catch it.
    put = lambda shape, x, y_=WALL + 0.015, turn=0.0, **k: room.put(shape, place(x, y_, z0 + 0.003, turn=turn), **k)                     # noqa: E731
    put(wares.plant(0.36, 0.20, 3, "stem", 0.072, ("herb", M["fresh"]), add("lavender", "#a987d6", "#6a4f9c")), x0 + 0.17)
    put(wares.plant(0.25, 0.17, 6, "leafy", 0.070, (M["fresh"], "herb"), M.red), x1 - 0.16)
    put(wares.plant(0.24, 0.16, 9, "fern", 0.062, (M["fresh"], M["fresh"])), x0 + 0.42, WALL + 0.03)
    for name, x, high in (("swiftwind-draught", c + 0.17, 0.20), ("elixir-of-kinship", c + 0.31, 0.17)):
        goods.put(room, goods.good("flasks", name), x, WALL + 0.02, z0 + 0.003, high, 8)


def niche(room):
    """The flasks: four boards of them, each the model its row in the shop shows, poisons at the top where no child reaches."""
    x0, z0, x1, spring = NICHE
    c, r = (x0 + x1) / 2, (x1 - x0) / 2
    s = Shape("niche-back", 1)
    n = 7
    for i in range(n):
        x = x0 + (x1 - x0) * (i + 0.5) / n
        up = spring + math.sqrt(max(0.0, r * r - max(0.0, abs(x - c) - (x1 - x0) / n / 2) ** 2)) + 0.03
        timber(s, (x, FORWARD + 0.295, z0), (x, FORWARD + 0.295, up), (x1 - x0) / n - 0.005, 0.02, up=Y, mat=M.paint, bevel=0.003, vary=0.07)
    s.part(-0.10, line=False)                                             # behind the joints: no daylight between two boards
    s.face(s.add([(x0 - 0.05, FORWARD + 0.312, z0 - 0.05), (x1 + 0.05, FORWARD + 0.312, z0 - 0.05), (x1 + 0.05, FORWARD + 0.312, spring + r + 0.05),
        (x0 - 0.05, FORWARD + 0.312, spring + r + 0.05)]), M.paint)
    room.put(s)
    s = Shape("niche-boards", 1)
    for z in (z0 + 0.016,) + BOARDS:
        half = r if z < spring else math.sqrt(r * r - (z - spring) ** 2)
        timber(s, (c - half - 0.01, FORWARD + 0.135, z - 0.016), (c + half + 0.01, FORWARD + 0.135, z - 0.016), 0.31, 0.032, mat=M.wood, bevel=0.006,
            vary=0.05, wobble=0.002)
    room.put(s)
    rows = {BOARDS[3]: (["deathcap-essence", "hexing-vial", "phoenix-tonic", "viper-flask", "mindrot-toxin"], 0.235, 0.80),
            BOARDS[2]: (["arcane-draught", "tidal-ward", "potion-of-greater-health", "elixir-of-ascendance", "potion-of-greater-mana",
                "prismatic-ward"], 0.245, 1.02),
            BOARDS[1]: (["storm-ward", "potion-of-health", "manaflow-tonic", "emberward-tonic", "draught-of-haste", "potion-of-mana",
                "archmages-elixir"], 0.235, 1.02),
            BOARDS[0]: (["potion-of-lesser-health", "potion-of-lesser-mana", "antidote", "potion-of-lesser-health", "potion-of-lesser-mana",
                "draught-of-vigor"], 0.225, 1.0)}
    for z, (names, high, spread) in rows.items():
        for i, name in enumerate(names):
            x = c + (i - (len(names) - 1) / 2) * spread * (x1 - x0) / len(names)
            near_ = FORWARD + (0.10 if i % 2 else 0.16)
            goods.put(room, goods.good("flasks", name, 1.25), x, near_, z,
                high * (1.10 if i == len(names) // 2 and z == BOARDS[3] else 0.94 + 0.06 * (i % 2)), 10 - 4 * i)
    # Below: big jars of what the brews are made from.
    for i, (colour, lumps) in enumerate(((("#7f9a4e", "#46603f"), 0), (("#b3402f", "#6d2632"), 16), (("#c9a24a", "#80583c"), 0),
            (("#6b5a8c", "#3b3259"), 14))):
        room.put(wares.jar(0.27, 0.105, colour, 0.74, "cork" if i % 2 else "cloth", lumps, i),
            place(x0 + 0.17 + 0.26 * i, FORWARD + 0.13, z0 + 0.034))


def hearth(room):
    """The round hearth of brick, its slab, and on it the cauldron with everything about it."""
    r = 0.49
    s = Shape("hearth-core", 1)
    lathe(s, [(r - 0.012, 0.0), (r - 0.012, POT.z - 0.05)], place(POT.x, POT.y, 0), 48, M.mortar, tint=0.0)
    room.put(s)

    def on(u, v, out):
        a = u / r - math.pi / 2
        return Vector((POT.x + (r + out) * math.cos(a), POT.y + (r + out) * math.sin(a), v))
    s = Shape("hearth-bricks", 2)
    for row in range(6):
        z = 0.012 + 0.0715 * row
        n = 15
        for i in range(n):
            u = 2 * math.pi * r * (i + 0.5 * (row % 2)) / n
            long_ = 2 * math.pi * r / n
            q = 0.005
            points = [(u + q, z + q), (u + long_ * 0.5, z + q), (u + long_ - q, z + q), (u + long_ - q, z + 0.0715 - q),
                (u + long_ * 0.5, z + 0.0715 - q), (u + q, z + 0.0715 - q)]
            stone(s, rounded(points, 0.0, 0.006, 1), on, 0.018 * s.rng.uniform(0.8, 1.2), M.brick, vary=0.20, bulge=0.0, tilt=0.002)
    room.put(s)
    s = Shape("hearth-slab", 1)
    lathe(s, [(r + 0.045, POT.z - 0.058), (r + 0.060, POT.z - 0.050), (r + 0.060, POT.z - 0.014), (r + 0.044, POT.z), (0.0, POT.z + 0.001)],
        place(POT.x, POT.y, 0), 56, M.stone, tint=0.05)
    room.put(s)
    here = Matrix.Translation(POT) @ Matrix.Scale(UNIT / 0.05, 4)

    def part(name, matrix=None, make=None, glow=1.0, **more):
        thing = goods.good("fixtures", name, glow, make)
        room.put(thing.shape(here @ (matrix or Matrix.Identity(4))), **more)

    def green(kind):
        def make(module):
            made = getattr(module, kind)()
            module.brew_tones(made, GREEN, 0.80)
            made.name = kind + "-green"
            return made
        return make
    part("cauldron", make=lambda module: module.cauldron(), shadow=True)
    part("cauldron-fire", make=lambda module: module.cauldron_fire(), glow=1.2, shadow=False)
    part("cauldron-brew/green", make=green("cauldron_brew"), shadow=False)
    for x, y, size in ((-0.42, -0.30, 0.95), (-0.12, -0.52, 0.62), (0.22, -0.36, 0.80), (-0.60, 0.05, 0.55), (0.02, 0.10, 0.70), (0.50, -0.10, 0.50)):
        part("cauldron-bubble/green", Matrix.Translation((x * 0.05, y * 0.05, 1.56 * 0.05)) @ Matrix.Scale(size * 0.62, 4),
            make=green("cauldron_bubble"), shadow=False)
    # Wood for it beside the hearth.
    s = Shape("hearth-wood", 2)
    at = POT + Vector((-0.80, -0.16, -POT.z))
    for i in range(6):
        s.take(things.log(0.42, 0.050, i), place(at.x + 0.015 * i, at.y + 0.10 * ((i % 3) - 1) + 0.05 * (i // 3), 0.050 + 0.088 * (i // 3),
            turn=8 - 6 * (i % 3), roll=i * 40))
    room.put(s)


def chest(room):
    """The chest of small drawers along the wall, its worktop with the still, and two boards of jars and books over it."""
    x0, x1 = CHEST
    wares.drawers(room, x0, x1, 0.08, TOP - 0.05, WALL - 0.03, 0.44, 8, 4)
    s = Shape("worktop", 1)
    timber(s, (x0 - 0.05, WALL - 0.27, TOP - 0.025), (x1 + 0.05, WALL - 0.27, TOP - 0.025), 0.54, 0.050, mat=M.wood, bevel=0.012, tint=0.0)
    room.put(s)
    y = WALL - 0.26
    put = lambda shape, x, y_=y, turn=0.0, z=TOP, **k: room.put(shape, place(x, y_, z, turn=turn), **k)                                  # noqa: E731
    wares.still(room, (0.70, y + 0.02, TOP), 4, ("#8fe06a", "#4a9a5c"), 0.94)
    put(wares.hourglass(0.25), 1.30, y + 0.06)
    put(wares.jar(0.21, 0.066, ("#d8a53c", "#8f5f33"), 0.7, "cork", 0, 4), 1.46, y + 0.02)
    put(wares.scales(0.34), 1.74, y + 0.02, 10)
    put(wares.book(0.21, 0.045, 0.15, 2, 2), 2.10, y, 90)
    put(wares.jar(0.26, 0.085, ("#5f8f5a", "#38604c"), 0.8, "cloth", 0, 6), 2.14, y + 0.06)
    put(wares.crock(0.23, 0.095, M.glaze, None), 2.36, y + 0.04)
    # Over it.
    bays = wares.shelves(room, x0 + 0.06, x1 - 0.04, 1.50, (1.516, 1.85, 2.19), WALL - 0.02, 0.24, 4, M.paint, crown=0.04)
    face = WALL - 0.13
    a, b, c, d = [sum(bay) / 2 for bay in bays]
    low, high, top = 1.516, 1.85, 2.19 + 0.066
    at = lambda shape, x, z, y_=face, turn=0.0: room.put(shape, place(x, y_, z, turn=turn))                                               # noqa: E731
    for i, (dx, colour) in enumerate(((-0.155, ("#c9794f", "#7d443a")), (0.0, ("#7f9a4e", "#46603f")), (0.155, ("#e2c25a", "#96703c")))):
        at(wares.jar(0.225, 0.064, colour, 0.74, ("cork", "cloth", "tin")[i], 12 if i == 0 else 0, i), a + dx, low)
    at(wares.books(0.40, 5, True, 0.22), b - 0.01, low, face + 0.02)
    for i, x in enumerate((-0.15, 0.0, 0.15)):
        at(wares.crock(0.20, 0.066, add("majolica", "#f1ead8", "#b3a6ae"), add("cobalt", "#4a6a9c", "#2c4070"), True, i), c + x, low)
    at(wares.jar(0.24, 0.070, ("#8c3b6a", "#542650"), 0.7, "cork", 10, 9), d - 0.13, low)
    at(wares.jar(0.19, 0.075, ("#e9e2cf", "#a99fb0"), 0.7, "tin", 8, 8), d + 0.06, low)
    for i, name in enumerate(("clarity-draught", "stoneskin-potion", "panacea")):
        goods.put(room, goods.good("flasks", name), a - 0.15 + 0.15 * i, face - 0.02, high, 0.20, 8)
    for i, x in enumerate((-0.14, 0.02, 0.16)):
        at(wares.crock(0.21 - 0.02 * (i % 2), 0.068, M["majolica"], M["cobalt"], True, i + 4), b + x, high)
    at(wares.books(0.30, 9, False, 0.21), c - 0.05, high, face + 0.02)
    at(wares.jar(0.16, 0.052, ("#6aa84c", "#3a6748"), 0.7, "cork", 0, 11), c + 0.17, high)
    for i, (dx, colour) in enumerate(((-0.13, ("#a8413c", "#642638")), (0.05, ("#cdb26a", "#87653f")))):
        at(wares.jar(0.22, 0.070, colour, 0.76, ("tin", "cork")[i], 14 * i, i + 20), d + dx, high)
    at(things.basket(0.13, 0.11), a + 0.02, top, face - 0.02)
    at(things.jug(0.24, 2), b + 0.04, top)
    s = Shape("scrolls", 1)
    for i in range(5):
        s.take(wares.scroll(0.34, 0.024, i, i), place(0.02 * (i % 2), -0.05 + 0.052 * (i % 3), 0.026 + 0.045 * (i // 3), turn=4 * (i - 2)))
    at(s, c, top)
    at(things.pot(0.10, 0.16, 5, M.copper, True), d, top)


def hung(room, hour):
    """Bunches drying on a pole under the beam, each its own plant, and the lantern among them."""
    y, z = 5.98, 2.40
    s = Shape("pole", 1)
    tube(s, [(-1.42, y, z), (0.4, y, z - 0.012), (2.50, y, z)], 0.015, 10, M.wood, 16, tint=0.0)
    for x in (-1.30, 0.10, 2.36):
        tube(s, [(x, y + 0.02, 2.50), (x, y, z + 0.016), (x, y - 0.018, z), (x, y, z - 0.016), (x, y + 0.016, z)], 0.0045, 6, M["iron-dark"], 12)
    room.put(s)
    kinds = [(-1.18, "herb", 0.30, 1, 0.090), (-0.97, "herb-dry", 0.26, 4, 0.080), (0.14, "herb", 0.35, 2, 0.095),
        (0.36, "herb-flower", 0.30, 6, 0.080), (0.58, "fresh", 0.36, 3, 0.100),
             (0.82, "herb-dry", 0.33, 8, 0.090), (1.52, "herb", 0.34, 5, 0.095), (1.75, "herb-flower", 0.28, 10, 0.075), (2.17, "fresh", 0.33, 12,
                 0.095)]
    for x, kind, long_, seed, wide in kinds:
        room.put(things.bundle(kind, long_, seed, wide), place(x, y - 0.004, z - 0.015, turn=20 * seed))
    room.put(wares.braid(0.40, 3), place(1.96, y, z - 0.01))
    iron, glass = things.lantern(1.12, 3, hour != "night")                    # by night the fire and the brew are light enough
    glass = things.unlit(glass) if hour == "night" else glass
    room.put(iron, place(LAMP.x, LAMP.y, LAMP.z, turn=14))
    room.put(glass, place(LAMP.x, LAMP.y, LAMP.z, turn=14), shadow=False)
    s = Shape("lamp-chain", 1)
    chain(s, LAMP, LAMP + Vector((0, 0.06, 0.20)), mat=M["iron-dark"])
    room.put(s)


def candle(room, at):
    s = Shape("candlestick", 1)
    lathe(s, [(0.0, 0.0), (0.060, 0.0), (0.064, 0.008), (0.050, 0.014), (0.016, 0.020), (0.012, 0.060), (0.022, 0.068), (0.022, 0.078),
        (0.0, 0.078)], place(*at), 24, M.brass, tint=0.0)
    lathe(s, [(0.0145, 0.076), (0.0145, 0.165), (0.010, 0.170), (0.0, 0.168)], place(*at), 16, M.linen, tint=0.0)
    ellipsoid(s, at + Vector((0.013, -0.006, 0.140)), X * 0.005, Y * 0.005, Z * 0.022, M.linen, 8, 6)
    room.put(s)
    s = Shape("candle-flame", 1)
    for w, h, mat in ((0.0125, 0.060, "flame-mid"), (0.0075, 0.036, "flame-in")):
        lathe(s, [(0.0, 0.172), (w * 0.8, 0.180), (w, 0.190), (w * 0.5, 0.172 + h * 0.65), (0.0, 0.172 + h)], place(*at), 12, M[mat], tint=0.0)
    room.put(s, shadow=False)


def table(room):
    """The work table at the front right: the recipe book lies open, and beside it what the recipe asks for."""
    x0, x1, y0, y1, z = 0.74, 2.10, 3.96, 4.62, 0.80
    s = Shape("table", 1)
    for i in range(3):
        y = y0 + (y1 - y0) * (i + 0.5) / 3
        timber(s, (x0, y, z - 0.025), (x1, y, z - 0.025), (y1 - y0) / 3 - 0.004, 0.050, mat=M.wood, bevel=0.008, vary=0.08)
    for x in (x0 + 0.12, x1 - 0.12):
        for y in (y0 + 0.09, y1 - 0.09):
            timber(s, (x, y, 0), (x, y, z - 0.05), 0.085, 0.085, up=Y, mat=M.beam, bevel=0.010, vary=0.04)
    timber(s, (x0 + 0.05, y0 + 0.07, z - 0.10), (x1 - 0.05, y0 + 0.07, z - 0.10), 0.03, 0.10, mat=M.beam, bevel=0.006, vary=0.0)
    timber(s, (x0 + 0.12, y0 + 0.10, 0.20), (x1 - 0.12, y0 + 0.10, 0.20), 0.05, 0.07, mat=M.beam, bevel=0.008, vary=0.0)
    room.put(s)
    put = lambda shape, x, y, turn=0.0, **k: room.put(shape, place(x, y, z, turn=turn), **k)                                              # noqa: E731
    put(wares.open_book(0.42, 0.29, 4), 1.24, 4.20, -5)
    put(wares.mortar(0.110), 1.66, 4.22, 150)
    goods.put(room, goods.good("ingredients", "redcap-berry"), 0.90, 4.16, z, 0.15, 10)
    goods.put(room, goods.good("ingredients", "old-growth-amber"), 1.03, 4.42, z, 0.12, -12)
    goods.put(room, goods.good("ingredients", "imp-horn"), 1.80, 4.46, z, 0.17, 14)
    goods.put(room, goods.good("ingredients", "meadowmint"), 1.52, 4.06, z, 0.13, -8)
    # Below it: a crate of empty flasks.
    room.put(things.crate(0.46, 0.32, 0.22, 5), place(1.56, 4.26, 0, turn=-5))


def floor_things(room):
    # To the left: carboys in withies, a basket of what came in from the garden, a tall fern.
    at = spot(74, 760, 4.05)
    for dx, dy, size, colour in ((0.0, 0.0, 1.0, ("#8fd07a", "#4a8a5c")), (0.40, 0.30, 0.80, ("#d9a24a", "#8f5f3a"))):
        s = Shape("carboy", 3)
        clear, light = wares.glass()
        base = place(at.x + dx, at.y + dy, 0, size=size)
        first = len(s.v)
        body = [(0.13, 0.02), (0.205, 0.10), (0.215, 0.24), (0.165, 0.38), (0.060, 0.46), (0.046, 0.55), (0.056, 0.565)]
        wares.back_half(s, body, clear)
        lathe(s, [(0.13, 0.025), (0.198, 0.10), (0.208, 0.24), (0.190, 0.31), (0.0, 0.31)], None, 34, add("carboy-" + colour[0], *colour, glow=0.35),
            tint=0.0)
        wares.glint(s, body[1:5], light)
        lathe(s, [(0.040, 0.545), (0.047, 0.61), (0.0, 0.612)], None, 16, M.cut, tint=0.0)
        for row in range(5):                                              # the withies about its belly
            zr = 0.03 + 0.036 * row
            rr = 0.150 + 0.066 * min(1.0, (row + 0.6) / 3.0)
            tube(s, [((rr + 0.010 + 0.008 * (-1) ** (k + row)) * math.cos(2 * math.pi * k / 26),
                (rr + 0.010 + 0.008 * (-1) ** (k + row)) * math.sin(2 * math.pi * k / 26), zr) for k in range(27)],
                0.0165, 7, M.straw if row % 2 else M["straw-old"], 78)
        for side in (-1, 1):
            tube(s, [(side * 0.215, -0.03, 0.17), (side * 0.262, 0, 0.25), (side * 0.215, 0.03, 0.17)], 0.011, 7, M["straw-old"], 14)
        s.moved(base, first)
        room.put(s)
    at = spot(310, 800, 3.95)
    s = Shape("herb-basket", 4)
    for r in range(6):
        k = 0.80 + 0.20 * (r / 5) ** 0.8
        tube(s, [((0.215 * k + 0.007 * (-1) ** (i + r)) * math.cos(2 * math.pi * i / 28),
            (0.215 * k + 0.007 * (-1) ** (i + r)) * math.sin(2 * math.pi * i / 28), 0.020 + 0.036 * r) for i in range(29)],
            0.019, 7, M.straw if r % 2 else M["straw-old"], 84)
    lathe(s, [(0.0, 0.17), (0.20, 0.18)], None, 24, M["herb"], tint=-0.3)
    for i in range(46):
        a, q = 2.399 * i, 0.17 * math.sqrt((i + 0.5) / 46)
        root = Vector((q * math.cos(a), q * math.sin(a), 0.19))
        wares.leaf(s, root, Vector((math.cos(a) * (0.4 + 3 * q), math.sin(a) * (0.4 + 3 * q), 1.1 - 2.5 * q)), 0.10 + 0.05 * ((i * 0.618) % 1),
            M["fresh"] if i % 3 else M["herb"], 0.62)
        if i % 7 == 0:
            wares.bloom(s, root + Vector((0, -0.02, 0.085)), 0.026, M["lavender"])
    room.put(s, place(at.x, at.y, 0))
    at = spot(560, 792, 3.95)
    s = Shape("trug", 2)                                                  # a low trug with berries and roots, a knife across it
    block(s, (0, 0, 0.055), (0.44, 0.26, 0.11), mat=M.wood, bevel=0.02, tint=0.05)
    block(s, (0, 0, 0.105), (0.40, 0.22, 0.02), mat=M.beam, bevel=0.004, tint=-0.2)
    for i in range(30):
        a, q = 2.399 * i, math.sqrt((i + 0.5) / 30)
        s.part(vary=0.10, smooth=True)
        ellipsoid(s, (-0.09 + 0.085 * q * math.cos(a), 0.085 * q * math.sin(a), 0.125 + 0.030 * (1 - q)), X * 0.019, Y * 0.019, Z * 0.018, M.red, 12,
            8)
    for i in range(5):
        tube(s, [(0.04 + 0.035 * i, -0.075, 0.130), (0.055 + 0.035 * i, 0.0, 0.142), (0.05 + 0.035 * i, 0.085, 0.132)],
            lambda t: 0.017 * (1 - 0.65 * t), 10, M["cut"], 12, vary=0.1)
    room.put(s, place(at.x, at.y, 0, turn=16))
    # At the right wall: the patient's cloak on its peg, his shield and sword under it; he had luck.
    s = Shape("pegs", 1)
    timber(s, (RIGHT - 0.02, 6.30, 1.92), (RIGHT - 0.02, 7.45, 1.92), 0.035, 0.085, mat=M.beam, bevel=0.007, vary=0.0)
    for y in (6.55, 6.95, 7.30):
        tube(s, [(RIGHT - 0.03, y, 1.92), (RIGHT - 0.14, y, 1.95)], 0.011, 8, M.wood, 4)
    room.put(s)
    s = Shape("cloak", 1)
    wine, fold, hem = add("cloak-wine", "#9c4552", "#5b2840"), add("cloak-fold", "#743041", "#451f35"), add("cloak-hem", "#d8a549", "#8a5c45")
    rows, count = [], 64
    pleat = lambda u, t: math.cos(17 * u + 0.9 * math.sin(2.1 * u) + 0.5 * t)                                 # noqa: E731
    for i in range(23):
        t = i / 22
        row = []
        for k in range(count + 1):                                        # gathered at the peg, falling apart into pleats
            u = k / count * 2 - 1
            wide = 0.045 + 0.17 * min(1.0, t * 1.9) ** 0.7 + 0.085 * t
            out = 0.055 + 0.075 * (1 - u * u) + (0.010 + 0.042 * t ** 0.6) * pleat(u, t)
            low = 0.93 * t + 0.10 * u * u * (1 - t) + 0.012 * pleat(u, 1) * t
            row.append(Vector((RIGHT - out, 6.95 + u * wide + 0.012 * t * math.sin(17 * u), 1.93 - low)))
        rows.append(s.add(row))
    s.part(0.0, smooth=True)
    for i, (a, b) in enumerate(zip(rows, rows[1:])):
        for k in range(count):
            u, t = (k + 0.5) / count * 2 - 1, (i + 0.5) / 22
            deep = pleat(u, t) < -0.86 + 0.75 * min(1.0, max(0.0, t - 0.10) * 1.8)
            s.face([a[k], b[k], b[k + 1], a[k + 1]], hem if i in (19, 20) else fold if deep else wine)
    s.part(0.0, smooth=True)                                              # its hood, fallen forward over the peg
    ellipsoid(s, (RIGHT - 0.150, 6.95, 1.840), X * 0.055, Y * 0.082, Z * 0.105, wine, 22, 14)
    s.part(0.0, smooth=True)
    ellipsoid(s, (RIGHT - 0.182, 6.935, 1.800), X * 0.034, Y * 0.052, Z * 0.062, fold, 20, 12)
    room.put(s)
    room.put(things.round_shield(0.50, 2), Matrix.Translation((RIGHT - 0.12, 6.62, 0.26)) @ Matrix.Rotation(math.radians(78), 4,
        "Z") @ Matrix.Rotation(math.radians(-12), 4, "X"))


def level(x, y):
    """The garden goes up the hill behind the house, so that its beds are seen over the sill."""
    t = min(max((y - 8.0) / 14.5, 0.0), 1.0)
    return -0.15 + 1.32 * t * (1.25 - 0.25 * t) - max(0.0, y - 26) * 0.020


def outside(room):
    t = country.tones()
    country.ground(room, (-16, 7.95, 10, 60), M.meadow, level, 44, 60)
    s = Shape("garden-path", 1)
    rows = [s.add([(x + w, y, level(0, y) + 0.012) for w in (-0.42, 0.42)]) for x,
        y in ((-1.62 - 0.045 * (y - 14) + 0.10 * math.sin(y), y) for y in (12 + 0.5 * i for i in range(24)))]
    s.part(0.0, smooth=True)
    for a, b in zip(rows, rows[1:]):
        s.face([a[0], a[1], b[1], b[0]], M.path)
    room.put(s, ink=False)
    lavender, poppy, daisy = (add("bed-" + n, a, b, figure=0.5) for n, a, b in (("lavender", "#b79be4", "#7b63b4"), ("poppy", "#ee6b4e", "#b03f50"),
        ("daisy", "#fff3cf", "#c9bfd2")))
    beds = [(-4.6, -2.20, 14.9, 16.2, ("light", "deep"), lavender), (-1.25, 0.6, 14.9, 16.2, ("deep", "light"), daisy),
        (-4.9, -2.30, 17.2, 18.6, ("deep", "light"), daisy),
            (-1.35, 0.6, 17.2, 18.6, ("light", "deep"), poppy), (-5.2, -2.40, 19.7, 21.2, ("light", "deep"), poppy), (-1.45, 0.6, 19.7, 21.2,
                ("deep", "light"), lavender)]
    for i, (x0, x1, y0, y1, kinds, bloom) in enumerate(beds):
        z = level(0, (y0 + y1) / 2)
        country.garden_bed(room, x0, x1, y0, y1, i, kinds, 0.30, z, bloom)
        s = Shape("bed-walls", i)                                         # on the slope its boards go down to the ground
        for a, b in (((x0, y0 - 0.02), (x1, y0 - 0.02)), ((x0 - 0.02, y0), (x0 - 0.02, y1)), ((x1 + 0.02, y0), (x1 + 0.02, y1))):
            timber(s, (*a, z - 0.03), (*b, z - 0.03), 0.05, 0.34, mat=M.fence, bevel=0.01, tint=-0.04)
        room.put(s, ink=False)
        if x1 > -2:                                                       # only the beds left of the path show an end
            continue
        s, x = Shape("bed-ends", i), x1 + 0.062                           # turned to the sun, or it would be black among the flowers
        s.part(0.0, smooth=True, line=False)
        ids = s.add([(x, y0 - 0.04, z - 0.20), (x, y1, z - 0.20), (x, y1, z + 0.14), (x, y0 - 0.04, z + 0.14)])
        for q in ids:
            s.normals[q] = Vector((-0.62, -0.42, 0.66)).normalized()
        s.face(ids, add("bed-end", "#a27c57", "#7c5b52", figure=0.5))
        room.put(s, shadow=False, ink=False)
    country.hive(room, (-3.05, 22.3, level(0, 22.3)), 0.62, 1)
    country.fence(room, [(-9.0, 23.4), (-2.05, 23.4)], 0.85, 0.24, level, 1)
    country.fence(room, [(-1.15, 23.4), (5.0, 23.4)], 0.85, 0.24, level, 2)
    country.tree(room, (-0.45, 25.6, level(0, 25.6)), 4.1, 1.55, 3, 1700)
    country.bush(room, (-4.6, 24.6, level(0, 24.6)), (0.9, 0.7, 0.75), 2, 460, t["bloom"])
    country.wood(room, [(-26 + 2.7 * i, 92 + 7 * math.sin(2.1 * i), 0.4) for i in range(11)], 6.0, 2)
    country.hills(room, (("hill", 130, 8.0, 0.05, 2), ("far-hill", 420, 34, 0.015, 3)), (-0.35, 0.15), (-0.13, 0.060))


def way(side, steep):
    """The way a light runs into the room: `side` degrees from straight at the eye toward the left, `steep` degrees down."""
    a, b = math.radians(side), math.radians(steep)
    return Vector((-math.sin(a) * math.cos(b), -math.cos(a) * math.cos(b), -math.sin(b)))


SUNS = {"day": way(-23, 27), "dusk": way(-34, 13), "night": way(-14, 31)}


def lights(hour):
    x0, z0, x1, spring = WINDOW
    c = (x0 + x1) / 2
    stage.lamp("sky", "AREA", (c, WALL + 0.36, (z0 + spring) / 2 + 0.25), 190, (c + 0.5, 4.0, 0.7), shape="RECTANGLE", size=x1 - x0 - 0.1,
        size_y=1.25)
    stage.sun("day", SUNS["day"], 3.2, 0.6)
    stage.sun("dusk", SUNS["dusk"], 3.2, 0.8)
    stage.sun("moon", SUNS["night"], 3.2, 0.6)
    for x, y in ((-0.30, -0.36), (0.02, -0.44), (0.32, -0.34)):
        stage.lamp("fire", "POINT", POT + Vector((x, y, 0.16)), 9, shadow_soft_size=0.06)
    stage.lamp("brew", "POINT", BREW + Vector((0, -0.02, 0.24)), 34, shadow_soft_size=0.16)
    if hour != "night":
        stage.lamp("lamp", "POINT", LAMP + Vector((0, 0, -0.27)), 40, shadow_soft_size=0.05)
    for at in CANDLES:
        stage.lamp("lamp", "POINT", at + Vector((0, -0.03, 0.24)), 12, shadow_soft_size=0.03)
    if hour == "day":
        stage.lamp("lamp", "POINT", (-0.42, 4.90, 1.75), 9, shadow_soft_size=0.25)      # what the lime throws back into her face
    else:
        import apothecary_scenes
        apothecary_scenes.lights(hour)
    stage.lamp("flasks", "AREA", ((NICHE[0] + NICHE[2]) / 2, FORWARD - 0.55, 1.45), 22, ((NICHE[0] + NICHE[2]) / 2, FORWARD + 0.3, 1.45),
        shape="RECTANGLE", size=0.9, size_y=1.2)
    stage.lamp("fill", "AREA", (-1.2, 0.4, 2.4), 250, (-0.2, 7.0, 1.2), shape="RECTANGLE", size=4.2, size_y=1.8)


def build(region="oak", people=True, hour="day"):
    room = Room(region)
    lit, shade, mark, mark_shade = LIME[region]
    add("lime", lit, shade, kind="plaster", mark=mark, mark_shade=mark_shade)
    for name, tones in zip(("tile-red", "tile-pale"), TILES[region]):
        add(name, *tones, kind="stone", mark=mixed(tones[0], tones[1], 0.12), mark_shade=mixed(tones[1], "#241a30", 0.10), strength=0.6)
    add("fresh", "#8fbf52", "#4d7f4c")
    del country.panes[:]
    shell(room)
    window(room)
    niche(room)
    hearth(room)
    chest(room)
    hung(room, hour)
    for at in CANDLES:
        candle(room, at)
    table(room)
    floor_things(room)
    outside(room)
    if people:
        import apothecary_people
        apothecary_people.build(room, hour)
    lights(hour)
    return room


def facts(hour="day"):
    """What the painter must know of the room's shape (README.md)."""
    x0, z0, x1, spring = WINDOW
    lamps_ = [[LAMP.x, LAMP.y, LAMP.z - 0.27, 1.0]] + [[at.x, at.y, at.z + 0.21, 0.55] for at in CANDLES]
    c = (NICHE[0] + NICHE[2]) / 2
    more = {}
    if hour != "day":
        import apothecary_scenes
        more = apothecary_scenes.MORE.get(hour, {})
    hanging, brew, lamp = [[*lamps_[0][:3], 1.0, 1.0, "#ffb85c"]], 0.80, {}
    if hour == "night":
        lamps_, hanging, brew, lamp = lamps_[1:], [], 0.62, {"lamp": ["#ffb856", 0.85]}
    green = lambda power: ["#a8f08a", power]                                                                                             # noqa: E731
    return {"wall": WALL + 0.10, "sides": [LEFT, RIGHT],
        "openings": [{"rect": [x0, z0, x1, spring + 0.52], "sky": 1.15, "air": 1.0, "bars": {"x": [0.5], "z": [0.60], "wide": 0.06}}],
        "suns": {k: list(v) for k, v in SUNS.items()},
        "lights": {"fire": {"at": [[POT.x, POT.y - 0.42, POT.z + 0.16, 1.0]], "size": 0.6, "power": 1.3},
            "lamp": {"at": lamps_, "size": 0.60, "power": 1.6},
            "brew": {"at": [[*(BREW + Vector((0, 0, 0.24))), 1.0]], "size": 0.75, "power": 1.5}, "flasks": {"at": [[c, FORWARD - 0.2, 1.45, 1.0]],
                "size": 0.9, "power": 1.0}},
        "halos": hanging + [[*lamps_[-2][:3], 0.55, 0.7, "#ffb85c"], [*lamps_[-1][:3], 0.7, 0.7, "#ffb85c"],
            [*(BREW + Vector((0, -0.2, 0.05))), 1.5, 0.75, "#8ff070"],
            [POT.x, POT.y - 0.42, POT.z + 0.14, 1.0, 0.8, "#ff9a45"]],
        "steam": [{"at": [BREW.x - 0.03, BREW.y, BREW.z + 0.06], "high": 165, "wide": 17, "turn": 0.6, "much": 0.50, "tint": "#f3f8df",
            "night": "#a6ee92", "glow": 1.25}],
        "motes": [[POT.x, POT.y - 0.40, POT.z + 0.12, 34, 60, 16, None], [BREW.x, BREW.y - 0.1, BREW.z + 0.05, 30, 150, 22, "#a8ff86"]],
        "hours": {"day": {"light": {"brew": green(0.16), "flasks": ["#fff0d0", 0.30]}},
            "dusk": {"light": {"brew": green(0.34), "flasks": ["#ffd0a0", 0.26]}, "out": {"from": [-0.62, -0.42, 0.50]}},
            "night": {"light": {"brew": green(brew), "flasks": ["#b9d8ff", 0.34]} | lamp, "out": {"shade": ["#5568b8", 0.46], "light": ["#8fa9ea", 0.62]},
                "air": ["#a9c0ff", 0.22], "floor": 0.68}},
        "dust": [420, 120, 1000, 760], "moon_from": 99, "moon": [508, 84, 12.0], "stars": [430, 20, 684, 200],
        "clouds": [[470, 150, 46, 1], [640, 120, 40, 2], [545, 186, 34, 3]], "panes": [list(p) for p in country.panes]} | more
