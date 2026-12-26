# The rooms' animals (GM6 step C2). Their coats are made of tufts: leaf-shaped locks laid the way the hair grows, few and large, as a drawn
# animal's outline breaks where the coat is long (the cheeks, the chest, the haunch, the tail) and stays smooth where it is short.
import math

from mathutils import Matrix, Vector

import kit
from kit import Curve1, Shape, X, Y, Z, ellipsoid, oval, spline_path, sweep, tube
from tones import M, add


def tuft(s, root, way, long_, wide, mat, lift=None, line=False, tint=None, droop=0.25):
    """A lock of the coat: thick at its root, bent down a little, its point free. It is lit as the body it lies on (`lift`: that way)."""
    root, way = Vector(root), Vector(way).normalized()
    lift = Vector(lift).normalized() if lift is not None else (Z - way * way.z).normalized()
    path, share = spline_path([root, root + way * long_ * 0.5 + lift * long_ * 0.05, root + way * long_ - Z * long_ * droop], 9)
    first = len(s.v)
    s.part(tint, vary=0.05, smooth=True, line=line)
    size = Curve1([(0, 0.55), (0.25, 1.0), (0.6, 0.78), (0.88, 0.30), (1, 0.02)])
    sweep(s, path, lift, lambda i: oval(wide * 0.32 * size(share[i]), wide * 0.5 * size(share[i]), 8), mat=mat)
    for i in range(first, len(s.v)):
        s.normals[i] = (lift * 1.0 + (Vector(s.v[i]) - root).normalized() * 0.15).normalized()


def stroke(s, at, way, out, long_, wide, mat):
    """One painted stroke in a coat, from `at` along `way` on a skin that faces `out`: thin, wide, thin again."""
    s.part(0.0, smooth=True, line=False)
    p, way, out = Vector(at), Vector(way).normalized(), Vector(out).normalized()
    side = way.cross(out).normalized()
    path = [p + way * long_ * t + side * 0.012 * math.sin(math.pi * t) for t in (0, 0.2, 0.4, 0.6, 0.8, 1)]
    rows = [s.add([q + side * wide * k, q + out * 0.0015, q - side * wide * k]) for q, k in zip(path, (0.05, 0.7, 1.0, 0.8, 0.4, 0.03))]
    for r0, r1 in zip(rows, rows[1:]):
        s.bridge(r0, r1, mat, closed=False)


def coat(s, rows, mat, seed=0):
    """Rows of tufts: each (from, to, how many, way at the first, way at the last, long, wide, lift)."""
    for a, b, count, way0, way1, long_, wide, lift in rows:
        a, b, way0, way1 = Vector(a), Vector(b), Vector(way0), Vector(way1)
        for i in range(count):
            t = i / max(count - 1, 1)
            tuft(s, a.lerp(b, t) + Vector((s.r(0.006), s.r(0.006), s.r(0.006))), way0.lerp(way1, t) + Vector((s.r(0.12), s.r(0.12), s.r(0.12))),
                long_ * s.rng.uniform(0.8, 1.2), wide * s.rng.uniform(0.85, 1.15), mat, lift)


def eye(s, at, size, toward, iris, dark, light, slit=0.0):
    """An open eye laid on the head: the lid's line, the iris, the pupil (`slit` how narrow), a light in it."""
    toward = Vector(toward).normalized()
    side = toward.cross(Z).normalized()
    up = side.cross(toward)
    for k, (w, h, mat, dx, dz) in enumerate(((1.18, 1.12, dark, 0, 0), (1.0, 0.94, iris, 0, 0), (0.62 * (1 - slit), 0.74, dark, 0, 0.02),
            (0.26, 0.26, light, -0.32, 0.34))):
        s.part(0.0, smooth=True, line=False)
        ellipsoid(s, Vector(at) + toward * (0.0012 * k) + side * (dx * size) + up * (dz * size), side * size * w, up * size * h,
            toward * size * 0.35, mat, 16, 8)


def shepherd(seed=1, asleep=False):
    """A shepherd's dog lying with its head up: black over white and tan, a white blaze and chest, a feathered tail. It lies along x, its head
    to the right, turned a little to the viewer; its paws on z = 0. `asleep`: the same dog with its head down on its paws, its eyes and mouth
    shut, its ears hanging."""
    s = Shape("shepherd", seed)
    black = add("dog-black", "#5f5869", "#3c3654", kind="stone", mark="#686174", mark_shade="#443d5e", strength=0.4)
    white = add("dog-white", "#f7eddc", "#b5a3b2")
    tan = add("dog-tan", "#c98a50", "#7f4d40")
    dark = add("dog-nose", "#2b2230", "#191424", gloss=0.6)
    tongue = add("dog-tongue", "#ea8583", "#ac5262")
    iris, light = add("dog-iris", "#8a5a30", "#5d3a2c"), add("ware-glint", "#ffffff", "#dfeef2")
    # The body from the haunch to the shoulder, then up the neck.
    neck = ((0.20, 0.00, 0.215), (0.265, -0.02, 0.33), (0.29, -0.03, 0.40))
    if asleep:
        neck = ((0.20, 0.01, 0.170), (0.30, -0.01, 0.155), (0.40, -0.035, 0.125))
    path, share = spline_path([Vector(q) for q in ((-0.40, 0.03, 0.12), (-0.33, 0.03, 0.155), (-0.12, 0.05, 0.165), (0.10, 0.03, 0.175)) + neck], 40)
    girth = Curve1([(0, 0.045), (0.07, 0.105), (0.22, 0.135), (0.45, 0.130), (0.62, 0.138), (0.76, 0.120), (0.90, 0.086), (1, 0.074)])
    s.part(0.0, smooth=True)
    sweep(s, path, Z, lambda i: oval(girth(share[i]), girth(share[i]) * 0.92, 30), mat=black)
    s.part(0.0, smooth=True, line=False)
    ellipsoid(s, (-0.27, -0.055, 0.125), X * 0.150, Y * 0.100, Z * 0.125, black, 28, 16)                    # the near haunch
    # The white chest and collar.
    s.part(0.0, smooth=True, line=False)
    if asleep:                                                            # it lies on its chest: a white collar down to the forelegs is seen of it
        ellipsoid(s, (0.255, -0.030, 0.105), X * 0.090, Y * 0.105, Z * 0.090, white, 24, 14)
        coat(s, [((0.345, -0.100, 0.150), (0.215, -0.130, 0.125), 5, (-0.60, -0.20, -0.65), (-0.80, -0.20, -0.50), 0.095, 0.056, (-0.1, -1, 0.4)),
                 ((0.225, -0.135, 0.100), (0.165, -0.135, 0.090), 3, (-0.85, -0.10, -0.40), (-0.90, -0.10, -0.35), 0.085, 0.050,
                    (-0.1, -1, 0.2))], white)
    else:
        ellipsoid(s, (0.265, -0.045, 0.235), X * 0.092, Y * 0.092, Z * 0.130, white, 24, 14)
        coat(s, [((0.235, -0.120, 0.33), (0.345, -0.075, 0.33), 6, (0.05, -0.15, -1), (0.35, -0.05, -1), 0.110, 0.050, (0.3, -1, 0.3)),
                 ((0.225, -0.130, 0.25), (0.350, -0.080, 0.25), 6, (0.05, -0.12, -1), (0.35, -0.05, -1), 0.110, 0.050, (0.3, -1, 0.2)),
                 ((0.235, -0.115, 0.18), (0.335, -0.085, 0.18), 5, (0.10, -0.10, -1), (0.30, -0.05, -1), 0.090, 0.046, (0.3, -1, 0.1))], white)
    # The longer hair: the ruff behind the neck, the fringe under the belly, the trousers of the haunch; on the flank only strokes.
    ruff = ((0.215, -0.060, 0.42), (0.150, -0.085, 0.30), 5, (-0.75, -0.1, -0.70), (-0.75, -0.1, -0.70), 0.100, 0.052, (-0.4, -0.8, 0.4))
    if asleep:
        ruff = ((0.330, -0.095, 0.185), (0.185, -0.130, 0.170), 5, (-0.70, -0.20, -0.60), (-0.85, -0.15, -0.45), 0.100, 0.056, (-0.2, -0.9, 0.5))
    coat(s, [((0.14, -0.105, 0.075), (-0.10, -0.105, 0.070), 8, (-0.55, -0.05, -0.45), (-0.65, -0.05, -0.40), 0.080, 0.040, (0, -1, 0.15)),
             ((-0.33, -0.120, 0.21), (-0.42, -0.060, 0.10), 5, (-0.75, -0.05, -0.65), (-0.85, 0.0, -0.40), 0.085, 0.042, (-0.3, -1, 0.35)),
             ruff], black)
    soft = add("dog-soft", "#7b7386", "#504968")
    for x, z, long_, wide, up in ((0.07, 0.262, 0.125, 0.0060, 1), (-0.03, 0.245, 0.110, 0.0055, 1), (0.02, 0.216, 0.095, 0.0050, 1),
        (0.09, 0.150, 0.105, 0.0065, 0),
            # a few long strokes that follow the hair: light above, dark below
            (0.00, 0.128, 0.095, 0.0060, 0), (-0.235, 0.232, 0.085, 0.0050, 1)):
        y = 0.04 - math.sqrt(max(0.0, 1 - ((z - 0.17) / 0.145) ** 2)) * 0.140 - (0.016 if x < -0.16 else 0.0)
        stroke(s, (x, y - 0.004, z), (-0.94, 0.0, -0.26), (0, -1, 0), long_, wide, soft if up else dark)
    # Forelegs stretched before it, a hind foot, each with toes.
    fore = ((0.24, -0.09, 0.11), (0.38, -0.12, 0.045), (0.56, -0.13, 0.035)), ((0.27, 0.02, 0.11), (0.42, 0.02, 0.045), (0.61, 0.00, 0.035))
    if asleep:                                                            # the chin lies on them
        fore = ((0.22, -0.10, 0.09), (0.38, -0.130, 0.042), (0.60, -0.140, 0.035)), ((0.25, 0.04, 0.10), (0.43, 0.00, 0.042), (0.65, -0.055, 0.035))
    paws = ((fore[0], 0.036), (fore[1], 0.034),
            (((-0.30, -0.13, 0.07), (-0.20, -0.165, 0.038), (-0.07, -0.170, 0.032)), 0.033))
    for i, (leg, r) in enumerate(paws):
        size = Curve1([(0, 1.35), (0.45, 0.92), (0.76, 0.90), (0.90, 1.10), (0.97, 0.80), (1, 0.2)])
        tube(s, leg, lambda t, size=size, r=r: size(t) * r, 16, white if i < 2 else tan, 30, tint=0.0)
        end, way = Vector(leg[2]), (Vector(leg[2]) - Vector(leg[1])).normalized()
        across = Vector((-way.y, way.x, 0))
        for aside in (-0.014, 0.002, 0.017):
            root = end + across * aside - way * 0.004 + Z * 0.004
            tube(s, [root + Z * 0.006, root - way * 0.020 + Z * 0.026], 0.0022, 6, dark, 5, tint=0.0)
    # The tail: a plume round before the haunch, white at its end.
    line, _ = spline_path([Vector(q) for q in ((-0.39, 0.03, 0.12), (-0.52, 0.03, 0.060), (-0.63, -0.04, 0.042), (-0.64, -0.17, 0.042),
        (-0.53, -0.25, 0.050))], 15)
    for i, p in enumerate(line[:-1]):
        way = (line[i + 1] - p).normalized()
        out = Vector((-way.y, way.x, 0))
        mat = black if i < 9 else white
        for side in (-0.9, 0.0, 0.9):
            tuft(s, p + out * side * 0.018 + Z * 0.012, way + out * side * 0.45, 0.120, 0.074, mat, Z - Y * 0.5, tint=0.0, droop=0.08)
    # The head: skull, cheeks, muzzle; turned to the viewer's side.
    head = Matrix.Translation((0.315, -0.045, 0.475)) @ Matrix.Rotation(math.radians(-38), 4, "Z") @ Matrix.Rotation(math.radians(4), 4, "Y")
    if asleep:
        head = Matrix.Translation((0.420, -0.050, 0.135)) @ Matrix.Rotation(math.radians(-38), 4, "Z") @ Matrix.Rotation(math.radians(-10), 4, "X")
    h = Shape("head", seed)                                              # made looking along +x
    h.part(0.0, smooth=True)
    ellipsoid(h, (0, 0, 0), X * 0.092, Y * 0.082, Z * 0.080, black, 30, 18)
    h.part(0.0, smooth=True, line=False)
    path, share = spline_path([Vector(q) for q in ((0.015, 0, -0.012), (0.085, 0, -0.022), (0.150, 0, -0.030), (0.186, 0, -0.030))], 22)
    snout = Curve1([(0, 0.070), (0.35, 0.053), (0.75, 0.040), (0.94, 0.033), (1, 0.018)])
    sweep(h, path, Z, lambda i: oval(snout(share[i]) * 0.86, snout(share[i]) * 0.90, 22), mat=white)
    for side in (-1, 1):                                                  # tan cheeks and brows
        h.part(0.0, smooth=True, line=False)
        ellipsoid(h, (0.034, side * 0.050, -0.030), X * 0.052, Y * 0.036, Z * 0.042, tan, 18, 10)
        h.part(0.0, smooth=True, line=False)
        ellipsoid(h, (0.070, side * 0.030, 0.046), X * 0.014, Y * 0.013, Z * 0.010, tan, 12, 7)
        if asleep:                                                        # shut: only the lashes' line, hanging, close on the skull
            across = Vector((0.60, -side * 0.80, 0))
            line = []
            for k in range(11):
                q = Vector((0.0745, side * 0.0365, 0.0205 - 0.0130 * math.sin(math.pi * k / 10))) + across * 0.0200 * math.cos(math.pi * k / 10)
                line.append(q * (1.02 / math.sqrt((q.x / 0.092) ** 2 + (q.y / 0.082) ** 2 + (q.z / 0.080) ** 2)))
            tube(h, line, 0.0036, 6, dark, 20, tint=0.0)
        else:
            eye(h, (0.0745, side * 0.0365, 0.018), 0.0150, (0.80, side * 0.60, 0.12), iris, dark, light)
        # Ears that stand and tip over; asleep they lie back and hang.
        h.part(0.0, smooth=True)
        ear = (-0.014, 0.046, 0.050), (-0.020, 0.062, 0.096), (-0.006, 0.070, 0.124), (0.020, 0.076, 0.112)
        if asleep:
            ear = (0.000, 0.034, 0.048), (-0.040, 0.066, 0.074), (-0.080, 0.084, 0.066), (-0.118, 0.094, 0.034)
        path, share = spline_path([Vector((x, side * y, z)) for x, y, z in ear], 14)
        ear = Curve1([(0, 0.036), (0.35, 0.034), (0.7, 0.022), (1, 0.003)])
        thin = Vector((0.2, side, 0.55)) if asleep else Vector((1, -0.3, 0.2)) if side < 0 else Vector((0.45, 1, 0.2))
        sweep(h, path, thin, lambda i: oval(0.010, ear(share[i]), 14), mat=black)
        for k in range(4):
            tuft(h, (-0.010 - 0.012 * k, side * 0.066, 0.012 - 0.024 * k), (-0.45, side * 0.55, -0.9), 0.070, 0.036, black if k < 2 else white,
                (0.1, side, 0.2), droop=0.1)
    h.part(0.0, smooth=True, line=False)                                  # the blaze up between the eyes
    path, share = spline_path([Vector((0.110, 0, 0.018)), Vector((0.080, 0, 0.046)), Vector((0.045, 0, 0.0735)), Vector((0.0, 0, 0.083))], 12)
    sweep(h, path, Y, lambda i: oval(0.015 * (1 - 0.85 * share[i]) + 0.001, 0.0045, 10), mat=white)
    h.part(0.0, smooth=True)
    ellipsoid(h, (0.190, 0, -0.012), X * 0.017, Y * 0.021, Z * 0.015, dark, 16, 9)
    for side in (-1, 1):                                                  # the mouth's line, a little open
        tube(h, [(0.176, side * 0.010, -0.044), (0.140, side * 0.030, -0.056), (0.092, side * 0.043, -0.048)], 0.0024, 6, dark, 10, tint=0.0)
    if not asleep:
        h.part(0.0, smooth=True)
        path, share = spline_path([Vector((0.130, 0, -0.058)), Vector((0.166, 0, -0.074)), Vector((0.178, 0, -0.102))], 10)
        sweep(h, path, X, lambda i: oval(0.017 * (1 - 0.35 * share[i] ** 3), 0.004, 12), mat=tongue)
    s.take(h, head)
    return s


def cat(seed=1):
    """A black cat sitting, its tail hung round its feet, its head put forward and a little down to a hand at the left. Its foot at z = 0, its
    side to the viewer, 0.33 m high."""
    s = Shape("cat", seed)
    black = add("cat-black", "#4a4354", "#272236", kind="stone", mark="#544d60", mark_shade="#2e2940", strength=0.4)
    soft = add("cat-light", "#6a6276", "#3b344c")
    dark = add("cat-dark", "#1f1a28", "#15111f")
    iris, light, pink = add("cat-iris", "#f2c53d", "#b98429", glow=0.25), add("ware-glint", "#ffffff", "#dfeef2"), add("cat-pink", "#e9a0a0",
        "#a8606e")
    path, share = spline_path([Vector(q) for q in ((0.085, 0, 0.035), (0.070, 0, 0.085), (0.030, 0, 0.150), (-0.020, 0, 0.205), (-0.048, 0, 0.240))],
        26)
    girth = Curve1([(0, 0.055), (0.16, 0.078), (0.42, 0.074), (0.70, 0.056), (0.90, 0.042), (1, 0.036)])
    s.part(0.0, smooth=True)
    sweep(s, path, Y, lambda i: oval(girth(share[i]) * 0.88, girth(share[i]), 26), mat=black)
    s.part(0.0, smooth=True, line=False)
    ellipsoid(s, (0.070, -0.040, 0.062), X * 0.072, Y * 0.042, Z * 0.062, black, 24, 14)                    # the haunch, drawn by its own line
    tube(s, [(0.012, -0.079, 0.030), (0.010, -0.080, 0.070), (0.045, -0.083, 0.112), (0.095, -0.076, 0.110)], 0.0014, 6, dark, 16, tint=0.0)
    for y in (-0.026, 0.024):                                            # the straight forelegs, a paw each
        tube(s, [(-0.030, y, 0.150), (-0.040, y, 0.075), (-0.044, y, 0.018)], lambda t: 0.021 - 0.006 * t, 14, black, 14, tint=0.0)
        s.part(0.0, smooth=True)
        ellipsoid(s, (-0.054, y, 0.013), X * 0.024, Y * 0.016, Z * 0.013, black, 14, 8)
    s.part(0.0, smooth=True)
    ellipsoid(s, (0.030, -0.066, 0.012), X * 0.040, Y * 0.018, Z * 0.013, black, 14, 8)
    # The tail hangs over the edge.
    tube(s, [(0.130, 0.00, 0.030), (0.175, -0.045, 0.016), (0.165, -0.115, 0.012), (0.150, -0.145, -0.040), (0.160, -0.147, -0.110),
        (0.200, -0.146, -0.135)],
        lambda t: 0.0155 - 0.004 * t, 14, black, 40, tint=0.0)
    coat(s, [((-0.062, -0.030, 0.215), (-0.040, -0.045, 0.150), 4, (-0.2, -0.3, -1), (-0.2, -0.2, -1), 0.045, 0.022, (-0.6, -0.8, 0.1))], black)
    head = Matrix.Translation((-0.075, -0.004, 0.272)) @ Matrix.Rotation(math.radians(38), 4, "Z") @ Matrix.Rotation(math.radians(6), 4, "Y")
    h = Shape("cat-head", seed)                                          # made looking along -x, so that its face turns to us
    h.part(0.0, smooth=True)
    ellipsoid(h, (0, 0, 0), X * 0.050, Y * 0.056, Z * 0.047, black, 26, 16)
    for side in (-1, 1):
        h.part(0.0, smooth=True, line=False)
        ellipsoid(h, (-0.040, side * 0.013, -0.018), X * 0.016, Y * 0.016, Z * 0.012, soft, 14, 8)          # the whiskers' cushions
        eye(h, (-0.0415, side * 0.0235, 0.007), 0.0112, (-0.86, side * 0.46, 0.10), iris, dark, light, 0.35)
        h.part(0.0, smooth=False)
        tip = Vector((0.004, side * 0.049, 0.090))
        base = [Vector((-0.020, side * 0.018, 0.040)), Vector((-0.012, side * 0.052, 0.022)), Vector((0.026, side * 0.050, 0.022)),
            Vector((0.022, side * 0.018, 0.040))]
        ids = h.add(base + [tip])
        for a, b in ((0, 1), (1, 2), (2, 3), (3, 0)):
            h.face((ids[a], ids[b], ids[4]) if side < 0 else (ids[b], ids[a], ids[4]), black)
        h.part(0.0, line=False)
        inner = [p.lerp(sum(base[:2], tip) / 3, 0.28) + Vector((-0.0035, 0, 0.0015)) for p in (base[0], base[1], tip)]
        h.face(h.add(inner), pink)
        for k in range(3):
            tuft(h, (0.002, side * 0.050, -0.012 - 0.011 * k), (-0.1, side * 0.7, -0.6), 0.030, 0.014, black, (0, side, 0.2), droop=0.1)
        for k in (-1, 0, 1):
            tube(h, [(-0.046, side * 0.020, -0.018), (-0.058, side * (0.058 + 0.004 * k), -0.016 + 0.010 * k),
                (-0.048, side * 0.092, -0.022 + 0.018 * k)], 0.0009, 5, light, 8, tint=0.0)
    h.part(0.0, smooth=True, line=False)
    ellipsoid(h, (-0.0535, 0, -0.0085), X * 0.005, Y * 0.0062, Z * 0.0045, pink, 10, 6)
    s.take(h, head)
    return s


def mirrored(shape):
    """The same thing seen in a glass: what looked to the left looks to the right."""
    shape.v = [(-x, y, z) for x, y, z in map(tuple, shape.v)]
    shape.f = [list(f)[::-1] for f in shape.f]
    shape.normals = {i: Vector((-n[0], n[1], n[2])) for i, n in shape.normals.items()}
    return shape


def cat_asleep(seed=2):
    """The same cat, rolled up: a round back, the tail laid about it to the nose, the head on its paws at the left, its eyes shut. Its foot at
    z = 0, 0.40 m wide and 0.16 m high; its face to the viewer."""
    s = Shape("cat", seed)
    black = add("cat-black", "#4a4354", "#272236", kind="stone", mark="#544d60", mark_shade="#2e2940", strength=0.4)
    soft = add("cat-light", "#6a6276", "#3b344c")
    dark = add("cat-dark", "#1f1a28", "#15111f")
    light, pink = add("ware-glint", "#ffffff", "#dfeef2"), add("cat-pink", "#e9a0a0", "#a8606e")
    path, share = spline_path([Vector(q) for q in ((-0.095, 0.020, 0.075), (-0.050, 0.070, 0.082), (0.030, 0.080, 0.082), (0.105, 0.045, 0.080),
        (0.120, -0.020, 0.072), (0.070, -0.060, 0.060))], 40)
    girth = Curve1([(0, 0.045), (0.15, 0.066), (0.40, 0.078), (0.70, 0.082), (0.90, 0.070), (1, 0.045)])
    s.part(0.0, smooth=True)
    sweep(s, path, Z, lambda i: oval(girth(share[i]), girth(share[i]), 28), mat=black)
    s.part(0.0, smooth=True, line=False)
    ellipsoid(s, (0.025, 0.020, 0.068), X * 0.110, Y * 0.085, Z * 0.074, black, 28, 16)
    tube(s, [(0.030, -0.098, 0.020), (0.022, -0.112, 0.058), (0.060, -0.112, 0.098), (0.112, -0.080, 0.108)], 0.0016, 6, dark, 18, tint=0.0)
    # The tail round the front, its tip under the chin.
    tube(s, [(0.165, -0.020, 0.040), (0.160, -0.095, 0.030), (0.085, -0.140, 0.026), (0.000, -0.150, 0.024), (-0.090, -0.142, 0.021),
        (-0.158, -0.105, 0.018)], lambda t: 0.0200 - 0.0065 * t - 0.0095 * max(0.0, t - 0.90) / 0.10, 14, black, 40, tint=0.0)
    for y in (-0.095, -0.060):                                           # the forepaws under its chin
        s.part(0.0, smooth=True)
        ellipsoid(s, (-0.115, y, 0.020), X * 0.046, Y * 0.019, Z * 0.018, black, 16, 8)
    head = Matrix.Translation((-0.098, -0.062, 0.078)) @ Matrix.Rotation(math.radians(58), 4, "Z") @ Matrix.Rotation(math.radians(-10), 4, "Y")
    h = Shape("cat-head", seed)                                          # made looking along -x
    h.part(0.0, smooth=True)
    ellipsoid(h, (0, 0, 0), X * 0.050, Y * 0.056, Z * 0.047, black, 26, 16)
    for side in (-1, 1):
        h.part(0.0, smooth=True, line=False)
        ellipsoid(h, (-0.040, side * 0.013, -0.018), X * 0.016, Y * 0.016, Z * 0.012, soft, 14, 8)
        out = Vector((-0.86, side * 0.46, 0.10)).normalized()           # a shut eye: a light arc, hanging
        across, at = out.cross(Z).normalized(), Vector((-0.0425, side * 0.0235, 0.006))
        tube(h, [at + across * (0.0125 * math.cos(math.pi * k / 8)) - Z * (0.0065 * math.sin(math.pi * k / 8)) + out * 0.0035 for k in range(9)],
            0.0015, 6, soft, 16, tint=0.35)
        h.part(0.0, smooth=False)
        tip = Vector((0.004, side * 0.050, 0.086))
        base = [Vector((-0.020, side * 0.018, 0.040)), Vector((-0.012, side * 0.052, 0.022)), Vector((0.026, side * 0.050, 0.022)),
            Vector((0.022, side * 0.018, 0.040))]
        ids = h.add(base + [tip])
        for a, b in ((0, 1), (1, 2), (2, 3), (3, 0)):
            h.face((ids[a], ids[b], ids[4]) if side < 0 else (ids[b], ids[a], ids[4]), black)
        h.part(0.0, line=False)
        inner = [p.lerp(sum(base[:2], tip) / 3, 0.28) + Vector((-0.0035, 0, 0.0015)) for p in (base[0], base[1], tip)]
        h.face(h.add(inner), pink)
        for k in range(3):
            tuft(h, (0.002, side * 0.050, -0.012 - 0.011 * k), (-0.1, side * 0.7, -0.6), 0.030, 0.014, black, (0, side, 0.2), droop=0.1)
        for k in (-1, 0, 1):
            tube(h, [(-0.046, side * 0.020, -0.018), (-0.058, side * (0.058 + 0.004 * k), -0.018 + 0.008 * k),
                (-0.048, side * 0.088, -0.026 + 0.014 * k)], 0.0009, 5, light, 8, tint=0.0)
    h.part(0.0, smooth=True, line=False)
    ellipsoid(h, (-0.0535, 0, -0.0085), X * 0.005, Y * 0.0062, Z * 0.0045, pink, 10, 6)
    s.take(h, head)
    return s
