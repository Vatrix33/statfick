# rt13.py: Roundtable's armour (GM3 step 13, the manager's scratch): knightly steel in clean lines; trim bands from
# uncommon; from rare the gold lily, a blue stone and the blue tabard (the user's Q67); epic a crowned collar and a
# gold-studded boss on each shoulder; legendary the table's ring and the star metal's light. The great helm closes over
# the face (the user's Q66, as the old game). Built on whichever fit body fitbody.configure set (fitkit).
import math

from mathutils import Matrix, Vector

import body
import forge as F
import fitkit as G
import itemkit as K
from arm13 import LADDER, P, arm_lining, gauntlets, head_box, lining_over, part, ring_xy, sabatons
from fitkit import L, arm, arm_at, both, chest, front, leg, leg_at, lens, outer_only, plate, skin, trunk
from itemkit import IM, MOVE, ROT, Curve1, smoothstep

MAKER = "roundtable"
# the chausses' weights: "leg" (the leg bones by rule), or "skin:..." (the body's own under them, as the lining's)
CHAUSSES_RULE = "leg"
# how much further out the chausses stand over the shorts (Dwarven: clear of the lining in a wide stance)
CHAUSSES_OVER = 0.0045   # the chausses clear of the lining over the shorts (seen in a wide stance); every maker's chain (dw13 set it first)
# how much further out the aventail falls (onto a bulkier gorget)
AVENTAIL_OUT = 0.0
TABARD = ("#3f60b4", "#283f80")          # Roundtable's blue (Q67)
K.material("rt.tabard", *TABARD, band=0.30)
K.material("rt.belt", "#7a5034", "#4a2e1e", band=0.30)


def materials(tier):
    metal, lining, fitting = LADDER[tier]
    plates = part("plates", MAKER, metal, tier)
    lin = part("lining", MAKER, lining, tier)
    fit = part("fittings", MAKER, fitting, tier)
    steel = plates.m("body")
    edge = plates.m("edge")
    gold = plates.m("trim")
    trim = steel if tier == 0 else edge if tier == 1 else gold
    return dict(steel=steel, edge=edge, deep=plates.m("deep"), gold=gold, gem=plates.m("gem"), trim=trim, lining=lin.m("body"),
                strap=fit.m("body"), plates=plates)


# ------------------------------------------------------------------------------------------------ the full plate

def breast_rules():
    keel = lambda t: 0.0065 * (1 - smoothstep(0.70, 1.0, t))                          # noqa: E731
    breast_g = lambda t: 0.0090 + 0.0065 * smoothstep(0.20, 0.0, t)                   # noqa: E731
    breast_z = lambda t, degrees: (1.078 - 0.012 * front(degrees, 6)) * (1 - t) + 1.316 * t   # noqa: E731
    fill = lambda t: 0.038 * smoothstep(1.170, 1.085, breast_z(t, 90.0))              # noqa: E731
    return keel, breast_g, breast_z, fill


def cuirass(m, tier, plates):
    """Breastplate and back, the waist's lames, the fauld, the gorget and its collar (a crown from epic)."""
    steel, trim = m["steel"], m["trim"]
    keel, breast_g, breast_z, fill = breast_rules()

    def breast(t, e):
        return trunk(lambda degrees: breast_z(t, degrees), lambda degrees: breast_g(t) + e + fill(t) * front(degrees, 1.2), keel=keel(t))
    plate(plates, breast, 76, steel, trim, ("start",), wide=0.055)
    for z0, z1, g0, g1 in ((1.092, 1.040, 0.0070, 0.0098), (1.048, 0.990, 0.0082, 0.0118)):
        def lame(t, e, z0=z0, z1=z1, g0=g0, g1=g1):
            return trunk(z0 + (z1 - z0) * t, g0 + (g1 - g0) * t + e, keel=0.004, hull=False)
        plate(plates, lame, 8, steel, trim, ("end",), wide=0.16)
    for z0, z1, g0, g1, arch in ((0.998, 0.946, 0.0095, 0.0140, 0.0), (0.954, 0.904, 0.0125, 0.0175, 0.010),
                                 (0.912, 0.862, 0.0155, 0.0215, 0.030)):
        def lame(t, e, z0=z0, z1=z1, g0=g0, g1=g1, arch=arch):
            return trunk(lambda degrees: z0 + (z1 + arch * front(degrees, 10) - z0) * t, g0 + (g1 - g0) * t + e, hull=False)
        plate(plates, lame, 8, steel, trim, ("end",), wide=0.16)

    def gorget(t, e):
        def z(degrees):
            low = 1.322 - 0.052 * front(degrees, 2.2) - 0.012 * front(degrees + 180, 2)
            return low + (1.362 - low) * t
        return trunk(z, 0.0135 + 0.0030 * t + e)
    plate(plates, gorget, 12, steel, trim, ("start",), wide=0.20)


def collar(m, tier, im):
    neck_y = Curve1([(1.300, 0.016), (1.335, 0.010), (1.375, 0.000), (1.430, -0.009)])
    high = 1.392 if tier < 3 else 1.398
    around = 40 if tier < 3 else 88

    def ring(t, e):
        points = []
        for k in range(around):
            a = 2 * math.pi * k / around
            top = high
            if tier >= 3:
                wave = (k % 8) / 8
                top += 0.016 * (1 - abs(2 * wave - 1))
            z = 1.352 + (top - 1.352) * t
            r = 0.0440 * neck_scale() + 0.0050 * t + e
            points.append(L(Vector((r * math.sin(a), neck_y(z) - r * math.cos(a), z))))
        zc = 1.352 + (high - 1.352) * t
        return points, L((0, neck_y(zc), zc))
    plate(im, ring, 6, m["steel"] if tier < 3 else m["gold"], m["trim"], ("end",) if tier < 3 else (), wide=0.22)


def neck_scale():
    import fitbody
    return fitbody.STATE.get("neck", 1.0) * (1.10 if fitbody.STATE.get("sex") == "man" else 1.0)


def arms_and_legs(m, tier):
    """The left limbs' plates, mirrored, each on the bone it rides."""
    steel, trim = m["steel"], m["trim"]
    out = []
    lames = IM("rt.spaulder")
    for i in range(1 if tier == 0 else 2 if tier < 3 else 3):
        s0 = 0.215 + 0.062 * i
        g = 0.0185 - 0.0030 * i

        def lame(t, e, s0=s0, g=g):
            return arm(s0 + 0.080 * t, g + 0.0030 * t + e, arc=(-118, 118), count=30)
        plate(lames, lame, 8, steel, trim, ("end",), closed=False, wide=0.18)
    out.append(P(both(lames), "arm"))
    upper = IM("rt.rerebrace")
    plate(upper, lambda t, e: arm(0.300 + 0.180 * t, 0.0072 + e), 10, steel, trim, ("end",), wide=0.12)
    out.append(P(both(upper), "bone:upper_arm.{s}"))
    elbow = IM("rt.couter")

    def couter(t, e):
        def g(degrees):
            back = max(0.0, math.sin(math.radians(degrees)))
            return 0.0085 + (0.0035 + 0.0130 * back ** 1.5) * math.sin(math.pi * t) ** 0.9 + e
        return arm(0.474 + 0.106 * t, g, lift=lambda degrees: (1 - 2 * t) * 0.020 * max(0.0, math.sin(math.radians(degrees))) ** 1.5)
    plate(elbow, couter, 12, steel, trim, (), wide=0.14)
    out.append(P(both(elbow), "arm"))
    lower = IM("rt.vambrace")
    plate(lower, lambda t, e: arm(0.580 + 0.330 * t, 0.0068 + 0.0075 * smoothstep(0.62, 1.0, t) + e), 16, steel, trim, ("start", "end"), wide=0.07)
    out.append(P(both(lower), "bone:forearm.{s}"))
    thigh = IM("rt.cuisse")
    plate(thigh, lambda t, e: leg(0.842 - (0.842 - 0.530) * t, outer_only(0.0088 + e, 0.0064 + e)), 20, steel, trim, ("end",), wide=0.06)
    out.append(P(both(thigh), "bone:thigh.{s}"))
    knee = IM("rt.poleyn")

    def poleyn(t, e):
        def g(degrees):
            ahead = max(0.0, -math.sin(math.radians(degrees)))
            return 0.0085 + (0.0035 + 0.0150 * ahead ** 1.5) * math.sin(math.pi * t) ** 0.9 + e
        return leg(0.532 - (0.532 - 0.462) * t, g, lift=lambda degrees: (1 - 2 * t) * 0.026 * max(0.0, -math.sin(math.radians(degrees))) ** 1.5)
    plate(knee, poleyn, 12, steel, trim, (), wide=0.14)
    out.append(P(both(knee), "leg"))
    shin = IM("rt.greave")
    plate(shin, lambda t, e: leg(0.462 - (0.462 - 0.118) * t, 0.0074 + 0.0040 * smoothstep(0.80, 1.0, t) + e), 22, steel, trim, ("start", "end"),
          wide=0.05)
    out.append(P(both(shin), "bone:shin.{s}"))
    if tier >= 1:
        tassets = IM("rt.tasset")

        def tasset(t, e):
            half = 41 * (1 - smoothstep(0.45, 1.0, t)) ** 0.85 + 2.0
            return leg(0.864 - 0.165 * t, 0.0080 + 0.0120 * smoothstep(0.0, 0.35, t) - 0.0030 * t + e, arc=(-75 - half, -75 + half), count=16)
        plate(tassets, tasset, 16, steel, trim, (), closed=False)
        rim = [tasset(0.12 + 0.88 * i / 15, 0.0012)[0] for i in range(16)]
        K.tube(tassets, [r[0] for r in rim] + [r[-1] for r in reversed(rim)], 0.0030, seg=8, mat=trim)
        out.append(P(both(tassets), "leg"))
    return out


def cops(m, tier):
    """The shoulders' cops; from uncommon the knees' and elbows' wings."""
    steel, trim, gold = m["steel"], m["trim"], m["gold"]
    out = []
    shoulder = IM("rt.pauldron")
    p, tangent, n, b = arm_at(0.09)
    big = (1.0 + 0.06 * max(tier - 1, 0)) * (body.ARM_RADII(0.10)[0] / 0.046) ** 0.5
    radius, tall = 0.080 * big, 0.070 * big
    centre = L(p) + Vector((0.012, 0.0, -0.016))
    lay = MOVE(*centre) @ ROT("Y", 30)
    # a thin shell: the dome out to its rim, a rolled lip, and back inside
    outer = [(radius * math.sin(math.radians(a)), tall * math.cos(math.radians(a))) for a in range(0, 96, 6)]
    outer[0] = (0.0, tall)
    inner = [(max(radius * math.sin(math.radians(a)) - 0.0040, 0.0), tall * math.cos(math.radians(a)) - 0.0040) for a in range(90, -1, -6)]
    inner[-1] = (0.0, tall - 0.0040)
    K.lathe(shoulder, outer + inner, seg=44, mat=steel, axis_matrix=lay)
    if tier >= 1:
        K.torus(shoulder, radius, 0.0032, trim, seg=44, around=8, matrix=lay)
    if tier >= 3:
        for i in range(16):
            a = 2 * math.pi * (i + 0.5) / 16
            K.bead(shoulder, lay @ Vector((radius * math.cos(a), radius * math.sin(a), 0.0)), 0.0050, gold)
        K.bead(shoulder, lay @ Vector((0.0, 0.0, tall)), 0.0085, gold)
    if tier >= 4:
        for i in range(8):
            turn = lay @ ROT("Z", 45 * i + 22.5)
            ray = [turn @ Vector((radius * math.sin(math.radians(a)), 0.0, tall * math.cos(math.radians(a)))) for a in range(9, 88, 6)]
            K.tube(shoulder, ray, [0.0034 * (1 - 0.5 * j / (len(ray) - 1)) for j in range(len(ray))], seg=6, mat=gold)
    out.append(P(both(shoulder), "mix:shoulder.{s}=0.15,upper_arm.{s}=0.85"))

    if tier >= 1:
        knee = IM("rt.knee-wing")
        q = leg_at(0.497)
        rx = body.LEG_RADII(0.497)[0]
        lens(knee, MOVE(*L((q.x + rx + 0.012 + G.BULK["limb"] * 1.4, q.y - 0.006, 0.497))) @ ROT("Y", 90),
             (0.026 + 0.002 * tier) * (1 + 30 * G.BULK["limb"]), steel, trim if tier >= 2 else None)
        out.append(P(both(knee), "leg"))
        elbow = IM("rt.elbow-wing")
        p, tangent, n, b = arm_at(0.527)
        rx = body.ARM_RADII(0.527)[0]
        turn = Vector((0, 0, 1)).rotation_difference(n).to_matrix().to_4x4()
        lens(elbow, MOVE(*L(p + n * (rx + 0.011 + G.BULK["limb"] * 1.4))) @ turn, (0.021 + 0.002 * tier) * (1 + 30 * G.BULK["limb"]), steel,
             trim if tier >= 2 else None)
        out.append(P(both(elbow), "arm"))
    return out


def lily_badge(m, size):
    made = IM("lily")
    F.plate_xz(made, F.lily_full(size), 0.0060, min(0.0014, size * 0.016), m["gold"], at=(0.0, -0.06 * size))
    return made


def gauntlet_cuffs(m, tier):
    cuff = IM("rt.cuff")
    plate(cuff, lambda t, e: arm(0.905 + 0.07 * t, 0.0110 + 0.0090 * t + e), 6, m["steel"], m["trim"], ("end",), wide=0.30)
    return P(both(cuff), "bone:forearm.{s}")


def great_helm(ctx, m, tier):
    """The great helm (Q66): a flat-topped barrel over the whole head, an eye slit and breaths; a cross of trim from
    uncommon; the lily on the brow from rare; a crown from epic; the table's ring at legendary."""
    box = head_box(ctx)
    im = IM("rt.helm")
    rx = box["hx"] + 0.010
    ry_f = box["cy"] - box["front"] + 0.012
    ry_b = box["back"] - box["cy"] + 0.010
    h = box["z1"] - box["z0"]
    z0 = box["z0"] - 0.022                     # over the chin, onto the gorget's collar
    z1 = box["z1"] + 0.014
    eye = box["z0"] + h * 0.44
    rows = 30
    rings = []
    for i in range(rows):
        t = i / (rows - 1)
        z = z0 + (z1 - z0) * t
        # a barrel that narrows a little to the jaw and rounds over into a low dome
        dome = smoothstep(0.66, 1.0, t)
        s_ = (0.93 + 0.07 * smoothstep(0.0, 0.30, t)) * math.sqrt(max(1 - dome ** 2.2 * 0.96, 0.0))
        flare = 1.0 + 0.06 * smoothstep(0.10, 0.0, t)
        rings.append(ring_xy(0.0, box["cy"], z, rx * s_ * flare, ry_f * s_ * flare, ry_b * s_ * flare, count=64, point=0.012 * (1 - dome)))
    outer = [im.add(r) for r in rings]
    steel, deep, trim, gold = m["steel"], m["deep"], m["trim"], m["gold"]
    for k, (a, b) in enumerate(zip(outer, outer[1:])):
        im.bridge(a, b, steel)
    top_ring = rings[-1]
    im.fan(outer[-1], (0.0, box["cy"], z1 + 0.002), steel)
    inner = [im.add([Vector((p.x * 0.94, box["cy"] + (p.y - box["cy"]) * 0.94, p.z)) for p in rings[0]])]
    im.bridge(inner[0], outer[0], steel)
    # The eye slit: a dark band across the front, set in.
    slit = IM("slit")
    for half in (-1, 1):
        pts = []
        for j in range(15):
            a = math.radians(half * (8 + 62 * j / 14))
            ring = ring_xy(0.0, box["cy"], eye, rx * 1.012, ry_f * 1.012, ry_b * 1.012, count=360, point=0.012)
            k = int(round((math.degrees(a) % 360)))
            pts.append(ring[k % 360] + Vector((0, 0.0016, 0)))
        K.tube(slit, pts, 0.0075, seg=8, mat=deep, flat=0.34)
    im.merge(slit)
    # breaths: two rows of holes on the right cheek
    for r in range(2):
        for j in range(4):
            a = math.radians(-(28 + 9 * j))
            ring = ring_xy(0.0, box["cy"], eye - 0.036 - 0.014 * r, rx * 1.0, ry_f * 1.0, ry_b * 1.0, count=360, point=0.012)
            p = ring[int(round(math.degrees(a))) % 360]
            K.bead(im, p, 0.0040, deep, seg=8)
    if tier >= 1:
        # the cross: a ridge down the front and a band at the brow
        ridge = [ring_xy(0.0, box["cy"], z, rx, ry_f * (0.93 + 0.07 * smoothstep(z0, z0 + 0.3 * (z1 - z0), z)) + 0.002, ry_b, count=64, point=0.012)[0] for z in
                 [eye - 0.012 - (eye - 0.012 - (z0 + 0.012)) * j / 10 for j in range(11)]]
        K.tube(im, ridge, 0.0052, seg=8, mat=trim, flat=0.45)
        brow = ring_xy(0.0, box["cy"], eye + 0.018, rx * 1.02, ry_f * 1.02, ry_b * 1.02, count=64, point=0.012)
        K.tube(im, brow + brow[:1], 0.0050, seg=8, mat=trim, flat=0.45, caps=False)
        rim = ring_xy(0.0, box["cy"], z0 + 0.003, rx * 0.99 * 1.06, ry_f * 0.99 * 1.06, ry_b * 0.99 * 1.06, count=64, point=0.012)
        K.tube(im, rim + rim[:1], 0.0045, seg=8, mat=trim, caps=False)
    if tier >= 2:
        badge = lily_badge(m, 0.040)
        zb = eye + 0.050
        dome = smoothstep(0.66, 1.0, (zb - z0) / (z1 - z0))
        p = ring_xy(0.0, box["cy"], zb, rx, ry_f * math.sqrt(max(1 - dome ** 2.2 * 0.96, 0.0)), ry_b, count=64, point=0.012 * (1 - dome))[0]
        im.merge(badge, MOVE(p.x, p.y - 0.0015, p.z) @ ROT("X", -14))
    if tier >= 3:
        crown = IM("crown")
        zc = z0 + (z1 - z0) * 0.70
        F.crown_ring(crown, rx * 0.99, zc, 0.006, 0.026, 8, 0.0030, gold, rx=1.0, flare=0.004)
        im.merge(crown, MOVE(0.0, box["cy"], 0.0) @ Matrix.Diagonal((1.0, (ry_f + ry_b) / 2 / rx, 1.0, 1.0)))
    return P(im, "head", 30.0)


def tabard_g(degrees, z):
    """How far the tabard stands off the body at an angle and height (modelled): over the breastplate's front and its
    fill under the bust, out over the fauld below the belt."""
    fz = 0.038 * smoothstep(1.170, 1.085, max(z, 0.905)) * front(degrees, 1.2)
    return 0.0185 + fz + 0.0105 * smoothstep(1.00, 0.90, max(z, 0.905))


BELT = (0.982, 1.010)
# The weight rules of the cloths and skirts that follow a stride whole (the user's Q236, 2026-12-16, GM3 step 18): a
# tabard's, and a mail skirt's halves and its apron and tail. HELD keeps the back to the trunk over the seat (by robe alone
# a fauld's gold rim came out through the tabard's back, and the lining's seat through the mail's tail).
HELD = "robe:0.80:0.05"
STRIDE = ("robe", HELD)


# How far the women's tabard stands further off their full plate's back below the belt: the fauld's gold rim lay 1.6 to
# 3.3 mm outside the cloth there, a line across it (the user's Q277, 2026-12-16, GM3 step 18).
BACK_LIFT = 0.005


def tabard(m, tier, lift=0.0):
    """The blue tabard (Q67, from rare): front and back panels from under the gorget's bib to mid-thigh, open at the
    sides, belted; under the belt it falls in soft folds and flares to the hem; a gold border, the lily on the chest,
    the table's ring round it at legendary. `lift`: how far its back stands further off from under the belt down."""
    cloth, gold = "rt.tabard", m["gold"]
    im = IM("rt.tabard")
    hem, fall = 0.640, 0.905
    out = []
    for centre, spread_top, spread_hem in ((0.0, 44.0, 50.0), (180.0, 50.0, 54.0)):
        rows = []
        for i in range(48):
            t = i / 47
            ring = []
            for j in range(33):
                u = j / 32
                top_spread = spread_top
                # the panel narrows over the chest toward the shoulders' straps
                degrees0 = centre - top_spread + 2 * top_spread * u
                top = 1.322 - 0.052 * front(degrees0, 2.2) - 0.012 * front(degrees0 + 180, 2) - 0.008
                z = top + (hem - top) * t
                below = smoothstep(fall, hem, z)                    # 0 above the fall, 1 at the hem
                spread = top_spread + (spread_hem - top_spread) * below
                degrees = centre - spread + 2 * spread * u
                zr = max(z, fall)
                k = int(round(degrees / 360 * G.COUNT)) % G.COUNT
                g = tabard_g(degrees, zr)
                if centre == 180.0:
                    g += lift * smoothstep(BELT[0], 0.915, zr)
                # under the belt: soft folds (5 across), deeper toward the hem
                fold = 0.0130 * below ** 0.8 * math.cos(2 * math.pi * 2.5 * u) ** 2
                p = G.trunk_point(zr, k, g + fold, hull=True, keel=0.0065 * front(degrees, 4) * smoothstep(0.98, 1.10, zr))
                if z < zr:
                    cy = body.TORSO(zr)[3]
                    flare = 0.10 * below
                    p = Vector((p.x * (1 + flare * 0.6), cy + (p.y - cy) * (1 + flare * 0.5), z))
                    p = G.clear_legs(p, 0.032)
                ring.append(L(p))
            rows.append(ring)
        made = [im.add(r) for r in rows]
        for a, b in zip(made, made[1:]):
            im.bridge(a, b, cloth, closed=False)
        for edge in (0, -1):
            K.tube(im, [r[edge] for r in rows], 0.0026, seg=6, mat=gold, caps=False)
        K.tube(im, rows[-1], 0.0026, seg=6, mat=gold, caps=False)
        K.tube(im, rows[0], 0.0024, seg=6, mat=gold, caps=False)
    out.append(P(im, HELD, 40.0))
    belt = IM("rt.belt")

    def band(t, e):
        z = BELT[0] + (BELT[1] - BELT[0]) * t
        return trunk(z, lambda degrees: tabard_g(degrees, z) + 0.0045 + e, hull=True)
    plate(belt, band, 4, "rt.belt", None, (), thick=0.0030)
    buckle = IM("buckle")
    F.plate_xz(buckle, K.rounded([(-0.019, -0.017), (0.019, -0.017), (0.019, 0.017), (-0.019, 0.017)], 0.005), 0.0042, 0.0012, gold)
    F.plate_xz(buckle, K.rounded([(-0.011, -0.009), (0.011, -0.009), (0.011, 0.009), (-0.011, 0.009)], 0.003), 0.0046, 0.0010, "rt.belt")
    zb = (BELT[0] + BELT[1]) / 2
    belt.merge(buckle, chest(zb, tabard_g(0.0, zb) + 0.0075, out=0.0))
    out.append(P(belt, "trunk"))
    badge = IM("rt.tabard-badge")
    zl = 1.170
    badge.merge(lily_badge(m, 0.085), chest(zl, tabard_g(0.0, zl) + 0.0010, 0.0, out=0.0025))
    if tier >= 4:
        ring = IM("table")
        K.torus(ring, 0.056, 0.0032, gold, seg=56, around=8, matrix=ROT("X", 90))
        for i in range(12):
            a = 2 * math.pi * i / 12
            K.gem(ring, (0.056 * math.sin(a), -0.0015, 0.056 * math.cos(a)), 0.0056, facets=6, mat=m["gem"], axis_matrix=ROT("X", 90), back=False)
        badge.merge(ring, chest(zl - 0.004, tabard_g(0.0, zl) + 0.0010, 0.0, out=0.0040))
    out.append(P(badge, "trunk", 30.0))
    return out


def mail_skirt(steel, top, hem, g, rows, flare, name="rt.mail-skirt", seat=False, rules=("side-skirt", "hanging")):
    """A mail skirt split front and back, each half beside its thigh, flaring to its hem, clear of the legs (and with
    `seat`, clear of the trunk below its top: the seat); `rules` the halves' weight rule and the apron's and tail's."""
    from arm13 import mail
    skirt = IM(name)

    def clear_seat(p, k, z, gap):
        if not seat or z < 0.80:
            return p
        cy = body.TORSO(top)[3]
        q = G.trunk_point(z, k, gap, hull=True)
        rp, rq = math.hypot(p.x, p.y - cy), math.hypot(q.x, q.y - cy)
        if rq <= rp:
            return p
        return Vector((p.x * rq / rp, cy + (p.y - cy) * rq / rp, z))

    def half(t, e):
        z = top + (hem - top) * t
        points = []
        n = 34
        for j in range(n):
            degrees = 6.0 + (174.0 - 6.0) * j / (n - 1)
            k = int(round(degrees / 360 * G.COUNT)) % G.COUNT
            p = G.trunk_point(top, k, g + e, hull=True)
            cy = body.TORSO(top)[3]
            f = flare * smoothstep(top, hem, z)
            p = Vector((p.x * (1 + f), cy + (p.y - cy) * (1 + f * 0.7), z))
            p = G.clear_legs(clear_seat(p, k, z, g + e), 0.020 + e)
            points.append(L(p))
        return points, L((0, body.TORSO(top)[3], z))
    mail(skirt, half, 0.0, 1.0, rows, steel, scallops=18, closed=False)
    out = [P(both(skirt), rules[0], 40.0)]
    # the apron over the front split, a little outside the halves, swinging between the thighs
    apron = IM(name + "-apron")

    def front(t, e):
        z = top + (hem - top) * t
        points = []
        for j in range(15):
            degrees = -22.0 + 44.0 * j / 14
            k = int(round(degrees / 360 * G.COUNT)) % G.COUNT
            p = G.trunk_point(top, k, g + 0.0055 + e, hull=True)
            cy = body.TORSO(top)[3]
            f = flare * smoothstep(top, hem, z)
            p = Vector((p.x * (1 + f * 0.5), cy + (p.y - cy) * (1 + f), z))
            p = G.clear_legs(clear_seat(p, k, z, g + 0.0055 + e), 0.026 + e)
            points.append(L(p))
        return points, L((0, body.TORSO(top)[3], z))
    mail(apron, front, 0.0, 1.0, rows, steel, scallops=8, closed=False)
    out.append(P(apron, rules[1], 40.0))
    tail = IM(name + "-tail")

    def back(t, e):
        z = top + (hem - top) * t
        points = []
        for j in range(15):
            degrees = 158.0 + 44.0 * j / 14
            k = int(round(degrees / 360 * G.COUNT)) % G.COUNT
            p = G.trunk_point(top, k, g + 0.0055 + e, hull=True)
            cy = body.TORSO(top)[3]
            f = flare * smoothstep(top, hem, z)
            p = Vector((p.x * (1 + f * 0.5), cy + (p.y - cy) * (1 + f), z))
            p = G.clear_legs(clear_seat(p, k, z, g + 0.0055 + e), 0.026 + e)
            points.append(L(p))
        return points, L((0, body.TORSO(top)[3], z))
    mail(tail, back, 0.0, 1.0, rows, steel, scallops=8, closed=False)
    out.append(P(tail, rules[1], 40.0))
    return out


def plate_linings(ctx, m):
    """Under the plates: the body's top and shorts grown, the limbs' lining, mail voiders at the shoulders."""
    out = []
    out += lining_over(ctx, m["lining"])
    limbs = IM("rt.lining-limbs")
    skin(limbs, [arm(s, 0.0030) for s in [0.03 + 0.90 * i / 50 for i in range(51)]], m["lining"])
    arms = IM("rt.lining-arms")
    arms.merge(both(limbs))
    out.append(P(arms, "arm", 40.0))
    # mail voiders: a mail sleeve on the upper arm under the plates, filling the gaps at the shoulder
    from arm13 import mail
    voider = IM("rt.voider")
    mail(voider, lambda t, e: arm(0.055 + (0.330 - 0.055) * t, 0.0052 + e, count=40), 0.0, 1.0, 10, m["steel"], scallops=14)
    out.append(P(both(voider), "arm", 40.0))
    legs = IM("rt.lining-legs")
    skin(legs, [leg(z, outer_only(0.0030, 0.0012)) for z in [0.110 + (0.740 - 0.110) * i / 50 for i in range(51)]], m["lining"])
    out.append(P(both(legs), "leg", 40.0))
    return out


def full_plate(ctx, tier):
    m = materials(tier)
    out = plate_linings(ctx, m)
    plates = IM("rt.cuirass")
    cuirass(m, tier, plates)
    out.append(P(plates, "trunk"))
    neck = IM("rt.collar")
    collar(m, tier, neck)
    out.append(P(neck, "trunk"))
    out += arms_and_legs(m, tier)
    out += cops(m, tier)
    out.append(gauntlet_cuffs(m, tier))
    out += gauntlets(ctx, m["steel"])
    out += sabatons(ctx, m["steel"])
    out.append(great_helm(ctx, m, tier))
    keel, breast_g, breast_z, fill = breast_rules()
    if tier >= 2:
        out += tabard(m, tier, BACK_LIFT if ctx["sex"] == "woman" else 0.0)
    else:
        # no tabard: a short mail skirt under the fauld covers the lining between the legs
        out += mail_skirt(m["steel"], 0.905, 0.700, 0.0170, 10, 0.08, rules=STRIDE)
    if tier >= 4:
        for rule, values, bone in ((lambda v: leg(v, 0.0114, arc=(-90, -90), count=1), [0.430 - 0.0150 * i for i in range(20)], "bone:shin.{s}"),
                                   (lambda v: arm(v, 0.0098, arc=(0, 0), count=1), [0.620 + 0.0130 * i for i in range(20)], "bone:forearm.{s}")):
            line = IM("rt.channel")
            K.tube(line, [rule(v)[0][0] for v in values], 0.0030, seg=8, mat=m["deep"], flat=0.6)
            out.append(P(both(line), bone, 30.0))
    return out


TYPES = {"full-plate": full_plate}


def outfit(kind, tier, ctx):
    """One type, or several joined by "+" (an armour with a shield)."""
    out = []
    for one in kind.split("+"):
        if one in TYPES:
            out += TYPES[one](ctx, tier)
        else:
            import sh13
            out += [{"im": im, "rule": "bone:forearm.L", "sharp": 34.0, "socket": "socket.shield.L"} for im in sh13.SHIELDS[one](tier, maker=MAKER)]
    return out


# ------------------------------------------------------------------------------------------------ the chainmail

def coif(ctx, m, tier, mat, cape=True):
    """The mail coif (the old game's chain: a hood, no helmet): a cap over the head, open round the face from the chin
    to the forehead, falling over the neck to a short mantle on the shoulders; its face edge rolled in leather."""
    from arm13 import Head, mail
    head = Head(ctx)
    box = head.box
    h = box["z1"] - box["z0"]
    g = 0.0085
    top = box["z1"] - 0.003
    brow = box["z0"] + h * 0.70
    chin = box["z0"] - 0.006
    count = 80
    im = IM("rt.coif")
    # the cap: from the crown to the forehead
    def cap(t, e):
        z = top + (brow - top) * t
        return head.ring(z, g + e + 0.004 * (1 - t), count=count, floor=0.012)
    first, last_cap = mail(im, cap, 0.0, 1.0, 6, mat, scallops=26)
    pts, c = cap(0.0, 0.0)
    im.fan(first, (c.x, c.y, top + 0.010), mat, flip=False)
    # round the face: open in front
    arc = (54.0, 306.0)
    band_count = 60

    def band(t, e):
        z = brow + (chin - brow) * t
        return head.ring(z, g + e, count=band_count, arc=arc, floor=0.02)
    mail(im, band, 0.0, 1.0, 6, mat, scallops=18, closed=False)
    # below the chin over the neck to the mantle
    chin_ring, _ = head.ring(chin, g, count=count, floor=0.03)
    cy = head.cy

    def low(t, e):
        out = []
        for k in range(count):
            degrees = 360.0 * k / count
            km = int(round(degrees / 360 * G.COUNT)) % G.COUNT
            if cape:
                zm = 1.250 + 0.040 * abs(math.sin(math.radians(degrees))) ** 1.4
                gm = 0.016 + 0.050 * abs(math.sin(math.radians(degrees))) ** 1.6 + 0.012 * front(degrees, 2)
            else:
                # under a helmet: an aventail falling onto the gorget, clear of the cops
                zm = 1.334 - 0.040 * front(degrees, 2.2) - 0.010 * front(degrees + 180, 2)
                gm = 0.0270 + AVENTAIL_OUT + 0.004 * abs(math.sin(math.radians(degrees)))
            mantle = L(G.trunk_point(zm, km, gm + e, hull=True))
            a = chin_ring[k] + (chin_ring[k] - Vector((0, cy, chin_ring[k].z))).normalized() * e
            s = smoothstep(0.0, 1.0, t)
            p = a.lerp(mantle, s)
            # sag outward a little through the middle (the hood's fall over the throat)
            mid = math.sin(math.pi * t) * 0.010
            d = Vector((p.x, p.y - cy, 0)).normalized()
            p = p + d * mid
            # never inside the trunk (the upper back's rise under the mantle)
            q = G.modelled(p)
            if q.z <= 1.36:
                tc = body.TORSO(min(max(q.z, 0.78), 1.36))[3]
                floor_p = G.trunk_point(q.z, km, 0.0110 + e, hull=True)
                need = math.hypot(floor_p.x, floor_p.y - tc)
                have = math.hypot(q.x, q.y - tc)
                if have < need and have > 1e-6:
                    q = Vector((q.x * need / have, tc + (q.y - tc) * need / have, q.z))
                    p = L(q)
            out.append(p)
        return out, Vector((0, cy, chin))
    mail(im, low, 0.0, 1.0, 8, mat, scallops=34)
    # the face's rolled edge
    edge = []
    for t in [j / 10 for j in range(11)]:
        z = brow + (chin - brow) * t
        r, _ = head.ring(z, g + 0.0012, count=band_count, arc=arc, floor=0.02)
        edge.append(r[0])
    right = []
    for t in [j / 10 for j in range(11)]:
        z = brow + (chin - brow) * t
        r, _ = head.ring(z, g + 0.0012, count=band_count, arc=arc, floor=0.02)
        right.append(r[-1])
    brow_ring, _ = head.ring(brow, g + 0.0012, count=count, arc=(-54.0, 54.0), floor=0.02)
    chin_arc, _ = head.ring(chin, g + 0.0012, count=count, arc=(-54.0, 54.0), floor=0.03)
    loop = list(reversed(edge)) + brow_ring[1:-1] + right + list(reversed(chin_arc))[1:-1]
    K.tube(im, loop + loop[:1], 0.0034, seg=8, mat=m["strap"] if tier < 2 else m["trim"], caps=False)
    return P(im, "neck", 40.0)


def chainmail(ctx, tier):
    from arm13 import mail
    m = materials(tier)
    out = []
    steel = m["steel"]
    out += lining_over(ctx, m["lining"], grow=0.0014)
    keel, breast_g, breast_z, fill = breast_rules()
    # the hauberk's body: from under the mantle to the hips
    body_im = IM("rt.hauberk")

    def torso(t, e):
        z = 1.300 + (0.905 - 1.300) * t
        return trunk(z, lambda degrees: 0.0080 + e + 0.038 * smoothstep(1.170, 1.085, z) * front(degrees, 1.2), hull=True)
    mail(body_im, torso, 0.0, 1.0, 30, steel, scallops=60)
    out.append(P(body_im, "trunk", 40.0))
    # the skirt: split front and back, each half beside its thigh, flaring to mid-thigh; aprons over the splits
    out += mail_skirt(steel, 0.905, 0.650, 0.0110, 12, 0.12, seat=True, rules=STRIDE)     # clear of the seat (the lining's tabs showed behind)
    # sleeves to the wrist
    sleeve = IM("rt.mail-sleeve")
    mail(sleeve, lambda t, e: arm(0.055 + (0.90 - 0.055) * t, 0.0062 + 0.0030 * smoothstep(0.7, 1.0, t) + e, count=40), 0.0, 1.0, 28, steel,
         scallops=14)
    out.append(P(both(sleeve), "arm", 40.0))
    # chausses
    hose = IM("rt.chausses")
    # with CHAUSSES_OVER, the mail stands that much further out over the shorts (and the lining over them), to their hem
    shorts = ctx["pieces"].get("shorts")
    hem = min(G.modelled(shorts.matrix_world @ v.co).z for v in shorts.data.vertices) if shorts and CHAUSSES_OVER else 0.0

    def hose_ring(t, e):
        z = 0.862 + (0.118 - 0.862) * t
        over = CHAUSSES_OVER * smoothstep(hem - 0.025, hem + 0.005, z) if CHAUSSES_OVER else 0.0
        return leg(z, outer_only(0.0050 + over + e, 0.0030 + over + e), count=40)
    mail(hose, hose_ring, 0.0, 1.0, 28, steel, scallops=14)
    out.append(P(both(hose), CHAUSSES_RULE, 40.0))
    out.append(coif(ctx, m, tier, steel))
    # leather gloves and boots, a belt
    leather = m["strap"] if tier < 2 else "rt.belt"
    out += gauntlets(ctx, "rt.belt", grow=0.0022, from_share=0.872)    # the glove's cuff under the sleeve's end (the wrist showed when bent)
    out += sabatons(ctx, "rt.belt", grow=0.0030, top=0.150)
    belt = IM("rt.mail-belt")
    plate(belt, lambda t, e: trunk(0.950 + 0.026 * t, 0.0165 + e, hull=False), 4, "rt.belt", None, (), thick=0.0030)
    buckle = IM("buckle")
    F.plate_xz(buckle, K.rounded([(-0.017, -0.015), (0.017, -0.015), (0.017, 0.015), (-0.017, 0.015)], 0.004), 0.0040, 0.0012,
               m["gold"] if tier >= 2 else m["steel"])
    belt.merge(buckle, chest(0.963, 0.0200, out=0.0))
    out.append(P(belt, "trunk"))
    if tier >= 1:
        # steel at the knees and elbows; the hems edged
        out += [p for p in cops(m, tier) if p["im"].name in ("rt.knee-wing", "rt.elbow-wing")]
        for rule, values, name, bone in ((lambda v, e: arm(v, 0.0110 + e, count=40), (0.875, 0.905), "rt.sleeve-hem", "arm"),
                                         (lambda v, e: leg(v, 0.0090 + e, count=40), (0.140, 0.118), "rt.hose-hem", "leg")):
            im = IM(name)
            plate(im, lambda t, e, rule=rule, values=values: rule(values[0] + (values[1] - values[0]) * t, e), 4, m["trim"], None, (), thick=0.0025)
            out.append(P(both(im), bone))
    if tier >= 2:
        out += tabard(m, tier)
    return out


TYPES["chainmail"] = chainmail


# ------------------------------------------------------------------------------------------------ the splint mail

def splints(im, at, t0, t1, a0, a1, n, gap, mat, rivet=None, rows=10, thick=0.0030, across=4, wide_rivet=0.0034):
    """Vertical slats laid over a surface: at(t, degrees, extra) -> (built point, built centre) a point of the surface
    (t along the slat, degrees round); `n` slats from a0 to a1 degrees, `gap` degrees between them; rivets at their
    ends."""
    step = (a1 - a0) / n
    for i in range(n):
        s0 = a0 + step * i + gap / 2
        s1 = a0 + step * (i + 1) - gap / 2

        def ring(t, e, s0=s0, s1=s1):
            tt = t0 + (t1 - t0) * t
            pts = [at(tt, s0 + (s1 - s0) * j / (across - 1), e)[0] for j in range(across)]
            return pts, at(tt, (s0 + s1) / 2, -0.03)[1]
        plate(im, ring, rows, mat, None, (), thick=thick, closed=False)
        if rivet:
            for tt in (t0 + (t1 - t0) * 0.07, t1 - (t1 - t0) * 0.07):
                p, c = at(tt, (s0 + s1) / 2, 0.0)
                d = (p - c).normalized()
                K.bead(im, p + d * 0.0012, wide_rivet, rivet, seg=8)


def trunk_at(g):
    """A trunk point (t a modelled height, degrees round from the front), grown by g (a rule of degrees and z)."""
    def at(z, degrees, e):
        k = int(round(degrees / 360 * G.COUNT)) % G.COUNT
        p = G.trunk_point(z, k, g(degrees, z) + e, hull=True)
        return L(p), L((0, body.TORSO(min(max(z, 0.78), 1.36))[3], z))
    return at


def arm_at_rule(g):
    def at(share, degrees, e):
        pts, c = arm(share, g + e, arc=(degrees, degrees), count=1)
        return pts[0], c
    return at


def leg_at_rule(g):
    def at(z, degrees, e):
        pts, c = leg(z, g + e, arc=(degrees, degrees), count=1)
        return pts[0], c
    return at


def splint_mail(ctx, tier):
    from arm13 import mail
    m = materials(tier)
    out = []
    steel, trim, lining = m["steel"], m["trim"], m["lining"]
    rivet = steel if tier == 0 else trim
    out += lining_over(ctx, lining, grow=0.0014)
    out += arm_lining(ctx, lining)
    # the quilted coat: body rows, its split skirt, the sleeves
    coat = IM("rt.gambeson")

    def torso(t, e):
        z = 1.350 + (0.905 - 1.350) * t
        return trunk(z, lambda degrees: 0.0060 + e + 0.038 * smoothstep(1.170, 1.085, z) * front(degrees, 1.2), hull=True)
    mail(coat, torso, 0.0, 1.0, 15, lining, lip=0.0024)
    out.append(P(coat, "trunk", 40.0))
    skirt = IM("rt.coat-skirt")
    hem = 0.660

    def half(t, e):
        z = 0.905 + (hem - 0.905) * t
        points = []
        for j in range(34):
            degrees = 5.0 + (175.0 - 5.0) * j / 33
            k = int(round(degrees / 360 * G.COUNT)) % G.COUNT
            p = G.trunk_point(0.905, k, 0.0080 + e, hull=True)
            cy = body.TORSO(0.905)[3]
            flare = 0.10 * smoothstep(0.905, hem, z)
            p = Vector((p.x * (1 + flare), cy + (p.y - cy) * (1 + flare * 0.7), z))
            points.append(L(G.clear_legs(p, 0.018 + e)))
        return points, L((0, body.TORSO(0.905)[3], z))
    mail(skirt, half, 0.0, 1.0, 6, lining, lip=0.0022, closed=False)
    out.append(P(both(skirt), "robe", 40.0))
    sleeves = IM("rt.coat-sleeve")
    mail(sleeves, lambda t, e: arm(0.055 + (0.905 - 0.055) * t, 0.0040 + e, count=40), 0.0, 1.0, 16, lining, lip=0.0020)
    out.append(P(both(sleeves), "arm", 40.0))
    legs = IM("rt.lining-legs")
    skin(legs, [leg(z, outer_only(0.0030, 0.0012)) for z in [0.110 + (0.800 - 0.110) * i / 50 for i in range(51)]], lining)
    out.append(P(both(legs), "leg", 40.0))
    # the splints on the body: front and back, under the gorget and over the coat
    body_splints = IM("rt.splints")
    keel, breast_g, breast_z, fill = breast_rules()
    g_body = lambda degrees, z: 0.0105 + 0.038 * smoothstep(1.170, 1.085, z) * front(degrees, 1.2)   # noqa: E731
    at = trunk_at(g_body)
    splints(body_splints, at, 1.262, 0.930, -62.0, 62.0, 7, 3.2, steel, rivet)
    splints(body_splints, at, 1.270, 0.930, 118.0, 242.0, 7, 3.2, steel, rivet)
    out.append(P(body_splints, "trunk"))
    skirt_splints = IM("rt.skirt-splints")

    def skirt_at(z, degrees, e):
        k = int(round(degrees / 360 * G.COUNT)) % G.COUNT
        p = G.trunk_point(0.905, k, 0.0120 + e, hull=True)
        cy = body.TORSO(0.905)[3]
        flare = 0.10 * smoothstep(0.905, hem, z)
        p = Vector((p.x * (1 + flare), cy + (p.y - cy) * (1 + flare * 0.7), z))
        p = G.clear_legs(p, 0.022 + e)
        return L(p), L((0, cy, z))
    splints(skirt_splints, skirt_at, 0.895, 0.690, 8.0, 172.0, 6, 4.0, steel, rivet, rows=8)
    out.append(P(both(skirt_splints), "robe"))
    # the gorget and collar as the full plate's
    plates = IM("rt.gorget")

    def gorget(t, e):
        def z(degrees):
            low = 1.322 - 0.052 * front(degrees, 2.2) - 0.012 * front(degrees + 180, 2)
            return low + (1.362 - low) * t
        return trunk(z, 0.0150 + 0.0030 * t + e)
    plate(plates, gorget, 12, steel, trim, ("start",), wide=0.20)
    out.append(P(plates, "trunk"))
    neck = IM("rt.collar")
    collar(m, tier, neck)
    out.append(P(neck, "trunk"))
    # the limbs: splinted, with the plate's cops, couters and poleyns
    rere = IM("rt.splint-rerebrace")
    splints(rere, arm_at_rule(0.0080), 0.300, 0.468, -100.0, 100.0, 4, 8.0, steel, rivet, rows=6, across=3, wide_rivet=0.0028)
    out.append(P(both(rere), "bone:upper_arm.{s}"))
    vam = IM("rt.splint-vambrace")
    splints(vam, arm_at_rule(0.0074), 0.592, 0.880, -110.0, 110.0, 4, 8.0, steel, rivet, rows=8, across=3, wide_rivet=0.0028)
    out.append(P(both(vam), "bone:forearm.{s}"))
    cuisse = IM("rt.splint-cuisse")
    splints(cuisse, leg_at_rule(0.0095), 0.820, 0.540, -160.0, 10.0, 4, 7.0, steel, rivet, rows=8, across=3, wide_rivet=0.0030)
    out.append(P(both(cuisse), "bone:thigh.{s}"))
    greave = IM("rt.splint-greave")
    splints(greave, leg_at_rule(0.0080), 0.452, 0.135, -180.0, 180.0, 8, 7.0, steel, rivet, rows=10, across=3, wide_rivet=0.0030)
    out.append(P(both(greave), "bone:shin.{s}"))
    for p in arms_and_legs(m, tier):
        if p["im"].name in ("rt.spaulder", "rt.couter", "rt.poleyn"):
            out.append(p)
    out += cops(m, tier)
    out.append(gauntlet_cuffs(m, tier))
    out += gauntlets(ctx, steel)
    out += sabatons(ctx, steel)
    out.append(great_helm(ctx, m, tier))
    if tier >= 2:
        out += tabard(m, tier)
    return out


TYPES["splint-mail"] = splint_mail
