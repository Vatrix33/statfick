"""Wind (GM7 step D2; Docs/Game/Magic.md): its table and its own drawings. All of it is lines: thin, long, open, nearly level, and nothing is filled. No ink line goes round them: each is a light line with
a dark one beside it, so that it is seen before a bright sky, on the grass and by night. Whoever is struck stands in a whirl that narrows upward; whoever is called comes out of one that opens."""
import math

from draw import circle, path, shape
from pattern import RIM, Element, pol

HARM = {"deep": "#1d5f4c", "main": "#8fe0bf", "light": "#f4fffa"}          # the circles' (tools/magic-circles), the dark one darker: no ink line helps it
HELP = {"deep": "#3f8f7a", "main": "#bfeedd", "light": "#ffffff"}          # down in the morning sun

# ---------- the pen ----------


def swept(line, thick, head=.68, least=.1, strip=False, shares=None):
    """A stroke: a line from its tail to its head, thin where it comes from, thickest at `head`, soon thin again; its two edges and how thick it is at each point, and at the most. `strip`: as a strip of
    paper that stands upright, which is as high wherever it turns. `shares`: how far on its way each point is, where they aren't evenly apart."""
    bend, count = math.log(.5) / math.log(head), len(line) - 1
    found = []
    for i, (x, y) in enumerate(line):
        wide, (ax, ay), (bx, by) = thick * max(least, math.sin(math.pi * min(1, shares[i] if shares else i / count) ** bend) ** .8), line[max(i - 1, 0)], line[min(i + 1, count)]
        long = math.hypot(bx - ax, by - ay) or 1
        nx, ny = (0, wide / 2) if strip else ((ay - by) / long * wide / 2, (bx - ax) / long * wide / 2)
        found.append(((x - nx, y - ny), (x + nx, y + ny), wide))
    return found, thick


def gusts(them, bright="light", dark="deep"):
    """Strokes, or pieces of them: the dark line of each, and in it, a little higher, the bright one: so the dark is broader below."""
    whole, lit = [], []
    for points, thick in them:
        whole.append(path([a for a, _, _ in points] + [b for _, b, _ in points[::-1]]))
        # (It ends in a point of its own, before the dark one does.)
        inner = [[(a[0] + (b[0] - a[0]) * k, a[1] + (b[1] - a[1]) * k - thick * .05) for k in ((thick * .2 / w, 1 - thick * .2 / w) if w > thick * .5 else (.5,))] for a, b, w in points]
        bright_ones = [i for i, one in enumerate(inner) if len(one) == 2]
        if len(bright_ones) > 3:
            inner = inner[max(0, bright_ones[0] - 1):bright_ones[-1] + 2]
            lit.append(path([one[0] for one in inner] + [one[1] for one in inner[::-1] if len(one) == 2]))
    return [shape(dark, *whole)] + ([shape(bright, *lit)] if lit else [])


def about(x, y, r, begins, ends, squeeze=RIM, climbs=0.0, every=9.0):
    """A line round x, y from one angle to another (degrees; 90 is toward the viewer), which goes up by `climbs` on the way."""
    count = max(5, round(abs(ends - begins) / every))
    return [(x + math.cos(math.radians(a)) * r, y + math.sin(math.radians(a)) * r * squeeze - climbs * i / count) for i, a in ((i, begins + (ends - begins) * i / count) for i in range(count + 1))]


def level(tail, head, y, wave=0.0, phase=0.0, count=22):
    """A long line, nearly level, from one X to another."""
    return [(tail + (head - tail) * i / count, y + math.sin(phase + 4.4 * i / count) * wave * (1 - .5 * i / count)) for i in range(count + 1)]


def hooked(tail, head, y, r, way=1, turns=.66, wave=0.0, phase=0.0):
    """A long line to the left whose head turns up (`way` 1) or down, back over it, in an open curl of radius r."""
    line = level(tail, head, y, wave, phase)
    (x, y), count = line[-1], max(8, round(turns * 26))
    for i in range(1, count + 1):
        a, far = turns * math.tau * i / count, r * (1 - .42 * i / count)
        line.append((x - math.sin(a) * far * 1.15, y - way * (r - math.cos(a) * far)))
    return line


def wound(halves, a0, a1, at, thick, head=.55, put=None):
    """Adds a strip that runs round something from one angle to another (degrees; 90 is toward the viewer; `at`: where it is, by its angle and the share of its way), cut where it passes from the far
    side to the near one: both ends are as high there. `put`: where a point goes, for what lies. (An end that comes to lie close by such a cut is drawn in to it: what is left there would be a blunt stump.)"""
    a0, a1 = (180 * round(a / 180) if abs(a - 180 * round(a / 180)) < 25 else a for a in (a0, a1))
    angles = sorted({a0 + (a1 - a0) * k / 24 for k in range(25)} | {180 * n for n in range(math.ceil(a0 / 180), math.floor(a1 / 180) + 1)})
    shares = [(a - a0) / (a1 - a0) for a in angles]
    points, _ = swept([at(math.radians(a), s) for a, s in zip(angles, shares)], thick, head, strip=True, shares=shares)
    cuts = [0] + [j for j, a in enumerate(angles) if a % 180 == 0 and 0 < j < len(angles) - 1] + [len(angles) - 1]
    for i, j in zip(cuts, cuts[1:]):
        if j - i > 1:
            halves["near" if math.sin(math.radians((angles[i] + angles[j]) / 2)) > 0 else "far"].append(([(put(*a), put(*b), w) for a, b, w in points[i:j + 1]] if put else points[i:j + 1], thick))


def halved(halves, parts):
    """The strokes of a round, those behind and those before."""
    return [one for half, bright in (("far", "main"), ("near", "light")) if half in parts and halves[half] for one in gusts(halves[half], bright)]


# ---------- the whirl ----------
# Its strokes from the ground up: how high (a share of the whirl's height), how long it runs round (degrees), where it begins, how thick. None is like the next, and none closes.
STROKES = [(.02, 250, 20, 1.0), (.1, 215, 215, .85), (.2, 265, 100, 1.0), (.33, 230, 330, .84), (.48, 270, 180, .95), (.64, 240, 40, .8), (.8, 300, 270, .8), (.96, 260, 130, .66)]


def whirl(turn, high, foot, top, thick, strokes=range(8), ground=39.0, leans=0.0, sways=5.0, lifted=0.0, parts=("far", "near"), opens=1.0, least=0.0, put=None):
    """A whirl of open strokes round what stands on `ground`: so high, so wide at its foot and at its top, turned by `turn`; it narrows soon and is slim above (or opens, where `top` is the wider).
    `lifted`: how much of its foot has let go, a share of its height. `opens`: how much of each stroke is left. `parts`: the halves of its rounds that are drawn: those behind whoever stands in it, and
    those before; of these only what is higher than `least`, a share of its height. `strokes`: which of them it has. `put`: where a point goes, for a whirl that lies."""
    halves = {"far": [], "near": []}
    for share, runs, begins, k in (STROKES[i] for i in strokes):
        if share < lifted:
            continue
        r = top + (foot - top) * (1 - share) ** 1.7 if top < foot else foot + (top - foot) * share ** 1.2
        x, y, a0, low = leans * share + math.sin(share * 5.2 + turn / 90) * sways * share, ground - high * share, begins + turn * (1 + .25 * share), {"far": halves["far"], "near": []}
        wound(low if share < least else halves, a0, a0 + runs * opens, lambda a, s: (x + math.cos(a) * r, y + math.sin(a) * r * RIM - high * .04 * s), thick * k, put=put)
    return halved(halves, parts)


# ---------- feathers ----------


def feather(x, y, long, wide, angle=0.0, bend=.2, edge=.9):
    """A feather with its quill's end at x, y, upward (turned by `angle`, clockwise): the whole of it, dark, with its bare quill below and a dark tip, as a gull's; its two halves, the lit one last. (Light
    to the tip and of one outline it was a leaf.)"""
    c, s = math.cos(math.radians(angle)), math.sin(math.radians(angle))
    put = lambda px, py: (x + px * c - py * s, y + px * s + py * c)
    half = lambda t, k=1.0: k * wide / 2 * min(1, max(0, t - .24) / .12) ** .5 * (1 - max(0, (t - .5) / .5) ** 2.6)
    # (Its barbs stand up toward its tip, and part: once on the one side, twice on the other.)
    def side(way, more, cuts, begins, ends, k):
        corners = []
        for t in sorted({begins, .3, .4, .5, .6, .7, .8, .9, ends} | {cut + d for cut in cuts for d in (-.03, 0, .01)}):
            if begins <= t <= ends:
                far = half(t, k) * (.25 if t in cuts else 1) + more
                corners.append((bend * long * t * t + way * far, -long * t - far * .5))
        return corners
    middle = lambda t: (bend * long * t * t, -long * t)
    rows = (-1, .8, (.55,)), (1, 1.1, (.45, .7))
    whole = [(-edge * .45, 0)] + side(-1, edge, rows[0][2], .24, .97, .8) + [middle(1.06)] + side(1, edge, rows[1][2], .24, .97, 1.1)[::-1] + [(edge * .45, 0)]
    halves = [[(px + way * edge * .35, py) for px, py in map(middle, (.3, .4, .5, .6, .7, .78))] + side(way, 0, cuts, .26, .78, k)[::-1] for way, k, cuts in rows]
    return [path([put(*p) for p in corners]) for corners in (whole, *halves)]


def feathers(them):
    whole, dull, lit = zip(*[feather(*one) for one in them])
    return [shape("deep", *whole), shape("main", *dull), shape("light", *lit)]


# ---------- its own drawings ----------


def own():
    found = {}

    # ---------- the caster ----------
    # Its sign on the ground: no ring that closes, but gusts that run round and leave it.
    def seal(r, turn, thick, runs=1.0):
        them = [(1, 0, 210, 1), (.82, 150, 185, .9), (1.17, 235, 120, .66), (1.14, 45, 90, .6)]
        return gusts([swept(about(0, 0, r * far, turn + a, turn + a + long * runs, 1, every=8), thick * k, .74) for far, a, long, k in them])
    found["seal"] = [seal(14, 0, 5.4, .7), seal(27, 40, 7.4), seal(34, 75, 8.4), seal(35, 105, 8.4), seal(35, 135, 8.4), seal(35.5, 165, 8.4), seal(36.5, 195, 8, .9), seal(38, 222, 6.6, .7), seal(40, 245, 5, .4)]
    # What stands on it: gusts that lift off the ground as they run round, and fly up.
    def rim(tall, turn, half, opens=1.0):
        halves = {"far": [], "near": []}
        for i in range(5):
            wound(halves, turn + 72 * i, turn + 72 * i + 150 * opens, lambda a, s: (math.cos(a) * 37, math.sin(a) * 37 * RIM - tall * (.6 if i % 2 else 1) * s ** 1.4), 3.8, .6)
        return halved(halves, (half,))
    for name, half in (("rim", "near"), ("rim-behind", "far")):
        found[name] = [rim(5, 0, half, .6), rim(12, 50, half), rim(17, 100, half), rim(19, 150, half), rim(20, 200, half), rim(20, 250, half, .8), rim(18, 300, half, .5)]
    # What gathers before the hand: gusts are drawn in from all sides and wind themselves up: one long open turn, empty within.
    def gather(far, r, turn):
        streaks = [swept([pol(far + 16 - 18 * k / 12, a + 100 * k / 12) for k in range(13)], 6.4, .7) for a in (turn + 72 * i for i in range(5))] if far else []
        coil = lambda a, runs, k: [pol(r * k * (1 - .5 * i / 30), a + runs * i / 30) for i in range(31)]
        return (gusts(streaks, "main") if streaks else []) + (gusts([swept(coil(turn, -470, 1), max(5, r * .27), .35), swept(coil(turn + 170, -170, 1.3), max(3.6, r * .18), .4)]) if r else [])
    found["gather"] = [gather(34, 0, 0), gather(28, 9, 36), gather(23, 15, 72), gather(0, 20, 130), gather(0, 25, 200), gather(0, 24, 270)]

    # ---------- what flies ----------
    # A thin crescent, its belly ahead, whose horns are drawn out behind it into long level lines; a smaller one within. (With three lines behind it, it was a rake.)
    def bow(x, high, deep, tails=(0, 0), parts=(-90, 90), wave=0.0):
        """Its line from the lower horn's end round the belly at `x` to the upper one's: so high above and below the middle, so far from belly to horns, its tails so long (the lower, the upper)."""
        at = lambda a: (x + deep * (1 - math.cos(math.radians(a))), math.sin(math.radians(a)) * high - 2)
        lower, upper = tails
        line = [at(a) for a in range(parts[0], parts[1] + 1, 9)]
        tail = lambda way, long: [(x + deep + long * k / 8, way * (high + 2.5 * math.sin(k / 8 * 2.2)) - 2 + math.sin(wave + k * .6) * k * .12) for k in range(1, 9)] if long else []
        return tail(-1, upper)[::-1] + line + tail(1, lower)
    def blade(way):
        return gusts([swept(bow(-28, 13, 15, (30 + way * 3, 46), wave=2 + way), 4.6, .45)], "main") + gusts([swept(bow(-46, 27, 32, (54 - way * 2, 38), wave=way), 7.6, .52)])
    found["bolt"] = [blade(0), blade(1), blade(0), blade(-1)]
    # The great one: a whirl as high as a man, that comes on along the ground.
    found["great"] = [whirl(80 * step, 82, 36, 7, 5.6, range(7), leans=-10) for step in range(4)]
    # What comes down on all: a whirl too, its wide end ahead (to the left).
    found["falls"] = [whirl(80 * step, 80, 38, 9, 6, (0, 2, 3, 5, 6), ground=0, sways=2, put=lambda x, y: (-y - 38, x)) for step in range(4)]

    # ---------- what it does ----------
    # The crescent goes through and parts, and its lines run on past the body, long and level; two turn up at their heads, open.
    def through(tail, head, thick, curl=1.0):
        return gusts([swept(level(tail, head + 12, -24, 1.6, .5), thick * .8), swept(hooked(tail + 6, head + 6, -8, 10 * curl, 1, wave=1.5), thick, .6), swept(level(tail - 4, head - 4, 6, 1.6, 2), thick),
                      swept(hooked(tail + 2, head + 20, 18, 8 * curl, -1, wave=1.2, phase=1), thick * .8, .6)])
    parted = lambda x, off, thick: gusts([swept([(px, py + way * off) for px, py in bow(x, 30, 34, parts=(-90, -12) if way < 0 else (12, 90))], thick, .5) for way in (-1, 1)])
    found["low"] = [through(44, 6, 3.8, .6) + gusts([swept(bow(-14, 30, 34, (24, 16)), 7, .5)]), through(44, -14, 4.6) + parted(-34, 4, 6), through(34, -26, 4.8, 1.1) + parted(-45, 11, 4), through(12, -28, 4.6, 1.1), through(-4, -28, 3.8, .9), through(-6, -32, 3, .75)]
    found["flash"] = [gusts([swept(level(46, -40, -8, 2, 0), 7), swept(level(40, -46, 8, 2, 2), 6)]), gusts([swept(level(26, -46, -12, 2, 1), 6), swept(level(20, -48, 6, 2, 3), 5)]), gusts([swept(level(0, -48, -13, 1, 1), 5), swept(level(-8, -46, 5, 1, 3), 4)])]
    # Where the great whirl closes round the body: its near rounds, that part at once.
    found["breaks"] = [whirl(300, 80, 44, 14, 5, range(5), ground=36, parts=("near",)), whirl(380, 80, 45, 20, 4.2, range(5), ground=36, parts=("near",), opens=.7), whirl(450, 80, 46, 26, 3.4, range(5), ground=36, parts=("near",), opens=.42)]
    # The whirl stands round whoever is struck, grows over the head, lets go of the ground, and winds itself off upward. (Its lower near rounds pass before the legs: `tongues`.)
    turns = lambda more, them: [whirl(*one[:5], least=.4 if one[-1] < .4 else 0, lifted=one[-1], opens=one[-2], **more) for one in them]
    found["high"] = turns({"leans": -5}, [(320, 84, 31, 7, 5, 1, 0), (400, 88, 34, 7, 5, 1, 0), (480, 88, 35, 8, 5, 1, 0), (560, 88, 36, 9, 4.8, 1, .06), (630, 88, 37, 13, 4.4, .85, .15), (690, 88, 39, 20, 3.8, .62, .3), (740, 88, 40, 28, 3.2, .42, .4)])
    found["tongues"] = [whirl(345 + 80 * i, 86, r, 7, t, range(4), leans=-5, parts=("near",), opens=o, lifted=l) for i, (r, t, o, l) in enumerate(((32, 5, 1, 0), (34.5, 5, 1, 0), (35.5, 4.8, 1, 0), (36.5, 4.4, .8, .06), (38, 3.8, .6, .15)))]
    # Gusts run out over the ground (they lie).
    def out_over(r, turn, thick, runs):
        return gusts([swept(about(0, 0, r * far, turn + a, turn + a + long * runs, 1, every=8), thick * k, .7) for far, a, long, k in ((1, 0, 120, 1), (.84, 110, 100, .8), (1.06, 200, 90, .9), (.88, 285, 80, .8))])
    found["ring"] = [out_over(20, 0, 6, 1), out_over(31, 34, 6, 1), out_over(40, 64, 5, .9), out_over(46, 90, 3.8, .6)]

    # At all it runs: long lines along the ground.
    def run(way):
        return gusts([swept(level(50, -30, -26 + way, 2, way), 3.4), swept(level(38, -46, 9 + way, 2.4, 3 + way), 4.2)], "main") + gusts([swept(level(46 + way * 3, -49, -10, 2.6, 1 - way), 5, .74), swept(level(50, -36, 27 - way, 2.2, 2 + way), 4.6)])
    found["run"] = [run(0), run(1), run(0), run(-1)]
    # And through each of them, and on.
    def goes_through(tail, head, thick, curl):
        return gusts([swept(level(tail, head + 8, -30, 2, 1), thick * .8), swept(level(tail - 8, head + 4, 24, 2, 3), thick * .9)], "main") \
            + gusts([swept(hooked(tail + 4, head + 12, -10, 11 * curl, 1, wave=2), thick, .6), swept(hooked(tail, head + 22, 8, 8 * curl, -1, wave=2, phase=2), thick * .9, .6)])
    found["surge"] = [goes_through(48, -6, 5, .7), goes_through(44, -24, 5.4, 1), goes_through(24, -28, 5.4, 1.1), goes_through(2, -30, 4.4, 1), goes_through(-4, -34, 3.4, .75)]
    found["streaks"] = [gusts([swept(level(a, b, 18, 2, i), t), swept(level(a - 8, b + 10, 34, 1.6, 2 + i), t * .8)]) for i, (a, b, t) in enumerate(((50, -20, 7), (48, -46, 7.4), (24, -48, 6.6), (-4, -48, 5)))]
    # At each a whirl that has come down over it: it turns, and lifts again as it winds itself off.
    found["fallen"] = turns({"strokes": (0, 2, 3, 5, 6), "leans": -4}, [(320, 80, 36, 9, 5.8, 1, 0), (400, 80, 39, 9, 5.8, 1, 0), (480, 80, 40, 10, 5.8, 1, 0), (560, 82, 41, 12, 5.4, 1, .06), (630, 85, 42, 17, 4.8, .8, .15), (690, 88, 43, 25, 4, .6, .3), (740, 88, 44, 32, 3.2, .4, .4)])
    # What is left of a miss: lines that run on, each shorter.
    def out(tail, head, thick):
        return gusts([swept(level(tail, head, -14, 2, 0), thick * .8), swept(hooked(tail + 6, head + 8, 3, 9, 1, .6, 2, 1), thick, .6), swept(level(tail - 6, head + 10, 17, 2, 2), thick * .8)])
    found["out"] = [out(42, -24, 8), out(36, -28, 8), out(24, -30, 7), out(10, -32, 6), out(-6, -33, 5)]

    # ---------- help ----------
    # Small feathers come up in a round about the feet, one after another, go round, and rise.
    def candles(lit, long, before, up=0.0, turn=0.0):
        them = []
        for i in range(6):
            a = (90, 270, 30, 210, 150, 330)[i] + turn
            x, y = pol(31, a, RIM)
            if i < lit and (math.sin(math.radians(a)) > 0) == before:
                them.append((x, y - up * (1 if i % 2 else 1.35) - (0 if before else 4), long, long * .3, (-30 if before else 24) + 25 * math.sin(i * 2 + turn / 12), .22))
        return feathers(them)
    for name, before in (("candles", True), ("candles-behind", False)):
        found[name] = [candles(n, long, before, up, 13 * i + 5) for i, (n, long, up) in enumerate(((2, 14, 0), (4, 20, 1), (6, 24, 2), (6, 24, 5), (6, 24, 9), (6, 22, 13), (6, 18, 17), (6, 13, 20)))]
    def rising(step):
        them = []
        for x, begins, long in ((-35, 0, 17), (31, 22, 17), (-31, 46, 16), (41, 62, 17)):
            y = 47 - (begins + step * 13)
            if y > -32:
                them.append((x + math.sin((step + begins) * .9) * 4, y, long * min(1, .5 + (46 - y) / 50), long * .3, math.sin((step + begins) * .9) * 40, .22))
        return feathers(them) if them else []
    found["lights"] = [rising(step) for step in range(7)]
    # Over the hand one feather, upright, and gusts that turn round it.
    def lantern(long, r, turn):
        return (gusts([swept(about(0, 0, r, turn + a, turn + a + 135, 1, every=10), 8) for a in (0, 180)], "main") if r else []) + (feathers([(-long * .1, long * .52, long, long * .3, 6, .18, 1.4)]) if long else [])
    found["lantern"] = [lantern(40, 27, 0), lantern(52, 34, 50), lantern(54, 38, 100), lantern(54, 42, 150), lantern(0, 46, 200)]
    found["wick"] = [lantern(18, 0, 0), lantern(27, 0, 0), lantern(34, 0, 0)]
    found["wick-lit"] = [lantern(34, 0, 0)]
    # Great feathers circle round whoever is helped on two long gusts: the far half of their round behind the back, and the near one, which passes before the hips and leaves chest and face free.
    def circling(turn, long, r, half, up=0.0, count=5):
        halves, them = {"far": [], "near": []}, []
        for begins, runs, off, thick in ((0, 235, 0, 4.4), (165, 170, -9, 3.4)):
            wound(halves, turn + begins - runs, turn + begins, lambda a, s: (math.cos(a) * r, 8 - up + off + math.sin(a) * r * RIM - 5 * s), thick, .75)
        for i in range(count):
            a, off = math.radians(turn + 14 + 360 * i / count), -9 if i % 2 else 0
            if (math.sin(a) > 0) == (half == "near"):
                ahead = math.degrees(math.atan2(math.cos(a) * RIM, -math.sin(a)))
                them.append((math.cos(a) * r + math.sin(a) * long * .4, 4 - up + off + math.sin(a) * r * RIM, long, long * .3, ahead + 90 + (24 if half == "far" else -24) * (1 + .5 * math.sin(i * 2.4)), .2))
        return halved(halves, (half,)) + (feathers(them) if them else [])
    for name, half in (("strong-help", "far"), ("strong-help-before", "near")):
        found[name] = [circling(10 + 25 * step, long, r, half, up) for step, (long, r, up) in enumerate(((15, 24, -7), (23, 29, -7), (27, 31, -6), (27, 30, -5), (28, 31, -3), (27, 31, 0), (19, 34, 4)))]

    # ---------- a call ----------
    # What turns over the hand: gusts round an empty middle.
    def hoop(r, across, turn):
        return gusts([swept([(x * across, y) for x, y in about(0, 0, r * k, turn + a, turn + a + long, 1, every=9)], t, .72) for k, a, long, t in ((1, 0, 210, 9), (.62, 140, 200, 7), (1.3, 220, 130, 6))])
    found["hoop"] = [hoop(20, 1, 0), hoop(30, .86, 50), hoop(34, .6, 100), hoop(34, .86, 150), hoop(34, 1, 200)]
    # A gate in the ground (it lies): the eye of a storm, seen from above. Long gusts run into a dark hole.
    def gate(r, turn, hole=.62):
        arms = [swept([pol(r * (far - (far - hole) * s ** .7), turn + a + long * s) for s in (i / 18 for i in range(19))], r * .17 * k, .72)
                for a, long, far, k in ((0, 200, 1.3, 1), (75, 170, 1.12, .8), (130, 210, 1.32, 1), (200, 160, 1.16, .8), (255, 190, 1.3, .9), (318, 150, 1.1, .8))]
        return [shape("hole", circle(0, 0, r * (hole + .08), steps=30))] + gusts(arms)
    found["gate"] = [gate(12, 0), gate(28, 30), gate(37, 60), gate(38, 90), gate(38, 120), gate(38, 150), gate(38, 180), gate(27, 210), gate(12, 240)]
    # Round it gusts stand up: a low whirl that opens upward.
    for name, half in (("curtain", "near"), ("curtain-behind", "far")):
        found[name] = [whirl(turn, high, 27, 27 + wide, 5, range(5), ground=34, sways=0, parts=(half,), opens=o, lifted=l) for turn, high, wide, o, l in ((0, 16, 2, .7, 0), (70, 50, 10, 1, 0), (140, 76, 20, 1, 0), (210, 82, 23, 1, 0), (280, 82, 25, .9, .08), (340, 82, 28, .7, .2), (390, 82, 30, .45, .3))]
    # The great gate: a whirl behind whoever comes that opens upward, as a storm's does; then it winds itself off, from the ground up.
    found["fingers"] = [whirl(turn, high, foot, top, 3.8, range(n), ground=44, sways=2.5, opens=o, lifted=l) for turn, high, foot, top, n, o, l in
                        ((0, 30, 16, 20, 4, .8, 0), (75, 64, 17, 32, 7, 1, 0), (150, 83, 18, 38, 8, 1, 0), (225, 84, 18, 40, 8, 1, 0), (300, 84, 19, 41, 8, 1, .06), (360, 84, 22, 42, 8, .75, .3), (410, 84, 26, 43, 8, .5, .5))]
    return found


WIND = Element(
    "wind", HARM, HELP, lean="#2c5a4a", hole="#0d2a22", glints=None,
    light=("#27503f", "#bcd9b8", .62), help_light=("#66bd90", "#e0f7d8", .55),
    own=own, ink=False,
    called={"bolt": "crescent", "great": "whirl", "breaks": "closes", "low": "goes-through", "high": "whirl-stands", "run": "lines", "surge": "runs-on", "falls": "whirl-falls", "fallen": "whirl-over", "tongues": "rounds",
            "candles": "feathers", "lights": "rising", "strong-help": "circling", "strong-help-before": "circling-before", "curtain": "gusts", "fingers": "funnel", "gate": "eye", "lantern": "feather-lit", "wick": "down", "wick-lit": "down-lit"},
    measures={"bolt": {"size": .62, "grown": 1.6, "held": -46}, "great": {"size": 1.2, "grown": 3.4, "held": 0, "begins": -.15, "slows": 1.2, "z": 1.05, "stands": 39},
              "falls-down": {"size": 1.9, "held": -10}, "high": {"foot": 41}, "tongues": {"by": 2.522, "foot": 39, "place": (0, 0, 1.05)}, "tongues-many": {"by": 2.65, "foot": 39, "place": (0, 0, .9)},
              "fallen": {"by": 1.25, "foot": 41}, "run": {"by": .85, "place": (.35, .42, .5), "grows": 3.4, "moves": [1.38, .95, 0]}, "streaks": {"by": 1.8, "foot": 40}, "surge": {"foot": 42}, "tongues-beside": {"foot": 48, "by": 2}})
