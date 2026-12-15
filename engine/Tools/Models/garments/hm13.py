# hm13.py: Hellmade's armour (GM3 step 13, the manager's scratch). The user's answers (2026-12-13): Q123 infernal
# ornate (devilish shapes: swept-back horned pauldrons, curling points, flame-shaped edges, still gold-trimmed); Q124 the
# ladder as its weapons (common the flawless bare plate; uncommon gold bands and wire edging; rare gold scrolls and the
# ruby in its lozenge on the breast and the brow; epic horns of black horn, rows of gold lozenges and more rubies;
# legendary gold flames with glowing hearts); Q125 a pleated crimson skirt from the waist to above the knee, gold-edged,
# from rare (on the cloth springs); Q126 a smooth rounded helm whose brow band carries a ring of slender gold-tipped
# spikes, a coronet. "Ornament without a single flaw": everything symmetric, drawn with a ruler and a compass.
# Built on Roundtable's approved pieces (Q68) in Hellmade's materials (the forge's STYLE: gold, a ruby, oxblood leather,
# the crimson ground, black horn, the flames' light), Roundtable's own left out.
import math

from mathutils import Vector

import body
import ct13
import fitkit as G
import forge as F
import itemkit as K
import rt13
from arm13 import P, gauntlets, sabatons
from fitkit import L, arm, arm_at, both, chest, front, leg, plate, trunk
from itemkit import IM, MOVE, ROT, smoothstep

MAKER = "hellmade"
LADDER = list(rt13.LADDER)
rt13.MAKER = MAKER          # Roundtable's builders make their pieces in this maker's materials
rt13.LADDER = LADDER
K.material("hm.skirt", "#931f3b", "#4f0c20", band=0.30)        # crimson toward wine (the Church's cape is a warmer blood red)
K.material("hm.skirt-fold", "#651329", "#370816", band=0.30)    # the pleats' returns


def materials(tier):
    m = rt13.materials(tier)
    plates = m["plates"]
    m["trim"] = m["steel"] if tier == 0 else m["gold"]      # the wire edging: gold from uncommon (Q124)
    m["horn"] = plates.m("accent")                          # black horn
    m["glow"] = plates.m("rune")                            # the flames' hearts
    m["leather"] = plates.m("wrap")                         # oxblood
    return m


# ------------------------------------------------------------------------------------------------ small kit

PEAK = 0.60


def tongue(x, n):
    """Flame tongues across 0..1: n equal tongues leaning one way (each rising slowly on one side, curving in, falling
    fast on the other), a small lick low on the rising side; 0..1."""
    f = min(max(x, 0.0), 1.0) * n
    i = int(min(math.floor(f), n - 1))
    u = f - i
    if u < PEAK:
        h = (u / PEAK) ** 2.2
        h = max(h, 0.30 * max(1 - abs(u - 0.26) / 0.12, 0.0) ** 1.4)
    else:
        h = ((1 - u) / (1 - PEAK)) ** 1.3
    return h


def ramp(t, wide):
    """How much of a plate's flame-cut edge a row of it carries: none in its upper part, all of it in the rim band."""
    return smoothstep(0.30, 1.0 - wide, t)


def hearts(im, edge_at, drop, n, rim, mat, extra=0.0012, cols=9, rows=5):
    """The glowing hearts inside a flame-cut edge's tongues (legendary): in each tongue, above its rim band, a smaller
    tongue hanging from near the edge's line. edge_at(lift, extra, at) -> ([point], centre): the edge's point at a share
    across, moved up its piece by lift(share) (negative: down)."""
    for i in range(n):
        xs = [(i + PEAK * 0.62 + (0.82 - PEAK * 0.62) * c / (cols - 1)) / n for c in range(cols)]
        top = -0.10 * drop
        bottoms = [min(-drop * tongue(x, n) + rim + 0.0030, top - 0.0016) for x in xs]
        grid = []
        for j in range(rows):
            s = j / (rows - 1)
            grid.append(im.add([edge_at(lambda u, b=b, s=s: top + (b - top) * s, extra, x)[0][0] for x, b in zip(xs, bottoms)]))
        for a, b in zip(grid, grid[1:]):
            im.bridge(a, b, mat, closed=False)


def lozenge(wide, tall):
    return [(wide / 2, 0.0), (0.0, tall / 2), (-wide / 2, 0.0), (0.0, -tall / 2)]


def ruby_lozenge(m, wide, tall, name="hm.lozenge", stone=True):
    """The ruby in its upright gold lozenge, flat in XZ, its face toward -Y, its back at y 0."""
    im = IM(name)
    F.plate_xz(im, lozenge(wide, tall), 0.0034, 0.0009, m["gold"], y=-0.0017)
    if stone:
        K.gem(im, (0.0, -0.0036, 0.0), min(wide, tall) * 0.30, facets=8, mat=m["gem"], back=False, axis_matrix=ROT("X", 90))
    return im


def spiral(centre, radius, turns, start, way=1, tight=0.32, n=None):
    """A scroll's points (x, z): from `radius` at the angle `start` (degrees), winding `way` for `turns`, drawn in."""
    n = n or max(8, round(turns * 24))
    out = []
    for i in range(n + 1):
        t = i / n
        r = radius * (1 - (1 - tight) * t)
        a = math.radians(start) + way * 2 * math.pi * turns * t
        out.append((centre[0] + r * math.cos(a), centre[1] + r * math.sin(a)))
    return out


def flame_outline(tall, wide, n=12, lean=0.0):
    """A gold flame's outline (x across, z up) from its foot on z 0: a tongue that swells and is drawn to a point, its
    sides waved once; `lean` bends its tip over (a share of its height; 0 stands straight, as Hellmade's flames do)."""
    left, right = [], []
    for i in range(n):
        t = i / n
        w = wide / 2 * (0.72 + 0.48 * math.sin(math.pi * min(t / 0.5, 1.0))) * (1 - t ** 1.6)
        w *= 1 + 0.10 * math.sin(2 * math.pi * t * 1.5)
        c = lean * tall * t ** 2.2
        left.append((c - w, tall * t))
        right.append((c + w, tall * t))
    return right + [(lean * tall, tall)] + list(reversed(left))


def gold_flame(m, tall, wide, name="hm.flame"):
    """A gold flame with its glowing heart, flat in XZ facing -Y (its back at y 0), its foot at z 0."""
    im = IM(name)
    F.plate_xz(im, flame_outline(tall, wide), 0.0030, 0.0008, m["gold"], y=-0.0015)
    F.plate_xz(im, flame_outline(tall * 0.56, wide * 0.44), 0.0012, 0.0003, m["glow"], at=(0.0, tall * 0.08), y=-0.0036)
    return im


def horn_tube(im, spine, r0, mat, r1=0.0006, seg=12):
    """A horn along a spine of points, tapering from r0 to a point."""
    rings = []
    n = len(spine)
    for i, p in enumerate(spine):
        a = spine[max(i - 1, 0)]
        b = spine[min(i + 1, n - 1)]
        t = (Vector(b) - Vector(a)).normalized()
        side = t.cross(Vector((0.0, 0.0, 1.0)))
        if side.length < 1e-4:
            side = t.cross(Vector((1.0, 0.0, 0.0)))
        side.normalize()
        up = side.cross(t).normalized()
        r = r1 + (r0 - r1) * (1 - i / (n - 1)) ** 0.85
        rings.append([Vector(p) + (side * math.cos(2 * math.pi * k / seg) + up * math.sin(2 * math.pi * k / seg)) * r for k in range(seg)])
    made = [im.add(r) for r in rings]
    for a, b in zip(made, made[1:]):
        im.bridge(a, b, mat)
    im.cap(list(reversed(made[0])), mat)
    im.fan(made[-1], tuple(Vector(spine[-1]) + (Vector(spine[-1]) - Vector(spine[-2])).normalized() * r1 * 2), mat)


def _cubic(p0, p1, p2, p3, n=12):
    out = []
    for i in range(n + 1):
        t = i / n
        out.append(tuple((1 - t) ** 3 * a + 3 * (1 - t) ** 2 * t * b + 3 * (1 - t) * t * t * c + t ** 3 * d for a, b, c, d in zip(p0, p1, p2, p3)))
    return out


# ------------------------------------------------------------------------------------------------ the shoulders

HORN_H, HORN_PEAK = 0.135, 0.84


def fin_height(v):
    """The pauldron's horned fin along its run (v 0 at the front, 1 at the back): low in front, rising to a point near
    the back, falling steeply behind it."""
    if v <= HORN_PEAK:
        return 0.003 + (HORN_H - 0.003) * (v / HORN_PEAK) ** 2.4
    return 0.003 + (HORN_H - 0.003) * ((1 - v) / (1 - HORN_PEAK)) ** 0.5


def pauldrons(m, tier):
    """Swept-back horned pauldrons: a high round cop whose inner edge stands up as a fin that rises toward the back to a
    point swept back and out (a horn); three lames below, their lower edges cut as tongues of flame. From uncommon gold
    rims; rare a gold scroll on the cop; epic a black horn rising from the fin's point; legendary the tongues' hearts
    alight."""
    out = []
    steel, trim = m["steel"], m["trim"]
    shoulder = IM("hm.pauldron")
    p, tangent, n, b = arm_at(0.09)
    big = (body.ARM_RADII(0.10)[0] / 0.046) ** 0.5
    radius, tall = 0.106 * big, 0.084 * big
    centre = L(p) + Vector((0.010, 0.0, -0.012))
    lay = MOVE(*centre) @ ROT("Y", 27)
    outer = [(radius * math.sin(math.radians(a)), tall * math.cos(math.radians(a))) for a in range(0, 96, 6)]
    outer[0] = (0.0, tall)
    inner = [(max(radius * math.sin(math.radians(a)) - 0.0042, 0.0), tall * math.cos(math.radians(a)) - 0.0042) for a in range(90, -1, -6)]
    inner[-1] = (0.0, tall - 0.0042)
    K.lathe(shoulder, outer + inner, seg=56, mat=steel, axis_matrix=lay)
    K.torus(shoulder, radius, 0.0036, trim, seg=56, around=8, matrix=lay)
    # the horn: rising from the cop's top a little behind its crown, sweeping back and out, its tip turning up;
    # steel, black horn from epic, a gold ring at its foot from uncommon
    rot = ROT("Y", 27)
    th = math.radians(18.0)
    foot = lay @ Vector((0.0, radius * math.sin(th) * 0.96, tall * math.cos(th) * 0.96))
    nrm = (rot @ Vector((0.0, math.sin(th) / radius, math.cos(th) / tall))).normalized()
    up = Vector((0.0, 0.0, 1.0))
    back = Vector((0.0, 1.0, 0.0))
    out_ = rot @ Vector((1.0, 0.0, 0.0))
    reach = HORN_H * big
    spine = _cubic(tuple(foot - nrm * 0.006), tuple(foot + nrm * reach * 0.42 + out_ * reach * 0.10),
                   tuple(foot + nrm * reach * 0.55 + back * reach * 0.62 + out_ * reach * 0.16),
                   tuple(foot + up * reach * 0.82 + back * reach * 0.92 + out_ * reach * 0.12), 22)
    horn_tube(shoulder, spine, 0.0175 * big, m["horn"] if tier >= 3 else steel, seg=16)
    if tier >= 1:
        ring_at = Vector(spine[3])
        way = (Vector(spine[4]) - Vector(spine[2])).normalized()
        K.torus(shoulder, 0.0160 * big, 0.0028, m["gold"], seg=24, around=8,
                matrix=MOVE(*ring_at) @ way.to_track_quat("Z", "Y").to_matrix().to_4x4())
    if tier >= 2:
        # the royal filigree on the cop (Q131): a rosette on its outer face and vines from it
        import hmroyal13
        hmroyal13.cop_filigree(shoulder, lay, radius, tall, m, tier)
    out.append(P(both(shoulder), "mix:shoulder.{s}=0.15,upper_arm.{s}=0.85"))
    lames = IM("hm.spaulder")
    drop, tongues, wide = 0.026, 7, 0.20
    for i in range(3):
        s0 = 0.150 + 0.058 * i
        g = 0.0255 - 0.0040 * i

        def lame(t, e, s0=s0, g=g):
            return arm(s0 + 0.074 * t, g + 0.0030 * t + e, arc=(-122, 122), count=141,
                       lift=lambda d: -drop * ramp(t, wide) * tongue((d + 122) / 244, tongues))
        plate(lames, lame, 12, steel, trim, ("end",), closed=False, wide=wide)
        rim = 0.074 * wide * 0.58 * 1.0
        if tier >= 4:
            def edge(lift, extra, at=None, s0=s0, g=g):
                d = -122 + 244 * at
                return arm(s0 + 0.074, g + 0.0030 + extra, arc=(d, d), count=1, lift=lambda dd: lift(at))
            hearts(lames, edge, drop, tongues, rim, m["glow"])
    out.append(P(both(lames), "arm"))
    return out


# ------------------------------------------------------------------------------------------------ the wings

def wing(m, tier, tall, wide, name):
    """A flame-shaped wing plate (flat in XZ, facing -Y, its back at y 0, its foot at z 0): steel with its rim (gold from
    uncommon); at legendary gold, its heart alight (a gold flame)."""
    im = IM(name)
    outline = flame_outline(tall, wide * 0.80, lean=0.30)
    body_mat = m["gold"] if tier >= 4 else m["steel"]
    F.plate_xz(im, outline, 0.0036, 0.0010, body_mat, y=-0.0018)
    if tier >= 1 and tier < 4:
        K.tube(im, [(x, -0.0038, z) for x, z in outline] + [(outline[0][0], -0.0038, outline[0][1])], 0.0016, seg=6, mat=m["trim"], flat=0.6)
    if tier >= 4:
        F.plate_xz(im, flame_outline(tall * 0.56, wide * 0.36, lean=0.30), 0.0012, 0.0003, m["glow"], at=(0.0, tall * 0.10), y=-0.0042)
    return im


def wings(m, tier):
    """Flame wings on the outer side of each couter (pointing up the arm) and each poleyn (pointing up the thigh), the
    curling points of the limbs."""
    from mathutils import Matrix
    out = []
    p, tangent, n, b = arm_at(0.548)
    rx, ry = body.ARM_RADII(0.548)
    foot = L(p + n * (rx + 0.0150))
    up = -tangent
    across = up.cross(n).normalized()
    lay = Matrix((across, -n, up)).transposed().to_4x4()
    if lay.determinant() < 0:
        lay = Matrix((-across, -n, up)).transposed().to_4x4()
    lay = MOVE(*foot) @ lay @ MOVE(0.0, 0.0, -0.012)
    elbow = IM("hm.elbow-wing")
    elbow.merge(wing(m, tier, 0.058, 0.034, "hm.elbow-wing"), lay)
    out.append(P(both(elbow), "arm"))
    z = 0.474
    rx, ry = body.LEG_RADII(z)
    c = G.leg_at(z)
    foot = L(Vector((c.x + rx + 0.0150, c.y, z)))
    lay = MOVE(*foot) @ Matrix(((0.0, 1.0, 0.0), (-1.0, 0.0, 0.0), (0.0, 0.0, 1.0))).transposed().to_4x4()
    knee = IM("hm.knee-wing")
    knee.merge(wing(m, tier, 0.066, 0.040, "hm.knee-wing"), lay)
    out.append(P(both(knee), "leg"))
    return out


# ------------------------------------------------------------------------------------------------ the hips

TASSETS = ((0.892, 0.812, 0.0270), (0.830, 0.750, 0.0300), (0.768, 0.690, 0.0330))


def tassets(m, tier):
    """Three lames over each thigh's front, their lower edges cut as tongues of flame; gold rims from uncommon (under the
    skirt from rare)."""
    im = IM("hm.tasset")
    arc = (-128.0, -14.0)
    drop, tongues, wide = 0.026, 5, 0.18
    for z0, z1, g0 in TASSETS:
        def lame(t, e, z0=z0, z1=z1, g0=g0):
            return leg(z0 + (z1 - z0) * t, g0 + 0.0060 * t + e, arc=arc, count=101,
                       lift=lambda d: -drop * ramp(t, wide) * tongue((d - arc[0]) / (arc[1] - arc[0]), tongues))
        plate(im, lame, 12, m["steel"], m["trim"], ("end",), closed=False, wide=wide)
    return P(both(im), "leg")


# ------------------------------------------------------------------------------------------------ the chest

WAVE_Z, WAVE_X, WAVE_A = 1.150, 0.098, 0.0075


def chest_work(m, tier):
    """The old game's armour overlay (FA 618): a wavy gold line across the chest from uncommon; from rare its ends curl
    into scrolls and the ruby sits in its lozenge in the middle; epic a row of small lozenges with rubies down the middle
    below it; legendary a gold flame rising over the ruby, its heart alight."""
    out = []
    if tier < 1:
        return out
    im = IM("hm.chest-wave")
    path = []
    for i in range(61):
        x = -WAVE_X + 2 * WAVE_X * i / 60
        path.append((x, WAVE_Z - WAVE_A * math.cos(math.pi * x / (WAVE_X / 3))))
    if tier >= 2:
        r = 0.0120
        right = spiral((WAVE_X, WAVE_Z + WAVE_A + r), r, 0.85, -90.0, way=1, tight=0.30)
        left = [(-x, z) for x, z in right]
        path = list(reversed(left[1:])) + path + right[1:]
    runs = [path] if tier < 2 else [[q for q in path if q[0] < -0.017], [q for q in path if q[0] > 0.017]]
    for run in runs:
        K.tube(im, [ct13.on_breast(x, z, 0.0026) for x, z in run], 0.0026, seg=8, mat=m["gold"], flat=0.50)
    if tier >= 2:
        for x, z in (path[0], path[-1]):
            K.bead(im, ct13.on_breast(x, z, 0.0030), 0.0036, m["gold"], seg=10)
    out.append(P(im, "trunk", 30.0))

    def onto(zc):
        def breast(x, z):
            p = ct13.on_breast(x, zc + z, 0.0008)
            q = ct13.on_breast(x, zc + z, 0.0108)
            return p, (q - p).normalized()
        return breast
    if tier >= 2:
        out.append(P(ct13.wrapped(ruby_lozenge(m, 0.034, 0.046, "hm.breast-ruby"), onto(WAVE_Z - WAVE_A + 0.004)), "trunk", 30.0))
    if tier >= 3:
        for j, x in enumerate((-2 * WAVE_X / 3, -WAVE_X / 3, WAVE_X / 3, 2 * WAVE_X / 3)):
            zc = WAVE_Z - WAVE_A * math.cos(math.pi * x / (WAVE_X / 3)) - 0.016
            flat = ruby_lozenge(m, 0.0120, 0.0160, f"hm.chest-lozenge-{j}")
            def at_x(px, pz, x=x, zc=zc):
                p = ct13.on_breast(x + px, zc + pz, 0.0008)
                q = ct13.on_breast(x + px, zc + pz, 0.0108)
                return p, (q - p).normalized()
            out.append(P(ct13.wrapped(flat, at_x), "trunk", 30.0))
    if tier >= 4:
        out.append(P(ct13.wrapped(gold_flame(m, 0.056, 0.030, "hm.breast-flame"), onto(WAVE_Z - WAVE_A + 0.030)), "trunk", 30.0))
    return out


# ------------------------------------------------------------------------------------------------ the helm

def helm(ctx, m, tier):
    """The crowned helm (Q126, Q131): a high round skull, sides down over the ears to the jaw, the back flaring over the
    nape, open in front; a crown all round above the brow (its circlet, eight flame-shaped points, pearls between, a
    setting at each point's foot), steel at common and gold from uncommon; rims gold from uncommon; rare rubies in the
    settings and the great ruby in its lozenge on the brow; epic small ruby lozenges round the circlet and two black
    horns rising from the temples; legendary the points' hearts alight."""
    from arm13 import Head
    head = Head(ctx)
    box = head.box
    h = box["z1"] - box["z0"]
    brow = box["z0"] + h * 0.70 - 0.008
    jaw = box["z0"] + h * 0.15
    g = 0.0235
    top = box["z1"] + 0.048
    cy = head.cy
    steel, trim = m["steel"], m["trim"]
    im = IM("hm.helm")
    count = 64

    def radius_at(z, d):
        return max(head.radius(z, d), 0.0)

    def at(r, d, z, c=cy):
        t = math.radians(d)
        return Vector((r * math.sin(t), c - r * math.cos(t), z))
    base = [radius_at(brow, 360.0 * k / count) + g for k in range(count)]
    # smooth the brow ring a little (the ears' bumps), keeping it clear of the head
    base = [max(base[k], 0.5 * (base[k - 1] + base[(k + 1) % count])) for k in range(count)]

    zc = brow - 0.060
    hz = top - zc

    def back_shift(u):
        return 0.0

    def ell(z):
        return math.sqrt(max(1 - ((z - zc) / hz) ** 2, 0.0))
    # each column's ellipse: through the brow ring, and wide enough to clear the head (and the coif) by 15 mm above it
    wide = []
    for k in range(count):
        d = 360.0 * k / count
        need = base[k] / ell(brow)
        for i in range(1, 24):
            z = brow + (box["z1"] - 0.004 - brow) * i / 23
            need = max(need, (radius_at(z, d) + 0.015) / max(ell(z), 0.05))
        wide.append(need)
    for _ in range(3):
        wide = [max(wide[k], 0.25 * wide[k - 1] + 0.5 * wide[k] + 0.25 * wide[(k + 1) % count]) for k in range(count)]

    def dome_r(k, z):
        return wide[k % count] * ell(max(z, brow))
    import os
    if os.environ.get("HM_DEBUG"):
        print("HMDBG brow", round(brow, 4), "z0", round(box["z0"], 4), "z1", round(box["z1"], 4), "top", round(top, 4), "zc", round(zc, 4))
        print("HMDBG wide", [round(w, 3) for w in wide[::8]], "base", [round(b, 3) for b in base[::8]])
        for i in range(0, 13):
            z = brow + (box["z1"] - brow) * i / 12
            print("HMDBG z", round(z, 4), [round(radius_at(z, d), 3) for d in (0, 45, 90, 135, 180)], "dome", [round(dome_r(k, z), 3) for k in (0, 8, 16, 24, 32)])
    rows = 26
    rings = []
    for j in range(rows):
        s = math.sin(0.5 * math.pi * j / (rows - 1)) * 0.996
        z = brow + (top - brow) * s
        c = cy + back_shift(s)
        rings.append([at(dome_r(k, z), 360.0 * k / count, z, c) for k in range(count)])
    made = [im.add(r) for r in rings]
    for a, b in zip(made, made[1:]):
        im.bridge(a, b, steel)
    apex = Vector((0.0, cy + back_shift(1.0), top))
    im.fan(made[-1], tuple(apex), steel)
    # the sides and the back: from the brow down, open in front between ±A
    A = 360.0 * 11 / count
    fk = int(round(A / 360 * count))
    edge = [made[0][k % count] for k in range(-fk, fk + 1)]
    lip = im.add([Vector((rings[0][k % count].x * 0.95, cy + (rings[0][k % count].y - cy) * 0.95, rings[0][k % count].z)) for k in range(-fk, fk + 1)])
    im.bridge(lip, edge, steel, closed=False)
    ks = list(range(fk, count - fk + 1))
    cols = len(ks)

    def low(d):
        dd = d if d <= 180.0 else 360.0 - d
        corner = 0.020 * (1 - smoothstep(A, A + 30.0, dd)) ** 1.5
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
            ball = dome_r(ks[k], brow) * math.sqrt(max(1 - ((brow - z) / 0.21) ** 2, 0.0))
            r = max(radius_at(z, d) + 0.017, ball) + flare(d, t)
            if j == 0:
                r = dome_r(ks[k], brow)
            radial[j][k] = r
        if j:
            raw = radial[j][:]
            radial[j] = [max(raw[k], 0.25 * raw[max(k - 1, 0)] + 0.5 * raw[k] + 0.25 * raw[min(k + 1, cols - 1)]) for k in range(cols)]
        for k in range(cols):
            d = A + (360.0 - 2 * A) * k / (cols - 1)
            row.append(at(radial[j][k], d, brow - (brow - low(d)) * t))
        grid.append(row)

    def inward(p):
        return -(Vector((p.x, p.y - cy, 0.0)).normalized()) * 0.0038
    top_rows = [[made[0][k % count] for k in ks]] + [im.add(row) for row in grid[1:]]
    under = [im.add([p + inward(p) for p in row]) for row in grid]
    for a, b in zip(top_rows, top_rows[1:]):
        im.bridge(a, b, steel, closed=False)
    for a, b in zip(under, under[1:]):
        im.bridge(b, a, steel, closed=False)
    im.bridge(top_rows[-1], under[-1], steel, closed=False)
    for k in (0, -1):
        im.bridge([r[k] for r in top_rows], [r[k] for r in under], steel, closed=False)
    face = [r[-1] for r in reversed(grid)]
    face += [at(dome_r(k % count, brow) + 0.0006, 360.0 * k / count, brow) for k in range(-fk, fk + 1)]
    face += [r[0] for r in grid]
    K.tube(im, face, 0.0036, seg=8, mat=trim, flat=0.60)
    K.tube(im, grid[-1], 0.0038, seg=8, mat=trim, flat=0.60)
    # the crown (Q131): a broad circlet all round just above the face's rim, rolled at both edges, with eight tall
    # flame-shaped points (tallest at the front) and a pearl between each two; a setting at each point's foot, its boss
    # plain below rare and a ruby from rare (the front's the great ruby in its lozenge); steel at common, gold from
    # uncommon (Q132: the crown's form at every rarity)
    band_mat = steel if tier == 0 else m["gold"]
    z0, z1 = brow + 0.0040, brow + 0.0300
    out_band = 0.0050
    band_rings = []
    for j in range(5):
        z = z0 + (z1 - z0) * j / 4
        band_rings.append(([at(dome_r(k, z) + out_band, 360.0 * k / count, z, cy + back_shift((z - brow) / (top - brow))) for k in range(count)],
                           Vector((0.0, cy, z))))
    G.shell(im, band_rings, 0.0032, band_mat)

    def band_point(d, z, out=0.0):
        kf = d / 360.0 * count
        k0 = int(math.floor(kf))
        f = kf - k0
        r = dome_r(k0 % count, z) * (1 - f) + dome_r((k0 + 1) % count, z) * f + out_band + out
        return at(r, d, z, cy + back_shift((z - brow) / (top - brow)))
    for z in (z0, z1):
        ring = [band_point(360.0 * k / 96, z, 0.0012) for k in range(96)]
        K.tube(im, ring + ring[:1], 0.0026, seg=8, mat=band_mat, caps=False)
    zb = (z0 + z1) / 2

    def on_band(d, z, out=0.0004):
        """The matrix laying a flat piece (in XZ, facing -Y, its back at y 0) on the band's face at an angle round."""
        q = band_point(d, z, out)
        return MOVE(*q) @ ROT("Z", d)
    horn_at = 67.5
    for i in range(8):
        d = 45.0 * i
        hgt = 0.040 + 0.026 * front(d, 1.0)
        pw = 0.024 + 0.010 * front(d, 1.0)
        piece = IM("hm.crown-point")
        F.plate_xz(piece, flame_outline(hgt, pw), 0.0042, 0.0011, band_mat, y=-0.0021)
        if tier >= 4:
            F.plate_xz(piece, flame_outline(hgt * 0.52, pw * 0.42), 0.0012, 0.0003, m["glow"], at=(0.0, hgt * 0.10), y=-0.0048)
        im.merge(piece, on_band(d, z1 - 0.0045, 0.0010) @ ROT("X", 8.0))
        # the setting at the point's foot
        if not (i == 0 and tier >= 2):
            lay_m = on_band(d, zb, 0.0016) @ ROT("X", 90)
            K.torus(im, 0.0058, 0.0014, band_mat, seg=20, around=6, matrix=lay_m)
            if tier >= 2:
                K.gem(im, lay_m @ Vector((0.0, 0.0, 0.0018)), 0.0050, facets=8, mat=m["gem"], back=False, axis_matrix=lay_m)
            else:
                K.lathe(im, [(0.0, 0.0034), (0.0034, 0.0026), (0.0048, 0.0), (0.0, 0.0)], seg=16, mat=band_mat, axis_matrix=lay_m)
        # a pearl on a short stem between this point and the next
        dp = d + 22.5
        if tier >= 3 and abs(((dp + 180.0) % 360.0) - 180.0) == horn_at:
            continue
        stem = band_point(dp, z1 + 0.0010, -0.0004)
        tip = band_point(dp, z1 + 0.0110, 0.0006)
        K.tube(im, [stem, tip], 0.0015, seg=8, mat=band_mat, caps=False)
        K.bead(im, tip + Vector((0.0, 0.0, 0.0030)), 0.0042, band_mat, seg=12)
    if tier >= 2:
        im.merge(ruby_lozenge(m, 0.032, 0.040, "hm.brow-ruby"), on_band(0.0, zb + 0.002, 0.0012))
    if tier >= 3:
        for i in range(8):
            d = 22.5 + 45.0 * i
            if abs(((d + 180.0) % 360.0) - 180.0) == horn_at:
                continue
            im.merge(ruby_lozenge(m, 0.0080, 0.0110, "hm.band-lozenge"), on_band(d, zb, 0.0010))
        for sign in (-1, 1):
            d = sign * horn_at
            foot = band_point(d, z1 - 0.004, -0.002)
            outward = Vector((math.sin(math.radians(d)), -math.cos(math.radians(d)), 0.0))
            up = Vector((0.0, 0.0, 1.0))
            p0 = tuple(foot)
            p1 = tuple(foot + outward * 0.026 + up * 0.010)
            p2 = tuple(foot + outward * 0.040 + up * 0.056)
            p3 = tuple(foot + outward * 0.016 + up * 0.094 + Vector((0.0, 0.010, 0.0)))
            horn_tube(im, _cubic(p0, p1, p2, p3, 18), 0.0110, m["horn"])
    return P(im, "head", 30.0)


# ------------------------------------------------------------------------------------------------ the skirt

SKIRT_TOP, SKIRT_HEM, FALL = 0.990, 0.600, 0.905
OVER = {"extra": 0.0}       # how much further the skirt stands off (the splints under it)


def skirt_g(degrees, z):
    """How far the skirt stands off the body at a height (modelled): over the waist's lames and the fauld (not the
    tabard's fill under the bust: the skirt starts at the waist)."""
    g = 0.0185 + 0.0105 * smoothstep(1.00, 0.90, max(z, 0.905))
    if OVER.get("fill"):        # over the hauberk or the splint coat: outside them (they hang straight from the bust)
        g = max(g, 0.0105 + 0.0060 + 0.038 * front(degrees, 1.2))
    return g


FLARE = 0.40
SOFT = 0.030


ROWS = 48
_profiles = {}


def _radial(p, z):
    cz = body.TORSO(min(max(z, 0.78), 1.36))[3]
    return cz, math.hypot(p.x, p.y - cz)


def skirt_at(degrees, z, extra=0.0, pleat=0.0):
    """A point of the skirt, the raw shape (below) evened out down each column to the least profile over it that only
    ever opens less steeply going down: the cloth runs from the waist over the hips and falls straight from where it
    leaves them to the flared hem, with no shelf where the thighs push it out and no hem kicked out at the last."""
    key = (round(degrees % 360.0, 4), round(extra, 5), round(pleat, 5))
    env = _profiles.get(key)
    if env is None:
        zs = [SKIRT_TOP - (SKIRT_TOP - SKIRT_HEM) * i / (ROWS - 1) for i in range(ROWS)]
        rs = [_radial(_skirt_raw(degrees, zz, extra, pleat), zz)[1] for zz in zs]
        hull = []           # the least concave profile over the raw one (depth down the column against radius)
        for q in zip((SKIRT_TOP - zz for zz in zs), rs):
            while len(hull) >= 2 and ((hull[-1][0] - hull[-2][0]) * (q[1] - hull[-2][1])
                                      - (hull[-1][1] - hull[-2][1]) * (q[0] - hull[-2][0])) >= 0.0:
                hull.pop()
            hull.append(q)
        out, j = [], 0
        for zz in zs:
            dd = SKIRT_TOP - zz
            while j < len(hull) - 2 and hull[j + 1][0] < dd:
                j += 1
            (d0, r0), (d1, r1) = hull[j], hull[j + 1]
            out.append(r0 + (r1 - r0) * (dd - d0) / (d1 - d0) if d1 > d0 else r1)
        env = _profiles[key] = (zs, out)
    zs, rs = env
    zc = min(max(z, SKIRT_HEM), SKIRT_TOP)
    t = (SKIRT_TOP - zc) / (SKIRT_TOP - SKIRT_HEM) * (ROWS - 1)
    i = min(int(t), ROWS - 2)
    want = rs[i] + (rs[i + 1] - rs[i]) * (t - i)
    raw = _skirt_raw(degrees, z, extra, pleat)
    if z != zc:     # past the ends (the hem's band): the raw shape moved by the end row's evening out
        want += _radial(raw, z)[1] - _radial(_skirt_raw(degrees, zc, extra, pleat), zc)[1]
    cz, r = _radial(raw, z)
    r_out = max(r, want)
    d = Vector((raw.x, raw.y - cz, 0.0)).normalized()
    return Vector((d.x * r_out, cz + d.y * r_out, raw.z))


def _skirt_raw(degrees, z, extra=0.0, pleat=0.0):
    """A point of the skirt at an angle round (0 the front) and a height (modelled): an A-line from the waist to the hem
    (a straight run from the waist's ring to the flared hem's), pushed out wherever the hips or the fauld stand further;
    clear of the thighs; `pleat` stands a point further out."""
    kf = (degrees % 360.0) / 360.0 * G.COUNT
    k0 = int(math.floor(kf)) % G.COUNT
    f = kf - math.floor(kf)

    def ring(zz, gg):
        return G.trunk_point(zz, k0, gg, hull=True).lerp(G.trunk_point(zz, (k0 + 1) % G.COUNT, gg, hull=True), f)
    g_add = extra + OVER["extra"] + pleat
    zr = max(z, FALL)
    cy = body.TORSO(FALL)[3]
    top = ring(SKIRT_TOP, skirt_g(degrees, SKIRT_TOP) + g_add)
    fall = ring(FALL, skirt_g(degrees, FALL) + g_add)
    hem = Vector((fall.x * (1 + FLARE * 0.7), cy + (fall.y - cy) * (1 + FLARE * 0.6), SKIRT_HEM))
    s = (SKIRT_TOP - z) / (SKIRT_TOP - SKIRT_HEM)
    cone = top.lerp(hem, s)
    cone.z = z
    if z >= FALL:
        under = ring(z, skirt_g(degrees, z) + g_add)
    else:
        below = smoothstep(FALL, SKIRT_HEM, z)
        seat = 0.012 * front(degrees + 180.0, 1.5) * smoothstep(FALL, FALL - 0.05, z)
        q = fall + Vector((fall.x, fall.y - cy, 0.0)).normalized() * seat
        fl = 0.10 * below
        under = Vector((q.x * (1 + fl * 0.7), cy + (q.y - cy) * (1 + fl * 0.6), z))
    cz = body.TORSO(min(max(z, 0.78), 1.36))[3]
    # the larger of the two, blended over SOFT so the hips' shoulder runs smoothly into the fall
    ra, rb = math.hypot(cone.x, cone.y - cz), math.hypot(under.x, under.y - cz)
    h = min(max(0.5 + 0.5 * (ra - rb) / SOFT, 0.0), 1.0)
    r = rb * (1 - h) + ra * h + SOFT * h * (1 - h) * 0.5
    d = Vector((under.x, under.y - cz, 0.0)).lerp(Vector((cone.x, cone.y - cz, 0.0)), h).normalized()
    p = Vector((d.x * r, cz + d.y * r, z))
    if z < FALL:
        p = G.clear_legs(p, 0.034 + extra + pleat)
    return L(p)


PLEAT, PLEAT_OFF, RETURN = 12.0, 6.0, 0.86


def pleat_share(degrees):
    """Where an angle falls in its knife pleat (0..1): the pleats 12 degrees wide, mirrored about the front and the back
    (each folds toward the back on both sides)."""
    a = abs(((degrees + 180.0) % 360.0) - 180.0)
    return ((a - PLEAT_OFF) / PLEAT) % 1.0


def pleat_at(degrees, depth):
    """A knife pleat's stand-off: a face slanting out to the fold, then the return stepping back."""
    f = pleat_share(degrees)
    return depth * (f / RETURN if f < RETURN else (1 - f) / (1 - RETURN))


def _skirt_debug():
    for deg in (0.0, 45.0, 90.0, 135.0, 180.0):
        for z in (0.99, 0.975, 0.96, 0.945, 0.93, 0.915, 0.905, 0.88, 0.80, 0.70, 0.60):
            kf = deg / 360.0 * G.COUNT
            k0 = int(math.floor(kf)) % G.COUNT
            zr = max(z, FALL)
            bare = G.trunk_point(zr, k0, 0.0, hull=True)
            cz = body.TORSO(min(max(z, 0.78), 1.36))[3]
            p = skirt_at(deg, z)
            print(f"SK {deg:5.0f} {z:.3f} bare {math.hypot(bare.x, bare.y - cz):.4f} skirt {math.hypot(p.x, p.y - cz):.4f}")


def skirt(m, tier):
    _profiles.clear()       # the profiles depend on OVER
    import os
    if os.environ.get("HM_DEBUG"):
        _skirt_debug()
    """The crimson skirt (Q125, from rare): knife-pleated, from the waist to above the knee in an A-line, the pleats
    opening toward the hem; split in halves beside the thighs with a panel before and behind; its hem gold-edged, its top under
    an oxblood belt whose gold buckle holds the ruby in its lozenge; epic a row of gold lozenges with rubies along the
    hem; legendary gold flames with glowing hearts rising from it."""
    cloth = "hm.skirt"
    out = []
    panels = (("hm.skirt-side", 6.0, 174.0, 0.0, "skirt"), ("hm.skirt-front", -30.0, 30.0, 0.0068, "skirt"),
              ("hm.skirt-back", 150.0, 210.0, 0.0068, "skirt"))
    for name, a0, a1, off, rule in panels:
        im = IM(name)
        rows = []
        per = 8
        cols = int(round((a1 - a0) / PLEAT)) * per + 1
        angles = [a0 + (a1 - a0) * j / (cols - 1) for j in range(cols)]
        mats = []
        for d0, d1 in zip(angles, angles[1:]):
            a, b = abs(((d0 + 180.0) % 360.0) - 180.0), abs(((d1 + 180.0) % 360.0) - 180.0)
            f = pleat_share(0.5 * (d0 + d1)) if abs(a - b) > 1e-6 else 0.0
            ret = f > RETURN if a < b else (f < 1 - RETURN or f > RETURN) and False
            mats.append("hm.skirt-fold" if ((a < b and f > RETURN) or (a > b and pleat_share(0.5 * (d0 + d1)) > RETURN)) else cloth)
        for i in range(44):
            t = i / 43
            z = SKIRT_TOP + (SKIRT_HEM - SKIRT_TOP) * t
            depth = 0.0030 + 0.0110 * smoothstep(SKIRT_TOP, SKIRT_HEM, z) ** 0.9
            rows.append([skirt_at(d, z, off, pleat_at(d, depth)) for d in angles])
        made = [im.add(r) for r in rows]
        for a, b in zip(made, made[1:]):
            im.bridge(a, b, cloth, closed=False, mats=mats)
        K.tube(im, rows[-1], 0.0030, seg=6, mat=m["gold"], caps=True)
        folds = [d for d in [PLEAT_OFF + PLEAT * k for k in range(-15, 16)] + [-(PLEAT_OFF + PLEAT * k) for k in range(15)]
                 if a0 + 2.0 < d < a1 - 2.0 or a0 + 2.0 < d + 360.0 < a1 - 2.0]
        hem_depth = 0.0030 + 0.0110
        if tier >= 3:
            for d in folds:
                mid = d + PLEAT * 0.45 * (1 if (abs(((d + 180) % 360) - 180) < 179 and ((d % 360) < 180)) else -1)
                z = SKIRT_HEM + 0.020
                q = skirt_at(mid, z, off + 0.0010, pleat_at(mid, hem_depth * 0.97))
                im.merge(ruby_lozenge(m, 0.0110, 0.0150, "hm.hem-lozenge"), MOVE(*q) @ ROT("Z", mid))
        if tier >= 4:
            for d in folds:
                q = skirt_at(d, SKIRT_HEM + 0.003, off + 0.0010, hem_depth * 0.95)
                im.merge(gold_flame(m, 0.034, 0.018, "hm.hem-flame"), MOVE(*q) @ ROT("Z", d))
        out.append(P(both(im) if name == "hm.skirt-side" else im, rule, 40.0))
    belt = IM("hm.belt")

    def band(t, e):
        z = rt13.BELT[0] + (rt13.BELT[1] - rt13.BELT[0]) * t
        return trunk(z, lambda degrees: skirt_g(degrees, z) + OVER["extra"] + 0.0045 + e, hull=True)
    plate(belt, band, 4, m["leather"], None, (), thick=0.0030)
    zb = (rt13.BELT[0] + rt13.BELT[1]) / 2
    belt.merge(ruby_lozenge(m, 0.030, 0.036, "hm.buckle"), chest(zb, skirt_g(0.0, zb) + OVER["extra"] + 0.0080, out=0.0))
    out.append(P(belt, "trunk"))
    return out


# ------------------------------------------------------------------------------------------------ the three armours

def cape_over_skirt(theta, z):
    """Where the cape must stand outside the crimson skirt (from rare): its radius there, and room."""
    if z > SKIRT_TOP or z < SKIRT_HEM - 0.03:
        return None
    p = skirt_at(theta, max(z, SKIRT_HEM), 0.0, 0.016)
    c = body.TORSO(min(max(max(z, 0.905), 0.78), 1.36))[3]
    return math.hypot(p.x, p.y - c) + 0.008


def cape_over_low(theta, z):
    """Below rare: outside the mail skirt, the hauberk's or the coat's (a cone from the hips' ring)."""
    if z > 0.905 or z < 0.58:
        return None
    k = int(round(theta / 360 * G.COUNT)) % G.COUNT
    p = G.trunk_point(0.905, k, 0.036, hull=True)
    c = body.TORSO(0.905)[3]
    return math.hypot(p.x, p.y - c) * (1 + 0.12 * smoothstep(0.905, 0.62, z)) + 0.008


def royal(out, m, tier, kind, **clasp):
    """Q131's royal finish added to a kind: the filigree and the cape (the borders are drawn broad round the build)."""
    import hmroyal13
    out += hmroyal13.gilding(m, tier, kind)
    out += hmroyal13.cape(m, tier, over=cape_over_skirt if tier >= 2 else cape_over_low, **clasp)
    return out


def full_plate(ctx, tier):
    import hmroyal13
    with hmroyal13.broad_borders(tier >= 1):
        return _full_plate(ctx, tier)


def _full_plate(ctx, tier):
    m = materials(tier)
    out = rt13.plate_linings(ctx, m)
    plates = IM("rt.cuirass")
    rt13.cuirass(m, tier, plates)
    out.append(P(plates, "trunk"))
    neck = IM("hm.collar")
    rt13.collar(m, min(tier, 2), neck)
    out.append(P(neck, "trunk"))
    out += [p for p in rt13.arms_and_legs(m, tier) if p["im"].name not in ("rt.spaulder", "rt.tasset")]
    out.append(rt13.gauntlet_cuffs(m, tier))
    out += pauldrons(m, tier)
    out += wings(m, tier)
    out += gauntlets(ctx, m["steel"])
    out += sabatons(ctx, m["steel"])
    if tier < 2:            # from rare the crimson skirt covers the hips instead
        out += rt13.mail_skirt(m["steel"], 0.905, 0.650, 0.0170, 12, 0.10, name="hm.mail-skirt", seat=True)
    out.append(rt13.coif(ctx, m, tier, m["steel"], cape=False))
    out.append(helm(ctx, m, tier))
    out += chest_work(m, tier)
    if tier >= 2:
        out += skirt(m, tier)
    else:
        out.append(tassets(m, tier))
    return royal(out, m, tier, "full-plate")


CHAIN_LEFT_OUT = {"rt.tabard", "rt.belt", "rt.tabard-badge", "rt.knee-wing", "rt.elbow-wing", "rt.helm", "rt.pauldron", "rt.collar", "rt.spaulder"}


def keep(parts, also=()):
    return [p for p in parts if "obj" in p or (p["im"].name not in CHAIN_LEFT_OUT and p["im"].name not in also)]


def chainmail(ctx, tier):
    import hmroyal13
    with hmroyal13.broad_borders(tier >= 1):
        return _chainmail(ctx, tier)


def _chainmail(ctx, tier):
    """Roundtable's chain (the coif and its mantle, the hauberk, the split skirt, sleeves, chausses, leather gloves and
    boots) in Hellmade's materials, with its horned pauldrons over the mantle and the crimson skirt from rare."""
    m = materials(tier)
    out = keep(rt13.chainmail(ctx, tier), also={"rt.mail-belt"} if tier >= 2 else ())
    out += pauldrons(m, tier)
    clasp = dict(clasp_z=1.236, clasp_deg=27.0, clasp_g=0.0150)
    if tier >= 2:
        OVER["fill"] = True
        try:
            out += skirt(m, tier)
            royal(out, m, tier, "chainmail", **clasp)
        finally:
            OVER["fill"] = False
    else:
        royal(out, m, tier, "chainmail", **clasp)
    return out


def splint_mail(ctx, tier):
    import hmroyal13
    with hmroyal13.broad_borders(tier >= 1):
        return _splint_mail(ctx, tier)


def _splint_mail(ctx, tier):
    """Roundtable's splints over the quilted coat in Hellmade's materials, with its pauldrons, the rounded helm over the
    coif and the crimson skirt from rare."""
    m = materials(tier)
    # from rare the crimson skirt covers the coat's split skirt and its splints (whose hems would show below it)
    out = keep(rt13.splint_mail(ctx, tier), also={"rt.coat-skirt", "rt.skirt-splints"} if tier >= 2 else ())
    neck = IM("hm.collar")
    rt13.collar(m, min(tier, 2), neck)
    out.append(P(neck, "trunk"))
    out += pauldrons(m, tier)
    out.append(rt13.coif(ctx, m, tier, m["steel"], cape=False))
    out.append(helm(ctx, m, tier))
    if tier >= 2:
        OVER["extra"], OVER["fill"] = 0.0070, True
        try:
            out += skirt(m, tier)
            royal(out, m, tier, "splint-mail")
        finally:
            OVER["extra"], OVER["fill"] = 0.0, False
    else:
        royal(out, m, tier, "splint-mail")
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
