# cloth13.py: the frame every maker's clothing shares (GM3 step 13, the manager's scratch). The user's answers
# (2026-12-14): Q199 the Institute of Magic first, setting this frame; Q200 the shapes as the old game (SE 425-470): the
# robe ankle-length and flared, its front wrapped over (a trim band from the shoulder to the hip), a sash at the waist,
# wide sleeves with trimmed cuffs, a trimmed hem; the coat fitted and belted, fitted sleeves, tails to the knee open at
# the front below the belt, a trimmed hem; the garb a tunic to the hips with a wide sash and wide sleeves; Q201 a hood in
# the weave worn down, toggled up (Q203: per hero; both states modelled); Q202 under the coat and the garb men wear
# trousers and boots, women a skirt and long boots; Q204 the women's skirt short (to mid-thigh), the boots up to the knees;
# Q205 soft shoes under the robe; Q208 a metal trim drawn as metal-thread braid. Clothing's parts (the old game): the
# weave (the cloth), the lining (inside it and the legwear) and the trim (fabric or metal).
# A maker's module gives its look through a `look` dict (see `build`). The hood is built down, or up where HOOD is set.
# (GM3 step 18: the manager's step 13 module as approved but for what the family sets or the game's palette fills, each
# marked so: the hood and the trim's kind set by build.py, the buckle's metal and the strap as slots.)
import math

from mathutils import Vector

import body
import fitkit as G
import itemkit as K
import light13 as LT
from arm13 import P, Head, arm_lining, part
from elt13 import ribbon
from fitkit import L, arm, both, front, trunk
from itemkit import IM, smoothstep

# the sheets' choice per rarity (a forged piece shows the player's own): the weave, the lining, the trim
WEAVES = ["wool", "magithread", "dragonvein", "voidthread", "woven-starlight"]
LININGS = ["linen", "steel-thread", "velvet", "woven-mana", "gold-vulcan-thread"]
TRIMS = ["iron", "damascus-steel", "golden-thread", "vulcan-alloy", "star-metal"]
K.material("cl.shoe", "#5b4637", "#30241b", band=0.30)
K.material("lt.strap", "#6a442c", "#3a2418", band=0.30)      # (GM3 step 18: light13's, whose own strap is a part's slot there)

NECK = 1.352            # the garments' neckline at the sides (modelled)
HIP = 0.905             # where the trunk's cloth gives way to the skirts
CL_G = 0.0062           # the cloth's outer face over the body
THICK = 0.0016          # the cloth's thickness (its lining inside)
HEMS = {"robe": 0.118, "coat": 0.470, "garb": 0.820}
SLEEVE_END = {"robe": 0.840, "coat": 0.880, "garb": 0.800}
WAIST = {"robe": 0.977, "coat": 0.988, "garb": 0.960}   # where the skirt takes over from the trunk, under the sash or belt
PANEL_OFF = 0.0058       # how far a skirt's front and back panels stand off its halves
SKIRT_HEM = 0.640       # the women's skirt (Q204: to mid-thigh)
KNEE_BOOT = 0.478       # the women's boots' top (Q204: up to the knees); the men's are the light armour's (just below)
UP = Vector((0.0, 0.0, 1.0))


HOOD = [False]          # (GM3 step 18: the hood built up; build.py sets it for each garment, step 13's HOOD=up)


def hood_up():
    return HOOD[0]


# ------------------------------------------------------------------------------------------------ materials

# The key of the trim's material on what only a metal trim has (its braid, Q208). (GM3 step 18: apart from the trim's, so that
# build.py can take the braid off a piece into one of its own, braid_of, and the rest is the fabric trim's piece.)
BRAID = "braid"


def braid_of(im):
    """Takes a piece's braid out of it into a piece of its own (None: it has none)."""
    if not any(mat.startswith(BRAID + "/") for mat in im.m):
        return None
    halves = im, IM(im.name + "-braid")
    v, f, m = im.v, im.f, im.m
    for out, braided in zip(halves, (False, True)):
        out.v, out.f, out.m = [], [], []
        own = [(face, mat) for face, mat in zip(f, m) if mat.startswith(BRAID + "/") == braided]
        at = {i: k for k, i in enumerate(sorted({i for face, _ in own for i in face}))}
        out.v = [v[i] for i in at]
        out.f = [tuple(at[i] for i in face) for face, _ in own]
        out.m = [mat for _, mat in own]
    return halves[1]


def materials(kind, tier, maker):
    weave = part("weave", maker, WEAVES[tier], tier)
    lin = part("lining", maker, LININGS[tier], tier)
    trim = part("trim", maker, TRIMS[tier], tier)
    over = part(BRAID, maker, TRIMS[tier], tier)
    return dict(weave=weave.m("body"), weave_edge=weave.m("edge"), weave_deep=weave.m("deep"),
                lining=lin.m("body"), lining_edge=lin.m("edge"), lining_deep=lin.m("deep"),
                trim=trim.m("body"), trim_deep=trim.m("deep"), braid=trim.kind == "metal", braid_trim=over.m("body"), braid_deep=over.m("deep"),
                strap="lt.strap", metal=weave.m("metal"), boot="lt.boot", weave_part=weave, kind=kind, tier=tier)


# ------------------------------------------------------------------------------------------------ surfaces

def neck_z(degrees):
    """The neckline: round, a little lower at the front."""
    return NECK - 0.016 * front(degrees, 2.2)


def body_g(degrees, z):
    """The cloth's stand-off over the trunk: it falls straight from the bust or the chest (LT.CLEAR)."""
    g = CL_G + LT.FILL * smoothstep(1.170, 1.085, z) * front(degrees, 1.2)
    if LT.CLEAR[0] is not None:
        g = max(g, LT.CLEAR[0].need(degrees, z) + CL_G - 0.0010)
    return g


TORSO_AT = [None]


def torso_at(z, degrees, e=0.0):
    """(built point, outward normal) on the garment's trunk."""
    if TORSO_AT[0] is None:
        TORSO_AT[0] = LT.trunk_surface(body_g)
    p = TORSO_AT[0](z, degrees, e)[0]
    q = TORSO_AT[0](z, degrees, e + 0.010)[0]
    return p, (q - p).normalized()


def layered(im, outer, inner, out_mat, in_mat, closed=True, rim=None, mats=None):
    """Cloth with its lining: rows of points outside and inside, bridged; the rims (top, bottom and, open, the sides)
    in `rim`; in_mat a material or a rule of the row's share (0 the first)."""
    o = [im.add(r) for r in outer]
    i = [im.add(r) for r in inner]
    for a, b in zip(o, o[1:]):
        im.bridge(a, b, out_mat, closed=closed, mats=mats)
    for k, (a, b) in enumerate(zip(i, i[1:])):
        im.bridge(b, a, in_mat(k / max(len(i) - 2, 1)) if callable(in_mat) else in_mat, closed=closed)
    r = rim or out_mat
    im.bridge(i[0], o[0], r, closed=closed)
    im.bridge(o[-1], i[-1], r, closed=closed)
    if not closed:
        im.bridge([x[0] for x in i], [x[0] for x in o], r, closed=False)
        im.bridge([x[-1] for x in o], [x[-1] for x in i], r, closed=False)


def band(im, centres, normals, half, m, lift=0.0012):
    """A trim band laid along a line on the cloth (half its width `half`); a metal trim is braid (Q208): the band in
    the metal with a zigzag of the darker metal along it."""
    lifted = [c + n * lift for c, n in zip(centres, normals)]
    ribbon(im, lifted, normals, half, 0.0010, m["trim"], seg=10)
    braid(im, lifted, normals, half, m)


def bridged(centres, normals, reach=0.036):
    """A line on the cloth lifted over its hollows, as a stiff band lies (under the bust the cloth covered the trim)."""
    out = []
    for i, (p, n) in enumerate(zip(centres, normals)):
        over = 0.0
        for k in range(1, len(centres)):
            if i - k < 0 or i + k >= len(centres) or (centres[i + k] - p).length > reach:
                break
            over = max(over, ((centres[i - k] + centres[i + k]) / 2 - p).dot(n))
        out.append(p + n * over)
    return out


def over_chest(centres, normals, zs, half, low):
    """A trim band slanting over the chest (the robe's wrapped front), lying as a stiff band does: bridged over the hollow
    under the bust, its turns eased, and lifted wherever the cloth stood over one of its edges; down to the cloth again at
    `low`, where the sash takes it (`zs` the modelled heights)."""
    from mathutils.bvhtree import BVHTree
    n = len(centres)
    rows = [1.345 - (1.345 - low) * i / 70 for i in range(71)]
    grid = [[torso_at(z, -60.0 + 2.5 * j, 0.0)[0] for j in range(49)] for z in rows]
    tree = BVHTree.FromPolygons([p for row in grid for p in row],
                                [(i * 49 + j, i * 49 + j + 1, (i + 1) * 49 + j + 1, (i + 1) * 49 + j) for i in range(70) for j in range(48)])
    ns = list(normals)
    for _ in range(4):
        ns = [ns[0]] + [(a + 2 * b + c).normalized() for a, b, c in zip(ns, ns[1:], ns[2:])] + [ns[-1]]
    ps = bridged(centres, ns)
    for _ in range(10):
        ps = [ps[0]] + [(a + 2 * b + c) / 4 for a, b, c in zip(ps, ps[1:], ps[2:])] + [ps[-1]]
    need = []
    for i, (p, nn) in enumerate(zip(ps, ns)):
        t = (ps[min(i + 1, n - 1)] - ps[max(i - 1, 0)]).normalized()
        w = t.cross((nn - t * nn.dot(t)).normalized()).normalized()
        up = 0.0
        for f in (-1.0, -0.66, -0.33, 0.0, 0.33, 0.66, 1.0):
            q = p + w * (half * f)
            hit = tree.ray_cast(q + nn * 0.06, -nn, 0.12)
            if hit[0] is not None:
                up = max(up, (hit[0] - q).dot(nn) + 0.0004)
        need.append(up)
    for _ in range(6):
        need = [max(b, (a + 2 * b + c) / 4) for a, b, c in zip([need[0]] + need[:-1], need, need[1:] + [need[-1]])]
    out = []
    for c, p, nn, up, z in zip(centres, ps, ns, need, zs):
        out.append(c.lerp(p + nn * up, smoothstep(low, low + 0.045, z)))
    return out, ns


def braid(im, lifted, normals, half, m):
    """A metal trim's zigzag (Q208) along a line on the trim's face."""
    if not m["braid"]:
        return
    pts, run, side = [], 0.0, 1
    pts.append(lifted[0] + normals[0] * 0.0010)
    for a, b, n in zip(lifted, lifted[1:], normals[1:]):
        run += (b - a).length
        if run >= 0.0065:
            run = 0.0
            t = (b - a).normalized()
            w = t.cross(n).normalized()
            pts.append(b + n * 0.0010 + w * side * half * 0.62)
            side = -side
    if len(pts) > 2:
        K.tube(im, pts, 0.0007, seg=5, mat=m["braid_deep"])


def seat(degrees, z):
    """The seat's rise under a skirt: the cloth falls straight from the buttocks behind (it hangs from the hips' ring)."""
    return 0.024 * front(degrees + 180.0, 1.2) * smoothstep(HIP + 0.010, HIP - 0.050, z)


def panel_e(z, off, top):
    """A panel's stand-off over the halves: a millimetre at the skirt's top (under the sash or the belt), growing to `off`
    over the hips."""
    return off * (0.25 + 0.75 * smoothstep(top, top - 0.10, z))


def skirt_surface(top, hem, flare, kx=1.0, ky=0.7, legs=0.022, less=None):
    """A skirt from the waist (`top`, under the sash or the belt), widening smoothly over the hips to hang from the hips'
    ring clear of the thighs, flaring toward the hem (the flare's share sideways and forward): at(z, degrees, extra) ->
    (built point, built centre); `less(z)` brings it in (a skirt worn under it)."""
    cy = body.TORSO(HIP)[3]
    join = HIP - 0.020

    def trunk_at(z, k0, w, gg):
        return G.trunk_point(z, k0, gg, hull=True).lerp(G.trunk_point(z, (k0 + 1) % G.COUNT, gg, hull=True), w)

    def hang(z, k0, w, degrees, e, lo):
        p = trunk_at(HIP, k0, w, body_g(degrees, HIP) + seat(degrees, z) - lo + e)
        fl = flare * smoothstep(HIP, hem, z)
        p = Vector((p.x * (1 + fl * kx), cy + (p.y - cy) * (1 + fl * ky), z))
        return G.clear_legs(p, legs * (0.55 + 0.45 * smoothstep(join, join - 0.15, z)) + e - lo * 0.5)

    # below the hips the cloth falls straight from where the thighs hold it widest to the hem (its outline a taut line,
    # not following the thigh in and then breaking into the flare): per angle, how far out of hang() that line lies
    steps = 40
    heights = [join + (hem - join) * i / steps for i in range(steps + 1)]
    taut = {}

    def line(k):
        if k not in taut:
            pts = [hang(z, k, 0.0, 360.0 * k / G.COUNT, 0.0, less(z) if less else 0.0) for z in heights]
            out = []
            for values in ([abs(p.x) for p in pts], [abs(p.y - cy) for p in pts]):
                hull = []                                  # the upper hull of the outline over the height
                for i, v in enumerate(values):
                    while len(hull) >= 2 and (hull[-1][1] - hull[-2][1]) * (i - hull[-2][0]) <= (v - hull[-2][1]) * (hull[-1][0] - hull[-2][0]):
                        hull.pop()
                    hull.append((i, v))
                over = []
                j = 0
                for i, v in enumerate(values):
                    while j < len(hull) - 2 and hull[j + 1][0] < i:
                        j += 1
                    (i0, v0), (i1, v1) = hull[j], hull[min(j + 1, len(hull) - 1)]
                    over.append(max(0.0, (v0 + (v1 - v0) * (i - i0) / max(i1 - i0, 1)) - v))
                out.append(over)
            taut[k] = out
        return taut[k]

    def fall(z, k0, w, degrees, e, lo):
        p = hang(z, k0, w, degrees, e, lo)
        f = min(max((join - z) / (join - hem), 0.0), 1.0) * steps
        i = min(int(f), steps - 1)
        t = f - i
        dx, dy = 0.0, 0.0
        for k, share in ((k0, 1 - w), ((k0 + 1) % G.COUNT, w)):
            ox, oy = line(k)
            dx += share * (ox[i] * (1 - t) + ox[i + 1] * t)
            dy += share * (oy[i] * (1 - t) + oy[i + 1] * t)
        return Vector((p.x + math.copysign(dx, p.x), p.y + math.copysign(dy, p.y - cy), p.z))

    def at(z, degrees, e):
        f = (degrees % 360.0) / 360.0 * G.COUNT
        k0 = int(math.floor(f)) % G.COUNT
        w = f - math.floor(f)
        lo = less(z) if less else 0.0
        if z <= join:
            p = fall(z, k0, w, degrees, e, lo)
        else:
            zz = max(z, HIP)
            p0 = trunk_at(zz, k0, w, body_g(degrees, zz) - lo + e)
            p1 = hang(join, k0, w, degrees, e, lo)
            p = p0.lerp(p1, smoothstep(top, join, z))
            p = Vector((p.x, p.y, z))
        return L(p), L((0, body.TORSO(min(max(z, 0.78), 1.36))[3], z))
    return at


def on_surface(at, z, degrees, e):
    p = at(z, degrees, e)[0]
    q = at(z, degrees, e + 0.010)[0]
    return p, (q - p).normalized()


# ------------------------------------------------------------------------------------------------ the trunk, sleeves

def torso(m, kind, low, look=None, rows=30):
    """The garment from the neckline to `low` (under the sash or the belt, where the skirt takes over), lined; its
    neckline's edge bound in the trim."""
    im = IM(f"cl.{kind}-body")

    def ring(t, e):
        zf = (lambda d: neck_z(d) + (low - neck_z(d)) * t)
        return trunk(zf, lambda d: body_g(d, zf(d)) + e, hull=True)[0]
    # (lined in its colour where the neck shows it; by the armholes the weave, where a raised arm opens them)
    layered(im, [ring(i / (rows - 1), 0.0) for i in range(rows)], [ring(i / (rows - 1), -THICK) for i in range(rows)],
            m["weave"], lambda t: m["lining"] if t < 0.06 else m["weave"])
    top = ring(0.0, 0.0012)
    normals = [(b - a).normalized() for a, b in zip(top, ring(0.0, 0.0112))]
    band(im, top + top[:1], normals + normals[:1], 0.0050, m)
    extra = (look or {}).get("chest_extra")     # (sewn on: in the cloth's own piece, so its ink is the fine inner line)
    if extra:
        extra(im, m)
    return P(im, "trunk", 40.0)


HANG_AT = 100.0          # where a wide sleeve hangs lowest round the arm (90 the back: the forearm's underside when the arm is bent)


def sleeve_g(kind, s):
    """How far a sleeve stands off the arm at a share of it, a rule of the angle round it: the robe's and the garb's easy
    over the upper arm, hanging below the forearm in a deep bag and staying close at the elbow's inner side (an even bell
    folds in through the arm there when it bends); the coat's fitted."""
    if kind == "coat":
        return lambda a: 0.0044 + 0.0016 * smoothstep(0.5, 1.0, s)
    deep, near = (0.084, 0.013) if kind == "robe" else (0.060, 0.010)
    base = 0.0058 + 0.0026 * smoothstep(0.10, 0.40, s)
    fall = smoothstep(0.43, SLEEVE_END[kind], s) ** 1.25

    def g(a):
        under = (0.5 + 0.5 * math.cos(math.radians(a - HANG_AT))) ** 1.5
        return base + fall * (near + (deep - near) * under)
    return g


def sleeves(m, kind, look):
    im = IM(f"cl.{kind}-sleeve")
    s0, s1 = 0.030, SLEEVE_END[kind]
    rows = 30

    def grown(s, e):
        g = sleeve_g(kind, s)
        return arm(s, lambda a: g(a) + e, count=40)[0]

    def ring(t, e):
        s = s0 + (s1 - s0) * t
        return grown(s, e)
    layered(im, [ring(i / (rows - 1), 0.0) for i in range(rows)], [ring(i / (rows - 1), -THICK) for i in range(rows)],
            m["weave"], lambda t: m["lining"] if t > 0.45 else m["weave"])
    # the cuff's band (the coat's a turned-back cuff in the weave, its top edged)
    if kind == "coat":
        cuff = IM(f"cl.{kind}-cuff")

        def c_ring(t, e):
            s = s1 - 0.075 + 0.075 * t
            return grown(s, 0.0030 + e)
        layered(cuff, [c_ring(i / 5, 0.0) for i in range(6)], [c_ring(i / 5, -THICK) for i in range(6)], m["weave"], m["lining"])
        edge = c_ring(0.0, 0.0010)
        normals = [(b - a).normalized() for a, b in zip(edge, c_ring(0.0, 0.0110))]
        band(cuff, edge + edge[:1], normals + normals[:1], 0.0042, m)
        im.merge(cuff)
    else:
        end = ring(1.0 - 0.030, 0.0)
        normals = [(b - a).normalized() for a, b in zip(end, ring(1.0 - 0.030, 0.010))]
        band(im, end + end[:1], normals + normals[:1], 0.0070, m)
    extra = look.get("sleeve_extra")
    if extra:
        extra(im, m, ring)
    # moving as the arm's skin under it does: by the arm rule's shares a sleeve standing off the elbow folds in through
    # it when the arm bends
    return P(both(im), "arm", 40.0)


# ------------------------------------------------------------------------------------------------ skirts

def skirt_parts(m, kind, top, hem, flare, look, rule_sides="robe", front_span=24.0, opening=None):
    """A garment's skirt from `top` (the waist) to `hem` as halves beside the thighs (rule_sides) with a panel before
    and behind (hanging), lined, its hem banded; opening(z) (degrees): the coat's cut-away front (no front panel, the
    halves from there)."""
    at = look["skirt_at"] if look.get("skirt_at") else skirt_surface(top, hem, flare)      # (a maker's own, over a gown)
    short = kind == "garb"
    # the hem's trim and the look's lines are rows of the cloth itself, raised a little (a band laid on it cuts in and out
    # where a raised thigh folds it): (from, to) above the hem, material, how far raised
    stripes = [look.get("hem_band", (0.0050, 0.0270)) + (m["trim"], 0.0014)]
    if look.get("hem_stripes"):
        stripes += look["hem_stripes"](kind)
    # (the coat finer and its lining further in: between the thighs a stride twists its back, and the outside cut through)
    step = {"garb": 0.008, "coat": 0.010, "robe": 0.016}[kind]
    if opening and kind == "robe":       # (a robe worn open: as fine as the coat, its lining further in behind the knees)
        step = 0.010
    inside = 0.0125 if opening and kind == "robe" else 0.0045 if opening else 0.0030
    plain = [top + (hem - top) * i / max(10, int((top - hem) / step)) for i in range(max(10, int((top - hem) / step)) + 1)]
    levels = [(z, 0.0) for z in plain if all(not lo - 0.0015 < z - hem < hi + 0.0015 for lo, hi, _, _ in stripes)]
    for lo, hi, _, lift in stripes:
        levels += [(hem + hi + 0.0004, 0.0), (hem + hi, lift), (hem + lo, lift), (hem + lo - 0.0004, 0.0)]
        if hi - lo > 0.008:
            levels.append((hem + (lo + hi) / 2, lift))
    levels.sort(key=lambda r: -r[0])

    def cloth_of(z):
        for lo, hi, mat, _ in stripes:
            if lo - 0.0002 < z - hem < hi + 0.0002:
                return mat
        return m["weave"]
    out = []
    pieces = [("side", None, 176.0, 0.0, rule_sides)]
    if not opening:
        pieces[0] = ("side", 4.0, 176.0, 0.0, rule_sides)
        pieces.append(("front", -front_span, front_span, PANEL_OFF, "robe"))
    pieces.append(("back", 180.0 - front_span, 180.0 + front_span, PANEL_OFF + (BACK_OFF if kind == "coat" else 0.0), "robe"))
    for name, a0, a1, off, rule in pieces:
        im = IM(f"cl.{kind}-skirt-{name}")
        cols = max(8, int((a1 - (a0 if a0 is not None else 10.0)) / {"garb": 1.5, "coat": 1.8, "robe": 2.5}[kind]))

        def start(z, a0=a0):
            return a0 if a0 is not None else 4.0 + opening(z)

        def row(z, e, a1=a1, off=off, cols=cols, start=start):
            a0 = start(z)
            return [at(z, a0 + (a1 - a0) * j / (cols - 1), panel_e(z, off, top) + e)[0] for j in range(cols)]
        # (over the hips the inner side in the weave too, where a raised thigh folds it outward)
        # (the coat's open front shows it, so there it is the lining all the way)
        inner_low = 9.0 if opening else {"robe": 0.560, "garb": 0.800, "coat": 9.0}[kind]
        o = [im.add(row(z, e)) for z, e in levels]
        i = [im.add(row(z, -inside)) for z, _ in levels]
        for k in range(len(levels) - 1):
            z = (levels[k][0] + levels[k + 1][0]) / 2
            im.bridge(o[k], o[k + 1], cloth_of(z), closed=False)
            im.bridge(i[k + 1], i[k], m["weave"] if z > inner_low else m["lining"], closed=False)
        im.bridge(i[0], o[0], m["weave"], closed=False)
        im.bridge(o[-1], i[-1], m["weave"], closed=False)
        im.bridge([x[0] for x in i], [x[0] for x in o], m["weave"], closed=False)
        im.bridge([x[-1] for x in o], [x[-1] for x in i], m["weave"], closed=False)
        # the hem's band
        zb = hem + 0.016
        b0 = start(zb)
        cs = [at(zb, b0 + (a1 - b0) * j / (cols * 2 - 1), off + 0.0)[0] for j in range(cols * 2)]
        ns = [(at(zb, b0 + (a1 - b0) * j / (cols * 2 - 1), off + 0.010)[0] - c).normalized() for j, c in enumerate(cs)]
        braid(im, [c + n * 0.0014 for c, n in zip(cs, ns)], ns, 0.0110, m)
        if opening and name == "side":
            # the opening's edge, banded down from the waist
            zs = [top - 0.012 + (hem + 0.006 - top + 0.012) * i / 40 for i in range(41)]
            cs = [at(z, start(z) + 1.2, off)[0] for z in zs]
            ns = [(at(z, start(z) + 1.2, off + 0.010)[0] - c).normalized() for z, c in zip(zs, cs)]
            band(im, cs, ns, 0.0060, m)
        extra = look.get("skirt_extra")
        if extra:
            extra(im, m, kind, name, at, b0, a1, off, top, hem)
        out.append(P(both(im) if name == "side" else im, rule, 40.0))
    return out, at


# ------------------------------------------------------------------------------------------------ the three garments

def robe(m, look):
    top = WAIST["robe"]
    out = [torso(m, "robe", top - 0.009, look), sleeves(m, "robe", look)]
    parts, at = skirt_parts(m, "robe", top, HEMS["robe"], 0.55, look, front_span=26.0)
    out += parts
    # the wrapped front: a band from the left shoulder by the neck across to the right hip, then down the front panel's
    # edge to the hem
    im = IM("cl.robe-wrap")
    keys = [(34.0, neck_z(34.0) - 0.004), (14.0, 1.250), (-8.0, 1.130), (-22.0, 1.020), (-26.0, top + 0.004)]
    from elt13 import spline
    path = spline(keys, 60)
    cs, ns = [], []
    for a, z in path:
        p, n = torso_at(z, a, 0.0)
        cs.append(p)
        ns.append(n)
    cs, ns = over_chest(cs, ns, [z for _, z in path], 0.0085, top)
    zs = [top - (top - HEMS["robe"] - 0.030) * i / 56 for i in range(1, 57)]
    for z in zs:
        # (all its width on the panel, along its edge: centred on the edge the halves' cloth covered half of it)
        # (and on its face: at 4 mm it lay inside the panel, which stands PANEL_OFF off)
        e = panel_e(z, PANEL_OFF, top) + 0.0008
        q, c = at(z, -26.0, e)[:2]
        inset = math.degrees(0.0092 / max((Vector((q.x, q.y, 0.0)) - Vector((c.x, c.y, 0.0))).length, 0.05))
        p, n = on_surface(at, z, -26.0 + 0.8 + (inset - 0.8) * smoothstep(top, top - 0.022, z), e)
        cs.append(p)
        ns.append(n)
    band(im, cs, ns, 0.0085, m)
    out.append(P(im, "robe", 40.0))
    wrap_path = (path, zs)
    # the sash at the waist, knotted at the left front, its ends hanging
    out += sash(m, look, at, top, 0.962, 0.992, 0.0030, knot=-38.0, ends=(0.150, 0.120))
    return out, dict(skirt=at, wrap=wrap_path, top=top)


def coat_opening(z):
    """The coat's front opening below the belt (degrees each side of the middle, beyond 4): narrow at the waist, cut
    away toward the hem."""
    u = min(max((WAIST["coat"] - z) / (WAIST["coat"] - HEMS["coat"]), 0.0), 1.0)
    return 4.0 + 15.0 * u ** 1.25


def coat(m, look):
    top = WAIST["coat"]
    out = [torso(m, "coat", top - 0.009, look), sleeves(m, "coat", look)]
    parts, at = skirt_parts(m, "coat", top, HEMS["coat"], 0.24, look, front_span=22.0, opening=coat_opening)
    out += parts
    # the front's closing edge from the neck to the belt
    im = IM("cl.coat-front")
    zs = [neck_z(0.0) - 0.004 - (neck_z(0.0) - 0.004 - top) * i / 50 for i in range(51)]
    cs, ns = zip(*[torso_at(z, 0.0, 0.0) for z in zs])
    band(im, bridged(cs, ns), list(ns), 0.0060, m)
    out.append(P(im, "trunk", 40.0))
    out.append(belt(m, look, 0.972, 1.004))
    return out, dict(skirt=at, top=top)


def garb(m, look):
    top = WAIST["garb"]
    out = [torso(m, "garb", top - 0.009, look), sleeves(m, "garb", look)]
    parts, at = skirt_parts(m, "garb", top, HEMS["garb"], 0.10, look, front_span=22.0)
    out += parts
    out += sash(m, look, at, top, 0.925, 0.995, 0.0032, knot=-44.0, ends=(0.150, 0.118), wide=True)
    return out, dict(skirt=at, top=top)


def sash(m, look, at, join, z0, z1, g, knot, ends, wide=False):
    """A sash round the waist in the trim, knotted at the front at `knot` degrees, its two ends hanging: over the trunk
    above `join`, over the skirt (`at`) below it, moving as the skirt does."""
    im = IM("cl.sash")

    def face(z, d, e):
        if z >= join:
            return torso_at(z, d, e + 0.0010)
        return on_surface(at, z, d, panel_e(z, 0.0040, join) + e)

    def ring(t, e):
        z = z0 + (z1 - z0) * t
        return [face(z, 360.0 * j / 120, g + e)[0] for j in range(120)]

    def centre(t):
        z = z0 + (z1 - z0) * t
        return L(Vector((0.0, body.TORSO(min(max(z, 0.78), 1.36))[3], z)))
    G.plate(im, lambda t, e: (ring(t, e), centre(t)), 8, m["trim"], None, (), thick=0.0024)
    if m["braid"]:
        for zc in ((z0 + z1) / 2,) if not wide else (z0 + (z1 - z0) * 0.22, z1 - (z1 - z0) * 0.22):
            cs, ns = zip(*[face(zc, 360.0 * j / 200, g + 0.0004) for j in range(201)])
            band(im, list(cs), list(ns), 0.0050, dict(m, trim=m["braid_trim"]), lift=0.0004)
    if not look.get("sash_knot", True):          # (the maker ties its own sash there: Elven's silk)
        return [P(im, "robe", 40.0)]
    zc = (z0 + z1) / 2
    p, n = face(zc, knot, g + 0.0040)
    from elt13 import lump
    side = Vector((n.y, -n.x, 0.0)).normalized()
    K_r = (z1 - z0) * (0.30 if wide else 0.70)
    lump(im, p, side, n, UP, K_r * 0.95, 0.0070, K_r * 0.85, m["trim"], seg=14, rows=8)
    hang = IM("cl.sash-ends")
    for j, (length, dx) in enumerate(((ends[0], -0.011 if wide else -0.006), (ends[1], 0.012 if wide else 0.008))):
        pts, normals = [], []
        zk = zc - K_r * 0.6
        for i in range(13):
            # lying down the skirt, the one end a little apart from the other
            z = zk - length * i / 12
            q, nn = face(z, knot, g + 0.0022 + 0.0016 * j + 0.0025 * math.sin(math.pi * i / 12))
            pts.append(q + side * (dx + 0.004 * j * i / 12))
            normals.append(nn)
        ribbon(hang, pts, normals, [(0.0125 if wide else (z1 - z0) * 0.42) * (0.86 + 0.28 * i / 12) for i in range(13)], 0.0012, m["trim"], seg=10)
    return [P(im, "robe", 40.0), P(hang, "robe", 40.0)]


def belt(m, look, z0, z1):
    """The coat's leather belt with its buckle (the old game's)."""
    im = IM("cl.belt")
    G.plate(im, lambda t, e: trunk(z0 + (z1 - z0) * t, lambda d: body_g(d, z0 + (z1 - z0) * t) + 0.0040 + e, hull=True), 4,
            m["strap"], None, (), thick=0.0030)
    zc = (z0 + z1) / 2
    p, n = torso_at(zc, 0.0, 0.0040 + 0.0036)
    w, h = 0.019, (z1 - z0) * 0.80 + 0.006
    frame = [Vector((p.x - w, p.y, p.z - h / 2)), Vector((p.x + w, p.y, p.z - h / 2)), Vector((p.x + w, p.y, p.z + h / 2)),
             Vector((p.x - w, p.y, p.z + h / 2))]
    K.tube(im, frame + frame[:1], 0.0024, seg=8, mat=look.get("buckle", m["metal"]), caps=False)
    return P(im, "trunk")


# ------------------------------------------------------------------------------------------------ the hood

def clear_ground(look, p, degrees, z, gap):
    """How far a point of the hood must go out to clear what the maker laid over the shoulders by `gap` (0 without)."""
    ground = look.get("ground")
    if not ground:
        return 0.0
    radius, cy = ground
    return max(0.0, radius(z, degrees) + gap - math.hypot(p.x, p.y - cy))


def hood_down(m, look):
    """The hood worn down (Q201): a soft bag lying on the upper back to a rounded point, its opening standing open behind
    the neck, the rim trimmed, the lining showing inside; a few drape folds under the rim."""
    im = IM("cl.hood-down")
    rows, cols = 26, 41
    wide = 66.0

    def on(z, a, e):
        """A point off the trunk, also above the neckline."""
        zz = min(z, 1.351)
        add = clear_ground(look, torso_at(zz, a, 0.0)[0], a, zz, 0.0)
        return torso_at(zz, a, e + add)[0] + UP * (z - zz)

    def rim(u):
        """(height, how far off the back) of the opening's edge: high beside the neck, sagging open behind it."""
        mid = max(0.0, 1.0 - u * u)
        return 1.346 + 0.016 * math.sin(math.pi * min(abs(u), 1.0)) ** 2 - 0.040 * mid ** 1.6, 0.0085 + 0.036 * mid ** 0.9

    def row(t, e):
        w = wide * max(0.0, 1.0 - t ** 2.3) ** 0.55 + 2.5
        pts = []
        for j in range(cols):
            u = -1.0 + 2.0 * j / (cols - 1)
            mid = max(0.0, 1.0 - u * u)
            z0, e0 = rim(u)
            z1 = 1.172 + 0.034 * abs(u) ** 1.5
            z = z0 + (z1 - z0) * t ** 0.94
            off = e0 + (0.0080 - e0) * smoothstep(0.0, 1.0, t ** 1.15) + 0.013 * math.sin(math.pi * t) ** 0.9 * mid ** 0.7
            # the drape: shallow folds hanging from the rim's two sides, dying out toward the point
            if look.get("ground"):          # its sides run in under themselves on the shoulders (nothing lies over them there)
                off -= 0.0125 * smoothstep(0.86, 1.0, abs(u)) * smoothstep(0.5, 0.1, t)
            off += 0.0034 * math.sin(2 * math.pi * (2.6 * t + 0.35 * u * u)) * mid * smoothstep(0.03, 0.16, t) * smoothstep(0.80, 0.45, t)
            pts.append(on(z, 180.0 + u * w, off + e))
        return pts

    def throat(s):
        """Inside the opening: the lining from the rim down into the bag and up to the neck."""
        out = []
        for j in range(cols):
            u = -1.0 + 2.0 * j / (cols - 1)
            mid = max(0.0, 1.0 - u * u)
            a = 180.0 + u * (wide + 2.5) * (1 - 0.06 * s)
            z0, e0 = rim(u)
            z = z0 + (neck_z(a) - 0.004 - z0) * s - 0.030 * math.sin(math.pi * s) * mid
            out.append(on(z, a, (e0 - THICK) * (1 - s) + (0.0110 if look.get("ground") else 0.0050) * s))
        return out
    layered(im, [row(i / (rows - 1), 0.0) for i in range(rows)], [row(i / (rows - 1), -THICK) for i in range(rows)],
            m["weave"], m["lining"], closed=False)
    made = [im.add(throat(i / 9)) for i in range(10)]
    for a, b in zip(made, made[1:]):
        im.bridge(a, b, m["lining"], closed=False)
    edge = row(0.004, 0.0)
    normals = [(b - a).normalized() for a, b in zip(edge, row(0.004, 0.010))]
    band(im, edge, normals, 0.0048, m)
    # the folds' lines: short curves under the rim, one longer to a side
    for t0, u0, u1, sag in ((0.20, -0.62, -0.10, 0.07), (0.17, 0.16, 0.66, 0.06), (0.31, -0.34, 0.40, 0.05)):
        line = []
        for i in range(17):
            f = i / 16
            u = u0 + (u1 - u0) * f
            t = t0 + sag * math.sin(math.pi * f)
            r = row(t, 0.0003)
            x = (u + 1) / 2 * (cols - 1)
            k = min(int(x), cols - 2)
            line.append(r[k].lerp(r[k + 1], x - k))
        K.tube(im, line, [0.00085 * math.sin(math.pi * (i + 0.6) / 17.2) ** 0.7 for i in range(17)], seg=5, mat=m["weave_deep"])
    extra = look.get("hood_extra")
    if extra:
        extra(im, m, "down", row)
    return P(im, "trunk", 40.0)


HOOD_RADII = {}


HOOD_N = 144


def hood_radii(head, z, floor=0.020):
    """The head's (and ears') outline at a built height as radii on HOOD_N rays, made convex: cloth drapes over the ears
    rather than into the notches behind them."""
    n = HOOD_N
    key = (id(head), round(z, 6))
    if key not in HOOD_RADII:
        rad = [max(head.radius(z, 360.0 * k / n), floor) for k in range(n)]
        for _ in range(2):
            new = list(rad)
            for k in range(n):
                for s_ in range(1, 17):
                    r1, r2 = rad[(k - s_) % n], rad[(k + s_) % n]
                    d = math.radians(360.0 * s_ / n)
                    c = r1 * r2 * math.sin(2 * d) / ((r1 + r2) * math.sin(d))
                    if c > new[k]:
                        new[k] = c
            rad = new
        HOOD_RADII[key] = rad
    return HOOD_RADII[key]


def ring_from(radii, cy, z, count, arc):
    """Points at a height from radii on HOOD_N rays (interpolated), over the full turn or an arc."""
    n = HOOD_N
    if arc:
        turn = 75.0
        angles = []
        for k in range(count):
            b = 360.0 * k / (count - 1)
            if b < turn:
                b = arc[0] + (turn - arc[0]) * b / turn
            elif b > 360.0 - turn:
                b = arc[1] - (arc[1] - (360.0 - turn)) * (360.0 - b) / turn
            angles.append(b)
    else:
        angles = [360.0 * k / count for k in range(count)]
    out = []
    for a in angles:
        f = (a % 360.0) / 360.0 * n
        k0 = int(math.floor(f)) % n
        w = f - math.floor(f)
        r = radii[k0] * (1 - w) + radii[(k0 + 1) % n] * w
        t = math.radians(a)
        out.append(Vector((r * math.sin(t), cy - r * math.cos(t), z)))
    return out


def hood_ring(head, z, g, count=64, arc=None):
    """A raised hood's ring at a built height grown by g(degrees) (over the convex outline)."""
    rad = hood_radii(head, z)
    return ring_from([r + g(360.0 * k / HOOD_N) for k, r in enumerate(rad)], head.cy, z, count, arc)


def hood_up_parts(ctx, m, look):
    """The hood worn up: loose over the head (room for the hair), its crown domed with a soft point behind, open round
    the face in an oval (its lining and its trimmed edge showing there), closing under the chin and falling to a short
    cowl over the shoulders."""
    head = Head(ctx)
    box = head.box
    h = box["z1"] - box["z0"]
    top = box["z1"]
    chin = box["z0"] - 0.012
    brow = box["z0"] + h * 0.80              # the opening's top
    z_c = (brow + chin) / 2                  # the opening's middle
    half_h = (brow - chin) / 2
    count = 64
    im = IM("cl.hood-up")

    CLOSE = 7.0

    def opening(z):
        """The opening's half-angle round from the front at a height (none above the brow or below the chin)."""
        u = (z - z_c) / half_h
        return 0.0 if abs(u) >= 1.0 else 60.0 * (1 - u * u) ** 0.5 * (1.0 - 0.18 * max(u, 0.0))

    def g_of(a, z):
        back = 0.5 + 0.5 * math.cos(math.radians(a - 180.0))
        up = smoothstep(z_c, top, z)
        return 0.021 + 0.012 * back * up + 0.006 * smoothstep(z_c, chin, z)

    z_eq = box["z0"] + h * 0.60             # the head's widest
    crown = top + 0.020                      # the hood's top over the head
    centre = Vector((0.0, head.cy + 0.004, 0.0))
    rows_z = []
    dome = 9
    for i in range(dome):                    # the crown: an ellipsoid over the head's widest ring
        rows_z.append(("dome", math.sin(math.pi / 2 * (0.97 - 0.97 * i / dome))))
    # (rows where the opening is still narrow, so that it closes in a smooth arch over the brow and under the chin)
    def narrow(half, lo, hi):
        for _ in range(50):
            mid = (lo + hi) / 2
            if opening(mid) > half:
                lo = mid
            else:
                hi = mid
        return (lo + hi) / 2
    # (none narrower than CLOSE: rows a hair apart whose points slide along the ring draw a false crease)
    halves = (CLOSE, 11.0, 16.0, 22.0)
    for a in halves:
        rows_z.append(("dome", (narrow(a, z_c, brow) - z_eq) / (crown - z_eq)))
    rows_z.sort(key=lambda r: -r[1])
    n_side = 20
    side_zs = [z_eq - (z_eq - chin) * i / n_side for i in range(n_side + 1)]
    side_zs = sorted(side_zs + [narrow(a, z_c, chin) for a in halves[1:]], reverse=True)
    for z in side_zs:
        rows_z.append(("side", z))
    # below the occiput the hood falls straight behind: each ray's radius held at its row above (fading out round
    # the sides), not following the head in toward the neck
    side_radii = {}
    prev, above = None, z_eq
    for z in side_zs:
        cur = [r + g_of(360.0 * k / HOOD_N, z) for k, r in enumerate(hood_radii(head, z))]
        if prev:
            for k in range(HOOD_N):
                b = -math.cos(math.radians(360.0 * k / HOOD_N))
                # (the sides hang too, drawn in a little toward the chin, not pinched in under the jaw)
                keep = prev[k] * (0.962 + 0.024 * smoothstep(-0.9, 0.0, b) + 0.008 * smoothstep(0.0, 0.6, b)) ** ((above - z) / ((z_eq - chin) / n_side))
                cur[k] = max(cur[k], keep)
        side_radii[round(z, 7)] = cur
        prev, above = cur, z

    def ring_at(z, e):
        half = opening(z)
        arc = (0.0, 360.0) if half <= 0.5 else (half, 360.0 - half)    # a whole row's ends meet at the front
        held = side_radii.get(round(z, 7))
        if held:
            return ring_from([r + e for r in held], head.cy, z, count, arc)
        return hood_ring(head, z, lambda a: g_of(a, z) + e, count=count, arc=arc)

    def lip(ring, half, z):
        """The opening's edge standing a little out from the face."""
        if half <= 0.5:
            return ring
        out = list(ring)
        for k in range(7):
            w = 0.0065 * smoothstep(0.0, 30.0, half) * smoothstep(chin + 0.004, chin + 0.050, z) * (1 - k / 7.0) ** 2
            for j in (k, len(ring) - 1 - k):
                q = ring[j]
                out[j] = q + (Vector((q.x, q.y - head.cy, 0.0)).normalized() * 0.5 + Vector((0.0, -0.8, 0.0))) * w
        return out

    def row(kind, v, e):
        if kind == "dome":
            z = z_eq + (crown + e - z_eq) * v
            half = opening(z)
            base = hood_ring(head, z_eq, lambda a: g_of(a, z_eq) + e, count=count, arc=(0.0, 360.0) if half <= 0.5 else (half, 360.0 - half))
            f = max(0.0, 1.0 - v * v) ** 0.5
            out = []
            for q in base:
                d = Vector((q.x - centre.x, q.y - centre.y, 0.0))
                back = max(0.0, d.normalized().y) if d.length > 1e-6 else 0.0
                out.append(Vector((centre.x + d.x * f, centre.y + d.y * f + 0.024 * back * v * f, z + 0.009 * back * v * f)))
            return lip(out, half, z)
        return lip(ring_at(v, e), opening(v), v)

    outer = [row(k, v, 0.0) for k, v in rows_z]
    inner = [row(k, v, -0.0034) for k, v in rows_z]
    # the face's edge: the rows' ends where they open, banded
    left, right = [], []
    for (k, v), r in zip(rows_z, outer):
        if opening(v if k == "side" else z_eq + (crown - z_eq) * v) > 0.5:
            left.append(r[0])
            right.append(r[-1])
    # (closed in a ring: over the brow's middle and under the chin's)
    r = sum((p - Vector((0.0, head.cy, p.z))).length for p in (left[0], right[0])) / 2
    middle = Vector((0.0, head.cy - r, left[0].z + 0.0008))
    edge = [outer[-1][0]] + list(reversed(left)) + [middle] + right + [outer[-1][-1]]
    normals = [Vector((p.x, p.y - head.cy, 0.0)).normalized() for p in edge]
    band(im, edge, normals, 0.0058, m, lift=0.0008)
    look["face_edge"] = edge, normals           # (for what a maker lays round the face: Boreal Bolt's fur)
    # the cowl: from the chin's ring round the neck, falling over the shoulders to a soft edge
    chin_ring = outer[-1]

    z_up = min(side_radii, key=lambda z: abs(z - (chin + 0.008)))
    ring_up = ring_from(side_radii[z_up], head.cy, z_up, count, (0.0, 360.0))

    def low(t, e):
        out = []
        for k in range(count):
            a = 360.0 * k / (count - 1)
            km = int(round(a / 360 * G.COUNT)) % G.COUNT
            side = abs(math.sin(math.radians(a)))
            zm = 1.268 + 0.040 * side ** 1.3
            gm = 0.011 + 0.016 * side ** 1.4 + 0.006 * front(a, 2)
            mantle = L(G.trunk_point(zm, km, body_g(a, zm) + gm - CL_G + e, hull=True))
            add = clear_ground(look, mantle, a, zm, 0.0075)
            if add:
                mantle = mantle + Vector((math.sin(math.radians(a)), -math.cos(math.radians(a)), 0.0)) * (add + e)
            away = (chin_ring[k] - Vector((0, head.cy, chin_ring[k].z))).normalized()
            q = chin_ring[k] + away * e
            # falling on from the hood's sides and turning out over the shoulders in one line (no crease at the neck)
            t0 = (chin_ring[k] - ring_up[k]).normalized() * 0.075
            t1 = away * 0.034 + Vector((0, 0, -0.046))
            h00, h10 = 2 * t ** 3 - 3 * t * t + 1, t ** 3 - 2 * t * t + t
            h01, h11 = -2 * t ** 3 + 3 * t * t, t ** 3 - t * t
            q = q * h00 + t0 * h10 + mantle * h01 + t1 * h11
            out.append(look["push"](q, 0.0058 + e) if look.get("push") else q)
        return out
    # the hood and its cowl in one cloth, open across the face
    layered(im, outer + [low(i / 12, 0.0) for i in range(1, 13)], inner + [low(i / 12, -0.0030) for i in range(1, 13)],
            m["weave"], m["lining"], closed=False)
    rim = low(1.0, 0.0010)
    normals = [Vector((p.x, p.y - head.cy, 0.0)).normalized() for p in rim]
    band(im, rim, normals, 0.0050, m)
    extra = look.get("hood_extra")
    if extra:
        extra(im, m, "up", (lambda t, e: ring_at(top - (top - chin) * t, e), None, low, head, outer))
    return [P(im, "cowl" if look.get("push") else "neck", 40.0)]


# ------------------------------------------------------------------------------------------------ legwear

def is_woman(ctx):
    return "female" in ctx.get("name", "")


# the arm's cover behind the armpit: the angle round the arm, from and to how near it, down to which share, how much thicker
# (a sliver of skin showed there from behind when the arm reached across)
FOLD = (110.0, -0.10, 0.40, 0.26, 0.0072)
BACK_OFF = 0.004        # the coat's back panel further off its halves (the trousers cut a speck through it in a hit)


def raise_hem(obj, hem, over=0.030, out=0.0010):
    """The shorts' legs drawn up to `hem` (modelled), their lowest `over` pressed together: under a skirt shorter than the
    body's own shorts."""
    place = obj.matrix_world
    back = place.inverted()
    at = [(v, place @ v.co) for v in obj.data.vertices]
    low = min(G.modelled(p).z for _, p in at)
    top = hem + over
    for v, p in at:
        z = G.modelled(p).z
        if low < hem and z < top:
            rise = hem + (z - low) * over / (top - low) - z
            scale = (G.modelled(p + Vector((0, 0, 0.01))).z - z) / 0.01
            v.co = back @ (p + Vector((0, 0, rise / scale))) + v.normal * out * (top - z) / (top - low)
    obj.data.update()


def legwear(ctx, m, kind, look):
    """Under the robe soft shoes (Q205); under the coat and the garb, men trousers and the light armour's boots, women a
    short pleated skirt and boots up to the knees (Q202, Q204). The body's own top and shorts are re-clothed in the
    lining (they keep the body's weights) so nothing of the bare figure shows in a gap."""
    out = []
    shorts_hem = look.get("shorts_hem") if kind != "robe" and is_woman(ctx) else None
    def shorts(p):
        # over the hips the garment's own cloth (a hip pressing into its fold in a stride reads as the cloth), below it
        # the legwear's; the coat is open before it
        q = G.modelled(p)
        if kind == "robe":
            return m["weave"]
        return m["weave"] if q.z > HEMS["garb"] + 0.020 and (kind == "garb" or q.y > -0.030 or abs(q.x) > 0.070) else m["lining_deep"]
    for name, mat in (("top", m["weave"]), ("shorts", shorts)):
        source = ctx["pieces"].get(name)
        if source:
            out.append({"obj": ctx["copy_of"](source, lambda i, p: True, 0.0014, mat, f"lining-{name}", ctx["rig"])})
    # the trunk's skin by the armholes
    def trunk_under(p):
        q = G.modelled(p)
        return q.z <= 1.300 or (abs(q.x) > 0.105 and q.z <= 1.345)
    source = ctx["pieces"].get("torso")
    if source:
        out.append({"obj": ctx["copy_of"](source, lambda i, p: trunk_under(p), 0.0022, m["weave"], "lining-trunk", ctx["rig"])})
    # the body pieces' end faces (the thighs' at the groin, the arms' and the trunk's at the armholes), which a stride or
    # a raised arm turns outward: laid over from their other side, the rest of these copies inside the body
    for name, low, mat in (("leg", 0.600, None), ("leg-right", 0.600, None), ("shorts", 0.0, None), ("torso", 0.0, m["weave"]), ("arm", 0.0, m["weave"]),
                           ("arm-right", 0.0, m["weave"])):
        source = ctx["pieces"].get(name)
        if source:
            def keep(i, p, name=name, low=low):
                q = G.modelled(p)
                if name.startswith("arm"):
                    return G.arm_share(Vector((abs(q.x), q.y, q.z))) <= 0.25
                return trunk_under(p) if name == "torso" else q.z >= low
            out.append({"obj": ctx["copy_of"](source, keep, -0.0060 if name.startswith("arm") else -0.0022, mat or (m["weave"] if kind == "robe" else m["lining_deep"]),
                                              f"lining-end-{name}", ctx["rig"])})
    if shorts_hem:
        ctx.setdefault("hidden", set()).add("shorts")
        for part in out:
            if part["obj"].name in ("lining-shorts", "lining-end-shorts"):
                raise_hem(part["obj"], shorts_hem)
    if kind == "robe":
        # the thighs in the robe's own cloth: a knee pressing into the skirt in a stride reads as the skirt
        for name in ("leg", "leg-right"):
            out.append({"obj": ctx["copy_of"](ctx["pieces"][name], lambda i, p: G.modelled(p).z >= 0.450, 0.0016, m["weave"],
                                              f"lining-{name}", ctx["rig"])})
    if kind != "robe" and not is_woman(ctx):
        # the thighs' tops between the trousers' legs
        for name in ("leg", "leg-right"):
            out.append({"obj": ctx["copy_of"](ctx["pieces"][name], lambda i, p: G.modelled(p).z >= 0.640, 0.0016, m["lining_deep"],
                                              f"lining-{name}", ctx["rig"])})
    def arm_grow(p):
        # thicker at the shoulder's end, and behind the armpit (FOLD: a quarter down the arm), where a raised arm or one
        # reaching across folds the arm piece inside out and its inner side would face outward: the cover has to lie over
        # the fold (in the garment's own weave, so where it stands level with the sleeve it reads as the sleeve)
        q = G.modelled(p)
        q = Vector((abs(q.x), q.y, q.z))
        share = G.arm_share(q)
        middle, _, outward, back = G.arm_at(share)
        fold = outward * math.cos(math.radians(FOLD[0])) + back * math.sin(math.radians(FOLD[0]))
        there = smoothstep(FOLD[1], FOLD[2], (q - middle).normalized().dot(fold)) * (1 - smoothstep(FOLD[3], FOLD[3] + 0.10, share))
        return max(0.0016 + 0.0030 * (1 - smoothstep(0.04, 0.14, share)), 0.0016 + FOLD[4] * there)
    out += arm_lining(ctx, m["weave"], upto=0.40, grow=arm_grow)
    if kind == "robe":
        for name in ("shoe", "shoe-right"):
            source = ctx["pieces"][name]
            out.append({"obj": ctx["copy_of"](source, lambda i, p: G.modelled(p).z <= 0.108, 0.0024, "cl.shoe", f"soft-{name}", ctx["rig"])})
        return out
    skirted = is_woman(ctx) and look.get("skirt", True)       # (a maker may dress the women in trousers too)
    if skirted:
        out += skirt(m, kind, look.get("skirt_hem", SKIRT_HEM))
        if look.get("hose"):                                   # (the maker's own stockings and shoes under it)
            return out + look["hose"](ctx, m, kind)
    else:
        out.append(LT.trousers(m))
    saved = LT.BOOT_TOP, LT.BOOT_LOW
    LT.BOOT_LOW = 0.106                  # down into the shoe (the light armour's end a little above it: a pale line showed)
    if skirted or (is_woman(ctx) and look.get("tall_boots")):
        LT.BOOT_TOP = KNEE_BOOT
    try:
        out += LT.boots(ctx, m, look)
    finally:
        LT.BOOT_TOP, LT.BOOT_LOW = saved
    return out


PLEAT = 11.0


def pleat_at(degrees, depth):
    a = abs(((degrees + 180.0) % 360.0) - 180.0)
    f = ((a - 5.5) / PLEAT) % 1.0
    return depth * (f / 0.86 if f < 0.86 else (1 - f) / 0.14)


def pleat_depth(z, top=None, hem=SKIRT_HEM):
    top = HIP if top is None else top
    return 0.0018 + 0.0072 * min(max((top - z) / (top - hem), 0.0), 1.0) ** 0.9


def skirt(m, kind, hem=SKIRT_HEM):
    """The women's skirt: knife-pleated in the lining's cloth from the hips to mid-thigh, inside the garment's skirt (its
    pleats' folds a little inside the garment's lining): the coat's profile under the coat, under the garb flaring on below
    its hem; halves beside the thighs, a panel before and behind."""
    out = []
    top = WAIST[kind]

    def less(z):
        return THICK + 0.0026 + pleat_depth(z, top, hem)
    if kind == "coat":
        at = skirt_surface(top, HEMS["coat"], 0.24, legs=0.014, less=less)
    else:
        at = skirt_surface(top, hem, 0.30, legs=0.014, less=less)
    for name, a0, a1, off, rule in (("side", 6.0, 174.0, 0.0, "robe"), ("front", -28.0, 28.0, 0.0022, "robe"),
                                    ("back", 152.0, 208.0, 0.0022, "robe")):
        im = IM(f"cl.skirt-{name}")
        cols = int(round((a1 - a0) / PLEAT)) * 6 + 1
        angles = [a0 + (a1 - a0) * j / (cols - 1) for j in range(cols)]
        rows = []
        for i in range(24):
            t = i / 23
            z = top + (hem - top) * t
            depth = pleat_depth(z, top, hem)
            rows.append([at(z, d, panel_e(z, off, top) + pleat_at(d, depth))[0] for d in angles])
        made = [im.add(r) for r in rows]
        for a, b in zip(made, made[1:]):
            im.bridge(a, b, m["lining_deep"], closed=False)
        K.tube(im, rows[-1], 0.0020, seg=6, mat=m["lining_edge"], caps=True)
        out.append(P(both(im) if name == "side" else im, rule, 40.0))
    return out


# ------------------------------------------------------------------------------------------------ the build

def build(kind, tier, ctx, maker, look_of):
    """One garment: look_of(kind, m) -> the maker's look: buckle, sleeve_extra(im, m, ring), skirt_extra(...),
    hood_extra(im, m, state, geo) and extras(ctx, m, geo) -> more parts."""
    m = materials(kind, tier, maker)
    LT.CLEAR[0] = LT.Clearance(ctx)
    TORSO_AT[0] = None
    look = look_of(kind, m)
    out = legwear(ctx, m, kind, look)
    made, geo = {"robe": robe, "coat": coat, "garb": garb}[kind](m, look)
    out += made
    if look.get("over"):              # what the maker lays over the shoulders, under the hood (it sets look["ground"])
        out += look["over"](ctx, m, made)
    if hood_up():
        out += hood_up_parts(ctx, m, look)
    else:
        out.append(hood_down(m, look))
    geo["torso"] = torso_at
    extras = look.get("extras")
    if extras:
        out += extras(ctx, m, geo)
    return out
