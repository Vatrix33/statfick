# eltr13.py: Elven's light armour remade (GM3 step 13, the armour remake; the manager's scratch). The user's answer
# (2026-12-17) Q298: leaf tails behind to the knee, one leaf shoulder guard, a narrow waist, tall slim boots, the white
# silk sash kept. On elt13's armour (Q175-Q179: the round scales, the long curved seams lined in silver, the white silk
# sash, the vines, the brooch and the wings by the ladder), itself on light13's frame. A new module: elt13.py stays.
#   the tails: three long leaves of the cover's pale cloth hung from under the belt behind, the middle one to the knee, the
#     others shorter outward, every leaf bound and ribbed in the seams' silver (gold from rare), veined from uncommon
#   the guard: one great leaf over the right shoulder (the sash crosses the left), from the top of the shoulder down the
#     outside of the upper arm, domed and ribbed, in the shell; the old fans of small gold leaves at the shoulders left out
#   the waist: the vest's skirts flared wider (the waist narrow between the shoulders' guard and the hips)
#   the boots: tall and slim to above the knee, the top drawn to a leaf's point over the knee, cut away behind it, bound
#     in the seams' line
# (GM3 step 18: the manager's step 13 module as approved, its environment switches constants at their own values.)
import math

from mathutils import Vector

import elt13
import fitkit as G
import itemkit as K
import light13
import skirtrule13
from arm13 import P
from fitkit import arm, both, leg, plate
from itemkit import IM, smoothstep

MAKER = "elven"
# the vests' and the tunic's back panels (the tails hang there), the boots' shafts (the slim ones take theirs), the
# shoulders' fans of gold leaves (the guard takes their place)
LEFT_OUT = {"lt.scale-tail", "lt.brigandine-tail", "lt.tunic-tail", "lt.boot-shaft", "el.lt-shoulder-leaves"}
FLARE = 0.30      # the vest's skirts' flare (the frame's 0.10)


SLOPE = 0.90      # how fast the vest draws in below the bust (the frame's 0.25)


class FittedClearance(light13.Clearance):
    """The frame's clearance, the vest drawn in below the bust and the chest as a bodice is (the frame's falls straight)."""

    def column(self, k):
        if k not in self.cols:
            lo, hi = int(0.86 / self.STEP), int(1.37 / self.STEP)
            near = [max(self.excess((k + dk) % G.COUNT, zi) for dk in (-2, -1, 0, 1, 2)) for zi in range(lo, hi + 1)]
            drape = []
            for i in range(len(near)):
                best = -1.0
                for j in range(i, min(len(near), i + 26)):
                    best = max(best, near[j] - SLOPE * (j - i) * self.STEP)
                drape.append(best)
            self.cols[k] = (lo, drape)
        return self.cols[k]


class _flared:
    """Within it the light frame's vest is fitted at the waist (no fill under the bust, drawn in below it) and its skirts
    flare wider: the waist narrow."""

    def __enter__(self):
        self.saved = (light13.skirt_surface, light13.panels, light13.Clearance, light13.FILL)
        orig, orig_panels = self.saved[:2]
        light13.Clearance, light13.FILL = FittedClearance, 0.0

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


# ------------------------------------------------------------------------------------------------ the leaf tails

TAIL_TOP = 0.972            # under the belt
SKIRT_TOP = 0.915           # where the vest's skirts hang from
TAILS = (                   # (middle, degrees round; tip, modelled; widest half width, metres), the uppermost last
    (161.0, 0.500, 0.050), (199.0, 0.500, 0.050),
    (180.0, 0.418, 0.060),
)


def _tail_surface(layer):
    g0 = lambda d, z: light13.vest_g(d, SKIRT_TOP) + 0.0130 + layer
    sat = light13.skirt_surface(SKIRT_TOP, 0.40, g0, FLARE + 0.04, 0.040 + layer, 0.6, 1.0)
    tat = light13.trunk_surface(lambda d, z: light13.vest_g(d, z) + 0.0130 + layer)

    def at(z, a, e):
        return tat(z, a, e) if z >= SKIRT_TOP else sat(z, a, e)
    return at


def _leaf_width(v):
    return math.sin(math.pi * min(0.08 + 0.92 * v, 1.0) ** 0.62) ** 0.8


def leaf_tails(m, tier):
    """Three long leaves hung from under the belt behind, the middle one to the knee, each pointed, widest a third of the
    way down, its midrib standing; bound in the line, the midrib in it; side veins from uncommon."""
    line = m["line"]
    side, middle = IM("elr.tails"), IM("elr.tails-middle")
    rows, cols = 26, 11
    for k, (c, tip, half) in enumerate(TAILS):
        layer = 0.0024 * (k // 2)
        at = _tail_surface(layer)
        im = middle if abs(c - 180.0) < 5.0 else side

        def point(v, u, e, at=at, c=c, tip=tip, half=half):
            z = TAIL_TOP + (tip - TAIL_TOP) * v
            p0, centre = at(z, c, 0.0)
            r = max(Vector((p0.x - centre.x, p0.y - centre.y, 0.0)).length, 0.05)
            w = half * _leaf_width(v)
            a = c + math.degrees(u * w / r)
            return at(z, a, e + 0.0042 * w / half * (1 - abs(u)) ** 1.3 * smoothstep(0.0, 0.12, v))[0]

        def ring(t, e, point=point):
            return [point(t, -1 + 2 * j / (cols - 1), e) for j in range(cols)], point(t, 0.0, -0.02)
        plate(im, lambda t, e, ring=ring: ring(0.002 + 0.996 * t, e), rows, "el.cover", None, (), thick=0.0016, closed=False)
        vs = [0.002 + 0.996 * i / (rows - 1) for i in range(rows)]
        edge = [point(v, -1.0, 0.0010) for v in vs] + [point(v, 1.0, 0.0010) for v in reversed(vs)]
        K.tube(im, edge, 0.0014, seg=6, mat=line, caps=True)
        K.tube(im, [point(v, 0.0, 0.0012) for v in vs[:-2]], 0.0011, seg=6, mat=line, caps=True)
        if tier >= 1:
            for v0 in (0.16, 0.32, 0.48, 0.64, 0.80):
                for s in (-1, 1):
                    K.tube(im, [point(v0 + 0.10 * f, s * 0.80 * f, 0.0011) for f in (0.0, 0.25, 0.5, 0.75, 1.0)], 0.0008, seg=5,
                           mat=line, caps=True)
    return [P(side, "side-skirt", 40.0), P(middle, "hanging", 40.0)]


# ------------------------------------------------------------------------------------------------ the shoulder guard

GUARD = (0.000, 0.400)      # its reach along the arm (shares)
GUARD_HALF = 96.0           # its widest half width round the arm (degrees from the outside)


def shoulder_guard(m, tier, kind):
    """One great leaf over the right shoulder: its stem by the top of the shoulder, widest over the shoulder's round,
    its point down the outside of the upper arm; domed, its midrib standing, in the shell (the brigandine's in its
    plates' steel), bound in the line, ribbed and from uncommon veined in it."""
    mat = m["shell_metal"] if kind == "brigandine" else m["shell"]
    line = m["line"]
    base = 0.0170 if kind == "leather-armor" else 0.0120
    s0, s1 = GUARD
    rows, cols = 24, 17
    im = IM("elr.shoulder-guard")

    def point(v, u, e):
        w = GUARD_HALF * _leaf_width(v)
        phi = u * w
        dome = 0.0120 * math.sin(math.pi * v) * (1 - abs(u) ** 2)
        rib = 0.0030 * (1 - abs(u)) ** 1.4 * smoothstep(0.0, 0.10, v)
        return arm(s0 + (s1 - s0) * v, base + dome + rib + e, arc=(phi, phi), count=1)[0][0]

    def ring(t, e):
        t = 0.002 + 0.996 * t
        return [point(t, -1 + 2 * j / (cols - 1), e) for j in range(cols)], arm(s0 + (s1 - s0) * t, 0.0)[1]
    plate(im, ring, rows, mat, None, (), thick=0.0024, closed=False)
    vs = [0.002 + 0.996 * i / (rows - 1) for i in range(rows)]
    edge = [point(v, -1.0, 0.0012) for v in vs] + [point(v, 1.0, 0.0012) for v in reversed(vs)]
    K.tube(im, edge, 0.0016, seg=6, mat=line, caps=True)
    K.tube(im, [point(v, 0.0, 0.0014) for v in vs[:-2]], 0.0013, seg=6, mat=line, caps=True)
    if tier >= 1:
        for v0 in (0.14, 0.30, 0.46, 0.62, 0.78):
            for s in (-1, 1):
                K.tube(im, [point(v0 + 0.11 * f, s * 0.82 * f, 0.0012) for f in (0.0, 0.25, 0.5, 0.75, 1.0)], 0.0009, seg=5,
                       mat=line, caps=True)
    right = im.mirrored()
    right.name = "elr.shoulder-guard"
    # (on the arm's own rule: on a blend of the shoulder's and the upper arm's it shrank into the arm raised overhead)
    return [P(right, "arm", 40.0)]


# ------------------------------------------------------------------------------------------------ the boots

BOOT_LOW = light13.BOOT_LOW
BOOT_TOP = 0.505   # the top at the sides, just above the knee (modelled)
POINT = 0.085                                               # the leaf's point over the knee
DIP = 0.068                                                 # how far the top is cut away behind


def leaf_lift(degrees):
    """The boot's top round the leg (0 outward, 90 behind, 270 the front): drawn to a point over the knee, cut away
    behind it."""
    s = math.sin(math.radians(degrees))
    return POINT * max(0.0, -s) ** 10 - DIP * max(0.0, s) ** 1.6


def slim_boots(ctx, m, look, tier):
    im = IM("elr.boot-shaft")
    count = 96
    angles = [360.0 * k / count for k in range(count)]

    def shaft(t, e):
        pts = []
        for a in angles:
            z = BOOT_LOW + (BOOT_TOP + leaf_lift(a) - BOOT_LOW) * t
            g = 0.0040 + 0.0012 * smoothstep(0.15, 0.6, t) + e
            pts.append(leg(z, g, arc=(a, a), count=1)[0][0])
        return pts, leg(BOOT_LOW + (BOOT_TOP - BOOT_LOW) * t, 0.0)[1]
    plate(im, shaft, 36, m["boot"], None, (), thick=0.0026)
    top = shaft(1.0, 0.0010)[0]
    K.tube(im, top + top[:1], 0.0016, seg=6, mat=m["line"], caps=False)
    return [P(both(im), "leg", 40.0)]


# ------------------------------------------------------------------------------------------------ the outfit

def look_of(kind, m):
    look = elt13.look_of(kind, m)
    old = look["extras"]
    tier = m["tier"]

    def extras(ctx, m, geo):
        out = [p for p in old(ctx, m, geo) if "obj" in p or p["im"].name not in LEFT_OUT]
        out += leaf_tails(m, tier)
        out += shoulder_guard(m, tier, kind)
        out += slim_boots(ctx, m, look, tier)
        return out
    look["extras"] = extras
    return look


def build(kind, tier, ctx):
    with _flared():
        out = light13.build(kind, tier, ctx, MAKER, look_of)
    out = [p for p in out if "obj" in p or p["im"].name not in LEFT_OUT]
    return out


TYPES = {k: (lambda ctx, tier, k=k: build(k, tier, ctx)) for k in ("scale-armor", "brigandine", "leather-armor")}


def outfit(kind, tier, ctx):
    out = []
    for one in kind.split("+"):
        out += TYPES[one](ctx, tier)
    return skirtrule13.robed(out)          # (Q334: the skirts on the robe rule)
