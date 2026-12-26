# dwr13.py: the Dwarven armour remade (GM3 step 13, the manager's scratch). The user's answer Q293 (2026-12-17):
# stepped and angular: flat square plates, stair-stepped shoulders, a beard guard; the horns and the mail skirt kept.
# Built on dw13's approved pieces (its bulk, Q75; the studs, chevrons and mark, the horned helmet, Q66) and Roundtable's
# under them; dw13 itself stays as approved. The plates are squared by building them inside boxed(): the trunk's rings
# become eight-sided (flat front, back and sides, chamfered corners) and straight from the hips to the chest, the limbs'
# rings eight-sided too, so every plate is flat-faced. The shoulders: square pauldrons in three steps like a stair; the
# helmet: a beard guard hung from the brow band on two cheek bars, its outline stepping in as it falls over the gorget,
# braids down it and rings round its foot.
# One shape, more finish (as dw13): steel at common, bronze from uncommon, the mark and gold studs from rare, red stones
# and gilt horns from epic, the runes' light at legendary.
# (GM3 step 18: the manager's step 13 module as approved, its environment switches constants at their own values.)
import math

from mathutils import Vector

import body
import ct13
import dw13
import fitkit as G
import itemkit as K
import rt13
import tucked13
from arm13 import P, gauntlets, sabatons
from dw13 import BULK_MAIL, BULK_PLATE, LADDER, MAKER, bulky, materials
from fitkit import L, arm, arm_at, both, plate
from itemkit import IM, MOVE, ROT, smoothstep
from marks13 import dwarven_mark, glyph_lines, rune_material, rune_tubes

SQ = math.sqrt(0.5)
NORMALS = [(1.0, 0.0), (-1.0, 0.0), (0.0, -1.0), (0.0, 1.0), (SQ, -SQ), (-SQ, -SQ), (SQ, SQ), (-SQ, SQ)]
CHAMFER = 0.40         # the corners' chamfers: 0 at the body's own corner, 1 a square corner
Z_LO, Z_HI = 0.880, 1.360   # the trunk's faces straight between these heights (from the hips to the chest)
LIMB_OCT = 1.85        # the limbs' rings: sides at the ellipse's axes, chamfers at |u| + |v| = this (sqrt 2 touches it)
KEEL = 0.35            # the breastplate's keel kept at this share (the front is flat)

_RAW = {}
_HULL = {}


def raw_supports(zmm, hull):
    key = (zmm, hull)
    if key not in _RAW:
        ring, cy = G._base(zmm, hull)
        hs = [max(n[0] * p.x + n[1] * (p.y - cy) for p in ring) for n in NORMALS]
        _RAW[key] = (hs, cy)
    return _RAW[key]


def upper_hull(pts):
    hull = []
    for q in pts:
        while len(hull) >= 2 and (hull[-1][1] - hull[-2][1]) * (q[0] - hull[-2][0]) <= (q[1] - hull[-2][1]) * (hull[-1][0] - hull[-2][0]):
            hull.pop()
        hull.append(q)
    return hull


def hull_supports(hull):
    """Each face's distance per height, the upper hull of the body's between Z_LO and Z_HI (so the faces run straight
    from the hips to the chest instead of curving in at the waist)."""
    if hull not in _HULL:
        lo, hi = int(Z_LO * 1000), int(Z_HI * 1000)
        rows = [raw_supports(z, hull)[0] for z in range(lo, hi + 1, 4)]
        zs = list(range(lo, hi + 1, 4))
        _HULL[hull] = [upper_hull([(zs[j], rows[j][i]) for j in range(len(zs))]) for i in range(len(NORMALS))]
    return _HULL[hull]


def supports(z, hull):
    zmm = math.floor(z * 1000)
    f = z * 1000 - zmm
    (a, cya), (b, cyb) = raw_supports(zmm, hull), raw_supports(zmm + 1, hull)
    hs = [x + (y - x) * f for x, y in zip(a, b)]
    cy = cya + (cyb - cya) * f
    if Z_LO <= z <= Z_HI:
        zz = z * 1000
        for i, h in enumerate(hull_supports(hull)):
            for (z0, s0), (z1, s1) in zip(h, h[1:]):
                if z0 <= zz <= z1:
                    hs[i] = max(hs[i], s0 + (s1 - s0) * (zz - z0) / max(z1 - z0, 1e-9))
                    break
    # the chamfers drawn toward a square corner
    for i, (x, y) in ((4, (0, 2)), (5, (1, 2)), (6, (0, 3)), (7, (1, 3))):
        corner = SQ * (hs[x] + hs[y])
        hs[i] = hs[i] + CHAMFER * max(corner - hs[i], 0.0)
    return hs, cy


_ORIGINAL = {}


def box_trunk_point(z, k, g, hull=True, keel=0.0):
    """fitkit.trunk_point inside boxed(): the point toward the same direction on the eight-sided ring grown by g."""
    zmm = math.floor(z * 1000)
    f = z * 1000 - zmm
    (ra, _), (rb, _) = G._base(zmm, hull), G._base(zmm + 1, hull)
    p = ra[k].lerp(rb[k], f)
    hs, cy = supports(z, hull)
    # toward the point's own angle round the trunk (not the body's point, whose direction wanders with the height):
    # so a line of constant k runs straight down each flat face
    theta = 2 * math.pi * k / G.COUNT
    side = 1.0 if ra[G.COUNT // 4].x > 0 else -1.0
    d = Vector((side * math.sin(theta), -math.cos(theta)))
    theta = min(theta, 2 * math.pi - theta)
    grow = g - G.G0 + G.BULK["trunk"] + G.BULK["deep"] * max(0.0, math.cos(2 * math.pi * k / G.COUNT)) ** 1.5
    t = min((h + grow) / (n[0] * d.x + n[1] * d.y) for h, n in zip(hs, NORMALS) if n[0] * d.x + n[1] * d.y > 1e-6)
    t += KEEL * keel * max(0.0, 1 - theta / 0.55) ** 1.25
    return Vector((d.x * t, cy + d.y * t, z))


def box_ring(p, n, b, rx, ry, g, arc, count, lift=None, up=None, inward=1.0):
    """fitkit._ring inside boxed(): the limb's ring eight-sided (flat sides at its axes, chamfered between)."""
    out = []
    if arc:
        angles = [math.radians(arc[0] + (arc[1] - arc[0]) * k / max(count - 1, 1)) for k in range(count)]
    else:
        angles = [2 * math.pi * k / count for k in range(count)]
    for a in angles:
        grow = g(math.degrees(a)) if callable(g) else g
        bulk = G.BULK["limb"]
        if inward < 1.0 and bulk:
            bulk *= inward + (1 - inward) * smoothstep(-0.75, -0.1, math.cos(a))
        grow += bulk
        c, s = math.cos(a), math.sin(a)
        t = min([1.0 / abs(c)] if abs(c) > 1e-9 else [9.0])
        t = min(t, 1.0 / abs(s) if abs(s) > 1e-9 else 9.0, LIMB_OCT / (abs(c) + abs(s)))
        if inward < 1.0:
            # a leg's corners squared on its outer side only (as its bulk grows): the thighs' inner fronts keep clear of
            # the body when a leg lifts
            # (and round under the mail skirt, above 0.70 m: a lifted thigh's square front met the belly)
            t = 1.0 + (t - 1.0) * smoothstep(-0.75, -0.1, c) * smoothstep(0.70, 0.62, p.z)
        q = p + n * (rx + grow) * c * t + b * (ry + grow) * s * t
        if lift:
            q = q + up * lift(math.degrees(a))
        out.append(L(q))
    return out, L(p)


class boxed:
    """with boxed(): plates built inside are flat-faced (see box_trunk_point, box_ring)."""
    def __enter__(self):
        _ORIGINAL["tp"], _ORIGINAL["ring"] = G.trunk_point, G._ring
        G.trunk_point = box_trunk_point
        G._ring = box_ring
        return self

    def __exit__(self, *exc):
        G.trunk_point, G._ring = _ORIGINAL["tp"], _ORIGINAL["ring"]
        return False


# ------------------------------------------------------------------------------------------------ the shoulders

PAULDRON_TURN = 0.0


def stepped_pauldrons(m, tier, rule_dome="mix:shoulder.{s}=0.15,upper_arm.{s}=0.85", lames=True):
    """Square pauldrons in three steps like a stair (Q293): flat square tiers, each wider and lower than the one above,
    their edges banded and their ledges studded; a gold boss and a red stone on the top from epic. Below them, three
    riveted lames down the upper arm (eight-sided inside boxed())."""
    out = []
    shoulder = IM("dwr.pauldron")
    p, tangent, n, b = arm_at(0.09)
    big = (1.04 + 0.04 * max(tier - 1, 0)) * (body.ARM_RADII(0.10)[0] / 0.046) ** 0.5
    radius, tall = 0.128 * big, 0.080 * big        # the bottom step's corner (a square's corner: its side 0.71 of this)
    centre = L(p) + Vector((0.016 + G.BULK["limb"], 0.0, -0.016))
    lay = MOVE(*centre) @ ROT("Y", 30) @ ROT("Z", PAULDRON_TURN)
    thick = 0.0050 * G.BULK["thick"]
    steps = [(0.50, 1.00, 0.70), (0.76, 0.70, 0.38), (1.00, 0.38, 0.0)]    # (corner share, top, foot) of tall
    outer = [(0.0, tall)]
    for share, top, foot in steps:
        outer += [(radius * share, tall * top), (radius * share, tall * foot)]
    inner = [(max(r - thick, 0.0), z - thick) for r, z in reversed(outer)]
    inner[-1] = (0.0, tall - thick)
    K.lathe(shoulder, outer + inner, seg=4, mat=m["steel"], axis_matrix=lay)
    for share, top, foot in steps:
        # each step's foot banded; studs along its ledge
        r = radius * share
        corners = [lay @ Vector((r * math.cos(math.pi / 2 * k), r * math.sin(math.pi / 2 * k), tall * foot - 0.0010)) for k in range(5)]
        K.tube(shoulder, corners, 0.0050, seg=6, mat=m["band"], caps=False)
        if share < 1.0:
            for k in range(4):
                for u in (0.33, 0.67):
                    q = corners[k].lerp(corners[k + 1], u)
                    up = (lay.to_3x3() @ Vector((0.0, 0.0, 1.0))).normalized()
                    mid = lay @ Vector((0.0, 0.0, tall * foot))
                    q = q + (q - mid).normalized() * 0.0090 + up * 0.0020
                    K.bead(shoulder, q, 0.0042, m["stud"], seg=8)
    K.bead(shoulder, lay @ Vector((0.0, 0.0, tall + 0.002)), 0.0130 if tier >= 3 else 0.0095, "dw.gold" if tier >= 3 else m["band"], seg=12)
    if tier >= 3:
        K.gem(shoulder, lay @ Vector((0.0, 0.0, tall + 0.012)), 0.0080, facets=6, mat=m["gem"], back=False, axis_matrix=lay.to_3x3().to_4x4())
    if tier >= 4:
        # a rune on each face of the middle step
        r = radius * steps[1][0]
        for k in range(4):
            a0, a1 = math.pi / 2 * k, math.pi / 2 * (k + 1)
            c0 = lay @ Vector((r * math.cos(a0), r * math.sin(a0), tall * 0.54))
            c1 = lay @ Vector((r * math.cos(a1), r * math.sin(a1), tall * 0.54))
            q = (c0 + c1) / 2
            side = (c1 - c0).normalized()
            up = (lay.to_3x3() @ Vector((0.0, 0.0, 1.0))).normalized()
            o = side.cross(up).normalized()
            if o.dot(q - lay @ Vector((0.0, 0.0, tall * 0.54))) < 0:
                o = -o
            rune_tubes(shoulder, glyph_lines(k * 3 + 1, lambda x, y, q=q, o=o, s_=side, u_=up: q + o * 0.0022 + s_ * x + u_ * y, 0.020),
                       rune_material(tier), radius=0.0012)
    out.append(P(both(shoulder), rule_dome))
    if lames:
        lames_im = IM("dwr.spaulder")
        for i in range(3):
            s0 = 0.150 + 0.058 * i
            g = 0.036 - 0.005 * i

            def lame(t, e, s0=s0, g=g):
                return arm(s0 + 0.074 * t, g + 0.0035 * t + e, arc=(-125, 125), count=30)
            plate(lames_im, lame, 8, m["steel"], m["trim"], ("end",), closed=False, wide=0.20)
        out.append(P(both(lames_im), "arm"))
    return out


def square_boss(im, matrix, size, steel, trim, stud=None):
    """A small square boss in two steps (the knees' and elbows' guards; Roundtable's round lenses squared): its axis the
    matrix's Z, out from the limb."""
    tall = size * 0.55
    outer = [(0.0, tall), (size * 0.56, tall), (size * 0.56, tall * 0.50), (size, tall * 0.50), (size, 0.0)]
    inner = [(max(r - 0.0035, 0.0), z - 0.0035) for r, z in reversed(outer)]
    inner[-1] = (0.0, tall - 0.0035)
    matrix = matrix @ ROT("Z", 45)               # its sides along the limb and across it
    K.lathe(im, outer + inner, seg=4, mat=steel, axis_matrix=matrix)
    if trim:
        for r, z in ((size, 0.0), (size * 0.56, tall * 0.50)):
            K.tube(im, [matrix @ Vector((r * math.cos(math.pi / 2 * k), r * math.sin(math.pi / 2 * k), z - 0.0008)) for k in range(5)],
                   0.0030, seg=6, mat=trim, caps=False)
    if stud:
        K.bead(im, matrix @ Vector((0.0, 0.0, tall + 0.0015)), 0.0050, stud, seg=10)


def square_cops(m, tier):
    """The knees' and elbows' guards from uncommon, where Roundtable has its round lenses (rt13.cops)."""
    out = []
    steel, trim = m["steel"], m["band"] if tier >= 2 else None
    knee = IM("dwr.knee-boss")
    q = rt13.leg_at(0.497)
    rx = body.LEG_RADII(0.497)[0]
    size = (0.026 + 0.002 * tier) * (1 + 30 * G.BULK["limb"]) * 1.12
    square_boss(knee, MOVE(*L((q.x + rx + 0.012 + G.BULK["limb"] * 1.4, q.y - 0.006, 0.497))) @ ROT("Y", 90), size, steel, trim,
                m["stud"] if tier >= 2 else None)
    out.append(P(both(knee), "leg"))
    elbow = IM("dwr.elbow-boss")
    p, tangent, n, b = arm_at(0.527)
    rx = body.ARM_RADII(0.527)[0]
    turn = Vector((0, 0, 1)).rotation_difference(n).to_matrix().to_4x4()
    size = (0.021 + 0.002 * tier) * (1 + 30 * G.BULK["limb"]) * 1.12
    square_boss(elbow, MOVE(*L(p + n * (rx + 0.011 + G.BULK["limb"] * 1.4))) @ turn, size, steel, trim, m["stud"] if tier >= 2 else None)
    out.append(P(both(elbow), "arm"))
    return out


# ------------------------------------------------------------------------------------------------ the helmet

def beard_guard(ctx, m, tier, helm):
    """The beard guard (Q293): a plate over the chin and the jaw hung from the helmet's brow band on two flat cheek
    bars, its outline stepping in like a stair as it falls over the gorget, jutting forward as a beard does; braids
    down it and rings round its foot in the band's metal; the mark's stones from epic; runes at legendary."""
    from arm13 import Head
    head = Head(ctx)
    box = head.box
    h = box["z1"] - box["z0"]
    cy = head.cy
    z0 = box["z0"]
    brow = z0 + h * 0.70 - 0.010
    g = 0.0235 + dw13.HELM_OUT
    im = IM("dwr.beard")
    steel, band = m["steel"], m["band"]

    def at(r, degrees, z):
        t = math.radians(degrees)
        return Vector((r * math.sin(t), cy - r * math.cos(t), z))
    z_top = z0 + 0.24 * h
    z_bot = z0 - 0.104
    # the outline's steps: (from this height down, half the span in degrees)
    stair = [(z_top, 72.0), (z0 + 0.012, 50.0), (z0 - 0.030, 32.0), (z0 - 0.066, 17.0)]

    def span(z):
        out = stair[0][1]
        for zs, a in stair:
            if z <= zs + 1e-9:
                out = a
        return out
    # over the jaw it follows the face; below the chin it falls straight (never in under it), a little forward:
    # per height (top down, 2 mm apart) each angle's distance, the running maximum smoothed to the row's convex outline
    from mathutils.geometry import convex_hull_2d
    best = {}
    table = {}
    zz = z_top + 0.010
    while zz >= z_bot - 0.004:
        for a in range(-90, 91, 2):
            best[a] = max(best.get(a, 0.0), head.radius(zz, float(a)))
        pts = [(best[a] * math.sin(math.radians(a)), -best[a] * math.cos(math.radians(a))) for a in range(-90, 91, 2)] + [(0.0, 0.0)]
        hull = [Vector(pts[i]) for i in convex_hull_2d(pts)]
        for a in range(-90, 91, 2):
            d = Vector((math.sin(math.radians(a)), -math.cos(math.radians(a))))
            far = best[a]
            for q0, q1 in zip(hull, hull[1:] + hull[:1]):
                e = q1 - q0
                den = d.x * e.y - d.y * e.x
                if abs(den) < 1e-12:
                    continue
                t = (q0.x * e.y - q0.y * e.x) / den
                u = (q0.x * d.y - q0.y * d.x) / den
                if t > 0 and -1e-9 <= u <= 1 + 1e-9:
                    far = max(far, t)
            best[a] = far
        table[round(zz, 3)] = dict(best)
        zz -= 0.002
    keys = sorted(table)

    def radius(z, a):
        row = table[min(keys, key=lambda k: abs(k - z))]
        a0 = int(math.floor(a / 2.0)) * 2
        w = (a - a0) / 2.0
        return row[a0] + (row.get(a0 + 2, row[a0]) - row[a0]) * w

    def panel_of(z):
        """The step showing at a height (the upper where two overlap)."""
        for i in range(len(stair)):
            low = stair[i + 1][0] if i + 1 < len(stair) else z_bot
            if z >= low - 1e-9:
                return i
        return len(stair) - 1

    def surface(z, a, i, out=0.0):
        jut = 0.022 * smoothstep(z0 + 0.010, z_bot, z)
        return at(radius(z, a) + g + 0.0030 + jut * math.cos(math.radians(a)) ** 2 - 0.0024 * i + out, a, z)

    def inward(p):
        return -(Vector((p.x, p.y - cy, 0.0)).normalized()) * 0.0040
    cols = 25
    # a lame per step, each narrower and a little behind the one above, its top under that one's foot
    for i, (top, half) in enumerate(stair):
        low = stair[i + 1][0] if i + 1 < len(stair) else z_bot
        top = top + (0.007 if i else 0.0)
        n = max(4, int((top - low) / 0.004) + 1)
        grid = [[surface(top + (low - top) * r / (n - 1), half * (-1.0 + 2.0 * k / (cols - 1)), i) for k in range(cols)] for r in range(n)]
        ct13.sheet(im, grid, inward, steel)
        K.tube(im, [r[0] for r in grid], 0.0030, seg=6, mat=band, caps=True)
        K.tube(im, [r[-1] for r in grid], 0.0030, seg=6, mat=band, caps=True)
        K.tube(im, grid[-1], 0.0034, seg=6, mat=band, caps=True)
        if i == 0:
            K.tube(im, grid[0], 0.0034, seg=6, mat=band, caps=True)

    def on(u, z, out=0.0020):
        """A point on the guard's face: u across (-1..1 of the showing step's span), at a height."""
        i = panel_of(z)
        return surface(z, u * stair[i][1], i, out)

    # braids: grooves raised down it, each to the step that narrows past it, a ring round each foot
    # strands: lines down it drawing together toward its tip, as a beard's do (each a share of its row's width)
    def on_angle(a, z, out):
        i = panel_of(z)
        return surface(z, a, i, out)
    for u in (-1.0, -0.5, 0.0, 0.5, 1.0):
        line = []
        for j in range(60):
            z = z_top - 0.026 + (z_bot + 0.010 - (z_top - 0.026)) * j / 59
            a = u * (44.0 - 34.0 * smoothstep(z_top - 0.026, z_bot, z))
            if abs(a) > span(z) - 4.0:
                break
            line.append(on_angle(a, z, 0.0018))
        if len(line) >= 3:
            K.tube(im, line, 0.0017, seg=6, mat=band, caps=True)
    # rings round the tip: a braid's
    for dz in (0.016, 0.030):
        ring = [on(u, z_bot + dz, 0.0026) for u in [j / 8 - 1.0 for j in range(17)]]
        K.tube(im, ring, 0.0036, seg=6, mat="dw.gold" if tier >= 2 else band, caps=True)
    # the mustache: a ridge across its top, stepped down to the sides
    stache = [on(u, z_top - 0.010 - 0.010 * abs(u) ** 1.5, 0.0022) for u in [j / 12 - 1.0 for j in range(25)]]
    K.tube(im, stache, 0.0040, seg=8, mat=band, caps=True, flat=0.5)
    if tier >= 3:
        K.gem(im, on(0.0, z0 - 0.030, 0.0030), 0.0070, facets=6, mat=m["gem"], back=False, axis_matrix=ROT("X", 90))
    if tier >= 4:
        for j, u in enumerate((-0.55, 0.55)):
            q = on(u, z0 + 0.010, 0.0024)
            o = Vector((q.x, q.y - cy, 0.0)).normalized()
            s_ = Vector((0.0, 0.0, 1.0)).cross(o).normalized()
            rune_tubes(im, glyph_lines(9 + j, lambda x, y, q=q, o=o, s_=s_: q + o * 0.0010 + s_ * x + Vector((0, 0, 1)) * y, 0.018),
                       rune_material(tier), radius=0.0011)
    # the cheek bars: flat straps from the brow band down to the guard's top corners
    for side in (1, -1):
        bar = []
        n = 9
        for i in range(n):
            z = brow - 0.004 + (z_top - 0.010 - (brow - 0.004)) * i / (n - 1)
            row = []
            for da in (-7.0, 7.0):
                a = side * (stair[0][1] - 6.0) + da
                r = max(head.radius(z, a), head.radius(min(z + 0.03, brow), a))
                row.append(at(r + g + 0.0050, a, z))
            bar.append(row)
        ct13.sheet(im, bar, inward, steel)
        for col in (0, 1):
            K.tube(im, [r[col] for r in bar], 0.0022, seg=6, mat=band, caps=True)
        for i in (1, n - 2):
            q = (bar[i][0] + bar[i][1]) / 2
            K.bead(im, q + Vector((q.x, q.y - cy, 0.0)).normalized() * 0.0030, 0.0034, m["stud"] if tier else steel, seg=8)
    helm["im"].merge(im)
    return helm


def bearded_helm(ctx, m, tier):
    return beard_guard(ctx, m, tier, dw13.horned_helm(ctx, m, tier))


# ------------------------------------------------------------------------------------------------ the types

def full_plate(ctx, tier):
    m = materials(tier)
    rt13.AVENTAIL_OUT = BULK_PLATE["trunk"]
    out = rt13.plate_linings(ctx, m)
    with bulky(m, square=0.0, limb_square=0.0), boxed():
        plates = IM("rt.cuirass")
        with tucked13.tucked():          # (Q343: the lames' hidden top rolls left off)
            rt13.cuirass(m, tier, plates)
        out.append(P(plates, "trunk"))
        out += [p for p in rt13.arms_and_legs(m, tier) if p["im"].name not in ("rt.spaulder", "rt.tasset")]
        if tier >= 1:
            out += square_cops(m, tier)
        out.append(dw13.cuffs(m, tier))
        out += stepped_pauldrons(m, tier)
        out.append(dw13.chevrons(m, tier))
        out.append(dw13.plate_rivets(m, tier))
        if tier >= 2:
            out.append(dw13.breast_mark(m, tier))
        with G.bulk(roll=0.0, rivet=0.0):
            out.append(dw13.belt(m, tier, 0.968, 1.004, 0.0190))
    out += gauntlets(ctx, m["steel"], grow=0.0100)
    out += sabatons(ctx, m["steel"], grow=0.0120, top=0.135)
    out += rt13.mail_skirt(m["steel"], 0.905, 0.560, 0.0260, 16, 0.12, name="dw.mail-skirt", seat=True)
    out += dw13.skirt_studs(m, 0.905, 0.560, 0.0260, 0.12)
    out.append(rt13.coif(ctx, m, tier, m["steel"], cape=False))
    out.append(bearded_helm(ctx, m, tier))
    return out


def chainmail(ctx, tier):
    """dw13's mail over the quilted coat (the coif alone, Q66), with the leather guards in steps (eight-sided)."""
    m = materials(tier)
    out = []
    with G.bulk(**BULK_MAIL):
        out += [p for p in dw13.own_hands_and_feet(dw13.without_roundtable(rt13.chainmail(ctx, tier)))
                if "obj" in p or p["im"].name not in ("rt.knee-wing", "rt.elbow-wing")]
        if tier >= 1:
            out += square_cops(m, tier)
        out += dw13.padded_coat(m, tier, 0.545, 0.970)
        out += rt13.mail_skirt(m["steel"], 0.905, 0.580, 0.0110, 15, 0.12, name="dw.mail-skirt", seat=True)
        out += dw13.skirt_studs(m, 0.905, 0.580, 0.0110, 0.12)
        with G.bulk(rivet=0.0032, rivet_mat=m["stud"], rivet_every=3), boxed():
            out.append(dw13.leather_guards(m, tier))
        out.append(dw13.belt(m, tier, 0.950, 0.990, lambda d: 0.0175 + 0.038 * G.front(d, 1.2), hull=True))
        if tier >= 2:
            plaque = IM("dw.plaque")
            plaque.merge(dwarven_mark(m, 0.090, tier), G.chest(1.205, 0.0150, out=0.002))
            out.append(P(plaque, "trunk"))
    out += gauntlets(ctx, m["wrap"], grow=0.0070)
    out += sabatons(ctx, m["wrap"], grow=0.0090, top=0.160)
    return out


def splint_mail(ctx, tier):
    m = materials(tier)
    rt13.AVENTAIL_OUT = BULK_PLATE["trunk"]
    out = []
    with bulky(m, square=0.0, limb_square=0.0), boxed():
        parts = dw13.own_hands_and_feet(dw13.without_roundtable(rt13.splint_mail(ctx, tier)))
        out += [p for p in parts if "obj" in p or p["im"].name not in ("rt.spaulder", "rt.cuff", "rt.knee-wing", "rt.elbow-wing")]
        if tier >= 1:
            out += square_cops(m, tier)
        out.append(dw13.cuffs(m, tier, liner=True))
        out += stepped_pauldrons(m, tier)
        with G.bulk(roll=0.0, rivet=0.0):
            out.append(dw13.belt(m, tier, 0.950, 0.990, lambda d: 0.0185 + 0.038 * G.front(d, 1.2), hull=True))
        if tier >= 2:
            plaque = IM("dw.plaque")
            plaque.merge(dwarven_mark(m, 0.080, tier), G.chest(1.215, 0.0175, out=0.003))
            out.append(P(plaque, "trunk"))
    out += gauntlets(ctx, m["steel"], grow=0.0100)
    out += sabatons(ctx, m["steel"], grow=0.0120, top=0.135)
    out.append(rt13.coif(ctx, m, tier, m["steel"], cape=False))
    out.append(bearded_helm(ctx, m, tier))
    return out


TYPES = {"full-plate": full_plate, "chainmail": chainmail, "splint-mail": splint_mail}


def outfit(kind, tier, ctx):
    out = []
    for one in kind.split("+"):
        if one in TYPES:
            out += TYPES[one](ctx, tier)
        else:
            import sh13
            out += [{"im": im, "rule": "bone:forearm.L", "sharp": 34.0, "socket": "socket.shield.L"} for im in sh13.SHIELDS[one](tier, maker=MAKER)]
    return out
