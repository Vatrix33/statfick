# Hellmade's royal finish (Q131, Q132; 2026-12-13): gold filigree scrollwork laid on the plates, spreading with the
# rarity (uncommon the breastplate; rare the pauldrons' cops and the back; epic the elbows, the knees and below the
# chest's line; legendary the greaves and the vambraces), broad gold borders (the plates' trim bands widened, from
# uncommon), and the royal cape (every rarity: black below rare, crimson from rare; gold-edged from uncommon; a border
# of gold flame tongues above the hem from rare, rubies between them from epic, gold flames with glowing hearts on them
# at legendary; held by round clasps on the chest, rubies in them from rare).
import math

from mathutils import Vector

import body
import ct13
import fitkit as G
import forge as F
import itemkit as K
import rt13
from arm13 import P
from fitkit import L, arm, both, leg
from itemkit import IM, MOVE, ROT, smoothstep

K.material("hm.cape-black", "#2b2328", "#120c10")
K.material("hm.cape", "#931f3b", "#4f0c20")
K.material("hm.cape-in", "#5c1226", "#2c0611")
K.material("hm.cape-black-in", "#1e181c", "#0b0709")

FILIGREE_R = 0.0055     # the strokes are bold: the ink lines are ~2 mm each side, so a fine wire draws only as ink
BEAD_R = 0.0055


# ------------------------------------------------------------------------------------------------ the scrolls, flat

def bezier(a, c, b, n):
    out = []
    for i in range(n + 1):
        t = i / n
        out.append(((1 - t) ** 2 * a[0] + 2 * (1 - t) * t * c[0] + t * t * b[0], (1 - t) ** 2 * a[1] + 2 * (1 - t) * t * c[1] + t * t * b[1]))
    return out


def curl(p, d, side, r, turns=1.0, n=30):
    """A scroll leaving p along the direction d, bending toward `side` (+1 left of d, -1 right) and winding in to a
    curl of radius r."""
    dl = math.hypot(*d)
    d = (d[0] / dl, d[1] / dl)
    nrm = (-d[1] * side, d[0] * side)
    c = (p[0] + d[0] * r * 0.55 + nrm[0] * r, p[1] + d[1] * r * 0.55 + nrm[1] * r)
    a0 = math.atan2(p[1] - c[1], p[0] - c[0])
    r0 = math.hypot(p[0] - c[0], p[1] - c[1])
    # wind the way that leaves p along d
    way = 1.0 if (-math.sin(a0) * d[0] + math.cos(a0) * d[1]) >= 0 else -1.0
    out = []
    for i in range(n + 1):
        t = i / n
        a = a0 + way * 2 * math.pi * turns * t
        rr = r0 * (1 - 0.62 * t)
        out.append((c[0] + rr * math.cos(a), c[1] + rr * math.sin(a)))
    return out


def vine(a, b, bulge, branches, r, side0=1, end_curl=True, leaves=True):
    """A stem from a to b bowed by `bulge` (a share of its length, to its left), with `branches` scrolls leaving it on
    alternate sides and a curl at its end. Returns (lines, beads)."""
    mid = ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2)
    dx, dz = b[0] - a[0], b[1] - a[1]
    ln = math.hypot(dx, dz)
    c = (mid[0] - dz * bulge, mid[1] + dx * bulge)
    stem = bezier(a, c, b, 40)
    lines, beads = [stem], []
    side = side0
    for i in range(branches):
        t = (i + 0.6) / (branches + 0.4)
        k = int(t * 40)
        p, q = stem[k], stem[min(k + 1, 40)]
        d = (q[0] - p[0], q[1] - p[1])
        # the branch leaves at an angle toward its side
        nrm = (-d[1] * side, d[0] * side)
        dd = (d[0] * 0.55 + nrm[0] * 0.85, d[1] * 0.55 + nrm[1] * 0.85)
        lines.append(curl(p, dd, -side, r * (0.85 + 0.3 * (1 - t)), turns=0.95))
        if leaves:
            beads.append(((p[0] + nrm[0] / math.hypot(*nrm) * r * 0.25 - d[0] / math.hypot(*d) * r * 0.9),
                          (p[1] + nrm[1] / math.hypot(*nrm) * r * 0.25 - d[1] / math.hypot(*d) * r * 0.9)))
        side = -side
    if end_curl:
        # the stem runs on into its end curl as one stroke
        p, q = stem[-2], stem[-1]
        lines[0] = stem + curl(q, (q[0] - p[0], q[1] - p[1]), side, r * 1.15, turns=1.15)[1:]
    return lines, beads


def rosette(c, r, n=4, turn=0.0):
    """n scrolls round a centre, each leaving it outward and curling back; a bead at the middle."""
    lines = []
    for i in range(n):
        a = turn + 2 * math.pi * i / n
        p = (c[0] + math.cos(a) * r * 0.18, c[1] + math.sin(a) * r * 0.18)
        lines.append(curl(p, (math.cos(a), math.sin(a)), 1, r * 0.42, turns=0.85, n=26))
    return lines, [c]


def mirrored(lines, beads):
    return [[(-x, z) for x, z in line] for line in lines], [(-x, z) for x, z in beads]


def dense(line, step=0.0018):
    out = [line[0]]
    for p in line[1:]:
        q = out[-1]
        d = math.hypot(p[0] - q[0], p[1] - q[1])
        k = max(1, int(d / step))
        for j in range(1, k + 1):
            out.append((q[0] + (p[0] - q[0]) * j / k, q[1] + (p[1] - q[1]) * j / k))
    return out


def _normal(onto, x, z, h=0.004):
    """The surface's normal at (x, z) of a chart (either way round; it only orients a stroke's flattening)."""
    a, b, c, d = onto(x + h, z), onto(x - h, z), onto(x, z + h), onto(x, z - h)
    if None in (a, b, c, d):
        return None
    n = (a - b).cross(c - d)
    return n.normalized() if n.length > 1e-9 else None


def s_scroll(c, half_len, r, angle, bow=0.25):
    """An S: a short stem through c at `angle` (degrees, from +x) bowed once, curling one way at its start and the
    other at its end, as one stroke."""
    a = math.radians(angle)
    d = (math.cos(a), math.sin(a))
    p0 = (c[0] - d[0] * half_len, c[1] - d[1] * half_len)
    p1 = (c[0] + d[0] * half_len, c[1] + d[1] * half_len)
    mid = (c[0] - d[1] * half_len * bow, c[1] + d[0] * half_len * bow)
    stem = bezier(p0, mid, p1, 24)
    head = curl(p1, (stem[-1][0] - stem[-2][0], stem[-1][1] - stem[-2][1]), 1, r, turns=0.95)
    tail = curl(p0, (stem[0][0] - stem[1][0], stem[0][1] - stem[1][1]), 1, r, turns=0.95)
    return [list(reversed(tail))[:-1] + stem + head[1:]], []


def lay(im, lines, beads, onto, mat, radius=FILIGREE_R, scale=1.0, dense_step=0.0018, taper=0.55, both_ends=False):
    """The scrolls laid on a surface: onto(x, z) -> a point on it (built coordinates), x and z in metres on it. Each
    stroke is a flattened rod lying on the surface, swelling at its root and drawn thin toward its tip."""
    for line in lines:
        if len(line) < 2:
            continue
        flat2 = dense([(x, z) for x, z in line], dense_step / max(scale, 1e-6))
        n = max(len(flat2) - 1, 1)
        pts = [(onto(x * scale, z * scale), i) for i, (x, z) in enumerate(flat2)]
        pts = [(p, i) for p, i in pts if p is not None]
        if len(pts) < 2:
            continue
        mx, mz = flat2[len(flat2) // 2]
        ref = _normal(onto, mx * scale, mz * scale) or Vector((0.0, 1.0, 0.0))
        share = (lambda i: abs(2 * i / n - 1)) if both_ends else (lambda i: i / n)
        K.tube(im, [p for p, _ in pts], [radius * (1 - taper * share(i)) for _, i in pts], seg=6, mat=mat,
               reference=tuple(ref), flat=0.45, caps=True)
    for x, z in beads:
        p = onto(x * scale, z * scale)
        if p is not None:
            K.bead(im, p, BEAD_R, mat, seg=8)


# ------------------------------------------------------------------------------------------------ the surfaces

_breast = {}


def _front_row(z, e, behind=False):
    key = (round(z, 4), round(e, 5), behind)
    row = _breast.get(key)
    if row is None:
        pts, c = ct13.breast_ring(z, e)
        side = [p for p in pts if (p.y > c.y) == behind]
        row = _breast[key] = sorted(side, key=lambda p: p.x)
    return row


def on_plate(x, z, e=0.0030, behind=False):
    """A point on the breastplate (or the back plate) x across (from behind the figure's right is +x) and z up."""
    if behind:
        x = -x
    row = _front_row(z, e, behind)
    for a, b in zip(row, row[1:]):
        if a.x <= x <= b.x:
            s = (x - a.x) / (b.x - a.x) if b.x > a.x else 0.0
            return a.lerp(b, s)
    return None


def on_limb(kind, s0, s1, d0, d1, g_rule, lift=None):
    """A chart on a limb's plate: x across (metres round the limb, from the angle d0 toward d1), z along it (metres
    from share s0 toward s1). kind 'arm' (share along the arm) or 'leg' (height)."""
    def onto(x, z, extra=0.0):
        span = abs(s1 - s0)
        t = min(max(z / (span * (0.62 if kind == "arm" else 1.0)), 0.0), 1.0)
        s = s0 + (s1 - s0) * t
        rx = (body.ARM_RADII(s)[0] if kind == "arm" else body.LEG_RADII(s)[0]) + 0.010
        d = d0 + math.degrees(x / rx) * (1 if d1 >= d0 else -1)
        g = g_rule(t, d) + extra
        if kind == "arm":
            pts, _ = arm(s, g, arc=(d, d), count=1, lift=(lambda dd: lift(t, dd)) if lift else None)
        else:
            pts, _ = leg(s, g, arc=(d, d), count=1, lift=(lambda dd: lift(t, dd)) if lift else None)
        return pts[0]
    return onto


# ------------------------------------------------------------------------------------------------ the gilding

def breast_filigree(m, tier):
    """The breastplate's scrolls (from uncommon): a lyre of two S-scrolls under the gorget, from beside its middle out
    and down over the upper chest, a gold bead between their heads. (The back plate has none: the cape covers it at
    every rarity.)"""
    im = IM("hm.breast-filigree")

    def onto(x, z):
        return on_plate(x, z, 0.0010)
    lines, beads = s_scroll((0.050, 1.234), 0.032, 0.017, -32.0, bow=0.30)
    beads = [(0.0, 1.258)]
    ml, mb = mirrored(lines, [])
    lay(im, lines + ml, beads + mb, onto, m["gold"])
    return [P(im, "trunk", 30.0)]


def cop_filigree(im, lay_matrix, radius, tall, m, tier):
    """The pauldron's cop: a rosette on its outer face and two vines from it, round toward the front and up toward the
    crown (away from the horn's foot behind it)."""
    def onto(x, z):
        # x round the cop (metres along its equator), z up from the rim toward the crown (metres along a meridian)
        a = math.radians(84.0) - z / ((radius + tall) / 2)
        f = math.radians(-35.0) - x / radius
        if a < math.radians(12.0):
            return None
        return lay_matrix @ Vector(((radius + 0.0016) * math.sin(a) * math.cos(f), (radius + 0.0016) * math.sin(a) * math.sin(f),
                                    (tall + 0.0016) * math.cos(a)))
    lines, beads = rosette((0.0, 0.052), 0.056, n=4, turn=math.pi / 4)
    if tier >= 3:
        v1, b1 = vine((0.028, 0.050), (0.096, 0.040), 0.18, 1, 0.0190, side0=1)
        lines, beads = lines + v1, beads + b1
    lay(im, lines, beads, onto, m["gold"])


def couter_filigree(m, tier):
    im = IM("hm.couter-filigree")

    def g(t, d):
        back = max(0.0, math.sin(math.radians(d)))
        return 0.0085 + (0.0035 + 0.0130 * back ** 1.5) * math.sin(math.pi * t) ** 0.9 + 0.0022

    def lift(t, d):
        return (1 - 2 * t) * 0.020 * max(0.0, math.sin(math.radians(d))) ** 1.5
    onto = on_limb("arm", 0.474, 0.580, 20.0, 160.0, g, lift)
    lines, beads = s_scroll((0.034, 0.033), 0.016, 0.013, 60.0)
    lay(im, lines, beads, onto, m["gold"], radius=0.0042, both_ends=True)
    return [P(both(im), "arm", 30.0)]


def poleyn_filigree(m, tier):
    im = IM("hm.poleyn-filigree")

    def g(t, d):
        ahead = max(0.0, -math.sin(math.radians(d)))
        return 0.0085 + (0.0035 + 0.0150 * ahead ** 1.5) * math.sin(math.pi * t) ** 0.9 + 0.0022

    def lift(t, d):
        return (1 - 2 * t) * 0.026 * max(0.0, -math.sin(math.radians(d))) ** 1.5
    onto = on_limb("leg", 0.532, 0.462, -150.0, -30.0, g, lift)
    lines, beads = s_scroll((0.066, 0.035), 0.018, 0.014, 75.0)
    lay(im, lines, beads, onto, m["gold"], radius=0.0045, both_ends=True)
    return [P(both(im), "leg", 30.0)]


def greave_filigree(m, tier):
    """Legendary: a vine down each shin's front."""
    im = IM("hm.greave-filigree")

    def g(t, d):
        return 0.0074 + 0.0040 * smoothstep(0.80, 1.0, t) + 0.0024
    onto = on_limb("leg", 0.440, 0.140, -125.0, -55.0, g)
    lines, beads = vine((0.030, 0.010), (0.030, 0.230), 0.06, 2, 0.0200, side0=1)
    lay(im, lines, beads, onto, m["gold"], radius=0.0048)
    return [P(both(im), "bone:shin.{s}", 30.0)]


def vambrace_filigree(m, tier):
    """Legendary: a vine along each forearm's outer face."""
    im = IM("hm.vambrace-filigree")

    def g(t, d):
        return 0.0068 + 0.0075 * smoothstep(0.62, 1.0, t) + 0.0024
    onto = on_limb("arm", 0.600, 0.880, -40.0, 50.0, g)
    lines, beads = vine((0.030, 0.006), (0.030, 0.140), -0.06, 1, 0.0170, side0=1)
    lay(im, lines, beads, onto, m["gold"], radius=0.0042)
    return [P(both(im), "bone:forearm.{s}", 30.0)]


def gilding(m, tier, kind):
    """The filigree per rarity and armour kind (the breastplate's and greaves' only on the full plate)."""
    out = []
    if tier < 1:
        return out
    if kind == "full-plate":
        out += breast_filigree(m, tier)
        if tier >= 4:
            out += greave_filigree(m, tier)
            out += vambrace_filigree(m, tier)
    if tier >= 3 and kind in ("full-plate", "splint-mail"):
        out += couter_filigree(m, tier)
        out += poleyn_filigree(m, tier)
    return out


class broad_borders:
    """Within it, the plates' trim bands are drawn BROAD times as wide (from uncommon, where they're gold)."""
    BROAD = 1.65

    def __init__(self, on):
        self.on = on

    def __enter__(self):
        if self.on:
            self.saved = (G.plate, rt13.plate)
            inner = G.plate

            def plate(im, ring, rows, mat, trim=None, ends=(), thick=0.0036, closed=True, wide=0.10, proud=0.0022):
                if ends and trim and trim != mat:
                    wide = min(wide * self.BROAD, 0.45)
                return inner(im, ring, rows, mat, trim, ends, thick, closed, wide, proud)
            import hm13
            self.saved_hm = hm13.plate
            G.plate = plate
            rt13.plate = plate
            hm13.plate = plate
        return self

    def __exit__(self, *exc):
        if self.on:
            import hm13
            G.plate, rt13.plate = self.saved
            hm13.plate = self.saved_hm
        return False


# ------------------------------------------------------------------------------------------------ the cape

CAPE_TOP = ct13.CAPE_TOP


def cape(m, tier, hem=0.360, rows=54, cols=81, clasp_z=1.286, clasp_deg=30.0, clasp_g=0.0235, over=None):
    """The royal cape from the upper back to the calves (Q131), gathered at the top and falling in deepening folds,
    sweeping back; `over(theta, z)` a radius it must stand outside (the skirt's, plus room). Black below rare, crimson
    from rare (Q125, Q132). From uncommon its broad borders are gold (a band along the top, down both sides and round
    the hem); from rare gold flames rise from the hem band (a ruby at each flame's foot from epic, their hearts
    alight at legendary)."""
    out = []
    cloth = "hm.cape" if tier >= 2 else "hm.cape-black"
    gold = m["gold"]
    im = IM("hm.cape")
    side_band, top_band, hem_band = 0.060, 0.028, 0.034

    def half(z):
        return 58.0 + 10.0 * smoothstep(CAPE_TOP, 1.10, z) + 8.0 * smoothstep(1.10, hem, z)

    def fold(u, z):
        below = smoothstep(CAPE_TOP, hem, z)
        w = 0.5 + 0.5 * math.cos(2 * math.pi * 4.0 * (u - 0.5))      # a crest at each edge, so the borders face out
        w2 = 0.5 + 0.5 * math.cos(2 * math.pi * 7.0 * (u - 0.5) + 0.9)
        return (0.006 + 0.040 * below ** 0.9) * (0.75 * w + 0.25 * w2)

    step = 360.0 / G.COUNT
    cache = {}

    def at_k(k, z, extra):
        # the hang at the body's column k (cape_at and the clearances are column-wise: read at whole columns and
        # interpolated between them, or the cloth steps from column to column)
        key = (k, round(z, 5), round(extra, 5))
        got = cache.get(key)
        if got is None:
            q = ct13.cape_at(k * step, z, hem, extra)
            c = body.TORSO(min(max(max(z, 0.905), 0.78), 1.36))[3]
            d = Vector((q.x, q.y - c, 0.0))
            r = d.length
            if over is not None:
                # what it must clear here, and below (it flares out toward a ledge below gradually, not at it)
                # (and below a ledge it falls back in slowly)
                needs = [over(k * step, z)]
                for i in range(1, 13):
                    dz = 0.02 * i
                    below, above = over(k * step, z - dz), over(k * step, z + dz)
                    needs += [None if below is None else below - 0.55 * dz, None if above is None else above - 0.30 * dz]
                needs = [n for n in needs if n is not None]
                if needs and max(needs) + extra > r:
                    r = max(needs) + extra
            got = cache[key] = (d.normalized(), r)
        return got

    def surf(u, z, extra=0.0):
        theta = 180.0 + (u - 0.5) * 2 * half(z)
        k0 = math.floor(theta / step)
        f = theta / step - k0
        d0, r0 = at_k(k0, z, extra)
        d1, r1 = at_k(k0 + 1, z, extra)
        d = d0.lerp(d1, f).normalized()
        r = r0 + (r1 - r0) * f + fold(u, z)
        c = body.TORSO(min(max(max(z, 0.905), 0.78), 1.36))[3]
        q = Vector((0.0, c, z)) + d * r
        if z < 0.92:
            q = G.clear_legs(q, 0.044)
        return q
    us = [0.0, side_band] + [side_band + (1 - 2 * side_band) * j / (cols - 1) for j in range(1, cols - 1)] + [1 - side_band, 1.0]
    zs = [CAPE_TOP, CAPE_TOP - top_band]
    z0, z1 = CAPE_TOP - top_band, hem + hem_band
    zs += [z0 + (z1 - z0) * i / (rows - 1) for i in range(1, rows - 1)] + [z1, hem]
    grid = [[L(surf(u, z)) for u in us] for z in zs]
    made = [im.add(r) for r in grid]
    last_row, last_col = len(made) - 2, len(us) - 2
    for i, (a, b) in enumerate(zip(made, made[1:])):
        if tier >= 1:
            mats = [gold if (i in (0, last_row) or j in (0, last_col)) else cloth for j in range(len(us) - 1)]
        else:
            mats = None
        im.bridge(a, b, cloth, closed=False, mats=mats)
    out.append(P(im, "cape", 40.0))
    if tier >= 2:
        import hm13
        n, width = 9, 0.60
        tall = 0.095 if tier >= 4 else 0.070
        base = hem + hem_band - 0.004

        def on_cape(x, z):
            u = min(max(0.5 + x / width, 0.0), 1.0)
            p, q = L(surf(u, base + z, 0.0030)), L(surf(u, base + z, 0.0130))
            return p, (q - p).normalized()

        def x_of(frac):
            return (side_band + (1 - 2 * side_band) * frac - 0.5) * width
        # a row of standing flames on the hem band, tall and short in turn, overlapping at their feet
        count = 11
        span = x_of(1.0) - x_of(0.0)
        pitch = span / count
        flames = IM("hm.cape-flames")
        F.plate_xz(flames, [(x_of(0.0), 0.0), (x_of(1.0), 0.0), (x_of(1.0), 0.010), (x_of(0.0), 0.010)], 0.0018, 0.0005, gold,
                   y=-0.0009)
        for i in range(count):
            cx = x_of(0.0) + pitch * (i + 0.5)
            big = i % 2 == 0
            hgt = (tall if big else tall * 0.62)
            wide = pitch * (1.30 if big else 1.05)
            F.plate_xz(flames, hm13.flame_outline(hgt, wide), 0.0018 if big else 0.0016, 0.0005, gold, at=(cx, 0.004),
                       y=-0.0009 if big else -0.0008)
        out.append(P(ct13.wrapped(flames, on_cape), "cape", 40.0))
        for i in range(0, count, 2):
            cx = x_of(0.0) + pitch * (i + 0.5)
            if tier >= 3:
                piece = hm13.ruby_lozenge(m, 0.0130, 0.0180, f"hm.cape-lozenge-{i}")

                def at(px, pz, cx=cx):
                    return on_cape(cx + px, 0.020 + pz)
                out.append(P(ct13.wrapped(piece, at), "cape", 40.0))
            if tier >= 4:
                heart = IM(f"hm.cape-heart-{i}")
                F.plate_xz(heart, hm13.flame_outline(tall * 0.44, pitch * 0.50), 0.0012, 0.0003, m["glow"], y=-0.0024)

                def at(px, pz, cx=cx):
                    return on_cape(cx + px, tall * 0.36 + pz)
                out.append(P(ct13.wrapped(heart, at), "cape", 40.0))
    out += clasps(m, tier, clasp_z, clasp_deg, clasp_g)
    return out


def clasps(m, tier, z, degrees, g):
    """The cape's clasps on the chest below the gorget: round bosses (steel at common, gold from uncommon) with a
    rolled rim, a ruby set in each from rare."""
    im = IM("hm.clasp")
    mat = m["steel"] if tier < 1 else m["gold"]
    for side in (1, -1):
        lay_m = G.chest(z, g, degrees=side * degrees, out=0.0) @ ROT("X", 90)
        K.lathe(im, [(0.0, 0.0050), (0.0120, 0.0044), (0.0170, 0.0026), (0.0180, 0.0), (0.0, 0.0)], seg=24, mat=mat, axis_matrix=lay_m)
        K.torus(im, 0.0176, 0.0016, mat, seg=28, around=8, matrix=lay_m)
        if tier >= 2:
            K.gem(im, lay_m @ Vector((0.0, 0.0, 0.0044)), 0.0085, facets=10, mat=m["gem"], back=False, axis_matrix=lay_m)
    return [P(im, "trunk", 30.0)]
