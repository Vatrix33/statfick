# The cauldron and the anvil (GM6 step C3), the samples. Both are drawn live, so each is a few models that whoever shows it puts
# together: the pot, and beside it, each for itself about the same origin, what moves or changes its colour (the brew, the ladle,
# the fire, a bubble, a ripple, a wisp of steam, a spark); the anvil, its hammer and a spark; and a table for the Tailor's.
#
# The brew's slots (brew, brew.light, brew.deep, steam) take the colour of what is in the pot from whoever shows it; here they
# are clear water's.
import math

from mathutils import Matrix, Vector

import kit as W
from kit import GOLD, IRON, Thing, bright, lerp, mix, shade, star, stroke
from supplies import box, flat_marks

K = W.K
SCALE = 0.05
WATER = "#7db9c4"
# How high the brew stands in the pot, and how wide its surface is.
LEVEL, WIDE = 1.56, 0.94


def brew_tones(t, colour, glow=0.0):
    """The brew's tones from its one colour, as the harness makes them for any other (ThingSamples.Brew)."""
    t.tones.tone("brew", colour, shade(colour), glow=(colour, glow))
    t.tones.flat("brew.light", bright(colour, 0.5), glow=(colour, glow))
    t.tones.flat("brew.deep", shade(colour, 0.74), glow=(colour, glow * 0.5))
    t.tones.flat("steam", mix(colour, "#ffffff", 0.62), airy=True)


def level(x, y, up=0.0):
    return Vector((x, y, LEVEL + up))


# ------------------------------------------------------------------------------------------------- the cauldron

def cauldron():
    t = Thing("cauldron", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("iron", "#5d6173", "#33344a", shine=("#c3cbe0", 0.34, 0.80))
    tone("rim", "#7b8094", "#454760", shine=("#e2e8f6", 0.32, 0.85))
    tone("inside", "#34344a", "#232338")
    t.metal(GOLD)
    tone("bark", "#8a5a40", "#553642")
    tone("wood", "#d9a56c", "#9a6652")
    tone("stone", "#8d92a0", "#565a72")
    flat("ember", "#ffb347", glow=("#ff7a2c", 0.8))
    pot, inside, brass, feet, logs, stones, marks = t.piece(sharp=50), t.piece(sharp=180), t.piece(), t.piece(), t.piece(sharp=50), t.piece(sharp=180), t.marks()
    # The pot: full-bellied, drawn in at its neck, a rolled rim that flares.
    outer = W.smooth([(0.0, 0.26, True), (0.58, 0.29), (1.12, 0.52), (1.43, 0.94), (1.36, 1.28), (1.10, 1.48), (1.00, 1.57)], per=7)
    round_ = W.around(1.47)
    K.lathe(pot, W.thinned(outer), seg=round_, mat="iron")
    rolled = [(1.08 + 0.105 * math.cos(a), 1.645 + 0.07 * math.sin(a)) for a in (math.radians(-140 + 320 * k / 9) for k in range(10))]
    K.lathe(pot, [(1.00, 1.57)] + rolled + [(0.96, 1.62)], seg=round_, mat="rim")
    K.lathe(inside, [(0.965, 1.65), (0.97, 1.56), (0.95, 1.42), (0.0, 1.40)], seg=round_, mat="inside")
    # A brass band about its belly with a stud at every step, and a moon and stars between them.
    K.lathe(brass, [(1.405, 0.88), (1.465, 0.895), (1.470, 0.985), (1.415, 1.00)], seg=round_, mat=GOLD)
    for k in range(16):
        a = 2 * math.pi * (k + 0.5) / 16
        W.bead(brass, (1.465 * math.cos(a), 1.465 * math.sin(a), 0.94), 0.048, GOLD)
    curve = [(r, z) for r, z in W.smooth([(1.12, 0.52), (1.43, 0.94), (1.36, 1.28), (1.10, 1.48)], per=12)]

    def belly(a, up):
        """The pot's skin at an angle (degrees, 0 the front), at a height."""
        r = next(lerp(r0, r1, (up - z0) / (z1 - z0)) for (r0, z0), (r1, z1) in zip(curve, curve[1:]) if z0 <= up <= z1)
        b = math.radians(a)
        return Vector((math.sin(b) * (r + 0.006), -math.cos(b) * (r + 0.006), up))
    for k in range(9):
        a = -80 + 20 * k
        if k % 2 == 0:
            moon = [(0.088 * math.cos(q), 0.088 * math.sin(q)) for q in (math.radians(50 + 260 * i / 20) for i in range(21))]
            moon += [(0.037 + 0.071 * math.cos(q), 0.071 * math.sin(q)) for q in (math.radians(292 - 224 * i / 16) for i in range(17))]
            flat_marks(marks, [moon], GOLD, lambda x, y, a=a: belly(a + math.degrees(x / 1.4), 1.205 + y))
        else:
            flat_marks(marks, [star(0, 0, 0.070, 0.36)], GOLD, lambda x, y, a=a: belly(a + math.degrees(x / 1.4), 1.205 + y))
    # A ring to carry it by on each side, in an eye.
    for side in (-1, 1):
        W.bead(brass, (side * 1.37, 0, 1.30), 0.115, GOLD)
        turn = Matrix.Translation((side * 1.47, 0, 1.24)) @ Matrix.Rotation(math.radians(side * 16), 4, "Y")
        W.hoop(feet, [turn @ Vector((0, 0.24 * math.sin(2 * math.pi * k / 20), -0.24 + 0.24 * math.cos(2 * math.pi * k / 20))) for k in range(20)], 0.052, "rim", up=(1, 0, 0))
    # Three claws for feet.
    for deg in (-118, -62, 90):
        a = math.radians(deg)
        c, s = math.cos(a), math.sin(a)
        line = K.curve_points([(0.78, 0.46), (1.10, 0.38), (1.22, 0.19), (1.15, 0.02)], 9)
        K.tube(feet, [(c * r, s * r, z) for r, z in line], [lerp(0.155, 0.062, (i / 8) ** 0.8) for i in range(9)], seg=10, mat="iron")
        W.bead(feet, (c * 1.16, s * 1.16, 0.055), 0.095, "rim")
    # Under it a small hearth: four split logs, embers between them, a ring of stones.
    for k, deg in enumerate((-160, -122, -90, -55, -18, 30, 150)):
        a = math.radians(deg)
        lay = Matrix.Rotation(a, 4, "Z") @ Matrix.Translation((0.16, 0, 0.13 + 0.03 * (k % 2))) @ Matrix.Rotation(math.radians(84), 4, "Y")
        K.lathe(logs, [(0.0, 0.0), (0.112, 0.0), (0.118, 0.02), (0.118, 0.76), (0.106, 0.78)], seg=12, mat="bark", axis_matrix=lay)
        K.lathe(logs, [(0.106, 0.78), (0.0, 0.782)], seg=12, mat="wood", axis_matrix=lay)
    flat_marks(marks, [W.disc(0, 0, 0.80, 30)], "ember", lambda x, y: Vector((x, y, 0.055)))
    for k in range(15):
        a = 2 * math.pi * k / 15 + 0.1
        q = 0.155 + 0.03 * math.sin(k * 2.4)
        turn = Matrix.Translation((1.60 * math.cos(a), 1.42 * math.sin(a), 0.085)) @ Matrix.Rotation(a + 0.5 * math.sin(k * 1.7), 4, "Z")
        K.lathe(stones, [(0.0, -q * 0.6), (q * 0.8, -q * 0.52), (q * 1.12, -q * 0.1), (q * 0.98, q * 0.32), (q * 0.52, q * 0.58), (0.0, q * 0.62)], seg=9, mat="stone",
                axis_matrix=turn @ Matrix.Diagonal((1.1, 0.85, 1, 1)))
    return t


def cauldron_brew():
    """The brew: a level disc with a bright edge where it meets the iron, and the strokes that go round when it is stirred."""
    t = Thing("cauldron-brew", SCALE)
    brew_tones(t, WATER)
    disc, marks = t.piece(sharp=180), t.marks()
    K.lathe(disc, [(WIDE, LEVEL - 0.10), (WIDE, LEVEL - 0.004), (WIDE * 0.8, LEVEL), (0.0, LEVEL)], seg=64, mat="brew")
    flat_marks(marks, [W.disc(0, 0, WIDE * 0.965, 64), W.disc(0, 0, WIDE * 0.925, 64)], "brew.light", lambda x, y: level(x, y, 0.004), fine=0.4)
    for turn, r0, r1, sweep, wide, slot in ((0, 0.80, 0.44, 150, 0.075, "brew.light"), (140, 0.82, 0.40, 130, 0.06, "brew.deep"), (232, 0.76, 0.42, 120, 0.05, "brew.light"),
                                            (70, 0.50, 0.16, 170, 0.055, "brew.deep"), (250, 0.36, 0.10, 190, 0.05, "brew.light")):
        line = [(math.cos(a) * r, math.sin(a) * r) for a, r in ((math.radians(turn + sweep * k / 14), lerp(r0, r1, k / 14)) for k in range(15))]
        flat_marks(marks, [stroke(line, wide)], slot, lambda x, y: level(x, y, 0.005), fine=0.2)
    return t


def cauldron_ladle():
    """A wooden ladle that leans on the rim behind on the right; it goes round about the pot's middle when it stirs."""
    t = Thing("cauldron-ladle", SCALE)
    t.tones.tone("wood", "#c98d57", "#8a5648")
    t.metal(GOLD)
    stick, ring = t.piece(), t.piece()
    line = K.curve_points([(0.28, 0.18, LEVEL - 0.25), (0.58, 0.40, LEVEL + 0.18), (1.04, 0.66, LEVEL + 0.64), (1.30, 0.78, LEVEL + 0.88)], 15)
    K.tube(stick, line, [lerp(0.062, 0.046, math.sin(math.pi * i / 14)) for i in range(15)], seg=12, mat="wood")
    K.bead(stick, line[-1], 0.085, "wood", seg=14)
    K.tube(ring, [Vector(line[11]).lerp(Vector(line[12]), u) for u in (0.0, 0.9)], [0.068, 0.068], seg=12, mat=GOLD)
    return t


def cauldron_fire():
    """The flames under the pot: a tongue each, three deep in colour, licking up round the belly."""
    t = Thing("cauldron-fire", SCALE)
    for slot, colour, glow in (("fire.2", "#ff7a32", 0.8), ("fire.1", "#ffb03c", 0.8), ("fire.0", "#fff0a4", 0.7)):
        t.tones.flat(slot, colour, glow=(colour, glow))
    marks = t.marks()
    for x, tall, lean, back in ((-0.92, 0.52, -0.10, -0.62), (-0.56, 0.74, 0.04, -0.98), (-0.18, 0.58, -0.05, -1.10), (0.22, 0.70, 0.06, -1.10), (0.60, 0.60, -0.04, -0.98), (0.95, 0.50, 0.12, -0.60)):
        for k, slot in enumerate(("fire.2", "fire.1", "fire.0")):
            s = 1 - 0.30 * k
            w, h = 0.17 * s, tall * s
            tongue = W.smooth([(-w * 0.55, 0.0), (-w, h * 0.26), (-w * 0.42, h * 0.62), (lean, h, True), (w * 0.62, h * 0.55), (w, h * 0.24), (w * 0.55, 0.0)], per=6, closed=True)
            flat_marks(marks, [tongue], slot, lambda px, z, x=x, back=back, k=k: Vector((x + px, back - 0.012 * k, 0.06 + z)), fine=0.3)
    return t


def cauldron_bubble():
    """A bubble that has come up: a dome on the brew about the origin, its glint toward the light. Half a metre across, for the harness to scale."""
    t = Thing("cauldron-bubble", SCALE)
    brew_tones(t, WATER)
    t.tones.flat("glint", "#ffffff")
    dome, marks = t.piece(sharp=180), t.marks()
    q = 0.25
    K.lathe(dome, [(q, -0.02)] + [(q * math.cos(a), q * math.sin(a)) for a in (math.pi / 2 * k / 10 for k in range(10))] + [(0.0, q)], seg=28, mat="brew.light")
    toward = Vector((-0.45, -0.62, 0.62)).normalized()
    side = toward.cross(Vector((0, 0, 1))).normalized()
    up = side.cross(toward)
    flat_marks(marks, [W.disc(0, 0, 0.052, 14, squash=0.7, turn=0.5)], "glint", lambda x, y: (toward + side * x / q + up * y / q).normalized() * (q + 0.006))
    return t


def cauldron_ripple():
    """The ring that goes out from what falls in or comes up, one metre across."""
    t = Thing("cauldron-ripple", SCALE)
    brew_tones(t, WATER)
    marks = t.marks()
    flat_marks(marks, [W.disc(0, 0, 0.50, 40), W.disc(0, 0, 0.455, 40)], "brew.light", lambda x, y: Vector((x, y, 0.007)), fine=0.3)
    return t


def cauldron_steam():
    """A wisp of steam that curls at its top, a metre high, facing the viewer."""
    t = Thing("cauldron-steam", SCALE)
    brew_tones(t, WATER)
    marks = t.marks()
    line = [(0.0, 0.0), (0.09, 0.16), (0.05, 0.36), (-0.09, 0.54), (-0.09, 0.74), (0.05, 0.86), (0.17, 0.80), (0.16, 0.68), (0.07, 0.68)]
    line = K.curve_points(line, 41)
    widths = [0.012 + 0.052 * math.sin(math.pi * min(1.0, (k / 40) ** 0.8 * 1.02)) ** 0.8 for k in range(41)]
    flat_marks(marks, [K.ribbon_outline(line, widths)], "steam", lambda x, z: Vector((x, 0, z)), fine=0.2)
    return t


def spark():
    """A four-pointed spark a metre across that faces the viewer: over the pot, and off the anvil."""
    t = Thing("spark", SCALE)
    t.tones.flat("spark", "#fff6cf", glow=("#ffd36a", 0.9), airy=True)
    marks = t.marks()
    flat_marks(marks, [star(0, 0, 0.5, 0.16)], "spark", lambda x, z: Vector((x, 0, z)))
    return t


# ------------------------------------------------------------------------------------------------- the anvil

def anvil():
    t = Thing("anvil", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("iron", "#666b7e", "#383a51")
    tone("horn", "#80869a", "#484b63", shine=("#e6ecf8", 0.30, 0.72))
    tone("face", "#c4cbd8", "#7b8198", shine=("#ffffff", 0.30, 0.80))
    tone("hole", "#23222f", "#191824")
    t.metal(GOLD)
    tone("bark", "#8a5a40", "#553642")
    tone("wood", "#dcae78", "#a0705a")
    flat("ring", "#b98058")
    body, face, stump, hoop, brass, marks = t.piece(sharp=40), t.piece(sharp=30), t.piece(sharp=50), t.piece(), t.piece(), t.marks()

    def across(x, half, low, high, round_=0.05):
        """The body's section at x: its half depth, from its underside to its top."""
        b = min(round_, half * 0.6, (high - low) * 0.45)
        return [Vector((x, y, z)) for y, z in ((-half + b, low), (half - b, low), (half, low + b), (half, high - b), (half - b, high), (-half + b, high), (-half, high - b), (-half, low + b))]
    top = 1.62
    # The block with the heel behind it, thinner underneath toward its end.
    K.loft(body, [across(x, h, low, top - 0.07) for x, h, low in ((-0.62, 0.36, 1.10), (0.62, 0.36, 1.10), (1.02, 0.35, 1.26), (1.52, 0.33, 1.36))], mat="iron", cap_start="iron", cap_end="iron")
    # The step before the horn, and the horn: a long round cone, level on top, its underside rising to its tip.
    K.loft(body, [across(x, h, low, 1.46) for x, h, low in ((-0.96, 0.31, 1.06), (-0.60, 0.34, 1.06))], mat="iron", cap_start="iron", cap_end="iron")
    horn, rings = t.piece(sharp=60), []
    for k in range(19):
        u = k / 18
        r = 0.285 * (1 - u) ** 0.52 * (1 - 0.16 * math.sin(math.pi * u)) + 0.004
        centre = Vector((-0.94 - 1.12 * u, 0, 1.43 - r + 0.06 * u ** 2))
        rings.append([centre + Vector((0, math.cos(q) * r, math.sin(q) * r)) for q in (2 * math.pi * i / 28 for i in range(28))])
    K.loft(horn, rings, mat="horn", cap_start="horn", cap_end="horn")
    # The waist, drawn in between the block and the feet it stands on, which spread to four corners.

    def level_ring(w, d, z, power):
        out = []
        for i in range(64):
            q = 2 * math.pi * i / 64
            c, s = math.cos(q), math.sin(q)
            out.append(Vector((math.copysign(abs(c) ** (2 / power), c) * w, math.copysign(abs(s) ** (2 / power), s) * d, z)))
        return out
    waist = t.piece(sharp=32)
    K.loft(waist, [level_ring(1.05, 0.57, 0.36, 9), level_ring(1.05, 0.57, 0.43, 9), level_ring(1.05, 0.57, 0.57, 9), level_ring(1.01, 0.53, 0.61, 9)], mat="iron", cap_start="iron", cap_end="iron")
    sweep = W.smooth([(0.96, 0.61), (0.68, 0.72), (0.52, 0.88), (0.56, 1.02), (0.76, 1.13)], per=5)
    K.loft(waist, [level_ring(w, 0.24 + 0.27 * (w - 0.52) / 0.44 if z < 0.9 else 0.24 + 0.115 * (w - 0.52) / 0.24, z, 5) for w, z in sweep], mat="iron", cap_start="iron", cap_end="iron")
    # The steel face on top, ground bright, with its two holes.
    K.loft(face, [across(x, h, top - 0.09, top, 0.028) for x, h in ((-0.64, 0.375), (1.02, 0.365), (1.55, 0.345))], mat="face", cap_start="face", cap_end="face")
    flat_marks(marks, [[(1.10, -0.10), (1.27, -0.10), (1.27, 0.07), (1.10, 0.07)]], "hole", lambda x, y: Vector((x, y, top + 0.004)))
    flat_marks(marks, [W.disc(1.40, 0.02, 0.05, 14)], "hole", lambda x, y: Vector((x, y, top + 0.004)))
    # The smith's mark on its side: a flame in a ring.
    K.torus(brass, 0.185, 0.030, GOLD, seg=36, around=8, matrix=Matrix.Translation((0.05, -0.372, 1.335)) @ Matrix.Rotation(math.radians(90), 4, "X"))
    flame = W.smooth([(0.0, -0.115), (-0.078, -0.055), (-0.058, 0.03), (-0.012, 0.125, True), (0.012, 0.045), (0.050, 0.075, True), (0.080, -0.035)], per=6, closed=True)
    flat_marks(marks, [flame], GOLD, lambda x, z: Vector((0.05 + x, -0.367, 1.33 + z)))
    # The block of oak it stands on, bound with iron, its rings on top.
    K.lathe(stump, [(0.0, -0.32), (1.30, -0.32), (1.32, -0.26), (1.28, 0.10), (1.30, 0.34), (1.27, 0.40)], seg=40, mat="bark")
    K.lathe(stump, [(1.27, 0.40), (1.20, 0.405), (0.0, 0.405)], seg=40, mat="wood")
    K.lathe(hoop, [(1.29, 0.10), (1.335, 0.105), (1.34, 0.245), (1.30, 0.25)], seg=48, mat="iron")
    for r in (1.10, 0.95, 0.78):
        flat_marks(marks, [W.disc(0, 0, r, 48), W.disc(0, 0, r - 0.022, 48)], "ring", lambda x, y: Vector((x, y, 0.410)), fine=0.5)
    for k in range(7):
        a = math.radians(-160 + 23 * k)
        line = [(a + 0.012 * math.sin(k + i), -0.30 + 0.09 * i) for i in range(5)]
        flat_marks(marks, [stroke([(q * 1.3, z) for q, z in line], 0.022)], "ring", lambda x, z: Vector((math.cos(x / 1.3) * 1.318, math.sin(x / 1.3) * 1.318, z)), fine=0.2)
    for k in range(5):
        a = math.radians(-150 + 30 * k)
        K.bead(hoop, (1.335 * math.cos(a), 1.335 * math.sin(a), 0.175), 0.040, "face", seg=8)
    return t


def anvil_hammer():
    """The smith's hammer about the middle of its face: its head above, its handle toward the viewer's right."""
    t = Thing("anvil-hammer", SCALE)
    t.tones.tone("iron", "#7d8295", "#44465e", shine=("#e2e8f6", 0.32, 0.80))
    t.tones.tone("face", "#c4cbd8", "#7b8198", shine=("#ffffff", 0.30, 0.80))
    t.tones.tone("wood", "#c98d57", "#8a5648")
    t.metal(GOLD)
    head, handle = t.piece(sharp=30), t.piece()

    def square(w, z, c=0.3):
        return [Vector((x * w, y * w, z)) for x, y in K.rounded([(-1, -1), (1, -1), (1, 1), (-1, 1)], c, 2)]
    K.loft(head, [square(w, z) for w, z in ((0.15, 0.0), (0.17, 0.03), (0.17, 0.09))], mat="face", cap_start="face", cap_end="face")
    K.loft(head, [square(w, z) for w, z in ((0.15, 0.09), (0.145, 0.16), (0.185, 0.21), (0.185, 0.39), (0.14, 0.46), (0.12, 0.60), (0.05, 0.66))], mat="iron", cap_start="iron", cap_end="iron")
    K.tube(handle, K.curve_points([(-0.24, 0, 0.30), (0.4, 0, 0.30), (1.0, -0.02, 0.27), (1.55, -0.03, 0.30)], 15), [0.062, 0.062, 0.066, 0.066, 0.062, 0.058, 0.056, 0.056, 0.058, 0.062, 0.068, 0.074, 0.076, 0.072, 0.060], seg=12, mat="wood")
    K.tube(handle, [(0.19, 0, 0.30), (0.27, 0, 0.30)], [0.085, 0.085], seg=12, mat=GOLD)
    return t


def armour_stand():
    """The low round of oak that armour stands on beside the anvil, bound with iron as the anvil's block is, about the middle of its top."""
    t = Thing("armour-stand", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("iron", "#666b7e", "#383a51")
    tone("bark", "#8a5a40", "#553642")
    tone("wood", "#dcae78", "#a0705a")
    flat("ring", "#b98058")
    base, hoop, marks = t.piece(sharp=50), t.piece(), t.marks()
    K.lathe(base, [(0.0, -0.34), (0.80, -0.34), (0.82, -0.30), (0.80, -0.14), (0.70, -0.12), (0.69, -0.04), (0.67, 0.0)], seg=40, mat="bark")
    K.lathe(base, [(0.67, 0.0), (0.64, 0.004), (0.0, 0.004)], seg=40, mat="wood")
    K.lathe(hoop, [(0.80, -0.28), (0.835, -0.275), (0.835, -0.185), (0.80, -0.18)], seg=48, mat="iron")
    for r in (0.56, 0.40):
        flat_marks(marks, [W.disc(0, 0, r, 40), W.disc(0, 0, r - 0.018, 40)], "ring", lambda x, y: Vector((x, y, 0.009)), fine=0.5)
    return t


def tailor_table():
    """A tailor's table for the anvil's place at the Tailor's: a length of cloth laid out over its edge, a bolt, shears, thread and pins."""
    t = Thing("tailor-table", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("wood", "#c98d57", "#8a5648")
    tone("wood.dark", "#8a5a40", "#553642")
    tone("cloth", "#3f7f9a", "#2a4f74")
    tone("hem", "#f0c75e", "#b98237")
    tone("bolt", "#b8455a", "#702c4c")
    tone("inside", "#8c3048", "#5a2440")
    tone("steel", "#c4cbd8", "#7b8198", shine=("#ffffff", 0.30, 0.80))
    tone("thread.0", "#f1e6c8", "#b7a49a")
    tone("thread.1", "#5fae7c", "#38706c")
    tone("pins", "#d8503c", "#8a303c")
    tone("leaf", "#4f9a5a", "#2f6350")
    t.metal(GOLD)
    flat("grain", "#a56c48")
    table, cloth, bolt, shears, small, marks = t.piece(sharp=35), t.piece(sharp=60), t.piece(sharp=50), t.piece(sharp=30), t.piece(), t.marks()
    top = 1.20
    box(table, (4.0, 2.1, 0.15), "wood", Matrix.Translation((0, 0, top - 0.075)), 0.04)
    box(table, (3.6, 1.7, 0.26), "wood.dark", Matrix.Translation((0, 0, top - 0.28)), 0.02)
    for x in (-1.68, 1.68):
        for y in (-0.78, 0.78):
            K.lathe(table, [(0.0, -0.5), (0.13, -0.5), (0.13, -0.2), (0.17, -0.12), (0.10, 0.0), (0.15, 0.34), (0.11, 0.60), (0.17, 0.72), (0.17, 1.0), (0.0, 1.0)], seg=20, mat="wood.dark", axis_matrix=Matrix.Translation((x, y, 0)))
    for y, x0, x1 in ((-0.80, 1.1, 1.8), (-0.55, 1.2, 1.7), (-0.86, -1.8, -1.35)):
        flat_marks(marks, [stroke([(x0, y), ((x0 + x1) / 2, y + 0.03), (x1, y)], 0.018)], "grain", lambda x, y: Vector((x, y, top + 0.004)))
    # The cloth: flat on the table, over its front edge in soft folds, a golden hem along its end.
    rows = []
    for k in range(25):
        u = k / 24
        flat_part = min(u / 0.55, 1.0)
        over = max(0.0, (u - 0.55) / 0.45)
        y = lerp(0.72, -1.07, flat_part) - 0.07 * math.sin(min(over * 6, math.pi / 2))
        z = top + 0.02 - 0.92 * over ** 1.15
        rows.append([Vector((lerp(-1.10, 0.55, i / 40) + 0.05 * over * math.sin(i * 0.4), y - 0.075 * over ** 0.6 * (0.5 + 0.5 * math.cos(i * 0.62)), z + (0.012 * math.sin(i * 0.31 + 1) if over == 0 else 0) + 0.03 * over * math.cos(i * 0.31))) for i in range(41)])
    ids = [cloth.add(r) for r in rows]
    for k in range(24):
        for i in range(40):
            cloth.face((ids[k][i], ids[k + 1][i], ids[k + 1][i + 1], ids[k][i + 1]), "hem" if k >= 21 else "cloth")
    # Where it will be cut: chalk.
    flat("chalk", "#dcecf0")
    for a, b in (((-0.92, 0.52), (0.34, 0.30)), ((0.34, 0.30), (0.20, -0.80)),):
        for q in range(7):
            p0, p1 = [(lerp(a[0], b[0], v), lerp(a[1], b[1], v)) for v in (q / 7, (q + 0.6) / 7)]
            flat_marks(marks, [stroke([p0, ((p0[0] + p1[0]) / 2, (p0[1] + p1[1]) / 2), p1], 0.017)], "chalk", lambda x, y: Vector((x, y, top + 0.042)))
    # The bolt it comes from, and another across it.
    for y, z, r, slot, turn in ((0.74, 0.27, 0.25, "cloth", 0), (0.40, 0.24, 0.22, "bolt", 12)):
        m = Matrix.Translation((-0.35 if slot == "cloth" else 1.0, y, top + z)) @ Matrix.Rotation(math.radians(turn), 4, "Z") @ Matrix.Rotation(math.radians(90), 4, "Y")
        long = 0.95 if slot == "cloth" else 0.72
        K.lathe(bolt, [(r * 0.4, -long), (r, -long), (r, long), (r * 0.4, long)], seg=28, mat=slot, axis_matrix=m)
        K.lathe(bolt, [(0.0, -long - 0.10), (0.075, -long - 0.10), (0.075, long + 0.10), (0.0, long + 0.10)], seg=14, mat="wood", axis_matrix=m)
    # The shears, open.
    for side in (-1, 1):
        m = Matrix.Translation((1.04, -0.42, top + 0.05 + 0.02 * side)) @ Matrix.Rotation(math.radians(148 + 13 * side), 4, "Z")
        blade = W.smooth([(0.0, -0.06, True), (0.35, -0.06), (0.80, 0.0, True), (0.35, 0.055), (0.0, 0.06, True)], per=5, closed=True)
        near = shears.add([m @ Vector((x, y * (1 if side > 0 else -1), 0.018)) for x, y in blade])
        far = shears.add([m @ Vector((x, y * (1 if side > 0 else -1), -0.018)) for x, y in blade])
        shears.cap(near, "steel")
        shears.cap(list(reversed(far)), "steel")
        shears.bridge(near, far, "steel")
        W.hoop(small, [m @ Vector((-0.40 + 0.19 * math.cos(2 * math.pi * k / 24), -0.12 * side * (-1) + 0.115 * math.sin(2 * math.pi * k / 24), 0)) for k in range(24)], 0.036, GOLD, up=(0, 0, 1))
        K.tube(small, [m @ Vector((0.02, 0, 0)), m @ Vector((-0.22, 0.05 * side, 0))], 0.040, seg=8, mat=GOLD)
    K.bead(small, (1.04, -0.42, top + 0.10), 0.045, GOLD, seg=10)
    # Two reels of thread and a pincushion.
    for x, y, slot in ((1.62, -0.10, "thread.0"), (1.40, 0.02, "thread.1")):
        m = Matrix.Translation((x, y, top))
        K.lathe(small, [(0.0, 0.0), (0.13, 0.0), (0.13, 0.05), (0.07, 0.07), (0.07, 0.30), (0.13, 0.32), (0.13, 0.37), (0.0, 0.37)], seg=20, mat="wood", axis_matrix=m)
        K.lathe(small, [(0.07, 0.07), (0.118, 0.085), (0.118, 0.285), (0.07, 0.30)], seg=20, mat=slot, axis_matrix=m)
    m = Matrix.Translation((-1.52, -0.32, top))
    K.lathe(small, W.smooth([(0.0, 0.0), (0.16, 0.01), (0.25, 0.12), (0.18, 0.26), (0.0, 0.25)], per=5), seg=24, mat="pins", axis_matrix=m)
    K.lathe(small, [(0.0, 0.265), (0.10, 0.262), (0.0, 0.31)], seg=5, mat="leaf", axis_matrix=m)
    for x, y, a in ((-0.10, -0.08, -18), (0.09, -0.10, 14), (0.02, -0.17, 4)):
        foot = m @ Vector((x, y, 0.20))
        head = foot + Vector((math.sin(math.radians(a)) * 0.24, -0.06, 0.22))
        K.tube(small, [foot, head], 0.012, seg=6, mat="steel")
        K.bead(small, tuple(head), 0.036, GOLD, seg=8)
    return t


MAKERS = {"cauldron": cauldron, "cauldron-brew": cauldron_brew, "cauldron-ladle": cauldron_ladle, "cauldron-fire": cauldron_fire, "cauldron-bubble": cauldron_bubble,
          "cauldron-ripple": cauldron_ripple, "cauldron-steam": cauldron_steam, "spark": spark, "anvil": anvil, "anvil-hammer": anvil_hammer, "armour-stand": armour_stand, "tailor-table": tailor_table}
# How the cauldron, the anvil and the table stand in their windows; what moves in them is put there by the game.
POSES = {"cauldron": {"yaw": 0, "pitch": 27}, "anvil": {"yaw": -18, "pitch": 34}, "tailor-table": {"yaw": -14, "pitch": 34}}
