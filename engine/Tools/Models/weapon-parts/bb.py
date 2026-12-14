# GM3 step 9: Boreal Bolt's parts. "Effect over form. The hunt comes first": hunters of the undead who leave their arms
# bare. Lean flat stock in straight runs, clipped ends, dark cord and silver, no stones; its mark an arrow pointing
# down. It makes bodies (a bow's limbs, a crossbow's stock), guards (crossguards, butt caps, the staff's caps, a bow's
# grip, a crossbow's mechanism) and strings; a blade, a head or a haft on its sheets is Roundtable's.
# The ladder (the user's O3: one shape, each rarity adds finish and pieces): common bare; uncommon riveted steel plates
# and cord; rare silver, the hunts tallied in it, and sights; epic silver braces and the arrow mark; legendary a ring
# to aim through and lines of cold light.
import math

from mathutils import Matrix, Vector

import itemkit as K
from itemkit import IM, MOVE, ROT, Curve1, smoothstep
import forge as F

MAKER = "boreal-bolt"


# ------------------------------------------------------------------------------------------------ the kit

def rect_ring(fx, fy, cut):
    """A four-sided section's eight points (x, y), its corners cut by one flat."""
    c = min(cut, fx * 0.45, fy * 0.45)
    return [(fx, -(fy - c)), (fx, fy - c), (fx - c, fy), (-(fx - c), fy), (-fx, fy - c), (-fx, -(fy - c)), (-(fx - c), -fy), (fx - c, -fy)]


def block_z(im, stations, cut, mat, cap=True, matrix=None, mats=None):
    """A four-sided body along Z through (z, half its depth in X, half its width in Y[, its middle's x]), corners cut."""
    made = []
    for station in stations:
        z, fx, fy = station[:3]
        dx = station[3] if len(station) > 3 else 0.0
        ring = [Vector((x + dx, y, z)) for x, y in rect_ring(fx, fy, cut)]
        made.append(im.add([matrix @ p for p in ring] if matrix else ring))
    for i, (r0, r1) in enumerate(zip(made, made[1:])):
        im.bridge(r0, r1, mats[i] if mats else mat)
    if cap:
        im.cap(list(reversed(made[0])), mats[0] if mats else mat)
        im.cap(made[-1], mats[-1] if mats else mat)
    return made


def frame(p, t, across=(0, 1, 0)):
    """The matrix laying a piece built about Z along a tangent: its Y to `across`, its X to `across` x the tangent."""
    t = Vector(t).normalized()
    a = Vector(across)
    a = (a - t * a.dot(t)).normalized()
    o = a.cross(t)
    return Matrix.Translation(Vector(p)) @ Matrix(((o.x, a.x, t.x), (o.y, a.y, t.y), (o.z, a.z, t.z))).to_4x4()


def bar(im, pts, across, sizes, cut, mat, caps=True, closed=False):
    """Flat stock along 3D points, mitred at its corners: `sizes` its half thickness (along `across` x the tangent) and
    half width (along `across`), one pair or one a point."""
    pts = [Vector(p) for p in pts]
    n = len(pts)
    across = Vector(across).normalized()
    rings = []
    for i, p in enumerate(pts):
        d0 = (p - pts[i - 1]).normalized() if (i > 0 or closed) else None
        d1 = (pts[(i + 1) % n] - p).normalized() if (i < n - 1 or closed) else None
        if d0 is None:
            d0 = d1
        if d1 is None:
            d1 = d0
        t = (d0 + d1).normalized()
        out = across.cross(t).normalized()
        stretch = 1.0 / max(math.sqrt(max((1 + d0.dot(d1)) / 2, 0.0)), 0.5)       # the mitre: 1 / cos(half the turn)
        a, b = sizes[i] if isinstance(sizes, list) else sizes
        rings.append(im.add([p + out * (x * stretch) + across * y for x, y in rect_ring(a, b, cut)]))
    for r0, r1 in zip(rings, rings[1:]):
        im.bridge(r0, r1, mat)
    if closed:
        im.bridge(rings[-1], rings[0], mat)
    elif caps:
        im.cap(list(reversed(rings[0])), mat)
        im.cap(rings[-1], mat)
    return rings


def eased(points, radius, steps=6):
    """An open path of straight runs (2D or 3D points), each inner corner eased by a short arc; `radius` one or one a
    corner."""
    pts = [Vector(p) for p in points]
    out = [tuple(pts[0])]
    for i in range(1, len(pts) - 1):
        p0, p1, p2 = pts[i - 1], pts[i], pts[i + 1]
        a, b = p0 - p1, p2 - p1
        r = radius[i - 1] if isinstance(radius, (list, tuple)) else radius
        r = min(r, a.length * 0.45, b.length * 0.45)
        start, end = p1 + a.normalized() * r, p1 + b.normalized() * r
        for k in range(steps + 1):
            u = k / steps
            out.append(tuple((1 - u) ** 2 * start + 2 * u * (1 - u) * p1 + u ** 2 * end))
    out.append(tuple(pts[-1]))
    return out


def dense(points, step):
    """The path with points put in so no run is longer than `step`."""
    pts = [Vector(p) for p in points]
    out = [tuple(pts[0])]
    for a, b in zip(pts, pts[1:]):
        count = max(1, math.ceil((b - a).length / step))
        out += [tuple(a + (b - a) * (k / count)) for k in range(1, count + 1)]
    return out


def ramp(knots):
    """A value through knots (t, value), straight between them (a smooth curve would swell past its knots)."""
    def value(x):
        if x <= knots[0][0]:
            return knots[0][1]
        for (t0, v0), (t1, v1) in zip(knots, knots[1:]):
            if x <= t1:
                return v0 + (v1 - v0) * (x - t0) / (t1 - t0)
        return knots[-1][1]
    return value


def channel(P, grounds, lines, pts, half, y_of=None):
    """A line of cold light in a dark channel along 3D points on a face that looks along Y."""
    F.strip_on(grounds, pts, half * 2.3, 0.0008, P.m("dark"))
    lifted = [(x, y + (0.0009 if y > 0 else -0.0009), z) for x, y, z in pts[1:-1]]
    F.strip_on(lines, lifted, half, 0.0010, P.m("rune"))


def clipped(x0, x1, z0, z1, cut):
    """A rectangle's outline, its corners cut."""
    return [(x0 + cut, z0), (x1 - cut, z0), (x1, z0 + cut), (x1, z1 - cut), (x1 - cut, z1), (x0 + cut, z1), (x0, z1 - cut), (x0, z0 + cut)]


def collar(im, matrix, fa, fb, tall, out, mat, cut=0.0020, dx=0.0):
    """A band round four-sided stock, built about Z and laid by the matrix: the stock's half sizes, how far it stands
    off."""
    h = tall / 2
    block_z(im, [(-h, fa + out * 0.3, fb + out * 0.3, dx), (-h * 0.45, fa + out, fb + out, dx), (h * 0.45, fa + out, fb + out, dx),
                 (h, fa + out * 0.3, fb + out * 0.3, dx)], cut + out * 0.4, mat, matrix=matrix)


def lash(im, matrix, fa, fb, mat, turns=3, pitch=0.0046, out=0.0017, dx=0.0):
    """Cord wound round four-sided stock: `turns` turns side by side about the matrix's origin."""
    for k in range(turns):
        collar(im, matrix @ MOVE(0, 0, (k - (turns - 1) / 2) * pitch), fa, fb, pitch * 0.96, out, mat, dx=dx)


def tally(im, count, tall, mat, y, wide=0.0024, pitch=0.0047, depth=0.0020, matrix=None):
    """The hunts tallied: strokes side by side along X about the origin, on a face looking along Y at `y`; every fifth
    is laid across the four before it. Returns the row's length."""
    xs, x = [], 0.0
    for i in range(count):
        if i % 5 == 4:
            xs.append(None)
            x += pitch * 0.9
        else:
            xs.append(x)
            x += pitch
    marks = [v for v in xs if v is not None]
    shift = -(min(marks) + max(marks)) / 2
    made = IM("tally")
    for i, v in enumerate(xs):
        if v is not None:
            K.slab(made, [(v + shift - wide / 2, -tall / 2), (v + shift + wide / 2, -tall / 2), (v + shift + wide / 2, tall / 2),
                          (v + shift - wide / 2, tall / 2)], depth, 0.0004, mat=mat, y=y)
        else:
            a, b = xs[i - 4] + shift - pitch * 0.62, xs[i - 1] + shift + pitch * 0.62
            K.slab(made, K.ribbon_outline([(a, -tall * 0.36), (b, tall * 0.36)], wide * 0.46), depth + 0.0007, 0.0004, mat=mat, y=y)
    im.merge(made, matrix)
    return max(marks) - min(marks) + wide


def arrow(size):
    """The maker's mark, an arrow pointing down (-Z), `size` tall about the origin: (x, z)."""
    half = [(0.0, -0.50), (0.31, -0.03), (0.095, -0.11), (0.095, 0.50)]
    pts = [(x * size, z * size) for x, z in half]
    return pts + [(-x, z) for x, z in reversed(pts[1:])]


def mark(P, name, size, y, matrix=None, ground=True, light=None):
    """The arrow mark on a face looking along Y at `y` (both faces: y and -y), about the origin and laid by the matrix:
    a dark plate with clipped corners, the arrow on it in silver (in light at the top step)."""
    light = P.tier >= 4 if light is None else light
    plates, arrows = IM("plate"), IM("arrow")
    for face in (-1, 1):
        if ground:
            K.slab(plates, clipped(-size * 0.50, size * 0.50, -size * 0.70, size * 0.70, size * 0.20), 0.0020, 0.0005, mat=P.m("dark"),
                   y=face * y)
        K.slab(arrows, arrow(size), 0.0020, 0.0004, mat=P.m("rune") if light else P.m("trim"), y=face * (y + (0.0011 if ground else 0.0)))
    if ground:
        P.piece(f"{name}-plate").merge(plates, matrix)
    P.piece(f"{name}-arrow").merge(arrows, matrix)


def mitred(spine, half):
    """A closed outline about a 2D path [(x, z)] of one width, its corners mitred, its ends cut square."""
    left, right = [], []
    n = len(spine)
    for i in range(n):
        p = Vector(spine[i])
        d0 = (p - Vector(spine[i - 1])).normalized() if i > 0 else None
        d1 = (Vector(spine[i + 1]) - p).normalized() if i < n - 1 else None
        n0 = Vector((-d0.y, d0.x)) if d0 else None
        n1 = Vector((-d1.y, d1.x)) if d1 else None
        if n0 is None or n1 is None:
            off = (n1 if n0 is None else n0) * half
        else:
            off = (n0 + n1) * (half / max(1 + n0.dot(n1), 0.2))
        left.append(tuple(p + off))
        right.append(tuple(p - off))
    return left + list(reversed(right))


# ------------------------------------------------------------------------------------------------ crossguards

GUARDS = {
    "longsword": dict(bar=0.0086, depth=0.024, lean=17.0),
    "dagger": dict(bar=0.0068, depth=0.019, lean=17.0),
    "greatsword": dict(bar=0.0102, depth=0.029, lean=15.0),
    "zweihander": dict(bar=0.0100, depth=0.028, lean=13.0),
    "rapier": dict(bar=0.0058, depth=0.0150, lean=15.0),
}


def crossguard(P, kind, spec):
    """Two straight arms of flat stock leaning toward the point, their ends clipped to barbs, about a block round the
    blade's root: with the blade an arrow pointing down. Langets riveted up the blade; silver langets and the hunts
    tallied on a dark strip along each arm; silver barbs and the arrow mark on the block; the mark and a line along
    each arm in cold light."""
    tier = P.tier
    g = GUARDS[kind]
    span, bar_, depth, o, gz = spec["span"], g["bar"], g["depth"], spec["orn"], spec["gz"]
    body, edge, trim, dark = P.m("metal"), P.m("metal.edge"), P.m("trim"), P.m("dark")
    half = spec["half"][0]
    bw = half + 0.0050 * (0.6 + 0.4 * o)                 # the block's half width
    low, high = gz - bar_ * 1.22, 0.0015
    rise = (span - bw) * math.tan(math.radians(g["lean"]))
    end = bar_ * 0.74                                    # an arm's half height at its end
    clip = 0.013 * o

    def mid(x):
        return gz + rise * (abs(x) - bw) / (span - bw)

    def tall(x):
        return bar_ + (end - bar_) * (abs(x) - bw) / (span - bw)
    cut = min(0.0045 * o, bw * 0.3)
    K.slab(P.piece("block"), [(-bw, low + cut), (-bw + cut, low), (bw - cut, low), (bw, low + cut), (bw, high - cut * 0.5), (bw - cut * 0.5, high),
                              (-bw + cut * 0.5, high), (-bw, high - cut * 0.5)], depth + 0.0044, 0.0024, mat=body)
    arms = P.piece("arms")
    for sign in (-1, 1):
        outline = [(bw - 0.003, gz - bar_), (span - clip, mid(span - clip) - tall(span - clip)), (span, gz + rise + end * 1.05),
                   (bw - 0.003, gz + bar_)]
        K.slab(arms, [(sign * x, z) for x, z in outline], depth, 0.0024, mat=body)
    if kind == "rapier":
        # The knuckle bow: flat stock in three straight runs from under the edge's arm to beside the pommel.
        foot = spec["grip_top"] - spec["grip"] - 0.006
        xa = span * 0.86
        spine = [(xa, mid(xa) - tall(xa) * 0.4), (xa + 0.010, gz - 0.036), (xa - 0.014, foot + 0.034), (0.0250, foot + 0.0050)]
        K.slab(P.piece("bow"), mitred(spine, 0.0034), 0.0086, 0.0014, mat=body if tier < 3 else trim)
    bt = spec["thick"][0] / 2 + 0.0007                   # just proud of the blade's faces
    lw, lt = min(0.0105 * o, half * 0.56), 0.060 * o     # a langet's half width and its length up the blade
    if tier >= 1:
        langets, rivets = P.piece("langets"), P.piece("rivets")
        for face in (-1, 1):
            K.slab(langets, clipped(-lw, lw, -0.004, lt, lw * 0.50), 0.0030, 0.0009, mat=edge if tier < 2 else trim, y=face * (bt + 0.0006))
            for z in (lt * 0.26, lt * 0.70):
                K.bead(rivets, (0.0, face * (bt + 0.0020), z), 0.0026 * (0.6 + 0.4 * o), body, seg=8)
            for sign in (-1, 1):
                x = sign * (span - clip * 1.25)
                K.bead(rivets, (x, face * (depth / 2 + 0.0002), mid(x) + 0.0006), 0.0028 * (0.6 + 0.4 * o), edge if tier < 3 else body, seg=8)
    xa, xb = bw + 0.0045, span - clip * 1.25 - 0.0055 * o      # a strip's reach along an arm
    hw = bar_ * 0.62
    if tier >= 2:
        strips, marks = P.piece("strips"), P.piece("tallies")
        stroke = 0.0030 * (0.62 + 0.38 * o)
        pitch = stroke * 2.0
        room = (xb - xa) * (0.50 if tier >= 4 else 0.94)
        count = 5 if room > pitch * 4.4 else 3
        for sign in (-1, 1):
            outline = [(xa, mid(xa) - hw), (xb, mid(xb) - hw * 0.86), (xb, mid(xb) + hw * 0.86), (xa, mid(xa) + hw)]
            K.slab(strips, [(sign * x, z) for x, z in outline], depth + 0.0012, 0.0006, mat=dark)
            long = (count - 1 - (1 if count >= 5 else 0) * 1.1) * pitch
            xm = xa + 0.0050 * o + long / 2
            lean = math.degrees(math.atan2(rise, span - bw))
            for face in (-1, 1):
                tally(marks, count, hw * 1.44, trim, face * (depth / 2 + 0.0006), wide=stroke, pitch=pitch,
                      matrix=MOVE(sign * xm, 0, mid(xm)) @ ROT("Y", -sign * lean))
    if tier >= 3:
        # Silver barbs over the arms' ends, and the mark on the block.
        barbs = P.piece("barbs")
        for sign in (-1, 1):
            x0 = span - clip * 0.96
            outline = [(x0, mid(x0) - tall(x0) - 0.0012), (span - clip + 0.0012, mid(span - clip) - tall(span - clip) - 0.0012),
                       (span + 0.0030, gz + rise + end * 1.05 + 0.0040), (x0, mid(x0) + tall(x0) + 0.0012)]
            K.slab(barbs, [(sign * x, z) for x, z in outline], depth + 0.0030, 0.0020, mat=trim)
        size = min((high - low) * 0.74, bw * 1.2)
        mark(P, "mark", size, depth / 2 + 0.0022 + 0.0004, MOVE(0, 0, (low + high) / 2 + 0.0004))
    if tier >= 4:
        # A line of cold light from the tally to each barb.
        lines = P.piece("lines")
        for sign in (-1, 1):
            x0, x1 = xa + (xb - xa) * 0.58, xb - 0.002
            for face in (-1, 1):
                pts = [(sign * (x0 + (x1 - x0) * i / 8), face * (depth / 2 + 0.0006), mid(x0 + (x1 - x0) * i / 8)) for i in range(9)]
                F.strip_on(lines, pts, max(0.0017, hw * 0.34), 0.0011, P.m("rune"))


# ------------------------------------------------------------------------------------------------ butt caps, the staff's caps

def _spiked(P, name, r, k, oval, matrix, tall=0.034, point=0.050, straps=0.020):
    """A sleeve over a shaft's end and a four-sided spike under it (a bodkin's point), hanging down from the matrix's
    origin, the shaft above it. Straps riveted up the shaft; a silver band and a silver point; the arrow mark on the
    sleeve; a band of cold light."""
    tier = P.tier
    metal, edge, trim = P.m("metal"), P.m("metal.edge"), P.m("trim")
    made = []

    def piece(part, sharp=28.0):
        made.append((IM(part), part, sharp))
        return made[-1][0]
    fat = r + 0.0032
    F.rod(piece("sleeve", 40.0), [(tall, r + 0.0014), (tall - 0.0035, fat), (0.0045, fat), (0.0010, fat + 0.0018), (-0.0060 * k, fat + 0.0018),
                                  (-0.0095 * k, r * 0.92)], metal, seg=24, oval=oval)
    base, tip = -0.0085 * k, -(0.0100 + point) * k
    K.lathe(piece("spike", 30.0), [(0.0, base + 0.002), (r * 0.98, base), (r * 0.80, base - 0.007 * k), (0.0, tip)], seg=4, mat=metal,
            axis_matrix=ROT("Z", 45))
    if tier >= 1:
        strap, rivets = piece("straps"), piece("rivets")
        w = min(0.0062, r * 0.42)
        for face in (-1, 1):
            y = face * (r * oval + 0.0010)
            K.slab(strap, clipped(-w, w, tall - 0.006, tall + straps, w * 0.5), 0.0034, 0.0009, mat=edge if tier < 3 else trim, y=y)
            K.bead(rivets, (0.0, face * (r * oval + 0.0027), tall + straps * 0.55), 0.0024, metal, seg=8)
            K.bead(rivets, (0.0, face * (fat * oval + 0.0004), tall * 0.5 if tier < 3 else tall - 0.0075), 0.0026, edge if tier < 2 else metal, seg=8)
    if tier >= 2:
        F.ring_band(piece("band"), tall - 0.0030, fat + 0.0006, fat * oval + 0.0006, 0.0070, trim, seg=24)
        mid = base - 0.007 * k + (tip - base + 0.007 * k) * 0.42
        K.lathe(piece("point", 30.0), [(0.0, mid + 0.0010), (r * 0.80 * 0.58 + 0.0007, mid), (0.0, tip - 0.0012)], seg=4, mat=trim, axis_matrix=ROT("Z", 45))
    if tier >= 3:
        size = min(tall * 0.56, r * 1.05)
        plates, arrows = piece("mark-plate"), piece("mark-arrow")
        for face in (-1, 1):
            y = face * (fat * oval - 0.0004)
            K.slab(plates, clipped(-size * 0.46, size * 0.46, tall * 0.44 - size * 0.66, tall * 0.44 + size * 0.66, size * 0.18), 0.0030, 0.0005,
                   mat=P.m("dark"), y=y)
            K.slab(arrows, [(x, z + tall * 0.44) for x, z in arrow(size)], 0.0034, 0.0004, mat=P.m("rune") if tier >= 4 else trim,
                   y=y + face * 0.0008)
    if tier >= 4:
        F.ring_band(piece("light"), 0.0000 - 0.0025 * k, fat + 0.0022, (fat + 0.0022) * oval, 0.0042, P.m("rune"), seg=24, bulge=0.0008)
    for im, part, sharp in made:
        P.piece(f"{name}-{part}" if name else part, sharp).merge(im, matrix)


def butt_cap(P, kind, spec):
    """pommel on a hafted weapon: a sleeve over the haft's butt and a bodkin's point to plant it by."""
    r = spec["r"]
    k = 1.12 if spec.get("two") else 0.84 if spec.get("small") or spec["family"] == "flail" else 0.94
    oval = 1.0 if spec["family"] == "spear" else 0.92
    low = (spec["hand2"] if spec.get("two") else 0.0) - 0.066
    room = max(low, spec["butt"] + 0.030) - spec["butt"]          # up to the strap under the hands
    _spiked(P, "", r, k, oval, None, straps=min(0.020, room - 0.034 - 0.012))


def staff_caps(P, kind, spec):
    """reinforcement on a quarterstaff: cord under the hands, a sleeve with a blunt point on its top and a bodkin's
    point on its foot. Steel collars at the cord's ends; the caps as the butt caps'."""
    tier, r, top, butt, cap = P.tier, spec["r"], spec["top"], spec["butt"], spec["cap"]
    high, low = 0.066, spec["hand2"] - 0.066
    F.grip(P.piece("cord", 22.0), high - low, r + 0.0018, r + 0.0018, P.m("wrap"), top=high, turns=round((high - low) / 0.0105), barrel=0.02,
           slant=0.10, step=0.060)
    if tier >= 1:
        im = P.piece("collars")
        for z in (high + 0.0035, low - 0.0035):
            F.ring_band(im, z, r + 0.0032, r + 0.0032, 0.0070, P.m("metal") if tier < 2 else P.m("trim"), seg=24)
    _spiked(P, "top", r, 1.0, 1.0, MOVE(0, 0, top) @ ROT("X", 180), tall=cap * 0.62, point=0.020, straps=0.026)
    _spiked(P, "foot", r, 1.0, 1.0, MOVE(0, 0, butt), tall=cap * 0.62, point=0.056, straps=0.026)


# ------------------------------------------------------------------------------------------------ bows

def bow_knots(spec):
    """The upper limb's straight runs, [(x, z)], and its corners' easing: straight inside the grip (any maker's grip
    sits on it), forward to the root knee, back to the outer knee and up to the nock on the string's line (any maker's
    string ends there). A compound bow's limb runs straight from the root knee to its wheel."""
    import rt
    half, gx, sx, g = spec["half"], spec["grip_x"], spec["string_x"], spec["grip"]
    x0 = gx + 0.003
    zg = g + 0.018
    root = (x0 + 0.030 + 0.025 * half, zg + 0.085 + 0.05 * half)
    if spec.get("compound"):
        cx, cz, _, _ = rt.compound_wheel(spec)
        return [(x0, 0.0), (x0, zg), root, (cx, cz)], [0.012, 0.018]
    return [(x0, 0.0), (x0, zg), root, (sx + 0.018 + 0.02 * half, 0.86 * half), (sx, half)], [0.012, 0.018, 0.014]


def bow_path(spec, count=121):
    """The upper limb's middle line, [(x, z)], z rising evenly from the hand to the limb's end."""
    knots, radii = bow_knots(spec)
    line = eased(knots, radii)
    top = knots[-1][1]
    pts, j = [], 0
    for i in range(count):
        z = top * i / (count - 1)
        while j < len(line) - 2 and line[j + 1][1] < z:
            j += 1
        (xa, za), (xb, zb) = line[j], line[j + 1]
        u = 0.0 if zb - za < 1e-9 else min(max((z - za) / (zb - za), 0.0), 1.0)
        pts.append((xa + (xb - xa) * u, z))
    return pts


def bow_limbs(P, kind, spec):
    """small-limb, short-limb and long-limb: two limbs of flat stock in straight runs, the grip set back behind their
    roots. Steel plates riveted over the knees and bound with cord; silver nocks and the hunts tallied on the upper
    limb; silver knee plates, a brace across each root knee and the arrow mark on the lower limb; a line of cold light
    down each limb. A heavy bow's limbs carry a second leaf; a compound bow's end in forks about their wheels."""
    import rt
    tier, half, g = P.tier, spec["half"], spec["grip"]
    body, steel, trim, dark, cord = P.m("body"), P.m("steel"), P.m("trim"), P.m("dark"), P.m("wrap")
    fitting = steel if tier < 3 else trim
    compound = bool(spec.get("compound"))
    knots, _ = bow_knots(spec)
    path = bow_path(spec)
    n = len(path)
    top = path[-1][1]
    s_grip, s_root, s_end = (g + 0.018) / half, knots[2][1] / half, top / half
    s_knee = 0.86
    w0, w1, d0, d1 = spec["wide"][0], spec["wide"][1], spec["deep"][0], spec["deep"][1]
    wide = ramp([(0.0, w0 * 0.70), (s_grip * 0.8, w0 * 0.70), (s_grip + 0.05, w0), (0.55, w0 * 0.90), (1.0, w1 * 0.98)])
    deep = ramp([(0.0, d0 * 0.78), (s_grip * 0.8, d0 * 0.78), (s_grip + 0.05, d0 * 0.84), (0.55, d0 * 0.72), (1.0, d1 * 0.88)])
    across = Vector((0, 1, 0))

    def at(share, sign=1):
        f = min(max(share * half / top, 0.0), 1.0) * (n - 1)
        i = min(int(f), n - 2)
        a, b = Vector((path[i][0], 0, path[i][1] * sign)), Vector((path[i + 1][0], 0, path[i + 1][1] * sign))
        return a + (b - a) * (f - i), (b - a).normalized()

    def laid(share, sign=1):
        p, t = at(share, sign)
        return frame(p, t)

    def out_at(share, sign=1):
        p, t = at(share, sign)
        return p, across.cross(t).normalized()
    # A compound bow's stave stops short of its wheels, which turn in forks.
    cut = n
    if compound:
        cx, cz, wheel, _ = rt.compound_wheel(spec)
        reach = (Vector((cx, 0, cz)) - Vector((knots[2][0], 0, knots[2][1]))).length
        s_fork = s_root + (s_end - s_root) * (1 - (wheel + 0.010) / reach)
        cut = int(s_fork * half / top * (n - 1)) + 1
    whole = [(x, 0.0, -z) for x, z in reversed(path[1:cut])] + [(x, 0.0, z) for x, z in path[:cut]]
    shares = [path[i][1] / half for i in range(cut - 1, 0, -1)] + [path[i][1] / half for i in range(cut)]
    bar(P.piece("stave", 30.0), whole, across, [(deep(s), wide(s)) for s in shares], 0.0024, body)
    if spec.get("heavy"):
        # The second leaf on each limb's back, clamped to the first.
        leaves, clamps = P.piece("leaves", 30.0), P.piece("clamps", 30.0)
        s0, s1 = s_root + 0.035, 0.60
        for sign in (-1, 1):
            pts, sizes = [], []
            for i in range(25):
                s = s0 + (s1 - s0) * i / 24
                p, out = out_at(s, sign)
                thin = deep(s) * 0.46 * (1 - 0.45 * smoothstep(0.75, 1.0, i / 24))
                pts.append(p + out * (deep(s) + thin + 0.0002) * sign)
                sizes.append((thin, wide(s) * 0.90))
            bar(leaves, pts, across, sizes, 0.0012, body)
            for s in (s0 + 0.022, (s0 + s1) / 2, s1 - 0.030):
                extra = deep(s) * 0.46
                collar(clamps, laid(s, sign), deep(s) + extra, wide(s), 0.0105, 0.0016, fitting, dx=extra * sign)
    knees = [(s_root, 0.058 / half, 0.058 / half)] + ([] if compound else [(s_knee, 0.040 / half, 0.036 / half)])
    if tier >= 1:
        plates, rivets, binds = P.piece("plates"), P.piece("rivets"), P.piece("bindings", 30.0)
        for sign in (-1, 1):
            for s_mid, before, after in knees:
                s0, s1 = s_mid - before, s_mid + after
                spine, widths = [], []
                for i in range(21):
                    s = s0 + (s1 - s0) * i / 20
                    p, _ = at(s, sign)
                    spine.append((p.x, p.z))
                    widths.append(deep(s) * 0.64)
                y = max(wide(s0 + (s1 - s0) * i / 20) for i in range(21)) - 0.0003
                for face in (-1, 1):
                    K.slab(plates, K.ribbon_outline(spine, widths), 0.0036, 0.0008, mat=fitting, y=face * y)
                    for s in (s0 + (s1 - s0) * 0.30, s0 + (s1 - s0) * 0.70):
                        p, _ = at(s, sign)
                        K.bead(rivets, (p.x, face * (y + 0.0019), p.z), 0.0024, steel if tier >= 3 else P.m("steel.edge"), seg=8)
                for s in (s0 + 0.011 / half, s1 - 0.011 / half):
                    # Where the cord's face would lie closer than PROUD to the plates', it stands PROUD out of them
                    # (GM3 step 18).
                    fb, plate_face, out = wide(s), y + 0.0036 / 2, 0.0017
                    if -F.PROUD < fb + out - plate_face < F.PROUD - 1e-7:
                        fb = plate_face - out + F.PROUD
                    lash(binds, laid(s, sign), deep(s), fb, cord, out=out)
    if tier >= 2 and not compound:
        # Silver nocks: a sleeve over each tip and a short horn beyond it.
        nocks = P.piece("nocks", 30.0)
        for sign in (-1, 1):
            pts, sizes = [], []
            for s in (0.952, 0.968, 0.984, 1.0):
                p, _ = at(s, sign)
                pts.append(p)
                sizes.append((deep(s) + 0.0012, wide(s) + 0.0012))
            p, t = at(1.0, sign)
            pts += [p + t * 0.006, p + t * 0.016]
            sizes += [(deep(1.0) + 0.0012, wide(1.0) + 0.0012), (deep(1.0) * 0.45, wide(1.0) * 0.5)]
            bar(nocks, pts, across, sizes, 0.0016, trim)
    if tier >= 2:
        # The hunts tallied on the upper limb, on a dark plate on each face.
        grounds, marks = P.piece("tally-plates"), P.piece("tallies")
        s = s_root + 0.058 / half + (0.060 if not compound else 0.050) / half
        p, t = at(s)
        lean = math.degrees(math.atan2(t.x, t.z))
        tall = deep(s) * 1.16
        count = 9 if not compound else 5
        long = (count - 1) * 0.0046 + 0.0080
        for face in (-1, 1):
            y = face * (wide(s) + 0.0003)
            F.plate_xz(grounds, clipped(-long / 2, long / 2, -tall * 0.72, tall * 0.72, tall * 0.26), 0.0024, 0.0006, dark, y=y,
                       matrix=MOVE(*p) @ ROT("Y", lean - 90.0))
            tally(marks, count, tall * 1.02, trim, y + face * 0.0012, wide=0.0023, pitch=0.0045, matrix=MOVE(*p) @ ROT("Y", lean - 90.0))
    if tier >= 3:
        # A silver brace across each root knee, on the string's side, and the mark on the upper limb's knee plate.
        braces = P.piece("braces", 30.0)
        for sign in (-1, 1):
            (p0, o0), (p1, o1) = out_at(s_root - 0.047 / half, sign), out_at(s_root + 0.047 / half, sign)
            a, b = p0 - o0 * sign * deep(s_root) * 0.5, p1 - o1 * sign * deep(s_root) * 0.5
            along = (b - a).normalized()
            bar(braces, [a - along * 0.004, b + along * 0.004], across, (0.0036, wide(s_root) * 0.46), 0.0012, trim)
        # The mark on the lower limb, where the upper carries the tally: on a dark plate, pointing to the lower tip.
        s = s_root + 0.058 / half + (0.060 if not compound else 0.050) / half
        p, t = at(s, -1)
        lean = math.degrees(math.atan2(-t.x, -t.z))
        size = deep(s) * 2 * 1.18
        grounds, arrows = P.piece("mark-plate"), P.piece("mark-arrow")
        for face in (-1, 1):
            y = face * (wide(s) + 0.0003)
            F.plate_xz(grounds, clipped(-size * 0.40, size * 0.40, -size * 0.68, size * 0.68, size * 0.16), 0.0024, 0.0006, dark, y=y,
                       matrix=MOVE(*p) @ ROT("Y", lean))
            F.plate_xz(arrows, arrow(size), 0.0020, 0.0004, P.m("rune") if tier >= 4 else trim, y=y + face * 0.0012,
                       matrix=MOVE(*p) @ ROT("Y", lean))
    if tier >= 4:
        lines, channels = P.piece("lines"), P.piece("channels")
        s0 = s_root + 0.058 / half + (0.060 if not compound else 0.050) / half + 0.036 / half
        s1 = (s_knee - 0.040 / half - 0.016 / half) if not compound else (cut - 1) / (n - 1) * s_end - 0.03
        for sign in (-1, 1):
            a = s0
            for face in (-1, 1):
                pts = []
                for i in range(25):
                    s = a + (s1 - a) * i / 24
                    q, _ = at(s, sign)
                    pts.append((q.x, face * (wide(s) + 0.0002), q.z))
                channel(P, channels, lines, pts, min(0.0018, deep(s1) * 0.30))
    if compound:
        # Each limb ends in a fork of two steel cheeks; a wheel on four spokes turns in it.
        cx, cz, radius, _ = rt.compound_wheel(spec)
        wheels, hubs, forks = P.piece("wheels", 35.0), P.piece("hubs", 35.0), P.piece("forks", 30.0)
        for sign in (-1, 1):
            one = IM("wheel")
            K.lathe(one, [(radius - 0.0070, -0.0040), (radius - 0.0010, -0.0040), (radius, -0.0028), (radius, 0.0028), (radius - 0.0010, 0.0040),
                          (radius - 0.0070, 0.0040), (radius - 0.0070, -0.0040)], seg=40, mat=steel if tier < 3 else trim)
            for k in range(2):
                spoke = IM("spoke")
                F.block_x(spoke, [(-radius + 0.0055, 0.0034, 0.0024, 0.0), (radius - 0.0055, 0.0034, 0.0024, 0.0)], steel, corner=0.0009)
                one.merge(spoke, ROT("Z", 90.0 * k + 45.0))
            wheels.merge(one, MOVE(cx, 0, sign * cz) @ ROT("X", 90))
            hub = IM("hub")
            K.lathe(hub, [(0.0, -0.0165), (0.0060, -0.0165), (0.0076, -0.0148), (0.0076, 0.0148), (0.0060, 0.0165), (0.0, 0.0165)], seg=16,
                    mat=steel if tier < 2 else trim)
            hubs.merge(hub, MOVE(cx, 0, sign * cz) @ ROT("X", 90))
            p, t = at(s_fork - 0.030 / half, sign)
            centre = Vector((cx, 0, sign * cz))
            along = (centre - p).normalized()
            for face in (-1, 1):
                side = Vector((0, face * 0.0098, 0))
                bar(forks, [p + side, centre + along * 0.010 + side], Vector((0, 1, 0)), (0.0066, 0.0019), 0.0008, steel if tier < 3 else trim)


def bow_grip(P, kind, spec):
    """reinforcement on a bow: a block under the hand, grooved for the fingers. Steel collars riveted at its ends;
    silver collars and three sight pins over the hand; the pins framed and the arrow mark on the block; a ring to aim
    through, its hairs and the pins' points in cold light."""
    tier, g = P.tier, spec["grip"]
    metal, trim, cord = P.m("metal"), P.m("trim"), P.m("wrap")
    fitting = metal if tier < 2 else trim
    rx, ry = spec["deep"][0] + 0.0036, spec["wide"][0] * 0.86 + 0.0036      # clear of any maker's stave
    x0 = spec["grip_x"] + 0.004
    here = MOVE(x0, 0, 0)
    block = IM("block")
    rings = []
    cut = min(0.0058, ry * 0.36)
    for i in range(49):
        u = i / 48
        z = -g + 2 * g * u
        front = rx * (1 - 0.17 * math.sin(3 * math.pi * u) ** 2)           # three grooves for the fingers
        back = -rx * (1 + 0.10 * math.sin(math.pi * u))                    # a swell for the palm
        rings.append([Vector(p) for p in ((front, -(ry - cut), z), (front, ry - cut, z), (front - cut, ry, z), (back + cut, ry, z),
                                         (back, ry - cut, z), (back, -(ry - cut), z), (back + cut, -ry, z), (front - cut, -ry, z))])
    K.loft(block, rings, mat=cord, cap_start=cord, cap_end=cord)
    P.piece("block", 40.0).merge(block, here)
    if tier >= 1:
        collars, rivets = IM("collars"), IM("rivets")
        for way in (-1, 1):
            collar(collars, MOVE(0, 0, way * (g - 0.0030)), rx, ry, 0.0120, 0.0019, fitting, cut=cut)
            for face in (-1, 1):
                K.bead(rivets, (0.0, face * (ry + 0.0021), way * (g - 0.0030)), 0.0027, metal if tier >= 2 else P.m("metal.edge"), seg=8)
        P.piece("collars", 30.0).merge(collars, here)
        P.piece("rivets").merge(rivets, here)
    # The sight: an arm from the upper collar's side, forward beside the arrow's way, a pin with a bead standing on its
    # end; at the top step a ring with its hairs in cold light.
    if tier >= 2:
        sight = P.piece("sight", 30.0)
        ys, zs = -(ry + 0.0030), g - 0.0030
        reach = x0 + rx + (0.046 if tier < 4 else 0.050)
        bar(sight, [(x0 - rx * 0.55, ys, zs), (reach, ys, zs)], Vector((0, 0, 1)), (0.0022, 0.0040), 0.0009, trim)
        if tier < 4:
            bar(sight, [(reach - 0.0032, ys, zs + 0.002), (reach - 0.0032, ys, zs + 0.0230)], Vector((0, 1, 0)), (0.0022, 0.0022), 0.0007, trim)
            K.bead(sight, (reach - 0.0032, ys, zs + 0.0250), 0.0040, trim, seg=12)
        else:
            radius = 0.0170
            cz = zs + 0.0050 + radius
            ring = IM("ring")
            K.torus(ring, radius, 0.0030, trim, seg=40, around=8)
            P.piece("ring", 40.0).merge(ring, MOVE(reach - 0.0030, ys, cz) @ ROT("Y", 90))
            hairs = IM("hairs")
            for k in range(2):
                one = IM("hair")
                bar(one, [(-radius + 0.0012, 0, 0), (radius - 0.0012, 0, 0)], Vector((0, 0, 1)), (0.0013, 0.0013), 0.0004, P.m("rune"))
                hairs.merge(one, ROT("Z", 90.0 * k))
            K.bead(hairs, (0.0, 0.0, 0.0), 0.0034, P.m("rune"), seg=10)
            P.piece("lights").merge(hairs, MOVE(reach - 0.0030, ys, cz) @ ROT("Y", 90))
    if tier >= 3:
        mark(P, "mark", min(0.034, ry * 1.5), ry + 0.0004, MOVE(x0 - rx * 0.05, 0, 0), ground=False)


def bow_string(P, kind, spec):
    """light-string and strong-string: Roundtable's string. Its ends served in dark cord; silver beads marking the
    arrow's place; a silver ring in it to sight through; the ring in cold light."""
    import rt
    rt.bow_string(P, kind, spec)
    tier = P.tier
    if rt.NOCK is not None or tier < 1:
        return
    reach, sx = spec["half"], spec["string_x"]
    if spec.get("compound"):
        cx, cz, wheel, _ = rt.compound_wheel(spec)
        reach, sx = cz, cx - wheel
    radius = 0.0021 if spec["string"] == "strong-string" else 0.0014
    served = P.piece("served", 40.0)
    for way in (-1, 1):
        K.tube(served, [(sx, 0, way * (reach - 0.070)), (sx, 0, way * (reach - 0.004))], radius + 0.0010, seg=8, mat=P.m("wrap"))
    if tier >= 2:
        beads = P.piece("beads")
        for z in (0.0105, -0.0105):
            K.bead(beads, (sx, 0.0, z), 0.0034, P.m("trim"), seg=10)
    if tier >= 3:
        ring = IM("peep")
        K.torus(ring, 0.0078, 0.0024, P.m("trim") if tier < 4 else P.m("rune"), seg=20, around=8)
        P.piece("peep", 40.0).merge(ring, MOVE(sx, 0, 0.118) @ ROT("Y", 90))


# ------------------------------------------------------------------------------------------------ the crossbow

def prod_path(spec):
    """The spanned prod's middle line, [(x, y)]: straight runs across the stock, to a knee and to each tip (Roundtable's
    tips: any maker's string ends there)."""
    import rt_xbow as X
    px = spec["prod_x"]
    tip_x, tip_y = X.prod_path(spec)[-1]
    knots = [(tip_x, -tip_y), (px - 0.024, -tip_y * 0.50), (px, -0.030), (px, 0.030), (px - 0.024, tip_y * 0.50), (tip_x, tip_y)]
    return dense(eased(knots, [0.034, 0.016, 0.016, 0.034], steps=6), 0.012)


def heft(P, kind, spec):
    """heft: a straight stock of flat faces, its butt an open frame rising to the shoulder; the grip under it grooved
    for the fingers. A steel shoe on the butt, a steel strip under the fore-end, rivets; silver, a notch to sight
    over and the hunts tallied along the fore-end; a silver brace across the butt's frame and the arrow mark over the
    grip; the mark, the notch and a line down the fore-end in cold light."""
    import rt_xbow as X
    tier = P.tier
    body, metal, trim, dark, cord = P.m("body"), P.m("metal"), P.m("trim"), P.m("dark"), P.m("wrap")
    fitting = metal if tier < 2 else trim
    z0 = spec["stock_z"]
    wj, hj, cj = X.stock_at(spec, -0.060)
    stations = [(-0.1010, wj - 0.0022, hj - 0.0022, cj), (-0.0985, wj, hj, cj)] + [s for s in X.stock_stations(spec) if s[0] >= -0.061]
    F.block_x(P.piece("stock", 30.0), stations, body, corner=0.0046, steps=1)
    # The butt's frame: two rails from the stock's end, the upper rising, to an upright with its toe cut.
    tb, wy = 0.0062, wj - 0.0004
    zt, zb = cj + hj - tb - 0.0003, cj - hj + tb + 0.0003
    heel = z0 + 0.0500 - tb
    loop = [(-0.0900, zt), (-0.1000, zt), (-0.2400 + tb, heel), (-0.2400 + tb, zb + 0.0150), (-0.2400 + tb + 0.0150, zb), (-0.0900, zb)]
    bar(P.piece("frame", 30.0), [(x, 0, z) for x, z in loop], Vector((0, 1, 0)), (tb, wy), 0.0024, body, closed=True)
    # The grip the fist closes on: flat sides, three grooves for the fingers on its front, a foot under it.
    g0, g1 = spec["grip"]
    r = spec["grip_r"]
    grip = IM("grip")
    rings = []
    fy = r * 0.88
    cut = 0.0052
    for i in range(41):
        u = i / 40
        z = g0 + (g1 + 0.010 - g0) * u
        front = r * (1.06 - 0.16 * math.sin(3 * math.pi * min(u / 0.86, 1.0)) ** 2)
        back = -r * (1.02 + 0.08 * math.sin(math.pi * u))
        rings.append([Vector(p) for p in ((front, -(fy - cut), z), (front, fy - cut, z), (front - cut, fy, z), (back + cut, fy, z),
                                         (back, fy - cut, z), (back, -(fy - cut), z), (back + cut, -fy, z), (front - cut, -fy, z))])
    K.loft(grip, rings, mat=cord, cap_start=cord, cap_end=cord)
    P.piece("grip", 40.0).merge(grip)
    block_z(P.piece("foot", 30.0), [(g0 - 0.0150, r * 0.98, fy * 0.98), (g0 - 0.0125, r * 1.30, fy * 1.22), (g0 - 0.0040, r * 1.30, fy * 1.22),
                                    (g0 + 0.0010, r * 1.04, fy * 1.02)], 0.0050, body if tier < 1 else fitting)
    if tier >= 1:
        fittings, rivets = P.piece("fittings", 30.0), P.piece("rivets")
        top = heel + tb + 0.0016
        shoe = [(-0.2466, zb + 0.0120), (-0.2392, zb + 0.0120), (-0.2392, top - 0.0052), (-0.2200, top - 0.0080), (-0.2200, top - 0.0026),
                (-0.2466, top)]
        K.slab(fittings, shoe, 2 * (wy + 0.0016), 0.0014, mat=fitting)
        w, h, c = X.stock_at(spec, 0.230)
        F.block_x(fittings, [(0.1250, w - 0.0040, 0.0014, c - h - 0.0002), (0.1290, w - 0.0030, 0.0020, c - h - 0.0006),
                             (0.3310, w - 0.0030, 0.0020, c - h - 0.0006), (0.3350, w - 0.0040, 0.0014, c - h - 0.0002)], fitting, corner=0.0008,
                  steps=1)
        for face in (-1, 1):
            for x, z in ((-0.0900, zt + 0.0010), (-0.0900, zb - 0.0010)):
                K.bead(rivets, (x, face * (wj + 0.0003), z), 0.0028, metal, seg=8)
            for x in (0.150, 0.230, 0.310):
                w, h, c = X.stock_at(spec, x)
                K.bead(rivets, (x, face * (w + 0.0003), c - h + 0.0058), 0.0026, metal, seg=8)
    if tier >= 2:
        # The notch to sight over, on the stock's top behind the nut; the hunts tallied along the fore-end.
        w, h, c = X.stock_at(spec, 0.020)
        notch = P.piece("notch", 30.0)
        K.slab(notch, [(x + 0.0200, z + c + h) for x, z in ((-0.0200, -0.002), (0.0080, -0.002), (0.0080, 0.0070), (0.0040, 0.0070))], 0.0200, 0.0009,
               mat=trim)
        for side in (-1, 1):
            K.slab(notch, [(x + 0.0200, z + c + h) for x, z in ((0.0010, 0.0040), (0.0080, 0.0040), (0.0080, 0.0165), (0.0050, 0.0165))], 0.0052,
                   0.0008, mat=trim, y=side * 0.0074)
        grounds, marks = P.piece("tally-plates"), P.piece("tallies")
        xm = 0.1900
        w, h, c = X.stock_at(spec, xm)
        for face in (-1, 1):
            y = face * (w + 0.0002)
            K.slab(grounds, [(x + xm, z + c + 0.0040) for x, z in clipped(-0.0480, 0.0480, -0.0080, 0.0080, 0.0030)], 0.0024, 0.0006, mat=dark,
                   y=y)
            tally(marks, 14, 0.0112, trim, y + face * 0.0012, wide=0.0024, pitch=0.0048, matrix=MOVE(xm, 0, c + 0.0040))
    if tier >= 3:
        a, b = Vector((-0.1500, 0, zb + tb * 0.5)), Vector((-0.2400 + tb * 1.5, 0, heel - tb * 0.4))
        along = (b - a).normalized()
        bar(P.piece("brace", 30.0), [a - along * 0.003, b + along * 0.003], Vector((0, 1, 0)), (0.0034, wy - 0.0040), 0.0012, trim)
        w, h, c = X.stock_at(spec, -0.030)
        mark(P, "mark", 0.0200, w + 0.0002, MOVE(-0.0300, 0, c + 0.0008))
    if tier >= 4:
        lines, channels = P.piece("lines"), P.piece("channels")
        for face in (-1, 1):
            pts = []
            for i in range(25):
                x = 0.1330 + (0.3400 - 0.1330) * i / 24
                w, h, c = X.stock_at(spec, x)
                pts.append((x, face * (w + 0.0002), c - 0.0090))
            channel(P, channels, lines, pts, 0.0019)
        w, h, c = X.stock_at(spec, 0.020)
        K.bead(P.piece("notch-light"), (0.0260, 0.0, c + h + 0.0118), 0.0036, P.m("rune"), seg=10)


def mechanism(P, kind, spec):
    """mechanism: a prod of flat spring steel in straight runs, in a strap housing; a stirrup drawn to a point like a
    bolt's head; the lock (the nut between two plates that point down, a straight trigger). A second leaf lashed to
    the prod with cord, rivets, a cord bridle; silver tips, lock plates and a sight's blade; silver braces from the
    stirrup to the prod and the arrow mark on the housing; a ring to aim through, and the prod's face and the lock's
    arrows in cold light."""
    import rt_xbow as X
    tier = P.tier
    body, edge, trim, dark, cord = P.m("body"), P.m("edge"), P.m("trim"), P.m("dark"), P.m("wrap")
    fitting = edge if tier < 2 else trim
    pz, nx = X.prod_height(spec), spec["nut_x"]
    up = Vector((0, 0, 1))
    path = prod_path(spec)
    n = len(path)
    tip_y = path[-1][1]

    def size(y, k=1.0):
        s = abs(y) / tip_y
        return (0.0048 - 0.0019 * s) * k, 0.0108 - 0.0042 * s
    pts = [Vector((x, y, pz)) for x, y in path]
    bar(P.piece("prod", 30.0), pts, up, [size(p.y) for p in pts], 0.0014, body)

    def front(p, i):
        a, b = pts[max(i - 1, 0)], pts[min(i + 1, n - 1)]
        return -up.cross((b - a).normalized()).normalized()             # toward the bolt's way
    ends = P.piece("tips", 30.0)
    for i0, i1 in ((0, 1), (n - 1, n - 2)):
        a, b = pts[i0], pts[i1]
        out = (a - b).normalized()
        thick, tall = size(a.y)
        bar(ends, [a - out * 0.020, a - out * 0.002, a + out * 0.007, a + out * 0.013], up,
            [(thick + 0.0013, tall + 0.0013)] * 3 + [(thick * 0.5, tall * 0.55)], 0.0014, fitting)
    hw, hh, hc = X.stock_at(spec, 0.380)
    F.block_x(P.piece("housing", 30.0), [(0.3490, hw + 0.0008, hh + 0.0008, hc), (0.3512, hw + 0.0028, hh + 0.0028, hc),
                                         (0.4088, hw + 0.0028, hh + 0.0028, hc), (0.4110, hw + 0.0008, hh + 0.0008, hc)], body, corner=0.0046,
              steps=1)
    # The stirrup: flat stock drawn forward to a blunt point, in the prod's plane.
    loop = eased([(0.3980, -0.0170, hc), (0.4210, -0.0480, hc), (0.5010, -0.0095, hc), (0.5010, 0.0095, hc), (0.4210, 0.0480, hc),
                  (0.3980, 0.0170, hc)], [0.010, 0.006, 0.006, 0.010], steps=4)
    bar(P.piece("stirrup", 30.0), loop, up, (0.0034, 0.0052), 0.0012, body)
    # The lock: the nut across the stock's top between two plates, the trigger under it.
    w, h, cz = X.stock_at(spec, nx)
    top = cz + h
    lock = P.piece("lock")
    plate = [(-0.0340, top - 0.0010), (0.0340, top - 0.0010), (0.0340, top - 0.0150), (0.0, top - 0.0350), (-0.0340, top - 0.0150)]
    for face in (-1, 1):
        F.plate_xz(lock, K.rounded(plate, 0.0016, steps=1), 0.0030, 0.0009, body if tier < 2 else trim, at=(nx, 0.0), y=face * (w + 0.0010))
    K.lathe(P.piece("nut", 35.0), [(0.0, -0.0150), (0.0086, -0.0150), (0.0100, -0.0132), (0.0100, 0.0132), (0.0086, 0.0150), (0.0, 0.0150)],
            seg=20, mat=edge if tier < 2 else trim, axis_matrix=MOVE(nx, 0, top - 0.0015) @ ROT("X", 90))
    K.slab(P.piece("trigger", 30.0), mitred([(0.0500, 0.0370), (0.0560, 0.0130), (0.0740, -0.0100)], 0.0036), 0.0070, 0.0012, mat=edge)
    if tier >= 1:
        # A second leaf before the first, lashed to it with cord; rivets; the bridle's cord about the housing.
        inner = [i for i, p in enumerate(pts) if abs(p.y) <= tip_y * 0.60]
        leaf, sizes = [], []
        for i in inner:
            thick, tall = size(pts[i].y)
            thin = thick * 0.62 * (1 - 0.5 * smoothstep(tip_y * 0.42, tip_y * 0.60, abs(pts[i].y)))
            leaf.append(pts[i] + front(pts[i], i) * (thick + thin + 0.0002))
            sizes.append((thin, tall * 0.86))
        bar(P.piece("leaf", 30.0), leaf, up, sizes, 0.0010, body)
        lashes = P.piece("lashings", 30.0)
        for share in (0.20, 0.42):
            for sign in (-1, 1):
                i = min(range(n), key=lambda j: abs(pts[j].y - sign * tip_y * share))
                thick, tall = size(pts[i].y)
                extra = thick * 0.62
                a, b = pts[max(i - 1, 0)], pts[min(i + 1, n - 1)]
                lash(lashes, frame(pts[i], b - a, up), thick + extra, tall, cord, dx=-extra)
        rivets = P.piece("rivets")
        for face in (-1, 1):
            for x, zz in ((0.3610, hc + 0.0090), (0.3990, hc + 0.0090), (0.3610, hc - 0.0090), (0.3990, hc - 0.0090)):
                K.bead(rivets, (x, face * (hw + 0.0028), zz), 0.0030, fitting if tier < 3 else body, seg=8)
            for dx, dz in ((-0.0260, 0.0085), (0.0260, 0.0085)):
                K.bead(rivets, (nx + dx, face * (w + 0.0026), top - dz), 0.0025, edge if tier < 2 else body, seg=8)
        bridle = P.piece("bridle", 30.0)
        for x in (0.3545, 0.4055):
            for k in (-1, 1):
                xx = x + k * 0.0023
                F.block_x(bridle, [(xx - 0.0022, hw + 0.0030, hh + 0.0030, hc), (xx - 0.0010, hw + 0.0046, hh + 0.0046, hc),
                                   (xx + 0.0010, hw + 0.0046, hh + 0.0046, hc), (xx + 0.0022, hw + 0.0030, hh + 0.0030, hc)], cord, corner=0.0056,
                          steps=1)
    if 2 <= tier < 4:
        # The sight's blade on the housing.
        blade = [(-0.0070, -0.002), (0.0070, -0.002), (0.0030, 0.0150), (-0.0012, 0.0150)]
        K.slab(P.piece("sight", 30.0), [(x + 0.4040, z + hc + hh + 0.0028) for x, z in blade], 0.0040, 0.0009, mat=trim)
    if tier >= 3:
        braces = P.piece("braces", 30.0)
        for sign in (-1, 1):
            i = min(range(n), key=lambda j: abs(pts[j].y - sign * tip_y * 0.33))
            thick, tall = size(pts[i].y)
            a = Vector((0.4190, sign * 0.0455, hc))
            b = pts[i] + front(pts[i], i) * (thick * 1.62 + 0.0030)
            b.z = hc
            along = (b - a).normalized()
            bar(braces, [a - along * 0.003, b + along * 0.005], up, (0.0026, 0.0044), 0.0010, trim)
        mark(P, "mark", 0.0200, hw + 0.0028 + 0.0002, MOVE(0.3800, 0, hc))
    if tier >= 4:
        # The ring to aim through on its post; the prod's face and the lock's arrows in cold light.
        radius = 0.0165
        cz_ring = hc + hh + 0.0028 + 0.0075 + radius
        post = P.piece("ring", 40.0)
        bar(post, [(0.4040, 0, hc + hh + 0.0010), (0.4040, 0, cz_ring - radius + 0.0012)], Vector((0, 1, 0)), (0.0030, 0.0030), 0.0010, trim)
        ring = IM("ring")
        K.torus(ring, radius, 0.0028, trim, seg=40, around=8)
        post.merge(ring, MOVE(0.4040, 0, cz_ring) @ ROT("Y", 90))
        lights = P.piece("lights")
        hairs = IM("hairs")
        for k in range(2):
            one = IM("hair")
            bar(one, [(-radius + 0.0012, 0, 0), (radius - 0.0012, 0, 0)], Vector((0, 0, 1)), (0.0012, 0.0012), 0.0004, P.m("rune"))
            hairs.merge(one, ROT("Z", 90.0 * k))
        K.bead(hairs, (0.0, 0.0, 0.0), 0.0030, P.m("rune"), seg=10)
        lights.merge(hairs, MOVE(0.4040, 0, cz_ring) @ ROT("Y", 90))
        line = P.piece("line", 30.0)
        for sign in (-1, 1):
            run = [i for i, p in enumerate(pts) if tip_y * 0.64 <= sign * p.y <= tip_y * 0.93]
            ground = [pts[i] + front(pts[i], i) * (size(pts[i].y)[0] + 0.0002) for i in run]
            K.tube(P.piece("line-ground", 30.0), ground, 0.0014, seg=8, mat=dark, reference=(0, 0, 1), flat=3.6)
            strip = [pts[i] + front(pts[i], i) * (size(pts[i].y)[0] + 0.0011) for i in run[1:-1]]
            K.tube(line, strip, 0.0013, seg=8, mat=P.m("rune"), reference=(0, 0, 1), flat=1.7)
        arrows = P.piece("lock-arrows")
        small = [(-0.0200, top - 0.0060), (0.0200, top - 0.0060), (0.0200, top - 0.0140), (0.0, top - 0.0262), (-0.0200, top - 0.0140)]
        for face in (-1, 1):
            F.plate_xz(arrows, small, 0.0016, 0.0005, P.m("rune"), at=(nx, 0.0), y=face * (w + 0.0030))


def crossbow_string(P, kind, spec):
    """strong-string on a crossbow: Roundtable's string; a silver bead on each half; the beads in cold light."""
    import rt_xbow as X
    X.crossbow_string(P, kind, spec)
    tier = P.tier
    if tier < 2:
        return
    path = X.prod_path(spec)
    pz, nx = X.prod_height(spec), spec["nut_x"]
    w, h, cz = X.stock_at(spec, nx)
    high = cz + h + 0.0050
    beads = P.piece("beads")
    for end, side in ((path[0], -1), (path[-1], 1)):
        a, b = Vector((end[0], end[1], pz)), Vector((nx + 0.004, side * 0.0075, high))
        K.bead(beads, a + (b - a) * 0.30, 0.0040, P.m("rune") if tier >= 4 else P.m("trim"), seg=10)
