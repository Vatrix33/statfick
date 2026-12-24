# abltr13.py: Abyss's light armour remade (GM3 step 13, the armour remake; the manager's scratch). The user's answer
# (2026-12-17) Q295 "Carapace and claws": a segmented carapace over the back and the shoulders, a hem of claws in place
# of the tunic's skirt, greaves shaped like a beast's hind legs. On ablt13's hide (Q169: the keeled scales, the thorns,
# the shoulder spikes, the spined bracers, the eye and its ladder), itself on light13's frame. A new module: ablt13.py
# stays as it is.
# (GM3 step 18: the manager's step 13 module as approved, its environment switches constants at their own values.)
import math

from mathutils import Vector

import fitkit as G
import itemkit as K
import light13
import skirtrule13
import strap13
import ab13
import ablt13
from arm13 import P
from fitkit import arm, both, leg, plate
from itemkit import IM, smoothstep

MAKER = "abyss"
# the tunic's skirt (the claws take its place), the old ridge (the carapace takes its place), the boots' shafts (the
# greaves take theirs; the shoes stay)
LEFT_OUT = {"lt.tunic-skirt", "lt.tunic-apron", "lt.tunic-tail", "ab.lt-ridge", "ab.lt-ridge-spines", "lt.boot-shaft",
            "lt.baldric"}     # (the frame's strap stood on its edge: strap13 lays it flat in its place)
LIFT = {"scale-armor": 0.0082, "brigandine": 0.0060, "leather-armor": 0.0030}   # the carapace over each vest


def _mats(m):
    m = ablt13.materials_ab(m)
    return m


# ------------------------------------------------------------------------------------------------ the carapace

CARAPACE = (   # the back's shells, top down: top, bottom (at the middle), half width (degrees round the back)
    (1.378, 1.302, 78.0),
    (1.318, 1.240, 72.0),
    (1.256, 1.180, 64.0),
    (1.196, 1.122, 56.0),
    (1.138, 1.068, 46.0),
)


def back_carapace(m, tier, at, lift):
    """Five shells across the back from the neck to the waist, each wide across the shoulder blades and narrower down
    the back, its lower edge drawn to a point at the spine and rolled, the one below tucked under it; a keel down the
    middle and a spine on each. Rivets from uncommon; violet rims and teeth from rare; bone spines from epic; the keels
    alight at legendary."""
    im = IM("abl.carapace")
    sp = IM("abl.carapace-spines")
    edges = []
    for i, (z0, z1, half) in enumerate(CARAPACE):
        def ring(t, e, z0=z0, z1=z1, half=half, i=i):
            pts = []
            for j in range(25):
                w = -half + 2 * half * j / 24
                u = (w + half) / (2 * half)
                # the sides curve down a little (a shell's), the middle drawn to a point
                zz = z0 + (z1 - z0) * t - t * 0.026 * ab13.point(u, 1.1) + 0.010 * (1 - t) * (abs(2 * u - 1) ** 2)
                g = lift + 0.0016 * i + e + 0.0042 * t + 0.0034 * math.sin(math.pi * t) + 0.0030 * ab13.point(u, 1.6)
                pts.append(at(zz, 180.0 + w, g)[0])
            return pts, at(z0 + (z1 - z0) * t, 180.0, 0.0)[1]
        plate(im, ring, 10, m["steel"], None, (), closed=False, thick=0.0030)
        K.tube(im, ring(1.0, 0.0010)[0], 0.0024, seg=8, mat=m["violet"] if tier >= 2 else m["edge"])
        mid = 12
        K.tube(im, [ring(t, 0.0026)[0][mid] for t in (0.08, 0.3, 0.55, 0.8, 0.96)], 0.0030, seg=7,
               mat=m["rune"] if tier >= 4 else m["dark"], reference=(1.0, 0.0, 0.0), flat=0.5)
        p = ring(0.45, 0.0020)[0][mid]
        q = ring(0.45, 0.0120)[0][mid]
        out = (q - p).normalized()
        ab13.spine(sp, p, out * 0.62 + Vector((0.0, 0.0, 0.78)), Vector((0.0, 0.0, 1.0)), 0.046 - 0.004 * i, 0.0084 - 0.0006 * i,
                   m["spine"], curl=0.30, scale=False)
        if tier >= 1:
            row = ring(0.20, 0.0014)[0]
            for k in (4, 20):
                K.bead(im, row[k], 0.0024, m["violet"] if tier >= 2 else m["shell_metal"], seg=8)
        edges.append(ring(1.0, 0.0010)[0])
    if tier >= 2:
        for edge in edges:
            def ring_at(s, drop, edge=edge):
                f = s * (len(edge) - 1)
                k0 = min(int(math.floor(f)), len(edge) - 2)
                return edge[k0].lerp(edge[k0 + 1], f - k0) - Vector((0.0, 0.0, drop))
            ab13._CENTRES["c"] = at(1.20, 180.0, -0.080)[0]
            ab13.teeth(im, ring_at, 8, 0.0085, m["violet"], closed=False)
    return [P(im, "trunk", 30.0), P(sp, "trunk", 40.0)]


def shoulder_shells(m, tier):
    """Three shells down each shoulder over the tunic's sleeve, each pointed outward at its lower edge and rolled, the
    one below tucked under it; a keel down each."""
    im = IM("abl.shoulder")
    for i in range(3):
        s0 = 0.020 + 0.060 * i
        g = 0.0178 - 0.0022 * i

        def pointed(t, e, s0=s0, g=g):
            pts = []
            for j in range(31):
                a = -118.0 + 236.0 * j / 30
                u = j / 30
                s = s0 + (0.080 + 0.030 * ab13.point(u, 1.3)) * t
                pts.append(arm(s, g + e + 0.0040 * t + 0.0028 * math.sin(math.pi * t), arc=(a, a), count=1)[0][0])
            return pts, arm(s0 + 0.08 * t, 0.0, arc=(0.0, 0.0), count=1)[1]
        plate(im, pointed, 9, m["steel"], None, (), closed=False, thick=0.0030)
        K.tube(im, pointed(1.0, 0.0010)[0], 0.0022, seg=8, mat=m["violet"] if tier >= 2 else m["edge"])
        K.tube(im, [pointed(t, 0.0024)[0][15] for t in (0.1, 0.4, 0.7, 0.95)], 0.0026, seg=7,
               mat=m["rune"] if tier >= 4 else m["dark"], reference=(0.0, 0.0, 1.0), flat=0.5)
    return P(both(im), "arm")


# ------------------------------------------------------------------------------------------------ the claws

def hem_claws(m, tier, geo):
    """A row of claws hanging from the vest's hem (in place of the tunic's skirt): each curved, hooking forward a little,
    longer at the sides; in the spines' material (bone from epic)."""
    out = []
    mat = m["spine"] if m["tier"] >= 3 else m["steel"]      # (dark ones vanished against the trousers)
    n = 12
    if geo["skirt"] is not None:
        sat, hem = geo["skirt"], geo["hem"]
        rows = [("abl.claws", [7.0 + 166.0 * k / (n - 1) for k in range(n)], sat, "side-skirt")]
        pat = light13.skirt_surface(0.915, hem, light13.VEST_G + 0.0100, legs=0.036, kx=0.5, ky=1.0)
        rows += [("abl.claws-front", [-10.0, 10.0], pat, "hanging"), ("abl.claws-back", [170.0, 190.0], pat, "hanging")]
        top = hem + 0.008
    else:
        at = geo["trunk"]
        rows = [("abl.claws", [7.0 + 166.0 * k / (n - 1) for k in range(n)], at, "side-skirt"),
                ("abl.claws-front", [-10.0, 10.0], at, "hanging"), ("abl.claws-back", [170.0, 190.0], at, "hanging")]
        top = geo["bottom"] + 0.008
    for name, angles, surf, rule in rows:
        im = IM(name)
        for d in angles:
            side = abs(math.sin(math.radians(d)))
            p, c = surf(top, d, 0.0030)
            q, _ = surf(top, d, 0.0130)
            radial = (q - p).normalized()
            down = Vector((0.0, 0.0, -1.0))
            length = 0.070 + 0.026 * side
            ab13.spine(im, p, down * 0.92 + radial * 0.26, radial, length, 0.0094, mat, curl=0.40, count=10, seg=8, scale=False)
        out.append(P(both(im) if name == "abl.claws" else im, rule, 40.0))
    return out


# ------------------------------------------------------------------------------------------------ the greaves

GREAVE = (0.110, 0.462)      # the greave's foot and top (modelled), its top drawn up at the front over the knee
HOCK = 0.236                 # the hock: the back of the greave drawn out to a point here, as a beast's hind leg's


def _hock(z):
    """How far the back of the greave stands out at a height: rising from the calf down to the hock's point, then
    falling sharply to the ankle."""
    above = max(0.0, min(1.0, (0.440 - z) / (0.440 - HOCK)))      # a straight slope from behind the knee
    below = smoothstep(HOCK - 0.034, HOCK, z)
    return 0.074 * above ** 1.15 * below ** 0.7


def beast_greaves(m, tier):
    """Greaves shaped like a beast's hind legs: a shell over the shin from the ankle to the knee, its top drawn up to a
    point over the knee, a keel down the front, its back drawn out behind the calf to a sharp hock with a spur; the
    ankle below it narrow again over the shoe. Rims; rivets from uncommon; violet rims from rare; bone spurs from epic;
    the keel alight at legendary."""
    steel = m["steel"]
    rim = m["violet"] if tier >= 2 else m["edge"]
    im = IM("abl.greave")
    spurs = IM("abl.greave-spurs")
    lo, hi = GREAVE

    def ring(t, e):
        z = lo + (hi - lo) * t

        def g(a):
            behind = max(0.0, math.sin(math.radians(a))) ** 2.2
            ahead = max(0.0, -math.sin(math.radians(a)))
            return 0.0072 + 0.0016 * math.sin(math.pi * t) + _hock(z) * behind + 0.0026 * ahead ** 4 + e

        def lift(a):
            s = math.sin(math.radians(a))
            return smoothstep(0.80, 1.0, t) * (0.030 * max(0.0, -s) ** 3 - 0.034 * max(0.0, s) ** 2)
        return leg(z, g, count=40, lift=lift)
    plate(im, ring, 30, steel, None, (), thick=0.0030)
    for t in (0.0, 1.0):
        pts = ring(t, 0.0010)[0]
        K.tube(im, pts + pts[:1], 0.0024, seg=8, mat=rim, caps=False)
    # the keel down the front (the ring's 270 degrees: index 30 of 40)
    K.tube(im, [ring(t / 12, 0.0030)[0][30] for t in range(1, 12)], 0.0040, seg=8, mat=m["rune"] if tier >= 4 else steel,
           reference=(0.0, 0.0, 1.0), flat=0.45)
    # a keel down the back to the hock, so its angle reads sharp
    K.tube(im, [ring(t / 14, 0.0026)[0][10] for t in range(2, 14) if lo + (hi - lo) * t / 14 >= HOCK - 0.004], 0.0036, seg=8,
           mat=steel, reference=(0.0, 0.0, 1.0), flat=0.45)
    # the hock's spur, pointing back and down; two small thorns up the calf's edge
    k = 10      # 90 degrees: behind
    th = (HOCK - lo) / (hi - lo)
    p = ring(th, 0.0016)[0][k]
    q = ring(th, 0.0120)[0][k]
    back = (q - p).normalized()
    ab13.spine(spurs, p, back * 0.85 + Vector((0.0, 0.0, -0.35)), Vector((0.0, 0.0, -1.0)), 0.052, 0.0110, m["spine"], curl=0.35,
               scale=False)
    for z in (0.300, 0.360):
        tt = (z - lo) / (hi - lo)
        p = ring(tt, 0.0016)[0][k]
        q = ring(tt, 0.0120)[0][k]
        ab13.spine(spurs, p, (q - p).normalized() * 0.75 + Vector((0.0, 0.0, -0.55)), Vector((0.0, 0.0, -1.0)), 0.020, 0.0050,
                   m["spine"], curl=0.25, scale=False)
    if tier >= 1:
        for tt in (0.10, 0.92):
            pts = ring(tt, 0.0014)[0]
            for kk in (24, 36):
                K.bead(im, pts[kk], 0.0022, m["violet"] if tier >= 2 else m["shell_metal"], seg=8)
    return [P(both(im), "bone:shin.{s}"), P(both(spurs), "bone:shin.{s}", 40.0)]


def paws(ctx, m):
    """The feet shod in the shell over the leather shoes, to the greave's foot (a beast's paw)."""
    from arm13 import sabatons
    return sabatons(ctx, m["steel"], grow=0.0058, top=0.138)


def toe_claws(ctx, m):
    """Three claws from each shoe's toe, curving down (the beast's foot)."""
    im = IM("abl.toe-claws")
    obj = ctx["pieces"]["shoe"]
    pts = [obj.matrix_world @ v.co for v in obj.data.vertices]
    front = min(p.y for p in pts)
    xs = [p.x for p in pts if p.y < front + 0.030]
    xc = (min(xs) + max(xs)) / 2
    half = (max(xs) - min(xs)) / 2
    for f in (-0.55, 0.0, 0.55):
        x = xc + f * half
        near = [p for p in pts if abs(p.x - x) < 0.006 and front + 0.016 < p.y < front + 0.030]
        if not near:
            continue
        top = max(near, key=lambda p: p.z)
        base = Vector((x, top.y, top.z + 0.004))
        ab13.spine(im, base, Vector((0.0, -1.0, 0.22)), Vector((0.0, -0.1, -1.0)), 0.056 - 0.008 * abs(f), 0.0088,
                   m["spine"] if m["tier"] >= 3 else m["steel"], curl=0.55, count=8, seg=7, scale=False)
    return P(both(im), "bone:foot.{s}", 40.0)


# ------------------------------------------------------------------------------------------------ the types

def look_of(kind, m):
    look = ablt13.look_of(kind, m)
    old = look["extras"]
    tier = m["tier"]

    def extras(ctx, m, geo):
        out = [p for p in old(ctx, m, geo) if "obj" in p or p["im"].name not in LEFT_OUT]
        mm = _mats(m)
        out += back_carapace(mm, tier, geo["trunk"], LIFT[kind])
        out.append(shoulder_shells(mm, tier))
        out += hem_claws(mm, tier, geo)
        out += beast_greaves(mm, tier)
        out += paws(ctx, mm)
        out.append(toe_claws(ctx, mm))
        if kind == "leather-armor":
            out.append(strap13.flat_strap(m, look))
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
