# People posed by the room's own places (GM6-164: a scene of its own for each hour of the day). A Pose asks for places and directions in the
# figure's space; an Actor is told them in the room's: this hand here, round this stick, the eyes on that needle.
import math

from mathutils import Matrix, Vector

from people import Pose, lifted


class LowHead(Pose):
    """A pose whose head sits `down` metres nearer the shoulders: a shorter neck (GM6-130: the customer's was too long)."""

    def __init__(self, down, **given):
        super().__init__(**given)
        self.down = down

    def solved(self, person):
        bones = super().solved(person)
        lower = bones["chest"][0] @ Vector((0, 0, -self.down))
        for bone, share in (("neck", 0.4), ("head", 1.0)):
            turn, start, now = bones[bone]
            bones[bone] = (turn, start, now + lower * share)
        return bones


def angles(m):
    """(forward, turn to its left, tilt to its left) in degrees, as a Pose has them, of a turn."""
    return (math.degrees(math.asin(max(-1.0, min(1.0, m[2][1])))), math.degrees(math.atan2(-m[0][1], m[1][1])),
        math.degrees(math.atan2(-m[2][0], m[2][2])))


def turn(forward, left, tilt):
    """The turn of three such angles."""
    return (Matrix.Rotation(math.radians(left), 3, "Z") @ Matrix.Rotation(math.radians(forward), 3, "X") @ Matrix.Rotation(math.radians(tilt),
        3, "Y"))


class Actor:
    """A person at a place in the room, turned `yaw` degrees (0 looks at the eye, more to the picture's right)."""

    def __init__(self, person, at, yaw, short=0.0, broad=(1.0, 1.0, 1.0)):
        self.person, self.short = person, short
        self.matrix = Matrix.Translation(Vector(at)) @ Matrix.Rotation(math.radians(yaw), 4, "Z") @ Matrix.Diagonal((*broad, 1.0))
        self.to = self.matrix.inverted()
        self.flat = self.to.to_3x3()
        self.given, self.grips, self.gaze = {}, {}, None

    def body(self, **given):
        """The trunk, the hips, the collars: as a Pose has them, in the figure's own space."""
        self.given |= {k.replace("_", "."): v for k, v in given.items()}
        return self

    def hand(self, side, at, elbow, along, palm):
        """A wrist's place, where the elbow points, the hand's way from the wrist to the fingers and the palm's."""
        self.given["hand." + side] = (self.to @ Vector(at), self.flat @ Vector(elbow), self.flat @ Vector(along), self.flat @ Vector(palm))
        return self

    def grip(self, side, at, elbow, along, stick, over=1):
        """A closed hand round a stick that runs along `stick`: the grip itself lies at `at`. `over` -1 turns the hand about."""
        stick, along = Vector(stick).normalized(), Vector(along)
        along = (along - stick * along.dot(stick)).normalized()
        palm = along.cross(stick * (over if side == "L" else -over))
        self.hand(side, at, elbow, along, palm)
        self.grips[side] = self.to @ Vector(at)
        return self

    def foot(self, side, at, knee, out=0.0, heel=0.0):
        """An ankle's place, where the knee points, the toes' turn and how far the heel is lifted, in degrees."""
        self.given["foot." + side] = (self.to @ Vector(at), self.flat @ Vector(knee), out)
        self.given["heel." + side] = heel
        return self

    def step(self, side, ahead, out=None):
        """A foot on the floor `ahead` metres before where it stands of itself (its toes under a long hem), turned `out` degrees."""
        s, ankle = 1 if side == "L" else -1, self.person.joints["ankle" + side] * self.person.size
        self.given["foot." + side] = (ankle - Vector((0, ahead, 0)), Vector((s * 0.1, -1, 0)), s * 8 if out is None else out)
        return self

    def look(self, at, tilt=0.0):
        """The face turned toward a place."""
        self.gaze = (self.to @ Vector(at), tilt)
        return self

    def face(self, forward, left, tilt):
        """The head turned so in the figure's own space, however the trunk bends under it (a sleeper's on his arms)."""
        chest = Pose(**self.given | {"head": (0, 0, 0)}).solved(self.person)["chest"][0]
        self.given["head"] = angles(chest.inverted() @ turn(forward, left, tilt))
        return self

    def pose(self):
        given = dict(self.given)
        for tag, s in (("L", 1), ("R", -1)):                                        # an arm nobody asked for hangs
            given.setdefault("hand." + tag, (Vector((s * 0.27, 0.0, 0.86)) * self.person.size, (s * 0.3, 1, 0), None, None))
        if self.gaze:
            at, tilt = self.gaze
            for _ in range(2):
                bones = Pose(**given).solved(self.person)
                r, _, now = bones["head"]
                eyes = (r @ Vector((0, -0.06, 0.085)) + now) * self.person.size
                way = (at - eyes).normalized()
                wanted = turn(math.degrees(math.asin(-way.z)), math.degrees(math.atan2(way.x, -way.y)), tilt)
                given["head"] = angles(bones["chest"][0].inverted() @ wanted)
        pose = LowHead(self.short, **given) if self.short else Pose(**given)
        if self.grips:
            self.person.grasp(pose, **self.grips)
        self.head = tuple(round(a) for a in given.get("head", (0, 0, 0)))
        return pose

    def bring(self, side, at, looking, tilt=0.0):
        """The figure moved until one of its eyes ("L", "R") lies at a place while it looks at another (at a spyglass); after `body`, before the
        hands: he shifts on the floor and bends or stretches his knees."""
        joint, size = self.person.joints["neck1"], self.person.head_size
        head = self.person.head
        eye = lifted(((1 if side == "L" else -1) * 0.0345 * head.K, -0.100 * head.K, head.CH + (1.481 - 1.392) * head.K))
        eye = joint + (eye - joint) * size
        for _ in range(8):
            self.look(looking, tilt)
            r, start, now = self.pose().solved(self.person)["head"]
            d = Vector(at) - self.matrix @ ((r @ (eye - start) + now) * self.person.size)
            self.matrix = Matrix.Translation((d.x, d.y, 0)) @ self.matrix
            self.to = self.matrix.inverted()
            self.flat = self.to.to_3x3()
            self.given["hips"] = Vector(self.given.get("hips", (0, 0, 0))) + Vector((0, 0, d.z))
        return self

    def rest(self, at):
        """The hips moved until the head's middle lies at a place (a sleeper's on what he lies on); after `body`, `hand` and `face`."""
        for _ in range(6):
            pose = self.pose()
            r, _, now = pose.solved(self.person)["head"]
            middle = (r @ Vector((0, -0.012, 0.095)) + now) * self.person.size
            self.given["hips"] = Vector(self.given.get("hips", (0, 0, 0))) + (self.to @ Vector(at) - middle)
        return self

    def put(self, room, name):
        """Drawn into the room; keeps the bones for what the hands hold, and the points for what lies on the figure."""
        kept = _Kept(room)
        self.bones = self.person.put(kept, self.pose(), self.matrix, name)
        self.skin = kept.points
        return self

    def points(self, *bones):
        """The figure's points in the room that these bones carry ("thigh", "shin" ...)."""
        rows = [row for mb, _ in self.person.pieces for row in mb.w]
        return [p for p, row in zip(self.skin, rows) if max(row, key=row.get).split(".")[0] in bones]

    def held(self, side):
        """Where a thing in the hand lies, in the room (Person.held)."""
        return self.matrix @ self.person.held(self.bones, side)


class _Kept:
    """A room that remembers where the points of what is put into it came to lie."""

    def __init__(self, room):
        self.room, self.points = room, []

    def put(self, shape, matrix=Matrix.Identity(4), **given):
        self.points = [matrix @ Vector(v) for v in shape.v]
        return self.room.put(shape, matrix, **given)


class Ground:
    """What lies under a cloth: how high the highest of some points stands at a place."""

    def __init__(self, points, cell=0.02):
        self.cell, self.cells = cell, {}
        for p in points:
            key = (math.floor(p.x / cell), math.floor(p.y / cell))
            if key not in self.cells or self.cells[key].z < p.z:
                self.cells[key] = p

    def high(self, x, y, reach=0.035, otherwise=-9.0):
        n = math.ceil(reach / self.cell)
        i, j = math.floor(x / self.cell), math.floor(y / self.cell)
        found = [p.z for a in range(i - n, i + n + 1) for b in range(j - n, j + n + 1)
            for p in (self.cells.get((a, b)),) if p is not None and math.hypot(p.x - x, p.y - y) <= reach]
        return max(found, default=otherwise)


def settle(grid, ground, clear=0.010, reach=0.035, rounds=6, free=lambda p: True):
    """A cloth's rows of points laid over what stands up under them: none lower than `clear` above it, and the cloth spans the hollows beside it.
    `free`: which points may be lifted."""
    least = [[max(p.z, ground.high(p.x, p.y, reach) + clear) if free(p) else None for p in row] for row in grid]
    for row, low in zip(grid, least):
        for p, z in zip(row, low):
            p.z = p.z if z is None else z
    for _ in range(rounds):
        now = [[p.z for p in row] for row in grid]
        for j in range(1, len(grid) - 1):
            for i in range(1, len(grid[j]) - 1):
                if least[j][i] is not None:
                    grid[j][i].z = max(least[j][i], (now[j - 1][i] + now[j + 1][i] + now[j][i - 1] + now[j][i + 1]) / 4)
    return grid
