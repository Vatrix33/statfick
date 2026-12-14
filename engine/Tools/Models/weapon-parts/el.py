# GM3 step 9: Elven's parts. "Shaped along the grain of living things": nothing straight that could flow; leaf blades,
# buds, a living vine. The ladder (one shape, each rarity adds finish and pieces): common plain; uncommon the living
# vine and the leaf's side veins; rare gilding, gold leaf tips and an oval green stone; epic leaves sprouting from the
# vine; legendary gold leaf wings and glowing blossoms.
import math

from mathutils import Matrix, Vector

import itemkit as K
from itemkit import IM, MOVE, ROT, Curve1, smoothstep
import forge as F

MAKER = "elven"


# ------------------------------------------------------------------------------------------------ living things

def leaf_piece(im, at, along, face, length, wide, mat, ridge=0.24, thick=0.0008, curl=0.0, bend=0.0, rows=8, lift=0.0003, both=False):
    """A leaf: from `at` it grows `length` along `along`, looking along `face`; a pointed oval with a ridge down its
    middle. `curl` lifts its tip off the face, `bend` sways it sideways; `both` ridges its back too (a leaf standing
    free)."""
    at, along, face = Vector(at), Vector(along).normalized(), Vector(face).normalized()
    side = face.cross(along).normalized()
    face = along.cross(side).normalized()
    at = at + face * lift

    def centre(u):
        return at + along * (length * u) + face * (curl * length * u * u) + side * (bend * length * math.sin(math.pi * u))
    rings = []
    for i in range(rows):
        u = 0.07 + 0.88 * i / (rows - 1)
        w = wide * math.sin(math.pi * u ** 0.78) ** 0.85
        c = centre(u)
        rings.append(im.add([c - side * w, c + face * (ridge * w + thick), c + side * w,
                             c - face * ((ridge * w + thick) if both else thick * 0.5)]))
    for r0, r1 in zip(rings, rings[1:]):
        im.bridge(r0, r1, mat)
    im.fan(rings[0], centre(0.0), mat, flip=True)
    im.fan(rings[-1], centre(1.0), mat)


def helix(z0, z1, turns, radius, phase=0.0, oval=1.0, per_turn=14, centre=None):
    """The points of a vine winding about Z from z0 to z1; radius a number or a function of z (the X radius; Y is
    scaled by `oval`, a number or a function of z); centre(z) -> x shifts the axis."""
    n = max(8, int(abs(turns) * per_turn))
    pts = []
    for i in range(n + 1):
        u = i / n
        z = z0 + (z1 - z0) * u
        a = phase + 2 * math.pi * turns * u
        r = radius(z) if callable(radius) else radius
        o = oval(z) if callable(oval) else oval
        pts.append(Vector((r * math.cos(a) + (centre(z) if centre else 0.0), r * o * math.sin(a), z)))
    return pts


def vine(im, pts, radius, mat, taper=0.35, seg=6):
    """A vine along points, thinning to its tip by `taper` of its radius."""
    n = len(pts)
    K.tube(im, pts, [radius * (1 - (1 - taper) * (i / (n - 1)) ** 2) for i in range(n)], seg=seg, mat=mat, reference=(0, 0, 1))


def sprout(im, pts, index, length, wide, mat, way=1, out=None, curl=0.30):
    """A leaf sprouting sideways from a vine's point: lying on the surface the vine winds (its normal `out`, by default
    away from the Z axis), turned to the side `way`."""
    p = pts[index]
    t = (pts[min(index + 1, len(pts) - 1)] - pts[max(index - 1, 0)]).normalized()
    n = Vector(out) if out is not None else Vector((p.x, p.y, 0.0))
    n = (n - t * n.dot(t)).normalized()
    along = (t * 0.55 + n.cross(t) * (0.85 * way)).normalized()
    leaf_piece(im, p + n * 0.0004, along, n, length, wide, mat, curl=curl)


def blossom(P, petals, hearts, centre, normal, radius, count=5, turn=0.0):
    """A blossom: petals about a heart that is its own light."""
    c, n = Vector(centre), Vector(normal).normalized()
    ref = Vector((0, 0, 1)) if abs(n.z) < 0.9 else Vector((1, 0, 0))
    u = (ref - n * ref.dot(n)).normalized()
    v = n.cross(u)
    for k in range(count):
        a = turn + 2 * math.pi * k / count
        d = u * math.cos(a) + v * math.sin(a)
        leaf_piece(petals, c + d * (radius * 0.10) + n * (0.0002 * (k + 1)), d, n, radius * 0.94, radius * 0.40, P.m("bloom"), ridge=0.32, curl=0.30,
                   rows=6)
    K.bead(hearts, c + n * (radius * 0.22), radius * 0.34, P.m("rune"), seg=8)


def drop(im, centre, normal, long, short, mat, up=(0, 0, 1), rows=4, seg=12):
    """A smooth oval stone (a dewdrop) on a face: `long` along `up`, `short` across."""
    c, n = Vector(centre), Vector(normal).normalized()
    u = Vector(up)
    u = (u - n * u.dot(n)).normalized()
    v = n.cross(u)
    rings = []
    for i in range(rows):
        a = (math.pi / 2) * i / rows
        rings.append(im.add([c + u * (long * math.cos(a) * math.cos(2 * math.pi * k / seg)) + v * (short * math.cos(a) * math.sin(2 * math.pi * k / seg))
                             + n * (short * 0.85 * math.sin(a)) for k in range(seg)]))
    for r0, r1 in zip(rings, rings[1:]):
        im.bridge(r0, r1, mat)
    im.fan(rings[-1], c + n * (short * 0.85), mat)
    im.cap(list(reversed(rings[0])), mat)


def drops(im, x, z, depth, long, short, mat, up=(0, 0, 1)):
    """A dewdrop on the front and the back of a part `depth` thick at (x, z)."""
    for face in (-1, 1):
        drop(im, (x, face * depth, z), (0, face, 0), long, short, mat, up=up)


def bud(im, z_top, length, radius, mat, squash=0.82, seg=20, tip=0.0, matrix=None):
    """A closed bud hanging down from z_top: a neck, a swell, a point; `tip` cuts its point off (a share of its
    length) for a blossom to open there."""
    profile = [(0.0, 0.0)]
    rows = 12
    for i in range(1, rows + 1):
        u = i / rows
        if u > 1 - tip:
            break
        r = radius * (0.34 + 0.66 * math.sin(math.pi * min(u / 0.46, 1.0) / 2) ** 1.5) if u < 0.46 else radius * max(1 - ((u - 0.46) / 0.54) ** 1.9, 0.0) ** 0.72
        profile.append((max(r, 0.0), -length * u))
    if profile[-1][0] > 1e-6:
        profile.append((0.0, profile[-1][1]))
    profile[1] = (radius * 0.34, profile[1][1])
    profile.insert(1, (radius * 0.34, 0.0))
    K.lathe(im, profile, seg=seg, mat=mat, axis_matrix=(matrix or Matrix.Identity(4)) @ MOVE(0, 0, z_top) @ Matrix.Diagonal((1.0, squash, 1.0, 1.0)))


# ------------------------------------------------------------------------------------------------ blades

BLADES = {   # the swell (of the root's half width) and its place, the tip's lean to the edge's side, the vein's half width
    "longsword": dict(swell=1.20, at=0.66, lean=0.45, vein=0.0030, root=0.76),
    "dagger": dict(swell=1.22, at=0.56, lean=0.40, vein=0.0022, root=0.78),
    "greatsword": dict(swell=1.18, at=0.68, lean=0.42, vein=0.0042, root=0.76),
    "zweihander": dict(swell=1.24, at=0.70, lean=0.40, vein=0.0036, root=0.84),
    "rapier": dict(swell=1.16, at=0.58, lean=0.30, vein=0.0, root=0.90),
}


def blade_lines(kind, spec):
    """(outline(s) -> (left x, right x), half(s), mid(s)) of the leaf blade."""
    b = BLADES[kind]
    h0 = spec["half"][0]

    def half(s):
        start = 0.178 if kind == "zweihander" else 0.0
        if kind == "zweihander" and s < start:
            if s < 0.120:
                return h0 * 0.56                                                            # the stem to grip above the guard
            if s < 0.165:
                return h0 * (0.56 + (1.62 - 0.56) * ((s - 0.120) / 0.045) ** 1.7)           # a thorn's lower edge, out and up
            return h0 * (1.62 + (b["root"] - 1.62) * ((s - 0.165) / 0.013))                 # cut back under its point
        if s <= b["at"]:
            return h0 * (b["root"] + (b["swell"] - b["root"]) * smoothstep(start, b["at"], s))
        u = (s - b["at"]) / (1 - b["at"])
        return h0 * b["swell"] * max(1 - u ** 1.8, 0.0) ** 0.80

    def mid(s):
        return h0 * (b["lean"] * smoothstep(b["at"] - 0.12, 1.0, s) ** 1.5 - 0.07 * math.sin(math.pi * s))

    def outline(s):
        h, c = half(s), mid(s)
        return c - h, c + h
    return outline, half, mid


CURVE = 1.8       # how round the blades' faces are (forge.blade)


def blade_face(kind, spec):
    """y(s, dx): how far the blade's flat stands from its middle plane at the share s, dx from its middle line (as
    forge.blade grinds it)."""
    b = BLADES[kind]
    _, half, _ = blade_lines(kind, spec)
    t0, t1 = spec["thick"]
    point = 1 - b["at"]

    def y(s, dx):
        h = max(half(s), 0.0004)
        t = (t0 + (t1 - t0) * s) * (1 - 0.75 * smoothstep(1 - point, 1.0, s))
        bevel = min(0.0058 * max(1.0, h / 0.0325) ** 0.7, h * 0.42)
        tb = t * 0.21
        f = min(b["vein"], max(h - bevel - 0.0015, 0.0))
        a = abs(dx)
        if a <= f:
            return t / 2
        if a <= h - bevel:
            return tb + (t / 2 - tb) * (1 - ((a - f) / max(h - bevel - f, 1e-6)) ** CURVE)
        return tb * max(h - a, 0.0) / bevel
    return y


def blade(P, kind, spec):
    """long-blade, short-blade, heavy-blade, thin-blade: a leaf blade, narrow at its root, swelling, its tip leaning to
    the edge's side, a vein down its middle. Side veins; the veins gilded; a tendril up the vein with leaves sprouting;
    blossoms on the tendril."""
    tier, b = P.tier, BLADES[kind]
    length, thick = spec["blade"], spec["thick"]
    outline, half, mid = blade_lines(kind, spec)
    face_y = blade_face(kind, spec)
    vein = P.m("inlay") if tier >= 2 else P.m("deep")
    im = P.piece("blade", 12.0)
    if kind == "rapier":
        rib = P.m("inlay") if tier >= 2 else P.m("body")
        F.leaf(im, length, outline, thick, (P.m("body"), P.m("edge"), rib), rib=0.0016 if tier >= 1 else 0.0, point=1 - b["at"], bevel=0.34, rows=64)
    else:
        F.blade(im, length, None, thick, (P.m("body"), P.m("edge"), vein), fuller=(b["vein"], 0.60, 0.93), outline=outline, point=1 - b["at"],
                start=0.20 if kind == "zweihander" else 0.03, dense=((0.10, 0.20),) if kind == "zweihander" else (), curve=CURVE)
    o = spec["orn"]
    first = 0.24 if kind == "zweihander" else 0.10

    def on(s, dx, face, out=0.0003):
        return Vector((mid(s) + dx, face * (face_y(s, dx) + out), s * length))
    if tier >= 1 and kind != "rapier":
        # The leaf's side veins: fine lines from the middle vein out and up toward the edges.
        veins = P.piece("veins")
        mat = P.m("inlay") if tier >= 2 else P.m("edge")
        count = 4 if length > 0.5 else 3
        for i in range(count):
            s0 = first + 0.06 + (b["at"] - first - 0.04) * i / count
            for sign in (-1, 1):
                for face in (-1, 1):
                    pts = []
                    for q in range(7):
                        u = q / 6
                        s = s0 + (0.085 if length > 0.5 else 0.14) * u ** 0.85
                        reach = half(s) - min(0.0058 * max(1.0, half(s) / 0.0325) ** 0.7, half(s) * 0.42) - 0.0012
                        pts.append(on(s, sign * (b["vein"] + 0.0008 + (reach - b["vein"] - 0.0008) * u), face))
                    K.tube(veins, pts, [0.0019 * (0.6 + 0.4 * o) * (1 - 0.50 * q / 6) for q in range(7)], seg=8, mat=mat, reference=(0, 1, 0),
                           flat=0.50)
    if tier >= 3:
        # A tendril climbs the vein from the guard, swaying; leaves sprout from it.
        reach = (0.34 if tier < 4 else 0.52) if length > 0.5 else 0.50
        tendril, leaves = P.piece("tendril"), P.piece("leaves", 18.0)
        sway = half(first) * (0.30 if kind != "rapier" else 0.0)
        for face in (-1, 1):
            pts = []
            n = 36
            for q in range(n + 1):
                u = q / n
                s = first - 0.085 + (reach - first + 0.085) * u if kind == "zweihander" else 0.005 + (reach - 0.005) * u
                dx = sway * math.sin(2 * math.pi * 1.5 * u) * (1 - 0.35 * u) * face
                pts.append(on(max(s, 0.0), dx, face, out=0.0010))
            vine(tendril, pts, 0.0016 * (0.7 + 0.3 * o), P.m("accent"), taper=0.30)
            if kind != "rapier":
                for k, q in enumerate((5, 12, 19, 26, 32)):
                    way = 1 if k % 2 else -1
                    sprout(leaves, pts, q, (0.030 - 0.003 * k) * o, (0.0090 - 0.0008 * k) * o, P.m("accent"), way=way * face, out=(0, face, 0), curl=0.22)
    if tier >= 4:
        petals, hearts = P.piece("blossoms", 18.0), P.piece("blossom-hearts")
        marks = (0.30, 0.62, 0.94) if kind != "rapier" else (0.35, 0.70, 0.97)
        for face in (-1, 1):
            for k, u in enumerate(marks):
                s = first - 0.085 + (reach - first + 0.085) * u if kind == "zweihander" else 0.005 + (reach - 0.005) * u
                dx = sway * math.sin(2 * math.pi * 1.5 * u) * (1 - 0.35 * u) * face
                blossom(P, petals, hearts, on(s, dx, face, out=0.0022), (0, face, 0), (0.0105 - 0.0012 * k) * (0.6 + 0.4 * o), turn=0.5 * k)


# ------------------------------------------------------------------------------------------------ crossguards

GUARDS = {   # the crescent's rise at its tips, its thickness in the middle and at the tips, how deep it is for its thickness
    "longsword": dict(rise=0.030, mid=0.0088, tip=0.0034, depth=1.45),
    "dagger": dict(rise=0.018, mid=0.0068, tip=0.0028, depth=1.40),
    "greatsword": dict(rise=0.040, mid=0.0104, tip=0.0038, depth=1.50),
    "zweihander": dict(rise=0.044, mid=0.0100, tip=0.0036, depth=1.50),
    "rapier": dict(rise=0.022, mid=0.0060, tip=0.0026, depth=1.40),
}


def crossguard(P, kind, spec):
    """A thin crescent, its tips swept up toward the blade, about a smooth boss. A leaf laid along each wing; the
    leaves gilded, gold leaf tips and an oval green stone; leaves sprouting up the blade and tendrils curling under
    the wings; gold leaf wings and blossoms."""
    tier, g = P.tier, GUARDS[kind]
    span, o, gz = spec["span"], spec["orn"], spec["gz"]
    body, trim, green = P.m("metal"), P.m("trim"), P.m("accent")
    bt = spec["thick"][0] / 2
    root = spec["half"][0] * BLADES[kind]["root"] * (0.56 / 0.84 if kind == "zweihander" else 1.0)

    def line(x):
        return gz + g["rise"] * (abs(x) / span) ** 1.7

    def radius(x):
        return g["tip"] + (g["mid"] - g["tip"]) * (1 - (abs(x) / span) ** 1.3)
    n = 44
    pts = [(span * (-1 + 2 * i / n), 0.0, line(span * (-1 + 2 * i / n))) for i in range(n + 1)]
    radii = [radius(p[0]) for p in pts]
    for sign in (-1, 1):                              # the tips run out to points, still rising
        end = (sign * (span + 0.011 * o), 0.0, line(span) + 0.011 * o * g["rise"] * 1.7 / span * 1.25)
        if sign < 0:
            pts.insert(0, end)
            radii.insert(0, 0.0010)
        else:
            pts.append(end)
            radii.append(0.0010)
    K.tube(P.piece("crescent", 40.0), pts, radii, seg=12, mat=body, reference=(0, 1, 0), flat=g["depth"])
    bx, by, bz = root + 0.0065, bt + 0.0052, g["mid"] + 0.0042
    F.ball(P.piece("boss", 40.0), (0.0, 0.0, gz), 1.0, body, seg=24, rows=10, matrix=Matrix.Diagonal((bx, by, bz, 1.0)))
    if kind == "rapier":
        # A vine of steel from the wing down beside the grip: the knuckle's guard.
        x0 = span * 0.78
        low = spec["grip_top"] - spec["grip"] - 0.004
        bow = K.curve_points([(x0, 0.0, line(x0) - 0.002), (x0 + 0.014, 0.0, gz - 0.030), (x0 + 0.006, 0.0, (gz + low) / 2 - 0.006),
                              (x0 - 0.020, 0.0, low + 0.016), (x0 - 0.040, 0.0, low + 0.006), (x0 - 0.046, 0.0, low + 0.018)], 34)
        vine(P.piece("bow", 40.0), [Vector(p) for p in bow], 0.0040, body if tier < 2 else trim, taper=0.40, seg=10)
        if tier >= 3:
            leaves = P.piece("bow-leaves", 18.0)
            bow = [Vector(p) for p in bow]
            for k, q in enumerate((8, 15, 22)):
                for face in (-1, 1):
                    sprout(leaves, bow, q, 0.022, 0.0068, green, way=(1 if k % 2 else -1) * face, out=(0, face, 0), curl=0.25)
    if tier >= 1:
        # A leaf laid along each wing, front and back.
        im = P.piece("wing-leaves")
        mat = P.m("metal.edge") if tier < 2 else trim
        for sign in (-1, 1):
            for face in (-1, 1):
                rib, wide = [], []
                for q in range(15):
                    u = q / 14
                    x = sign * span * (0.24 + 0.66 * u)
                    rib.append((x, face * (radius(x) * g["depth"] + 0.0001), line(x)))
                    wide.append(max(radius(x) * 0.78 * math.sin(math.pi * u ** 0.8) ** 0.8, 0.0004))
                K.tube(im, rib, wide, seg=8, mat=mat, reference=(0, 1, 0), flat=0.42)
    if tier >= 2:
        tips = P.piece("leaf-tips", 18.0)
        for sign in (-1, 1):
            at = Vector((sign * (span - 0.004 * o), 0.0, line(span) - 0.004 * o))
            leaf_piece(tips, at, (sign * 0.62, 0.0, 0.78), (0, -1, 0), 0.040 * o, 0.0098 * o, trim, ridge=0.30, both=True, lift=0.0)
        stone = P.piece("stone")
        size = 0.55 + 0.45 * o
        drops(stone, 0.0, gz, by - 0.0006, 0.0088 * size, 0.0058 * size, P.m("gem"), up=(1, 0, 0))
    if tier >= 3:
        # Leaves sprout up the blade's faces; a tendril curls under each wing.
        leaves, curls = P.piece("sprouts", 18.0), P.piece("tendrils")
        for face in (-1, 1):
            for sign in (-1, 1):
                leaf_piece(leaves, (sign * root * 0.30, face * (bt + 0.0006), gz + bz * 0.55), (sign * 0.36, 0.0, 1.0), (0, face, 0),
                           0.052 * o, 0.0100 * o, green, curl=0.10)
        for sign in (-1, 1):
            cx, cz = sign * span * 0.60, line(span * 0.60) - radius(span * 0.60) - 0.0125 * o
            spiral = []
            for q in range(31):
                u = q / 30
                a = math.pi / 2 + sign * 2 * math.pi * 1.35 * u
                r = 0.0120 * o * (1 - 0.72 * u)
                spiral.append(Vector((cx + r * math.cos(a), 0.0, cz + r * math.sin(a))))
            vine(curls, spiral, 0.0019 * (0.6 + 0.4 * o), green, taper=0.40)
    if tier >= 4:
        # Gold leaf wings fan up between the blade and the crescent; a blossom at each wing's root.
        wings = P.piece("leaf-wings", 18.0)
        petals, hearts = P.piece("blossoms", 18.0), P.piece("blossom-hearts")
        for sign in (-1, 1):
            x0 = sign * (root + 0.0050)
            for k, (angle, long, wide) in enumerate(((24.0, 0.112, 0.0130), (42.0, 0.090, 0.0122), (62.0, 0.064, 0.0105))):
                a = math.radians(angle)
                # each leaf a little behind the last, so they fan like feathers
                leaf_piece(wings, (x0, 0.0010 * k, gz + 0.002), (sign * math.sin(a), 0.0, math.cos(a)), (0, -1, 0), long * o, wide * o, trim,
                           ridge=0.30, both=True, lift=0.0, bend=0.06 * sign, rows=10)
            for face in (-1, 1):
                blossom(P, petals, hearts, (sign * (bx - 0.002), face * (by * 0.62 + 0.0012), gz + bz * 0.25), (sign * 0.35, face, 0.2),
                        0.0100 * (0.55 + 0.45 * o), turn=0.6)


# ------------------------------------------------------------------------------------------------ sword handles

def sword_handle(P, kind, spec):
    """short-handle and medium-handle on a blade: a slim waisted grip and a bud for a pommel. The living vine winds
    the grip between two collars; the collars gilded, gold sepals on the bud and an oval green stone; leaves sprout
    from the vine and under the sepals; the bud opens to a blossom."""
    tier, k = P.tier, spec["pommel"]
    top, length, rx, ry = spec["grip_top"], spec["grip"], spec["rx"], spec["ry"]
    metal, trim, green = P.m("metal"), P.m("trim"), P.m("accent")
    oval = ry / rx

    def r_at(z):
        u = min(max((top - z) / length, 0.0), 1.0)
        return rx * 0.92 * (1 - 0.075 * math.sin(math.pi * u))
    F.rod(P.piece("grip", 40.0), [(top - length * i / 12, r_at(top - length * i / 12)) for i in range(13)], P.m("hold"), seg=24, oval=oval)
    collar = P.m("metal.edge") if tier < 2 else trim
    if tier >= 1:
        im = P.piece("collars")
        F.ring_band(im, top - 0.0065, r_at(top) + 0.0018, r_at(top) * oval + 0.0018, 0.0070, collar)
        F.ring_band(im, top - length + 0.0040, r_at(top) + 0.0014, r_at(top) * oval + 0.0014, 0.0070, collar)
        if spec.get("two"):
            z = spec["hand"] - 0.070
            F.ring_band(im, z, r_at(z) + 0.0020, r_at(z) * oval + 0.0020, 0.0070, collar)
        # The living vine.
        high, low = top - 0.012, top - length + 0.010
        pts = helix(high, low, (high - low) / 0.034, lambda z: r_at(z) + 0.0008, phase=0.6, oval=oval)
        vine(P.piece("vine"), pts, 0.0015, green, taper=0.75)
        if tier >= 3:
            leaves = P.piece("vine-leaves", 18.0)
            step = max(len(pts) // (4 if length < 0.2 else 7), 1)
            for j, q in enumerate(range(step // 2, len(pts) - 2, step)):
                sprout(leaves, pts, q, 0.0170, 0.0052, green, way=1 if j % 2 else -1, curl=0.16)
    bud_end(P, "pommel", k, MOVE(0, 0, top - length + 0.0045))


def bud_end(P, name, k, matrix, squash=0.84):
    """A bud closing an end (a pommel, a haft's butt, a staff's end), hanging down from the matrix's origin. Gold
    sepals and an oval green stone; green leaves under the sepals; the bud opens to a blossom about a heart of light."""
    tier = P.tier
    metal, trim, green = P.m("metal"), P.m("trim"), P.m("accent")
    long, radius = 0.050 * k, (0.0168, 0.0172, 0.0178, 0.0178, 0.0186)[tier] * k
    made = []

    def piece(part, sharp=28.0):
        made.append((IM(part), part, sharp))
        return made[-1][0]
    bud(piece("bud", 40.0), 0.0, long, radius, metal, squash=squash, tip=0.22 if tier >= 4 else 0.0)
    swell = -long * 0.46
    if tier >= 2:
        sepals = piece("sepals", 18.0)
        for i in range(4):
            a = math.radians(45.0 + 90.0 * i)
            d = Vector((math.cos(a), squash * math.sin(a), 0.0))
            n = Vector((math.cos(a), math.sin(a) / squash, 0.0)).normalized()
            along = Vector((d.x * radius * 0.60, d.y * radius * 0.60, -long * 0.44)).normalized()
            leaf_piece(sepals, Vector((d.x * radius * 0.40, d.y * radius * 0.40, -long * 0.03)) + n * 0.0012, along, n,
                       long * (0.52 if tier < 3 else 0.62), 0.0082 * k, trim, curl=0.10, ridge=0.30)
        stones = piece("stone")
        for face in (-1, 1):
            drop(stones, (0.0, face * (radius * squash - 0.0006), swell - 0.0030 * k), (0, face, 0), 0.0086 * k, 0.0054 * k, P.m("gem"))
    if tier >= 3:
        leaves = piece("leaves", 18.0)
        for i in range(4):
            a = math.radians(90.0 * i)
            d = Vector((math.cos(a), squash * math.sin(a), 0.0))
            n = Vector((math.cos(a), math.sin(a) / squash, 0.0)).normalized()
            leaf_piece(leaves, Vector((d.x * radius * 0.42, d.y * radius * 0.42, -0.001)), (n * 0.62 + Vector((0, 0, -0.78))).normalized(), n,
                       0.034 * k, 0.0086 * k, green, curl=0.30)
    if tier >= 4:
        petals, hearts = piece("blossom", 18.0), piece("heart")
        z_open = -long * 0.78
        for i in range(5):
            a = math.radians(72.0 * i + 18.0)
            d = Vector((math.cos(a), squash * math.sin(a), 0.0))
            leaf_piece(petals, Vector((d.x * radius * 0.30, d.y * radius * 0.30, z_open + 0.002)), (d * 0.62 + Vector((0, 0, -0.78))).normalized(),
                       (d * 0.78 + Vector((0, 0, 0.62))).normalized(), 0.030 * k, 0.0100 * k, P.m("bloom"), curl=0.32, ridge=0.30, both=True)
        K.bead(hearts, (0.0, 0.0, z_open - 0.0060 * k), 0.0090 * k, P.m("rune"), seg=10)
    for im, part, sharp in made:
        P.piece(name if part == "bud" else f"{name}-{part}", sharp).merge(im, matrix)


def profile_radius(profile):
    """r(z) of a lathe's profile [(r, z)] with z rising."""
    def at(z):
        for (r0, z0), (r1, z1) in zip(profile, profile[1:]):
            if z <= z1:
                return r0 + (r1 - r0) * min(max((z - z0) / max(z1 - z0, 1e-9), 0.0), 1.0)
        return profile[-1][0]
    return at


# ------------------------------------------------------------------------------------------------ hafts and their ends

def haft(P, kind, spec):
    """medium-handle and long-handle (and short-handle under a blunt head): a stem thinning toward the head, a smooth
    leather sleeve under the hands. The living vine winds it between two collars; the collars gilded, a gold leaf down
    each face under the head and an oval green stone; leaves sprout from the vine; blossoms."""
    tier, r, top, butt = P.tier, spec["r"], spec["top"], spec["butt"]
    oval = 1.0 if spec["family"] == "spear" else 0.92
    trim, green = P.m("trim"), P.m("accent")
    collar = P.m("metal.edge") if tier < 2 else trim
    seat = top - spec.get("seat", 0.004)

    def r_at(z):
        return r * (1.0 - 0.06 * min(max((z - butt) / (seat - butt), 0.0), 1.0))
    F.rod(P.piece("shaft", 40.0), [(butt, r * 0.97)] + [(butt + (seat - butt) * i / 8, r_at(butt + (seat - butt) * i / 8)) for i in range(1, 9)],
          P.m("body"), seg=24, oval=oval)
    high = 0.066
    low = max((spec["hand2"] if spec.get("two") else 0.0) - 0.066, butt + 0.030)
    F.rod(P.piece("sleeve", 40.0), [(high, r + 0.0006), (high - 0.004, r + 0.0019), (low + 0.004, r + 0.0019), (low, r + 0.0006)], P.m("wrap"),
          seg=24, oval=oval)
    socket_low = top - spec["socket"]
    room = socket_low - high - 0.02
    if tier >= 1:
        im = P.piece("collars")
        F.ring_band(im, high + 0.004, r + 0.0030, r * oval + 0.0030, 0.0075, collar)
        F.ring_band(im, low - 0.004, r + 0.0030, r * oval + 0.0030, 0.0075, collar)
        # The living vine, from the sleeve's foot to the head.
        z0, z1 = low + 0.006, socket_low - 0.010
        pitch = 0.062 if z1 - z0 > 0.6 else 0.046

        def wound(z):
            return (r + 0.0028) if z < high - 0.002 else (r + 0.0040) if z < high + 0.010 else r_at(z) + 0.0009
        pts = helix(z0, z1, (z1 - z0) / pitch, wound, phase=0.4, oval=oval)
        vine(P.piece("vine"), pts, 0.0024, green, taper=0.70)
        free = [q for q, p in enumerate(pts) if p.z > high + 0.030 and q < len(pts) - 3]
        if tier >= 3 and free:
            leaves = P.piece("vine-leaves", 18.0)
            count = min(max(round((z1 - high) / 0.085), 2), 12)
            for j in range(count):
                q = free[int((j + 0.5) * len(free) / count)]
                sprout(leaves, pts, q, 0.024, 0.0072, green, way=1 if j % 2 else -1, curl=0.20)
        if tier >= 4 and free:
            petals, hearts = P.piece("blossoms", 18.0), P.piece("blossom-hearts")
            count = min(max(round((z1 - high) / 0.17), 2), 6)
            for j in range(count):
                q = free[int((j + 0.82) * len(free) / (count + 0.4))]
                n = Vector((pts[q].x, pts[q].y / (oval * oval), 0.0)).normalized()
                blossom(P, petals, hearts, pts[q] + n * 0.0024, n, 0.0100, turn=0.7 * j)
    if tier >= 2 and spec["family"] != "flail" and room > 0.09:
        im = P.piece("leaf-langets", 18.0)
        long = min(0.120 if spec.get("two") or spec["family"] == "spear" else 0.080, room * 0.62)
        for face in (-1, 1):
            leaf_piece(im, (0.0, face * (r_at(socket_low) * oval + 0.0005), socket_low + 0.006), (0, 0, -1), (0, face, 0), long, 0.0078, trim,
                       ridge=0.30, curl=0.04)
    if tier >= 2:
        drops(P.piece("stones"), 0.0, high + 0.004, r * oval + 0.0036, 0.0056, 0.0040, P.m("gem"), up=(1, 0, 0))


def butt_cap(P, kind, spec):
    """pommel on a hafted weapon: a sleeve over the haft's butt and a bud, as the swords' pommel."""
    tier, r = P.tier, spec["r"]
    k = 1.12 if spec.get("two") else 0.84 if spec.get("small") or spec["family"] == "flail" else 0.94
    oval = 1.0 if spec["family"] == "spear" else 0.92
    F.rod(P.piece("sleeve", 40.0), [(0.030, r + 0.0018), (0.026, r + 0.0032), (0.004, r + 0.0032), (-0.001, r + 0.0014)],
          P.m("metal") if tier < 2 else P.m("trim"), seg=24, oval=oval)
    bud_end(P, "bud", k, MOVE(0, 0, 0.0008))


# ------------------------------------------------------------------------------------------------ axe heads

def axe_head(P, kind, spec):
    """axe-head: one sweeping crescent like a leaf on a narrow neck, its upper horn above the haft's top, a small leaf
    for its back. Veins fan over the blade and bands close the eye; the veins gilded and an oval green stone on the
    eye; leaves over the cheek and a tendril on the eye's top; gold leaf wings behind and a blossom on the cheek."""
    import rt
    tier, k, r, eye_len = P.tier, spec["head"], spec["r"], spec["socket"]
    body, edge, trim, green = P.m("body"), P.m("edge"), P.m("trim"), P.m("accent")
    collar = edge if tier < 2 else trim
    rx, ry = r + 0.0074, r * 0.92 + 0.0062
    F.rod(P.piece("eye", 40.0), [(-eye_len, rx * 0.90), (-eye_len + 0.008, rx), (-0.004, rx), (0.007, rx * 0.86), (0.017, rx * 0.54),
                                 (0.025, rx * 0.20), (0.028, rx * 0.04)], body, seg=28, oval=ry / rx)
    lower = rt._sampled([(0.008, -0.074), (0.040, -0.068), (0.070, -0.080), (0.098, -0.112), (0.110, -0.168)], k)
    upper = rt._sampled([(0.008, -0.014), (0.044, 0.000), (0.080, 0.026), (0.110, 0.066), (0.124, 0.118)], k)
    thick = Curve1([(0.0, 0.0200 * k), (0.30, 0.0110 * k), (1.0, 0.0068 * k)])
    point, half = F.axe_blade(P.piece("blade", 30.0), lower, upper, 0.034 * k, thick, (body, edge))
    if tier < 4:
        leaf_piece(P.piece("back-leaf", 18.0), (-rx + 0.004, 0.0, -0.046 * k), (-0.86, 0.0, 0.50), (0, -1, 0), 0.070 * k, 0.0170 * k, body, ridge=0.34,
                   both=True, lift=0.0, thick=0.0030 * k)
    if tier >= 1:
        bands = P.piece("bands")
        F.ring_band(bands, -eye_len + 0.010, rx + 0.0006, ry + 0.0006, 0.0080, collar)
        F.ring_band(bands, -0.004, rx + 0.0006, ry + 0.0006, 0.0080, collar)
        veins = P.piece("veins")
        mat = P.m("inlay") if tier >= 2 else edge
        for v0 in (0.20, 0.50, 0.80):
            for face in (-1, 1):
                pts = []
                for q in range(15):
                    u = 0.16 + 0.68 * q / 14
                    v = 0.5 + (v0 - 0.5) * (0.50 + 0.50 * (q / 14) ** 0.8)
                    x, z = point(u, v)
                    pts.append((x, face * (half(u, v) + 0.0003), z))
                K.tube(veins, pts, [0.0020 * k * (1 - 0.45 * q / 14) for q in range(15)], seg=8, mat=mat, reference=(0, 1, 0), flat=0.50)
    if tier >= 2:
        drops(P.piece("stone"), 0.0, -eye_len * 0.52, ry - 0.0002, 0.0092 * (0.6 + 0.4 * k), 0.0060 * (0.6 + 0.4 * k), P.m("gem"))
    if tier >= 3:
        leaves = P.piece("cheek-leaves", 18.0)
        for face in (-1, 1):
            for v0, v1 in ((0.38, 0.14), (0.62, 0.86)):
                x, z = point(0.07, v0)
                x1, z1 = point(0.50, v1)
                leaf_piece(leaves, (x, face * (half(0.07, v0) + 0.0008), z), (x1 - x, 0.0, z1 - z), (0, face, 0), 0.062 * k, 0.0130 * k, green, curl=0.10)
        spiral = []
        for q in range(29):
            u = q / 28
            a = -math.pi / 2 - 2 * math.pi * 1.30 * u
            rr = 0.0135 * k * (1 - 0.70 * u)
            spiral.append(Vector((-0.0135 * k + rr * math.cos(a) + 0.0135 * k * 0.0, 0.0, 0.026 + 0.0135 * k + rr * math.sin(a))))
        vine(P.piece("tendril"), spiral, 0.0022 * (0.6 + 0.4 * k), green, taper=0.40)
    if tier >= 4:
        wings = P.piece("leaf-wings", 18.0)
        for j, (angle, long, wide) in enumerate(((14.0, 0.104, 0.0150), (40.0, 0.088, 0.0140), (66.0, 0.064, 0.0118))):
            a = math.radians(angle)
            leaf_piece(wings, (-rx + 0.004, 0.0012 * j, -0.050 * k + 0.008 * j * k), (-math.cos(a), 0.0, math.sin(a)), (0, -1, 0), long * k, wide * k, trim,
                       ridge=0.30, both=True, lift=0.0, bend=0.05, rows=10)
        petals, hearts = P.piece("blossoms", 18.0), P.piece("blossom-hearts")
        x, z = point(0.36, 0.50)
        for face in (-1, 1):
            blossom(P, petals, hearts, (x, face * (half(0.36, 0.50) + 0.0024), z), (0, face, 0), 0.0170 * k, turn=0.3)


# ------------------------------------------------------------------------------------------------ blunt heads

def blunt_head(P, kind, spec):
    """blunt-head: the mace's bud of six petals, the greathammer's barrel, the greatclub's thorned burl, the flail's
    thorned pod on its chain."""
    {"mace": _mace, "hammer": _hammer, "knob": _knob, "flail": _flail}[spec["family"]](P, spec)


def fin(im, stations, thick_root, thick_edge, mat, edge=None, lip=0.006, count=6):
    """A leaf-shaped flange standing out from a core in the XZ plane: stations (z, its foot's radius, its outer line's
    radius) from the bottom to the top, so it can end in a point; a strip `lip` wide in `edge` along the outer line. No
    thicker at its foot than `count` of them about the axis have room for."""
    edge = edge or mat
    rings = []
    for z, root, r in stations:
        reach = max(r - root, 0.0006)
        inner = root + reach - min(lip, reach * 0.5)
        foot = min(thick_root, 2 * root * math.tan(math.pi / count) * 0.94)
        rim = min(thick_edge, foot)
        mid = foot + (rim - foot) * (inner - root) / reach
        rings.append(im.add([Vector((root, foot / 2, z)), Vector((inner, mid / 2, z)), Vector((root + reach, rim / 2, z)),
                             Vector((root + reach, -rim / 2, z)), Vector((inner, -mid / 2, z)), Vector((root, -foot / 2, z))]))
    for r0, r1 in zip(rings, rings[1:]):
        im.bridge(r0, r1, mat, True, [mat, edge, edge, edge, mat, mat])
    low, high = rings[0], rings[-1]
    im.face([low[5], low[4], low[1], low[0]], mat)
    im.face([low[4], low[3], low[2], low[1]], mat)
    im.face([high[0], high[1], high[4], high[5]], mat)
    im.face([high[1], high[2], high[3], high[4]], mat)


def _mace(P, spec):
    tier, r = P.tier, spec["r"]
    body, edge, trim, green = P.m("body"), P.m("edge"), P.m("trim"), P.m("accent")
    collar = edge if tier < 2 else trim
    opened = tier >= 4
    core = [(r + 0.0032, -0.050), (r + 0.0062, -0.044), (r + 0.0062, -0.026), (0.0200, -0.012), (0.0270, 0.008), (0.0305, 0.034), (0.0300, 0.062),
            (0.0262, 0.090), (0.0205, 0.116)]
    core += [(0.0140, 0.128), (0.0070, 0.134)] if opened else [(0.0168, 0.134), (0.0150, 0.152), (0.0130, 0.168), (0.0092, 0.180)]
    K.lathe(P.piece("core", 40.0), core + [(0.0, 0.136 if opened else 0.192)], seg=24, mat=body)
    # Six leaves standing about the core as its flanges: closed to a point; at the last step their tips curl open.
    if opened:
        outer = K.curve_points([(0.0175, -0.018), (0.0340, -0.004), (0.0500, 0.020), (0.0590, 0.048), (0.0570, 0.078), (0.0480, 0.102),
                                (0.0420, 0.120), (0.0425, 0.136), (0.0500, 0.150), (0.0600, 0.158)], 34)
        foot = profile_radius([(0.0140, -0.020), (0.0140, 0.100), (0.0230, 0.122), (0.0370, 0.140), (0.0500, 0.152), (0.0594, 0.158)])
    else:
        outer = K.curve_points([(0.0175, -0.018), (0.0340, -0.004), (0.0500, 0.020), (0.0590, 0.048), (0.0570, 0.078), (0.0470, 0.104),
                                (0.0350, 0.128), (0.0250, 0.148), (0.0180, 0.164), (0.0120, 0.176)], 34)
        foot = profile_radius([(0.0140, -0.020), (0.0140, 0.130), (0.0114, 0.176)])
    petal = IM("petal")
    fin(petal, [(z, foot(z), rr) for rr, z in outer], 0.0150, 0.0030, body, edge=edge if tier < 2 else trim, lip=0.0065)
    petals = P.piece("petals", 30.0)
    for i in range(6):
        petals.merge(petal, ROT("Z", 60.0 * i))
    if tier >= 1:
        F.ring_band(P.piece("bands"), -0.036, r + 0.0070, r + 0.0070, 0.0080, collar)
    radius = profile_radius(core)
    if tier >= 2:
        stones = P.piece("stones")
        for i in range(6):
            a = math.radians(30.0 + 60.0 * i)
            n = Vector((math.cos(a), math.sin(a), 0.0))
            drop(stones, n * (radius(0.050) - 0.0006) + Vector((0, 0, 0.050)), n, 0.0100, 0.0062, P.m("gem"))
    if tier >= 3:
        leaves = P.piece("sepals", 18.0)
        for i in range(6):
            a = math.radians(30.0 + 60.0 * i)
            n = Vector((math.cos(a), math.sin(a), 0.0))
            leaf_piece(leaves, n * (r + 0.0070) + Vector((0, 0, -0.030)), n * 0.55 + Vector((0, 0, 0.84)), n, 0.052, 0.0110, green, curl=0.22)
    if opened:
        blossom(P, P.piece("blossom", 18.0), P.piece("heart"), (0.0, 0.0, 0.1365), (0, 0, 1), 0.0300, count=6, turn=0.52)


def _hammer(P, spec):
    import rt
    tier, r = P.tier, spec["r"]
    body, edge, trim, green = P.m("body"), P.m("edge"), P.m("trim"), P.m("accent")
    collar = edge if tier < 2 else trim
    cz, long, fat, waist = -0.066, 0.140, 0.0500, 0.0390
    # A barrel across the haft, its faces domed, swelling behind each face, a waist where the haft passes.
    half = K.curve_points([(0.0120, -long - 0.0100), (0.0270, -long - 0.0074), (0.0400, -long - 0.0008), (0.0480, -long + 0.0110), (fat, -long + 0.0280),
                           (0.0468, -long + 0.0470), (0.0418, -long + 0.0660), (waist + 0.0006, -long + 0.0880), (waist, -long + 0.1150),
                           (waist, -0.0040)], 34)
    profile = [(0.0, -long - 0.0106)] + half
    profile = profile + [(rr, -z) for rr, z in reversed(profile)]
    K.lathe(P.piece("barrel", 40.0), profile, seg=32, mat=body, axis_matrix=MOVE(0, 0, cz) @ ROT("Y", 90))
    rt._collar(P, spec, -0.170, cz - waist + 0.004, extra=0.0070)
    K.lathe(P.piece("top", 40.0), [(r + 0.0075, cz + waist - 0.006), (r + 0.0075, -0.002), (r + 0.0050, 0.010), (r * 0.42, 0.024), (0.0, 0.030)], seg=24,
            mat=body if tier < 3 else trim)
    if tier >= 1:
        bands = P.piece("bands", 40.0)
        for sign in (-1, 1):
            one = IM("band")
            F.ring_band(one, 0.0, fat + 0.0006, fat + 0.0006, 0.0100, collar, seg=32)
            bands.merge(one, MOVE(sign * (long - 0.028), 0, cz) @ ROT("Y", 90))
        F.ring_band(bands, -0.160, r + 0.0078, r + 0.0078, 0.0085, collar)
    if tier >= 2:
        drops(P.piece("stone"), 0.0, cz, waist - 0.0008, 0.0125, 0.0082, P.m("gem"), up=(1, 0, 0))
        leaves = P.piece("cheek-leaves", 18.0)
        for face in (-1, 1):
            for sign in (-1, 1):
                leaf_piece(leaves, (sign * 0.0165, face * (waist + 0.0006), cz), (sign, 0.0, 0.0), (0, face, 0), 0.040, 0.0105, trim, ridge=0.30, curl=0.10)
    if tier >= 3:
        leaves = P.piece("top-leaves", 18.0)
        for i in range(4):
            a = math.radians(45.0 + 90.0 * i)
            n = Vector((math.cos(a), math.sin(a), 0.0))
            leaf_piece(leaves, n * (r + 0.0070) + Vector((0, 0, -0.004)), n * 0.80 + Vector((0, 0, -0.60)), (n * 0.60 + Vector((0, 0, 0.80))), 0.046, 0.0105,
                       green, curl=-0.10)
        for sign in (-1, 1):
            spiral = []
            for q in range(29):
                u = q / 28
                a = math.pi / 2 + sign * 2 * math.pi * 1.30 * u
                rr = 0.0125 * (1 - 0.70 * u)
                spiral.append(Vector((sign * (long - 0.028) + rr * math.cos(a), 0.0, cz - fat - 0.0125 + rr * math.sin(a))))
            vine(P.piece("tendril"), spiral, 0.0022, green, taper=0.40)
    if tier >= 4:
        petals, hearts = P.piece("blossoms", 18.0), P.piece("blossom-hearts")
        for sign in (-1, 1):
            blossom(P, petals, hearts, (sign * (long + 0.0100), 0.0, cz), (sign, 0, 0), 0.0400, count=6, turn=0.52)


def _knob(P, spec):
    tier, r = P.tier, spec["r"]
    body, edge, trim, green = P.m("body"), P.m("edge"), P.m("trim"), P.m("accent")
    collar = edge if tier < 2 else trim
    # A burl swelling to its top, thorns up it in a spiral.
    core = [(r + 0.0034, -0.045), (r + 0.0070, -0.038)] + K.curve_points(
        [(r + 0.0075, -0.020), (0.0270, 0.010), (0.0400, 0.060), (0.0485, 0.118), (0.0500, 0.158), (0.0440, 0.192), (0.0300, 0.2125),
         (0.0120, 0.2195)], 26)
    K.lathe(P.piece("burl", 40.0), core + [(0.0, 0.220)], seg=24, mat=body)
    radius = profile_radius(core)
    thorns = P.piece("thorns", 35.0)
    for i in range(11):
        z = 0.030 + 0.160 * i / 10
        a = math.radians(137.5 * i + 20.0)
        if abs(math.sin(a)) > 0.90 and abs(z - 0.094) < 0.030:
            a += math.radians(40.0)                                   # the stones' places stay free
        n = Vector((math.cos(a), math.sin(a), 0.0))
        F.spike(thorns, n * (radius(z) - 0.003) + Vector((0, 0, z)), n + Vector((0, 0, 0.42)), 0.0090, 0.027 + 0.008 * i / 10,
                body if tier < 1 else edge if tier < 2 else trim, seg=8)
    if tier >= 1:
        F.ring_band(P.piece("bands"), -0.030, r + 0.0080, r + 0.0080, 0.0080, collar)
    if tier >= 2:
        stones = P.piece("stones")
        for face in (-1, 1):
            drop(stones, (0.0, face * (radius(0.094) - 0.0006), 0.094), (0, face, 0), 0.0120, 0.0076, P.m("gem"))
    if tier >= 3:
        pts = helix(-0.016, 0.184, 3.1, lambda z: radius(z) + 0.0012, phase=2.4)
        vine(P.piece("vine"), pts, 0.0022, green, taper=0.80)
        leaves = P.piece("vine-leaves", 18.0)
        for j, q in enumerate(range(5, len(pts) - 3, 7)):
            sprout(leaves, pts, q, 0.030, 0.0090, green, way=1 if j % 2 else -1, curl=0.20)
        if tier >= 4:
            petals, hearts = P.piece("blossoms", 18.0), P.piece("blossom-hearts")
            for j, q in enumerate((9, 23, 37)):
                n = Vector((pts[q].x, pts[q].y, 0.0)).normalized()
                blossom(P, petals, hearts, pts[q] + n * 0.0030, n, 0.0130, turn=0.6 * j)
    if tier >= 4:
        blossom(P, P.piece("blossoms", 18.0), P.piece("blossom-hearts"), (0.0, 0.0, 0.2205), (0, 0, 1), 0.0270, count=6, turn=0.52)


def _flail(P, spec):
    import rt
    tier, r = P.tier, spec["r"]
    body, edge, trim, steel, green = P.m("body"), P.m("edge"), P.m("trim"), P.m("steel"), P.m("accent")
    F.rod(P.piece("cap", 40.0), [(-0.035, r + 0.0030), (-0.031, r + 0.0052), (0.000, r + 0.0052), (0.009, r + 0.0030), (0.014, r * 0.42)],
          steel if tier < 2 else trim, seg=24)
    chain = P.piece("chain", 40.0)
    F.link(chain, (0.0, 0.0, 0.018), 0.026, 0.020, 0.0030, steel, matrix=ROT("Z", 90))
    path = rt.FLAIL_PATH
    pts = K.curve_points(path, 40)
    for i in range(4):
        j = round(4 + 31 * (i + 0.5) / 4)
        x, z = pts[j]
        ahead, behind = pts[min(j + 2, 39)], pts[max(j - 2, 0)]
        lean = math.degrees(math.atan2(ahead[0] - behind[0], ahead[1] - behind[1]))
        F.link(chain, (x, 0.0, z), 0.030, 0.019, 0.0030, steel, matrix=ROT("Y", lean) @ ROT("Z", 0 if i % 2 else 90))
    bx, bz, radius, tall = path[-1][0] + 0.004, path[-1][1] - 0.060, 0.0440, 1.12
    F.link(chain, (bx - 0.002, 0.0, bz + radius * tall + 0.0073), 0.0266, 0.018, 0.0030, steel)     # long enough to meet the last link
    centre = Vector((bx, 0.0, bz))
    # A seed pod: thorns about its middle and under it.
    F.ball(P.piece("pod", 40.0), (bx, 0.0, bz), radius, body, seg=24, rows=12, squash=tall)
    thorns = P.piece("thorns", 35.0)
    point = body if tier < 2 else trim
    for i in range(5):
        a = math.radians(72.0 * i + 54.0)
        n = Vector((math.cos(a), math.sin(a), -0.18)).normalized()
        F.spike(thorns, centre + n * (radius - 0.003), n, 0.0100, 0.032, point, seg=8)
    if tier < 4:
        F.spike(thorns, centre + Vector((0, 0, -radius * tall + 0.003)), (0, 0, -1), 0.0100, 0.034 if tier < 3 else 0.046, point, seg=8)
    if tier >= 1:
        F.ring_band(P.piece("bands"), -0.024, r + 0.0054, r + 0.0054, 0.0070, edge if tier < 2 else trim)
        # Sepals closed over the pod from its top.
        sepals = P.piece("sepals", 18.0)
        for i in range(5):
            a = math.radians(72.0 * i + 18.0)
            polar = math.radians(16.0)
            n = Vector((math.sin(polar) * math.cos(a), math.sin(polar) * math.sin(a), math.cos(polar)))
            at = centre + Vector((n.x * radius, n.y * radius, n.z * radius * tall))
            along = Vector((math.cos(polar) * math.cos(a), math.cos(polar) * math.sin(a), -math.sin(polar)))
            long = radius * 1.30
            leaf_piece(sepals, at + n * 0.0010, along, n, long, 0.0150, edge if tier < 2 else trim, curl=-long / (2.1 * radius), ridge=0.22, rows=10)
    if tier >= 2:
        stones = P.piece("stones")
        for i in range(5):
            a = math.radians(72.0 * i + 18.0)
            n = Vector((math.cos(a), math.sin(a), -0.55)).normalized()
            drop(stones, centre + Vector((n.x * radius, n.y * radius, n.z * radius * tall)) - n * 0.0008, n, 0.0078, 0.0052, P.m("gem"))
    if tier >= 3:
        leaves = P.piece("top-leaves", 18.0)
        for i in range(3):
            a = math.radians(120.0 * i + 54.0)
            n = Vector((math.cos(a), math.sin(a), 0.0))
            leaf_piece(leaves, centre + Vector((n.x * 0.006, n.y * 0.006, radius * tall - 0.001)), n * 0.78 + Vector((0, 0, 0.62)), Vector((0, 0, 1)) * 0.78 - n * 0.62,
                       0.030, 0.0090, green, curl=-0.30)
    if tier >= 4:
        blossom(P, P.piece("blossom", 18.0), P.piece("heart"), centre + Vector((0, 0, -radius * tall - 0.0010)), (0, 0, -1), 0.0300, count=6, turn=0.52)


# ------------------------------------------------------------------------------------------------ spearheads

def spearhead(P, kind, spec):
    """spearhead: a willow leaf, fuller to the edge's side, its tip leaning, on a smooth socket; the lance's is longer
    over a flaring bell. Bands; a gilded midrib, two gold leaves at the leaf's root and an oval green stone; the vine
    up the socket with leaves; larger gold leaves and blossoms."""
    tier, r, socket = P.tier, spec["r"], spec["socket"]
    lance = spec.get("lance")
    body, edge, trim, green = P.m("body"), P.m("edge"), P.m("trim"), P.m("accent")
    collar = edge if tier < 2 else trim
    length = 0.44 if lance else 0.34
    k = 0.84 if lance else 1.0
    wide = Curve1([(0.0, 0.0092 * k), (0.10, 0.0245 * k), (0.30, 0.0400 * k), (0.52, 0.0335 * k), (0.80, 0.0165 * k), (1.0, 0.0004)])

    def outline(s):
        lean = 0.0100 * k * smoothstep(0.45, 1.0, s) ** 1.4
        return -0.70 * wide(s) + lean, wide(s) + lean
    rib = body if tier == 0 else edge if tier == 1 else P.m("inlay")
    F.leaf(P.piece("leaf", 14.0), length, outline, (0.0165, 0.0078), (body, edge, rib), rib=0.0036, point=0.20, bevel=0.30, root=-0.004,
           dense=((0.0, 0.30),))
    sock = [(r + 0.0028, -socket), (r + 0.0048, -socket + 0.006), (r + 0.0040, -socket * 0.45), (0.0115, -0.012), (0.0095, 0.016)]
    K.lathe(P.piece("socket", 40.0), sock + [(0.0, 0.022)], seg=24, mat=body)
    sock_r = profile_radius(sock)
    if lance:
        z0 = -socket + 0.012
        K.lathe(P.piece("bell", 40.0), [(r + 0.0048, z0), (0.0260, z0 - 0.040), (0.0480, z0 - 0.090), (0.0640, z0 - 0.124), (0.0670, z0 - 0.132),
                                         (0.0630, z0 - 0.135), (0.0480, z0 - 0.100), (r + 0.0020, z0 - 0.070)], seg=40,
                mats=[body] * 3 + [collar if tier >= 1 else body] * 2 + [body] * 2)
        if tier >= 2:
            tips = P.piece("bell-leaves", 18.0)
            for i in range(6):
                a = math.radians(60.0 * i + 30.0)
                n = Vector((math.cos(a), math.sin(a), 0.0))
                leaf_piece(tips, n * 0.0655 + Vector((0, 0, z0 - 0.130)), n * 0.70 + Vector((0, 0, -0.72)), n * 0.72 + Vector((0, 0, 0.70)), 0.036, 0.0100,
                           trim, ridge=0.30, curl=0.20)
    if tier >= 1:
        bands = P.piece("bands")
        F.ring_band(bands, -socket + 0.010, r + 0.0052, r + 0.0052, 0.0080, collar)
        F.ring_band(bands, -0.014, 0.0122, 0.0122, 0.0066, collar)
    if tier >= 2:
        wings = P.piece("root-leaves", 18.0)
        sets = ((0.046, 0.0112, 52.0),) if tier < 4 else ((0.046, 0.0112, 60.0), (0.074, 0.0135, 34.0))
        for j, (long, w, angle) in enumerate(sets):
            a = math.radians(angle)
            for sign in (-1, 1):
                leaf_piece(wings, (sign * 0.0085, 0.0010 * j, -0.016), (sign * math.sin(a), 0.0, math.cos(a)), (0, -1, 0), long, w, trim, ridge=0.30,
                           both=True, lift=0.0, bend=0.05 * sign, rows=10)
        drops(P.piece("stone"), 0.0, -socket * 0.52, sock_r(-socket * 0.52) - 0.0004, 0.0074, 0.0048, P.m("gem"))
    if tier >= 3:
        pts = helix(-socket + 0.018, -0.020, 2.2, lambda z: sock_r(z) + 0.0010, phase=1.0)
        vine(P.piece("vine"), pts, 0.0023, green, taper=0.50)
        leaves = P.piece("vine-leaves", 18.0)
        for j, q in enumerate(range(4, len(pts) - 2, 8)):
            sprout(leaves, pts, q, 0.024, 0.0074, green, way=1 if j % 2 else -1, curl=0.22)
    if tier >= 4:
        petals, hearts = P.piece("blossoms", 18.0), P.piece("blossom-hearts")
        for face in (-1, 1):
            blossom(P, petals, hearts, (0.0015, face * 0.0098, 0.030), (0, face, 0.15), 0.0150, turn=0.3)


# ------------------------------------------------------------------------------------------------ the quarterstaff

def staff_shaft(P, kind, spec):
    """staff-shaft as a quarterstaff's main part: a smooth stem with a node in each third. Collars on the nodes; gold
    leaves by the ends; the vine with leaves between the nodes and the ends; blossoms."""
    tier, r, top, butt, cap = P.tier, spec["r"], spec["top"], spec["butt"], spec["cap"]
    trim, green = P.m("trim"), P.m("accent")
    collar = P.m("metal") if tier < 2 else trim
    high, low = 0.066 + 0.02, spec["hand2"] - 0.066 - 0.02
    upper, lower = (top - cap + high) / 2, (butt + cap + low) / 2
    stations = [(butt, r)]
    for z in (lower, upper):
        stations += [(z - 0.030, r), (z - 0.010, r + 0.0014), (z + 0.010, r + 0.0014), (z + 0.030, r)]
    F.rod(P.piece("shaft", 40.0), stations + [(top, r)], P.m("body"), seg=24)
    if tier >= 1:
        im = P.piece("collars")
        for z in (upper, lower):
            F.ring_band(im, z, r + 0.0030, r + 0.0030, 0.0090, collar)
    if tier >= 2:
        im = P.piece("end-leaves", 18.0)
        for z, way in ((top - cap - 0.002, -1), (butt + cap + 0.002, 1)):
            for face in (-1, 1):
                leaf_piece(im, (0.0, face * (r + 0.0005), z), (0, 0, way), (0, face, 0), 0.070, 0.0086, trim, ridge=0.30, curl=0.04)
    if tier >= 3:
        vines, leaves = P.piece("vine"), P.piece("vine-leaves", 18.0)
        petals, hearts = P.piece("blossoms", 18.0), P.piece("blossom-hearts")
        for z0, z1 in ((upper + 0.012, top - cap - 0.080), (lower - 0.012, butt + cap + 0.080)):
            pts = helix(z0, z1, abs(z1 - z0) / 0.050, r + 0.0009, phase=0.9)
            vine(vines, pts, 0.0024, green, taper=0.50)
            for j, q in enumerate(range(6, len(pts) - 3, 10)):
                sprout(leaves, pts, q, 0.024, 0.0072, green, way=1 if j % 2 else -1, curl=0.20)
            if tier >= 4:
                for j, q in enumerate(range(11, len(pts) - 4, 22)):
                    n = Vector((pts[q].x, pts[q].y, 0.0)).normalized()
                    blossom(P, petals, hearts, pts[q] + n * 0.0024, n, 0.0100, turn=0.7 * j)


def staff_caps(P, kind, spec):
    """reinforcement on a quarterstaff: a sleeve and a bud on each end, and the leather under the hands. Collars; the
    buds as the swords' pommel (gold sepals and a stone, leaves, the blossom)."""
    tier, r, top, butt, cap = P.tier, spec["r"], spec["top"], spec["butt"], spec["cap"]
    metal, trim = P.m("metal"), P.m("trim")
    collar = P.m("metal.edge") if tier < 2 else trim
    high, low = 0.066, spec["hand2"] - 0.066
    F.rod(P.piece("sleeve", 40.0), [(high, r + 0.0006), (high - 0.004, r + 0.0019), (low + 0.004, r + 0.0019), (low, r + 0.0006)], P.m("wrap"), seg=24)
    if tier >= 1:
        im = P.piece("collars")
        F.ring_band(im, high + 0.004, r + 0.0030, r + 0.0030, 0.0075, collar)
        F.ring_band(im, low - 0.004, r + 0.0030, r + 0.0030, 0.0075, collar)
    for name, end, way in (("top", top, 1), ("foot", butt, -1)):
        F.rod(P.piece(f"cap-{name}", 40.0), [(end - way * cap, r + 0.0018), (end - way * (cap - 0.006), r + 0.0036), (end - way * cap * 0.5, r + 0.0028),
                                             (end - way * 0.006, r + 0.0036), (end + way * 0.001, r + 0.0018)], metal, seg=24)
        if tier >= 1:
            bands = P.piece(f"bands-{name}")
            F.ring_band(bands, end - way * (cap - 0.010), r + 0.0040, r + 0.0040, 0.0075, collar)
            F.ring_band(bands, end - way * 0.010, r + 0.0040, r + 0.0040, 0.0075, collar)
        bud_end(P, f"bud-{name}", 1.05, MOVE(0, 0, end - way * 0.0008) @ (ROT("X", 180) if way > 0 else Matrix.Identity(4)), squash=1.0)


# ------------------------------------------------------------------------------------------------ bows

def bow_path(spec, count=61):
    """The upper limb's middle line, [(x, z)]: Roundtable's inside the grip (every maker's limbs leave the grip alike,
    and end at the same nocks), then a deeper swell: the grip set well back, the limbs sweeping forward and back."""
    half, gx, sx = spec["half"], spec["grip_x"], spec["string_x"]
    s_grip = (spec["grip"] + 0.014) / half
    more = 0.0 if spec.get("compound") else 0.024
    pts = []
    for i in range(count):
        s = i / (count - 1)
        swell = 0.036 + more * smoothstep(s_grip, s_grip + 0.24, s)
        pts.append((sx + (gx - sx) * (1 - s * s) ** 0.9 + swell * math.sin(math.pi * s ** 0.85) ** 1.3 * (1 - 0.35 * s), half * s))
    return pts


def wreath(P, name, centre, radius, tube=0.0030):
    """A vine ring standing across X about `centre`, leaves on it, three blossoms: Elven's ring to aim through."""
    green = P.m("accent")
    c = Vector(centre)
    K.torus(P.piece(f"{name}", 40.0), radius, tube, green, seg=40, around=8, matrix=MOVE(*c) @ ROT("Y", 90))
    leaves = P.piece(f"{name}-leaves", 18.0)
    petals, hearts = P.piece(f"{name}-blossoms", 18.0), P.piece(f"{name}-hearts")
    for i in range(9):
        a = math.radians(40.0 * i + 20.0)
        n = Vector((0.0, math.sin(a), math.cos(a)))
        t = Vector((0.0, math.cos(a), -math.sin(a)))
        if i % 3 == 1:
            blossom(P, petals, hearts, c + n * (radius + tube + 0.0012), n, 0.0110, turn=0.4 * i)
        else:
            leaf_piece(leaves, c + n * (radius + tube * 0.6), t * 0.80 + n * 0.60, Vector((1, 0, 0)) * (1 if i % 2 else -1), 0.024, 0.0070, green,
                       curl=0.10, both=True, lift=0.0)


def bow_limbs(P, kind, spec):
    """small-limb, short-limb and long-limb: two limbs of one stave in a deep double curve, their tips curled like a
    fern's beyond the nocks. Bound with the living vine; gilded nocks with a gold leaf and a line down each limb;
    leaves at the bindings and where the limbs leave the grip; blossoms."""
    import rt
    tier, half = P.tier, spec["half"]
    body, metal, trim, green = P.m("body"), P.m("metal"), P.m("trim"), P.m("accent")
    fitting = metal if tier < 2 else trim
    compound = bool(spec.get("compound"))
    path = bow_path(spec)
    n = len(path)
    wide = Curve1([(0.0, spec["wide"][0]), (0.16, spec["wide"][0]), (0.45, spec["wide"][0] * 1.08), (1.0, spec["wide"][1] * 0.94)])
    deep = Curve1([(0.0, spec["deep"][0]), (0.16, spec["deep"][0]), (0.50, spec["deep"][0] * 0.80), (1.0, spec["deep"][1] * 0.94)])
    cut = rt.compound_wheel(spec)[3] + 1 if compound else n
    stave = P.piece("stave", 40.0)
    whole = [(x, 0.0, -z) for x, z in reversed(path[1:cut])] + [(x, 0.0, z) for x, z in path[:cut]]
    shares = [i / (n - 1) for i in range(cut - 1, 0, -1)] + [i / (n - 1) for i in range(cut)]
    across = Vector((0, 1, 0))
    rings = []
    for i, p in enumerate(whole):
        a, b = Vector(whole[max(i - 1, 0)]), Vector(whole[min(i + 1, len(whole) - 1)])
        out = across.cross((b - a).normalized()).normalized()
        w, d = wide(shares[i]), deep(shares[i])
        ring = []
        for k in range(16):
            angle = 2 * math.pi * k / 16
            c, s_ = math.cos(angle), math.sin(angle)
            ring.append(Vector(p) + out * (d * c * (1.0 if c > 0 else 0.86)) + across * (w * s_ * (abs(s_) ** -0.25 if s_ else 1.0) * 0.86))
        rings.append(stave.add(ring))
    for r0, r1 in zip(rings, rings[1:]):
        stave.bridge(r0, r1, body)
    stave.fan(rings[0], Vector(whole[0]), body, flip=True)
    stave.fan(rings[-1], Vector(whole[-1]), body)

    def at(share, sign):
        f = share * (n - 1)
        i = min(int(f), n - 2)
        a, b = Vector((path[i][0], 0, path[i][1] * sign)), Vector((path[i + 1][0], 0, path[i + 1][1] * sign))
        return a + (b - a) * (f - i), (b - a).normalized()

    def laid(piece, share, sign):
        """Lays a piece built about Z at a place on a limb."""
        p, t = at(share, sign)
        return MOVE(*p) @ Vector((0, 0, 1)).rotation_difference(t).to_matrix().to_4x4()
    if not compound:
        # The fern's curl beyond each nock, turning forward.
        curls = P.piece("curls", 40.0)
        big = 0.0200 * (half / 0.5) ** 0.5
        for sign in (-1, 1):
            p, t = at(1.0, sign)
            nrm = across.cross(t)
            if nrm.x < 0:
                nrm = -nrm
            centre = p + nrm * big
            pts, radii = [], []
            for q in range(33):
                u = q / 32
                angle = 2 * math.pi * 1.20 * u
                pts.append(centre + (-nrm * math.cos(angle) + t * math.sin(angle)) * (big * (1 - 0.70 * u)))
                radii.append(deep(1.0) * (1.0 - 0.55 * u))
            K.tube(curls, pts, radii, seg=10, mat=body, reference=(0, 1, 0), flat=wide(1.0) * 0.86 / deep(1.0))
    if tier >= 1:
        binds = P.piece("bindings")
        for sign in (-1, 1):
            for share in (0.30, 0.66):
                one = IM("bind")
                pts = helix(-0.017, 0.017, 2.6, deep(share) + 0.0011, oval=(wide(share) * 0.86 + 0.0011) / (deep(share) + 0.0011))
                vine(one, pts, 0.0021, green, taper=0.85)
                binds.merge(one, laid(one, share, sign))
    if tier >= 2:
        nocks = P.piece("nocks", 40.0)
        tips = P.piece("leaf-tips", 18.0)
        line = P.piece("line")
        for sign in (-1, 1):
            if not compound:
                one = IM("nock")
                F.ring_band(one, 0.0, deep(0.97) + 0.0010, wide(0.97) * 0.86 + 0.0010, 0.0090, trim, seg=20, bulge=0.0012)
                nocks.merge(one, laid(one, 0.972, sign))
                p, t = at(1.0, sign)
                nrm = across.cross(t)
                if nrm.x < 0:
                    nrm = -nrm
                leaf_piece(tips, p - nrm * 0.002, t * 0.86 - nrm * 0.50, (0, -1, 0), 0.046, 0.0105, trim, ridge=0.30, both=True, lift=0.0)
            for face in (-1, 1):
                pts = []
                for i in range(31):
                    share = 0.34 + 0.28 * i / 30
                    q, _ = at(share, sign)
                    pts.append((q.x, face * (wide(share) * 0.86 + 0.0003), q.z))
                F.strip_on(line, pts, 0.0019, 0.0011, P.m("inlay"))
    if tier >= 3:
        leaves = P.piece("leaves", 18.0)
        for sign in (-1, 1):
            for j, share in enumerate((spec["grip"] / half + 0.016, 0.30, 0.66)):
                p, t = at(share, sign)
                for face in (-1, 1):
                    leaf_piece(leaves, p + Vector((0, face * (wide(share) * 0.86 + 0.0008), 0)) + t * 0.010, t * 0.88 + Vector((0, face * 0.30, 0)),
                               (0, face, 0), 0.044 if j == 0 else 0.032, 0.0098 if j == 0 else 0.0080, green, curl=0.20)
    if tier >= 4:
        petals, hearts = P.piece("blossoms", 18.0), P.piece("blossom-hearts")
        for sign in (-1, 1):
            for j, share in enumerate((0.20, 0.74, 0.86) if not compound else (0.20, 0.72, 0.80)):
                q, _ = at(share, sign)
                for face in (-1, 1):
                    blossom(P, petals, hearts, (q.x, face * (wide(share) * 0.86 + 0.0020), q.z), (0, face, 0), 0.0098, turn=0.5 * j)
    if spec.get("heavy"):
        plates = P.piece("plates")
        for sign in (-1, 1):
            one = IM("plate")
            F.ring_band(one, 0.0, deep(0.47) + 0.0012, wide(0.47) * 0.86 + 0.0012, 0.060, P.m("steel") if tier < 2 else trim, seg=20, bulge=0.0010)
            plates.merge(one, laid(one, 0.47, sign))
    if compound:
        cx, cz, radius, _ = rt.compound_wheel(spec)
        steel = P.m("steel")
        wheels, hubs = P.piece("wheels", 35.0), P.piece("hubs", 35.0)
        for sign in (-1, 1):
            one = IM("wheel")
            K.lathe(one, [(radius - 0.0075, -0.0042), (radius - 0.0010, -0.0042), (radius, -0.0030), (radius, 0.0030), (radius - 0.0010, 0.0042),
                          (radius - 0.0075, 0.0042), (radius - 0.0075, -0.0042)], seg=40, mat=steel if tier < 3 else trim)
            for k in range(5):                         # five spokes: a blossom's petals
                bar = IM("spoke")
                F.block_x(bar, [(0.004, 0.0034, 0.0026, 0.0), (radius - 0.006, 0.0022, 0.0026, 0.0)], steel, corner=0.0010)
                one.merge(bar, ROT("Z", 72.0 * k + 18.0))
            wheels.merge(one, MOVE(cx, 0, sign * cz) @ ROT("X", 90))
            hub = IM("hub")
            K.lathe(hub, [(0.0, -0.0150), (0.0070, -0.0150), (0.0095, -0.0125), (0.0095, 0.0125), (0.0070, 0.0150), (0.0, 0.0150)], seg=20, mat=fitting)
            hubs.merge(hub, MOVE(cx, 0, sign * cz) @ ROT("X", 90))


def bow_grip(P, kind, spec):
    """reinforcement on a bow: a smooth swelling sleeve under the hand. Collars and the living vine; gilded, a gold
    leaf down each side with an oval green stone on it; leaves at both ends; a wreath with blossoms to aim through."""
    tier, g = P.tier, spec["grip"]
    trim, green = P.m("trim"), P.m("accent")
    collar = P.m("metal") if tier < 2 else trim
    rx, ry = spec["deep"][0] + 0.0036, spec["wide"][0] * 0.86 + 0.0036
    x0 = spec["grip_x"] + 0.004
    oval = ry / rx
    here = MOVE(x0, 0, 0)

    def r_at(z):
        return rx * (1 + 0.10 * math.cos(math.pi * z / (2 * g)))
    sleeve = IM("sleeve")
    F.rod(sleeve, [(-g + 2 * g * i / 12, r_at(-g + 2 * g * i / 12)) for i in range(13)], P.m("wrap"), seg=24, oval=oval)
    P.piece("sleeve", 40.0).merge(sleeve, here)
    if tier >= 1:
        bands = IM("bands")
        for z in (g + 0.003, -g - 0.003):
            F.ring_band(bands, z, rx + 0.0014, ry + 0.0014, 0.0075, collar)
        P.piece("collars").merge(bands, here)
        one = IM("vine")
        vine(one, helix(-g + 0.008, g - 0.008, (2 * g - 0.016) / 0.034, lambda z: r_at(z) + 0.0008, phase=0.6, oval=oval), 0.0020, green, taper=0.75)
        P.piece("vine").merge(one, here)
    if tier >= 2:
        leaves = P.piece("side-leaves", 18.0)
        for face in (-1, 1):
            leaf_piece(leaves, (x0, face * (ry * 1.085 + 0.0004), -g * 0.62), (0, 0, 1), (0, face, 0), 2 * g * 0.62, 0.0082, trim, ridge=0.30)
        drops(P.piece("stone"), x0, 0.0, ry * 1.10 + 0.0022, 0.0082, 0.0054, P.m("gem"))
    if tier >= 3:
        leaves = P.piece("end-leaves", 18.0)
        for way in (-1, 1):
            for face in (-1, 1):
                leaf_piece(leaves, (x0, face * ry * 0.92, way * (g + 0.006)), (0.0, face * 0.55, way * 0.83), (0.0, face * 0.83, -way * 0.55), 0.032, 0.0088,
                           green, curl=0.25)
    if tier >= 4:
        wreath(P, "wreath", (x0 + 0.004, 0.0, g + 0.012 + 0.0340), 0.0340)


def bow_string(P, kind, spec):
    """light-string and strong-string: Roundtable's string; gold beads at the serving's ends; a pair of leaves tied
    into each half; a drop of light at each pair."""
    import rt
    rt.bow_string(P, kind, spec)
    tier = P.tier
    if rt.NOCK is not None or tier < 2:
        return
    reach, sx = spec["half"], spec["string_x"]
    if spec.get("compound"):
        cx, cz, wheel, _ = rt.compound_wheel(spec)
        reach, sx = cz, cx - wheel
    beads = P.piece("beads")
    for way in (-1, 1):
        K.bead(beads, (sx, 0.0, way * 0.050), 0.0040, P.m("trim"), seg=8)
    if tier >= 3:
        leaves = P.piece("string-leaves", 18.0)
        for way in (-1, 1):
            for face in (-1, 1):
                leaf_piece(leaves, (sx, 0.0, way * reach * 0.58), (0.0, face * 0.62, way * 0.78), (1, 0, 0), 0.026, 0.0070, P.m("accent"), both=True, lift=0.0)
    if tier >= 4:
        lights = P.piece("string-lights")
        for way in (-1, 1):
            K.bead(lights, (sx, 0.0, way * reach * 0.58), 0.0046, P.m("rune"), seg=8)


# ------------------------------------------------------------------------------------------------ the crossbow

def heft(P, kind, spec):
    """heft: the crossbow's stock, rounded, its butt curled under like a fern's tip (as the bows' ends), the grip under
    it smooth with a bud for its foot. Collars and the living vine round the grip and the fore-end; gilded, a spray of
    three gold leaves on each cheek and the bud's sepals and stone; a tendril with leaves down the fore-end; blossoms,
    the butt's curl gold."""
    import rt_xbow as X
    tier = P.tier
    body, metal, trim, green = P.m("body"), P.m("metal"), P.m("trim"), P.m("accent")
    collar = metal if tier < 2 else trim
    F.block_x(P.piece("stock", 35.0), X.stock_stations(spec), body, corner=0.0100, steps=4)
    g0, g1 = spec["grip"]
    r = spec["grip_r"]
    _, _, bz = X.stock_at(spec, -0.236)
    # The butt's curl: back, down and forward under the stock.
    big, x_end = 0.0300, -0.2400
    curl = [Vector((x_end + 0.014, 0.0, bz)), Vector((x_end + 0.007, 0.0, bz))]
    radii = [0.0150, 0.0150]
    for q in range(41):
        u = q / 40
        a = math.pi / 2 + 2 * math.pi * 1.22 * u
        rr = big * (1 - 0.74 * u)
        curl.append(Vector((x_end + rr * math.cos(a), 0.0, bz - big + rr * math.sin(a))))
        radii.append(0.0150 * (1 - 0.62 * u))
    K.tube(P.piece("butt-curl", 40.0), curl, radii, seg=14, mat=body if tier < 4 else trim, reference=(0, 1, 0), flat=0.93)
    F.rod(P.piece("grip", 40.0), [(g1 + 0.010, r * 1.22), (g1 - 0.002, r * 1.06), (g1 - 0.010, r * 0.98)], body, seg=24, oval=0.90)
    F.rod(P.piece("sleeve", 40.0), [(g1 - 0.008, r * 0.96), (g1 - 0.014, r * 1.03), ((g0 + g1) / 2, r * 0.95), (g0 + 0.010, r * 1.03), (g0 + 0.004, r * 0.96)],
          P.m("wrap"), seg=24, oval=0.90)
    F.rod(P.piece("foot", 40.0), [(g0 + 0.006, r * 0.98), (g0 - 0.002, r * 1.10), (g0 - 0.006, r * 0.80)], body, seg=24, oval=0.90)
    bud_end(P, "grip-bud", 0.70, MOVE(0, 0, g0 - 0.004), squash=0.90)
    if tier >= 1:
        im = P.piece("collars")
        F.ring_band(im, g1 - 0.006, r * 1.08, r * 0.97, 0.0060, collar)
        F.ring_band(im, g0 + 0.003, r * 1.08, r * 0.97, 0.0060, collar)
        pts = helix(g1 - 0.014, g0 + 0.010, (g1 - g0 - 0.024) / 0.030, r * 1.02 + 0.0010, phase=0.5, oval=0.90)
        vine(P.piece("vine"), pts, 0.0020, green, taper=0.75)
        # The vine bound round the fore-end.
        wrap = []
        for q in range(46):
            u = q / 45
            x = 0.232 + 0.030 * u
            w, h, cz = X.stock_at(spec, x)
            a = 2 * math.pi * 2.6 * u
            c, s_ = math.cos(a), math.sin(a)
            wrap.append(Vector((x, math.copysign(abs(c) ** 0.62, c) * (w + 0.0012), cz + math.copysign(abs(s_) ** 0.62, s_) * (h + 0.0012))))
        K.tube(P.piece("fore-vine"), wrap, 0.0022, seg=6, mat=green, reference=(1, 0, 0))
    if tier >= 2:
        w, h, cz = X.stock_at(spec, -0.150)
        cheek = P.piece("cheek-leaves", 18.0)
        for face in (-1, 1):
            for way, long in ((-1, 0.046), (0, 0.062), (1, 0.046)):
                leaf_piece(cheek, (-0.122, face * (w + 0.0004), cz - 0.001), (-0.90, 0.0, way * 0.44), (0, face, 0), long, 0.0088, trim, ridge=0.30)
    if tier >= 3:
        tendril, leaves = P.piece("tendril"), P.piece("tendril-leaves", 18.0)
        petals, hearts = P.piece("blossoms", 18.0), P.piece("blossom-hearts")
        for face in (-1, 1):
            pts = []
            for q in range(37):
                u = q / 36
                x = 0.100 + 0.122 * u
                w, h, cz = X.stock_at(spec, x)
                pts.append(Vector((x, face * (w + 0.0012), cz + 0.0060 * math.sin(2 * math.pi * 1.5 * u) * (1 - 0.3 * u))))
            vine(tendril, pts, 0.0020, green, taper=0.40)
            for j, q in enumerate((6, 14, 22, 30)):
                sprout(leaves, pts, q, 0.022, 0.0066, green, way=(1 if j % 2 else -1) * face, out=(0, face, 0), curl=0.20)
            if tier >= 4:
                for j, q in enumerate((10, 26, 35)):
                    blossom(P, petals, hearts, pts[q] + Vector((0, face * 0.0014, 0)), (0, face, 0), 0.0092, turn=0.5 * j)


def mechanism(P, kind, spec):
    """mechanism: a flat leaf of a prod, its tips curled, in a rounded housing; the lock between two leaf plates, a
    long curved trigger, a pointed stirrup. Rims and a rib along the prod; gilded, an oval green stone on each lock
    plate; leaves on the housing and along the prod; a wreath with blossoms the bolt flies through."""
    import rt_xbow as X
    tier = P.tier
    body, edge, trim, green = P.m("body"), P.m("edge"), P.m("trim"), P.m("accent")
    fitting = edge if tier < 2 else trim
    pz, nx = X.prod_height(spec), spec["nut_x"]
    path = X.prod_path(spec)
    n = len(path)
    radii = [0.0032 + 0.0030 * (1 - abs(-1 + 2 * i / (n - 1)) ** 1.5) for i in range(n)]
    K.tube(P.piece("prod", 40.0), [(x, y, pz) for x, y in path], radii, seg=12, mat=body, reference=(0, 0, 1), flat=2.3)
    curls = P.piece("tips", 40.0)
    for i0, i1 in ((0, 1), (n - 1, n - 2)):
        a, b = Vector((path[i0][0], path[i0][1], pz)), Vector((path[i1][0], path[i1][1], pz))
        t = (a - b).normalized()
        nrm = Vector((0, 0, 1)).cross(t)
        if nrm.x < 0:
            nrm = -nrm
        centre = a + nrm * 0.0130
        pts, rr = [], []
        for q in range(29):
            u = q / 28
            angle = 2 * math.pi * 1.15 * u
            pts.append(centre + (-nrm * math.cos(angle) + t * math.sin(angle)) * (0.0130 * (1 - 0.68 * u)))
            rr.append(0.0032 * (1 - 0.50 * u))
        K.tube(curls, pts, rr, seg=10, mat=fitting, reference=(0, 0, 1), flat=2.0)
    hw, hh, hc = X.stock_at(spec, 0.380)
    F.block_x(P.piece("housing", 35.0), [(0.3500, hw + 0.0008, hh + 0.0008, hc), (0.3535, hw + 0.0026, hh + 0.0026, hc), (0.4065, hw + 0.0026, hh + 0.0026, hc),
                                         (0.4100, hw + 0.0008, hh + 0.0008, hc)], body, corner=0.0105, steps=4)
    # The stirrup: a leaf's outline ahead of the stock, in the prod's plane, pointed at its front.
    loop = K.curve_points([(0.404, 0.0110, hc), (0.428, 0.0300, hc), (0.458, 0.0370, hc), (0.488, 0.0245, hc), (0.509, 0.0075, hc),
                           (0.5165, 0.0, hc), (0.509, -0.0075, hc), (0.488, -0.0245, hc), (0.458, -0.0370, hc), (0.428, -0.0300, hc),
                           (0.404, -0.0110, hc)], 57)
    K.tube(P.piece("stirrup", 40.0), loop, [0.0044 - 0.0012 * math.sin(math.pi * q / 56) for q in range(57)], seg=10, mat=body,
           reference=(0, 0, 1), flat=0.9)
    w, h, cz = X.stock_at(spec, nx)
    top = cz + h
    lock = P.piece("lock")
    plate = [(-0.044 + 0.088 * q / 16, top - 0.014 + 0.0132 * math.sin(math.pi * q / 16) ** 0.75) for q in range(17)]
    plate += [(-0.044 + 0.088 * q / 16, top - 0.014 - 0.0132 * math.sin(math.pi * q / 16) ** 0.75) for q in range(15, 0, -1)]
    for face in (-1, 1):
        F.plate_xz(lock, plate, 0.0028, 0.0009, body if tier < 2 else trim, at=(nx, 0.0), y=face * (w + 0.0010))
    K.lathe(P.piece("nut", 35.0), [(0.0, -0.0150), (0.0086, -0.0150), (0.0100, -0.0132), (0.0100, 0.0132), (0.0086, 0.0150), (0.0, 0.0150)],
            seg=20, mat=edge, axis_matrix=MOVE(nx, 0, top - 0.0015) @ ROT("X", 90))
    pull = K.curve_points([(0.0500, 0, 0.036), (0.0520, 0, 0.016), (0.0610, 0, -0.002), (0.0780, 0, -0.011), (0.0900, 0, -0.006), (0.0880, 0, 0.002)], 20)
    K.tube(P.piece("trigger", 40.0), pull, [0.0034 - 0.0016 * (q / 19) for q in range(20)], seg=8, mat=edge, reference=(0, 1, 0), flat=1.6)
    if tier >= 1:
        rims = P.piece("rims", 35.0)
        for x in (0.3550, 0.4050):
            F.block_x(rims, [(x - 0.0022, hw + 0.0028, hh + 0.0028, hc), (x - 0.0010, hw + 0.0042, hh + 0.0042, hc),
                             (x + 0.0010, hw + 0.0042, hh + 0.0042, hc), (x + 0.0022, hw + 0.0028, hh + 0.0028, hc)], fitting, corner=0.0110, steps=4)
        # A rib along each arm of the prod.
        line = P.piece("rib", 40.0)
        for sign in (-1, 1):
            pts = []
            for i in range(n):
                s = -1 + 2 * i / (n - 1)
                if 0.16 < sign * s < 0.90:
                    a, b = path[max(i - 1, 0)], path[min(i + 1, n - 1)]
                    t = Vector((b[0] - a[0], b[1] - a[1], 0.0)).normalized()
                    out = Vector((abs(t.y), -t.x * (1 if t.y > 0 else -1), 0.0))
                    pts.append(Vector((path[i][0], path[i][1], pz)) + out * (radii[i] + 0.0003))
            K.tube(line, pts, 0.0017, seg=8, mat=P.m("inlay") if tier >= 2 else edge, reference=(0, 0, 1), flat=1.3)
    if tier >= 2:
        # A stone at the leaf plate's root and a rib from it to the tip: a leaf with a drop on it, not an eye.
        drops(P.piece("stone"), nx - 0.0200, top - 0.014, w + 0.0024, 0.0078, 0.0050, P.m("gem"), up=(1, 0, 0))
        ribs = P.piece("lock-ribs")
        for face in (-1, 1):
            F.strip_on(ribs, [(nx - 0.0090 + 0.0460 * q / 8, face * (w + 0.0026), top - 0.014) for q in range(9)], 0.0016, 0.0009, P.m("inlay"))
    if tier >= 3:
        leaves = P.piece("housing-leaves", 18.0)
        for face in (-1, 1):
            for way in (-1, 1):
                leaf_piece(leaves, (0.3500, face * (hw + 0.0012), hc + way * 0.003), (-0.95, 0.0, way * 0.30), (0, face, 0), 0.050, 0.0096, green, curl=0.14)
        arms = P.piece("prod-leaves", 18.0)
        for sign in (-1, 1):
            for share in (0.26, 0.52):
                i = round((n - 1) * (0.5 + sign * share / 2))
                a, b = path[max(i - 1, 0)], path[min(i + 1, n - 1)]
                t = Vector((b[0] - a[0], b[1] - a[1], 0.0)).normalized() * sign
                out = Vector((0, 0, 1)).cross(t)
                if out.x < 0:
                    out = -out
                leaf_piece(arms, Vector((path[i][0], path[i][1], pz)) + out * (radii[i] + 0.0006), t, out, 0.050, 0.0105, green, curl=0.16)
    if tier >= 4:
        wreath(P, "wreath", (0.3960, 0.0, X.bolt_line(spec) + 0.0080), 0.0300, tube=0.0028)


from rt_xbow import crossbow_string  # noqa: E402,F401  (the string is Roundtable's: every maker's is plain)
