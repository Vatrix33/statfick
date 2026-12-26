# Who is at the Tailor's (GM6 step C2). In the old picture there was only the tailor, with his moustache, his glasses and his tape: he is here,
# pinning a sleeve. On the stool before him stands a swordswoman in a gown half made, in her own boots, her sword and cloak on the chair; and
# on the cutters' table sits the apprentice, legs crossed as tailors sit, a crimson cloak over his knees and the thread drawn out high.
import math

from mathutils import Matrix, Vector

import body
import fitbody
import hair
import kit
import people
import tailor
from kit import Shape, X, Y, Z, ellipsoid, kit2, oval, place, smoothstep, spline_path, sweep, tube
from people import SLEEVE, Person, Pose, body_folds, skirt_folds
from tones import M, add

weights = people.skeleton


def tape_round(p, mat):
    """A measuring tape round the neck, its two ends down the breast, small marks on it."""
    made = kit2.MB("tape")
    line = [Vector((0.105, -0.128, 1.06)), Vector((0.098, -0.142, 1.20)), Vector((0.072, -0.092, 1.340)), Vector((0.052, 0.0, 1.385)),
        Vector((0.0, 0.052, 1.385)), Vector((-0.052, 0.0, 1.385)), Vector((-0.072, -0.092, 1.340)), Vector((-0.100, -0.142, 1.20)),
        Vector((-0.112, -0.132, 0.99))]
    path, _ = spline_path(line, 60)
    away = [(q - Vector((q.x * 0.4, 0.01, min(q.z, 1.24)))).normalized() for q in path]
    sweep(made, path, away, lambda i: oval(0.0025, 0.0125, 8))
    p.add(made, mat, "chest")


def tailor_(room):
    """Slim, white-haired, in a plum waistcoat and white sleeves; glasses, a moustache, the tape round his neck, a pincushion on his wrist."""
    p = Person("man", "slender", ("#f1c9a8", "#c07f69", "#dda58f"), "tailor", 1.0)
    shirt, shirt_ = p.cloth("tailor-shirt", "#f8f1e2", "#b7a8b6")
    vest, vest_ = p.cloth("tailor-vest", "#7d4a78", "#472a52")
    satin = add("tailor-satin", "#a6709a", "#64406c", figure=1.0)
    gold = add("tailor-gold", "#e2b64e", "#9a6b36", figure=1.0)
    trousers, trousers_ = p.cloth("tailor-trousers", "#6c6676", "#3d394e")
    shoe = add("tailor-shoe", "#4a3436", "#2a2028", figure=1.0)
    white = add("tailor-hair", "#ece6e4", "#a99fb6", figure=1.0)
    wire = add("wire", "#e2b64e", "#9a6b36", figure=1.0)
    p.arms(right="point")
    p.trunk(shirt, 0.96, 1.356, 0.009, 34)
    p.trunk(shirt, 1.345, 1.372, 0.014, 4)
    sleeve = p.along_arm(shirt, 0.0, 0.90, 0.013, lambda t: 0.014 * math.sin(math.pi * min(1, t * 1.1)) ** 0.8, closed=True, crumple=0.0065)
    p.creases(sleeve, sleeve.round, SLEEVE, shirt_, both=True)
    p.along_arm(satin, 0.42, 0.45, 0.029)
    p.along_arm(shirt, 0.885, 0.945, 0.010, lambda t: 0.002 * math.sin(math.pi * t))
    coat = body.torso_shell("vest", 0.945, 1.335, 0.017, 36, count=72)
    cut = {i for i in range(len(coat.f)) if (i % 72) in (0, 71) and i // 72 > 26 or ((i % 72) in (1, 2, 3, 68, 69, 70) and i // 72 > 30)}
    coat.m = [m for i, m in enumerate(coat.m) if i not in cut]
    coat.f = [f for i, f in enumerate(coat.f) if i not in cut]
    p.add(coat, vest, weights.trunk_weights)
    p.creases(coat, 72, body_folds(0.14, 1.0, 0.010), vest_)
    for k in range(5):
        button = kit2.MB("button")
        ellipsoid(button, Vector(body.torso_ring(1.000 + 0.052 * k, 0.019, 180)[1]), X * 0.0075, Y * 0.004, Z * 0.0075, 0, 10, 6)
        p.add(button, gold, weights.trunk_weights)
    p.trousers(trousers, 0.09, 0.012)
    p.boots(shoe, shoe, 0.13)
    # A cravat.
    knot = kit2.MB("cravat")
    root = Vector(body.torso_ring(1.330, 0.020, 180)[0])
    ellipsoid(knot, root, X * 0.017, Y * 0.013, Z * 0.013, 0, 14, 8)
    for s_ in (1, -1):
        ellipsoid(knot, root + Vector((s_ * 0.030, -0.002, 0.002)), X * 0.022, Y * 0.010, Z * 0.015, 0, 14, 8)
    p.add(knot, satin, "chest")
    p.add(hair.wreath(), white, "head")
    study = people.study("man_head")
    p.add(hair.moustache(1.15, 0.012), white, "head")
    p.add(hair.brows(), white, "head")
    p.add(people.spectacles(p.head, 0.0165, 0.0345, 1.4810), wire, "head")
    del study
    tape_round(p, add("tape", "#f4d873", "#ab8443"))
    at = Vector((0.10, 6.36, 0))
    room_matrix = Matrix.Translation(at) @ Matrix.Rotation(math.radians(-64), 4, "Z")
    to = room_matrix.inverted()
    flat = to.to_3x3()
    cuff = Vector((-0.245, 6.20, 1.452))
    pose = Pose(hips=(0.0, 0.0, -0.006), hip=(3, 0, 0), trunk=(9, -4, 0), chest=(4, -4, 0), head=(6, -6, 4),
                **{"collar.R": (10, 14), "collar.L": (8, 14),
                   "hand.R": (to @ (cuff + Vector((0.100, 0.10, -0.005))), flat @ Vector((0.3, 0.9, -0.5)), flat @ Vector((-0.92, -0.32, 0.10)),
                       flat @ Vector((-0.20, -0.30, -0.93))),
                   "hand.L": (to @ (cuff + Vector((0.075, -0.115, -0.115))), flat @ Vector((0.4, -0.7, -0.8)), flat @ Vector((-0.86, 0.36, 0.34)),
                       flat @ Vector((-0.25, 0.10, 0.96))),
                   "foot.L": ((0.10, -0.10, 0.098), (0.2, -1, 0), 14), "foot.R": ((-0.10, 0.12, 0.098), (-0.3, -1, 0), -16)})
    p.put(room, pose, room_matrix, "tailor")


def fitted(room):
    """Tall and brown, her black hair tied back; a rose gown with its left sleeve only basted on in white, and under its hem her old boots."""
    p = Person("woman", "average", ("#b97a57", "#784637", "#98604a"), "fitted", 1.0)
    gown, gown_ = p.cloth("fitted-gown", "#e0697c", "#8f3658")
    linen, linen_ = p.cloth("fitted-linen", "#fbf4e6", "#bcaab8")
    gold = add("fitted-gold", "#efc75c", "#a8783c", figure=1.0)
    boots, cuff = add("fitted-boots", "#6d4635", "#3f2829", figure=1.0), add("fitted-cuffs", "#8f5f40", "#553736", figure=1.0)
    black = add("fitted-hair", "#3f3347", "#211a2e", figure=1.0)
    p.arms(left="open", right="open")
    chest = p.trunk(gown, 0.965, 1.262, 0.010, 30, "bodice")
    p.creases(chest, 72, body_folds(0.12, 1.0, 0.010), gown_)
    p.trunk(gold, 1.252, 1.268, 0.013, 3, "edge")
    right = p.along_arm(gown, 0.075, 0.62, 0.012, lambda t: 0.034 * math.sin(math.pi * min(1, t * 1.02)) ** 0.9, both=False, crumple=0.007)
    # `along_arm` makes her left one; the right is its mirror, of the gown's cloth
    left = right
    right = kit2.MB("sleeve-right")
    mirrored = left.mirrored()
    right.v, right.f, right.m, right.w = mirrored.v, mirrored.f, mirrored.m, mirrored.w
    right.round = left.round
    p.add(right, gown, None)
    p.pieces = [(mb, [linen] if mb is left else mats) for mb, mats in p.pieces]
    p.creases(left, left.round, SLEEVE[:3], linen_)
    p.creases(right, right.round, SLEEVE[:3], gown_)
    p.boots(boots, cuff, 0.36)
    skirt = p.hang(gown, 1.000, 0.24, lambda t: 0.006 + 0.215 * t ** 0.72, folds=11, depth=0.030, rows=32, edge=gold, count=121)
    p.creases(skirt, 121, skirt_folds(11, 0.022), gown_)
    # Basting: white stitches down the front of the skirt and round the unfinished seam.
    for v in (0.045, 0.955):
        p.creases(skirt, 121, [([(0.05 + 0.075 * k, v), (0.05 + 0.075 * k + 0.034, v)], 0.0065, 0.5) for k in range(12)], ("#fffaf0", "#fffaf0"),
            out=0.004)
    p.trunk(gold, 0.985, 1.010, 0.020, 4, "belt")
    p.add(people.woman_head.cap_mesh(), black, "head")
    locks, ribbon = hair.tied(1)
    p.add(locks, black, hair.falls(1.37, 1.27))
    p.add(ribbon, gold, "head")
    room_matrix = Matrix.Translation(tailor.STOOL + Z * tailor.STEP) @ Matrix.Rotation(math.radians(10), 4, "Z")
    pose = Pose(hips=(-0.012, 0.0, -0.004), hip=(0, 0, 1), trunk=(-1, 2, -2), chest=(0, 2, 0), head=(3, 26, 6),
                **{"collar.L": (6, 2), "collar.R": (2, -4),
                   "hand.L": ((0.505, -0.130, 1.215), (0.1, 0.8, -0.8), (0.97, -0.14, 0.16), (0.10, -0.25, -0.96)),
                   "hand.R": ((-0.430, -0.150, 1.015), (-0.3, 0.6, -0.8), (-0.80, -0.35, 0.36), (0.25, -0.20, -0.94)),
                   "foot.L": ((0.085, -0.02, 0.098), (0.15, -1, 0), 12), "foot.R": ((-0.085, 0.0, 0.098), (-0.15, -1, 0), -12)})
    p.put(room, pose, room_matrix, "fitted")


def stitcher(room):
    """The apprentice on the table."""
    p = Person("man", "slender", ("#fbdcc4", "#d68f7c", "#eab09e"), "stitcher", 0.90, 1.10, 1.08)
    shirt, shirt_ = p.cloth("stitcher-shirt", "#f3ead4", "#b1a2aa")
    vest, vest_ = p.cloth("stitcher-vest", "#4b8f86", "#2b5561")
    trousers = add("stitcher-trousers", "#8c6f56", "#533f42", figure=1.0)
    sock = add("stitcher-sock", "#d9a545", "#8c5f38", figure=1.0)
    brown = add("stitcher-hair", "#a05c38", "#5a2f30", figure=1.0)
    p.arms()
    p.trunk(shirt, 0.96, 1.350, 0.010, 34)
    p.trunk(shirt, 1.340, 1.362, 0.016, 4)
    sleeve = p.along_arm(shirt, 0.0, 0.56, 0.015, lambda t: 0.016 * math.sin(math.pi * min(1, t * 1.05)) ** 0.8, closed=True, crumple=0.007)
    p.creases(sleeve, sleeve.round, SLEEVE[:2] + SLEEVE[3:], shirt_, both=True)
    p.along_arm(shirt, 0.53, 0.595, 0.022, lambda t: 0.005 * math.sin(math.pi * t))
    coat = body.torso_shell("vest", 0.955, 1.325, 0.017, 34, count=72)
    cut = {i for i in range(len(coat.f)) if (i % 72) in (0, 71) or ((i % 72) in (1, 2, 69, 70) and i // 72 > 22)}
    coat.m = [m for i, m in enumerate(coat.m) if i not in cut]
    coat.f = [f for i, f in enumerate(coat.f) if i not in cut]
    p.add(coat, vest, weights.trunk_weights)
    p.creases(coat, 72, body_folds(0.16, 1.0, 0.010), vest_)
    p.trousers(trousers, 0.12, 0.014)
    p.boots(sock, sock, 0.14)
    study = people.study("man_head")
    p.add(study.cap_mesh(), brown, "head")
    p.add(study.hair_mesh(), brown, "head")
    seat = tailor.TOP + 0.03
    at = Vector((0.98, 5.36, 0))
    room_matrix = Matrix.Translation(at) @ Matrix.Rotation(math.radians(-22), 4, "Z")
    to = room_matrix.inverted()
    flat = to.to_3x3()
    down = p.joints["pelvis"].z * p.size - seat - 0.075
    needle = Vector((1.255, 5.04, 1.475))
    seam = Vector((0.86, 4.98, 0.985))
    pose = Pose(hips=(0.0, 0.02, -down), hip=(-6, 0, 0), trunk=(17, 0, 0), chest=(7, 2, 0), head=(9, 8, 3),
                **{"collar.L": (14, 10), "collar.R": (0, 12),
                   "hand.L": (to @ needle, flat @ Vector((0.9, 0.2, -0.7)), flat @ Vector((-0.25, -0.30, 0.90)),
                       flat @ Vector((-0.85, -0.25, -0.35))),
                   "hand.R": (to @ (seam + Vector((-0.02, 0.05, 0.03))), flat @ Vector((-0.8, 0.2, -0.5)), flat @ Vector((0.62, -0.62, -0.30)),
                       flat @ Vector((0.35, 0.25, -0.88))),
                   "foot.L": ((-0.135, -0.250, seat + 0.045), (0.95, -0.35, 0.10), -40), "foot.R": ((0.120, -0.330, seat + 0.030),
                       (-0.95, -0.35, 0.10), 40)})
    bones = p.put(room, pose, room_matrix, "stitcher")
    pinch = (room_matrix @ p.held(bones, "L")).translation
    # The cloak over his knees and the table's edge, crimson with a pale edge.
    s = Shape("lap-cloak", 1)
    red, rim = add("lap-red", "#c22f45", "#6f1a38"), add("lap-rim", "#f6e6c4", "#b69c9c")
    rows, cols = 40, 44
    front = tailor.TABLE.y - 0.700                                       # just before the table's edge and the cloth that hangs there
    grid = []
    for j in range(rows + 1):
        t = j / rows
        row = []
        for i in range(cols + 1):
            u = i / cols * 2 - 1
            wide = 0.42 + 0.12 * t
            x = 0.99 + u * wide + 0.03 * math.sin(3 * t + u)
            if t < 0.55:                                                  # from his lap to the edge
                q = t / 0.55
                y = 5.24 + (front - 5.24) * q
                lap = 0.185 * math.exp(-((abs(u) - 0.52) / 0.34) ** 2) * (1 - q ** 1.6) + 0.060 * (1 - q)
                z = tailor.TOP + 0.028 + lap + 0.012 * math.sin(6 * u + 5 * q) * (0.3 + q)
            else:                                                         # over it and down
                q = (t - 0.55) / 0.45
                y = front - 0.095 * math.sin(math.pi * min(1, q * 2.4) / 2) - (0.022 + 0.030 * q) * math.cos(8.5 * u + 0.5)
                z = tailor.TOP + 0.022 - 0.52 * q ** 1.05 * (1 - 0.10 * math.cos(2 * u)) + 0.012 * math.sin(6 * u + 5) * (1 - q)
            row.append(Vector((x, y, z)))
        grid.append(row)
    s.part(0.0, smooth=True)
    ids = [s.add(r) for r in grid]
    for j, (a, b) in enumerate(zip(ids, ids[1:])):
        for i in range(cols):
            edge = i < 2 or i >= cols - 2 or j >= rows - 2
            s.face([a[i], b[i], b[i + 1], a[i + 1]], rim if edge else red)
    room.put(s)
    # Needle and thread, drawn out.
    s = Shape("needle", 1)
    tip = pinch + Vector((-0.045, -0.015, 0.030))
    tube(s, [pinch + Vector((0.012, 0.0, -0.012)), tip], 0.0026, 6, M.steel, 2, tint=0.0)
    thread = add("sewing-thread", "#fff6dc", "#cdb9a0")
    tube(s, [pinch, pinch.lerp(seam, 0.5) + Vector((0.02, -0.01, -0.035)), seam + Vector((0.03, -0.03, -0.02))], 0.0024, 5, thread, 24, tint=0.0)
    room.put(s)


def build(room, hour):
    tailor_(room)
    fitted(room)
    stitcher(room)
