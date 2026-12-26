# The Apothecary at dusk and by night (GM6-164; the day's people are apothecary_people.py's, which nobody touches for these). At dusk a child
# brings a basket of herbs from the garden, and she hangs them up to dry, bunch by bunch, on a cord before the window. By night she brews
# alone behind her cauldron, lit from below by its fire and its brew, and the one she mends sleeps in the big chair.
#
# What is done must be seen between the window's title and its lists (y 150 to 328 of the picture), so the cord hangs low and the chair is high.
import math

from mathutils import Matrix, Vector

import apothecary
import hair
import people
import stage
import things
import wares
from apothecary_people import apothecary_dressed, high_stool, patient_dressed, sling_band
from kit import Curve1, Shape, X, Y, Z, block, ellipsoid, lathe, place, smoothstep, spline_path, sweep, timber, tube
from people import SLEEVE, Person, Pose, Stand, body_folds, skirt_folds
from tones import M, add

# -- at dusk -----------------------------------------------------------------------------------------------------------------------------
CORD = (Vector((-1.44, 6.36, 1.980)), Vector((0.26, 7.46, 1.685)))        # from the corner's post to the post beside the window
SAG = 0.095


def on_cord(t):
    return CORD[0].lerp(CORD[1], t) - Z * (SAG * 4 * t * (1 - t))


def bunches(room):
    """The cord, and what hangs on it already."""
    s = Shape("cord", 1)
    tube(s, [on_cord(i / 20) for i in range(21)], 0.0060, 6, M.rope, 40, tint=0.0)
    for at in CORD:
        ellipsoid(s, at, X * 0.016, Y * 0.016, Z * 0.016, M.rope, 10, 6)
    room.put(s)
    for t, kind, long_, seed, wide in ((0.10, "herb-dry", 0.26, 4, 0.080), (0.235, "herb-flower", 0.27, 32, 0.075), (0.365, "fresh", 0.27, 33, 0.085),
            (0.495, "herb", 0.29, 34, 0.085)):
        room.put(things.bundle(kind, long_, seed, wide), Matrix.Translation(on_cord(t) - Z * 0.030) @ place(turn=30 * seed))


HANG = 0.66                                                       # where on the cord the next one goes


def she_at_dusk(room):
    """One arm up at the cord with a bunch, the next one ready in her other hand; she smiles down at the child."""
    p = apothecary_dressed("apothecary-down")
    stand = Stand((0.145, 6.80, 0), -46)
    right, left = on_cord(HANG) + Vector((0.004, -0.010, -0.050)), Vector((-0.200, 6.560, 1.205))
    pose = Pose(hips=(0.0, 0.0, -0.004), hip=(1, 0, 0), trunk=(2, -4, 0), chest=(1, -4, 0), head=(9, -4, 4),
        **{"collar.R": (18, 16), "collar.L": (0, 12),
           "hand.R": stand.grip("R", right, (0.10, -0.05, 1.0), (-0.75, 0.20, 0.35), (-0.05, 0.55, -0.80)),
           "hand.L": stand.grip("L", left, (0.10, 0.05, 1.0), (-0.90, -0.10, 0.10), (0.55, -0.25, -0.80)),
           "foot.L": ((0.10, -0.06, 0.098), (0.2, -1, 0), 14), "foot.R": ((-0.10, 0.05, 0.098), (-0.3, -1, 0), -14)})
    p.grasp(pose, L=stand.at(left), R=stand.at(right))
    bones = p.put(room, pose, stand.matrix, "apothecary")
    for side, kind, long_, seed in (("R", "fresh", 0.31, 41), ("L", "herb-flower", 0.27, 42)):
        held = (stand.matrix @ p.held(bones, side)).translation
        room.put(things.bundle(kind, long_, seed, 0.088), Matrix.Translation(held + Z * 0.030) @ place(turn=25))


BASKET = Vector((-0.665, 6.810, 1.165))
STEP = 0.14                                                       # the child stands on the footstool


def child(room):
    """Eight years old and brown from the garden, up on the footstool: the basket is full, and it is held up as high as it goes."""
    p = Person("woman", "slender", ("#e6b48c", "#b87c62", "#cf9674"), "herb-child", 0.790, 1.26, 1.10)
    p.child()
    shirt, shirt_ = p.cloth("child-shirt", "#f3e6c8", "#b09a98")
    smock, smock_ = p.cloth("child-smock", "#d58b3c", "#8a4e35")
    hose, hose_ = p.cloth("child-hose", "#6f7f94", "#434a66")
    belt = add("child-belt", "#6b4636", "#3c2729", figure=1.0)
    black = add("child-hair", "#5b3a34", "#33232c", figure=1.0)
    p.arms()
    p.trunk(shirt, 1.10, 1.342, 0.009, 30)
    sleeve = p.along_arm(shirt, 0.0, 0.62, 0.017, lambda t: 0.018 * math.sin(math.pi * min(1, t * 1.05)) ** 0.8, closed=True, crumple=0.007)
    p.creases(sleeve, sleeve.round, SLEEVE, shirt_, both=True)
    p.along_arm(shirt, 0.585, 0.645, 0.022, lambda t: 0.005 * math.sin(math.pi * t))
    chest = p.trunk(smock, 0.965, 1.285, 0.016, 28, "smock")
    p.creases(chest, 72, body_folds(0.12, 1.0, 0.011), smock_)
    p.trousers(hose, 0.30, 0.012, lambda t: 0.004 * math.sin(8 * t))
    skirt = p.hang(smock, 1.000, 0.66, lambda t: 0.008 + 0.060 * t ** 0.8, folds=8, depth=0.014, rows=18, count=104)
    p.creases(skirt, 104, skirt_folds(8, 0.015), smock_)
    p.trunk(belt, 0.985, 1.018, 0.024, 4, "belt")
    p.boots(belt, belt, 0.16)
    p.add(people.woman_head.cap_mesh(), black, "head")
    p.add(hair.bob(0.052, -1), black, "head")
    stand = Stand((-0.930, 6.98, STEP), 58)
    rim = 0.150
    beside = Vector((0.53, 0.85, 0)) * rim
    left, right = BASKET + beside + Z * 0.030, BASKET - beside + Z * 0.030
    pose = Pose(hips=(0.0, 0.0, 0.020), hip=(-3, 0, 0), trunk=(-3, 0, 0), chest=(-2, 0, 0), head=(-13, 2, -3),
        **{"collar.L": (14, 12), "collar.R": (14, 12),
           "hand.L": stand.open(left + Vector((-0.050, 0.030, -0.010)), (0.86, -0.50, 0.05), (-0.30, -0.70, 0.55), (-0.10, 0.80, -0.60)),
           "hand.R": stand.open(right + Vector((-0.030, 0.006, -0.014)), (0.86, -0.50, 0.05), (0.45, 0.75, 0.50), (-0.35, -0.75, -0.60)),
           "foot.L": ((0.075, -0.05, 0.100), (0.15, -1, 0), 8), "foot.R": ((-0.075, 0.05, 0.100), (-0.15, -1, 0), -10), "heel.L": 16, "heel.R": 16})
    p.put(room, pose, stand.matrix, "child")
    s = Shape("step", 1)
    block(s, (0, 0, STEP - 0.020), (0.42, 0.34, 0.040), mat=M.wood, bevel=0.010)
    for x in (-0.17, 0.17):
        block(s, (x, 0, (STEP - 0.040) / 2), (0.040, 0.28, STEP - 0.040), mat=M.wood, bevel=0.008)
    room.put(s, Stand((-0.930, 6.98, 0), 58).matrix)
    room.put(herb_basket(rim), Matrix.Translation(BASKET) @ place(turn=8))


def herb_basket(wide):
    """A shallow basket heaped with green: long leaves over its rim, lavender and yellow heads between them."""
    s = Shape("herb-basket-small", 5)
    for r in range(5):
        k = 0.76 + 0.24 * (r / 4) ** 0.8
        tube(s, [((wide * k + 0.005 * (-1) ** (i + r)) * math.cos(2 * math.pi * i / 24), (wide * k + 0.005 * (-1) ** (i + r)) * math.sin(
            2 * math.pi * i / 24), 0.012 + 0.024 * r) for i in range(25)], 0.0135, 7, M.straw if r % 2 else M["straw-old"], 72)
    lathe(s, [(0.0, 0.0), (wide * 0.74, 0.0)], None, 24, M["straw-old"], tint=-0.1)
    lathe(s, [(0.0, 0.110), (wide * 0.94, 0.100)], None, 24, M["herb"], tint=-0.3)
    for i in range(40):
        a, q = 2.399 * i, (wide - 0.018) * math.sqrt((i + 0.5) / 40)
        root = Vector((q * math.cos(a), q * math.sin(a), 0.105))
        wares.leaf(s, root, Vector((math.cos(a) * (0.35 + 5 * q), math.sin(a) * (0.35 + 5 * q), 1.25 - 3.0 * q)), 0.105 + 0.060 * ((i * 0.618) % 1),
            M["fresh"] if i % 3 else M["herb"], 0.52)
        if i % 5 == 0:
            wares.bloom(s, root + Vector((math.cos(a) * 0.02, math.sin(a) * 0.02 - 0.015, 0.085)), 0.021, M["lavender"] if i % 2 else M["pane-honey"])
    return s


def dusk(room):
    bunches(room)
    high_stool(room, Matrix.Translation((1.52, 5.70, 0)) @ Matrix.Rotation(math.radians(-24), 4, "Z"), 0.65)      # the patient's, who has gone to bed
    she_at_dusk(room)
    child(room)


# -- by night ----------------------------------------------------------------------------------------------------------------------------
FLASK = Vector((-0.185, 6.250, 1.335))                            # what she pours from: its neck in her hand
LADLE = Vector((-0.700, 6.300, 1.215))


def she_by_night(room):
    """Behind the cauldron, facing us: one hand stirs, the other lets a flask run out into the brew, drop by drop."""
    p = apothecary_dressed("apothecary-down", folds=False)
    stand = Stand((-0.460, 6.800, 0), 4)
    brew = apothecary.BREW
    foot = brew + Vector((-0.06, 0.06, -0.05))
    stick = (LADLE - foot).normalized()
    tip = Vector((-0.62, -0.10, -0.78)).normalized()              # the flask hangs over: from its foot to its mouth
    pose = Pose(hips=(0.0, 0.0, -0.012), hip=(6, 0, 0), trunk=(10, 2, 0), chest=(4, 2, 0), head=(4, 3, -5),
        **{"collar.R": (4, 14), "collar.L": (12, 16),
           "hand.R": stand.grip("R", LADLE, stick, (0.10, -0.95, 0.20), (-0.80, 0.05, -0.60)),
           "hand.L": stand.grip("L", FLASK, -tip, (-0.45, -0.85, 0.10), (0.85, 0.05, -0.50))})
    p.grasp(pose, L=stand.at(FLASK), R=stand.at(LADLE))
    bones = p.put(room, pose, stand.matrix, "apothecary")
    pour, stir = ((stand.matrix @ p.held(bones, side)).translation for side in ("L", "R"))
    print(f"checked her hands miss flask and ladle by {(pour - FLASK).length * 1000:.0f} and {(stir - LADLE).length * 1000:.0f} mm")
    s = Shape("stirrer", 1)
    wood = add("ladle-wood", "#c98d57", "#8a5648")
    way = (stir - foot).normalized()
    top = stir + way * 0.25
    tube(s, [foot, stir, top], lambda t: 0.0135 - 0.0025 * math.sin(math.pi * t), 12, wood, 30, tint=0.0)
    ellipsoid(s, top, X * 0.020, Y * 0.020, Z * 0.020, wood, 14, 8)
    tube(s, [stir.lerp(top, 0.68), stir.lerp(top, 0.82)], 0.0165, 12, M.brass, 2, tint=0.0)
    room.put(s)
    # The flask, its neck in her fist, and what runs out of it.
    side = Y.cross(-tip).normalized()
    axes = Matrix((side, (-tip).cross(side), -tip)).transposed().to_4x4()
    clear, light = wares.glass()
    red = add("pour", "#ff8f6a", "#d8534f", glow=0.45)
    s = Shape("pouring-flask", 1)
    lathe(s, [(0.0, 0.034), (0.0215, 0.032), (0.0165, 0.022), (0.0145, -0.030), (0.020, -0.040), (0.014, -0.040), (0.0, -0.036)], None, 30, red,
        tint=0.0)
    lathe(s, [(0.0150, -0.022), (0.0195, -0.028), (0.0195, -0.036), (0.0150, -0.040)], None, 20, M.brass, tint=0.0)
    room.put(s, Matrix.Translation(pour) @ axes)
    s = Shape("pouring-bulb", 1)                                  # its round body: what is left in it lies level, above is only glass
    r, level = 0.0600, 72
    ring = lambda a: (r * math.sin(math.radians(a)), r * math.cos(math.radians(a)))                                                      # noqa: E731
    lathe(s, [ring(a) for a in range(level, 181, 9)], None, 36, red, tint=0.0)
    lathe(s, [ring(a) for a in range(0, level + 1, 9)], None, 36, clear, tint=0.0)
    wares.glint(s, [ring(a) for a in range(40, 131, 10)][::-1], light)
    room.put(s, Matrix.Translation(pour - tip * 0.088))
    mouth = pour + tip * 0.044
    s = Shape("pouring", 1)
    tube(s, [mouth, mouth + Vector((-0.016, 0.0, -0.030)), Vector((mouth.x - 0.026, mouth.y, mouth.z - 0.120)), Vector((mouth.x - 0.030, mouth.y,
        brew.z))], lambda t: 0.0052 - 0.0014 * t, 8, add("pour-stream", "#ff8f6a", "#ff7a5c", glow=1.0), 24, tint=0.0)
    room.put(s, shadow=False)


CHAIR, SEAT = Vector((1.370, 6.02, 0.0)), 0.60
CHAIR_TURN = -26


def chair(room, matrix):
    """A high chair with wings, covered in faded red, a folded cushion behind his head."""
    cover, dark = add("chair-cover", "#a85048", "#5f2a3a", kind="stone", mark="#9a4540", mark_shade="#552535", strength=0.5), M.wood
    s = Shape("armchair", 1)
    # The back, leaning, its top rounded, and its two wings.
    lean = Matrix.Translation((0, 0.300, SEAT - 0.10)) @ Matrix.Rotation(math.radians(-13), 4, "X")
    outline = [(-0.30, 0.0), (0.30, 0.0), (0.315, 0.55)] + [(0.315 * math.cos(math.pi * k / 14), 0.72 + 0.150 * math.sin(math.pi * k / 14))
        for k in range(15)] + [(-0.315, 0.55)]
    back = Shape("chair-back", 1)
    back.part(0.0, smooth=False)
    front, rear = (back.add([Vector((x * (1 - 0.02 * q), y, z)) for x, z in outline]) for q, y in ((0, 0.0), (1, 0.085)))
    n = len(outline)
    for k in range(n):
        back.face((front[k], rear[k], rear[(k + 1) % n], front[(k + 1) % n]), cover)
    back.face(front, cover)
    back.face(rear[::-1], cover)
    for q in (-1, 1):
        path = [Vector((q * 0.318, 0.02, 0.20)), Vector((q * 0.330, 0.0, 0.42)), Vector((q * 0.330, 0.0, 0.62)), Vector((q * 0.300, 0.02, 0.76))]
        line, share = spline_path(path, 20)
        deep = Curve1([(0, 0.05), (0.25, 0.10), (0.6, 0.115), (0.9, 0.07), (1, 0.03)])
        back.part(0.0, smooth=True)
        sweep(back, line, Vector((q, 0, 0)), lambda i: [(0.024 * math.cos(a), deep(share[i]) * (math.sin(a) - 0.75)) for a in (2 * math.pi * k / 16
            for k in range(16))], mat=cover)
        tube(back, [Vector((q * 0.255, -0.012, 0.30)), Vector((q * 0.262, -0.012, 0.56)), Vector((q * 0.215, -0.012, 0.755))], 0.0045, 6, M.brass, 12)
    s.take(back, lean)
    block(s, (0, 0.02, SEAT - 0.115), (0.62, 0.60, 0.17), mat=cover, bevel=0.04, tint=0.0)
    for q in (-1, 1):
        tube(s, [Vector((q * 0.350, 0.30, SEAT + 0.190)), Vector((q * 0.350, 0.0, SEAT + 0.200)), Vector((q * 0.350, -0.27, SEAT + 0.185))],
            lambda t: 0.052 + 0.010 * t, 16, cover, 16, tint=0.0)
        block(s, (q * 0.350, 0.0, SEAT + 0.02), (0.075, 0.56, 0.36), mat=cover, bevel=0.02, tint=-0.04)
        for y in (-0.24, 0.30):
            timber(s, (q * 0.31, y, 0), (q * 0.31, y, SEAT - 0.19), 0.055, 0.055, up=Y, mat=dark, bevel=0.012)
    room.put(s, matrix)


def patient_by_night(room):
    """Asleep in the chair under a blanket, his head fallen to the side, the bad arm in its sling."""
    p, sling = patient_dressed("patient-asleep", "open", "open")
    stand = Stand(CHAIR, CHAIR_TURN)
    down = p.joints["pelvis"].z - SEAT - 0.095
    pose = Pose(hips=(0.0, 0.060, -down), hip=(-15, 0, 0), trunk=(0, 0, 3), chest=(3, 4, 4), head=(14, 16, 21),
        **{"collar.R": (0, 8), "collar.L": (0, 8),
           "hand.R": ((-0.100, -0.250, 0.915 - 0.02), (-0.8, 0.2, -0.4), (0.62, -0.78, -0.10), (0.05, 0.10, -1.0)),
           "hand.L": ((0.005, -0.140, 1.095 - down), (0.9, 0.2, -0.6), (-1.0, -0.12, 0.10), (0.05, 1.0, 0.0)),
           "foot.L": ((0.130, -0.640, 0.200), (0.25, -1, 0.3), 14), "foot.R": ((-0.110, -0.660, 0.200), (-0.25, -1, 0.3), -14)})
    bones = p.put(room, pose, stand.matrix, "patient")
    sling_band(room, p, bones, stand.matrix, sling)
    chair(room, stand.matrix)
    blanket(room, stand.matrix)
    s = Shape("footstool", 1)
    block(s, (0, -0.68, 0.075), (0.46, 0.30, 0.07), mat=M.wood, bevel=0.015)
    for x in (-0.18, 0.18):
        for y in (-0.79, -0.57):
            timber(s, (x, y, 0), (x, y, 0.05), 0.045, 0.045, up=Y, mat=M.wood, bevel=0.008)
    room.put(s, stand.matrix)


def blanket(room, matrix):
    """A checked blanket from his breast over his lap and knees to the floor."""
    blue, stripe, edge = (add("quilt-" + n, a, b, figure=1.0) for n, a, b in (("blue", "#5f7fa8", "#374a72"), ("stripe", "#d9c08a", "#8f7866"),
        ("edge", "#c9643f", "#7d3a3a")))
    line = [Vector((0, 0.055, 1.010)), Vector((0, -0.060, 0.985)), Vector((0, -0.170, 0.880)), Vector((0, -0.330, 0.830)), Vector((0, -0.500, 0.815)),
        Vector((0, -0.610, 0.740)), Vector((0, -0.660, 0.560)), Vector((0, -0.710, 0.330)), Vector((0, -0.800, 0.200))]
    path, share = spline_path(line, 46)
    s = Shape("quilt", 1)
    n = 34
    rows = []
    for i, q in enumerate(path):
        way = (path[min(i + 1, 45)] - path[max(i - 1, 0)]).normalized()
        out = Vector((0, way.z, -way.y))
        out = out if out.z - out.y > 0 else -out
        row = []
        for k in range(n + 1):
            u = k / n * 2 - 1
            wide = 0.285 + 0.03 * math.sin(3 * share[i])
            fall = max(0.0, abs(u) - 0.72) / 0.28
            wave = 0.008 * math.sin(9 * u + 5 * share[i]) + 0.010 * math.sin(4 * u - 9 * share[i])
            legs = 0.022 * math.cos(2 * math.pi * u * 1.05) * smoothstep(0.35, 0.60, share[i])
            row.append(Vector((u * wide * (1 - 0.10 * fall), q.y, q.z)) + out * (wave - legs - 0.15 * fall ** 1.6))
        rows.append(s.add(row))
    s.part(0.0, smooth=True)
    for i, (a, b) in enumerate(zip(rows, rows[1:])):
        for k in range(n):
            mat = edge if i < 2 else stripe if k % 9 == 4 or i % 9 == 6 else blue
            s.face([a[k], b[k], b[k + 1], a[k + 1]], mat)
    room.put(s, matrix)


def night(room):
    she_by_night(room)
    patient_by_night(room)


# -- what the room and the painter must know ---------------------------------------------------------------------------------------------
def lights(hour):
    """The hour's own lamps, beside the room's."""
    if hour == "night":
        for x in (-0.22, 0.20):                                   # fire and brew from below on who stands over them
            stage.lamp("fire", "POINT", apothecary.BREW + Vector((x, 0.30, 0.04)), 1.6, shadow_soft_size=0.08)
        stage.lamp("lamp", "POINT", (0.62, 5.10, 1.55), 3.2, shadow_soft_size=0.12)                  # what reaches the sleeper
    else:                                                         # the lantern's light on the child and its basket, which have the window behind them
        stage.lamp("lamp", "POINT", (-0.300, 6.05, 1.60), 9, shadow_soft_size=0.12)
        stage.lamp("lamp", "POINT", (-0.050, 5.70, 1.75), 5, shadow_soft_size=0.15)


# What the painter takes of an hour instead of its own (apothecary.facts): at dusk less steam before the basket; the moon where it is seen, and
# the candles alone for the lamp that is out.
BREW = apothecary.BREW
MORE = {"dusk": {"steam": [{"at": [BREW.x + 0.14, BREW.y, BREW.z + 0.06], "high": 120, "wide": 12, "turn": 0.6, "much": 0.24, "tint": "#f3f8df"}]},
    "night": {"moon": [463, 143, 12.0]}}
