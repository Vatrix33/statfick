# hfsh13.py: Hearthforge's shields (GM3 step 13, the manager's scratch; the user's Q118, 2026-12-13: arched, fluted
# metal). All-metal faces, a master's showpiece: the kite's and the tower's tops arched like the forge's mouth in
# Hearthforge's mark; flutes radiating from a big round copper boss that holds the ember stone, the field under the arch
# left plain; the buckler a deep dish fluted in a swirl round its boss. One shape, more finish (Q118 with Q116's ladder):
# a steel rim at common, copper from uncommon; the mark (the forge arch with its flame) under the arch from rare; copper
# tongues of flame rising from the foot from epic; at legendary the flames and a line inside the rim burning, embers
# glowing over the flames. Built in the shield socket's frame as sh13's (its Bow, slab and band helpers).
import math

from mathutils import Vector

import forge as F
import hf13
import itemkit as K
import sh13
from dwsh13 import dense, inset
from itemkit import IM, ROT
from sh13 import Bow, band_bowed, grip_back, laid, slab_bowed

MAKER = "hearthforge"


def materials(tier):
    m = sh13.materials(tier, MAKER)
    m["wooden"] = False                      # every Hearthforge face is metal
    rim = F.Part(f"hfrim{tier}", MAKER, sh13.METAL_LADDER[tier], tier)
    m["copper"] = m["gold"]
    m["rim"] = m["steel"] if tier == 0 else m["copper"]
    m["ember"] = m["gem"]
    m["soot"] = rim.m("dark")
    m["burn"] = rim.m("rune")
    m["flame"] = m["burn"] if tier >= 4 else m["copper"]
    return m


def arch(cu, cv, r, n=28):
    """A round arch over (cu, cv) from the left side to the right (v down)."""
    return [(cu - r * math.cos(math.pi * k / n), cv - r * math.sin(math.pi * k / n)) for k in range(n + 1)]


def ray_hit(outline, origin, direction):
    """How far along a ray from `origin` it leaves a closed outline."""
    ox, oy = origin
    dx, dy = direction
    best = None
    for i in range(len(outline)):
        (ax, ay), (bx, by) = outline[i], outline[(i + 1) % len(outline)]
        ex, ey = bx - ax, by - ay
        den = dx * ey - dy * ex
        if abs(den) < 1e-12:
            continue
        t = ((ax - ox) * ey - (ay - oy) * ex) / den
        s = ((ax - ox) * dy - (ay - oy) * dx) / den
        if t > 0 and 0 <= s <= 1 and (best is None or t < best):
            best = t
    return best or 0.0


def flutes(im, m, bow, outline, centre, start, gap, field=32.0, count=18, lift=0.0, radius=0.0064):
    """Raised flutes from the boss's edge out to `gap` inside the outline, evenly round but for the plain field under
    the arch (±`field` degrees about straight up)."""
    span = 360.0 - 2 * field
    for i in range(count):
        a = math.radians(field + span * (i + 0.5) / count)
        d = (math.sin(a), -math.cos(a))          # 0 degrees straight up (v down)
        reach = ray_hit(outline, centre, d) - gap
        if reach <= start + 0.02:
            continue
        pts, radii = [], []
        for j in range(17):
            s = j / 16
            r = start + (reach - start) * s
            pts.append(bow(centre[0] + d[0] * r, centre[1] + d[1] * r, lift + radius * 0.35))
            radii.append(radius * (0.45 + 0.55 * math.sin(math.pi * s) ** 0.4))
        K.tube(im, pts, radii, seg=8, mat=m["plate"], flat=0.50, reference=(0, 0, 1))


def boss(m, bow, u, v, radius, tier, name):
    """The big round copper boss, the ember stone in it."""
    im = IM(name)
    tall = radius * 0.38
    profile = [(0.0, tall), (radius * 0.55, tall * 0.96), (radius * 0.84, tall * 0.70), (radius * 0.97, tall * 0.30), (radius, 0.0), (0.0, 0.0)]
    frame = laid(bow, u, v, 0.0) @ ROT("X", 90)
    K.lathe(im, profile, seg=48, mat=m["copper"], axis_matrix=frame)
    K.torus(im, radius * 0.99, 0.0040, m["copper"], seg=48, around=8, matrix=frame)
    K.torus(im, radius * 0.40, 0.0036, m["copper"], seg=36, around=8, matrix=frame @ ROT("X", 0) @ _up(tall * 0.97))
    K.gem(im, frame @ Vector((0.0, 0.0, tall * 0.98)), radius * 0.36, facets=10, mat=m["ember"], back=False, axis_matrix=frame.to_3x3().to_4x4())
    return im


def _up(z):
    from itemkit import MOVE
    return MOVE(0.0, 0.0, z)


def mark(m, bow, u, v, lift, size, tier, name):
    im = IM(name)
    im.merge(hf13.hearth_mark(m, size, tier, name=name + "-mark"), laid(bow, u, v, lift))
    return im


def rim(m, bow, outline, width, lift, name, tier):
    im = IM(name)
    outer = dense(outline, 0.012)
    band_bowed(im, outer, inset(outer, width), bow, lift + 0.004, 0.024, m["rim"])
    K.tube(im, [bow(u, v, lift + 0.0046) for u, v in outer + outer[:1]], 0.0050, seg=8, mat=m["rim"], caps=False)
    if tier >= 4:
        line = dense(inset(outline, width + 0.016), 0.012)
        K.tube(im, [bow(u, v, lift + 0.0018) for u, v in line + line[:1]], 0.0020, seg=6, mat=m["burn"], caps=False)
    return im


def flames_on(im, m, bow, base, height, n, tier, lift=0.0030, rows=9):
    """Copper flames rising (toward the top, -v) from a base line [(u, v)] on the face; burning, with embers, at
    legendary."""
    lengths = [0.0]
    for a, b in zip(base, base[1:]):
        lengths.append(lengths[-1] + math.hypot(b[0] - a[0], b[1] - a[1]))
    total = lengths[-1]
    made = []
    for j in range(rows):
        s = j / (rows - 1)
        row = []
        for (u, v), run in zip(base, lengths):
            row.append(bow(u, v - height * (1 - s) * hf13.flame(run / total, n) - 0.0030, lift))
        made.append(im.add(row))
    for a, b in zip(made, made[1:]):
        im.bridge(a, b, m["flame"], closed=False)
    if tier >= 4:
        for x, tall in hf13.tips(n):
            if tall < 1.0:
                continue
            want = x * total
            k = min(range(len(lengths)), key=lambda i: abs(lengths[i] - want))
            u, v = base[k]
            K.bead(im, bow(u, v - height - 0.012, lift + 0.002), 0.0030, m["burn"], seg=8)


def lower_edge(outline, u):
    """The outline's lowest point (largest v) over u."""
    best = None
    for i in range(len(outline)):
        (a, b), (c, d) = outline[i], outline[(i + 1) % len(outline)]
        if (a - u) * (c - u) <= 0 and a != c:
            v = b + (d - b) * (u - a) / (c - a)
            best = v if best is None else max(best, v)
    return best


def foot_fire(im, m, bow, columns, height, n, tier, lift=0.0080, rows=10):
    """Copper flames filling a shield's foot and rising in tongues: columns [(u, v bottom, v base)] across 0..1; each
    column copper from its bottom up to its base less the tongue's height there (the end tongues lower); burning, with
    embers over the tall tongues, at legendary."""
    made = []
    tops = []
    for k, (u, vb, v0) in enumerate(columns):
        x = k / (len(columns) - 1)
        env = 0.45 + 0.55 * math.sin(math.pi * x) ** 0.7
        tops.append(min(v0 - height * env * hf13.flame(x, n), vb - 0.002))
    for j in range(rows):
        s = j / (rows - 1)
        made.append(im.add([bow(u, vb + (top - vb) * s, lift) for (u, vb, v0), top in zip(columns, tops)]))
    for a, b in zip(made, made[1:]):
        im.bridge(b, a, m["flame"], closed=False)
    if tier >= 4:
        for x, tall in hf13.tips(n):
            if tall < 1.0:
                continue
            k = int(round(x * (len(columns) - 1)))
            u = columns[k][0]
            K.bead(im, bow(u, tops[k] - 0.014, lift + 0.002), 0.0032, m["burn"], seg=8)


def resample(points, step):
    """An open polyline with points every `step`."""
    out = [points[0]]
    for a, b in zip(points, points[1:]):
        n = max(1, int(math.hypot(b[0] - a[0], b[1] - a[1]) / step))
        out += [(a[0] + (b[0] - a[0]) * k / n, a[1] + (b[1] - a[1]) * k / n) for k in range(1, n + 1)]
    return out


# ------------------------------------------------------------------------------------------------ the three

def kite(tier):
    """A kite whose top is a round arch, its sides falling straight, then sweeping in to the point."""
    m = materials(tier)
    bow = Bow(0.62, 0.090, top_v=0.27)
    top = arch(0.0, 0.165, 0.245)
    right = [(0.244, 0.300), (0.236, 0.430), (0.214, 0.555), (0.176, 0.680), (0.120, 0.800), (0.056, 0.900)]
    tip = [(0.0, 0.965)]
    outline = top + right + tip + [(-u, v) for u, v in reversed(right)]
    outline = outline[:]                      # the arch starts at the left side's top: closed back to it
    parts = []
    face = IM("hf.kite-face")
    slab_bowed(face, dense(inset(outline, 0.018), 0.025), bow, 0.0, 0.016, m["plate"], (0.0, 0.40))
    centre = (0.0, 0.395)
    flutes(face, m, bow, inset(outline, 0.026), centre, 0.090, 0.022, field=34.0, count=16)
    parts.append(face)
    parts.append(rim(m, bow, outline, 0.026, 0.0, "hf.kite-rim", tier))
    parts.append(boss(m, bow, *centre, 0.082, tier, "hf.kite-boss"))
    if tier >= 2:
        parts.append(mark(m, bow, 0.0, 0.150, 0.0030, 0.150, tier, "hf.kite-mark"))
    if tier >= 3:
        fl = IM("hf.kite-flames")
        edge = inset(dense(outline, 0.006), 0.030)
        v0 = 0.760
        half = max(u for u, v in edge if abs(v - v0) < 0.012)
        cols = []
        for k in range(97):
            u = -half + 2 * half * k / 96
            cols.append((u, lower_edge(edge, u) - 0.002, v0))
        foot_fire(fl, m, bow, cols, 0.110, 5, tier)
        parts.append(fl)
    back = IM("hf.kite-grip")
    grip_back(back, m, bow, 0.24, 0.44, -0.016)
    parts.append(back)
    return parts


def tower(tier):
    """A tall tower shaped like a forge's door: straight sides under a round arch, the foot squared with cut corners."""
    m = materials(tier)
    wide, high = 0.60, 1.06
    h = wide / 2
    bow = Bow(0.42, 0.092, top_v=0.45 * high)
    top = arch(0.0, h, h)
    right = [(h, high - 0.045), (h - 0.045, high)]
    outline = top + right + [(-u, v) for u, v in reversed(right)]
    parts = []
    face = IM("hf.tower-face")
    slab_bowed(face, dense(inset(outline, 0.018), 0.025), bow, 0.0, 0.018, m["plate"], (0.0, high * 0.52))
    centre = (0.0, high * 0.54)
    flutes(face, m, bow, inset(outline, 0.028), centre, 0.098, 0.022, field=30.0, count=20)
    parts.append(face)
    parts.append(rim(m, bow, outline, 0.028, 0.0, "hf.tower-rim", tier))
    parts.append(boss(m, bow, *centre, 0.092, tier, "hf.tower-boss"))
    if tier >= 2:
        parts.append(mark(m, bow, 0.0, 0.190, 0.0030, 0.190, tier, "hf.tower-mark"))
    if tier >= 3:
        fl = IM("hf.tower-flames")
        cols = [(-h + 0.036 + (2 * h - 0.072) * k / 120, high - 0.034, high - 0.070) for k in range(121)]
        foot_fire(fl, m, bow, cols, 0.140, 7, tier)
        parts.append(fl)
    back = IM("hf.tower-grip")
    grip_back(back, m, bow, high * 0.40, high * 0.60, -0.018)
    parts.append(back)
    return parts


def buckler(tier):
    """A deep round dish fluted in a swirl round the copper boss, a plain band round its rim (the mark on it from
    rare); copper flames on the band from epic."""
    m = materials(tier)
    bow = Bow(10.0, 0.070, top_v=0.0)
    R, deep = 0.190, 0.046
    frame = laid(bow, 0.0, 0.0, 0.0) @ ROT("X", 90)

    def z(r):
        return deep * max(1 - (r / R) ** 2, 0.0) ** 0.85

    parts = []
    face = IM("hf.buckler-face")
    front = [(R * k / 24, z(R * k / 24)) for k in range(25)]
    back = [(max(R * k / 24 - 0.0050, 0.0), z(R * k / 24) - 0.0060) for k in range(24, -1, -1)]
    K.lathe(face, front + back, seg=72, mat=m["plate"], axis_matrix=frame)
    for i in range(18):
        a0 = 2 * math.pi * i / 18
        pts, radii = [], []
        for j in range(17):
            s = j / 16
            r = 0.070 + (0.150 - 0.070) * s
            a = a0 + math.radians(48.0) * s
            pts.append(frame @ Vector((r * math.cos(a), r * math.sin(a), z(r) + 0.0024)))
            radii.append(0.0046 * (0.55 + 0.45 * math.sin(math.pi * s) ** 0.5))
        K.tube(face, pts, radii, seg=8, mat=m["plate"], flat=0.50, reference=tuple(frame.to_3x3() @ Vector((0, 0, 1))))
    parts.append(face)
    edge = IM("hf.buckler-rim")
    K.torus(edge, R, 0.0062, m["rim"], seg=72, around=8, matrix=frame)
    if tier >= 4:
        K.torus(edge, 0.158, 0.0020, m["burn"], seg=72, around=6, matrix=frame @ _up(z(0.158) + 0.0010))
    parts.append(edge)
    parts.append(boss(m, bow, 0.0, 0.0, 0.066, tier, "hf.buckler-boss"))
    for p in parts[-1:]:
        p.v = [v + (frame.to_3x3() @ Vector((0, 0, deep - 0.004))) for v in p.v]
    if tier >= 2:
        mk = IM("hf.buckler-mark")
        rr = 0.171
        slope = math.degrees(math.atan(deep * 0.85 * (1 - (rr / R) ** 2) ** -0.15 * 2 * rr / R / R))
        mk.merge(hf13.hearth_mark(m, 0.030, tier, name="hf.buckler-mark-m"), frame @ _shift(0.0, rr, z(rr) + 0.0014) @ ROT("X", -90 - slope))
        parts.append(mk)
    if tier >= 3:
        fl = IM("hf.buckler-flames")
        n = 7
        rows = 9
        made = []
        cols = 141
        reach = []
        for k in range(cols):
            x = k / (cols - 1)
            env = 0.40 + 0.60 * math.sin(math.pi * x) ** 0.8
            reach.append(0.010 + 0.052 * env * hf13.flame(x, n))
        for j in range(rows):
            s = j / (rows - 1)
            row = []
            for k in range(cols):
                x = k / (cols - 1)
                a = math.radians(200.0 + 140.0 * x)              # the lower part of the band: a fire at the foot
                r = 0.183 - reach[k] * s
                row.append(frame @ Vector((r * math.cos(a), r * math.sin(a), z(r) + 0.0072)))
            made.append(fl.add(row))
        for a, b in zip(made, made[1:]):
            fl.bridge(a, b, m["flame"], closed=False)
        if tier >= 4:
            for x, tall in hf13.tips(n):
                if tall < 1.0:
                    continue
                k = int(round(x * (cols - 1)))
                a = math.radians(200.0 + 140.0 * k / (cols - 1))
                r = 0.183 - reach[k] - 0.010
                K.bead(fl, frame @ Vector((r * math.cos(a), r * math.sin(a), z(r) + 0.0030)), 0.0030, m["burn"], seg=8)
        parts.append(fl)
    grip = IM("hf.buckler-grip")
    K.tube(grip, [(0.0, -0.06, 0.056), (0.0, -0.03, 0.036), (0.0, 0.03, 0.036), (0.0, 0.06, 0.056)], 0.0090, seg=10, mat=m["grip"])
    parts.append(grip)
    return parts


def _shift(x, y, z):
    from itemkit import MOVE
    return MOVE(x, y, z)


SHIELDS = {"kite-shield": kite, "tower-shield": tower, "buckler": buckler}
