# ctcl13.py: the Church of Talos's clothing (GM3 step 13, the manager's scratch) on cloth13's frame (Q199-Q205, Q208,
# approved with Q211). The user's answers (2026-12-15): Q213 a storm priest: a short blood-red cape over the shoulders with
# a jagged lower edge, closed at the chest by two round clasps, a metal bolt hanging below them; Q214 only the added pieces
# blood red with gold edges, the garment and the hood in the player's materials; Q215 straight trimmed hems with a lightning
# zigzag embroidered above; Q216 the ladder as its armour's: uncommon the zigzag above the hem; rare gold edging, the storm
# emblem on the clasps and the back, a gold chain; epic blue stones and a second zigzag; legendary the bolts alight.
import math

from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

import body
import cloth13 as C
import ct13
import fitkit as G
import forge as F
import imcl13
import itemkit as K
from arm13 import P
from fitkit import L
from itemkit import IM, ROT, smoothstep
from marks13 import bolt_outline, storm_logo
from oult13 import lay_frame

MAKER = "church-of-talos"
K.material("ct.mantle", "#9a2428", "#5e1016", band=0.30)
K.material("ct.mantle-lining", "#5a1218", "#36080d", band=0.30)
K.material("ct.gold-thread", "#f0cf68", "#b08a30", band=0.30)
K.material("ct.gold-plain", "#f0cf68", "#b08a30", band=0.30)      # (the small pieces' gold: a highlight would cover them whole)
UP = Vector((0.0, 0.0, 1.0))
CLASP_Z = 1.243           # the clasps' height on the chest (modelled), under the raised hood's cowl
TEETH = 8                 # the jagged edge's points to a side
DEPTH = 0.026
OFF = 0.0042              # the cape off the cloth under it along its own normal (over the shoulders a radius says nothing)
TUCK = 0.0026             # how far the garment is drawn in where the cape lies over it
FOLD = 1.0


# ------------------------------------------------------------------------------------------------ the cape's surface

def hull(points):
    pts = sorted(set((round(x, 6), round(y, 6)) for x, y in points))

    def half(seq):
        out = []
        for p in seq:
            while len(out) >= 2 and (out[-1][0] - out[-2][0]) * (p[1] - out[-2][1]) - (out[-1][1] - out[-2][1]) * (p[0] - out[-2][0]) <= 0:
                out.pop()
            out.append(p)
        return out
    a, b = half(pts), half(reversed(pts))
    return a[:-1] + b[:-1]


class Mantle:
    """The short cape's surface: it falls over the garment as it's made (its body and its sleeves): per height the convex
    outline round both, never drawing in on its way down, and per angle (0 the front, 180 the back) a line from the
    neckline out over the shoulder and down, walked by its length."""
    RAYS = 180
    STEP = 0.004
    ARMS_TO = 1.125        # below it (the cape ends above it at the sides) the arms are left out

    def __init__(self, parts, kind):
        def tree(names):
            verts, polys = [], []
            for part in parts:
                im = part.get("im")
                if im is None or im.name not in names:
                    continue
                base = len(verts)
                verts += im.v
                polys += [tuple(i + base for i in f) for f in im.f]
            return BVHTree.FromPolygons(verts, polys)
        self.cy = body.TORSO(1.25)[3]
        fronts = ("cl.robe-wrap", "cl.coat-front")
        all_ = tree((f"cl.{kind}-body", f"cl.{kind}-sleeve") + fronts)
        torso = tree((f"cl.{kind}-body",) + fronts)
        self.zs = [1.364 - self.STEP * i for i in range(int((1.364 - 1.000) / self.STEP) + 1)]
        raw = []
        above = [0.0] * self.RAYS
        for z in self.zs:
            c = L((0.0, self.cy, z))
            pts = []
            for k in range(self.RAYS):
                a = 2 * math.pi * k / self.RAYS
                d = Vector((math.sin(a), -math.cos(a), 0.0))
                hit = (all_ if z >= self.ARMS_TO else torso).ray_cast(c + d * 0.6, -d, 0.6)
                r = 0.6 - hit[3] if hit[0] is not None else 0.045
                pts.append((r * d.x, r * d.y))
            ring = hull(pts)
            row = []
            for k in range(self.RAYS):
                a = 2 * math.pi * k / self.RAYS
                dx, dy = math.sin(a), -math.cos(a)
                best = 0.0
                for (x0, y0), (x1, y1) in zip(ring, ring[1:] + ring[:1]):
                    ex, ey = x1 - x0, y1 - y0
                    det = ex * dy - ey * dx
                    if abs(det) < 1e-12:
                        continue
                    u = (dx * y0 - dy * x0) / det
                    if -1e-6 <= u <= 1 + 1e-6:
                        best = max(best, (x0 + ex * u) * dx + (y0 + ey * u) * dy)
                row.append(max(best, above[k]))
            raw.append(row)
            above = row
        # softened over the heights and round, but never into the cloth under it
        n = self.RAYS
        soft = raw
        for _ in range(8):
            soft = [[(soft[max(i - 1, 0)][k] + 2 * soft[i][k] + soft[min(i + 1, len(soft) - 1)][k]) / 4 for k in range(n)] for i in range(len(soft))]
            soft = [[(r[(k - 1) % n] + 2 * r[k] + r[(k + 1) % n]) / 4 for k in range(n)] for r in soft]
        self.r = [[max(s + 0.0040, q + 0.0030) for s, q in zip(a, b)] for a, b in zip(soft, raw)]
        self.lines = {}

    def radius(self, z, degrees):
        """How far out the cape lies at a modelled height."""
        f = min(max((self.zs[0] - z) / self.STEP, 0.0), len(self.zs) - 1.001)
        i = int(f)
        g = (degrees % 360.0) / 360.0 * self.RAYS
        k = int(g) % self.RAYS
        u, w = f - i, g - int(g)

        def at(row):
            return row[k] * (1 - w) + row[(k + 1) % self.RAYS] * w
        return at(self.r[i]) * (1 - u) + at(self.r[i + 1]) * u

    def line(self, k):
        """The line down at ray k: [(length, r, z)] from the neckline."""
        if k not in self.lines:
            a = 360.0 * k / self.RAYS
            z0 = C.neck_z(a) - 0.004
            zs = [z0 - 0.003 * i for i in range(int((z0 - 1.004) / 0.003))]
            out, run, last = [], 0.0, None
            for z in zs:
                r = self.radius(z, a)
                zb = L((0.0, 0.0, z)).z
                if last:
                    run += math.hypot(r - last[0], zb - last[1])
                out.append((run, r, zb, z))
                last = (r, zb)
            self.lines[k] = out
        return self.lines[k]

    @staticmethod
    def _find(line, value, key):
        lo, hi = 0, len(line) - 1
        sign = 1 if key == 0 else -1
        while hi - lo > 1:
            mid = (lo + hi) // 2
            if sign * line[mid][key] <= sign * value:
                lo = mid
            else:
                hi = mid
        a, b = line[lo], line[hi]
        return a, b, (value - a[key]) / (b[key] - a[key] or 1e-9)

    def tuck(self, parts, kind):
        """The garment drawn in a little where the cape covers it well, so that it stays under it when the arms move."""
        for part in parts:
            im = part.get("im")
            if im is None or im.name not in (f"cl.{kind}-body", f"cl.{kind}-sleeve"):
                continue
            normals = [Vector() for _ in im.v]
            for f in im.f:
                a, b, c = (im.v[i] for i in f[:3])
                n = (b - a).cross(c - a)
                for i in f:
                    normals[i] += n
            for i, p in enumerate(im.v):
                deg = math.degrees(math.atan2(p.x, -(p.y - self.cy)))
                z = G.unlift(p.z)
                off = abs(deg)
                deep = smoothstep(0.010, 0.045, z - edge_z(deg)) * smoothstep(24.0, 40.0, off)
                r = math.hypot(p.x, p.y - self.cy)
                if deep <= 0.0 or z > C.neck_z(deg) - 0.012 or normals[i].length < 1e-12:
                    continue
                out = Vector((math.sin(math.radians(deg)), -math.cos(math.radians(deg)), 0.6))
                n = normals[i].normalized()
                inward = n if n.dot(out) < 0 else -n
                if r > 0.055:
                    im.v[i] = p + inward * TUCK * deep

    def push(self, p, gap):
        """A point moved out of the cape to at least `gap` off it (what lies over it: the raised hood's cowl)."""
        if not hasattr(self, "tree"):
            angles = [4.0 * i for i in range(91)]
            steps = 40
            verts, polys = [], []
            for a in angles:
                end = self.length_to(a, edge_z(a))
                verts += [self.at(a, end * j / steps)[0] for j in range(steps + 1)]
            for i in range(len(angles) - 1):
                for j in range(steps):
                    k = i * (steps + 1) + j
                    polys.append((k, k + 1, k + steps + 2, k + steps + 1))
            self.tree = BVHTree.FromPolygons(verts, polys)
        for _ in range(3):
            q, n, _, _ = self.tree.find_nearest(p)
            if q is None:
                return p
            out = Vector((q.x, q.y - self.cy, 0.10))
            if n.dot(out) < 0:
                n = -n
            d = (p - q).dot(n)
            if d >= gap or (p - q).length > 0.06:
                return p
            p = p + n * (gap - d)
        return p

    def length_to(self, degrees, z):
        """The length from the neckline down to a modelled height at an angle."""
        g = (degrees % 360.0) / 360.0 * self.RAYS
        k, w = int(g) % self.RAYS, g - int(g)
        out = 0.0
        for kk, ww in ((k, 1 - w), ((k + 1) % self.RAYS, w)):
            a, b, t = self._find(self.line(kk), z, 3)
            out += ww * (a[0] + (b[0] - a[0]) * t)
        return out

    def at(self, degrees, s, e=0.0):
        """The built point at an angle, s down the line, its folds in, `e` off it."""
        def plain(d, ss):
            g = (d % 360.0) / 360.0 * self.RAYS
            k, w = int(g) % self.RAYS, g - int(g)
            r = z = 0.0
            for kk, ww in ((k, 1 - w), ((k + 1) % self.RAYS, w)):
                a, b, t = self._find(self.line(kk), ss, 0)
                r += ww * (a[1] + (b[1] - a[1]) * t)
                z += ww * (a[2] + (b[2] - a[2]) * t)
            t = math.radians(d)
            return Vector((r * math.sin(t), self.cy - r * math.cos(t), z))
        p = plain(degrees, s)
        n = (plain(degrees + 1.5, s) - plain(degrees - 1.5, s)).cross(plain(degrees, s + 0.004) - plain(degrees, max(s - 0.004, 0.0)))
        n = -n.normalized() if n.length > 1e-12 else Vector((math.sin(math.radians(degrees)), -math.cos(math.radians(degrees)), 0.0))
        out = Vector((math.sin(math.radians(degrees)), -math.cos(math.radians(degrees)), 0.35))
        if n.dot(out) < 0:
            n = -n
        # soft folds growing toward the edge, none at the middle of the back (the emblem) or by the clasps
        off = abs(((degrees + 180.0) % 360.0) - 180.0)
        fold = smoothstep(0.070, 0.190, s) * smoothstep(176.0, 140.0, off) * smoothstep(22.0, 46.0, off)
        e += OFF + FOLD * 0.0060 * fold * (0.5 + 0.5 * math.cos(math.radians(off * 9.0)))
        return p + n * e, n


def edge_z(degrees):
    """The cape's lower edge (its notches' line) round the figure: over the upper arms at the sides, lower at the back."""
    a = abs(((degrees + 180.0) % 360.0) - 180.0)
    keys = ((0.0, 1.150), (35.0, 1.152), (90.0, 1.176), (128.0, 1.122), (180.0, 1.060))
    for (a0, z0), (a1, z1) in zip(keys, keys[1:]):
        if a <= a1:
            return z0 + (z1 - z0) * smoothstep(a0, a1, a)
    return keys[-1][1]


def opening(t):
    """The half-angle the cape stands open at the front, a share t down it: closed to the clasps, then falling away."""
    return 13.0 + 27.0 * smoothstep(0.50, 1.0, t) ** 1.3


# ------------------------------------------------------------------------------------------------ the cape

MANTLE = [None]


def cape(m, marks, tier):
    """The short blood-red cape (Q213), its edge cut in lightning points and bound in gold at every rarity (Q214), the
    binding broader from rare; the storm emblem embroidered on the back from rare (Q216)."""
    s = MANTLE[0]
    wide = 0.0052 if tier < 2 else 0.0088
    # the edge's arc by its length, from the back's middle to the front opening
    n = 90
    end = opening(1.0)
    angles = [180.0 - (180.0 - end) * i / n for i in range(n + 1)]
    pts = [s.at(a, s.length_to(a, edge_z(a)))[0] for a in angles]
    run = [0.0]
    for a, b in zip(pts, pts[1:]):
        run.append(run[-1] + (b - a).length)
    total = run[-1]

    def share(x):
        """The share of the way round (0 the back's middle, 1 the opening) at a length x along the edge."""
        x = min(max(x, 0.0), total)
        i = next(i for i in range(n) if run[i + 1] >= x - 1e-9)
        return (i + (x - run[i]) / max(run[i + 1] - run[i], 1e-9)) / n
    # the jagged line: (x along the edge, how far below the notches); a point at the back's middle, the others leaning
    # toward it, one at the opening's corner
    width = total / TEETH
    cut = 0.30
    line = []
    for i in range(TEETH):
        for f in (0.0, 0.10, 0.20, 0.30, 0.42, 0.54, 0.66, 0.78, 0.89):
            h = 1 - f / cut if f <= cut else (f - cut) / (1 - cut)
            line.append(((i + f) * width, h * DEPTH))
    line.append((total, DEPTH))
    # the binding's inner line: the edge's true inset by its width, taken straight up each column (an inset moved sideways
    # makes the columns cross by the points: faces inside out, drawn as stray ink)
    def edge_at(x):
        x = abs(x) if x <= total else 2 * total - x
        k = min(int(x / width), TEETH - 1)
        f = x / width - k
        return DEPTH * (1 - f / cut if f <= cut else (f - cut) / (1 - cut))
    inner = []
    for x, _ in line:
        near = [wide * (k / 24.0 - 1.0) for k in range(49)]
        inner.append((x, min(edge_at(x + d) - math.sqrt(max(wide * wide - d * d, 0.0)) for d in near)))
    rows = 34
    LEVEL = rows - 6

    def column(x, drop, drop_in, side, e, tuck=0.0):
        """A line of the cape down to a point of its edge: the rows, the binding's inner line, the edge."""
        out = []
        u = share(x)
        for i in range(rows + 1):
            # (the rows lie level round the cape; only the last few run out into the points, or neighbours bend apart)
            d = drop if i == rows else drop_in
            f = min(i / LEVEL, 1.0)
            a = 180.0 - (180.0 - opening(min(i / (rows - 1), 1.0))) * u
            full = s.length_to(a, edge_z(a))
            length = (full - 0.016) * f
            if i > LEVEL:
                length += (0.016 + d) * min((i - LEVEL) / (rows - 1 - LEVEL), 1.0)
                if i == rows:
                    length = full + d
            p, nn = s.at(side * a, length, e)
            if tuck:                                # the front edges' binding: in from the opening along the cloth
                q, _ = s.at(side * (a + 2.0), length, e)
                p = p + (q - p).normalized() * tuck
            out.append(p)
        return out
    cols = list(zip(line, inner))
    grids = []
    for e in (0.0, -0.0020):
        g = []
        (x, d), (xi, di) = cols[-1]
        g.append(column(x, d, di, -1, e))
        g.append(column(x, d, di, -1, e, tuck=wide))
        for (x, d), (xi, di) in reversed(cols[1:-1]):
            if total - x > wide * 1.6:
                g.append(column(x, d, di, -1, e))
        for (x, d), (xi, di) in cols[:-1]:
            if total - x > wide * 1.6:
                g.append(column(x, d, di, 1, e))
        (x, d), (xi, di) = cols[-1]
        g.append(column(x, d, di, 1, e, tuck=wide))
        g.append(column(x, d, di, 1, e))
        grids.append(g)
    im = IM("ct.mantle")
    gold = "ct.gold-thread"
    outer, under = grids
    o = [im.add([c[i] for c in outer]) for i in range(rows + 1)]
    b = [im.add([c[i] for c in under]) for i in range(rows + 1)]
    last = len(outer) - 2
    for i in range(rows):
        mats = [gold if i == rows - 1 or j in (0, last) else "ct.mantle" for j in range(last + 1)]
        im.bridge(o[i], o[i + 1], "ct.mantle", closed=False, mats=mats)
        im.bridge(b[i + 1], b[i], "ct.mantle-lining", closed=False)
    im.bridge(b[0], o[0], gold, closed=False)
    im.bridge(o[-1], b[-1], gold, closed=False)
    im.bridge([r[0] for r in b], [r[0] for r in o], gold, closed=False)
    im.bridge([r[-1] for r in o], [r[-1] for r in b], gold, closed=False)
    if tier >= 2:
        # the emblem on the back, laid on the cloth point by point (it reads from behind)
        cloth = BVHTree.FromPolygons([p for c in outer for p in c],
                                     [(j * (rows + 1) + i, j * (rows + 1) + i + 1, (j + 1) * (rows + 1) + i + 1, (j + 1) * (rows + 1) + i)
                                      for j in range(last + 1) for i in range(rows)])
        zc = L((0.0, 0.0, 1.121)).z

        def on(x, z):
            hit = cloth.ray_cast(Vector((-x, 0.6, zc + z)), Vector((0.0, -1.0, 0.0)), 0.6)
            q, nn = hit[0], hit[1]
            return q + nn * 0.0006 * (1 if nn.y > 0 else -1), nn if nn.y > 0 else -nn
        im.merge(ct13.wrapped(storm_logo(marks, 0.078, tier, cloth=True), on))
    return P(im, "mantle", 40.0)


# ------------------------------------------------------------------------------------------------ the clasps and the bolt

def clasps(m, marks, tier, torso):
    """Two round clasps on the cape's front edges (a plain disc with the bolt, the storm emblem from rare), a cord between
    them (a gold chain from rare) and the metal bolt hanging from its middle: its head set with a blue stone from epic,
    alight at legendary. The chain and the bolt are in the garment's own piece (`torso`): their ink is the fine inner line."""
    s = MANTLE[0]
    im = IM("ct.clasps")
    gold = "ct.gold-plain" if tier >= 2 else marks["bolt"]
    a = 19.0
    down = s.length_to(a, CLASP_Z)
    ends = []
    for side in (1, -1):
        p, _ = s.at(side * a, down, 0.0)
        around = [s.at(side * (a + da), down + ds, 0.0)[1] for da, ds in ((0, 0), (8, 0), (-5, 0), (0, 0.016), (0, -0.016))]
        n = sum(around, Vector()).normalized()
        im.merge(storm_logo(marks, 0.043, tier, plain=tier < 2), lay_frame(p + n * 0.0022, n))
        K.torus(im, 0.0212, 0.0024, gold, seg=40, around=8, matrix=lay_frame(p + n * 0.0026, n) @ ROT("X", 90))
        ends.append((p + n * 0.0030, n))
    (p0, n0), (p1, n1) = ends
    r = 0.0185
    across = (p1 - p0).normalized()
    start, stop = p0 + (across * 0.62 - UP * 0.78) * r, p1 - (across * 0.62 + UP * 0.78) * r      # from the discs' lower inner sides
    sag = 0.014
    out = []
    count = 8 if tier >= 2 else 17

    def off_cloth(q, e):
        """The point no nearer the chest than e off the garment there."""
        z = G.unlift(q.z)
        ang = math.degrees(math.atan2(q.x, -(q.y - s.cy)))
        y = C.torso_at(z, ang, e)[0].y
        return Vector((q.x, min(q.y, y), q.z))
    for i in range(count):
        f = i / (count - 1)
        q = start.lerp(stop, f) - UP * sag * 4 * f * (1 - f)
        out.append(off_cloth(q, 0.0058))
    if tier >= 2:
        for i, (u, v) in enumerate(zip(out, out[1:])):
            d = (v - u).normalized()
            frame = d.to_track_quat("X", "Z").to_matrix().to_4x4() @ ROT("X", 90 * (i % 2))
            frame.translation = (u + v) / 2
            K.torus(torso, (v - u).length * 0.60, 0.0021, gold, seg=12, around=6, matrix=frame @ Matrix.Diagonal((1.0, 0.62, 1.0, 1.0)))
    else:
        K.tube(torso, out, 0.0021, seg=8, mat=gold)
    # the bolt, hanging flat against the chest from the cord's middle
    tall = 0.070
    hang = (out[(len(out) - 1) // 2] + out[len(out) // 2]) / 2
    z_top = hang.z - (0.003 if tier < 3 else 0.009)
    zs = [z_top - tall * i / 10 for i in range(11)]
    face = [C.torso_at(G.unlift(z), 0.0, 0.0050)[0] for z in zs]
    # flat against the cloth's furthest points, at the lean that leaves the least room behind it
    best = None
    for i in range(-30, 31):
        slope = i / 30.0
        y0 = min(q.y + slope * (z_top - q.z) for q in face)          # the plane: y = y0 - slope * (z_top - z)
        room = sum(q.y - (y0 - slope * (z_top - q.z)) for q in face)
        if best is None or room < best[0]:
            best = (room, slope, y0)
    _, slope, y0 = best
    n = Vector((0.0, -1.0, slope)).normalized()
    centre = Vector((0.0, y0 - slope * tall / 2, z_top - tall / 2))
    flat = IM("bolt")
    F.plate_xz(flat, bolt_outline(tall), 0.0044, 0.0010, marks["rune"] if tier >= 4 else gold)
    torso.merge(flat, lay_frame(centre, n))
    if tier >= 3:                       # a blue stone in gold where the bolt hangs from the chain
        at = lay_frame(Vector((0.0, hang.y - 0.0022, hang.z - 0.001)), n)
        K.torus(torso, 0.0086, 0.0020, gold, seg=28, around=8, matrix=at @ ROT("X", 90))
        stone = IM("stone")
        K.gem(stone, (0.0, 0.0, 0.0), 0.0080, facets=10, mat=marks["gem"], back=False)
        torso.merge(stone, at @ ROT("X", 90))
    else:
        K.torus(torso, 0.0040, 0.0014, gold, seg=14, around=6, matrix=lay_frame(Vector((0.0, hang.y - 0.0012, hang.z - 0.002)), n) @ ROT("X", 90))
    return P(im, "trunk", 30.0)


# ------------------------------------------------------------------------------------------------ the embroidery

def zigzag(im, on, u0, u1, step, amp, half, mat):
    """A lightning zigzag embroidered on the cloth: on(u, v) -> a point just off it, u along the hem, v up; its legs each
    `step` metres long along the cloth."""
    n = 160
    line = [on(u0 + (u1 - u0) * i / n, 0.0) for i in range(n + 1)]
    run = [0.0]
    for a, b in zip(line, line[1:]):
        run.append(run[-1] + (b - a).length)

    def share(f):
        want = f * run[-1]
        i = next(i for i in range(n) if run[i + 1] >= want - 1e-9)
        return (i + (want - run[i]) / max(run[i + 1] - run[i], 1e-9)) / n
    legs = max(2, 2 * int(round(run[-1] / step / 2)))
    parts = 3
    top, low = [], []
    for i in range(legs * parts + 1):
        f = i / parts
        k = int(f)
        w = f - k
        v = (w if k % 2 == 0 else 1 - w) * 2 - 1
        if i == legs * parts:
            v = -1.0
        u = u0 + (u1 - u0) * share(i / (legs * parts))
        top.append(on(u, v * amp + half))
        low.append(on(u, v * amp - half))
    a, b = im.add(low), im.add(top)
    im.bridge(a, b, mat, closed=False)


def look_of(kind, m):
    tier = m["tier"]
    marks = ct13.materials(tier)
    if tier < 2:          # (GM3 step 18: the clasps and the buckle below rare are plain iron, the clothing's fittings: it has no plates)
        marks["bolt"] = m["weave_part"].m("metal" if tier == 0 else "metal.edge")
    look = dict(buckle=marks["bolt"], skirt=False, tall_boots=True)      # (Q221, Q223: the women in trousers and the tall boots, no skirt)
    gold = "ct.gold-thread"

    def skirt_extra(im, m, kind_, name, at, a0, a1, off, top, hem):
        if tier < 1:
            return
        amp, half, step, lift = (0.0075, 0.0030, 0.0150, 0.026) if kind_ == "garb" else (0.0115, 0.0042, 0.0230, 0.036)
        z0 = hem + 0.027 + lift * 0.5
        for z in (z0, z0 + lift)[: 1 if tier < 3 else 2]:
            zigzag(im, lambda a, v, z=z: C.on_surface(at, z + v, a, off + 0.0012)[0], a0 + 0.4, a1 - 0.4, step, amp, half, gold)
    look["skirt_extra"] = skirt_extra

    def sleeve_extra(im, m, ring):
        if tier < 1:
            return
        # round the cuff, above its band
        length = 0.46
        base = 1.0 - (0.030 + 0.048 if kind != "coat" else 0.118)
        amp, half = (0.0085, 0.0034) if kind != "coat" else (0.0060, 0.0026)

        def on(u, v):
            r = ring(base - v / length, 0.0013)
            f = (u % 1.0) * len(r)
            k = int(f) % len(r)
            return r[k].lerp(r[(k + 1) % len(r)], f - int(f))
        zigzag(im, on, 0.0, 0.99999, 0.0170 if kind != "coat" else 0.0115, amp, half, gold)
    look["sleeve_extra"] = sleeve_extra

    def over(ctx, m, made):
        MANTLE[0] = Mantle(made, kind)
        MANTLE[0].tuck(made, kind)
        look["ground"] = MANTLE[0].radius, MANTLE[0].cy
        look["push"] = MANTLE[0].push
        return [cape(m, marks, tier), clasps(m, marks, tier, next(p["im"] for p in made if p.get("im") and p["im"].name == f"cl.{kind}-body"))]
    look["over"] = over

    def extras(ctx, m, geo):
        return [imcl13.collar(ctx, m, kind)]
    look["extras"] = extras
    return look


TYPES = {k: (lambda ctx, tier, k=k: C.build(k, tier, ctx, MAKER, look_of)) for k in ("robe", "coat", "garb")}


def outfit(kind, tier, ctx):
    out = []
    for one in kind.split("+"):
        out += TYPES[one](ctx, tier)
    return out
