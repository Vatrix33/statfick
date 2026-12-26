# hmlt13.py: Hellmade's light armour (GM3 step 13, the manager's scratch) on light13's frame (Q162-Q168). The user's
# answers (2026-12-14): Q172 royal, as its heavy armour: perfectly regular round scales ("drawn with a ruler and a
# compass"); the ladder as the heavy's (Q124): common the flawless bare vest; uncommon broad gold borders at the
# neckline, armholes and hem, the old game's wavy gold line across the chest (FA 618) and gold rivets; rare gold
# filigree on the breast (the line's ends curled into scrolls) and the ruby in its lozenge; epic the filigree spreading
# (the back is under the cape: to the bracers and the skirt's front panel), a row of small gold lozenges with rubies and
# more rubies; legendary gold flames with glowing hearts along the hem. Q173 the heavy armour's royal cape, shoulders to
# calves, black then crimson from rare, gold borders, rubies and flames by its ladder, clasped on the chest. Q174 the
# brigandine's cover as the cape: black at common and uncommon, crimson from rare; rivets the shell's metal at common,
# gold from uncommon.
import math

from mathutils import Vector

import body
import ct13
import fitkit as G
import hm13
import hmroyal13
import itemkit as K
import light13
from arm13 import P
from fitkit import L, arm, both
from itemkit import IM, smoothstep

MAKER = "hellmade"
LIFT = {"scale-armor": 0.0105, "brigandine": 0.0070, "leather-armor": 0.0030}   # the vest's outer face over vest_g
ARMHOLE = 0.110      # the armhole band's top edge, an arm share (where the sleeve leaves the vest at the shoulder)
WAVE_Z = 1.236      # the chest's wave on the upper chest, above the bust (the heavy's 1.150 is on a breastplate)


def materials_hm(m):
    part = m["shell_part"]
    tier = m["tier"]
    m["gold"] = m["trim"]
    m["glow"] = part.m("rune")
    m["steel"] = part.m("metal")          # (GM3 step 18: the shell if a metal, else iron, resolved by the item's own shell)
    m["edge_or_gold"] = m["gold"] if tier >= 1 else m["edge"]
    return m


def on_vest(kind):
    """ct13.on_breast's stand-in for the light vest: (x across, z up, e out) -> a built point on the vest's front."""
    lift = LIFT[kind]

    def at(x, z, e=0.0010):
        c = body.TORSO(min(max(z, 0.78), 1.36))[3]
        g0 = light13.vest_g(0.0, z) + lift + e
        p0 = G.trunk_point(z, 0, g0, hull=True)
        r = max(c - p0.y, 0.05)
        theta = math.degrees(math.asin(max(min(x / r, 0.95), -0.95)))
        k = theta / 360 * G.COUNT
        k0 = math.floor(k)
        f = k - k0
        g = light13.vest_g(theta, z) + lift + e
        a = G.trunk_point(z, int(k0) % G.COUNT, g, hull=True)
        b = G.trunk_point(z, int(k0 + 1) % G.COUNT, g, hull=True)
        return L(a.lerp(b, f))
    return at


class on_light_vest:
    """Within it hm13's chest work and hmroyal13's breast filigree lie on the light vest, the wave raised above the bust."""

    def __init__(self, kind):
        self.kind = kind

    def __enter__(self):
        at = on_vest(self.kind)
        self.saved = (ct13.on_breast, hmroyal13.on_plate, hm13.WAVE_Z)
        ct13.on_breast = lambda x, z, e=0.0010: at(x, z, e)
        hmroyal13.on_plate = lambda x, z, e=0.0030, behind=False: at(x, z, e)
        hm13.WAVE_Z = WAVE_Z
        return self

    def __exit__(self, *exc):
        ct13.on_breast, hmroyal13.on_plate, hm13.WAVE_Z = self.saved
        return False


def armholes(m):
    """Broad gold borders round the armholes (from uncommon): a band round the top of each sleeve where it leaves the vest."""
    im = IM("hm.lt-armhole")

    def ring(t, e):
        return arm(ARMHOLE + 0.030 * t, 0.0084 + 0.0012 * math.sin(math.pi * t) + e, count=40)
    G.plate(im, ring, 4, m["gold"], None, (), thick=0.0026)
    K.tube(im, ring(1.0, 0.0006)[0] + ring(1.0, 0.0006)[0][:1], 0.0016, seg=8, mat=m["gold"], caps=False)
    return P(both(im), "arm", 40.0)


def light_cape_at(kind):
    """ct13.cape_at for the light vest: the cape hangs from the shoulders a little outside the vest, not the plate."""
    def cape_at(theta, z, hem, extra=0.0, step=0.010):
        k = int(round(theta / 360 * G.COUNT)) % G.COUNT
        best_r, best_d = 0.0, None
        zz = ct13.CAPE_TOP
        while True:
            za = max(zz, 0.905)
            g = light13.vest_g(theta, min(za, 1.36)) + LIFT[kind] + 0.0080 + 0.006 * smoothstep(ct13.CAPE_TOP, 1.10, za)
            p = G.trunk_point(min(za, 1.36), k, g, hull=True)
            cy = body.TORSO(min(max(za, 0.78), 1.36))[3]
            d = Vector((p.x, p.y - cy, 0.0))
            if d.length > best_r:
                best_r, best_d = d.length, d.normalized()
            if zz <= max(z, 0.905):
                break
            zz = max(zz - step, max(z, 0.905))
        cy = body.TORSO(min(max(max(z, 0.905), 0.78), 1.36))[3]
        below = smoothstep(1.06, hem, z)
        q = Vector((0.0, cy, z)) + best_d * (best_r + extra)
        q += best_d * 0.060 * below + Vector((0.0, 0.070 * below ** 1.2, 0.0))
        return q
    return cape_at


def cape(m, tier, kind):
    saved = ct13.cape_at
    ct13.cape_at = light_cape_at(kind)
    try:
        return hmroyal13.cape(m, tier, over=hm13.cape_over_low, clasp_g=0.0110 + LIFT[kind])
    finally:
        ct13.cape_at = saved


def hem_flames(m, geo, kind):
    """Legendary: gold flames standing along the hem, tall and short in turn, their hearts alight (as the cape's)."""
    out = []

    def place(name, onto, span, count, tall, rule, mirror):
        pitch = span / count
        for i in range(count):
            big = i % 2 == 0
            hgt = tall if big else tall * 0.62
            flat = hm13.gold_flame(m, hgt, pitch * (1.25 if big else 1.0), f"{name}-{i}")
            cx = -span / 2 + pitch * (i + 0.5)
            piece = ct13.wrapped(flat, lambda x, z, cx=cx: onto(cx + x, z))
            out.append(P(both(piece) if mirror else piece, rule, 30.0))
        return out

    if geo["skirt"] is not None:
        sat, hem = geo["skirt"], geo["hem"]
        radius = 0.20
        span = math.radians(160.0) * radius

        def onto(x, z):
            a = 90.0 + math.degrees(x / radius)
            p = sat(hem + 0.006 + z, a, 0.0068)[0]
            q = sat(hem + 0.006 + z, a, 0.0168)[0]
            return p, (q - p).normalized()
        place("hm.lt-hem-flames", onto, span, 7, 0.046, "side-skirt", True)
    else:
        at, bottom = geo["trunk"], geo["bottom"]
        radius = 0.15
        span = 2 * math.pi * radius

        def onto(x, z):
            a = math.degrees(x / radius)
            p = at(bottom + 0.006 + z, a, 0.0040)[0]
            q = at(bottom + 0.006 + z, a, 0.0140)[0]
            return p, (q - p).normalized()
        place("hm.lt-hem-flames", onto, span, 18, 0.042, "trunk", False)
    return out


def apron_vine(m, geo):
    """Epic: the filigree spreading onto the skirt's front panel: the heavy breastplate's lyre (two S-scrolls from its
    middle out and down, a gold bead between their heads) and a small ruby in its lozenge below them."""
    hem = geo["hem"]
    pat = light13.skirt_surface(0.915, hem, light13.VEST_G + 0.0100, legs=0.036, kx=0.5, ky=1.0)
    radius = 0.17

    def onto(x, z):
        return pat(z, math.degrees(x / radius), 0.0060)[0]

    def onto_n(x, z):
        p = pat(z, math.degrees(x / radius), 0.0040)[0]
        q = pat(z, math.degrees(x / radius), 0.0140)[0]
        return p, (q - p).normalized()
    im = IM("hm.lt-apron-filigree")
    lines, _ = hmroyal13.s_scroll((0.024, 0.848), 0.030, 0.0125, -62.0, bow=0.30)
    ml, mb = hmroyal13.mirrored(lines, [])
    hmroyal13.lay(im, lines + ml, [(0.0, 0.884)], onto, m["gold"], radius=0.0050)
    ruby = ct13.wrapped(hm13.ruby_lozenge(m, 0.016, 0.022, "hm.lt-apron-ruby"), lambda x, z: onto_n(x, 0.778 + z))
    return [P(im, "hanging", 30.0), P(ruby, "hanging", 30.0)]


def look_of(kind, m):
    m = materials_hm(m)
    tier = m["tier"]
    gold = tier >= 1
    cover = "hm.cape" if tier >= 2 else "hm.cape-black"
    look = dict(bind=m["gold"] if gold else m["edge"], cover=cover, cover_edge=cover,
                rivet=m["gold"] if gold else m["shell_metal"], buckle=m["gold"] if gold else m["metal"],
                bracer_rim=m["gold"] if gold else m["edge"], broad=1.65 if gold else 1.0)

    def extras(ctx, m, geo):
        out = []
        if tier >= 1:
            if kind != "leather-armor":
                out.append(armholes(m))
            with on_light_vest(kind):
                out += hm13.chest_work(m, tier)
        if tier >= 3:
            out += hmroyal13.vambrace_filigree(m, tier)
            if kind != "leather-armor":
                out += apron_vine(m, geo)
        if tier >= 4:
            out += hem_flames(m, geo, kind)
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
