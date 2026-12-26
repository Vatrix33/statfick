# Who is in the town's Blacksmith (GM6 step C1), as in the old room: the smith at his anvil, his apprentice at the forge (here he works
# the bellows, so that he has something to do), a farmer with a basket (here a farmer's wife in her straw hat, the first woman at a
# smith's), and the sleeping dog.
import math

from mathutils import Matrix, Vector

import animals
import body
import fitbody
import kit
import people
import smithy
import things
from kit import Curve1, Shape, X, Y, Z, ellipsoid, kit2, oval, place, smoothstep, spline_path, sweep, tube
from people import SLEEVE, Person, Pose, body_folds, skirt_folds
from tones import M, add


def smith_dressed(face="smith"):
    """The smith, at every hour the same: bald and bearded, sleeves rolled, a leather apron to his shins. `face`: another of his (faces.py)."""
    skin = ("#eebd98", "#b9745f", "#d79a86")
    p = Person("man", "strong", skin, face, 1.035)
    shirt, shirt_ = p.cloth("smith-shirt", "#e9dcc2", "#a58f92")
    apron = add("smith-apron", "#8d5638", "#52302d", figure=1.0, kind="stone", mark="#7d4a30", mark_shade="#472826", strength=0.6)
    edge = add("smith-apron-edge", "#6d3f2c", "#3f2425", figure=1.0)
    trousers = add("smith-trousers", "#5d5a6e", "#35334a", figure=1.0)
    boot = add("smith-boots", "#5e3f31", "#352326", figure=1.0)
    hair = add("smith-beard", "#6b4433", "#3b2529", figure=1.0)
    p.arms()
    p.creases(p.trunk(shirt, 0.96, 1.352, 0.012, 34), 72, body_folds(0.16, 1.0, 0.011), shirt_)
    p.trunk(shirt, 1.340, 1.362, 0.018, 4)
    sleeve = p.along_arm(shirt, 0.0, 0.50, 0.016, lambda t: 0.013 * math.sin(math.pi * t), closed=True, crumple=0.007)
    p.creases(sleeve, sleeve.round, SLEEVE[:2] + SLEEVE[3:], shirt_, both=True)
    p.along_arm(shirt, 0.46, 0.555, 0.024, lambda t: 0.005 * math.sin(math.pi * t))                       # rolled up over the elbow
    p.along_arm(edge, 0.86, 0.955, 0.006, lambda t: 0.002 * math.sin(math.pi * t))                         # wrist leathers
    p.trousers(trousers, 0.26, 0.016, lambda t: 0.006 * math.sin(7 * t))
    p.boots(boot, edge, 0.33)
    p.hang(apron, 1.015, 0.40, lambda t: 0.016 + 0.108 * t ** 0.7, reach=86, folds=5, depth=0.012, edge=edge)
    # Its bib, on two straps that cross behind.
    bib = kit2.MB("bib")
    rows, n = 14, 16
    lines = []
    for i in range(rows + 1):
        z = 1.030 + (1.262 - 1.030) * i / rows
        half = math.radians(66 - 26 * i / rows)
        ring = body.torso_ring(z, 0.020, 180)
        lines.append(bib.add([ring[round(math.degrees(-half + 2 * half * k / n) / 2) % 180] for k in range(n + 1)]))
    for r0, r1 in zip(lines, lines[1:]):
        bib.bridge(r0, r1, 0, closed=False)
    for index in range(len(bib.f)):
        if index // n >= rows - 1:
            bib.m[index] = 1
    p.add(bib, [apron, edge], people.skeleton.trunk_weights)
    for side in (1, -1):
        strap = kit2.MB("strap")
        ring = [Vector(v) for v in (body.torso_ring(1.255, 0.021, 180)[(side * 19) % 180], body.torso_ring(1.300, 0.020, 180)[(side * 24) % 180])]
        over = Vector((side * 0.088, 0.010, 1.352))
        behind = body.torso_ring(1.300, 0.020, 180)[(90 - side * 22) % 180]
        path, _ = spline_path([ring[0], ring[1], over, Vector(behind), Vector(body.torso_ring(1.20, 0.020, 180)[90])], 22)
        out = [(q - Vector((q.x * 0.4, 0.01, 1.22))).normalized() for q in path]
        sweep(strap, path, out, lambda i: oval(0.004, 0.017, 10))
        p.add(strap, edge, people.skeleton.trunk_weights)
    p.trunk(edge, 0.992, 1.030, 0.031, 5, "belt")
    # The beard: locks from the jaw, a moustache over them.
    study = people.study("man_head")
    beard = kit2.MB("beard")
    H, lock = study.H, people.woman_head.lock
    down = Vector((0, -0.55, -1)).normalized()
    for row, (h0, long_, count, reach, off) in enumerate(((0.052, 0.052, 13, 86, 0.004), (0.034, 0.066, 11, 72, 0.010),
            (0.022, 0.082, 8, 50, 0.014))):
        for i in range(count):
            a = -reach + 2 * reach * i / (count - 1)
            h = h0 + (0.030 if row == 0 else 0.0) * abs(a / reach) ** 2.2
            root, n0 = H(a, h, off)
            mid, n1 = H(a * 0.96, max(h - 0.028, 0.004), off + 0.012)
            tip = Vector((mid.x * 0.62, mid.y * 0.90 - 0.004, study.CH - 0.012 - long_ * (0.75 + 0.35 * math.cos(math.radians(a))) + 0.010 * (i % 2)))
            lock(beard, [(root, n0), (mid, n1), (mid.lerp(tip, 0.6) + n1 * 0.008, n1), (tip, n1)], 0.034, 0.012, rings=16, taper=0.5, root=0.25)
    for side in (1, -1):
        a, b, c, d = (H(side * t, h, o) for t, h, o in ((2, 0.0415, 0.004), (18, 0.0390, 0.012), (34, 0.0290, 0.014), (44, 0.0120, 0.018)))
        lock(beard, [a, b, c, d], 0.021, 0.011, rings=16, taper=0.45, root=0.2)
        a, b, c = (H(side * t, h, o) for t, h, o in ((84, 0.112, 0.003), (84, 0.085, 0.006), (78, 0.050, 0.008)))
        lock(beard, [a, b, c], 0.026, 0.007, rings=14, taper=0.4, root=0.3)
    p.add(beard, hair, "head")
    return p


def smith(room):
    """At the anvil, the hammer over his shoulder for the next blow."""
    p = smith_dressed()
    # He stands behind the anvil's heel, turned to it and half to us; his left holds the work in the tongs, his right the hammer.
    at = Vector((0.66, 8.62, 0))
    yaw = -54.0
    turn = Matrix.Rotation(math.radians(yaw), 4, "Z")
    room_matrix = Matrix.Translation(at) @ turn
    to = room_matrix.inverted()
    left, right = to @ Vector((0.24, 8.42, 1.02)), to @ Vector((0.73, 8.80, 1.885))
    flat = to.to_3x3()
    pose = Pose(hips=(0.0, 0.01, -0.045), hip=(4, -4, 0), trunk=(11, -10, -2), chest=(4, -8, -3), head=(7, 25, 3),
                **{"collar.R": (16, -6), "collar.L": (0, 14),
                   "hand.L": (left, flat @ Vector((0.5, -0.5, -0.8)), flat @ Vector((-0.92, 0.0, -0.32)), flat @ Vector((0.05, 0.92, -0.35))),
                   "hand.R": (right, flat @ Vector((0.85, 0.25, -0.35)), flat @ Vector((-0.62, -0.10, 0.78)), flat @ Vector((0.13, -0.99, -0.02))),
                   "foot.L": ((0.17, -0.17, 0.108), (0.35, -1, 0), 16), "foot.R": ((-0.15, 0.17, 0.108), (-0.45, -1, 0), -34)})
    bones = p.put(room, pose, room_matrix, "smith")
    # The hammer: its handle lies aslant in the fist and runs up and a little back.
    held = room_matrix @ p.held(bones, "R")
    room.put(things.hammer(0.43, (0.165, 0.060, 0.064)), held @ place(roll=-30) @ place(z=-0.09))
    grip = (room_matrix @ p.held(bones, "L")).translation
    work = smithy.HAMMER_AT + Vector((0.0, 0.0, 0.004))
    tongs = Shape("held-tongs", 1)
    way = (work + Vector((0.09, 0, 0.012)) - grip)
    side_ = Vector((0, 0, 1)).cross(way.normalized()).normalized()
    for s in (1, -1):
        tube(tongs, [grip - way * 0.30 + Z * (0.018 * s), grip + Z * (0.012 * s), grip + way * 0.62 + Z * (0.006 * s),
            grip + way * 0.72 - Z * (0.006 * s), grip + way * 1.0 - Z * (0.009 * s)], 0.0085, 8, M["iron"], 18)
    room.put(tongs)
    blade = Shape("work", 1)
    kit.timber(blade, work + Vector((-0.17, 0.0, 0.0)), work + Vector((0.10, 0.0, 0.004)), 0.036, 0.013, mat=M["hot"], bevel=0.004, wobble=0, rings=2)
    room.put(blade, shadow=False)


def apprentice_dressed(face="apprentice", left="grip", right="grip"):
    """The apprentice, a boy of fourteen: shirt and vest, a red-brown mop. `face`: another of his faces (faces.py)."""
    skin = ("#fbdcc2", "#dc9a86", "#eab4a4")
    p = Person("man", "slender", skin, face, 0.86)
    shirt, shirt_ = p.cloth("boy-shirt", "#f3e9d3", "#b3a0a6")
    vest, vest_tones = p.cloth("boy-vest", "#4f7a5c", "#2d4a48")
    trousers = add("boy-trousers", "#8c6a4c", "#523a39", figure=1.0)
    boot = add("boy-boots", "#6b4636", "#3c2729", figure=1.0)
    hair = add("boy-hair", "#c0703a", "#77392c", figure=1.0)
    belt = add("boy-belt", "#5a3a2c", "#35221f", figure=1.0)
    p.arms(left, right)
    p.trunk(shirt, 0.96, 1.352, 0.010, 34)
    sleeve = p.along_arm(shirt, 0.0, 0.62, 0.015, lambda t: 0.015 * math.sin(math.pi * t) ** 0.7, closed=True, crumple=0.007)
    p.creases(sleeve, sleeve.round, SLEEVE[:2] + SLEEVE[3:], shirt_, both=True)
    p.along_arm(shirt, 0.585, 0.66, 0.017, lambda t: 0.006 * math.sin(math.pi * t))
    vest_ = body.torso_shell("vest", 0.965, 1.330, 0.018, 34, count=72)
    open_ = [i for i in range(len(vest_.f)) if (i % 72) in (0, 1, 70, 71) or ((i % 72) in (2, 69) and i // 72 > 20)]     # open in front
    vest_.m = [m for i, m in enumerate(vest_.m) if i not in set(open_)]
    vest_.f = [f for i, f in enumerate(vest_.f) if i not in set(open_)]
    p.add(vest_, vest, people.skeleton.trunk_weights)
    p.creases(vest_, 72, body_folds(0.10, 1.0, 0.010), vest_tones)
    p.trousers(trousers, 0.20, 0.018, lambda t: 0.006 * math.sin(9 * t))
    p.boots(boot, belt, 0.24)
    p.trunk(belt, 0.985, 1.015, 0.022, 4, "belt")
    study = people.study("man_head")
    p.add(study.cap_mesh(), hair, "head")
    p.add(study.hair_mesh(), hair, "head")
    return p


def apprentice(room, rope):
    """A boy hanging his weight on the bellows' pole, looking over his shoulder at the fire he makes."""
    p = apprentice_dressed()
    at = Vector((-3.16, 8.92, 0))
    room_matrix = Matrix.Translation(at) @ Matrix.Rotation(math.radians(38), 4, "Z")
    to = room_matrix.inverted()
    flat = to.to_3x3()
    pole = to @ rope
    pose = Pose(hips=(0.0, 0.03, -0.06), hip=(-3, 0, 0), trunk=(9, 2, 0), chest=(2, 2, 0), head=(0, 20, 3),
                **{"collar.L": (8, 8), "collar.R": (4, 10),
                   "hand.L": (to @ (rope + Vector((0.00, 0.0, -0.72))), flat @ Vector((0.6, -0.4, -0.8)), flat @ Vector((0.35, 0.05, 0.9)),
                       flat @ Vector((0.0, 0.95, -0.1))),
                   "hand.R": (to @ (rope + Vector((-0.02, 0.0, -0.98))), flat @ Vector((-0.4, -0.5, -0.9)), flat @ Vector((0.75, 0.05, 0.6)),
                       flat @ Vector((0.35, 0.80, -0.45))),
                   "foot.L": ((0.13, -0.10, 0.09), (0.3, -1, 0), 14), "foot.R": ((-0.12, 0.13, 0.09), (-0.4, -1, 0), -26)})
    bones = p.put(room, pose, room_matrix, "apprentice")
    a, b = ((room_matrix @ p.held(bones, s)).translation for s in ("L", "R"))
    line = Shape("bellows-rope", 1)
    tube(line, [rope, a, b, b + Vector((0.02, -0.01, -0.16)), b + Vector((-0.02, -0.02, -0.34))], 0.0105, 8, M.rope, 30)
    room.put(line)


def farmer(room):
    """A farmer's wife in the doorway with her basket, watching the hammer."""
    skin = ("#fbdcc4", "#df9f8c", "#ecb5a5")
    p = Person("woman", "average", skin, "farmer", 0.985)
    blouse, blouse_ = p.cloth("farmer-blouse", "#fbf1df", "#bda9b4")
    bodice, bodice_ = p.cloth("farmer-bodice", "#4a6fa5", "#2b3f72")
    skirt, skirt_ = p.cloth("farmer-skirt", "#b5523f", "#6f2c36")
    hem = add("farmer-hem", "#e2b45e", "#9c6c3c", figure=1.0)
    apron = add("farmer-apron", "#f6ead2", "#b7a3a8", figure=1.0)
    shoe = add("farmer-shoe", "#6b4636", "#3c2729", figure=1.0)
    hair = add("farmer-hair", "#b87a40", "#70432f", figure=1.0)
    hat = [add("hat-straw", "#efd083", "#ad8048", figure=1.0), add("hat-ribbon", "#4a6fa5", "#2b3f72", figure=1.0),
        add("hat-plait", "#e3bf6c", "#9c7040", figure=1.0)]
    p.arms()
    p.trunk(blouse, 1.10, 1.340, 0.008, 30)
    sleeve = p.along_arm(blouse, 0.0, 0.60, 0.015, lambda t: 0.022 * math.sin(math.pi * min(1, t * 1.05)) ** 0.8, closed=True, crumple=0.007)
    p.creases(sleeve, sleeve.round, SLEEVE[:2] + SLEEVE[3:], blouse_, both=True)
    p.along_arm(hem, 0.575, 0.62, 0.012)
    p.creases(p.trunk(bodice, 0.965, 1.215, 0.013, 26, "bodice"), 72, body_folds(0.12, 1.0, 0.010), bodice_)
    p.trunk(hem, 1.205, 1.219, 0.016, 3, "bodice-edge")
    p.boots(shoe, shoe, 0.16)
    gown = p.hang(skirt, 1.000, 0.10, lambda t: 0.004 + 0.125 * t ** 0.8, folds=11, depth=0.022, rows=30, edge=hem, count=110)
    p.creases(gown, 110, skirt_folds(11, 0.018), skirt_)
    # The apron follows the skirt's folds a finger's breadth before them: 0.778 of the way down it ends.
    p.hang(apron, 1.004, 0.30, lambda t: 0.018 + 0.125 * (0.778 * t) ** 0.8, reach=54, folds=11, depth=0.0163, rows=24)
    p.trunk(apron, 0.985, 1.012, 0.022, 4, "apron-band")
    p.add(people.woman_head.cap_mesh(), hair, "head")
    fitbody.drape_on_shoulders()
    long_, _ = people.woman_head.hair_mesh(body.cape, fitbody.clear)

    for i, v in enumerate(long_.v):                                   # before the bodice, not in it
        long_.v[i] = Vector((v[0], v[1] + math.copysign(0.020, v[1]) * smoothstep(1.335, 1.27, v[2]), v[2]))

    def falls(q):
        t = smoothstep(1.395, 1.30, q.z)
        return people.skeleton.blend([("head", 1 - t), ("chest", t)])
    p.add(long_, hair, falls)
    straw = people.straw_hat()
    crown = people.woman_head.CH + people.woman_head.HH * people.woman_head.K
    tip = Matrix.Rotation(math.radians(-9), 3, "X")
    straw.v = [tuple(tip @ (Vector(v) * 1.02) + Vector((0, 0.010, crown - 0.052))) for v in straw.v]
    p.add(straw, hat, "head")
    at = Vector((1.56, 8.52, 0))
    room_matrix = Matrix.Translation(at) @ Matrix.Rotation(math.radians(-24), 4, "Z")
    pose = Pose(hips=(0.012, 0, -0.008), hip=(0, 0, 2), trunk=(2, -4, -2), chest=(0, -3, -2), head=(3, -12, 5),
                **{"hand.L": ((0.215, -0.185, 1.020), (0.8, 0.45, -0.35), (-0.35, -0.90, 0.12), (-0.55, 0.15, 0.80)),
                   "hand.R": ((-0.065, -0.215, 1.045), (-0.8, 0.35, -0.5), (0.80, -0.55, 0.12), (0.2, 0.55, -0.75))})
    p.put(room, pose, room_matrix, "farmer")
    room.put(things.basket(0.150, 0.135), room_matrix @ place(0.235, -0.16, 0.665, turn=20))


def dog_tones():
    """The hound's coat: (brown, pale, dark)."""
    return (add("dog", "#b98350", "#704638", kind="stone", mark="#a9743f", mark_shade="#633c31", strength=0.45),
        add("dog-pale", "#f0dcb8", "#ab8b80"), add("dog-dark", "#6e452f", "#412a29"))


def dog(room):
    """The smith's old hound, asleep where the floor is warm: curled, his nose on his paws."""
    coat, pale, dark = dog_tones()
    s = Shape("dog", 1)
    # The body: a bent loaf from the haunch round to the shoulder.
    path, share = spline_path([Vector(q) for q in ((0.30, 0.05, 0.135), (0.20, 0.13, 0.155), (0.02, 0.17, 0.160), (-0.16, 0.12, 0.150),
        (-0.27, 0.00, 0.135), (-0.30, -0.10, 0.125))], 34)
    girth = Curve1([(0, 0.050), (0.10, 0.100), (0.26, 0.124), (0.50, 0.112), (0.74, 0.124), (0.88, 0.102), (1, 0.074)])
    s.part(0.0, smooth=True)
    sweep(s, path, Z, lambda i: oval(girth(share[i]) * 0.98, girth(share[i]), 26), mat=coat)
    deep, soft = add("dog-stroke", "#97683f", "#563530"), add("dog-shine", "#cf9a66", "#82543f")
    for at, high_, kind in ((0.30, 0.74, soft), (0.43, 0.56, soft), (0.55, 0.80, soft), (0.68, 0.62, soft), (0.36, 0.26, deep), (0.50, 0.12, deep),
            (0.61, 0.34, deep)):
        for k in range(3):                                                # the coat: strokes in threes, light ones above, deep ones below
            t, up = at + 0.030 * k, high_ + 0.085 * (1 - k) + s.r(0.03)
            i = round(t * 33)
            along = (path[i - 1] - path[i + 1]).normalized()
            out = along.cross(Z).normalized()
            out = out if out.y < 0 else -out
            n = (out * math.cos(up * 1.5) + Z * math.sin(up * 1.5)).normalized()
            animals.stroke(s, path[i] + n * (girth(share[i]) * 0.985 + 0.004), along * 0.9 - Z * 0.30 * math.cos(up * 1.5), n,
                0.085 * s.rng.uniform(0.75, 1.15), 0.0052, kind)
    ellipsoid(s, (0.215, -0.020, 0.100), X * 0.140, Y * 0.095, Z * 0.100, coat, 26, 14)                       # the haunch: of one piece with it
    ellipsoid(s, (-0.235, -0.030, 0.105), X * 0.095, Y * 0.105, Z * 0.092, coat, 22, 12)                      # the shoulder
    for (dx, dz), kind in (((-0.45, 0.62), soft), ((0.05, 0.74), soft), ((-0.62, 0.10), deep), ((-0.10, -0.12), deep), ((0.40, 0.30), deep)):
        for k in range(3):
            u, w = dx + 0.13 * k, dz - 0.10 * (k % 2) - 0.03 * k
            skin = Vector((0.140 * u, -0.095 * math.sqrt(max(0.05, 1 - u * u - w * w)), 0.100 * w))
            n = Vector((skin.x / 0.0196, skin.y / 0.0090, skin.z / 0.0100)).normalized()
            animals.stroke(s, Vector((0.215, -0.020, 0.100)) + skin * 1.02, (0.75, 0, -0.65), n, 0.045 * s.rng.uniform(0.8, 1.2), 0.0045, kind)
    # Two of his paws: a slim leg, a broader foot with a round end, two short lines between the toes.
    for leg, toes in ((((0.27, -0.10, 0.035), (0.14, -0.135, 0.032), (0.01, -0.152, 0.032)), ((-0.012, 0.010), (-0.012, -0.012))),
                      (((-0.22, -0.10, 0.045), (-0.14, -0.185, 0.032), (-0.03, -0.218, 0.031)), ((0.012, 0.011), (0.012, -0.011)))):
        size = Curve1([(0, 0.032), (0.55, 0.026), (0.80, 0.031), (0.92, 0.030), (0.975, 0.021), (1, 0.006)])
        tube(s, leg, lambda t, size=size: size(t), 16, pale, 30, tint=0.0)
        end, way = Vector(leg[2]), (Vector(leg[2]) - Vector(leg[1])).normalized()
        for _, aside in toes:
            root = end - way * 0.006 + Vector((-way.y, way.x, 0)) * aside + Z * 0.012
            tube(s, [root, root - way * 0.030 + Z * 0.016], 0.0024, 6, dark, 6, tint=-0.2)
    # The tail round in front of the haunch.
    tube(s, [(0.35, 0.07, 0.10), (0.42, -0.04, 0.050), (0.36, -0.17, 0.034), (0.21, -0.225, 0.030), (0.08, -0.215, 0.030)],
        lambda t: 0.032 * (1 - 0.55 * t) + 0.004, 14, coat, 26, tint=0.0)
    # The head on the paws: a skull, a muzzle, ears lying down.
    c = Vector((-0.235, -0.175, 0.128))
    s.part(0.0, smooth=True)
    ellipsoid(s, c, X * 0.088, Y * 0.082, Z * 0.074, coat, 26, 14)
    path, share = spline_path([c + Vector((0.030, -0.030, -0.008)), c + Vector((0.085, -0.068, -0.030)), c + Vector((0.145, -0.098, -0.048))], 14)
    snout = Curve1([(0, 0.058), (0.4, 0.046), (0.85, 0.036), (1, 0.024)])
    s.part(0.0, smooth=True)
    sweep(s, path, Z, lambda i: oval(snout(share[i]) * 0.86, snout(share[i]), 18), mat=pale)
    ellipsoid(s, c + Vector((0.163, -0.108, -0.040)), X * 0.016, Y * 0.015, Z * 0.013, dark, 12, 7)
    for x, y, lean in ((-0.045, -0.070, -0.5), (0.020, 0.066, 0.5)):
        s.part(0.0, smooth=True)
        path, share = spline_path([c + Vector((x * 0.6, y * 0.6, 0.062)), c + Vector((x * 1.2, y * 1.25, 0.040)),
            c + Vector((x * 1.35 + 0.015, y * 1.42, -0.022)), c + Vector((x * 1.2 + 0.03, y * 1.35, -0.066))], 14)
        ear = Curve1([(0, 0.022), (0.45, 0.044), (0.8, 0.040), (1, 0.014)])
        sweep(s, path, Vector((x, y, 0.02)), lambda i: oval(0.010, ear(share[i]), 14), mat=dark)
    # Eyes shut, a line each.
    for x, y in ((0.060, -0.066),):
        tube(s, [c + Vector((x - 0.022, y - 0.008, 0.028)), c + Vector((x - 0.002, y - 0.012, 0.016)), c + Vector((x + 0.020, y - 0.004, 0.018))],
            0.0038, 6, dark, 8, tint=-0.3)
    at = stage_spot(442, 612, 5.45)
    room.put(s, place(at.x, at.y, 0.0, turn=-14, size=1.12))


def stage_spot(x, y, depth):
    import stage
    return stage.spot(x, y, depth)


def build(room, rope, hour):
    if hour != "dusk":                                                # the hours with a scene of their own (GM6-164)
        import smithy_scenes
        getattr(smithy_scenes, hour)(room, rope)
        return
    smith(room)
    apprentice(room, rope)
    farmer(room)
    dog(room)
