# The town's Blacksmith (GM6 step C1; the old room `countrySmithy`, Docs/Game/Survey/towns-trade.md, 8.2): a timbered smithy over rough
# stone, everything the old one had where it had it, for a window whose panels cover the picture from y 350 down: so the fire burns on a
# raised hearth, the anvil's face, the tools, the shields and every face lie above that line, and what lies below it (the dog, the logs,
# the chopping block) is for the larger picture and shows through the panels.
#
# The light is the room's story. By day it stands in the open door and falls through the small window; at dusk it lies long and red over
# the floor; at night the fire and two lanterns are all there is, and the moon in the doorway.
import math

from mathutils import Matrix, Vector

import kit
import stage
import things
from kit import Shape, X, Y, Z, block, bricks, chain, ellipsoid, lathe, place, rounded, stone, timber, tube
from room import Room
from stage import spot
from tones import M

WALL, LEFT, RIGHT, CEILING = 10.5, -4.75, 4.45, 2.62             # the back wall's distance, the side walls, the joists' underside
DOOR = (1.80, 0.0, 3.31, 2.05)                                   # the openings: x0, z0, x1, z1 on the back wall
WINDOW = (-1.19, 1.30, -0.57, 1.95)
FIRE = Vector((-2.33, 9.78, 1.06))                               # the fire's heart
HEARTH = 9.45                                                    # the forge's front
HAMMER_AT = Vector((-0.16, 8.45, 0.86))                          # the work on the anvil
LAMPS = [Vector((-0.14, 8.95, 2.30)), Vector((3.44, 9.95, 2.22))]     # where the lanterns' rings hang


def back(x, z, out):
    return Vector((x, WALL - out, z))


def left(y, z, out):
    return Vector((LEFT + out, y, z))


def shell(room):
    holes = [DOOR, WINDOW]
    room.backing("wall", back, (LEFT, 0, RIGHT, 1.55), holes, M.mortar)
    room.backing("lime", lambda x, z, out: back(x, z, out + 0.012), (LEFT, 1.55, RIGHT, 2.95), holes, M.plaster)
    room.backing("wall-left", left, (7.0, 0, WALL, 1.55), [], M.mortar)
    room.backing("lime-left", lambda y, z, out: left(y, z, out + 0.012), (7.0, 1.55, WALL, 2.95), [], M.plaster)
    room.stones("stones", back, [(LEFT, 0, WINDOW[0] - 0.10, 1.52), (WINDOW[0] - 0.10, 0, WINDOW[2] + 0.10, WINDOW[1] - 0.12),
        (WINDOW[2] + 0.10, 0, DOOR[0] - 0.14, 1.52),
                                 (DOOR[2] + 0.14, 0, RIGHT, 1.52)], seed=2)
    room.stones("stones-left", left, [(8.6, 0, WALL - 0.03, 1.52)], seed=3)
    # The frame: a rail on the stones, posts, braces, the plate under the joists.
    s = Shape("frame", 1)
    out = WALL - 0.055
    for x0, x1 in ((LEFT, WINDOW[0] - 0.10), (WINDOW[2] + 0.10, DOOR[0] - 0.16), (DOOR[2] + 0.16, RIGHT)):
        timber(s, (x0, out, 1.565), (x1, out, 1.565), 0.13, 0.12, mat=M.beam)
    timber(s, (LEFT, out - 0.02, 2.53), (RIGHT, out - 0.02, 2.53), 0.17, 0.19, mat=M.beam, wobble=0.008)
    for x in (LEFT + 0.08, -0.46, 4.30):
        timber(s, (x, out + 0.005, 1.62), (x, out + 0.005, 2.44), 0.12, 0.125, up=Y, mat=M.beam)
    for (x0, z0), (x1, z1) in (((-0.38, 1.80), (0.06, 2.42)), ((4.22, 1.80), (3.80, 2.42)), ((-4.60, 1.75), (-4.0, 2.42))):
        timber(s, (x0, out + 0.02, z0), (x1, out + 0.02, z1), 0.10, 0.10, up=Y, mat=M.beam)
    timber(s, (LEFT + 0.055, 7.0, 1.565), (LEFT + 0.055, WALL, 1.565), 0.13, 0.12, mat=M.beam)
    timber(s, (LEFT + 0.06, 9.95, 1.62), (LEFT + 0.06, 9.95, 2.6), 0.12, 0.125, up=Y, mat=M.beam)
    room.put(s)
    # The great beam across the room, and the joists on it.
    s = Shape("tie", 1)
    timber(s, (LEFT, 9.15, 2.49), (RIGHT, 9.15, 2.49), 0.24, 0.25, mat=M.beam, bevel=0.03, wobble=0.012, vary=0.0)
    timber(s, (LEFT + 1.50, 9.15, 1.86), (LEFT + 0.80, 9.15, 2.42), 0.13, 0.13, up=Y, mat=M.beam)
    room.put(s)
    room.joists(LEFT + 0.1, RIGHT, 5.0, WALL, CEILING)
    # The floor: earth, flags round the forge and the anvil, straw by the door and the logs.
    room.floor(-6, 0.5, 6, WALL + 0.05, M.floor)
    room.flags((-4.7, 7.2, 1.1, 9.6), lambda x, y: y > 7.55 + 0.35 * math.sin(3.1 * x) - 0.10 * (x + 2) and not (x > 0.55 and y > 9.2))
    # Flags lie about the rest of the floor where feet go, the earth between them.
    room.flags((-4.4, 2.3, 4.3, 7.2), lambda x, y: math.sin(1.9 * x + 0.9 * y + 0.4) + math.sin(1.3 * y - 1.1 * x + 2.0) + 0.35 * math.sin(5 * x + 3 * y) > 0.72, seed=4)
    room.dark(LEFT - 0.05, RIGHT + 0.05, -1.0, WALL, 3.0)


def openings(room):
    x0, _, x1, z1 = DOOR
    s = Shape("door-frame", 1)
    y = WALL - 0.03
    for x in (x0 - 0.085, x1 + 0.085):
        timber(s, (x, y, 0), (x, y, z1 + 0.02), 0.20, 0.17, up=Y, mat=M.beam, wobble=0.006, bevel=0.018, vary=0.03)
    timber(s, (x0 - 0.30, y - 0.02, z1 + 0.115), (x1 + 0.30, y - 0.02, z1 + 0.115), 0.24, 0.21, mat=M.beam, bevel=0.022, wobble=0.008, vary=0.0)
    timber(s, (x0 - 0.02, WALL + 0.10, 0.012), (x1 + 0.02, WALL + 0.10, 0.012), 0.30, 0.055, mat=M.wood, vary=0.0)
    for x in (x0 - 0.085, x1 + 0.085):                                        # the pegs
        for z in (z1 + 0.07, z1 + 0.16):
            ellipsoid(s, (x, y - 0.142, z), X * 0.014, Z * 0.014, Y * 0.008, M.wood, 8, 4)
    room.put(s)
    room.put(things.horseshoe(0.19, metal=M.steel), place((x0 + x1) / 2, y - 0.152, z1 + 0.125))
    # The door itself, thrown open outward against the yard.
    s = Shape("door-leaf", 1)
    wide = (x1 - x0) - 0.03
    for i in range(6):
        x = wide * (i + 0.5) / 6
        timber(s, (x, 0, 0.03), (x, 0, z1 - 0.03 + s.r(0.006)), wide / 6 - 0.008, 0.036, up=Y, mat=M.wood, bevel=0.007, vary=0.12)
    for z in (0.34, 1.66):
        timber(s, (0.03, -0.034, z), (wide - 0.04, -0.034, z), 0.032, 0.13, mat=M.wood, bevel=0.008)
        timber(s, (0.0, -0.054, z), (wide * 0.72, -0.054, z), 0.010, 0.045, mat=M["iron-dark"], bevel=0.003)
    timber(s, (0.10, -0.034, 0.44), (wide - 0.16, -0.034, 1.56), 0.030, 0.12, up=Y, mat=M.wood, bevel=0.008)
    room.put(s, place(x1 - 0.01, WALL + 0.31, 0, turn=72))
    # The window: a deep frame, a cross, six small lights; a sill with a pot of herbs.
    x0, z0, x1, z1 = WINDOW
    s = Shape("window", 1)
    for a, b in (((x0 - 0.05, z0 - 0.09), (x0 - 0.05, z1 + 0.10)), ((x1 + 0.05, z0 - 0.09), (x1 + 0.05, z1 + 0.10))):
        timber(s, (a[0], WALL - 0.05, a[1]), (b[0], WALL - 0.05, b[1]), 0.14, 0.11, up=Y, mat=M.beam, vary=0.04)
    timber(s, (x0 - 0.13, WALL - 0.055, z1 + 0.06), (x1 + 0.13, WALL - 0.055, z1 + 0.06), 0.15, 0.13, mat=M.beam, vary=0.03)
    timber(s, (x0 - 0.15, WALL - 0.085, z0 - 0.045), (x1 + 0.15, WALL - 0.085, z0 - 0.045), 0.24, 0.085, mat=M.wood, vary=0.03)
    y = WALL + 0.12
    for t in (0.5,):
        timber(s, (x0 + (x1 - x0) * t, y, z0), (x0 + (x1 - x0) * t, y, z1), 0.034, 0.034, up=Y, mat=M.wood, bevel=0.006, vary=0.03)
    for t in (0.36, 0.70):
        timber(s, (x0, y, z0 + (z1 - z0) * t), (x1, y, z0 + (z1 - z0) * t), 0.030, 0.030, mat=M.wood, bevel=0.006, vary=0.03)
    room.put(s)
    pot = things.pot(0.066, 0.105, seed=2)
    room.put(pot, place(x1 - 0.12, WALL - 0.10, z0))
    s = Shape("sprouts", 3)
    for i in range(13):
        a = 2.4 * i
        s.part(vary=0.18)
        tip = Vector((0.085 * math.cos(a) * s.rng.uniform(0.4, 1.0), 0.07 * math.sin(a), s.rng.uniform(0.09, 0.19)))
        path, share = kit.spline_path([Vector((0, 0, 0)), tip * 0.5 + Z * 0.04, tip], 8)
        kit.sweep(s, path, Y, lambda k: kit.oval(0.003, 0.003 + 0.017 * math.sin(math.pi * share[k]) ** 1.2, 6), mat=M.herb)
    room.put(s, place(x1 - 0.12, WALL - 0.10, z0 + 0.09))
    room.put(things.jug(0.17, mat=M.glaze), place(x0 + 0.13, WALL - 0.10, z0, turn=200))


def forge(room):
    cx, half, top = FIRE.x, 0.98, 0.86
    front = lambda x, z, out: Vector((x, HEARTH - out, z))                                              # noqa: E731
    # The foot: rough stones round an ash hole, a dressed slab for the hearth.
    s = Shape("forge-core", 1)
    s.part(0.0)
    for a, b in ((cx - half, cx - 0.36), (cx + 0.36, cx + half)):
        s.face(s.add([front(a, 0, 0), front(b, 0, 0), front(b, top - 0.06, 0), front(a, top - 0.06, 0)]), M.mortar)
    s.face(s.add([front(cx - 0.36, 0.50, 0), front(cx + 0.36, 0.50, 0), front(cx + 0.36, top - 0.06, 0), front(cx - 0.36, top - 0.06, 0)]), M.mortar)
    for side in (-1, 1):
        s.face(s.add([Vector((cx + side * half, HEARTH, 0)), Vector((cx + side * half, WALL, 0)), Vector((cx + side * half, WALL, 1.6)),
            Vector((cx + side * half, HEARTH, 1.6))]), M.mortar)
        s.part(-0.35)
        s.face(s.add([Vector((cx + side * 0.36, HEARTH, 0)), Vector((cx + side * 0.36, WALL - 0.3, 0)), Vector((cx + side * 0.36, WALL - 0.3, 0.5)),
            Vector((cx + side * 0.36, HEARTH, 0.5))]), M.mortar)
    s.part(-0.4)
    s.face(s.add([Vector((cx - 0.36, WALL - 0.3, 0)), Vector((cx + 0.36, WALL - 0.3, 0)), Vector((cx + 0.36, WALL - 0.3, 0.5)),
        Vector((cx - 0.36, WALL - 0.3, 0.5))]), M.coal)
    s.face(s.add([Vector((cx - 0.36, HEARTH, 0.5)), Vector((cx + 0.36, HEARTH, 0.5)), Vector((cx + 0.36, WALL - 0.3, 0.5)),
        Vector((cx - 0.36, WALL - 0.3, 0.5))]), M.coal)
    room.put(s)
    room.stones("forge-foot", front, [(cx - half, 0, cx - 0.40, top - 0.07), (cx + 0.40, 0, cx + half, top - 0.07),
        (cx - 0.40, 0.56, cx + 0.40, top - 0.07)], wide=0.30, tall=0.20, seed=5)
    s = Shape("forge-side", 6)
    bricks(s, (HEARTH, 0.0, WALL, 1.62), lambda y, z, out: Vector((cx + half + out, y, z)), mat=M.brick, depth=0.020)
    room.put(s)
    s = Shape("ash-arch", 1)
    for i in range(7):                                                                                  # the ash hole's small arch
        a0, a1 = math.pi * (i + 0.04) / 7, math.pi * (i + 0.96) / 7
        ring = [(cx + r * math.cos(a) * 1.0, 0.30 + r * 0.72 * math.sin(a)) for r, a in ((0.36, a0), (0.36, a1), (0.50, a1), (0.50, a0))]
        stone(s, rounded(ring, 0.004, 0.012, 2), front, 0.055, M.brick, vary=0.12, bulge=0.0)
    room.put(s)
    s = Shape("hearth", 1)
    for a, b in ((cx - half - 0.06, cx - 0.34), (cx - 0.33, cx + 0.42), (cx + 0.43, cx + half + 0.06)):
        block(s, ((a + b) / 2, HEARTH + 0.42, top - 0.035), (b - a - 0.012, 1.0, 0.095), mat=M.flag, bevel=0.016, jitter=0.004)
    room.put(s)
    # Two piers of brick, a low arch between them over the fire, its back wall black.
    spring, rise, inner = 1.20, 0.27, 0.70

    def under_arch(x, z):
        u = (x - cx) / inner
        return abs(u) < 1 and z < spring + rise * math.sqrt(1 - u * u)
    s = Shape("forge-brick", 1)
    bricks(s, (cx - half, top + 0.012, cx + half, 1.62), front, mat=M.brick, keep=lambda x0, z0, x1, z1: not any(
        under_arch(x + d, z - 0.12 * (z > spring)) for x in (x0, x1, (x0 + x1) / 2) for z in (z0, z1) for d in (0,)), depth=0.022)
    for i in range(17):
        a0, a1 = math.pi * (i + 0.05) / 17, math.pi * (i + 0.95) / 17
        ring = [(cx + (inner + k) * math.cos(a), spring + (rise + k) * math.sin(a)) for k, a in ((0.0, a0), (0.0, a1), (0.125, a1), (0.125, a0))]
        stone(s, rounded(ring, 0.0, 0.010, 2), front, 0.040, M.brick, vary=0.18, bulge=0.0)
    room.put(s)
    # the mortar behind the bricks, the vault's inside
    s = Shape("forge-face", 1)
    n = 24
    lower = [(cx + inner * math.cos(math.pi * i / n), spring + rise * math.sin(math.pi * i / n)) for i in range(n + 1)]
    s.part(0.0)
    for (ax, az), (bx, bz) in zip(lower, lower[1:]):
        s.face(s.add([front(ax, az, 0), front(bx, bz, 0), front(bx, 1.64, 0), front(ax, 1.64, 0)]), M.mortar)
    for side in (-1, 1):
        s.face(s.add([front(cx + side * inner, top, 0), front(cx + side * half, top, 0), front(cx + side * half, 1.64, 0),
            front(cx + side * inner, 1.64, 0)]), M.mortar)
        s.part(-0.1)
        s.face(s.add([front(cx + side * inner, top, 0), front(cx + side * inner, spring, 0), Vector((cx + side * inner * 0.9, WALL - 0.12, spring)),
            Vector((cx + side * inner * 0.9, WALL - 0.12, top))]), M.brick)
    s.part(-0.2)
    for (ax, az), (bx, bz) in zip(lower, lower[1:]):
        s.face(s.add([front(ax, az, 0), front(bx, bz, 0), Vector((cx + (bx - cx) * 0.9, WALL - 0.12, bz)),
            Vector((cx + (ax - cx) * 0.9, WALL - 0.12, az))]), M.brick)
    room.put(s)
    s = Shape("forge-back", 1)
    bricks(s, (cx - inner, top, cx + inner, spring + rise), lambda x, z, out: Vector((x, WALL - 0.13 - out, z)), mat=M.brick, depth=0.012, vary=0.2)
    s.part(-0.3)
    s.face(s.add([Vector((cx - inner, WALL - 0.13, top)), Vector((cx + inner, WALL - 0.13, top)), Vector((cx + inner, WALL - 0.13, 1.6)),
        Vector((cx - inner, WALL - 0.13, 1.6))]), M.coal)
    room.put(s)
    # The mantel, a beam as thick as a man's thigh, and what stands on it.
    s = Shape("mantel", 1)
    timber(s, (cx - half - 0.14, HEARTH - 0.07, 1.70), (cx + half + 0.14, HEARTH - 0.07, 1.70), 0.24, 0.17, mat=M.beam, bevel=0.022, wobble=0.008,
        vary=0.0)
    for side in (-1, 1):
        x = cx + side * (half - 0.06)
        s.part(0.05)
        profile = [(0.0, 1.615), (-0.17, 1.615), (-0.155, 1.56), (-0.08, 1.50), (-0.03, 1.40), (0.0, 1.38)]
        a, b = (s.add([(x + d, HEARTH + y, z) for y, z in profile]) for d in (-0.055, 0.055))
        s.bridge(a, b, M.beam)
        s.face(a, M.beam)
        s.face(b[::-1], M.beam)
    room.put(s)
    # The hood: lime over brick, black with years of smoke at its foot and its top, a corner where the lime has come off.
    low, high, z0, z1 = 0.99, 0.44, 1.785, 2.80
    s = Shape("hood", 1)
    s.part(-0.10, smooth=False)
    rows = []
    for i in range(9):
        t = i / 8
        k = low + (high - low) * (t ** 0.86)
        y = HEARTH + 0.02 + 0.52 * t ** 0.9
        rows.append(s.add([(cx - k, WALL, z0 + (z1 - z0) * t), (cx - k, y + 0.03, z0 + (z1 - z0) * t), (cx - k + 0.03, y, z0 + (z1 - z0) * t),
                           (cx + k - 0.03, y, z0 + (z1 - z0) * t), (cx + k, y + 0.03, z0 + (z1 - z0) * t), (cx + k, WALL, z0 + (z1 - z0) * t)]))
    for r0, r1 in zip(rows, rows[1:]):
        s.bridge(r0, r1, M.plaster, closed=False)
    room.put(s)

    def on_hood(x, z, out):
        t = min(max((z - z0) / (z1 - z0), 0), 1)
        return Vector((x, HEARTH + 0.02 + 0.52 * t ** 0.9 - out, z))
    s = Shape("hood-brick", 4)
    for px, pz, size in ((cx + 0.60, 1.99, 0.24), (cx - 0.38, 2.22, 0.18)):
        bricks(s, (px - size, pz - size * 0.55, px + size, pz + size * 0.55), on_hood, mat=M.brick, depth=0.010,
               keep=lambda x0, z0_, x1, z1_: ((x0 + x1) / 2 - px) ** 2 / size ** 2 + ((z0_ + z1_) / 2 - pz) ** 2 / (size * 0.5) ** 2 < 0.8)
    room.put(s)
    s = Shape("hood-band", 1)
    for t in (0.06, 0.62):
        k, z = low + (high - low) * (t ** 0.86) + 0.008, z0 + (z1 - z0) * t
        y = HEARTH + 0.02 + 0.52 * t ** 0.9 - 0.012
        block(s, (cx, y, z), (2 * k, 0.016, 0.055), mat=M["iron-dark"], bevel=0.005, tint=0.0)
        for i in range(9):
            ellipsoid(s, (cx - k + 0.06 + (2 * k - 0.12) * i / 8, y - 0.010, z), X * 0.011, Z * 0.011, Y * 0.007, M.iron, 8, 4)
    room.put(s)
    shelf = 1.785
    room.put(things.jug(0.23), place(cx - 0.72, HEARTH - 0.10, shelf, turn=160))
    room.put(things.pot(0.075, 0.105, seed=1, mat=M.glaze, lid=True), place(cx - 0.50, HEARTH - 0.10, shelf))
    dish, light = things.candle()
    room.put(dish, place(cx + 0.72, HEARTH - 0.11, shelf))
    room.put(light, place(cx + 0.72, HEARTH - 0.11, shelf), shadow=False)
    room.put(things.horseshoe(0.12), place(cx + 0.10, HEARTH - 0.20, 1.70))
    # The fire: coals heaped on the hearth, embers between them, three flames in one another.
    s = Shape("coals", 2)
    for i in range(210):
        a, r = s.rng.uniform(0, 2 * math.pi), math.sqrt(s.rng.random())
        x, y = cx + 0.60 * r * math.cos(a), FIRE.y + 0.05 + 0.30 * r * math.sin(a)
        z = top + 0.015 + 0.085 * (1 - r * r) + s.r(0.012)
        size = s.rng.uniform(0.022, 0.042)
        hot = s.rng.random() < 0.55 * (1.15 - r)
        block(s, (x, y, z), (size, size * s.rng.uniform(0.7, 1.1), size * s.rng.uniform(0.6, 0.9)),
            Matrix.Rotation(s.rng.uniform(0, 3), 3, "Z") @ Matrix.Rotation(s.r(0.7), 3, "X"),
              M["ember"] if hot else M.coal, bevel=size * 0.22, vary=0.2)
    room.put(s)
    fire = Shape("fire", 1)
    rng = fire.rng
    for mat, count, tall, wide, y, spread in (("flame-out", 11, 0.42, 0.21, 0.10, 0.50), ("flame-mid", 9, 0.31, 0.155, 0.0, 0.42),
            ("flame-in", 6, 0.19, 0.115, -0.09, 0.27)):
        for i in range(count):
            u = (i + 0.5) / count * 2 - 1
            high_ = tall * (1 - 0.50 * u * u) * rng.uniform(0.72, 1.12)
            tongue = things.flame(high_, wide * rng.uniform(0.85, 1.15), lean=0.05 * u * -1 + rng.uniform(-0.035, 0.035), mat=mat,
                seed=i * 7 + len(mat), turns=rng.choice((-1, 1)))
            fire.take(tongue, place(cx + u * spread, FIRE.y + 0.02 + y + rng.uniform(-0.015, 0.015), top + 0.035))
    room.put(fire, shadow=False)
    # Irons heating in it, their handles out over the hearth's edge.
    s = Shape("irons", 1)
    for x, turn, long_ in ((cx + 0.30, 0.16, 0.95), (cx + 0.42, 0.30, 0.82)):
        a, b = Vector((x, FIRE.y - 0.06, top + 0.085)), Vector((x + turn, FIRE.y - long_ * 0.62, top + 0.055))
        tube(s, [b, a.lerp(b, 0.42)], 0.0095, 8, M["iron-dark"])
        tube(s, [a.lerp(b, 0.42), a], 0.0095, 8, M["ember"])
    room.put(s)


def bellows(room):
    """The great bellows left of the forge on their stand, the pole over them, its rope hanging to the apprentice's hand."""
    at = place(-3.93, 9.52, 1.13, turn=-5, tip=17)
    room.put(things.bellows(length=1.02, wide=0.62, open_=0.42, folds=4), at)
    s = Shape("bellows-stand", 1)
    for x in (-4.36, -3.70):
        for y in (9.24, 9.86):
            timber(s, (x, y, 0), (x, y, 1.02 if x > -4 else 0.94), 0.085, 0.085, up=Y, mat=M.wood)
    timber(s, (-4.44, 9.24, 0.86), (-3.60, 9.24, 0.92), 0.05, 0.085, mat=M.wood)
    timber(s, (-4.40, 9.24, 0.30), (-3.64, 9.24, 0.30), 0.05, 0.07, mat=M.wood)
    room.put(s)
    s = Shape("bellows-pole", 1)
    a, b = Vector((-4.52, 9.20, 2.16)), Vector((-2.74, 8.72, 2.30))
    tube(s, [a, a.lerp(b, 0.5) + Z * 0.02, b], 0.026, 10, M.wood, 14)
    lathe(s, [(0.036, -0.03), (0.036, 0.03)], place(-3.80, 9.04, 2.235, tip=0, roll=84, turn=-12), 12, M["iron-dark"])
    chain(s, (-3.80, 9.04, 2.26), (-3.80, 9.08, 2.60), mat=M.iron)
    chain(s, a + Vector((0.05, 0, -0.02)), (-4.45, 9.42, 1.40), mat=M.iron)
    room.put(s)
    return b


def wall_things(room):
    # The tools on their rail between the window and the smith.
    x0, x1, z = -0.38, 0.38, 2.03
    y = WALL - 0.075
    room.put(things.rail(x1 - x0), place((x0 + x1) / 2, y, z))
    pegs = [x0 + (x1 - x0) * (i + 0.5) / 6 for i in range(6)]
    hung = [("tongs", 0.46, 0.085, 0.0), ("tongs", 0.40, 0.060, 3.0), None, None, ("hammer", 0.34, 0.15, 0), ("tongs", 0.50, 0.10, -3.0)]
    for peg, tool in zip(pegs, hung):
        if tool is None:
            continue
        if tool[0] == "tongs":
            room.put(things.tongs(tool[1], tool[2], seed=round(tool[1] * 100)), place(peg, y - 0.070, z - 0.005, roll=tool[3]))
        elif tool[0] == "hammer":
            room.put(things.hammer(tool[1], (tool[2], 0.050, 0.054), seed=round(tool[1] * 100)),
                place(peg, y - 0.075, z + 0.035 - tool[1] + 0.02) @ Matrix.Identity(4))
        else:
            room.put(things.horseshoe(tool[1]), place(peg, y - 0.058, z - 0.060))
    room.put(things.heater(0.46, 0.56), place(1.26, WALL - 0.075, 2.02))
    room.put(things.round_shield(0.46), place(1.22, WALL - 0.10, 1.40))
    # The rack behind the smith: what is for sale.
    at = place(1.10, 9.62, 0, turn=-4)
    room.put(things.rack(0.92, 1.16), at)
    for x, thing, lean in ((-0.38, things.sword(1.04, seed=1), 3), (-0.20, things.sword(0.92, 0.060, 0.18, seed=2, grip=M.red), 2),
        (0.03, things.mace(0.80), 0),
                           (0.21, things.sword(0.84, 0.066, 0.17, seed=4), 0), (0.38, things.sword(1.02, 0.048, 0.25, seed=3), -3)):
        room.put(thing, at @ place(x, -0.085, 0.175, tip=-3, roll=lean))
    # Right of the door: scythe and fork, a yoke of herbs from the beam, a lantern on a hook.
    room.put(things.scythe(), place(3.92, 10.10, 0.0, turn=172, tip=6, roll=2))
    room.put(things.fork(), place(4.08, 10.20, 0.0, tip=-6, roll=3))
    for x, y_, kind, long_, seed in ((3.12, 9.00, "herb", 0.36, 1), (3.34, 8.99, "herb-dry", 0.32, 2), (3.56, 9.02, "herb", 0.37, 4)):
        room.put(things.bundle(kind, long_, seed), place(x, y_, 2.36))
    # On the great beam, left: a coil of rope and horseshoes waiting.
    s = Shape("coil", 1)
    for i in range(4):
        r = 0.115 + 0.006 * (i % 2)
        points = [(-0.62 + r * math.cos(a), 9.01 - 0.012 * i, 2.22 + r * 1.35 * math.sin(a)) for a in (2 * math.pi * k / 24 for k in range(25))]
        tube(s, points, 0.0115, 8, M.rope, 40)
    tube(s, [(-0.62, 8.99, 2.40), (-0.62, 8.94, 2.42)], 0.010, 6, M["iron-dark"])
    room.put(s)


def lanterns(room):
    for i, at in enumerate(LAMPS):
        iron, glass = things.lantern(1.0 if i == 0 else 0.92, seed=i)
        room.put(iron, place(at.x, at.y, at.z, turn=20 * i))
        room.put(glass, place(at.x, at.y, at.z, turn=20 * i), shadow=False)
    s = Shape("lantern-hooks", 1)
    chain(s, LAMPS[0] + Z * 0.0, (LAMPS[0].x, LAMPS[0].y + 0.08, 2.40), mat=M["iron-dark"])
    x, y, z = LAMPS[1]
    tube(s, [(x, WALL - 0.10, z + 0.02), (x, y + 0.10, z + 0.06), (x, y, z + 0.03), (x, y - 0.03, z + 0.01), (x, y - 0.01, z - 0.005)], 0.0085, 8,
        M["iron-dark"], 18)
    room.put(s)


def floor_things(room):
    # By the anvil: the trough of water with irons cooling in it.
    room.put(things.barrel(0.93, 0.30), place(-0.99, 8.72, 0, turn=12))
    s = things.tongs(0.40, 0.09, 0.42, seed=8)
    room.put(s, place(-1.10, 8.60, 1.10, roll=196, tip=8))
    room.put(things.sword(0.95, 0.055, 0.20, seed=9), place(-0.86, 8.76, 0.32, roll=9, tip=-4))
    room.put(things.anvil(), place(HAMMER_AT.x + 0.02, HAMMER_AT.y, 0, turn=5))
    # Lying in the anvil's shadow: a bucket, off-cuts; a heap of coal by the forge.
    room.put(things.bucket(), place(-0.62, 7.62, 0, turn=30))
    s = Shape("coal-heap", 3)
    for i in range(150):
        a, r = s.rng.uniform(0, 2 * math.pi), math.sqrt(s.rng.random())
        size = s.rng.uniform(0.035, 0.075)
        x, y_ = -4.02 + 0.40 * r * math.cos(a), 8.70 + 0.26 * r * math.sin(a)
        block(s, (x, y_, 0.02 + 0.22 * (1 - r) + s.r(0.01)), (size, size * 0.9, size * 0.75),
            Matrix.Rotation(s.rng.uniform(0, 3), 3, "Z") @ Matrix.Rotation(s.r(0.8), 3, "X"),
              M.coal, bevel=size * 0.2, vary=0.35, edge=0.25)
    room.put(s)
    # Near the eye: the chopping block with its axe, the logs.
    at = spot(108, 706, 4.40)
    room.put(things.stump(0.215, 0.36), place(at.x, at.y, 0))
    room.put(things.axe(0.70), place(at.x + 0.03, at.y - 0.03, 0.40) @ Matrix.Rotation(math.radians(-128), 4,
        "Y") @ Matrix.Translation((0.135, 0, -0.655)))
    s = Shape("chips", 5)
    for i in range(38):
        a, r = s.rng.uniform(0, 2 * math.pi), s.rng.uniform(0.26, 0.62)
        block(s, (at.x + r * math.cos(a), at.y + r * math.sin(a) * 0.9, 0.006), (s.rng.uniform(0.03, 0.08), s.rng.uniform(0.012, 0.03), 0.009),
            Matrix.Rotation(s.rng.uniform(0, 3), 3, "Z"), M.cut,
              bevel=0.003, vary=0.15)
    room.put(s)
    at = spot(1100, 716, 4.28)
    rows = ((0.0, 5), (0.5, 4), (0.0, 4), (0.5, 3), (1.0, 2))
    r = 0.082
    for row, (shift, count) in enumerate(rows):
        for i in range(count):
            x = at.x + 0.10 + (i + shift) * r * 2.04
            if x > at.x + 1.0:
                continue
            room.put(things.log(0.50, r * (0.96 + 0.05 * ((i * 7 + row * 3) % 3)), seed=row * 10 + i),
                place(x, at.y + 0.02 * ((i + row) % 3), r + row * r * 1.74, roll=(i * 53 + row * 31) % 360))
    s = Shape("log-stake", 1)
    timber(s, (at.x - 0.01, at.y + 0.12, 0), (at.x - 0.04, at.y + 0.12, 0.74), 0.05, 0.05, up=Y, mat=M.wood)
    room.put(s)
    for area, count, seed in (((0.4, 3.4, 3.6, 5.6), 90, 1), ((1.6, 6.6, 4.2, 10.0), 90, 2), ((-3.2, 3.2, 0.2, 6.6), 60, 3),
            ((-1.7, 5.2, -0.3, 6.1), 70, 4)):
        room.put(things.straws(area, count, seed), ink=False)
    # A cart wheel waiting for its tyre, and a crate of shoes.
    at = spot(1004, 722, 4.30)
    room.put(things.wheel(0.35), place(at.x, at.y, 0.345, turn=-24, tip=-13))
    at = spot(770, 822, 3.42)
    base = place(at.x, at.y, 0, turn=9)
    room.put(things.crate(), base)
    for i, (x, y, z, turn, tip, roll) in enumerate((
            (-0.15, -0.02, 0.235, 14, -62, 20), (-0.02, 0.05, 0.255, -30, -48, -40), (0.13, -0.03, 0.245, 40, -66, 70),
            (0.05, -0.08, 0.250, 5, -30, 160), (0.17, 0.07, 0.250, -15, -40, 10), (-0.17, 0.09, 0.240, 60, -50, 30))):
        room.put(things.horseshoe(0.135, i, M.steel if i % 3 == 0 else None), base @ place(x, y, z, turn, tip, roll))
    room.put(things.horseshoe(0.135, 9), place(at.x - 0.52, at.y - 0.03, 0.010, turn=35, tip=-90))
    room.put(things.tongs(0.40, 0.08, seed=4), place(at.x + 0.46, at.y + 0.16, 0.014, turn=120, tip=-90))


def outside(room):
    """The country before the door: a path to a gate, a tree, a cottage, hills behind hills. The painter gives it its own sun and sky."""
    s = Shape("meadow", 1)
    s.part(0.0, smooth=True)
    cols, rows = 40, 34
    grid = []
    for j in range(rows + 1):
        y = WALL + 0.32 + (150 - WALL) * (j / rows) ** 2.6
        grid.append(s.add([((-0.9 + 2.1 * i / cols) * y * 0.55 - 2, y,
            -0.06 + (0.010 * (y - 11) + 0.35 * math.sin(0.21 * y + 5 * (-0.5 + 2.1 * i / cols) / 1.6)) * min(1,
            (y - WALL) / 20)) for i in range(cols + 1)]))
    for r0, r1 in zip(grid, grid[1:]):
        s.bridge(r0, r1, M.meadow, closed=False)
    room.put(s)
    s = Shape("path", 1)
    s.part(0.0, smooth=True)
    line = [(2.55, WALL + 0.3, 0.75), (2.7, 13, 0.8), (3.5, 17, 0.8), (5.6, 24, 0.85), (6.6, 34, 1.0), (4.0, 50, 1.2), (6.0, 70, 1.4)]
    pts, _ = kit.spline_path([Vector((x, y, 0)) for x, y, _ in line], 40)
    size, _ = kit.spline_path([Vector((w, 0, 0)) for _, _, w in line], 40) if False else ([Vector((0.8 + 0.6 * i / 39, 0, 0)) for i in range(40)],
        None)
    level = lambda x, y: -0.045 + (0.010 * (y - 11) + 0.35 * math.sin(0.21 * y + 5 * ((x + 2) / (y * 0.55) + 0.4) / 1.6)) * min(1,
        (y - WALL) / 20)      # noqa: E731
    a = s.add([(p.x - w.x, p.y, level(p.x - w.x, p.y) + 0.03) for p, w in zip(pts, size)])
    b = s.add([(p.x + w.x, p.y, level(p.x + w.x, p.y) + 0.03) for p, w in zip(pts, size)])
    s.bridge(a, b, M.path, closed=False)
    room.put(s)
    s = Shape("fence", 2)
    y = 18.5
    for i in range(12):
        x = 0.5 + i * 0.95
        if 3.1 < x < 4.9:
            continue
        timber(s, (x, y, level(x, y) - 0.1), (x + s.r(0.04), y, level(x, y) + 1.08 + s.r(0.05)), 0.10, 0.10, up=Y, mat=M.fence)
    for x0, x1 in ((0.3, 3.15), (4.95, 11.2)):
        for z in (0.42, 0.84):
            timber(s, (x0, y - 0.07, level(x0, y) + z), (x1, y - 0.07, level(x1, y) + z + 0.03), 0.04, 0.11, mat=M.fence, wobble=0.02)
    room.put(s)
    # The tree: a trunk, boughs, and leaves in clumps, light ones before dark ones.
    base = Vector((8.35, 27.0, level(8.35, 27.0)))
    s = Shape("tree-trunk", 1)
    tube(s, [base, base + Vector((0.12, 0, 1.2)), base + Vector((-0.05, 0, 2.5)), base + Vector((0.15, 0, 3.8))], lambda t: 0.30 - 0.18 * t, 12,
        M.trunk, 16)
    for dx, dz in ((-1.1, 3.2), (1.2, 3.4)):
        tube(s, [base + Vector((0, 0, 2.0)), base + Vector((dx * 0.5, 0, 2.7)), base + Vector((dx, 0, dz))], lambda t: 0.13 - 0.08 * t, 8, M.trunk,
            10)
    room.put(s)
    s = Shape("tree-leaves", 6)
    for i in range(46):
        a, r = 2.399 * i, math.sqrt((i + 0.5) / 46)
        x, z = 1.95 * r * math.cos(a), 1.55 * r * math.sin(a)
        clump(s, base + Vector((x, -0.9 * (1 - r) + s.r(0.2), 3.75 + z)), 0.52 * s.rng.uniform(0.75, 1.15),
            M.leaves if s.rng.random() < 0.72 else M["leaves-deep"])
    room.put(s)
    s = Shape("bushes", 7)
    for x, y, r in ((2.6, 18.9, 0.42), (2.1, 19.0, 0.55), (1.5, 19.1, 0.40), (9.8, 24, 0.9), (8.4, 58, 0.9), (10.6, 60, 1.2), (-8.0, 60, 1.0),
            (13.4, 61, 1.0), (19, 60, 1.4)):
        for k in range(5):
            clump(s, Vector((x + (k - 2) * r * 0.45, y + 0.1 * k, level(x, min(y, 60)) + r * (0.75 - 0.10 * abs(k - 2)))), r * 0.62,
                M["leaves-deep"] if k % 2 else M.leaves)
    room.put(s)
    # A cottage over the fields; by night its windows are lit (`facts`, "panes").
    s = Shape("cottage", 1)
    x, y, z = 25.0, 90.0, 0.9
    s.part(0.0)
    a = s.add([(x - 2.4, y, z), (x + 2.4, y, z), (x + 2.4, y, z + 2.2), (x - 2.4, y, z + 2.2)])
    s.face(a, M["wall-far"])
    s.part(0.0)
    s.face(s.add([(x - 2.9, y - 0.4, z + 2.0), (x + 2.9, y - 0.4, z + 2.0), (x + 2.1, y + 1.4, z + 4.3), (x - 2.1, y + 1.4, z + 4.3)]), M["roof-far"])
    block(s, (x + 1.3, y + 1.0, z + 4.3), (0.55, 0.5, 1.5), mat=M["wall-far"])
    for wx in (-1.3, 1.2):
        block(s, (x + wx, y - 0.02, z + 1.2), (0.7, 0.1, 0.8), mat=M.trunk, bevel=0.02)
    room.put(s)
    for name, mat, y, high, wave, seed in (("hill-near", M.hill, 95, 2.3, 0.075, 1), ("hill-mid", M.hill, 170, 5.6, 0.040, 2),
            ("hill-far", M["far-hill"], 420, 21, 0.0150, 3)):
        s = Shape(name, seed)
        s.part(0.05 * (2 - seed), smooth=True)
        p, q = s.rng.uniform(0, 6), s.rng.uniform(0, 6)
        xs = [y * (-0.30 + 0.95 * i / 110) for i in range(111)]
        tops = [high * (0.62 + 0.26 * math.sin(wave * x + p) + 0.14 * math.sin(wave * 2.7 * x + q)) for x in xs]
        rings = [s.add([(x, y + (1 - k) * y * 0.10 - 0.1 * y * 0, t * math.sin(k * math.pi / 2)) for x, t in zip(xs, tops)]) for k in (0.0, 0.35,
            0.65, 0.85, 1.0)]
        # The slope toward us, so that its light changes as it climbs.
        for k, ring in zip((0.0, 0.35, 0.65, 0.85, 1.0), rings):
            for i, index in enumerate(ring):
                s.v[index] = (xs[i], y + k * high * 1.6, tops[i] * math.sin(k * math.pi / 2))
        for r0, r1 in zip(rings, rings[1:]):
            s.bridge(r0, r1, mat, closed=False)
        room.put(s)


def clump(s, centre, radius, mat):
    """A clump of leaves: a ball whose skin is broken into scallops."""
    s.part(vary=0.10, smooth=True)
    first = len(s.v)
    ellipsoid(s, centre, X * radius, Y * radius * 0.8, Z * radius * 0.86, mat, 18, 11)
    for i in range(first, len(s.v)):
        d = Vector(s.v[i]) - centre
        k = 1 + 0.13 * math.sin(9 * d.x / radius + i % 3) * math.cos(8 * d.z / radius + 1.3 * (i % 2))
        s.v[i] = tuple(centre + d * k)


def lights():
    sky = lambda at, toward, size, power: stage.lamp("sky", "AREA", at, power, toward, shape="RECTANGLE", size=size[0],
        size_y=size[1])      # noqa: E731
    x0, z0, x1, z1 = DOOR
    sky(((x0 + x1) / 2, WALL + 0.25, 1.05), ((x0 + x1) / 2 - 0.5, 6, 0.6), (1.4, 1.95), 110)
    x0, z0, x1, z1 = WINDOW
    sky(((x0 + x1) / 2, WALL + 0.20, (z0 + z1) / 2), ((x0 + x1) / 2 - 0.3, 6, 0.9), (0.6, 0.6), 26)
    stage.sun("day", SUNS["day"], 3.2, 0.6)
    stage.sun("dusk", SUNS["dusk"], 3.2, 0.9)
    stage.sun("moon", SUNS["night"], 3.2, 0.6)
    stage.lamp("fire", "POINT", FIRE + Vector((0, -0.08, 0.10)), 95, shadow_soft_size=0.10)
    stage.lamp("fire", "AREA", FIRE + Vector((0.0, -0.42, 0.16)), 60, FIRE + Vector((0.5, -3.0, 0.0)), shape="RECTANGLE", size=1.0, size_y=0.35)
    for at in LAMPS:
        stage.lamp("lamp", "POINT", at + Vector((0, 0, -0.23)), 34, shadow_soft_size=0.05)
    stage.lamp("lamp", "POINT", (FIRE.x + 0.72, HEARTH - 0.12, 1.94), 5, shadow_soft_size=0.02)
    stage.lamp("iron", "POINT", HAMMER_AT + Vector((-0.02, -0.02, 0.10)), 11, shadow_soft_size=0.04)
    stage.lamp("fill", "AREA", (-1.6, 0.4, 2.5), 320, (-0.2, 9.5, 1.2), shape="RECTANGLE", size=4.5, size_y=2.0)


def way(side, steep):
    """The way a sun's light runs into the room: `side` degrees to the left of straight at the eye, `steep` degrees down."""
    a, b = math.radians(side), math.radians(steep)
    return Vector((-math.sin(a) * math.cos(b), -math.cos(a) * math.cos(b), -math.sin(b)))


SUNS = {"day": way(30, 25), "dusk": way(31, 11.5), "night": way(20, 36)}


def build(region="oak", people=True):
    room = Room(region)
    shell(room)
    openings(room)
    forge(room)
    rope = bellows(room)
    wall_things(room)
    lanterns(room)
    floor_things(room)
    outside(room)
    if people:
        import smithy_people
        smithy_people.build(room, rope)
    lights()
    return room


def facts():
    """What the painter must know of the room's shape: where light comes in and from where, where things glow, smoke and spark (README.md)."""
    x, y, z = FIRE
    lamps = [[a.x, a.y, a.z - 0.23, 1.0] for a in LAMPS] + [[x + 0.72, HEARTH - 0.12, 1.94, 0.25]]
    return {"wall": WALL, "openings": [{"rect": DOOR, "sky": 1.0}, {"rect": WINDOW, "sky": 0.30, "air": 1.7,
            "bars": {"x": [0.5], "z": [0.36, 0.70], "wide": 0.034}}],
        "suns": {k: list(v) for k, v in SUNS.items()}, "moon_from": 0.4,
        "lights": {"fire": {"at": [[x, y, z, 1.0]], "size": 0.9, "power": 1.6}, "lamp": {"at": lamps, "size": 0.55, "power": 1.7},
            "iron": {"at": [[*HAMMER_AT, 1.0]], "size": 0.5, "power": 1.5}},
        "halos": [[*at[:3], 1.0, 1.0 if at[3] == 1 else 0.35, "#ffb85c"] for at in lamps] + [[*HAMMER_AT, 0.85, 0.85, "#ffb85c"]],
        "work": list(HAMMER_AT), "steam": [{"at": [-0.99, 8.72, 0.90], "high": 74, "wide": 10}], "motes": [[x, y, z, 52, 62, 34, None]],
        "moon": [984, 170, 13.5], "stars": [480, 100, 1280, 226],
        "clouds": [[1062, 186, 62, 1], [975, 206, 46, 2], [1130, 160, 40, 3], [560, 190, 50, 4], [596, 214, 40, 5]],
        "panes": [[25.0 + wx, 90.0, 2.1, 0.40, 0.42] for wx in (-1.3, 1.2)]}
