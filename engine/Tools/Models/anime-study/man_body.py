# The anime human man's body and outfit (scratch, the manager's): the elf's construction (body.py) with his own
# tables: a broad-shouldered trunk, thicker limbs, larger hands and feet; a blue tunic over a white shirt, bracers,
# a belt with a sword, a red scarf, slate trousers, knee boots.
import math

from mathutils import Vector

import body
from head import strand
from kit2 import MB, Curve1, ellipsoid, oval, spline_path, sweep

body.TORSO = Curve1([(0.78, (0.122, 0.080, 0.088, 0.005)), (0.83, (0.134, 0.086, 0.096, 0.008)),
                     (0.88, (0.136, 0.088, 0.098, 0.010)), (0.95, (0.128, 0.084, 0.088, 0.008)),
                     (1.03, (0.120, 0.081, 0.080, 0.004)), (1.10, (0.134, 0.090, 0.088, 0.004)),
                     (1.17, (0.154, 0.100, 0.096, 0.006)), (1.24, (0.162, 0.097, 0.100, 0.010)),
                     (1.30, (0.146, 0.078, 0.092, 0.014)), (1.335, (0.098, 0.060, 0.070, 0.015)),
                     (1.36, (0.054, 0.048, 0.052, 0.012))])
body.bust = lambda x, z: 0.0
body.ARM = [Vector((0.108, 0.008, 1.254)), Vector((0.181, 0.006, 1.270)), Vector((0.220, 0.004, 1.190)),
            Vector((0.246, 0.000, 1.082)), Vector((0.264, -0.024, 0.975)), Vector((0.278, -0.054, 0.868))]
body.ARM_RADII = Curve1([(0, (0.032, 0.036)), (0.10, (0.0445, 0.0465)), (0.18, (0.043, 0.044)), (0.304, (0.038, 0.039)),
                         (0.46, (0.033, 0.034)), (0.538, (0.031, 0.032)), (0.64, (0.033, 0.0345)), (0.768, (0.030, 0.031)),
                         (0.92, (0.023, 0.026)), (1, (0.020, 0.0245))])
body.HAND = 1.22
body.LEG = [Vector((0.076, 0.008, 0.885)), Vector((0.078, 0.006, 0.800)), Vector((0.072, 0.000, 0.640)),
            Vector((0.064, -0.006, 0.470)), Vector((0.061, 0.008, 0.330)), Vector((0.059, 0.010, 0.200)),
            Vector((0.057, 0.010, 0.090)), Vector((0.057, 0.010, 0.045))]
body.LEG_RADII = Curve1([(0.045, (0.030, 0.035)), (0.09, (0.028, 0.033)), (0.20, (0.034, 0.037)), (0.33, (0.046, 0.050)),
                         (0.42, (0.043, 0.045)), (0.47, (0.045, 0.047)), (0.52, (0.048, 0.050)), (0.64, (0.060, 0.064)),
                         (0.80, (0.074, 0.080)), (0.885, (0.073, 0.080))])
body.BOOT_TOP = 0.415
body.FOOT = (1.12, 1.16, 0.057)
# The tunic's skirt: from under the belt to the upper thigh, a few soft folds.
body.SKIRT_A = Curve1([(0, 0.128), (0.3, 0.150), (1, 0.170)])
body.SKIRT_D = Curve1([(0, 0.090), (0.3, 0.108), (1, 0.126)])
body.SKIRT_TOP, body.SKIRT_LENGTH, body.SKIRT_CY = 0.990, 0.240, 0.010


def along_arm(name, first, last, inflate, mat=0, count=60, seg=24, swell=None, closed=False):
    """A sleeve-like tube over the arm between two shares of its length."""
    mb = MB(name)
    path, share = spline_path(body.ARM, count)
    chosen = [i for i, s in enumerate(share) if first <= s <= last]
    points = [path[i] for i in chosen]

    def section(k):
        rn, rb = body.ARM_RADII(share[chosen[k]])
        extra = inflate + (swell(k / (len(points) - 1)) if swell else 0.0)
        return oval(rb + extra, rn + extra, seg)
    # Turned by the forward direction, which the arm's line never runs along (turned by "outward", the tube twisted
    # half a turn where the line passes over the shoulder's top).
    sweep(mb, points, Vector((0, -1, 0)), section, mat=mat, cap_start=closed, cap_end=False)
    return mb


def sword_mesh():
    """A sword in its scabbard at his left hip, hung from the belt, the grip forward."""
    mb = MB("sword")
    throat = Vector((0.176, -0.050, 1.020))
    tip = Vector((0.196, 0.235, 0.530))
    way = (tip - throat).normalized()
    flat = Vector((1, 0, 0))                                         # the blade's flat faces out
    points = [throat + (tip - throat) * (i / 23) for i in range(24)]

    def scabbard(i):
        s = i / 23
        wide = 0.034 * (1 - 0.42 * s) * (0.55 if i == 23 else 1.0)
        return oval(0.0115, wide, 16, 2.6)
    rings = sweep(mb, points, flat, scabbard, mat=0)
    faces = 16
    for index in range(len(mb.f)):
        row = index // faces
        if row in (0, 1) or row >= 20:
            mb.m[index] = 1                                          # the throat's band and the tip's cap, gold
    # The guard, the grip, the pommel.
    guard = throat - way * 0.012
    across = way.cross(flat).normalized()
    ellipsoid(mb, guard, across * 0.070, flat * 0.014, way * 0.012, mat=1, seg=20, rows=8)
    grip = [guard - way * (0.012 + 0.105 * i / 7) for i in range(8)]
    sweep(mb, grip, flat, lambda i: oval(0.0120, 0.0145, 12), mat=2)
    ellipsoid(mb, guard - way * 0.128, across * 0.017, flat * 0.014, way * 0.016, mat=1, seg=16, rows=8)
    return mb


def build(m, want):
    made = []
    if want("body"):
        made.append(body.torso_shell("torso", 0.78, 1.36, 0.0, 60, caps=True, count=96).build([m["skin"]]))
        arm = body.arm_mesh()
        made.append(arm.build([m["skin"]]))
        made.append(arm.mirrored("arm-right").build([m["skin"]]))
        leg = body.leg_mesh()
        made.append(leg.build([m["skin"]]))
        made.append(leg.mirrored("leg-right").build([m["skin"]]))
    if want("outfit"):
        # The shirt's sleeves, the tunic's short ones over them, the bracers.
        sleeve = along_arm("shirt-sleeve", 0.10, 0.93, 0.0050)
        sleeve.merge(along_arm("cap", 0.0, 0.270, 0.0125, mat=1, closed=True))
        sleeve.merge(along_arm("cap-trim", 0.245, 0.282, 0.0150, mat=2))
        sleeve.merge(along_arm("bracer", 0.62, 0.955, 0.0095, mat=3, swell=lambda u: 0.0025 * math.sin(math.pi * u)))
        sleeve.merge(along_arm("bracer-top", 0.612, 0.640, 0.0125, mat=2))
        sleeve.merge(along_arm("bracer-end", 0.935, 0.962, 0.0120, mat=2))
        materials = [m["white"], m["blue"], m["gold"], m["leather"]]
        made.append(sleeve.build(materials))
        made.append(sleeve.mirrored("sleeve-right").build(materials))
        # The tunic: the trunk's part, its skirt, the collar's trim.
        tunic = body.torso_shell("tunic", 0.975, 1.350, 0.0070, 60, count=128)
        for index in range(len(tunic.f)):
            if index % 128 in (0, 127):
                tunic.m[index] = 1
        tunic.merge(body.torso_shell("collar", 1.336, 1.356, 0.0105, 4, count=128), 1)
        made.append(tunic.build([m["blue"], m["gold"]]))
        made.append(body.skirt_mesh("tunic-skirt", 1.0, body.SKIRT_TOP, body.SKIRT_LENGTH, 8, 0.030, 0.004, 2).build([m["blue"], m["gold"]]))
        # The belt and its buckle.
        belt = body.torso_shell("belt", 0.985, 1.048, 0.0130, 8, count=96)
        for z0 in (0.981, 1.041):
            belt.merge(body.torso_shell("rim", z0, z0 + 0.010, 0.0155, 3, count=96), 1)
        a, df, db, cy = body.TORSO(1.016)
        front = Vector((0, cy - df - 0.0160, 1.016))
        ellipsoid(belt, front, Vector((0.026, 0, 0)), Vector((0, 0, 0.022)), Vector((0, -0.006, 0)), mat=1)
        ellipsoid(belt, front + Vector((0, -0.004, 0)), Vector((0.015, 0, 0)), Vector((0, 0, 0.012)), Vector((0, -0.004, 0)), mat=0)
        made.append(belt.build([m["leather"], m["gold"]]))
        # The scarf: a thick ring round the neck, its end down the back.
        scarf = MB("scarf")
        profile = [(0.058 + 0.023 * math.cos(2 * math.pi * k / 12), 1.356 + 0.019 * math.sin(2 * math.pi * k / 12)) for k in range(12)]
        body.revolve(scarf, profile, (0, 0.010), count=48)
        # Two ends from a knot behind his right shoulder: a long one and a short one, wide and blunt.
        knot = Vector((-0.050, 0.070, 1.360))
        ellipsoid(scarf, knot, Vector((0.022, 0.010, 0)), Vector((0, 0, 0.022)), Vector((-0.008, 0.018, 0)), seg=16, rows=8)
        long_end = [(knot + Vector((0.0, 0.006, -0.004)), Vector((-0.3, 1, 0.3)).normalized()),
                    (Vector((-0.062, 0.112, 1.320)), Vector((-0.2, 1, 0.2)).normalized()),
                    (Vector((-0.078, 0.128, 1.250)), Vector((-0.1, 1, 0)).normalized()),
                    (Vector((-0.090, 0.128, 1.180)), Vector((-0.1, 1, 0)).normalized()),
                    (Vector((-0.094, 0.134, 1.115)), Vector((-0.1, 1, -0.1)).normalized())]
        strand(scarf, long_end, Curve1([(0, 0.040), (0.3, 0.064), (1, 0.092)]), 0.0060, rings=30, seg=12, taper=0.045, root=0.08, flat=0.6)
        short_end = [(knot + Vector((-0.006, 0.004, -0.004)), Vector((-0.6, 0.8, 0.2)).normalized()),
                     (Vector((-0.094, 0.098, 1.322)), Vector((-0.6, 0.8, 0.1)).normalized()),
                     (Vector((-0.124, 0.104, 1.268)), Vector((-0.6, 0.8, 0)).normalized()),
                     (Vector((-0.140, 0.104, 1.212)), Vector((-0.6, 0.8, 0)).normalized())]
        strand(scarf, short_end, Curve1([(0, 0.036), (0.3, 0.056), (1, 0.078)]), 0.0060, rings=24, seg=12, taper=0.05, root=0.08, flat=0.6)
        made.append(scarf.build([m["red"]]))
        made.append(sword_mesh().build([m["leather-dark"], m["gold"], m["leather"]]))
        # The trousers and the boots.
        trousers = MB("trousers")
        points = [p for p in body.leg_path() if p.z >= 0.38]
        sweep(trousers, points, Vector((1, 0, 0)), lambda i: oval(*(r + 0.0045 for r in body.LEG_RADII(points[i].z)), 24))
        made.append(trousers.build([m["slate"]]))
        made.append(trousers.mirrored("trousers-right").build([m["slate"]]))
        boot = body.boot_mesh()
        made.append(boot.build([m["leather"], m["gold"], m["leather-dark"]]))
        made.append(boot.mirrored("boot-right").build([m["leather"], m["gold"], m["leather-dark"]]))
    return made
