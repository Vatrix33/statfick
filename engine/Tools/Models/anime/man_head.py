# The fit man's head (from the manager's fit builders of 2026-12-02, claude-work/gm2/anime-fit/man_head.py, as approved;
# the look study's man): the skull and face as one surface and a human ear, the same construction as the woman's head
# (head.py) with his own tables. His short hair stays in the manager's builders: no model of the family wears it yet.
# How finely each piece is made: detail.py.
import math

import numpy as np
from mathutils import Vector

import detail
from kit2 import MB, Curve1, ellipsoid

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


def head_mesh():
    """The skull and face as one surface: rings from the chin to the widest ring, then the crown's."""
    mb = MB("head")
    count = detail.count("head", "around")
    heights = list(np.linspace(0.0, HE, detail.count("head", "rows.man")))
    caps = detail.count("head", "crown")
    heights += [HE + math.sin(k / (caps + 1) * math.pi / 2) * (HH - HE) for k in range(1, caps + 1)]
    rings = [mb.add(ring(h, count)) for h in heights]
    for r0, r1 in zip(rings, rings[1:]):
        mb.bridge(r0, r1)
    mb.fan(rings[0], grown((0, YC(0), CH - 0.0012)), flip=True)
    mb.fan(rings[-1], grown((0, YC(HE), CH + HH)))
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
    seg, rows = detail.count("ear", "around"), detail.count("ear", "rows")
    inner_seg, inner_rows = detail.count("ear", "inner.around"), detail.count("ear", "inner.rows")
    ellipsoid(mb, centre, along * 0.0150, up * 0.0285, out * 0.0060, seg=seg, rows=rows)
    ellipsoid(mb, centre + out * 0.0040 + along * 0.0010 - up * 0.002, along * 0.0080, up * 0.0170, out * 0.0030, mat=1,
              seg=inner_seg, rows=inner_rows)
    mb.v = [tuple(grown(v)) for v in mb.v]
    return mb
