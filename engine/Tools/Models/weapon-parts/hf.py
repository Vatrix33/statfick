# GM3 step 9: Hearthforge parts (heads, handles, guards and bodies; its strings are Roundtable's). "Masters of the
# folded flame": refined, folded steel. The old game's shapes kept where they fit (Q35: straight double-edged blades): a line
# across the blade's root; a crescent guard with its stone; a handle in slanted wrap; a lozenge pommel with
# an ember; three bands on a haft; a rounded bearded axe; a six-sided mace; a leaf spearhead with an ember line at its
# root; a light line along the bow; a straight tapered stock.
# The rework after Q33-Q35 (2026-12-11): heavier shapes in perfect proportion, straight double-edged blades, fewer small
# trinkets; the temper colours of Q34 tried and taken off again on the user's word (Q36).
# The ladder (O3: one shape, each rarity adds finish and pieces): common the heavy forged shapes, the braid and steel fittings; uncommon copper fittings, lips and sheaths; rare the ember stone in its round copper seat
# and copper in the grooves; epic collars and sheaths cut in tongues of flame (the stones aglow); legendary the grooves
# and lines burning (a dark floor, a wavering line of light) and embers in the braid's diamonds.
import math

from mathutils import Matrix, Vector

import itemkit as K
from itemkit import IM, MOVE, ROT, Curve1, smoothstep
import forge as F
from bb import clipped
from ab import band
from hm import lozenge, face_depth, spire, flame

MAKER = "hearthforge"


# ------------------------------------------------------------------------------------------------ what the parts share

def wave(s, count, seed=0.0):
    """An uneven wave along a share s: two sines, the second 2.3 times as fast (a temper line, never a drawn one)."""
    return 0.62 * math.sin(2 * math.pi * count * s + seed) + 0.38 * math.sin(2 * math.pi * 2.3 * count * s + seed * 1.7 + 1.1)


def lick(p, peak=0.62):
    """A tongue of flame across p in 0..1: a slow rise to a peak past the middle and a quick fall (it leans)."""
    p = min(max(p, 0.0), 1.0)
    return (p / peak) ** 1.7 if p < peak else ((1 - p) / (1 - peak)) ** 0.9


def blaze(tall, wide, n=48):
    """Three tongues of flame on one foot, the middle tallest, as an outline [(x, z)] standing on z = 0."""
    tongues = ((-0.27, 0.66), (0.0, 1.0), (0.28, 0.74))
    half = 0.30
    top = []
    for i in range(n + 1):
        x = -0.5 + i / n
        z = 0.18 * (1 - (2 * x) ** 2)
        for c, h in tongues:
            u = (x - (c - half)) / (2 * half)
            if 0.0 < u < 1.0:
                z = max(z, h * lick(u) ** 0.75)
        top.append((x * wide, max(z, 0.02) * tall))
    return [(wide / 2, 0.0)] + list(reversed(top)) + [(-wide / 2, 0.0)]


def cluster(im, mat, at, tall, wide, y, face, depth=0.0010):
    """Three tongues of flame laid flat on a face (y >= 0, face -1 or 1), the middle one tallest and in front."""
    for dx, high, share, lean, dy in ((-0.27, 0.66, 0.40, -0.16, 0.0), (0.28, 0.74, 0.42, 0.18, 0.0001), (0.0, 1.0, 0.50, 0.04, 0.0003)):
        F.plate_xz(im, flame(tall * high, wide * share, lean), depth, min(0.0003, depth * 0.3), mat, at=(at[0] + dx * wide, at[1]),
                   y=face * (y + depth / 2 + dy))


def tongued(im, z, radius, mat, way=1, count=8, low=0.0030, high=0.0110, oval=1.0, wall=0.0016, seg_per=10, matrix=None):
    """A collar about Z cut in tongues of flame: a band `low` tall rising to `count` tongues (every other one 0.62 as
    tall), up from z (way 1) or down (way -1)."""
    m = matrix or Matrix.Identity(4)
    n = count * seg_per
    o_low, o_top, i_top, i_low = [], [], [], []
    for k in range(n):
        tongue, step = divmod(k, seg_per)
        a = way * 2 * math.pi * k / n                       # turned the other way round when it points down
        tall = high * (1.0 if tongue % 2 == 0 else 0.62)
        up = way * (low + (tall - low) * lick(step / seg_per))
        c, s = math.cos(a), math.sin(a)
        o_low.append(m @ Vector((radius * c, radius * oval * s, z)))
        o_top.append(m @ Vector((radius * c, radius * oval * s, z + up)))
        i_top.append(m @ Vector(((radius - wall) * c, (radius - wall) * oval * s, z + up)))
        i_low.append(m @ Vector(((radius - wall) * c, (radius - wall) * oval * s, z)))
    a, b, c_, d = im.add(o_low), im.add(o_top), im.add(i_top), im.add(i_low)
    im.bridge(a, b, mat)
    im.bridge(b, c_, mat)
    im.bridge(c_, d, mat)
    im.bridge(d, a, mat)


def rosette(radius, count=8, reach=2.0, n=8):
    """A sun of flames, [(x, z)] about the origin: `count` tongues leaning round, from `radius` out to radius*reach."""
    out = []
    for i in range(count * n):
        a = 2 * math.pi * i / (count * n)
        r = radius * (1 + (reach - 1) * lick((i % n) / n))
        out.append((r * math.cos(a), r * math.sin(a)))
    return out


def ember(P, seats, stones, at, radius, y, faces=(-1, 1), ground=False, rosy=False):
    """The ember stone in its round copper seat on the faces at depth y (`ground`: on copper, a dark ring under the
    seat; `rosy`: a sun of copper flames behind it)."""
    R = radius * 1.55
    for face in faces:
        lay = MOVE(at[0], face * y, at[1]) @ ROT("X", -90 * face)
        if rosy:
            F.plate_xz(seats, rosette(R * 1.02, reach=1.95), 0.0014, 0.0004, P.m("trim"), at=at, y=face * (y + 0.0002))
        if ground:
            K.lathe(seats, [(0.0, 0.0), (R * 1.28, 0.0), (R * 1.28, 0.0012), (0.0, 0.0012)], seg=32, mat=P.m("dark"),
                    axis_matrix=MOVE(at[0], face * (y + (0.0010 if rosy else 0.0)), at[1]) @ ROT("X", -90 * face))
        lift = 0.0012 if ground else 0.0
        lift += 0.0012 if rosy else 0.0
        lay = MOVE(at[0], face * (y + lift), at[1]) @ ROT("X", -90 * face)
        K.lathe(seats, [(0.0, 0.0), (R, 0.0), (R, 0.0016), (R * 0.90, 0.0026), (R * 0.72, 0.0020), (0.0, 0.0020)], seg=32, mat=P.m("trim"),
                axis_matrix=lay)
    lift = (0.0012 if ground else 0.0) + (0.0012 if rosy else 0.0)
    K.face_gems(stones, at[0], at[1], y + lift + 0.0019, radius, P.m("gem"), facets=12, both=len(faces) == 2, height=0.62, table=0.40)


def burning(P, grounds, lights, pts, wide, face_out=0.0002):
    """A burning line on a face: a dark channel drawn to points at both ends and a wavering line of light in it.
    pts: [(x, y, z)] on the face (y signed)."""
    n = len(pts) - 1
    radii = [wide * min(1.0, 0.18 + 0.82 * min(i, n - i) / max(n * 0.12, 1)) for i in range(n + 1)]
    K.tube(grounds, pts, radii, seg=8, mat=P.m("dark"), reference=(0, 1, 0), flat=0.0008 / wide)
    lit = [(x, y + math.copysign(0.0006, y), z) for x, y, z in pts[2:-2]]
    K.tube(lights, lit, [r * 0.40 for r in radii[2:-2]], seg=8, mat=P.m("rune"), reference=(0, 1, 0), flat=0.0008 / (wide * 0.40))


def _wrap_angle(a):
    return (a + math.pi) % (2 * math.pi) - math.pi


def braid(im, top, length, core, mat, crossings, wide=0.0062, tall=0.0015, lift=0.0020, rows=28):
    """Two flat cords each way wound round a grip from `top` down `length`, over and under in turn: they cross on the
    front and the back `crossings` times and leave diamonds of the grip between. core(z) -> (rx, ry) of the grip.
    Returns the diamonds' middles on the front, [z]."""
    omega = math.pi * crossings / length
    strips = ((1, -math.pi / 2), (1, math.pi / 2), (-1, -math.pi / 2), (-1, math.pi / 2))
    n = crossings * rows
    w = wide / 2
    for sigma, phi in strips:
        centre = []
        for i in range(n + 1):
            d = length * i / n
            th = phi + sigma * omega * d
            up = 0.0
            rx, ry = core(top - d)
            win = 2.4 * w / ((rx + ry) / 2)
            for s2, p2 in strips:
                if s2 == sigma:
                    continue
                delta = _wrap_angle(th - (p2 + s2 * omega * d))
                if abs(delta) < win:
                    dc = d - delta / (2 * sigma * omega)
                    q = round(dc * 2 * omega / math.pi)
                    if (q % 2 == 0) == (sigma > 0):
                        up += lift * math.cos(math.pi / 2 * delta / win) ** 2
            extra = 0.0010 + tall / 2 + up
            centre.append((Vector(((rx + extra) * math.cos(th), (ry + extra) * math.sin(th), top - d)), th, rx, ry))
        rings = []
        for i, (p, th, rx, ry) in enumerate(centre):
            a, b = centre[max(i - 1, 0)][0], centre[min(i + 1, n)][0]
            t = (b - a).normalized()
            nrm = Vector((math.cos(th) * ry, math.sin(th) * rx, 0.0)).normalized()
            across = t.cross(nrm).normalized()
            nrm = across.cross(t).normalized()
            rings.append([p + across * (w * math.cos(2 * math.pi * k / 8)) + nrm * (tall / 2 * math.sin(2 * math.pi * k / 8)) for k in range(8)])
        K.loft(im, rings, mat=mat, cap_start=mat, cap_end=mat)
    return [top - length * (m + 0.5) / crossings for m in range(crossings)]


# ------------------------------------------------------------------------------------------------ blades

HF_BLADES = {   # the width (of the type's), the point's share, the fuller's width and where it ends
    "longsword": dict(wide=1.20, point=0.17, fuller=0.0085, f_end=0.64),
    "dagger": dict(wide=1.16, point=0.24, fuller=0.0058, f_end=0.56),
    "greatsword": dict(wide=1.14, point=0.16, fuller=0.0110, f_end=0.66),
    "zweihander": dict(wide=1.14, point=0.16, fuller=0.0100, f_end=0.68),
    "rapier": dict(wide=1.12, point=0.22, fuller=0.0, f_end=0.50),
}


def blade_lines(kind, spec):
    """(outline(s), section(s), point, fuller): the edges' x along the blade (straight, a long even taper, a full ogival
    point) and the front (-Y) face's points across it, as forge.blade builds it (curve 1)."""
    b = HF_BLADES[kind]
    length = spec["blade"]
    h0, h1 = spec["half"][0] * b["wide"], spec["half"][1] * b["wide"]
    point = b["point"]
    thick = (spec["thick"][0] * 1.08, spec["thick"][1] * 1.08)
    start = 0.026 * (0.7 + 0.3 * spec["orn"]) * 0.72 / length - 0.022       # the fuller's round end under the collar
    fuller = (b["fuller"], b["f_end"], b["f_end"])

    def half(s):
        if s < 1 - point:
            v = s / (1 - point)
            return h0 + (h1 - h0) * v + h0 * 0.025 * math.sin(math.pi * v)
        u = (s - (1 - point)) / point
        return h1 * max(1 - u ** 1.7, 0.0) ** 0.75

    def outline(s):
        return -half(s), half(s)
    return outline, make_section(half, thick, point, start, fuller), point, thick, start, fuller


def make_section(half, thick, point, start, fuller):
    """section(s): the front (-Y) face's points across a straight blade at s, as forge.blade builds it (curve 1)."""
    def section(s):
        h = max(half(s), 0.0004)
        t = (thick[0] + (thick[1] - thick[0]) * s) * (1 - 0.75 * smoothstep(1 - point, 1.0, s))
        bv = min(0.0058 * max(1.0, h / 0.0325) ** 0.7, h * 0.42)
        tb = t * 0.5 * 0.42
        f = fuller[0] * F._round_end((s - start) / 0.020) * F._round_end((fuller[1] - s) / 0.13)
        f = min(f, max(h - bv - 0.0015, 0.0))
        d = min(0.0023, f + 0.0003) if f > 1e-5 else 0.0
        front = [(-h + bv, -tb)] + [((-h + bv) + (-f + h - bv) * u, -tb + (-(t / 2) + tb) * u) for u in (0.25, 0.5, 0.75)]
        front += [(f * q, -(t / 2) + d * e) for q, e in ((-1.0, 0.0), (-0.93, 0.62), (-0.6, 0.9), (0.0, 1.0), (0.6, 0.9), (0.93, 0.62), (1.0, 0.0))]
        front += [(f + (h - bv - f) * u, -(t / 2) + (-tb + t / 2) * u) for u in (0.25, 0.5, 0.75)] + [(h - bv, -tb)]
        return front
    return section


def blade(P, kind, spec):
    """long-blade, short-blade, heavy-blade, thin-blade: a straight two-edged blade, broad and heavy, a long even taper
    to a full point, a broad fuller rising from a collar cut to a point. Copper collar; copper in
    the fuller; the fuller burning."""
    tier = P.tier
    length = spec["blade"]
    outline, section, point, thick, start, fuller = blade_lines(kind, spec)
    o = spec["orn"]
    zc = 0.026 * (0.7 + 0.3 * o)                                    # the collar's point
    zone = min(0.22 * length, 0.17)
    s0 = (zc * 0.72) / length
    deep = P.m("deep") if tier < 2 else P.m("trim") if tier < 4 else P.m("dark")
    F.blade(P.piece("blade", 2.5), length,      # hard at the ridge: the halves shade apart the whole length
            None, thick, (P.m("body"), P.m("edge"), deep), fuller=fuller, outline=outline, point=point,
            start=start, dense=((s0, min(s0 + zone * 1.3 / length, 0.9)), (fuller[1] - 0.15, fuller[1] + 0.03), (1 - point - 0.02, 1.0)))
    h = outline(0.0)[1] + 0.0024
    collar = P.m("steel") if tier < 1 else P.m("trim")
    K.slab(P.piece("collar", 30.0), [(-h, -0.0040), (h, -0.0040), (h, zc * 0.62), (0.0, zc), (-h, zc * 0.62)], thick[0] + 0.0050, 0.0012,
           mat=collar)
    if tier >= 4 and fuller[0] > 0:
        lights = P.piece("fuller-light")
        s_a, s_b = start + 0.03, fuller[1] - 0.04
        for f in (-1, 1):
            pts = []
            for i in range(97):
                s = s_a + (s_b - s_a) * i / 96
                sec = section(s)
                x0, x1 = sec[4][0], sec[10][0]
                pts.append(((x0 + x1) / 2 + (x1 - x0) * 0.18 * wave(s, length / 0.05, seed=2.0), f * (abs(sec[7][1]) - 0.0006), s * length))
            K.tube(lights, pts, [0.0013 * min(1.0, 0.2 + 0.8 * min(i, 96 - i) / 8) for i in range(97)], seg=8, mat=P.m("rune"), reference=(0, 1, 0),
                   flat=1.0)
    if tier >= 4 and fuller[0] == 0:
        grounds, glows = P.piece("line-ground"), P.piece("line-light")
        for f in (-1, 1):
            pts = [(0.0, f * (abs(section(s)[7][1]) + 0.0002), s * length) for s in [s0 + zone / length + 0.02 + 0.45 * i / 60 for i in range(61)]]
            burning(P, grounds, glows, pts, 0.0016)


# ------------------------------------------------------------------------------------------------ crossguards

HF_GUARDS = {   # the crescent's half height at the middle, its depth, how high its horns rise (of its reach), its reach (of span)
    "longsword": dict(bar=0.0135, depth=0.026, rise=0.30, reach=0.84),
    "dagger": dict(bar=0.0110, depth=0.021, rise=0.28, reach=0.90),
    "greatsword": dict(bar=0.0160, depth=0.031, rise=0.28, reach=0.82),
    "zweihander": dict(bar=0.0160, depth=0.031, rise=0.26, reach=0.82),
    "rapier": dict(bar=0.0100, depth=0.019, rise=0.32, reach=0.86),
}


def crescent(spec, g):
    """(reach, lower(t), upper(t)) of the crescent guard, t in -1..1 across it: deep at the middle, its horns rising and
    ending broad."""
    gz, S = spec["gz"], spec["span"] * g["reach"]
    H, bar = S * g["rise"], g["bar"]

    def lower(t):
        return gz - bar + H * abs(t) ** 1.8

    def upper(t):
        a = abs(t)
        return lower(t) + 2 * bar * (0.58 + 0.42 * max(1 - a ** 2.0, 0.0) ** 0.9 + 0.30 * smoothstep(0.62, 1.0, a))
    return S, lower, upper


def crossguard(P, kind, spec):
    """A heavy crescent under the blade, its horns rising and ending broad. A copper lip under the blade's collar and copper sheaths on the horns; the ember at the middle; the
    sheaths cut in tongues of flame; a burning line along each horn."""
    tier = P.tier
    g = HF_GUARDS[kind]
    S, lower, upper = crescent(spec, g)
    gz, depth, bar = spec["gz"], g["depth"], g["bar"]
    n = 48
    ts = [-1 + 2 * i / n for i in range(n + 1)]
    outline = [(S * t, lower(t)) for t in ts] + [(S * t, upper(t)) for t in reversed(ts)]
    K.slab(P.piece("crescent", 24.0), outline, depth, 0.0034, mat=P.m("metal"), crown=0.0014)
    y = depth / 2 + 0.0014
    sheath_t = 0.76
    if kind == "rapier":
        foot = spec["grip_top"] - spec["grip"] - 0.004
        pts = K.curve_points([(S * 0.55, lower(0.55) + 0.003), (0.054, gz - 0.028), (0.058, foot + 0.050), (0.032, foot + 0.006)], 18)
        K.tube(P.piece("bow", 30.0), [(x, 0.0, z) for x, z in pts], [0.0046 * (1 - 0.30 * i / 17) for i in range(18)], seg=10,
               mat=P.m("metal") if tier < 1 else P.m("trim"), reference=(0, 1, 0), flat=1.1)
    if tier >= 1:
        bw = outline_half = spec["half"][0] * HF_BLADES[kind]["wide"] + 0.0046
        top = upper(0.0)
        K.slab(P.piece("lips"), clipped(-bw, bw, top - 0.0012, top + 0.0030, 0.0009), depth + 0.0036, 0.0009, mat=P.m("trim"))
        tips = P.piece("tips", 30.0)
        for sign in (-1, 1):
            ends = [sign * (sheath_t + (1 - sheath_t) * i / 14) for i in range(15)]
            # The sheath's end a hair (PROUD) beyond the horn's end face: in one plane, which of the two shows would be
            # the renderer's choice (GM3 step 18).
            xs = [S * t for t in ends[:-1]] + [S * ends[-1] + sign * F.PROUD]
            rim = [(x, lower(t) - 0.0008) for x, t in zip(xs, ends)] + [(x, upper(t) + 0.0008) for x, t in reversed(list(zip(xs, ends)))]
            if tier >= 3:
                # The sheath's inner end cut in three tongues of flame reaching toward the middle.
                z0, z1 = lower(sign * sheath_t) - 0.0008, upper(sign * sheath_t) + 0.0008
                cut = []
                for i in range(1, 30):
                    q = i / 30
                    k, p = divmod(q * 3, 1.0)
                    reach = (0.075 if int(k) == 1 else 0.050) * S * lick(p, 0.55)
                    cut.append((sign * (S * sheath_t - reach), z1 + (z0 - z1) * q))
                rim = rim + cut
            K.slab(tips, rim, depth + 0.0024, 0.0012, mat=P.m("trim"))
    if tier >= 2:
        ember(P, P.piece("ember-seat"), P.piece("ember"), (0.0, gz - bar * 0.05), bar * 0.60, y - 0.0006)
    if tier >= 4:
        grounds, glows = P.piece("line-ground"), P.piece("line-light")
        for sign in (-1, 1):
            for f in (-1, 1):
                pts = []
                for i in range(31):
                    t = sign * (0.30 + 0.40 * i / 30)
                    pts.append((S * t, f * (y + 0.0006), (lower(t) + upper(t)) / 2 + bar * 0.12 * wave(i / 30, 1.2, seed=1.0)))
                burning(P, grounds, glows, pts, 0.0024)


# ------------------------------------------------------------------------------------------------ sword handles

def _pommel(P, name, pz, rx, ry, k):
    """The heavy lozenge pommel under pz: a five-sided plate drawn to a point below, deeply bevelled and cushioned. A
    copper girdle round it; the ember."""
    tier = P.tier
    W, T = 2 * rx * 2.05 * k, 0.048 * k
    depth = 2 * ry + 0.0080
    out = [(0.0, pz - T), (-W / 2, pz - T * 0.36), (-rx * 1.10, pz + 0.002), (rx * 1.10, pz + 0.002), (W / 2, pz - T * 0.36)]
    K.slab(P.piece(name, 24.0), K.rounded(out, 0.0035, steps=4), depth, 0.0030, mat=P.m("metal"), crown=0.0)   # round corners: no bevel seams
    cz = pz - T * 0.42
    if tier >= 1:
        grow = 1 + 0.0028 / (T * 0.5)
        K.slab(P.piece(name + "-girdle"), K.rounded([(x * grow, min(cz + (z - cz) * grow, pz + 0.002)) for x, z in out], 0.0040, steps=4), 0.0050,
               0.0012, mat=P.m("trim"))
    if tier >= 2:
        r = min(W * 0.15, T * 0.17)
        ember(P, P.piece(name + "-seat"), P.piece(name + "-ember"), (0.0, cz), r, depth / 2 + 0.0024)


def sword_handle(P, kind, spec):
    """short-handle and medium-handle on a blade: a grip of the wood braided with flat dark cords, over and under, between
    two collars, and the heavy lozenge pommel. Copper collars; the ember in the middle diamond; collars cut in tongues of
    flame; embers in the other diamonds."""
    tier, k = P.tier, spec["pommel"] * 1.30
    top, length, rx, ry = spec["grip_top"], spec["grip"], spec["rx"], spec["ry"]
    oval = ry / rx

    def core(z):
        u = (top - z) / length
        f = 1 - 0.045 * math.sin(math.pi * u)
        return rx * f, ry * f
    stations = [(top - length * i / 12, core(top - length * i / 12)[0]) for i in range(13)]
    F.rod(P.piece("grip", 22.0), list(reversed(stations)), P.m("hold"), oval=oval)
    crossings = max(4, round(length / 0.021))
    b0, b1 = top - 0.0060, length - 0.0120
    windows = braid(P.piece("braid", 30.0), b0, b1, core, P.m("wrap"), crossings)
    fitting = P.m("steel") if tier < 1 else P.m("trim")
    collars = P.piece("collars", 30.0)
    for z in (top - 0.0035, top - length + 0.0045):
        band(collars, z, rx + 0.0008, 0.0090, fitting, oval=(ry + 0.0008) / (rx + 0.0008), out=0.0040)
    middle = windows[(len(windows) - 1) // 2]
    if tier >= 2:
        rr, _ = core(middle)
        ember(P, P.piece("ember-seat"), P.piece("ember"), (0.0, middle), min(0.0046, rr * 0.33), ry * 0.97)
    if tier >= 3:
        tongues = P.piece("tongues", 30.0)
        r = rx + 0.0050
        tongued(tongues, top - 0.0076, r, P.m("trim"), way=-1, count=8, high=0.0130, oval=(ry + 0.0050) / r)
        tongued(tongues, top - length + 0.0086, r, P.m("trim"), way=1, count=8, high=0.0130, oval=(ry + 0.0050) / r)
    if tier >= 4:
        lights = P.piece("embers")
        step = b1 / crossings
        for z in windows:
            if abs(z - middle) < 1e-6:
                continue
            for f in (-1, 1):
                F.plate_xz(lights, lozenge(rx * 0.62, step * 0.46), 0.0012, 0.0003, P.m("rune"), at=(0.0, z), y=f * (core(z)[1] + 0.0002))
    _pommel(P, "pommel", top - length + 0.0010, rx, ry, k)


# ------------------------------------------------------------------------------------------------ hafts and their caps

def haft(P, kind, spec):
    """medium-handle and long-handle (and short-handle under a blunt head): a straight haft, braided under the hands.
    Steel collars, then copper and three copper bands under the head; the ember over the hand; collars cut in tongues of
    flame and a sun of flames round the ember; a burning line up the haft and embers in the braid's diamonds."""
    tier, r, top, butt = P.tier, spec["r"], spec["top"], spec["butt"]
    two, spear = spec.get("two"), spec["family"] == "spear"
    oval = 1.0 if spear else 0.92
    high = 0.066
    low = max((spec["hand2"] if two else 0.0) - 0.066, butt + 0.030)
    socket_low = top - spec["socket"]
    F.rod(P.piece("shaft", 30.0), [(butt, r * 0.98), (butt + 0.04, r), (top - spec.get("seat", 0.004), r * 0.96)], P.m("body"), oval=oval)

    def core(z):
        return r, r * oval
    crossings = max(4, round((high - low) / 0.024))
    windows = braid(P.piece("braid", 30.0), high, high - low, core, P.m("wrap"), crossings, wide=0.0058)
    fitting = P.m("steel") if tier < 1 else P.m("trim")
    collars = P.piece("collars", 30.0)
    for z in (high + 0.0040, low - 0.0040):
        band(collars, z, r + 0.0008, 0.0090, fitting, oval=oval, out=0.0036)
    y = r * oval
    if tier >= 1:
        bands = P.piece("bands", 30.0)
        z0 = socket_low - 0.016 if spec["family"] != "flail" else top - 0.050
        for i in range(3):
            band(bands, z0 - 0.0140 * i, r - 0.0002, 0.0055, P.m("trim"), oval=oval, out=0.0024)
    ez = high + 0.0270
    if tier >= 2:
        ember(P, P.piece("ember-seat"), P.piece("ember"), (0.0, ez), min(0.0046, r * 0.32), y - 0.0004)
    if tier >= 3:
        tongues = P.piece("tongues", 30.0)
        rr = r + 0.0044
        tongued(tongues, high - 0.0040, rr, P.m("trim"), way=-1, count=8, oval=(r * oval + 0.0044) / rr)
        tongued(tongues, low + 0.0040, rr, P.m("trim"), way=1, count=8, oval=(r * oval + 0.0044) / rr)
    if tier >= 4:
        lights = P.piece("embers")
        step = (high - low) / crossings
        for z in windows:
            for f in (-1, 1):
                F.plate_xz(lights, lozenge(r * 0.66, step * 0.46), 0.0012, 0.0003, P.m("rune"), at=(0.0, z), y=f * (y + 0.0002))
        z_a, z_b = ez + 0.030, (socket_low - 0.016 - 0.040) if spec["family"] != "flail" else top - 0.090
        if z_b - z_a > 0.06:
            grounds, glows = P.piece("line-ground"), P.piece("line-light")
            for f in (-1, 1):
                pts = [(r * 0.10 * wave(i / 40, (z_b - z_a) / 0.12, seed=0.4), f * (y + 0.0002), z_a + (z_b - z_a) * i / 40) for i in range(41)]
                burning(P, grounds, glows, pts, 0.0024)


def butt_cap(P, kind, spec):
    """pommel on a hafted weapon: a sleeve and a turned knob. Copper bands; the ember on the knob's end; a collar cut in
    tongues of flame; a ring of light round the knob."""
    tier, r = P.tier, spec["r"]
    k = 1.30 if spec.get("two") else 0.96 if spec.get("small") or spec["family"] == "flail" else 1.10
    oval = 1.0 if spec["family"] == "spear" else 0.92
    metal, trim = P.m("metal"), P.m("trim")
    F.rod(P.piece("cap", 30.0), [(0.036, r + 0.0012), (0.032, r + 0.0032), (0.008, r + 0.0032), (0.000, r + 0.0062 * k), (-0.010 * k, r + 0.0080 * k),
                                 (-0.019 * k, r + 0.0050 * k), (-0.024 * k, r * 0.40)], metal, oval=oval, seg=32)
    if tier >= 1:
        bands = P.piece("bands", 30.0)
        band(bands, 0.0300, r + 0.0030, 0.0050, trim, oval=oval, out=0.0022)
        band(bands, 0.0040, r + 0.0036, 0.0050, trim, oval=oval, out=0.0024)
    if tier >= 2:
        z = -0.024 * k
        K.lathe(P.piece("ember-seat", 30.0), [(0.0, z + 0.0010), (0.0072, z + 0.0010), (0.0072, z - 0.0006), (0.0062, z - 0.0016), (0.0, z - 0.0016)],
                seg=28, mat=trim)
        K.gem(P.piece("ember"), (0.0, 0.0, z - 0.0016), 0.0048, facets=12, mat=P.m("gem"), axis_matrix=ROT("X", 180), back=False, height=0.62,
              table=0.40)
    if tier >= 3:
        tongued(P.piece("tongues", 30.0), 0.0280, r + 0.0044, trim, way=-1, count=8, low=0.0028, high=0.0100, oval=oval)
    if tier >= 4:
        K.torus(P.piece("light", 30.0), r + 0.0080 * k + 0.0004, 0.0012, P.m("rune"), seg=36, around=8, flat=1.4,
                matrix=MOVE(0, 0, -0.010 * k) @ Matrix.Diagonal((1.0, oval, 1.0, 1.0)))


# ------------------------------------------------------------------------------------------------ axe heads

def axe_head(P, kind, spec):
    """axe-head: a broad rounded blade with a long beard, heavy at the eye, its edge ground
    bright; a short square poll behind the eye. Copper bands on the eye; the ember on the cheek; a
    collar cut in tongues of flame on the eye; a burning line along the edge's grind."""
    import rt
    tier, k, r, eye_len = P.tier, spec["head"] * 1.08, spec["r"], spec["socket"]
    body, edge, trim = P.m("body"), P.m("edge"), P.m("trim")
    rx, ry = r + 0.0080, r * 0.92 + 0.0070
    oval = ry / rx
    kk = 0.6 + 0.4 * k
    F.rod(P.piece("eye", 30.0), [(-eye_len, rx * 0.92), (-eye_len + 0.006, rx), (0.004, rx), (0.010, rx * 0.86)], body, oval=oval)
    zc = -0.040
    upper = rt._sampled([(0.008, zc + 0.030), (0.042, zc + 0.034), (0.080, zc + 0.046), (0.110, zc + 0.068), (0.126, zc + 0.096)], k)
    lower = rt._sampled([(0.008, zc - 0.030), (0.034, zc - 0.048), (0.058, zc - 0.084), (0.086, zc - 0.120), (0.120, zc - 0.148)], k)
    thick = Curve1([(0.0, 0.0230 * k), (0.30, 0.0140 * k), (1.0, 0.0080 * k)])
    point, half = F.axe_blade(P.piece("blade", 30.0), lower, upper, 0.036 * k, thick, (body, edge), ground=0.84)
    zk = zc * k
    F.block_x(P.piece("poll", 30.0), [(-rx + 0.004, 0.0140 * k, 0.0200 * k, zk), (-rx - 0.012 * k, 0.0140 * k, 0.0200 * k, zk),
                                      (-rx - 0.022 * k, 0.0125 * k, 0.0180 * k, zk)], body, corner=0.0050 * k, steps=2)
    spire(P.piece("finial", 30.0), 0.0090, rx * 0.80, 0.0420 * kk, body if tier < 1 else trim, matrix=Matrix.Diagonal((1.0, oval, 1.0, 1.0)))
    depth = face_depth(point, half)
    if tier >= 4:
        line = [point(0.80 + 0.025 * wave(v, 1.6, seed=0.3) * smoothstep(0.0, 0.12, min(v, 1 - v)), v) for v in [0.06 + 0.88 * i / 40 for i in range(41)]]
        grounds, glows = P.piece("line-ground"), P.piece("line-light")
        for f in (-1, 1):
            burning(P, grounds, glows, [(x, f * (depth(x, z) + 0.0002), z) for x, z in line], 0.0030 * kk)
    if tier >= 1:
        bands = P.piece("bands", 30.0)
        for z in (-eye_len + 0.010, -0.002):
            band(bands, z, rx - 0.0004, 0.0080, trim, oval=oval, out=0.0028)
    cx, cz = point(0.64, 0.50)
    if tier >= 2:
        ember(P, P.piece("ember-seat"), P.piece("ember"), (cx, cz), 0.0066 * k, half(0.64, 0.50) - 0.0004)
    if tier >= 3:
        tongued(P.piece("tongues", 30.0), -eye_len + 0.016, rx + 0.0040, trim, way=1, count=8, oval=(ry + 0.0040) / (rx + 0.0040))


# ------------------------------------------------------------------------------------------------ blunt heads

def blunt_head(P, kind, spec):
    """blunt-head: the six-sided mace, the barrel hammer with its hoops, the eight-sided studded club, the flail's
    studded ball on its chain."""
    {"mace": _mace, "hammer": _hammer, "knob": _club, "flail": _flail}[spec["family"]](P, spec)


def _mace(P, spec):
    tier, r = P.tier, spec["r"]
    body, trim = P.m("body"), P.m("trim")
    F.rod(P.piece("collar", 30.0), [(-0.050, r + 0.0035), (-0.045, r + 0.0065), (-0.012, r + 0.0065), (0.004, r + 0.0100)], body)
    F.rod(P.piece("head", 20.0), [(0.000, r + 0.0080), (0.010, 0.0260), (0.020, 0.0330), (0.092, 0.0330), (0.102, 0.0260), (0.112, 0.0130)], body, seg=6)
    flanges = P.piece("flanges", 30.0)
    blade = [(0.020, 0.006), (0.032, 0.010), (0.050, 0.026), (0.059, 0.056), (0.050, 0.086), (0.032, 0.102), (0.020, 0.108)]
    for i in range(6):
        F.plate_xz(flanges, blade, 0.0110, 0.0032, body, matrix=ROT("Z", 60.0 * i))
    rims = P.piece("rims", 20.0)
    ring = P.m("steel") if tier < 1 else trim if tier < 4 else P.m("rune")
    for z in (0.017, 0.095):
        F.rod(rims, [(z - 0.0026, 0.0340), (z + 0.0026, 0.0340)], ring, seg=6)
    spire(P.piece("finial", 30.0), 0.1100, 0.0120, 0.0380, body if tier < 1 else trim)
    if tier >= 1:
        band(P.piece("bands", 30.0), -0.0400, r + 0.0061, 0.0080, trim, out=0.0026)
    if tier >= 2:
        ember(P, P.piece("ember-seat"), P.piece("ember"), (0.0, 0.0560), 0.0064, 0.0330 * math.cos(math.pi / 6) - 0.0002)
    if tier >= 3:
        tongued(P.piece("tongues", 30.0), -0.0110, r + 0.0090, trim, way=1, count=8, low=0.0030, high=0.0130)


def _hammer(P, spec):
    """The smith's hammer: a broad flat face on one side, a cross peen on the other."""
    tier, r = P.tier, spec["r"]
    body, trim = P.m("body"), P.m("trim")
    cz = -0.064
    F.block_x(P.piece("block", 30.0), [(-0.120, 0.0340, 0.0340, cz), (-0.114, 0.0400, 0.0400, cz), (-0.040, 0.0400, 0.0400, cz),
                                       (-0.010, 0.0350, 0.0370, cz), (0.030, 0.0320, 0.0380, cz), (0.085, 0.0160, 0.0370, cz),
                                       (0.122, 0.0068, 0.0340, cz)], body, corner=0.0055, steps=2)
    F.rod(P.piece("collar", 30.0), [(-0.170, r + 0.0040), (-0.165, r + 0.0075), (cz - 0.034, r + 0.0075)], body)
    if tier >= 1:
        band(P.piece("bands", 30.0), -0.160, r + 0.0071, 0.0090, trim, out=0.0028)
    if tier >= 2:
        ember(P, P.piece("ember-seat"), P.piece("ember"), (-0.0040, cz), 0.0072, 0.0345)
    if tier >= 3:
        tongued(P.piece("tongues", 30.0), cz - 0.0350, r + 0.0090, trim, way=-1, count=8, low=0.0030, high=0.0130)
    if tier >= 4:
        F.block_x(P.piece("light", 30.0), [(-0.030, 0.0384, 0.0394, cz), (-0.025, 0.0384, 0.0394, cz)], P.m("rune"), corner=0.0060, steps=2)


def _club(P, spec):
    tier, r = P.tier, spec["r"]
    body, trim = P.m("body"), P.m("trim")
    sides = [(0.000, 0.0270), (0.060, 0.0330), (0.150, 0.0440), (0.205, 0.0470), (0.238, 0.0430)]

    def radius_at(z):
        for (za, ra), (zb, rb) in zip(sides, sides[1:]):
            if z <= zb:
                return ra + (rb - ra) * (z - za) / (zb - za)
        return sides[-1][1]
    F.rod(P.piece("collar", 30.0), [(-0.045, r + 0.0040), (-0.040, r + 0.0075), (-0.012, r + 0.0075)], body)
    head = IM("head")
    F.rod(head, [(-0.016, r + 0.0060), (-0.008, 0.0240)] + sides + [(0.250, 0.0340), (0.256, 0.0180)], body, seg=8)
    P.piece("head", 20.0).merge(head, ROT("Z", 22.5))
    apothem = math.cos(math.pi / 8)
    studs = P.piece("studs", 30.0)
    stud = P.m("steel") if tier < 2 else trim
    ez = 0.1400
    for i in range(8):
        a = math.radians(45.0 * i)
        out = Vector((math.cos(a), math.sin(a), 0.0))
        for z in ((0.085, 0.200) if i % 2 else (0.140,)):
            if tier >= 2 and i in (2, 6) and abs(z - ez) < 0.03:
                continue
            c = out * (radius_at(z) * apothem) + Vector((0, 0, z))
            F.stud(studs, tuple(c), tuple(out), (0, 0, 1), 0.0095, 0.0110, stud)
    spire(P.piece("finial", 30.0), 0.2550, 0.0170, 0.0420, body if tier < 1 else trim)
    if tier >= 1:
        bands = P.piece("bands", 30.0)
        band(bands, 0.0150, radius_at(0.015) - 0.0004, 0.0100, trim, out=0.0060)
        band(bands, 0.2380, radius_at(0.238) - 0.0030, 0.0100, trim, out=0.0070)
    if tier >= 2:
        ember(P, P.piece("ember-seat"), P.piece("ember"), (0.0, ez), 0.0080, radius_at(ez) * apothem - 0.0002)
    if tier >= 3:
        tongued(P.piece("tongues", 30.0), -0.0100, r + 0.0090, trim, way=1, count=8, low=0.0030, high=0.0120)
    if tier >= 4:
        grounds, glows = P.piece("line-ground"), P.piece("line-light")
        for f in (-1, 1):
            pts = [(0.0020 * wave(i / 30, 1.4), f * (radius_at(z) * apothem + 0.0002), z) for i, z in enumerate(0.030 + 0.085 * j / 30 for j in range(31))]
            burning(P, grounds, glows, pts, 0.0030)


def _flail(P, spec):
    import rt
    tier, r = P.tier, spec["r"]
    body, trim, steel = P.m("body"), P.m("trim"), P.m("steel")
    F.rod(P.piece("cap", 30.0), [(-0.035, r + 0.0030), (-0.031, r + 0.0055), (0.002, r + 0.0055), (0.010, r + 0.0030), (0.013, r * 0.4)],
          steel if tier < 1 else trim)
    chain = P.piece("chain", 40.0)
    F.link(chain, (0.0, 0.0, 0.018), 0.026, 0.020, 0.0030, steel, matrix=ROT("Z", 90))
    path = rt.FLAIL_PATH
    pts = K.curve_points(path, 40)
    for i in range(4):
        j = round(4 + 31 * (i + 0.5) / 4)
        x, z = pts[j]
        ahead, behind = pts[min(j + 2, 39)], pts[max(j - 2, 0)]
        lean = math.degrees(math.atan2(ahead[0] - behind[0], ahead[1] - behind[1]))
        F.link(chain, (x, 0.0, z), 0.030, 0.019, 0.0030, steel, matrix=ROT("Y", lean) @ ROT("Z", 0 if i % 2 else 90))
    bx, bz, radius = path[-1][0] + 0.004, path[-1][1] - 0.058, 0.0400
    F.link(chain, (bx - 0.002, 0.0, bz + radius + 0.0140), 0.0280, 0.018, 0.0030, steel)     # long enough to meet the last link
    F.ball(P.piece("ball", 40.0), (bx, 0.0, bz), radius, body, seg=28, rows=14)
    lay = MOVE(bx, 0, bz)
    fitting = body if tier < 1 else trim
    K.lathe(P.piece("crown", 30.0), [(0.0, 0.0330), (0.0170, 0.0330), (0.0170, 0.0410), (0.0100, 0.0470), (0.0, 0.0470)], seg=24, mat=fitting,
            axis_matrix=lay)
    studs = P.piece("studs", 30.0)
    for lat in (-35.0, 10.0):
        for i in range(6):
            a = math.radians(60.0 * i + (30.0 if lat > 0 else 0.0))
            if tier >= 2 and abs(math.degrees(a) % 360 - 270) < 1 and lat > 0:
                continue
            n = Vector((math.cos(math.radians(lat)) * math.cos(a), math.cos(math.radians(lat)) * math.sin(a), math.sin(math.radians(lat))))
            F.stud(studs, tuple(Vector((bx, 0, bz)) + n * radius), tuple(n), (0, 0, 1), 0.0085, 0.0140, steel if tier < 2 else trim)
    if tier >= 1:
        band(P.piece("bands", 30.0), -0.024, r + 0.0051, 0.0075, trim, out=0.0026)
    if tier >= 2:
        z = bz + radius * math.sin(math.radians(10.0))
        K.face_gems(P.piece("ember"), bx, z, radius * math.cos(math.radians(10.0)) - 0.0010, 0.0052, P.m("gem"), facets=12, both=True, height=0.62,
                    table=0.40)
    if tier >= 3:
        tongued(P.piece("tongues", 30.0), bz + 0.0330, 0.0180, trim, way=-1, count=8, low=0.0024, high=0.0100, matrix=MOVE(bx, 0, 0))
    if tier >= 4:
        K.torus(P.piece("light", 30.0), radius + 0.0002, 0.0014, P.m("rune"), seg=40, around=8, flat=1.2,
                matrix=MOVE(bx, 0, bz - radius * 0.42) @ Matrix.Diagonal((math.cos(math.asin(0.42)), math.cos(math.asin(0.42)), 1.0, 1.0)))


# ------------------------------------------------------------------------------------------------ spearheads

def spearhead(P, kind, spec):
    """spearhead: a broad straight leaf with a fuller, on a long socket; the lance's two
    leaves crossed. Copper bands on the socket; the ember on the socket and copper in the fuller; a collar cut in tongues
    of flame under the leaf; the fuller burning."""
    tier, r, socket = P.tier, spec["r"], spec["socket"]
    lance = spec.get("lance")
    body, edge, trim = P.m("body"), P.m("edge"), P.m("trim")
    length = 0.40 if lance else 0.31
    broad, at = (0.0270, 0.22) if lance else (0.0380, 0.30)

    def w(s):
        if s < at:
            return 0.0110 + (broad - 0.0110) * math.sin(math.pi / 2 * s / at) ** 0.9
        return broad * max(1 - ((s - at) / (1 - at)) ** 1.6, 0.0) ** 0.80

    def outline(s):
        return -w(s), w(s)
    thick = (0.0160, 0.0080)
    point, start = 0.30, -0.03            # the fuller runs down into the socket (open the whole leaf)
    fuller = (0.0050 if not lance else 0.0038, 0.58, 0.58)
    section = make_section(w, thick, point, start, fuller)
    deep = P.m("deep") if tier < 2 else trim if tier < 4 else P.m("dark")
    F.blade(P.piece("leaf", 2.5), length, None, thick, (body, edge, deep), fuller=fuller, outline=outline, point=point, start=start,
            root=-0.004, dense=((0.0, 0.26), (fuller[1] - 0.15, fuller[1] + 0.03), (1 - point - 0.02, 1.0)))
    if lance:
        cross = IM("cross")
        F.blade(cross, length * 0.92, None, (0.0120, 0.0060), (body, edge, body), fuller=(0.0, 0.5, 0.5), outline=lambda s: (-w(s) * 0.72, w(s) * 0.72),
                point=point, start=start, root=-0.004)
        P.piece("cross-leaf", 2.5).merge(cross, ROT("Z", 90))
    F.rod(P.piece("socket", 30.0), [(-socket, r + 0.0030), (-socket + 0.005, r + 0.0050), (-0.020, r + 0.0040), (-0.012, 0.0120), (0.002, 0.0110),
                                    (0.008, 0.0040)], body)
    if tier >= 1:
        bands = P.piece("bands", 30.0)
        for i in range(3):
            band(bands, -socket + 0.012 + 0.012 * i, r + 0.0046 - 0.0002 * i, 0.0050, trim, out=0.0022)
    if tier >= 2:
        z = -socket * 0.50 + 0.010
        ember(P, P.piece("ember-seat"), P.piece("ember"), (0.0, z), 0.0044, r + 0.0038)
    if tier >= 3:
        tongued(P.piece("tongues", 30.0), -0.0120, 0.0130, trim, way=1, count=8, low=0.0026, high=0.0110)
    if tier >= 4:
        lights = P.piece("fuller-light")
        s_a, s_b = start + 0.06, fuller[1] - 0.06
        for f in (-1, 1):
            pts = []
            for i in range(73):
                s = s_a + (s_b - s_a) * i / 72
                sec = section(s)
                x0, x1 = sec[4][0], sec[10][0]
                pts.append(((x0 + x1) / 2 + (x1 - x0) * 0.18 * wave(s, length / 0.05, seed=2.0), f * (abs(sec[7][1]) - 0.0006), s * length))
            K.tube(lights, pts, [0.0011 * min(1.0, 0.2 + 0.8 * min(i, 72 - i) / 8) for i in range(73)], seg=8, mat=P.m("rune"), reference=(0, 1, 0),
                   flat=1.0)


# ------------------------------------------------------------------------------------------------ the quarterstaff

def staff_shaft(P, kind, spec):
    """staff-shaft as a quarterstaff's main part: a straight shaft. Three copper bands in each half; the ember in place
    of the middle band; collars cut in tongues of flame toward it; a burning line along each end."""
    tier, r, top, butt, cap = P.tier, spec["r"], spec["top"], spec["butt"], spec["cap"]
    trim = P.m("trim")
    high, low = 0.066 + 0.02, spec["hand2"] - 0.066 - 0.02
    upper, lower = (top - cap + high) / 2, (butt + cap + low) / 2
    F.rod(P.piece("shaft", 30.0), [(butt, r), (top, r)], P.m("body"))
    gap = 0.026
    if tier >= 1:
        bands = P.piece("bands", 30.0)
        for c in (upper, lower):
            for dz in ((-gap, 0.0, gap) if tier < 2 else (-gap, gap) if tier < 3 else ()):
                band(bands, c + dz, r - 0.0002, 0.0055, trim, out=0.0024)
    if tier >= 2:
        seats, stones = P.piece("ember-seats"), P.piece("embers")
        for c in (upper, lower):
            ember(P, seats, stones, (0.0, c), min(0.0046, r * 0.30), r - 0.0004)
    if tier >= 3:
        tongues = P.piece("tongues", 30.0)
        for c in (upper, lower):
            tongued(tongues, c + gap, r + 0.0030, trim, way=-1, count=8)
            tongued(tongues, c - gap, r + 0.0030, trim, way=1, count=8)
    if tier >= 4:
        grounds, glows = P.piece("line-ground"), P.piece("line-light")
        for za, zb in ((upper + gap + 0.030, top - cap - 0.030), (lower - gap - 0.030, butt + cap + 0.030)):
            for f in (-1, 1):
                pts = [(r * 0.10 * wave(i / 40, abs(zb - za) / 0.12, seed=0.9), f * (r + 0.0002), za + (zb - za) * i / 40) for i in range(41)]
                burning(P, grounds, glows, pts, 0.0024)


def staff_caps(P, kind, spec):
    """reinforcement on a quarterstaff: the shaft braided under the hands and a turned cap on each end. Copper collars
    and rims; the ember on each cap; collars cut in tongues of flame; embers in the braid's diamonds and a ring of light
    on each cap."""
    tier, r, top, butt, cap = P.tier, spec["r"], spec["top"], spec["butt"], spec["cap"]
    metal, trim = P.m("metal"), P.m("trim")
    high, low = 0.066, spec["hand2"] - 0.066

    def core(z):
        return r, r
    crossings = max(4, round((high - low) / 0.024))
    windows = braid(P.piece("braid", 30.0), high, high - low, core, P.m("wrap"), crossings, wide=0.0058)
    fitting = P.m("steel") if tier < 1 else trim
    collars = P.piece("collars", 30.0)
    for z in (high + 0.0040, low - 0.0040):
        band(collars, z, r + 0.0008, 0.0090, fitting, out=0.0036)
    f_ = r + 0.0040
    for name, end, way in (("top", top, 1), ("foot", butt, -1)):
        lay = MOVE(0, 0, end) @ ROT("X", 0 if way < 0 else 180)          # built as the foot's, turned over for the top
        sleeve = IM("sleeve")
        F.rod(sleeve, [(cap, r + 0.0016), (cap - 0.005, f_), (0.012, f_), (0.004, f_ + 0.0030), (-0.004, f_ + 0.0010), (-0.010, f_ * 0.55),
                       (-0.012, 0.0)], metal, cap_end=False)
        P.piece(f"cap-{name}", 30.0).merge(sleeve, lay)
        if tier >= 1:
            rims = IM("rims")
            band(rims, cap - 0.004, f_ - 0.0004, 0.0060, trim, out=0.0024)
            band(rims, 0.0000, f_ + 0.0026, 0.0050, trim, out=0.0020)
            P.piece(f"rims-{name}", 30.0).merge(rims, lay)
        if tier >= 2:
            z = end - way * (cap * 0.52)
            ember(P, P.piece(f"seat-{name}"), P.piece(f"ember-{name}"), (0.0, z), 0.0040, f_ - 0.0006)
        if tier >= 3:
            t = IM("tongues")
            tongued(t, cap - 0.008, f_ + 0.0010, trim, way=-1, count=8, low=0.0024, high=0.0090)
            P.piece(f"tongues-{name}", 30.0).merge(t, lay)
        if tier >= 4:
            ring = IM("ring")
            K.torus(ring, f_ * 0.62, 0.0014, P.m("rune"), seg=32, around=8, flat=1.0, matrix=MOVE(0, 0, -0.0105))
            P.piece(f"light-{name}", 30.0).merge(ring, lay)
    if tier >= 4:
        lights = P.piece("embers")
        step = (high - low) / crossings
        for z in windows:
            for f in (-1, 1):
                F.plate_xz(lights, lozenge(r * 0.66, step * 0.46), 0.0012, 0.0003, P.m("rune"), at=(0.0, z), y=f * (r + 0.0002))


# ------------------------------------------------------------------------------------------------ bows

def bow_limbs(P, kind, spec):
    """small-limb, short-limb and long-limb: Roundtable's curve, the limbs bound often, each tip capped. Copper bindings
    and caps; the ember where each limb leaves the grip and a copper line down each limb; collars cut in tongues of
    flame by the embers; the line burning (a compound bow: its wheels' spokes alight)."""
    import rt
    tier, half = P.tier, spec["half"]
    body, trim = P.m("body"), P.m("trim")
    compound = bool(spec.get("compound"))
    path = rt.bow_path(spec)
    n = len(path)
    wide = Curve1([(0.0, spec["wide"][0]), (0.16, spec["wide"][0]), (0.45, spec["wide"][0] * 1.02), (1.0, spec["wide"][1])])
    deep = Curve1([(0.0, spec["deep"][0]), (0.16, spec["deep"][0]), (0.50, spec["deep"][0] * 0.84), (1.0, spec["deep"][1])])
    cut = rt.compound_wheel(spec)[3] + 1 if compound else n
    stave = P.piece("stave", 40.0)
    whole = [(x, 0.0, -z) for x, z in reversed(path[1:cut])] + [(x, 0.0, z) for x, z in path[:cut]]
    shares = [i / (n - 1) for i in range(cut - 1, 0, -1)] + [i / (n - 1) for i in range(cut)]
    across = Vector((0, 1, 0))
    rings = []
    for i, p in enumerate(whole):
        a, b = Vector(whole[max(i - 1, 0)]), Vector(whole[min(i + 1, len(whole) - 1)])
        out = across.cross((b - a).normalized()).normalized()
        w, d = wide(shares[i]), deep(shares[i])
        ring = []
        for k in range(16):
            angle = 2 * math.pi * k / 16
            c, s_ = math.cos(angle), math.sin(angle)
            ring.append(Vector(p) + out * (d * c) + across * (w * s_ * 0.86))
        rings.append(stave.add(ring))
    for r0, r1 in zip(rings, rings[1:]):
        stave.bridge(r0, r1, body)
    stave.fan(rings[0], Vector(whole[0]), body, flip=True)
    stave.fan(rings[-1], Vector(whole[-1]), body)

    def at(share, sign):
        f = share * (n - 1)
        i = min(int(f), n - 2)
        a, b = Vector((path[i][0], 0, path[i][1] * sign)), Vector((path[i + 1][0], 0, path[i + 1][1] * sign))
        return a + (b - a) * (f - i), (b - a).normalized()

    def laid(share, sign):
        p, t = at(share, sign)
        return MOVE(*p) @ Vector((0, 0, 1)).rotation_difference(t).to_matrix().to_4x4()

    def side(share):
        return wide(share) * 0.86
    f = (half / 0.5) ** 0.5
    fitting = P.m("steel") if tier < 1 else trim
    if not compound:
        caps = P.piece("caps", 30.0)
        for sign in (-1, 1):
            one = IM("cap")
            F.ring_band(one, 0.0, deep(0.975) + 0.0012, side(0.975) + 0.0012, 0.030 * f, fitting, seg=20, bulge=0.0010)
            caps.merge(one, laid(0.975, sign))
    binds = P.piece("bindings")
    places = (0.34, 0.62, 0.84) if tier >= 1 else (0.62,)
    for sign in (-1, 1):
        for share in places:
            one = IM("bind")
            F.ring_band(one, 0.0, deep(share) + 0.0010, side(share) + 0.0010, 0.0090, P.m("wrap") if tier < 1 else trim, seg=20, bulge=0.0012)
            binds.merge(one, laid(share, sign))
    s_root = spec["grip"] / half + 0.050 / f
    if tier >= 2:
        seats, stones = P.piece("ember-seats"), P.piece("embers")
        for sign in (-1, 1):
            p, _ = at(s_root, sign)
            ember(P, seats, stones, (p.x, p.z), min(deep(s_root) * 0.62, 0.0050), side(s_root))
        lines = P.piece("line")
        grounds = P.piece("line-ground") if tier >= 4 else None
        for sign in (-1, 1):
            for face in (-1, 1):
                pts = []
                for i in range(41):
                    share = s_root + 0.06 + (0.80 - s_root - 0.06) * i / 40
                    q, _ = at(share, sign)
                    pts.append((q.x, face * (side(share) + 0.0003), q.z))
                if tier >= 4:
                    burning(P, grounds, lines, pts, 0.0026)
                else:
                    F.strip_on(lines, pts, 0.0016, 0.0009, P.m("inlay"))
    if tier >= 3:
        tongues = P.piece("tongues", 30.0)
        for sign in (-1, 1):
            share = s_root + 0.035 / f
            one = IM("t")
            tongued(one, 0.0, deep(share) + 0.0030, trim, way=-1, count=8, low=0.0024, high=0.0100,
                    oval=(side(share) + 0.0030) / (deep(share) + 0.0030))
            tongues.merge(one, laid(share, sign) @ (ROT("X", 180) if sign < 0 else Matrix.Identity(4)))
    if spec.get("heavy"):
        plates = P.piece("plates")
        for sign in (-1, 1):
            one = IM("plate")
            F.ring_band(one, 0.0, deep(0.47) + 0.0012, side(0.47) + 0.0012, 0.050, P.m("steel") if tier < 1 else trim, seg=20, bulge=0.0010)
            plates.merge(one, laid(0.47, sign))
    if compound:
        cx, cz, radius, _ = rt.compound_wheel(spec)
        steel = P.m("steel")
        wheels, hubs = P.piece("wheels", 35.0), P.piece("hubs", 35.0)
        for sign in (-1, 1):
            one = IM("wheel")
            K.lathe(one, [(radius - 0.0075, -0.0042), (radius - 0.0010, -0.0042), (radius, -0.0030), (radius, 0.0030), (radius - 0.0010, 0.0042),
                          (radius - 0.0075, 0.0042), (radius - 0.0075, -0.0042)], seg=40, mat=steel if tier < 1 else trim)
            for k in range(6):
                bar = IM("spoke")
                F.block_x(bar, [(0.004, 0.0018, 0.0024, 0.0), (radius - 0.006, 0.0018, 0.0024, 0.0)], steel if tier < 4 else P.m("rune"), corner=0.0008)
                one.merge(bar, ROT("Z", 60.0 * k))
            wheels.merge(one, MOVE(cx, 0, sign * cz) @ ROT("X", 90))
            hub = IM("hub")
            K.lathe(hub, [(0.0, -0.0150), (0.0070, -0.0150), (0.0095, -0.0125), (0.0095, 0.0125), (0.0070, 0.0150), (0.0, 0.0150)], seg=20, mat=fitting)
            hubs.merge(hub, MOVE(cx, 0, sign * cz) @ ROT("X", 90))
            if tier >= 2:
                K.face_gems(P.piece("hub-embers"), cx, sign * cz, 0.0150, 0.0050, P.m("gem"), facets=12, both=True, height=0.62, table=0.40)


def bow_grip(P, kind, spec):
    """reinforcement on a bow: the grip braided between two collars. Copper collars; the ember in the middle diamond;
    collars cut in tongues of flame; embers in the other diamonds."""
    tier, g = P.tier, spec["grip"]
    rx, ry = spec["deep"][0] + 0.0030, spec["wide"][0] * 0.86 + 0.0030
    x0 = spec["grip_x"] + 0.004
    lay = MOVE(x0, 0, 0)

    def core(z):
        return rx, ry
    under = IM("under")
    F.rod(under, [(-g, rx - 0.0006), (g, rx - 0.0006)], P.m("accent"), oval=(ry - 0.0006) / (rx - 0.0006))
    P.piece("under", 22.0).merge(under, lay)
    crossings = max(4, round(2 * g / 0.022))
    cords = IM("braid")
    windows = braid(cords, g - 0.0020, 2 * g - 0.0040, core, P.m("wrap"), crossings, wide=0.0056)
    P.piece("braid", 30.0).merge(cords, lay)
    collars = P.piece("collars", 30.0)
    fitting = P.m("steel") if tier < 1 else P.m("trim")
    for way in (-1, 1):
        band(collars, way * (g + 0.0010), rx + 0.0010, 0.0090, fitting, oval=(ry + 0.0010) / (rx + 0.0010), out=0.0034, matrix=lay)
    middle = windows[(len(windows) - 1) // 2]
    if tier >= 2:
        ember(P, P.piece("ember-seat"), P.piece("ember"), (x0, middle), min(0.0040, rx * 0.36), ry + 0.0004)
    if tier >= 3:
        t = IM("tongues")
        tongued(t, g - 0.0030, rx + 0.0044, P.m("trim"), way=-1, count=8, low=0.0024, high=0.0100, oval=(ry + 0.0044) / (rx + 0.0044))
        tongued(t, -g + 0.0030, rx + 0.0044, P.m("trim"), way=1, count=8, low=0.0024, high=0.0100, oval=(ry + 0.0044) / (rx + 0.0044))
        P.piece("tongues", 30.0).merge(t, lay)
    if tier >= 4:
        lights = P.piece("embers")
        step = (2 * g - 0.0040) / crossings
        for z in windows:
            if abs(z - middle) < 1e-6:
                continue
            for f in (-1, 1):
                F.plate_xz(lights, lozenge(rx * 0.66, step * 0.46), 0.0012, 0.0003, P.m("rune"), at=(x0, z), y=f * (ry + 0.0002))


# ------------------------------------------------------------------------------------------------ the crossbow

def heft(P, kind, spec):
    """heft: the crossbow's stock (Roundtable's measures), a braided grip with the lozenge pommel for its foot, a shod
    butt and a line down each cheek. Copper shoe, collars and line; the ember on each cheek; a collar cut in tongues of
    flame on the grip; the lines burning and embers in the braid's diamonds."""
    import rt_xbow as X
    tier = P.tier
    body, trim = P.m("body"), P.m("trim")
    fitting = P.m("steel") if tier < 1 else trim
    F.block_x(P.piece("stock", 30.0), X.stock_stations(spec), body, corner=0.0040, steps=2)
    g0, g1 = spec["grip"]
    r = spec["grip_r"]
    grip = P.piece("grip", 30.0)
    F.rod(grip, [(g0 + 0.002, r * 0.98), (g1 - 0.004, r * 0.98)], body, seg=24, oval=0.90)
    F.rod(grip, [(g1 - 0.008, r * 1.02), (g1 - 0.002, r * 1.10), (g1 + 0.010, r * 1.22)], body, seg=24, oval=0.90)

    def core(z):
        return r * 0.98, r * 0.98 * 0.90
    top, length = g1 - 0.010, (g1 - 0.010) - (g0 + 0.008)
    crossings = max(3, round(length / 0.022))
    windows = braid(P.piece("braid", 30.0), top, length, core, P.m("wrap"), crossings, wide=0.0056)
    collars = P.piece("collars", 30.0)
    for z in (g1 - 0.0080, g0 + 0.0060):
        band(collars, z, r + 0.0008, 0.0070, fitting, oval=0.90, out=0.0032)
    _pommel(P, "grip-pommel", g0 + 0.0030, r, r * 0.90, 0.62)
    _, _, bz = X.stock_at(spec, -0.236)
    F.block_x(P.piece("shoe", 30.0), [(-0.2475, 0.0160, 0.0160, bz), (-0.2440, 0.0200, 0.0200, bz), (-0.2250, 0.0200, 0.0200, bz)], fitting, corner=0.0055,
              steps=2)
    xs = [-0.215 + (0.330 + 0.215) * i / 60 for i in range(61)]
    if tier >= 1:
        lines = P.piece("line")
        grounds = P.piece("line-ground") if tier >= 4 else None
        for f in (-1, 1):
            pts = []
            for x in xs:
                w, h, cz = X.stock_at(spec, x)
                pts.append((x, f * (w + 0.0003), cz + 0.0010 * wave((x + 0.215) / 0.545, 3.0) * (1 if tier >= 4 else 0)))
            if tier >= 4:
                burning(P, grounds, lines, pts, 0.0024)
            else:
                F.strip_on(lines, pts, 0.0014, 0.0008, trim)
    if tier >= 2:
        w, h, cz = X.stock_at(spec, -0.150)
        ember(P, P.piece("ember-seat"), P.piece("ember"), (-0.150, cz), 0.0052, w + 0.0006)
    if tier >= 3:
        tongued(P.piece("tongues", 30.0), g1 - 0.0120, r + 0.0042, trim, way=-1, count=8, low=0.0024, high=0.0090, oval=(r * 0.90 + 0.0042) / (r + 0.0042))
    if tier >= 4:
        lights = P.piece("embers")
        step = length / crossings
        for z in windows:
            for f in (-1, 1):
                F.plate_xz(lights, lozenge(r * 0.62, step * 0.46), 0.0012, 0.0003, P.m("rune"), at=(0.0, z), y=f * (r * 0.98 * 0.90 + 0.0002))


def mechanism(P, kind, spec):
    """mechanism: a flat prod with capped tips in a housing, the lock between two round-ended plates, a curved trigger
    and a stirrup. Copper rims and caps; copper lock plates with the ember; a sun of flames round it and copper flames on
    the housing; the caps alight and the flames' hearts."""
    import rt_xbow as X
    tier = P.tier
    body, edge, trim = P.m("body"), P.m("edge"), P.m("trim")
    fitting = P.m("steel") if tier < 1 else trim
    pz, nx = X.prod_height(spec), spec["nut_x"]
    path = X.prod_path(spec)
    n = len(path)
    radii = [0.0034 + 0.0032 * (1 - abs(-1 + 2 * i / (n - 1)) ** 1.5) for i in range(n)]
    K.tube(P.piece("prod", 30.0), [(x, y, pz) for x, y in path], radii, seg=12, mat=body, reference=(0, 0, 1), flat=2.2)
    caps = P.piece("tips", 30.0)
    for i0, i1 in ((0, 3), (n - 1, n - 4)):
        a, b = Vector((path[i0][0], path[i0][1], pz)), Vector((path[i1][0], path[i1][1], pz))
        one = IM("cap")
        F.rod(one, [(0.0, 0.0050), (0.020, 0.0050), (0.026, 0.0030), (0.028, 0.0010)], fitting if tier < 4 else P.m("rune"), oval=2.0, seg=16)
        caps.merge(one, MOVE(*b) @ Vector((0, 0, 1)).rotation_difference((a - b).normalized()).to_matrix().to_4x4() @ ROT("Z", 90))
    hw, hh, hc = X.stock_at(spec, 0.380)
    F.block_x(P.piece("housing", 30.0), [(0.3480, hw + 0.0010, hh + 0.0010, hc), (0.3510, hw + 0.0034, hh + 0.0034, hc),
                                         (0.4090, hw + 0.0034, hh + 0.0034, hc), (0.4120, hw + 0.0010, hh + 0.0010, hc)], body, corner=0.0040, steps=1)
    loop = K.curve_points([(0.406, 0.0120), (0.440, 0.0340), (0.490, 0.0300), (0.508, 0.0), (0.490, -0.0300), (0.440, -0.0340), (0.406, -0.0120)], 24)
    K.tube(P.piece("stirrup", 30.0), [(x, y, hc) for x, y in loop], 0.0044, seg=8, mat=body, reference=(0, 0, 1), flat=0.9)
    w, h, cz = X.stock_at(spec, nx)
    top = cz + h
    lock = P.piece("lock")
    plate = [(0.034 * math.cos(math.radians(a)) * (1.0 if abs(math.cos(math.radians(a))) > 0.0 else 1.0), top - 0.0140 + 0.0125 * math.sin(math.radians(a)))
             for a in range(0, 360, 15)]
    plate = [(x * 1.0 if abs(x) < 0.022 else math.copysign(0.022 + (abs(x) - 0.022) * 0.9, x), z) for x, z in plate]
    for face in (-1, 1):
        F.plate_xz(lock, plate, 0.0030, 0.0009, body if tier < 2 else trim, at=(nx, 0.0), y=face * (w + 0.0010))
    K.lathe(P.piece("nut", 30.0), [(0.0, -0.0150), (0.0092, -0.0150), (0.0106, -0.0132), (0.0106, 0.0132), (0.0092, 0.0150), (0.0, 0.0150)],
            seg=20, mat=edge, axis_matrix=MOVE(nx, 0, top - 0.0015) @ ROT("X", 90))
    pull = K.curve_points([(0.0500, 0, 0.036), (0.0520, 0, 0.016), (0.0610, 0, -0.002), (0.0780, 0, -0.011), (0.0900, 0, -0.006), (0.0880, 0, 0.002)], 20)
    trigger = P.piece("trigger", 30.0)
    K.tube(trigger, pull, [0.0034 - 0.0014 * (q / 19) for q in range(20)], seg=8, mat=edge, reference=(0, 1, 0), flat=1.6)
    K.bead(trigger, tuple(pull[-1]), 0.0036, edge, seg=10)
    if tier >= 1:
        rims = P.piece("rims", 30.0)
        for x in (0.3525, 0.4075):
            F.block_x(rims, [(x - 0.0026, hw + 0.0034, hh + 0.0034, hc), (x - 0.0014, hw + 0.0052, hh + 0.0052, hc),
                             (x + 0.0014, hw + 0.0052, hh + 0.0052, hc), (x + 0.0026, hw + 0.0034, hh + 0.0034, hc)], trim, corner=0.0048, steps=1)
    if tier >= 2:
        ember(P, P.piece("ember-seat"), P.piece("ember"), (nx, top - 0.0140), 0.0050, w + 0.0040, ground=True)
    if tier >= 3:
        flames = P.piece("flames")
        hearts = P.piece("flame-hearts") if tier >= 4 else None
        for f in (-1, 1):
            cluster(flames, trim, (0.3800, hc - hh * 0.62), hh * 1.30, 0.034, hw + 0.0034, f)
            if hearts:
                cluster(hearts, P.m("rune"), (0.3800, hc - hh * 0.62 + hh * 0.08), hh * 1.30 * 0.58, 0.034 * 0.46, hw + 0.0034 + 0.0014, f, depth=0.0008)
