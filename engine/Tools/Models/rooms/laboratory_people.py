# Who is in the castle city's Apothecary (GM6 step C2): only the one behind the counter, as in the old picture; an old master now, tall and thin
# and dark, white hair and a short white beard, in a robe of wine-red wool with silver stars. One drop falls from the glass rod into the
# flask held to the candle.
import math

from mathutils import Matrix, Vector

import body
import goods
import hair
import people
from emporium_people import ring_of
from kit import Shape, X, Y, Z, ellipsoid, kit2, lathe, oval, place, smoothstep, sweep, tube
from people import SLEEVE, Person, Pose, body_folds
from tones import add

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


def master(room):
    p = Person("man", "slender", ("#a8765a", "#6c4440", "#8a5c4c"), "alchemist", 1.07)
    robe, robe_ = p.cloth("master-robe", "#a8404f", "#642440")
    inner, inner_ = p.cloth("master-inner", "#d9dff0", "#8f95bc")
    silver = add("master-silver", "#e6e9f4", "#8f94b4", figure=1.0, gloss=0.6)
    sash, sash_ = p.cloth("master-sash", "#e0b04c", "#94663a")
    white = add("master-white", "#f3efe8", "#a8a2b8", figure=1.0)
    velvet = add("master-cap", "#8c3346", "#511c38", figure=1.0)
    p.arms(left="open", right="open")
    p.creases(p.trunk(inner, 0.96, 1.352, 0.010, 34), 72, body_folds(0.12, 1.0, 0.010), inner_)
    p.trunk(inner, 1.342, 1.372, 0.020, 5)
    long_ = body.torso_shell("robe", 0.93, 1.345, 0.024, 40, count=72)
    gap = lambda i: ((i // 72) - 14) * 0.26                                       # noqa: E731, how far the robe stands open on this row
    front = {i for i in range(len(long_.f)) if i // 72 >= 14 and (i % 72 < 2 + gap(i) or i % 72 > 69 - gap(i))}
    long_.m = [m for i, m in enumerate(long_.m) if i not in front]
    long_.f = [f for i, f in enumerate(long_.f) if i not in front]
    p.add(long_, robe, weights.trunk_weights)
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


def build(room, hour):
    master(room)

