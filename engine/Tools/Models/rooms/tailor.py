# The town's Tailor (GM6 step C2; the old room `tailorShop`, Docs/Game/Survey/towns-trade.md, 8.2, was a placeholder: plaster, a window, four
# shelves of cloth, a rail of nine garments, two lanterns, planks, a white and a red dress form, the keeper behind a counter with cloth and a
# candle). "Cloth and thread": all of that is here, each at about its old place.
#
# Another plan than the other rooms': a workroom under the slope of the roof. To the left the roof comes down to a knee-high wall and is glass
# there, so the light falls from above, over the stool where a customer stands to be fitted; the shelves behind hold the cloth round the
# colours' circle, the rail with what is finished runs toward us on the right, and in front stands the cutters' table, the same that the
# window's bench page shows (goods.py), with the apprentice sitting on it as tailors do. By night the moon looks in on them.
import math

from mathutils import Matrix, Vector

import clothes
import country
import goods
import stage
import things
import wares
from kit import Shape, X, Y, Z, block, chain, ellipsoid, lathe, place, timber, tube
from room import Room
from stage import spot
from tones import M, add, mixed

WALL, LEFT, RIGHT, CEILING = 8.30, -3.50, 2.60, 2.74
KNEE, RIDGE = 0.95, (-1.30, 2.86)                                 # how high the left wall is, and where the roof's slope ends (x, z)
SLOPE = Vector((RIDGE[0] - LEFT, 0, RIDGE[1] - KNEE))
LONG = SLOPE.length
UP = SLOPE.normalized()                                           # up along the slope
INTO = Vector((UP.z, 0, -UP.x))                                   # from the slope into the room
GLASS = (3.70, 0.40, 7.46, 2.28)                                  # the skylight: y0, how far up the slope, y1, how far up
BAYS, ROWS = 4, 3
SHELF = (-1.16, 0.94)
TOPS = (0.34, 0.72, 1.10, 1.48, 1.86, 2.24)
DEEP = 0.36
RAIL = (Vector((1.22, 7.96, 1.86)), Vector((2.16, 6.05, 1.86)))   # from where to where
STOOL = Vector((-0.66, 6.42, 0.0))                                # the customer's
STEP = 0.24
TABLE = Vector((0.98, 5.10, 0.0))                                 # the cutters' table: its middle; a unit of its model in metres
UNIT = 0.62
TOP = 1.20 * UNIT
LAMP = Vector((0.33, 6.72, 2.36))
FAR_LAMP = Vector((1.36, 6.55, 2.30))
CANDLE = Vector((-0.02, 5.32, TOP))
NIGHT_CANDLE = CANDLE + Z * 0.40                                  # by night on a tall stick: the only light but the moon

WALLS = {"oak": ("#f4e2c4", "#b6958f", "#e8d2ae", "#a88784"), "sandstone": ("#f8e6bf", "#c29d82", "#edd5a4", "#b28d75"),
    "granite": ("#d2dbe5", "#8b94ae", "#c1ccd8", "#7c86a1"), "basalt": ("#b3a199", "#7a6875", "#a3918b", "#6d5b69")}
ROSE = {"oak": ("#bf8278", "#74484f"), "sandstone": ("#4f9f98", "#305f6a"), "granite": ("#7f8db0", "#4b5474"), "basalt": ("#8f4445", "#562a36")}
FLOORS = {"oak": ("#d0a878", "#83615a", "#be9465", "#75544f"), "sandstone": ("#dcb27c", "#94694f", "#caa068", "#835b45"),
    "granite": ("#a99b8d", "#645b62", "#988a7d", "#585058"), "basalt": ("#98776a", "#5b4549", "#836459", "#4e3a40")}


def back(x, z, out):
    return Vector((x, WALL - out, z))


def slope(y, v, out=0.0):
    """A point of the roof's slope: how far along the room, how far up from the knee wall, how far into the room."""
    return Vector((LEFT, y, KNEE)) + UP * v + INTO * out


def shell(room):
    lime, rose = M["warm-lime"], M["rose-paint"]
    room.backing("wall-back", back, (LEFT - 0.05, 0, RIGHT + 0.05, 3.0), [], lime)
    room.backing("wall-right", lambda y, z, out: Vector((RIGHT - out, y, z)), (-1.0, 0, WALL, 3.0), [], lime)
    room.backing("knee", lambda y, z, out: Vector((LEFT + out, y, z)), (-1.0, 0, WALL, KNEE + 0.02), [], lime)
    room.backing("slope", lambda y, v, out: slope(y, v, out), (-1.0, -0.02, WALL + 0.05, LONG + 0.05), [GLASS], lime, deep=0.16)
    room.dark(LEFT - 0.4, RIGHT + 0.05, -1.0, WALL + 0.05, 3.1, ("near",))
    # A dado of painted boards under a rail, on the back wall and the right one, and along the knee.
    s = Shape("dado", 2)
    n = 34
    for i in range(n):
        x = LEFT + (RIGHT - LEFT) * (i + 0.5) / n
        timber(s, (x, WALL - 0.012, 0.0), (x, WALL - 0.012, 0.92), (RIGHT - LEFT) / n - 0.006, 0.024, up=Y, mat=rose, bevel=0.005, vary=0.07)
    for i in range(48):
        y = 2.0 + (WALL - 2.0) * (i + 0.5) / 48
        timber(s, (RIGHT - 0.012, y, 0.0), (RIGHT - 0.012, y, 0.92), 0.024, (WALL - 2.0) / 48 - 0.006, up=Y, mat=rose, bevel=0.005, vary=0.07)
        timber(s, (LEFT + 0.012, y, 0.0), (LEFT + 0.012, y, KNEE - 0.06), 0.024, (WALL - 2.0) / 48 - 0.006, up=Y, mat=rose, bevel=0.005, vary=0.07)
    for z, h, d in ((0.945, 0.055, 0.075), (0.07, 0.14, 0.035)):
        timber(s, (LEFT, WALL - d / 2, z), (RIGHT, WALL - d / 2, z), d, h, mat=M.wood, bevel=0.008, vary=0.0)
        timber(s, (RIGHT - d / 2, 1.0, z), (RIGHT - d / 2, WALL, z), d, h, mat=M.wood, bevel=0.008, vary=0.0)
    timber(s, (LEFT + 0.05, 1.0, KNEE - 0.02), (LEFT + 0.05, WALL, KNEE - 0.02), 0.16, 0.09, mat=M.beam, bevel=0.012, vary=0.0)
    room.put(s)
    # The roof's timber: rafters down the slope, a purlin over the glass and one under it, the ridge beam; a frame on the back wall.
    s = Shape("rafters", 3)
    y0, v0, y1, v1 = GLASS
    ys = [y0 + (y1 - y0) * i / BAYS for i in range(BAYS + 1)]
    for y in ys + [y0 - 0.94, WALL - 0.07]:
        timber(s, slope(y, 0.0, 0.055), slope(y, LONG + 0.02, 0.055), 0.115, 0.13, up=Y, mat=M.beam, bevel=0.014, wobble=0.006, vary=0.05)
    timber(s, slope(2.0, v0 - 0.045, 0.035), slope(WALL, v0 - 0.045, 0.035), 0.085, 0.09, up=INTO, mat=M.beam, bevel=0.012, vary=0.0)
    timber(s, slope(2.0, v1 + 0.045, 0.035), slope(WALL, v1 + 0.045, 0.035), 0.085, 0.09, up=INTO, mat=M.beam, bevel=0.012, vary=0.0)
    timber(s, (RIDGE[0] + 0.02, 1.0, RIDGE[1] - 0.16), (RIDGE[0] + 0.02, WALL, RIDGE[1] - 0.16), 0.17, 0.20, mat=M.beam, bevel=0.02, vary=0.0)
    timber(s, (RIDGE[0] + 0.02, WALL - 0.05, 0), (RIDGE[0] + 0.02, WALL - 0.05, RIDGE[1] - 0.2), 0.14, 0.12, up=Y, mat=M.beam, bevel=0.014, vary=0.0)
    timber(s, (RIGHT - 0.05, WALL - 0.05, 0), (RIGHT - 0.05, WALL - 0.05, 2.8), 0.14, 0.12, up=Y, mat=M.beam, bevel=0.014, vary=0.0)
    timber(s, (RIDGE[0], WALL - 0.045, 2.60), (RIGHT, WALL - 0.045, 2.60), 0.11, 0.17, mat=M.beam, bevel=0.014, vary=0.0)
    timber(s, (RIDGE[0], 6.95, 2.62), (RIGHT, 6.95, 2.62), 0.17, 0.19, mat=M.beam, bevel=0.022, wobble=0.010, vary=0.0)
    timber(s, (RIDGE[0], 4.6, 2.62), (RIGHT, 4.6, 2.62), 0.17, 0.19, mat=M.beam, bevel=0.022, wobble=0.010, vary=0.0)
    # The tie from the slope's foot to the ridge post, against the wall: the roof's triangle.
    timber(s, (LEFT, WALL - 0.045, KNEE + 0.02), (RIDGE[0], WALL - 0.045, KNEE + 0.02), 0.09, 0.12, mat=M.beam, bevel=0.012, vary=0.0)
    room.put(s)
    s = Shape("glazing", 1)
    for i in range(1, ROWS):
        v = v0 + (v1 - v0) * i / ROWS
        timber(s, slope(y0, v, -0.03), slope(y1, v, -0.03), 0.030, 0.045, up=INTO, mat=M.beam, bevel=0.005, vary=0.0)
    for a, b in zip(ys, ys[1:]):
        timber(s, slope((a + b) / 2, v0, -0.03), slope((a + b) / 2, v1, -0.03), 0.026, 0.045, up=Y, mat=M.beam, bevel=0.005, vary=0.0)
    room.put(s)
    room.joists(RIDGE[0] + 0.25, RIGHT, 3.0, WALL, CEILING, wide=0.10, high=0.13, apart=0.62)
    room.planks(LEFT, RIGHT, WALL, M["floor-plank"], 3, (0.13, 0.19))


def stock(room):
    """The shelves: bolts with their ends toward us, round the colours' circle from left to right, paler upward."""
    bays = wares.shelves(room, *SHELF, 0.0, TOPS, WALL - 0.02, DEEP, 4, M["warm-lime"], crown=0.10)
    s = Shape("partitions", 1)                                            # every bay is parted once more: pigeonholes
    for a, b in bays:
        timber(s, ((a + b) / 2, WALL - 0.02 - DEEP / 2, TOPS[0]), ((a + b) / 2, WALL - 0.02 - DEEP / 2, TOPS[-1]), 0.022, DEEP - 0.02, up=Y,
            mat=M.beam,
            bevel=0.004, vary=0.0)
    room.put(s)
    front = WALL - 0.02 - DEEP
    holes = [(a, (a + b) / 2) for a, b in bays] + [((a + b) / 2, b) for a, b in bays]
    holes.sort()
    seed = 0
    for row, z in enumerate(TOPS[1:-1]):
        for i, (a, b) in enumerate(holes):
            c, w = (a + b) / 2, b - a
            hue = 1.0 + 9.2 * (i + 0.5) / len(holes) + 0.15 * ((row * 5 + i) % 3 - 1)
            light = (-0.26, -0.05, 0.12, 0.34)[row]
            if (i + 2 * row) % 7 == 3:                                    # here and there a pile laid flat
                pile = [clothes.cloth(hue + 0.35 * k, light + 0.10 * (k % 2))[0] for k in range(5)]
                room.put(flat_pile(pile, w - 0.045, 0.30, 0.046, seed), place(c, front + 0.17, z))
                seed += 1
                continue
            r = 0.057
            for k, (dx, dz) in enumerate(((-r - 0.002, r), (r + 0.002, r), (0.0, r * 2.72), (-r * 2.0, r * 2.75),
                    (r * 2.0, r * 2.75))[:3 if (i + row) % 3 else 3]):
                out = 0.012 * ((seed * 5) % 4) - 0.018
                room.put(clothes.bolt(r, 0.33, hue + 0.30 * (k - 1), light + 0.09 * (k == 2), seed),
                    place(c + dx, front + 0.155 - out, z + dz, roll=(seed * 77) % 360))
                seed += 1
    # On top: hat boxes, a basket of ribbons, a head for hats.
    z = TOPS[-1] + 0.09
    y = WALL - 0.02 - DEEP / 2
    room.put(clothes.hat_box(1.2, 0.25, 0.165, 0.17, 1), place(-0.90, y, z))
    room.put(clothes.hat_box(7.5, 0.30, 0.130, 0.13, 2), place(-0.57, y, z))
    for i in range(6):
        room.put(clothes.reel(0.125 + 0.02 * (i % 2), 2.0 + 1.7 * i, 0.0, i), place(-0.30 + 0.105 * i, y - 0.06 + 0.05 * (i % 2), z))
    room.put(clothes.hat_box(9.5, 0.05, 0.155, 0.19, 3), place(0.55, y, z))


def flat_pile(mats, wide, deep, thick, seed):
    """Lengths of cloth folded flat, one on the other, their folds to the front."""
    s = Shape("cloths", seed)
    z = 0.0
    for i, mat in enumerate(mats):
        t = thick * s.rng.uniform(0.85, 1.1)
        w = wide / 2 * s.rng.uniform(0.93, 1.0)
        for k in range(2):
            h = t / 2
            s.part(0.05 * k, smooth=True)
            line = [(deep / 2, 0.0), (-deep / 2 + h * 0.5, 0.0)] + [(-deep / 2 + h * 0.5 * (1 - math.sin(math.pi * q / 6)), h * 0.5 * (1 -
                math.cos(math.pi * q / 6))) for q in range(1, 6)] + [(-deep / 2 + h * 0.5, h * 0.97), (deep / 2, h * 0.97)]
            rings = [s.add([Vector((u * w, y, z + h * k + v)) for y, v in line]) for u in (-1, -0.33, 0.33, 1)]
            for a, b in zip(rings, rings[1:]):
                s.bridge(a, b, mat, closed=False)
            for ring in (rings[0], rings[-1]):
                s.face(ring, mat)
        z += t
    return s


def rail(room):
    """The rail with nine finished pieces that runs toward us."""
    a, b = RAIL
    way = (b - a).normalized()
    s = Shape("rail", 1)
    tube(s, [a - way * 0.10, b + way * 0.12], 0.014, 12, M.brass, 2, tint=0.0)
    for q in (a - way * 0.06, b + way * 0.08):
        tube(s, [q - Z * 0.0, Vector((q.x, q.y, 0.06))], 0.019, 12, M.wood, 2, tint=0.0)
        ellipsoid(s, q + Z * 0.02, X * 0.028, Y * 0.028, Z * 0.028, M.brass, 14, 8)
        side = way.cross(Z)
        tube(s, [Vector((q.x, q.y, 0.03)) - side * 0.24, Vector((q.x, q.y, 0.07)), Vector((q.x, q.y, 0.03)) + side * 0.24], 0.020, 10, M.wood, 10,
            tint=0.0)
    room.put(s)
    turn = math.degrees(math.atan2(way.x, -way.y)) - 9
    pieces = [("gown", 6.4, 0.15), ("tunic", 2.3, -0.1), ("shirt", 6.0, 0.72), ("coat", 9.0, -0.12), ("gown", 4.0, 0.12), ("cloak", 0.4, -0.10),
        ("tunic", 7.4, 0.0), ("gown", 10.3, 0.22), ("coat", 1.1, -0.34)]
    gold, silver = M.trim, add("thread-silver", "#dfe6ee", "#8f9db3", gloss=0.6)
    for i, (kind, hue, light) in enumerate(pieces):
        at = a.lerp(b, (i + 0.35) / (len(pieces) - 0.3))
        room.put(clothes.garment(kind, hue, light, silver if i in (1, 5) else gold, i, 1.0, 1.0 if kind != "gown" else 0.96),
            place(at.x, at.y, at.z + 0.012, turn=turn + 5 * ((i * 3) % 3 - 1)))


def forms(room):
    """The two dress forms: the white one in a gown half made, the red one bare beside the table."""
    def gown(p):
        import people
        teal, teal_ = p.cloth("form-gown", "#3f97a0", "#27566f")
        gold = add("form-hem", "#ecc75c", "#a5763c", figure=1.0)
        chest = p.trunk(teal, 0.965, 1.245, 0.012, 26, "bodice")
        p.creases(chest, 72, people.body_folds(0.12, 1.0, 0.010), teal_)
        p.trunk(gold, 1.236, 1.250, 0.015, 3, "edge")
        skirt = p.hang(teal, 1.000, 0.26, lambda t: 0.006 + 0.165 * t ** 0.75, folds=10, depth=0.026, rows=28, edge=gold, count=110)
        p.creases(skirt, 110, people.skirt_folds(10, 0.022), teal_)
        p.trunk(gold, 0.985, 1.008, 0.022, 4, "belt")
    clothes.dress_form(room, place(-1.83, 7.50, 0, turn=16), add("form-white", "#f7eddc", "#b9a5ae", figure=1.0), "form-white", gown)
    clothes.dress_form(room, place(1.90, 4.52, 0, turn=-24), add("form-red", "#c9493f", "#7a2836", figure=1.0), "form-red")
    # A measuring tape over the red one's shoulders.
    tape = add("tape", "#f4d873", "#ab8443")
    m = place(1.90, 4.52, 0, turn=-24)
    line = [(0.105, -0.120, 1.02), (0.098, -0.135, 1.20), (0.080, -0.090, 1.36), (0.060, 0.0, 1.415), (0.0, 0.055, 1.425), (-0.060, 0.0, 1.415),
        (-0.080, -0.090, 1.36), (-0.098, -0.138, 1.20), (-0.110, -0.125, 0.92)]
    room.put(clothes.ribbon([m @ Vector(p) for p in line], tape, 0.013, 1, 60))


def table():
    return goods.good("fixtures", "tailor-table").shape(place(*TABLE) @ Matrix.Rotation(math.radians(-3), 4, "Z") @ Matrix.Scale(UNIT / 0.05, 4))


def bolts_on_the_table():
    """Points on the bolts that lie at the table's back, in the room, close enough for a cloth to lie on them (acting.Ground)."""
    s, points = table(), []
    v = [Vector(p) for p in s.v]
    for f in s.f:
        q = [v[i] for i in f]
        if all(p.y > 5.10 and p.z > TOP + 0.010 for p in q):
            for a, b in zip(q, q[1:] + q[:1]):
                n = max(1, round((b - a).length / 0.02))
                points += [a.lerp(b, k / n) for k in range(n)]
    return points


def furniture(room, hour):
    room.put(clothes.mirror(1.72, 0.54), place(-2.45, 7.12, 0, turn=28, tip=-3))
    # The stool the customer stands on: a round step.
    s = Shape("step", 1)
    lathe(s, [(0.0, STEP - 0.045), (0.31, STEP - 0.045), (0.33, STEP - 0.030), (0.33, STEP - 0.010), (0.315, STEP), (0.0, STEP)], place(*STOOL), 44,
        M.wood,
        tint=0.05)
    lathe(s, [(0.27, 0.0), (0.27, STEP - 0.045)], place(*STOOL), 40, M.cloth, tint=0.0)
    lathe(s, [(0.285, 0.0), (0.285, 0.035), (0.272, 0.042)], place(*STOOL), 40, M.trim, tint=0.0)
    room.put(s)
    # The table with everything on it, the things family's own.
    room.put(table())
    at = NIGHT_CANDLE if hour == "night" else CANDLE
    dish, flame = things.candle()
    room.put(dish, place(*at, size=1.0))
    room.put(flame, place(*at, size=1.0), shadow=False)
    if hour == "night":
        s = Shape("candlestick", 1)
        lathe(s, [(0.0, 0.0), (0.075, 0.0), (0.078, 0.012), (0.040, 0.024), (0.018, 0.045), (0.015, 0.080), (0.026, 0.095), (0.015, 0.112),
            (0.012, 0.230), (0.024, 0.250), (0.013, 0.270), (0.013, 0.350), (0.030, 0.385), (0.048, 0.398), (0.0, 0.398)], place(*CANDLE), 24,
            M.brass, tint=0.0)
        room.put(s)
    # The customer's own things on a chair by the glass, while she is there: a cloak over its back, a sword in its sheath, a pair of gloves.
    at = spot(270, 640, 5.0)
    here = place(at.x, at.y, 0, turn=38)
    room.put(clothes.chair(), here)
    if hour == "night":                                                   # the apprentice's broom leans there
        import wares
        foot = here @ Vector((0.33, 0.10, 0.0))
        up = (here @ Vector((0.20, 0.235, 0.965)) - foot).normalized()
        room.put(wares.broom(1.62, 4), Matrix.Translation(foot) @ Z.rotation_difference(up).to_matrix().to_4x4())
    if hour != "day":
        return
    s = Shape("laid-cloak", 1)
    mat, _ = clothes.cloth(3.0, -0.22)
    s.part(0.0, smooth=True)
    grid = []
    for j in range(23):
        t = j / 22
        row = []
        for i in range(21):
            u = i / 20 * 2 - 1
            wide = 0.235 + 0.035 * abs(t - 0.45)
            fold = 0.014 * math.sin(7 * u + 1) * min(1, 3 * abs(t - 0.42))
            if t < 0.42:
                p = Vector((u * wide, 0.265 + fold, 0.40 + 0.60 * t / 0.42))
            else:
                p = Vector((u * wide, 0.180 - 0.03 * (t - 0.42) + fold - 0.012, 1.00 - 0.52 * (t - 0.42) / 0.58))
            if abs(t - 0.42) < 0.05:
                p.y, p.z = 0.222, 1.012
            row.append(p + Z * 0.012 * math.cos(3 * u))
        grid.append(s.add(row))
    for a, b in zip(grid, grid[1:]):
        for i in range(20):
            s.face([a[i], a[i + 1], b[i + 1], b[i]], mat)
    room.put(s, here)
    sword, lean = things.sword(1.02), here @ place(0.36, -0.10, 0.0, turn=0, tip=0, roll=-9)
    room.put(sword, lean @ place(0, 0, 1.02, tip=180))
    s = Shape("gloves", 1)
    for i, turn in enumerate((-14, 22)):
        m = place(-0.05 + 0.13 * i, -0.06, 0.482, turn=turn)
        s.part(0.0, smooth=True)
        ellipsoid(s, m @ Vector((0, 0.01, 0.012)), X * 0.040, Y * 0.052, Z * 0.014, M.leather, 14, 7)
        for k in range(4):
            tube(s, [m @ Vector((-0.028 + 0.019 * k, -0.03, 0.012)), m @ Vector((-0.034 + 0.022 * k, -0.105 + 0.010 * abs(k - 1.5), 0.010))], 0.0095,
                8,
                M.leather, 3, tint=0.0)
        tube(s, [m @ Vector((0, 0.04, 0.012)), m @ Vector((0, 0.12, 0.014))], lambda t: 0.034 + 0.020 * t, 12, M["leather-dark"], 4, tint=0.0,
            flat=0.35)
    room.put(s, here)


def hung(room, hour):
    """What hangs from the beam: paper patterns, a pair of shears, a ribbon board; and the lamps."""
    y, z = 6.86, 2.53
    s = Shape("pegs", 1)
    for x in (-0.96, -0.62, -0.30, 0.02, 0.78, 1.02, 1.74, 2.04):
        tube(s, [(x, y + 0.03, z + 0.03), (x, y - 0.03, z + 0.01), (x, y - 0.045, z + 0.025)], 0.005, 6, M["iron-dark"], 6)
    room.put(s)
    for i, (x, kind, size) in enumerate(((-0.96, "front", 0.62), (-0.62, "sleeve", 0.60), (-0.30, "collar", 0.80), (0.02, "skirt", 0.58),
        (0.78, "sleeve", 0.60),
            (1.74, "front", 0.60), (2.04, "collar", 0.70))):
        room.put(clothes.pattern(kind, i, size), place(x, y - 0.045, z + 0.02, turn=8 * ((i * 5) % 3 - 1), roll=3 * ((i * 7) % 3 - 1)))
    room.put(clothes.shears(0.20), place(1.02, y - 0.045, z - 0.07, roll=90, tip=0) @ Matrix.Rotation(math.radians(90), 4, "X"))
    for i, at in enumerate((LAMP, FAR_LAMP)):
        iron, glass = things.lantern(1.12 - 0.1 * i, 3 + i)
        room.put(iron, place(*at, turn=12 - 30 * i))
        if hour == "night":                                               # out: the master sews by a candle
            glass = Shape("lantern-dark", i)
            k = 1.12 - 0.1 * i
            lathe(glass, [(0.060 * k, -0.318 * k), (0.064 * k, -0.300 * k), (0.064 * k, -0.160 * k), (0.058 * k, -0.140 * k)], seg=20,
                mat=add("lantern-out", "#8f9a8c", "#4d5570", gloss=0.5), tint=0.0)
            room.put(glass, place(*at, turn=12 - 30 * i))
        else:
            room.put(glass, place(*at, turn=12 - 30 * i), shadow=False)
        s = Shape("lamp-chain", i)
        chain(s, at, at + Vector((0, 0.02, 0.46 - 0.05 * i)), mat=M["iron-dark"])
        room.put(s)
    # Hats on the right wall, over the rail; a shelf of pressing irons under them is hidden and left out.
    for y_, hue in ((7.55, 8.0), (6.85, 3.2)):
        import people
        hat = people.felt_hat()
        s = Shape("hat", round(y_))
        mat, tones = clothes.cloth(hue, -0.05)
        s.part(0.0, smooth=True)
        first = s.add([Vector(v) for v in hat.v])
        for f, m in zip(hat.f, hat.m):
            s.face([first[i] for i in f], M.trim if m else mat)
        room.put(s, place(RIGHT - 0.06, y_, 2.10, turn=-90, tip=-78))


def floor_things(room):
    # A round rug under the stool, in the light.
    s = Shape("round-rug", 1)
    at = STOOL + Vector((0.06, -0.30, 0))
    cream = add("rug-cream", "#efdfbb", "#ac9290")
    blue, _ = clothes.cloth(1.2, 0.0)
    rings = [(0.98, M.cloth), (0.90, cream), (0.84, blue), (0.62, cream), (0.56, M.cloth), (0.0, None)]
    for (r0, mat), (r1, _) in zip(rings, rings[1:]):
        s.part(0.0, line=False)
        a = s.add([(at.x + r0 * math.cos(2 * math.pi * k / 64), at.y + 0.80 * r0 * math.sin(2 * math.pi * k / 64), 0.010) for k in range(64)])
        b = s.add([(at.x + r1 * math.cos(2 * math.pi * k / 64), at.y + 0.80 * r1 * math.sin(2 * math.pi * k / 64), 0.010) for k in range(64)])
        s.bridge(a, b, mat)
    for k in range(32):                                                   # a wreath of leaves woven into the blue ring
        t = 2 * math.pi * k / 32
        for side in (-1, 1):
            p = lambda r, q: (at.x + r * math.cos(q), at.y + 0.80 * r * math.sin(q), 0.0125)                                            # noqa: E731
            s.part(0.0, line=False)
            s.face(s.add([p(0.73, t), p(0.73 + side * 0.055, t + 0.045), p(0.73 + side * 0.075, t + 0.115), p(0.73 + side * 0.020, t + 0.075)]),
                cream)
    room.put(s)
    # The basket of cuttings, a reel that ran away with its thread.
    at = spot(415, 742, 4.30)
    room.put(things.basket(0.24, 0.20, 0, False), place(at.x, at.y, 0))
    room.put(clothes.scraps(90, 1, 0.215), place(at.x, at.y, 0.165))
    at = spot(610, 800, 3.86)
    m = place(at.x, at.y, 0.040, turn=24, roll=90)
    room.put(clothes.reel(0.115, 9.0, 0.0, 9), m)
    red, _ = clothes.cloth(9.0, 0.0)
    s = Shape("thread", 1)
    tube(s, [(at.x + 0.05, at.y + 0.05, 0.03), (at.x + 0.25, at.y + 0.02, 0.004), (at.x + 0.42, at.y + 0.22, 0.004),
        (at.x + 0.20, at.y + 0.42, 0.004),
        (at.x + 0.05, at.y + 0.30, 0.004), (at.x + 0.30, at.y + 0.16, 0.004), (at.x + 0.72, at.y + 0.30, 0.004), (at.x + 0.95, at.y + 0.75,
            0.004)], 0.0034, 5,
        red, 90, tint=0.0)
    room.put(s, ink=False)
    # Bolts standing in a tub by the front, left; a low trunk of ribbons to the right.
    at = spot(92, 800, 3.95)
    room.put(things.barrel(0.46, 0.25, False, 5), place(at.x, at.y, 0, turn=20))
    for i, (dx, dy, hue, light, high) in enumerate(((-0.10, 0.06, 0.2, 0.15, 0.86), (0.09, 0.09, 7.6, 0.10, 0.98), (0.02, -0.08, 3.4, 0.0, 0.76),
            (-0.13, -0.07, 9.6, 0.0, 0.66), (0.14, -0.05, 5.6, 0.2, 0.70))):
        room.put(clothes.upright(0.058, high, hue, light, i), place(at.x + dx, at.y + dy, 0.12, tip=-4 * dy / 0.1, roll=5 * dx / 0.1))
    at = spot(1130, 838, 3.62)
    here = place(at.x, at.y, 0, turn=-14)
    room.put(things.crate(0.52, 0.34, 0.20, 4), here)
    for i in range(5):
        room.put(clothes.bolt(0.052, 0.27, 1.5 + 2.1 * i, 0.12, i), here @ place(-0.19 + 0.095 * i, 0.0, 0.175 + 0.012 * (i % 2)))


def outside(room):
    """Over the roofs: a gable across the lane, a spire farther off, a blossoming bough at the glass."""
    country.ground(room, (-60, 14, 6, 150), M.meadow, lambda x, y: -2.4 + 0.012 * max(0, y - 20), 40, 40)
    country.house(room, (-13.4, 33.0, -3.4), 12, 6.4, 8.0, 2.7, 2, 3.0, 1, door=0.0)
    country.house(room, (-5.0, 52.0, -4.2), -8, 6.0, 8.0, 2.7, 2, 3.2, 2, tile="tile-old")
    country.house(room, (-23.0, 52.0, -3.2), 16, 6.0, 8.0, 2.7, 2, 3.0, 4)
    t = country.tones()
    s = Shape("spire", 1)
    at = Vector((-13.8, 78.0, -3.0))
    block(s, at + Z * 5.0, (3.4, 3.4, 10.0), mat=M["wall-far"], bevel=0.05, tint=0.0)
    lathe(s, [(2.75, 9.9), (2.0, 11.2), (1.25, 13.0), (0.55, 15.6), (0.0, 17.8)], place(*at) @ Matrix.Rotation(math.radians(45), 4, "Z"), 4,
        M["roof-far"],
        smooth=False, tint=0.0)
    lathe(s, [(0.09, 17.4), (0.09, 18.7), (0.22, 18.8), (0.22, 19.1), (0.0, 19.2)], place(*at), 10, t["sign"] if "sign" in t else M.trim, tint=0.0)
    room.put(s, ink=False)
    country.wood(room, [(-52 + 4.2 * i, 96 + 5 * math.sin(2.1 * i), -1.5) for i in range(13)], 7.0, 2)
    country.hills(room, (("hill", 150, 9.0, 0.05, 2), ("far-hill", 420, 46, 0.015, 3)), (-0.60, -0.10), (-0.445, 0.062))
    # The bough: an old cherry leans over the roof.
    s = Shape("bough", 2)
    root = Vector((-7.4, 10.6, 3.55))
    lines = [[root, root + Vector((1.1, 0.2, 0.22)), root + Vector((2.0, 0.1, 0.10)), root + Vector((2.75, 0.3, 0.30))],
        [root + Vector((1.1, 0.2, 0.22)), root + Vector((1.6, -0.1, 0.62)), root + Vector((2.2, 0.1, 0.86))],
        [root + Vector((1.9, 0.1, 0.10)), root + Vector((2.3, -0.2, -0.22)), root + Vector((2.7, 0.0, -0.32))]]
    for i, line in enumerate(lines):
        tube(s, line, lambda q, w=(0.075, 0.05, 0.04)[i]: w * (1 - 0.72 * q), 8, M.trunk, 16)
    room.put(s, ink=False)
    s = Shape("blossom", 3)
    pink, pale = add("blossom", "#ffc4cf", "#d98fae", figure=0.5), add("blossom-pale", "#ffe6ea", "#e3aec4", figure=0.5)
    sunny = Vector((-0.62, -0.42, 0.66)).normalized()
    for i in range(330):
        line = lines[i % 3]
        q = 0.25 + 0.75 * s.rng.random()
        k = min(int(q * (len(line) - 1)), len(line) - 2)
        c = line[k].lerp(line[k + 1], q * (len(line) - 1) - k) + Vector((s.r(0.15), s.r(0.15), s.r(0.13)))
        r = s.rng.uniform(0.035, 0.062)
        a0 = s.rng.uniform(0, 6)
        s.part(0.0, line=False)
        middle = s.add([c])[0]
        ring = s.add([c + Vector((r * math.cos(a0 + math.pi * j / 5), s.r(0.01),
            r * math.sin(a0 + math.pi * j / 5))) * (1 if j % 2 else 0.62) for j in
            range(10)])
        for v in [middle] + list(ring):
            s.normals[v] = (sunny + Vector((s.r(0.5), 0, s.r(0.5)))).normalized()
        for j in range(10):
            s.face([middle, ring[j], ring[(j + 1) % 10]], pink if i % 3 else pale)
    room.put(s, ink=False)


def way(side, steep):
    """The way a light runs into the room: `side` degrees from straight at the eye toward the left, `steep` degrees down."""
    a, b = math.radians(side), math.radians(steep)
    return Vector((-math.sin(a) * math.cos(b), -math.cos(a) * math.cos(b), -math.sin(b)))


SUNS = {"day": way(-76, 44), "dusk": way(-72, 15), "night": way(-66, 42)}


def lights(hour):
    y0, v0, y1, v1 = GLASS
    c = slope((y0 + y1) / 2, (v0 + v1) / 2, -0.25)
    lamp = stage.lamp("sky", "AREA", c, 330, c + INTO * 3 + Vector((0.6, 0, 0)), shape="RECTANGLE", size=1.7, size_y=3.4)
    del lamp
    stage.sun("day", SUNS["day"], 3.2, 0.6)
    stage.sun("dusk", SUNS["dusk"], 3.2, 0.8)
    stage.sun("moon", SUNS["night"], 3.2, 0.6)
    if hour == "night":
        burning = [(NIGHT_CANDLE + Vector((0, -0.03, 0.17)), 40, 0.03), (Vector((0.10, 4.55, 1.30)), 9, 0.30), (Vector((1.25, 4.70, 1.45)), 6, 0.30)]
    else:
        burning = [(LAMP + Vector((0, 0, -0.28)), 42, 0.05), (FAR_LAMP + Vector((0, 0, -0.26)), 34, 0.05), (CANDLE + Vector((0, -0.03, 0.24)), 14,
            0.03)]
        # What the walls throw back into two faces and onto the bolts.
        burning += [((0.62, 3.80, 1.95), 13, 0.30), ((-1.05, 5.20, 1.80), 13, 0.30), ((-0.02, 5.60, 1.50), 18, 0.30)]
    if hour == "dusk":                                                    # a little for the sweeper's bent face
        burning.append(((-0.72, 4.10, 1.10), 7, 0.30))
    for at, power, soft in burning:
        stage.lamp("lamp", "POINT", at, power, shadow_soft_size=soft)
    stage.lamp("fill", "AREA", (-0.2, 0.4, 2.4), 260, (0.1, 8.0, 1.2), shape="RECTANGLE", size=4.2, size_y=1.8)


def build(region="oak", people=True, hour="day"):
    room = Room(region)
    lit, shade, mark, mark_shade = WALLS[region]
    add("warm-lime", lit, shade, kind="plaster", mark=mark, mark_shade=mark_shade)
    lit, shade = ROSE[region]
    add("rose-paint", lit, shade, kind="wood", mark=mixed(lit, shade, 0.18), mark_shade=mixed(shade, "#241a30", 0.14), strength=0.6)
    lit, shade, mark, mark_shade = FLOORS[region]
    add("floor-plank", lit, shade, kind="wood", mark=mark, mark_shade=mark_shade, strength=0.8)
    add("cloth-dark", "#4a3545", "#2b2030")
    del country.panes[:]
    shell(room)
    stock(room)
    rail(room)
    forms(room)
    furniture(room, hour)
    hung(room, hour)
    floor_things(room)
    outside(room)
    if people:
        import tailor_people
        tailor_people.build(room, hour)
    lights(hour)
    return room


def facts(hour="day"):
    """What the painter must know of the room's shape (README.md)."""
    lamps_ = [[LAMP.x, LAMP.y, LAMP.z - 0.28, 1.0], [FAR_LAMP.x, FAR_LAMP.y, FAR_LAMP.z - 0.26, 0.85], [CANDLE.x, CANDLE.y, CANDLE.z + 0.21, 0.55]]
    halos = [[*lamps_[0][:3], 1.0, 1.0, "#ffb85c"], [*lamps_[1][:3], 0.9, 0.9, "#ffb85c"], [*lamps_[2][:3], 0.6, 0.7, "#ffb85c"]]
    if hour == "night":
        lamps_ = [[NIGHT_CANDLE.x, NIGHT_CANDLE.y, NIGHT_CANDLE.z + 0.14, 1.0]]
        halos = [[*lamps_[0][:3], 0.9, 1.1, "#ffb85c"]]
    dusk = {"out": {"from": [-0.62, -0.42, 0.50]}}
    if hour == "dusk":                                                    # less haze than elsewhere: the master and his shears stand at its far end
        dusk["air"] = ["#ff9d50", 0.42]
    frame = {"at": [LEFT, 0, KNEE], "u": [0, 1, 0], "v": list(UP), "into": list(INTO)}
    return {"wall": WALL + 0.10, "sides": [LEFT - 0.3, RIGHT + 0.1],
        "openings": [{"frame": frame, "rect": GLASS, "sky": 1.25, "air": 1.0, "bars": {"x": [0.25, 0.5, 0.75], "z": [], "wide": 0.10}}],
        "suns": {k: list(v) for k, v in SUNS.items()},
        "lights": {"lamp": {"at": lamps_, "size": 0.60, "power": 1.6}},
        "halos": halos,
        "dust": [150, 60, 1000, 640],
        "hours": {"dusk": dusk, "night": {"out": {"shade": ["#5568b8", 0.46], "light": ["#8fa9ea", 0.62]},
            "air": ["#a9c0ff", 0.26], "floor": 0.80}},
        "moon": [206, 92, 13.0], "stars": [0, 0, 340, 250],
        "clouds": [[96, 150, 62, 1], [268, 96, 44, 2], [200, 34, 40, 3]], "panes": [list(p) for p in country.panes]}
