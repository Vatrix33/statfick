# What the castle city's rooms are built of (GM6 step C2): walls with arched openings, dressed stone in courses, the stones round an arch,
# pillars, stained glass. An opening is (x0, z0, x1, where its head springs, how high the head rises): risen by half its width the head is
# round, higher it comes to a point.
import math

from mathutils import Vector

from kit import Shape, Y, block, lathe, place, rounded, stone, sweep, tube
from tones import M, add


def _arc(hole):
    """(half the width, the radius of the head's two arcs)."""
    r, rise = (hole[2] - hole[0]) / 2, hole[4]
    return r, (r * r + rise * rise) / (2 * r)


def head(hole, more=0.0, seg=26):
    """The head's points from the left spring over the top to the right one, `more` outside the opening."""
    x0, _, x1, spring, _ = hole
    r, big = _arc(hole)
    c = (x0 + x1) / 2
    last = math.acos(max(-1.0, min(1.0, (big - r) / (big + more))))
    half = [(x0 + big - (big + more) * math.cos(last * k / (seg // 2)), spring + (big + more) * math.sin(last * k / (seg // 2))) for k in
        range(seg // 2 + 1)]
    return half + [(2 * c - x, z) for x, z in half[-2::-1]]


def width(hole, z, more=0.0):
    """The opening's (left, right) at a height, or None where it is not open."""
    x0, z0, x1, spring, rise = hole
    if z < z0 - more or z > spring + rise + more:
        return None
    if z <= spring:
        return x0 - more, x1 + more
    _, big = _arc(hole)
    under = (big + more) ** 2 - (z - spring) ** 2
    left = x0 + big - math.sqrt(max(under, 0.0))
    c = (x0 + x1) / 2
    return (left, 2 * c - left) if left < c else None


def wall(room, name, at, rect, hole, mat, deep):
    """A wall over `rect` with one arched opening, and the opening's reveal, `deep`."""
    s = Shape(name)
    x0, z0, x1, z1 = rect
    a, low, b, spring, _ = hole
    over = head(hole)
    s.part(0.0)
    quad = lambda *corners: s.face(s.add([at(x, z, 0) for x, z in corners]), mat)                                                      # noqa: E731
    steps = lambda p, q: [p + (q - p) * i / max(1, round((q - p) / 0.55)) for i in range(max(1, round((q - p) / 0.55)) + 1)]              # noqa: E731
    for p, q in ((x0, a), (b, x1)):
        if q - p > 1e-4:
            for u, v in zip(steps(p, q), steps(p, q)[1:]):
                quad((u, z0), (v, z0), (v, z1), (u, z1))
    if low > z0:
        for u, v in zip(steps(a, b), steps(a, b)[1:]):                   # in steps as well: a round wall's chord would cover its stones
            quad((u, z0), (v, z0), (v, low), (u, low))
    for (u, zu), (v, zv) in zip(over, over[1:]):
        quad((u, zu), (v, zv), (v, z1), (u, z1))
    line = [(a, low)] + over + [(b, low)]
    for (u, zu), (v, zv) in zip(line, line[1:] + line[:1]):
        s.part(-0.03, smooth=False, line=False)
        s.face(s.add([at(u, zu, 0), at(v, zv, 0), at(v, zv, -deep), at(u, zu, -deep)]), mat)
    return room.put(s)


def ashlar(room, name, at, rect, holes, mat, long_=0.62, high=0.30, depth=0.012, seed=0, tuck=0.10, vary=0.12):
    """Dressed stones in courses over a wall, cut off beside its openings (`tuck`: how far they run under the stones round one)."""
    s = Shape(name, seed)
    x0, z0, x1, z1 = rect
    rows = max(1, round((z1 - z0) / high))
    high = (z1 - z0) / rows
    for r in range(rows):
        z = z0 + r * high
        runs = [(x0, x1)]
        for hole in holes:
            cuts = [width(hole, z + high * k, tuck) for k in (0.02, 0.25, 0.5, 0.75, 0.98) if z + high * k > hole[1] + 0.02]
            cuts = [c for c in cuts if c]
            if cuts:
                a, b = min(c[0] for c in cuts), max(c[1] for c in cuts)
                runs = [p for u, v in runs for p in ((u, min(v, a)), (max(u, b), v)) if p[1] - p[0] > 0.02]
        for u, v in runs:
            x = x0 - (long_ * (0.5 if r % 2 else 0) + s.rng.uniform(0, 0.12))
            while x < v:
                wide = long_ * s.rng.uniform(0.82, 1.2)
                a, b = max(x, u), min(x + wide, v)
                if b - a > 0.05:
                    q = 0.006
                    stone(s, rounded([(a + q, z + q), (b - q, z + q), (b - q, z + high - q), (a + q, z + high - q)], 0.0, 0.012, 1), at,
                        depth * s.rng.uniform(0.7, 1.3), mat, vary=vary, bulge=0.0, tilt=0.002)
                x += wide
    return room.put(s)


def surround(room, name, at, hole, mat, wide=0.20, depth=0.050, seed=0, count=13, sill=None, key=1.25):
    """Dressed stones round an opening: the jambs' long and short, the head's wedges, a keystone."""
    s = Shape(name, seed)
    x0, z0, x1, spring, _ = hole
    n = max(1, round((spring - z0) / 0.26))
    for side, edge in ((-1, x0), (1, x1)):
        for i in range(n):
            a, b = z0 + (spring - z0) * i / n, z0 + (spring - z0) * (i + 1) / n
            w = wide * (1.30 if i % 2 else 0.95)
            u, v = sorted((edge, edge + side * w))
            stone(s, rounded([(u + 0.004, a + 0.004), (v - 0.004, a + 0.004), (v - 0.004, b - 0.004), (u + 0.004, b - 0.004)], 0.0, 0.016, 2), at,
                depth, mat, vary=0.08, tilt=0.002)
    fine = 24
    inner, outer, far = (head(hole, more, 2 * ((count * fine) // 2)) for more in (0.0, wide, wide * key))
    total = len(inner) - 1
    for i in range(count):
        top = i == count // 2
        ring = far if top else outer
        a, b = round(total * (i + 0.03) / count), round(total * (i + 0.97) / count)
        middle = (a + b) // 2
        outline = [inner[a], ring[a], ring[middle], ring[b], inner[b], inner[middle]]
        stone(s, rounded(outline, 0.0, 0.012, 2), at, depth * (1.35 if top else 1.0), mat, vary=0.08, tilt=0.002)
    if sill:
        a, b = at(x0 - 0.14, z0 - 0.05, 0.04), at(x1 + 0.14, z0 - 0.05, 0.04)
        c = (a + b) / 2
        block(s, (c.x, c.y + sill / 2 - 0.06, c.z), (abs(b.x - a.x), sill + 0.12, 0.10), mat=mat, bevel=0.014, tint=0.05)
    return room.put(s)


def pillar(room, x, y, radius, high, mat, name="pillar", ribs=()):
    """A round pillar of drums on a moulded foot, a leafy capital, ribs that spring from it: `ribs` the places they rise toward."""
    s = Shape(name, 1)
    at = place(x, y, 0)
    block(s, (x, y, 0.07), (radius * 2.7, radius * 2.7, 0.14), mat=mat, bevel=0.012, tint=-0.02)
    lathe(s, [(radius * 1.28, 0.14), (radius * 1.34, 0.18), (radius * 1.30, 0.23), (radius * 1.12, 0.26), (radius * 1.10, 0.29),
        (radius * 1.18, 0.32),
        (radius * 1.16, 0.36), (radius, 0.40)], at, 40, mat, tint=0.03)
    top, n = high - 0.42, max(2, round((high - 0.82) / 0.46))
    for i in range(n):
        a, b = 0.40 + (top - 0.40) * i / n, 0.40 + (top - 0.40) * (i + 1) / n
        lathe(s, [(radius - 0.008, a), (radius, a + 0.010), (radius, b - 0.010), (radius - 0.008, b)], at, 40, mat, tint=s.r(0.09))
    lathe(s, [(radius, top), (radius * 1.10, top + 0.02), (radius * 1.10, top + 0.05), (radius * 0.98, top + 0.07), (radius * 1.04, top + 0.16),
        (radius * 1.38, top + 0.32), (radius * 1.42, top + 0.33)], at, 40, mat, tint=0.02)
    for ring, (z0, z1, out, count) in enumerate(((top + 0.075, top + 0.21, 0.075, 12), (top + 0.13, top + 0.31, 0.135, 12))):          # its leaves
        for k in range(count):
            a = 2 * math.pi * (k + 0.5 * ring) / count
            c, t = Vector((math.cos(a), math.sin(a), 0)), Vector((-math.sin(a), math.cos(a), 0))
            wide = radius * 0.27
            rows = []
            for j in range(6):
                u = j / 5
                w = wide * math.sin(math.pi * min(1, 0.16 + u * 0.84)) ** 0.7 * (1 - 0.3 * u)
                p = Vector((x, y, z0 + (z1 - z0) * (1 - (1 - u) ** 1.4))) + c * (radius * 1.02 + out * u ** 2.2 + 0.012)
                p.z -= 0.035 * max(0, u - 0.72) / 0.28
                rows.append(s.add([p - t * w, p + c * 0.014, p + t * w]))
            s.part(0.05, smooth=False)
            for p, q in zip(rows, rows[1:]):
                for i in range(2):
                    s.face([p[i], p[i + 1], q[i + 1], q[i]], mat)
    block(s, (x, y, high - 0.045), (radius * 2.95, radius * 2.95, 0.09), mat=mat, bevel=0.014, tint=0.04)
    room.put(s)
    for i, to in enumerate(ribs):
        s = Shape(f"{name}-rib-{i}", i)
        to = Vector(to)
        way = Vector((to.x - x, to.y - y, 0)).normalized()
        base = Vector((x, y, high)) + way * radius * 0.7
        far, rise = Vector((to.x - base.x, to.y - base.y, 0)).length, to.z - high
        line = [base + way * (far * (1 - math.cos(math.pi / 2 * k / 14))) + Vector((0, 0, rise * math.sin(math.pi / 2 * k / 14))) for k in range(15)]
        side = way.cross(Vector((0, 0, 1)))
        s.part(0.0, smooth=False)
        sweep(s, line, side, lambda i: [(-0.085, -0.06), (0.085, -0.06), (0.085, 0.02), (0.035, 0.10), (-0.035, 0.10), (-0.085, 0.02)], mat=mat)
        room.put(s)


SUNNY = Vector((-0.62, -0.42, 0.66)).normalized()


def glass(name, lit, shade):
    """Coloured glass: out of doors as the painter sees it, so that it shines with the sky of its hour."""
    return add(name, lit, shade, figure=0.5)


def pane(s, points, mat):
    """A piece of coloured glass, its points in the room, turned to the sun; whichever way round they are given, it faces the room."""
    points = [Vector(p) for p in points]
    if sum(a.z * b.x - a.x * b.z for a, b in zip(points, points[1:] + points[:1])) > 0:
        points.reverse()
    s.part(0.0, line=False)
    ids = s.add(points)
    for q in ids:
        s.normals[q] = SUNNY
    s.face(ids, mat)


def stained(room, name, hole, y, border, field, badge=None, cell=0.115, band=0.075):
    """A lancet's glass: small lozenges of the `field`'s pale tones in a border of the `border`'s colours, a roundel with a `badge` (outlines
    by material) in the middle; leaded."""
    x0, z0, x1, spring, rise = hole
    c = (x0 + x1) / 2
    s = Shape(name, 3)
    lead = add("lead", "#5b5f6c", "#343747")
    line = [(x0, z0)] + [(x0, z0 + (spring - z0) * k / 6) for k in range(1, 6)] + head(hole, 0.0, 16) + [(x1, z0 + (spring - z0) * k / 6) for k in
        range(5, 0, -1)] + [(x1, z0)]
    cx, cz = c, (z0 + spring + rise) / 2
    inner = []
    small = (x0 + band, z0 + band, x1 - band, spring, rise * (x1 - x0 - 2 * band) / (x1 - x0))
    inner = [(small[0], small[1])] + [(small[0], small[1] + (spring - small[1]) * k / 6) for k in range(1, 6)] + head(small, 0.0, 16) + \
        [(small[2], small[1] + (spring - small[1]) * k / 6) for k in range(5, 0, -1)] + [(small[2], small[1])]
    at = lambda x, z, out=0.0: Vector((x, y - out, z))                                                                                  # noqa: E731
    for i, (a, b, p, q) in enumerate(zip(line, line[1:], inner, inner[1:])):
        pane(s, [at(*a), at(*b), at(*q), at(*p)], border[i % len(border)])
    pane(s, [at(x0, z0), at(x1, z0), at(small[2], small[1]), at(small[0], small[1])], border[1 % len(border)])
    # The field: whole lozenges by turns, laid behind; what runs out of the opening is hidden by the wall, so only those inside are kept.
    r = (x1 - x0) * 0.27
    mid = (cx, z0 + (spring - z0) * 0.62)
    n = 40
    for i in range(-n, n):
        for j in range(-n, n):
            px, pz = cx + (i + j) * cell / 2, z0 + (i - j) * cell * 0.72
            spots = [(px - cell / 2, pz), (px, pz - cell * 0.72), (px + cell / 2, pz), (px, pz + cell * 0.72)]
            kept = []
            for x, z in spots:
                span = width(small, min(max(z, small[1]), small[3] + small[4] - 0.002))
                if span is None:
                    continue
                kept.append((min(max(x, span[0]), span[1]), min(max(z, small[1]), small[3] + small[4])))
            wide_, tall = (max(k[q] for k in kept) - min(k[q] for k in kept) if kept else 0 for q in (0, 1))
            if len(kept) == 4 and wide_ > 0.012 and tall > 0.012 and small[1] - cell < pz < small[3] + small[4] + cell:
                pane(s, [at(x, z, -0.004) for x, z in kept], field[(i * 3 + j * 5) % len(field)])
    ring = lambda q, out: [at(mid[0] + q * math.cos(2 * math.pi * k / 28), mid[1] + q * math.sin(2 * math.pi * k / 28),
        out) for k in range(28)]     # noqa: E731
    if badge:
        a, b = ring(r, 0.006), ring(r * 0.80, 0.006)
        for k in range(28):
            pane(s, [a[k], a[(k + 1) % 28], b[(k + 1) % 28], b[k]], border[(k // 4) % len(border)])
        pane(s, ring(r * 0.80, 0.007), badge[0])
        for outline, mat in badge[1]:
            pane(s, [at(mid[0] + x * r, mid[1] + z * r, 0.010) for x, z in outline], mat)
    room.put(s, shadow=False, ink=False)
    s = Shape(name + "-lead", 1)
    for points in (inner, inner[-1:] + inner[:1]):
        for a, b in zip(points, points[1:]):
            tube(s, [at(*a, 0.012), at(*b, 0.012)], 0.0060, 5, lead, 2, tint=0.0)
    for a, b in zip(line, inner):
        tube(s, [at(*a, 0.012), at(*b, 0.012)], 0.0050, 5, lead, 2, tint=0.0)
    for way in (1, -1):
        for i in range(-24, 48):
            start = cx + cell / 2 + i * cell
            pts = [(start + way * (z - z0) * 0.5 / 0.72, z) for z in (small[1] + (small[3] + small[4] - small[1]) * k / 90 for k in range(91))]
            runs = [[]]
            for p in pts:
                span = width(small, p[1])
                if span and span[0] < p[0] < span[1] and (not badge or math.hypot(p[0] - mid[0], p[1] - mid[1]) > r):
                    runs[-1].append(p)
                elif runs[-1]:
                    runs.append([])
            for kept in runs:
                if len(kept) > 2:
                    tube(s, [at(*kept[0], 0.012), at(*kept[-1], 0.012)], 0.0036, 4, lead, 2, tint=0.0)
    if badge:
        for q in (r, r * 0.80):
            tube(s, ring(q, 0.014) + ring(q, 0.014)[:1], 0.0055, 5, lead, 30, tint=0.0)
    for z in [z0 + (spring - z0) * k / 3 for k in (1, 2, 3)]:              # the irons that hold it
        tube(s, [at(x0, z, 0.03), at(x1, z, 0.03)], 0.0085, 6, M["iron-dark"], 2, tint=0.0)
    room.put(s, ink=False)


def chandelier(room, x, y, z, radius=0.46, candles=8, seed=0, lit=True):
    """A ring of iron on chains with candles all round; returns where its flames are (none when it isn't `lit`)."""
    s, flames = Shape("chandelier", seed), Shape("chandelier-flames", seed)
    iron = M["iron-dark"]
    at = place(x, y, z)
    lathe(s, [(radius - 0.012, -0.028), (radius + 0.012, -0.028), (radius + 0.016, 0.0), (radius + 0.012, 0.028), (radius - 0.012, 0.028),
        (radius - 0.012, -0.028)], at, 48, iron, tint=0.0)
    wax = add("wax", "#f6e9c8", "#c0a498")
    spots = []
    for k in range(candles):
        a = 2 * math.pi * (k + 0.5 * (seed % 2)) / candles
        c = Vector((x + radius * math.cos(a), y + radius * math.sin(a), z))
        d = place(c.x, c.y, c.z)
        lathe(s, [(0.0, 0.026), (0.040, 0.028), (0.048, 0.042), (0.044, 0.044), (0.0, 0.034)], d, 14, iron, tint=0.0)
        high = 0.105 + 0.03 * ((k * 5) % 3) / 2
        lathe(s, [(0.017, 0.032), (0.016, high), (0.0, high + 0.004)], d, 12, wax, tint=0.0)
        for scale, mat in ((1.0, "flame-mid"), (0.55, "flame-in")):
            flames.part(0.0, smooth=True)
            lathe(flames, [(0.0, high), (0.0105 * scale, high + 0.014), (0.012 * scale, high + 0.024),
                (0.006 * scale, high + 0.045 * (0.5 + scale / 2)),
                (0.0, high + 0.062 * (0.5 + scale / 2))], d @ place(0, -0.004 if scale < 1 else 0, 0), 10, M[mat], tint=0.0)
        spots.append(c + Vector((0, 0, high + 0.03)))
    for k in range(4):
        a = 2 * math.pi * (k + 0.25) / 4
        tube(s, [(x + radius * math.cos(a), y + radius * math.sin(a), z), (x + radius * 0.10 * math.cos(a), y + radius * 0.10 * math.sin(a),
            z + 0.55)], 0.008,
            6, iron, 2, tint=0.0)
    tube(s, [(x, y, z + 0.52), (x, y, z + 3.0)], 0.011, 6, iron, 2, tint=0.0)
    lathe(s, [(0.0, -0.10), (0.03, -0.06), (0.05, 0.0), (0.03, 0.05), (0.0, 0.06)], place(x, y, z + 0.52), 14, M.trim, tint=0.0)
    room.put(s)
    if not lit:
        return []
    room.put(flames, shadow=False)
    return spots


def banner(room, at, matrix, wide, high, badge, seed=0, cloth=None):
    """A long banner in the region's cloth, its foot cut to a point, a border and a `badge` (outlines, in shares of the width) of its trim."""
    s = Shape("banner", seed)
    cloth = M.cloth if cloth is None else cloth
    rows, cols = 24, 14
    here = matrix.copy()
    here.translation = Vector(at)

    def spot(u, v, out=0.0):
        """u from -1 to 1 across, v from 0 (top) to 1 (foot)."""
        wave = 0.022 * math.sin(3.1 * u + 1.2 + seed) * v ** 0.8 + 0.010 * math.sin(7 * u + 4 * v + seed)
        return here @ Vector((u * wide / 2, wave - 0.004 - out, -high * v))
    foot = lambda u: 1.0 - 0.16 * abs(u)                                                                                                # noqa: E731
    s.part(0.0, smooth=True)
    grid = [s.add([spot(2 * i / cols - 1, j / rows * foot(2 * i / cols - 1)) for i in range(cols + 1)]) for j in range(rows + 1)]
    for j, (a, b) in enumerate(zip(grid, grid[1:])):
        for i in range(cols):
            edge = i in (0, cols - 1) or j >= rows - 2
            s.face([a[i], b[i], b[i + 1], a[i + 1]], M.trim if edge else cloth)
    for outline in badge:
        s.part(0.0, smooth=False, line=False)
        s.face(s.add([spot(2 * x, 0.42 - z * wide / high, 0.005) for x, z in outline]), M.trim)
    tube(s, [here @ Vector((-wide / 2 - 0.07, 0, 0.012)), here @ Vector((wide / 2 + 0.07, 0, 0.012))], 0.016, 10, M.wood, 2, tint=0.0)
    for side in (-1, 1):
        lathe(s, [(0.0, 0.0), (0.024, 0.012), (0.018, 0.030), (0.0, 0.050)], here @ place(side * (wide / 2 + 0.07), 0, 0.012, roll=90 * side), 12,
            M.trim,
            tint=0.0)
        tube(s, [here @ Vector((side * wide * 0.36, 0, 0.012)), here @ Vector((0, 0.01, 0.16))], 0.005, 5, M.rope, 2, tint=0.0)
    room.put(s)
    return s


def sword_badge(x=0.0, z=0.0, size=1.0, turn=0.0):
    """A sword's outlines for a banner: blade, guard, grip with its pommel, in shares of the banner's width."""
    parts = [[(-0.030, -0.02), (0.030, -0.02), (0.026, -0.40), (0.0, -0.47), (-0.026, -0.40)],
        [(-0.14, 0.02), (0.14, 0.02), (0.13, -0.02), (-0.13, -0.02)],
        [(-0.018, 0.02), (0.018, 0.02), (0.018, 0.13), (0.035, 0.155), (0.0, 0.195), (-0.035, 0.155), (-0.018, 0.13)]]
    a = math.radians(turn)
    return [[(x + size * (u * math.cos(a) - v * math.sin(a)), z + size * (u * math.sin(a) + v * math.cos(a))) for u, v in part] for part in parts]


__all__ = ["head", "width", "wall", "ashlar", "surround", "pillar", "glass", "pane", "stained", "chandelier", "banner", "sword_badge", "Y"]
