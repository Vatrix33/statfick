# bbcl13.py: Boreal Bolt's clothing, second version (GM3 step 13, the manager's scratch) on cloth13's frame. The first
# (bbcl13.py.v1-cloth) was not approved: Q235, the user's words: "I want Boreals clothing to have a more cold-area feeling.
# Stuff like jackets, pelt-robes and leather coats". The user's answers (2026-12-16): Q237 leather and pelt outside: always
# its brown leather and grey wolf fur; the player's fabric on the hood, the lining, the sash and the tunic in the open front;
# Q238 the robe a large wolf pelt over the shoulders and back down to the waist on heavy hide, wide fur bands down the front,
# at the cuffs and the hem; Q239 the coat thick leather, its fur lining turned out as a wide collar and lapels, big fur cuffs
# and a fur hem, belted, its seams sewn in dark cord; Q240 the garb a thick quilted parka closed with horn toggles and cord
# loops, with a fur-edged hood, fur cuffs and a fur hem. From before: Q230 the hood's fur edge, the laced sides, the pouch;
# Q232 the ladder: uncommon leather patches bound with cord at the shoulders; rare silver fittings and hunt tallies on the
# chest; epic silver bands on the sleeves and the arrow mark; legendary cold light in the lacing and the hem, the arrow
# alight; Q233 trousers and fur-topped boots for everyone (soft shoes under the robe, Q205).
import math
import random

from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

import bb
import bblt13 as BL
import body
import cloth13 as C
import ct13
import ctcl13 as CT
import eltcl13 as EC
import fitkit as G
import itemkit as K
from arm13 import P
from elt13 import ribbon
from fitkit import L, arm, both, trunk
from itemkit import IM, smoothstep

MAKER = "boreal-bolt"
UP = Vector((0.0, 0.0, 1.0))
K.material("bb.patch", "#7a5539", "#48301f", band=0.30)
K.material("bb.patch-dark", "#553825", "#332015", band=0.30)
K.material("bb.hide", "#a8845f", "#6e5339", band=0.30)            # the robe's heavy hide
K.material("bb.leather", "#70462e", "#42281a", band=0.30)         # the coat's thick leather
K.material("bb.parka", "#8d6543", "#593d27", band=0.30)           # the parka's quilted leather
K.material("bb.pelt", "#a3a9b1", "#676e78", band=0.30)            # the wolf's grey, and its darker saddle
K.material("bb.pelt-dark", "#7a818a", "#4b515a", band=0.30)
K.material("bb.horn", "#e9ddc2", "#a8957a", band=0.30)
BODY = {"robe": "bb.hide", "coat": "bb.leather", "garb": "bb.parka"}
FUR = ("bb.fur", "bb.fur-dark")
LACE_AT = {"robe": (64.0, 1.086), "coat": ((62.0, 1.160), (75.0, 1.118))}      # degrees from the front, the top
WAISTED = {"robe": (0.940, 0.998, 0.0056), "coat": (0.972, 1.004, 0.0060), "garb": (0.925, 0.995, 0.0060)}
LACE = 0.0165             # the lacing's facings, how far either side of its middle
LACE_LOW = {"robe": 0.715, "coat": 0.735, "garb": None}      # how far the lacing runs on below the waist
POUCH_AT = {"robe": 47.0, "coat": 62.0, "garb": 38.0}
PATCH = {"robe": (0.430, 0.560, 58.0), "coat": (0.150, 0.268, 60.0), "garb": (0.150, 0.268, 60.0)}      # (the robe's at the elbow, its shoulders being under the pelt)


# ------------------------------------------------------------------------------------------------ fur

SLIM = (0.20, 0.27)         # a lock's half-width by its length


def ruff(pts, outs, ups, rads, sizes, closed, name, seed, layers, mats=("bb.fur", "bb.fur-dark")):
    """A roll of fur along a line with clumps in `layers`: (every, lift, reach, angles down from out, lengths)."""
    rng = random.Random(seed)
    roll, tufts = IM(f"bb.{name}"), IM(f"bb.{name}-tufts")
    n = len(pts)
    if closed:
        K.tube(roll, pts + pts[:1], rads + rads[:1], seg=14, mat=mats[0], caps=False)
    else:
        K.tube(roll, pts, rads, seg=14, mat=mats[0])
    for every, lift, reach, angles, lengths in layers:
        for i in range(0, n, every):
            j = i + rng.randint(0, 1)
            j = j % n if closed else min(j, n - 1)
            p, d, u, r = pts[j], outs[j], ups[j], rads[j]
            before, after = (pts[j - 1], pts[(j + 1) % n]) if closed else (pts[max(j - 1, 0)], pts[min(j + 1, n - 1)])
            t = (after - before).normalized()
            beta = math.radians(rng.uniform(*angles))
            along = (d * math.cos(beta) - u * math.sin(beta) + t * rng.uniform(-0.28, 0.28)).normalized()
            face = (u * math.cos(beta) + d * math.sin(beta)).normalized()
            length = rng.uniform(*lengths) * sizes[j] * 1.12
            BL.lock(tufts, p + d * (r * (reach - 0.25)) + u * (r * lift * 0.75), along, face, length, length * rng.uniform(*SLIM),
                    mats[0] if rng.random() > 0.30 else mats[1], curl=rng.uniform(0.0, 0.12), bend=rng.uniform(-0.14, 0.14), rows=7, seg=8)
    return roll, tufts


def loop(im, pts, r, seg, mat):
    """A closed cord along points, without a joint."""
    n, rings = len(pts), []
    for i, p in enumerate(pts):
        t = (pts[(i + 1) % n] - pts[i - 1]).normalized()
        a = (UP - t * UP.dot(t)).normalized()
        b = t.cross(a)
        rings.append(im.add([p + (a * math.cos(2 * math.pi * k / seg) + b * math.sin(2 * math.pi * k / seg)) * r for k in range(seg)]))
    for x, y in zip(rings, rings[1:] + rings[:1]):
        im.bridge(x, y, mat)


def even(points, count, closed):
    """`count` points at even steps along a line."""
    line = points + points[:1] if closed else points
    run = [0.0]
    for a, b in zip(line, line[1:]):
        run.append(run[-1] + (b - a).length)
    out, k = [], 0
    for i in range(count):
        s = run[-1] * i / (count if closed else count - 1)
        while k < len(run) - 2 and run[k + 1] < s:
            k += 1
        out.append(line[k].lerp(line[k + 1], (s - run[k]) / max(run[k + 1] - run[k], 1e-9)))
    return out


def ring_soft(pts, times):
    n = len(pts)
    for _ in range(times):
        pts = [(pts[i - 1] + pts[i] * 2 + pts[(i + 1) % n]) / 4 for i in range(n)]
    return pts


def fur_down(row):
    """The hood worn down: the fur along its opening's edge and on round the neckline's front, one collar."""
    rim = row(0.0, 0.0)                                  # from the figure's one side round behind to the other
    if rim[0].x < rim[-1].x:
        rim = rim[::-1]
    front = [C.torso_at(C.neck_z(a) + 0.001, a, 0.0)[0] for a in range(-104, 105, 4)]
    pts = ring_soft(even(front + rim, 104, True), 3)
    middle = sum(pts, Vector()) / len(pts)
    outs, rads, sizes, line = [], [], [], []
    for p in pts:
        d = Vector((p.x - middle.x, p.y - middle.y, 0.0)).normalized()
        back = max(0.0, d.y)
        r = 0.0175 + 0.0065 * back
        line.append(p + d * (r * 0.45) + UP * (r * 0.50))
        outs.append(d)
        rads.append(r)
        sizes.append((0.82 + 0.26 * back) * (0.74 + 0.26 * abs(d.y)))
    roll, tufts = ruff(line, outs, [UP] * len(line), rads, sizes, True, "fur-collar", 11, [
        (1, 0.55, 0.35, (24.0, 46.0), (0.043, 0.057)),
        (1, -0.10, 0.80, (50.0, 68.0), (0.034, 0.046)),
        (2, 0.75, -0.10, (-26.0, -8.0), (0.026, 0.034))])
    return [P(roll, "trunk", 30.0), P(tufts, "trunk", 30.0)]


def fur_up(edge):
    """The hood up: the fur round the face's opening, its clumps standing out and forward, a second row lying back over
    the hood."""
    pts = ring_soft(even(edge[:-1], 84, True), 3)
    zc = (max(p.z for p in pts) + min(p.z for p in pts)) / 2
    fore = Vector((0.0, -1.0, 0.0))
    line, outs, ups, rads, sizes = [], [], [], [], []
    for i, p in enumerate(pts):
        t = (pts[(i + 1) % len(pts)] - pts[i - 1]).normalized()
        away = Vector((p.x, 0.0, p.z - zc))
        away = (away - t * away.dot(t)).normalized()
        ahead = (fore - t * fore.dot(t))
        ahead = (ahead - away * ahead.dot(away)).normalized()
        low = smoothstep(0.35, -0.95, (p.z - zc) / max(abs(pts[len(pts) // 2].z - zc), 1e-6))      # (lighter under the chin)
        r = 0.0165 - 0.0035 * low
        line.append(p + away * (r * 0.50) + ahead * (r * 0.15))
        outs.append(away)
        ups.append(ahead)
        rads.append(r)
        sizes.append(1.0 - 0.25 * low)
    roll, tufts = ruff(line, outs, ups, rads, sizes, True, "fur-face", 17, [
        (1, -0.30, 0.55, (36.0, 62.0), (0.046, 0.060)),        # back over the hood
        (1, 0.10, 0.55, (4.0, 30.0), (0.040, 0.052)),          # out
        (1, 0.62, 0.10, (-34.0, -10.0), (0.034, 0.044)),       # over the roll's front, out and forward
        (2, 0.62, -0.62, (-46.0, -22.0), (0.026, 0.034))])     # from its inner edge
    return [P(roll, "neck", 30.0), P(tufts, "neck", 30.0)]


def spread(values, count, closed):
    """Lists of points and vectors along a line, taken anew at `count` even steps of the first list's length."""
    line = values[0] + values[0][:1] if closed else values[0]
    run = [0.0]
    for a, b in zip(line, line[1:]):
        run.append(run[-1] + (b - a).length)
    out, k, n = [[] for _ in values], 0, len(values[0])
    for i in range(count):
        s = run[-1] * i / (count if closed else count - 1)
        while k < len(run) - 2 and run[k + 1] < s:
            k += 1
        f = (s - run[k]) / max(run[k + 1] - run[k], 1e-9)
        for o, v in zip(out, values):
            a, b = v[k], v[(k + 1) % n]
            o.append(a.lerp(b, f) if isinstance(a, Vector) else a + (b - a) * f)
    return out, run[-1]


# a fur band's rows of clumps: where across it (1 its lower side), how far apart, how high on it, the angle they stand off, lengths
ROWS = ((0.45, 0.0150, 0.28, (6.0, 22.0), (0.050, 0.066)), (-0.10, 0.0200, 0.52, (10.0, 26.0), (0.046, 0.060)),
        (-0.62, 0.0230, 0.40, (14.0, 32.0), (0.040, 0.052)), (-0.55, 0.0190, 0.20, (198.0, 222.0), (0.030, 0.042)))


UNDER = -0.0010           # (its underside just inside the cloth: deeper it showed through the lining)


def fur_band(line, outs, flows, half, thick, closed, name, rule, seed, size=1.0, rows=ROWS, mats=FUR, mirror=False):
    """Fur turned out along an edge: a flattened roll on the cloth (`half` its half-width, `thick` how far it stands off:
    numbers or lists along the line), clumps in rows lying along `flows`. The clumps keep their shape and ride on the cloth."""
    rng = random.Random(seed)
    n0 = len(line)
    half = half if isinstance(half, list) else [half] * n0
    thick = thick if isinstance(thick, list) else [thick] * n0
    count = max(12, round(sum((b - a).length for a, b in zip(line, line[1:])) / 0.013))
    (pts, os_, fs, hs, ts), total = spread([line, outs, flows, half, thick], count, closed)
    roll, tufts, seats = IM(f"bb.{name}"), IM(f"bb.{name}-tufts"), []
    n = len(pts)
    frames = []
    for i in range(n):
        a, b = (pts[i - 1], pts[(i + 1) % n]) if closed else (pts[max(i - 1, 0)], pts[min(i + 1, n - 1)])
        t = (b - a).normalized()
        o = (os_[i] - t * os_[i].dot(t)).normalized()
        d = t.cross(o).normalized()
        if d.dot(fs[i]) < 0:
            d = -d
        frames.append((t, o, d))
    rings = []
    for p, (t, o, d), h, th in zip(pts, frames, hs, ts):
        ring = [p + o * max(th * 0.36 + th * 0.64 * math.sin(2 * math.pi * k / 14), UNDER) + d * (h * math.cos(2 * math.pi * k / 14)) for k in range(14)]
        rings.append(ring if t.cross(d).dot(o) > 0 else ring[::-1])
    made = [roll.add(r) for r in rings]
    for a, b in zip(made, made[1:] + (made[:1] if closed else [])):
        roll.bridge(a, b, mats[0])
    if not closed:
        roll.fan(made[0], sum(rings[0], Vector()) / 14, mats[0], flip=True)
        roll.fan(made[-1], sum(rings[-1], Vector()) / 14, mats[0])
    step = total / (n if closed else n - 1)
    for across, every, lift, angles, lengths in rows:
        s = every * rng.uniform(0.2, 0.8)
        while s < total - (0.0 if closed else 0.004):
            i = min(int(s / step), n - 1)
            t, o, d = frames[i]
            f = (fs[i] - o * fs[i].dot(o)).normalized()
            beta = math.radians(rng.uniform(*angles))
            along = (f * math.cos(beta) + o * (math.sin(beta) if math.cos(beta) > 0 else -math.sin(beta)) + t * rng.uniform(-0.28, 0.28)).normalized()
            face = (o - along * o.dot(along)).normalized()
            base = pts[i] + d * (hs[i] * across) + o * (ts[i] * lift)
            length = rng.uniform(*lengths) * size * (0.45 + 0.55 * ts[i] / max(ts))
            mat = mats[0] if rng.random() > 0.30 else mats[1]
            BL.lock(tufts, base, along, face, length, length * rng.uniform(*SLIM), mat, curl=rng.uniform(0.0, 0.12),
                    bend=rng.uniform(-0.14, 0.14), rows=7, seg=8)
            seats.append(base)
            s += every * rng.uniform(0.82, 1.18)
    if mirror:
        roll, tufts, seats = both(roll), both(tufts), EC.mirrored(seats)
    return [P(roll, rule, 30.0), EC.R(tufts, rule, seats)]


# ------------------------------------------------------------------------------------------------ the garments

def gap(kind, z):
    """How far open the robe and the coat stand at the front (degrees each side) at a height: the tunic shows between."""
    top = C.WAIST[kind]
    if z >= top:
        u = smoothstep(top, 1.320, z)
        return 7.0 + 5.0 * u if kind == "robe" else 7.0 + 13.0 * u
    if kind == "coat":
        return 4.0 + C.coat_opening(z)
    return 7.0 + 8.5 * min((top - z) / (top - C.HEMS["robe"]), 1.0) ** 1.1


def pad(z):
    """The parka's padding over the trunk (none under the sash)."""
    return 0.0010 + 0.0085 * smoothstep(0.992, 1.050, z)


def off_padding():
    """push(p, gap): a point of the raised hood's cowl moved out to at least `gap` off the parka's padding, taken as one
    smooth face over the quilted rows (following each row crumpled it)."""
    verts, polys, n, rows = [], [], G.COUNT, 44
    for i in range(rows):
        t = i / (rows - 1)
        verts += trunk(lambda d: C.neck_z(d) + (1.120 - C.neck_z(d)) * t, lambda d: C.body_g(d, C.neck_z(d) + (1.120 - C.neck_z(d)) * t) + pad(1.10), hull=True)[0]
    for i in range(rows - 1):
        polys += [(i * n + k, i * n + (k + 1) % n, (i + 1) * n + (k + 1) % n, (i + 1) * n + k) for k in range(n)]
    tree = BVHTree.FromPolygons(verts, polys)
    cy = body.TORSO(1.25)[3]

    def push(p, gap_):
        for _ in range(4):
            q, n, _, _ = tree.find_nearest(p)
            if q is None or (p - q).length > 0.05:
                return p
            if n.dot(Vector((q.x, q.y - cy, 0.06))) < 0:
                n = -n
            d = (p - q).dot(n)
            if d >= gap_:
                return p
            p = p + n * (gap_ - d)
        return p
    return push


QUILT = 0.047             # the quilted rows' height


def puff(f):
    """A quilted row's swell: 0 at its seams (whole numbers), 1 between."""
    return abs(math.sin(math.pi * f)) ** 0.62


def torso(m, kind, low):
    """The trunk: the maker's leather, the player's fabric in the open front; the parka quilted in rows."""
    im = IM(f"cl.{kind}-body")
    quilted = kind == "garb"
    rows = 90 if quilted else 34

    def ring(t, e):
        zf = (lambda d: C.neck_z(d) + (low - C.neck_z(d)) * t)

        def g(d):
            z = zf(d)
            return C.body_g(d, z) + e + (pad(z) * (0.12 + 0.88 * puff((z - 0.995) / QUILT)) if quilted else 0.0)
        return trunk(zf, g, hull=True)[0]
    outer = [im.add(ring(i / (rows - 1), 0.0)) for i in range(rows)]
    inner = [im.add(ring(i / (rows - 1), -C.THICK)) for i in range(rows)]
    top = C.neck_z(0.0)
    for k, (a, b) in enumerate(zip(outer, outer[1:])):
        z = top + (low - top) * (k + 0.5) / (rows - 1)
        mats = None
        if not quilted:
            mats = [m["fabric"] if abs((360.0 * (i + 0.5) / G.COUNT + 180.0) % 360.0 - 180.0) < gap(kind, z) + 2.5 else m["weave"] for i in range(G.COUNT)]
        im.bridge(a, b, m["weave"], mats=mats)
    for k, (a, b) in enumerate(zip(inner, inner[1:])):
        im.bridge(b, a, m["lining"] if k < 3 else m["weave"])
    im.bridge(inner[0], outer[0], m["weave"])
    im.bridge(outer[-1], inner[-1], m["weave"])
    if quilted:
        for j in range(1, 8):                              # the seams, a thin dark line in each valley
            z = 0.995 + QUILT * j
            pts = [trunk(z, lambda d: C.body_g(d, z) + pad(z) * 0.12 + 0.0016, hull=True)[0][i] for i in range(0, G.COUNT, 2)] if z < C.neck_z(0.0) - 0.004 else []
            if pts:
                K.tube(im, pts + pts[:1], 0.0011, seg=5, mat=m["seam"], caps=False)
    return im


def quilted_g(s, a, swell=None):
    """The parka's sleeve off the arm: rows of padding round it, flatter inside the elbow (it would fold through it there)."""
    f = s * 0.46 / QUILT
    inside = max(0.0, math.cos(math.radians(a + 90.0))) * smoothstep(0.36, 0.47, s) * smoothstep(0.68, 0.57, s)
    base = 0.0072 + 0.0018 * smoothstep(0.10, 0.40, s)
    return base + 0.0088 * (puff(f) if swell is None else swell) * (1.0 - 0.75 * inside) * smoothstep(0.02, 0.10, s)


def quilted_sleeves(m, look):
    im = IM("cl.garb-sleeve")
    s0, s1, rows = 0.030, 0.872, 84

    def ring(t, e):
        s = s0 + (s1 - s0) * t
        return arm(s, lambda a: quilted_g(s, a) + e, count=40)[0]
    C.layered(im, [ring(i / (rows - 1), 0.0) for i in range(rows)], [ring(i / (rows - 1), -C.THICK) for i in range(rows)],
              m["weave"], lambda t: m["lining"] if t > 0.45 else m["weave"])
    for j in range(1, 9):
        s = QUILT * j / 0.46
        if s < s1 - 0.06:
            pts = arm(s, lambda a: quilted_g(s, a, 0.0) + 0.0016, count=40)[0]
            K.tube(im, pts + pts[:1], 0.0011, seg=5, mat=m["seam"], caps=False)
    look["sleeve_extra"](im, m, ring)
    return P(both(im), "arm", 40.0)


def under_tunic(m, kind, hem, span, flare):
    """The tunic of the player's fabric under the robe's and the coat's open front: a panel inside their halves, its hem in
    the trim."""
    top = C.WAIST[kind]
    at = C.skirt_surface(top, C.HEMS[kind], flare, less=lambda z: 0.0034 + 0.0066 * smoothstep(top, top - 0.030, z))
    im = IM("bb.tunic")
    levels = [top + (hem + 0.030 - top) * i / 50 for i in range(51)] + [hem + 0.0295, hem + 0.0165, hem + 0.0060, hem + 0.0055, hem]
    cols = int(span * 2 / 2.5)

    def row(z, e):
        lift = 0.0012 if hem + 0.0058 <= z <= hem + 0.0297 else 0.0
        return [at(z, -span + 2 * span * j / cols, e + lift)[0] for j in range(cols + 1)]
    o, i = [im.add(row(z, 0.0)) for z in levels], [im.add(row(z, -0.0020)) for z in levels]
    for k in range(len(levels) - 1):
        z = (levels[k] + levels[k + 1]) / 2
        im.bridge(o[k], o[k + 1], m["trim"] if hem + 0.0056 < z < hem + 0.0298 else m["fabric"], closed=False)
        im.bridge(i[k + 1], i[k], m["lining"], closed=False)
    im.bridge(i[0], o[0], m["fabric"], closed=False)
    im.bridge(o[-1], i[-1], m["fabric"], closed=False)
    im.bridge([x[0] for x in i], [x[0] for x in o], m["fabric"], closed=False)
    im.bridge([x[-1] for x in o], [x[-1] for x in i], m["fabric"], closed=False)
    zb = hem + 0.0165
    cs = [at(zb, -span + 2 * span * j / (cols * 3), 0.0016)[0] for j in range(cols * 3 + 1)]
    ns = [(at(zb, -span + 2 * span * j / (cols * 3), 0.0100)[0] - c).normalized() for j, c in enumerate(cs)]
    C.braid(im, cs, ns, 0.0110, m)
    return P(im, "robe", 40.0)


def sash(m, look, at, top, z0, z1, g, **kw):
    """The sash in the player's fabric, its edges corded in the trim."""
    mm = dict(m, trim=m["fabric"], trim_deep=m["fabric_deep"], braid=False)
    out = C.sash(mm, look, at, top, z0, z1, g, **kw)
    edge = IM("bb.sash-edges")
    for z in (z0 + 0.0020, z1 - 0.0020):
        pts = []
        for j in range(120):
            d = 3.0 * j
            pts.append(C.torso_at(z, d, g + 0.0032)[0] if z >= top else C.on_surface(at, z, d, C.panel_e(z, 0.0040, top) + g + 0.0022)[0])
        loop(edge, pts, 0.0019, 7, m["trim"])
    return out + [P(edge, "robe", 30.0)]


def outer_face(kind, at, top):
    """on(a, z, e) -> (point, normal) on the hide's or the leather's outermost face: the trunk, the halves, the back panel."""
    span = EC.SPAN[kind] if kind != "robe" else 26.0
    off = C.PANEL_OFF + (C.BACK_OFF if kind == "coat" else 0.0)

    def on(a, z, e):
        if z >= top:
            return C.torso_at(z, a, e)
        aa = abs(((a + 180.0) % 360.0) - 180.0)
        panel = smoothstep(180.0 - span - 3.0, 180.0 - span + 0.5, aa)
        if kind == "garb":
            panel = max(panel, smoothstep(span + 3.0, span - 0.5, aa))
        return C.on_surface(at, z, a, C.panel_e(z, off, top) * panel + e)
    return on


class Face(EC.Face):
    """The garment's outermost face (eltcl13.Face), with the waists here."""

    def rise(self, a, z):
        z0, z1, g = WAISTED[self.kind]
        return g * smoothstep(z0 - 0.009, z0 - 0.001, z) * smoothstep(z1 + 0.009, z1 + 0.001, z)


FRONT_ROWS = ROWS[:3] + ((-0.55, 0.0170, 0.20, (196.0, 216.0), (0.024, 0.034)),)      # (shorter toward the open middle)


def front_fur(kind, on, top):
    """The fur turned out along the open front's edges, from the chest to the waist and on down to the hem: the coat's wide
    lapels, the robe's bands."""
    out = []
    high = 1.208 if kind == "robe" else (1.258 if C.hood_up() else 1.326)      # (the robe's under the pelt's strap)
    waist = WAISTED[kind]
    low = C.HEMS[kind] - 0.004
    for name, z0, z1 in (("front-fur-top", high, waist[1] + 0.005), ("front-fur", waist[0] - 0.004, low)):
        n = 60
        pts, ns, flows, hs, ths, zs = [], [], [], [], [], []
        for i in range(n + 1):
            z = z0 + (z1 - z0) * i / n
            if z >= top:
                h = 0.0220 if kind == "robe" else 0.0175 + 0.0175 * smoothstep(1.16, 1.31, z)
            else:
                h = (0.0210 if kind == "robe" else 0.0185) + 0.0085 * smoothstep(top, low, z)
            r = (Vector((on(gap(kind, z), z, 0.0)[0].x, on(gap(kind, z), z, 0.0)[0].y - on(180.0, z, 0.0)[0].y, 0.0))).length * 0.5
            a = gap(kind, z) + math.degrees(h * 0.22 / max(r, 0.08))
            if z < C.HEMS[kind] + 0.004:
                p, nn = on(a, C.HEMS[kind] + 0.004, 0.0)
                p = p + UP * (z - C.HEMS[kind] - 0.004)
            else:
                p, nn = on(a, z, 0.0)
            pts.append(p)
            ns.append(nn)
            hs.append(h)
            zs.append(z)
            ths.append((0.0135 if z >= top else 0.0150) * (0.45 + 0.55 * smoothstep(0.0, 0.10, i / n)) * (0.60 + 0.40 * smoothstep(1.0, 0.94, i / n)))
        if z0 > top:
            pts, ns = C.over_chest(pts, ns, zs, max(hs), min(zs))
        for i in range(n + 1):
            t = (pts[min(i + 1, n)] - pts[max(i - 1, 0)]).normalized()
            side = t.cross(ns[i]).normalized()
            if side.x < 0:
                side = -side
            flows.append((side * 0.80 + t * 0.60).normalized())
        out += fur_band(pts, ns, flows, hs, ths, False, name, "robe", 23 if z0 > top else 29, rows=FRONT_ROWS, mirror=True)
    return out


def hem_fur(kind, on):
    """The hem's fur, round from the open front's one edge to the other (the parka's all round)."""
    hem = C.HEMS[kind]
    z = hem + {"robe": 0.020, "coat": 0.018, "garb": 0.012}[kind]
    half = {"robe": 0.034, "coat": 0.030, "garb": 0.024}[kind]
    closed = kind == "garb"
    a0 = 0.0 if closed else gap(kind, z) + 4.0
    n = 240
    pts, ns, flows = [], [], []
    for i in range(n if closed else n + 1):
        a = a0 + (360.0 - 2 * a0) * i / n
        p, nn = on(a, z, 0.0)
        q = on(a, z - 0.012, 0.0)[0] if z - 0.012 > hem else p + (p - on(a, z + 0.012, 0.0)[0])
        pts.append(p)
        ns.append(nn)
        flows.append((q - p).normalized())
    return fur_band(pts, ns, flows, half, 0.0165 if kind != "garb" else 0.0150, closed, "hem-fur", "robe", 31, rows=FRONT_ROWS if closed else ROWS)


def boot_fur():
    """The boots' tops: a roll of fur over the turned-down cuff."""
    z, n = C.LT.BOOT_TOP - 0.015, 60
    lift = C.LT.boot_lift
    a, out, low = (G.leg(zz, g, count=n, lift=lift)[0] for zz, g in ((z, 0.0100), (z, 0.0200), (z - 0.020, 0.0100)))
    ns = [(q - p).normalized() for p, q in zip(a, out)]
    flows = [(q - p).normalized() for p, q in zip(a, low)]
    return fur_band(a, ns, flows, 0.023, 0.0120, True, "boot-fur", "leg", 43, size=0.74, mirror=True)


def cuff_fur(kind):
    """Big fur cuffs: a roll round the sleeve's end, its clumps toward the hand."""
    s, half, thick = {"robe": (0.784, 0.030, 0.0165), "coat": (0.822, 0.034, 0.0190), "garb": (0.822, 0.032, 0.0175)}[kind]

    def g(share):
        if kind == "garb":
            return lambda a: quilted_g(share, a, 0.8)
        rule = C.sleeve_g(kind, share)
        return (lambda a: rule(a) + 0.0030) if kind == "coat" else rule
    a, out, b = arm(s, g(s), count=72)[0], arm(s, lambda d: g(s)(d) + 0.010, count=72)[0], arm(s + 0.030, g(s + 0.030), count=72)[0]
    ns = [(q - p).normalized() for p, q in zip(a, out)]
    flows = [(q - p).normalized() for p, q in zip(a, b)]
    return fur_band(a, ns, flows, half, thick, True, "cuff-fur", "arm", 37, size=0.92, mirror=True)


# ------------------------------------------------------------------------------------------------ the wolf pelt

def pelt_edge(degrees):
    """The pelt's lower edge round the figure: short over the chest and the upper arms, down to the waist behind."""
    a = abs(((degrees + 180.0) % 360.0) - 180.0)
    keys = ((0.0, 1.176), (40.0, 1.176), (90.0, 1.186), (126.0, 1.128), (180.0, 1.028))
    for (a0, z0), (a1, z1) in zip(keys, keys[1:]):
        if a <= a1:
            return z0 + (z1 - z0) * smoothstep(a0, a1, a)
    return keys[-1][1]


def pelt_open(t):
    """Its front edges: degrees each side, a share t down them."""
    return 29.0 + 14.0 * smoothstep(0.35, 1.0, t)


class Pelt(CT.Mantle):
    """The Church's short cape's surface (ctcl13.Mantle), with the pelt's own edge."""

    def own(self, call, *args):
        saved, tuck = CT.edge_z, CT.TUCK
        CT.edge_z, CT.TUCK = pelt_edge, 0.0042
        try:
            return call(*args)
        finally:
            CT.edge_z, CT.TUCK = saved, tuck

    def tuck(self, parts, kind):
        return self.own(super().tuck, parts, kind)

    def push(self, p, gap_):
        return self.own(super().push, p, gap_)


PELT = [None]
SKIN_T = 0.0040           # the pelt's thickness under its fur


def pelt(m):
    """A large wolf pelt over the shoulders and back (Q238): its hide with long clumps in overlapping rows, darker along the
    spine, its ragged edge hanging free."""
    s = PELT[0]
    rng = random.Random(41)
    skin, tufts, seats = IM("bb.pelt"), IM("bb.pelt-tufts"), []
    rows, cols = 22, 97

    def spot(t, u, e):
        a0 = pelt_open(t)
        a = a0 + (360.0 - 2 * a0) * u
        return s.at(a, s.length_to(a, pelt_edge(a)) * t, e)[0], a
    outer = [skin.add([spot(i / (rows - 1), j / (cols - 1), SKIN_T)[0] for j in range(cols)]) for i in range(rows)]
    inner = [skin.add([spot(i / (rows - 1), j / (cols - 1), 0.0)[0] for j in range(cols)]) for i in range(rows)]
    shades = ["bb.pelt-dark" if abs((j + 0.5) / (cols - 1) - 0.5) < 0.085 else "bb.pelt" for j in range(cols - 1)]
    for a, b in zip(outer, outer[1:]):
        skin.bridge(a, b, "bb.pelt", closed=False, mats=shades)
    for a, b in zip(inner, inner[1:]):
        skin.bridge(b, a, "bb.patch", closed=False)
    skin.bridge(inner[0], outer[0], "bb.pelt", closed=False)
    skin.bridge(outer[-1], inner[-1], "bb.pelt", closed=False)
    skin.bridge([x[0] for x in inner], [x[0] for x in outer], "bb.pelt", closed=False)
    skin.bridge([x[-1] for x in outer], [x[-1] for x in inner], "bb.pelt", closed=False)
    up = C.hood_up()

    def covered(a, z):
        """Where the hood lies on the pelt its fur is pressed flat (left out)."""
        off = abs(((a + 180.0) % 360.0) - 180.0)
        if up:
            return z > 1.262 + 0.034 * abs(math.sin(math.radians(a))) ** 1.3
        return z > 1.180 + 0.030 * smoothstep(120.0, 180.0, 300.0 - off) and off > 112.0 or z > 1.318
    lengths = 9
    for k in range(lengths):
        t = 0.035 + 0.965 * (k + 1) / lengths - 0.085
        last = k == lengths - 1
        at_row = [spot(t, j / 120, SKIN_T)[0] for j in range(121)]
        run = [0.0]
        for a, b in zip(at_row, at_row[1:]):
            run.append(run[-1] + (b - a).length)
        x = rng.uniform(0.2, 0.8) * 0.022
        while x < run[-1]:
            j = next(i for i in range(120) if run[i + 1] >= x - 1e-9)
            u = (j + (x - run[j]) / max(run[j + 1] - run[j], 1e-9)) / 120
            x += 0.022 * rng.uniform(0.80, 1.20)
            p, a = spot(t, u, SKIN_T)
            if covered(a, G.unlift(p.z)):
                continue
            q = spot(min(t + 0.06, 1.0), u, SKIN_T)[0]
            o = s.at(a, s.length_to(a, pelt_edge(a)) * t, 0.0)[1]
            down = ((q - p) if t < 0.95 else (p - spot(t - 0.06, u, SKIN_T)[0])).normalized()
            across = down.cross(o).normalized()
            beta = math.radians(rng.uniform(5.0, 20.0))
            along = (down * math.cos(beta) + o * math.sin(beta) + across * rng.uniform(-0.26, 0.26)).normalized()
            length = rng.uniform(0.066, 0.092) * (1.16 if last else 1.0) * (0.80 + 0.20 * smoothstep(60.0, 120.0, abs(((a + 180.0) % 360.0) - 180.0)))
            spine = smoothstep(0.13, 0.05, abs(u - 0.5))
            mat = "bb.pelt-dark" if rng.random() < 0.12 + 0.80 * spine else ("bb.fur-dark" if rng.random() < 0.10 else "bb.pelt")
            BL.lock(tufts, p - down * 0.010 - o * 0.0050, along, (o - along * o.dot(along)).normalized(), length, length * rng.uniform(0.16, 0.23), mat,
                    curl=rng.uniform(0.0, 0.10), bend=rng.uniform(-0.14, 0.14), rows=7, seg=8)
            seats.append(p)
    # its front edges turned in fur
    return [P(skin, "mantle", 40.0), EC.R(tufts, "mantle", seats)]


STRAP = (1.216, 1.254)


def strap(m, tier):
    """The pelt held by a broad leather strap across the chest, fastened at each end with a horn toggle in a cord loop; rare
    the hunts tallied on it in silver thread (Q232: on the chest), epic the arrow mark at its middle."""
    s = PELT[0]
    zc, h = (STRAP[0] + STRAP[1]) / 2, (STRAP[1] - STRAP[0]) / 2
    r0 = s.radius(zc, 0.0) + 0.006
    reach = r0 * math.radians(pelt_open(0.45) + 7.0)

    def onto(x, z):
        a = math.degrees(x / r0)
        t = math.radians(a)

        def at(zz, e):
            r = max(s.radius(zc + dz, a) for dz in (-0.018, 0.0, 0.018)) + 0.0068 + e
            return Vector((r * math.sin(t), s.cy - r * math.cos(t), L((0.0, 0.0, zz)).z))
        return at(zc + z, 0.0), Vector((math.sin(t), -math.cos(t), 0.0))
    flat = IM("bb.pelt-strap")
    K.slab(flat, bb.clipped(-reach, reach, -h, h, 0.0060), 0.0034, 0.0008, mat="bb.patch", y=0.0)
    work = flat
    out = []
    for z in (-h + 0.0042, h - 0.0042):                    # a row of cord stitches along each edge
        n = int(reach * 2 / 0.0115)
        for i in range(n):
            x = -reach + 0.008 + (2 * reach - 0.016) * i / (n - 1)
            K.slab(work, K.ribbon_outline([(x - 0.0030, z), (x + 0.0030, z)], 0.00085), 0.0010, 0.0002, mat=m["cord"], y=-0.0022)
    if tier >= 2:
        for side, count in ((-1, 5), (1, 4)):
            bb.tally(work, count, 0.0165, m["silver"], -0.0024, wide=0.0035, pitch=0.0066, depth=0.0016,
                     matrix=Matrix.Translation((side * reach * 0.56, 0.0, 0.0)))
    if tier >= 3:
        size = 0.040
        K.slab(work, bb.clipped(-size * 0.48, size * 0.48, -size * 0.66, size * 0.66, size * 0.20), 0.0024, 0.0006, mat=m["dark"], y=-0.0030)
        K.slab(work, bb.arrow(size), 0.0018, 0.0004, mat=m["cold"] if tier >= 4 else m["silver"], y=-0.0048)
    out.append(P(ct13.wrapped(work, onto), "trunk", 30.0))
    ends = IM("bb.strap-toggles")
    for side in (-1, 1):
        p, n = onto(side * (reach - 0.010), 0.0)
        toggle(ends, p + n * 0.0125, UP, n, 0.050, 0.0062, m)
    out.append(P(ends, "trunk", 30.0))
    return out


# ------------------------------------------------------------------------------------------------ horn and cord

def toggle(im, p, along, out, length, r, m):
    """A horn toggle: a little curved, thicker in its middle, where the cord is wound."""
    along = (along - out * along.dot(out)).normalized()
    pts = [p + along * (length * (i / 10 - 0.5)) - out * (0.0030 * (2 * i / 10 - 1) ** 2) for i in range(11)]
    K.tube(im, pts, [r * (0.56 + 0.44 * math.cos(math.pi / 2 * abs(2 * i / 10 - 1)) ** 0.6) for i in range(11)], seg=12, mat="bb.horn")
    for dx in (-0.0024, 0.0024):
        K.torus(im, r * 1.02, 0.0015, m["cord"], seg=16, around=6, matrix=Matrix.Translation(p + along * dx) @ along.to_track_quat("Z", "Y").to_matrix().to_4x4())
    if m["tier"] >= 2:                                     # silver caps from rare
        for k in (0, 10):
            K.bead(im, pts[k], r * 0.66, m["silver"], seg=12)


def parka_front(m, tier):
    """The parka's closing: a leather placket down the middle with five horn toggles, each in a loop of cord sewn on either
    side under a leather tab; legendary cold light behind them."""
    onto = onto_chest(0.0, 1.150)
    z_top, z_low = (1.232 if C.hood_up() else 1.300), 1.012
    flat = IM("bb.placket")
    K.slab(flat, bb.clipped(-0.0215, 0.0215, z_low - 1.150, z_top - 1.150, 0.004), 0.0030, 0.0007, mat=m["patch"], y=0.0)
    if tier >= 4:
        K.slab(flat, [(-0.0030, z_low - 1.148), (0.0030, z_low - 1.148), (0.0030, z_top - 1.152), (-0.0030, z_top - 1.152)], 0.0012, 0.0002, mat=m["cold"], y=-0.0020)
    out = [P(ct13.wrapped(flat, onto), "trunk", 30.0)]
    im = IM("bb.toggles")
    count = 4 if C.hood_up() else 5
    for i in range(count):
        z = z_top - 0.026 - (z_top - z_low - 0.048) * i / (count - 1) - 1.150
        p, n = onto(0.0, z)
        toggle(im, p + n * 0.0095, Vector((1.0, 0.0, 0.0)), n, 0.052, 0.0062, m)
        for side in (-1, 1):
            tab = IM("tab")
            x = side * 0.047
            K.slab(tab, [(x - side * 0.013, z + 0.0085), (x + side * 0.006, z + 0.0110), (x + side * 0.013, z), (x + side * 0.006, z - 0.0110), (x - side * 0.013, z - 0.0085)][::side],
                   0.0026, 0.0006, mat=m["patch"], y=0.0)
            im.merge(ct13.wrapped(tab, onto))
            for dz in (-0.0034, 0.0034):                   # the loop's two strands
                pts = []
                for k in range(7):
                    f = k / 6
                    q, nn = onto(x * (1 - f) - side * 0.004 * f, z + dz * (1 - 0.55 * f))
                    pts.append(q + nn * (0.0034 + 0.0040 * f))
                K.tube(im, pts, 0.0019, seg=7, mat=m["cord"])
    out.append(P(im, "trunk", 30.0))
    return out


def stitch(im, on, u0, v0, u1, v1, r, mat):
    """A coarse stitch lying on the cloth, its ends going into it: on(u, v, e) -> the point e off the cloth."""
    pts = []
    for i in range(6):
        f = i / 5
        pts.append(on(u0 + (u1 - u0) * f, v0 + (v1 - v0) * f, r * (-0.5 + 1.25 * math.sin(math.pi * (0.10 + 0.80 * f)))))
    K.tube(im, pts, r, seg=7, mat=mat)


def evenly(at_angle, step):
    """Angles round a ring (at_angle(degrees) -> point) about `step` metres apart, a whole number of them."""
    run, pts = [0.0], [at_angle(2.0 * i) for i in range(181)]
    for a, b in zip(pts, pts[1:]):
        run.append(run[-1] + (b - a).length)
    n, out, k = max(6, round(run[-1] / step)), [], 0
    for i in range(n):
        s = run[-1] * (i + 0.5) / n
        while run[k + 1] < s:
            k += 1
        out.append(2.0 * (k + (s - run[k]) / max(run[k + 1] - run[k], 1e-9)))
    return out


def lacing(kind, face, m, tier, woman):
    """Dark cord laced up each side (its armour's): below the arm to the waist and on down the hip, crossing over a gap
    that shows the lining between two facings of dark leather, through eyelets in the fittings' metal; below, its two
    ends hang. Legendary a line of cold light in the gap."""
    im = IM("bb.lacing")
    A, z_top = LACE_AT["robe"] if kind == "robe" else LACE_AT["coat"][1 if woman else 0]
    z0, z1, _ = WAISTED[kind]

    def deg(z, metres):
        """How many degrees on from the lacing's middle lie so many metres along the cloth."""
        way, run, a = math.copysign(1.0, metres), 0.0, 0.0
        p = face.on(A, z, 0.0)[0]
        while True:
            q = face.on(A + a + way * 0.5, z, 0.0)[0]
            d = (q - p).length
            if run + d >= abs(metres) or abs(a) > 30.0:
                return a + way * 0.5 * min((abs(metres) - run) / max(d, 1e-9), 1.0)
            run, a, p = run + d, a + way * 0.5, q

    def line(lo, hi, off, lift, n=30):
        zs = [lo + (hi - lo) * i / n for i in range(n + 1)]
        return [list(v) for v in zip(*[face.on(A + deg(z, off), z, lift) for z in zs])]
    spans = [(z1 + 0.014, z_top)]
    if LACE_LOW[kind]:
        spans.append((LACE_LOW[kind], z0 - 0.014))
    for lo, hi in spans:
        n = max(1, round((hi - lo) / 0.052))
        zs = [lo + (hi - lo) * i / n for i in range(n + 1)]
        ends = (lo - 0.009, hi + 0.009)
        ribbon(im, *line(*ends, 0.0, 0.0012), LACE - 0.0026, 0.0007, m["lining"], seg=8)
        if tier >= 4:
            ribbon(im, *line(ends[0] + 0.004, ends[1] - 0.004, 0.0, 0.0022), 0.0034, 0.0006, m["cold"], seg=8)
        for side in (-1, 1):
            ribbon(im, *line(*ends, side * LACE, 0.0014), 0.0042, 0.0010, "bb.patch", seg=8)
        for z in zs:
            for side in (-1, 1):
                K.bead(im, face.on(A + deg(z, side * LACE), z, 0.0028)[0], 0.0036, m["fit"], seg=10)
        for a, b in zip(zs, zs[1:]):
            for side in (-1, 1):
                K.tube(im, [face.on(A + deg(a, side * LACE), a, 0.0050)[0], face.on(A, (a + b) / 2, 0.0070)[0],
                            face.on(A + deg(b, -side * LACE), b, 0.0050)[0]], 0.0024, seg=6, mat=m["cord"])
        if lo < z0:                                      # the cord's two ends, knotted, hanging
            K.bead(im, face.on(A, lo - 0.006, 0.0070)[0], 0.0056, m["cord"], seg=10)
            for side, length in ((-1, 0.066), (1, 0.052)):
                pts = []
                for i in range(9):
                    f = i / 8
                    z = lo - 0.008 - length * f
                    pts.append(face.on(A + deg(z, side * (0.0030 + 0.0085 * math.sin(1.9 * f))), z, 0.0052 - 0.0014 * f)[0])
                K.tube(im, pts, 0.0023, seg=6, mat=m["cord"])
                K.bead(im, pts[-1], 0.0034, m["cord"], seg=8)
    return P(both(im), "robe", 30.0)


# ------------------------------------------------------------------------------------------------ the waist

def waist(kind, face, m):
    """The pouch (its armour's) at the front of the left hip, opposite the sash's knot; on the robe and the garb it hangs
    from a dark cord wound twice round the sash."""
    z0, z1, _ = WAISTED[kind]
    zc = (z0 + z1) / 2
    out = []
    if kind != "coat":
        cord = IM("bb.waist-cord")
        for dz in (-0.0030, 0.0030):
            pts = [face.on(360.0 * i / 120, zc + dz, 0.0012)[0] for i in range(120)]
            loop(cord, pts, 0.0030, 7, m["cord"])
        out.append(P(cord, "robe", 30.0))
    top = zc + (0.010 if kind == "coat" else 0.002)
    p, _ = face.on(POUCH_AT[kind], top, 0.0)
    q, _ = face.on(POUCH_AT[kind], top - 0.050, 0.0)
    d = sum((face.on(POUCH_AT[kind] + da, zc, 0.0)[1] for da in (-6.0, 0.0, 6.0)), Vector())
    d = Vector((d.x, d.y, 0.0)).normalized()
    over = max(0.0, (q - p).dot(d))                       # (the skirt stands out below the waist: it leans on that)
    side = UP.cross(d).normalized()
    up = (UP * 0.050 - d * over).normalized()
    out_ = side.cross(up) * -1.0 if side.cross(up).dot(d) < 0 else side.cross(up)
    deep, w, tall = 0.021, 0.027, 0.062
    at = p + out_ * (deep / 2 + 0.0030)
    mtx = Matrix(((side.x, -out_.x, up.x, at.x), (side.y, -out_.y, up.y, at.y), (side.z, -out_.z, up.z, at.z), (0.0, 0.0, 0.0, 1.0)))
    turn = [(math.sin(math.pi / 2 * k / 4), math.cos(math.pi / 2 * k / 4)) for k in range(5)]
    outline = [(-w, 0.0), (-w, -tall + 0.012)] + [(-w + 0.012 - 0.012 * c, -tall + 0.012 - 0.012 * s) for s, c in turn[1:]]
    outline += [(w - 0.012 + 0.012 * s, -tall + 0.012 - 0.012 * c) for s, c in turn[:4]] + [(w, -tall + 0.012), (w, 0.0)]
    im, box = IM("bb.pouch"), IM("pouch-box")
    K.slab(box, outline, deep, 0.0025, mat="bb.pouch")
    K.slab(box, [(-w - 0.0012, 0.004), (w + 0.0012, 0.004), (w + 0.0012, -0.030), (0.0, -0.040), (-w - 0.0012, -0.030)], 0.0030, 0.0010,
           mat="bb.pouch", y=-deep / 2 - 0.0016)
    K.bead(box, Vector((0.0, -deep / 2 - 0.0042, -0.034)), 0.0036, m["fit"], seg=10)
    if kind != "coat":                                    # two loops over the cord
        for x in (-0.015, 0.015):
            K.slab(box, [(x - 0.0045, -0.004), (x + 0.0045, -0.004), (x + 0.0045, 0.013), (x - 0.0045, 0.013)], 0.0030, 0.0008, mat="bb.patch",
                   y=-deep / 2 + 0.0030)
    im.merge(box, mtx)
    out.append(EC.R(im, "robe", [p]))
    return out


# ------------------------------------------------------------------------------------------------ the chest's marks

TALLY_AT = {"garb": (-40.0, 1.242)}      # the tallies' patch, the arrow mark: degrees, height
ARROW_AT = {"garb": (40.0, 1.242)}


def onto_chest(degrees, z0):
    """(x, z) about a place on the garment's front (its angle and height) -> (point, outward), x across in metres."""
    x0 = C.torso_at(z0, degrees, 0.0)[0].x

    def onto(x, z):
        want, lo, hi = x0 + x, -85.0, 85.0
        for _ in range(26):
            mid = (lo + hi) / 2
            if C.torso_at(z0 + z, mid, 0.0)[0].x < want:
                lo = mid
            else:
                hi = mid
        a = (lo + hi) / 2
        p, n = C.torso_at(z0 + z, a, 0.0010)
        n = sum((C.torso_at(z0 + z + dz, a, 0.0)[1] for dz in (-0.018, -0.009, 0.009, 0.018)), n).normalized()
        ahead, over = Vector((0.0, n.y, n.z)).normalized(), 0.0      # (not sideways: the patch stays straight from the front)
        for d in (0.008, 0.016, 0.024, 0.032):
            up, low = C.torso_at(z0 + z + d, a, 0.0010)[0], C.torso_at(z0 + z - d, a, 0.0010)[0]
            over = max(over, ((up + low) / 2 - p).dot(ahead))
        return p + ahead * over, Vector((n.x * 0.4, n.y, n.z)).normalized()
    return onto


def tallies(m, kind):
    """Rare up: the hunts tallied in silver thread, two rows on a leather patch sewn on the right breast."""
    flat = IM("bb.chest-tally")
    for z, count in ((0.0115, 9), (-0.0115, 8)):
        bb.tally(flat, count, 0.0165, m["silver"], -0.0016, wide=0.0034, pitch=0.0062, depth=0.0016, matrix=Matrix.Translation((0.0, 0.0, z)))
    w, h = 0.0315, 0.0255
    K.slab(flat, bb.clipped(-w, w, -h, h, 0.0050), 0.0018, 0.0004, mat="bb.patch", y=0.0)
    for x in (-w, w):
        for z in (-h, h):
            s, c = math.copysign(1.0, x), math.copysign(1.0, z)
            K.slab(flat, K.ribbon_outline([(x - s * 0.0062, z - c * 0.0062), (x + s * 0.0022, z + c * 0.0022)], 0.0013), 0.0022, 0.0004, mat=m["cord"], y=-0.0008)
    return P(ct13.wrapped(flat, onto_chest(*TALLY_AT[kind])), "trunk", 30.0)


def arrow(m, tier, kind):
    """Epic up: the maker's mark on the left breast, an arrow pointing down on a dark patch, in silver; alight at
    legendary."""
    size = 0.046
    flat = IM("bb.arrow-mark")
    K.slab(flat, bb.clipped(-size * 0.50, size * 0.50, -size * 0.70, size * 0.70, size * 0.20), 0.0018, 0.0005, mat=m["dark"], y=0.0)
    K.slab(flat, bb.arrow(size), 0.0018, 0.0004, mat=m["cold"] if tier >= 4 else m["silver"], y=-0.0016)
    return P(ct13.wrapped(flat, onto_chest(*ARROW_AT[kind])), "trunk", 30.0)


def belt_marks(m, tier):
    """The coat's belt (its lapels cover the chest): rare the tallies in silver thread either side of the buckle, epic a
    plate with the arrow mark in the buckle."""
    z0, z1, _ = WAISTED["coat"]
    zc = (z0 + z1) / 2
    r = math.hypot(C.torso_at(zc, 0.0, 0.0)[0].x, C.torso_at(zc, 0.0, 0.0)[0].y - C.torso_at(zc, 180.0, 0.0)[0].y) / 2

    def onto(x, z):
        a = math.degrees(x / r)
        ring = trunk(zc + z, lambda d: C.body_g(d, zc + z) + 0.0040 + 0.0038, hull=True)[0]      # (the belt's own outline)
        f = (a % 360.0) / 360.0 * G.COUNT
        k = int(f) % G.COUNT
        p, q = ring[k], ring[(k + 1) % G.COUNT]
        t = (q - p).normalized()
        n = Vector((t.y, -t.x, 0.0)).normalized()
        out = Vector((math.sin(math.radians(a)), -math.cos(math.radians(a)), 0.0))
        return p.lerp(q, f - int(f)), n if n.dot(out) > 0 else -n
    flat = IM("bb.belt-marks")
    for side, count in ((-1, 5), (1, 4)):
        bb.tally(flat, count, 0.0180, m["silver"], 0.0, wide=0.0046, pitch=0.0088, depth=0.0016, matrix=Matrix.Translation((side * 0.064, 0.0, 0.0)))
    if tier >= 3:
        K.slab(flat, bb.clipped(-0.0230, 0.0230, -0.0195, 0.0195, 0.0055), 0.0040, 0.0007, mat=m["dark"], y=-0.0010)
        K.slab(flat, bb.arrow(0.032), 0.0018, 0.0004, mat=m["cold"] if tier >= 4 else m["silver"], y=-0.0036)
    return P(ct13.wrapped(flat, onto), "trunk", 30.0)


# ------------------------------------------------------------------------------------------------ the look

def sleeve_work(kind, tier):
    """What the ladder sews on the sleeves: uncommon the leather patches bound with cord, epic the silver bands."""
    def g_at(s):
        if kind == "garb":
            return lambda a: quilted_g(s, a, 0.85)
        return C.sleeve_g(kind, s)

    def extra(im, m, ring):
        def on(s, th, e):
            return arm(s, g_at(s)(th) + e, arc=(th, th), count=1)[0][0]

        def behind(s, th):
            """How far the arm's lining behind the armpit (C.FOLD) stands over the sleeve there."""
            near = smoothstep(C.FOLD[1], C.FOLD[2], math.cos(math.radians(th - C.FOLD[0])))
            return max(0.0, 0.0030 + C.FOLD[4] * near - g_at(s)(th)) if near > 0 else 0.0
        if tier >= 1:
            s0, s1, wide = PATCH[kind]

            def half(t):
                return wide * (0.30 + 0.70 * max(0.0, 1.0 - abs(2 * t - 1) ** 3.2) ** 0.5)
            rows, cols = 17, 25

            def lifted(s, th, e):
                return on(s, th, e + behind(s, th))

            def sheet(e):
                return [[lifted(s0 + (s1 - s0) * i / (rows - 1), half(i / (rows - 1)) * (-1 + 2 * j / (cols - 1)), e) for j in range(cols)] for i in range(rows)]
            C.layered(im, sheet(0.0034), sheet(0.0002), m["patch"], m["patch"], closed=False)
            for side in (-1, 1):
                for i in range(9):
                    s, h = s0 + (s1 - s0) * i / 8, half(i / 8)
                    stitch(im, lambda a, b, e, s=s, h=h: lifted(s + b, a, 0.0026 * smoothstep(h + 3.5, h - 1.0, abs(a)) + e), side * (h - 6.5), -0.0020,
                           side * (h + 6.0), 0.0020, 0.0014, m["cord"])
            mid = s0 + (s1 - s0) * 0.56
            for s in (mid - 0.0038, mid + 0.0038):
                pts = [on(s, th, 0.0018 + behind(s, th) + 0.0030 * smoothstep(half((s - s0) / (s1 - s0)) + 8.0, half((s - s0) / (s1 - s0)), abs(th)))
                       for th in [-180.0 + 360.0 * i / 60 for i in range(60)]]
                K.tube(im, pts + pts[:1], 0.0021, seg=6, mat=m["cord"], caps=False)
        if tier >= 3:
            for a, b in ((0.366, 0.399), (0.411, 0.420)) if kind != "robe" else ((0.610, 0.643), (0.655, 0.664)):
                def ring_(t, e, a=a, b=b):
                    s = a + (b - a) * t
                    return arm(s, lambda th: g_at(s)(th) + 0.0020 + e, count=40)
                G.plate(im, ring_, 3, m["silver"], None, (), thick=0.0018)
    return extra


def seams(m, kind):
    """The leather's seams sewn in dark cord, coarse slanted stitches: down the back panel's edges."""
    def extra(im, _, kind_, name, at, a0, a1, off, top, hem):
        if name != "back":
            return

        def on(a, z, e):
            return at(z, a, C.panel_e(z, off, top) + e)[0]
        z0, z1 = top - 0.050, hem + 0.066
        n = max(3, round((z0 - z1) / 0.030))
        for side in (-1, 1):
            edge = 180.0 + side * (a1 - a0) / 2
            for i in range(n):
                z = z0 + (z1 - z0) * (i + 0.5) / n
                r = (at(z, edge, 0.0)[0] - at(z, edge, 0.0)[1]).length
                w = math.degrees(0.0085 / r)
                stitch(im, on, edge - side * (w * 2.2), z - 0.0055, edge - side * (w * 0.35), z + 0.0055, 0.0020, m["cord"])
    return extra


def yoke(im, m, kind):
    """The coat's shoulder yoke behind: a seam across the back, sewn in cord."""
    def on(a, z, e):
        return C.torso_at(z, a, e)[0]

    def z_at(a):
        return 1.196 - 0.016 * math.cos(math.radians((a - 180.0) * 1.6))
    line = [on(a, z_at(a), 0.0004) for a in range(112, 249, 4)]
    K.tube(im, line, 0.0011, seg=5, mat=m["seam"])
    for a in range(118, 244, 9):
        stitch(im, on, a - 1.8, z_at(a) - 0.0065, a + 1.8, z_at(a) + 0.0065, 0.0019, m["cord"])


def build(kind, tier, ctx):
    m = C.materials(kind, tier, MAKER)
    part = m["weave_part"]
    m["silver"], m["cord"], m["dark"], m["cold"] = part.m("trim"), part.m("wrap"), part.m("dark"), part.m("rune")
    m["fit"] = m["silver"] if tier >= 2 else m["metal"]
    m["fabric"], m["fabric_deep"] = m["weave"], m["weave_deep"]
    m["weave"], m["seam"] = BODY[kind], "bb.patch-dark"
    m["patch"] = "bb.patch-dark" if kind == "garb" else "bb.patch"
    if kind == "coat":
        m["strap"] = "bb.patch-dark"
    C.LT.CLEAR[0] = C.LT.Clearance(ctx)
    C.TORSO_AT[0] = C.LT.trunk_surface(lambda d, z: C.body_g(d, z) + pad(z)) if kind == "garb" else None
    look = dict(buckle=m["fit"], skirt=False, boot_cuff="bb.fur", sleeve_extra=sleeve_work(kind, tier), skirt_extra=seams(m, kind))
    if tier >= 4:
        lo = {"robe": 0.066, "coat": 0.060, "garb": 0.046}[kind]
        look["hem_stripes"] = lambda kind_: [(lo, lo + 0.0046, m["cold"], 0.0020)]
    out = C.legwear(ctx, m, kind, look)
    top, hem = C.WAIST[kind], C.HEMS[kind]
    plain = dict(m, trim=m["weave"], braid=False)         # (the fur lies over the hems and edges: no trim band there)
    trunk_im = torso(m, kind, top - 0.009)
    if kind == "coat":
        yoke(trunk_im, m, kind)
    made = [P(trunk_im, "trunk", 40.0)]
    if kind == "garb":
        made.append(quilted_sleeves(m, look))
        look["push"] = off_padding()
        parts, at = C.skirt_parts(plain, kind, top, hem, 0.10, look, front_span=22.0)
        made += parts + sash(m, look, at, top, 0.925, 0.995, 0.0032, knot=-44.0, ends=(0.084, 0.066), wide=True)
    else:
        made.append(C.sleeves(m, kind, look))
        flare = {"robe": 0.55, "coat": 0.24}[kind]
        parts, at = C.skirt_parts(plain, kind, top, hem, flare, look, front_span={"robe": 26.0, "coat": 22.0}[kind], opening=lambda z: gap(kind, z) - 4.0)
        made += parts
        made.append(under_tunic(m, kind, hem + 0.004 if kind == "robe" else 0.735, 46.0 if kind == "robe" else 38.0, flare))
        made += sash(m, look, at, top, 0.940, 0.998, 0.0032, knot=-47.0, ends=(0.170, 0.136), wide=True) if kind == "robe" else [C.belt(m, look, 0.972, 1.004)]
    out += made
    on = outer_face(kind, at, top)
    if kind == "robe":
        PELT[0] = Pelt(made, kind)
        PELT[0].tuck(made, kind)
        s = PELT[0]
        look["ground"] = (lambda z, d: s.radius(z, d) + SKIN_T + 0.0015), s.cy
        look["push"] = lambda p, e: s.push(p, e + SKIN_T + 0.0015)
        out += pelt(m) + strap(m, tier)
    hood = dict(m, weave=m["fabric"])
    if C.hood_up():
        raised = C.hood_up_parts(ctx, hood, look)
        out += raised if kind == "robe" else [dict(p_, rule="neck") for p_ in raised]
        out += fur_up(look["face_edge"][0])
    else:
        look["hood_extra"] = lambda im, mm, state, geo_: look.__setitem__("rim", geo_)
        out.append(C.hood_down(hood, look))
        out += fur_down(look["rim"])
    out += cuff_fur(kind) + hem_fur(kind, on)
    geo = dict(skirt=at, top=top)
    face = Face(kind, geo)
    if kind != "garb":
        out += front_fur(kind, on, top)
        out.append(lacing(kind, face, m, tier, C.is_woman(ctx)))
        if kind == "coat":
            out += boot_fur()
    else:
        out += parka_front(m, tier)
        out += boot_fur()
    out += waist(kind, face, m)
    if kind == "coat" and tier >= 2:
        out.append(belt_marks(m, tier))
    if kind == "garb":                                     # (the robe's tallies and arrow are on the pelt's strap)
        if tier >= 2:
            out.append(tallies(m, kind))
        if tier >= 3:
            out.append(arrow(m, tier, kind))
    return out


TYPES = {k: (lambda ctx, tier, k=k: build(k, tier, ctx)) for k in ("robe", "coat", "garb")}


def outfit(kind, tier, ctx):
    out = []
    for one in kind.split("+"):
        out += TYPES[one](ctx, tier)
    return out
