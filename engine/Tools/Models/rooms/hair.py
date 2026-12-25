# Hair for the people in the rooms (GM6 step C2), laid lock by lock on the study's heads (anime/head.py, anime-study/man_head.py): what the
# shops' people wear beside the study's own long hair and boy's crop. Each returns a mesh whose points a rule of bones carries.
import math

from mathutils import Vector

import people
from kit import Curve1, kit2, smoothstep

woman, lock = people.woman_head, people.woman_head.lock


def fringe(mb, rows, H, HX, theta_for_x, top=0.2262, R=None, wide=1.0):
    """Pointed locks from the crown over the forehead: each (x at three heights and at its tip, the tip's height, its width)."""
    for (x1, x2, x3, xt), tip, width in rows:
        turn = math.degrees(theta_for_x(x1, (R or woman.R)(0.205)))
        anchors = [H(turn, top, 0.009), H(turn, 0.205, 0.013), HX(x2, 0.168, 0.016), HX(x3, 0.132, 0.014), HX(xt, tip, 0.008)]
        lock(mb, anchors, width * wide, 0.0095, rings=26, taper=0.45)


def swept(side=1):
    """A fringe combed to one side (`side` 1: from her right over to her left)."""
    s = side
    return [((-0.030 * s, -0.012 * s, 0.014 * s, 0.030 * s), 0.112, 0.034), ((-0.036 * s, -0.030 * s, -0.012 * s, 0.004 * s), 0.108, 0.034),
            ((-0.040 * s, -0.046 * s, -0.040 * s, -0.030 * s), 0.106, 0.032), ((-0.044 * s, -0.060 * s, -0.062 * s, -0.058 * s), 0.096, 0.030),
            ((-0.024 * s, 0.006 * s, 0.040 * s, 0.056 * s), 0.108, 0.034), ((-0.018 * s, 0.028 * s, 0.060 * s, 0.072 * s), 0.092, 0.032)]


def bob(length=0.030, parting=1):
    """Short hair to the jaw: a combed fringe, locks round the head that curve in at their ends."""
    mb = kit2.MB("bob")
    H, HX, R = woman.H, woman.HX, woman.R
    fringe(mb, swept(parting), H, HX, woman.theta_for_x)
    turns = [62, 76, 90, 104, 118, 132, 146, 160, 174, 188, 202, 216, 230, 244, 258, 272, 286, 298]
    for layer, (off, low, wide) in enumerate(((0.012, length, 0.050), (0.019, length + 0.022, 0.044))):
        for i, turn in enumerate(turns):
            if layer and i % 2 == 0:
                continue
            low_ = low + (0.014 if i % 2 else 0.0) + 0.010 * math.cos(math.radians(turn))
            side = 6 if turn < 180 else -6
            anchors = [H(turn, 0.2262, 0.009), H(turn, 0.190, off + 0.004), H(turn, 0.140, off + 0.010), H(turn + side * 0.3, 0.090, off + 0.013),
                H(turn + side, max(low_ + 0.022,
                0.012), off + 0.010), (H(turn + side * 1.6, 0.012, off - 0.002)[0] + Vector((0, 0, low_ - 0.022)), H(turn, 0.03, 0)[1])]
            lock(mb, anchors, wide, 0.0125, rings=30, taper=0.30)
    return mb


def tied(side=1):
    """Hair combed back and tied at the nape: a fringe, locks over the ears, the tail in locks down the back. Returns (hair, the ribbon)."""
    mb = kit2.MB("tied")
    H, HX = woman.H, woman.HX
    fringe(mb, swept(side), H, HX, woman.theta_for_x)
    knot = H(180, 0.085, 0.030)[0]
    for i, turn in enumerate((58, 74, 90, 108, 128, 150, 172, 194, 214, 234, 254, 270, 286, 302)):
        back = 180 + (turn - 180) * 0.35
        anchors = [H(turn, 0.2262, 0.009), H(turn + (180 - turn) * 0.10, 0.190, 0.013), H(turn + (180 - turn) * 0.34, 0.145, 0.016),
            H(back, 0.105, 0.018),
            (knot + Vector((0.010 * math.sin(math.radians(turn)), -0.004, 0.004)), H(180, 0.09, 0)[1])]
        lock(mb, anchors, 0.046, 0.0115, rings=28, taper=0.22)
    for s_ in (1, -1):                                                     # a loose lock before each ear
        anchors = [H(s_ * 60, 0.2262, 0.009), H(s_ * 64, 0.190, 0.014), H(s_ * 68, 0.130, 0.018), H(s_ * 64, 0.080, 0.016), H(s_ * 58, 0.042, 0.010)]
        lock(mb, anchors, 0.026, 0.009, rings=26, taper=0.45)
    for i in range(9):
        a = 2 * math.pi * i / 9
        out = Vector((0.020 * math.cos(a), 0.016 * math.sin(a), 0))
        long_ = 0.24 + 0.05 * ((i * 0.618) % 1)
        n = Vector((math.cos(a) * 0.5, 1, 0.2)).normalized()
        pts = [knot + out * 0.3, knot + out + Vector((0, 0.030, -0.030)), knot + out * 1.5 + Vector((0, 0.046, -0.11)),
            knot + out * 1.4 + Vector((0.006, 0.040, -long_ * 0.75)),
            knot + out * 0.6 + Vector((0.012, 0.026, -long_))]
        lock(mb, [(p, n) for p in pts], 0.034, 0.013, rings=26, taper=0.40, root=0.2)
    ribbon = kit2.MB("ribbon")
    kit2.ellipsoid(ribbon, knot + Vector((0, 0.016, -0.014)), Vector((0.024, 0, 0)), Vector((0, 0.020, 0)), Vector((0, 0, 0.013)), 0, 18, 10)
    return mb, ribbon


def plaits():
    """A girl's hair: a parting, a short fringe, two plaits that fall before the shoulders. Returns (hair, plaits, the bows)."""
    mb, braid, bows = kit2.MB("combed"), kit2.MB("plaits"), kit2.MB("bows")
    H, HX = woman.H, woman.HX
    fringe(mb, [((0.004, 0.010, 0.013, 0.012), 0.112, 0.028), ((-0.006, -0.013, -0.018, -0.018), 0.110, 0.028),
        ((0.014, 0.029, 0.038, 0.040), 0.108, 0.030),
        ((-0.015, -0.031, -0.042, -0.044), 0.108, 0.030), ((0.024, 0.047, 0.060, 0.066), 0.100, 0.028), ((-0.024, -0.047, -0.061, -0.068), 0.100,
            0.028)], H, HX, woman.theta_for_x)
    for s in (1, -1):
        root = H(s * 100, 0.060, 0.022)[0]
        for turn in (70, 84, 100, 118, 138, 160, 178):
            anchors = [H(s * turn, 0.2262, 0.009), H(s * (turn + (100 - turn) * 0.1), 0.185, 0.013),
                H(s * (turn + (100 - turn) * 0.45), 0.125, 0.016),
                (root + Vector((0, 0, 0.010)), H(s * 100, 0.07, 0)[1])]
            lock(mb, anchors, 0.046, 0.0115, rings=26, taper=0.25)
        line = [root, root + Vector((s * 0.014, -0.012, -0.045)), root + Vector((s * 0.010, -0.050, -0.110)),
            root + Vector((s * 0.000, -0.066, -0.180))]
        path, _ = kit2.spline_path(line, 10)
        for i, p in enumerate(path[:-1]):                                    # strands that cross: a fat lens leaning left, the next leaning right
            way = (path[i + 1] - p).normalized()
            lean = Vector((0.012 * (1 if i % 2 else -1), 0, 0))
            size = 0.021 * (1 - 0.35 * i / 9)
            kit2.ellipsoid(braid, p + way * 0.010 + lean * 0.35, (way * 0.8 + lean * 40).normalized() * size * 1.15, Vector((0, size * 0.85, 0)),
                (way * 0.8 + lean * 40).normalized().cross(Vector((0, 1, 0))) * size * 0.80, 0, 14, 8)
        end = path[-1]
        kit2.ellipsoid(bows, end, Vector((0.017, 0, 0)), Vector((0, 0.015, 0)), Vector((0, 0, 0.008)), 0, 14, 8)
        for q in (-1, 1):
            kit2.ellipsoid(bows, end + Vector((q * 0.020, -0.008, 0.004)), Vector((0.017, 0, q * 0.006)), Vector((0, 0.006, 0)),
                Vector((0, 0, 0.012)), 0, 12, 7)
        lock(braid, [(end + Vector((0, 0, z)), Vector((s, -0.5, 0))) for z in (0.0, -0.014, -0.030, -0.052)], 0.026, 0.018, rings=12, taper=0.6,
            root=0.2)
    return mb, braid, bows


def falls(top=1.395, low=1.30):
    """The rule for hair that hangs: the head's above, the chest's below."""
    def rule(q):
        t = smoothstep(top, low, q.z)
        return people.skeleton.blend([("head", 1 - t), ("chest", t)])
    return rule


def beard(long_=1.0, moustache=1.0, full=1.0, low=0.0):
    """A man's beard: locks from the jaw in three rows, a moustache over them. `long_`: 1 is the smith's hand's breadth; `low`: how much
    deeper it begins, so that more of the face is seen."""
    study = people.study("man_head")
    mb = kit2.MB("beard")
    H = study.H
    for row, (h0, length, count, reach, off) in enumerate(((0.052, 0.052, 13, 86, 0.004), (0.034, 0.066, 11, 72, 0.010),
            (0.022, 0.082, 8, 50, 0.014))):
        for i in range(count):
            a = -reach + 2 * reach * i / (count - 1)
            h = max(h0 - low, 0.006) + (0.030 if row == 0 else 0.0) * abs(a / reach) ** 2.2
            root, n0 = H(a, h, off)
            mid, n1 = H(a * 0.96, max(h - 0.028, 0.004), off + 0.012 * full)
            drop = length * long_ * (0.75 + 0.35 * math.cos(math.radians(a))) - 0.010 * (i % 2)
            tip = Vector((mid.x * (0.62 - 0.20 * min(1, long_ - 1)), mid.y * 0.90 - 0.004, study.CH - 0.012 - drop))
            lock(mb, [(root, n0), (mid, n1), (mid.lerp(tip, 0.6) + n1 * 0.008, n1), (tip, n1)], 0.034, 0.012, rings=16 if long_ < 1.4 else 24,
                taper=0.5, root=0.25)
    for side in (1, -1):
        a, b, c, d = (H(side * t, h - 0.12 * low, o) for t, h, o in ((2, 0.0415, 0.004), (18, 0.0390, 0.012),
            (34, 0.0290 - 0.004 * (moustache - 1), 0.014),
            (44, 0.0120 - 0.02 * (moustache - 1),
            0.018)))
        lock(mb, [a, b, c, d], 0.021 * moustache, 0.011, rings=16, taper=0.45, root=0.2)
        a, b, c = (H(side * t, h, o) for t, h, o in ((84, 0.112, 0.003), (84, 0.085, 0.006), (78, 0.050, 0.008)))
        lock(mb, [a, b, c], 0.026, 0.007, rings=14, taper=0.4, root=0.3)
    return mb


def moustache(size=1.0, curl=0.010):
    """A moustache by itself, its ends turned up by `curl`."""
    H = people.study("man_head").H
    mb = kit2.MB("moustache")
    for side in (1, -1):
        for low, off in ((0.0, 0.012), (0.004, 0.009)):
            anchors = [H(side * t, h - low, o) for t, h, o in ((1, 0.0420, 0.004), (16, 0.0385, off), (32, 0.0330, off + 0.003),
                (46, 0.0330 + curl, off + 0.008))]
            lock(mb, anchors, 0.017 * size, 0.010, rings=16, taper=0.35, root=0.3)
    return mb


def wreath():
    """What an old man has left: tufts over the ears and round the back of a bald head."""
    study = people.study("man_head")
    mb = kit2.MB("wreath")
    H = study.H
    for row, (h0, h1, off) in enumerate(((0.128, 0.070, 0.010), (0.108, 0.048, 0.014))):
        for i in range(12):
            turn = 78 + 204 * (i + 0.5 * row) / 12
            out = 0.030 if row == 0 else 0.022
            lean = 5 if i % 2 else -5
            anchors = [H(turn, h0, 0.002), H(turn + lean * 0.4, h0 - 0.014, off), H(turn + lean, (h0 + h1) / 2, off + out * 0.5),
                H(turn + lean * 1.5, h1, off + out)]
            lock(mb, anchors, 0.040, 0.012, rings=18, taper=0.5, root=0.25)
    return mb


def brows(mat_height=0.0):
    """Bushy brows that stand out from an old man's forehead."""
    study = people.study("man_head")
    mb = kit2.MB("brows")
    H, HX = study.H, study.HX
    for side in (1, -1):
        for x0, x1, h0, h1 in ((0.014, 0.036, 0.108, 0.1145), (0.022, 0.052, 0.111, 0.1115)):
            anchors = [HX(side * x0, h0, 0.003), HX(side * (x0 + x1) / 2, (h0 + h1) / 2 + 0.002, 0.008), HX(side * x1, h1, 0.006)]
            lock(mb, anchors, 0.011, 0.007, rings=12, taper=0.5, root=0.3)
    return mb
