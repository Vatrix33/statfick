"""Basic (GM7 step D2; Docs/Game/Magic.md): its table and its own drawings. Steel blue (GM7-27), and nothing of it is bent: cut gems, flat panes, and signs of straight strokes."""
import math

from draw import circle, path, placed, ring, shape
from pattern import RIM, Element, pol

HARM = {"deep": "#3f647c", "main": "#8fb8d2", "light": "#f1f8fc"}          # Exposed's and the circles' (tools/magic-circles), a little deeper below
HELP = {"deep": "#6d93aa", "main": "#c4dcea", "light": "#ffffff"}          # silver

# ---------- the pen ----------


def gem(x, y, long, wide, angle=0.0, curl=0.0):
    """A cut stone that stands on its point at x, y: broad at a good third of its length, its tip a little aside (`curl`)."""
    half, aside = min(wide / 2, long * .34), curl * long * .22
    return path(placed([(0, 0), (-half, -long * .38), (aside, -long), (half, -long * .38)], x, y, angle))


def brilliant(x, y, r):
    """A small stone seen from the side: its table above, its point below."""
    return path([(x - r * .62, y - r * 1.05), (x + r * .62, y - r * 1.05), (x + r * 1.16, y - r * .38), (x, y + r * 1.3), (x - r * 1.16, y - r * .38)])


def cut(count, inner, outer, curl=.3, turn=0.0, uneven=.8, middle=(0, 0), squeeze=1.0):
    """A round of points in one outline of straight lines."""
    corners, step = [], 360 / count
    for i in range(count):
        a = turn + i * step
        corners += [pol(inner, a), pol(outer * (1 if i % 2 == 0 else (1 + uneven) / 2), a + step / 2)]
    return path([(middle[0] + x, middle[1] + y * squeeze) for x, y in corners])


def star7(x, y, r, turn, inner=.46, squeeze=1.0, long=()):
    """A star of seven points about x, y; `long`: by how much each is longer."""
    corners = []
    for i in range(7):
        a = turn + 360 / 7 * i
        corners += [pol(r * (long[i] if long else 1), a), pol(r * inner, a + 180 / 7)]
    return path([(x + px, y + py * squeeze) for px, py in corners])


# The signs of its runes: lines that join, by their points and which of them are joined. (Made up: no letters of any people, and none that could be read as a letter or a figure, from
# either side: a 7 beside whoever was struck was taken for the damage; a great Y was a Y, a stem with two arms a man, and N and X stood over a number. No hooks that turn, nor any other
# sign that has been a badge of hatred.)
SIGNS = [
    ([(0, 46), (0, 10), (0, -24), (0, -46), (-22, -12), (22, -36), (22, 34)], [(0, 1), (1, 2), (2, 3), (2, 4), (2, 5), (1, 6)]),
    ([(0, 46), (0, 17), (0, -17), (0, -46), (-24, 5), (24, 29), (-24, -29), (24, -5)], [(0, 1), (1, 2), (2, 3), (1, 4), (1, 5), (2, 6), (2, 7)]),
    ([(0, -46), (0, -4), (-22, -4), (22, -4), (-22, 44), (22, 44)], [(0, 1), (1, 2), (1, 3), (2, 4), (3, 5)]),
    ([(0, 46), (0, 18), (0, -18), (0, -46), (-22, 2), (22, 34), (22, -36)], [(0, 1), (1, 2), (2, 3), (1, 4), (1, 5), (2, 6)]),
]


def strokes(points, joined, thick):
    """The outline of joined lines, so thick: once round them, a corner where two meet, square ends."""
    near = {i: [b if a == i else a for a, b in joined if i in (a, b)] for i in range(len(points))}
    angle = lambda a, b: math.atan2(points[b][1] - points[a][1], points[b][0] - points[a][0])
    start = next(i for i in near if len(near[i]) == 1)
    at, to, corners = start, near[start][0], []
    while True:
        # From `at` to `to`; there on along the next line to the left.
        came = angle(to, at)
        on = min(near[to], key=lambda c: ((angle(to, c) - came) % math.tau) or math.tau)
        x, y, h = *points[to], thick / 2
        side = lambda a: (math.cos(a + math.pi / 2) * h, math.sin(a + math.pi / 2) * h)
        if on == at:
            (sx, sy), (dx, dy) = side(came), (-math.cos(came) * h, -math.sin(came) * h)
            corners += [(x + sx + dx, y + sy + dy), (x - sx + dx, y - sy + dy)]
        else:
            # The corner between the two lines' near sides.
            goes = angle(to, on)
            half = ((goes - came) % math.tau) / 2
            far = h / max(.62, math.sin(half))
            corners.append((x + math.cos(came + half) * far, y + math.sin(came + half) * far))
        at, to = to, on
        if (at, to) == (start, near[start][0]):
            return corners


def rune(kind, x, y, tall, thick, angle=0.0, wide=1.0):
    """One of the signs, `tall` high about x, y."""
    points, joined = SIGNS[kind % len(SIGNS)]
    k = tall / 92
    return path(placed(strokes([(px * k * wide, py * k) for px, py in points], joined, thick), x, y, angle))


def tablets(them, now=0):
    """Its runes: dark panes with a pale edge, each x, y, tall, lean, kind, and a sign in them; the one that is lit (`now`) has a white one. (The signs alone, in strokes, were a fence where two
    stood behind each other, and a sign alone was a cactus.)"""
    six = lambda x, y, tall, lean, by: path(placed([(px * (tall * .33 - by), py * (tall * .5 - by * 1.25)) for px, py in ((0, -1), (1, -.58), (1, .58), (0, 1), (-1, .58), (-1, -.58))], x, y, lean))
    signs = [rune(kind, x, y, tall * .5, max(min(3.4, tall * .14), tall * .1), lean, tall * .5 / 46 * .5 + .62) for x, y, tall, lean, kind in them]
    shapes = [shape("main", *[six(x, y, tall, lean, 0) for x, y, tall, lean, _ in them]), shape("deep", *[six(x, y, tall, lean, 1.6 + tall * .045) for x, y, tall, lean, _ in them])]
    dim, lit = [one for i, one in enumerate(signs) if now not in (i, "all")], [one for i, one in enumerate(signs) if now in (i, "all")]
    return shapes + ([shape("main", *dim)] if dim else []) + ([shape("light", *lit)] if lit else [])


def splinter(x, y, long, wide, angle=0.0, aside=.0):
    """A shard of glass from x, y upward: broad at a quarter of its length, one side longer than the other."""
    return placed([(0, 0), (-wide * .5, -long * .24), (aside * wide, -long), (wide * .5, -long * .36)], x, y, angle)


def faceted(them, faces=3):
    """Shards that lie about, each x, y, long, wide, angle: a dark rim, and in it two faces, one in the light (3); smaller ones have no rim (2), the smallest are of one colour (1): more
    were a knot of ink."""
    def halves(x, y, long, wide, angle, k, up):
        corners = splinter(0, 0, long, wide)
        mx, my = (sum(c[i] for c in corners) / 4 for i in (0, 1))
        a, b, c, d = ((mx + (px - mx) * k, my + (py - my) * up) for px, py in corners)
        return path(placed([a, b, c], x, y, angle)), path(placed([a, c, d], x, y, angle))
    whole = [path(splinter(*one)) for one in them]
    if faces == 1:
        return [shape("main", *whole)]
    if faces == 2:
        return [shape("main", *whole), shape("light", *[halves(*one, 1, 1)[1] for one in them])]
    inner = [halves(*one, .7, .8) for one in them]
    return [shape("deep", *whole), shape("main", *[one for one, _ in inner]), shape("light", *[other for _, other in inner])]


# ---------- its own drawings ----------


def own():
    found = {}

    # ---------- the caster ----------
    # What gathers: stones drawn in to one that grows, seen from above: its table, and the facets round it.
    def stone(r, turn):
        eight = lambda far, off=0: [pol(far, turn + off + 45 * i) for i in range(8)]
        return [shape("deep", path(eight(r * 1.24))), shape("main", path([at for pair in zip(eight(r * .98), eight(r * .74, 22.5)) for at in pair])), shape("light", path(eight(r * .5, 22.5)))]
    def gather(far, r, turn):
        shapes = [shape("main", *[gem(*pol(far, a), 17, 9, a + 90 + 62) for a in (turn + 72 * i for i in range(5))])] if far else []
        return shapes + ([shape("light", path([pol(r, 45 * i) for i in range(8)]))] if 0 < r < 12 else stone(r, turn) if r else [])
    found["gather"] = [gather(34, 0, 0), gather(28, 9, 36), gather(22, 15, 72), gather(0, 20, 100), gather(0, 25, 118), gather(0, 22, 136)]

    # ---------- what flies ----------
    # A star of seven points that turns, three straight streaks behind it.
    def streaks(k, w, way, x=-8):
        return [gem(x, y, long * k, wide * w, 90 + lean) for y, long, wide, lean in ((-12, 46 + way * 5, 11, -5), (12, 48 - way * 5, 11, 5), (0, 56, 13, 0))]
    def bolt(turn, way):
        at = (-19, 0)
        # (Of two colours: at the hand it is small, and a third within them was a knot of ink.)
        return [shape("main", *streaks(1, 1, way)), shape("deep", star7(*at, 31, turn)), shape("light", star7(*at, 19, turn, .52))]
    found["bolt"] = [bolt(0, 1), bolt(13, -.4), bolt(26, .4), bolt(39, -1)]
    # The great one: a lance, a broad head and a long shaft, three signs in it that are lit in turn.
    def lance(step):
        side = lambda by: [(-28 + by * .5, -15.5 + by * 1.35), (-14 - by * .6, -8.6 + by), (45 - by, -8.6 + by), (50 - by * 1.4, 0)]
        blade = lambda by: path([(-50 + by * 2.4, 0), *side(by), *[(x, -y) for x, y in side(by)[2::-1]]])
        signs = [rune(kind, x, 0, 10.8, 3.1, 0, 1.25) for kind, x in ((1, -5), (3, 12), (0, 29))]
        now = (step * 2) % 3
        return [shape("main", blade(0)), shape("deep", blade(2.9)), shape("main", *[one for i, one in enumerate(signs) if i != now]), shape("light", signs[now], path([(-42.5, 0), (-28, -7), (-19, 0), (-28, 7)]))]
    found["great"] = [lance(step) for step in range(4)]
    # What falls on all: a greater star, and one broad straight trail behind it.
    def comet(turn, way):
        at = (-19, 0)
        trail = lambda k, end: path([(-14, -23 * k), (end * .45, (-15 + way) * k), (end, way * 1.5), (end * .45, (15 + way) * k), (-14, 23 * k)])
        return [shape("deep", trail(1, 50)), shape("main", trail(.66, 40)), shape("light", trail(.3, 27)), shape("deep", star7(*at, 31, turn, .56)), shape("main", star7(*at, 24, turn, .56)), shape("light", star7(*at, 14.5, turn, .6))]
    found["falls"] = [comet(0, 1), comet(13, -.6), comet(26, .6), comet(39, -1)]

    # ---------- what it does ----------
    # The star breaks on the body, and its points fly on past it, each a shard of its own.
    # (Its fourth point is the one that looks away.)
    def struck(r, turn, long):
        return [shape("deep", star7(20, 0, r, turn, .44, 1, long)), shape("main", star7(20, 0, r * .7, turn, .44, 1, long)), shape("light", star7(20, 0, r * .4, turn, .5))]
    def points(near, k, them=((0, 40, 19), (34, 34, 17), (-31, 34, 17), (68, 24, 14), (-64, 23, 14))):
        """They fly from where it was struck, each its own way: how far aside, how long and wide."""
        return [(20 - math.cos(math.radians(lean)) * near, -math.sin(math.radians(lean)) * near, long * k, wide * k, -90 + lean) for lean, long, wide in them]
    found["low"] = [struck(27, 26, (.8, .9, 1.25, 1.4, 1.25, .9, .8)), faceted(points(5, 1.12)) + [shape("light", star7(20, 0, 13, 26))], faceted(points(17, 1.08)), faceted(points(31, .86)[:3] + points(26, .7)[3:]),
                    faceted(points(46, .56)[:3], 1), faceted(points(56, .34)[:3], 1)]
    # Where the lance bursts, before the body: as large as it came, and gone from the face in the second picture.
    def burst(near, long, wide, turn, count=9, faces=2):
        them = [(turn + 360 * i / count, 1 if i % 2 else .7) for i in range(count)]
        return faceted([(*pol(near, a), long * far, wide, a + 90) for a, far in them], faces)
    found["breaks"] = [[shape("deep", cut(9, 21, 44, turn=0, squeeze=.86)), shape("main", cut(9, 15, 31, turn=0, squeeze=.86)), shape("light", cut(9, 9, 18, turn=0, squeeze=.86))], burst(27, 23, 11, 20), burst(38, 12, 8, 40, 7, 1)]
    # The lance's own shards: tall ones behind the body, all to the far side and up, that part and fly on, and between them its three signs, each on a pane of its own: without them it was ice.
    # (Of unlike length and not in a round: evenly fanned they were a flower.)
    ALL = [(97, 52, 15), (63, 60, 17), (28, 60, 17), (-8, 54, 15), (-28, 38, 12)]
    PANES = [(81, 39, 27, 1), (46, 44, 31, 3), (11, 40, 27, 0)]
    def fan(near, k, them=ALL, faces=3, spread=1.0, panes=0.0, out=0.0):
        way = lambda lean, far: (17 - math.cos(math.radians(lean)) * far, 10 - math.sin(math.radians(lean)) * far)
        shards = faceted([(*way(lean, near + i % 2 * 5), long * k * (1 - max(0, near - 12) / 90), wide * spread, -90 + lean) for i, (lean, long, wide) in enumerate(them)], faces)
        return shards + (tablets([(*way(lean, far * (.55 + .45 * min(1, panes)) + out), tall * panes, (45 - lean) * .3, kind) for lean, far, tall, kind in PANES], "all") if panes else [])
    found["high"] = [fan(1, .66, spread=.9, panes=.75), fan(3, .9, panes=.95), fan(5, .94, panes=1.05), fan(10, .86, spread=.95, panes=1, out=4), fan(20, .7, ALL[:4], spread=.86, panes=.85, out=8), fan(33, .5, ALL[:3], spread=.7, panes=.76, out=9), fan(44, .3, ALL[:3], 1, .5)]
    # The star that fell breaks as the one that flew: its points fly apart, up and to both sides, clear of the ground from the start. (Shards that stood in the ground were ice.)
    def thrown(near, k, faces=2):
        them = [(-78, 28, 17, .66), (-43, 42, 20, .9), (-14, 38, 18, 1), (16, 44, 20, 1), (46, 40, 20, .9), (80, 29, 17, .66)]
        return faceted([(math.sin(math.radians(lean)) * near * far, 42 - math.cos(math.radians(lean)) * near * far, long * k, wide * min(1, k + .2), lean) for lean, long, wide, far in them], faces)
    found["fallen"] = [thrown(7, .85), thrown(15, 1), thrown(22, 1), thrown(30, .86), thrown(40, .6), thrown(47, .38, 1), thrown(52, .22, 1)]
    # Runes that light up one after another along the ground, the newest ahead, the tallest and the brightest; behind them only stones that go out.
    def row(step):
        them = [(-28, 48), (6, 36)]
        stones = [gem(x, 46, tall * (1 if (i + step) % 2 else .8), 9, lean) for i, (x, tall, lean) in enumerate(((29, 21, 12), (42, 14, 18)))]
        return tablets([(x, 46 - tall / 2, tall, 0, i + step) for i, (x, tall) in enumerate(them)]) + [shape("main", *stones)]
    found["run"] = [row(0), row(1), row(2), row(3)]
    # The rune that flares up at each, behind the body on the far side, where the row ran to, and shards that break from the ground on the near one. It rises and is gone.
    def rises(tall, up, thick=1.0, faces=3):
        return tablets([(-21, 45 - up - tall / 2, tall, -8, 1)]) + faceted([(x, 45 - up * .7, tall * high, 13 * thick, lean) for x, high, lean in ((15, .72, 14), (29, .5, 30))], faces)
    found["surge"] = [rises(28, 0, .7, 1), rises(70, 0), rises(76, 1), rises(66, 14, .9), [shape("main", *[gem(-21 + x, 6 - y, 17, 9, lean) for x, y, lean in ((-9, 0, -30), (8, 5, 20), (-2, 22, -4))])]]
    # Shards before the legs, low.
    def stand(tall, spread, up=0.0, faces=2):
        return faceted([(x * spread, 46 - up, tall * high, 15 if faces == 2 else 9, lean) for x, high, lean in ((-20, .72, -24), (0, 1, 3), (20, .78, 22))], faces)
    found["tongues"] = [stand(38, .8, 0, 1), stand(66, .95), stand(74, .95), stand(52, 1, 22), stand(24, 1.15, 50, 1)]

    # ---------- help ----------
    # A dome of flat panes that stands on the ground behind whoever is helped: three-cornered ones, set in from the ground up, bright by turns, that part and rise. (It is seen from above: its
    # rounds are higher in the middle. With a straight foot, half a metre up, it was a glass house that hung in the air.)
    # (Those behind the head are never white: the number is read before them.)
    def dome(storeys, turn, apart=0.0, bright=3):
        r, foot = 46, 45
        at = lambda up, across: (math.sin(math.radians(across)) * math.cos(math.radians(up)) * r, foot - math.sin(math.radians(up)) * r * 1.98 - math.cos(math.radians(across)) * math.cos(math.radians(up)) * 9)
        # (The corners of each storey, every other one half a pane aside; the last is the top.)
        rows = [[at(0, a) for a in (-90, -45, 0, 45, 90)], [at(32, a) for a in (-78, -26, 26, 78)], [at(60, a) for a in (-72, 0, 72)], [at(90, 0)]]
        faces = [[] for _ in range(3)]
        for storey, (low, high) in enumerate(zip(rows, rows[1:])):
            for i in range(len(low) - 1):
                faces[storey].append((low[i], low[i + 1], high[min(i, len(high) - 1)]))
            for i in range(len(high) - 1):
                faces[storey].append((high[i], high[i + 1], low[i + 1]))
        rims, dim, glass = [], [], []
        for storey in range(*storeys):
            for i, corners in enumerate(faces[storey]):
                mx, my = (sum(c[k] for c in corners) / 3 for k in (0, 1))
                out = lambda k: path([(mx * (1 + apart * .12) + (x - mx) * k, my - apart * 9 + (y - my) * k) for x, y in corners])
                rims.append(out(1 - apart * .45))
                (glass if (i * 2 + storey + turn) % bright == 0 and (storey == 0 or abs(mx) > 14) else dim).append(out(.66 - apart * .4))
        return [shape("deep", *rims)] + ([shape("main", *dim)] if dim else []) + ([shape("light", *glass)] if glass else [])
    found["strong-help"] = [dome((0, 1), 0, 0, 1), dome((0, 2), 1), dome((0, 3), 0), dome((0, 3), 1), dome((0, 3), 2), dome((0, 3), 0, .35), dome((1, 3), 0, .8, 1)]

    # ---------- a call ----------
    # A gate in the ground (it lies): a star of seven points round a dark hole.
    def gate(r, turn):
        return [shape("deep", star7(0, 0, r * 1.28, turn, .8)), shape("light", star7(0, 0, r * 1.04, turn, .86)), shape("hole", circle(0, 0, r * .8, steps=28))]
    found["gate"] = [gate(12, 0), gate(28, 6), gate(37, 12), gate(38, 18), gate(38, 24), gate(38, 30), gate(38, 36), gate(27, 42), gate(12, 48)]
    # Stones that stand up round it, slabs with slanting heads, and sink again: those before and those behind whoever comes.
    def stones(tall, step, before):
        slabs = []
        for a, high in ((20, .8), (62, 1), (118, .86), (160, 1)) if before else ((200, .9), (240, 1), (300, .9), (340, 1)):
            x, y = pol(35, a, RIM)
            high, half, way = tall * high * (1.04 if (step + (a > 90)) % 2 else .94) * (.87 if not before else .83), 6 + 2.4 * abs(math.sin(math.radians(a))), 1 if x > 0 else -1
            slabs.append((x, y + 34, half, high, way, x * .16))
        def slab(x, y, half, high, way, lean, k, w):
            slant = min(12, high * .35) * k
            return path(placed([(-half * w, 0), (-half * w, -high * k + (slant if way > 0 else 0)), (half * w, -high * k + (slant if way < 0 else 0)), (half * w, 0)], x, y, lean))
        return [shape("deep", *[slab(*one, 1, 1) for one in slabs]), shape("main", *[slab(*one, .84, .5) for one in slabs])]
    for name, before in (("curtain", True), ("curtain-behind", False)):
        found[name] = [stones(12, 0, before), stones(38, 0, before), stones(58, 0, before), stones(60, 1, before), stones(46, 1, before), stones(26, 1, before), stones(10, 1, before)]
    # What turns before the hand: a frame of six straight beams with a stone at every other corner. (A hoop with stones all round was a cogwheel.)
    keystone = lambda x, y, r: path([(x, y - r), (x + r, y), (x, y + r * 1.5), (x - r, y)])
    def frame6(r, across):
        half = lambda far, near, first: path([(x * across, y) for x, y in [pol(far, first + 60 * i) for i in range(4)] + [pol(near, first + 60 * i) for i in (3, 2, 1, 0)]])
        stones = lambda k: [keystone(x * across, y - k * .25, k) for x, y in (pol(r - 3, a) for a in (-90, 30, 150))]
        return [shape("deep", half(r, r - 14, -90), half(r, r - 14, 90)), shape("light", half(r - 4, r - 10, -90), half(r - 4, r - 10, 90)), shape("deep", *stones(10)), shape("light", *stones(5.6))]
    found["hoop"] = [frame6(24, 1), frame6(36, .84), frame6(39, .6), frame6(39, .84), frame6(39, 1)]
    # The great gate: a doorway of straight beams behind whoever comes, a stone in its peak. It goes up in pieces.
    def door(tall, bright=True, apart=0.0, thin=1.0):
        foot, eaves, peak = 47, 47 - tall * .68, 47 - tall
        frame = lambda wide: path([(-34 - wide / 2, foot), (-34 - wide / 2, eaves - wide * .3), (0, peak - wide * .1), (34 + wide / 2, eaves - wide * .3), (34 + wide / 2, foot),
                                   (34 - wide / 2, foot), (34 - wide / 2, eaves + wide * .3), (0, peak + wide * 1.02), (-34 + wide / 2, eaves + wide * .3), (-34 + wide / 2, foot)])
        if apart:
            return faceted([(way * (33 + i % 2 * 3), foot - 6 - apart * 22 - i * 21, 26 * (1 - apart * .45), 12 * thin, way * (8 + i * 5)) for way in (-1, 1) for i in range(3)], 2 if apart < 1 else 1)
        return [shape("deep", frame(14 * thin)), shape("light" if bright else "main", frame(5.2 * thin))] + ([shape("deep", keystone(0, peak + 5, 11)), shape("light", keystone(0, peak + 5, 6.4))] if tall > 60 else [])
    found["fingers"] = [door(24), door(62, False), door(90), door(90, False), door(90), door(90, apart=.5), door(90, apart=1, thin=.7)]
    return found


BASIC = Element(
    "basic", HARM, HELP, lean="#22394a", hole="#142430", glints=("#ffffff", "#8fb8d2"),
    light=("#2f4f68", "#a9c4d6", .62), help_light=("#7fa3ba", "#f4fafd", .5),
    tooth=gem, bit=brilliant, wheel=cut, own=own,
    called={"bolt": "star", "great": "lance", "breaks": "burst", "low": "points", "high": "shards", "run": "runes", "surge": "signs", "falls": "comet", "strong-help": "dome", "curtain": "stones", "fingers": "doorway"},
    # (The star is held by its middle, and is broader than Fire's dart: it needn't be as long. The lance is held by its tip, which comes to the chest.)
    measures={"bolt": {"size": .8, "grown": 1.75, "held": -19, "begins": -.15}, "great": {"size": 1.15, "grown": 3.2, "held": -50, "begins": -.55, "slows": .9, "on": (-10, -2.4)}, "falls-down": {"size": 1.7, "held": -19}, "high": {"by": 1.06}, "strong-help": {"by": 1.1, "place": (0, 0, -.35), "foot": 45}, "out": {"ink": False}, "ring-beside": {"ink": False}, "tongues-beside": {"ink": False}})
