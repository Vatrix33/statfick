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
from kit import Shape, X, Y, Z, ellipsoid, kit2, oval, place, smoothstep, spline_path, sweep, tube
from people import SLEEVE, Person, Pose, bib, body_folds, skirt_folds
from tones import M, add

weights = people.skeleton


def smith(room):
    """The master: sleeveless, her arms like a wrestler's, dark hair with grey in it tied up in a cloth, the hammer high."""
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


def keeper(room):
    """The dwarf who keeps the counter: a copper beard in two braids with gold rings, a glass in one eye, a blade before it."""
    p = Person("man", "strong", ("#f0bb95", "#bd735d", "#d99a82"), "weaponsmith", 0.88, 1.14, 1.16)
    shirt, shirt_ = p.cloth("dwarf-shirt", "#efe3cb", "#ab99a2")
    coat, coat_ = p.cloth("dwarf-coat", "#3f5f94", "#273a68")
    apron = add("dwarf-apron", "#7b4a34", "#47292b", figure=1.0, kind="stone", mark="#6c402d", mark_shade="#3e2426", strength=0.6)
    gold = add("dwarf-gold", "#efc65a", "#a9763a", figure=1.0, gloss=0.8)
    copper = add("dwarf-beard", "#c8683a", "#7a3434", figure=1.0)
    trousers = add("dwarf-trousers", "#5b5364", "#352f46", figure=1.0)
    p.arms()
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
    p.add(hair.beard(1.75, 1.25, 1.3, 0.008), copper, "head")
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
    lift = 0.34
    at = Vector((1.70, 8.02, lift))
    room_matrix = Matrix.Translation(at) @ Matrix.Rotation(math.radians(-16), 4, "Z") @ Matrix.Diagonal((1.14, 1.10, 1.0, 1.0))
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
    s = Shape("keepers-step", 1)
    kit.block(s, (at.x, at.y, lift / 2), (0.80, 0.55, lift), mat=M.wood, bevel=0.012)
    room.put(s)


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
    p.add(hair.beard(0.62, 0.70, 0.75, 0.012), red, "head")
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
    print("checked the helm's pieces:", [q[0] for q in helm], "of", [q[0] for q in pieces])
    if helm:
        holder = Person("man", "average", ("#f1c6a2", "#bf7c66", "#dba08a"), "knight")
        holder.pieces.clear()
        arms.wear(holder, (helm, arms.armour("roundtable", "full-plate", 2)[1]))
        points = [Vector(v) for q in helm for v in q[1]]
        low, high = (Vector([f(v[i] for v in points) for i in range(3)]) for f in (min, max))
        middle = (low + high) / 2
        rest = Pose(**{"hand.L": ((0.3, 0, 0.9), (0, 1, 0), None, None), "hand.R": ((-0.3, 0, 0.9), (0, 1, 0), None, None)})
        holder.put(room, rest, room_matrix @ Matrix.Translation(c) @ place(turn=-16, tip=8, size=1.0) @ Matrix.Translation(-middle), "helm")


def build(room):
    smith(room)
    keeper(room)
    knight(room)
    page(room)
