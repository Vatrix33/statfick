# mapplaces.py: the map's towns, sites and vehicles (GM4 step C6): two shared settlements (GM4-2), three sites after the old icons (GM4-2b), the ferry and the caravan's wagon.
# Units as maptrees.py. At the closest zoom a unit is about 8 device px, so nothing smaller than 0.25 is built. place(name, level) gives an IM; colours by slot, a region sets its own (GM4-39).
import math, os, random, sys
sys.path.insert(0, os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "weapon-parts")))   # itemkit: step 9's kit
from mathutils import Matrix, Vector
import itemkit as K
from itemkit import IM, MOVE, ROT
import maptrees as T

COL = dict(wall1=("#fff1d6", "#cdb491"), wall2=("#f6dfb6", "#bf9f74"), beam=("#8a5a3a", "#583622"), roof1=("#e8674a", "#a93c34"), roof2=("#f08a4b", "#b4552f"), roof3=("#d9584f", "#96313a"),
           stone=("#e2ddd0", "#a39d98"), stone2=("#c9c4ba", "#8d8889"), spire=("#5f86c4", "#3a5590"), spire2=("#7097d2", "#46629f"), flag=("#ffcf4a", "#d08f2a"), door=("#7c4a2e", "#4c2c1c"),
           court=("#ecdcb2", "#c4ac7c"), green=("#a9d15a", "#7da640"), pool=("#8fdcf2", "#58a9d2"),
           marble=("#fbf6ea", "#c6bccb"), gold=("#ffd257", "#d18f2c"), talos=("#d8434a", "#93283a"), storm=("#4d5f9e", "#2f3b70"), slate=("#7d8496", "#525a70"),
           dome=("#7a62c4", "#4d3c8e"), dome2=("#9a84e0", "#6552ab"), brick=("#b9654a", "#7e3d34"), soot=("#5d5560", "#38323e"), copper=("#d98a4e", "#9a5530"), iron=("#8f95a3", "#5d6272"),
           plank=("#b98352", "#7c5232"), hull=("#9b5f3a", "#643822"), sail=("#fffaf0", "#cfc3b0"), sail2=("#ee5a4a", "#a8323a"), canvas=("#fff4dc", "#cdb896"), ox=("#b07848", "#754a2e"), ox2=("#efe0c6", "#b59f86"), horn=("#f3ead6", "#c0b296"))
GLOW = dict(window=("#ffe28a", "#ffc95a", ("#ffca5a", 0.8)), star=("#c8f2ff", "#7fd0ff", ("#8fdcff", 1.5)), fire=("#ffd35a", "#ff7a28", ("#ff8a2a", 1.6)), bolt=("#fff3a8", "#ffd23e", ("#ffd94a", 1.4)))
# A region's stone, plaster and tile (GM4-39): what isn't named stays as above, which is the Alder Vale's.
LOOKS = dict(
    vale={},
    mountain=dict(green=("#9fc3a0", "#6d9382"), leaf1=("#6fae8f", "#437a70"), leaf2=("#62a084", "#3b6d66"), leaf3=("#83bd98", "#528a78"), roof1=("#6f8ba8", "#455a76"), roof2=("#7f9ab5", "#526a86"), roof3=("#5f7894", "#3b4e68"), wall1=("#ece4d6", "#b3a798"), wall2=("#d8cdbd", "#9f9284"), stone=("#d3d6dc", "#969caa"), stone2=("#b8bcc6", "#7f8694"), spire=("#c2574a", "#863436"), spire2=("#d46a58", "#96403e"), court=("#d9d7d0", "#a9a7a6")),
    forest=dict(roof1=("#5aa34c", "#356f38"), roof2=("#ecc56a", "#b08a3e"), roof3=("#76b556", "#497f3d"), wall1=("#eeddb4", "#b89c70"), wall2=("#d6b987", "#997c52"), stone=("#d8d3bd", "#98927f"), spire=("#3f8f6c", "#256048"), spire2=("#54a47d", "#327357"), court=("#d9cf9c", "#a99d68")),
    desert=dict(green=("#d3c06a", "#a68f48"), leaf1=("#a9b84f", "#748038"), leaf2=("#9aaa48", "#677333"), leaf3=("#bcc55c", "#848c42"), roof1=("#f4dca6", "#c6a368"), roof2=("#e9c98a", "#b88f55"), roof3=("#f8e6bc", "#cfb07a"), wall1=("#f6e2b8", "#c9a874"), wall2=("#e8c991", "#b68f5c"), stone=("#f0d7a4", "#bd9a65"), stone2=("#dcbd85", "#a5814f"), spire=("#35a3a8", "#1f6c7a"), spire2=("#4cb8b8", "#2c7f8a"), court=("#f7e8c4", "#d1b684")),
    coast=dict(green=("#bfdc78", "#8fb45a"), roof1=("#4f9fc8", "#2f6a94"), roof2=("#e8674a", "#a93c34"), roof3=("#62b1d4", "#3c7ba4"), wall1=("#ffffff", "#c9d3de"), wall2=("#fdf0d8", "#ccb997"), stone=("#f0ece2", "#b3aeb0"), spire=("#e87a4c", "#ac4a36"), spire2=("#f28f5a", "#ba5a3e")),
    dark=dict(green=("#7f8268", "#585a50"), leaf1=("#8b6a9c", "#584268"), leaf2=("#7a5d8c", "#4c395c"), leaf3=("#9c7aa9", "#665076"), roof1=("#5c4b78", "#382c50"), roof2=("#6c5a88", "#44365e"), roof3=("#7a3f56", "#4c2438"), wall1=("#cdc3cf", "#8d8296"), wall2=("#b3a8ba", "#776b84"), stone=("#a9a5b5", "#6e6a80"), stone2=("#8f8a9e", "#585369"), spire=("#7d2f45", "#4c1b2c"), spire2=("#8f3b50", "#5a2436"), court=("#bdb4be", "#857c8a")))


# Winter: snow lies on roofs, streets and the green; spires keep their colour, so a city's look stays readable from afar.
SNOW = dict(roof1=("#ffffff", "#b9cbe2"), roof2=("#f6faff", "#aec2dc"), roof3=("#ffffff", "#c2d2e6"), court=("#e6e9ee", "#b3bfd0"), green=("#f4f8fd", "#bccce0"), slate=("#f6faff", "#aec2dc"), talos=("#ffffff", "#bccde4"), dome=("#a99be0", "#6f63ae"))


def box(im, x, y, z, w, d, h, mat, angle=0.0, top=None, open_top=False):
    one = IM("b")
    a = one.add([(-w / 2, -d / 2, 0), (w / 2, -d / 2, 0), (w / 2, d / 2, 0), (-w / 2, d / 2, 0)])
    b = one.add([(-w / 2, -d / 2, h), (w / 2, -d / 2, h), (w / 2, d / 2, h), (-w / 2, d / 2, h)])
    one.bridge(a, b, mat)
    if not open_top:
        one.face(b, top or mat)
    im.merge(one, MOVE(x, y, z) @ ROT("Z", angle))


def gable(im, x, y, z, w, d, h, mat, wall, angle=0.0, over=0.2, hip=0.0):
    """A pitched roof, its ridge along x; over: how far the eaves stand out; hip: how far the ridge's ends draw in."""
    one, W, D = IM("g"), w / 2 + over, d / 2 + over
    e = one.add([(-W, -D, -over * h / D), (W, -D, -over * h / D), (W, D, -over * h / D), (-W, D, -over * h / D)])
    r = one.add([(-W + hip, 0, h), (W - hip, 0, h)])
    one.face((e[0], e[1], r[1], r[0]), mat)
    one.face((e[2], e[3], r[0], r[1]), mat)
    one.face((e[1], e[2], r[1]), mat if hip else wall)
    one.face((e[3], e[0], r[0]), mat if hip else wall)
    im.merge(one, MOVE(x, y, z) @ ROT("Z", angle))


def quad(im, M, x, z, w, h, d, mat, arch=False):
    """A door or window on a front that looks south at y = -d."""
    pts = [(x - w / 2, -d, z), (x + w / 2, -d, z), (x + w / 2, -d, z + h)] + ([(x, -d, z + h + w * 0.55)] if arch else []) + [(x - w / 2, -d, z + h)]
    im.face(im.add([M @ Vector(p) for p in pts]), mat)


def house(im, x, y, w, d, roof, angle, tall, level, wall="wall1", chimney=True, storey=False):
    h = 1.15 * tall
    M = MOVE(x, y, 0) @ ROT("Z", angle)
    box(im, x, y, 0, w, d, h, wall, angle, open_top=True)
    if storey and level == "near":                             # an upper floor of beams that stands out over the street
        box(im, x, y, h, w + 0.24, d + 0.24, 0.85, "wall2" if wall == "wall1" else "wall1", angle, open_top=True)
        box(im, x, y, h - 0.02, w + 0.28, d + 0.28, 0.13, "beam", angle)
        quad(im, M, -w * 0.20, h + 0.28, 0.32, 0.36, d / 2 + 0.14, "window")
        quad(im, M, w * 0.22, h + 0.28, 0.32, 0.36, d / 2 + 0.14, "window")
        h += 0.85
    elif storey:
        box(im, x, y, h, w + 0.2, d + 0.2, 0.85, "wall2" if wall == "wall1" else "wall1", angle, open_top=True)
        h += 0.85
    gable(im, x, y, h, w, d, 0.62 * d, roof, wall, angle, 0.2 if level != "far" else 0.1)
    if level != "far":
        quad(im, M, -w * 0.16, 0, 0.42, 0.72, d / 2 + 0.02, "door")
        quad(im, M, w * 0.24, 0.42, 0.34, 0.36, d / 2 + 0.02, "window")
    if chimney and level == "near":
        c = M @ Vector((w * 0.26, d * 0.18, 0))
        box(im, c.x, c.y, h + 0.15, 0.34, 0.34, 0.62 * d + 0.15, "stone2", angle)


def tower(im, x, y, r, h, roof, level, top=None, stone="stone", crown=False):
    seg = dict(near=10, mid=7, far=5)[level]
    prof = [(r * 1.10, 0.0), (r, h * 0.16), (r, h * 0.80), (r * 1.24, h * 0.88), (r * 1.24, h)] if level == "near" else [(r * 1.05, 0.0), (r, h * 0.82), (r * 1.2, h)] if level == "mid" else [(r, 0.0), (r * 1.1, h)]
    K.lathe(im, prof + [(0.0, h)], seg=seg, mat=stone, axis_matrix=MOVE(x, y, 0))
    if crown:
        for k in range(6 if level == "near" else 0):
            a = 2 * math.pi * k / 6
            box(im, x + r * 1.05 * math.cos(a), y + r * 1.05 * math.sin(a), h, 0.42, 0.34, 0.45, stone, math.degrees(a) + 90)
    if roof:
        K.lathe(im, [(0.0, 0.0), (r * 1.34, -0.10), (r * 0.62, (top or r * 2.9) * 0.46), (0.0, top or r * 2.9)] if level == "near" else [(0.0, 0.0), (r * 1.34, -0.10), (0.0, top or r * 2.9)], seg=seg, mat=roof, axis_matrix=MOVE(x, y, h))


def flag(im, x, y, z, h, w, level, mat="flag"):
    if level == "far":
        return
    K.tube(im, [(x, y, z), (x, y, z + h)], 0.09, seg=4, mat="beam", caps=False)
    ids = im.add([(x, y - 0.05, z + h), (x + w, y - 0.05, z + h - w * 0.10), (x + w * 0.72, y - 0.05, z + h - w * 0.32), (x + w, y - 0.05, z + h - w * 0.56), (x, y - 0.05, z + h - w * 0.52)])
    im.face(ids, mat)


def plaza(im, rx, ry, level, mat="court", seg=None):
    n = seg or dict(near=40, mid=24, far=14)[level]
    ring = im.add([(rx * math.cos(2 * math.pi * k / n), ry * math.sin(2 * math.pi * k / n), 0.04) for k in range(n)])
    im.fan(ring, (0, 0, 0.04), mat)


def fountain(im, x, y, r, level):
    K.lathe(im, [(r, 0.0), (r, 0.42), (r * 0.78, 0.42), (r * 0.78, 0.24), (0.0, 0.24)], seg=dict(near=10, mid=8, far=5)[level], mat="stone2", axis_matrix=MOVE(x, y, 0.04), mats=["stone2", "stone2", "stone2", "pool"] if False else None)
    n = 8
    ring = im.add([(x + r * 0.76 * math.cos(2 * math.pi * k / n), y + r * 0.76 * math.sin(2 * math.pi * k / n), 0.34) for k in range(n)])
    im.fan(ring, (x, y, 0.34), "pool")
    if level == "near":
        K.lathe(im, [(0.16, 0.0), (0.14, 0.9), (0.42, 1.05), (0.0, 1.2)], seg=6, mat="stone", axis_matrix=MOVE(x, y, 0.3))


def leafy(im, x, y, v, size, level):
    im.merge(T.tree("broad", v, "mid" if level == "near" else "far"), MOVE(x, y, 0) @ Matrix.Scale(size, 4))


def scatter(rnd, count, R, S, inner, gap, keep=lambda x, y: True):
    out, tries = [], 0
    while len(out) < count and tries < 9000:
        tries += 1
        a, r = rnd.uniform(0, 2 * math.pi), inner + (R - inner) * math.sqrt(rnd.random())
        x, y = r * math.cos(a), r * S * math.sin(a)
        if keep(x, y) and not any((x - u) ** 2 + ((y - v) * 1.25) ** 2 < gap ** 2 for u, v in out):
            out.append((x, y))
    return sorted(out, key=lambda p: -p[1])


def mill(im, level):
    """The town's windmill at the edge."""
    K.lathe(im, [(1.45, 0.0), (1.02, 3.6), (0.0, 3.6)], seg=dict(near=9, mid=7, far=5)[level], mat="wall1", axis_matrix=MOVE(9.6, 5.6, 0))
    K.lathe(im, [(1.36, -0.05), (0.0, 1.6)], seg=dict(near=9, mid=7, far=5)[level], mat="roof2", axis_matrix=MOVE(9.6, 5.6, 3.6))
    c = Vector((9.6, 4.35, 3.75))
    for k in range(4):
        t = math.radians(24 + 90 * k)
        dd, s = Vector((math.sin(t), 0, math.cos(t))), Vector((math.cos(t), 0, -math.sin(t)))
        im.face(im.add([c + dd * 0.5, c + dd * 2.9, c + dd * 2.9 + s * 0.85, c + dd * 0.5 + s * 0.65]), "sail")


def town(level, home=house, square=fountain, edge=mill):
    """A market town: houses round a square with a fountain, the chapel with its bell tower, a mill at the edge, a hedge and the road's way through. A region's own (maptowns.py): home builds its houses, square and edge what stands in the fountain's and the mill's place."""
    im, rnd, S = IM("town-" + level), random.Random(21), 0.82
    plaza(im, 13.2, 10.8, level)
    spots = scatter(rnd, 25, 12.0, S, 4.6, 2.85, lambda x, y: abs(y + 0.3) > 1.35 and not (-4.8 < x < 1.6 and 0.6 < y < 5.4) and math.hypot(x - 9.5, y - 5.6) > 2.6)
    for i, (x, y) in enumerate(spots):
        w, d, a = rnd.uniform(2.3, 2.9), rnd.uniform(1.6, 1.95), rnd.uniform(-13, 13)
        home(im, x, y, w, d, f"roof{rnd.choice((1, 1, 2, 3))}", a, rnd.uniform(0.95, 1.15), level, rnd.choice(("wall1", "wall1", "wall2")), rnd.random() < 0.6, i % 4 == 0)
    square(im, 1.9, -0.1, 1.15, level)
    # the chapel
    box(im, -1.2, 3.0, 0, 4.0, 2.3, 2.1, "wall1", open_top=True)
    gable(im, -1.2, 3.0, 2.1, 4.0, 2.3, 1.7, "spire", "wall1")
    box(im, -3.5, 2.9, 0, 1.7, 1.7, 4.3, "stone")
    K.lathe(im, [(1.42, -0.1), (0.0, 3.3)], seg=4, mat="spire", axis_matrix=MOVE(-3.5, 2.9, 4.3) @ ROT("Z", 45))
    if level != "far":
        M = MOVE(-1.2, 3.0, 0)
        for x in (-0.9, 0.2, 1.3): quad(im, M, x, 0.7, 0.36, 0.75, 1.17, "window", True)
        quad(im, MOVE(-3.5, 2.9, 0), 0, 0, 0.7, 1.1, 0.87, "door", True)
        quad(im, MOVE(-3.5, 2.9, 0), 0, 2.9, 0.62, 0.65, 0.87, "door", True)
        T.gem(im, (-3.5, 2.9, 7.75), 0.22, "flag")
    edge(im, level)
    # gardens: trees in the gaps and at the rim
    for i, (x, y, v, k) in enumerate(((-12.2, 3.6, 0, 0.78), (-11.6, -4.8, 2, 0.72), (6.6, 8.2, 1, 0.75), (-5.6, 8.6, 0, 0.70), (11.6, -4.6, 0, 0.80), (3.9, 3.2, 1, 0.55), (-6.2, -8.4, 1, 0.70), (5.2, -8.8, 2, 0.70))):
        if level != "far" or i < 5: leafy(im, x, y, v, k, level)
    return im


def wall_ring(im, R, S, level, h=2.8, t=0.62):
    n = dict(near=64, mid=32, far=16)[level]
    rings = [im.add([(r * math.cos(2 * math.pi * k / n), r * S * math.sin(2 * math.pi * k / n), z) for k in range(n)]) for r, z in ((R + t, 0.0), (R + t, h), (R - t, h), (R - t, 0.0))]
    for a, b in zip(rings, rings[1:]):
        im.bridge(a, b, "stone")
    if level == "near":
        for k in range(0, n):
            a = 2 * math.pi * (k + 0.5) / n
            box(im, (R + t * 0.5) * math.cos(a), (R + t * 0.5) * S * math.sin(a), h, 0.95, 0.42, 0.55, "stone", math.degrees(math.atan2(S * math.cos(a), -math.sin(a))))


def castle(level, home=house, square=fountain):
    """A castle city: a ring wall with eight towers and a gatehouse to the south, houses in it, the keep on its mound with four towers and a banner. home, square: as the town's."""
    im, rnd, R, S = IM("castle-" + level), random.Random(11), 20.5, 0.82
    plaza(im, R, R * S, level)
    wall_ring(im, R, S, level)
    homes = scatter(rnd, 58, R - 2.2, S, 7.9, 2.62, lambda x, y: not (abs(x) < 1.7 and y < 0) and not (abs(x - 9.4) < 2.6 and abs(y + 5.2) < 2.4))
    for i, (x, y) in enumerate(homes):
        home(im, x, y, rnd.uniform(2.1, 2.7), rnd.uniform(1.55, 1.9), f"roof{rnd.choice((1, 1, 2, 3))}", rnd.uniform(-14, 14), rnd.uniform(0.95, 1.2), level if level != "near" or i % 3 else "near", rnd.choice(("wall1", "wall1", "wall2")), rnd.random() < 0.5, i % 5 == 0)
    square(im, 9.4, -5.2, 1.1, level)
    seg = dict(near=28, mid=18, far=10)[level]
    K.lathe(im, [(7.0, 0.02), (6.0, 1.05), (0.0, 1.05)], seg=seg, mat="green", axis_matrix=Matrix.Diagonal((1, S, 1, 1)))
    k = IM("keep")
    box(k, 0, 0.4, 0, 6.4, 4.2, 4.6, "stone")
    if level == "near":
        for i in range(6): box(k, -2.75 + 1.1 * i, -1.55, 4.6, 0.55, 0.36, 0.5, "stone")
    box(k, 0, 1.0, 4.6, 3.6, 2.6, 2.6, "stone2")
    K.lathe(k, [(2.62, -0.1), (0.0, 3.4)], seg=4, mat="spire", axis_matrix=MOVE(0, 1.0, 7.2) @ Matrix.Diagonal((1.0, 0.8, 1, 1)) @ ROT("Z", 45))
    for x, y, h in ((-3.2, -1.7, 6.6), (3.2, -1.7, 6.6), (-3.2, 2.5, 8.2), (3.2, 2.5, 8.2)):
        tower(k, x, y, 1.0, h, "spire2" if y < 0 else "spire", level)
    M = MOVE(0, 0, 0)
    quad(k, M, 0, 0, 1.5, 1.7, 1.72, "door", True)
    if level != "far":
        for x in (-1.9, 1.9): quad(k, M, x, 2.4, 0.5, 0.95, 1.72, "window", True)
        quad(k, MOVE(0, 1.0, 0), 0, 5.4, 0.7, 0.9, 1.32, "window", True)
    flag(k, 0, 1.0, 10.4, 2.6, 2.4, level)
    im.merge(k, MOVE(0, 0.4, 1.05))
    ids = im.add([(sx * w, y, z) for y, z, w in ((-6.15, 0.08, 1.1), (-4.75, 1.22, 0.95), (-1.3, 1.12, 0.9)) for sx in (-1, 1)])   # the way up to the keep
    im.face((ids[0], ids[1], ids[3], ids[2]), "court"); im.face((ids[2], ids[3], ids[5], ids[4]), "court")
    for x, y, v, q in ((-4.6, -1.6, 0, 0.62), (4.7, -1.2, 1, 0.62), (-4.4, 2.2, 2, 0.55), (-15.5, 7.4, 1, 0.75), (13.6, 8.8, 0, 0.75), (-9.6, -10.6, 2, 0.70), (12.4, -8.8, 1, 0.70), (6.4, 13.2, 0, 0.7)):
        z = 1.0 if math.hypot(x, y / S) < 6 else 0.0
        if level != "far" or z == 0.0: im.merge(T.tree("broad", v, "mid" if level == "near" else "far"), MOVE(x, y, z) @ Matrix.Scale(q, 4))
    for i in range(8):
        a = 2 * math.pi * (i + 0.5) / 8 - math.pi / 2
        tower(im, R * math.cos(a), R * S * math.sin(a), 1.6, 5.2, "spire" if i % 2 else "spire2", level, 3.6)
    y = -R * S - 0.1                                           # the gatehouse
    for x in (-2.3, 2.3): tower(im, x, y, 1.2, 5.0, "spire", level, 3.0)
    box(im, 0, y, 0, 3.3, 1.8, 3.9, "stone")
    if level == "near":
        for i in range(3): box(im, -1.0 + i, y - 0.75, 3.9, 0.5, 0.3, 0.45, "stone")
    quad(im, MOVE(0, y, 0), 0, 0, 1.9, 1.7, 0.92, "door", True)
    if level != "far":
        flag(im, -2.3, y, 8.0, 1.5, 1.3, level); flag(im, 2.3, y, 8.0, 1.5, 1.3, level)
    return im


def church(level):
    """The Church of Talos (the old icon: a spired chapel): a white cathedral with gilded roofs, its great spire carrying the god's bolt, on a round terrace with braziers."""
    im = IM("church-" + level)
    n = dict(near=8, mid=8, far=6)[level]
    K.lathe(im, [(8.3, 0.0), (8.1, 0.45), (7.3, 0.45), (7.1, 0.85), (0.0, 0.85)] if level == "near" else [(8.3, 0.0), (7.4, 0.85), (0.0, 0.85)], seg=n * (3 if level == "near" else 2), mat="stone", axis_matrix=Matrix.Diagonal((1, 0.86, 1, 1)))
    b = IM("nave")
    box(b, 0, 1.2, 0, 4.0, 6.6, 4.4, "marble", open_top=True)
    gable(b, 0, 1.2, 4.4, 6.6, 4.0, 2.9, "talos", "marble", 90, 0.25)
    for x in (-3.0, 3.0):                                      # the aisles
        box(b, x, 1.4, 0, 2.2, 5.6, 2.5, "marble", open_top=True)
        ids = b.add([(x + (1.35 if x > 0 else -1.35), -1.6, 2.35), (x + (1.35 if x > 0 else -1.35), 4.4, 2.35), (x - (1.0 if x > 0 else -1.0), 4.4, 3.5), (x - (1.0 if x > 0 else -1.0), -1.6, 3.5)])
        b.face(ids, "talos")
        b.face(b.add([(x + (1.35 if x > 0 else -1.35), -1.42, 2.35), (x - (1.0 if x > 0 else -1.0), -1.42, 3.5), (x - (1.0 if x > 0 else -1.0), -1.42, 2.35)]), "marble")
    box(b, 0, -2.2, 0, 3.3, 2.6, 7.4, "marble")                # the west tower with the spire
    if level == "near":
        for x in (-1.75, 1.75):
            for y in (-3.45,): box(b, x, y, 0, 0.5, 0.6, 6.6, "stone")
        box(b, 0, -2.2, 7.4, 3.7, 3.0, 0.4, "gold")
        for x in (-1.55, 1.55):
            for y in (-3.3, -1.1): K.lathe(b, [(0.36, 0.0), (0.0, 1.7)], seg=5, mat="gold", axis_matrix=MOVE(x, y, 7.8))
    K.lathe(b, [(2.15, -0.05), (0.92, 2.7), (0.0, 7.2)], seg=4, mat="storm", axis_matrix=MOVE(0, -2.2, 7.7) @ Matrix.Diagonal((1.0, 0.82, 1, 1)) @ ROT("Z", 45))
    M = MOVE(0, -2.2, 0)
    quad(b, M, 0, 0, 1.4, 2.1, 1.32, "door", True)
    if level != "far":
        quad(b, M, 0, 4.4, 0.95, 1.5, 1.32, "window", True)
        for x in (-3.0, 3.0): quad(b, MOVE(x, 1.4, 0), 0, 0.7, 0.6, 0.95, 2.84, "window", True)
    # the bolt on the spire: a flat zigzag, seen from the front, with its back
    pts = [(0.35, 0.0), (0.95, 1.55), (0.30, 1.55), (0.85, 3.3), (-0.75, 1.15), (-0.05, 1.15), (-0.45, 0.0)]
    z0 = 13.4
    f = b.add([(x * 1.15, -2.42, z0 + z * 1.05) for x, z in pts]); r = b.add([(x * 1.15, -2.00, z0 + z * 1.05) for x, z in pts])
    b.cap(f, "bolt"); b.cap(list(reversed(r)), "bolt"); b.bridge(r, f, "gold")
    im.merge(b, MOVE(0, 0.6, 0.85))
    for a in ((-125, -55) if level != "far" else ()):          # two braziers beside the way in
        x, y = 5.6 * math.cos(math.radians(a)), 6.0 * math.sin(math.radians(a)) * 0.86
        K.lathe(im, [(0.34, 0.0), (0.22, 1.2), (0.66, 1.7), (0.0, 1.7)], seg=6, mat="gold", axis_matrix=MOVE(x, y, 0.85))
        T.gem(im, (x, y, 3.0), 0.46, "bolt")
    if level != "far":
        for i in range(3): box(im, 0, -7.15 + 0.5 * i, 0, 3.0, 0.55, 0.28 * (i + 1), "marble")
        for a in (-162, -18, 162, 18):                         # four pillars with golden suns
            x, y = 6.3 * math.cos(math.radians(a)), 6.3 * 0.86 * math.sin(math.radians(a))
            K.lathe(im, [(0.42, 0.0), (0.30, 0.3), (0.26, 2.6), (0.42, 2.9), (0.0, 2.9)], seg=6, mat="marble", axis_matrix=MOVE(x, y, 0.85)); T.gem(im, (x, y, 4.05), 0.36, "gold")
    return im


def dome(im, x, y, z, r, level, mat, high=0.95):
    seg = dict(near=14, mid=9, far=6)[level]
    m = dict(near=4, mid=3, far=2)[level]
    K.lathe(im, [(r * math.cos(math.pi / 2 * i / m), r * high * math.sin(math.pi / 2 * i / m)) for i in range(m)] + [(0.0, r * high)], seg=seg, mat=mat, axis_matrix=MOVE(x, y, z))


def institute(level):
    """The Institute of Magic (the old icon: a domed tower between two wings): the observatory on its island, a ring of stars turning round the dome, two wings with towers."""
    im = IM("institute-" + level)
    seg = dict(near=16, mid=10, far=6)[level]
    K.lathe(im, [(9.6, 0.0), (9.2, 0.5), (0.0, 0.5)], seg=seg + 4, mat="stone", axis_matrix=Matrix.Diagonal((1, 0.56, 1, 1)))
    b = IM("house")
    for s in (-1, 1):
        box(b, s * 5.0, 0.3, 0, 5.0, 3.0, 2.7, "wall1", open_top=True)
        gable(b, s * 5.0, 0.3, 2.7, 5.0, 3.0, 1.7, "dome", "wall1", 0, 0.2)
        tower(b, s * 7.7, -0.3, 1.05, 4.6, "dome2", level, 2.9, "wall1")
        if level != "far":
            for x in (-1.3, 0.0, 1.3): quad(b, MOVE(s * 4.8, 0.3, 0), x, 0.7, 0.45, 0.85, 1.52, "window", True)
    K.lathe(b, [(3.0, 0.0), (2.75, 0.8), (2.75, 6.4), (3.15, 6.9), (3.15, 7.3), (0.0, 7.3)] if level == "near" else [(2.9, 0.0), (2.8, 6.6), (3.1, 7.3), (0.0, 7.3)], seg=seg, mat="wall1")
    if level == "near": K.lathe(b, [(3.22, 0.0), (3.22, 0.34)], seg=seg, mat="gold", axis_matrix=MOVE(0, 0, 6.95))
    dome(b, 0, 0, 7.3, 2.75, level, "dome", 1.05)
    K.lathe(b, [(0.30, 0.0), (0.0, 1.5)], seg=5, mat="gold", axis_matrix=MOVE(0, 0, 10.1))
    # the slit the great glass looks out of, and the tube itself
    if level != "far":
        ids = []
        for t in (14, 38, 62, 84):
            a = math.radians(t)
            for x in (-0.42, 0.42): ids.append(tuple(b.add([(x, -2.80 * math.cos(a), 7.3 + 2.80 * 1.05 * math.sin(a))]))[0])
        for i in range(3): b.face((ids[2 * i], ids[2 * i + 1], ids[2 * i + 3], ids[2 * i + 2]), "star")
        K.tube(b, [(0, -1.6, 8.9), (0, -4.0, 10.4)], [0.42, 0.56], seg=8 if level == "near" else 6, mat="gold")
        quad(b, MOVE(0, 0, 0), 0, 0, 1.5, 2.0, 2.98, "door", True)
        for x in (-1.2, 1.2): quad(b, MOVE(0, 0, 0) @ ROT("Z", x * 26), 0, 4.0, 0.6, 1.1, 2.80, "window", True)
        # stars on a ring round the dome
        R, n = 4.3, 28 if level == "near" else 14
        K.tube(b, [(R * math.cos(2 * math.pi * k / n), R * 0.95 * math.sin(2 * math.pi * k / n), 8.3 + 0.9 * math.cos(2 * math.pi * k / n)) for k in range(n + 1)], 0.11, seg=4, mat="gold", caps=False)
        for k in range(5):
            a = 2 * math.pi * k / 5 + 0.75
            T.gem(b, (R * math.cos(a), R * 0.95 * math.sin(a), 8.3 + 0.9 * math.cos(a) - 0.1), 0.42, "star")
    im.merge(b, MOVE(0, 0.4, 0.5))
    return im


def hearth(level):
    """Hearth Home (the old icon: a forge with a flame over its chimney): the smiths' long hall of brick, a great chimney with fire, an open forge and anvil in front, copper on the roofs."""
    im = IM("hearth-" + level)
    seg = dict(near=12, mid=8, far=5)[level]
    plaza(im, 8.4, 5.6, level, "soot", seg + 8)
    box(im, -1.6, 1.2, 0, 8.4, 4.2, 2.9, "brick", open_top=True)
    gable(im, -1.6, 1.2, 2.9, 8.4, 4.2, 2.5, "slate", "brick", 0, 0.3)
    box(im, -4.0, -1.7, 0, 3.0, 2.4, 2.3, "brick", open_top=True)          # the smithy's cross wing
    gable(im, -4.0, -1.5, 2.3, 3.2, 3.0, 1.7, "copper", "brick", 90, 0.25)
    if level != "far":
        box(im, -1.6, 1.2, 5.28, 9.1, 0.36, 0.26, "copper")
        for x in (-4.6, 0.9): box(im, x, 1.9, 3.6, 0.75, 0.75, 2.6, "soot"); box(im, x, 1.9, 6.2, 0.95, 0.95, 0.3, "copper")
    # the chimney with its fire
    K.lathe(im, [(1.75, 0.0), (1.30, 2.4), (1.12, 8.6), (1.50, 9.1), (1.50, 9.7), (0.95, 9.7), (0.0, 9.3)] if level == "near" else [(1.7, 0.0), (1.15, 8.8), (1.5, 9.6), (0.0, 9.5)], seg=seg, mat="soot", axis_matrix=MOVE(4.6, 1.5, 0))
    if level == "near":
        for z in (3.4, 6.2): K.lathe(im, [(1.36, 0.0), (1.36, 0.38)], seg=seg, mat="copper", axis_matrix=MOVE(4.6, 1.5, z))
    for dx, dy, r, h in ((0, 0, 1.30, 4.4), (-1.0, -0.35, 0.75, 2.7), (1.0, -0.3, 0.70, 2.3)) if level != "far" else ((0, 0, 1.35, 4.2),):
        K.lathe(im, [(r * 0.55, 0.0), (r, h * 0.28), (r * 0.55, h * 0.62), (0.0, h)], seg=6 if level != "far" else 4, mat="fire", axis_matrix=MOVE(4.6 + dx, 1.5 + dy, 9.9))
    quad(im, MOVE(-4.0, -1.7, 0), 0, 0, 1.5, 1.2, 1.32, "fire", True)       # the forge's mouth
    if level != "far":
        for x in (0.0, 1.7): quad(im, MOVE(-1.6, 1.2, 0), x, 1.0, 0.6, 0.75, 2.12, "window", True)
        quad(im, MOVE(-1.6, 1.2, 0), 3.2, 0, 1.0, 1.4, 2.12, "door", True)
        box(im, 0.9, -3.6, 0, 1.2, 0.9, 0.7, "beam")                          # the anvil on its block
        box(im, 0.9, -3.6, 0.7, 0.75, 0.5, 0.45, "iron"); box(im, 0.9, -3.6, 1.15, 1.7, 0.72, 0.42, "iron")
        K.lathe(im, [(0.36, 0.0), (0.0, 1.0)], seg=6, mat="iron", axis_matrix=MOVE(1.75, -3.6, 1.36) @ ROT("Y", 90))
        for x, y, h in ((4.2, -3.0, 0.9), (5.3, -2.6, 0.7), (4.8, -3.6, 0.6)): box(im, x, y, 0, 0.9, 0.8, h, "iron" if h > 0.8 else "copper", 20 * h)
        box(im, -7.0, -0.4, 0, 1.6, 1.2, 0.7, "beam", 12)
        K.lathe(im, [(0.62, 0.0), (0.72, 0.5), (0.62, 1.0), (0.0, 1.0)], seg=8, mat="plank", axis_matrix=MOVE(-6.4, -2.4, 0))
        flag(im, -4.0, -3.1, 4.0, 2.0, 1.7, level, "fire" if False else "flag")
    return im


def ferry(level):
    """The ferry: a broad river and coast boat with a red striped sail, a lantern at the stern."""
    im = IM("ferry-" + level)
    n = dict(near=16, mid=10, far=6)[level]
    def ring(l, w, z, up): return im.add([(l * math.cos(a) * (1.10 if math.cos(a) > 0.92 else 1.0), w * math.sin(a), z + up * abs(math.cos(a)) ** 3) for a in [2 * math.pi * k / n for k in range(n)]])
    r = [ring(1.9, 0.55, 0.0, 0.2), ring(2.7, 1.05, 0.75, 0.45), ring(2.5, 0.88, 0.75, 0.45)]
    im.bridge(r[0], r[1], "hull"); im.bridge(r[1], r[2], "plank")
    deck = ring(2.3, 0.78, 0.42, 0.25); im.bridge(r[2], deck, "hull"); im.cap(deck, "plank")
    K.tube(im, [(0.15, 0, 0.4), (0.15, 0, 5.4)], [0.13, 0.09], seg=5 if level == "near" else 3, mat="beam", caps=False)
    if level != "far": K.tube(im, [(0.15 - 1.85 * math.cos(math.radians(-26)), -1.85 * math.sin(math.radians(-26)), 4.88), (0.15, 0, 4.92), (0.15 + 1.85 * math.cos(math.radians(-26)), 1.85 * math.sin(math.radians(-26)), 4.88)], 0.09, seg=4, mat="beam", caps=False)
    # the square sail, full of wind, in stripes: seen a little from the side
    m, w = (6, 5) if level == "near" else (3, 3) if level == "mid" else (3, 1)
    turn = math.radians(-26)                                   # the yard's way: nearly along the boat, so the sail is seen broad
    def at(u, belly, z): return (0.15 + u * math.cos(turn) - belly * math.sin(turn), u * math.sin(turn) - belly * math.cos(turn) - 0.12, z)
    grid = [[at((-1.75 + 3.5 * i / m) * (1.0 - 0.10 * j / max(w, 1)), 0.62 * math.sin(math.pi * (0.15 + 0.7 * j / max(w, 1))) * math.sin(math.pi * i / m), 4.85 - 3.0 * j / max(w, 1)) for i in range(m + 1)] for j in range(w + 1)]
    ids = [im.add(row) for row in grid]
    for j in range(w):
        for i in range(m): im.face((ids[j][i], ids[j][i + 1], ids[j + 1][i + 1], ids[j + 1][i]), "sail" if i % 2 == 0 else "sail2")
    if level != "far":
        flag(im, 0.15, 0, 5.3, 0.9, 1.0, level, "sail2")
        K.tube(im, [(-2.2, 0, 1.0), (-2.4, 0, 2.1)], 0.07, seg=4, mat="beam", caps=False); T.gem(im, (-2.4, 0, 2.2), 0.24, "window")
        for x, y in ((1.2, 0.2), (-1.1, -0.15)): box(im, x, y, 0.45, 0.62, 0.55, 0.5, "beam", 15 * x)
    return im


def wheel(im, x, y, r, level):
    if level == "far":
        return
    n = 10 if level == "near" else 7
    a = im.add([(x + r * math.cos(2 * math.pi * k / n), y - 0.10, r + r * math.sin(2 * math.pi * k / n)) for k in range(n)]); b = im.add([(p.x, y + 0.10, p.z) for p in [im.v[i] for i in a]])
    im.bridge(a, b, "beam"); im.cap(a, "plank"); im.cap(list(reversed(b)), "plank")
    if level == "near": K.lathe(im, [(0.16, 0.0), (0.0, 0.14)], seg=5, mat="iron", axis_matrix=MOVE(x, y - 0.11, r) @ ROT("X", 90))


def wagon(level):
    """The caravan's wagon: a covered cart with a yellow stripe, two oxen before it; it drives toward +x."""
    im = IM("wagon-" + level)
    box(im, -1.0, 0, 0.62, 3.5, 1.5, 0.75, "plank")
    n, m = dict(near=8, mid=5, far=3)[level], dict(near=4, mid=3, far=1)[level]
    rows = []
    for j in range(m + 1):
        x = -2.85 + 3.7 * j / m
        rows.append(im.add([(x + (0.22 if j == m else -0.22 if j == 0 else 0.0) * math.sin(math.pi * k / n), 0.84 * math.cos(math.pi * k / n), 1.32 + (1.55 + (0.10 if j in (0, m) else 0.0)) * math.sin(math.pi * k / n)) for k in range(n + 1)]))
    for j in range(m):
        im.bridge(rows[j], rows[j + 1], "flag" if m > 1 and j == 1 else "canvas", closed=False)
    im.cap(rows[0], "canvas"); im.cap(list(reversed(rows[-1])), "door")
    for x, r in ((-2.1, 0.68), (0.25, 0.58)):
        for y in (-0.88, 0.88): wheel(im, x, y, r, level)
    if level != "far":
        K.tube(im, [(0.7, 0, 0.75), (3.6, 0, 0.95)], 0.08, seg=4, mat="beam", caps=False)
        T.gem(im, (0.95, -0.7, 2.2), 0.20, "window")
    for y, hide in (((0.62, "ox"), (-0.62, "ox2")) if level != "far" else ((0.0, "ox"),)):
        q, w = IM("ox"), 0.46 if level != "far" else 0.8
        side = MOVE(0, 0, 1.18) @ ROT("Y", 90)                  # along +x: rump, barrel, shoulders with the hump, neck
        K.lathe(q, [(0.0, -1.10), (w * 0.86, -0.95), (w * 1.05, -0.35), (w * 1.0, 0.30), (w * 1.12, 0.62), (w * 0.60, 1.05), (0.0, 1.12)] if level == "near" else [(0.0, -1.05), (w, -0.7), (w * 1.05, 0.6), (0.0, 1.1)], seg=8 if level == "near" else 6 if level == "mid" else 5, mat=hide, axis_matrix=side)
        if level != "far":
            K.tube(q, [(0.90, 0, 1.30), (1.45, 0, 1.12), (1.92, 0, 0.80)], [0.30, 0.27, 0.17], seg=6, mat=hide)
            for x in (-0.72, 0.60):
                for v in (-0.24, 0.24): K.tube(q, [(x, v, 0.95), (x, v, 0.0)], [0.15, 0.10], seg=4, mat=hide, caps=False)
        if level == "near":
            for v in (-1, 1): K.tube(q, [(1.38, v * 0.18, 1.32), (1.42, v * 0.55, 1.42), (1.62, v * 0.62, 1.78)], [0.10, 0.08, 0.03], seg=4, mat="horn", caps=False)
            K.tube(q, [(-1.08, 0, 1.35), (-1.30, 0, 1.0), (-1.30, 0, 0.5)], [0.07, 0.05, 0.09], seg=4, mat="beam", caps=False)
        im.merge(q, MOVE(2.45, y, 0))
    if level == "near": box(im, 3.25, 0, 1.70, 0.24, 1.9, 0.18, "beam")          # the yoke
    return im


PLACES = {"town": town, "castle": castle, "church": church, "institute": institute, "hearth": hearth, "ferry": ferry, "wagon": wagon}
SITES = ("church", "institute", "hearth")


def place(name, level="near"):
    return PLACES[name](level)
