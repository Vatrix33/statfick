# What stands out of doors before a room's window or door (GM6 step C2): trees with leaves, timbered houses, garden beds, hives, walls and
# hills. All of it is in materials with `figure` 0.5: the painter gives them the hour's own sun, haze by distance and, by night, someone's
# lit windows (`panes`, gathered here for the room's facts). Heights are the ground's: 0 is the room's floor.
import math

from mathutils import Matrix, Vector

import kit
from kit import Shape, X, Y, Z, block, ellipsoid, lathe, place, spline_path, timber, tube
from tones import M, add

panes = []                                          # the lit windows' middles and half sizes, for facts()


def tones():
    out = dict(figure=0.5)
    return {
        "wall": add("house-wall", "#f3e3c2", "#b9a3a8", kind="plaster", mark="#e4cfa8", mark_shade="#a8929c", strength=0.7, **out),
        "beam": add("house-beam", "#8a5d43", "#533640", **out), "tile": add("house-tile", "#cf7350", "#8a4549", **out),
        "tile-old": add("house-tile-old", "#b9614a", "#793d47", **out), "pane": add("house-pane", "#7fa9bf", "#4d6d92", **out),
        "shutter": add("house-shutter", "#5d8c72", "#38595d", **out), "stone": add("house-stone", "#b9ac9b", "#7b6f7d", **out),
        "door": add("house-door", "#9a5b3c", "#5d3438", **out), "bloom": add("house-bloom", "#e0607a", "#983f66", **out),
        "leaf": M.leaves, "deep": M["leaves-deep"], "light": add("leaves-light", "#acd065", "#62985a", **out),
        "straw": add("house-straw", "#e2bf72", "#a07650", **out), "earth": add("garden-earth", "#9a7355", "#604344", **out),
        "gold": add("house-gold", "#efc35a", "#a97635", **out)}


def crown(s, centre, size, leaves=900, seed=0, mats=None, grain=0.16):
    """A tree's or a bush's leaves: clumps about the centre (`size`: the crown's half measures), each a ball of small leaves that are lit as
    the clump is, so that the crown falls into soft masses of light and shade with a ragged edge."""
    t = tones()
    light, middle, deep = mats or (t["light"], t["leaf"], t["deep"])
    centre, size = Vector(centre), Vector(size)
    rng = s.rng
    clumps = []
    count = 15
    for i in range(count):
        a, up = 2.399 * i + seed, 1 - 2 * (i + 0.5) / count
        flat = math.sqrt(max(0, 1 - up * up))
        d = Vector((flat * math.cos(a), flat * math.sin(a), up))
        clumps.append((d * rng.uniform(0.44, 0.66), rng.uniform(0.40, 0.56)))
    clumps.append((Vector((0, 0, 0)), 0.66))
    small = min(size)
    for d, r in clumps:                                                   # the mass behind the leaves
        c = centre + Vector((d.x * size.x, d.y * size.y, d.z * size.z))
        s.part(0.0, smooth=True, line=False)
        first = len(s.v)
        ellipsoid(s, c, X * r * size.x * 0.90, Y * r * size.y * 0.90, Z * r * size.z * 0.90, deep if d.z < 0.1 else middle, 14, 9)
        for i in range(first, len(s.v)):
            s.normals[i] = ((Vector(s.v[i]) - c).normalized() * 0.7 + d * 0.5 + Z * 0.05).normalized()
    s.part(0.0, smooth=True, line=False)
    for i in range(leaves):
        d, r = clumps[i % len(clumps)]
        c = centre + Vector((d.x * size.x, d.y * size.y, d.z * size.z))
        up = rng.uniform(-1, 1)
        a, flat = rng.uniform(0, 2 * math.pi), math.sqrt(1 - up * up)
        n = Vector((flat * math.cos(a), flat * math.sin(a), up))
        p = c + Vector((n.x * r * size.x, n.y * r * size.y, n.z * r * size.z)) * rng.uniform(0.86, 1.08)
        long_ = small * grain * rng.uniform(0.7, 1.35)
        along = (Vector((rng.uniform(-1, 1), rng.uniform(-0.3, 0.3), rng.uniform(-1, 0.4))) + n * 0.35).normalized()
        face = (n + Vector((0, -0.9, 0.25))).normalized()
        side = along.cross(face)
        if side.length < 0.1:
            continue
        side = side.normalized() * long_ * 0.30
        normal = (n * 0.62 + d * 0.62 + Z * 0.12 + Vector((rng.uniform(-0.14, 0.14), 0, rng.uniform(-0.14, 0.14)))).normalized()
        ids = s.add([p - along * long_ * 0.5, p - side - along * long_ * 0.08, p - side * 0.7 + along * long_ * 0.26, p + along * long_ * 0.5,
            p + side * 0.7 + along * long_ * 0.26, p + side - along * long_ * 0.08])
        for i_ in ids:
            s.normals[i_] = normal
        high = n.z * 0.5 + d.z
        s.face(ids, light if high > 0.45 + rng.uniform(-0.3, 0.3) else deep if high < -0.35 + rng.uniform(-0.3, 0.3) else middle)


def tree(room, base, high=4.6, wide=1.7, seed=0, leaves=1500, mats=None):
    """A broad tree: a trunk with its boughs, the crown over them."""
    base = Vector(base)
    s = Shape("tree-trunk", seed)
    top = base + Vector((0.05, 0, high * 0.62))
    s.part(0.0, smooth=True)
    tube(s, [base, base + Vector((0.10, 0, high * 0.22)), base + Vector((-0.04, 0, high * 0.42)), top], lambda t: high * (0.062 - 0.036 * t), 12,
        M.trunk, 16)
    for dx, dy, at, up in ((-0.62, -0.1, 0.34, 0.62), (0.58, -0.15, 0.40, 0.66), (-0.25, -0.35, 0.46, 0.74), (0.30, 0.2, 0.44, 0.78)):
        a = base + Vector((0, 0, high * at))
        b = base + Vector((dx * wide, dy * wide, high * up))
        tube(s, [a, a.lerp(b, 0.5) + Vector((0, 0, -0.03 * high)), b], lambda t: high * (0.026 - 0.017 * t), 8, M.trunk, 10)
    room.put(s)
    s = Shape("tree-crown", seed)
    crown(s, base + Vector((0, 0, high * 0.74)), (wide, wide * 0.8, high * 0.30), leaves, seed, mats)
    room.put(s)


def bush(room, base, size, seed=0, leaves=420, bloom=None, mats=None):
    """A bush sitting on the ground, with flowers in it if asked."""
    s = Shape("bush", seed)
    base = Vector(base)
    size = Vector(size)
    crown(s, base + Z * size.z * 0.62, size, leaves, seed, mats, 0.24)
    if bloom is not None:
        for i in range(26):
            a, up = 2.399 * i, s.rng.uniform(-0.1, 0.95)
            flat = math.sqrt(1 - up * up)
            c = base + Vector((size.x * 1.03 * flat * math.cos(a), -abs(size.y * 1.03 * flat * math.sin(a)), size.z * (0.62 + 0.98 * up)))
            s.part(vary=0.1, smooth=True, line=False)
            r = min(size) * s.rng.uniform(0.07, 0.11)
            ellipsoid(s, c, X * r, Y * r * 0.5, Z * r, bloom, 8, 5)
    room.put(s)


def window(s, at, right, wide, high, t, shutters=True, flowers=True, up=Z):
    """A house's window on its wall: `at` its middle, `right` along the wall."""
    out = right.cross(up).normalized() * 1.0
    if out.y > 0:
        out = -out
    turn = Matrix((right, -out, up)).transposed()
    s.part(0.0)
    pane = [at + right * (x * wide / 2) + up * (z * high / 2) + out * 0.03 for x, z in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    s.face(s.add(pane), t["pane"])
    panes.append((*(at + out * 0.03), wide / 2 + 0.02, high / 2 + 0.02))
    for x in (-1, 0, 1):
        block(s, at + right * (x * wide / 2) + out * 0.05, (0.07 if x else 0.04, 0.06, high + 0.06), turn, t["beam"], bevel=0.008, vary=0.05)
    for z in (-1, 0.1, 1):
        block(s, at + up * (z * high / 2) + out * 0.05, (wide + 0.06, 0.06, 0.07 if abs(z) == 1 else 0.04), turn, t["beam"], bevel=0.008, vary=0.05)
    if shutters:
        for x in (-1, 1):
            c = at + right * (x * (wide / 2 + wide * 0.26)) + out * 0.045
            block(s, c, (wide * 0.44, 0.05, high), turn, t["shutter"], bevel=0.01, vary=0.05)
            for z in (-0.25, 0.25):
                block(s, c + up * (z * high) + out * 0.03, (wide * 0.30, 0.02, high * 0.36), turn, t["shutter"], bevel=0.008, tint=-0.10)
    if flowers:
        c = at - up * (high / 2 + 0.10) + out * 0.12
        block(s, c, (wide * 1.05, 0.16, 0.15), turn, t["beam"], bevel=0.012, tint=0.05)
        for i in range(17):
            u = i / 16 * 2 - 1
            s.part(vary=0.12, smooth=True, line=False)
            ellipsoid(s, c + right * (u * wide * 0.50) + up * (0.10 + 0.05 * math.sin(5 * i)) + out * (0.05 + 0.04 * (i % 2)), right * 0.075,
                out * 0.05, up * 0.07,
                t["bloom"] if i % 3 != 1 else t["leaf"], 9, 6)


def house(room, base, turn=0.0, wide=5.0, deep=6.0, high=2.7, floors=2, roof=2.6, seed=0, shutters=True, door=0.0, tile="tile", sign=None, jut=0.16,
        flank=False):
    """A timbered house, its gable toward us: a stone foot, storeys that jut a little, posts and braces, a tiled roof, its window boxes.
    `flank`: it stands with its left side toward us, which then has posts and windows too (a house of one floor)."""
    t = tones()
    s = Shape("house", seed)
    m = Matrix.Translation(Vector(base)) @ Matrix.Rotation(math.radians(turn), 4, "Z")
    flat = m.to_3x3()
    right, back = flat @ X, flat @ Y
    at = lambda x, y, z: m @ Vector((x, y, z))                                                                # noqa: E731
    half = wide / 2
    for f in range(floors):
        z0, z1, out = f * high, (f + 1) * high, jut * f
        s.part(0.0)
        a = s.add([at(-half, -out, z0), at(half, -out, z0), at(half, -out, z1), at(-half, -out, z1)])
        s.face(a, t["wall"])
        for side in (-1, 1):
            s.part(-0.03)
            s.face(s.add([at(side * half, -out, z0), at(side * half, deep, z0), at(side * half, deep, z1), at(side * half, -out, z1)]), t["wall"])
        if f:
            s.part(-0.2)
            s.face(s.add([at(-half, -out, z0), at(half, -out, z0), at(half, 0, z0), at(-half, 0, z0)]), t["beam"])
        y = -out - 0.03
        for z in (z0 + 0.09, z1 - 0.09):
            timber(s, at(-half - 0.05, y, z), at(half + 0.05, y, z), 0.12, 0.18, mat=t["beam"], bevel=0.015, wobble=0.012)
        posts = [-half + 0.09, -half * 0.36, half * 0.36, half - 0.09]
        for x in posts:
            timber(s, at(x, y, z0), at(x, y, z1), 0.17, 0.12, up=back, mat=t["beam"], bevel=0.015, wobble=0.010)
        if not (f == 0 and door is not None):
            timber(s, at(-half * 0.98, y, z0 + high * 0.40), at(half * 0.98, y, z0 + high * 0.40), 0.10, 0.12, mat=t["beam"], bevel=0.012,
                wobble=0.01)
        for x0, x1 in ((-half + 0.1, -half * 0.40), (half - 0.1, half * 0.40)):
            timber(s, at(x0, y, z0 + 0.15), at(x1, y, z0 + high * 0.40), 0.12, 0.10, up=back, mat=t["beam"], bevel=0.012, wobble=0.01)
        xs = (-half * 0.68, 0.0, half * 0.68)
        for i, x in enumerate(xs):
            if f == 0 and door is not None and i == 1:
                continue
            window(s, at(x, -out, z0 + high * 0.66), right, wide * (0.17 if i != 1 else 0.20), high * 0.36, t, shutters and i == 1, i == 1 or f == 0)
        if f == 0 and door is not None:
            x = door
            for k in range(4):
                timber(s, at(x - 0.36 + 0.24 * k, -0.06, 0.05), at(x - 0.36 + 0.24 * k, -0.06, 2.05), 0.23, 0.05, up=back, mat=t["door"], bevel=0.01)
            for q in (-0.56, 0.56):
                timber(s, at(x + q, -0.09, 0), at(x + q, -0.09, 2.2), 0.15, 0.12, up=back, mat=t["beam"], bevel=0.015)
            timber(s, at(x - 0.7, -0.10, 2.22), at(x + 0.7, -0.10, 2.22), 0.16, 0.18, mat=t["beam"], bevel=0.015)
    if flank:
        side, y = -half - 0.03, deep / 2
        for z in (0.09, high - 0.09):
            timber(s, at(side, 0, z), at(side, deep, z), 0.12, 0.18, mat=t["beam"], bevel=0.015, wobble=0.012)
        for k in range(5):
            timber(s, at(side, deep * k / 4, 0), at(side, deep * k / 4, high), 0.17, 0.12, up=right, mat=t["beam"], bevel=0.015, wobble=0.010)
        for k in (0.5, 2.5):
            window(s, at(-half, deep * (k + 0.0) / 4, high * 0.60), -back, deep * 0.12, high * 0.40, t, False, True)
    # The gable and the roof over it.
    z0, out = floors * high, jut * (floors - 1)
    s.part(0.0)
    s.face(s.add([at(-half, -out, z0), at(half, -out, z0), at(0, -out, z0 + roof)]), t["wall"])
    y = -out - 0.03
    timber(s, at(0, y, z0), at(0, y, z0 + roof - 0.1), 0.16, 0.12, up=back, mat=t["beam"], bevel=0.015)
    timber(s, at(-half * 0.55, y, z0 + roof * 0.45), at(half * 0.55, y, z0 + roof * 0.45), 0.12, 0.15, mat=t["beam"], bevel=0.015)
    for side in (-1, 1):
        timber(s, at(side * half * 0.78, y, z0 + 0.08), at(side * half * 0.10, y, z0 + roof * 0.42), 0.12, 0.10, up=back, mat=t["beam"], bevel=0.012)
        rows = 9
        for r in range(rows):                                             # courses of tiles, each a little over the one below
            u0, u1 = r / rows, (r + 1.25) / rows
            a = Vector((side * (half + 0.30) * (1 - u0), 0, z0 - 0.22 + (roof + 0.30) * u0))
            b = Vector((side * (half + 0.30) * (1 - min(u1, 1)), 0, z0 - 0.22 + (roof + 0.30) * min(u1, 1)))
            s.part(vary=0.07)
            ids = s.add([at(p.x + side * 0.02, y_, p.z + lift) for p, y_, lift in ((a, -out - 0.42, 0.09), (a, deep, 0.09), (b, deep, 0.05),
                (b, -out - 0.42, 0.05))])
            s.face(ids, t[tile])
            under = s.add([at(p.x, -out - 0.42, p.z - 0.02) for p in (a, b)])
            s.part(-0.05)
            s.face((ids[0], ids[3], under[1], under[0]), t["tile-old"])
        timber(s, at(side * (half + 0.30), -out - 0.40, z0 - 0.26), at(0, -out - 0.40, z0 + roof + 0.02), 0.09, 0.20, up=back, mat=t["beam"],
            bevel=0.015, wobble=0.012)
    block(s, at(half * 0.45, deep * 0.45, z0 + roof * 0.85), (0.75, 0.6, 1.7), flat, t["stone"], bevel=0.03)
    block(s, at(half * 0.45, deep * 0.45, z0 + roof * 0.85 + 0.9), (0.90, 0.75, 0.16), flat, t["stone"], bevel=0.03)
    if sign is not None:                                                  # a sign on its iron, out over the street
        x = half * 0.86
        tube(s, [at(x, -0.05, 2.62), at(x, -0.95, 2.66)], 0.025, 8, t["beam"], 3)
        block(s, at(x, -0.56, 2.22), (0.06, 0.62, 0.56), flat, sign, bevel=0.02, tint=0.0)
        for q in (-0.36, -0.76):
            tube(s, [at(x, q, 2.64), at(x, q, 2.48)], 0.010, 6, t["beam"], 2)
    room.put(s)


def ground(room, rect, mat=None, high=lambda x, y: 0.0, cols=40, rows=30, name="ground"):
    """A sheet of ground over (x0, y0, x1, y1), its rows closer together near the window."""
    s = Shape(name, 1)
    s.part(0.0, smooth=True)
    x0, y0, x1, y1 = rect
    grid = []
    for j in range(rows + 1):
        y = y0 + (y1 - y0) * (j / rows) ** 2.0
        grid.append(s.add([(x0 + (x1 - x0) * i / cols, y, high(x0 + (x1 - x0) * i / cols, y)) for i in range(cols + 1)]))
    for a, b in zip(grid, grid[1:]):
        s.bridge(a, b, M.meadow if mat is None else mat, closed=False)
    room.put(s)


def hills(room, rows, spread=(-0.30, 0.95)):
    """Ranges behind ranges: (its material's name, its distance, its height, how it waves, seed)."""
    for name, y, high, wave, seed in rows:
        s = Shape(f"hill-{seed}", seed)
        s.part(0.04 * (2 - seed), smooth=True)
        p, q = s.rng.uniform(0, 6), s.rng.uniform(0, 6)
        xs = [y * (spread[0] + (spread[1] - spread[0]) * i / 120) for i in range(121)]
        tops = [high * (0.62 + 0.26 * math.sin(wave * x + p) + 0.12 * math.sin(wave * 2.7 * x + q) + 0.03 * math.sin(wave * 9 * x)) for x in xs]
        shares = (0.0, 0.35, 0.65, 0.85, 1.0)
        rings = [s.add([(x, y + k * high * 1.6, t * math.sin(k * math.pi / 2)) for x, t in zip(xs, tops)]) for k in shares]
        for a, b in zip(rings, rings[1:]):
            s.bridge(a, b, M[name], closed=False)
        room.put(s)


def wood(room, line, high=5.0, seed=0, mats=None):
    """A row of far trees as rounded crowns side by side: `line` their (x, y, ground)."""
    s = Shape("wood", seed)
    for i, (x, y, z) in enumerate(line):
        k = s.rng.uniform(0.75, 1.2)
        crown(s, (x, y, z + high * 0.45 * k), (high * 0.42 * k, high * 0.34 * k, high * 0.50 * k), 240, i, mats, 0.24)
    room.put(s)


def fence(room, points, high=1.0, apart=0.17, level=lambda x, y: 0.0, seed=0, gap=None):
    """A picket fence along points (x, y); `gap`: (x0, x1) left open."""
    s = Shape("pickets", seed)
    mat = M.fence
    for (x0, y0), (x1, y1) in zip(points, points[1:]):
        n = max(2, round(math.hypot(x1 - x0, y1 - y0) / apart))
        for i in range(n):
            u = i / n
            x, y = x0 + (x1 - x0) * u, y0 + (y1 - y0) * u
            if gap and gap[0] < x < gap[1]:
                continue
            z = level(x, y)
            timber(s, (x, y, z), (x + s.r(0.012), y, z + high * s.rng.uniform(0.93, 1.0)), 0.085, 0.03, up=Y, mat=mat, bevel=0.02, vary=0.09)
        for h in (0.28, 0.70):
            a, b = Vector((x0, y0 + 0.04, level(x0, y0) + high * h)), Vector((x1, y1 + 0.04, level(x1, y1) + high * h))
            if gap:
                k0, k1 = (gap[0] - x0) / (x1 - x0), (gap[1] - x0) / (x1 - x0)
                for p, q in ((0, k0), (k1, 1)):
                    if q > p:
                        timber(s, a.lerp(b, p), a.lerp(b, q), 0.03, 0.08, mat=mat, bevel=0.01)
            else:
                timber(s, a, b, 0.03, 0.08, mat=mat, bevel=0.01)
    room.put(s)


def hive(room, at, size=0.42, seed=0):
    """A straw bee hive on its stand."""
    t = tones()
    s = Shape("hive", seed)
    m = place(*at)
    for x in (-0.22, 0.22):
        timber(s, m @ Vector((x, 0, 0)), m @ Vector((x, 0, 0.42)), 0.06, 0.06, up=Y, mat=t["beam"])
    block(s, m @ Vector((0, 0, 0.45)), (0.66, 0.5, 0.05), mat=t["beam"], bevel=0.01)
    rows = 8
    for r in range(rows):
        u = r / rows
        k = size * 0.56 * math.cos(u * math.pi / 2) ** 0.62
        z = 0.50 + size * 1.15 * u
        lathe(s, [(k * 0.92, z - 0.032), (k + 0.012, z - 0.012), (k + 0.012, z + 0.018), (k * 0.92, z + 0.040)], m, 22, t["straw"], vary=0.07)
    ellipsoid(s, m @ Vector((0, -size * 0.55, 0.55)), X * 0.055, Y * 0.02, Z * 0.04, t["beam"], 12, 6)
    room.put(s)


def lamp_post(room, at, high=3.0):
    """A street lamp: an iron post, a lantern whose light the night's `panes` show."""
    t = tones()
    s = Shape("lamp-post", 1)
    m = place(*at)
    lathe(s, [(0.13, 0), (0.13, 0.12), (0.06, 0.20), (0.045, 0.5), (0.035, high - 0.5), (0.06, high - 0.46), (0.06, high - 0.42)], m, 14, t["beam"],
        tint=-0.2)
    lathe(s, [(0.10, high - 0.42), (0.16, high)], m, 4, t["pane"], smooth=False, tint=0.3)
    lathe(s, [(0.22, high), (0.05, high + 0.18), (0.02, high + 0.26), (0, high + 0.27)], m, 4, t["beam"], smooth=False, tint=-0.2)
    panes.append((at[0], at[1] - 0.05, at[2] + high - 0.2, 0.17, 0.24))
    room.put(s)


def garden_bed(room, x0, x1, y0, y1, seed=0, kinds=("deep", "light"), high=0.22, z=0.0, bloom=None):
    """A bed of herbs in rows, a board round it."""
    t = tones()
    s = Shape("bed", seed)
    s.part(0.0)
    s.face(s.add([(x0, y0, z + 0.06), (x1, y0, z + 0.06), (x1, y1, z + 0.06), (x0, y1, z + 0.06)]), t["earth"])
    for a, b in (((x0, y0), (x1, y0)), ((x0, y1), (x1, y1)), ((x0, y0), (x0, y1)), ((x1, y0), (x1, y1))):
        timber(s, (*a, z + 0.07), (*b, z + 0.07), 0.05, 0.16, mat=M.fence, bevel=0.01)
    rows = max(2, round((y1 - y0) / 0.42))
    for r in range(rows):
        y = y0 + (y1 - y0) * (r + 0.5) / rows
        mat = t[kinds[r % len(kinds)]]
        n = max(2, round((x1 - x0) / 0.30))
        for i in range(n):
            x = x0 + (x1 - x0) * (i + 0.5) / n
            s.part(vary=0.10, smooth=True, line=False)
            for k in range(9):
                a = 2.399 * k
                tip = Vector((x + 0.17 * math.cos(a), y + 0.12 * math.sin(a), z + 0.08 + high * s.rng.uniform(0.7, 1.2)))
                ids = s.add([Vector((x, y, z + 0.06)), Vector((x + 0.08 * math.cos(a) - 0.035 * math.sin(a), y, z + 0.07 + high * 0.6)), tip,
                    Vector((x + 0.08 * math.cos(a) + 0.035 * math.sin(a), y, z + 0.07 + high * 0.6))])
                for q in ids:
                    s.normals[q] = Vector((0.4 * math.cos(a), -0.45, 0.75)).normalized()
                s.face(ids, mat)
            if bloom is not None and (i + r) % 2 == 0:
                s.part(vary=0.1, smooth=True, line=False)
                ellipsoid(s, (x, y - 0.05, z + 0.12 + high), X * 0.05, Y * 0.03, Z * 0.05, bloom, 8, 5)
    room.put(s)
