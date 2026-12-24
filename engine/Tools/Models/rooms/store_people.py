# Who is in the town's General Store (GM6 step C2), as in the old room: the keeper with the long grey-white beard behind the counter, the pointing
# traveller in cloak and wide hat with a pack (the store's own Camping Supplies), the customer with the red kerchief and the basket (here a girl
# sent on an errand, who has found the cat), the black cat on the counter and the dog (store.py lays it on the rug).
import math

from mathutils import Matrix, Vector

import animals
import body
import fitbody
import goods
import hair
import kit
import people
import store
import things
from kit import Curve1, Shape, X, Y, Z, ellipsoid, kit2, oval, place, smoothstep, spline_path, sweep, tube
from people import Person, Pose
from tones import M, add

weights = people.skeleton


def bib(p, mat, edge, low=1.030, high=1.262, out=0.020, spread=(66, 40)):
    """An apron's bib over the chest with its band round the neck."""
    made = kit2.MB("bib")
    rows, n = 14, 16
    lines = []
    for i in range(rows + 1):
        z = low + (high - low) * i / rows
        half = math.radians(spread[0] + (spread[1] - spread[0]) * i / rows)
        ring = body.torso_ring(z, out, 180)
        lines.append(made.add([ring[round(math.degrees(-half + 2 * half * k / n) / 2) % 180] for k in range(n + 1)]))
    for a, b in zip(lines, lines[1:]):
        made.bridge(a, b, 0, closed=False)
    for index in range(len(made.f)):
        if index // n >= rows - 1:
            made.m[index] = 1
    p.add(made, [mat, edge], weights.trunk_weights)
    for side in (1, -1):
        strap = kit2.MB("strap")
        turn = round(spread[1] / 2.1)
        a, b = (Vector(body.torso_ring(z, out + 0.001, 180)[(side * turn) % 180]) for z in (high - 0.007, high + 0.040))
        path, _ = spline_path([a, b, Vector((side * 0.070, 0.010, 1.360)), Vector((side * 0.045, 0.062, 1.352))], 18)
        away = [(q - Vector((q.x * 0.4, 0.01, 1.22))).normalized() for q in path]
        sweep(strap, path, away, lambda i: oval(0.004, 0.013, 10))
        p.add(strap, edge, weights.trunk_weights)


SLEEVE = [([(0.60, 0.10), (0.66, 0.24), (0.70, 0.36)], 0.012, 0.3), ([(0.72, 0.60), (0.66, 0.74), (0.60, 0.86)], 0.010, 0.3), ([(0.82, 0.05), (0.90, 0.16), (0.96, 0.22)], 0.010, 0.4),
          ([(0.30, 0.55), (0.42, 0.62), (0.52, 0.72)], 0.010, 0.5), ([(0.10, 0.80), (0.24, 0.90), (0.36, 0.96)], 0.011, 0.3)]


def body_folds(low, high, depth=0.010):
    """Folds of a shirt or a tunic over its belt: they rise from it, some lean; two from the armpits."""
    out = []
    for v, lean, long_ in ((0.045, 0.02, 0.30), (0.115, 0.035, 0.42), (0.19, 0.01, 0.34), (0.27, -0.02, 0.30), (0.955, -0.02, 0.30), (0.885, -0.035, 0.42), (0.81, -0.01, 0.34),
            (0.73, 0.02, 0.30), (0.42, 0.01, 0.4), (0.58, -0.01, 0.4)):
        out.append(([(low, v), (low + (high - low) * long_ * 0.5, v + lean * 0.4), (low + (high - low) * long_, v + lean)], depth, 0.15))
    for v, w in ((0.22, 0.13), (0.78, 0.87)):
        out.append(([(high * 0.90, v), (high * 0.80, (v + w) / 2), (high * 0.72, w)], depth, 0.2))
    return out


def skirt_folds(folds, wide=0.016, skip=1):
    """A skirt's: a stroke down the inside of every fold, long and short by turns, widest at the hem."""
    out = []
    for m in range(folds):
        v = ((math.pi - 0.7 + 2 * math.pi * m) / folds / (2 * math.pi)) % 1.0
        if m % skip == 0:
            top = 0.10 if m % 2 else 0.34
            out.append(([(top, v), (0.65, v + 0.002), (0.985, v)], wide * (1.0 if m % 2 else 0.8), 0.92))
    return out


def keeper(room):
    """Old, round-cheeked and bald, white beard to his chest: he holds a lantern up over the counter, his other hand on the wood."""
    p = Person("man", "strong", ("#f8d3b6", "#cf8d76", "#e3b2a0"), "keeper", 0.985)
    shirt, shirt_ = p.cloth("keeper-shirt", "#f4ead6", "#b5a1aa")
    vest, vest_ = p.cloth("keeper-vest", "#7b8a4a", "#48533f")
    apron, apron_ = p.cloth("keeper-apron", "#d9a94f", "#93643f")
    edge = add("keeper-edge", "#a9773a", "#6b4735", figure=1.0)
    white = add("keeper-beard", "#f3eee8", "#b3a8bf", figure=1.0)
    wire = add("wire", "#e2b64e", "#9a6b36", figure=1.0)
    trousers = add("keeper-trousers", "#6d5a4a", "#3f3238", figure=1.0)
    p.arms(right="open")
    p.trunk(shirt, 0.96, 1.356, 0.012, 34)
    p.trunk(shirt, 1.345, 1.368, 0.019, 4)
    sleeve = p.along_arm(shirt, 0.0, 0.90, 0.016, lambda t: 0.013 * math.sin(math.pi * min(1, t * 1.1)) ** 0.8, closed=True, crumple=0.0065)
    p.creases(sleeve, sleeve.round, SLEEVE, shirt_, both=True)
    p.along_arm(edge, 0.425, 0.455, 0.031)                                                           # a garter
    p.along_arm(shirt, 0.885, 0.945, 0.011, lambda t: 0.002 * math.sin(math.pi * t))
    coat = body.torso_shell("vest", 0.955, 1.335, 0.020, 34, count=72)
    cut = {i for i in range(len(coat.f)) if (i % 72) in (0, 71) or ((i % 72) in (1, 2, 69, 70) and i // 72 > 24)}
    coat.m = [m for i, m in enumerate(coat.m) if i not in cut]
    coat.f = [f for i, f in enumerate(coat.f) if i not in cut]
    p.add(coat, vest, weights.trunk_weights)
    p.creases(coat, 72, body_folds(0.16, 1.0, 0.011), vest_)
    p.trousers(trousers, 0.10, 0.018)
    p.hang(apron, 1.015, 0.45, lambda t: 0.030 + 0.080 * t ** 0.7, reach=80, folds=5, depth=0.010, edge=edge)
    bib(p, apron, edge, 1.026, 1.225, 0.025, (52, 44))
    p.trunk(edge, 0.995, 1.026, 0.033, 4, "band")
    p.add(hair.beard(1.85, 1.35, 1.2), white, "head")
    p.add(hair.wreath(), white, "head")
    p.add(hair.brows(), white, "head")
    p.add(people.spectacles(p.head, 0.0175, 0.0345, 1.4800), wire, "head")
    at = Vector((-0.42, 7.92, 0))
    room_matrix = Matrix.Translation(at) @ Matrix.Rotation(math.radians(27), 4, "Z")
    to = room_matrix.inverted()
    flat = to.to_3x3()
    ring = Vector((0.17, 7.30, 1.845))
    pose = Pose(hips=(0, 0, -0.01), hip=(2, 0, 0), trunk=(6, 6, 2), chest=(3, 5, 2), head=(-1, 14, -4),
                **{"collar.L": (12, 12), "collar.R": (2, 6),
                   "hand.L": (to @ (ring + Vector((-0.055, 0.045, 0.030))), flat @ Vector((0.2, 0.2, -1.0)), flat @ Vector((0.72, -0.62, 0.18)), flat @ Vector((0.10, -0.10, -1.0))),
                   "hand.R": (to @ Vector((-0.74, 7.30, store.HIGH + 0.045)), flat @ Vector((-0.75, 0.45, 0.25)), flat @ Vector((0.10, -0.98, -0.10)), flat @ Vector((0.0, -0.08, -1.0)))})
    bones = p.put(room, pose, room_matrix, "keeper")
    grip = (room_matrix @ p.held(bones, "L")).translation - Z * 0.006
    iron, glass = things.lantern(1.0, 11)
    room.put(iron, Matrix.Translation(grip) @ place(turn=24))
    room.put(glass, Matrix.Translation(grip) @ place(turn=24), shadow=False)
    print(f"checked the keeper's lantern hangs at ({grip.x:.2f}, {grip.y:.2f}, {grip.z:.2f}), its light at {tuple(round(v, 2) for v in store.HELD)}")


def mantle(p, mat, tones, collar, off=0.020, count=96, low=1.0):
    """A short cloak over the shoulders to the elbows, open in front, its folds deepening downward, the hood lying on the back."""
    fitbody.drape_on_shoulders()
    mb = kit2.MB("mantle")
    rows = 22
    lines = []
    for i in range(rows + 1):
        t = i / rows
        row = []
        for k in range(count + 1):
            turn = 14 + 332 * k / count
            q, n = body.cape(min(t * 1.25, 1.0), turn, off)
            below = max(0.0, t * 1.25 - 1.0)
            fold = 0.011 * t ** 1.3 * math.sin(math.radians(turn) * 13)
            flat = Vector((n.x, n.y, 0)).normalized()
            row.append(q + n * fold + flat * (0.05 * below) - Z * (0.62 * below))
        lines.append(mb.add(row))
    for a, b in zip(lines[1:], lines):
        mb.bridge(a, b, 0, closed=False)

    def rule(q):
        down = smoothstep(1.34, 1.20, q.z) * 0.35
        side = smoothstep(0.10, 0.19, abs(q.x))
        arm = "upper_arm." + ("L" if q.x > 0 else "R")
        return weights.blend([("chest", 1 - down * side), (arm, down * side)])
    p.add(mb, mat, rule)
    p.creases(mb, count + 1, [([(0.22, v), (0.6, v + 0.004), (0.99, v)], 0.013, 0.85) for v in (0.06 + 0.075 * j for j in range(13))], tones)
    # The hood: a rolled fall of cloth round the neck, a bag behind.
    roll = kit2.MB("hood")
    pts = []
    for k in range(25):
        a = math.radians(24 + 312 * k / 24)
        back = max(0.0, -math.cos(a))
        pts.append(Vector((0.078 * math.sin(a) * (1 + 0.28 * back), 0.010 - 0.070 * math.cos(a) * (1 + 0.45 * back), 1.362 + 0.004 - 0.030 * max(0, math.cos(a)) - 0.004 * back)))
    size = Curve1([(0, 0.008), (0.15, 0.020), (0.5, 0.036), (0.85, 0.020), (1, 0.008)])
    path, share = spline_path(pts, 44)
    sweep(roll, path, [Z] * 44, lambda i: oval(size(share[i]) * 0.9, size(share[i]), 16))
    ellipsoid(roll, Vector((0, 0.125, 1.300)), X * 0.095, Vector((0, 0.045, 0.02)), Vector((0, 0.018, -0.090)), 0, 24, 14)
    p.add(roll, mat, "chest")
    clasp = kit2.MB("clasp")
    ellipsoid(clasp, Vector(body.torso_ring(1.322, 0.026, 180)[0]), X * 0.017, Y * 0.008, Z * 0.017, 0, 16, 8)
    p.add(clasp, collar, "chest")


def traveller(room):
    """Back from the road and off again: hat, green cloak, the pack on her back; one hand on its strap, the other pointing up at the shelf."""
    p = Person("woman", "average", ("#f3caa6", "#c98a74", "#dda592"), "traveller", 1.0)
    cloak, cloak_ = p.cloth("traveller-cloak", "#94466a", "#542a4e")
    tunic, tunic_ = p.cloth("traveller-tunic", "#c98f52", "#83523f")
    shirt, shirt_ = p.cloth("traveller-shirt", "#f3e8d2", "#b6a2aa")
    hem = add("traveller-hem", "#8a4a34", "#54303a", figure=1.0)
    trousers, trousers_ = p.cloth("traveller-trousers", "#6a5566", "#3c3148")
    boots, cuff = add("traveller-boots", "#7a4b35", "#452b2d", figure=1.0), add("traveller-cuffs", "#96633f", "#593835", figure=1.0)
    dark = add("traveller-hair", "#4b3546", "#291f33", figure=1.0)
    felt, band = add("traveller-hat", "#8f6242", "#553637", figure=1.0), add("traveller-band", "#d8a748", "#8f6038", figure=1.0)
    p.arms(right="point")
    p.trunk(shirt, 1.18, 1.345, 0.009, 20)
    sleeve = p.along_arm(shirt, 0.0, 0.88, 0.013, lambda t: 0.012 * math.sin(math.pi * min(1, t * 1.05)) ** 0.8, closed=True, crumple=0.006)
    p.creases(sleeve, sleeve.round, SLEEVE, shirt_, both=True)
    p.along_arm(boots, 0.80, 0.955, 0.011, lambda t: 0.003 * math.sin(math.pi * t))                       # leather bracers
    chest = p.trunk(tunic, 0.955, 1.255, 0.014, 28, "tunic")
    p.creases(chest, 72, body_folds(0.15, 1.0, 0.010), tunic_)
    p.trousers(trousers, 0.30, 0.012, lambda t: 0.004 * math.sin(9 * t))
    p.boots(boots, cuff, 0.46)
    skirt = p.hang(tunic, 1.005, 0.62, lambda t: 0.006 + 0.052 * t ** 0.8, folds=9, depth=0.014, rows=20, edge=hem, count=108)
    p.creases(skirt, 108, skirt_folds(9, 0.014), tunic_)
    p.trunk(hem, 0.985, 1.022, 0.024, 5, "belt")
    p.add(people.woman_head.cap_mesh(), dark, "head")
    locks, ribbon = hair.tied(1)
    p.add(locks, dark, hair.falls(1.37, 1.27))
    p.add(ribbon, band, "head")
    mantle(p, cloak, cloak_, band, 0.022)
    hat = people.felt_hat()
    crown = people.woman_head.CH + people.woman_head.HH * people.woman_head.K
    tip = Matrix.Rotation(math.radians(-8), 3, "X") @ Matrix.Rotation(math.radians(5), 3, "Y")
    hat.v = [tuple(tip @ (Vector(v) * 1.05) + Vector((0, 0.012, crown - 0.050))) for v in hat.v]
    p.add(hat, [felt, band], "head")
    feather = kit2.MB("feather")
    root = Vector((0.095, 0.02, crown - 0.030))
    path, share = spline_path([root, root + Vector((0.035, 0.05, 0.070)), root + Vector((0.030, 0.120, 0.110)), root + Vector((0.005, 0.190, 0.105))], 18)
    sweep(feather, path, X, lambda i: oval(0.002, 0.004 + 0.018 * math.sin(math.pi * share[i] ** 0.8) ** 0.8, 10))
    p.add(feather, add("feather", "#e25a45", "#8c3142", figure=1.0), "head")
    # The pack's straps over the shoulders, before the cloak.
    for side in (1, -1):
        strap = kit2.MB("strap")
        line = [Vector((side * 0.095, 0.100, 1.300)), Vector((side * 0.100, 0.020, 1.385)), Vector((side * 0.098, -0.085, 1.330)), Vector((side * 0.105, -0.128, 1.235)),
            Vector((side * 0.125, -0.080, 1.120)), Vector((side * 0.120, 0.060, 1.060))]
        path, _ = spline_path(line, 30)
        sweep(strap, path, [(q - Vector((q.x * 0.5, 0.0, 1.22))).normalized() for q in path], lambda i: oval(0.005, 0.017, 10))
        p.add(strap, cuff, "chest")
    at = Vector((1.02, 6.74, 0))
    room_matrix = Matrix.Translation(at) @ Matrix.Rotation(math.radians(-62), 4, "Z")
    to = room_matrix.inverted()
    flat = to.to_3x3()
    pose = Pose(hips=(0.0, 0.0, -0.012), hip=(0, 6, 1), trunk=(3, -5, 0), chest=(1, -4, 1), head=(-5, 3, 2),
                **{"collar.R": (10, 16), "collar.L": (0, 6),
                   "hand.R": (to @ Vector((0.560, 6.90, 1.560)), flat @ Vector((0.1, 0.2, -1.0)), flat @ Vector((-0.86, 0.22, 0.46)), flat @ Vector((-0.40, 0.15, -0.90))),
                   "hand.L": (to @ Vector((0.885, 6.55, 1.215)), flat @ Vector((0.55, -0.45, -0.8)), flat @ Vector((-0.25, 0.25, 0.94)), flat @ Vector((0.45, 0.80, -0.10))),
                   "foot.L": ((0.12, -0.12, 0.100), (0.25, -1, 0), 12), "foot.R": ((-0.10, 0.10, 0.100), (-0.3, -1, 0), -20)})
    bones = p.put(room, pose, room_matrix, "traveller")
    # The pack itself: the store's Camping Supplies.
    turn, start, now = bones["chest"]
    thing = goods.good("supplies", "camping-supplies")
    middle = (thing.high + thing.low) / 2
    k = 0.52 / (thing.high.x - thing.low.x)
    spot = turn @ (people.lifted(Vector((0.0, 0.235, 1.215))) - start) + now
    lay = room_matrix @ Matrix.Translation(spot * p.size) @ turn.to_4x4() @ Matrix.Rotation(math.pi, 4, "Z") @ Matrix.Scale(k, 4) @ Matrix.Translation(-middle)
    room.put(thing.shape(lay))


def girl(room):
    """Nine years old, sent with the basket; a red kerchief over her plaits. She has forgotten what she came for: her hand is out to the cat."""
    p = Person("woman", "slender", ("#fde0ca", "#df9f8e", "#edb8a8"), "girl", 0.735, 1.32, 1.12)
    p.child()
    blouse, blouse_ = p.cloth("girl-blouse", "#fbf3e2", "#bdaab8")
    dress, dress_ = p.cloth("girl-dress", "#5f9a5c", "#37614f")
    hem = add("girl-hem", "#f0d48e", "#a47f58", figure=1.0)
    apron, apron_ = p.cloth("girl-apron", "#f6ead2", "#b7a3a8")
    red, red_ = p.cloth("girl-kerchief", "#d0453c", "#86283a")
    brown = add("girl-hair", "#c4753a", "#7a3f30", figure=1.0)
    shoe = add("girl-shoe", "#6b4636", "#3c2729", figure=1.0)
    p.arms(left="open")
    p.trunk(blouse, 1.10, 1.340, 0.010, 30)
    sleeve = p.along_arm(blouse, 0.0, 0.86, 0.018, lambda t: 0.022 * math.sin(math.pi * min(1, t * 1.05)) ** 0.8, closed=True, crumple=0.007)
    p.creases(sleeve, sleeve.round, SLEEVE, blouse_, both=True)
    p.along_arm(hem, 0.84, 0.90, 0.013)
    chest = p.trunk(dress, 0.965, 1.245, 0.016, 26, "bodice")
    p.creases(chest, 72, body_folds(0.12, 1.0, 0.011), dress_)
    p.boots(shoe, shoe, 0.16)
    skirt = p.hang(dress, 1.000, 0.30, lambda t: 0.006 + 0.150 * t ** 0.75, folds=10, depth=0.024, rows=26, edge=hem, count=110)
    p.creases(skirt, 110, skirt_folds(10, 0.022), dress_)
    p.hang(apron, 1.004, 0.44, lambda t: 0.020 + 0.150 * (0.8 * t) ** 0.75, reach=52, folds=10, depth=0.019, rows=20)
    p.trunk(apron, 0.985, 1.012, 0.024, 4, "apron-band")
    p.add(people.woman_head.cap_mesh(), brown, "head")
    fitbody.drape_on_shoulders()
    locks, braid, bows = hair.plaits()
    rule = hair.falls(1.385, 1.24)
    p.add(locks, brown, "head")
    p.add(braid, brown, rule)
    p.add(bows, red, rule)
    # The kerchief: a cloth over the hair, its edge from brow to nape, knotted behind.
    cloth = kit2.MB("kerchief")
    H = people.woman_head.H
    rows, count = 14, 72
    lines = []
    for i in range(rows):
        t = i / (rows - 1)
        row = []
        for k in range(count):
            turn = 360 * k / count
            away = abs((turn + 180) % 360 - 180)
            edge = 0.176 - 0.062 * smoothstep(20, 90, away) - 0.052 * smoothstep(95, 175, away)
            h = edge + (0.2275 - edge) * math.sin(t * math.pi / 2)
            row.append(H(turn, h, 0.0275 + 0.0035 * math.sin(math.radians(turn) * 7) * (1 - t) ** 2 + 0.004 * t)[0])
        lines.append(cloth.add(row))
    for a, b in zip(lines, lines[1:]):
        cloth.bridge(a, b)
    cloth.fan(lines[-1], H(0, 0.228, 0.028)[0] * 0.5 + H(180, 0.228, 0.028)[0] * 0.5)
    p.add(cloth, red, "head")
    p.creases(cloth, count, [([(0.02, v), (0.35, v + dv), (0.70, v + 2 * dv)], 0.012, 0.15) for v, dv in ((0.32, 0.02), (0.40, 0.012), (0.60, -0.012), (0.68, -0.02), (0.24, 0.03), (0.76,
        -0.03))], red_)
    knot = kit2.MB("knot")
    root = H(180, 0.070, 0.026)[0]
    ellipsoid(knot, root, X * 0.018, Y * 0.013, Z * 0.013, 0, 14, 8)
    for s_ in (1, -1):
        path, share = spline_path([root, root + Vector((s_ * 0.026, 0.020, -0.012)), root + Vector((s_ * 0.050, 0.030, -0.052))], 10)
        sweep(knot, path, Y, lambda i: oval(0.004, 0.006 + 0.014 * share[i], 10))
    p.add(knot, red, "head")
    at = Vector((-1.69, 6.86, 0))
    room_matrix = Matrix.Translation(at) @ Matrix.Rotation(math.radians(56), 4, "Z")
    to = room_matrix.inverted()
    flat = to.to_3x3()
    pose = Pose(hips=(0.0, 0.0, 0.028), hip=(4, 0, 0), trunk=(7, 2, 0), chest=(2, 0, 0), head=(-10, 2, -4),
                **{"collar.L": (14, 10), "collar.R": (0, 0),
                   "hand.L": (to @ Vector((-1.330, 7.00, 1.175)), flat @ Vector((-0.1, -0.35, -1.0)), flat @ Vector((0.90, 0.30, 0.22)), flat @ Vector((0.22, 0.10, -0.95))),
                   "hand.R": (to @ Vector((-1.75, 6.66, 0.800)), flat @ Vector((-0.75, -0.35, -0.4)), flat @ Vector((0.72, -0.35, 0.05)), flat @ Vector((0.0, 0.35, 0.93))),
                   "foot.L": ((0.075, -0.05, 0.100), (0.15, -1, 0), 6), "foot.R": ((-0.075, 0.03, 0.098), (-0.15, -1, 0), -8), "heel.L": 14, "heel.R": 14})
    p.put(room, pose, room_matrix, "girl")
    room.put(things.basket(0.105, 0.095), Matrix.Translation(Vector((-1.685, 6.60, 0.560))) @ Matrix.Rotation(math.radians(30), 4, "Z"))


def build(room):
    keeper(room)
    traveller(room)
    girl(room)
    room.put(animals.cat(), place(-1.055, 7.10, store.HIGH, turn=8, size=1.10))
