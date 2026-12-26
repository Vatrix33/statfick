# Who is in the town's Apothecary (GM6 step C2): she herself, short-haired, in green with an apron, as in the old picture, but at the cauldron,
# stirring with one hand and letting mint fall into the brew with the other; and the one she brews for, a young adventurer on a high stool, his
# arm in a sling and a bandage round his head, who holds the heart-shaped flask up to the light. There was no animal here, and there is none.
import math

from mathutils import Matrix, Vector

import apothecary
import body
import goods
import hair
import kit
import people
import wares
from kit import Shape, X, Y, Z, ellipsoid, kit2, oval, place, smoothstep, spline_path, sweep, tube
from people import SLEEVE, Person, Pose, bib, body_folds, neckerchief, skirt_folds
from tones import M, add


def apothecary_dressed(face="apothecary", left="grip", right="grip", folds=True):
    """She, at every hour the same: short-haired, in green with an apron, a sprig behind her ear. `face`: another of hers (faces.py); without
    `folds` the bodice is smooth and the bib stands off it a little more: seen from the front, the one came through the other."""
    p = Person("woman", "average", ("#fbdcc6", "#db9f8e", "#eab3a4"), face, 0.99)
    blouse, blouse_ = p.cloth("apo-blouse", "#f8f0de", "#b6a6b4")
    dress, dress_ = p.cloth("apo-dress", "#3f8462", "#27504f")
    apron, apron_ = p.cloth("apo-apron", "#efe0ba", "#a9948f")
    hem = add("apo-hem", "#d9b45a", "#8f6a3c", figure=1.0)
    strap = add("apo-strap", "#c9b283", "#8a7268", figure=1.0)
    red, red_ = p.cloth("apo-kerchief", "#d86a3a", "#8c3a38")
    brown = add("apo-hair", "#a8503c", "#5e2c36", figure=1.0)
    shoe = add("apo-shoe", "#6b4636", "#3c2729", figure=1.0)
    p.arms(left, right)
    p.trunk(blouse, 1.10, 1.342, 0.010, 30)
    sleeve = p.along_arm(blouse, 0.0, 0.56, 0.016, lambda t: 0.022 * math.sin(math.pi * min(1, t * 1.05)) ** 0.8, closed=True, crumple=0.007)
    p.creases(sleeve, sleeve.round, SLEEVE[:2] + SLEEVE[3:], blouse_, both=True)
    p.along_arm(blouse, 0.525, 0.595, 0.024, lambda t: 0.006 * math.sin(math.pi * t))                       # rolled up over the elbow
    chest = p.trunk(dress, 0.965, 1.235, 0.015, 26, "bodice")
    if folds:
        p.creases(chest, 72, body_folds(0.12, 1.0, 0.010), dress_)
    p.boots(shoe, shoe, 0.16)
    skirt = p.hang(dress, 1.000, 0.13, lambda t: 0.005 + 0.120 * t ** 0.8, folds=11, depth=0.021, rows=30, edge=hem, count=110)
    p.creases(skirt, 110, skirt_folds(11, 0.018), dress_)
    p.hang(apron, 1.006, 0.32, lambda t: 0.020 + 0.120 * (0.78 * t) ** 0.8, reach=60, folds=11, depth=0.0160, rows=24, edge=strap)
    bib(p, apron, strap, 1.022, 1.215, 0.021 if folds else 0.025, (56, 46))
    p.trunk(strap, 0.988, 1.016, 0.026, 4, "apron-band")
    neckerchief(p, red, red_)
    p.add(people.woman_head.cap_mesh(), brown, "head")
    p.add(hair.bob(0.034, 1), brown, "head")
    # A sprig behind her ear, where others wear a pencil.
    sprig = Shape("sprig", 1)
    root = people.woman_head.H(66, 0.135, 0.030)[0]
    for k in range(5):
        wares.leaf(sprig, root + Vector((0.004 * k, -0.012 + 0.006 * k, 0.006 * k)), Vector((0.55 + 0.1 * k, -0.6 + 0.35 * k, 0.55 + 0.1 * (k % 2))),
            0.052 - 0.004 * k, 0, 0.6)
    made = kit2.MB("sprig")
    made.v, made.f, made.m = list(sprig.v), list(sprig.f), [0] * len(sprig.f)
    p.add(made, add("sprig", "#8fbf52", "#4d7f4c", figure=1.0), "head")
    return p


def apothecary_(room):
    """At the cauldron by day, both fists on the ladle."""
    p = apothecary_dressed()
    at = Vector((0.345, 6.16, 0))
    room_matrix = Matrix.Translation(at) @ Matrix.Rotation(math.radians(-58), 4, "Z")
    to = room_matrix.inverted()
    flat = to.to_3x3()
    pot, brew = apothecary.POT, apothecary.BREW
    foot = brew + Vector((0.10, 0.02, -0.05))
    way = Vector((0.53, 0.15, 0.83)).normalized()                         # the ladle's stick, both her fists on it
    low, high = foot + way * 0.350, foot + way * 0.525
    along, palm = flat @ Vector((-0.80, 0.0, 0.51)), flat @ Vector((0.08, -0.93, 0.12))
    wrist = lambda grip: to @ (grip + Vector((0.062, 0.0, -0.040)))                                    # noqa: E731
    pose = Pose(hips=(0.0, 0.0, -0.010), hip=(3, 0, 0), trunk=(12, -12, 0), chest=(4, -7, 0), head=(3, 28, 3),
                **{"collar.R": (6, 14), "collar.L": (4, 20),
                   "hand.R": (wrist(high), flat @ Vector((0.35, 0.60, -0.70)), along, palm),
                   "hand.L": (wrist(low), flat @ Vector((0.45, -0.45, -0.80)), along, -palm),
                   "foot.L": ((0.10, -0.08, 0.098), (0.2, -1, 0), 14), "foot.R": ((-0.10, 0.06, 0.098), (-0.3, -1, 0), -14)})
    p.grasp(pose, L=to @ low, R=to @ high)
    bones = p.put(room, pose, room_matrix, "apothecary")
    want = low, high
    low, high = ((room_matrix @ p.held(bones, side)).translation for side in ("L", "R"))
    print(f"checked her hands miss the stick by {(low - want[0]).length * 1000:.0f} and {(high - want[1]).length * 1000:.0f} mm")
    s = Shape("stirrer", 1)                                               # the things' ladle, longer: a stick with a gold ring
    wood = add("ladle-wood", "#c98d57", "#8a5648")
    top = high + (high - low).normalized() * 0.19
    tube(s, [foot, low, high, top], lambda t: 0.0135 - 0.0025 * math.sin(math.pi * t), 12, wood, 30, tint=0.0)
    ellipsoid(s, top, X * 0.020, Y * 0.020, Z * 0.020, wood, 14, 8)
    tube(s, [high.lerp(top, 0.68), high.lerp(top, 0.82)], 0.0165, 12, M.brass, 2, tint=0.0)
    room.put(s)


def bandage(p, mat, tones, study):
    """A linen band wound round the brow over the hair, three turns not quite on one another, its end knotted over the ear."""
    H = study.H
    made = kit2.MB("bandage")
    count = 72
    for turn_, (low, high, lean, off) in enumerate(((0.132, 0.160, 0.008, 0.0325), (0.144, 0.174, -0.007, 0.0350), (0.136, 0.164, 0.003, 0.0375))):
        rows = []
        for i in range(5):
            t = i / 4
            row = []
            for k in range(count):
                a = 360 * k / count
                h = low + (high - low) * t + lean * math.cos(math.radians(a - 60)) - 0.030 * smoothstep(60, 170, abs((a + 180) % 360 - 180))
                row.append(H(a, h, off + 0.0035 * math.sin(math.pi * t) - (0.004 if i in (0, 4) else 0))[0])
            rows.append(made.add(row))
        for a, b in zip(rows, rows[1:]):
            made.bridge(a, b)
    p.add(made, mat, "head")
    knot = kit2.MB("bandage-knot")
    root = H(-96, 0.150, 0.030)[0]
    ellipsoid(knot, root, X * 0.012, Y * 0.016, Z * 0.013, 0, 12, 8)
    for lean in (-0.5, 0.35):
        path, share = spline_path([root, root + Vector((-0.012, 0.010 + 0.03 * lean, -0.030)), root + Vector((-0.010, 0.016 + 0.06 * lean, -0.072))],
            10)
        sweep(knot, path, Y, lambda i: oval(0.003, 0.007 + 0.006 * share[i], 8))
    p.add(knot, mat, "head")


def patient_dressed(face="patient", left="open", right="grip"):
    """The patient, at every hour the same: young and fair, a bandage round his head, an arm in a sling. `face`: another of his (faces.py)."""
    p = Person("man", "slender", ("#f4cfae", "#cf907a", "#e0a88e"), face, 1.0)
    shirt, shirt_ = p.cloth("patient-shirt", "#f0e4cc", "#ad9aa4")
    tunic, tunic_ = p.cloth("patient-tunic", "#4a74b4", "#2c4478")
    hem = add("patient-hem", "#d9b45a", "#8f6a3c", figure=1.0)
    leather, dark = add("patient-leather", "#8a5a3c", "#52332f", figure=1.0), add("patient-belt", "#5f3d30", "#372325", figure=1.0)
    trousers, trousers_ = p.cloth("patient-trousers", "#8c7a5c", "#544648")
    linen, linen_ = p.cloth("linen-band", "#fbf4e6", "#b9aabb")
    fair = add("patient-hair", "#dcae58", "#94683c", figure=1.0)
    p.arms(left, right)
    p.trunk(shirt, 1.20, 1.356, 0.012, 20)
    sleeve = p.along_arm(shirt, 0.0, 0.88, 0.014, lambda t: 0.013 * math.sin(math.pi * min(1, t * 1.08)) ** 0.8, closed=True, crumple=0.0065)
    p.creases(sleeve, sleeve.round, SLEEVE, shirt_, both=True)
    p.along_arm(leather, 0.80, 0.955, 0.012, lambda t: 0.002 * math.sin(math.pi * t))
    chest = p.trunk(tunic, 0.955, 1.325, 0.017, 34, "tunic")
    p.creases(chest, 72, body_folds(0.14, 1.0, 0.011), tunic_)
    p.trunk(hem, 1.318, 1.332, 0.020, 3, "tunic-edge")
    p.trousers(trousers, 0.30, 0.014, lambda t: 0.004 * math.sin(8 * t))
    p.boots(leather, dark, 0.40)
    skirt = p.hang(tunic, 1.010, 0.76, lambda t: 0.010 + 0.040 * t, folds=7, depth=0.010, rows=14, edge=hem, count=98)
    p.creases(skirt, 98, skirt_folds(7, 0.012), tunic_)
    p.trunk(dark, 0.985, 1.022, 0.026, 5, "belt")
    study = people.study("man_head")
    p.add(study.cap_mesh(), fair, "head")
    p.add(study.hair_mesh(), fair, "head")
    bandage(p, linen, linen_, study)
    sling = add("sling", "#c9583c", "#7c2f38", figure=1.0)
    p.along_arm(sling, 0.44, 0.94, 0.022, lambda t: 0.016 * math.sin(math.pi * min(1, t * 1.1)) ** 0.6, both=False, crumple=0.004)
    return p, sling


def patient(room):
    """With a scratch and a brave smile he holds the flask he has just been given up to the light."""
    p, sling = patient_dressed()
    seat = 0.65
    at = Vector((1.52, 5.70, 0))
    room_matrix = Matrix.Translation(at) @ Matrix.Rotation(math.radians(-24), 4, "Z")
    to = room_matrix.inverted()
    flat = to.to_3x3()
    down = p.joints["pelvis"].z - seat - 0.085
    flask = Vector((1.185, 5.38, 1.365))
    pose = Pose(hips=(0.0, 0.02, -down), hip=(-4, 0, 0), trunk=(7, -3, 0), chest=(2, -4, 1), head=(-3, -14, -5),
                **{"collar.R": (8, 10), "collar.L": (2, 8),
                   "hand.R": (to @ (flask + Vector((0.075, 0.045, -0.055))), flat @ Vector((-0.35, 0.1, -1.0)), flat @ Vector((-0.55, -0.35, 0.75)),
                       flat @ Vector((-0.70, 0.10, -0.55))),
                   "hand.L": ((0.005, -0.200, 1.105 - down), (0.9, 0.2, -0.6), (-1.0, -0.12, 0.10), (0.05, 1.0, 0.0)),
                   "foot.L": ((0.150, -0.340, 0.098), (0.25, -1, 0.1), 16), "foot.R": ((-0.115, -0.170, 0.265), (-0.45, -1, 0.1), -14), "heel.R": 8})
    bones = p.put(room, pose, room_matrix, "patient")
    sling_band(room, p, bones, room_matrix, sling)
    goods.put(room, goods.good("flasks", "potion-of-health", 1.2), flask.x, flask.y, flask.z - 0.080, 0.178, 6)
    high_stool(room, room_matrix, seat)


def sling_band(room, p, bones, room_matrix, sling):
    """The sling's two ends, from the arm that lies in it round the neck."""
    def on(bone, q):
        turn, start, now = bones[bone]
        return turn @ (people.lifted(Vector(q)) - start) + now
    # The sling's two ends: from the forearm up over the breast, round the neck, down to the elbow.
    fore, wrist = on("forearm.L", body.ARM[3]), on("forearm.L", body.ARM[5])
    away = on("chest", (0.0, -0.30, 1.20)) - on("chest", (0.0, 0.0, 1.20))
    away.normalize()
    line = [fore.lerp(wrist, 0.80) + away * 0.030 - Z * 0.030, fore.lerp(wrist, 0.74) + away * 0.034 + Z * 0.045,
        on("chest", (-0.055, -0.128, 1.190)), on("chest", (-0.078, -0.082, 1.300)),
            on("chest", (-0.060, 0.000, 1.366)), on("chest", (0.0, 0.056, 1.366)), on("chest", (0.062, 0.000, 1.366)), on("chest",
                (0.104, -0.078, 1.300)),
            on("chest", (0.142, -0.110, 1.190)), fore.lerp(wrist, 0.10) + away * 0.036 + Z * 0.030, fore.lerp(wrist, 0.14) + away * 0.036 - Z * 0.040]
    s = Shape("sling-band", 1)
    path, share = spline_path(line, 80)
    middle = on("chest", (0.0, 0.0, 1.22))
    s.part(0.0, smooth=True)
    sweep(s, path, [(q - middle - Z * (q - middle).z * 0.4).normalized() for q in path], lambda i: oval(0.006,
        0.020 + 0.022 * abs(2 * share[i] - 1) ** 2.5, 12), mat=sling)
    for i in range(len(s.v)):
        s.v[i] = tuple(Vector(s.v[i]) * p.size)
    room.put(s, room_matrix)


def high_stool(room, matrix, high):
    s = Shape("high-stool", 1)
    kit.lathe(s, [(0.0, high - 0.045), (0.150, high - 0.045), (0.168, high - 0.030), (0.168, high - 0.010), (0.155, high), (0.0, high)], None, 30,
        M.wood, tint=0.0)
    for k in range(4):
        a = math.radians(45 + 90 * k)
        kit.timber(s, (0.195 * math.cos(a), 0.195 * math.sin(a), 0), (0.115 * math.cos(a), 0.115 * math.sin(a), high - 0.03), 0.038, 0.038, up=Y,
            mat=M.wood, bevel=0.010)
    for z, r in ((0.22, 0.166), (0.36, 0.148)):
        for k in range(4):
            a, b = (math.radians(45 + 90 * q) for q in (k, k + 1))
            tube(s, [(r * math.cos(a), r * math.sin(a), z), (r * math.cos(b), r * math.sin(b), z)], 0.011, 8, M.wood, 3)
    room.put(s, matrix)


def build(room, hour):
    if hour != "day":                                             # the hours with a scene of their own (GM6-164)
        import apothecary_scenes
        getattr(apothecary_scenes, hour)(room)
        return
    apothecary_(room)
    patient(room)
