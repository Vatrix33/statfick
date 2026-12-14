# GM3 step 9: Roundtable's parts. "Knightly steel in the oldest patterns": clean, straight, knightly lines. The ladder
# (the user's O3: one shape, each rarity adds finish and pieces): common plain; uncommon a middle plate, ribs, ferrules
# and rims; rare the gilded lily, a gilded fuller and a blue stone; epic the crown; legendary the table's ring with its
# twelve seats.
import math

from mathutils import Vector

import itemkit as K
from itemkit import IM, MOVE, ROT, Curve1, smoothstep
import forge as F

MAKER = "roundtable"


# ------------------------------------------------------------------------------------------------ blades

def blade(P, kind, spec):
    """long-blade (longsword), short-blade (dagger), heavy-blade (greatsword, zweihander), thin-blade (rapier)."""
    tier = P.tier
    fuller = P.m("inlay") if tier >= 2 else P.m("deep")
    mats = (P.m("body"), P.m("edge"), fuller)
    length, half, thick = spec["blade"], spec["half"], spec["thick"]
    im = P.piece("blade", 12.0)
    if kind == "longsword":
        F.blade(im, length, half, thick, mats, fuller=(0.0075, 0.44, 0.88), point=0.105)
    elif kind == "dagger":
        F.blade(im, length, half, thick, mats, fuller=(0.0046, 0.46, 0.80), point=0.26, start=0.05)
    elif kind == "greatsword":
        F.blade(im, length, half, thick, mats, fuller=(0.0125, 0.50, 0.90), point=0.095)
    elif kind == "zweihander":
        # A ricasso to grip above the guard, two parrying lugs, then the long blade.
        def outline(s):
            if s < 0.150:
                h = 0.0265
            elif s < 0.182:
                h = 0.0265 + (0.0700 - 0.0265) * ((s - 0.150) / 0.032) ** 1.5           # the lug's lower edge, out and up
            elif s < 0.190:
                h = 0.0700 + (0.0480 - 0.0700) * ((s - 0.182) / 0.008)                  # cut back under its point
            elif s < 0.25:
                h = 0.0480 + (half[0] - 0.0480) * ((s - 0.190) / 0.060) ** 0.55
            elif s < 0.905:
                h = half[0] + (half[1] - half[0]) * ((s - 0.25) / 0.655)
            else:
                h = half[1] * (1 - (s - 0.905) / 0.095) ** 0.92
            return -h, h
        F.blade(im, length, None, thick, mats, fuller=(0.0090, 0.58, 0.90), outline=outline, point=0.095, start=0.265,
                dense=((0.13, 0.26),))
    elif kind == "rapier":
        rib = P.m("inlay") if tier >= 2 else P.m("body")
        F.leaf(im, length, half, thick, (P.m("body"), P.m("edge"), rib), rib=0.0017 if tier >= 2 else 0.0, point=0.085, bevel=0.34,
               rows=64)
    else:
        raise KeyError(kind)


# ------------------------------------------------------------------------------------------------ crossguards

GUARDS = {
    "longsword": dict(bar=0.0105, block=0.0160, depth=0.028),
    "dagger": dict(bar=0.0078, block=0.0118, depth=0.022),
    "greatsword": dict(bar=0.0125, block=0.0190, depth=0.034),
    "zweihander": dict(bar=0.0120, block=0.0185, depth=0.033),
    "rapier": dict(bar=0.0066, block=0.0098, depth=0.0170),
}


def crossguard(P, kind, spec):
    """A straight bar with block ends; a middle plate and ribs; gilded lily ends and a stone; the crown; the table's
    ring about the blade's root."""
    tier = P.tier
    g = GUARDS[kind]
    span, bar, block, depth, o, gz = spec["span"], g["bar"], g["block"], g["depth"], spec["orn"], spec["gz"]
    body, trim = P.m("metal"), P.m("trim")
    bt = spec["thick"][0] / 2 + 0.0007                   # just proud of the blade's faces
    im = P.piece("bar")
    a, b = 0.022 * o, 0.032 * o
    outline = [(-span, -block), (-span + a, -block), (-span + b, -bar), (span - b, -bar), (span - a, -block),
               (span, -block), (span, block), (span - a, block), (span - b, bar), (-span + b, bar),
               (-span + a, block), (-span, block)]
    K.slab(im, K.rounded([(x, z + gz) for x, z in outline], 0.0016), depth, 0.0026, mat=body)
    if kind == "rapier":
        _cup(P, spec, g)
    if tier >= 1:
        # A middle plate over the blade's root, and a rib along the bar in the lighter tone.
        im = P.piece("plate")
        w, low, high, top = 0.0185 * o + 0.004 * (1 - o), bar + 0.003, bar - 0.0025, bar + 0.0110 * o
        plate = [(-w, -low), (w, -low), (w, high), (0.0, top), (-w, high)]
        K.slab(im, K.rounded([(x, z + gz) for x, z in plate], 0.0014), depth + 0.005, 0.0028, mat=body if tier < 2 else trim)
        for sign in (-1, 1):
            x0, x1 = w + 0.006 * o, span - b - 0.005 * o
            if x1 - x0 > 0.006:
                rib = [(sign * x0, -bar * 0.27), (sign * x1, -bar * 0.27), (sign * x1, bar * 0.27), (sign * x0, bar * 0.27)]
                K.slab(im, [(x, z + gz) for x, z in rib], depth + 0.0022, 0.0011, mat=P.m("metal.edge") if tier < 2 else trim)
    if tier >= 2:
        # Rare: the ends grow gilded lily heads, a stone sits in the middle plate.
        im = P.piece("lily")
        for sign in (-1, 1):
            K.slab(im, K.rounded([(sign * (span - 0.003 + z), gz + x * sign) for x, z in F.lily(0.042 * o)], 0.0012, steps=2),
                   depth * 0.64, 0.0013, mat=trim)
        im = P.piece("stone")
        if kind == "rapier":
            K.face_gems(im, 0.0, gz + 0.0140, 0.0440, 0.0080, P.m("gem"))
        else:
            K.face_gems(im, 0.0, gz + 0.0015 * o, depth / 2 + 0.0025, 0.0088 * (0.55 + 0.45 * o), P.m("gem"))
    if tier >= 3:
        # Epic: the crown. Tongues up the blade's faces, and two crown points with a bead on each arm.
        im = P.piece("crown")
        tw = min(0.0135 * o, spec["half"][0] * 0.62)
        for face in (-1, 1):
            tongue = [(-tw, 0.0), (tw, 0.0), (tw * 0.93, 0.046 * o), (0.0, 0.104 * o), (-tw * 0.93, 0.046 * o)]
            K.slab(im, tongue, 0.0030, 0.0010, mat=trim, y=face * (bt + 0.0006))
        crown = [(0.027, 0.0), (0.034, 0.012), (0.041, 0.030), (0.047, 0.052), (0.053, 0.030), (0.060, 0.015), (0.067, 0.022),
                 (0.074, 0.038), (0.080, 0.020), (0.090, 0.0)]
        if span > 0.10:
            for sign in (-1, 1):
                K.slab(im, [(sign * u * o, gz + bar - 0.002 + v * o) for u, v in crown], depth * 0.5, 0.0020, mat=trim)
                for u, v in ((0.047, 0.052), (0.074, 0.038)):
                    K.bead(im, (sign * u * o, 0.0, gz + bar - 0.002 + (v + 0.0030) * o), 0.0046 * o, trim)
        else:
            # A short bar carries one crown point a side.
            small = [(0.020, 0.0), (0.027, 0.012), (0.034, 0.034), (0.041, 0.012), (0.048, 0.0)]
            k = span / 0.060
            for sign in (-1, 1):
                K.slab(im, [(sign * u * k, gz + bar - 0.002 + v * k) for u, v in small], depth * 0.5, 0.0016, mat=trim)
                K.bead(im, (sign * 0.034 * k, 0.0, gz + bar - 0.002 + 0.0365 * k), 0.0036, trim)
    if tier >= 4:
        # Legendary: the table itself, a ring about the blade's root with its twelve seats. It stands on the bar,
        # clear of the hand.
        im = P.piece("ring")
        ro = spec.get("ring", o)
        r_in, r_out, half_t = 0.0740 * ro, 0.0920 * ro, 0.0092 * (0.6 + 0.4 * ro)
        ring = table_ring(r_in, r_out, half_t, trim, P.m("gem"), 0.0058 * (0.5 + 0.5 * ro))
        im.merge(ring, MOVE(0, 0, gz - bar + r_out - 0.002) @ ROT("X", 90))


def table_ring(r_in, r_out, half_t, trim, gem, gem_r, rim=False, stones=12, seg=96):
    """The table: a flat ring about Z with its twelve seats, stones on its two faces (or round its rim)."""
    ring = IM("ring")
    c = min(0.0022, half_t * 0.4, (r_out - r_in) * 0.25)
    K.lathe(ring, [(r_in, -half_t + c), (r_in + c, -half_t), (r_out - c, -half_t), (r_out, -half_t + c), (r_out, half_t - c),
                   (r_out - c, half_t), (r_in + c, half_t), (r_in, half_t - c), (r_in, -half_t + c)], seg=seg, mat=trim)
    for i in range(stones):
        angle = 2 * math.pi * (i + 0.5) / stones
        if rim:
            K.gem(ring, (r_out * math.cos(angle), r_out * math.sin(angle), 0.0), gem_r, facets=6, mat=gem,
                  axis_matrix=ROT("Z", math.degrees(angle)) @ ROT("Y", 90), back=False, height=0.5)
        else:
            for face in (-1, 1):
                K.gem(ring, ((r_in + r_out) / 2 * math.cos(angle), (r_in + r_out) / 2 * math.sin(angle), face * (half_t - 0.0002)),
                      gem_r, facets=6, mat=gem, axis_matrix=ROT("X", 0 if face > 0 else 180), back=False, height=0.5)
    return ring


def _cup(P, spec, g):
    """The rapier's cup under the blade's root and its knuckle bow."""
    tier, gz = P.tier, spec["gz"]
    body, trim = P.m("metal"), P.m("trim")
    im = P.piece("cup", 40.0)
    # A shallow dish, its bowl toward the blade: the hand sits behind its rim.
    radius, tall, wall = 0.047, 0.036, 0.0024
    rows = 14
    outer = [(radius * math.cos(math.radians(90 * i / rows)), tall * math.sin(math.radians(90 * i / rows))) for i in range(rows)]
    inner = [((radius - wall) * math.cos(math.radians(90 * i / rows)), (tall - wall) * math.sin(math.radians(90 * i / rows)))
             for i in range(rows)]
    hole = 0.0115
    profile = [(r, z) for r, z in inner if r > hole] + [(hole, tall - wall), (hole, tall)] + [(r, z) for r, z in reversed(outer) if r > hole]
    profile = [(radius - wall, 0.0)] + profile[1:] + [(radius - wall, 0.0)]
    rim = P.m("metal.edge") if tier == 1 else trim if tier >= 2 else body
    mats = [body] * (len(profile) - 2) + [rim]
    K.lathe(im, profile, seg=48, mats=mats, axis_matrix=MOVE(0, 0, gz + g["bar"] * 0.2))
    if tier >= 1:
        K.torus(im, radius - wall / 2, 0.0030, rim, seg=48, around=8, matrix=MOVE(0, 0, gz + g["bar"] * 0.2))
    # The knuckle bow: from the bar's end down beside the grip, ending free by the pommel.
    bow = P.piece("bow", 40.0)
    x0 = spec["span"] - 0.012
    low = spec["grip_top"] - spec["grip"] - 0.006
    points = K.curve_points([(x0, 0.0, gz - 0.004), (x0 + 0.012, 0.0, gz - 0.030), (x0 + 0.004, 0.0, (gz + low) / 2 - 0.006),
                             (x0 - 0.022, 0.0, low + 0.016), (x0 - 0.044, 0.0, low + 0.004)], 28)
    K.tube(bow, points, [0.0042 - 0.0012 * (i / 27) for i in range(28)], seg=10, mat=body if tier < 2 else trim, flat=0.8)
    K.bead(bow, points[-1], 0.0046, body if tier < 2 else trim)


# ------------------------------------------------------------------------------------------------ sword handles

def sword_handle(P, kind, spec):
    """short-handle and medium-handle on a blade: a wound grip between ferrules and a wheel pommel; the wheel gains a
    rim, then gilding and a stone, then the table's beads."""
    tier, k = P.tier, spec["pommel"]
    top, length, rx, ry = spec["grip_top"], spec["grip"], spec["rx"], spec["ry"]
    metal, trim = P.m("metal"), P.m("trim")
    turns = max(5, round(length / 0.0165))
    F.grip(P.piece("grip", 22.0), length, rx, ry, P.m("hold"), top=top, turns=turns)
    ferrule = metal if tier < 2 else trim
    if tier >= 1:
        im = P.piece("ferrules")
        F.ring_band(im, top - 0.0085, rx + 0.0016, ry + 0.0016, 0.0075, ferrule)
        F.ring_band(im, top - length + 0.002, rx + 0.0008, ry + 0.0008, 0.0075, ferrule)
    if spec.get("two") and tier >= 1:
        # Two hands: a ring between them.
        F.ring_band(P.piece("ferrules"), spec["hand"] - 0.070, rx + 0.0024, ry + 0.0022, 0.0080, ferrule)
    elif tier >= 3:
        F.ring_band(P.piece("ferrules"), top - length * 0.5, rx + 0.0024, ry + 0.0022, 0.0060, ferrule)
    if spec.get("two") and tier >= 3:
        for share in (0.21, 0.79):
            F.ring_band(P.piece("ferrules"), top - length * share, rx + 0.0022, ry + 0.0020, 0.0052, ferrule)
    # The pommel.
    radius = (0.0265, 0.0275, 0.0290, 0.0290, 0.0310)[tier] * k
    thick = (0.020 if tier < 2 else 0.021) * (0.5 + 0.5 * k)
    pz = top - length - radius + 0.003
    im = P.piece("pommel")
    if tier == 0:
        F.wheel(im, pz, radius, thick, metal)
    elif tier == 1:
        F.wheel(im, pz, radius, thick, metal, rim=(metal, 0.0065 * k), boss=(P.m("metal.edge"), 0.0085 * k, 0.0035 * k))
    else:
        F.wheel(im, pz, radius, thick, metal, rim=(trim, 0.0078 * k))
        K.face_gems(P.piece("pommel-stone"), 0.0, pz, thick / 2, (0.0125 if tier < 4 else 0.0140) * k, P.m("gem"))
    if tier >= 3:
        beads = P.piece("pommel-beads")
        for i in range(12):
            angle = 2 * math.pi * (i + 0.5) / 12
            K.bead(beads, ((radius + 0.0022 * k) * math.cos(angle), 0.0, pz + (radius + 0.0022 * k) * math.sin(angle)), 0.0040 * k, trim,
                   seg=10)
    K.lathe(im, [(0.0, 0.0), (0.0050 * k, 0.0), (0.0058 * k, -0.004 * k), (0.0040 * k, -0.0085 * k), (0.0, -0.0095 * k)], seg=14,
            mat=metal if tier < 2 else trim, axis_matrix=MOVE(0, 0, pz - radius + (0.001 if tier < 3 else -0.004 * k)))


# ------------------------------------------------------------------------------------------------ hafts and their caps

def haft(P, kind, spec):
    """medium-handle and long-handle (and short-handle under a blunt head): a plain straight haft, a wound strap where
    the hands hold it; ferrules, then langets under the head ending in a lily, rings along the shaft, stones."""
    tier, r, top, butt = P.tier, spec["r"], spec["top"], spec["butt"]
    oval = 1.0 if spec["family"] == "spear" else 0.92
    metal, trim = P.m("metal"), P.m("trim")
    fitting = metal if tier < 2 else trim
    F.rod(P.piece("shaft", 40.0), [(butt, r * 0.98), (butt + 0.04, r), (top - spec.get("seat", 0.004), r * 0.95)], P.m("body"), seg=24,
          oval=oval)
    # The strap under the hands.
    high = 0.066
    low = (spec["hand2"] if spec.get("two") else 0.0) - 0.066
    low = max(low, butt + 0.030)
    length = high - low
    F.grip(P.piece("wrap", 22.0), length, r + 0.0017, r * oval + 0.0017, P.m("wrap"), top=high, turns=max(5, round(length / 0.0165)),
           barrel=0.03)
    if tier >= 1:
        im = P.piece("ferrules")
        F.ring_band(im, high + 0.004, r + 0.0030, r * oval + 0.0030, 0.0080, fitting)
        F.ring_band(im, low - 0.004, r + 0.0030, r * oval + 0.0030, 0.0080, fitting)
    socket_low = top - spec["socket"]
    room = socket_low - high - 0.02
    if tier >= 1 and spec["family"] != "flail" and room > 0.09:
        # Langets: a strip down each face under the head, riveted.
        im = P.piece("langets")
        span = min(0.17 if spec.get("two") or spec["family"] == "spear" else 0.105, room - 0.02)
        wide = min(0.0068, r * 0.5)
        for face in (-1, 1):
            y = face * (r * oval + 0.0008)
            if tier >= 2:
                F.plate_xz(im, [(-wide, 0.012), (-wide, -span + 0.034), (wide, -span + 0.034), (wide, 0.012)], 0.0030, 0.0010, fitting,
                           at=(0.0, socket_low), y=y)
                F.plate_xz(im, K.rounded([(x, -z) for x, z in F.lily(0.040)], 0.0010, steps=2), 0.0030, 0.0010, fitting,
                           at=(0.0, socket_low - span + 0.040), y=y)
            else:
                outline = [(-wide, 0.012), (-wide, -span + 0.012), (0.0, -span), (wide, -span + 0.012), (wide, 0.012)]
                F.plate_xz(im, outline, 0.0030, 0.0010, fitting, at=(0.0, socket_low), y=y)
            for i in range(2 if span < 0.12 else 3):
                K.bead(im, (0.0, face * (r * oval + 0.0026), socket_low - 0.014 - (span - 0.055) * i / 2), 0.0026, fitting, seg=8)
    if tier >= 3:
        # Rings along the shaft.
        im = P.piece("rings")
        zone_low, zone_high = high + 0.03, socket_low - (0.20 if spec.get("two") or spec["family"] == "spear" else 0.13)
        count = 3 if zone_high - zone_low > 0.30 else 2 if zone_high - zone_low > 0.10 else 1 if zone_high - zone_low > 0.02 else 0
        for i in range(count):
            z = zone_low + (zone_high - zone_low) * (i + 0.5) / count
            F.ring_band(im, z, r + 0.0026, r * oval + 0.0026, 0.0062, trim)
        if butt < low - 0.12:
            F.ring_band(im, (butt + low) / 2, r + 0.0026, r * oval + 0.0026, 0.0062, trim)
    if tier >= 4:
        im = P.piece("stones")
        for z in (high + 0.004, low - 0.004):
            K.face_gems(im, 0.0, z, r * oval + 0.0040, 0.0052, P.m("gem"), facets=6)


def butt_cap(P, kind, spec):
    """pommel on a hafted weapon: a sleeve over the haft's butt and a wheel, as the swords' pommel."""
    tier, r = P.tier, spec["r"]
    k = 1.12 if spec.get("two") else 0.84 if spec.get("small") or spec["family"] == "flail" else 0.94
    metal, trim = P.m("metal"), P.m("trim")
    fitting = metal if tier < 2 else trim
    im = P.piece("sleeve", 40.0)
    oval = 1.0 if spec["family"] == "spear" else 0.92
    F.rod(im, [(0.034, r + 0.0022), (0.030, r + 0.0036), (0.004, r + 0.0036), (-0.002, r + 0.0018)], fitting, seg=24, oval=oval)
    radius = (0.0240, 0.0250, 0.0262, 0.0262, 0.0280)[tier] * k
    thick = (0.020 if tier < 2 else 0.021) * (0.55 + 0.45 * k)
    pz = -radius + 0.003
    im = P.piece("wheel")
    if tier == 0:
        F.wheel(im, pz, radius, thick, metal)
    elif tier == 1:
        F.wheel(im, pz, radius, thick, metal, rim=(metal, 0.0060 * k), boss=(P.m("metal.edge"), 0.0080 * k, 0.0034 * k))
    else:
        F.wheel(im, pz, radius, thick, metal, rim=(trim, 0.0072 * k))
        K.face_gems(P.piece("wheel-stone"), 0.0, pz, thick / 2, (0.0112 if tier < 4 else 0.0126) * k, P.m("gem"))
    if tier >= 3:
        beads = P.piece("wheel-beads")
        for i in range(12):
            angle = 2 * math.pi * (i + 0.5) / 12
            K.bead(beads, ((radius + 0.0020 * k) * math.cos(angle), 0.0, pz + (radius + 0.0020 * k) * math.sin(angle)), 0.0037 * k, trim,
                   seg=10)
    K.lathe(im, [(0.0, 0.0), (0.0050 * k, 0.0), (0.0058 * k, -0.004 * k), (0.0040 * k, -0.0085 * k), (0.0, -0.0095 * k)], seg=14,
            mat=fitting, axis_matrix=MOVE(0, 0, pz - radius + (0.001 if tier < 3 else -0.0035 * k)))


# ------------------------------------------------------------------------------------------------ axe heads

def _sampled(anchors, k):
    pts = K.curve_points([(x * k, z * k) for x, z in anchors], 80)

    def at(u):
        f = min(max(u, 0.0), 1.0) * (len(pts) - 1)
        i = min(int(f), len(pts) - 2)
        a, b = pts[i], pts[i + 1]
        return (a[0] + (b[0] - a[0]) * (f - i), a[1] + (b[1] - a[1]) * (f - i))
    return at


def axe_head(P, kind, spec):
    """axe-head: a broad bearded blade on an eye. A line follows its edge and bands close the eye; a gilded lily on the
    cheek and a stone on the eye; a crown about the eye's top; the table's ring about the lily."""
    tier, k, r, eye_len = P.tier, spec["head"], spec["r"], spec["socket"]
    body, edge, trim = P.m("body"), P.m("edge"), P.m("trim")
    fitting = edge if tier < 2 else trim
    rx, ry = r + 0.0078, r * 0.92 + 0.0066
    F.rod(P.piece("eye", 40.0), [(-eye_len, rx * 0.93), (-eye_len + 0.006, rx), (0.004, rx), (0.009, rx * 0.93), (0.013, rx * 0.74), (0.0155, rx * 0.45)], body,
          seg=28, oval=ry / rx)
    lower = _sampled([(0.010, -0.079), (0.045, -0.073), (0.076, -0.083), (0.108, -0.111), (0.143, -0.158)], k)
    upper = _sampled([(0.010, -0.009), (0.050, -0.002), (0.086, 0.016), (0.121, 0.045), (0.151, 0.077)], k)
    thick = Curve1([(0.0, 0.0210 * k), (0.30, 0.0115 * k), (1.0, 0.0072 * k)])
    blade = P.piece("blade", 30.0)
    point, half = F.axe_blade(blade, lower, upper, 0.026 * k, thick, (body, edge))
    # The poll: a flat block, from uncommon a back spike.
    poll = P.piece("poll")
    if tier == 0:
        outline = [(-rx + 0.004, -0.070 * k), (-rx - 0.016 * k, -0.062 * k), (-rx - 0.016 * k, -0.026 * k), (-rx + 0.004, -0.018 * k)]
        K.slab(poll, K.rounded(outline, 0.002), 0.024 * k, 0.004, mat=body)
    else:
        outline = [(-rx + 0.004, -0.076 * k), (-rx - 0.020 * k, -0.062 * k), (-rx - 0.072 * k, -0.044 * k), (-rx - 0.020 * k, -0.026 * k),
                   (-rx + 0.004, -0.012 * k)]
        K.slab(poll, outline, 0.018 * k, 0.0055 * k, mat=body, side=edge)
    if tier >= 1:
        bands = P.piece("bands")
        F.ring_band(bands, -eye_len + 0.009, rx + 0.0006, ry + 0.0006, 0.0085, fitting)
        F.ring_band(bands, -0.003, rx + 0.0006, ry + 0.0006, 0.0085, fitting)
        # A line following the edge.
        line = P.piece("line")
        mat = P.m("inlay") if tier >= 2 else P.m("deep")
        for face in (-1, 1):
            pts = []
            for i in range(41):
                v = 0.075 + 0.85 * i / 40
                x, z = point(0.72, v)
                pts.append((x, face * (half(0.72, v) + 0.0003), z))
            F.strip_on(line, pts, 0.0022 * k, 0.0012, mat)
    if tier >= 2:
        cx, cz = 0.094 * k, -0.036 * k
        t = half(0.60, 0.5)
        badge = P.piece("lily")
        for face in (-1, 1):
            F.plate_xz(badge, F.lily_full(0.066 * k), 0.0036, 0.0010, trim, at=(cx, cz - 0.004 * k),
                       y=face * (t + 0.0012))
        K.face_gems(P.piece("stone"), 0.0, -eye_len * 0.52, ry + 0.0006, 0.0098 * (0.6 + 0.4 * k), P.m("gem"))
    if tier >= 3:
        crown = P.piece("crown")
        F.crown_ring(crown, ry + 0.0040, 0.006, 0.007, 0.030 * k, 8, 0.0030, trim, flare=0.006, rx=(rx + 0.0040) / (ry + 0.0040))
        F.spike(crown, (0.0, 0.0, 0.010), (0, 0, 1), 0.0085, 0.062 * k, trim, seg=12)
        K.bead(crown, (0.0, 0.0, 0.010 + 0.064 * k), 0.0048, trim)
    if tier >= 4:
        cx, cz = 0.094 * k, -0.036 * k
        t = half(0.60, 0.5)
        ring = table_ring(0.0375 * k, 0.0500 * k, t + 0.0034, trim, P.m("gem"), 0.0040 * (0.5 + 0.5 * k), seg=64)
        P.piece("ring").merge(ring, MOVE(cx, 0, cz) @ ROT("X", 90))


# ------------------------------------------------------------------------------------------------ blunt heads

def blunt_head(P, kind, spec):
    """blunt-head: the mace's flanged head, the greathammer's block, the greatclub's studded knob, the flail's spiked
    ball on its chain."""
    {"mace": _mace, "hammer": _hammer, "knob": _knob, "flail": _flail}[spec["family"]](P, spec)


def _collar(P, spec, low, high, extra=0.0065):
    """The sleeve a head grips the haft with, from `low` to `high` (z from the haft's top)."""
    r = spec["r"]
    F.rod(P.piece("collar", 40.0), [(low, r + extra * 0.55), (low + 0.005, r + extra), (high, r + extra)], P.m("body"), seg=28)


import os
MACE_TURN = 22.5


def _mace(P, spec):
    tier, r = P.tier, spec["r"]
    body, edge, trim = P.m("body"), P.m("edge"), P.m("trim")
    fitting = edge if tier < 2 else trim
    core = P.piece("core", 40.0)
    K.lathe(core, [(r + 0.0035, -0.050), (r + 0.0065, -0.045), (r + 0.0065, -0.030), (0.0190, -0.022), (0.0190, -0.010)], seg=28, mat=body)
    # One solid head of eight broad ribs, heaviest above its middle: a star in section, each rib ground to an edge.
    ribs = [(-0.024, 0.0215, 0.0200), (-0.014, 0.0340, 0.0255), (0.004, 0.0480, 0.0320), (0.030, 0.0600, 0.0375),
            (0.058, 0.0680, 0.0400), (0.072, 0.0690, 0.0400), (0.086, 0.0620, 0.0372), (0.100, 0.0480, 0.0305),
            (0.112, 0.0330, 0.0232), (0.120, 0.0210, 0.0170)]

    def star(z0, z1, out):
        """A band lying on the ribs between two heights."""
        def at(z):
            for (za, ra, ia), (zb, rb, ib) in zip(ribs, ribs[1:]):
                if z <= zb:
                    t = (z - za) / (zb - za)
                    return ra + (rb - ra) * t, ia + (ib - ia) * t
            return ribs[-1][1], ribs[-1][2]
        steps = [z0 + (z1 - z0) * i / 4 for i in range(5)]
        swell = [0.45, 0.9, 1.0, 0.9, 0.45]
        return [(z, at(z)[0] + out * k, at(z)[1] + out * k) for z, k in zip(steps, swell)]
    turn = math.radians(MACE_TURN)
    F.ribbed(P.piece("flanges", 24.0), ribs, 8, 0.0024, body, edge, turn=turn)
    top = P.piece("top")
    if tier == 0:
        K.lathe(top, [(0.0170, 0.120), (0.0180, 0.126), (0.0120, 0.134), (0.0, 0.137)], seg=20, mat=body)
    else:
        K.lathe(top, [(0.0185, 0.119), (0.0205, 0.125), (0.0150, 0.132)], seg=20, mat=fitting)
        F.spike(top, (0, 0, 0.130), (0, 0, 1), 0.0125, 0.034, fitting if tier >= 2 else body, seg=8)
    if tier >= 1:
        bands = P.piece("bands")
        F.ring_band(bands, -0.0375, r + 0.0070, r + 0.0070, 0.0090, fitting)
        F.ring_band(bands, -0.025, 0.0205, 0.0205, 0.0055, fitting)
    if tier >= 2:
        K.face_gems(P.piece("stone"), 0.0, -0.0375, r + 0.0082, 0.0062, P.m("gem"), facets=6)
        F.ribbed(P.piece("girdle", 24.0), star(0.058, 0.072, 0.0026), 8, 0.0030, trim, trim, turn=turn)
    if tier >= 3:
        crown = P.piece("crown")
        F.crown_ring(crown, r + 0.0105, -0.046, 0.008, 0.030, 8, 0.0030, trim, flare=0.010)
        F.ribbed(P.piece("girdle2", 24.0), star(0.094, 0.102, 0.0022), 8, 0.0028, trim, trim, turn=turn)
    if tier >= 4:
        ring = table_ring(0.0600, 0.0730, 0.0055, trim, P.m("gem"), 0.0042, rim=True, seg=72)
        P.piece("ring").merge(ring, MOVE(0, 0, 0.0890))


def _hammer(P, spec):
    tier, r = P.tier, spec["r"]
    body, edge, trim = P.m("body"), P.m("edge"), P.m("trim")
    band = body if tier == 0 else edge if tier == 1 else trim
    cz, hy, hz, long = -0.064, 0.0500, 0.0620, 0.136
    block = P.piece("block", 35.0)
    stations = [(-long, hy * 0.86, hz * 0.88, cz), (-long + 0.010, hy, hz, cz), (-long + 0.042, hy, hz, cz),
                (-long + 0.046, hy * 0.86, hz * 0.87, cz), (-0.028, hy * 0.82, hz * 0.84, cz), (0.028, hy * 0.82, hz * 0.84, cz),
                (long - 0.046, hy * 0.86, hz * 0.87, cz), (long - 0.042, hy, hz, cz), (long - 0.010, hy, hz, cz),
                (long, hy * 0.86, hz * 0.88, cz)]
    mats = [body, band, body, body, body, body, body, band, body]
    F.block_x(block, stations, body, mats=mats, corner=0.010)
    # The haft's seat: a boss on the block's faces where the haft passes, and a collar under it.
    _collar(P, spec, -0.168, cz - hz * 0.84 + 0.004, extra=0.0075)
    top = P.piece("top")
    K.lathe(top, [(r + 0.0085, cz + hz * 0.84 - 0.004), (r + 0.0085, 0.004), (r + 0.0040, 0.012), (0.0, 0.014)], seg=4,
            mat=body if tier < 2 else trim, axis_matrix=ROT("Z", 45))
    if tier >= 1:
        bands = P.piece("bands")
        F.ring_band(bands, -0.160, r + 0.0080, r + 0.0080, 0.0090, band)
    if tier >= 2:
        badge = P.piece("lily")
        for face in (-1, 1):
            F.plate_xz(badge, F.lily_full(0.074), 0.0040, 0.0011, trim, at=(0.0, cz - 0.006),
                       y=face * (hy * 0.82 + 0.0012))
        stones = P.piece("stones")
        for sign in (-1, 1):
            K.gem(stones, (sign * (long - 0.0005), 0.0, cz), 0.0200, facets=8, mat=P.m("gem"), axis_matrix=ROT("Y", 90 * sign), back=False,
                  height=0.42)
            K.torus(stones, 0.0222, 0.0034, trim, seg=32, around=8, matrix=MOVE(sign * (long + 0.0004), 0, cz) @ ROT("Y", 90))
    if tier >= 3:
        crown = P.piece("crown")
        F.crown_ring(crown, r + 0.0125, 0.002, 0.006, 0.030, 8, 0.0030, trim, flare=0.008)
        F.ball(crown, (0, 0, 0.022), 0.0075, trim, seg=12, rows=8)
        for sx in (-1, 1):
            for sy in (-1, 1):
                for sz in (-1, 1):
                    K.bead(crown, (sx * (long - 0.026), sy * (hy - 0.006), cz + sz * (hz - 0.007)), 0.0058, trim, seg=10)
    if tier >= 4:
        ring = table_ring(0.0420, 0.0540, 0.0036, trim, P.m("gem"), 0.0040, seg=64)
        im = P.piece("ring")
        for face in (-1, 1):
            im.merge(ring, MOVE(0, face * (hy * 0.82 + 0.0020), cz) @ ROT("X", 90))


def _knob(P, spec):
    tier, r = P.tier, spec["r"]
    body, edge, trim = P.m("body"), P.m("edge"), P.m("trim")
    fitting = edge if tier < 2 else trim
    # An eight-sided club head widening to its top, a flat face to the front, four rows of pointed studs on every face.
    turn = ROT("Z", 22.5)
    flat = math.cos(math.pi / 8)                      # a face's middle lies this share of the corner's radius out
    sides = [(0.0340, 0.000), (0.0440, 0.085), (0.0540, 0.190), (0.0570, 0.236)]

    def radius_at(z):
        for (r0, z0), (r1, z1) in zip(sides, sides[1:]):
            if z <= z1:
                return r0 + (r1 - r0) * (z - z0) / (z1 - z0), (r1 - r0) / (z1 - z0)
        return sides[-1][0], 0.0
    head = P.piece("head", 20.0)
    K.lathe(head, [(r + 0.0040, -0.045), (r + 0.0075, -0.040), (r + 0.0075, -0.014)], seg=28, mat=body)
    K.lathe(head, [(r + 0.0060, -0.016), (0.0290, -0.010)] + sides + [(0.0520, 0.247), (0.0300, 0.253), (0.0, 0.255)], seg=8, mat=body,
            axis_matrix=turn)
    studs = P.piece("studs", 35.0)
    point = body if tier == 0 else fitting
    for row, z in enumerate((0.040, 0.092, 0.146, 0.200)):
        radius, slope = radius_at(z)
        size = 0.0085 + 0.0012 * row
        for i in range(8):
            a = math.radians(45.0 * i)
            n = Vector((math.cos(a), math.sin(a), -slope * flat))
            F.stud(studs, Vector((radius * flat * math.cos(a), radius * flat * math.sin(a), z)), n, (0, 0, 1), size, size * 1.9, point)
    if tier < 2:
        F.stud(studs, (0, 0, 0.253), (0, 0, 1), (1, 0, 0), 0.0150, 0.0260, point)

    bands = P.piece("bands", 20.0) if tier >= 1 else None

    def band(z, tall, out=0.0032):
        radius, _ = radius_at(z)
        K.lathe(bands, [(radius - 0.002, z - tall / 2), (radius + out * 0.7, z - tall / 2), (radius + out, z),
                                         (radius + out * 0.7, z + tall / 2), (radius - 0.002, z + tall / 2)], seg=8, mat=fitting,
                axis_matrix=turn)
    if tier >= 1:
        F.ring_band(bands, -0.034, r + 0.0080, r + 0.0080, 0.0090, fitting)
        band(0.008, 0.012)
        band(0.228, 0.012)
    if tier >= 2:
        top = P.piece("stone")
        K.lathe(top, [(0.0330, 0.250), (0.0300, 0.262), (0.0220, 0.265)], seg=8, mat=trim, axis_matrix=turn)
        K.gem(top, (0.0, 0.0, 0.263), 0.0220, facets=8, mat=P.m("gem"), back=False, height=0.5, turn=math.pi / 8)
    if tier >= 3:
        crown = P.piece("crown")
        F.crown_ring(crown, r + 0.0125, -0.018, 0.008, 0.034, 8, 0.0030, trim, flare=0.014)
    if tier >= 4:
        ring = table_ring(0.0740, 0.0880, 0.0060, trim, P.m("gem"), 0.0050, rim=True, seg=72)
        P.piece("ring").merge(ring, MOVE(0, 0, 0.172))


FLAIL_PATH = [(0.000, 0.016), (0.022, 0.040), (0.050, 0.030), (0.064, 0.004), (0.068, -0.026), (0.070, -0.052)]   # (x, z)


def _flail(P, spec):
    tier, r = P.tier, spec["r"]
    body, edge, trim, steel = P.m("body"), P.m("edge"), P.m("trim"), P.m("steel")
    fitting = edge if tier < 2 else trim
    # The cap on the haft's top with its staple; the chain is plain iron whatever the ball is made of.
    cap = P.piece("cap", 40.0)
    F.rod(cap, [(-0.035, r + 0.0030), (-0.031, r + 0.0055), (0.002, r + 0.0055), (0.010, r + 0.0030), (0.013, r * 0.4)],
          steel if tier < 2 else trim, seg=24)
    chain = P.piece("chain", 40.0)
    F.link(chain, (0.0, 0.0, 0.018), 0.026, 0.020, 0.0030, steel, matrix=ROT("Z", 90))
    pts = K.curve_points(FLAIL_PATH, 40)
    for i in range(4):
        x, z = pts[round(4 + 31 * (i + 0.5) / 4)]
        ahead, behind = pts[min(round(4 + 31 * (i + 0.5) / 4) + 2, 39)], pts[max(round(4 + 31 * (i + 0.5) / 4) - 2, 0)]
        lean = math.degrees(math.atan2(ahead[0] - behind[0], ahead[1] - behind[1]))
        F.link(chain, (x, 0.0, z), 0.030, 0.019, 0.0030, steel, matrix=ROT("Y", lean) @ ROT("Z", 0 if i % 2 else 90))
    bx, bz, radius = FLAIL_PATH[-1][0] + 0.004, FLAIL_PATH[-1][1] - 0.058, 0.050
    ball = P.piece("ball", 40.0)
    F.ball(ball, (bx, 0.0, bz), radius, body, seg=28, rows=14)
    F.link(chain, (bx - 0.002, 0.0, bz + radius + 0.006), 0.024, 0.018, 0.0030, steel)
    spikes = P.piece("spikes", 35.0)
    dirs = [(1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, -1)]
    dirs += [(sx, sy, sz) for sx in (-1, 1) for sy in (-1, 1) for sz in (-1, 1)]
    for d in dirs:
        n = Vector(d).normalized()
        F.spike(spikes, Vector((bx, 0.0, bz)) + n * (radius - 0.004), n, 0.0135, 0.036, body if tier < 2 else trim, seg=8)
    if tier >= 1:
        bands = P.piece("bands")
        F.ring_band(bands, -0.024, r + 0.0060, r + 0.0060, 0.0070, fitting)
    if tier >= 2:
        K.face_gems(P.piece("stone"), bx, bz + 0.004, radius * 0.985, 0.0125, P.m("gem"))
    if tier >= 3:
        crown = P.piece("crown")
        F.crown_ring(crown, r + 0.0090, -0.030, 0.006, 0.026, 8, 0.0028, trim, flare=0.010)
    if tier >= 4:
        ring = table_ring(radius + 0.0030, radius + 0.0150, 0.0054, trim, P.m("gem"), 0.0042, rim=True, seg=64)
        P.piece("ring").merge(ring, MOVE(bx, 0, bz) @ ROT("X", 62) @ ROT("Y", 18))


# ------------------------------------------------------------------------------------------------ spearheads

def spearhead(P, kind, spec):
    """spearhead: a leaf with a midrib on a socket; the lance's is longer and wears a collar. Bands and a rib; gilded
    lily wings and a stone; a crown about the socket; the table's ring about the leaf's root."""
    tier, r, socket = P.tier, spec["r"], spec["socket"]
    lance = spec.get("lance")
    body, edge, trim = P.m("body"), P.m("edge"), P.m("trim")
    fitting = edge if tier < 2 else trim
    length = 0.42 if lance else 0.33
    wide = Curve1([(0.0, 0.0100), (0.08, 0.0210), (0.26, 0.0330), (0.50, 0.0270), (0.80, 0.0140), (1.0, 0.0004)]) if lance else \
        Curve1([(0.0, 0.0105), (0.09, 0.0260), (0.28, 0.0400), (0.50, 0.0335), (0.80, 0.0170), (1.0, 0.0004)])
    rib = body if tier == 0 else edge if tier == 1 else P.m("inlay")
    F.leaf(P.piece("leaf", 14.0), length, lambda s: (-wide(s), wide(s)), (0.0170, 0.0080), (body, edge, rib), rib=0.0042, point=0.16,
           bevel=0.30, root=-0.004, dense=((0.0, 0.30),))
    sock = P.piece("socket", 40.0)
    K.lathe(sock, [(r + 0.0030, -socket), (r + 0.0052, -socket + 0.005), (r + 0.0046, -socket * 0.45), (0.0125, -0.012), (0.0105, 0.016),
                   (0.0, 0.020)], seg=24, mat=body)
    if lance:
        # The collar: a bell flaring toward the hand.
        bell = P.piece("collar", 40.0)
        z0 = -socket + 0.012
        K.lathe(bell, [(r + 0.0050, z0), (0.0300, z0 - 0.040), (0.0560, z0 - 0.092), (0.0700, z0 - 0.126), (0.0715, z0 - 0.132),
                       (0.0680, z0 - 0.135), (0.0540, z0 - 0.100), (r + 0.0020, z0 - 0.070)], seg=40,
                mats=[body] * 3 + [fitting if tier >= 1 else body] * 2 + [body] * 2)
    if tier >= 1:
        bands = P.piece("bands")
        F.ring_band(bands, -socket + 0.010, r + 0.0056, r + 0.0056, 0.0085, fitting)
        F.ring_band(bands, -0.014, 0.0130, 0.0130, 0.0070, fitting)
    if tier >= 2:
        wings = P.piece("lily")
        for sign in (-1, 1):
            K.slab(wings, K.rounded([(sign * (0.008 + z), -0.016 + x * sign) for x, z in F.lily(0.040)], 0.0011, steps=2), 0.0130, 0.0013,
                   mat=trim)
        K.face_gems(P.piece("stone"), 0.0, -socket * 0.52, r + 0.0046, 0.0062, P.m("gem"), facets=6)
    if tier >= 3:
        crown = P.piece("crown")
        F.crown_ring(crown, r + 0.0095, -socket + 0.016, 0.007, 0.030, 8, 0.0028, trim, flare=0.010)
    if tier >= 4:
        ring = table_ring(0.0520, 0.0660, 0.0080, trim, P.m("gem"), 0.0046, seg=72)
        P.piece("ring").merge(ring, MOVE(0, 0, -0.020 + 0.0660) @ ROT("X", 90))


# ------------------------------------------------------------------------------------------------ the quarterstaff

def staff_shaft(P, kind, spec):
    """staff-shaft as a quarterstaff's main part: a plain straight shaft; bands in thirds; gilded lily strips by the
    caps; more rings; stones."""
    tier, r, top, butt, cap = P.tier, spec["r"], spec["top"], spec["butt"], spec["cap"]
    metal, trim = P.m("metal"), P.m("trim")
    fitting = metal if tier < 2 else trim
    F.rod(P.piece("shaft", 40.0), [(butt, r), (top, r)], P.m("body"), seg=24)
    high, low = 0.066 + 0.02, spec["hand2"] - 0.066 - 0.02
    upper, lower = (top - cap + high) / 2, (butt + cap + low) / 2
    if tier >= 1:
        im = P.piece("bands")
        for z in (upper, lower):
            F.ring_band(im, z, r + 0.0026, r + 0.0026, 0.0100, fitting)
    if tier >= 2:
        im = P.piece("lilies")
        for z, way in ((top - cap - 0.004, -1), (butt + cap + 0.004, 1)):
            for face in (-1, 1):
                head = [(x, way * zz) for x, zz in F.lily(0.036)]
                F.plate_xz(im, K.rounded(head, 0.0009, steps=2), 0.0030, 0.0010, trim, at=(0.0, z + way * 0.030), y=face * (r + 0.0008))
                F.plate_xz(im, [(-0.0046, 0.0), (0.0046, 0.0), (0.0046, way * 0.034), (-0.0046, way * 0.034)], 0.0030, 0.0010, trim,
                           at=(0.0, z), y=face * (r + 0.0008))
    if tier >= 3:
        im = P.piece("rings")
        for z in (upper + 0.10, upper - 0.10, lower + 0.07, lower - 0.07):
            F.ring_band(im, z, r + 0.0022, r + 0.0022, 0.0056, trim)
    if tier >= 4:
        im = P.piece("stones")
        for z in (upper, lower):
            K.face_gems(im, 0.0, z, r + 0.0036, 0.0058, P.m("gem"), facets=6)


def staff_caps(P, kind, spec):
    """reinforcement on a quarterstaff: a cap on each end and the strap under the hands. Rims; gilded rims and a stone
    in each cap; crowns; the table's ring about each cap."""
    tier, r, top, butt, cap = P.tier, spec["r"], spec["top"], spec["butt"], spec["cap"]
    metal, edge, trim = P.m("metal"), P.m("metal.edge"), P.m("trim")
    fitting = edge if tier < 2 else trim
    high, low = 0.066, spec["hand2"] - 0.066
    F.grip(P.piece("wrap", 22.0), high - low, r + 0.0017, r + 0.0017, P.m("wrap"), top=high, turns=round((high - low) / 0.0165),
           barrel=0.03)
    for name, end, way in (("top", top, 1), ("foot", butt, -1)):
        im = P.piece(f"cap-{name}", 40.0)
        F.rod(im, [(end - way * cap, r + 0.0024), (end - way * (cap - 0.005), r + 0.0042), (end - way * 0.004, r + 0.0042),
                   (end + way * 0.006, r + 0.0030), (end + way * 0.011, r * 0.55)], metal, seg=24)
        if tier >= 1:
            bands = P.piece(f"bands-{name}")
            F.ring_band(bands, end - way * (cap - 0.010), r + 0.0046, r + 0.0046, 0.0085, fitting)
            F.ring_band(bands, end - way * 0.010, r + 0.0046, r + 0.0046, 0.0085, fitting)
        if tier >= 2:
            K.face_gems(P.piece(f"stone-{name}"), 0.0, end - way * cap * 0.5, r + 0.0038, 0.0078, P.m("gem"))
        if tier >= 3:
            crown = IM("crown")
            F.crown_ring(crown, r + 0.0075, 0.0, 0.006, 0.030, 8, 0.0028, trim, flare=0.010)
            P.piece(f"crown-{name}").merge(crown, MOVE(0, 0, end - way * (cap - 0.004)) @ ROT("X", 0 if way < 0 else 180))
        if tier >= 4:
            ring = table_ring(r + 0.0120, r + 0.0250, 0.0056, trim, P.m("gem"), 0.0040, rim=True, seg=56)
            P.piece(f"ring-{name}").merge(ring, MOVE(0, 0, end - way * cap * 0.5))
    if tier >= 1:
        im = P.piece("ferrules")
        F.ring_band(im, high + 0.004, r + 0.0030, r + 0.0030, 0.0080, P.m("metal") if tier < 2 else trim)
        F.ring_band(im, low - 0.004, r + 0.0030, r + 0.0030, 0.0080, P.m("metal") if tier < 2 else trim)


# ------------------------------------------------------------------------------------------------ bows

def bow_path(spec, count=61):
    """The upper limb's middle line from the hand to the tip: [(x, z)] and each point's share. A clean knightly curve:
    the grip set back a little behind the limbs' swell."""
    half, gx, sx = spec["half"], spec["grip_x"], spec["string_x"]
    pts = []
    for i in range(count):
        s = i / (count - 1)
        x = sx + (gx - sx) * (1 - s * s) ** 0.9 + 0.036 * math.sin(math.pi * s ** 0.85) ** 1.3 * (1 - 0.35 * s)
        pts.append((x, half * s))
    return pts


def compound_wheel(spec, radius=0.034):
    """Where a compound bow's wheels turn: (x, the upper one's z, radius, the path's index there). The string leaves the
    wheel's rim on the string's line."""
    path = bow_path(spec)
    for i in range(len(path) - 1, 0, -1):
        if path[i][0] - spec["string_x"] >= radius:
            return path[i][0], path[i][1], radius, i
    raise ValueError("no place for the wheel")


def bow_limbs(P, kind, spec):
    """small-limb, short-limb and long-limb: two limbs of one stave. Tips capped and the limbs bound; gilded lily tips
    and a line down each limb; crowns where the limbs leave the grip; the twelve seats, six stones down each limb."""
    tier, half = P.tier, spec["half"]
    body, metal, trim = P.m("body"), P.m("metal"), P.m("trim")
    fitting = metal if tier < 2 else trim
    path = bow_path(spec)
    n = len(path)
    wide = Curve1([(0.0, spec["wide"][0]), (0.55, spec["wide"][0] * 0.86), (1.0, spec["wide"][1])])
    deep = Curve1([(0.0, spec["deep"][0]), (0.55, spec["deep"][0] * 0.84), (1.0, spec["deep"][1])])
    stave = P.piece("stave", 40.0)
    compound = bool(spec.get("compound"))
    cut = compound_wheel(spec)[3] + 1 if compound else n      # a compound bow's limbs end at their wheels
    whole = [(x, 0.0, -z) for x, z in reversed(path[1:cut])] + [(x, 0.0, z) for x, z in path[:cut]]
    shares = [i / (n - 1) for i in range(cut - 1, 0, -1)] + [i / (n - 1) for i in range(cut)]
    for points, part in ((whole, shares),):
        rings = []
        for i, p in enumerate(points):
            a, b = Vector(points[max(i - 1, 0)]), Vector(points[min(i + 1, len(points) - 1)])
            t = (b - a).normalized()
            across = Vector((0, 1, 0))
            out = across.cross(t).normalized()
            w, d = wide(part[i]), deep(part[i])
            ring = []
            for k in range(16):
                angle = 2 * math.pi * k / 16
                c, s_ = math.cos(angle), math.sin(angle)
                # a flattened oval, a little fuller on the belly
                ring.append(Vector(p) + out * (d * c * (1.0 if c > 0 else 0.86)) + across * (w * s_ * (abs(s_) ** -0.25 if s_ else 1.0) * 0.86))
            rings.append(stave.add(ring))
        for r0, r1 in zip(rings, rings[1:]):
            stave.bridge(r0, r1, body)
        stave.fan(rings[0], Vector(points[0]), body, flip=True)
        stave.fan(rings[-1], Vector(points[-1]), body)

    def at(share, sign):
        f = share * (n - 1)
        i = min(int(f), n - 2)
        a, b = Vector((path[i][0], 0, path[i][1] * sign)), Vector((path[i + 1][0], 0, path[i + 1][1] * sign))
        p = a + (b - a) * (f - i)
        return p, (b - a).normalized()
    if tier >= 1:
        tips = P.piece("tips", 40.0)
        binds = P.piece("bindings")
        for sign in (-1, 1):
            if tier < 2 and not compound:
                p0, t = at(0.955, sign)
                p1, _ = at(1.0, sign)
                K.tube(tips, [p0, p0 + (p1 - p0) * 0.5, p1, p1 + t * 0.010], [wide(0.96) * 1.02, wide(0.98) * 1.02, wide(1.0) * 1.05,
                                                                              wide(1.0) * 0.6], seg=12, mat=fitting,
                       reference=(1, 0, 0), flat=deep(1.0) / wide(1.0) * 1.25)
            for share in (0.30, 0.66):
                p, t = at(share, sign)
                turn = Vector((0, 0, 1)).rotation_difference(t).to_matrix().to_4x4()
                one = IM("bind")
                F.ring_band(one, 0.0, deep(share) + 0.0008, wide(share) * 0.9 + 0.0008, 0.0150 if tier < 2 else 0.0090,
                            P.m("wrap") if tier < 2 else trim, seg=20, bulge=0.0012)
                binds.merge(one, MOVE(*p) @ turn)
    if tier >= 2:
        lilies = P.piece("lily", 30.0)
        line = P.piece("line")
        for sign in (-1, 1):
            p, t = at(0.985, sign)
            lean = math.degrees(math.atan2(t.x, t.z))
            head = IM("head")
            F.plate_xz(head, F.lily_full(0.040), 0.0052, 0.0012, trim, at=(0.0, 0.002))      # the heraldic lily, as on the stock
            F.ring_band(head, 0.004, wide(1.0) * 1.15, wide(1.0) * 1.15, 0.010, trim, seg=16)
            if not compound:
                lilies.merge(head, MOVE(*p) @ ROT("Y", lean))
            for face in (-1, 1):
                pts = []
                for i in range(31):
                    share = 0.34 + 0.28 * i / 30
                    q, _ = at(share, sign)
                    pts.append((q.x, face * (wide(share) * 0.86 + 0.0003), q.z))
                F.strip_on(line, pts, 0.0019, 0.0011, P.m("inlay"))
    if tier >= 3:
        crowns = P.piece("crown")
        for sign in (-1, 1):
            p, t = at(spec["grip"] / half + 0.012, sign)
            turn = Vector((0, 0, 1)).rotation_difference(t).to_matrix().to_4x4()
            one = IM("crown")
            F.crown_ring(one, wide(0.1) + 0.0030, 0.0, 0.006, 0.026, 8, 0.0026, trim, flare=0.008, rx=(deep(0.1) + 0.0030) / (wide(0.1) + 0.0030))
            crowns.merge(one, MOVE(*p) @ turn)
    if tier >= 4:
        stones = P.piece("stones")
        for sign in (-1, 1):
            for i in range(6):
                share = 0.36 + 0.24 * i / 5 if False else 0.20 + 0.66 * (i + 0.5) / 6
                if 0.32 < share < 0.64:
                    continue
            for share in ((0.14, 0.22, 0.70, 0.76, 0.82, 0.88) if compound else (0.14, 0.22, 0.70, 0.78, 0.86, 0.93)):
                q, _ = at(share, sign)
                for face in (-1, 1):
                    K.gem(stones, (q.x, face * (wide(share) * 0.86 - 0.0004), q.z), 0.0046, facets=6, mat=P.m("gem"),
                          axis_matrix=ROT("X", -90 * face), back=False, height=0.5)
    if spec.get("heavy"):
        # A heavy bow's limbs are plated where they bend most.
        plates = P.piece("plates")
        for sign in (-1, 1):
            p, t = at(0.47, sign)
            turn = Vector((0, 0, 1)).rotation_difference(t).to_matrix().to_4x4()
            one = IM("plate")
            F.ring_band(one, 0.0, deep(0.47) + 0.0012, wide(0.47) * 0.9 + 0.0012, 0.060, P.m("steel") if tier < 2 else trim, seg=20,
                        bulge=0.0010)
            plates.merge(one, MOVE(*p) @ turn)
    if compound:
        # A wheel in each limb's forked end: a rim on six spokes about a hub, the string round it.
        cx, cz, radius, _ = compound_wheel(spec)
        steel = P.m("steel")
        wheels = P.piece("wheels", 35.0)
        hubs = P.piece("hubs", 35.0)
        for sign in (-1, 1):
            one = IM("wheel")
            K.lathe(one, [(radius - 0.0075, -0.0042), (radius - 0.0010, -0.0042), (radius, -0.0030), (radius, 0.0030), (radius - 0.0010, 0.0042),
                          (radius - 0.0075, 0.0042), (radius - 0.0075, -0.0042)], seg=40, mat=steel if tier < 3 else trim)
            for k in range(3):
                bar = IM("spoke")
                F.block_x(bar, [(-radius + 0.006, 0.0030, 0.0026, 0.0), (radius - 0.006, 0.0030, 0.0026, 0.0)], steel, corner=0.0010)
                one.merge(bar, ROT("Z", 60.0 * k + 30.0))
            wheels.merge(one, MOVE(cx, 0, sign * cz) @ ROT("X", 90))
            hub = IM("hub")
            K.lathe(hub, [(0.0, -0.0150), (0.0070, -0.0150), (0.0095, -0.0125), (0.0095, 0.0125), (0.0070, 0.0150), (0.0, 0.0150)], seg=20,
                    mat=fitting)
            hubs.merge(hub, MOVE(cx, 0, sign * cz) @ ROT("X", 90))


def bow_grip(P, kind, spec):
    """reinforcement on a bow: the strap under the hand. Ferrules and rivets; gilded, with a stone; crowns; the table's
    ring to aim through."""
    tier, g = P.tier, spec["grip"]
    metal, trim = P.m("metal"), P.m("trim")
    fitting = metal if tier < 2 else trim
    rx, ry = spec["deep"][0] + 0.0022, spec["wide"][0] * 0.86 + 0.0022
    x0 = spec["grip_x"] + 0.004
    im = IM("wrap")
    F.grip(im, 2 * g, rx, ry, P.m("wrap"), top=g, turns=round(2 * g / 0.0165), barrel=0.05)
    P.piece("wrap", 22.0).merge(im, MOVE(x0, 0, 0))
    if tier >= 1:
        bands = IM("bands")
        for z in (g + 0.004, -g - 0.004):
            F.ring_band(bands, z, rx + 0.0014, ry + 0.0014, 0.0085, fitting)
        for z in (g * 0.45, -g * 0.45):
            for face in (-1, 1):
                K.bead(bands, (0.0, face * (ry + 0.0004), z), 0.0030, fitting, seg=8)
        P.piece("ferrules").merge(bands, MOVE(x0, 0, 0))
    if tier >= 2:
        K.face_gems(P.piece("stone"), x0, 0.0, ry + 0.0006, 0.0085, P.m("gem"))
    if tier >= 3:
        crowns = P.piece("crown")
        for way in (-1, 1):
            one = IM("crown")
            F.crown_ring(one, ry + 0.0034, 0.0, 0.005, 0.022, 8, 0.0026, trim, flare=0.006, rx=(rx + 0.0034) / (ry + 0.0034))
            crowns.merge(one, MOVE(x0, 0, way * (g + 0.008)) @ ROT("X", 0 if way > 0 else 180))
    if tier >= 4:
        # The table as a ring to aim through, standing on the grip's upper end beside the arrow's way.
        ring = table_ring(0.0300, 0.0420, 0.0050, trim, P.m("gem"), 0.0036, seg=56)
        im = P.piece("ring")
        im.merge(ring, MOVE(x0 + 0.004, 0, g + 0.010 + 0.0420) @ ROT("Y", 90))


NOCK = None      # a picture's: the drawing hand's place in the builders' frame; the string then runs through it


def bow_string(P, kind, spec):
    """light-string and strong-string: the string between the tips, served where the arrow sits. On a compound bow it
    runs from wheel to wheel, a cable beside it."""
    half, sx = spec["half"], spec["string_x"]
    strong = spec["string"] == "strong-string"
    radius = 0.0021 if strong else 0.0014
    im = P.piece("string", 40.0)
    reach = half
    if spec.get("compound"):
        cx, cz, wheel, _ = compound_wheel(spec)
        reach, sx = cz, cx - wheel
        K.tube(P.piece("cable", 40.0), [(cx + wheel * 0.42, 0.0030, -cz), (cx + wheel * 0.42, 0.0030, cz)], 0.0013, seg=6, mat=P.m("body"))
    if NOCK is not None:          # drawn: from each tip to the drawing hand (the nock follows it, GM3-P13)
        nock, low, high = Vector(NOCK), Vector((sx, 0, -reach)), Vector((sx, 0, reach))
        K.tube(im, [low, nock], radius, seg=6, mat=P.m("body"))
        K.tube(im, [nock, high], radius, seg=6, mat=P.m("body"))
        serving = P.piece("serving", 40.0)
        K.tube(serving, [nock + (low - nock).normalized() * 0.045, nock], radius + 0.0009, seg=8, mat=P.m("deep"))
        K.tube(serving, [nock, nock + (high - nock).normalized() * 0.045], radius + 0.0009, seg=8, mat=P.m("deep"))
        return
    K.tube(im, [(sx, 0, -reach), (sx, 0, reach)], radius, seg=6, mat=P.m("body"))
    K.tube(P.piece("serving", 40.0), [(sx, 0, -0.045), (sx, 0, 0.045)], radius + 0.0009, seg=8, mat=P.m("deep"))


def arrow(P, length):
    """A plain arrow along +X from its nock at 0: a fixed shape, no maker's (as the crossbow's bolt)."""
    K.tube(P.piece("shaft", 40.0), [(0.0, 0, 0), (0.004, 0, 0), (length - 0.030, 0, 0)], [0.0026, 0.0034, 0.0034], seg=10, mat=P.m("body"))
    K.lathe(P.piece("head", 25.0), [(0.0038, -0.004), (0.0062, 0.004), (0.0, 0.046)], seg=4, mat=P.m("steel"),
            axis_matrix=MOVE(length - 0.034, 0, 0) @ ROT("Y", 90) @ ROT("Z", 45))
    vanes = P.piece("vanes", 30.0)
    for k in range(3):
        F.plate_xz(vanes, [(0.0, 0.0026), (0.016, 0.0125), (0.066, 0.0125), (0.080, 0.0026)], 0.0010, 0.0003, P.m("wrap"), at=(0.016, 0.0),
                   matrix=ROT("X", 90 + 120 * k))


# The crossbow (the heft, the mechanism with its prod, the string): rt_xbow.py.
from rt_xbow import heft, mechanism, crossbow_string  # noqa: E402,F401
