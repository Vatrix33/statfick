# oult13.py: Outlaw's light armour (GM3 step 13, the manager's scratch) on light13's frame (Q162-Q168). The user's
# answers (2026-12-14): Q181 scrap, lashed: mismatched scrap-steel scales with notches and hammer marks; the brigandine
# patched with odd leather and cloth, nails for rivets; the leather vest of crudely stitched patched hides; rope lashings
# at the shoulders, rag-wrapped bracers, a rag scarf at the neck. Q182 the ladder as its weapons' (Q24): uncommon more
# nails and lashings; rare trophies (fangs and feathers on a cord at the shoulder); epic stolen finery (a noble's gold
# chain, a silk sash); legendary a looted charm on the chest that glows.
import math
import random
import zlib

from mathutils import Matrix, Vector

import elt13
import fitkit as G
import itemkit as K
import light13
from arm13 import P
from bblt13 import arm_metres, bracer_g, front_onto
from elt13 import ON, Outer, lump, ribbon
from fitkit import arm, arm_at, both, leg
from itemkit import IM, smoothstep

MAKER = "outlaw"
K.material("ol.scrap-a", "#c3c7cc", "#7e848d", band=0.30, shine=("#f2f4f6", 0.30, 0.9))
K.material("ol.scrap-b", "#ab9d8f", "#6b5f54", band=0.30)
K.material("ol.scrap-c", "#8f969f", "#585e67", band=0.30, shine=("#d8dde2", 0.30, 0.9))
K.material("ol.scrap-d", "#cbbfa5", "#8a7e66", band=0.30)
K.material("ol.dent", "#5a5f66", "#3b3f45", band=0.30)
K.material("ol.rope-line", "#94794f", "#5f4c31", band=0.30)
K.material("ol.rag", "#cfc4ac", "#90856d", band=0.30)
K.material("ol.canvas", "#8d8371", "#5a5245", band=0.30)
K.material("ol.cloth-green", "#6a735f", "#434a3c", band=0.30)
K.material("ol.cloth-blue", "#5d6676", "#3a4150", band=0.30)
K.material("ol.hide-a", "#8b6547", "#573c28", band=0.30)
K.material("ol.hide-b", "#a88c64", "#6d5739", band=0.30)
K.material("ol.hide-c", "#5f4b3d", "#3a2d23", band=0.30)
SCRAPS = ("ol.scrap-a", "ol.scrap-b", "ol.scrap-c", "ol.scrap-d")
UP = Vector((0.0, 0.0, 1.0))


def materials_ol(m):
    part = m["shell_part"]
    m["rust"] = part.m("trim")
    m["hemp"] = part.m("wrap")
    m["rag-red"] = part.m("accent")
    m["dark"] = part.m("dark")
    m["glow"] = part.m("rune")
    m["bone"] = part.m("bone")
    m["feather"] = part.m("feather")
    m["silk"] = part.m("silk")
    m["gold"] = part.m("finery")
    return m


def hashed(*keys):
    """The random draws of one scale, patch, nail or cut, by what it is (GM3 step 18: the same on every run; step 13's
    hash() of a name differs per run, so each of its approved pictures showed a draw of its own)."""
    return random.Random(zlib.crc32(repr(keys).encode()))


# ------------------------------------------------------------------------------------------------ small makers

def resample(pts, step):
    lengths = [0.0]
    for a, b in zip(pts, pts[1:]):
        lengths.append(lengths[-1] + (b - a).length)
    total = lengths[-1]
    n = max(2, int(total / step))
    out, j = [], 0
    for k in range(n + 1):
        s = total * k / n
        while j < len(pts) - 2 and lengths[j + 1] < s:
            j += 1
        span = max(lengths[j + 1] - lengths[j], 1e-9)
        out.append(pts[j].lerp(pts[j + 1], min(max((s - lengths[j]) / span, 0.0), 1.0)))
    return out


def rope(im, pts, r, mat, pitch=None, seg=8):
    """A rope along a path, `r` its radius: a round body with two darker lines wound round it (its strands' twist)."""
    pts = resample(pts, r * 0.8)
    pitch = pitch or r * 6.0
    K.tube(im, pts, r * 0.92, seg=seg, mat=mat)
    n = len(pts)
    ts = [(pts[min(i + 1, n - 1)] - pts[max(i - 1, 0)]).normalized() for i in range(n)]
    ref = UP if abs(ts[0].dot(UP)) < 0.9 else Vector((1.0, 0.0, 0.0))
    N = ts[0].cross(ref).normalized()
    strands, s = ([], []), 0.0
    for i, p in enumerate(pts):
        if i:
            s += (p - pts[i - 1]).length
        T = ts[i]
        N = (N - T * N.dot(T)).normalized()
        B = T.cross(N)
        phi = 2 * math.pi * s / pitch
        for k in (0, 1):
            ang = phi + math.pi * k
            strands[k].append(p + (N * math.cos(ang) + B * math.sin(ang)) * (r * 0.86))
    for st in strands:
        K.tube(im, st, r * 0.15, seg=4, mat="ol.rope-line")


def lay_frame(p, n):
    """A frame at p looking out along n: X across, Y = -n (a flat piece's face toward -Y looks out), Z up the surface."""
    up = UP - n * UP.dot(n)
    if up.length < 1e-6:
        up = Vector((0.0, 1.0, 0.0))
    up.normalize()
    Y = -n
    X = Y.cross(up)
    return Matrix(((X.x, Y.x, up.x, p.x), (X.y, Y.y, up.y, p.y), (X.z, Y.z, up.z, p.z), (0.0, 0.0, 0.0, 1.0)))


def axis_frame(p, n):
    """A frame at p with its Z along n (for a lathe or a torus)."""
    X = n.cross(UP)
    if X.length < 1e-6:
        X = Vector((1.0, 0.0, 0.0))
    X.normalize()
    Y = n.cross(X)
    return Matrix(((X.x, Y.x, n.x, p.x), (X.y, Y.y, n.y, p.y), (X.z, Y.z, n.z, p.z), (0.0, 0.0, 0.0, 1.0)))


def lay_flat(im, outline, p, n, mat, depth, y=0.0):
    tmp = IM("tmp-flat")
    K.slab(tmp, outline, depth, min(0.0003, depth * 0.3), mat=mat, y=y)
    im.merge(tmp, lay_frame(p, n))


def nail(im, p, n, mat, rng, size=1.0):
    """A nail's head: a low rough dome, a little askew; p on the surface below it."""
    n = (n + Vector((rng.uniform(-0.18, 0.18), rng.uniform(-0.18, 0.18), rng.uniform(-0.18, 0.18)))).normalized()
    r = rng.uniform(0.0025, 0.0031) * size
    K.lathe(im, [(0.0, 0.0017 * size), (r * 0.55, 0.0015 * size), (r * 0.92, 0.0008 * size), (r, 0.0002), (r * 0.85, -0.0004), (0.0, -0.0004)],
            seg=10, mat=mat, axis_matrix=axis_frame(p, n))


def knot_and_ends(im, p, out, down, r, mat, ends=(0.030, 0.024), lumpy=1.0):
    """A knot of rope or rag at p (standing out along `out`) with its ends hanging along `down`."""
    side = down.cross(out).normalized()
    lump(im, p + out * (r * 0.8), side, down, out, r * 2.3 * lumpy, r * 2.0 * lumpy, r * 1.5, mat)
    for k, length in enumerate(ends):
        s = (k - 0.5) * 2.0
        a = p + out * (r * 0.9) + side * (s * r * 1.1) + down * (r * 1.2)
        b = a + down * (length * 0.5) + side * (s * r * 0.8) + out * (r * 0.4)
        c = a + down * length + side * (s * r * 1.6) + out * (r * 0.2)
        rope(im, [a, b, c], r, mat) if mat.endswith("wrap") else K.tube(im, [a, b, c], [r, r * 0.9, r * 0.7], seg=6, mat=mat)


def arm_out(share, theta, g):
    p = arm(share, g, arc=(theta, theta), count=1)[0][0]
    q = arm(share, g + 0.010, arc=(theta, theta), count=1)[0][0]
    return p, (q - p).normalized()


def arm_down(share):
    a, b = arm_at(share - 0.01)[0], arm_at(share + 0.01)[0]
    return (b - a).normalized()


# ------------------------------------------------------------------------------------------------ the scrap scales

def scale_mats(m):
    def mats(r, j):
        rng = hashed("mat", r, j)
        return m["shell"] if rng.random() < 0.50 else SCRAPS[rng.randrange(len(SCRAPS))]
    return mats


def scale_tip(m):
    """Notches bitten out of some scales' lower edges and hammer marks struck on others."""
    def tip(im, where, r, j, p, n):
        rng = hashed("tip", where, r, j)
        roll = rng.random()
        up = (UP - n * UP.dot(n)).normalized()
        side = up.cross(n).normalized()
        if roll < 0.20:
            w = rng.uniform(0.0035, 0.0050)
            off = rng.uniform(-0.004, 0.004)
            lay_flat(im, [(-w + off, 0.0), (w + off, 0.0), (off + rng.uniform(-0.001, 0.001), rng.uniform(0.0050, 0.0070))],
                     p - n * 0.0011, n, m["dark"], 0.0005)
        elif roll < 0.42:
            base = p - n * 0.0030 + up * rng.uniform(0.009, 0.013)
            for k in range(rng.randint(2, 3)):
                c = base + side * rng.uniform(-0.006, 0.006) + up * rng.uniform(-0.003, 0.003)
                d = (side * math.cos(rng.uniform(0, math.pi)) + up * math.sin(rng.uniform(0, math.pi))).normalized()
                K.tube(im, [c - d * 0.0022 + n * 0.0002, c + n * 0.0006, c + d * 0.0022 + n * 0.0002], 0.00065, seg=5, mat="ol.dent")
    return tip


# ------------------------------------------------------------------------------------------------ patches

def patch_piece(name, w, h, mat, rng, hemp):
    """A patch made flat: a rough four-sided piece of hide or cloth, crude cross stitches round its edges."""
    flat = IM(name)
    j = lambda: rng.uniform(-0.0035, 0.0035)
    outline = [(-w / 2 + j(), 0.0 + abs(j()) * 0.5), (w / 2 + j(), 0.0 + abs(j()) * 0.5), (w / 2 + j(), h - abs(j()) * 0.5),
               (-w / 2 + j(), h - abs(j()) * 0.5)]
    depth = 0.0008
    K.slab(flat, outline, depth, 0.0003, mat=mat, y=-depth / 2)
    cx = sum(x for x, _ in outline) / 4
    cz = sum(z for _, z in outline) / 4
    for a, b in zip(outline, outline[1:] + outline[:1]):
        length = math.hypot(b[0] - a[0], b[1] - a[1])
        n = max(2, int(length / 0.0085))
        tx, tz = (b[0] - a[0]) / length, (b[1] - a[1]) / length
        mx, mz = -tz, tx
        if (cx - a[0]) * mx + (cz - a[1]) * mz < 0:
            mx, mz = -mx, -mz
        for k in range(n):
            u = (k + 0.5) / n
            qx, qz = a[0] + (b[0] - a[0]) * u, a[1] + (b[1] - a[1]) * u
            for s in (1, -1):
                ox, oz = qx - mx * 0.0030 - s * tx * 0.0020, qz - mz * 0.0030 - s * tz * 0.0020
                ix, iz = qx + mx * 0.0030 + s * tx * 0.0020, qz + mz * 0.0030 + s * tz * 0.0020
                K.tube(flat, [Vector((ox, -0.0004, oz)), Vector((qx, -depth - 0.0004, qz)), Vector((ix, -depth - 0.0004, iz))], 0.0005, seg=5,
                       mat=hemp)
    return flat


def lay_patch(flat, at, a_c, z_of, e_of):
    """Lay a patch made flat on the vest: x across round the body at the patch's height, z (0 its foot) mapped to the
    body's height by z_of(z, a); e_of(z, a) the surface's standoff there."""
    def onto(x, z):
        zw = z_of(z, a_c)
        p0, c = at(zw, a_c, 0.0)
        r = max(math.hypot(p0.x - c.x, p0.y - c.y), 0.05)
        a = a_c + math.degrees(x / r)
        zw = z_of(z, a)
        e = e_of(zw, a, z)
        p = at(zw, a, e)[0]
        q = at(zw, a, e + 0.010)[0]
        return p, (q - p).normalized()
    import ct13
    return ct13.wrapped(flat, onto)


BRIG_PATCHES = ((-14.0, 1, 0.050, "ol.hide-a"), (34.0, 3, 0.044, "rag"), (96.0, 2, 0.046, "ol.cloth-green"),
                (-100.0, 4, 0.040, "ol.hide-b"), (164.0, 1, 0.052, "ol.cloth-blue"), (214.0, 3, 0.046, "ol.hide-c"),
                (186.0, 5, 0.040, "ol.hide-a"))
LEATHER_PATCHES = ((-6.0, 1.150, 0.040, 0.046, "ol.hide-b"), (46.0, 1.030, 0.044, 0.040, "ol.hide-c"), (100.0, 1.200, 0.036, 0.048, "ol.hide-a"),
                   (-112.0, 1.060, 0.040, 0.044, "ol.hide-b"), (178.0, 1.200, 0.046, 0.050, "ol.hide-c"), (232.0, 1.000, 0.036, 0.040, "ol.hide-a"))


def brigandine_patches(m, geo):
    """Patches of odd leather and cloth sewn onto the brigandine's cover, each inside one of its rows (below the row's
    nails), following the row's swell."""
    at = geo["trunk"]
    rows, bottom, lip = 6, 0.900, 0.0034
    im = IM("ol.lt-patches")
    s0, s1 = 0.40, 0.95
    for k, (a_c, row, w, mat) in enumerate(BRIG_PATCHES):
        rng = hashed("bp", k)
        span = (bottom - light13.neckline(a_c)) / rows
        h = (s1 - s0) * span
        flat = patch_piece(f"ol.patch-{k}", w, h, m["rag-red"] if mat == "rag" else mat, rng, m["hemp"])

        def z_of(z, a, row=row, h=h):
            s = s1 - (s1 - s0) * min(max(z / h, 0.0), 1.0)
            neck = light13.neckline(a)
            return neck + (bottom - neck) * (row + s) / rows

        def e_of(zw, a, z, h=h):
            s = s1 - (s1 - s0) * min(max(z / h, 0.0), 1.0)
            return lip * s ** 1.6 - 0.0034 + 0.0005
        im.merge(lay_patch(flat, at, a_c, z_of, e_of), Matrix.Identity(4))
    return P(im, "trunk", 30.0)


def leather_patches(m, geo):
    """Patches of other hides sewn onto the leather vest with big cross stitches (clear of its own seams and the strap)."""
    at = geo["trunk"]
    im = IM("ol.lt-patches")
    for k, (a_c, z_c, w, h, mat) in enumerate(LEATHER_PATCHES):
        rng = hashed("lp", k)
        flat = patch_piece(f"ol.patch-{k}", w, h, mat, rng, m["hemp"])
        im.merge(lay_patch(flat, at, a_c, lambda z, a, z_c=z_c, h=h: z_c - h / 2 + z, lambda zw, a, z: 0.0004), Matrix.Identity(4))
    return P(im, "trunk", 30.0)


def brigandine_nail(m):
    def rivet_fn(im, p, n, index):
        nail(im, p - n * 0.0018, n, m["rust"], hashed("nail", index))
    return rivet_fn


# ------------------------------------------------------------------------------------------------ rope, rags, the scarf

def shoulder_rope(m, kind, tier):
    """Rope wound three times round each upper arm below the vest's shoulder, knotted outside, its ends hanging."""
    leather = kind == "leather-armor"
    s0, s1 = (0.158, 0.204) if leather else (0.138, 0.184)
    r = 0.0030
    im = IM("ol.lt-shoulder-rope")

    def sleeve_g(share):
        t = (share - 0.055) / (light13.ELBOW - 0.055)
        return 0.0058 + 0.0016 * smoothstep(0.5, 1.0, t)
    pts = []
    turns = 3.0
    for i in range(int(turns * 40) + 1):
        u = i / (turns * 40)
        share = s0 + (s1 - s0) * u
        theta = 360.0 * turns * u
        pts.append(arm(share, sleeve_g(share) + r + 0.0003, arc=(theta, theta), count=1)[0][0])
    rope(im, pts, r, m["hemp"])
    share = (s0 + s1) / 2
    p, n = arm_out(share, 10.0, sleeve_g(share) + 2 * r)
    knot_and_ends(im, p, n, arm_down(share), r, m["hemp"], ends=(0.040, 0.030))
    return P(both(im), "arm", 30.0), s1


def rag_bracers(m, tier):
    """Rags wound over the bracers in a spiral, overlapping, over the straps' buckles; a loose end hanging at the wrist.
    Uncommon up: rope bound criss-cross over them."""
    s0, s1 = light13.BRACER
    im = IM("ol.lt-rags")
    per = arm_metres((s0 + s1) / 2)
    length = (s1 - s0 - 0.020) * per
    width = 0.0175
    turns = length / 0.0135

    def g_of(share, theta):
        th = ((theta + 180.0) % 360.0) - 180.0
        bump = 0.0
        for t0 in (0.26, 0.68):
            sb = s0 + (s1 - s0) * (t0 + 0.035)
            bump = max(bump, smoothstep(0.035, 0.010, abs(share - sb)) * smoothstep(34.0, 12.0, abs(th)))
        return bracer_g(share) + 0.0040 + 0.0062 * bump
    n = int(turns * 36)
    centres, normals = [], []
    for i in range(n + 1):
        u = i / n
        share = s0 + 0.010 + (s1 - s0 - 0.020) * u
        theta = -150.0 + 360.0 * turns * u
        g = g_of(share, theta) + 0.0006 * math.sin(7.0 * u * turns)
        p, nn = arm_out(share, theta, g)
        centres.append(p)
        normals.append(nn)
    ribbon(im, centres, normals, width / 2, 0.0008, "ol.rag", seg=8)
    # the loose end at the wrist
    share = s1 - 0.014
    p, nn = arm_out(share, 200.0, g_of(share, 200.0) + 0.0012)
    down = arm_down(share)
    tail = [p + down * (0.004 * k) + nn * (0.0010 * k * k) for k in range(8)]
    ribbon(im, tail, [nn] * len(tail), 0.0062, 0.0007, "ol.rag", seg=8)
    out = [P(both(im), "bone:forearm.{s}", 30.0)]
    if tier >= 1:
        cords = IM("ol.lt-bracer-rope")
        for start, way in ((0.0, 1), (180.0, -1)):
            pts = []
            for i in range(61):
                u = i / 60
                share = s0 + 0.030 + (s1 - s0 - 0.060) * u
                theta = start + way * 540.0 * u
                pts.append(arm(share, g_of(share, theta) + 0.0026, arc=(theta, theta), count=1)[0][0])
            rope(cords, pts, 0.0016, m["hemp"])
        out.append(P(both(cords), "bone:forearm.{s}", 30.0))
    return out


SCARF_KNOT = -52.0


def scarf(m, geo, kind):
    """A rag scarf in faded red round the neck over the vest's neckline, loose and lumpy, knotted at the right of the
    neck with its two ragged ends hanging over the collarbone."""
    at = geo["trunk"]
    e = ON[kind]
    im = IM("ol.lt-scarf")
    n = 96
    pts, rads = [], []
    for i in range(n):
        a = 360.0 * i / n
        z = light13.neckline(a) + 0.003
        p, c = at(z, a, e)
        d = Vector((p.x - c.x, p.y - c.y, 0.0)).normalized()
        r = (0.0118 + 0.0034 * (1 - light13.front(a, 1.5))) * (1 + 0.13 * math.sin(math.radians(a) * 5 + 0.7) + 0.07 * math.sin(math.radians(a) * 11 + 2.0))
        pts.append(p + d * (r * 0.70) + UP * (r * 0.55))
        rads.append(r)
    K.tube(im, pts + pts[:1], rads + rads[:1], seg=12, mat=m["rag-red"], caps=False)
    # folds: a few creases wound round the roll
    k = int(round((SCARF_KNOT % 360.0) / 360.0 * n)) % n
    p, r = pts[k], rads[k]
    c = at(light13.neckline(SCARF_KNOT), SCARF_KNOT, 0.0)[1]
    out_d = Vector((p.x - c.x, p.y - c.y, 0.0)).normalized()
    lump(im, p + out_d * (r * 0.80), UP.cross(out_d).normalized(), UP, out_d, 0.0165, 0.0140, 0.0100, m["rag-red"])
    # the ends: two ragged strips down the chest beside the shoulder
    onto = front_onto(at, e + 0.0010)
    x0 = math.sin(math.radians(SCARF_KNOT)) * 0.11
    for k, (dx, length, w) in enumerate(((-0.008, 0.092, 0.026), (0.011, 0.072, 0.022))):
        cs, ns = [], []
        z0 = light13.neckline(SCARF_KNOT) - 0.006
        for i in range(13):
            u = i / 12
            x = x0 + dx + (0.010 if k else -0.004) * u
            q, nq = onto(x, z0 - length * u)
            cs.append(q + nq * (0.0030 * (1 - u) ** 2))
            ns.append(nq)
        strip = IM(f"ol.scarf-end-{k}")
        ribbon(strip, cs, ns, w / 2, 0.0009, m["rag-red"], seg=8)
        im.merge(strip, Matrix.Identity(4))
        # the ragged foot: two short tongues
        for s in (-1, 1):
            q, nq = onto(x0 + dx + (0.010 if k else -0.004) + s * w * 0.25, z0 - length - 0.004)
            K.tube(im, [cs[-1] + (q - cs[-1]) * 0.2, q + nq * 0.0004], [w * 0.22, w * 0.06], seg=6, mat=m["rag-red"])
    return P(im, "trunk", 30.0)


# ------------------------------------------------------------------------------------------------ uncommon: nails, lashings

def surface_e(kind, z, a, hem=False):
    """Where the vest's outer face stands over geo["trunk"] at (z, a): the scales' crowns, the brigandine's row (its
    swell), the leather's face (its hem's binding standing proud)."""
    if kind == "scale-armor":
        return ON[kind] - 0.0006
    if kind == "brigandine":
        neck = light13.neckline(a)
        t = min(max((z - neck) / (0.900 - neck), 0.0), 1.0) * 6
        frac = t - math.floor(t)
        return 0.0034 * frac ** 1.6 - 0.0034
    return 0.0022 if hem else 0.0


def edge_nails(m, geo, kind):
    """Uncommon up: nails studding the vest's hem and neckline (on the leather clear of its stitched seams)."""
    at = geo["trunk"]
    im = IM("ol.lt-edge-nails")
    z_hem = geo["bottom"] + (0.010 if kind == "leather-armor" else 0.012)

    def put(z, a, rng, hem):
        e = surface_e(kind, z, a, hem)
        p = at(z, a, e)[0]
        q = at(z, a, e + 0.010)[0]
        nail(im, p, (q - p).normalized(), m["rust"], rng)
    for i in range(52):
        a = 360.0 * (i + 0.3) / 52
        rng = hashed("hem", i)
        put(z_hem + rng.uniform(-0.0015, 0.0015), a, rng, True)
    for i in range(36):
        a = 360.0 * (i + 0.5) / 36
        if kind == "leather-armor" and min(abs(((a - s + 180.0) % 360.0) - 180.0) for s in (26.0, 154.0, 206.0, 334.0)) < 5.0:
            continue
        put(light13.neckline(a) - 0.030, a, hashed("neck", i), False)
    return P(im, "trunk", 30.0)


def boot_rope(m):
    """Uncommon up: rope lashed twice round each boot's shaft at the calf, knotted outside."""
    im = IM("ol.lt-boot-rope")
    r = 0.0019
    z0 = 0.300
    pts = []
    for i in range(81):
        u = i / 80
        theta = 720.0 * u
        z = z0 + 0.010 * u
        pts.append(leg(z, 0.0103 + r, arc=(theta, theta), count=1)[0][0])
    rope(im, pts, r, m["hemp"])
    p = leg(z0 + 0.005, 0.0103 + 2 * r, arc=(0.0, 0.0), count=1)[0][0]
    q = leg(z0 + 0.005, 0.0203 + 2 * r, arc=(0.0, 0.0), count=1)[0][0]
    knot_and_ends(im, p, (q - p).normalized(), Vector((0.0, 0.0, -1.0)), r, m["hemp"], ends=(0.026, 0.020))
    return P(both(im), "leg", 30.0)


# ------------------------------------------------------------------------------------------------ rare: trophies

def fang(im, base, down, out, length, mat, rng):
    side = down.cross(out).normalized()
    curve = rng.uniform(0.25, 0.40)
    pts = [base + down * (length * u) + out * (curve * length * u * u) + side * (0.08 * length * math.sin(math.pi * u)) for u in
           (0.0, 0.25, 0.5, 0.75, 1.0)]
    K.tube(im, pts, [0.0043, 0.0040, 0.0031, 0.0018, 0.0004], seg=8, mat=mat)


def feather(im, base, down, out, length, m, rng):
    side = down.cross(out).normalized()
    along = (down + side * rng.uniform(-0.15, 0.15)).normalized()
    K.tube(im, [base, base + along * (length * 0.18)], [0.0009, 0.0007], seg=5, mat=m["bone"])
    elt13.el.leaf_piece(im, base + along * (length * 0.12) + out * 0.0008, along, out, length * 0.88, length * 0.13, m["feather"], ridge=0.30,
                        thick=0.0008, curl=rng.uniform(0.04, 0.10), bend=rng.uniform(-0.10, 0.10), rows=9)


def trophies(m, kind, below):
    """Rare up: a cord slung round the left upper arm below the rope, fangs and feathers hanging from it."""
    im = IM("ol.lt-trophies")
    rng = random.Random(7)
    g0 = 0.0058 + 0.0016 * 0.0 + 0.0014
    top = below + 0.010
    pts = []
    for i in range(41):
        u = i / 40
        theta = -70.0 + 140.0 * u
        share = top + 0.030 * math.sin(math.pi * u)
        pts.append(arm(share, g0 + 0.0002, arc=(theta, theta), count=1)[0][0])
    K.tube(im, pts, 0.0014, seg=6, mat=m["dark"])
    for k, (theta, what) in enumerate(((-40.0, "fang"), (-20.0, "feather"), (0.0, "fang"), (20.0, "feather"), (40.0, "fang"))):
        u = (theta + 70.0) / 140.0
        share = top + 0.030 * math.sin(math.pi * u)
        p, n = arm_out(share, theta, g0 + 0.0012)
        down = arm_down(share)
        down = (down - n * down.dot(n)).normalized()
        K.bead(im, p, 0.0022, m["hemp"], seg=8)
        if what == "fang":
            fang(im, p + down * 0.0016 + n * 0.0030, down, n, 0.032 if theta == 0 else 0.026, m["bone"], rng)
        else:
            feather(im, p + down * 0.0012 + n * 0.0012, down, n, 0.070, m, rng)
    return P(im, "arm", 30.0)


# ------------------------------------------------------------------------------------------------ epic: finery

CHAIN_LOW = 1.205          # the swag's lowest point (the template's height; at() gives built points)


def chain_path(at, e, n=60):
    """[(point, outward)] along the chain's swag from the left shoulder to the right."""
    z_end = light13.neckline(40.0) - 0.010
    z_low = CHAIN_LOW
    out = []
    for i in range(n + 1):
        a = 40.0 - 80.0 * i / n
        z = z_end - (z_end - z_low) * (1 - (a / 40.0) ** 2)
        p = at(z, a, e)[0]
        q = at(z, a, e + 0.010)[0]
        out.append((p, (q - p).normalized()))
    return out


def gold_chain(m, geo, kind, tier):
    """Epic up: a noble's gold chain swagged across the chest from shoulder to shoulder; legendary a looted charm hanging
    from it, its green stone alight."""
    at = geo["trunk"]
    e = ON[kind] + 0.0024
    im = IM("ol.lt-chain")
    dense = chain_path(at, e, 240)
    path = [p for p, _ in dense]
    pts = resample(path, 0.0102)
    for i, p in enumerate(pts):
        t = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
        nn = min(dense, key=lambda pn: (pn[0] - p).length)[1]
        nn = (nn - t * nn.dot(t)).normalized()
        # a curb chain: heavy flattened links lying nearly flat, tilted each way in turn
        tilt = math.radians(32.0 if i % 2 == 0 else -32.0)
        axis = (nn * math.cos(tilt) + t.cross(nn).normalized() * math.sin(tilt)).normalized()
        X = t
        Y = axis.cross(X)
        M = Matrix(((X.x, Y.x, axis.x, p.x), (X.y, Y.y, axis.y, p.y), (X.z, Y.z, axis.z, p.z), (0.0, 0.0, 0.0, 1.0)))
        M = M @ Matrix.Diagonal((1.25, 1.0, 1.0, 1.0))
        K.torus(im, 0.0060, 0.0021, m["gold"], seg=18, around=8, flat=0.60, matrix=M)
    out = [P(im, "trunk", 30.0)]
    if tier >= 4:
        charm = IM("ol.lt-charm")
        low = chain_path(at, e, 60)[30][0]
        onto = front_onto(at, ON[kind] + 0.0004)
        p, n = onto(0.0, CHAIN_LOW - 0.031)
        M = axis_frame(p, n)
        K.lathe(charm, [(0.0, 0.0046), (0.0135, 0.0044), (0.0200, 0.0034), (0.0226, 0.0018), (0.0222, 0.0), (0.0, 0.0)], seg=32, mat=m["gold"],
                axis_matrix=M)
        K.torus(charm, 0.0212, 0.0017, m["gold"], seg=32, around=8, matrix=M @ Matrix.Translation((0.0, 0.0, 0.0038)))
        K.gem(charm, M @ Vector((0.0, 0.0, 0.0042)), 0.0145, facets=10, mat=m["glow"], back=False, axis_matrix=M)
        # the bail up to the chain
        top = p + (low - p).normalized() * 0.0215
        K.tube(charm, [top + n * 0.0018, low + n * 0.0004], 0.0012, seg=6, mat=m["gold"])
        K.torus(charm, 0.0034, 0.0010, m["gold"], seg=14, around=6,
                matrix=lay_frame(top + n * 0.0016, n) @ Matrix.Rotation(math.pi / 2, 4, "X"))
        out.append(P(charm, "trunk", 30.0))
    return out


def silk_sash(m, geo, kind, outer):
    """Epic up: a noble's silk sash in blue round the waist above the belt, knotted at the left hip, its ends hanging
    down the thigh."""
    z0, z1, _ = elt13.BELT[kind]
    z = z1 + 0.012
    im = IM("ol.lt-silk")
    cs, ns = [], []
    for i in range(121):
        a = 360.0 * i / 120
        zz = z + 0.004 * math.sin(math.radians(a) * 3) + 0.002 * math.sin(math.radians(a) * 7)
        p = outer.at(zz, a, 0.0012)[0]
        q = outer.at(zz, a, 0.0112)[0]
        cs.append(p)
        ns.append((q - p).normalized())
    ribbon(im, cs, ns, 0.0145, 0.0014, m["silk"], seg=10, caps=False)
    a = 78.0
    p, c = outer.at(z, a, 0.0060), None
    p = p[0]
    q = outer.at(z, a, 0.0160)[0]
    out_d = (q - p).normalized()
    side = UP.cross(out_d).normalized()
    lump(im, p, side, UP, out_d, 0.0190, 0.0155, 0.0105, m["silk"])
    ends = IM("ol.lt-silk-ends")
    for k, (da, length, w) in enumerate(((-6.0, 0.190, 0.030), (7.0, 0.150, 0.026))):
        tc, tn = [], []
        for i in range(17):
            u = i / 16
            zz = z - 0.010 - length * u
            aa = a + da + 4.0 * u * (1 if k else -1)
            pp = outer.at(zz, aa, 0.0030 + 0.0012 * k)[0]
            qq = outer.at(zz, aa, 0.0130 + 0.0012 * k)[0]
            tc.append(pp)
            tn.append((qq - pp).normalized())
        ribbon(ends, tc, tn, w / 2, 0.0010, m["silk"], seg=8)
    return [P(im, "trunk", 30.0), P(ends, "side-skirt", 30.0)]


# ------------------------------------------------------------------------------------------------ the look

def look_of(kind, m):
    m = materials_ol(m)
    tier = m["tier"]
    look = dict(bind=m["rust"] if kind == "scale-armor" else None, cover="ol.canvas", cover_edge=m["hemp"], rivet=m["rust"], buckle=m["rust"],
                bracer_rim=None, scale_mats=scale_mats(m), skirt_mats=scale_mats(m), scale_tip=scale_tip(m))
    if kind == "brigandine":
        look["rivet_fn"] = brigandine_nail(m)

    def extras(ctx, m, geo):
        out = []
        outer = Outer(kind, geo)
        if kind == "brigandine":
            out.append(brigandine_patches(m, geo))
        elif kind == "leather-armor":
            out.append(leather_patches(m, geo))
        part, below = shoulder_rope(m, kind, tier)
        out.append(part)
        out += rag_bracers(m, tier)
        out.append(scarf(m, geo, kind))
        if tier >= 1:
            out.append(edge_nails(m, geo, kind))
            out.append(boot_rope(m))
        if tier >= 2:
            out.append(trophies(m, kind, below))
        if tier >= 3:
            out += gold_chain(m, geo, kind, tier)
            out += silk_sash(m, geo, kind, outer)
        return out
    look["extras"] = extras
    return look


TYPES = {k: (lambda ctx, tier, k=k: light13.build(k, tier, ctx, MAKER, look_of)) for k in ("scale-armor", "brigandine", "leather-armor")}


def outfit(kind, tier, ctx):
    out = []
    for one in kind.split("+"):
        out += TYPES[one](ctx, tier)
    return out
