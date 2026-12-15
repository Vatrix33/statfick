# marks13.py: the makers' marks modelled (GM3 step 13; FA LOGOS), each laid flat in XZ, out toward -Y; no side effects
# on import (the materials are made when a mark is).
import math

from mathutils import Vector

import forge as F
import itemkit as K
from itemkit import IM, MOVE, ROT


def svg(points, size):
    """FA's 32-unit logo points (y down) to a flat outline (x across, z up), `size` across."""
    return [((x - 16) / 32 * size, (16 - y) / 32 * size) for x, y in points]


def dwarven_mark(m, size, tier):
    """The hexagon ringed in bronze (gold from rare), the grey mountains, the anvil (FA 556); a red stone from epic.
    m: "band" (the ring's metal below rare), "gem"."""
    K.material("dw.gold", "#f0c860", "#a8782c", band=0.30, shine=("#fff2c0", 0.40, 0.40))
    K.material("dw.hex", "#3a2a1e", "#22180f", band=0.30)
    K.material("dw.mountain", "#7c7466", "#4e483e", band=0.30)
    K.material("dw.anvil", "#d8d1bf", "#958e7e", band=0.30)
    im = IM("dw.mark")
    hexagon = svg([(16, 2.5), (28, 9.5), (28, 22.5), (16, 29.5), (4, 22.5), (4, 9.5)], size)
    F.plate_xz(im, hexagon, 0.0032, 0.0008, "dw.hex")
    rim = [Vector((x, -0.0018, z)) for x, z in hexagon]
    K.tube(im, rim + rim[:1], 0.0022 * size / 0.06 + 0.0008, seg=6, mat=m["band"] if tier < 2 else "dw.gold", caps=False)
    F.plate_xz(im, svg([(6, 19), (11, 11), (14, 15), (18, 8), (26, 19)], size), 0.0046, 0.0008, "dw.mountain")
    F.plate_xz(im, svg([(9.5, 20.5), (22.5, 20.5), (21, 22.4), (18, 22.4), (18.6, 24.6), (13.4, 24.6), (14, 22.4), (11, 22.4)], size), 0.0056,
               0.0008, "dw.anvil")
    if tier >= 3:
        K.gem(im, (0.0, -0.0050, (16 - 5.6) / 32 * size), size * 0.07, facets=6, mat=m["gem"], back=False, axis_matrix=ROT("X", 90))
    return im


# Dwarven runes (legendary): angular glyphs of staves and branches, cut in and alight (the forge's Dwarven rune light).
# Each glyph: polylines in a cell 0.6 wide, 1 high (x across, y up).
GLYPHS = [
    [[(0.3, 0.0), (0.3, 1.0)], [(0.0, 0.70), (0.3, 1.0), (0.6, 0.70)]],                       # an arrow
    [[(0.0, 0.0), (0.0, 1.0)], [(0.0, 0.62), (0.5, 0.95)], [(0.0, 0.34), (0.5, 0.67)]],       # two branches
    [[(0.0, 0.0), (0.0, 1.0)], [(0.0, 1.0), (0.5, 0.76), (0.0, 0.52), (0.5, 0.0)]],           # a loop and a leg
    [[(0.0, 0.0), (0.0, 1.0)], [(0.6, 0.0), (0.6, 1.0)], [(0.0, 1.0), (0.6, 0.55)], [(0.6, 1.0), (0.0, 0.55)]],
    [[(0.0, 0.0), (0.0, 1.0)], [(0.0, 0.78), (0.45, 0.50), (0.0, 0.22)]],                     # a thorn
    [[(0.3, 0.0), (0.3, 1.0)], [(0.0, 1.0), (0.3, 0.60), (0.6, 1.0)]],                       # a fork
    [[(0.0, 0.0), (0.0, 1.0)], [(0.6, 0.0), (0.6, 1.0)], [(0.0, 0.70), (0.6, 0.30)]],
]


def rune_material(tier):
    """The forge's Dwarven rune light (its own light, glowing)."""
    return F.Part(f"rune{tier}", "dwarven", "star-metal", tier).m("rune")


def glyph_lines(index, place, height):
    """The glyph's polylines placed by place(x, y) (x across, y up, metres from the cell's centre)."""
    lines = []
    for line in GLYPHS[index % len(GLYPHS)]:
        pts = []
        for (x0, y0), (x1, y1) in zip(line, line[1:]):
            n = max(int(math.hypot(x1 - x0, y1 - y0) * 4), 1)
            pts += [((x0 + (x1 - x0) * k / n - 0.3) * height, (y0 + (y1 - y0) * k / n - 0.5) * height) for k in range(n)]
        pts.append(((line[-1][0] - 0.3) * height, (line[-1][1] - 0.5) * height))
        lines.append([place(x, y) for x, y in pts])
    return lines


def rune_tubes(im, lines, mat, radius=0.0011):
    for pts in lines:
        K.tube(im, pts, radius, seg=6, mat=mat)


# The Church of Talos (FA LOGOS): a navy disc ringed in gold, twelve slanted rays inside the ring, a gold bolt across.
BOLT = [(18.5, 4.5), (10.5, 17.2), (15.4, 17.2), (12.6, 27.5), (22.0, 13.4), (16.8, 13.4), (20.6, 4.5)]


def bolt_outline(height, shift=0.0):
    """The logo's lightning bolt as a flat outline (x across, z up), `height` tall, centred on its own middle."""
    s = height / 23.0
    return [((x - 16.25) * s + shift, (16.0 - y) * s) for x, y in BOLT]


def storm_logo(m, size, tier, cloth=False, plain=False):
    """The storm logo laid flat in XZ (out toward -Y), `size` across. m: "navy", "gold", "rune", "bolt". plain: a disc in
    the bolt's metal with the bolt raised (below rare); cloth: embroidered (a navy cloth disc, gold thread); the bolt
    alight at legendary."""
    K.material("ct.thread", "#f0cf68", "#b08a30", band=0.30)
    K.material("ct.navy-cloth", "#323a58", "#1c2236", band=0.30)
    im = IM("storm-logo")
    r = size / 2
    unit = size / 26.0
    thin = 0.45 if cloth else 1.0
    field = m.get("field", m["bolt"]) if plain else "ct.navy-cloth" if cloth else m["navy"]
    gold = m["bolt"] if plain else "ct.thread" if cloth else m["gold"]
    F.plate_xz(im, [(r * math.cos(2 * math.pi * k / 48), r * math.sin(2 * math.pi * k / 48)) for k in range(48)], 0.0030 * thin, 0.0008 * thin, field)
    K.torus(im, r * 0.96, max(0.0018, 0.055 * r) * thin, gold, seg=48, around=8, flat=0.6 if cloth else 1.0, matrix=ROT("X", 90) @ MOVE(0, 0, 0.0016 * thin))
    if not plain:
        for k in range(12):
            a = k * math.pi / 6
            p0 = (r * 0.93 * math.cos(a), r * 0.93 * math.sin(a))
            p1 = (r * 0.78 * math.cos(a + 0.26), r * 0.78 * math.sin(a + 0.26))
            d = Vector((p1[0] - p0[0], p1[1] - p0[1])).normalized()
            w = Vector((-d.y, d.x)) * 0.028 * r
            ray = [(p0[0] + w.x, p0[1] + w.y), (p1[0] + w.x * 0.5, p1[1] + w.y * 0.5), (p1[0] - w.x * 0.5, p1[1] - w.y * 0.5), (p0[0] - w.x, p0[1] - w.y)]
            F.plate_xz(im, ray, 0.0034 * thin, 0.0004, gold, y=-0.0006 * thin)
    bolt = m["rune"] if tier >= 4 else gold
    F.plate_xz(im, bolt_outline(23.0 * unit, 0.25 * unit), 0.0048 * thin, 0.0010 * thin, bolt, y=-0.0012 * thin)
    return im
