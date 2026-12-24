# mapbuildings.py: the map's small buildings (GM4 step C7, part 2; approved: GM4-95 to GM4-97, GM4-99): a house of its own for every region that has houses, a tent for every desert, fields, a dry-stone wall, a camp, ruins, a watchtower,
# a windmill, a pier, a fishing boat, a claim stake. Units, levels and slots as mapplaces.py; z up, the front to the south (-Y). No door with a window on each side of it: from above that is a face.
import math, random
from maptrees import K, IM, MOVE, ROT
import maptrees as T
from mapplaces import box, gable, quad, flag
from mathutils import Matrix, Vector
from maprelics import cut
from maprocks import crag

COL = dict(shingle1=("#2f7a48", "#1b4f36"), shingle2=("#418f50", "#2a643b"), rug=("#c8473f", "#8b2f36"), ridge=("#e0a95c", "#a3713a"), log=("#a8703f", "#6d4527"), log2=("#c08a52", "#855832"), thatch=("#cfb574", "#94794a"), hay=("#f2cd5c", "#c0923a"), sheaf=("#f4d063", "#cc9d42"), croft1=("#cfc8ba", "#8f887f"), croft2=("#b7b0a4", "#7d7670"),
           reedroof=("#a99a6c", "#746746"), paint=("#5fb3ac", "#3b7f80"), net=("#d8cfae", "#a69a78"), door2=("#3f8fc0", "#2a6690"), awning1=("#e8674a", "#a93c34"), awning2=("#fffaf0", "#cfc3b0"),
           tent1=("#f0a63a", "#b8742a"), tent2=("#fff1d4", "#cbb491"), goat=("#8a6a55", "#59433a"), goat2=("#e8d3a6", "#b39a70"), hide=("#d9774a", "#9a4836"), hide2=("#f3dcae", "#bd9f74"), dark=("#4a3530", "#33241f"),
           cloth=("#f3e4c0", "#c0a982"), ash=("#6d645e", "#4a433f"), wheat=("#eec95a", "#c0943a"), wheat2=("#f8dc7a", "#cda548"), crop=("#7cbf52", "#528c3c"), herbs=("#7cbf52", "#528c3c"), crop2=("#a3d166", "#6f9e45"),
           ruin1=("#d5ccba", "#978d80"), ruin2=("#bdb3a2", "#81786d"), ruintop=("#d9d2c4", "#978e84"), mill=("#fff6e4", "#cdbb9c"), lattice=("#fffaf0", "#cfc3b0"), millspar=("#8a5a3a", "#583622"), pile=("#8a6242", "#5c3f2b"), deck=("#c79a66", "#8d6841"),
           hull2=("#c4553f", "#83352f"), sail3=("#fff3d8", "#d0bb95"), pennon=("#e2503f", "#9c3234"), stake=("#c39a63", "#86643f"), tag=("#f0dfb4", "#b9a279"), seam=("#8f6a42", "#6b4d30"), stubble=("#efd886", "#c2a152"), soil=("#a97f52", "#795838"), floor=("#8fae5c", "#637f42"), guy=("#8d7352", "#66513a"), hut1=("#d3d8df", "#949cab"), hut2=("#b4bbc7", "#7b8393"), tors1=("#cfcfc6", "#918f8c"), tors2=("#b9b8b0", "#7d7b7a"), sod=("#9cc25c", "#6c9142"), stariron=("#8fa3b8", "#566479"), starrust=("#b06a48", "#76432f"), 
           white1=("#fbf8f0", "#c9cfd6"), belldome=("#6fbfa4", "#3f8674"), patina2=("#93d3b8", "#579a85"), patina=("#58b39a", "#33796c"), bole=("#8c6a4c", "#5a4231"), crown1=("#3fa856", "#1f7146"), crown2=("#66c25c", "#3a8c48"), night1=("#8b4a52", "#552b38"), night2=("#a65f5e", "#6b3a42"), night3=("#4b2436", "#2c1522"),
           basalt=("#5a5064", "#383044"), kiln=("#cf6d4b", "#8d3f36"), kiln2=("#b85a48", "#7a3435"), kiln3=("#dc8a58", "#a0533c"), pumice=("#d5cbd0", "#978b9a"), hutroof=("#e2e6ec", "#a4acbb"), ironwall=("#75859a", "#4b586b"), sodbank=("#a8a24e", "#76723a"))
PLAIN = {"seam", "sheaf", "stubble", "soil", "wheat", "wheat2", "crop", "crop2", "herbs", "floor", "guy"}   # slots drawn without ink lines: with lines round them fields read as trays, cords as bars


def chimney(im, x, y, z, h, s=0.38, mat="stone2"): box(im, x, y, z, s, s, h, mat)


def tray(im, x, y, z, w, d, h, mat, floor, t=0.16, deep=0.2):
    """A block with a parapet round its flat roof."""
    ring = lambda a, b, q: im.add([(x - a, y - b, q), (x + a, y - b, q), (x + a, y + b, q), (x - a, y + b, q)])
    r = [ring(w / 2, d / 2, z), ring(w / 2, d / 2, z + h), ring(w / 2 - t, d / 2 - t, z + h), ring(w / 2 - t, d / 2 - t, z + h - deep)]
    for a, b in zip(r, r[1:]): im.bridge(a, b, mat)
    im.face(r[-1], floor)


def sheet(im, prof, y0, y1, mat, front=None, back=None, lean=0.0):
    """A roof over a ridge that runs north to south: prof: points (x, z) from the west eave over the ridge to the east eave; lean: how far the ridge stands out over the front."""
    top = max(z for _, z in prof); low = min(z for _, z in prof)
    a = im.add([(x, y0 - lean * (z - low) / (top - low), z) for x, z in prof]); b = im.add([(x, y1, z) for x, z in prof])
    for i in range(len(prof) - 1): im.face((a[i], a[i + 1], b[i + 1], b[i]), mat)
    if front: im.face(im.add([(x * 0.97, y0 + 0.14, z - 0.03) for x, z in prof]), front)
    if back: im.face(im.add([(x * 0.97, y1 - 0.14, z - 0.03) for x, z in reversed(prof)]), back)


# ------------------------------------------------------------ the houses, one a region
def vale_wing(im, x, y, w, d, h, rise, wall, roof):
    """The Alder Vale's wing towards the street."""
    box(im, x, y, 0, w, d, h, wall, open_top=True); gable(im, x, y + 0.10, h, d + 0.25, w, rise, roof, wall, 90, 0.2)


def house_vale(level):
    """The Alder Vale's farmhouse: red tiles, a wing towards the yard, a rick of hay beside it."""
    im = IM("house-vale-" + level); n = level == "near"
    box(im, 0, 0.3, 0, 3.4, 1.8, 1.15, "wall1", open_top=True); gable(im, 0, 0.3, 1.15, 3.4, 1.8, 1.25, "roof1", "wall1", 0, 0.24)
    vale_wing(im, 0.95, -0.7, 1.45, 1.3, 1.05, 1.05, "wall2", "roof2")
    if level != "far":
        M = MOVE(0, 0.3, 0); quad(im, M, -0.55, 0, 0.5, 0.78, 0.92, "door"); quad(im, MOVE(0.95, -0.7, 0), 0.0, 0.42, 0.5, 0.42, 0.67, "window")
        chimney(im, -1.15, 0.62, 1.5, 1.15)
    K.lathe(im, [(0.62, 0.0), (0.72, 0.55), (0.0, 1.45)] if level != "far" else [(0.7, 0.0), (0.0, 1.4)], seg=7 if n else 5, mat="hay", axis_matrix=MOVE(-2.35, -0.55, 0))
    if n: box(im, -1.25, -0.85, 0, 0.9, 0.5, 0.42, "log2", 12)
    return cut(im)


def house_foothills(level):
    """The Foothills' chalet: a stone ground floor, a wooden one over it with a balcony, a broad low roof with a pole and stones on each side, its gable to the valley."""
    im = IM("house-foothills-" + level); n = level == "near"
    box(im, 0, 0, 0, 2.7, 2.2, 0.95, "stone", open_top=True); box(im, 0, -0.05, 0.95, 2.9, 2.4, 0.85, "log", open_top=True)
    P = [(-2.0, 1.62), (0, 2.62), (2.0, 1.62)]; sheet(im, P, -1.45, 1.35, "roof1", "log", "log", 0.10)
    if level != "far":
        box(im, 0, -1.50, 0.90, 2.9, 0.40, 0.42, "log2")
        quad(im, MOVE(0, 0, 0), 0.62, 0, 0.6, 0.80, 1.12, "door"); quad(im, MOVE(0, 0, 0), -0.55, 1.42, 0.85, 0.40, 1.27, "window")
        chimney(im, 0.58, 0.55, 1.9, 1.25, 0.55)
        for x in (-1.42, 1.42): K.tube(im, [(x, -1.42, 2.62 - abs(x) * 0.5 + 0.08), (x, 1.32, 2.62 - abs(x) * 0.5 + 0.08)], 0.10, seg=4, mat="log2")
    if n:
        for x, y in ((-1.42, -0.75), (-1.42, 0.9), (1.42, 0.1)): box(im, x, y, 2.62 - abs(x) * 0.5 + 0.02, 0.34, 0.42, 0.28, "stone2", 8 * y)
    return cut(im)


def house_verdant(level):
    """The Verdant Reach's hall of logs: a skirt of dark green shingles round it, a band of logs, over that a steep second roof whose ends stand out."""
    im = IM("house-verdant-" + level); n = level == "near"
    ring = lambda a, b, z: im.add([(-a, -b, z), (a, -b, z), (a, b, z), (-a, b, z)])
    im.bridge(ring(1.7, 1.15, 0), ring(1.7, 1.15, 0.85), "log"); im.bridge(ring(2.15, 1.6, 0.72), ring(1.25, 0.72, 1.45), "shingle2"); im.bridge(ring(1.25, 0.72, 1.45), ring(1.25, 0.72, 1.85), "log2")
    e = im.add([(-1.42, -0.98, 1.62), (1.42, -0.98, 1.62), (1.42, 0.98, 1.62), (-1.42, 0.98, 1.62)]); r = im.add([(-1.50, 0, 3.05), (1.50, 0, 3.05)])
    im.face((e[0], e[1], r[1], r[0]), "shingle1"); im.face((e[2], e[3], r[0], r[1]), "shingle1"); im.face((e[1], e[2], r[1]), "log2"); im.face((e[3], e[0], r[0]), "log2")
    if level != "far": box(im, 0, 0, 2.98, 3.45, 0.26, 0.17, "ridge")
    if level != "far":
        box(im, -0.55, -1.45, 0, 0.85, 0.7, 0.85, "log2", open_top=True); gable(im, -0.55, -1.25, 0.85, 1.35, 0.95, 0.60, "roof2", "log2", 90, 0.12)
        quad(im, MOVE(-0.55, -1.45, 0), 0, 0, 0.5, 0.78, 0.37, "door"); quad(im, MOVE(0, 0, 0), 0.75, 0.22, 0.5, 0.36, 1.17, "window")
        chimney(im, 0.85, 0.35, 1.8, 1.55, 0.36)
    return cut(im)


def house_sunward(level):
    """The Sunward Coast's house: white blocks, a blue roof on the higher one, a terrace with a parapet on the lower, a striped awning."""
    im = IM("house-sunward-" + level); n = level == "near"
    box(im, -0.8, 0.25, 0, 1.8, 1.8, 2.05, "wall1", open_top=True); gable(im, -0.8, 0.25, 2.05, 1.8, 1.8, 0.75, "roof1", "roof1", 0, 0.14, hip=0.82)
    tray(im, 1.05, 0.15, 0, 1.95, 1.75, 1.2, "wall1", "court")
    if level != "far":
        quad(im, MOVE(-0.8, 0.25, 0), -0.25, 1.1, 0.42, 0.48, 0.92, "window"); quad(im, MOVE(1.05, 0.15, 0), 0.0, 0, 0.55, 0.8, 0.89, "door2")
        m = 5 if n else 3; a, b = im.add([(0.3 + 1.5 * k / m, -0.74, 1.12) for k in range(m + 1)]), im.add([(0.25 + 1.6 * k / m, -1.5, 0.74) for k in range(m + 1)])
        for k in range(m): im.face((b[k], b[k + 1], a[k + 1], a[k]), "awning1" if k % 2 == 0 else "awning2")
    if n:
        for k in range(3): box(im, 2.25, -0.55 + 0.42 * k, 0, 0.46, 0.42, 0.34 * (k + 1), "wall1")
        K.lathe(im, [(0.20, 0.0), (0.24, 0.34), (0.0, 0.34)], seg=5, mat="awning1", axis_matrix=MOVE(1.5, 0.45, 1.0)); K.lathe(im, [(0.34, 0.0), (0.0, 0.5)], seg=5, mat="herbs", axis_matrix=MOVE(1.5, 0.45, 1.3))
    return cut(im)


def house_stormwake(level):
    """The Stormwake Hills' croft: walls of field stones, a thatched roof hipped at both ends, a stout chimney, and a round fold of dry stones for the sheep against its lee side."""
    im = IM("house-stormwake-" + level); n = level == "near"
    box(im, -0.75, 0, 0, 2.7, 1.8, 1.2, "croft1", open_top=True)
    e = im.add([(-2.35, -1.15, 1.0), (0.85, -1.15, 1.0), (0.85, 1.15, 1.0), (-2.35, 1.15, 1.0)]); r = im.add([(-1.55, 0, 2.35), (0.05, 0, 2.35)])
    im.face((e[0], e[1], r[1], r[0]), "thatch"); im.face((e[2], e[3], r[0], r[1]), "thatch"); im.face((e[1], e[2], r[1]), "thatch"); im.face((e[3], e[0], r[0]), "thatch")
    m = dict(near=8, mid=5, far=3)[level]; W = [(0.60 + 1.75 * math.sin(math.pi * k / m) ** 0.8, 1.05 - 2.15 * k / m) for k in range(m + 1)]          # the fold: from the house's north corner round to the south
    R = [im.add([(x - 0.20 * (x > 0.7), y, 0), (x - 0.13 * (x > 0.7), y * 0.96, 0.55), (x + 0.16, y * 1.04, 0.55), (x + 0.24, y * 1.06, 0)]) for x, y in W]
    for a, b in zip(R, R[1:]): im.bridge(b, a, "croft1", closed=False)
    im.face(tuple(R[-1]), "croft1")
    if level != "far":
        chimney(im, -1.75, 0.15, 1.4, 1.6, 0.58, "croft2")
        quad(im, MOVE(0, 0, 0), -1.25, 0, 0.55, 0.88, 0.92, "door"); quad(im, MOVE(0, 0, 0), -0.15, 0.36, 0.45, 0.42, 0.92, "window")
    if n:
        for k in (1, 3, 5, 6): x, y = W[k]; box(im, x + 0.02, y, 0.50, 0.44, 0.34, 0.20, "croft2", 25 * k)
        im.face(im.add([(0.75, 0.85, 0.03), (0.75, -0.75, 0.03), (1.75, -0.65, 0.03), (2.1, 0.0, 0.03), (1.7, 0.75, 0.03)]), "floor")
    return cut(im)


def house_gloamfen(level):
    """The Gloamfen's hut on stilts: a steep roof of reeds, a gangway down, a lantern at its corner."""
    im = IM("house-gloamfen-" + level); n = level == "near"
    box(im, 0, 0, 0.92, 2.7, 2.3, 0.18, "plank")
    for x, y in ((-1.2, -1.0), (1.2, -1.0), (1.2, 1.0), (-1.2, 1.0)) if level != "far" else ((-1.2, -1.0), (1.2, -1.0)): K.tube(im, [(x, y, 0), (x, y, 0.95)], 0.13, seg=4, mat="pile", caps=False)
    box(im, -0.15, 0.25, 1.1, 1.75, 1.4, 0.9, "wall1", open_top=True)
    K.lathe(im, [(1.72, -0.28), (0.95, 0.72), (0.0, 1.95)] if level != "far" else [(1.65, -0.25), (0.0, 1.85)], seg=4, mat="reedroof", axis_matrix=MOVE(-0.15, 0.25, 2.0) @ Matrix.Diagonal((1.0, 0.86, 1.0, 1.0)) @ ROT("Z", 45))
    if level != "far":
        quad(im, MOVE(-0.15, 0.25, 1.1), -0.25, 0, 0.48, 0.7, 0.72, "door")
        im.face(im.add([(-0.7, -1.12, 1.08), (-0.1, -1.12, 1.08), (-0.1, -2.2, -0.02), (-0.7, -2.2, -0.02)]), "log2")
        K.tube(im, [(1.15, -0.95, 1.0), (1.15, -0.95, 2.35)], 0.08, seg=4, mat="pile", caps=False); T.gem(im, (1.15, -0.95, 2.45), 0.26, "window")
    if n:
        for k in range(3): y, z = -1.4 - 0.3 * k, 0.83 - 0.30 * k; box(im, -0.4, y, z, 0.6, 0.10, 0.10, "pile")
        K.tube(im, [(-0.15, 0.25, 3.7), (-0.05, 0.25, 4.25)], [0.10, 0.03], seg=4, mat="pile", caps=False)
    return cut(im)


def house_mirrormere(level):
    """The Mirrormere's fishing house: tall and narrow, painted boards, one window high in the gable, a boat turned over beside it, a net on its poles."""
    im = IM("house-mirrormere-" + level); n = level == "near"
    box(im, 0, 0.1, 0, 1.9, 2.4, 1.75, "paint", open_top=True)
    P = [(-1.30, 1.42), (-0.80, 1.98), (0, 3.25), (0.80, 1.98), (1.30, 1.42)] if level != "far" else [(-1.25, 1.42), (0, 3.2), (1.25, 1.42)]
    sheet(im, P, -1.35, 1.55, "roof1", "paint", "paint", 0.30)
    if level != "far":
        quad(im, MOVE(0, 0.1, 0), -0.32, 0, 0.85, 1.0, 1.22, "door"); quad(im, MOVE(0, 0, 0), 0.0, 2.0, 0.40, 0.44, 1.24, "window")
        hull = [im.add([(-1.80 + w * math.cos(a), y, max(h * math.sin(a), 0.0)) for a in [math.pi * k / 4 for k in range(5)]]) for y, w, h in ((-1.20, 0.03, 0.10), (-0.65, 0.40, 0.52), (0.30, 0.46, 0.55), (0.75, 0.38, 0.46))]
        for a, b in zip(hull, hull[1:]): im.bridge(a, b, "hull2", closed=False)
        im.face(hull[-1], "hull2")
    if n:                                                     # the net hangs over a rail, broad side to the south
        for x in (1.35, 2.65): K.tube(im, [(x, -0.75, 0), (x, -0.75, 1.15)], 0.09, seg=4, mat="pile", caps=False)
        K.tube(im, [(1.2, -0.75, 1.1), (2.8, -0.75, 1.1)], 0.07, seg=4, mat="pile", caps=False)
        im.face(im.add([(1.5, -0.84, 1.12), (2.5, -0.84, 1.12), (2.42, -0.95, 0.42), (2.0, -0.98, 0.22), (1.62, -0.95, 0.50)]), "net")
    return cut(im)


def house_duskpine(level):
    """The Duskpine Forest's cabin: a roof that comes down to the ground, a stack of wood beside it."""
    im = IM("house-duskpine-" + level); n = level == "near"
    P = [(-1.65, 0.0), (0, 3.35), (1.65, 0.0)] if not n else [(-1.75, -0.02), (-1.05, 1.15), (0, 3.35), (1.05, 1.15), (1.75, -0.02)]
    sheet(im, P, -1.45, 1.55, "roof1", "log", "log", 0.45)
    if level != "far":
        quad(im, MOVE(0, 0, 0), -0.30, 0, 0.55, 0.95, 1.33, "door"); quad(im, MOVE(0, 0, 0), 0.48, 0.55, 0.32, 0.36, 1.33, "window")
        chimney(im, -0.62, 0.85, 1.2, 2.0, 0.42)
        for k, (x, z) in enumerate(((1.95, 0.2), (2.35, 0.2), (2.15, 0.55)) if n else ((2.12, 0.28),)): K.tube(im, [(x, -0.95, z), (x, 0.45, z)], 0.21 if n else 0.34, seg=6 if n else 5, mat="log2")
    return cut(im)


def house_highstoneveil(level):
    """The High Stoneveil's house: no timber up there, so all of it is stone: squat, walls that lean in, two broad steps of slabs for a roof round one great chimney, a cairn beside the door."""
    im = IM("house-highstoneveil-" + level); n = level == "near"
    ring = lambda a, b, z: im.add([(-a, -b, z), (a, -b, z), (a, b, z), (-a, b, z)])
    im.bridge(ring(1.72, 1.42, 0), ring(1.42, 1.15, 1.25), "hut1")
    if level != "far":
        for a, b, z, h, c, d in ((1.86, 1.56, 1.16, 0.26, 1.22, 0.95), (1.22, 0.95, 1.46, 0.40, 0.55, 0.45)): r0, r1, r2 = ring(a, b, z), ring(a, b, z + h), ring(c, d, z + h + 0.12); im.bridge(r0, r1, "hut2"); im.bridge(r1, r2, "hutroof"); im.face(r2, "hutroof")
        chimney(im, 0.10, 0.05, 1.9, 1.05, 0.78, "hut1"); box(im, 0.10, 0.05, 2.92, 0.98, 0.98, 0.16, "hut2")
        box(im, -0.62, -1.45, 0, 1.0, 0.66, 0.95, "hut1", open_top=True); box(im, -0.62, -1.50, 0.93, 1.24, 0.80, 0.18, "hut2", top="hutroof")
        quad(im, MOVE(-0.62, -1.45, 0), 0, 0, 0.52, 0.76, 0.35, "door"); quad(im, MOVE(0, 0, 0), 0.72, 0.42, 0.42, 0.38, 1.37, "window")
        for z, r, m in ((0.0, 0.46, "hut2"), (0.42, 0.34, "hut1"), (0.78, 0.22, "hut2")) if n else ((0.0, 0.46, "hut2"), (0.42, 0.32, "hut1")): K.lathe(im, [(r, 0.0), (r * 1.05, 0.20), (r * 0.72, 0.42), (0.0, 0.42)], seg=5, mat=m, axis_matrix=MOVE(2.15, -1.15, z) @ ROT("Z", 40 * z))
    else: im.bridge(ring(1.86, 1.56, 1.16), ring(1.15, 0.9, 1.6), "hutroof"); im.fan(ring(1.15, 0.9, 1.85), (0, 0, 2.05), "hutroof"); chimney(im, 0.1, 0.05, 1.9, 1.15, 0.78, "hut1")
    return cut(im)


def house_hollowtors(level):
    """The Hollow Tors' house: slabs laid on each other like the tors themselves, the upper ones wider, and on the flat roof a garden with a pear tree, for the ground is full of holes."""
    im = IM("house-hollowtors-" + level); n = level == "near"
    def block(w, d, z, h, m, c=0.32, x=0.0, y=0.0):
        q = [(-w, -d + c), (-w + c, -d), (w - c, -d), (w, -d + c), (w, d - c), (w - c, d), (-w + c, d), (-w, d - c)] if n else [(-w, -d), (w, -d), (w, d), (-w, d)]
        a, b = im.add([(x + p, y + r, z) for p, r in q]), im.add([(x + p, y + r, z + h) for p, r in q]); im.bridge(a, b, m); im.face(b, m); return q
    if level != "far": block(1.55, 1.12, 0, 0.62, "tors1"); block(1.40, 1.02, 0.62, 0.55, "tors2", y=0.03)
    else: block(1.5, 1.1, 0, 1.2, "tors1")
    q = block(1.82, 1.35, 1.17, 0.42, "tors1", x=0.05)
    g = im.add([(0.05 + x * 0.84, y * 0.82, 1.62) for x, y in q]); im.face(g, "sod")
    im.merge(T.tree("broad", 0, "mid" if n else "far"), MOVE(0.85, 0.35, 1.55) @ Matrix.Scale(0.42, 4))
    if level != "far":
        quad(im, MOVE(0, 0, 0), -0.55, 0, 0.55, 0.88, 1.14, "door"); quad(im, MOVE(0, 0, 0), 0.55, 0.45, 0.42, 0.42, 1.14, "window")
        chimney(im, -1.15, 0.65, 1.5, 0.95, 0.42, "tors2")
        for k in range(3 if n else 1): x = -0.75 + 0.55 * k; box(im, x, -0.45 + 0.1 * k, 1.60, 0.36, 0.62, 0.14, "herbs", 8)
    return cut(im)


def house_starpit(level):
    """The Starpit Plain's house: hardly a tree grows there, but iron falls from the sky: a barrel of riveted star iron with its round end to the south, turf banked against its sides, a stove pipe."""
    im = IM("house-starpit-" + level); n = level == "near"; m = dict(near=8, mid=6, far=4)[level]
    A = [math.pi * k / m for k in range(m + 1)]; W, H = 1.42, 1.95; arc = lambda y, f=1.0: im.add([(W * f * math.cos(a), y, 0.30 + H * f * math.sin(a)) for a in A])
    Y = (-1.55, -1.18, -0.92, 0.35, 0.61, 1.55) if n else (-1.55, 1.55)
    rows = [arc(y) for y in Y]
    for k, (a, b) in enumerate(zip(rows, rows[1:])): im.bridge(a, b, "starrust" if n and k in (1, 3) else "stariron", closed=False)
    im.face(arc(-1.30, 0.96), "ironwall"); im.face(tuple(reversed(arc(1.50, 0.98))), "ironwall")
    for x in (-1, 1):                                                              # turf against both sides
        p = [(x * 2.15, -1.35, 0), (x * 2.05, 1.45, 0), (x * 1.36, 1.45, 0.92), (x * 1.36, -1.35, 0.92), (x * 1.36, -1.35, 0), (x * 1.36, 1.45, 0)]; q = im.add(p)
        for f in ((0, 1, 2, 3), (0, 3, 4), (1, 5, 2)): im.face(tuple(q[i] for i in (f if x > 0 else reversed(f))), "sodbank")
    if level != "far":
        quad(im, MOVE(0, 0, 0), -0.42, 0, 0.66, 1.12, 1.32, "door"); quad(im, MOVE(0, 0, 0), 0.55, 0.72, 0.44, 0.40, 1.32, "window")
        K.tube(im, [(0.62, 0.80, 1.8), (0.62, 0.80, 3.05)], 0.18, seg=6 if n else 4, mat="starrust"); K.lathe(im, [(0.36, 0.0), (0.0, 0.30)], seg=6 if n else 4, mat="stariron", axis_matrix=MOVE(0.62, 0.80, 3.10))
    if n: crag(im, 2.25, -1.75, 0.42, 0.34, 0.42, level, 71, mat="stariron", top="stariron", n=5)
    return cut(im)


def lowcity_dome(im, x, y, z, r, seg, mat, points):
    """The Low City's flat dome of green bronze; points: how many rings it has, its tip one of them."""
    f = r / 0.92; K.lathe(im, [(a * f, b * f) for a, b in {4: [(0.92, 0.0), (0.80, 0.38), (0.46, 0.66), (0.0, 0.78)], 3: [(0.92, 0.0), (0.64, 0.54), (0.0, 0.78)], 2: [(0.92, 0.0), (0.0, 0.8)]}[points]], seg=seg, mat=mat, axis_matrix=MOVE(x, y, z))


def house_lowcity(level):
    """The Low City's house: marble from the drowned capital, set high on an arch over the ebb, white steps down to the water, a flat dome of green bronze like the bells."""
    im = IM("house-lowcity-" + level); n = level == "near"
    box(im, -0.35, 0.15, 0, 2.2, 2.0, 1.0, "tors1", open_top=True); box(im, -0.35, 0.15, 1.0, 2.36, 2.16, 0.16, "white1") if level != "far" else None
    box(im, -0.35, 0.15, 1.16, 1.95, 1.75, 1.25, "white1", open_top=True); box(im, -0.35, 0.15, 2.41, 2.2, 2.0, 0.18, "white1")
    lowcity_dome(im, -0.35, 0.15, 2.59, 0.92, dict(near=9, mid=7, far=5)[level], "belldome", 4 if level != "far" else 2)
    if level != "far":
        quad(im, MOVE(-0.35, 0.15, 0), -0.28, 0, 0.72, 0.42, 1.02, "dark", True); quad(im, MOVE(-0.35, 0.15, 0), -0.35, 1.55, 0.36, 0.42, 0.90, "window", True)
        K.lathe(im, [(0.13, 0.0), (0.0, 0.42)], seg=4, mat="gold", axis_matrix=MOVE(-0.35, 0.15, 3.35))
    m = 4 if n else 2
    for k in range(m): h = 1.16 * (m - k) / m; box(im, 0.90 + 1.45 * k / m + 0.72 / m, -0.15, 0, 1.45 / m, 0.95, h, "white1")                 # the steps go down to the east
    if level != "far": quad(im, MOVE(0.62, -0.10, 1.16) @ ROT("Z", 90), 0, 0, 0.5, 0.75, 0.02, "door2", True)
    return cut(im)


def house_verdigris(level):
    """The Verdigris Jungle's house: no ground is dry there, so it sits in the crook of an ancient tree, on its great roots, under plates of green copper from the old temples."""
    im = IM("house-verdigris-" + level); n = level == "near"; q = 6 if n else 4
    K.tube(im, [(-1.45, 0.75, -0.05), (-1.25, 0.80, 1.5), (-1.65, 0.95, 3.2)], [0.85, 0.52, 0.38], seg=q, mat="bole", caps=False)
    K.lathe(im, [(0.0, -0.35), (1.45, 0.05), (1.20, 0.70), (0.0, 1.15)] if level != "far" else [(0.0, -0.35), (1.4, 0.2), (0.0, 1.1)], seg=dict(near=7, mid=5, far=4)[level], mat="crown1", axis_matrix=MOVE(-1.75, 1.05, 3.05) @ ROT("Y", -8))
    if level != "far": K.lathe(im, [(0.0, -0.25), (0.95, 0.05), (0.72, 0.52), (0.0, 0.78)] if n else [(0.0, -0.25), (0.9, 0.15), (0.0, 0.75)], seg=6 if n else 5, mat="crown2", axis_matrix=MOVE(-2.25, 0.10, 2.65) @ ROT("Y", -14))
    box(im, 0.55, -0.20, 0.82, 3.0, 2.3, 0.18, "plank"); box(im, 0.60, 0.0, 1.0, 2.2, 1.6, 0.95, "wall1", open_top=True) if level != "far" else None
    gable(im, 0.60, 0.0, 1.90, 2.2, 1.6, 1.15, "patina", "wall1", 0, 0.42, 0.42)
    for a, b, c in (((-1.5, 0.3, 1.0), (-1.25, -1.05, 0.62), (-0.55, -1.95, -0.05)), ((-0.9, 0.9, 1.0), (0.6, 1.25, 0.55), (1.9, 1.45, -0.05)))[:2 if level != "far" else 0]: K.tube(im, [a, b, c], [0.42, 0.30, 0.20], seg=4, mat="bole", caps=False)
    for x, y in ((1.85, -1.2), (1.85, 0.8)) if level != "far" else ((1.85, -1.2),): K.tube(im, [(x, y, 0), (x, y, 0.85)], 0.14, seg=4, mat="pile", caps=False)
    if level != "far":
        quad(im, MOVE(0.60, 0.0, 1.0), 0.30, 0, 0.52, 0.76, 0.82, "door"); quad(im, MOVE(0.60, 0.0, 1.0), -0.55, 0.32, 0.40, 0.36, 0.82, "window")
        im.face(im.add([(0.60, -1.35, 0.98), (1.22, -1.35, 0.98), (1.34, -2.45, -0.02), (0.72, -2.45, -0.02)]), "log2")
        K0, K1 = 0.0, 0.34; P = lambda sx, k: (0.60 + sx * (1.52 - 0.42 * k), -1.22 * (1 - k) - 0.025, 1.504 + 1.546 * k + 0.02)      # the lowest course: newer plates, still bright
        im.face(im.add([P(-1, K0), P(1, K0), P(1, K1), P(-1, K1)]), "patina2")
    return cut(im)


def house_bloodstone(level):
    """The Bloodstone Coast's house: vampires live there: tall and narrow, of red stone, a sharp roof as black as wine, one high pointed window, and none on the side of the sun."""
    im = IM("house-bloodstone-" + level); n = level == "near"
    ring = lambda a, z, cx=0.0, cy=0.0: im.add([(cx - a, cy - a, z), (cx + a, cy - a, z), (cx + a, cy + a, z), (cx - a, cy + a, z)])
    im.bridge(ring(1.02, 0), ring(0.92, 2.55), "night1")
    e, m, t = ring(1.22, 2.42), ring(0.62, 3.35), im.add([(0, 0, 5.1)])[0]
    if level != "far":
        im.bridge(e, m, "night3")
        for k in range(4): im.face((m[k], m[(k + 1) % 4], t), "night3")
        quad(im, MOVE(0, 0, 0), 0.18, 1.35, 0.42, 0.62, 1.03, "window", True); quad(im, MOVE(0, 0, 0), -0.32, 0, 0.55, 0.72, 1.06, "door", True)
        box(im, 1.35, 0.25, 0, 1.0, 1.35, 1.35, "night2", open_top=True); f = im.add([(0.85, -0.55, 1.28), (2.02, -0.55, 1.28), (2.02, 1.05, 1.28), (0.85, 1.05, 1.28)]); g = im.add([(0.88, 0.25, 2.45)])[0]
        for k in (0, 1, 2): im.face((f[k], f[(k + 1) % 4], g), "night3")
    else:
        for k in range(4): im.face((e[k], e[(k + 1) % 4], t), "night3")
    if n:
        for x, y in ((-1.08, -1.08), (1.02, -1.08)): K.lathe(im, [(0.20, 0.0), (0.15, 2.55), (0.24, 2.6), (0.0, 3.5)], seg=4, mat="night2", axis_matrix=MOVE(x, y, 0) @ ROT("Z", 45))
    return cut(im)


def house_cinder(level):
    """Cinder Isle's house: ash rains there, so nothing lies flat: three round huts under steep cones of fired red clay the ash slides off, walls of pale pumice, and beside them a hearth of black lava stone whose fire never goes out."""
    im = IM("house-cinder-" + level); n = level == "near"
    def hut(x, y, r, wall, h, seg):
        K.lathe(im, [(r, 0.0), (r * 0.96, wall)], seg=seg, mat="pumice", axis_matrix=MOVE(x, y, 0) @ ROT("Z", 12))
        K.lathe(im, [(r * 1.16, -0.12), (r * 0.60, h * 0.52), (0.0, h)] if level != "far" else [(r * 1.16, -0.12), (0.0, h)], seg=seg, mat="kiln", axis_matrix=MOVE(x, y, wall) @ ROT("Z", 12))
    a, b, c = dict(near=(8, 7, 6), mid=(7, 6, 5), far=(5, 4, 0))[level]
    hut(-0.55, 0.15, 1.28, 0.95, 1.75, a); hut(1.40, -0.40, 0.84, 0.72, 1.20, b)
    if c: hut(1.05, 1.25, 0.70, 0.66, 1.0, c)
    box(im, -1.75, 1.05, 0, 0.72, 0.72, 2.35, "basalt")
    if level != "far":
        box(im, -1.75, 1.05, 2.35, 0.92, 0.92, 0.18, "basalt"); T.gem(im, (-1.75, 1.05, 2.68), 0.32, "fire")
        box(im, -0.85, -1.12, 0, 0.98, 0.62, 0.92, "pumice", open_top=True); r = im.add([(-1.48, -1.58, 0.84), (-0.22, -1.58, 0.84), (-0.22, -0.72, 1.02), (-1.48, -0.72, 1.02)]); t = im.add([(-0.85, -1.62, 1.28), (-0.85, -0.55, 1.36)])
        im.face((r[0], t[0], t[1], r[3]), "kiln"); im.face((r[1], r[2], t[1], t[0]), "kiln"); im.face((r[0], r[1], t[0]), "pumice")
        quad(im, MOVE(-0.85, -1.12, 0), 0, 0, 0.52, 0.76, 0.33, "door"); quad(im, MOVE(1.35, -0.35, 0), 0.05, 0.16, 0.38, 0.32, 0.88, "window")
    return cut(im)


# ------------------------------------------------------------ the tents, one a desert
def tent_saffron(level):
    """The Saffron Expanse's caravan tent: long, stripes from the ridge down to the hem, a sagging ridge between two poles, a pennant on one of them, the flap open."""
    im = IM("tent-saffron-" + level); m = dict(near=7, mid=5, far=3)[level]
    z = lambda t: 2.55 - 0.42 * math.sin(math.pi * t)
    top = im.add([(-1.25 + 2.5 * k / m, 0, z(k / m)) for k in range(m + 1)])
    for s in (-1, 1):
        E = im.add([(-2.15 + 4.3 * k / m, s * 1.30, 0.92) for k in range(m + 1)]); F = im.add([(-2.0 + 4.0 * k / m, s * 1.12, 0.0) for k in range(m + 1)])
        for k in range(m): q = "tent1" if k % 2 == 0 else "tent2"; im.face((E[k], E[k + 1], top[k + 1], top[k]), q); im.face((F[k], F[k + 1], E[k + 1], E[k]), q)
    for s, t in ((-1, top[0]), (1, top[-1])):
        im.face(im.add([(s * 2.0, -1.12, 0), (s * 2.0, 1.12, 0), (s * 2.15, 1.30, 0.92), (s * 2.15, -1.30, 0.92)]), "tent2"); a = im.add([(s * 2.15, -1.30, 0.92), (s * 2.15, 1.30, 0.92)]); im.face((a[0], a[1], t), "tent2")
    if level != "far":
        im.face(im.add([(-1.05, -1.20, 0.0), (-0.15, -1.20, 0.0), (-0.45, -1.30, 0.86), (-0.78, -1.30, 0.86)]), "dark"); flag(im, 1.25, 0, 2.45, 0.95, 0.95, level, "pennon")
        K.tube(im, [(-1.25, 0, 2.45), (-1.25, 0, 2.95)], 0.09, seg=4, mat="beam", caps=False)
    return cut(im)


def tent_deep(level):
    """The Deep Desert's tent: long and low, brown goat hair over two poles, pale stripes woven in, a pale hem along its open side, a rug airing beside it."""
    im = IM("tent-deep-" + level); n = level == "near"
    X = (-2.35, -1.05, 0.0, 1.05, 2.35); Z = {-2.35: 0.35, -1.05: 1.75, 0.0: 1.28, 1.05: 1.75, 2.35: 0.35}
    R = im.add([(x, 0.15, Z[x]) for x in X]); H = im.add([(x * 1.08, -1.05, 0.42 + 0.42 * Z[x]) for x in X]); F = im.add([(x * 1.10, -1.30, 0.34 + 0.40 * Z[x]) for x in X]); B = im.add([(x * 1.12, 1.45, 0.0) for x in X])
    for i, t in enumerate((0.58, 0.40, 0.38, 0.20)):                                    # a panel; near and in the middle a pale stripe is woven into it
        S = [(0.0, t, "goat"), (t, t + 0.22, "goat2"), (t + 0.22, 1.0, "goat")] if level != "far" else [(0.0, 1.0, "goat")]
        at = lambda L, u: L[i] if u == 0 else L[i + 1] if u == 1 else im.add([im.v[L[i]].lerp(im.v[L[i + 1]], u)])[0]
        for u, w, m in S:
            hu, hw, ru, rw, bu, bw = at(H, u), at(H, w), at(R, u), at(R, w), at(B, u), at(B, w); im.face((hu, hw, rw, ru), m); im.face((ru, rw, bw, bu), m)
        im.face((F[i], F[i + 1], H[i + 1], H[i]), "goat2")
    for s, k in ((-1, 0), (1, 4)): e = im.add([(s * 2.75, 0.2, 0.0)])[0]; im.face((R[k], H[k], e) if s < 0 else (H[k], R[k], e), "goat"); im.face((B[k], R[k], e) if s < 0 else (R[k], B[k], e), "goat")
    im.face(im.add([(-2.3, 0.5, 0.0), (2.3, 0.5, 0.0), (2.3, -1.0, 0.02), (-2.3, -1.0, 0.02)]), "dark")
    if level != "far":
        for x in (-1.12, 1.12): K.tube(im, [(x, -1.2, 0), (x, -1.2, 1.02)], 0.08, seg=4, mat="pile", caps=False)
    if n:
        for x, tx in ((-2.55, -3.1), (2.55, 3.1)): im.face(im.add([(x - 0.04, -1.25, 0.46), (x + 0.04, -1.25, 0.46), (tx + 0.04, -1.8, 0.0), (tx - 0.04, -1.8, 0.0)]), "guy")
        im.face(im.add([(-2.35, -2.55, 0.03), (-0.75, -2.72, 0.03), (-0.62, -2.05, 0.03), (-2.20, -1.88, 0.03)]), "tent1"); im.face(im.add([(-1.95, -2.59, 0.05), (-1.72, -2.62, 0.05), (-1.57, -1.95, 0.05), (-1.80, -1.92, 0.05)]), "rug")      # a rug airing in the sun, off to one side: before the opening it was a tongue, two cushions inside were eyes
    return cut(im)


def tent_crimson(level):
    """The Crimson Divide's tent: a tall cone of hides with a pale band, its poles standing out at the top."""
    im = IM("tent-crimson-" + level); m = dict(near=9, mid=7, far=5)[level]; n = level == "near"
    ring = lambda r, z: im.add([(r * math.cos(2 * math.pi * (k + 0.2) / m), r * math.sin(2 * math.pi * (k + 0.2) / m), z) for k in range(m)])
    S = [ring(1.45, 0.0), ring(1.06, 0.92), ring(0.82, 1.42), ring(0.17, 2.85)] if level != "far" else [ring(1.45, 0.0), ring(0.17, 2.85)]
    for k, (a, b) in enumerate(zip(S, S[1:])): im.bridge(a, b, "hide2" if k == 1 else "hide")
    im.cap(S[-1], "dark")
    if level != "far":
        for a in (20, 100, 170, 250, 320) if n else (20, 140, 260):
            q = math.radians(a); K.tube(im, [(0.10 * math.cos(q), 0.10 * math.sin(q), 2.7), (0.42 * math.cos(q), 0.42 * math.sin(q), 3.35 + 0.12 * math.sin(3 * q))], [0.07, 0.05], seg=3, mat="pile", caps=False)
        im.face(im.add([(-0.62, -1.42, 0.0), (0.12, -1.52, 0.0), (-0.16, -1.02, 1.05)]), "dark")
    return cut(im)


# ------------------------------------------------------------ fields and walls
def field(level, kind):
    """A small field with an uneven rim, its rows along its length. Kind 1: ripe corn, a part of it mown, the sheaves lying as small heaps; kind 2: rows of greens on dark soil. No ink: with lines it is a tray."""
    im = IM(f"field-{kind}-" + level); n = level == "near"
    Q = [(-4.0, -2.0), (-1.2, -2.5), (2.0, -2.25), (4.1, -2.4), (4.3, 0.2), (3.8, 2.2), (0.6, 2.5), (-2.4, 2.15), (-3.9, 2.4), (-4.2, 0.3)]
    im.cap(im.add([(x, y, 0.03) for x, y in Q]), "soil" if kind == 2 else "stubble")
    def across(y):                                            # where a row at y begins and ends: inside the rim
        xs = [a[0] + (b[0] - a[0]) * (y - a[1]) / (b[1] - a[1]) for a, b in zip(Q, Q[1:] + Q[:1]) if (a[1] <= y) != (b[1] <= y)]; return min(xs) + 0.18, max(xs) - 0.18
    m = dict(near=8, mid=6, far=3)[level]
    for k in range(m):
        y = -2.0 + 4.0 * (k + 0.5) / m; w = 4.0 / m * (0.40 if kind == 2 else 0.47)
        if kind == 1 and y < -0.35: continue
        h = 0.50 if kind == 1 else 0.30; mat = ("wheat" if k % 2 else "wheat2") if kind == 1 else ("crop" if k % 3 else "crop2")
        x0, x1 = across(y); x0 += 0.25 * math.sin(5 * k); x1 -= 0.25 * math.sin(3 * k + 1) + 0.1
        a = im.add([(x0, y - w, 0.0), (x0 + 0.08, y - w * 0.55, h), (x0 + 0.08, y + w * 0.55, h), (x0, y + w, 0.0)]); b = im.add([(x1, y - w, 0.0), (x1 - 0.08, y - w * 0.55, h), (x1 - 0.08, y + w * 0.55, h), (x1, y + w, 0.0)])
        im.bridge(a, b, mat, closed=False); im.face(a, mat); im.face(tuple(reversed(b)), mat)
    if kind == 1 and n:
        for x, y in ((-3.1, -1.35), (-1.5, -0.95), (-0.3, -1.75), (1.4, -1.05), (3.0, -1.55)): K.lathe(im, [(0.46, 0.0), (0.34, 0.36), (0.0, 0.58)], seg=6, mat="sheaf", axis_matrix=MOVE(x, y, 0))
    return cut(im)


def drywall(level):
    """A dry-stone wall, a piece of 8: a low bank of stones that swings a little, a course of upright ones on top, one place where it has slipped."""
    im = IM("wall-1-" + level); n = dict(near=9, mid=4, far=2)[level]; rnd = random.Random(5)
    P = [(-4 + 8 * k / n, 0.28 * math.sin(k / n * math.pi * 1.5), 0.62 + (0.05 * math.sin(4.1 * k) if level == "near" else 0)) for k in range(n + 1)]
    if level == "near": P[6] = (P[6][0], P[6][1], 0.34)
    R = [im.add([(x, y - 0.36, -0.03), (x, y - 0.22, h), (x, y + 0.22, h), (x, y + 0.36, -0.03)]) for x, y, h in P]
    for i, (a, b) in enumerate(zip(R, R[1:])): im.bridge(a, b, "croft1", closed=False)
    im.face(R[0], "croft1"); im.face(tuple(reversed(R[-1])), "croft1")
    if level == "near":
        for k in range(n):
            if k in (5, 6): continue
            x, y = (P[k][0] + P[k + 1][0]) / 2, (P[k][1] + P[k + 1][1]) / 2; box(im, x, y, (P[k][2] + P[k + 1][2]) / 2 - 0.05, 0.84, 0.44, 0.17 + 0.05 * rnd.random(), "croft2" if k % 3 == 1 else "croft1", rnd.uniform(-5, 5))
        for x, y, s in ((1.0, -0.62, 0.24), (1.55, -0.55, 0.18)): box(im, x, y, 0, s * 1.4, s, s, "croft2", 25 * x)
    return cut(im)


# ------------------------------------------------------------ travellers, ruins, towers
def camp(level):
    """A traveller's camp: a small ridge tent, a fire in a ring of stones, a log to sit on."""
    im = IM("camp-" + level); n = level == "near"
    a = im.add([(-1.75, -0.75, 0), (-0.75, -0.95, 1.55), (0.1, -1.05, 0)]); b = im.add([(-1.55, 1.05, 0), (-0.55, 0.95, 1.35), (0.3, 0.85, 0)])
    im.bridge(a, b, "cloth", closed=False); im.face(tuple(reversed(b)), "cloth"); im.face(im.add([(-1.62, -0.72, 0), (-0.75, -0.88, 1.4), (-0.02, -0.98, 0)]), "dark")
    if level != "far":
        K.tube(im, [(-0.78, -1.02, 0), (-0.75, -1.0, 1.85)], 0.07, seg=4, mat="pile", caps=False)
        K.lathe(im, [(0.62, 0.0), (0.46, 0.22), (0.30, 0.05), (0.0, 0.05)], seg=8 if n else 6, mat="ash", axis_matrix=MOVE(1.45, -0.75, 0))
    K.lathe(im, [(0.30, 0.0), (0.22, 0.35), (0.0, 0.95)] if n else [(0.34, 0.0), (0.0, 0.9)], seg=5 if n else 4, mat="fire", axis_matrix=MOVE(1.45, -0.75, 0.05))
    if n: K.tube(im, [(2.55, -1.75, 0.18), (2.85, -0.45, 0.18)], 0.20, seg=6, mat="log2"); K.tube(im, [(2.35, -1.2, 0.0), (1.5, -0.75, 1.35), (0.75, -1.35, 0.0)], 0.05, seg=3, mat="pile", caps=False)
    im.moved(Matrix.Scale(1.3, 4))
    return cut(im)


def slab(im, P, y, t, mat):
    """An upright piece of wall in the plane of x and z, cut to the outline P, t thick."""
    a, b = im.add([(x, y - t / 2, z) for x, z in P]), im.add([(x, y + t / 2, z) for x, z in P]); im.bridge(a, b, mat); im.cap(a, mat); im.cap(list(reversed(b)), mat)


def ruin_house(level):
    """What is left of a house: the northern gable with its chimney and an empty window still stands, the walls beside it run down to low rubble, grass inside, a beam on the ground."""
    im = IM("ruin-1-" + level); n = level == "near"
    G = [(-1.85, 0), (1.85, 0), (1.85, 0.95), (1.45, 1.35), (0.65, 1.95), (0.15, 2.65), (-0.45, 2.45), (-1.05, 1.75), (-1.85, 1.35)] if level != "far" else [(-1.85, 0), (1.85, 0), (1.85, 1.05), (0.15, 2.65), (-1.85, 1.35)]
    slab(im, G, 1.05, 0.38, "ruin1")
    if level != "far": quad(im, MOVE(0, 1.05, 0), -0.62, 0.75, 0.55, 0.62, 0.20, "dark", True)
    for sx, h, q in ((-1, 0.95, 0.25), (1, 0.62, 0.55)):
        w = IM("w"); slab(w, [(-1.35, 0), (0.95, 0), (0.95, h), (0.25, h * 0.62), (-0.55, 0.40), (-1.35, q)] if level != "far" else [(-1.35, 0), (0.95, 0), (0.95, h), (-1.35, q)], 0, 0.36, "ruin1"); im.merge(w, MOVE(sx * 1.68, -0.05, 0) @ ROT("Z", 90))
    if level != "far":
        box(im, 1.05, 1.22, 0, 0.66, 0.60, 3.0, "ruin2"); im.face(im.add([(-1.5, -1.25, 0.03), (0.2, -1.6, 0.03), (1.5, -1.15, 0.03), (1.5, 0.86, 0.03), (-1.5, 0.86, 0.03)]), "floor")
        slab(im, [(-1.85, 0), (-0.75, 0), (-0.95, 0.30), (-1.85, 0.42)], -1.25, 0.36, "ruin1")
    if n:
        crag(im, 0.75, 0.35, 0.40, 0.30, 0.30, level, 35, mat="ruin2", top="ruintop", n=5); crag(im, 1.35, -1.45, 0.48, 0.38, 0.38, level, 31, mat="ruin2", top="ruintop", n=5); crag(im, 0.45, -1.55, 0.30, 0.26, 0.22, level, 33, mat="ruin2", top="ruintop", n=5)
    return cut(im)


def ruin_hall(level):
    """What is left of an old hall: a floor of slabs broken off at two corners, a row of three stout columns that still carry their beam, a broken one, a lying one."""
    im = IM("ruin-2-" + level); n = level == "near"; seg = dict(near=7, mid=6, far=4)[level]
    F = [(-2.6, -1.0), (-1.5, -1.75), (0.6, -1.6), (1.2, -0.95), (2.45, -0.75), (2.6, 1.7), (-2.6, 1.8)]
    a, b = im.add([(x * 1.06, y * 1.06, -0.05) for x, y in F]), im.add([(x, y, 0.32) for x, y in F]); im.bridge(a, b, "ruin2"); im.cap(b, "ruin1")
    def col(x, y, h, whole=True): K.lathe(im, [(0.46, 0.0), (0.36, h), (0.0, h)] if not (whole and n) else [(0.56, 0.0), (0.56, 0.20), (0.42, 0.24), (0.36, h - 0.24), (0.56, h), (0.0, h)], seg=seg, mat="ruin1", axis_matrix=MOVE(x, y, 0.32))
    for x in (-1.95, -0.55, 0.85): col(x, 1.05, 2.5) if level != "far" else box(im, x, 1.05, 0.32, 0.7, 0.7, 2.5, "ruin1", open_top=True)
    slab(im, [(-2.5, 2.82), (1.35, 2.82), (1.55, 3.05), (1.25, 3.42), (-2.5, 3.42)] if level != "far" else [(-2.5, 2.82), (1.4, 2.82), (1.4, 3.42), (-2.5, 3.42)], 1.05, 0.85, "ruin2")
    if level != "far":
        col(2.05, 0.95, 1.05, False); col(-1.95, -0.65, 0.65, False)
        K.lathe(im, [(0.0, 0.0), (0.38, 0.0), (0.34, 1.7), (0.0, 1.7)], seg=seg, mat="ruin1", axis_matrix=MOVE(-0.75, -0.55, 0.68) @ ROT("Z", -14) @ ROT("Y", 90))
    if n: crag(im, 2.05, -1.35, 0.48, 0.38, 0.40, level, 41, mat="ruin2", top="ruintop", n=5); crag(im, -2.75, -1.55, 0.34, 0.30, 0.30, level, 43, mat="ruin2", top="ruintop", n=5)
    return cut(im)


def watchtower(level, empty=False):
    """A lone watchtower: a square foot of stone that narrows, a wooden room that stands out over it, a hipped roof. Empty: the room is gone, the stone is broken off aslant, two beams still stand out."""
    im = IM(("tower-2-" if empty else "tower-1-") + level); n = level == "near"
    ring = lambda r, z: im.add([(-r, -r, z), (r, -r, z), (r, r, z), (-r, r, z)])
    if empty:
        S = [ring(1.25, 0.0), ring(1.05, 0.7)] if level != "far" else [ring(1.2, 0.0)]
        for a, b in zip(S, S[1:]): im.bridge(a, b, "ruin1")
        P = [(-0.90, -0.90, 3.55), (-0.25, -0.92, 3.15), (0.05, -0.92, 2.45), (0.92, -0.92, 2.15), (0.92, 0.10, 2.75), (0.92, 0.92, 2.60), (0.0, 0.90, 3.45), (-0.88, 0.88, 4.45), (-0.89, 0.0, 4.05)]
        f = S[-1]; T0 = im.add(P); I0 = im.add([(x * 0.62, y * 0.62, h - 0.06) for x, y, h in P]); D0 = im.add([(x * 0.60, y * 0.60, 1.9) for x, y, h in P])
        im.face((f[0], f[1], T0[3], T0[2], T0[1], T0[0]), "ruin1"); im.face((f[1], f[2], T0[5], T0[4], T0[3]), "ruin1"); im.face((f[2], f[3], T0[7], T0[6], T0[5]), "ruin1"); im.face((f[3], f[0], T0[0], T0[8], T0[7]), "ruin1")
        im.bridge(T0, I0, "ruin2"); im.bridge(I0, D0, "ruin2"); im.cap(D0, "dark")
        if level != "far":
            quad(im, MOVE(0, 0, 0), -0.25, 0.0, 0.62, 1.05, 1.27, "dark"); K.tube(im, [(-1.45, -0.55, 3.0), (-0.5, -0.55, 3.0)], 0.12, seg=4, mat="log"); K.tube(im, [(-1.65, 0.45, 3.1), (-0.5, 0.45, 3.1)], 0.12, seg=4, mat="log")
        if n: crag(im, 1.75, -0.55, 0.52, 0.40, 0.42, level, 61, mat="ruin2", top="ruintop", n=5); crag(im, 1.45, -1.45, 0.36, 0.30, 0.28, level, 63, mat="ruin2", top="ruintop", n=5); crag(im, 2.25, 0.35, 0.32, 0.28, 0.24, level, 65, mat="ruin2", top="ruintop", n=5)
        return cut(im)
    S = [ring(1.25, 0.0), ring(1.05, 0.7), ring(0.90, 3.3)] if level != "far" else [ring(1.2, 0.0), ring(0.92, 3.3)]
    for a, b in zip(S, S[1:]): im.bridge(a, b, "stone")
    box(im, 0, 0, 3.3, 2.5, 2.5, 1.15, "log", open_top=True); im.face(list(reversed(ring(1.25, 3.3))), "log")
    K.lathe(im, [(2.05, -0.18), (0.95, 0.75), (0.0, 2.15)] if n else [(2.05, -0.18), (0.0, 2.0)], seg=4, mat="roof1", axis_matrix=MOVE(0, 0, 4.45) @ ROT("Z", 45))
    if level != "far":
        quad(im, MOVE(0, 0, 0), 0.28, 3.68, 0.95, 0.46, 1.27, "window"); quad(im, MOVE(0, 0, 0), -0.32, 0.0, 0.55, 0.95, 1.27, "door")
        flag(im, 0, 0, 6.4, 1.0, 0.9, level, "flag")
    if n: box(im, 0, 0, 3.2, 2.7, 2.7, 0.2, "beam")
    return cut(im)


def windmill(level):
    """The windmill on its hill: a white tower with a red cap, a gallery, four sails of laths and cloth, the only faces in lattice and millspar: build.py makes them a node of their own."""
    im = IM("windmill-" + level); n = level == "near"; seg = dict(near=9, mid=7, far=5)[level]
    K.lathe(im, [(1.75, 0.0), (1.35, 2.2), (1.10, 4.7), (0.0, 4.7)] if n else [(1.75, 0.0), (1.10, 4.7), (0.0, 4.7)], seg=seg, mat="mill", axis_matrix=MOVE(0, 0, 0))
    K.lathe(im, [(1.42, -0.06), (1.05, 0.95), (0.0, 1.55)] if level != "far" else [(1.42, -0.06), (0.0, 1.5)], seg=seg, mat="roof1", axis_matrix=MOVE(0, 0, 4.7))
    if level != "far":
        if n: K.lathe(im, [(1.95, 0.0), (1.95, 0.20), (1.3, 0.20)], seg=seg, mat="plank", axis_matrix=MOVE(0, 0, 1.75))
        quad(im, MOVE(0, 0, 0), 0.0, 0.0, 0.7, 1.0, 1.74, "door", True); quad(im, MOVE(0, 0, 0), 0.32, 3.2, 0.40, 0.46, 1.24, "window")
    c = Vector((0, -1.55, 5.05))
    if level != "far": K.tube(im, [(0, -0.6, 5.05), (0, -1.75, 5.05)], 0.20, seg=5, mat="beam")
    for k in range(4):
        t = math.radians(24 + 90 * k); d, s = Vector((math.sin(t), 0, math.cos(t))), Vector((math.cos(t), 0, -math.sin(t)))
        if n:
            K.tube(im, [c + d * 0.1, c + d * 3.5], 0.09, seg=4, mat="millspar", caps=False)
            im.face(im.add([c + d * 0.7 + Vector((0, 0.05, 0)), c + d * 3.4 + Vector((0, 0.05, 0)), c + d * 3.4 + s * 0.92 + Vector((0, -0.12, 0)), c + d * 0.7 + s * 0.75 + Vector((0, -0.12, 0))]), "lattice")
            for q in (1.4, 2.1, 2.8): im.face(im.add([c + d * q + Vector((0, -0.08, 0)), c + d * (q + 0.13) + Vector((0, -0.08, 0)), c + d * (q + 0.13) + s * 0.86 + Vector((0, -0.2, 0)), c + d * q + s * 0.84 + Vector((0, -0.2, 0))]), "millspar")
        else:
            e = Vector((0, -0.08, 0)); im.face(im.add([c + d * 0.5, c + d * 3.5, c + d * 3.5 + s * 0.98, c + d * 0.5 + s * 0.8]), "lattice"); im.face(im.add([c + e - s * 0.14, c + e + d * 3.6 - s * 0.14, c + e + d * 3.6 + s * 0.16, c + e + s * 0.16]), "millspar")
            if level == "mid": im.face(im.add([c + e + d * 1.9, c + e + d * 2.12, c + e + d * 2.12 + s * 0.90, c + e + d * 1.9 + s * 0.88]), "millspar")
    return cut(im)


# ------------------------------------------------------------ water, the pits
def pier(level):
    """A pier, a piece of 4 that is laid end to end from the shore out along +x: a walk of planks, their seams without ink, a pair of piles a piece."""
    im = IM("pier-" + level); n = level == "near"
    box(im, 0, 0, 0.42, 4.0, 1.7, 0.20, "deck")
    if level != "far":
        m = 6 if n else 3
        for k in range(1, m + 1): x = -2 + 4 * k / m - 2 / m; im.face(im.add([(x - 0.05, -0.85, 0.625), (x + 0.05, -0.85, 0.625), (x + 0.05, 0.85, 0.625), (x - 0.05, 0.85, 0.625)]), "seam")
    for y in (-0.95, 0.95): K.tube(im, [(0, y, -0.4), (0, y, 1.0 if y < 0 else 0.9)], 0.22, seg=6 if n else 4, mat="pile")
    return cut(im, 0.0)


def boat(level):
    """A fishing boat: small, a slanting sail, a basket and a net over the side."""
    im = IM("boat-" + level); n = dict(near=12, mid=8, far=6)[level]
    def ring(l, w, z, up): return im.add([(l * math.cos(a), w * math.sin(a) * (1.0 - 0.18 * math.cos(a)), z + up * abs(math.cos(a)) ** 3) for a in [2 * math.pi * k / n for k in range(n)]])
    r = [ring(1.35, 0.42, -0.1, 0.1), ring(1.95, 0.72, 0.55, 0.42), ring(1.75, 0.56, 0.55, 0.42)]
    im.bridge(r[0], r[1], "hull2"); im.bridge(r[1], r[2], "plank"); d = ring(1.55, 0.48, 0.28, 0.2); im.bridge(r[2], d, "hull"); im.cap(d, "plank")
    K.tube(im, [(0.35, 0, 0.3), (0.35, 0, 3.0)], [0.10, 0.07], seg=4 if level == "near" else 3, mat="beam", caps=False)
    a, b, c = Vector((1.55, -0.32, 1.05)), Vector((-1.05, 0.28, 3.75)), Vector((-1.35, 0.42, 0.95))   # the yard slants from the bow up to the stern; the sail bellies to the south
    if level != "far":
        K.tube(im, [a, b], [0.08, 0.05], seg=4, mat="beam", caps=False); mid = (a + b) / 2; g = (a + b + c) / 3 + Vector((0.05, -0.55, 0.0)); q = im.add([a, mid, b, (b + c) / 2, c, (a + c) / 2]); o = im.add([g])[0]
        for i in range(6): im.face((q[i], q[(i + 1) % 6], o), "sail3")
    else: im.face(im.add([a, b, c]), "sail3")
    if level == "near": K.lathe(im, [(0.24, 0.0), (0.30, 0.34), (0.0, 0.30)], seg=6, mat="net", axis_matrix=MOVE(-0.9, -0.05, 0.42))
    return im


def claim(level):
    """A claim on the Starpit Plain: a stout stake with a painted head and a board nailed on aslant, from it a rope with rags to two low pegs: a stretch of the pit's rim roped off."""
    im = IM("claim-" + level); n = level == "near"
    a, b = Vector((-1.5, 0, -0.05)), Vector((-1.35, 0.05, 2.55)); K.tube(im, [a, a.lerp(b, 0.80)], 0.24, seg=4, mat="stake", caps=False); K.tube(im, [a.lerp(b, 0.80), b], 0.28, seg=4, mat="pennon")
    one = IM("t"); box(one, 0, 0, -0.42, 1.70, 0.14, 0.84, "tag"); im.merge(one, MOVE(-1.30, -0.32, 1.38) @ ROT("Y", -9))
    G = [Vector((0.75, 0.35, 0)), Vector((2.35, -0.55, 0))]; h = [a.lerp(b, 0.52), G[0] + Vector((0, 0, 0.85)), G[1] + Vector((0, 0, 0.80))]
    for p in G: K.tube(im, [p - Vector((0, 0, 0.05)), p + Vector((0.08, 0, 1.05))], 0.17, seg=4, mat="stake")
    if level != "far":
        for p, q in zip(h, h[1:]):
            m = (p + q) / 2 - Vector((0, 0, 0.24)); K.tube(im, [p, m, q], 0.05, seg=3, mat="guy", caps=False); im.face(im.add([m + Vector((-0.24, -0.06, 0.05)), m + Vector((0.24, -0.06, 0.05)), m + Vector((0.20, -0.08, -0.42)), m + Vector((0.0, -0.08, -0.26)), m + Vector((-0.20, -0.08, -0.42))]), "pennon")
    if n: crag(im, -1.95, -0.10, 0.36, 0.30, 0.30, level, 51, mat="ruin2", top="ruintop", n=5); crag(im, -1.10, -0.50, 0.28, 0.24, 0.22, level, 53, mat="ruin2", top="ruintop", n=5)
    return cut(im)


HOUSES = {"alder-vale": house_vale, "stoneveil-foothills": house_foothills, "verdant-reach": house_verdant, "sunward-coast": house_sunward, "stormwake-hills": house_stormwake,
          "gloamfen-marsh": house_gloamfen, "mirrormere-basin": house_mirrormere, "duskpine-forest": house_duskpine, "high-stoneveil": house_highstoneveil, "hollow-tors": house_hollowtors,
          "starpit-plain": house_starpit, "low-city": house_lowcity, "verdigris-jungle": house_verdigris, "bloodstone-coast": house_bloodstone, "cinder-isle": house_cinder,
          "tent-saffron-expanse": tent_saffron, "tent-deep-desert": tent_deep, "tent-crimson-divide": tent_crimson}
BUILDINGS = {"field-1": lambda level: field(level, 1), "field-2": lambda level: field(level, 2), "stone-wall": drywall, "camp": camp, "ruin-1": ruin_house, "ruin-2": ruin_hall,
             "watchtower": watchtower, "watchtower-empty": lambda level: watchtower(level, True), "windmill": windmill, "pier": pier, "boat": boat, "claim": claim}
