# The rooms' kit (GM6 step C1): how a wall, a timber, a stone or a rope is made. Everything a room is built of is a `Shape`: the
# anime family's mesh builder (Tools/Models/anime/kit2.py: rings, sweeps, ellipsoids, smooth curves) with what a painted room needs on
# top: every board, stone or brick is a *part* of its own, with its own tint and its own number, so that the painter (paint.py) can
# draw ink between two boards of one wall; and corner coordinates along a board, so that the grain runs the way the tree grew.
#
# Measures are metres; x to the right, y away from the camera, z up.
import math
import os
import random
import sys

import bpy
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.normpath(os.path.join(HERE, "..", "anime")))
import kit2                                                       # noqa: E402
from kit2 import Curve1, ellipsoid, oval, smoothstep, spline_path, sweep   # noqa: E402,F401  (the rooms take them from here)

X, Y, Z = Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1))


class Shape(kit2.MB):
    """A mesh being made of parts. `part(...)` begins one; the faces added after it belong to it."""

    def __init__(self, name, seed=0):
        super().__init__(name)
        self.rng = random.Random(f"{name}/{seed}")
        self.marks = []                       # (its first face, its number, its tint, smooth or not)
        self.corners = {}                     # a face's corners as (along, across) in metres, where the grain needs them
        self.number = 0
        self.normals = {}                     # points that are lit as if they faced another way (a leaf as its whole crown does)

    def part(self, tint=None, smooth=False, vary=0.10, line=True):
        """Begins a part: its tint (how much lighter or darker than its material, drawn within `vary` when not given). `line` False:
        no ink round it inside its thing (a glint, a painted sign, a fold's shadow); the painter knows such by their negative number."""
        self.number += 1
        if tint is None:
            tint = self.rng.uniform(-vary, vary)
        self.marks.append((len(self.f), self.number if line else -self.number, tint, smooth))
        return tint

    def r(self, spread):
        return self.rng.uniform(-spread, spread)

    def face(self, points, mat=0, corners=None):
        """A face over point numbers, with its corners' (along, across) where the grain needs them."""
        if corners:
            self.corners[len(self.f)] = corners
        self.f.append(tuple(points))
        self.m.append(mat)

    def moved(self, matrix, first=0):
        """The points from `first` on put through the matrix (a tool made at the origin, then hung on its nail)."""
        self.v[first:] = [tuple(matrix @ Vector(p)) for p in self.v[first:]]
        return self

    def take(self, other, matrix=None, mats=None):
        """Another shape's parts taken into this one, put through the matrix; `mats`: its materials' numbers here."""
        points, faces = len(self.v), len(self.f)
        self.v.extend(tuple(matrix @ Vector(p)) if matrix else p for p in other.v)
        self.f.extend(tuple(i + points for i in face) for face in other.f)
        self.m.extend(mats[m] if mats else m for m in other.m)
        for index, corners in other.corners.items():
            self.corners[index + faces] = corners
        for first, number, tint, smooth in other.marks or [(0, 0, 0.0, True)]:
            self.number += 1
            self.marks.append((first + faces, -self.number if number < 0 else self.number, tint, smooth))
        turn = matrix.to_3x3() if matrix else None
        for index, normal in other.normals.items():
            self.normals[index + points] = (turn @ normal).normalized() if turn else normal
        return self

    def build(self, materials, index, matrix=None, flags=None):
        """The object in the scene. `index`: its number among the room's objects (ink stands between any two). `flags`: what the
        painter should know of it (see stage.py)."""
        mesh = bpy.data.meshes.new(self.name)
        mesh.from_pydata([tuple(matrix @ Vector(p)) if matrix else tuple(p) for p in self.v], [], self.f)
        for material in materials:
            mesh.materials.append(material)
        mesh.polygons.foreach_set("material_index", self.m)
        numbers, tints, smooth = [], [], []
        marks = self.marks or [(0, 1, 0.0, True)]
        for (first, number, tint, round_), end in zip(marks, [m[0] for m in marks[1:]] + [len(self.f)]):
            count = end - first
            numbers += [float(number)] * count
            tints += [tint] * count
            smooth += [round_] * count
        head = len(self.f) - len(numbers)     # faces made before the first part was begun
        if head:
            numbers, tints, smooth = [0.0] * head + numbers, [0.0] * head + tints, [True] * head + smooth
        mesh.attributes.new("part", "FLOAT", "FACE").data.foreach_set("value", numbers)
        mesh.attributes.new("tint", "FLOAT", "FACE").data.foreach_set("value", tints)
        mesh.polygons.foreach_set("use_smooth", smooth)
        layer = mesh.uv_layers.new(name="grain")
        flat = []
        for face_index, face in enumerate(self.f):
            corners = self.corners.get(face_index)
            for k in range(len(face)):
                flat += corners[k] if corners else (0.0, 0.0)
        layer.data.foreach_set("uv", flat)
        mesh.update()
        if self.normals:                      # none given: the face's own
            turn = matrix.to_3x3() if matrix else None
            mesh.normals_split_custom_set_from_vertices([(0, 0, 0) if n is None else (turn @ n).normalized() if turn else n
                                                         for n in (self.normals.get(i) for i in range(len(self.v)))])
        obj = bpy.data.objects.new(self.name, mesh)
        obj.pass_index = index
        bpy.context.scene.collection.objects.link(obj)
        for name, value in (flags or {}).items():
            setattr(obj, name, value)
        return obj


def axes(a, b, up=Z):
    """Along a line from a to b: the way it runs, its width's and its height's directions."""
    along = (Vector(b) - Vector(a)).normalized()
    if abs(along.dot(up)) > 0.98:
        up = Y if abs(along.dot(Y)) < 0.9 else X
    side = along.cross(up).normalized()
    return along, side, side.cross(along).normalized()


def timber(shape, a, b, width, height, up=Z, mat=0, bevel=0.012, wobble=0.004, rings=None, tint=None, vary=0.10, taper=1.0, end_mat=None,
           edge=0.16):
    """A hewn beam or a board from a to b: `width` across, `height` along `up`, its edges broken by `bevel` (a face of its own, a
    little lighter: worn wood), its line a little off true. `end_mat`: the material of its cut ends."""
    a, b = Vector(a), Vector(b)
    along, side, over = axes(a, b, up)
    length = (b - a).length
    rings = rings or max(2, min(14, int(length / 0.35) + 1))
    tone = shape.part(tint, vary=vary)
    start = shape.rng.uniform(0, 50)
    rows, w, h = [], width / 2, height / 2
    bevel = min(bevel, w * 0.45, h * 0.45)
    for i in range(rings):
        s = i / (rings - 1)
        k = 1 + (taper - 1) * s
        drift = Vector((0, 0, 0)) if i in (0, rings - 1) else side * shape.r(wobble) + over * shape.r(wobble)
        ww, hh, q = w * k * (1 + shape.r(wobble * 2)), h * k * (1 + shape.r(wobble * 2)), bevel
        outline = [(ww - q, -hh), (ww, -hh + q), (ww, hh - q), (ww - q, hh), (-ww + q, hh), (-ww, hh - q), (-ww, -hh + q), (-ww + q, -hh)]
        rows.append(shape.add([a + along * (length * s) + drift + side * u + over * v for u, v in outline]))
    # Flat faces and worn edges alternate round it.
    around = [0.0]
    for (u0, v0), (u1, v1) in zip(outline, outline[1:] + outline[:1]):
        around.append(around[-1] + math.hypot(u1 - u0, v1 - v0))
    for worn in (False, True):
        if worn:
            shape.marks.append((len(shape.f), shape.number, tone + edge, False))
        for i in range(rings - 1):
            t0, t1 = start + length * i / (rings - 1), start + length * (i + 1) / (rings - 1)
            for k in range(8):
                if (k % 2 == 0) != worn:
                    continue
                n = (k + 1) % 8
                shape.face((rows[i][k], rows[i][n], rows[i + 1][n], rows[i + 1][k]), mat,
                           ((t0, around[k]), (t0, around[k + 1]), (t1, around[k + 1]), (t1, around[k])))
    shape.marks.append((len(shape.f), shape.number, tone + 0.06, False))
    ends = mat if end_mat is None else end_mat
    shape.face(rows[0][::-1], ends)
    shape.face(rows[-1], ends)
    return rows


def block(shape, centre, size, turn=None, mat=0, bevel=0.01, jitter=0.0, tint=None, vary=0.10, edge=0.14):
    """A box with broken edges: a crate's side, a dressed stone, an anvil's foot. `turn`: a rotation matrix."""
    turn = turn or Matrix.Identity(3)
    sx, sy, sz = (s / 2 for s in size)
    centre = Vector(centre)
    along = turn @ Vector((1, 0, 0))
    a, b = centre - along * sx, centre + along * sx
    return timber(shape, a, b, size[1], size[2], up=turn @ Vector((0, 0, 1)), mat=mat, bevel=bevel, wobble=jitter, rings=2, tint=tint,
                  vary=vary, edge=edge)


def cells(rng, x0, z0, x1, z1, wide, tall, lean=0.36):
    """A wall's face cut into rough stones: the cells of points set in staggered rows and shaken (Voronoi's, by clipping each cell with
    its neighbours' bisectors). Each a list of (x, z)."""
    rows = max(1, round((z1 - z0) / tall))
    seeds = []
    for r in range(-1, rows + 1):
        z = z0 + (r + 0.5) * (z1 - z0) / rows
        x = x0 - wide * (1.5 if r % 2 else 1.0)
        while x < x1 + wide:
            step = wide * rng.uniform(0.70, 1.45)
            seeds.append((x + step / 2, z + rng.uniform(-lean, lean) * tall * 0.55))
            x += step
    out = []
    for i, (cx, cz) in enumerate(seeds):
        if not (x0 - wide * 0.2 < cx < x1 + wide * 0.2 and z0 - tall * 0.2 < cz < z1 + tall * 0.2):
            continue
        cell = [(x0, z0), (x1, z0), (x1, z1), (x0, z1)]
        for j, (ox, oz) in enumerate(seeds):
            if i == j or abs(ox - cx) > wide * 3 or abs(oz - cz) > tall * 3:
                continue
            # The bisector, heights weighed more than widths, so that the stones lie.
            nx, nz = (ox - cx), (oz - cz) * (wide / tall)
            limit = nx * (cx + ox) / 2 + nz * (cz + oz) / 2
            kept = []
            for (ax, az), (bx, bz) in zip(cell, cell[1:] + cell[:1]):
                da, db = nx * ax + nz * az - limit, nx * bx + nz * bz - limit
                if da <= 0:
                    kept.append((ax, az))
                if da * db < 0:
                    t = da / (da - db)
                    kept.append((ax + (bx - ax) * t, az + (bz - az) * t))
            cell = kept
            if len(cell) < 3:
                break
        if len(cell) >= 3:
            out.append(cell)
    return out


def rounded(polygon, inset, radius, count=3):
    """A cell drawn in by the joint and its corners rounded: the outline of one stone."""
    n = len(polygon)
    area = sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(polygon, polygon[1:] + polygon[:1])) / 2
    if area < 0:
        polygon = polygon[::-1]
    cx, cz = sum(p[0] for p in polygon) / n, sum(p[1] for p in polygon) / n
    points = []
    for x, z in polygon:
        d = math.hypot(x - cx, z - cz)
        k = max(0.0, 1 - inset * 1.25 / max(d, 1e-6))
        points.append((cx + (x - cx) * k, cz + (z - cz) * k))
    out = []
    for i, (x, z) in enumerate(points):
        (px, pz), (qx, qz) = points[i - 1], points[(i + 1) % n]
        dp, dq = math.hypot(px - x, pz - z), math.hypot(qx - x, qz - z)
        rp, rq = min(radius, dp * 0.42) / max(dp, 1e-6), min(radius, dq * 0.42) / max(dq, 1e-6)
        a, b = (x + (px - x) * rp, z + (pz - z) * rp), (x + (qx - x) * rq, z + (qz - z) * rq)
        for k in range(count + 1):
            t = k / count
            u, v, w = (1 - t) ** 2, 2 * t * (1 - t), t * t
            out.append((u * a[0] + v * x + w * b[0], u * a[1] + v * z + w * b[1]))
    return out


def stone(shape, outline, place, depth, mat=0, tint=None, vary=0.16, bulge=0.35, tilt=0.010):
    """One stone of a wall from its outline: `place(x, z, out)` gives the point on the wall, `out` metres before it. Its edge is
    rounded, its face a little proud and never quite flat."""
    shape.part(tint, smooth=True, vary=vary)
    n = len(outline)
    cx, cz = sum(p[0] for p in outline) / n, sum(p[1] for p in outline) / n
    lean_x, lean_z = shape.r(tilt), shape.r(tilt)
    size = max(math.hypot(x - cx, z - cz) for x, z in outline)
    rings = []
    for scale, out in ((1.0, 0.0), (0.985, depth * 0.55), (0.93, depth * 0.86), (0.80, depth), (0.45, depth * (1 + bulge * 0.3))):
        rings.append(shape.add([place(cx + (x - cx) * scale, cz + (z - cz) * scale,
                                      out + (lean_x * (x - cx) + lean_z * (z - cz)) / max(size,
                                          0.02) * (out > 0) + shape.r(depth * 0.05) * (scale < 0.95))
                                for x, z in outline]))
    for r0, r1 in zip(rings, rings[1:]):
        shape.bridge(r0, r1, mat)
    shape.fan(rings[-1], place(cx, cz, depth * (1 + bulge * 0.36)), mat)


def rubble(shape, rect, place, wide=0.34, tall=0.21, depth=0.035, joint=0.011, mat=0, vary=0.16):
    """A panel of rough stones over (x0, z0, x1, z1) of a wall; the joints stay open to the mortar behind."""
    x0, z0, x1, z1 = rect
    for cell in cells(shape.rng, x0, z0, x1, z1, wide, tall):
        stone(shape, rounded(cell, joint * shape.rng.uniform(0.7, 1.4), 0.045), place, depth * shape.rng.uniform(0.6, 1.3), mat, vary=vary)


def bricks(shape, rect, place, length=0.215, height=0.068, joint=0.009, depth=0.02, mat=0, keep=None, vary=0.16):
    """Courses of bricks over (x0, z0, x1, z1). `keep(x0, z0, x1, z1)`: whether a brick stands there (an arch's opening leaves it out)."""
    x0, z0, x1, z1 = rect
    rows = round((z1 - z0) / height)
    height = (z1 - z0) / rows
    for r in range(rows):
        z = z0 + r * height
        x = x0 - (length / 2 if r % 2 else 0)
        while x < x1 - 0.01:
            a, b = max(x, x0), min(x + length * shape.rng.uniform(0.96, 1.04), x1)
            if b - a > 0.03 and (keep is None or keep(a, z, b, z + height)):
                q = joint / 2
                stone(shape, rounded([(a + q, z + q), (b - q, z + q), (b - q, z + height - q), (a + q, z + height - q)], 0.0, 0.008, 1), place,
                      depth * shape.rng.uniform(0.75, 1.2), mat, vary=vary, bulge=0.0, tilt=0.003)
            x += length


def tube(shape, points, radius, seg=10, mat=0, rings=None, tint=None, smooth=True, caps=True, vary=0.08, reference=None, flat=1.0):
    """A rod, a pole or a rope through the points: `radius` a number, or a function of the share of the way."""
    path, share = spline_path([Vector(p) for p in points], rings or max(2,
        len(points) * 5)) if rings or len(points) > 2 else ([Vector(p) for p in points], [0, 1])
    shape.part(tint, smooth=smooth, vary=vary)
    size = radius if callable(radius) else (lambda s: radius)
    sweep(shape, path, reference or axes(path[0], path[-1])[2], lambda i: oval(size(share[i]), size(share[i]) * flat, seg), mat=mat, cap_start=caps,
        cap_end=caps)


def lathe(shape, profile, matrix=None, seg=28, mat=0, tint=None, smooth=True, vary=0.08, closed=False):
    """A turned thing (a barrel's hoop, a jug, a lantern's cap): the profile's (radius, height) round the z axis, put through the matrix."""
    shape.part(tint, smooth=smooth, vary=vary)
    matrix = matrix or Matrix.Identity(4)
    rings = [shape.add([matrix @ Vector((r * math.cos(2 * math.pi * k / seg), r * math.sin(2 * math.pi * k / seg), z)) for k in range(seg)])
             for r, z in profile]
    for r0, r1 in zip(rings, rings[1:]):
        shape.bridge(r0, r1, mat)
    if closed:
        shape.bridge(rings[-1], rings[0], mat)
    else:
        for ring, (r, z), flip in ((rings[0], profile[0], True), (rings[-1], profile[-1], False)):
            if r > 1e-5:
                shape.fan(ring, matrix @ Vector((0, 0, z)), mat, flip=flip)


def loft(shape, outlines, mat=0, tint=None, smooth=False, vary=0.08, caps=True):
    """Outlines of one point count joined in a row (an anvil's body, a blade): lists of points."""
    shape.part(tint, smooth=smooth, vary=vary)
    rings = [shape.add([Vector(p) for p in outline]) for outline in outlines]
    for r0, r1 in zip(rings, rings[1:]):
        shape.bridge(r0, r1, mat)
    if caps:
        shape.face(rings[0][::-1], mat)
        shape.face(rings[-1], mat)
    return rings


def plate(shape, outline, thickness, matrix, mat=0, tint=None, vary=0.08, bevel=0.0, smooth=False, edge=0.12):
    """A flat thing cut from sheet (a shield, a saw, a sign): its outline (x, z), `thickness` along y, the edges drawn in by `bevel`."""
    tone = shape.part(tint, smooth=smooth, vary=vary)
    n = len(outline)
    cx, cz = sum(p[0] for p in outline) / n, sum(p[1] for p in outline) / n
    half = thickness / 2

    def ring(y, inset):
        points = []
        for x, z in outline:
            d = max(math.hypot(x - cx, z - cz), 1e-6)
            points.append(matrix @ Vector((cx + (x - cx) * (1 - inset / d), y, cz + (z - cz) * (1 - inset / d))))
        return shape.add(points)
    rings = [ring(-half, bevel), ring(-half + bevel * 0.7, 0), ring(half - bevel * 0.7, 0), ring(half, bevel)] if bevel else [ring(-half, 0),
        ring(half, 0)]
    shape.face(rings[0][::-1], mat)
    shape.face(rings[-1], mat)
    shape.marks.append((len(shape.f), shape.number, tone + edge, smooth))
    for r0, r1 in zip(rings, rings[1:]):
        shape.bridge(r0, r1, mat)


def chain(shape, a, b, link=0.045, wire=0.0055, mat=0, sag=0.0):
    """A chain from a to b, its links turned by quarters."""
    a, b = Vector(a), Vector(b)
    count = max(2, round((b - a).length / (link * 0.78)))
    along, side, over = axes(a, b)
    for i in range(count):
        s = (i + 0.5) / count
        middle = a.lerp(b, s) - Z * sag * 4 * s * (1 - s)
        across = side if i % 2 else over
        shape.part(0.0, smooth=True)
        normal = along.cross(across)
        ring, seg, tubes = [], 12, 5
        for k in range(seg):
            t = 2 * math.pi * k / seg
            out = along * math.cos(t) * link / 2 + across * math.sin(t) * link * 0.30
            away = out.normalized()
            ring.append(shape.add([middle + out + away * wire * math.cos(2 * math.pi * j / tubes) + normal * wire * math.sin(2 * math.pi * j / tubes)
                                   for j in range(tubes)]))
        for k in range(seg):
            shape.bridge(ring[k], ring[(k + 1) % seg], mat)


def place(x=0.0, y=0.0, z=0.0, turn=0.0, tip=0.0, roll=0.0, size=1.0):
    """A thing's place in the room: moved to (x, y, z), turned about z, tipped about x, rolled about y (degrees), sized."""
    return (Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(turn), 4, "Z") @ Matrix.Rotation(math.radians(tip), 4, "X")
            @ Matrix.Rotation(math.radians(roll), 4, "Y") @ Matrix.Scale(size, 4))
