# fitkit.py: shapes laid on the configured fit body (GM3 step 13, the manager's scratch). The rings of step 4's armour
# sample (gm3/samples/armour.py), made generic: they read body.py's tables when called, so whatever fitbody.configure set
# (one of the six bodies) is what they fit. Points are taken as modelled (heights before the stretch) and returned as
# built (L): the figure's own frame, the front toward -Y.
import math

from mathutils import Matrix, Vector
from mathutils.geometry import convex_hull_2d

import body
import kit2
import itemkit as K
from itemkit import IM, MOVE, ROT, smoothstep
from kit2 import Curve1, spline_path

COUNT = 160
G0 = 0.009

# A maker's bulk (Dwarven, the user's Q75): while set, the trunk's and the limbs' rings stand further out and squarer,
# plates are thicker, and their ends rolled (and riveted). Off by default: Roundtable's pieces are as approved.
BULK = dict(trunk=0.0, deep=0.0, limb=0.0, square=0.0, limb_square=0.0, thick=1.0, roll=0.0, roll_mat=None, rivet=0.0, rivet_mat=None,
            rivet_every=5)


class bulk:
    """with bulk(trunk=..., ...): pieces built inside stand further out (see BULK)."""
    def __init__(self, **kw):
        self.kw = kw

    def __enter__(self):
        self.old = dict(BULK)
        BULK.update(self.kw)

    def __exit__(self, *exc):
        BULK.clear()
        BULK.update(self.old)
_CACHE = {}


def reset():
    """Forget the rings of the last body (call after fitbody.configure)."""
    _CACHE.clear()


def L(p):
    """A point as modelled, on the figure as built."""
    return Vector((p[0], p[1], kit2.lifted(p[2])))


def unlift(z):
    """A built height as modelled (kit2.lifted's inverse)."""
    split, chin = kit2.SPLIT, kit2.CHIN
    if z <= split * kit2.STRETCH:
        return z / kit2.STRETCH
    if z <= split * kit2.STRETCH + (chin - split) * kit2.NECK:
        return split + (z - split * kit2.STRETCH) / kit2.NECK
    return z - (kit2.lifted(chin) - chin)


def modelled(p):
    return Vector((p[0], p[1], unlift(p[2])))


# ------------------------------------------------------------------------------------------------ the trunk

def hulled(ring, cy):
    """A ring of the trunk pushed out to its convex outline (a plate doesn't follow the hollow between the breasts)."""
    pts = [(p.x, p.y) for p in ring]
    hull = [Vector(pts[i]) for i in convex_hull_2d(pts)]
    c = Vector((0.0, cy))
    out = []
    for p in ring:
        d = Vector((p.x, p.y)) - c
        best = 1.0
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
        q = c + d * best
        out.append(Vector((q.x, q.y, p.z)))
    return out


def _base(zmm, hull):
    key = ("ring", zmm, hull)
    if key not in _CACHE:
        z = min(max(zmm / 1000, 0.78), 1.36)
        cy = body.TORSO(z)[3]
        ring = body.torso_ring(z, G0, COUNT)
        ring = [Vector((p.x, p.y, zmm / 1000)) for p in ring]
        _CACHE[key] = (hulled(ring, cy) if hull else ring, cy)
    return _CACHE[key]


def trunk_point(z, k, g, hull=True, keel=0.0):
    """A point of the trunk's ring at a height (as modelled): number k of COUNT round from the front, grown by g."""
    zmm = math.floor(z * 1000)
    f = z * 1000 - zmm
    (ra, cya), (rb, cyb) = _base(zmm, hull), _base(zmm + 1, hull)
    p = ra[k].lerp(rb[k], f)
    cy = cya + (cyb - cya) * f
    p = Vector((p.x, p.y, z))
    d = Vector((p.x, p.y - cy, 0))
    if d.length > 1e-9:
        theta = 2 * math.pi * k / COUNT
        theta = min(theta, 2 * math.pi - theta)
        out = BULK["trunk"] + BULK["square"] * abs(math.sin(4 * math.pi * k / COUNT)) ** 1.5 \
            + BULK["deep"] * max(0.0, math.cos(2 * math.pi * k / COUNT)) ** 1.5
        p = p + d.normalized() * (g - G0 + keel * max(0.0, 1 - theta / 0.55) ** 1.25 + out)
    return p


def trunk(z, g, keel=0.0, hull=True):
    """The trunk's ring, grown by g, with a keel down the front; and its centre. z and g: numbers, or rules of the
    angle in degrees (0 the front, 90 the figure's left, 180 the back)."""
    points, heights = [], []
    for k in range(COUNT):
        degrees = 360 * k / COUNT
        zk = z(degrees) if callable(z) else z
        gk = g(degrees) if callable(g) else g
        points.append(L(trunk_point(zk, k, gk, hull, keel)))
        heights.append(zk)
    zc = sum(heights) / COUNT
    return points, L((0, body.TORSO(min(max(zc, 0.78), 1.36))[3], zc))


def front(degrees, power=1.0):
    return max(0.0, math.cos(math.radians(degrees))) ** power


def chest(z, g, keel=0.0, out=0.0, degrees=0.0):
    """Where a badge sits on the trunk at a height (on the front's middle line, or round by `degrees`): the matrix that
    lays its plane (X across, Z up, -Y out) on the plate."""
    k = round(degrees / 360 * COUNT) % COUNT
    a, b = L(trunk_point(z - 0.012, k, g, True, keel)), L(trunk_point(z + 0.012, k, g, True, keel))
    p = L(trunk_point(z, k, g, True, keel))
    lean = math.degrees(math.atan2(-(b.y - a.y), b.z - a.z))
    out_dir = Vector((math.sin(math.radians(degrees)), -math.cos(math.radians(degrees)), 0))
    q = p + out_dir * out
    return MOVE(q.x, q.y, q.z) @ ROT("Z", degrees) @ ROT("X", lean)


# ------------------------------------------------------------------------------------------------ the limbs

def _arm_path():
    if "arm" not in _CACHE:
        _CACHE["arm"] = spline_path(body.ARM, 120)
    return _CACHE["arm"]


def _leg_at():
    if "leg" not in _CACHE:
        pts = sorted(body.leg_path(), key=lambda p: p.z)
        _CACHE["leg"] = Curve1([(p.z, (p.x, p.y)) for p in pts])
    return _CACHE["leg"]


def arm_at(share):
    path, shares = _arm_path()
    i = min(range(len(shares)), key=lambda k: abs(shares[k] - share))
    a, b = path[max(i - 1, 0)], path[min(i + 1, len(path) - 1)]
    lo, hi = shares[max(i - 1, 0)], shares[min(i + 1, len(path) - 1)]
    t = (share - lo) / (hi - lo)
    p = a.lerp(b, min(max(t, 0.0), 1.0))
    tangent = (b - a).normalized()
    n = (Vector((1, 0, 0)) - tangent * tangent.x).normalized()        # outward
    return p, tangent, n, n.cross(tangent)                              # b: toward the back


def arm_share(p):
    """Where along the left arm (0 the shoulder's root, 1 the wrist's end) a modelled point lies."""
    path, shares = _arm_path()
    return shares[min(range(len(path)), key=lambda k: (path[k] - p).length_squared)]


def arm(share, g, arc=None, count=28, lift=None):
    """The left arm's ring at a share of its length, grown by g (a number or a rule of the angle: 0 outward, 90 back,
    180 inward, -90 front); arc (from, to) in degrees leaves it open; lift (a rule of the angle) moves a point up the
    limb."""
    p, tangent, n, b = arm_at(share)
    rx, ry = body.ARM_RADII(share)
    return _ring(p, n, b, rx, ry, g, arc, count, lift, -tangent)


def leg_at(z):
    x, y = _leg_at()(z)
    return Vector((x, y, z))


def leg(z, g, arc=None, count=28, lift=None, middle=0.0025):
    """The left leg's ring at a height (modelled), grown by g; never across the body's middle line (`middle` from it),
    so the two legs' pieces don't meet between the thighs."""
    p = leg_at(z)
    rx, ry = body.LEG_RADII(z)
    points, centre = _ring(p, Vector((1, 0, 0)), Vector((0, 1, 0)), rx, ry, g, arc, count, lift, Vector((0, 0, 1)), inward=0.25)
    return [Vector((max(q.x, middle), q.y, q.z)) for q in points], centre


def _ring(p, n, b, rx, ry, g, arc, count, lift=None, up=None, inward=1.0):
    out = []
    if arc:
        angles = [math.radians(arc[0] + (arc[1] - arc[0]) * k / max(count - 1, 1)) for k in range(count)]
    else:
        angles = [2 * math.pi * k / count for k in range(count)]
    for a in angles:
        grow = g(math.degrees(a)) if callable(g) else g
        bulk = BULK["limb"] + BULK["limb_square"] * abs(math.sin(2 * a)) ** 1.5
        if inward < 1.0 and bulk:
            # a leg's bulk grows outward: the thighs' pieces keep clear of each other
            bulk *= inward + (1 - inward) * smoothstep(-0.75, -0.1, math.cos(a))
        grow += bulk
        q = p + n * (rx + grow) * math.cos(a) + b * (ry + grow) * math.sin(a)
        if lift:
            q = q + up * lift(math.degrees(a))
        out.append(L(q))
    return out, L(p)


def outer_only(g, inner=0.002):
    """A growth that thins on the inward side (two thighs' plates don't run into each other)."""
    def rule(degrees):
        c = math.cos(math.radians(degrees))
        return inner + (g - inner) * smoothstep(-0.75, -0.1, c)
    return rule


# ------------------------------------------------------------------------------------------------ plates

def shell(im, rings, thick, mat, closed=True):
    """A plate with a thickness from rings [(points, centre)]: outside, inside and the rims."""
    outer = [im.add(points) for points, _ in rings]
    inner = [im.add([p - (p - c).normalized() * thick for p in points]) for points, c in rings]
    for a, b in zip(outer, outer[1:]):
        im.bridge(a, b, mat, closed=closed)
    for a, b in zip(inner, inner[1:]):
        im.bridge(b, a, mat, closed=closed)
    im.bridge(inner[0], outer[0], mat, closed=closed)
    im.bridge(outer[-1], inner[-1], mat, closed=closed)
    if not closed:
        for k in (0, -1):
            im.bridge([o[k] for o in outer], [i[k] for i in inner], mat, closed=False)
    return im


def plate(im, ring, rows, mat, trim=None, ends=(), thick=0.0036, closed=True, wide=0.10, proud=0.0022):
    """A plate from a ring rule ring(t, extra) -> (points, centre), t 0..1 along it, with trim bands at its ends (and with
    BULK's roll, both ends rolled; with its rivets, a row of rivets inside each trimmed end)."""
    thick = thick * BULK["thick"]
    shell(im, [ring(i / (rows - 1), 0.0) for i in range(rows)], thick, mat, closed)
    for end in ends:
        ts = [wide * j / 3 for j in range(4)]
        if end == "end":
            ts = [1 - t for t in reversed(ts)]
        shell(im, [ring(t, proud) for t in ts], thick, trim or mat, closed)
    if BULK["roll"]:
        for t in (0.0, 1.0):
            points = ring(t, BULK["roll"] * 0.35 - thick * 0.5)[0]
            K.tube(im, points + points[:1] if closed else points, BULK["roll"], seg=8, mat=BULK["roll_mat"] or trim or mat, caps=not closed)
    if BULK["rivet"]:
        for end in ends:
            t = wide * 0.55 if end == "start" else 1 - wide * 0.55
            points = ring(t, proud + 0.0006)[0]
            for q in points[::BULK["rivet_every"]]:
                K.bead(im, q, BULK["rivet"], BULK["rivet_mat"] or trim or mat, seg=8)
    return im


def skin(im, rings, mat, closed=True):
    """A surface without thickness (cloth, the lining under the plates)."""
    made = [im.add(points) for points, _ in rings]
    for a, b in zip(made, made[1:]):
        im.bridge(a, b, mat, closed=closed)
    return im


def both(im):
    """The left side's part with its mirror."""
    return im.merge(im.mirrored())


def lens(im, matrix, radius, mat, trim=None, tall=0.0055):
    """A round wing plate (a knee's or an elbow's), its axis the matrix's Z."""
    K.lathe(im, [(0.0, tall), (radius * 0.55, tall * 0.9), (radius * 0.93, tall * 0.25), (radius, 0.0), (radius * 0.93, -0.002),
                 (0.0, -0.002)], seg=24, mat=mat, axis_matrix=matrix)
    if trim:
        K.torus(im, radius * 0.96, 0.0021, trim, seg=28, around=8, matrix=matrix)


def along(rule, values):
    """Points of a one-point ring rule along values (a line laid on a plate)."""
    return [rule(v)[0][0] for v in values]


def clear_legs(p, margin=0.018):
    """A modelled point pushed out of both legs (grown by `margin`) at its height: hanging cloth clears the thighs."""
    z = min(max(p.z, 0.12), 0.88)
    rx, ry = body.LEG_RADII(z)
    rx, ry = rx + margin, ry + margin
    for sign in (1, -1):
        c = leg_at(z)
        c = Vector((c.x * sign, c.y, z))
        d = Vector((p.x - c.x, p.y - c.y))
        r = math.hypot(d.x / rx, d.y / ry)
        if r < 1.0:
            if r < 1e-6:
                d, r = Vector((sign, 0.0)), 1e-6 / rx
            scale = 1.0 / r
            p = Vector((c.x + d.x * scale, c.y + d.y * scale, p.z))
    return p
