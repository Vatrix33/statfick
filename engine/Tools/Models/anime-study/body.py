# The anime elf's body and outfit (scratch, the manager's): torso, arms, hands, legs; capelet, bodice, belt, pleated
# skirt, bell sleeves, thigh boots.
import math

import numpy as np
from mathutils import Matrix, Vector

from kit2 import MB, Curve1, ellipsoid, oval, smoothstep, spline_path, sweep

# The torso's rings by height: half width, depth to the front, depth to the back, the centre's y.
TORSO = Curve1([(0.78, (0.130, 0.076, 0.092, 0.005)), (0.83, (0.150, 0.082, 0.106, 0.008)),
                (0.88, (0.156, 0.084, 0.110, 0.010)), (0.95, (0.128, 0.073, 0.086, 0.008)),
                (1.03, (0.078, 0.059, 0.057, 0.004)), (1.10, (0.090, 0.068, 0.064, 0.004)),
                (1.17, (0.114, 0.086, 0.070, 0.006)), (1.24, (0.116, 0.075, 0.072, 0.010)),
                (1.30, (0.118, 0.058, 0.067, 0.014)), (1.335, (0.070, 0.045, 0.050, 0.015)),
                (1.36, (0.038, 0.035, 0.038, 0.012))])


def bust(x, z):
    """How far each breast stands out of the chest: a round form (not a peak): wide and tall, flat across its
    front, a slope from the chest above, a full curve below and toward the sides."""
    cx, cz, rx, up, down, deep = 0.058, 1.160, 0.066, 0.082, 0.062, 0.066
    u = (abs(x) - cx) / rx
    v = (z - cz) / (up if z >= cz else down)
    r = math.sqrt(u * u + v * v)
    if r >= 1:
        return 0.0
    lift = v / r if r > 1e-6 else 0.0          # 1 straight above the middle, -1 straight below
    power = 0.95 + 0.35 * max(lift, 0.0) - 0.37 * max(-lift, 0.0)
    return deep * (1 - r ** 2.5) ** power


def torso_ring(z, inflate=0.0, count=64, power=2.3):
    a, df, db, cy = TORSO(z)
    out = []
    for k in range(count):
        theta = 2 * math.pi * k / count
        s, c = math.sin(theta), math.cos(theta)
        x = (a + inflate) * math.copysign(abs(s) ** (2 / power), s)
        if c >= 0:
            y = cy - (df + inflate) * abs(c) ** (2 / power) - bust(x, z) * smoothstep(0.0, 0.25, c)
        else:
            y = cy + (db + inflate) * abs(c) ** (2 / power)
        out.append(Vector((x, y, z)))
    return out


def torso_shell(name, z0, z1, inflate, rows, caps=False, count=64):
    mb = MB(name)
    rings = [mb.add(torso_ring(z, inflate, count)) for z in np.linspace(z0, z1, rows)]
    for r0, r1 in zip(rings, rings[1:]):
        mb.bridge(r0, r1)
    if caps:
        mb.fan(rings[0], (0, TORSO(z0)[3], z0), flip=True)
        mb.fan(rings[-1], (0, TORSO(z1)[3], z1))
    return mb


# The capelet: for each direction a line from the collar out and down; the side's, the front's and the back's, blended.
CAPE_SIDE = Curve1([(0, (0.049, 1.370)), (0.25, (0.092, 1.364)), (0.5, (0.138, 1.350)), (0.7, (0.170, 1.315)),
                    (0.85, (0.188, 1.268)), (1, (0.199, 1.215))])
CAPE_FRONT = Curve1([(0, (0.043, 1.366)), (0.25, (0.055, 1.338)), (0.5, (0.078, 1.300)), (0.7, (0.112, 1.262)),
                     (0.85, (0.143, 1.232)), (1, (0.165, 1.198))])
CAPE_BACK = Curve1([(0, (0.046, 1.368)), (0.25, (0.057, 1.345)), (0.5, (0.072, 1.310)), (0.7, (0.086, 1.270)),
                    (0.85, (0.096, 1.238)), (1, (0.103, 1.208))])
CAPE_CY = 0.008
CAPE_FOLDS = 11


def cape_base(t, theta, ripple=True):
    s, c = math.sin(theta), math.cos(theta)
    ws = s * s
    side = CAPE_SIDE(t)
    other = CAPE_FRONT(t) if c >= 0 else CAPE_BACK(t)
    r = ws * side[0] + (1 - ws) * other[0]
    z = ws * side[1] + (1 - ws) * other[1]
    if ripple:
        k = smoothstep(0.40, 1.0, t)
        wave = math.cos(CAPE_FOLDS * theta + 0.6)
        r *= 1 + 0.045 * k * wave
        z -= 0.010 * k * k * wave
    return Vector((r * s, CAPE_CY - r * c, z))


def cape(t, theta_degrees, off):
    """A point over the capelet (its folds left out) and the capelet's outward normal there."""
    theta = math.radians(theta_degrees)
    p = cape_base(t, theta, False)
    d_t = cape_base(min(t + 0.02, 1.0), theta, False) - cape_base(max(t - 0.02, 0.0), theta, False)
    d_theta = cape_base(t, theta + 0.03, False) - cape_base(t, theta - 0.03, False)
    n = d_t.cross(d_theta).normalized()
    return p + n * off, n


def cape_mesh():
    mb = MB("capelet")
    count = CAPE_FOLDS * 12
    rows = 30
    rings = []
    for i in range(rows):
        t = i / (rows - 1)
        rings.append(mb.add([cape_base(t, 2 * math.pi * k / count) for k in range(count)]))
    for i, (r0, r1) in enumerate(zip(rings, rings[1:])):
        mb.bridge(r1, r0, mat=1 if i >= rows - 3 or i == rows - 6 else 0)
    return mb


def revolve(mb, profile, centre, count=48, mat=0):
    """A closed profile of (radius, height) turned around a standing axis through the centre (x, y)."""
    rings = [mb.add([Vector((centre[0] + r * math.sin(2 * math.pi * k / count), centre[1] - r * math.cos(2 * math.pi * k / count), z))
                     for k in range(count)]) for r, z in profile]
    for r0, r1 in zip(rings, rings[1:] + rings[:1]):
        mb.bridge(r0, r1, mat)


# The skirt: an oval that widens downward, in pleats.
SKIRT_A = Curve1([(0, 0.100), (0.1, 0.126), (0.25, 0.152), (0.45, 0.175), (0.75, 0.196), (1, 0.210)])
SKIRT_D = Curve1([(0, 0.068), (0.05, 0.082), (0.1, 0.095), (0.25, 0.118), (0.45, 0.140), (0.75, 0.162), (1, 0.178)])
SKIRT_TOP, SKIRT_LENGTH, SKIRT_CY = 0.988, 0.293, 0.010      # it starts under the belt's lower rim


def soft_wave(u):
    c = math.cos(u)
    return math.copysign(abs(c) ** 0.6, c)


def skirt_mesh(name, scale, top, length, folds, amp, drop, trim_rows):
    mb = MB(name)
    count = folds * 12
    rows = 28
    rings = []
    for i in range(rows):
        t = i / (rows - 1)
        a, d = SKIRT_A(t) * scale, SKIRT_D(t) * scale
        ring = []
        for k in range(count):
            theta = 2 * math.pi * k / count
            f = soft_wave(folds * theta + 0.4)
            grow = 1 + amp * t ** 1.3 * f
            sx = math.copysign(abs(math.sin(theta)) ** (2 / 2.3), math.sin(theta))      # the trunk's own roundness
            cy = math.copysign(abs(math.cos(theta)) ** (2 / 2.3), math.cos(theta))
            ring.append(Vector((a * grow * sx, SKIRT_CY - d * grow * cy, top - length * t - drop * t * f)))
        rings.append(mb.add(ring))
    for i, (r0, r1) in enumerate(zip(rings, rings[1:])):
        mb.bridge(r1, r0, mat=1 if i >= rows - 1 - trim_rows else 0)
    return mb


def clear(p, margin):
    """The point pushed out of the skirt (its pleats' reach counted) by the margin."""
    if p.z > SKIRT_TOP - 0.01:
        return p
    t = min(max((SKIRT_TOP - p.z) / SKIRT_LENGTH, 0.0), 1.0)
    a, d = SKIRT_A(t), SKIRT_D(t)
    dx, dy = p.x, p.y - SKIRT_CY
    reach = math.hypot(dx, dy)
    if reach < 1e-6:
        return p
    s, c = dx / reach, dy / reach
    skirt = 1.08 * (1 + 0.075 * t ** 1.3) / math.sqrt((s / a) ** 2 + (c / d) ** 2)
    if reach >= skirt + margin:
        return p
    k = (skirt + margin) / reach
    return Vector((dx * k, SKIRT_CY + dy * k, p.z))


ARM = [Vector((0.098, 0.008, 1.300)), Vector((0.128, 0.006, 1.297)), Vector((0.160, 0.004, 1.190)),
       Vector((0.192, 0.000, 1.082)), Vector((0.213, -0.022, 0.975)), Vector((0.232, -0.050, 0.868))]
ARM_RADII = Curve1([(0, (0.029, 0.032)), (0.07, (0.0315, 0.034)), (0.18, (0.0295, 0.031)), (0.304, (0.0265, 0.0275)),
                    (0.46, (0.0238, 0.0246)), (0.538, (0.0226, 0.0234)), (0.64, (0.0234, 0.0246)), (0.768, (0.0214, 0.0221)),
                    (0.92, (0.0165, 0.0192)), (1, (0.0148, 0.0185))])


HAND = 1.0                    # the hand's size (another figure sets its own)
FOOT = (0.88, 1.0, 0.044)     # the foot's width and length as shares, and where its ankle stands (x)


def arm_mesh():
    """Her left arm (toward +x) with its hand."""
    mb = MB("arm")
    path, share = spline_path(ARM, 44)
    sweep(mb, path, Vector((1, 0, 0)), lambda i: oval(*ARM_RADII(share[i]), 20))
    wrist = ARM[-1]
    along = (ARM[-1] - ARM[-2]).normalized()
    along = (along + Vector((0, 0, -0.35))).normalized()
    palm_normal = Vector((-1, 0, 0))
    palm_normal = (palm_normal - palm_normal.dot(along) * along).normalized()
    side = palm_normal.cross(along)                       # toward the thumb
    # The palm.
    k = HAND
    palm_width = Curve1([(0, 0.032 * k), (0.3, 0.046 * k), (0.7, 0.056 * k), (1, 0.052 * k)])
    palm_thick = Curve1([(0, 0.017 * k), (0.3, 0.020 * k), (0.7, 0.019 * k), (1, 0.016 * k)])
    points = [wrist + along * (0.074 * k * i / 9 - 0.006) for i in range(10)]
    sweep(mb, points, side, lambda i: oval(palm_width(i / 9) / 2, palm_thick(i / 9) / 2, 16, 2.6))
    knuckles = wrist + along * 0.068 * k

    def finger(start, direction, bend, lengths, radius, tip=0.78):
        """A finger from the start: its joints bend toward the palm by the angles (degrees)."""
        points = [start - direction * 0.010, start]
        angle = 0.0
        for length, turn in zip(lengths, bend):
            angle += math.radians(turn)
            step = direction * math.cos(angle) + palm_normal * math.sin(angle)
            points.append(points[-1] + step * length)
        path, share = spline_path(points, 14)
        rings = sweep(mb, path, side, lambda i: oval(radius * (1 - (1 - tip) * share[i]) * (0.72 if i == 13 else 1.0),
                                                     radius * (1 - (1 - tip) * share[i]) * (0.72 if i == 13 else 1.0), 10),
                      cap_start=True, cap_end=False)
        mb.fan(rings[-1], path[-1] + (path[-1] - path[-2]).normalized() * radius * 0.55)

    for offset, length, radius, bend in ((0.0186, 0.058, 0.0060, (12, 20, 18)), (0.0063, 0.065, 0.0062, (16, 24, 20)),
                                         (-0.0060, 0.060, 0.0059, (20, 27, 22)), (-0.0178, 0.047, 0.0053, (24, 30, 24))):
        finger(knuckles + side * offset * k, along, bend, (length * k * 0.42, length * k * 0.32, length * k * 0.26), radius * k)
    thumb_start = wrist + along * 0.026 * k + side * 0.017 * k + palm_normal * 0.004
    thumb_way = (along * 0.80 + side * 0.42 + palm_normal * 0.30).normalized()
    finger(thumb_start, thumb_way, (0, 16), (0.028 * k, 0.023 * k), 0.0078 * k, tip=0.82)
    return mb


def sleeve_mesh():
    """Her left sleeve: worn apart from the dress, from over the elbow, widening to a bell at the wrist."""
    mb = MB("sleeve")
    path, share = spline_path(ARM, 60)
    along = (ARM[-1] - ARM[-2]).normalized()
    start = next(i for i, s in enumerate(share) if s >= 0.455)
    points = path[start:] + [ARM[-1] + along * 0.018, ARM[-1] + along * 0.040]
    count = len(points)
    radius = Curve1([(0, 0.0312), (0.12, 0.0330), (0.35, 0.0368), (0.6, 0.0435), (0.85, 0.0520), (1, 0.0585)])
    back = Curve1([(0, 0.0), (0.5, 0.004), (1, 0.016)])
    moved = [p + Vector((0, back(i / (count - 1)), 0)) for i, p in enumerate(points)]
    rings = sweep(mb, moved, Vector((1, 0, 0)),
                  lambda i: oval(radius(i / (count - 1)), radius(i / (count - 1)) * 1.04, 28), cap_start=False, cap_end=False)
    faces_per_row = 28
    total = len(mb.f)
    for index in range(total - 2 * faces_per_row, total):
        mb.m[index] = 1
    # The band that holds it up.
    band = MB("band")
    band_points = path[start - 2:start + 3]
    sweep(band, band_points, Vector((1, 0, 0)), lambda i: oval(0.0338 + (0.0015 if 0 < i < 4 else 0), 0.0350 + (0.0015 if 0 < i < 4 else 0), 28),
          mat=1, cap_start=False, cap_end=False)
    return mb.merge(band)


LEG = [Vector((0.0735, 0.008, 0.885)), Vector((0.075, 0.006, 0.800)), Vector((0.062, 0.000, 0.640)),
       Vector((0.048, -0.006, 0.470)), Vector((0.046, 0.008, 0.330)), Vector((0.045, 0.010, 0.200)),
       Vector((0.044, 0.010, 0.090)), Vector((0.044, 0.010, 0.045))]
LEG_RADII = Curve1([(0.045, (0.0215, 0.0255)), (0.09, (0.0200, 0.0240)), (0.20, (0.0250, 0.0280)), (0.33, (0.0335, 0.0372)),
                    (0.42, (0.0322, 0.0348)), (0.47, (0.0360, 0.0385)), (0.52, (0.0430, 0.0460)), (0.64, (0.0590, 0.0640)),
                    (0.80, (0.0750, 0.0830)), (0.885, (0.0745, 0.0840))])
STOCKING_TOP, BOOT_TOP = 0.612, 0.428


def leg_path():
    return spline_path(LEG, 110)[0]


def leg_mesh():
    mb = MB("leg")
    points = [p for p in leg_path() if p.z >= 0.55]
    sweep(mb, points, Vector((1, 0, 0)), lambda i: oval(*LEG_RADII(points[i].z), 24))
    return mb


def stocking_mesh():
    """Her left stocking: white, to over the knee, a green band with a gold edge at its top."""
    mb = MB("stocking")
    path = leg_path()
    points = [p for p in path if 0.39 <= p.z <= STOCKING_TOP]
    sweep(mb, points, Vector((1, 0, 0)), lambda i: oval(*(r + 0.0022 for r in LEG_RADII(points[i].z)), 24))
    band = [p for p in path if STOCKING_TOP - 0.030 <= p.z <= STOCKING_TOP + 0.002]
    sweep(mb, band, Vector((1, 0, 0)), lambda i: oval(*(r + 0.0040 for r in LEG_RADII(band[i].z)), 24), mat=1)
    edge = [p for p in path if STOCKING_TOP - 0.004 <= p.z <= STOCKING_TOP + 0.006]
    sweep(mb, edge, Vector((1, 0, 0)), lambda i: oval(*(r + 0.0052 for r in LEG_RADII(edge[i].z)), 24), mat=2)
    return mb


def boot_mesh():
    """Her left boot: to the knee with a turned cuff, a small heel, a pointed toe."""
    mb = MB("boot")
    path = leg_path()
    shaft = [p for p in path if p.z <= BOOT_TOP]
    sweep(mb, shaft, Vector((1, 0, 0)), lambda i: oval(*(r + 0.0048 for r in LEG_RADII(shaft[i].z)), 24))
    cuff = [p for p in path if BOOT_TOP - 0.050 <= p.z <= BOOT_TOP + 0.008]

    def cuff_ring(i):
        swell = 0.0075 + 0.0065 * math.sin(math.pi * i / (len(cuff) - 1)) ** 0.6
        return oval(*(r + swell for r in LEG_RADII(cuff[i].z)), 24)
    sweep(mb, cuff, Vector((1, 0, 0)), cuff_ring)
    rim = [p for p in path if BOOT_TOP - 0.002 <= p.z <= BOOT_TOP + 0.013]
    sweep(mb, rim, Vector((1, 0, 0)), lambda i: oval(*(r + 0.0120 for r in LEG_RADII(rim[i].z)), 24), mat=1)

    # The foot, its toe turned out a little; the sole lifts under the arch, so the heel reads.
    foot = MB("foot")
    half = Curve1([(0, 0.017), (0.1, 0.0255), (0.3, 0.0300), (0.6, 0.0365), (0.8, 0.0325), (0.93, 0.0205), (1, 0.008)])
    top = Curve1([(0, 0.058), (0.1, 0.082), (0.25, 0.086), (0.4, 0.068), (0.6, 0.047), (0.8, 0.034), (0.93, 0.026), (1, 0.019)])
    bottom = Curve1([(0, 0.003), (0.06, 0.0), (0.20, 0.0), (0.30, 0.010), (0.44, 0.012), (0.56, 0.002), (0.64, 0.0), (0.86, 0.0),
                     (1, 0.008)])
    rows = 30
    rings = []
    for i in range(rows):
        s = i / (rows - 1)
        y = 0.042 - 0.198 * s
        zc, zh = (top(s) + bottom(s)) / 2, (top(s) - bottom(s)) / 2
        ring = []
        for k in range(24):
            a = 2 * math.pi * k / 24
            c, sn = math.cos(a), math.sin(a)
            power = 2.1 if sn >= 0 else 3.4
            ring.append(Vector((half(s) * math.copysign(abs(c) ** (2 / power), c), y, zc + zh * math.copysign(abs(sn) ** (2 / power), sn))))
        rings.append(foot.add(ring))
    for r0, r1 in zip(rings, rings[1:]):
        foot.bridge(r0, r1)
    foot.fan(rings[0], (0, 0.044, 0.030), flip=True)
    foot.fan(rings[-1], (0, -0.160, 0.0135))
    for index in range((rows - 1) * 24):
        if index % 24 in (15, 16, 17, 18, 19, 20):
            foot.m[index] = 2
    turn = Matrix.Rotation(math.radians(9), 3, "Z")
    foot.v = [tuple(turn @ Vector((v[0] * FOOT[0], v[1] * FOOT[1], v[2])) + Vector((FOOT[2], 0.010, 0))) for v in foot.v]
    return mb.merge(foot)


def build(m, want):
    made = []
    if want("body"):
        made.append(torso_shell("torso", 0.78, 1.36, 0.0, 110, caps=True, count=128).build([m["skin"]]))
        arm = arm_mesh()
        made.append(arm.build([m["skin"]]))
        made.append(arm.mirrored("arm-right").build([m["skin"]]))
        leg = leg_mesh()
        made.append(leg.build([m["skin"]]))
        made.append(leg.mirrored("leg-right").build([m["skin"]]))
    if want("outfit"):
        bodice = torso_shell("bodice", 1.045, 1.305, 0.005, 64, count=128)
        for index in range(len(bodice.f)):
            if index % 128 in (0, 127):
                bodice.m[index] = 1
        made.append(bodice.build([m["white"], m["gold"]]))
        belt = torso_shell("belt", 0.985, 1.085, 0.0095, 10)
        for z0 in (0.981, 1.078):
            rim = torso_shell("rim", z0, z0 + 0.011, 0.0125, 3)
            belt.merge(MB("rim-face").merge(rim), 1)
        a, df, db, cy = TORSO(1.035)
        front = Vector((0, cy - df - 0.0125, 1.035))
        ellipsoid(belt, front, Vector((0.021, 0, 0)), Vector((0, 0, 0.027)), Vector((0, -0.006, 0)), mat=1)
        ellipsoid(belt, front + Vector((0, -0.005, 0)), Vector((0.011, 0, 0)), Vector((0, 0, 0.015)), Vector((0, -0.005, 0)), mat=2)
        made.append(belt.build([m["leather"], m["gold"], m["gem"]]))
        made.append(skirt_mesh("skirt", 1.0, SKIRT_TOP, SKIRT_LENGTH, 16, 0.075, 0.012, 2).build([m["green"], m["gold"]]))
        made.append(skirt_mesh("underskirt", 0.955, 0.990, 0.322, 32, 0.038, 0.006, 0).build([m["white"], m["white"]]))
        made.append(cape_mesh().build([m["green-dark"], m["gold"]]))
        collar = MB("collar")
        revolve(collar, [(0.0415, 1.360), (0.0445, 1.371), (0.0495, 1.382), (0.0468, 1.3825), (0.0418, 1.371), (0.0388, 1.360)],
                (0, 0.010))
        made.append(collar.build([m["white"]]))
        brooch = MB("brooch")
        p, n = cape(0.22, 0, 0.004)
        across = Vector((1, 0, 0))
        upward = n.cross(across)
        ellipsoid(brooch, p, across * 0.018, upward * 0.018, n * 0.006)
        ellipsoid(brooch, p + n * 0.005, across * 0.0095, upward * 0.0095, n * 0.006, mat=1)
        made.append(brooch.build([m["gold"], m["gem"]]))
        sleeve = sleeve_mesh()
        made.append(sleeve.build([m["white"], m["gold"]]))
        made.append(sleeve.mirrored("sleeve-right").build([m["white"], m["gold"]]))
        boot = boot_mesh()
        made.append(boot.build([m["leather"], m["gold"], m["leather-dark"]]))
        made.append(boot.mirrored("boot-right").build([m["leather"], m["gold"], m["leather-dark"]]))
        stocking = stocking_mesh()
        made.append(stocking.build([m["white"], m["green"], m["gold"]]))
        made.append(stocking.mirrored("stocking-right").build([m["white"], m["green"], m["gold"]]))
    return made
