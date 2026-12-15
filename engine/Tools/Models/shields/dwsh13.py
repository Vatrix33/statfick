# dwsh13.py: Dwarven shields (GM3 step 13, the manager's scratch; the user's Q76: angular, like a hold's gate). A
# six-sided buckler, a kite with straight faceted sides and a blunt point, a tower with a battlemented top; faces of
# panels (timber, or the face's metal from rare) under riveted iron straps in a thick riveted frame; a big hammered
# six-faceted boss carrying the hexagon mark. One shape, more finish: bronze rivets from uncommon, gold studs from rare,
# gilt corner caps and the mark's red stone from epic, a ring of stones on the boss and rune lines at legendary.
# Built in the shield socket's frame as sh13's (its Bow, slab and band helpers).
import math

from mathutils import Vector

import itemkit as K
import sh13
from itemkit import IM, ROT
from marks13 import dwarven_mark, glyph_lines, rune_material, rune_tubes
from sh13 import Bow, band_bowed, face_slab, grip_back, laid, slab_bowed


def materials(tier):
    m = sh13.materials(tier, "dwarven")
    m["strap"] = m["band"]
    m["frame"] = m["steel"] if tier < 3 else m["edge"]
    m["rune"] = rune_material(tier)
    return m


def dense(outline, step=0.025):
    """An outline with points every `step` along its sides (so it bows with the face)."""
    out = []
    for j in range(len(outline)):
        a, b = outline[j], outline[(j + 1) % len(outline)]
        n = max(1, int(math.hypot(b[0] - a[0], b[1] - a[1]) / step))
        out += [(a[0] + (b[0] - a[0]) * k / n, a[1] + (b[1] - a[1]) * k / n) for k in range(n)]
    return out


def centre_of(outline):
    return (sum(u for u, v in outline) / len(outline), sum(v for u, v in outline) / len(outline))


def inset(outline, d):
    """A convex-ish outline moved inward by d along its corners' bisectors (outline anticlockwise or clockwise)."""
    n = len(outline)
    area = sum(outline[i][0] * outline[(i + 1) % n][1] - outline[(i + 1) % n][0] * outline[i][1] for i in range(n))
    sign = 1.0 if area > 0 else -1.0
    out = []
    for i in range(n):
        p0, p1, p2 = Vector(outline[i - 1]), Vector(outline[i]), Vector(outline[(i + 1) % n])
        e0, e1 = (p1 - p0).normalized(), (p2 - p1).normalized()
        n0, n1 = Vector((-e0.y, e0.x)) * sign, Vector((-e1.y, e1.x)) * sign
        bis = (n0 + n1)
        if bis.length < 1e-6:
            bis = n0
        bis.normalize()
        cos_half = max(bis.dot(n0), 0.35)
        q = p1 + bis * (d / cos_half)
        out.append((q.x, q.y))
    return out


def frame(m, bow, outline, width, lift, name, tier, every=0.055):
    """The thick frame round the face, riveted; its corners capped in gilt from epic."""
    im = IM(name)
    inside = inset(outline, width)
    outer, inner = [], []
    for j in range(len(outline)):
        a, b = outline[j], outline[(j + 1) % len(outline)]
        c, d = inside[j], inside[(j + 1) % len(inside)]
        n = max(1, int(math.hypot(b[0] - a[0], b[1] - a[1]) / 0.02))
        outer += [(a[0] + (b[0] - a[0]) * k / n, a[1] + (b[1] - a[1]) * k / n) for k in range(n)]
        inner += [(c[0] + (d[0] - c[0]) * k / n, c[1] + (d[1] - c[1]) * k / n) for k in range(n)]
    band_bowed(im, outer, inner, bow, lift + 0.006, 0.030, m["frame"])
    mid = inset(outline, width * 0.5)
    for u, v in dense(mid, every):
        K.bead(im, bow(u, v, lift + 0.0085), 0.0050, m["stud"], seg=8)
    if tier >= 3:
        for i, (u, v) in enumerate(outline):
            a, b = Vector(outline[i - 1]), Vector(outline[(i + 1) % len(outline)])
            p = Vector((u, v))
            if (p - a).normalized().dot((b - p).normalized()) > 0.92:
                continue      # not a corner
            ea, eb = p - a, b - p
            if ea.x * eb.y - ea.y * eb.x < 0 or min(ea.length, eb.length) < 0.07:
                continue      # a notch's corner, or a short side's (the battlements'): no cap
            cap = [tuple(p + (a - p).normalized() * 0.040), (u, v), tuple(p + (b - p).normalized() * 0.040)]
            line = []
            for (u0, v0), (u1, v1) in zip(cap, cap[1:]):
                line += [(u0 + (u1 - u0) * k / 4, v0 + (v1 - v0) * k / 4) for k in range(4)]
            line.append(cap[-1])
            inward = [tuple(Vector(q) + (Vector(centre_of(outline)) - Vector(q)).normalized() * width * 0.45) for q in line]
            K.tube(im, [bow(u, v, lift + 0.0095) for u, v in inward], 0.0110, seg=10, mat="dw.gold", flat=0.55, reference=(0, 0, 1))
    return im


def strap(im, m, bow, a, b, lift, radius=0.0115, every=0.05):
    """An iron strap across the face from a to b, riveted."""
    (u0, v0), (u1, v1) = a, b
    length = math.hypot(u1 - u0, v1 - v0)
    n = max(int(length / 0.02), 3)
    K.tube(im, [bow(u0 + (u1 - u0) * j / n, v0 + (v1 - v0) * j / n, lift) for j in range(n + 1)], radius, seg=10, mat=m["strap"], flat=0.42,
           reference=(0, 0, 1))
    count = max(int(length / every), 1)
    for j in range(1, count):
        s = j / count
        K.bead(im, bow(u0 + (u1 - u0) * s, v0 + (v1 - v0) * s, lift + radius * 0.42 + 0.0012), 0.0040, m["stud"], seg=8)


def panels(im, m, bow, cells, lift, thick, planks=3):
    """The face in panels (timber planks, or the face's metal), each a little bevelled, dark timber between them."""
    for cell in cells:
        c = centre_of(cell)
        face_slab(im, dense(cell, 0.03), bow, lift, thick, m, c, planks=planks if m["wooden"] else 0)


def boss(m, bow, u, v, lift, radius, tier, name):
    """The big hammered boss: six facets rising to a flat hexagon that carries the mark; a riveted flange."""
    im = IM(name)
    top = radius * 0.44
    lay = laid(bow, u, v, lift) @ ROT("X", 90) @ ROT("Z", 30)
    profile = [(0.0, top), (radius * 0.66, top), (radius * 0.74, top * 0.90), (radius * 0.86, top * 0.58), (radius * 0.96, top * 0.20),
               (radius, 0.0), (radius * 1.12, 0.0), (radius * 1.12, -0.006), (0.0, -0.006)]
    K.lathe(im, profile, seg=6, mat=m["steel"] if tier < 3 else m["edge"], axis_matrix=lay)
    for k in range(6):
        a = math.radians(30 + 60 * k + 30)
        K.bead(im, lay @ Vector((radius * 1.04 * math.cos(a), radius * 1.04 * math.sin(a), 0.0030)), 0.0062, m["stud"], seg=8)
    im.merge(dwarven_mark(m, radius * 1.30, tier), laid(bow, u, v, lift + top + 0.0006))
    if tier >= 4:
        for k in range(6):
            a = math.radians(30 + 60 * k)
            p = lay @ Vector((radius * 1.04 * math.cos(a), radius * 1.04 * math.sin(a), 0.0040))
            axis = (lay.to_3x3() @ Vector((0, 0, 1))).to_track_quat("Z", "X").to_matrix().to_4x4()
            K.gem(im, p, 0.0085, facets=8, mat=m["gem"], back=False, axis_matrix=axis)
    return im


def runes(im, m, bow, a, b, lift, height=0.016, every=0.05, avoid=(), up=None):
    """A row of runes alight along a strap at legendary, one between each pair of its rivets, upright (or their staves
    along `up`, a direction in (u, v)); none within the circles of `avoid` [(u, v, r)]."""
    (u0, v0), (u1, v1) = a, b
    length = math.hypot(u1 - u0, v1 - v0)
    count = max(int(length / every), 1)
    upv = Vector(up).normalized() if up else Vector((0.0, -1.0))
    across = Vector((-upv.y, upv.x)) if up else Vector((1.0, 0.0))
    for j in range(count):
        s = (j + 0.5) / count
        cu, cv = u0 + (u1 - u0) * s, v0 + (v1 - v0) * s
        if any(math.hypot(cu - au, cv - av) < ar for au, av, ar in avoid):
            continue
        def place(x, y, cu=cu, cv=cv):
            return bow(cu + across.x * x + upv.x * y, cv + across.y * x + upv.y * y, lift)
        rune_tubes(im, glyph_lines(j * 3 + int(cu * 97) + int(cv * 53), place, height), m["rune"])


# ------------------------------------------------------------------------------------------------ the three

def kite(tier):
    m = materials(tier)
    bow = Bow(0.62, 0.090, top_v=0.30 * 0.88)
    outline = [(-0.200, 0.000), (0.200, 0.000), (0.255, 0.055), (0.255, 0.300), (0.120, 0.780), (0.042, 0.880), (-0.042, 0.880),
               (-0.120, 0.780), (-0.255, 0.300), (-0.255, 0.055)]
    parts = []
    face = IM("dw.kite-face")
    inner = inset(outline, 0.030)
    # panels: left and right of the centre strap, above and below the band at the widest
    from sh13 import clip_strip
    upper = [(u, v) for u, v in inner]
    halves = []
    for lo, hi in ((-0.30, -0.008), (0.008, 0.30)):
        halves.append(clip_strip(upper, lo, hi))
    cells = []
    for half in halves:
        # cut at v = 0.30 (horizontally): swap axes to reuse the strip clip
        swapped = [(v, u) for u, v in half]
        for lo, hi in ((-0.1, 0.292), (0.308, 1.0)):
            piece = clip_strip(swapped, lo, hi)
            if len(piece) >= 3:
                cells.append([(u, v) for v, u in piece])
    panels(face, m, bow, cells, 0.0, 0.020)
    sh13.slab_bowed(face, dense(inset(outline, 0.010), 0.03), bow, -0.012, 0.010, m["wood_deep"], centre_of(outline))
    parts.append(face)
    parts.append(frame(m, bow, outline, 0.032, 0.0, "dw.kite-frame", tier))
    straps = IM("dw.kite-straps")
    strap(straps, m, bow, (0.0, 0.03), (0.0, 0.85), 0.0060)
    strap(straps, m, bow, (-0.235, 0.300), (0.235, 0.300), 0.0060)
    strap(straps, m, bow, (-0.170, 0.600), (0.170, 0.600), 0.0060)
    if tier >= 4:
        top = 0.0060 + 0.0115 * 0.42 + 0.0006
        runes(straps, m, bow, (-0.235, 0.300), (0.235, 0.300), top, avoid=[(0.0, 0.300, 0.105)])
        runes(straps, m, bow, (-0.170, 0.600), (0.170, 0.600), top, avoid=[(0.0, 0.600, 0.018)])
        runes(straps, m, bow, (0.0, 0.03), (0.0, 0.85), top, avoid=[(0.0, 0.300, 0.105), (0.0, 0.600, 0.020)])
    parts.append(straps)
    parts.append(boss(m, bow, 0.0, 0.300, 0.0080, 0.080 + 0.003 * tier, tier, "dw.kite-boss"))
    back = IM("dw.kite-grip")
    grip_back(back, m, bow, 0.24, 0.44, -0.020)
    parts.append(back)
    return parts


def tower(tier):
    m = materials(tier)
    wide, high = 0.60, 1.08
    bow = Bow(0.42, 0.092, top_v=0.45 * high)
    h = wide / 2
    # the battlemented top: three merlons (v < 0) and two crenels; chamfered foot
    merlon = wide / 5
    rise = 0.085
    top = []
    for i in range(5):
        u0, u1 = -h + merlon * i, -h + merlon * (i + 1)
        v = -rise if i % 2 == 0 else 0.0
        top += [(u0, v), (u1, v)]
    outline = [(-h, -rise)] + top[1:-1] + [(h, -rise), (h, high - 0.05), (h - 0.05, high), (-h + 0.05, high), (-h, high - 0.05)]
    parts = []
    face = IM("dw.tower-face")
    body = [(-h + 0.030, 0.030), (h - 0.030, 0.030), (h - 0.030, high - 0.060), (h - 0.060, high - 0.030), (-h + 0.060, high - 0.030),
            (-h + 0.030, high - 0.060)]
    from sh13 import clip_strip
    cells = []
    for lo, hi in ((-h, -0.008), (0.008, h)):
        col = clip_strip(body, lo, hi)
        swapped = [(v, u) for u, v in col]
        for v0, v1 in ((0.0, 0.322), (0.338, 0.712), (0.728, high)):
            piece = clip_strip(swapped, v0, v1)
            if len(piece) >= 3:
                cells.append([(u, v) for v, u in piece])
    panels(face, m, bow, cells, 0.0, 0.022)
    # the merlons: timber (or metal) blocks above the frame's top strap
    for i in (0, 2, 4):
        u0, u1 = -h + merlon * i + 0.030, -h + merlon * (i + 1) - 0.030
        cell = [(u0, -rise + 0.030), (u1, -rise + 0.030), (u1, 0.020), (u0, 0.020)]
        face_slab(face, dense(cell, 0.02), bow, 0.0, 0.022, m, centre_of(cell), planks=2 if m["wooden"] else 0)
    sh13.slab_bowed(face, dense(inset(outline, 0.010), 0.03), bow, -0.014, 0.010, m["wood_deep"], (0.0, high / 2))
    parts.append(face)
    parts.append(frame(m, bow, outline, 0.034, 0.0, "dw.tower-frame", tier))
    straps = IM("dw.tower-straps")
    strap(straps, m, bow, (0.0, 0.03), (0.0, high - 0.03), 0.0060)
    for v in (0.330, 0.720):
        strap(straps, m, bow, (-h + 0.02, v), (h - 0.02, v), 0.0060)
    strap(straps, m, bow, (-h + 0.02, 0.025), (h - 0.02, 0.025), 0.0060, radius=0.0135)
    if tier >= 4:
        top = 0.0060 + 0.0115 * 0.42 + 0.0006
        for v in (0.330, 0.720):
            runes(straps, m, bow, (-h + 0.02, v), (h - 0.02, v), top, avoid=[(0.0, 0.330, 0.120), (0.0, v, 0.020)])
        runes(straps, m, bow, (0.0, 0.03), (0.0, high - 0.03), top, avoid=[(0.0, 0.330, 0.120), (0.0, 0.720, 0.020), (0.0, 0.025, 0.02)])
    parts.append(straps)
    parts.append(boss(m, bow, 0.0, 0.330, 0.0080, 0.092 + 0.003 * tier, tier, "dw.tower-boss"))
    back = IM("dw.tower-grip")
    grip_back(back, m, bow, high * 0.40, high * 0.60, -0.020)
    parts.append(back)
    return parts


def buckler(tier):
    m = materials(tier)
    m["wooden"] = False       # a buckler is all metal, as Roundtable's and the sheet's caption
    m["strap"] = m["frame"] = m["edge"]     # the frame and spokes in the lighter edge tone, so the panels stand apart
    r = 0.195
    bow = Bow(1.2, 0.070, top_v=0.0)
    # pointy at top and bottom, as the mark's hexagon
    outline = [(r * math.sin(math.radians(60 * k)), -r * math.cos(math.radians(60 * k))) for k in range(6)]
    parts = []
    face = IM("dw.buckler-face")
    # six triangular panels between the spokes
    inner = inset(outline, 0.026)
    cells = []
    for k in range(6):
        tri = [Vector((0.0, 0.0)), Vector(inner[k]), Vector(inner[(k + 1) % 6])]
        c = (tri[0] + tri[1] + tri[2]) / 3
        cells.append([tuple(c + (q - c) * 0.93) for q in tri])
    panels(face, m, bow, cells, 0.0, 0.018, planks=2)
    sh13.slab_bowed(face, dense(inset(outline, 0.008), 0.03), bow, -0.012, 0.010, m["wood_deep"], (0.0, 0.0))
    parts.append(face)
    parts.append(frame(m, bow, outline, 0.030, 0.0, "dw.buckler-frame", tier, every=0.045))
    straps = IM("dw.buckler-straps")
    for k in range(6):
        u, v = inner[k]
        strap(straps, m, bow, (u * 0.30, v * 0.30), (u * 0.98, v * 0.98), 0.0055, radius=0.0100, every=0.045)
        if tier >= 4:
            runes(straps, m, bow, (u * 0.30, v * 0.30), (u * 0.98, v * 0.98), 0.0055 + 0.0100 * 0.42 + 0.0006, height=0.014,
                  every=0.045, avoid=[(0.0, 0.0, 0.085)], up=(u, v))
    parts.append(straps)
    parts.append(boss(m, bow, 0.0, 0.0, 0.0070, 0.066 + 0.002 * tier, tier, "dw.buckler-boss"))
    back = IM("dw.buckler-grip")
    K.tube(back, [(0.0, -0.06, 0.050), (0.0, -0.03, 0.030), (0.0, 0.03, 0.030), (0.0, 0.06, 0.050)], 0.0090, seg=10, mat=m["grip"])
    parts.append(back)
    return parts


SHIELDS = {"kite-shield": kite, "tower-shield": tower, "buckler": buckler}
