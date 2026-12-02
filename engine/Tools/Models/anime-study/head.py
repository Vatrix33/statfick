# The anime elf's head: the skull and face as one surface, the ears, the neck, the hair (scratch, the manager's).
import math

import numpy as np
from mathutils import Vector

from kit2 import MB, Curve1, frame, oval, spline_path, spline_values, sweep, tangents

CH, HH, HE = 1.392, 0.200, 0.122      # the chin's height, the head's height, the widest ring's height over the chin

# Each a curve over the height above the chin (to the widest ring; above it the skull is half an ellipsoid).
# The face by height: the mouth 0.028, the nose's tip 0.047, the eyes 0.084, the brows 0.116.
W = Curve1([(0, 0.0100), (0.008, 0.0215), (0.018, 0.0350), (0.030, 0.0480), (0.045, 0.0600), (0.060, 0.0685),
            (0.084, 0.0745), (0.100, 0.0775), (0.122, 0.0790)])
YF = Curve1([(0, 0.0520), (0.008, 0.0635), (0.018, 0.0705), (0.028, 0.0750), (0.038, 0.0772), (0.047, 0.0785),
             (0.065, 0.0790), (0.084, 0.0782), (0.105, 0.0830), (0.122, 0.0850)])
YB = Curve1([(0, -0.0380), (0.012, -0.0180), (0.025, 0.0140), (0.040, 0.0450), (0.055, 0.0740), (0.075, 0.0880),
             (0.100, 0.0940), (0.122, 0.0940)])
YC = Curve1([(0, -0.0450), (0.012, -0.0420), (0.030, -0.0260), (0.055, -0.0060), (0.080, 0.0), (0.122, 0.0060)])
NF = Curve1([(0, 2.0), (0.020, 2.1), (0.050, 2.4), (0.084, 2.55), (0.105, 2.35), (0.122, 2.15)])
NB = 2.1
NOSE = Curve1([(0.035, 0), (0.040, 0.25), (0.044, 0.85), (0.047, 1.0), (0.051, 0.80), (0.057, 0.50), (0.071, 0.20),
               (0.083, 0.05), (0.091, 0)])


def R(h):
    """A height given on the first head (its eyes at 0.0745, its crown at 0.228) on this one."""
    return h * (0.084 / 0.0745) if h < 0.0745 else 0.084 + (h - 0.0745) * (HH - 0.084) / (0.228 - 0.0745)


def dims(h):
    hh = min(max(h, 0.0), HE)
    scale = 1.0 if h <= HE else math.sqrt(max(0.0, 1 - ((h - HE) / (HH - HE)) ** 2))
    yc = YC(hh)
    return W(hh) * scale, yc, (YF(hh) + yc) * scale, (YB(hh) - yc) * scale, NF(hh)


K = 1.03                       # the head's size: larger than life, as drawn heads are; about the chin's centre
PIVOT = Vector((0, 0.0, CH))


def grown(p):
    return PIVOT + (Vector(p) - PIVOT) * K


def raw(theta, h):
    """The head's surface at life size: theta 0 at the front, turning toward her left; h over the chin."""
    w, yc, f, b, nf = dims(h)
    s, c = math.sin(theta), math.cos(theta)
    n = nf if c >= 0 else NB
    x = w * math.copysign(abs(s) ** (2 / n), s)
    y = yc - f * abs(c) ** (2 / n) if c >= 0 else yc + b * abs(c) ** (2 / n)
    return Vector((x, y, CH + h))


def base(theta, h):
    return grown(raw(theta, h))


def normal(theta, h):
    if h > HH - 0.004:
        return Vector((0, 0, 1))
    e = 0.002
    d_theta = raw(theta + 0.02, h) - raw(theta - 0.02, h)
    d_h = raw(theta, min(h + e, HH - 0.001)) - raw(theta, max(h - e, 0.001))
    n = d_theta.cross(d_h)
    return n.normalized() if n.length > 1e-12 else Vector((0, 0, 1))


def at(theta, h, off):
    return base(theta, h) + normal(theta, h) * off


def theta_for_x(x, h):
    w, _, _, _, nf = dims(h)
    s = min(abs(x) / K / w, 1.0) ** (nf / 2)
    return math.copysign(math.asin(s), x)


def nose(x, h):
    """How far the nose (and, a little, the lips) stand out of the face."""
    lips = 0.0006 * math.exp(-((h - 0.028) / 0.0045) ** 2) * math.exp(-(x / 0.011) ** 2)
    if h <= 0.035 or h >= 0.091:
        return lips
    sigma = 0.0056 if h < 0.051 else 0.0056 + 0.0012 * min((h - 0.051) / 0.03, 1)
    return lips + 0.0132 * NOSE(h) * math.exp(-(x / sigma) ** 2)


def ring(h, count, dense=900):
    """The ring at a height, its points evenly spaced along it from the front centre."""
    pts = [raw(2 * math.pi * k / dense, h) for k in range(dense)]
    lengths = [0.0]
    for k in range(dense):
        lengths.append(lengths[-1] + (pts[(k + 1) % dense] - pts[k]).length)
    total = lengths[-1]
    out = []
    k = 0
    for i in range(count):
        target = total * i / count
        while lengths[k + 1] < target:
            k += 1
        u = (target - lengths[k]) / max(lengths[k + 1] - lengths[k], 1e-12)
        p = pts[k].lerp(pts[(k + 1) % dense], u)
        yc = dims(h)[1]
        if p.y < yc:
            p = Vector((p.x, p.y - nose(p.x, h), p.z))
        out.append(grown(p))
    return out


def head_mesh(count=176):
    mb = MB("head")
    heights = list(np.linspace(0.0, HE, 62))
    caps = 26
    heights += [HE + math.sin(k / (caps + 1) * math.pi / 2) * (HH - HE) for k in range(1, caps + 1)]
    rings = [mb.add(ring(h, count)) for h in heights]
    for r0, r1 in zip(rings, rings[1:]):
        mb.bridge(r0, r1)
    mb.fan(rings[0], grown((0, YC(0), CH - 0.0012)), flip=True)
    mb.fan(rings[-1], grown((0, YC(HE), CH + HH)))
    for index, (x, y, z) in enumerate(mb.v):
        mb.uv[index] = (0.5 + x / K / 0.28, (CH + (z - CH) / K - 1.36) / 0.28)
    return mb


def neck_mesh():
    mb = MB("neck")
    anchors = [Vector((0, 0.016, 1.300)), Vector((0, 0.010, 1.335)), Vector((0, 0.000, 1.375)), Vector((0, -0.010, 1.430))]
    path, share = spline_path(anchors, 14)
    radii = Curve1([(0, (0.038, 0.035)), (0.35, (0.0312, 0.0298)), (0.7, (0.0290, 0.0285)), (1, (0.0290, 0.0290))])

    def section(i):
        rx, ry = radii(share[i])
        return oval(rx, ry, 28)
    sweep(mb, path, Vector((1, 0, 0)), section)
    return mb


def ear_mesh():
    """Her left ear (toward +x): a long blade out, back and a little up, its broad side to the front."""
    mb = MB("ear")
    root = Vector((0.064, 0.014, 1.474))
    axis = Vector((0.80, 0.40, 0.44)).normalized()
    length = 0.128
    up = Vector((0, 0, 1))
    high = (up - up.dot(axis) * axis).normalized()
    front = axis.cross(high)               # with N = high, B = front: N x B = axis
    half = Curve1([(0, 0.019), (0.10, 0.025), (0.22, 0.0265), (0.45, 0.0185), (0.70, 0.0105), (0.90, 0.0042), (1, 0.0010)])
    thick = Curve1([(0, 0.0080), (0.2, 0.0060), (0.6, 0.0036), (1, 0.0010)])
    lift = Curve1([(0, 0.0), (0.3, 0.004), (1, 0.012)])
    count = 26
    points, rings = [], []
    for i in range(count):
        s = i / (count - 1)
        centre = root + axis * (length * s) + high * lift(s)
        points.append(centre)
        rings.append(mb.add([centre + high * a + front * b for a, b in oval(half(s), thick(s), 20)]))
    for r0, r1 in zip(rings, rings[1:]):
        mb.bridge(r0, r1)
    mb.fan(rings[0], points[0], flip=True)
    mb.fan(rings[-1], points[-1] + axis * 0.004)
    # The hollow, a darker leaf on its front.
    inner = MB("ear-inner")
    rows = []
    first, last = 4, 21
    for i in range(first, last + 1):
        s = i / (count - 1)
        centre = root + axis * (length * s) + high * lift(s)
        leaf = math.sin(math.pi * (i - first + 0.35) / (last - first + 0.7)) ** 0.7
        row = []
        for k in range(5):
            v = (-0.50 + 1.02 * k / 4) * leaf
            a = half(s) * v
            b = thick(s) * math.sqrt(max(1 - v * v, 0.0)) + 0.0007
            row.append(centre + high * (a - 0.0012) + front * b)
        rows.append(inner.add(row))
    for r0, r1 in zip(rows, rows[1:]):
        inner.bridge(r1, r0, mat=1, closed=False)
    mb.merge(inner)
    mb.v = [tuple(grown(v)) for v in mb.v]
    return mb


HAIRLINE = Curve1([(0.0, 0.170), (0.5, 0.163), (1.0, 0.140), (1.35, 0.100), (1.6, 0.106), (1.9, 0.062), (2.3, 0.045),
                   (math.pi, 0.045)])


def cap_mesh():
    """The hair's ground coat over the scalp, so no skin shows between the locks; a dome over their roots. Its
    lower edge follows the hairline."""
    mb = MB("hair-cap")
    count, rows = 144, 44
    rings = []
    for r in range(rows):
        v = math.sin(r / rows * math.pi / 2)
        ring = []
        for k in range(count):
            theta = 2 * math.pi * k / count
            wrapped = theta - 2 * math.pi if theta > math.pi else theta
            low = R(HAIRLINE(abs(wrapped)))
            h = low + (HH - 0.0015 - low) * v
            u = min(max((h - R(0.165)) / (HH - R(0.165)), 0.0), 1.0)
            ring.append(at(theta, h, 0.005 + 0.018 * u * u * (3 - 2 * u)))
        rings.append(mb.add(ring))
    for r0, r1 in zip(rings, rings[1:]):
        mb.bridge(r0, r1)
    mb.fan(rings[-1], grown((0, YC(HE), CH + HH)) + Vector((0, 0, 0.0235)))
    return mb


def strand(mb, anchors, width, thick, rings=34, seg=10, taper=0.30, root=0.10, flat=0.35):
    """A lock of hair along the anchors (point, outward normal): a lens in section, pointed at its end."""
    points = [a[0] for a in anchors]
    path, share = spline_path(points, rings)
    normals = [Vector(v) for v in spline_values(points, [tuple(a[1]) for a in anchors], rings)]

    def section(i):
        s = share[i]
        if s < root:
            u = s / root
            k = 0.30 + 0.70 * (3 * u * u - 2 * u ** 3)
        elif s > 1 - taper:
            k = max((1 - s) / taper, 0.0) ** 0.8
        else:
            k = 1.0
        k = max(k, 0.03)
        w = (width(s) if callable(width) else width) * k
        t = thick * min(1.0, 0.30 + 0.85 * k)
        out = []
        for j in range(seg):
            a = 2 * math.pi * j / seg
            c = math.cos(a)
            out.append((t * (c if c > 0 else flat * c), w / 2 * math.sin(a)))
        return out
    rings_made = sweep(mb, path, normals, section, cap_start=True, cap_end=False)
    mb.fan(rings_made[-1], path[-1] + (path[-1] - path[-2]) * 0.6)


def H(theta_degrees, h, off):
    theta = math.radians(theta_degrees)
    return at(theta, R(h), off), normal(theta, R(h))


def HX(x, h, off):
    theta = theta_for_x(x, R(h))
    return at(theta, R(h), off), normal(theta, R(h))


def P(x, y, z, n=None):
    p = Vector((x, y, z))
    if n is None:
        n = Vector((x, y - 0.01, 0))
    return p, Vector(n).normalized()


def hair_mesh(cape, clear):
    """cape(t, theta in degrees, off) gives a point over the capelet and its normal; clear(point, margin) pushes a
    point out of the skirt."""
    mb = MB("hair")
    # The fringe: pointed locks from the crown over the forehead, the middle one between the eyes.
    fringe = [((0.000, 0.002, 0.004, 0.002), 0.086, 0.030),
              ((0.012, 0.021, 0.027, 0.025), 0.099, 0.035),
              ((-0.012, -0.020, -0.028, -0.031), 0.095, 0.035),
              ((0.022, 0.040, 0.052, 0.050), 0.101, 0.035),
              ((-0.022, -0.039, -0.050, -0.046), 0.105, 0.033),
              ((0.030, 0.055, 0.068, 0.0715), 0.087, 0.031),
              ((-0.030, -0.056, -0.069, -0.0725), 0.082, 0.031)]
    for (x1, x2, x3, xt), h_tip, width in fringe:
        theta1 = math.degrees(theta_for_x(x1, R(0.205)))
        anchors = [H(theta1, 0.2262, 0.009), H(theta1, 0.205, 0.012), HX(x2, 0.168, 0.015), HX(x3, 0.128, 0.013),
                   HX(xt, h_tip, 0.007)]
        strand(mb, anchors, width, 0.0095, rings=30, taper=0.45)

    for side in (1, -1):
        # The lock that frames the face, ending by the jaw.
        anchors = [H(side * 58, 0.2262, 0.009), H(side * 62, 0.195, 0.012), H(side * 66, 0.140, 0.016),
                   H(side * 62, 0.090, 0.014), H(side * 56, 0.050, 0.012),
                   (grown((side * 0.058, -0.060, 1.404)), Vector((side * 0.8, -0.6, 0)).normalized())]
        strand(mb, anchors, 0.034, 0.010, rings=32, taper=0.40)
        # The long lock before the ear, lying forward over the capelet and hanging off its edge.
        hem, hem_normal = cape(1.0, side * 34, 0.014)
        anchors = [H(side * 78, 0.2262, 0.009), H(side * 82, 0.190, 0.012), H(side * 78, 0.130, 0.017),
                   H(side * 70, 0.078, 0.017),
                   (grown((side * 0.079, -0.050, 1.410)), Vector((side * 0.85, -0.5, 0)).normalized()),
                   cape(0.33, side * 60, 0.016), cape(0.60, side * 46, 0.013), cape(0.85, side * 38, 0.013),
                   (hem, hem_normal),
                   (hem + Vector((-side * 0.004, -0.002, -0.035)), hem_normal),
                   (hem + Vector((-side * (0.010 + 0.004 * side), -0.003, -0.075 + 0.012 * side)), hem_normal)]
        strand(mb, anchors, Curve1([(0, 0.036), (0.4, 0.040), (1, 0.034)]), 0.0105, rings=52, taper=0.26)

    def hang(theta, z_tip, sway, inset, head_anchors, width, thick, rings, taper):
        psi = 180 + (theta - 180) * 0.54
        hem, hem_normal = cape(1.0, psi, 0.018 - inset)
        flat = Vector((hem_normal.x, hem_normal.y, 0)).normalized()

        def turned(degrees):
            turn = math.radians(degrees)
            return Vector((hem.x * math.cos(turn) - (hem.y - 0.01) * math.sin(turn),
                           0.01 + hem.x * math.sin(turn) + (hem.y - 0.01) * math.cos(turn)))
        anchors = head_anchors + [cape(0.06, psi, 0.040 - inset), cape(0.35, psi, 0.022 - inset),
                                  cape(0.68, psi, 0.018 - inset), (hem, hem_normal)]
        for z, degrees in ((1.09, -sway * 0.5), (0.97, -sway * 0.2), ((0.97 + z_tip) / 2, sway * 0.5), (z_tip, sway)):
            xy = turned(degrees)
            anchors.append((clear(Vector((xy.x, xy.y, z)), 0.022 - inset), flat))
        strand(mb, anchors, width, thick, rings=rings, taper=taper)

    # The back hair: long locks over the capelet to the hips, every second one lying over its neighbours, their ends
    # at different heights.
    roots = [100, 116, 132, 148, 164, 180, 196, 212, 228, 244, 260]
    tips = [0.93, 0.83, 0.90, 0.79, 0.87, 0.76, 0.88, 0.80, 0.91, 0.82, 0.94]
    for index, (theta, z_tip) in enumerate(zip(roots, tips)):
        lower = 180 + (theta - 180) * 0.85
        over = 0.009 if index % 2 else 0.0
        head_anchors = [H(theta, 0.2262, 0.009), H(theta, 0.190, 0.012 + over * 0.4), H(theta, 0.130, 0.017 + over * 0.6),
                        H(lower, 0.075, 0.017 + over)]
        hang(theta, z_tip, 5.0 if index % 2 else -5.0, -over, head_anchors,
             Curve1([(0, 0.046), (0.25, 0.058), (0.5, 0.074 if index % 2 else 0.082), (1, 0.066 if index % 2 else 0.078)]),
             0.014, 64, 0.34)
    inner_roots = [108, 124, 140, 156, 172, 188, 204, 220, 236, 252]
    inner_tips = [0.88, 0.95, 0.85, 0.92, 0.82, 0.90, 0.86, 0.96, 0.84, 0.89]
    for index, (theta, z_tip) in enumerate(zip(inner_roots, inner_tips)):
        head_anchors = [H(theta, 0.180, 0.010), H(theta, 0.120, 0.012), H(180 + (theta - 180) * 0.85, 0.070, 0.010)]
        hang(theta, z_tip, -4.0 if index % 2 else 4.0, 0.010, head_anchors,
             Curve1([(0, 0.050), (0.4, 0.084), (1, 0.080)]), 0.012, 56, 0.26)
    return mb


def clips_mesh():
    """A gold leaf with a green stone over each temple, holding the side locks."""
    from kit2 import ellipsoid
    mb = MB("clips")
    for side in (1, -1):
        p, n = H(side * 64, 0.146, 0.029)
        back = (Vector((0, 1, 0.55)) - Vector((0, 1, 0.55)).dot(n) * n).normalized()
        across = back.cross(n) * side
        if across.cross(back).dot(n) < 0:
            across = -across
        ellipsoid(mb, p, across * 0.0085, back * 0.021, n * 0.0035)
        ellipsoid(mb, p + back * 0.024 + n * 0.001, across * 0.0050, back * 0.012, n * 0.0028)
        ellipsoid(mb, p - back * 0.006 + n * 0.003, across * 0.0058, back * 0.0072, n * 0.0038, mat=1)
    return mb
