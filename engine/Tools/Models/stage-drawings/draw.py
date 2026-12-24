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
    # The way a blade went, as light: thin.
    found["arc"] = [
        [shape("shade", stroke(at, r, -72, -8, 9, .8)), shape("paper", stroke(at, r + 1, -64, -8, 4, .84))],
        [shape("shade", stroke(at, r, -72, 58, 12, .7)), shape("paper", stroke(at, r + 1.5, -60, 57, 6, .72))],
        [shape("shade", stroke(at, r, -30, 62, 9, .7)), shape("paper", stroke(at, r + 1, -18, 61, 4, .72))],
        [shape("shade", stroke(at, r, 14, 63, 5, .6))],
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

    # A blow's force running outward, as light: a ring that grows thinner.
    found["wave"] = [[shape("ring", *ring(radius, thick))] for radius, thick in ((16, 5), (28, 4.2), (37, 3.2), (43.5, 2.1), (48, 1.1))]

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


def record(pictures):
    return {"$types": {"battle.stage-drawing": 1, "battle.stage-picture": 1, "battle.stage-shape": 1},
            "pictures": [{"shapes": shapes} for shapes in pictures]}


def main():
    check, wrong = "--check" in sys.argv[1:], []
    os.makedirs(FOLDER, exist_ok=True)
    for name, pictures in drawings().items():
        text, file = json.dumps(record(pictures), indent=2) + "\n", os.path.join(FOLDER, name + ".json")
        if not check:
            open(file, "w", encoding="utf-8").write(text)
        elif not os.path.exists(file) or open(file, encoding="utf-8").read() != text:
            wrong.append(name)
    if wrong:
        sys.exit("not what draw.py draws: " + ", ".join(wrong))


if __name__ == "__main__":
    main()
