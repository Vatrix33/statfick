# hmcl13.py: Hellmade's clothing (GM3 step 13, the manager's scratch) on cloth13's frame. The user's answers (2026-12-16):
# Q241 an infernal court dress: a fitted royal uniform, a double-breasted front with two rows of gold fastenings, a high
# standing collar, wide turned-back cuffs, gold embroidery, no cape; Q242 the collar, the cuffs and the front panel are
# Hellmade's own, black and crimson from rare, with gold edges, the rest and the hood in the player's fabric; Q243 straight
# hems with a broad gold border; Q244 (the user's words) the women wear "a royal dress" under the coat and the garb, Q245 to
# the ankles, a wide skirt in deep folds, gold-edged shoes just visible, Q246 black, crimson from rare, a broad gold border
# at its hem; Q247 the ladder the armour's, in thread: common plain, gold fastenings, a narrow gold hem; uncommon the broad
# gold borders; rare gold filigree on the front and the cuffs and a ruby at the collar; epic rows of lozenges with rubies;
# legendary embroidered gold flames with glowing hearts.
# After the first showing (Q257, not approved): Q261 the women's three garments open in a V that ends between the breasts,
# the standing collar open at the front, its edges running down into it (Q262 all three; with the hood up its cowl covers
# the chest, drawn closed as before); Q263 the men's robe a long open frock coat: lapels over a buttoned waistcoat and a
# white neckcloth, squared shoulders, narrow sleeves, the skirt to the ankles open over trousers and boots.
import math

from mathutils import Matrix, Vector

import body
import cloth13 as C
import ct13
import fitkit as G
import hm13
import hmroyal13 as HR
import itemkit as K
from arm13 import Head, P
from elt13 import lump, ribbon
from fitkit import L, arm, both
from itemkit import IM, smoothstep

MAKER = "hellmade"
UP = Vector((0.0, 0.0, 1.0))
K.material("hm.court-black", "#2f272c", "#140d11", band=0.30)
K.material("hm.court-black-deep", "#1e181c", "#0b0709", band=0.30)
K.material("hm.court", "#931f3b", "#4f0c20", band=0.30)
K.material("hm.court-deep", "#651329", "#370816", band=0.30)
K.material("hm.gold-thread", "#f0cf68", "#b08a30", band=0.30)
K.material("hm.boot", "#40363c", "#1c1418", band=0.30)          # black leather
K.material("hm.button", "#f0c860", "#a8782c", band=0.30, shine=("#fff2c0", 0.40, 0.40))
K.material("hm.neckcloth", "#f4efe6", "#c6bbb9", band=0.30)
K.material("hm.ruby", "#d81e3c", "#7a0c1e", band=0.30, shine=("#ffd6dc", 0.30, 0.9))
GOLD = "hm.gold-thread"
GOWN_HEM = 0.108
GOWN_FLARE = 0.66
FOLDS = 15                # the gown's folds round it
CUFF = {"robe": (0.665, 0.846), "coat": (0.700, 0.884), "garb": (0.640, 0.806)}
PANEL = 20.0              # the robe's front panel below the waist, degrees each side


# ------------------------------------------------------------------------------------------------ small kit

def sewn(im, on, rows, e, mat):
    """A flat shape of thread on the cloth: on(u, v, e) -> a point; rows [(v, u0, u1)] from its foot up."""
    made = [im.add([on(u0 + (u1 - u0) * j / 4, v, e) for j in range(5)]) for v, u0, u1 in rows]
    for a, b in zip(made, made[1:]):
        im.bridge(a, b, mat, closed=False)


def lozenge(im, on, u, v, wide, tall, gem=None):
    """A gold lozenge sewn on the cloth, a ruby (or its dark ground) in it."""
    def rows(w, h):
        return [(v + h / 2 * (2 * i / 6 - 1), u - w / 2 * (1 - abs(2 * i / 6 - 1)), u + w / 2 * (1 - abs(2 * i / 6 - 1))) for i in range(7)]
    sewn(im, on, rows(wide, tall), 0.0016, GOLD)
    if gem:
        sewn(im, on, rows(wide * 0.52, tall * 0.52), 0.0026, gem)


def flame(im, on, u, v, wide, tall, glow):
    """A gold flame sewn on the cloth, its heart alight."""
    def rows(w, h, v0):
        pts = hm13.flame_outline(h, w, 10)
        half = len(pts) // 2
        right, left = pts[:half], list(reversed(pts[half + 1:]))
        return [(v0 + r[1], u + l[0], u + r[0]) for l, r in zip(left, right)] + [(v0 + h, u - 0.0002, u + 0.0002)]
    sewn(im, on, rows(wide, tall, v), 0.0016, GOLD)
    sewn(im, on, rows(wide * 0.46, tall * 0.56, v + tall * 0.08), 0.0026, glow)


def lyre(v0, k, low=0.0):
    """Hellmade's scroll, one half (x > 0): from a point at the foot a stem bowing out and up, winding in at its top; a scroll
    leaving it outward low down, a small one inward above; `k` its scale, `low` how far it runs on below. Returns its lines
    of (x, v) and its leaves (x, v, the way they point in degrees, their length)."""
    stem = HR.bezier((0.0015, -low), (0.056, 0.030), (0.0315, 0.100), 48)
    head = HR.curl(stem[-1], (stem[-1][0] - stem[-3][0], stem[-1][1] - stem[-3][1]), 1, 0.0118, turns=1.05)
    out = HR.curl(stem[15], (0.90, 0.10), 1, 0.0105, turns=0.95)
    inner = HR.curl(stem[31], (-0.55, 0.85), 1, 0.0078, turns=0.90)
    leaves = []
    for i, way, size in ((8, -38.0, 0.0150), (24, 8.0, 0.0150), (38, 42.0, 0.0140), (22, 128.0, 0.0120)):
        leaves.append((stem[i][0] * k, v0 + stem[i][1] * k, way, size * k))
    return [[(x * k, v0 + v * k) for x, v in line] for line in (stem + head[1:], out, inner)], leaves


def leaf(im, on, x, v, way, size, e):
    """A gold leaf sewn on the cloth from (x, v), pointing along `way` (degrees from across, up positive)."""
    d = (math.cos(math.radians(way)), math.sin(math.radians(way)))
    made = []
    for i in range(8):
        t = i / 7
        w = size * 0.21 * math.sin(math.pi * t ** 0.75) + 0.0002
        c = (x + d[0] * size * t, v + d[1] * size * t)
        made.append(im.add([on(c[0] + d[1] * w * u, c[1] - d[0] * w * u, e + 0.0006 * (1 - u * u)) for u in (-1.0, 0.0, 1.0)]))
    for a, b in zip(made, made[1:]):
        im.bridge(a, b, GOLD, closed=False)


def button(im, p, n, r):
    """A domed gold button with a rim."""
    mtx = Matrix.Translation(p) @ n.to_track_quat("Z", "Y").to_matrix().to_4x4()
    K.lathe(im, [(0.0, r * 0.62), (r * 0.40, r * 0.56), (r * 0.70, r * 0.34), (r * 0.78, r * 0.22), (r, r * 0.24), (r, 0.0), (0.0, -0.0006)], seg=16,
            mat="hm.button", axis_matrix=mtx)


# ------------------------------------------------------------------------------------------------ the women's neckline (Q261)

TIP = 1.2046              # the V's foot, between the breasts (modelled; Q271, Q273: as an evening dress's; with Q275's bust)
V_TOP, V_WIDE = 1.349, 0.062
OPEN = [False]            # whether the garment being built has it


def v_x(z):
    """Half the neckline's width at a height."""
    return V_WIDE * min(max((z - TIP) / (V_TOP - TIP), 0.0), 1.0) ** 0.68


def v_z(degrees):
    """The neckline's height at an angle round the trunk: the V in front, the round neck beside and behind it."""
    a = abs((degrees + 180.0) % 360.0 - 180.0)
    high = C.neck_z(a)
    if a > 80.0:
        return high
    if a < 0.01:
        return TIP
    inside = lambda z: C.torso_at(z, a, 0.0)[0].x < v_x(z)
    if not inside(high):
        return high
    lo, hi = TIP, high
    for _ in range(30):
        mid = (lo + hi) / 2
        lo, hi = (lo, mid) if inside(mid) else (mid, hi)
    return hi


def v_angle():
    """The angle where the V meets the round neck: the open collar starts there."""
    lo, hi = 1.0, 80.0
    for _ in range(30):
        mid = (lo + hi) / 2
        lo, hi = (mid, hi) if v_z(mid) < C.neck_z(mid) - 1e-5 else (lo, mid)
    return hi


def torso_open(m, kind, low, rows=36):
    """The frame's trunk with the V cut into it."""
    im = IM(f"cl.{kind}-body")
    count = G.COUNT
    angles = [360.0 * j / count for j in range(count)]
    tops = [v_z(a) for a in angles]

    flat_z = TIP - 0.016                                  # level rows from under the opening's foot: slanting ones tore the
                                                          # crease under the bust into ticks of ink (Q275's raised bust)
    def ring(t, e):
        return [C.torso_at(z + (flat_z - z) * t / 0.36 if t < 0.36 else flat_z + (low - flat_z) * (t - 0.36) / 0.64, a, e)[0]
                for a, z in zip(angles, tops)]
    C.layered(im, [ring(i / (rows - 1), 0.0) for i in range(rows)], [ring(i / (rows - 1), -C.THICK) for i in range(rows)],
              m["weave"], lambda t: m["lining"] if t < 0.06 else m["weave"])
    a0 = v_angle() - 1.5                                  # the round neck's edge, bound under the collar
    edge = [a0 + (360.0 - 2 * a0) * j / 120 for j in range(121)]
    cs, ns = zip(*[C.torso_at(C.neck_z(a), a, 0.0) for a in edge])
    C.band(im, list(cs), list(ns), 0.0050, dict(m, trim=m["own"], braid=False))
    return P(im, "trunk", 40.0)


def neckline_edge(m, on):
    """The V's edge in gold, from its foot up to the collar on either side."""
    wide = 0.0032 if m["tier"] < 1 else 0.0048
    im = IM("hm.neckline")
    a0 = v_angle()
    z1 = C.neck_z(a0) - 0.001
    for side in (-1, 1):
        zs = [TIP - 0.002 + (z1 - TIP + 0.002) * i / 50 for i in range(51)]
        pts, ns = zip(*[on(side * (v_x(z) - 0.0008), z, 0.0068) for z in zs])
        ribbon(im, list(pts), list(ns), wide, 0.0030, GOLD, seg=12)
    return P(im, "trunk", 30.0)


# ------------------------------------------------------------------------------------------------ the men's frock coat (Q263)

CLOSE = 1.045             # where the coat's one button closes it over the waistcoat
SUIT_TALL = 0.030


def suit_in(z):
    """How far from the middle the coat's front edge runs: from the neck's side in to the button, a little out below it."""
    if z >= CLOSE:
        return 0.004 + 0.054 * ((z - CLOSE) / 0.300) ** 0.90
    return 0.004 + 0.009 * (CLOSE - z) / 0.068


def frock_opening(z):
    u = min(max((C.WAIST["robe"] - z) / (C.WAIST["robe"] - C.HEMS["robe"]), 0.0), 1.0)
    return 2.5 + 13.0 * u ** 1.1


def squared(old):
    """A sleeve's rule with a padded, squared head."""
    def rule(kind, s):
        g = old(kind, s)
        pad = 0.0044 * smoothstep(0.020, 0.095, s) * (1 - smoothstep(0.12, 0.32, s))
        return lambda a: g(a) + pad * max(0.0, math.cos(math.radians(a))) ** 0.9
    return rule


def suit_front(ctx, m, on):
    """The waistcoat in Hellmade's own colour with a row of gold buttons, the coat's peaked lapels over it edged in gold, the
    neckcloth, and the embroidery by the ladder on the lapels."""
    tier, up = m["tier"], C.hood_up()
    low = 0.986
    vest = IM("hm.waistcoat")
    rows, cols = 44, 17

    def grid(e):
        out = []
        for i in range(rows):
            row = []
            for j in range(cols):
                u = -1 + 2 * j / (cols - 1)
                high = C.neck_z(u * 25.0) - 0.003
                z = high + (low - high) * i / (rows - 1)
                row.append(on(u * (suit_in(z) + 0.010), z, e)[0])
            out.append(row)
        return out
    C.layered(vest, grid(0.0030), grid(0.0004), m["own"], m["own"], closed=False)
    out = [P(vest, "trunk", 40.0)]
    coat = IM("hm.lapels")
    wide = 0.0024 if tier < 1 else 0.0034

    def leaf_of(side, z0, z1, width, slant):
        """A lapel's or the collar's leaf: rows from its foot up along the front edge, each running out and a little up."""
        def spot(s, t, e):
            z_, w, f = z0 + (z1 - z0) * s, width(s), math.radians(slant(s))
            return on(side * (suit_in(z_) + w * t * math.cos(f)), min(z_ + w * t * math.sin(f), 1.350), e + 0.0012 * math.sin(math.pi * min(t, 1.0)))
        n, k = 26, 11
        C.layered(coat, [[spot(i / (n - 1), j / (k - 1), 0.0080)[0] for j in range(k)][::-side] for i in range(n - 1, -1, -1)],
                  [[spot(i / (n - 1), j / (k - 1), 0.0044)[0] for j in range(k)][::-side] for i in range(n - 1, -1, -1)],
                  m["own_deep"], m["own_deep"], closed=False)
        inset = lambda s: 1.0 - wide * 0.8 / max(width(s), 0.004)
        for line in ([spot(i / 40, inset(i / 40), 0.0086) for i in range(41)], [spot(0.985, inset(1.0) * i / 20, 0.0086) for i in range(21)]):
            pts, ns = zip(*line)
            ribbon(coat, list(pts), list(ns), wide, 0.0010, GOLD, seg=10)
        return spot
    for side in (-1, 1):
        leaf_of(side, CLOSE, 1.286, lambda s: 0.004 + 0.048 * s ** 0.72, lambda s: 6.0 + 25.0 * s)
        leaf_of(side, 1.294, 1.342, lambda s: 0.036 - 0.012 * s, lambda s: 6.0 + 12.0 * s)
        zs = [CLOSE - (CLOSE - low) * i / 20 for i in range(21)]                      # the front edge below the button
        pts, ns = zip(*[on(side * (suit_in(z) + wide), z, 0.0044) for z in zs])
        ribbon(coat, list(pts), list(ns), wide, 0.0010, GOLD, seg=10)
    out.append(P(coat, "trunk", 30.0))
    work = IM("hm.buttons")
    for z in (1.220, 1.184, 1.148, 1.112, 1.078):
        button(work, *on(0.0, z, 0.0032), 0.0062)
    button(work, *on(0.0, CLOSE - 0.004, 0.0060), 0.0088)
    for z in (1.072, 1.026):
        for side in (-1, 1):
            button(work, *on(side * 0.056, z, 0.0004), 0.0080)
    out.append(P(work, "trunk", 30.0))
    if tier >= 2:
        lines = []
        for side in (-1, 1):
            one, _ = HR.s_scroll((side * 0.0530, 1.220), 0.0185, 0.0072, 90.0 - side * 19.0, bow=0.22 * side)
            lines += one
        HR.lay(coat, lines, [], lambda x, z: on(x, z, 0.0094)[0], GOLD, radius=0.0036, taper=0.35, both_ends=True)

        def flat(x, v, e):
            return on(x, v, 0.0090 + e)[0]
        for side in (-1, 1):
            for way, size in ((90.0 + side * 46.0, 0.0115), (270.0 + side * 46.0, 0.0115)):
                leaf(coat, flat, side * 0.0530, 1.220, way, size, 0.0014)
    if tier >= 3:
        row = IM("hm.front-lozenges")
        for z in (1.202, 1.166, 1.130, 1.095):
            gem = hm13.ruby_lozenge(dict(gold="hm.button", gem="hm.ruby"), 0.0110, 0.0165, "loz")
            row.merge(ct13.wrapped(gem, lambda x, zz, z=z: on(x, z + zz, 0.0034)))
        out.append(P(row, "trunk", 30.0))
    if not up:
        out += neckcloth(ctx, m, on)
    return out


def neckcloth(ctx, m, on):
    """The white neckcloth: wound round the neck inside the collar, knotted at the throat, its two ends falling in folds on
    the waistcoat; from rare a ruby pinned on it."""
    head = Head(ctx)
    wound = IM("hm.neckcloth-band")
    angles = [360.0 * j / 72 for j in range(72)]

    def ring(t, e):
        out = []
        for a in angles:
            free = 1.0 - smoothstep(55.0, 70.0, min(a, 360.0 - a))      # (wider only in front, where the collar is open)
            foot = C.torso_at(C.neck_z(a) - 0.006, a, 0.0012 + 0.0034 * free + e)[0]
            z = foot.z + 0.036 * t
            r = max(head.radius(foot.z + h, a) for h in (0.010, 0.020, 0.036)) + 0.0036 + 0.0034 * free + e + (0.0016 * math.sin(math.pi * 3 * t) ** 2 + 0.0045 * math.sin(math.pi * t)) * free
            g = math.radians(a)
            out.append(foot.lerp(Vector((r * math.sin(g), head.cy - r * math.cos(g), z)), smoothstep(0.0, 0.60, t)))
            out[-1].z = z
        return out
    n = 13
    C.layered(wound, [ring(1 - i / (n - 1), 0.0) for i in range(n)], [ring(1 - i / (n - 1), -0.0018) for i in range(n)], "hm.neckcloth", "hm.neckcloth")
    fall = IM("hm.neckcloth")
    for z0, z1, w0, w1, e0, folds in ((1.331, 1.236, 0.012, 0.029, 0.0062, 3.0), (1.333, 1.276, 0.011, 0.0235, 0.0112, 2.5)):
        def spot(t, u, e, z0=z0, z1=z1, w0=w0, w1=w1, e0=e0, folds=folds):
            w = w0 + (w1 - w0) * t ** 0.8
            z = z0 + (z1 - z0) * t + 0.0070 * t * abs(u) ** 2 - 0.0030 * t * math.cos(folds * math.pi * u)
            return on(u * w, z, e0 + e + 0.0020 * t ** 0.6 * math.cos(folds * math.pi * u) - 0.0020 * abs(u) ** 3)[0]
        rows, cols = 16, 29
        C.layered(fall, [[spot(i / (rows - 1), -1 + 2 * j / (cols - 1), 0.0) for j in range(cols)] for i in range(rows)],
                  [[spot(i / (rows - 1), -1 + 2 * j / (cols - 1), -0.0018) for j in range(cols)] for i in range(rows)], "hm.neckcloth", "hm.neckcloth", closed=False)
    p, nn = on(0.0, 1.334, 0.0110)
    nn = Vector((0.0, nn.y, nn.z)).normalized()
    lump(fall, p, Vector((1.0, 0.0, 0.0)), nn, nn.cross(Vector((1.0, 0.0, 0.0))), 0.0150, 0.0085, 0.0115, "hm.neckcloth", seg=18, rows=10)
    out = [P(wound, "neck", 40.0), P(fall, "trunk", 30.0)]
    if m["tier"] >= 2:
        gem = hm13.ruby_lozenge(dict(gold="hm.button", gem="hm.ruby"), 0.0200, 0.0270, "hm.throat-ruby")
        out.append(P(ct13.wrapped(gem, lambda x, zz: on(x, 1.303 + zz, 0.0142)), "trunk", 30.0))
    return out


# ------------------------------------------------------------------------------------------------ the double-breasted front

def panel_half(z, top):
    """Half the front panel's width at a height: broad over the chest, narrowing to the waist."""
    keys = ((top, 0.046), (1.080, 0.058), (1.220, 0.078), (1.300, 0.071), (1.352, 0.052))
    if OPEN[0]:                                           # (beside the open neckline it runs on up to the collar)
        keys = keys[:3] + ((1.300, 0.0790), (1.352, 0.0745))
    if z <= keys[0][0]:
        return keys[0][1]
    for (z0, w0), (z1, w1) in zip(keys, keys[1:]):
        if z <= z1:
            return w0 + (w1 - w0) * smoothstep(z0, z1, z)
    return keys[-1][1]


def front_at():
    """on(x, z, e) -> (point, normal) on the garment's front, x across in metres, bridged over the hollow under the bust."""
    cache = {}

    def base(x, z):
        key = (round(x, 5), round(z, 5))
        if key not in cache:
            lo, hi = -80.0, 80.0
            for _ in range(24):
                mid = (lo + hi) / 2
                if C.torso_at(z, mid, 0.0)[0].x < x:
                    lo = mid
                else:
                    hi = mid
            a = (lo + hi) / 2
            p, n = C.torso_at(z, a, 0.0)
            over = 0.0
            ahead = Vector((0.0, n.y, 0.0)).normalized()
            for d in (0.010, 0.020, 0.030, 0.040):
                if z + d > C.neck_z(a) or z - d < 0.94:
                    break
                over = max(over, ((C.torso_at(z + d, a, 0.0)[0] + C.torso_at(z - d, a, 0.0)[0]) / 2 - p).dot(ahead))
            if C.hood_up():                               # (flat on the cloth under the cowl: spanning the hollow over the bust it came through)
                over *= 1 - smoothstep(1.225, 1.262, z)
            cache[key] = (p + ahead * over, n, p)
        return cache[key]

    def on(x, z, e):
        p, n, _ = base(x, z)
        return p + n * e, n

    def under(x, z, e):                                   # (the cloth itself there, not bridged)
        _, n, p = base(x, z)
        return p + n * e
    on.under = under
    return on


def front_panel(m, kind, on):
    """The front panel from the collar to the waist in Hellmade's own colour, its edges in gold, two rows of gold buttons,
    its embroidery by the ladder."""
    tier, top = m["tier"], C.WAIST[kind]
    low = {"robe": 0.988, "coat": 1.000, "garb": 0.991}[kind]
    im = IM("hm.front")
    rows, cols = (46, 19) if not OPEN[0] else (64, 25)
    cut = {}

    def high(u, z_):
        if OPEN[0]:                                       # (where the V's line crosses this share of the panel's width)
            if u not in cut:
                z0, z1 = TIP, C.neck_z(48.0) - 0.002
                if abs(u) * panel_half(z1, top) < v_x(z1):
                    for _ in range(30):
                        mid = (z0 + z1) / 2
                        z0, z1 = (z0, mid) if v_x(mid) > abs(u) * panel_half(mid, top) else (mid, z1)
                cut[u] = z1
            return cut[u]
        return C.neck_z(math.degrees(u * 0.5)) - 0.003

    def grid(e):
        out = []
        for i in range(rows):
            t = i / (rows - 1)
            row = []
            for j in range(cols):
                u = -1 + 2 * j / (cols - 1)
                z = high(u, 0) + (low - high(u, 0)) * t
                if OPEN[0]:                               # (level rows from a little under the V's foot: no slanting quads over the bust)
                    flat_z = TIP - 0.016
                    z = high(u, 0) + (flat_z - high(u, 0)) * t / 0.36 if t < 0.36 else flat_z + (low - flat_z) * (t - 0.36) / 0.64
                row.append(on(u * panel_half(z, top), z, e)[0])
            out.append(row)
        for share in (0.50, -0.53) * 10 if OPEN[0] else (): # (eased, not drawn in: where the cloth's own turns met its quads the ink hatched it)
            out = [out[0]] + [[r[0]] + [r[j].lerp((r[j - 1] + r[j + 1] + up[j] + dn[j]) / 4, share) for j in range(1, cols - 1)] + [r[-1]]
                              for up, r, dn in zip(out, out[1:], out[2:])] + [out[-1]]
        return out
    C.layered(im, grid(0.0042 if OPEN[0] else 0.0034), grid(0.0006), m["own"], m["own"], closed=False)
    # its sides closed down to the cloth: over and under the bust it stands off it, and one looked through behind it
    for side in (-1, 1):
        def wall(off):
            out = []
            for i in range(61):
                z = high(1, 0) - 0.001 - (high(1, 0) - 0.001 - low - 0.001) * i / 60
                x = side * (panel_half(z, top) - 0.0016)
                a, b = on(x, z, 0.0022)[0], on.under(x, z, -0.0024)
                row = [a.lerp(b, k / 3) + Vector((side * off, 0.0, 0.0)) for k in range(4)]
                out.append(row if side > 0 else row[::-1])
            return out
        C.layered(im, wall(0.0006), wall(-0.0006), m["own"], m["own"], closed=False)
    wide = 0.0030 if tier < 1 else 0.0050
    for side in (-1, 1):
        zs = [high(1, 0) - (high(1, 0) - low) * i / 60 for i in range(61)]
        pts, ns = zip(*[on(side * (panel_half(z, top) - wide * 0.7), z, 0.0044) for z in zs])
        ribbon(im, list(pts), list(ns), wide, 0.0010, GOLD, seg=10)
    out = [P(im, "trunk", 40.0)]
    # the fastenings
    work = IM("hm.buttons")
    count = 6
    z0, z1 = (1.318 if not C.hood_up() else 1.252), low + 0.026
    if OPEN[0]:
        z0 = 1.296
    for i in range(count):
        z = z0 + (z1 - z0) * i / (count - 1)
        for side in (-1, 1):
            p, n = on(side * (panel_half(z, top) - (0.0165 if tier < 1 else 0.0185)), z, 0.0036)
            button(work, p, n, 0.0080)
    out.append(P(work, "trunk", 30.0))
    if tier >= 2:
        # (with the hood up its cowl lies over the top of the chest: the scroll smaller, below it)
        z_, k_ = (1.160, 1.06) if not C.hood_up() else (1.150, 0.80)
        if OPEN[0]:                                       # (its two heads either side of the V's foot)
            z_, k_ = TIP - 0.092, 0.66
        lines, leaves = lyre(z_, k_, 0.022)

        def flat(x, v, e):
            return on(x, v, 0.0034 + e)[0]
        HR.lay(im, lines + HR.mirrored(lines, [])[0], [], lambda x, z: on(x, z, 0.0044)[0], GOLD, radius=0.0042, taper=0.40)
        for x, v, way, size in leaves:
            leaf(im, flat, x, v, way, size, 0.0018)
            leaf(im, flat, -x, v, 180.0 - way, size, 0.0018)
        if tier >= 3:
            lozenge(im, flat, 0.0, z_ + 0.056 * k_, 0.0200, 0.0320, "hm.ruby")
        else:                                             # a spray of three leaves in its middle
            for way, size in ((90.0, 0.046), (128.0, 0.030), (52.0, 0.030)):
                leaf(im, flat, 0.0, z_ + 0.030 * k_, way, size * k_, 0.0018)
    if tier >= 3:
        row = IM("hm.front-lozenges")
        for z in (1.094, 1.040) if not OPEN[0] else (1.030,):
            flat = hm13.ruby_lozenge(dict(gold="hm.button", gem="hm.ruby"), 0.0150, 0.0220, "loz")
            row.merge(ct13.wrapped(flat, lambda x, zz, z=z: on(x, z + zz, 0.0036)))
        out.append(P(row, "trunk", 30.0))
    return out


# ------------------------------------------------------------------------------------------------ the collar

def collar(ctx, m, kind):
    """A high standing collar in Hellmade's own colour, open a little at the throat, its top and front edges in gold; from
    rare a ruby in its gold lozenge closes it."""
    head = Head(ctx)
    im = IM("hm.collar")
    n, tier = 56, m["tier"]
    suit = kind == "suit"
    wide_open = OPEN[0] or (suit and not C.hood_up())
    start = 7.0 if not wide_open else v_angle() - 1.0 if OPEN[0] else 40.0
    angles = [start + (360.0 - 2 * start) * j / (n - 1) for j in range(n)]
    tall_ = 0.041 if not C.hood_up() else 0.014
    if suit and not C.hood_up():
        tall_ = SUIT_TALL

    def spot(a, t, e):
        base = C.torso_at(C.neck_z(a) - 0.004, a, 0.0062 + e)[0]
        if wide_open:                                     # (open in front: from a point at either side up to its height, leaning out)
            rise = smoothstep(0.0, 34.0, min(a, 360.0 - a) - start) ** 0.8
            z_top = base.z + 0.0040 + (tall_ + (0.006 if OPEN[0] else 0.0) - 0.0040) * rise
            r = head.radius(base.z + tall_, a) + (0.0165 if OPEN[0] else 0.0125) + e
            ang = math.radians(a)
            return base.lerp(Vector((r * math.sin(ang), head.cy - r * math.cos(ang), z_top)), t if rise > 0.999 else t * max(rise, 0.10) ** 0.5)
        z_top = base.z + tall_ - 0.10 * tall_ * C.front(a, 2.0)
        r = head.radius(z_top, a) + 0.0105 + e
        ang = math.radians(a)
        return base.lerp(Vector((r * math.sin(ang), head.cy - r * math.cos(ang), z_top)), t)
    rows = 9
    C.layered(im, [[spot(a, i / (rows - 1), 0.0) for a in angles] for i in range(rows)],
              [[spot(a, i / (rows - 1), -0.0022) for a in angles] for i in range(rows)], m["own"], m["own"], closed=False)
    wide = 0.0030 if tier < 1 else 0.0046
    line = [spot(angles[0], t / 8 * 0.94, 0.0010) for t in range(8)] + [spot(a, 0.94, 0.0010) for a in angles] + [spot(angles[-1], (7 - t) / 8 * 0.94, 0.0010) for t in range(8)]
    normals = [Vector((p.x, p.y - head.cy, 0.0)).normalized() for p in line]
    ribbon(im, line, normals, wide, 0.0010, GOLD, seg=10)
    return [P(im, "neck", 40.0)]


def buckle(m):
    """The coat's belt closed by a gold plate, from rare with a ruby."""
    def onto(x, z):
        p, n = C.torso_at(0.988 + z, math.degrees(x / 0.115), 0.0080)
        return p, Vector((n.x, n.y, 0.0)).normalized()
    flat = IM("hm.buckle")
    K.slab(flat, [(0.026, 0.0), (0.019, 0.0165), (-0.019, 0.0165), (-0.026, 0.0), (-0.019, -0.0165), (0.019, -0.0165)], 0.0034, 0.0009, mat="hm.button", y=-0.0017)
    if m["tier"] >= 2:
        K.slab(flat, hm13.lozenge(0.0230, 0.0190), 0.0020, 0.0008, mat="hm.ruby", y=-0.0040)
    else:
        K.slab(flat, hm13.lozenge(0.0230, 0.0190), 0.0012, 0.0004, mat=m["own_deep"], y=-0.0036)
    return P(ct13.wrapped(flat, onto), "trunk", 30.0)


def throat_ruby(m, on):
    """Rare: the ruby at the collar's foot."""
    z = C.neck_z(0.0) - 0.013 if not C.hood_up() else 1.242          # (clear below the cowl's edge)
    if OPEN[0]:
        z = TIP - 0.014
    flat = hm13.ruby_lozenge(dict(gold="hm.button", gem="hm.ruby"), 0.0240, 0.0320, "hm.throat-ruby")
    return P(ct13.wrapped(flat, lambda x, zz: on(x, z + zz if z + zz < C.neck_z(0.0) - 0.001 else C.neck_z(0.0) - 0.001, 0.0050)), "trunk", 30.0)


# ------------------------------------------------------------------------------------------------ the cuffs

def cuffs(m, kind):
    """The wide turned-back cuffs in Hellmade's own colour, standing off toward the elbow, edged in gold; three buttons up the
    outside; filigree, rubies and flames by the ladder."""
    tier = m["tier"]
    s0, s1 = CUFF[kind]
    im = IM("hm.cuff")

    def stand(s):
        t = (s1 - s) / (s1 - s0)
        return 0.0052 + 0.0085 * smoothstep(0.0, 1.0, t)

    def ring(s, e, count=64):
        rule = C.sleeve_g(kind, min(s, C.SLEEVE_END[kind]))
        return arm(s, lambda a: rule(a) + stand(s) + e, count=count)[0]
    rows = 12
    ss = [s1 + (s0 - s1) * i / (rows - 1) for i in range(rows)]
    inner = [[p for p in ring(s, -0.0024)] for s in ss]
    C.layered(im, [ring(s, 0.0) for s in ss], inner, m["own"], m["own"])
    # the turn at the sleeve's end, in to the lining
    end_in = arm(s1 - 0.012, lambda a: C.sleeve_g(kind, C.SLEEVE_END[kind])(a) - 0.0030, count=64)[0]
    a, b = im.add(ring(s1, 0.0)), im.add(end_in)
    im.bridge(b, a, m["own"])
    wide = 0.0030 if tier < 1 else 0.0062
    for s, w in ((s0 + (wide * 1.05) / 0.46, wide), (s1 - 0.0040 / 0.46, 0.0026)):
        p, q = ring(s, 0.0010), ring(s, 0.0110)
        ns = [(y - x).normalized() for x, y in zip(p, q)]
        ribbon(im, p + p[:1], ns + ns[:1], w, 0.0010, GOLD, seg=10)
    out = [im]

    def on(u, v, e):
        """u round the arm (metres from its outside), v up from the cuff's lower edge."""
        s = s1 - v / 0.46
        r = ring(s, e, 72)
        mid = sum(r, Vector()) / 72
        rad = sum((p - mid).length for p in r) / 72
        f = (u / (2 * math.pi * rad) * 72) % 72
        k = int(f)
        return r[k].lerp(r[(k + 1) % 72], f - k)
    length = (s1 - s0) * 0.46
    if kind == "coat" or tier < 2:
        work = IM("hm.cuff-buttons")
        for i in range(3):
            v = length * (0.24 + 0.24 * i)
            p, q = on(0.0, v, 0.0004), on(0.0, v, 0.0104)
            button(work, p, (q - p).normalized(), 0.0064)
        out.append(work)
    if tier >= 2:
        lines = []
        for side in (-1, 1):
            one, _ = HR.s_scroll((side * 0.032, length * 0.47), 0.0150, 0.0100, 90.0 - side * 24.0, bow=0.30 * side)
            lines += one
        HR.lay(im, lines, [], lambda x, z: on(x, z, 0.0010), GOLD, radius=0.0038, taper=0.35, both_ends=True)
        for side in (-1, 1):
            for way, size in ((90.0 + side * 48.0, 0.0130), (270.0 + side * 48.0, 0.0130)):
                leaf(im, on, side * 0.032, length * 0.47, way, size, 0.0014)
    if tier >= 3:
        gems = im
        for u in ((-0.068, 0.0, 0.068) if kind != "coat" else (-0.062, 0.062)):
            lozenge(gems, on, u, length * 0.47, 0.0150, 0.0230, "hm.ruby")
    return [P(both(x), "arm", 35.0) for x in out]


# ------------------------------------------------------------------------------------------------ the gown

def fold_depth(z, top):
    """How deep the gown's folds are: none at the waist, deep at the hem."""
    return 0.0010 + 0.0270 * min(max((top - z) / (top - GOWN_HEM), 0.0), 1.0) ** 0.85


def fold(degrees):
    """A fold's shape round the gown, 0 in the valley to 1 on its ridge: round ridges, narrow valleys, not all alike."""
    a = degrees + 5.0 * math.sin(math.radians(degrees * 2.0 + 40.0)) + 3.0 * math.sin(math.radians(degrees * 5.0))
    return abs(math.cos(math.radians(a * FOLDS / 2.0))) ** 0.62


def gown_outer(top):
    """The surface the coat's and the garb's skirts hang on over the gown."""
    return C.skirt_surface(top, GOWN_HEM, GOWN_FLARE, legs=0.030)


def gown(m, kind, top):
    """The women's royal dress (Q244-Q246): its wide skirt from the waist to the ankles in deep folds, in Hellmade's own
    colour with a gold border at the hem, as one closed piece."""
    tier = m["tier"]
    under = C.HEMS[kind]
    at = gown_outer(top)
    im = IM("hm.gown")
    band = (0.0050, 0.0200) if tier < 1 else (0.0050, 0.0480)
    line = (0.0250, 0.0300) if tier < 1 else (0.0540, 0.0600)
    levels = [(top + (GOWN_HEM + band[1] + 0.016 - top) * i / 64, 0.0) for i in range(65)]
    for lo, hi in (line, band):
        levels += [(GOWN_HEM + hi + 0.0004, 0.0), (GOWN_HEM + hi, 0.0013), (GOWN_HEM + (lo + hi) / 2, 0.0013), (GOWN_HEM + lo, 0.0013), (GOWN_HEM + lo - 0.0004, 0.0)]
    levels = sorted([l for l in levels if not (l[1] == 0.0 and any(GOWN_HEM + lo - 0.0002 < l[0] < GOWN_HEM + hi + 0.0002 for lo, hi in (line, band)))], key=lambda l: -l[0])
    levels.append((GOWN_HEM, 0.0))
    cols = 300

    def lie(z, a):
        """Where the gown's cloth lies off the surface the coat's skirt hangs on: its ridges inside the coat's lining, below
        the coat's hem swelling out past it."""
        d = fold_depth(z, top)
        free = smoothstep(under + 0.015, min(under - 0.300, GOWN_HEM + 0.020), z) if under < 0.6 else smoothstep(under + 0.010, under - 0.250, z)
        return -(0.0078 + d) * (1 - free) - 0.30 * d * free + d * fold(a)

    def row(z, e):
        return [at(z, 360.0 * j / cols, e + lie(z, 360.0 * j / cols))[0] for j in range(cols)]
    o, i = [im.add(row(z, e)) for z, e in levels], [im.add(row(z, -0.0020)) for z, _ in levels]
    deep = [fold(360.0 * (j + 0.5) / cols) < 0.40 for j in range(cols)]
    for k in range(len(levels) - 1):
        v = (levels[k][0] + levels[k + 1][0]) / 2 - GOWN_HEM
        if band[0] < v < band[1] or line[0] < v < line[1]:
            im.bridge(o[k], o[k + 1], GOLD)
        else:
            im.bridge(o[k], o[k + 1], m["own"], mats=[m["own_deep"] if x else m["own"] for x in deep])
        im.bridge(i[k + 1], i[k], m["own_deep"])
    im.bridge(i[0], o[0], m["own"])
    im.bridge(o[-1], i[-1], m["own"])

    def on(u, v, e):
        z = GOWN_HEM + v
        return at(z, u, e + 0.0006 + lie(z, u))[0]
    hem_work(im, m, on, [360.0 / 26 * k for k in range(26)], 1.0 / 0.0046, band[1] + 0.016)
    return [P(im, "robe", 50.0)]


def hem_work(im, m, on, angles, per_metre, v0, k_=1.0):
    """The embroidery above a hem's gold border: epic a row of lozenges with rubies, legendary flames with glowing hearts
    between them. on(angle, v, e) -> a point; per_metre: degrees to a metre along the hem."""
    tier = m["tier"]
    if tier < 3:
        return
    for k, a in enumerate(angles):
        def at(u, v, e, a=a):
            return on(a + u * per_metre, v, e)
        if tier >= 4 and k % 2:
            flame(im, at, 0.0, v0, 0.0320 * k_, 0.0660 * k_, m["glow"])
        else:
            lozenge(im, at, 0.0, v0 + 0.0200 * k_, 0.0220 * k_, 0.0350 * k_, "hm.ruby")


def shoes(m):
    """The soft shoes' gold edge round the ankle."""
    im = IM("hm.shoe-edge")
    a, b = (G.leg(0.1035, g, count=48)[0] for g in (0.0086, 0.0186))
    ns = [(q - p).normalized() for p, q in zip(a, b)]
    ribbon(im, a + a[:1], ns + ns[:1], 0.0048, 0.0010, GOLD, seg=10)
    return P(both(im), "leg", 30.0)


# ------------------------------------------------------------------------------------------------ the look

def build(kind, tier, ctx):
    m = C.materials(kind, tier, MAKER)
    part = m["weave_part"]
    m["glow"] = part.m("rune")
    m["boot"] = "hm.boot"
    m["own"], m["own_deep"] = ("hm.court", "hm.court-deep") if tier >= 2 else ("hm.court-black", "hm.court-black-deep")
    C.LT.CLEAR[0] = C.LT.Clearance(ctx)
    C.TORSO_AT[0] = None
    woman = C.is_woman(ctx)
    gowned = woman and kind != "robe"
    OPEN[0] = woman and not C.hood_up()
    suit = kind == "robe" and not woman
    top, hem = C.WAIST[kind], C.HEMS[kind]
    broad = tier >= 1
    band = (0.0050, 0.0180) if not broad else (0.0050, 0.0450)
    look = dict(buckle="hm.button", boot_strap="hm.boot", skirt=False, boot_cuff=m["own"], hem_band=band,
                hem_stripes=lambda kind_: [((0.0230, 0.0280) if not broad else (0.0510, 0.0570)) + (m["trim"], 0.0014)])
    if gowned:
        look["skirt_at"] = gown_outer(top)

    def skirt_extra(im, _, kind_, name, at, a0, a1, off, top_, hem_):
        def on(a, v, e):
            return C.on_surface(at, hem_ + v, a, C.panel_e(hem_ + v, off, top_) + e)[0]
        z = hem_ + 0.070
        p = at(z, (a0 + a1) / 2, 0.0)
        per = math.degrees(1.0 / max(Vector((p[0].x - p[1].x, p[0].y - p[1].y)).length, 0.05))
        size = 0.58 if kind == "garb" else 1.0            # (the garb's hem is near its sash)
        edge = (0.030 if name != "side" or (kind != "coat" and not suit) else 0.036) * per * (0.7 if kind == "garb" else 1.0)
        n = max(1, round((a1 - a0 - 2 * edge) / (0.060 * size * per)) + 1)
        n += (n + 1) % 2                                  # (an odd count: a lozenge at either end)
        hem_work(im, m, on, [a0 + edge + (a1 - a0 - 2 * edge) * k / max(n - 1, 1) for k in range(n)], per, band[1] + (0.017 if kind != "garb" else 0.015), size)
        if kind == "robe" and name == "front":            # the panel's gold edges
            wide = 0.0030 if not broad else 0.0058
            for side in (-1, 1):
                zs = [top_ - 0.004 + (hem_ + band[1] - top_ + 0.004) * i / 60 for i in range(61)]
                pts = [C.on_surface(at, zz, side * (a1 - 2.2), C.panel_e(zz, off, top_) + 0.0010) for zz in zs]
                ribbon(im, [q for q, _ in pts], [nn for _, nn in pts], wide, 0.0010, GOLD, seg=10)
    look["skirt_extra"] = skirt_extra

    # the legs: under the robe and the gown as the frame's robe (the gown's in its own colour), else trousers and boots
    if OPEN[0]:                                           # (the body's own shirt out of the neckline: the skin is under it)
        ctx.setdefault("hidden", set()).add("top")
    mine = dict(ctx)

    def copy_of(source, keep, grow, mat, name, rig):
        if OPEN[0] and name in ("lining-top", "lining-trunk", "lining-end-torso"):
            def keep(i, p, all_=keep):
                q = G.modelled(p)
                return all_(i, p) and not (q.y < 0.02 and q.z > TIP - 0.010 and abs(q.x) < v_x(q.z + 0.010) + 0.006)
        if name.startswith("soft-"):
            mat = "hm.boot"
        elif gowned and ("shorts" in name or "leg" in name):
            mat = m["own"]
        return ctx["copy_of"](source, keep, grow, mat, name, rig)
    mine["copy_of"] = copy_of
    if gowned or (kind == "robe" and not suit):
        out = C.legwear(mine, m, "robe", look) + [shoes(m)]
        if gowned:
            out += gown(m, kind, top)
    else:
        out = C.legwear(ctx, m, "coat" if suit else kind, look)
        edge = IM("hm.boot-edge")
        for z, w in ((C.LT.BOOT_TOP - 0.030, 0.0026), (C.LT.BOOT_TOP - 0.004, 0.0040)):
            a, b = (G.leg(z, g, count=48, lift=C.LT.boot_lift)[0] for g in (0.0146, 0.0246))
            ns = [(q - p).normalized() for p, q in zip(a, b)]
            ribbon(edge, a + a[:1], ns + ns[:1], w, 0.0010, GOLD, seg=10)
        out.append(P(both(edge), "leg", 30.0))
    gold = dict(m, trim=GOLD, braid=False)
    arms = "coat" if suit else kind                       # (the suit's sleeves and cuffs as the coat's, narrow)
    easy = C.sleeve_g
    if suit:
        C.sleeve_g = squared(easy)
    try:
        made = [torso_open(m, kind, top - 0.009) if OPEN[0] else C.torso(dict(m, trim=m["own"], braid=False), kind, top - 0.009, look),
                C.sleeves(dict(m, trim=m["weave"], braid=False), arms, look)]
    finally:
        C.sleeve_g = easy
    if suit:
        parts, at = C.skirt_parts(gold, kind, top, hem, 0.42, look, front_span=22.0, opening=frock_opening)
        for p in parts:                                   # (the halves run on under the back panel: a deep bend shows them inside the coat)
            if p["im"].name.endswith("skirt-side"):
                im, cy = p["im"], body.TORSO(C.HIP)[3]
                for k, f in enumerate(im.f):
                    c = sum((im.v[i] for i in f), Vector()) / len(f)
                    if im.m[k] == m["weave"] and math.degrees(math.atan2(abs(c.x), -(c.y - cy))) > 161.0:
                        im.m[k] = m["lining"]
        made += parts + C.sash(m, look, at, top, 0.962, 0.992, 0.0034, knot=-38.0, ends=(0.150, 0.120))
    elif kind == "robe":
        parts, at = C.skirt_parts(gold, kind, top, hem, 0.55, look, front_span=PANEL)
        for p in parts:                                   # the panel runs on down the skirt in Hellmade's own colour
            if p["im"].name.endswith("skirt-front"):
                p["im"].m = [m["own"] if x == m["weave"] else x for x in p["im"].m]
            elif p["im"].name.endswith("skirt-side"):      # (the halves run on under the panel: a raised thigh shows them there)
                im, cy = p["im"], body.TORSO(C.HIP)[3]
                for k, f in enumerate(im.f):
                    c = sum((im.v[i] for i in f), Vector()) / len(f)
                    if im.m[k] == m["weave"] and math.degrees(math.atan2(abs(c.x), -(c.y - cy))) < PANEL - 1.5:
                        im.m[k] = m["own"]
        made += parts + C.sash(m, look, at, top, 0.962, 0.992, 0.0034, knot=-38.0, ends=(0.150, 0.120))
    elif kind == "coat":
        parts, at = C.skirt_parts(gold, kind, top, hem, 0.24, look, front_span=22.0, opening=C.coat_opening)
        made += parts + [C.belt(dict(m, strap=m["own"]), look, 0.972, 1.004)]
    else:
        parts, at = C.skirt_parts(gold, kind, top, hem, 0.10, look, front_span=22.0)
        made += parts + C.sash(m, look, at, top, 0.925, 0.995, 0.0036, knot=-44.0, ends=(0.150, 0.118), wide=True)
    out += made
    if kind == "coat":
        out.append(buckle(m))
    on = front_at()
    out += (suit_front(ctx, m, on) if suit else front_panel(m, kind, on)) + cuffs(m, arms) + collar(ctx, m, "suit" if suit else kind)
    if OPEN[0]:
        out.append(neckline_edge(m, on))
    if tier >= 2 and not suit:
        out.append(throat_ruby(m, on))
    back = IM("hm.back-buttons")                          # two buttons at the back of the waist, as on a court coat
    for side in (-1, 1):
        z = {"robe": 1.010, "coat": 1.020, "garb": 1.012}[kind]
        p, n = C.torso_at(z, 180.0 + side * 24.0, 0.0004)
        button(back, p, n, 0.0084)
    out.append(P(back, "trunk", 30.0))
    if C.hood_up():
        out += C.hood_up_parts(ctx, m, look)
    else:
        out.append(C.hood_down(m, look))
    return out


TYPES = {k: (lambda ctx, tier, k=k: build(k, tier, ctx)) for k in ("robe", "coat", "garb")}


def outfit(kind, tier, ctx):
    out = []
    for one in kind.split("+"):
        out += TYPES[one](ctx, tier)
    return out
