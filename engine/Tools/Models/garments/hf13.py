# hf13.py: Hearthforge's armour (GM3 step 13, the manager's scratch). The user's answers (2026-12-13): Q115 plain perfect
# plate (broad smooth plates without fluting: the master's hand in their shape and proportion, as on its weapons; the old
# game's two copper bands across the chest); Q116 the ladder as its weapons (common plain heavy steel; uncommon copper
# rims, bands and rivet heads; rare Hearthforge's mark, the old game's forge arch with its flame, on the breast and the
# brow, and the ember stone in a round copper seat; epic copper tongues of flame rising from the edges; legendary the
# copper flames burning, embers glowing over them); Q117 a short hearth-red surcoat from rare (the mark on its chest, as
# Roundtable's tabard). Q66: an open bascinet over the mail coif (the hair hidden); chainmail keeps the coif alone.
# Built on Roundtable's approved pieces (Q68) in Hearthforge's materials (the forge's STYLE: copper, an ember stone, soot,
# the ember's light), Roundtable's own left out; its own broad pauldrons with a standing haute-piece, broad tassets.
import math

from mathutils import Vector

import body
import ct13
import fitkit as G
import forge as F
import itemkit as K
import rt13
import tucked13
from arm13 import P, gauntlets, sabatons
from fitkit import L, arm, arm_at, both, chest, front, leg, plate, trunk
from itemkit import IM, MOVE, ROT, smoothstep

MAKER = "hearthforge"
LADDER = list(rt13.LADDER)
rt13.MAKER = MAKER          # Roundtable's builders make their pieces in this maker's materials
rt13.LADDER = LADDER
K.material("hf.surcoat", "#ad4228", "#651d12", band=0.30)        # a deep hearth red, warmer than the Church's blood red
K.material("hf.core", "#ffe2a4", "#e9b266", band=0.30)           # the flame's pale heart in the mark (not alight)


def materials(tier):
    m = rt13.materials(tier)
    plates = m["plates"]
    m["copper"] = m["gold"]                                  # the style's trim is copper
    m["trim"] = m["steel"] if tier == 0 else m["copper"]     # rims: steel at common, copper from uncommon (Q116)
    m["rivet"] = m["trim"]
    m["ember"] = m["gem"]
    m["burn"] = plates.m("rune")
    m["soot"] = plates.m("dark")
    m["flame"] = m["burn"] if tier >= 4 else m["copper"]
    return m


# ------------------------------------------------------------------------------------------------ small kit

TALL = (1.0, 0.58, 0.80)
PEAK = 0.60
BASE = 0.20         # the fire's foot: the copper filling the edge under the tongues


def flame(x, n, tall=TALL):
    """Tongues of flame across 0..1: n slender tongues leaning one way (each rises slowly on its left, curving in,
    and falls fast on its right), three heights in turn, a small lick low on the rising side; 0..1."""
    f = min(max(x, 0.0), 1.0) * n
    i = int(min(math.floor(f), n - 1))
    u = f - i
    if u < PEAK:
        h = (u / PEAK) ** 2.2
        lick = 0.30 * max(1 - abs(u - 0.26) / 0.12, 0.0) ** 1.4
        h = max(h, lick)
    else:
        h = ((1 - u) / (1 - PEAK)) ** 1.3
    return tall[i % len(tall)] * h


def tips(n, tall=TALL):
    """The tongues' tips across 0..1 and their heights."""
    return [((i + PEAK) / n, tall[i % len(tall)]) for i in range(n)]


def flame_band(im, ring_at, height, n, mat, rows=8):
    """Copper flames rising from a plate's lower edge: ring_at(lift, extra) -> (points, centre) the edge's ring, `lift`
    a rule of the share across (0..1) moving a point up the piece; a thin band whose top edge is the tongues."""
    made = []
    for j in range(rows):
        s = j / (rows - 1)
        pts, _c = ring_at(lambda x, s=s: height * (1 - s) * (BASE + (1 - BASE) * flame(x, n)) + 0.0030, 0.0012)
        made.append(im.add(pts))
    for a, b in zip(made, made[1:]):
        im.bridge(a, b, mat, closed=False)


def embers(im, ring_at, height, n, mat, radius=0.0021):
    """Embers glowing over the tall tongues' tips (legendary)."""
    for x, tall in tips(n):
        if tall < 1.0:
            continue
        pts, _c = ring_at(lambda u, x=x: height * flame(x, n) + 0.0030 + 0.0090, 0.0030, at=x)
        K.bead(im, pts[0], radius, mat, seg=8)


def _cubic(p0, p1, p2, p3, n=10):
    out = []
    for i in range(1, n + 1):
        t = i / n
        out.append(tuple((1 - t) ** 3 * a + 3 * (1 - t) ** 2 * t * b + 3 * (1 - t) * t * t * c + t ** 3 * d for a, b, c, d in zip(p0, p1, p2, p3)))
    return out


def _path(start, segs):
    pts = [start]
    for seg in segs:
        pts += [seg[0]] if len(seg) == 1 else _cubic(pts[-1], *seg)
    if pts[-1] == pts[0]:
        pts.pop()
    return pts


# Hearthforge's mark (FA 561's emblem): a forge's arch outlined in copper over its dark mouth, a flame inside with a pale
# heart, a bar across the foot; in the emblem's 32-unit box
ARCH_OUT = _path((5, 29), [((5, 14),), ((5, 7.5), (10, 3), (16, 3)), ((22, 3), (27, 7.5), (27, 14)), ((27, 29),)])
ARCH_IN = _path((8.5, 29), [((8.5, 15),), ((8.5, 10.5), (12, 7), (16, 7)), ((20, 7), (23.5, 10.5), (23.5, 15)), ((23.5, 29),)])
FLAME = _path((16, 11), [((19.5, 15), (21, 18.5), (19, 22.6)), ((21.6, 21.6), (21.4, 19), (21, 18)), ((23.4, 21.6), (21.4, 27), (16, 27.5)),
                         ((10.6, 27), (8.6, 21.6), (11, 18)), ((10.6, 19), (10.4, 21.6), (13, 22.6)), ((11, 18.5), (12.5, 15), (16, 11))])
CORE = _path((16, 17), [((17.6, 19), (18, 21), (16, 24)), ((14, 21), (14.4, 19), (16, 17))])
BAR = [(9, 26.6), (23, 26.6), (23, 29), (9, 29)]


def hearth_mark(m, size, tier, name="hf.mark"):
    """The mark as a flat piece in XZ (its face toward -Y, its back at y 0), `size` tall; the flame alight at legendary."""
    def conv(pts):
        return [((x - 16) / 26 * size, (16 - y) / 26 * size) for x, y in pts]
    im = IM(name)
    bevel = size * 0.006
    F.plate_xz(im, conv(ARCH_OUT + list(reversed(ARCH_IN))), size * 0.050, bevel, m["copper"], y=-size * 0.025)
    F.plate_xz(im, conv(ARCH_IN), size * 0.024, bevel, m["soot"], y=-size * 0.012)
    F.plate_xz(im, conv(FLAME), size * 0.040, bevel, m["burn"] if tier >= 4 else m["ember"], y=-size * 0.020)
    F.plate_xz(im, conv(CORE), size * 0.048, bevel, m["burn"] if tier >= 4 else "hf.core", y=-size * 0.024)
    F.plate_xz(im, conv(BAR), size * 0.058, bevel, m["copper"], y=-size * 0.029)
    return im


def ember_seat(m, radius, name="hf.ember-seat"):
    """The ember stone in its round copper seat (rare up), in XZ facing -Y."""
    im = IM(name)
    K.lathe(im, [(0.0, 0.0040), (radius * 0.80, 0.0040), (radius, 0.0022), (radius, 0.0), (0.0, 0.0)], seg=28, mat=m["copper"],
            axis_matrix=ROT("X", 90))
    K.torus(im, radius * 0.86, radius * 0.12, m["copper"], seg=28, around=8, matrix=MOVE(0, -0.0040, 0) @ ROT("X", 90))
    K.gem(im, (0.0, -0.0042, 0.0), radius * 0.62, facets=8, mat=m["ember"], back=False, axis_matrix=ROT("X", 90))
    return im


# ------------------------------------------------------------------------------------------------ the chest's bands

def chest_bands(m, tier):
    """The old game's two bands across the chest (FA 619), a little sagging in the middle: raised steel at common, copper
    from uncommon (on the breastplate; the surcoat carries the mark from rare)."""
    im = IM("hf.chest-bands")
    for zc in (1.142, 1.120):
        pts = []
        for i in range(29):
            x = -0.112 + 0.224 * i / 28
            z = zc - 0.009 * (1 - (x / 0.112) ** 2)
            pts.append(ct13.on_breast(x, z, 0.0026))
        K.tube(im, pts, 0.0034, seg=8, mat=m["trim"], flat=0.45)
    return P(im, "trunk", 30.0)


# ------------------------------------------------------------------------------------------------ the shoulders

def pauldrons(m, tier):
    """Broad smooth pauldrons: a wide low cop over three lames, a standing haute-piece along its inner edge (the neck's
    guard), rolled rims (copper from uncommon), copper rivet heads from uncommon, copper flames from epic."""
    out = []
    steel, trim = m["steel"], m["trim"]
    shoulder = IM("hf.pauldron")
    p, tangent, n, b = arm_at(0.09)
    big = (body.ARM_RADII(0.10)[0] / 0.046) ** 0.5
    radius, tall = 0.106 * big, 0.080 * big
    centre = L(p) + Vector((0.010, 0.0, -0.012))
    lay = MOVE(*centre) @ ROT("Y", 27)
    outer = [(radius * math.sin(math.radians(a)), tall * math.cos(math.radians(a))) for a in range(0, 96, 6)]
    outer[0] = (0.0, tall)
    inner = [(max(radius * math.sin(math.radians(a)) - 0.0042, 0.0), tall * math.cos(math.radians(a)) - 0.0042) for a in range(90, -1, -6)]
    inner[-1] = (0.0, tall - 0.0042)
    K.lathe(shoulder, outer + inner, seg=56, mat=steel, axis_matrix=lay)
    K.torus(shoulder, radius, 0.0036, trim, seg=56, around=8, matrix=lay)
    # the haute-piece: a flange standing up from the cop along its inner side, curved with it, its top rolled
    polar, half = 50.0, 58.0
    rows = []
    for j in range(7):
        s = j / 6
        row = []
        for k in range(25):
            phi = 180.0 - half + 2 * half * k / 24
            a, f = math.radians(polar), math.radians(phi)
            base = lay @ Vector((radius * math.sin(a) * math.cos(f), radius * math.sin(a) * math.sin(f), tall * math.cos(a)))
            w = (phi - 180.0) / half
            hgt = 0.040 * big * max(1 - w * w, 0.0) ** 0.55 + 0.003
            row.append(base + Vector((0.010 * s * s, 0.0, hgt * s)))
        rows.append(row)
    ct13.sheet(shoulder, rows, Vector((0.0036, 0.0, 0.0)), steel)
    K.tube(shoulder, [q + Vector((0.0018, 0.0, 0.0012)) for q in rows[-1]], 0.0032, seg=8, mat=trim)
    if tier >= 1:
        for i in range(9):
            f = 2 * math.pi * (i + 0.5) / 9
            q = lay @ Vector((radius * 0.90 * math.cos(f), radius * 0.90 * math.sin(f), tall * 0.40))
            r_dir = (q - lay @ Vector((0, 0, 0))).normalized()
            K.bead(shoulder, q + r_dir * 0.0020, 0.0034, m["rivet"])
    out.append(P(both(shoulder), "mix:shoulder.{s}=0.15,upper_arm.{s}=0.85"))
    lames = IM("hf.spaulder")
    for i in range(3):
        s0 = 0.150 + 0.058 * i
        g = 0.0255 - 0.0040 * i

        def lame(t, e, s0=s0, g=g):
            return arm(s0 + 0.074 * t, g + 0.0030 * t + e, arc=(-122, 122), count=61)
        plate(lames, lame, 9, steel, trim, ("end",), closed=False, wide=0.20)
        if tier >= 1:
            for d in (-104.0, -52.0, 0.0, 52.0, 104.0):
                q = arm(s0 + 0.074 * 0.22, g + 0.0030 * 0.22 + 0.0036, arc=(d, d), count=1)[0][0]
                K.bead(lames, q, 0.0030, m["rivet"])
        if tier >= 3:
            def edge(lift, extra, s0=s0, g=g, at=None):
                arc = (-118 + 236 * at, -118 + 236 * at) if at is not None else (-118, 118)
                return arm(s0 + 0.074, g + 0.0030 + 0.0036 + extra, arc=arc, count=1 if at is not None else 121,
                           lift=lambda d: lift((d + 118) / 236))
            flame_band(lames, edge, 0.024, 9, m["flame"])
            if tier >= 4:
                embers(lames, edge, 0.024, 9, m["burn"])
    out.append(P(both(lames), "arm"))
    return out


# ------------------------------------------------------------------------------------------------ the hips

def tassets(m, tier):
    """Three broad lames over each thigh's front, plain and rolled; copper rivets from uncommon, flames from epic."""
    im = IM("hf.tasset")
    arc = (-128.0, -14.0)
    for z0, z1, g0 in ((0.892, 0.812, 0.0270), (0.830, 0.750, 0.0300), (0.768, 0.690, 0.0330)):
        def lame(t, e, z0=z0, z1=z1, g0=g0):
            return leg(z0 + (z1 - z0) * t, g0 + 0.0060 * t + e, arc=arc, count=61)
        plate(im, lame, 10, m["steel"], m["trim"], ("end",), closed=False, wide=0.18)
        if tier >= 1:
            for d in (-118.0, -71.0, -24.0):
                q = leg(z0 + (z1 - z0) * 0.20, g0 + 0.0012 + 0.0036, arc=(d, d), count=1)[0][0]
                K.bead(im, q, 0.0030, m["rivet"])
        if tier >= 3:
            def edge(lift, extra, z1=z1, g0=g0, at=None):
                a = (arc[0] + 4 + (arc[1] - arc[0] - 8) * at,) * 2 if at is not None else (arc[0] + 4, arc[1] - 4)
                return leg(z1, g0 + 0.0060 + 0.0036 + extra, arc=a, count=1 if at is not None else 97,
                           lift=lambda d: lift((d - arc[0] - 4) / (arc[1] - arc[0] - 8)))
            flame_band(im, edge, 0.026, 6, m["flame"])
            if tier >= 4:
                embers(im, edge, 0.026, 6, m["burn"])
    return P(both(im), "leg")


HELM = {"grow": 0.0, "lift": 0.040, "round": False, "shift": 0.016, "crest": False}     # (the remake's kettle: round, crested)
CREST = {"tall": 0.084, "half": 0.0068, "base": (-0.62, 0.72), "crown": (-0.40, 0.46)}   # (base, crown: front and back, shares of the skull's radius)


# ------------------------------------------------------------------------------------------------ the bascinet

def bascinet(ctx, m, tier):
    """The open bascinet (Q66): a tall skull drawn up to a point a little behind the crown, sides down over the ears to
    the jaw, the back flaring over the nape; rolled rims round the face and the foot (copper from uncommon), a row of
    rivets along the foot; the mark on the brow from rare; copper flames rising from the foot from epic."""
    from arm13 import Head
    head = Head(ctx)
    box = head.box
    h = box["z1"] - box["z0"]
    brow = box["z0"] + h * 0.70 - 0.008
    jaw = box["z0"] + h * 0.15
    g = 0.0235 + HELM["grow"]
    top = box["z1"] + g + HELM["lift"]
    cy = head.cy
    steel, trim = m["steel"], m["trim"]
    im = IM("hf.helm")
    count = 64

    def radius_at(z, d):
        return max(head.radius(z, d), 0.0)

    def at(r, d, z, c=cy):
        t = math.radians(d)
        return Vector((r * math.sin(t), c - r * math.cos(t), z))
    base = [radius_at(brow, 360.0 * k / count) + g for k in range(count)]

    def shape(u):
        if HELM["round"]:
            return max(1.0 - u ** 2.2, 0.0) ** 0.5
        return max(math.cos(math.pi * u / 2), 0.0) ** 0.92

    def back_shift(u):
        return HELM["shift"] * u ** 1.5

    def dome_r(k, z):
        u = min(max((z - brow) / (top - brow), 0.0), 1.0)
        r = base[k % count] * shape(u)
        if z < box["z1"] - 0.002:
            r = max(r, radius_at(z, 360.0 * k / count) + 0.015 - back_shift(u))
        return r
    rows = 20
    rings = []
    for j in range(rows):
        s = 0.985 * j / (rows - 1)
        z = brow + (top - brow) * s
        c = cy + back_shift(s)
        rings.append([at(dome_r(k, z), 360.0 * k / count, z, c) for k in range(count)])
    made = [im.add(r) for r in rings]
    for a, b in zip(made, made[1:]):
        im.bridge(a, b, steel)
    apex = Vector((0.0, cy + back_shift(1.0), top))
    im.fan(made[-1], tuple(apex), steel)
    # the sides and the back: from the brow down, open in front between ±A
    A = 67.5
    fk = int(round(A / 360 * count))
    edge = [made[0][k % count] for k in range(-fk, fk + 1)]
    lip = im.add([Vector((rings[0][k % count].x * 0.95, cy + (rings[0][k % count].y - cy) * 0.95, rings[0][k % count].z)) for k in range(-fk, fk + 1)])
    im.bridge(lip, edge, steel, closed=False)
    ks = list(range(fk, count - fk + 1))           # the side's columns at the dome ring's own angles: one surface
    cols = len(ks)

    def low(d):
        dd = d if d <= 180.0 else 360.0 - d
        corner = 0.020 * (1 - smoothstep(A, A + 30.0, dd)) ** 1.5         # the face's lower corners rounded up
        return jaw + 0.004 + corner - 0.020 * smoothstep(100.0, 180.0, dd)

    def flare(d, t):
        dd = d if d <= 180.0 else 360.0 - d
        return 0.0035 * t + 0.010 * t * t * smoothstep(100.0, 180.0, dd)
    side_rows = 13
    radial = [[0.0] * cols for _ in range(side_rows)]
    grid = []
    for j in range(side_rows):
        t = j / (side_rows - 1)
        row = []
        for k in range(cols):
            d = A + (360.0 - 2 * A) * k / (cols - 1)
            z = brow - (brow - low(d)) * t
            r = max(radius_at(z, d), radial[j - 1][k] - g - flare(d, (j - 1) / (side_rows - 1)) if j else 0.0) + g + flare(d, t)
            radial[j][k] = r
            row.append(at(r, d, z))
        grid.append(row)

    def inward(p):
        return -(Vector((p.x, p.y - cy, 0.0)).normalized()) * 0.0038
    top_rows = [[made[0][k] for k in ks]] + [im.add(row) for row in grid[1:]]
    under = [im.add([p + inward(p) for p in row]) for row in grid]
    for a, b in zip(top_rows, top_rows[1:]):
        im.bridge(a, b, steel, closed=False)
    for a, b in zip(under, under[1:]):
        im.bridge(b, a, steel, closed=False)
    im.bridge(top_rows[-1], under[-1], steel, closed=False)
    for k in (0, -1):
        im.bridge([r[k] for r in top_rows], [r[k] for r in under], steel, closed=False)
    # the rims: round the face (up one side, over the brow, down the other) and along the foot
    face = [r[-1] for r in reversed(grid)]
    face += [at(dome_r(k % count, brow) + 0.0006, 360.0 * k / count, brow) for k in range(-int(A / 360 * count), int(A / 360 * count) + 1)]
    face += [r[0] for r in grid]
    K.tube(im, face, 0.0036, seg=8, mat=trim, flat=0.60)
    K.tube(im, grid[-1], 0.0038, seg=8, mat=trim, flat=0.60)
    # the rivets along the foot (the aventail's vervelles)
    for k in range(2, cols - 2, 3):
        d = A + (360.0 - 2 * A) * k / (cols - 1)
        z = low(d) + 0.011
        t = (brow - z) / (brow - low(d))
        j = min(int(t * (side_rows - 1)), side_rows - 2)
        f = t * (side_rows - 1) - j
        r = radial[j][k] * (1 - f) + radial[j + 1][k] * f
        K.bead(im, at(r + 0.0010, d, z), 0.0030, m["rivet"], seg=8)
    if tier >= 2:
        zb = brow + 0.030
        u = (zb - brow) / (top - brow)
        r0, r1 = dome_r(0, zb - 0.004), dome_r(0, zb + 0.004)
        lean = math.degrees(math.atan2(r0 - r1, 0.008))
        q = at(dome_r(0, zb) + 0.0004, 0.0, zb, cy + back_shift(u))
        im.merge(hearth_mark(m, 0.034, tier), MOVE(q.x, q.y, q.z) @ ROT("X", -lean))
    if tier >= 3:
        def foot(lift, extra, at_=None):
            pts = []
            n_ = 1 if at_ is not None else 161
            for i in range(n_):
                x = at_ if at_ is not None else i / (n_ - 1)
                d = A + 6.0 + (360.0 - 2 * A - 12.0) * x
                z = low(d) + 0.0042 + lift(x)
                t = (brow - z) / (brow - low(d))
                kf = (d - A) / (360.0 - 2 * A) * (cols - 1)
                k0 = min(int(kf), cols - 2)
                j = min(max(int(t * (side_rows - 1)), 0), side_rows - 2)
                f, w = t * (side_rows - 1) - j, kf - k0
                r = ((radial[j][k0] * (1 - f) + radial[j + 1][k0] * f) * (1 - w) + (radial[j][k0 + 1] * (1 - f) + radial[j + 1][k0 + 1] * f) * w)
                pts.append(at(r + extra, d, z))
            return pts, Vector((0.0, cy, brow))
        flame_band(im, lambda lift, extra: foot(lift, extra), 0.022, 11, m["flame"])
        if tier >= 4:
            embers(im, lambda lift, extra, at=None: foot(lift, extra, at), 0.022, 11, m["burn"])
    if HELM["crest"]:
        flue_crest(im, m, tier, brow, top, cy, back_shift, dome_r, count)
    return P(im, "head", 30.0)


def flue_crest(im, m, tier, brow, top, cy, back_shift, dome_r, count):
    """The flue crest (Q284): a tall flat comb on the top like a chimney's flue, its sides sloping in a little toward a
    flat top under a capping slab (copper from uncommon), three vents in each side; the cap glowing ember-red at
    legendary. Its foot lies inside the skull."""
    steel = m["steel"]
    R = dome_r(0, brow + (top - brow) * 0.35)
    c = cy + back_shift(0.6)
    foot = brow + (top - brow) * 0.40
    high = top + CREST["tall"]
    half = CREST["half"]
    base, crown = CREST["base"], CREST["crown"]

    def at(v, t, x):
        y = c + R * ((base[0] + (base[1] - base[0]) * v) * (1 - t) + (crown[0] + (crown[1] - crown[0]) * v) * t)
        return Vector((x, y, foot + (high - foot) * t))
    cols, rows = 25, 9
    sides = []
    for side in (-1, 1):
        grid = [[at(j / (cols - 1), i / (rows - 1), side * half * (1.0 + 0.35 * (1 - i / (rows - 1)))) for j in range(cols)] for i in range(rows)]
        made = [im.add(r) for r in grid]
        for a, b in zip(made, made[1:]):
            (im.bridge(a, b, steel, closed=False) if side > 0 else im.bridge(b, a, steel, closed=False))
        sides.append(made)
    for v in (0, -1):
        a = [sides[0][i][v] for i in range(rows)]
        b = [sides[1][i][v] for i in range(rows)]
        (im.bridge(a, b, steel, closed=False) if v == 0 else im.bridge(b, a, steel, closed=False))
    # the capping slab: wider than the flue, its edges rolled
    cap = m["burn"] if tier >= 4 else m["trim"]
    lip = 0.0040
    y0, y1 = c + R * crown[0] - lip, c + R * crown[1] + lip
    slab = [[Vector((sx * (half + lip), y0 + (y1 - y0) * j / 12, high + dz)) for j in range(13)] for sx, dz in ((-1, 0.0), (-1, 0.0070), (1, 0.0070), (1, 0.0))]
    made = [im.add(r) for r in slab]
    for a, b in zip(made, made[1:] + made[:1]):
        im.bridge(a, b, cap, closed=False)
    for v in (0, -1):
        ring = [slab[k][v] for k in range(4)]
        mid = sum(ring, Vector()) / 4
        im.fan(im.add(ring if v == 0 else ring[::-1]), tuple(mid), cap)
    rim = [Vector((sx * (half + lip), y, high + 0.0035)) for sx, y in ((-1, y0), (-1, y1), (1, y1), (1, y0))]
    ring_ = []
    for a, b in zip(rim, rim[1:] + rim[:1]):
        ring_ += [a.lerp(b, k / 8) for k in range(8)]
    K.tube(im, ring_ + ring_[:1], 0.0040, seg=8, mat=cap, caps=False)
    # the vents: three slots across each side under the cap
    for side in (-1, 1):
        for k in range(3):
            v = 0.26 + 0.24 * k
            q = at(v, 0.62, side * half * (1.0 + 0.35 * 0.38) + side * 0.0006)
            K.tube(im, [q + Vector((0.0, -0.0075, 0.0)), q + Vector((0.0, 0.0075, 0.0))], 0.0034, seg=8, mat=m["soot"], flat=0.70)


# ------------------------------------------------------------------------------------------------ the surcoat

HEM, FALL = 0.772, 0.905
SEAT = 0.012
MARK = (0.088, 1.198)     # the surcoat's mark: its size and its centre's height, above the bust
COAT = {"over": 0.0}      # how much further the surcoat stands off for the armour under it (the splints stand out at its sides)


def coat_g(degrees, z):
    """The surcoat's stand-off: Roundtable's tabard's over the plates, and further over splints, most at the panel's
    sides where the breastplate's fill no longer reaches."""
    over = COAT["over"] * (0.55 + 0.45 * (1.0 - front(degrees, 1.2))) * smoothstep(0.90, 0.98, max(z, 0.905))
    return rt13.tabard_g(degrees, z) + over
PANELS = ((0.0, 56.0, 62.0), (180.0, 60.0, 64.0))
BELT = rt13.BELT


def surcoat_at(centre, spread_top, spread_hem, u, z, extra=0.0):
    """A point of a surcoat panel at a share u across and a height z (modelled): over the plates, belted, under the belt
    falling in soft folds and flaring to the hem; clear of the thighs."""
    below = smoothstep(FALL, HEM, z)
    spread = spread_top + (spread_hem - spread_top) * below
    degrees = centre - spread + 2 * spread * u
    zr = max(z, FALL)
    kf = (degrees % 360.0) / 360.0 * G.COUNT
    k0 = int(math.floor(kf)) % G.COUNT
    f = kf - math.floor(kf)
    g = coat_g(degrees, zr) + extra
    fold = 0.0110 * below ** 0.8 * math.cos(2 * math.pi * 2.5 * u) ** 2
    keel = 0.0065 * front(degrees, 4) * smoothstep(0.98, 1.10, zr)
    p = G.trunk_point(zr, k0, g + fold, hull=True, keel=keel).lerp(G.trunk_point(zr, (k0 + 1) % G.COUNT, g + fold, hull=True, keel=keel), f)
    if z < zr:
        cy = body.TORSO(zr)[3]
        fl = 0.10 * below
        seat = SEAT * front(degrees + 180.0, 1.5) * smoothstep(zr, zr - 0.05, z)        # over the culet and the mail's seat
        p = p + Vector((p.x - 0.0, p.y - cy, 0.0)).normalized() * seat
        p = Vector((p.x * (1 + fl * 0.6), cy + (p.y - cy) * (1 + fl * 0.5), z))
        p = G.clear_legs(p, 0.032 + extra)
    return L(p)


def panel_top(centre, spread_top, u):
    d = centre - spread_top + 2 * spread_top * u
    return 1.322 - 0.052 * front(d, 2.2) - 0.012 * front(d + 180, 2) - 0.008


def on_coat(flat, zc, name):
    """A flat piece (in XZ, its face toward -Y, its back at y 0) laid on the surcoat's front round a height: each point
    on the cloth at its height and its share across (the cloth's keel and its fill under the bust followed)."""
    def onto(x, z):
        zz = zc + z
        c = body.TORSO(min(max(zz, 0.78), 1.36))[3]
        keel = lambda d: 0.0065 * front(d, 4) * smoothstep(0.98, 1.10, zz)          # noqa: E731
        p0 = G.trunk_point(zz, 0, coat_g(0.0, zz), hull=True, keel=keel(0.0))
        r = max(c - p0.y, 0.05)
        theta = math.degrees(math.asin(max(min(x / r, 0.95), -0.95)))
        kf = theta / 360 * G.COUNT
        k0 = math.floor(kf)
        f = kf - k0
        g = coat_g(theta, zz) + 0.0010
        a = G.trunk_point(zz, int(k0) % G.COUNT, g, hull=True, keel=keel(theta))
        b = G.trunk_point(zz, int(k0 + 1) % G.COUNT, g, hull=True, keel=keel(theta))
        p = a.lerp(b, f)
        return L(p), Vector((p.x, p.y - c, 0.0)).normalized()
    return ct13.wrapped(flat, onto, name)


def surcoat(m, tier):
    """The hearth-red surcoat (Q117, from rare): front and back panels from under the gorget to the upper thigh, open
    at the sides, belted with a round copper buckle holding the ember stone; copper borders; the mark on the chest;
    copper flames rising from the hem from epic, burning at legendary."""
    cloth, copper = "hf.surcoat", m["copper"]
    im = IM("hf.surcoat")
    out = []
    for centre, st, sh in PANELS:
        rows = []
        for i in range(44):
            t = i / 43
            ring = []
            for j in range(41):
                u = j / 40
                top = panel_top(centre, st, u)
                ring.append(surcoat_at(centre, st, sh, u, top + (HEM - top) * t))
            rows.append(ring)
        made = [im.add(r) for r in rows]
        for a, b in zip(made, made[1:]):
            im.bridge(a, b, cloth, closed=False)
        for edge in (0, -1):
            K.tube(im, [r[edge] for r in rows], 0.0026, seg=6, mat=copper, caps=False)
        K.tube(im, rows[-1], 0.0028, seg=6, mat=copper, caps=False)
        K.tube(im, rows[0], 0.0024, seg=6, mat=copper, caps=False)
        if tier >= 3:
            n = 7 if centre == 0.0 else 8

            def hem_ring(lift, extra, at=None, centre=centre, st=st, sh=sh):
                us = [at] if at is not None else [0.012 + 0.976 * i / 160 for i in range(161)]
                return [surcoat_at(centre, st, sh, u, HEM + 0.0040 + lift((u - 0.012) / 0.976), 0.0012 + extra) for u in us], None
            flame_band(im, hem_ring, 0.052, n, m["flame"], rows=10)
            if tier >= 4:
                embers(im, hem_ring, 0.052, n, m["burn"])
    out.append(P(im, rt13.HELD, 40.0))
    belt = IM("hf.belt")

    def band(t, e):
        z = BELT[0] + (BELT[1] - BELT[0]) * t
        return trunk(z, lambda degrees: coat_g(degrees, z) + 0.0045 + e, hull=True)
    plate(belt, band, 4, "rt.belt", None, (), thick=0.0030)
    zb = (BELT[0] + BELT[1]) / 2
    belt.merge(ember_seat(m, 0.019), chest(zb, coat_g(0.0, zb) + 0.0075, out=0.0))
    out.append(P(belt, "trunk"))
    out.append(P(on_coat(hearth_mark(m, MARK[0], tier), MARK[1], "hf.surcoat-mark"), "trunk", 30.0))
    return out


# ------------------------------------------------------------------------------------------------ the three armours

def full_plate_old(ctx, tier):
    m = materials(tier)
    out = rt13.plate_linings(ctx, m)
    plates = IM("rt.cuirass")
    rt13.cuirass(m, tier, plates)
    out.append(P(plates, "trunk"))
    neck = IM("hf.collar")
    rt13.collar(m, min(tier, 2), neck)
    out.append(P(neck, "trunk"))
    out += [p for p in rt13.arms_and_legs(m, tier) if p["im"].name not in ("rt.spaulder", "rt.tasset")]
    out.append(rt13.gauntlet_cuffs(m, tier))
    out += pauldrons(m, tier)
    out.append(tassets(m, tier))
    out += gauntlets(ctx, m["steel"])
    out += sabatons(ctx, m["steel"])
    out += rt13.mail_skirt(m["steel"], 0.905, 0.650, 0.0170, 12, 0.10, name="hf.mail-skirt", seat=True, rules=rt13.STRIDE)
    out.append(rt13.coif(ctx, m, tier, m["steel"], cape=False))
    out.append(bascinet(ctx, m, tier))
    if tier >= 2:
        out += surcoat(m, tier)
    else:
        out.append(chest_bands(m, tier))
    return out


CHAIN_LEFT_OUT = {"rt.tabard", "rt.belt", "rt.tabard-badge", "rt.knee-wing", "rt.elbow-wing", "rt.helm", "rt.pauldron", "rt.collar", "rt.spaulder"}


def keep(parts, also=()):
    return [p for p in parts if "obj" in p or (p["im"].name not in CHAIN_LEFT_OUT and p["im"].name not in also)]


def chainmail(ctx, tier):
    """Roundtable's chain (the coif and its mantle, the hauberk, the split skirt, sleeves, chausses, leather gloves and
    boots) in Hearthforge's materials, with its broad pauldrons over the mantle and the surcoat from rare."""
    m = materials(tier)
    out = keep(rt13.chainmail(ctx, tier), also={"rt.mail-belt"} if tier >= 2 else ())
    out += pauldrons(m, tier)
    if tier >= 2:
        out += surcoat(m, tier)
    return out


def splint_mail(ctx, tier):
    """Roundtable's splints over the quilted coat in Hearthforge's materials, with its pauldrons, the bascinet over the
    coif and the surcoat from rare."""
    m = materials(tier)
    out = keep(rt13.splint_mail(ctx, tier))
    neck = IM("hf.collar")
    rt13.collar(m, min(tier, 2), neck)
    out.append(P(neck, "trunk"))
    out += pauldrons(m, tier)
    out.append(rt13.coif(ctx, m, tier, m["steel"], cape=False))
    out.append(bascinet(ctx, m, tier))
    if tier >= 2:
        COAT["over"] = 0.0070
        try:
            out += surcoat(m, tier)
        finally:
            COAT["over"] = 0.0
    return out


# ------------------------------------------------------------------------------------------------ the remake (Q282-Q285)
# Kettle bulk (Q282): thick rounded plate, a deep barrel chest, big round shoulders sitting LOW (Q299), a short skirt of
# wide lames; heavy and squat, ROUND everywhere (Dwarven's bulk is angular, Q293). On a round skull the flue crest (Q284);
# the hearth-red tabard short to the hips from rare (Q285).
KETTLE = dict(trunk=0.016, deep=0.008, limb=0.0135, thick=1.7, roll=0.0052, square=0.0, limb_square=0.0)
BARREL = (0.036, 0.900, 1.050, 1.150, 1.290)  # the barrel's most; it swells from 0.900 to 1.050, is most to 1.150, ends at 1.290
WOMAN_BARREL = 0.50                           # (a woman's bust already stands out: half the barrel over it, all of it below)
LEG_MORE = 0.0080
WRIST = (0.760, 0.860)   # the arms' bulk given back between these shares (none left at the wrist)
SKIRT = ((0.884, 0.796, 0.0320, 0.018), (0.810, 0.712, 0.0440, 0.024))      # (top, foot, standing off, flaring)


class kettle:
    """with kettle(m): the trunk swells round like a barrel (most in front, at the chest), the limbs and plates thicker,
    every plate's ends rolled."""
    def __init__(self, m, ctx):
        self.m = m
        self.woman = "female" in ctx.get("name", "")

    def __enter__(self):
        self.keep = G.trunk_point

        woman = self.woman

        def swollen(z, k, g, hull=True, keel=0.0, orig=self.keep):
            a0, a1, b0, b1 = BARREL[1:]
            bump = smoothstep(a0, a1, z) * smoothstep(b1, b0, z)
            most = BARREL[0] * (WOMAN_BARREL + (1 - WOMAN_BARREL) * smoothstep(1.120, 1.040, z) if woman else 1.0)
            a = 2 * math.pi * k / G.COUNT
            return orig(z, k, g + most * bump * (0.45 + 0.55 * max(0.0, math.cos(a)) ** 1.2), hull, keel)
        G.trunk_point = swollen
        self.ring = G._ring

        def thick_legs(p, n, b, rx, ry, g, arc, count, lift=None, up=None, inward=1.0, orig=self.ring):
            if inward < 1.0:      # a leg's ring: the legs' plates stand further out too (outward, as the bulk does)
                def more(d, g=g):
                    c = math.cos(math.radians(d))
                    return (g(d) if callable(g) else g) + LEG_MORE * (inward + (1 - inward) * smoothstep(-0.75, -0.1, c))
                return orig(p, n, b, rx, ry, more, arc, count, lift, up, inward)
            # an arm's: the bulk given back toward the wrist, so the sleeves' and the cuffs' ends close on the gloves as
            # Roundtable's do (the wrist showed inside the swollen ends)
            share = G.arm_share(Vector((abs(p.x), p.y, p.z)))
            less = KETTLE["limb"] * smoothstep(WRIST[0], WRIST[1], share)
            if less:
                return orig(p, n, b, rx, ry, (lambda d, g=g: (g(d) if callable(g) else g) - less), arc, count, lift, up, inward)
            return orig(p, n, b, rx, ry, g, arc, count, lift, up, inward)
        G._ring = thick_legs
        self.bulk = G.bulk(**dict(KETTLE, roll_mat=self.m["trim"]))
        self.bulk.__enter__()
        return self

    def __exit__(self, *a):
        self.bulk.__exit__(*a)
        G.trunk_point = self.keep
        G._ring = self.ring


def low_pauldrons(m, tier):
    """Big round pauldrons sitting low (Q299): a deep dome over the shoulder's ball and down the upper arm, no standing
    guard at the neck, three round lames under it; rolled rims, copper rivets from uncommon, copper flames from epic."""
    out = []
    steel, trim = m["steel"], m["trim"]
    shoulder = IM("hf.pauldron")
    p, tangent, n, b = arm_at(0.10)
    big = (body.ARM_RADII(0.10)[0] / 0.046) ** 0.5
    radius, tall = 0.120 * big, 0.106 * big
    centre = L(p) + Vector((0.020, 0.0, -0.034))
    lay = MOVE(*centre) @ ROT("Y", 36)
    outer = [(radius * math.sin(math.radians(a)), tall * math.cos(math.radians(a))) for a in range(0, 103, 6)]
    outer[0] = (0.0, tall)
    inner = [(max(radius * math.sin(math.radians(a)) - 0.0050, 0.0), tall * math.cos(math.radians(a)) - 0.0050) for a in range(102, -1, -6)]
    inner[-1] = (0.0, tall - 0.0050)
    K.lathe(shoulder, outer + inner, seg=56, mat=steel, axis_matrix=lay)
    rim = radius * math.sin(math.radians(102))
    K.torus(shoulder, rim, 0.0050, trim, seg=56, around=8, matrix=lay @ MOVE(0.0, 0.0, tall * math.cos(math.radians(102))))
    if tier >= 1:
        for i in range(10):
            f = 2 * math.pi * (i + 0.5) / 10
            q = lay @ Vector((radius * 0.93 * math.cos(f), radius * 0.93 * math.sin(f), tall * 0.30))
            r_dir = (q - lay @ Vector((0, 0, 0))).normalized()
            K.bead(shoulder, q + r_dir * 0.0024, 0.0036, m["rivet"])
    out.append(P(both(shoulder), "mix:shoulder.{s}=0.15,upper_arm.{s}=0.85"))
    lames = IM("hf.spaulder")
    for i in range(3):
        s0 = 0.185 + 0.050 * i
        g = 0.0240 - 0.0030 * i

        def lame(t, e, s0=s0, g=g):
            return arm(s0 + 0.064 * t, g + 0.0032 * t + e, arc=(-128, 128), count=61)
        plate(lames, lame, 9, steel, trim, ("end",), closed=False, wide=0.20)
        if tier >= 3:
            def edge(lift, extra, s0=s0, g=g, at=None):
                arc = (-124 + 248 * at, -124 + 248 * at) if at is not None else (-124, 124)
                return arm(s0 + 0.064, g + 0.0032 + 0.0050 + extra, arc=arc, count=1 if at is not None else 121,
                           lift=lambda d: lift((d + 124) / 248))
            flame_band(lames, edge, 0.020, 9, m["flame"])
            if tier >= 4:
                embers(lames, edge, 0.020, 9, m["burn"])
    out.append(P(both(lames), "arm"))
    return out


def lame_skirt(m, tier):
    """The short skirt of wide lames (Q282): two broad round lames over each thigh, front, side and back, flaring; copper
    rivets from uncommon, flames from epic."""
    im = IM("hf.tasset")
    arc = (-168.0, 132.0)
    for z0, z1, g0, fl in SKIRT:
        def lame(t, e, z0=z0, z1=z1, g0=g0, fl=fl):
            return leg(z0 + (z1 - z0) * t, g0 + fl * t + e, arc=arc, count=81)
        plate(im, lame, 10, m["steel"], m["trim"], ("end",), closed=False, wide=0.18)
        if tier >= 1:
            for d in (-150.0, -112.0, -74.0, -36.0, 2.0, 40.0, 78.0, 116.0):
                q = leg(z0 + (z1 - z0) * 0.20, g0 + 0.0018 + 0.0036 * KETTLE["thick"], arc=(d, d), count=1)[0][0]
                K.bead(im, q, 0.0032, m["rivet"])
        if tier >= 3:
            def edge(lift, extra, z1=z1, g0=g0, fl=fl, at=None):
                a = (arc[0] + 6 + (arc[1] - arc[0] - 12) * at,) * 2 if at is not None else (arc[0] + 6, arc[1] - 6)
                return leg(z1, g0 + fl + 0.0060 + extra, arc=a, count=1 if at is not None else 121,
                           lift=lambda d: lift((d - arc[0] - 6) / (arc[1] - arc[0] - 12)))
            flame_band(im, edge, 0.026, 9, m["flame"])
            if tier >= 4:
                embers(im, edge, 0.026, 9, m["burn"])
    return P(both(im), "leg")


def kettle_helm(ctx, m, tier):
    keep = dict(HELM)
    HELM.update(grow=0.004, lift=0.010, round=True, shift=0.006, crest=True)
    try:
        return bascinet(ctx, m, tier)
    finally:
        HELM.clear()
        HELM.update(keep)


def short_tabard(m, tier):
    global HEM
    keep = HEM
    HEM = TABARD_HEM
    try:
        return surcoat(m, tier)
    finally:
        HEM = keep


TABARD_HEM = 0.872


def full_plate(ctx, tier):
    m = materials(tier)
    out = rt13.plate_linings(ctx, m)
    with kettle(m, ctx):
        plates = IM("rt.cuirass")
        with tucked13.tucked():          # (Q343: the lames' hidden top rolls left off)
            rt13.cuirass(m, tier, plates)
        out.append(P(plates, "trunk"))
        neck = IM("hf.collar")
        rt13.collar(m, min(tier, 2), neck)
        out.append(P(neck, "trunk"))
        out += [p for p in rt13.arms_and_legs(m, tier) if p["im"].name not in ("rt.spaulder", "rt.tasset", "rt.knee-wing", "rt.elbow-wing")]
        out.append(rt13.gauntlet_cuffs(m, tier))
        out += low_pauldrons(m, tier)
        out.append(lame_skirt(m, tier))
        out += rt13.mail_skirt(m["steel"], 0.905, 0.728, 0.0170, 8, 0.07, name="hf.mail-skirt", seat=True, rules=rt13.STRIDE)   # the seat and the groin
        out += gauntlets(ctx, m["steel"])
        out += sabatons(ctx, m["steel"])
        out.append(rt13.coif(ctx, m, tier, m["steel"], cape=False))
        out.append(kettle_helm(ctx, m, tier))
        if tier >= 2:
            out += short_tabard(m, tier)
        else:
            out.append(chest_bands(m, tier))
    return out


def chainmail_kettle(ctx, tier):
    """Roundtable's chain in Hearthforge's materials, swollen round like the plate (the barrel, thick sleeves and
    chausses), its low round pauldrons over the mantle, the hearth-red tabard to the hips from rare."""
    m = materials(tier)
    with kettle(m, ctx):
        out = keep(rt13.chainmail(ctx, tier), also={"rt.mail-belt"} if tier >= 2 else ())
        out += low_pauldrons(m, tier)
        if tier >= 2:
            out += short_tabard(m, tier)
    return out


def splint_kettle(ctx, tier):
    """Roundtable's splints over the quilted coat, swollen round like the plate, with the low round pauldrons, the
    kettle helm with its flue crest over the coif, and the hearth-red tabard to the hips from rare."""
    m = materials(tier)
    with kettle(m, ctx):
        out = keep(rt13.splint_mail(ctx, tier))
        neck = IM("hf.collar")
        rt13.collar(m, min(tier, 2), neck)
        out.append(P(neck, "trunk"))
        out += low_pauldrons(m, tier)
        out.append(rt13.coif(ctx, m, tier, m["steel"], cape=False))
        out.append(kettle_helm(ctx, m, tier))
        if tier >= 2:
            COAT["over"] = 0.0070
            try:
                out += short_tabard(m, tier)
            finally:
                COAT["over"] = 0.0
    return out


TYPES = {"full-plate": full_plate, "chainmail": chainmail_kettle, "splint-mail": splint_kettle}


def outfit(kind, tier, ctx):
    out = []
    for one in kind.split("+"):
        if one in TYPES:
            out += TYPES[one](ctx, tier)
        else:
            import sh13
            out += [{"im": im, "rule": "bone:forearm.L", "sharp": 34.0, "socket": "socket.shield.L"} for im in sh13.SHIELDS[one](tier, maker=MAKER)]
    return out
