# What grows and what lies about, in pieces that several ingredients want (GM6 step C5; README.md here): leaves and petals,
# feathers, rocks, shards, heaps, moss, drops, and marks on balls and in the air. Few triangles each: a thing has some 6,000.
import math
import random

from mathutils import Matrix, Vector

import kit as W
from kit import lerp, star

K = W.K


def bent(points, count):
    """A curve through points in space."""
    return [Vector(p) for p in K.curve_points(points, count)]


class On:
    """The front of a body of flesh, to paint on: from (x, z) seen from the front."""

    def __init__(self, flesh):
        self.flesh = flesh

    def front(self, x, z, lift=0.0):
        p = self.flesh.onto((x, -2.0, z), lift, toward=(0, 1, 0))
        # Past its outline there is nothing to paint on: the nearest of its skin.
        return p if abs(p.y) < 2.0 else self.flesh.onto((x, 0.0, z), lift)


def leaf(im, marks, base, along, up, length, width, mat="leaf", vein="vein", droop=0.6, fold=0.22, teeth=9, bite=0.13, full=0.42):
    """A toothed leaf from its foot `base`, growing `along`, its upper face toward `up`; it bends down toward its tip, its
    halves folded up from the middle rib. `full`: how far along it is widest."""
    base, t = Vector(base), Vector(along).normalized()
    n = (Vector(up) - Vector(up).dot(t) * t).normalized()
    s = t.cross(n)
    steps = teeth * 4
    middle, rows = [], []
    p = base.copy()
    for i in range(steps + 1):
        u = i / steps
        turn = droop * u
        d = t * math.cos(turn) - n * math.sin(turn)
        up_here = n * math.cos(turn) + t * math.sin(turn)
        if i:
            p = p + d * (length / steps)
        x = u ** (math.log(0.5) / math.log(full))          # its widest at `full`
        w = width * math.sin(math.pi * min(max(x, 0.0), 1.0)) ** 0.82
        tooth = 1 - bite * (((u * teeth) % 1.0) if 0.06 < u < 0.97 else 0.5)
        w *= tooth
        middle.append((p.copy(), up_here))
        rows.append([p + s * (w * k) + up_here * (fold * w * abs(k) ** 1.4) for k in (-1, -0.55, 0, 0.55, 1)])
    made = [im.add(row) for row in rows]
    for a, b in zip(made, made[1:]):
        for k in range(4):
            im.face((a[k], a[k + 1], b[k + 1], b[k]), mat)
    # The middle rib and its side veins, painted just over the upper face.
    lift = 0.012

    def strip(points, wide):
        a = marks.add([q + s * wide * (1 - i / len(points)) for i, q in enumerate(points)])
        b = marks.add([q - s * wide * (1 - i / len(points)) for i, q in enumerate(points)])
        for i in range(len(points) - 1):
            marks.face((a[i], a[i + 1], b[i + 1], b[i]), vein)
    strip([q + h * (lift + 0.01) for q, h in middle[1:-3]], width * 0.055)
    for i in range(teeth // 2 + 1, steps - teeth, 5):
        for side in (0, 1):
            root, tip = rows[i][2], rows[min(i + 4, steps)][0 if side == 0 else 4]
            h = middle[i][1]
            a, b = root + h * (lift + 0.004), root.lerp(tip, 0.72) + h * (lift + 0.02)
            q = marks.add([a + t * width * 0.035, a - t * width * 0.035, b])
            marks.face(tuple(q), vein)
    im.faced = marks.faced = True


def blade(im, base, along, up, length, width, mat, droop=0.5, fold=0.2, steps=8, full=0.45, power=0.82, across=(-1, 0, 1), side=0.0, ragged=None):
    """A smooth leaf or petal from its foot `base`, growing `along`, its upper face toward `up`: it bends down by `droop`
    (radians) toward its tip and to its right by `side`; its edges rise by `fold`. `full`: how far along it is widest; `power`:
    how pointed it ends (1 pointed, 0.5 round). `ragged`: its width's share at a share of its length. Its middle line, with its upward side."""
    base, t = Vector(base), Vector(along).normalized()
    n = (Vector(up) - Vector(up).dot(t) * t).normalized()
    s = t.cross(n)
    rows, middle, p = [], [], base.copy()
    for i in range(steps + 1):
        u = i / steps
        d = t * math.cos(droop * u) - n * math.sin(droop * u)
        d = (d * math.cos(side * u) + s * math.sin(side * u)).normalized()
        if i:
            p = p + d * (length / steps)
        here = (n * math.cos(droop * u) + t * math.sin(droop * u)).normalized()
        out = d.cross(here).normalized()
        x = u ** (math.log(0.5) / math.log(full))
        w = width * max(math.sin(math.pi * min(max(x, 0.0), 1.0)), 0.0) ** power
        if ragged:
            w *= ragged(u)
        rows.append(im.add([p + out * (w * k) + here * (fold * w * abs(k) ** 1.4) for k in across]))
        middle.append((p.copy(), here, out, w))
    for a, b in zip(rows, rows[1:]):
        for k in range(len(across) - 1):
            im.face((a[k], a[k + 1], b[k + 1], b[k]), mat)
    im.faced = True
    return middle


def rib(marks, middle, mat, wide=0.02, lift=0.014, to=0.9):
    """The rib painted along a blade's middle line."""
    line = middle[:max(2, round(len(middle) * to))]
    n = len(line) - 1
    a = marks.add([p + h * lift + o * wide * (1 - i / (n + 0.3)) for i, (p, h, o, _) in enumerate(line)])
    b = marks.add([p + h * lift - o * wide * (1 - i / (n + 0.3)) for i, (p, h, o, _) in enumerate(line)])
    for i in range(n):
        marks.face((b[i], a[i], a[i + 1], b[i + 1]), mat)
    marks.faced = True


def feather(im, marks, line, wide, mats, quill, cuts=(), full=0.55, thick=0.045, bend=0.18):
    """A feather along a line facing the viewer: a vane of two sides, each cut in at shares of its length (`cuts`: share, side
    -1 or 1, how deep), in the colours `mats(share)` says; its quill, bare at the foot."""
    n = len(line) - 1
    rows = []
    for i, p in enumerate(line):
        u = i / n
        d = (line[min(i + 1, n)] - line[max(i - 1, 0)]).normalized()
        o = Vector((d.z, 0, -d.x)).normalized()
        v = min(max((u - 0.14) / 0.86, 0.0), 1.0)
        w = wide * math.sin(math.pi * v ** (math.log(0.5) / math.log(full))) ** 0.62 if 0 < v < 1 else 0.0
        row = []
        for s, k in ((-1, 1.0), (-1, 0.5), (1, 0.0), (1, 0.5), (1, 1.0)):
            q = w * k * (0.72 if s < 0 else 1.0)
            for at, which, deep in cuts:
                if which == s and k and abs(u - at) < 0.030:
                    q *= 1 - deep * k * (1 - abs(u - at) / 0.030)
            # The vane's hairs lean toward the tip.
            row.append(p + o * (s * q) + d * (q * 0.42) + Vector((0, bend * q * k, 0)))
        rows.append(im.add(row))
    for i, (a, b) in enumerate(zip(rows, rows[1:])):
        if (i + 1) / n <= 0.14:
            continue
        for k in range(4):
            im.face((a[k], b[k], b[k + 1], a[k + 1]), mats((i + 0.5) / n))
    im.faced = True
    K.tube(quill, [p + Vector((0, -0.02, 0)) for p in line[:-1]], [lerp(thick, 0.008, i / n) for i in range(n)], seg=6, mat="quill")


def stack(im, rings, mats, start=None, end=None):
    """Rings of points bridged one to the next, a colour for each band; `start` and `end` close it."""
    made = [im.add(r) for r in rings]
    for a, b, mat in zip(made, made[1:], mats):
        im.bridge(a, b, mat)
    if start:
        im.cap(list(reversed(made[0])), start)
    if end:
        im.cap(made[-1], end)


def rock(im, centre, size, mat, seed=0, rows=5, seg=9, rough=0.16, base=0.0):
    """A lump of rock with flat faces: `size` its half widths; `base` cuts it off below (a share of its height)."""
    rnd = random.Random(seed)
    c = Vector(centre)
    rings = []
    for i in range(1, rows):
        b = math.pi * i / rows
        shift = rnd.random() * 0.6
        ring = []
        for k in range(seg):
            a = 2 * math.pi * (k + shift + rnd.uniform(-0.2, 0.2)) / seg
            r = 1 + rnd.uniform(-rough, rough)
            ring.append(c + Vector((math.cos(a) * math.sin(b) * size[0] * r, math.sin(a) * math.sin(b) * size[1] * r, max(-math.cos(b), -1 + base) * size[2] * r)))
        rings.append(ring)
    K.loft(im, rings, mat=mat, cap_start=mat)
    top = im.add([c + Vector((rnd.uniform(-0.15, 0.15) * size[0], 0, size[2] * (1 - rough / 2)))])
    last = [top[0] - seg + k for k in range(seg)]
    for k in range(seg):
        im.face((last[k], last[(k + 1) % seg], top[0]), mat)


def shard(im, foot, tip, radius, mat, sides=6, waist=0.68, turn=0.0, flat=1.0, root=0.7, lean=0.0):
    """A pointed crystal or splinter of glass from `foot` to `tip`: widest at `waist`, `flat` its depth over its width."""
    foot, tip = Vector(foot), Vector(tip)
    d = (tip - foot).normalized()
    a = (Vector((0, 1, 0)) - d * d.y)
    a = (a if a.length > 1e-3 else Vector((1, 0, 0))).normalized()
    b = d.cross(a)

    def ring(p, r, slant=0.0):
        return [p + a * math.sin(q) * r * flat + b * math.cos(q) * r + d * slant * math.cos(q) * r for q in (turn + 2 * math.pi * k / sides for k in range(sides))]
    rings = [im.add(ring(foot, radius * root)), im.add(ring(foot.lerp(tip, waist), radius, lean))]
    im.cap(list(reversed(rings[0])), mat)
    im.bridge(rings[0], rings[1], mat)
    im.fan(rings[1], tip, mat)


def heap(im, mat, radius, height, seed=0, seg=26, rows=7, rough=0.07, centre=(0, 0, 0), deep=0.8, peak=0.8):
    """A heap of something fine, poured: its foot wavy, its top a soft peak. Gives the height at (x, y)."""
    rnd = random.Random(seed)
    waves = [(rnd.randint(2, 6), rnd.uniform(0, 6.28), rnd.uniform(0.4, 1.0)) for _ in range(4)]
    cx, cy, cz = centre

    def wavy(a, u):
        return 1 + rough * u * sum(m * math.sin(n * a + f) for n, f, m in waves)

    def high(u):
        return height * (0.5 + 0.5 * math.cos(math.pi * min(u, 1.0))) ** peak
    rings = []
    for i in range(rows, 0, -1):
        u = i / rows
        rings.append([Vector((cx + math.cos(a) * radius * u * wavy(a, u), cy + math.sin(a) * radius * deep * u * wavy(a, u), cz + high(u))) for a in (2 * math.pi * k / seg for k in range(seg))])
    made = [im.add(r) for r in rings]
    im.cap(list(reversed(made[0])), mat)
    for a, b in zip(made, made[1:]):
        im.bridge(a, b, mat)
    im.fan(made[-1], Vector((cx, cy, cz + height)), mat)

    def at(x, y):
        x, y = x - cx, (y - cy) / deep
        return cz + high(math.hypot(x, y) / (radius * wavy(math.atan2(y, x), 0.7)))
    return at


def ball(im, centre, radius, mat, seg=9, rows=4, squash=1.0, matrix=None):
    """A plain small ball of few faces: a tuft of moss, a grain."""
    profile = [(radius * math.sin(math.pi * i / rows) if 0 < i < rows else 0.0, -radius * squash * math.cos(math.pi * i / rows)) for i in range(rows + 1)]
    K.lathe(im, profile, seg=seg, mat=mat, axis_matrix=(matrix or Matrix.Identity(4)) @ K.MOVE(*centre))


def drop(im, tip, radius, long, mat, seg=14, lean=0.0):
    """A hanging or falling drop: its thin end at `tip`, round below. Its ball's centre."""
    rows = 9
    profile = [(0.0, 0.0)]
    for i in range(1, rows):
        u = i / rows
        # Round below, drawn out above.
        a = math.pi * u
        profile.append((radius * math.sin(a) * (0.5 - 0.5 * math.cos(a)) ** 0.35 * (0.35 + 0.65 * u) ** 0.8, -long * (0.5 - 0.5 * math.cos(a))))
    profile.append((0.0, -long))
    K.lathe(im, profile, seg=seg, mat=mat, axis_matrix=Matrix.Translation(Vector(tip)) @ Matrix.Rotation(lean, 4, "Y"))
    return Vector(tip) + Vector((0, 0, -long * 0.66))


def on_ball(marks, centre, radius, points, wide, mat, out=1.015, size=(1, 1, 1), fine=16):
    """A stroke painted on a ball seen from the front: points in degrees (right, up), `wide` in degrees; a single point is a spot."""
    if len(points) == 1:
        loop = W.disc(points[0][0], points[0][1], wide, 12)
    else:
        line = K.curve_points(points, 9)
        loop = K.ribbon_outline(line, [wide / 2 * math.sin(math.pi * min(max(i / 8, 0.08), 0.92)) ** 0.6 for i in range(9)])
    c = Vector(centre)

    def at(a, h):
        a, h = math.radians(a), math.radians(h)
        return c + Vector((math.cos(h) * math.sin(a) * size[0], -math.cos(h) * math.cos(a) * size[1], math.sin(h) * size[2])) * radius * out
    found, faces = W.sheet([loop], fine)
    ids = marks.add([at(x, z) for x, z in found])
    for f in faces:
        p, q, r = (marks.v[ids[i]] for i in f)
        marks.face([ids[i] for i in (f if (q - p).cross(r - p).dot(p - c) > 0 else f[::-1])], mat)
    marks.faced = True


def gloss(marks, centre, radius, mat="glint", size=(1, 1, 1), scale=1.0, low=None):
    """The glint of something round and wet: a bent window high on the left and a dot below it; `low` the light gathered on the other side."""
    k = scale
    on_ball(marks, centre, radius, [(-58 * k, 6), (-55 * k, 20), (-47 * k, 31), (-36 * k, 37)], 11, mat, size=size)
    on_ball(marks, centre, radius, [(-58 * k, -10)], 4.5, mat, size=size)
    if low:
        on_ball(marks, centre, radius, [(10, -52), (30, -44), (45, -30), (53, -14)], 8, low, size=size)


def facing(marks, loops, mat, y=0.0, fine=9.0):
    """A flat shape hung in the air, facing the viewer (y: how far back)."""
    points, faces = W.sheet(loops, fine)
    ids = marks.add([Vector((x, y, z)) for x, z in points])
    for f in faces:
        a, b, c = (marks.v[ids[i]] for i in f)
        marks.face([ids[i] for i in (f if (b - a).cross(c - a).y < 0 else f[::-1])], mat)
    marks.faced = True


def lying(marks, loops, mat, height, fine=0.16):
    """A flat shape lying on something seen from above: `height(x, y)`."""
    points, faces = W.sheet(loops, fine)
    ids = marks.add([Vector((x, y, height(x, y))) for x, y in points])
    for f in faces:
        a, b, c = (marks.v[ids[i]] for i in f)
        marks.face([ids[i] for i in (f if (b - a).cross(c - a).z > 0 else f[::-1])], mat)
    marks.faced = True


def zig(points, wide):
    """A bolt of lightning: a line with corners, thin at both ends."""
    n = len(points) - 1
    left, right = [], []
    for i, (x, z) in enumerate(points):
        a, b = points[max(i - 1, 0)], points[min(i + 1, n)]
        d = math.hypot(b[0] - a[0], b[1] - a[1]) or 1
        ox, oz = -(b[1] - a[1]) / d, (b[0] - a[0]) / d
        w = 0.0 if i in (0, n) else wide * (0.75 if i in (1, n - 1) else 1.0)
        left.append((x + ox * w, z + oz * w))
        if w:
            right.append((x - ox * w, z - oz * w))
    return left + right[::-1]


def wisp(marks, points, wide, mat, y=0.0):
    """A curl of smoke or steam in the air."""
    line = K.curve_points(points, 13)
    facing(marks, [K.ribbon_outline(line, [wide * (0.14 + 0.86 * math.sin(math.pi * i / 12) ** 0.8) for i in range(13)])], mat, y)


def sparkle(marks, x, z, r, mat, y=0.0, inner=0.24, turn=math.pi / 2):
    facing(marks, [star(x, z, r, inner=inner, turn=turn)], mat, y)
