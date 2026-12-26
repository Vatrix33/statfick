# elt13.py: Elven's light armour (GM3 step 13, the manager's scratch) on light13's frame (Q162-Q168). The user's
# answers (2026-12-14): Q175 smooth and flowing: ordinary round scales and plain plates, the elegance from long curved
# seams and a sash across the chest (no leaf shapes in the armour itself); Q179 pale: a white silk sash, the
# brigandine's cover a pale grey-green, the seams lined in silver; Q176 the ladder as its weapons' (Q22): common the
# plain vest, its seams and sash; uncommon a living vine climbing from the hem, its leaves veined; rare gilding (the
# silver turns gold), gold leaves at the shoulders and an oval green stone at the breast (a brooch on the sash); epic
# leaves and tendrils spreading to the bracers and the back; legendary gold leaf wings sweeping up from the shoulders and
# glowing blossoms on the vines.
import math

from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

import el
import itemkit as K
import light13
from arm13 import P
from fitkit import arm, both
from itemkit import IM, smoothstep

MAKER = "elven"
K.material("el.silver", "#eef1f5", "#9ba4b1", band=0.30, shine=("#ffffff", 0.40, 0.40))
K.material("el.sash", "#f7f6f0", "#c6cbc8", band=0.30)
K.material("el.cover", "#c2ccb9", "#8a9784", band=0.30)
ON = {"scale-armor": 0.0008, "brigandine": 0.0022, "leather-armor": 0.0020}   # over geo["trunk"]: clear of scales, rivets, stitches
BELT = {"scale-armor": (0.976, 1.004, 0.0072), "brigandine": (0.976, 1.004, 0.0060), "leather-armor": (0.948, 0.976, 0.0052)}
SASH_W, SASH_T = 0.019, 0.0018
SEAM_W, SEAM_T = 0.0040, 0.0011     # the seams' band: half-width, half-thickness
# the sash from its knot at the right hip up the front to the left shoulder, and from the left shoulder down the back and
# round the right side to the knot (degrees, z)
SASH_FRONT = [(-38.0, 1.046), (-12.0, 1.122), (14.0, 1.206), (38.0, 1.284), (56.0, 1.330)]
SASH_BACK = [(124.0, 1.330), (146.0, 1.262), (176.0, 1.168), (206.0, 1.098), (238.0, 1.058), (270.0, 1.044), (300.0, 1.042),
             (322.0, 1.046)]


def materials_el(m):
    tier = m["tier"]
    part = m["shell_part"]
    m["gold"] = m["trim"]
    m["line"] = m["gold"] if tier >= 2 else "el.silver"
    m["leaf"] = part.m("accent")
    m["stem"] = part.m("wrap")
    m["part"] = part
    return m


# ------------------------------------------------------------------------------------------------ curves

def spline(keys, n):
    """n points through keys [(a, z)] (Catmull-Rom)."""
    ext = [keys[0]] + list(keys) + [keys[-1]]
    segs = len(keys) - 1
    out = []
    for i in range(n):
        s = i / (n - 1) * segs
        j = min(int(s), segs - 1)
        t = s - j
        p0, p1, p2, p3 = ext[j], ext[j + 1], ext[j + 2], ext[j + 3]

        def cr(a, b, c, d):
            return 0.5 * (2 * b + (-a + c) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (-a + 3 * b - 3 * c + d) * t ** 3)
        out.append((cr(p0[0], p1[0], p2[0], p3[0]), cr(p0[1], p1[1], p2[1], p3[1])))
    return out


def interp(path, a):
    """z of a path [(a, z)] (a rising) at a; None outside it."""
    if a < path[0][0] or a > path[-1][0]:
        return None
    for (a0, z0), (a1, z1) in zip(path, path[1:]):
        if a0 <= a <= a1:
            return z0 + (z1 - z0) * (a - a0) / max(a1 - a0, 1e-9)
    return None


def ribbon(im, centres, normals, width, thick, mat, seg=14, caps=True):
    """A flat band (silk) along centres, lying across the normals: half-width `width` (a number or one per point),
    half-thickness `thick`, its faces flat and its edges rounded."""
    rings = []
    n = len(centres)
    for i, (c, nn) in enumerate(zip(centres, normals)):
        t = (centres[min(i + 1, n - 1)] - centres[max(i - 1, 0)]).normalized()
        nn = (nn - t * nn.dot(t)).normalized()
        w = t.cross(nn)
        W = width[i] if isinstance(width, (list, tuple)) else width
        ring = []
        for k in range(seg):
            th = 2 * math.pi * k / seg
            cx, sx = math.cos(th), math.sin(th)
            ring.append(c + w * (math.copysign(abs(cx) ** 0.55, cx) * W) - nn * (math.copysign(abs(sx) ** 0.55, sx) * thick))
        rings.append(im.add(ring))
    for r0, r1 in zip(rings, rings[1:]):
        im.bridge(r0, r1, mat)
    if caps:
        im.fan(rings[0], centres[0], mat, flip=True)
        im.fan(rings[-1], centres[-1], mat)


def lump(im, c, ax, ay, az, rx, ry, rz, mat, seg=16, rows=9):
    """A rounded lump (an ellipsoid) about c on the axes ax, ay, az with those radii."""
    m = Matrix((
        (ax.x * rx, ay.x * ry, az.x * rz, c.x),
        (ax.y * rx, ay.y * ry, az.y * rz, c.y),
        (ax.z * rx, ay.z * ry, az.z * rz, c.z),
        (0.0, 0.0, 0.0, 1.0)))
    profile = [(math.sin(math.pi * i / (rows - 1)), math.cos(math.pi * i / (rows - 1))) for i in range(rows)]
    K.lathe(im, profile, seg=seg, mat=mat, axis_matrix=m)


def tendril(im, p, n, t, length, radius, mat, way=1):
    """A tendril: from p along t, curling ever tighter to the side `way`, lying on the surface (normal n)."""
    n = Vector(n).normalized()
    t = (Vector(t) - n * Vector(t).dot(n)).normalized()
    side = n.cross(t) * way
    pts, q, heading = [Vector(p)], Vector(p), 0.0
    steps = 22
    for i in range(1, steps + 1):
        u = i / steps
        heading += 3.2 * math.pi * u ** 1.6 / steps * 2.2
        ds = length / steps * (1.0 - 0.55 * u)
        q = q + (t * math.cos(heading) + side * math.sin(heading)) * ds
        pts.append(q + n * (0.0010 * u))
    K.tube(im, pts, [radius * (1 - 0.6 * i / steps) for i in range(len(pts))], seg=6, mat=mat)


# ------------------------------------------------------------------------------------------------ surfaces

class Outer:
    """The outermost face of the armour at (z, degrees): the vest (over its scales), the belt, the sash, the skirt (or the
    tunic's skirt) below: things laid over the armour (a vine, the sash's tails) rise over each in turn. at(z, a, e) ->
    (point e beyond it, outward)."""

    def __init__(self, kind, geo):
        self.kind, self.geo = kind, geo
        z0, z1, g = BELT[kind]
        self.belt = (z0, z1, light13.trunk_surface(lambda d, z, g=g: light13.vest_g(d, z) - light13.VEST_G + g))
        self.bottom = geo["bottom"]
        hem = geo["hem"]
        if geo["skirt"] is None:
            self.skirts = [(light13.skirt_surface(0.905, 0.800, 0.0070), 0.0040, None)]
        else:
            fr = light13.skirt_surface(0.915, hem, light13.VEST_G + 0.0100, legs=0.036, kx=0.5, ky=1.0)
            self.skirts = [(geo["skirt"], 0.0050, None), (fr, 0.0050, (-24.0, 24.0)), (fr, 0.0050, (156.0, 204.0))]
        self.sash = None

    def at(self, z, a, e):
        p, c = self.geo["trunk"](min(z, 1.36), a, ON[self.kind])
        d = Vector((p.x - c.x, p.y - c.y, 0.0)).normalized()

        def beyond(q):
            return (q - c).dot(d) - (p - c).dot(d)
        extra = 0.0 if z >= self.bottom - 0.004 else -1.0
        z0, z1, belt = self.belt
        w = smoothstep(z0 - 0.010, z0 - 0.002, z) * smoothstep(z1 + 0.010, z1 + 0.002, z)
        if w > 0.0:
            extra = max(extra, beyond(belt(z, a, 0.0)[0]) * w)
        if z <= 0.918:
            for surf, more, span in self.skirts:
                aa = ((a + 180.0) % 360.0) - 180.0
                if span is None or span[0] <= aa <= span[1] or span[0] <= aa % 360.0 <= span[1]:
                    extra = max(extra, beyond(surf(z, a, more)[0]))
        if self.sash is not None:
            zs = self.sash(a)
            if zs is not None:
                edge = SASH_W * 1.35
                w = smoothstep(edge + 0.010, edge + 0.002, abs(z - zs))
                extra = max(extra, (SASH_GAP + 2 * SASH_T) * w)
        if extra < 0.0:
            extra = 0.0
        return p + d * (extra + e), d


SASH_GAP = 0.0012


def sash_z(a):
    """The sash's middle's height where it crosses degrees a on the front or the back (None where it doesn't)."""
    aa = ((a + 180.0) % 360.0) - 180.0
    z = interp(SASH_DENSE[0], aa)
    if z is None:
        z = interp(SASH_DENSE[1], a % 360.0)
    return z


SASH_DENSE = (spline(SASH_FRONT, 80), spline(SASH_BACK, 120))


def body_tree(ctx):
    pts, polys = [], []
    for name in ("top", "torso", "arm", "arm-right"):
        obj = ctx["pieces"].get(name)
        if not obj:
            continue
        base = len(pts)
        pts += [obj.matrix_world @ v.co for v in obj.data.vertices]
        polys += [tuple(base + i for i in p.vertices) for p in obj.data.polygons]
    return BVHTree.FromPolygons(pts, polys)


# ------------------------------------------------------------------------------------------------ the sash

def sash(ctx, m, kind, geo, outer):
    """The white silk sash from the left shoulder to the right hip, front and back, over the shoulder's top, knotted at
    the front of the right hip with two tails hanging from the knot."""
    at = geo["trunk"]
    e = ON[kind] + SASH_GAP + SASH_T
    im = IM("el.lt-sash")

    def on(path):
        cs, ns = [], []
        for a, z in path:
            p = at(z, a, e)[0]
            q = at(z, a, e + 0.010)[0]
            cs.append(p)
            ns.append((q - p).normalized())
        return cs, ns
    fc, fn = on(SASH_DENSE[0])
    bc, bn = on(SASH_DENSE[1])
    # over the shoulder: from the front's top to the back's, lifted over the body's top (ray cast from above)
    tree = body_tree(ctx)
    p1, p2 = fc[-1], bc[0]
    bridge, bnorm = [], []
    for i in range(1, 12):
        s = i / 12
        q = p1.lerp(p2, s)
        q.x *= 1.0 - 0.15 * math.sin(math.pi * s)
        hit = tree.ray_cast(Vector((q.x, q.y, 1.9)), Vector((0.0, 0.0, -1.0)), 1.2)
        top = (hit[0].z + 0.0068 + SASH_T) if hit[0] is not None else q.z
        lift = max(q.z + 0.014 * math.sin(math.pi * s), top, 1.3600 + SASH_T)
        bridge.append(Vector((q.x, q.y, lift)))
        bnorm.append(hit[1] if hit[0] is not None else Vector((0.0, 0.0, 1.0)))
    # smooth the bridge's heights into the ends
    zs = [p1.z] + [b.z for b in bridge] + [p2.z]
    for _ in range(3):
        zs = [zs[0]] + [max(zs[i], (zs[i - 1] + 2 * zs[i] + zs[i + 1]) / 4) for i in range(1, len(zs) - 1)] + [zs[-1]]
    for i, b in enumerate(bridge):
        b.z = zs[i + 1]
    cs = fc + bridge + bc
    ns = fn + bnorm + bn
    # a slow ripple in its width (silk, not a strap)
    widths = [SASH_W * (1.0 + 0.06 * math.sin(i * 0.37)) for i in range(len(cs))]
    ribbon(im, cs, ns, widths, SASH_T, "el.sash", caps=False)
    out = [P(im, "trunk", 30.0)]
    # the knot and its tails
    ka, kz = SASH_FRONT[0]
    kp = at(kz, ka, e + SASH_T + 0.0030)[0]
    kq = at(kz, ka, e + SASH_T + 0.0130)[0]
    kn = (kq - kp).normalized()
    knot = IM("el.lt-sash-knot")
    across = Vector((0.0, 0.0, 1.0)).cross(kn).normalized()
    up = kn.cross(across).normalized()
    lump(knot, kp - kn * 0.0010, across, up, kn, 0.0150, 0.0118, 0.0072, "el.sash")
    out.append(P(knot, "trunk", 30.0))
    tails = IM("el.lt-sash-tails")
    for keys, w0 in (([(-35.0, 1.032), (-32.0, 0.968), (-30.0, 0.900), (-29.0, 0.838)], 0.0150),
                     ([(-41.5, 1.032), (-45.0, 0.972), (-48.0, 0.912), (-50.0, 0.872)], 0.0135)):
        path = spline(keys, 24)
        cs, ns, ws = [], [], []
        for i, (a, z) in enumerate(path):
            p, d = outer.at(z, a, SASH_T + 0.0016)
            cs.append(p)
            ns.append(d)
            u = i / (len(path) - 1)
            ws.append(w0 * (1.0 + 0.10 * u) * (1.0 - 0.80 * smoothstep(0.86, 1.0, u)))
        ribbon(tails, cs, ns, ws, SASH_T * 0.9, "el.sash")
    out.append(P(tails, "side-skirt", 30.0))
    return out


def brooch(m, geo, kind):
    """Rare up: the oval green stone at the breast, set in gold on the sash, a gold leaf either side."""
    at = geo["trunk"]
    e = ON[kind] + SASH_GAP + 2 * SASH_T + 0.0004
    a, z = min(SASH_DENSE[0], key=lambda q: abs(q[1] - 1.206))
    c = at(z, a, e)[0]
    n = (at(z, a, e + 0.010)[0] - c).normalized()
    up = Vector((0.0, 0.0, 1.0))
    up = (up - n * up.dot(n)).normalized()
    side = n.cross(up)
    im = IM("el.lt-brooch")
    el.drop(im, c + n * 0.0016, n, 0.0140, 0.0098, m["gem"], up=up)
    rim = [c + n * 0.0016 + up * (0.0158 * math.cos(2 * math.pi * k / 24)) + side * (0.0118 * math.sin(2 * math.pi * k / 24)) for k in range(24)]
    K.tube(im, rim + rim[:1], 0.0017, seg=8, mat=m["gold"], caps=False)
    back = [c + up * (0.0152 * math.cos(2 * math.pi * k / 24)) + side * (0.0112 * math.sin(2 * math.pi * k / 24)) for k in range(24)]
    K.tube(im, back + back[:1], 0.0020, seg=8, mat=m["gold"], caps=False)
    for way in (1, -1):
        el.leaf_piece(im, c + side * (way * 0.0134) + n * 0.0010, side * way + up * 0.25, n, 0.0210, 0.0072, m["gold"], curl=0.12, rows=8)
    return P(im, "trunk", 30.0)


# ------------------------------------------------------------------------------------------------ seams

def seam_keys(side, back, top, bottom):
    if back:
        k = [(44.0, top), (34.0, 1.236), (24.0, 1.140), (16.0, 1.052), (15.0, 0.990), (18.0, bottom + 0.008)]
        return [(180.0 - side * a, z) for a, z in k]
    k = [(46.0, top), (37.0, 1.252), (28.0, 1.160), (18.0, 1.064), (16.0, 0.992), (19.0, bottom + 0.008)]
    return [(side * a, z) for a, z in k]


def runs(points, keep):
    """The runs of consecutive points that keep(point) holds for."""
    out, cur = [], []
    for p in points:
        if keep(p):
            cur.append(p)
        else:
            if len(cur) >= 3:
                out.append(cur)
            cur = []
    if len(cur) >= 3:
        out.append(cur)
    return out


def seams(m, geo, kind):
    """The long curved seams, lined in silver (gold from rare): from each shoulder down over the bust's side, in to the
    waist and a little out to the hem, front and back; they pass under the belt and the sash."""
    at = geo["trunk"]
    z0, z1, _ = BELT[kind]
    im = IM("el.lt-seams")
    for back in (False, True):
        for side in (1, -1):
            a_top = 180.0 - side * 44.0 if back else side * 46.0
            top = light13.neckline(a_top) - 0.012
            path = spline(seam_keys(side, back, top, geo["bottom"]), 70)

            def keep(q):
                a, z = q
                if z0 - 0.006 <= z <= z1 + 0.006:
                    return False
                zs = sash_z(a)
                return zs is None or abs(z - zs) > SASH_W * 1.25 + 0.004
            for run in runs(path, keep):
                cs = [at(z, a, ON[kind] + SEAM_T + 0.0004)[0] for a, z in run]
                ns = [(at(z, a, ON[kind] + 0.0104)[0] - at(z, a, ON[kind] + 0.0004)[0]).normalized() for a, z in run]
                ribbon(im, cs, ns, SEAM_W, SEAM_T, m["line"], seg=10)
    return P(im, "trunk", 30.0)


# ------------------------------------------------------------------------------------------------ living things

def vine_along(im, leaves, outer, keys, n, m, z_hi, leaf_every=5, leaf_len=0.030, weave=3.2, phase=0.0, e=0.0066):
    """A living vine along a seam's keys (only below z_hi), weaving across it, its leaves sprouting either side by turns."""
    path = [(a + weave * math.sin(phase + 5.0 * math.pi * i / (n - 1)), z) for i, (a, z) in enumerate(spline(keys, n))]
    path = [q for q in path if q[1] <= z_hi]
    path.sort(key=lambda q: q[1])               # from the hem up
    pts, nrm = [], []
    for a, z in path:
        p, d = outer.at(z, a, e)
        pts.append(p)
        nrm.append(d)
    el.vine(im, pts, 0.0026, m["stem"], taper=0.45)
    way = 1
    for i in range(3, len(pts) - 2, leaf_every):
        t = (pts[i + 1] - pts[i - 1]).normalized()
        along = (t * 0.55 + nrm[i].cross(t) * (0.85 * way)).normalized()
        el.leaf_piece(leaves, pts[i] + nrm[i] * 0.0008, along, nrm[i], leaf_len * (0.85 + 0.15 * (i % 3) / 2), leaf_len * 0.36,
                      m["leaf"], ridge=0.30, curl=0.18, rows=8)
        way = -way
    return pts, nrm


def front_vine(m, geo, kind, outer, tier):
    """Uncommon up: a living vine climbing the left front seam from the hem to the bust, leaves either side; epic a tendril
    at its top; legendary blossoms along it."""
    im = IM("el.lt-vine")
    leaves = IM("el.lt-vine-leaves")
    keys = seam_keys(1, False, light13.neckline(46.0) - 0.012, geo["bottom"])
    pts, nrm = vine_along(im, leaves, outer, keys, 64, m, 1.214)
    out = [P(im, "trunk", 30.0), P(leaves, "trunk", 30.0)]
    if tier >= 3:
        t = (pts[-1] - pts[-3]).normalized()
        tendril(im, pts[-1], nrm[-1], t, 0.032, 0.0011, m["stem"], way=1)
        k = len(pts) * 2 // 3
        tendril(im, pts[k], nrm[k], (pts[k + 1] - pts[k - 1]).normalized().lerp(nrm[k].cross(Vector((0, 0, 1))), 0.6), 0.024, 0.0009,
                m["stem"], way=-1)
    if tier >= 4:
        out += blossoms(m, [(pts[-1], nrm[-1], 0.0175), (pts[len(pts) // 2], nrm[len(pts) // 2], 0.0130),
                            (pts[len(pts) // 5], nrm[len(pts) // 5], 0.0120)], "el.lt-vine", "trunk")
    return out


def back_vine(m, geo, kind, outer, tier):
    """Epic up: a vine climbing the right back seam from the hem over the sash to the shoulder blade, leaves and a
    tendril; legendary blossoms."""
    im = IM("el.lt-back-vine")
    leaves = IM("el.lt-back-vine-leaves")
    keys = seam_keys(-1, True, light13.neckline(224.0) - 0.012, geo["bottom"])
    pts, nrm = vine_along(im, leaves, outer, keys, 64, m, 1.250, phase=1.3)
    t = (pts[-1] - pts[-3]).normalized()
    tendril(im, pts[-1], nrm[-1], t, 0.030, 0.0011, m["stem"], way=-1)
    out = [P(im, "trunk", 30.0), P(leaves, "trunk", 30.0)]
    if tier >= 4:
        out += blossoms(m, [(pts[-1], nrm[-1], 0.0170), (pts[len(pts) // 2], nrm[len(pts) // 2], 0.0130)], "el.lt-back-vine", "trunk")
    return out


def blossoms(m, spots, name, rule):
    petals = IM(f"{name}-petals")
    hearts = IM(f"{name}-hearts")
    for k, (p, n, r) in enumerate(spots):
        el.blossom(m["part"], petals, hearts, p + n * 0.0016, n, r, count=5, turn=0.7 * k)
    return [P(petals, rule, 30.0), P(hearts, rule, 30.0)]


def bracer_vines(m, tier):
    """Epic up: a vine winding round each bracer, leaves and a tendril; legendary a blossom."""
    s0, s1 = light13.BRACER
    im = IM("el.lt-bracer-vine")
    leaves = IM("el.lt-bracer-leaves")
    pts, nrm = [], []
    n = 40
    for i in range(n):
        u = i / (n - 1)
        share = s0 + 0.04 + (s1 - s0 - 0.08) * u
        theta = 200.0 + 420.0 * u
        g = 0.0060 + 0.0018 * smoothstep(0.0, 1.0, (share - s0) / (s1 - s0)) + 0.0030 + 0.0052
        p = arm(share, g, arc=(theta, theta), count=1)[0][0]
        q = arm(share, g + 0.010, arc=(theta, theta), count=1)[0][0]
        pts.append(p)
        nrm.append((q - p).normalized())
    el.vine(im, pts, 0.0017, m["stem"], taper=0.5)
    way = 1
    for i in range(3, n - 2, 6):
        t = (pts[i + 1] - pts[i - 1]).normalized()
        along = (t * 0.55 + nrm[i].cross(t) * (0.85 * way)).normalized()
        el.leaf_piece(leaves, pts[i] + nrm[i] * 0.0008, along, nrm[i], 0.018, 0.0066, m["leaf"], ridge=0.30, curl=0.15, rows=8)
        way = -way
    tendril(im, pts[-1], nrm[-1], (pts[-1] - pts[-3]).normalized(), 0.022, 0.0009, m["stem"])
    out = [P(both(im), "bone:forearm.{s}", 30.0), P(both(leaves), "bone:forearm.{s}", 30.0)]
    if tier >= 4:
        petals = IM("el.lt-bracer-petals")
        hearts = IM("el.lt-bracer-hearts")
        k = n // 2
        el.blossom(m["part"], petals, hearts, pts[k] + nrm[k] * 0.0016, nrm[k], 0.0120, count=5)
        out += [P(both(petals), "bone:forearm.{s}", 30.0), P(both(hearts), "bone:forearm.{s}", 30.0)]
    return out


def shoulder_leaves(m, kind):
    """Rare up: a fan of five gold leaves over the top of each sleeve, from just below the vest's edge (over the leather's
    shoulder cap) down the outside of the upper arm, overlapping, every other one on top."""
    im = IM("el.lt-shoulder-leaves")
    leather = kind == "leather-armor"
    g = 0.0166 if leather else 0.0098
    s_a = 0.122 if leather else 0.112
    for i, theta in enumerate((-64.0, -32.0, 0.0, 32.0, 64.0)):
        gg = g + (0.0014 if i % 2 else 0.0)
        length = 0.060 if i == 2 else 0.054
        base = arm(s_a, gg, arc=(theta, theta), count=1)[0][0]
        tip = arm(s_a + 0.10, gg, arc=(theta * 1.10, theta * 1.10), count=1)[0][0]
        n = (arm(s_a, gg + 0.010, arc=(theta, theta), count=1)[0][0] - base).normalized()
        el.leaf_piece(im, base, (tip - base).normalized(), n, length, length * 0.36, m["gold"], ridge=0.30, curl=0.06, rows=10,
                      thick=0.0012)
    return P(both(im), "arm", 30.0)


def wings(m, geo, kind):
    """Legendary: gold leaf wings sweeping up from the back of the shoulders, six long leaves either side fanning up and
    out like a wing's feathers, standing off the back, inboard of the shoulders (the arms swing clear of them)."""
    at = geo["trunk"]
    im = IM("el.lt-wings")
    a, z = 146.0, 1.296
    base = at(z, a, ON[kind] + 0.0030)[0]
    face = Vector((0.0, 1.0, -0.48)).normalized()
    for k, (phi, length) in enumerate(((4.0, 0.145), (15.0, 0.180), (26.0, 0.195), (37.0, 0.185), (48.0, 0.160), (59.0, 0.125),
                                       (70.0, 0.090))):
        d = Vector((math.sin(math.radians(phi)), 0.48, math.cos(math.radians(phi)))).normalized()
        el.leaf_piece(im, base + d * 0.006 + face * (0.0016 * k), d, face, length, 0.012 + 0.060 * length, m["gold"], ridge=0.32,
                      curl=-0.08, bend=0.05, rows=14, thick=0.0016, both=True)
    K.bead(im, base + face * 0.004, 0.0085, m["gold"], seg=12)
    return P(both(im), "trunk", 30.0)


# ------------------------------------------------------------------------------------------------ the look

def look_of(kind, m):
    m = materials_el(m)
    tier = m["tier"]
    line = m["line"]
    look = dict(bind=line, cover="el.cover", cover_edge=line, rivet=m["gold"] if tier >= 2 else m["shell_metal"],
                buckle=line, bracer_rim=line, baldric=False)

    def extras(ctx, m, geo):
        out = []
        outer = Outer(kind, geo)
        out.append(seams(m, geo, kind))
        out += sash(ctx, m, kind, geo, outer)
        outer.sash = sash_z
        if tier >= 1:
            out += front_vine(m, geo, kind, outer, tier)
        if tier >= 2:
            out.append(brooch(m, geo, kind))
            out.append(shoulder_leaves(m, kind))
        if tier >= 3:
            out += back_vine(m, geo, kind, outer, tier)
            out += bracer_vines(m, tier)
        if tier >= 4:
            out.append(wings(m, geo, kind))
        return out
    look["extras"] = extras
    return look


TYPES = {k: (lambda ctx, tier, k=k: light13.build(k, tier, ctx, MAKER, look_of)) for k in ("scale-armor", "brigandine", "leather-armor")}


def outfit(kind, tier, ctx):
    out = []
    for one in kind.split("+"):
        out += TYPES[one](ctx, tier)
    return out
