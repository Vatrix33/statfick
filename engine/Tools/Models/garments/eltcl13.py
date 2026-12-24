# eltcl13.py: Elven's clothing (GM3 step 13, the manager's scratch) on cloth13's frame (Q199-Q205, Q208, Q211). The
# user's answers (2026-12-15): Q217 its light armour's white silk sash from the left shoulder to the right hip, its ends
# longer, falling beside the skirt, and long curved silver seams down the garment; Q218 the silk always white and the
# seams silver (gold from rare), the garment, the trim and the hood in the player's materials; Q219 straight trimmed hems
# with one long flowing line stitched above, like a wave; Q220 the ladder: uncommon a living vine climbing from the hem;
# rare gold, gold leaves at the shoulders, the green stone on the sash; epic leaves to the sleeves and the back;
# legendary glowing blossoms and a collar of gold leaves (no wings: the hood lies there). Under the coat and the garb the
# men wear trousers and boots; the women (the user's own words, 2026-12-15, in Q225's place): "I want skirts for elven
# females. Their skirts are a bit shorter than institute clothes with ankle-high boots and thigh-highs" (Q226, Q227).
import math

from mathutils import Vector
from mathutils.bvhtree import BVHTree

import cloth13 as C
import el
import fitkit as G
import imcl13
import light13 as LT
import itemkit as K
from arm13 import P
from elt13 import interp, lump, ribbon, runs, spline, tendril
from fitkit import arm, both, leg
from itemkit import IM, smoothstep

MAKER = "elven"
UP = Vector((0.0, 0.0, 1.0))
SILK_W, SILK_T = 0.0195, 0.0016
SILK_E = 0.0046           # the silk's middle off the cloth: over the trim bands and their braid
SEAM = 0.0030             # the seams' half-width
# the waist's sash or belt: (from, to, how far its face stands off)
WAISTED = {"robe": (0.962, 0.992, 0.0056), "coat": (0.972, 1.004, 0.0060), "garb": (0.925, 0.995, 0.0060)}
KNOT = {"robe": (-43.0, 1.013), "coat": (-40.0, 1.027), "garb": (-43.0, 1.017)}
SPAN = {"robe": 26.0, "coat": 22.0, "garb": 22.0}
# each seam's angle from the front's (or the back's) middle by height: in from the shoulder to the waist, out to the hem
SEAM_TOP = [(46.0, 1.334), (40.0, 1.262), (33.0, 1.160), (29.0, 1.060), (30.0, 0.975)]
SEAM_LOW = {"robe": [(30.0, 0.975), (35.0, 0.840), (44.0, 0.600), (56.0, 0.340), (66.0, 0.118)],
            "coat": [(30.0, 0.985), (34.0, 0.880), (42.0, 0.720), (52.0, 0.580), (60.0, 0.470)],
            "garb": [(30.0, 0.960), (33.0, 0.900), (38.0, 0.820)]}
# the front vine's way (its angle by height): up the robe's front panel and the garb's, beside the coat's opening, so it
# shows from the front and the side, not only from the left
VINE_UP = {"robe": [(8.0, 0.118), (11.0, 0.300), (17.0, 0.560), (20.0, 0.800), (19.0, 0.975), (19.0, 1.080), (25.0, 1.190)],
           "coat": [(36.0, 0.470), (33.0, 0.580), (26.0, 0.760), (20.0, 0.900), (18.0, 1.000), (19.0, 1.090), (25.0, 1.190)],
           "garb": [(12.0, 0.820), (16.0, 0.900), (19.0, 0.990), (19.0, 1.080), (25.0, 1.190)]}
WAVE = {"robe": (7, 0.0150, 0.060, 0.0034), "coat": (7, 0.0120, 0.052, 0.0030), "garb": (9, 0.0062, 0.0400, 0.0024)}
#       waves round, half its height, its middle above the hem, its half-width


SKIRT_HEM = 0.710         # the women's skirt, 7 cm shorter than the Institute's (Q227)
SHORTS_HEM = 0.717        # the shorts under it drawn up to just over its hem (the body's own reach 0.688)
HOSE_TOP = 0.600          # the thigh-highs' top
SHORT_BOOT = 0.196        # the ankle boots' top


def silk_path(kind):
    ka, kz = KNOT[kind]
    if kind == "robe":                  # along the wrapped front's line, so the silk closes it
        front = [(ka, kz), (-25.0, 1.034), (-9.0, 1.126), (12.0, 1.236), (34.0, 1.300), (56.0, 1.331)]
    else:
        front = [(ka, kz), (-14.0, 1.106), (13.0, 1.200), (37.0, 1.282), (56.0, 1.330)]
    back = [(124.0, 1.330), (146.0, 1.262), (176.0, 1.166), (206.0, 1.084), (238.0, kz + 0.022), (270.0, kz + 0.004),
            (300.0, kz - 0.001), (360.0 + ka, kz)]
    return spline(front, 80), spline(back, 120)


def wave_z(kind, a):
    n, amp, mid, _ = WAVE[kind]
    return C.HEMS[kind] + mid + amp * math.cos(math.radians(n * a))


class Face:
    """The garment's outermost face: the trunk, the sash or belt round its waist, the skirt with its panels, the silk.
    on(a, z, e) -> (the point e off it, its normal)."""

    def __init__(self, kind, geo, skirted=False):
        self.kind, self.at, self.top = kind, geo["skirt"], geo["top"]
        self.silk, self.lift = None, None
        # the women's skirt below the garb's hem (its pleats' outer folds)
        self.under = None
        if skirted and kind == "garb":
            self.under = C.skirt_surface(self.top, SKIRT_HEM, 0.30, legs=0.014, less=lambda z: C.THICK + 0.0026 + C.pleat_depth(z, self.top, SKIRT_HEM))

    def rise(self, a, z):
        z0, z1, g = WAISTED[self.kind]
        up = g * smoothstep(z0 - 0.009, z0 - 0.001, z) * smoothstep(z1 + 0.009, z1 + 0.001, z)
        if self.silk:
            aa = ((a + 180.0) % 360.0) - 180.0
            zs = interp(self.silk[0], aa)
            if zs is None:
                zs = interp(self.silk[1], a % 360.0)
            if zs is not None:
                up = max(up, (SILK_E + SILK_T + (interp(self.lift, aa) or 0.0 if self.lift else 0.0)) * smoothstep(SILK_W * 1.5 + 0.010, SILK_W * 1.5, abs(z - zs)))
        return up

    def on(self, a, z, e):
        e += self.rise(a, z)
        if z >= self.top:
            return C.torso_at(z, a, e)
        aa = abs(((a + 180.0) % 360.0) - 180.0)
        span = SPAN[self.kind]
        panel = smoothstep(180.0 - span - 2.5, 180.0 - span - 0.5, aa)
        if self.kind != "coat":
            panel = max(panel, smoothstep(span + 2.5, span + 0.5, aa))
        off = C.PANEL_OFF + (C.BACK_OFF if self.kind == "coat" else 0.0)
        p, n = C.on_surface(self.at, z, a, C.panel_e(z, off, self.top) * panel + e)
        if self.under and z < C.HEMS["garb"] + 0.030:
            q, m = C.on_surface(self.under, max(z, SKIRT_HEM), a, C.panel_e(z, 0.0022, self.top) + C.pleat_depth(max(z, SKIRT_HEM), self.top, SKIRT_HEM) + 0.0010 + e)
            if (q - p).dot(Vector((n.x, n.y, 0.0))) > 0:
                return Vector((q.x, q.y, p.z)), m
        return p, n


def soft(points, times, hold=2):
    for _ in range(times):
        points = points[:hold] + [(points[i - 1] + points[i] * 2 + points[i + 1]) / 4 for i in range(hold, len(points) - hold)] + points[-hold:]
    return points


# ------------------------------------------------------------------------------------------------ the silk

def tree_of(parts, names):
    verts, polys = [], []
    for part in parts:
        im = part.get("im")
        if im is None or im.name not in names:
            continue
        base = len(verts)
        verts += im.v
        polys += [tuple(i + base for i in f) for f in im.f]
    return BVHTree.FromPolygons(verts, polys)


def lifted(pts, ns, under):
    """How far each point of the silk must rise so that its whole width lies on the cloth and the front's trim (Q275: the
    raised bust's slope stood through it), eased along it."""
    need = []
    for i, (p, n) in enumerate(zip(pts, ns)):
        t = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
        n = (n - t * n.dot(t)).normalized()
        w, up = t.cross(n), 0.0
        for f in (-1.04, -0.7, -0.35, 0.0, 0.35, 0.7, 1.04):
            q = p + w * (SILK_W * f)
            hit = under.ray_cast(q + n * 0.040, -n, 0.080)
            if hit[0] is not None:
                up = max(up, (hit[0] - q).dot(n) + SILK_T + 0.0008)
        need.append(min(up, 0.020))
    for _ in range(8):
        need = [max(b, (a + 2 * b + c) / 4) for a, b, c in zip([need[0]] + need[:-1], need, need[1:] + [need[-1]])]
    return need


def silk(kind, face, cloth, under):
    """The white silk sash (Q217): up the front from the right hip to the left shoulder, over it, down the back and round
    the right side, lying just above the waist's sash or belt; knotted at the front of the right hip, its two long ends
    falling beside the skirt."""
    front, back = silk_path(kind)
    im = IM("el.silk")

    def on(path):
        return [list(q) for q in zip(*[face.on(a, z, SILK_E) for a, z in path])]
    fc, fn = on(front)
    bc, bn = on(back)
    fc = soft(fc, 3)
    up = lifted(fc, fn, under)
    ease = [smoothstep(0.0, 8.0, i) for i in range(len(fc))]     # (from the knot's own place)
    fc = [p + n * u * k for p, n, u, k in zip(fc, fn, up, ease)]
    face.lift = [(a, u * k) for (a, _), u, k in zip(front, up, ease)]
    p1, p2 = fc[-1], bc[0]
    bridge, normals = [], []
    for i in range(1, 12):
        s = i / 12
        q = p1.lerp(p2, s)
        q.x *= 1.0 - 0.12 * math.sin(math.pi * s)
        hit = cloth.ray_cast(Vector((q.x, q.y, 1.9)), Vector((0.0, 0.0, -1.0)), 1.2)
        top = hit[0].z + SILK_E if hit[0] is not None else q.z
        n = hit[1] if hit[0] is not None else UP
        bridge.append(Vector((q.x, q.y, max(q.z + 0.012 * math.sin(math.pi * s), top))))
        normals.append(n if n.z > 0 else -n)
    zs = [p1.z] + [b.z for b in bridge] + [p2.z]
    for _ in range(3):
        zs = [zs[0]] + [max(zs[i], (zs[i - 1] + 2 * zs[i] + zs[i + 1]) / 4) for i in range(1, len(zs) - 1)] + [zs[-1]]
    for i, b in enumerate(bridge):
        b.z = zs[i + 1]
    cs = fc + bridge + bc
    ns = fn + normals + bn
    for _ in range(4):
        ns = [ns[0]] + [(a + b * 2 + c).normalized() for a, b, c in zip(ns, ns[1:], ns[2:])] + [ns[-1]]
    widths = [SILK_W * (1.0 + 0.06 * math.sin(i * 0.37)) for i in range(len(cs))]
    ribbon(im, cs, ns, widths, SILK_T, "el.sash", caps=False)
    # two soft pleats along it (in its own piece: the fine inner line)
    for side in (-0.36, 0.30):
        line = []
        for i in range(2, len(cs) - 2):
            t = (cs[i + 1] - cs[i - 1]).normalized()
            n = (ns[i] - t * ns[i].dot(t)).normalized()
            line.append(cs[i] + t.cross(n) * (SILK_W * (side + 0.10 * math.sin(i * 0.11))) + n * (SILK_T * 0.95))
        for k0, k1 in ((4, 58), (112, 176)) if side < 0 else ((18, 72), (132, 198)):
            part = line[k0:k1]
            K.tube(im, part, [0.0007 * math.sin(math.pi * (i + 0.6) / (len(part) + 0.2)) ** 0.6 for i in range(len(part))], seg=5, mat="el.silk-fold")
    out = [P(im, "trunk", 40.0)]
    # the knot
    ka, kz = KNOT[kind]
    kp, kn = face.on(ka, kz, SILK_E + SILK_T + 0.0030)
    across = UP.cross(kn).normalized()
    up = kn.cross(across).normalized()
    knot = IM("el.silk-knot")
    lump(knot, kp, across, up, kn, 0.0158, 0.0128, 0.0078, "el.sash")
    # (the turn of silk over it)
    turn = [kp + across * (0.0050 * math.sin(2.2 * s)) + up * (0.0128 * s) + kn * (0.0080 * math.sqrt(max(1 - (s * 0.98) ** 2, 0.0)) + 0.0004)
            for s in [-1 + 2 * i / 14 for i in range(15)]]
    ribbon(knot, turn, [(p - kp + kn * 0.004).normalized() for p in turn], 0.0056, 0.0010, "el.sash", seg=10)
    out.append(P(knot, "trunk", 40.0))
    # the ends: long, narrow at the knot, opening as they fall, cut to a point, in slow waves
    ends = {"robe": (0.470, 0.590), "coat": (0.560, 0.660), "garb": (0.724, 0.786) if face.under else (0.640, 0.730)}[kind]
    tails = IM("el.silk-ends")
    for k, (low, a1, w0, phase) in enumerate(((ends[0], ka + 1.0, 0.0165, 0.0), (ends[1], ka - 13.0, 0.0150, 1.9))):
        n = 44
        pts, nrm, wide = [], [], []
        z0 = kz - 0.006
        for i in range(n + 1):
            u = i / n
            z = z0 + (low - z0) * u
            a = ka + (a1 - ka) * smoothstep(0.0, 0.75, u) + 2.6 * math.sin(phase + 5.2 * u) * smoothstep(0.0, 0.3, u)
            p, d = face.on(a, z, 0.0046 + 0.0030 * k * smoothstep(0.35, 0.05, u) + 0.0030 * (0.5 - 0.5 * math.cos(9.0 * u + phase)))
            pts.append(p)
            nrm.append(d)
            wide.append(w0 * (0.62 + 0.46 * smoothstep(0.0, 0.40, u)) * (1.0 - 0.86 * smoothstep(0.90, 1.0, u)))
        pts = soft(pts, 4)
        ribbon(tails, pts, nrm, wide, 0.0012, "el.sash")
        line = [p + d * 0.0012 for p, d in zip(pts, nrm)][3: int(n * 0.72)]
        K.tube(tails, line, [0.0007 * math.sin(math.pi * (i + 0.6) / (len(line) + 0.2)) ** 0.6 for i in range(len(line))], seg=5, mat="el.silk-fold")
    out.append(P(tails, "robe", 40.0))
    return out


def brooch(kind, face, m):
    """Rare up: the oval green stone in gold on the silk at the breast, a gold leaf either side (as its armour's)."""
    a, z = min(silk_path(kind)[0], key=lambda q: abs(q[1] - 1.226))
    c, n = face.on(a, z, SILK_E + SILK_T + 0.0004 + (interp(face.lift, a) or 0.0 if face.lift and not face.silk else 0.0))
    around = [face.on(a + da, z + dz, 0.0)[1] for da, dz in ((6, 0), (-6, 0), (0, 0.016), (0, -0.016))]
    n = sum(around, n).normalized()
    up = (UP - n * UP.dot(n)).normalized()
    side = n.cross(up)
    im = IM("el.brooch")
    gold = "el.gold"
    el.drop(im, c + n * 0.0016, n, 0.0145, 0.0102, m["gem"], up=up, seg=20)
    for e, long, short, r in ((0.0016, 0.0162, 0.0120, 0.0018), (0.0000, 0.0156, 0.0114, 0.0020)):
        ring = [c + n * e + up * (long * math.cos(2 * math.pi * k / 28)) + side * (short * math.sin(2 * math.pi * k / 28)) for k in range(28)]
        K.tube(im, ring + ring[:1], r, seg=8, mat=gold, caps=False)
    for way in (1, -1):
        el.leaf_piece(im, c + side * (way * 0.0136) + n * 0.0014, side * way + up * 0.25, n, 0.0215, 0.0074, gold, curl=0.10, rows=8)
    return P(im, "trunk", 30.0)


# ------------------------------------------------------------------------------------------------ stitched on the cloth

def strip(im, on, line, half, mat):
    """A line stitched on the cloth: on(u, v) -> its point; line [(u, v)]; `half` its half-width across itself."""
    low, top = [], []
    n = len(line)
    for i, (u, v) in enumerate(line):
        p = on(u, v)
        t = on(*line[min(i + 1, n - 1)]) - on(*line[max(i - 1, 0)])
        d = on(u, v + 0.002) - p
        du = on(u + 0.2, v) - p
        nn = du.cross(d).normalized()
        w = nn.cross(t).normalized() * half
        low.append(p - w)
        top.append(p + w)
    a, b = im.add(low), im.add(top)
    im.bridge(a, b, mat, closed=False)


def seam_angle(kind, z):
    """A seam's angle from the middle at a height (the trunk's above the waist, the skirt's below)."""
    keys = DENSE.setdefault(kind, (spline(SEAM_TOP, 80), spline(SEAM_LOW[kind], 80)))
    path = keys[0] if z >= SEAM_LOW[kind][0][1] else keys[1]
    return min(path, key=lambda q: abs(q[1] - z))[0] if not path[-1][1] <= z <= path[0][1] else interp([(-b, a) for a, b in path], -z)


DENSE = {}


def R(im, rule, seats):
    """A part of leaves or blossoms, each riding rigidly on the cloth at its seat."""
    return dict(P(im, rule, 30.0), seats=seats)


def mirrored(points):
    return list(points) + [Vector((-p.x, p.y, p.z)) for p in points]


# ------------------------------------------------------------------------------------------------ the living vines

def vine(kind, face, m, tier, back):
    """A living vine from the hem (uncommon up the front, left of the middle, to the bust; epic the right back one to below the
    hood), weaving across it, its leaves by turns either side; tendrils from epic, blossoms alight at legendary."""
    name = "el.back-vine" if back else "el.vine"
    im, leaves = IM(name), IM(name + "-leaves")
    z0, z1 = C.HEMS[kind] + 0.006, 1.160 if back else 1.186
    way_up = [(z, a) for a, z in spline(VINE_UP[kind], 120)]
    n = int((z1 - z0) / 0.0062)
    pts, nrm = [], []
    for i in range(n + 1):
        z = z0 + (z1 - z0) * i / n
        sway = (3.1 - 1.1 * smoothstep(0.80, 0.30, z)) * math.sin((z - z0) * 2 * math.pi / 0.168 + (1.3 if back else 0.0))
        a = (seam_angle(kind, z) if back else next(a0 + (a1 - a0) * (z - b0) / max(b1 - b0, 1e-9) for (b0, a0), (b1, a1) in zip(way_up, way_up[1:]) if z <= b1)) + sway
        p, d = face.on(180.0 + a if back else a, z, 0.0042)
        pts.append(p)
        nrm.append(d)
    pts = soft(pts, 2)
    el.vine(im, pts, 0.0027, m["stem"], taper=0.45)
    way, seats = 1, []
    for i in range(3, len(pts) - 2, 5):
        seats.append(pts[i])
        t = (pts[i + 1] - pts[i - 1]).normalized()
        along = (t * 0.55 + nrm[i].cross(t) * (0.85 * way)).normalized()
        big = (0.039 - 0.009 * i / len(pts)) * (0.86 + 0.14 * (i % 3) / 2)
        el.leaf_piece(leaves, pts[i] + nrm[i] * 0.0008, along, nrm[i], big, big * 0.36, m["leaf"], ridge=0.30, curl=0.16, rows=8)
        way = -way
    tip = (pts[-1] - pts[-3]).normalized()
    if tier >= 3:
        tendril(im, pts[-1], nrm[-1], tip, 0.032, 0.0011, m["stem"], way=-1 if back else 1)
        k = len(pts) * 3 // 5
        tendril(im, pts[k], nrm[k], (pts[k + 1] - pts[k - 1]).normalized().lerp(nrm[k].cross(UP), 0.6), 0.024, 0.0009, m["stem"], way=-1)
    out = [P(im, "robe", 40.0), R(leaves, "robe", seats)]
    if tier >= 4:
        spots = [len(pts) - 1] + [int(len(pts) * f) for f in ((0.62, 0.36, 0.12) if kind != "garb" else (0.55, 0.16))]
        petals, hearts = IM(name + "-petals"), IM(name + "-hearts")
        for k, i in enumerate(spots):
            el.blossom(m["weave_part"], petals, hearts, pts[i] + nrm[i] * 0.0034, nrm[i], (0.0240, 0.0200, 0.0210, 0.0225)[k], count=5, turn=0.7 * k)
        out += [R(petals, "robe", [pts[i] for i in spots]), R(hearts, "robe", [pts[i] for i in spots])]
    return out


def sleeve_vine(kind, m, tier):
    """Epic up: a vine up the outside of each sleeve from its cuff, in a slow wave; a blossom at legendary."""
    im, leaves = IM("el.sleeve-vine"), IM("el.sleeve-leaves")
    s0, s1 = (0.785, 0.330) if kind == "coat" else (0.690, 0.300)
    pts, nrm = [], []
    n = 40
    for i in range(n + 1):
        u = i / n
        s = s0 + (s1 - s0) * u
        theta = -30.0 + (28.0 if kind == "coat" else 22.0) * math.sin(2 * math.pi * 1.4 * u)
        g = C.sleeve_g(kind, s)
        p = arm(s, g(theta) + 0.0036, arc=(theta, theta), count=1)[0][0]
        q = arm(s, g(theta) + 0.0136, arc=(theta, theta), count=1)[0][0]
        pts.append(p)
        nrm.append((q - p).normalized())
    el.vine(im, pts, 0.0021, m["stem"], taper=0.45)
    way, seats = 1, []
    for i in range(3, n - 1, 5):
        seats.append(pts[i])
        t = (pts[i + 1] - pts[i - 1]).normalized()
        along = (t * 0.55 + nrm[i].cross(t) * (0.85 * way)).normalized()
        el.leaf_piece(leaves, pts[i] + nrm[i] * 0.0008, along, nrm[i], 0.0235, 0.0085, m["leaf"], ridge=0.30, curl=0.12, rows=8)
        way = -way
    tendril(im, pts[-1], nrm[-1], (pts[-1] - pts[-3]).normalized(), 0.022, 0.0009, m["stem"])
    out = [P(both(im), "arm", 40.0), R(both(leaves), "arm", mirrored(seats))]
    if tier >= 4:
        petals, hearts = IM("el.sleeve-petals"), IM("el.sleeve-hearts")
        for k, r in ((6, 0.0180), (24, 0.0160)):
            el.blossom(m["weave_part"], petals, hearts, pts[k] + nrm[k] * 0.0030, nrm[k], r, count=5)
        seats = mirrored([pts[6], pts[24]])
        out += [R(both(petals), "arm", seats), R(both(hearts), "arm", seats)]
    return out


# ------------------------------------------------------------------------------------------------ the gold leaves

LEAF_UP, LEAF_SEAT = 0.0055, 0.165


def shoulder_leaves(kind):
    """Rare up: a fan of five gold leaves over the top of each sleeve (as its armour's), each riding whole on the sleeve
    (bent with it, they sank into it when the arm came forward)."""
    im, seats = IM("el.shoulder-leaves"), []
    for i, theta in enumerate((-64.0, -32.0, 0.0, 32.0, 64.0)):
        length = 0.062 if i == 2 else 0.055
        s0, s1 = 0.118, 0.218
        g = C.sleeve_g(kind, s0)(theta) + LEAF_UP + (0.0016 if i % 2 else 0.0)
        base = arm(s0, g, arc=(theta, theta), count=1)[0][0]
        tip = arm(s1, g, arc=(theta * 1.10, theta * 1.10), count=1)[0][0]
        n = (arm(s0, g + 0.010, arc=(theta, theta), count=1)[0][0] - base).normalized()
        el.leaf_piece(im, base, (tip - base).normalized(), n, length, length * 0.36, "el.gold", ridge=0.30, curl=0.06, rows=10, thick=0.0012)
        seats.append(arm(LEAF_SEAT, g, arc=(theta * 1.05, theta * 1.05), count=1)[0][0])
    return R(both(im), "arm", mirrored(seats))


def leaf_collar(cloth):
    """Legendary, the hood down: a collar of gold leaves lying out from the neckline over the chest and the shoulders (the
    hood covers it behind), every other one on top."""
    im = IM("el.leaf-collar")
    for side in (1, -1):
        for k, a in enumerate((11.0, 27.0, 43.0, 59.0, 76.0, 94.0, 112.0)):
            base, n0 = C.torso_at(C.neck_z(a) - 0.005, side * a, 0.0)
            away = Vector((math.sin(math.radians(side * a)), -math.cos(math.radians(a)), 0.0))
            length = 0.050 + 0.006 * math.cos(math.radians(a))

            def lie(s):
                """The cloth's (or the silk's) face s out from the base, seen from above and outside."""
                q = base + away * s
                d = (away * 0.55 + UP * 0.84).normalized()
                best = None
                for lean in (0.0, 0.35, 0.7, 1.0):
                    d = (away * lean + UP * (1.05 - lean * 0.6)).normalized()
                    hit = cloth.ray_cast(q + d * 0.12, -d, 0.24)
                    if hit[0] is not None and (best is None or (hit[0] - base).length < (best[0] - base).length):
                        best = (hit[0], hit[1] if hit[1].dot(d) > 0 else -hit[1])
                return best or (q, n0)
            # walk out over the face until the leaf's length is reached
            walk = [(base, n0)]
            s = 0.0
            while s < 0.08 and (walk[-1][0] - base).length < length * 0.96:
                s += 0.004
                q = lie(s)
                if (q[0] - walk[-1][0]).length < 0.03:
                    walk.append(q)
            tip = walk[-1][0]
            n = sum((w[1] for w in walk), Vector()).normalized()
            along = (tip - base).normalized()
            n = (n - along * n.dot(along)).normalized()
            over = max(0.0, max((w[0] - base).dot(n) for w in walk))
            el.leaf_piece(im, base + n * (over + 0.0016 + (0.0016 if k % 2 else 0.0)), along, n, length, 0.0165, "el.gold", ridge=0.28, curl=0.02, rows=10, thick=0.0012)
    return P(im, "trunk", 30.0)


def cowl_leaves(im, low):
    """Legendary, the hood up: the gold leaves hang round the cowl's edge."""
    count = len(low(1.0, 0.0))
    up, down, off = low(0.50, 0.0026), low(1.0, 0.0026), low(0.80, 0.0126)
    mid = low(0.80, 0.0026)
    for i in range(22):
        f = (i + 0.5) / 22 * (count - 1)
        k = int(f)
        w = f - k
        a, b = up[k].lerp(up[k + 1], w), down[k].lerp(down[k + 1], w)
        n = (off[k].lerp(off[k + 1], w) - mid[k].lerp(mid[k + 1], w)).normalized()
        el.leaf_piece(im, a + n * (0.0026 if i % 2 else 0.0), (b - a).normalized(), n, (b - a).length + 0.016, 0.0200, "el.gold", ridge=0.24, curl=0.03, rows=10, thick=0.0012)


# ------------------------------------------------------------------------------------------------ the women's legwear

def hose(ctx, m, kind, line):
    """Thigh-high stockings (the leg's own surface grown a little, with its weights) with a banded top, and ankle-high
    boots with a turned-down edge."""
    cloth, edge = "el.sash", line              # (Q226: white silk, as the sash)
    out = []
    for name in ("leg", "leg-right"):
        out.append({"obj": ctx["copy_of"](ctx["pieces"][name], lambda i, p: G.modelled(p).z <= HOSE_TOP - 0.002, 0.0017, cloth, f"hose-{name}", ctx["rig"])})
    bands = IM("el.hose-bands")
    for z0, z1, g, mat in ((HOSE_TOP - 0.040, HOSE_TOP, 0.0034, cloth), (HOSE_TOP - 0.0125, HOSE_TOP - 0.0065, 0.0042, edge)):
        G.plate(bands, lambda t, e, z0=z0, z1=z1, g=g: leg(z0 + (z1 - z0) * t, g + e, count=48), 4, mat, None, (), thick=0.0026)
    out.append(P(both(bands), "skin:leg,leg-right", 40.0))
    out += LT.sabatons(ctx, m["boot"], grow=0.0030, top=0.150)
    boot = IM("el.ankle-boot")
    lo = 0.106

    def shaft(t, e):
        return leg(lo + (SHORT_BOOT - lo) * t, 0.0052 + 0.0024 * smoothstep(0.3, 1.0, t) + e, count=40)
    G.plate(boot, shaft, 10, m["boot"], None, (), thick=0.0030)
    G.plate(boot, lambda t, e: leg(SHORT_BOOT - 0.026 + 0.027 * t, 0.0096 + 0.0014 * (1 - t) + e, count=40), 4, m["boot"], None, (), thick=0.0024)
    G.plate(boot, lambda t, e: leg(SHORT_BOOT - 0.0275 + 0.0045 * t, 0.0122 + e, count=40), 2, edge, None, (), thick=0.0016)
    out.append(P(both(boot), "leg", 40.0))
    return out


# ------------------------------------------------------------------------------------------------ the look

K.material("el.silk-fold", "#c3c8c9", "#9ba2a6", band=0.30)
K.material("el.gold", "#f2d77c", "#b8933c", band=0.30)
K.material("el.gold-thread", "#f0cf68", "#b08a30", band=0.30)
K.material("el.silver-thread", "#e8ecf1", "#9ba4b1", band=0.30)


def look_of(kind, m):
    tier = m["tier"]
    part = m["weave_part"]
    m["leaf"], m["stem"], m["gem"] = part.m("accent"), part.m("wrap"), part.m("gem")
    line = "el.gold-thread" if tier >= 2 else "el.silver-thread"
    look = dict(buckle="el.gold" if tier >= 2 else "el.silver", skirt_hem=SKIRT_HEM, shorts_hem=SHORTS_HEM, sash_knot=False,
                hose=lambda ctx, m, kind: hose(ctx, m, kind, line))
    made_parts = []

    def clear_of_silk(a, z):
        front, back = silk_path(kind)
        zs = interp(front, ((a + 180.0) % 360.0) - 180.0)
        if zs is None:
            zs = interp(back, a % 360.0)
        return zs is None or abs(z - zs) > SILK_W * 0.80

    def chest_extra(im, m):
        # the seams on the trunk: from each shoulder in to the waist, before and behind
        for back in (False, True):
            for side in (1, -1):
                path = [(180.0 - side * a if back else side * a, z) for a, z in spline(SEAM_TOP, 70) if z > WAISTED[kind][0] + 0.012]
                for run in runs(path, lambda q: clear_of_silk(*q)):
                    strip(im, lambda a, z: C.torso_at(z, a, 0.0012)[0], run, SEAM, line)
    look["chest_extra"] = chest_extra

    def skirt_extra(im, m, kind_, name, at, a0, a1, off, top, hem):
        n, amp, mid, half = WAVE[kind]

        def on(a, z):
            return at(z, a, C.panel_e(z, off, top) + 0.0012)[0]
        count = max(12, int((a1 - a0) / 1.1))
        strip(im, on, [(a0 + 0.4 + (a1 - a0 - 0.8) * i / count, wave_z(kind, a0 + 0.4 + (a1 - a0 - 0.8) * i / count)) for i in range(count + 1)], half, line)
        if name != "side":
            return
        for back in (False, True):          # the seams run on down the skirt's halves, out to the wave
            path = []
            for a, z in spline(SEAM_LOW[kind], 90):
                a = 180.0 - a if back else a
                if z <= wave_z(kind, a):
                    break
                path.append((a, z))
            strip(im, on, path, SEAM, line)
    look["skirt_extra"] = skirt_extra

    def sleeve_extra(im, m, ring):
        length = 0.46
        base = 1.0 - (0.030 + 0.052 if kind != "coat" else 0.122)
        amp, half = (0.0085, 0.0028) if kind != "coat" else (0.0050, 0.0024)

        def on(u, v):
            r = ring(base - v / length, 0.0013)
            f = (u % 360.0) / 360.0 * len(r)
            k = int(f) % len(r)
            return r[k].lerp(r[(k + 1) % len(r)], f - int(f))
        strip(im, on, [(359.99 * i / 90, amp * math.sin(2 * math.pi * 3 * i / 90)) for i in range(91)], half, line)
    look["sleeve_extra"] = sleeve_extra

    def over(ctx, m, made):
        made_parts[:] = made
        return []
    look["over"] = over

    def hood_extra(im, m, state, geo):
        if state == "up" and tier >= 4:
            cowl_leaves(im, geo[2])
    look["hood_extra"] = hood_extra

    def extras(ctx, m, geo):
        out = [imcl13.collar(ctx, m, kind)]
        names = (f"cl.{kind}-body", f"cl.{kind}-sleeve")
        face = Face(kind, geo, skirted=C.is_woman(ctx))
        sash = silk(kind, face, tree_of(made_parts, names), tree_of(made_parts, names[:1] + ("cl.robe-wrap", "cl.coat-front")))
        out += sash
        face.silk = silk_path(kind)
        if tier >= 1:
            out += vine(kind, face, m, tier, back=False)
        if tier >= 2:
            face.silk = None
            out += [brooch(kind, face, m), shoulder_leaves(kind)]
            face.silk = silk_path(kind)
        if tier >= 3:
            out += vine(kind, face, m, tier, back=True)
            out += sleeve_vine(kind, m, tier)
        if tier >= 4 and not C.hood_up():
            out.append(leaf_collar(tree_of(made_parts + sash, names + ("el.silk",))))
        return out
    look["extras"] = extras
    return look


TYPES = {k: (lambda ctx, tier, k=k: C.build(k, tier, ctx, MAKER, look_of)) for k in ("robe", "coat", "garb")}


def outfit(kind, tier, ctx):
    out = []
    for one in kind.split("+"):
        out += TYPES[one](ctx, tier)
    return out
