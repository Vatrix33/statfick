# Who is in the castle city's Blacksmith (GM6 step C2), fewer than in the old picture and each with something to do: the master smith at the
# anvil behind the arch, a broad woman with grey in her hair; the weaponsmith who keeps the counter, a dwarf on a step, a glass in his eye, looking
# along a blade; a red-bearded knight in the shop's own plate who weighs a sword; and his page, a girl with his helm in her arms.
import math

from mathutils import Matrix, Vector

import arms
import armshall
import body
import fitbody
import hair
import kit
import people
import things
import tones
from acting import Actor
from kit import Shape, X, Y, Z, ellipsoid, kit2, oval, place, smoothstep, spline_path, sweep, tube
from people import SLEEVE, Person, Pose, bib, body_folds, skirt_folds
from tones import M, add

weights = people.skeleton


def smith():
    """The master: sleeveless, her arms like a wrestler's, dark hair with grey in it tied up in a cloth."""
    p = Person("woman", "strong", ("#d9a07c", "#955646", "#bd7f65"), "master", 1.06, 1.0, 1.08)
    shirt, shirt_ = p.cloth("master-shirt", "#5b6f93", "#343f63")
    apron = add("master-apron", "#8a5438", "#4e2f2d", figure=1.0, kind="stone", mark="#7a4830", mark_shade="#452826", strength=0.6)
    edge = add("master-edge", "#e0b557", "#98693a", figure=1.0)
    trousers = add("master-trousers", "#6a5a58", "#3e3239", figure=1.0)
    boot = add("master-boots", "#5e3f31", "#352326", figure=1.0)
    dark, cloth = add("master-hair", "#6b5d66", "#393043", figure=1.0), add("master-kerchief", "#c8463a", "#7f2733", figure=1.0)
    p.arms()
    p.creases(p.trunk(shirt, 0.96, 1.338, 0.010, 32), 72, body_folds(0.16, 1.0, 0.010), shirt_)
    p.along_arm(shirt, 0.0, 0.17, 0.012, lambda t: 0.006 * t, closed=True)
    p.along_arm(apron, 0.80, 0.955, 0.009, lambda t: 0.002 * math.sin(math.pi * t))
    p.trousers(trousers, 0.26, 0.016, lambda t: 0.006 * math.sin(7 * t))
    p.boots(boot, boot, 0.33)
    p.hang(apron, 1.015, 0.40, lambda t: 0.018 + 0.100 * t ** 0.7, reach=86, folds=5, depth=0.012, edge=edge)
    bib(p, apron, edge, 1.026, 1.235, 0.021, (60, 44))
    p.trunk(edge, 0.992, 1.024, 0.030, 5, "belt")
    p.add(people.woman_head.cap_mesh(), dark, "head")
    locks, ribbon = hair.tied(1)
    p.add(locks, dark, hair.falls(1.37, 1.27))
    p.add(ribbon, cloth, "head")
    H = people.woman_head.H
    band = kit2.MB("headband")
    rows = [band.add([H(5 * k, 0.168 + 0.030 * (i / 4) - 0.050 * smoothstep(40, 170, abs((5 * k + 180) % 360 - 180)),
        0.030 + 0.004 * math.sin(math.pi * i / 4))[0]
        for k in range(72)]) for i in range(5)]
    for a, b in zip(rows, rows[1:]):
        band.bridge(a, b)
    p.add(band, cloth, "head")
    return p


def striking(room):
    """By day the master beats a blade out, the hammer high."""
    p = smith()
    at = armshall.ANVIL + Vector((0.66, 0.16, 0))
    room_matrix = Matrix.Translation(at) @ Matrix.Rotation(math.radians(-58), 4, "Z")
    to = room_matrix.inverted()
    flat = to.to_3x3()
    work = armshall.WORK
    pose = Pose(hips=(0.0, 0.01, -0.030), hip=(4, -4, 0), trunk=(11, -10, -2), chest=(4, -8, -3), head=(10, 14, 3),
                **{"collar.R": (18, -4), "collar.L": (0, 14),
                   "hand.L": (to @ (work + Vector((0.31, -0.10, 0.10))), flat @ Vector((0.5, -0.5, -0.8)), flat @ Vector((-0.92, 0.0, -0.32)),
                       flat @ Vector((0.05, 0.92, -0.35))),
                   "hand.R": (to @ (at + Vector((0.10, 0.02, 1.93))), flat @ Vector((0.85, 0.25, -0.35)), flat @ Vector((-0.55, -0.10, 0.82)),
                       flat @ Vector((0.13, -0.99, -0.02))),
                   "foot.L": ((0.16, -0.17, 0.102), (0.35, -1, 0), 16), "foot.R": ((-0.15, 0.16, 0.102), (-0.45, -1, 0), -34)})
    bones = p.put(room, pose, room_matrix, "master")
    held = room_matrix @ p.held(bones, "R")
    room.put(things.hammer(0.44, (0.175, 0.064, 0.068)), held @ place(roll=-30) @ place(z=-0.09))
    grip = (room_matrix @ p.held(bones, "L")).translation
    tongs = Shape("held-tongs", 1)
    way_ = work + Vector((0.09, 0, 0.012)) - grip
    for s in (1, -1):
        tube(tongs, [grip - way_ * 0.35 + Z * (0.018 * s), grip + Z * (0.012 * s), grip + way_ * 0.62 + Z * (0.006 * s),
            grip + way_ * 0.72 - Z * (0.006 * s),
            grip + way_ - Z * (0.009 * s)], 0.0085, 8, M["iron"], 18)
    room.put(tongs)
    blade = Shape("work", 1)
    kit.timber(blade, work + Vector((-0.24, 0.0, 0.002)), work + Vector((0.10, 0.0, 0.006)), 0.040, 0.014, mat=M["hot"], bevel=0.004, wobble=0,
        rings=2)
    room.put(blade, shadow=False)


def keeper(left="grip", right="grip"):
    """The dwarf who keeps the counter: a copper beard in two braids with gold rings, a glass in one eye."""
    p = Person("man", "strong", ("#f0bb95", "#bd735d", "#d99a82"), "weaponsmith", 0.88, 1.14, 1.16)
    shirt, shirt_ = p.cloth("dwarf-shirt", "#efe3cb", "#ab99a2")
    coat, coat_ = p.cloth("dwarf-coat", "#3f5f94", "#273a68")
    apron = add("dwarf-apron", "#7b4a34", "#47292b", figure=1.0, kind="stone", mark="#6c402d", mark_shade="#3e2426", strength=0.6)
    gold = add("dwarf-gold", "#efc65a", "#a9763a", figure=1.0, gloss=0.8)
    copper = add("dwarf-beard", "#c8683a", "#7a3434", figure=1.0)
    trousers = add("dwarf-trousers", "#5b5364", "#352f46", figure=1.0)
    p.arms(left, right)
    p.trunk(shirt, 0.96, 1.356, 0.014, 34)
    p.trunk(shirt, 1.345, 1.372, 0.022, 4)
    sleeve = p.along_arm(shirt, 0.0, 0.62, 0.018, lambda t: 0.016 * math.sin(math.pi * min(1, t * 1.05)) ** 0.8, closed=True, crumple=0.007)
    p.creases(sleeve, sleeve.round, SLEEVE[:2] + SLEEVE[3:], shirt_, both=True)
    p.along_arm(gold, 0.60, 0.64, 0.028)
    p.along_arm(apron, 0.72, 0.955, 0.012, lambda t: 0.003 * math.sin(math.pi * t))
    vest = body.torso_shell("coat", 0.935, 1.335, 0.024, 36, count=72)
    cut = {i for i in range(len(vest.f)) if (i % 72) in (0, 1, 2, 69, 70, 71)}
    vest.m = [m for i, m in enumerate(vest.m) if i not in cut]
    vest.f = [f for i, f in enumerate(vest.f) if i not in cut]
    p.add(vest, coat, weights.trunk_weights)
    p.creases(vest, 72, body_folds(0.14, 1.0, 0.010), coat_)
    p.trousers(trousers, 0.10, 0.016)
    p.hang(apron, 1.015, 0.55, lambda t: 0.036 + 0.050 * t, reach=78, folds=4, depth=0.008, edge=gold)
    p.trunk(gold, 0.990, 1.026, 0.038, 4, "belt")
    study = people.study("man_head")
    p.add(study.cap_mesh(), copper, "head")
    p.add(hair.beard(1.75, 1.10, 1.3, 0.022), copper, "head")
    p.add(hair.brows(), copper, "head")
    # The beard's two braids, each in beads of hair, a ring of gold at its end.
    for side in (1, -1):
        braid, ring = kit2.MB("braid"), kit2.MB("ring")
        a, b = Vector((side * 0.034, -0.118, 1.330)), Vector((side * 0.060, -0.172, 1.150))
        for k in range(6):
            c = a.lerp(b, k / 5) + Vector((side * 0.004 * (-1) ** k, -0.012 * math.sin(math.pi * k / 5), 0))
            r = 0.021 - 0.0012 * k
            ellipsoid(braid, c, X * r, Y * r * 0.9, Vector((side * 0.004, 0, -0.026)), 0, 14, 8)
        p.add(braid, copper, "chest")
        c = b + Vector((side * 0.002, -0.004, -0.026))
        kit.lathe(tie := Shape("tie", 1), [(0.0165, -0.012), (0.0185, -0.006), (0.0185, 0.006), (0.0165, 0.012)], place(*c), 16, 0)
        ring.v, ring.f, ring.m = list(tie.v), list(tie.f), [0] * len(tie.f)
        p.add(ring, gold, "chest")
        tuft = kit2.MB("tuft")
        ellipsoid(tuft, c + Vector((0, 0, -0.030)), X * 0.013, Y * 0.012, Z * 0.026, 0, 12, 7)
        p.add(tuft, copper, "chest")
    # The glass in his eye.
    lens = people.spectacles(p.head, 0.0190, 0.0345, 1.4815)
    n = len(lens.f) // 2
    kept = [f for f in lens.f if all(lens.v[i][0] < -0.012 for i in f)]
    lens.f, lens.m = kept, [0] * len(kept)
    del n
    p.add(lens, gold, "head")
    return p


LIFT = 0.34                                                       # the step he stands on
BROAD = (1.14, 1.10, 1.0)                                         # a dwarf: as he is made, but wider


def keepers_step(room, at):
    s = Shape("keepers-step", 1)
    kit.block(s, (at.x, at.y, LIFT / 2), (0.80, 0.55, LIFT), mat=M.wood, bevel=0.012)
    room.put(s)


def along_the_blade(room):
    """By day the keeper looks along a sword's edge."""
    p = keeper()
    at = Vector((1.70, 8.02, LIFT))
    room_matrix = Matrix.Translation(at) @ Matrix.Rotation(math.radians(-16), 4, "Z") @ Matrix.Diagonal((*BROAD, 1.0))
    to = room_matrix.inverted()
    flat = to.to_3x3()
    hilt, tip = Vector((2.02, 7.58, 1.500)), Vector((0.98, 7.36, 1.655))
    along = (tip - hilt).normalized()
    pose = Pose(hips=(0, 0, 0), hip=(2, 0, 0), trunk=(5, -6, 0), chest=(2, -6, 0), head=(4, -10, -5),
                **{"collar.L": (12, 12), "collar.R": (10, 10),
                   "hand.L": (to @ (hilt + Vector((0.02, 0.05, -0.03))), flat @ Vector((0.8, 0.1, -0.8)), flat @ Vector((-0.30, -0.80, 0.45)),
                       flat @ Vector((-0.85, 0.30, 0.10))),
                   "hand.R": (to @ (hilt.lerp(tip, 0.58) + Vector((0.02, 0.10, -0.045))), flat @ Vector((-0.8, 0.2, -0.7)),
                       flat @ Vector((-0.10, -0.86, 0.45)),
                       flat @ Vector((0.0, -0.45, -0.88)))})
    bones = p.put(room, pose, room_matrix, "weaponsmith")
    grip = (room_matrix @ p.held(bones, "L")).translation
    sword = arms.weapon("longsword", 2, "roundtable")
    turn = Z.rotation_difference(along).to_matrix().to_4x4()
    room.put(sword.shape(Matrix.Translation(grip) @ turn @ Matrix.Rotation(math.radians(75), 4, "Z")))
    keepers_step(room, at)


def knight(room):
    """Red hair, a short red beard, the shop's own Roundtable plate from the neck down: he holds a sword up and follows its edge to the point."""
    suit = arms.armour("roundtable", "full-plate", 2)
    p = Person("man", "average", ("#f1c6a2", "#bf7c66", "#dba08a"), "knight", 1.06, 1.0, 1.02)
    red = add("knight-hair", "#b9512f", "#6d2a30", figure=1.0)
    p.arms()
    arms.wear(p, suit, ("helm",))
    study = people.study("man_head")
    p.add(study.cap_mesh(), red, "head")
    p.add(study.hair_mesh(), red, "head")
    p.add(hair.beard(0.66, 0.62, 0.75, 0.028), red, "head")
    at = Vector((-0.36, 6.32, 0))
    room_matrix = Matrix.Translation(at) @ Matrix.Rotation(math.radians(24), 4, "Z")
    to = room_matrix.inverted()
    flat = to.to_3x3()
    fist = Vector((-0.68, 5.98, 1.235))
    along = Vector((-0.30, -0.10, 0.95)).normalized()
    pose = Pose(hips=(0.0, 0.0, -0.004), hip=(0, 4, 0), trunk=(1, -6, 1), chest=(0, -6, 0), head=(-6, -26, -3),
                **{"collar.R": (8, 10), "collar.L": (0, 0),
                   "hand.R": (to @ (fist + Vector((0.02, 0.06, -0.02))), flat @ Vector((-0.7, 0.4, -0.9)), flat @ Vector((-0.35, -0.90, 0.20)),
                       flat @ Vector((0.90, -0.35, 0.10))),
                   "hand.L": (to @ Vector((-0.02, 6.20, 1.02)), flat @ Vector((0.9, 0.6, -0.2)), flat @ Vector((-0.55, -0.45, -0.65)),
                       flat @ Vector((-0.62, 0.70, -0.10))),
                   "foot.L": ((0.115, -0.06, 0.100), (0.2, -1, 0), 20), "foot.R": ((-0.125, 0.04, 0.100), (-0.25, -1, 0), -24)})
    p.grasp(pose, R=to @ fist)
    bones = p.put(room, pose, room_matrix, "knight")
    grip = (room_matrix @ p.held(bones, "R")).translation
    turn = Z.rotation_difference(along).to_matrix().to_4x4()
    room.put(arms.weapon("longsword", 3, "roundtable").shape(Matrix.Translation(grip) @ turn @ Matrix.Rotation(math.radians(20), 4, "Z")))


def page(room):
    """Ten years old, cropped fair hair, a tabard in the knight's colours to her knees, his great helm hugged to her chest."""
    p = Person("woman", "slender", ("#fbdcc4", "#d9988a", "#eab3a2"), "page", 0.80, 1.26, 1.10)
    p.child()
    shirt, shirt_ = p.cloth("page-shirt", "#f1e6d0", "#b2a0a8")
    tabard, tabard_ = p.cloth("page-tabard", "#b8433a", "#722a38")
    gold = add("page-gold", "#ecc458", "#a4733a", figure=1.0)
    hose = add("page-hose", "#6e7f9c", "#414b6c", figure=1.0)
    shoe = add("page-shoe", "#6b4636", "#3c2729", figure=1.0)
    fair = add("page-hair", "#e8c26a", "#a07645", figure=1.0)
    p.arms(left="open", right="open")
    p.trunk(shirt, 1.05, 1.345, 0.010, 30)
    sleeve = p.along_arm(shirt, 0.0, 0.90, 0.014, lambda t: 0.013 * math.sin(math.pi * min(1, t * 1.05)) ** 0.8, closed=True, crumple=0.006)
    p.creases(sleeve, sleeve.round, SLEEVE, shirt_, both=True)
    p.trousers(hose, 0.12, 0.010)
    p.boots(shoe, shoe, 0.18)
    chest = p.trunk(tabard, 0.965, 1.318, 0.019, 32, "tabard")
    p.creases(chest, 72, body_folds(0.12, 1.0, 0.010), tabard_)
    skirt = p.hang(tabard, 1.000, 0.56, lambda t: 0.012 + 0.060 * t, folds=7, depth=0.014, rows=20, edge=gold, count=98)
    p.creases(skirt, 98, skirt_folds(7, 0.014), tabard_)
    p.trunk(gold, 0.985, 1.012, 0.027, 4, "belt")
    p.trunk(gold, 1.306, 1.322, 0.022, 3, "neck")
    p.add(people.woman_head.cap_mesh(), fair, "head")
    p.add(hair.bob(0.020, -1), fair, "head")
    at = Vector((0.13, 6.30, 0))
    room_matrix = Matrix.Translation(at) @ Matrix.Rotation(math.radians(-24), 4, "Z")
    c = Vector((0.0, -0.245, 0.885))                                  # the helm's middle, in her own metres
    pose = Pose(hips=(0, 0, 0), hip=(-2, 0, 0), trunk=(-4, 0, 0), chest=(-2, 0, 0), head=(-10, -20, -5),
                **{"collar.L": (4, 14), "collar.R": (4, 14),
                   "hand.L": (c + Vector((0.075, -0.055, -0.115)), (0.9, 0.3, -0.5), (-0.80, -0.50, 0.10), (-0.10, 0.25, 0.96)),
                   "hand.R": (c + Vector((-0.120, -0.020, 0.040)), (-0.9, 0.3, -0.4), (0.55, -0.72, 0.30), (0.70, 0.60, -0.20)),
                   "foot.L": ((0.070, -0.03, 0.082), (0.15, -1, 0), 10), "foot.R": ((-0.070, 0.02, 0.082), (-0.15, -1, 0), -12)})
    p.put(room, pose, room_matrix, "page")
    # The helm: the suit's own, taken from the figure's head and laid in her arms.
    pieces, _ = arms.armour("roundtable", "full-plate", 2)
    helm = [q for q in pieces if "helm" in q[0]]
    if helm:
        holder = Person("man", "average", ("#f1c6a2", "#bf7c66", "#dba08a"), "knight")
        holder.pieces.clear()
        arms.wear(holder, (helm, arms.armour("roundtable", "full-plate", 2)[1]))
        points = [Vector(v) for q in helm for v in q[1]]
        low, high = (Vector([f(v[i] for v in points) for i in range(3)]) for f in (min, max))
        middle = (low + high) / 2
        rest = Pose(**{"hand.L": ((0.3, 0, 0.9), (0, 1, 0), None, None), "hand.R": ((-0.3, 0, 0.9), (0, 1, 0), None, None)})
        holder.put(room, rest, room_matrix @ Matrix.Translation(c) @ place(turn=-16, tip=8, size=1.0) @ Matrix.Translation(-middle), "helm")


def battered_shield(name, seed, dents, claws=(), bent=(), arrow=None, high=0.68):
    """A guard's shield after a hard watch, upright about its middle, its face toward -y: the castle's cloth and cream parted down the middle, a
    golden chevron, a rim of steel. `dents`: (u, v, radius, depth) with u from -1 to 1 across and v from 0 to 1 down; `claws`: strokes
    [(u, v), ...] torn into it; `bent`: (u, v, radius, how far) places where the rim is beaten in; `arrow`: (u, v) where one still sticks."""
    s = Shape(name, seed)
    wide = 0.80 * high
    cream, gold = add("shield-cream", "#f1e3c4", "#a98f8a", gloss=0.3), add("shield-gold", "#ecc14f", "#9b6a36", gloss=0.6)
    bare, torn = add("shield-bare", "#c9ced8", "#6d7488", gloss=0.8), add("shield-torn", "#4a3a3c", "#2a2028")
    cloth, wood = M.cloth, M.wood
    half = lambda v: wide / 2 * (1 - max(0.0, (v - 0.34) / 0.66) ** 2.1)                                                                # noqa: E731

    def plain(u, v):
        x = u * half(v)
        return Vector((x, 0.085 * (x / (wide / 2)) ** 2 + 0.030 * (2 * v - 1) ** 2, high * (0.5 - v) + 0.035 * (1 - u * u) * (1 - v)))
    hits = [(plain(u, v), r, d) for u, v, r, d in dents]
    pushed = [(plain(u, v), r, d) for u, v, r, d in bent]
    middle = plain(0, 0.40)

    def at(u, v, out=0.0):
        p = plain(u, v)
        for c, r, d in hits:
            far = math.hypot(p.x - c.x, p.z - c.z) / r
            if far < 1:
                p.y += d * (1 - far * far) ** 1.5
            elif far < 1.35:                                      # the metal stands up a little round a dent
                p.y -= 0.10 * d * math.sin(math.pi * (far - 1) / 0.35)
        for c, r, d in pushed:
            far = math.hypot(p.x - c.x, p.z - c.z) / r
            if far < 1:
                p += (middle - c).normalized() * d * (1 - far * far) ** 1.2 + Vector((0, 0.5 * d * (1 - far * far), 0))
        return p - Vector((0, out, 0))
    rows, cols, known = 54, 44, {}

    def point(q):
        key = (round(q[0], 6), round(q[1], 6))
        if key not in known:
            known[key] = s.add([at(*q)])[0]
        return known[key]

    def cut(corners, field):
        """The part of a face where the field is below 0, and the rest."""
        inside, outside = [], []
        for a, b in zip(corners, corners[1:] + corners[:1]):
            fa, fb = field(*a), field(*b)
            (inside if fa < 0 else outside).append(a)
            if (fa < 0) != (fb < 0):
                t = fa / (fa - fb)
                between = (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t)
                inside.append(between)
                outside.append(between)
        return inside, outside

    def band(u, v):
        return abs(v - 0.30 - 0.26 * abs(plain(u, v).x) / (wide / 2)) - 0.062

    def sprung(c, r):                                              # where the paint has sprung off
        def field(u, v):
            q = plain(u, v)
            a = math.atan2(q.z - c.z, q.x - c.x)
            return math.hypot(q.x - c.x, q.z - c.z) - r * 0.44 * (1 + 0.16 * math.sin(2 * a + seed) + 0.13 * math.sin(3 * a + 2 * seed)
                + 0.09 * math.sin(7 * a + seed))
        return field
    s.part(0.0, smooth=True)
    for j in range(rows):
        for i in range(cols):
            (u0, u1), (v0, v1) = (i / cols * 2 - 1, (i + 1) / cols * 2 - 1), (j / rows * 0.985, (j + 1) / rows * 0.985)
            left = [([(u0, v0), (u0, v1), (u1, v1), (u1, v0)], cloth if u1 < 1e-6 else cream)]
            for field, mat in [(band, gold)] + [(sprung(c, r), bare) for c, r, _ in hits]:
                now = []
                for corners, old in left:
                    inside, outside = cut(corners, field)
                    now += [(q, m) for q, m in ((inside, mat), (outside, old)) if len(q) > 2]
                left = now
            for corners, mat in left:
                s.face([point(q) for q in corners], mat)
    s.part(0.0, smooth=True)
    ids = [s.add([at(i / cols * 2 - 1, j / rows * 0.985, -0.014) for i in range(cols + 1)]) for j in range(rows + 1)]
    for a, b in zip(ids, ids[1:]):
        for i in range(cols):
            s.face([a[i], a[i + 1], b[i + 1], b[i]], wood)
    rim = [at(-1 + 2 * i / 30, 0.0) for i in range(31)] + [at(1, 0.985 * j / 40) for j in range(1, 41)] + [at(-1, 0.985 * j / 40) for j in
        range(40, 0, -1)]
    s.part(0.0, smooth=True)
    sweep(s, rim + rim[:1], [Vector((0, -1, 0))] * (len(rim) + 1), lambda i: oval(0.013, 0.011, 10), mat=M.steel)
    for line in claws:
        path, share = spline_path([Vector((u, v, 0)) for u, v in line], 20)
        for mat, lift, side, thick in ((bare, 0.0016, 0.006, 0.020), (torn, 0.0032, 0.0, 0.017)):
            s.part(0.0, line=False)
            up, low = [], []
            for i, q in enumerate(path):
                half_ = thick / 2 * max(0.06, math.sin(math.pi * min(1.0, share[i] * 0.92 + 0.08)) ** 0.7)
                p = at(q.x, q.y, lift)
                n = (at(path[min(i + 1, 19)].x, path[min(i + 1, 19)].y) - at(path[max(i - 1, 0)].x, path[max(i - 1, 0)].y)).cross(Y).normalized()
                up.append(p + n * (half_ + side))
                low.append(p - n * (half_ - side))
            s.bridge(s.add(up), s.add(low), mat, closed=False)
    if arrow:
        root = at(*arrow)
        d = Vector((-0.42, -0.86, 0.30)).normalized()
        tube(s, [root - d * 0.02, root + d * 0.30], 0.0062, 8, M.wood, 2, tint=0.0)
        side = d.cross(Z).normalized()
        for k in range(3):
            w = Matrix.Rotation(2 * math.pi * k / 3 + 0.4, 3, d) @ side
            pts = [root + d * 0.19, root + d * 0.21 + w * 0.026, root + d * 0.29 + w * 0.028, root + d * 0.30]
            for order in (pts, pts[::-1]):
                s.part(0.0, line=False)
                s.face(s.add(order), M.white)
    return s


def kettle_hat():
    """A guard's hat of steel for a head's crown at the origin: a dome with a ridge, a wide brim that slopes."""
    s = kit2.MB("kettle-hat")
    rings = []
    for r, z in ((0.0, 0.052), (0.030, 0.049), (0.062, 0.034), (0.085, 0.006), (0.099, -0.036), (0.103, -0.066), (0.108, -0.070), (0.140, -0.084),
            (0.172, -0.104), (0.176, -0.109), (0.170, -0.111), (0.138, -0.092), (0.104, -0.078)):
        rings.append(s.add([(r * 0.96 * math.sin(a), -r * 1.08 * math.cos(a), z + (0.010 * max(0.0, 1 - abs(math.sin(a)) / 0.12) if r < 0.10 else 0))
            for a in (2 * math.pi * k / 48 for k in range(48))]))
    for i, (a, b) in enumerate(zip(rings, rings[1:])):
        s.bridge(a, b, 1 if i == 5 else 0)
    s.f = [tuple(reversed(f)) for f in s.f]
    return s


def guard(sex, face, skin, size, left, right):
    """One of the castle's guards: the shop's own mail, over it a tabard in the castle's cloth, a leather belt."""
    suit = arms.armour("roundtable", "chainmail", 1, "human-male-average" if sex == "man" else "human-female-average")
    p = Person(sex, "average", skin, face, size, 1.0, 1.03)
    colours = tones.REGIONS[armshall.REGION]["cloth"][:2]
    tabard, tabard_ = p.cloth("guard-tabard", *colours)
    gold, belt = add("guard-gold", "#ecc458", "#a4733a", figure=1.0), add("guard-belt", "#6d4635", "#3c2729", figure=1.0)
    p.arms(left, right)
    arms.wear(p, suit, () if sex == "man" else ("coif",))
    chest = p.trunk(tabard, 0.965, 1.318, 0.053, 32, "tabard")
    p.creases(chest, 72, body_folds(0.12, 1.0, 0.010), tabard_)
    skirt = p.hang(tabard, 1.000, 0.54, lambda t: 0.048 + 0.052 * t, folds=7, depth=0.014, rows=20, edge=gold, count=98)
    p.creases(skirt, 98, skirt_folds(7, 0.014), tabard_)
    p.trunk(belt, 0.985, 1.016, 0.062, 4, "belt")
    p.trunk(gold, 1.306, 1.322, 0.056, 3, "neck")
    return p


SERGEANT = ("#e9b48c", "#a86a55", "#c98f73")
SHIELD_AT, SHIELD_TIP = Vector((1.30, 7.10, 0.0)), 34              # the shield on the counter: where its point stands, how far it leans back


def on_the_counter():
    """The matrix of the shield that lies tipped up on the counter before the keeper."""
    high = 0.68
    foot = Vector((SHIELD_AT.x, SHIELD_AT.y - 0.06, armshall.HIGH + 0.020))
    return Matrix.Translation(foot) @ place(turn=-6, tip=-SHIELD_TIP) @ Matrix.Translation((0, 0.0, high * 0.485))


def sergeant(room):
    """At dusk: broad in the face, a dark beard, his kettle hat pushed back; he shows the keeper what became of his shield."""
    p = guard("man", "sergeant", SERGEANT, 1.05, "open", "point")
    black, steel = add("sergeant-beard", "#5a4640", "#33252b", figure=1.0), add("kettle-steel", "#c3cad6", "#6c738a", figure=1.0, gloss=0.8)
    p.add(hair.beard(0.62, 0.95, 1.0, 0.024), black, "head")
    p.add(hair.brows(), black, "head")
    study = people.study("man_head")
    hat = kettle_hat()
    crown = study.CH + study.HH * study.K
    tip = Matrix.Rotation(math.radians(-13), 3, "X")
    hat.v = [tuple(tip @ (Vector(v) * 1.12) + Vector((0, 0.012, crown + 0.012))) for v in hat.v]
    p.add(hat, [steel, add("kettle-band", "#6d4635", "#3c2729", figure=1.0)], "head")
    him = Actor(p, (-0.02, 7.30, 0), 46)
    dent = on_the_counter() @ Vector((-0.09, -0.03, 0.10))
    him.body(hips=(0, 0, 0), hip=(2, 0, 0), trunk=(6, 4, 0), chest=(3, 4, 0), collar_R=(10, 20), collar_L=(4, 6))
    finger = Vector((0.40, 6.90, 1.360))
    him.hand("R", finger, (-0.3, -0.5, -1.0), (dent - finger).normalized(), (0.15, 0.25, -0.95))
    him.hand("L", (0.47, 7.34, armshall.HIGH + 0.040), (0.1, 0.9, 0.3), (0.90, 0.10, -0.08), (0.0, 0.05, -1.0))
    him.look((1.30, 6.96, 1.44), 3)
    him.put(room, "sergeant")


def tired_guard(room):
    """At dusk: his comrade, a bandage round her head, the other shield still on her arm; she leans on her spear."""
    p = guard("woman", "guard", ("#f3cfae", "#c08a72", "#dca78e"), 1.0, "grip", "grip")
    black, linen = add("guard-hair", "#4b3d4c", "#28202f", figure=1.0), add("guard-bandage", "#f7f0e2", "#b3a3ae", figure=1.0)
    p.add(people.woman_head.cap_mesh(), black, "head")
    p.add(hair.bob(0.012, 1), black, "head")
    collar, rows = kit2.MB("collar"), []                                       # quilted, over the mail's edge and up to the neck, for she has no coif
    for i in range(10):
        z = 1.300 + 0.064 * i / 9
        rows.append(collar.add(body.torso_ring(z, 0.050 - 0.042 * (i / 9) ** 1.4, 72)))
    for a, b in zip(rows, rows[1:]):
        collar.bridge(a, b)
    quilt = add("guard-collar", "#7e879c", "#4c5068", figure=1.0)
    p.add(collar, quilt, weights.trunk_weights)
    p.along_arm(quilt, 0.0, 0.30, 0.010)
    H = people.woman_head.H
    band = kit2.MB("bandage")
    edge = lambda a: 0.150 - 0.030 * smoothstep(40, 170, abs((a + 180) % 360 - 180)) + 0.006 * math.sin(math.radians(a))               # noqa: E731
    rows = [band.add([H(5 * k, edge(5 * k) + 0.036 * (i / 5), 0.028 + 0.004 * math.sin(math.pi * i / 5))[0] for k in range(72)]) for i in range(6)]
    for a, b in zip(rows, rows[1:]):
        band.bridge(a, b)
    p.add(band, linen, "head")
    her = Actor(p, (-0.62, 6.45, 0), 14, short=0.014)
    middle = Vector((-0.36, 6.05, 1.02))
    foot, point = Vector((-0.96, 6.18, 0.0)), Vector((-0.92, 6.26, 2.12))
    stick = (point - foot).normalized()
    her.body(hips=(-0.02, 0, -0.006), hip=(1, 0, 3), trunk=(4, 0, -4), chest=(2, 0, -1), collar_L=(2, 10), collar_R=(12, 4))
    her.hand("L", middle + Vector((-0.045, 0.150, 0.030)), (0.8, 0.5, -0.4), (-0.95, -0.28, 0.12), (-0.25, 0.95, 0.0))
    her.grip("R", foot + stick * 1.28, (-0.7, 0.5, -0.6), (-0.45, -0.80, 0.30), stick, -1)
    her.look((-0.05, 5.20, 1.18), 7)
    her.put(room, "guard")
    room.put(battered_shield("arm-shield", 2, ((-0.32, 0.30, 0.125, 0.060), (0.42, 0.55, 0.080, 0.035)),
        bent=((1.0, 0.14, 0.15, 0.085), (-1.0, 0.52, 0.10, 0.040)), arrow=(0.30, 0.26)), Matrix.Translation(middle) @ place(turn=14, tip=4, roll=5))
    spear = arms.weapon("spear", 2, "roundtable")
    room.put(spear.shape(Matrix.Translation(foot) @ Z.rotation_difference(stick).to_matrix().to_4x4() @ Matrix.Translation((0, 0,
        2.12 - spear.high.z))))


def over_the_dent(room):
    """At dusk the keeper has stood the shield on his counter, both hands on its rim, and hears what tore it so."""
    p = keeper()
    at = Vector((1.50, 8.04, LIFT))
    him = Actor(p, at, -8, broad=BROAD)
    m = on_the_counter()
    left, right = m @ Vector((0.225, 0.045, 0.290)), m @ Vector((-0.225, 0.045, 0.290))
    him.body(hips=(0, 0, 0), hip=(4, 0, 0), trunk=(10, 0, 0), chest=(5, 0, 0), collar_L=(6, 14), collar_R=(6, 14))
    him.grip("L", left, (0.9, 0.3, -0.5), (0.05, -0.90, -0.30), m.to_3x3() @ Vector((1, 0, 0.10)))
    him.grip("R", right, (-0.9, 0.3, -0.5), (-0.05, -0.90, -0.30), m.to_3x3() @ Vector((1, 0, -0.10)))
    him.look((0.20, 6.95, 1.50), 6)
    him.put(room, "weaponsmith")
    keepers_step(room, at)
    room.put(battered_shield("dented-shield", 1, ((-0.30, 0.34, 0.120, 0.070),),
        [[(-0.10 + 0.21 * k, 0.16 + 0.03 * k), (0.02 + 0.21 * k, 0.40 + 0.02 * k), (0.02 + 0.20 * k, 0.70)] for k in range(3)],
        bent=((-1.0, 0.10, 0.13, 0.060),)), m)


def resting(room):
    """At dusk the master rests her hammer on her shoulder and looks who comes."""
    p = smith()
    at = armshall.ANVIL + Vector((0.38, -0.42, 0))
    her = Actor(p, at, 26)
    fist = at + Vector((-0.10, -0.300, 1.345))
    back = Vector((-0.42, 0.62, 0.66)).normalized()
    her.body(hips=(0.02, 0, -0.004), hip=(0, 0, 3), trunk=(-1, 0, -3), chest=(0, 0, 0), collar_R=(8, 8), collar_L=(4, -6))
    her.grip("R", fist, (-0.7, -0.3, -0.8), (0.15, 0.30, 0.94), back)
    hip = at + Matrix.Rotation(math.radians(26), 3, "Z") @ Vector((0.205, -0.050, 1.010))
    her.hand("L", hip, (0.85, 0.55, 0.0), (-0.75, -0.20, -0.50), (-0.35, 0.60, 0.60))
    her.look((-0.10, 6.6, 1.55), 3)
    her.put(room, "master")
    room.put(things.hammer(0.44, (0.175, 0.064, 0.068)), Matrix.Translation(fist) @ Z.rotation_difference(back).to_matrix().to_4x4() @ place(z=-0.09))


def quenching(room):
    """By night the master pushes a glowing blade into the tub: water boils up round it, the steam stands in the fire's light."""
    p = smith()
    tub = armshall.TUB
    at = tub + Vector((0.62, 0.10, 0))
    dip = tub + Vector((0.02, -0.02, 0.70))                                                  # where the blade goes into the water
    way = Vector((-0.42, -0.10, -0.90)).normalized()                                         # down into it
    her = Actor(p, at, -62)
    first, second = dip - way * 0.58, dip - way * 0.71
    her.body(hips=(0.0, 0.0, -0.020), hip=(5, 0, 0), trunk=(17, -4, 0), chest=(8, -4, 0), collar_L=(4, 16), collar_R=(6, 14))
    her.grip("L", first, (0.6, -0.6, -0.6), (-0.80, -0.10, -0.10), way)
    her.grip("R", second, (0.3, 0.8, 0.0), (-0.80, -0.20, -0.10), way, -1)
    her.foot("L", at + Vector((-0.14, -0.16, 0.10)), (-0.8, -0.5, 0), 10).foot("R", at + Vector((0.16, 0.12, 0.10)), (-0.6, 0.3, 0), -24)
    her.look(dip + Vector((0.0, 0, 0.05)), 2)
    her.put(room, "master")
    tongs = Shape("held-tongs", 1)
    side = way.cross(Y).normalized()
    for s in (1, -1):
        tube(tongs, [second - way * 0.07 + side * (0.016 * s), first + side * (0.013 * s), first + way * 0.16 + side * (0.005 * s),
            first + way * 0.20 - side * (0.008 * s), first + way * 0.30 - side * (0.010 * s)], 0.0085, 8, M["iron"], 20)
    room.put(tongs)
    blade = Shape("work", 1)
    kit.timber(blade, first + way * 0.24, dip + way * 0.10, 0.052, 0.016, mat=M["hot"], bevel=0.004, wobble=0, rings=2)
    room.put(blade, shadow=False)


def polishing(room):
    """By night the keeper sits up over a helm by one candle and rubs it till it shines."""
    p = keeper("open", "open")
    at = Vector((1.66, 8.00, LIFT))
    him = Actor(p, at, -20, broad=BROAD)
    c = Vector((1.38, 7.36, armshall.HIGH + 0.186))                                          # the helm's middle: it stands on the counter
    him.body(hips=(0, -0.02, 0), hip=(5, 0, 0), trunk=(15, -2, 0), chest=(8, -2, 0), collar_L=(4, 14), collar_R=(10, 16))
    him.hand("L", c + Vector((0.215, 0.115, 0.060)), (0.9, 0.3, -0.4), (-0.55, -0.80, -0.12), (-0.85, 0.35, -0.35))
    him.hand("R", c + Vector((-0.070, 0.095, 0.222)), (-1.0, 0.1, 0.0), (0.42, -0.85, -0.30), (0.10, -0.28, -0.95))
    him.look(c + Vector((-0.04, 0, 0.10)), 4)
    him.put(room, "weaponsmith")
    keepers_step(room, at)
    pieces, tones_ = arms.armour("roundtable", "full-plate", 2)
    helm = [q for q in pieces if "helm" in q[0]]
    holder = Person("man", "average", ("#f1c6a2", "#bf7c66", "#dba08a"), "knight")
    holder.pieces.clear()
    arms.wear(holder, (helm, tones_))
    points = [Vector(v) for q in helm for v in q[1]]
    low, high = (Vector([f(v[i] for v in points) for i in range(3)]) for f in (min, max))
    rest = Pose(**{"hand.L": ((0.3, 0, 0.9), (0, 1, 0), None, None), "hand.R": ((-0.3, 0, 0.9), (0, 1, 0), None, None)})
    holder.put(room, rest, Matrix.Translation(c) @ place(turn=-34, tip=6, size=1.10) @ Matrix.Translation(-(low + high) / 2), "helm")
    # The rag in his hand.
    s = Shape("rag", 3)
    rag = add("rag", "#f2e7cf", "#a8979e", figure=0.6)
    hand = c + Vector((-0.036, 0.005, 0.180))
    s.part(0.0, smooth=True)
    n, rings = 26, []
    for i in range(8):
        t = i / 7
        ring = []
        for k in range(n):
            a = 2 * math.pi * k / n
            r = 0.082 * t * (1 + 0.20 * math.sin(3 * a + 1) + 0.10 * math.sin(7 * a))
            x, y = r * math.cos(a) * 1.15, r * math.sin(a)
            ring.append(hand + Vector((x, y, -5.2 * (x * x * 0.8 + y * y) - 0.010 * t + 0.008 * math.sin(6 * a) * t)))
        rings.append(s.add(ring))
    for a, b in zip(rings, rings[1:]):
        s.bridge(a, b, rag)
    room.put(s)


def build(room, hour):
    """By day (the scene the user kept) the knight tries a sword; at dusk two guards bring their shields in after the watch; by night the
    master quenches a blade and the keeper polishes a helm."""
    if hour == "day":
        striking(room)
        along_the_blade(room)
        knight(room)
        page(room)
    elif hour == "dusk":
        resting(room)
        over_the_dent(room)
        sergeant(room)
        tired_guard(room)
    else:
        quenching(room)
        polishing(room)
