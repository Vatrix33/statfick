# What stands out of doors before a room's window or door (GM6 step C2): trees with leaves, timbered houses, garden beds, hives, walls and
# hills. All of it is in materials with `figure` 0.5: the painter gives them the hour's own sun, haze by distance and, by night, someone's
# lit windows (`panes`, gathered here for the room's facts). Heights are the ground's: 0 is the room's floor.
#
# A room asks for a tree, a bush, a wood, a house or ranges of hills; which it gets hangs on the room's region (LAND, at the end): the desert
# has palms, agaves, clay houses with flat roofs and dunes with table hills, the mountains firs and peaks, the dark lands pines and ash with a
# burning mountain. Each takes the place of the green lands' thing one for one, as as many objects, so that whatever comes into the room after
# it keeps its number: then another region's passes can be laid into the green lands' (make.py's `--after`).
import math

from mathutils import Matrix, Vector

import kit
from kit import Shape, X, Y, Z, block, ellipsoid, lathe, place, spline_path, timber, tube
from tones import M, add

panes = []                                          # the lit windows' middles and half sizes, for facts()
LAND = {}                                           # region: {what: the function that makes its own}, filled at the end


def own(room, what):
    """What the room's region puts in the place of the green lands' tree, house ...; None: the same thing in its own colours."""
    return LAND.get(room.region, {}).get(what)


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
    if own(room, "tree"):
        return own(room, "tree")(room, base, high, wide, seed)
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
    if own(room, "bush"):
        return own(room, "bush")(room, base, size, seed, bloom)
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
    if own(room, "house"):
        return own(room, "house")(room, base, turn, wide, deep, high, floors, seed, door, tile, sign, flank)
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


def hills(room, rows, spread=(-0.30, 0.95), cone=(0.33, 0.062)):
    """Ranges behind ranges: (its material's name, its distance, its height, how it waves, seed). `cone`: where the dark lands' burning mountain
    stands and how high it is, both by its distance."""
    if own(room, "hills"):
        return own(room, "hills")(room, rows, spread, cone)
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
    if own(room, "wood"):
        return own(room, "wood")(room, line, high, seed)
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


# ---- What only one region's country has -----------------------------------------------------------------------------------------------
SUNNY = Vector((-0.62, -0.42, 0.66)).normalized()                         # the way to the painter's sun by day (paint.HOURS)


def frond(s, root, out, length, rise, mats, count=13):
    """A palm's leaf: a rib that goes up and out and falls, narrow leaflets hanging from it on both sides."""
    light, middle, deep = mats
    side = Vector((-out.y, out.x, 0)).normalized()
    rib = [root + out * (length * 0.94 * q) + Z * (length * (rise * q - (0.62 + 0.35 * rise) * q * q)) for q in (i / count for i in range(count + 1))]
    s.part(vary=0.07, smooth=True, line=False)
    for i in range(count):
        a, b, q = rib[i], rib[i + 1], (i + 0.5) / count
        along = (b - a).normalized()
        reach = length * 0.40 * math.sin(math.pi * (0.10 + 0.86 * q)) ** 0.75
        for sign in (-1, 1):
            tip = a.lerp(b, 0.5) + side * (sign * reach * 0.80) + along * (reach * 0.62) - Z * (reach * (0.34 + 0.25 * q))
            ids = s.add([a, a.lerp(b, 1.25), tip])
            normal = (Z * 0.78 + out * 0.42 + side * (sign * 0.30)).normalized()
            for k in ids:
                s.normals[k] = normal
            s.face(ids, light if rise > 0.62 and sign * side.x < 0.2 else deep if rise < 0.05 else middle)


def palm_into(s, base, high, wide, fronds=15, count=13, trunk=True, crown_=True):
    """A palm's leaning trunk and its crown of leaves, with dates under it, into a shape."""
    t = tones()
    lean = s.rng.uniform(0.05, 0.11) * high * (-1 if s.rng.random() < 0.5 else 1)
    top = base + Vector((lean, 0, high * 0.80))
    if trunk:
        tube(s, [base, base + Vector((lean * 0.08, 0, high * 0.26)), base + Vector((lean * 0.42, 0, high * 0.54)), top],
            lambda q: high * (0.044 - 0.018 * q) * (1.12 if (q * 17) % 1 > 0.62 else 1.0), 10, M.trunk, 52 if trunk is True else 8, tint=0.0)
    if not crown_:
        return
    for i in range(fronds):
        a, rise = 2.399 * i + s.rng.uniform(-0.2, 0.2), 1.05 - 1.15 * i / (fronds - 1)
        frond(s, top, Vector((math.cos(a), 0.85 * math.sin(a), 0)), wide * s.rng.uniform(0.98, 1.22), rise, (t["light"], t["leaf"], t["deep"]), count)
    for i in range(9 if count > 9 else 0):                                # dates
        a = 2.399 * i
        s.part(vary=0.10, smooth=True, line=False)
        ellipsoid(s, top + Vector((0.13 * wide * math.cos(a), -0.10 * wide, -0.06 * wide - 0.022 * wide * i)), X * 0.05 * wide, Y * 0.05 * wide,
            Z * 0.06 * wide, t["gold"], 8, 5)


def palm(room, base, high=4.6, wide=1.7, seed=0):
    base = Vector(base)
    for name, trunk in (("tree-trunk", True), ("tree-crown", False)):
        s = Shape(name, seed)
        s.rng.seed(f"palm/{seed}")                                        # both shapes lean the same way
        palm_into(s, base, high * 1.12, wide * 0.92, trunk=trunk, crown_=not trunk)
        room.put(s)


def palms(room, line, high=5.0, seed=0):
    """A far grove: every other tree of the green lands' wood is a palm, low scrub between them."""
    t = tones()
    s = Shape("wood", seed)
    for i, (x, y, z) in enumerate(line):
        k = s.rng.uniform(0.75, 1.15)
        if i % 2:
            palm_into(s, Vector((x, y, z)), high * 1.25 * k, high * 0.42 * k, 9, 6, trunk=1)
        crown(s, (x + high * 0.45, y, z + high * 0.10 * k), (high * 0.34 * k, high * 0.25 * k, high * 0.17 * k), 90, i, (t["light"], t["leaf"],
            t["deep"]), 0.30)
    room.put(s)


def agave(room, base, size, seed=0, bloom=None):
    """Thick pointed leaves in a rosette; flowers on low stalks between them if asked."""
    t = tones()
    s = Shape("bush", seed)
    base, size = Vector(base), Vector(size)
    count = 30
    for i in range(count):
        q = i / (count - 1)
        a, up = 2.399 * i, 0.10 + 1.30 * q                                # the outer leaves lie, the inner stand
        out = Vector((math.cos(a) * math.cos(up), math.sin(a) * math.cos(up) * 0.8, math.sin(up)))
        side = Vector((-math.sin(a), math.cos(a) * 0.8, 0)).normalized()
        long_, broad = 1.18 * (1 - 0.25 * q), 0.17 * min(size.x, size.z * 1.4)
        at = lambda k, w: base + Vector((out.x * size.x * long_ * k, out.y * size.y * long_ * k, (out.z * k + 0.16 * k * (1 - k)) * size.z * 1.5)) \
            + side * (w * broad)                                          # noqa: E731
        s.part(vary=0.08, smooth=True)
        rows = [s.add([at(k, -w), at(k, 0) - Z * 0.02, at(k, w)]) for k, w in ((0.0, 0.55), (0.35, 1.0), (0.70, 0.72))]
        tip = s.add([at(1.0, 0)])[0]
        normal = (out * 0.35 + Z * 0.6 + Vector((0, -0.45, 0))).normalized()
        for k in [v for row in rows for v in row] + [tip]:
            s.normals[k] = (normal + side * 0.0).normalized()
        mat = t["light"] if q > 0.55 else t["leaf"] if q > 0.2 else t["deep"]
        for r0, r1 in zip(rows, rows[1:]):
            s.bridge(r0, r1, mat, closed=False)
        for k in (0, 1):
            s.face([rows[2][k], rows[2][k + 1], tip], mat)
    if bloom is not None:
        for i in range(9):
            a = 2.399 * i
            top = base + Vector((0.55 * size.x * math.cos(a), -0.3 * size.y, size.z * s.rng.uniform(1.3, 1.9)))
            tube(s, [base + Z * size.z * 0.4, top], 0.012 + 0.01 * size.z, 5, t["deep"], 2, tint=0.0)
            for k in range(3):
                s.part(vary=0.1, smooth=True, line=False)
                r = 0.085 * size.x + 0.015
                ellipsoid(s, top + Vector((r * (k - 1) * 0.9, -0.02, r * (1.0 if k == 1 else 0.2))), X * r, Y * r * 0.6, Z * r, bloom, 8, 5)
    room.put(s)


def clay_house(room, base, turn=0.0, wide=5.0, deep=6.0, high=2.7, floors=2, seed=0, door=0.0, tile="tile", sign=None, flank=False):
    """A house of clay: thick smooth walls, a flat roof behind a rim, the ends of its beams under it, small deep windows with painted shutters. The
    second floor stands back on a part of the first; some have a dome. `flank`: seen from its left side."""
    t = tones()
    s = Shape("house", seed)
    m = Matrix.Translation(Vector(base)) @ Matrix.Rotation(math.radians(turn), 4, "Z")
    flat = m.to_3x3()
    right, back = flat @ X, flat @ Y
    at = lambda x, y, z: m @ Vector((x, y, z))                                                                # noqa: E731
    half, high = wide / 2, high * 1.12
    lefts = (-half, -half if seed % 2 else -half * 0.10)
    rights = (half, half * 0.25 if seed % 2 else half)
    for f in range(floors):
        x0, x1, y0, y1 = lefts[f], rights[f], (0.0, deep * 0.22)[f], (deep, deep * 0.9)[f]
        z0, z1, c = f * high, (f + 1) * high, (lefts[f] + rights[f]) / 2
        block(s, at(c, (y0 + y1) / 2, (z0 + z1) / 2), (x1 - x0, y1 - y0, high), flat, t["wall"], bevel=0.10, tint=0.0, edge=0.0)
        for x_, y_, w, d in ((c, y0, x1 - x0, 0.30), (c, y1, x1 - x0, 0.30), (x0, (y0 + y1) / 2, 0.30, y1 - y0), (x1, (y0 + y1) / 2, 0.30, y1 - y0)):
            block(s, at(x_, y_, z1 + 0.20), (w + (0.30 if d == 0.30 else 0), d + (0.30 if w == 0.30 else 0), 0.46), flat, t[tile], bevel=0.09,
                tint=0.0, edge=0.05)                                      # the rim of the roof
        n = round((x1 - x0) / 0.75)
        for i in range(n):
            x = x0 + (x1 - x0) * (i + 0.5) / n
            tube(s, [at(x, y0 + 0.1, z1 - 0.30), at(x, y0 - 0.34, z1 - 0.32)], 0.075, 8, t["beam"], 2)
        for i, x in enumerate((x0 + (x1 - x0) * 0.22, x1 - (x1 - x0) * 0.22) if x1 - x0 > 3 else (c,)):
            if f == 0 and door is not None and abs(x - door) < 1.0:
                continue
            window(s, at(x, y0 - 0.02, z0 + high * 0.58), right, wide * 0.13, high * 0.30, t, True, False)
    if door is not None:
        for k in range(4):
            x = door - 0.36 + 0.24 * k
            timber(s, at(x, -0.04, 0.05), at(x, -0.04, 1.95), 0.23, 0.05, up=back, mat=t["door"], bevel=0.01)
        s.part(0.0, line=False)
        turns = [math.pi * k / 10 for k in range(1, 10)]
        arch = [(-0.62, 0.0), (-0.62, 1.95)] + [(-0.62 * math.cos(a), 1.95 + 0.62 * math.sin(a)) for a in turns] + [(0.62, 1.95), (0.62, 0.0)]
        s.face(s.add([at(door + x, -0.015, z) for x, z in arch]), t[tile])
        cloth, pale = M.cloth, t["wall"]                                  # a striped awning on two poles
        for k in range(7):
            u0, u1 = -1.15 + 2.3 * k / 7, -1.15 + 2.3 * (k + 1) / 7
            s.part(0.0, line=False)
            ids = s.add([at(door + u0, -0.03, 2.62), at(door + u1, -0.03, 2.62), at(door + u1, -1.25, 2.22), at(door + u0, -1.25, 2.22)])
            hem = s.add([at(door + u0, -1.25, 2.22), at(door + u1, -1.25, 2.22), at(door + (u0 + u1) / 2, -1.26, 1.98)])
            mat = t["shutter"] if k % 2 == 0 else pale
            s.face(ids, mat)
            s.face(hem, mat)
        for q in (-1.1, 1.1):
            tube(s, [at(door + q, -1.22, 0), at(door + q, -1.22, 2.24)], 0.035, 7, t["beam"], 2)
        del cloth
    if flank:
        for k in range(5):
            y = deep * (k + 0.5) / 5
            tube(s, [at(-half + 0.1, y, high - 0.30), at(-half - 0.34, y, high - 0.32)], 0.075, 8, t["beam"], 2)
        for k in (0.24, 0.72):
            window(s, at(-half - 0.02, deep * k, high * 0.58), -back, deep * 0.12, high * 0.32, t, True, False)
    if seed % 3 == 0 or (floors == 1 and seed == 1):                      # a dome over the back room
        c, r = at(half * 0.30 if seed % 2 else -half * 0.45, deep * 0.62, floors * high if floors == 1 else high), wide * 0.27
        lathe(s, [(r * 1.04, -0.2), (r * 1.04, 0.35)] + [(r * math.cos(math.pi / 2 * k / 8), 0.35 + r * 0.92 * math.sin(math.pi / 2 * k / 8))
            for k in range(8)] + [(0.05, 0.36 + r * 0.93), (0.04, 0.75 + r), (0.0, 0.8 + r)], Matrix.Translation(c), 24, t["wall"], tint=0.06)
    if sign is not None:
        x = half * 0.86
        tube(s, [at(x, -0.05, 2.62), at(x, -0.95, 2.66)], 0.025, 8, t["beam"], 3)
        block(s, at(x, -0.56, 2.22), (0.06, 0.62, 0.56), flat, sign, bevel=0.02, tint=0.0)
    room.put(s)


def fir_into(s, base, high, wide, tiers=9, points=17, trunk=True, crown_=True):
    """A fir: tiers of hanging branches, each a skirt with a ragged hem."""
    t = tones()
    if trunk:
        tube(s, [base, base + Z * high * 0.5, base + Z * high * 0.94], lambda q: high * (0.034 - 0.028 * q), 9, M.trunk, 6, tint=0.0)
    if not crown_:
        return
    for k in range(tiers):
        u = k / (tiers - 1)
        r = wide * (1 - u) ** 0.85 * s.rng.uniform(0.92, 1.06) + 0.10 * wide
        z, h, turn = high * (0.13 + 0.72 * u), high * (0.25 - 0.09 * u), s.rng.uniform(0, 6)
        s.part(vary=0.05, smooth=True)
        rings = []
        for share, up, ragged in ((0.10, 1.0, False), (0.48, 0.50, False), (0.80, 0.20, True), (1.0, 0.0, True)):
            ring = []
            for i in range(points * 2):
                a = turn + math.pi * i / points
                tip = i % 2 == 0
                q = r * share * (s.rng.uniform(0.92, 1.10) if tip else 0.80 if ragged else 0.96)
                ring.append(base + Vector((q * math.cos(a), q * math.sin(a), z + h * up + (0.0 if tip or not ragged else h * 0.13))))
            ids = s.add(ring)
            for i, v in enumerate(ids):
                a = turn + math.pi * i / points
                s.normals[v] = Vector((math.cos(a), math.sin(a), 0.45 + 0.35 * (i % 2 == 0))).normalized()
            rings.append(ids)
        for r0, r1, mat in zip(rings, rings[1:], (t["deep"], t["leaf"], t["light"])):
            s.bridge(r1, r0, mat)


def fir(room, base, high=4.6, wide=1.7, seed=0):
    base = Vector(base)
    for name, trunk in (("tree-trunk", True), ("tree-crown", False)):
        s = Shape(name, seed)
        fir_into(s, base, high * 1.30, wide * 0.80, trunk=trunk, crown_=not trunk)
        room.put(s)


def firs(room, line, high=5.0, seed=0):
    """A far wood of firs: two for each of the green lands' crowns, one behind the other."""
    s = Shape("wood", seed)
    for i, (x, y, z) in enumerate(line):
        for dx, dy in ((0.0, 0.0), (high * 0.42, 3.0)):
            k = s.rng.uniform(0.75, 1.30)
            fir_into(s, Vector((x + dx, y + dy, z)), high * 1.30 * k, high * 0.27 * k, 6, 7)
    room.put(s)


def ridge(x, wave, seed, octaves=5):
    """A mountain range's height at x, 0 to 1: sharp crests, sharper ones on them."""
    total, weight, sum_ = 0.0, 1.0, 0.0
    for i in range(octaves):
        total += weight * (1 - abs(math.sin(wave * x * 2.1 ** i + seed * 1.7 + 2.3 * i)))
        sum_, weight = sum_ + weight, weight * 0.48
    return total / sum_


def range_(s, name, y, tops, xs, high):
    """A soft range from its line of heights."""
    rows = [s.add([(x, y + k * high * 1.6, top * math.sin(k * math.pi / 2)) for x, top in zip(xs, tops)]) for k in (0.0, 0.35, 0.65, 0.85, 1.0)]
    for a, b in zip(rows, rows[1:]):
        s.bridge(a, b, M[name], closed=False)


def crags(s, name, y, tops, xs, high, cap=None, rough=0.16):
    """A broken range from its line of heights, in facets that catch the sun or don't. `cap`: (a material, a height): what lies above that height is
    of it (snow), its lower edge in points."""
    rows, bands = [], []
    if cap:
        lines = [(lambda i, top, k=k: min(top, cap[1]) * k) for k in (0.0, 0.5)]
    else:
        lines = [(lambda i, top, k=k: top * k) for k in (0.0, 0.30, 0.58)]
    if cap:                                                               # the snow line: down in the gullies, up on the ribs
        lines.append(lambda i, top: min(top * 0.93, cap[1] * (0.90 + 0.24 * abs((i * 0.37) % 2 - 1) + 0.10 * math.sin(2.3 * i))))
    lines += [(lambda i, top, k=k, low=lines[-1]: low(i, top) + (top - low(i, top)) * k) for k in (0.45, 1.0)]
    for j, line in enumerate(lines):
        aside, bent = 0.35 * (xs[1] - xs[0]) if j % 2 else 0, rough * high if 0 < j < len(lines) - 1 else 0
        rows.append(s.add([(x + aside, y + top * 1.1 * (line(i, top) / max(top, 1e-6)) + bent * math.sin(2.1 * i + 2.7 * j), line(i, top))
            for i, (x, top) in enumerate(zip(xs, tops))]))
        bands.append(cap[0] if cap and j >= 3 else M[name])
    for j, (a, b) in enumerate(zip(rows, rows[1:])):
        for i in range(len(xs) - 1):
            if (i + j) % 2:
                s.face((a[i], a[i + 1], b[i]), bands[j + 1])
                s.face((a[i + 1], b[i + 1], b[i]), bands[j + 1])
            else:
                s.face((a[i], a[i + 1], b[i + 1]), bands[j + 1])
                s.face((a[i], b[i + 1], b[i]), bands[j + 1])


def dunes(room, rows, spread, cone):
    """Dunes with a sharp crest near by, table hills far off."""
    for name, y, high, wave, seed in rows:
        s = Shape(f"hill-{seed}", seed)
        s.part(0.04 * (2 - seed), smooth=True)
        p = s.rng.uniform(0, 6)
        xs = [y * (spread[0] + (spread[1] - spread[0]) * i / 160) for i in range(161)]
        if name == "far-hill":                                            # tables: steep to both sides, flat on top, at two heights
            tops = []
            for x in xs:
                a, b = math.sin(wave * 1.9 * x + p), math.sin(wave * 4.3 * x + 1.3 * p)
                step = lambda v, e: min(max((v - e) / 0.16 + 0.5, 0), 1)                                      # noqa: E731
                tops.append(high * (0.30 + 0.05 * math.sin(wave * 9 * x) + 0.34 * step(a, 0.25) + 0.22 * step(b, 0.45)))
        else:
            tops = [high * (0.35 + 0.42 * (1 - abs(math.sin(wave * 0.9 * x + p))) ** 1.3 + 0.10 * math.sin(wave * 2.3 * x)) for x in xs]
        range_(s, name, y, tops, xs, high)
        room.put(s)


def peaks(room, rows, spread, cone):
    """Green shoulders near by, bare peaks with snow behind them."""
    for name, y, high, wave, seed in rows:
        s = Shape(f"hill-{seed}", seed)
        far = name == "far-hill"
        add("bare-rock", "#93a3bd", "#6a7aa2", apart=True, figure=0.5)
        s.part(0.04 * (2 - seed), smooth=not far)
        xs = [y * (spread[0] + (spread[1] - spread[0]) * i / 160) for i in range(161)]
        tops = [high * (1.9 * ridge(x, wave * 0.8, seed) ** 1.6 + 0.10 if far else 0.45 + 0.8 * ridge(x, wave * 0.7, seed, 2)) for x in xs]
        if far:
            crags(s, "bare-rock", y, tops, xs, high, (M[name], high * 0.62))
        else:
            range_(s, name, y, tops, xs, high)
        room.put(s)


def ashen(room, rows, spread, cone):
    """Ridges of ash, a burning mountain far off with fire in its crater and down its side, and small fires on the hills that tell by night."""
    # Turned from the sun (`dim`), so that by day it has its shadow tone, a dull red among the ash, and its fire only as the light goes.
    lava, dim = add("lava", "#ff8a3c", "#a8646a", apart=True, figure=0.5, glow=0.85), Vector((0.62, 0.42, -0.66)).normalized()
    for name, y, high, wave, seed in rows:
        s = Shape(f"hill-{seed}", seed)
        far = name == "far-hill"
        s.part(0.04 * (2 - seed), smooth=not far)
        xs = [y * (spread[0] + (spread[1] - spread[0]) * i / 160) for i in range(161)]
        middle, half, peak = cone[0] * y, cone[1] * y * 1.2, cone[1] * y
        tops = []
        for x in xs:
            top = high * (0.30 + 0.75 * ridge(x, wave * 0.8, seed, 4 if far else 2) ** 1.4)
            if far:
                away = abs(x - middle) / half
                slope = peak * max(0.0, (1 - away) / (1 - 0.13)) ** 1.35 if away > 0.13 else peak * (0.90 + 0.10 * (away / 0.13) ** 2)
                top = max(top, slope)
            tops.append(top)
        if far:
            crags(s, name, y, tops, xs, high)
        else:
            range_(s, name, y, tops, xs, high)
        if far:                                                           # its smoke leans with the wind
            smoke = add("plume", "#c9b4b4", "#94767f", apart=True, figure=0.5, glow=0.05)
            for i in range(6):
                s.part(0.03 * (i % 2), line=False, smooth=True)
                at, size = Vector((middle + half * (0.02 + 0.012 * i * i), y + 6.0, peak * (0.98 + 0.085 * i))), half * (0.075 + 0.024 * i)
                ellipsoid(s, at, X * size * 1.15, Y * size, Z * size * 0.80, smoke, 16, 9)
        cold = len(s.v)
        if far:
            across = half / 9
            for path in ([(0.10, 0.94), (0.40, 0.83), (0.15, 0.71), (0.50, 0.58), (0.45, 0.48)], [(-0.80, 0.94), (-1.05, 0.86), (-1.0, 0.80)],
                    [(0.90, 0.94), (1.35, 0.85)]):
                s.part(0.0, line=False)
                rows_ = []
                for i, (x, z) in enumerate(path):
                    w = across * 0.26 * (1 - 0.9 * i / (len(path) - 1))
                    rows_.append(s.add([(middle + across * x + d, y - 3.0, peak * z) for d in (-w, w)]))
                for a, b in zip(rows_, rows_[1:]):
                    s.face((a[0], a[1], b[1], b[0]), lava)
            s.part(0.0, line=False)
            ellipsoid(s, (middle, y - 2.0, peak * 0.915), X * half * 0.130, Y, Z * peak * 0.034, lava, 14, 6)
        for i in range(7):
            x = y * (spread[0] + (spread[1] - spread[0]) * ((0.137 + 0.618 * i + 0.21 * seed) % 1))
            top = tops[min(int((x / y - spread[0]) / (spread[1] - spread[0]) * 160), 160)]
            size = y * 0.0011
            s.part(0.0, line=False)
            ellipsoid(s, (x, y - 1.5, top * s.rng.uniform(0.35, 0.72)), X * size, Y * size, Z * size * 1.3, lava, 8, 5)
        for v in range(cold, len(s.v)):
            s.normals[v] = dim
        room.put(s)


LAND.update({
    "sandstone": {"tree": palm, "wood": palms, "bush": agave, "house": clay_house, "hills": dunes},
    "granite": {"tree": fir, "wood": firs, "hills": peaks},
    "basalt": {"tree": fir, "wood": firs, "hills": ashen},
})
