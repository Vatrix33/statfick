# ct13.py: the Church of Talos's armour (GM3 step 13, the manager's scratch). The user's answers (2026-12-12): Q78 a storm
# templar with a cape (from the shoulders, swinging on step 5's cloth springs in the engine, fastened by the storm logo;
# pauldrons, tassets and greaves with jagged, lightning-cut edges; the gold bolt on the chest, gold zigzag trim); Q79 the
# cloth the old game's Apostle blood red with gold hems, at every rarity; Q80 the open-faced helmet's crest a raised gold
# bolt from brow to nape, glowing with the Church's blue lightning at legendary. Q66: the crested helmet over a mail
# coif (the hair hidden); chainmail keeps the coif alone. Built on Roundtable's approved pieces (Q68) in the Church's
# materials (the forge's STYLE: storm gold, navy, a storm-blue stone, the blue rune light), Roundtable's own left out.
# One shape, more finish: the bolts and trims steel at common and in the edge's tone at uncommon (with a zigzag on the
# cape); gold, the storm logo on the clasps and the cape's back and a gold chain from rare; storm-blue stones from epic;
# the bolts alight at legendary.
import math

from mathutils import Matrix, Vector

import body
import forge as F
import fitkit as G
import itemkit as K
import rt13
from arm13 import P, gauntlets, sabatons
from fitkit import L, arm, arm_at, both, chest, front, leg, plate, trunk
from itemkit import IM, MOVE, ROT, smoothstep
from marks13 import bolt_outline, storm_logo

MAKER = "church-of-talos"
LADDER = list(rt13.LADDER)
rt13.MAKER = MAKER          # Roundtable's builders make their pieces in this maker's materials
rt13.LADDER = LADDER
# the old game's Apostles of Talos: a blood-red tabard (#7a1a1a), Tankina's cape #5a1414 trimmed #e0c060 (sprite-catalog)
K.material("ct.cape", "#9a2428", "#5e1016", band=0.30)
K.material("ct.thread", "#f0cf68", "#b08a30", band=0.30)


def materials(tier):
    m = rt13.materials(tier)
    plates = m["plates"]
    m["navy"] = plates.m("dark")
    m["rune"] = plates.m("rune")
    m["bolt"] = m["steel"] if tier == 0 else m["edge"] if tier == 1 else m["gold"]
    return m


def tooth(x, n, rise=0.72):
    """A lightning-cut edge across 0..1: n teeth, each rising over `rise` of its width and dropping fast; 0..1."""
    f = (x * n) % 1.0
    return f / rise if f < rise else (1 - f) / (1 - rise)


# ------------------------------------------------------------------------------------------------ small kit

def finer(im, edge=0.008, rounds=8):
    """The piece's faces cut into triangles, their long edges split (each edge the same way on both its faces, so no
    cracks) until none is longer than `edge`: then it can bend with a surface."""
    tris, mats = [], []
    for f, m in zip(im.f, im.m):
        for i in range(1, len(f) - 1):
            tris.append((f[0], f[i], f[i + 1]))
            mats.append(m)
    verts = list(im.v)
    for _ in range(rounds):
        mid = {}
        for t in tris:
            for p, q in ((t[0], t[1]), (t[1], t[2]), (t[2], t[0])):
                key = (min(p, q), max(p, q))
                if key not in mid and (verts[p] - verts[q]).length > edge:
                    verts.append((verts[p] + verts[q]) / 2)
                    mid[key] = len(verts) - 1
        if not mid:
            break
        out, out_m = [], []
        for (a, b, c), m in zip(tris, mats):
            ab, bc, ca = (mid.get((min(p, q), max(p, q))) for p, q in ((a, b), (b, c), (c, a)))
            n = sum(x is not None for x in (ab, bc, ca))
            if n == 0:
                made = [(a, b, c)]
            elif n == 3:
                made = [(a, ab, ca), (ab, b, bc), (ca, bc, c), (ab, bc, ca)]
            else:
                for _turn in range(3):
                    if (n == 1 and ab is not None) or (n == 2 and ca is None):
                        break
                    a, b, c, ab, bc, ca = b, c, a, bc, ca, ab
                made = [(a, ab, c), (ab, b, c)] if n == 1 else [(ab, b, bc), (a, ab, bc), (a, bc, c)]
            out += made
            out_m += [m] * len(made)
        tris, mats = out, out_m
    made = IM(im.name)
    made.v, made.f, made.m = verts, tris, mats
    return made


def wrapped(flat, onto, name=None):
    """A flat piece (made in XZ, its face toward -Y) laid on a surface: onto(x, z) -> (built point, outward normal); the
    piece's back (its largest y) on the surface. Its faces are made fine first, so they follow the surface's curve."""
    flat = finer(flat)
    back = max(v.y for v in flat.v)
    out = IM(name or flat.name)
    for v in flat.v:
        p, n = onto(v.x, v.z)
        out.v.append(p + n * (back - v.y))
    out.f, out.m = list(flat.f), list(flat.m)
    return out


def flat_poly(im, pts, z0, z1, mat, matrix):
    """A thin plate from a 2D outline [(x, y)] in a frame's XY plane, from z0 to z1 along its Z."""
    top = im.add([matrix @ Vector((x, y, z1)) for x, y in pts])
    bottom = im.add([matrix @ Vector((x, y, z0)) for x, y in pts])
    im.cap(top, mat)
    im.cap(list(reversed(bottom)), mat)
    im.bridge(bottom, top, mat)


def sheet(im, rows, down, mat, closed=False):
    """A plate from a grid of points (rows of the same length) with a thickness along `down` (a vector or a rule of
    the point): both faces and the rims."""
    top = [im.add(r) for r in rows]
    under = [im.add([p + (down(p) if callable(down) else down) for p in r]) for r in rows]
    for a, b in zip(top, top[1:]):
        im.bridge(a, b, mat, closed=closed)
    for a, b in zip(under, under[1:]):
        im.bridge(b, a, mat, closed=closed)
    im.bridge(under[0], top[0], mat, closed=closed)
    im.bridge(top[-1], under[-1], mat, closed=closed)
    if not closed:
        for k in (0, -1):
            im.bridge([r[k] for r in top], [r[k] for r in under], mat, closed=False)


# ------------------------------------------------------------------------------------------------ the breastplate's bolt

def breast_ring(z_front, e):
    keel, breast_g, breast_z, fill = rt13.breast_rules()
    t = (z_front - 1.078) / (1.316 - 1.078)
    return trunk(lambda degrees: breast_z(t, degrees), lambda degrees: breast_g(t) + 0.0036 + e + fill(t) * front(degrees, 1.2), keel=keel(t))


def on_breast(x, z, e=0.0010):
    pts, c = breast_ring(z, e)
    ahead = sorted([p for p in pts if p.y < c.y], key=lambda p: p.x)
    for a, b in zip(ahead, ahead[1:]):
        if a.x <= x <= b.x:
            s = (x - a.x) / (b.x - a.x) if b.x > a.x else 0.0
            return a.lerp(b, s)
    return min(ahead, key=lambda p: abs(p.x - x))


def chest_bolt(m, tier, height=0.170, zc=1.178, onto=None, name="ct.chest-bolt"):
    """The old game's gold bolt on the chest (FA armorDecor), raised on the plate: steel, the edge's tone, gold from rare;
    alight at legendary, with a storm stone at its head from epic."""
    flat = IM(name)
    outline = bolt_outline(height)
    F.plate_xz(flat, outline, 0.0050, 0.0012, m["rune"] if tier >= 4 else m["bolt"])
    if tier == 3:
        s = height / 23.0          # a storm stone at the bolt's head
        K.gem(flat, (3.0 * s, -0.0040, 9.5 * s), 0.0080, facets=8, mat=m["gem"], back=False, axis_matrix=ROT("X", 90))

    def breast(x, z):
        p = on_breast(x, zc + z, 0.0008)
        q = on_breast(x, zc + z, 0.0108)
        return p, (q - p).normalized()
    return P(wrapped(flat, onto or breast), "trunk", 30.0)


# ------------------------------------------------------------------------------------------------ the shoulders

def pauldrons(m, tier, lames_only=False):
    """A rounded cop on the shoulder over three lames whose lower edges are cut like lightning (Q78), trimmed in their
    tone (gold from rare); a gold bolt on the cop from rare, a storm stone at its top from epic."""
    out = []
    steel, trim = m["steel"], m["trim"]
    if not lames_only:
        shoulder = IM("ct.pauldron")
        p, tangent, n, b = arm_at(0.09)
        big = (1.0 + 0.05 * max(tier - 1, 0)) * (body.ARM_RADII(0.10)[0] / 0.046) ** 0.5
        radius, tall = 0.088 * big, 0.074 * big
        centre = L(p) + Vector((0.014, 0.0, -0.014))
        lay = MOVE(*centre) @ ROT("Y", 30)
        outer = [(radius * math.sin(math.radians(a)), tall * math.cos(math.radians(a))) for a in range(0, 96, 6)]
        outer[0] = (0.0, tall)
        inner = [(max(radius * math.sin(math.radians(a)) - 0.0040, 0.0), tall * math.cos(math.radians(a)) - 0.0040) for a in range(90, -1, -6)]
        inner[-1] = (0.0, tall - 0.0040)
        K.lathe(shoulder, outer + inner, seg=48, mat=steel, axis_matrix=lay)
        K.torus(shoulder, radius, 0.0034, trim, seg=48, around=8, matrix=lay)
        if tier >= 2:
            # the bolt on the cop's outer face, upright
            a = math.radians(42)
            spot = lay @ Vector((radius * math.sin(a) * 1.01, 0.0, tall * math.cos(a) * 1.01))
            out_dir = (lay.to_3x3() @ Vector((math.sin(a) / radius, 0.0, math.cos(a) / tall))).normalized()
            up = Vector((0.0, 0.0, 1.0))
            up = (up - out_dir * up.dot(out_dir)).normalized()
            across = up.cross(out_dir)
            frame = Matrix((across, -out_dir, up)).transposed().to_4x4()
            frame.translation = spot
            badge = IM("bolt")
            F.plate_xz(badge, bolt_outline(0.060 * big), 0.0040, 0.0010, m["rune"] if tier >= 4 else m["gold"])
            shoulder.merge(badge, frame)
        if tier >= 3:
            K.gem(shoulder, lay @ Vector((0.0, 0.0, tall + 0.002)), 0.0100, facets=8, mat=m["gem"], back=False, axis_matrix=lay.to_3x3().to_4x4())
        out.append(P(both(shoulder), "mix:shoulder.{s}=0.15,upper_arm.{s}=0.85"))
    lames = IM("ct.spaulder")
    for i in range(3):
        s0 = 0.150 + 0.058 * i
        g = 0.0255 - 0.0040 * i
        depth = 0.016 + 0.005 * i

        def lame(t, e, s0=s0, g=g, depth=depth):
            return arm(s0 + 0.074 * t, g + 0.0030 * t + e, arc=(-122, 122), count=97,
                       lift=lambda d: -(t ** 2) * depth * tooth((d + 122) / 244, 4))
        plate(lames, lame, 9, steel, trim, ("end",), closed=False, wide=0.20)
    out.append(P(both(lames), "arm"))
    return out


# ------------------------------------------------------------------------------------------------ hips, knees, shins

def tassets(m, tier):
    """Two lames over each thigh's front, their lower edges cut like lightning (Q78)."""
    im = IM("ct.tasset")
    for z0, z1, g0, depth in ((0.884, 0.786, 0.0130, 0.020), (0.806, 0.700, 0.0165, 0.030)):
        def lame(t, e, z0=z0, z1=z1, g0=g0, depth=depth):
            return leg(z0 + (z1 - z0) * t, g0 + 0.0060 * t + e, arc=(-122, -18), count=73,
                       lift=lambda d: -(t ** 2) * depth * tooth((d + 122) / 104, 3))
        plate(im, lame, 10, m["steel"], m["trim"], ("end",), closed=False, wide=0.18)
    return P(both(im), "leg")


def greave_cuffs(m, tier, top=0.176, low=0.124):
    """A flared cuff at the greave's foot, its edge cut like lightning (Q78), shallow over the instep."""
    im = IM("ct.greave-cuff")

    def cuff(t, e):
        z = top - (top - low) * t

        def lift(d):
            ahead = max(0.0, -math.sin(math.radians(d)))
            return -(t ** 2) * 0.026 * (1 - 0.80 * ahead ** 2) * tooth(((d + 180.0) % 360.0) / 360.0, 7)
        return leg(z, 0.0110 + 0.0090 * t ** 1.5 + e, count=127, lift=lift)
    plate(im, cuff, 10, m["steel"], m["trim"], ("start", "end"), wide=0.16)
    return P(both(im), "bone:shin.{s}")


def sun_wing(im, matrix, radius, mat, trim, tier):
    """A knee's or an elbow's wing as a rayed sun (the Church's sun ring, Q46): a low dome, ten rays round it."""
    G.lens(im, matrix, radius, mat, trim)
    for k in range(10):
        a = 2 * math.pi * (k + 0.5) / 10
        half = 0.20
        pts = [(radius * 0.86 * math.cos(a - half), radius * 0.86 * math.sin(a - half)), (radius * 1.55 * math.cos(a), radius * 1.55 * math.sin(a)),
               (radius * 0.86 * math.cos(a + half), radius * 0.86 * math.sin(a + half))]
        flat_poly(im, pts, -0.0018, 0.0012, trim or mat, matrix)


def sun_wings(m, tier):
    out = []
    trim = m["trim"] if tier >= 2 else m["edge"]
    knee = IM("ct.knee-wing")
    q = leg_at(0.497)
    rx = body.LEG_RADII(0.497)[0]
    sun_wing(knee, MOVE(*L((q.x + rx + 0.012, q.y - 0.006, 0.497))) @ ROT("Y", 90), 0.024 + 0.002 * tier, m["steel"], trim, tier)
    out.append(P(both(knee), "leg"))
    elbow = IM("ct.elbow-wing")
    p, tangent, n, b = arm_at(0.527)
    rx = body.ARM_RADII(0.527)[0]
    turn = Vector((0, 0, 1)).rotation_difference(n).to_matrix().to_4x4()
    sun_wing(elbow, MOVE(*L(p + n * (rx + 0.011))) @ turn, 0.019 + 0.002 * tier, m["steel"], trim, tier)
    out.append(P(both(elbow), "arm"))
    return out


def leg_at(z):
    return G.leg_at(z)


# ------------------------------------------------------------------------------------------------ the helmet

CREST = [(0.0, 0.004), (0.10, 0.082), (0.42, 0.060), (0.445, 0.028), (0.70, 0.046), (0.725, 0.012), (1.0, 0.004)]
CREST_BREAKS = [s for s, h in CREST]


def crest_profile(s):
    """The crest's height along it (0 its front, 1 its back): a bolt's zigzag, tallest toward the front."""
    for (s0, h0), (s1, h1) in zip(CREST, CREST[1:]):
        if s0 <= s <= s1:
            return h0 + (h1 - h0) * (s - s0) / (s1 - s0)
    return CREST[-1][1]


def crested_helm(ctx, m, tier):
    """The Church's crested helmet (Q66, Q80): an open-faced burgonet over the coif: a round skull, a pointed peak over
    the brow, a cheek plate each side, a neck guard of two flared lames with lightning-cut edges, the crest a raised
    gold bolt from brow to nape. Trim in its tone (gold from rare, with a zigzag round the skull); a storm stone at the
    crest's foot from epic; the crest's lightning alight at legendary."""
    from arm13 import Head
    head = Head(ctx)
    box = head.box
    h = box["z1"] - box["z0"]
    brow = box["z0"] + h * 0.70 - 0.008
    jaw = box["z0"] + h * 0.15
    g = 0.0235
    top = box["z1"] + g * 0.97
    cy = head.cy
    steel, trim = m["steel"], m["trim"]
    im = IM("ct.helm")
    count = 48

    def radius_at(z, degrees):
        return max(head.radius(z, degrees), 0.0)

    def at(r, degrees, z):
        t = math.radians(degrees)
        return Vector((r * math.sin(t), cy - r * math.cos(t), z))

    def inward(p):
        return -(Vector((p.x, p.y - cy, 0.0)).normalized()) * 0.0035
    # the skull
    # the skull: a round dome on the brow's ring (never closer to the head than the coif needs)
    rows = 14
    rings = []
    base = [radius_at(brow, 360.0 * k / count) + g for k in range(count)]

    def dome(k, z):
        u = (z - brow) / (top - brow)
        r = base[k % count] * max(1 - u ** 2.4, 0.0) ** 0.5
        if z < box["z1"] - 0.002:
            r = max(r, radius_at(z, 360.0 * k / count) + 0.016)
        return r
    for j in range(rows):
        s = 0.985 * j / (rows - 1)
        z = brow + (top - brow) * math.sin(s * math.pi / 2)
        rings.append([at(dome(k, z), 360.0 * k / count, z) for k in range(count)])
    made = [im.add(r) for r in rings]
    for a, b in zip(made, made[1:]):
        im.bridge(a, b, steel)
    apex = Vector((0.0, cy, top + 0.001))
    im.fan(made[-1], tuple(apex), steel)
    lip = im.add([Vector((p.x * 0.95, cy + (p.y - cy) * 0.95, p.z)) for p in rings[0]])
    im.bridge(lip, made[0], steel)
    # the cheek plates: from the brow to the jaw, hanging straight, the front edge sweeping back toward the jaw
    for side in (1, -1):
        best = {}
        grid = []
        for j in range(9):
            t = j / 8
            z = brow + 0.004 - (brow + 0.004 - jaw) * t
            a0, a1 = 64.0 + 22.0 * t ** 1.6, 124.0 - 10.0 * t ** 2
            row = []
            for k in range(13):
                a = a0 + (a1 - a0) * k / 12
                r = max(radius_at(z, side * a), best.get(k, 0.0))
                best[k] = r
                row.append(at(r + g + 0.0030 + 0.0040 * t, side * a, z))
            grid.append(row)
        sheet(im, grid, inward, steel)
        rim = [r[0] for r in grid] + grid[-1][1:] + [r[-1] for r in reversed(grid[:-1])]
        K.tube(im, rim, 0.0030, seg=8, mat=trim)
    # the neck guard: two lames over the nape, flaring, their lower edges cut like lightning
    best = {}
    for z0, z1, f0, f1, depth in ((0.000, 0.050, 0.000, 0.012, 0.010), (0.042, 0.092, 0.011, 0.032, 0.016)):
        grid = []
        for j in range(9):
            t = j / 8
            z = brow + 0.004 - (z0 + (z1 - z0) * t)
            row = []
            for k in range(33):
                a = 138.0 + 84.0 * k / 32
                r = max(radius_at(brow - z0 - (z1 - z0) * t, a), best.get(k, 0.0))
                best[k] = r
                zz = z - (t ** 2) * depth * tooth(k / 32, 4)
                row.append(at(r + g + 0.0035 + f0 + (f1 - f0) * t, a, zz))
            grid.append(row)
        sheet(im, grid, inward, steel)
        K.tube(im, grid[-1], 0.0030, seg=8, mat=trim)
    # the peak: pointed over the brow, standing out and down
    peak = []
    for j in range(5):
        t = j / 4
        ring = []
        for k in range(25):
            a = -56.0 + 112.0 * k / 24
            length = 0.006 + 0.024 * (1 - abs(a) / 56.0) ** 0.9
            r = radius_at(brow, a) + g - 0.002 + length * t
            ring.append(at(r, a, brow - 0.002 - 0.42 * length * t))
        peak.append(ring)
    sheet(im, peak, Vector((0.0, 0.0, -0.0040)), steel)
    K.tube(im, peak[-1], 0.0032, seg=8, mat=trim)
    # the brow band
    band = [at(radius_at(brow + 0.006, 360.0 * k / 64) + g + 0.0015, 360.0 * k / 64, brow + 0.006) for k in range(64)]
    K.tube(im, band + band[:1], 0.0044, seg=8, mat=trim, caps=False, flat=0.55)
    if tier >= 2:
        # a gold zigzag round the skull above the band
        zig = []
        for k in range(49):
            z = brow + 0.024 + (0.007 if k % 2 else -0.007)
            zig.append(at(dome(k, z) + 0.0012, 360.0 * k / 48, z))
        K.tube(im, zig, 0.0019, seg=6, mat=m["gold"], caps=False)
    # the crest: a bolt standing on the skull's middle line, from above the brow to the nape
    line = [rings[j][0] for j in range(rows)] + [apex] + [rings[j][count // 2] for j in reversed(range(rows))]
    lengths = [0.0]
    for a, b in zip(line, line[1:]):
        lengths.append(lengths[-1] + (b - a).length)
    total = lengths[-1]
    centre = Vector((0.0, cy, brow + (top - brow) * 0.30))

    def base_at(s):
        d = s * total
        for i in range(len(line) - 1):
            if lengths[i] <= d <= lengths[i + 1]:
                u = (d - lengths[i]) / max(lengths[i + 1] - lengths[i], 1e-9)
                return line[i].lerp(line[i + 1], u)
        return line[-1]
    s0, s1 = 0.12, 0.90
    ss = sorted(set([i / 80 for i in range(81)] + CREST_BREAKS))
    bottom, upper, mid = [], [], []
    grow = 1.0 + 0.04 * tier
    for s in ss:
        p = base_at(s0 + (s1 - s0) * s)
        n = Vector((0.0, p.y - centre.y, p.z - centre.z)).normalized()
        hgt = crest_profile(s) * grow
        bottom.append(p - n * 0.006)
        upper.append(p + n * hgt)
        mid.append(p + n * hgt * 0.45)
    outline = [(p.y, p.z) for p in bottom] + [(p.y, p.z) for p in reversed(upper)]
    fin = IM("crest")
    K.slab(fin, outline, 0.0072, 0.0016, mat=m["gold"])
    swap = Matrix(((0, 1, 0, 0), (1, 0, 0, 0), (0, 0, 1, 0), (0, 0, 0, 1)))
    im.merge(fin, swap)
    # a line down each flank following the bolt: engraved below legendary, the Church's lightning at legendary
    for side in (-1, 1):
        groove = [Vector((side * 0.0037, p.y, p.z)) for p in mid[3:-3]]
        K.tube(im, groove, 0.0013 if tier >= 4 else 0.0011, seg=6, mat=m["rune"] if tier >= 4 else m["deep"])
    if tier >= 3:
        foot = base_at(s0 + 0.01)
        n = Vector((0.0, foot.y - centre.y, foot.z - centre.z)).normalized()
        K.gem(im, foot + n * 0.006 + Vector((0.0, -0.006, 0.0)), 0.0085, facets=8, mat=m["gem"], back=False,
              axis_matrix=Vector((0.0, -1.0, 0.35)).normalized().to_track_quat("Z", "Y").to_matrix().to_4x4())
    return P(im, "head", 30.0)


# ------------------------------------------------------------------------------------------------ the cape

CAPE_TOP = 1.338


def cape_at(theta, z, hem, extra=0.0, step=0.010):
    """A point of the cape (modelled; theta degrees round from the front, z the height): hanging from the upper back,
    bridging the hollows below (the furthest the back stands out at this angle from the top down to z), flaring and
    sweeping back toward the hem."""
    k = int(round(theta / 360 * G.COUNT)) % G.COUNT
    best_r, best_d = 0.0, None
    zz = CAPE_TOP
    while True:
        za = max(zz, 0.905)
        g = 0.024 + 0.008 * smoothstep(CAPE_TOP, 1.10, za)
        p = G.trunk_point(min(za, 1.36), k, g, hull=True)
        cy = body.TORSO(min(max(za, 0.78), 1.36))[3]
        d = Vector((p.x, p.y - cy, 0.0))
        if d.length > best_r:
            best_r, best_d = d.length, d.normalized()
        if zz <= max(z, 0.905):
            break
        zz = max(zz - step, max(z, 0.905))
    cy = body.TORSO(min(max(max(z, 0.905), 0.78), 1.36))[3]
    below = smoothstep(1.06, hem, z)
    q = Vector((0.0, cy, z)) + best_d * (best_r + extra)
    q += best_d * 0.060 * below + Vector((0.0, 0.070 * below ** 1.2, 0.0))
    return q


def cape(m, tier, hem=0.480, rows=46, cols=41, clasps=None):
    """The cape (Q78, Q79): blood red, from the upper back to the knee, flaring and falling in folds; gold thread along
    its edges at every rarity; a zigzag above the hem from uncommon (a second from epic); the storm logo embroidered on
    the back from rare, its bolt alight at legendary. Fastened by the clasps on the chest (clasps_and_chain)."""
    out = []
    im = IM("ct.cape")

    def half(z):
        return 55.0 + 9.0 * smoothstep(CAPE_TOP, 1.10, z) + 7.0 * smoothstep(1.10, hem, z)

    def surf(u, z, extra=0.0):
        theta = 180.0 + (u - 0.5) * 2 * half(z)
        q = cape_at(theta, z, hem, extra)
        below = smoothstep(1.10, hem, z)
        fold = 0.014 * below ** 0.8 * math.cos(2 * math.pi * 2.5 * u) ** 2
        if fold:
            c = body.TORSO(min(max(max(z, 0.905), 0.78), 1.36))[3]
            d = Vector((q.x, q.y - c, 0.0)).normalized()
            q = q + d * fold
        if z < 0.92:
            q = G.clear_legs(q, 0.040)
        return q
    grid = []
    for i in range(rows):
        t = i / (rows - 1)
        z = CAPE_TOP + (hem - CAPE_TOP) * t
        grid.append([L(surf(j / (cols - 1), z)) for j in range(cols)])
    made = [im.add(r) for r in grid]
    for a, b in zip(made, made[1:]):
        im.bridge(a, b, "ct.cape", closed=False)
    hems = IM("ct.cape-hem")
    for edge in (0, -1):
        K.tube(hems, [r[edge] for r in grid], 0.0028, seg=6, mat="ct.thread", caps=False)
    K.tube(hems, grid[-1], 0.0030, seg=6, mat="ct.thread", caps=False)
    K.tube(hems, grid[0], 0.0030, seg=6, mat="ct.thread", caps=False)
    if tier >= 1:
        for z0 in (hem + 0.055, hem + 0.090)[: 1 if tier < 3 else 2]:
            zig = []
            n = 36
            for j in range(n + 1):
                u = 0.03 + 0.94 * j / n
                z = z0 + (0.011 if j % 2 else -0.011)
                zig.append(L(surf(u, z, 0.0015)))
            K.tube(hems, zig, 0.0021, seg=6, mat="ct.thread" if tier < 2 else m["gold"])
    out.append(P(im, "cape", 40.0))
    out.append(P(hems, "cape", 40.0))
    if tier >= 2:
        size = 0.170
        tables = {}

        def u_of(x, zc):
            # along the row at zc by its length, so the logo keeps its shape round the back; the logo's +x to the
            # figure's right (it reads from behind)
            if zc not in tables:
                us = [j / 200 for j in range(201)]
                pts = [surf(u, zc) for u in us]
                acc = [0.0]
                for a, b in zip(pts, pts[1:]):
                    acc.append(acc[-1] + (b - a).length)
                tables[zc] = (us, acc)
            us, acc = tables[zc]
            want = acc[100] + x
            for j in range(200):
                if acc[j] <= want <= acc[j + 1]:
                    return us[j] + (us[j + 1] - us[j]) * (want - acc[j]) / max(acc[j + 1] - acc[j], 1e-9)
            return 0.0 if want < 0 else 1.0

        def on_cape(x, z):
            zc = round(1.140 + z, 4)
            u = u_of(x, zc)
            p, q = surf(u, zc, 0.0012), surf(u, zc, 0.0112)
            return L(p), (L(q) - L(p)).normalized()
        flat = storm_logo(m, size, tier, cloth=True)
        out.append(P(wrapped(flat, on_cape, "ct.cape-logo"), "cape", 30.0))
    out += clasps_and_chain(m, tier, **(clasps or {}))
    return out


def clasps_and_chain(m, tier, z=1.286, degrees=30.0, g=0.0235, sag=0.050, chain_g=(0.0215, 0.0260)):
    """The cape's clasps on the chest below the gorget, inside the cops: plain discs with the bolt below rare, the storm
    logo from rare; a gold chain between them from rare."""
    out = []
    clasp = IM("ct.clasp")
    for side in (1, -1):
        clasp.merge(storm_logo(m, 0.066, tier, plain=tier < 2), chest(z, g, degrees=side * degrees, out=0.0))
    out.append(P(clasp, "trunk", 30.0))
    if tier >= 2:
        chain = IM("ct.chain")
        pts = []
        for i in range(15):
            s = i / 14
            theta = degrees - 2 * degrees * s
            zz = z - 0.004 - sag * math.sin(math.pi * s) ** 1.2
            k = int(round(theta / 360 * G.COUNT)) % G.COUNT
            pts.append(L(G.trunk_point(zz, k, chain_g[0] if 0.08 < s < 0.92 else chain_g[1], hull=True)))
        for i, (a, b) in enumerate(zip(pts, pts[1:])):
            mid = (a + b) / 2
            d = (b - a).normalized()
            frame = d.to_track_quat("X", "Z").to_matrix().to_4x4() @ ROT("X", 90 * (i % 2))
            frame.translation = mid
            K.torus(chain, (b - a).length * 0.50, 0.0021, m["gold"], seg=12, around=6, matrix=frame @ Matrix.Diagonal((1.0, 0.58, 1.0, 1.0)))
        out.append(P(chain, "trunk", 30.0))
    return out


# ------------------------------------------------------------------------------------------------ the types

def full_plate(ctx, tier):
    m = materials(tier)
    out = rt13.plate_linings(ctx, m)
    plates = IM("rt.cuirass")
    rt13.cuirass(m, tier, plates)
    out.append(P(plates, "trunk"))
    neck = IM("ct.collar")
    rt13.collar(m, min(tier, 2), neck)
    out.append(P(neck, "trunk"))
    out += [p for p in rt13.arms_and_legs(m, tier) if p["im"].name not in ("rt.spaulder", "rt.tasset")]
    out.append(rt13.gauntlet_cuffs(m, tier))
    out += pauldrons(m, tier)
    out.append(tassets(m, tier))
    out.append(greave_cuffs(m, tier))
    if tier >= 1:
        out += sun_wings(m, tier)
    out.append(chest_bolt(m, tier, height=0.190, zc=1.170))
    out += gauntlets(ctx, m["steel"])
    out += sabatons(ctx, m["steel"])
    # to mid-thigh (below the tassets), so the lining between the legs is covered with no tabard over it
    out += rt13.mail_skirt(m["steel"], 0.905, 0.650, 0.0170, 12, 0.10, name="ct.mail-skirt", seat=True)
    out.append(rt13.coif(ctx, m, tier, m["steel"], cape=False))
    out.append(crested_helm(ctx, m, tier))
    out += cape(m, tier)
    return out


def bolt_on(m, tier, g, height=0.170, zc=1.165, name="ct.chest-bolt"):
    """The bolt laid on a coat's front (a ring rule g(degrees, z) of the trunk), not a breastplate."""
    def onto(x, z):
        zz = zc + z
        c = body.TORSO(min(max(zz, 0.78), 1.36))[3]
        p0 = G.trunk_point(zz, 0, g(0.0, zz), hull=True)
        r = max(c - p0.y, 0.05)
        theta = math.degrees(math.asin(max(min(x / r, 0.95), -0.95)))
        k = theta / 360 * G.COUNT
        k0 = math.floor(k)
        f = k - k0
        a = G.trunk_point(zz, int(k0) % G.COUNT, g(theta, zz), hull=True)
        b = G.trunk_point(zz, int(k0 + 1) % G.COUNT, g(theta, zz), hull=True)
        p = a.lerp(b, f)
        out = Vector((p.x, p.y - c, 0.0)).normalized()
        return L(p), out
    flat = IM(name)
    F.plate_xz(flat, bolt_outline(height), 0.0045, 0.0012, m["rune"] if tier >= 4 else m["bolt"])
    if tier == 3:
        s = height / 23.0
        K.gem(flat, (3.0 * s, -0.0040, 9.5 * s), 0.0080, facets=8, mat=m["gem"], back=False, axis_matrix=ROT("X", 90))
    return P(wrapped(flat, onto), "trunk", 30.0)


CHAIN_LEFT_OUT = {"rt.tabard", "rt.belt", "rt.tabard-badge", "rt.knee-wing", "rt.elbow-wing", "rt.helm", "rt.pauldron", "rt.collar", "rt.spaulder"}


def keep(parts, also=()):
    return [p for p in parts if "obj" in p or (p["im"].name not in CHAIN_LEFT_OUT and p["im"].name not in also)]


def chainmail(ctx, tier):
    """Roundtable's chain (the coif and its mantle, the hauberk, the split skirt, sleeves, chausses, leather gloves and
    boots) in the Church's materials, with its jagged spaulders, the sun wings from uncommon, the bolt on the chest, the
    cape fastened below the coif's mantle."""
    m = materials(tier)
    out = keep(rt13.chainmail(ctx, tier), also={"rt.mail-belt"})    # the belt hid under the mail but for an end at the hip
    out += pauldrons(m, tier)          # the cop too: over the mail's shoulder, which shows under the mantle's edge in a step
    if tier >= 1:
        out += sun_wings(m, tier)
    out.append(bolt_on(m, tier, lambda d, z: 0.0110 + 0.038 * smoothstep(1.170, 1.085, z) * front(d, 1.2), height=0.150, zc=1.150))
    out += cape(m, tier, clasps=dict(z=1.236, degrees=27.0, g=0.0150, sag=0.034, chain_g=(0.0140, 0.0160)))
    return out


def splint_mail(ctx, tier):
    """Roundtable's splints over the quilted coat in the Church's materials, with the Church's pauldrons, sun wings,
    greave cuffs, the bolt on the chest, the crested helmet over the coif and the cape."""
    m = materials(tier)
    out = keep(rt13.splint_mail(ctx, tier))
    neck = IM("ct.collar")
    rt13.collar(m, min(tier, 2), neck)
    out.append(P(neck, "trunk"))
    out += pauldrons(m, tier)
    if tier >= 1:
        out += sun_wings(m, tier)
    out.append(greave_cuffs(m, tier, top=0.172, low=0.122))
    out.append(bolt_on(m, tier, lambda d, z: 0.0140 + 0.038 * smoothstep(1.170, 1.085, z) * front(d, 1.2)))
    out.append(rt13.coif(ctx, m, tier, m["steel"], cape=False))
    out.append(crested_helm(ctx, m, tier))
    out += cape(m, tier)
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
