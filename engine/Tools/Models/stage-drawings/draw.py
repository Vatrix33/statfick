#!/usr/bin/env python3
"""Draws the battle stage's drawings (GM5 step D1; Docs/Game/Combat.md, "How it works", step D1): writes the records
`battle.stage-drawing` into Assets/Data/data/battle/stage-drawings/. Each drawing is a few pictures, each picture flat shapes,
each shape an outline as an SVG path in a square 100 across around 0, 0 (X toward whoever strikes, Y down).

    draw.py            writes them
    draw.py --check    says which file isn't what this draws

The files are data like any other: one drawn by hand, in a vector program for instance, is as good.
"""
import json, math, os, random, sys

FOLDER = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "..", "Assets", "Data", "data", "battle", "stage-drawings")


def number(value):
    text = f"{value:.1f}"
    return text[:-2] if text.endswith(".0") else text


def path(points):
    """A closed outline through corners."""
    return "M" + " L".join(f"{number(x)} {number(y)}" for x, y in points) + " Z"


def smooth(points):
    """A closed outline that passes softly through the points (Catmull and Rom's curve as cubics)."""
    count, parts = len(points), [f"M{number(points[0][0])} {number(points[0][1])}"]
    for i in range(count):
        a, b, c, d = (points[(i + k) % count] for k in (-1, 0, 1, 2))
        parts.append("C" + " ".join(number(v) for v in (b[0] + (c[0] - a[0]) / 6, b[1] + (c[1] - a[1]) / 6, c[0] - (d[0] - b[0]) / 6, c[1] - (d[1] - b[1]) / 6, c[0], c[1])))
    return " ".join(parts) + " Z"


def shape(colour, *outlines):
    return {"colour": colour, "outline": " ".join(outlines)}


def stroke(centre, radius, start, end, thick, head=.72, inner=0.0, steps=18):
    """A blade's stroke: a crescent on a circle from one angle to another (degrees, 0 away from whoever strikes, down is more),
    thickest at `head` of its way, pointed at both ends."""
    out, back = [], []
    for i in range(steps + 1):
        share = i / steps
        angle = math.radians(start + (end - start) * share)
        width = thick * (math.sin(math.pi * share ** (math.log(.5) / math.log(head))) ** .8 if 0 < share < 1 else 0)
        for side, at in ((out, radius + width * (.5 - inner)), (back, radius - width * (.5 + inner))):
            side.append((centre[0] - math.cos(angle) * at, centre[1] + math.sin(angle) * at))
    return path(out + back[-2:0:-1])


def cut(start, end, thick, bend=5, steps=14):
    """A straight blow seen from the side: a long blade of a shape from one X to another, a little bent, pointed at both ends."""
    top, bottom = [], []
    for i in range(steps + 1):
        share = i / steps
        x = start + (end - start) * share
        middle, half = bend * ((x / 50) ** 2 - 1), thick / 2 * math.sin(math.pi * share) ** .75 if 0 < share < 1 else 0
        top.append((x, middle - half))
        bottom.append((x, middle + half))
    return path(top + bottom[-2:0:-1])


def star(dice, points, long, short, spread=.35, turn=0.0, squeeze=1.0):
    corners = []
    for i in range(points * 2):
        angle = math.tau * i / (points * 2) + turn + (dice.random() - .5) * spread * math.tau / (points * 2)
        far = (long * (.62 + .38 * dice.random())) if i % 2 == 0 else short * (.85 + .3 * dice.random())
        corners.append((math.cos(angle) * far, math.sin(angle) * far * squeeze))
    return path(corners)


def ring(radius, thick, steps=20):
    """A ring as its two halves (an outline has no holes)."""
    halves = []
    for turn in (0, math.pi):
        at = [turn + math.pi * i / steps for i in range(steps + 1)]
        halves.append(path([(math.cos(a) * radius, math.sin(a) * radius) for a in at] + [(math.cos(a) * (radius - thick), math.sin(a) * (radius - thick)) for a in reversed(at)]))
    return halves


def rays(dice, count, near, far, wide, turn=0.0):
    """Long shards pointing away from the middle."""
    found = []
    for i in range(count):
        angle = math.tau * (i + (dice.random() - .5) * .6) / count + turn
        a, b = near * (.85 + .3 * dice.random()), far * (.6 + .4 * dice.random())
        w = wide * (.6 + .6 * dice.random())
        x, y = math.cos(angle), math.sin(angle)
        middle = a + (b - a) * .35
        found.append(path([(x * a, y * a), (x * middle - y * w / 2, y * middle + x * w / 2), (x * b, y * b), (x * middle + y * w / 2, y * middle - x * w / 2)]))
    return found


def flame(lean, tall, wide, sway, tongues=True):
    """A flame standing on 0, 40."""
    w, top = wide, 40 - tall
    points = [(0, 41), (-w * .62, 36), (-w, 18)]
    if tongues:
        points += [(-w * .92 + sway * .5, 2 - tall * .06), (-w * 1.02 + sway, -tall * .28), (-w * .5 + sway * .3, -tall * .12)]
    else:
        points += [(-w * .75 + sway * .5, -tall * .12)]
    points += [(-w * .2 + lean * .55, -tall * .34), (lean, top), (w * .22 + lean * .4, -tall * .22)]
    if tongues:
        points += [(w * .52 - sway * .2, -tall * .02), (w * .98 - sway, -tall * .2), (w * .86 - sway * .3, 6)]
    else:
        points += [(w * .75, 4)]
    points += [(w, 20), (w * .6, 36)]
    return smooth(points)


def cloud(dice, wide, tall, bumps, middle=(0, 0), flat=False):
    """A cloud's outline: round bumps around an ellipse, each an arc."""
    corners = []
    for i in range(bumps):
        angle = math.tau * (i + (dice.random() - .5) * .35) / bumps - math.pi / 2
        corners.append((middle[0] + math.cos(angle) * wide, middle[1] + math.sin(angle) * tall * (.55 if flat and math.sin(angle) > 0 else 1)))
    parts = [f"M{number(corners[0][0])} {number(corners[0][1])}"]
    for i in range(bumps):
        a, b = corners[i], corners[(i + 1) % bumps]
        r = math.dist(a, b) * (.56 + .1 * dice.random())
        parts.append(f"A{number(r)} {number(r)} 0 0 1 {number(b[0])} {number(b[1])}")
    return " ".join(parts) + " Z"


def placed(points, x=0.0, y=0.0, angle=0.0, size=1.0, wide=None):
    """Points drawn around 0, 0, put somewhere else: scaled (across by `wide`), turned (degrees, clockwise), moved."""
    c, s, wide = math.cos(math.radians(angle)), math.sin(math.radians(angle)), size if wide is None else wide
    return [(x + px * wide * c - py * size * s, y + px * wide * s + py * size * c) for px, py in points]


def circle(x, y, radius, squeeze=1.0, steps=14):
    return path([(x + math.cos(math.tau * i / steps) * radius, y + math.sin(math.tau * i / steps) * radius * squeeze) for i in range(steps)])


def along(points, steps=8):
    """A soft line through points (Catmull and Rom's), as many close ones."""
    line = []
    for i in range(len(points) - 1):
        a, b, c, d = points[max(i - 1, 0)], points[i], points[i + 1], points[min(i + 2, len(points) - 1)]
        for k in range(steps):
            t = k / steps
            line.append(tuple(.5 * (2 * b[j] + (c[j] - a[j]) * t + (2 * a[j] - 5 * b[j] + 4 * c[j] - d[j]) * t * t + (3 * b[j] - a[j] - 3 * c[j] + d[j]) * t ** 3) for j in (0, 1)))
    return line + [points[-1]]


def band(line, width):
    """A line as thick as `width` says (a share of its way: a number of its thickness there), a corner at each of its points."""
    left, right, count = [], [], len(line) - 1
    for i, (x, y) in enumerate(line):
        (ax, ay), (bx, by) = line[max(i - 1, 0)], line[min(i + 1, count)]
        long = math.hypot(bx - ax, by - ay) or 1
        half = width(i / count) / 2
        nx, ny = -(by - ay) / long * half, (bx - ax) / long * half
        left.append((x + nx, y + ny))
        right.append((x - nx, y - ny))
    return path(left + right[::-1])


def tapered(thick, tip=.4):
    """Thick at its beginning, pointed at its end."""
    return lambda share: tip + (thick - tip) * (1 - share) ** .8


def swelling(thick, tip=.3):
    """Pointed at both ends."""
    return lambda share: tip + (thick - tip) * math.sin(math.pi * share) ** .7


def drop(x, y, radius, tail=2.4, angle=0.0):
    """A drop falling down (turned by `angle`): round below, its tail above."""
    corners = [(math.cos(math.radians(a)) * radius, math.sin(math.radians(a)) * radius) for a in range(-25, 206, 21)]
    return path(placed(corners + [(-radius * .42, -radius * 1.25), (0, -radius * tail), (radius * .42, -radius * 1.25)], x, y, angle))


def leaf(x, y, long, wide, angle=0.0, curl=0.0):
    """A leaf pointing up, its stalk at x, y; `curl` bends its tip. Its two halves: the lit one and the other."""
    line = along([(0, 0), (curl * .15 * long, -long * .5), (curl * .5 * long, -long)], 7)
    half = lambda share: wide / 2 * math.sin(math.pi * min(1, share * .96 + .04)) ** .85
    left, right = [], []
    for i, (px, py) in enumerate(line):
        w = half(i / (len(line) - 1))
        left.append((px - w, py))
        right.append((px + w, py))
    whole = left[:-1] + [line[-1]] + right[-2:0:-1]
    lit = left[1:-1] + [line[-1]] + line[-2:0:-1]
    return path(placed(whole, x, y, angle)), path(placed(lit, x, y, angle))


def crystal(x, y, long, wide, angle=0.0):
    """A crystal's prism standing on x, y: the whole of it, its bright side and its dark one."""
    w, shoulder = wide / 2, long - wide * .9
    whole = [(-w * .8, 2), (-w, -shoulder * .9), (-w * .1, -long), (w, -shoulder), (w * .8, 2)]
    bright = [(-w * .8, 2), (-w, -shoulder * .9), (-w * .1, -long), (-w * .25, -shoulder * .82), (-w * .2, 2)]
    dark = [(w * .45, 2), (w * .5, -shoulder * .86), (-w * .1, -long), (w, -shoulder), (w * .8, 2)]
    return [path(placed(points, x, y, angle)) for points in (whole, bright, dark)]


def crystals(*those):
    """A cluster of crystals (each as `crystal` wants it), the later ones before the earlier."""
    shapes = []
    for one in those:
        whole, bright, dark = crystal(*one)
        shapes += [shape("ice", whole), shape("white", bright), shape("shade", dark)]
    return shapes


def twinkle(x, y, long, thin=.16, points=4, turn=0.0):
    """A star of thin points."""
    corners = []
    for i in range(points * 2):
        angle, far = math.pi * i / points - math.pi / 2 + turn, long if i % 2 == 0 else long * thin * 1.6
        corners.append((x + math.cos(angle) * far, y + math.sin(angle) * far))
    return path(corners)


def zigzag(dice, start, end, bends, swing):
    """The corners of a jagged line from one point to another."""
    (ax, ay), (bx, by) = start, end
    long = math.dist(start, end)
    nx, ny, points = -(by - ay) / long, (bx - ax) / long, [start]
    for i in range(1, bends + 1):
        share, off = (i + (dice.random() - .5) * .35) / (bends + 1), swing * (1 if i % 2 else -1) * (.7 + .5 * dice.random())
        points.append((ax + (bx - ax) * share + nx * off, ay + (by - ay) * share + ny * off))
    return points + [end]


def bolt(dice, start, end, bends, swing, thick):
    """A stroke of lightning, pointed at both ends, thickest at its first bend: the whole of it and its core."""
    line = zigzag(dice, start, end, bends, swing)
    return band(line, lambda share: (thick * (1.1 - share) if share > 0 else 0) + .4), band(line[:-1], lambda share: (thick * .42 * (1.1 - share) if share > 0 else 0) + .3)


def flake(x, y, radius, turn=0.0, thick=.17):
    """A snowflake: six arms, a pair of twigs on each, as one outline."""
    corners, w = [], radius * thick / 2
    for i in range(6):
        arm = [(-w, -w * 1.732), (-w, -radius * .4), (-radius * .33, -radius * .6), (-radius * .25, -radius * .78), (-w, -radius * .66), (-w, -radius * .97), (0, -radius)]
        corners += placed(arm + [(-a, b) for a, b in arm[-2::-1]][:-1] + [(w, -w * 1.732)], x, y, 60 * i + turn)
    return path(corners)


def spiral(x, y, start, turns, radius, thick, squeeze=1.0, inner=.12):
    """A curl from outside in."""
    steps = int(22 * abs(turns)) + 4
    line = []
    for i in range(steps + 1):
        share = i / steps
        angle, far = math.radians(start) + math.tau * turns * share, radius * (1 - (1 - inner) * share)
        line.append((x + math.cos(angle) * far, y + math.sin(angle) * far * squeeze))
    return line


def drawings():
    found = {}

    # ---------- blows ----------
    at, r = (30, 4), 62
    found["slash"] = [
        [shape("shade", stroke(at, r, -72, -8, 13, .8)), shape("paper", stroke(at, r + 1.2, -66, -8, 7.5, .84))],
        [shape("shade", stroke(at, r, -72, 58, 18, .66)), shape("paper", stroke(at, r + 1.8, -66, 56, 11, .68))],
        [shape("shade", stroke(at, r + 1, -38, 62, 14, .66)), shape("paper", stroke(at, r + 2.4, -30, 61, 8, .68))],
        [shape("paper", stroke(at, r + 3, -4, 63, 10, .6), stroke(at, r - 4, -26, 18, 4.5, .5))],
        [shape("paper", stroke(at, r + 4, 24, 64, 5, .5), stroke(at, r + 5, -16, 6, 3, .5))],
    ]
    # One of the two cuts of a critical blow, straight through whoever is struck.
    found["cut"] = [
        [shape("shade", cut(-50, -2, 8)), shape("paper", cut(-48, -2, 4.5))],
        [shape("shade", cut(-50, 50, 11)), shape("paper", cut(-46, 48, 6.5))],
        [shape("shade", cut(-40, 50, 9)), shape("paper", cut(-34, 49, 5))],
        [shape("paper", cut(-8, 50, 5), cut(-34, -14, 2.6))],
        [shape("paper", cut(22, 50, 3))],
    ]
    # A blow that goes by: thin strokes, nothing it meets.
    found["swish"] = [
        [shape("paper", stroke(at, r, -72, -14, 7, .8))],
        [shape("paper", stroke(at, r, -72, 52, 9, .7), stroke(at, r - 10, -50, 30, 4, .7))],
        [shape("paper", stroke(at, r, -34, 60, 7, .66), stroke(at, r - 10, -22, 44, 3.6, .66))],
        [shape("paper", stroke(at, r, 4, 62, 4.6, .6), stroke(at, r - 10, 8, 46, 2.8, .6))],
    ]
    dice = random.Random(5)
    found["impact"] = [
        [shape("paper", star(dice, 7, 27, 11, turn=.2)), shape("core", star(dice, 7, 14, 6, turn=.2))],
        [shape("paper", star(dice, 8, 44, 15, turn=.5)), shape("core", star(dice, 8, 25, 9, turn=.5))],
        [shape("paper", *rays(dice, 8, 17, 46, 8, turn=.5))],
        [shape("paper", *rays(dice, 7, 32, 49, 4.5, turn=.5))],
    ]
    dice = random.Random(11)
    found["impact-large"] = [
        [shape("ink", star(dice, 11, 49, 20, turn=.1)), shape("edge", star(dice, 11, 40, 17, turn=.1)), shape("core", star(dice, 9, 24, 11, turn=.3))],
        [shape("ink", star(dice, 12, 50, 26, turn=.3)), shape("edge", star(dice, 12, 45, 23, turn=.3)), shape("core", star(dice, 10, 33, 15, turn=.5))],
        [shape("edge", star(dice, 12, 50, 27, turn=.36)), shape("core", star(dice, 11, 39, 18, turn=.55))],
        [shape("edge", *rays(dice, 12, 22, 50, 10, turn=.36))],
        [shape("edge", *rays(dice, 10, 34, 50, 6, turn=.4))],
    ]

    # ---------- fire ----------
    def fire(lean, tall, wide, sway):
        return [shape("dark", flame(lean, tall, wide, sway)), shape("flame", flame(lean * .8, tall * .74, wide * .7, sway * .7)), shape("light", flame(lean * .5, tall * .42, wide * .4, 0, tongues=False))]

    found["flame"] = [fire(4, 82, 25, 3), fire(-7, 88, 23, -4), fire(-2, 76, 27, 5), fire(9, 86, 24, -2)]
    found["tongue"] = [[shape("dark", flame(lean, tall, 15, 0, tongues=False)), shape("flame", flame(lean * .7, tall * .62, 9, 0, tongues=False))] for lean, tall in ((6, 78), (-5, 86), (-9, 70), (4, 88))]
    found["icon-burning"] = [[
        shape("back", "M0 -49 A49 49 0 1 1 0 49 A49 49 0 1 1 0 -49 Z"),
        shape("dark", "M-2 -42 C6 -28 27 -18 27 8 C27 26 15 38 0 38 C-15 38 -27 26 -27 9 C-27 -3 -20 -10 -17 -21 C-12 -16 -10 -13 -9 -8 C-3 -17 -1 -28 -2 -42 Z"),
        shape("flame", "M1 -12 C6 -2 17 4 17 17 C17 28 10 35 0 35 C-10 35 -17 28 -17 18 C-17 11 -12 7 -10 1 C-7 4 -6 6 -5 9 C-1 4 1 -4 1 -12 Z"),
    ]]

    # ---------- steam ----------
    dice = random.Random(3)
    def puff(wide, tall, bumps, middle=(0, 0), lit=.66):
        return [shape("shade", cloud(dice, wide, tall, bumps, middle)), shape("paper", cloud(dice, wide * lit, tall * lit, bumps, (middle[0] + wide * .1, middle[1] - tall * .16)))]
    found["steam"] = [
        puff(13, 11, 6, (0, 14)),
        puff(26, 21, 8, (0, 7)),
        puff(34, 27, 9, (0, 0)),
        puff(36, 28, 9, (0, -4), .6),
        puff(18, 13, 7, (-19, -10), .6) + puff(16, 12, 7, (17, -16), .6),
        puff(11, 8, 6, (-24, -20), .55) + puff(9, 7, 6, (20, -27), .55),
        puff(5, 4, 5, (-26, -28), .5) + puff(4, 3, 5, (21, -35), .5),
    ]
    # Water thrown up around whoever is struck by it, seen from the side: a crown whose arms lean outward and end in round drops.
    def crown(tall, wide, lean, thick=1.0, drops=0.0):
        points, loose = [(-wide * .8, 40)], []
        for i in range(5):
            out = (i - 2) / 2
            x, high = out * wide, 40 - tall * (1 - .3 * abs(out)) * (1 if i % 2 == 0 else .74)
            tip, r = x * (1 + lean * abs(out)) + (0 if out else lean * 6), 4.8 * thick
            points += [(x * .86 - r * .9, 40 - tall * .3), (tip - r, high + r), (tip, high - r * .5), (tip + r, high + r), (x * .86 + r * .9, 40 - tall * .3)]
            if drops:
                loose.append(cloud(dice, r * .8, r * .8, 4, (tip * 1.12, high - r * 1.6 - drops * (1 if i % 2 else .7))))
        return smooth(points + [(wide * .8, 40), (0, 46)]), loose
    def water(tall, wide, lean, drops=0.0):
        (outer, loose), (inner, _) = crown(tall, wide, lean, 1, drops), crown(tall * .7, wide * .86, lean, .6)
        return [shape("deep", outer, *loose), shape("water", inner)]
    found["splash"] = [water(34, 20, .1), water(66, 28, .25), water(70, 34, .4, 6), water(38, 38, .4, 22)]

    # ---------- falls ----------
    dice = random.Random(9)
    def dust(wide, tall, apart, bumps=6):
        return [shape("dust", cloud(dice, wide, tall, bumps, (-apart, 40 - tall * .6), True), cloud(dice, wide * .8, tall * .8, bumps, (apart, 40 - tall * .5), True))]
    found["dust"] = [dust(11, 6, 12, 7), dust(17, 10, 20, 8), dust(18, 10, 27, 8), dust(12, 7, 34, 7), dust(6, 3.5, 41, 5)]
    return found


def acts():
    """What else a battle shows (step D2): blows by weapon, shots and flasks, stances, a flight, traps, masterworks, a Sparkling enemy."""
    found = {}

    def put(points, x=0.0, y=0.0, angle=0.0, size=1.0, tall=None):
        """Points drawn around 0, 0, put somewhere else: scaled (up and down by `tall`), turned (degrees, clockwise), moved."""
        c, s, tall = math.cos(math.radians(angle)), math.sin(math.radians(angle)), size if tall is None else tall
        return [(x + a * size * c - b * tall * s, y + a * size * s + b * tall * c) for a, b in points]

    def disc(x, y, wide, tall=None, steps=16):
        return path([(x + math.cos(math.tau * i / steps) * wide, y + math.sin(math.tau * i / steps) * (wide if tall is None else tall)) for i in range(steps)])

    def line(points, thick, tip=None):
        """A line through points as thick as told, at its end as `tip` says."""
        left, right, last = [], [], len(points) - 1
        for i, (x, y) in enumerate(points):
            (ax, ay), (bx, by) = points[max(i - 1, 0)], points[min(i + 1, last)]
            far = math.hypot(bx - ax, by - ay) or 1
            half = (thick + ((thick if tip is None else tip) - thick) * i / last) / 2
            left.append((x - (by - ay) / far * half, y + (bx - ax) / far * half))
            right.append((x + (by - ay) / far * half, y - (bx - ax) / far * half))
        return path(left + right[::-1])

    def bow(points, steps=6):
        """A soft line through points, as many close ones."""
        found = []
        for i in range(len(points) - 1):
            a, b, c, d = points[max(i - 1, 0)], points[i], points[i + 1], points[min(i + 2, len(points) - 1)]
            for k in range(steps):
                t = k / steps
                found.append(tuple(.5 * (2 * b[j] + (c[j] - a[j]) * t + (2 * a[j] - 5 * b[j] + 4 * c[j] - d[j]) * t * t + (3 * b[j] - a[j] - 3 * c[j] + d[j]) * t ** 3) for j in (0, 1)))
        return found + [points[-1]]

    def arc(x, y, wide, start, end, thick, tall=None, steps=10, tip=None):
        """A piece of a ring (degrees, 0 to the right, down is more)."""
        tall = wide if tall is None else tall
        return line([(x + math.cos(math.radians(start + (end - start) * i / steps)) * wide, y + math.sin(math.radians(start + (end - start) * i / steps)) * tall) for i in range(steps + 1)], thick, tip)

    def glint(x, y, long, thin=.2, points=4, turn=0.0):
        """A star of long points."""
        return path([(x + math.sin(math.pi * i / points + turn) * (long if i % 2 == 0 else long * thin), y - math.cos(math.pi * i / points + turn) * (long if i % 2 == 0 else long * thin)) for i in range(points * 2)])

    def drop(x, y, r, angle=0.0, tail=2.3):
        """A drop, round below, its tail above, turned."""
        round_ = [(math.cos(math.radians(a)) * r, math.sin(math.radians(a)) * r) for a in range(-20, 201, 20)]
        return path(put(round_ + [(-r * .45, -r * 1.2), (0, -r * tail), (r * .45, -r * 1.2)], x, y, angle))

    # ---------- blows by weapon ----------
    # A thrust: a long point that shoots through, thin strokes beside it.
    def lunge(back, front, thick, *beside):
        head = front + (back - front) * .24
        whole = path([(back, 0), (head, -thick / 2), (front, 0), (head, thick / 2)])
        lit = path([(back - 4, 0), (head, -thick * .24), (front + 5, 0), (head, thick * .24)])
        return [shape("shade", whole), shape("paper", lit, *[path([(a, y), ((a + b) / 2, y - w / 2), (b, y), ((a + b) / 2, y + w / 2)]) for a, b, y, w in beside])]
    found["lunge"] = [
        lunge(50, 8, 9),
        lunge(50, -48, 15, (46, 2, -12, 3.4), (42, 6, 12, 3.4)),
        lunge(26, -50, 11, (30, -26, -13, 3.4), (24, -20, 13, 3.4)),
        [shape("paper", *[path([(a, y), ((a + b) / 2, y - w / 2), (b, y), ((a + b) / 2, y + w / 2)]) for a, b, y, w in ((-4, -50, 0, 5), (4, -34, -12, 3), (0, -30, 12, 3))])],
    ]
    # What a point does as it goes in: splinters thrown out behind, a small star before.
    dice = random.Random(31)
    def pierced(near, far, wide, star_):
        thrown = []
        for i in range(5):
            angle = math.radians(180 + (i - 2) * 21 + dice.uniform(-5, 5))
            a, b, w, x, y = near * dice.uniform(.8, 1.2), far * dice.uniform(.7, 1) * (1 if i % 2 == 0 else .75), wide * dice.uniform(.7, 1.1), math.cos(angle), math.sin(angle)
            thrown.append(path([(x * a, y * a), (x * (a + b) / 2 - y * w / 2, y * (a + b) / 2 + x * w / 2), (x * b, y * b), (x * (a + b) / 2 + y * w / 2, y * (a + b) / 2 - x * w / 2)]))
        return [shape("paper", *thrown)] + ([shape("paper", star(dice, 6, star_, star_ * .42, turn=.3)), shape("core", star(dice, 6, star_ * .55, star_ * .24, turn=.3))] if star_ else [])
    found["pierced"] = [pierced(6, 24, 7, 17), pierced(10, 46, 9, 25), pierced(24, 50, 7, 0), pierced(37, 50, 4.5, 0)]
    # A blow with something heavy: a broad stroke that ends round, as whatever strikes is.
    def smash(start, end, thick, blunt=True):
        steps, out, back = 16, [], []
        for i in range(steps + 1):
            share = i / steps
            angle, half = math.radians(start + (end - start) * share), thick / 2 * share ** .8
            for side, far in ((out, 62 + half), (back, 62 - half)):
                side.append((30 - math.cos(angle) * far, 4 + math.sin(angle) * far))
        angle = math.radians(end)
        x, y, ahead = 30 - math.cos(angle) * 62, 4 + math.sin(angle) * 62, math.atan2(math.cos(angle), math.sin(angle))
        cap = [(x + math.cos(ahead + math.radians(a)) * thick / 2, y + math.sin(ahead + math.radians(a)) * thick / 2) for a in (55, 25, 0, -25, -55)] if blunt else []
        return path(out + cap + back[::-1])
    found["smash"] = [
        [shape("shade", smash(-78, -30, 17)), shape("paper", smash(-66, -31, 8))],
        [shape("shade", smash(-74, 12, 25)), shape("paper", smash(-58, 10, 12))],
        [shape("shade", smash(-34, 22, 22)), shape("paper", smash(-20, 20, 10))],
        [shape("paper", stroke((30, 4), 70, -18, 26, 5, .6), stroke((30, 4), 55, -8, 22, 4, .6))],
    ]
    def burst(far, near, points, core, turn=.2):
        """A fat star with short points: a knock and no cut."""
        corners = lambda far, near: path([(math.cos(math.pi * i / points + turn) * (far * (1 if i % 4 else .88) if i % 2 == 0 else near), math.sin(math.pi * i / points + turn) * (far * (1 if i % 4 else .88) if i % 2 == 0 else near)) for i in range(points * 2)])
        return [shape("paper", corners(far, near)), shape("core", corners(core, core * .72))]
    def wave(radius, thick, long, many=5, turn=0.0):
        return [arc(0, 0, radius, 360 * i / many + turn - long / 2, 360 * i / many + turn + long / 2, thick) for i in range(many)]
    found["thud"] = [
        burst(32, 22, 8, 15),
        burst(42, 30, 8, 22, .35),
        [shape("paper", *wave(42, 8, 46, turn=10)), *burst(24, 17, 8, 11, .35)],
        [shape("paper", *wave(46, 4.5, 34, turn=14))],
        [shape("paper", *wave(48, 2.6, 18, turn=16))],
    ]
    # A fist: short strokes behind it that run together, a small star.
    def jab(back, front, thick):
        return [shape("paper", *[path([(back, y * 1.25), ((back + front) / 2, y * 1.1 - w / 2), (front, y), ((back + front) / 2, y * 1.1 + w / 2)]) for y, w in ((-17, thick * .8), (0, thick), (17, thick * .8))])]
    found["jab"] = [jab(50, 14, 6), jab(42, -4, 7), jab(20, -12, 4)]
    # Claws: three strokes side by side, and what they leave.
    def rakes(start, end, thick, head, colours=("shade", "paper")):
        centres = ((17, 8), (31, 3), (45, -3))
        shapes = [shape(colours[0], *[stroke((x, y), 58, start + i * 3, end - i * 2, thick, head) for i, (x, y) in enumerate(centres)])]
        return shapes + ([shape(colours[1], *[stroke((x, y), 58.6, start + 5 + i * 3, end - 1 - i * 2, thick * .5, head) for i, (x, y) in enumerate(centres)])] if len(colours) > 1 else [])
    found["rakes"] = [rakes(-52, -14, 8, .8), rakes(-52, 40, 10.5, .66), rakes(-40, 46, 8.5, .6), rakes(-30, 34, 5, .5, ("wound",)), rakes(-28, 32, 4, .5, ("wound",)), rakes(-22, 26, 2.4, .5, ("wound",))]

    # ---------- shots ----------
    def arrow(angle=0.0, tip=-46, end=46, thick=5, inside=None, streaks=()):
        """An arrow that flies to the left; `inside`: only what is behind this X is to be seen, the rest is in the body."""
        begin = tip + 13 if inside is None else inside
        turned = lambda points: path(put([(x - (inside or 0), y) for x, y in points], inside or 0, 0, angle))
        shapes = [shape("wood", turned([(begin, -thick / 2), (end - 2, -thick / 2), (end - 2, thick / 2), (begin, thick / 2)]))]
        if inside is None:
            shapes.append(shape("steel", turned([(tip, 0), (tip + 17, -7.5), (tip + 13, 0), (tip + 17, 7.5)])))
        shapes.append(shape("feather", turned([(end - 20, -thick / 2), (end - 13, -10), (end + 3, -10), (end - 3, -thick / 2)]), turned([(end - 20, thick / 2), (end - 13, 10), (end + 3, 10), (end - 3, thick / 2)])))
        return shapes + ([shape("paper", *[path([(a, y), ((a + b) / 2, y - w / 2), (b, y), ((a + b) / 2, y + w / 2)]) for a, b, y, w in streaks])] if streaks else [])
    found["arrow"] = [arrow(end=22, streaks=((50, 26, 0, 3.6), (46, 4, -16, 3), (50, 14, 16, 3))), arrow(end=22, streaks=((50, 27, 1, 3), (50, 12, -15, 3), (42, 2, 17, 3)))]
    found["arrow-lands"] = [arrow(angle, inside=-6) for angle in (0, 9, -7, 5, -3, 1, 0, 0)]
    def quarrel(angle=0.0, inside=None, streaks=()):
        begin = -24 if inside is None else inside
        turned = lambda points: path(put([(x - (inside or 0), y) for x, y in points], inside or 0, 0, angle))
        shapes = [shape("wood", turned([(begin, -5), (26, -5), (26, 5), (begin, 5)]))]
        if inside is None:
            shapes.append(shape("steel", turned([(-48, 0), (-24, -12), (-24, 12)])))
        shapes.append(shape("feather", turned([(6, -5), (13, -14), (30, -14), (26, -5)]), turned([(6, 5), (13, 14), (30, 14), (26, 5)])))
        return shapes + ([shape("paper", *[path([(a, y), ((a + b) / 2, y - w / 2), (b, y), ((a + b) / 2, y + w / 2)]) for a, b, y, w in streaks])] if streaks else [])
    found["quarrel"] = [quarrel(streaks=((50, 33, 0, 5), (48, 12, -23, 4), (50, 20, 23, 4))), quarrel(streaks=((50, 34, 2, 4), (50, 20, -22, 4), (46, 10, 24, 4)))]
    found["quarrel-lands"] = [quarrel(angle, inside=-10) for angle in (0, 7, -5, 3, -2, 0, 0, 0)]

    # ---------- a flask ----------
    def flask(angle):
        glass = [(-7, -40), (7, -40), (7, -20)] + [(math.cos(math.radians(a)) * 26, 10 + math.sin(math.radians(a)) * 26) for a in range(-68, 249, 22)] + [(-7, -20)]
        liquid = [(-23, 4), (-8, 1), (8, 6), (23, 3)] + [(math.cos(math.radians(a)) * 20, 10 + math.sin(math.radians(a)) * 20) for a in range(10, 171, 20)]
        cork = [(-6, -50), (6, -50), (7, -39), (-7, -39)]
        return [shape("cork", path(put(cork, 0, 0, angle))), shape("glass", path(put(glass, 0, 0, angle))), shape("liquid", path(put(liquid, 0, 0, angle)))]
    found["flask"] = [flask(-45 * i + 20) for i in range(8)]
    dice = random.Random(23)
    def splat(wide, tall, points, shards, drops):
        blob = []
        for i in range(points * 2):
            angle, far = math.tau * i / (points * 2) + dice.uniform(-.08, .08), dice.uniform(.8, 1) if i % 2 == 0 else dice.uniform(.45, .6)
            blob.append((math.cos(angle) * wide * far, math.sin(angle) * tall * far))
        glass = [path(put([(-4, 3), (0, -6), (5, 2)], math.cos(a) * shards, math.sin(a) * shards * .9, math.degrees(a) * 2, 1.2)) for a in (math.tau * i / 6 + .3 for i in range(6))]
        beads = [disc(math.cos(a) * drops, math.sin(a) * drops * .85, r) for a, r in ((.1, 4.4), (1.2, 3.2), (2.4, 4.8), (3.7, 3.4), (4.6, 4.6), (5.5, 3))] if drops else []
        return ([shape("liquid", smooth(blob), *beads)] if wide else [shape("liquid", *beads)]) + [shape("glass", *glass)]
    found["flask-breaks"] = [splat(24, 22, 8, 18, 0), splat(40, 35, 9, 34, 0), splat(38, 30, 9, 45, 42), splat(0, 0, 0, 49, 46)]

    # ---------- stances ----------
    heater = [(-30, -40), (0, -46), (30, -40), (31, -8), (22, 20), (0, 46), (-22, 20), (-31, -8)]
    def shield(size, wide=1.0, gleam=None, x=0.0, more=()):
        whole = put(heater, x, 0, 0, size * wide, size)
        inner = put(heater, x, 0, 0, size * wide * .8, size * .82)
        shapes = [shape("rim", smooth(whole)), shape("steel", smooth(inner))]
        if gleam is not None:
            shapes.append(shape("light", path(put([(gleam - 5, -27), (gleam + 5, -29), (gleam - 5, 18), (gleam - 13, 12)], x, 0, 0, size * wide, size))))
        return shapes + list(more)
    def outline(size, on, off, thick):
        """What is left of a shield: its edge, in strokes."""
        edge = bow(put(heater, 0, 0, 0, size) + put(heater[:1], 0, 0, 0, size), 4)
        return shape("rim", *[line(edge[i:i + on + 1], thick) for i in range(1, len(edge) - on, on + off)])
    found["shield"] = [shield(.62, .7), shield(1, .86, 14), shield(1, .86, 2), shield(.97, .86, -8), shield(.95, .86), [outline(.96, 3, 1, 5)], [outline(1.04, 2, 2, 3.6)]]
    dice = random.Random(41)
    found["shield-struck"] = [
        shield(1, .8, x=-4, more=[shape("paper", star(dice, 8, 24, 11, turn=.2)), shape("core", star(dice, 8, 12, 6, turn=.2))]),
        shield(1.02, .7, x=-8, more=[shape("paper", star(dice, 9, 38, 14, turn=.5)), shape("core", star(dice, 8, 19, 9, turn=.4))]),
        shield(1, .8, 6, x=-5, more=[shape("paper", *rays(dice, 8, 20, 44, 6, turn=.4))]),
        shield(.98, .86, x=-1),
        [outline(1, 2, 2, 4.4)],
    ]
    # Where somebody was: an outline in strokes, as a body leaves it that is gone.
    body = bow([(0, -48), (9, -44), (11, -36), (7, -28), (16, -23), (20, -10), (18, 8), (15, 28), (16, 47), (0, 47), (-16, 47), (-15, 28), (-18, 8), (-20, -10), (-16, -23), (-7, -28), (-11, -36), (-9, -44), (0, -48)], 6)
    def ghost(on, off, begin, thick, aside=0.0):
        strokes, i = [], begin
        while i + on < len(body):
            strokes.append(line([(x + aside * (y + 47) / 94, y) for x, y in body[i:i + on + 1]], thick))
            i += on + off
        return strokes
    found["ghost"] = [[shape("paper", *ghost(6, 3, 0, 4.6))], [shape("paper", *ghost(6, 3, 0, 4.4))], [shape("paper", *ghost(5, 4, 0, 3.8))], [shape("paper", *ghost(4, 5, 0, 3.2))], [shape("paper", *ghost(2, 7, 1, 2.8))]]
    def dashes(*those):
        return [shape("paper", *[path([(a, y), (a + (b - a) * .3, y - w / 2), (b, y), (a + (b - a) * .3, y + w / 2)]) for a, b, y, w in those])]
    found["dash"] = [
        dashes((20, 50, -30, 5), (10, 50, -4, 6), (16, 50, 24, 5)),
        dashes((-34, 40, -30, 6), (-44, 44, -4, 7.5), (-30, 36, 24, 6), (-20, 20, 40, 4)),
        dashes((-46, 8, -30, 5), (-50, 10, -4, 6), (-44, 4, 24, 5), (-40, -8, 40, 3)),
        dashes((-50, -26, -30, 3), (-50, -20, -4, 4), (-50, -28, 24, 3)),
    ]

    # ---------- meditation, a flight ----------
    # Rings on still water, seen from above (it lies), and light that rises around whoever sits in them.
    def ripple(*radii):
        return [shape("deep", *[half for r, w in radii for half in ring(r, w)]), shape("light", *[half for r, w in radii for half in ring(r - w * .28, w * .44)])]
    found["ripple"] = [ripple((12, 6)), ripple((24, 6)), ripple((35, 6), (12, 5)), ripple((44, 5), (24, 5)), ripple((49, 3.4), (35, 5)), ripple((44, 3.6)), ripple((49, 2.4))]
    def wisps(step):
        shapes = []
        for x, begins, r, sway in ((-34, 0, 5, 4), (-15, 34, 4, -3), (30, 14, 5.4, -4), (12, 52, 3.8, 3), (42, 46, 3.6, 3), (-43, 58, 3.8, -3)):
            high = 46 - (begins + step * 13) % 96
            if high < -44:
                continue
            x += math.sin((step + begins) * .9) * sway
            shapes += [shape(name, path(put([(0, -2.6), (.62, -.6), (0, 3.4), (-.62, -.6)], x, high, 0, r * k))) for name, k in (("deep", 1.45), ("light", .85))]
        return shapes
    found["wisps"] = [wisps(step) for step in range(8)]
    # Beads of sweat that fly off a head.
    def sweat(far, r):
        return [shape("deep", *[drop(math.sin(math.radians(a)) * far, 26 - math.cos(math.radians(a)) * far, r * k, a + 180, 2.6) for a, k in ((-58, .9), (-6, 1.1), (48, .95))]),
                shape("light", *[drop(math.sin(math.radians(a)) * (far - 1), 26 - math.cos(math.radians(a)) * (far - 1), r * k * .5, a + 180, 2) for a, k in ((-58, .9), (-6, 1.1), (48, .95))])]
    found["sweat"] = [sweat(24, 5), sweat(38, 7), sweat(50, 7), sweat(58, 5)]

    # ---------- traps ----------
    # The ground is seen from the side and a little from above: a circle on it is three and a half times as wide as deep.
    def jaws(open_):
        """Iron jaws: 1 wide open, 0 shut."""
        teeth, base = 7, 34
        if open_ > .7:
            behind, before = [], []
            for i in range(teeth):
                a, b, m = (math.pi * (k / teeth) for k in (i + .08, i + .92, i + .5))
                behind.append(path([(math.cos(a) * 42, base - math.sin(a) * 11), (math.cos(m) * 45, base - math.sin(m) * 11 - 17), (math.cos(b) * 42, base - math.sin(b) * 11)]))
                before.append(path([(math.cos(a) * 42, base + math.sin(a) * 11), (math.cos(m) * 45, base + math.sin(m) * 11 - 18), (math.cos(b) * 42, base + math.sin(b) * 11)]))
            return [shape("light", *behind), shape("iron", arc(0, base, 42, 180, 360, 6, 11)), shape("plate", disc(0, base, 15, 5)), shape("light", *before), shape("iron", arc(0, base, 42, 0, 180, 7, 11), path([(39, base - 5), (50, base - 5), (50, base + 5), (39, base + 5)]), path([(-39, base - 5), (-50, base - 5), (-50, base + 5), (-39, base + 5)]))]
        # Both bows upright, their teeth in each other.
        halves, teeth_ = [], []
        for side in (-1, 1):
            gap, step = 12 * open_, 0 if side < 0 else 4.6
            out = bow([(side * (gap + 9), base - 60), (side * (gap + 27), base - 44), (side * (gap + 33), base - 20), (side * (gap + 28), base + 1)], 5)
            halves.append(path([(side * (gap + 9), base + 1), (side * (gap + 9), base - 60)] + out[1:]))
            teeth_ += [path([(side * (gap + 9), base - 8 - i * 11 - step), (side * (gap - 6), base - 13 - i * 11 - step), (side * (gap + 9), base - 18 - i * 11 - step)]) for i in range(4)]
        return [shape("iron", *halves), shape("light", *teeth_), shape("iron", path([(-46, base - 1), (46, base - 1), (46, base + 8), (-46, base + 8)]))]
    found["jaws-open"] = [jaws(1)]
    found["jaws-shut"] = [jaws(1), jaws(.35), jaws(0), jaws(.1), jaws(0), jaws(0), jaws(0)]
    # A rune in a ring, drawn on the ground (it lies); the sign itself hovers over it.
    found["rune-ring"] = [[shape("dark", *ring(49, w + 5), *ring(36, 8)), shape("light", *ring(46.4, w), *ring(34, 4), *[path(put([(-3.4, -4), (3.4, -4), (0, 5)], math.cos(a) * 40, math.sin(a) * 40, math.degrees(a) + 90)) for a in (math.tau * (i + turn) / 8 for i in range(8))])] for w, turn in ((5, 0), (6.4, .25), (5, .5), (6.4, .75))]
    def rune(size, thick=11.0):
        strokes = [[(0, 42), (0, -42)], [(0, -42), (24, -20), (0, 0)], [(0, 0), (-24, 18)], [(0, 16), (22, 34)]]
        return [shape("dark", *[line(put(points, 0, 0, 0, size), (thick + 9) * size, (thick + 6) * size) for points in strokes]), shape("light", *[line(put(points, 0, 0, 0, size), thick * size, thick * .7 * size) for points in strokes])]
    found["rune"] = [rune(.94), rune(1), rune(.96), rune(.9)]
    # It answers: a pane of the same light stands up in the way of a spell and breaks it.
    def pane(size, thick, *more):
        six = [(math.sin(math.tau * i / 6) * 40 * .55, -math.cos(math.tau * i / 6) * 46) for i in range(6)]
        rim = lambda k: put(six, 0, 0, 0, size * k)
        sides = [path([rim(1)[i], rim(1)[(i + 1) % 6], rim(1 - thick)[(i + 1) % 6], rim(1 - thick)[i]]) for i in range(6)]
        return [shape("light", *sides, *more)]
    found["pane"] = [pane(.5, .3), pane(1, .24, *[line(put(points, 0, 0, 0, .5), 5) for points in ([(0, 42), (0, -42)], [(0, -42), (24, -20), (0, 0)], [(0, 0), (-24, 18)])]), pane(1.04, .16, *[line(put(points, 0, 0, 0, .52), 4.4) for points in ([(0, 42), (0, -42)], [(0, -42), (24, -20), (0, 0)], [(0, 0), (-24, 18)])]),
        [shape("light", *[path(put([(-7, 5), (0, -9), (8, 4)], x, y, a)) for x, y, a in ((-20, -30, 20), (4, -44, 70), (22, -18, 130), (-26, 6, 200), (24, 16, 260), (-6, 40, 310), (10, 2, 40))])],
        [shape("light", *[path(put([(-4, 3), (0, -6), (5, 3)], x, y, a)) for x, y, a in ((-32, -38, 60), (6, -49, 100), (36, -22, 170), (-40, 10, 240), (38, 24, 300), (-8, 49, 350))])]]
    # A crossbow on three legs that looks after itself.
    def sentry(drawn, bolt=True, up=0.0):
        """`drawn`: how far the string is back; `up`: how far it has reared."""
        t = lambda points: path(put(points, -4, -4, up))
        limb = lambda side: line(put(bow([(20, 0), (17 - drawn * 3, side * 14), (6 - drawn * 8, side * 27)], 5), -4, -4, up), 6, 3.4)
        string = line(put([(6 - drawn * 8, -27), (4 - drawn * 26, 0), (6 - drawn * 8, 27)], -4, -4, up), 2)
        return [shape("wood", *[line(points, 6.4, 5) for points in ([(-4, 2), (-26, 46)], [(-4, 2), (22, 46)], [(-4, 2), (-3, 48)])]), shape("cord", string),
                shape("wood", t([(-34, -5), (22, -5), (22, 5), (-34, 5)])), shape("steel", limb(-1), limb(1), t([(-20, 4), (-12, 4), (-14, 14), (-19, 14)]))] + ([shape("bolt", t([(-22, -9), (24, -9), (24, -13), (40, -7), (24, -1), (24, -5), (-22, -5)]))] if bolt else [])
    found["sentry"] = [sentry(1), sentry(1), sentry(1), sentry(1, up=-3)]
    found["sentry-shoots"] = [sentry(1), sentry(0, False, -12), sentry(.1, False, -8), sentry(0, False, -3), sentry(0, False), sentry(0, False), sentry(0, False)]
    # A cord between two pegs, a bell on it.
    def peg(x, lean=0.0):
        return path(put([(-3.6, 6), (-4.4, -36), (0, -41), (4.4, -36), (3.6, 6)], x, 38, lean))
    def bell(x, y, angle=0.0, size=1.0):
        return [shape("bell", smooth(put([(0, -11), (6, -7), (8, 3), (12, 8), (0, 10), (-12, 8), (-8, 3), (-6, -7)], x, y, angle, size))), shape("wood", disc(*put([(0, 12)], x, y, angle, size)[0], 2.8 * size))]
    def cord(*points):
        return line(bow(list(points)), 3.4)
    found["wire"] = [[shape("wood", peg(-42), peg(42)), shape("cord", cord((-42, 8), (0, 12), (42, 8)))] + bell(4, 23)]
    found["wire-snaps"] = [
        [shape("wood", peg(-42, 6), peg(42, -6)), shape("cord", cord((-40, 8), (0, -10), (40, 8)))] + bell(2, 0, 20),
        [shape("wood", peg(-42, -8), peg(42, 8)), shape("cord", cord((-45, 8), (-32, -8), (-18, -6), (-16, 6)), cord((45, 8), (34, -12), (18, -14), (14, -28)))] + bell(6, -30, 50),
        [shape("wood", peg(-42, -4), peg(42, 4)), shape("cord", cord((-43, 8), (-34, 4), (-22, 10), (-18, 22)), cord((43, 8), (36, -4), (24, -2), (18, 10)))] + bell(12, -42, 110),
        [shape("wood", peg(-42), peg(42)), shape("cord", cord((-42, 8), (-38, 18), (-28, 30), (-14, 36)), cord((42, 8), (38, 18), (30, 28), (18, 34)))] + bell(20, -20, 170),
        [shape("wood", peg(-42), peg(42)), shape("cord", cord((-42, 8), (-39, 22), (-28, 36), (-12, 38)), cord((42, 8), (39, 22), (30, 36), (16, 38)))] + bell(26, 26, 230),
    ]
    # A clay pot whose smoke wants out.
    def pot(curl, lid=True, lean=0.0, open_=False):
        jar = smooth(put([(-13, -20), (13, -20), (15, -14), (29, 2), (30, 20), (18, 38), (-18, 38), (-30, 20), (-29, 2), (-15, -14)], 0, 8, lean))
        belt = path(put([(-30, 8), (30, 8), (30, 17), (-30, 17)], 0, 8, lean))
        shapes = [shape("clay", jar), shape("band", belt)]
        if lid:
            shapes.append(shape("band", path(put([(-16, -26), (16, -26), (16, -18), (-16, -18)], 0, 8 - (4 if curl % 2 else 0), lean + (6 if curl % 2 else 0)))))
        if curl is not None and not open_:
            sway = (-3, 0, 3, 0)[curl % 4]
            shapes.insert(0, shape("smoke", line(bow([(2, -14), (7 + sway, -26), (1 - sway, -37), (6 + sway, -49)], 6), 8, 1.5)))
        return shapes
    found["pot"] = [pot(i) for i in range(4)]
    found["pot-bursts"] = [pot(1), [shape("clay", *[path(put([(-9, 6), (-4, -9), (9, -4), (6, 8)], x, y, a, k)) for x, y, a, k in ((-20, 26, 0, 1.2), (0, 14, 60, 1.1), (20, 24, 130, 1.2), (-8, 36, 200, 1), (12, 38, 290, 1))])],
        [shape("clay", *[path(put([(-8, 5), (-4, -8), (8, -4), (6, 7)], x, y, a, k)) for x, y, a, k in ((-36, 12, 50, 1), (-4, -14, 110, 1), (32, 8, 180, 1), (-22, 40, 250, .9), (24, 42, 340, .9))])]]
    # A flake that hovers over its ring on the ground.
    def flake(size, turn=0.0, thick=7.0):
        arms = []
        for i in range(6):
            a = 60 * i + turn
            arms += [line(put([(0, 0), (0, -46)], 0, 0, a, size), thick * size), *[line(put([(0, -26), (side * 13, -39)], 0, 0, a, size), thick * .8 * size) for side in (-1, 1)]]
        return arms
    found["flake"] = [[shape("shade", *flake(s, t, 13)), shape("ice", *flake(s, t, 6))] for s, t in ((.94, 0), (1, 4), (.96, 8), (.9, 4))]
    def spikes(high, broken=False):
        """Ice that comes out of the ground, leaning toward whoever set it off."""
        shapes = []
        for x, tall, wide, lean in ((-34, 44, 15, -12), (34, 50, 16, 16), (-17, 70, 19, -5), (18, 78, 20, 9), (0, 92, 23, 2)):
            t = tall * high
            whole = [(-wide / 2, 0), (0, -t), (wide / 2, 0)]
            shapes += [shape("ice", path(put(whole, x, 48, lean))), shape("white", path(put([(-wide / 2 + 2, 0), (0, -t), (-wide * .02, 0)], x, 48, lean)))]
        return shapes
    found["spikes"] = [spikes(.3), spikes(.8), spikes(1.02), spikes(.98), spikes(.98), spikes(.98), spikes(.55)]
    # A net, stones at its edge: spread on the ground, thrown, over whoever it caught.
    def net(corner, across, down, thick, bulge=0.0):
        """Cords between four corners (top left, top right, bottom right, bottom left), sagging by `bulge`."""
        (ax, ay), (bx, by), (cx, cy), (dx, dy) = corner
        def at(u, v):
            x, y = (ax * (1 - u) + bx * u) * (1 - v) + (dx * (1 - u) + cx * u) * v, (ay * (1 - u) + by * u) * (1 - v) + (dy * (1 - u) + cy * u) * v
            return x + (u - .5) * bulge * 2 * math.sin(math.pi * v), y - bulge * math.sin(math.pi * u) * (1 - v) + bulge * math.sin(math.pi * u) * v * .5
        cords = [line([at(i / across, k / 8) for k in range(9)], thick) for i in range(across + 1)]
        return cords + [line([at(k / 8, i / down) for k in range(9)], thick) for i in range(down + 1)]
    stones = lambda r, *those: shape("stone", *[disc(x, y, r) for x, y in those])
    flat = [(-34, 24), (34, 24), (46, 42), (-46, 42)]
    found["net-lies"] = [[shape("dark", *net(flat, 5, 2, 6.4), *[disc(x, y, 8) for x, y in flat]), shape("cord", *net(flat, 5, 2, 2.8)), stones(5.8, *flat)]]
    def thrown(turn, size, squeeze):
        four = put([(-40, -36), (40, -40), (44, 36), (-42, 40)], 0, 0, turn, size, size * squeeze)
        return [shape("dark", *net(four, 5, 4, 5), *[disc(x, y, 7.6) for x, y in four]), shape("cord", *net(four, 5, 4, 2.4)), stones(6, *four)]
    found["net-flies"] = [thrown(-30, .45, .5), thrown(-12, .8, .8), thrown(4, 1.05, 1)]
    def draped(high, wide, sway=0.0):
        """It hangs from a head down to the knees."""
        top, bottom, cords = -47, high, []
        def at(u, v):
            half = wide * (.34 + .66 * v ** .55)
            return (u * half + sway * v, top + (bottom - top) * v - (1 - abs(u) ** 2) * 4 * (1 - v) + (1 - u * u) * 9 * v)
        # Slanting cords make meshes: upright ones would be the bars of a cage.
        for begins in (-2.5, -1.9, -1.3, -.7, -.1, .5):
            for way in (1, -1):
                first, last = max(0, (-1 - begins) / 1.6), min(1, (1 - begins) / 1.6)
                cords.append([at(way * (begins + 1.6 * (first + (last - first) * k / 9)), first + (last - first) * k / 9) for k in range(10)])
        cords += [[at(u / 5, v) for u in range(-5, 6)] for v in (0, 1)] + [[at(u, k / 9) for k in range(10)] for u in (-1, 1)]
        ends = [at(i / 3, 1) for i in range(-3, 4)]
        return [shape("dark", *[line(cord, 3.1) for cord in cords], *[disc(x, y, 6) for x, y in ends]), shape("cord", *[line(cord, 1.5) for cord in cords]), stones(4.6, *ends)]
    found["net-falls"] = [draped(-22, 40), draped(4, 42), draped(34, 40)]
    found["net-holds"] = [draped(30, 36), draped(31, 37, 1.6), draped(30, 36), draped(31, 37, -1.6)]
    # A hole that everything falls into (it lies): arms that wind inward.
    def well(turn, size=1.0, arms=3):
        shapes = [shape("dark", disc(0, 0, 47 * size, steps=28))]
        winding = []
        for i in range(arms):
            points = [(math.cos(math.radians(turn + 360 * i / arms + k * 24)) * (44 - k * 3.7) * size, math.sin(math.radians(turn + 360 * i / arms + k * 24)) * (44 - k * 3.7) * size) for k in range(11)]
            winding.append(line(points, 13 * size, 3))
        return shapes + [shape("light", *winding), shape("core", disc(0, 0, 8 * size))]
    found["well"] = [well(-30 * i) for i in range(4)]
    def sinks(radii):
        return [shape("dark", *[half for r, w in radii for half in ring(r, w)]), shape("light", *[half for r, w in radii for half in ring(r - w * .3, w * .4)])]
    found["well-opens"] = [sinks(((49, 9),)), sinks(((40, 10), (49, 5))), sinks(((28, 11), (42, 7))), sinks(((14, 12), (30, 8), (47, 5))), sinks(((18, 9), (36, 6))), sinks(((22, 6),))]
    # Weight from above: strokes that press down.
    def press(y, long, thick):
        points = lambda x, k: [(x - thick, y - long * k), (x + thick, y - long * k), (x + thick, y - thick * 2.2), (x + thick * 2.6, y - thick * 2.2), (x, y + thick * 1.6), (x - thick * 2.6, y - thick * 2.2), (x - thick, y - thick * 2.2)]
        return [shape("light", path(points(-32, .8)), path(points(0, 1)), path(points(32, .8)))]
    found["presses"] = [press(-24, 18, 4), press(-2, 38, 5), press(22, 52, 5), press(36, 40, 4.4), press(44, 20, 3)]

    # ---------- masterworks ----------
    found["glint"] = [[shape("edge", glint(0, 0, r)), shape("light", glint(0, 0, r * .56, .26))] for r in (22, 40, 48, 34, 18)]
    def clang(near, far, thick, circle_):
        ticks = [path(put([(-thick / 2, -near), (0, -far), (thick / 2, -near), (0, -near + 4)], 0, 0, 360 * i / 12)) for i in range(12)]
        return [shape("steel", *ring(circle_, 6)), shape("light", *ticks)]
    found["clang"] = [clang(14, 24, 6, 13), clang(26, 42, 7, 24), clang(36, 49, 6, 33), clang(43, 50, 4, 40)]
    def chevrons(*those):
        return [shape("edge", *[path([(-24 * k, y + 14 * k), (0, y - 10 * k), (24 * k, y + 14 * k), (24 * k, y + 27 * k), (0, y + 3 * k), (-24 * k, y + 27 * k)]) for y, k in those]),
                shape("light", *[path([(-20 * k, y + 15.5 * k), (0, y - 5 * k), (20 * k, y + 15.5 * k), (20 * k, y + 20 * k), (0, y - .5 * k), (-20 * k, y + 20 * k)]) for y, k in those])]
    found["chevrons"] = [chevrons((24, .7)), chevrons((12, .9), (34, .7)), chevrons((-8, 1), (14, 1), (35, .8)), chevrons((-26, 1), (-4, 1), (18, .9)), chevrons((-36, .9), (-15, .8)), chevrons((-40, .6))]
    # A cry: rings that go out one after another.
    found["cry"] = [[shape("edge", *[half for r, w in radii for half in ring(r, w)]), shape("light", *[half for r, w in radii for half in ring(r - w * .3, w * .4)])] for radii in (((12, 5),), ((24, 5),), ((36, 5), (14, 5)), ((46, 4), (26, 5)), ((49, 2.4), (38, 4), (16, 5)), ((47, 3), (28, 4)), ((40, 3),), ((49, 2),))]
    # Drops thrown out around a wound, or torn out of somebody.
    dice = random.Random(61)
    those = [(dice.uniform(-14, 14) + 45 * i, dice.uniform(.72, 1), dice.uniform(.8, 1.25)) for i in range(8)]
    def drops(far, r):
        at = lambda a, k: (math.sin(math.radians(a)) * far * k, -math.cos(math.radians(a)) * far * k)
        return [shape("dark", *[drop(*at(a, k), r * big, a + 180, 2.5) for a, k, big in those]), shape("light", *[drop(*at(a, k * .99), r * big * .5, a + 180, 2) for a, k, big in those])]
    found["drops"] = [drops(16, 3.6), drops(29, 5.2), drops(40, 5), drops(47, 3.4)]
    def coins(step):
        whole, inner = [], []
        for i, (a, fast) in enumerate(((-70, 1), (-40, .8), (-14, 1.05), (12, .85), (40, 1), (68, .8), (0, .55))):
            t = .3 + step * .24
            x, y = math.sin(math.radians(a)) * 50 * fast * t, 8 - math.cos(math.radians(a)) * 74 * fast * t + 44 * t * t
            turn = abs(math.cos(step * 1.1 + i * 1.7)) * .8 + .2
            whole.append(disc(x, y, 7.4 * turn, 7.4))
            inner.append(disc(x, y, 4.2 * turn, 4.4))
        return [shape("dark", *whole), shape("light", *inner)]
    found["coins"] = [coins(step) for step in range(5)]
    def mark(size, thick=6.0):
        zig = [(6, -30), (-14, 4), (-2, 4), (-8, 30), (15, -6), (3, -6), (14, -30)]
        return [shape("ring", *[path(put([(math.cos(a) * r, math.sin(a) * r) for r, a in [(44, math.pi * k / 14 + turn) for k in range(15)] + [(44 - thick, math.pi * k / 14 + turn) for k in range(14, -1, -1)]], 0, 0, 0, size)) for turn in (0, math.pi)]), shape("bolt", path(put(zig, 0, 0, 0, size)))]
    found["mark"] = [mark(.5), mark(1.1), mark(1), mark(1), mark(.96), mark(1), mark(1), mark(.7)]
    # A trident that comes up out of the water behind whoever holds the one it stands for.
    def trident(high):
        up = lambda points: [(x, 48 - (48 - y) * high) for x, y in points]
        fork = [shape("gold", line(up([(0, 48), (0, -14)]), 7), line(bow(up([(-24, -26), (-22, -8), (0, 0), (22, -8), (24, -26)])), 7), *[path(up([(x - 7, -22 - d), (x, -48 - d * .2), (x + 7, -22 - d)])) for x, d in ((-24, 0), (24, 0))], path(up([(-8, -12), (0, -49), (8, -12)])))]
        return fork
    found["trident"] = [trident(.35), trident(.8), trident(1), trident(1), trident(1), trident(.9)]
    # Seven embers around whoever wears them, and all of them let go.
    def embers(turn, far, r, lit=7):
        at = [(math.cos(math.radians(turn + 360 * i / 7)) * far, math.sin(math.radians(turn + 360 * i / 7)) * far) for i in range(lit)]
        return [shape("dark", *[disc(x, y, r) for x, y in at]), shape("light", *[disc(x, y, r * .5) for x, y in at])]
    found["embers"] = [embers(-90 + 9 * i, 42, r) for i, r in enumerate((3, 5.4, 6.4, 6, 5, 3))]
    dice = random.Random(71)
    found["embers-burst"] = [embers(-90, 30, 7), embers(-80, 18, 9),
        [shape("dark", star(dice, 7, 44, 19, .1, .2)), shape("light", star(dice, 7, 26, 12, .1, .2))],
        [shape("dark", star(dice, 7, 50, 24, .1, .3), *[]), shape("light", star(dice, 7, 34, 17, .1, .3))],
        [shape("dark", *rays(dice, 7, 28, 50, 12, .3))], [shape("dark", *rays(dice, 7, 40, 50, 7, .3))]]
    # Light in four colours, fanned out behind whoever it goes through.
    def fan(front, thick):
        beams = []
        for i, name in enumerate(("one", "two", "three", "four")):
            a = math.radians((i - 1.5) * 17)
            x, y = 44 - math.cos(a) * front, math.sin(a) * front
            nx, ny = math.sin(a) * thick, math.cos(a) * thick
            beams.append(shape(name, path([(44, 0), (x - nx, y - ny), (x - math.cos(a) * thick * 1.4, y + math.sin(a) * thick * 1.4), (x + nx, y + ny)])))
        return beams
    found["fan"] = [fan(40, 5), fan(84, 9), fan(88, 9), fan(88, 6), fan(88, 3)]
    def sunburst(near, far, wide):
        beams = []
        for i in range(12):
            far_ = far if i % 2 == 0 else near + (far - near) * .62
            beams.append(path(put([(0, -near), (wide / 2, -near - (far_ - near) * .4), (0, -far_), (-wide / 2, -near - (far_ - near) * .4)], 0, 0, 30 * i)))
        return [shape("light", *beams)]
    found["sunburst"] = [sunburst(9, 28, 7), sunburst(15, 47, 9), sunburst(27, 50, 7), sunburst(40, 50, 4)]
    # The ground heaves (it lies).
    found["heave"] = [[shape("dark", *ring(r, w)), shape("light", *ring(r - w * .3, w * .4))] for r, w in ((22, 14), (36, 12), (45, 8), (49, 4))]

    # ---------- a Sparkling enemy ----------
    # Light close around the whole body, its edge never at rest.
    around = [(-48, 5), (-44, 11), (-36, 14.5), (-27, 17), (-16, 20.5), (-4, 22), (10, 21.5), (24, 20), (36, 19), (45, 16), (48, 9)]
    def aura(step, more, thick, name="glow"):
        def side(way, turn, more):
            return [(way * (wide + more) * (1 + .07 * math.sin(i * 1.9 + turn + step * math.tau / 4)), y * (1 + more / 90)) for i, (y, wide) in enumerate(around)]
        # (A band in two halves, for an outline has no holes: they meet a little over the middle, above and below.)
        half = lambda way, turn: [(-way, y0 - thick / 2), *side(way, turn, more), (-way, y1), (-way, y1 - thick / 2), *side(way, turn, more - thick)[::-1], (-way, y0 + thick / 2)]
        y0, y1 = around[0][0] * (1 + more / 90), around[-1][0]
        return shape(name, smooth(half(1, 0)), smooth(half(-1, 2)))
    found["aura"] = [[aura(step, 5, 5), aura(step + 1, 1.5, 2.6, "light")] for step in range(4)]
    def glints(*those):
        return [shape("edge", *[glint(x, y, r) for x, y, r in those]), shape("light", *[glint(x, y, r * .55, .28) for x, y, r in those])]
    spots = ((-31, -30, 0), (30, -12, 3), (-34, 14, 5), (25, 34, 1), (4, -46, 4), (33, -38, 6), (-22, 40, 2))
    shine = (0, 5, 10, 12, 9, 4, 0, 0)
    found["glints"] = [glints(*[(x, y, shine[(step + begins) % 8]) for x, y, begins in spots if shine[(step + begins) % 8]]) for step in range(8)]
    return found


def statuses():
    """What lasts on a figure (step D3), and what is seen as it hurts, heals or costs something."""
    found = {}

    # ---------- Exposed ----------
    # Four wedges around whoever is open to magic, pointing at them, closer from picture to picture.
    def wedges(far, long=17, wide=24):
        turns = (45, 135, 225, 315)
        whole = [path(placed([(0, 0), (wide / 2, -long), (0, -long * .62), (-wide / 2, -long)], math.sin(math.radians(a)) * far, -math.cos(math.radians(a)) * far, a)) for a in turns]
        lit = [path(placed([(0, 0), (0, -long * .62), (-wide / 2, -long)], math.sin(math.radians(a)) * far, -math.cos(math.radians(a)) * far, a)) for a in turns]
        return [shape("steel", *whole), shape("light", *lit)]
    found["wedges"] = [wedges(33), wedges(30), wedges(26.5), wedges(29)]

    # ---------- Soaked ----------
    # Drops running down, each picture a little lower; the last of them bursts below.
    def drips(step):
        shapes, runs = [], ((-30, 0, 5.4), (-9, 38, 6.4), (15, 14, 5.6), (33, 58, 5.0), (4, 74, 4.6))
        for x, begins, r in runs:
            y = (begins + step * 15) % 90 - 44
            if y < 34:
                shapes += [shape("deep", drop(x, y, r)), shape("water", drop(x - r * .12, y + r * .12, r * .55, 1.5))]
            else:
                shapes += [shape("water", *[drop(x + dx, y - 1 + abs(dx) * .22, r * .5, 2, dx * 5) for dx in (-7, 0, 7)])]
        return shapes
    found["drips"] = [drips(step) for step in range(6)]
    dice = random.Random(21)
    edge = [(math.cos(math.tau * i / 11) * 46 * (.84 + .16 * dice.random()), math.sin(math.tau * i / 11) * 46 * (.84 + .16 * dice.random())) for i in range(11)]
    def puddle(radius):
        return [shape("deep", smooth(edge)), shape("water", smooth([(x * .82 - 1, y * .82 - 1) for x, y in edge])), shape("deep", *ring(radius, 3.4)), shape("light", *ring(radius * .5, 3))]
    found["puddle"] = [puddle(14), puddle(21), puddle(28)]

    # ---------- Cracked ----------
    # (Shown without ink: the crack is ink itself, light on the edge that breaks away; the chips have their own.)
    def cracks(chips):
        lines = [([(-8, -52), (4, -31), (-13, -12), (9, 5), (-7, 24), (6, 52)], 11), ([(-8, -14), (12, -23), (17, -14), (34, -24)], 6.5), ([(5, 7), (-13, 14), (-18, 24), (-33, 29)], 6.5)]
        chip = lambda size: [path(placed([(-r - size, -(r + size) * .3), (-(r + size) * .1, -r - size), (r + size, -(r + size) * .4), ((r + size) * .5, (r + size) * .9), (-(r + size) * .6, (r + size) * .7)], x, y, a)) for x, y, r, a in chips]
        both = lambda share: math.sin(math.pi * min(1, .06 + share * .94)) ** .7
        once = lambda share: (1 - share) ** .7
        return [shape("edge", *[band([(x + 3.6, y + 1.6) for x, y in line], lambda share: thick * 1.3 * (once if i else both)(share) + 1.6) for i, (line, thick) in enumerate(lines)]),
                shape("crack", *[band(line, lambda share: thick * (once if i else both)(share) + 1.4) for i, (line, thick) in enumerate(lines)], *chip(5)), shape("stone", *chip(0))]
    found["cracks"] = [
        cracks([(44, -8, 9, 0), (-46, 0, 7, 30)]),
        cracks([(54, 12, 9, 40), (-56, 18, 7, 70)]),
        cracks([(60, 42, 8, 80), (-62, 46, 6, 110)]),
        cracks([(34, -20, 5, 110)]),
    ]

    # ---------- Off-Balance ----------
    # A gust running around the legs: what is before them and what is behind them, two drawings of the same turning.
    def gust(step, before):
        shapes = []
        for level, (y, radius, thick, turn) in enumerate(((28, 30, 12, 0), (-6, 44, 13, 170))):
            head = math.radians(turn + step * 45)
            line = []
            for i in range(41):
                angle = head - math.radians(270) * i / 40
                line.append((math.cos(angle) * radius, y + math.sin(angle) * radius * .3 + i * .2, math.sin(angle), i / 40))
            piece = []
            for x, high, near, share in line + [(0, 0, 0, None)]:
                if share is not None and (near >= 0) == before:
                    piece.append((x, high, share))
                elif piece:
                    if len(piece) > 4:
                        wide = lambda share: thick * max(.05, math.sin(math.pi * min(1, .03 + share)) ** .55)
                        whole, lit = [(a, b, wide(s)) for a, b, s in piece], [(a, b - thick * .1, wide(s) * .56) for a, b, s in piece[1:-1] if wide(s) > thick * .5]
                        for colour, points in (("shade", whole), ("paper", lit)):
                            if len(points) > 3:
                                shapes.append(shape(colour, band([(a, b) for a, b, _ in points], lambda share, points=points: points[round(share * (len(points) - 1))][2])))
                    piece = []
        return shapes
    found["gust"] = [gust(step, True) for step in range(8)]
    found["gust-behind"] = [gust(step, False) for step in range(8)]

    # ---------- Shocked ----------
    dice = random.Random(8)
    def shocks(*lines):
        both = [(bolt(dice, a, b, bends, swing, thick), thick) for a, b, bends, swing, thick in lines]
        cores = [core for (_, core), thick in both if thick > 14]
        return [shape("bolt", *[whole for (whole, _), _ in both])] + ([shape("core", *cores)] if cores else [])
    # (Between the strokes a small spark stays on the body: whoever looks at any moment sees one.)
    spark = lambda a, b, seed: [shape("bolt", bolt(random.Random(seed), a, b, 2, 7, 12)[0])]
    above, below = spark((6, -34), (16, -6), 3), spark((-14, 6), (-4, 34), 5)
    found["shocks"] = [
        shocks(((-30, -46), (-24, 34), 2, 13, 21), ((24, 4), (36, 42), 2, 8, 13)),
        shocks(((-20, -38), (-36, 40), 2, 12, 14)),
        above, above,
        shocks(((32, -48), (24, 28), 2, 13, 21), ((-32, 6), (-24, 44), 2, 8, 13)),
        shocks(((22, -38), (38, 34), 2, 12, 14)),
        below, below, below,
    ]
    found["shock-large"] = [
        shocks(((-8, -50), (-42, 26), 2, 14, 24), ((8, -50), (42, 22), 2, 14, 24), ((-38, 36), (38, 40), 3, 9, 16)),
        shocks(((-16, -48), (-30, 46), 3, 14, 21), ((20, -46), (32, 44), 3, 14, 21)),
        shocks(((-44, -20), (-24, 42), 2, 11, 14), ((44, -24), (26, 42), 2, 11, 14)),
        shocks(((-42, 6), (-30, 44), 1, 7, 9), ((40, 0), (32, 42), 1, 7, 9)),
    ]

    # ---------- Chilled, Frozen ----------
    low = crystals((-18, 42, 34, 13, -20), (17, 42, 28, 12, 22), (-2, 43, 46, 16, 3), (30, 44, 16, 9, 34), (-31, 44, 18, 9, -36))
    found["crystals"] = [low, low + [shape("white", twinkle(-3, 3, 13))], low, low + [shape("white", twinkle(20, 22, 10))]]
    tall = crystals((-26, 47, 62, 21, -14), (27, 47, 56, 20, 16), (-9, 48, 90, 27, -4), (13, 48, 78, 23, 7), (38, 48, 28, 14, 30), (-39, 48, 30, 14, -28))
    found["ice"] = [tall, tall + [shape("white", twinkle(-12, -32, 13))], tall, tall + [shape("white", twinkle(18, -16, 11))]]
    found["ice-grows"] = [crystals((-20, 47, 20, 12, -22), (20, 47, 18, 12, 22), (-2, 48, 28, 16, 0)), crystals((-24, 47, 42, 17, -17), (24, 47, 38, 17, 18), (-7, 48, 60, 22, -4), (12, 48, 52, 20, 7))]
    def flakes(step):
        shapes = []
        for x, begins, r, sway in ((-36, 0, 10.5, 0), (34, 30, 11.5, 2), (-20, 62, 9.5, 4)):
            y = (begins + step * 12) % 96 - 48
            shapes.append(shape("white", flake(x + 3.5 * math.sin((step + sway) * math.tau / 8), y, r, 7.5 * step, .3)))
        return shapes
    found["flakes"] = [flakes(step) for step in range(8)]
    def shards(share, size):
        dice, shapes = random.Random(31), []
        for i in range(11):
            angle, far = math.tau * (i + dice.random() * .5) / 11, (16 + 30 * dice.random()) * share
            r, turn = size * (.6 + .6 * dice.random()), 360 * dice.random() + share * 90
            points = placed([(-.55, .5), (-.35, -.6), (.2, -1.2), (.55, -.3), (.3, .7)], math.cos(angle) * far, math.sin(angle) * far + 10 * share * share, turn, r)
            shapes += [shape("ice" if i % 3 else "shade", path(points)), shape("white", path([points[0], points[1], points[2]]))]
        return shapes
    found["shards"] = [[shape("white", star(random.Random(6), 9, 48, 21))] + shards(.45, 13), shards(.75, 13), shards(1, 11), shards(1.2, 7.5), shards(1.34, 4)]

    # ---------- Blessed ----------
    # What the old painters put behind a saint's head: a disc and its rays, long and short by turns.
    def nimbus(turn):
        rays = []
        for i in range(12):
            angle, far = math.tau * i / 12, 48 if (i + turn) % 2 == 0 else 38
            x, y = math.cos(angle), math.sin(angle)
            rays.append(path([(x * 22 - y * 5.4, y * 22 + x * 5.4), (x * far, y * far), (x * 22 + y * 5.4, y * 22 - x * 5.4)]))
        return [shape("gold", *rays), shape("gold", circle(0, 0, 28, steps=26)), shape("light", circle(0, 0, 21, steps=24))]
    found["nimbus"] = [nimbus(0), nimbus(1)]
    def motes(step):
        shapes = []
        for x, begins, r in ((-36, 0, 12), (33, 34, 13), (-26, 62, 10)):
            y = 46 - (begins + step * 12) % 96
            grown = r * min(1, .45 + (46 - y) / 40) * (1 if y > -34 else .6)
            shapes.append(shape("light", twinkle(x, y, grown * (1 if step % 2 else .82), .24)))
        return shapes
    found["motes"] = [motes(step) for step in range(8)]
    def grace(near, far, wide):
        rays = [path(placed([(-wide * .3, -near * k), (-wide, -far * k), (0, -far * k - wide * .9), (wide, -far * k), (wide * .3, -near * k)], 0, 44, a)) for a, k in ((-58, .66), (-29, .88), (0, 1), (29, .88), (58, .66))]
        return [shape("gold", *rays)]
    found["grace"] = [grace(6, 30, 5), grace(8, 62, 8), grace(26, 82, 7), grace(56, 88, 4.5)]

    # ---------- Hexed ----------
    # An evil eye that opens, looks and closes.
    def eye(open_, look=0.0):
        up, down = 25 * open_, 17 * open_
        lids = [(-40, 4), (-20, -up * .8), (4, -up - 3), (26, -up * .7), (42, -6), (26, down * .62), (2, down + 4), (-22, down * .75)]
        lashes = [path(placed([(-3.4, 3), (0, -13 - 5 * open_), (3.4, 3)], x, y, a)) for x, y, a in ((-21, -up * .74 - 1, -34), (3, -up - 2, 2), (26, -up * .68 - 1, 34))]
        shapes = [shape("lid", *lashes), shape("lid", smooth(lids))]
        if open_ > .3:
            white = [(-30, 3), (-16, -up * .55), (4, -up * .72), (22, -up * .48), (32, -4), (20, down * .42), (2, down * .7), (-17, down * .5)]
            shapes += [shape("white", smooth(white))]
            r = min(11.5, up * .58)
            shapes += [shape("iris", circle(2 + look, -1, r)), shape("lid", path([(2 + look, -1 - r * .95), (5 + look, -1), (2 + look, -1 + r * .95), (-1 + look, -1)]))]
        return shapes
    found["eye"] = [eye(.12), eye(.6), eye(1), eye(1, -9), eye(1, -9), eye(1, 0), eye(1, 9), eye(1, 9), eye(1), eye(.6), eye(.12), []]

    # ---------- Rooted ----------
    def roots(grown, sway=0.0):
        """Three roots winding up from the ground, thorns on them, a few leaves once they are grown."""
        shapes = []
        for line, thick, thorns in (
            ([(-38, 47), (-26, 34), (-6, 30), (14, 24), (24, 8), (14, -10), (-6 + sway, -20)], 11, (.3, .5, .7)),
            ([(40, 47), (30, 30), (12, 34), (-10, 18), (-22, 0), (-14, -20), (4 + sway, -34)], 10, (.28, .52, .72)),
            ([(2, 48), (-2, 36), (6, 20), (-2, 4), (6, -8), (20 + sway, -14)], 8, (.45, .7)),
        ):
            whole = along(line, 7)
            part = whole[:max(4, int(len(whole) * grown))]
            spikes = []
            for share in thorns:
                at = int(len(whole) * share)
                if at < len(part) - 2:
                    (x, y), (nx, ny) = part[at], part[at + 1]
                    way = math.degrees(math.atan2(ny - y, nx - x))
                    spikes.append(path(placed([(-3, 0), (1, -10), (3.4, 0)], x, y, way + (180 if at % 2 else 0))))
            shapes += [shape("bark", *spikes)] if spikes else []
            shapes += [shape("bark", band(part, tapered(thick, 1.2))), shape("moss", band([(x - thick * .1, y - thick * .12) for x, y in part[2:-2]], tapered(thick * .42, .4)))]
        if grown >= 1:
            for x, y, long, angle in ((-24, 0, 17, -62), (24, 9, 16, 66), (5 + sway, -33, 18, 20), (-6 + sway, -19, 14, -50)):
                whole, lit = leaf(x, y, long, long * .56, angle)
                shapes += [shape("leaf", whole), shape("moss", lit)]
        return shapes
    found["roots-grow"] = [roots(.3), roots(.55), roots(.8)]
    found["roots"] = [roots(1), roots(1, 2.5)]

    # ---------- Withered ----------
    # Dead leaves that drift down from side to side.
    def leaves(step):
        shapes = []
        for x, begins, long, sway in ((-33, 0, 20, 0), (27, 24, 22, 3), (-14, 50, 19, 5), (35, 74, 18, 6)):
            y, turn = (begins + step * 12) % 96 - 48, math.sin((step + sway) * math.tau / 8)
            angle, at = 150 + 62 * turn, (x + 8 * turn, y)
            whole, lit = leaf(*at, long, long * .5, angle, .55)
            shapes += [shape("dark", band(placed([(0, 1), (-.8, 4), (.6, 7.5)], *at, angle), lambda share: 2.2)), shape("dark", whole), shape("dry", lit)]
        return shapes
    found["leaves"] = [leaves(step) for step in range(8)]

    # ---------- Bleeding ----------
    # Three cuts side by side, blood running from them.
    # (Close together: a body seen from the side is no wider than that.)
    def wound(runs, loose=()):
        shapes = [shape("dark", band([(x, y), (x + .5, y + long * .5), (x, y + long)], lambda share: 5 + 2 * share)) for x, y, long in runs] + [shape("dark", circle(x, y + long, 5.2)) for x, y, long in runs]
        shapes.append(shape("blood", *[path(placed([(-32, 0), (-11, -6.4), (32, 0), (-6, 6.8)], x, y, -66)) for x, y in ((-17, -14), (0, -9), (17, -4))]))
        return shapes + ([shape("blood", *[drop(x, y, 5.8) for x, y in loose])] if loose else [])
    left, middle, right = (-28, 8), (-11, 13), (6, 18)
    found["wound"] = [wound([(*left, 9), (*right, 17)], [(-11, 46)]), wound([(*left, 17), (*right, 24), (*middle, 8)]), wound([(*left, 24), (*middle, 15)], [(6, 47)]), wound([(*middle, 23), (*right, 9)], [(-28, 45)])]
    dice = random.Random(14)
    def spurt(share, size):
        dice = random.Random(17)
        shapes = []
        for i in range(9):
            angle, far = -165 + 150 * (i + dice.random() * .5) / 9, (22 + 30 * dice.random()) * share
            x, y = math.cos(math.radians(angle)) * far, math.sin(math.radians(angle)) * far + 26 * share * share
            shapes.append(drop(x, y, size * (.55 + .6 * dice.random()), 2.6, angle - 90 + 30 * share))
        return [shape("blood", *shapes)]
    found["spurt"] = [[shape("blood", star(dice, 9, 30, 13))], spurt(.75, 7), spurt(1.1, 6.4), spurt(1.4, 4.4)]

    # ---------- the icons ----------
    disc = shape("back", "M0 -49 A49 49 0 1 1 0 49 A49 49 0 1 1 0 -49 Z")
    found["icon-exposed"] = [[disc, shape("ink", *[path(placed([(0, 0), (15, -27), (0, -19), (-15, -27)], math.sin(math.radians(a)) * 13, -math.cos(math.radians(a)) * 13, a)) for a in (45, 135, 225, 315)]), shape("mark", circle(0, 0, 7.5))]]
    found["icon-soaked"] = [[disc, shape("deep", drop(0, 11, 24, 2.15)), shape("water", drop(-5, 14, 10, 1.7))]]
    zig = [(6, -40), (-7, -17), (9, -3), (-8, 14), (3, 40)]
    found["icon-cracked"] = [[disc, shape("stone", path([(-28, -28), (0, -38), (28, -28), (27, 6), (0, 38), (-27, 6)])), shape("back", band(zig, lambda share: 9))]]
    curls = [along([(-34, -8), (-8, -9), (14, -12)], 6) + spiral(14, -23, 90, -.72, 11, 1), along([(-36, 6), (0, 5), (24, 6)], 6) + spiral(24, 17, -90, .75, 11, 1), along([(-26, 20), (-12, 19), (0, 20)], 6) + spiral(0, 28, -90, .7, 8, 1)]
    found["icon-off-balance"] = [[disc, shape("wind", *[band(line, lambda share: 7.5) for line in curls])]]
    found["icon-shocked"] = [[disc, shape("ink", path([(9, -43), (-23, 6), (-4, 6), (-12, 43), (24, -10), (4, -10), (19, -43)])), shape("bolt", path([(9.5, -35), (-14, 1.5), (3, 1.5), (-4, 27), (14.5, -5.5), (-3, -5.5), (12, -35)]))]]
    found["icon-chilled"] = [[disc, shape("ice", flake(0, 0, 40, 0, .26))]]
    found["icon-frozen"] = [[disc, shape("dark", path([(0, -41), (22, -17), (22, 17), (0, 41), (-22, 17), (-22, -17)])), shape("ice", path([(-2.5, -31), (-2.5, 31), (-16, 14.5), (-16, -14.5)])), shape("white", path([(3, -31), (16, -14.5), (16, 14.5), (3, 31)]))]]
    found["icon-blessed"] = [[disc, shape("gold", twinkle(0, 0, 43, .19), twinkle(0, 0, 25, .3, turn=math.pi / 4)), shape("light", circle(0, 0, 9))]]
    found["icon-hexed"] = [[disc, shape("lid", smooth([(-40, 2), (-20, -20), (2, -27), (24, -19), (40, 0), (22, 17), (0, 23), (-22, 16)])), shape("iris", circle(0, -2, 15)), shape("lid", path([(0, -16), (5, -2), (0, 12), (-5, -2)]))]]
    snare = [(math.cos(math.radians(a)) * 24, math.sin(math.radians(a)) * 24) for a in range(-50, 266, 15)]
    found["icon-rooted"] = [[disc, *[shape("bark", path(placed([(-8, 3), (0, -17), (8, 3)], math.sin(math.radians(a)) * 27, -math.cos(math.radians(a)) * 27, a))) for a in (62, 116, 170, 224, 278)],
        shape("bark", band(snare, lambda share: 13 - 5 * share)), shape("leaf", leaf(8, -20, 30, 21, -68)[0])]]
    whole, lit = leaf(9, -14, 34, 22, 176)
    bent = along([(-18, 40), (-17, 10), (-9, -18), (2, -28), (10, -14)], 6)
    found["icon-withered"] = [[disc, shape("dark", band(bent, lambda share: 7)), shape("dark", whole, leaf(-17, 14, 24, 14, -128)[0]), shape("dry", lit)]]
    found["icon-bleeding"] = [[disc, shape("blood", *[path(placed([(-36, 0), (-6, -6), (36, 0), (-6, 6)], x, y, -58)) for x, y in ((-20, -7), (4, -4))], drop(23, 21, 10, 2.3))]]
    return found


def reactions():
    """What two elements do together (step D4); fire, water, ice and blood come from the drawings above."""
    found = {}

    # ---------- Resonance ----------
    # Waves that ring outward to both sides, one after another.
    def rings(*those):
        steel, light = [], []
        for radius, thick in those:
            for side in (0, 180):
                line = [(math.cos(math.radians(a)) * radius, math.sin(math.radians(a)) * radius) for a in (side - 56 + 7 * k for k in range(17))]
                steel.append(band(line, lambda share: thick * (.2 + .8 * math.sin(math.pi * share) ** .7)))
                if thick > 6:
                    light.append(band([(x * (1 - thick * .1 / radius), y * (1 - thick * .1 / radius)) for x, y in line[3:-3]], lambda share: thick * .5 * math.sin(math.pi * (.1 + .8 * share)) ** .6))
        return [shape("steel", *steel)] + ([shape("light", *light)] if light else [])
    found["rings"] = [rings((16, 9)), rings((16, 7), (28, 11)), rings((28, 8), (40, 12)), rings((16, 9), (40, 8), (49, 10)), rings((28, 11), (49, 7)), rings((40, 10)), rings((49, 6))]

    # ---------- Melt ----------
    # Ice that loses its corners and sinks into water.
    def melting(tall, spread):
        shapes = []
        for x, wide, high, lean in ((-34, 15, 34, -5), (33, 16, 40, 5), (-15, 17, 58, -3), (15, 17, 50, 4), (0, 20, 78, 0)):
            wide, high, foot = wide * spread, high * tall, 46
            whole = [(x - wide * .72, foot), (x - wide * .5 + lean * .4, foot - high * .45), (x - wide * .3 + lean, foot - high * .86), (x + lean, foot - high), (x + wide * .34 + lean, foot - high * .8), (x + wide * .5 + lean * .4, foot - high * .4), (x + wide * .72, foot), (x, foot + 3)]
            lit = [(x - wide * .34 + lean * .4, foot - high * .36), (x - wide * .16 + lean, foot - high * .78), (x + wide * .06 + lean * .8, foot - high * .74), (x - wide * .04 + lean * .4, foot - high * .3)]
            shapes += [shape("water", smooth(whole)), shape("light", smooth(lit))]
        return shapes
    found["melting"] = [melting(1, 1), melting(.72, 1.12), melting(.44, 1.26), melting(.22, 1.4)]

    # ---------- Topple ----------
    # The ground breaks and throws up slabs.
    def slab(x, y, wide, tall, angle):
        whole = [(-wide * .5, tall * .5), (-wide * .56, -tall * .32), (-wide * .16, -tall * .5), (wide * .42, -tall * .4), (wide * .54, tall * .42)]
        return shape("stone", path(placed(whole, x, y, angle))), shape("edge", path(placed([whole[1], whole[2], whole[3], (wide * .3, -tall * .16), (-wide * .34, -tall * .1)], x, y, angle)))
    def rubble(*slabs, chips=()):
        shapes = [one for those in slabs for one in slab(*those)]
        return shapes + ([shape("stone", *[path(placed([(-r, -r * .3), (-r * .1, -r), (r, -r * .4), (r * .5, r * .9), (-r * .6, r * .7)], x, y, a)) for x, y, r, a in chips])] if chips else [])
    found["rubble"] = [
        rubble((-26, 40, 24, 18, -24), (24, 41, 22, 16, 28)),
        rubble((-34, 25, 25, 36, -34), (32, 28, 23, 31, 36), (-3, 38, 27, 22, 6), chips=((-14, 4, 6, 20), (16, 8, 5, 60), (44, 2, 4.4, 10))),
        rubble((-38, 27, 25, 34, -44), (36, 30, 23, 29, 46), (-3, 40, 27, 18, 9), chips=((-22, -20, 6, 80), (20, -16, 5, 120), (48, -10, 4.4, 60), (-46, -6, 4.6, 30))),
        rubble((-40, 37, 24, 24, -56), (38, 39, 22, 20, 58), chips=((-28, -14, 5.6, 140), (24, -8, 5, 180), (47, 8, 4, 110), (-49, 12, 4.4, 80))),
        rubble(chips=((-34, 34, 5.4, 200), (28, 38, 4.8, 240), (-48, 42, 4, 120))),
    ]

    # ---------- Electrocute ----------
    dice = random.Random(3)
    def struck(line, thick, forks):
        """A bolt out of the sky with its forks: (which corner, where to, how thick)."""
        whole = [shape("bolt", *[band([line[at], ((line[at][0] + x) / 2 + 4, (line[at][1] + y) / 2 - 3), (x, y)], lambda share, wide=wide: wide * (1 - share) + .3) for at, x, y, wide in forks])] if forks else []
        core = [shape("core", band(line[:-1], lambda share: thick * .5 * (1.1 - .6 * share)))] if thick > 8 else []
        return whole + [shape("bolt", band(line, lambda share: thick * (1.15 - .8 * share)))] + core
    sky = [(9, -50), (-9, -27), (9, -16), (-9, 8), (7, 18), (0, 48)]
    found["bolt"] = [
        struck(sky, 14, ((1, -30, -6, 7), (2, 29, 4, 7), (3, -27, 28, 6))),
        struck([(x * -.9, y) for x, y in sky], 9, ((2, -26, 6, 6), (3, 24, 26, 5))),
        struck(sky, 5, ()),
    ]
    def arcs(near, far, thick, turn):
        lines = []
        for i in range(6):
            angle = math.tau * i / 6 + turn
            lines.append(zigzag(dice, (math.cos(angle) * near, math.sin(angle) * near), (math.cos(angle) * far, math.sin(angle) * far), 3, 5))
        return [shape("bolt", *[band(line, lambda share: thick * (1.1 - share) + .4) for line in lines])]
    found["arcs"] = [arcs(8, 34, 8, .2), arcs(14, 49, 8, .2), arcs(24, 48, 7, .7), arcs(34, 49, 5, .7)]

    # ---------- Flash Freeze ----------
    def broken(far, size):
        pieces = []
        for i in range(6):
            angle = 60 * i
            pieces.append(path(placed([(-3.4, 0), (-3.4, -9), (-11, -15), (-8, -19), (-3.4, -16), (0, -26), (3.4, -16), (8, -19), (11, -15), (3.4, -9), (3.4, 0)], math.sin(math.radians(angle)) * far, -math.cos(math.radians(angle)) * far, angle, size)))
        return [shape("white", *pieces)]
    found["snow-star"] = [[shape("white", flake(0, 0, 25, 0, .2))], [shape("white", flake(0, 0, 47, 0, .15))], [shape("white", flake(0, 0, 49, 0, .13))], broken(26, .8), broken(35, .5)]

    # ---------- Purify ----------
    # A shaft of light from above.
    def shaft(wide, foot, core):
        outer = [(-wide * .55, -50), (wide * .55, -50), (wide * .8, 34), (foot, 45), (0, 49), (-foot, 45), (-wide * .8, 34)]
        shapes = [shape("gold", path(outer))]
        return shapes + ([shape("light", path([(-core * .55, -50), (core * .55, -50), (core * .8, 36), (0, 43), (-core * .8, 36)]))] if core else [])
    found["shaft"] = [shaft(3, 8, 0), shaft(17, 26, 10), shaft(21, 30, 15), shaft(12, 24, 7), shaft(4, 14, 0)]
    found["gleam"] = [[shape("light", twinkle(0, 0, 26, .2))], [shape("light", twinkle(0, 0, 49, .17), twinkle(0, 0, 24, .3, turn=math.pi / 4))], [shape("light", twinkle(0, 0, 40, .14))], [shape("light", twinkle(0, 0, 18, .16))]]

    # ---------- Devour ----------
    # Jaws that close on whoever stands between them.
    def jaws(open_):
        shapes = []
        for way in (1, -1):
            shift = open_ * 27
            y = lambda value: way * (value - shift)
            arch = [(-46, y(3)), (-44, y(-13)), (-26, y(-22)), (0, y(-25)), (26, y(-22)), (44, y(-13)), (46, y(3)), (24, y(-6)), (0, y(-9)), (-24, y(-6))]
            offs = (-36, -19, 0, 19, 36) if way > 0 else (-27, -9.5, 9.5, 27)
            teeth = [path([(x - 8.5, y(-9 + abs(x) * .16)), (x + 8.5, y(-9 + abs(x) * .16)), (x, y(9.5 + abs(x) * .06))]) for x in offs]
            shapes += [shape("white", *teeth), shape("lid", smooth(arch))]
        return shapes
    found["jaws"] = [jaws(.92), jaws(1), jaws(.5), jaws(0), jaws(.06), jaws(0), jaws(.55)]

    # ---------- Overgrowth ----------
    def thicket(grown):
        shapes = []
        for line, thick, leaves in (
            ([(-30, 48), (-38, 26), (-24, 6), (-34, -16), (-20, -40)], 9, ((.3, -1), (.52, 1), (.74, -1), (1, 0))),
            ([(30, 48), (39, 28), (23, 8), (35, -12), (22, -44)], 9, ((.32, 1), (.55, -1), (.76, 1), (1, 0))),
            ([(-8, 49), (4, 32), (-12, 16), (6, 0), (-4, -16)], 8, ((.4, 1), (.66, -1), (1, 0))),
            ([(12, 49), (-4, 34), (17, 22), (28, 24), (44, 10)], 7, ((.6, 1), (1, 0))),
            ([(-12, 49), (0, 36), (-20, 28), (-32, 32), (-46, 16)], 7, ((.6, -1), (1, 0))),
        ):
            whole = along(line, 8)
            part = whole[:max(4, int(len(whole) * grown))]
            shapes += [shape("bark", band(part, tapered(thick, 1.4))), shape("moss", band([(x - 1, y - 1) for x, y in part[2:-2]], tapered(thick * .4, .4)))]
            for share, side in leaves:
                at = int((len(whole) - 1) * share)
                if at <= len(part) - 1 and grown > .4:
                    (x, y), (px, py) = whole[at], whole[max(0, at - 1)]
                    way = math.degrees(math.atan2(x - px, -(y - py)))
                    full, lit = leaf(x, y, 21 * min(1, grown + .1), 13, way + side * 62)
                    shapes += [shape("leaf", full), shape("moss", lit)]
        return shapes
    found["thicket"] = [thicket(.3), thicket(.62), thicket(1), thicket(1), thicket(.55), thicket(.28)]

    # ---------- Exsanguinate, Blood Harvest ----------
    dice = random.Random(12)
    def torn(near, far, size, count=11):
        dice = random.Random(23)
        return [drop(math.cos(a) * (near + (far - near) * k), math.sin(a) * (near + (far - near) * k), size * (.6 + .6 * k), 2.7, math.degrees(a) - 90)
                for a, k in ((math.tau * (i + dice.random() * .5) / count, dice.random()) for i in range(count))]
    found["torn"] = [
        [shape("dark", star(dice, 11, 34, 14)), shape("blood", star(dice, 9, 23, 10))],
        [shape("dark", star(dice, 13, 47, 18)), shape("blood", star(dice, 11, 36, 14))],
        [shape("blood", *rays(dice, 11, 13, 45, 11), *torn(40, 48, 4.6))],
        [shape("blood", *torn(30, 48, 6))],
        [shape("blood", *torn(40, 52, 4.2))],
    ]
    # One drop on its way to whoever struck, its tail behind it.
    found["bead"] = [[shape("dark", drop(18, 0, 19, 3.2, -90)), shape("blood", drop(20, -2, 11.5, 2.6, -90))]]
    return found


def record(pictures):
    return {"$types": {"battle.stage-drawing": 1, "battle.stage-picture": 1, "battle.stage-shape": 1},
            "pictures": [{"shapes": shapes} for shapes in pictures]}


def main():
    check, wrong = "--check" in sys.argv[1:], []
    os.makedirs(FOLDER, exist_ok=True)
    for name, pictures in (drawings() | acts() | statuses() | reactions()).items():
        text, file = json.dumps(record(pictures), indent=2) + "\n", os.path.join(FOLDER, name + ".json")
        if not check:
            open(file, "w", encoding="utf-8").write(text)
        elif not os.path.exists(file) or open(file, encoding="utf-8").read() != text:
            wrong.append(name)
    if wrong:
        sys.exit("not what draw.py draws: " + ", ".join(wrong))


if __name__ == "__main__":
    main()
