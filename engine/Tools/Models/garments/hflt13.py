# hflt13.py: Hearthforge's light armour (GM3 step 13, the manager's scratch) on light13's frame (Q162-Q167), with
# Hearthforge's ladder as its heavy armour's and weapons' (Q116): common the plain shell; uncommon copper rims, the old
# game's two copper bands across the chest (FA 619) and copper rivet heads; rare Hearthforge's mark on the breast and the
# ember stone in a round copper seat at the belt; epic copper tongues of flame rising from the hem; legendary the
# flames burning and embers glowing over them. The brigandine's cover in its hearth red (Q167; the surcoat's, Q117).
# (GM3 step 18: the manager's step 13 module as approved, its environment switches constants at their own values.)
import math

from mathutils import Matrix, Vector

import fitkit as G
import hf13
import itemkit as K
import light13
from arm13 import P
from fitkit import both
from itemkit import IM, MOVE, ROT

MAKER = "hearthforge"
K.material("hf.cover-edge", "#7d2c1a", "#4a160c", band=0.30)


def materials_hf(m):
    tier = m["tier"]
    part = m["shell_part"]
    m["copper"] = m["trim"]
    m["ember"] = m["gem"]
    m["burn"] = part.m("rune")
    m["soot"] = part.m("dark")
    m["flame"] = m["burn"] if tier >= 4 else m["copper"]
    return m


def ember_buckle(im, p, m):
    """The belt's buckle a round copper seat with the ember stone (rare up)."""
    seat = hf13.ember_seat(m, 0.017, name="hf.ember-buckle")
    im.merge(seat, MOVE(p.x, p.y + 0.0010, p.z))


def chest_bands(m, at):
    im = IM("hf.lt-chest-bands")
    for zc in (1.142, 1.120):
        pts = []
        for i in range(33):
            a = -40.0 + 80.0 * i / 32
            z = zc - 0.009 * (1 - (a / 40.0) ** 2)
            pts.append(at(z, a, 0.0026)[0])
        K.tube(im, pts, 0.0034, seg=8, mat=m["copper"], flat=0.45)
    return P(im, "trunk", 30.0)


def mark(m, at, tier, z=1.222, size=0.074, stand=0.0045):
    """The mark on the breast, laid along the surface's slope there (the chord from its top to its foot) and stood off
    so none of it sinks where the surface bulges past the chord."""
    im = hf13.hearth_mark(m, size, tier, name="hf.lt-mark")
    top, foot = at(z + size / 2, 0.0, 0.0)[0], at(z - size / 2, 0.0, 0.0)[0]
    up = (top - foot).normalized()
    out_dir = Vector((0.0, -up.z, up.y)).normalized()          # toward the front (-Y), across the chord
    bulge = 0.0
    for i in range(9):
        q = at(z - size / 2 + size * i / 8, 0.0, 0.0)[0]
        bulge = max(bulge, (q - foot).dot(out_dir))
    centre = (top + foot) / 2 + out_dir * (bulge + stand)
    tilt = math.atan2(-up.y, up.z)           # the chord leaning forward at its top: turn the mark's Z onto it
    out = IM("hf.lt-mark-placed")
    out.merge(im, MOVE(centre.x, centre.y, centre.z) @ ROT("X", math.degrees(tilt)))
    return P(out, "trunk", 30.0)


def hem_flames(m, geo, tier):
    """Copper tongues rising from the hem (the skirt halves', or the leather vest's lower edge), epic up."""
    out = []
    height = 0.040
    if geo["skirt"] is not None:
        sat = geo["skirt"]
        hem = geo["hem"]
        im = IM("hf.lt-hem-flames")

        def ring_at(lift, extra, at=None):
            xs = [at] if at is not None else [j / 47 for j in range(48)]
            return [sat(hem + 0.004 + lift(x), 6.0 + 168.0 * x, 0.0062 + extra)[0] for x in xs], None
        hf13.flame_band(im, ring_at, height, 7, m["flame"])
        if tier >= 4:
            hf13.embers(im, ring_at, height, 7, m["burn"])
        out.append(P(both(im), "side-skirt", 30.0))
    else:
        at = geo["trunk"]
        bottom = geo["bottom"]
        im = IM("hf.lt-hem-flames")

        def ring_at(lift, extra, at_x=None):
            xs = [at_x] if at_x is not None else [j / 159 for j in range(160)]
            return [at(bottom + 0.004 + lift(x), 360.0 * x, 0.0040 + extra)[0] for x in xs], None

        def ring_at2(lift, extra, at=None):
            return ring_at(lift, extra, at)
        hf13.flame_band(im, ring_at2, height * 1.25, 18, m["flame"])
        if tier >= 4:
            hf13.embers(im, ring_at2, height * 1.25, 18, m["burn"])
        out.append(P(im, "trunk", 30.0))
    return out


def look_of(kind, m):
    m = materials_hf(m)
    tier = m["tier"]
    copper = tier >= 1
    look = dict(bind=m["copper"] if copper else m["edge"], cover="hf.surcoat", cover_edge="hf.cover-edge",
                rivet=m["copper"] if copper else m["shell_metal"], buckle=m["copper"] if copper else m["metal"],
                bracer_rim=m["copper"] if copper else m["edge"])
    if tier >= 2:
        look["belt_buckle"] = ember_buckle

    def extras(ctx, m, geo):
        out = []
        if tier >= 1:
            out.append(chest_bands(m, geo["trunk"]))
        if tier >= 2:
            out.append(mark(m, geo["trunk"], tier))
        if tier >= 3:
            out += hem_flames(m, geo, tier)
        return out
    look["extras"] = extras
    return look


TYPES_OLD = {k: (lambda ctx, tier, k=k: light13.build(k, tier, ctx, MAKER, look_of)) for k in ("scale-armor", "brigandine", "leather-armor")}


# ------------------------------------------------------------------------------------------------ the remake (Q283, Q286)
# The apron vest (Q283): a short smith's apron vest over a work shirt with its sleeves rolled above the elbow, leather
# gloves to the elbow and heavy work boots; the vest and its apron in the armour's own make (scales on leather, a
# riveted brigandine, plain leather). Soot and leather (Q286): a soot-grey shirt and brown leather at every tier, red
# only in the forge's mark. The ladder Hearthforge's (Q116): copper rims and rivets from uncommon (and the old game's
# two copper bands across the chest), the mark on the bib and the ember buckle from rare, copper flames up from the
# apron's hem from epic, burning at legendary.
import arm13
from fitkit import arm, leg, plate, skin, trunk, front
from itemkit import smoothstep

K.material("hf.shirt", "#5e5a57", "#2f2c2b", band=0.30)          # soot grey
K.material("hf.shirt-seam", "#45413f", "#211f1e", band=0.30)
K.material("hf.trousers", "#3f3631", "#1d1815", band=0.30)
K.material("hf.leather", "#7a4e31", "#40281a", band=0.30)        # brown leather
K.material("hf.leather-dark", "#583720", "#2b1a0f", band=0.30)
K.material("hf.lace", "#2e2119", "#140e0a", band=0.30)

LT = light13
BIB = 1.250              # the bib's straight top (modelled)
HOLE = 1.140             # the armholes' foot under the arm
BACK_TOP = 1.305
WAIST = 0.905
APRON = [0.905, 0.690, 54.0]      # the apron's top, hem and half its breadth (degrees round the front)
SPAN = (-148.0, -14.0)   # the apron split up the middle (a farrier's): each half round its thigh's front, from the inner side
                         # (-180) by the front (-90) to the outer (0), on the leg's own rings, so it goes with the thigh
APRON_G = (0.0140, 0.0290)   # each half's stand-off from the thigh at its top and its hem
APRON_MIN_X = 0.0065       # the halves kept this far from the middle (both inner edges and what lies on them)
ROLL = (0.410, 0.478)    # the rolled sleeve (arm shares)
CUFF = (0.548, 0.884)   # the glove's flared cuff: its top under the elbow, its foot over the glove's own start (0.872)
WORK_BOOT = 0.330        # the work boots' top (modelled)


def top_of(d):
    """The vest's top edge: the bib straight across the chest, the armholes deep at the sides, the back high."""
    a = abs(((d + 180.0) % 360.0) - 180.0)
    if a <= 90.0:
        return BIB + (HOLE - BIB) * smoothstep(34.0, 60.0, a)
    return HOLE + (BACK_TOP - HOLE) * smoothstep(116.0, 142.0, a)


def shirt_neck(d):
    """The work shirt's open neck: a V at the front."""
    return 1.354 - 0.078 * front(d, 5.0) - 0.008 * front(d + 180.0, 2.0)


def work_shirt(ctx, m, tier):
    out = []
    for name, mat in (("top", "hf.shirt"), ("shorts", "hf.trousers")):
        source = ctx["pieces"].get(name)
        if source:
            out.append({"obj": ctx["copy_of"](source, lambda i, p: True, 0.0014, mat, f"lining-{name}", ctx["rig"])})
    out += arm13.arm_lining(ctx, "hf.shirt", upto=0.40)
    body_ = IM("hf.lt-shirt")

    def ring(t, e):
        zf = (lambda d: shirt_neck(d) + (WAIST - 0.010 - shirt_neck(d)) * t)
        return trunk(zf, lambda d: LT.tunic_g(d, zf(d)) + e, hull=True)
    plate(body_, ring, 30, "hf.shirt", None, (), thick=0.0016)
    collar = ring(0.0, 0.0012)[0]
    K.tube(body_, collar + collar[:1], 0.0034, seg=8, mat="hf.shirt-seam", caps=False, flat=0.55)
    out.append(P(body_, "trunk", 40.0))
    sleeves = IM("hf.lt-sleeve")

    def sleeve(t, e):
        s = 0.050 + (ROLL[0] + 0.006 - 0.050) * t
        return arm(s, 0.0040 + 0.0030 * smoothstep(0.10, 0.36, s) + e, count=40)
    plate(sleeves, sleeve, 18, "hf.shirt", None, (), thick=0.0016)
    for k in range(2):              # the roll: two turns of the cuff, fat and soft
        s0 = ROLL[0] + (ROLL[1] - ROLL[0]) * k / 2
        s1 = s0 + (ROLL[1] - ROLL[0]) / 2

        def turn(t, e, s0=s0, s1=s1, k=k):
            return arm(s0 + (s1 - s0) * t, 0.0086 - 0.0012 * k + 0.0068 * math.sin(math.pi * t) ** 0.8 + e, count=40)
        plate(sleeves, turn, 9, "hf.shirt", None, (), thick=0.0016)
        seam = turn(0.0, 0.0006)[0]
        K.tube(sleeves, seam + seam[:1], 0.0012, seg=6, mat="hf.shirt-seam", caps=False)
    out.append(P(both(sleeves), "arm", 40.0))
    return out


def work_trousers(m):
    keep_top, keep_deep = LT.BOOT_TOP, m["lining_deep"]
    LT.BOOT_TOP, m["lining_deep"] = WORK_BOOT + 0.030, "hf.trousers"
    try:
        return LT.trousers(m)
    finally:
        LT.BOOT_TOP, m["lining_deep"] = keep_top, keep_deep


def work_boots(ctx, m, tier):
    """Heavy work boots to mid-calf: a thick toe, a padded collar, laced up the front over hooks (copper from
    uncommon)."""
    out = arm13.sabatons(ctx, "hf.leather", grow=0.0048, top=0.150)
    shaft = IM("hf.lt-boot")
    lo = LT.BOOT_LOW

    def ring(t, e):
        z = lo + (WORK_BOOT - lo) * t
        return leg(z, 0.0066 + 0.0018 * smoothstep(0.3, 1.0, t) + e, count=40)
    plate(shaft, ring, 18, "hf.leather", None, (), thick=0.0034)

    def collar(t, e):
        z = WORK_BOOT - 0.020 + 0.022 * t
        return leg(z, 0.0098 + 0.0030 * math.sin(math.pi * t) + e, count=40)
    plate(shaft, collar, 6, "hf.leather-dark", None, (), thick=0.0026)
    hook = m["copper"] if tier >= 1 else "hf.leather-dark"
    rows = 6
    for r in range(rows):
        z0 = 0.158 + (WORK_BOOT - 0.040 - 0.158) * r / (rows - 1)
        z1 = 0.158 + (WORK_BOOT - 0.040 - 0.158) * (r + 1) / (rows - 1)
        for side in (-1, 1):
            p = leg(z0, 0.0104, arc=(-90.0 + side * 16.0,) * 2, count=1)[0][0]
            K.bead(shaft, p, 0.0024, hook, seg=8)
            if r < rows - 1:
                q = leg(z1, 0.0104, arc=(-90.0 - side * 16.0,) * 2, count=1)[0][0]
                K.tube(shaft, [p, q], 0.0014, seg=6, mat="hf.lace", caps=True)
    out.append(P(both(shaft), "leg", 40.0))
    return out


def work_gloves(ctx, m, tier):
    """Leather gloves with cuffs flaring to just under the elbow, the cuff's top rolled (copper-edged from uncommon)."""
    out = arm13.gauntlets(ctx, "hf.leather", grow=0.0024, from_share=0.872)
    cuffs = IM("hf.lt-glove-cuff")

    def ring(t, e):
        s = CUFF[1] + (CUFF[0] - CUFF[1]) * t
        return arm(s, 0.0042 + 0.0140 * smoothstep(0.30, 1.0, t) ** 1.4 + e, count=40)
    rim = m["copper"] if tier >= 1 else None
    plate(cuffs, ring, 16, "hf.leather", rim, ("end",) if rim else (), thick=0.0030, wide=0.08)
    top = ring(1.0, 0.0012)[0]
    K.tube(cuffs, top + top[:1], 0.0030, seg=8, mat=rim or "hf.leather-dark", caps=False)
    for t0 in (0.12,):
        band = ring(t0, 0.0026)[0]
        K.tube(cuffs, band + band[:1], 0.0022, seg=6, mat="hf.leather-dark", caps=False)
    out.append(P(both(cuffs), "bone:forearm.{s}"))
    return out


def apron_surface(e0=0.0):
    """at(z, degrees, extra) on a half's surface: the left thigh's ring at the height, grown (degrees the leg's: 0 outward,
    -90 the front, -180 inward)."""
    def at(z, d, e):
        g = APRON_G[0] + (APRON_G[1] - APRON_G[0]) * smoothstep(APRON[0], APRON[1], z) + e0 + e
        pts, c = leg(z, g, arc=(d, d), count=1)
        p = pts[0]
        if p.x < APRON_MIN_X:      # (wear.py weights a point by the side its x is on: a half's inner edge past the middle
            p = Vector((APRON_MIN_X, p.y, p.z))      # would ride the other thigh and stretch across the split)
        return p, c
    return at


def apron_ring(sat, t, e, a0=None, a1=None, n=19):
    a0 = SPAN[0] if a0 is None else a0
    a1 = SPAN[1] if a1 is None else a1
    z = APRON[0] + (APRON[1] - APRON[0]) * t
    return [sat(z, a0 + (a1 - a0) * j / (n - 1), e)[0] for j in range(n)], sat(z, 0.0, 0.0)[1]


def vest_ring(t, e):
    zf = (lambda d: top_of(d) + (WAIST - top_of(d)) * t)
    return trunk(zf, lambda d: LT.vest_g(d, zf(d)) + e, hull=True)


def bound_edges(im, sat, mat, e=0.0030):
    for a in SPAN:
        pts = [sat(APRON[0] + (APRON[1] - APRON[0]) * i / 20, a, e)[0] for i in range(21)]
        K.tube(im, pts, 0.0030, seg=8, mat=mat, caps=True, flat=0.55)
    hem = apron_ring(sat, 1.0, e)[0]
    K.tube(im, hem, 0.0030, seg=8, mat=mat, caps=True, flat=0.55)


def apron_vest(m, look, kind, tier):
    out = []
    bind = look["bind"]
    at = LT.trunk_surface(lambda d, z: LT.vest_g(d, z))
    sat = apron_surface()
    vest = IM("hf.lt-vest")
    apron = IM("hf.lt-apron")
    if kind == "scale-armor":
        plate(vest, vest_ring, 40, "hf.leather", bind, ("start", "end") if bind else (), thick=0.0026, wide=0.035)
        scales_ = IM("hf.lt-scales")
        sat_s = LT.trunk_surface(lambda d, z: LT.vest_g(d, z) + 0.0004)
        LT.scales(scales_, sat_s, BACK_TOP, WAIST - 0.006, 0.0, 360.0, 36, 0.030, m["shell"], top_of=lambda d: top_of(d) - 0.004)
        out.append(P(scales_, "trunk", 30.0))
        under = apron_surface(-0.0010)
        skin(apron, [apron_ring(under, i / 10, 0.0) for i in range(11)], "hf.leather", closed=False)
        LT.scales(apron, sat, APRON[0], APRON[1] + 0.004, SPAN[0], SPAN[1], 5, 0.030, m["shell"], closed=False)
        bound_edges(apron, sat, bind or "hf.leather-dark", e=0.0036)
    elif kind == "brigandine":
        rows = 6
        LT.quilt(vest, vest_ring, 0.0, 1.0, rows, "hf.leather", lip=0.0034, sub=8)
        plate(vest, lambda t, e: vest_ring(0.035 * t, e + 0.0010), 3, bind or "hf.leather-dark", None, (), thick=0.0024)
        backing = IM("hf.lt-vest-back")
        plate(backing, lambda t, e: vest_ring(t, e - 0.0012), 30, "hf.leather", None, (), thick=0.0018)
        out.append(P(backing, "trunk"))
        rivet = look["rivet"]
        for r in range(rows):
            t = (r + 0.30) / rows
            for j in range(34):
                a = 360.0 * (j + 0.5 * (r % 2)) / 34
                z = top_of(a) + (WAIST - top_of(a)) * t
                if z > top_of(a) - 0.018:
                    continue
                K.bead(vest, at(z, a, 0.0034 * 0.30 + 0.0012)[0], 0.0031, rivet, seg=8)
        ring = LT.rows_on(apron, sat, APRON[0], APRON[1], SPAN[0], SPAN[1], 3, "hf.leather", 0.0034, count=19)
        for r in range(3):
            t = (r + 0.30) / 3
            for j in range(5 - r % 2):
                a = SPAN[0] + (SPAN[1] - SPAN[0]) * (j + 0.5 + 0.5 * (r % 2)) / 5.0
                K.bead(apron, sat(APRON[0] + (APRON[1] - APRON[0]) * t, a, 0.0034 * 0.30 + 0.0012)[0], 0.0031, rivet, seg=8)
        bound_edges(apron, sat, bind or "hf.leather-dark", e=0.0036)
    else:
        plate(vest, vest_ring, 40, "hf.leather", bind, ("start", "end") if bind else (), thick=0.0036, wide=0.035)
        for side in (1, -1):         # stitched seams down the bib's sides
            a = side * 30.0
            n = int((BIB - WAIST - 0.016) / 0.011)
            for i in range(n):
                z = BIB - 0.010 - i * 0.011
                K.tube(vest, [at(z, a, 0.0006)[0], at(z - 0.0065, a, 0.0006)[0]], 0.0011, seg=6, mat="lt.stitch", caps=True)
        plate(apron, lambda t, e: apron_ring(sat, t, e), 14, "hf.leather", None, (), thick=0.0034, closed=False)
        bound_edges(apron, sat, bind or "hf.leather-dark", e=0.0022)
        # the smith's pocket on the apron
        pk = IM("hf.lt-pocket")
        z0, z1 = APRON[0] - 0.050, APRON[0] - 0.120
        plate(pk, lambda t, e: apron_ring(sat, t * 0.0 + (z0 + (z1 - z0) * t - APRON[0]) / (APRON[1] - APRON[0]), e + 0.0040, -128.0, -58.0, 11),
              6, "hf.leather-dark", bind or "hf.leather-dark", ("start",), thick=0.0026, closed=False, wide=0.12)
        apron.merge(pk)
    out.append(P(vest, "trunk", 40.0))
    if tier >= 3:
        def hem_at(lift, extra, at_=None):
            xs = [at_] if at_ is not None else [j / 47 for j in range(48)]
            return [sat(APRON[1] + 0.006 + lift(x), SPAN[0] + 3.0 + (SPAN[1] - SPAN[0] - 6.0) * x, 0.0060 + extra)[0] for x in xs], None
        hf13.flame_band(apron, lambda lift, extra, at=None: hem_at(lift, extra, at), 0.044, 4, m["flame"])
        if tier >= 4:
            hf13.embers(apron, lambda lift, extra, at=None: hem_at(lift, extra, at), 0.044, 4, m["burn"])
    out.append(P(both(apron), "leg", 40.0))    # (each half its thigh's, as the heavy's lames)
    out.append(apron_top(m, look, kind))
    # the shoulder straps from the bib's corners over the shoulders to the back
    straps = IM("hf.lt-straps")
    path = [(33.0, BIB - 0.004), (37.0, 1.290), (43.0, 1.326), (56.0, 1.346), (90.0, 1.350), (124.0, 1.346), (136.0, 1.330),
            (140.0, BACK_TOP - 0.004)]
    for side in (1, -1):
        pts = []
        for i in range(len(path) - 1):
            (a0, z0), (a1, z1) = path[i], path[i + 1]
            for k in range(6):
                f = k / 6
                pts.append(at(z0 + (z1 - z0) * f, side * (a0 + (a1 - a0) * f), 0.0050)[0])
        pts.append(at(path[-1][1], side * path[-1][0], 0.0050)[0])
        K.tube(straps, pts, 0.0110, seg=10, mat="hf.leather-dark" if kind != "leather-armor" else "hf.leather", flat=0.24, caps=True,
               reference=(0, 0, 1))
        for a, z in (path[0], path[-1]):
            K.bead(straps, at(z + 0.006, side * a, 0.0090)[0], 0.0032, look["rivet"], seg=8)
    out.append(P(straps, "trunk"))
    return out, at


TOP = (0.910, 0.842, 44.0)     # the apron's joined top over the split: from under the belt down, half its breadth


def apron_top(m, look, kind):
    """The apron joined above its split (a farrier's): a band across the front from under the belt, over the halves'
    tops, moving with the hips."""
    im = IM("hf.lt-apron-top")
    bind = look["bind"] or "hf.leather-dark"
    sat = LT.skirt_surface(TOP[0], TOP[1], LT.VEST_G + 0.0060, flare=0.10, legs=0.038, kx=0.6, ky=1.0)

    def ring(t, e):
        z = TOP[0] + (TOP[1] - TOP[0]) * t
        return [sat(z, -TOP[2] + 2 * TOP[2] * j / 30, e)[0] for j in range(31)], sat(z, 0.0, 0.0)[1]
    plate(im, ring, 8, "hf.leather", None, (), thick=0.0032, closed=False)
    if kind == "scale-armor":
        LT.scales(im, lambda z, d, e: sat(z, d, e + 0.0018), TOP[0], TOP[1] + 0.004, -TOP[2], TOP[2], 8, 0.030, m["shell"], closed=False)
    elif kind == "brigandine":
        for j in range(7):
            a = -TOP[2] + 2 * TOP[2] * (j + 0.5) / 7
            K.bead(im, sat((TOP[0] + TOP[1]) / 2, a, 0.0030)[0], 0.0031, look["rivet"], seg=8)
    for a in (-TOP[2], TOP[2]):
        K.tube(im, [sat(TOP[0] + (TOP[1] - TOP[0]) * i / 8, a, 0.0026)[0] for i in range(9)], 0.0030, seg=8, mat=bind, caps=True, flat=0.55)
    K.tube(im, ring(1.0, 0.0026)[0], 0.0030, seg=8, mat=bind, caps=True, flat=0.55)
    return P(im, "hanging", 40.0)


def apron_look(kind, m):
    m = materials_hf(m)
    tier = m["tier"]
    copper = tier >= 1
    look = dict(bind=m["copper"] if copper else None, rivet=m["copper"] if copper else m["shell_metal"],
                buckle=m["copper"] if copper else m["metal"])
    if tier >= 2:
        look["belt_buckle"] = ember_buckle
    return look, m


def build_apron(kind, tier, ctx):
    # the body's own top and shorts hidden: their copies (the shirt's, the trousers') stand in their places (the white
    # shorts showed through between the thighs, where no skirt covers them)
    ctx["hidden"] = set(ctx.get("hidden", set())) | {"top", "shorts"}
    m = LT.materials(kind, tier, MAKER)
    LT.CLEAR[0] = LT.Clearance(ctx)
    LT.FLARE[0] = 0.0
    LT.BROAD[0] = 1.0
    look, m = apron_look(kind, m)
    m["strap"] = "hf.leather-dark"
    out = work_shirt(ctx, m, tier)
    out.append(work_trousers(m))
    out += work_boots(ctx, m, tier)
    out += work_gloves(ctx, m, tier)
    parts, at = apron_vest(m, look, kind, tier)
    out += parts
    out.append(LT.belt(m, look, 0.912, 0.942, LT.VEST_G + 0.0064))
    if tier >= 1:
        out.append(chest_bands(m, lambda z, a, e: at(z, a, e + 0.0040 if kind == "scale-armor" else e)))
    if tier >= 2:
        out.append(mark(m, lambda z, a, e: at(z, a, e + (0.0060 if kind == "scale-armor" else 0.0020)), tier, z=1.196, size=0.062))
    return out


TYPES = {k: (lambda ctx, tier, k=k: build_apron(k, tier, ctx)) for k in ("scale-armor", "brigandine", "leather-armor")}


def outfit(kind, tier, ctx):
    out = []
    for one in kind.split("+"):
        out += TYPES[one](ctx, tier)
    return out
