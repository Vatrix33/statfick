"""Basic (GM7 step D2; Docs/Game/Magic.md): its table and its own drawings. Steel blue (GM7-27), and nothing of it is bent: cut gems, flat panes, and in them signs of stones
joined by lines."""
import math

from draw import circle, path, placed, ring, shape
from pattern import RIM, Element, pol, thickness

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


# The signs of its runes: small stones joined by lines, as constellations are, each by its stones (x, y, how large) and which of them are joined. No letters: strokes alone, whatever they
# were, came out as a letter of somebody's (Old Hungarian, South Arabian, a syllable of Canada's), as a 7 or an N beside the number, or as a rune that has been a badge of hatred. These were
# laid beside every sign GNU Unifont draws, both ways round, and none has the shape of one.
SIGNS = [
    ([(-24, 30, 1), (2, 18, .7), (22, 40, .9), (12, -14, 1.7), (-14, -42, 1)], [(0, 1), (1, 2), (1, 3), (3, 4)]),
    ([(-20, -34, 1.7), (-2, 2, .7), (24, -14, 1), (12, 40, 1.1), (-22, 28, .9)], [(0, 1), (1, 2), (1, 3), (3, 4)]),
    ([(-24, 12, 1), (-2, 34, 1), (22, 8, .8), (2, -14, 1.7), (22, -44, .9)], [(0, 1), (1, 2), (2, 3), (3, 4)]),
]


def within(outline, frame):
    """What of an outline (no corner of it turns inward) lies in a frame (likewise)."""
    way = 1 if sum(x * v - u * y for (x, y), (u, v) in zip(frame, frame[1:] + frame[:1])) > 0 else -1
    for (ax, ay), (bx, by) in zip(frame, frame[1:] + frame[:1]):
        side, left = lambda at: ((bx - ax) * (at[1] - ay) - (by - ay) * (at[0] - ax)) * way, []
        for one, other in zip(outline, outline[1:] + outline[:1]):
            if side(one) >= 0:
                left.append(one)
            if side(one) * side(other) < 0:
                share = side(one) / (side(one) - side(other))
                left.append(tuple(a + (b - a) * share for a, b in zip(one, other)))
        outline = left
    return outline


def string(kind, tall):
    """What stands on a small pane in a sign's place, about 0, 0: three stones on a line that leans, in one outline. (A sign so small was a knot of ink lines; in one outline it was a 3
    and a Z, its stones alone were dice, and one slim stone was the slit of an eye.)"""
    k, lean = tall / 92, (15, -15, 7)[kind % 3]
    at, long = [(-lean * k, -36 * k, 13 * k), (0, 0, 18 * k), (lean * k, 36 * k, 13 * k)], math.hypot(lean, 36)
    ux, uy, w = lean / long, 36 / long, max(3.4 * k, .9)
    side = lambda way: [(x + ux * along_ - uy * across * way, y + uy * along_ + ux * across * way) for i, (x, y, r) in enumerate(at) for along_, across in ((-r, w if i else 0), (0, r), (r, w if i < 2 else 0))]
    return [side(1) + side(-1)[-2:0:-1]]


def rune(kind, tall):
    """One of the signs about 0, 0, `tall` high: its lines and its stones, each an outline without a corner that turns inward."""
    stones, lines = SIGNS[kind % len(SIGNS)]
    k = tall / 92
    at, found = [(x * k, y * k) for x, y, _ in stones], []
    for a, b in lines:
        (ax, ay), (bx, by) = at[a], at[b]
        long, half = math.dist(at[a], at[b]), max(3.6 * k, .55)
        x, y = -(by - ay) / long * half, (bx - ax) / long * half
        found.append([(ax + x, ay + y), (bx + x, by + y), (bx - x, by - y), (ax - x, ay - y)])
    for (x, y), (_, _, large) in zip(at, stones):
        r = 10 * large * k
        found.append([(x, y - r * 1.2), (x + r, y), (x, y + r * 1.2), (x - r, y)])
    return found


def pane(tall, by=0.0):
    """A pane's six corners about 0, 0, by so much smaller all round."""
    return [(px * (tall * .33 - by), py * (tall * .5 - by * 1.25)) for px, py in ((0, -1), (1, -.58), (1, .58), (0, 1), (-1, .58), (-1, -.58))]


def tablets(them, now=0, mark=rune):
    """Its runes: dark panes with a pale edge, each x, y, tall, lean, kind, and a sign in them; the one that is lit (`now`; or several, or "all") has a white one. (The signs alone, in strokes, were a fence where two
    stood behind each other, and a sign alone was a cactus.)"""
    six = lambda x, y, tall, lean, by: path(placed(pane(tall, by), x, y, lean))
    # (So small as they go, a sign is a dot of ink: they have none.)
    signs = [[path(placed(one, x, y, lean)) for one in mark(kind, tall * .64)] if tall > 20 else [] for x, y, tall, lean, kind in them]
    shapes = [shape("main", *[six(x, y, tall, lean, 0) for x, y, tall, lean, _ in them]), shape("deep", *[six(x, y, tall, lean, 1.6 + tall * .045) for x, y, tall, lean, _ in them])]
    lit_, all_ = (lambda i: now == "all" or i in now) if isinstance(now, (str, tuple)) else (lambda i: i == now), list(enumerate(signs))
    dim, lit = [one for i, sign in all_ if not lit_(i) for one in sign], [one for i, sign in all_ if lit_(i) for one in sign]
    return shapes + ([shape("main", *dim)] if dim else []) + ([shape("light", *lit)] if lit else [])


def shattered(tall, x, y, lean, kind, apart, k=1.0, along=(0, 0), signs=True):
    """A rune's pane that has broken about x, y into four, the sign in it with it: how far they are apart, how large each still is, and how much farther each is on its way."""
    corners, middle = pane(tall), (tall * .04, -tall * .07)
    rims, faces, bits = [], [], []
    for i, (first, last) in enumerate(((0, 1), (1, 3), (3, 4), (4, 6))):
        piece = [middle] + [corners[j % 6] for j in range(first, last + 1)]
        mx, my = (sum(c[j] for c in piece) / len(piece) for j in (0, 1))
        inner = [(mx + (px - mx) * .74, my + (py - my) * .74) for px, py in piece]
        put = lambda outline: path(placed([((px - mx) * k, (py - my) * k) for px, py in outline], *placed([(mx + (mx - middle[0]) * apart, my + (my - middle[1]) * apart)], x + along[0] * (1 + i % 2 * .5), y + along[1] * (1 + (i + 1) % 2 * .5), lean)[0],
                                          lean + (26, -34, 40, -22)[i] * apart))
        rims.append(put(piece))
        faces.append(put(inner))
        bits += [put(bit) for bit in (within(one, inner) for one in rune(kind, tall * .64)) if len(bit) > 2 and thickness([bit]) * k > 1.3] if signs else []          # (a sliver of it is ink alone)
    return rims, faces, bits


def splinter(x, y, long, wide, angle=0.0, aside=.0):
    """A shard of glass from x, y upward: broad at a quarter of its length, one side longer than the other."""
    return placed([(0, 0), (-wide * .5, -long * .24), (aside * wide, -long), (wide * .5, -long * .36)], x, y, angle)


def faceted(them, faces=3, dull=()):
    """Shards that lie about, each x, y, long, wide, angle: a dark rim, and in it two faces, one in the light (3); smaller ones have no rim (2), the smallest are of one colour (1): more
    were a knot of ink. `dull`: the numbers of those without a white face, for a number is read before them, or they would be ice."""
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
    lit = [other for i, (_, other) in enumerate(inner) if i not in dull]
    return [shape("deep", *whole), shape("main", *[one for one, _ in inner])] + ([shape("light", *lit)] if lit else [])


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
    # The great one: a lance, a broad head and a long shaft, and in it a row of joined stones that light up one after another toward the head. (A sign is too small there: three were three tangles.)
    def lance(step):
        side = lambda by: [(-28 + by * .5, -15.5 + by * 1.35), (-14 - by * .6, -8.6 + by), (45 - by, -8.6 + by), (50 - by * 1.4, 0)]
        blade = lambda by: path([(-50 + by * 2.4, 0), *side(by), *[(x, -y) for x, y in side(by)[2::-1]]])
        row = [(-7.5, 1.9), (5, -1.9), (17, 1.9), (28.5, -1.9), (39.5, 1.7)]
        joints = [path([(ax, ay - .9), (bx, by - .9), (bx, by + .9), (ax, ay + .9)]) for (ax, ay), (bx, by) in zip(row, row[1:])]
        stones = [path([(x, y - 3.7), (x + 3.9, y), (x, y + 3.7), (x - 3.9, y)]) for x, y in row]
        lit = lambda i: i % 4 == 3 - step
        return [shape("main", blade(0)), shape("deep", blade(2.9)), shape("main", *joints, *[one for i, one in enumerate(stones) if not lit(i)]), shape("light", *[one for i, one in enumerate(stones) if lit(i)], path([(-42.5, 0), (-28, -7), (-19, 0), (-28, 7)]))]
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
    # (The number is read above the head: the pane there has a dull sign, the two shards beside it no white face.)
    PANES = [(84, 41, 27, 1), (40, 47, 31, 2), (4, 43, 27, 0)]
    def fan(near, k, them=ALL, faces=3, spread=1.0, panes=0.0, out=0.0):
        way = lambda lean, far: (17 - math.cos(math.radians(lean)) * far, 10 - math.sin(math.radians(lean)) * far)
        shards = faceted([(*way(lean, near + i % 2 * 5), long * k * (1 - max(0, near - 12) / 90), wide * spread, -90 + lean) for i, (lean, long, wide) in enumerate(them)], faces, dull=(0, 1, 2))
        return shards + (tablets([(*way(lean, far * (.55 + .45 * min(1, panes)) + out), tall * panes, (45 - lean) * .3, kind) for lean, far, tall, kind in PANES], (1, 2)) if panes else [])
    found["high"] = [fan(1, .66, spread=.9, panes=.75), fan(3, .9, panes=.95), fan(5, .94, panes=1.05), fan(10, .86, spread=.95, panes=1, out=4), fan(20, .7, ALL[:4], spread=.86, panes=.85, out=8), fan(33, .5, ALL[:3], spread=.7, panes=.76, out=9), fan(44, .3, ALL[:3], 1, .5)]
    # The star that fell comes apart into what it was made of: its own points, flat and dark, and two runes, each on its pane, that fly up and to both sides. (White shards that pointed up from
    # the ground were ice, at every size.)
    # (In its first picture it is still the star, cracked. Its points are of unlike length and lie anyhow: all alike round a middle they were a flower.)
    def apart(far, k, panes=0.0, faces=2):
        tips = [(-100, 29, 24, 10, .75), (-17, 36, 25, -24, .8), (24, 30, 23, 30, 1.05), (88, 34, 25, -16, .7)]
        whole, inner, middle = [], [], (0, 8)
        for lean, long, wide, turns, way in tips:
            x, y = middle[0] + math.sin(math.radians(lean)) * (far * way + 9), middle[1] - math.cos(math.radians(lean)) * (far * way + 9) * .86
            piece = [(px * wide * k, py * long * k) for px, py in ((-.5, .12), (0, -1), (.5, -.04), (.16, .2), (-.12, .04))]
            whole.append(path(placed(piece, x, y, lean + turns * far / 30)))
            inner.append(path(placed([(px * wide * k, py * long * k) for px, py in ((-.27, -.04), (0, -.7), (.25, -.1))], x, y, lean + turns * far / 30)))
        them = [(math.sin(math.radians(lean)) * out * (.5 + far / 40), middle[1] - math.cos(math.radians(lean)) * out * (.5 + far / 40), 33 * panes, tilt, kind) for lean, out, tilt, kind in ((-60, 38, -14, 0), (56, 38, 12, 2))] if panes else []
        return [shape("deep", *whole), shape("main", *inner)][: faces] + (tablets(them, "all", string) if them else [])
    crack = path([(-32, -17), (-7, -3), (2, -11), (28, 15), (4, 0), (-5, 7)])
    cracked = [shape("deep", star7(0, 4, 40, 6, .56)), shape("main", star7(0, 4, 31, 6, .56)), shape("light", star7(0, 4, 19, 6, .6)), shape("deep", crack)]
    found["fallen"] = [cracked, apart(8, .96, .8), apart(14, .92, .96), apart(19, .82, .92), apart(23, .66, .8), apart(26, .46, .56), apart(28, .4, 0, faces=1)]
    # Runes that light up one after another along the ground, the newest ahead, the tallest and the brightest; behind them only stones that go out.
    def row(step):
        them = [(-28, 48), (6, 36)]
        stones = [gem(x, 46, tall * (1 if (i + step) % 2 else .8), 9, lean) for i, (x, tall, lean) in enumerate(((29, 21, 12), (42, 14, 18)))]
        return tablets([(x, 46 - tall / 2, tall, 0, i + step) for i, (x, tall) in enumerate(them)], mark=string) + [shape("main", *stones)]
    found["run"] = [row(0), row(1), row(2), row(3)]
    # And at each: the rune rears up on the near side, falls on the body and breaks there; its pieces, the sign in pieces with them, fly on past it. (It stood behind the body as a whole: a shield that
    # guarded it.)
    def breaks(apart_, k, along, signs=True):
        rims, faces, bits = shattered(64, 0, 12, -26, 1, apart_, k, along, signs)
        return [shape("main", *rims), shape("deep", *faces)] + ([shape("light", *bits)] if bits else [])
    found["surge"] = [tablets([(17, 18, 54, -10, 1)]), breaks(.05, 1, (4, 1)), breaks(.32, .94, (-4, -5)), breaks(.55, .82, (-9, -9)), breaks(.8, .6, (-12, -10)), breaks(.9, .4, (-12, -8), False)]
    # Chips before the legs, low and flat, that fly off to both sides. (Upright they were ice that grew there.)
    def chips(far, k, faces=2):
        them = [(-1, 7, 34, 23, -80), (1, 9, 31, 22, 72), (-1, -5, 28, 21, 22)]
        corners = [(way * (near + far), 39 - far * (.12 if abs(lean) > 60 else .62), long * k, wide * k, lean + way * far) for way, near, long, wide, lean in them]
        return [shape("deep", *[path(splinter(*one)) for one in corners]), shape("main", *[path(splinter(x + math.sin(math.radians(lean)) * long * .16, y - math.cos(math.radians(lean)) * long * .16, long * .62, wide * .5, lean)) for x, y, long, wide, lean in corners])][: faces]
    found["tongues"] = [chips(0, .95), chips(3, 1), chips(6, .97), chips(9, .9)]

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
    light=("#7d8792", "#d3dae0", .62), help_light=("#c4c8cf", "#fafafa", .55),
    tooth=gem, bit=brilliant, wheel=cut, own=own,
    called={"bolt": "star", "great": "lance", "breaks": "burst", "low": "points", "high": "shards", "run": "runes", "surge": "signs", "falls": "comet", "strong-help": "dome", "curtain": "stones", "fingers": "doorway"},
    # (The star is held by its middle, and is broader than Fire's dart: it needn't be as long. The lance is held by its tip, which comes to the chest.)
    measures={"bolt": {"size": .8, "grown": 1.75, "held": -19, "begins": -.15}, "great": {"size": .5, "grown": 3.7, "held": -50, "begins": -.52, "slows": .9, "on": (-10, -2.4)}, "falls-down": {"size": 1.7, "held": -19}, "high": {"by": 1.06}, "strong-help": {"by": 1.1, "place": (0, 0, -.35), "foot": 45}, "out": {"ink": False}, "ring-beside": {"ink": False}, "tongues-beside": None, "out-beside": {"at": .08}})
