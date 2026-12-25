# The horse carriage (GM6 step C6), the sample: an adventurer's covered wagon with a draught horse before it. It goes to the
# right. The horse and the wagon can be made alone (the page's question).
import math

from mathutils import Matrix, Vector

import kit as W
from flesh import Flesh
from kit import GOLD, IRON, Thing, bright, lerp, mix, shade, star, stroke
from supplies import box, flat_marks

K = W.K
SCALE = 0.05
RARITY = {"horse-carriage": 2, "horse-carriage-alone": 2}
POSES = {"horse-carriage": {"yaw": -38, "pitch": 14}, "horse-carriage-alone": {"yaw": -34, "pitch": 14}}


def tones(t):
    tone, flat = t.tones.tone, t.tones.flat
    tone("canvas", "#f1e6c8", "#b7a49a")
    tone("canvas.edge", "#c2504a", "#80343f")
    tone("inside", "#6a4a4c", "#4a3440")
    tone("wood", "#b0713f", "#74443f")
    tone("wood.dark", "#7d4c36", "#523239")
    tone("wheel", "#d9a55c", "#96634c")
    tone("leather", "#7a4632", "#4d2c31")
    tone("cloth", "#3f7f9a", "#2a4f74")
    t.metal(GOLD)
    t.metal(IRON)
    tone("lamp", "#fff0a8", "#ffc85a", glow=("#ffb03c", 0.9))
    tone("coat", "#c98a55", "#8c5649")
    tone("hair", "#f6e6c4", "#c0a193")
    tone("hoof", "#5d4a4c", "#3d3038")
    tone("muzzle", "#8d5d50", "#634249")
    flat("eye", "#2c1a22")
    flat("glint", "#ffffff")
    flat("grain", "#8a5236")


# ------------------------------------------------------------------------------------------------- the wagon

def wagon(t, at):
    """The wagon, its middle at x = `at`."""
    wood, iron, cover, lamp, marks = t.piece(sharp=35), t.piece(), t.piece(sharp=50), t.piece(), t.marks()
    long, half = 1.42, 0.56

    def sag(x):
        """The bed's line: it rises toward both ends."""
        return 0.10 * abs(x / long) ** 2.2
    # The bed: three planks a side, the ends higher, flaring a little.
    for k in range(3):
        low, high = 0.86 + 0.185 * k, 0.86 + 0.185 * (k + 1) - 0.018
        for side in (-1, 1):
            rings = []
            for i in range(17):
                x = lerp(-long, long, i / 16)
                y = half + 0.05 * (low - 0.86) + 0.0
                y1 = half + 0.05 * (high - 0.86)
                d = sag(x)
                rings.append([Vector((at + x, side * (y - 0.05), low + d)), Vector((at + x, side * (y + 0.02), low + d)), Vector((at + x, side * (y1 + 0.035), high + d)), Vector((at + x, side * (y1 - 0.05), high + d))])
            K.loft(wood, rings, mat="wood" if k != 1 else "cloth", cap_start="wood.dark", cap_end="wood.dark")
    for end in (-1, 1):
        box(wood, (0.07, 2 * half + 0.05, 0.52), "wood.dark", Matrix.Translation((at + end * (long - 0.05), 0, 1.24)), 0.02)
    box(wood, (2 * long - 0.05, 2 * half - 0.04, 0.08), "wood.dark", Matrix.Translation((at, 0, 0.88)), 0.02)
    # Iron straps down its side, with a bolt at each end.
    for x in (-1.06, -0.36, 0.36, 1.06):
        for side in (-1, 1):
            d = sag(x)
            box(iron, (0.085, 0.045, 0.62), IRON, Matrix.Translation((at + x, side * (half + 0.045), 1.13 + d)), 0.015)
            for z in (0.90, 1.37):
                W.bead(iron, (at + x, side * (half + 0.075), z + d), 0.034, GOLD)
    # The cover over five hoops, bellied between them, reaching forward over the driver, a red hem at both ends.
    stations = []
    shares = [0.0, 1 / 32] + [k / 16 for k in range(1, 16)] + [31 / 32, 1.0]
    across, last = 18, len(shares) - 1
    for u in shares:
        x = lerp(-long - 0.16, long + 0.22, u)
        hoop = (u * 4) % 1.0
        belly = 0.035 * math.sin(math.pi * hoop) if 0 < u < 1 else 0
        lean = 0.10 * max(0, (u - 0.72) / 0.28) ** 1.5 + 0.09 * max(0, (0.2 - u) / 0.2) ** 1.5
        stations.append((x, belly, lean))

    def arch(x, belly, lean, thick):
        points = []
        foot = 1.36 + sag(max(-long, min(long, x)))
        for i in range(across + 1):
            a = math.pi * i / across
            c, s = math.cos(a), math.sin(a)
            w = (half + 0.07 - belly - thick) * math.copysign(abs(c) ** 0.72, c)
            h = (0.98 + lean - belly - thick) * abs(s) ** 0.84
            points.append(Vector((at + x + (0.10 * s if x > long else -0.06 * s if x < -long else 0), -w, foot + h)))
        return points
    outer = [arch(x, b, l, 0.0) for x, b, l in stations]
    inner = [arch(x, b, l, 0.045) for x, b, l in stations]
    ids_o = [cover.add(r) for r in outer]
    ids_i = [cover.add(r) for r in inner]
    for i in range(last):
        slot = "canvas.edge" if i in (0, last - 1) else "canvas"
        for j in range(across):
            cover.face((ids_o[i][j], ids_o[i + 1][j], ids_o[i + 1][j + 1], ids_o[i][j + 1]), slot)
            cover.face((ids_i[i][j + 1], ids_i[i + 1][j + 1], ids_i[i + 1][j], ids_i[i][j]), "inside")
        for j in (0, across):
            cover.face((ids_o[i][j], ids_i[i][j], ids_i[i + 1][j], ids_o[i + 1][j]), slot)
    for i in (0, last):
        for j in range(across):
            cover.face((ids_o[i][j], ids_i[i][j], ids_i[i][j + 1], ids_o[i][j + 1]), "canvas.edge")
    # A star painted on the canvas.
    def on_cover(x, z):
        u = (x + long + 0.16) / (2 * long + 0.38)
        k = next(k for k in range(last) if u <= shares[k + 1])
        ring = [a.lerp(b, (u - shares[k]) / (shares[k + 1] - shares[k])) for a, b in zip(outer[k], outer[k + 1])]
        middle = across // 2
        for a, b in zip(ring[:middle], ring[1:middle + 1]):
            if a.z <= z <= b.z:
                p = a.lerp(b, (z - a.z) / max(b.z - a.z, 1e-6))
                return Vector((at + x, p.y - 0.012, z))
        return Vector((at + x, ring[middle].y, z))
    flat_marks(marks, [W.disc(-0.02, 1.86, 0.235, 32), W.disc(-0.02, 1.86, 0.195, 32)], "canvas.edge", on_cover, fine=0.1)
    flat_marks(marks, [star(-0.02, 1.86, 0.17, 0.42, 8)], "canvas.edge", on_cover, fine=0.08)
    # Wheels: the hind ones larger, spokes in front of the dark behind.
    for x, r in ((-0.88, 0.66), (0.90, 0.52)):
        box(wood, (0.13, 1.5, 0.13), "wood.dark", Matrix.Translation((at + x, 0, r)), 0.02)
        for side in (-1, 1):
            hub = Matrix.Translation((at + x, side * 0.80, r)) @ Matrix.Rotation(math.radians(90), 4, "X")
            K.lathe(iron, [(r, -0.055), (r + 0.035, -0.055), (r + 0.035, 0.055), (r, 0.055), (r, -0.055)], seg=W.around(r), mat=IRON, axis_matrix=hub)
            K.lathe(wood, [(r - 0.10, -0.05), (r, -0.05), (r, 0.05), (r - 0.10, 0.05), (r - 0.10, -0.05)], seg=W.around(r), mat="wheel", axis_matrix=hub)
            K.lathe(wood, [(0.0, -0.10), (0.115, -0.09), (0.13, 0.0), (0.115, 0.09), (0.0, 0.10)], seg=14, mat="wheel", axis_matrix=hub)
            W.bead(iron, (at + x, side * 0.90, r), 0.066, GOLD)
            for k in range(10 if r > 0.6 else 8):
                a = 2 * math.pi * k / (10 if r > 0.6 else 8) + 0.2
                K.tube(wood, [hub @ Vector((math.cos(a) * q, math.sin(a) * q, 0)) for q in (0.08, r * 0.55, r - 0.06)], [0.044, 0.034, 0.040], seg=8, mat="wheel")
    # The driver's bench and its step, a lantern on a bow at the front, a cask and a rolled blanket behind.
    box(wood, (0.34, 1.02, 0.07), "wood", Matrix.Translation((at + long + 0.14, 0, 1.30)), 0.02)
    box(wood, (0.30, 0.96, 0.05), "wood.dark", Matrix.Translation((at + long + 0.20, 0, 0.90)) @ Matrix.Rotation(math.radians(-24), 4, "Y"), 0.02)
    K.tube(iron, K.curve_points([(at + long + 0.05, -0.56, 1.42), (at + long + 0.24, -0.62, 1.98), (at + long + 0.44, -0.62, 1.96)], 13), 0.026, seg=8, mat=IRON)
    m = Matrix.Translation((at + long + 0.45, -0.62, 1.50))
    K.lathe(iron, [(0.0, 0.0), (0.125, 0.0), (0.135, 0.03), (0.10, 0.07)], seg=20, mat=IRON, axis_matrix=m)
    K.lathe(lamp, [(0.095, 0.06), (0.128, 0.12), (0.128, 0.24), (0.095, 0.30)], seg=20, mat="lamp", axis_matrix=m)
    K.lathe(iron, [(0.10, 0.295), (0.14, 0.31), (0.05, 0.41), (0.0, 0.42)], seg=20, mat=IRON, axis_matrix=m)
    cask = Matrix.Translation((at - long - 0.24, -0.20, 1.16)) @ Matrix.Rotation(math.radians(90), 4, "X")
    K.lathe(wood, W.smooth([(0.0, -0.27, True), (0.165, -0.27, True), (0.215, 0.0), (0.165, 0.27, True), (0.0, 0.27)], per=6), seg=20, mat="wood", axis_matrix=cask)
    for z in (-0.15, 0.15):
        K.lathe(iron, [(0.19, z - 0.03), (0.212, z - 0.03), (0.212, z + 0.03), (0.19, z + 0.03)], seg=20, mat=IRON, axis_matrix=cask)
    box(wood, (0.50, 1.0, 0.05), "wood.dark", Matrix.Translation((at - long - 0.20, 0, 0.92)), 0.02)
    # A word of the grain on the planks.
    for k, (x, z, w) in enumerate(((-1.2, 0.945, 0.26), (-0.66, 0.945, 0.34), (0.02, 0.95, 0.30), (0.70, 0.945, 0.30), (-0.72, 1.33, 0.30), (0.05, 1.33, 0.26), (0.72, 1.335, 0.28))):
        flat_marks(marks, [stroke([(x - w / 2, z), (x, z + 0.012), (x + w / 2, z)], 0.012)], "grain", lambda px, pz: Vector((at + px, -(half + 0.05 * (pz - 0.86) + 0.038), pz + sag(px))), fine=0.2)
    return at + long


# ------------------------------------------------------------------------------------------------- the horse

def horse(t, at):
    """A draught horse in a trot, its middle at x = `at`; its harness. Returns where the shafts end at its sides."""
    coat, hair, hoofs, straps, brass, marks = t.piece(sharp=180), t.piece(sharp=60), t.piece(), t.piece(), t.piece(), t.marks()
    f = Flesh(0.13)

    def p(x, y, z):
        return (at + x, y, z)
    f.bone(p(-0.50, 0, 1.36), 0.37, p(0.42, 0, 1.33), 0.36, flat=0.92)
    f.bone(p(-0.62, 0, 1.40), 0.37, flat=0.98)
    f.bone(p(0.58, 0, 1.36), 0.35, flat=0.92)
    f.bone(p(0.62, 0, 1.52), 0.30, p(1.02, 0, 2.02), 0.185, flat=0.74, melt=0.16)
    f.bone(p(1.05, 0, 2.10), 0.195, p(1.46, 0, 1.86), 0.115, flat=0.84, melt=0.08)
    f.bone(p(1.10, 0, 2.02), 0.175, flat=0.80, melt=0.08)
    f.bone(p(1.49, 0, 1.835), 0.128, flat=0.92, melt=0.07)
    trunk = Flesh(0.13)     # what the harness lies on
    trunk.bones = list(f.bones)
    # The legs: the off fore lifted and reaching, the others at a trot's step.
    legs = (  # y, shoulder, knee, fetlock, how thick above
        (-0.20, (0.60, 1.16), (0.52, 0.70), (0.40, 0.28), 0.18),
        (0.20, (0.66, 1.16), (1.02, 0.92), (0.98, 0.50), 0.18),
        (-0.20, (-0.62, 1.20), (-0.56, 0.72), (-0.38, 0.28), 0.25),
        (0.20, (-0.72, 1.22), (-0.86, 0.74), (-1.04, 0.36), 0.25))
    ends = []
    for y, (x0, z0), (x1, z1), (x2, z2), thick in legs:
        f.bone(p(x0, y * 0.9, z0), thick, p(x1, y, z1), 0.090, melt=0.10)
        f.bone(p(x1, y, z1), 0.092, p(x2, y, z2), 0.066, melt=0.05)
        ends.append((Vector(p(x2, y, z2)), (Vector(p(x2, y, z2)) - Vector(p(x1, y, z1))).normalized()))

    def slot(middle):
        x, y, z = middle[0] - at, middle[1], middle[2]
        return "muzzle" if x > 1.43 and z < 2.0 else "coat"
    f.skin(coat, slot, cell=0.058)
    # Each hoof, with the long hair of a draught horse over it.
    for (foot, down), (y, *_), front in zip(ends, legs, (True, True, False, False)):
        level = Vector((0, 0, -1))
        way = (down * 0.55 + level * 0.45).normalized() if foot.z > 0.4 else level
        turn = Matrix.Translation(foot) @ way.to_track_quat("Z", "Y").to_matrix().to_4x4()
        K.lathe(hair, [(0.060, -0.10), (0.095, -0.02), (0.135, 0.09), (0.150, 0.17), (0.10, 0.175)], seg=20, mat="hair", axis_matrix=turn)
        K.lathe(hoofs, [(0.0, 0.12), (0.095, 0.12), (0.125, 0.26), (0.115, 0.275), (0.0, 0.275)], seg=20, mat="hoof", axis_matrix=turn)

    def lock(points, wide, slot="hair", flat=0.55, n=11, reference=(0, 1, 0)):
        """A lock of hair: full in its first half, then to a point."""
        line = K.curve_points(points, n)
        K.tube(hair, line, [wide * (0.45 + 0.55 * math.sin(math.pi * min(i / (n - 1) * 1.35, 1.0) ** 0.8)) if i / (n - 1) < 0.45 else
                            max(wide * (1 - ((i / (n - 1) - 0.45) / 0.55) ** 1.7), 0.004) for i in range(n)], seg=8, mat=slot, flat=flat, reference=reference)
    # The mane falls to the near side and blows back; the forelock; the tail held high.
    crest = K.curve_points([(1.10, 2.28), (0.96, 2.26), (0.80, 2.06), (0.64, 1.84), (0.50, 1.68)], 8)
    for i, (x, z) in enumerate(crest):
        long = 0.40 + 0.05 * math.sin(i * 2.1)
        lock([p(x + 0.04, 0.02, z - 0.06), p(x - 0.05, -0.13, z + 0.02), p(x - 0.17, -0.205, z - long * 0.45), p(x - 0.30, -0.20, z - long * 0.82)], 0.105)
        lock([p(x + 0.04, -0.02, z - 0.06), p(x - 0.05, 0.13, z + 0.01), p(x - 0.15, 0.20, z - long * 0.45), p(x - 0.26, 0.20, z - long * 0.80)], 0.10)
    lock([p(1.06, 0, 2.26), p(1.18, -0.06, 2.30), p(1.28, -0.10, 2.17), p(1.27, -0.12, 2.05)], 0.070)
    for y, drop, back in ((0.0, 0.0, 0.0), (-0.07, 0.10, -0.05), (0.07, 0.07, 0.04), (0.0, 0.20, 0.13)):
        lock([p(-0.92, y * 0.3, 1.52), p(-1.12, y * 0.8, 1.62 - drop * 0.3), p(-1.32 + back, y, 1.40 - drop * 0.6), p(-1.38 + back, y * 1.2, 1.06 - drop), p(-1.52 + back, y * 1.3, 0.76 - drop * 0.6)], 0.135, flat=0.8, n=13)
    # Ears.
    for side in (-1, 1):
        lock([p(1.02, side * 0.085, 2.22), p(1.01, side * 0.13, 2.38), p(1.06, side * 0.14, 2.56)], 0.078, slot="coat", flat=0.6, n=7)
    # Its face: an eye on each side, a nostril, a white blaze.
    for side in (-1, 1):
        for q, slot_, dx, dz, squash in ((0.050, "eye", 0, 0, 1.30), (0.017, "glint", -0.012, 0.028, 1.0)):
            flat_marks(marks, [W.disc(1.185 + dx, 2.085 + dz, q, 18, squash=squash)], slot_, lambda x, z, side=side, s=slot_: f.onto(p(x, side * 0.6, z), 0.008 if s == "eye" else 0.013, toward=(0, -side, 0)), fine=0.05)
        flat_marks(marks, [W.disc(1.505, 1.865, 0.024, 12, squash=0.7, turn=0.8)], "eye", lambda x, z, side=side: f.onto(p(x, side * 0.6, z), 0.006, toward=(0, -side, 0)), fine=0.05)
        smile = stroke([(1.40, 1.775), (1.46, 1.768), (1.53, 1.80)], 0.012)
        flat_marks(marks, [smile], "eye", lambda x, z, side=side: f.onto(p(x, side * 0.6, z), 0.006, toward=(0, -side, 0)), fine=0.05)
    down = Vector((0.50, 0, 0.87)).normalized()
    blaze = stroke([(0.0, 0.0), (0.18, 0.0), (0.36, 0.0)], [0.055, 0.050, 0.042, 0.036, 0.032, 0.030, 0.030, 0.030, 0.030, 0.030, 0.030, 0.032, 0.036, 0.042, 0.046, 0.040, 0.020])
    flat_marks(marks, [blaze], "hair", lambda u, y: f.onto(Vector(p(1.12, 0, 2.24)) + Vector((0.855, 0, -0.52)) * u + Vector((0, y, 0)) + down * 0.12, 0.007, toward=tuple(-down)), fine=0.05)

    # The harness: a padded collar with brass, a girth and a saddle cloth, a breeching round the hind quarters, the bridle and reins.
    def round_body(x, lean, lift, z0=1.40, n=28, tall=0.66):
        """A loop about the body, seen along x: each point brought onto the skin."""
        out = []
        for k in range(n):
            a = 2 * math.pi * k / n
            start = Vector(p(x + lean * math.sin(a) * tall, math.cos(a) * 0.85, z0 + math.sin(a) * tall))
            middle = Vector(p(x + lean * math.sin(a) * 0.1, 0, z0))
            out.append(trunk.onto(start, lift, toward=tuple((middle - start).normalized())))
        return out
    W.hoop(straps, round_body(0.72, -0.40, 0.045, z0=1.60, tall=0.66), 0.085, "leather", seg=8, up=(1, 0, 0))
    W.hoop(brass, round_body(0.72, -0.40, 0.115, z0=1.60, tall=0.66), 0.026, GOLD, seg=6, up=(1, 0, 0))
    for y in (-1, 1):
        W.bead(brass, trunk.onto(p(0.52, y * 0.10, 2.4), 0.13, toward=(0, 0, -1)), 0.045, GOLD)

    def band(points, half_wide, slot, lift, along=(1, 0, 0), im=None):
        """A flat strap along points on the skin."""
        im = im or straps
        near = [im.add([q + Vector(along) * w for q in points]) for w in (-half_wide, half_wide)]
        for k in range(len(points) - 1):
            im.face((near[0][k], near[0][k + 1], near[1][k + 1], near[1][k]), slot)
    for x, wide, slot_, lift, share in ((0.02, 0.27, "cloth", 0.020, 0.62), (0.02, 0.060, "leather", 0.045, 1.0)):
        rows = []
        n = 30
        for u in range(4):
            dx = lerp(-wide, wide, u / 3)
            row = []
            for k in range(n + 1):
                a = math.pi / 2 + math.pi * 2 * (k / n - 0.5) * share
                start = Vector(p(x + dx, math.cos(a) * 0.9, 1.36 + math.sin(a) * 0.9))
                row.append(trunk.onto(start, lift, toward=(0, -math.cos(a), -math.sin(a))))
            rows.append(straps.add(row))
        for r0, r1 in zip(rows, rows[1:]):
            for k in range(n):
                straps.face((r0[k], r0[k + 1], r1[k + 1], r1[k]), slot_)
        if slot_ == "cloth":
            edge = [trunk.onto(Vector(p(x + dx, math.cos(a) * 0.9, 1.36 + math.sin(a) * 0.9)), lift + 0.004, toward=(0, -math.cos(a), -math.sin(a)))
                    for dx, a in [(lerp(-wide, wide, i / 10), math.pi / 2 - math.pi * share) for i in range(11)]]
            K.tube(brass, edge, 0.020, seg=6, mat=GOLD)
            edge = [trunk.onto(Vector(p(x + dx, math.cos(a) * 0.9, 1.36 + math.sin(a) * 0.9)), lift + 0.004, toward=(0, -math.cos(a), -math.sin(a)))
                    for dx, a in [(lerp(-wide, wide, i / 10), math.pi / 2 + math.pi * share) for i in range(11)]]
            K.tube(brass, edge, 0.020, seg=6, mat=GOLD)
    for side in (-1, 1):
        # The breeching: from the girth back round the quarters.
        line = [trunk.onto(p(x, side * 0.9, z), 0.028, toward=(0, -side, 0)) for x, z in ((0.05, 1.30), (-0.20, 1.29), (-0.45, 1.28), (-0.70, 1.28))]
        line += [trunk.onto(p(-0.62 - 0.75 * math.cos(a), side * 0.75 * math.sin(a), 1.28), 0.028, toward=(math.cos(a), -side * math.sin(a), 0)) for a in (math.radians(70), math.radians(45), math.radians(20), 0.0)]
        K.tube(straps, line, 0.034, seg=8, mat="leather")
        # The bridle: a cheek strap, a noseband and a browband, a brass ring at the bit, the rein back to the bench.
        def cheek(x, z, lift=0.016):
            return trunk.onto(p(x, side * 0.6, z), lift, toward=(0, -side, 0))
        K.tube(straps, [cheek(1.055, 2.20), cheek(1.09, 2.08), cheek(1.20, 1.95), cheek(1.375, 1.84)], 0.019, seg=6, mat="leather")
        ring = cheek(1.385, 1.835, 0.030)
        W.hoop(brass, [ring + Vector((0.040 * math.cos(2 * math.pi * k / 16), 0, 0.040 * math.sin(2 * math.pi * k / 16))) for k in range(16)], 0.013, GOLD, seg=6)
        rein = [ring, Vector(p(1.10, side * 0.29, 1.70)), Vector(p(0.62, side * 0.40, 1.78)), Vector(p(0.0, side * 0.41, 1.80)), Vector(p(-0.75, side * 0.36, 1.78)), Vector(p(-1.40, side * 0.22, 1.62))]
        K.tube(straps, K.curve_points([tuple(q) for q in rein], 17), 0.016, seg=6, mat="leather")
    nose = [trunk.onto(Vector((at + 1.30 - 0.05 * math.sin(a), 0.4 * math.cos(a), 1.95 + 0.4 * math.sin(a))), 0.014, toward=tuple((Vector((0.02, -math.cos(a), -math.sin(a)))).normalized())) for a in (2 * math.pi * k / 28 for k in range(28))]
    W.hoop(straps, nose, 0.019, "leather", seg=6, up=(1, 0, 0))
    # The shafts, from the wagon along both flanks to the collar.
    return [(at + 0.66, side * 0.50, 1.24) for side in (-1, 1)]


def carriage(with_horse=True):
    t = Thing("horse-carriage", SCALE)
    tones(t)
    front = wagon(t, 0.0 if not with_horse else -1.80)
    shafts = t.piece()
    if with_horse:
        for tip in horse(t, 1.52):
            side = math.copysign(1, tip[1])
            K.tube(shafts, K.curve_points([(front - 0.30, side * 0.40, 0.66), (front + 0.45, side * 0.47, 0.86), (front + 1.4, side * 0.50, 1.16), tip], 21), [lerp(0.055, 0.038, i / 20) for i in range(21)], seg=10, mat="wood.dark")
            W.bead(shafts, tip, 0.055, GOLD)
    else:
        for side in (-1, 1):
            K.tube(shafts, K.curve_points([(front - 0.30, side * 0.40, 0.66), (front + 0.6, side * 0.45, 0.62), (front + 1.55, side * 0.44, 0.10)], 17), [lerp(0.055, 0.040, i / 16) for i in range(17)], seg=10, mat="wood.dark")
            W.bead(shafts, (front + 1.55, side * 0.44, 0.10), 0.055, GOLD)
    return t


MAKERS = {"horse-carriage": lambda: carriage(True), "horse-carriage-alone": lambda: carriage(False)}
NAMES = list(MAKERS)


def make(name):
    return MAKERS[name]()
