# Who is in the Magic Tower's sanctum (GM7 step D8, GM7-18). By day the archmage, wide hat and long white beard, reads out of the great book to
# two visitors: a young woman who has come up from the road with a stick of her own, and the boy she brought along. The runecarver sits at his
# bench and cuts a stone. The house's two are the same persons at every hour: one function dresses them, another says what they do.
import math

from mathutils import Matrix, Vector

import body
import fitbody
import hair
import people
import sanctum
from acting import Actor
from emporium_people import ring_of, wizard_hat
from kit import Curve1, Shape, X, Y, Z, ellipsoid, kit2, lathe, oval, place, smoothstep, spline_path, sweep, timber, tube
from people import SLEEVE, Person, body_folds, skirt_folds
from tones import M, add

weights = people.skeleton


def old_beard(mb, out):
    """A beard of many years laid on the breast: what hangs under the chin comes forward until it is `out` before it, and grows broad before it
    runs to its point. Returns the rule of its bones."""
    face = -0.092
    for i, v in enumerate(mb.v):
        z = v[2]
        t = smoothstep(1.385, 1.300, z)
        if t > 0:
            broad = 1 + 1.15 * t * (1 - 0.55 * smoothstep(1.24, 1.02, z))
            front = min(q[1] for q in body.torso_ring(max(z, 0.96), out, 60))
            mb.v[i] = Vector((v[0] * broad, v[1] + t * min(0.0, front - face), z))
    return hair.falls(1.365, 1.270)


def long_cloak(p, mat, tones, clasp, off=0.034, low=0.36, follow=0.42, count=96):
    """A travelling cloak from the neck to the calves, open in front, its hood on the back. What hangs over the arms goes with them a little."""
    fitbody.drape_on_shoulders()
    mb, rows = kit2.MB("long-cloak"), 46
    lines = []
    for i in range(rows + 1):
        t = 1.55 * i / rows
        under = max(0.0, t - 1.0) / 0.55
        open_ = 14 + 40 * smoothstep(0.35, 1.3, t)
        row = []
        for k in range(count + 1):
            turn = open_ + (360 - 2 * open_) * k / count
            q, n = body.cape(min(t, 1.0), turn, off)
            flat = Vector((n.x, n.y, 0)).normalized()
            fold = (0.008 + 0.020 * under) * min(1, t) ** 1.3 * math.sin(math.radians(turn) * 11)
            row.append(q + flat * (fold + 0.075 * under ** 0.8) - Z * ((q.z - low) * under + 0.012 * under * math.cos(math.radians(turn) * 11)))
        lines.append(mb.add(row))
    for a, b in zip(lines[1:], lines):
        mb.bridge(a, b, 0, closed=False)

    def rule(q):
        down = smoothstep(1.34, 1.22, q.z) * smoothstep(0.80, 1.15, q.z) * follow
        side = smoothstep(0.10, 0.19, abs(q.x))
        arm = "upper_arm." + ("L" if q.x > 0 else "R")
        hip = smoothstep(1.05, 0.80, q.z)
        return weights.blend([("chest", (1 - hip) * (1 - down * side)), (arm, (1 - hip) * down * side), ("hips", hip)])
    p.add(mb, mat, rule)
    p.creases(mb, count + 1, [([(0.20, v), (0.6, v + 0.004), (0.99, v)], 0.016, 0.85) for v in (0.05 + 0.0905 * j for j in range(11))], tones)
    roll = kit2.MB("hood")
    points = []
    for k in range(25):
        a = math.radians(24 + 312 * k / 24)
        back = max(0.0, -math.cos(a))
        points.append(Vector((0.078 * math.sin(a) * (1 + 0.28 * back), 0.010 - 0.070 * math.cos(a) * (1 + 0.45 * back),
            1.366 - 0.030 * max(0, math.cos(a)) - 0.004 * back)))
    size = Curve1([(0, 0.008), (0.15, 0.020), (0.5, 0.036), (0.85, 0.020), (1, 0.008)])
    path, share = spline_path(points, 44)
    sweep(roll, path, [Z] * 44, lambda i: oval(size(share[i]) * 0.9, size(share[i]), 16))
    ellipsoid(roll, Vector((0, 0.125, 1.300)), X * 0.095, Vector((0, 0.045, 0.02)), Vector((0, 0.018, -0.090)), 0, 24, 14)
    p.add(roll, mat, "chest")
    pin = kit2.MB("pin")
    ellipsoid(pin, Vector(body.torso_ring(1.322, 0.030, 180)[0]), X * 0.019, Y * 0.008, Z * 0.019, 0, 16, 8)
    p.add(pin, clasp, "chest")


def strewn(p, mesh, count, mat, spots, size=0.036):
    """Stars of gold thread on a skirt made of rings of `count` points: each at (share of its length, share of the way round)."""
    rows = len(mesh.v) // count
    for index, (down, round_) in enumerate(spots):
        r, k = min(rows - 2, round(down * (rows - 1))), round(round_ * count) % count
        c, right, below = (Vector(mesh.v[i]) for i in (r * count + k, r * count + (k + 1) % count, (r + 1) * count + k))
        u, v = (right - c).normalized(), (c - below).normalized()
        out = u.cross(v).normalized()
        out = out if out.x * c.x + out.y * c.y > 0 else -out
        star = kit2.MB(f"star-{index}")
        big = size * (1.0 if index % 3 else 1.35)
        ring = [(math.sin(a) * q * big, math.cos(a) * q * big) for a, q in ((math.pi / 4 * i, 1.0 if i % 2 == 0 else 0.30) for i in range(8))]
        ids = star.add([c + out * 0.0070] + [c + out * 0.0070 + u * x + v * y for x, y in ring])
        turn = -1 if u.cross(v).dot(out) > 0 else 1                       # its front looks away from the skirt
        for i in range(8):
            star.f.append((ids[0], *(ids[1 + i], ids[1 + (i + 1) % 8])[::turn]))
            star.m.append(0)
        p.add(star, mat, lambda q, w=mesh.w[r * count + k]: w)


def archmage(left="open", right="point", face="archmage"):
    """The archmage: very old, tall and lean, a robe of midnight blue with golden stars and a cape over it, a hat as wide as his shoulders, a white
    beard down to his belt."""
    p = Person("man", "slender", ("#f3cfb4", "#c48a78", "#dba896"), face, 1.06)
    robe, robe_ = p.cloth("archmage-robe", "#34498f", "#1d2958")
    cape, cape_ = p.cloth("archmage-cape", "#435ca8", "#263672")
    inner, inner_ = p.cloth("archmage-inner", "#efe6d2", "#a99bae")
    gold = add("archmage-gold", "#f0cb62", "#ab7c3c", figure=1.0, gloss=0.6)
    white = add("archmage-beard", "#f7f4f0", "#b4adc6", figure=1.0)
    shoe = add("archmage-shoe", "#7a4a35", "#46302f", figure=1.0)
    p.arms(left, right)
    p.trunk(inner, 1.20, 1.350, 0.010, 14)
    chest = p.trunk(robe, 0.955, 1.340, 0.018, 34, "robe")
    p.creases(chest, 72, body_folds(0.14, 1.0, 0.011), robe_)
    sleeve = p.along_arm(robe, 0.0, 0.86, 0.018, lambda t: 0.012 * math.sin(math.pi * min(1, t)) + 0.062 * max(0.0, t - 0.42) ** 1.5 * 2.2,
        closed=True, crumple=0.006, edge=gold)
    p.creases(sleeve, sleeve.round, SLEEVE, robe_, both=True)
    p.along_arm(inner, 0.66, 0.93, 0.011)
    p.boots(shoe, shoe, 0.20)
    skirt = p.hang(robe, 1.000, 0.075, lambda t: 0.016 + 0.105 * t ** 0.85, folds=9, depth=0.020, rows=34, edge=gold, count=108)
    p.creases(skirt, 108, skirt_folds(9, 0.019), robe_)
    strewn(p, skirt, 108, gold, ((0.30, 0.08), (0.44, 0.92), (0.55, 0.15), (0.68, 0.965), (0.80, 0.055), (0.36, 0.22), (0.74, 0.20), (0.86, 0.88),
        (0.60, 0.80), (0.52, 0.03)))
    p.trunk(gold, 0.985, 1.012, 0.030, 4, "belt")
    # A round cape over the shoulders, a golden edge, held by a clasp under the beard.
    round_ = body.torso_shell("cape", 1.120, 1.352, 0.034, 20, count=72)
    for i, v in enumerate(round_.v):
        t = (1.352 - v[2]) / 0.232
        round_.v[i] = Vector((v[0] * (1 + 0.42 * t ** 0.8), v[1] * (1 + 0.34 * t), v[2] - 0.010 * math.cos(6 * math.atan2(v[0], -v[1])) * t))
    for index in range(len(round_.f)):
        if min(round_.f[index]) // 72 <= 1:
            round_.m[index] = 1
    p.add(round_, [cape, gold], weights.trunk_weights)
    p.creases(round_, 72, body_folds(0.10, 0.9, 0.012), cape_)
    ring_of(p, gold, 1.342, 0.026, 0.0095, 0.0, "collar", 0, 1.0, "chest")
    p.add(hair.wreath(), white, "head")
    beard = hair.beard(4.3, 1.5, 1.3, 0.012)
    p.add(beard, white, old_beard(beard, 0.082))
    p.add(hair.brows(), white, "head")
    # The hat, its brim half as wide again as the witches'.
    hat = wizard_hat()
    study = people.study("man_head")
    crown = study.CH + study.HH * study.K
    tip = Matrix.Rotation(math.radians(-10), 3, "X") @ Matrix.Rotation(math.radians(6), 3, "Y")
    for i, v in enumerate(hat.v):
        v = Vector(v)
        r = math.hypot(v.x, v.y)
        if r > 0.104 and v.z < 0.06:
            v = Vector((v.x * (1 + 0.42 * (r - 0.104) / r), v.y * (1 + 0.30 * (r - 0.104) / r), v.z))
        hat.v[i] = tuple(tip @ (v * 1.03) + Vector((0, 0.008, crown - 0.050)))
    p.add(hat, [robe, gold], "head")
    del inner_
    return p


def reading(room):
    """By day he reads to the visitors: one hand on the page, a finger up where they must take heed, his eyes over the book on the boy."""
    p = archmage("open", "point")
    foot, top = sanctum.LECTERN, sanctum.LECTERN + Vector((0, 0, 1.03))
    him = Actor(p, foot + Vector((-0.53, 0.12, 0)), 40, short=0.006)
    him.body(hips=(0, 0, 0), hip=(2, 0, 0), trunk=(8, 0, 0), chest=(5, 0, 0), collar_L=(8, 12), collar_R=(8, 6))
    him.hand("L", top + Vector((-0.170, 0.140, 0.055)), (-0.3, 0.9, -0.5), (0.88, -0.30, 0.05), (0.10, -0.05, -1.0))
    him.hand("R", foot + Vector((-0.72, -0.28, 1.38)), (-0.5, 0.2, -1.0), (0.05, -0.35, 1.0), (0.90, 0.30, 0.06))
    for side, ahead in (("L", 0.075), ("R", 0.030)):                       # the tips of his shoes under the hem
        him.step(side, ahead)
    him.look(foot + Vector((0.17, -0.87, 1.40)), 4)
    him.put(room, "archmage")


def runecarver(left="grip", right="grip", face="runecarver"):
    """The runecarver: broad and brown, a black beard with grey in it braided under a silver ring, a lens on a band pushed up on his forehead,
    his sleeves rolled, a leather apron over an ochre shirt."""
    p = Person("man", "strong", ("#d9a37c", "#a06650", "#bd8268"), face, 0.99)
    shirt, shirt_ = p.cloth("carver-shirt", "#d8a648", "#8f6038")
    apron = add("carver-apron", "#8a5a40", "#4f3230", figure=1.0, kind="stone", mark="#7a4e38", mark_shade="#452b2a", strength=0.6)
    edge = add("carver-edge", "#6b4231", "#3e2627", figure=1.0)
    trousers = add("carver-trousers", "#5c6470", "#363a50", figure=1.0)
    boot = add("carver-boots", "#5e3f31", "#352326", figure=1.0)
    dark = add("carver-hair", "#4f4650", "#2b2434", figure=1.0)
    grey = add("carver-grey", "#8f8894", "#565064", figure=1.0)
    silver = add("carver-silver", "#dfe4ee", "#8d94ac", figure=1.0, gloss=0.8)
    p.arms(left, right)
    p.creases(p.trunk(shirt, 0.96, 1.352, 0.013, 34), 72, body_folds(0.16, 1.0, 0.011), shirt_)
    p.trunk(shirt, 1.342, 1.364, 0.019, 4)
    sleeve = p.along_arm(shirt, 0.0, 0.52, 0.017, lambda t: 0.015 * math.sin(math.pi * t), closed=True, crumple=0.007)
    p.creases(sleeve, sleeve.round, SLEEVE[:2] + SLEEVE[3:], shirt_, both=True)
    p.along_arm(shirt, 0.48, 0.565, 0.025, lambda t: 0.005 * math.sin(math.pi * t))
    p.trousers(trousers, 0.16, 0.016)
    p.boots(boot, edge, 0.30)
    p.hang(apron, 1.015, 0.62, lambda t: 0.020 + 0.090 * t ** 0.7, reach=80, folds=5, depth=0.010, edge=edge)
    people.bib(p, apron, edge, 1.026, 1.240, 0.024, (60, 46))
    p.trunk(edge, 0.992, 1.028, 0.032, 5, "belt")
    study = people.study("man_head")
    p.add(study.cap_mesh(), dark, "head")
    p.add(study.hair_mesh(), dark, "head")
    p.add(hair.beard(1.30, 1.10, 1.1), dark, "head")
    H = study.H
    streak = kit2.MB("streak")                                                   # the grey in it, to both sides of the chin
    for side in (1, -1):
        a, b, c = (H(side * t, h, o) for t, h, o in ((20, 0.030, 0.014), (18, 0.008, 0.024), (14, 0.004, 0.026)))
        tip = Vector((side * 0.020, c[0].y * 0.94, study.CH - 0.085))
        hair.lock(streak, [a, b, (b[0].lerp(tip, 0.55) + b[1] * 0.010, b[1]), (tip, b[1])], 0.017, 0.010, rings=18, taper=0.5, root=0.3)
    p.add(streak, grey, "head")
    braid = kit2.MB("braid")
    root = Vector((0, H(0, 0.006, 0.022)[0].y * 0.96, study.CH - 0.075))
    for k in range(5):
        ellipsoid(braid, root + Vector((0.0045 * (1 if k % 2 else -1), 0.002 * k, -0.017 * k)), X * 0.0165, Y * 0.0145, Z * 0.0125, 0, 12, 7)
    p.add(braid, dark, "head")
    clasp = kit2.MB("clasp")
    ellipsoid(clasp, root + Vector((0, 0.009, -0.086)), X * 0.0150, Y * 0.0145, Z * 0.0085, 0, 14, 7)
    p.add(clasp, silver, "head")
    # The band with the lens he lets down over one eye for the fine lines.
    band = kit2.MB("lens-band")
    sweep(band, [H(5 * k, 0.158 - 0.020 * smoothstep(50, 170, abs((5 * k + 180) % 360 - 180)), 0.024)[0] for k in range(73)], [Z] * 73,
        lambda i: oval(0.0085, 0.0050, 10))
    p.add(band, edge, "head")
    lens = kit2.MB("lens")
    c, n = H(-20, 0.166, 0.034)
    u = n.cross(Z).normalized()
    v = u.cross(n)
    sweep(lens, [c + (u * math.cos(a) + v * math.sin(a)) * 0.0215 for a in (2 * math.pi * k / 24 for k in range(25))], [n] * 25,
        lambda i: oval(0.0085, 0.0042, 8), cap_start=False, cap_end=False)
    p.add(lens, silver, "head")
    glass = kit2.MB("lens-glass")
    ellipsoid(glass, c, u * 0.0200, v * 0.0200, n * 0.0050, 0, 18, 8)
    p.add(glass, add("carver-lens", "#cfeaf6", "#7fa4c8", figure=1.0, gloss=0.8), "head")
    return p


STOOL = 0.50


def carving(room):
    """By day he sits at the bench and cuts a rune into a stone on its bag of sand: chisel in the left hand, the mallet lifted in the right."""
    p = runecarver()
    stone = sanctum.CARVED
    at = Vector((stone.x - 0.06, 7.62, 0))
    size = p.size
    him = Actor(p, at, 6, short=0.006)
    him.body(hips=(0, 0, STOOL + 0.085 - 0.88 * size), hip=(6, 0, 0), trunk=(18, 0, 0), chest=(12, 0, 0), collar_L=(12, 14), collar_R=(12, 16))
    for side, s in (("L", 1), ("R", -1)):
        him.foot(side, (at.x + s * 0.20, at.y - 0.38, 0.105), (0.25 * s, -1, 0.6), 10 * s)
    cut = stone + Vector((0.030, 0.090, 0.150))
    chisel = Vector((-0.55, 0.20, 0.81)).normalized()                    # leaning toward the mallet, which comes down along it
    him.grip("L", cut + chisel * 0.135, (0.9, 0.35, -0.5), (-0.80, -0.60, 0.10), chisel)
    mallet = cut + chisel * 0.405
    handle = Vector((-0.83, 0.0, -0.56)).normalized()
    him.grip("R", mallet + handle * 0.200, (-0.9, 0.30, -0.4), (0.10, -0.95, 0.25), handle, -1)
    him.look(cut + Vector((0.05, -0.35, 0.16)), 3)
    him.put(room, "runecarver")
    sanctum.magic.rune_stone(room, Matrix.Translation(stone + Vector((0, 0.030, 0.0))) @ place(tip=-52), "wind", 0.185, 9, 0.80)
    s = Shape("chisel", 1)
    tube(s, [cut, cut + chisel * 0.10], lambda t: 0.0045 + 0.004 * t, 8, M.steel, 4, tint=0.0)
    tube(s, [cut + chisel * 0.10, cut + chisel * 0.235], lambda t: 0.0125 + 0.003 * math.sin(math.pi * t), 10, M.wood, 8, tint=0.0)
    lathe(s, [(0.0150, -0.006), (0.0165, 0.0), (0.0150, 0.006)], Matrix.Translation(cut + chisel * 0.228) @
        Z.rotation_difference(chisel).to_matrix().to_4x4(), 12, M.brass, tint=0.0)
    room.put(s)
    s = Shape("mallet", 1)
    held = him.held("R").translation
    way = (mallet - held).normalized()
    tube(s, [held - way * 0.075, mallet], 0.0115, 9, M.wood, 4, tint=0.0)
    cross = (chisel - way * chisel.dot(way)).normalized()                # its face square to the chisel
    timber(s, mallet - cross * 0.075, mallet + cross * 0.075, 0.070, 0.082, up=way, mat=M.beam, bevel=0.010, tint=0.0)
    room.put(s)
    s = Shape("carver-stool", 1)
    s.take(sanctum.wares.stool(STOOL, 0.18))
    room.put(s, place(at.x, at.y + 0.02, 0, turn=20))


def seeker(left="grip", right="open", face="seeker"):
    """The young woman from the road: brown, her black hair in one braid, a moss-green cloak over a travelling dress of clay red."""
    p = Person("woman", "average", ("#c08a63", "#87543f", "#a56f54"), face, 0.99)
    cloak, cloak_ = p.cloth("seeker-cloak", "#6f8a4a", "#3f5540")
    dress, dress_ = p.cloth("seeker-dress", "#b9573f", "#722f38")
    shirt, shirt_ = p.cloth("seeker-shirt", "#f3e8d2", "#b2a0a8")
    hem = add("seeker-hem", "#e2b65a", "#966a3c", figure=1.0)
    shoe = add("seeker-shoe", "#6b4636", "#3c2729", figure=1.0)
    dark = add("seeker-hair", "#43333f", "#231a2a", figure=1.0)
    p.arms(left, right)
    p.trunk(shirt, 1.16, 1.345, 0.009, 20)
    sleeve = p.along_arm(shirt, 0.0, 0.90, 0.013, lambda t: 0.013 * math.sin(math.pi * min(1, t * 1.05)) ** 0.8, closed=True, crumple=0.0065)
    p.creases(sleeve, sleeve.round, SLEEVE, shirt_, both=True)
    p.along_arm(hem, 0.875, 0.915, 0.012)
    chest = p.trunk(dress, 0.955, 1.235, 0.013, 26, "bodice")
    p.creases(chest, 72, body_folds(0.14, 1.0, 0.010), dress_)
    p.boots(shoe, shoe, 0.24)
    skirt = p.hang(dress, 1.000, 0.10, lambda t: 0.006 + 0.105 * t ** 0.85, folds=9, depth=0.020, rows=32, edge=hem, count=108)
    p.creases(skirt, 108, skirt_folds(9, 0.018), dress_)
    p.trunk(shoe, 0.985, 1.018, 0.022, 4, "belt")
    p.add(people.woman_head.cap_mesh(), dark, "head")
    long_cloak(p, cloak, cloak_, hem)
    locks, ribbon = hair.tied(1)
    p.add(locks, dark, hair.falls(1.37, 1.27))
    p.add(ribbon, hem, "head")
    return p


def asking(room):
    """She listens, one hand on the boy's shoulder, in the other the stick she cut for a staff."""
    p = seeker("grip", "open")
    foot = sanctum.LECTERN
    her = Actor(p, foot + Vector((0.86, 0.20, 0)), -40)
    stick = foot + Vector((1.11, -0.08, 0))
    her.body(hips=(0, 0, 0), hip=(1, 0, 2), trunk=(3, 0, -1), chest=(1, 0, 0), collar_L=(4, 6), collar_R=(2, 6))
    her.grip("L", stick + Vector((0.004, 0, 1.03)), (0.6, 0.3, -1.0), (-0.10, -0.95, 0.25), Z)
    her.hand("R", foot + Vector((0.55, -0.03, 1.10)), (0.3, -0.6, -0.8), (-0.75, -0.62, 0.05), (0.05, -0.10, -1.0))
    her.look(foot + Vector((-0.41, -0.07, 1.62)), 4)
    her.put(room, "seeker")
    s = Shape("cut-stick", 1)
    bark = add("cut-stick", "#9a7350", "#5b4036", kind="wood", mark="#836043", mark_shade="#4c352f", strength=0.7)
    line = [stick, stick + Vector((0.012, 0.004, 0.45)), stick + Vector((-0.010, 0, 0.90)), stick + Vector((0.004, 0, 1.12)),
        stick + Vector((0.004, 0.004, 1.42))]
    tube(s, line, lambda t: 0.0175 - 0.004 * t, 10, bark, 24, tint=0.0)
    top = line[-1]
    tube(s, [top - Z * 0.03, top + Vector((0.045, 0, 0.06)), top + Vector((0.055, 0.01, 0.15))], lambda t: 0.0125 * (1 - 0.6 * t), 8,
        bark, 12, tint=0.0)
    tube(s, [top - Z * 0.03, top + Vector((-0.040, 0, 0.05)), top + Vector((-0.030, -0.01, 0.12))], lambda t: 0.0120 * (1 - 0.6 * t), 8, bark, 12,
        tint=0.0)
    sanctum.wares.leaf(s, top + Vector((0.052, 0, 0.12)), Vector((0.7, -0.3, 0.6)), 0.075, M["herb"], 0.62)
    sanctum.wares.leaf(s, top + Vector((-0.032, 0, 0.10)), Vector((-0.7, -0.3, 0.5)), 0.065, M["herb"], 0.62)
    room.put(s)


def lad(left="open", right="open", face="tower-boy"):
    """The boy she brought: nine, straw-haired, a blue tunic, a red scarf twice round his neck."""
    p = Person("man", "slender", ("#fbdcc4", "#db9d88", "#eab4a2"), face, 0.735, 1.30, 1.30)
    p.child()
    shirt, shirt_ = p.cloth("lad-shirt", "#f1e6cd", "#ae9ca4")
    tunic, tunic_ = p.cloth("lad-tunic", "#4f86b4", "#2f4f7c")
    trousers = add("lad-trousers", "#8c6a4c", "#523a39", figure=1.0)
    boot, cuff = add("lad-boots", "#6b4636", "#3c2729", figure=1.0), add("lad-cuffs", "#8c6248", "#54393a", figure=1.0)
    straw = add("lad-hair", "#e8bd68", "#a07448", figure=1.0)
    red, red_ = p.cloth("lad-scarf", "#cf4438", "#842638")
    p.arms(left, right)
    p.trunk(shirt, 0.96, 1.350, 0.010, 34)
    sleeve = p.along_arm(shirt, 0.0, 0.86, 0.015, lambda t: 0.014 * math.sin(math.pi * min(1, t * 1.05)) ** 0.8, closed=True, crumple=0.007)
    p.creases(sleeve, sleeve.round, SLEEVE, shirt_, both=True)
    chest = p.trunk(tunic, 0.955, 1.325, 0.018, 34, "tunic")
    p.creases(chest, 72, body_folds(0.14, 1.0, 0.011), tunic_)
    p.trousers(trousers, 0.20, 0.014)
    p.boots(boot, cuff, 0.26)
    skirt = p.hang(tunic, 1.000, 0.76, lambda t: 0.014 + 0.050 * t, folds=7, depth=0.012, rows=14, count=98)
    p.creases(skirt, 98, skirt_folds(7, 0.013), tunic_)
    p.trunk(cuff, 0.985, 1.016, 0.026, 4, "belt")
    for k, (z, out, tilt) in enumerate(((1.345, 0.030, 0.010), (1.372, 0.018, -0.006))):
        ring_of(p, red, z, out, 0.020, tilt, f"scarf-{k}", 0, 1.0, "chest")
    end = kit2.MB("scarf-end")
    root = Vector(body.torso_ring(1.338, 0.046, 180)[12])
    path, _ = spline_path([root, root + Vector((0.012, -0.012, -0.070)), root + Vector((0.020, -0.006, -0.165))], 14)
    sweep(end, path, Y, lambda i: oval(0.007, 0.026 + 0.006 * i / 13, 12))
    p.add(end, red, weights.trunk_weights)
    del red_
    study = people.study("man_head")
    p.add(study.cap_mesh(), straw, "head")
    p.add(study.hair_mesh(), straw, "head")
    return p


def wondering(room):
    """He has forgotten to shut his mouth: both hands hooked over the lectern's upper edge, his chin up."""
    p = lad("grip", "grip")
    foot = sanctum.LECTERN
    him = Actor(p, foot + Vector((0.46, -0.16, 0)), -76)
    him.body(hips=(0, 0, 0.020), hip=(2, 0, 0), trunk=(6, 0, 0), chest=(2, 0, 0), collar_L=(12, 10), collar_R=(10, 10))
    along = Vector((0.242, 0.970, 0))                                    # the board's upper edge runs so
    near, far = sanctum.boy_hands()
    him.grip("L", near, (0.5, -0.7, -0.6), (-0.45, 0.05, 0.89), along)
    him.grip("R", far, (0.5, 0.7, -0.6), (-0.45, 0.05, 0.89), -along)
    him.given["heel.L"] = him.given["heel.R"] = 0.0
    him.look(foot + Vector((-0.39, 0.0, 1.66)), 3)
    him.put(room, "tower-boy")


def build(room, hour):
    """By day the archmage reads to two visitors and the runecarver cuts a stone. The other hours' scenes come later: until then the room by
    itself."""
    if hour == "day":
        reading(room)
        asking(room)
        wondering(room)
        carving(room)
