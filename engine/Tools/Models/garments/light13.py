# light13.py: the frame every maker's light armour shares (GM3 step 13, the manager's scratch). The user's answers
# (2026-12-14): Q162 Hearthforge first, setting this frame; Q163 as the old game (FA 669-683, SE 384-423): a fitted vest
# over a quilted tunic with sleeves to the elbow, bracers and boots (Q65); scale armour and brigandine to mid-thigh with
# a short skirt, leather armour shorter with a strap across the chest and a buckle; scale armour covered in overlapping
# scales, brigandine a cloth cover with rows of rivet heads, leather hardened leather with stitched seams; Q164 the head
# bare; Q165 trousers in the lining's material, boots to just below the knee; Q166 the sheets' shells by the armour
# (leathers for leather armour, the heavy ladder's metals for scale and brigandine), linings in cloth; Q167 the
# brigandine's cover in the maker's own cloth, the plates' bands showing under it, the rivet heads in the shell's metal.
# A maker's module gives its look through a `look` dict (see `build`).
import math

from mathutils import Vector

import body
import fitkit as G
import forge as F
import itemkit as K
from arm13 import P, arm_lining, lining_over, mail, part, sabatons
from fitkit import L, arm, both, front, leg, outer_only, plate, skin, trunk
from itemkit import IM, smoothstep

METALS = ["iron", "damascus-steel", "blacksteel", "vulcan-alloy", "star-metal"]
LEATHERS = ["boiled-leather", "wolfhide", "wyvern-hide", "drakehide", "dragonhide"]
LININGS = ["wool", "silk", "velvet", "woven-mana", "woven-starlight"]
FITTINGS = ["boiled-leather", "iron", "blacksteel", "vulcan-alloy", "star-metal"]
K.material("lt.boot", "#6e4a33", "#3b2519", band=0.30)
K.material("lt.stitch", "#eadfc4", "#b4a688", band=0.30)

ELBOW = 0.505            # the tunic's sleeves end at the elbow (arm share)
BRACER = (0.600, 0.878)  # the bracers' reach along the forearm
BOOT_LOW = 0.118         # the boots' shaft's lower end over the shoe (the clothing's reaches further down)
BOOT_TOP = 0.438         # the boots' top at the front, just below the knee (modelled)
FILL = 0.038             # how far the vest stands off under the bust (it falls straight from the bust, as a plate's)
TUNIC_G = 0.0042
VEST_G = 0.0100
BROAD = [1.0]            # the vest's bindings drawn this many times as broad (a maker's look: "broad")


# ------------------------------------------------------------------------------------------------ materials

def materials(kind, tier, maker):
    shell_id = LEATHERS[tier] if kind == "leather-armor" else METALS[tier]
    shell = part("shell", maker, shell_id, tier)
    lin = part("lining", maker, LININGS[tier], tier)
    fit = part("fittings", maker, FITTINGS[tier], tier)
    # (GM3 step 18: the strap, the metal fittings and the shell's metal are slots the game's palette resolves by the item's
    # own materials, as this did by the sheet's: the strap the fittings' leather, over metal fittings plain brown leather)
    return dict(shell=shell.m("body"), edge=shell.m("edge"), deep=shell.m("deep"), trim=shell.m("trim"), gem=shell.m("gem") if "gem" in F.STYLE[maker] else shell.m("trim"),
                lining=lin.m("body"), lining_edge=lin.m("edge"), lining_deep=lin.m("deep"),
                strap=fit.m("strap"), metal=fit.m("metal"),
                shell_metal=shell.m("metal"), boot="lt.boot", shell_part=shell,
                kind=kind, tier=tier)


# ------------------------------------------------------------------------------------------------ surfaces

def neckline(degrees):
    """The vest's top: a scoop at the front, high on the shoulders, a little lower at the back."""
    return 1.352 - 0.058 * front(degrees, 2.4) - 0.010 * front(degrees + 180, 2.0)


class Clearance:
    """How far the body (its torso and top, as built) stands out past the trunk's model, by column and height, and the
    clearance a garment needs to fall from it: cloth hangs from the bust's or the chest's furthest point straight down,
    slanting in a quarter of its drop (`need`, metres beyond the model)."""
    STEP = 0.005

    def __init__(self, ctx, names=("top", "torso")):
        from mathutils.bvhtree import BVHTree
        pts, polys = [], []
        for name in names:
            obj = ctx["pieces"].get(name)
            if not obj:
                continue
            base = len(pts)
            pts += [obj.matrix_world @ v.co for v in obj.data.vertices]
            polys += [tuple(base + i for i in p.vertices) for p in obj.data.polygons]
        self.tree = BVHTree.FromPolygons(pts, polys)
        self.raw, self.cols = {}, {}

    def excess(self, k, zi):
        key = (k, zi)
        if key not in self.raw:
            z = zi * self.STEP
            p0 = L(G.trunk_point(z, k, 0.0, hull=True))
            c = L((0, body.TORSO(min(max(z, 0.78), 1.36))[3], z))
            d = Vector((p0.x - c.x, p0.y - c.y, 0.0))
            r = d.length
            d.normalize()
            hit = self.tree.ray_cast(c + d * 0.6, -d, 0.6)
            self.raw[key] = (0.6 - hit[3]) - r if hit[0] is not None else -1.0
        return self.raw[key]

    def column(self, k):
        if k not in self.cols:
            lo, hi = int(0.86 / self.STEP), int(1.37 / self.STEP)
            near = [max(self.excess((k + dk) % G.COUNT, zi) for dk in (-2, -1, 0, 1, 2)) for zi in range(lo, hi + 1)]
            drape = []
            for i in range(len(near)):
                best = -1.0
                for j in range(i, min(len(near), i + 26)):
                    best = max(best, near[j] - 0.25 * (j - i) * self.STEP)
                drape.append(best)
            self.cols[k] = (lo, drape)
        return self.cols[k]

    def need(self, degrees, z):
        f = (degrees % 360.0) / 360.0 * G.COUNT
        out = -1.0
        for k in (int(math.floor(f)) % G.COUNT, int(math.ceil(f)) % G.COUNT):
            lo, drape = self.column(k)
            i = min(max(int(round(z / self.STEP)) - lo, 0), len(drape) - 1)
            out = max(out, drape[i])
        return out


CLEAR = [None]
FLARE = [0.0, 0.872]     # the leather vest's hem flaring out over the tunic's skirt: (how far, the hem's height)


def vest_g(degrees, z):
    g = VEST_G + FILL * smoothstep(1.170, 1.085, z) * front(degrees, 1.2)
    if FLARE[0]:
        g += FLARE[0] * smoothstep(FLARE[1] + 0.062, FLARE[1], z)
    if CLEAR[0] is not None:
        g = max(g, CLEAR[0].need(degrees, z) + VEST_G - 0.0010)
    return g


def tunic_g(degrees, z):
    g = TUNIC_G + FILL * smoothstep(1.170, 1.085, z) * front(degrees, 1.2)
    if CLEAR[0] is not None:
        g = max(g, CLEAR[0].need(degrees, z) + TUNIC_G - 0.0010)
    return g


def trunk_surface(g):
    """at(z, degrees, extra) -> (built point, built centre): the trunk grown by g(degrees, z), smooth across its columns."""
    def at(z, degrees, e):
        f = (degrees % 360.0) / 360.0 * G.COUNT
        k0 = int(math.floor(f)) % G.COUNT
        w = f - math.floor(f)
        gg = g(degrees, z) + e
        p = G.trunk_point(z, k0, gg, hull=True).lerp(G.trunk_point(z, (k0 + 1) % G.COUNT, gg, hull=True), w)
        return L(p), L((0, body.TORSO(min(max(z, 0.78), 1.36))[3], z))
    return at


def skirt_surface(top, hem, g, flare=0.10, legs=0.020, kx=1.0, ky=0.7):
    """A skirt's surface hanging from the trunk at `top`, flaring to `hem` (kx, ky: the flare's share sideways and
    forward), clear of the legs."""
    cy = body.TORSO(top)[3]

    def at(z, degrees, e):
        f = (degrees % 360.0) / 360.0 * G.COUNT
        k0 = int(math.floor(f)) % G.COUNT
        w = f - math.floor(f)
        gg = (g(degrees, z) if callable(g) else g) + e
        p = G.trunk_point(top, k0, gg, hull=True).lerp(G.trunk_point(top, (k0 + 1) % G.COUNT, gg, hull=True), w)
        fl = flare * smoothstep(top, hem, z)
        p = Vector((p.x * (1 + fl * kx), cy + (p.y - cy) * (1 + fl * ky), z))
        p = G.clear_legs(p, legs + e)
        return L(p), L((0, cy, z))
    return at


def panels(top, hem, g, flare=0.10, legs=0.026):
    """The surfaces of the panels over a split skirt's front and back splits: a little outside the halves, swinging
    between the thighs: (front, back) as at(z, degrees, extra); front from -22 to 22 degrees, back 158 to 202."""
    return (skirt_surface(top, hem, g, flare, legs, kx=0.5, ky=1.0), skirt_surface(top, hem, g, flare, legs, kx=0.5, ky=1.0))


def rows_on(im, at, top, hem, a0, a1, rows, mat, lip, count=15):
    def ring(t, e):
        z = top + (hem - top) * t
        return [at(z, a0 + (a1 - a0) * j / (count - 1), e)[0] for j in range(count)], at(z, (a0 + a1) / 2, 0.0)[1]
    quilt(im, ring, 0.0, 1.0, rows, mat, lip=lip, sub=6, closed=False)
    return ring


def quilt(im, ring, t0, t1, rows, mat, lip=0.0020, sub=5, closed=True):
    """Rows as mail's (each row's lower edge standing out by `lip` and stepping back in, so ink draws every row), but
    each row following the surface through `sub` rings, not a straight run (over a bust a straight run cuts in)."""
    dt = (t1 - t0) / rows
    previous = im.add(ring(t0, 0.0)[0])
    first = previous
    for r in range(rows):
        for i in range(1, sub + 1):
            s = i / sub
            current = im.add(ring(t0 + dt * (r + s), lip * s ** 1.6)[0])
            im.bridge(previous, current, mat, closed=closed)
            previous = current
        back = im.add(ring(t0 + dt * (r + 1), 0.0)[0])
        im.bridge(previous, back, mat, closed=closed)
        previous = back
    return first, previous


def band(at, z_of, a0, a1, e, count=48):
    """Points along the surface from a0 to a1 degrees at heights z_of(degrees)."""
    return [at(z_of(a0 + (a1 - a0) * j / (count - 1)), a0 + (a1 - a0) * j / (count - 1), e)[0] for j in range(count)]


# ------------------------------------------------------------------------------------------------ scales

def scales(im, at, z_top, z_bottom, a0, a1, count, height, mat, lip=0.0032, thick=0.0013, closed=True, top_of=None,
           mats=None, shape="round", tip=None, shade=None):
    """Overlapping scales in rows from z_top down to z_bottom, `count` a row from a0 to a1 degrees, each row half a scale
    along from the last; each scale rounded below (shape "pointed": a point below and a keel down its middle, a
    reptile's), its lower edge standing out by `lip` over the row beneath it. top_of(degrees) a top edge that cuts them
    (a neckline); mats(row, j) a material per scale; tip(row, j, point, outward) adds to a scale's tip; shade a second
    material for a keeled scale's far half (the two faces of its keel, lit and shaded)."""
    width = (a1 - a0) / count
    rows = max(2, int(math.ceil((z_top - z_bottom - height) / (height * 0.56))) + 1)
    pitch = (z_top - z_bottom - height) / (rows - 1)
    U, V = (9 if shape == "pointed" else 7), 5
    for r in range(rows):
        zt = z_top - r * pitch
        shift = 0.5 * width if r % 2 else 0.0
        n = count if closed else count - (r % 2)
        for j in range(n):
            ac = a0 + width * (j + 0.5) + shift
            cols = []
            for i in range(U):
                u = i / (U - 1)
                a = ac + (u - 0.5) * width
                if shape == "pointed":
                    # a reptile's: rounded sides drawing in to a short point at the middle (a leaf), not a V (a V's
                    # straight edges line up row on row into a net)
                    # the round scale's overlap kept (its sides reach under the next row), a point drawn out at its middle
                    round_ = 1 - math.sqrt(max(0.0, 1 - (2 * u - 1) ** 2))
                    zb = zt - height * (1 - 0.40 * round_) - 0.24 * height * max(0.0, 1 - abs(2 * u - 1) / 0.50) ** 1.8
                else:
                    round_ = 1 - math.sqrt(max(0.0, 1 - (2 * u - 1) ** 2))
                    zb = zt - height * (1 - 0.40 * round_)
                za = zt if top_of is None else min(zt, top_of(a) - 0.004)
                if za - zb < 0.006:
                    za = zb + 0.006
                cols.append((a, za, zb, u))
            if top_of is not None and cols[U // 2][1] - cols[U // 2][2] < 0.45 * height:
                continue
            rings = []
            for v_i in range(V):
                v = v_i / (V - 1)
                pts = []
                for a, za, zb, u in cols:
                    crown = 0.0007 * (1 - (2 * u - 1) ** 2) if shape != "pointed" else 0.0022 * (1 - abs(2 * u - 1)) * v ** 0.5
                    pts.append(at(za + (zb - za) * v, a, lip * v ** 1.3 + crown)[0])
                rings.append((pts, at(zt - height * 0.5, ac, 0.0)[1]))
            one = mats(r, j) if mats else mat
            if shade is not None:
                h = U // 2
                G.shell(im, [(pts[:h + 1], c) for pts, c in rings], thick, one, closed=False)
                G.shell(im, [(pts[h:], c) for pts, c in rings], thick, shade, closed=False)
            else:
                G.shell(im, rings, thick, one, closed=False)
            if tip:
                a, za, zb, u = cols[U // 2]
                p = at(zb, a, lip + 0.0016)[0]
                q = at(zb, a, lip + 0.0116)[0]
                tip(r, j, p, (q - p).normalized())


# ------------------------------------------------------------------------------------------------ the tunic, trousers

def tunic(ctx, m, hem=0.600):
    """The quilted tunic under the vest: its body, a split skirt below the vest, sleeves to the elbow with a cuff, and a
    rolled collar; the lining over the body's own top and shorts and the upper arms."""
    lining = m["lining"]
    # the body's top in the tunic's cloth, its shorts in the trousers' (one colour from the waist down)
    out = []
    for name, mat in (("top", lining), ("shorts", m["lining_deep"])):
        source = ctx["pieces"].get(name)
        if source:
            out.append({"obj": ctx["copy_of"](source, lambda i, p: True, 0.0014, mat, f"lining-{name}", ctx["rig"])})
    out += arm_lining(ctx, lining, upto=0.40)
    coat = IM("lt.tunic")

    def torso(t, e):
        z = 1.352 + (0.905 - 1.352) * t
        return trunk(z, lambda degrees: tunic_g(degrees, z) + e, hull=True)
    quilt(coat, torso, 0.0, 1.0, 13, lining, lip=0.0020, sub=3)
    K.tube(coat, torso(0.0, 0.0010)[0] + torso(0.0, 0.0010)[0][:1], 0.0036, seg=8, mat=m["lining_edge"], caps=False)
    out.append(P(coat, "trunk", 40.0))
    skirt = IM("lt.tunic-skirt")
    at = skirt_surface(0.905, hem, 0.0070)

    def half(t, e):
        z = 0.905 + (hem - 0.905) * t
        return [at(z, 5.0 + 170.0 * j / 33, e)[0] for j in range(34)], at(z, 90.0, 0.0)[1]
    quilt(skirt, half, 0.0, 1.0, 5, lining, lip=0.0020, sub=5, closed=False)
    plate(skirt, lambda t, e: half(1.0 - 0.06 * (1 - t), e + 0.0016), 3, m["lining_edge"], None, (), thick=0.0020, closed=False)
    out.append(P(both(skirt), "side-skirt", 40.0))
    fr, bk = panels(0.905, hem, 0.0070 + 0.0040)
    for name, pat, a0, a1 in (("lt.tunic-apron", fr, -22.0, 22.0), ("lt.tunic-tail", bk, 158.0, 202.0)):
        im = IM(name)
        ring = rows_on(im, pat, 0.905, hem, a0, a1, 5, lining, 0.0020)
        plate(im, lambda t, e, ring=ring: ring(1.0 - 0.06 * (1 - t), e + 0.0016), 3, m["lining_edge"], None, (), thick=0.0020,
              closed=False)
        out.append(P(im, "hanging", 40.0))
    sleeves = IM("lt.tunic-sleeve")
    mail(sleeves, lambda t, e: arm(0.055 + (ELBOW - 0.055) * t, 0.0038 + 0.0016 * smoothstep(0.5, 1.0, t) + e, count=40), 0.0, 1.0,
         9, lining, lip=0.0020)
    plate(sleeves, lambda t, e: arm(ELBOW - 0.040 + 0.040 * t, 0.0068 + e, count=40), 3, m["lining_edge"], None, (), thick=0.0024)
    out.append(P(both(sleeves), "arm", 40.0))
    return out


def trousers(m):
    legs = IM("lt.trousers")
    zs = [BOOT_TOP - 0.060 + (0.800 - BOOT_TOP + 0.060) * i / 44 for i in range(45)]
    skin(legs, [leg(z, outer_only(0.0032, 0.0012), count=40) for z in zs], m["lining_deep"])
    return P(both(legs), "leg", 40.0)


# ------------------------------------------------------------------------------------------------ boots, bracers, belt

def boot_lift(degrees):
    """The boot's top: highest at the front, dipping behind the knee (0 outward, 90 behind, 270 the front)."""
    s = math.sin(math.radians(degrees))
    return 0.006 * max(0.0, -s) ** 2 - 0.030 * max(0.0, s) ** 2


def boots(ctx, m, look):
    out = sabatons(ctx, m["boot"], grow=0.0030, top=0.150)
    shaft = IM("lt.boot-shaft")
    lo = BOOT_LOW

    def ring(t, e):
        z = lo + (BOOT_TOP - lo) * t
        g = 0.0050 + 0.0022 * smoothstep(0.15, 0.6, t) + 0.0030 * smoothstep(0.80, 1.0, t)
        return leg(z, g + e, count=40, lift=lambda a, t=t: boot_lift(a) * smoothstep(0.55, 1.0, t))
    plate(shaft, ring, 26, m["boot"], None, (), thick=0.0030)
    # the cuff turned down at the top
    cuff_mat = look.get("boot_cuff", m["boot"])

    def cuff(t, e):
        z = BOOT_TOP - 0.034 + 0.034 * t
        return leg(z, 0.0098 + 0.0012 * t + e, count=40, lift=lambda a: boot_lift(a))
    plate(shaft, cuff, 5, cuff_mat, None, (), thick=0.0026)
    # a strap round the ankle, buckled outside
    strap = look.get("boot_strap", m["strap"])

    def ankle(t, e):
        return leg(0.170 + 0.016 * t, 0.0082 + e, count=40)
    plate(shaft, ankle, 3, strap, None, (), thick=0.0020)
    p, c = ankle(0.5, 0.0026)
    q = p[0]
    K.bead(shaft, q, 0.0042, look.get("buckle", m["metal"]), seg=10)
    out.append(P(both(shaft), "leg", 40.0))
    return out


def bracers(m, look, mat=None, rim=None):
    im = IM("lt.bracer")
    s0, s1 = BRACER
    mat = mat or m["shell"]

    def ring(t, e):
        return arm(s0 + (s1 - s0) * t, 0.0060 + 0.0018 * smoothstep(0.0, 1.0, t) + e, count=40)
    plate(im, ring, 14, mat, rim, ("start", "end") if rim else (), thick=0.0030, wide=0.09)
    for t0 in (0.26, 0.68):
        plate(im, lambda t, e, t0=t0: ring(t0 + 0.07 * t, e + 0.0030), 2, m["strap"], None, (), thick=0.0018)
        p = ring(t0 + 0.035, 0.0055)[0][0]
        K.bead(im, p, 0.0034, look.get("buckle", m["metal"]), seg=8)
    return P(both(im), "bone:forearm.{s}")


def belt(m, look, z0, z1, g):
    im = IM("lt.belt")
    """The belt over the vest at z0..z1, standing g past the vest's own clearance (the vest falls further out over a
    big chest)."""
    plate(im, lambda t, e: trunk(z0 + (z1 - z0) * t, lambda d: vest_g(d, z0 + (z1 - z0) * t) - VEST_G + g + e, hull=True), 4,
          m["strap"], None, (), thick=0.0032)
    zc = (z0 + z1) / 2
    p = L(G.trunk_point(zc, 0, vest_g(0.0, zc) - VEST_G + g + 0.0034, hull=True))
    buckle = look.get("belt_buckle")
    if buckle:
        buckle(im, p, m)
    else:
        w, h = 0.020, (z1 - z0) * 0.80 + 0.006
        for dx0, dx1 in ((-w, -w + 0.004), (w - 0.004, w)):
            pass
        frame = [Vector((p.x - w, p.y - 0.0010, p.z - h / 2)), Vector((p.x + w, p.y - 0.0010, p.z - h / 2)),
                 Vector((p.x + w, p.y - 0.0010, p.z + h / 2)), Vector((p.x - w, p.y - 0.0010, p.z + h / 2))]
        K.tube(im, frame + frame[:1], 0.0026, seg=8, mat=look.get("buckle", m["metal"]), caps=False)
    return P(im, "trunk")


# ------------------------------------------------------------------------------------------------ the vests

def vest_plate(im, m, bottom, mat, bind, thick=0.0030, extra=0.0):
    """The vest's body as a plate from the neckline to `bottom`, bound at its edges."""
    def ring(t, e):
        return trunk(lambda degrees: neckline(degrees) + (bottom - neckline(degrees)) * t,
                     lambda degrees: vest_g(degrees, neckline(degrees) + (bottom - neckline(degrees)) * t) + extra + e)
    plate(im, ring, 44, mat, bind, ("start", "end") if bind else (), thick=thick, wide=0.035 * BROAD[0])
    return ring


def scale_vest(m, look):
    out = []
    base = IM("lt.vest")
    vest_plate(base, m, 0.900, m["deep"], look["bind"], thick=0.0026)
    out.append(P(base, "trunk"))
    body_scales = IM("lt.scales")
    at = trunk_surface(lambda d, z: vest_g(d, z) + 0.0004)
    shape, tip = look.get("scale_shape", "round"), look.get("scale_tip")
    count, size, shade = look.get("scale_count", 36), look.get("scale_height", 0.030), look.get("scale_shade")
    scales(body_scales, at, 1.352, 0.890, 0.0, 360.0, count, size, m["shell"], top_of=neckline, mats=look.get("scale_mats"), shape=shape, shade=shade,
           tip=tip and (lambda r, j, p, n: tip(body_scales, "body", r, j, p, n)))
    out.append(P(body_scales, "trunk", 30.0))
    # the skirt: halves beside the thighs
    top, hem = 0.915, 0.672
    skirt = IM("lt.scale-skirt")
    sat = skirt_surface(top, hem, VEST_G + 0.0040, legs=0.030)
    scales(skirt, sat, top, hem, 6.0, 174.0, max(5, round(15 * count / 36)), size, m["shell"], closed=False, mats=look.get("skirt_mats"),
           shape=shape, shade=shade,
           tip=tip and (lambda r, j, p, n: tip(skirt, "skirt", r, j, p, n)))
    under = skirt_surface(top, hem, VEST_G + 0.0030, legs=0.029)
    skin(skirt, [([under(top + (hem + 0.012 - top) * i / 10, 6.0 + 168.0 * j / 33, 0.0)[0] for j in range(34)], None)
                 for i in range(11)], m["deep"], closed=False)
    out.append(P(both(skirt), "side-skirt", 30.0))
    fr, bk = panels(top, hem, VEST_G + 0.0100, legs=0.036)
    for name, pat, a0, a1 in (("lt.scale-apron", fr, -24.0, 24.0), ("lt.scale-tail", bk, 156.0, 204.0)):
        im = IM(name)
        scales(im, pat, top, hem, a0, a1, 5 if count >= 32 else 4, size, m["shell"], closed=False, mats=look.get("skirt_mats"), shape=shape, shade=shade,
               tip=tip and (lambda r, j, p, n, im=im: tip(im, "panel", r, j, p, n)))
        under = skirt_surface(top, hem, VEST_G + 0.0090, kx=0.5, ky=1.0, legs=0.035)
        skin(im, [([under(top + (hem + 0.012 - top) * i / 10, a0 + (a1 - a0) * j / 15, 0.0)[0] for j in range(16)], None)
                  for i in range(11)], m["deep"], closed=False)
        out.append(P(im, "hanging", 30.0))
    return out, sat


def leather_vest(m, look):
    out = []
    vest = IM("lt.cuirass")
    bottom = 0.872
    ring = vest_plate(vest, m, bottom, m["shell"], look["bind"], thick=0.0036)
    at = trunk_surface(lambda d, z: vest_g(d, z))
    # stitched seams down the front, either side
    for side in (1, -1):
        for d0 in (26.0, 154.0):
            a = side * d0
            top = neckline(a) - 0.012
            n = int((top - bottom - 0.016) / 0.011)
            for i in range(n):
                z = top - 0.006 - i * 0.011
                K.tube(vest, [at(z, a, 0.0006)[0], at(z - 0.0065, a, 0.0006)[0]], 0.0011, seg=6, mat="lt.stitch", caps=True)
    out.append(P(vest, "trunk"))
    # shoulder caps: a small curved flap over each shoulder
    caps = IM("lt.shoulder-cap")

    def cap(t, e):
        share = 0.020 + 0.120 * t
        return arm(share, 0.0110 + 0.0040 * (1 - t) + e, arc=(-95.0, 95.0), count=26)
    plate(caps, cap, 10, look.get("cap", m["deep"]), look["bind"], ("end",) if look["bind"] else (), thick=0.0032, closed=False,
          wide=0.12)
    out.append(P(both(caps), "arm"))
    # the strap across the chest from the left shoulder to the right hip, front and back, buckled on the front (a
    # maker's look "baldric": False leaves it off where its own band crosses the chest instead, Elven's sash)
    if not look.get("baldric", True):
        return out, at
    strap = IM("lt.baldric")
    for a0, z0, a1, z1 in ((58.0, 1.338, -46.0, 0.930), (122.0, 1.338, 226.0, 0.930)):
        pts = []
        for i in range(40):
            s = i / 39
            a = a0 + (a1 - a0) * s
            z = z0 + (z1 - z0) * s
            pts.append(at(z, a, 0.0058)[0])
        K.tube(strap, pts, 0.0118, seg=10, mat=m["strap"], flat=0.24, caps=True, reference=(0, 0, 1))
    pb = at(1.135, 6.0, 0.0090)[0]
    w, h = 0.015, 0.018
    frame = [Vector((pb.x - w, pb.y - 0.001, pb.z - h)), Vector((pb.x + w, pb.y - 0.001, pb.z - h)),
             Vector((pb.x + w, pb.y - 0.001, pb.z + h)), Vector((pb.x - w, pb.y - 0.001, pb.z + h))]
    K.tube(strap, frame + frame[:1], 0.0024, seg=8, mat=look.get("buckle", m["metal"]), caps=False)
    out.append(P(strap, "trunk"))
    return out, at


def brigandine_vest(m, look):
    out = []
    cover = look["cover"]
    vest = IM("lt.brigandine")
    bottom = 0.900
    rows = 6

    def ring(t, e):
        return trunk(lambda degrees: neckline(degrees) + (bottom - neckline(degrees)) * t,
                     lambda degrees: vest_g(degrees, neckline(degrees) + (bottom - neckline(degrees)) * t) + e)
    quilt(vest, ring, 0.0, 1.0, rows, cover, lip=0.0034, sub=8)
    # a backing in the cover's cloth under the rows (where they step in under the bust the tunic showed through)
    backing = IM("lt.brigandine-back")
    vest_plate(backing, m, bottom, cover, None, thick=0.0018, extra=-0.0012)
    out.append(P(backing, "trunk"))
    plate(vest, lambda t, e: ring(0.035 * BROAD[0] * t, e + 0.0010), 3, look["bind"] or look.get("cover_edge", cover), None, (), thick=0.0024)
    at = trunk_surface(lambda d, z: vest_g(d, z))
    rivets = IM("lt.rivets")
    rivet = look.get("rivet", m["shell_metal"])
    for r in range(rows):
        t = (r + 0.30) / rows
        for j in range(34):
            a = 360.0 * (j + 0.5 * (r % 2)) / 34
            z = neckline(a) + (bottom - neckline(a)) * t
            if z > neckline(a) - 0.020:
                continue
            p, c = at(z, a, 0.0034 * ((r + 0.30) % 1.0) + 0.0012)
            if look.get("rivet_fn"):
                q = at(z, a, 0.0034 * ((r + 0.30) % 1.0) + 0.0112)[0]
                look["rivet_fn"](rivets, p, (q - p).normalized(), r * 34 + j)
            else:
                K.bead(rivets, p, 0.0031, rivet, seg=8)
    out.append(P(vest, "trunk", 40.0))
    out.append(P(rivets, "trunk"))
    top, hem = 0.915, 0.672
    skirt = IM("lt.brigandine-skirt")
    sat = skirt_surface(top, hem, VEST_G + 0.0040, legs=0.030)

    def half(t, e):
        z = top + (hem - top) * t
        return [sat(z, 6.0 + 168.0 * j / 33, e)[0] for j in range(34)], sat(z, 90.0, 0.0)[1]
    quilt(skirt, half, 0.0, 1.0, 3, cover, lip=0.0034, sub=8, closed=False)
    plate(skirt, lambda t, e: half(1.0 - 0.05 * BROAD[0] * (1 - t), e + 0.0030), 3, look["bind"] or look.get("cover_edge", cover), None, (),
          thick=0.0022, closed=False)
    for r in range(3):
        t = (r + 0.30) / 3
        for j in range(9):
            a = 6.0 + 168.0 * (j + 0.5 + 0.5 * (r % 2)) / 9.5
            K.bead(skirt, sat(top + (hem - top) * t, a, 0.0034 * 0.30 + 0.0012)[0], 0.0031, rivet, seg=8)
    out.append(P(both(skirt), "side-skirt", 40.0))
    fr, bk = panels(top, hem, VEST_G + 0.0090, legs=0.036)
    for name, pat, a0, a1 in (("lt.brigandine-apron", fr, -22.0, 22.0), ("lt.brigandine-tail", bk, 158.0, 202.0)):
        im = IM(name)
        ring = rows_on(im, pat, top, hem, a0, a1, 3, cover, 0.0034)
        plate(im, lambda t, e, ring=ring: ring(1.0 - 0.05 * BROAD[0] * (1 - t), e + 0.0030), 3, look["bind"] or look.get("cover_edge", cover),
              None, (), thick=0.0022, closed=False)
        for r in range(3):
            t = (r + 0.30) / 3
            for j in range(3):
                a = a0 + (a1 - a0) * (j + 0.5) / 3
                K.bead(im, pat(top + (hem - top) * t, a, 0.0034 * 0.30 + 0.0012)[0], 0.0031, rivet, seg=8)
        out.append(P(im, "hanging", 40.0))
    return out, sat


# ------------------------------------------------------------------------------------------------ the outfit

def build(kind, tier, ctx, maker, look_of):
    """One light armour: look_of(kind, m) -> the maker's look: bind (the vest's edges' material or None), cover and
    cover_edge (the brigandine's cloth), buckle, rivet, boot_cuff, boot_strap, belt_buckle(im, point, m), scale_mats,
    skirt_mats, cap; and extras(ctx, m, geo) -> more parts (geo: the vest's surfaces)."""
    m = materials(kind, tier, maker)
    CLEAR[0] = Clearance(ctx)
    FLARE[0] = 0.016 if kind == "leather-armor" else 0.0
    look = look_of(kind, m)
    BROAD[0] = look.get("broad", 1.0)
    # the tunic shows a hand's breadth below the vest (FA 671: its hem 3.4 below the vest's)
    out = tunic(ctx, m, hem=0.800 if kind == "leather-armor" else 0.600)
    out.append(trousers(m))
    out += boots(ctx, m, look)
    out.append(bracers(m, look, mat=m["shell"], rim=look.get("bracer_rim")))
    if kind == "scale-armor":
        parts, skirt = scale_vest(m, look)
        out += parts
        out.append(belt(m, look, 0.976, 1.004, VEST_G + 0.0072))
        geo = dict(trunk=trunk_surface(lambda d, z: vest_g(d, z) + 0.0050), skirt=skirt, hem=0.672, bottom=0.900)
    elif kind == "brigandine":
        parts, skirt = brigandine_vest(m, look)
        out += parts
        out.append(belt(m, look, 0.976, 1.004, VEST_G + 0.0060))
        geo = dict(trunk=trunk_surface(lambda d, z: vest_g(d, z) + 0.0034), skirt=skirt, hem=0.672, bottom=0.900)
    else:
        parts, at = leather_vest(m, look)
        out += parts
        out.append(belt(m, look, 0.948, 0.976, VEST_G + 0.0052))
        geo = dict(trunk=at, skirt=None, hem=0.872, bottom=0.872)
    extras = look.get("extras")
    if extras:
        out += extras(ctx, m, geo)
    return out
