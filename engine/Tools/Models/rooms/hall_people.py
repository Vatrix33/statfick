# Who is in the Institute's hall (GM7 step D8, GM7-18). By day the teacher draws a sign in light on her slate for two of the smallest class, and
# the healer kneels before a new boy and ties the girdle of his first white robe, which he has put on over his own clothes. The teacher and the
# healer are the same persons at every hour: one function dresses each, another says what she does.
import math

from mathutils import Matrix, Vector

import body
import hair
import hall
import people
from acting import Actor
from emporium_people import ring_of
from kit import Shape, X, Y, Z, ellipsoid, kit2, lathe, oval, smoothstep, spline_path, sweep, tube
from people import SLEEVE, Person, body_folds, skirt_folds
from tones import M, add

weights = people.skeleton
FINE = []                                                         # where children's hands are: their line is thinner (paint.py, `fine`)


def stole(p, mat, edge, out, low=0.80, wide=0.036, at=0.062):
    """A band of cloth round the neck, its two ends down the front to `low`."""
    for side in (1, -1):
        mb, edge_ = kit2.MB(f"stole-{side}"), kit2.MB(f"stole-edge-{side}")
        points, front = [], 0.0
        for z in (1.350, 1.300, 1.200, 1.080, 0.960, low):
            x = side * at
            ring = body.torso_ring(max(z, 0.88), out + (0.030 * smoothstep(1.0, 0.8, z)), 180)
            near = min((q for q in ring if q[1] < 0.01), key=lambda q: abs(q[0] - x))
            front = min(near[1] - 0.002, front + 0.012)                    # from the breast on it hangs straight
            points.append(Vector((x, front, z)))
        path, _ = spline_path(points, 40)
        sweep(mb, path, [Vector((0, -1, 0))] * 40, lambda i: [(0.004, -wide / 2), (0.004, wide / 2), (-0.004, wide / 2), (-0.004, -wide / 2)])
        p.add(mb, mat, weights.trunk_weights)
        tail = path[-7:]
        sweep(edge_, [q + Vector((0, -0.003, 0)) for q in tail], [Vector((0, -1, 0))] * 7,
            lambda i: [(0.0045, -wide / 2 - 0.001), (0.0045, wide / 2 + 0.001), (-0.004, wide / 2 + 0.001), (-0.004, -wide / 2 - 0.001)])
        p.add(edge_, edge, weights.trunk_weights)
    ring_of(p, mat, 1.352, 0.020, 0.012, -0.012, "stole-neck", 26, 0.72, "chest")


def curls(count=90, size=0.026, off=0.016, low=0.060, seed=0.0):
    """Close black curls all over the head, but for the face."""
    mb = kit2.MB("curls")
    H = people.woman_head.H
    for k in range(count):
        t = (k + 0.5) / count
        up = low + (0.2262 - low) * (1 - (1 - t) ** 1.6)
        turn = (k * 137.508 + seed) % 360
        front = abs((turn + 180) % 360 - 180)
        if front < 62 and up < 0.186 or front < 78 and up < 0.115:
            continue
        c, n = H(turn, up, off)
        ellipsoid(mb, c, X * size, Y * size, Z * size * 0.9, 0, 10, 7)
    return mb


def teacher(left="open", right="grip", face="teacher"):
    """The teacher: forty, dark and upright, close black curls gathered high, gold at her ears; a deep blue robe with a golden edge, white
    sleeves in its wide ones, a pale stole."""
    p = Person("woman", "slender", ("#96613f", "#5e3a30", "#7a4c38"), face, 1.03)
    robe, robe_ = p.cloth("teacher-robe", "#3b57a4", "#202f66")
    inner, inner_ = p.cloth("teacher-inner", "#f6f0e6", "#b2a8ba")
    band, _ = p.cloth("teacher-stole", "#e4e6f0", "#9a9cba")
    silver = add("teacher-silver", "#f0cb62", "#ab7c3c", figure=1.0, gloss=0.6)
    black = add("teacher-hair", "#40333d", "#1f1826", figure=1.0)
    shoe = add("teacher-shoe", "#6b4636", "#3c2729", figure=1.0)
    p.arms(left, right)
    p.trunk(inner, 1.20, 1.356, 0.010, 14)
    chest = p.trunk(robe, 0.955, 1.325, 0.018, 34, "robe")
    p.creases(chest, 72, body_folds(0.14, 1.0, 0.010), robe_)
    sleeve = p.along_arm(robe, 0.0, 0.78, 0.017, lambda t: 0.012 * math.sin(math.pi * min(1, t)) + 0.060 * max(0.0, t - 0.42) ** 1.5 * 2.2,
        closed=True, crumple=0.006, edge=silver)
    p.creases(sleeve, sleeve.round, SLEEVE, robe_, both=True)
    p.along_arm(inner, 0.55, 0.92, 0.011, lambda t: 0.004)
    p.boots(shoe, shoe, 0.20)
    skirt = p.hang(robe, 1.000, 0.080, lambda t: 0.010 + 0.100 * t ** 0.85, folds=9, depth=0.020, rows=34, edge=silver, count=108)
    p.creases(skirt, 108, skirt_folds(9, 0.018), robe_)
    p.trunk(silver, 0.985, 1.010, 0.026, 4, "belt")
    stole(p, band, silver, 0.030)
    p.add(people.woman_head.cap_mesh(), black, "head")
    p.add(curls(), black, "head")
    bun = kit2.MB("bun")
    top = people.woman_head.H(180, 0.205, 0.040)[0]
    for k in range(34):
        z = 1 - 2 * (k + 0.5) / 34
        a = 2.39996 * k
        r = math.sqrt(1 - z * z)
        ellipsoid(bun, top + Vector((r * math.cos(a), r * math.sin(a), z)) * 0.044, X * 0.022, Y * 0.022, Z * 0.021, 0, 10, 7)
    ellipsoid(bun, top, X * 0.050, Y * 0.050, Z * 0.050, 0, 14, 9)
    p.add(bun, black, "head")
    rings = kit2.MB("earrings")
    for side in (1, -1):
        c = people.woman_head.H(side * 88, 0.050, 0.012)[0]
        ellipsoid(rings, c, X * 0.0055, Y * 0.0055, Z * 0.0100, 0, 12, 7)
    p.add(rings, silver, "head")
    del inner_
    return p


def teaching(room):
    """By day she has just drawn the sign: the wand's tip still beside it, her face to the class, her other hand open to ask what it is."""
    p = teacher()
    her = Actor(p, (1.77, 8.06, 0), 14, short=0.004)
    her.body(hips=(0, 0, 0), hip=(0, 0, 2), trunk=(3, 0, -2), chest=(2, 0, 0), collar_R=(12, 14), collar_L=(6, 6))
    tip = hall.slate_at(0.245, 0.10, 0.060)
    end = Vector((1.520, 7.555, 1.500))
    stick = (tip - end).normalized()
    her.grip("R", end, (-0.6, 0.3, -0.9), (-0.45, -0.60, 0.45), stick, -1)
    her.hand("L", (1.850, 7.725, 1.095), (0.9, 0.3, -0.6), (0.30, -0.90, -0.06), (-0.10, -0.02, 0.98))
    for side, ahead in (("L", 0.075), ("R", 0.030)):                       # the tips of her shoes under the hem
        her.step(side, ahead)
    her.look((2.40, 7.15, 1.24), 4)
    her.put(room, "teacher")
    s = Shape("wand", 1)
    line = [end - stick * 0.075, end + stick * 0.10, tip]
    tube(s, line, lambda t: 0.0080 - 0.0042 * t, 9, M["hall-beam"], 12, tint=0.0)
    for t in (0.055, 0.075):
        c = end + stick * t
        lathe(s, [(0.0078, -0.005), (0.0105, 0.0), (0.0078, 0.005)], Matrix.Translation(c) @ Z.rotation_difference(stick).to_matrix().to_4x4(), 12,
            M["hall-gold"], tint=0.0)
    room.put(s)
    s = Shape("wand-light", 1)
    s.part(0.0, smooth=True)
    ellipsoid(s, tip, X * 0.014, Y * 0.014, Z * 0.014, M["flame-in"], 12, 8)
    room.put(s, shadow=False, ink=False)


def pupil(p, sash):
    """What the smallest class wears: a grey-blue tabard over a white shirt, a sash in the year's colour, dark hose, soft boots."""
    shirt, shirt_ = p.cloth("pupil-shirt", "#f8f2e6", "#b6aaba")
    tabard, tabard_ = p.cloth("pupil-tabard", "#7f9fcc", "#4a6294")
    hose = add("pupil-hose", "#56607c", "#33395a", figure=1.0)
    boot, cuff = add("pupil-boots", "#75503c", "#43302f", figure=1.0), add("pupil-cuffs", "#94694c", "#5a3f3d", figure=1.0)
    p.trunk(shirt, 0.96, 1.350, 0.010, 34)
    p.trunk(shirt, 1.340, 1.362, 0.017, 4)
    sleeve = p.along_arm(shirt, 0.0, 0.88, 0.015, lambda t: 0.014 * math.sin(math.pi * min(1, t * 1.05)) ** 0.8, closed=True, crumple=0.007)
    p.creases(sleeve, sleeve.round, SLEEVE, shirt_, both=True)
    p.along_arm(tabard, 0.850, 0.895, 0.014)
    chest = p.trunk(tabard, 0.955, 1.328, 0.018, 34, "tabard")
    p.creases(chest, 72, body_folds(0.14, 1.0, 0.010), tabard_)
    p.trousers(hose, 0.22, 0.011)
    p.boots(boot, cuff, 0.24)
    p.trunk(sash, 0.980, 1.018, 0.027, 5, "belt")
    return tabard, tabard_


def girl(face="pupil-girl", left="open", right="open", low=0.62):
    """Ten years old, copper plaits, freckles; she always has the answer. `low`: how far her tabard hangs down (it lies on the lap of one
    who sits)."""
    p = Person("woman", "slender", ("#fcdcc6", "#dd9f8b", "#ecb4a3"), face, 0.80, 1.26, 1.30)
    p.child()
    p.arms(left, right)
    tabard, tabard_ = pupil(p, add("pupil-sash-red", "#cf4a40", "#84293c", figure=1.0))
    skirt = p.hang(tabard, 1.000, low, lambda t: 0.012 + 0.085 * t, folds=8, depth=0.014, rows=16, count=104)
    p.creases(skirt, 104, skirt_folds(8, 0.014), tabard_)
    copper = add("girl-hair", "#d9743c", "#8f3f34", figure=1.0)
    p.add(people.woman_head.cap_mesh(), copper, "head")
    locks, braids, bows = hair.plaits()
    p.add(locks, copper, "head")
    p.add(braids, copper, hair.falls(1.37, 1.27))
    p.add(bows, add("pupil-sash-red", "#cf4a40", "#84293c", figure=1.0), hair.falls(1.37, 1.27))
    return p


def seated(p, along):
    """A pupil on the class's bench, at `along` from its middle, feet on the floor. Returns the actor and the matrix one places the hands by."""
    who = Actor(p, hall.STUDENTS @ Vector((along, 0.02, 0)), -42)
    m, flat = who.matrix, who.matrix.to_3x3()
    who.body(hips=(0, 0, hall.SEAT + 0.080 - 0.88 * p.size), hip=(4, 0, 0), trunk=(6, 0, 0), chest=(2, 0, 0), collar_R=(4, 8), collar_L=(4, 6))
    for side, s in (("L", 1), ("R", -1)):
        who.foot(side, m @ Vector((0.080 * s, -0.36, 0.082)), flat @ Vector((0.12 * s, -0.8, 1.0)), 6 * s)
    return who, m, flat


def answering(room):
    """She sits on the bench with one arm straight up."""
    her, m, flat = seated(girl(low=0.87), -0.30)
    her.body(collar_R=(4, 30))
    her.hand("L", m @ Vector((0.090, -0.255, 0.440)), flat @ Vector((0.9, 0.4, -0.4)), flat @ Vector((-0.25, -0.95, -0.12)), (0, 0, -1))
    her.hand("R", m @ Vector((-0.125, -0.07, 1.105)), flat @ Vector((-1, -0.1, 0.1)), (-0.08, -0.05, 1.0), flat @ Vector((0.75, -0.65, 0.0)))
    FINE.append((*(m @ Vector((-0.125, -0.07, 1.165))), 0.11, 0.6))
    her.look((1.10, 7.10, 1.44), -5)
    her.put(room, "pupil-girl")


def lad(face="pupil-lad", left="open", right="open", low=0.70):
    """Eleven, black straight hair to his ears, a quiet one."""
    p = Person("man", "slender", ("#f2cba4", "#c18f74", "#d8a98a"), face, 0.84, 1.22, 1.26)
    p.child()
    p.arms(left, right)
    tabard, tabard_ = pupil(p, add("pupil-sash-green", "#4f9a6a", "#2c5a50", figure=1.0))
    skirt = p.hang(tabard, 1.000, low, lambda t: 0.012 + 0.060 * t, folds=7, depth=0.012, rows=14, count=98)
    p.creases(skirt, 98, skirt_folds(7, 0.013), tabard_)
    black = add("lad-black", "#453b4a", "#231d2e", figure=1.0)
    study = people.study("man_head")
    p.add(study.cap_mesh(), black, "head")
    p.add(study.hair_mesh(), black, "head")
    return p


def trying(room):
    """He tries the sign himself: a small one stands over the palm he holds out beside him, between him and the girl, and he looks at it."""
    him, m, flat = seated(lad(low=0.87), 0.30)
    palm, along = hall.PALM, Vector((-0.70, -0.62, 0.30)).normalized()
    him.hand("R", palm - along * 0.070, (0.1, -0.3, -1.0), along, (0.22, 0.20, 0.95))
    him.hand("L", m @ Vector((0.090, -0.255, 0.455)), flat @ Vector((0.9, 0.4, -0.4)), flat @ Vector((-0.25, -0.95, -0.12)), (0, 0, -1))
    FINE.append((*palm, 0.11, 0.6))
    him.look(palm + Vector((0.0, 0.0, hall.SMALL)), 3)
    him.put(room, "pupil-lad")
    s = Shape("small-sign", 1)
    c = palm + Vector((0, 0, hall.SMALL))
    hall.magic.sign(s, hall.SIGN, 0.0074, lambda x, z: c + Vector((x, 0, z)), add("small-sign", "#ffeb9c", "#ffd35c", glow=1.0), 2.6)
    room.put(s, shadow=False, ink=False)


def healer(left="open", right="open", face="healer", kneels=None):
    """The healer: past fifty, full and warm, grey hair tied back, a leaf-green robe with a cream apron, the sun of her craft at her shoulder.
    `kneels`: how far down she is; her robe then lies round her on the floor and over her heels."""
    p = Person("woman", "strong", ("#f0c3a2", "#c08370", "#d9a08a"), face, 1.0)
    robe, robe_ = p.cloth("healer-robe", "#5c9a62", "#33604f")
    linen, linen_ = p.cloth("healer-linen", "#fbf4e6", "#bcaab8")
    gold = add("healer-gold", "#f0cb62", "#ab7c3c", figure=1.0, gloss=0.6)
    grey = add("healer-hair", "#b9b0b4", "#766d84", figure=1.0)
    shoe = add("healer-shoe", "#75503c", "#43302f", figure=1.0)
    p.arms(left, right)
    p.trunk(linen, 1.12, 1.352, 0.010, 22)
    chest = p.trunk(robe, 0.955, 1.300, 0.017, 32, "robe")
    p.creases(chest, 72, body_folds(0.14, 1.0, 0.010), robe_)
    sleeve = p.along_arm(robe, 0.0, 0.52, 0.017, lambda t: 0.016 * math.sin(math.pi * t), closed=True, crumple=0.007)
    p.creases(sleeve, sleeve.round, SLEEVE[:2] + SLEEVE[3:], robe_, both=True)
    p.along_arm(linen, 0.47, 0.575, 0.024, lambda t: 0.006 * math.sin(math.pi * t))
    p.boots(shoe, shoe, 0.18)
    low, wide = (0.08, 0.105) if kneels is None else (kneels + 0.020, 0.130)
    hang = p.hang(robe, 1.000, low, lambda t: 0.010 + wide * t ** 0.8, folds=9, depth=0.020, rows=30, edge=gold, count=108)
    apron = p.hang(linen, 1.006, low + 0.10, lambda t: 0.026 + wide * (0.86 * t) ** 0.8, reach=52, folds=9, depth=0.0155, rows=26)
    for mesh in (hang, apron) if kneels else ():
        for i, v in enumerate(mesh.v):                                    # forward over the knees, back over the shins
            t = min(1.0, max(0.0, (1.0 - v[2]) / (1.0 - low)))
            knee = 0.115 * math.sin(math.pi / 2 * min(1, t * 1.25)) if v[1] < 0 else 0.0
            train = 0.36 * t ** 2.2 if v[1] > 0 else 0.0
            spread_ = 1 + 0.16 * smoothstep(0.86, 1.0, t)
            mesh.v[i] = Vector((v[0] * spread_, v[1] * spread_ - knee * abs(math.cos(math.atan2(v[0], -v[1]))) + train * abs(v[1]) / (abs(v[1]) + abs(v[0]) * 0.6
                + 1e-6), v[2]))
    p.creases(hang, 108, skirt_folds(9, 0.018), robe_)
    p.trunk(gold, 0.985, 1.014, 0.032, 4, "belt")
    sun = kit2.MB("healer-sun")
    c = Vector(min((q for q in body.torso_ring(1.235, 0.021, 180) if q[1] < 0), key=lambda q: abs(q[0] - 0.052)))
    ellipsoid(sun, c, X * 0.015, Y * 0.005, Z * 0.015, 0, 16, 8)
    for k in range(8):
        a = 2 * math.pi * k / 8
        ellipsoid(sun, c + Vector((math.sin(a), 0, math.cos(a))) * 0.025, X * 0.0045, Y * 0.004, Z * 0.0045, 0, 8, 6)
    p.add(sun, gold, weights.trunk_weights)
    del linen_
    p.add(people.woman_head.cap_mesh(), grey, "head")
    locks, ribbon = hair.tied(-1)
    p.add(locks, grey, hair.falls(1.37, 1.27))
    p.add(ribbon, robe, "head")
    return p


NEW = Vector((-1.62, 7.30, 0))


def newcomer(face="newcomer"):
    """Twelve, sandy hair, a fisher's boy in his own blue jersey, brown trousers and boots; over them, to his shins, the white robe."""
    p = Person("man", "slender", ("#eebf9a", "#bf846c", "#d69e84"), face, 0.86, 1.20, 1.20)
    p.child()
    white, white_ = p.cloth("new-robe", "#fdf9f1", "#bfb4ca")
    jersey, jersey_ = p.cloth("new-jersey", "#3f7a94", "#28506c")
    trousers = add("new-trousers", "#8c6a4c", "#523a39", figure=1.0)
    boot, cuff = add("new-boots", "#5f4334", "#382629", figure=1.0), add("new-cuffs", "#7f5b44", "#4c3434", figure=1.0)
    blue = add("new-girdle", "#3f6db4", "#294478", figure=1.0)
    sandy = add("new-hair", "#c9945a", "#84543e", figure=1.0)
    p.arms("open", "open")
    p.trunk(jersey, 0.96, 1.350, 0.010, 34)
    ring_of(p, jersey, 1.352, 0.012, 0.0135, 0.0, "roll", 0, 1.0, "chest")
    p.along_arm(jersey, 0.45, 0.90, 0.013, lambda t: 0.004 * math.sin(math.pi * t), closed=True, crumple=0.005)
    p.along_arm(jersey, 0.86, 0.91, 0.017)
    chest = p.trunk(white, 0.955, 1.318, 0.020, 34, "robe")
    p.creases(chest, 72, body_folds(0.14, 1.0, 0.010), white_)
    ring_of(p, blue, 1.318, 0.023, 0.0070, -0.006, "robe-neck", 0, 1.0, "chest")
    sleeve = p.along_arm(white, 0.0, 0.70, 0.020, lambda t: 0.014 * math.sin(math.pi * min(1, t)) + 0.056 * max(0.0, t - 0.35) ** 1.4 * 2.0,
        closed=True, crumple=0.007, edge=blue)
    p.creases(sleeve, sleeve.round, SLEEVE, white_, both=True)
    p.trousers(trousers, 0.16, 0.014)
    p.boots(boot, cuff, 0.26)
    skirt = p.hang(white, 1.000, 0.34, lambda t: 0.014 + 0.095 * t ** 0.85, folds=8, depth=0.018, rows=26, edge=blue, count=104)
    p.creases(skirt, 104, skirt_folds(8, 0.016), white_)
    p.trunk(blue, 0.984, 1.010, 0.031, 4, "girdle")
    study = people.study("man_head")
    p.add(study.cap_mesh(), sandy, "head")
    p.add(study.hair_mesh(), sandy, "head")
    del jersey_
    return p


def on_trunk(who, z, out, turn):
    """A place on a person who stands in the room: at the height z of the trunk (in rest), `out` over the skin, `turn` degrees from the front to
    the figure's left. To be asked before the next person is made: the body's measures are one set for all."""
    q = Vector(body.torso_ring(z, out, 180)[round(turn / 2) % 180])
    return who.matrix @ (people.bend(people.lifted(q), weights.trunk_weights(q), who.bones) * who.person.size)


def robed(room):
    """He stands as still as he can, his arms held out, and looks down at himself."""
    p = newcomer()
    him = Actor(p, NEW, 30)
    m = him.matrix
    him.body(hips=(0, 0, 0), hip=(-1, 0, 0), trunk=(0, 0, 0), chest=(0, 0, 0), collar_L=(4, 12), collar_R=(4, 12))
    for side, s, out, high, up in (("L", 1, 0.500, 1.398, 0.32), ("R", -1, 0.480, 1.060, -0.30)):       # nearly straight: the forearm runs through
        him.hand(side, m @ Vector((out * s, -0.060, high)), m.to_3x3() @ Vector((0.0, 0.7, -0.8)),               # the middle of its wide sleeve
            m.to_3x3() @ Vector((0.93 * s, -0.22, up)), m.to_3x3() @ Vector((0.10 * s, -0.20, -0.97)))
    him.look(NEW + Vector((0.62, -0.62, 1.02)), 5)
    him.put(room, "newcomer")
    return him


def fitting(room, him):
    """By day she kneels beside him and ties the girdle, its ends still in her hands, and looks up to see what he says."""
    down = 0.525
    knot = on_trunk(him, 0.997, 0.040, 14)                               # on the girdle itself, before the healer's body is made
    p = healer("grip", "grip", kneels=down)
    at = NEW + Vector((0.545, -0.130, 0))
    her = Actor(p, at, -70)
    m = her.matrix
    her.body(hips=(0, 0, -down), hip=(3, 0, 0), trunk=(4, 0, 0), chest=(3, 0, 0), collar_L=(10, 6), collar_R=(10, 6))
    for side, s in (("L", 1), ("R", -1)):
        her.foot(side, m @ Vector((0.085 * s, 0.34, 0.100)), m.to_3x3() @ Vector((0.12 * s, -0.9, -0.5)), 4 * s, 62)
    ends = [knot + him.matrix.to_3x3() @ Vector(v) for v in ((0.125, -0.030, 0.012), (-0.080, -0.085, -0.010))]
    her.grip("L", ends[1], m.to_3x3() @ Vector((0.9, 0.3, -0.7)), (ends[1] - at + Vector((0, 0, -0.80))).normalized(), (ends[1] - knot).normalized())
    her.grip("R", ends[0], m.to_3x3() @ Vector((-0.9, 0.3, -0.7)), (ends[0] - at + Vector((0, 0, -0.80))).normalized(), (ends[0] - knot).normalized())
    her.look(NEW + Vector((0.05, -0.80, 1.28)), -4)
    her.put(room, "healer")
    s = Shape("girdle-ends", 1)
    blue = add("new-girdle", "#3f6db4", "#294478", figure=1.0)
    for side in "RL":
        held = her.held(side).translation
        way = (held - knot).normalized()
        path, _ = spline_path([knot, knot.lerp(held, 0.5) - Z * 0.006, held], 12)
        sweep(s, path, [Z] * 12, lambda i: oval(0.0045, 0.0085, 8), mat=blue)
        path, _ = spline_path([held, held + way * 0.030 - Z * 0.040, held + way * 0.022 - Z * 0.150, held + way * 0.030 - Z * 0.205], 18)
        sweep(s, path, [Vector((0, -1, 0))] * 18, lambda i: oval(0.0045, 0.0085 + 0.004 * smoothstep(12, 17, i), 8), mat=blue)
    s.part(0.0, smooth=True)
    ellipsoid(s, knot, X * 0.018, Y * 0.014, Z * 0.015, blue, 14, 8)
    room.put(s)


def build(room, hour):
    """By day a teacher and her class, a healer and a new boy. The other hours' scenes come later: until then the hall by itself."""
    del FINE[:]
    if hour == "day":
        teaching(room)
        answering(room)
        trying(room)
        fitting(room, robed(room))
