# The anime human man's head: skull and face, human ears, a thicker neck, short spiky hair (scratch, the manager's).
# The same construction as the elf's head (head.py); the tables and the hair are his own.
import math

import numpy as np
from mathutils import Vector

from head import strand
from kit2 import MB, Curve1, ellipsoid, oval, spline_path, sweep

CH, HH, HE = 1.392, 0.208, 0.126      # the chin's height, the head's height, the widest ring's height over the chin

# The face by height over the chin: the mouth 0.030, the nose's tip 0.050, the eyes 0.090, the brows 0.110.
# A wider, squarer chin and jaw than the woman's; a stronger brow; a larger nose.
W = Curve1([(0, 0.0170), (0.008, 0.0315), (0.018, 0.0440), (0.030, 0.0540), (0.045, 0.0625), (0.060, 0.0692),
            (0.090, 0.0752), (0.105, 0.0775), (0.126, 0.0790)])
YF = Curve1([(0, 0.0560), (0.008, 0.0680), (0.018, 0.0745), (0.030, 0.0780), (0.040, 0.0795), (0.050, 0.0805),
             (0.068, 0.0805), (0.090, 0.0795), (0.110, 0.0858), (0.126, 0.0865)])
YB = Curve1([(0, -0.0400), (0.012, -0.0190), (0.025, 0.0150), (0.040, 0.0470), (0.055, 0.0760), (0.075, 0.0900),
             (0.100, 0.0960), (0.126, 0.0960)])
YC = Curve1([(0, -0.0480), (0.012, -0.0440), (0.030, -0.0270), (0.055, -0.0060), (0.080, 0.0), (0.126, 0.0060)])
NF = Curve1([(0, 2.3), (0.020, 2.4), (0.050, 2.5), (0.090, 2.6), (0.110, 2.4), (0.126, 2.15)])
NB = 2.1
NOSE = Curve1([(0.036, 0), (0.041, 0.25), (0.046, 0.85), (0.050, 1.0), (0.054, 0.86), (0.062, 0.62), (0.078, 0.32),
               (0.094, 0.10), (0.104, 0)])
K = 1.10
PIVOT = Vector((0, 0.0, CH))


def grown(p):
    return PIVOT + (Vector(p) - PIVOT) * K


def dims(h):
    hh = min(max(h, 0.0), HE)
    scale = 1.0 if h <= HE else math.sqrt(max(0.0, 1 - ((h - HE) / (HH - HE)) ** 2))
    yc = YC(hh)
    return W(hh) * scale, yc, (YF(hh) + yc) * scale, (YB(hh) - yc) * scale, NF(hh)


def raw(theta, h):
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
    if h <= 0.036 or h >= 0.104:
        return 0.0
    sigma = 0.0064 if h < 0.054 else 0.0064 + 0.0010 * min((h - 0.054) / 0.03, 1)
    return 0.0165 * NOSE(h) * math.exp(-(x / sigma) ** 2)


def ring(h, count, dense=900):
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
        if p.y < dims(h)[1]:
            p = Vector((p.x, p.y - nose(p.x, h), p.z))
        out.append(grown(p))
    return out


def head_mesh(count=176):
    mb = MB("head")
    heights = list(np.linspace(0.0, HE, 64))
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
    anchors = [Vector((0, 0.016, 1.300)), Vector((0, 0.010, 1.335)), Vector((0, 0.000, 1.375)), Vector((0, -0.008, 1.430))]
    path, share = spline_path(anchors, 14)
    radii = Curve1([(0, (0.052, 0.047)), (0.35, (0.0415, 0.0395)), (0.7, (0.0390, 0.0380)), (1, (0.0385, 0.0385))])
    sweep(mb, path, Vector((1, 0, 0)), lambda i: oval(*radii(share[i]), 28))
    return mb


def ear_mesh():
    """His left ear (toward +x): a small human ear, standing a little off the skull, a darker hollow in it."""
    mb = MB("ear")
    centre = Vector((0.0745, 0.020, CH + 0.079))
    along = Vector((math.sin(math.radians(32)), math.cos(math.radians(32)), 0.0))        # out and back
    up = Vector((0.0, 0.16, 1.0)).normalized()
    up = (up - up.dot(along) * along).normalized()
    out = along.cross(up)
    if out.x < 0:
        out = -out
    ellipsoid(mb, centre, along * 0.0150, up * 0.0285, out * 0.0060, seg=20, rows=12)
    ellipsoid(mb, centre + out * 0.0040 + along * 0.0010 - up * 0.002, along * 0.0080, up * 0.0170, out * 0.0030, mat=1, seg=16, rows=8)
    mb.v = [tuple(grown(v)) for v in mb.v]
    return mb


HAIRLINE = Curve1([(0.0, 0.166), (0.5, 0.162), (1.0, 0.150), (1.30, 0.118), (1.50, 0.112), (1.75, 0.104), (1.95, 0.072),
                   (2.3, 0.050), (math.pi, 0.048)])


def cap_mesh():
    """The hair's ground coat over the scalp; its lower edge follows the hairline; a dome over the locks' roots."""
    mb = MB("hair-cap")
    count, rows = 144, 44
    rings = []
    for r in range(rows):
        v = math.sin(r / rows * math.pi / 2)
        row = []
        for k in range(count):
            theta = 2 * math.pi * k / count
            wrapped = theta - 2 * math.pi if theta > math.pi else theta
            low = HAIRLINE(abs(wrapped))
            h = low + (HH - 0.0015 - low) * v
            u = min(max((h - 0.160) / (HH - 0.160), 0.0), 1.0)
            row.append(at(theta, h, 0.005 + 0.017 * u * u * (3 - 2 * u)))
        rings.append(mb.add(row))
    for r0, r1 in zip(rings, rings[1:]):
        mb.bridge(r0, r1)
    mb.fan(rings[-1], grown((0, YC(HE), CH + HH)) + Vector((0, 0, 0.0225)))
    return mb


def H(theta_degrees, h, off):
    theta = math.radians(theta_degrees)
    return at(theta, h, off), normal(theta, h)


def HX(x, h, off):
    theta = theta_for_x(x, h)
    return at(theta, h, off), normal(theta, h)


def hair_mesh():
    """Short hair in spikes: a fringe swept to his left over the brows, locks standing off the head around the top,
    shorter ones behind the ears and at the nape, a few upright at the crown."""
    mb = MB("hair")
    root = 0.2062
    # The fringe.
    fringe = [((-0.004, -0.008, -0.010, -0.008), 0.118, 0.030),
              ((0.010, 0.018, 0.024, 0.028), 0.112, 0.032),
              ((0.022, 0.038, 0.050, 0.056), 0.106, 0.032),
              ((-0.016, -0.027, -0.036, -0.038), 0.122, 0.030),
              ((-0.027, -0.046, -0.058, -0.060), 0.112, 0.028),
              ((0.031, 0.054, 0.066, 0.0705), 0.100, 0.028)]
    for (x1, x2, x3, xt), h_tip, width in fringe:
        theta1 = math.degrees(theta_for_x(x1, 0.188))
        anchors = [H(theta1, root, 0.009), H(theta1, 0.188, 0.013), HX(x2, 0.160, 0.017), HX(x3, 0.135, 0.017),
                   HX(xt, h_tip, 0.012)]
        strand(mb, anchors, width, 0.0100, rings=28, taper=0.50)
    # The locks around the top, their ends standing off the head.
    for index, theta in enumerate((48, 76, 104, 132, 160, 188, 216, 244, 272, 300)):
        twist = 9 if index % 2 else 5
        reach = 0.050 if index % 2 else 0.040
        low = 0.136 if index % 2 else 0.150
        anchors = [H(theta, root, 0.009), H(theta, 0.186, 0.014), H(theta + twist, 0.166, 0.022),
                   H(theta + 2 * twist, low, reach)]
        strand(mb, anchors, 0.040, 0.0125, rings=26, taper=0.55)
    # The shorter ones below them: over the ears' backs and the nape, flicking out.
    for index, theta in enumerate((92, 118, 144, 170, 196, 222, 248, 274)):
        twist = -6 if index % 2 else 6
        tip = 0.074 if index % 2 else 0.092
        anchors = [H(theta, 0.190, 0.010), H(theta, 0.150, 0.015), H(theta + twist * 0.5, 0.115, 0.018),
                   H(theta + twist, tip, 0.032)]
        strand(mb, anchors, 0.042, 0.0115, rings=26, taper=0.50)
    # Three more over the crown's back, lying along the head, so the top is not bare between the rings.
    for theta, twist in ((140, 10), (200, -8), (262, 9)):
        anchors = [H(theta, root, 0.009), H(theta, 0.196, 0.020), H(theta + twist, 0.182, 0.030), H(theta + 2 * twist, 0.168, 0.046)]
        strand(mb, anchors, 0.038, 0.0120, rings=22, taper=0.55)
    # The sideburns.
    for side in (1, -1):
        anchors = [H(side * 70, 0.176, 0.008), H(side * 72, 0.140, 0.010), H(side * 71, 0.110, 0.009), H(side * 69, 0.080, 0.005)]
        strand(mb, anchors, 0.024, 0.0070, rings=20, taper=0.50)
    return mb
