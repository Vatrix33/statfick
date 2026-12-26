# bbltr13.py: Boreal Bolt's light armour remade (GM3 step 13, the armour remake; the manager's scratch). The user's answer
# (2026-12-17) Q301: a hooded wolf-fur half-cloak over the shoulders, a long hide skirt split at the sides to the knee, fur
# boots. On bblt13's armour (Q177-Q180: the plain scales and brigandine in flat steel, the dark cord lacing up the sides,
# the cord-bound bracers, the pouch, the plates, tallies, arrow mark and cold light by the ladder), itself on light13's
# frame. A new module: bblt13.py stays.
#   the half-cloak: a wolf pelt over the shoulders and down the back to the waist (the clothing robe's pelt, Q238, laid
#     over the armour), tied at the chest by its forelegs, knotted, the paws hanging with their claws; the hood down on the
#     back, its outside the pelt's grey, lined in the lining, its rim and the neckline in one fur collar (the old collar
#     left out)
#   the skirt: dark hide from under the vest to the mid-calf, split at the sides up to the knee, fur along its hems (the
#     tunic's skirt left out)
#   the boots: the shafts shaggy with wolf fur from the ankle to the top in overlapping rows (the old fur at the tops left
#     out)
#   the leather armour's strap across the chest laid flat (strap13)
# (GM3 step 18: the manager's step 13 module as approved, its environment switches constants at their own values.)
import math
import random

from mathutils import Vector

import bbcl13 as BC
import bblt13 as BB
import cloth13 as C
import ctcl13 as CT
import fitkit as G
import hmltr13 as HD
import itemkit as K
import light13
import strap13
from arm13 import P
from elt13 import lump, ribbon
from fitkit import leg
from itemkit import IM, smoothstep

MAKER = "boreal-bolt"
UP = Vector((0.0, 0.0, 1.0))
LEFT_OUT = {"lt.tunic-skirt", "lt.tunic-apron", "lt.tunic-tail", "bb.lt-fur-collar", "bb.lt-fur-tufts", "bb.lt-boot-fur",
            "lt.baldric"}


# ------------------------------------------------------------------------------------------------ the half-cloak

class Pelt(HD.Drape):
    """The duelist's drape over the light armour (hmltr13.Drape), with the clothing pelt's edge (bbcl13.Pelt)."""

    def own(self, call, *args):
        saved, tuck = CT.edge_z, CT.TUCK
        CT.edge_z, CT.TUCK = BC.pelt_edge, 0.0042
        try:
            return call(*args)
        finally:
            CT.edge_z, CT.TUCK = saved, tuck

    def push(self, p, gap_):
        return self.own(super().push, p, gap_)


def forelegs(s):
    """The pelt's forelegs from its front edges across the chest, knotted in the middle, the paws hanging below the knot
    with their claws."""
    im = IM("bbr.forelegs")
    at = light13.trunk_surface(lambda d, z: light13.vest_g(d, z) + 0.0060)
    z_knot = 1.262
    for side in (1, -1):
        a0 = side * (BC.pelt_open(0.10) + 2.0)
        cs, ns = [], []
        for i in range(14):
            f = i / 13
            a = a0 + (side * 5.0 - a0) * f
            z = 1.300 + (z_knot - 1.300) * f - 0.010 * math.sin(math.pi * f)
            p = at(z, a, 0.0018 * math.sin(math.pi * f))[0]
            q = at(z, a, 0.0118)[0]
            cs.append(p)
            ns.append((q - p).normalized())
        ribbon(im, cs, ns, [0.0105 - 0.0030 * (i / 13) for i in range(14)], 0.0032, "bb.pelt", seg=8)
    p, c = at(z_knot, 0.0, 0.0060)
    out_d = Vector((p.x - c.x, p.y - c.y, 0.0)).normalized()
    side_d = UP.cross(out_d).normalized()
    lump(im, p, side_d, UP, out_d, 0.0150, 0.0125, 0.0090, "bb.pelt")
    for side in (1, -1):
        top = p + side_d * (side * 0.0070) - UP * 0.010
        low = top + side_d * (side * 0.0040) - UP * 0.050 + out_d * 0.002
        cs = [top.lerp(low, k / 8) + out_d * (0.0020 * math.sin(math.pi * k / 8)) for k in range(9)]
        ribbon(im, cs, [out_d] * 9, 0.0068, 0.0028, "bb.pelt", seg=8)
        paw = low - UP * 0.009
        lump(im, paw, side_d, UP, out_d, 0.0105, 0.0120, 0.0070, "bb.pelt-dark")
        for k in (-1, 0, 1):
            base = paw + side_d * (0.0055 * k) - UP * 0.0095 + out_d * 0.0030
            tip = base - UP * 0.0090 + out_d * 0.0010 + side_d * (0.0010 * k)
            K.tube(im, [base, tip], [0.0016, 0.0003], seg=6, mat="bb.horn", caps=True)
    return P(im, "trunk", 30.0)


def half_cloak(m, parts):
    """The pelt over the shoulders and back, the hood down on it, the fur collar round the hood's rim and the neckline."""
    s = Pelt(parts)
    BC.PELT[0] = s
    out = BC.pelt(m)
    look = {"ground": ((lambda z, d: s.radius(z, d) + BC.SKIN_T + 0.0015), s.cy)}
    look["hood_extra"] = lambda im, mm, state, geo_: look.__setitem__("rim", geo_)
    hood_m = dict(weave="bb.pelt", weave_deep="bb.pelt-dark", lining=m["lining"], trim="bb.patch-dark", braid=False)
    C.TORSO_AT[0] = None
    out.append(C.hood_down(hood_m, look))
    out += BC.fur_down(look["rim"])
    out.append(forelegs(s))
    return out


# ------------------------------------------------------------------------------------------------ the skirt

SKIRT_TOP, SKIRT_HEM, SPLIT_TO = 0.905, 0.300, 0.520
SPLIT = 9.0             # half the split's width at the side (degrees each way from the side)
FLARE = 0.20
SKIRT_RULE = "robe"
LEGS = 0.030           # how far the skirt keeps off the legs (room for the boots' fur under it)


def skirt_at(kind):
    """The skirt's surface: the frame's (as the tunic's) under the vest and its skirts, then below the vest's hem out
    to the clothing robe's bell (cloth13's: hanging from the hips' ring, falling taut from where the thighs hold it
    widest), clear of the striding legs and the boots' fur. (On the frame's all the way down the trousers came through
    it in a stride; on the clothing's all the way it stood out over the vest's skirts.)"""
    inner = light13.skirt_surface(SKIRT_TOP, SKIRT_HEM, 0.0098, flare=0.10, legs=0.028)
    outer = C.skirt_surface(SKIRT_TOP, SKIRT_HEM, FLARE, legs=LEGS)
    z0, z1 = BELL[kind]

    def at(z, a, e):
        p, c = inner(z, a, e)
        if z >= z0:
            return p, c
        q = outer(z, a, e)[0]
        d = Vector((p.x - c.x, p.y - c.y, 0.0))
        r_in = d.length
        dq = Vector((q.x - c.x, q.y - c.y, 0.0))
        r_out = max(dq.length, r_in)
        w = smoothstep(z0, z1, z)
        r = r_in + (r_out - r_in) * w
        u = (d.normalized() * (1 - w) + dq.normalized() * w).normalized() if r_in > 1e-6 else dq.normalized()
        return Vector((c.x + u.x * r, c.y + u.y * r, p.z)), c
    return at


BELL = {"scale-armor": (0.676, 0.600), "brigandine": (0.676, 0.600), "leather-armor": (0.960, 0.900)}   # from, to
# (the leather armour has no skirt over it: its bell from the top, which takes in the seat; the frame's let the tunic out there)


def hide_skirt(m, kind):
    """Dark hide from under the vest to the mid-calf, a front and a back panel, split at the sides up to the knee (closed
    above it), its seams sewn in dark cord, fur along the hems."""
    at = skirt_at(kind)
    out = []
    pieces = (("bbr.skirt-front", -90.0 + SPLIT, 90.0 - SPLIT, SKIRT_HEM), ("bbr.skirt-back", 90.0 + SPLIT, 270.0 - SPLIT, SKIRT_HEM),
              ("bbr.skirt-side", 90.0 - SPLIT, 90.0 + SPLIT, SPLIT_TO), ("bbr.skirt-side", -90.0 - SPLIT, -90.0 + SPLIT, SPLIT_TO))
    hems = []
    for name, a0, a1, hem in pieces:
        im = IM(name)
        cols = max(4, int(abs(a1 - a0) / 3.0) + 1)

        def ring(t, e, a0=a0, a1=a1, hem=hem, cols=cols):
            z = SKIRT_TOP + (hem - SKIRT_TOP) * t
            return [at(z, a0 + (a1 - a0) * j / (cols - 1), e)[0] for j in range(cols)], at(z, (a0 + a1) / 2, 0.0)[1]
        G.plate(im, ring, 30 if hem < 0.4 else 18, "bb.leather", None, (), thick=0.0024, closed=False)
        # the panels' seams sewn in dark cord, two down each (as the clothing robe's back)
        if hem < 0.4:
            mid = (a0 + a1) / 2
            for a in (mid - 36.0, mid + 36.0):
                for i in range(int((SKIRT_TOP - 0.050 - hem - 0.040) / 0.022)):
                    z = SKIRT_TOP - 0.050 - i * 0.022
                    p = at(z, a, 0.0016)[0]
                    q = at(z - 0.012, a, 0.0016)[0]
                    K.tube(im, [p, q], 0.0011, seg=6, mat="bb.patch-dark", caps=True)
        # the seams down the panels' sides above the split, in dark cord
        if hem < 0.4:
            for a in (a0, a1):
                for i in range(int((SKIRT_TOP - 0.020 - SPLIT_TO) / 0.022)):
                    z = SKIRT_TOP - 0.024 - i * 0.022
                    p = at(z, a + (1.4 if a == a0 else -1.4), 0.0016)[0]
                    q = at(z - 0.011, a + (1.4 if a == a0 else -1.4), 0.0016)[0]
                    K.tube(im, [p, q], 0.0011, seg=6, mat="bb.patch-dark", caps=True)
            hems.append((a0, a1, hem))
        out.append(P(im, SKIRT_RULE, 40.0))
    # the splits' tops laced across in the cord, three crosses up from the split, eyelets in the fittings
    lace = IM("bbr.skirt-lacing")
    for side in (90.0, -90.0):
        a_l, a_r = side - SPLIT - 2.5, side + SPLIT + 2.5
        zs = [SPLIT_TO + 0.006 + 0.030 * i for i in range(4)]
        for z0, z1 in zip(zs, zs[1:]):
            for aa, bb in ((a_l, a_r), (a_r, a_l)):
                pts = [at(z0 + (z1 - z0) * f, aa + (bb - aa) * f, 0.0030 + 0.0012 * math.sin(math.pi * f))[0] for f in (0.0, 0.25, 0.5, 0.75, 1.0)]
                K.tube(lace, pts, 0.0016, seg=6, mat=m["cord"], caps=True)
        for z in zs:
            for aa in (a_l, a_r):
                K.bead(lace, at(z, aa, 0.0022)[0], 0.0026, m["fit"], seg=8)
    out.append(P(lace, SKIRT_RULE, 30.0))
    # the fur along the panels' hems
    for k, (a0, a1, hem) in enumerate(hems):
        z = hem + 0.016
        n = int(abs(a1 - a0) / 1.2)
        pts, ns, flows = [], [], []
        for i in range(n + 1):
            a = a0 + (a1 - a0) * i / n
            p = at(z, a, 0.0)[0]
            q = at(z, a, 0.010)[0]
            r = at(z - 0.012, a, 0.0)[0]
            pts.append(p)
            ns.append((q - p).normalized())
            flows.append((r - p).normalized())
        out += BC.fur_band(pts, ns, flows, 0.030, 0.0150, False, f"bbr.skirt-fur-{k}", SKIRT_RULE, 51 + k, rows=BC.ROWS)
    return out


# ------------------------------------------------------------------------------------------------ the boots

def fur_boots():
    """The boots' shafts shaggy with wolf fur from the ankle to the top: rows of clumps lying down over each other, a
    ruff standing at the top."""
    rng = random.Random(23)
    im = IM("bbr.boot-fur")
    mats = ("bb.pelt", "bb.pelt-dark")
    lo, hi = light13.BOOT_LOW + 0.034, light13.BOOT_TOP + 0.002
    rows = 7
    for r in range(rows):
        count = 20
        for k in range(count):
            t = min(max((r + rng.uniform(-0.35, 0.35)) / (rows - 1), 0.0), 1.0)
            z = hi - (hi - lo) * t
            a = 360.0 * (k + 0.5 * (r % 2) + rng.uniform(-0.3, 0.3)) / count
            lift = light13.boot_lift(a) * smoothstep(0.55, 1.0, 1 - t)
            g = 0.0074 + 0.0026 * smoothstep(0.15, 0.6, 1 - t) + 0.0030 * (1 - t)
            p = leg(z, g, arc=(a, a), count=1, lift=lambda _a, lift=lift: lift)[0][0]
            q = leg(z, g + 0.010, arc=(a, a), count=1, lift=lambda _a, lift=lift: lift)[0][0]
            n = (q - p).normalized()
            beta = math.radians(rng.uniform(66.0, 84.0))
            along = (n * math.cos(beta) - UP * math.sin(beta)).normalized()
            side = n.cross(UP).normalized()
            along = (along + side * rng.uniform(-0.18, 0.18)).normalized()
            length = rng.uniform(0.042, 0.058) * (1.10 if r == rows - 1 else 1.0) * (0.75 if r == 0 else 1.0)
            BB.lock(im, p + UP * 0.006, along, n, length, length * rng.uniform(0.34, 0.42), mats[0] if rng.random() > 0.35 else mats[1],
                    curl=rng.uniform(0.06, 0.20), bend=rng.uniform(-0.16, 0.16), rows=6, seg=8)
    # the ruff at the top
    for k in range(26):
        a = 360.0 * (k + rng.uniform(-0.3, 0.3)) / 26
        p = leg(hi - 0.006, 0.0118, arc=(a, a), count=1, lift=lambda _a: light13.boot_lift(a))[0][0]
        q = leg(hi - 0.006, 0.0218, arc=(a, a), count=1, lift=lambda _a: light13.boot_lift(a))[0][0]
        n = (q - p).normalized()
        beta = math.radians(rng.uniform(10.0, 30.0))
        along = (n * math.cos(beta) + UP * math.sin(beta)).normalized()
        BB.lock(im, p, along, UP, rng.uniform(0.022, 0.030), 0.011, mats[0] if rng.random() > 0.3 else mats[1],
                curl=-rng.uniform(0.0, 0.10), rows=6, seg=8)
    return P(G.both(im), "leg", 30.0)


# ------------------------------------------------------------------------------------------------ the outfit

def look_of(kind, m):
    look = BB.look_of(kind, m)
    look["baldric"] = False
    old = look["extras"]

    def extras(ctx, m, geo):
        out = [p for p in old(ctx, m, geo) if "obj" in p or p["im"].name not in LEFT_OUT]
        out += hide_skirt(m, kind)
        out.append(fur_boots())
        if kind == "leather-armor":
            out.append(strap13.flat_strap(m, look))
        HELD[0] = m
        return out
    look["extras"] = extras
    return look


HELD = [None]


VEST_SKIRTS = {"lt.scale-skirt", "lt.scale-apron", "lt.scale-tail", "lt.brigandine-skirt", "lt.brigandine-apron", "lt.brigandine-tail"}
VEST_RULE = "robe"


def build(kind, tier, ctx):
    out = light13.build(kind, tier, ctx, MAKER, look_of)
    out = [p for p in out if "obj" in p or p["im"].name not in LEFT_OUT]
    # the vest's skirts move as the hide skirt under them does, on the robe's rule (on the frame's own the hide skirt
    # came out over them in a stride; the frame's skirts are pierced by a strong man's thighs in a deep stride anyway)
    out = [dict(p, rule=VEST_RULE) if "im" in p and p["im"].name in VEST_SKIRTS else p for p in out]
    out += half_cloak(HELD[0], out)
    return out


TYPES = {k: (lambda ctx, tier, k=k: build(k, tier, ctx)) for k in ("scale-armor", "brigandine", "leather-armor")}


def outfit(kind, tier, ctx):
    out = []
    for one in kind.split("+"):
        out += TYPES[one](ctx, tier)
    return out
