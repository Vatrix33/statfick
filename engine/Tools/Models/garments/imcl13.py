# imcl13.py: the Institute of Magic's clothing (GM3 step 13, the manager's scratch) on cloth13's frame (Q199-Q205,
# Q208). The user's answers (2026-12-14): Q206 a scholar's gown: a stiff standing collar with two tabs, a slate-blue
# stole with silver ends over the shoulders, a row of small buttons, wards only at the stole's ends; Q207 the ladder as
# its casters' (Q49 rings, star, orbit, motes): common the gown; uncommon silver bands at the cuffs and the hem; rare a
# silver star badge at the breast and on the hood; epic embroidered orbits round the star and along the hem; legendary the
# stole's wards and the orbits' motes glow.
import math

from mathutils import Vector

import cloth13 as C
import cs
import itemkit as K
from arm13 import P, Head
from elt13 import ribbon, spline
from fitkit import both
from itemkit import IM, smoothstep
from oult13 import axis_frame, lay_frame

MAKER = "institute-of-magic"
K.material("im.stole", "#56678a", "#2f3a52", band=0.30)
K.material("im.silver", "#e2e8f1", "#9ba7bb", band=0.30, shine=("#ffffff", 0.30, 0.9))
K.material("im.tab", "#f5f5f1", "#c6cad2", band=0.30)
UP = Vector((0.0, 0.0, 1.0))
STOLE_END = {"robe": 0.925, "coat": 0.925, "garb": 0.930}
STOLE_HALF = 0.0185
BADGE = (-45.0, 1.236)      # (clear of the stole's edge)


def surface(geo, kind):
    """(point, normal) on the garment's outside at (degrees, z) standing e out: the trunk above the hips, the robe's front
    panel below them."""
    def on(a, z, e):
        if z >= C.HIP or kind != "robe":
            return C.torso_at(max(z, C.HIP), a, e)
        return C.on_surface(geo["skirt"], z, a, C.panel_e(z, C.PANEL_OFF, geo["top"]) + e)
    return on


# ------------------------------------------------------------------------------------------------ the collar and tabs

def collar(ctx, m, kind):
    """A stiff standing collar from the neckline up round the neck, open a little at the throat; its top edge banded in
    the trim."""
    head = Head(ctx)
    im = IM("im.collar")
    n = 48
    angles = [8.0 + 344.0 * j / (n - 1) for j in range(n)]

    def row(t, e):
        pts = []
        for a in angles:
            base = C.torso_at(C.neck_z(a) - 0.002, a, 0.0032 + e)[0]
            tall = (0.030 if not C.hood_up() else 0.014) - 0.008 * C.front(a, 2.0)
            z_top = base.z + tall
            r = head.radius(z_top, a) + 0.0095 + e
            ang = math.radians(a)
            top = Vector((r * math.sin(ang), head.cy - r * math.cos(ang), z_top))
            pts.append(base.lerp(top, t))
        return pts
    C.layered(im, [row(i / 7, 0.0) for i in range(8)], [row(i / 7, -0.0018) for i in range(8)], m["weave"], m["lining"],
              closed=False)
    top = row(1.0, 0.0008)
    normals = [Vector((p.x, p.y - head.cy, 0.0)).normalized() for p in top]
    C.band(im, top, normals, 0.0030, m, lift=0.0)
    return P(im, "neck", 40.0)


def tabs(m):
    """The two white bands hanging from the collar's front over the chest."""
    im = IM("im.tabs")
    for side in (1, -1):
        a = side * 4.2
        zs = [C.neck_z(a) - 0.004 - 0.052 * i / 12 for i in range(13)]
        cs_, ns = zip(*[C.torso_at(z, a + side * 0.9 * i / 12, 0.0044) for i, z in enumerate(zs)])
        ribbon(im, list(cs_), list(ns), [0.0068 + 0.0016 * i / 12 for i in range(13)], 0.0007, "im.tab", seg=10)
    return P(im, "trunk", 40.0)


# ------------------------------------------------------------------------------------------------ the stole

def stole_e(z):
    return 0.0048 + 0.0052 * smoothstep(1.070, 0.992, z)


HANG = [None]


def stole_at(z, lift):
    """(point, normal) on the stole's front run at a height, `lift` off it."""
    best = min(HANG[0], key=lambda r: abs(r[0][1] - z) if r[0][0] < 30.0 else 9.0)
    (a, zz), p, n = best
    return p + n * lift + UP * (z - zz), n


def clear_edges(pts, ns, path):
    """The stole lifted where the cloth stood over its edges (beside the bust): it lies across the hollow."""
    from mathutils.bvhtree import BVHTree
    zs = [1.350 - (1.350 - 1.000) * i / 60 for i in range(61)]
    grid = [[C.torso_at(z, -20.0 + 2.5 * j, 0.0)[0] for j in range(45)] for z in zs]
    cols = len(grid[0])
    tree = BVHTree.FromPolygons([p for row in grid for p in row],
                                [(i * cols + j, i * cols + j + 1, (i + 1) * cols + j + 1, (i + 1) * cols + j) for i in range(60) for j in range(cols - 1)])
    need = []
    for i, (p, n) in enumerate(zip(pts, ns)):
        up = 0.0
        if 1.010 < p.z and path[i][1] < 1.3385 and path[i][0] < 76.0:      # (to 1.326 built and 60 until Q275 raised the bust)
            t = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
            w = t.cross((n - t * n.dot(t)).normalized()).normalized()
            for f in (-1.0, -0.66, -0.33, 0.33, 0.66, 1.0):
                q = p + w * (STOLE_HALF * f)
                hit = tree.ray_cast(q + n * 0.06, -n, 0.12)
                if hit[0] is not None:
                    up = max(up, (hit[0] - q).dot(n) + 0.0026)
        need.append(up)
    for _ in range(8):
        need = [max(b, (a + 2 * b + c) / 4) for a, b, c in zip([need[0]] + need[:-1], need, need[1:] + [need[-1]])]
    return [p + n * u for p, n, u in zip(pts, ns, need)]


def stole(m, geo, kind, tier):
    """The slate-blue stole round the back of the neck, over the shoulders and down the front, its ends in silver with
    wards written above them (Q206); legendary the wards alight (Q207)."""
    on = surface(geo, kind)
    end = STOLE_END[kind]
    keys = [(180.0, 1.326), (148.0, 1.340), (112.0, C.NECK - 0.006), (72.0, C.NECK - 0.006), (42.0, 1.326), (25.0, 1.286),
            (17.5, 1.200), (15.5, 1.080), (14.5, end)]
    if C.hood_up():
        keys = [(22.0, 1.270), (19.5, 1.238)] + keys[6:]      # from under the cowl's edge
    else:
        keys = [(131.0, 1.296), (119.0, 1.315), (103.0, 1.330), (74.0, 1.332), (45.0, 1.318)] + keys[5:]       # from under the lying hood's side
    path = spline(keys, 90)
    im = IM("im.stole")
    pts, ns = [], []
    for a, z in path:
        tucked = smoothstep(1.256, 1.274, z) if C.hood_up() else 0.0      # close to the chest under the cowl
        e = stole_e(z) * (1 - 0.7 * tucked)
        p, n = on(a, z, e)
        if z < 1.300 and a < 60.0 and tucked < 0.5:
            reach = min(on(a + da, z, e)[0].y for da in (-7.0, 7.0))
            if reach < p.y:
                p = Vector((p.x, reach, p.z))
        if pts and z < 1.300 and a < 60.0 and p.y > pts[-1].y:
            p = Vector((p.x, pts[-1].y, p.z))          # hanging free below the bust or the chest
            n = Vector((n.x * 0.3, -1.0, 0.0)).normalized()
        lie = smoothstep(34.0, 62.0, a)
        if lie > 0.0:                                  # lying flat on the shoulders' slope, not standing by the neck
            t = (on(a, z + 0.010, e)[0] - on(a, z - 0.010, e)[0]).normalized()
            n = n.lerp((n - t * n.dot(t)).normalized(), lie).normalized()
            p = p + n * 0.0020 * lie
        pts.append(p)
        ns.append(n)
    for _ in range(6):                     # soft over the collarbones and the bust, never drawn inward
        soft = [pts[0]] + [(a + b * 2 + c) / 4 for a, b, c in zip(pts, pts[1:], pts[2:])] + [pts[-1]]
        pts = [Vector((q.x, min(q.y, p.y) if p.z < 1.300 and r[0] < 60.0 else q.y, q.z)) for p, q, r in zip(pts, soft, path)]
        ns = [ns[0]] + [(a + b * 2 + c).normalized() for a, b, c in zip(ns, ns[1:], ns[2:])] + [ns[-1]]
    pts = clear_edges(pts, ns, path)
    HANG[0] = list(zip(path, pts, ns))
    ribbon(im, pts, ns, STOLE_HALF, 0.0011, "im.stole", seg=10, caps=True)
    # the silver end and the wards above it
    ward_mat = m["weave_part"].m("rune") if tier >= 4 else "im.silver"
    ends = IM("im.stole-end")
    zs = [end + 0.020 * i / 6 for i in range(7)]
    cs_, ns2 = zip(*[stole_at(z, 0.0016) for z in zs])
    ribbon(ends, list(cs_), list(ns2), STOLE_HALF + 0.0006, 0.0009, "im.silver", seg=10)
    for r_i, z in enumerate((end + 0.032, end + 0.044, end + 0.056)):
        p, n = stole_at(z, 0.0014)
        across = n.cross(UP).normalized()
        x = -STOLE_HALF * 0.70
        k = 0
        while x < STOLE_HALF * 0.70:
            strokes = cs.glyph_strokes(MAKER, 0.006, 0.010, r_i * 7 + k)
            for stroke in strokes:
                seg = [p + across * (x + sx + 0.005) + UP * (sz - 0.003) for sx, sz in stroke]
                if len(seg) >= 2 and (seg[-1] - seg[0]).length > 0.0012:
                    K.tube(ends, seg, 0.00075, seg=5, mat=ward_mat)
            x += 0.011
            k += 1
    im.merge(ends)
    return P(both(im), "trunk", 40.0)


# ------------------------------------------------------------------------------------------------ buttons

def button(im, p, n, mat, r=0.0042):
    K.lathe(im, [(0.0, 0.0024), (r * 0.70, 0.0020), (r, 0.0006), (r * 0.96, 0.0), (0.0, 0.0)], seg=16, mat=mat, axis_matrix=axis_frame(p, n))


def buttons(m, geo, kind):
    im = IM("im.buttons")
    if kind == "robe":
        path, _ = geo["wrap"]
        for i in (8, 17, 26, 35, 44):
            a, z = path[i]
            p, n = C.torso_at(z, a, 0.0028)
            button(im, p, n, "im.silver")
    else:
        lo = 1.030 if kind == "coat" else 1.020
        for i in range(6):
            z = 1.300 - (1.300 - lo) * i / 5
            p, n = C.torso_at(z, 0.0, 0.0026 if kind == "coat" else 0.0010)
            button(im, p, n, "im.silver")
    return P(im, "trunk", 40.0)


# ------------------------------------------------------------------------------------------------ the ladder

def flat_ring(im, centre, n, u, v, a, b, half, mat, count=40):
    """A flat embroidered ellipse lying on the cloth (normal n) with half-axes a along u, b along v."""
    pts = [centre + u * a * math.cos(2 * math.pi * k / count) + v * b * math.sin(2 * math.pi * k / count) for k in range(count + 1)]
    ribbon(im, pts, [n] * len(pts), half, 0.00035, mat, seg=8, caps=False)
    return pts


def patch(grid):
    """A piece of cloth from rows of points, to lay embroidery on."""
    from mathutils.bvhtree import BVHTree
    verts = [q for r in grid for q in r]
    w = len(grid[0])
    polys = [(i * w + j, i * w + j + 1, (i + 1) * w + j + 1, (i + 1) * w + j) for i in range(len(grid) - 1) for j in range(w - 1)]
    return BVHTree.FromPolygons(verts, polys)


def badge(im, p, n, tier, m, size=0.0175, cloth=None):
    """(laid on `cloth`, a patch(), point by point: a flat ring sinks into a curved chest.)  Rare up: a silver star in a ring (the casters' star, Q49); epic two embroidered orbits round it in the ring's
    place; legendary motes alight on them."""
    def on_cloth(q, lift):
        hit = cloth.ray_cast(q + n * 0.04, -n, 0.09) if cloth else (None,)
        if hit[0] is None:
            return q + n * lift, n
        nn = hit[1] if hit[1].dot(n) > 0 else -hit[1]
        return hit[0] + nn * lift, nn
    if cloth:
        # the cloth's own slope there, averaged over the badge
        a0 = n.cross(UP).normalized()
        b0 = n.cross(a0).normalized()
        around = [on_cloth(p + a0 * size * math.cos(k) + b0 * size * math.sin(k), 0.0)[1] for k in range(6)]
        p = on_cloth(p, 0.0)[0]
        n = sum(around, Vector()).normalized()

    def laid(u, v, a, b, half, count=40):
        pts, ns = zip(*[on_cloth(p + u * a * math.cos(2 * math.pi * k / count) + v * b * math.sin(2 * math.pi * k / count), 0.0011)
                        for k in range(count + 1)])
        ribbon(im, list(pts), list(ns), half, 0.00035, "im.silver", seg=8, caps=False)
        return pts
    tmp = IM("tmp-star")
    K.slab(tmp, cs.four_star(size, 0.34), 0.0016, 0.0004, mat="im.silver")
    im.merge(tmp, lay_frame(p + n * 0.0020, n))
    across = n.cross(UP).normalized()
    up = n.cross(across).normalized()
    if tier < 3:
        laid(across, up, size * 1.30, size * 1.30, 0.0012)
        return
    for tilt in (26.0, -26.0):
        t = math.radians(tilt)
        u = across * math.cos(t) + up * math.sin(t)
        v = n.cross(u).normalized()
        ring = laid(u, v, size * 1.85, size * 0.62, 0.0011)
        if tier >= 4:
            for k in (6, 26):
                K.bead(im, ring[k] + n * 0.0008, 0.0022, m["weave_part"].m("rune"), seg=10)


def look_of(kind, m):
    tier = m["tier"]
    look = dict(buckle="im.silver")

    def sleeve_extra(im, m, ring):
        if tier >= 1:
            line = ring(1.0 - 0.030 - 0.070, 0.0014) if kind != "coat" else ring(1.0 - 0.102, 0.0014)
            ns = [(b - a).normalized() for a, b in zip(line, [q for q in ring(1.0 - 0.030 - 0.070 if kind != "coat" else 1.0 - 0.102, 0.0110)])]
            ribbon(im, line + line[:1], ns + ns[:1], 0.0014, 0.00045, "im.silver", seg=8, caps=False)
    look["sleeve_extra"] = sleeve_extra

    def skirt_extra(im, m, kind_, name, at, a0, a1, off, top, hem):
        if tier < 1:
            return
        short = kind_ == "garb"
        z = hem + (0.031 if short else 0.033)       # (the silver line: hem_stripes)
        if tier >= 3:
            # a row of small orbits along the hem, above the silver line
            zc = z + (0.011 if short else 0.016)
            step = 6.0 if short else 7.0
            ra, rb = (0.0085, 0.0034) if short else (0.0105, 0.0042)
            a = a0 + step * 0.5
            while a < a1 - step * 0.4:
                p, n = C.on_surface(at, zc, a, off + 0.0010)
                across = n.cross(UP).normalized()
                v = n.cross(across).normalized()
                ring = flat_ring(im, p, n, across, v, ra, rb, 0.0008, "im.silver", count=28)
                if tier >= 4:
                    K.bead(im, ring[4] + n * 0.0006, 0.0017, m["weave_part"].m("rune"), seg=8)
                a += step
    look["skirt_extra"] = skirt_extra

    def hem_stripes(kind_):
        z = 0.031 if kind_ == "garb" else 0.033
        return [(z - 0.0014, z + 0.0014, "im.silver", 0.0008)] if tier >= 1 else []
    look["hem_stripes"] = hem_stripes

    def hood_extra(im, m, state, geo):
        if tier < 2:
            return
        if state == "down":
            row = geo
            t = 0.53
            p = row(t, 0.0010)[20]
            n = (row(t, 0.0110)[20] - p).normalized()
            cloth = patch([row(0.14 + 0.06 * i, 0.0)[6:35] for i in range(13)])
        else:
            rows, head = geo[4], geo[3]
            k = len(rows[0]) // 2
            cloth = patch([r[k - 16:k + 16] for r in rows])
            at = head.box["z1"] - 0.36 * (head.box["z1"] - head.box["z0"])
            p = min((r[k] for r in rows), key=lambda q: abs(q.z - at))
            n = Vector((0.0, 1.0, 0.0))
        badge(im, p, n, tier, m, size=0.0150, cloth=cloth)
    look["hood_extra"] = hood_extra

    def extras(ctx, m, geo):
        out = [collar(ctx, m, kind), tabs(m), stole(m, geo, kind, tier), buttons(m, geo, kind)]
        return out
    look["extras"] = extras

    def chest_extra(im, m):
        if tier >= 2:
            p, n = C.torso_at(BADGE[1], BADGE[0], 0.0010)
            badge(im, p, n, tier, m, cloth=patch([[C.torso_at(BADGE[1] + 0.06 - 0.01 * i, BADGE[0] - 24 + 3 * j, 0.0)[0] for j in range(17)] for i in range(13)]))
    look["chest_extra"] = chest_extra
    return look


TYPES = {k: (lambda ctx, tier, k=k: C.build(k, tier, ctx, MAKER, look_of)) for k in ("robe", "coat", "garb")}


def outfit(kind, tier, ctx):
    out = []
    for one in kind.split("+"):
        out += TYPES[one](ctx, tier)
    return out
