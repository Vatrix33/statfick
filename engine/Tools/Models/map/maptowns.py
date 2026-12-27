# maptowns.py: the world map's towns and castle cities, one of each region's own (GM4 step C7, part 3; GM4-95 "own houses
# inside", GM4-105, GM4-121): the approved plan of mapplaces.py with its streets, church, trees, walls and castle, and in it the
# region's own houses, in the colours of its lone house and with four of its parts (mapbuildings.py: chimney, vale_wing,
# lowcity_dome, sheet); the other shapes are simpler ones for the size a house has here, one function a region.
# A house has three forms, each in three shades and either way round. On the map it is 25 pixels wide: a form is one clear
# shape, a roof, a door and a lit window, and a settlement has no more triangles than the approved one had (GM4-65). What the
# map's camera never sees is left out: it looks from the south, and no house is turned more than 14 degrees.
# The colours, (lit, shadow), are the slots the small models don't have; the season's and the region's are maptones.py's.
import math
import random

from mathutils import Matrix

import mapbuildings as B
import mapplaces as P
import maptrees as T
from maptrees import K, IM, MOVE, ROT
from mapplaces import box, gable, quad


# ------------------------------------------------------------ the forms: f(level, form, side, tint, rich) -> IM; side: -1 or 1, which way round; tint: 0..2, the roof's shade; rich: a chimney or the like
def walls(im, x, y, w, d, h, mat, level):
    """A house's four walls; at mid and far the back one, which its roof hides from the map's camera, is left out."""
    if level == "near": return box(im, x, y, 0, w, d, h, mat, open_top=True)
    a, b = (im.add([(x - w / 2, y + d / 2, z), (x - w / 2, y - d / 2, z), (x + w / 2, y - d / 2, z), (x + w / 2, y + d / 2, z)]) for z in (0, h))
    for n in range(3): im.face((a[n], a[n + 1], b[n + 1], b[n]), mat)


def town_vale(level, form, side, tint, rich):
    """Red tiles, plaster, a wing towards the street; the tall one stands with its gable to the street, an upper floor over the lower; here and there a rick of hay."""
    im = IM("t"); r, r2 = (("roof1", "roof3"), ("roof3", "roof2"), ("roof2", "roof1"))[tint]; s, near, far = side, level == "near", level == "far"; door = near or (rich and not far)
    if form == 0:
        walls(im, 0, 0.25, 2.7, 1.55, 1.15, "wall1", level); gable(im, 0, 0.25, 1.15, 2.7, 1.55, 1.05, r, "wall1", 0, 0.24)
        if near: B.vale_wing(im, 0.62 * s, -0.55, 1.15, 1.15, 1.0, 0.85, "wall2", r2)
        else:                                                  # the same wing, what the house hides left out
            x, w, h = 0.62 * s, 0.575, 1.0; e = im.add([(x - w - 0.2, -1.3, h - 0.3), (x, -1.3, h + 0.85), (x + w + 0.2, -1.3, h - 0.3), (x - w - 0.2, 0.3, h - 0.3), (x, 0.3, h + 0.85), (x + w + 0.2, 0.3, h - 0.3)])
            im.face((e[0], e[1], e[4], e[3]), r2); im.face((e[2], e[5], e[4], e[1]), r2); im.face(im.add([(x - w, -1.12, 0), (x + w, -1.12, 0), (x + w, -1.12, h), (x, -1.12, h + 0.8), (x - w, -1.12, h)]), "wall2")
            if not far: q = im.add([(x + s * w, -1.12, 0), (x + s * w, -0.4, 0), (x + s * w, -0.4, h), (x + s * w, -1.12, h)]); im.face(q if s > 0 else tuple(reversed(q)), "wall2")
        if door: quad(im, MOVE(0, 0.25, 0), -0.55 * s, 0, 0.42, 0.72, 0.80, "door")
        if not far: quad(im, MOVE(0.62 * s, -0.55, 0), 0, 0.40, 0.42, 0.40, 0.60, "window")
        if rich and near and tint < 2: B.chimney(im, -0.95 * s, 0.50, 1.35, 0.95, 0.34)
    elif form == 1:
        walls(im, 0, 0, 2.45, 1.65, 1.10, "wall1", level); gable(im, 0, 0, 1.10, 2.45, 1.65, 1.05, r, "wall1", 0, 0.24)
        if door: quad(im, MOVE(0, 0, 0), -0.45 * s, 0, 0.42, 0.72, 0.85, "door")
        if not far: quad(im, MOVE(0, 0, 0), 0.55 * s, 0.42, 0.36, 0.36, 0.85, "window")
        if rich and near and tint: B.chimney(im, 0.70 * s, 0.32, 1.35, 1.0, 0.34)
        elif rich and near: K.lathe(im, [(0.50, 0.0), (0.0, 1.10)], seg=5, mat="hay", axis_matrix=MOVE(1.50 * s, -0.55, 0))
    else:
        walls(im, 0, 0, 1.75, 2.0, 1.1 if near else 2.0, "wall1", level)
        if near: box(im, 0, 0, 1.1, 1.95, 2.2, 0.9, "wall2", open_top=True)
        gable(im, 0, 0, 2.0, 2.2, 1.95, 1.05, r, "wall2", 90, 0.18)
        if door: quad(im, MOVE(0, 0, 0), -0.30 * s, 0, 0.42, 0.74, 1.02, "door")
        if not far: quad(im, MOVE(0, 0, 0), 0.10 * s, 1.36, 0.40, 0.42, 1.12, "window")
    return im


def town_lowcity(level, form, side, tint, rich):
    """White marble on grey piers, roofs of green bronze: a flat dome, a white terrace beside a higher block, a low hipped roof."""
    im = IM("t"); s, near, far = side, level == "near", level == "far"; b = ("belldome", "patina2", "patina")[tint]; door = near or (rich and not far)
    if form == 0:
        h = 0.62 if near and rich else 0.0
        if h: box(im, 0, 0.1, 0, 2.05, 1.85, h, "tors1", open_top=True); quad(im, MOVE(0, 0.1, 0), 0.40 * s, 0, 0.62, 0.22, 0.94, "dark", True)
        elif door: quad(im, MOVE(0, 0.1, 0), 0.38 * s, 0, 0.42, 0.66, 0.85, "door2")
        box(im, 0, 0.1, h, 1.85, 1.65, 1.85 - h, "white1", top="terrace")
        B.lowcity_dome(im, 0, 0.1, 1.85, 0.80, 6 if not far else 5, b, 3 if near else 2)
        if not far: quad(im, MOVE(0, 0.1, 0), -0.38 * s, 0.98, 0.36, 0.40, 0.85, "window", True)
    elif form == 1:
        box(im, -0.55 * s, 0.15, 0, 1.45, 1.70, 2.05, "white1", top="terrace"); x0, x1, y0, y1, h = 0.12 * s, 1.345 * s, -0.875, 0.775, 1.05      # the lower block, open where the higher one hides it
        q = im.add([(x0, y0, 0), (x1, y0, 0), (x1, y0, h), (x0, y0, h), (x1, y1, 0), (x1, y1, h), (x0, y1, h)])
        for f, m in (((0, 1, 2, 3), "white1"), ((1, 4, 5, 2), "white1"), ((3, 2, 5, 6), "terrace")): im.face(tuple(q[k] for k in (f if s > 0 else tuple(reversed(f)))), m)
        if not far: quad(im, MOVE(0, 0, 0), -0.75 * s, 1.15, 0.36, 0.42, 0.72, "window", True)
        if door: quad(im, MOVE(0, 0, 0), 0.62 * s, 0, 0.42, 0.62, 0.90, "door2")
    else:
        box(im, 0, 0, 0, 2.25, 1.55, 1.35, "white1", open_top=True); gable(im, 0, 0, 1.35, 2.25, 1.55, 0.72, b, b, 0, 0.18, 0.85)
        if door: quad(im, MOVE(0, 0, 0), 0.50 * s, 0, 0.42, 0.64, 0.80, "door2")
        if not far: quad(im, MOVE(0, 0, 0), -0.45 * s, 0.55, 0.34, 0.36, 0.80, "window", True)
    return im.moved(Matrix.Scale(1.10, 4))


def town_cinder(level, form, side, tint, rich):
    """Six-sided huts of pale pumice under low roofs of fired clay, a cap of black stone over the smoke hole: a large one with a small one against it, one with a gabled porch, a tall one with the hearth of black stone beside it."""
    im = IM("t"); s, near, far = side, level == "near", level == "far"; k = ("kiln", "kiln2", "kiln3")[tint]; door = near
    def ring(x, y, r, z, seg, turn): return [(x + r * math.sin(math.tau * (n + turn) / seg), y - r * math.cos(math.tau * (n + turn) / seg), z) for n in range(seg)]
    def hut(x, y, r, wall, h, seg, cap):                       # a flat side looks south; the walls the roof hides from the south are left out
        turn, over = 0.5, 1.13; a, b = im.add(ring(x, y, r, 0, seg, turn)), im.add(ring(x, y, r, wall, seg, turn))
        for n in range(seg):
            m = (n + 1) % seg; mid = math.cos(math.tau * (n + 1 + turn - 0.5) / seg)
            if mid > -0.3: im.face((a[n], a[m], b[m], b[n]), "pumice")
        e, t = im.add(ring(x, y, r * over, wall - 0.12, seg, turn)), im.add([(x, y, wall + h)])[0]
        for n in range(seg): im.face((e[n], e[(n + 1) % seg], t), k)
        if cap:
            c = 4 if near else 3; e, t = im.add(ring(x, y, r * 0.42, wall + h * 0.70, c, 0.5)), im.add([(x, y, wall + h * 1.22)])[0]
            for n in range(c): im.face((e[n], e[(n + 1) % c], t), "basalt")
    def flat(r, seg): return r * math.cos(math.pi / seg)        # how far south the flat side stands
    if form == 0:
        g = 6 if near else 5; r = 1.16; hut(-0.45 * s, 0.20, r, 1.30, 0.98, g, True); d = flat(r, g) - 0.20 + 0.02
        if near: hut(1.02 * s, -0.42, 0.74, 0.95, 0.70, 5, False)
        else:                                                  # of the small one only the front and the roof
            quad(im, MOVE(0, 0, 0), 1.02 * s, 0, 1.10, 0.95, 0.97, "pumice"); e, t = im.add(ring(1.02 * s, -0.42, 0.88, 0.85, 4, 0.5)), im.add([(1.02 * s, -0.42, 1.65)])[0]
            for n in range(4): im.face((e[n], e[(n + 1) % 4], t), k)
        if door: quad(im, MOVE(0, 0, 0), -0.66 * s, 0, 0.46, 0.86, d, "door")
        if not far: quad(im, MOVE(0, 0, 0), 1.02 * s, 0.34, 0.34, 0.34, 1.04 if near else 0.99, "window")
    elif form == 1:
        g = 6 if near else 5; r = 1.26; hut(0, 0.15, r, 1.35, 1.05, g, True); d = flat(r, g) - 0.15 + 0.02
        if near:                                               # the porch: a small gable of the roof's clay over the door
            q = im.add([(-0.42 * s - 0.44, -d - 0.45, 0.76), (-0.42 * s, -d - 0.45, 1.12), (-0.42 * s + 0.44, -d - 0.45, 0.76), (-0.42 * s - 0.44, -d + 0.02, 0.76), (-0.42 * s, -d + 0.02, 1.12), (-0.42 * s + 0.44, -d + 0.02, 0.76)])
            im.face((q[0], q[1], q[4], q[3]), k); im.face((q[2], q[5], q[4], q[1]), k); im.face((q[0], q[2], q[1]), "pumice")
        if door: quad(im, MOVE(0, 0, 0), -0.42 * s, 0, 0.46, 0.74, d, "door")
        if not far: quad(im, MOVE(0, 0, 0), 0.40 * s, 0.46, 0.36, 0.36, d, "window")
    else:
        g = 6 if near else 5; r = 1.08; hut(0.22 * s, 0.05, r, 1.90, 1.0, g, True); d = flat(r, g) - 0.05 + 0.02
        if door: quad(im, MOVE(0, 0, 0), -0.02 * s, 0, 0.46, 0.86, d, "door")
        if not far: quad(im, MOVE(0, 0, 0), 0.42 * s, 1.08, 0.34, 0.38, d, "window")
        if not far:                                            # the hearth: a post of black stone, its back left out
            w = 0.28; q = im.add([(-1.12 * s - w, -0.1, 0), (-1.12 * s + w, -0.1, 0), (-1.12 * s + w, 0.4, 0), (-1.12 * s - w, 0.4, 0), (-1.12 * s - w, -0.1, 1.5), (-1.12 * s + w, -0.1, 1.5), (-1.12 * s + w, 0.4, 1.5), (-1.12 * s - w, 0.4, 1.5)])
            for f in ((0, 1, 5, 4), (4, 5, 6, 7), (1, 2, 6, 5), (3, 0, 4, 7))[:4 if near else 2]: im.face(tuple(q[n] for n in f), "basalt")
        if rich and near: T.gem(im, (-1.12 * s, 0.15, 1.78), 0.28, "fire")
    return im


def town_desert(level, form, side, tint, rich):
    """The Deep Desert's goat-hair tents: the long one over two poles, a pointed one, a small one with its gable to the street."""
    im = IM("t"); s, near, far = side, level == "near", level == "far"; k, p = (("goat", "goat2"), ("goat2", "goat"), ("goat3", "goat2"))[tint]
    if form == 0:
        X = (-1.55, -0.72, 0.0, 0.72, 1.55) if not far else (-1.55, -0.7, 0.7, 1.55); Z = (0.35, 1.65, 1.25, 1.65, 0.35) if not far else (0.35, 1.65, 1.65, 0.35)
        R, H, G = im.add([(x, 0.15, z) for x, z in zip(X, Z)]), im.add([(x * 1.08, -0.95, 0.42 + 0.40 * z) for x, z in zip(X, Z)]), im.add([(x * 1.12, 1.2, 0.0) for x in X])
        for n in range(len(X) - 1): m = p if n == (1 if s > 0 else 2) and not far else k; im.face((H[n], H[n + 1], R[n + 1], R[n]), m); im.face((R[n], R[n + 1], G[n + 1], G[n]), m)
        im.face(im.add([(-1.5, 0.4, 0.02), (-1.5, -0.8, 0.02), (1.5, -0.8, 0.02), (1.5, 0.4, 0.02)]), "dark")
        if near:
            F = im.add([(x * 1.10, -1.15, 0.30 + 0.38 * z) for x, z in zip(X, Z)])
            for n in range(len(X) - 1): im.face((F[n], F[n + 1], H[n + 1], H[n]), p)
            for x in (-0.76, 0.76): im.face(im.add([(x - 0.06, -1.0, 0), (x + 0.06, -1.0, 0), (x + 0.06, -1.0, 1.0), (x - 0.06, -1.0, 1.0)]), "pile")
    elif form == 1:
        g = 6 if near else 5 if not far else 4; at = lambda r, z: im.add([(r * math.sin(math.tau * (n + 0.5) / g), -r * math.cos(math.tau * (n + 0.5) / g), z) for n in range(g)])
        a, b, e, t = at(1.12, 0), at(1.12, 0.85), at(1.26, 0.78), im.add([(0, 0, 2.35)])[0]
        for n in range(g):
            if math.cos(math.tau * (n + 1) / g) > -0.3: im.face((a[n], a[(n + 1) % g], b[(n + 1) % g], b[n]), k)
            im.face((e[n], e[(n + 1) % g], t), p if near and n % 2 else k)
        if not far: d = 1.12 * math.cos(math.pi / g) + 0.02; im.face(im.add([(-0.12 * s - 0.30, -d, 0), (-0.12 * s + 0.30, -d, 0), (-0.12 * s, -d, 0.80)]), "dark")
    else:
        q = im.add([(-1.05, -1.0, 0), (0, -1.0, 1.55), (1.05, -1.0, 0), (-1.05, 1.0, 0), (0, 1.0, 1.55), (1.05, 1.0, 0)]); im.face((q[0], q[1], q[4], q[3]), k); im.face((q[2], q[5], q[4], q[1]), k); im.face((q[0], q[2], q[1]), p)
        if not far: im.face(im.add([(-0.34, -1.02, 0), (0.34, -1.02, 0), (0, -1.02, 1.0)]), "dark")
    return im


# ------------------------------------------------------------ parts the forms below share; whatever the map's camera never sees is left out
def block(im, x, y, z, w, d, h, mat, level, top=None, sides=(-1, 1)):
    """Walls without a back; sides: which of its ends are drawn; top: a flat roof's tone."""
    a, b = (im.add([(x - w / 2, y + d / 2, q), (x - w / 2, y - d / 2, q), (x + w / 2, y - d / 2, q), (x + w / 2, y + d / 2, q)]) for q in (z, z + h))
    for n, s in ((0, -1), (1, 0), (2, 1)):
        if s == 0 or s in sides: im.face((a[n], a[n + 1], b[n + 1], b[n]), mat)
    if top: im.face((b[1], b[2], b[3], b[0]), top)


def ring(im, x, y, r, z, seg, turn=0.5): return im.add([(x + r * math.sin(math.tau * (n + turn) / seg), y - r * math.cos(math.tau * (n + turn) / seg), z) for n in range(seg)])


def around(im, a, b, mats, seen=False, turn=0.5):
    """The faces between two rings; seen: only those the camera sees."""
    g = len(a); mats = mats if isinstance(mats, tuple) else (mats,)
    for n in range(g):
        if not seen or math.cos(math.tau * (n + turn + 0.5) / g) > -0.3: im.face((a[n], a[(n + 1) % g], b[(n + 1) % g], b[n]), mats[n % len(mats)])


def tip(im, a, top, mats):
    t = im.add([top])[0]; mats = mats if isinstance(mats, tuple) else (mats,)
    for n in range(len(a)): im.face((a[n], a[(n + 1) % len(a)], t), mats[n % len(mats)])


def porch(im, x, y, w, deep, z, h, roof, front):
    """A small gable over a door, its front at y - deep."""
    q = im.add([(x - w / 2, y - deep, z), (x, y - deep, z + h), (x + w / 2, y - deep, z), (x - w / 2, y, z), (x, y, z + h), (x + w / 2, y, z)]); im.face((q[0], q[1], q[4], q[3]), roof); im.face((q[2], q[5], q[4], q[1]), roof); im.face((q[0], q[2], q[1]), front)


def post(im, x, y, z0, z1, mat, w=0.13): im.face(im.add([(x - w / 2, y, z0), (x + w / 2, y, z0), (x + w / 2, y, z1), (x - w / 2, y, z1)]), mat)


def stack(im, x, y, z, h, s, mat, level="near"): block(im, x, y, z, s, s, h, mat, None, mat, (-1, 1) if level == "near" else ())           # a chimney; from afar its front and its top


def lie(im, P, mat): im.face(im.add(P), mat)


def flatquad(im, x0, x1, y0, y1, z, mat): lie(im, [(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)], mat)



# ------------------------------------------------------------ the regions' houses: three forms each
def town_foothills(level, form, side, tint, rich):
    """Chalets: a stone foot, brown logs, broad low roofs of slate, the gable or the balcony to the street; a tall narrow store on its stone foot."""
    im = IM("t"); r = ("roof1", "roof2", "roof3")[tint]; s, near, far = side, level == "near", level == "far"; door = near or (rich and not far)
    if form == 0:
        if near: block(im, 0, 0, 0, 2.15, 2.0, 0.75, "stone", level)
        block(im, 0, 0, 0.75 if near else 0, 2.35, 2.15, 1.15 if near else 1.9, "log", level); gable(im, 0, 0, 1.9, 2.15, 2.35, 0.95, r, "log", 90, 0.38)
        if near: lie(im, [(-1.17, -1.36, 0.98), (1.17, -1.36, 0.98), (1.17, -1.36, 1.28), (-1.17, -1.36, 1.28)], "log2")
        if door: quad(im, MOVE(0, 0, 0), 0.55 * s, 0, 0.46, 0.72, 1.02 if near else 1.09, "door")
        if not far: quad(im, MOVE(0, 0, 0), 0.0, 1.88, 0.62, 0.36, 1.475, "window")
        if rich and near: stack(im, 0.55 * s, 0.45, 2.1, 0.95, 0.42, "stone2")
    elif form == 1:
        if near: block(im, 0, 0, 0, 2.5, 1.45, 0.65, "stone", level)
        block(im, 0, 0, 0.65 if near else 0, 2.7, 1.6, 1.0 if near else 1.65, "log", level); gable(im, 0, 0, 1.65, 2.7, 1.6, 0.85, r, "log", 0, 0.34)
        if door: quad(im, MOVE(0, 0, 0), -0.70 * s, 0, 0.46, 0.65, 0.745 if near else 0.82, "door")
        if not far: quad(im, MOVE(0, 0, 0), 0.55 * s, 0.86, 0.80, 0.34, 0.82, "window")
        if near: stack(im, -0.75 * s, 0.30, 1.8, 1.05, 0.44, "stone2")
    else:
        block(im, 0, 0, 0, 1.35, 1.35, 0.6, "stone", level) if not far else None; block(im, 0, 0, 0.6 if not far else 0, 1.65, 1.6, 1.5 if not far else 2.1, "log2", level); gable(im, 0, 0, 2.1, 1.6, 1.65, 1.05, r, "log2", 90, 0.26)
        if not far: quad(im, MOVE(0, 0, 0), 0.30 * s, 0.70, 0.42, 0.66, 0.82, "door")
        if near: lie(im, [(0.36 * s - 0.22, -1.65, 0), (0.36 * s + 0.22, -1.65, 0), (0.30 * s + 0.22, -0.82, 0.70), (0.30 * s - 0.22, -0.82, 0.70)], "log")
        if near and rich: quad(im, MOVE(0, 0, 0), 0.0, 2.20, 0.32, 0.34, 1.08, "window")
    return im


def town_stormwake(level, form, side, tint, rich):
    """Crofts of field stones under thatch hipped at both ends, a stout chimney; one with a small fold for the sheep, one with its end to the wind and a lean-to."""
    im = IM("t"); r = ("thatch", "thatch2", "thatch3")[tint]; s, near, far = side, level == "near", level == "far"; door = near or (rich and not far)
    if form == 0:
        block(im, 0, 0, 0, 2.75, 1.6, 1.1, "croft1", level); gable(im, 0, 0, 1.1, 2.75, 1.6, 1.2, r, r, 0, 0.24, 0.85)
        if door: quad(im, MOVE(0, 0, 0), -0.55 * s, 0, 0.46, 0.78, 0.82, "door")
        if not far: quad(im, MOVE(0, 0, 0), 0.55 * s, 0.34, 0.38, 0.38, 0.82, "window")
        if near: stack(im, -0.95 * s, 0.10, 1.35, 1.35, 0.52, "croft2")
    elif form == 1:
        block(im, -0.55 * s, 0.1, 0, 1.9, 1.5, 1.05, "croft1", level); gable(im, -0.55 * s, 0.1, 1.05, 1.9, 1.5, 1.1, r, r, 0, 0.22, 0.75)
        W = [(0.45, 0.75), (1.35, 0.60), (1.62, -0.25), (0.95, -0.95), (0.30, -0.80)] if near else [(0.45, 0.70), (1.62, 0.0), (0.30, -0.90)]
        if not far:
            for (x0, y0), (x1, y1) in zip(W, W[1:]):                                    # the fold: the tops of its walls, and their sides where the camera sees them
                q = im.add([(x0 * s, y0, 0.46), (x1 * s, y1, 0.46), (x1 * s * 0.84, y1 * 0.80, 0.46), (x0 * s * 0.84, y0 * 0.80, 0.46)]); im.face(tuple(q) if s < 0 else tuple(reversed(q)), "croft2")
                lo = im.add([(x0 * s, y0, 0), (x1 * s, y1, 0)]); f = (lo[0], lo[1], q[1], q[0])
                if y1 < 0.3: im.face(f if s < 0 else tuple(reversed(f)), "croft1")
        if door: quad(im, MOVE(-0.55 * s, 0.1, 0), -0.40 * s, 0, 0.44, 0.76, 0.77, "door")
        if not far: quad(im, MOVE(-0.55 * s, 0.1, 0), 0.42 * s, 0.32, 0.34, 0.36, 0.77, "window")
    else:
        block(im, 0, 0, 0, 1.75, 2.0, 1.15, "croft1", level); gable(im, 0, 0, 1.15, 2.0, 1.75, 1.25, r, r, 90, 0.22, 0.62)
        if not far: block(im, 1.22 * s, 0.35, 0, 0.75, 1.1, 0.72, "croft2", level, None, (s,)); x0, x1 = 0.82 * s, 1.72 * s; q = im.add([(x0, -0.32, 1.16), (x1, -0.32, 0.66), (x1, 1.0, 0.66), (x0, 1.0, 1.16)]); im.face(tuple(q) if s > 0 else tuple(reversed(q)), "thatch2" if tint != 1 else "thatch3")
        if door: quad(im, MOVE(0, 0, 0), -0.34 * s, 0, 0.46, 0.80, 1.02, "door")
        if not far: quad(im, MOVE(0, 0, 0), 0.38 * s, 0.40, 0.36, 0.36, 1.02, "window")
        if rich and near: stack(im, 0.10, 0.62, 1.7, 1.0, 0.46, "croft2")
    return im


def town_sunward(level, form, side, tint, rich):
    """White blocks: a high one under a hipped roof with a terrace beside it, a long low one with a striped awning, one with a small upper room on its terrace."""
    im = IM("t"); r = ("roof1", "roof3", "roof2")[tint]; s, near, far = side, level == "near", level == "far"; door = near or (rich and not far)
    def awning(x, y, w, z, n, deep=0.55):
        for k in range(n): x0, x1 = x - w / 2 + w * k / n, x - w / 2 + w * (k + 1) / n; lie(im, [(x0, y - deep, z - 0.30), (x1, y - deep, z - 0.30), (x1, y, z), (x0, y, z)], "awning2" if k % 2 else "awning1")
    if form == 0:
        block(im, -0.62 * s, 0.15, 0, 1.45, 1.6, 2.05, "wall1", level); gable(im, -0.62 * s, 0.15, 2.05, 1.45, 1.6, 0.72, r, r, 0, 0.16, 0.70)
        block(im, 0.72 * s, 0.05, 0, 1.25, 1.45, 1.12, "wall1", level, "court", (s,))
        if not far: quad(im, MOVE(-0.62 * s, 0.15, 0), -0.12 * s, 1.12, 0.40, 0.46, 0.82, "window")
        if door: quad(im, MOVE(0.72 * s, 0.05, 0), -0.20 * s, 0, 0.44, 0.66, 0.745, "door2")
        if near: awning(0.72 * s, -0.68, 1.15, 1.02, 3)
    elif form == 1:
        block(im, 0, 0, 0, 2.6, 1.55, 1.25, "wall2" if tint == 1 else "wall1", level); gable(im, 0, 0, 1.25, 2.6, 1.55, 0.78, r, r, 0, 0.20, 0.80)
        if door: quad(im, MOVE(0, 0, 0), 0.60 * s, 0, 0.44, 0.76, 0.80, "door2")
        if not far: quad(im, MOVE(0, 0, 0), -0.20 * s, 0.44, 0.38, 0.38, 0.80, "window")
        if near and rich: awning(-0.70 * s, -0.79, 0.90, 1.05, 3)
    else:
        block(im, 0, 0, 0, 1.95, 1.7, 1.40, "wall1", level, "court"); block(im, -0.45 * s, 0.38, 1.40, 1.05, 0.94, 0.85, "wall1", level, None, () if far else (-1, 1)); gable(im, -0.45 * s, 0.38, 2.25, 1.05, 0.94, 0.42, r, r, 0, 0.12, 0.42)
        if door: quad(im, MOVE(0, 0, 0), 0.45 * s, 0, 0.44, 0.76, 0.87, "door2")
        if not far: quad(im, MOVE(0, 0, 0), -0.35 * s, 0.50, 0.38, 0.42, 0.87, "window")
        if near: awning(0.62 * s, 0.10, 0.80, 2.05, 2, 0.60)
    return im


def town_verdant(level, form, side, tint, rich):
    """Halls of logs under dark green shingles with a golden ridge: the great one with its skirt of shingles, a small steep one, a long one with a porch."""
    im = IM("t"); r, r2 = (("shingle1", "shingle2"), ("shingle2", "shingle1"), ("shingle3", "shingle1"))[tint]; s, near, far = side, level == "near", level == "far"; door = near or (rich and not far)
    def ridge(x, y, z, l, along):                              # the golden ridge beam: its top and the side towards the camera
        a, b = (l / 2, 0.12) if along else (0.12, l / 2); flatquad(im, x - a, x + a, y - b, y + b, z + 0.16, "ridge"); lie(im, [(x - a, y - b, z - 0.06), (x + a, y - b, z - 0.06), (x + a, y - b, z + 0.16), (x - a, y - b, z + 0.16)], "ridge")
    if form == 0:
        block(im, 0, 0, 0, 2.5, 1.7, 0.8, "log", level, None, (-1, 1) if near else ()); a, b = (im.add([(-w, -d, z), (w, -d, z), (w, d, z), (-w, d, z)]) for w, d, z in ((1.60, 1.20, 0.68), (0.95, 0.55, 1.32)))
        for n in ((0, 1, 3) if not far else (0, 1, 3)): im.face((a[n], a[(n + 1) % 4], b[(n + 1) % 4], b[n]), r2)
        gable(im, 0, 0, 1.55, 2.0, 1.2, 1.15, r, "log2", 0, 0.16)
        if not far: ridge(0, 0, 2.68, 2.5, True)
        if near: porch(im, -0.45 * s, -0.86, 0.95, 0.62, 0.72, 0.55, "roof2", "log2")
        if door: quad(im, MOVE(0, 0, 0), -0.45 * s, 0, 0.46, 0.72, 0.87 if not near else 1.0, "door")
        if not far: quad(im, MOVE(0, 0, 0), 0.65 * s, 0.16, 0.40, 0.36, 0.87, "window")
    elif form == 1:
        block(im, 0, 0, 0, 1.75, 1.8, 1.0, "log", level); gable(im, 0, 0, 1.0, 1.8, 1.75, 1.65, r, "log2", 90, 0.26)
        if not far: ridge(0, 0, 2.62, 2.35, False)
        if door: quad(im, MOVE(0, 0, 0), -0.30 * s, 0, 0.46, 0.76, 0.92, "door")
        if not far: quad(im, MOVE(0, 0, 0), 0.0, 1.10, 0.40, 0.42, 1.18, "window")
        if near and rich: stack(im, 0.45 * s, 0.35, 1.6, 1.05, 0.36, "stone2")
    else:
        block(im, 0, 0.1, 0, 2.7, 1.45, 0.95, "log2", level); gable(im, 0, 0.1, 0.95, 2.7, 1.45, 1.25, r, "log", 0, 0.24)
        if not far: ridge(0, 0.1, 2.18, 3.0, True)
        if near: porch(im, 0.60 * s, -0.63, 1.0, 0.50, 0.80, 0.62, "roof2", "log2")
        if door: quad(im, MOVE(0, 0, 0), 0.60 * s, 0, 0.46, 0.78, 0.645, "door")
        if not far: quad(im, MOVE(0, 0, 0), -0.55 * s, 0.30, 0.40, 0.38, 0.645, "window")
        if near and rich and tint == 0: stack(im, -0.80 * s, 0.35, 1.4, 1.1, 0.36, "stone2")
    return im


def town_gloamfen(level, form, side, tint, rich):
    """Huts on stilts under steep reeds: one with a gangway and a lantern, a long one, a small tall one."""
    im = IM("t"); r = ("reedroof", "reedroof2", "reedroof3")[tint]; s, near, far = side, level == "near", level == "far"; door = near
    def deck(w, d, z, posts):
        low = 0 if far else z - 0.20; lie(im, [(-w / 2, -d / 2, low), (w / 2, -d / 2, low), (w / 2, -d / 2, z), (-w / 2, -d / 2, z)], "pile" if far else "plank"); flatquad(im, -w / 2, w / 2, -d / 2, d / 2, z, "plank")
        for x in posts if not far else (): post(im, x, -d / 2 + 0.05, 0, z - 0.18, "pile", 0.18)
        if near: flatquad(im, -w / 2 + 0.1, w / 2 - 0.1, -d / 2 + 0.3, d / 2, 0.03, "dark")          # the shade under it
    def way(x, y, z): lie(im, [(x - 0.26, y - 0.95, 0), (x + 0.26, y - 0.95, 0), (x + 0.26, y, z), (x - 0.26, y, z)], "log2")
    if form == 0:
        deck(2.5, 2.0, 0.75, (-1.1, 1.1)); block(im, -0.15 * s, 0.25, 0.75, 1.65, 1.35, 1.10, "wall1", level); a = ring(im, -0.15 * s, 0.25, 1.40, 1.76, 4); tip(im, a, (-0.15 * s, 0.25, 3.40), r)
        if door: quad(im, MOVE(-0.15 * s, 0.25, 0.75), -0.25 * s, 0, 0.44, 0.66, 0.695, "door")
        if not far: quad(im, MOVE(-0.15 * s, 0.25, 0.75), 0.40 * s, 0.24, 0.32, 0.32, 0.695, "window")
        if near: way(-0.40 * s, -1.0, 0.73)
        if near and rich: post(im, 1.05 * s, -0.95, 0.75, 1.85, "pile"); T.gem(im, (1.05 * s, -0.95, 1.95), 0.26, "window")
    elif form == 1:
        deck(2.85, 1.75, 0.60, (-1.25, 0.0, 1.25) if near else (-1.25, 1.25)); block(im, 0, 0.18, 0.60, 2.35, 1.2, 1.05, "wall2", level); gable(im, 0, 0.18, 1.65, 2.35, 1.2, 1.20, r, r, 0, 0.24, 0.72)
        if door: quad(im, MOVE(0, 0.18, 0.60), 0.50 * s, 0, 0.44, 0.66, 0.62, "door")
        if not far: quad(im, MOVE(0, 0.18, 0.60), -0.50 * s, 0.24, 0.36, 0.32, 0.62, "window")
        if near: way(0.50 * s, -0.87, 0.58)
    else:
        for x in (-0.6, 0.6): post(im, x, -0.62, 0, 1.0, "pile", 0.18)
        if near: flatquad(im, -0.65, 0.65, -0.5, 0.75, 0.03, "dark")
        block(im, 0, 0, 0.95, 1.5, 1.4, 1.10, "log", level); a = ring(im, 0, 0, 1.30, 1.98, 4); tip(im, a, (0, 0, 3.75), r)
        if not far: quad(im, MOVE(0, 0, 0.95), -0.05 * s, 0, 0.46, 0.68, 0.72, "door")
        if near: way(-0.05 * s, -0.72, 0.95)
    return im


def town_mirrormere(level, form, side, tint, rich):
    """Fishers' houses of painted boards, tall and narrow under steep red roofs: one with its boat turned over beside it, two under one wall, a boathouse with its gate."""
    im = IM("t"); r, r2 = (("roof1", "roof3"), ("roof3", "roof2"), ("roof2", "roof1"))[tint]; p, p2 = (("paint", "paint2"), ("paint2", "paint3"), ("paint3", "paint"))[tint]; s, near, far = side, level == "near", level == "far"; door = near or (rich and not far)
    if form == 0:
        block(im, 0, 0, 0, 1.6, 1.9, 1.85, p, level); gable(im, 0, 0, 1.85, 1.9, 1.6, 1.55, r, p, 90, 0.24)
        if door: quad(im, MOVE(0, 0, 0), -0.28 * s, 0, 0.52, 0.80, 0.97, "door")
        if not far: quad(im, MOVE(0, 0, 0), 0.0, 1.95, 0.36, 0.46, 1.21, "window")
        if near:                                               # the boat, keel up
            q = im.add([(1.25 * s, -1.15, 0.05), (0.92 * s, -0.35, 0.0), (0.98 * s, 0.65, 0.0), (1.25 * s, -0.45, 0.52), (1.25 * s, 0.55, 0.48), (1.60 * s, -0.35, 0.0), (1.54 * s, 0.65, 0.0)])
            for f in ((0, 3, 1), (1, 3, 4, 2), (0, 5, 3), (5, 6, 4, 3)): im.face(f if s < 0 else tuple(reversed(f)), "hull2")
    elif form == 1:
        for x, y, h, a, b, e in ((-0.68 * s, 0.05, 2.05, p, r, -s), (0.70 * s, -0.08, 1.60, p2, r2, s)):
            block(im, x, y, 0, 1.36, 1.7, h, a, level, None, (e,) if h < 2 else (-1, 1)); gable(im, x, y, h, 1.7, 1.36, 1.25, b, a, 90, 0.12)
            if not far and h > 2: quad(im, MOVE(x, y, 0), 0.0, 2.12, 0.32, 0.42, 0.99, "window")
            if door: quad(im, MOVE(x, y, 0), 0.24 * e if h > 2 else -0.10 * s, 0, 0.46, 0.76, 0.87, "door")
            if near and h < 2: quad(im, MOVE(x, y, 0), 0.0, 1.66, 0.30, 0.36, 0.99, "window")
    else:
        block(im, 0, 0, 0, 2.2, 1.75, 1.05, p2, level); gable(im, 0, 0, 1.05, 1.75, 2.2, 1.25, r, p2, 90, 0.24)
        if not far: quad(im, MOVE(0, 0, 0), -0.32 * s, 0, 0.95, 0.80, 0.895, "dark")
        if near: quad(im, MOVE(0, 0, 0), 0.68 * s, 0.34, 0.32, 0.34, 0.895, "window"); flatquad(im, -0.32 * s - 0.45, -0.32 * s + 0.45, -1.75, -0.88, 0.07, "deck")
        if near and rich:                                      # a net on its poles
            for x in (0.55, 1.45): post(im, x * s, -1.35, 0, 0.85, "pile", 0.10)
            lie(im, [(1.0 * s - 0.42, -1.36, 0.42), (1.0 * s, -1.36, 0.20), (1.0 * s + 0.42, -1.36, 0.42), (1.0 * s + 0.42, -1.36, 0.82), (1.0 * s - 0.42, -1.36, 0.82)], "net")
    return im


def town_duskpine(level, form, side, tint, rich):
    """Cabins whose roofs come down to the ground: the gable to the street, the long side with a gabled dormer, a small log store with its stacked wood."""
    im = IM("t"); r, r2 = (("roof1", "roof3"), ("roof2", "roof1"), ("roof3", "roof2"))[tint]; s, near, far = side, level == "near", level == "far"; door = near or (rich and not far)
    if form == 0:
        P0 = [(-1.42, -0.02), (0, 3.0), (1.42, -0.02)] if not near else [(-1.48, -0.02), (-0.88, 1.05), (0, 3.0), (0.88, 1.05), (1.48, -0.02)]
        B.sheet(im, P0, -1.15, 1.25, r, "log", None, 0.32)
        if door: quad(im, MOVE(0, 0, 0), -0.26 * s, 0, 0.48, 0.80, 1.03, "door")
        if not far: quad(im, MOVE(0, 0, 0), 0.36 * s, 0.52, 0.34, 0.36, 1.03, "window")
        if near and rich: stack(im, -0.52 * s, 0.55, 1.4, 1.55, 0.38, "stone2")
    elif form == 1:
        w, d, h = 1.30, 1.10, 2.25; e = im.add([(-w, -d, -0.02), (w, -d, -0.02), (w, d, -0.02), (-w, d, -0.02)]); t = im.add([(-w - 0.14, 0, h), (w + 0.14, 0, h)])
        im.face((e[0], e[1], t[1], t[0]), r); im.face((e[2], e[3], t[0], t[1]), r); im.face(im.add([(w, -d * 0.93, 0), (w, d * 0.93, 0), (w, 0, h - 0.2)]), "log"); im.face(im.add([(-w, d * 0.93, 0), (-w, -d * 0.93, 0), (-w, 0, h - 0.2)]), "log")
        x = -0.35 * s; block(im, x, -0.72, 0, 1.05, 0.90, 0.90, "log", level, None, () if far else (-1, 1)); q = im.add([(x - 0.70, -1.32, 0.80), (x, -1.32, 1.72), (x + 0.70, -1.32, 0.80), (x - 0.70, -0.70, 0.80), (x, -0.20, 1.72), (x + 0.70, -0.70, 0.80)])
        im.face((q[0], q[1], q[4], q[3]), r2); im.face((q[2], q[5], q[4], q[1]), r2); im.face(im.add([(x - 0.525, -1.18, 0.88), (x + 0.525, -1.18, 0.88), (x, -1.18, 1.60)]), "log")
        if door: quad(im, MOVE(x, 0, 0), -0.16 * s, 0, 0.44, 0.76, 1.19, "door")
        if not far: quad(im, MOVE(x, 0, 0), 0.02 * s, 0.98, 0.28, 0.26, 1.20, "window")
        if near and rich: stack(im, 0.72 * s, 0.25, 1.75, 1.15, 0.38, "stone2")
    else:
        block(im, 0, 0, 0, 1.55, 1.5, 0.95, "log", level); gable(im, 0, 0, 0.95, 1.5, 1.55, 1.75, r, "log", 90, 0.24)
        if door: quad(im, MOVE(0, 0, 0), 0.0, 0, 0.50, 0.80, 0.77, "door")
        if not far:                                            # the wood, stacked under the eaves
            block(im, 1.25 * s, 0.1, 0, 0.66, 1.15, 0.62, "log2", level, "log2")
            quad(im, MOVE(0, 0, 0), 0.0, 1.12, 0.34, 0.40, 1.01, "window")
    return im


def town_bloodstone(level, form, side, tint, rich):
    """Tall narrow houses of red stone under sharp roofs as dark as wine, one lit window each: a tower house with its annex, a gabled one between thorns of stone, a long one with a corner turret."""
    im = IM("t"); r, r2 = (("night3", "night4"), ("night4", "night5"), ("night5", "night3"))[tint]; w1, w2 = ("night1", "night2") if tint != 1 else ("night2", "night1"); s, near, far = side, level == "near", level == "far"; door = near or (rich and not far)
    if form == 0:
        block(im, -0.25 * s, 0, 0, 1.55, 1.55, 2.25, w1, level); x = -0.25 * s; a = ring(im, x, 0, 1.36, 2.12, 4)
        if near: b = ring(im, x, 0, 0.72, 2.95, 4); around(im, a, b, r); tip(im, b, (x, 0, 4.7), r)
        else: tip(im, a, (x, 0, 4.4), r)
        if not far: block(im, 0.98 * s, 0.15, 0, 0.90, 1.15, 1.15, w2, level, None, (s,) if near else ()); q = im.add([(0.50 * s, -0.55, 1.95), (1.58 * s, -0.55, 1.05), (1.58 * s, 0.85, 1.05), (0.50 * s, 0.85, 1.95)]); im.face(tuple(q) if s > 0 else tuple(reversed(q)), r2)
        if not far: quad(im, MOVE(x, 0, 0), 0.12 * s, 1.22, 0.36, 0.52, 0.79, "window", True)
        if door: quad(im, MOVE(x, 0, 0), -0.28 * s, 0, 0.46, 0.66, 0.79, "door", True)
    elif form == 1:
        block(im, 0, 0, 0, 1.65, 1.75, 1.75, w2, level); gable(im, 0, 0, 1.75, 1.75, 1.65, 2.0, r, w2, 90, 0.16)
        if not far: quad(im, MOVE(0, 0, 0), 0.0, 1.88, 0.34, 0.56, 1.055, "window", True)
        if door: quad(im, MOVE(0, 0, 0), -0.34 * s, 0, 0.46, 0.66, 0.89, "door", True)
        if near and rich:
            for x in (-0.92, 0.92): K.lathe(im, [(0.24, 0.0), (0.0, 3.0)], seg=4, mat=w1, axis_matrix=MOVE(x, -0.90, 0) @ ROT("Z", 45))
    else:
        block(im, 0.22 * s, 0.1, 0, 2.1, 1.35, 1.30, w1, level); gable(im, 0.22 * s, 0.1, 1.30, 2.1, 1.35, 1.65, r, w1, 0, 0.16); x = -1.0 * s
        block(im, x, -0.45, 0, 0.82, 0.82, 2.15, w2, level, None, (-1, 1) if near else ()); a = ring(im, x, -0.45, 0.72, 2.08, 4); tip(im, a, (x, -0.45, 3.85), r2)
        if not far: quad(im, MOVE(x, -0.45, 0), 0.0, 1.30, 0.28, 0.46, 0.43, "window", True)
        if door: quad(im, MOVE(0, 0, 0), 0.45 * s, 0, 0.46, 0.68, 0.595, "door", True)
    return im


def town_highstoneveil(level, form, side, tint, rich):
    """All of stone: walls that lean in under slabs, one great chimney; a long one with its hearth at the end, a round one stepped like a cairn."""
    im = IM("t"); r = ("hutroof", "hutroof2", "hutroof3")[tint]; s, near, far = side, level == "near", level == "far"; door = near or (rich and not far)
    box4 = lambda a, b, z, x=0.0: im.add([(x - a, -b, z), (x + a, -b, z), (x + a, b, z), (x - a, b, z)])
    if form == 0:
        a, b = box4(1.38, 1.18, 0), box4(1.20, 1.02, 1.05); [im.face((a[n], a[(n + 1) % 4], b[(n + 1) % 4], b[n]), "hut1") for n in (0, 1, 3)]
        c, d, e = box4(1.52, 1.30, 0.98), box4(1.52, 1.30, 1.20), box4(0.92, 0.72, 1.55)
        if near: [im.face((c[n], c[(n + 1) % 4], d[(n + 1) % 4], d[n]), "hut2") for n in (0,)]
        around(im, d, e, r); im.face(tuple(e), r); stack(im, 0.05 * s, 0.05, 1.5, 1.05, 0.68, "hut1", level)
        if door: quad(im, MOVE(0, 0, 0), -0.45 * s, 0, 0.48, 0.74, 1.17, "door")
        if not far: quad(im, MOVE(0, 0, 0), 0.48 * s, 0.42, 0.38, 0.36, 1.13, "window")
    elif form == 1:
        a, b = box4(1.55, 0.92, 0), box4(1.42, 0.78, 0.95); [im.face((a[n], a[(n + 1) % 4], b[(n + 1) % 4], b[n]), "hut2") for n in (0, 1, 3)]
        d, e = box4(1.72, 1.05, 0.95), box4(1.22, 0.42, 1.55); around(im, d, e, r); im.face(tuple(e), r)
        if not far: stack(im, 1.10 * s, 0.05, 1.05, 1.25, 0.62, "hut1", level)
        if door: quad(im, MOVE(0, 0, 0), -0.55 * s, 0, 0.48, 0.70, 0.91, "door")
        if not far: quad(im, MOVE(0, 0, 0), 0.40 * s, 0.38, 0.40, 0.34, 0.87, "window")
    else:
        g = 6 if near else 5; a, b, c = ring(im, 0, 0, 1.18, 0, g), ring(im, 0, 0, 1.06, 0.95, g), ring(im, 0, 0, 1.24, 0.90, g); around(im, a, b, "hut1", True)
        if near: d, e = ring(im, 0, 0, 0.80, 1.55, g), ring(im, 0, 0, 0.62, 1.60, g); around(im, c, d, r); tip(im, d, (0, 0, 2.25), "hut2" if tint else "hutroof2")
        else: tip(im, c, (0, 0, 2.1), r)
        d = 1.18 * math.cos(math.pi / g) + 0.02
        if not far: quad(im, MOVE(0, 0, 0), 0.0, 0, 0.48, 0.74, d, "door")
    return im


def town_hollowtors(level, form, side, tint, rich):
    """Slabs laid on each other like the tors, the upper ones wider, a garden on every roof: a broad one with its pear tree, two blocks at two heights, a small tall one with a chimney."""
    im = IM("t"); g1 = ("sod", "sod2", "sod3")[tint]; s, near, far = side, level == "near", level == "far"; door = near; w1, w2 = ("tors1", "tors2") if tint != 1 else ("tors2", "tors1")
    low = (-1, 1) if near else ()                              # the walls under a slab: from afar only the front
    def slab(x, y, z, w, d, h, wall, rim=True, sides=(-1, 1)):
        block(im, x, y, z, w, d, h, wall, level, wall if near and rim else g1, sides)
        if near and rim: flatquad(im, x - w / 2 + 0.17, x + w / 2 - 0.17, y - d / 2 + 0.15, y + d / 2 - 0.15, z + h + 0.03, g1)
    def pear(x, y, z, k=1.0):
        K.lathe(im, [(0.38 * k, 0.0), (0.54 * k, 0.36 * k), (0.0, 0.98 * k)] if near else [(0.50 * k, 0.05), (0.0, 0.98 * k)], seg=5, mat="leaf1", axis_matrix=MOVE(x, y, z + 0.06) @ ROT("Z", 20))
    if form == 0:
        block(im, 0, 0, 0, 2.2, 1.65, 1.05, w1, level, None, low); slab(0, 0, 1.02, 2.65, 2.05, 0.34, w2)
        if not far: pear(0.72 * s, 0.35, 1.36, 0.95)
        if near and rich and tint == 0:
            for k in range(2): flatquad(im, (-0.95 + 0.62 * k) * s - 0.20, (-0.95 + 0.62 * k) * s + 0.20, -0.65, 0.25, 1.44, "herbs")
        if door: quad(im, MOVE(0, 0, 0), -0.45 * s, 0, 0.48, 0.80, 0.845, "door")
        if not far: quad(im, MOVE(0, 0, 0), 0.50 * s, 0.40, 0.38, 0.38, 0.845, "window")
    elif form == 1:
        slab(0.55 * s, -0.1, 0, 1.65, 1.6, 0.95, w1, False, (s,)); block(im, -0.62 * s, 0.1, 0, 1.25, 1.55, 1.55, w2, level, None, low); slab(-0.62 * s, 0.1, 1.53, 1.55, 1.85, 0.30, w1)
        if not far: quad(im, MOVE(-0.62 * s, 0.1, 0), 0.0, 0.85, 0.36, 0.40, 0.795, "window")
        if door: quad(im, MOVE(0.55 * s, -0.1, 0), 0.25 * s, 0, 0.46, 0.72, 0.82, "door")
        if near and rich and tint == 1: flatquad(im, 0.35 * s - 0.05, 0.35 * s + 0.35, -0.6, 0.35, 1.02, "herbs"); flatquad(im, 0.85 * s - 0.05, 0.85 * s + 0.35, -0.6, 0.35, 1.02, "herbs")
    else:
        block(im, 0, 0, 0, 1.45, 1.4, 1.45, w2, level, None, low); slab(0, 0, 1.42, 1.90, 1.80, 0.32, w1, False)
        if door: quad(im, MOVE(0, 0, 0), 0.10 * s, 0, 0.46, 0.80, 0.72, "door")
        if near and rich: stack(im, 0.55 * s, 0.45, 1.70, 0.75, 0.36, w2)
    return im


def town_starpit(level, form, side, tint, rich):
    """Barrels of star iron with turf against their sides: one with its round end to the street, one lying along it with a porch, a small one beside its rain tank."""
    im = IM("t"); r, b2 = (("stariron", "starrust"), ("stariron2", "starrust"), ("stariron3", "stariron"))[tint]; s, near, far = side, level == "near", level == "far"; door = near; m = dict(near=5, mid=4, far=3)[level]
    def barrel(x, y, w, h, l, along=False, z0=0.25):
        A = [math.pi * k / m for k in range(m + 1)]
        def arc(t, f=1.0): return im.add([((x + t, y - w * f * math.cos(a), z0 + h * f * math.sin(a)) if along else (x + w * f * math.cos(a), y + t, z0 + h * f * math.sin(a))) for a in A])
        p, q = arc(-l / 2), arc(l / 2); im.bridge(*((q, p) if along else (p, q)), r, closed=False)
        if along:
            if near:                                           # its ends, which the camera sees only where it stands askew
                a, b = arc(l / 2 - 0.08, 0.96), arc(-l / 2 + 0.08, 0.96); im.face((a[0], a[2], a[3], a[5]), "ironwall"); im.face((b[5], b[3], b[2], b[0]), "ironwall")
        else: im.face(arc(-l / 2 + 0.18, 0.96), "ironwall")
    if form == 0:
        barrel(0, 0, 1.12, 1.55, 2.3)
        for x in (-1, 1):                                      # turf against both sides
            q = im.add([(x * 1.68, -1.05, 0), (x * 1.62, 1.1, 0), (x * 1.06, 1.1, 0.85), (x * 1.06, -1.05, 0.85), (x * 1.06, -1.05, 0)]); im.face(tuple(q[:4]) if x > 0 else tuple(reversed(q[:4])), "sodbank")
        if door: quad(im, MOVE(0, 0, 0), -0.32 * s, 0, 0.52, 0.86, 1.0, "door")
        if not far: quad(im, MOVE(0, 0, 0), 0.40 * s, 0.62, 0.36, 0.34, 1.0, "window")
        if near and rich: stack(im, 0.42 * s, 0.55, 1.4, 1.0, 0.28, "starrust")
    elif form == 1:
        barrel(0, 0.15, 0.95, 1.45, 2.7, True); x = -0.45 * s; block(im, x, -0.72, 0, 0.95, 0.75, 1.02, "ironwall", level, b2 if near else r, (-1, 1) if near else ())
        if door: quad(im, MOVE(x, -0.72, 0), 0, 0, 0.50, 0.80, 0.395, "door")
        if not far: q = im.add([(0.20 if s > 0 else -1.40, -1.25, 0), (1.40 if s > 0 else -0.20, -1.25, 0), (1.35 if s > 0 else -0.24, -0.72, 0.75), (0.24 if s > 0 else -1.35, -0.72, 0.75)]); im.face(q, "sodbank")
        if near and rich and tint: stack(im, 0.75 * s, 0.35, 1.35, 1.05, 0.28, "starrust")
    else:
        barrel(-0.35 * s, 0, 0.88, 1.40, 1.8); x = 1.05 * s
        if near: a, b = ring(im, x, -0.15, 0.56, 0, 5), ring(im, x, -0.15, 0.56, 0.72, 5); around(im, a, b, "ironwall", True); tip(im, b, (x, -0.15, 1.02), r)
        else: block(im, x, -0.15, 0, 0.84, 0.80, 0.80, "ironwall", level, r, ())      # the rain tank
        if not far: quad(im, MOVE(-0.35 * s, 0, 0), 0.0, 0, 0.50, 0.84, 0.74, "door")
    return im


def town_verdigris(level, form, side, tint, rich):
    """Under plates of green copper: one on stilts in the crook of an old tree, a longer one on stilts, a round one built about a trunk."""
    im = IM("t"); r, r2 = (("patina", "patina2"), ("patina2", "patina"), ("patina3", "patina2"))[tint]; s, near, far = side, level == "near", level == "far"; door = near
    def lobe(x, y, z, k, mat, g, way):                          # one of a tree's heads as the town's own trees have them, uneven, its back and its underside left out
        q = lambda n, a, b: k * a * (1 + b * math.sin(2.4 * n + 1.7 * way + k)); low, up = ([(x + q(n, f, 0.10) * math.sin(math.tau * (n + 0.5) / g + way), y - q(n, f, 0.10) * math.cos(math.tau * (n + 0.5) / g + way), z + k * h) for n in range(g)] for f, h in ((1.0, 0.0), (0.68, 0.56)))
        A, C = im.add(low), im.add(up); [im.face((A[n], A[(n + 1) % g], C[(n + 1) % g], C[n]), mat) for n in range(g) if math.cos(math.tau * (n + 1) / g + way) > -0.6]; tip(im, C, (x, y, z + k * 0.84), mat) if near else im.face(tuple(C), mat)
    def crown(x, y, z, k, e):                                    # an old tree's head: the high one, and a lower one that hangs over the roof's edge
        a, b = (("leaf1", "leaf3"), ("leaf3", "leaf1"), ("leaf2", "leaf3"))[tint]; lobe(x, y, z, k, a, 6 if near else 5, 0.25 * e)
        if not far: lobe(x + 0.86 * e * k, y - 0.62 * k, z - 0.60 * k, 0.72 * k, b, 5, 0.75 * e)
    if form < 2:
        x = 0.30 * s if form == 0 else 0.0; w, d = (2.0, 1.5) if form == 0 else (2.5, 1.55); z0 = 0.72 if not far else 0
        if not far: lie(im, [(x - w / 2 - 0.15, -d / 2 - 0.25, 0.55), (x + w / 2 + 0.15, -d / 2 - 0.25, 0.55), (x + w / 2 + 0.15, -d / 2 - 0.25, 0.75), (x - w / 2 - 0.15, -d / 2 - 0.25, 0.75)], "plank"); [post(im, x + e * (w / 2), -d / 2 - 0.2, 0, 0.57, "pile", 0.2) for e in (-1, 1)]
        block(im, x, 0, z0, w, d, 1.57 - z0, "wall1", level, None, (-1, 1) if near else ()); gable(im, x, 0, 1.55, w, d, 1.05, r, r, 0, 0.30, 0.55 if form else 0.45)
        if near and rich: D, h, o = d / 2 + 0.30, 1.05, 0.30; P0 = lambda e, k: (x + e * (w / 2 + 0.30 - (0.55 if form else 0.45) * k), -D * (1 - k) - 0.025, 1.55 - o * h / D + (h + o * h / D) * k + 0.02); lie(im, [P0(-1, 0.0), P0(1, 0.0), P0(1, 0.32), P0(-1, 0.32)], r2)
        if door: quad(im, MOVE(x, 0, 0.72), 0.35 * s, 0, 0.44, 0.68, d / 2 + 0.02, "door")
        if not far: quad(im, MOVE(x, 0, 0.72), -0.42 * s, 0.26, 0.36, 0.34, d / 2 + 0.02, "window")
        if form == 0 and rich and s > 0 and not far: post(im, -1.25 * s, 0.45, 0, 2.4, "bole", 0.42); crown(-1.20 * s, 0.55, 2.35, 1.0, -s)
    else:
        g = 6 if near else 5; a, b, c = ring(im, 0, 0, 1.12, 0, g), ring(im, 0, 0, 1.12, 1.45, g), ring(im, 0, 0, 1.42, 1.32, g); around(im, a, b, "wall2", True); tip(im, c, (0, 0, 2.35), (r, r2) if near else r)
        if rich or s > 0:                                        # two of three have their tree still green, growing out through the roof
            crown(-0.10 * s, 0.1, 2.75, 1.02, s)
        d = 1.12 * math.cos(math.pi / g) + 0.02
        if near: quad(im, MOVE(0, 0, 0), -0.05 * s, 0, 0.48, 0.82, d, "door")
    return im


def town_saffron(level, form, side, tint, rich):
    """The caravans' striped tents, a long one over two poles and a pointed one, and between them low houses of clay with an awning."""
    im = IM("t"); a, b = (("tent1", "tent2"), ("tent3", "tent2"), ("tent4", "tent2"))[tint]; s, near, far = side, level == "near", level == "far"; door = near or (rich and not far)
    if form == 0:
        m = dict(near=5, mid=3, far=3)[level]; z = lambda t: 2.0 - 0.34 * math.sin(math.pi * t); X = lambda k, w: -w / 2 + w * k / m
        T0, E, F = im.add([(X(k, 1.7), 0, z(k / m)) for k in range(m + 1)]), im.add([(X(k, 2.8), -0.98, 0.72) for k in range(m + 1)]), im.add([(X(k, 2.6), -0.86, 0.0) for k in range(m + 1)]); G = im.add([(-1.4, 0.98, 0.5), (1.4, 0.98, 0.5)])
        for k in range(m):
            q = b if k % 2 else a; im.face((E[k], E[k + 1], T0[k + 1], T0[k]), q)
            if near: im.face((F[k], F[k + 1], E[k + 1], E[k]), q)
        if not near: im.face((F[0], F[m], E[m], E[0]), b)
        im.face((T0[0],) + tuple(T0[1:]) + (G[1], G[0]), a)
        for e, t, f in ((E[0], T0[0], G[0]), (E[m], T0[m], G[1])): im.face((f, e, t) if t == T0[0] else (e, f, t), b)
        if not far: im.face(im.add([(0.30 * s - 0.36, -0.93, 0), (0.30 * s + 0.36, -0.93, 0), (0.30 * s, -1.0, 0.72)]), "dark")
        if near and rich: post(im, 0.85 * s, 0, 1.9, 2.75, "pile", 0.1); lie(im, [(0.85 * s, -0.02, 2.72), (0.85 * s, -0.02, 2.38), (0.85 * s + 0.62, -0.02, 2.55)], "pennon")
    elif form == 1:
        g = 6 if near else 5 if not far else 4; p, q, c = ring(im, 0, 0, 1.05, 0, g), ring(im, 0, 0, 1.12, 0.95, g), ring(im, 0, 0, 1.30, 0.88, g); around(im, p, q, b, True)
        if near: d = ring(im, 0, 0, 0.62, 1.75, g); around(im, c, d, (a, b)); tip(im, d, (0, 0, 2.75), (a, b))
        else: tip(im, c, (0, 0, 2.6), (a, b) if g != 5 else (a, b, a, b, b))
        d = 1.10 * math.cos(math.pi / g) + 0.02
        if not far: im.face(im.add([(-0.32, -d, 0), (0.32, -d, 0), (0, -d - 0.02, 0.84)]), "dark")
        if near and tint == 1: post(im, 0, 0, 2.65, 3.35, "pile", 0.1); lie(im, [(0, -0.02, 3.32), (0, -0.02, 2.98), (0.60 * s, -0.02, 3.15)] if s > 0 else [(0, -0.02, 3.32), (0.60 * s, -0.02, 3.15), (0, -0.02, 2.98)], "pennon")
    else:
        w = "wall1" if tint else "wall2"; block(im, 0, 0, 0, 2.2, 1.65, 1.15, w, level, "court"); block(im, -0.55 * s, 0.32, 1.15, 1.0, 0.95, 0.62, w, level, "court") if not far else None
        if near: [lie(im, [(x0, -1.35, 0.72), (x0 + 0.40, -1.35, 0.72), (x0 + 0.40, -0.83, 0.98), (x0, -0.83, 0.98)], b if k % 2 else a) for k, x0 in ((k, 0.40 * s - 0.6 + 0.40 * k) for k in range(3))]
        if door: quad(im, MOVE(0, 0, 0), 0.40 * s, 0, 0.44, 0.74, 0.845, "door")
        if not far: quad(im, MOVE(0, 0, 0), -0.55 * s, 0.46, 0.34, 0.36, 0.845, "window")
    return im


def town_crimson(level, form, side, tint, rich):
    """Hides over poles: a tall cone with its pale band, two small ones side by side, a long low one of three panels."""
    im = IM("t"); h, p = (("hide", "hide2"), ("hide3", "hide2"), ("hide2", "hide"))[tint]; s, near, far = side, level == "near", level == "far"
    def cone(x, y, r, top, g, band):
        a = ring(im, x, y, r, 0, g)
        if band: b, c = ring(im, x, y, r * 0.68, top * 0.34, g), ring(im, x, y, r * 0.46, top * 0.57, g); around(im, a, b, h); around(im, b, c, p); tip(im, c, (x, y, top), h)
        else: tip(im, a, (x, y, top), h)
        if not far: d = r * math.cos(math.pi / g); im.face(im.add([(x - 0.30, y - d - 0.05, 0), (x + 0.30, y - d - 0.05, 0), (x, y - d * 0.60 - 0.05, top * 0.38)]), "dark")
        if near:
            for q in (-0.34, 0.05, 0.36): lie(im, [(x + q * 0.12 - 0.05, y - 0.05, top - 0.22), (x + q * 0.12 + 0.05, y - 0.05, top - 0.22), (x + q + 0.05, y - 0.08, top + 0.55), (x + q - 0.05, y - 0.08, top + 0.55)], "pile")
    if form == 0: cone(0, 0, 1.30, 2.75, 7 if near else 5, True)       # its band at every distance: without it a pale cone is lost on the pale ground
    elif form == 1: cone(-0.55 * s, 0.25, 1.02, 2.15, 6 if near else 5 if not far else 4, False); cone(0.80 * s, -0.30, 0.78, 1.65, 5 if not far else 4, False)
    else:
        m = 3; X = [-1.45 + 2.9 * k / m for k in range(m + 1)]; R, E, G = im.add([(x * 0.86, 0, 1.45 - 0.16 * (abs(x) < 1)) for x in X]), im.add([(x, -1.0, 0.06) for x in X]), im.add([(x, 1.0, 0.0) for x in X])
        for k in range(m): q = p if k == 1 else h; im.face((E[k], E[k + 1], R[k + 1], R[k]), q); im.face((R[k], R[k + 1], G[k + 1], G[k]), q)
        im.face((G[0], E[0], R[0]), h); im.face((E[m], G[m], R[m]), h)
        if not far: im.face(im.add([(0.30 * s - 0.40, -0.98, 0.02), (0.30 * s + 0.40, -0.98, 0.02), (0.30 * s, -0.42, 0.95)]), "dark")
        if near:                                               # hides drying on a frame
            for x in (0.95, 1.75): post(im, x * s, -1.45, 0, 0.95, "pile", 0.1)
            lie(im, [(1.35 * s - 0.32, -1.46, 0.18), (1.35 * s + 0.32, -1.46, 0.18), (1.35 * s + 0.36, -1.46, 0.86), (1.35 * s - 0.36, -1.46, 0.86)], p)
    return im


# ------------------------------------------------------------ what stands in the fountain's or the mill's place
def firebowl(im, x, y, r, level):
    """Cinder Isle's square: a bowl of black stone, the fire in it, where the others have their fountain."""
    K.lathe(im, [(r * 0.72, 0.0), (r, 0.62), (r * 0.74, 0.62), (0.0, 0.40)] if level != "far" else [(r * 0.8, 0.0), (r, 0.6), (0.0, 0.5)], seg=dict(near=9, mid=7, far=5)[level], mat="basalt", axis_matrix=MOVE(x, y, 0.04))
    for dx, dy, q in ((0, 0.05, 1.0), (-0.34, -0.10, 0.62), (0.32, -0.16, 0.55)) if level != "far" else ((0, 0, 1.0),):
        K.lathe(im, [(0.36 * q, 0.0), (0.27 * q, 0.42 * q), (0.0, 1.30 * q)], seg=5 if level == "near" else 4, mat="fire", axis_matrix=MOVE(x + dx * r, y + dy * r, 0.42))


def bottlekiln(im, level):
    """Cinder Isle's edge: the potters' great kiln, a broad drum of pumice under a steep roof of clay that runs up into a black flue, its fire showing at the stoke hole."""
    near, far = level == "near", level == "far"; seg = dict(near=8, mid=7, far=5)[level]; M = MOVE(9.4, 5.6, 0) @ ROT("Z", 180 / seg)
    K.lathe(im, [(1.80, 0.0), (1.76, 1.55)], seg=seg, mat="pumice", axis_matrix=M)
    K.lathe(im, [(2.00, 1.40), (0.50, 3.70)], seg=seg, mat="kiln2", axis_matrix=M)
    K.lathe(im, [(0.62, 3.45), (0.50, 5.10), (0.0, 5.10)], seg=5 if near else 4, mat="basalt", axis_matrix=M)
    if not far: quad(im, MOVE(9.4, 5.6, 0), 0, 0, 1.05, 0.62, 1.72, "fire", True)


def well(im, x, y, r, level):
    """The Deep Desert's square: a walled well in the shade of a striped cloth on posts."""
    K.lathe(im, [(r * 0.72, 0.0), (r * 0.72, 0.55), (r * 0.50, 0.55), (r * 0.50, 0.30)] if level != "far" else [(r * 0.72, 0.0), (r * 0.55, 0.5)], seg=dict(near=9, mid=7, far=5)[level], mat="stone2", axis_matrix=MOVE(x, y, 0.04))
    K.lathe(im, [(r * 0.52, 0.34), (0.0, 0.34)], seg=dict(near=9, mid=7, far=5)[level], mat="pool", axis_matrix=MOVE(x, y, 0.04))
    w, d, h = r * 0.80, r * 0.42, 1.55; q = im.add([(x - w, y + 0.20, h), (x - w / 3, y + 0.20, h - 0.12), (x + w / 3, y + 0.20, h - 0.12), (x + w, y + 0.20, h), (x - w, y + 0.20 + 2 * d, h + 0.55), (x - w / 3, y + 0.20 + 2 * d, h + 0.42), (x + w / 3, y + 0.20 + 2 * d, h + 0.42), (x + w, y + 0.20 + 2 * d, h + 0.55)])
    for n in range(3): im.face((q[n], q[n + 1], q[n + 5], q[n + 4]), "tent2" if n == 1 else "tent1")
    if level != "far":
        for px, py, pz in ((x - w + 0.1, y + 0.24, h), (x + w - 0.1, y + 0.24, h), (x - w + 0.1, y + 0.12 + 2 * d, h + 0.5), (x + w - 0.1, y + 0.12 + 2 * d, h + 0.5)): K.tube(im, [(px, py, 0), (px, py, pz)], 0.08, seg=3, mat="pile", caps=False)


def greattent(im, level):
    """The Deep Desert's edge: the caravans' great tent, striped, a pennant on its pole."""
    g = 8 if level == "near" else 6; at = lambda r, z: im.add([(9.4 + r * math.sin(math.tau * (n + 0.5) / g), 5.6 - r * math.cos(math.tau * (n + 0.5) / g), z) for n in range(g)])
    a, b, e, c, t = at(1.95, 0), at(1.95, 1.25), at(2.15, 1.12), at(0.75, 2.7), im.add([(9.4, 5.6, 4.3)])[0]
    for n in range(g):
        m, q = (n + 1) % g, "tent1" if n % 2 else "tent2"; im.face((e[n], e[m], c[m], c[n]), q); im.face((c[n], c[m], t), q)
        if math.cos(math.tau * m / g) > -0.3: im.face((a[n], a[m], b[m], b[n]), q)
    if level != "far": d = 1.95 * math.cos(math.pi / g) + 0.02; im.face(im.add([(8.95, 5.6 - d, 0), (9.85, 5.6 - d, 0), (9.4, 5.6 - d, 1.1)]), "dark")
    P.flag(im, 9.4, 5.6, 4.1, 1.5, 1.1, level)


def oasis(im, x, y, r, level):
    """The Saffron Expanse's square: a pool of the oasis between two palms, its rim of pale stones."""
    level = "mid" if level == "near" and r < 1.12 else level        # a castle city has the smaller one, and no triangles to spare
    g = dict(near=9, mid=7, far=5)[level]; K.lathe(im, [(r * 1.15, 0.0), (r * 1.10, 0.22), (r * 0.88, 0.22)] if level != "far" else [(r * 1.15, 0.0), (r * 0.9, 0.2)], seg=g, mat="stone2", axis_matrix=MOVE(x, y, 0.04)); K.lathe(im, [(r * 0.90, 0.20), (0.0, 0.20)], seg=g, mat="pool", axis_matrix=MOVE(x, y, 0.04))
    for dx, dy, v, k in ((-1.25, 0.55, 0, 0.55), (1.20, 0.75, 1, 0.48)): im.merge(T.tree("palm", v, "mid" if level == "near" else "far"), MOVE(x + dx * r, y + dy * r, 0) @ Matrix.Scale(k, 4))


def windtower(im, level):
    """The Saffron Expanse's edge: a tall tower of clay that catches the wind and cools the houses, slits at its head."""
    M, near, far = MOVE(9.5, 5.6, 0), level == "near", level == "far"; a, b, c, d = (ring(im, 9.5, 5.6, q, z, 4) for q, z in ((1.55, 0), (1.10, 3.7), (1.28, 3.7), (1.28, 5.1))); around(im, a, b, "wall1"); around(im, c, d, "wall2"); im.face(tuple(d), "court")
    if not far:
        for x in (-0.52, 0.0, 0.52): quad(im, M, x, 3.95, 0.26, 0.80, 0.925, "dark")
        quad(im, M, 0, 0, 0.55, 0.90, 1.115, "door", True)


def amberpost(im, x, y, r, level):
    """The Crimson Divide's square, after the town's name: a tall post in a ring of stones, a great piece of amber at its head."""
    g = dict(near=8, mid=6, far=5)[level]; K.lathe(im, [(r * 0.95, 0.0), (r * 0.80, 0.42), (r * 0.45, 0.42)] if level != "far" else [(r * 0.95, 0.0), (0.0, 0.4)], seg=g, mat="stone2", axis_matrix=MOVE(x, y, 0.04))
    if level != "far": K.lathe(im, [(r * 0.45, 0.42), (0.0, 0.40)], seg=g, mat="hide", axis_matrix=MOVE(x, y, 0.04))
    K.tube(im, [(x, y, 0.1), (x, y, 3.1)], [0.24, 0.17], seg=5 if level == "near" else 3, mat="pile", caps=False); T.gem(im, (x, y, 3.55), 0.62, "window")
    if level == "near":
        for z, m in ((1.15, "hide2"), (2.05, "hide")): K.lathe(im, [(0.30, z), (0.28, z + 0.30)], seg=5, mat=m, axis_matrix=MOVE(x, y, 0))


def counciltent(im, level):
    """The Crimson Divide's edge: the council's great tent of hides, two pale bands, its poles high above it."""
    near, far = level == "near", level == "far"; g = 8 if near else 7 if not far else 5; x, y = 9.4, 5.5; A = [ring(im, x, y, r, z, g) for r, z in (((2.15, 0), (1.62, 1.15), (1.28, 1.90), (0.86, 2.85), (0.64, 3.35)) if not far else ((2.15, 0),))]
    for k, (a, b) in enumerate(zip(A, A[1:])): around(im, a, b, "hide2" if k % 2 else "hide")
    tip(im, A[-1], (x, y, 4.8), "hide")
    if not far: d = 2.15 * math.cos(math.pi / g); lie(im, [(x - 0.55, y - d - 0.04, 0), (x + 0.55, y - d - 0.04, 0), (x, y - d * 0.60 - 0.04, 1.75)], "dark")
    for q in (-0.75, -0.25, 0.30, 0.80) if not far else (): lie(im, [(x + q * 0.12 - 0.07, y - 0.05, 4.4), (x + q * 0.12 + 0.07, y - 0.05, 4.4), (x + q + 0.07, y - 0.1, 5.9), (x + q - 0.07, y - 0.1, 5.9)], "pile")


def marshlantern(im, x, y, r, level):
    """The Gloamfen's square: the great lantern that shows the way in the fog, on its post over a stone step."""
    g = dict(near=8, mid=6, far=5)[level]; K.lathe(im, [(r, 0.0), (r * 0.92, 0.28), (r * 0.60, 0.28), (r * 0.52, 0.55), (0.0, 0.55)] if level != "far" else [(r, 0.0), (0.0, 0.5)], seg=g, mat="stone2", axis_matrix=MOVE(x, y, 0.04))
    K.tube(im, [(x, y, 0.5), (x, y, 2.5)], 0.17, seg=5 if level == "near" else 3, mat="pile", caps=False); c = 6 if level == "near" else 4
    K.lathe(im, [(0.34, 2.45), (0.80, 2.70), (0.62, 3.75)] if level != "far" else [(0.7, 2.45), (0.6, 3.75)], seg=c, mat="window", axis_matrix=MOVE(x, y, 0)); K.lathe(im, [(0.74, 3.70), (0.0, 4.15)], seg=c, mat="pile", axis_matrix=MOVE(x, y, 0))


def greatcairn(im, x, y, r, level):
    """The High Stoneveil's square, after the town's name: the great cairn at which travellers rest."""
    near = level == "near"; g = 6 if near else 5; full = level != "far"
    for k, (q, z, h, m) in enumerate(((1.15, 0.0, 0.55, "hut2"), (0.92, 0.52, 0.55, "hut1"), (0.72, 1.05, 0.48, "hut2"), (0.50, 1.50, 0.50, "hut1")) if level != "far" else ((1.0, 0.0, 1.1, "hut1"), (0.6, 1.0, 1.2, "hut2"))):
        K.lathe(im, ([(r * q * 0.94, z), (r * q, z + h * 0.5), (r * q * 0.72, z + h)] if near and k < 3 else [(r * q, z), (r * q * 0.75, z + h)]) + ([(0.0, z + h)] if k == 3 or not full else []), seg=g, mat=m, axis_matrix=MOVE(x + r * (0.0, 0.12, -0.06, 0.10)[k], y + r * (0.0, 0.05, 0.10, 0.02)[k], 0.04) @ ROT("Z", 23 * k))


def beacon(im, level):
    """The High Stoneveil's edge: the squat beacon tower whose fire shows the pass when the snow drives."""
    near, far = level == "near", level == "far"; g = 8 if near else 6 if not far else 5; M = MOVE(9.5, 5.6, 0)
    K.lathe(im, [(1.75, 0.0), (1.30, 2.9), (1.62, 3.15), (1.62, 3.6), (1.20, 3.6)] if near else [(1.75, 0.0), (1.30, 3.0), (1.6, 3.5), (0.0, 3.4)], seg=g, mat="hut1", axis_matrix=M @ ROT("Z", 180 / g))
    if near: K.lathe(im, [(1.20, 3.58), (0.0, 3.50)], seg=g, mat="hut2", axis_matrix=M @ ROT("Z", 180 / g))
    for dx, dy, q in ((0, 0, 1.0), (-0.45, -0.25, 0.6), (0.45, -0.3, 0.55))[:3 if near else 1 if far else 2]: K.lathe(im, [(0.62 * q, 3.3), (0.46 * q, 3.3 + 0.75 * q), (0.0, 3.3 + 2.1 * q)], seg=5 if near and q == 1.0 else 4, mat="fire", axis_matrix=MOVE(9.5 + dx, 5.6 + dy, 0))
    if not far: quad(im, M, 0, 0, 0.62, 1.0, 1.72 * math.cos(math.pi / g) + 0.02, "door", True)


def redfountain(im, x, y, r, level):
    """The Bloodstone Coast's square: the fountain as everywhere, its water that of the region's pools (GM4-126), so of their slot."""
    one = IM("t"); P.fountain(one, x, y, r, level); one.m = ["pool2" if slot == "pool" else slot for slot in one.m]; im.merge(one, Matrix.Identity(4))


COL = dict(terrace=("#fbf8f0", "#c9cfd6"),                     # the Low City's flat roofs, its walls' white until snow lies on them
           goat3=("#6b4c40", "#432e2b"), thatch2=("#b99c62", "#836a42"), thatch3=("#a9a468", "#767348"), shingle3=("#5d8f3e", "#3c632c"), reedroof2=("#c0a868", "#877246"), reedroof3=("#8f8a62", "#625e44"),
           paint2=("#efc667", "#b98f43"), paint3=("#e9ede6", "#a9b5b8"), night4=("#5a3350", "#351e34"), night5=("#6e2a36", "#431823"), hutroof2=("#cdd4de", "#929cac"), hutroof3=("#d9d3c6", "#9d978e"),
           sod2=("#b3c35e", "#808c44"), sod3=("#83b06a", "#5a7f4b"), stariron2=("#a9b6c2", "#6c7a89"), stariron3=("#77879d", "#48566a"), patina3=("#3f9b8c", "#26685f"), tent3=("#d9683f", "#97432f"), tent4=("#4f9fa6", "#336c76"), hide3=("#b95a40", "#7d382f"))

# Each region's houses, and what stands on its square and at the edge of its town where that isn't the fountain and the windmill (GM4-106, GM4-107, GM4-122 to GM4-126).
HOUSES = {"alder-vale": town_vale, "stoneveil-foothills": town_foothills, "stormwake-hills": town_stormwake, "sunward-coast": town_sunward, "verdant-reach": town_verdant, "gloamfen-marsh": town_gloamfen,
          "saffron-expanse": town_saffron, "high-stoneveil": town_highstoneveil, "cinder-isle": town_cinder, "crimson-divide": town_crimson, "deep-desert": town_desert, "hollow-tors": town_hollowtors,
          "starpit-plain": town_starpit, "low-city": town_lowcity, "mirrormere-basin": town_mirrormere, "duskpine-forest": town_duskpine, "bloodstone-coast": town_bloodstone, "verdigris-jungle": town_verdigris}
SQUARES = {"cinder-isle": firebowl, "deep-desert": well, "saffron-expanse": oasis, "crimson-divide": amberpost, "high-stoneveil": greatcairn, "gloamfen-marsh": marshlantern, "bloodstone-coast": redfountain}
EDGES = {"cinder-isle": bottlekiln, "deep-desert": greattent, "saffron-expanse": windtower, "crimson-divide": counciltent, "high-stoneveil": beacon}


def settlement(kind, region, level):
    """A region's town or castle city: the approved plan, its houses the region's own, neighbours as different in form and shade as they can be."""
    rnd, done = random.Random(dict(town=5, castle=9)[kind]), []

    def home(im, x, y, w, d, roof, angle, tall, lv, wall, chimney, storey):
        near = sorted(done, key=lambda q: (q[0] - x) ** 2 + (q[1] - y) ** 2)[:3]
        ways = [(f, t) for f in range(3) for t in range(3)]; rnd.shuffle(ways)
        f, t = min(ways, key=lambda q: sum((q[0] == n[2]) * 2 + (q[1] == n[3]) for n in near) + 0.6 * sum(n[2] == q[0] for n in done) / (1 + len(done)))
        done.append((x, y, f, t))
        im.merge(HOUSES[region](lv, f, rnd.choice((-1, 1)), t, chimney), MOVE(x, y, 0) @ ROT("Z", angle) @ Matrix.Scale(w / 2.5 if kind == "town" else w / 2.45, 4))

    square = SQUARES.get(region, P.fountain)
    return P.town(level, home, square, EDGES.get(region, P.mill)) if kind == "town" else P.castle(level, home, square)


# The regions with a town, and those with a castle city; the Stoneveil Summit and the Ancient Battlefield have neither.
TOWNS = ("alder-vale", "stoneveil-foothills", "stormwake-hills", "sunward-coast", "verdant-reach", "gloamfen-marsh", "saffron-expanse", "high-stoneveil", "cinder-isle", "crimson-divide", "deep-desert", "hollow-tors", "starpit-plain", "low-city")
CASTLES = ("alder-vale", "stoneveil-foothills", "stormwake-hills", "sunward-coast", "verdant-reach", "gloamfen-marsh", "saffron-expanse", "mirrormere-basin", "duskpine-forest", "bloodstone-coast", "verdigris-jungle", "hollow-tors", "starpit-plain", "low-city")
SETTLEMENTS = {**{f"town-{r}": lambda level, r=r: settlement("town", r, level) for r in TOWNS}, **{f"castle-city-{r}": lambda level, r=r: settlement("castle", r, level) for r in CASTLES}}
MILLS = tuple(f"town-{r}" for r in TOWNS if r not in EDGES)      # the towns whose windmill turns its sails
