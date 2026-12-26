# Who is at the Tailor's (GM6 step C2). In the old picture there was only the tailor, with his moustache, his glasses and his tape: he is here,
# pinning a sleeve. On the stool before him stands a swordswoman in a gown half made, in her own boots, her sword and cloak on the chair; and
# on the cutters' table sits the apprentice, legs crossed as tailors sit, a crimson cloak over his knees and the thread drawn out high.
import bisect
import math

from mathutils import Matrix, Vector

import body
import fitbody
import hair
import kit
import people
import tailor
from acting import Actor, Ground, LowHead, settle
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


def tailor_(left="grip", right="grip"):
    """The master: slim, white-haired, in a plum waistcoat and white sleeves; glasses, a moustache, the tape round his neck."""
    p = Person("man", "slender", ("#f1c9a8", "#c07f69", "#dda58f"), "tailor", 1.0)
    shirt, shirt_ = p.cloth("tailor-shirt", "#f8f1e2", "#b7a8b6")
    vest, vest_ = p.cloth("tailor-vest", "#7d4a78", "#472a52")
    satin = add("tailor-satin", "#a6709a", "#64406c", figure=1.0)
    gold = add("tailor-gold", "#e2b64e", "#9a6b36", figure=1.0)
    trousers, trousers_ = p.cloth("tailor-trousers", "#6c6676", "#3d394e")
    shoe = add("tailor-shoe", "#4a3436", "#2a2028", figure=1.0)
    white = add("tailor-hair", "#ece6e4", "#a99fb6", figure=1.0)
    wire = add("wire", "#e2b64e", "#9a6b36", figure=1.0)
    p.arms(left, right)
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
    return p


def pinning(room):
    """By day the master pins the customer's sleeve."""
    p = tailor_(right="point")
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


def gown(p, second):
    """The rose gown on a person or a form being dressed; `second` its left sleeve's cloth and the folds' tones (white linen while it is only
    basted on)."""
    rose, rose_ = p.cloth("fitted-gown", "#e0697c", "#8f3658")
    gold = add("fitted-gold", "#efc75c", "#a8783c", figure=1.0)
    linen, linen_ = second or (rose, rose_)
    chest = p.trunk(rose, 0.965, 1.262, 0.010, 30, "bodice")
    p.creases(chest, 72, body_folds(0.12, 1.0, 0.010), rose_)
    p.trunk(gold, 1.252, 1.268, 0.013, 3, "edge")
    left = p.along_arm(linen, 0.075, 0.62, 0.012, lambda t: 0.034 * math.sin(math.pi * min(1, t * 1.02)) ** 0.9, both=False, crumple=0.007)
    # `along_arm` makes the left one; the right is its mirror, of the gown's cloth
    right = kit2.MB("sleeve-right")
    mirrored = left.mirrored()
    right.v, right.f, right.m, right.w = mirrored.v, mirrored.f, mirrored.m, mirrored.w
    right.round = left.round
    p.add(right, rose, None)
    p.creases(left, left.round, SLEEVE[:3], linen_)
    p.creases(right, right.round, SLEEVE[:3], rose_)
    skirt = p.hang(rose, 1.000, 0.24, lambda t: 0.006 + 0.215 * t ** 0.72, folds=11, depth=0.030, rows=32, edge=gold, count=121)
    p.creases(skirt, 121, skirt_folds(11, 0.022), rose_)
    if second:                                                       # basting: white stitches down the front of the skirt
        for v in (0.045, 0.955):
            p.creases(skirt, 121, [([(0.05 + 0.075 * k, v), (0.05 + 0.075 * k + 0.034, v)], 0.0065, 0.5) for k in range(12)],
                ("#fffaf0", "#fffaf0"), out=0.004)
    p.trunk(gold, 0.985, 1.010, 0.020, 4, "belt")
    return gold


def fitted(room):
    """Tall and brown, her black hair tied back; a rose gown with its left sleeve only basted on in white, and under its hem her old boots."""
    p = Person("woman", "average", ("#b97a57", "#784637", "#98604a"), "fitted", 1.0)
    boots, cuff = add("fitted-boots", "#6d4635", "#3f2829", figure=1.0), add("fitted-cuffs", "#8f5f40", "#553736", figure=1.0)
    black = add("fitted-hair", "#3f3347", "#211a2e", figure=1.0)
    p.arms(left="open", right="open")
    breast = body.torso_shell("breast", 1.200, 1.360, 0.0, 20, caps=True, count=72)
    breast.quiet = True                                                              # one skin with neck and arms: no line where they meet
    p.add(breast, p.skin, weights.trunk_weights)
    slope = kit2.MB("slope")                                                     # from the neck to the shoulder, where the raised arm left a notch
    ellipsoid(slope, Vector((0.084, 0.014, 1.317)), Vector((0.048, 0, -0.012)), Y * 0.030, Vector((0.006, 0, 0.029)), 0, 22, 12)
    slope.quiet = True
    p.add(slope, p.skin, "shoulder.L", both=True)
    gold = gown(p, p.cloth("fitted-linen", "#fbf4e6", "#bcaab8"))
    p.boots(boots, cuff, 0.36)
    p.add(people.woman_head.cap_mesh(), black, "head")
    locks, ribbon = hair.tied(1)
    p.add(locks, black, hair.falls(1.37, 1.27))
    p.add(ribbon, gold, "head")
    room_matrix = Matrix.Translation(tailor.STOOL + Z * tailor.STEP) @ Matrix.Rotation(math.radians(10), 4, "Z")
    pose = LowHead(0.020, hips=(-0.012, 0.0, -0.004), hip=(0, 0, 1), trunk=(-1, 2, -2), chest=(0, 2, 0), head=(3, 26, 6),
                **{"collar.L": (6, 2), "collar.R": (2, -4),
                   "hand.L": ((0.505, -0.130, 1.215), (0.1, 0.8, -0.8), (0.97, -0.14, 0.16), (0.10, -0.25, -0.96)),
                   "hand.R": ((-0.430, -0.150, 1.015), (-0.3, 0.6, -0.8), (-0.80, -0.35, 0.36), (0.25, -0.20, -0.94)),
                   "foot.L": ((0.085, -0.02, 0.098), (0.15, -1, 0), 12), "foot.R": ((-0.085, 0.0, 0.098), (-0.15, -1, 0), -12)})
    p.put(room, pose, room_matrix, "fitted")


def stitcher(face="stitcher", left="grip", right="grip"):
    """The apprentice: sixteen, brown hair that stands up, a teal waistcoat, his sleeves rolled."""
    p = Person("man", "slender", ("#fbdcc4", "#d68f7c", "#eab09e"), face, 0.90, 1.10, 1.08)
    shirt, shirt_ = p.cloth("stitcher-shirt", "#f3ead4", "#b1a2aa")
    vest, vest_ = p.cloth("stitcher-vest", "#4b8f86", "#2b5561")
    trousers = add("stitcher-trousers", "#8c6f56", "#533f42", figure=1.0)
    sock = add("stitcher-sock", "#d9a545", "#8c5f38", figure=1.0)
    brown = add("stitcher-hair", "#a05c38", "#5a2f30", figure=1.0)
    p.arms(left, right)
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
    return p


def sewing(room):
    """By day the apprentice sits on the table and sews the crimson cloak."""
    p = stitcher()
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


def on_form(room):
    """At dusk and by night the rose gown, finished, stands on a form where she stood."""
    import clothes
    clothes.dress_form(room, place(tailor.STOOL.x, tailor.STOOL.y, tailor.STEP, turn=10), add("form-white", "#f7eddc", "#b9a5ae", figure=1.0),
        "form-rose", lambda p: gown(p, None))


def cutting(room):
    """At dusk the master cuts cloth: he holds a length of saffron up by its corner, the great shears bite in from its edge."""
    p = tailor_()
    him = Actor(p, (0.80, 5.98, 0), 6)
    pinch, bite = Vector((1.235, 5.46, 1.470)), Vector((1.010, 5.375, 1.215))
    way = Vector((0.93, -0.05, -0.20)).normalized()                                  # the blades': into the cloth, a little down
    him.body(hips=(0, 0, 0), hip=(2, 0, 0), trunk=(7, 0, 2), chest=(3, 0, 0), collar_L=(14, 10), collar_R=(4, 16))
    flat = X.rotation_difference(way).to_matrix().to_4x4() @ Matrix.Rotation(math.radians(58), 4, "X")            # the plane the blades lie in
    him.grip("R", bite + Vector((-0.012, -0.030, 0.004)) + flat @ Vector((-0.118, -0.012, 0)), (-0.8, 0.3, -0.7), way, flat.to_3x3() @ Z)
    him.grip("L", pinch, (0.8, 0.3, -0.7), (0.10, -0.75, 0.55), (0.25, 0.30, 1.0))
    him.look(bite + way * 0.06, 3)
    him.put(room, "tailor")
    # The cloth: it hangs from the pinched corner in folds that widen, down before the bolt and onto the table.
    saffron, saffron_ = add("cut-cloth", "#efb53f", "#a8662f", figure=0.6), add("cut-cloth-back", "#d9973a", "#8f542c", figure=0.6)
    del saffron_
    s = Shape("cut-cloth", 1)
    s.part(0.0, smooth=True)
    rows, cols, grid = 44, 48, []
    for j in range(rows + 1):
        t = j / rows
        row = []
        for i in range(cols + 1):
            u = i / cols * 2 - 1
            fold = math.sin(9.5 * u + 0.8) * 0.030 * smoothstep(0.0, 0.35, t) + math.sin(23 * u) * 0.006 * (1 - t)
            if t < 0.78:                                                              # hanging
                q = t / 0.78
                wide = 0.020 + 0.235 * q ** 0.75
                x = pinch.x + 0.02 - 0.05 * q + u * wide
                y = pinch.y - 0.030 - 0.105 * q ** 0.8 - fold
                z = pinch.z + 0.035 * (1 - abs(u)) * (1 - q) - q * (pinch.z - tailor.TOP - 0.050) - 0.045 * abs(u) * q * (1 - q)
            else:                                                                     # lying before the bolt
                q = (t - 0.78) / 0.22
                x = pinch.x - 0.03 + u * (0.255 + 0.05 * q)
                y = pinch.y - 0.135 - 0.26 * q - fold * (1 - q)
                z = tailor.TOP + 0.050 - 0.018 * q + 0.012 * math.sin(7 * u + 4 * q) * (1 - 0.5 * q)
            row.append(Vector((x, y, z)))
        grid.append(row)
    ids = [s.add(r) for r in grid]
    slit, deep = min(range(rows), key=lambda j: abs(grid[j][4].z - bite.z)), 15
    for j, row in enumerate(grid):                                                    # the cut gapes: its upper lip lifted, its lower one sagging
        near = math.exp(-((j - slit - 0.5) / 5.0) ** 2)
        for i in range(deep):
            wide = near * (1 - i / deep)
            row[i] += Vector((-0.012 * wide, -0.006 * wide, 0.030 * wide)) if j <= slit else Vector((-0.030 * wide, -0.020 * wide, -0.034 * wide))
    for j, (a, b) in enumerate(zip(ids, ids[1:])):
        for i in range(cols):
            if j == slit and i < deep:
                continue
            s.face([a[i], b[i], b[i + 1], a[i + 1]], saffron)
    room.put(s)
    import clothes
    room.put(clothes.open_shears(0.34, 26), Matrix.Translation(bite + Vector((-0.012, -0.030, 0.004))) @ flat)


def sweeping(room):
    """At dusk the apprentice sweeps the day's cuttings together."""
    p = stitcher()
    top, foot = Vector((-1.36, 5.06, 1.50)), Vector((-0.70, 4.92, 0.015))
    stick = (top - foot).normalized()
    him = Actor(p, (-1.30, 5.42, 0), 22)
    him.body(hips=(0, 0, -0.02), hip=(3, 0, 0), trunk=(9, 6, -4), chest=(4, 4, 0), collar_L=(0, 14), collar_R=(4, 16))
    him.grip("R", foot + stick * 1.36, (-0.8, 0.5, -0.9), (0.45, -0.85, 0.15), stick, -1)
    him.grip("L", foot + stick * 1.02, (0.8, 0.5, -0.9), (-0.45, -0.85, 0.0), stick)
    him.foot("L", (-1.16, 5.32, 0.092), (0.4, -1, 0), 14).foot("R", (-1.42, 5.52, 0.092), (-0.3, -1, 0), -20, 8)
    him.look(foot + Vector((0.55, -0.75, 0.42)), 5)
    him.put(room, "stitcher")
    import clothes
    import wares
    long_ = 1.62
    room.put(wares.broom(long_, 4), Matrix.Translation(foot) @ Z.rotation_difference(stick).to_matrix().to_4x4())
    room.put(clothes.scraps(70, 5, 0.17), place(foot.x + 0.24, foot.y - 0.02, 0.005))


def shared_cloak(room, peak, under):
    """By night the crimson cloak lies over the master's knees and runs on over the bolt beside him, where the apprentice fell asleep on it;
    `peak`: where the master's hand holds the seam up to the light; `under`: the points of what lies under it."""
    s = Shape("shared-cloak", 1)
    red, rim = add("lap-red", "#c22f45", "#6f1a38"), add("lap-rim", "#f6e6c4", "#b69c9c")
    rows, cols = 52, 84
    front = tailor.TABLE.y - 0.700
    top = tailor.TOP
    # Two courses for its threads, from the back to the table's edge: across his lap, and over the crimson bolt and down before it. Then both hang
    # down over the edge, less and less far to the right, where the hem lies on the table.
    down = [(4.50, 0.030), (front, 0.028), (front - 0.062, -0.09), (front - 0.080, -0.30), (front - 0.090, -0.50)]
    lap = [(5.22, 0.080), (5.08, 0.075), (4.90, 0.050), (4.70, 0.032)]
    bolt = [(5.60, 0.250), (5.50, 0.310), (5.37, 0.325), (5.24, 0.270), (5.17, 0.120), (5.06, 0.034), (4.80, 0.030), (4.62, 0.029)]
    courses = []
    for line in (lap + down, bolt + down):
        path = spline_path([Vector((0, y, z)) for y, z in line], 400)[0]
        run = [0.0]
        for a, b in zip(path, path[1:]):
            run.append(run[-1] + (b - a).length)
        courses.append((path, run, next(r for p, r in zip(path, run) if p.y <= front)))
    grid = []
    for j in range(rows + 1):
        t = j / rows
        row = []
        for i in range(cols + 1):
            u = i / cols
            x = 0.13 + 1.80 * u + 0.025 * math.sin(3.5 * t + 5 * u)
            places, short = [], smoothstep(1.24, 1.60, 0.13 + 1.80 * u)
            for path, run, edge in courses:
                far = t * (edge + (run[-1] - edge) * (1 - short) - 0.10 * short)
                k = min(bisect.bisect_left(run, far), len(run) - 1)
                places.append(path[k])
            q = places[0].lerp(places[1], smoothstep(1.08, 1.36, x))
            y, z = q.y, q.z
            hanging = smoothstep(0.0, -0.10, z)
            y -= 0.026 * hanging * math.cos(26 * x) + 0.052 * (x - tailor.TABLE.x) * smoothstep(4.90, 4.50, y)      # the table stands a little askew
            z += (0.007 * math.sin(17 * x + 5 * t) + 0.013 * smoothstep(4.66, 4.46, q.y)) * (1 - hanging)
            row.append(Vector((x, y, top + z)))
        grid.append(row)
    settle(grid, Ground(under), 0.012, 0.040, 7, lambda p: p.z > top)
    for row in grid:
        for p in row:
            if p.y > 5.02:                                                          # it runs down smoothly off the crimson bolt beside the blue one
                p.z += (top + 0.040 - p.z) * smoothstep(0.80, 0.93, p.x) * (1 - smoothstep(0.91, 1.17, p.x + 0.10 * (p.y - 5.02)))
            far = math.hypot((p.x - peak.x) / 0.13, (p.y - peak.y - 0.02) / 0.12)
            if far < 2.5 and p.z > top:
                p.z = max(p.z, top + (peak.z - top + 0.012) * math.exp(-far ** 1.15 * 1.35) + 0.02)
    for _ in range(5):                                                                    # its edge beside the bolt without steps
        for row in grid:
            now = [p.z for p in row]
            for i in range(1, cols):
                if row[i].y > 5.02 and 0.92 < row[i].x < 1.34:
                    row[i].z = (now[i - 1] + 2 * now[i] + now[i + 1]) / 4
    for row in grid:
        for p in row:
            if p.y > 5.02:
                p.z += 0.008 * smoothstep(1.02, 1.12, p.x) * (1 - smoothstep(1.26, 1.38, p.x))
    s.part(0.0, smooth=True)
    ids = [s.add(r) for r in grid]
    for j, (a, b) in enumerate(zip(ids, ids[1:])):
        for i in range(cols):
            edge = i < 2 or i >= cols - 2 or j >= rows - 2
            s.face([a[i], b[i], b[i + 1], a[i + 1]], rim if edge else red)
    room.put(s)


def sewing_on(room):
    """By night the master sits on the table in the apprentice's place and sews the cloak on, his face near the candle."""
    p = tailor_()
    seat = tailor.TOP + 0.03
    him = Actor(p, (0.52, 5.30, 0), -20)
    down = p.joints["pelvis"].z * p.size - seat - 0.080
    seam, needle = Vector((0.575, 4.935, 1.090)), Vector((0.235, 4.930, 1.345))
    him.body(hips=(0, 0.02, -down), hip=(-5, 0, 0), trunk=(20, 0, 0), chest=(9, 2, 0), collar_L=(4, 14), collar_R=(12, 12))
    him.given |= {"foot.L": ((-0.150, -0.280, seat + 0.050), (0.95, -0.35, 0.10), -40),
        "foot.R": ((0.135, -0.365, seat + 0.034), (-0.95, -0.35, 0.10), 40)}
    him.hand("L", seam + Vector((0.055, 0.075, 0.000)), (0.8, 0.3, -0.6), (-0.62, -0.66, -0.10), (-0.25, 0.30, -0.90))
    him.hand("R", needle + Vector((-0.020, 0.085, -0.045)), (-0.9, 0.2, -0.6), (0.10, -0.62, 0.72), (0.80, -0.30, -0.35))
    him.look(seam.lerp(needle, 0.30), -5)
    him.put(room, "tailor")
    under = him.points("thigh", "shin", "foot") + [p for p in tailor.bolts_on_the_table() if p.x > 0.92]
    shared_cloak(room, seam + Vector((0.0, 0.0, -0.03)), under)
    pinch = him.held("R").translation
    s = Shape("needle", 1)
    tip = pinch + Vector((0.020, -0.020, 0.048))
    tube(s, [pinch + Vector((-0.004, 0.0, -0.012)), tip], 0.0026, 6, M.steel, 2, tint=0.0)
    thread = add("sewing-thread", "#fff6dc", "#cdb9a0")
    tube(s, [pinch, pinch.lerp(seam, 0.5) + Vector((0.0, -0.01, -0.030)), seam + Vector((-0.02, -0.03, -0.01))], 0.0024, 5, thread, 24, tint=0.0)
    room.put(s)


def asleep(room):
    """By night the apprentice sleeps on the bolt behind the table, his cheek on his folded arms."""
    p = stitcher("stitcher-asleep", "open", "open")
    rest = tailor.TOP + 0.340                                                            # the bolt's top with the cloak over it
    him = Actor(p, (1.50, 6.16, 0), 0)
    pelvis = p.joints["pelvis"].z * p.size
    him.body(hips=(0, 0, 0.90 - pelvis), hip=(14, 0, 0), trunk=(34, 0, 6), chest=(18, 0, 6), collar_L=(14, 24), collar_R=(14, 24))
    him.hand("R", (1.600, 5.400, rest + 0.034), (-1.0, 0.3, -0.1), (0.95, 0.10, -0.12), (0.05, -0.15, -0.98))
    him.hand("L", (1.440, 5.330, rest + 0.036), (1.0, 0.3, -0.1), (-0.95, 0.06, -0.12), (-0.05, -0.15, -0.98))
    him.face(4, -10, 80)
    him.rest((1.530, 5.440, rest + 0.150))
    him.put(room, "stitcher")


def build(room, hour):
    """By day (the scene the user kept) she is fitted; at dusk her gown stands on a form while cloth is cut and the floor swept; by night
    the apprentice has fallen asleep over the crimson cloak, and the master sews on by a candle."""
    if hour == "day":
        pinning(room)
        fitted(room)
        sewing(room)
    elif hour == "dusk":
        cutting(room)
        on_form(room)
        sweeping(room)
    else:
        sewing_on(room)
        on_form(room)
        asleep(room)
