# GM3 step 9: Roundtable's crossbow parts (the heft, the mechanism, the string) and the plain bolt.
# Frame: the fist's line Z up through the grip under the stock, the bolt's way +X, the prod across Y. The measures the
# clips hold it by are the type's (specs.CROSSBOWS): the grip, the stock's middle line, where the other hand closes.
import math

from mathutils import Vector

import itemkit as K
from itemkit import IM, MOVE, ROT
import forge as F


def stock_stations(spec):
    """(x, half width, half height, middle height) down the stock: cut away over the grip so the fist has room, slim
    where the other hand closes round it, rising a little to the butt."""
    z = spec["stock_z"]
    return [(-0.240, 0.0140, 0.0150, z + 0.0110), (-0.232, 0.0185, 0.0185, z + 0.0105), (-0.150, 0.0185, 0.0180, z + 0.0090),
            (-0.060, 0.0180, 0.0165, z + 0.0075), (0.040, 0.0175, 0.0155, z + 0.0055), (0.070, 0.0175, 0.0205, z),
            (0.120, 0.0165, 0.0190, z), (0.240, 0.0160, 0.0180, z), (0.340, 0.0165, 0.0185, z), (0.412, 0.0170, 0.0190, z),
            (0.420, 0.0140, 0.0160, z)]


def stock_at(spec, x):
    """(half width, half height, middle height) of the stock at x."""
    stations = stock_stations(spec)
    for (x0, w0, h0, c0), (x1, w1, h1, c1) in zip(stations, stations[1:]):
        if x <= x1:
            t = min(max((x - x0) / (x1 - x0), 0.0), 1.0)
            return w0 + (w1 - w0) * t, h0 + (h1 - h0) * t, c0 + (c1 - c0) * t
    return stations[-1][1:]


def bolt_line(spec):
    """The bolt's middle height: lying in the stock's top."""
    return spec["stock_z"] + 0.0222


def prod_height(spec):
    return spec["stock_z"] + 0.0080


def prod_path(spec, count=41):
    """The spanned prod's middle line from one tip to the other, [(x, y)]: drawn, its tips come back and in."""
    px, half = spec["prod_x"], spec["prod_half"]
    tip_x, tip_y = px - 0.105, half * 0.93
    pts = []
    for i in range(count):
        s = -1 + 2 * i / (count - 1)
        pts.append((px - (px - tip_x) * abs(s) ** 1.75, tip_y * s))
    return pts


def _crown_cheek(im, x, way, half, mat, y):
    """Three points of a crown lying on a cheek of the stock, from x toward `way` (+1 or -1), the middle one longest."""
    h = half
    outline = [(0.0, -h), (0.012, -h), (0.030, -h * 0.66), (0.014, -h * 0.33), (0.038, 0.0), (0.014, h * 0.33), (0.030, h * 0.66),
               (0.012, h), (0.0, h)]
    return [(x + way * dx, dz) for dx, dz in outline], y


def heft(P, kind, spec):
    """heft: the crossbow's stock with the grip under it. Shod at the butt, capped and banded; gilded, a lily on each
    cheek and a stone under the grip; a crown at the butt and a line down the fore-end; the twelve seats, six stones a
    side."""
    tier = P.tier
    body, metal, trim = P.m("body"), P.m("metal"), P.m("trim")
    fitting = metal if tier < 2 else trim
    F.block_x(P.piece("stock", 35.0), stock_stations(spec), body, corner=0.0070, steps=3)
    g0, g1 = spec["grip"]
    r = spec["grip_r"]
    # The grip: a wrapped handle the fist closes on, a neck into the stock above it and a foot below.
    wound = IM("wrap")
    F.grip(wound, g1 - 0.006 - (g0 + 0.006), r, r * 0.90, P.m("wrap"), top=g1 - 0.006, turns=5, barrel=0.07)
    P.piece("wrap", 22.0).merge(wound)
    grip = P.piece("grip", 40.0)
    F.rod(grip, [(g1 - 0.008, r * 1.02), (g1 - 0.002, r * 1.10), (g1 + 0.010, r * 1.22)], body, seg=24, oval=0.90)
    w0, h0, c0 = stock_at(spec, 0.0)
    bottom = c0 - h0
    flare = IM("flare")                                   # the neck swells front and back into the stock, as a pistol grip's
    F.rod(flare, [(g1 + 0.002, r * 1.16), (bottom - 0.010, r * 1.30), (bottom - 0.003, r * 1.62), (bottom + 0.006, r * 2.05)], body, seg=28,
          oval=min(0.62, (w0 * 0.96) / (r * 2.05)))
    grip.merge(flare, MOVE(0.004, 0, 0))
    F.rod(grip, [(g0 - 0.012, r * 0.80), (g0 - 0.008, r * 1.24), (g0, r * 1.30), (g0 + 0.006, r * 1.10), (g0 + 0.009, r * 0.98)], body, seg=24,
          oval=0.90)
    if tier >= 1:
        fittings = P.piece("fittings")
        _, _, cz = stock_at(spec, -0.236)
        F.block_x(fittings, [(-0.2475, 0.0160, 0.0160, cz), (-0.2440, 0.0200, 0.0200, cz), (-0.2250, 0.0200, 0.0200, cz)], fitting, corner=0.0075)
        F.rod(fittings, [(g0 - 0.016, r * 0.70), (g0 - 0.013, r * 1.30), (g0 - 0.0075, r * 1.34), (g0 - 0.0065, r * 1.20)], fitting, seg=24, oval=0.90)
        w, h, cz = stock_at(spec, 0.245)
        F.block_x(fittings, [(0.2385, w + 0.0006, h + 0.0006, cz), (0.2405, w + 0.0018, h + 0.0018, cz), (0.2495, w + 0.0018, h + 0.0018, cz),
                             (0.2515, w + 0.0006, h + 0.0006, cz)], fitting, corner=0.0075)
    if tier >= 2:
        w, h, cz = stock_at(spec, -0.150)
        for face in (-1, 1):
            F.plate_xz(P.piece("lily", 30.0), F.lily_full(0.030), 0.0024, 0.0008, trim, at=(-0.150, cz - 0.003), y=face * (w + 0.0006))
        K.gem(P.piece("stone"), (0.0, 0.0, g0 - 0.0155), 0.0085, facets=8, mat=P.m("gem"), axis_matrix=ROT("X", 180), back=False, height=0.5)
    if tier >= 3:
        w, h, cz = stock_at(spec, -0.215)
        for face in (-1, 1):
            outline, y = _crown_cheek(None, -0.2255, 1, h - 0.0035, trim, face * (w + 0.0004))
            F.plate_xz(P.piece("crown", 30.0), outline, 0.0026, 0.0008, trim, at=(0.0, cz), y=y)
            pts = []
            for i in range(25):
                x = 0.262 + (0.336 - 0.262) * i / 24 if tier >= 4 else 0.100 + (0.228 - 0.100) * i / 24
                ww, _, c = stock_at(spec, x)
                pts.append((x, face * (ww + 0.0003), c - (0.008 if tier >= 4 else 0.0)))
            F.strip_on(P.piece("line"), pts, 0.0019, 0.0011, P.m("inlay"))
    if tier >= 4:
        stones = P.piece("stones")
        for x in (-0.118, -0.096, -0.074, 0.270, 0.298, 0.326):
            w, h, cz = stock_at(spec, x)
            for face in (-1, 1):
                K.gem(stones, (x, face * (w - 0.0004), cz + (0.004 if x > 0 else 0.0)), 0.0048, facets=6, mat=P.m("gem"),
                      axis_matrix=ROT("X", -90 * face), back=False, height=0.5)


def mechanism(P, kind, spec):
    """mechanism: the prod in its iron housing, the lock (the nut between its plates, the trigger) and the stirrup.
    Riveted; gilded plates and tips and a stone on each lock plate; a crown behind the housing and a line along the
    prod; the table as a ring the bolt flies through."""
    import rt
    tier = P.tier
    body, edge, trim = P.m("body"), P.m("edge"), P.m("trim")
    fitting = edge if tier < 2 else trim
    z, pz, nx = spec["stock_z"], prod_height(spec), spec["nut_x"]
    path = prod_path(spec)
    n = len(path)
    radii = [0.0038 + 0.0026 * (1 - abs(-1 + 2 * i / (n - 1)) ** 1.5) for i in range(n)]
    K.tube(P.piece("prod", 40.0), [(x, y, pz) for x, y in path], radii, seg=12, mat=body, reference=(0, 0, 1), flat=1.85)
    ends = P.piece("tips", 40.0)
    for i0, i1 in ((0, 1), (n - 1, n - 2)):
        a, b = Vector((path[i0][0], path[i0][1], pz)), Vector((path[i1][0], path[i1][1], pz))
        out = (a - b).normalized()
        K.tube(ends, [a - out * 0.016, a - out * 0.002, a + out * 0.006, a + out * 0.011], [0.0048, 0.0050, 0.0058, 0.0034], seg=12,
               mat=fitting, reference=(0, 0, 1), flat=1.7)
    # the housing the prod sits in, round the stock's front
    w, h, cz = stock_at(spec, 0.380)
    housing = P.piece("housing")
    F.block_x(housing, [(0.3500, w + 0.0008, h + 0.0008, cz), (0.3530, w + 0.0024, h + 0.0024, cz), (0.4070, w + 0.0024, h + 0.0024, cz),
                        (0.4100, w + 0.0008, h + 0.0008, cz)], body, corner=0.0078)
    # the stirrup: a loop ahead of the stock, in the prod's plane
    loop = K.curve_points([(0.404, 0.0120, cz), (0.432, 0.0300, cz), (0.458, 0.0440, cz), (0.484, 0.0380, cz), (0.500, 0.0200, cz),
                           (0.505, 0.0, cz), (0.500, -0.0200, cz), (0.484, -0.0380, cz), (0.458, -0.0440, cz), (0.432, -0.0300, cz),
                           (0.404, -0.0120, cz)], 49)
    K.tube(P.piece("stirrup", 40.0), loop, 0.0046, seg=10, mat=body, reference=(0, 0, 1), flat=0.9)
    # the lock: the nut across the stock's top between two plates, the trigger under it
    w, h, cz = stock_at(spec, nx)
    top = cz + h
    lock = P.piece("lock")
    plate = [(-0.040, top - 0.014), (-0.030, top - 0.027), (0.030, top - 0.027), (0.040, top - 0.014), (0.030, top - 0.001),
             (-0.030, top - 0.001)]
    for face in (-1, 1):
        F.plate_xz(lock, plate, 0.0028, 0.0009, body if tier < 2 else trim, at=(nx, 0.0), y=face * (w + 0.0010))
    K.lathe(P.piece("nut", 35.0), [(0.0, -0.0150), (0.0086, -0.0150), (0.0100, -0.0132), (0.0100, 0.0132), (0.0086, 0.0150), (0.0, 0.0150)],
            seg=20, mat=edge, axis_matrix=MOVE(nx, 0, top - 0.0015) @ ROT("X", 90))
    K.tube(P.piece("trigger", 40.0), K.curve_points([(0.0500, 0, 0.036), (0.0530, 0, 0.018), (0.0600, 0, 0.003), (0.0720, 0, -0.007)], 12),
           [0.0034, 0.0034, 0.0033, 0.0032, 0.0031, 0.0030, 0.0029, 0.0028, 0.0027, 0.0026, 0.0025, 0.0023], seg=8, mat=edge,
           reference=(0, 1, 0), flat=1.7)
    if tier >= 1:
        rivets = P.piece("rivets")
        hw, hh, hc = stock_at(spec, 0.380)
        for face in (-1, 1):
            for x, zz in ((0.362, hc + 0.008), (0.398, hc + 0.008), (0.362, hc - 0.008), (0.398, hc - 0.008)):
                K.bead(rivets, (x, face * (hw + 0.0024), zz), 0.0030, fitting, seg=8)
            for dx in (-0.030, 0.030):
                K.bead(rivets, (nx + dx, face * (w + 0.0024), top - 0.014), 0.0026, edge if tier < 2 else body, seg=8)
        rims = P.piece("rims")
        for x in (0.3545, 0.4055):
            F.block_x(rims, [(x - 0.0022, hw + 0.0026, hh + 0.0026, hc), (x - 0.0010, hw + 0.0040, hh + 0.0040, hc),
                             (x + 0.0010, hw + 0.0040, hh + 0.0040, hc), (x + 0.0022, hw + 0.0026, hh + 0.0026, hc)], fitting, corner=0.0085)
    if tier >= 2:
        K.face_gems(P.piece("stone"), nx, top - 0.014, w + 0.0022, 0.0068, P.m("gem"))
    if tier >= 3:
        hw, hh, hc = stock_at(spec, 0.340)
        for face in (-1, 1):
            outline, y = _crown_cheek(None, 0.3500, -1, hh - 0.0030, trim, face * (hw + 0.0004))
            F.plate_xz(P.piece("crown", 30.0), outline, 0.0026, 0.0008, trim, at=(0.0, hc), y=y)
        line = P.piece("line", 40.0)
        for sign in (-1, 1):
            pts = []
            for i in range(n):
                s = -1 + 2 * i / (n - 1)
                if 0.16 < sign * s < 0.90:
                    a, b = path[max(i - 1, 0)], path[min(i + 1, n - 1)]
                    t = Vector((b[0] - a[0], b[1] - a[1], 0.0)).normalized()
                    out = Vector((abs(t.y), -t.x * (1 if t.y > 0 else -1), 0.0))
                    pts.append(Vector((path[i][0], path[i][1], pz)) + out * (radii[i] + 0.0003))
            K.tube(line, pts, 0.0017, seg=8, mat=P.m("inlay"), reference=(0, 0, 1), flat=1.3)
    if tier >= 4:
        ring = rt.table_ring(0.0250, 0.0365, 0.0042, trim, P.m("gem"), 0.0036, seg=64)
        P.piece("ring").merge(ring, MOVE(0.3960, 0, bolt_line(spec) + 0.0080) @ ROT("Y", 90))


def crossbow_string(P, kind, spec):
    """strong-string on a crossbow: drawn from the prod's tips back to the nut, served where the nut holds it."""
    path = prod_path(spec)
    pz, nx = prod_height(spec), spec["nut_x"]
    w, h, cz = stock_at(spec, nx)
    high = cz + h + 0.0050
    a, b = Vector((path[0][0], path[0][1], pz)), Vector((path[-1][0], path[-1][1], pz))
    left, right = Vector((nx + 0.004, -0.0075, high)), Vector((nx + 0.004, 0.0075, high))
    K.tube(P.piece("string", 40.0), [a, left, right, b], 0.0021, seg=6, mat=P.m("body"))
    K.tube(P.piece("serving", 40.0), [left + (a - left) * 0.13, left, right, right + (b - right) * 0.13], 0.0030, seg=8, mat=P.m("deep"))


def bolt(P, spec):
    """The plain bolt lying in the stock's top against the string: a fixed shape, no maker's."""
    zc, x0 = bolt_line(spec), spec["nut_x"] + 0.010
    x1 = spec["front"] + 0.058
    K.tube(P.piece("shaft", 40.0), [(x0, 0, zc), (x0 + 0.004, 0, zc), (x1 - 0.036, 0, zc)], [0.0030, 0.0042, 0.0042], seg=10, mat=P.m("body"))
    K.lathe(P.piece("head", 25.0), [(0.0046, -0.004), (0.0066, 0.004), (0.0, 0.040)], seg=4, mat=P.m("steel"),
            axis_matrix=MOVE(x1 - 0.040, 0, zc) @ ROT("Y", 90) @ ROT("Z", 45))
    vanes = P.piece("vanes", 30.0)
    for way in (-1, 1):
        F.plate_xz(vanes, [(0.0, 0.0030), (0.014, 0.0140), (0.050, 0.0140), (0.060, 0.0030)], 0.0012, 0.0003, P.m("wrap"), at=(x0 + 0.008, 0.0),
                   matrix=MOVE(0, 0, zc) @ ROT("X", 90 * way))
