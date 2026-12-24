# vpltr13.py: Vampiric's light armour remade (GM3 step 13, the armour remake; the manager's scratch). The user's answer
# (2026-12-17) Q302 "Corset and collar": a corset-shaped cuirass laced at the front, a high standing collar flaring behind
# the head, lace at the wrists, heeled boots, the cape kept. On vlt13's armour (Q183-Q188: the black-iron scales, the high
# iron collar, the thorn vines, the red-glass roses, the great rose, the crimson-lined cape, the ladder), itself on
# light13's frame. A new module: vlt13.py stays.
#   the corset: the vest fitted at the waist (eltr13's fitting: no fill under the bust, drawn in below it), boned in
#     black-iron ribs from under the bust to the waist, laced up the front in crimson cord over a dark leather busk between
#     two rows of iron eyelets, tied at the top; the belt's place taken by a black-iron waist band dipping to a point in
#     front over the skirts
#   the collar: the cape's standing collar raised behind the head to the temples and flared out as a fan, stiffened by
#     iron ribs on its crimson inside, its top edge scalloped between them (gold from epic, as the old collar's)
#   the wrists: black lace falling from under the bracers over the hands (the clothing's lace, Q268)
#   the boots: the frame's, with crimson heels (the clothing's, Q260)
# (GM3 step 18: the manager's step 13 module as approved, its environment switches constants at their own values.)
import math

from mathutils import Vector

import body
import ct13
import eltr13
import fitkit as G
import hmlt13
import itemkit as K
import light13
import skirtrule13
import vlt13
import vpcl13
import cloth13 as C
from arm13 import P
from elt13 import ON, lump, ribbon
from fitkit import L, arm, both
from itemkit import IM, smoothstep

MAKER = "vampiric"
UP = Vector((0.0, 0.0, 1.0))
K.material("vpr.cord", "#b3243d", "#5e0b1c", band=0.30, shine=("#ff9aa9", 0.25, 0.9))
K.material("vpr.busk", "#2a1015", "#120508", band=0.30)
K.material("vpr.lace", "#2b2129", "#130d11", band=0.30)
K.material("vpr.heel", "#8f1a30", "#520c19", band=0.30, shine=("#e0707f", 0.25, 0.9))

# the belt (the waist band takes its place), the old cape collar (the tall one takes its place)
LEFT_OUT = {"lt.belt", "vp.cape-collar"}
FLARE = 0.16      # the vest's skirts' flare (the frame's 0.10, Elven's 0.30)


class _corseted:
    """Within it the light frame's vest is fitted at the waist (eltr13's: no fill under the bust, drawn in below it) and
    its skirts flare a little from the narrow waist."""

    def __enter__(self):
        self.saved = (light13.skirt_surface, light13.panels, light13.Clearance, light13.FILL)
        orig, _ = self.saved[:2]
        light13.Clearance, light13.FILL = eltr13.FittedClearance, 0.0

        def skirt_surface(top, hem, g, flare=None, legs=0.020, kx=1.0, ky=0.7):
            return orig(top, hem, g, FLARE if flare is None or flare == 0.10 else flare, legs, kx, ky)

        def panels(top, hem, g, flare=None, legs=0.026):
            f = FLARE if flare is None or flare == 0.10 else flare
            return (orig(top, hem, g, f, legs, kx=0.5, ky=1.0), orig(top, hem, g, f, legs, kx=0.5, ky=1.0))
        light13.skirt_surface, light13.panels = skirt_surface, panels
        return self

    def __exit__(self, *exc):
        light13.skirt_surface, light13.panels, light13.Clearance, light13.FILL = self.saved
        return False


# ------------------------------------------------------------------------------------------------ the corset

WAIST = {"scale-armor": (1.012, 0.980), "brigandine": (1.012, 0.980), "leather-armor": (0.984, 0.952)}  # the band's top, bottom
POINT = {"scale-armor": 0.070, "brigandine": 0.070, "leather-armor": 0.060}    # how far it dips in front
POINT_HALF = 58.0           # degrees either side of the front over which it dips
BONES = (20.0, 42.0, 66.0, 92.0, 120.0, 148.0, 168.0)
GAP = 3.4                   # the lacing's half gap (degrees)


def dip(a):
    a = (a + 180.0) % 360.0 - 180.0
    t = max(0.0, 1.0 - abs(a) / POINT_HALF)
    return t ** 1.4


def band_top(kind, a):
    return WAIST[kind][0] - POINT[kind] * dip(a)


def band_low(kind, a):
    return WAIST[kind][1] - POINT[kind] * 1.10 * dip(a)


def bone_top(a):
    """Where a bone starts: under the bust in front, higher at the sides and behind."""
    f = light13.front(a, 1.6)
    return 1.250 - 0.070 * f


def corset(m, geo, kind, tier):
    """The waist band, the bones and the front lacing."""
    at = geo["trunk"]
    e0 = ON[kind]
    out = []
    # the waist band: black iron, its lower edge pointed in front, a rolled lower rim
    band = IM("vpr.waist-band")
    n = 240
    angles = [360.0 * j / n for j in range(n)]

    def ring(t, e):
        pts = []
        for a in angles:
            z = band_top(kind, a) + (band_low(kind, a) - band_top(kind, a)) * t
            pts.append(at(z, a, e0 + 0.0030 + e)[0])
        c = at(1.0, 0.0, 0.0)[1]
        return pts, Vector((c.x, c.y, sum(p.z for p in pts) / len(pts)))
    G.plate(band, ring, 6, m["iron"], None, (), thick=0.0028)
    for t in (0.0, 1.0):
        pts, ns = [], []
        for a in angles + angles[:1]:
            z = band_top(kind, a) + (band_low(kind, a) - band_top(kind, a)) * t
            p = at(z, a, e0 + 0.0060)[0]
            q = at(z, a, e0 + 0.0160)[0]
            pts.append(p)
            ns.append((q - p).normalized())
        ribbon(band, pts, ns, 0.0022, 0.0016, "vp.iron-edge", seg=8, caps=False)
    out.append(P(band, "trunk", 30.0))
    # the bones: black-iron ribs from under the bust to the waist band, either side
    bones = IM("vpr.bones")
    for a0 in BONES:
        for side in (-1, 1):
            a = side * a0
            z0, z1 = bone_top(a), band_top(kind, a) + 0.004
            k = 28
            pts, ns = [], []
            for i in range(k + 1):
                z = z0 + (z1 - z0) * i / k
                p = at(z, a, e0 + 0.0016)[0]
                q = at(z, a, e0 + 0.0116)[0]
                pts.append(p)
                ns.append((q - p).normalized())
            ribbon(bones, pts, ns, 0.0030, 0.0018, "vp.iron-edge", seg=8)
            K.bead(bones, at(z0 + 0.003, a, e0 + 0.0034)[0], 0.0028, "vp.iron-edge", seg=8)
    out.append(P(bones, "trunk", 30.0))
    # the lacing: a dark leather busk down the front, iron eyelets either side, crimson cord crossed between them
    lacing = IM("vpr.lacing")
    z_top, z_low = vlt13.GREAT_ROSE[1] - 0.036, band_top(kind, 0.0) + 0.006
    busk = IM("vpr.busk")
    rows = 16
    cols = 7

    def bp(t, u, e):
        z = z_top + 0.010 + (z_low - 0.004 - z_top - 0.010) * t
        return at(z, u * (GAP + 1.4), e0 + 0.0012 + e)[0]
    G.plate(busk, lambda t, e: ([bp(t, -1 + 2 * j / (cols - 1), e) for j in range(cols)], at(z_top, 0.0, -0.05)[0]),
            rows, "vpr.busk", None, (), thick=0.0012, closed=False)
    out.append(P(busk, "trunk", 30.0))
    count = max(4, round((z_top - z_low) / 0.026))

    def hole(side, i, e=0.0040):
        z = z_top + (z_low - z_top) * i / count
        p = at(z, side * (GAP + 2.6), e0 + e)[0]
        q = at(z, side * (GAP + 2.6), e0 + e + 0.010)[0]
        return p, (q - p).normalized()
    for i in range(count):
        for side in (-1, 1):
            (p, np_), (q, nq) = hole(side, i), hole(-side, i + 1)
            lift = 0.0014 if side > 0 else 0.0
            pts = [p.lerp(q, j / 8) + np_.lerp(nq, j / 8) * (0.0010 + lift * math.sin(math.pi * j / 8)) for j in range(9)]
            K.tube(lacing, pts, 0.0022, seg=8, mat="vpr.cord")
    for i in range(count + 1):
        for side in (-1, 1):
            p, d = hole(side, i, 0.0030)
            K.torus(lacing, 0.0034, 0.0012, "vp.iron-edge", seg=14, around=6, matrix=vlt13.lay_frame(p, d))
    # tied at the top: a knot and two ends hanging over the busk (at legendary the great rose sits above it)
    p, d = hole(1, 0, 0.0060)
    q, _ = hole(-1, 0, 0.0060)
    mid = (p + q) / 2
    side_ = Vector((1.0, 0.0, 0.0))
    lump(lacing, mid + d * 0.0010, side_, d, UP, 0.0050, 0.0040, 0.0040, "vpr.cord", seg=10, rows=6)
    for way in (-1, 1):
        tail = []
        for j in range(9):
            t = j / 8
            z = z_top - 0.006 - 0.050 * t
            tail.append(at(z, way * (1.5 + 5.0 * t), e0 + 0.0072 + 0.0010 * math.sin(math.pi * t))[0])
        K.tube(lacing, tail, [0.0020 - 0.0006 * j / 8 for j in range(9)], seg=8, mat="vpr.cord")
    out.append(P(lacing, "trunk", 30.0))
    return out


# ------------------------------------------------------------------------------------------------ the tall collar

COLLAR_HALF = 46.0  # its reach either side of the back (degrees), clear of raised arms
COLLAR_H = 0.250       # its height at the middle over the cape's top (to the temples)
COLLAR_FLARE = 0.150  # how far it flares out by its top
RIBS = 7
BACK = 0.026     # how far it leans back off the head as it rises
COLLAR_RULE = "trunk"


def tall_collar(m, tier, kind):
    """The cape's standing collar raised behind the head and flared out as a fan: black outside, crimson inside, its top
    edge scalloped between iron ribs on the inside; from epic its top edge and ends in gold."""
    saved = ct13.cape_at
    ct13.cape_at = hmlt13.light_cape_at(kind)
    try:
        return _tall_collar(m, tier, kind)
    finally:
        ct13.cape_at = saved


def _tall_collar(m, tier, kind, cols=73, rows=22):
    top_z = ct13.CAPE_TOP
    gold = m["gold"]
    edge_mat = gold if tier >= 3 else "vp.cape"
    c = body.TORSO(1.36)[3]

    def base(u, e):
        theta = 180.0 + (u - 0.5) * 2 * COLLAR_HALF
        q = ct13.cape_at(theta, top_z, 0.36, e)
        return q

    def rib_u(i):
        return i / (RIBS - 1)

    def height(u):
        arch = (1 - (2 * u - 1) ** 2) ** 0.55
        h = 0.110 + (COLLAR_H - 0.110) * arch
        # scalloped between the ribs: the edge dips between them, peaks at each
        f = (u * (RIBS - 1)) % 1.0
        scallop = math.sin(math.pi * f) ** 1.5
        return h - 0.022 * scallop * (0.4 + 0.6 * arch)

    def point(u, v, e):
        q = L(base(u, e))
        d = Vector((q.x, q.y - L(Vector((0.0, c, top_z))).y, 0.0)).normalized()
        h = height(u)
        # rising near upright behind the head, its sides flaring out as wings to frame it
        out_ = BACK * v ** 0.7 + COLLAR_FLARE * v ** 1.6 * (0.30 + 0.70 * (2 * u - 1) ** 2)
        return q + UP * (h * v) + d * out_
    im = IM("vpr.collar")
    us = [j / (cols - 1) for j in range(cols)]
    vs = [i / (rows - 1) for i in range(rows)]
    outer = [im.add([point(u, v, 0.0018) for u in us]) for v in vs]
    inner = [im.add([point(u, v, 0.0) for u in us]) for v in vs]
    top_mat = gold if tier >= 3 else "vp.cape"
    for i, (a, b) in enumerate(zip(outer, outer[1:])):
        mats = [edge_mat if j in (0, cols - 2) else (top_mat if i == rows - 2 and tier >= 3 else "vp.cape") for j in range(cols - 1)]
        im.bridge(a, b, "vp.cape", closed=False, mats=mats)
    for a, b in zip(inner, inner[1:]):
        im.bridge(b, a, "vp.cape-lining", closed=False)
    im.bridge(inner[-1], outer[-1], top_mat, closed=False)
    im.bridge(outer[0], inner[0], "vp.cape", closed=False)
    im.bridge([r[0] for r in inner], [r[0] for r in outer], edge_mat, closed=False)
    im.bridge([r[-1] for r in outer], [r[-1] for r in inner], edge_mat, closed=False)
    out = [P(im, COLLAR_RULE, 30.0)]
    # the ribs on the inside: black iron, from the base to the top edge's peaks, tapering
    ribs = IM("vpr.collar-ribs")
    for i in range(RIBS):
        u = min(max(rib_u(i), 0.012), 0.988)
        pts = [point(u, 0.04 + 0.94 * k / 20, -0.0018) for k in range(21)]
        K.tube(ribs, pts, [0.0026 - 0.0012 * k / 20 for k in range(21)], seg=8, mat="vp.iron")
        K.bead(ribs, point(u, 0.985, -0.0006), 0.0030, gold if tier >= 3 else "vp.iron-edge", seg=8)
    out.append(P(ribs, COLLAR_RULE, 30.0))
    return out


# ------------------------------------------------------------------------------------------------ the wrists' lace

LACE_S = 0.872              # where it comes from under the bracer (along the forearm)
LACE_LONG, LACE_FLARE = 0.040, 0.016


def wrist_lace(m):
    """Black lace falling from under the bracers over the hands, flaring (the clothing's ruffle, Q268)."""
    tier = m["tier"]
    fall = IM("vpr.wrist-lace")
    rows_ = vpcl13.lace_rows(tier, 0.72)
    solid = max(LACE_LONG - sum(r[1] for r in rows_), 0.006)

    def at(a, v, e):
        t = min(max(v / LACE_LONG, 0.0), 1.2)
        s = min(LACE_S + v / 0.46, 0.999)
        under = (0.5 + 0.5 * math.cos(math.radians(a - C.HANG_AT))) ** 1.2
        g = 0.0060 + e + LACE_FLARE * t ** 0.85 * (0.50 + 0.50 * under) + 0.0036 * t * math.cos(math.radians(a * 9 + 40))
        return arm(s, g, arc=(a, a), count=1)[0][0]
    cols, rr = 72, max(3, int(solid / 0.006) + 1)
    C.layered(fall, [[at(360.0 * j / cols, solid * i / (rr - 1), 0.0013) for j in range(cols)] for i in range(rr)],
              [[at(360.0 * j / cols, solid * i / (rr - 1), 0.0) for j in range(cols)] for i in range(rr)], "vpr.lace", "vpr.lace")
    vpcl13.lace(fall, lambda a, v, e: at(a, solid + v, e), 0.0, 360.0, 9, rows_, mat="vpr.lace")
    return P(both(fall), "arm", 30.0)


# ------------------------------------------------------------------------------------------------ the heels

def heels(ctx):
    """Crimson heels under the boots (the clothing's, Q260, grown round the boots' shoes)."""
    from mathutils.geometry import convex_hull_2d
    im = IM("vpr.heels")
    for name in ("shoe", "shoe-right"):
        pts = [ctx["pieces"][name].matrix_world @ v.co for v in ctx["pieces"][name].data.vertices]
        back = max(p.y for p in pts if p.z < 0.030)
        low = [(p.x, p.y) for p in pts if p.z < 0.026 and p.y > back - 0.060]
        ring = [Vector(low[i]) for i in convex_hull_2d(low)]
        mid = sum(ring, Vector((0.0, 0.0))) / len(ring)
        rows = []
        for z, grow in ((0.0330, 0.0060), (0.0322, 0.0072), (0.016, 0.0052), (0.0, 0.0058)):
            rows.append(im.add([Vector((p.x, p.y, 0.0)) + Vector(((p - mid).normalized().x, (p - mid).normalized().y, 0.0)) * grow + UP * z for p in ring]))
        for a, b in zip(rows, rows[1:]):
            im.bridge(a, b, "vpr.heel")
        im.cap(rows[0], "vpr.heel")
        im.cap(list(reversed(rows[-1])), "vpr.heel")
    return P(im, "skin:shoe,shoe-right", 30.0)


# ------------------------------------------------------------------------------------------------ the look

def look_of(kind, m):
    look = vlt13.look_of(kind, m)
    look["baldric"] = False                 # (the leather armour's strap would cross the front lacing: left off)
    old = look["extras"]
    tier = m["tier"]

    def extras(ctx, m, geo):
        out = old(ctx, m, geo)
        out += corset(m, geo, kind, tier)
        out += tall_collar(m, tier, kind)
        out.append(wrist_lace(m))
        out.append(heels(ctx))
        return out
    look["extras"] = extras
    return look


def build(kind, tier, ctx):
    with _corseted():
        out = light13.build(kind, tier, ctx, MAKER, look_of)
    return [p for p in out if "obj" in p or (p["im"].name not in LEFT_OUT)]


TYPES = {k: (lambda ctx, tier, k=k: build(k, tier, ctx)) for k in ("scale-armor", "brigandine", "leather-armor")}


def outfit(kind, tier, ctx):
    out = []
    for one in kind.split("+"):
        out += TYPES[one](ctx, tier)
    return skirtrule13.robed(out)          # (Q334: the skirts on the robe rule)
