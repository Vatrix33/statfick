# Ingredients that are stone, salt, glass, fire or light (GM6 step C5).
import math
import random

from mathutils import Matrix, Vector

import growths as G
import kit as W
from flesh import Flesh
from growths import On, zig
from kit import Thing, lerp, star

K = W.K
SCALE = 0.05


def cube(im, centre, size, mat, turn=(0.0, 0.0, 0.0)):
    m = Matrix.Translation(centre) @ Matrix.Rotation(turn[2], 4, "Z") @ Matrix.Rotation(turn[1], 4, "Y") @ Matrix.Rotation(turn[0], 4, "X")
    s = size / 2
    low, high = (im.add([m @ Vector((x * s, y * s, z * s)) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]) for z in (-1, 1))
    im.bridge(low, high, mat)
    im.cap(high, mat)
    im.cap(low[::-1], mat)


def saltcrust():
    t = Thing("saltcrust", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("salt", "#fbf4f4", "#c3b4cc")
    tone("salt.rose", "#f6d3cf", "#bd96ae")
    tone("ground", "#c2a184", "#836672")
    flat("glint", "#ffffff", airy=True)
    salt, ground, marks = t.piece(sharp=20), t.piece(sharp=20), t.marks()
    # Coarse cubes grown into each other on a flake of dried ground.
    G.rock(ground, (0, 0.05, 0.12), (1.52, 0.86, 0.26), "ground", seed=5, rows=4, seg=13, rough=0.10)
    rnd = random.Random(12)
    for x, y, z, size, mat in ((-0.30, 0.10, 0.76, 0.96, "salt"), (0.52, 0.16, 0.62, 0.80, "salt.rose"), (0.12, -0.34, 0.50, 0.62, "salt"),
            (-0.92, -0.04, 0.46, 0.58, "salt.rose"), (1.06, -0.10, 0.40, 0.46, "salt"), (-0.52, -0.52, 0.34, 0.40, "salt"),
                               (0.68, -0.50, 0.32, 0.36, "salt.rose"), (0.16, 0.14, 1.24, 0.44, "salt.rose"), (-1.22, -0.36, 0.26, 0.26, "salt"), (1.24, -0.44, 0.24, 0.22, "salt")):
        cube(salt, Vector((x, y, z)), size, mat, (rnd.uniform(-0.16, 0.16), rnd.uniform(-0.18, 0.18), 0.62 + rnd.uniform(-0.45, 0.45)))
    for x, z, r in ((-0.98, 1.36, 0.14), (0.98, 1.46, 0.12), (-0.40, 1.74, 0.09)):
        G.sparkle(marks, x, z, r, "glint", y=-0.3)
    return t


def warpaint_clay():
    t = Thing("warpaint-clay", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("clay", "#cf4d38", "#7e2c3c")
    tone("clay.light", "#ec7250", "#a83e40")
    flat("print", "#7c2234")
    clay, marks = t.piece(sharp=40), t.marks()
    # A cake of it as the orcs carry it: patted round and flat, with the big hand still in it.
    m = Matrix.Rotation(math.radians(-13), 4, "X") @ Matrix.Rotation(math.radians(5), 4, "Y")
    rough = lambda a: 1 + 0.045 * math.sin(3 * a + 0.4) + 0.030 * math.sin(5 * a + 2) + 0.018 * math.sin(11 * a)
    ring = lambda q, y: [m @ Vector((math.cos(a) * 1.22 * q * rough(a), y, 1.02 + math.sin(a) * 1.04 * q * rough(a))) for a in (2 * math.pi * k / 36 for k in range(36))]
    G.stack(clay, [ring(0.90, 0.26), ring(1.0, 0.14), ring(1.0, -0.06), ring(0.92, -0.18), ring(0.82, -0.14), ring(0.60, -0.12)], ["clay", "clay", "clay.light", "clay.light", "clay"], "clay", "clay")
    palm = [(-0.34, 0.62), (0.30, 0.58), (0.38, 0.86), (0.36, 1.10), (-0.36, 1.12), (-0.42, 0.86)]
    fingers = [K.rounded(palm, 0.12, 3)]
    for x, z, a, long, wide in ((-0.31, 1.12, 104, 0.44, 0.115), (-0.09, 1.16, 93, 0.56, 0.120), (0.14, 1.15, 83, 0.52, 0.115), (0.33, 1.08, 70, 0.40, 0.105), (0.40, 0.80, 28, 0.40, 0.125)):
        a = math.radians(a)
        d, o = (math.cos(a), math.sin(a)), (-math.sin(a), math.cos(a))
        end = [(x + d[0] * long + (d[0] * math.cos(b) + o[0] * math.sin(b)) * wide,
                z + d[1] * long + (d[1] * math.cos(b) + o[1] * math.sin(b)) * wide) for b in (math.radians(q) for q in range(-90, 91, 30))]
        fingers.append([(x - o[0] * wide * 0.8, z - o[1] * wide * 0.8)] + end + [(x + o[0] * wide * 0.8, z + o[1] * wide * 0.8)])
    for i, loop in enumerate(fingers):
        ids = marks.add([m @ Vector((x * 1.08 - 0.05, -0.150 - 0.002 * i, 0.10 + z * 0.96)) for x, z in (loop if K.area(loop) > 0 else loop[::-1])])
        marks.face(ids, "print")
    marks.faced = True
    # Crumbs of it, broken off.
    for i, (x, y, r) in enumerate(((-1.24, -0.34, 0.20), (1.30, -0.26, 0.24), (1.02, -0.56, 0.12), (-0.92, -0.56, 0.11))):
        G.rock(clay, (x, y, r * 0.7), (r, r * 0.9, r * 0.75), "clay" if i % 2 else "clay.light", seed=60 + i, rows=4, seg=7)
    return t


def glass_sand():
    t = Thing("glass-sand", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    colours = {"amber": ("#ffd27a", "#dc8f58"), "clear": ("#fff3dc", "#cbb2b8"), "aqua": ("#8fe0dc", "#5a9ec0")}
    for name, (lit, shadow) in colours.items():
        tone(name, lit, shadow)
    tone("sand", "#e8bd7a", "#a87860")
    flat("glint", "#ffffff", airy=True)
    beads, sand, marks = t.piece(), t.piece(), t.marks()
    # A handful of beads, no two of one size, on the sand they came from.
    G.heap(sand, "sand", 1.50, 0.34, seed=3, deep=0.62)
    placed = []
    rnd = random.Random(21)
    for level, (count, r0, z) in enumerate(((9, 0.92, 0.36), (6, 0.52, 0.68), (3, 0.24, 0.98), (1, 0.0, 1.26))):
        for k in range(count):
            a = 2 * math.pi * (k + 0.5 * (level % 2)) / count - math.pi / 2
            r = 0.255 + 0.055 * rnd.random()
            placed.append((Vector((math.cos(a) * r0 * 1.06, math.sin(a) * r0 * 0.62, z)), r))
    placed += [(Vector((-1.28, -0.38, 0.17)), 0.17), (Vector((1.24, -0.46, 0.15)), 0.15), (Vector((0.70, -0.80, 0.13)), 0.13), (Vector((-0.56, -0.84, 0.12)), 0.12)]
    names = list(colours)
    for i, (c, r) in enumerate(placed):
        if c.y > 0.45 and c.z < 0.5:
            continue
        G.ball(beads, c, r, names[(i * 2 + i // 3) % 3], seg=14, rows=8)
        if c.y < 0.2:
            G.on_ball(marks, c, r, [(-34, 34)], 15, "glint", out=1.03)
    return t


def thunderglass():
    t = Thing("thunderglass", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("glass", "#b9e4ff", "#5f8fd4", glow=("#8fd0ff", 0.22))
    tone("core", "#fffbe0", "#ffe88a", glow=("#fff09a", 0.85))
    tone("sand", "#c9b08a", "#836c6e")
    flat("bolt", "#fff06a", glow=("#ffe23a", 0.85), airy=True)
    glass, sand, marks = t.piece(sharp=18), t.piece(sharp=20), t.marks()

    def limb(points, r0, r1):
        """A crooked tube of glass with flat sides, twisting as it goes."""
        n = len(points) - 1
        rings = []
        for i, p in enumerate(points):
            p = Vector(p)
            d = (Vector(points[min(i + 1, n)]) - Vector(points[max(i - 1, 0)])).normalized()
            a = (Vector((0, 1, 0)) - d * d.y).normalized()
            b = d.cross(a)
            r = lerp(r0, r1, i / n)
            rings.append([p + (a * math.cos(q) + b * math.sin(q)) * r for q in (2 * math.pi * k / 6 + 0.45 * i for k in range(6))])
        made = [glass.add(q) for q in rings]
        glass.cap(made[0][::-1], "glass")
        for a, b in zip(made, made[1:]):
            glass.bridge(a, b, "glass")
        end = Vector(points[-1]) + (Vector(points[-1]) - Vector(points[-2])).normalized() * r1 * 1.4
        glass.fan(made[-1], end, "core")
    # The bolt's own road through the sand, turned to glass: forked and crooked as it was.
    limb([(0.10, 0, 0.06), (-0.12, 0.0, 0.52), (0.20, 0, 0.88), (-0.06, 0, 1.36), (0.18, 0, 1.74), (0.04, 0, 2.14)], 0.27, 0.10)
    limb([(0.14, 0, 0.86), (0.60, -0.05, 1.10), (0.74, -0.05, 1.46), (1.18, -0.08, 1.66)], 0.17, 0.07)
    limb([(-0.06, 0, 1.30), (-0.50, -0.05, 1.42), (-0.62, -0.05, 1.80), (-1.02, -0.05, 1.98)], 0.15, 0.06)
    limb([(-0.06, 0, 0.46), (-0.56, -0.08, 0.66), (-0.80, -0.08, 0.98), (-1.26, -0.10, 1.04)], 0.16, 0.06)
    G.heap(sand, "sand", 1.10, 0.30, seed=7, deep=0.66, seg=16, rows=4)
    for points in ([(0.62, 2.12), (0.80, 1.90), (0.68, 1.86), (0.92, 1.58)], [(-1.36, 1.62), (-1.14, 1.44), (-1.26, 1.38), (-1.02, 1.16)], [(0.64, 0.86), (0.90, 0.80), (0.84, 0.68), (1.20, 0.58)]):
        G.facing(marks, [zig(points, 0.055)], "bolt", y=-0.4)
    return t


def blood_glass():
    t = Thing("blood-glass", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("glass", "#e23a4a", "#8e1c3e", shine=("#ffb8b8", 0.30, 0.5))
    tone("glass.dark", "#a82440", "#5e1836")
    tone("glass.light", "#ff7a72", "#c23a52", glow=("#ff4a4a", 0.14))
    tone("sand", "#c98a6a", "#80505c")
    flat("glint", "#ffe0dc", airy=True)
    glass, sand, marks = t.piece(sharp=14), t.piece(), t.marks()
    # Broken panes, all edges: flat, unlike any crystal, standing in red sand.
    G.heap(sand, "sand", 1.36, 0.30, seed=8, deep=0.62, seg=18, rows=4)

    def pane(points, y, lean, thick, mats):
        m = Matrix.Translation((0, y, 0)) @ Matrix.Rotation(math.radians(lean), 4, "Z")
        points = points if K.area(points) > 0 else points[::-1]
        cx, cz = sum(p[0] for p in points) / len(points), sum(p[1] for p in points) / len(points)
        front = glass.add([m @ Vector((x, -thick / 2, z)) for x, z in points])
        back = glass.add([m @ Vector((x * 0.96 + cx * 0.04, thick / 2, z)) for x, z in points])
        peak = m @ Vector((cx * 0.9, -thick * 1.25, cz * 0.9))
        ids = glass.add([peak])
        for k in range(len(points)):
            glass.face((front[k], front[(k + 1) % len(points)], ids[0]), mats[k % len(mats)])
        glass.bridge(front, back, "glass.dark")
        glass.cap(back[::-1], "glass.dark")
    pane([(-0.44, 0.02), (0.34, 0.02), (0.50, 0.92), (0.06, 2.02), (-0.36, 1.18)], 0.10, 6, 0.20, ("glass", "glass", "glass.light", "glass.dark", "glass"))
    pane([(0.30, 0.02), (0.86, 0.02), (1.30, 0.86), (1.16, 1.50), (0.52, 0.78)], -0.12, 16, 0.17, ("glass.dark", "glass", "glass.light", "glass", "glass.dark"))
    pane([(-1.02, 0.02), (-0.40, 0.02), (-0.58, 0.74), (-1.36, 1.32), (-1.16, 0.62)], -0.10, -14, 0.17, ("glass", "glass.dark", "glass.light", "glass", "glass.dark"))
    pane([(-0.36, 0.0), (0.24, 0.0), (0.10, 0.52), (-0.16, 0.76)], -0.50, 3, 0.14, ("glass", "glass.light", "glass", "glass.dark"))
    for x, z, r in ((0.40, 1.80, 0.13), (-0.92, 1.52, 0.09), (1.34, 1.64, 0.08)):
        G.sparkle(marks, x, z, r, "glint", y=-0.5)
    return t


def obsidian_flake():
    t = Thing("obsidian-flake", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    for k, (lit, shadow) in enumerate((("#46415e", "#2b2742"), ("#5c5680", "#383354"), ("#8681ae", "#524c76"), ("#b9b6dc", "#77749e"))):
        tone(f"face.{k}", lit, shadow)
    flat("edge", "#f0eeff")
    flake, marks = t.piece(sharp=8), t.marks()
    # Struck from the block in one blow: shell-shaped scars all along an edge that cuts.
    m = Matrix.Rotation(math.radians(-34), 4, "Y")
    outline = [(-0.10, -1.22), (0.20, -1.04), (0.44, -0.66), (0.50, -0.38), (0.66, -0.14), (0.62, 0.20), (0.66, 0.48), (0.48, 0.80), (0.36, 1.12), (0.04, 1.62), (-0.18, 1.22),
            (-0.40, 0.92), (-0.46, 0.58), (-0.62, 0.30), (-0.56, -0.06), (-0.60, -0.40), (-0.42, -0.72), (-0.34, -1.06)]
    c = Vector((0, 0, 1.02))
    n = len(outline)
    rim = flake.add([c + m @ Vector((x, 0, z)) for x, z in outline])
    mid = flake.add([c + m @ Vector((x * q, -0.17, z * (q + 0.08))) for (x, z), q in ((p, 0.56 + 0.16 * (k % 2)) for k, p in enumerate(outline))])
    ridge = flake.add([c + m @ Vector((0.06, -0.30, -0.62)), c + m @ Vector((-0.06, -0.34, 0.04)), c + m @ Vector((0.05, -0.28, 0.74))])
    for k in range(n):
        j = (k + 1) % n
        x = (outline[k][0] + outline[j][0]) / 2
        light = (3 if k % 3 == 0 else 2) if x < 0 else (1 if k % 2 else 2)
        flake.face((rim[k], rim[j], mid[j]), f"face.{light}")
        flake.face((rim[k], mid[j], mid[k]), f"face.{max(light - 1, 0)}")
        z = (outline[k][1] + outline[j][1]) / 2
        near = ridge[0] if z < -0.35 else ridge[2] if z > 0.45 else ridge[1]
        flake.face((mid[k], mid[j], near), f"face.{1 if x < 0 else 0}")
    for k in range(n):
        j = (k + 1) % n
        z0, z1 = outline[k][1], outline[j][1]
        pick = lambda z: 0 if z < -0.35 else 2 if z > 0.45 else 1
        a, b = pick((outline[k - 1][1] + z0) / 2), pick((z0 + z1) / 2)
        if a != b:
            flake.face((mid[k], ridge[b], ridge[a]), "face.1")
    back = flake.add([c + m @ Vector((0, 0.16, 0))])
    for k in range(n):
        flake.face((rim[(k + 1) % n], rim[k], back[0]), "face.0")
    # Light runs along the edge.
    line = [c + m @ Vector((x * 0.96, -0.06, z * 0.97)) for x, z in outline[9:17]]
    inn = [c + m @ Vector((x * 0.96 + 0.05, -0.07, z * 0.95)) for x, z in outline[9:17]]
    a, b = marks.add(line), marks.add(inn)
    for k in range(7):
        q = (a[k], a[k + 1], b[k + 1], b[k])
        n0 = (marks.v[q[1]] - marks.v[q[0]]).cross(marks.v[q[2]] - marks.v[q[0]])
        marks.face(q if n0.y < 0 else q[::-1], "edge")
    marks.faced = True
    G.shard(flake, (0.72, -0.10, 0.10), (1.32, -0.16, 0.34), 0.17, "face.2", sides=5, waist=0.45, flat=0.5)
    G.shard(flake, (-0.86, -0.10, 0.34), (-1.18, -0.16, 0.02), 0.13, "face.1", sides=5, waist=0.45, flat=0.5)
    return t


def soulglass_shard():
    t = Thing("soulglass-shard", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("glass", "#8fc8d8", "#4a7aa8", glow=("#9fe8ff", 0.16))
    tone("glass.light", "#d2f4fa", "#86b8d8", glow=("#bff4ff", 0.20))
    tone("glass.deep", "#4f86a8", "#2f5080", glow=("#6fc8f0", 0.14))
    flat("soul", "#f2ffff", glow=("#b0fbff", 0.95))
    flat("hollow", "#2f5a80")
    flat("mote", "#d8ffff", glow=("#a0f4ff", 0.95), airy=True)
    glass, marks = t.piece(sharp=10), t.marks()
    # One tall shard, and in it a small cold face of light that looks out.
    m = Matrix.Rotation(math.radians(9), 4, "Y")
    rings = []
    for z, r, shift in ((0.0, 0.26, 0.0), (0.44, 0.60, 0.0), (1.36, 0.68, 0.0), (1.86, 0.36, 0.06)):
        rings.append(glass.add([m @ Vector((math.sin(a) * r + shift, -math.cos(a) * r * 0.62, z + 0.14 * math.sin(a * 1.0 + z) * (z > 0.2))) for a in (2 * math.pi * (k + 0.5) / 6 for k in range(6))]))
    for a, b, bend in zip(rings, rings[1:], (("glass.deep", "glass.deep", "glass.deep", "glass.deep", "glass", "glass.deep"),
            ("glass.deep", "glass", "glass.deep", "glass.deep", "glass.light", "glass"), ("glass", "glass.deep", "glass.deep", "glass", "glass.light", "glass.light"))):
        glass.bridge(a, b, mats=list(bend))
    glass.cap(rings[0][::-1], "glass.deep")
    glass.fan(rings[-1], m @ Vector((0.16, 0, 2.36)), "glass.light")
    # The soul: a wisp with a tail, two hollow eyes.
    head = [(math.cos(a) * 0.27, 0.98 + math.sin(a) * 0.27) for a in (math.radians(d) for d in range(-150, 61, 15))]
    soul = head + [(0.17, 1.30), (0.05, 1.46), (0.10, 1.66), (-0.08, 1.48), (-0.10, 1.32), (-0.20, 1.22), (-0.27, 1.02)]
    turn = m.to_3x3()
    for loops, mat, y in (([soul], "soul", -0.52), ([W.disc(-0.10, 0.98, 0.058, 12, squash=1.5)], "hollow", -0.54), ([W.disc(0.10, 0.98, 0.058, 12, squash=1.5)], "hollow", -0.54)):
        loops = [[((turn @ Vector((x, 0, z))).x, (turn @ Vector((x, 0, z))).z) for x, z in loop] for loop in loops]
        G.facing(marks, loops, mat, y=y, fine=0.2)
    for x, z, r in ((-0.86, 0.72, 0.05), (-0.70, 1.56, 0.07), (0.98, 1.16, 0.06), (1.06, 1.84, 0.045), (0.82, 0.42, 0.04), (-1.02, 1.16, 0.035)):
        G.facing(marks, [W.disc(x, z, r, 10)], "mote", y=-0.3)
    for foot, tip, r in (((-0.34, -0.10, 0.10), (-0.92, -0.16, 0.42), 0.16), ((0.34, -0.10, 0.08), (0.98, -0.14, 0.24), 0.15)):
        G.shard(glass, foot, tip, r, "glass.light", sides=5, waist=0.5)
    return t


def brimstone_heart():
    t = Thing("brimstone-heart", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("stone", "#d8b83a", "#8a6a34")
    tone("stone.dark", "#8a6a3a", "#54403c")
    flat("crack", "#ff7a2a", glow=("#ff5a1a", 0.95))
    flat("hot", "#ffd86a", glow=("#ffb03a", 0.9))
    flat("smoke", "#b8a08a", airy=True)
    lump, marks = t.piece(sharp=20), t.marks()
    # A lump the size and nearly the shape of a heart, yellow as sulphur, alight inside.
    f = Flesh(melt=0.14)
    f.bone((-0.40, 0, 1.16), 0.50, (-0.06, 0, 0.42), 0.22).bone((0.40, 0, 1.08), 0.46, (-0.06, 0, 0.42), 0.22).bone((0.0, 0, 0.84), 0.46)
    # Cut in flat faces: rays from its middle, few of them, each to the skin.
    rnd = random.Random(14)
    c = Vector((0, 0, 0.88))
    rows, seg = 9, 13
    rings = []
    for i in range(1, rows):
        b = math.pi * i / rows
        shift = 0.5 * (i % 2)
        ring = []
        for k in range(seg):
            a = 2 * math.pi * (k + shift + rnd.uniform(-0.22, 0.22)) / seg
            d = Vector((math.cos(a) * math.sin(b), math.sin(a) * math.sin(b), -math.cos(b)))
            ring.append(f.onto(c + d * 2.0, rnd.uniform(-0.03, 0.05), toward=-d))
        rings.append(lump.add(ring))
    for i, (a, b) in enumerate(zip(rings, rings[1:])):
        for k in range(seg):
            j = (k + 1) % seg
            faces = ((a[k], a[j], b[k]), (a[j], b[j], b[k])) if i % 2 == 0 else ((a[k], a[j], b[j]), (a[k], b[j], b[k]))
            for q in faces:
                lump.face(q, "stone.dark" if rnd.random() < 0.20 else "stone")
    lump.fan(rings[0], f.onto(c + Vector((0, 0, -2)), 0.0, toward=(0, 0, 1)), "stone.dark", flip=True)
    lump.fan(rings[-1], f.onto(c + Vector((0.0, 0, 2)), 0.0, toward=(0, 0, -1)), "stone")
    on = On(f)
    for points, wide in (([(-0.62, 1.38), (-0.36, 1.16), (-0.40, 0.98), (-0.10, 0.78), (-0.14, 0.60), (-0.02, 0.40)], 0.095),
            ([(-0.36, 1.12), (-0.04, 1.18), (0.10, 1.02), (0.40, 1.14), (0.62, 0.98)], 0.080), ([(-0.12, 0.80), (0.18, 0.74), (0.26, 0.60)], 0.060)):
        W.lay(marks, on, [zig(points, wide * 0.80)], "crack", 0.07)
        W.lay(marks, on, [zig(points, wide * 0.38)], "hot", 0.085)
    for x, z, k in ((-0.52, 1.80, 1.0), (0.06, 1.78, 1.3), (0.54, 1.68, 0.9)):
        G.wisp(marks, [(x, z), (x + 0.15 * k, z + 0.18 * k), (x - 0.10 * k, z + 0.38 * k), (x + 0.07 * k, z + 0.62 * k)], 0.075 * k, "smoke", y=0.1)
    return t


def sunheart_ember():
    t = Thing("sunheart-ember", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("coal", "#5a3a3e", "#3a2632")
    tone("core", "#ffe27a", "#ffb03a", glow=("#ffc03a", 0.90))
    flat("flame", "#ff8a2a", glow=("#ff6a1a", 0.75))
    flat("flame.in", "#ffd45a", glow=("#ffb02a", 0.9))
    flat("spark", "#ffe89a", glow=("#ffc04a", 0.95), airy=True)
    core, coal, marks = t.piece(), t.piece(sharp=20), t.marks()
    c = Vector((0, 0, 1.0))
    # A small sun in a broken crust of coal; its flames stand all round it.
    for count, r0, r1, wide, mat, y, turn in ((11, 0.70, 1.34, 0.23, "flame", 0.30, 0.0), (11, 0.66, 1.08, 0.17, "flame.in", 0.24, 0.0)):
        for k in range(count):
            a = 2 * math.pi * (k + turn) / count + math.pi / 2
            far = r1 * (1.0 if k % 2 == 0 else 0.86)
            d, o = (math.cos(a), math.sin(a)), (-math.sin(a), math.cos(a))
            shape = [(r0, -wide), (lerp(r0, far, 0.45), -wide * 0.72), (lerp(r0, far, 0.8), -wide * 0.05), (far, wide * 0.55), (lerp(r0, far, 0.72), wide * 0.62),
                    (lerp(r0, far, 0.35), wide * 0.98), (r0, wide)]
            G.facing(marks, [[(d[0] * q + o[0] * w, 1.0 + d[1] * q + o[1] * w) for q, w in shape]], mat, y=y, fine=9)
    G.ball(core, c, 0.74, "core", seg=24, rows=12)
    # The crust has cracked into plates, no two alike: each goes as far as the next one's middle is farther off.
    rnd = random.Random(19)
    seeds = []
    while len(seeds) < 19:
        n = Vector((rnd.gauss(0, 1), rnd.gauss(0, 1), rnd.gauss(0, 1))).normalized()
        if all(n.angle(q) > 0.52 for q in seeds):
            seeds.append(n)
    for n in seeds:
        if n.y > 0.5:
            continue
        u = n.cross(Vector((0.1, 0.2, 1))).normalized()
        v = n.cross(u)
        ring = []
        for k in range(16):
            q = 2 * math.pi * k / 16
            far = 0.0
            while far < 0.75 and all((n * math.cos(far) + (u * math.cos(q) + v * math.sin(q)) * math.sin(far)).dot(o) <= math.cos(far) + 1e-9 for o in seeds if o is not n):
                far += 0.02
            ring.append((max(far - 0.075, 0.06), u * math.cos(q) + v * math.sin(q)))
        low = coal.add([c + (n * math.cos(f) + d * math.sin(f)) * 0.72 for f, d in ring])
        high = coal.add([c + (n * math.cos(f * 0.90) + d * math.sin(f * 0.90)) * 0.83 for f, d in ring])
        coal.bridge(low, high, "coal")
        coal.fan(high, c + n * 0.87, "coal")
    for x, z, r in ((-1.24, 1.72, 0.085), (1.28, 1.60, 0.10), (1.06, 0.30, 0.07), (-1.18, 0.36, 0.07)):
        G.sparkle(marks, x, z, r, "spark", y=-0.4, inner=0.4)
    return t


def tomb_myrrh():
    t = Thing("tomb-myrrh", SCALE)
    tone = t.tones.tone
    tone("linen", "#ecdcb8", "#a58f88")
    tone("resin", "#b8602e", "#6e3040", shine=("#ffdca0", 0.30, 0.55))
    tone("resin.light", "#e09a48", "#96543e", shine=("#fff0c0", 0.30, 0.55))
    linen, resin = t.piece(sharp=40), t.piece(sharp=30)
    # Tears of dark resin on the linen it is for: a roll of it, with its end laid out under them.
    seg = 28
    m = Matrix.Translation((0.86, 0.10, 0.52)) @ Matrix.Rotation(math.radians(24), 4, "Z") @ Matrix.Rotation(math.radians(90), 4, "X")
    K.lathe(linen, [(0.0, -0.46), (0.10, -0.46), (0.12, -0.50), (0.24, -0.50), (0.26, -0.46), (0.28, -0.50), (0.38, -0.50), (0.40, -0.46), (0.42, -0.50), (0.50, -0.48),
            (0.50, 0.48), (0.0, 0.48)], seg=seg, mat="linen", axis_matrix=m @ Matrix.Rotation(math.pi, 4, "X"))
    strip = []
    for i in range(17):
        u = i / 16
        x = lerp(0.95, -1.50, u)
        z = 0.03 + 0.05 * math.sin(u * 9)
        y0 = lerp(-0.42, -0.50, u) + 0.06 * math.sin(u * 5)
        strip.append(([Vector((x + 0.30 * k, y0 + 0.92 * k, z + 0.03 * math.sin(u * 14 + 2 * k))) for k in (0.0, 0.5, 1.0)]))
    top = [linen.add([p + Vector((0, 0, 0.04)) for p in row]) for row in strip]
    low = [linen.add(row) for row in strip]
    for i in range(16):
        for k in range(2):
            linen.face((top[i][k], top[i][k + 1], top[i + 1][k + 1], top[i + 1][k]), "linen")
            linen.face((low[i][k + 1], low[i][k], low[i + 1][k], low[i + 1][k + 1]), "linen")
        linen.face((low[i][0], top[i][0], top[i + 1][0], low[i + 1][0]), "linen")
        linen.face((top[i][2], low[i][2], low[i + 1][2], top[i + 1][2]), "linen")
    linen.face((top[16][0], top[16][1], low[16][1], low[16][0]), "linen")
    linen.face((top[16][1], top[16][2], low[16][2], low[16][1]), "linen")
    for i, (x, y, r, mat, z) in enumerate(((-0.72, 0.02, 0.40, "resin", 0.32), (-0.16, -0.10, 0.34, "resin.light", 0.29), (-0.44, -0.42, 0.24, "resin", 0.21),
            (-0.42, 0.06, 0.30, "resin.light", 0.76), (-1.18, -0.16, 0.22, "resin.light", 0.20), (0.20, -0.44, 0.18, "resin", 0.18), (-0.86, -0.50, 0.14, "resin.light", 0.15))):
        G.rock(resin, (x, y, z), (r, r * 0.9, r * 0.92), mat, seed=40 + i, rows=5, seg=8, rough=0.16)
    return t


def elemental_essence():
    t = Thing("elemental-essence", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("heart", "#ffffff", "#e6f4ff", glow=("#dff4ff", 0.70))
    colours = {"fire": ("#ff8a3a", "#d8483a", "#ff6a2a"), "water": ("#4fb4f0", "#3470c4", "#3aa0ff"), "earth": ("#a9cc4e", "#5f8a4a", "#a0e040"), "air": ("#d9c8ff", "#9a8ad8", "#c0a8ff")}
    for name, (lit, shadow, light) in colours.items():
        tone(name, lit, shadow, glow=(light, 0.35))
    streams, heart, marks = t.piece(sharp=60), t.piece(), t.marks()
    flat("mote", "#f4fbff", glow=("#d0ecff", 0.9), airy=True)
    c = Vector((0, 0, 1.04))
    # All four that a spirit is made of still turn round the place where it was.
    for k, name in enumerate(colours):
        start = math.pi / 2 * k + 0.55
        points, wide = [], []
        for i in range(17):
            u = i / 16
            a = start - 2.5 * u
            r = 0.34 + 1.00 * u ** 0.85
            points.append(c + Vector((math.cos(a) * r * 1.12, -0.10 + 0.24 * math.sin(a * 1.0 + 1.0) * u, math.sin(a) * r * 0.86)))
            wide.append(0.25 * math.sin(math.pi * min(0.12 + 0.88 * u, 1.0) ** 0.8) ** 0.8 + 0.004)
        rings = []
        for i, p in enumerate(points):
            d = (points[min(i + 1, 16)] - points[max(i - 1, 0)]).normalized()
            o = Vector((d.z, 0, -d.x)).normalized()
            rings.append([p + o * wide[i], p + Vector((0, -wide[i] * 0.55, 0)), p - o * wide[i], p + Vector((0, wide[i] * 0.55, 0))])
        K.loft(streams, rings, mat=name, cap_start=name, cap_end=name)
    G.ball(heart, c, 0.36, "heart", seg=18, rows=10)
    for x, z, r in ((-1.34, 1.70, 0.09), (1.36, 0.52, 0.09), (1.16, 1.92, 0.07), (-1.22, 0.24, 0.07)):
        G.sparkle(marks, x, z, r, "mote", y=-0.4)
    return t


def starfall_dust():
    t = Thing("starfall-dust", SCALE)
    tone, flat = t.tones.tone, t.tones.flat
    tone("dust", "#6a74c8", "#3a3c86", glow=("#8a9cff", 0.12))
    tone("star", "#fff2b0", "#ffc85a", glow=("#ffe08a", 0.55))
    flat("grain", "#ffffff", glow=("#d8e4ff", 0.95), airy=True)
    flat("trail", "#a8b8ff", glow=("#9ab0ff", 0.55))
    dust, stars, marks = t.piece(), t.piece(sharp=12), t.marks()
    at = G.heap(dust, "dust", 1.48, 0.72, seed=13, deep=0.66, peak=0.85)

    def five(centre, r, turn, tilt=0.0):
        """A star with five points and a ridge along each."""
        m = Matrix.Translation(centre) @ Matrix.Rotation(tilt, 4, "Z")
        ring = stars.add([m @ Vector((x, 0, z)) for x, z in star(0, 0, r, inner=0.48, points=5, turn=turn)])
        front, back = m @ Vector((0, -r * 0.34, 0)), m @ Vector((0, r * 0.34, 0))
        points = [stars.v[i] for i in ring]
        flip = (points[1] - points[0]).cross(front - points[0]).dot(Vector((0, -1, 0))) < 0
        stars.fan(ring, front, "star", flip=flip)
        stars.fan(ring, back, "star", flip=not flip)
    five(Vector((0.10, -0.12, 1.12)), 0.74, math.pi / 2 + 0.28, 0.25)
    five(Vector((-0.92, -0.42, 0.44)), 0.30, math.pi / 2 - 0.35, -0.2)
    five(Vector((0.96, -0.50, 0.34)), 0.24, math.pi / 2 + 0.6, 0.2)
    rnd = random.Random(23)
    for k in range(26):
        x, y = rnd.uniform(-1.25, 1.25), rnd.uniform(-0.80, -0.20)
        z = at(x, y)
        if z > 0.05:
            r = rnd.choice((0.035, 0.035, 0.06))
            G.facing(marks, [star(x, z + 0.02, r * 1.6, inner=0.42)], "grain", y=y - 0.12)
    for x, z, r in ((-0.80, 1.36, 0.14), (1.02, 1.42, 0.12), (-0.34, 1.98, 0.09), (0.86, 2.02, 0.08), (-1.22, 0.92, 0.08), (1.34, 0.86, 0.07)):
        G.sparkle(marks, x, z, r, "grain", y=-0.4)
    return t


MAKERS = {"saltcrust": saltcrust, "warpaint-clay": warpaint_clay, "glass-sand": glass_sand, "thunderglass": thunderglass, "blood-glass": blood_glass, "obsidian-flake": obsidian_flake,
          "soulglass-shard": soulglass_shard, "brimstone-heart": brimstone_heart, "sunheart-ember": sunheart_ember, "tomb-myrrh": tomb_myrrh, "elemental-essence": elemental_essence, "starfall-dust": starfall_dust}
RARITY = {"saltcrust": 0, "warpaint-clay": 1, "glass-sand": 1, "thunderglass": 2, "blood-glass": 2, "obsidian-flake": 2, "soulglass-shard": 4, "brimstone-heart": 3,
        "sunheart-ember": 4, "tomb-myrrh": 2,
          "elemental-essence": 1, "starfall-dust": 4}
POSES = {name: {"yaw": 0, "pitch": pitch} for name, pitch in {"saltcrust": 16, "warpaint-clay": 28, "glass-sand": 16, "thunderglass": 6, "blood-glass": 8, "obsidian-flake": 2, "soulglass-shard": 4,
                                                              "brimstone-heart": 4, "sunheart-ember": 0, "tomb-myrrh": 26, "elemental-essence": 0, "starfall-dust": 14}.items()}
