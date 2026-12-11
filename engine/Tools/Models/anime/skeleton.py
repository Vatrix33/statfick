# The fit models' skeleton and weights (from the manager's fit builders of 2026-12-02, claude-work/gm2/anime-fit/
# skeleton.py, as approved): the game's own rig (Tools/Models/humanoid/rig.py, read only: its 23 moving bones and 7
# sockets, placed from this figure's joints), the extra bones the user asked for (2026-12-02: the bust's two on the
# women, chains for the long hair, to be simulated by the engine from GM3 on: GM3-P8 keeps the bust's on the body and
# gives the hair's to the hair part), and weights laid on by how each piece was built (not bone heat).
import os
import sys

import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.normpath(os.path.join(HERE, "..", "humanoid")))
import rig as game_rig         # noqa: E402
import springs                 # noqa: E402

import body                    # noqa: E402
import fitbody                 # noqa: E402
import kit2                    # noqa: E402
from kit2 import smoothstep, spline_path  # noqa: E402


def lift(p):
    return Vector((p[0], p[1], kit2.lifted(p[2])))


def hand_measure():
    """The hand as the game's rig asks for it: the fingers' hinge (0.42 of the length from the wrist) at the knuckles."""
    k = body.HAND
    return {"length": 0.162 * k, "width": 0.056 * k, "thick": 0.019 * k}


def hand_socket():
    """Where the game's rig puts the left hand's socket (rig.bone_table: 0.36 of the hand's length along the forearm's
    line, 0.9 of its thickness toward the palm), from the wrist, as modelled (the figure's stretch taken out): what
    body.arm_mesh lays the closed hand's fingers round (Q17, Q20)."""
    j, hand = fitbody.joints(), hand_measure()
    along = (j["wristL"] - j["elbowL"]).normalized()
    front = (Vector((0, -1, 0)) - along * Vector((0, -1, 0)).dot(along)).normalized()
    flat = along.cross(front).normalized()
    p = along * (hand["length"] * 0.36) + flat * (hand["thick"] * 0.9)
    return Vector((p.x, p.y, p.z / kit2.STRETCH))


def parameters(figure, head):
    """What the game's rig asks of a body's parameters (rig.bone_table), for this figure."""
    crown = kit2.CHIN + kit2.HEAD_LIFT + head.HH * head.K
    half = head.HH * head.K / 2
    a, df, db, cy = body.TORSO(1.22)
    hips = body.TORSO(0.90)[0]
    return {"name": figure,
            "head": {"centre": (0.0, 0.004, crown - half), "size": (0.08, 0.09, half)},
            "hand": hand_measure(),
            "foot": [None, None, ("toe", body.FOOT[2] + 0.026, 0.012 - 0.156 * body.FOOT[1], 0.030)],
            "build": {"hips": (hips + 0.012) / 0.165, "back": (db + cy + 0.022) / 0.125}}


def build_rig(figure, head, chains):
    """The game's skeleton on this figure's joints, the bust's bones on a woman, and the hair's chains (hair_chains: none
    on a mannequin), each of the bust's bones and each chain ending in its leaf `<name>.end` (GM3 step 5: the springs'
    chains, springs.py). Returns the armature object."""
    rig = game_rig.build_rig(parameters(figure, head), fitbody.joints())
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    bones = rig.data.edit_bones
    cx, cz, rx, up, down, deep = body.BUST
    if deep > 0:
        a, df, db, cy = body.TORSO(cz)
        for tag, s in (("L", 1), ("R", -1)):
            bone = bones.new(f"bust.{tag}")
            bone.head = lift((s * cx, cy - df * 0.35, cz))
            bone.tail = lift((s * cx, cy - df - deep, cz))
            bone.parent = bones["chest"]
            bone.align_roll(Vector((0, 0, 1)))
            springs.end_bone(bones, bone, bone.name)
    for name, points in chains.items():
        previous = bones["head"]
        for index in range(len(points) - 1):
            bone = bones.new(f"{name}.{index + 1}")
            bone.head, bone.tail = points[index], points[index + 1]
            bone.parent = previous
            bone.use_connect = index > 0
            bone.align_roll(Vector((0, 1, 0)))
            previous = bone
        springs.end_bone(bones, previous, name)
    bpy.ops.object.mode_set(mode="OBJECT")
    return rig


HAIR_TOP = 1.385                   # under this (modelled height) a long lock hangs free of the head


def hair_chains(strands):
    """Chains of bones for the long hair: the locks down the back in five groups of four links, each long lock at the
    front in three. A chain runs down the middle of its locks. `strands`: (first point, end, anchors) as head.hair_mesh
    made them. Returns the chains ({name: [points]}, built heights) and each long lock's chain ({lock's index: (chain's
    name, its joints' modelled heights)})."""
    member = {}
    long_locks = [(index, anchors) for index, (first, end, anchors) in enumerate(strands) if min(a.z for a in anchors) < 1.26]
    if not long_locks:
        return {}, member
    groups = {}
    back = sorted((item for item in long_locks if item[1][-1].y > 0.03), key=lambda item: item[1][-1].x)
    for position, item in enumerate(back):
        groups.setdefault(f"hair.back{min(position * 5 // len(back), 4) + 1}", []).append(item)
    for item in long_locks:
        if item[1][-1].y <= 0.03:
            groups.setdefault("hair.front.L" if item[1][-1].x > 0 else "hair.front.R", []).append(item)
    chains = {}
    for name, members in groups.items():
        links = 3 if "front" in name else 4
        tip = min(min(a.z for a in anchors) for _, anchors in members)
        heights = [HAIR_TOP - (HAIR_TOP - tip) * k / links for k in range(links + 1)]
        points = []
        for z in heights:
            mid = Vector((0, 0, 0))
            for _, anchors in members:
                mid += point_at_height(anchors, z)
            points.append(lift(mid / len(members)))
        chains[name] = points
        for index, _ in members:
            member[index] = (name, heights)
    return chains, member


def point_at_height(anchors, z):
    """Where a lock's line of anchors passes a height (its lowest point when it ends above it)."""
    for a, b in zip(anchors, anchors[1:]):
        if a.z >= z >= b.z and a.z > b.z:
            return a.lerp(b, (a.z - z) / (a.z - b.z))
    return min(anchors, key=lambda p: p.z)


def blend(pairs):
    """{bone: weight} from (bone, weight) pairs, the same bone's added, nothing negative, the whole 1."""
    out = {}
    for bone, weight in pairs:
        if weight > 1e-4:
            out[bone] = out.get(bone, 0.0) + weight
    total = sum(out.values()) or 1.0
    return {bone: weight / total for bone, weight in out.items()}


def trunk_weights(p, side=None):
    """A point of the trunk (or of a garment on it): hips, spine, chest and neck by height; the thighs toward the
    groin, the collar bones toward the shoulders, the bust's bones on its forms."""
    side = side or ("L" if p.x >= 0 else "R")
    belly, ribs = fitbody.TRUNK["belly"], fitbody.TRUNK["ribs"]
    t1 = smoothstep(belly - 0.05, belly + 0.05, p.z)
    t2 = smoothstep(ribs - 0.05, ribs + 0.05, p.z)
    t3 = smoothstep(1.325, 1.362, p.z)
    hips, spine, chest, neck = 1 - t1, t1 * (1 - t2), t2 * (1 - t3), t3
    thigh = (1 - smoothstep(0.80, 0.93, p.z)) * smoothstep(0.010, 0.045, abs(p.x)) * 0.9
    collar = smoothstep(1.22, 1.29, p.z) * smoothstep(0.06, 0.11, abs(p.x)) * 0.55 * (1 - t3)
    cx, cz, rx, up, down, deep = body.BUST
    bust = min(1.0, body.bust(p.x, p.z) / deep) ** 0.7 * 0.9 if deep > 0 and p.y < body.TORSO(min(max(p.z, 0.78), 1.36))[3] else 0.0
    rest = 1 - bust
    return blend([("hips", hips * (1 - thigh) * rest), (f"thigh.{side}", hips * thigh * rest), ("spine", spine * rest),
                  ("chest", chest * (1 - collar) * rest), (f"shoulder.{side}", chest * collar * rest), ("neck", neck * rest),
                  (f"bust.{side}", bust)])


def leg_weights(p):
    """A point of the left leg, its shoe or a garment's leg: thigh, shin and foot by height; toward the hip it takes
    the trunk's weights, so the leg and what is worn on it turn as the trunk's skin beside them."""
    knee, ankle = body.LEG[3].z, body.LEG[6].z
    t1 = 1 - smoothstep(knee - 0.05, knee + 0.05, p.z)          # 0 on the thigh, 1 on the shin
    t2 = 1 - smoothstep(ankle - 0.025, ankle + 0.035, p.z)      # 1 on the foot
    up = smoothstep(0.79, 0.872, p.z)
    out = [("thigh.L", (1 - t1) * (1 - up)), ("shin.L", t1 * (1 - t2)), ("foot.L", t2)]
    if up > 0:
        out += [(bone, weight * up) for bone, weight in trunk_weights(Vector((abs(p.x), p.y, p.z)), "L").items()]
    return blend(out)


def arm_weights(mb):
    """The left arm's points (body.arm_mesh's order: the arm's tube, the palm, four fingers, the thumb)."""
    path, share = spline_path(body.ARM, 120)            # where along the arm a point lies: its nearest of these
    lengths = [0.0]
    for a, b in zip(body.ARM, body.ARM[1:]):
        lengths.append(lengths[-1] + (b - a).length)
    at_shoulder, at_elbow = lengths[1] / lengths[-1], lengths[3] / lengths[-1]
    tube, palm, finger = body.arm_points()
    # a closed hand's fingers and thumb stay where they are modelled, round the grip (Q20): on the hand's bone; the rig
    # keeps `fingers` and `thumb`, which the clips key, and on these bodies they move nothing
    closed = body.GRIP is not None and body.HAND_SOCKET is not None
    rows = []
    for index, v in enumerate(mb.v):
        if index >= tube + palm + 4 * finger:
            rows.append({"hand.L" if closed else "thumb.L": 1.0})
        elif index >= tube + palm:
            rows.append({"hand.L" if closed else "fingers.L": 1.0})
        elif index >= tube:
            rows.append({"hand.L": 1.0})
        else:
            p = Vector(v)
            s = share[min(range(len(path)), key=lambda k: (path[k] - p).length_squared)]
            t0 = smoothstep(at_shoulder - 0.05, at_shoulder + 0.05, s)
            t1 = smoothstep(at_elbow - 0.07, at_elbow + 0.07, s)
            t2 = smoothstep(0.93, 1.0, s)
            rows.append(blend([("shoulder.L", 1 - t0), ("upper_arm.L", t0 * (1 - t1)), ("forearm.L", t1 * (1 - t2)), ("hand.L", t2)]))
    return rows


def neck_weights(p):
    t1 = smoothstep(1.325, 1.362, p.z)
    t2 = smoothstep(1.384, 1.408, p.z)
    return blend([("chest", 1 - t1), ("neck", t1 * (1 - t2)), ("head", t2)])


def hair_weights(mb, strands, member):
    """The hair's points: the head's, and below it each long lock's chain (`member`, hair_chains') link by link."""
    rows = [{"head": 1.0} for _ in mb.v]
    for index, (first, end, anchors) in enumerate(strands):
        if index not in member:
            continue
        name, heights = member[index]
        links = len(heights) - 1
        for k in range(first, end):
            z = mb.v[k][2]
            if z >= heights[0]:
                continue
            f = (heights[0] - z) / (heights[0] - heights[-1]) * links
            link = min(int(f), links - 1)
            t = f - link
            before = "head" if link == 0 else f"{name}.{link}"
            share = 0.5 * (1 - t / 0.35) if t < 0.35 else 0.0
            rows[k] = blend([(before, share), (f"{name}.{link + 1}", 1 - share)])
    return rows


def bind(rig, objects):
    """Each piece deformed by the skeleton (its vertex groups the bones' names) and parented to it."""
    for obj in objects:
        modifier = obj.modifiers.new("armature", "ARMATURE")
        modifier.object = rig
        obj.parent = rig
