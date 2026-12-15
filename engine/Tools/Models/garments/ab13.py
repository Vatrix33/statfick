# ab13.py: Abyss's heavy armour (GM3 step 13, the manager's scratch). The user's answers (2026-12-12): Q86 a creature's
# carapace (curved, overlapping shell plates like an abyssal beast's hide, ridged, spines down the back and the arms);
# Q87 no cloth, bare metal; Q88 an open-faced helmet with one ridge of spikes from brow to nape, like a beast's spine.
# Q66: the helmet over a mail coif (the hair hidden); chainmail keeps the coif alone. Abyss makes no shields (only the
# Impshield masterwork, step 19). Built on Roundtable's approved linings, mail and splints (Q68) in Abyss's materials
# (the forge's STYLE: violet metal, a violet eye stone, black-violet leather, bone, the violet light), its own shell
# pieces over them. One shape, more finish, as its weapons' ladder (Q29): common the bare shell, its ridges and spines;
# uncommon rivets and thorns; rare violet metal in teeth along the shells' edges and the eye on the chest (a violet stone
# with a slit pupil); epic the spines and fangs of bone and the jagged star behind the eye; legendary fissures of violet
# light and the eye alight.
import math
import os

from mathutils import Matrix, Vector

import body
import forge as F
import fitkit as G
import itemkit as K
import rt13
import ct13
import ab
from arm13 import P, gauntlets, sabatons
from bb import mitred
from fitkit import L, arm, arm_at, both, front, leg, outer_only, plate, trunk
from itemkit import IM, MOVE, ROT, smoothstep

MAKER = "abyss"
LADDER = list(rt13.LADDER)
rt13.MAKER = MAKER          # Roundtable's builders make their pieces in this maker's materials
rt13.LADDER = LADDER


def materials(tier):
    m = rt13.materials(tier)
    plates = m["plates"]
    m["violet"] = plates.m("trim")
    m["dark"] = plates.m("dark")
    m["rune"] = plates.m("rune")
    m["bone"] = plates.m("accent")
    m["spine"] = m["bone"] if tier >= 3 else m["dark"]
    return m


def back(degrees, power=1.0):
    return front(degrees + 180.0, power)


def point(u, power=1.6):
    """A shell's pointed edge across 0..1: 1 at its middle, 0 at its ends."""
    return max(0.0, 1.0 - abs(2.0 * u - 1.0)) ** power


# ------------------------------------------------------------------------------------------------ spines and edges

SPINE_L, SPINE_R = 1.40, 1.20     # Q107 "more monstrous": every spine longer and thicker


def spine(im, base, out, lean, length, radius, mat, curl=0.50, count=9, seg=8, scale=True):
    """A beast's spine: from `base` along `out`, bending toward `lean` as it grows, tapering to a point."""
    if scale:
        length, radius = length * SPINE_L, radius * SPINE_R
    out = out.normalized()
    lean = (lean - out * lean.dot(out))
    lean = lean.normalized() if lean.length > 1e-6 else Vector((0.0, 0.0, 1.0))
    pts, radii = [], []
    for i in range(count):
        t = i / (count - 1)
        pts.append(base - out * 0.0025 + out * (length * t) + lean * (length * curl * t * t))
        radii.append(max(radius * (1.0 - t) ** 1.15, 0.00035))
    K.tube(im, pts, radii, seg=seg, mat=mat, reference=tuple(lean), caps=True)


def teeth(im, ring_at, n_teeth, depth, mat, thick=0.0016, closed=True):
    """A strip of violet teeth hanging from an edge: ring_at(s, drop) -> point, s 0..1 along the edge (`drop` lowers
    it); each tooth drops fast and rises slowly (the saw of its weapons)."""
    n = n_teeth * 6 + (0 if closed else 1)
    top, low = [], []
    for k in range(n):
        s = k / (n if closed else n - 1)
        top.append(ring_at(s, 0.0))
        low.append(ring_at(s, depth * ab.saw(s * n_teeth, 0.30)))
    rows = [top, low]

    def inward(p):
        return Vector((0.0, 0.0, 0.0))
    ct13.sheet(im, rows, lambda p: -_out_of(p) * thick, mat, closed=closed)


_CENTRES = {}


def _out_of(p):
    c = _CENTRES.get("c", Vector((0.0, 0.0, p.z)))
    d = Vector((p.x - c.x, p.y - c.y, 0.0))
    return d.normalized() if d.length > 1e-9 else Vector((0.0, -1.0, 0.0))


def trunk_at(z, degrees, g):
    k = int(round(degrees / 360.0 * G.COUNT)) % G.COUNT
    p = L(G.trunk_point(z, k, g, hull=True))
    q = L(G.trunk_point(z, k, g + 0.010, hull=True))
    return p, (q - p).normalized()


# ------------------------------------------------------------------------------------------------ the shell

THORAX = ((0.00, 0.40), (0.34, 0.72), (0.66, 1.00))   # the breast's three shells, as shares of its height
BANDS = (   # the abdomen's shells: top, bottom, growth at the top and at the edge, the front edge raised (legs), its point
    (1.100, 1.030, 0.0050, 0.0140, 0.000, 0.026),
    (1.050, 0.980, 0.0064, 0.0158, 0.000, 0.024),
    (1.000, 0.932, 0.0080, 0.0178, 0.004, 0.020),
    (0.952, 0.890, 0.0108, 0.0210, 0.012, 0.016),
    (0.908, 0.856, 0.0140, 0.0244, 0.030, 0.012),
)


def carapace(m, tier):
    """The breast's great shell and the abdomen's five overlapping shells, each bulging, its edge rolled and pointed
    at the back (and the upper ones at the front); a ridge down the front and the back; spines down the back. Rivets
    from uncommon; violet teeth along the edges from rare."""
    im = IM("ab.carapace")
    spines = IM("ab.spines")
    steel, trim = m["steel"], m["trim"]
    keel, breast_g, breast_z, fill = rt13.breast_rules()

    def bz(t, degrees):
        return breast_z(t, degrees) - (1 - t) ** 2 * 0.022 * back(degrees, 8)

    def breast(t, e):
        return trunk(lambda degrees: bz(t, degrees), lambda degrees: breast_g(t) + e + fill(t) * front(degrees, 1.2), keel=keel(t))
    # the thorax: three shells down the breast, each one's lower edge standing out over the next and drawn to a point
    segs = []
    for i, (t0, t1) in enumerate(THORAX):
        def seg(t, e, t0=t0, t1=t1, i=i):
            tt = t0 + (t1 - t0) * t
            out = 0.0072 * (1 - t) ** 1.5 - 0.0015 * t + 0.0034 * math.sin(math.pi * t)
            dip = (1 - t) ** 2 * 0.022 * (0.6 if i == 0 else 1.0)
            return trunk(lambda d: bz(tt, d) - dip * (front(d, 3) + back(d, 3)),
                         lambda d: breast_g(tt) + e + out + fill(tt) * front(d, 1.2), keel=keel(tt))
        plate(im, seg, 28, steel, None, ())
        segs.append(seg)
    rows = []
    for i, (z0, z1, g0, g1, arch, dip) in enumerate(BANDS):
        def zf(t, degrees, z0=z0, z1=z1, arch=arch, dip=dip, i=i):
            lower = z1 + arch * front(degrees, 10) - t * dip * (back(degrees, 3) + (front(degrees, 3) if i < 3 else 0.0))
            return z0 + (lower - z0) * t

        def band(t, e, zf=zf, g0=g0, g1=g1):
            return trunk(lambda degrees: zf(t, degrees), g0 + (g1 - g0) * t + 0.0060 * math.sin(math.pi * t) + e, keel=0.004, hull=False)
        plate(im, band, 9, steel, None, ())
        rows.append((band, zf))
    # the rolled edges: each shell's lower edge
    edges = [seg(0.0, 0.0016)[0] for seg in segs] + [band(1.0, 0.0016)[0] for band, _ in rows]
    for e in edges:
        K.tube(im, e + e[:1], 0.0034, seg=8, mat=trim, caps=False)
    # the ridges: a raised line down the middle front and back of every shell
    for degrees in (0.0, 180.0):
        k = int(round(degrees / 360 * G.COUNT)) % G.COUNT
        for seg in segs:
            K.tube(im, [seg(j / 10, 0.0030)[0][k] for j in range(1, 10)], 0.0074 if degrees == 0.0 else 0.0050, seg=8, mat=steel,
                   reference=(1.0, 0.0, 0.0), flat=0.42 if degrees == 0.0 else 0.55)
        for band, _ in rows:
            K.tube(im, [band(j / 6, 0.0024)[0][k] for j in range(1, 7)], 0.0044, seg=8, mat=steel, reference=(1.0, 0.0, 0.0), flat=0.55)
    # thorns at the front's sides on the two lower breast shells' edges, pointing out and down
    for i_seg, seg in enumerate(segs):
        for degrees in ((55.0, -55.0) if i_seg == 0 else (32.0, 62.0, -32.0, -62.0)):
            k = int(round(degrees / 360 * G.COUNT)) % G.COUNT
            p = seg(1.0, 0.0016)[0][k]
            q = seg(1.0, 0.0116)[0][k]
            spine(spines, p, (q - p).normalized() * 0.80 + Vector((0.0, 0.0, -0.45)), Vector((0.0, 0.0, -1.0)), 0.036 if i_seg else 0.030, 0.0068,
                  m["spine"], curl=0.25)
    # spines down the back: one on each shell
    for seg, length in zip(segs, (0.060, 0.066, 0.052)):
        p = seg(0.45, 0.0010)[0][G.COUNT // 2]
        q = seg(0.45, 0.0110)[0][G.COUNT // 2]
        spine(spines, p, (q - p).normalized() * 0.70 + Vector((0.0, 0.0, 0.72)), Vector((0.0, 0.0, 1.0)), length, 0.0110, m["spine"], curl=0.30)
    for (band, zf), size in zip(rows, (0.054, 0.048, 0.042, 0.036, 0.030)):
        p = band(0.55, 0.0010)[0][G.COUNT // 2]
        q = band(0.55, 0.0110)[0][G.COUNT // 2]
        spine(spines, p, (q - p).normalized() * 0.70 + Vector((0.0, 0.0, 0.72)), Vector((0.0, 0.0, 1.0)), size, 0.0095, m["spine"], curl=0.30)
    if tier >= 1:
        # rivets along each shell's top, where it slips under the one above
        for band, _ in rows:
            ring = band(0.22, 0.0012)[0]
            for q in ring[4::10]:
                K.bead(im, q, 0.0026, m["edge"] if tier == 1 else m["violet"], seg=8)
    if tier >= 2:
        # violet teeth along every edge
        for e in edges:
            centre = sum(e, Vector()) / len(e)
            _CENTRES["c"] = centre

            def ring_at(s, drop, e=e):
                f = s * len(e)
                k0 = int(math.floor(f)) % len(e)
                k1 = (k0 + 1) % len(e)
                p = e[k0].lerp(e[k1], f - math.floor(f))
                return p - Vector((0.0, 0.0, drop)) + _out_of(p) * 0.0006
            teeth(im, ring_at, 32, 0.0120, m["violet"])
    return [P(im, "trunk", 30.0), P(spines, "trunk", 40.0)]


def gorget(m, tier):
    im = IM("ab.gorget")

    def ring(t, e):
        def z(degrees):
            low = 1.322 - 0.052 * front(degrees, 2.2) - 0.012 * back(degrees, 2) - 0.018 * abs(math.sin(math.radians(degrees))) ** 3
            return low + (1.362 - low) * t
        return trunk(z, 0.0135 + 0.0030 * t + 0.0020 * math.sin(math.pi * t) + e)
    plate(im, ring, 12, m["steel"], m["trim"], ("start",), wide=0.20)
    neck = IM("ab.collar")
    rt13.collar(m, min(tier, 2), neck)
    return [P(im, "trunk"), P(neck, "trunk")]


# ------------------------------------------------------------------------------------------------ the chest's eye

def eye_piece(m, tier, size=0.064, name="ab.eye"):
    """Flat (XZ, the face toward -Y), its back at y 0: the almond seat in violet metal with the slit-pupil stone from
    rare; the jagged star behind it and two fangs of bone below from epic; at legendary fissures of violet light
    running out from it (the stone alight)."""
    flat = IM(name)
    if tier >= 3:
        F.plate_xz(flat, ab.star(size * 0.95, points=9, inner=0.46), 0.0016, 0.0004, m["dark"], y=-0.0008)
        for side in (-1, 1):
            outline = ab.thorn(size * 0.55, hook=0.12, wide=0.36)
            F.plate_xz(flat, [(-x * side, -z) for x, z in outline], 0.0030, 0.0008, m["bone"], y=-0.0022,
                       matrix=MOVE(side * size * 0.26, 0, -size * 0.18) @ ROT("Y", -side * 14))
    if tier >= 4:
        for a, b in (((size * 0.45, 0.004), (size * 1.30, 0.030)), ((-size * 0.45, 0.004), (-size * 1.25, -0.022)),
                     ((size * 0.30, -0.012), (size * 0.95, -0.070)), ((-size * 0.25, 0.016), (-size * 0.80, 0.072))):
            pts = ab.crack(a, b, kinks=4, amp=0.004)
            F.plate_xz(flat, mitred(pts, 0.0026), 0.0012, 0.0003, m["dark"], y=-0.0006)
            F.plate_xz(flat, mitred(pts, 0.0012), 0.0012, 0.0003, m["rune"], y=-0.0014)
    long, tall = size, size * 0.60
    F.plate_xz(flat, ab.almond(long, tall, n=9), 0.0040, 0.0012, m["violet"], y=-0.0036)
    radius = tall * 0.40
    K.gem(flat, (0.0, -0.0058, 0.0), radius, facets=10, mat=m["gem"], back=False, height=0.40, table=0.72, axis_matrix=ROT("X", 90))
    slit = [(x, z) for z, x in ab.almond(radius * 1.30, radius * 0.36)]
    F.plate_xz(flat, slit, 0.0008, 0.0002, m["dark"], y=-(0.0058 + radius * 0.40 + 0.0004))
    return flat


def chest_eye(m, tier, zc=1.190):
    def breast(x, z):
        p = ct13.on_breast(x, zc + z, 0.0036)
        q = ct13.on_breast(x, zc + z, 0.0136)
        return p, (q - p).normalized()
    return P(ct13.wrapped(eye_piece(m, tier), breast), "trunk", 30.0)


def coat_eye(m, tier, g, zc=1.165, size=0.056):
    """The eye laid on a coat's front (a ring rule g(degrees, z) of the trunk)."""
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
        return L(p), Vector((p.x, p.y - c, 0.0)).normalized()
    return P(ct13.wrapped(eye_piece(m, tier, size), onto), "trunk", 30.0)


# ------------------------------------------------------------------------------------------------ the shoulders

SHOULDER = 1.45     # Q113: the crab shells half again as big


def pauldrons(m, tier):
    """A crab's shell on the shoulder: an egg-shaped dome with a ridge from front to back carrying three spines, over
    three lames whose lower edges come to a point outward; thorns on the lames' points from uncommon, violet teeth on
    the dome's rim from rare."""
    out = []
    steel, trim = m["steel"], m["trim"]
    shoulder = IM("ab.pauldron")
    spines = IM("ab.pauldron-spines")
    p, tangent, n, b = arm_at(0.09)
    big = (body.ARM_RADII(0.10)[0] / 0.046) ** 0.5
    grow = SHOULDER
    radius, tall = 0.096 * big * grow, 0.070 * big * grow
    centre = L(p) + Vector((0.010 + 0.030 * (grow - 1.0), 0.0, -0.010))
    lay = MOVE(*centre) @ ROT("Y", 23)
    prof = []
    for a in range(0, 96, 6):
        r = math.radians(a)
        prof.append((radius * math.sin(r), tall * math.cos(r) ** 0.85 if a < 90 else 0.0))
    prof[0] = (0.0, tall)
    inner = [(max(x - 0.0042, 0.0), z - 0.0042) for x, z in reversed(prof)]
    inner[-1] = (0.0, tall - 0.0042)
    K.lathe(shoulder, prof + inner, seg=48, mat=steel, axis_matrix=lay)
    K.torus(shoulder, radius, 0.0036, trim, seg=48, around=8, matrix=lay)

    def on_dome(a_deg, side_deg, lift=0.0):
        """A point of the dome: `a_deg` from its top, `side_deg` round its axis (0 the outer side... front -90, back
        90 in the lay frame's XY), with its outward direction."""
        a, s = math.radians(a_deg), math.radians(side_deg)
        x = radius * math.sin(a)
        z = tall * max(math.cos(a), 0.0) ** 0.85
        local = Vector((x * math.cos(s), x * math.sin(s), z))
        nrm = Vector((math.sin(a) * math.cos(s) / radius, math.sin(a) * math.sin(s) / radius, math.cos(a) / tall)).normalized()
        q = lay @ (local + nrm * lift)
        return q, (lay.to_3x3() @ nrm).normalized()
    # the ridge from front to back over the top, and its spines leaning back
    ridge = [on_dome(abs(a), 90.0 if a > 0 else -90.0, 0.0016)[0] for a in range(-78, 79, 6)]
    K.tube(shoulder, ridge, 0.0050, seg=8, mat=steel)
    for a, length in ((-30.0, 0.046), (4.0, 0.064), (38.0, 0.054)):
        q, nrm = on_dome(abs(a), 90.0 if a > 0 else -90.0, 0.0010)
        spine(spines, q, nrm, Vector((0.0, 1.0, 0.35)), length * big * (0.5 + 0.5 * grow), 0.0110 * big * (0.5 + 0.5 * grow), m["spine"], curl=0.40)
    # a pair of pincer-like hooks on the shell's outer side, curving toward each other
    for side_deg, toward in ((-30.0, 1.0), (30.0, -1.0)):
        q, nrm = on_dome(74.0, side_deg, 0.0010)
        other, _ = on_dome(74.0, side_deg + toward * 30.0, 0.0010)
        spine(spines, q, nrm * 0.85 + Vector((0.0, 0.0, -0.35)), (other - q).normalized(), 0.050 * big, 0.0125 * big, m["spine"],
              curl=0.75, count=11, scale=False)
    if tier >= 2:
        rim = [on_dome(90.0, s, 0.0)[0] for s in range(0, 360, 4)]
        c = sum(rim, Vector()) / len(rim)
        _CENTRES["c"] = c

        def ring_at(s, drop):
            f = s * len(rim)
            k0 = int(math.floor(f)) % len(rim)
            p = rim[k0].lerp(rim[(k0 + 1) % len(rim)], f - math.floor(f))
            d = p - c
            return p - lay.to_3x3() @ Vector((0.0, 0.0, drop)) + d.normalized() * 0.0030
        teeth(shoulder, ring_at, 26, 0.0120, m["violet"])
    out.append(P(both(shoulder), "mix:shoulder.{s}=0.15,upper_arm.{s}=0.85"))
    out.append(P(both(spines), "mix:shoulder.{s}=0.15,upper_arm.{s}=0.85", 40.0))
    lames = IM("ab.spaulder")
    thorns = IM("ab.spaulder-thorns")
    for i in range(3):
        s0 = 0.150 + 0.058 * i
        g = 0.0255 - 0.0040 * i
        depth = 0.020 + 0.006 * i

        def lame(t, e, s0=s0, g=g, depth=depth):
            return arm(s0 + 0.074 * t, g + 0.0030 * t + 0.0020 * math.sin(math.pi * t) + e, arc=(-122, 122), count=61,
                       lift=lambda d: -(t ** 2) * depth * point((d + 122) / 244))
        plate(lames, lame, 9, steel, None, (), closed=False)
        K.tube(lames, lame(1.0, 0.0010)[0], 0.0024, seg=8, mat=trim)
        if tier >= 1:
            tip = lame(1.0, 0.0020)[0][30]
            q = lame(1.0, 0.0120)[0][30]
            spine(thorns, tip, (q - tip) + Vector((0.0, 0.0, -0.006)), Vector((0.0, 0.0, -1.0)), 0.014, 0.0034, m["spine"], curl=0.30)
    out.append(P(both(lames), "arm"))
    if tier >= 1:
        out.append(P(both(thorns), "arm", 40.0))
    return out


# ------------------------------------------------------------------------------------------------ the limbs

def arm_shells(m, tier, extra=0.0, upper=True, elbow=True):
    """The left arm's shells, mirrored: three on the upper arm, the elbow's cop with a spine back, four down the
    forearm with a spine each on the back of the arm; each shell's lower edge rolled and pointed outward."""
    steel, trim = m["steel"], m["trim"]
    out = []
    if upper:
        im = IM("ab.rerebrace")
        sp = IM("ab.rerebrace-spines")
        for i in range(3):
            s0 = 0.300 + 0.058 * i

            def band(t, e, s0=s0):
                return arm(s0 + 0.074 * t, 0.0056 + extra + 0.0050 * t + 0.0045 * math.sin(math.pi * t) + e,
                           lift=lambda d: -(t ** 2) * 0.010 * max(0.0, math.cos(math.radians(d))) ** 3)
            plate(im, band, 8, steel, None, ())
            K.tube(im, band(1.0, 0.0008)[0] + band(1.0, 0.0008)[0][:1], 0.0028, seg=8, mat=trim, caps=False)
            p0 = band(0.5, 0.0026)[0]
            q0 = band(0.5, 0.0126)[0]
            k = 3          # 40 degrees round from the outer side toward the back
            spine(sp, p0[k], (q0[k] - p0[k]).normalized() * 0.75 + arm_at(0.40)[1] * 0.60, arm_at(0.40)[1], 0.030, 0.0068, m["spine"], curl=0.30)
        out += [P(both(im), "bone:upper_arm.{s}"), P(both(sp), "bone:upper_arm.{s}", 40.0)]
    if elbow:
        im = IM("ab.couter")
        sp = IM("ab.couter-spine")

        def couter(t, e):
            def g(degrees):
                behind = max(0.0, math.sin(math.radians(degrees)))
                return 0.0085 + extra + (0.0035 + 0.0130 * behind ** 1.5) * math.sin(math.pi * t) ** 0.9 + e
            return arm(0.474 + 0.106 * t, g, lift=lambda degrees: (1 - 2 * t) * 0.020 * max(0.0, math.sin(math.radians(degrees))) ** 1.5)
        plate(im, couter, 12, steel, trim, (), wide=0.14)
        p0 = couter(0.5, 0.0024)[0][7]
        q0 = couter(0.5, 0.0124)[0][7]
        spine(sp, p0, (q0 - p0).normalized() * 0.80 + arm_at(0.70)[1] * 0.50, arm_at(0.70)[1], 0.052, 0.0105, m["spine"], curl=0.40)
        out += [P(both(im), "arm"), P(both(sp), "arm", 40.0)]
    im = IM("ab.vambrace")
    sp = IM("ab.vambrace-spines")
    for i in range(4):
        s0 = 0.580 + 0.082 * i
        flare = 0.0060 if i == 3 else 0.0

        def band(t, e, s0=s0, flare=flare):
            return arm(s0 + 0.094 * t, 0.0056 + extra + 0.0046 * t + flare * t ** 2 + 0.0040 * math.sin(math.pi * t) + e,
                       lift=lambda d: -(t ** 2) * 0.008 * max(0.0, math.cos(math.radians(d))) ** 3)
        plate(im, band, 8, steel, None, ())
        K.tube(im, band(1.0, 0.0008)[0] + band(1.0, 0.0008)[0][:1], 0.0028, seg=8, mat=trim, caps=False)
        p0 = band(0.5, 0.0024)[0]
        q0 = band(0.5, 0.0124)[0]
        k = 4          # round from the outer side toward the back of the forearm
        spine(sp, p0[k], (q0[k] - p0[k]).normalized() * 0.75 + arm_at(0.95)[1] * 0.60, arm_at(0.95)[1], 0.034 - 0.003 * i, 0.0070, m["spine"], curl=0.30)
        if tier >= 1 and i < 3:
            K.bead(im, band(0.18, 0.0012)[0][0], 0.0024, m["edge"] if tier == 1 else m["violet"], seg=8)
            K.bead(im, band(0.18, 0.0012)[0][22], 0.0024, m["edge"] if tier == 1 else m["violet"], seg=8)
    out += [P(both(im), "bone:forearm.{s}"), P(both(sp), "bone:forearm.{s}", 40.0)]
    return out


def leg_shells(m, tier):
    """The left leg's shells, mirrored: three down the thigh and three down the shin, each pointed at the front and
    rolled; the knee's cop with a ridge."""
    steel, trim = m["steel"], m["trim"]
    out = []
    im = IM("ab.cuisse")
    for z0, z1 in ((0.842, 0.730), (0.748, 0.636), (0.654, 0.538)):
        def band(t, e, z0=z0, z1=z1):
            return leg(z0 + (z1 - z0) * t, outer_only(0.0080 + 0.0052 * t + 0.0050 * math.sin(math.pi * t) + e, 0.0064 + e),
                       lift=lambda d: -(t ** 2) * 0.012 * max(0.0, -math.sin(math.radians(d))) ** 3)
        plate(im, band, 9, steel, None, ())
        K.tube(im, band(1.0, 0.0008)[0] + band(1.0, 0.0008)[0][:1], 0.0028, seg=8, mat=trim, caps=False)
        if tier >= 1:
            for k in (23, 26):
                K.bead(im, band(0.18, 0.0012)[0][k], 0.0024, m["edge"] if tier == 1 else m["violet"], seg=8)
    out.append(P(both(im), "bone:thigh.{s}"))
    knee = IM("ab.poleyn")

    def poleyn(t, e):
        def g(degrees):
            ahead = max(0.0, -math.sin(math.radians(degrees)))
            return 0.0085 + (0.0035 + 0.0150 * ahead ** 1.5) * math.sin(math.pi * t) ** 0.9 + e
        return leg(0.532 - (0.532 - 0.462) * t, g, lift=lambda degrees: (1 - 2 * t) * 0.026 * max(0.0, -math.sin(math.radians(degrees))) ** 1.5)
    plate(knee, poleyn, 12, steel, trim, (), wide=0.14)
    K.tube(knee, [poleyn(j / 10, 0.0030)[0][21] for j in range(1, 10)], 0.0028, seg=8, mat=steel)
    out.append(P(both(knee), "leg"))
    spike = IM("ab.poleyn-spike")
    p = poleyn(0.45, 0.0030)[0][21]
    q = poleyn(0.45, 0.0130)[0][21]
    spine(spike, p, (q - p).normalized() * 0.85 + Vector((0.0, 0.0, 0.40)), Vector((0.0, 0.0, 1.0)), 0.044, 0.0100, m["spine"], curl=0.35)
    out.append(P(both(spike), "leg", 40.0))
    spurs = IM("ab.greave-spurs")
    im = IM("ab.greave")
    for z0, z1, flare in ((0.462, 0.342, 0.0), (0.354, 0.234, 0.0), (0.246, 0.118, 0.0050)):
        def band(t, e, z0=z0, z1=z1, flare=flare):
            return leg(z0 + (z1 - z0) * t, 0.0068 + 0.0046 * t + flare * t ** 2 + 0.0042 * math.sin(math.pi * t) + e,
                       lift=lambda d: -(t ** 2) * 0.020 * max(0.0, -math.sin(math.radians(d))) ** 3)
        plate(im, band, 9, steel, None, ())
        K.tube(im, band(1.0, 0.0008)[0] + band(1.0, 0.0008)[0][:1], 0.0028, seg=8, mat=trim, caps=False)
        # the ridge: a tall keel down the front (a crab leg's), and two spurs on it pointing forward and down
        K.tube(im, [band(j / 8, 0.0030)[0][21] for j in range(1, 8)], 0.0064, seg=8, mat=steel, reference=(0.0, 0.0, 1.0), flat=0.42)
        for j in (2.5, 5.5):
            p = band(j / 8, 0.0080)[0][21]
            q = band(j / 8, 0.0180)[0][21]
            spine(spurs, p, (q - p).normalized() * 0.85 + Vector((0.0, 0.0, -0.50)), Vector((0.0, 0.0, -1.0)), 0.022, 0.0052,
                  m["spine"], curl=0.25)
    out.append(P(both(im), "bone:shin.{s}"))
    out.append(P(both(spurs), "bone:shin.{s}", 40.0))
    return out


def tassets(m, tier):
    """Two shells over each thigh's front and side, overlapping, their lower edges pointed."""
    im = IM("ab.tasset")
    for z0, z1, g0, depth in ((0.884, 0.786, 0.0130, 0.024), (0.806, 0.700, 0.0165, 0.032)):
        def lame(t, e, z0=z0, z1=z1, g0=g0, depth=depth):
            return leg(z0 + (z1 - z0) * t, g0 + 0.0060 * t + 0.0018 * math.sin(math.pi * t) + e, arc=(-122, -18), count=41,
                       lift=lambda d: -(t ** 2) * depth * point((d + 122) / 104))
        plate(im, lame, 10, m["steel"], None, (), closed=False)
        K.tube(im, lame(1.0, 0.0010)[0], 0.0022, seg=8, mat=m["trim"])
    return P(both(im), "leg")


def back_ridge(m, tier, g, z_top=1.300, z_low=0.960, n=6):
    """For mail and splints: a row of small overlapping shells down the spine, a spine on each."""
    im = IM("ab.back-ridge")
    sp = IM("ab.back-spines")
    step = (z_top - z_low) / n
    for i in range(n):
        z0 = z_top - step * i
        z1 = z0 - step * 1.30

        def shell(t, e, z0=z0, z1=z1):
            return trunk(lambda d: z0 + (z1 - z0) * t - t * 0.012 * point((d - 150.0) / 60.0), g + 0.0035 * t + 0.0020 * math.sin(math.pi * t) + e,
                         hull=True)
        ring = lambda t, e, shell=shell: _arc(shell(t, e), 150.0, 210.0)   # noqa: E731
        plate(im, ring, 8, m["steel"], None, (), closed=False)
        K.tube(im, ring(1.0, 0.0010)[0], 0.0020, seg=8, mat=m["trim"])
        p0 = shell(0.5, 0.0030)[0][G.COUNT // 2]
        q0 = shell(0.5, 0.0130)[0][G.COUNT // 2]
        spine(sp, p0, (q0 - p0).normalized() * 0.70 + Vector((0.0, 0.0, 0.72)), Vector((0.0, 0.0, 1.0)), 0.050 - 0.004 * i, 0.0092,
              m["spine"], curl=0.30)
    return [P(im, "trunk", 30.0), P(sp, "trunk", 40.0)]


def _arc(ring, d0, d1):
    points, centre = ring
    k0 = int(round(d0 / 360 * G.COUNT))
    k1 = int(round(d1 / 360 * G.COUNT))
    return points[k0:k1 + 1], centre


# ------------------------------------------------------------------------------------------------ the helmet

def spined_helm(ctx, m, tier):
    """Abyss's helmet (Q88; Q66 open-faced, over the coif): a round shell skull, cheek plates ending in points like a
    beast's jaw, a neck guard of three overlapping shells, and one ridge of spikes from brow to nape like a beast's
    spine. The eye on the brow from rare; spikes of bone from epic; the ridge's fissure alight at legendary."""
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
    im = IM("ab.helm")
    sp = IM("ab.helm-spikes")
    count = 48

    def radius_at(z, degrees):
        return max(head.radius(z, degrees), 0.0)

    def at(r, degrees, z):
        t = math.radians(degrees)
        return Vector((r * math.sin(t), cy - r * math.cos(t), z))

    def inward(p):
        return -(Vector((p.x, p.y - cy, 0.0)).normalized()) * 0.0035
    rows = 14
    rings = []
    base = [radius_at(brow, 360.0 * k / count) + g for k in range(count)]

    def dome(k, z):
        u = min(max((z - brow) / (top - brow), 0.0), 1.0)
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
    # the cheek plates: from the brow down past the jaw, the lower front corner drawn to a point like a mandible
    for side in (1, -1):
        best = {}
        grid = []
        for j in range(11):
            t = j / 10
            z = brow + 0.004 - (brow + 0.004 - jaw + 0.010) * t
            a0 = 62.0 + 14.0 * t ** 1.4 - 30.0 * smoothstep(0.55, 1.0, t) ** 1.5
            a1 = 124.0 - 10.0 * t ** 2
            row = []
            for k in range(13):
                a = a0 + (a1 - a0) * k / 12
                r = max(radius_at(min(z, brow), side * a), best.get(k, 0.0))
                best[k] = r
                # the lower edge sweeps up toward the back: the front corner hangs as a mandible's point, curling in
                zz = z + 0.050 * smoothstep(0.45, 1.0, t) * (k / 12) ** 0.9
                curl = -0.006 * smoothstep(0.70, 1.0, t) * (1 - k / 12) ** 2
                row.append(at(r + g + 0.0030 + 0.0060 * t + curl, side * a, zz))
            grid.append(row)
        ct13.sheet(im, grid, inward, steel)
        rim = [r[0] for r in grid] + grid[-1][1:] + [r[-1] for r in reversed(grid[:-1])]
        K.tube(im, rim, 0.0030, seg=8, mat=trim)
        # the mandible (Q113): from the cheek plate's lower edge a great curved blade sweeps down, forward and in, framing
        # the face like a beast's jaw, its point reaching forward past the chin; two teeth on its inner edge
        chin_y = cy - radius_at(jaw, 0.0)
        ctrl = [grid[-1][4] + Vector((0.0, 0.0, 0.006)),
                at(radius_at(jaw, side * 44.0) + g + 0.012, side * 44.0, jaw - 0.016),
                at(radius_at(jaw, side * 27.0) + g + 0.028, side * 27.0, jaw - 0.044),
                Vector((side * 0.014, chin_y - 0.034, jaw - 0.036))]
        if os.environ.get("AB_PROBE"):
            print("PROBE mandible", side, "box", {k: round(v, 4) for k, v in box.items()}, "cy", round(cy, 4), "jaw", round(jaw, 4),
                  "brow", round(brow, 4), "chin_y", round(chin_y, 4), [tuple(round(c, 4) for c in q) for q in ctrl], flush=True)
            for nm in ("face", "head", "head-face"):
                ob = ctx["pieces"].get(nm)
                if ob:
                    ws = [ob.matrix_world @ v.co for v in ob.data.vertices]
                    low = [w for w in ws if w.z < jaw + 0.01]
                    if low:
                        print("PROBE piece", nm, "front y at/below jaw", round(min(w.y for w in low), 4), "min z", round(min(w.z for w in ws), 4), flush=True)
            print("PROBE pieces", sorted(ctx["pieces"].keys()), flush=True)
        path = []
        for i in range(19):
            u = i / 18 * (len(ctrl) - 1)
            j = min(int(u), len(ctrl) - 2)
            f = u - j
            p0, p1, p2, p3 = ctrl[max(j - 1, 0)], ctrl[j], ctrl[j + 1], ctrl[min(j + 2, len(ctrl) - 1)]
            path.append(0.5 * ((2 * p1) + (-p0 + p2) * f + (2 * p0 - 5 * p1 + 4 * p2 - p3) * f * f + (-p0 + 3 * p1 - 3 * p2 + p3) * f ** 3))
        radii = [max(0.0150 * (1 - i / 18) ** 0.75, 0.0008) for i in range(19)]
        K.tube(sp, path, radii, seg=10, mat=m["spine"], reference=(0.0, 0.0, 1.0), flat=0.72)
        for f, size in ((0.50, 0.015), (0.72, 0.012)):
            i = int(round(f * 18))
            q = path[i]
            towards = (Vector((0.0, q.y, q.z + 0.03)) - q).normalized()
            spine(sp, q + towards * radii[i] * 0.6, towards, Vector((0.0, -1.0, 0.0)), size, 0.0034,
                  m["spine"], curl=0.40, scale=False)
    # the neck guard: three shells over the nape, overlapping, flaring, their lower edges pointed at the middle
    best = {}
    for z0, z1, f0, f1, depth in ((0.000, 0.040, 0.000, 0.010, 0.010), (0.034, 0.074, 0.009, 0.022, 0.012),
                                  (0.068, 0.108, 0.021, 0.036, 0.014)):
        grid = []
        for j in range(9):
            t = j / 8
            z = brow + 0.004 - (z0 + (z1 - z0) * t)
            row = []
            for k in range(33):
                a = 136.0 + 88.0 * k / 32
                r = max(radius_at(brow - z0 - (z1 - z0) * t, a), best.get(k, 0.0))
                best[k] = r
                zz = z - (t ** 2) * depth * point(k / 32)
                row.append(at(r + g + 0.0035 + f0 + (f1 - f0) * t + 0.0016 * math.sin(math.pi * t), a, zz))
            grid.append(row)
        ct13.sheet(im, grid, inward, steel)
        K.tube(im, grid[-1], 0.0028, seg=8, mat=trim)
    # the brow: a heavy rolled ridge, drawn down to a point over the nose
    band = []
    for k in range(65):
        d = -100.0 + 200.0 * k / 64
        z = brow + 0.004 - 0.010 * point((d + 100.0) / 200.0, 3.0)
        band.append(at(radius_at(brow + 0.004, d) + g + 0.0030, d, z))
    K.tube(im, band, 0.0046, seg=8, mat=trim, flat=0.70)
    # the ridge: a low keel along the middle line, brow to nape, carrying the spikes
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

    def normal_at(p):
        return Vector((0.0, p.y - centre.y, p.z - centre.z)).normalized()
    s0, s1 = 0.10, 0.92
    keel = [base_at(s0 + (s1 - s0) * i / 60) for i in range(61)]
    K.tube(im, [p + normal_at(p) * 0.0034 for p in keel], [0.0060 * (0.55 + 0.45 * math.sin(math.pi * i / 60)) for i in range(61)],
           seg=8, mat=steel, flat=0.55, reference=(1.0, 0.0, 0.0))
    sizes = (0.034, 0.050, 0.062, 0.070, 0.062, 0.050, 0.036)
    grow = 1.0 + 0.03 * tier
    for i, size in enumerate(sizes):
        s = 0.16 + 0.70 * i / (len(sizes) - 1)
        p = base_at(s)
        nrm = normal_at(p)
        lean = Vector((0.0, 1.0, -0.1))
        spine(sp, p + nrm * 0.0030, nrm, lean, size * grow * 1.12, (0.0100 + 0.0060 * size / 0.070) * 1.08, m["spine"], curl=0.55, seg=10,
              scale=False)
    # the horns (Q113): from the temples, sweeping out, back and up beside the ridge
    for side in (1, -1):
        d = side * 74.0
        z = brow + 0.026
        k = int(round(d / 360.0 * count)) % count
        base_h = at(dome(k, z) - 0.002, d, z)
        out_dir = Vector((side * 0.85, 0.15, 0.45))
        spine(sp, base_h, out_dir, Vector((0.0, 1.0, 0.55)), 0.110, 0.0175, m["spine"], curl=0.95, count=15, seg=12, scale=False)
    if tier >= 4:
        glow = [p + normal_at(p) * 0.0068 for p in keel[4:-4]]
        K.tube(im, glow, 0.0011, seg=6, mat=m["rune"])
    if tier >= 2:
        # the eye on the brow, above the point
        size = 0.030
        flat = eye_piece(m, min(tier, 3), size, "ab.brow-eye")
        z = brow + 0.024

        def onto(x, zz):
            d = math.degrees(math.atan2(x, radius_at(brow, 0.0) + g))
            p = at(dome(int(round(d / 360.0 * count)) % count, z + zz) + 0.0006, d, z + zz)
            return p, Vector((p.x, p.y - cy, 0.0)).normalized()
        im.merge(ct13.wrapped(flat, onto))
    return [P(im, "head", 30.0), P(sp, "head", 40.0)]


# ------------------------------------------------------------------------------------------------ the types

def hand_frame(ctx):
    """The left fist at rest (modelled): its points in the wrist's frame (t along the arm past the wrist, u outward, w
    toward the back), and the frame."""
    obj = ctx["pieces"]["arm"]
    p_end, tangent, n, b = arm_at(1.0)
    pts = []
    for v in obj.data.vertices:
        q = G.modelled(obj.matrix_world @ v.co)
        if q.x <= 0:
            continue
        d = q - p_end
        t = d.dot(tangent)
        if t < 0.004:
            continue
        pts.append((t, d.dot(n), d.dot(b), q))
    return pts, (p_end, tangent, n, b)


def claws(ctx, m, tier):
    """Talons on the steel fists: one from each finger's front, hooking toward the palm."""
    pts, (p_end, tangent, n, b) = hand_frame(ctx)
    ts = [p[0] for p in pts]
    tmax = max(ts)
    front = [p for p in pts if p[0] > tmax - 0.014]
    us = [p[1] for p in front]
    ws = [p[2] for p in front]
    if os.environ.get("AB_PROBE"):
        print("PROBE hand", len(pts), "t", round(min(ts), 4), round(tmax, 4), "front u", round(min(us), 4), round(max(us), 4),
              "w", round(min(ws), 4), round(max(ws), 4), flush=True)
        for lo in range(0, 7):
            band = [p for p in pts if tmax - 0.004 * (lo + 1) < p[0] <= tmax - 0.004 * lo]
            if band:
                print("PROBE band", lo, len(band), "u", round(min(p[1] for p in band), 4), round(max(p[1] for p in band), 4),
                      "w", round(min(p[2] for p in band), 4), round(max(p[2] for p in band), 4), flush=True)
    im = IM("ab.claws")
    # the fist's end (the fingers' middle joints) spreads along w; the fingertips tuck in toward the palm (-u)
    end = [p for p in pts if p[0] > tmax - 0.006]
    u_in = min(p[1] for p in end)
    w0, w1 = min(p[2] for p in end), max(p[2] for p in end)
    for i in range(4):
        w = w0 + (w1 - w0) * (0.17 + 0.66 * i / 3)
        near = min(end, key=lambda p: (p[2] - w) ** 2 + 0.25 * (p[1] - (u_in + 0.010)) ** 2)
        base = near[3] + tangent * 0.0015
        length = (0.036, 0.042, 0.040, 0.032)[i]
        spine(im, L(base), tangent * 0.90 - n * 0.30, -n, length, 0.0056, m["spine"], curl=0.60, scale=False)
    return [P(both(im), "bone:hand.{s}", 40.0)]


def full_plate(ctx, tier):
    m = materials(tier)
    out = rt13.plate_linings(ctx, m)
    out += carapace(m, tier)
    out += gorget(m, tier)
    out += pauldrons(m, tier)
    out += arm_shells(m, tier)
    out += leg_shells(m, tier)
    out.append(tassets(m, tier))
    out += gauntlets(ctx, m["steel"])
    out += claws(ctx, m, tier)
    out += sabatons(ctx, m["steel"])
    out += rt13.mail_skirt(m["steel"], 0.905, 0.650, 0.0170, 12, 0.10, name="ab.mail-skirt", seat=True)
    if tier >= 2:
        out.append(chest_eye(m, tier))
    out.append(rt13.coif(ctx, m, tier, m["steel"], cape=False))
    out += spined_helm(ctx, m, tier)
    return out


def chainmail(ctx, tier):
    """Roundtable's chain (the coif and its mantle, the hauberk, the split skirt, sleeves, chausses, leather gloves and
    boots) in Abyss's materials, with the shell pauldrons over the mantle, shells down the forearms, a ridge of shells
    and spines down the back, and the eye on the chest from rare."""
    m = materials(tier)
    out = ct13.keep(rt13.chainmail(ctx, tier), also={"rt.mail-belt"})
    out += pauldrons(m, tier)
    out += arm_shells(m, tier, extra=0.0060, upper=False, elbow=True)
    out += back_ridge(m, tier, 0.0200)
    if tier >= 2:
        out.append(coat_eye(m, tier, lambda d, z: 0.0110 + 0.038 * smoothstep(1.170, 1.085, z) * front(d, 1.2), zc=1.150))
    return out


def splint_mail(ctx, tier):
    """Roundtable's splints over the quilted coat in Abyss's materials, with the gorget, the shell pauldrons, a ridge of
    shells and spines down the back, the eye on the chest from rare, the spined helmet over the coif."""
    m = materials(tier)
    out = ct13.keep(rt13.splint_mail(ctx, tier))
    out += claws(ctx, m, tier)
    neck = IM("ab.collar")
    rt13.collar(m, min(tier, 2), neck)
    out.append(P(neck, "trunk"))
    out += pauldrons(m, tier)
    out += back_ridge(m, tier, 0.0230)
    if tier >= 2:
        out.append(coat_eye(m, tier, lambda d, z: 0.0140 + 0.038 * smoothstep(1.170, 1.085, z) * front(d, 1.2)))
    out.append(rt13.coif(ctx, m, tier, m["steel"], cape=False))
    out += spined_helm(ctx, m, tier)
    return out


TYPES = {"full-plate": full_plate, "chainmail": chainmail, "splint-mail": splint_mail}


def outfit(kind, tier, ctx):
    out = []
    for one in kind.split("+"):
        out += TYPES[one](ctx, tier)
    return out
