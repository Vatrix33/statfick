# The second hand on the item the main hand holds, on a body other than the one the clip was keyed on (GM3-P51, "the
# second hand's grip"; Docs/Animation.md, "The second hand's grip"; Docs/Game/Arms.md, "How it works", step 22): Blender's
# side of the engine's rule (Engine/Statventure/Animation/Grips.cs), the same arithmetic from the same data. A clip whose
# action names "grip" (its custom property, which the family's clip library sets and the exporter writes as the
# animation's extras: {"keyedOn": "<model>", "main": "<socket>", "socket": "<socket>", "chain": ["upper arm", "forearm",
# "hand"], "until": "<event>" or not, "draw": [from, to] (seconds) or not}) has, at every frame, its second arm's three
# turns made again for the playing body: the second socket put where it lies in the main socket's frame on the keyed body
# (the place's offsets times the item's size in the hand, Q2; while a bow is drawn its distance behind the main socket the
# keyed draw's share of the way to the body's own, the user's Q102 of GM3), the forearm bent in the arm's own plane and
# the arm swung about the shoulder, the hand turned as the socket's turn asks; out of reach the arm straight toward the
# place. Up to the event it holds, then lets go over GripRule.Fade (Q103: each turn the weight's share of the way from the
# clip's own to the solved one). The corrected turns are keyed into the action at every frame (linear), after the clip's
# contacts (clip_contacts.py), as the engine plays its corrected channels straight between key times. Nothing is touched
# on the body the clip was keyed on (the same numbers move nothing). Used wherever Blender evaluates or renders a clip on a
# body: evaluate_animations.py (the clips' references) and Tools/Models/humanoid/render.py's pose_at (so assemble.py's).
#
# Pure numbers over the action's F-curves and the bodies' .glb files, through clip_contacts.py's model, poses and
# quaternions (column vectors).
import math

import numpy as np

import clip_contacts as cc

SETTLED = 1e-6        # GripRule.Settled
SETTLED_TURN = 1e-6   # GripRule.SettledTurn
AT_EVENT = 1e-5       # GripRule.AtEvent
FADE = 0.1            # GripRule.Fade


def normal(grip, until_time):
    """A grip (an action's custom property or an animation's extras) as plain values, with its event's time (seconds)."""
    grip = grip.to_dict() if hasattr(grip, "to_dict") else dict(grip)
    draw = grip.get("draw")
    return {"keyedOn": str(grip["keyedOn"]), "main": str(grip["main"]), "socket": str(grip["socket"]),
            "chain": [str(j) for j in grip["chain"]], "until": math.inf if until_time is None else float(until_time),
            "draw": None if draw is None else (float(draw[0]), float(draw[1]))}


def grip_of(action, fps=60):
    """The action's grip, its event's time from the action's pose markers (their frame from the action's first), or None."""
    grip = action.get("grip") if hasattr(action, "get") else None
    if grip is None:
        return None
    name = grip.get("until")
    first = action.frame_range[0]
    until = None
    if name is not None:
        marker = next((m for m in action.pose_markers if m.name == name), None)
        if marker is None:
            raise ValueError(f"{action.name}: its grip holds until {name}, which isn't one of its markers")
        until = (marker.frame - first) / fps
    return normal(grip, until)


def grip_of_extras(extras):
    """An animation's grip from its .glb extras, its event's time from the extras' events, or None."""
    grip = (extras or {}).get("grip")
    if grip is None:
        return None
    name = grip.get("until")
    until = None
    if name is not None:
        until = next((e["time"] for e in extras.get("events", []) if e["name"] == name), None)
        if until is None:
            raise ValueError(f"the grip holds until {name}, which isn't one of the clip's events")
    return normal(grip, until)


def weight(grip, time):
    """ClipGrip.Weight: 1 up to the event's time, then less by the share of FADE gone, 0 from its end on."""
    until = grip["until"]
    if time <= until + AT_EVENT:
        return 1.0
    if time >= until + FADE - AT_EVENT:
        return 0.0
    return 1 - (time - until) / FADE


# --- frames: a place and a turn ---

def frame_of(world):
    """A node's world (column vectors) as its place and turn, the scale left out."""
    return np.array(world[:3, 3], dtype=np.float64), cc.q_of_matrix(np.array(world[:3, :3], dtype=np.float64))


def frame_in(frame, other):
    """`frame` seen from `other`: its place and turn in the other's axes."""
    (p, q), (op, oq) = frame, other
    return np.array(cc.q_rotate(cc.q_conj(oq), p - op)), cc.q_mul(cc.q_conj(oq), q)


def carry(frame, place, turn):
    """A place and turn given in `frame`'s axes, in the world."""
    p, q = frame
    return p + np.array(cc.q_rotate(q, np.array(place))), cc.q_mul(q, turn)


def angle(a, b):
    """The angle (radians) between two unit turns, the short way."""
    d = cc.q_mul(cc.q_conj(a), b)
    return 2 * math.atan2(math.sqrt(d[0] ** 2 + d[1] ** 2 + d[2] ** 2), abs(d[3]))


def slerp(a, b, share):
    """The turn `share` of the way from a to b on the short arc (unit turns, x y z w)."""
    dot = sum(x * y for x, y in zip(a, b))
    if dot < 0:
        b, dot = tuple(-c for c in b), -dot
    theta = math.acos(min(dot, 1.0))
    s, t = 1 - share, share
    if theta > 1e-9:
        s, t = math.sin((1 - share) * theta) / math.sin(theta), math.sin(share * theta) / math.sin(theta)
    return cc.q_norm(tuple(s * x + t * y for x, y in zip(a, b)))


# --- the keyed body ---

def keyed_places(action, keyed_glb, grip):
    """The second socket in the main socket's frame on the keyed body at every frame of the action, as keyed (unscaled,
    before any correction)."""
    body = cc.Model(keyed_glb)
    main, socket = body.find(grip["main"]), body.find(grip["socket"])
    if main < 0 or socket < 0:
        raise ValueError(f"{keyed_glb} lacks the socket {grip['main'] if main < 0 else grip['socket']} of the grip")
    curves, _ = cc.curves_of(action)
    first, frames = cc.frames_of(action)
    result = []
    for f in frames:
        world = body.worlds(cc.basis_at(curves, body, first + f))
        result.append(frame_in(frame_of(world[socket]), frame_of(world[main])))
    return result


def drawn(grip, keyed, f, fps=60):
    """ClipGrip.Drawn: 0 before a draw and at its start, then the share of the way the keyed socket has gone behind the main
    socket (along its Z) from the draw's start to the full draw, 0 to 1; 0 throughout without a draw."""
    if grip["draw"] is None:
        return 0.0
    start, full = (int(round(t * fps)) for t in grip["draw"])
    if f < start:
        return 0.0
    rest, deep = keyed[start][0][2], keyed[full][0][2]
    return min(1.0, max(0.0, (keyed[f][0][2] - rest) / (deep - rest)))


class GripSolve:
    """The engine's GripSolve: the rule at one frame, on the pose channels `basis` (changed in place)."""

    def __init__(self, body, basis, arm, main, socket):
        self.body, self.basis, self.arm, self.main, self.socket = body, basis, arm, main, socket
        self.moved = self.clamped = False
        self.off = self.left_over = 0.0

    def channel(self, node):
        return self.basis.get(node, (np.zeros(3), (0.0, 0.0, 0.0, 1.0)))

    def run(self, keyed, size, drawn_share):
        b = self.body
        self.world = b.worlds(self.basis)
        frame = frame_of(self.world[self.main])
        now = frame_of(self.world[self.socket])
        place = np.array(keyed[0], dtype=np.float64) * size
        if drawn_share > 0:
            place[2] = (1 - drawn_share) * keyed[0][2] * size + drawn_share * frame_in(now, frame)[0][2]
        goal = carry(frame, place, keyed[1])
        self.off = float(np.linalg.norm(goal[0] - now[0]))
        if self.off < SETTLED and angle(now[1], goal[1]) < SETTLED_TURN:
            return
        self.moved = True
        upper, forearm, hand = self.arm
        in_hand = frame_in(now, frame_of(self.world[hand]))
        hand_turn = cc.q_mul(goal[1], cc.q_conj(in_hand[1]))
        wrist = goal[0] - np.array(cc.q_rotate(hand_turn, in_hand[0]))
        if np.linalg.norm(wrist - self.world[hand][:3, 3]) >= SETTLED:
            self.clamped = self.bend(upper, forearm, hand, wrist, hand_turn)
        else:
            self.set_turn(hand, cc.q_of_matrix(self.world[forearm][:3, :3]), hand_turn)
        self.world = b.worlds(self.basis)
        self.left_over = float(np.linalg.norm(goal[0] - self.world[self.socket][:3, 3]))

    def bend(self, top, middle, end, target, hand_turn):
        """The wrist (the hand's head) to `target` by the upper arm and the forearm; the hand's world turn `hand_turn`.
        True when out of reach."""
        w = self.world
        h, k, a = w[top][:3, 3], w[middle][:3, 3], w[end][:3, 3]
        p, kh = a - k, k - h
        normal_ = np.cross(kh, p)
        if float(np.dot(normal_, normal_)) > 1e-18 * float(np.dot(kh, kh)) * float(np.dot(p, p)):
            x = normal_ / np.linalg.norm(normal_)
        else:
            fx = w[middle][:3, 0]
            x = fx - kh * (float(np.dot(kh, fx)) / float(np.dot(kh, kh)))
            x = x / np.linalg.norm(x)
        alpha, beta = float(np.dot(kh, p)), float(np.dot(kh, np.cross(x, p)))
        reach = math.sqrt(alpha * alpha + beta * beta)
        to_target = target - h
        cosine = (float(np.dot(to_target, to_target)) - float(np.dot(kh, kh)) - float(np.dot(p, p))) / 2 / reach
        clamped = False
        if cosine > 1:
            cosine, clamped = 1.0, True
        elif cosine < -1:
            cosine, clamped = -1.0, True
        straight = math.atan2(beta, alpha)
        bend_angle = straight + (1 if -straight >= 0 else -1) * math.acos(cosine)
        bend = cc.q_axis_angle(x, bend_angle)
        a2 = k + cc.q_rotate(bend, p)
        swing = cc.q_between(a2 - h, to_target)
        parent_turn = cc.q_of_matrix(w[self.body.parent[top]][:3, :3])
        top_turn, middle_turn = (cc.q_of_matrix(w[n][:3, :3]) for n in (top, middle))
        top_new = cc.q_mul(swing, top_turn)
        middle_new = cc.q_mul(cc.q_mul(swing, bend), middle_turn)
        self.set_turn(top, parent_turn, top_new)
        self.set_turn(middle, top_new, middle_new)
        self.set_turn(end, middle_new, hand_turn)
        return clamped

    def set_turn(self, node, parent_world, world):
        rest = cc.q_norm(self.body.q[node])
        basis = cc.q_norm(cc.q_mul(cc.q_conj(rest), cc.q_mul(cc.q_conj(parent_world), world)))
        t, _ = self.channel(node)
        self.basis[node] = (t, basis)


def hold(action, keyed, playing_glb, grip, size=1.0, fps=60):
    """The grip on the playing body (its .glb): the second arm's corrected turns keyed into the action at every frame
    (linear), the action already in the body's measure and its contacts kept; `keyed` the keyed body's places
    (keyed_places, taken before any correction), `size` the item's size in the hand. Returns {"changed", "clamped",
    "frames", "left over", "largest"}; nothing is touched when nothing moves (the keyed body)."""
    if not (math.isfinite(size) and size > 0):
        raise ValueError(f"an item's size in the hand is a number above 0, not {size}")
    body = cc.Model(playing_glb)
    main, socket = body.find(grip["main"]), body.find(grip["socket"])
    arm = [body.find(j) for j in grip["chain"]]
    stats = {"changed": 0, "clamped": 0, "frames": 0, "left over": 0.0, "largest": 0.0}
    if main < 0 or socket < 0 or len(arm) != 3 or any(j < 0 for j in arm) or not body.meshes:
        return stats
    curves, bag = cc.curves_of(action)
    first, frames = cc.frames_of(action)
    stats["frames"] = len(frames)
    results = []
    for f in frames:
        basis = cc.basis_at(curves, body, first + f)
        share = weight(grip, f / fps)
        if share > 0:
            own = {n: basis[n][1] if n in basis else (0.0, 0.0, 0.0, 1.0) for n in arm}
            solve = GripSolve(body, basis, arm, main, socket)
            solve.run(keyed[f], size, drawn(grip, keyed, f, fps))
            stats["changed"] += 1 if solve.moved else 0
            if solve.clamped:
                stats["clamped"] += 1
                stats["left over"] = max(stats["left over"], solve.left_over)
            stats["largest"] = max(stats["largest"], solve.off)
            if solve.moved and share < 1:
                for n in arm:
                    t, q = basis[n]
                    basis[n] = (t, slerp(cc.q_norm(own[n]), q, share))
        results.append({n: basis[n][1] if n in basis else (0.0, 0.0, 0.0, 1.0) for n in arm})
    if stats["changed"] == 0:
        return stats
    for n in arm:
        quats, last = [], None
        for r in results:
            x, y, z, w = r[n]
            q = (w, x, y, z)
            if last is not None and sum(a * b for a, b in zip(last, q)) < 0:
                q = tuple(-v for v in q)  # the sign nearer the frame before (Blender blends the components)
            quats.append(q)
            last = q
        path = f'pose.bones["{body.names[n]}"].rotation_quaternion'
        for k in range(4):
            curve = curves.get((path, k)) or bag.fcurves.new(path, index=k)
            curve.keyframe_points.clear()
            curve.keyframe_points.add(len(quats))
            for point, f, q in zip(curve.keyframe_points, frames, quats):
                point.co = (first + f, q[k])
                point.interpolation = "LINEAR"
            curve.update()
    return stats
