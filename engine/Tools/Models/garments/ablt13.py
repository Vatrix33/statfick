# ablt13.py: Abyss's light armour (GM3 step 13, the manager's scratch) on light13's frame (Q162-Q168). The user's
# answers (2026-12-14): Q169 a beast's hide: pointed, keeled scales like a reptile's, thorned; the leather dark and
# hide-like with a spined ridge down the back; spikes on the shoulders (the old game's, FA 617) and spined bracers; the
# ladder as its heavy armour's (Q29, Q86): common the bare hide, its ridge and spines; uncommon thorns; rare violet teeth
# along the hems, the violet trim and the slit-pupil eye on the chest; epic the spines and thorns of bone and the
# jagged star and fangs behind the eye; legendary fissures of violet light from the eye, the eye and the ridge alight.
# Q170: the brigandine's cover the forge's Abyss leather, black with a violet cast (as its grips).
import math

from mathutils import Vector

import ab13
import fitkit as G
import itemkit as K
import light13
from arm13 import P
from fitkit import arm, arm_at, both, plate
from itemkit import IM, smoothstep

MAKER = "abyss"


def materials_ab(m):
    tier = m["tier"]
    part = m["shell_part"]
    m["violet"] = m["trim"]
    m["dark"] = part.m("dark")
    m["rune"] = part.m("rune")
    m["bone"] = part.m("accent")
    m["spine"] = m["bone"] if tier >= 3 else m["dark"]
    m["steel"] = m["shell"]
    m["wrap"] = part.m("wrap")
    # the keel's shaded face: a metal shell's tones drawn toward its shadow, a leather's deep (GM3 step 18: a slot, resolved
    # by the item's own shell)
    m["keel"] = part.m("keel")
    return m


def thorn(im, p, out, length, radius, mat, down=0.75):
    """A small thorn from p, leaning down along the surface (a scale's or a strap's)."""
    d = Vector((0.0, 0.0, -1.0))
    d = (d - out * d.dot(out)).normalized()
    ab13.spine(im, p, out * (1.0 - down) + d * down, d, length, radius, mat, curl=0.25, count=7, seg=7, scale=False)


def shoulder_spikes(m, at):
    """Two spikes on each shoulder's slope, one rising back, one standing out (FA 617)."""
    im = IM("ab.lt-shoulder-spikes")
    for z, a, length, radius, up in ((1.349, 58.0, 0.064, 0.0105, 0.85), (1.338, 73.0, 0.050, 0.0088, 0.35)):
        p = at(z, a, 0.0010)[0]
        q = at(z, a, 0.0110)[0]
        out = (q - p).normalized()
        rise = Vector((0.0, 0.35, 1.0)).normalized()
        ab13.spine(im, p, out * (1.0 - up) + rise * up, rise, length, radius, m["spine"], curl=0.35, scale=False)
    return P(both(im), "trunk", 40.0)


def back_ridge(m, at, tier, z_top=1.322, z_low=0.930, n=8, lift=0.0):
    """Down the spine a row of small overlapping shells, each pointed below with a keel and a spine (as the heavy
    armour's back ridge); their keels alight at legendary."""
    shells = IM("ab.lt-ridge")
    sp = IM("ab.lt-ridge-spines")
    step = (z_top - z_low) / n
    for i in range(n):
        z0 = z_top - step * i
        z1 = z0 - step * 1.45
        half = 8.5 - 2.5 * i / max(n - 1, 1)

        def ring(t, e, z0=z0, z1=z1, half=half):
            pts = []
            for j in range(13):
                w = -half + 2 * half * j / 12
                u = (w + half) / (2 * half)
                zz = z0 + (z1 - z0) * t - t * 0.024 * ab13.point(u, 1.2)
                pts.append(at(zz, 180.0 + w, lift + e + 0.0040 * t + 0.0030 * math.sin(math.pi * t) + 0.0040 * ab13.point(u, 2.0))[0])
            return pts, at(z0 + (z1 - z0) * t, 180.0, 0.0)[1]
        plate(shells, ring, 8, m["steel"], None, (), closed=False, thick=0.0030)
        K.tube(shells, ring(1.0, 0.0010)[0], 0.0022, seg=8, mat=m["violet"] if tier >= 2 else m["edge"])
        keel = [ring(t, 0.0012)[0][6] for t in (0.05, 0.35, 0.65, 0.95)]
        K.tube(shells, keel, 0.0018, seg=6, mat=m["rune"] if tier >= 4 else m["dark"])
        p = ring(0.45, 0.0020)[0][6]
        q = ring(0.45, 0.0120)[0][6]
        out = (q - p).normalized()
        ab13.spine(sp, p, out * 0.60 + Vector((0.0, 0.0, 0.80)), Vector((0.0, 0.0, 1.0)), 0.044 - 0.018 * i / max(n - 1, 1),
                   0.0080 - 0.0026 * i / max(n - 1, 1), m["spine"], curl=0.30, scale=False)
    return [P(shells, "trunk", 30.0), P(sp, "trunk", 40.0)]


def bracer_spines(m):
    im = IM("ab.lt-bracer-spines")
    s0, s1 = light13.BRACER
    for share in (0.66, 0.74, 0.82):
        t = (share - s0) / (s1 - s0)
        g = 0.0060 + 0.0018 * smoothstep(0.0, 1.0, t) + 0.0012
        pts, c = arm(share, g, arc=(62.0, 62.0), count=1)
        q, _ = arm(share, g + 0.010, arc=(62.0, 62.0), count=1)
        out = (q[0] - pts[0]).normalized()
        back = -arm_at(share)[1]
        ab13.spine(im, pts[0], out * 0.70 + back * 0.55, back, 0.024 - 0.004 * (share - 0.66) / 0.16, 0.0050, m["spine"], curl=0.35,
                   scale=False)
    return P(both(im), "bone:forearm.{s}", 40.0)


def hem_teeth(m, geo, look_kind):
    """Violet teeth hanging from the hems (rare up)."""
    out = []
    if geo["skirt"] is not None:
        sat, hem = geo["skirt"], geo["hem"]
        im = IM("ab.lt-hem-teeth")
        ab13.teeth(im, lambda s, drop: sat(hem + 0.010 - drop, 6.0 + 168.0 * s, 0.0058)[0], 9, 0.022, m["violet"], closed=False)
        out.append(P(both(im), "side-skirt", 30.0))
        for name, a0, a1 in (("ab.lt-apron-teeth", -24.0, 24.0), ("ab.lt-tail-teeth", 156.0, 204.0)):
            pat = light13.skirt_surface(0.915, hem, light13.VEST_G + 0.0100, legs=0.036, kx=0.5, ky=1.0)
            im = IM(name)
            ab13.teeth(im, lambda s, drop, pat=pat, a0=a0, a1=a1: pat(hem + 0.010 - drop, a0 + (a1 - a0) * s, 0.0058)[0], 3, 0.022,
                       m["violet"], closed=False)
            out.append(P(im, "hanging", 30.0))
    else:
        at, bottom = geo["trunk"], geo["bottom"]
        im = IM("ab.lt-hem-teeth")
        ab13.teeth(im, lambda s, drop: at(bottom + 0.008 - drop, 360.0 * s, 0.0030)[0], 26, 0.022, m["violet"], closed=True)
        out.append(P(im, "trunk", 30.0))
    return out


def look_of(kind, m):
    m = materials_ab(m)
    tier = m["tier"]
    look = dict(bind=m["violet"] if tier >= 2 else m["edge"], cover=m["wrap"], cover_edge=m["dark"], rivet=m["shell_metal"],
                buckle=m["violet"] if tier >= 2 else m["metal"], bracer_rim=m["violet"] if tier >= 2 else m["edge"],
                scale_shape="pointed", scale_count=18, scale_height=0.040, scale_shade=m["keel"])
    if tier >= 1:
        def scale_tip(im, where, r, j, p, n):
            if (j + r // 2) % 2 == 0 and r % 2 == 0:
                thorn(im, p, n, 0.0110, 0.0024, m["spine"])
        look["scale_tip"] = scale_tip

        def rivet_fn(im, p, n, index):
            if index % 3 == 0:
                ab13.spine(im, p, n, Vector((0.0, 0.0, -1.0)), 0.0085, 0.0030, m["spine"], curl=0.20, count=6, seg=7, scale=False)
            else:
                K.bead(im, p, 0.0031, m["shell_metal"], seg=8)
        look["rivet_fn"] = rivet_fn

    def extras(ctx, m, geo):
        out = []
        at = geo["trunk"]
        out.append(shoulder_spikes(m, at))
        # the ridge's last point just above the belt
        out += back_ridge(m, at, tier, z_low=1.023 if kind == "leather-armor" else 1.051,
                          lift={"scale-armor": 0.0062, "brigandine": 0.0040}.get(kind, 0.0010))
        out.append(bracer_spines(m))
        if tier >= 2:
            lift = {"scale-armor": 0.0105, "brigandine": 0.0070}.get(kind, 0.0030)
            out.append(ab13.coat_eye(m, tier, lambda d, z: light13.vest_g(d, z) + lift, zc=1.228, size=0.058))   # the upper chest, above the bust
            out += hem_teeth(m, geo, kind)
        if kind == "leather-armor" and tier >= 1:
            # thorns along the strap across the chest
            im = IM("ab.lt-strap-thorns")
            for i in range(7):
                s = (i + 0.5) / 7
                a = 58.0 + (-46.0 - 58.0) * s
                z = 1.338 + (0.930 - 1.338) * s
                p = at(z, a, 0.0090)[0]
                q = at(z, a, 0.0190)[0]
                thorn(im, p, (q - p).normalized(), 0.012, 0.0028, m["spine"], down=0.45)
            out.append(P(im, "trunk", 40.0))
        return out
    look["extras"] = extras
    return look


TYPES = {k: (lambda ctx, tier, k=k: light13.build(k, tier, ctx, MAKER, look_of)) for k in ("scale-armor", "brigandine", "leather-armor")}


def outfit(kind, tier, ctx):
    out = []
    for one in kind.split("+"):
        out += TYPES[one](ctx, tier)
    return out
