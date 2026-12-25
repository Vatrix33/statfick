# Who is in the castle city's General Store (GM6 step C2), four of the old picture's eight: the merchant, stout, in velvet cap and a fur-edged coat,
# showing a well of gravity with both hands; the one it is shown to, here a wizard of middle years with her staff and her tall hat (the old
# picture's wizard stood at the Blacksmith's); the shop's boy up on the ladder, reaching; and the porter, who sees little over his parcels.
import math

from mathutils import Matrix, Vector

import body
import emporium
import fitbody
import hair
import kit
import people
import wares
from acting import Actor, Ground, settle
from kit import Shape, X, Y, Z, ellipsoid, kit2, lathe, oval, place, smoothstep, spline_path, sweep, tube
from people import SLEEVE, Person, Pose, body_folds, skirt_folds
from tones import M, add

weights = people.skeleton


def ring_of(p, mat, z, out, thick, tilt=0.0, name="ring", start=0, share=1.0, bone=None):
    """A roll of fur or cloth laid round the trunk at a height, `out` over the skin, `thick` through."""
    made = kit2.MB(name)
    n = 60
    path = []
    for k in range(int(n * share) + 1):
        i = (start + round(180 * k / n)) % 180
        q = Vector(body.torso_ring(z, out, 180)[i])
        path.append(q + Z * tilt * math.cos(2 * math.pi * i / 180))
    sweep(made, path, [Z] * len(path), lambda i: oval(thick, thick * 1.15, 12))
    return p.add(made, mat, bone or weights.trunk_weights)


def merchant(left="open", right="open"):
    """Broad and beaming: a wine-red velvet cap, a forked grey beard, a long coat of deep green with fur at neck and sleeves, a gold chain."""
    p = Person("man", "strong", ("#f3c6a4", "#c37f69", "#dda28c"), "merchant", 1.0)
    coat, coat_ = p.cloth("merchant-coat", "#2f7a68", "#1f4a52")
    under, under_ = p.cloth("merchant-under", "#e9c36a", "#a47645")
    fur = add("merchant-fur", "#f0e2cc", "#aa95a2", figure=1.0)
    gold = add("merchant-gold", "#f0c75a", "#ab783a", figure=1.0, gloss=0.8)
    velvet, velvet_ = p.cloth("merchant-velvet", "#9c2f48", "#5a1c38")
    grey = add("merchant-beard", "#a59aa0", "#685c74", figure=1.0)
    p.arms(left, right)
    belly = body.torso_shell("under", 0.93, 1.345, 0.016, 40, count=72)          # a stout man's front
    for i, v in enumerate(belly.v):
        k = 0.075 * math.exp(-((v[2] - 1.035) / 0.115) ** 2)
        front = max(0.0, -v[1]) / 0.12
        belly.v[i] = Vector((v[0] * (1 + 0.45 * k / 0.075 * 0.5), v[1] - k * min(1.2, front), v[2]))
    p.add(belly, under, weights.trunk_weights)
    p.creases(belly, 72, body_folds(0.20, 1.0, 0.010), under_)
    sleeve = p.along_arm(coat, 0.0, 0.84, 0.024, lambda t: 0.024 * math.sin(math.pi * min(1, t * 0.72)) ** 0.8 + 0.012 * t, closed=True,
        crumple=0.007)
    p.creases(sleeve, sleeve.round, SLEEVE, coat_, both=True)
    p.along_arm(fur, 0.80, 0.865, 0.044, lambda t: 0.010 * math.sin(math.pi * t))
    p.along_arm(under, 0.85, 0.93, 0.016)
    long_ = body.torso_shell("coat", 0.93, 1.350, 0.030, 40, count=72)
    for i, v in enumerate(long_.v):
        k = 0.060 * math.exp(-((v[2] - 1.035) / 0.115) ** 2)
        long_.v[i] = Vector((v[0] * (1 + 0.26 * k / 0.060), v[1] - k * max(0.0, -v[1]) / 0.12, v[2]))
    cut = {i for i in range(len(long_.f)) if (i % 72) < 7 or (i % 72) > 64}
    long_.m = [m for i, m in enumerate(long_.m) if i not in cut]
    long_.f = [f for i, f in enumerate(long_.f) if i not in cut]
    p.add(long_, coat, weights.trunk_weights)
    p.creases(long_, 72, body_folds(0.14, 1.0, 0.011), coat_)
    p.hang(coat, 0.985, 0.16, lambda t: 0.055 + 0.060 * t, folds=9, depth=0.016, rows=26, edge=fur, count=108)
    p.trunk(velvet, 0.965, 1.000, 0.052, 5, "sash")
    for side in (1, -1):                                                         # the fur down both edges of the coat
        edge = kit2.MB("fur-edge")
        line = []
        for k in range(12):
            z = 1.335 - 0.36 * k / 11
            q = Vector(body.torso_ring(z, 0.034, 180)[(side * (13 + round(4 * math.sin(math.pi * k / 11)))) % 180])
            q.y -= 0.060 * math.exp(-((z - 1.035) / 0.115) ** 2)
            line.append(q)
        sweep(edge, line, [Z.cross(Vector((0, -1, 0)))] * 12, lambda i: oval(0.022, 0.012, 12))
        p.add(edge, fur, weights.trunk_weights)
    ring_of(p, fur, 1.338, 0.030, 0.026, 0.0, "collar", 8, 0.92, "chest")
    links = kit2.MB("chain")
    path, _ = spline_path([Vector(body.torso_ring(1.325, 0.044, 180)[(q) % 180]) + Vector((0, -0.055 * d, -0.17 * d)) for q,
        d in ((26, 0.05), (16, 0.6),
        (0, 1.0), (-16, 0.6), (-26, 0.05))], 34)
    for k, q in enumerate(path):
        ellipsoid(links, q + Vector((0, -0.012, 0)), X * 0.0075, Y * 0.005, Z * 0.0075, 0, 8, 5)
    ellipsoid(links, path[17] + Vector((0, -0.016, -0.022)), X * 0.020, Y * 0.007, Z * 0.020, 0, 16, 8)
    p.add(links, gold, weights.trunk_weights)
    p.add(hair.wreath(), grey, "head")
    p.add(hair.beard(1.35, 1.05, 1.15, 0.020), grey, "head")
    p.add(hair.brows(), grey, "head")
    # The cap: a soft bag of velvet over a band of fur, falling to one side, a gold brooch with a feather.
    H = people.study("man_head").H
    band, bag = kit2.MB("cap-band"), kit2.MB("cap-bag")
    line = [H(5 * k, 0.150 - 0.038 * smoothstep(50, 170, abs((5 * k + 180) % 360 - 180)), 0.022)[0] for k in range(73)]
    sweep(band, line, [Z] * 73, lambda i: oval(0.018, 0.019, 12))
    p.add(band, fur, "head")
    rows = []
    c = H(0, 0.226, 0.0)[0] * 0.5 + H(180, 0.226, 0.0)[0] * 0.5
    for i in range(9):
        t = i / 8
        row = []
        for k in range(48):
            a = 7.5 * k
            base = H(a, 0.158 - 0.036 * smoothstep(50, 170, abs((a + 180) % 360 - 180)), 0.022)[0]
            out = Vector((base.x - c.x, base.y - c.y, 0))
            high = c.z + 0.050 * math.sin(math.pi / 2 * t) + 0.012 * math.sin(math.radians(a) * 2)
            wide = (1 + 0.34 * math.sin(math.pi * min(1, t * 1.25)) ** 0.8) * (1 - t ** 3)
            q = Vector((c.x, c.y, 0)) + out * wide
            row.append(Vector((q.x + 0.045 * t, q.y, base.z + (high - base.z) * t ** 0.7 + 0.006 * math.sin(math.radians(a) * 9) * (1 - t))))
        rows.append(bag.add(row))
    for a, b in zip(rows, rows[1:]):
        bag.bridge(a, b)
    p.add(bag, velvet, "head")
    brooch = kit2.MB("brooch")
    ellipsoid(brooch, H(-38, 0.158, 0.046)[0], X * 0.013, Y * 0.010, Z * 0.013, 0, 14, 8)
    p.add(brooch, gold, "head")
    del velvet_
    return p


def showing(room):
    """At dusk the merchant shows a well of gravity with both hands."""
    p = merchant()
    at = Vector((-0.52, 8.06, 0))
    room_matrix = Matrix.Translation(at) @ Matrix.Rotation(math.radians(24), 4, "Z")
    to = room_matrix.inverted()
    flat = to.to_3x3()
    pose = Pose(hips=(0, 0, 0), hip=(2, 0, 0), trunk=(7, 2, 0), chest=(3, 4, 0), head=(-2, 12, 5),
                **{"collar.L": (6, 14), "collar.R": (4, 8),
                   "hand.L": (to @ Vector((0.13, 7.46, 1.300)), flat @ Vector((0.75, 0.3, -0.8)), flat @ Vector((-0.10, -0.86, 0.10)),
                       flat @ Vector((-0.30, -0.05, 0.95))),
                   "hand.R": (to @ Vector((-0.40, 7.34, 1.165)), flat @ Vector((-0.8, 0.3, -0.6)), flat @ Vector((0.62, -0.78, 0.10)),
                       flat @ Vector((0.30, 0.15, 0.94)))})
    p.put(room, pose, room_matrix, "merchant")


def wizard_hat():
    """A tall hat with a wide soft brim, its point bent over; for a head's crown at the origin."""
    s = kit2.MB("wizard-hat")
    seg = 48
    spine = [(0, 0, 0), (0, 0.004, 0.10), (0.004, 0.018, 0.19), (0.030, 0.050, 0.265), (0.085, 0.075, 0.300), (0.130, 0.080, 0.272)]
    path, share = spline_path([Vector(q) for q in spine], 26)
    rings = []
    for i, c in enumerate(path):
        r = 0.100 * (1 - share[i]) ** 0.9 + 0.004
        r *= 1 + 0.05 * math.sin(9 * share[i] * math.pi)
        d = (path[min(i + 1, 25)] - path[max(i - 1, 0)]).normalized()
        u = (X - d * d.x).normalized()
        v = d.cross(u)
        rings.append(s.add([c + (u * math.sin(2 * math.pi * k / seg) * 0.95 - v * math.cos(2 * math.pi * k / seg) * 1.05) * r for k in range(seg)]))
    for i, (a, b) in enumerate(zip(rings, rings[1:])):
        s.bridge(a, b, 1 if 0 < i < 4 else 0)
    s.fan(rings[-1], path[-1])
    brim = [rings[0]]
    for j in range(1, 9):
        t = j / 8
        r = 0.100 + 0.150 * t
        brim.append(s.add([(r * math.sin(a) * 0.96, -r * math.cos(a) * 1.05,
            -0.010 * t - 0.030 * t ** 2 + 0.018 * t * math.sin(2 * a + 0.9) + 0.012 * t *
            math.sin(3 * a)) for a in (2 * math.pi * k / seg for k in range(seg))]))
    for j, (a, b) in enumerate(zip(brim, brim[1:])):
        s.bridge(b, a, 1 if j == 7 else 0)
    low = s.add([Vector(s.v[i]) - Z * 0.006 for i in brim[-1]])
    s.bridge(low, brim[-1], 1)
    inner = s.add([(0.098 * math.sin(a) * 0.96, -0.098 * math.cos(a) * 1.05, -0.008) for a in (2 * math.pi * k / seg for k in range(seg))])
    s.bridge(inner, low, 0)
    return s


def wizard(room):
    """Tall and curious, her long hair the red of copper: a violet robe with golden stars, the tall hat, a staff with a stone that glows."""
    p = Person("woman", "average", ("#f6d3b8", "#d0937e", "#e3ac98"), "wizard", 1.03)
    robe, robe_ = p.cloth("wizard-robe", "#5b4a9c", "#33295f")
    gold = add("wizard-gold", "#f0c95e", "#ab793c", figure=1.0)
    inner, inner_ = p.cloth("wizard-inner", "#c9dcef", "#8791bc")
    copper = add("wizard-hair", "#c25a35", "#742f38", figure=1.0)
    p.arms(left="grip", right="open")
    p.trunk(inner, 1.16, 1.345, 0.008, 18)
    chest = p.trunk(robe, 0.955, 1.300, 0.015, 32, "robe")
    p.creases(chest, 72, body_folds(0.12, 1.0, 0.010), robe_)
    sleeve = p.along_arm(robe, 0.0, 0.86, 0.016, lambda t: 0.010 * math.sin(math.pi * min(1, t)) + 0.060 * max(0.0, t - 0.45) ** 1.5 * 2.2,
        closed=True, crumple=0.005)
    p.creases(sleeve, sleeve.round, SLEEVE, robe_, both=True)
    p.along_arm(gold, 0.845, 0.872, 0.066)
    p.along_arm(inner, 0.70, 0.93, 0.010)
    skirt = p.hang(robe, 1.000, 0.06, lambda t: 0.006 + 0.115 * t ** 0.85, folds=9, depth=0.022, rows=34, edge=gold, count=108)
    p.creases(skirt, 108, skirt_folds(9, 0.020), robe_)
    # Its stars: laid on the skirt between the folds.
    stars = []
    for i, (u, v) in enumerate(((0.30, 0.06), (0.46, 0.92), (0.58, 0.13), (0.70, 0.98), (0.84, 0.07), (0.40, 0.20), (0.76, 0.21), (0.88, 0.90),
        (0.62, 0.84), (0.52, 0.30),
            (0.80, 0.33))):
        size = 0.020 + 0.008 * (i % 2)
        for a in (0, 45, 90, 135):
            q = math.radians(a)
            du, dv = size * math.sin(q) / 0.94, size * math.cos(q) / 0.95
            k = 1.0 if a % 90 == 0 else 0.55
            stars.append(([(u - du * k, v - dv * k), (u, v), (u + du * k, v + dv * k)], 0.0075, 0.5))
    p.creases(skirt, 108, stars, ("#f6d777", "#c08a48"), out=0.004)
    p.trunk(gold, 0.985, 1.010, 0.022, 4, "belt")
    ring_of(p, gold, 1.300, 0.017, 0.007, 0.0, "neck-edge")
    p.add(people.woman_head.cap_mesh(), copper, "head")
    fitbody.drape_on_shoulders()
    locks, ribbon = hair.tied(-1)
    p.add(locks, copper, hair.falls(1.37, 1.27))
    p.add(ribbon, gold, "head")
    hat = wizard_hat()
    crown = people.woman_head.CH + people.woman_head.HH * people.woman_head.K
    tip = Matrix.Rotation(math.radians(-9), 3, "X") @ Matrix.Rotation(math.radians(-4), 3, "Y")
    hat.v = [tuple(tip @ (Vector(v) * 1.02) + Vector((0, 0.010, crown - 0.052))) for v in hat.v]
    p.add(hat, [robe, gold], "head")
    at = Vector((0.86, 6.72, 0))
    room_matrix = Matrix.Translation(at) @ Matrix.Rotation(math.radians(-52), 4, "Z")
    to = room_matrix.inverted()
    flat = to.to_3x3()
    staff = Vector((1.16, 6.46, 0))
    pose = Pose(hips=(0.0, 0.0, -0.004), hip=(2, 0, 0), trunk=(9, 0, 0), chest=(3, 0, 0), head=(6, 6, 4),
                **{"collar.R": (4, 14), "collar.L": (2, 4),
                   "hand.R": (to @ Vector((0.36, 6.94, 1.250)), flat @ Vector((-0.2, 0.7, -0.9)), flat @ Vector((-0.80, 0.50, 0.30)),
                       flat @ Vector((-0.25, 0.10, -0.95))),
                   "hand.L": (to @ (staff + Vector((-0.03, 0.04, 1.20))), flat @ Vector((0.8, -0.2, -0.8)), flat @ Vector((0.40, -0.60, 0.45)),
                       flat @ Vector((0.72, 0.62, 0.0)))})
    p.grasp(pose, L=to @ (staff + Z * 1.21))
    p.put(room, pose, room_matrix, "wizard")
    s = Shape("staff", 1)
    wood = add("staff-wood", "#8a5f42", "#523538")
    tube(s, [staff, staff + Z * 0.9, staff + Vector((0.006, 0, 1.55))], lambda t: 0.017 - 0.003 * t, 12, wood, 20, tint=0.0)
    top = staff + Vector((0.006, 0, 1.55))
    for k in range(4):                                                      # four roots that close round the stone
        a = 2 * math.pi * k / 4 + 0.4
        d = Vector((math.cos(a), math.sin(a), 0))
        tube(s, [top - Z * 0.06, top + d * 0.045 + Z * 0.03, top + d * 0.052 + Z * 0.10, top + d * 0.014 + Z * 0.175],
            lambda t: 0.012 * (1 - 0.6 * t), 8, wood, 16,
            tint=0.0)
    tube(s, [top - Z * 0.09, top - Z * 0.05], 0.020, 12, M.trim, 2, tint=0.0)
    room.put(s)
    s = Shape("stone", 1)
    lathe(s, [(0.0, 0.03), (0.030, 0.07), (0.030, 0.095), (0.0, 0.15)], place(*top), 6, add("staff-stone", "#8ff0ff", "#5fc4ec", glow=0.9),
        smooth=False, tint=0.0)
    room.put(s, shadow=False)


def boy(face="shopboy", left="grip", right="open"):
    """The shop's boy: brown, black hair, an orange waistcoat."""
    p = Person("man", "slender", ("#c98f68", "#8c5a48", "#ab7259"), face, 0.84, 1.16, 1.12)
    shirt, shirt_ = p.cloth("boy-shirt", "#f6ecd6", "#b5a4ac")
    vest, vest_ = p.cloth("boy-vest", "#d08a3c", "#87503a")
    trousers = add("boy-trousers", "#4f6a8c", "#2f3f63", figure=1.0)
    shoe = add("boy-shoe", "#5c3f34", "#362527", figure=1.0)
    black = add("boy-hair", "#4a3a42", "#271e2c", figure=1.0)
    p.arms(left, right)
    p.trunk(shirt, 0.96, 1.350, 0.010, 34)
    sleeve = p.along_arm(shirt, 0.0, 0.62, 0.014, lambda t: 0.014 * math.sin(math.pi * min(1, t * 1.05)) ** 0.8, closed=True, crumple=0.007)
    p.creases(sleeve, sleeve.round, SLEEVE[:2] + SLEEVE[3:], shirt_, both=True)
    p.along_arm(shirt, 0.59, 0.65, 0.021)
    coat = p.trunk(vest, 0.955, 1.325, 0.017, 34, "vest")
    p.creases(coat, 72, body_folds(0.16, 1.0, 0.010), vest_)
    p.trousers(trousers, 0.12, 0.013)
    p.boots(shoe, shoe, 0.16)
    study = people.study("man_head")
    p.add(study.cap_mesh(), black, "head")
    p.add(study.hair_mesh(), black, "head")
    return p


def climbing(room):
    """At dusk the boy stands on the ladder, one hand on it, the other after a tin at the edge of its board."""
    p = boy()
    a, b = emporium.LADDER
    rung = lambda k: a.lerp(b, 0.09 + 0.098 * k)                                                                                        # noqa: E731
    low, high = rung(2), rung(3)
    at = Vector((low.x - 0.20, low.y - 0.02, low.z + 0.045))
    room_matrix = Matrix.Translation(at) @ Matrix.Rotation(math.radians(66), 4, "Z")                       # he faces the shelves on the right
    to = room_matrix.inverted()
    flat = to.to_3x3()
    grip = rung(7) + Vector((-0.01, -0.12, 0))
    reach_ = Vector((2.52, 9.02, 2.42))
    pose = Pose(hips=(0.02, 0.02, 0.0), hip=(0, 0, 0), trunk=(2, -14, 6), chest=(0, -10, 4), head=(-12, -26, -2),
                **{"collar.R": (22, 14), "collar.L": (16, 6),
                   "hand.R": (to @ reach_, flat @ Vector((0.1, -0.4, -1.0)), flat @ Vector((0.72, -0.40, 0.55)), flat @ Vector((0.30, 0.30, -0.85))),
                   "hand.L": (to @ grip, flat @ Vector((-0.3, 0.8, -0.8)), flat @ Vector((0.80, 0.0, 0.55)), flat @ Vector((0.55, 0.0, -0.82))),
                   "foot.L": (to @ (low + Vector((-0.06, 0.09, 0.115))), (0.2, -1, 0.2), 6),
                   "foot.R": (to @ (high + Vector((-0.06, -0.10, 0.115))), (-0.3, -1, 0.3), -6)})
    p.put(room, pose, room_matrix, "shopboy")


def porter():
    """The porter: a red shirt, a sand-coloured apron, his cap pushed back."""
    p = Person("man", "average", ("#fad7bc", "#d5937e", "#e8b19d"), "porter", 0.97)
    shirt, shirt_ = p.cloth("porter-shirt", "#c9584a", "#7e3140")
    apron, apron_ = p.cloth("porter-apron", "#e6d3a6", "#a28c86")
    edge = add("porter-edge", "#b0935f", "#74594c", figure=1.0)
    trousers = add("porter-trousers", "#5f6470", "#363a52", figure=1.0)
    boot = add("porter-boot", "#5e3f31", "#352326", figure=1.0)
    brown = add("porter-hair", "#8a5a38", "#4d3030", figure=1.0)
    felt, band = add("porter-cap", "#4d6f86", "#2e4560", figure=1.0), add("porter-band", "#d9a94f", "#8f623c", figure=1.0)
    p.arms(left="open", right="open")
    p.creases(p.trunk(shirt, 0.96, 1.352, 0.012, 34), 72, body_folds(0.16, 1.0, 0.010), shirt_)
    p.trunk(shirt, 1.342, 1.364, 0.018, 4)
    sleeve = p.along_arm(shirt, 0.0, 0.60, 0.015, lambda t: 0.014 * math.sin(math.pi * min(1, t * 1.05)) ** 0.8, closed=True, crumple=0.007)
    p.creases(sleeve, sleeve.round, SLEEVE[:2] + SLEEVE[3:], shirt_, both=True)
    p.along_arm(shirt, 0.56, 0.63, 0.023, lambda t: 0.005 * math.sin(math.pi * t))
    p.trousers(trousers, 0.10, 0.016)
    p.boots(boot, boot, 0.30)
    p.hang(apron, 1.015, 0.42, lambda t: 0.022 + 0.080 * t ** 0.7, reach=82, folds=5, depth=0.012, edge=edge)
    people.bib(p, apron, edge, 1.026, 1.225, 0.021, (56, 44))
    p.trunk(edge, 0.992, 1.018, 0.029, 4, "band")
    study = people.study("man_head")
    p.add(study.cap_mesh(), brown, "head")
    p.add(study.hair_mesh(), brown, "head")
    cap = kit2.MB("flat-cap")
    H = study.H
    rows = []
    for i in range(8):
        t = i / 7
        rows.append(cap.add([H(7.5 * k, (0.172 - 0.055 * smoothstep(40, 170, abs((7.5 * k + 180) % 360 - 180))) * (1 - t) + 0.226 * t,
            0.036 + 0.016 * math.sin(math.pi * min(1, t * 1.3)))[0] for k in range(48)]))
    for a, b in zip(rows, rows[1:]):
        cap.bridge(a, b)
    cap.fan(rows[-1], H(0, 0.228, 0.040)[0] * 0.5 + H(180, 0.228, 0.040)[0] * 0.5)
    p.add(cap, felt, "head")
    del apron_
    return p


def with_parcels(room):
    """At dusk the porter comes in from the left with four parcels, his chin on the top one."""
    p = porter()
    at = Vector((-2.36, 6.55, 0))
    room_matrix = Matrix.Translation(at) @ Matrix.Rotation(math.radians(46), 4, "Z")
    pose = Pose(hips=(0, 0, -0.015), hip=(-3, 0, 0), trunk=(-7, 0, 0), chest=(-3, 0, 0), head=(4, -22, 8),
                **{"collar.L": (0, 12), "collar.R": (0, 12),
                   "hand.L": ((0.135, -0.330, 0.905), (0.9, 0.4, -0.3), (-0.62, -0.62, 0.0), (0.0, 0.05, 1.0)),
                   "hand.R": ((-0.135, -0.330, 0.905), (-0.9, 0.4, -0.3), (0.62, -0.62, 0.0), (0.0, 0.05, 1.0)),
                   "foot.L": ((0.10, -0.24, 0.112), (0.2, -1, 0), 10), "foot.R": ((-0.10, 0.20, 0.135), (-0.2, -1, 0),
                       -8), "heel.R": 26, "heel.L": -8})
    p.put(room, pose, room_matrix, "porter")
    z = 0.945
    for i, (wide, deep, high, turn, colour) in enumerate(((0.46, 0.32, 0.15, 0, None), (0.38, 0.27, 0.12, 5, 1.2), (0.32, 0.24, 0.10, -6, 6.4))):
        m = room_matrix @ place(0.0, -0.345, z, turn=turn)
        if colour is None:
            room.put(wares.crate_box(wide, deep, high, 3, M.red), m)
        else:
            import clothes
            s = Shape("parcel", i)
            mat, _ = clothes.cloth(colour, 0.12)
            kit.block(s, (0, 0, high / 2), (wide, deep, high), mat=mat, bevel=0.010, tint=0.0)
            for q in ((wide / 2 + 0.002, 0), (0, deep / 2 + 0.002)):
                line = [(q[0], q[1], 0.0), (q[0], q[1], high + 0.003), (-q[0], -q[1], high + 0.003), (-q[0], -q[1], 0.0)]
                s.part(0.0, smooth=False)
                for u, v in zip(line, line[1:]):
                    kit.timber(s, u, v, 0.010, 0.010, mat=M.rope, bevel=0.002, tint=0.0, wobble=0.0, rings=2)
            room.put(s, m)
        z += high + 0.002


def tricorn():
    """A captain's hat for a head's crown at the origin: a round crown, its wide brim turned up on three sides, its edge to be of gold."""
    s = kit2.MB("tricorn")
    seg = 72

    def up(a):                                                              # 0 at the three points, 1 between them
        return 0.5 - 0.5 * math.cos(3 * a)
    rings = []
    for r, z in ((0.0, 0.066), (0.040, 0.063), (0.072, 0.050), (0.090, 0.022), (0.098, -0.012), (0.100, -0.030)):
        rings.append(s.add([(r * math.sin(a) * 0.96, -r * math.cos(a) * 1.06, z) for a in (2 * math.pi * k / seg for k in range(seg))]))
    for j in range(1, 11):
        t = j / 10
        ring = []
        for k in range(seg):
            a = 2 * math.pi * k / seg
            u = up(a)
            out = 0.100 + (0.128 * t) * (1 - u) + 0.040 * math.sin(math.pi / 2 * min(1, 2 * t)) * u
            z = -0.030 - 0.006 * t * (1 - u) + 0.122 * t ** 1.25 * u + 0.022 * t * t * (1 - u)
            ring.append((out * math.sin(a) * 0.96, -out * math.cos(a) * 1.06, z))
        rings.append(s.add(ring))
    for i, (a, b) in enumerate(zip(rings, rings[1:])):
        s.bridge(a, b, 1 if i >= len(rings) - 3 else 0)
    inner = s.add([Vector(s.v[i]) * 0.97 + Vector((0, 0, -0.007)) for i in rings[-1]])
    s.bridge(rings[-1], inner, 1)
    lower = s.add([(0.098 * math.sin(a) * 0.96, -0.098 * math.cos(a) * 1.06, -0.040) for a in (2 * math.pi * k / seg for k in range(seg))])
    s.bridge(inner, lower, 0)
    s.f = [tuple(reversed(f)) for f in s.f]
    return s


def parted(mb, count, open_):
    """A ring-woven garment opened down its front: each row's points moved together until they begin and end `open_(t)` points from the middle."""
    rows = len(mb.v) // count
    v, w = [Vector(q) for q in mb.v], mb.w
    for r in range(rows):
        low = open_(r / (rows - 1))
        for i in range(count):
            at = low + (count - 2 * low) * i / (count - 1)
            k = int(at)
            a, b = r * count + k % count, r * count + (k + 1) % count
            mb.v[r * count + i] = tuple(v[a].lerp(v[b], at - k))
            mb.w[r * count + i] = w[a] if at - k < 0.5 else w[b]
    kept = [i for i in range(len(mb.f)) if i % count != count - 1]
    mb.f, mb.m = [mb.f[i] for i in kept], [mb.m[i] for i in kept]


def captain(room):
    """By day: weathered, a fair moustache, his hair in a queue; a navy coat with gold on it, a tricorn, high boots. One fist on his hip, he looks
    through the great spyglass, the other eye shut."""
    p = Person("man", "average", ("#dd9f77", "#9c5f4c", "#bd7f63"), "captain", 1.06, 1.0, 1.04)
    linen, linen_ = p.cloth("captain-linen", "#f8f1e2", "#b7a8b6")
    coat, coat_ = p.cloth("captain-coat", "#34548f", "#1f2f5c")
    gold = add("captain-gold", "#f0c75a", "#ab783a", figure=1.0, gloss=0.8)
    waist, waist_ = p.cloth("captain-waistcoat", "#c8473f", "#7a2836")
    white = add("captain-breeches", "#efe5d0", "#a8979e", figure=1.0)
    boot, cuff = add("captain-boots", "#4b3a3c", "#2a2028", figure=1.0), add("captain-cuffs", "#7a5340", "#4a3030", figure=1.0)
    fair = add("captain-hair", "#d2a055", "#8a5a3c", figure=1.0)
    felt = add("captain-hat", "#3d4260", "#23253f", figure=1.0)
    p.arms("grip", "grip")
    p.trunk(linen, 0.96, 1.356, 0.010, 34)
    p.trunk(linen, 1.340, 1.378, 0.018, 5)
    vest = p.trunk(waist, 0.955, 1.318, 0.016, 34, "vest")
    p.creases(vest, 72, body_folds(0.14, 1.0, 0.010), waist_)
    sleeve = p.along_arm(coat, 0.0, 0.86, 0.018, lambda t: 0.014 * math.sin(math.pi * min(1, t * 0.8)) ** 0.8, closed=True, crumple=0.006)
    p.creases(sleeve, sleeve.round, SLEEVE, coat_, both=True)
    p.along_arm(coat, 0.72, 0.875, 0.036, lambda t: 0.006 * t)                                    # wide cuffs, a braid along them
    p.along_arm(gold, 0.715, 0.745, 0.040)
    p.along_arm(linen, 0.86, 0.945, 0.014, lambda t: 0.012 * t)
    open_ = lambda k: 6 + 5 * smoothstep(12, 34, k)                                                                                    # noqa: E731
    shell = body.torso_shell("coat", 0.93, 1.346, 0.028, 40, count=72)
    cut = {i for i in range(len(shell.f)) if min(i % 72, 71 - i % 72) < open_(i // 72)}
    shell.m, shell.f = [m for i, m in enumerate(shell.m) if i not in cut], [f for i, f in enumerate(shell.f) if i not in cut]
    p.add(shell, coat, weights.trunk_weights)
    p.creases(shell, 72, body_folds(0.14, 1.0, 0.011), coat_)
    skirts = p.hang(coat, 0.985, 0.42, lambda t: 0.034 + 0.125 * t ** 0.9, folds=7, depth=0.020, rows=26, edge=gold, count=108)
    parted(skirts, 108, lambda t: 10 + 8 * t)
    for side in (1, -1):                                                                          # a braid down both edges, buttons beside it
        edge, line = kit2.MB("coat-edge"), []
        for k in range(14):
            z = 1.335 - 0.36 * k / 13
            line.append(Vector(body.torso_ring(z, 0.032, 180)[round(side * open_(40 * (z - 0.93) / 0.416) * 2.5) % 180]))
        sweep(edge, line, [Z.cross(Vector((0, -1, 0)))] * 14, lambda i: oval(0.0105, 0.0055, 10))
        for k in range(6):
            q = Vector(body.torso_ring(1.300 - 0.055 * k, 0.033, 180)[round(side * (open_(40 * (0.37 - 0.055 * k) / 0.416) * 2.5 + 8)) % 180])
            ellipsoid(edge, q, X * 0.0095, Y * 0.0060, Z * 0.0095, 0, 10, 6)
        p.add(edge, gold, weights.trunk_weights)
    p.trunk(gold, 0.975, 1.012, 0.024, 4, "belt")
    shoulder = kit2.MB("epaulette")
    top = body.ARM[1] + Vector((0.004, 0.0, 0.050))
    ellipsoid(shoulder, top, Vector((0.052, 0, -0.012)), Y * 0.044, Vector((0.004, 0, 0.012)), 0, 20, 8)
    for k in range(11):
        a = math.radians(-100 + 20 * k)
        q = top + Vector((0.048 * math.cos(a), 0.042 * math.sin(a), -0.012))
        ellipsoid(shoulder, q + Vector((0.004 * math.cos(a), 0, -0.018)), X * 0.0072, Y * 0.0072, Z * 0.024, 0, 8, 6)
    p.add(shoulder, gold, "shoulder.L", both=True)
    knot = kit2.MB("cravat")
    root = Vector(body.torso_ring(1.325, 0.022, 180)[0])
    for k, (w, z) in enumerate(((0.026, 0.0), (0.030, -0.030), (0.034, -0.062))):
        ellipsoid(knot, root + Vector((0, -0.003 + 0.002 * k, z)), X * w, Y * 0.012, Z * 0.022, 0, 16, 8)
    p.add(knot, linen, "chest")
    p.trousers(white, 0.26, 0.010)
    p.boots(boot, cuff, 0.42)
    del linen_
    p.add(people.study("man_head").cap_mesh(), fair, "head")
    fitbody.drape_on_shoulders()
    p.add(people.study("man_head").hair_mesh(), fair, "head")
    H = people.study("man_head").H
    queue, bow = kit2.MB("queue"), kit2.MB("queue-bow")
    root = H(180, 0.080, 0.014)[0]
    for i in range(5):
        a = 2 * math.pi * i / 5
        out = Vector((0.012 * math.cos(a), 0.010 * math.sin(a), 0))
        pts = [root + out * 0.4, root + out + Vector((0, 0.026, -0.030)), root + out * 1.3 + Vector((0, 0.036, -0.090)),
            root + out * 0.6 + Vector((0, 0.030, -0.165))]
        hair.lock(queue, [(q, Vector((math.cos(a) * 0.4, 1, 0.1)).normalized()) for q in pts], 0.030, 0.014, rings=20, taper=0.5, root=0.3)
    ellipsoid(bow, root + Vector((0, 0.022, -0.022)), X * 0.020, Y * 0.018, Z * 0.011, 0, 14, 8)
    for q in (-1, 1):
        ellipsoid(bow, root + Vector((q * 0.026, 0.028, -0.022)), Vector((0.022, 0, q * 0.006)), Y * 0.008, Z * 0.014, 0, 12, 7)
    p.add(queue, fair, hair.falls(1.37, 1.27))
    p.add(bow, felt, "head")
    p.add(hair.moustache(0.78, 0.013), fair, "head")
    p.add(hair.brows(), fair, "head")
    study = people.study("man_head")
    hat, crown = tricorn(), study.CH + study.HH * study.K
    tip = Matrix.Rotation(math.radians(4), 3, "X")
    hat.v = [tuple(tip @ (Vector(v) * 1.20) + Vector((0, 0.008, crown - 0.006))) for v in hat.v]
    p.add(hat, [felt, gold], "head")
    eye, way = emporium.eyepiece("day")
    flat_way = Vector((way.x, way.y, 0)).normalized()
    side = Vector((-flat_way.y, flat_way.x, 0))                                                   # his left: away from us
    at = Vector((eye.x, eye.y, 0)) - flat_way * 0.25 + side * 0.036
    him = Actor(p, at, math.degrees(math.atan2(way.x, -way.y)))
    him.body(hips=(0, 0, 0), hip=(4, 0, 0), trunk=(11, -10, 0), chest=(6, -8, 0), collar_L=(18, 18), collar_R=(2, -8))
    him.bring("R", eye - way * 0.012, eye + way * 3.0)
    him.grip("L", eye + way * 0.24 + Vector((0, 0, -0.012)), side * 0.6 - Z, side * -0.5 + Z * 0.8 + flat_way * 0.3, way)
    hip = him.matrix @ Vector((-0.205, -0.050, 1.075))
    him.hand("R", hip, side * -0.9 - flat_way * 0.45, flat_way * 0.75 + side * 0.35 - Z * 0.35, side * 0.55 - Z * 0.6 + flat_way * -0.2)
    him.put(room, "captain")


def watching(room):
    """By day the merchant leans on the counter and lets the captain look, one hand open toward the glass."""
    p = merchant()
    him = Actor(p, (-0.62, 8.06, 0), -26)
    him.body(hips=(0, 0, 0), hip=(3, 0, 2), trunk=(9, -2, 2), chest=(4, -2, 0), collar_L=(10, 8), collar_R=(4, 10))
    him.hand("L", (-0.30, 7.50, 1.022), (0.8, 0.4, 0.2), (-0.35, -0.93, 0.0), (0.05, 0.0, -1.0))
    him.hand("R", (-1.08, 7.50, 1.335), (-0.6, 0.5, -0.8), (-0.88, -0.35, 0.10), (-0.10, -0.35, 0.93))
    him.look((-1.95, 6.80, 1.50), -4)
    him.put(room, "merchant")


def carrying(room):
    """By day the porter brings crates in: one on his shoulder, one under his arm, and those he has set down already."""
    p = porter()
    him = Actor(p, (0.98, 6.32, 0), -30)
    turn_ = him.matrix.to_3x3()
    him.body(hips=(0, 0, -0.016), hip=(1, 0, 0), trunk=(5, 4, -7), chest=(2, 3, -4), collar_L=(16, 6), collar_R=(-4, 4))
    box = him.matrix @ Vector((0.215, 0.010, 1.545))                                        # the shoulder's crate: its middle
    him.hand("L", box + turn_ @ Vector((0.176, -0.100, 0.000)), turn_ @ Vector((0.9, -0.5, -0.5)), turn_ @ Vector((-0.45, -0.10, 0.88)),
        turn_ @ Vector((-0.95, 0.15, -0.20)))
    low = him.matrix @ Vector((-0.330, -0.030, 1.010))                                      # the arm's: its middle
    him.hand("R", low + turn_ @ Vector((-0.110, -0.110, -0.105)), turn_ @ Vector((-0.8, 0.7, -0.2)), turn_ @ Vector((0.55, -0.55, -0.30)),
        turn_ @ Vector((0.45, 0.10, 0.88)))
    him.foot("L", him.matrix @ Vector((0.10, -0.24, 0.112)), turn_ @ Vector((0.2, -1, 0)), 10, -8)
    him.foot("R", him.matrix @ Vector((-0.10, 0.20, 0.135)), turn_ @ Vector((-0.2, -1, 0)), -8, 26)
    him.look((-0.30, 5.6, 1.30), -5)
    him.put(room, "porter")
    yaw = him.matrix.to_euler().z * 57.29578
    room.put(wares.crate_box(0.31, 0.46, 0.25, 3, None), place(box.x, box.y, box.z - 0.125, turn=yaw, tip=3, roll=-8))
    room.put(wares.crate_box(0.24, 0.42, 0.22, 5, None), place(low.x, low.y, low.z - 0.11, turn=yaw, roll=-6))
    emporium.crates(room, "day")


def writing(room):
    """By night the merchant sits up over his ledger, a goose quill in his hand, by the last candle."""
    p = merchant("open", "grip")
    him = Actor(p, (-0.86, 8.02, 0), -6)
    him.body(hips=(0, 0, 0), hip=(4, 0, 0), trunk=(14, 0, 0), chest=(7, 0, 0), collar_L=(12, 14), collar_R=(6, 16))
    nib = Vector((-0.965, 7.200, emporium.HIGH + 0.050))
    him.hand("R", nib + Vector((-0.050, 0.110, 0.060)), (-0.9, 0.3, -0.3), (0.25, -0.85, -0.38), (0.55, 0.25, -0.75))
    him.hand("L", (-0.60, 7.38, emporium.HIGH + 0.060), (0.9, 0.3, -0.1), (-0.72, -0.62, -0.10), (0.05, -0.12, -0.98))
    him.look(nib + Vector((0.03, 0, 0)), -4)
    him.put(room, "merchant")
    held = him.held("R").translation
    way = (held - nib).normalized() + Vector((0.10, 0.10, 0.35))
    quill(room, nib, nib + way.normalized() * 0.40)


def quill(room, nib, end):
    """A goose quill from its nib to its end, its vane curved."""
    s = Shape("quill", 1)
    white, shaft = add("quill", "#fbf6ea", "#b3a9bf", figure=0.6), add("quill-shaft", "#e9d3a0", "#a58560")
    way = (end - nib).normalized()
    side = way.cross(Vector((0, -1, 0))).normalized()
    bow = lambda t: nib.lerp(end, t) + side * 0.050 * math.sin(math.pi * t) * t                                                        # noqa: E731
    tube(s, [bow(k / 10) for k in range(11)], lambda t: 0.0038 * (1 - 0.6 * t), 7, shaft, 20, tint=0.0)
    n = 22
    for q in (1, -1):
        s.part(0.0, smooth=True)
        rows = []
        for k in range(n + 1):
            t = 0.36 + 0.64 * k / n
            wide = (0.034 if q > 0 else 0.022) * math.sin(math.pi * min(1, (k / n) * 0.86 + 0.14)) ** 0.7
            wide *= 0.72 if k % 7 == 5 else 1.0                                              # where the barbs have parted
            rows.append(s.add([bow(t), bow(t) + side * q * wide - way * wide * 0.8 + Vector((0, 0.004, 0))]))
        for a, b in zip(rows, rows[1:]):
            s.bridge(a, b, white, closed=False)
    room.put(s)


def asleep_on_the_crates(room):
    """By night the boy has lain down on the crates, knees drawn up, his head on a sack, a rug over him."""
    p = boy("shopboy-asleep", "open", "open")
    x0, y, top = emporium.crates(room, "night")
    half = 0.150                                                                              # half his shoulders' width: he lies on his right side
    him = Actor(p, (0, 0, 0), 0)
    him.matrix = Matrix.Translation((x0 + 1.52, y + 0.05, top + half + 0.004)) @ Matrix.Rotation(math.radians(-90), 4, "Y")
    him.to = him.matrix.inverted()
    him.flat = him.to.to_3x3()
    him.body(hips=(0, 0, 0), hip=(4, 0, 2), trunk=(16, 0, 4), chest=(12, 0, 4), collar_L=(4, 18), collar_R=(2, 26))
    him.given |= {"hand.R": ((-0.105, -0.235, 1.165), (-0.35, -0.7, -1.0), (0.10, 0.45, 0.88), (0.85, 0.40, -0.20)),
        "hand.L": ((-0.060, -0.320, 0.950), (0.8, -0.2, -0.6), (-0.55, -0.70, 0.35), (-0.80, 0.50, -0.20)),
        "foot.L": ((0.030, 0.040, 0.345), (0.10, -1, 0), 6), "foot.R": ((-0.060, 0.100, 0.310), (-0.05, -1, 0), -6)}
    him.face(14, 4, 7)
    him.put(room, "shopboy")
    s = Shape("pillow-sack", 3)                                                               # his pillow
    linen = add("pillow-sack", "#dcc49a", "#94785f")
    c = him.matrix @ (him.bones["head"][2] * p.size + Vector((-0.115, 0.0, 0.110)))
    s.part(0.0, smooth=True)
    ellipsoid(s, Vector((c.x - 0.02, c.y, top + 0.045)), Vector((0.21, 0.0, 0.0)), Y * 0.17, Z * 0.052, linen, 30, 14)
    room.put(s)
    rug(room, x0, y, top, him)


def rug(room, x0, y0, top, him):
    """A striped rug laid over a sleeper from his waist to his feet: it follows what lies under it and hangs over the crates' edge."""
    a, b = x0 + 0.58, x0 + 1.32
    red, pale = add("night-rug", "#b8483f", "#6a2838"), add("night-rug-pale", "#ecd9ae", "#a08a86")
    cols, rows, grid = 56, 58, []
    for j in range(rows + 1):
        y = y0 + 0.250 - 0.62 * j / rows
        edge = max(0.0, (y0 - 0.272) - y)                                                     # beyond the crates' edge: down
        grid.append([Vector((a + (b - a) * i / cols, y if edge == 0 else y0 - 0.288 - 0.06 * edge - 0.010 * math.sin(i / 3.4),
            top + 0.010 - 1.9 * edge)) for i in range(cols + 1)])
    settle(grid, Ground(him.points("spine", "hips", "thigh", "shin", "foot")), 0.012, 0.035, 8, lambda p: p.z > top)
    s = Shape("night-rug", 1)
    s.part(0.0, smooth=True)
    ids = [s.add(row) for row in grid]
    for j, (p_, q) in enumerate(zip(ids, ids[1:])):
        for i in range(cols):
            s.face([p_[i], q[i], q[i + 1], p_[i + 1]], pale if i % 9 == 4 or j >= rows - 2 or i in (0, cols - 1) else red)
    room.put(s)


def build(room, hour):
    """At dusk (the scene the user kept) the merchant shows a wizard a well of gravity; by day a captain tries the spyglass and the porter
    brings crates in; by night the merchant writes in his ledger and the boy sleeps on the crates."""
    if hour == "dusk":
        showing(room)
        wizard(room)
        climbing(room)
        with_parcels(room)
    elif hour == "day":
        watching(room)
        captain(room)
        carrying(room)
    else:
        writing(room)
        asleep_on_the_crates(room)
