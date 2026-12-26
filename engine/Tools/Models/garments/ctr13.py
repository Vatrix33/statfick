# ctr13.py: the Church of Talos's armour remade (GM3 step 13, the manager's scratch). The user's answers (2026-12-17):
# Q289 a templar's long coat worn open over the armour, to the KNEE (Q291), tall boots like the Church's clothing; Q290
# the crested helmet kept, the face closed by a visor with a lightning-shaped eye slit; Q292 a short red cape to the
# shoulder blades only. Still in force: Q79 the cloth blood red with gold hems at every rarity; the gold bolt on the
# chest, the jagged pauldrons, the sun wings from uncommon; Q66 the chainmail keeps the coif alone. Built on ct13's
# pieces (which make Roundtable's in the Church's materials); ct13 itself stays as approved.
# The coat by type: over the full plate a coat of plates (red cloth over rows of plates: a ridge and a row of rivets
# to each), over the splint mail the coat with the splints riveted on it, over the chainmail plain red cloth.
# One shape, more finish: rivets and splints' rivets steel at common, in the edge's tone at uncommon, gold from rare;
# a gold zigzag above the coat's hem from uncommon (a second from epic); the storm logo on the cape and a gold chain
# between its clasps from rare; storm stones from epic; the Church's lightning along the coat's edges at legendary.
# (GM3 step 18: the manager's step 13 module as approved, its environment switches constants at their own values.)
import math

from mathutils import Vector

import body
import ct13
import fitkit as G
import forge as F
import itemkit as K
import light13 as LT
import rt13
from arm13 import P, gauntlets
from fitkit import L, both, front, plate
from itemkit import IM, MOVE, ROT, smoothstep
from marks13 import bolt_outline, storm_logo

K.material("lt.strap", "#6a442c", "#3a2418", band=0.30)      # (GM3 step 18: light13's, whose own strap is a part's slot there)
MAKER = ct13.MAKER
LADDER = ct13.LADDER
materials = ct13.materials

FALL = 0.905           # where the coat leaves the trunk and hangs
HEM = 0.500            # the coat's hem: at the knee (Q291)
Z_ARM = 1.175          # the armholes' foot
HOLES = ((46.0, 128.0), (232.0, 314.0))      # the armholes (degrees round from the front) above Z_ARM
COAT_G = 0.0040        # the coat off the tabard's rule (rt13.tabard_g: over the breastplate and its fill)
FLARE = 0.30           # the coat's skirt widening toward the hem (sideways; forward and back 0.7 of it)
CLEAR = 0.032          # the skirt clear of the legs
SEAT = 0.032           # clear of the full plate's lowest fauld lame over the seat (its trim showed through)
BELT = (0.978, 1.012)  # the belt over the coat, closing it at the waist
BOOT_TOP = 0.470       # the tall boots' top at the front, under the poleyns' foot (the clothing's are the light armour's)
# the coat of plates' rows: their tops (the first follows the coat's top edge), each a plate under the cloth
BANDS = [None, 1.200, 1.140, 1.080, BELT[1], BELT[0], 0.918, 0.858, 0.798, 0.738, 0.678, 0.618, 0.558, HEM]
LIP = 0.0022           # each row's lower edge standing proud (so ink draws a line along every row)
CAPE_HEM = 1.140       # the short cape's hem at the back's middle (Q292: to the shoulder blades)


def gap(z):
    """Half the coat's front opening at a height (degrees): wide over the chest (the bolt shows), closing to the belt,
    opening again below it toward the hem."""
    if z >= BELT[0]:
        return 5.0 + 17.0 * smoothstep(1.02, 1.16, z)
    return 5.0 + 24.0 * smoothstep(BELT[0], HEM, z) ** 0.8


def top_of(degrees):
    """The coat's top edge (under the gorget's bib, as the tabard's)."""
    return 1.322 - 0.052 * front(degrees, 2.2) - 0.012 * front(degrees + 180, 2) - 0.008


def ring_point(z, degrees, g, keel=0.0):
    """The trunk's ring at a height grown by g, at any angle (between its points)."""
    f = (degrees % 360.0) / 360.0 * G.COUNT
    k0 = int(math.floor(f)) % G.COUNT
    return G.trunk_point(z, k0, g, hull=True, keel=keel).lerp(G.trunk_point(z, (k0 + 1) % G.COUNT, g, hull=True, keel=keel), f - math.floor(f))


def outside(p, q, cy):
    """p pushed out along its own direction from the trunk's axis (at cy) until it lies no nearer than q."""
    c = Vector((0.0, cy, p.z))
    rp, rq = (p - c).xy.length, (Vector((q.x, q.y, p.z)) - c).xy.length
    if rq > rp > 1e-6:
        d = (p - c) * (rq / rp)
        return Vector((d.x, cy + d.y, p.z))
    return p


AXIS = body.TORSO(1.15)[3]
_TAUT = {}


def taut(degrees):
    """Down one line of the coat above the belt: the upper hull of its distance from the trunk's axis, so the cloth
    falls straight from the chest (or the bust) instead of tucking in under it."""
    key = round(degrees % 360.0, 1)
    if key not in _TAUT:
        pts = []
        z = BELT[1] + 0.004
        while z <= 1.330:
            p = raw_point(z, key)
            pts.append((z, Vector((p.x, p.y - AXIS)).length))
            z += 0.008
        hull = []
        for q in pts:
            while len(hull) >= 2 and (hull[-1][1] - hull[-2][1]) * (q[0] - hull[-2][0]) <= (q[1] - hull[-2][1]) * (hull[-1][0] - hull[-2][0]):
                hull.pop()
            hull.append(q)
        _TAUT[key] = hull
    return _TAUT[key]


def raw_point(z, degrees):
    zr = max(z, FALL)
    keel = 0.0065 * front(degrees, 4) * smoothstep(0.98, 1.10, zr)
    return ring_point(zr, degrees, rt13.tabard_g(degrees, zr) + COAT_G, keel)


def coat_point(z, degrees, e=0.0, seat=0.0, over=None):
    """A point of the coat (modelled): over the armour above the hips (taut from the chest to the belt), hanging from
    the hips' ring below, widening to the hem, clear of the legs, the seat's plates (`seat`) and a mail skirt under it
    (`over`: its surface at(z, degrees) -> built point); `e` out from it."""
    zr = max(z, FALL)
    p = raw_point(z, degrees)
    cy = body.TORSO(zr)[3]
    if z > BELT[1]:
        hull = taut(degrees)
        r = Vector((p.x, p.y - AXIS)).length
        for (z0, r0), (z1, r1) in zip(hull, hull[1:]):
            if z0 <= z <= z1:
                want = r0 + (r1 - r0) * (z - z0) / max(z1 - z0, 1e-9)
                if want > r > 1e-6:
                    k = want / r
                    p = Vector((p.x * k, AXIS + (p.y - AXIS) * k, p.z))
                break
    if z < zr:
        below = smoothstep(FALL, HEM, z)
        f = FLARE * below
        p = Vector((p.x * (1 + f), cy + (p.y - cy) * (1 + f * 0.7), z))
        p = G.clear_legs(p, CLEAR)
        if seat:
            p = outside(p, ring_point(z, degrees, seat * smoothstep(0.835, 0.865, z)), cy)
        if over:
            p = outside(p, over(z, degrees), cy)
    if e:
        c = Vector((0.0, cy if z < zr else AXIS, p.z))
        d = Vector((p.x - c.x, p.y - c.y, 0.0))
        if d.length > 1e-6:
            p = p + d.normalized() * e
    return p


def coat_levels(bands):
    """The coat's rows top down: (t-like level, e) pairs; with bands, each row of plates a band whose lower edge stands
    proud and steps back in at the next band's top."""
    out = []
    if bands:
        for b in range(len(BANDS) - 1):
            for s in (0.0, 0.34, 0.67, 1.0):
                out.append((b, s, LIP * s ** 1.4))
        return out
    return [(i, 0.0, 0.0) for i in range(51)]


def coat(m, tier, kind, seat=0.0, over=None):
    """The templar's coat (Q289, Q291): sleeveless, from under the gorget's bib to the knee, open in front (wide over
    the chest, closing to the belt, opening again to the hem), widening over the hips; gold thread round every edge
    (Q79). `kind`: "plates" (the coat of plates: a ridge and a row of rivets to each row), "splints" (the splints
    riveted on it) or "cloth"."""
    cols = 97
    im = IM("ctr.long-skirt-coat")
    bands = kind == "plates"
    plain = [1.240 - (1.240 - HEM) * i / 50 for i in range(51)]

    def level_z(level, a0):
        b, s, _ = level
        if bands:
            z0 = top_of(a0) if BANDS[b] is None else BANDS[b]
            return z0 + (BANDS[b + 1] - z0) * s
        z = plain[b]
        return z + (top_of(a0) - 1.240) * smoothstep(1.10, 1.240, z)

    levels = coat_levels(bands)
    grid = []
    for level in levels:
        row = []
        for j in range(cols):
            f = j / (cols - 1)
            a0 = gap(1.30) + (360.0 - 2 * gap(1.30)) * f
            z = level_z(level, a0)
            a = gap(z) + (360.0 - 2 * gap(z)) * f
            row.append(L(coat_point(z, a, level[2], seat, over)))
        grid.append(row)
    # the armholes: which columns stand above Z_ARM, which rows
    f_of = lambda a: (a - gap(Z_ARM)) / (360.0 - 2 * gap(Z_ARM))                 # noqa: E731
    holes = [(int(math.ceil(f_of(a0) * (cols - 1))), int(math.floor(f_of(a1) * (cols - 1)))) for a0, a1 in HOLES]
    zl = L((0, 0, Z_ARM)).z
    upper = [i for i, row in enumerate(grid) if row[cols // 2].z > zl + 1e-6]       # (the back's middle column)
    i_arm = (max(upper) + 1) if upper else 0
    made = [im.add(r) for r in grid]
    cloth = "ct.cape"
    slices = [(0, holes[0][0]), (holes[0][1], holes[1][0]), (holes[1][1], cols - 1)]
    for i in range(len(made) - 1):
        if i + 1 <= i_arm:
            for a, b in slices:
                im.bridge(made[i][a:b + 1], made[i + 1][a:b + 1], cloth, closed=False)
        else:
            im.bridge(made[i], made[i + 1], cloth, closed=False)
    out = [P(im, "robe", 40.0)]
    # gold thread round every edge: the front edges, the hem, the top, the armholes
    hems = IM("ctr.coat-hem")
    thread = "ct.thread"
    for c in (0, cols - 1):
        K.tube(hems, [r[c] for r in grid], 0.0026, seg=6, mat=thread, caps=False)
    K.tube(hems, grid[-1], 0.0028, seg=6, mat=thread, caps=False)
    for a, b in slices:
        K.tube(hems, grid[0][a:b + 1], 0.0024, seg=6, mat=thread, caps=False)
    for h0, h1 in holes:
        rim = [grid[i][h0] for i in range(i_arm + 1)] + grid[i_arm][h0 + 1:h1] + [grid[i][h1] for i in reversed(range(i_arm + 1))]
        K.tube(hems, rim, 0.0024, seg=6, mat=thread, caps=False)
    if tier >= 1:
        # a zigzag above the hem (a second from epic), in thread below rare, gold from rare
        for z0 in (HEM + 0.040, HEM + 0.066)[: 1 if tier < 3 else 2]:
            zig = []
            n = 72
            for j in range(n + 1):
                f = 0.012 + 0.976 * j / n
                z = z0 + (0.009 if j % 2 else -0.009)
                a = gap(z) + (360.0 - 2 * gap(z)) * f
                zig.append(L(coat_point(z, a, LIP + 0.0016, seat, over)))
            K.tube(hems, zig, 0.0019, seg=6, mat=thread if tier < 2 else m["gold"])
    if tier >= 4:
        # the Church's lightning along both front edges, just inside the thread
        for side in (0, 1):
            line = []
            for level in levels[::2]:
                f = 0.010 if side == 0 else 0.990
                a0 = gap(1.30) + (360.0 - 2 * gap(1.30)) * f
                z = level_z(level, a0)
                a = gap(z) + (360.0 - 2 * gap(z)) * f
                line.append(L(coat_point(z, a, level[2] + 0.0012, seat, over)))
            K.tube(hems, line, 0.0012, seg=6, mat=m["rune"], caps=False)
    out.append(P(hems, "robe", 40.0))
    if kind == "plates":
        out.append(rivets(m, tier, seat, over))
    elif kind == "splints":
        out.append(coat_splints(m, tier, seat, over))
    return out


def arc_row(z, e, seat, over, skip):
    """Points along the coat's row at z, every 4.5 cm of its length from one front edge round to the other, but in the
    armholes or the belt."""
    pts = []
    n = 400
    for j in range(n + 1):
        f = j / n
        a = gap(z) + (360.0 - 2 * gap(z)) * f
        pts.append((a, L(coat_point(z, a, e, seat, over))))
    out = []
    run = 0.022
    for (a0, p0), (a1, p1) in zip(pts, pts[1:]):
        run += (p1 - p0).length
        if run >= 0.045:
            run = 0.0
            if not skip(a1):
                out.append(p1)
    return out


def rivets(m, tier, seat, over):
    """The coat of plates' rivets: a row near the top of every row of plates (none under the belt)."""
    im = IM("ctr.coat-rivets")
    mat = m["bolt"]
    for b in range(len(BANDS) - 1):
        if BANDS[b] is None or BANDS[b] == BELT[1]:
            continue
        z = BANDS[b] - 0.012
        hole = z > Z_ARM

        def skip(a, hole=hole):
            return hole and any(a0 - 2 < a < a1 + 2 for a0, a1 in HOLES)
        for p in arc_row(z, LIP * 0.25 + 0.0010, seat, over, skip):
            K.bead(im, p, 0.0030, mat, seg=6)
    return P(im, "robe", 30.0)


def coat_splints(m, tier, seat, over):
    """The splint mail's splints riveted on the coat: down the skirt below the belt, round the body below the
    armholes, on the back and the front's strips above them."""
    im = IM("ctr.coat-splints")
    steel = m["steel"]
    rivet = steel if tier == 0 else m["bolt"]

    def at(z, degrees, e):
        p = coat_point(z, degrees, e + 0.0018, seat, over)
        zr = max(z, FALL)
        return L(p), L((0, body.TORSO(zr)[3] if z < zr else AXIS, z))
    # (rows close enough that each slat follows the coat over the hips and the bust instead of cutting under it)
    rt13.splints(im, at, BELT[0] - 0.010, HEM + 0.020, 33.0, 327.0, 30, 2.6, steel, rivet, rows=32)
    rt13.splints(im, at, Z_ARM - 0.012, BELT[1] + 0.010, 24.0, 336.0, 32, 2.6, steel, rivet, rows=12)
    rt13.splints(im, at, 1.262, Z_ARM + 0.004, 132.0, 228.0, 10, 2.6, steel, rivet, rows=10)
    for a0, a1 in ((24.0, 44.0), (316.0, 336.0)):
        rt13.splints(im, at, 1.250, Z_ARM + 0.004, a0, a1, 2, 2.6, steel, rivet, rows=10)
    return P(im, "robe", 30.0)


def belt(m, tier, seat=0.0, over=None, g=0.0040):
    """The belt over the coat at the waist, closing it, with a gold bolt for its buckle."""
    im = IM("ctr.belt")

    def band(t, e):
        z = BELT[0] + (BELT[1] - BELT[0]) * t
        pts = [L(coat_point(z, 360.0 * k / 96, LIP + g + e, seat, over)) for k in range(96)]
        return pts, L((0, AXIS, z))
    plate(im, band, 4, "rt.belt", None, (), thick=0.0030)
    zb = (BELT[0] + BELT[1]) / 2
    p = L(coat_point(zb, 0.0, LIP + g + 0.0040, seat, over))
    buckle = IM("buckle")
    F.plate_xz(buckle, bolt_outline(0.050), 0.0040, 0.0012, m["rune"] if tier >= 4 else m["bolt"] if tier < 2 else m["gold"])
    if tier >= 3:
        K.gem(buckle, (0.0, -0.0040, 0.0), 0.0060, facets=8, mat=m["gem"], back=False, axis_matrix=ROT("X", 90))
    im.merge(buckle, MOVE(p.x, p.y, p.z))
    return P(im, "trunk")


# ------------------------------------------------------------------------------------------------ the short cape

def short_cape(m, tier, rows=16, cols=41, clasps=None):
    """The short cape (Q292): blood red, from the upper back to the shoulder blades, its hem cut like lightning, gold
    thread along its edges at every rarity, a second line of thread from uncommon (gold from rare), the storm logo on
    its back from rare (alight at legendary); fastened by the clasps on the chest as the long one was."""
    out = []
    im = IM("ctr.cape")
    top = ct13.CAPE_TOP

    def half(z):
        return 56.0 + 10.0 * smoothstep(top, CAPE_HEM, z)

    def hem_of(u):
        rise = 0.050 * abs(2 * u - 1) ** 1.6                    # higher toward its sides
        return CAPE_HEM + rise - 0.020 * ct13.tooth(u, 7)

    def surf(u, z, extra=0.0):
        theta = 180.0 + (u - 0.5) * 2 * half(z)
        q = ct13.cape_at(theta, z, 0.480, extra)
        s = smoothstep(top, CAPE_HEM, z)
        c = body.TORSO(min(max(z, 0.905), 1.36))[3]
        d = Vector((q.x, q.y - c, 0.0)).normalized()
        fold = 0.004 * s * math.cos(2 * math.pi * 3.0 * u) ** 2
        return q + d * (0.010 * s + fold) + Vector((0.0, 0.010 * s ** 1.3, 0.0))
    grid = []
    for i in range(rows):
        t = i / (rows - 1)
        row = []
        for j in range(cols):
            u = j / (cols - 1)
            z = top + (hem_of(u) - top) * t
            row.append(L(surf(u, z)))
        grid.append(row)
    made = [im.add(r) for r in grid]
    for a, b in zip(made, made[1:]):
        im.bridge(a, b, "ct.cape", closed=False)
    out.append(P(im, "cape", 40.0))
    hems = IM("ctr.cape-hem")
    # (broad enough to draw the cape apart from the coat's red under it)
    for edge in (0, -1):
        K.tube(hems, [r[edge] for r in grid], 0.0036, seg=6, mat="ct.thread", caps=False)
    K.tube(hems, grid[-1], 0.0042, seg=6, mat="ct.thread", caps=False)
    K.tube(hems, grid[0], 0.0030, seg=6, mat="ct.thread", caps=False)
    if tier >= 1:
        line = []
        for j in range(cols * 2):
            u = 0.02 + 0.96 * j / (cols * 2 - 1)
            z = hem_of(u) + 0.020
            line.append(L(surf(u, z, 0.0014)))
        K.tube(hems, line, 0.0018, seg=6, mat="ct.thread" if tier < 2 else m["gold"], caps=False)
    out.append(P(hems, "cape", 40.0))
    if tier >= 2:
        size = 0.100
        zc = 1.236

        def on_cape(x, z):
            # along the row by its length, so the logo keeps its shape; +x to the figure's right (read from behind)
            zz = zc + z
            us = [k / 160 for k in range(161)]
            pts = [surf(u, zz) for u in us]
            acc = [0.0]
            for a, b in zip(pts, pts[1:]):
                acc.append(acc[-1] + (b - a).length)
            want = acc[80] + x
            u = 0.5
            for k in range(160):
                if acc[k] <= want <= acc[k + 1]:
                    u = us[k] + (us[k + 1] - us[k]) * (want - acc[k]) / max(acc[k + 1] - acc[k], 1e-9)
                    break
            p, q = surf(u, zz, 0.0012), surf(u, zz, 0.0112)
            return L(p), (L(q) - L(p)).normalized()
        flat = storm_logo(m, size, tier, cloth=True)
        out.append(P(ct13.wrapped(flat, on_cape, "ctr.cape-logo"), "cape", 30.0))
    out += ct13.clasps_and_chain(m, tier, **(clasps or {}))
    return out


# ------------------------------------------------------------------------------------------------ the visor

SLIT = [(-50.0, 0.0040), (-16.0, -0.0060), (-4.0, 0.0085), (24.0, -0.0070), (50.0, 0.0030)]     # the eye slit's bolt


def visored_helm(ctx, m, tier):
    """ct13's crested helmet (Q80) with its face closed (Q290): a visor from under the peak to the chin, under the
    cheek plates' front edges, a ridge down its middle, the eye slit cut like lightning, breaths in a bolt on the right;
    its edge in the trim's tone."""
    from arm13 import Head
    helm = ct13.crested_helm(ctx, m, tier)
    head = Head(ctx)
    box = head.box
    h = box["z1"] - box["z0"]
    brow = box["z0"] + h * 0.70 - 0.008
    jaw = box["z0"] + h * 0.15
    g = 0.0235
    cy = head.cy
    steel, trim, deep = m["steel"], m["trim"], m["deep"]
    im = IM("ctr.visor")

    def at(r, degrees, z):
        t = math.radians(degrees)
        return Vector((r * math.sin(t), cy - r * math.cos(t), z))
    rows, cols = 12, 31
    best = {}
    grid = []
    z_top, z_bot = brow - 0.001, box["z0"] - 0.016          # down over the chin onto the coif's mantle
    for i in range(rows):
        t = i / (rows - 1)
        z = z_top + (z_bot - z_top) * t
        span = 68.0 + 22.0 * t ** 1.4
        row = []
        for k in range(cols):
            a = -span + 2 * span * k / (cols - 1)
            r = max(head.radius(z, a), best.get(k, 0.0))          # (never into the eyes' hollows below the brow)
            best[k] = r
            ridge = 0.0060 * front(a, 8) * (0.4 + 0.6 * t)
            chin = 0.010 * smoothstep(jaw, box["z0"] - 0.016, z)       # flaring out over the chin like a bevor
            row.append(at(r + g + 0.0005 + 0.0050 * t + ridge + chin, a, z))
        grid.append(row)

    def inward(p):
        return -(Vector((p.x, p.y - cy, 0.0)).normalized()) * 0.0030
    ct13.sheet(im, grid, inward, steel)
    rim = [r[0] for r in grid] + grid[-1][1:] + [r[-1] for r in reversed(grid[:-1])]
    K.tube(im, rim, 0.0028, seg=8, mat=trim)

    def on_visor(a, z, out=0.0016):
        """A point on the visor's face at an angle and height (between its grid's rows and columns)."""
        t = min(max((z - z_top) / (z_bot - z_top), 0.0), 1.0)
        i = min(int(t * (rows - 1)), rows - 2)
        w = t * (rows - 1) - i
        span = 68.0 + 22.0 * t ** 1.4
        f = (a + span) / (2 * span) * (cols - 1)
        k = min(max(int(f), 0), cols - 2)
        v = f - k
        p = grid[i][k].lerp(grid[i][k + 1], v).lerp(grid[i + 1][k].lerp(grid[i + 1][k + 1], v), w)
        n = Vector((p.x, p.y - cy, 0.0)).normalized()
        return p + n * out
    eye = box["z0"] + h * 0.46
    line = []
    for (a0, d0), (a1, d1) in zip(SLIT, SLIT[1:]):
        for s in range(8):
            u = s / 8
            line.append(on_visor(a0 + (a1 - a0) * u, eye + d0 + (d1 - d0) * u))
    line.append(on_visor(SLIT[-1][0], eye + SLIT[-1][1]))
    K.tube(im, line, 0.0056, seg=8, mat=deep, flat=0.46)
    # breaths: small holes in a bolt's zigzag on the right of the chin
    for a, dz in ((-24.0, -0.030), (-30.0, -0.038), (-22.0, -0.044), (-28.0, -0.052), (-20.0, -0.058)):
        K.bead(im, on_visor(a, eye + dz, 0.0006), 0.0024, deep, seg=8)
    helm["im"].merge(im)
    return helm


# ------------------------------------------------------------------------------------------------ boots

def boots(ctx, m, tier, grow=0.0):
    """Tall boots as the Church's clothing has (Q289; light13's): brown leather to under the knee, the cuff turned
    down, a strap at the ankle buckled in the bolt's metal; `grow` further out (over the chainmail's chausses)."""
    from arm13 import sabatons
    from fitkit import leg
    out = sabatons(ctx, "lt.boot", grow=0.0030 + grow, top=0.150)
    shaft = IM("ctr.boot-shaft")
    lo = 0.106

    def ring(t, e):
        z = lo + (BOOT_TOP - lo) * t
        g = 0.0050 + 0.0022 * smoothstep(0.15, 0.6, t) + 0.0030 * smoothstep(0.80, 1.0, t)
        return leg(z, g + grow + e, count=40, lift=lambda a, t=t: LT.boot_lift(a) * smoothstep(0.55, 1.0, t))
    plate(shaft, ring, 26, "lt.boot", None, (), thick=0.0030)

    def cuff(t, e):
        z = BOOT_TOP - 0.034 + 0.034 * t
        return leg(z, 0.0098 + 0.0012 * t + grow + e, count=40, lift=lambda a: LT.boot_lift(a))
    plate(shaft, cuff, 5, "lt.boot", None, (), thick=0.0026)

    def ankle(t, e):
        return leg(0.170 + 0.016 * t, 0.0082 + grow + e, count=40)
    plate(shaft, ankle, 3, "lt.strap", None, (), thick=0.0020)
    p, c = ankle(0.5, 0.0026)
    K.bead(shaft, p[0], 0.0042, m["bolt"], seg=10)
    out.append(P(both(shaft), "leg", 40.0))
    return out


def no_shoes(parts):
    """Without the armour's own shoes (the boots bring theirs): out of the list and out of the scene."""
    import bpy
    keep = []
    for p in parts:
        if "obj" in p and p["obj"].name.startswith("sabaton"):
            bpy.data.objects.remove(p["obj"], do_unlink=True)
        else:
            keep.append(p)
    return keep


# ------------------------------------------------------------------------------------------------ the types

def full_plate(ctx, tier):
    m = materials(tier)
    out = rt13.plate_linings(ctx, m)
    plates = IM("rt.cuirass")
    rt13.cuirass(m, tier, plates)
    out.append(P(plates, "trunk"))
    neck = IM("ct.collar")
    rt13.collar(m, min(tier, 2), neck)
    out.append(P(neck, "trunk"))
    out += [p for p in rt13.arms_and_legs(m, tier) if p["im"].name not in ("rt.spaulder", "rt.tasset", "rt.greave")]
    out.append(rt13.gauntlet_cuffs(m, tier))
    out += ct13.pauldrons(m, tier)
    if tier >= 1:
        out += ct13.sun_wings(m, tier)
    out.append(ct13.chest_bolt(m, tier, height=0.190, zc=1.170))
    out += gauntlets(ctx, m["steel"])
    out += boots(ctx, m, tier)
    # to mid-thigh, so the lining between the legs is covered in the coat's opening
    out += rt13.mail_skirt(m["steel"], 0.905, 0.650, 0.0170, 12, 0.10, name="ct.mail-skirt", seat=True)
    out.append(rt13.coif(ctx, m, tier, m["steel"], cape=False))
    out.append(visored_helm(ctx, m, tier))
    out += coat(m, tier, "plates", seat=SEAT)
    out.append(belt(m, tier, seat=SEAT))
    out += short_cape(m, tier)
    return out


def chainmail(ctx, tier):
    """Roundtable's chain in the Church's materials (the coif alone, Q66) under the plain red coat, with the jagged
    spaulders, the sun wings from uncommon, the bolt on the hauberk's chest, the tall boots and the short cape."""
    m = materials(tier)
    out = no_shoes(ct13.keep(rt13.chainmail(ctx, tier), also={"rt.mail-belt", "rt.hose-hem"}))
    out += ct13.pauldrons(m, tier)
    if tier >= 1:
        out += ct13.sun_wings(m, tier)
    out.append(ct13.bolt_on(m, tier, lambda d, z: 0.0110 + 0.038 * smoothstep(1.170, 1.085, z) * front(d, 1.2), height=0.150, zc=1.150))
    out += boots(ctx, m, tier, grow=0.0040)
    out += coat(m, tier, "cloth")
    out.append(belt(m, tier))
    out += short_cape(m, tier, clasps=dict(z=1.236, degrees=27.0, g=0.0150, sag=0.034, chain_g=(0.0140, 0.0160)))
    return out


SPLINT_OUT = {"rt.splints", "rt.skirt-splints", "rt.coat-skirt", "rt.splint-greave"}


def splint_mail(ctx, tier):
    """Roundtable's quilted coat and limb splints in the Church's materials under the coat with its splints riveted
    on, the Church's pauldrons, sun wings, the bolt on the chest, the visored helmet over the coif, the tall boots and
    the short cape."""
    m = materials(tier)
    out = no_shoes(ct13.keep(rt13.splint_mail(ctx, tier), also=SPLINT_OUT))
    neck = IM("ct.collar")
    rt13.collar(m, min(tier, 2), neck)
    out.append(P(neck, "trunk"))
    out += ct13.pauldrons(m, tier)
    if tier >= 1:
        out += ct13.sun_wings(m, tier)
    out.append(ct13.bolt_on(m, tier, lambda d, z: 0.0140 + 0.038 * smoothstep(1.170, 1.085, z) * front(d, 1.2)))
    out += boots(ctx, m, tier)
    out.append(rt13.coif(ctx, m, tier, m["steel"], cape=False))
    out.append(visored_helm(ctx, m, tier))
    out += coat(m, tier, "splints")
    out.append(belt(m, tier, g=0.0080))
    out += short_cape(m, tier)
    return out


TYPES = {"full-plate": full_plate, "chainmail": chainmail, "splint-mail": splint_mail}


def outfit(kind, tier, ctx):
    out = []
    for one in kind.split("+"):
        if one in TYPES:
            out += TYPES[one](ctx, tier)
        else:
            import sh13
            out += [{"im": im, "rule": "bone:forearm.L", "sharp": 34.0, "socket": "socket.shield.L"} for im in sh13.SHIELDS[one](tier, maker=MAKER)]
    return out
