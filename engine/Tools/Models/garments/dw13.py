# dw13.py: Dwarven armour (GM3 step 13, the manager's scratch): the old game's Dwarven, "thick, blocky, riveted": bronze
# trim (forge STYLE), a row of studs along the hem and a double chevron on the chest (FA armorDecor), the hexagon mark
# with its mountains and anvil (FA LOGOS), the horned helmet on heavy armour (FA HELMETS, the user's Q66: open-faced,
# hair hidden, so over a mail coif); chainmail keeps the coif alone (Q66, the old game's chain). Built from Roundtable's
# approved pieces (Q68) in Dwarven materials, with Roundtable's own (great helm, tabard, crowned collar, round cops)
# left out. One shape, more finish: steel at common, bronze from uncommon, the mark and gold studs from rare, red
# stones and gilt horns from epic, the runes' light at legendary.
import math

from mathutils import Matrix, Vector

import body
import forge as F
import fitkit as G
import itemkit as K
import rt13
from arm13 import P, gauntlets, part, sabatons
from fitkit import L, arm, arm_at, both, chest, front, leg, plate, trunk
from itemkit import IM, MOVE, ROT, smoothstep

MAKER = "dwarven"
LADDER = [("iron", "wool", "boiled-leather"), ("damascus-steel", "boiled-leather", "iron"), ("blacksteel", "shadowhide", "blacksteel"),
          ("vulcan-alloy", "drakehide", "vulcan-alloy"), ("star-metal", "woven-starlight", "star-metal")]
rt13.MAKER = MAKER          # Roundtable's builders make their pieces in this maker's materials
rt13.LADDER = LADDER
rt13.CHAUSSES_OVER = 0.0045   # the chausses clear of the lining over the shorts (seen in the guard's wide stance)
K.material("dw.gold", "#f0c860", "#a8782c", band=0.30, shine=("#fff2c0", 0.40, 0.40))
K.material("dw.horn", "#efe6d0", "#b9ab8a", band=0.30)

# the user's Q75: bulkier everywhere (plates further off and squarer, thicker, rolled and riveted edges; big layered
# pauldrons; massive bracers, gauntlets and boots; a deep, squared breastplate), keeping the mail skirt
BULK_PLATE = dict(trunk=0.020, deep=0.014, square=0.012, limb=0.0110, limb_square=0.0060, thick=1.9, roll=0.0050, rivet=0.0034,
                  rivet_every=5)


# the helmet's size over the coif: bigger on the bulkier body (Q75)
HELM_OUT = 0.0070


def bulky(m, **more):
    return G.bulk(**dict(BULK_PLATE, roll_mat=m["band"], rivet_mat=m["stud"], **more))


ROUNDTABLE_ONLY = {"rt.helm", "rt.tabard", "rt.belt", "rt.tabard-badge", "rt.pauldron", "rt.collar", "rt.channel", "rt.tasset", "rt.mail-skirt",
                   "rt.mail-skirt-apron", "rt.mail-skirt-tail", "rt.mail-belt"}


def materials(tier):
    m = rt13.materials(tier)
    m["bronze"] = m["plates"].m("trim")
    m["wrap"] = m["plates"].m("wrap")
    m["stud"] = m["steel"] if tier == 0 else m["bronze"] if tier == 1 else "dw.gold"
    m["band"] = m["steel"] if tier == 0 else m["bronze"] if tier < 3 else "dw.gold"
    return m


def without_roundtable(parts):
    return [p for p in parts if "obj" in p or p["im"].name not in ROUNDTABLE_ONLY]


from marks13 import dwarven_mark, glyph_lines, rune_material, rune_tubes


# ------------------------------------------------------------------------------------------------ on the breastplate

def breast_ring(z_front, e):
    """The breastplate's outer ring through a height at the front (Roundtable's breast rules)."""
    keel, breast_g, breast_z, fill = rt13.breast_rules()
    t = (z_front - 1.078) / (1.316 - 1.078)
    return trunk(lambda degrees: breast_z(t, degrees), lambda degrees: breast_g(t) + 0.0036 + e + fill(t) * front(degrees, 1.2), keel=keel(t))


def on_breast(x, z, e=0.0010):
    """A point on the breastplate's front at a built x and a modelled front height."""
    pts, c = breast_ring(z, e)
    ahead = [p for p in pts if p.y < c.y]
    ahead.sort(key=lambda p: p.x)
    for a, b in zip(ahead, ahead[1:]):
        if a.x <= x <= b.x:
            s = (x - a.x) / (b.x - a.x) if b.x > a.x else 0.0
            return a.lerp(b, s)
    return min(ahead, key=lambda p: abs(p.x - x))


def chevrons(m, tier):
    """The double chevron across the chest (FA armorDecor: "l1.5 -2 l1.5 2 l1.5 -2 l1.5 2")."""
    im = IM("dw.chevrons")
    for dz in (0.0, -0.024):
        zig = []
        for j in range(5):
            x = -0.054 + 0.027 * j
            z = 1.150 + dz + (0.020 if j % 2 else 0.0)
            zig.append((x, z))
        dense = []
        for (x0, z0), (x1, z1) in zip(zig, zig[1:]):
            dense += [(x0 + (x1 - x0) * s / 6, z0 + (z1 - z0) * s / 6) for s in range(6)]
        dense.append(zig[-1])
        K.tube(im, [on_breast(x, z) for x, z in dense], 0.0046, seg=8, mat=m["stud"], flat=0.45)
    return P(im, "trunk")


def breast_mark(m, tier):
    im = IM("dw.breast-mark")
    p = on_breast(0.0, 1.208, 0.0020)
    q = on_breast(0.0, 1.226, 0.0020)
    lean = math.degrees(math.atan2(-(q.y - p.y), q.z - p.z))
    im.merge(dwarven_mark(m, 0.072, tier), MOVE(p.x, p.y, p.z) @ ROT("X", lean))
    return P(im, "trunk")


def rivet_row(im, ring, every, m, radius=0.0036):
    pts, c = ring
    for p in pts[::every]:
        d = Vector((p.x - c.x, p.y - c.y, 0.0)).normalized()
        K.bead(im, p + d * 0.0010, radius, m["stud"], seg=8)


def plate_rivets(m, tier):
    """Rows of rivets: along the breastplate's foot, the fauld's lames."""
    im = IM("dw.rivets")
    rivet_row(im, breast_ring(1.086, 0.0004), 3, m)
    return P(im, "trunk")


def hem_studs(m, tier, z, g, every=3, rule="hanging", name="dw.studs"):
    """FA's row of studs along the hem."""
    im = IM(name)
    rivet_row(im, trunk(z, g, hull=True), every, m, radius=0.0042)
    return P(im, rule)


def skirt_studs(m, top, hem, g, flare, lift=0.010, out=0.0045):
    """FA's row of studs along a mail skirt's hem (rt13.mail_skirt's shape): on the halves, the apron and the tail."""
    def at(degrees, gg, fx, fy, margin):
        k = int(round(degrees / 360 * G.COUNT)) % G.COUNT
        p = G.trunk_point(top, k, gg, hull=True)
        cy = body.TORSO(top)[3]
        z = hem + lift
        f = flare * smoothstep(top, hem, z)
        p = Vector((p.x * (1 + f * fx), cy + (p.y - cy) * (1 + f * fy), z))
        return L(G.clear_legs(p, margin))
    halves = IM("dw.hem")
    for j in range(15):
        K.bead(halves, at(14.0 + (166.0 - 14.0) * j / 14, g + out, 1.0, 0.7, 0.020 + out), 0.0040, m["stud"], seg=8)
    hanging = IM("dw.hem-apron")
    for j in range(5):
        K.bead(hanging, at(-18.0 + 36.0 * j / 4, g + 0.0055 + out, 0.5, 1.0, 0.026 + out), 0.0040, m["stud"], seg=8)
        K.bead(hanging, at(162.0 + 36.0 * j / 4, g + 0.0055 + out, 0.5, 1.0, 0.026 + out), 0.0040, m["stud"], seg=8)
    return [P(both(halves), "side-skirt", 40.0), P(hanging, "hanging", 40.0)]


# ------------------------------------------------------------------------------------------------ the shoulders

def pauldrons(m, tier, rule_dome="mix:shoulder.{s}=0.15,upper_arm.{s}=0.85"):
    """Big layered pauldrons (Q75): an eight-sided dome, its corners banded and its facets studded, over three riveted
    lames down the upper arm; a gold boss and a red stone from epic. Inside bulky(): the lames stand out with the arm's
    plates."""
    out = []
    shoulder = IM("dw.pauldron")
    p, tangent, n, b = arm_at(0.09)
    big = (1.04 + 0.04 * max(tier - 1, 0)) * (body.ARM_RADII(0.10)[0] / 0.046) ** 0.5
    radius, tall = 0.118 * big, 0.082 * big
    centre = L(p) + Vector((0.016 + G.BULK["limb"], 0.0, -0.016))
    lay = MOVE(*centre) @ ROT("Y", 30) @ ROT("Z", 22.5)
    thick = 0.0050 * G.BULK["thick"]
    outer = [(radius * math.sin(math.radians(a)), tall * math.cos(math.radians(a)) ** 0.8) for a in range(0, 91, 10)]
    outer[0] = (0.0, tall)
    inner = [(max(r - thick, 0.0), z - thick) for r, z in reversed(outer)]
    inner[-1] = (0.0, tall - thick)
    K.lathe(shoulder, outer + inner, seg=8, mat=m["steel"], axis_matrix=lay)
    corners = [lay @ Vector((radius * math.cos(2 * math.pi * k / 8), radius * math.sin(2 * math.pi * k / 8), -0.0010)) for k in range(9)]
    K.tube(shoulder, corners, 0.0058, seg=8, mat=m["band"], caps=False)
    for k in range(8):
        # the facets' corners ridged from the rim to the top
        a = 2 * math.pi * k / 8
        ridge = [lay @ Vector((radius * math.sin(math.radians(d)) * math.cos(a) * 1.005, radius * math.sin(math.radians(d)) * math.sin(a) * 1.005,
                               tall * math.cos(math.radians(d)) ** 0.8)) for d in range(88, 20, -8)]
        K.tube(shoulder, ridge, 0.0030, seg=6, mat=m["band"])
        a = 2 * math.pi * (k + 0.5) / 8
        for d in (40, 70):
            r = radius * math.sin(math.radians(d)) * math.cos(math.pi / 8) + 0.0010
            K.bead(shoulder, lay @ Vector((r * math.cos(a), r * math.sin(a), tall * math.cos(math.radians(d)) ** 0.8)), 0.0046, m["stud"], seg=8)
    K.bead(shoulder, lay @ Vector((0.0, 0.0, tall + 0.002)), 0.0130 if tier >= 3 else 0.0100, "dw.gold" if tier >= 3 else m["band"], seg=12)
    if tier >= 3:
        K.gem(shoulder, lay @ Vector((0.0, 0.0, tall + 0.012)), 0.0080, facets=6, mat=m["gem"], back=False, axis_matrix=lay.to_3x3().to_4x4())
    out.append(P(both(shoulder), rule_dome))
    lames = IM("dw.spaulder")
    for i in range(3):
        s0 = 0.150 + 0.058 * i
        g = 0.036 - 0.005 * i

        def lame(t, e, s0=s0, g=g):
            return arm(s0 + 0.074 * t, g + 0.0035 * t + e, arc=(-125, 125), count=30)
        plate(lames, lame, 8, m["steel"], m["trim"], ("end",), closed=False, wide=0.20)
    out.append(P(both(lames), "arm"))
    return out


# ------------------------------------------------------------------------------------------------ the helmet

def horned_helm(ctx, m, tier):
    """FA's horned helmet (Q66: open-faced, over the coif that hides the hair): an eight-sided dome riveted to a broad
    brow band, a nasal, two ivory horns curving out and up; bronze ridges from uncommon; the mark on the brow from rare;
    gilt horn tips and a red stone from epic; the runes' light at legendary."""
    from arm13 import Head
    head = Head(ctx)
    box = head.box
    h = box["z1"] - box["z0"]
    brow = box["z0"] + h * 0.70 - 0.010
    top = box["z1"] + 0.032
    g = 0.0235 + HELM_OUT
    cy = head.cy
    im = IM("dw.helm")
    facets = 8
    angles = [360.0 * (k + 0.5) / facets for k in range(facets)]

    def radius_at(z, degrees):
        return max(head.radius(z, degrees), 0.0)
    # the dome: rings at the facets' corners, following the skull and closing over it
    rows = 9
    rings = []
    for j in range(rows):
        s = 0.90 * j / (rows - 1)
        z = brow + (top - brow) * math.sin(s * math.pi / 2) ** 1.25
        ring = []
        for a in angles:
            r = max(radius_at(min(z, box["z1"] - 0.002), a), 0.0) + g
            r *= max(math.cos(s * math.pi / 2) ** 0.45, 0.0) if s > 0.55 else 1.0
            t = math.radians(a)
            ring.append(Vector((r * math.sin(t), cy - r * math.cos(t), z)))
        rings.append(ring)
    made = [im.add(r) for r in rings]
    for a, b in zip(made, made[1:]):
        im.bridge(a, b, m["steel"])
    im.fan(made[-1], (0.0, cy, top + 0.004), m["steel"])
    lip = im.add([Vector((p.x * 0.93, cy + (p.y - cy) * 0.93, p.z)) for p in rings[0]])
    im.bridge(lip, made[0], m["steel"])
    # the ridges on the facets' corners, down to the band
    apex = Vector((0.0, cy, top + 0.004))
    for k in range(facets):
        line = [rings[j][k] for j in range(1, rows)]
        line.append(line[-1].lerp(apex, 0.55))
        K.tube(im, line, 0.0036, seg=6, mat=m["band"], caps=True)
    K.bead(im, apex, 0.0100, m["band"], seg=12)
    # the brow band: broad, riveted
    band = IM("band")

    def band_ring(t, e):
        z = brow - 0.006 + 0.036 * t
        pts = []
        for k in range(48):
            a = 360.0 * k / 48
            r = radius_at(min(z, box["z1"] - 0.01), a) + g + 0.0045
            ta = math.radians(a)
            pts.append(Vector(((r + e) * math.sin(ta), cy - (r + e) * math.cos(ta), z)))
        return pts, Vector((0.0, cy, z))
    plate(band, band_ring, 4, m["band"], None, ("start", "end"), thick=0.0040)
    pts, c = band_ring(0.5, 0.0046)
    for p in pts[::3]:
        d = Vector((p.x, p.y - cy, 0.0)).normalized()
        K.bead(band, p + d * 0.0006, 0.0034, m["stud"] if tier else m["steel"], seg=8)
    im.merge(band)
    # the nasal
    nose = []
    for j in range(8):
        z = brow + 0.010 - (0.074 * j / 7)
        r = radius_at(z, 0.0) + g * (0.55 + 0.45 * (1 - j / 7)) + 0.004
        nose.append(Vector((0.0, cy - r, z)))
    K.tube(im, nose, [0.0072 + 0.0026 * (j / 7) ** 2 for j in range(8)], seg=8, mat=m["band"], flat=0.42, reference=(0, 1, 0))
    # the horns
    for side in (1, -1):
        a = math.radians(side * 84.0)
        z = brow + 0.040
        r = radius_at(z, side * 84.0) + g
        base = Vector((r * math.sin(a), cy - r * math.cos(a), z))
        out_dir = Vector((math.sin(a), -math.cos(a), 0.0)).normalized()
        grow = 1.0 + 12 * HELM_OUT
        p0 = base - out_dir * 0.006
        p1 = base + out_dir * 0.090 * grow + Vector((0, -0.004, 0.006))
        p2 = base + out_dir * 0.118 * grow + Vector((0, -0.022, 0.118 * grow))
        count = 18
        path = [(p0 * (1 - u) ** 2 + p1 * 2 * u * (1 - u) + p2 * u ** 2) for u in [i / (count - 1) for i in range(count)]]
        radii = [0.0175 * (1 + 10 * HELM_OUT) * (1 - i / (count - 1)) ** 0.85 + 0.0016 for i in range(count)]
        tip = 14 if tier >= 3 else count
        K.tube(im, path[:tip], radii[:tip], seg=12, mat="dw.horn", caps=tip == count)
        if tier >= 3:
            K.tube(im, path[tip - 1:], radii[tip - 1:], seg=12, mat="dw.gold")
            for u in (0.18, 0.40):
                i = int(u * (count - 1))
                d = (path[i + 1] - path[i - 1]).normalized()
                K.torus(im, radii[i] + 0.0010, 0.0024, "dw.gold", seg=20, around=6,
                        matrix=MOVE(*path[i]) @ d.to_track_quat("Z", "Y").to_matrix().to_4x4())
        # the horn's socket: a riveted collar on the dome
        K.torus(im, radii[1] + 0.0020, 0.0034, m["band"], seg=20, around=6,
                matrix=MOVE(*(base + out_dir * 0.004)) @ out_dir.to_track_quat("Z", "Y").to_matrix().to_4x4())
    if tier >= 2:
        z = brow + 0.042
        r = radius_at(z, 0.0) + g + 0.0010
        p = Vector((0.0, cy - r, z))
        im.merge(dwarven_mark(m, 0.036, tier), MOVE(*p) @ ROT("X", -12))
    if tier >= 4:
        # a rune on each facet but the front (the mark) and the horns': laid on the facet's tangent plane at its middle
        # row, so it stays outside the convex dome
        for k in range(facets):
            mid_angle = (360.0 * (k + 1) / facets) % 360.0
            if min(abs(mid_angle - a) for a in (0.0, 360.0, 90.0, 270.0)) < 1.0:
                continue
            at = [(rings[j][k] + rings[j][(k + 1) % facets]) / 2 for j in (3, 4, 5)]
            q = at[1]
            side_dir = (rings[4][(k + 1) % facets] - rings[4][k]).normalized()
            up_dir = (at[2] - at[0]).normalized()
            out_dir = side_dir.cross(up_dir).normalized()
            if out_dir.dot(Vector((q.x, q.y - cy, 0.0))) < 0:
                out_dir = -out_dir
            height = min((at[2] - at[0]).length * 0.85, 0.024)
            rune_tubes(im, glyph_lines(k * 2, lambda x, y, q=q, o=out_dir, s_=side_dir, u_=up_dir: q + o * 0.0024 + s_ * x + u_ * y, height),
                       rune_material(tier), radius=0.0013)
    return P(im, "head", 30.0)


# ------------------------------------------------------------------------------------------------ the belt and skirt

def belt(m, tier, z0, z1, g, hull=False):
    """A broad leather belt, studded, its buckle bronze (the mark on it from rare). g: a gap, or a gap by degrees round."""
    im = IM("dw.belt")
    gap = g if callable(g) else (lambda degrees: g)
    plate(im, lambda t, e: trunk(z0 + (z1 - z0) * t, lambda d: gap(d) + e, hull=hull), 4, m["wrap"], None, (), thick=0.0040)
    buckle = IM("buckle")
    w, hgt = 0.030, (z1 - z0) / 2 + 0.008
    F.plate_xz(buckle, K.rounded([(-w, -hgt), (w, -hgt), (w, hgt), (-w, hgt)], 0.004), 0.0050, 0.0012, m["band"])
    if tier >= 2:
        buckle.merge(dwarven_mark(m, 0.042, tier), MOVE(0.0, -0.0040, 0.0))
    else:
        F.plate_xz(buckle, K.rounded([(-w * 0.55, -hgt * 0.55), (w * 0.55, -hgt * 0.55), (w * 0.55, hgt * 0.55), (-w * 0.55, hgt * 0.55)], 0.003),
                   0.0060, 0.0010, m["steel"])
    im.merge(buckle, chest((z0 + z1) / 2, gap(0.0) + 0.004, out=0.0))
    pts, c = trunk((z0 + z1) / 2, lambda d: gap(d) + 0.0040, hull=hull)
    for p in pts[::4]:
        d = Vector((p.x - c.x, p.y - c.y, 0.0)).normalized()
        if d.y > -0.85:
            K.bead(im, p + d * 0.0008, 0.0034, m["stud"], seg=8)
    return P(im, "trunk")


# ------------------------------------------------------------------------------------------------ the types

def cuffs(m, tier, liner=False):
    """Massive bell cuffs over the gauntlets' wrists (Q75); with a liner (splint mail, which has no vambrace under them),
    a plain plate round the wrist inside the bell, so the wrist doesn't show in it."""
    cuff = IM("dw.cuff")
    plate(cuff, lambda t, e: arm(0.880 + 0.090 * t, 0.0130 + 0.0170 * t ** 1.3 + e), 7, m["steel"], m["trim"], ("end",), wide=0.30)
    if liner:
        with G.bulk(roll=0.0, rivet=0.0):
            plate(cuff, lambda t, e: arm(0.850 + 0.120 * t, 0.0040 + e), 6, m["steel"])
    return P(both(cuff), "bone:forearm.{s}")


def full_plate(ctx, tier):
    m = materials(tier)
    rt13.AVENTAIL_OUT = BULK_PLATE["trunk"]
    out = rt13.plate_linings(ctx, m)
    with bulky(m):
        plates = IM("rt.cuirass")
        rt13.cuirass(m, tier, plates)
        out.append(P(plates, "trunk"))
        out += [p for p in rt13.arms_and_legs(m, tier) if p["im"].name not in ("rt.spaulder", "rt.tasset")]
        out += [p for p in rt13.cops(m, tier) if p["im"].name != "rt.pauldron"]
        out.append(cuffs(m, tier))
        out += pauldrons(m, tier)
        out.append(chevrons(m, tier))
        out.append(plate_rivets(m, tier))
        if tier >= 2:
            out.append(breast_mark(m, tier))
        with G.bulk(roll=0.0, rivet=0.0):
            out.append(belt(m, tier, 0.968, 1.004, 0.0190))
    out += gauntlets(ctx, m["steel"], grow=0.0100)
    out += sabatons(ctx, m["steel"], grow=0.0120, top=0.135)
    out += rt13.mail_skirt(m["steel"], 0.905, 0.560, 0.0260, 16, 0.12, name="dw.mail-skirt", seat=True)
    out += skirt_studs(m, 0.905, 0.560, 0.0260, 0.12)
    out.append(rt13.coif(ctx, m, tier, m["steel"], cape=False))
    out.append(horned_helm(ctx, m, tier))
    return out


# chainmail's bulk is padding, not plate: the mail stands out over a thick quilted coat, rounder than the plate's
BULK_MAIL = dict(trunk=0.022, deep=0.010, limb=0.0105, thick=1.4)


def own_hands_and_feet(parts):
    """Roundtable's gloves and shoes left out (Dwarven's are bigger)."""
    return [p for p in parts if "obj" not in p or not p["obj"].name.startswith(("gauntlet", "sabaton"))]


def padded_coat(m, tier, hem, sleeve_end):
    """The thick quilted coat under the mail (Q75): its body, a skirt split beside the thighs showing below the mail's
    hem, sleeves showing at the cuffs. Inside bulky(): it stands out as the mail does."""
    from arm13 import mail
    out = []
    coat = IM("dw.coat")
    mail(coat, lambda t, e: trunk(1.320 + (0.905 - 1.320) * t, lambda d: 0.0020 + e, hull=True), 0.0, 1.0, 12, m["lining"], lip=0.0026)
    out.append(P(coat, "trunk", 40.0))
    skirt = IM("dw.coat-skirt")

    def half(t, e):
        z = 0.905 + (hem - 0.905) * t
        points = []
        for j in range(34):
            degrees = 4.0 + (176.0 - 4.0) * j / 33
            k = int(round(degrees / 360 * G.COUNT)) % G.COUNT
            p = G.trunk_point(0.905, k, 0.0060 + e, hull=True)
            cy = body.TORSO(0.905)[3]
            flare = 0.11 * smoothstep(0.905, hem, z)
            p = Vector((p.x * (1 + flare), cy + (p.y - cy) * (1 + flare * 0.7), z))
            points.append(L(G.clear_legs(p, 0.016 + e)))
        return points, L((0, body.TORSO(0.905)[3], z))
    mail(skirt, half, 0.0, 1.0, 9, m["lining"], lip=0.0030, closed=False)
    out.append(P(both(skirt), "side-skirt", 40.0))
    sleeves = IM("dw.coat-sleeve")
    mail(sleeves, lambda t, e: arm(0.055 + (sleeve_end - 0.055) * t, 0.0010 + 0.0040 * smoothstep(0.85, 1.0, t) + e, count=40), 0.0, 1.0, 18,
         m["lining"], lip=0.0024)
    out.append(P(both(sleeves), "arm", 40.0))
    return out


def leather_guards(m, tier):
    """Riveted leather shoulder guards over the mail (Q75): four lames from the shoulder's top down the upper arm,
    studded, edged in bronze from uncommon."""
    lames = IM("dw.leather-guard")
    for i in range(4):
        s0 = 0.035 + 0.052 * i
        g = 0.030 - 0.004 * i

        def lame(t, e, s0=s0, g=g):
            return arm(s0 + 0.068 * t, g + 0.0035 * t + e, arc=(-122, 122), count=28)
        plate(lames, lame, 6, m["wrap"], m["wrap"] if tier == 0 else m["band"], ("end",), closed=False, wide=0.22, thick=0.0050)
    return P(both(lames), "mix:shoulder.{s}=0.30,upper_arm.{s}=0.70")


def chainmail(ctx, tier):
    m = materials(tier)
    out = []
    with G.bulk(**BULK_MAIL):
        out += own_hands_and_feet(without_roundtable(rt13.chainmail(ctx, tier)))
        out += padded_coat(m, tier, 0.545, 0.970)
        out += rt13.mail_skirt(m["steel"], 0.905, 0.580, 0.0110, 15, 0.12, name="dw.mail-skirt", seat=True)
        out += skirt_studs(m, 0.905, 0.580, 0.0110, 0.12)
        with G.bulk(rivet=0.0032, rivet_mat=m["stud"], rivet_every=3):
            out.append(leather_guards(m, tier))
        # over the hauberk, which falls from the bust (its front stands 38 mm further out at the waist)
        out.append(belt(m, tier, 0.950, 0.990, lambda d: 0.0175 + 0.038 * front(d, 1.2), hull=True))
        if tier >= 2:
            plaque = IM("dw.plaque")
            plaque.merge(dwarven_mark(m, 0.090, tier), chest(1.205, 0.0150, out=0.002))
            out.append(P(plaque, "trunk"))
    out += gauntlets(ctx, m["wrap"], grow=0.0070)
    out += sabatons(ctx, m["wrap"], grow=0.0090, top=0.160)
    return out


def splint_mail(ctx, tier):
    m = materials(tier)
    rt13.AVENTAIL_OUT = BULK_PLATE["trunk"]
    out = []
    with bulky(m):
        parts = own_hands_and_feet(without_roundtable(rt13.splint_mail(ctx, tier)))
        out += [p for p in parts if "obj" in p or p["im"].name not in ("rt.spaulder", "rt.cuff")]
        out.append(cuffs(m, tier, liner=True))
        out += pauldrons(m, tier)
        with G.bulk(roll=0.0, rivet=0.0):
            # over the splints, which fall from the chest as the coat does
            out.append(belt(m, tier, 0.950, 0.990, lambda d: 0.0185 + 0.038 * front(d, 1.2), hull=True))
        if tier >= 2:
            plaque = IM("dw.plaque")
            plaque.merge(dwarven_mark(m, 0.080, tier), chest(1.215, 0.0175, out=0.003))
            out.append(P(plaque, "trunk"))
    out += gauntlets(ctx, m["steel"], grow=0.0100)
    out += sabatons(ctx, m["steel"], grow=0.0120, top=0.135)
    out.append(rt13.coif(ctx, m, tier, m["steel"], cape=False))
    out.append(horned_helm(ctx, m, tier))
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
