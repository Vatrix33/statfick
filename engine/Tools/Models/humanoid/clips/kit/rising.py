# Getting up again (GM5-92, "a clip of its own"; a sample until the user has judged its look):
# whoever lies as `death` leaves them is raised. They roll onto the right hand, which has the weapon, put the left foot down
# and push the hips off the ground, draw the right leg through under them onto its knee, and rise from the kneeling into the
# stance, the shield arm before them. Plain Python; samples() gives the keying source (poses.source).
#
# The legs' keys (poses.place) let a knee look ahead or along the foot's turn, which is enough for whoever stands. Here the
# right knee has a way of its own: its keys name where it is, and the leg's heading is worked out from where the trunk's
# keys put the hip (trunk_of, the keying figure's bones by their rest places); so is the hips' height while the thigh
# stands on the knee, and the left shoulder the shield's arm hangs on.
import math

from grips import SHIELD, arm_rolled, norm, roll_of, trunk
from poses import LAG, curve, dense, key, place, source
from reacting import absolute, death

# The keying figure's joints at rest: the trunk's (its place, its bone's way as y and z), the shoulders' and the hips'.
REST = {"hips": ((0.0, 0.004, 0.955), (-0.07597, 0.99711)), "spine": ((0.0, -0.004, 1.06), (0.00976, 0.99995)),
        "chest": ((0.0, -0.002, 1.265), (0.0688, 0.99763))}
SHOULDER = {"L": (0.202, 0.008, 1.432), "R": (-0.202, 0.008, 1.432)}
HIP = {"L": (0.094, 0.002, 0.900), "R": (-0.094, 0.002, 0.900)}
THIGH = 0.3854413                           # the thigh's length (metres)
LONG = 78                                   # the clip's length, frames
LAID = (0.43048, -0.22487, 0.87413)         # the way the fallen right elbow points (death's last frame)
KNEE = (-0.165, 0.255, 0.027)               # where the right knee comes down and stays while the hips pass over it, and its
DOWN, PASSED = 29, 42                       # joint's height over those frames, its skin on the ground
RESTS = [(29, 0.0095), (31, 0.0115), (34, 0.016), (38, 0.022), (42, 0.0325)]


def mul(a, b):
    return [[sum(a[i][k] * b[k][j] for k in range(3)) for j in range(3)] for i in range(3)]


def turned(m, v):
    return [sum(m[i][j] * v[j] for j in range(3)) for i in range(3)]


def inverse(m):
    return [[m[j][i] for j in range(3)] for i in range(3)]


def euler(angles):
    a, b, c = (math.radians(v) for v in angles)
    x = [[1, 0, 0], [0, math.cos(a), -math.sin(a)], [0, math.sin(a), math.cos(a)]]
    y = [[math.cos(b), 0, math.sin(b)], [0, 1, 0], [-math.sin(b), 0, math.cos(b)]]
    z = [[math.cos(c), -math.sin(c), 0], [math.sin(c), math.cos(c), 0], [0, 0, 1]]
    return mul(z, mul(y, x))


def trunk_of(pose, hips):
    """Where the trunk is when hips, spine and chest are turned as `pose` says (degrees from rest) and the hips moved by
    `hips` (metres from rest): the shoulders' places and the hip joints'."""
    def frame(name):
        y, z = REST[name][1]
        return [[-1, 0, 0], [0, y, z], [0, z, -y]]

    def parts(joints, root, at, way):
        """The joints of a bone at `at`, turned by `way` from rest."""
        return {side: [p + q for p, q in zip(at, turned(way, [a - b for a, b in zip(rest, root)]))] for side, rest in joints.items()}

    names, way = ["hips", "spine", "chest"], [[1, 0, 0], [0, 1, 0], [0, 0, 1]]
    at = [p + q for p, q in zip(REST["hips"][0], turned(frame("hips"), (-hips[0], hips[2], hips[1])))]
    for i, name in enumerate(names):
        f = frame(name)
        way = mul(way, mul(f, mul(euler(pose.get(name, (0, 0, 0))), inverse(f))))
        if name == "hips":
            thighs = parts(HIP, REST[name][0], at, way)
        if name == "chest":
            return parts(SHOULDER, REST[name][0], at, way), thighs
        at = [p + q for p, q in zip(at, turned(way, [a - b for a, b in zip(REST[names[i + 1]][0], REST[name][0])]))]


def towards(azimuth, tilt=0.0):
    """A way in space: `azimuth` degrees from ahead round the figure's right side (90: straight out, 180: behind), `tilt` up."""
    a, t = math.radians(azimuth), math.radians(tilt)
    return (-math.sin(a) * math.cos(t), -math.cos(a) * math.cos(t), math.sin(t))


def smooth(t, start, end):
    """0 before `start`, 1 after `end`, eased between."""
    s = max(0.0, min(1.0, (t - start) / (end - start)))
    return s * s * (3 - 2 * s)


def knelt(k):
    """The right leg of a key whose `knee` says where its knee is: turned so that it is there, and while it is on the ground the
    hips as high as the thigh stands on it."""
    t, foot = k["frame"], k["feet"]["R"]
    on = min(smooth(t, DOWN - 5, DOWN), 1 - smooth(t, PASSED, PASSED + 6))
    if on > 0:
        hip = trunk_of(k["pose"], k["hips"])[1]["R"]
        rests = curve(*zip(*RESTS))(max(DOWN, min(PASSED, t)))
        over = math.sqrt(max(0.0, THIGH ** 2 - (hip[0] - KNEE[0]) ** 2 - (hip[1] - KNEE[1]) ** 2))
        k["hips"][2] += on * (rests + over - hip[2])
    aim = min(smooth(t, 8, 14), 1 - smooth(t, PASSED, PASSED + 6))
    if aim > 0:
        hip = trunk_of(k["pose"], k["hips"])[1]["R"]
        ankle = [a + b for a, b in zip((-0.112, 0.012, 0.086), foot)]
        if t >= DOWN - 2:
            ankle[2] = 0.2135                              # the toes on the ground, the heel over them
        if math.dist(ankle, hip) < 0.195:                  # (further, and the shin being longer turns bake.py's thigh round)
            raise SystemExit(f"rise: the right knee folds too far in frame {t}")
        u = norm([a - b for a, b in zip(ankle, hip)])
        d = [a - b for a, b in zip(k["knee"], hip)]
        lam = -d[2] / u[2]
        f = [a + lam * b for a, b in zip(d, u)]
        # the leg looks along its heading and 0.6 of the foot's turn (bake.py); the foot keeps its own way
        yaw, looks = foot[4] + foot[5], foot[5] + 0.6 * foot[4]
        looks += aim * ((math.degrees(math.atan2(f[0], -f[1])) - looks + 180) % 360 - 180)
        foot[4] = (yaw - looks) / 0.4
        foot[5] = yaw - foot[4]
    del k["knee"]


def rise():
    lying = death()[-1]

    def at(frame, hips, spine, chest, neck, head, moved, left, right_, knee=KNEE):
        pose = {"hips": hips, "spine": spine, "chest": chest, "neck": neck, "head": head}
        k = key(frame, absolute(pose), hips=moved, feet={"L": place("L", *left), "R": place("R", *right_) + [0.0]})
        k["knee"] = list(knee)
        return k

    flat, toes = (0.05, -0.25, 0.0, 0, 4), (0.0, 0.62, 0.05, -70, -8)
    body = [
        dict(lying, frame=0, feet={"L": lying["feet"]["L"], "R": lying["feet"]["R"] + [0.0]}, knee=[-0.214, 0.118, 0.097]),
        at(8, [84, -2, 0], [-5, 0, 0], [-9, -1, 0], [-8, 4, 0], [-16, 10, 0], (0.0, 0.485, -0.754), (0.068, -0.29, 0.0, 30, 16), (-0.10, -0.20, 0.03, 26, -50), (-0.32, 0.18, 0.18)),
        at(11, [77, -5, -2], [-6, -1, -1], [-10, -2, -1], [-8, 5, 1], [-15, 11, 1], (-0.004, 0.475, -0.729), (0.06, -0.27, 0.0, 16, 10), (-0.06, -0.10, 0.045, 18, -48), (-0.37, 0.20, 0.17)),
        at(18, [56, -12, -8], [-7, -4, -3], [-13, -6, -5], [-6, 6, 2], [-12, 14, 2], (-0.02, 0.42, -0.685), flat, (0.03, 0.12, 0.05, 0, -40), (-0.46, 0.22, 0.12)),
        at(23, [45, -14, -10], [-9, -4, -4], [-16, -6, -5], [-5, 6, 3], [-8, 14, 3], (-0.03, 0.405, -0.54), flat, (0.06, 0.27, 0.012, -4, -34), (-0.40, 0.10, 0.12)),
        at(26, [29, -14, -9], [-11, -4, -3], [-18, -6, -4], [-4, 6, 2], [-6, 13, 3], (-0.03, 0.375, -0.465), flat, (0.03, 0.47, 0.045, -28, -20), (-0.27, 0.17, 0.08)),
        at(29, [14, -13, -6], [-12, -4, -2], [-18, -5, -3], [-4, 5, 2], [-4, 12, 2], (-0.03, 0.325, -0.44), flat, toes),
        at(33, [0, -11, -3], [-13, -3, -1], [-19, -3, -1], [-3, 4, 0], [-4, 9, 0], (-0.02, 0.23, -0.41), flat, toes),
        at(38, [-14, -9, 0], [-13, -2, 0], [-18, -2, 0], [-2, 2, 0], [-6, 6, 0], (-0.02, 0.115, -0.405), flat, toes),
        at(44, [-20, -10, 0], [-12, -2, 0], [-16, -2, 0], [2, 2, 0], [8, 6, 0], (-0.01, 0.05, -0.36), flat, (-0.02, 0.54, 0.05, -60, -14)),
        at(56, [-13, -18, 0], [-8, 1, 0], [-10, 1, 0], [3, 5, 0], [8, 9, 0], (0.0, 0.0, -0.10), flat, (-0.06, 0.27, 0.08, -26, -36))]
    for frame, up in ((68, 0.008), (LONG, 0.0)):
        body.append(dict(key(frame, trunk(0, -2) if up else None, hips=(0.0, 0.0, up), feet={"R": [0.0] * 6}), knee=list(KNEE)))

    # the weapon's hand: where the fist is, which way the weapon points, the knuckles, the elbow, blend
    down = (0.02, 0.01, -1.0)
    blade = [
        (0, (-0.34, 0.56, 0.02), (-0.49778, 0.86615, -0.04481), (-0.51236, -0.33536, -0.79059), LAID, 1.0),
        (8, (-0.38, 0.62, 0.03), towards(148, -1), (-0.25, -0.15, -0.95), (0.10, -0.50, 0.85), 1.0),
        (13, (-0.40, 0.67, 0.03), towards(147), down, (0.0, -0.80, 0.55), 1.0),
        (19, (-0.40, 0.68, 0.03), towards(145), down, (0.15, -0.95, 0.20), 1.0),
        (21, (-0.40, 0.68, 0.032), towards(136, 1), down, (0.42, -0.90, 0.05), 1.0),
        (23, (-0.402, 0.678, 0.088), towards(122, 2), down, (0.70, -0.70, -0.12), 1.0),
        (25, (-0.412, 0.65, 0.200), towards(106, 4), down, (0.98, -0.15, -0.20), 1.0),
        (27, (-0.430, 0.588, 0.268), towards(90, 5), down, (0.85, 0.50, 0.0), 1.0),
        (30, (-0.455, 0.45, 0.34), towards(70, 5), down, (0.45, 0.85, 0.20), 1.0),
        (33, (-0.455, 0.30, 0.39), towards(50, 4), down, (0.15, 0.93, 0.32), 1.0),
        (38, (-0.43, 0.14, 0.42), towards(28, 2), down, (-0.05, 0.90, 0.42), 1.0),
        (45, (-0.36, 0.02, 0.60), towards(4, 12), (0.02, -0.10, -0.95), (-0.10, 0.92, 0.35), 1.0),
        (56, (-0.29, -0.09, 0.88), towards(-9, 28), (0.05, -0.45, -0.88), (-0.10, 0.98, 0.05), 1.0),
        (68, (-0.27, -0.105, 0.99), (0.171, -0.802, 0.572), (0.048, -0.573, -0.818), (-0.09, 0.99, -0.12), 1.0),
        (LONG, (-0.27, -0.10, 0.98), (0.171, -0.802, 0.572), (0.048, -0.573, -0.818), (-0.09, 0.99, -0.12), 0.0)]
    # the shield's arm, by its own ways from the shoulder (upper arm, forearm, weapon's way, wrist, blend)
    stance = SHIELD + (0,)
    shield = [
        (0, ((-0.035, -0.999, -0.034), (-0.384, -0.376, 0.843), (-0.081, 0.924, 0.375), 0), 0.0),
        (3, ((0.10, -0.99, 0.0), (-0.42, -0.38, 0.82), (-0.09, 0.90, 0.42), 0), 0.0),
        (8, ((0.25, -0.96, 0.03), (-0.55, -0.38, 0.74), (-0.10, 0.80, 0.55), 0), 1.0),
        (18, ((0.50, -0.84, 0.05), (-0.90, -0.30, 0.20), (-0.10, 0.10, 0.99), 0), 1.0),
        (28, ((0.55, -0.80, -0.10), (-0.92, -0.35, 0.05), (-0.10, 0.0, 0.99), 0), 1.0),
        (38, ((0.60, -0.62, -0.50), (-0.92, -0.35, -0.12), (-0.10, -0.10, 0.99), 0), 1.0),
        (45, ((0.62, -0.60, -0.50), (-0.92, -0.35, -0.12), (-0.10, -0.10, 0.99), 0), 1.0),
        (56, stance, 1.0), (68, stance, 1.0), (LONG, stance, 0.0)]
    keys = dense(body, 1, LAG)
    for k in keys:
        knelt(k)
    return arms(keys, blade, shield)


def arms(keys, right_, left):
    """The dense body keys with both arms' own tracks laid over them: the right hand's grips in space, the left arm by its
    ways from where the shoulder really is in that frame."""
    def track(rows):
        times = [row[0] for row in rows]
        return lambda t, pick, count: [curve(times, [pick(row)[i] for row in rows])(t) for i in range(count)]
    r = track(right_)
    rolled = [(row[0], row[1][0], row[1][1], [roll_of(row[1])], [row[1][3], row[2]]) for row in left]
    for before, now in zip(rolled, rolled[1:]):
        now[3][0] += 360.0 * round((before[3][0] - now[3][0]) / 360.0)
    l = track(rolled)
    for k in keys:
        t = k["frame"]
        shoulders, _ = trunk_of(k["pose"], k["hips"])
        hands = {"R": {"at": r(t, lambda row: row[1], 3), "aim": norm(r(t, lambda row: norm(row[2]), 3)), "edge": norm(r(t, lambda row: norm(row[3]), 3)),
                       "elbow": norm(r(t, lambda row: norm(row[4]), 3)), "twist": 0.5, "swing": False, "blend": r(t, lambda row: [row[5]], 1)[0]}}
        wrist, blend = l(t, lambda row: row[4], 2)
        hands["L"] = dict(arm_rolled(shoulders["L"], norm(l(t, lambda row: norm(row[1]), 3)), norm(l(t, lambda row: norm(row[2]), 3)), l(t, lambda row: row[3], 1)[0], wrist=wrist),
                          swing=False, blend=blend)
        k["hands"] = {side: {name: [round(c, 5) for c in v] if isinstance(v, list) else (round(v, 5) if isinstance(v, float) else v) for name, v in hand.items()} for side, hand in hands.items()}
    return keys


def sources():
    return []


def samples():
    return [source("rise", LONG, rise(), markers={"stands": 64}, ease="linear")]
