# oultr13.py: Outlaw's light armour remade, the scavenger (GM3 step 13, the armour remake; the manager's scratch). The
# user's answer (2026-12-17) Q300: a face scarf, crossed belts and bandoliers over the chest, wrapped legs, a torn uneven
# hem, mismatched pieces lashed on. On oult13's armour (Q181-Q182: the scrap scales, the patched brigandine and hides, the
# rag bracers, the nails, the trophies, the finery and the charm by the ladder), itself on light13's frame. A new module:
# oult13.py stays.
#   the face scarf: the red rag tied over the nose and mouth, knotted behind the head, its point hanging under the chin,
#     its ends down the back of the head (the old rag round the neck left out)
#   the bandoliers: two belts crossed over the chest and back, a rusty ring where they cross in front; one with two
#     pouches, the other with a row of vials in loops (the leather armour's strap left out)
#   the hem: the tunic's skirt torn ragged and longer; the scale and brigandine skirts' halves of two lengths, the left
#     longer
#   the legs: rags wound from the shoes to below the knees (the boots' shafts left out); uncommon rope criss-cross over
#   lashed on: a pauldron of three odd lames of other scrap on the right shoulder, roped round the arm; a knee cop on the
#     left knee, roped round the leg; uncommon nails in both; the rope round the left arm kept
# (GM3 step 18: the manager's step 13 module as approved, its environment switches constants at their own values.)
import math

from mathutils import Matrix, Vector

import arm13
import cloth13
import fitkit as G
import itemkit as K
import light13
import skirtrule13
import oucl13 as OC
import oult13 as OL
from arm13 import P
from elt13 import ON, lump, ribbon
from fitkit import arm, leg, plate, skin
from itemkit import IM, smoothstep

MAKER = "outlaw"
UP = Vector((0.0, 0.0, 1.0))
LEFT_OUT = {"lt.boot-shaft", "lt.tunic-skirt", "lt.tunic-apron", "lt.tunic-tail", "lt.scale-skirt", "lt.brigandine-skirt",
            "lt.baldric", "ol.lt-scarf", "ol.lt-boot-rope", "ol.lt-shoulder-rope"}
K.material("olr.vial-green", "#7fae8a", "#4a6f55", band=0.30, shine=("#e6f3ea", 0.25, 0.9))
K.material("olr.vial-amber", "#c99a52", "#87622d", band=0.30, shine=("#f6e6c6", 0.25, 0.9))
K.material("olr.cork", "#a9875f", "#6e5538", band=0.30)
K.material("olr.bronze", "#b48d58", "#77592f", band=0.30, shine=("#f1dcb4", 0.30, 0.9))
K.material("olr.wrap", "#a39780", "#6b6150", band=0.30)


# ------------------------------------------------------------------------------------------------ the face scarf

MASK_TOP = 0.445        # the top edge over the nose (a share of the head's height above its lowest point)
BIB = 0.21              # the point's drop below the chin's tip (a share of the head's height)
MASK_A = 166.0          # how far round the head the scarf reaches either way from the front (the knot takes the rest)
BAND = 0.026            # the band's width behind the ears
MASK_G = 0.0036


def _taut(samples):
    """The upper hull of [(z, r)] (z rising): the cloth drawn straight over the hollows between the bumps."""
    hull = []
    for p in samples:
        while len(hull) >= 2:
            (z1, r1), (z2, r2) = hull[-2], hull[-1]
            if (r2 - r1) * (p[0] - z1) <= (p[1] - r1) * (z2 - z1):
                hull.pop()
            else:
                break
        hull.append(p)
    return hull


def _hull_at(hull, z):
    if z <= hull[0][0]:
        return hull[0][1]
    for (z1, r1), (z2, r2) in zip(hull, hull[1:]):
        if z <= z2:
            return r1 + (r2 - r1) * (z - z1) / max(z2 - z1, 1e-9)
    return hull[-1][1]


def face_scarf(ctx, m):
    """The red rag over the nose and mouth: drawn taut from the nose to the chin's tip, hanging from there to a point
    under the chin; round the cheeks under the ears to a knot on the back of the head, its two torn ends hanging."""
    head = arm13.Head(ctx)
    box = head.box
    h = box["z1"] - box["z0"]
    zs = [box["z0"] + h * 0.45 * i / 80 for i in range(81)]
    zc = max(zs, key=lambda z: head.radius(z, 0.0))
    top = box["z0"] + MASK_TOP * h
    bib = zc - BIB * h
    cy = head.cy
    n = cloth13.HOOD_N

    def rad(z, a):
        radii = cloth13.hood_radii(head, z)
        f = (a % 360.0) / 360.0 * n
        k0 = int(math.floor(f)) % n
        w = f - math.floor(f)
        return radii[k0] * (1 - w) + radii[(k0 + 1) % n] * w

    def top_at(a):
        return top + 0.006 * smoothstep(30.0, 150.0, abs(a))

    def hem_at(a):
        x = abs(a)
        side = zc - 0.010
        low = top_at(a) - BAND
        if x <= 88.0:
            z = bib + (side - bib) * (x / 88.0) ** 1.15
        else:
            z = side + (low - side) * smoothstep(88.0, 122.0, x)
        return z + 0.0025 * math.sin(math.radians(a) * 9.0 + 0.6) * smoothstep(0.0, 20.0, x) * smoothstep(122.0, 96.0, x)

    hulls = {}

    def r_at(a, z):
        key = round(a, 4)
        if key not in hulls:
            z_low = min(zc, hem_at(a))
            pts = [(z_low + (top_at(a) + 0.004 - z_low) * i / 18, 0.0) for i in range(19)]
            hulls[key] = _taut([(z, rad(z, a)) for z, _ in pts])
        hull = hulls[key]
        if z < zc:
            r = _hull_at(hull, zc) - 0.30 * (zc - z)          # (hanging from the chin, falling in a little toward the throat)
        else:
            r = _hull_at(hull, z)
        return max(r, rad(z, a) + 0.0040)

    cols = 97
    angles = [-MASK_A + 2 * MASK_A * j / (cols - 1) for j in range(cols)]

    def point(a, z, e):
        g = MASK_G + 0.0020 * G.front(a, 1.5) * smoothstep(top, zc, z) + e
        r = r_at(a, z) + g
        t = math.radians(a)
        return Vector((r * math.sin(t), cy - r * math.cos(t), z))

    def ring(t, e):
        pts = [point(a, top_at(a) + (hem_at(a) - top_at(a)) * t, e) for a in angles]
        return pts, Vector((0.0, cy, top + (bib - top) * t))
    im = IM("olr.face-scarf")
    plate(im, ring, 26, m["rag-red"], None, (), thick=0.0016, closed=False)
    # the knot on the back of the head, the ends torn
    z_k = top_at(180.0) - BAND * 0.5
    back = Vector((0.0, 1.0, 0.0))
    p = point(180.0, z_k, 0.0)
    lump(im, p + back * 0.0060, Vector((1.0, 0.0, 0.0)), UP, back, 0.0170, 0.0140, 0.0095, m["rag-red"])
    for j, (dx, length, half) in enumerate(((-0.007, 0.082, 0.0150), (0.008, 0.064, 0.0130))):
        spots = []
        for i in range(18):
            f = i / 17
            q = p + back * (0.0110 + 0.0040 * f) + Vector((dx + (0.006 if j else -0.008) * f, 0.0, -0.006 - length * f))
            spots.append((q, back))
        OC.rag_end(im, spots, half, m["rag-red"], "ol.red-deep", 3 + j)
    return P(im, "head", 30.0)


# ------------------------------------------------------------------------------------------------ the bandoliers

CROSS = 58.0 / 104.0        # where the belts cross (a share along each)


def _path(a0, z0, a1, z1, s):
    return a0 + (a1 - a0) * s, z0 + (z1 - z0) * s


def bandoliers(m, geo, kind):
    """Two belts crossed over the chest and the back, each from a shoulder to the other hip (as the frame's strap is),
    the second over the first where they cross, a rusty ring there in front; the first with two pouches, the second a
    row of vials in loops."""
    at = geo["trunk"]
    e0 = ON[kind] + 0.0040
    im = IM("olr.bandoliers")
    belts = (("ol.belt", 0.0112, ((58.0, 1.338, -46.0, 0.930), (122.0, 1.338, 226.0, 0.930)), 0.0),
             ("ol.hide-b", 0.0098, ((-58.0, 1.338, 46.0, 0.930), (-122.0, 1.338, -226.0, 0.930)), 0.0062))
    for mat, half, legs, over in belts:
        for a0, z0, a1, z1 in legs:
            cs, ns = [], []
            for i in range(48):
                s = i / 47
                a, z = _path(a0, z0, a1, z1, s)
                lift = over * math.exp(-((s - CROSS) / 0.10) ** 2)
                p = at(z, a, e0 + lift)[0]
                cs.append(p)
                ns.append((at(z, a, e0 + lift + 0.010)[0] - p).normalized())
            ribbon(im, cs, ns, half, 0.0021, mat, seg=8)
    # the ring where they cross in front
    p, c = at(1.338 - 0.408 * CROSS, 0.0, e0 + 0.0090)
    out_d = Vector((p.x - c.x, p.y - c.y, 0.0)).normalized()
    K.torus(im, 0.0100, 0.0024, m["rust"], seg=24, around=8, matrix=OL.axis_frame(p, out_d))
    # the pouches on the first, hanging below it right of the ring
    for s, w, tall in ((0.665, 0.017, 0.036), (0.770, 0.015, 0.032)):
        a, z = _path(58.0, 1.338, -46.0, 0.930, s)
        q, cq = at(z - 0.010, a, e0)
        d = Vector((q.x - cq.x, q.y - cq.y, 0.0)).normalized()
        side = UP.cross(d).normalized()
        deep = 0.014
        mtx = Matrix(((side.x, -d.x, UP.x, q.x + d.x * (deep / 2 + 0.0030)),
                      (side.y, -d.y, UP.y, q.y + d.y * (deep / 2 + 0.0030)),
                      (side.z, -d.z, UP.z, q.z + 0.008),
                      (0.0, 0.0, 0.0, 1.0)))
        r = 0.008
        outline = [(-w, 0.0), (-w, -tall + r)] + [(-w + r - r * math.cos(math.pi / 2 * k / 4), -tall + r - r * math.sin(math.pi / 2 * k / 4)) for k in range(1, 5)]
        outline += [(w - r + r * math.sin(math.pi / 2 * k / 4), -tall + r - r * math.cos(math.pi / 2 * k / 4)) for k in range(0, 4)]
        outline += [(w, -tall + r), (w, 0.0)]
        box = IM("olr.pouch-box")
        K.slab(box, outline, deep, 0.0020, mat="ol.pouch")
        flap = [(-w - 0.0010, 0.003), (w + 0.0010, 0.003), (w + 0.0010, -0.016), (0.0, -0.022), (-w - 0.0010, -0.016)]
        K.slab(box, flap, 0.0024, 0.0008, mat="ol.belt", y=-deep / 2 - 0.0013)
        K.bead(box, Vector((0.0, -deep / 2 - 0.0030, -0.017)), 0.0022, m["rust"], seg=8)
        im.merge(box, mtx)
    # the vials in loops on the second, across it below the ring
    for k, s in enumerate((0.630, 0.688, 0.746, 0.804)):
        a, z = _path(-58.0, 1.338, 46.0, 0.930, s)
        a2, z2 = _path(-58.0, 1.338, 46.0, 0.930, s + 0.01)
        q, cq = at(z, a, e0)
        q2 = at(z2, a2, e0)[0]
        nrm = (at(z, a, e0 + 0.010)[0] - q).normalized()
        t = (q2 - q).normalized()
        w = nrm.cross(t).normalized()
        if w.z < 0:
            w = -w
        rv = 0.0058
        centre = q + nrm * (0.0024 + rv)
        mat = "olr.vial-green" if k % 2 == 0 else "olr.vial-amber"
        frame = OL.axis_frame(centre, w)
        K.lathe(im, [(0.0, -0.016), (rv * 0.85, -0.016), (rv, -0.012), (rv, 0.006), (rv * 0.55, 0.010), (rv * 0.45, 0.012)],
                seg=12, mat=mat, axis_matrix=frame)
        K.lathe(im, [(rv * 0.48, 0.011), (rv * 0.55, 0.018), (0.0, 0.0185)], seg=10, mat="olr.cork", axis_matrix=frame)
        loop = [centre + t * (math.cos(math.pi * f / 10) * (rv + 0.0014)) + nrm * (math.sin(math.pi * f / 10) * (rv + 0.0014))
                for f in range(11)]
        K.tube(im, loop, 0.0012, seg=8, mat="ol.hide-b", flat=3.6, caps=True, reference=tuple(w))
    return P(im, "trunk", 30.0)


# ------------------------------------------------------------------------------------------------ the torn hem

TUNIC_TOP = 0.905
TORN = {"scale-armor": (0.548, 0.062), "brigandine": (0.548, 0.062), "leather-armor": (0.738, 0.060)}   # lowest, depth


def torn_tunic(m, kind):
    """The tunic's skirt torn ragged and longer: halves beside the thighs and the front and back panels, each torn its
    own way."""
    low, depth = TORN[kind]
    at = light13.skirt_surface(TUNIC_TOP, low, 0.0070)
    fr, bk = light13.panels(TUNIC_TOP, low, 0.0070 + 0.0040)
    out = []
    for name, surf, a0, a1, seed, rule in (("olr.tunic-skirt", at, 5.0, 175.0, 1, "side-skirt"), ("olr.tunic-skirt", at, -5.0, -175.0, 2, "side-skirt"),
                                          ("olr.tunic-apron", fr, -22.0, 22.0, 3, "hanging"), ("olr.tunic-tail", bk, 158.0, 202.0, 4, "hanging")):
        rng = OC.rng_of("torn", kind, seed)
        span = abs(a1 - a0)
        prof = OC.torn(rng, span, depth, 16.0 if span > 60 else 9.0, 2.0)
        cols = [(a0 + (a1 - a0) * x / span, low + up) for x, up in prof]
        im = IM(name)

        def ring(t, e, cols=cols, surf=surf):
            pts = [surf(TUNIC_TOP + (hem - TUNIC_TOP) * t, a, e)[0] for a, hem in cols]
            return pts, surf(TUNIC_TOP + (low - TUNIC_TOP) * t, cols[len(cols) // 2][0], 0.0)[1]
        plate(im, ring, 14, m["lining"], None, (), thick=0.0018, closed=False)
        out.append(P(im, rule, 40.0))
    return out


HEMS = (0.628, 0.700)      # the skirts' halves: the left, the right


def scale_skirt(m, look):
    """The scale armour's skirt as the frame's, its halves of two lengths."""
    count, size = look.get("scale_count", 36), look.get("scale_height", 0.030)
    shape, tip, shade = look.get("scale_shape", "round"), look.get("scale_tip"), look.get("scale_shade")
    top = 0.915
    whole = IM("olr.scale-skirt")
    for side, hem in ((1, HEMS[0]), (-1, HEMS[1])):
        im = IM("olr.scale-skirt")
        sat = light13.skirt_surface(top, hem, light13.VEST_G + 0.0040, legs=0.030)
        light13.scales(im, sat, top, hem, 6.0, 174.0, max(5, round(15 * count / 36)), size, m["shell"], closed=False,
                       mats=look.get("skirt_mats"), shape=shape, shade=shade,
                       tip=tip and (lambda r, j, p, n, im=im: tip(im, "skirt", r, j, p, n)))
        under = light13.skirt_surface(top, hem, light13.VEST_G + 0.0030, legs=0.029)
        skin(im, [([under(top + (hem + 0.012 - top) * i / 10, 6.0 + 168.0 * j / 33, 0.0)[0] for j in range(34)], None)
                  for i in range(11)], m["deep"], closed=False)
        whole.merge(im if side > 0 else im.mirrored(), Matrix.Identity(4))
    return P(whole, "side-skirt", 30.0)


def brigandine_skirt(m, look):
    """The brigandine's skirt as the frame's, its halves of two lengths."""
    cover = look["cover"]
    edge = look["bind"] or look.get("cover_edge", cover)
    rivet = look.get("rivet", m["shell_metal"])
    top = 0.915
    whole = IM("olr.brigandine-skirt")
    for side, hem in ((1, HEMS[0]), (-1, HEMS[1])):
        im = IM("olr.brigandine-skirt")
        sat = light13.skirt_surface(top, hem, light13.VEST_G + 0.0040, legs=0.030)

        def half(t, e, sat=sat, hem=hem):
            z = top + (hem - top) * t
            return [sat(z, 6.0 + 168.0 * j / 33, e)[0] for j in range(34)], sat(z, 90.0, 0.0)[1]
        light13.quilt(im, half, 0.0, 1.0, 3, cover, lip=0.0034, sub=8, closed=False)
        plate(im, lambda t, e, half=half: half(1.0 - 0.05 * light13.BROAD[0] * (1 - t), e + 0.0030), 3, edge, None, (),
              thick=0.0022, closed=False)
        for r in range(3):
            t = (r + 0.30) / 3
            for j in range(9):
                a = 6.0 + 168.0 * (j + 0.5 + 0.5 * (r % 2)) / 9.5
                K.bead(im, sat(top + (hem - top) * t, a, 0.0034 * 0.30 + 0.0012)[0], 0.0031, rivet, seg=8)
        whole.merge(im if side > 0 else im.mirrored(), Matrix.Identity(4))
    return P(whole, "side-skirt", 40.0)


# ------------------------------------------------------------------------------------------------ the legs

WRAP_LOW, WRAP_TOP = 0.104, 0.448       # (from inside the shoe's top: at 0.136 the ankle showed between them)


def leg_wraps(m, tier):
    """Rags wound round each shin from the shoe to below the knee, each leg its own way; uncommon rope criss-cross over
    them, knotted outside at the top."""
    whole = IM("olr.leg-wraps")
    for side, seed in ((1, 2.0), (-1, 5.0)):
        im = IM("olr.leg-wraps")
        on = OC.leg_on(0.0040)
        core = [leg(WRAP_LOW + (WRAP_TOP - WRAP_LOW) * i / 18, 0.0026, count=40)[0] for i in range(19)]
        made = [im.add(r) for r in core]
        for a, b in zip(made, made[1:]):
            im.bridge(a, b, "olr.wrap")
        OC.wound(im, on, WRAP_TOP - 0.006, WRAP_LOW + 0.008, 0.0200, 0.0135, "olr.wrap", start=-150.0 + 40.0 * seed, seed=seed)
        p, nn = on(-20.0, WRAP_TOP - 0.020, 0.0016)
        ribbon(im, [p + Vector((0.0, 0.0, -0.0055 * k)) + nn * (0.0010 * k * k) for k in range(8)], [nn] * 8, 0.0075, 0.0009, "olr.wrap", seg=8)
        whole.merge(im if side > 0 else im.mirrored(), Matrix.Identity(4))
    out = [P(whole, "leg", 30.0)]
    if tier >= 1:
        rope = IM("olr.leg-rope")
        r = 0.0021
        on = OC.leg_on(0.0040 + 0.0030 + r)
        for start, way in ((-90.0, 1), (-90.0, -1)):
            OL.rope(rope, [on(start + way * 720.0 * i / 140, WRAP_LOW + 0.030 + (WRAP_TOP - WRAP_LOW - 0.060) * i / 140,
                              0.0006 if way > 0 else 0.0026)[0] for i in range(141)], r, m["hemp"])
        p, nn = on(-20.0, WRAP_TOP - 0.030, r)
        OL.knot_and_ends(rope, p, nn, Vector((0.0, 0.0, -1.0)), r, m["hemp"], ends=(0.030, 0.022))
        out.append(P(G.both(rope), "leg", 30.0))
    return out


def knee_cop(m, tier):
    """A plate cop of other scrap over the left knee, its rims rolled in rust, roped round the leg above and below the
    knee's point; uncommon nails at its corners."""
    im = IM("olr.knee-cop")
    z0, z1 = 0.542, 0.458

    def g(degrees, t):
        ahead = max(0.0, -math.sin(math.radians(degrees)))
        return 0.0082 + (0.0030 + 0.0105 * ahead ** 1.5) * math.sin(math.pi * t) ** 0.9

    def ring(t, e):
        return leg(z0 + (z1 - z0) * t, lambda d: g(d, t) + e, arc=(-160.0, -20.0), count=25,
                   lift=lambda d: (1 - 2 * t) * 0.016 * max(0.0, -math.sin(math.radians(d))) ** 1.5)
    plate(im, ring, 12, "ol.scrap-c", m["rust"], ("start", "end"), thick=0.0024, closed=False, wide=0.12)
    if tier >= 1:
        for t in (0.16, 0.84):
            for d in (-148.0, -32.0):
                p = leg(z0 + (z1 - z0) * t, g(d, t) + 0.0012, arc=(d, d), count=1)[0][0]
                q = leg(z0 + (z1 - z0) * t, g(d, t) + 0.0112, arc=(d, d), count=1)[0][0]
                OL.nail(im, p, (q - p).normalized(), m["rust"], OC.rng_of("cop", t, d))
    rope = IM("olr.knee-rope")
    r = 0.0024
    for t in (0.20, 0.80):
        z = z0 + (z1 - z0) * t

        def rg(d, t=t):
            th = ((d + 180.0) % 360.0) - 180.0
            w = smoothstep(-172.0, -156.0, th) * smoothstep(-8.0, -24.0, th)
            return (0.0040 + r) * (1 - w) + (g(d, t) + 0.0026 + r) * w
        pts = [leg(z, rg(360.0 * i / 72), arc=(360.0 * i / 72, 360.0 * i / 72), count=1)[0][0] for i in range(73)]
        OL.rope(rope, pts, r, m["hemp"])
    p = leg(z0 + (z1 - z0) * 0.20, 0.0040 + 2 * r, arc=(10.0, 10.0), count=1)[0][0]
    q = leg(z0 + (z1 - z0) * 0.20, 0.0140 + 2 * r, arc=(10.0, 10.0), count=1)[0][0]
    OL.knot_and_ends(rope, p, (q - p).normalized(), Vector((0.0, 0.0, -1.0)), r, m["hemp"], ends=(0.028, 0.020))
    return [P(im, "leg", 30.0), P(rope, "leg", 30.0)]


# ------------------------------------------------------------------------------------------------ the shoulders

LAMES = ((0.000, 0.150, 0.0200, 128.0, "ol.scrap-c"), (0.126, 0.246, 0.0172, 116.0, "olr.bronze"),
         (0.222, 0.336, 0.0146, 104.0, "ol.scrap-a"))      # share from, to; g; half arc; scrap


def pauldron(m, kind, tier):
    """A pauldron of three odd lames over the right shoulder, each of other scrap, the upper over the lower, their lower
    rims rolled in rust; roped twice round the arm over the lowest; uncommon nails at the lames' ends."""
    more = 0.0050 if kind == "leather-armor" else 0.0
    im = IM("olr.pauldron")
    for k, (s0, s1, g, half, mat) in enumerate(LAMES):
        def ring(t, e, s0=s0, s1=s1, g=g, half=half, k=k):
            dome = (0.0110 if k == 0 else 0.0040) * math.sin(math.pi * t)
            return arm(s0 + (s1 - s0) * t, g + more + dome + e, arc=(-half, half), count=25)
        plate(im, ring, 10 if k == 0 else 7, mat, m["rust"], ("end",), thick=0.0024, closed=False, wide=0.14)
        if tier >= 1:
            for th in (-half + 9.0, half - 9.0):
                share = s0 + (s1 - s0) * 0.55
                p, n = OL.arm_out(share, th, g + more + 0.0010)
                OL.nail(im, p, n, m["rust"], OC.rng_of("pauldron", k, th))
    rope = IM("olr.pauldron-rope")
    r = 0.0028
    s0, s1, g, half, _ = LAMES[2]
    for share in (0.290, 0.312):
        def rg(theta, share=share):
            th = ((theta + 180.0) % 360.0) - 180.0
            w = smoothstep(half + 6.0, half - 6.0, abs(th))
            dome = 0.0040 * math.sin(math.pi * (share - s0) / (s1 - s0))
            return (0.0060 + r) * (1 - w) + (g + more + dome + 0.0026 + r) * w
        pts = [arm(share, rg(360.0 * i / 72), arc=(360.0 * i / 72, 360.0 * i / 72), count=1)[0][0] for i in range(73)]
        OL.rope(rope, pts, r, m["hemp"])
    p, n = OL.arm_out(0.301, -60.0, 0.0060 + 2 * r)
    OL.knot_and_ends(rope, p, n, OL.arm_down(0.301), r, m["hemp"], ends=(0.036, 0.026))
    right, right_rope = im.mirrored(), rope.mirrored()
    right.name, right_rope.name = "olr.pauldron", "olr.pauldron-rope"
    return [P(right, "arm", 30.0), P(right_rope, "arm", 30.0)]


def left_rope(m, kind):
    """The old rope wound round the upper arm, on the left only (the right's holds the pauldron)."""
    leather = kind == "leather-armor"
    s0, s1 = (0.158, 0.204) if leather else (0.138, 0.184)
    r = 0.0030
    im = IM("olr.shoulder-rope")

    def sleeve_g(share):
        t = (share - 0.055) / (light13.ELBOW - 0.055)
        return 0.0058 + 0.0016 * smoothstep(0.5, 1.0, t)
    pts = []
    turns = 3.0
    for i in range(int(turns * 40) + 1):
        u = i / (turns * 40)
        share = s0 + (s1 - s0) * u
        theta = 360.0 * turns * u
        pts.append(arm(share, sleeve_g(share) + r + 0.0003, arc=(theta, theta), count=1)[0][0])
    OL.rope(im, pts, r, m["hemp"])
    share = (s0 + s1) / 2
    p, n = OL.arm_out(share, 10.0, sleeve_g(share) + 2 * r)
    OL.knot_and_ends(im, p, n, OL.arm_down(share), r, m["hemp"], ends=(0.040, 0.030))
    return P(im, "arm", 30.0)


# ------------------------------------------------------------------------------------------------ the outfit

def look_of(kind, m):
    look = OL.look_of(kind, m)
    look["baldric"] = False
    old = look["extras"]
    tier = m["tier"]

    def extras(ctx, m, geo):
        out = [p for p in old(ctx, m, geo) if "obj" in p or p["im"].name not in LEFT_OUT]
        out.append(face_scarf(ctx, m))
        out.append(bandoliers(m, geo, kind))
        out += torn_tunic(m, kind)
        if kind == "scale-armor":
            out.append(scale_skirt(m, look))
        elif kind == "brigandine":
            out.append(brigandine_skirt(m, look))
        out += leg_wraps(m, tier)
        out += knee_cop(m, tier)
        out += pauldron(m, kind, tier)
        out.append(left_rope(m, kind))
        return out
    look["extras"] = extras
    return look


def build(kind, tier, ctx):
    out = light13.build(kind, tier, ctx, MAKER, look_of)
    out = [p for p in out if "obj" in p or p["im"].name not in LEFT_OUT]
    return out


TYPES = {k: (lambda ctx, tier, k=k: build(k, tier, ctx)) for k in ("scale-armor", "brigandine", "leather-armor")}


def outfit(kind, tier, ctx):
    out = []
    for one in kind.split("+"):
        out += TYPES[one](ctx, tier)
    return skirtrule13.robed(out)          # (Q334: the skirts on the robe rule)
