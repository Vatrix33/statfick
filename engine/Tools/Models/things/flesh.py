# A body of flesh for the things family: round bones run together into one smooth skin (a smooth union of rounded cones, its
# skin found by surface nets). For what no lathe or loft makes: the carriage's horse.
import math

import numpy as np
from mathutils import Vector


class Flesh:
    """Rounded cones that melt into each other. A bone: from a, with radius ra, to b, with rb; `flat` squeezes it across (y)."""

    def __init__(self, melt=0.10):
        self.melt, self.bones = melt, []

    def bone(self, a, ra, b=None, rb=None, melt=None, flat=1.0):
        self.bones.append((np.array(a, float), float(ra), np.array(b if b is not None else a, float), float(rb if rb is not None else ra), melt or self.melt, flat))
        return self

    def distance(self, p):
        """How far points (n, 3) are from the skin, less than nothing within."""
        d = None
        for a, ra, b, rb, melt, flat in self.bones:
            q = p.copy()
            q[:, 1] = a[1] + (p[:, 1] - a[1]) / flat
            axis = b - a
            axis[1] /= flat
            long = max(float(axis @ axis), 1e-12)
            h = np.clip(((q - a) @ axis) / long, 0.0, 1.0)
            one = np.linalg.norm(q - a - h[:, None] * axis, axis=1) - (ra + (rb - ra) * h)
            if d is None:
                d = one
                continue
            k = np.clip(0.5 + 0.5 * (d - one) / melt, 0.0, 1.0)
            d = d + (one - d) * k - melt * k * (1 - k)
        return d

    def bounds(self):
        low = np.min([np.minimum(a - ra, b - rb) for a, ra, b, rb, _, _ in self.bones], axis=0)
        high = np.max([np.maximum(a + ra, b + rb) for a, ra, b, rb, _, _ in self.bones], axis=0)
        return low, high

    def skin(self, im, mat, cell=0.05):
        """The skin as faces of `cell`, each point then moved onto it. `mat` a slot, or a function of a face's middle."""
        low, high = self.bounds()
        low, high = low - 2.5 * cell, high + 2.5 * cell
        n = np.ceil((high - low) / cell).astype(int) + 1
        axes = [low[i] + cell * np.arange(n[i]) for i in range(3)]
        grid = np.stack(np.meshgrid(*axes, indexing="ij"), axis=-1).reshape(-1, 3)
        d = self.distance(grid).reshape(n)
        inside = d < 0
        # A point in each cell the skin goes through: the mean of where it crosses the cell's edges.
        corners = [(i, j, k) for i in (0, 1) for j in (0, 1) for k in (0, 1)]
        count = sum(inside[i:n[0] - 1 + i, j:n[1] - 1 + j, k:n[2] - 1 + k].astype(int) for i, j, k in corners)
        cells = np.argwhere((count > 0) & (count < 8))
        points = np.zeros((len(cells), 3))
        hits = np.zeros(len(cells))
        for c in corners:
            for axis in range(3):
                if c[axis]:
                    continue
                e = list(c)
                e[axis] = 1
                a, b = cells + np.array(c), cells + np.array(e)
                da, db = d[tuple(a.T)], d[tuple(b.T)]
                cross = (da < 0) != (db < 0)
                t = np.where(cross, da / np.where(cross, da - db, 1), 0)
                points += np.where(cross[:, None], a + (b - a) * t[:, None], 0)
                hits += cross
        points = low + cell * points / hits[:, None]
        for _ in range(3):
            points -= self.slope(points) * self.distance(points)[:, None]
        index = -np.ones(n, int)
        index[tuple(cells.T)] = np.arange(len(cells))
        start = im.add([Vector(p) for p in points])[0]
        for axis in range(3):
            u, v = (axis + 1) % 3, (axis + 2) % 3
            step = np.eye(3, dtype=int)
            near = [slice(1, m - 1) for m in n]
            a = inside[tuple(near)]
            far = list(near)
            far[axis] = slice(2, n[axis])
            change = np.argwhere(a != inside[tuple(far)]) + 1
            for g in change:
                quad = [index[tuple(g - step[u] * x - step[v] * y)] for x, y in ((0, 0), (1, 0), (1, 1), (0, 1))]
                if min(quad) < 0:
                    continue
                if not inside[tuple(g)]:
                    quad.reverse()
                im.face([start + q for q in quad], mat if isinstance(mat, str) else mat(points[quad].mean(axis=0)))

    def slope(self, p, e=1e-3):
        """The way out of the skin at points."""
        out = np.stack([self.distance(p + np.eye(3)[i] * e) - self.distance(p - np.eye(3)[i] * e) for i in range(3)], axis=1)
        return out / np.maximum(np.linalg.norm(out, axis=1), 1e-9)[:, None]

    def onto(self, point, lift=0.0, toward=None):
        """A point brought onto the skin (along `toward`, from outside in; else the shortest way), `lift` off it."""
        p = np.array([point], float)
        for _ in range(60 if toward is not None else 8):
            far = self.distance(p) - lift
            if toward is not None:
                p += np.array(toward, float) * far[:, None]
            else:
                p -= self.slope(p) * far[:, None]
            if abs(far[0]) < 1e-5:
                break
        return Vector(p[0])
