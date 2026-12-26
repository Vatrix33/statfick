# oush13.py: Outlaw's three shields (GM3 step 13, the manager's scratch) on sh13's frame. The user's answers (2026-12-16):
# Q255 stolen and defaced: once fine knightly shields (Roundtable's kite, tower and round shield), dented and notched, the
# old crest scratched out and a crude red mark painted over it (Outlaw's own mark of the old game, FA 562: two crossed
# daggers and a skull); Q256 the ladder as its weapons': uncommon more nails and lashings; rare fangs and feathers on a
# cord; epic stolen finery, a noble's gold crest nailed on and a silk ribbon; legendary a looted charm glowing at the boss.
import math
import random
import zlib

from mathutils import Matrix, Vector

import forge as F
import itemkit as K
import oult13 as OL
import sh13
from elt13 import ribbon
from itemkit import IM, MOVE, ROT, smoothstep

K.material("ol.paint", "#b5301f", "#741a12", band=0.30)
K.material("ol.paint-deep", "#5e1610", "#3c0d0a", band=0.30)
K.material("ol.faded-blue", "#74809c", "#4e5870", band=0.30)
K.material("ol.faded-brown", "#8d7763", "#5f4e40", band=0.30)
K.material("ol.old-gold", "#b7a06a", "#7c6a40", band=0.30)
K.material("ol.gouge", "#4b4641", "#2f2b28", band=0.30)
K.material("ol.raw", "#e3dfd6", "#a9a499", band=0.30)
K.material("ol.glass", "#5f7fd0", "#33488c", band=0.30, shine=("#dbe6ff", 0.30, 0.9))
DOWN = Vector((-1.0, 0.0, 0.0))            # the socket's frame: the shield's top toward +X


def rng_of(*keys):
    return random.Random(zlib.crc32(repr(keys).encode()))


def materials(tier):
    m = sh13.materials(tier, "outlaw")
    part = F.Part(f"loot{tier}", "outlaw", sh13.METAL_LADDER[tier], tier)
    m.update(rust=part.m("trim"), hemp=part.m("wrap"), dark=part.m("dark"), glow=part.m("rune"), bone=part.m("bone"), feather=part.m("feather"),
             silk=part.m("silk"), finery=part.m("finery"))
    return m


# ------------------------------------------------------------------------------------------------ surfaces

class Battered:
    """A face's surface (u across, v down, lift out of it) with dents beaten into it: [(u, v, radius, deep)]."""

    def __init__(self, base, dents=()):
        self.base, self.dents = base, dents
        self.curve = getattr(base, "curve", 10.0)

    def __call__(self, u, v, lift=0.0):
        sink = 0.0
        for du, dv, r, deep in self.dents:
            d = math.hypot(u - du, v - dv) / r
            if d < 1.0:
                sink = max(sink, deep * (1 - d * d) ** 1.2)
        return self.base(u, v, lift - sink)

    def normal(self, u, v):
        a, b, c = self(u, v), self(u + 0.004, v), self(u, v + 0.004)
        n = (b - a).cross(c - a).normalized()
        return n if n.z > 0 else -n


class Dome:
    """The round shield's surface: a shallow dome with a round boss."""

    def __call__(self, u, v, lift=0.0):
        r = math.hypot(u, v)

        def h(r_):
            if r_ < 0.062:
                return 0.104 + 0.036 * max(0.0, 1 - (r_ / 0.062) ** 2) ** 0.62
            return 0.070 + 0.040 * (1 - min((r_ - 0.050) / 0.125, 1.0) ** 1.6)
        dr = 0.003
        slope = (h(r + dr) - h(max(r - dr, 0.0))) / (dr + min(r, dr))
        n = Vector((1.0, slope)).normalized()              # (out along z, and how far it leans outward)
        z, lean = n.x, -n.y
        cu, cv = (u / r, v / r) if r > 1e-6 else (0.0, 0.0)
        return Vector((-(v + cv * lean * lift), -(u + cu * lean * lift), h(r) + z * lift))


def dense(outline, step):
    """A closed outline's points no further apart than `step`."""
    out = []
    for a, b in zip(outline, outline[1:] + outline[:1]):
        n = max(1, int(math.ceil(math.hypot(b[0] - a[0], b[1] - a[1]) / step)))
        out += [(a[0] + (b[0] - a[0]) * k / n, a[1] + (b[1] - a[1]) * k / n) for k in range(n)]
    return out


BITE = ((-1.0, 0.0), (-0.62, 0.34), (-0.40, 0.30), (-0.06, 1.0), (0.20, 0.62), (0.44, 0.74), (0.72, 0.20), (1.0, 0.0))


def bite_at(x):
    for (x0, y0), (x1, y1) in zip(BITE, BITE[1:]):
        if x <= x1:
            return y0 + (y1 - y0) * (x - x0) / (x1 - x0)
    return 0.0


def battered(outline, bites, centre):
    """An outline with bites taken out of it: bites [(u, v, half-width, deep)] near its edge: (points, how deep each lies in a
    bite, the unbroken points)."""
    pts = dense(outline, 0.0055)
    run = [0.0]
    for a, b in zip(pts, pts[1:] + pts[:1]):
        run.append(run[-1] + math.hypot(b[0] - a[0], b[1] - a[1]))
    total = run[-1]
    deep = [0.0] * len(pts)
    for bu, bv, half, d in bites:
        k = min(range(len(pts)), key=lambda i: math.hypot(pts[i][0] - bu, pts[i][1] - bv))
        for i in range(len(pts)):
            x = (run[i] - run[k] + total / 2) % total - total / 2
            if abs(x) < half:
                deep[i] = max(deep[i], d * bite_at(x / half))
    out = []
    for (u, v), d in zip(pts, deep):
        r = math.hypot(centre[0] - u, centre[1] - v)
        out.append((u + (centre[0] - u) * d / r, v + (centre[1] - v) * d / r))
    return out, deep, pts


def inset(points, d, centre):
    out = []
    for u, v in points:
        r = math.hypot(centre[0] - u, centre[1] - v)
        out.append((u + (centre[0] - u) * d / r, v + (centre[1] - v) * d / r))
    return out


def broken_rim(im, on, pts, deep, centre, wide, lift, thick, mat):
    """The rim along the outline, gone where a bite runs through it, its broken ends bent up a little."""
    n = len(pts)
    whole = [d < wide * 0.55 for d in deep]
    if all(whole):
        runs = [list(range(n)) + [0]]
    else:
        first = next(i for i in range(n) if not whole[i])
        runs, now = [], []
        for k in range(1, n + 1):
            i = (first + k) % n
            if whole[i]:
                now.append(i)
            elif now:
                runs.append(now)
                now = []
        if now:
            runs.append(now)
    ring = inset(pts, wide, centre)
    nicked = inset(pts, 0.0, centre)
    for r in runs:
        if len(r) < 4:
            continue
        rows = []
        for j, i in enumerate(r):
            near = min(j, len(r) - 1 - j)
            up = 0.0 if len(runs) == 1 and all(whole) else 0.0065 * (1 - smoothstep(0.0, 6.0, near))
            d = deep[i]
            u0, v0 = nicked[i][0] + (ring[i][0] - nicked[i][0]) * d / wide, nicked[i][1] + (ring[i][1] - nicked[i][1]) * d / wide
            u1, v1 = ring[i]
            mid = ((u0 + u1) / 2, (v0 + v1) / 2)
            rows.append(im.add([on(u0, v0, lift + up - thick), on(u0, v0, lift + up), on(mid[0], mid[1], lift + up + 0.0022), on(u1, v1, lift + up),
                                on(u1, v1, lift + up - thick)]))
        for a, b in zip(rows, rows[1:]):
            im.bridge(a, b, mat)
        if not (len(runs) == 1 and all(whole)):
            for row in (rows[0], rows[-1]):
                im.f.append(tuple(row))
                im.m.append(mat)


# ------------------------------------------------------------------------------------------------ scratches, paint

def stroke(im, on, path, half, lift, mat, rng, dry=True, thick=0.0026, rough=0.14):
    """A brush stroke of paint along [(u, v)]: its edges uneven, its end running dry in bristles."""
    pts = OL.resample([Vector((u, v, 0.0)) for u, v in path], 0.0060)
    n = len(pts)
    edge = [[1 + rng.uniform(-rough, rough) for _ in range(n)] for _ in range(2)]
    for side in edge:
        for _ in range(2):
            side[:] = [side[0]] + [(a + 2 * b + c) / 4 for a, b, c in zip(side, side[1:], side[2:])] + [side[-1]]
    rows = []
    for i, p in enumerate(pts):
        t = (pts[min(i + 1, n - 1)] - pts[max(i - 1, 0)]).normalized()
        w = Vector((-t.y, t.x, 0.0))
        h = half(i / (n - 1)) if callable(half) else half
        a, b = p + w * (h * edge[0][i]), p - w * (h * edge[1][i])
        row = [on(q.x, q.y, lift) for q in (a, a.lerp(b, 0.25), a.lerp(b, 0.5), a.lerp(b, 0.75), b)]
        rows.append(im.add(row + [on(b.x, b.y, lift - thick), on(a.x, a.y, lift - thick)]))
    for a, b in zip(rows, rows[1:]):
        im.bridge(a, b, mat)
    im.f += [tuple(rows[0]), tuple(reversed(rows[-1]))]
    im.m += [mat, mat]
    if dry:
        t = (pts[-1] - pts[-3]).normalized()
        w = Vector((-t.y, t.x, 0.0))
        h = half(1.0) if callable(half) else half
        for k, f in enumerate((-0.68, -0.05, 0.60)):
            a = pts[-1] - t * 0.006 + w * (h * f)
            b = a + t * rng.uniform(0.014, 0.034)
            stroke(im, on, [(a.x, a.y), (b.x, b.y)], lambda x, h=h: h * 0.26 * (1 - 0.65 * x), lift - 0.0002, mat, rng, dry=False, thick=thick, rough=0.06)


def drip(im, on, u, v, length, half, lift, rng):
    stroke(im, on, [(u, v), (u + rng.uniform(-0.002, 0.002), v + length)], lambda x: half * (0.72 + 0.55 * smoothstep(0.70, 0.92, x) - 0.9 * smoothstep(0.94, 1.0, x)),
           lift, "ol.paint", rng, dry=False, rough=0.05)


def blob(im, on, outline, centre, lift, mat, thick=0.0026):
    front = [im.add([on(centre[0] + (u - centre[0]) * s, centre[1] + (v - centre[1]) * s, lift) for u, v in outline]) for s in (1.0, 0.66, 0.33)]
    back = im.add([on(u, v, lift - thick) for u, v in outline])
    for a, b in zip(front, front[1:]):
        im.bridge(a, b, mat)
    im.fan(front[-1], tuple(on(centre[0], centre[1], lift)), mat)
    im.bridge(back, front[0], mat)


def oval(u, v, ru, rv, rng, n=26, rough=0.05, turn=0.0):
    out = []
    for k in range(n):
        a = 2 * math.pi * k / n
        s = 1 + rng.uniform(-rough, rough)
        x, y = ru * s * math.cos(a), rv * s * math.sin(a)
        c, d = math.cos(turn), math.sin(turn)
        out.append((u + x * c - y * d, v + x * d + y * c))
    return out


def dagger(x):
    """A daubed dagger's half-width along it (a share of the mark's size): the knob, the grip, the blade down to its point."""
    knob = 0.013 * smoothstep(0.075, 0.02, x)
    return 0.027 + knob + 0.027 * smoothstep(0.215, 0.245, x) - 0.046 * smoothstep(0.62, 1.0, x) ** 1.15


def red_mark(im, on, u, v, size, rng, skull=True, lift=0.0056):
    """Outlaw's mark daubed on in red: two crossed daggers, points down, a crude skull over their crossing."""
    r = size / 2
    for side in (-1, 1):
        a, b = (u + side * r * 0.86, v - r * 0.96), (u - side * r * 0.80, v + r * 0.94)
        t = Vector((b[0] - a[0], b[1] - a[1])).normalized()
        w = Vector((-t.y, t.x))
        lie = lift + (0.0007 if side > 0 else 0.0)
        stroke(im, on, [a, (u + side * r * 0.02, v + r * 0.03), b], lambda x: size * dagger(x), lie, "ol.paint", rng, dry=False, rough=0.10)
        g = (a[0] + t.x * r * 0.50, a[1] + t.y * r * 0.50)             # its guard
        stroke(im, on, [(g[0] - w.x * r * 0.27, g[1] - w.y * r * 0.27), (g[0] + w.x * r * 0.29, g[1] + w.y * r * 0.29)], size * 0.030, lie + 0.0005, "ol.paint", rng)
    for du, length in ((-0.52, 0.20), (0.40, 0.30), (0.61, 0.13)):      # it ran
        x = u + du * r
        drip(im, on, x, v + abs(du) * r * 1.02, length * r, size * 0.0125, lift - 0.0001, rng)
    if not skull:
        return
    s = size * 0.205
    head = []
    for k in range(30):
        a = 2 * math.pi * k / 30
        x, y = math.cos(a), math.sin(a)
        wide = 1.0 - 0.30 * smoothstep(0.25, 0.75, y)                   # the jaw narrower
        head.append((u + s * x * wide * (1 + rng.uniform(-0.03, 0.03)), v - s * 0.10 + s * y * (1.0 if y < 0 else 1.16)))
    blob(im, on, head, (u, v), lift + 0.0030, "ol.paint", thick=0.0050)
    for side in (-1, 1):
        blob(im, on, oval(u + side * s * 0.40, v - s * 0.12, s * 0.25, s * 0.29, rng, 16, 0.08, side * 0.3), (u + side * s * 0.40, v - s * 0.12), lift + 0.0040,
             "ol.paint-deep", thick=0.0016)
    blob(im, on, [(u - s * 0.11, v + s * 0.36), (u + s * 0.01, v + s * 0.14), (u + s * 0.12, v + s * 0.35)], (u, v + s * 0.29), lift + 0.0040, "ol.paint-deep", thick=0.0016)
    for x in (-0.30, 0.0, 0.29):
        stroke(im, on, [(u + s * x, v + s * 0.56), (u + s * x * 0.96, v + s * 0.96)], s * 0.055, lift + 0.0040, "ol.paint-deep", rng, dry=False, thick=0.0016)


def gouge(im, on, u0, v0, u1, v1, half, lift=0.0026, raw=True):
    """A cut scraped into the face: a dark sliver, the metal or wood bared along its side."""
    t = Vector((u1 - u0, v1 - v0)).normalized()
    w = Vector((-t.y, t.x))
    n = 12
    for shift, h, mat, l in ((half * 0.75, half * 1.2, "ol.raw", lift), (0.0, half, "ol.gouge", lift + 0.0007)) if raw else ((0.0, half, "ol.gouge", lift),):
        rows = []
        for i in range(n + 1):
            f = i / n
            wide = h * (math.sin(math.pi * min(f * 1.6, 1.0) * 0.5) * (1 - f) ** 0.55 + 0.02)
            cu, cv = u0 + (u1 - u0) * f + w.x * shift, v0 + (v1 - v0) * f + w.y * shift + 0.0025 * math.sin(f * 4.0)
            rows.append(im.add([on(cu + w.x * wide, cv + w.y * wide, l), on(cu - w.x * wide, cv - w.y * wide, l), on(cu - w.x * wide, cv - w.y * wide, l - 0.0016),
                                on(cu + w.x * wide, cv + w.y * wide, l - 0.0016)]))
        for a, b in zip(rows, rows[1:]):
            im.bridge(a, b, mat)
        im.f += [tuple(rows[0]), tuple(reversed(rows[-1]))]
        im.m += [mat, mat]


def old_crest(im, on, u, v, size, rng):
    """The knight's old crest, painted flat and faded (Roundtable's round table and sword), scratched out."""
    r = size / 2
    blob(im, on, oval(u, v, r, r, rng, 48, 0.0), (u, v), 0.0012, "ol.faded-blue")
    ring = [on(u + r * 0.96 * math.sin(2 * math.pi * k / 60), v - r * 0.96 * math.cos(2 * math.pi * k / 60), 0.0014) for k in range(61)]
    for a, b in ((2, 17), (21, 39), (44, 58)):                          # its gilt ring, flaked off here and there
        K.tube(im, ring[a:b], 0.0052, seg=8, mat="ol.old-gold", flat=0.35, reference=(0, 0, 1))
    blob(im, on, oval(u, v, r * 0.58, r * 0.58, rng, 40, 0.0), (u, v), 0.0018, "ol.faded-brown")
    for k in (0, 1, 3, 4, 5, 7, 8, 10, 11):                             # what's left of the seats
        a = 2 * math.pi * (k + 0.5) / 12
        blob(im, on, oval(u + r * 0.78 * math.cos(a), v + r * 0.78 * math.sin(a), r * 0.075, r * 0.055, rng, 10, 0.1, a), (u + r * 0.78 * math.cos(a), v + r * 0.78 * math.sin(a)),
             0.0020, "ol.old-gold", thick=0.0012)


def scratch_out(im, on, u, v, size, rng):
    r = size / 2
    for k, (x0, y0, x1, y1) in enumerate(((-0.92, -0.66, 0.70, 0.02), (-0.74, -0.96, 0.96, -0.34), (-0.98, -0.10, 0.52, 0.64), (-0.60, 0.34, 0.60, 0.98),
                                          (0.94, -0.70, 0.10, -0.98), (0.98, 0.12, 0.06, 0.70))):
        gouge(im, on, u + r * x0, v + r * y0, u + r * x1, v + r * y1, size * rng.uniform(0.012, 0.018), 0.0034)


# ------------------------------------------------------------------------------------------------ nails, rope, loot

def nail(im, on, u, v, lift, mat, rng, size=2.0):
    n = (on(u, v, 0.02) - on(u, v, 0.0)).normalized()
    OL.nail(im, on(u, v, lift), n, mat, rng, size)


def lashing(im, on, u, v, cu, cv, m, lift=0.0070, turns=3, reach=0.070, back=0.030):
    """Rope wound over the rim through the face: turns side by side across the edge at (u, v) (toward the centre (cu, cv))."""
    t = Vector((cu - u, cv - v)).normalized()
    w = Vector((-t.y, t.x))
    r = 0.0050
    for k in range(turns):
        s = (k - (turns - 1) / 2) * r * 2.1
        lean = 0.010 * (k - 1)
        a = (u + w.x * s, v + w.y * s)
        inn = (a[0] + t.x * reach + w.x * lean, a[1] + t.y * reach + w.y * lean)
        out = (a[0] - t.x * 0.007, a[1] - t.y * 0.007)
        path = [on(inn[0], inn[1], -0.004), on(inn[0] - t.x * 0.004, inn[1] - t.y * 0.004, lift - 0.002)]
        path += [on(inn[0] + (a[0] - inn[0]) * f, inn[1] + (a[1] - inn[1]) * f, lift + 0.0045 * smoothstep(0.55, 0.85, f)) for f in (0.2, 0.4, 0.6, 0.8, 0.96)]
        path += [on(out[0], out[1], -0.006), on(a[0], a[1], -back + 0.004), on(inn[0], inn[1], -back + 0.004)]
        OL.rope(im, path, r, m["hemp"])


def trophies(im, on, u0, v0, u1, v1, m, rng, hang=("feather", "fang", "feather", "fang", "fang"), size=1.0):
    """A cord slung between two points of the rim, fangs and feathers hanging from it over the face."""
    pts = []
    for i in range(25):
        f = i / 24
        pts.append(on(u0 + (u1 - u0) * f, v0 + (v1 - v0) * f + 0.026 * size * math.sin(math.pi * f), 0.0110))
    K.tube(im, pts, 0.0030, seg=7, mat=m["dark"])
    for p in (pts[0], pts[-1]):
        K.bead(im, p, 0.0078 * (0.6 + 0.4 * size), m["hemp"], seg=12)
    for k, what in enumerate(hang):
        f = (k + 1) / (len(hang) + 1)
        u, v = u0 + (u1 - u0) * f, v0 + (v1 - v0) * f + 0.026 * size * math.sin(math.pi * f)
        p, n = on(u, v, 0.0130), (on(u, v, 0.03) - on(u, v, 0.0)).normalized()
        down = (DOWN - n * DOWN.dot(n)).normalized()
        K.bead(im, p, 0.0056, m["hemp"], seg=10)
        if what == "fang":
            fang(im, p + down * 0.004 + n * 0.002, down, n, 0.066 * size * rng.uniform(0.9, 1.15), m["bone"], rng, size)
        else:
            OL.feather(im, p + down * 0.003 + n * 0.002, down, n, 0.150 * size, m, rng)


def fang(im, base, down, out, length, mat, rng, size):
    side = down.cross(out).normalized()
    curve = rng.uniform(0.14, 0.22) * rng.choice((-1, 1))
    pts = [base + down * (length * u) + side * (curve * length * u * u) + out * (0.04 * length * math.sin(math.pi * u)) for u in (0.0, 0.2, 0.4, 0.6, 0.8, 1.0)]
    K.tube(im, pts, [s * size for s in (0.0086, 0.0084, 0.0072, 0.0052, 0.0028, 0.0006)], seg=10, mat=mat)


def noble_crown(m, on, u, v, wide, turn):
    """Epic up: a noble's gold crest pried off and nailed on, askew."""
    im = IM("ol.crown")
    gold = dict(m, gold=m["finery"], gem="ol.glass")
    flat = sh13.crown_badge(gold, wide)
    p, n = on(u, v, 0.0050), (on(u, v, 0.03) - on(u, v, 0.0)).normalized()
    up = (-DOWN - n * -DOWN.dot(n)).normalized()
    x = up.cross(n)                                                     # (the badge's own frame: X across, Z up, out toward -Y)
    mtx = Matrix(((x.x, -n.x, up.x, p.x), (x.y, -n.y, up.y, p.y), (x.z, -n.z, up.z, p.z), (0, 0, 0, 1))) @ ROT("Y", turn)
    im.merge(flat, mtx)
    rng = rng_of("crown", wide)
    for a, b in ((-0.40, 0.11), (0.41, 0.10)):
        OL.nail(im, mtx @ Vector((a * wide, -0.0052, b * wide)), n, m["rust"], rng, 2.4)
    return im


def silk_ribbon(m, on, u, v, length, half, lift=0.0100, drift=0.0):
    """Epic up: a noble's blue silk ribbon knotted round the rim, two ends hanging over the face."""
    im = IM("ol.ribbon")
    n = (on(u, v, 0.03) - on(u, v, 0.0)).normalized()
    side = DOWN.cross(n).normalized()
    from elt13 import lump
    lump(im, on(u, v, lift + 0.005), side, -DOWN, n, half * 1.25, half * 1.05, half * 0.75, m["silk"])
    for s, long in ((-1, 1.0), (1, 0.76)):
        cs, ns = [], []
        for i in range(19):
            f = i / 18
            uu, vv = u + drift * f + s * (half * 0.5 + 0.022 * f) + 0.008 * math.sin(f * 7.0 + s), v + length * long * f
            cs.append(on(uu, vv, lift + 0.004 * math.sin(f * 8.0 + s) * f))
            ns.append((on(uu, vv, 0.03) - on(uu, vv, 0.0)).normalized())
        ribbon(im, cs, ns, [half * (0.55 + 0.45 * smoothstep(0.0, 0.4, i / 18)) * (1 - 0.85 * smoothstep(0.90, 1.0, i / 18)) for i in range(19)], 0.0016, m["silk"], seg=10)
    for s in (-1, 1):                                                   # the bow's loops
        ring = [on(u + s * half * (1.5 - 1.5 * math.cos(2 * math.pi * k / 16)), v - half * 0.2 + half * 0.95 * math.sin(2 * math.pi * k / 16), lift + 0.004) for k in range(17)]
        K.tube(im, ring, half * 0.34, seg=8, mat=m["silk"], flat=0.5, reference=tuple(n))
    return im


def charm(m, on, u, v, r, lift):
    """Legendary: the looted charm hung at the boss, its green stone alight."""
    im = IM("ol.shield-charm")
    n = (on(u, v, 0.03) - on(u, v, 0.0)).normalized()
    mtx = OL.axis_frame(on(u, v, lift), n)
    K.lathe(im, [(0.0, r * 0.20), (r * 0.60, r * 0.19), (r * 0.88, r * 0.15), (r, r * 0.08), (r * 0.98, 0.0), (0.0, 0.0)], seg=40, mat=m["finery"], axis_matrix=mtx)
    K.torus(im, r * 0.94, r * 0.078, m["finery"], seg=40, around=8, matrix=mtx @ MOVE(0, 0, r * 0.16))
    for k in range(8):
        a = 2 * math.pi * (k + 0.5) / 8
        K.bead(im, mtx @ Vector((r * 0.79 * math.cos(a), r * 0.79 * math.sin(a), r * 0.19)), r * 0.075, m["finery"], seg=8)
    K.gem(im, mtx @ Vector((0.0, 0.0, r * 0.19)), r * 0.62, facets=10, mat=m["glow"], back=False, axis_matrix=mtx)
    return im


def chain(im, on, u0, v0, u1, v1, m, lift, sag=0.020):
    pts = OL.resample([on(u0 + (u1 - u0) * i / 40, v0 + (v1 - v0) * i / 40 + sag * math.sin(math.pi * i / 40), lift) for i in range(41)], 0.0185)
    for i, p in enumerate(pts):
        t = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
        tilt = math.radians(24.0 if i % 2 == 0 else -24.0)
        nn = Vector((0.0, 0.0, 1.0))
        nn = (nn - t * nn.dot(t)).normalized()
        axis = (nn * math.cos(tilt) + t.cross(nn).normalized() * math.sin(tilt)).normalized()
        y = axis.cross(t)
        mtx = Matrix(((t.x, y.x, axis.x, p.x), (t.y, y.y, axis.y, p.y), (t.z, y.z, axis.z, p.z), (0.0, 0.0, 0.0, 1.0)))
        K.torus(im, 0.0098, 0.0036, m["finery"], seg=20, around=8, flat=0.7, matrix=mtx @ Matrix.Diagonal((1.25, 1.0, 1.0, 1.0)))


# ------------------------------------------------------------------------------------------------ the three shields

def face(im, m, outline, on, thick, centre, planks):
    """The face: planks as the frame's (dents don't show in wood), or a beaten plate in fine rings."""
    if m["wooden"]:
        sh13.face_slab(im, outline, on.base, 0.0, thick, m, centre, planks=planks)
        return
    sh13.slab_bowed(im, outline, on, 0.0, thick, m["plate"], centre, shares=tuple(0.95 - 0.05 * k for k in range(18)))


def rim_nails(im, on, pts, deep, centre, every, at, m, seed, size=2.0, lift=0.0058):
    rng, run, last = rng_of("rim", seed), 0.0, 0.0
    for i in range(len(pts)):
        a, b = pts[i - 1], pts[i]
        run += math.hypot(b[0] - a[0], b[1] - a[1])
        if run - last < every or any(deep[(i + k) % len(pts)] > 0.002 for k in range(-3, 4)):
            continue
        last = run + rng.uniform(-0.25, 0.25) * every
        u, v = inset([b], at + rng.uniform(-0.002, 0.002), centre)[0]
        nail(im, on, u, v, lift, m["rust"], rng, size)


def kite_outline(wide, high):
    pts = [(-wide / 2 + wide * i / 16, -0.050 * math.sin(math.pi * i / 16)) for i in range(17)]
    side = []
    for i in range(1, 25):
        t = i / 24
        side.append((wide / 2 * (1 - t ** 1.9) * (1 + 0.10 * math.sin(math.pi * min(t / 0.45, 1.0))), high * t))
    return pts + side + [(-u, v) for u, v in reversed(side[:-1])]


def kite(tier):
    m = materials(tier)
    wide, high = 0.50, 0.90
    centre = (0.0, 0.30 * high)
    metal = not m["wooden"]
    dents = ((-0.135, 0.150, 0.060, 0.0120), (0.120, 0.545, 0.050, 0.0100), (0.165, 0.090, 0.038, 0.0080)) if metal else ()
    on = Battered(sh13.Bow(0.62, 0.090, top_v=0.30 * high), dents)
    bites = ((0.168, -0.030, 0.046, 0.046), (-0.252, 0.330, 0.034, 0.034), (0.196, 0.490, 0.020, 0.011), (-0.110, 0.700, 0.018, 0.010), (-0.120, -0.040, 0.016, 0.010))
    cut, deep, pts = battered(kite_outline(wide, high), bites, centre)
    parts = []
    f = IM("ol.kite-face")
    face(f, m, inset(cut, 0.0080, centre), on, 0.016, centre, 6)
    u, v, size = 0.0, 0.335, 0.270
    old_crest(f, on, u, v, size, rng_of("kite", "crest"))
    scratch_out(f, on, u, v, size, rng_of("kite", "scratch"))
    for g in ((0.060, 0.060, 0.185, 0.175), (-0.195, 0.205, -0.140, 0.070), (-0.060, 0.560, 0.060, 0.665), (0.010, 0.690, 0.048, 0.590)):
        gouge(f, on, *g, 0.0046, 0.0028, raw=metal)
    red_mark(f, on, u, v, 0.315, rng_of("kite", "mark"), skull=tier < 4)
    parts.append(f)
    rim = IM("ol.kite-rim")
    broken_rim(rim, on, pts, deep, centre, 0.0180, 0.0050, 0.024, m["band"])
    if tier >= 1:
        rim_nails(rim, on, pts, deep, centre, 0.062, 0.0090, m, "kite")
    parts.append(rim)
    if tier >= 1:
        ropes = IM("ol.kite-rope")
        lashing(ropes, on, 0.2360, 0.320, *centre, m)
        lashing(ropes, on, -0.2020, 0.470, *centre, m)
        parts.append(ropes)
    if tier >= 2:
        t = IM("ol.kite-trophies")
        trophies(t, on, -0.238, 0.030, -0.085, -0.012, m, rng_of("kite", "trophies"))
        parts.append(t)
    if tier >= 3:
        parts += [noble_crown(m, on, 0.030, 0.128, 0.150, 11.0), silk_ribbon(m, on, 0.176, 0.410, 0.205, 0.0150, drift=-0.072)]
    if tier >= 4:
        c = charm(m, on, u, v + 0.004, 0.056, 0.0072)
        chain(c, on, 0.014, 0.130, u, v - 0.050, m, 0.0150, sag=0.0)
        parts.append(c)
    back = IM("ol.kite-grip")
    sh13.grip_back(back, m, on.base, 0.24, 0.44, -0.016)
    parts.append(back)
    return parts


def tower(tier):
    m = materials(tier)
    wide, high, r = 0.58, 1.08, 0.05
    centre = (0.0, high / 2)
    out = []
    for (cu, cv), start in (((wide / 2 - r, r), -90), ((wide / 2 - r, high - r), 0), ((-wide / 2 + r, high - r), 90), ((-wide / 2 + r, r), 180)):
        out += [(cu + r * math.cos(math.radians(start + 15 * j)), cv + r * math.sin(math.radians(start + 15 * j))) for j in range(7)]
    metal = not m["wooden"]
    dents = ((0.175, 0.270, 0.062, 0.0130), (-0.180, 0.700, 0.070, 0.0130), (0.130, 0.800, 0.046, 0.0090), (-0.205, 0.235, 0.040, 0.0080)) if metal else ()
    on = Battered(sh13.Bow(0.42, 0.092, top_v=0.45 * high), dents)
    bites = ((0.130, 0.0, 0.062, 0.062), (-0.290, 0.610, 0.042, 0.040), (0.290, 0.720, 0.022, 0.012), (-0.090, 1.080, 0.030, 0.026), (-0.170, 0.0, 0.018, 0.011))
    cut, deep, pts = battered(out, bites, centre)
    parts = []
    f = IM("ol.tower-face")
    face(f, m, inset(cut, 0.0080, centre), on, 0.018, centre, 7)
    u, v, size = 0.0, 0.450, 0.320
    old_crest(f, on, u, v, size, rng_of("tower", "crest"))
    scratch_out(f, on, u, v, size, rng_of("tower", "scratch"))
    for g in ((0.060, 0.090, 0.215, 0.215), (-0.225, 0.330, -0.140, 0.180), (-0.215, 0.790, -0.060, 0.890), (0.075, 0.905, 0.190, 0.760), (-0.010, 0.700, 0.060, 0.800)):
        gouge(f, on, *g, 0.0052, 0.0028, raw=metal)
    red_mark(f, on, u, v, 0.400, rng_of("tower", "mark"), skull=tier < 4)
    parts.append(f)
    rim = IM("ol.tower-rim")
    broken_rim(rim, on, pts, deep, centre, 0.0190, 0.0050, 0.026, m["band"])
    # its two bars: the upper whole but bent, the lower broken off past the middle
    top = [on(-wide / 2 * 0.95 + wide * 0.95 * j / 30, 0.088 + 0.009 * math.sin(j / 30 * 5.0), 0.0050) for j in range(31)]
    K.tube(rim, top, 0.0115, seg=10, mat=m["band"], flat=0.5, reference=(0, 0, 1))
    low = [on(-wide / 2 * 0.95 + wide * 0.60 * j / 20, high - 0.140 + 0.012 * smoothstep(0.6, 1.0, j / 20), 0.0050 + 0.016 * smoothstep(0.80, 1.0, j / 20) ** 2) for j in range(21)]
    K.tube(rim, low, 0.0115, seg=10, mat=m["band"], flat=0.5, reference=(0, 0, 1))
    if tier >= 1:
        rim_nails(rim, on, pts, deep, centre, 0.074, 0.0095, m, "tower", 2.2)
    parts.append(rim)
    if tier >= 1:
        ropes = IM("ol.tower-rope")
        lashing(ropes, on, 0.287, 0.470, *(0.0, 0.470), m, reach=0.076)
        lashing(ropes, on, -0.287, 0.815, *(0.0, 0.815), m, reach=0.076)
        lashing(ropes, on, 0.060, 1.077, *(0.060, 0.5), m, reach=0.070)
        parts.append(ropes)
    if tier >= 2:
        t = IM("ol.tower-trophies")
        trophies(t, on, -0.276, 0.150, -0.110, 0.096, m, rng_of("tower", "trophies"), size=1.12)
        parts.append(t)
    if tier >= 3:
        parts += [noble_crown(m, on, 0.040, 0.238, 0.170, 10.0), silk_ribbon(m, on, 0.236, 0.575, 0.250, 0.0175, drift=-0.012)]
    if tier >= 4:
        c = charm(m, on, u, v + 0.004, 0.066, 0.0072)
        chain(c, on, 0.022, 0.238, u, v - 0.060, m, 0.0150, sag=0.0)
        parts.append(c)
    back = IM("ol.tower-grip")
    sh13.grip_back(back, m, on.base, high * 0.40, high * 0.60, -0.018)
    parts.append(back)
    return parts


def buckler(tier):
    m = materials(tier)
    radius = 0.175
    dome = Dome()
    on = Battered(dome, ((0.100, -0.060, 0.034, 0.0075), (-0.085, 0.095, 0.040, 0.0085), (0.034, 0.020, 0.022, 0.0060)))
    bites = {38.0: (9.0, 0.026), 205.0: (6.5, 0.018), 300.0: (3.2, 0.008)}          # (degrees round from the top: half-width, deep)

    def deep_at(a):
        d = 0.0
        for c, (half, deep_) in bites.items():
            x = (a - c + 180.0) % 360.0 - 180.0
            if abs(x) < half:
                d = max(d, deep_ * bite_at(x / half))
        return d
    f = IM("ol.buckler-face")
    n, rows = 180, 46
    grid_f, grid_b = [], []
    for j in range(rows + 1):
        s = j / rows
        fr, bk = [], []
        for k in range(n):
            a = 360.0 * k / n
            r = (radius - deep_at(a)) * (0.010 + 0.990 * s)
            u, v = r * math.sin(math.radians(a)), -r * math.cos(math.radians(a))
            fr.append(on(u, v, 0.0))
            bk.append(on(u, v, -0.006))
        grid_f.append(f.add(fr))
        grid_b.append(f.add(bk))
    boss_rows = round(0.062 / radius * rows)
    for j in range(rows):
        mat = m["edge"] if j < boss_rows else m["plate"]
        f.bridge(grid_f[j], grid_f[j + 1], mat)
        f.bridge(grid_b[j + 1], grid_b[j], m["plate"])
    f.bridge(grid_b[-1], grid_f[-1], m["plate"])
    f.fan(grid_f[0], tuple(on(0.0, 0.0, 0.0)), m["edge"])
    f.fan(list(reversed(grid_b[0])), tuple(on(0.0, 0.0, -0.006)), m["plate"])
    # the boss's foot: a ring, the lily that was chased on the shield scraped off
    K.tube(f, [on(0.064 * math.sin(2 * math.pi * k / 60), -0.064 * math.cos(2 * math.pi * k / 60), 0.0010) for k in range(61)], 0.0036, seg=8, mat=m["edge"], caps=False, reference=(0, 0, 1))
    for g in ((-0.150, -0.030, -0.070, -0.100), (0.085, 0.060, 0.150, 0.020), (-0.030, 0.085, 0.060, 0.140), (-0.130, 0.040, -0.100, 0.115), (0.020, -0.150, 0.095, -0.105)):
        gouge(f, on, *g, 0.0036, 0.0024)
    rng = rng_of("buckler", "mark")
    for side in (-1, 1):                                                 # two crossed daggers daubed right across it, boss and all
        a, b = (side * 0.112, -0.112), (-side * 0.104, 0.110)
        stroke(f, on, [a, (0.0, 0.002 * side), b], lambda x: 0.31 * dagger(x), 0.0030 + (0.0007 if side > 0 else 0.0), "ol.paint", rng, dry=False, rough=0.10)
        t = Vector((b[0] - a[0], b[1] - a[1])).normalized()
        w = Vector((-t.y, t.x))
        g = (a[0] + t.x * 0.050, a[1] + t.y * 0.050)
        stroke(f, on, [(g[0] - w.x * 0.034, g[1] - w.y * 0.034), (g[0] + w.x * 0.036, g[1] + w.y * 0.036)], 0.0100, 0.0036, "ol.paint", rng)
    for u, v, length in ((-0.078, 0.084, 0.040), (0.070, 0.074, 0.056)):
        drip(f, on, u, v, length, 0.0046, 0.0030, rng)
    parts = [f]
    rim = IM("ol.buckler-rim")
    spans = sorted((c - half * 0.8, c + half * 0.8) for c, (half, d) in bites.items() if d > 0.010)
    for (_, a0), (a1, _) in zip(spans, spans[1:] + [(spans[0][0] + 360.0, 0.0)]):
        arc = [a0 + (a1 - a0) * i / 60 for i in range(61)]
        ring = []
        for i, a in enumerate(arc):
            near = min(i, 60 - i)
            r = radius - min(deep_at(a), 0.006)
            ring.append(Vector((r * math.cos(math.radians(a)), -r * math.sin(math.radians(a)), 0.070 + 0.006 * (1 - smoothstep(0.0, 3.0, near)))))
        K.tube(rim, ring, 0.0074, seg=10, mat=m["edge"], reference=(0, 0, 1))
    if tier >= 1:
        for i in range(15):
            a = 360.0 * (i + rng.uniform(-0.2, 0.2)) / 15
            if deep_at(a) > 0.0 or deep_at(a + 6) > 0 or deep_at(a - 6) > 0 or abs((a - 146.0 + 180) % 360 - 180) < 12 or abs((a - 262.0 + 180) % 360 - 180) < 12:
                continue
            nail(rim, on, 0.152 * math.sin(math.radians(a)), -0.152 * math.cos(math.radians(a)), 0.0008, m["rust"], rng_of("buckler", i), 1.8)
        for a in (146.0, 262.0):
            u, v = 0.178 * math.sin(math.radians(a)), -0.178 * math.cos(math.radians(a))
            lashing(rim, on, u, v, 0.0, 0.0, m, lift=0.0052, reach=0.052, back=0.014)
    parts.append(rim)
    if tier >= 2:
        t = IM("ol.buckler-trophies")
        trophies(t, on, -0.158, -0.064, -0.060, -0.154, m, rng_of("buckler", "trophies"), hang=("feather", "fang", "feather", "fang"), size=0.62)
        parts.append(t)
    if tier >= 3:
        # (the crest small, over the boss; the ribbon from the rim)
        parts += [noble_crown(m, on, 0.016, -0.094, 0.078, 12.0), silk_ribbon(m, on, 0.140, -0.026, 0.104, 0.0098, lift=0.0080, drift=-0.020)]
    if tier >= 4:
        parts.append(charm(m, on, 0.0, 0.0, 0.034, 0.0020))
    back = IM("ol.buckler-grip")
    K.tube(back, [(0.0, -0.06, 0.066), (0.0, -0.03, 0.040), (0.0, 0.03, 0.040), (0.0, 0.06, 0.066)], 0.0090, seg=10, mat=m["grip"])
    parts.append(back)
    return parts
