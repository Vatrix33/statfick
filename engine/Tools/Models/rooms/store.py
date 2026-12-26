# The town's General Store (GM6 step C2; the old room `countryStore`, Docs/Game/Survey/towns-trade.md, 8.2): "Goods for the road". Board walls,
# a wall of shelves with everything a journey wants, an iron stove, a long counter with the keeper behind it and the black cat on it. What
# it sells stands there as itself (goods.py): Camping Supplies, the traps, flasks, a rare find under glass, the horse carriage as a model.
#
# Another plan and other light than the smithy's: nothing opens in the back wall, it is all goods. The day comes from the right, through a
# shop front of small panes that is seen from the side, with the street behind it, and lays the panes' bars over counter, floor and
# shelves; at dusk it reaches the far corner; by night there are the lamp over the counter, the lantern in the keeper's hand and the stove.
import math

from mathutils import Matrix, Vector

import animals
import country
import goods
import kit
import stage
import things
import wares
from kit import Shape, X, Y, Z, block, chain, ellipsoid, lathe, place, timber, tube
from room import Room
from stage import spot
from tones import M, add

WALL, LEFT, RIGHT, CEILING = 8.80, -3.70, 2.15, 2.56
SHELF = (-2.30, 1.45)                                             # the wall of shelves, from where to where
TOPS = (0.46, 0.90, 1.27, 1.64, 2.02)                             # its boards
DEEP = 0.34
COUNTER = (-1.30, 0.62, 6.86, 7.42)                               # x0, x1, y0, y1
HIGH = 0.95
FRONT = [(5.02, 0.86, 6.62, 2.16), (6.80, 0.86, 8.42, 2.16)]      # the shop front's two windows in the right wall: y0, z0, y1, z1
BARS = {"x": [0.25, 0.5, 0.75], "z": [0.25, 0.5, 0.75], "wide": 0.034}
STOVE = Vector((-2.96, 8.12, 0.62))
LAMP = Vector((-0.62, 7.15, 2.34))                                # the lamp over the counter: where its ring hangs
DOOR_LAMP = Vector((1.16, 5.72, 2.33))
HELD = Vector((0.04, 7.56, 1.67))                                 # the lantern in the keeper's hand: its ring


def back(x, z, out):
    return Vector((x, WALL - out, z))


def shell(room):
    # Boards, upright on the back wall, lying on the sides; a dado's rail; the frame.
    s = Shape("boards", 1)
    n = round((RIGHT - LEFT) / 0.21)
    for i in range(n):
        x = LEFT + (RIGHT - LEFT) * (i + 0.5) / n
        timber(s, (x, WALL + 0.01, -0.05), (x, WALL + 0.01, 2.75), (RIGHT - LEFT) / n - 0.008, 0.03, up=Y, mat=M.board, bevel=0.005, vary=0.11,
            wobble=0.002)
    room.put(s)
    s = Shape("boards-left", 2)
    for i in range(13):
        z = 0.10 + 0.205 * i
        timber(s, (LEFT, 4.0, z), (LEFT, WALL, z), 0.03, 0.198, mat=M.board, bevel=0.005, vary=0.11, wobble=0.002)
    room.put(s)
    s = Shape("frame", 1)
    for x in (LEFT + 0.06, RIGHT - 0.02):
        timber(s, (x, WALL - 0.06, 0), (x, WALL - 0.06, 2.6), 0.15, 0.15, up=Y, mat=M.beam, vary=0.03)
    timber(s, (LEFT, WALL - 0.05, 2.47), (RIGHT, WALL - 0.05, 2.47), 0.15, 0.20, mat=M.beam, vary=0.0)
    timber(s, (LEFT, WALL - 0.03, 0.09), (RIGHT, WALL - 0.03, 0.09), 0.05, 0.18, mat=M.beam, vary=0.0)
    room.put(s)
    # Two beams across the room; the joists lie on them, into the room.
    s = Shape("beams", 1)
    timber(s, (LEFT, 7.86, 2.49), (RIGHT + 0.05, 7.86, 2.49), 0.20, 0.21, mat=M.beam, bevel=0.025, wobble=0.010, vary=0.0)
    timber(s, (LEFT, 5.2, 2.49), (RIGHT + 0.05, 5.2, 2.49), 0.20, 0.21, mat=M.beam, bevel=0.025, wobble=0.010, vary=0.0)
    room.put(s)
    room.joists(LEFT + 0.1, RIGHT, 3.0, WALL, CEILING + 0.03, wide=0.11, high=0.14, apart=0.72)
    # The floor: broad planks that run into the room, their ends staggered, nails at them.
    room.planks(LEFT, RIGHT, WALL, M["floor-plank"])
    room.backing("behind-boards", lambda x, z, out: back(x, z, out - 0.04), (LEFT - 0.1, 0, RIGHT + 0.1, 2.9), [], M.beam)
    room.backing("behind-front", lambda y, z, out: Vector((RIGHT + 0.045 - out, y, z)), (-1.0, 0, WALL + 0.1, 2.9), FRONT, M.beam, deep=0.12)
    room.dark(LEFT - 0.05, RIGHT + 0.10, -1.0, WALL + 0.02, 2.9, ("near", "left"))


def front(room):
    """The shop front in the right wall: a low wall of boards, two windows of sixteen panes between posts, a deep sill for show."""
    s = Shape("front", 1)
    x = RIGHT
    y0, z0, y1, z1 = FRONT[0][0], FRONT[0][1], FRONT[1][2], FRONT[0][3]
    for i in range(4):
        z = 0.10 + 0.205 * i
        timber(s, (x + 0.02, -1.0, z), (x + 0.02, WALL, z), 0.04, 0.198, mat=M.paint, bevel=0.005, vary=0.10, wobble=0.002)
    timber(s, (x + 0.05, -1.0, 2.40), (x + 0.05, WALL, 2.40), 0.10, 0.46, mat=M.beam, vary=0.0, bevel=0.015)
    for y in (FRONT[0][0] - 0.10, (FRONT[0][2] + FRONT[1][0]) / 2, FRONT[1][2] + 0.10):
        timber(s, (x + 0.03, y, 0), (x + 0.03, y, 2.3), 0.17, 0.17, up=X, mat=M.beam, vary=0.04, bevel=0.014)
    timber(s, (x - 0.13, y0 - 0.2, z0 - 0.03), (x - 0.13, y1 + 0.2, z0 - 0.03), 0.42, 0.055, mat=M.wood, vary=0.0, bevel=0.012)
    timber(s, (x + 0.02, -1.0, 0.80), (x + 0.02, WALL, 0.80), 0.09, 0.07, mat=M.beam, vary=0.0)
    for a, _, b, _ in FRONT:
        for k in (0, 0.25, 0.5, 0.75, 1):
            y = a + (b - a) * k
            wide = 0.060 if k in (0, 1) else 0.034
            timber(s, (x + 0.05, y, z0), (x + 0.05, y, z1), wide, 0.040, up=X, mat=M.beam, bevel=0.006, vary=0.03)
        for k in (0.004, 0.25, 0.5, 0.75, 0.996):
            z = z0 + (z1 - z0) * k
            timber(s, (x + 0.05, a, z), (x + 0.05, b, z), 0.040, 0.034, mat=M.beam, bevel=0.006, vary=0.03)
    room.put(s)
    # What stands on the sill, dark against the street.
    put = lambda shape, y, z=z0, dx=-0.14, turn=0.0, **k: room.put(shape, place(x + dx, y, z, turn=turn), **k)        # noqa: E731
    put(wares.plant(0.30, 0.17, 3, "leafy", 0.075, ("herb", "herb"), M.red), 8.16)
    put(wares.kettle(0.20, 0.10), 7.60, turn=-70)
    put(wares.boot(0.92, M.leather), 7.12, turn=-80)
    put(wares.boot(0.92, M.leather), 7.00, dx=-0.20, turn=-72)
    put(wares.crock(0.20, 0.085, M.glaze, None), 6.10)
    put(wares.plant(0.34, 0.20, 5, "fern", 0.080, ("herb", "herb")), 5.66)
    # A paper bill hung on the post, a bell on its spring over the way in.
    s = Shape("bell", 1)
    y = (FRONT[0][2] + FRONT[1][0]) / 2
    lathe(s, [(0.036, -0.055), (0.030, -0.040), (0.022, -0.010), (0.012, 0.0), (0.0, 0.002)], place(x - 0.17, y, 2.20), 18, M.brass, tint=0.0)
    tube(s, [(x - 0.06, y, 2.30), (x - 0.12, y, 2.33), (x - 0.17, y, 2.27), (x - 0.17, y, 2.20)], 0.006, 6, M["iron-dark"], 14)
    room.put(s)


def stock(room, hour):
    """The shelves and what is on them."""
    bays = wares.shelves(room, *SHELF, 0.0, TOPS, WALL - 0.02, DEEP, 5, M.paint)
    y = WALL - 0.02 - DEEP / 2 - 0.02
    face = WALL - 0.02 - DEEP + 0.09                              # where small things stand, near the edge
    a, b, c, d, e = [sum(bay) / 2 for bay in bays]
    at = lambda shape, x, z, y_=y, turn=0.0, **k: room.put(shape, place(x, y_, z, turn=turn), **k)            # noqa: E731
    low, mid, high, top = TOPS[1:]
    sweets = [("#d8423e", "#86253a"), ("#f0b63c", "#a96c33"), ("#6aa84c", "#3a6748"), ("#8a5530", "#52303a"), ("#f1e0b8", "#b59a92")]
    # The lowest row in sight.
    for i, x in enumerate((-0.27, -0.09, 0.09, 0.27)):
        at(wares.jar(0.235, 0.074, sweets[i], 0.72, "tin", 14, i), a + x, low, face + 0.02)
    for i, x in enumerate((-0.24, 0.0, 0.235)):
        at(wares.crock(0.23 + 0.03 * (i == 1), 0.095, add("salt-glaze", "#cfc6b8", "#8b8294") if i != 1 else M.clay,
            add("cobalt", "#4a6a9c", "#2c4070") if i != 1 else None), b + x, low, face + 0.03)
    at(wares.folded(5, 0.44, 0.26, 0.050, 1, [1, 5, 1, 2, 0]), c - 0.12, low)
    at(wares.tin(0.16, 0.055, ("#a8413c", "#642638")), c + 0.24, low, face)
    for i, x in enumerate((-0.27, -0.13, 0.01, 0.15, 0.28)):
        at(wares.tin(0.15 + 0.03 * (i % 2), 0.062, (("#3f7f78", "#28505a"), ("#c08a34", "#7a4c33"), ("#8c3b4a", "#54243c"))[i % 3], i, i == 3),
            d + x, low, face + 0.01)
    trap = goods.good("supplies", "spring-trap")
    goods.put(room, trap, e - 0.17, face + 0.05, low, 0.32, 14, 38, "wide")
    goods.put(room, trap, e + 0.18, face + 0.06, low, 0.31, -16, 30, "wide")
    # The middle row.
    at(wares.folded(4, 0.33, 0.26, 0.052, 2, [0, 5, 3, 1]), a - 0.165, mid)
    at(wares.folded(3, 0.31, 0.26, 0.055, 4, [2, 4, 5]), a + 0.18, mid)
    at(wares.books(0.42, 2), b - 0.12, mid, face + 0.09)
    at(wares.hourglass(0.24), b + 0.24, mid, face + 0.02)
    at(wares.kettle(0.22, 0.108), c - 0.13, mid, face + 0.05, 8)
    at(things.pot(0.085, 0.15, 3, M["iron-dark"], True), c + 0.20, mid, face + 0.05)
    for i, (dx, r, z, mat) in enumerate(((-0.16, 0.125, 0, None), (-0.155, 0.115, 0.092, None), (0.165, 0.12, 0, M["straw-old"]))):
        at(wares.coil(r, 0.0125, 4, mat, i), d + dx, mid + z, face + 0.08)
    at(wares.tin(0.12, 0.05, ("#5c6f9c", "#364069")), d + 0.17, mid + 0.092, face + 0.07)
    for i, dx in enumerate((-0.19, 0.12)):
        iron, glass = things.lantern(0.80, 7 + i, hour != "night")
        glass = things.unlit(glass) if hour == "night" else glass
        room.put(iron, place(e + dx, face + 0.06, mid + 0.315, turn=15 * i))
        room.put(glass, place(e + dx, face + 0.06, mid + 0.315, turn=15 * i), shadow=False)
    # The upper row: the flasks a store keeps, a find under its glass, boxes and rolled maps.
    flasks = ["potion-of-lesser-health", "potion-of-lesser-mana", "draught-of-vigor", "antidote", "emberward-tonic", "swiftwind-draught"]
    for i, name in enumerate(flasks):
        goods.put(room, goods.good("flasks", name), b - 0.29 + 0.115 * i, face + 0.02 + 0.03 * (i % 2), high, 0.165 if i != 0 else 0.150)
    at(wares.crate_box(0.34, 0.24, 0.17, 1, M.red), a - 0.17, high)
    at(wares.crate_box(0.25, 0.22, 0.12, 2, None), a - 0.15, high + 0.172, y, 5)
    at(things.basket(0.115, 0.105), a + 0.20, high, face + 0.06)
    s = Shape("maps", 1)
    for i in range(7):
        s.take(wares.scroll(0.30, 0.022, i, i), place(-0.14 + 0.048 * (i % 5), 0.05 * (i // 5), 0.17 + 0.01 * (i % 3), turn=90 * 0,
            roll=90 + (i * 37 % 11 - 5), tip=-6))
    room.put(s, place(c + 0.17, face + 0.06, high - 0.005))
    s = Shape("map-box", 1)
    for q in (-1, 1):
        block(s, (0, 0.07 * q, 0.065), (0.32, 0.016, 0.13), mat=M.wood, bevel=0.004)
        block(s, (0.155 * q, 0, 0.065), (0.016, 0.14, 0.13), mat=M.wood, bevel=0.004)
    room.put(s, place(c + 0.17, face + 0.07, high))
    at(wares.crock(0.17, 0.075, M.glaze, None), c - 0.25, high, face)
    at(wares.jar(0.20, 0.060, sweets[4], 0.7, "cloth", 0, 1), c - 0.10, high, face)
    # The find: a well of gravity on a red cushion.
    s = Shape("cushion", 1)
    s.part(0.0, smooth=True)
    ellipsoid(s, (0, 0, 0.030), X * 0.165, Y * 0.11, Z * 0.036, M.red, 30, 12)
    for q in ((-1, -1), (1, -1)):
        ellipsoid(s, (0.150 * q[0], 0.075 * q[1], 0.028), X * 0.016, Y * 0.016, Z * 0.016, M.brass, 10, 6)
    at(s, d + 0.02, high, face + 0.06)
    goods.put(room, goods.good("supplies", "gravity-well", 1.0), d + 0.02, face + 0.05, high + 0.055, 0.29, 0, 16, "wide")
    at(wares.jar(0.23, 0.066, ("#c9794f", "#7d443a"), 0.7, "cork", 10, 6), e - 0.25, high, face + 0.01)
    at(wares.jar(0.20, 0.072, ("#7f9a4e", "#46603f"), 0.7, "cloth", 0, 2), e - 0.08, high, face + 0.01)
    at(wares.books(0.24, 8, True, 0.20), e + 0.19, high, face + 0.10)
    # On top: a trunk, tents rolled up, the carriage as a model, a basket, a hat box.
    z = top + 0.10
    at(wares.trunk(0.52, 0.28, 0.27), a, z, y - 0.02)
    s = Shape("tents", 1)
    for i, (dx, dz, mat) in enumerate(((-0.10, 0, 2), (0.09, 0, 0), (0.0, 0.135, 3))):
        lathe(s, [(0.02, -0.25), (0.078, -0.25), (0.082, -0.24), (0.082, 0.24), (0.078, 0.25), (0.02, 0.25)],
            place(dx * 0, -dx * 0.95, 0.080 + dz, roll=90), 20, wares.blanket(mat), tint=0.0)
        for q in (-0.13, 0.13):
            lathe(s, [(0.0835, q - 0.012), (0.086, q - 0.012), (0.086, q + 0.012), (0.0835, q + 0.012)],
                place(dx * 0, -dx * 0.95, 0.080 + dz, roll=90), 20, M["leather-dark"], tint=0.0)
    at(s, b, z, y - 0.02)
    goods.put(room, goods.good("vehicles", "horse-carriage"), c + 0.10, y - 0.04, z, 0.74, 0, 0, "wide")
    s = Shape("hat-box", 1)
    lathe(s, [(0.16, 0.0), (0.16, 0.145)], None, 34, wares.blanket(5), tint=0.0)
    lathe(s, [(0.168, 0.135), (0.168, 0.185), (0.160, 0.192), (0.0, 0.195)], None, 34, wares.blanket(1), tint=0.0)
    tube(s, [(-0.169, 0, 0.10), (0, -0.169, 0.10), (0.169, 0, 0.10)], 0.004, 6, M.red, 24)
    at(s, d + 0.22, z, y - 0.02)
    at(things.basket(0.15, 0.13), e + 0.04, z, y - 0.02)


def hung(room):
    """What hangs from the beam before the shelves and on the wall beside them."""
    y, z = 7.74, 2.385
    hooks = Shape("hooks", 1)
    for i, x in enumerate((-2.02, -1.74, -1.36, 0.62, 0.92, 1.20, 1.52)):
        tube(hooks, [(x, y + 0.02, z + 0.03), (x, y, z), (x + 0.010, y - 0.012, z - 0.016), (x, y - 0.018, z - 0.006)], 0.005, 6, M["iron-dark"], 10)
    room.put(hooks)
    room.put(wares.ham(0.36, 1), place(-2.02, y, z, turn=20))
    room.put(wares.ham(0.32, 2), place(-1.74, y, z, turn=-30))
    room.put(wares.sausages(6, 1, 0.17, 0.115), place(-1.18, y, z + 0.005))
    room.put(wares.braid(0.40, 1), place(0.62, y, z))
    room.put(things.bundle("herb", 0.33, 2, 0.085), place(0.92, y, z))
    room.put(wares.pan(0.115, 0.17), place(1.20, y, z))
    room.put(wares.hung_coil(0.36, 0.17, 0.0105, 5), place(1.52, y, z))
    # On the wall to the right of the shelves.
    s = Shape("pegs", 1)
    timber(s, (1.56, WALL - 0.05, 2.12), (2.06, WALL - 0.05, 2.12), 0.03, 0.075, mat=M.beam, bevel=0.007, vary=0.0)
    for x in (1.68, 1.94):
        tube(s, [(x, WALL - 0.06, 2.12), (x, WALL - 0.16, 2.14)], 0.010, 8, M.wood, 4)
    room.put(s)
    room.put(wares.snowshoe(0.66, 0.23, 1), place(1.70, WALL - 0.13, 2.14, roll=4))
    room.put(wares.snowshoe(0.66, 0.23, 2), place(1.92, WALL - 0.155, 2.14, roll=-5))
    room.put(wares.broom(1.22), place(1.62, WALL - 0.16, 0.0, tip=-5, roll=-3))


def lamps(room, hour):
    lit = hour != "night"                                                          # by night one lantern on the counter does (store_scenes.py)
    iron, glass = things.lantern(1.15, 3, lit)
    glass = glass if lit else things.unlit(glass)
    room.put(iron, place(LAMP.x, LAMP.y, LAMP.z, turn=10))
    room.put(glass, place(LAMP.x, LAMP.y, LAMP.z, turn=10), shadow=False)
    iron, glass = things.lantern(1.05, 5, lit)                                     # a second one toward the door
    glass = glass if lit else things.unlit(glass)
    room.put(iron, place(*DOOR_LAMP, turn=-18))
    room.put(glass, place(*DOOR_LAMP, turn=-18), shadow=False)
    s = Shape("lamp-chain", 1)
    chain(s, DOOR_LAMP, DOOR_LAMP + Vector((0, 0.04, 0.24)), mat=M["iron-dark"])
    chain(s, LAMP, LAMP + Vector((0, 0.05, 0.42)), mat=M["iron-dark"])
    room.put(s)


def on_counter(room, hour):
    x0, x1, y0, y1 = COUNTER
    wares.counter(room, x0, x1, y0, y1, HIGH, 5, front=M.paint)
    top = lambda x, y=y0 + 0.16, turn=0.0, z=HIGH: place(x, y, z, turn=turn)                                      # noqa: E731
    if hour == "dusk":                                                             # the lanterns' place now
        room.put(wares.scales(0.33), top(0.285, y0 + 0.40, 6))
    if hour != "day":
        return
    room.put(wares.scales(0.33), top(0.06, y0 + 0.30, 6))
    s = Shape("coins", 1)
    for i, (dx, dy, n) in enumerate(((0, 0, 5), (0.045, 0.02, 3), (0.02, -0.04, 2), (0.09, -0.02, 1), (-0.05, -0.03, 1))):
        for k in range(n):
            lathe(s, [(0.0, 0.006 * k), (0.017, 0.006 * k), (0.017, 0.006 * k + 0.005), (0.0, 0.006 * k + 0.005)], place(dx + s.r(0.002), dy, 0), 14,
                M.brass, vary=0.1)
    room.put(s, top(-0.20, y0 + 0.12))
    room.put(wares.open_book(0.28, 0.21, 1), top(0.40, y0 + 0.20, -8))


def stove(room, hour):
    wares.stove(room, (STOVE.x, STOVE.y), turn=8)
    s = Shape("pipe", 1)
    for z0, z1 in ((0.98, 1.50), (1.50, 2.04), (2.04, 2.62)):
        lathe(s, [(0.075, z0), (0.075, z1), (0.083, z1 - 0.01), (0.083, z1 - 0.05), (0.075, z1 - 0.055)], place(STOVE.x, STOVE.y + 0.06, 0), 22,
            M["iron-dark"], tint=0.0)
    room.put(s)
    x, y, turn = (STOVE.x - 0.13, STOVE.y - 0.09, 12) if hour == "dusk" else (STOVE.x - 0.02, STOVE.y - 0.08, 196)     # at dusk hands are over it
    room.put(wares.kettle(0.20, 0.105, M.copper, 2), place(x, y, 1.004, turn=turn))
    s = Shape("hearth-plate", 1)                                                  # the sheet it stands on
    block(s, (STOVE.x, STOVE.y - 0.08, 0.008), (0.98, 0.92, 0.014), mat=M.iron, bevel=0.004, tint=-0.1)
    room.put(s)
    room.put(things.bucket(3), place(STOVE.x + 0.56, STOVE.y - 0.22, 0, turn=20, size=0.80))
    s = Shape("split-wood", 2)
    for i in range(7):
        s.take(things.log(0.36, 0.045, i), place(STOVE.x - 0.40 + 0.012 * i, STOVE.y - 0.62 + 0.045 * (i % 4), 0.045 + 0.075 * (i // 4),
            turn=84 + 5 * (i % 3), roll=i * 40))
    room.put(s)


def floor_things(room, hour):
    # A game of draughts on a barrel, two stools: someone has just got up.
    at = spot(190, 556, 5.55)
    room.put(things.barrel(0.62, 0.25, False, 2), place(at.x, at.y, 0))
    s = Shape("draughts", 1)
    block(s, (0, 0, 0.638), (0.42, 0.42, 0.024), mat=M.beam, bevel=0.006, tint=0.0)
    pale, dark = add("board-pale", "#ecd3a0", "#a58570"), M["leather-dark"]
    for i in range(8):
        for j in range(8):
            s.part(0.0, line=False)
            x, y = -0.18 + 0.045 * i, -0.18 + 0.045 * j
            s.face(s.add([(x, y, 0.651), (x + 0.045, y, 0.651), (x + 0.045, y + 0.045, 0.651), (x, y + 0.045, 0.651)]), pale if (i + j) % 2 else dark)
    for i, j, mat in ((1, 0, M.red), (3, 0, M.red), (5, 2, M.red), (2, 1, M.red), (4, 3, M.white), (0, 5, M.white), (3, 6, M.white), (5, 6, M.white),
            (6, 5, M.white), (7, 1, M.red)):
        lathe(s, [(0.0, 0.652), (0.017, 0.652), (0.017, 0.664), (0.0, 0.664)], place(-0.1575 + 0.045 * i, -0.1575 + 0.045 * j, 0), 14, mat, tint=0.0)
    room.put(s, place(at.x, at.y, 0, turn=18))
    room.put(wares.stool(0.43), place(at.x - 0.42, at.y + 0.24, 0, turn=20))
    room.put(wares.stool(0.43), place(at.x + 0.50, at.y - 0.10, 0, turn=70))
    # The rug where the customers stand, the dog on it.
    at = spot(716, 628, 5.35)
    room.put(wares.rug(2.05, 1.12), place(at.x, at.y, 0.0, turn=-4))
    at = spot(650, 640, 5.20)
    if hour == "night":                                                    # further back, where the window's bars keep most of the moon off it
        room.put(animals.shepherd(asleep=True), place(at.x - 0.10, at.y + 0.05, 0.014, turn=4, size=1.10))
    else:
        room.put(animals.shepherd(), place(at.x, at.y, 0.014, turn=9, size=1.10))
    # Open sacks and a barrel of apples by the shop front.
    at = spot(1120, 640, 5.00)
    room.put(wares.sack(0.50, 0.25, ("#a5673a", "#633b36"), 0.024, 1), place(at.x, at.y, 0))
    at = spot(1000, 690, 4.55)
    room.put(wares.sack(0.40, 0.22, ("#f2e6cc", "#bba59c"), 0.0, 2), place(at.x, at.y, 0))
    s = Shape("scoop", 1)
    lathe(s, [(0.030, -0.06), (0.034, 0.0), (0.030, 0.05), (0.0, 0.055)], place(0, 0, 0, roll=-62), 16, M.steel, tint=0.0)
    tube(s, [(0.045, 0, 0.026), (0.14, 0, 0.075)], 0.009, 8, M.wood, 4)
    room.put(s, place(at.x + 0.02, at.y - 0.04, 0.44, turn=30))
    at = spot(1178, 780, 3.95)
    room.put(wares.sack(0.44, 0.23, ("#d9b13e", "#8f6733"), 0.0, 3, ("#c4a57a", "#7f6150")), place(at.x, at.y, 0))
    at = spot(100, 800, 3.95)
    room.put(things.barrel(0.70, 0.27, False, 5), place(at.x, at.y, 0, turn=40))
    s = Shape("apples", 4)
    for i in range(34):
        a, r = 2.399 * i, 0.235 * math.sqrt((i + 0.5) / 34)
        c = Vector((r * math.cos(a), r * math.sin(a), 0.665 + 0.085 * (1 - (r / 0.235) ** 2) + s.r(0.008)))
        s.part(vary=0.08, smooth=True)
        ellipsoid(s, c, X * 0.045, Y * 0.045, Z * 0.041, M.red if i % 5 else M.herb, 16, 10)
        tube(s, [c + Z * 0.036, c + Vector((0.006, 0, 0.058))], 0.003, 5, M.bark, 3)
    room.put(s, place(at.x, at.y, 0))
    # A crate of flasks in straw, ready to go out; the camping goods beside it.
    at = spot(470, 838, 3.62)
    base = place(at.x, at.y, 0, turn=7)
    room.put(things.crate(0.50, 0.34, 0.22, 4), base)
    s = Shape("packing", 6)
    for i in range(110):
        x, y, a = s.rng.uniform(-0.21, 0.21), s.rng.uniform(-0.13, 0.13), s.rng.uniform(0, math.pi)
        tube(s, [(x - 0.05 * math.cos(a), y - 0.05 * math.sin(a), 0.17 + s.r(0.01)), (x, y, 0.20 + s.rng.uniform(0, 0.03)),
            (x + 0.05 * math.cos(a), y + 0.05 * math.sin(a), 0.17)],
            0.0032, 4, M.straw, 4, vary=0.16)
    room.put(s, base, ink=False)
    for i, (name, x, y) in enumerate((("potion-of-lesser-health", -0.15, 0.02), ("potion-of-lesser-mana", -0.01, 0.05),
        ("potion-of-lesser-health", 0.13, 0.0), ("potion-of-lesser-mana",
            0.07, -0.08), ("draught-of-vigor", -0.08, -0.08))):
        p = base @ Vector((x, y, 0.135))
        goods.put(room, goods.good("flasks", name), p.x, p.y, p.z, 0.165, 7)
    at = spot(828, 838, 3.62)
    goods.put(room, goods.good("supplies", "camping-supplies"), at.x, at.y, 0.0, 0.52, -10, 0, "wide")


def outside(room):
    """The street behind the shop front: the house across it, a lamp, a tree, more roofs, the hills over them."""
    country.ground(room, (2.6, 4.0, 60, 90), M.path, lambda x, y: -0.25 + 0.010 * max(0, x - 5))
    country.house(room, (10.6, 34.0, 0.0), -16, 5.2, 7.0, 2.6, 1, 2.9, 1, sign=M.red, door=1.2)
    country.house(room, (19.6, 46.0, 0.1), -26, 5.8, 7.0, 2.6, 1, 2.9, 2, tile="tile-old")
    country.lamp_post(room, (6.55, 20.5, -0.12), 2.9)
    country.tree(room, (16.0, 52.0, 0.1), 6.6, 2.6, 3, 1700)
    country.tree(room, (6.2, 24.0, -0.1), 3.9, 1.25, 5, 1500)
    country.bush(room, (4.85, 16.0, -0.2), (0.60, 0.45, 0.50), 2, 420, country.tones()["bloom"])
    # The dark lands' burning mountain stands out of sight here: over the roofs its fire would look like a house's.
    country.hills(room, (("hill", 120, 6.0, 0.05, 2), ("far-hill", 420, 30, 0.015, 3)), (0.1, 0.8), (0.62, 0.062))


def way(side, steep):
    """The way a light runs into the room: `side` degrees from straight at the eye toward the left, `steep` degrees down."""
    a, b = math.radians(side), math.radians(steep)
    return Vector((-math.sin(a) * math.cos(b), -math.cos(a) * math.cos(b), -math.sin(b)))


SUNS = {"day": way(114, 24), "dusk": way(103, 9.5), "night": way(74, 35)}


def lights(hour):
    for (y0, z0, y1, z1), power in zip(FRONT, (120, 120)):
        stage.lamp("sky", "AREA", (RIGHT + 0.22, (y0 + y1) / 2, (z0 + z1) / 2), power, (LEFT, (y0 + y1) / 2 - 0.4, 0.8), shape="RECTANGLE",
            size=y1 - y0 - 0.1, size_y=z1 - z0 - 0.1)
    stage.sun("day", SUNS["day"], 3.2, 0.6)
    stage.sun("dusk", SUNS["dusk"], 3.2, 0.8)
    stage.sun("moon", SUNS["night"], 3.2, 0.6)
    stage.lamp("fire", "AREA", STOVE + Vector((0.02, -0.34, 0.0)), 26, STOVE + Vector((0.5, -3.0, -0.5)), shape="DISK", size=0.20)
    stage.lamp("fire", "POINT", STOVE + Vector((0.02, -0.42, -0.02)), 9, shadow_soft_size=0.05)
    if hour == "day":
        stage.lamp("lamp", "POINT", LAMP + Vector((0, 0, -0.27)), 40, shadow_soft_size=0.05)
        stage.lamp("lamp", "POINT", HELD + Vector((0, 0, -0.23)), 30, shadow_soft_size=0.05)
        stage.lamp("lamp", "POINT", DOOR_LAMP + Vector((0, 0, -0.25)), 26, shadow_soft_size=0.05)
    else:
        import store_scenes
        store_scenes.lights(hour)
    at = spot(690, 650, 5.05)                                                      # the door's lamp on the rug: the dog is black
    stage.lamp("lamp", "POINT", (at.x + 0.5, at.y - 0.55, 1.05), 7 if hour != "night" else 3, shadow_soft_size=0.10)
    stage.lamp("fill", "AREA", (-1.4, 0.4, 2.4), 260, (-0.4, 8.0, 1.2), shape="RECTANGLE", size=4.2, size_y=1.8)


def build(region="oak", people=True, hour="day"):
    room = Room(region)
    lit, shade, mark, mark_shade = FLOORS[region]
    add("floor-plank", lit, shade, kind="wood", mark=mark, mark_shade=mark_shade, strength=0.8)
    del country.panes[:]
    shell(room)
    front(room)
    stock(room, hour)
    hung(room)
    lamps(room, hour)
    on_counter(room, hour)
    stove(room, hour)
    floor_things(room, hour)
    outside(room)
    if people:
        import store_people
        store_people.build(room, hour)
    lights(hour)
    return room


FLOORS = {"oak": ("#c1925f", "#745142", "#a97a4c", "#634239"), "sandstone": ("#d6a86e", "#8c6249", "#c2935b", "#7a533f"),
          "granite": ("#a98a6c", "#64504a", "#957659", "#554240"), "basalt": ("#926d5a", "#5e4545", "#7c5a4d", "#50393b")}


def facts(hour="day"):
    """What the painter must know of the room's shape (README.md)."""
    x, y, z = STOVE
    lamps_ = [[LAMP.x, LAMP.y, LAMP.z - 0.27, 1.0], [HELD.x, HELD.y, HELD.z - 0.23, 0.85], [DOOR_LAMP.x, DOOR_LAMP.y, DOOR_LAMP.z - 0.25, 0.70]]
    few = []
    small = [[SHELF[1] - 0.375 + dx, WALL - 0.25, TOPS[2] + 0.13, 0.5, 0.45, "#ffb85c"] for dx in (-0.19, 0.12)]
    more = {}
    if hour != "day":
        import store_scenes
        lamps_ = [[*at, share] for at, share in store_scenes.glasses(hour)]
        few = [[*at[:3], 0.85, 0.80 if hour == "night" else 0.42, "#ffb85c"] for at in lamps_]
        lamps_ += [] if hour == "night" else [[LAMP.x, LAMP.y, LAMP.z - 0.27, 0.85], [DOOR_LAMP.x, DOOR_LAMP.y, DOOR_LAMP.z - 0.25, 0.60]]
        small, more = [] if hour == "night" else small, store_scenes.MORE.get(hour, {})
    return {"wall": WALL, "sides": [LEFT, RIGHT], "openings": [{"side": "right", "rect": FRONT[1], "sky": 0.8, "air": 1.0, "bars": BARS},
            {"side": "right", "rect": FRONT[0], "sky": 0.8, "air": 1.0, "bars": BARS}],
        "suns": {k: list(v) for k, v in SUNS.items()},
        "lights": {"fire": {"at": [[x + 0.02, y - 0.36, z, 1.0]], "size": 0.7, "power": 1.5}, "lamp": {"at": lamps_, "size": 0.60, "power": 1.6}},
        "halos": few + [[*at[:3], 1.0, 1.0, "#ffb85c"] for at in lamps_[len(few):]] + small + [[x, y - 0.3, z, 0.7, 0.7, "#ff9a45"]],
        "steam": [{"at": [x + 0.17, y - 0.10, 1.16], "high": 46, "wide": 6, "turn": 1.0}], "dust": [500, 150, 1250, 700],
        "hours": {"dusk": {"out": {"from": [-0.62, -0.42, 0.50]}}, "night": {"out": {"shade": ["#5568b8", 0.46], "light": ["#8fa9ea", 0.60]},
            "air": ["#a9c0ff", 0.16]}},
        "moon": [1118, 92, 13.0], "stars": [1030, 0, 1280, 200],
        "clouds": [[1150, 118, 44, 1], [1236, 78, 52, 2], [1080, 70, 34, 3]], "panes": [list(p) for p in country.panes]} | more
