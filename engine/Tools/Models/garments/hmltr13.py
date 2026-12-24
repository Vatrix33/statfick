# hmltr13.py: Hellmade's light armour remade (GM3 step 13, the armour remake; the manager's scratch). The user's answer
# (2026-12-17) Q297 "Duelist": a fitted doublet, a short cape over one shoulder, puffed sleeves, tall boots, no long
# cape. On hmlt13's royal light armour (Q172-Q174: the perfectly regular scales, the gold borders, the wavy line, the
# filigree and the rubies by the ladder), itself on light13's frame. A new module: hmlt13.py stays as it is.
#   the doublet: the tunic's long split skirt gives way to a short skirt of tabs (a doublet's), in the vest's own stuff
#     and bound as its edges are; the leather armour's strap across the chest gives way to the cape's cord
#   the sleeves: puffed and paned from a padded roll at the shoulder to above the elbow, the panes in the cape's cloth
#     (black, crimson from rare) over the lining's puffing through the slashes, a cuff below, fitted on to the bracer
#   the boots: tall riding boots over the knee, cut away behind it, their wide tops turned down
#   the cape: short, over the left shoulder only (the sword arm free), from the neck over the shoulder and the upper
#     arm, down the back to the hips, held by a cord across the chest and under the right arm; the royal cape's
#     ladder: black then crimson from rare, gold borders from uncommon, gold flames rising from its hem from rare,
#     rubies from epic, their hearts alight at legendary
# (GM3 step 18: the manager's step 13 module as approved, its environment switches constants at their own values.)
import math

from mathutils import Vector
from mathutils.bvhtree import BVHTree

import body
import ct13
import ctcl13
import fitkit as G
import forge as F
import hm13
import hmlt13
import itemkit as K
import light13
from arm13 import P
from fitkit import L, arm, both, leg, plate
from hm13 import flame_outline, ruby_lozenge
from itemkit import IM, smoothstep

MAKER = "hellmade"
# the tunic's skirt and the vests' skirts (the tabs take their place), the tunic's sleeves (the puffed ones take theirs),
# the armholes' gold bands and the leather vest's shoulder caps (the rolls take theirs), the boots' shafts (the tall
# boots take theirs), the old skirt's flames and its front panel's filigree (on the tabs now)
LEFT_OUT = {"lt.tunic-skirt", "lt.tunic-apron", "lt.tunic-tail", "lt.scale-skirt", "lt.scale-apron", "lt.scale-tail",
            "lt.brigandine-skirt", "lt.brigandine-apron", "lt.brigandine-tail", "lt.tunic-sleeve", "lt.shoulder-cap",
            "lt.baldric", "lt.boot-shaft", "hm.lt-armhole", "hm.lt-hem-flames", "hm.lt-apron-filigree", "hm.lt-apron-ruby"}
HELD = [None]


def cloth_of(tier):
    return "hm.cape" if tier >= 2 else "hm.cape-black"


# ------------------------------------------------------------------------------------------------ the sleeves

ROLL = (0.088, 0.156)       # the padded roll at the shoulder (arm shares)
PUFF = (0.128, 0.440)       # the puff
LOWER = (0.420, 0.625)      # the fitted sleeve below it, on under the bracer
PANES = 8
PANE_HALF = 15.0            # each pane's half width (degrees round the arm; the slashes between them)
PUFF_G = 0.0270
ROLL_G = 0.0130


def _outward(phi):
    """How much of the puff an angle round the arm takes (0 outward, 180 toward the body): less toward the body."""
    return 0.40 + 0.60 * smoothstep(-0.85, 0.10, math.cos(math.radians(phi)))


def _envelope(t):
    return math.sin(math.pi * min(max(t, 0.0), 1.0) ** 0.85) ** 0.55


def _gap(phi):
    pitch = 360.0 / PANES
    psi = ((phi + pitch / 2) % pitch) - pitch / 2
    return smoothstep(PANE_HALF - 4.0, PANE_HALF + 4.0, abs(psi))


def puffed_sleeves(m, tier, cloth):
    """The puffed and paned sleeves: a padded roll round the top of the arm where it leaves the vest; below it the puff,
    eight panes of the cape's cloth with the lining's cloth puffing out through the slashes between them; a cuff in the
    cloth above the elbow; the fitted quilted sleeve on below it under the bracer. Gold edges from uncommon."""
    gold = tier >= 1
    out = []
    s0, s1 = PUFF
    puff = IM("hmlt.sleeve-puff")

    def lining(t, e):
        env = _envelope(t)
        return arm(s0 + (s1 - s0) * t, lambda phi: 0.0036 + env * (PUFF_G * _outward(phi) - 0.0012 + 0.0040 * _gap(phi) * _outward(phi)) + e,
                   count=96)
    G.skin(puff, [lining(i / 23, 0.0) for i in range(24)], m["lining"])
    out.append(P(both(puff), "arm", 40.0))
    panes = IM("hmlt.sleeve-panes")
    pitch = 360.0 / PANES
    for j in range(PANES):
        c = j * pitch

        def ring(t, e, c=c):
            env = _envelope(t)
            return arm(s0 + (s1 - s0) * t, lambda phi: 0.0036 + env * PUFF_G * _outward(phi) + 0.0012 + e,
                       arc=(c - PANE_HALF, c + PANE_HALF), count=9)
        plate(panes, ring, 20, cloth, None, (), thick=0.0012, closed=False)
        if gold:
            for k in (0, -1):
                K.tube(panes, [ring(i / 19, 0.0010)[0][k] for i in range(20)], 0.0011, seg=6, mat=m["gold"], caps=True)
    out.append(P(both(panes), "arm", 40.0))
    # the roll: round the top and the sides of the arm, open underneath
    roll = IM("hmlt.shoulder-roll")
    r0, r1 = ROLL

    def roll_ring(t, e):
        return arm(r0 + (r1 - r0) * t, lambda phi: 0.0050 + ROLL_G * math.sin(math.pi * t) ** 0.8 * (0.55 + 0.45 * smoothstep(-0.5, 0.6, math.cos(math.radians(phi)))) + e,
                   arc=(-128.0, 128.0), count=41)
    plate(roll, roll_ring, 9, cloth, None, (), thick=0.0022, closed=False)
    if gold:
        for t in (0.06, 0.94):
            K.tube(roll, roll_ring(t, 0.0010)[0], 0.0016, seg=6, mat=m["gold"], caps=True)
    out.append(P(both(roll), "arm", 40.0))
    # the cuff below the puff and the fitted sleeve on under the bracer
    cuff = IM("hmlt.sleeve-cuff")

    def cuff_ring(t, e):
        return arm(s1 - 0.026 + 0.030 * t, 0.0058 + e, count=48)
    plate(cuff, cuff_ring, 4, cloth, None, (), thick=0.0020)
    if gold:
        for t in (0.0, 1.0):
            pts = cuff_ring(t, 0.0010)[0]
            K.tube(cuff, pts + pts[:1], 0.0013, seg=6, mat=m["gold"], caps=False)
    out.append(P(both(cuff), "arm", 40.0))
    lower = IM("hmlt.sleeve-lower")
    l0, l1 = LOWER
    light13.quilt(lower, lambda t, e: arm(l0 + (l1 - l0) * t, 0.0036 + e, count=40), 0.0, 1.0, 4, m["lining"], lip=0.0016, sub=4)
    out.append(P(both(lower), "arm", 40.0))
    return out


# ------------------------------------------------------------------------------------------------ the doublet's tabs

TAB_TOP = {"scale-armor": 0.915, "brigandine": 0.915, "leather-armor": 0.890}
TAB_HEM = 0.790
TABS = 16
ROUND = 0.018


def tabs(m, look, kind, tier):
    """A doublet's short skirt of sixteen tabs round the hips, from under the vest to the top of the thighs, their feet
    rounded, every other tab laid over its neighbours, in the vest's stuff (the shell for scale and leather, the
    cover's cloth with rivets for the brigandine), bound as the vest's edges are (gold from uncommon). Epic: a ruby in
    its gold lozenge on the front tab; legendary: a gold flame with its heart alight rising on each upper tab."""
    top, hem = TAB_TOP[kind], TAB_HEM
    mat = look["cover"] if kind == "brigandine" else m["shell"]
    bind = look["bind"]
    side = IM("hmlt.tabs")
    middle = IM("hmlt.tabs-middle")
    pitch = 360.0 / TABS
    n = 17
    for i in range(TABS):
        c = i * pitch
        over = i % 2 == 0
        half = pitch * (0.40 if over else 0.62)
        layer = 0.0036 if over else 0.0
        front = abs(math.cos(math.radians(c))) ** 4
        sat = light13.skirt_surface(top, hem, lambda d, z, layer=layer: light13.vest_g(d, top) + 0.0030 + layer, flare=0.12,
                                    legs=0.030 + layer, kx=1.0 - 0.5 * front, ky=0.7 + 0.3 * front)

        def bottom(u):
            v = 2 * u - 1
            return hem + ROUND * (1 - math.sqrt(max(1 - v * v, 0.0)))

        def ring(t, e, sat=sat, c=c, half=half, bottom=bottom):
            pts = []
            for j in range(n):
                u = j / (n - 1)
                pts.append(sat(top + (bottom(u) - top) * t, c - half + 2 * half * u, e)[0])
            return pts, sat(top + (hem - top) * t, c, 0.0)[1]
        im = middle if abs(math.sin(math.radians(c))) < 0.30 else side
        plate(im, ring, 10, mat, None, (), thick=0.0024, closed=False)
        ts = [k / 9 for k in range(10)]
        edge = [ring(t, 0.0012)[0][0] for t in ts] + ring(1.0, 0.0012)[0][1:-1] + [ring(t, 0.0012)[0][-1] for t in reversed(ts)]
        K.tube(im, edge, 0.0015 * look.get("broad", 1.0), seg=6, mat=bind or mat, caps=True)
        if kind == "brigandine":
            for f in (-0.45, 0.45):
                K.bead(im, sat(top - 0.022, c + half * f, 0.0016)[0], 0.0028, look["rivet"], seg=8)

        def onto(x, z, sat=sat, c=c, base=hem + 0.006):
            a = c + math.degrees(x / 0.18)
            p, q = sat(base + z, a, 0.0030)[0], sat(base + z, a, 0.0130)[0]
            return p, (q - p).normalized()
        if over and tier >= 4:
            im.merge(ct13.wrapped(hm13.gold_flame(m, 0.036, 0.022, f"hmlt.tab-flame-{i}"), onto))
        if i == 0 and tier >= 3:
            im.merge(ct13.wrapped(ruby_lozenge(m, 0.014, 0.020, "hmlt.tab-ruby"),
                                  lambda x, z, onto=onto: onto(x, (top - 0.046) - (hem + 0.006) + z)))
    return [P(side, "side-skirt", 40.0), P(middle, "hanging", 40.0)]


# ------------------------------------------------------------------------------------------------ the boots

BOOT_LOW = light13.BOOT_LOW
BOOT_TOP = 0.560      # the front of the top, over the knee (modelled)
BACK_DIP = 0.105     # how far the top is cut away behind the knee
CUFF = 0.062                # the turned-down top's depth
CUFF_FLARE = 0.016


def cavalier_lift(degrees):
    """The boot's top round the leg (0 outward, 90 behind, 270 the front): over the knee in front, cut away behind it."""
    s = math.sin(math.radians(degrees))
    return 0.006 * max(0.0, -s) ** 2 - BACK_DIP * max(0.0, s) ** 1.6


def _leg_point(z, g, degrees):
    return leg(z, g, arc=(degrees, degrees), count=1)[0][0]


def cavalier_boots(ctx, m, look, tier):
    """Tall riding boots: the shaft from the shoe to over the knee in front, cut away behind it so the knee bends; the
    wide top turned down over it, flaring, its edge gold from uncommon; the light frame's strap round the ankle."""
    im = IM("hmlt.boot-shaft")
    count = 48
    angles = [360.0 * k / count for k in range(count)]

    def shaft(t, e):
        pts = []
        for a in angles:
            z = BOOT_LOW + (BOOT_TOP + cavalier_lift(a) - BOOT_LOW) * t
            g = 0.0050 + 0.0022 * smoothstep(0.15, 0.6, t) + 0.0030 * smoothstep(0.80, 1.0, t) + e
            pts.append(_leg_point(z, g, a))
        return pts, leg(BOOT_LOW + (BOOT_TOP - BOOT_LOW) * t, 0.0)[1]
    plate(im, shaft, 34, m["boot"], None, (), thick=0.0030)

    def cuff(t, e):
        pts = []
        for a in angles:
            z = BOOT_TOP + cavalier_lift(a) + 0.004 - CUFF * t
            pts.append(_leg_point(z, 0.0118 + CUFF_FLARE * t ** 1.3 + e, a))
        return pts, leg(BOOT_TOP - CUFF * t, 0.0)[1]
    plate(im, cuff, 8, look.get("boot_cuff", m["boot"]), None, (), thick=0.0026)
    if tier >= 1:
        pts = cuff(1.0, 0.0008)[0]
        K.tube(im, pts + pts[:1], 0.0017, seg=6, mat=m["gold"], caps=False)

    def ankle(t, e):
        return leg(0.170 + 0.016 * t, 0.0082 + e, count=40)
    plate(im, ankle, 3, look.get("boot_strap", m["strap"]), None, (), thick=0.0020)
    K.bead(im, ankle(0.5, 0.0026)[0][0], 0.0042, look.get("buckle", m["metal"]), seg=10)
    return [P(both(im), "leg", 40.0)]


# ------------------------------------------------------------------------------------------------ the cape

FRONT, BACK = 40.0, 208.0   # the cape's edges round the figure at the neck (0 the front, 90 the left, 180 the back)
EDGE = ((40.0, 1.180), (75.0, 1.160), (102.0, 1.130), (130.0, 1.020), (158.0, 0.930), (184.0, 0.896), (212.0, 0.896), (240.0, 0.924))
CORD = ((52.0, 1.312), (20.0, 1.250), (0.0, 1.205), (-45.0, 1.110), (-90.0, 1.030), (-120.0, 1.040), (-140.0, 1.110), (-160.0, 1.190))


def edge_z(a):
    """The cape's hem (modelled) round the figure: over the upper arm at the side, to the hips behind."""
    for (a0, z0), (a1, z1) in zip(EDGE, EDGE[1:]):
        if a <= a1:
            return z0 + (z1 - z0) * smoothstep(a0, a1, a)
    return EDGE[-1][1]


def front_at(t):
    """The front edge's angle a share t down it: falling away toward the arm."""
    return FRONT + 14.0 * smoothstep(0.30, 1.0, t)


def back_at(t):
    """The back edge's angle a share t down it: from by the neck slanting out across the back toward the right hip."""
    return BACK + 30.0 * smoothstep(0.20, 1.0, t)


class Drape(ctcl13.Mantle):
    """The Church clothing's short cape's surface (ctcl13.Mantle: per height the convex outline round what it falls
    over, never drawing in on its way down; per angle a line from the neck out over the shoulder and down), over the
    light armour as it is made: the vest and all on it, the sleeves above ARMS_TO."""
    ARMS_TO = 1.130

    def __init__(self, parts, top=1.380, bottom=0.860):
        def tree(keep):
            verts, polys = [], []
            for part in parts:
                im = part.get("im")
                if im is None or not keep(part):
                    continue
                base = len(verts)
                verts += im.v
                polys += [tuple(i + base for i in f) for f in im.f]
            return BVHTree.FromPolygons(verts, polys)
        self.cy = body.TORSO(1.25)[3]
        all_ = tree(lambda p: p["rule"] != "leg")
        torso = tree(lambda p: p["rule"] not in ("leg", "arm"))
        self.zs = [top - self.STEP * i for i in range(int((top - bottom) / self.STEP) + 1)]
        raw = []
        above = [0.0] * self.RAYS
        for z in self.zs:
            c = L((0.0, self.cy, z))
            pts = []
            for k in range(self.RAYS):
                a = 2 * math.pi * k / self.RAYS
                d = Vector((math.sin(a), -math.cos(a), 0.0))
                hit = (all_ if z >= self.ARMS_TO else torso).ray_cast(c + d * 0.6, -d, 0.6)
                r = 0.6 - hit[3] if hit[0] is not None else 0.045
                pts.append((r * d.x, r * d.y))
            ring = ctcl13.hull(pts)
            row = []
            for k in range(self.RAYS):
                a = 2 * math.pi * k / self.RAYS
                dx, dy = math.sin(a), -math.cos(a)
                best = 0.0
                for (x0, y0), (x1, y1) in zip(ring, ring[1:] + ring[:1]):
                    ex, ey = x1 - x0, y1 - y0
                    det = ex * dy - ey * dx
                    if abs(det) < 1e-12:
                        continue
                    u = (dx * y0 - dy * x0) / det
                    if -1e-6 <= u <= 1 + 1e-6:
                        best = max(best, (x0 + ex * u) * dx + (y0 + ey * u) * dy)
                row.append(max(best, above[k]))
            raw.append(row)
            above = row
        n = self.RAYS
        soft = raw
        for _ in range(8):
            soft = [[(soft[max(i - 1, 0)][k] + 2 * soft[i][k] + soft[min(i + 1, len(soft) - 1)][k]) / 4 for k in range(n)] for i in range(len(soft))]
            soft = [[(r[(k - 1) % n] + 2 * r[k] + r[(k + 1) % n]) / 4 for k in range(n)] for r in soft]
        self.r = [[max(s + 0.0040, q + 0.0030) for s, q in zip(a, b)] for a, b in zip(soft, raw)]
        self.lines = {}

    def line(self, k):
        """The line down at ray k: [(length, r, built z, modelled z)] from the cape's top by the neck."""
        if k not in self.lines:
            a = 360.0 * k / self.RAYS
            z0 = light13.neckline(a) + 0.014
            bottom = self.zs[-1] + 0.004
            zs = [z0 - 0.003 * i for i in range(int((z0 - bottom) / 0.003))]
            out, run, last = [], 0.0, None
            for z in zs:
                r = self.radius(z, a)
                zb = L((0.0, 0.0, z)).z
                if last:
                    run += math.hypot(r - last[0], zb - last[1])
                out.append((run, r, zb, z))
                last = (r, zb)
            self.lines[k] = out
        return self.lines[k]


def shoulder_cape(m, tier, parts, kind):
    s = Drape(parts)
    cloth = cloth_of(tier)
    gold = m["gold"]
    rows, cols = 30, 53
    top_band, hem_band, side_u = 0.020, 0.028, 0.050
    out = []

    def angle(u, t):
        f = front_at(t)
        return f + (back_at(t) - f) * u

    def length(i, full):
        if i == 0:
            return 0.0
        if i == rows - 1:
            return full
        if i == rows - 2:
            return full - hem_band
        return top_band + (full - hem_band - top_band) * (i - 1) / (rows - 3)
    us = [0.0, side_u] + [side_u + (1 - 2 * side_u) * j / (cols - 3) for j in range(1, cols - 3)] + [1 - side_u, 1.0]
    grid = []
    for i in range(rows):
        t = i / (rows - 1)
        row = []
        for u in us:
            a = angle(u, t)
            row.append(s.at(a, length(i, s.length_to(a, edge_z(a))), 0.0)[0])
        grid.append(row)
    im = IM("hmlt.cape")
    made = [im.add(r) for r in grid]
    last_row, last_col = len(made) - 2, len(us) - 2
    for i, (a, b) in enumerate(zip(made, made[1:])):
        mats = [gold if (i in (0, last_row) or j in (0, last_col)) else cloth for j in range(len(us) - 1)] if tier >= 1 else None
        im.bridge(a, b, cloth, closed=False, mats=mats)
    out.append(P(im, "mantle", 40.0))
    # the hem band's top line by its length, for what is laid along it
    t_band = (rows - 2) / (rows - 1)
    fine = [k / 400 for k in range(401)]

    def band_point(u, up, e):
        a = angle(u, t_band)
        full = s.length_to(a, edge_z(a))
        return s.at(a, full - hem_band + 0.004 - up, e)[0]
    pts = [band_point(u, 0.0, 0.0) for u in fine]
    run = [0.0]
    for p, q in zip(pts, pts[1:]):
        run.append(run[-1] + (q - p).length)
    total = run[-1]

    def u_at(x):
        x = min(max(x, 0.0), total)
        k = next(k for k in range(400) if run[k + 1] >= x - 1e-9)
        return fine[k] + (fine[k + 1] - fine[k]) * (x - run[k]) / max(run[k + 1] - run[k], 1e-9)

    def on_band(x, z):
        u = u_at(total / 2 + x)
        p, q = band_point(u, z, 0.0030), band_point(u, z, 0.0130)
        return p, (q - p).normalized()
    if tier >= 2:
        x0, x1 = run[int(side_u * 400)] - total / 2, run[int((1 - side_u) * 400)] - total / 2
        n_fl = 11
        tall = 0.064 if tier >= 4 else 0.050
        pitch = (x1 - x0) / n_fl
        flames = IM("hmlt.cape-flames")
        F.plate_xz(flames, [(x0, 0.0), (x1, 0.0), (x1, 0.008), (x0, 0.008)], 0.0018, 0.0005, gold, y=-0.0009)
        for i in range(n_fl):
            cx = x0 + pitch * (i + 0.5)
            big = i % 2 == 0
            hgt = tall if big else tall * 0.62
            F.plate_xz(flames, flame_outline(hgt, pitch * (1.30 if big else 1.05)), 0.0018 if big else 0.0016, 0.0005, gold,
                       at=(cx, 0.003), y=-0.0009 if big else -0.0008)
        out.append(P(ct13.wrapped(flames, on_band), "mantle", 40.0))
        for i in range(0, n_fl, 2):
            cx = x0 + pitch * (i + 0.5)
            if tier >= 3:
                out.append(P(ct13.wrapped(ruby_lozenge(m, 0.0110, 0.0150, f"hmlt.cape-lozenge-{i}"),
                                          lambda px, pz, cx=cx: on_band(cx + px, 0.016 + pz)), "mantle", 40.0))
            if tier >= 4:
                heart = IM(f"hmlt.cape-heart-{i}")
                F.plate_xz(heart, flame_outline(tall * 0.44, pitch * 0.50), 0.0012, 0.0003, m["glow"], y=-0.0024)
                out.append(P(ct13.wrapped(heart, lambda px, pz, cx=cx: on_band(cx + px, tall * 0.36 + pz)), "mantle", 40.0))
    # the cord: from under the cape's front edge across the chest, under the right arm and round the back to under its
    # back edge; a round brooch where it comes out from under the front edge (a ruby on it from rare)
    lift = hmlt13.LIFT[kind]
    at = light13.trunk_surface(lambda d, z: light13.vest_g(d, z) + lift + 0.0034)

    def cord_z(a):
        for (a0, z0), (a1, z1) in zip(CORD, CORD[1:]):
            if a >= a1:
                return z0 + (z1 - z0) * smoothstep(a0, a1, a)
        return CORD[-1][1]
    cord = IM("hmlt.cape-cord")
    a0, a1 = CORD[0][0], CORD[-1][0] - 6.0
    path = [at(cord_z(a0 + (a1 - a0) * k / 120), a0 + (a1 - a0) * k / 120, 0.0)[0] for k in range(121)]
    K.tube(cord, path, 0.0038, seg=8, mat=gold if tier >= 1 else "hm.cape-black", caps=True)
    out.append(P(cord, "trunk", 40.0))
    a_b = FRONT + 8.0                                   # on the cape over where the cord comes out from under it
    l_b = s.length_to(a_b, CORD[0][1] - 0.004)
    per_degree = (s.at(a_b + 1.0, l_b)[0] - s.at(a_b - 1.0, l_b)[0]).length / 2

    def on_brooch(x, z):
        a = a_b + x / per_degree
        p, q = s.at(a, l_b - z, 0.0030)[0], s.at(a, l_b - z, 0.0130)[0]
        return p, (q - p).normalized()
    disc = IM("hmlt.cape-brooch")
    F.plate_xz(disc, [(0.0160 * math.cos(2 * math.pi * k / 24), 0.0160 * math.sin(2 * math.pi * k / 24)) for k in range(24)], 0.0026, 0.0008,
               gold if tier >= 1 else m["metal"], y=-0.0013)
    disc = ct13.wrapped(disc, on_brooch)
    if tier >= 2:
        disc.merge(ct13.wrapped(ruby_lozenge(m, 0.0140, 0.0200, "hmlt.cape-brooch-ruby"),
                                lambda x, z: (lambda p, n: (p + n * 0.0042, n))(*on_brooch(x, z))))
    out.append(P(disc, "mantle", 40.0))
    return out


# ------------------------------------------------------------------------------------------------ the outfit

class _quiet:
    """Within it hmlt13 leaves out its long cape, its skirt's flames and its front panel's filigree."""

    def __enter__(self):
        self.saved = (hmlt13.cape, hmlt13.hem_flames, hmlt13.apron_vine)
        hmlt13.cape = lambda m, tier, kind: []
        hmlt13.hem_flames = lambda m, geo, kind: []
        hmlt13.apron_vine = lambda m, geo: []
        return self

    def __exit__(self, *exc):
        hmlt13.cape, hmlt13.hem_flames, hmlt13.apron_vine = self.saved
        return False


def look_of(kind, m):
    look = hmlt13.look_of(kind, m)
    look["baldric"] = False
    old = look["extras"]
    tier = m["tier"]
    HELD[0] = m

    def extras(ctx, m, geo):
        out = [p for p in old(ctx, m, geo) if "obj" in p or p["im"].name not in LEFT_OUT]
        out += puffed_sleeves(m, tier, cloth_of(tier))
        out += tabs(m, look, kind, tier)
        out += cavalier_boots(ctx, m, look, tier)
        return out
    look["extras"] = extras
    return look


def build(kind, tier, ctx):
    with _quiet():
        out = light13.build(kind, tier, ctx, MAKER, look_of)
    out = [p for p in out if "obj" in p or p["im"].name not in LEFT_OUT]
    out += shoulder_cape(HELD[0], tier, out, kind)
    return out


TYPES = {k: (lambda ctx, tier, k=k: build(k, tier, ctx)) for k in ("scale-armor", "brigandine", "leather-armor")}


def outfit(kind, tier, ctx):
    out = []
    for one in kind.split("+"):
        out += TYPES[one](ctx, tier)
    return out
