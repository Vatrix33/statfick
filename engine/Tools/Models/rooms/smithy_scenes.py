# The Blacksmith's scenes by day and by night (GM6-164; the dusk's people are smithy_people.py's, which nobody touches for these). By day the
# smith hammers a glowing tyre onto a farmer's cart wheel, which stands on the anvil and is held up by its spokes; at the door his apprentice
# has his bread, and the dog sits up on a block and begs. By night he sharpens a sword alone, and the boy sleeps on the wood pile.
#
# What is done must be seen between the window's title and its lists (y 150 to 328 of the picture): so the wheel stands on the anvil and not on
# the floor, the dog on a block, the boy on a pile as high as a table.
import math

from mathutils import Matrix, Vector

import animals
import body
import hair
import kit
import people
import smithy
import stage
import things
import wares
from kit import Curve1, Shape, X, Y, Z, block, ellipsoid, kit2, lathe, oval, place, smoothstep, spline_path, sweep, timber, tube
from people import SLEEVE, Person, Pose, Stand, body_folds
from smithy_people import apprentice_dressed, dog, dog_tones, smith_dressed
from tones import M, add

# -- by day ------------------------------------------------------------------------------------------------------------------------------
RADIUS = 0.46                                                     # the wheel's, without its tyre
HUB = Vector((-0.17, 8.45, 0.842 + RADIUS + 0.018))               # it stands on the anvil's face
TURN = 9.0                                                        # how far it is turned from the picture's plane
BLOW = HUB + Vector((0.27, -0.06, 0.41))                          # where the hammer has just struck
SPOKES = 10


def in_wheel(angle, r, before=0.0):
    """A place of the wheel: `r` from its hub at `angle` degrees from the right over the top; `before`: toward the eye."""
    a = math.radians(angle)
    return HUB + Matrix.Rotation(math.radians(TURN), 3, "Z") @ Vector((r * math.cos(a), -before, r * math.sin(a)))


def wheel(room):
    """The wheel without iron, and its tyre round it, still glowing: on at the foot, not yet at the top."""
    s = things.wheel(RADIUS, SPOKES, 3)
    first = s.marks[-1][0]                                        # the iron it has in the other picture is its last part
    s.marks.pop()
    s.f, s.m = s.f[:first], s.m[:first]
    base = Matrix.Translation(HUB) @ Matrix.Rotation(math.radians(TURN), 4, "Z")
    room.put(s, base)
    hot = [add("tyre-side", "#ffbe58", "#ffbe58", glow=1.0), add("tyre-face", "#ff7e2c", "#ff7e2c", glow=1.0)]
    s = Shape("tyre", 1)
    r0, r1, half, count = RADIUS + 0.004, RADIUS + 0.021, 0.036, 96
    s.part(0.0, smooth=True)
    rows = [s.add([(r * math.cos(2 * math.pi * k / count), y, r * math.sin(2 * math.pi * k / count)) for k in range(count)])
        for r, y in ((r0, -half), (r1, -half), (r1, half), (r0, half))]
    for (a, b), mat in zip(zip(rows, rows[1:] + rows[:1]), (hot[0], hot[1], hot[0], hot[1])):
        s.bridge(a, b, mat)
    off = Matrix.Translation(Vector((0, -0.010, -RADIUS))) @ Matrix.Rotation(math.radians(5.0), 4, "X") @ Matrix.Translation(Vector((0, 0, RADIUS)))
    room.put(s, base @ off, shadow=False)


def smith_by_day(room):
    """Leaning to the wheel, tongs at the ring, the hammer drawn back for the next blow."""
    p = smith_dressed()
    stand = Stand((0.86, 8.74, 0), -56)
    grab = in_wheel(4, RADIUS + 0.012, 0.03)
    left, right = Vector((0.60, 8.36, 1.245)), Vector((1.06, 8.86, 1.835))
    up = Vector((0.36, 0.10, 0.93))                               # the hammer's handle
    reach = (grab - left).normalized()
    pose = Pose(hips=(0.0, 0.01, -0.050), hip=(5, -6, 0), trunk=(10, -6, -3), chest=(4, -4, -4), head=(5, 24, 2),
        **{"collar.R": (16, -8), "collar.L": (0, 14),
           "hand.L": stand.grip("L", left, reach, (-0.35, -0.55, -0.75), (0.45, -0.35, -0.85)),
           "hand.R": stand.grip("R", right, up, (-0.55, -0.55, 0.25), (0.75, 0.45, -0.50)),
           "foot.L": ((0.17, -0.19, 0.108), (0.35, -1, 0), 16), "foot.R": ((-0.16, 0.19, 0.108), (-0.45, -1, 0), -34)})
    p.grasp(pose, L=stand.at(left), R=stand.at(right))
    bones = p.put(room, pose, stand.matrix, "smith")
    held = stand.matrix @ p.held(bones, "R")
    room.put(things.hammer(0.43, (0.165, 0.060, 0.064)), held @ place(z=-0.09))
    grip = (stand.matrix @ p.held(bones, "L")).translation
    tongs = Shape("held-tongs", 1)
    way = grab - grip
    side = Vector((0, 1, 0)).cross(way.normalized()).normalized()
    for k in (1, -1):
        tube(tongs, [grip - way * 0.45 + side * (0.020 * k), grip + side * (0.011 * k), grip + way * 0.55 + side * (0.006 * k),
            grip + way * 0.68 - side * (0.008 * k), grip + way * 0.86 - side * (0.024 * k), grip + way * 1.04 - side * (0.012 * k)], 0.0085, 8,
            M["iron"], 20)
    room.put(tongs)


def farmer(room):
    """The wheel's farmer: straw hat, moustache, a blue shirt with the sleeves rolled, braces; he holds the wheel up by two of its spokes."""
    p = Person("man", "average", ("#e9b18a", "#b9745a", "#d08f76"), "wheel-farmer", 0.985)
    shirt, shirt_ = p.cloth("drover-shirt", "#6f94bd", "#40557f")
    trousers = add("drover-trousers", "#8a7350", "#51433f", figure=1.0)
    strap = add("drover-braces", "#6b4433", "#3d292b", figure=1.0)
    boot = add("drover-boots", "#5e3f31", "#352326", figure=1.0)
    red, red_ = p.cloth("drover-neckerchief", "#c9503f", "#7e2c36")
    sandy = add("drover-hair", "#a9713f", "#66402f", figure=1.0)
    straw = [add("drover-straw", "#ecc874", "#a87a45", figure=1.0), add("drover-band", "#7d4a35", "#472b2d", figure=1.0),
        add("drover-plait", "#dcb562", "#94683c", figure=1.0)]
    p.arms()
    p.creases(p.trunk(shirt, 0.96, 1.356, 0.012, 34), 72, body_folds(0.16, 1.0, 0.011), shirt_)
    sleeve = p.along_arm(shirt, 0.0, 0.52, 0.015, lambda t: 0.013 * math.sin(math.pi * t), closed=True, crumple=0.007)
    p.creases(sleeve, sleeve.round, SLEEVE[:2] + SLEEVE[3:], shirt_, both=True)
    p.along_arm(shirt, 0.48, 0.565, 0.022, lambda t: 0.005 * math.sin(math.pi * t))
    p.trousers(trousers, 0.12, 0.018, lambda t: 0.005 * math.sin(8 * t))
    p.boots(boot, strap, 0.30)
    p.trunk(strap, 0.985, 1.018, 0.024, 4, "belt")
    people.braces(p, strap)
    people.neckerchief(p, red, red_)
    people.cropped(p, sandy)
    p.add(hair.moustache(1.25, 0.002), sandy, "head")
    hat = people.straw_hat(0.225, 0.095, 0.022)
    study = people.study("man_head")
    crown = study.CH + study.HH * study.K
    tip = Matrix.Rotation(math.radians(-19), 3, "X") @ Matrix.Rotation(math.radians(-4), 3, "Y")
    hat.v = [tuple(tip @ (Vector(v) * 1.08) + Vector((0, 0.016, crown - 0.070))) for v in hat.v]
    p.add(hat, straw, "head")
    stand = Stand((-0.90, 8.76, 0), 54)
    high, low = in_wheel(162, 0.285), in_wheel(198, 0.300)
    out_high, out_low = in_wheel(162, 1.0) - HUB, in_wheel(198, 1.0) - HUB
    pose = Pose(hips=(0.0, 0.0, -0.030), hip=(5, 0, 0), trunk=(10, 3, 2), chest=(5, 4, 0), head=(3, -8, 5),
        **{"collar.L": (8, 20), "collar.R": (0, 20),
           "hand.L": stand.grip("L", high, out_high, (0.45, -0.60, 0.65), (0.30, 0.40, -0.85)),
           "hand.R": stand.grip("R", low, -out_low, (0.70, -0.55, -0.30), (-0.45, 0.10, -0.88)),
           "foot.L": ((0.14, -0.20, 0.100), (0.3, -1, 0), 14), "foot.R": ((-0.13, 0.14, 0.100), (-0.4, -1, 0), -24)})
    p.grasp(pose, L=stand.at(high), R=stand.at(low))
    bones = p.put(room, pose, stand.matrix, "farmer")
    for side, want in (("L", high), ("R", low)):
        miss = ((stand.matrix @ p.held(bones, side)).translation - want).length
        print(f"checked the farmer's {side} hand misses its spoke by {miss * 1000:.0f} mm")


DOG_AT = Vector((2.24, 9.25, 0.0))
BLOCK = 0.46                                                      # what the dog sits on
SAUSAGE = Vector((1.74, 9.12, 1.525))


def boy_by_day(room):
    """The apprentice at the door with his bread: a sausage held up, just out of the dog's reach."""
    p = apprentice_dressed()
    stand = Stand((1.40, 9.36, 0), 60)
    left, right = SAUSAGE, Vector((1.52, 9.02, 1.045))
    pose = Pose(hips=(0.0, 0.0, -0.012), hip=(0, 0, 0), trunk=(-3, 4, 0), chest=(-2, 4, 1), head=(9, 0, 5),
        **{"collar.L": (22, 14), "collar.R": (12, 8),
           "hand.L": stand.grip("L", left, (0.05, -0.25, 0.97), (0.90, -0.25, 0.10), (0.25, 0.35, -0.90)),
           "hand.R": stand.grip("R", right, (0.15, -0.35, 0.93), (0.75, 0.45, 0.15), (-0.55, -0.55, -0.62)),
           "foot.L": ((0.12, -0.11, 0.09), (0.3, -1, 0), 14), "foot.R": ((-0.12, 0.11, 0.09), (-0.4, -1, 0), -24)})
    p.grasp(pose, L=stand.at(left), R=stand.at(right))
    bones = p.put(room, pose, stand.matrix, "apprentice")
    at = (stand.matrix @ p.held(bones, "L")).translation
    meat, light = add("sausage", "#b4573d", "#6d2f31"), add("sausage-shine", "#d8876a", "#8a4a45")
    s = Shape("sausage", 1)
    path = [at + Vector((0.002, 0, 0.045)), at + Vector((0.004, 0.0, -0.030)), at + Vector((0.018, 0.0, -0.100)), at + Vector((0.044, 0.0, -0.160))]
    girth = Curve1([(0, 0.004), (0.06, 0.0165), (0.5, 0.0185), (0.94, 0.0165), (1, 0.004)])
    tube(s, path, lambda t: girth(t), 14, meat, 26, tint=0.0)
    tube(s, [path[0], path[0] + Vector((0.004, 0, 0.022))], 0.003, 6, M.rope, 3)
    animals.stroke(s, at + Vector((0.004, -0.0185, -0.045)), (0.22, 0, -1), (0, -1, 0), 0.070, 0.0040, light)
    room.put(s)
    at = (stand.matrix @ p.held(bones, "R")).translation
    crust, crumb = add("crust", "#c98a4a", "#7f5138"), add("crumb", "#f3dcae", "#b09379")
    s = Shape("bread", 1)
    s.part(0.0, smooth=True)
    way = Vector((0.42, -0.10, 0.90)).normalized()
    heart, broad, deep = at + way * 0.045 + Vector((0.006, -0.012, 0)), Vector((0.036, 0, -0.017)), Vector((0.004, 0.032, 0.002))
    ellipsoid(s, heart, way * 0.092, broad, deep, crust, 24, 14)
    for k in (-0.045, -0.008, 0.029):                             # scored across; its end is bitten off
        animals.stroke(s, heart + way * k + Vector((0.006, -0.0325, 0.004)), (0.9, 0, 0.25), (0, -1, 0), 0.034, 0.0050, crumb)
    s.part(0.0, smooth=True)
    ellipsoid(s, heart + way * 0.078 + Vector((0.004, -0.006, 0)), way * 0.022, broad * 0.72, deep * 0.80, crumb, 16, 8)
    room.put(s)


def begging():
    """The hound sitting up on its haunches, forepaws hanging, its nose lifted toward -x. Its seat on z = 0."""
    coat, pale, dark = dog_tones()
    deep, soft = add("dog-stroke", "#97683f", "#563530"), add("dog-shine", "#cf9a66", "#82543f")
    iris, light = add("hound-iris", "#6b4426", "#3f2a24"), add("ware-glint", "#ffffff", "#dfeef2")
    s = Shape("dog", 2)
    path, share = spline_path([Vector(q) for q in ((0.115, 0, 0.055), (0.120, 0, 0.140), (0.085, 0, 0.300), (0.030, 0, 0.455), (-0.005, 0, 0.560),
        (-0.022, 0, 0.660))], 36)
    girth = Curve1([(0, 0.070), (0.14, 0.120), (0.36, 0.112), (0.60, 0.120), (0.76, 0.104), (0.90, 0.076), (1, 0.066)])
    s.part(0.0, smooth=True)
    sweep(s, path, Y, lambda i: oval(girth(share[i]) * 0.96, girth(share[i]), 28), mat=coat)
    s.part(0.0, smooth=True, line=False)                                  # the pale breast, from the throat down
    ellipsoid(s, (-0.046, -0.004, 0.490), X * 0.076, Y * 0.070, Vector((-0.030, 0, 0.170)), pale, 26, 18)
    # The tail out behind him, up at its end.
    tube(s, [(0.200, 0.02, 0.060), (0.290, 0.03, 0.045), (0.385, 0.02, 0.100), (0.415, 0.0, 0.215), (0.385, -0.01, 0.300)],
        lambda t: 0.031 * (1 - 0.60 * t) + 0.003, 14, coat, 28, tint=0.0)
    for y in (0.085, -0.085):                                             # haunches, hind feet
        s.part(0.0, smooth=True)
        ellipsoid(s, (0.055, y, 0.115), Vector((0.125, 0, 0.030)), Y * 0.062, Vector((-0.028, 0, 0.100)), coat, 26, 14)
        foot = [(0.020, y * 1.22, 0.050), (-0.080, y * 1.28, 0.034), (-0.190, y * 1.28, 0.030)]
        size = Curve1([(0, 0.036), (0.45, 0.028), (0.80, 0.032), (0.93, 0.028), (1, 0.008)])
        tube(s, foot, lambda t, size=size: size(t), 16, pale, 24, tint=0.0)
        for aside in (-0.011, 0.011):
            tube(s, [Vector((-0.196, y * 1.28 + aside, 0.040)), Vector((-0.166, y * 1.28 + aside, 0.056))], 0.0024, 6, dark, 5, tint=-0.2)
    for y, lift in ((0.070, 0.016), (-0.074, 0.0)):                       # forelegs, brown to the wrist, the pale paws hanging
        leg = [Vector((0.050, y * 0.45, 0.560)), Vector((-0.050, y * 1.00, 0.462)), Vector((-0.128, y * 1.08, 0.415 + lift)),
            Vector((-0.196, y * 1.02, 0.456 + lift)), Vector((-0.236, y * 0.98, 0.456 + lift))]
        size = Curve1([(0, 0.050), (0.30, 0.048), (0.55, 0.033), (0.80, 0.0265), (1, 0.0255)])
        tube(s, leg, lambda t, size=size: size(t), 18, coat, 34, tint=0.0)
        size = Curve1([(0, 0.0262), (0.35, 0.0285), (0.70, 0.0325), (0.92, 0.026), (1, 0.006)])
        paw = [Vector((-0.214, y * 1.00, 0.461 + lift)), Vector((-0.248, y * 0.98, 0.450 + lift)), Vector((-0.268, y * 0.97, 0.422 + lift)),
            Vector((-0.276, y * 0.96, 0.380 + lift))]
        tube(s, paw, lambda t, size=size: size(t), 16, pale, 22, tint=0.0)
        for aside in (-0.010, 0.010):
            a = paw[3] + Vector((-0.022, aside, 0.004))
            tube(s, [a, a + Vector((0.004, 0, 0.030))], 0.0024, 6, dark, 5, tint=-0.2)
    for x, z, long_, up in ((0.035, 0.400, 0.075, 1), (0.060, 0.330, 0.080, 1), (0.020, 0.300, 0.075, 0), (0.105, 0.245, 0.065, 1)):
        for k in range(3):                                                # the coat's strokes, in threes
            i = min(range(36), key=lambda n: abs(path[n].z - z))
            q = Vector((x + 0.020 * k, 0, z - 0.012 * k))
            q.y = -math.sqrt(max(0.0, girth(share[i]) ** 2 - (q.x - path[i].x) ** 2)) * 0.99
            n = Vector((q.x - path[i].x, q.y, 0)).normalized()
            animals.stroke(s, q + n * 0.004, (0.25, 0, -1), n, long_ * (1 - 0.15 * k), 0.0050, soft if up else deep)
    # The head, made looking along -x, then lifted.
    h = Shape("dog-head", 2)
    h.part(0.0, smooth=True)
    ellipsoid(h, (0, 0, 0), X * 0.088, Y * 0.078, Z * 0.076, coat, 28, 16)
    line, along = spline_path([Vector(q) for q in ((-0.020, 0, -0.014), (-0.085, 0, -0.026), (-0.150, 0, -0.034), (-0.182, 0, -0.034))], 20)
    snout = Curve1([(0, 0.064), (0.35, 0.050), (0.75, 0.040), (0.94, 0.033), (1, 0.016)])
    h.part(0.0, smooth=True)
    sweep(h, line, Z, lambda i: oval(snout(along[i]) * 0.90, snout(along[i]) * 0.86, 20), mat=pale)
    h.part(0.0, smooth=True)
    ellipsoid(h, (-0.184, 0, -0.018), X * 0.017, Y * 0.019, Z * 0.014, dark, 14, 8)
    for side in (-1, 1):
        tube(h, [(-0.172, side * 0.012, -0.050), (-0.135, side * 0.029, -0.058), (-0.090, side * 0.040, -0.050)], 0.0024, 6, dark, 10, tint=0.0)
        animals.eye(h, (-0.0700, side * 0.0385, 0.020), 0.0155, (-0.78, side * 0.62, 0.14), iris, dark, light)
        h.part(0.0, smooth=True, line=False)                              # a pale brow over each eye: the look that gets the sausage
        ellipsoid(h, (-0.064, side * 0.036, 0.048), X * 0.015, Y * 0.014, Z * 0.0085, soft, 12, 7)
        h.part(0.0, smooth=True)
        ear, t = spline_path([Vector((0.006, side * 0.052, 0.050)), Vector((0.024, side * 0.084, 0.036)), Vector((0.044, side * 0.096, -0.024)),
            Vector((0.050, side * 0.088, -0.082))], 16)
        wide = Curve1([(0, 0.022), (0.45, 0.044), (0.8, 0.042), (1, 0.014)])
        sweep(h, ear, Vector((0.2, side, 0.1)), lambda i: oval(0.010, wide(t[i]), 14), mat=dark)
    s.take(h, Matrix.Translation((-0.040, 0, 0.738)) @ Matrix.Rotation(math.radians(24), 4, "Y"))
    return s


def dog_by_day(room):
    room.put(things.stump(0.245, BLOCK, 4), place(DOG_AT.x + 0.02, DOG_AT.y, 0, turn=40))
    room.put(begging(), place(DOG_AT.x, DOG_AT.y, BLOCK, turn=10, size=1.10))


def hang_rope(room, rope):
    """The bellows' rope with nobody at it."""
    s = Shape("bellows-rope", 1)
    tube(s, [rope, rope + Vector((0.004, 0, -0.45)), rope + Vector((-0.004, 0, -0.90)), rope + Vector((0.003, 0, -1.16))], 0.0105, 8, M.rope, 30)
    ellipsoid(s, rope + Vector((0.003, 0, -1.10)), X * 0.021, Y * 0.021, Z * 0.024, M.rope, 12, 8)
    room.put(s)


def day(room, rope):
    wheel(room)
    smith_by_day(room)
    farmer(room)
    boy_by_day(room)
    dog_by_day(room)
    hang_rope(room, rope)


# -- by night ----------------------------------------------------------------------------------------------------------------------------
STONE = Vector((0.66, 8.30, 0.715))                               # the grindstone's axle
ROUND = 0.300                                                     # its radius
EDGE = STONE + Vector((-0.045, 0.0, ROUND - 0.004))               # where the blade lies on it
PILE = (-1.80, -0.42, 7.80)                                       # the wood pile: from, to, its front


def grindstone(room):
    """A grindstone in its trestle, a treadle under it, its foot wet."""
    grey, dark = add("grindstone", "#b9ab98", "#6f6467", kind="stone", mark="#a6978a", mark_shade="#615659"), M["iron-dark"]
    s = Shape("grindstone", 1)
    turn = Matrix.Translation(STONE) @ Matrix.Rotation(math.radians(-90), 4, "X")
    lathe(s, [(0.0, -0.046), (0.075, -0.046), (0.080, -0.040), (ROUND - 0.014, -0.040), (ROUND, -0.030), (ROUND, 0.030), (ROUND - 0.014, 0.040),
        (0.080, 0.040), (0.0, 0.046)], turn, 48, grey, tint=0.0)
    s.part(0.0, smooth=True, line=False)
    tube(s, [STONE - Y * 0.17, STONE + Y * 0.17], 0.017, 10, dark, 2)
    block(s, STONE - Y * 0.052, (0.085, 0.014, 0.085), Matrix.Rotation(math.radians(20), 3, "Y"), dark, bevel=0.004, tint=0.0)
    room.put(s)
    s = Shape("grindstone-trestle", 1)
    x, y, z = STONE
    for k in (-1, 1):
        timber(s, (x - 0.40, y + 0.115 * k, z - 0.030), (x + 0.42, y + 0.115 * k, z - 0.030), 0.055, 0.075, mat=M.wood, bevel=0.008, vary=0.05)
        for q in (-1, 1):
            timber(s, (x + 0.24 * q, y + 0.125 * k, z - 0.05), (x + 0.39 * q, y + 0.20 * k, 0.0), 0.055, 0.060, up=Y, mat=M.wood, bevel=0.008)
        timber(s, (x - 0.32, y + 0.165 * k, 0.24), (x + 0.32, y + 0.165 * k, 0.24), 0.035, 0.055, mat=M.wood, bevel=0.006)
    timber(s, (x - 0.30, y - 0.02, 0.075), (x + 0.46, y - 0.02, 0.150), 0.100, 0.024, mat=M.wood, bevel=0.005)           # the treadle, its rod
    tube(s, [(x - 0.22, y - 0.075, 0.10), (x - 0.06, y - 0.075, z - 0.075)], 0.008, 8, dark, 3)
    for q in (-1, 1):                                                                                                    # the water's trough
        timber(s, (x - 0.24, y + 0.065 * q, z - 0.255), (x + 0.24, y + 0.065 * q, z - 0.255), 0.016, 0.130, mat=M.beam, bevel=0.004, vary=0.0)
    room.put(s)


def smith_by_night(room):
    """Alone at the grindstone, bent over the blade he draws across it, the treadle under his foot."""
    p = smith_dressed("smith-late")
    stand = Stand((1.30, 8.46, 0), -72)
    along = Vector((-0.985, -0.02, -0.17)).normalized()           # from the hilt to the point
    flat = EDGE + Vector((0, 0, 0.024))
    guard = flat - along * 0.40
    grip, press = guard - along * 0.075, flat - along * 0.215 + Vector((0, 0, 0.012))
    left = stand.open(press + Vector((0.060, -0.070, 0.052)), (-0.80, 0.42, -0.42), (-0.15, 0.62, -0.77), (0.35, -0.75, -0.60))
    pose = Pose(hips=(0.0, 0.03, -0.050), hip=(9, 4, 0), trunk=(20, 2, 0), chest=(8, 2, 0), head=(13, 7, 4),
        **{"collar.R": (2, 20), "collar.L": (0, 18),
           "hand.R": stand.grip("R", grip, along, (-0.20, -0.55, -0.60), (0.55, 0.60, -0.55)), "hand.L": left,
           "foot.L": ((0.15, -0.16, 0.112), (0.35, -1, 0), 12), "foot.R": ((-0.16, 0.17, 0.108), (-0.40, -1, 0), -30)})
    p.grasp(pose, R=stand.at(grip))
    bones = p.put(room, pose, stand.matrix, "smith")
    miss = (stand.matrix @ p.held(bones, "R")).translation - grip
    print(f"checked the smith's hand misses the hilt by {miss.length * 1000:.0f} mm")
    blade = things.sword(1.00, 0.056, 0.21, seed=12)
    across = Vector((0, 1, 0))
    up = -along                                                   # the sword is made point down, its flat to -y
    side = across.cross(up).normalized()
    lay = Matrix((side, across, up)).transposed().to_4x4()
    room.put(blade, Matrix.Translation(guard - up * 0.80 + miss) @ lay)


def woodpile(room, x0, x1, front, high, seed=1, r=0.084, deep=0.50):
    """Fire wood stacked with its cut ends to the eye, as high as `high(x)` says."""
    row, z = 0, r
    while z < 1.4:
        x, i = x0 + r + (r if row % 2 else 0.0), 0
        while x < x1:
            if z < high(x):
                roll = (i * 53 + row * 31 + seed * 17) % 360 if (i + row) % 3 else 0
                if z + r * 1.74 >= high(x):                       # the uppermost lie with their round side up
                    roll = 180
                room.put(things.log(deep, r * (0.96 + 0.05 * ((i * 7 + row * 3 + seed) % 3)), seed=seed * 1000 + row * 20 + i),
                    place(x, front + 0.018 * ((i * 5 + row) % 3), z, roll=roll))
            x += r * 2.04
            i += 1
        row += 1
        z += r * 1.74


def heap(x):
    """How high the pile is laid at x: a level bed, and two steps up to its head."""
    return 1.12 if x < -1.36 else 1.00 if x < -1.20 else 0.90


def horse_blanket(room):
    """An old red blanket over the logs, its end hanging down before them."""
    cloth, stripe = add("horse-blanket", "#a4503f", "#5c2b38", figure=1.0), add("horse-stripe", "#e0bd76", "#94694f", figure=1.0)
    s = Shape("horse-blanket", 1)
    x0, x1, count = -1.300, -0.470, 40
    rows = []
    for i in range(27):
        t = i / 26
        row = []
        for k in range(count + 1):
            x = x0 + (x1 - x0) * k / count
            top = 0.912 + 0.135 * smoothstep(-1.12, -1.29, x) + 0.007 * math.sin(38 * x + 3 * t)
            back = min(1.0, t / 0.68)                             # over the logs, then down their ends
            fall = max(0.0, t - 0.68) / 0.32
            wave = 0.010 * math.sin(31 * x) * fall
            row.append(Vector((x + 0.012 * math.sin(9 * t) * (k / count - 0.5), 8.270 - 0.490 * back - 0.020 * min(1.0, fall * 3) - wave,
                top - 0.215 * fall - 0.012 * min(1.0, fall * 4) + 0.012 * math.sin(7 * x) * fall)))
        rows.append(s.add(row))
    s.part(0.0, smooth=True)
    for i, (a, b) in enumerate(zip(rows, rows[1:])):
        for k in range(count):
            s.face([a[k], a[k + 1], b[k + 1], b[k]][::-1], stripe if i in (22, 23) or k in (4, 35) else cloth)
    room.put(s)


def boy_by_night(room):
    """The apprentice asleep on the fire wood, lying back against the higher end, a sack under his head, one knee up, one arm hanging."""
    p = apprentice_dressed("apprentice-asleep", "open", "open")
    horse_blanket(room)
    lean = math.radians(33)                                       # how far his back is raised from level
    up, front = Vector((-math.cos(lean), 0, math.sin(lean))), Vector((math.sin(lean), 0, math.cos(lean)))
    lie = Matrix((up.cross(front), -front, up)).transposed()
    lie = Matrix.Rotation(math.radians(16), 3, "X") @ lie         # his right side, near us, a little lower: his breast is turned to the eye
    pelvis = p.joints["pelvis"] * p.size
    seat = Vector((-0.93, 8.03, 1.012))
    stand = Stand(seat - lie @ pelvis, 0, lie.to_4x4())
    pose = Pose(hips=(0, 0, 0), hip=(0, 0, 0), trunk=(9, -4, 0), chest=(6, -4, 0), head=(8, -52, -14),
        **{"collar.R": (0, 6), "collar.L": (2, 10),
           "hand.R": stand.open((-1.10, 7.690, 0.880), (0.18, -0.12, -0.97), (0.25, 0.95, 0.0), (-0.55, -0.75, 0.10)),
           "hand.L": stand.open((-0.970, 8.000, 1.165), (0.40, -0.88, -0.20), (0.35, 0.10, -0.93), (0.55, 0.65, 0.40)),
           "foot.R": (stand.at(-0.590, 7.92, 0.995), stand.way(0.20, -0.25, 1.0), -4), "heel.R": -35,
           "foot.L": (stand.at(-0.470, 8.12, 0.985), stand.way(0.10, 0.20, 1.0), 10), "heel.L": -25})
    p.put(room, pose, stand.matrix, "apprentice")
    s = Shape("sack-pillow", 1)
    linen = add("pillow", "#cdb285", "#83695a", kind="stone", mark="#bfa274", mark_shade="#765d51", strength=0.5)
    s.part(0.0, smooth=True)
    ellipsoid(s, (-1.500, 8.07, 1.235), Vector((0.155, 0, 0.055)), Y * 0.190, Vector((-0.035, 0, 0.095)), linen, 28, 16)
    room.put(s)


def night(room, rope):
    grindstone(room)
    smith_by_night(room)
    woodpile(room, *PILE, heap)
    boy_by_night(room)
    dog(room)
    hang_rope(room, rope)


def lights(hour):
    """The hour's own lamps, beside the room's."""
    if hour == "night":                                           # the fire on the sleeper, from before the forge
        stage.lamp("fire", "POINT", (-1.10, 7.25, 1.78), 9, shadow_soft_size=0.15)
    else:                                                         # the farmer and the boy stand before bright openings
        stage.lamp("lamp", "POINT", (-0.95, 7.70, 1.62), 5, shadow_soft_size=0.10)
        stage.lamp("lamp", "POINT", (1.85, 8.30, 1.62), 5, shadow_soft_size=0.10)


def facts(hour):
    """What the painter must know of the hour's scene (smithy.facts): where iron glows and lights ("iron"), where sparks fly off ("work")."""
    if hour == "night":
        return {"iron": [[*EDGE, 1.0]], "work": list(EDGE), "halos": [[*EDGE, 0.8, 0.7, "#ffb85c"]]}
    rim = in_wheel(120, RADIUS)
    return {"iron": [[*in_wheel(35, RADIUS + 0.1), 1.0], [*in_wheel(160, RADIUS + 0.1), 0.8]], "work": list(BLOW),
        "halos": [[*in_wheel(a, RADIUS), 0.8, 0.30, "#ffa94c"] for a in (50, 130, 200, 340)],
        "steam": [{"at": [rim.x, rim.y, rim.z + 0.02], "high": 62, "wide": 8, "turn": 1.0, "much": 0.34, "tint": "#efe6da"}],
        "more": {"hours": {"day": {"light": {"iron": ["#ffa84c", 0.62]}}}}}
