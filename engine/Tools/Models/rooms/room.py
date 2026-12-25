# A room being built (GM6 step C1): its shell (walls with their openings, timber frame, ceiling, floor) and the putting of things into it.
# Every room of the shops looks along +y at its back wall; the camera is stage.py's.
import math

from mathutils import Vector

import kit
from kit import Shape, X, Y, Z, rounded, rubble, stone, timber
from tones import M, material


UNINKED = 5000                                     # numbers from here on: things without a line round them (paint.py)


class Room:
    def __init__(self, region):
        self.region = region
        self.count = 0

    def put(self, shape, matrix=None, shadow=True, ink=True):
        """A shape into the room, as an object of its own: the ink runs round it. `shadow` False: it stops no light (a flame, a glass).
        `ink` False: too thin for a line round it (a straw); the painter knows such by their number."""
        used = sorted(set(shape.m))
        shape.m = [used.index(m) for m in shape.m]
        self.count += 1
        obj = shape.build([material(m, self.region) for m in used], self.count + (0 if ink else UNINKED), matrix)
        obj.visible_shadow = shadow
        obj.visible_diffuse = shadow
        return obj

    def backing(self, name, at, rect, holes, mat, deep=0.30, step=0.6):
        """The wall behind stones and lime: its face over (x0, z0, x1, z1) with `holes` left open, and the holes' reveals, `deep`."""
        s = Shape(name)
        x0, z0, x1, z1 = rect
        z0 = -0.12 if z0 == 0 else z0                  # down into the ground: no gap over an uneven floor
        xs = sorted({x0, x1} | {v for h in holes for v in (h[0], h[2]) if x0 < v < x1} | {x0 + step * i for i in range(1,
            int((x1 - x0) / step) + 1) if x0 + step * i < x1})
        zs = sorted({z0, z1} | {v for h in holes for v in (h[1], h[3]) if z0 < v < z1})
        s.part(0.0)
        for a, b in zip(xs, xs[1:]):
            for c, d in zip(zs, zs[1:]):
                mx, mz = (a + b) / 2, (c + d) / 2
                if any(h[0] < mx < h[2] and h[1] < mz < h[3] for h in holes):
                    continue
                s.face(s.add([at(a, c, 0), at(b, c, 0), at(b, d, 0), at(a, d, 0)]), mat)
        for hx0, hz0, hx1, hz1 in holes:
            corners = [(hx0, hz0), (hx1, hz0), (hx1, hz1), (hx0, hz1)]
            for (ax, az), (bx, bz) in zip(corners, corners[1:] + corners[:1]):
                s.part(-0.03)
                s.face(s.add([at(ax, az, 0), at(bx, bz, 0), at(bx, bz, -deep), at(ax, az, -deep)]), mat)
        return self.put(s)

    def stones(self, name, at, rects, mat=None, wide=0.34, tall=0.21, depth=0.035, seed=0):
        s = Shape(name, seed)
        for rect in rects:
            rubble(s, rect, at, wide, tall, depth, mat=M.stone if mat is None else mat)
        return self.put(s)

    def floor(self, x0, y0, x1, y1, mat, step=0.16, swell=0.010, seed=0):
        """A trodden floor: a sheet that is nowhere quite level."""
        s = Shape("floor", seed)
        s.part(0.0, smooth=True)
        nx, ny = int((x1 - x0) / step), int((y1 - y0) / step)
        waves = [(s.rng.uniform(0.6, 2.4), s.rng.uniform(0.6, 2.4), s.rng.uniform(0, 6)) for _ in range(5)]

        def high(x, y):
            return sum(math.sin(a * x + b * y + c) for a, b, c in waves) * swell / 3
        rows = [s.add([(x0 + (x1 - x0) * i / nx, y0 + (y1 - y0) * j / ny, high(x0 + (x1 - x0) * i / nx,
            y0 + (y1 - y0) * j / ny) - swell) for i in range(nx + 1)]) for j in range(ny + 1)]
        for r0, r1 in zip(rows, rows[1:]):
            s.bridge(r0, r1, mat, closed=False)
        return self.put(s)

    def flags(self, rect, keep, seed=0, wide=0.62, deep=0.46):
        """Flagstones sunk in the floor where `keep(x, y)` says so."""
        s = Shape("flags", seed)
        for cell in kit.cells(s.rng, *rect, wide, deep):
            cx, cy = sum(p[0] for p in cell) / len(cell), sum(p[1] for p in cell) / len(cell)
            if keep(cx, cy):
                stone(s, rounded(cell, 0.018, 0.05), lambda x, y, out: Vector((x, y, out - 0.006)), 0.022 * s.rng.uniform(0.7, 1.4), M.flag,
                    vary=0.12, bulge=0.0, tilt=0.002)
        return self.put(s)

    def planks(self, x0, x1, y1, mat, seed=1, wide=(0.17, 0.25), y0=-1.0):
        """A floor of planks that run into the room, their ends staggered, two nails at each end."""
        s = Shape("planks", seed)
        x = x0 - 0.1
        while x < x1 + 0.1:
            w = s.rng.uniform(*wide)
            y = y0 + s.rng.uniform(0, 1.6)
            ends = [y0]
            while y < y1:
                ends.append(y)
                y += s.rng.uniform(1.7, 2.9)
            ends.append(y1 + 0.05)
            for a, b in zip(ends, ends[1:]):
                tint = s.rng.uniform(-0.09, 0.09)
                timber(s, (x + w / 2, a + 0.003, -0.020), (x + w / 2, b - 0.003, -0.020), w - 0.007, 0.04, mat=mat, bevel=0.004, tint=tint,
                    wobble=0.0010, edge=0.05)
                for y_ in (a + 0.045, b - 0.045):
                    for q in (-0.30, 0.30):
                        if 2.4 < y_ < y1 - 0.05:
                            s.part(0.0, line=False)
                            kit.ellipsoid(s, (x + w / 2 + q * w, y_, 0.0005), X * 0.0065, Y * 0.0065, Z * 0.0012, M["iron-dark"], 8, 4)
            x += w
        return self.put(s)

    def joists(self, x0, x1, y0, y1, z, wide=0.13, high=0.17, apart=0.62, seed=0):
        """The ceiling's joists running into the room, boards over them."""
        s = Shape("joists", seed)
        count = round((x1 - x0) / apart)
        for i in range(count + 1):
            x = x0 + (x1 - x0) * i / count + s.r(0.03)
            timber(s, (x, y0, z + high / 2), (x, y1, z + high / 2), wide * s.rng.uniform(0.9, 1.1), high, mat=M.beam, wobble=0.008)
        self.put(s)
        s = Shape("ceiling", seed)
        y = y0
        while y < y1:
            wide_ = s.rng.uniform(0.17, 0.26)
            timber(s, (x0 - 0.3, y + wide_ / 2, z + high + 0.02), (x1 + 0.3, y + wide_ / 2, z + high + 0.02), wide_ - 0.012, 0.03, mat=M.wood,
                bevel=0.004, vary=0.14)
            y += wide_
        self.put(s)

    def dark(self, x0, x1, y0, y1, z1, sides=("near", "left", "right")):
        """The rest of the room behind the eye, plain: it only keeps the daylight out and throws the light about. `sides`: a wall that has
        openings of its own (`backing`) is left out."""
        s = Shape("behind")
        walls = {"near": ((x0, y0, 0), (x1, y0, 0), (x1, y0, z1), (x0, y0, z1)), "left": ((x0, y0, 0), (x0, y1, 0), (x0, y1, z1), (x0, y0, z1)),
                 "right": ((x1, y0, 0), (x1, y1, 0), (x1, y1, z1), (x1, y0, z1))}
        for corners in [walls[side] for side in sides] + [((x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)),
                                                          ((x0, y0, -0.03), (x1, y0, -0.03), (x1, y1, -0.03), (x0, y1, -0.03))]:
            s.part(0.0)
            s.face(s.add([Vector(c) for c in corners]), M.beam)
        return self.put(s)
