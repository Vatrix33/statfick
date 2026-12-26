# vlt13.py: Vampiric's light armour (GM3 step 13, the manager's scratch) on light13's frame (Q162-Q168). The user's
# answers (2026-12-14): Q183 thorns and roses, with a cape: black-iron scales, a high stiff collar, black-iron thorn vines
# across the breast and shoulders, roses in red glass; the leather and the brigandine's cover a deep crimson-black; a
# black cape with a crimson lining and a standing collar, shoulders to calves, as Hellmade's light has. Q184 the ladder as
# its casters': common the black-iron vest and the high collar; uncommon the thorn vines; rare the roses bloom in red
# glass; epic gold edges the thorns and the collar; legendary a great rose at the breast that glows. Q186 the scales and
# bracers black iron at common and uncommon (in place of the pale iron and damascus), the ladder's metal from rare
# (blacksteel, vulcan alloy, star-metal). Q187 the leather crimson-black in place of boiled leather, wolfhide and wyvern
# hide (common to rare), drakehide at epic and dragonhide at legendary. Q188 the cape the same at every rarity, a gold
# border on its collar and front edges from epic.
import math

from mathutils import Matrix, Vector

import body
import cs
import ct13
import elt13
import fitkit as G
import forge as F
import hm13
import hmlt13
import itemkit as K
import light13
from arm13 import P
from elt13 import ON
from fitkit import L, both
from itemkit import IM, ROT, smoothstep
from oult13 import lay_frame

MAKER = "vampiric"
K.material("vp.iron", "#4b454d", "#221e24", band=0.30, shine=("#88828e", 0.30, 0.9))
K.material("vp.vine", "#625b66", "#2b262e", band=0.30, shine=("#bdb6c2", 0.30, 0.9))
K.material("vp.rose-glass", "#e3303f", "#8e1424", band=0.30, shine=("#ffd6dc", 0.30, 0.9))
K.material("vp.iron-edge", "#6b646d", "#39343b", band=0.30, shine=("#c2bcc6", 0.30, 0.9))
K.material("vp.iron-deep", "#2f2b31", "#151216", band=0.30)
K.material("vp.leather", "#4f1f2a", "#260b12", band=0.30)
K.material("vp.leather-edge", "#6a2a38", "#36121b", band=0.30)
K.material("vp.leather-deep", "#36141c", "#1a070c", band=0.30)
K.material("vp.cover", "#4a1b27", "#230911", band=0.30)
K.material("vp.cape", "#2b2329", "#120c10", band=0.30)
K.material("vp.cape-lining", "#8e1d33", "#4a0a19", band=0.30)
UP = Vector((0.0, 0.0, 1.0))


def materials_vp(kind, m):
    tier = m["tier"]
    part = m["shell_part"]
    m["iron"] = "vp.iron"
    m["gold"] = part.m("trim")
    m["glass"] = part.m("gem")
    m["petal"] = part.m("accent")
    m["glow"] = part.m("rune")
    # Q186: the scales and bracers black iron at common and uncommon; Q187: the leather crimson-black to rare
    if kind == "leather-armor":
        if tier <= 2:
            m["shell"], m["edge"], m["deep"] = "vp.leather", "vp.leather-edge", "vp.leather-deep"
    elif tier <= 1:
        m["shell"], m["edge"], m["deep"] = "vp.iron", "vp.iron-edge", "vp.iron-deep"
        m["shell_metal"] = "vp.iron"
    return m


# ------------------------------------------------------------------------------------------------ the high collar

COLLAR_ENDS = 42.0          # the collar's front edges (degrees either side of the front): open at the throat


def collar_height(a):
    return 0.024 + 0.036 * (1 - light13.front(a, 1.6))


def high_collar(m, geo, kind, tier):
    """The vest's high stiff collar in black iron, standing round the neck from the neckline, open at the throat and
    flaring a little outward at its top; from epic its top and front edges in gold."""
    at = geo["trunk"]
    e0 = ON[kind] + 0.0006
    im = IM("vp.lt-collar")
    n = 40

    def angles():
        return [COLLAR_ENDS + (360.0 - 2 * COLLAR_ENDS) * j / (n - 1) for j in range(n)]

    def point(a, t, e):
        p, c = at(light13.neckline(a) + 0.0015, a, e0 + e)
        d = Vector((p.x - c.x, p.y - c.y, 0.0)).normalized()
        return p + UP * (collar_height(a) * t) + d * (0.010 * t ** 1.5 + e), c

    def ring(t, e):
        pts = [point(a, t, e)[0] for a in angles()]
        c = at(1.30, 180.0, 0.0)[1]
        return pts, Vector((c.x, c.y, sum(p.z for p in pts) / len(pts)))
    G.plate(im, ring, 8, m["iron"], None, (), thick=0.0026, closed=False)
    out = [P(im, "trunk", 30.0)]
    if tier >= 3:
        rim = IM("vp.lt-collar-gold")
        a0, a1 = angles()[0], angles()[-1]
        path = [point(a0, i / 8, 0.0008)[0] for i in range(9)]
        path += [point(a, 1.0, 0.0008)[0] for a in angles()[1:-1]]
        path += [point(a1, 1.0 - i / 8, 0.0008)[0] for i in range(9)]
        K.tube(rim, path, 0.0019, seg=8, mat=m["gold"])
        out.append(P(rim, "trunk", 30.0))
    return out


# ------------------------------------------------------------------------------------------------ thorn vines, roses

VINES = (
    # over the shoulder, across the upper breast to the breastbone
    [(86.0, 1.326), (72.0, 1.314), (58.0, 1.292), (44.0, 1.262), (30.0, 1.232), (16.0, 1.208), (5.0, 1.194)],
    # a branch curling down over the breast
    [(58.0, 1.292), (52.0, 1.250), (54.0, 1.205), (48.0, 1.168), (38.0, 1.150)],
)
ROSES = ((70.0, 1.312, 0.0240), (30.0, 1.232, 0.0210), (40.0, 1.152, 0.0185))
GREAT_ROSE = (0.0, 1.186, 0.0340)


def surface(at, e):
    def on(a, z, lift=0.0):
        p = at(z, a, e + lift)[0]
        q = at(z, a, e + lift + 0.010)[0]
        return p, (q - p).normalized()
    return on


def thorn_vines(m, geo, kind, tier):
    """Uncommon up: black-iron thorn vines over each shoulder and across the breast, thorned; epic the thorns tipped in
    gold."""
    r = 0.0034
    on = surface(geo["trunk"], ON[kind] + r + 0.0004)
    im = IM("vp.lt-vines")
    for keys in VINES:
        dense = elt13.spline(keys, 70)
        pts = [on(a, z)[0] for a, z in dense]
        K.tube(im, pts, [r * (1 - 0.40 * (i / (len(pts) - 1)) ** 2) for i in range(len(pts))], seg=8, mat="vp.vine")
        for k, i in enumerate(range(5, len(pts) - 3, 7)):
            p, n = on(*dense[i])
            t = (pts[i + 1] - pts[i - 1]).normalized()
            side = n.cross(t).normalized() * (1 if k % 2 else -1)
            d = (side + t * 0.55 + n * 0.45).normalized()
            size = 0.0095 if k % 3 else 0.0074
            base = p + side * (r * 0.5)
            F.spike(im, base, d, r * 0.85, size, "vp.vine", seg=6)
            if tier >= 3:
                F.spike(im, base + d * size * 0.62, d, r * 0.38, size * 0.55, m["gold"], seg=6)
    return P(both(im), "trunk", 30.0)


def rose_at(im, p, n, radius, petals, heart):
    """A rose (the casters' rose, facing -Y) laid on the body at p, facing out along n, its cup's back sunk in."""
    tmp = IM("tmp-rose")
    cs.rose(None, tmp, (0.0, 0.0, 0.0), radius, petals, heart_mat=heart)
    im.merge(tmp, lay_frame(p + n * (radius * 0.40), n))


def roses(m, geo, kind):
    """Rare up: roses in red glass bloom on the vines."""
    on = surface(geo["trunk"], ON[kind] + 0.0010)
    im = IM("vp.lt-roses")
    for a, z, radius in ROSES:
        p, n = on(a, z)
        rose_at(im, p, n, radius, "vp.rose-glass", m["petal"])
    return P(both(im), "trunk", 30.0)


def great_rose(m, geo, kind):
    """Legendary: a great rose at the breast where the vines meet, alight."""
    on = surface(geo["trunk"], ON[kind] + 0.0010)
    im = IM("vp.lt-great-rose")
    a, z, radius = GREAT_ROSE
    p, n = on(a, z)
    rose_at(im, p, n, radius, m["glow"], "vp.rose-glass")
    return P(im, "trunk", 30.0)


# ------------------------------------------------------------------------------------------------ the cape

def cape(m, tier, kind):
    saved = ct13.cape_at
    ct13.cape_at = hmlt13.light_cape_at(kind)
    try:
        return _cape(m, tier, kind)
    finally:
        ct13.cape_at = saved


def _cape(m, tier, kind, hem=0.360, rows=54, cols=81):
    """The cape from the shoulders to the calves (Hellmade's light cape's hang), black outside and lined in crimson (a
    second layer inside, closed at its rims), with a standing collar rising behind the neck and flaring out (crimson
    inside); from epic a gold border down its front edges and round the collar (Q188)."""
    over = hm13.cape_over_low
    top_z = ct13.CAPE_TOP
    gold = m["gold"]
    edge_mat = gold if tier >= 3 else "vp.cape"
    side_band = 0.050
    woman = body.BUST[5] > 0.0

    def apart(z):
        """How far the outside lies over the lining: 1.6 mm, round a woman's hips, where the cloth bends, up to 3.8 mm
        (Q383: the red lining showed through there)."""
        return 0.0016 + (0.0022 * smoothstep(1.00, 0.95, z) * smoothstep(0.76, 0.83, z) if woman else 0.0)

    def half(z):
        return 58.0 + 10.0 * smoothstep(top_z, 1.10, z) + 8.0 * smoothstep(1.10, hem, z)

    def fold(u, z):
        below = smoothstep(top_z, hem, z)
        w = 0.5 + 0.5 * math.cos(2 * math.pi * 4.0 * (u - 0.5))
        w2 = 0.5 + 0.5 * math.cos(2 * math.pi * 7.0 * (u - 0.5) + 0.9)
        return (0.006 + 0.040 * below ** 0.9) * (0.75 * w + 0.25 * w2)

    step = 360.0 / G.COUNT
    cache = {}

    def at_k(k, z, extra):
        key = (k, round(z, 5), round(extra, 5))
        got = cache.get(key)
        if got is None:
            q = ct13.cape_at(k * step, z, hem, extra)
            c = body.TORSO(min(max(max(z, 0.905), 0.78), 1.36))[3]
            d = Vector((q.x, q.y - c, 0.0))
            r = d.length
            needs = [over(k * step, z)]
            for i in range(1, 13):
                dz = 0.02 * i
                below, above = over(k * step, z - dz), over(k * step, z + dz)
                needs += [None if below is None else below - 0.55 * dz, None if above is None else above - 0.30 * dz]
            needs = [n for n in needs if n is not None]
            if needs and max(needs) + extra > r:
                r = max(needs) + extra
            got = cache[key] = (d.normalized(), r)
        return got

    def surf(u, z, extra=0.0):
        theta = 180.0 + (u - 0.5) * 2 * half(z)
        k0 = math.floor(theta / step)
        f = theta / step - k0
        d0, r0 = at_k(k0, z, extra)
        d1, r1 = at_k(k0 + 1, z, extra)
        d = d0.lerp(d1, f).normalized()
        r = r0 + (r1 - r0) * f + fold(u, z)
        c = body.TORSO(min(max(max(z, 0.905), 0.78), 1.36))[3]
        q = Vector((0.0, c, z)) + d * r
        if z < 0.92:
            q = G.clear_legs(q, 0.044 + (extra if woman else 0.0))   # (Q383: the outside stays over the lining here too)
        return q
    us = [0.0, side_band] + [side_band + (1 - 2 * side_band) * j / (cols - 1) for j in range(1, cols - 1)] + [1 - side_band, 1.0]
    zs = [top_z + (hem - top_z) * i / (rows - 1) for i in range(rows)]
    im = IM("vp.cape")
    outer = [im.add([L(surf(u, z, apart(z))) for u in us]) for z in zs]
    inner = [im.add([L(surf(u, z, 0.0)) for u in us]) for z in zs]
    last = len(us) - 2
    mats = [edge_mat if j in (0, last) else "vp.cape" for j in range(len(us) - 1)]
    for a, b in zip(outer, outer[1:]):
        im.bridge(a, b, "vp.cape", closed=False, mats=mats)
    for a, b in zip(inner, inner[1:]):
        im.bridge(b, a, "vp.cape-lining", closed=False)
    # the rims: its two front edges, the hem and the top
    im.bridge([r[0] for r in inner], [r[0] for r in outer], edge_mat, closed=False)
    im.bridge([r[-1] for r in outer], [r[-1] for r in inner], edge_mat, closed=False)
    im.bridge(outer[-1], inner[-1], "vp.cape", closed=False)
    out = [P(im, "cape", 40.0)]
    # the standing collar: from the cape's top edge, rising behind the neck and flaring out, highest at the middle
    collar = IM("vp.cape-collar")
    base_o = [L(surf(u, top_z, 0.0016)) for u in us]
    base_i = [L(surf(u, top_z, 0.0)) for u in us]
    rows_c = 9
    lay_o, lay_i = [], []
    for v_i in range(rows_c):
        v = v_i / (rows_c - 1)
        ro, ri = [], []
        for u, po, pi in zip(us, base_o, base_i):
            h = 0.050 + 0.070 * (1 - (2 * u - 1) ** 2)
            d = Vector((po.x, po.y - L(Vector((0.0, body.TORSO(1.36)[3], top_z))).y, 0.0)).normalized()
            lift = UP * (h * v) + d * (0.034 * v ** 1.6)
            ro.append(po + lift)
            ri.append(pi + lift)
        lay_o.append(collar.add(ro))
        lay_i.append(collar.add(ri))
    top_mat = gold if tier >= 3 else "vp.cape"
    cmats = [edge_mat if j in (0, last) else "vp.cape" for j in range(len(us) - 1)]
    for v_i, (a, b) in enumerate(zip(lay_o, lay_o[1:])):
        collar.bridge(a, b, "vp.cape", closed=False, mats=[top_mat] * (len(us) - 1) if (tier >= 3 and v_i == rows_c - 2) else cmats)
    for a, b in zip(lay_i, lay_i[1:]):
        collar.bridge(b, a, "vp.cape-lining", closed=False)
    collar.bridge(lay_i[-1], lay_o[-1], top_mat, closed=False)
    collar.bridge([r[0] for r in lay_i], [r[0] for r in lay_o], edge_mat, closed=False)
    collar.bridge([r[-1] for r in lay_o], [r[-1] for r in lay_i], edge_mat, closed=False)
    out.append(P(collar, "trunk", 30.0))
    out += clasps(m, tier, kind)
    return out


def clasps(m, tier, kind, z=1.286, degrees=30.0):
    """The cape's clasps on the chest: black-iron bosses, a red glass stone in each from rare, gold rims from epic."""
    g = 0.0110 + hmlt13.LIFT[kind]
    im = IM("vp.clasp")
    for side in (1, -1):
        lay_m = G.chest(z, g, degrees=side * degrees, out=0.0) @ ROT("X", 90)
        K.lathe(im, [(0.0, 0.0050), (0.0120, 0.0044), (0.0170, 0.0026), (0.0180, 0.0), (0.0, 0.0)], seg=24, mat=m["iron"], axis_matrix=lay_m)
        K.torus(im, 0.0176, 0.0016, m["gold"] if tier >= 3 else "vp.iron-edge", seg=28, around=8, matrix=lay_m)
        if tier >= 2:
            K.gem(im, lay_m @ Vector((0.0, 0.0, 0.0044)), 0.0085, facets=10, mat=m["glass"], back=False, axis_matrix=lay_m)
    return [P(im, "trunk", 30.0)]


# ------------------------------------------------------------------------------------------------ the look

def look_of(kind, m):
    m = materials_vp(kind, m)
    tier = m["tier"]
    look = dict(bind="vp.iron" if kind != "brigandine" else None, cover="vp.cover", cover_edge="vp.iron",
                rivet=m["shell_metal"], bracer_rim="vp.iron-edge" if tier < 3 else m["gold"])

    def extras(ctx, m, geo):
        out = []
        out += high_collar(m, geo, kind, tier)
        if tier >= 1:
            out.append(thorn_vines(m, geo, kind, tier))
        if tier >= 2:
            out.append(roses(m, geo, kind))
        if tier >= 4:
            out.append(great_rose(m, geo, kind))
        out += cape(m, tier, kind)
        return out
    look["extras"] = extras
    return look


TYPES = {k: (lambda ctx, tier, k=k: light13.build(k, tier, ctx, MAKER, look_of)) for k in ("scale-armor", "brigandine", "leather-armor")}


def outfit(kind, tier, ctx):
    out = []
    for one in kind.split("+"):
        out += TYPES[one](ctx, tier)
    return out
