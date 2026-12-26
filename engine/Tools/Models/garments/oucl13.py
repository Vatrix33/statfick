# oucl13.py: Outlaw's clothing (GM3 step 13, the manager's scratch) on cloth13's frame. The user's answers (2026-12-16):
# Q249 a ragged road bandit: worn, patched cloth with big crude stitches, a tattered half-cape over one shoulder, the red
# rag scarf, rope and crossed belts with pouches, rag-wrapped forearms, lopsided on purpose; Q250 hems torn and uneven, some
# tears mended with crude stitches; Q251 the women in trousers as the men, patched, the knees mended, worn boots bound in
# rope; Q252 the ladder its armour's, in cloth: common patches, rope and rags; uncommon more stitching, lashings and nail
# studs; rare fangs and feathers on cords; epic a noble's gold chain and a blue silk sash; legendary a looted charm that
# glows; Q253 the half-cape drab canvas, patched, the scarf the only bright spot; Q254 patches of odd leather and cloth.
import math
import random
import zlib

from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

import body
import cloth13 as C
import ct13
import ctcl13 as CT
import eltcl13 as EC
import fitkit as G
import itemkit as K
import oult13 as OL
from arm13 import P
from bblt13 import arm_metres
from elt13 import lump, ribbon, spline
from fitkit import L, both
from itemkit import IM, smoothstep

MAKER = "outlaw"
UP = Vector((0.0, 0.0, 1.0))
K.material("ol.canvas-in", "#6b6152", "#453d32", band=0.30)
K.material("ol.boot", "#6a4f3b", "#3c2b1f", band=0.30)
K.material("ol.belt", "#54402f", "#2f2218", band=0.30)
K.material("ol.pouch", "#7d5f42", "#4a3625", band=0.30)
K.material("ol.thread", "#d8c79c", "#a08a5c", band=0.30)
K.material("ol.red-deep", "#6d2a20", "#471810", band=0.30)

FLARE = {"robe": 0.55, "coat": 0.24, "garb": 0.10}
TRIM_AT = {"robe": (0.088, 0.108), "coat": (0.072, 0.089), "garb": (0.052, 0.063)}    # the crooked trim band over the torn edge
TEAR = {"robe": (0.076, 0.052), "coat": (0.062, 0.042), "garb": (0.044, 0.030)}       # how deep the tears go, a tongue's width
SLEEVE = {"robe": 0.850, "coat": 0.660, "garb": 0.740}                                # the torn sleeves' end (arm share)


def rng_of(*keys):
    return random.Random(zlib.crc32(repr(keys).encode()))


# ------------------------------------------------------------------------------------------------ torn edges, stitches

def torn(rng, length, depth, wide, step):
    """A torn edge along `length`: [(x, how far up from the lowest)]: no two pieces alike, long frayed stretches, hanging
    points and slanting strips between notches and a few deep tears, points no further apart than `step`."""
    pts, x, last = [(0.0, depth * rng.uniform(0.15, 0.40))], 0.0, ""
    while x < length - wide * 0.40:
        what = rng.choice([k for k in ("frayed", "frayed", "point", "slant", "slant", "tear") if k != last or k == "frayed"])
        last = what
        w = wide * {"frayed": rng.uniform(1.3, 2.4), "point": rng.uniform(0.55, 0.95), "slant": rng.uniform(0.8, 1.6), "tear": rng.uniform(0.30, 0.42)}[what]
        w = min(w, length - x)
        if length - x - w < wide * 0.40:
            w = length - x
        h0 = pts[-1][1]
        if what == "frayed":                              # an uneven line with small nicks
            level, n = depth * rng.uniform(0.08, 0.42), max(3, int(w / (wide * 0.36)))
            shape = [((k + 0.5) / n, level + depth * rng.uniform(-0.07, 0.09)) for k in range(n)] + [(1.0, level + depth * rng.uniform(0.10, 0.22))]
        elif what == "point":
            shape = [(0.18, h0 * 0.55), (0.50 + rng.uniform(-0.14, 0.14), 0.0), (0.86, depth * 0.34), (1.0, depth * rng.uniform(0.40, 0.62))]
        elif what == "slant":                             # a strip cut at a slant, either way
            lo, hi = depth * rng.uniform(0.0, 0.14), depth * rng.uniform(0.46, 0.78)
            shape = [(0.07, lo), (0.30, lo + (hi - lo) * 0.22), (0.62, lo + (hi - lo) * 0.64), (1.0, hi)]
            if rng.random() < 0.5:
                shape = [(0.10, hi), (0.42, lo + (hi - lo) * 0.60), (0.74, lo + (hi - lo) * 0.18), (0.93, lo), (1.0, lo + depth * 0.16)]
        else:                                             # a deep narrow tear
            lo = depth * rng.uniform(0.12, 0.30)
            shape = [(0.12, lo), (0.46, depth * rng.uniform(0.88, 1.0)), (0.60, depth * 0.90), (1.0, lo + depth * 0.04)]
        pts += [(x + w * f, min(max(h, 0.0), depth)) for f, h in shape]
        x += w
    pts[-1] = (length, depth * rng.uniform(0.15, 0.40))
    out = [pts[0]]
    for (x0, h0), (x1, h1) in zip(pts, pts[1:]):
        n = max(1, int(math.ceil((x1 - x0) / step)))
        out += [(x0 + (x1 - x0) * k / n, h0 + (h1 - h0) * k / n) for k in range(1, n + 1)]
    return out


def edge_up(line, x):
    for (x0, h0), (x1, h1) in zip(line, line[1:]):
        if x <= x1:
            return h0 + (h1 - h0) * (x - x0) / max(x1 - x0, 1e-9)
    return line[-1][1]


def stitch(im, on, u0, v0, u1, v1, mat, r=0.0013):
    """One crude stitch on a surface: on(u, v, e) -> (point, normal)."""
    pts = [on(u0 + (u1 - u0) * f, v0 + (v1 - v0) * f, e)[0] for f, e in ((0.0, -0.0004), (0.25, 0.0011), (0.75, 0.0011), (1.0, -0.0004))]
    K.tube(im, pts, r, seg=6, mat=mat)


def crosses(im, on, u0, v0, u1, v1, count, size, mat, rng):
    """Cross stitches along a line (u, v in metres on the surface)."""
    length = math.hypot(u1 - u0, v1 - v0)
    t = ((u1 - u0) / length, (v1 - v0) / length)
    w = (-t[1], t[0])
    for k in range(count):
        f = (k + 0.5) / count
        u, v = u0 + (u1 - u0) * f, v0 + (v1 - v0) * f
        s = size * rng.uniform(0.85, 1.2)
        for way in (1, -1):
            a = (u - w[0] * s - t[0] * s * 0.62 * way, v - w[1] * s - t[1] * s * 0.62 * way)
            b = (u + w[0] * s + t[0] * s * 0.62 * way, v + w[1] * s + t[1] * s * 0.62 * way)
            stitch(im, on, a[0], a[1], b[0], b[1], mat)


def patch(im, on, w, h, mat, seed, thread="ol.thread", size=0.0052):
    """A rough patch sewn on a surface round its origin with crude stitches across its edges: on(u, v, e)."""
    rng = rng_of("patch", seed)
    j = lambda f: rng.uniform(-f, f)
    corners = [(-w / 2 + j(0.006), -h / 2 + j(0.006)), (w / 2 + j(0.006), -h / 2 + j(0.006)), (w / 2 + j(0.006), h / 2 + j(0.006)), (-w / 2 + j(0.006), h / 2 + j(0.006))]
    flat = IM("patch")
    outline = []
    for a, b in zip(corners, corners[1:] + corners[:1]):                # its sides a little uneven
        outline += [a] + [(a[0] + (b[0] - a[0]) * f + j(0.0018), a[1] + (b[1] - a[1]) * f + j(0.0018)) for f in (0.33, 0.67)]
    K.slab(flat, outline, 0.0012, 0.0004, mat=mat, y=-0.0006)
    im.merge(ct13.wrapped(flat, lambda x, z: on(x, z, 0.0004)))
    for a, b in zip(corners, corners[1:] + corners[:1]):
        length = math.hypot(b[0] - a[0], b[1] - a[1])
        t = ((b[0] - a[0]) / length, (b[1] - a[1]) / length)
        w_ = (-t[1], t[0])                                              # (toward the patch's middle)
        n = max(2, round(length / 0.0150))
        for k in range(n):
            f = (k + 0.5) / n + j(0.05)
            u, v, lean = a[0] + (b[0] - a[0]) * f, a[1] + (b[1] - a[1]) * f, j(0.35)
            s = size * rng.uniform(0.85, 1.15)
            stitch(im, lambda uu, vv, e: on(uu, vv, e + 0.0008), u - w_[0] * s + t[0] * s * lean, v - w_[1] * s + t[1] * s * lean,
                   u + w_[0] * s - t[0] * s * lean, v + w_[1] * s - t[1] * s * lean, thread)


def about(on, a, z):
    """on(u, v, e) round a spot of a surface given as on(a degrees, z, e) -> (point, normal), metres across and up."""
    p = on(a, z, 0.0)[0]
    q = on(a + 2.0, z, 0.0)[0]
    per = 2.0 / max((q - p).length, 1e-6)
    return lambda u, v, e: on(a + u * per, z + v, e)


# ------------------------------------------------------------------------------------------------ the torn skirts

def skirts(m, kind, top, hem, at):
    """The garment's skirt, as the frame's (halves beside the thighs, a panel before and behind, the coat open at the
    front), its edge torn into tongues, each side its own, a trim band sewn on crookedly above the tears."""
    span = EC.SPAN[kind]
    b0, b1 = TRIM_AT[kind]
    depth, wide = TEAR[kind]
    inside = 0.0045 if kind == "coat" else 0.0030
    step = {"garb": 0.008, "coat": 0.010, "robe": 0.016}[kind]
    col = {"garb": 0.0052, "coat": 0.0068, "robe": 0.0110}[kind]
    inner_low = {"robe": 0.560, "garb": 0.800, "coat": 9.0}[kind]
    opens = kind == "coat"
    mean = body.TORSO(C.HIP)[3]
    out = {}

    def crook(a):
        s = {"robe": 1.0, "coat": 0.75, "garb": 0.45}[kind]
        return s * (0.0065 * math.sin(math.radians(a * 3.0 + 40.0)) + 0.0035 * math.sin(math.radians(a * 7.0)))
    pieces = [("side-left", 4.0, 176.0, 0.0), ("side-right", -176.0, -4.0, 0.0)]
    if not opens:
        pieces.append(("front", -span, span, C.PANEL_OFF))
    pieces.append(("back", 180.0 - span, 180.0 + span, C.PANEL_OFF + (C.BACK_OFF if opens else 0.0)))
    for name, a0, a1, off in pieces:
        im = IM(f"cl.{kind}-skirt-{name}")

        def angle(z, u, name=name, a0=a0, a1=a1):
            if opens and name == "side-left":
                s = a0 + C.coat_opening(z)
                return s + (a1 - s) * u
            if opens and name == "side-right":
                s = a1 - C.coat_opening(z)
                return a0 + (s - a0) * u
            return a0 + (a1 - a0) * u
        low = [at(hem + 0.02, angle(hem + 0.02, i / 60), 0.0)[0] for i in range(61)]
        run = [0.0]
        for p, q in zip(low, low[1:]):
            run.append(run[-1] + (q - p).length)
        line = torn(rng_of(kind, name), run[-1], depth, wide, col)

        def share(x, run=run):
            i = min(next((k for k in range(60) if run[k + 1] >= x - 1e-9), 59), 59)
            return (i + (x - run[i]) / max(run[i + 1] - run[i], 1e-9)) / 60
        us = [share(x) for x, _ in line]
        ups = [h for _, h in line]
        n = max(8, int((top - hem - b1) / step))
        levels = []                                       # (height rule of the column, lift, material below it)
        for i in range(n + 1):
            levels.append((lambda j, f=i / n: top + (hem + b1 + 0.0006 + crook(angle(hem, us[j])) * smoothstep(0.35, 1.0, f) - top) * f, 0.0, "cloth"))
        levels[-1] = levels[-1][:2] + ("cloth",)
        levels.append((lambda j: hem + b1 + crook(angle(hem, us[j])), 0.0014, "trim"))
        levels.append((lambda j: hem + (b0 + b1) / 2 + crook(angle(hem, us[j])), 0.0016, "trim"))
        levels.append((lambda j: hem + b0 + crook(angle(hem, us[j])), 0.0014, "cloth"))
        for k in range(6):
            levels.append((lambda j, f=k / 5: (hem + b0 - 0.0006 + crook(angle(hem, us[j]))) * (1 - f) + (hem + ups[j]) * f, 0.0, "cloth"))

        def row(level, e):
            pts = []
            for j, u in enumerate(us):
                z = level[0](j)
                pts.append(at(z, angle(z, u), C.panel_e(z, off, top) + e)[0])
            return pts
        o = [im.add(row(lv, lv[1])) for lv in levels]
        i_ = [im.add(row(lv, -inside)) for lv in levels]
        for k in range(len(levels) - 1):
            im.bridge(o[k], o[k + 1], m["trim"] if levels[k][2] == "trim" else m["weave"], closed=False)
            im.bridge(i_[k + 1], i_[k], m["weave"] if levels[k][0](0) > inner_low else m["lining"], closed=False)
        im.bridge(i_[0], o[0], m["weave"], closed=False)
        im.bridge(o[-1], i_[-1], m["weave"], closed=False)
        im.bridge([x[0] for x in i_], [x[0] for x in o], m["weave"], closed=False)
        im.bridge([x[-1] for x in o], [x[-1] for x in i_], m["weave"], closed=False)
        if m["braid"]:
            cs, ns = [], []
            for u in (i / (len(us) * 2) for i in range(len(us) * 2 + 1)):
                z = hem + (b0 + b1) / 2 + crook(angle(hem, u))
                p, nn = C.on_surface(at, z, angle(z, u), C.panel_e(z, off, top) + 0.0016)
                cs.append(p)
                ns.append(nn)
            C.braid(im, cs, ns, (b1 - b0) / 2, m)
        if opens and name != "back":                      # the opening's edge, banded down from the waist
            first = name == "side-left"
            end = hem + ups[0 if first else -1] + 0.004
            zs = [top - 0.012 + (end - top + 0.012) * i / 40 for i in range(41)]
            pts = [C.on_surface(at, z, angle(z, 0.0) + 1.2 if first else angle(z, 1.0) - 1.2, off) for z in zs]
            C.band(im, [p for p, _ in pts], [nn for _, nn in pts], 0.0060, m)
        # two of its tears mended: a dark slit up from the trim, crude crosses over it
        rng = rng_of(kind, name, "mend")

        def on(a, z, e, off=off):
            return C.on_surface(at, z, a, C.panel_e(z, off, top) + e)
        spots = {"robe": {"side-left": (0.30, 0.72), "side-right": (0.36, 0.80), "front": (0.66,), "back": (0.40,)},
                 "coat": {"side-left": (0.46,), "side-right": (0.30, 0.74), "back": (0.62,)},
                 "garb": {"side-left": (0.52,), "side-right": (0.36,), "front": (0.60,), "back": (0.34,)}}[kind].get(name, ())
        tall = {"robe": 0.074, "coat": 0.060, "garb": 0.036}[kind]
        for u in spots:
            z = hem + b1 + 0.004 + crook(angle(hem, u))
            spot = about(on, angle(z, u), z)
            lean = rng.uniform(-0.012, 0.012)
            K.tube(im, [spot(lean * f + 0.002 * math.sin(9.0 * f), tall * f, 0.0003)[0] for f in (i / 12 for i in range(13))],
                   [0.0016 * (1 - f) ** 0.6 + 0.0004 for f in (i / 12 for i in range(13))], seg=6, mat=m["weave_deep"])
            crosses(im, spot, 0.0, 0.004, lean, tall * 0.94, {"robe": 5, "coat": 4, "garb": 3}[kind], 0.0052, "ol.thread", rng)
        out[name] = (im, on)
    return out


# ------------------------------------------------------------------------------------------------ sleeves, rags

def arm_on(g_of):
    """on(theta, s, e) of the left arm grown by g_of(s)(theta)."""
    def on(a, s, e):
        g = g_of(s)
        p = G.arm(s, g(a) + e, arc=(a, a), count=1)[0][0]
        q = G.arm(s, g(a) + e + 0.010, arc=(a, a), count=1)[0][0]
        return p, (q - p).normalized()
    return on


def arm_spot(on, theta, s):
    """on(u, v, e) round a spot of the arm: metres across, and up the arm."""
    p, q = on(theta, s, 0.0)[0], on(theta + 4.0, s, 0.0)[0]
    per, metres = 4.0 / max((q - p).length, 1e-6), arm_metres(s)
    return lambda u, v, e: on(theta + u * per, s - v / metres, e)


def sleeves(m, kind, tier):
    """The sleeves as the frame's, torn off ragged at the end (each its own way), a trim band above the tears; a patch at
    the right elbow, uncommon a crude seam down the left."""
    s0, s1 = 0.030, SLEEVE[kind]
    metres = arm_metres(s1 - 0.03)
    depth = {"robe": 0.046, "coat": 0.026, "garb": 0.042}[kind]
    cols, rows = 72, 30
    on = arm_on(lambda s: C.sleeve_g(kind, s))
    whole = IM(f"cl.{kind}-sleeve")
    for side in ("left", "right"):
        im = IM(f"cl.{kind}-sleeve")
        around = [on(360.0 * j / cols, s1, 0.0)[0] for j in range(cols + 1)]
        run = [0.0]
        for p, q in zip(around, around[1:]):
            run.append(run[-1] + (q - p).length)
        line = torn(rng_of(kind, "sleeve", side), run[-1], depth, 0.034 if kind != "coat" else 0.022, 0.006)
        ends = [s1 - edge_up(line, x) / metres for x in run[:-1]]

        def ring(t, e):
            pts = []
            for j in range(cols):
                a = 360.0 * j / cols
                s = s0 + (ends[j] - s0) * t
                pts.append(G.arm(s, C.sleeve_g(kind, s)(a) + e, arc=(a, a), count=1)[0][0])
            return pts
        ts = [i / (rows - 7) * 0.86 for i in range(rows - 6)] + [0.86 + 0.14 * (i + 1) / 6 for i in range(6)]
        C.layered(im, [ring(t, 0.0) for t in ts], [ring(t, -C.THICK) for t in ts], m["weave"], lambda t: m["lining"] if t > 0.45 else m["weave"])
        sb = s1 - (depth + {"robe": 0.020, "coat": 0.012, "garb": 0.018}[kind]) / metres
        cs, ns = [], []
        for j in range(91):
            a = 360.0 * j / 90
            p, nn = on(a, sb + 0.006 * math.sin(math.radians(a * 2 + 30)), 0.0)
            cs.append(p)
            ns.append(nn)
        C.band(im, cs, ns, 0.0070 if kind != "coat" else 0.0050, m)
        if side == "right":
            patch(im, arm_spot(on, 84.0, 0.440), 0.052, 0.060, "ol.cloth-green", (kind, "elbow"))
        elif tier >= 1:                                   # a seam of crosses down the outside of the left sleeve
            spot = arm_spot(on, -38.0, 0.30)
            crosses(im, spot, 0.0, 0.060, 0.004, -0.060, 7, 0.0054, "ol.thread", rng_of(kind, "seam"))
        whole.merge(im if side == "left" else im.mirrored())
    return P(whole, "arm", 40.0)


def wound(im, on, v0, v1, pitch, half, mat, start=-150.0, seed=0):
    """Rags wound round a limb in an uneven spiral from v0 to v1: on(theta, v, e), `pitch` per turn in v."""
    turns = abs(v1 - v0) / pitch
    n = int(turns * 36)
    cs, ns = [], []
    for i in range(n + 1):
        f = i / n
        v = v0 + (v1 - v0) * f + pitch * 0.16 * math.sin(2 * math.pi * turns * f * 0.37 + seed)
        a = start + 360.0 * turns * f
        p, nn = on(a, v, 0.0008 * math.sin(11.0 * f * turns + seed))
        q = on(a, v + (0.004 if v1 > v0 else -0.004), 0.0)[0]
        along = (q - p).normalized()
        cs.append(p)
        ns.append((nn - along * 0.13).normalized())       # (each turn lies over the one before: tilted a little)
    ribbon(im, cs, ns, [half * (1 + 0.16 * math.sin(2.3 * i / 9 + seed)) for i in range(n + 1)], 0.0009, mat, seg=8)


def forearm_rags(m, kind, tier):
    """Rags wound round both forearms to the wrist, over the coat's fitted sleeve or under the wide ones; uncommon rope bound
    criss-cross over them."""
    s0, s1 = (0.640 if kind != "robe" else 0.700), 0.896
    base = 0.0040 if kind != "coat" else 0.0034

    def g_of(s):
        return lambda a: base
    on = arm_on(g_of)
    im = IM("ol.rags")
    core = [G.arm(s0 + (s1 - 0.006 - s0) * i / 14, base - 0.0012, count=36)[0] for i in range(15)]
    made = [im.add(r) for r in core]
    for a, b in zip(made, made[1:]):
        im.bridge(a, b, "ol.rag")
    wound(im, on, s0 + 0.012, s1 - 0.012, 0.0150 / arm_metres(0.77), 0.0105, "ol.rag")
    # a loose end at the wrist
    p, nn = on(206.0, s1 - 0.030, 0.0016)
    down = OL.arm_down(s1 - 0.030)
    ribbon(im, [p + down * (0.0052 * k) + nn * (0.0011 * k * k) for k in range(8)], [nn] * 8, 0.0070, 0.0009, "ol.rag", seg=8)
    out = [P(both(im), "bone:forearm.{s}", 30.0)]
    if tier >= 1:
        cords = IM("ol.rag-rope")
        for start, way in ((0.0, 1), (180.0, -1)):
            pts = [on(start + way * 540.0 * i / 72, s0 + 0.030 + (s1 - s0 - 0.066) * i / 72, 0.0034)[0] for i in range(73)]
            OL.rope(cords, pts, 0.0022, m["hemp"])
        out.append(P(both(cords), "bone:forearm.{s}", 30.0))
    return out


def arm_rope(m, kind):
    """Uncommon up: rope wound three times round the right upper arm, knotted outside."""
    s0, s1, r = 0.168, 0.222, 0.0034
    on = arm_on(lambda s: C.sleeve_g(kind, s))
    im = IM("ol.arm-rope")
    OL.rope(im, [on(1080.0 * i / 120, s0 + (s1 - s0) * i / 120, r + 0.0003)[0] for i in range(121)], r, m["hemp"])
    p, n = on(8.0, (s0 + s1) / 2, 2 * r)
    OL.knot_and_ends(im, p, n, OL.arm_down(0.2), r, m["hemp"], ends=(0.042, 0.030))
    return P(im.mirrored(), "arm", 30.0)


def arm_trophies(m, kind):
    """Rare up: a cord round the right upper arm under the rope, fangs and feathers hanging from it."""
    on = arm_on(lambda s: C.sleeve_g(kind, s))
    im, rng = IM("ol.arm-trophies"), random.Random(7)
    K.tube(im, [on(360.0 * i / 60, 0.246 + 0.012 * math.cos(math.radians(360.0 * i / 60)), 0.0016)[0] for i in range(61)], 0.0018, seg=6, mat=m["dark"])
    for theta, what in ((-58.0, "feather"), (-34.0, "fang"), (-12.0, "feather"), (12.0, "fang"), (36.0, "feather")):
        p, n = on(theta, 0.246 + 0.012 * math.cos(math.radians(theta)), 0.0030)
        down = OL.arm_down(0.25)
        down = (down - n * down.dot(n)).normalized()
        K.bead(im, p, 0.0030, m["hemp"], seg=8)
        if what == "fang":
            OL.fang(im, p + down * 0.0020 + n * 0.0026, down, n, 0.044, m["bone"], rng)
        else:
            OL.feather(im, p + down * 0.0016 + n * 0.0014, down, n, 0.078, m, rng)
    return P(im.mirrored(), "arm", 30.0)


# ------------------------------------------------------------------------------------------------ the half-cape

def cape_edge(degrees):
    """The half-cape's lower edge round the left shoulder (its tongues' middle)."""
    a = abs(((degrees + 180.0) % 360.0) - 180.0)
    keys = ((0.0, 1.128), (40.0, 1.128), (90.0, 1.158), (130.0, 1.096), (180.0, 1.032))
    for (a0, z0), (a1, z1) in zip(keys, keys[1:]):
        if a <= a1:
            return z0 + (z1 - z0) * smoothstep(a0, a1, a)
    return keys[-1][1]


def cape_from(t):
    """Its front edge (degrees), a share t down it, falling back from the collarbone."""
    return 15.0 + 25.0 * smoothstep(0.15, 1.0, t) ** 1.2


def cape_to(t):
    """Its back edge, past the middle of the back, slanting in."""
    return 226.0 - 24.0 * smoothstep(0.0, 1.0, t)


class Half(CT.Mantle):
    """The Church's short cape's surface, for a cape over the left shoulder only."""

    def own(self, call, *args):
        saved = CT.edge_z
        CT.edge_z = cape_edge
        try:
            return call(*args)
        finally:
            CT.edge_z = saved

    def tuck(self, parts, kind, deep_by=0.0040):
        for part_ in parts:
            im = part_.get("im")
            if im is None or im.name not in (f"cl.{kind}-body", f"cl.{kind}-sleeve"):
                continue
            normals = [Vector() for _ in im.v]
            for f in im.f:
                a, b, c = (im.v[i] for i in f[:3])
                n = (b - a).cross(c - a)
                for i in f:
                    normals[i] += n
            for i, p in enumerate(im.v):
                deg = math.degrees(math.atan2(p.x, -(p.y - self.cy))) % 360.0
                z = G.unlift(p.z)
                deep = smoothstep(0.012, 0.045, z - cape_edge(deg)) * smoothstep(38.0, 54.0, deg) * smoothstep(204.0, 190.0, deg)
                if deep <= 0.0 or z > C.neck_z(deg) - 0.012 or normals[i].length < 1e-12 or math.hypot(p.x, p.y - self.cy) <= 0.055:
                    continue
                n = normals[i].normalized()
                out = Vector((math.sin(math.radians(deg)), -math.cos(math.radians(deg)), 0.6))
                im.v[i] = p + (n if n.dot(out) < 0 else -n) * deep_by * deep

    def push(self, p, gap):
        return self.own(super().push, p, gap)


CAPE = [None]
CAPE_T = 0.0022


def half_cape(m, tier):
    """The tattered half-cape (Q249, Q253): drab canvas over the left shoulder, its edge torn, patched."""
    s = CAPE[0]
    im = IM("ol.half-cape")
    n = 60
    edge = [s.at(cape_from(1.0) + (cape_to(1.0) - cape_from(1.0)) * i / n, 0.0)[0] for i in range(n + 1)]
    edge = []
    for i in range(n + 1):
        a = cape_from(1.0) + (cape_to(1.0) - cape_from(1.0)) * i / n
        edge.append(s.at(a, s.length_to(a, cape_edge(a)))[0])
    run = [0.0]
    for p, q in zip(edge, edge[1:]):
        run.append(run[-1] + (q - p).length)
    depth = 0.056
    line = torn(rng_of("cape"), run[-1], depth, 0.046, 0.0085)

    def share(x):
        i = min(next((k for k in range(n) if run[k + 1] >= x - 1e-9), n - 1), n - 1)
        return (i + (x - run[i]) / max(run[i + 1] - run[i], 1e-9)) / n
    rows, level = 34, 27

    def spot(t, u, down, e):
        a = cape_from(t) + (cape_to(t) - cape_from(t)) * u
        full = s.length_to(a, cape_edge(a))
        return s.at(a, (full - 0.030) * t + down, e)

    def column(u, up, e):
        out = []
        for i in range(rows + 1):
            t = min(i / level, 1.0)
            down = 0.0 if i <= level else (0.030 + depth * 0.40 - up) * (i - level) / (rows - level)
            out.append(spot(t, u, down, e)[0])
        return out
    outer = [column(share(x), up, CAPE_T) for x, up in line]
    under = [column(share(x), up, 0.0) for x, up in line]
    C.layered(im, [[c[i] for c in outer] for i in range(rows + 1)], [[c[i] for c in under] for i in range(rows + 1)], "ol.canvas", "ol.canvas-in", closed=False)

    def on(u, v, e, a=0.0, down=0.0):
        """Round a spot (a degrees, a length down the cape): metres across and up."""
        p = s.at(a, down, 0.0)[0]
        q = s.at(a + 2.0, down, 0.0)[0]
        return s.at(a + u * 2.0 / max((q - p).length, 1e-6), down - v, CAPE_T + e)
    for k, (a, f, w, h, mat) in enumerate(((64.0, 0.44, 0.050, 0.054, "ol.hide-a"), (118.0, 0.66, 0.058, 0.052, "ol.cloth-blue"), (172.0, 0.60, 0.060, 0.066, "ol.hide-b"))):
        down = s.length_to(a, cape_edge(a)) * f
        patch(im, lambda u, v, e, a=a, down=down: on(u, v, e, a, down), w, h, mat, ("cape", k))
    # a tear up from the edge behind the shoulder, mended
    a = 146.0
    down = s.length_to(a, cape_edge(a)) - 0.020
    spot_ = lambda u, v, e: on(u, v, e, a, down)
    K.tube(im, [spot_(0.003 * math.sin(7.0 * f), 0.070 * f, 0.0003)[0] for f in (i / 12 for i in range(13))], [0.0018 * (1 - f) + 0.0005 for f in (i / 12 for i in range(13))],
           seg=6, mat="ol.canvas-in")
    crosses(im, spot_, 0.0, 0.004, 0.002, 0.066, 4, 0.0056, "ol.thread", rng_of("cape-mend"))
    if tier >= 1:                                         # its front edge whipped with big stitches
        for i in range(9):
            t = 0.16 + 0.80 * i / 8
            a = cape_from(t)
            full = (s.length_to(a, cape_edge(a)) - 0.030) * t
            whip = lambda u, v, e, a=a, full=full: on(u, v, e, a, full)
            stitch(im, whip, 0.0010, 0.0040, 0.0110, -0.0040, "ol.thread", 0.0015)
    return P(im, "mantle", 40.0)


def under_cape(a, z, more):
    """Whether a spot of the chest lies more than `more` degrees in under the half-cape's front edge."""
    return a > cape_from(min(max((1.335 - z) / 0.215, 0.0), 1.0)) + more


def chest_path():
    """The rope that holds the half-cape: from its front edge at the collarbone across the chest, under the right arm and up
    the back to its back edge: [(degrees, height)]."""
    keys = [(19.0, 1.290), (4.0, 1.262), (-24.0, 1.208), (-56.0, 1.166), (-90.0, 1.150), (-118.0, 1.170), (-140.0, 1.212), (-150.0, 1.240)]
    return spline(keys, 90)


def cape_rope(m):
    im, r = IM("ol.cape-rope"), 0.0046
    cs, ns = [], []
    for a, z in chest_path():
        p, n = C.torso_at(z, a, 0.0)
        cs.append(p)
        ns.append(n)
    ps = C.bridged(cs, ns, reach=0.060)
    for _ in range(6):
        ps = [ps[0]] + [(a + 2 * b + c) / 4 for a, b, c in zip(ps, ps[1:], ps[2:])] + [ps[-1]]
    pts = []
    for c, p, n in zip(cs, ps, ns):
        d = max((p - c).dot(n), 0.0)
        pts.append(c + n * (d + r + 0.0022))
    OL.rope(im, pts, r, m["hemp"])
    p, n = C.torso_at(1.2675, 7.0, r + 0.005)
    OL.knot_and_ends(im, p, n, (Vector((-0.25, 0.0, -1.0)) - n * Vector((-0.25, 0.0, -1.0)).dot(n)).normalized(), r, m["hemp"], ends=(0.066, 0.048))
    return P(im, "trunk", 30.0), pts


# ------------------------------------------------------------------------------------------------ the scarf

KNOT = -40.0


def roll(im, centres, outs, rx, rz, mat, deep, seed=0.0):
    """A wound scarf: a loose roll of cloth along a closed line, `outs` away from the neck, its folds winding round it."""
    n, seg = len(centres), 28
    rings = []
    for i in range(n):
        t = (centres[(i + 1) % n] - centres[i - 1]).normalized()
        d = (outs[i] - t * outs[i].dot(t)).normalized()
        w = t.cross(d)
        a = 2 * math.pi * i / n
        ring = []
        for k in range(seg):
            f = 2 * math.pi * k / seg
            groove = max(0.0, math.cos(1.5 * (f - a * 1.0 - seed) + 0.6 * math.sin(a * 2 + seed))) ** 10
            s = (1.0 + 0.07 * math.sin(a * 5 + seed) + 0.05 * math.sin(a * 9 + 2.0)) * (1 - 0.20 * groove)
            ring.append(centres[i] + w * (math.cos(f) * rz(i) * s) - d * (math.sin(f) * rx(i) * s))
        rings.append(im.add(ring))
    for a, b in zip(rings, rings[1:] + rings[:1]):
        im.bridge(a, b, mat)


def rag_end(im, spots, half, mat, deep, seed):
    """A ragged strip of the scarf lying along spots [(point, normal)], its foot torn."""
    rng = rng_of("rag", seed)
    cols = 9
    n = len(spots)
    ups = [0.026 * h for h in (0.10, 0.0, 0.35, 1.0, 0.30, 0.05, 0.60, 0.22, 0.45)]
    if rng.random() < 0.5:
        ups.reverse()
    rows = {0: [], 1: []}
    for layer in (0, 1):
        for i in range(n):
            row = []
            for j in range(cols):
                x = -1 + 2 * j / (cols - 1)
                f = i * (1 - ups[j] / ((n - 1) * (spots[1][0] - spots[0][0]).length) * smoothstep(0.5, 1.0, i / (n - 1)))
                k = min(int(f), n - 2)
                p, nn = spots[k][0].lerp(spots[k + 1][0], f - k), spots[k][1].lerp(spots[k + 1][1], f - k).normalized()
                t = (spots[k + 1][0] - spots[k][0]).normalized()
                w = t.cross(nn).normalized()
                h = half * (0.62 + 0.38 * smoothstep(0.0, 0.5, i / (n - 1)))
                bow = 0.0030 * math.cos(x * 4.2 + seed) * smoothstep(0.0, 0.3, i / (n - 1))
                row.append(p + w * (x * h) + nn * (0.0034 + bow - 0.0016 * layer))
            rows[layer].append(row)
    C.layered(im, rows[0], rows[1], mat, deep, closed=False)


def scarf(m):
    """The red rag scarf wound loosely round the neck over the half-cape's edge, knotted at the right of the neck, two torn
    ends hanging on the chest."""
    im = IM("ol.scarf")
    n = 108
    cs, outs = [], []
    for i in range(n):
        a = 360.0 * i / n
        z = C.neck_z(a) + 0.004 - 0.010 * G.front(a, 1.6)
        p, nn = C.torso_at(min(z, 1.351), a, 0.0)
        d = Vector((math.sin(math.radians(a)), -math.cos(math.radians(a)), 0.0))
        left = smoothstep(10.0, 40.0, a) * smoothstep(232.0, 200.0, a)          # (the cape's edge under it)
        cs.append(p + d * (0.0100 + 0.0035 * left) + UP * (0.0070 + 0.0030 * left))
        outs.append((d + UP * 0.35).normalized())
    roll(im, cs, outs, lambda i: 0.0125 + 0.0030 * G.front(360.0 * i / n, 1.4), lambda i: 0.0170 + 0.0060 * G.front(360.0 * i / n, 1.2), m["rag-red"], "ol.red-deep")
    k = int(round((KNOT % 360.0) / 360.0 * n))
    d = outs[k]
    side = UP.cross(d).normalized()
    lump(im, cs[k] + d * 0.0130 - UP * 0.006, side, UP, d, 0.0190, 0.0165, 0.0125, m["rag-red"])
    for j, (da, length, half) in enumerate(((-5.0, 0.150, 0.0190), (9.0, 0.112, 0.0170))):
        spots = []
        for i in range(22):
            f = i / 21
            z = C.neck_z(KNOT) - 0.010 - length * f
            p, nn = C.torso_at(z, KNOT + da + (5.0 if j else -7.0) * f, 0.0010 + 0.0030 * j + 0.0100 * (1 - f) ** 3)
            spots.append((p, nn))
        rag_end(im, spots, half, m["rag-red"], "ol.red-deep", j)
    return P(im, "trunk", 40.0)


def scarf_over_hood(im, m, low):
    """The hood up: the scarf wound over its cowl, holding it at the neck."""
    ring = [low(0.30, 0.0080)[k] for k in range(63)]
    up = [low(0.16, 0.0080)[k] for k in range(63)]
    down = [low(0.44, 0.0080)[k] for k in range(63)]
    cy = sum(p.y for p in ring) / len(ring)
    outs = []
    for a, b in zip(up, down):
        t = (b - a).normalized()
        d = Vector((a.x + b.x, a.y + b.y - 2 * cy, 0.0))
        d = (d - t * d.dot(t)).normalized()
        outs.append(d)
    roll(im, ring, outs, lambda i: 0.0120, lambda i: 0.0190, m["rag-red"], "ol.red-deep", seed=1.0)
    k = int(round((KNOT % 360.0) / 360.0 * 63))
    d = outs[k]
    side = UP.cross(d).normalized()
    lump(im, ring[k] + d * 0.0120, side, d.cross(side), d, 0.0180, 0.0160, 0.0120, m["rag-red"])
    for j, kk in enumerate((k - 1, k + 1)):
        spots = []
        for i in range(16):
            f = i / 15
            t = 0.36 + (0.62 if j else 0.58) * f
            q = low(t, 0.0030 + 0.0020 * j)[kk % 63]
            r = low(t, 0.0130 + 0.0020 * j)[kk % 63]
            spots.append((q, (r - q).normalized()))
        rag_end(im, spots, 0.0150, m["rag-red"], "ol.red-deep", j + 5)


# ------------------------------------------------------------------------------------------------ belts, pouches, loot

SLANT = {"robe": (0.944, 0.027), "coat": (0.944, 0.026), "garb": (0.912, 0.022)}        # the slung belt: its middle, how far it slants


def belt_z(kind, a):
    z, amp = SLANT[kind]
    return z - amp * math.sin(math.radians(a - 12.0))


def slung_belt(m, kind, face, tier):
    """A worn leather belt slung across the waist's sash or belt, low at the left hip, a crude buckle in front, its end
    hanging; uncommon nail studs along it; two pouches at the left."""
    im = IM("ol.belt")
    n = 160
    cs, ns = [], []
    for i in range(n):
        a = 360.0 * i / n
        p, nn = face.on(a, belt_z(kind, a), 0.0030)
        cs.append(p)
        ns.append(nn)
    for _ in range(10):                                    # a stiff band: its turns eased, then out to the cloth again
        cs = [(cs[i - 1] + cs[i] * 2 + cs[(i + 1) % n]) / 4 for i in range(n)]
        ns = [(ns[i - 1] + ns[i] * 2 + ns[(i + 1) % n]).normalized() for i in range(n)]
    need = []
    for i in range(n):
        a = 360.0 * i / n
        out = 0.0
        for dz in (-0.010, 0.0, 0.010):
            p = face.on(a, belt_z(kind, a) + dz, 0.0026)[0]
            out = max(out, (p - cs[i]).dot(ns[i]))
        need.append(out)
    for _ in range(4):
        need = [max(need[i], (need[i - 1] + 2 * need[i] + need[(i + 1) % n]) / 4) for i in range(n)]
    cs = [c + nn * up for c, nn, up in zip(cs, ns, need)]
    half = 0.0118
    ribbon(im, cs + cs[:1], ns + ns[:1], half, 0.0018, "ol.belt", seg=10, caps=False)

    def at(a):
        f = (a % 360.0) / 360.0 * n
        i = int(f) % n
        return cs[i].lerp(cs[(i + 1) % n], f - int(f)), ns[i].lerp(ns[(i + 1) % n], f - int(f)).normalized()
    p, nn = at(-12.0)                                      # the buckle: a bent square of rusty iron
    q = at(-8.0)[0]
    t = (q - p).normalized()
    up = nn.cross(t).normalized() * -1.0
    frame = [p + nn * 0.0040 + t * x + up * y for x, y in ((-0.013, -0.0165), (0.0145, -0.0155), (0.0130, 0.0165), (-0.0140, 0.0155))]
    K.tube(im, frame + frame[:1], 0.0027, seg=8, mat=m["rust"], caps=False)
    K.tube(im, [p + nn * 0.0046 - t * 0.013, p + nn * 0.0058 + t * 0.014], 0.0019, seg=6, mat=m["rust"])
    tail = []                                              # its long end hanging past the buckle
    for i in range(12):
        f = i / 11
        a = -22.0 - 7.0 * f
        tail.append(face.on(a, belt_z(kind, a) - 0.004 - {"robe": 0.092, "coat": 0.080, "garb": 0.052}[kind] * f, 0.0052 + 0.0018 * (1 - f)))
    ribbon(im, [p_ for p_, _ in tail], [n_ for _, n_ in tail], 0.0094, 0.0015, "ol.belt", seg=10)
    if tier >= 1:
        for i in range(30):
            a = 12.0 + 348.0 * i / 30
            if 30.0 < a < 100.0 or a > 330.0:
                continue
            p, nn = at(a)
            OL.nail(im, p + nn * 0.0016, nn, m["rust"], rng_of("belt", i), 1.35)
    out = [P(im, "robe", 30.0)]
    for k, (a, w, tall, deep, mat) in enumerate(((44.0, 0.0270, 0.058, 0.0230, "ol.pouch"), (84.0, 0.0200, 0.044, 0.0190, "ol.hide-c"))):
        out.append(pouch(m, face, a, belt_z(kind, a), w, tall, deep, mat, at))
    return out


def pouch(m, face, a, zc, w, tall, deep, mat, belt):
    """A soft leather pouch hanging from the slung belt, its flap tied with a thong."""
    d = sum((face.on(a + da, zc, 0.0)[1] for da in (-6.0, 0.0, 6.0)), Vector())
    d = Vector((d.x, d.y, 0.0)).normalized()
    p = belt(a)[0]
    q = face.on(a, zc - tall * 0.8, 0.0)[0]
    over = max(0.0, (q - p).dot(d))
    side = UP.cross(d).normalized()
    up = (UP * tall * 0.8 - d * over).normalized()
    out = side.cross(up)
    if out.dot(d) < 0:
        out = -out
    c = p + out * (deep / 2 + 0.0030) + up * 0.006
    mtx = Matrix(((side.x, -out.x, up.x, c.x), (side.y, -out.y, up.y, c.y), (side.z, -out.z, up.z, c.z), (0.0, 0.0, 0.0, 1.0)))
    r = w * 0.55
    turn = [(math.sin(math.pi / 2 * k / 5), math.cos(math.pi / 2 * k / 5)) for k in range(6)]
    low = [(-w * 1.04 + r - r * c_, -tall + r - r * s) for s, c_ in turn] + [(w * 1.04 - r + r * s, -tall + r - r * c_) for s, c_ in turn]
    box = IM("pouch-box")
    K.slab(box, [(w * 0.94, 0.0)] + [(-w * 0.94, 0.0)] + low, deep, deep * 0.22, mat=mat)
    K.slab(box, [(-w * 1.06, 0.005), (w * 1.06, 0.005), (w * 1.08, -tall * 0.34), (w * 0.35, -tall * 0.60), (-w * 0.25, -tall * 0.54), (-w * 1.08, -tall * 0.38)],
           0.0034, 0.0012, mat=mat, y=-deep / 2 - 0.0012)
    K.bead(box, Vector((0.0, -deep / 2 - 0.0040, -tall * 0.48)), 0.0042, m["bone"], seg=10)
    K.slab(box, [(-w * 0.62, -0.008), (-w * 0.30, -0.008), (-w * 0.30, 0.0085), (-w * 0.62, 0.0085)], 0.0034, 0.0010, mat="ol.belt", y=-deep / 2 + 0.0006)
    K.slab(box, [(w * 0.30, -0.008), (w * 0.62, -0.008), (w * 0.62, 0.0085), (w * 0.30, 0.0085)], 0.0034, 0.0010, mat="ol.belt", y=-deep / 2 + 0.0006)
    im = IM("ol.pouch")
    im.merge(box, mtx)
    return EC.R(im, "robe", [p])


def belt_trophies(m, kind, face):
    """Rare up: a cord with a fang and two feathers hanging from the slung belt at the right hip."""
    im, rng = IM("ol.belt-trophies"), random.Random(11)
    a = -62.0
    p, n = face.on(a, belt_z(kind, a) - 0.010, 0.0060)
    down = (UP * -1.0 - n * -n.z).normalized()
    side = down.cross(n).normalized()
    K.tube(im, [p + UP * 0.014, p + down * 0.018 + n * 0.002], 0.0020, seg=6, mat=m["dark"])
    K.bead(im, p + down * 0.018 + n * 0.002, 0.0048, m["hemp"], seg=10)
    low = p + down * 0.020 + n * 0.003
    OL.feather(im, low + side * 0.006, (down + side * 0.22).normalized(), n, 0.092, m, rng)
    OL.feather(im, low - side * 0.006, (down - side * 0.18).normalized(), n, 0.078, m, rng)
    OL.fang(im, low + n * 0.004, down, n, 0.042, m["bone"], rng)
    return EC.R(im, "robe", [p] * 1)


def chain(m, tier, rope_pts):
    """Epic up: a noble's heavy gold chain round the neck over the rope; legendary the looted charm hanging from it, its
    green stone alight."""
    low, ends = 1.196, 1.318

    def spot(a, e):
        z = ends - (ends - low) * (1 - (abs(a) / 44.0) ** 2.0)
        return C.torso_at(z, a, e)
    dense = []
    for i in range(241):
        a = 44.0 - 88.0 * i / 240
        p, n = spot(a, 0.0056)
        near = min((q - p).length for q in rope_pts)
        if not under_cape(a, G.unlift(p.z), 5.0):          # (it ends just in under the half-cape)
            dense.append((p + n * 0.0105 * smoothstep(0.024, 0.008, near), n))
    for _ in range(20):
        dense = [dense[0]] + [((a[0] + b[0] * 2 + c[0]) / 4, b[1]) for a, b, c in zip(dense, dense[1:], dense[2:])] + [dense[-1]]
    pts = OL.resample([p for p, _ in dense], 0.0182)
    im = IM("ol.chain")
    for i, p in enumerate(pts):
        t = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
        nn = min(dense, key=lambda pn: (pn[0] - p).length)[1]
        nn = (nn - t * nn.dot(t)).normalized()
        tilt = math.radians(22.0 if i % 2 == 0 else -22.0)
        axis = (nn * math.cos(tilt) + t.cross(nn).normalized() * math.sin(tilt)).normalized()
        y = axis.cross(t)
        mtx = Matrix(((t.x, y.x, axis.x, p.x), (t.y, y.y, axis.y, p.y), (t.z, y.z, axis.z, p.z), (0.0, 0.0, 0.0, 1.0)))
        K.torus(im, 0.0098, 0.0036, m["gold"], seg=22, around=10, flat=0.70, matrix=mtx @ Matrix.Diagonal((1.25, 1.0, 1.0, 1.0)))
    out = [P(im, "trunk", 30.0)]
    if tier >= 4:
        charm = IM("ol.charm")
        top, _ = min(dense, key=lambda pn: abs(pn[0].x))
        p, n = C.torso_at(low - 0.034, 0.0, 0.0030)
        p = p + n * max(0.0, (top - p).dot(n) - 0.004)
        mtx = OL.axis_frame(p, n)
        K.lathe(charm, [(0.0, 0.0050), (0.0150, 0.0048), (0.0222, 0.0037), (0.0250, 0.0020), (0.0246, 0.0), (0.0, 0.0)], seg=32, mat=m["gold"], axis_matrix=mtx)
        K.torus(charm, 0.0234, 0.0019, m["gold"], seg=32, around=8, matrix=mtx @ Matrix.Translation((0.0, 0.0, 0.0041)))
        K.gem(charm, mtx @ Vector((0.0, 0.0, 0.0046)), 0.0160, facets=10, mat=m["glow"], back=False, axis_matrix=mtx)
        bail = p + (top - p).normalized() * 0.0240
        K.tube(charm, [bail + n * 0.0020, top + n * 0.0006], 0.0015, seg=6, mat=m["gold"])
        K.torus(charm, 0.0038, 0.0012, m["gold"], seg=14, around=6, matrix=OL.lay_frame(bail + n * 0.0018, n) @ Matrix.Rotation(math.pi / 2, 4, "X"))
        out.append(P(charm, "trunk", 30.0))
    return out


SILK = {"robe": 1.003, "coat": 1.016, "garb": 1.007}


def silk(m, kind, face):
    """Epic up: a noble's blue silk sash round the waist above the belts, knotted at the right hip, its ends hanging."""
    z0 = SILK[kind]
    im = IM("ol.silk")
    cs, ns = [], []
    for i in range(121):
        a = 3.0 * i
        p, n = face.on(a, z0 + 0.0035 * math.sin(math.radians(a * 3)) + 0.0018 * math.sin(math.radians(a * 7)), 0.0020)
        cs.append(p)
        ns.append(n)
    ribbon(im, cs, ns, 0.0138, 0.0016, m["silk"], seg=10, caps=False)
    a = -42.0
    p, n = face.on(a, z0 - 0.001, 0.0070)
    side = UP.cross(n).normalized()
    lump(im, p, side, n.cross(side), n, 0.0200, 0.0165, 0.0110, m["silk"])
    for k, (da, length, half) in enumerate(((-5.0, {"robe": 0.250, "coat": 0.220, "garb": 0.170}[kind], 0.0165), (7.0, {"robe": 0.190, "coat": 0.170, "garb": 0.130}[kind], 0.0150))):
        spots = []
        for i in range(26):
            f = i / 25
            z = z0 - 0.008 - length * f
            a_ = a + da * (1 + 0.6 * f)
            near = smoothstep(0.026, 0.016, abs(z - belt_z(kind, a_)))       # (over the slung belt)
            spots.append(face.on(a_, max(z, C.HEMS[kind] + 0.045), 0.0016 + 0.0020 * k + 0.0052 * near))
        tc, tn = EC.soft([p_ for p_, _ in spots], 8), [n_ for _, n_ in spots]
        ribbon(im, tc, tn, [half * (0.70 + 0.30 * smoothstep(0.0, 0.5, i / 25)) * (1 - 0.82 * smoothstep(0.90, 1.0, i / 25)) for i in range(26)], 0.0013, m["silk"], seg=10)
    return P(im, "robe", 30.0)


def coat_buttons(m):
    """Mismatched buttons down the coat's front: rusty iron, bone, hide, iron."""
    im = IM("ol.buttons")
    for z, mat, r in ((1.246, m["bone"], 0.0090), (1.182, m["rust"], 0.0082), (1.118, "ol.hide-c", 0.0098), (1.056, m["bone"], 0.0084)):
        p, n = C.torso_at(z, -5.0, 0.0024)
        mtx = OL.axis_frame(p, n)
        K.lathe(im, [(0.0, 0.0030), (r * 0.70, 0.0030), (r * 0.80, 0.0042), (r, 0.0034), (r * 0.96, 0.0), (0.0, 0.0)], seg=18, mat=mat, axis_matrix=mtx)
    return P(im, "trunk", 30.0)


# ------------------------------------------------------------------------------------------------ the legs

def leg_on(g):
    def on(a, z, e):
        p = G.leg(z, g + e, arc=(a, a), count=1)[0][0]
        q = G.leg(z, g + e + 0.010, arc=(a, a), count=1)[0][0]
        return p, (q - p).normalized()
    return on


def leg_work(m, kind, tier):
    """Under the robe rags wound round the shins over the soft shoes; under the coat and the garb patches on the trousers (both
    knees mended) and rope bound round the boots, uncommon criss-cross up the shaft."""
    out = []
    if kind == "robe":
        im = IM("ol.shin-rags")
        on = leg_on(0.0036)
        core = [G.leg(0.092 + 0.262 * i / 16, 0.0022, count=40)[0] for i in range(17)]
        made = [im.add(r) for r in core]
        for a, b in zip(made, made[1:]):
            im.bridge(a, b, "ol.rag")
        wound(im, on, 0.346, 0.100, 0.0190, 0.0132, "ol.rag", seed=2)
        return [P(both(im), "leg", 30.0)]
    on = leg_on(0.0046)
    im = IM("ol.knee-patches")
    for k, (side, a, z, w, h, mat) in enumerate(((1, -92.0, 0.522, 0.074, 0.076, "ol.hide-a"), (-1, -84.0, 0.532, 0.066, 0.070, "ol.cloth-blue"),
                                                 (1, -22.0, 0.596, 0.046, 0.046, "ol.cloth-green"), (-1, -28.0, 0.600, 0.044, 0.044, "ol.hide-b"),
                                                 (1, 96.0, 0.592, 0.052, 0.056, "ol.hide-c"))):
        one = IM("patch-leg")
        patch(one, about(on, a, z), w, h, mat, ("leg", k))
        im.merge(one if side > 0 else one.mirrored())
    out.append(P(im, "leg", 30.0))
    rope = IM("ol.boot-rope")
    r, boot = 0.0031, leg_on(0.0074 + 0.0031)
    if tier == 0:
        OL.rope(rope, [boot(1080.0 * i / 120, 0.292 + 0.022 * i / 120, 0.0)[0] for i in range(121)], r, m["hemp"])
    else:
        for start, way in ((-90.0, 1), (-90.0, -1)):
            OL.rope(rope, [boot(start + way * 720.0 * i / 140, 0.206 + 0.150 * i / 140, 0.0008 if way > 0 else 0.0030)[0] for i in range(141)], r, m["hemp"])
        OL.rope(rope, [boot(720.0 * i / 80, 0.356 + 0.012 * i / 80, 0.0016)[0] for i in range(81)], r, m["hemp"])
    z = 0.303 if tier == 0 else 0.362
    p, n = boot(-30.0, z, r)
    OL.knot_and_ends(rope, p, n, Vector((0.0, 0.0, -1.0)), r, m["hemp"], ends=(0.036, 0.026))
    out.append(P(both(rope), "leg", 30.0))
    return out


# ------------------------------------------------------------------------------------------------ the garments

def wrap_band(m, kind, at, top, tear_up):
    """The robe's wrapped front (the frame's): a trim band from the left shoulder across to the right hip, then down the front
    panel's edge to the tears."""
    im = IM("cl.robe-wrap")
    keys = [(34.0, C.neck_z(34.0) - 0.004), (14.0, 1.250), (-8.0, 1.130), (-22.0, 1.020), (-26.0, top + 0.004)]
    path = spline(keys, 60)
    cs, ns = [], []
    for a, z in path:
        p, n = C.torso_at(z, a, 0.0)
        cs.append(p)
        ns.append(n)
    cs, ns = C.over_chest(cs, ns, [z for _, z in path], 0.0085, top)
    foot = C.HEMS[kind] + max(TRIM_AT[kind][0], tear_up) + 0.004
    for i in range(1, 57):
        z = top - (top - foot) * i / 56
        e = C.panel_e(z, C.PANEL_OFF, top) + 0.0008
        q, c = at(z, -26.0, e)[:2]
        inset = math.degrees(0.0092 / max((Vector((q.x, q.y, 0.0)) - Vector((c.x, c.y, 0.0))).length, 0.05))
        p, n = C.on_surface(at, z, -26.0 + 0.8 + (inset - 0.8) * smoothstep(top, top - 0.022, z), e)
        cs.append(p)
        ns.append(n)
    C.band(im, cs, ns, 0.0085, m)
    return P(im, "robe", 40.0)


BODY_PATCHES = {"robe": ((-56.0, 1.044, 0.050, 0.044, "ol.hide-b"), (-160.0, 1.108, 0.054, 0.058, "ol.cloth-blue")),
                "coat": ((-44.0, 1.056, 0.050, 0.044, "ol.hide-b"), (-162.0, 1.120, 0.056, 0.060, "ol.cloth-green")),
                "garb": ((40.0, 1.046, 0.050, 0.044, "ol.hide-a"), (-158.0, 1.104, 0.054, 0.056, "ol.cloth-blue"))}
SKIRT_PATCHES = {"robe": (("side-right", -60.0, 0.600, 0.078, 0.088, "ol.cloth-green"), ("side-left", 112.0, 0.560, 0.074, 0.078, "ol.hide-a"),
                          ("back", 186.0, 0.520, 0.084, 0.094, "ol.cloth-blue"), ("side-right", -128.0, 0.380, 0.068, 0.074, "ol.hide-c"),
                          ("side-right", -46.0, 0.350, 0.072, 0.078, "ol.hide-b")),
                 "coat": (("side-right", -54.0, 0.700, 0.062, 0.070, "ol.cloth-green"), ("side-left", 70.0, 0.660, 0.064, 0.066, "ol.hide-a"),
                          ("back", 178.0, 0.690, 0.070, 0.078, "ol.cloth-blue")),
                 "garb": (("side-right", -100.0, 0.893, 0.040, 0.034, "ol.hide-c"), ("back", 176.0, 0.893, 0.046, 0.034, "ol.hide-b"))}


def build(kind, tier, ctx):
    m = C.materials(kind, tier, MAKER)
    m["shell_part"] = m["weave_part"]
    OL.materials_ol(m)
    m["boot"], m["strap"] = "ol.boot", "ol.belt"
    C.LT.CLEAR[0] = C.LT.Clearance(ctx)
    C.TORSO_AT[0] = None
    look = dict(buckle=m["rust"], skirt=False, boot_cuff="ol.hide-c", boot_strap="ol.belt")
    top, hem = C.WAIST[kind], C.HEMS[kind]
    out = C.legwear(ctx, m, kind, look) + leg_work(m, kind, tier)
    trunk_part = C.torso(m, kind, top - 0.009, look)
    at = C.skirt_surface(top, hem, FLARE[kind])
    geo = dict(skirt=at, top=top)
    face = EC.Face(kind, geo)
    for k, (a, z, w, h, mat) in enumerate(BODY_PATCHES[kind]):
        patch(trunk_part["im"], about(lambda a_, z_, e: C.torso_at(z_, a_, e), a, z), w, h, mat, (kind, "body", k))
    parts = skirts(m, kind, top, hem, at)
    for k, (name, a, z, w, h, mat) in enumerate(SKIRT_PATCHES[kind]):
        im, on = parts[name]
        patch(im, about(on, a, z), w, h, mat, (kind, "skirt", k))
    made = [trunk_part, sleeves(m, kind, tier)] + [P(im, "robe", 40.0) for im, _ in parts.values()]
    if kind == "robe":
        made.append(wrap_band(m, kind, at, top, 0.0))
        made += C.sash(m, dict(look, sash_knot=False), at, top, 0.962, 0.992, 0.0030, knot=-38.0, ends=(0.150, 0.120))
    elif kind == "coat":
        im = IM("cl.coat-front")
        zs = [C.neck_z(0.0) - 0.004 - (C.neck_z(0.0) - 0.004 - top) * i / 50 for i in range(51)]
        cs, ns = zip(*[C.torso_at(z, 0.0, 0.0) for z in zs])
        C.band(im, C.bridged(cs, ns), list(ns), 0.0060, m)
        made += [P(im, "trunk", 40.0), C.belt(m, look, 0.972, 1.004), coat_buttons(m)]
    else:
        made += C.sash(m, dict(look, sash_knot=False), at, top, 0.925, 0.995, 0.0032, knot=-44.0, ends=(0.150, 0.118), wide=True)
    CAPE[0] = s = Half(made, kind)
    s.tuck(made, kind)
    out += made
    out.append(half_cape(m, tier))
    rope, rope_pts = cape_rope(m)
    out.append(rope)
    look["ground"] = (lambda z, d: s.radius(z, d) + CAPE_T + 0.0015), s.cy
    look["push"] = lambda p, e: s.push(p, e + CAPE_T + 0.0015)
    if C.hood_up():
        look["hood_extra"] = lambda im, mm, state, geo_: scarf_over_hood(im, m, geo_[2])
        out += C.hood_up_parts(ctx, m, look)
    else:
        out += [C.hood_down(m, look), scarf(m)]
    out += forearm_rags(m, kind, tier) + slung_belt(m, kind, face, tier)
    if tier >= 1:
        out.append(arm_rope(m, kind))
    if tier >= 2:
        out += [arm_trophies(m, kind), belt_trophies(m, kind, face)]
    if tier >= 3:
        out += chain(m, tier, rope_pts) + [silk(m, kind, face)]
    return out


TYPES = {k: (lambda ctx, tier, k=k: build(k, tier, ctx)) for k in ("robe", "coat", "garb")}


def outfit(kind, tier, ctx):
    out = []
    for one in kind.split("+"):                   # (GM3 step 18: its shields are the shields family's, ../shields/oush13.py)
        out += TYPES[one](ctx, tier)
    return out
