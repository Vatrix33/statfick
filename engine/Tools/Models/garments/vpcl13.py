# vpcl13.py: the Vampiric's clothing (GM3 step 13, the manager's scratch) on cloth13's frame. The user's answers (2026-12-16):
# Q258 gothic lace and roses: a laced corset waist, black lace at the collar, the chest and the cuffs, thorn vines
# embroidered over the cloth, red roses, no cape; Q259 hems of scalloped black lace hanging below the cloth's edge; Q260 the
# women under the coat and the garb a long narrow black gown, a slit at one side, dark stockings, heeled shoes; Q264 their
# neckline open down to the top of the bust, edged in lace, a black lace choker with a small red rose; Q265 the ladder:
# common already one red rose, uncommon adds lace and thorns, rare a garland of roses, epic gold thread, legendary the roses
# glow; Q266 the lace, the corset and the cuffs its own black with crimson lacing, the rest and the hood in the player's
# materials; Q267 the men a black waistcoat laced up the front in crimson, a fall of black lace at the throat, a red rose
# pinned beside it; Q268 the sleeves in a tight black cuff, a wide ruffle of lace falling from it over the hand.
# (GM3 step 18: the manager's step 13 module as approved, its environment switches constants at their own values.)
import math
import random

from mathutils import Vector
from mathutils.geometry import convex_hull_2d

import body
import cloth13 as C
import el
import fitkit as G
import forge as F
import hmcl13 as HC
import itemkit as K
from arm13 import Head, P
from elt13 import lump, ribbon, spline, tendril
import eltcl13 as EC
from fitkit import L, arm, both
from itemkit import IM, smoothstep
from oult13 import lay_frame
import bbcl13 as BB
import bblt13 as BL

MAKER = "vampiric"
UP = Vector((0.0, 0.0, 1.0))
K.material("vp.black", "#332932", "#171015", band=0.30)
K.material("vp.black-deep", "#282026", "#130e12", band=0.30)
K.material("vp.gown", "#352b33", "#191217", band=0.30)
K.material("vp.lace", "#2b2129", "#130d11", band=0.30)
K.material("vp.jabot", "#54464f", "#2c2229", band=0.30)
K.material("vp.cord", "#dc2b48", "#8c1428", band=0.30)
K.material("vp.under", "#1a1217", "#0c080a", band=0.30)
K.material("vp.rose-silk", "#e23248", "#a01a2d", band=0.30)
K.material("vp.rose-mid", "#b81f36", "#7c1020", band=0.30)
K.material("vp.rose-heart", "#8e1628", "#560a16", band=0.30)
K.material("vp.thorn", "#2a2027", "#130d11", band=0.30)
K.material("vp.leaf", "#3c4a3d", "#1e2721", band=0.30)
K.material("vp.gold-thread", "#e9c766", "#a98530", band=0.30)
K.material("vp.hose", "#6a5b66", "#43363f", band=0.30)
K.material("vp.stocking", "#43373f", "#241c22", band=0.30)          # (the women's dark stockings, Q306)
K.material("vp.fur", "#3b323a", "#1a1419", band=0.30)               # (the women's robe's black fur coat, Q308, Q309)
K.material("vp.fur-dark", "#282027", "#100c10", band=0.30)
K.material("vp.wool", "#36323a", "#19161c", band=0.30)              # (the coat at common and uncommon: plain black wool, Q317)
K.material("vp.wool-dark", "#27232a", "#110e12", band=0.30)
K.material("vp.shoe", "#312830", "#150f13", band=0.30)
K.material("vp.heel", "#8f1a30", "#520c19", band=0.30)
K.material("vp.eyelet", "#8d8791", "#4f4a54", band=0.30)
GOLD = "vp.gold-thread"
GOWN_HEM = 0.128
SLIT, SLIT_TOP = 30.0, 0.560
CUFF = {"robe": (0.775, 0.872), "coat": (0.800, 0.882), "garb": (0.745, 0.835)}
RUFFLE = {"robe": (0.066, 0.030), "coat": (0.036, 0.014), "garb": (0.046, 0.020)}       # (its length in metres, how far it flares)


# ------------------------------------------------------------------------------------------------ lace

def lace(im, on, u0, u1, count, rows, mat="vp.lace", thick=0.0013):
    """A band of lace with real openings: on(u, v, e) -> a point, u along it, v down from its upper edge (metres), e off the
    cloth. rows: ("eye", height, cells to a repeat) small round holes, ("arch", height, drop) pointed arches over a scalloped
    edge; `count` repeats from u0 to u1."""
    v0 = 0.0
    for r, (shape, high, extra) in enumerate(rows):
        n = count * (extra if shape == "eye" else 1)
        du = (u1 - u0) / n
        k, s_ = (3, 3) if shape == "eye" else (6, 5)
        drop = extra if shape == "arch" else 0.0
        low = [(-0.5 + i / k, 1.0 + drop / high * max(0.0, 1 - (2 * i / k - 1) ** 2) ** 0.62) for i in range(k + 1)]
        edge = [(-0.5 + i / k, 0.0) for i in range(k)] + [(0.5, i / s_) for i in range(s_)] + list(reversed(low))[:-1] + [(-0.5, 1 - i / s_) for i in range(s_)]
        hole = []
        for s, t in edge:
            if shape == "eye":
                g = math.atan2(t - 0.5, s)
                hole.append((0.25 * math.cos(g), 0.5 + 0.25 * math.sin(g)))
            else:                                         # (a pointed arch, its point up)
                g = math.atan2((t - 0.62) * 1.05, s)
                c, q = math.cos(g), math.sin(g)
                hole.append((0.285 * c * (abs(c) ** 0.55 if q < 0 else 1.0), 0.62 + (0.44 if q < 0 else 0.34) * q))
        m = len(edge)
        for c in range(n):
            mid = u0 + du * (c + 0.5)
            ring = [[im.add([on(mid + s * du, v0 + t * high, e) for s, t in pts]) for pts in (edge, hole)] for e in (thick, 0.0)]
            (eo, ho), (ei, hi) = ring
            im.bridge(eo, ho, mat)
            im.bridge(hi, ei, mat)
            im.bridge(ho, hi, mat)
            for i in range(m):
                j = (i + 1) % m
                top, right, bottom = i < k, k <= i < k + s_, k + s_ <= i < 2 * k + s_
                if (top and r == 0) or (bottom and r == len(rows) - 1) or (right and c == n - 1) or (i >= 2 * k + s_ and c == 0):
                    im.face((eo[j], eo[i], ei[i], ei[j]), mat)
        v0 += high


def lace_rows(tier, size=1.0):
    """The lace by the ladder: common a narrow scalloped edge, uncommon up a deeper one with a row of eyelets over it."""
    if tier < 1:
        return [("arch", 0.0190 * size, 0.0065 * size)]
    return [("eye", 0.0125 * size, 2), ("arch", 0.0270 * size, 0.0100 * size)]


def deep(rows):
    return sum(r[1] for r in rows) + rows[-1][2]


# ------------------------------------------------------------------------------------------------ roses and thorns

def rose(im, p, n, radius, m):
    """A silk rose sewn on: three cups of petals one in another and a curled heart; legendary its inner petals alight."""
    glow = m["tier"] >= 4
    tmp = IM("tmp-rose")
    seg = 40
    for layer, (R, lobes, turn, out, sunk) in enumerate(((1.0, 5, 0.0, 0.06, 0.34), (0.60, 4, 0.5, 0.34, 0.30))):
        rings, rows = [], 5
        for k in range(rows + 1):
            u, ring = k / rows, []
            for j in range(seg):
                a = 2 * math.pi * j / seg
                lobe = 0.80 + 0.20 * abs(math.cos(lobes * (a + turn) / 2)) ** 0.7
                r = radius * R * (0.10 + 0.90 * math.sin(u * math.pi / 2)) * (1 - (1 - lobe) * u ** 2)
                ring.append(Vector((r * math.cos(a), radius * (sunk * (1 - u) ** 1.6 - out * u), r * math.sin(a))))
            rings.append(ring)
        mat = "vp.rose-silk" if not layer else m["glow"] if glow else "vp.rose-mid"
        made = K.loft(tmp, rings, mat=mat)
        tmp.cap(list(reversed(made[0])), mat)
    lump(tmp, Vector((0.0, -radius * 0.16, 0.0)), Vector((1, 0, 0)), Vector((0, 0, 1)), Vector((0, 1, 0)), radius * 0.25, radius * 0.25, radius * 0.24,
         "vp.rose-silk", seg=14, rows=8)
    im.merge(tmp, lay_frame(p + n * (radius * 0.34), n))


def leaf(im, p, n, along, size):
    el.leaf_piece(im, p + n * 0.0010, along, n, size, size * 0.36, "vp.leaf", ridge=0.30, curl=0.12, rows=7)


def thorns(m, on, path, sway=0.0, wave=0.15, r=0.0030, taper=0.45, curl=1, leaves=True):
    """A thorn vine embroidered along a path [(a, z)]: on(a, z, e) -> (point, normal). Its thorns by turns either side, gold at
    their tips from epic; dark leaves from rare. Returns its part and its points with their normals."""
    im = IM("vp.thorns")
    n = len(path)
    pts, ns, run = [], [], 0.0
    for i, (a, z) in enumerate(path):
        if i:
            run += abs(z - path[i - 1][1]) + 0.115 * math.radians(abs(a - path[i - 1][0]))
        p, d = on(a + sway * math.sin(run / wave * 2 * math.pi), z, 0.0016)
        pts.append(p)
        ns.append(d)
    pts = [pts[0]] + [(a + b * 2 + c) / 4 for a, b, c in zip(pts, pts[1:], pts[2:])] + [pts[-1]]
    K.tube(im, pts, [r * (1 - taper * (i / (n - 1)) ** 2) for i in range(n)], seg=8, mat="vp.thorn")
    last, way = -1.0, 1
    run = 0.0
    for i in range(2, n - 2):
        run += (pts[i] - pts[i - 1]).length
        if run - last < 0.0265:
            continue
        last, way = run, -way
        t = (pts[i + 1] - pts[i - 1]).normalized()
        side = ns[i].cross(t).normalized() * way
        d = (side + t * 0.62 + ns[i] * 0.10).normalized()
        base = pts[i] + side * (r * 0.4)
        F.spike(im, base, d, r * 1.10, 0.0150, "vp.thorn", seg=7)
        if m["tier"] >= 3:
            F.spike(im, base + d * 0.0070, d, r * 0.66, 0.0092, GOLD, seg=7)
        if leaves and m["tier"] >= 2 and int(run / 0.0265) % 2 == 0:
            leaf(im, pts[i], ns[i], (-side + t * 0.5).normalized(), 0.0290)
    tendril(im, pts[-1], ns[-1], (pts[-1] - pts[-3]).normalized(), 0.030, 0.0017, "vp.thorn", way=curl)
    return im, pts, ns


# ------------------------------------------------------------------------------------------------ the women's neckline (Q264)

TIP = 1.205                                       # its foot (modelled): Q318 halfway down to the corset (was 1.2616, Q274);
V_POWER = 1.3                                      # its sides near straight, flattening to the arms (were bowed, 1.6;
                                                    # straight, a spike where they met the line under the arm); the breasts' tips at about
                                                    # (0.045, 1.189): the edge passes 4-5 cm above them
OPEN = [False]
# Q307: off the shoulders. In front a V from TIP rising over the bust to the arms' front (Q318: a wide, low V, its sides
# crossing the breasts' upper inner curves; the cleavage and the inner curves show, the rest covered), under the arms and straight across the back; the back open
# below that line in a U down to the corset, filled with a black lace panel; the sleeves begin below the shoulders.
Z_ARM, X_ARM = 1.290, 0.115       # the V's ends at the arms' front
Z_SIDE, Z_BACK, Z_U = 1.262, 1.266, 1.140      # the line under the arms, across the back; the open back's lowest
U_SIDE = 128.0            # where the open back begins (degrees from the front)
S_TOP = (0.118, 0.030)    # the sleeves' top (shares of the arm): its inner side, and how much lower on its outer side
_LINE = {}


def n_x(z):
    """Half the V's width at a height."""
    t = (z - TIP) / (Z_ARM - TIP)
    if t >= 1.0:
        return 1.0
    return 0.0 if t <= 0.0 else X_ARM * (1 - (1 - t) ** (1 / V_POWER))


def front_z(a):
    """Where the V crosses the trunk at an angle (at most Z_ARM)."""
    if a < 0.01:
        return TIP
    inside = lambda z: C.torso_at(z, a, 0.0)[0].x < n_x(z)
    lo, hi = TIP, Z_ARM + 0.001
    for _ in range(30):
        mid = (lo + hi) / 2
        lo, hi = (lo, mid) if inside(mid) else (mid, hi)
    return min(hi, Z_ARM)


def arm_angle():
    """Where the V reaches the arms' front."""
    if "arm" not in _LINE:
        lo, hi = 1.0, 89.0
        for _ in range(26):
            mid = (lo + hi) / 2
            lo, hi = (mid, hi) if front_z(mid) < Z_ARM - 1e-4 else (lo, mid)
        _LINE["arm"] = hi
    return _LINE["arm"]


def n_z(degrees):
    """The cloth's top at an angle: the V, down under the arm, across the back, the open back's U."""
    a = abs((degrees + 180.0) % 360.0 - 180.0)
    key = round(a, 4)
    if key not in _LINE:
        a1 = arm_angle()
        if a <= a1:
            z = front_z(a)
        elif a <= 100.0:
            z = Z_ARM + (Z_SIDE - Z_ARM) * smoothstep(a1, 98.0, a)
        else:
            z = Z_SIDE + (Z_BACK - Z_SIDE) * smoothstep(100.0, 118.0, a)
        if a > U_SIDE:
            z -= (Z_BACK - Z_U) * smoothstep(U_SIDE, 170.0, a) ** 0.85
        _LINE[key] = z
    return _LINE[key]


def s_top(theta):
    """The sleeve's top round the arm (0 its outer side, 90 behind, 180 its inner side)."""
    return S_TOP[0] + S_TOP[1] * (0.5 + 0.5 * math.cos(math.radians(theta)))


def torso_open(m, kind, low, rows=36):
    """The frame's trunk cut off the shoulders and open at the back."""
    im = IM(f"cl.{kind}-body")
    angles = [360.0 * j / G.COUNT for j in range(G.COUNT)]
    tops = [n_z(a) for a in angles]
    flats = [min(TIP - 0.016, t - 0.004) for t in tops]  # level rows from under the V's foot: slanting ones tore the crease
                                                          # under the bust into ticks of ink (Q275's raised bust)
    def ring(t, e):
        return [C.torso_at(z + (f - z) * t / 0.36 if t < 0.36 else f + (low - f) * (t - 0.36) / 0.64, a, e)[0]
                for a, z, f in zip(angles, tops, flats)]
    C.layered(im, [ring(i / (rows - 1), 0.0) for i in range(rows)], [ring(i / (rows - 1), -C.THICK) for i in range(rows)],
              m["weave"], lambda t: m["lining"] if t < 0.06 else m["weave"])
    return P(im, "trunk", 40.0)


LACE_TAPER = 0.70
LACE_SHORT = 4.5


def neck_lace(m, on):
    """The V's edge: lace lying down from it on the cloth, a black band (epic: gold thread) along it; the open back's edge
    banded, its lace panel, and the band straight across the back above it."""
    a0 = arm_angle() - LACE_SHORT                         # (short of the armpit: a raised arm met its end)
    line = []
    for i in range(161):
        a = -a0 + 2 * a0 * i / 160
        z = n_z(a)
        line.append((C.torso_at(z, a, 0.0)[0].x, z))
    run = [0.0]
    for p, q in zip(line, line[1:]):
        run.append(run[-1] + math.hypot(q[0] - p[0], q[1] - p[1]))
    total = run[-1]

    def along(u):
        u = min(max(u, 0.0), total)
        k = next((i for i in range(1, len(run)) if run[i] >= u), len(run) - 1)
        f = (u - run[k - 1]) / max(run[k] - run[k - 1], 1e-9)
        (x0, z0), (x1, z1) = line[max(k - 4, 0)], line[min(k + 3, len(line) - 1)]
        d = math.hypot(x1 - x0, z1 - z0)
        p, q = line[k - 1], line[k]
        return p[0] + (q[0] - p[0]) * f, p[1] + (q[1] - p[1]) * f, (z1 - z0) / d, -(x1 - x0) / d
    rows = lace_rows(m["tier"], 0.74)

    def laid(u, v, e):
        x, z, nx, nz = along(u)
        v *= 1.0 - LACE_TAPER * smoothstep(0.74, 1.0, abs(2 * u / total - 1))  # (narrower toward the arms: up the steep sides of
                                                                                 # the low V the lace bunched by the arm)
        return on(x + nx * v, z + nz * v, 0.0026 + 0.0030 * smoothstep(0.0, 0.020, v) + e)[0]
    im = IM("vp.neck-lace")
    lace(im, laid, 0.0, total, max(6, round(total / 0.026)), rows)
    pts, ns = zip(*[on(x, z, 0.0044) for x, z in line])
    edge = GOLD if m["tier"] >= 3 else "vp.black"
    ribbon(im, list(pts), list(ns), 0.0036, 0.0011, edge, seg=10)
    out = [P(im, "trunk", 30.0)]
    back = IM("vp.lace-back")
    dpm = {}

    def per_m(z):                                         # degrees to a metre across the back at a height
        k = round(z, 3)
        if k not in dpm:
            dpm[k] = 2.0 / (C.torso_at(k, 181.0, 0.0)[0] - C.torso_at(k, 179.0, 0.0)[0]).length
        return dpm[k]

    def place(w, z, e):
        return C.torso_at(z, 180.0 + w * per_m(z), e)

    def inside(w, z):                                     # (within the opening, or a little under the cloth round it)
        a = 180.0 + w * per_m(z)
        return Z_U - 0.016 <= z <= Z_BACK - 0.0026 and abs(a - 180.0) <= 186.0 - U_SIDE and z >= n_z(a) - 0.014
    step, lift = 0.0165, -0.0042
    for way in (1, -1):                                   # the net: fine cords crossing on the slant
        for i in range(-22, 23):
            run = []
            for j in range(36):
                z = Z_BACK - 0.0026 - j * 0.0044
                w = i * step + way * (Z_BACK - z)
                if inside(w, z):
                    run.append(place(w, z, lift)[0])
                elif len(run) > 1:
                    K.tube(back, run, 0.00075, seg=5, mat="vp.lace")
                    run = []
                else:
                    run = []
            if len(run) > 1:
                K.tube(back, run, 0.00075, seg=5, mat="vp.lace")
    for i in range(-22, 23):                              # knotted where they cross
        for k in range(-22, 23):
            z = Z_BACK - (k - i) * step / 2
            w = (i + k) * step / 2
            if k > i and inside(w, z) and z >= n_z(180.0 + w * per_m(z)) + 0.004 and z <= Z_BACK - 0.006:
                p, n = place(w, z, lift + 0.0004)
                lump(back, p, n.cross(UP).normalized(), n, UP, 0.0019, 0.0019, 0.0012, "vp.lace", seg=6, rows=3)
    # the open back's edge: the cloth's band, lace lying from it into the opening
    a_s = [360.0 - U_SIDE + 2.0 - (364.0 - 2 * U_SIDE) * j / 200 for j in range(201)]
    line = [((a - 180.0) / per_m(n_z(a)), n_z(a)) for a in a_s]
    run_ = [0.0]
    for p, q in zip(line, line[1:]):
        run_.append(run_[-1] + math.hypot(q[0] - p[0], q[1] - p[1]))
    total = run_[-1]

    def along(u):
        u = min(max(u, 0.0), total)
        k = next((i for i in range(1, len(run_)) if run_[i] >= u), len(run_) - 1)
        f = (u - run_[k - 1]) / max(run_[k] - run_[k - 1], 1e-9)
        (x0, z0), (x1, z1) = line[max(k - 4, 0)], line[min(k + 3, len(line) - 1)]
        d = math.hypot(x1 - x0, z1 - z0)
        nx, nz = -(z1 - z0) / d, (x1 - x0) / d
        p, q = line[k - 1], line[k]
        x, z = p[0] + (q[0] - p[0]) * f, p[1] + (q[1] - p[1]) * f
        if nx * (0.0 - x) + nz * (Z_BACK - z) < 0:
            nx, nz = -nx, -nz
        return x, z, nx, nz

    def laid(u, v, e):
        x, z, nx, nz = along(u)
        return place(x + nx * v, min(z + nz * v, Z_BACK - 0.004), 0.0008 + e)[0]
    lace(back, laid, 0.0, total, max(6, round(total / 0.026)), lace_rows(m["tier"], 0.74))
    pts, ns = zip(*[C.torso_at(Z_BACK - 0.0016, 108.0 + 144.0 * j / 160, 0.0012) for j in range(161)])
    ribbon(back, list(pts), list(ns), 0.0034, 0.0011, edge, seg=10)
    pts, ns = zip(*[C.torso_at(n_z(a) - 0.0016, a, 0.0012) for a in [U_SIDE - 2.0 + (364.0 - 2 * U_SIDE) * j / 200 for j in range(201)]])
    ribbon(back, list(pts), list(ns), 0.0030, 0.0011, edge, seg=10)
    out.append(P(back, "trunk", 30.0))
    return out


def choker(ctx, m):
    """The lace choker with its small red rose."""
    head = Head(ctx)
    base = C.torso_at(C.neck_z(0.0), 0.0, 0.0)[0].z + 0.036
    im = IM("vp.choker")

    def at(a, v, e):
        z = base - v
        r = max(head.radius(z, a), head.radius(z + 0.004, a)) + 0.0022 + e
        g = math.radians(a)
        return Vector((r * math.sin(g), head.cy - r * math.cos(g), z))
    n = 72
    ring = lambda v, e: [at(360.0 * j / n, v, e) for j in range(n)]
    C.layered(im, [ring(v, 0.0014) for v in (0.0, 0.005, 0.010)], [ring(v, 0.0) for v in (0.0, 0.005, 0.010)], "vp.black", "vp.black")
    lace(im, lambda a, v, e: at(a, 0.010 + v, e), 0.0, 360.0, 14, [("arch", 0.0105, 0.0040)], thick=0.0012)
    p = at(0.0, 0.006, 0.0014)
    bloom = IM("vp.choker-rose")
    for way in (-1, 1):
        leaf(bloom, p, Vector((0.0, -1.0, 0.0)), Vector((way, 0.0, -0.35)).normalized(), 0.0270)
    rose(bloom, p, Vector((0.0, -1.0, 0.0)), 0.0175, m)
    return [P(im, "neck", 30.0), P(bloom, "neck", 30.0)]


# ------------------------------------------------------------------------------------------------ the corset and the waistcoat

def interp_front(a, power):
    return G.front(a, power)


def bodice_top(a, woman):
    a = abs((a + 180.0) % 360.0 - 180.0)
    if woman:                                             # (under the bust, a little up at the front's middle, up at the back)
        return 1.112 + 0.030 * math.exp(-(a / 17.0) ** 2) + 0.014 * smoothstep(110.0, 180.0, a)
    up = C.neck_z(a) - 0.003
    if C.hood_up():
        up = min(up, 1.300)
    return 1.050 + (up - 1.050) * (1 - smoothstep(21.0, 47.0, a)) + 0.016 * smoothstep(120.0, 180.0, a)


def bodice_low(a):
    a = abs((a + 180.0) % 360.0 - 180.0)
    return 0.952 - 0.034 * math.exp(-(a / 15.0) ** 2) - 0.010 * smoothstep(120.0, 180.0, a)


class Face:
    """The garment's outermost face: the trunk, the skirt with its panels, the corset or the waistcoat round them."""

    def __init__(self, kind, at, top, woman, span, panels=True):
        self.kind, self.at, self.top, self.woman, self.span, self.panels = kind, at, top, woman, span, panels

    def cloth(self, a, z, e):
        if z >= self.top:
            return C.torso_at(z, a, e)
        if not self.panels:
            return C.on_surface(self.at, z, a, e)
        aa = abs((a + 180.0) % 360.0 - 180.0)
        panel = smoothstep(180.0 - self.span - 2.5, 180.0 - self.span - 0.5, aa)
        if self.kind != "coat":
            panel = max(panel, smoothstep(self.span + 2.5, self.span + 0.5, aa))
        return C.on_surface(self.at, z, a, C.panel_e(z, C.PANEL_OFF, self.top) * panel + e)

    def on(self, a, z, e):
        over = smoothstep(bodice_top(a, self.woman) + 0.005, bodice_top(a, self.woman), z) * smoothstep(bodice_low(a) - 0.005, bodice_low(a), z)
        return self.cloth(a, z, e + 0.0062 * over)


def bodice(m, kind, face, woman):
    """The women's corset and the men's waistcoat: boned in black, piped (gold thread from epic), laced up the front in
    crimson."""
    im = IM("vp.corset" if woman else "vp.waistcoat")
    count = G.COUNT
    rows = 34
    angles = [360.0 * j / count for j in range(count)]
    reach = 0.0040

    def skin(a, z, e):
        if z >= face.top:
            return C.torso_at(z, a, e + 0.0012)
        return C.on_surface(face.at, z, a, C.panel_e(z, reach, face.top) + e)

    def ring(t, e):
        return [skin(a, bodice_top(a, woman) + (bodice_low(a) - bodice_top(a, woman)) * t, e)[0] for a in angles]
    gap = 6.2
    mats = ["vp.under" if min((j + 0.5) * 360.0 / count, 360.0 - (j + 0.5) * 360.0 / count) < gap else "vp.black" for j in range(count)]
    C.layered(im, [ring(i / (rows - 1), 0.0042) for i in range(rows)], [ring(i / (rows - 1), 0.0008) for i in range(rows)], "vp.black", "vp.black", mats=mats)
    piping = GOLD if m["tier"] >= 3 else "vp.cord"
    for rule in (lambda a: bodice_top(a, woman) - 0.0022, lambda a: bodice_low(a) + 0.0022):
        pts, ns = zip(*[skin(360.0 * j / 240, rule(360.0 * j / 240), 0.0058) for j in range(241)])
        ribbon(im, list(pts), list(ns), 0.0030, 0.0012, piping, seg=10, caps=False)
    # the bones
    for a in (gap + 1.7, 23.0, 42.0, 66.0, 92.0, 120.0, 148.0, 172.0):
        for side in (-1, 1):
            z0, z1 = bodice_top(a, woman) - 0.008, bodice_low(a) + 0.008
            pts, ns = zip(*[skin(side * a, z0 + (z1 - z0) * i / 30, 0.0046) for i in range(31)])
            ribbon(im, list(pts), list(ns), 0.0026 if a > 10 else 0.0040, 0.0010, "vp.black-deep", seg=8)
    out = [P(im, "robe", 40.0)]
    # the lacing: crossed cords between two rows of eyelets, tied in a bow (the women's on top, the men's below)
    cords = IM("vp.lacing")
    z0, z1 = (bodice_top(0.0, True) - 0.013, bodice_low(0.0) + 0.014) if woman else (1.222 if not C.hood_up() else 1.232, bodice_low(0.0) + 0.016)
    n = max(4, round((z0 - z1) / 0.0330))
    hole = lambda side, i, e=0.0062: skin(side * (gap + 1.7), z0 + (z1 - z0) * i / n, e)
    for i in range(n):
        for side in (-1, 1):
            (p, np), (q, nq) = hole(side, i), hole(-side, i + 1)
            lift = 0.0016 if side > 0 else 0.0
            pts = [p.lerp(q, j / 8) + np.lerp(nq, j / 8) * (0.0012 + lift * math.sin(math.pi * j / 8)) for j in range(9)]
            K.tube(cords, pts, 0.0034, seg=8, mat="vp.cord", reference=(0, 1, 0))
    for i in range(n + 1):
        for side in (-1, 1):
            p, d = hole(side, i)
            lump(cords, p, d.cross(UP).normalized(), d, UP, 0.0050, 0.0030, 0.0050, GOLD if m["tier"] >= 3 else "vp.eyelet", seg=10, rows=6)
    zb = z0 + 0.004 if woman else z1 - 0.002
    p, d = skin(0.0, zb, 0.0100)
    d = Vector((d.x, d.y, 0.0)).normalized()
    side_ = Vector((1.0, 0.0, 0.0))
    for way in (-1, 1):                                   # the bow's loops and tails, of silk ribbon
        for far, up, e in ((0.036, 0.0165, 0.0020), (0.034, -0.0125, 0.0008)):
            loop, ln = [], []
            for j in range(11):
                t = j / 10
                w = math.sin(math.pi * t * 0.5)
                q, dn = skin(math.degrees(way * far * w / 0.115), zb + up * math.sin(math.pi * min(t * 0.86 + 0.02, 1.0)) * 0.9, 0.0110 + e + 0.0050 * math.sin(math.pi * t))
                loop.append(q)
                ln.append(dn)
            ribbon(cords, loop, ln, [0.0034 + 0.0040 * math.sin(math.pi * min(t / 10 * 0.9 + 0.1, 1.0)) for t in range(11)], 0.0011, "vp.cord", seg=8)
        tail, tn = [], []
        for j in range(13):
            t = j / 12
            q, dn = skin(way * (1.5 + 8.0 * t), zb - 0.074 * t, 0.0098)
            tail.append(q)
            tn.append(dn)
        ribbon(cords, tail, tn, [0.0040 + 0.0022 * j / 12 for j in range(13)], 0.0010, "vp.cord", seg=8)
    lump(cords, p + d * 0.0030, side_, d, UP, 0.0078, 0.0056, 0.0072, "vp.cord", seg=10, rows=7)
    out.append(P(cords, "robe", 30.0))
    return out


# ------------------------------------------------------------------------------------------------ the men's collar and jabot

def collar(ctx, m):
    """A stiff black standing collar, open at the throat, lined in crimson."""
    head = Head(ctx)
    im = IM("vp.collar")
    n, start = 60, 30.0
    angles = [start + (360.0 - 2 * start) * j / (n - 1) for j in range(n)]

    def spot(a, t, e):
        foot = C.torso_at(C.neck_z(a) - 0.004, a, 0.0062 + e)[0]
        rise = smoothstep(0.0, 22.0, min(a, 360.0 - a) - start) ** 0.7
        tall = 0.006 + 0.034 * rise
        r = head.radius(foot.z + 0.030, a) + 0.0145 + e
        g = math.radians(a)
        return foot.lerp(Vector((r * math.sin(g), head.cy - r * math.cos(g), foot.z + tall)), t)
    rows = 9
    C.layered(im, [[spot(a, i / (rows - 1), 0.0) for a in angles] for i in range(rows)],
              [[spot(a, i / (rows - 1), -0.0022) for a in angles] for i in range(rows)], "vp.black", "vp.heel", closed=False)
    line = [spot(a, 0.95, 0.0010) for a in angles]
    ns = [Vector((p.x, p.y - head.cy, 0.0)).normalized() for p in line]
    ribbon(im, line, ns, 0.0032, 0.0010, GOLD if m["tier"] >= 3 else "vp.cord", seg=10)
    return P(im, "neck", 40.0)


def jabot(m, on):
    """The fall of black lace at the throat: three tiers in folds, each edged in scallops."""
    im = IM("vp.jabot")
    tiers = ((1.326, 0.108, 0.020, 0.056, 0.0064, 3.0), (1.333, 0.062, 0.017, 0.043, 0.0135, 2.0))
    rows_ = [("arch", 0.0200, 0.0075)]
    edge = sum(r[1] for r in rows_)
    for z0, long, w0, w1, e0, folds in tiers:
        def spot(u, v, e, z0=z0, long=long, w0=w0, w1=w1, e0=e0, folds=folds):
            t = min(v / long, 1.25)
            w = w0 + (w1 - w0) * min(t, 1.0) ** 0.8
            fold = math.cos(folds * math.pi * u)
            z = z0 - v + 0.0100 * t * u * u - 0.0025 * t * fold
            return on(u * w, z, e0 + e + 0.0028 * min(t, 1.0) ** 0.6 * fold - 0.0026 * abs(u) ** 3)[0]
        solid = long - edge
        rows, cols = 10, 25
        C.layered(im, [[spot(-1 + 2 * j / (cols - 1), solid * i / (rows - 1), 0.0013) for j in range(cols)] for i in range(rows)],
                  [[spot(-1 + 2 * j / (cols - 1), solid * i / (rows - 1), 0.0) for j in range(cols)] for i in range(rows)], "vp.jabot", "vp.jabot", closed=False)
        lace(im, lambda u, v, e, solid=solid, spot=spot: spot(u, solid + v, e), -1.0, 1.0, 5 if long > 0.08 else 4, rows_, "vp.jabot", thick=0.0013)
    p, d = on(0.0, 1.336, 0.0165)
    lump(im, p, Vector((1.0, 0.0, 0.0)), Vector((0.0, -1.0, 0.0)), UP, 0.0150, 0.0085, 0.0105, "vp.jabot", seg=18, rows=10)
    return P(im, "trunk", 30.0)


# ------------------------------------------------------------------------------------------------ the sleeves (Q268)

def sleeve_g(kind, s):
    """The sleeve: easy over the upper arm, full over the forearm (the coat's fitted) and gathered into the cuff."""
    s1 = CUFF[kind][0]
    base = 0.0052 + 0.0020 * smoothstep(0.10, 0.30, s)
    if kind == "coat":
        return lambda a: 0.0046 + 0.0014 * smoothstep(0.5, 1.0, s)
    full = {"robe": 0.034, "garb": 0.020}[kind]
    bag = full * smoothstep(0.46, s1 - 0.075, s) * (1 - smoothstep(s1 - 0.070, s1 + 0.004, s)) ** 0.8

    def g(a):
        under = (0.5 + 0.5 * math.cos(math.radians(a - C.HANG_AT))) ** 1.3
        return base + bag * (0.22 + 0.78 * under)
    return g


def sleeves(m, kind, bare=False, upto=None, shape=None):
    """The sleeves; `bare`: begun below the shoulders (Q307), a lace frill round their tops; `upto` (a share of the arm) ends
    them early (inside the fur coat's sleeves), in `shape`'s fit."""
    im = IM(f"cl.{kind}-sleeve")
    s0, s1 = 0.030, upto or CUFF[kind][0] + 0.030
    fit = shape or kind
    rows, count = 40, 48

    def ring(t, e):
        if bare:
            out = []
            for k in range(count):
                th = 360.0 * k / count
                s = s_top(th) + (s1 - s_top(th)) * t
                rule = sleeve_g(fit, s)
                gather = 0.0 if fit == "coat" else 0.0016 * smoothstep(s1 - 0.150, s1 - 0.050, s)
                out.append(arm(s, rule(th) + e + gather * math.cos(math.radians(th * 12)), arc=(th, th), count=1)[0][0])
            return out
        s = s0 + (s1 - s0) * t
        rule = sleeve_g(fit, s)
        gather = 0.0 if fit == "coat" else 0.0016 * smoothstep(s1 - 0.150, s1 - 0.050, s)
        return arm(s, lambda a: rule(a) + e + gather * math.cos(math.radians(a * 12)), count=count)[0]
    C.layered(im, [ring(i / (rows - 1), 0.0) for i in range(rows)], [ring(i / (rows - 1), -C.THICK) for i in range(rows)], m["weave"],
              lambda t: m["lining"] if t > 0.45 or (bare and t < 0.03) else m["weave"])
    out = [P(both(im), "arm", 40.0)]
    if bare:
        fall = IM("vp.sleeve-lace")

        def at(a, v, e):
            s = s_top(a) + 0.003 + v / 0.46
            return arm(s, sleeve_g(fit, s)(a) + 0.0024 + 0.0030 * smoothstep(0.0, 0.020, v) + e, arc=(a, a), count=1)[0][0]
        # (round the arm's outer side only: by the armpit the frill went into the chest when the arm reached across)
        lace(fall, at, -128.0, 128.0, 7, lace_rows(m["tier"], 0.74))
        ths = [-130.0 + 260.0 * k / 52 for k in range(53)]
        pts = [arm(s_top(a) + 0.002, sleeve_g(fit, s_top(a))(a) + 0.0016, arc=(a, a), count=1)[0][0] for a in ths]
        far = [arm(s_top(a) + 0.002, sleeve_g(fit, s_top(a))(a) + 0.0116, arc=(a, a), count=1)[0][0] for a in ths]
        ribbon(fall, pts, [(q - p).normalized() for p, q in zip(pts, far)], 0.0034, 0.0011, GOLD if m["tier"] >= 3 else "vp.black", seg=10)
        out.append(P(both(fall), "arm", 30.0))
    return out


def cuffs(m, kind, solid=True):
    """A tight black cuff, its upper edge in the player's trim, laced on its outside in crimson; lace falls from it over the
    hand."""
    s0, s1 = CUFF[kind]
    tier = m["tier"]
    im = IM("vp.cuff")

    def ring(s, e, count=56):
        return arm(s, 0.0088 + e, count=count)[0]
    rows = 8
    C.layered(im, [ring(s0 + (s1 - s0) * i / (rows - 1), 0.0) for i in range(rows)], [ring(s0 + (s1 - s0) * i / (rows - 1), -0.0024) for i in range(rows)], "vp.black", "vp.black")
    up, up2 = ring(s0 + 0.012, 0.0), ring(s0 + 0.012, 0.010)
    ns = [(q - p).normalized() for p, q in zip(up, up2)]
    C.band(im, up + up[:1], ns + ns[:1], 0.0052, m)
    low, low2 = ring(s1 - 0.006, 0.0010), ring(s1 - 0.006, 0.0110)
    ns = [(q - p).normalized() for p, q in zip(low, low2)]
    ribbon(im, low + low[:1], ns + ns[:1], 0.0026, 0.0010, GOLD if tier >= 3 else "vp.cord", seg=8)

    def spot(a, s, e):
        p = arm(s, 0.0088 + e, arc=(a, a), count=1)[0][0]
        return p, (arm(s, 0.0188 + e, arc=(a, a), count=1)[0][0] - p).normalized()
    n, a0 = 2, 19.0
    lo, hi = s0 + 0.030, s1 - 0.018
    for i in range(n):
        for side in (-1, 1):
            (p, np), (q, nq) = spot(side * a0, lo + (hi - lo) * i / n, 0.0016), spot(-side * a0, lo + (hi - lo) * (i + 1) / n, 0.0016)
            mid, nm = spot(0.0, (lo + hi) / 2 if n % 2 == 0 and False else lo + (hi - lo) * (i + 0.5) / n, 0.0020 + (0.0014 if side > 0 else 0.0))
            K.tube(im, [p, p.lerp(mid, 0.5) + np * 0.0005, mid, mid.lerp(q, 0.5) + nq * 0.0005, q], 0.0030, seg=8, mat="vp.cord")
    # the ruffle (the robe's in two layers)
    if not solid:                                         # (under the fur coat's cuffs only the ruffle shows)
        im = None
    fall = IM("vp.cuff-lace")
    long, flare = RUFFLE[kind]
    layers = ((long, flare, 0.0060), (long * 0.60, flare * 0.80, 0.0090)) if kind == "robe" else ((long, flare, 0.0060),)
    for k, (length, wide, foot) in enumerate(layers):
        rows_ = lace_rows(tier, 1.0 if kind == "robe" and not k else 0.72)
        solid = length - sum(r[1] for r in rows_)

        def at(a, v, e, length=length, wide=wide, foot=foot, k=k):
            t = min(max(v / length, 0.0), 1.2)
            s = min(s1 - 0.012 + v / 0.46, 0.999)
            under = (0.5 + 0.5 * math.cos(math.radians(a - C.HANG_AT))) ** 1.2
            g = foot + e + wide * t ** 0.85 * (0.50 + 0.50 * under) + 0.0042 * t * math.cos(math.radians(a * 9 + 40 * k))
            return arm(s, g, arc=(a, a), count=1)[0][0]
        cols, rr = 72, max(3, int(solid / 0.006) + 1)
        C.layered(fall, [[at(360.0 * j / cols, solid * i / (rr - 1), 0.0013) for j in range(cols)] for i in range(rr)],
                  [[at(360.0 * j / cols, solid * i / (rr - 1), 0.0) for j in range(cols)] for i in range(rr)], "vp.lace", "vp.lace")
        lace(fall, lambda a, v, e, at=at, solid=solid: at(a, solid + v, e), 0.0, 360.0, 9 if k == 0 else 9, rows_)
    return ([P(both(im), "arm", 35.0)] if im else []) + [P(both(fall), "arm", 30.0)]


# ------------------------------------------------------------------------------------------------ the gown, the legs

# The women's rework (the user, 2026-12-17, after the men's were approved, Q303): tighter, the slit up to the hip on all
# three (Q304) in a mermaid fit (Q305: hugging the hips and thighs to the knee, flaring below into a lace-edged fall), dark
# stockings to the top of the thigh with a narrow lace top (Q306), bare shoulders and an open lace back (Q307); the coat
# kept as it is (Q312), the garb's peplum split over the slit (Q313), the hood only there while raised (Q314); the robe's
# dress in the player's material (Q316) under a black fur coat slipped down to the elbows (Q308-Q311, Q315).
KNEE_Z = 0.468            # the mermaid hugs the legs down to here, then flares
HUG = 0.0150              # how far off the legs it hugs
FLARE = 0.072             # how far out it flares by the hem
W_SLIT = (30.0, 47.0, 0.866)      # the slit's middle line: its angle at the hem and at its top, and its top (the hip)
W_OPEN = 16.0             # half its opening at the hem (degrees)
W_SHORTS = 0.858          # the slit's thigh: the body's close shorts (the mannequin's own tone) bare below here, not lined
HOSE_TOP = 0.772          # the stockings' top (their lace above it)
SHORTS_OFF = 0.0056       # how far the body's close shorts stand off the leg (fitbody.shorts_mesh)
_HULL = {}


def legs_hull(z):
    """The outline round both legs at a height (modelled, each leg's ellipse), and the legs' depth (y)."""
    key = round(z, 5)
    if key not in _HULL:
        c = G.leg_at(z)
        rx, ry = body.LEG_RADII(z)
        pts = [(sign * c.x + rx * math.cos(2 * math.pi * k / 48), c.y + ry * math.sin(2 * math.pi * k / 48)) for sign in (1, -1) for k in range(48)]
        _HULL[key] = ([Vector(pts[i]) for i in convex_hull_2d(pts)], c.y)
    return _HULL[key]


def ray_out(hull, c, d):
    best = 0.0
    for a, b in zip(hull, hull[1:] + hull[:1]):
        e = b - a
        den = d.x * e.y - d.y * e.x
        if abs(den) < 1e-12:
            continue
        w = a - c
        t = (w.x * e.y - w.y * e.x) / den
        u = (w.x * d.y - w.y * d.x) / den
        if t > 0 and -1e-9 <= u <= 1 + 1e-9:
            best = max(best, t)
    return best


SLIT_EASE = 0.0040


def mermaid_at(top, hem):
    """The women's gown: the frame's skirt over the hips, then hugging both legs together to the knee, then flaring."""
    base = C.skirt_surface(top, hem, 0.17, legs=0.0195, less=lambda z: 0.0085 * smoothstep(0.40, 0.56, z))
    high = 0.874

    def at(z, degrees, e):
        if z >= high:
            return base(z, degrees, e)
        near = math.exp(-((((degrees + 180.0) % 360.0 - 180.0) - W_SLIT[1]) / 24.0) ** 2)     # (by the slit's top)
        # (room over the thigh by the slit's top: closer, a lifted thigh and its stocking's lace came through beside it)
        ease = SLIT_EASE * near * smoothstep(0.62, 0.78, z) * smoothstep(0.885, 0.860, z)
        a = math.radians(degrees)
        d = Vector((math.sin(a), -math.cos(a)))
        hull, cy = legs_hull(max(z, KNEE_Z))
        r = ray_out(hull, Vector((0.0, cy)), d)
        u = min(max((KNEE_Z - z) / (KNEE_Z - hem), 0.0), 1.0)
        back = 0.5 - 0.5 * math.cos(a)
        r += HUG + ease + FLARE * u ** 1.45 * (0.85 + 0.30 * back) + e
        p = Vector((d.x * r, cy + d.y * r, z))
        # (behind, it falls from the seat gently: a fold's ink line showed; by the slit close on the thigh from higher up, so
        # the leg fills the opening)
        w = smoothstep(high, 0.790 - 0.120 * back + 0.050 * near, z)
        if w < 1.0:
            p = G.modelled(base(z, degrees, e + ease)[0]).lerp(p, w)
        return L(p), L((0.0, cy, z))
    return at


def w_slit(z):
    """The women's slit at a height: (its middle's angle, half its opening), the opening 0 at its top."""
    a_hem, a_top, z_top = W_SLIT
    t = min(max((z - GOWN_HEM) / (z_top - GOWN_HEM), 0.0), 1.0)
    return a_hem + (a_top - a_hem) * t, W_OPEN * (1 - t) ** 0.26


GOWN_LINE = 0.0022


def gown(m, top, kind):
    """The women's gown (Q260, reworked: Q304, Q305): from the waist to the ankles, mermaid, a slit at its left front up to the
    hip, its hem in lace; under the coat and the garb black, the robe's own dress in the player's material (Q316)."""
    at = mermaid_at(top, GOWN_HEM)
    robe = kind == "robe"
    im = IM("cl.robe-dress" if robe else "vp.gown")
    outer, inner = (m["weave"], m["lining"]) if robe else ("vp.gown", "vp.black-deep")
    rows_ = lace_rows(m["tier"], 0.95)
    zs = [top + (GOWN_HEM - top) * i / 80 for i in range(81)]
    cols = 144

    def ends(z):
        mid, half = w_slit(z)
        return mid + half, 360.0 + mid - half

    def row(z, e):
        a0, a1 = ends(z)
        return [at(z, a0 + (a1 - a0) * j / (cols - 1), e)[0] for j in range(cols)]
    C.layered(im, [row(z, 0.0) for z in zs], [row(z, -GOWN_LINE) for z in zs], outer, inner, closed=False)
    a0, a1 = ends(GOWN_HEM)

    def hang(a, v, e):
        return at(GOWN_HEM + 0.006 - v, a, 0.0004 + e)[0]
    long = sum((at(GOWN_HEM, a0 + (a1 - a0) * (j + 1) / 60, 0.0)[0] - at(GOWN_HEM, a0 + (a1 - a0) * j / 60, 0.0)[0]).length for j in range(60))
    lace(im, hang, a0, a1, round(long / 0.032), rows_)
    line = [(a0 + (a1 - a0) * j / 240, GOWN_HEM + 0.010) for j in range(241)]
    pts, ns = zip(*[C.on_surface(at, z, a, 0.0012) for a, z in line])
    ribbon(im, list(pts), list(ns), 0.0034, 0.0010, GOLD if m["tier"] >= 3 else "vp.cord", seg=8)
    if robe:                                              # (the robe's braid above it, as on the other robes)
        line = [(a0 + 1.5 + (a1 - a0 - 3.0) * j / 240, GOWN_HEM + 0.030) for j in range(241)]
        cs, ns = zip(*[C.on_surface(at, z, a, 0.0) for a, z in line])
        C.band(im, list(cs), list(ns), 0.0070, m)
    # the flare's folds, from the knee down, at the sides and behind (none in front: a bent knee pressed the cloth
    # there and the folds came and went through it in dashes)
    for a, way in ((100.0, 6.0), (-100.0, -6.0), (138.0, 5.0), (-138.0, -5.0), (178.0, 3.0)):
        z0, z1 = KNEE_Z + 0.010, GOWN_HEM + 0.040
        fold = [at(z0 + (z1 - z0) * i / 24, a + way * (i / 24) ** 1.4, 0.0002)[0] for i in range(25)]
        K.tube(im, fold, [0.0011 * math.sin(math.pi * (i + 0.5) / 25) ** 0.6 for i in range(25)], seg=5, mat="vp.black-deep" if not robe else m["lining"])
    zs = [W_SLIT[2] - 0.004 + (GOWN_HEM + 0.012 - W_SLIT[2] + 0.004) * i / 60 for i in range(61)]
    for side in (1, -1):                                  # the slit's edges
        pts, ns = zip(*[C.on_surface(at, z, w_slit(z)[0] + side * (w_slit(z)[1] + 0.9), 0.0012) for z in zs])
        ribbon(im, list(pts), list(ns), [0.0026 - 0.0012 * smoothstep(0.35, 0.80, i / 60) for i in range(61)], 0.0010, GOLD if m["tier"] >= 3 else "vp.cord", seg=8)
    return [P(im, "mermaid-coat" if kind == "coat" else "mermaid", 40.0)], at


def peplum(m, top, hem, look):
    """The women's garb's short skirt (Q313): split over the gown's slit, its edges curving back from the waist."""
    under = mermaid_at(top, GOWN_HEM)                    # (close over the gown's hips, a little flared at its hem)

    def at(z, degrees, e):
        return under(z, degrees, e + 0.0068 + 0.0090 * smoothstep(top - 0.020, hem, z) ** 1.5)
    im = IM("cl.garb-peplum")
    mid = W_SLIT[1]

    def half(z):
        return 3.0 + 21.0 * smoothstep(top - 0.006, hem, z) ** 1.3
    lo, hi = look["hem_band"]
    levels = [top + (hem + hi + 0.0004 - top) * i / 16 for i in range(17)]
    levels = [(z, 0.0) for z in levels] + [(hem + hi, 0.0014), (hem + (lo + hi) / 2, 0.0014), (hem + lo, 0.0014), (hem + lo - 0.0004, 0.0)]
    levels += [(hem + (lo - 0.0004) * (1 - i / 4), 0.0) for i in range(1, 5)]
    cols = 150

    def row(z, e):
        a0, a1 = mid + half(z), 360.0 + mid - half(z)
        return [at(z, a0 + (a1 - a0) * j / (cols - 1), e)[0] for j in range(cols)]
    o = [im.add(row(z, e)) for z, e in levels]
    i_ = [im.add(row(z, -0.0040)) for z, _ in levels]
    for k in range(len(levels) - 1):
        z = (levels[k][0] + levels[k + 1][0]) / 2
        im.bridge(o[k], o[k + 1], m["trim"] if levels[k][1] and levels[k + 1][1] else m["weave"], closed=False)
        im.bridge(i_[k + 1], i_[k], m["lining"], closed=False)
    im.bridge(i_[0], o[0], m["weave"], closed=False)
    im.bridge(o[-1], i_[-1], m["weave"], closed=False)
    im.bridge([x[0] for x in i_], [x[0] for x in o], m["weave"], closed=False)
    im.bridge([x[-1] for x in o], [x[-1] for x in i_], m["weave"], closed=False)
    a0, a1 = mid + half(hem), 360.0 + mid - half(hem)
    zb = hem + 0.016
    cs = [at(zb, a0 + (a1 - a0) * j / 299, 0.0)[0] for j in range(300)]
    ns = [(at(zb, a0 + (a1 - a0) * j / 299, 0.010)[0] - c).normalized() for j, c in enumerate(cs)]
    C.braid(im, [c + n * 0.0014 for c, n in zip(cs, ns)], ns, 0.0110, m)
    for side in (1, -1):                                  # the opening's edges, banded down from the waist
        zs = [top - 0.004 + (hem + 0.004 - top + 0.004) * k / 30 for k in range(31)]
        cs = [at(z, (mid + side * (half(z) + 1.0)) % 360.0, 0.0)[0] for z in zs]
        ns = [(at(z, (mid + side * (half(z) + 1.0)) % 360.0, 0.010)[0] - c).normalized() for z, c in zip(zs, cs)]
        C.band(im, cs, ns, 0.0050, m)
    look["skirt_extra"](im, m, "garb", "peplum", at, a0, a1, 0.0, top, hem)
    return [P(im, "peplum", 40.0)], at


def stocking_tops(m):
    """The stockings' narrow lace tops (Q306), on both thighs."""
    im = IM("vp.hose-top")

    def on(u, v, e):
        return G.leg(HOSE_TOP - 0.002 + v, SHORTS_OFF + 0.0016 + e, arc=(-u, -u), count=1)[0][0]
    lace(im, on, 0.0, 360.0, 15, [("eye", 0.0085, 2), ("arch", 0.0110, 0.0040)], thick=0.0011)
    ring = [G.leg(HOSE_TOP, SHORTS_OFF + 0.0024, arc=(a, a), count=1)[0][0] for a in range(0, 361, 6)]
    ring2 = [G.leg(HOSE_TOP, SHORTS_OFF + 0.0124, arc=(a, a), count=1)[0][0] for a in range(0, 361, 6)]
    ribbon(im, ring, [(q - p).normalized() for p, q in zip(ring, ring2)], 0.0026, 0.0010, "vp.black", seg=8, caps=False)
    # (moving as the skin under it does, as the stockings do: the leg's rule took it through the gown beside the slit)
    return P(both(im), "skin:shorts,leg,leg-right", 30.0)


# ------------------------------------------------------------------------------------------------ the women's fur coat

FUR_VP = ("vp.fur", "vp.fur-dark")
FC_TOP, FC_SAG, FC_HEM = 1.080, 1.030, 0.150
# the coat's trim: a mink's plush, shorter fuller locks lying close (Boreal Bolt's are long and slim, a trapper's furs)
VP_ROWS = ((0.40, 0.0120, 0.30, (4.0, 16.0), (0.030, 0.040)), (-0.15, 0.0140, 0.55, (8.0, 20.0), (0.028, 0.036)),
           (-0.60, 0.0160, 0.38, (12.0, 24.0), (0.024, 0.032)), (-0.55, 0.0200, 0.20, (200.0, 218.0), (0.020, 0.028)))
VP_SLIM = (0.34, 0.42)


def plush(*a, **k):
    """BB.fur_band with the plush: its locks fuller and, being short, fewer rings round and along them."""
    keep, lock = BB.SLIM, BL.lock
    BB.SLIM = VP_SLIM
    BL.lock = lambda *x, **y: lock(*x, **dict(y, rows=5, seg=6))
    try:
        return BB.fur_band(*a, rows=VP_ROWS, mats=FUR_VP, **k)
    finally:
        BB.SLIM, BL.lock = keep, lock     # its collar by the elbows and across the lower back; its hem at the ankles
FC_S = (0.500, 0.868)                            # its sleeves on the forearms (shares of the arm: the elbow 0.53)


def fc_g(s):
    """How far the fur sleeve stands off the forearm: full by the elbow (the coat's shoulders bunched there), closing
    toward the wrist round the lace falling from under it (wider, the bare forearm showed in its mouth)."""
    return 0.0190 - 0.0060 * smoothstep(0.62, FC_S[1], s)


def fc_frame(z):
    """The coat round the back at a height: (half-width, centre's depth, depth behind it, the front edge's angle)."""
    t = min(max((FC_TOP - z) / (FC_TOP - FC_HEM), 0.0), 1.0)
    return 0.208 + 0.064 * t ** 1.2, 0.048 - 0.012 * t, 0.096 + 0.122 * t ** 1.3, 80.0 - 12.0 * t ** 0.8


def fc_at(z, theta, e):
    """(built point, outward normal) on the fur coat: an open oval round the back, theta from the front (its edges)."""
    W, cy, D, _ = fc_frame(z)
    a = math.radians(theta)
    n = Vector((math.sin(a) / W, -math.cos(a) / D, 0.0)).normalized()
    return L(Vector((W * math.sin(a), cy - D * math.cos(a), z)) + n * e), n


def fc_top(theta):
    """The collar's height: at the elbows, sagging across the lower back."""
    a = abs((theta + 180.0) % 360.0 - 180.0)
    return FC_TOP - (FC_TOP - FC_SAG) * math.sin(math.radians(min(max(a - 90.0, 0.0), 90.0))) ** 1.5


def fc_point(u, v, e):
    """The coat by shares: u down from the collar to the hem, v round from its left front edge to its right."""
    th0 = fc_frame(FC_TOP)[3]
    th = th0 + (360.0 - 2 * th0) * v
    z = fc_top(th) + (FC_HEM - fc_top(th)) * u
    th0 = fc_frame(z)[3]
    th = th0 + (360.0 - 2 * th0) * v
    z = fc_top(th) + (FC_HEM - fc_top(th)) * u
    return fc_at(z, th, e), z, th


def fur_coat(m):
    """The women's robe's coat (Q308-Q311): slipped down off the shoulders, held at the elbows, to the ankles; its lining
    the player's (shown inside, at the open edges and the cuffs). By rarity (Q317), the shape alike: common plain black
    wool, its edges bound; uncommon the wool with a fur collar and fur cuffs; rare black fur, short and plain, fur down the
    front edges and at the hem too, and a rose clasp on its left sleeve; epic long soft locks over the pelts and gold thread
    along the edges; legendary the rose alight."""
    out = []
    tier = m["tier"]
    fur = tier >= 2
    cloth = "vp.fur" if fur else "vp.wool"
    im = IM("vp.fur-coat")
    rows, cols = 66, 124
    C.layered(im, [[fc_point(i / (rows - 1), j / (cols - 1), 0.0)[0][0] for j in range(cols)] for i in range(rows)],
              [[fc_point(i / (rows - 1), j / (cols - 1), -0.0060)[0][0] for j in range(cols)] for i in range(rows)], cloth, m["lining"],
              closed=False)
    # the pelts' seams (the wool's panels: every other one), and from epic a few long soft locks lying down over them (a
    # sleek pelt, its fullness at the edges)
    tufts, seats, rng = IM("vp.fur-coat-tufts"), [], random.Random(41)
    for k in range(15):
        v = 0.04 + 0.92 * k / 14
        zs = [i / 40 for i in range(2, 39)]
        if fur or k % 2:
            pts = [fc_point(u, v + 0.004 * math.sin(u * 23.0 + k), 0.0006)[0][0] for u in zs]
            K.tube(im, pts, 0.0010 if fur else 0.0008, seg=5, mat="vp.fur-dark" if fur else "vp.wool-dark")
        if k % 2 or tier < 3:
            continue
        u = rng.uniform(0.10, 0.22)
        while u < 0.90:
            (p, n), z, th = fc_point(u, v + rng.uniform(-0.012, 0.012), 0.0)
            down = Vector((0.0, 0.0, -1.0))
            along = (down + n * 0.16 + n.cross(down).normalized() * rng.uniform(-0.18, 0.18)).normalized()
            length = rng.uniform(0.050, 0.070)
            BL.lock(tufts, p, along, n, length, length * rng.uniform(0.15, 0.19), FUR_VP[0] if rng.random() > 0.35 else FUR_VP[1],
                    curl=rng.uniform(0.02, 0.08), bend=rng.uniform(-0.10, 0.10), rows=6, seg=7, flat=0.30)
            seats.append(p)
            u += rng.uniform(0.15, 0.22)
    out.append(P(im, "furcoat", 40.0))
    if seats:
        out.append(EC.R(tufts, "furcoat", seats))
    bound, bound_front = IM("vp.coat-binding"), IM("vp.coat-binding-front")     # (the wool's edges: a band of the darker wool)

    def bind(target, line, half):
        ribbon(target, [p for p, _ in line], [n for _, n in line], half, 0.0012, "vp.wool-dark", seg=8, caps=False)
    # the collar: a deep roll of fur along the top edge (from uncommon)
    th0 = fc_frame(FC_TOP)[3]
    ths = [th0 - 1.0 + (362.0 - 2 * th0) * j / 120 for j in range(121)]
    if tier >= 1:
        line = [fc_at(fc_top(a) - 0.010, a, 0.0020) for a in ths]
        out += plush([p for p, _ in line], [n for _, n in line], [Vector((0.0, 0.0, -1.0))] * len(line), 0.026, 0.020, False,
                           "vp-collar", "furcoat", 51, size=1.30)
    else:
        bind(bound, [fc_at(fc_top(a) - 0.0055, a, 0.0010) for a in [th0 + 0.3 + (359.4 - 2 * th0) * j / 120 for j in range(121)]], 0.0050)
    # the front edges (the left, mirrored) and the hem: fur from rare
    zs = [fc_top(th0) - 0.020 + (FC_HEM + 0.016 - fc_top(th0) + 0.020) * i / 60 for i in range(61)]
    t0 = fc_frame(FC_HEM)[3]
    if fur:
        line = [fc_at(z, fc_frame(z)[3] + 1.8, 0.0016) for z in zs]
        out += plush([p for p, _ in line], [n for _, n in line], [Vector((0.0, 0.0, -1.0))] * len(line), 0.018, 0.012, False,
                           "vp-front", "furcoat", 53, size=0.95, mirror=True)
        line = [fc_at(FC_HEM + 0.012, t0 + 1.0 + (358.0 - 2 * t0) * j / 140, 0.0016) for j in range(141)]
        out += plush([p for p, _ in line], [n for _, n in line], [Vector((0.0, 0.0, -1.0))] * len(line), 0.015, 0.011, False,
                           "vp-hem", "furcoat", 57, size=0.90)
    else:
        top_ = fc_top(th0) - (0.0110 if tier >= 1 else 0.0005)
        fz = [top_ + (FC_HEM + 0.0005 - top_) * i / 60 for i in range(61)]
        bind(bound_front, [fc_at(z, fc_frame(z)[3] + 1.0, 0.0010) for z in fz], 0.0050)
        bind(bound, [fc_at(FC_HEM + 0.0055, t0 + 0.3 + (359.4 - 2 * t0) * j / 140, 0.0010) for j in range(141)], 0.0050)
        out += [P(bound, "furcoat", 30.0), P(both(bound_front), "furcoat", 30.0)]
    # the sleeves on the forearms, a roll of fur at their tops (the coat's shoulders, at the elbows) and at the cuffs
    sl = IM("vp.fur-sleeve")

    def ring(t, e):
        s = FC_S[0] + (FC_S[1] - FC_S[0]) * t
        return arm(s, fc_g(s) + e, count=40)[0]
    C.layered(sl, [ring(i / 29, 0.0) for i in range(30)], [ring(i / 29, -0.0050) for i in range(30)], cloth, m["lining"])
    out.append(P(both(sl), "arm", 40.0))
    if tier == 0:                                         # (the wool's sleeves bound at both ends)
        cuffs_ = IM("vp.coat-binding-sleeve")
        for s_ in (FC_S[0] + 0.0045, FC_S[1] - 0.0045):
            g = fc_g(s_)
            pts, far = arm(s_, g + 0.0010, count=36)[0], arm(s_, g + 0.0110, count=36)[0]
            ns = [(q - p).normalized() for p, q in zip(pts, far)]
            ribbon(cuffs_, pts + pts[:1], ns + ns[:1], 0.0046, 0.0012, "vp.wool-dark", seg=8, caps=False)
        out.append(P(both(cuffs_), "arm", 30.0))
    for s_, half, thick, seed in ((FC_S[0] + 0.012, 0.013, 0.011, 61), (FC_S[1] - 0.012, 0.015, 0.012, 67)):
        if tier == 0:
            break
        g = fc_g(s_)
        pts, far = arm(s_, g + 0.0010, count=36)[0], arm(s_, g + 0.0110, count=36)[0]
        flow = G.arm_at(s_)[1]
        out += plush(pts, [(q - p).normalized() for p, q in zip(pts, far)], [flow] * len(pts), half, thick, True,
                           f"vp-cuff{seed}", "arm", seed, size=0.85, mirror=True)
    edge = GOLD if m["tier"] >= 3 else None
    if edge:                                              # gold thread along the edges (epic)
        gold = IM("vp.fur-gold")
        pts = [fc_at(z, fc_frame(z)[3] + 0.15, -0.0030)[0] for z in zs]
        K.tube(gold, pts, 0.0021, seg=6, mat=GOLD)
        out.append(P(both(gold), "furcoat", 30.0))
    if m["tier"] >= 2:                                    # the rose clasp where the coat is held: on its left sleeve's top, before the elbow (rare)
        clasp = IM("vp.fur-clasp")
        s_ = FC_S[0] + 0.014
        g = fc_g(s_)
        p = arm(s_, g + 0.0200, arc=(-48.0, -48.0), count=1)[0][0]
        d = (p - arm(s_, g, arc=(-48.0, -48.0), count=1)[0][0]).normalized()
        d = (d + Vector((0.0, -0.6, 0.0))).normalized()
        for way in ((1.0, 0.0, -0.4), (-0.3, 0.0, -1.0)):
            leaf(clasp, p, d, Vector(way).normalized(), 0.034)
        rose(clasp, p, d, 0.0230, m)
        out.append(P(clasp, "arm", 30.0))
    return out


def heels(ctx):
    """The shoes' crimson heels."""
    im = IM("vp.heels")
    for name in ("shoe", "shoe-right"):
        pts = [ctx["pieces"][name].matrix_world @ v.co for v in ctx["pieces"][name].data.vertices]
        back = max(p.y for p in pts if p.z < 0.030)
        low = [(p.x, p.y) for p in pts if p.z < 0.026 and p.y > back - 0.058]
        ring = [Vector(low[i]) for i in convex_hull_2d(low)]
        mid = sum(ring, Vector((0.0, 0.0))) / len(ring)
        rows = []
        for z, grow in ((0.0295, 0.0030), (0.0290, 0.0040), (0.014, 0.0026), (0.0, 0.0034)):
            rows.append(im.add([Vector((p.x, p.y, 0.0)) + Vector(((p - mid).normalized().x, (p - mid).normalized().y, 0.0)) * grow + UP * z for p in ring]))
        for a, b in zip(rows, rows[1:]):
            im.bridge(a, b, "vp.heel")
        im.cap(rows[0], "vp.heel")
        im.cap(list(reversed(rows[-1])), "vp.heel")
    return P(im, "skin:shoe,shoe-right", 30.0)


# ------------------------------------------------------------------------------------------------ the look

def build(kind, tier, ctx):
    m = C.materials(kind, tier, MAKER)
    part = m["weave_part"]
    m["glow"] = part.m("rune")
    m["boot"] = "vp.shoe"
    C.LT.CLEAR[0] = C.LT.Clearance(ctx)
    C.TORSO_AT[0] = None
    _HULL.clear()
    _LINE.clear()
    woman = C.is_woman(ctx)
    gowned = woman and kind != "robe"
    OPEN[0] = woman and not C.hood_up()
    top, hem = C.WAIST[kind], C.HEMS[kind] + (0.018 if kind == "robe" else 0.0)      # (the lace hangs below it)
    rows_ = lace_rows(tier, 1.0 if kind != "garb" else 0.72)
    span = {"robe": 26.0, "coat": 22.0, "garb": 22.0}[kind]
    look = dict(skirt=False, boot_strap="vp.shoe", boot_cuff="vp.black", hem_band=(0.0130, 0.0270) if kind != "garb" else (0.0110, 0.0210))

    def skirt_extra(im, _, kind_, name, at, a0, a1, off, top_, hem_):
        # the lace below the hem: the width of a repeat alike on every panel
        e0 = C.panel_e(hem_, off, top_)

        def on(a, v, e):
            return at(hem_ + 0.0075 - v, a, e0 + 0.0006 + e)[0]
        long = sum((on(a0 + (a1 - a0) * (j + 1) / 30, 0.0, 0.0) - on(a0 + (a1 - a0) * j / 30, 0.0, 0.0)).length for j in range(30))
        piece = IM("tmp-lace")
        lace(piece, on, a0, a1, max(2, round(long / (0.033 if kind != "garb" else 0.026))), rows_)
        im.merge(piece)
        if tier >= 3:
            z = hem_ + look["hem_band"][1] + 0.0065
            pts, ns = zip(*[C.on_surface(at, z, a0 + (a1 - a0) * j / 60, C.panel_e(z, off, top_) + 0.0010) for j in range(61)])
            ribbon(im, list(pts), list(ns), 0.0024, 0.0009, GOLD, seg=8)
    look["skirt_extra"] = skirt_extra

    if OPEN[0]:                                           # (the body's own shirt out of the neckline: the skin is under it)
        ctx.setdefault("hidden", set()).add("top")
    mine = dict(ctx)

    def copy_of(source, keep, grow, mat, name, rig):
        if OPEN[0] and name in ("lining-top", "lining-trunk", "lining-end-torso"):
            def keep(i, p, all_=keep):                    # (under the cloth's top, well clear of it)
                q = G.modelled(p)
                cy = body.TORSO(min(max(q.z, 0.78), 1.36))[3]
                return all_(i, p) and q.z < n_z(math.degrees(math.atan2(q.x, -(q.y - cy)))) - 0.012
        if OPEN[0] and name.startswith("lining-arm."):
            def keep(i, p, all_=keep):                    # (below the sleeve's top)
                q = G.modelled(p)
                q = Vector((abs(q.x), q.y, q.z))
                s = G.arm_share(q)
                mid, _, n, b = G.arm_at(s)
                d = q - mid
                return all_(i, p) and s >= s_top(math.degrees(math.atan2(d.dot(b), d.dot(n)))) + 0.024
        if name.startswith("soft-"):
            mat = "vp.shoe"
        elif "leg" in name and (gowned or kind == "robe"):
            mat = "vp.gown" if gowned else mat
        elif "shorts" in name and gowned:
            mat = "vp.gown"
        if woman and name == "lining-shorts":             # (the body's shorts bare where the slit shows the thigh)
            def keep(i, p, all_=keep):
                q = G.modelled(p)
                cy = body.TORSO(min(max(q.z, 0.78), 1.36))[3]
                a = math.degrees(math.atan2(q.x, -(q.y - cy)))
                return all_(i, p) and not (q.z < W_SHORTS and 18.0 < a < 118.0)
        return ctx["copy_of"](source, keep, grow, mat, name, rig)
    mine["copy_of"] = copy_of
    if gowned or kind == "robe":
        out = C.legwear(mine, m, "robe", look)
        if woman:                                         # (the left thigh in the slit: no lining over it)
            import bpy
            for part in [x for x in out if x["obj"].name == "lining-leg"]:
                out.remove(part)
                bpy.data.objects.remove(part["obj"])
        for name in ("leg", "leg-right"):                 # the stockings (the women's widening to the shorts' legs, which they go on up)
            if woman:
                out.append({"obj": ctx["copy_of"](ctx["pieces"][name], lambda i, p: G.modelled(p).z <= 0.692,
                                                  lambda p: 0.0012 + SHORTS_OFF * smoothstep(0.600, 0.688, G.modelled(p).z), "vp.stocking", f"hose-{name}", ctx["rig"])})
            else:
                out.append({"obj": ctx["copy_of"](ctx["pieces"][name], lambda i, p: G.modelled(p).z <= 0.46, 0.0012, "vp.hose", f"hose-{name}", ctx["rig"])})
        if woman:                                         # (on up the shorts' legs to the top of the thigh)
            out.append({"obj": ctx["copy_of"](ctx["pieces"]["shorts"], lambda i, p: G.modelled(p).z <= HOSE_TOP, 0.0012, "vp.stocking", "hose-shorts", ctx["rig"])})
        if True:                                          # (the ankles between the stocking and the shoe)
            for name in ("shoe", "shoe-right"):
                out.append({"obj": ctx["copy_of"](ctx["pieces"][name], lambda i, p: G.modelled(p).z >= 0.092, 0.0011, "vp.stocking" if woman else "vp.hose", f"ankle-{name}", ctx["rig"])})
        if woman:
            out += [heels(ctx), stocking_tops(m)]
    else:
        out = C.legwear(mine, m, kind, look)
    if woman:
        more, gat = gown(m, top, kind)
        out += more
    trunk = torso_open(m, kind, top - 0.009) if OPEN[0] else C.torso(m, kind, top - 0.009, look)
    out.append(trunk)
    furred = woman and kind == "robe"                     # (the women's robe: the fur coat over the dress, its sleeves on the forearms)
    out += sleeves(m, kind, bare=OPEN[0], upto=FC_S[0] + 0.080 if furred else None, shape="coat" if furred else None)
    if woman and kind == "robe":                          # (the dress is the gown)
        parts, at = [], gat
    elif woman and kind == "garb":
        parts, at = peplum(m, top, hem, look)
    else:
        parts, at = C.skirt_parts(m, kind, top, hem, {"robe": 0.55, "coat": 0.24, "garb": 0.10}[kind], look, front_span=span,
                                  opening=C.coat_opening if kind == "coat" else None)
    out += parts
    face = Face(kind, at, top, woman, span, panels=not (woman and kind != "coat"))
    out += bodice(m, kind, face, woman) + cuffs(m, kind, solid=not furred)
    if furred:
        out += fur_coat(m)
    on = HC.front_at()
    blooms, seats = IM("vp.roses"), []

    def bloom(p, d, r):
        rose(blooms, p, d, r, m)
        seats.append(p)
    if OPEN[0]:
        out += neck_lace(m, on) + choker(ctx, m)
    elif not woman and not C.hood_up():
        out += [collar(ctx, m), jabot(m, on)]
    if not woman or C.hood_up():                          # the pinned rose (the men's at every rarity)
        if woman:                                         # (the hood up: on the flat chest under the cowl's edge, above the raised bust's slope, facing out)
            p, d = on(0.056, 1.248, 0.0045)
            d = (d + Vector((0.0, -1.0, 0.0))).normalized()
            size = 0.0220                                  # (a little smaller and closer: from the side it peeks past the near breast's slope)
        else:
            p, d = on(0.066, 1.262 if not C.hood_up() else 1.222, 0.0072)
            size = 0.0260
        pin = IM("vp.pinned-rose")
        for way in ((1.0, 0.0, -0.6), (0.25, 0.0, -1.0)):
            leaf(pin, p, d, Vector(way).normalized(), 0.0400 * size / 0.0260)
        rose(pin, p, d, size, m)
        out.append(P(pin, "trunk", 30.0))
    if tier >= 1:
        chest = [(a, min(z, n_z(a) - 0.030)) for a, z in ((38.0, 1.152), (45.0, 1.180), (45.0, 1.212), (50.0, 1.240), (55.0, 1.266))] if OPEN[0] else \
            [(38.0, 1.160), (46.0, 1.188), (45.0, 1.224), (54.0, 1.272), (58.0, 1.320)] if woman else [(50.0, 1.052), (43.0, 1.120), (50.0, 1.190), (44.0, 1.252), (54.0, 1.318)]
        im, pts, ns = thorns(m, face.on, spline(chest, 60), curl=-1)
        trunk["im"].merge(both(im))
        if tier >= 2:
            chest_blooms = IM("vp.chest-roses")
            for i, r in ((14, 0.0200), (42, 0.0225)):
                rose(chest_blooms, pts[i], ns[i], r, m)
            out.append(P(both(chest_blooms), "trunk", 30.0))
        low = {"robe": [(30.0, hem + 0.040), (40.0, 0.300), (34.0, 0.460), (44.0, 0.620), (37.0, 0.760)],
               "coat": [(32.0, hem + 0.040), (42.0, 0.590), (34.0, 0.690), (44.0, 0.780), (38.0, 0.850)]}.get(kind)
        if woman and kind == "robe":
            low = [(w_slit(z)[0] + w_slit(z)[1] + 8.0, z) for z in [hem + 0.040 + (0.800 - hem - 0.040) * i / 6 for i in range(7)]]
        elif woman:
            low = low if kind == "coat" else None
        if low:
            im, pts, ns = thorns(m, face.on, spline(low, 130), sway=2.2)
            (more if woman and kind == "robe" else parts)[0]["im"].merge(both(im))
            if tier >= 2:
                for i, r in ((8, 0.0270), (52, 0.0230), (96, 0.0210)):
                    bloom(pts[i], ns[i], r)
                    q, d = Vector((-pts[i].x, pts[i].y, pts[i].z)), Vector((-ns[i].x, ns[i].y, ns[i].z))
                    bloom(q, d, r)
    if tier >= 2:                                         # the garland round the corset's lower edge, from its point to the left hip
        path = [(a, bodice_low(a) - 0.006) for a in [(2.0 if woman else 21.0) + (100.0 if woman else 84.0) * i / 70 for i in range(71)]]      # (the men's bow sits at the point)
        im, pts, ns = thorns(m, face.cloth, path, r=0.0026)
        out.append(P(im, "robe", 30.0))
        for i, r in ((3, 0.0235), (22, 0.0195), (41, 0.0225), (60, 0.0185)):
            bloom(pts[i], ns[i], r)
    if seats:
        out.append(dict(P(blooms, "mermaid" if woman and kind == "robe" else "robe", 30.0), seats=seats))
    if C.hood_up():
        out += C.hood_up_parts(ctx, m, look)
    elif not woman:                                       # (the women's hood is there only while raised: Q314)
        out.append(C.hood_down(m, look))
    return out


TYPES = {k: (lambda ctx, tier, k=k: build(k, tier, ctx)) for k in ("robe", "coat", "garb")}


def outfit(kind, tier, ctx):
    out = []
    for one in kind.split("+"):
        out += TYPES[one](ctx, tier)
    return out
