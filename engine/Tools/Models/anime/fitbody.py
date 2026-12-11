# The six fit bodies of the new style (from the manager's fit builders of 2026-12-02, claude-work/gm2/anime-fit/
# fitbody.py, as approved, GP-11j): a woman and a man, each slender, average and strong, in plain close-fitting
# underclothes. The woman's average body is the elf study's as the user shaped it, the man's the study's man; a build
# changes girths and muscle, never a height or the head (the user, 2026-12-02). `configure` sets the shared tables of
# body.py and kit2.py to one figure's (from their pristine values each time, so one Blender session builds any number
# of figures in any order); the pieces below are made from them. How finely: detail.py.
import json
import math
import os

from mathutils import Vector

import body
import detail
import kit2
from kit2 import MB, Curve1, oval, spline_path, sweep

HERE = os.path.dirname(os.path.abspath(__file__))

MAN_TORSO = [(0.78, (0.128, 0.080, 0.088, 0.005)), (0.83, (0.142, 0.086, 0.096, 0.008)),
             (0.88, (0.146, 0.088, 0.098, 0.010)), (0.95, (0.132, 0.084, 0.088, 0.008)),
             (1.03, (0.120, 0.081, 0.080, 0.004)), (1.10, (0.134, 0.090, 0.088, 0.004)),
             (1.17, (0.154, 0.100, 0.096, 0.006)), (1.24, (0.162, 0.097, 0.100, 0.010)),
             (1.30, (0.146, 0.078, 0.092, 0.014)), (1.335, (0.098, 0.060, 0.070, 0.015)),
             (1.36, (0.054, 0.048, 0.052, 0.012))]
MAN_ARM = [(0.108, 0.008, 1.254), (0.181, 0.006, 1.270), (0.220, 0.004, 1.190), (0.246, 0.000, 1.082),
           (0.264, -0.024, 0.975), (0.278, -0.054, 0.868)]
MAN_ARM_RADII = [(0, (0.032, 0.036)), (0.10, (0.0445, 0.0465)), (0.18, (0.043, 0.044)), (0.304, (0.038, 0.039)),
                 (0.46, (0.033, 0.034)), (0.538, (0.031, 0.032)), (0.64, (0.033, 0.0345)), (0.768, (0.030, 0.031)),
                 (0.92, (0.023, 0.026)), (1, (0.020, 0.0245))]
MAN_LEG = [(0.076, 0.008, 0.885), (0.078, 0.006, 0.800), (0.072, 0.000, 0.640), (0.064, -0.006, 0.470),
           (0.061, 0.008, 0.330), (0.059, 0.010, 0.200), (0.057, 0.010, 0.090), (0.057, 0.010, 0.045)]
MAN_LEG_RADII = [(0.045, (0.030, 0.035)), (0.09, (0.028, 0.033)), (0.20, (0.034, 0.037)), (0.33, (0.046, 0.050)),
                 (0.42, (0.043, 0.045)), (0.47, (0.045, 0.047)), (0.52, (0.048, 0.050)), (0.64, (0.060, 0.064)),
                 (0.80, (0.071, 0.079)), (0.885, (0.071, 0.080))]

# What a build changes, as factors on the average body of its sex.
BUILDS = {
    ("woman", "average"): {},
    ("woman", "slender"): dict(hips=0.90, waist=0.93, chest=0.94, shoulders=0.96, depth=0.92, bust=(0.86, 0.66), arm=0.88,
                               thigh=0.87, calf=0.92, neck=0.95),
    ("woman", "strong"): dict(hips=1.05, waist=1.15, chest=1.09, shoulders=1.11, depth=1.07, bust=(1.0, 1.0), arm=1.27,
                              thigh=1.15, calf=1.17, neck=1.12),
    ("man", "average"): {},
    ("man", "slender"): dict(hips=0.93, waist=0.91, chest=0.90, shoulders=0.93, depth=0.90, arm=0.85, thigh=0.88, calf=0.91,
                             neck=0.90),
    ("man", "strong"): dict(hips=1.09, waist=1.10, chest=1.13, shoulders=1.11, depth=1.13, arm=1.27, thigh=1.17, calf=1.15,
                            neck=1.17),
}
PART_OF_HEIGHT = {0.78: "hips", 0.83: "hips", 0.88: "hips", 0.95: "hips", 1.03: "waist", 1.10: "waist", 1.17: "chest",
                  1.24: "shoulders", 1.30: "shoulders", 1.335: "neck", 1.36: "neck"}
NECK = {"woman": [(0, (0.038, 0.035)), (0.35, (0.0312, 0.0298)), (0.7, (0.0290, 0.0285)), (1, (0.0290, 0.0290))],
        "man": [(0, (0.052, 0.047)), (0.35, (0.0415, 0.0395)), (0.7, (0.0390, 0.0380)), (1, (0.0385, 0.0385))]}
STATE = {}
# The game's rest skeleton of the human body of each sex (GM2's human-<sex>-average, Assets/Models/humanoid/bodies: each
# bone's head and tail in its rest, as the manager's builders read it): the fit bodies' limbs lie along its directions.
REST = {}
for _sex, _name in (("woman", "human-female-average"), ("man", "human-male-average")):
    with open(os.path.join(HERE, "rest", _name + ".json")) as _file:
        REST[_sex] = json.load(_file)

# The tables configure changes, as body.py and kit2.py define them (the average woman's; kit2's stretch of hers).
PRISTINE = {"body": {name: getattr(body, name) for name in ("TORSO", "BUST", "ARM", "ARM_RADII", "HAND", "HAND_DROP", "HAND_SOCKET", "FOOT",
                                                            "LEG", "LEG_RADII", "CAPE_SIDE", "CAPE_FRONT", "CAPE_BACK")},
            "kit2": {name: getattr(kit2, name) for name in ("STRETCH", "NECK", "HEAD_LIFT")}}


def restore():
    """body.py's and kit2.py's tables as they are defined (before any configure)."""
    for module, names in ((body, PRISTINE["body"]), (kit2, PRISTINE["kit2"])):
        for name, value in names.items():
            setattr(module, name, value)
    STATE.clear()


def direction(rest, bone, child):
    """The game's rest direction of a bone: from its joint to the next one's."""
    return (Vector(rest[child]["head"]) - Vector(rest[bone]["head"])).normalized()


def unlifted(z):
    """A built height below the neck as the height it is modelled at."""
    return z / kit2.STRETCH


def knots(curve):
    return [(float(t), tuple(float(x) for x in v)) for t, v in zip(curve.t, curve.v)]


def configure(sex, build):
    """Sets the shared body module's tables to this figure's, and the height stretch of its sex."""
    restore()
    f = BUILDS[(sex, build)]
    g = lambda key: f.get(key, 1.0)      # noqa: E731
    if sex == "man":
        torso, arm, arm_radii, leg, leg_radii = MAN_TORSO, MAN_ARM, MAN_ARM_RADII, MAN_LEG, MAN_LEG_RADII
        kit2.STRETCH, kit2.NECK = 1.115, 1.10
        body.BUST = (0.058, 1.160, 0.066, 0.082, 0.062, 0.0)
        body.HAND, body.FOOT = 1.22, (1.12, 1.16, 0.057)
    else:
        torso, arm, arm_radii = knots(body.TORSO), [tuple(v) for v in body.ARM], knots(body.ARM_RADII)
        leg, leg_radii = [tuple(v) for v in body.LEG], knots(body.LEG_RADII)
        kit2.STRETCH, kit2.NECK = 1.065, 1.22
        wide, deep = f.get("bust", (1.0, 1.0))
        cx, cz, rx, up, down, depth = body.BUST
        body.BUST = (cx * (0.5 + 0.5 * wide), cz, rx * wide, up * wide, down * wide, depth * deep)
        body.HAND, body.FOOT = 1.0, (0.88, 1.0, 0.044)
    kit2.HEAD_LIFT = kit2.lifted(kit2.CHIN) - kit2.CHIN
    rows = []
    for z, (a, df, db, cy) in torso:
        part = PART_OF_HEIGHT[round(z, 3)]
        d = g("neck") if part == "neck" else g("depth")
        rows.append((z, (a * g(part), df * d, db * d, cy)))
    body.TORSO = Curve1(rows)
    shift = dict(torso)[1.30][0] * (g("shoulders") - 1.0)
    # The limbs run along the game's rest directions (its human body of this sex), at this figure's own lengths: the
    # clips are keyed from that rest, so a body resting otherwise would stand and move wrongly in them.
    rest = REST[sex]
    shoulder = Vector(arm[1]) + Vector((shift, 0, 0))
    lengths = (0.240, 0.232) if sex == "woman" else (0.268, 0.252)
    top = Vector((shoulder.x, shoulder.y, kit2.lifted(shoulder.z)))
    elbow = top + direction(rest, "upper_arm.L", "forearm.L") * lengths[0]
    wrist = elbow + direction(rest, "forearm.L", "hand.L") * lengths[1]
    points = [top + Vector((-0.050 if sex == "woman" else -0.070, 0.002, -0.012)), top, top.lerp(elbow, 0.5), elbow,
              elbow.lerp(wrist, 0.5), wrist]
    body.ARM = [Vector((q.x, q.y, unlifted(q.z))) for q in points]
    body.HAND_DROP = 0.0
    body.ARM_RADII = Curve1([(s, (rn * g("arm"), rb * g("arm"))) for s, (rn, rb) in arm_radii])
    rows = []
    for z, (rn, rb) in leg_radii:
        k = g("thigh") if z >= 0.50 else g("calf") if 0.15 <= z <= 0.44 else (g("thigh") + g("calf")) / 2 if z > 0.44 else g("calf") ** 0.5
        rows.append((z, (rn * k, rb * k)))
    body.LEG_RADII = Curve1(rows)
    # the thigh's outer side meets the hip's (the outline runs on from one to the other); the thighs meet at the middle
    at_hip = body.LEG_RADII(0.862)[0]
    hip_x = max(body.TORSO(0.862)[0] - at_hip - 0.002, at_hip - 0.007)
    hip = Vector((hip_x, 0.007, kit2.lifted(0.862)))
    knee = hip + direction(rest, "thigh.L", "shin.L") * (kit2.lifted(0.862) - kit2.lifted(0.470))
    ankle = knee + direction(rest, "shin.L", "foot.L") * (kit2.lifted(0.470) - kit2.lifted(0.090))

    def on_leg(z):
        zl = kit2.lifted(z)
        a, b = (hip, knee) if zl >= knee.z else (knee, ankle)
        q = a.lerp(b, (a.z - zl) / (a.z - b.z))
        return Vector((q.x, q.y, z))
    calf = on_leg(0.330) + Vector((0, 0.008, 0))
    body.LEG = [on_leg(0.885), on_leg(0.800), on_leg(0.640), on_leg(0.470), calf, on_leg(0.200), on_leg(0.090), on_leg(0.045)]
    body.FOOT = (body.FOOT[0], body.FOOT[1], on_leg(0.090).x)
    STATE.update(sex=sex, build=build, neck=g("neck"))


def joints():
    """The skeleton's joints as the game's rig asks for them (rig.bone_table), at the figure's built heights. The trunk's
    stand as on the game's body: the belly's joint 18 hundredths of the way from the pelvis to the neck's base, the
    ribs' 54."""
    def J(x, y, z):
        return Vector((x, y, kit2.lifted(z)))
    elbow, wrist, shoulder = body.ARM[3], body.ARM[5], body.ARM[1]
    j = {"pelvis": J(0, 0.008, TRUNK["pelvis"]), "belly": J(0, 0.004, TRUNK["belly"]), "ribs": J(0, 0.004, TRUNK["ribs"]),
         "chest": J(0, 0.010, 1.220), "neck0": J(0, 0.013, TRUNK["neck0"]), "neck1": J(0, 0.004, 1.396)}
    for tag, s in (("L", 1), ("R", -1)):
        j["shoulder" + tag] = J(s * shoulder.x, shoulder.y, shoulder.z)
        j["elbow" + tag] = J(s * elbow.x, elbow.y, elbow.z)
        j["wrist" + tag] = J(s * wrist.x, wrist.y, wrist.z)
        hip = body.LEG[0].lerp(body.LEG[1], (0.885 - 0.862) / 0.085)
        j["hip" + tag] = J(s * hip.x, 0.007, 0.862)
        j["knee" + tag] = J(s * body.LEG[3].x, body.LEG[3].y, body.LEG[3].z)
        j["ankle" + tag] = J(s * body.LEG[6].x, body.LEG[6].y, body.LEG[6].z)
    return j


TRUNK = {"pelvis": 0.897, "belly": 0.976, "ribs": 1.134, "neck0": 1.335}


def neck_mesh():
    mb = MB("neck")
    anchors = [Vector((0, 0.016, 1.300)), Vector((0, 0.010, 1.335)), Vector((0, 0.000, 1.375)), Vector((0, -0.009, 1.430))]
    path, share = spline_path(anchors, detail.count("neck", "rings"))
    k = STATE["neck"]
    radii = Curve1([(t, (a * k, b * k)) for t, (a, b) in NECK[STATE["sex"]]])
    around = detail.count("neck", "around")
    sweep(mb, path, Vector((1, 0, 0)), lambda i: oval(*radii(share[i]), around))
    return mb


def trunk_mesh():
    """The bare trunk from under the shorts' top up to the neck's base, closed at both ends."""
    return body.torso_shell("torso", 0.93, 1.36, 0.0, detail.count("torso", "rows"), caps=True, count=detail.count("torso", "around"))


HEM = {"woman": 0.685, "man": 0.640}        # where the shorts' legs end (modelled height)


def leg_mesh(hem):
    """A bare leg (the left) from inside the shorts' leg to the ankle: no skin lies under the shorts, so none can show
    through them in a deep pose."""
    mb = MB("leg")
    points = [p for p in body.leg_path() if 0.050 <= p.z <= hem + 0.045]
    around = detail.count("leg", "around")
    sweep(mb, points, Vector((1, 0, 0)), lambda i: oval(*body.LEG_RADII(points[i].z), around))
    return mb


def foot_mesh():
    """The left foot in a soft shoe: the study's boot's foot without its shaft, a short sock end round the ankle."""
    mb = MB("shoe")
    points = [p for p in body.leg_path() if p.z <= 0.118]
    around = detail.count("leg", "around")
    sweep(mb, points, Vector((1, 0, 0)), lambda i: oval(*(r + 0.0040 for r in body.LEG_RADII(points[i].z)), around))
    return mb.merge(body.foot_part())


def shorts_mesh(hem, trunk_rule, leg_rule):
    """Close shorts: the trunk's lower part and both legs to the hem."""
    around = detail.count("shorts", "around")
    mb = body.torso_shell("shorts", 0.776, 1.004, 0.0045, detail.count("shorts", "rows"), count=around)
    mb.fan(list(range(around)), (0, body.TORSO(0.776)[3], 0.768), flip=True)
    band = body.torso_shell("band", 0.982, 1.006, 0.0062, detail.count("shorts", "band"), count=around)
    mb.merge(band)
    mb.w = [trunk_rule(Vector(v)) for v in mb.v]
    leg = MB("shorts-leg")
    points = [p for p in body.leg_path() if hem <= p.z <= 0.874]
    leg_around = detail.count("leg", "around")
    sweep(leg, points, Vector((1, 0, 0)), lambda i: oval(*(r + 0.0056 for r in body.LEG_RADII(points[i].z)), leg_around),
          cap_start=False, cap_end=False)
    leg.w = [leg_rule(Vector(v)) for v in leg.v]
    mb.merge(leg)
    mb.merge(leg.mirrored())
    return mb


def top_mesh():
    """A close sleeveless top from the waist over the shoulders to the neck's base."""
    return body.torso_shell("top", 0.986, 1.340, 0.0036, detail.count("top", "rows"), count=detail.count("top", "around"))


BARE_SIDE = Curve1([(0, (0.046, 1.368)), (0.25, (0.082, 1.352)), (0.5, (0.118, 1.334)), (0.7, (0.142, 1.302)),
                    (0.85, (0.156, 1.258)), (1, (0.162, 1.208))])
BARE_FRONT = Curve1([(0, (0.040, 1.362)), (0.25, (0.052, 1.335)), (0.5, (0.070, 1.300)), (0.7, (0.100, 1.262)),
                     (0.85, (0.132, 1.230)), (1, (0.156, 1.196))])
BARE_BACK = Curve1([(0, (0.044, 1.366)), (0.25, (0.054, 1.342)), (0.5, (0.066, 1.308)), (0.7, (0.078, 1.268)),
                    (0.85, (0.085, 1.235)), (1, (0.088, 1.202))])


def drape_on_shoulders():
    """Long hair lies on the bare shoulders and back: the study's capelet lines drawn in to the body."""
    body.CAPE_SIDE, body.CAPE_FRONT, body.CAPE_BACK = BARE_SIDE, BARE_FRONT, BARE_BACK


def clear(p, margin):
    """A point pushed out of the trunk and hips by the margin (hanging hair)."""
    z = min(max(p.z, 0.78), 1.30)
    a, df, db, cy = body.TORSO(z)
    dx, dy = p.x, p.y - cy
    reach = math.hypot(dx, dy)
    if reach < 1e-6:
        return p
    s, c = dx / reach, dy / reach
    d = db if dy > 0 else df
    trunk = 1.06 / math.sqrt((s / a) ** 2 + (c / d) ** 2)
    if reach >= trunk + margin:
        return p
    k = (trunk + margin) / reach
    return Vector((dx * k, cy + dy * k, p.z))
