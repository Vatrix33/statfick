"""Wind (GM7 step D2; Docs/Game/Magic.md): its table and its own drawings. All of it is lines: thin, long, open, nearly level, and nothing is filled. No ink line goes round them: each is a light line with
a dark one beside it, so that it is seen before a bright sky, on the grass and by night. Whoever is struck stands in a whirl that narrows upward; whoever is called comes out of one that opens."""
import math

from draw import circle, path, shape
from pattern import RIM, Element, on_sheet, pol

HARM = {"deep": "#1d5f4c", "main": "#8fe0bf", "light": "#f4fffa"}          # the circles' (tools/magic-circles), the dark one darker: no ink line helps it
HELP = {"deep": "#3f8f7a", "main": "#bfeedd", "light": "#ffffff"}          # down in the morning sun

# ---------- the pen ----------


def swept(line, thick, head=.68, least=.1, strip=False, shares=None, full=.8):
    """A stroke: a line from its tail to its head, thin where it comes from, thickest at `head`, soon thin again; its two edges and how thick it is at each point, and at the most. `strip`: as a strip of
    paper that stands upright, which is as high wherever it turns. `shares`: how far on its way each point is, where they aren't evenly apart. `full`: the less, the longer it is as thick as at its head."""
    bend, count = math.log(.5) / math.log(head), len(line) - 1
    found = []
    for i, (x, y) in enumerate(line):
        wide, (ax, ay), (bx, by) = thick * max(least, math.sin(math.pi * min(1, shares[i] if shares else i / count) ** bend) ** full), line[max(i - 1, 0)], line[min(i + 1, count)]
        long = math.hypot(bx - ax, by - ay) or 1
        nx, ny = (0, wide / 2) if strip else ((ay - by) / long * wide / 2, (bx - ax) / long * wide / 2)
        found.append(((x - nx, y - ny), (x + nx, y + ny), wide))
    return found, thick


def onward(corners):
    """An outline that never goes to a corner and comes straight back from it. Where a strip is cut, the next corner lies a hair beside the cut's end, in one line with it; the game's filling stuck there, and a
    great part of a round was dark. The cut's end stays (the other half goes on there), the corner beside it goes."""
    corners = [(round(x, 1), round(y, 1)) for x, y in corners]
    while len(corners) > 3:
        for i, (x, y) in enumerate(corners):
            (ax, ay), (bx, by) = corners[i - 1], corners[(i + 1) % len(corners)]
            if (x, y) == (ax, ay) or abs((x - ax) * (by - y) - (y - ay) * (bx - x)) < 1e-6 and (x - ax) * (bx - x) + (y - ay) * (by - y) < 0:
                del corners[i - 1 if math.dist((x, y), (ax, ay)) < math.dist((x, y), (bx, by)) else (i + 1) % len(corners)]
                break
        else:
            break
    return corners


def gusts(them, bright="light", dark="deep"):
    """Strokes, or pieces of them: the dark line of each, and in it, a little higher, the bright one: so the dark is broader below."""
    whole, lit = [], []
    for points, thick in them:
        whole.append(path(onward([a for a, _, _ in points] + [b for _, b, _ in points[::-1]])))
        # (It ends in a point of its own, before the dark one does.)
        inner = [[(a[0] + (b[0] - a[0]) * k, a[1] + (b[1] - a[1]) * k - thick * .05) for k in ((thick * .2 / w, 1 - thick * .2 / w) if w > thick * .5 else (.5,))] for a, b, w in points]
        bright_ones = [i for i, one in enumerate(inner) if len(one) == 2]
        if len(bright_ones) > 3:
            inner = inner[max(0, bright_ones[0] - 1):bright_ones[-1] + 2]
            lit.append(path(onward([one[0] for one in inner] + [one[1] for one in inner[::-1] if len(one) == 2])))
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
# Its strokes from the ground up: how high (a share of the whirl's height), how long it runs round (degrees), where it begins, how thick, how wide beside what it would be there. None is like the next, and
# none closes. (Evenly apart and each a little smaller than the last they were a fir's boughs.)
STROKES = [(.02, 265, 20, 1.0, 1), (.10, 200, 215, .72, 1.1), (.22, 285, 100, 1.05, .9), (.33, 230, 330, .78, 1.12), (.48, 300, 190, 1.0, .92), (.58, 215, 45, .66, 1.15), (.76, 320, 280, .9, .95), (.92, 240, 140, .62, 1.35)]


def whirl(turn, high, foot, top, thick, strokes=range(8), ground=39.0, leans=0.0, bends=(0.0, .5, 1.0), sways=5.0, climbs=.09, lifted=0.0, parts=("far", "near"), opens=1.0, least=0.0, most=1.0, put=None):
    """A whirl of open strokes round what stands on `ground`: so high, so wide at its foot and at its top, turned by `turn`; it narrows soon and is slim above (or opens, where `top` is the wider).
    `bends`: how far to the side its upper part hangs, and between which shares of its height it goes over there, as a storm's does.
    `lifted`: how much of its foot has let go, a share of its height. `opens`: how much of each stroke is left. `parts`: the halves of its rounds that are drawn: those behind whoever stands in it, and
    those before; of these only the strokes from `least` to `most`, shares of its height. `strokes`: which of them it has. `put`: where a point goes, for a whirl that lies."""
    halves = {"far": [], "near": []}
    for share, runs, begins, k, wide in (STROKES[i] for i in strokes):
        if share < lifted:
            continue
        r = wide * (top + (foot - top) * (1 - share) ** 1.7 if top < foot else foot + (top - foot) * share ** 1.2)
        over = min(1, max(0, (share - bends[1]) / (bends[2] - bends[1])))
        x, y, a0, low = leans * share + bends[0] * over * over * (3 - 2 * over) + math.sin(share * 5.2 + turn / 90) * sways * share, ground - high * share, begins + turn * (1 + .25 * share), {"far": halves["far"], "near": []}
        wound(halves if least <= share < most else low, a0, a0 + runs * opens, lambda a, s: (x + math.cos(a) * r, y + math.sin(a) * r * RIM - high * climbs * s), thick * k, put=put)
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


# What missed is drawn in the measure of what flew, on a sheet so much larger, its middle there (`measures`, `great-past`).
PAST = (1.3, -24, 0)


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
        return (gusts(streaks, "main") if streaks else []) + (gusts([swept(coil(turn, -470, 1), max(5, r * .33), .35), swept(coil(turn + 170, -170, 1.3), max(3.6, r * .22), .4)]) if r else [])
    found["gather"] = [gather(34, 0, 0), gather(28, 9, 36), gather(23, 15, 72), gather(0, 20, 130), gather(0, 25, 200), gather(0, 24, 270)]

    # ---------- what flies ----------
    # A thin crescent, its belly ahead, thin lines drawn out behind it, longer than it is high: a blow's cut has none. (With horns as long as those lines it was a magnet, with three lines even a rake.)
    def moon(x, high, deep, thick, parts=(-100, 100)):
        """Its belly at `x`, its horns so high above and below the middle and so far behind; `parts`: from which angle to which, downward (one half, as it parts)."""
        return swept([(x + deep * (1 - math.cos(math.radians(a))), math.sin(math.radians(a)) * high - 2) for a in range(parts[0], parts[1] + 1, 8)], thick, .5, full=1.25)
    def blade(way):
        return gusts([swept(level(50, -31 - way, -12, 1.6, way), 5.6), swept(level(46 + way * 2, -16 + way, 8, 1.4, 2 + way), 5)], "main") + gusts([moon(-46, 33, 38, 10.5)])
    found["bolt"] = [blade(0), blade(1), blade(0), blade(-1)]
    # Thrown to the ground: a long line whose head is wound up, and a short one. (Two lines behind a ring were a hare's ears.)
    def thrown(step):
        line = level(50, -20, -19, 2, step)
        line += [(-20 - math.sin(a) * 21 * k * 1.1, 2 - math.cos(a) * 21 * k) for a, k in ((math.radians(450 * i / 32), 1 - .5 * i / 32) for i in range(1, 33))]
        return gusts([swept(level(40 - step * 3, 6, 6, 1.4, 2 + step), 5)], "main") + gusts([swept(line, 8, .6)])
    found["thrown"] = [thrown(step) for step in range(4)]
    # The great one: a whirl as high as a man, that comes on along the ground, its slim end trailing behind: so it is round the legs before anything of it is at the face.
    # Where it misses it finds nothing to close round: its rounds unroll as it passes and run on behind whoever it missed, long level lines, their heads turned up. (Whole, or in pieces of rounds, it stood
    # about the body for a sixth of a second, as if it had struck.)
    def undone(k):
        # (The level ones are gone first, and the heads unwind: curled up to the end, a short line over each, they were fruit with a leaf.)
        them = [(34, 8, 1, 6.6), (21, 0, 0, 6), (9, 9, 1, 6.4), (-4, -6, 0, 5), (-14, 7, -1, 5.4)]
        tail, head, thick, tall = ((24, -34, 1, 1.35), (7, -47, 1, 1.2), (-12, -58, 1, 1.1), (-30, -67, .96, 1), (-43, -73, .88, 1), (-54, -77, .74, 1), (-58, -80, .55, 1))[k]
        found_ = []
        for i, (y, off, way, t) in enumerate(them):
            a, b, y = tail + off, head + off * .8 + 6 * math.sin(i * 2.1), 34 - (34 - y) * tall
            found_.append(swept(hooked(a, b + 9, y, 6.5, way, max(.3, .66 - .06 * k), 1.6, i), t * thick, .6) if way else swept(level(a, b, y, 1.6, i), t * thick))
        return (gusts(found_[1:2] + found_[3:4], "main") if k < 4 else []) + gusts(found_[:1] + found_[2:3] + found_[4:])
    found["great-past"] = [on_sheet(undone(k), *PAST) for k in range(7)]
    found["great"] = [whirl(80 * step, 82, 36, 9, 7, range(7), leans=12, sways=6) for step in range(4)]
    # What comes down on all: a whirl too, its wide end ahead (to the left).
    found["falls"] = [whirl(80 * step, 80, 38, 9, 6.8, (0, 2, 4, 5, 7), ground=0, sways=2, put=lambda x, y: (-y - 38, x)) for step in range(4)]

    # ---------- what it does ----------
    # The crescent goes through and parts, and its lines run on past the body, long and level; two turn up at their heads, open.
    def through(tail, head, thick, curl=1.0):
        return gusts([swept(level(tail, head + 12, -24, 1.6, .5), thick * .8), swept(hooked(tail + 6, head + 6, -8, 10 * curl, 1, wave=1.5), thick, .6), swept(level(tail - 4, head - 4, 6, 1.6, 2), thick),
                      swept(hooked(tail + 2, head + 20, 18, 8 * curl, -1, wave=1.2, phase=1), thick * .8, .6)])
    def parted(x, high, off, thick):
        halves = [(way, moon(x, high, high * 1.1, thick, (-104, -14) if way < 0 else (14, 104))) for way in (-1, 1)]
        return gusts([([((ax, ay + way * off), (bx, by + way * off), w) for (ax, ay), (bx, by), w in them], thick) for way, (them, thick) in halves])
    # (It is parted from the first picture on and grows over three. Whole and at once as high as a man it was the swish of a miss.)
    found["low"] = [through(44, 12, 3.6, .6) + parted(10, 20.5, 2, 6.6), through(44, 2, 4.2, .8) + parted(-3, 23, 5, 7.2), through(43, -8, 4.6) + parted(-17, 26, 9, 7.2), through(38, -18, 4.7, 1.05) + parted(-30, 29, 13, 5.8), through(30, -25, 4.8, 1.1) + parted(-40, 31, 17, 4),
                    through(18, -28, 4.6, 1.1), through(6, -28, 4.2, 1), through(-4, -29, 3.6, .9), through(-7, -32, 3, .75)]
    found["flash"] = [gusts([swept(level(46, -40, -8, 2, 0), 7), swept(level(40, -46, 8, 2, 2), 6)]), gusts([swept(level(26, -46, -12, 2, 1), 6), swept(level(20, -48, 6, 2, 3), 5)]), gusts([swept(level(0, -48, -13, 1, 1), 5), swept(level(-8, -46, 5, 1, 3), 4)])]
    # The whirl stands round whoever is struck and turns. Over the chest it bends away from whoever sent it, so face and number stay free (and a straight one, green and slim above, was a fir hung with
    # garlands); then it lets go of the ground and winds itself off upward. Its near rounds no higher than the hips pass before the legs, a drawing of their own (`-before`), in the same place and size: so
    # they go on where the far ones end. (Those before the chest were bands across face and throat.)
    HIPS = .4
    def stands(them, near=False, **more):
        return [whirl(*one, opens=o, lifted=l, bends=(far, *more["over"]), least=0 if near else HIPS, most=HIPS if near else 1, parts=("near",) if near else ("far", "near"), **{key: value for key, value in more.items() if key != "over"}) for *one, o, l, far in them]
    high = [(320, 88, 31, 9, 6.4, 1, 0, -19), (400, 87, 34, 9, 6.4, 1, 0, -25), (480, 86, 35, 9, 6.4, 1, 0, -27), (560, 86, 36, 9.5, 6.1, 1, .06, -27), (630, 86, 37, 11, 5.5, .85, .15, -27), (690, 86, 39, 13, 4.6, .62, .3, -27), (740, 86, 40, 14, 3.8, .42, .4, -25)]
    found["high"], found["high-before"] = stands(high, over=(.33, .57), sways=5), stands(high[:6], True, over=(.33, .57), sways=5)
    # Where one missed it dies on the ground: two rounds of it, lower and lower.
    found["tongues"] = [whirl(320 + 80 * i, tall, r, r - 6, 6.4, range(3), opens=o) for i, (tall, r, o) in enumerate(((70, 30, 1), (56, 34, 1), (40, 37, .8), (26, 40, .5)))]
    # Gusts run out over the ground (they lie).
    def out_over(r, turn, thick, runs):
        return gusts([swept(about(0, 0, r * far, turn + a, turn + a + long * runs, 1, every=8), thick * k, .7) for far, a, long, k in ((1, 0, 120, 1), (.84, 110, 100, .8), (1.06, 200, 90, .9), (.88, 285, 80, .8))])
    found["ring"] = [out_over(20, 0, 6, 1), out_over(31, 34, 6, 1), out_over(40, 64, 5, .9), out_over(46, 90, 3.8, .6)]

    # At all it runs: long lines along the ground.
    def run(way):
        return gusts([swept(level(50, -28, -22 + way, 2, way), 5.6)], "main") + gusts([swept(level(46 + way * 3, -49, -3, 2.6, 1 - way), 7.4, .74), swept(level(50, -36, 21 - way, 2.2, 2 + way), 6.2)])
    found["run"] = [run(0), run(1), run(0), run(-1)]
    # And through each of them, and on.
    def goes_through(tail, head, thick, curl, below=True):
        """`below`: with the line under the lower hook. (The last ones are as short as a dot there: it was a question mark.)"""
        return gusts([swept(level(tail, head + 8, -30, 2, 1), thick * .8)] + ([swept(level(tail - 8, head + 4, 24, 2, 3), thick * .9)] if below else []), "main") \
            + gusts([swept(hooked(tail + 4, head + 12, -10, 11 * curl, 1, wave=2), thick, .6), swept(hooked(tail, head + 22, 8, 8 * curl, -1, wave=2, phase=2), thick * .9, .6)])
    found["surge"] = [goes_through(46, -6, 6.4, .7), goes_through(44, -24, 7, 1), goes_through(24, -28, 7, 1.1), goes_through(2, -30, 5.6, 1), goes_through(-4, -34, 4.2, .75, False)]
    found["streaks"] = [gusts([swept(level(a, b, 18, 2, i), t), swept(level(a - 8, b + 10, 34, 1.6, 2 + i), t * .8)]) for i, (a, b, t) in enumerate(((50, -20, 7), (48, -46, 7.4), (24, -48, 6.6), (-4, -48, 5)))]
    # At each a whirl that has come down over it: it turns, and lifts again as it winds itself off.
    fallen = [(320, 80, 36, 10, 6.8, 1, 0, -17), (400, 80, 39, 10, 6.8, 1, 0, -23), (480, 80, 40, 10, 6.8, 1, 0, -25), (560, 82, 41, 11, 6.4, 1, .06, -26), (630, 85, 42, 13, 5.6, .8, .15, -26), (690, 86, 43, 16, 4.6, .6, .3, -26), (740, 86, 44, 19, 3.8, .4, .4, -26)]
    found["fallen"], found["fallen-before"] = (stands(them, near, strokes=(0, 2, 4, 5, 7), over=(.4, .7), sways=5) for near, them in ((False, fallen), (True, fallen[:5])))
    # What is left of a miss: lines that run on, each shorter.
    def out(tail, head, thick):
        return gusts([swept(level(tail, head + 16, -23, 2, 0), thick * .8), swept(hooked(tail + 6, head + 8, 6, 13, 1, .7, 2, 1), thick, .6), swept(level(tail - 6, head + 10, 22, 2, 2), thick * .8)])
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
    # Three great feathers, slim, go round whoever is helped, from the ankles up to the belt, on two long gusts. (Five, as high as the shoulders, lay behind the number and before the arm, a heap of pale ones;
    # on one level round they were a heap on either side, where all are seen from their ends.)
    def circling(step, long, half, opens=1.0, thin=1.0):
        r, climbs, halves, them = 36, 20, {"far": [], "near": []}, []
        at = lambda t: (math.cos(math.tau * t) * r, 38 - climbs * t + math.sin(math.tau * t) * r * RIM)
        for begins, runs, off, thick in ((.1, .8, 5, 6), (.95, .7, 5, 5)):
            t0 = begins + step * .075
            wound(halves, 360 * t0, 360 * (t0 + runs * opens), lambda a, s: (at(a / math.tau)[0], at(a / math.tau)[1] + off), thick * thin, .7)
        for i in range(3):
            t = .1 + i * .62 + step * .075
            (x0, y0), (x1, y1) = at(t - .02), at(t + .02)
            short = max(.7, math.hypot(x1 - x0, y1 - y0) / (math.tau * r * .04))                  # (Seen from its end it is shorter.)
            if (t % 1 < .5) == (half == "near"):
                ahead = math.degrees(math.atan2(y1 - y0, x1 - x0))
                x, y, lean, size = *at(t), ahead + 90 - (14 if half == "near" else 22) + 6 * math.sin(i * 2.4), long * short
                them.append((x - math.sin(math.radians(lean)) * size / 2, y + math.cos(math.radians(lean)) * size / 2, size, size * .21, lean, .16))          # (It lies on its way with its middle.)
        return halved(halves, (half,)) + (feathers(them) if them else [])
    for name, half in (("strong-help", "far"), ("strong-help-before", "near")):
        found[name] = [circling(step, long, half, *more) for step, (long, *more) in enumerate(((27, .9), (36, .95), (46, 1), (47, 1), (46, .95, .9), (40, .7, .75), (25, .45, .55)))]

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
    # The great gate: a whirl behind whoever comes that opens upward, as a storm's does; then it winds itself off, from the ground up. It bends away from the enemy: whoever called mostly stands on that side,
    # a little behind. (Straight, and higher, its uppermost round was a loop about their head and throat.)
    found["fingers"] = [whirl(turn, high, foot, top, 5.4, range(n), ground=44, bends=(far, 0, 1), sways=2, opens=o, lifted=l) for turn, high, foot, top, n, o, l, far in
                        ((0, 28, 16, 18, 4, .8, 0, -6), (75, 56, 17, 20, 7, 1, 0, -14), (150, 70, 18, 21, 8, 1, 0, -21), (225, 72, 18, 21.5, 8, 1, 0, -22), (300, 72, 19, 22, 8, 1, .06, -22), (360, 72, 21, 22, 8, .75, .3, -22), (410, 72, 23, 22, 8, .5, .5, -22))]
    return found


WIND = Element(
    "wind", HARM, HELP, lean="#2c5a4a", hole="#0d2a22", glints=None,
    light=("#2f6054", "#bde3b5", .62), help_light=("#66bd90", "#e0f7d8", .55),
    own=own, ink=False,
    called={"bolt": "crescent", "great": "whirl", "low": "goes-through", "high": "whirl-stands", "run": "lines", "surge": "runs-on", "falls": "whirl-falls", "fallen": "whirl-over", "tongues": "rounds",
            "candles": "feathers", "lights": "rising", "strong-help": "circling", "curtain": "gusts", "fingers": "funnel", "great-past": "whirl-undone", "gate": "eye", "lantern": "feather-lit", "wick": "down", "wick-lit": "down-lit"},
    measures={"bolt": {"size": .62, "grown": 1.6, "held": -46}, "great": {"size": 1.2, "grown": 3.4, "held": 0, "begins": -.15, "slows": 1.2, "z": 1.05, "stands": 39},
              "great-past": {"sheet": PAST[0], "off": PAST[1:], "every": .05}, "strong-help": {"place": (0, .86, -.5)}, "dust": None, "breaks": None, "breaks-many": None, "low": {"every": .04}, "candles-high": None, "rim": {"joined": True}, "curtain": {"joined": True}, "falls-down": {"size": 1.9, "held": -10}, "high": {"foot": 41},
              "fallen": {"by": 1.25, "foot": 41}, "run": {"by": .85, "place": (.35, .42, .5), "grows": 3.4, "moves": [1.38, .95, 0]}, "streaks": {"by": 1.8, "foot": 40}, "surge": {"foot": 42}, "tongues-beside": {"foot": 46, "by": 1.5}})
