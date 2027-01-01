# The General Store at dusk and by night (GM6-164; the day's people are store_people.py's, which nobody touches for these). At dusk a traveller
# has come in from the road and warms his hands over the stove, while the keeper lights the lanterns on his counter one after another and the
# cat watches the flame. By night the shop is shut: he counts the day's coins by a single lantern, and the cat sleeps beside them.
#
# What is done stands on the counter and over the stove, between the window's title and its lists (y 150 to 328 of the picture).
import math

from mathutils import Matrix, Vector

import animals
import hair
import people
import stage
import store
import things
import wares
from kit import Shape, X, Y, Z, block, ellipsoid, lathe, place, smoothstep, tube
from people import SLEEVE, Person, Pose, Stand, body_folds, skirt_folds
from store_people import keeper_dressed, mantle
from tones import M, add

FRONT = store.COUNTER[2]                                          # the counter's edge to the customers
FOOT = 0.350                                                      # from a lantern's ring down to what it stands on

# -- at dusk -----------------------------------------------------------------------------------------------------------------------------
LIT = (Vector((-0.875, 7.08, store.HIGH + FOOT)), Vector((-0.590, 7.13, store.HIGH + FOOT)))      # the lanterns that burn: their rings
KINDLED = Vector((-0.050, 7.30, store.HIGH + FOOT))               # the one whose turn it is
WAITING = Vector((0.500, 7.12, store.HIGH + FOOT))                # and the one that waits
STOVE_TOP = Vector((store.STOVE.x, store.STOVE.y, 1.005))


def lantern(room, ring, turn=0.0, size=1.0, seed=0, lit=True, tilt=0.0):
    at = Matrix.Translation(ring) @ place(turn=turn, roll=tilt, size=size)
    iron, glass = things.lantern(1.0, seed, lit)
    glass = glass if lit else things.unlit(glass)
    room.put(iron, at)
    room.put(glass, at, shadow=False)


def keeper_at_dusk(room):
    """He holds the third lantern by its ring while his right hand brings the burning taper to it; his eyes are on the wick."""
    p = keeper_dressed("keeper-lamps", "grip", "grip")
    stand = Stand((0.10, 7.81, 0), -12)
    ring = KINDLED - Z * 0.006
    wick = KINDLED + Vector((-0.056, -0.050, -0.215))
    hold = Vector((-0.325, 7.360, 1.205))
    way = (wick - hold).normalized()
    left = (stand.at(ring + Vector((0.045, 0.060, 0.036))), stand.way(0.90, 0.10, -0.45), stand.way(-0.55, -0.82, 0.05), stand.way(-0.10, 0.05, -1.0))
    pose = Pose(hips=(0, 0, -0.012), hip=(4, 0, 0), trunk=(9, -2, 0), chest=(5, -2, 0), head=(2, -8, 5),
        **{"collar.L": (0, 14), "collar.R": (0, 14), "hand.L": left,
           "hand.R": stand.grip("R", hold, -way, (0.35, -0.88, 0.05), (-0.75, 0.05, -0.65))})
    p.grasp(pose, L=stand.at(ring), R=stand.at(hold))
    bones = p.put(room, pose, stand.matrix, "keeper")
    miss = [((stand.matrix @ p.held(bones, side)).translation - want).length * 1000 for side, want in (("L", ring), ("R", hold))]
    print(f"checked the keeper's hands miss ring and taper by {miss[0]:.0f} and {miss[1]:.0f} mm")
    at = (stand.matrix @ p.held(bones, "R")).translation
    way = (wick - at).normalized()
    s = Shape("taper", 1)
    tube(s, [at - way * 0.10, at, wick - way * 0.030], lambda t: 0.0085 - 0.0030 * t, 8, M.linen, 8, tint=0.0)
    room.put(s)
    s = Shape("taper-flame", 1)
    top = wick - way * 0.026
    for w, h, mat in ((0.0110, 0.058, "flame-mid"), (0.0065, 0.036, "flame-in")):
        lathe(s, [(0.0, -0.004), (w * 0.8, 0.006), (w, 0.016), (w * 0.5, h * 0.65), (0.0, h)], place(*top), 12, M[mat], tint=0.0)
    room.put(s, shadow=False)


def wayfarer(room):
    """In from the road: a man with a red-brown beard, his hat still on, a dark blue cloak; both hands over the stove, his staff against the
    wall behind him."""
    p = Person("man", "average", ("#eebf9c", "#bf7d68", "#d79c86"), "wayfarer", 1.0, 1.0, 1.15)
    cloak, cloak_ = p.cloth("wayfarer-cloak", "#4b6c94", "#2b3a60")
    tunic, tunic_ = p.cloth("wayfarer-tunic", "#8a6a4a", "#523b3a")
    wool, wool_ = p.cloth("wayfarer-wool", "#c9a673", "#80624f")
    trousers, _ = p.cloth("wayfarer-trousers", "#5d5562", "#372f45")
    boots, cuff = add("wayfarer-boots", "#6d4734", "#40292b", figure=1.0), add("wayfarer-cuffs", "#8d6040", "#563836", figure=1.0)
    red = add("wayfarer-hair", "#9a4f32", "#5a2b2c", figure=1.0)
    felt, band = add("wayfarer-hat", "#6a5140", "#3e2f35", figure=1.0), add("wayfarer-band", "#c9983f", "#86593a", figure=1.0)
    p.arms("open", "open")
    chest = p.trunk(tunic, 0.955, 1.345, 0.014, 34, "tunic")
    p.creases(chest, 72, body_folds(0.15, 1.0, 0.010), tunic_)
    sleeve = p.along_arm(wool, 0.0, 0.90, 0.010, lambda t: 0.015 * smoothstep(0.35, 0.70, t) * math.sin(math.pi * min(1, t * 1.05)) ** 0.6,
        closed=True, crumple=0.006)
    p.creases(sleeve, sleeve.round, SLEEVE, wool_, both=True)
    p.along_arm(cuff, 0.875, 0.945, 0.010, lambda t: 0.002 * math.sin(math.pi * t))
    p.trousers(trousers, 0.30, 0.014, lambda t: 0.004 * math.sin(9 * t))
    p.boots(boots, cuff, 0.46)
    skirt = p.hang(tunic, 1.005, 0.66, lambda t: 0.008 + 0.050 * t ** 0.8, folds=8, depth=0.012, rows=18, count=104)
    p.creases(skirt, 104, skirt_folds(8, 0.013), tunic_)
    p.trunk(cuff, 0.985, 1.022, 0.024, 5, "belt")
    people.cropped(p, red, low=0.044)
    p.add(hair.beard(0.95, 1.10, 1.0), red, "head")
    mantle(p, cloak, cloak_, band, 0.034, follow=0.95)
    study = people.study("man_head")
    hat = people.felt_hat(0.190, 0.120)
    crown = study.CH + study.HH * study.K
    tip = Matrix.Rotation(math.radians(-10), 3, "X") @ Matrix.Rotation(math.radians(-4), 3, "Y")
    hat.v = [tuple(tip @ (Vector(v) * 1.08) + Vector((0, 0.014, crown - 0.056))) for v in hat.v]
    p.add(hat, [felt, band], "head")
    stand = Stand((-2.335, 7.86, 0), -62)
    near, far = STOVE_TOP + Vector((0.245, -0.270, 0.180)), STOVE_TOP + Vector((0.170, -0.030, 0.290))
    pose = Pose(hips=(0.0, 0.0, -0.018), hip=(6, 0, 0), trunk=(10, 0, 0), chest=(4, 0, 0), head=(4, 6, 2),
        **{"collar.L": (2, 16), "collar.R": (2, 16),
           "hand.L": stand.open(near, (-0.96, 0.10, 0.02), (-0.05, 0.50, -0.86), (0.45, -0.35, -0.82)),
           "hand.R": stand.open(far, (-0.88, -0.10, 0.34), (-0.36, -0.60, -0.72), (0.35, 0.45, -0.82)),
           "foot.L": ((0.12, -0.08, 0.100), (0.25, -1, 0), 12), "foot.R": ((-0.12, 0.08, 0.100), (-0.3, -1, 0), -18)})
    p.put(room, pose, stand.matrix, "wayfarer")
    room.put(wares.stick(1.72, 2), Matrix.Translation((-1.92, 8.46, 0.0)) @ Matrix.Rotation(math.radians(5), 4, "Y"))


def dusk(room):
    wayfarer(room)
    keeper_at_dusk(room)
    for i, ring in enumerate(LIT):
        lantern(room, ring, 20 + 50 * i, seed=21 + i)
    lantern(room, KINDLED, 10, seed=23)
    lantern(room, WAITING, 35, seed=24, lit=False)
    room.put(animals.mirrored(animals.cat()), place(-1.150, 7.14, store.HIGH, turn=-6, size=1.04))


# -- by night ----------------------------------------------------------------------------------------------------------------------------
NIGHT = Vector((-0.585, 6.99, store.HIGH + FOOT * 1.08))          # the only lantern that burns: its ring
BOX = Vector((0.375, 7.16, store.HIGH))                           # the cash box
COIN = Vector((-0.185, 7.390, 1.415))                             # the coin he looks at


def coins(room):
    """Stacks of them in a row, the box they come from, and a purse still to be counted."""
    gold = add("coin", "#f8d354", "#c08a38", gloss=0.6, glow=0.12)
    silver = add("coin-silver", "#dfe3ea", "#8b8fa8", gloss=0.6)
    s = Shape("coins", 3)

    def coin(x, y, z, mat, lie=None):
        s.part(vary=0.10, smooth=False)
        lathe(s, [(0.0, 0.0), (0.0235, 0.0), (0.0250, 0.0014), (0.0250, 0.0062), (0.0235, 0.0074), (0.0, 0.0074)],
            Matrix.Translation((x, y, z)) @ (lie or Matrix.Identity(4)), 18, mat, tint=s.r(0.10))
    stacks = [(-0.335, 7.02, 9, gold), (-0.265, 7.075, 13, gold), (-0.200, 7.015, 11, gold), (-0.130, 7.070, 15, gold), (-0.060, 7.020, 8, silver),
        (0.005, 7.075, 12, silver), (0.070, 7.015, 5, silver), (-0.395, 7.090, 6, gold)]
    for x, y, n, mat in stacks:
        for k in range(n):
            coin(x + s.r(0.0022), y + s.r(0.0022), store.HIGH + 0.0077 * k, mat)
    for i, (x, y) in enumerate(((0.130, 6.955), (0.160, 7.030), (-0.010, 6.930), (-0.110, 6.945), (0.195, 6.930), (-0.300, 6.930))):
        coin(x, y, store.HIGH + 0.001, gold if i % 3 else silver)
    room.put(s)
    # The box: open, its lid leaning back, full.
    s = Shape("cash-box", 1)
    wide, deep, high, t = 0.30, 0.21, 0.115, 0.014
    wood, iron = M["leather-dark"], M.brass
    for q in (-1, 1):
        block(s, (0, q * (deep - t) / 2, high / 2), (wide, t, high), mat=wood, bevel=0.003, tint=0.0)
        block(s, (q * (wide - t) / 2, 0, high / 2), (t, deep - 2 * t, high), mat=wood, bevel=0.003, tint=-0.05)
        block(s, (q * (wide / 2 - 0.020), -deep / 2 - 0.002, high / 2), (0.030, 0.008, high * 1.01), mat=iron, bevel=0.002, tint=0.0)
    block(s, (0, -deep / 2 - 0.003, high * 0.72), (0.046, 0.010, 0.046), mat=iron, bevel=0.003, tint=0.0)
    lid = Matrix.Translation((0, deep / 2, high)) @ Matrix.Rotation(math.radians(-14), 4, "X")
    lid_ = Shape("lid", 1)
    block(lid_, (0, 0.012, 0.100), (wide, 0.024, 0.200), mat=wood, bevel=0.006, tint=0.05)
    for q in (-1, 1):
        block(lid_, (q * (wide / 2 - 0.020), -0.003, 0.100), (0.030, 0.008, 0.202), mat=iron, bevel=0.002, tint=0.0)
    s.take(lid_, lid)
    for i in range(34):
        a, r = 2.399 * i, math.sqrt((i + 0.5) / 34)
        x, y = (wide / 2 - 0.040) * r * math.cos(a), (deep / 2 - 0.038) * r * math.sin(a)
        s.part(vary=0.12, smooth=False)
        lie = Matrix.Rotation(s.r(0.5), 4, "X") @ Matrix.Rotation(s.r(0.5), 4, "Y")
        lathe(s, [(0.0, 0.0), (0.0235, 0.0), (0.0250, 0.0014), (0.0250, 0.0062), (0.0235, 0.0074), (0.0, 0.0074)],
            Matrix.Translation((x, y, high - 0.022 + 0.040 * (1 - r ** 2))) @ lie, 16, gold if i % 4 else silver, tint=s.r(0.12))
    room.put(s, place(*BOX, turn=-10))
    purse, cord = add("purse", "#a8553f", "#5f2f33", figure=1.0), M.rope
    s = Shape("purse", 1)
    s.part(0.0, smooth=True)
    ellipsoid(s, (0, 0, 0.046), X * 0.062, Y * 0.052, Z * 0.050, purse, 24, 14)
    s.part(0.0, smooth=True)
    lathe(s, [(0.018, 0.088), (0.020, 0.100), (0.036, 0.122), (0.030, 0.124), (0.014, 0.104), (0.0, 0.100)], None, 20, purse, tint=0.0)
    tube(s, [(0.021 * math.cos(2 * math.pi * k / 14), 0.021 * math.sin(2 * math.pi * k / 14), 0.094) for k in range(15)], 0.0045, 6, cord, 20)
    room.put(s, place(0.155, 7.215, store.HIGH))


def keeper_by_night(room):
    """He bends over the stacks and holds one coin up to the lantern: is it good? The other hand keeps its place on the counted ones."""
    p = keeper_dressed("keeper-coins", "open", "grip")
    stand = Stand((-0.08, 7.90, 0), -16)
    axis = (0.10, -0.12, 0.98)
    pose = Pose(hips=(0, 0, -0.016), hip=(5, 0, 0), trunk=(12, 2, 0), chest=(7, 2, 0), head=(1, -10, 5),
        **{"collar.L": (0, 12), "collar.R": (8, 16),
           "hand.R": stand.grip("R", COIN - Z * 0.055, axis, (0.55, -0.80, 0.25), (-0.70, 0.05, -0.72)),
           "hand.L": stand.open((0.085, 7.300, store.HIGH + 0.075), (-0.50, -0.82, -0.18), (-0.12, -0.12, -1.0), (0.80, 0.25, -0.40))})
    p.grasp(pose, R=stand.at(COIN - Z * 0.055))
    bones = p.put(room, pose, stand.matrix, "keeper")
    held = stand.matrix @ p.held(bones, "R")
    s = Shape("coin-held", 1)
    s.part(0.0, smooth=False)
    ellipsoid(s, (0, 0, 0), X * 0.027, Y * 0.0045, Z * 0.027, add("coin", "#f8d354", "#c08a38", gloss=0.6, glow=0.12), 22, 10)
    room.put(s, Matrix.Translation(held.translation + Vector((0.004, -0.018, 0.062))) @ Matrix.Rotation(math.radians(-18), 4, "Z"))


def night(room):
    keeper_by_night(room)
    lantern(room, NIGHT, 28, 1.08, 31)
    coins(room)
    blanket = wares.folded(2, 0.44, 0.30, 0.055, 7, [3, 0])
    room.put(blanket, place(-1.005, 7.14, store.HIGH, turn=5))
    room.put(animals.cat_asleep(), place(-1.005, 7.13, store.HIGH + blanket.high, turn=4, size=1.08))


# -- what the room and the painter must know ---------------------------------------------------------------------------------------------
def glasses(hour):
    """Where the lanterns' light stands: (at, its share of a lamp's power)."""
    down = Vector((0, 0, -0.23))
    if hour == "night":
        return [(NIGHT + down, 1.0)]
    return [(LIT[0] + down, 0.55), (LIT[1] + down, 0.55), (KINDLED + down, 0.60)]


def lights(hour):
    for at, share in glasses(hour):
        stage.lamp("lamp", "POINT", at, 40 * share, shadow_soft_size=0.05)
    if hour == "night":                                           # what the glass throws forward: on his face, on the cat
        stage.lamp("lamp", "POINT", (-0.420, 6.90, 1.500), 7, shadow_soft_size=0.10)
        stage.lamp("lamp", "POINT", (-1.050, 6.62, 1.330), 7, shadow_soft_size=0.10)
        return
    stage.lamp("lamp", "POINT", (-0.300, 6.92, 1.420), 8, shadow_soft_size=0.10)
    stage.lamp("lamp", "POINT", (-1.100, 6.66, 1.300), 5, shadow_soft_size=0.10)
    stage.lamp("lamp", "POINT", store.LAMP + Vector((0, 0, -0.27)), 26, shadow_soft_size=0.05)
    stage.lamp("lamp", "POINT", store.DOOR_LAMP + Vector((0, 0, -0.25)), 20, shadow_soft_size=0.05)
    stage.lamp("fire", "POINT", STOVE_TOP + Vector((0.10, -0.24, 0.10)), 6, shadow_soft_size=0.06)      # the stove's glow on who stands over it


# What the painter takes of an hour instead of its own (store.facts): at dusk the kettle steams from its other side.
MORE = {"dusk": {"steam": [{"at": [store.STOVE.x - 0.305, store.STOVE.y - 0.13, 1.165], "high": 46, "wide": 6, "turn": -1.0}]}}
