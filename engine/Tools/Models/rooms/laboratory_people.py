# Who is in the castle city's Apothecary (GM6 step C2): only the one behind the counter, as in the old picture; an old master now, tall and thin
# and dark, white hair and a short white beard, in a robe of wine-red wool with silver stars. One drop falls from the glass rod into the
# flask held to the candle.
import math

from mathutils import Matrix, Vector

import body
import goods
import hair
import kit
import laboratory
import people
from acting import Actor
from emporium_people import parted, ring_of
from kit import Shape, X, Y, Z, ellipsoid, kit2, lathe, oval, place, smoothstep, sweep, tube
from people import SLEEVE, Person, Pose, body_folds, lifted
from tones import M, add

weights = people.skeleton


def round_cap(p, mat, trim):
    """A scholar's round cap of velvet, four panels and a button, a braid along its edge."""
    H = people.study("man_head").H
    cap, braid = kit2.MB("round-cap"), kit2.MB("cap-braid")
    seg, rows = 48, []
    edge = lambda a: 0.176 - 0.040 * smoothstep(50, 170, abs((a + 180) % 360 - 180))                                                     # noqa: E731
    top = H(0, 0.226, 0.0)[0] * 0.5 + H(180, 0.226, 0.0)[0] * 0.5
    for i in range(9):
        t = i / 8
        row = []
        for k in range(seg):
            a = 360 * k / seg
            low = H(a, edge(a), 0.020)[0]
            c = Vector((top.x, top.y, 0))
            out = Vector((low.x, low.y, 0)) - c
            wide = math.cos(math.pi / 2 * t) ** 0.62 * (1 + 0.05 * math.sin(math.pi * t))
            row.append(c + out * wide + Z * (low.z + (top.z + 0.052 - low.z) * math.sin(math.pi / 2 * t)))
        rows.append(cap.add(row))
    for a, b in zip(rows, rows[1:]):
        cap.bridge(a, b)
    ellipsoid(cap, top + Z * 0.056, X * 0.013, Y * 0.013, Z * 0.010, 0, 12, 7)
    p.add(cap, mat, "head")
    line = [H(5 * k, edge(5 * k) + 0.004, 0.022)[0] for k in range(73)]
    sweep(braid, line, [Z] * 73, lambda i: oval(0.0075, 0.0060, 10))
    p.add(braid, trim, "head")


def stars(p, mesh, size, spots, tones):
    """Small stars on a piece of clothing, at (round, up) from 0 to 1."""
    marks = []
    for i, (u, v) in enumerate(spots):
        q = 0.017 + 0.007 * (i % 2)
        for a in (0, 45, 90, 135):
            r = math.radians(a)
            k = 1.0 if a % 90 == 0 else 0.5
            du, dv = q * math.sin(r) / 0.9 * k, q * math.cos(r) / 0.42 * k
            marks.append(([(u - du, v - dv), (u, v), (u + du, v + dv)], 0.0066, 0.5))
    p.creases(mesh, size, marks, tones, out=0.004)


def master(left="open", right="open", neat=True):
    """The old master: tall, thin and dark, white hair, a short white beard, a robe of wine-red wool with silver stars. `neat`: the robe runs up to
    its braid; without it the robe's edge is in steps beside it, as in the picture of the night that was kept."""
    p = Person("man", "slender", ("#a8765a", "#6c4440", "#8a5c4c"), "alchemist", 1.07)
    robe, robe_ = p.cloth("master-robe", "#a8404f", "#642440")
    inner, inner_ = p.cloth("master-inner", "#d9dff0", "#8f95bc")
    silver = add("master-silver", "#e6e9f4", "#8f94b4", figure=1.0, gloss=0.6)
    sash, sash_ = p.cloth("master-sash", "#e0b04c", "#94663a")
    white = add("master-white", "#f3efe8", "#a8a2b8", figure=1.0)
    velvet = add("master-cap", "#8c3346", "#511c38", figure=1.0)
    p.arms(left, right)
    p.creases(p.trunk(inner, 0.96, 1.352, 0.010, 34), 72, body_folds(0.12, 1.0, 0.010), inner_)
    p.trunk(inner, 1.342, 1.372, 0.020, 5)
    long_ = body.torso_shell("robe", 0.93, 1.345, 0.024, 40, count=72)
    gap = lambda i: ((i // 72) - 14) * 0.26                                       # noqa: E731, how far the robe stands open on this row
    front = {i for i in range(len(long_.f)) if i // 72 >= 14 and (i % 72 < 2 + gap(i) or i % 72 > 69 - gap(i))}
    if not neat:
        long_.m = [m for i, m in enumerate(long_.m) if i not in front]
        long_.f = [f for i, f in enumerate(long_.f) if i not in front]
    p.add(long_, robe, weights.trunk_weights)
    if neat:
        parted(long_, 72, lambda t: smoothstep(1.00, 1.03, 0.93 + 0.415 * t) * (2 + max(0.0, 5.2 * (1 - 13 * (0.405 - 0.415 * t) / 0.32 / 9))))
    p.creases(long_, 72, body_folds(0.16, 1.0, 0.011), robe_)
    stars(p, long_, 72, ((0.10, 0.80), (0.17, 0.52), (0.08, 0.50), (0.90, 0.74), (0.83, 0.50), (0.93, 0.44), (0.24, 0.78), (0.76, 0.80),
        (0.30, 0.45), (0.70, 0.42)),
        ("#eef0fa", "#a6abc8"))
    for side in (1, -1):                                                         # a silver braid down both edges
        edge, line = kit2.MB("robe-edge"), []
        for k in range(14):
            z = 1.335 - 0.32 * k / 13
            i = side * (2 + max(0.0, 5.2 * (1 - k / 9)))
            ring = body.torso_ring(z, 0.028, 180)
            a, f = int(math.floor(i * 2.5)) % 180, (i * 2.5) % 1
            line.append(Vector(ring[a]).lerp(Vector(ring[(a + 1) % 180]), f))
        sweep(edge, line, [Z.cross(Vector((0, -1, 0)))] * 14, lambda i: oval(0.0095, 0.0055, 10))
        p.add(edge, silver, weights.trunk_weights)
    sleeve = p.along_arm(robe, 0.0, 0.84, 0.020, lambda t: 0.014 * math.sin(math.pi * min(1, t)) + 0.052 * max(0.0, t - 0.40) ** 1.4 * 2.0,
        closed=True, crumple=0.006)
    p.creases(sleeve, sleeve.round, SLEEVE, robe_, both=True)
    p.along_arm(silver, 0.825, 0.850, 0.060)
    p.along_arm(inner, 0.66, 0.93, 0.012)
    p.hang(robe, 1.000, 0.10, lambda t: 0.026 + 0.085 * t, folds=9, depth=0.016, rows=24, edge=silver, count=108)
    p.trunk(sash, 0.975, 1.030, 0.034, 6, "sash")
    del sash_
    ring_of(p, silver, 1.340, 0.024, 0.0085, 0.0, "collar", 6, 0.94, "chest")
    p.add(hair.wreath(), white, "head")
    p.add(hair.beard(0.95, 0.75, 0.85, 0.024), white, "head")
    p.add(hair.brows(), white, "head")
    round_cap(p, velvet, silver)
    p.add(people.spectacles(p.head, 0.0180, 0.0345, 1.4790), silver, "head")
    return p


def dropping(room):
    """By night the master lets one drop fall from a glass rod into a flask."""
    p = master(neat=False)
    at = Vector((1.60, 7.78, 0))
    room_matrix = Matrix.Translation(at) @ Matrix.Rotation(math.radians(-22), 4, "Z")
    to = room_matrix.inverted()
    flat = to.to_3x3()
    flask, drop = Vector((1.150, 7.230, 1.215)), Vector((1.170, 7.230, 1.390))
    pose = Pose(hips=(0, 0, 0), hip=(2, 0, 0), trunk=(6, -4, 0), chest=(3, -5, 0), head=(12, -14, -5),
                **{"collar.L": (10, 14), "collar.R": (4, 10),
                   "hand.R": (to @ (flask + Vector((-0.095, 0.055, -0.045))), flat @ Vector((-0.8, 0.3, -0.7)), flat @ Vector((0.42, -0.70, 0.42)),
                       flat @ Vector((0.80, 0.45, 0.10))),
                   "hand.L": (to @ (drop + Vector((0.255, 0.050, 0.075))), flat @ Vector((0.9, 0.2, -0.5)), flat @ Vector((-0.86, -0.36, 0.10)),
                       flat @ Vector((-0.15, -0.20, -0.95)))})
    bones = p.put(room, pose, room_matrix, "alchemist")
    # The flask in the one hand and the rod in the other, both where the hands really are.
    right, left = (room_matrix @ p.held(bones, side) for side in ("R", "L"))
    thing = goods.good("flasks", "potion-of-greater-mana", 1.45)
    c = right.translation + Vector((0.020, -0.045, 0.0))
    room.put(thing.shape(place(c.x, c.y, c.z - 0.050) @ goods.stand(thing, 0, 0, 0, 0.215, -8)))
    s = Shape("rod", 1)
    a = left.translation + Vector((0.02, 0.0, 0.03))
    tip = Vector((c.x + 0.005, c.y, c.z + 0.215))
    clear, light = add("rod-glass", "#e6f6f4", "#a9c8d4", gloss=0.6), add("rod-drop", "#8ff0ff", "#5fc4ec", glow=0.9)
    tube(s, [a + (a - tip).normalized() * 0.05, a.lerp(tip, 0.6), tip], 0.0055, 8, clear, 16, tint=0.0)
    lathe(s, [(0.0, -0.030), (0.0075, -0.022), (0.0085, -0.015), (0.004, -0.004), (0.0, 0.0)], place(tip.x, tip.y, tip.z), 12, light, tint=0.0)
    room.put(s, shadow=False)


def novice(left="grip", right="grip"):
    """The master's apprentice: fourteen, dark brown hair tied back, round glasses, a robe of moss green with its sleeves rolled up and an apron
    with stains of every colour on it."""
    p = Person("woman", "slender", ("#fbe0cb", "#d69a8a", "#eab6a4"), "novice", 0.86, 1.16, 1.10)
    p.child()
    shirt, shirt_ = p.cloth("novice-shirt", "#f3ead6", "#b1a2aa")
    robe, robe_ = p.cloth("novice-robe", "#5c8a4e", "#365648")
    apron = add("novice-apron", "#ead9b0", "#a48e88", figure=1.0)
    edge = add("novice-edge", "#c9a24e", "#8a6338", figure=1.0)
    brown = add("novice-hair", "#74503f", "#40292f", figure=1.0)
    ribbon_ = add("novice-ribbon", "#e0b04c", "#94663a", figure=1.0)
    wire = add("novice-wire", "#8c6a3a", "#5a4030", figure=1.0)
    p.arms(left, right)
    p.trunk(shirt, 0.96, 1.350, 0.010, 34)
    p.trunk(shirt, 1.340, 1.362, 0.017, 4)
    sleeve = p.along_arm(shirt, 0.0, 0.70, 0.013, lambda t: 0.013 * math.sin(math.pi * min(1, t * 1.05)) ** 0.8, closed=True, crumple=0.006)
    p.creases(sleeve, sleeve.round, SLEEVE[:2] + SLEEVE[3:], shirt_, both=True)
    p.along_arm(robe, 0.0, 0.52, 0.022, lambda t: 0.012 * math.sin(math.pi * min(1, t)) + 0.006 * t, closed=True, crumple=0.005)
    p.along_arm(robe, 0.48, 0.545, 0.034, lambda t: 0.006 * math.sin(math.pi * t))
    chest = p.trunk(robe, 0.955, 1.335, 0.020, 34, "robe")
    p.creases(chest, 72, body_folds(0.12, 1.0, 0.010), robe_)
    skirt = p.hang(robe, 1.000, 0.10, lambda t: 0.014 + 0.110 * t ** 0.8, folds=8, depth=0.020, rows=30, count=104)
    p.creases(skirt, 104, people.skirt_folds(8, 0.018), robe_)
    p.hang(apron, 1.015, 0.40, lambda t: 0.032 + 0.096 * t ** 0.6, reach=76, folds=4, depth=0.010, edge=edge)
    people.bib(p, apron, edge, 1.026, 1.240, 0.030, (58, 42))
    p.trunk(edge, 0.992, 1.020, 0.038, 4, "band")
    p.add(people.woman_head.cap_mesh(), brown, "head")
    locks, ribbon = hair.tied(-1)
    p.add(locks, brown, hair.falls(1.37, 1.27))
    p.add(ribbon, ribbon_, "head")
    p.add(people.spectacles(p.head, 0.0215, 0.0365, 1.4745), wire, "head")
    return p


def pounding(room):
    """By day the apprentice pounds something hard in the great mortar, both fists on the pestle."""
    p = novice()
    foot = laboratory.MORTAR + Z * 0.070
    top = foot + Vector((0.050, 0.035, 0.400))
    stick = (top - foot).normalized()
    her = Actor(p, (1.40, 7.47, 0.10), -2)
    her.body(hips=(0, 0, 0), hip=(4, 0, 0), trunk=(13, 0, 0), chest=(7, 0, 0), collar_L=(16, 18), collar_R=(12, 20))
    her.grip("R", foot + stick * 0.265, (-0.9, 0.3, -0.4), (0.45, -0.85, -0.10), stick, -1)
    her.grip("L", foot + stick * 0.355, (0.9, 0.3, -0.3), (-0.45, -0.85, -0.10), stick)
    her.look(foot + Z * 0.10, 4)
    her.put(room, "novice")
    s = Shape("pestle", 1)
    marble = add("marble", "#eae6e0", "#a59fb2", kind="stone", mark="#d8d3d0", mark_shade="#968fa6", strength=0.6)
    tube(s, [foot, foot.lerp(top, 0.25), foot.lerp(top, 0.6), top], lambda t: 0.024 - 0.012 * min(1, t * 2.2) + 0.008 * max(0, t - 0.86) * 7, 14,
        marble, 18, tint=0.0)
    room.put(s)


def teaching(room):
    """By day the master stands beside her: one finger up, the other hand over the mortar."""
    p = master("point", "open")
    him = Actor(p, (2.02, 7.76, 0), -34)
    m = laboratory.MORTAR
    him.body(hips=(0, 0, 0), hip=(2, 0, 0), trunk=(8, -4, 0), chest=(4, -4, 0), collar_L=(8, 6), collar_R=(6, 14))
    him.hand("R", m + Vector((0.345, 0.060, 0.345)), (-0.3, 0.5, -1.0), (-0.90, -0.10, 0.05), (-0.05, -0.72, 0.70))
    him.hand("L", (2.36, 7.36, 1.475), (0.8, 0.3, -0.9), (0.06, -0.10, 1.0), (-0.75, -0.60, 0.0))
    him.look(m + Vector((-0.02, 0.10, 0.22)), -5)
    him.put(room, "alchemist")


def messenger(room):
    """By day: a lad in the post's blue and yellow, a feather in his cap, a bag across him; he holds a sealed letter and looks about him while
    he waits."""
    p = Person("man", "slender", ("#efc39c", "#b87f66", "#d6a084"), "messenger", 0.98, 1.03, 1.05)
    blue, blue_ = p.cloth("post-blue", "#4f8fc9", "#2c558c")
    yellow, yellow_ = p.cloth("post-yellow", "#f0c44e", "#a9783a")
    linen = add("post-linen", "#f7efdf", "#b3a4b0", figure=1.0)
    hose = add("post-hose", "#e6dcc4", "#9e9097", figure=1.0)
    boot, cuff = add("post-boots", "#7a5138", "#45302d", figure=1.0), add("post-cuffs", "#96694a", "#5a3d38", figure=1.0)
    leather = add("post-leather", "#a06a3e", "#5f3d32", figure=1.0)
    sandy = add("post-hair", "#d08a48", "#824a34", figure=1.0)
    red = add("post-feather", "#e2574a", "#8f2c3c", figure=1.0)
    p.arms("grip", "grip")
    p.trunk(linen, 0.96, 1.352, 0.010, 34)
    p.trunk(linen, 1.342, 1.370, 0.018, 4)
    sleeve = p.along_arm(blue, 0.0, 0.90, 0.014, lambda t: 0.016 * math.sin(math.pi * min(1, t * 1.05)) ** 0.8, closed=True, crumple=0.0065)
    p.creases(sleeve, sleeve.round, SLEEVE, blue_, both=True)
    p.along_arm(yellow, 0.84, 0.905, 0.020)
    chest = p.trunk(blue, 0.955, 1.332, 0.018, 34, "doublet")
    p.creases(chest, 72, body_folds(0.14, 1.0, 0.010), blue_)
    p.hang(blue, 1.000, 0.72, lambda t: 0.018 + 0.060 * t, folds=8, depth=0.012, rows=12, edge=yellow, count=100)
    p.trunk(leather, 0.988, 1.014, 0.034, 4, "belt")
    p.trousers(hose, 0.26, 0.009)
    p.boots(boot, cuff, 0.36)
    # A short cape over his shoulders, a lighter edge; a horn's badge on his breast.
    cape = body.torso_shell("cape", 1.150, 1.352, 0.034, 18, count=72)
    for i, v in enumerate(cape.v):
        t = (1.352 - v[2]) / 0.202
        cape.v[i] = Vector((v[0] * (1 + 0.42 * t ** 0.8), v[1] * (1 + 0.36 * t), v[2] - 0.010 * math.cos(6 * math.atan2(v[0], -v[1])) * t))
    p.add(cape, yellow, lambda q: weights.trunk_weights(q))
    p.creases(cape, 72, body_folds(0.0, 0.9, 0.012), yellow_)
    clasp = kit2.MB("clasp")                                                     # what holds the cape before his throat
    q = Vector(body.torso_ring(1.318, 0.046, 180)[0])
    ellipsoid(clasp, q, X * 0.020, Y * 0.009, Z * 0.020, 0, 16, 8)
    p.add(clasp, red, weights.trunk_weights)
    def strapped(i):                                                             # the bag's strap: from his right shoulder to his left hip
        z = 1.170 + 0.170 * math.cos(math.radians(2 * i) + 1.25)
        out = 0.044 + 0.080 * max(0.0, 1.352 - z) / 0.202 * smoothstep(1.09, 1.15, z)          # over the cape, that widens to its hem
        return Vector(body.torso_ring(z, out, 180)[i % 180])
    strap, path = kit2.MB("strap"), [strapped(round(180 * k / 36)) for k in range(37)]
    sweep(strap, path, [Z.cross((path[(k + 1) % 36] - path[k % 36]).normalized()).normalized() for k in range(37)], lambda i: oval(0.005, 0.016, 8))
    p.add(strap, leather, weights.trunk_weights)
    study = people.study("man_head")
    p.add(study.cap_mesh(), sandy, "head")
    p.add(study.hair_mesh(), sandy, "head")
    H = study.H
    cap, rows = kit2.MB("post-cap"), []
    for i in range(9):
        t = i / 8
        rows.append(cap.add([H(7.5 * k, (0.170 - 0.052 * smoothstep(40, 170, abs((7.5 * k + 180) % 360 - 180))) * (1 - t) + 0.226 * t,
            0.037 + 0.026 * math.sin(math.pi * min(1, t * 1.25)) + 0.014 * t * math.sin(math.radians(7.5 * k)))[0] for k in range(48)]))
    for i, (a, b) in enumerate(zip(rows, rows[1:])):
        cap.bridge(a, b, 1 if i == 0 else 0)
    cap.fan(rows[-1], H(0, 0.228, 0.046)[0] * 0.5 + H(180, 0.228, 0.046)[0] * 0.5)
    p.add(cap, [blue, yellow], "head")
    feather = kit2.MB("cap-feather")
    root = H(62, 0.176, 0.040)[0]
    line = [root, root + Vector((0.020, 0.030, 0.070)), root + Vector((0.038, 0.090, 0.130)), root + Vector((0.040, 0.165, 0.140))]
    hair.lock(feather, [(q, Vector((1, -0.2, 0.2)).normalized()) for q in line], 0.046, 0.007, rings=24, taper=0.55, root=0.25)
    p.add(feather, red, "head")
    him = Actor(p, (0.22, 6.42, 0), 20, short=0.008)
    turn_ = him.matrix.to_3x3()
    letter = Vector((0.485, 6.045, 1.245))
    him.body(hips=(0.010, 0, -0.008), hip=(0, 0, -3), trunk=(0, 0, 2), chest=(-1, 0, 0), collar_L=(2, 10), collar_R=(2, 6))
    him.foot("R", (0.128, 6.490, 0.150 + p.joints["ankleR"].z * p.size), turn_ @ Vector((-0.25, -1, 0)), -6)          # on the hearth's lowest step
    him.grip("L", letter + Vector((-0.012, 0.012, -0.082)), (0.7, 0.4, -0.9), (-0.85, -0.40, 0.25), (0.16, -0.10, 1.0))
    a, b = lifted(strapped(170)) * p.size, lifted(strapped(176)) * p.size
    him.grip("R", him.matrix @ (a.lerp(b, 0.5) + Vector((0, -0.012, 0))), turn_ @ Vector((-0.8, 0.3, -0.9)), turn_ @ Vector((0.70, 0.10, 0.70)),
        turn_ @ (a - b))
    him.look((1.05, 5.72, 1.56), 4)
    him.put(room, "messenger")
    # The letter with its seal; the bag on his hip.
    s = Shape("letter", 1)
    paper, wax = add("letter", "#fbf4e0", "#b8a7a8", figure=0.6), add("seal", "#c8323c", "#74203a", figure=0.6)
    line_ = add("letter-line", "#cdb9a4", "#9a8784")
    m = Matrix.Translation(letter) @ place(turn=16, tip=-8, roll=9)
    s.part(0.0)
    kit.block(s, m.translation, (0.215, 0.007, 0.140), m.to_3x3(), paper, bevel=0.002, tint=0.0)
    for x in (-1, 1):
        s.part(0.0, line=False)
        a, b = m @ Vector((x * 0.104, -0.0045, 0.066)), m @ Vector((0, -0.0045, -0.012))
        n = (b - a).cross(m.to_3x3() @ Vector((0, -1, 0))).normalized() * 0.0016
        s.face(s.add([a + n, b + n, b - n, a - n] if x > 0 else [a - n, b - n, b + n, a + n]), line_)
    lathe(s, [(0.0, 0.0), (0.021, 0.001), (0.022, 0.004), (0.014, 0.006), (0.0, 0.0055)],
        m @ Matrix.Translation((0, -0.004, -0.012)) @ Matrix.Rotation(math.radians(90), 4, "X"), 18, wax, tint=0.0)
    room.put(s)
    s = Shape("post-bag", 1)
    hip = him.matrix @ Vector((0.205, -0.045, 0.880))
    m = Matrix.Translation(hip) @ Matrix.Rotation(him.matrix.to_euler().z + math.radians(38), 4, "Z") @ place(tip=-4)
    kit.block(s, m.translation, (0.30, 0.10, 0.23), m.to_3x3(), leather, bevel=0.022, tint=0.0)
    kit.block(s, m @ Vector((0, -0.054, 0.045)), (0.31, 0.016, 0.145), m.to_3x3(), add("post-flap", "#b67c4a", "#6d463a", figure=1.0), bevel=0.007,
        tint=0.0)
    ellipsoid(s, m @ Vector((0, -0.066, -0.018)), m.to_3x3() @ X * 0.016, m.to_3x3() @ Y * 0.008, m.to_3x3() @ Z * 0.016, yellow, 12, 7)
    room.put(s)


def stirring(room):
    """At dusk the apprentice stands on the cauldron's steps and stirs with the long ladle, both hands on it."""
    p = novice()
    pot, brew = laboratory.POT, laboratory.BREW
    foot, top = brew + Vector((0.060, -0.080, -0.10)), brew + Vector((0.560, -0.020, 0.88))
    stick = (top - foot).normalized()
    her = Actor(p, (pot.x + 0.80, pot.y + 0.26, 0.30), -48)
    her.body(hips=(0, 0, -0.010), hip=(4, 0, 0), trunk=(12, -4, 2), chest=(6, -4, 0), collar_L=(12, 18), collar_R=(8, 16))
    long_ = (top - foot).length
    her.grip("L", foot + stick * long_ * 0.86, (0.9, -0.2, -0.3), (-0.75, -0.25, 0.30), stick)
    her.grip("R", foot + stick * long_ * 0.60, (0.1, 0.9, -0.6), (-0.75, 0.10, 0.10), stick, -1)
    her.look(brew + Vector((0.05, 0, 0)), 4)
    her.put(room, "novice")
    s = Shape("long-ladle", 1)
    tube(s, [foot, foot.lerp(top, 0.35), foot.lerp(top, 0.7), top], lambda t: 0.018 + 0.003 * math.sin(math.pi * t), 12, M.wood, 20, tint=0.0)
    ellipsoid(s, top, X * 0.027, Y * 0.027, Z * 0.030, M.wood, 14, 8)
    lathe(s, [(0.0200, -0.012), (0.0255, -0.008), (0.0255, 0.008), (0.0200, 0.012)], Matrix.Translation(foot.lerp(top, 0.95))
        @ Z.rotation_difference(stick).to_matrix().to_4x4(), 14, M.brass, tint=0.0)
    room.put(s)


def great_book(open_=152):
    """A great book lying open on z 0, its back along y, its top toward +y: boards of blue leather with gilt corners and a star, thick pages."""
    s = Shape("great-book", 1)
    leather, gilt = add("great-book", "#2f5488", "#1d2f5a", figure=0.6), add("great-gilt", "#f0c75a", "#ab783a", figure=0.6, gloss=0.8)
    page, line = add("great-page", "#fbf2da", "#bfa9a0", figure=0.6), add("great-ink", "#8d7060", "#6b5358", figure=0.6)
    wide, high = 0.265, 0.385
    lean = math.radians((180 - open_) / 2)
    for side in (-1, 1):
        m = Matrix.Rotation(side * -lean, 4, "Y")
        board = lambda x, y, z: m @ Vector((side * x, y, z))                                                                           # noqa: E731
        kit.block(s, board(0.012 + wide / 2, 0, 0.0), (wide + 0.012, high + 0.022, 0.009), m.to_3x3(), leather, bevel=0.003, tint=0.0)
        for q in (-1, 1):                                                                 # gilt corners, under and over
            kit.block(s, board(wide - 0.018, q * (high / 2 - 0.018), 0.0), (0.062, 0.062, 0.0125), m.to_3x3(), gilt, bevel=0.002, tint=0.0)
        for a in (0, 45, 90, 135):                                                        # a star on each board's outside
            d = Matrix.Rotation(math.radians(a), 3, "Z")
            k = 0.072 if a % 90 == 0 else 0.044
            s.part(0.0, line=False)
            pts = [d @ Vector(q) for q in ((k, 0, 0), (0, 0.010, 0), (-k, 0, 0), (0, -0.010, 0))]
            ids = [board(0.012 + wide / 2 + q.x, q.y, -0.0062) for q in pts]
            s.face(s.add(ids if side < 0 else ids[::-1]), gilt)
        s.part(0.0, smooth=True)
        rows, n = [], 12
        for k in range(n + 1):
            u = k / n
            z = 0.006 + 0.040 * math.sin(math.pi * min(1, u * 0.90 + 0.10)) ** 0.6 * (1 - 0.45 * u)
            rows.append(s.add([board(0.002 + u * (wide - 0.012), y, z_) for y, z_ in ((-high / 2, 0.005), (-high / 2, z), (high / 2, z),
                (high / 2, 0.005))]))
        for a, b in zip(rows, rows[1:]):
            s.bridge(a, b, page, closed=False)
        s.face(rows[-1], page)
        for j in range(9):
            s.part(0.0, line=False)
            up, low = [], []
            for k in range(2, n - (1 + 3 * (j % 4 == 3))):
                u = k / n
                z = 0.0075 + 0.040 * math.sin(math.pi * min(1, u * 0.90 + 0.10)) ** 0.6 * (1 - 0.45 * u)
                y = high * (0.38 - 0.092 * j)
                up.append(board(0.002 + u * (wide - 0.012), y + 0.0036, z))
                low.append(board(0.002 + u * (wide - 0.012), y - 0.0036, z))
            s.bridge(s.add(up), s.add(low), line, closed=False)
    return s


def reading(room):
    """At dusk the master reads to her out of a great book that lies on his arm, a finger raised where she must take care."""
    p = master("open", "point")
    him = Actor(p, (0.72, 6.52, 0), -26)
    c = him.matrix @ Vector((0.045, -0.365, 1.135))                                       # the book's middle, before his breast
    turn_ = him.matrix.to_3x3()
    him.body(hips=(0, 0, 0), hip=(1, 0, 0), trunk=(5, 0, 0), chest=(3, 0, 0), collar_L=(4, 14), collar_R=(6, 8))
    him.hand("L", c + turn_ @ Vector((0.095, 0.075, -0.075)), turn_ @ Vector((0.9, 0.3, -0.6)), turn_ @ Vector((-0.75, -0.55, 0.20)),
        turn_ @ Vector((-0.10, 0.35, 0.92)))
    him.hand("R", him.matrix @ Vector((-0.300, -0.235, 1.395)), turn_ @ Vector((-0.8, 0.3, -0.9)), turn_ @ Vector((-0.05, -0.12, 1.0)),
        turn_ @ Vector((0.90, -0.40, 0.0)))
    him.look(c + turn_ @ Vector((-0.05, -0.30, 0.20)), 4)
    him.put(room, "alchemist")
    room.put(great_book(), Matrix.Translation(c) @ turn_.to_4x4() @ place(tip=30))


def build(room, hour):
    """By night (the scene the user kept) the master is alone; by day he teaches his apprentice at the mortar while a messenger waits; at dusk
    he reads from a great book and she stirs."""
    if hour == "night":
        dropping(room)
    elif hour == "day":
        teaching(room)
        pounding(room)
        messenger(room)
    else:
        reading(room)
        stirring(room)
