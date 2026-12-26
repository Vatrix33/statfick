# The people in the rooms (GM6 step C1): the project's own anime bodies (Tools/Models/anime: the approved fit bodies with their heads,
# hands and feet, and the look study's hair) dressed and posed for a picture. Nothing here is a model for the game: a person is bent
# into one pose, turned to the light and drawn, so the skeleton is only what a pose needs, worked out here: a trunk that leans and
# turns, and arms and legs that reach a place (two bones and a hinge), the skin following in the way that keeps an elbow's thickness.
#
# A person is made in rest, piece by piece (`add`, `trunk`, `sleeve`, ...), then posed (`Pose`), then put into the room.
# Lengths in a figure's own metres as modelled; kit2.lifted stretches them as the family's builders do.
import importlib.util
import math
import os
import sys

import bpy
from mathutils import Matrix, Quaternion, Vector

import kit
import stage
from kit import Curve1, Shape, X, Y, Z, ellipsoid, kit2, oval, smoothstep, spline_path, sweep
from tones import M, add as new_tone, material, mixed

ANIME = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "anime"))
STUDY = os.path.normpath(os.path.join(ANIME, "..", "anime-study"))
import body                                                       # noqa: E402  (Tools/Models/anime, on the path through kit.py)
import detail                                                     # noqa: E402
import fitbody                                                    # noqa: E402
import head as woman_head                                         # noqa: E402
import man_head                                                   # noqa: E402
import skeleton                                                   # noqa: E402

# A picture of a person at eight metres needs no more points than this.
LEVEL = {**detail.FULL, "head": {"around": 112, "rows": 44, "crown": 16, "rows.man": 44}, "torso": {"around": 72, "rows": 40},
         "leg": {"rings": 70, "around": 20}, "lock": {"rings": 0.8, "around": 8}, "cap": {"around": 96, "rows": 24}}


def study(name):
    """A module of the look study under a name of its own (its files share their names with the family's)."""
    woman_head.strand = woman_head.lock                           # what the study calls a lock
    spec = importlib.util.spec_from_file_location("study_" + name, os.path.join(STUDY, name + ".py"))
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def lifted(p):
    return Vector((p[0], p[1], kit2.lifted(p[2])))


def frame(along, beside):
    """The turn whose first axis is `along`, its third as near `beside` as it can be."""
    a = Vector(along).normalized()
    c = Vector(beside) - a * Vector(beside).dot(a)
    c.normalize()
    return Matrix((a, c.cross(a), c)).transposed()


def turned(first, second):
    """The turn that takes one pair of directions (along, beside) onto another."""
    return frame(*second) @ frame(*first).transposed()


class Person:
    """A body in rest being dressed. Every piece is (points, faces, materials, the points' bones, face corners)."""

    def __init__(self, sex, build, skin, face, size=1.0, head_size=1.0, hand_size=1.05):
        detail.use(LEVEL)
        fitbody.configure(sex, build)
        self.sex, self.size = sex, size
        self.head_size, self.hand_size = head_size, hand_size         # a child's head is large; hands a little, so that they tell at this distance
        self.head = {"woman": woman_head, "man": man_head}[sex]
        body.HAND_SOCKET = skeleton.hand_socket()
        self.pieces = []
        self.joints = fitbody.joints()
        self.skin = new_tone("skin-" + face, skin[0], skin[1], figure=1.0)
        self.inner = new_tone("ear-" + face, skin[1], skin[1], figure=1.0)
        # The hand's socket and how the hand lies, in rest.
        wrist, elbow = lifted(body.ARM[5]), lifted(body.ARM[3])
        self.along = (wrist - elbow).normalized()
        self.palm = (Vector((-1, 0, 0)) + self.along * self.along.x).normalized()
        self.grip = lifted(body.ARM[5] + body.HAND_SOCKET)
        picture = os.path.join(os.environ["ROOM_OUT"], f"face-{face}.png")
        self.face = new_tone("face-" + face, skin[0], skin[2], figure=1.0, picture=picture)
        self._head()

    # -- making -----------------------------------------------------------------------------------------------------------------------
    def add(self, mb, mats, weigh, both=False):
        """A piece: `mats` its materials by its own numbers; `weigh` a bone, a rule from a point to bones, or None when laid on."""
        if isinstance(weigh, str):
            mb.w = [{weigh: 1.0} for _ in mb.v]
        elif weigh is not None:
            mb.w = [weigh(Vector(v)) for v in mb.v]
        for piece in (mb, mb.mirrored()) if both else (mb,):
            piece.quiet = getattr(mb, "quiet", False)
            self.pieces.append((piece, [mats] if isinstance(mats, int) else mats))
        return mb

    def _head(self):
        mb = self.head.head_mesh()
        k, ch = self.head.K, self.head.CH
        mb.uv = {i: (0.5 + x / k / 0.28, (ch + (z - ch) / k - 1.36) / 0.28) if y < 0.012 else (-5.0, 0.5) for i, (x, y, z) in enumerate(mb.v)}
        self.add(mb, self.face, "head")
        self.add(self.head.ear_mesh(), [self.skin, self.inner], "head", both=True)
        self.add(fitbody.neck_mesh(), self.skin, skeleton.neck_weights)

    def arms(self, left="grip", right="grip"):
        """The bare arms with their hands, each as it is needed: closed round what it holds ("grip"), open ("open"), or pointing ("point")."""
        closed = body.arm_mesh()
        kept, body.HAND_SOCKET = body.HAND_SOCKET, None
        opened = body.arm_mesh()
        body.HAND_SOCKET = kept
        arm, palm, finger = body.arm_points()
        for side, kind in ((1, left), (-1, right)):
            mb = kit2.MB("arm")
            mb.v, mb.f, mb.m = list(closed.v), list(closed.f), list(closed.m)
            for digit in {"grip": (), "open": range(5), "point": (0,)}[kind]:                     # the forefinger first, the thumb last
                a = arm + palm + digit * finger
                mb.v[a:a + finger] = opened.v[a:a + finger]
            mb.w = skeleton.arm_weights(mb)
            self.add(mb if side > 0 else mb.mirrored(), self.skin, None)

    def child(self):
        """A child's trunk: no waist and no bust yet. Before anything is laid on it."""
        body.BUST = (*body.BUST[:5], 0.0)
        grown = body.TORSO

        def straight(z):
            a, df, db, cy = grown(z)
            k = smoothstep(0.90, 1.00, z) * (1 - smoothstep(1.20, 1.30, z))
            return a + (0.112 - a) * k, df + (0.078 - df) * k, db + (0.076 - db) * k, cy
        body.TORSO = straight

    def trunk(self, mat, z0, z1, thick, rows=30, name="trunk", caps=False):
        """A garment round the trunk between two heights, `thick` over the skin."""
        return self.add(body.torso_shell(name, z0, z1, thick, rows, caps=caps, count=72), mat, skeleton.trunk_weights)

    def along_arm(self, mat, first, last, thick, swell=None, seg=22, both=True, closed=False, crumple=0.0, edge=None, hem=0.030):
        """A sleeve or a cuff over the arm between two shares of its length; `swell(t)` more over the skin along it; `crumple`: how deep the
        cloth folds in the elbow's bend and over its end; `edge`: the material of its last `hem` (a wide sleeve's trim, part of its cloth)."""
        mb = kit2.MB("sleeve")
        path, share = spline_path(body.ARM, 150 if crumple else 72)
        kept = [i for i, s in enumerate(share) if first <= s <= last]
        seg = 34 if crumple else seg

        def section(k):
            t = k / (len(kept) - 1)
            rn, rb = body.ARM_RADII(share[kept[k]])
            more = thick + (swell(t) if swell else 0.0)
            ring = oval(rb + more, rn + more, seg)
            if crumple:
                at = share[kept[k]]
                near = math.exp(-((at - 0.50) / 0.10) ** 2) + 0.8 * math.exp(-((at - last) / 0.07) ** 2) + 0.45 * math.exp(-((at - 0.16) / 0.07) ** 2)
                out = []
                for j, (a, b) in enumerate(ring):
                    round_ = 2 * math.pi * j / seg
                    wave = math.sin(2 * math.pi * (at * 15 + 0.24 * math.sin(round_ + 0.8) + 0.13 * math.sin(2 * round_)))
                    grow = 1 + crumple * near * (wave * 0.75 + 0.25 * abs(wave)) / max(math.hypot(a, b), 0.01)
                    out.append((a * grow, b * grow))
                ring = out
            return ring
        sweep(mb, [path[i] for i in kept], Vector((0, -1, 0)), section, cap_start=closed, cap_end=False)
        lengths = [0.0]
        for a, b in zip(body.ARM, body.ARM[1:]):
            lengths.append(lengths[-1] + (b - a).length)
        shoulder, elbow = lengths[1] / lengths[-1], lengths[3] / lengths[-1]
        mb.w = []
        for index in range(len(mb.v)):
            s = share[kept[min(index // seg, len(kept) - 1)]]
            if closed and index == len(mb.v) - 1:
                s = share[kept[0]]
            t0, t1, t2 = smoothstep(shoulder - 0.05, shoulder + 0.05, s), smoothstep(elbow - 0.07, elbow + 0.07, s), smoothstep(0.93, 1.0, s)
            mb.w.append(skeleton.blend([("shoulder.L", 1 - t0), ("upper_arm.L", t0 * (1 - t1)), ("forearm.L", t1 * (1 - t2)), ("hand.L", t2)]))
        mb.round = seg
        if edge is not None:
            mb.m = [1 if min(f) // seg < len(kept) and share[kept[min(f) // seg]] > last - hem else 0 for f in mb.f]
        return self.add(mb, mat if edge is None else [mat, edge], None, both=both)

    def creases(self, mb, count, lines, tones, both=False, out=0.0022):
        """Folds drawn on a garment made of rings of `count` points (a trunk's shell, a sleeve, a skirt): brush strokes in its shadow tone, wide at
        one end or in the middle and thin where they run out. A line: ([(share of the rings, share of the way round), ...], wide, where
        it is widest 0 to 1). They lie on the cloth and move with it, and carry no ink."""
        rows = len(mb.v) // count
        mat = self.shadow_of(tones)

        def at(u, v):
            r, k = min(max(u, 0.0), 1.0) * (rows - 1), (v % 1.0) * count
            r0, k0 = min(int(r), rows - 2), int(k) % count
            fr, fk = r - r0, k - int(k)
            ids = (r0 * count + k0, r0 * count + (k0 + 1) % count, (r0 + 1) * count + k0, (r0 + 1) * count + (k0 + 1) % count)
            w = ((1 - fr) * (1 - fk), (1 - fr) * fk, fr * (1 - fk), fr * fk)
            q = [Vector(mb.v[i]) for i in ids]
            point = sum((p * a for p, a in zip(q, w)), Vector((0, 0, 0)))
            row = {}
            for i, a in zip(ids, w):
                for bone, share in mb.w[i].items():
                    row[bone] = row.get(bone, 0.0) + share * a
            middle = sum((Vector(mb.v[r0 * count + j]) for j in range(0, count, max(1, count // 8))),
                Vector((0, 0, 0))) / len(range(0, count, max(1, count // 8)))
            normal = (q[1] - q[0]).cross(q[2] - q[0])
            normal = normal.normalized() if normal.length > 1e-12 else (point - middle).normalized()
            return point, normal if normal.dot(point - middle) > 0 else -normal, row
        made = kit2.MB("creases")
        made.w = []
        for line, wide, fat in lines:
            path, share = spline_path([Vector((u, v, 0)) for u, v in line], 16)
            spots = [at(p.x, p.y) for p in path]
            ring = []
            for i, (p, n, row) in enumerate(spots):
                way = spots[min(i + 1, 15)][0] - spots[max(i - 1, 0)][0]
                side = n.cross(way)
                side = side.normalized() if side.length > 1e-9 else Vector((1, 0, 0))
                t = share[i]
                k = (t / fat if t < fat else 1.0) * ((1 - t) / (1 - fat) if t > fat and fat < 1 else 1.0)
                half = wide / 2 * max(k, 0.03) ** 0.8
                ring.append(made.add([p + n * out + side * half, p + n * (out + 0.0006), p + n * out - side * half]))
                made.w += [row] * 3
            for a, b in zip(ring, ring[1:]):
                made.bridge(a, b, 0, closed=False)
        made.quiet = True
        return self.add(made, mat, None, both=both)

    def shadow_of(self, tones):
        """The tone a garment's folds are painted in: its own shadow, a little lighter where the light falls, deeper where none does."""
        lit, shade = tones
        return new_tone(f"fold-{lit}", mixed(lit, shade, 0.66), mixed(shade, "#241a30", 0.30), figure=1.0)

    def cloth(self, name, lit, shade, **more):
        """A garment's material, its two tones kept for its folds."""
        return new_tone(name, lit, shade, figure=1.0, **more), (lit, shade)

    def trousers(self, mat, low, thick=0.012, swell=None):
        """Trousers: the seat, and a leg each side to the height `low`, wider than the leg by `thick` and `swell(t)`."""
        self.trunk(mat, 0.79, 1.00, 0.008, 14)
        mb = kit2.MB("trouser-leg")
        points = [p for p in body.leg_path() if low <= p.z <= 0.885]
        sweep(mb, points, X, lambda i: oval(*(r + thick * smoothstep(0.885, 0.78,
            points[i].z) + 0.004 + (swell(i / (len(points) - 1)) if swell else 0) for r in body.LEG_RADII(points[i].z)), 22),
              cap_start=False, cap_end=False)
        self.add(mb, mat, skeleton.leg_weights, both=True)

    def boots(self, mat, cuff, top=0.34, sole=None):
        """Boots to the height `top`, their cuffs turned down."""
        mb = kit2.MB("boot")
        points = [p for p in body.leg_path() if p.z <= top]
        sweep(mb, points, X, lambda i: oval(*(r + 0.010 + 0.004 * math.sin(points[i].z * 60) for r in body.LEG_RADII(points[i].z)), 22),
            cap_start=False)
        mb.merge(body.foot_part())
        self.add(mb, mat, skeleton.leg_weights, both=True)
        mb = kit2.MB("cuff")
        points = [p for p in body.leg_path() if top - 0.055 <= p.z <= top + 0.012]
        sweep(mb, points, X, lambda i: oval(*(r + 0.016 + 0.006 * math.sin(math.pi * i / max(len(points) - 1,
            1)) for r in body.LEG_RADII(points[i].z)), 22), cap_start=False, cap_end=False)
        self.add(mb, cuff, skeleton.leg_weights, both=True)

    def hang(self, mat, z0, z1, wide, reach=180.0, folds=0, depth=0.0, start=None, weigh=None, rows=22, edge=None, count=72, thick=0.012, back=None):
        """Cloth hanging from the trunk at z0 down to z1: a skirt (reach 180, all round) or an apron (its half reach in degrees from
        the front). `wide(t)`: how far it stands out over the hips' line from top to hem; `folds` with a `depth` at the hem."""
        mb = kit2.MB("hanging")
        whole = reach >= 180
        n = count if whole else max(12, round(count * reach / 180))
        lines = []
        hip = body.TORSO(0.88)
        for i in range(rows + 1):
            t = i / rows
            z = z0 + (z1 - z0) * t
            a, df, db, cy = body.TORSO(max(z, 0.78))
            if z < 0.90:                                              # below the hips it hangs, it does not follow the legs
                a, df, db = max(a, hip[0]), max(df, hip[1]), max(db, hip[2])
            line = []
            for k in range(n if whole else n + 1):
                th = 2 * math.pi * k / n if whole else math.radians(-reach + 2 * reach * k / n)
                s, c = math.sin(th), math.cos(th)
                out = wide(t) + thick + depth * t ** 1.2 * math.cos(folds * th + 0.7) if folds else wide(t) + thick
                front = df if c >= 0 else db
                if back is not None and c < 0:
                    out *= back
                x = (a + out) * math.copysign(abs(s) ** 0.87, s)
                y = cy - (front + out) * math.copysign(abs(c) ** 0.87, c)
                if c >= 0:
                    y -= body.bust(x, z) * smoothstep(0.0, 0.25, c)
                line.append(Vector((x, y, z)))
            lines.append(mb.add(line))
        for r0, r1 in zip(lines[1:], lines):                          # upward, so that the outside is out
            mb.bridge(r0, r1, 0, closed=whole)
        if edge:
            for f in range(len(mb.f) - 2 * (n if whole else n)):
                pass
            per = n
            for index in range(len(mb.f)):
                if index // per >= rows - 2:
                    mb.m[index] = 1

        def rule(p):
            if p.z > 0.90:
                return skeleton.trunk_weights(p)
            down = smoothstep(0.90, 0.72, p.z)
            side = smoothstep(-0.10, 0.10, p.x)
            legs = 0.55 * down
            return skeleton.blend([("hips", 1 - legs), ("thigh.L", legs * side), ("thigh.R", legs * (1 - side))])
        return self.add(mb, [mat, edge or mat], weigh or rule)

    # -- the room's ------------------------------------------------------------------------------------------------------------------
    def put(self, room, pose, matrix, name):
        """The person posed and drawn into the room, one object: ink round it, thin lines between its pieces."""
        shape = Shape(name)
        mats, normals = [], []
        bones = pose.solved(self)
        for mb, slots in self.pieces:
            shape.part(0.0, smooth=True, line=not getattr(mb, "quiet", False))
            first = len(shape.v)
            rest = [Vector(p) for p in mb.v] if getattr(mb, "built", False) else [lifted(p) for p in mb.v]
            if self.head_size != 1 or self.hand_size != 1:
                rest = [self._grown(p, row) for p, row in zip(rest, mb.w)]
            points = [bend(p, row, bones) for p, row in zip(rest, mb.w)]
            shape.add([p * self.size for p in points])
            for index, f in enumerate(mb.f):
                corners = [mb.uv.get(i, (-5.0, 0.5)) for i in f] if mb.uv else [(0.0, 0.0)] * len(f)
                if mb.uv and any(c[0] < -1 for c in corners):
                    corners = [(-5.0, 0.5)] * len(f)
                shape.face([i + first for i in f], slots[mb.m[index]], corners)
            if mb.uv:
                normals += [(bones["head"][0] @ n).normalized() for n in self._soft(rest, mb.f)]
            else:
                normals += round_normals(points, mb.f)
        obj = room.put(shape, matrix)
        turn = matrix.to_3x3().normalized()
        obj.data.normals_split_custom_set_from_vertices([(turn @ n).normalized() for n in normals])
        obj.data.update()
        return bones

    def _grown(self, p, row):
        """The head and the hands at their own sizes, about their joints."""
        for bone, joint, size in (("head", "neck1", self.head_size), ("hand.L", "wristL", self.hand_size), ("hand.R", "wristR", self.hand_size)):
            share = row.get(bone, 0.0)
            if share and size != 1:
                p = p + (p - self.joints[joint]) * ((size - 1) * share)
        return p

    def _soft(self, rest, faces):
        """The face lit as a rounder, noseless form, as drawn faces are (figure.soften_face)."""
        out = []
        head, lift = self.head, kit2.HEAD_LIFT
        for p, n in zip(rest, round_normals(rest, faces)):
            q = Vector((p.x, p.y, p.z - lift))
            ball = Vector((q.x, q.y, (q.z - 1.497) * 0.9)).normalized()
            life = (q - head.PIVOT) / head.K + head.PIVOT
            share = 0.55 + 0.45 * min(1.0, head.nose(life.x, life.z - head.CH) / 0.0020) if q.y < 0 else 0.40
            out.append(n.lerp(ball, share).normalized())
        return out

    def grasp(self, pose, **grips):
        """Moves a pose's wrists so that the closed hands' grips lie at the places given (`L`, `R`; the figure's own metres)."""
        for _ in range(2):
            bones = pose.solved(self)
            for side, target in grips.items():
                place, *rest = pose.given["hand." + side]
                pose.given["hand." + side] = (Vector(place) + Vector(target) - self.held(bones, side).translation, *rest)
        return pose

    def held(self, bones, side="R"):
        """Where a thing in a hand lies: the matrix that takes a thing made along +z, its grip at the origin, its working side
        toward -x, into the closed hand (in the figure's metres; the room's matrix goes before it)."""
        turn, start, at = bones["hand." + side]
        s = 1 if side == "L" else -1
        grip = Vector((s * self.grip.x, self.grip.y, self.grip.z))
        along = Vector((s * self.along.x, self.along.y, self.along.z))
        palm = Vector((s * self.palm.x, self.palm.y, self.palm.z))
        up = palm.cross(along) * s
        point = turn @ (grip - start) + at
        axes = Matrix((-(turn @ along), (turn @ up).cross(-(turn @ along)), turn @ up)).transposed()
        return Matrix.Translation(point * self.size) @ axes.to_4x4()


def bib(p, mat, edge, low=1.030, high=1.262, out=0.020, spread=(66, 40)):
    """An apron's bib over the chest with its band round the neck."""
    made = kit2.MB("bib")
    rows, n = 14, 16
    lines = []
    for i in range(rows + 1):
        z = low + (high - low) * i / rows
        half = math.radians(spread[0] + (spread[1] - spread[0]) * i / rows)
        ring = body.torso_ring(z, out, 180)
        lines.append(made.add([ring[round(math.degrees(-half + 2 * half * k / n) / 2) % 180] for k in range(n + 1)]))
    for a, b in zip(lines, lines[1:]):
        made.bridge(a, b, 0, closed=False)
    for index in range(len(made.f)):
        if index // n >= rows - 1:
            made.m[index] = 1
    p.add(made, [mat, edge], skeleton.trunk_weights)
    for side in (1, -1):
        strap = kit2.MB("strap")
        turn = round(spread[1] / 2.1)
        a, b = (Vector(body.torso_ring(z, out + 0.001, 180)[(side * turn) % 180]) for z in (high - 0.007, high + 0.040))
        path, _ = spline_path([a, b, Vector((side * 0.070, 0.010, 1.360)), Vector((side * 0.045, 0.062, 1.352))], 18)
        away = [(q - Vector((q.x * 0.4, 0.01, 1.22))).normalized() for q in path]
        sweep(strap, path, away, lambda i: oval(0.004, 0.013, 10))
        p.add(strap, edge, skeleton.trunk_weights)


SLEEVE = [([(0.60, 0.10), (0.66, 0.24), (0.70, 0.36)], 0.012, 0.3), ([(0.72, 0.60), (0.66, 0.74), (0.60, 0.86)], 0.010, 0.3),
    ([(0.82, 0.05), (0.90, 0.16), (0.96, 0.22)], 0.010, 0.4),
          ([(0.30, 0.55), (0.42, 0.62), (0.52, 0.72)], 0.010, 0.5), ([(0.10, 0.80), (0.24, 0.90), (0.36, 0.96)], 0.011, 0.3)]


def body_folds(low, high, depth=0.010):
    """Folds of a shirt or a tunic over its belt: they rise from it, some lean; two from the armpits."""
    out = []
    for v, lean, long_ in ((0.045, 0.02, 0.30), (0.115, 0.035, 0.42), (0.19, 0.01, 0.34), (0.27, -0.02, 0.30), (0.955, -0.02, 0.30),
        (0.885, -0.035, 0.42), (0.81, -0.01, 0.34),
            (0.73, 0.02, 0.30), (0.42, 0.01, 0.4), (0.58, -0.01, 0.4)):
        out.append(([(low, v), (low + (high - low) * long_ * 0.5, v + lean * 0.4), (low + (high - low) * long_, v + lean)], depth, 0.15))
    for v, w in ((0.22, 0.13), (0.78, 0.87)):
        out.append(([(high * 0.90, v), (high * 0.80, (v + w) / 2), (high * 0.72, w)], depth, 0.2))
    return out


def skirt_folds(folds, wide=0.016, skip=1):
    """A skirt's: a stroke down the inside of every fold, long and short by turns, widest at the hem."""
    out = []
    for m in range(folds):
        v = ((math.pi - 0.7 + 2 * math.pi * m) / folds / (2 * math.pi)) % 1.0
        if m % skip == 0:
            top = 0.10 if m % 2 else 0.34
            out.append(([(top, v), (0.65, v + 0.002), (0.985, v)], wide * (1.0 if m % 2 else 0.8), 0.92))
    return out


def round_normals(points, faces):
    out = [Vector((0, 0, 0)) for _ in points]
    for f in faces:
        a, b, c = points[f[0]], points[f[1]], points[f[2]]
        n = (b - a).cross(c - a)
        if len(f) > 3:
            n += (c - a).cross(points[f[3]] - a)
        for i in f:
            out[i] += n
    return [n.normalized() if n.length > 1e-14 else Vector((0, 0, 1)) for n in out]


def bend(p, row, bones):
    """A point carried by its bones: their turns blended as turns (so a bent elbow keeps its thickness), about their joints."""
    items = [(w, *bones[name]) for name, w in row.items() if name in bones]
    if len(items) == 1:
        _, turn, start, at = items[0]
        return turn @ (p - start) + at
    total = sum(i[0] for i in items)
    items.sort(key=lambda i: -i[0])
    main = items[0][1].to_quaternion()
    q = [0.0] * 4
    place = Vector((0, 0, 0))
    for w, turn, start, at in items:
        r = turn.to_quaternion()
        k = w / total * (1 if r.dot(main) >= 0 else -1)
        for i in range(4):
            q[i] += k * r[i]
    turn = Quaternion(q).normalized().to_matrix()
    # The point of rest the bones agree on best: their joint nearest it.
    for w, r, start, at in items:
        place += (r @ (p - start) + at) * (w / total)
    pivot = Vector((0, 0, 0))
    moved = Vector((0, 0, 0))
    joint = items[1][2] if (items[1][2] - p).length < (items[0][2] - p).length else items[0][2]
    for w, r, start, at in items:
        moved += (r @ (joint - start) + at) * (w / total)
    pivot = joint
    return (turn @ (p - pivot) + moved).lerp(place, 0.35)


class Pose:
    """A pose in the figure's own space (it stands at the origin and looks toward -y; x is its left):
    hips: (x, y, z) the pelvis moved; trunk, chest, neck, head: (forward, turn to its left, tilt to its left) in degrees, each on top of
    the one below; hand.L / hand.R: (the wrist's place, where the elbow points, the hand's direction, the palm's); foot.L / foot.R: (the
    ankle's place, where the knee points, the toes' turn)."""

    def __init__(self, **given):
        self.given = given

    def solved(self, person):
        """Each bone's (turn, its joint in rest, its joint now)."""
        j, g = person.joints, self.given
        # A shorter or taller person's places are given in the room's metres: here in the body's.
        near = lambda p: Vector(p) / person.size                                                      # noqa: E731

        def turn(angles):
            forward, left, tilt = (math.radians(a) for a in angles)
            return Matrix.Rotation(left, 3, "Z") @ Matrix.Rotation(forward, 3, "X") @ Matrix.Rotation(tilt, 3, "Y")
        bones = {}
        hips = turn(g.get("hip", (0, 0, 0)))
        at = j["pelvis"] + near(g.get("hips", (0, 0, 0)))
        bones["hips"] = (hips, j["pelvis"], at)

        def follow(parent, joint):
            r, start, now = bones[parent]
            return r @ (joint - start) + now
        t = g.get("trunk", (0, 0, 0))
        bones["spine"] = (hips @ turn([a * 0.5 for a in t]), j["belly"], follow("hips", j["belly"]))
        bones["chest"] = (hips @ turn(t) @ turn(g.get("chest", (0, 0, 0))), j["ribs"], follow("spine", j["ribs"]))
        chest = bones["chest"][0]
        bones["neck"] = (chest @ turn([a * 0.45 for a in g.get("head", (0, 0, 0))]), j["neck0"], follow("chest", j["neck0"]))
        bones["head"] = (chest @ turn(g.get("head", (0, 0, 0))), j["neck1"], follow("neck", j["neck1"]))
        for tag, s in (("L", 1), ("R", -1)):
            collar = Vector((s * 0.03, 0.01, j["neck0"].z - 0.02))
            up, front = g.get("collar." + tag, (0, 0))
            lift_ = Matrix.Rotation(math.radians(-s * up), 3, "Y") @ Matrix.Rotation(math.radians(-s * front), 3, "Z")
            bones["shoulder." + tag] = (chest @ lift_, collar, follow("chest", collar))
            top, elbow, wrist = j["shoulder" + tag], j["elbow" + tag], j["wrist" + tag]
            start = follow("shoulder." + tag, top)
            place, pole, along, palm = g["hand." + tag]
            upper, fore, middle, end = reach(start, near(place), Vector(pole), (elbow - top).length, (wrist - elbow).length)
            hinge = Vector((0, 1, 0.0))                                                                 # in rest the elbow looks back
            bones["upper_arm." + tag] = (turned((elbow - top, hinge), (upper, Vector(pole))), top, start)
            bones["forearm." + tag] = (turned((wrist - elbow, hinge), (fore, Vector(pole))), elbow, middle)
            if along is None:
                hand = bones["forearm." + tag][0]
            else:
                a, p = Vector((s * person.along.x, person.along.y, person.along.z)), Vector((s * person.palm.x, person.palm.y, person.palm.z))
                hand = turned((a, p), (Vector(along), Vector(palm)))
            bones["hand." + tag] = (hand, wrist, end)
            hip, knee, ankle = j["hip" + tag], j["knee" + tag], j["ankle" + tag]
            start = follow("hips", hip)
            place, pole, out = g.get("foot." + tag, ((ankle.x * person.size, ankle.y * person.size, ankle.z * person.size), (s * 0.1, -1, 0), s * 8))
            upper, fore, middle, end = reach(start, near(place), Vector(pole), (knee - hip).length, (ankle - knee).length)
            front = Vector((0, -1, 0))
            bones["thigh." + tag] = (turned((knee - hip, front), (upper, Vector(pole))), hip, start)
            bones["shin." + tag] = (turned((ankle - knee, front), (fore, Vector(pole))), knee, middle)
            bones["foot." + tag] = (Matrix.Rotation(math.radians(out), 3, "Z") @ Matrix.Rotation(math.radians(-g.get("heel." + tag, 0)), 3, "X"),
                ankle, end)
        return bones


def reach(start, end, pole, first, second):
    """Two bones from start to end, their joint toward the pole: (first's direction, second's, the joint, where the end came to)."""
    way = end - start
    far = way.length
    kept = min(max(far, abs(first - second) + 0.01), (first + second) * 0.998)
    d = way.normalized()
    end = start + d * kept
    share = (first * first - second * second + kept * kept) / (2 * kept)
    out = pole - d * pole.dot(d)
    out.normalize()
    joint = start + d * share + out * math.sqrt(max(first * first - share * share, 0.0))
    return (joint - start).normalized(), (end - joint).normalized(), joint, end


def straw_hat(brim=0.215, crown=0.085, droop=0.030, band=None):
    """A straw hat for a head's crown at the origin: rings of plait, a brim that droops, a ribbon."""
    s = kit2.MB("straw-hat")
    seg = 56
    profile = [(0.0, crown), (0.040, crown - 0.003), (0.072, crown - 0.016), (0.090, crown - 0.045), (0.097, 0.012), (0.099, 0.0)]
    steps = 9
    for i in range(1, steps + 1):
        t = i / steps
        profile.append((0.099 + (brim - 0.099) * t, 0.004 - droop * t ** 1.8))
    profile += [(brim - 0.002, -droop - 0.006)] + [(0.099 + (brim - 0.103) * t, -0.004 - droop * t ** 1.8) for t in (0.8, 0.5, 0.2, 0.0)]
    rings = []
    for r, z in profile:
        ring = []
        for k in range(seg):
            a = 2 * math.pi * k / seg
            wave = 0.010 * smoothstep(0.099, brim, r) * math.sin(2 * a + 0.6) + 0.005 * smoothstep(0.12, brim, r) * math.sin(5 * a)
            ring.append((r * math.sin(a) * 0.94, -r * math.cos(a) * 1.06, z + wave))
        rings.append(s.add(ring))
    for i, (r0, r1) in enumerate(zip(rings, rings[1:])):
        s.bridge(r0, r1, 1 if i in (3,) else 2 if i % 2 else 0)
    s.f = [tuple(reversed(f)) for f in s.f]
    return s


def felt_hat(brim=0.185, crown=0.115, seg=56):
    """A traveller's felt hat for a head's crown at the origin: a dented crown, a band, a wide brim turned up at one side."""
    s = kit2.MB("felt-hat")
    profile = [(0.0, crown - 0.022, 0), (0.030, crown - 0.012, 0), (0.058, crown, 0), (0.074, crown - 0.006, 0), (0.086, crown - 0.050, 0),
        (0.095, 0.030, 1), (0.098, 0.026, 1),
               (0.100, 0.002, 1), (0.099, 0.0, 0)]
    steps = 8
    profile += [(0.099 + (brim - 0.099) * i / steps, 0.0, 0) for i in range(1, steps + 1)]
    profile += [(brim - 0.001, -0.007, 0)] + [(0.099 + (brim - 0.103) * t, -0.007, 0) for t in (0.75, 0.5, 0.25, 0.0)]
    rings = []
    for r, z, _ in profile:
        ring = []
        out = smoothstep(0.099, brim, r)
        for k in range(seg):
            a = 2 * math.pi * k / seg
            up = 0.045 * out ** 1.4 * max(0.0, math.sin(a)) ** 1.5 - 0.030 * out * max(0.0, math.cos(a)) + 0.006 * out * math.sin(3 * a)
            dent = -0.012 * math.exp(-((r - 0.03) / 0.03) ** 2) * (1 + math.cos(2 * a)) if z > 0.06 else 0.0
            ring.append((r * math.sin(a) * 0.95, -r * math.cos(a) * 1.06, z + up + dent))
        rings.append(s.add(ring))
    for (r0, _, m0), (r1, _, m1), a, b in zip(profile, profile[1:], rings, rings[1:]):
        s.bridge(a, b, 1 if m0 and m1 else 0)
    s.f = [tuple(reversed(f)) for f in s.f]
    return s


def spectacles(head, radius=0.0165, apart=0.0345, high=None):
    """Two round glasses on the nose, their bridge and their arms back to the ears (thin wire, to be given a material of its own)."""
    s = kit2.MB("spectacles")
    k, ch = head.K, head.CH
    z = 1.483 if high is None else high                                     # the eyes' height as faces.py has it
    up = ch + (z - 1.392) * k
    y = -0.113 * k
    for side in (1, -1):
        c = Vector((side * apart * k, y + 0.010, up - 0.002))
        pts = [c + Vector((radius * k * math.cos(a), 0.10 * radius * abs(math.cos(a)),
            radius * k * math.sin(a))) for a in (2 * math.pi * i / 22 for i in range(23))]
        sweep(s, pts, Vector((0, -1, 0)), lambda i: oval(0.0014, 0.0014, 6), cap_start=False, cap_end=False)
        path, _ = spline_path([c + Vector((side * radius * k, 0, 0.003)), Vector((side * 0.070 * k, y * 0.55, up + 0.004)),
            Vector((side * 0.079 * k, 0.005, up + 0.002))], 12)
        sweep(s, path, Z, lambda i: oval(0.0013, 0.0013, 6))
    path, _ = spline_path([Vector((-(apart - radius) * k, y + 0.009, up)), Vector((0, y - 0.004, up + 0.004)),
        Vector(((apart - radius) * k, y + 0.009, up))], 9)
    sweep(s, path, Z, lambda i: oval(0.0014, 0.0014, 6))
    return s


def neckerchief(p, mat, tones):
    """A cloth round the neck, its corner on the breast."""
    made = kit2.MB("neckerchief")
    rows, n = 9, 40
    lines = []
    for i in range(rows + 1):
        t = i / rows
        row = []
        for k in range(n + 1):
            a = math.radians(-180 + 360 * k / n)
            front = max(0.0, math.cos(a)) ** 1.6
            z = 1.372 - t * (0.030 + 0.085 * front)
            ring = body.torso_ring(min(z, 1.352), 0.016 + 0.010 * math.sin(math.pi * t) + 0.003 * math.cos(7 * a), 180)
            row.append(Vector(ring[round(math.degrees(a) / 2) % 180]) + Z * max(0.0, z - 1.352))
        lines.append(made.add(row))
    for a, b in zip(lines[1:], lines):
        made.bridge(a, b, 0, closed=False)
    p.add(made, mat, "chest")
    knot = kit2.MB("knot")
    ellipsoid(knot, Vector(body.torso_ring(1.300, 0.034, 180)[0]), X * 0.014, Y * 0.011, Z * 0.012, 0, 14, 8)
    p.add(knot, mat, "chest")


# -- the scenes' (GM6-164) ---------------------------------------------------------------------------------------------------------------
class Stand:
    """Where a person stands (or sits, or lies) in the room and how they are turned: poses are given in the room's own metres through it.
    `lie`: a turn put before the standing one (someone lying down)."""

    def __init__(self, at, yaw, lie=None):
        self.matrix = Matrix.Translation(Vector(at)) @ Matrix.Rotation(math.radians(yaw), 4, "Z") @ (lie or Matrix.Identity(4))
        self.to = self.matrix.inverted()
        self.flat = self.to.to_3x3()

    def at(self, *point):
        """A place of the room in the person's own metres."""
        return self.to @ Vector(point[0] if len(point) == 1 else point)

    def way(self, *direction):
        """A direction of the room in the person's own."""
        return self.flat @ Vector(direction[0] if len(direction) == 1 else direction)

    def grip(self, side, point, axis, fingers, elbow):
        """A closed hand round a stick through `point` that runs along `axis` (the thumb's side); `fingers`: the way the hand points,
        `elbow`: where the elbow looks. For Pose; Person.grasp then brings the grip onto the point exactly."""
        axis = Vector(axis).normalized()
        along = Vector(fingers) - axis * Vector(fingers).dot(axis)
        along.normalize()
        palm = along.cross(axis) if side == "L" else axis.cross(along)
        return self.at(Vector(point) - along * 0.075), self.way(elbow), self.way(along), self.way(palm)

    def open(self, point, fingers, palm, elbow):
        """An open hand whose wrist lies at `point`."""
        return self.at(point), self.way(elbow), self.way(fingers), self.way(palm)


def braces(p, mat, wide=0.013, out=0.014, spread=17):
    """Two straps from the belt over the shoulders and down the back."""
    for side in (1, -1):
        strap = kit2.MB("braces")
        front = [Vector(body.torso_ring(z, out, 180)[(side * spread) % 180]) for z in (1.005, 1.08, 1.17, 1.25, 1.300)]
        back_ = [Vector(body.torso_ring(z, out, 180)[(90 - side * (spread - 4)) % 180]) for z in (1.290, 1.22, 1.12, 1.01)]
        path, _ = spline_path(front + [Vector((side * 0.088, 0.010, 1.352))] + back_, 44)
        away = [(q - Vector((q.x * 0.4, 0.01, 1.20))).normalized() for q in path]
        sweep(strap, path, away, lambda i: oval(0.0035, wide, 10))
        p.add(strap, mat, skeleton.trunk_weights)


def cropped(p, mat, high=0.135, low=0.052, off=0.007):
    """A man's short hair as a hat leaves it to be seen: the ground coat, tufts over the ears and round the nape."""
    study_ = study("man_head")
    p.add(study_.cap_mesh(), mat, "head")
    mb = kit2.MB("cropped")
    for row in range(2):
        for i in range(13):
            turn = 74 + 212 * (i + 0.5 * row) / 13
            h1 = low + 0.018 * row + (0.022 if turn < 95 or turn > 265 else 0.0)
            lean = 4 if i % 2 else -4
            anchors = [study_.H(turn, high, 0.004), study_.H(turn + lean * 0.5, (high + h1) / 2, off + 0.004), study_.H(turn + lean, h1, off)]
            woman_head.lock(mb, anchors, 0.036, 0.010, rings=16, taper=0.45, root=0.3)
    p.add(mb, mat, "head")
