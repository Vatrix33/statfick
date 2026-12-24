# The figure's body as rings and sweeps (from the manager's fit builders of 2026-12-02, claude-work/gm2/anime-fit/body.py,
# as approved; the look study's elf, Tools/Models/anime-study/body.py, without her outfit): the trunk as rings by height
# with the bust as a round form of its own, the arms with modelled hands (four curled fingers and a thumb), the legs'
# path and the foot. Its tables are the average woman's (the study's elf as the user shaped her); fitbody.configure sets
# them for each of the six bodies. The capelet's lines stay because the long hair lies on them (fitbody.drape_on_shoulders
# draws them in to the bare shoulders). How finely each piece is made: detail.py.
import math

import numpy as np
from mathutils import Matrix, Vector

import detail
from kit2 import MB, Curve1, oval, smoothstep, spline_path, sweep

# The torso's rings by height: half width, depth to the front, depth to the back, the centre's y.
TORSO = Curve1([(0.78, (0.130, 0.076, 0.092, 0.005)), (0.83, (0.150, 0.082, 0.106, 0.008)),
                (0.88, (0.156, 0.084, 0.110, 0.010)), (0.95, (0.128, 0.073, 0.086, 0.008)),
                (1.03, (0.078, 0.059, 0.057, 0.004)), (1.10, (0.090, 0.068, 0.064, 0.004)),
                (1.17, (0.114, 0.086, 0.070, 0.006)), (1.24, (0.116, 0.075, 0.072, 0.010)),
                (1.30, (0.118, 0.058, 0.067, 0.014)), (1.335, (0.070, 0.045, 0.050, 0.015)),
                (1.36, (0.038, 0.035, 0.038, 0.012))])


# Each breast: middle (x, z), half width, reach up and down, depth. Its height is the user's D of four (Q275, 2026-12-16,
# GM3 step 18): 4 cm above the fit builders' 1.160 as the women are built (0.04 over their STRETCH, 1.065).
BUST = (0.058, 1.1976, 0.066, 0.082, 0.062, 0.066)


def bust(x, z):
    """How far each breast stands out of the chest: a round form (not a peak): wide and tall, flat across its
    front, a slope from the chest above, a full curve below and toward the sides."""
    cx, cz, rx, up, down, deep = BUST
    if deep <= 0:
        return 0.0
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


# The capelet's line (the study's elf wore one): for each direction a line from the collar out and down; the side's, the
# front's and the back's, blended. The long hair is laid along it (head.hair_mesh); on the fit bodies it is drawn in to
# the bare shoulders (fitbody.drape_on_shoulders).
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


ARM = [Vector((0.098, 0.008, 1.300)), Vector((0.128, 0.006, 1.297)), Vector((0.160, 0.004, 1.190)),
       Vector((0.192, 0.000, 1.082)), Vector((0.213, -0.022, 0.975)), Vector((0.232, -0.050, 0.868))]
ARM_RADII = Curve1([(0, (0.029, 0.032)), (0.07, (0.0315, 0.034)), (0.18, (0.0295, 0.031)), (0.304, (0.0265, 0.0275)),
                    (0.46, (0.0238, 0.0246)), (0.538, (0.0226, 0.0234)), (0.64, (0.0234, 0.0246)), (0.768, (0.0214, 0.0221)),
                    (0.92, (0.0165, 0.0192)), (1, (0.0148, 0.0185))])


HAND = 1.0                    # the hand's size (another figure sets its own)
HAND_DROP = 0.35              # how far the hand hangs down from the forearm's line (0: along it, as the game's rig has it)
FOOT = (0.88, 1.0, 0.044)     # the foot's width and length as shares, and where its ankle stands (x)
# The hand modelled closed (the user, 2026-12-05: Q17 "Modelled closed, as GM2's", Q20 "B: fingers stay put"; the
# manager's change to his builder, claude-work/gm3/step9/closed-hands.diff, GM3 step 5): the fingers and the thumb laid
# round a grip of radius GRIP whose line passes through the hand's socket, where every item's grip lies. HAND_SOCKET is
# the socket from the wrist as modelled (the figure sets it: skeleton.hand_socket); None leaves the hand open, as the
# study's figure has it.
GRIP = 0.0145
HAND_SOCKET = None


def laid_round(start, lengths, centre, radius, way):
    """A digit laid round a grip, in the hand's (along, palm) plane: from `start`, each segment's end on the circle of
    `radius` about `centre`, the solution further round (way +1: from the fingers' side over the front, -1: from the
    wrist's side, the thumb's); a segment that can't reach the circle heads for its tangent. Returns the points."""
    points = [start]
    for length in lengths:
        px, py = points[-1]
        dx, dy = centre[0] - px, centre[1] - py
        d = math.hypot(dx, dy)
        if d > length + radius or d < 1e-6:                    # out of reach: toward the tangent on the wrap's side
            turn = -way * math.asin(min(1.0, radius / max(d, 1e-6)))
            ux, uy = dx / max(d, 1e-6), dy / max(d, 1e-6)
            vx, vy = ux * math.cos(turn) - uy * math.sin(turn), ux * math.sin(turn) + uy * math.cos(turn)
            points.append((px + vx * length, py + vy * length))
            continue
        if d + length < radius:                                # deep inside: straight out, round the way
            ux, uy = -dx / d, -dy / d
            points.append((px + (ux * 0.6 - way * uy * 0.8) * length, py + (uy * 0.6 + way * ux * 0.8) * length))
            continue
        near = (length * length - radius * radius + d * d) / (2 * d)
        off = math.sqrt(max(length * length - near * near, 0.0))
        ux, uy = dx / d, dy / d
        mx, my = px + near * ux, py + near * uy
        best = None
        for qx, qy in ((mx - off * uy, my + off * ux), (mx + off * uy, my - off * ux)):
            round_ = way * ((px - centre[0]) * (qy - centre[1]) - (py - centre[1]) * (qx - centre[0]))
            if best is None or round_ > best[0]:
                best = (round_, (qx, qy))
        points.append(best[1])
    return points


def arm_points():
    """How many points the left arm's pieces have, in arm_mesh's order: the arm's tube, the palm, each finger (the
    thumb last): skeleton.arm_weights tells them apart by these."""
    arm, palm, finger = detail.count("arm", "rings"), detail.count("palm", "rings"), detail.count("finger", "rings")
    return (arm * detail.count("arm", "around") + 2, palm * detail.count("palm", "around") + 2,
            finger * detail.count("finger", "around") + 2)


def arm_mesh():
    """Her left arm (toward +x) with its hand."""
    mb = MB("arm")
    path, share = spline_path(ARM, detail.count("arm", "rings"))
    around = detail.count("arm", "around")
    # turned by the forward direction, which the arm's line never runs along (no twist over the shoulder's top)
    sweep(mb, path, Vector((0, -1, 0)), lambda i: oval(*reversed(ARM_RADII(share[i])), around))
    wrist = ARM[-1]
    along = (ARM[-1] - ARM[-2]).normalized()
    along = (along + Vector((0, 0, -HAND_DROP))).normalized()
    palm_normal = Vector((-1, 0, 0))
    palm_normal = (palm_normal - palm_normal.dot(along) * along).normalized()
    side = palm_normal.cross(along)                       # toward the thumb
    # The palm.
    k = HAND
    palm_width = Curve1([(0, 0.032 * k), (0.3, 0.046 * k), (0.7, 0.056 * k), (1, 0.052 * k)])
    palm_thick = Curve1([(0, 0.017 * k), (0.3, 0.020 * k), (0.7, 0.019 * k), (1, 0.016 * k)])
    rows, last = detail.count("palm", "rings"), detail.count("palm", "rings") - 1
    points = [wrist + along * (0.074 * k * i / last - 0.006) for i in range(rows)]
    palm_around = detail.count("palm", "around")
    sweep(mb, points, side, lambda i: oval(palm_width(i / last) / 2, palm_thick(i / last) / 2, palm_around, 2.6))
    knuckles = wrist + along * 0.068 * k
    finger_rings, finger_around = detail.count("finger", "rings"), detail.count("finger", "around")

    def finger(start, direction, bend, lengths, radius, tip=0.78):
        """A finger from the start: its joints bend toward the palm by the angles (degrees), or each segment runs its
        own direction (a vector: a closed hand's)."""
        points = [start - direction * 0.010, start]
        angle = 0.0
        for length, turn in zip(lengths, bend):
            if hasattr(turn, "length"):                         # the segment's own direction (a closed hand's)
                step = turn
            else:
                angle += math.radians(turn)
                step = direction * math.cos(angle) + palm_normal * math.sin(angle)
            points.append(points[-1] + step * length)
        path, share = spline_path(points, finger_rings)
        end = finger_rings - 1
        rings = sweep(mb, path, side, lambda i: oval(radius * (1 - (1 - tip) * share[i]) * (0.72 if i == end else 1.0),
                                                     radius * (1 - (1 - tip) * share[i]) * (0.72 if i == end else 1.0), finger_around),
                      cap_start=True, cap_end=False)
        mb.fan(rings[-1], path[-1] + (path[-1] - path[-2]).normalized() * radius * 0.55)

    closed = GRIP is not None and HAND_SOCKET is not None
    centre = (HAND_SOCKET.dot(along), HAND_SOCKET.dot(palm_normal)) if closed else None

    def round_grip(start, lengths, radius, way, lean=None):
        """The segments' directions of a digit laid round the grip (leaning to the thumb's side by `lean` a segment)."""
        lean = lean or [0.0] * len(lengths)
        flat = [math.sqrt(max(length * length - shift * shift, 1e-9)) for length, shift in zip(lengths, lean)]
        points = laid_round(start, flat, centre, GRIP + radius, way)
        return [(along * (bx - ax) + palm_normal * (by - ay) + side * shift).normalized()
                for ((ax, ay), (bx, by)), shift in zip(zip(points, points[1:]), lean)]

    for offset, length, radius, bend in ((0.0186, 0.058, 0.0060, (12, 20, 18)), (0.0063, 0.065, 0.0062, (16, 24, 20)),
                                         (-0.0060, 0.060, 0.0059, (20, 27, 22)), (-0.0178, 0.047, 0.0053, (24, 30, 24))):
        lengths = (length * k * 0.42, length * k * 0.32, length * k * 0.26)
        if closed:
            bend = round_grip((0.068 * k, 0.0), lengths, radius * k, 1.0)
        finger(knuckles + side * offset * k, along, bend, lengths, radius * k)
    thumb_start = wrist + along * 0.026 * k + side * 0.017 * k + palm_normal * 0.004
    thumb_way = (along * 0.80 + side * 0.42 + palm_normal * 0.30).normalized()
    thumb_lengths, thumb_bend = (0.028 * k, 0.023 * k), (0, 16)
    if closed:                                                 # round the grip from the wrist's side, beside the forefinger
        thumb_bend = round_grip((0.026 * k, 0.004), thumb_lengths, 0.0078 * k, -1.0, lean=(0.008 * k, 0.005 * k))
    finger(thumb_start, thumb_way, thumb_bend, thumb_lengths, 0.0078 * k, tip=0.82)
    return mb


LEG = [Vector((0.0735, 0.008, 0.885)), Vector((0.075, 0.006, 0.800)), Vector((0.062, 0.000, 0.640)),
       Vector((0.048, -0.006, 0.470)), Vector((0.046, 0.008, 0.330)), Vector((0.045, 0.010, 0.200)),
       Vector((0.044, 0.010, 0.090)), Vector((0.044, 0.010, 0.045))]
LEG_RADII = Curve1([(0.045, (0.0215, 0.0255)), (0.09, (0.0200, 0.0240)), (0.20, (0.0250, 0.0280)), (0.33, (0.0335, 0.0372)),
                    (0.42, (0.0322, 0.0348)), (0.47, (0.0360, 0.0385)), (0.52, (0.0430, 0.0460)), (0.64, (0.0590, 0.0640)),
                    (0.80, (0.0750, 0.0830)), (0.885, (0.0745, 0.0840))])


def leg_path():
    return spline_path(LEG, detail.count("leg", "rings"))[0]


def foot_part():
    """The left foot (the study's boot's foot: its toe turned out a little, the sole lifting under the arch so the heel
    reads), as rings from the heel to the toe."""
    foot = MB("foot")
    half = Curve1([(0, 0.017), (0.1, 0.0255), (0.3, 0.0300), (0.6, 0.0365), (0.8, 0.0325), (0.93, 0.0205), (1, 0.008)])
    top = Curve1([(0, 0.058), (0.1, 0.082), (0.25, 0.086), (0.4, 0.068), (0.6, 0.047), (0.8, 0.034), (0.93, 0.026), (1, 0.019)])
    bottom = Curve1([(0, 0.003), (0.06, 0.0), (0.20, 0.0), (0.30, 0.010), (0.44, 0.012), (0.56, 0.002), (0.64, 0.0), (0.86, 0.0),
                     (1, 0.008)])
    rows, around = detail.count("foot", "rings"), detail.count("foot", "around")
    rings = []
    for i in range(rows):
        s = i / (rows - 1)
        y = 0.042 - 0.198 * s
        zc, zh = (top(s) + bottom(s)) / 2, (top(s) - bottom(s)) / 2
        ring = []
        for k in range(around):
            a = 2 * math.pi * k / around
            c, sn = math.cos(a), math.sin(a)
            power = 2.1 if sn >= 0 else 3.4
            ring.append(Vector((half(s) * math.copysign(abs(c) ** (2 / power), c), y, zc + zh * math.copysign(abs(sn) ** (2 / power), sn))))
        rings.append(foot.add(ring))
    for r0, r1 in zip(rings, rings[1:]):
        foot.bridge(r0, r1)
    foot.fan(rings[0], (0, 0.044, 0.030), flip=True)
    foot.fan(rings[-1], (0, -0.160, 0.0135))
    turn = Matrix.Rotation(math.radians(9), 3, "Z")
    foot.v = [tuple(turn @ Vector((v[0] * FOOT[0], v[1] * FOOT[1], v[2])) + Vector((FOOT[2], 0.010, 0))) for v in foot.v]
    return foot
