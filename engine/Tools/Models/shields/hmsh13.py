# hmsh13.py: Hellmade's shields (GM3 step 13, the manager's scratch; the user's answers, 2026-12-13: Q127 flame-cut rims,
# ordinary kite, tower and round outlines, each rim cut as a ring of flame tongues licking in over the face, a ruby boss;
# Q128 the crimson enamel field at every rarity, the ladder adding only the gold and the gems). One shape, more finish
# (with Q124's ladder): common the crimson field in a steel flame rim round a steel boss; uncommon the flame rim gold and a
# gold ring round the boss; rare gold scrolls curling up from under the boss and the ruby in its gold lozenge on the boss;
# epic two horns of black horn rising from the boss and a row of gold lozenges set with rubies; legendary a gold flame
# over the boss and the rim's tongues with glowing hearts. Built in the shield socket's frame as sh13's (its Bow, slab
# and grip helpers); everything symmetric about the shield's middle line.
import math

from mathutils import Vector

import forge as F
import hm13
import itemkit as K
import sh13
from dwsh13 import dense
from itemkit import IM, ROT, smoothstep
from sh13 import Bow, grip_back, laid, slab_bowed

MAKER = "hellmade"
K.material("hm.field", "#a8223e", "#5c0d20", band=0.30)      # crimson enamel


def materials(tier):
    m = sh13.materials(tier, MAKER)
    plate = F.Part(f"hmplate{tier}", MAKER, sh13.METAL_LADDER[tier], tier)
    m["field"] = "hm.field"
    m["rim"] = m["steel"] if tier == 0 else m["gold"]
    m["boss"] = m["steel"]
    m["horn"] = plate.m("accent")
    m["glow"] = plate.m("rune")
    return m


# ------------------------------------------------------------------------------------------------ the flame rim

def _loop_from_top(outline, step=0.004):
    """The outline densely, starting at its top's middle (the least v near u 0), and each point's share of the way
    round from there, mirrored (0 at the top, 1 at the bottom on either side)."""
    pts = dense(outline, step)
    vmin = min(v for u, v in pts)
    start = min((i for i in range(len(pts)) if pts[i][1] < vmin + 0.012), key=lambda i: abs(pts[i][0]))
    pts = pts[start:] + pts[:start]
    run = [0.0]
    for a, b in zip(pts, pts[1:] + pts[:1]):
        run.append(run[-1] + math.hypot(b[0] - a[0], b[1] - a[1]))
    total = run[-1]
    shares = [(s / (total / 2) if s <= total / 2 else (total - s) / (total / 2)) for s in run[:-1]]
    return pts, shares


def _inward(pts):
    n = len(pts)
    area = sum(pts[i][0] * pts[(i + 1) % n][1] - pts[(i + 1) % n][0] * pts[i][1] for i in range(n))
    sign = 1.0 if area > 0 else -1.0
    raw = []
    for i in range(n):
        a, b = Vector(pts[i - 2]), Vector(pts[(i + 2) % n])
        e = (b - a).normalized()
        raw.append(Vector((-e.y, e.x)) * sign)
    smooth = []
    for i in range(n):
        s = Vector((0.0, 0.0))
        for d in range(-4, 5):
            s += raw[(i + d) % n]
        smooth.append(s.normalized())
    return smooth


def flame_rim(m, bow, outline, base, reach, tongues, lift, tier, name, thick=0.010, rows=5, tip=False):
    """The rim: a band round the outline whose inner edge is cut as flame tongues licking in over the field (`tongues`
    on each side from the top to the foot, leaning toward the foot), its outer edge rolled; steel at common, gold from
    uncommon; the tongues' hearts alight at legendary."""
    im = IM(name)
    pts, shares = _loop_from_top(outline)
    inward = _inward(pts)
    cu = sum(u for u, v in pts) / len(pts)
    cv = sum(v for u, v in pts) / len(pts)
    offs = []
    for (u, v), x in zip(pts, shares):
        room = math.hypot(u - cu, v - cv) * 0.42
        o = base + reach * hm13.tongue(x, tongues)
        if tip:                 # the kite's point: the two sides' rims meet in gold, no crimson left between them
            o = max(o, (base + reach * 1.15) * smoothstep(0.90, 0.95, x))
        offs.append(min(o, room))

    def at(k, f, l):
        u, v = pts[k]
        n = inward[k]
        return bow(u + n.x * offs[k] * f, v + n.y * offs[k] * f, l)
    front = [im.add([at(k, j / (rows - 1), lift) for k in range(len(pts))]) for j in range(rows)]
    back = [im.add([at(k, j / (rows - 1), lift - thick) for k in range(len(pts))]) for j in range(rows)]
    for a, b in zip(front, front[1:]):
        im.bridge(a, b, m["rim"])
    for a, b in zip(back, back[1:]):
        im.bridge(b, a, m["rim"])
    im.bridge(back[0], front[0], m["rim"])
    im.bridge(front[-1], back[-1], m["rim"])
    K.tube(im, [bow(u, v, lift - thick * 0.35) for u, v in pts + pts[:1]], thick * 0.62, seg=8, mat=m["rim"], caps=False)
    if tier >= 4:
        n = len(pts)
        for side in (1, -1):
            for i in range(tongues):
                ks = [k for k in range(n) if (k <= n // 2) == (side == 1) and (i + 0.36) / tongues <= shares[k] <= (i + 0.82) / tongues]
                if len(ks) < 3:
                    continue
                ks.sort(key=lambda k: shares[k])
                grid = []
                for j in range(4):
                    f = j / 3
                    row = []
                    for k in ks:
                        o0, o1 = base * 0.55, base + reach * hm13.tongue(shares[k], tongues) * 0.70
                        o = min(o0 + (o1 - o0) * f, offs[k] - 0.003)
                        u, v = pts[k]
                        nn = inward[k]
                        row.append(bow(u + nn.x * o, v + nn.y * o, lift + 0.0012))
                    grid.append(im.add(row))
                for a, b in zip(grid, grid[1:]):
                    im.bridge(a, b, m["glow"], closed=False)
    return im


# ------------------------------------------------------------------------------------------------ the boss and the work

def boss(m, bow, u, v, radius, tier, name):
    """The round boss (steel): a gold ring round its foot from uncommon; the ruby in its gold lozenge on its crown from
    rare; two horns of black horn rising from its sides from epic."""
    im = IM(name)
    tall = radius * 0.42
    profile = [(0.0, tall), (radius * 0.50, tall * 0.95), (radius * 0.82, tall * 0.68), (radius * 0.97, tall * 0.28), (radius, 0.0), (0.0, 0.0)]
    frame = laid(bow, u, v, 0.0) @ ROT("X", 90)
    K.lathe(im, profile, seg=48, mat=m["boss"], axis_matrix=frame)
    K.torus(im, radius, 0.0042, m["gold"] if tier >= 1 else m["boss"], seg=48, around=8, matrix=frame)
    if tier >= 2:
        seat = IM(name + "-seat")
        seat.merge(hm13.ruby_lozenge(m, radius * 0.62, radius * 0.86, name + "-ruby"), laid(bow, u, v, tall * 0.92))
        im.merge(seat)
    return im


def horns(m, bow, u, v, radius, name):
    """Two horns of black horn lying on the face, rising from the boss's sides and curving out and up (epic)."""
    im = IM(name)
    for sign in (-1, 1):
        base = Vector((sign * radius * 0.82, 0.0, -radius * 0.10))
        tip = Vector((sign * radius * 1.75, 0.0, radius * 1.30))
        mid = (base + tip) / 2 + Vector((sign * radius * 0.55, 0.0, -radius * 0.30))
        spine = []
        for i in range(15):
            t = i / 14
            spine.append(((1 - t) ** 2 * base + 2 * t * (1 - t) * mid + t * t * tip))
        widths = [radius * 0.34 * (1 - i / 14) ** 0.8 + 0.0008 for i in range(15)]
        flat = IM("horn")
        K.slab(flat, K.ribbon_outline([(p.x, p.z) for p in spine], widths), 0.0090, 0.0024, mat=m["horn"], y=-0.0045)
        im.merge(flat, laid(bow, u, v, 0.0030))
    return im


def scrolls(m, bow, anchors, lift, name, hook=0.026, way=1):
    """A pair of gold scrolls, mirrored about the middle line: a line through the anchors [(u, v)] (the right one),
    hooked at its end into a spiral curling toward the middle, closed with a bead."""
    im = IM(name)
    run = K.curve_points(anchors, 40)
    (ua, va), (ub, vb) = run[-2], run[-1]
    a = math.atan2(vb - va, ub - ua)
    turn = -way
    cx, cz = ub - turn * hook * math.sin(a), vb + turn * hook * math.cos(a)
    spiral = hm13.spiral((cx, cz), hook, 0.80, math.degrees(math.atan2(vb - cz, ub - cx)), way=turn, tight=0.30)
    pts = list(run) + spiral[1:]
    for sign in (1, -1):
        line = [bow(sign * u, v, lift) for u, v in pts]
        K.tube(im, line, 0.0046, seg=8, mat=m["gold"], flat=0.50, reference=(0, 0, 1))
        K.bead(im, line[-1], 0.0068, m["gold"], seg=10)
        K.bead(im, line[0], 0.0046, m["gold"], seg=10)
    return im


def lozenges(m, bow, places, lift, name):
    """Gold lozenges set with rubies at [(u, v, size)] (epic)."""
    im = IM(name)
    for u, v, size in places:
        im.merge(hm13.ruby_lozenge(m, size * 0.74, size, name + "-l"), laid(bow, u, v, lift))
    return im


def flame_over(m, bow, u, v, tall, lift, name):
    """A gold flame standing up the face from (u, v), its heart alight (legendary)."""
    im = IM(name)
    im.merge(hm13.gold_flame(m, tall, tall * 0.56, name + "-f"), laid(bow, u, v, lift))
    return im


# ------------------------------------------------------------------------------------------------ the three

def _kite_outline():
    wide, high = 0.50, 0.90
    pts = []
    half = wide / 2
    for i in range(17):
        t = i / 16
        pts.append((-half + 2 * half * t, -0.050 * math.sin(math.pi * t)))
    for i in range(1, 25):
        t = i / 24
        w = half * (1 - t ** 1.9) * (1 + 0.10 * math.sin(math.pi * min(t / 0.45, 1.0)))
        pts.append((w, high * t))
    for i in range(23, 0, -1):
        t = i / 24
        w = half * (1 - t ** 1.9) * (1 + 0.10 * math.sin(math.pi * min(t / 0.45, 1.0)))
        pts.append((-w, high * t))
    return pts


def kite(tier):
    """The ordinary kite: its top arched a little, its sides swelling and drawing in to the point."""
    m = materials(tier)
    high = 0.90
    bow = Bow(0.62, 0.090, top_v=0.30 * high)
    outline = _kite_outline()
    vb, rb = 0.320, 0.064
    parts = []
    face = IM("hm.kite-face")
    slab_bowed(face, dense(sh13.scaled(outline, 0.985, (0.0, 0.30 * high)), 0.025), bow, 0.0, 0.016, m["field"], (0.0, 0.30 * high),
               side=m["steel"])
    parts.append(face)
    parts.append(flame_rim(m, bow, outline, 0.014, 0.052, 13, 0.0040, tier, "hm.kite-rim", tip=True))
    parts.append(boss(m, bow, 0.0, vb, rb, tier, "hm.kite-boss"))
    if tier >= 2:
        parts.append(scrolls(m, bow, [(0.040, vb + 0.092), (0.104, vb + 0.070), (0.142, vb - 0.002), (0.134, vb - 0.090), (0.096, vb - 0.150)],
                             0.0016, "hm.kite-scrolls"))
    if tier >= 3:
        parts.append(horns(m, bow, 0.0, vb, rb, "hm.kite-horns"))
        parts.append(lozenges(m, bow, [(0.0, vb + 0.128, 0.036), (0.0, vb + 0.190, 0.031), (0.0, vb + 0.246, 0.026), (0.0, vb + 0.296, 0.021)],
                              0.0020, "hm.kite-lozenges"))
    if tier >= 4:
        parts.append(flame_over(m, bow, 0.0, vb - rb - 0.010, 0.100, 0.0020, "hm.kite-flame"))
    back = IM("hm.kite-grip")
    grip_back(back, m, bow, 0.24, 0.44, -0.016)
    parts.append(back)
    return parts


def _tower_outline(wide=0.58, high=1.08, r=0.05):
    half = wide / 2
    pts = []
    cs = [((half - r, r), -90), ((half - r, high - r), 0), ((-half + r, high - r), 90), ((-half + r, r), 180)]
    for (cu, cv), start in cs:
        for j in range(7):
            a = math.radians(start + 90 * j / 6)
            pts.append((cu + r * math.cos(a), cv + r * math.sin(a)))
    return pts


def tower(tier):
    """The ordinary tower: a tall rounded oblong."""
    m = materials(tier)
    wide, high = 0.58, 1.08
    bow = Bow(0.42, 0.092, top_v=0.45 * high)
    outline = _tower_outline(wide, high)
    vb, rb = high * 0.44, 0.074
    parts = []
    face = IM("hm.tower-face")
    slab_bowed(face, dense(sh13.scaled(outline, 0.988, (0.0, high / 2)), 0.025), bow, 0.0, 0.018, m["field"], (0.0, high / 2), side=m["steel"])
    parts.append(face)
    parts.append(flame_rim(m, bow, outline, 0.016, 0.058, 17, 0.0040, tier, "hm.tower-rim"))
    parts.append(boss(m, bow, 0.0, vb, rb, tier, "hm.tower-boss"))
    if tier >= 2:
        parts.append(scrolls(m, bow, [(0.046, vb + 0.110), (0.130, vb + 0.090), (0.176, vb + 0.000), (0.168, vb - 0.110), (0.118, vb - 0.190)],
                             0.0016, "hm.tower-scrolls", hook=0.030))
    if tier >= 3:
        parts.append(horns(m, bow, 0.0, vb, rb, "hm.tower-horns"))
        below = [(0.0, vb + 0.150 + 0.070 * i, 0.040 - 0.003 * i) for i in range(5)]
        parts.append(lozenges(m, bow, below, 0.0020, "hm.tower-lozenges"))
    if tier >= 4:
        parts.append(flame_over(m, bow, 0.0, vb - rb - 0.012, 0.150, 0.0020, "hm.tower-flame"))
    back = IM("hm.tower-grip")
    grip_back(back, m, bow, high * 0.40, high * 0.60, -0.018)
    parts.append(back)
    return parts


class Dome:
    """The buckler's face: (u across, v down from the middle, lift) on a shallow dome in the socket's frame (as sh13's
    buckler: its face 0.070 out from the arm)."""

    curve = 10.0

    def __init__(self, radius, rise):
        self.radius, self.rise = radius, rise

    def __call__(self, u, v, lift=0.0):
        r = math.hypot(u, v)
        h = self.rise * max(1 - (r / self.radius) ** 2, 0.0) ** 0.9
        return Vector((-v, -u, 0.070 + h + lift))


def buckler(tier):
    """The ordinary round buckler: a shallow dome round the boss."""
    m = materials(tier)
    R = 0.175
    bow = Dome(R, 0.034)
    outline = [(R * math.sin(2 * math.pi * k / 96), -R * math.cos(2 * math.pi * k / 96)) for k in range(96)]
    rb = 0.050
    parts = []
    face = IM("hm.buckler-face")
    slab_bowed(face, sh13.scaled(outline, 0.99, (0.0, 0.0)), bow, 0.0, 0.006, m["field"], (0.0, 0.0),
               shares=(0.86, 0.72, 0.58, 0.44, 0.30, 0.16), side=m["steel"])
    parts.append(face)
    parts.append(flame_rim(m, bow, outline, 0.011, 0.032, 9, 0.0030, tier, "hm.buckler-rim", thick=0.008))
    parts.append(boss(m, bow, 0.0, 0.0, rb, tier, "hm.buckler-boss"))
    if tier >= 2:
        parts.append(scrolls(m, bow, [(0.018, 0.072), (0.064, 0.064), (0.090, 0.012), (0.080, -0.044)], 0.0014, "hm.buckler-scrolls", hook=0.016))
    if tier >= 3:
        parts.append(horns(m, bow, 0.0, 0.0, rb * 0.92, "hm.buckler-horns"))
        parts.append(lozenges(m, bow, [(0.0, 0.088, 0.026), (0.0, 0.122, 0.020)], 0.0016, "hm.buckler-lozenges"))
    if tier >= 4:
        parts.append(flame_over(m, bow, 0.0, -rb - 0.006, 0.060, 0.0016, "hm.buckler-flame"))
    grip = IM("hm.buckler-grip")
    K.tube(grip, [(0.0, -0.06, 0.066), (0.0, -0.03, 0.040), (0.0, 0.03, 0.040), (0.0, 0.06, 0.066)], 0.0090, seg=10, mat=m["grip"])
    parts.append(grip)
    return parts


SHIELDS = {"kite-shield": kite, "tower-shield": tower, "buckler": buckler}
