# ctsh13.py: the Church of Talos's shields (GM3 step 13, the manager's scratch; the user's Q81: jagged storm shapes).
# Rims cut with lightning notches; the kite's point a bolt, the tower's top stepped like a storm cloud, the buckler a
# rayed sun; the storm logo (FA LOGOS: a navy disc ringed in gold, twelve slanted rays, a gold bolt across) big on every
# face. One shape, more finish: the logo plain (steel, the bolt raised) below rare; studs on the rim from uncommon; the
# logo in navy and gold and a gold band inside the rim from rare; storm-blue stones from epic; the bolt and a line
# inside the rim alight at legendary. Built in the shield socket's frame as sh13's (its Bow, slab and band helpers).
import math

from mathutils import Vector

import forge as F
import itemkit as K
import sh13
from dwsh13 import dense, inset
from itemkit import IM, ROT
from marks13 import storm_logo
from sh13 import Bow, band_bowed, face_slab, grip_back, laid, slab_bowed

MAKER = "church-of-talos"


def materials(tier):
    m = sh13.materials(tier, MAKER)
    plates = F.Part(f"ctlogo{tier}", MAKER, sh13.METAL_LADDER[tier], tier)
    m["navy"] = plates.m("dark")
    m["rune"] = plates.m("rune")
    m["bolt"] = m["steel"] if tier == 0 else m["edge"] if tier == 1 else m["gold"]
    m["field"] = m["deep"]       # the plain logo's disc (below rare): darker than its raised rim and bolt
    return m


def side(points, notches, inward, slant=0.050):
    """A side through `points` (all of them kept) with lightning notches [(segment index, share, depth)]: the edge steps
    in sharply at the share, then slants back out over `slant` metres (the right side, going down)."""
    w0 = Vector(inward).normalized()
    out = []
    for i, (a, b) in enumerate(zip(points, points[1:])):
        out.append(tuple(a))
        a, b = Vector(a), Vector(b)
        d = (b - a).normalized()
        for j, at, depth in notches:
            if j == i:
                p = a + (b - a) * at
                out += [tuple(p), tuple(p + d * 0.004 + w0 * depth), tuple(p + d * slant)]
    out.append(tuple(points[-1]))
    return out


def even(outline, step):
    """Points every `step` metres along a closed outline (its corners not kept)."""
    pts = [Vector(q) for q in outline]
    pts.append(pts[0])
    lengths = [(b - a).length for a, b in zip(pts, pts[1:])]
    total = sum(lengths)
    n = max(int(total / step), 3)
    out, i, run = [], 0, 0.0
    for k in range(n):
        want = total * k / n
        while run + lengths[i] < want:
            run += lengths[i]
            i += 1
        f = (want - run) / lengths[i] if lengths[i] else 0.0
        q = pts[i].lerp(pts[i + 1], f)
        out.append((q.x, q.y))
    return out


def mirrored(right):
    """The left side: the right side mirrored, run upward."""
    return [(-u, v) for u, v in reversed(right)]


def on_rim(outline, width, targets):
    """Points on the rim's middle line nearest the targets."""
    mid = inset(dense(outline, 0.010), width * 0.5)
    return [min(mid, key=lambda q: (q[0] - t[0]) ** 2 + (q[1] - t[1]) ** 2) for t in targets]


def rim(m, bow, outline, width, lift, name, tier, studs_every=0.060):
    """The rim along the outline (dense), studs inside it from uncommon, a gold band inside it from rare, a line alight
    inside that at legendary, storm stones at its corners from epic."""
    im = IM(name)
    outer = dense(outline, 0.012)
    band_bowed(im, outer, inset(outer, width), bow, lift + 0.004, 0.024, m["band"])
    if tier >= 1:
        for u, v in even(inset(dense(outline, 0.010), width * 0.5), studs_every):
            K.bead(im, bow(u, v, lift + 0.0068), 0.0046, m["trim"], seg=8)
    if tier >= 2:
        inner = dense(inset(outline, width + 0.010), 0.012)
        band_bowed(im, inner, inset(inner, 0.006), bow, lift + 0.0032, 0.004, m["gold"])
    if tier >= 4:
        line = dense(inset(outline, width + 0.024), 0.012)
        K.tube(im, [bow(u, v, lift + 0.0016) for u, v in line + line[:1]], 0.0018, seg=6, mat=m["rune"], caps=False)
    return im


def stones(m, bow, spots, lift, name, radius=0.0100):
    im = IM(name)
    for u, v in spots:
        p, q = bow(u, v, lift), bow(u, v, lift + 0.01)
        axis = (q - p).normalized().to_track_quat("Z", "X").to_matrix().to_4x4()
        K.gem(im, p, radius, facets=8, mat=m["gem"], back=False, axis_matrix=axis)
    return im


def logo(m, bow, u, v, lift, size, tier, name):
    im = IM(name)
    im.merge(storm_logo(m, size, tier, plain=tier < 2), laid(bow, u, v, lift))
    return im


# ------------------------------------------------------------------------------------------------ the three

def kite(tier):
    """A kite with two lightning notches down each side, its point a bolt's (kinked, off the middle)."""
    m = materials(tier)
    bow = Bow(0.62, 0.090, top_v=0.30 * 0.90)
    right = side([(0.250, -0.030), (0.262, 0.180), (0.236, 0.420), (0.160, 0.640)], [(1, 0.12, 0.036), (2, 0.10, 0.032)], (-1.0, 0.25))
    tip = [(0.090, 0.770), (0.128, 0.782), (-0.012, 0.975), (-0.088, 0.812), (-0.052, 0.800)]
    top = [(-0.250 + 0.500 * k / 12, -0.030 - 0.040 * math.sin(math.pi * k / 12)) for k in range(1, 12)]
    outline = right + tip + mirrored(right) + top
    parts = []
    face = IM("ct.kite-face")
    face_slab(face, dense(inset(outline, 0.018), 0.03), bow, 0.0, 0.016, m, (0.0, 0.33), planks=6)
    parts.append(face)
    parts.append(rim(m, bow, outline, 0.026, 0.0, "ct.kite-rim", tier))
    parts.append(logo(m, bow, 0.0, 0.33, 0.0035, 0.300 + 0.006 * tier, tier, "ct.kite-logo"))
    if tier >= 3:
        spots = on_rim(outline, 0.026, [(0.250, -0.030), (-0.250, -0.030), (0.128, 0.782), (-0.088, 0.812)])
        parts.append(stones(m, bow, spots, 0.0045, "ct.kite-stones"))
    back = IM("ct.kite-grip")
    grip_back(back, m, bow, 0.24, 0.44, -0.016)
    parts.append(back)
    return parts


def tower(tier):
    """A tower whose top swells like a storm cloud (three puffs, the middle one highest), two lightning notches down
    each side, the foot chamfered."""
    m = materials(tier)
    wide, high = 0.60, 1.06
    h = wide / 2
    bow = Bow(0.42, 0.092, top_v=0.45 * high)
    puffs = [(-0.185, 0.115, 0.118), (0.0, 0.060, 0.135), (0.185, 0.115, 0.118)]
    top = []
    for k in range(73):
        u = -h + wide * k / 72
        vs = [cv - math.sqrt(r * r - (u - cu) ** 2) for cu, cv, r in puffs if abs(u - cu) <= r]
        top.append((u, min(vs) if vs else 0.115))
    top[0], top[-1] = (-h, 0.140), (h, 0.140)
    right = side([(h, 0.140), (h, high - 0.050), (h - 0.050, high)], [(0, 0.30, 0.034), (0, 0.62, 0.034)], (-1.0, 0.20))
    # the top from left to right, down the right side, along the foot, up the left side
    outline = top[:-1] + right + mirrored(right)[:-1]
    parts = []
    face = IM("ct.tower-face")
    face_slab(face, dense(inset(outline, 0.018), 0.03), bow, 0.0, 0.018, m, (0.0, high * 0.50), planks=7)
    parts.append(face)
    parts.append(rim(m, bow, outline, 0.028, 0.0, "ct.tower-rim", tier))
    parts.append(logo(m, bow, 0.0, high * 0.47, 0.0035, 0.360 + 0.006 * tier, tier, "ct.tower-logo"))
    if tier >= 3:
        spots = on_rim(outline, 0.028, [(-0.185, -0.003), (0.0, -0.075), (0.185, -0.003), (0.250, high), (-0.250, high)])
        parts.append(stones(m, bow, spots, 0.0045, "ct.tower-stones", radius=0.0110))
    back = IM("ct.tower-grip")
    grip_back(back, m, bow, high * 0.40, high * 0.60, -0.018)
    parts.append(back)
    return parts


def ring_tube(im, bow, radius, lift, thick, mat, n=96, around=8):
    """A closed round tube lying on the bowed face (no seam: its last ring bridged to its first)."""
    loops = []
    for k in range(n):
        a = 2 * math.pi * k / n
        u, v = radius * math.sin(a), -radius * math.cos(a)
        c = bow(u, v, lift)
        outward = (bow(u * 1.01, v * 1.01, lift) - c).normalized()
        up = (bow(u, v, lift + 0.01) - c).normalized()
        loops.append(im.add([c + (outward * math.cos(2 * math.pi * j / around) + up * math.sin(2 * math.pi * j / around)) * thick
                             for j in range(around)]))
    for a, b in zip(loops, loops[1:] + loops[:1]):
        im.bridge(a, b, mat)


def buckler(tier):
    """A rayed sun: a round steel face, its edge breaking into twelve slanted rays; the storm logo on the boss (all
    metal, as every buckler)."""
    m = materials(tier)
    m["wooden"] = False
    bow = Bow(1.2, 0.070, top_v=0.0)
    r0, r1 = 0.160, 0.208

    def at(deg, r):
        return (r * math.sin(math.radians(deg)), -r * math.cos(math.radians(deg)))
    outline = []
    tips = []
    for k in range(12):
        a = 30.0 * k
        reach = r1 if k % 2 == 0 else r0 + (r1 - r0) * 0.55      # long and short rays in turn
        outline += [at(a + 5.0 * j, r0) for j in range(3)]       # the edge from a to a + 10
        outline.append(at(a + 22.0, reach))                      # a broad ray rising to its tip, slanted on
        tips.append((a + 22.0, reach))
    parts = []
    face = IM("ct.buckler-face")
    slab_bowed(face, dense(inset(outline, 0.003), 0.02), bow, 0.0, 0.010, m["plate"], (0.0, 0.0))
    parts.append(face)
    edge = IM("ct.buckler-rim")
    ring_tube(edge, bow, r0 * 0.97, 0.0040, 0.0060, m["edge"])
    if tier >= 1:
        for k in range(12):
            K.bead(edge, bow(*at(30.0 * k + 6.0, 0.132), 0.0050), 0.0048, m["trim"], seg=8)
    if tier >= 2:
        ring_tube(edge, bow, 0.116, 0.0030, 0.0030, m["gold"], around=6)
    if tier >= 4:
        for k, (deg, reach) in enumerate(tips):
            line = [bow(*at(30.0 * k + 19.0 + (deg - 30.0 * k - 19.0) * s, r0 * 0.99 + (reach - r0) * 0.78 * s), 0.0016) for s in (0.0, 0.5, 1.0)]
            K.tube(edge, line, 0.0018, seg=6, mat=m["rune"])
    parts.append(edge)
    boss = IM("ct.buckler-boss")
    K.lathe(boss, [(0.0, 0.024), (0.066, 0.024), (0.074, 0.019), (0.082, 0.009), (0.087, 0.0), (0.0, 0.0)], seg=48, mat=m["edge"],
            axis_matrix=laid(bow, 0.0, 0.0, 0.0) @ ROT("X", 90))
    boss.merge(storm_logo(m, 0.128, tier, plain=tier < 2), laid(bow, 0.0, 0.0, 0.0242))
    if tier >= 3:
        for k in range(4):
            p = bow(*at(90.0 * k + 45.0, 0.100), 0.0035)
            axis = (bow(*at(90.0 * k + 45.0, 0.100), 0.0135) - p).normalized().to_track_quat("Z", "X").to_matrix().to_4x4()
            K.gem(boss, p, 0.0085, facets=8, mat=m["gem"], back=False, axis_matrix=axis)
    parts.append(boss)
    back = IM("ct.buckler-grip")
    K.tube(back, [(0.0, -0.06, 0.056), (0.0, -0.03, 0.036), (0.0, 0.03, 0.036), (0.0, 0.06, 0.056)], 0.0090, seg=10, mat=m["grip"])
    parts.append(back)
    return parts


SHIELDS = {"kite-shield": kite, "tower-shield": tower, "buckler": buckler}
