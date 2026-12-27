#!/usr/bin/env python3
"""Draws how spells look on the battle's stage (GM7 step D1; Docs/Game/Magic.md): SAMPLES, for the user to judge. It writes the
records `battle.stage-drawing` and `battle.stage-effect` into samples/data/battle/, laid out as the game's data is, so that the
films read the folder over the game's (as a mod's) and a later step only moves the files. Nothing of it is in the game.

    spells.py            writes them
    spells.py --check    says which file isn't what this draws, and what couldn't be seen well: an outline that crosses itself or
                         leaves its square, a colour, a drawing or a moment that isn't there, a moment that lasts too long, what
                         the ground cuts off, what hides a face, a throw that jumps back, a flight through the body, a hit smaller
                         than what came
    spells.py --times    says until when each moment is seen

What each element shares and what it brings of its own: README.md beside this.
"""
import json, math, os, random, re, sys

import draw
from draw import along, band, circle, cloud, path, placed, ring, shape, smooth, star, swelling

FOLDER = os.path.join(os.path.dirname(os.path.abspath(__file__)), "samples", "data", "battle")

# ---------- the pen ----------


def pol(far, angle, squeeze=1.0):
    return math.cos(math.radians(angle)) * far, math.sin(math.radians(angle)) * far * squeeze


def curve(a, b, c, steps=6):
    """From a to c, drawn toward b; without c."""
    return [tuple((1 - t) ** 2 * a[j] + 2 * t * (1 - t) * b[j] + t * t * c[j] for j in (0, 1)) for t in (k / steps for k in range(steps))]


def lick(x, y, long, wide, angle=0.0, curl=0.0, belly=.24):
    """A tongue of flame from x, y upward (turned by `angle`, clockwise): pointed below, widest at `belly` of its way, its tip bent aside by `curl` of its length."""
    line = along([(0, 0), (-curl * .1 * long, -long * .36), (curl * .22 * long, -long * .7), (curl * long, -long)], 5)
    return path(placed(_band(line, lambda s: wide * min(1, s / belly) ** .55 * (1 - max(0, s - belly) / (1 - belly)) ** .85), x, y, angle))


def _band(line, width):
    """As draw.band, its corners."""
    left, right, count = [], [], len(line) - 1
    for i, (x, y) in enumerate(line):
        (ax, ay), (bx, by) = line[max(i - 1, 0)], line[min(i + 1, count)]
        long = math.hypot(bx - ax, by - ay) or 1
        half = width(i / count) / 2
        left.append((x - (by - ay) / long * half, y + (bx - ax) / long * half))
        right.append((x + (by - ay) / long * half, y - (bx - ax) / long * half))
    return left + right[-2:0:-1]


def wheel(count, inner, outer, curl=.3, turn=0.0, uneven=.8, middle=(0, 0), squeeze=1.0, lift=0.0):
    """A round of flames in one outline, all bent the same way; `lift`: how much longer those above are than those below."""
    corners, step = [], 360 / count
    for i in range(count):
        a = turn + i * step
        far = inner + (outer * (1 if i % 2 == 0 else uneven) - inner) * (1 - lift * math.sin(math.radians(a + step * (.5 + curl))))
        foot, tip, next_ = pol(inner, a), pol(far, a + step * (.5 + curl)), pol(inner, a + step)
        corners += curve(foot, pol(inner + (far - inner) * .75, a + step * (.1 + curl * .35)), tip) + curve(tip, pol(inner + (far - inner) * .25, a + step * (.78 + curl * .3)), next_)
    return path([(middle[0] + x, middle[1] + y * squeeze) for x, y in corners])


def bead(x, y, r, bend=3.0):
    """A candle's flame about x, y: round below, its one tip hardly bent. Nothing of it is jagged."""
    round_ = [pol(r, a) for a in range(-24, 205, 19)]
    return path([(x + px, y + py) for px, py in round_ + curve((-r * .92, -r * .42), (-r * .62, -r * 1.2), (r * bend * .1, -r * 2.3), 5) + curve((r * bend * .1, -r * 2.3), (r * .52, -r * 1.25), (r * .92, -r * .42), 5)])


# ---------- Fire ----------

FIRE = {"deep": "#d8432f", "main": "#f39a2b", "light": "#ffe9a0"}          # the same three as Burning's
WARM = {"deep": "#c67a1b", "main": "#f8c04a", "light": "#fff6d2"}          # its help: gold, no red
CHAR = "#7a2415"                                                           # what whoever stands in it leans toward: dark against the fire
SMOKE = {"smoke": "#8f867d", "ash": "#cfc7bd"}
RIM = .2756                                                                # how flat the stage's camera sees a circle on the ground


def fire():
    found = {}

    # ---------- the caster ----------
    # The sign on the ground (it lies): a ring with flames for teeth that opens, turns and goes out.
    def seal(r, teeth, turn, thick=9.0, core=True):
        shapes = [shape("deep", *[lick(*pol(r - 3, a), teeth, min(13, teeth * 1.3), a + 90, .4) for a in (turn + 30 * i for i in range(12))])] if teeth else []
        shapes.append(shape("deep", *ring(r, thick)))
        if core:
            shapes.append(shape("light", *ring(r - thick * .3, thick * .42)))
        return shapes
    found["fire-seal"] = [seal(16, 0, 0), seal(30, 6, 0), seal(36, 13, 8), seal(36, 14, 16), seal(36, 14, 24), seal(36, 14, 32), seal(37, 12, 40), seal(39, 8, 48, 6), seal(41.5, 0, 0, 6.5, False)]
    # Flames that stand on that ring, those before the caster and those behind: two drawings of one round.
    def rim(tall, wide, step, before, count=7):
        shapes = []
        for name, k in (("deep", 1), ("main", .62)):
            licks = []
            for i in range(count):
                a = (180 if not before else 0) + 180 * (i + .5) / count
                x, y = pol(38, a, RIM)
                licks.append(lick(x, y + 1, tall * k * (1 if (i + step) % 2 else .72), wide * (.7 if name == "main" else 1), 0, .22 if (i + step) % 2 else -.22))
            shapes.append(shape(name, *licks))
        return shapes
    for name, before in (("fire-rim", True), ("fire-rim-behind", False)):
        found[name] = [rim(7, 6, 0, before), rim(16, 9, 1, before), rim(20, 10, 0, before), rim(20, 10, 1, before), rim(20, 10, 0, before), rim(13, 8, 1, before), rim(6, 5, 0, before)]
    # What gathers before the hand: flames drawn in from all sides to one that grows.
    # (As small as it begins it is one bead of one colour: three wheels within each other were a knot of ink.)
    def gather(far, r, turn, long=17):
        shapes = [shape("main", *[lick(*pol(far, a), long, 9, a + 90 + 62, .3) for a in (turn + 72 * i for i in range(5))])] if far else []
        if 0 < r < 12:
            shapes.append(shape("light", circle(0, 0, r)))
        elif r:
            shapes += [shape("deep", wheel(8, r * .72, r * 1.35, .35, turn)), shape("main", wheel(8, r * .5, r * .92, .35, turn + 20)), shape("light", circle(0, 0, r * .42))]
        return shapes
    found["fire-gather"] = [gather(34, 0, 0), gather(28, 9, 36), gather(22, 15, 72), gather(0, 20, 100), gather(0, 25, 130), gather(0, 22, 160)]

    # ---------- what flies ----------
    # A bolt: a narrow dart, its point ahead (X is where it came from), three streaks behind.
    def bolt(way):
        def dart(k, *tails):
            top, middle, low = tails
            return smooth([(-48 * k - (1 - k) * 6, 0), (-36 * k, -7.5 * k), (-20 * k, -13 * k), (0, -13 * k), (18 * k, -16 * k + way * 2), (top, -14 * k + way * 3), (20 * k, -6 * k),
                           (middle, way * 4 * k), (20 * k, 7 * k), (low, 14 * k + way * 3), (12 * k, 15 * k), (-6 * k, 13 * k), (-24 * k, 12 * k), (-38 * k, 6.5 * k)])
        return [shape("deep", dart(1, 44 + way * 3, 49, 40 - way * 4)), shape("main", dart(.68, 27 - way * 3, 33, 25 + way * 3)), shape("light", band(along([(-29, 0), (-14, -1), (4, 0), (17, way * 2)], 5), swelling(9)))]
    found["fire-bolt"] = [bolt(1), bolt(-1), bolt(.2), bolt(-.6)]
    # The great one: a sun that turns, its crown of flames drawn out behind it.
    def sun(turn, way):
        tails = [lick(-6, y, long, wide, 90 + lean, curl) for y, long, wide, lean, curl in ((-15, 50 + way * 4, 20, -6, -.12), (15, 52 - way * 4, 20, 7, .12), (0, 56, 26, way * 3, .08 * way))]
        inner = [lick(-8, y, long, wide, 90 + lean, 0) for y, long, wide, lean in ((-10, 34 - way * 4, 13, -5), (10, 35 + way * 4, 13, 6), (0, 40, 14, -way * 3))]
        at = (-17, 0)
        return [shape("deep", *tails), shape("deep", wheel(11, 22, 33, .35, turn, .88, at)), shape("main", *inner), shape("main", wheel(9, 16.5, 23, .35, turn + 14, .9, at)), shape("light", wheel(7, 10, 14, .35, -turn, .9, at))]
    found["fire-sun"] = [sun(0, 1), sun(9, -.4), sun(18, .4), sun(27, -1)]

    # ---------- what it does ----------
    # The bolt breaks on the body and its fire sweeps on past it, all to the far side: a mane of flames, round where it was struck.
    # (Round about the body it was a star, as Hellish Rebuke's.)
    def mane(long, wide, step, k=1.0, at=24):
        """Its outline: a round head at X `at`, and from it four tongues away from whoever struck, fanned, their tips bent up."""
        high, tongues = 19 * wide * k, [(.7, 42), (1, 19), (.92, -4), (.66, -28)]
        root = lambda i: (at - 3 - long * k * (.16 if 0 < i < 4 else 0), high * (i / 2 - 1))
        corners = []
        for i, (far, lean) in enumerate(tongues):
            (ax, ay), (bx, by), far = root(i), root(i + 1), long * k * far * (1 if (i + step) % 2 else .84)
            tx, ty = at - 3 - math.cos(math.radians(lean)) * far, (ay + by) / 2 - math.sin(math.radians(lean)) * far - far * .08
            corners += curve((ax, ay), ((ax + tx) / 2, (ay + ty) / 2 + far * .07), (tx, ty)) + curve((tx, ty), ((bx + tx) / 2, (by + ty) / 2 + far * .17), (bx, by))
        return path(corners + [(at - 3 + math.cos(math.radians(a)) * high * .85, math.sin(math.radians(a)) * high) for a in range(90, -90, -15)])
    def sweep(long, wide, step):
        return [shape("deep", mane(long, wide, step)), shape("main", mane(long, wide, step, .69, 21)), shape("light", mane(long, wide, step, .4, 18))]
    def gone(*them):
        return [shape(name, *[lick(x, y, long * k, wide * w, -90 + lean, .22) for x, y, long, wide, lean in them]) for name, k, w in (("deep", 1, 1), ("main", .6, .55))]
    found["fire-sweep"] = [sweep(46, .9, 0), sweep(63, 1.15, 1), sweep(67, 1.2, 0),
                           gone((13, -17, 36, 17, 36), (7, -3, 46, 18, 14), (13, 12, 34, 15, -10)), [shape("deep", lick(-5, -23, 25, 12, -54, .22), lick(-14, -5, 28, 12, -74, .22), lick(-6, 12, 19, 10, -98, .22))],
                           [shape("deep", lick(-22, -30, 14, 8, -52, .2), lick(-31, -8, 15, 8, -72, .2))]]
    # Where what flew bursts, before the body: gone in three pictures.
    found["fire-flash"] = [[shape("main", wheel(7, 18, 34, .4, 0, .75)), shape("light", wheel(7, 11, 21, .4, 12, .8))],
                           [shape("deep", *[lick(*pol(22, a), 24, 13, a + 90 + 20, .3) for a in (12, 84, 156, 228, 300)]), shape("light", star(random.Random(2), 7, 17, 9, .1))],
                           [shape("main", *[lick(*pol(36, a), 12, 8, a + 90 + 20, .3) for a in (20, 92, 164, 236, 308)])]]
    # Where the great sun bursts, as large as it came: its crown opens to a ring, so that the face is free again in the second picture.
    def crown(near, long, wide, turn, count=9, second=True):
        licks = lambda k, w: [lick(*pol(near, a), long * k * (1 if i % 2 else .74), wide * w, a + 90 + 26, .35) for i, a in enumerate(turn + 360 * i / count for i in range(count))]
        return [shape("deep", *licks(1, 1))] + ([shape("main", *licks(.6, .55))] if second else [])
    found["fire-break"] = [[shape("deep", wheel(11, 27, 41, .45, 0, .8)), shape("main", wheel(9, 20, 30, .45, 14, .8)), shape("light", wheel(7, 12, 19, .4, 5, .8))], crown(27, 22, 13, 20), crown(38, 11, 8, 44, 7, False)]
    # A column that shoots up out of the ground behind whoever is struck, in storeys, a crown on top.
    def pillar(tall, wide, step, thin=1.0):
        def column(k, up, out):
            """One flame of the column: tongues licking off both its sides, its foot round. (What is drawn below 47 the ground would cut off straight.)"""
            tall_, count = tall * up, max(1, round(tall / 20))
            def side(way):
                corners = []
                for i in range(count):
                    low, high = 47 - (tall_ * i / count or 7 * k), 47 - tall_ * (i + 1) / count
                    half, next_ = (wide / 2 * k * thin * (1.2 - .5 * j / count) for j in (i, i + 1))
                    far = (1.5 if (i + step + (way > 0)) % 2 else .8) * out * min(1, thin + .2)
                    tip = (way * (half + far), max(-49, high - far * .4))
                    corners += curve((way * half, low), (way * (half + far * 1.1), low - (low - high) * .4), tip) + curve(tip, (way * (next_ + .6), high + 4), (way * next_, high), 4)
                return corners
            top, half = 47 - tall_, wide / 2 * k * thin * .7
            crown = [(-half * .55, max(-49, top - 8 - 4 * (step % 2))), (0, top - 1), (half * .55, max(-49, top - 12 + 4 * (step % 2)))]
            return path(side(-1) + [(-half, top)] + crown + [(half, top)] + side(1)[::-1] + curve((wide * .6 * k * thin, 47 - 7 * k), (0, 47 + 6 * k), (-wide * .6 * k * thin, 47 - 7 * k))[1:])
        return [shape("deep", column(1, 1, 7)), shape("main", column(.62, .64, 5)), shape("light", *[lick(x * wide * thin, y, tall * .25, wide * .2 * thin, 0, bend) for x, y, bend in ((-.08, 44, .2), (.08, 40 - tall * .22, -.2))][:1 if tall < 40 else 2])]
    found["fire-pillar"] = [pillar(58, 44, 0), pillar(78, 46, 1), pillar(86, 46, 2), pillar(86, 46, 3), pillar(86, 40, 4, .62),
                            [shape("deep", lick(-9, 14, 40, 15, -8, -.2), lick(9, -4, 40, 15, 6, .2)), shape("main", lick(-9, 9, 24, 8, -8, -.2), lick(9, -10, 24, 8, 6, .2))],
                            [shape("main", lick(-12, -14, 18, 9, -10, -.2), lick(12, -26, 18, 9, 8, .2))]]
    # A ring that runs outward over the ground (it lies).
    found["fire-ring"] = [seal(18, 10, 0, 11), seal(28, 13, 6, 10), seal(37, 12, 12, 7), seal(43, 6, 18, 6.5, False)]
    # Flames that shoot up out of the ground round the legs, leaning outward.
    def surge(tall, spread, foot=46, thin=1.0, main=True):
        them = [(-22, .62, -34), (22, .66, 34), (-12, .86, -17), (12, .82, 18), (0, 1, 0)]
        licks = lambda k, w: [lick(x * spread, foot, tall * high * k, w * thin, lean * spread, .2 if lean > 0 else -.2 if lean < 0 else .08) for x, high, lean in them]
        return [shape("deep", *licks(1, 24))] + ([shape("main", *licks(.66, 14))] if main else [])
    # (It begins with three tongues of one colour: the five with a second colour in each were a knot of ink as small as that.)
    begins_ = lambda tall, spread: [shape("deep", *[lick(x * spread, 46, tall * high, 19, lean, bend) for x, high, lean, bend in ((-24, .8, -24, -.2), (24, .84, 24, .2), (0, 1, 0, .08))])]
    found["fire-surge"] = [begins_(40, .9), surge(76, .8), surge(82, .76), surge(74, .83, 28, .72), surge(42, 1, 2, .6, False)]
    # The same before the legs: three broad tongues, as it is small there.
    def tongues(tall, spread, foot=46, main=True, step=0):
        them = [(-21, .7, -20, -.16), (21, .74, 20, .16), (0, 1, 0, .1 if step else -.1)]
        licks = lambda k, w: [lick(x * spread, foot, tall * high * k, w, lean, bend) for x, high, lean, bend in them]
        return [shape("deep", *licks(1, 27 if main else 19))] + ([shape("main", *licks(.62, 14))] if main else [])
    found["fire-tongues"] = [tongues(40, .8, main=False), tongues(74, .95), tongues(80, .92, step=1), tongues(62, 1, 30), tongues(34, 1.1, 6, False)]
    # Flames that run along the ground, their tips blown back.
    def run(step):
        them = [(-34, 34, 20, 10), (-17, 54, 24, 20), (4, 46, 22, 28), (21, 32, 18, 36), (33, 18, 12, 44)]
        licks = lambda k, w: [lick(x, 44, long * k * (1 if (i + step) % 2 else .76), wide * w, lean, .24) for i, (x, long, wide, lean) in enumerate(them)][::-1]
        return [shape("deep", *licks(1, 1)), shape("main", *licks(.62, .6))]
    found["fire-run"] = [run(0), run(1), run(2), run(3)]
    # It goes out: smoke that rises. (Pale and soft, its shade only below: small, dark and with a rim all round it was a stone.)
    def smoke(*puffs):
        def puff(x, y, r, k):
            """A cloud whose bumps are of unlike size, the greatest above: equal ones made a flower."""
            corners = [(x + px, y + py) for px, py in (pol(r * k * far, a) for a, far in ((-122, 1), (-48, .95), (8, 1), (52, .8), (98, .84), (142, .82), (188, 1)))]
            arcs = " ".join(f"A{draw.number(far)} {draw.number(far)} 0 0 1 {draw.number(b[0])} {draw.number(b[1])}" for a, b in zip(corners, corners[1:] + corners[:1]) for far in [math.dist(a, b) * .56])
            return f"M{draw.number(corners[0][0])} {draw.number(corners[0][1])} {arcs} Z"
        return [shape("smoke", *[puff(x - r * .1, y + r * .24, r, 1) for x, y, r in puffs]), shape("ash", *[puff(x, y, r, .96) for x, y, r in puffs])]
    found["fire-smoke"] = [smoke((0, 16, 13)), smoke((3, 6, 20), (-15, 21, 11)), smoke((-3, -6, 22), (15, 12, 13), (-13, 19, 8)), smoke((5, -20, 17), (-10, -3, 11)), smoke((-2, -33, 10), (10, -17, 6))]

    # ---------- help ----------
    # Candles' flames that light up in a round about the feet, one after another, then let go: those before and those behind.
    def candles(lit, r, before, up=0.0):
        found = []
        for i in range(10):
            # (Lit in turn from the middle outward, one before and one behind.)
            a = (90, 270, 126, 306, 54, 234, 162, 342, 18, 198)[i]
            x, y = pol(37, a, RIM)
            if i < lit and (y > 0) == before:
                found.append((x, y - 3 - up * (1 if i % 2 else 1.35), r * (1 if i % 2 else .86)))
        return [shape("deep", *[bead(x, y, r * 1.32) for x, y, r in found]), shape("main", *[bead(x, y, r) for x, y, r in found]), shape("light", *[bead(x, y + r * .25, r * .5) for x, y, r in found])] if found else []
    for name, before in (("fire-candles", True), ("fire-candles-behind", False)):
        found[name] = [candles(3, 4, before), candles(6, 5, before), candles(10, 5.6, before), candles(10, 6, before), candles(10, 6, before, 5), candles(10, 5.4, before, 11), candles(10, 4.4, before, 17), candles(10, 3, before, 22)]
    # Wings of fire that open behind whoever is helped.
    def wings(open_, size=1.0, loose_=0.0):
        # (Along an arm from the shoulder out and up, each feather longer and more upright than the one before.)
        arm = along([(4.4, 16), (13, 2), (23, -8), (32, -12)], 6)
        shapes = []
        # (Loose feathers are few and of one colour: small ones would be nothing but ink.)
        for name, k, w in ((("main", 1, 1.25),) if loose_ else (("deep", 1, 1.0), ("main", .76, .64), ("light", .46, .32))):
            licks = []
            for way in (-1, 1):
                for i in range(1, 7, 2) if loose_ else range(7):
                    x, y = arm[round(i * (len(arm) - 1) / 6)]
                    angle, long = 158 - 21 * i, 22 + 1.9 * i
                    # (Closed they hang down beside each other.)
                    angle, x, y = 176 + (angle - 176) * open_, 4.4 + (x - 4.4) * open_, 16 + (y - 16) * open_ - loose_ * (4 + i)
                    licks.append(lick(way * x, y, long * k * size, 11.5 * w * size, way * angle, way * -.2))
            shapes.append(shape(name, *licks))
        return shapes
    found["fire-wings"] = [wings(.3, .7), wings(.6, .92), wings(.85, .97), wings(1), wings(1, .96), wings(.9, .72, .6), wings(.95, .46, 2)]
    # Small lights that rise past the body.
    def rising(step):
        found = []
        for x, begins, r in ((-38, 0, 5), (33, 22, 5.4), (-31, 46, 4.6), (41, 62, 4.8)):
            y = 44 - (begins + step * 13)
            if y > -40:
                found.append((x + math.sin((step + begins) * .9) * 3, y, r * min(1, .5 + (46 - y) / 50) * (1 if y > -26 else .6)))
        return [shape("deep", *[bead(*one[:2], one[2] * 1.4) for one in found]), shape("light", *[bead(*one) for one in found])] if found else []
    found["fire-lights"] = [rising(step) for step in range(7)]
    # What gathers before the hand: one flame, upright and still, in a halo.
    def lantern(r, halo, gone=False):
        shapes = [shape("main", *ring(halo, 4.4))] if halo else []
        return shapes if gone else shapes + [shape("deep", bead(0, 8, r * 1.3)), shape("main", bead(0, 8, r)), shape("light", bead(0, 8 + r * .25, r * .55))]
    found["fire-lantern"] = [lantern(16, 24), lantern(18, 34), lantern(18, 37), lantern(18, 36), lantern(0, 44, True)]
    # The small light it begins as, before the breast; and as the hand takes it up, as large as it was.
    found["fire-wick"] = [lantern(6, 0), lantern(9, 0), lantern(11.5, 0)]
    found["fire-wick-lit"] = [lantern(11.5, 0)]

    # ---------- a call ----------
    # A gate in the ground (it lies): a ring of flames round a dark hole that opens, stays and closes.
    def gate(r, turn, hole=.78):
        return [shape("deep", wheel(14, r * .9, r * 1.24, .35, turn, .86)), shape("light", circle(0, 0, r * .9, steps=28)), shape("hole", circle(0, 0, r * hole, steps=28))]
    found["fire-gate"] = [gate(12, 0), gate(28, 6), gate(37, 12), gate(38, 18), gate(38, 24), gate(38, 30), gate(38, 36), gate(27, 42), gate(12, 48)]
    # Flames that stand up round it and sink again, those before and those behind whoever comes.
    def curtain(tall, step, before, count=6):
        shapes = []
        for name, k, w in (("deep", 1, 1), ("main", .66, .6)):
            licks = []
            for i in range(count):
                a = (180 if not before else 0) + 180 * (i + .5) / count
                x, y = pol(33, a, RIM)
                licks.append(lick(x, y + 34, tall * k * (1 if (i + step) % 2 else .78) * (.87 if not before else .83), 17 * w, x * .3, .2 if (i + step) % 2 else -.2))
            shapes.append(shape(name, *licks))
        return shapes
    for name, before in (("fire-curtain", True), ("fire-curtain-behind", False)):
        found[name] = [curtain(14, 0, before), curtain(40, 1, before), curtain(62, 2, before), curtain(66, 3, before), curtain(46, 4, before), curtain(24, 5, before), curtain(10, 6, before)]
    # The great gate: five tall flames behind whoever comes, that close over it like fingers.
    def fingers(tall, step, thin=1.0, up=0.0, main=True):
        them = [(-36, .8, 17, .2), (-20, .93, 9, .12), (0, 1, 0, .06 if step % 2 else -.06), (20, .93, -9, -.12), (36, .8, -17, -.2)]
        licks = lambda k, w: [lick(x, 47 - up * (1 if i % 2 else .8), tall * high * k * (1 if (i + step) % 2 else .9), w * thin, lean - (10 if x < 0 else -10 if x > 0 else 0), bend)
                              for i, (x, high, lean, bend) in enumerate(them)]
        return [shape("deep", *licks(1, 24))] + ([shape("main", *licks(.62, 13))] if main else [])
    found["fire-fingers"] = [fingers(30, 0, .6, main=False), fingers(66, 1), fingers(93, 0), fingers(93, 1), fingers(93, 0, .95), fingers(66, 1, .7, 24), fingers(32, 0, .5, 52, False)]
    # What turns before the hand: a hoop of fire.
    def hoop(r, across, turn):
        # (A ring seen from aslant: its two halves.)
        halves = [path([(x * across, y) for x, y in part]) for part in ([pol(r, a) for a in range(s, s + 181, 15)] + [pol(r - 8, a) for a in range(s + 180, s - 1, -15)] for s in (0, 180))]
        inner = [path([(x * across, y) for x, y in part]) for part in ([pol(r - 2.6, a) for a in range(s, s + 181, 15)] + [pol(r - 5.4, a) for a in range(s + 180, s - 1, -15)] for s in (0, 180))]
        return [shape("deep", *[lick(px * across, py, 15, 10, a + 90, .45) for a, (px, py) in ((a, pol(r - 4, a)) for a in (turn + 45 * i for i in range(8)))]), shape("deep", *halves), shape("light", *inner)]
    found["fire-hoop"] = [hoop(20, 1, 0), hoop(28, .86, 15), hoop(30, .6, 30), hoop(30, .86, 45), hoop(30, 1, 60)]
    return found


def drawings():
    return fire()


# ---------- moments ----------
# Places are metres of an average man from the feet: X toward whoever did it (the caster's own: the way it looks), Y up, Z toward the viewer.

HAND, HIGH = (.72, 1.22), 1.2          # where the fist is while it gathers; how high what is cast flies (StageEffects.Aim)
THROWN = .4                            # when the clip `cast` lets go
DOWN, UP = math.sin(math.radians(16)), math.cos(math.radians(16))          # how the stage's camera looks down (BattleView.Elevation)


def drawn(drawing, colours, at=0.0, every=.06, size=1.0, place=(0, 0, 0), **more):
    return {"$type": "battle.stage-part.drawn", "at": at, "drawing": drawing, "every": every, "size": size, "place": list(place), "colours": colours, **{k: v for k, v in more.items() if v is not None}}


def stood(size, z, foot=47):
    """How high (Y) a drawing is placed whose lowest point is `foot` below its middle, so that it stands on the ground as far behind the feet (Z below 0) as it is. (Z moves it along
    the view, not over the ground: 0.29 m of its foot for each metre lay under the ground, cut off in a straight line.) What is before the feet stands as if at them."""
    return round(foot / 100 * size + max(0, -z) * DOWN / UP + .02, 3)


def headed(drawing, colours, every, rounds, size, grown, held, begins, slows, z, pictures=4, **more):
    """What flies: it grows from `size` to `grown` over all its pictures while the point `held` of the drawing (its X: its tip, its core) stays at one place of the way (X `begins`; it falls
    back by `slows` a second), so that it begins at the hand and ends at the chest, whatever its size."""
    lasts = every * rounds * pictures
    return drawn(drawing, colours, 0, every, size, (round(begins - held / 100 * size, 3), HIGH, z), rounds=rounds, grows=round(grown / size, 3), moves=[round(slows - held / 100 * (grown - size) / lasts, 3), 0, 0], **more)


def tint(colour, share, lasts, at=0.0, eases=.35):
    return {"$type": "battle.stage-part.tint", "at": at, "lasts": lasts, "colour": colour, "share": share, "eases": eases}


def shake(far, lasts, at=0.0):
    return {"$type": "battle.stage-part.shake", "at": at, "lasts": lasts, "far": far}


def sparks(first, last, place, burst=0, rate=0, lasts=0.0, at=0.0, axis=(0, 1, 0), wide=180, speed=(1.2, 2.6), size=(.06, .11), life=(.25, .5), falls=0.0, shape_=("particle.shard", .55)):
    form = {"$type": shape_[0], "width": shape_[1]} if shape_[0] == "particle.shard" else {"$type": shape_[0]}
    return {"$type": "battle.stage-part.sparks", "at": at,
            "effect": {"shape": form, "startColor": first, "endColor": last, "life": {"min": life[0], "max": life[1]}, "size": {"min": size[0], "max": size[1]}, "speed": {"min": speed[0], "max": speed[1]},
                       "spawn": {"$type": "particle.cone", "axis": list(axis), "halfAngle": wide}, "outlineWidth": 1.2, "gravity": [0, falls, 0], "angle": {"min": 0, "max": 360}, "spin": {"min": -200, "max": 200}, "fadeOut": .4},
            "burst": burst, "rate": rate, "lasts": lasts, "place": list(place)}


def effect(parts, still, seen=.7):
    kinds = {"battle.stage-effect", "battle.stage-part"} | {part["$type"] for part in parts}
    if any(part["$type"].endswith("sparks") for part in parts):
        kinds |= {"particle.effect", "particle.shape", "particle.spawn", "particle.range"} | {part["effect"][key]["$type"] for part in parts if "effect" in part for key in ("shape", "spawn")}
    return {"$types": {kind: 1 for kind in sorted(kinds)}, "parts": parts, "repeats": 0, "stillAt": still, "stillFor": seen}


def fire_moments():
    two, three = {k: FIRE[k] for k in ("deep", "main")}, FIRE
    seal = {k: FIRE[k] for k in ("deep", "light")}
    gold, seal_gold, dim = WARM, {k: WARM[k] for k in ("deep", "light")}, {k: WARM[k] for k in ("deep", "light")}
    found = {}

    # ---------- the caster ----------
    def ring_(colours, size, every=.075, at=0.0):
        return drawn("fire-seal", colours, at, every, size, (0, .03, 0), lies=True)
    def round_(name, colours, at, every, size, z=.75, behind=.3, up=.03, **more):
        """A round of flames on the ground: those before the body, and those behind it. (These no farther behind than the body needs: the ground would cut them off.)"""
        return [drawn(name, colours, at, every, size, (0, up, z), **more), drawn(name + "-behind", colours, at, every, size, (0, round(up + behind * DOWN / UP, 3), -behind), **more)]
    def standing(size, at=.1):
        return round_("fire-rim", two, at, .07, size, 1.1)
    def ball(size, at=.07, every=.055):
        return drawn("fire-gather", three, at, every, size, (HAND[0], HAND[1], .55), moves=[.3, 0, 0])
    embers = lambda: sparks("#ffd45a", "#d8432f", (0, .1, .3), rate=26, lasts=.45, at=.08, wide=50, speed=(1.6, 3), falls=.6)
    found["cast-fire-offensive"] = effect([ring_(seal, 2.1), ball(.85)], .3)
    found["cast-fire-offensive-high"] = effect([ring_(seal, 2.9), *standing(2.9), ball(1.35), embers(), tint(FIRE["main"], .3, .5, .05)], .3)
    # (At all enemies: what was gathered goes where the fire then comes from. Low: thrown to the ground, whence it runs.)
    drops = .07
    found["cast-fire-offensive-many"] = effect([
        ring_(seal, 2.1), ball(.85),
        drawn("fire-bolt", three, THROWN, drops / 4, .8, (1.0, 1.0, .55), moves=[.3 / drops, -.85 / drops, 0], angle=109),
        drawn("fire-ring", seal, THROWN + drops, .06, .95, (1.35, .03, 0), lies=True, ink=False)], .3)
    # (High: thrown up out of the picture, and down it comes as suns.)
    found["cast-fire-offensive-many-high"] = effect([
        ring_(seal, 2.9), *standing(2.9), ball(1.35), drawn("fire-sun", three, THROWN, .05, 1.25, (1.0, 1.5, .55), moves=[3, 21, 0], angle=-98), embers(), tint(FIRE["main"], .3, .5, .05)], .3)
    # (For a help or a call: a small light is lit before the breast, goes up with the hand, and opens over it. `skill` raises it from 0.21 to 0.27 s, and lets go at 0.28 s.)
    RAISED = .21, .27
    def lit(colours, size):
        far = RAISED[1] - RAISED[0]
        return [drawn("fire-wick", colours, .03, (RAISED[0] - .03) / 3, size, (.42, 1.3, .5)),
                drawn("fire-wick-lit", colours, RAISED[0], far, size, (.34, 1.62, .5), moves=[round(-.46 / far, 3), round(.6 / far, 3), 0], grows=1.25)]
    def lamp(size):
        return [*lit(gold, size * 1.1), drawn("fire-lantern", gold, RAISED[1], .055, size, (-.12, 2.3, .3))]
    found["cast-fire-support"] = effect([ring_(seal_gold, 2.1), *lamp(.9)], .3)
    found["cast-fire-support-high"] = effect([ring_(seal_gold, 2.9), *lamp(1.35), drawn("fire-lights", dim, .08, .08, 1.9, (0, .95, .7), ink=False), tint(WARM["light"], .35, .55)], .3)
    def turning(size):
        return [*lit(three, .95 * size), drawn("fire-hoop", seal, RAISED[1], .055, size, (-.12, 2.3, .3))]
    found["cast-fire-summon"] = effect([ring_(seal, 2.1), *turning(1.0)], .3)
    found["cast-fire-summon-high"] = effect([ring_(seal, 2.9), *standing(2.9), *turning(1.5), tint(FIRE["main"], .3, .5, .05)], .3)

    # ---------- at one enemy ----------
    # (A bolt is held by its tip, the great sun by its core.)
    found["flies-fire-offensive"] = effect([headed("fire-bolt", three, .045, 3, .62, 1.9, -48, -.36, 0, .7), sparks("#ffd45a", "#d8432f", (.2, HIGH, .5), rate=45, lasts=.36, speed=(.2, .8), wide=180)], .1, .15)
    found["flies-fire-offensive-high"] = effect([headed("fire-sun", three, .05, 3, 1.25, 2.75, -17, -.3, 1.4, .7), sparks("#ffd45a", "#d8432f", (.3, HIGH, .4), rate=70, lasts=.5, speed=(.4, 1.4), size=(.08, .15))], .1, .15)
    found["impact-fire-offensive"] = effect([
        drawn("fire-sweep", three, 0, .06, 2.1, (-.5, 1.16, -.4)),
        drawn("fire-flash", three, 0, .045, .95, (.2, 1.1, .65)),
        tint(CHAR, .7, .34, eases=.25), sparks("#ffd45a", "#d8432f", (.1, 1.1, .4), burst=9, axis=(-1, .3, 0), wide=60, speed=(1.8, 3.4), falls=-3)], .14)
    # (The column begins with the hit, as high as the chest: the great sun mustn't shrink away first.)
    found["impact-fire-offensive-high"] = effect([
        drawn("fire-ring", seal, 0, .075, 3.4, (0, .03, 0), lies=True),
        drawn("fire-pillar", three, 0, .07, 2.9, (0, stood(2.9, -.4, 50), -.4)),
        drawn("fire-tongues", two, .045, .07, 1.15, (0, stood(1.15, .6, 46), .6)),
        drawn("fire-break", three, 0, .045, 1.95, (.12, 1.2, .8)),
        tint(CHAR, .75, .45, eases=.25), shake(6, .22), sparks("#ffd45a", "#d8432f", (0, .6, .5), burst=20, wide=60, speed=(2.5, 5), size=(.08, .15), life=(.35, .65), falls=-4)], .17)

    # ---------- at all ----------
    found["flies-fire-offensive-many"] = effect([drawn("fire-run", two, 0, .05, 1.1, (0, .5, .5), rounds=4), sparks("#ffd45a", "#d8432f", (.3, .3, .5), rate=30, lasts=.4, speed=(.6, 1.6), wide=50)], .1, .15)
    found["impact-fire-offensive-many"] = effect([
        drawn("fire-surge", two, 0, .07, 1.75, (0, stood(1.75, -.4, 46), -.4)),
        drawn("fire-tongues", two, 0, .07, .85, (0, stood(.85, .6, 46), .6)),
        tint(CHAR, .65, .34, eases=.25), sparks("#ffd45a", "#d8432f", (0, .5, .5), burst=6, wide=45, speed=(2, 3.6), falls=-3)], .1)
    # (Steeply, so that it doesn't cross the caster, who stands near in a small fight; its core comes to the chest.)
    falls, big, far, high = .34, 1.3, 1.5, 4.4
    lean = math.atan2(high, far)
    ends = (.1 + .17 * big * math.cos(lean), 1.15 + .17 * big * math.sin(lean))
    found["falls-fire-offensive-many-high"] = effect([drawn("fire-sun", three, 0, falls / 4, big, (round(ends[0] + far, 3), round(ends[1] + high, 3), .6), moves=[round(-far / falls, 3), round(-high / falls, 3), 0], angle=round(math.degrees(lean), 1))], .2, .15)
    found["impact-fire-offensive-many-high"] = effect([
        drawn("fire-ring", seal, 0, .07, 2.3, (0, .03, 0), lies=True),
        drawn("fire-pillar", three, 0, .065, 1.8, (0, stood(1.8, -.4, 50), -.4)),
        drawn("fire-tongues", two, .045, .065, .9, (0, stood(.9, .6, 46), .6)),
        drawn("fire-break", three, 0, .045, 1.2, (.1, 1.15, .8)),
        tint(CHAR, .7, .4, eases=.25), shake(3, .18), sparks("#ffd45a", "#d8432f", (0, .6, .5), burst=9, wide=60, speed=(2.5, 4.5), size=(.08, .13), falls=-4)], .2)

    # ---------- nothing hit ----------
    # What will miss is aimed beside its target from the first (BESIDE), so it comes here behind it, and goes on.
    def smoke(at, size, x, y, z, moves=(-.4, .5, 0)):
        return drawn("fire-smoke", SMOKE, at, .08, size, (x, y, z), moves=list(moves))
    dust = lambda: drawn("dust", {"dust": "#dcc391"}, .08, .08, 1.15, (-.42, .46, .25))
    def goes_on(part, behind, every, pictures, moves, shrinks, x=0.0):
        """The part of what flew, from where it was as it came (its aim `behind` its target) on: as large, in the same place."""
        share = BESIDE["takes"][part["drawing"]] / (part["every"] * part["rounds"] * 4)
        size = part["size"] * (1 + (part.get("grows", 1) - 1) * share)
        place, came = part["place"], [a * BESIDE["takes"][part["drawing"]] for a in part.get("moves", (0, 0, 0))]
        z = (place[2] * UP - behind) / UP
        return drawn(part["drawing"], part["colours"], 0, every / pictures * 4, round(size, 3), (round(.3 + place[0] + came[0] + x, 3), round(place[1] + (place[2] - z) * DOWN, 3), round(z, 3)), moves=list(moves), grows=shrinks)
    for high in ("", "-high"):
        flew = goes_on(found["flies-fire-offensive" + high]["parts"][0], BESIDE["flies"], .05 if high else .04, 4, (-6 if high else -7.5, 0, 0), .4)
        x, y, z = flew["place"]
        found["miss-fire-offensive" + high] = effect([flew, smoke(.18 if high else .15, 1.25 if high else .9, round(x - 1.45, 3), y, z), dust()], .07, .6)
    ran = found["flies-fire-offensive-many"]["parts"][0]
    # (Its smoke stays low, on the ground well behind the heels: close behind a crouching body it seemed to come out of it.)
    found["miss-fire-offensive-many"] = effect([goes_on(ran, BESIDE["runs"], .05, 4, (-2.8, -1.1, 0), .35), smoke(.17, .72, -.6, stood(.72, -.4, 34), -.4, (0, .1, 0))], .07, .6)
    # (The fallen sun goes out on the ground beside, small, before whoever stands farther off.)
    x, y, z = BESIDE["falls"]
    found["miss-fire-offensive-many-high"] = effect([drawn("fire-ring", seal, 0, .06, 1.2, (x, .03 + y, z), lies=True), drawn("fire-tongues", two, 0, .06, .7, (x, y + stood(.7, 0, 46), z)), smoke(.18, .85, x + .1, y + .5, z, (0, .5, 0))], .1, .6)

    # ---------- help ----------
    def lights(size, at):
        return drawn("fire-lights", dim, at, .08, size, (0, .95, .7), ink=False)
    def candles_(size, at=0.0):
        return round_("fire-candles", gold, at, .085, size, .8, .25, .05, ink=False)
    found["impact-fire-support"] = effect([*candles_(1.7), lights(1.8, .1), tint(WARM["light"], .55, .62, eases=.45)], .3)
    # (Wings no wider than leave whoever stands beside to be seen: the same at one and at all.)
    found["impact-fire-support-high"] = effect([*candles_(1.8), drawn("fire-wings", gold, .04, .085, 2.0, (0, 1.32, -.5)), lights(1.8, .1), tint(WARM["light"], .65, .66, eases=.45)], .3)

    # ---------- a call ----------
    # (All of it is over as the newcomer stands: 0.72 s, `CastTimes.Opens` + `Comes` + `AfterCall`.)
    gate = seal | {"hole": "#2a0f0c"}
    def hedge(size, at):
        return round_("fire-curtain", two, at, .075, size, up=round(.34 * size, 3))
    found["impact-fire-summon"] = effect([drawn("fire-gate", gate, 0, .08, 1.9, (0, .03, 0), lies=True), *hedge(1.75, .14), tint(CHAR, .85, .66, .08, .3)], .4)
    found["impact-fire-summon-high"] = effect([
        drawn("fire-gate", gate, 0, .08, 2.7, (0, .03, 0), lies=True), *hedge(2.3, .14), drawn("fire-fingers", two, .1, .088, 2.8, (0, stood(2.8, -.5, 49), -.5)),
        sparks("#ffd45a", "#d8432f", (0, .1, .4), rate=40, lasts=.4, at=.1, wide=30, speed=(2, 4), life=(.2, .35), falls=.4), tint(CHAR, .85, .68, .08, .3), shake(4, .3, .12)], .45)
    return found


# Where what will miss is aimed, metres from whoever it misses over the ground (Z: behind, away from the viewer): the cast knows it before anything flies. A flight passes behind the
# neck, a run behind the feet, a fall comes down between the ranks. (`takes`: how long each was on its way in the films, so that it goes on as large as it came.)
BESIDE = {"flies": 1.2, "runs": .9, "falls": (.6, .43, -1.56), "takes": {"fire-bolt": .257, "fire-sun": .322, "fire-run": .2}}


def fire_others():
    """The other ways, for the questions the samples ask: the same names in a folder of their own."""
    two = {k: FIRE[k] for k in ("deep", "main")}
    found, others = fire_moments(), {}
    def larger(record, by, up):
        """All of a moment's drawings larger, still about the same place on the body."""
        for part in record["parts"]:
            if "size" in part:
                part["size"] = round(part["size"] * by, 3)
                if up and not part.get("lies"):
                    part["place"][1] = round(up + (part["place"][1] - up) * by, 3)
        return record
    # The sign on the ground: flames standing on it at every tier.
    others["cast-fire-offensive"] = found["cast-fire-offensive"]
    others["cast-fire-offensive"]["parts"][1:1] = [part | {"size": 2.1} for part in found["cast-fire-offensive-high"]["parts"][1:3]]
    # The high tiers: the low one's drawings, only larger.
    others["cast-fire-offensive-high"] = larger(fire_moments()["cast-fire-offensive"], 1.45, 0)
    others["flies-fire-offensive-high"] = larger(found["flies-fire-offensive"], 1.6, HIGH)
    others["impact-fire-offensive-high"] = larger(found["impact-fire-offensive"], 1.5, 1.12)
    # A help thrown as harm is: what gathers does so before the fist.
    others["cast-fire-support"] = found["cast-fire-support"]
    others["cast-fire-support"]["parts"][1] |= {"place": [HAND[0], HAND[1], .55]}
    others["cast-fire-support"]["parts"][2:] = [part | {"place": [HAND[0], HAND[1], .55], "at": .21} for part in others["cast-fire-support"]["parts"][3:]]
    return others


def moments():
    return fire_moments()


def other_ways():
    return fire_others()


# ---------- what is written ----------


def files():
    """The records as they are written, by their paths under FOLDER."""
    found = {f"stage-drawings/{name}.json": draw.record(pictures) for name, pictures in drawings().items()}
    found |= {f"stage-effects/{name}.json": record for name, record in moments().items()}
    return found | {f"stage-effects-other/{name}.json": record for name, record in other_ways().items()}


def text(record):
    return json.dumps(record, indent=2) + "\n"


def corners_of(outline):
    """The corners of an outline as the checks see it: a curve by five points on it, an arc by its ends."""
    found, at = [], None
    for letter, numbers in re.findall(r"([MLCAZ])([^MLCAZ]*)", outline):
        n = [float(one) for one in numbers.replace(",", " ").split()]
        if letter in "ML":
            found += [(n[i], n[i + 1]) for i in range(0, len(n), 2)]
        elif letter == "A":
            found += [(n[i + 5], n[i + 6]) for i in range(0, len(n), 7)]
        elif letter == "C":
            for i in range(0, len(n), 6):
                a, b, c, d = found[-1], n[i:i + 2], n[i + 2:i + 4], n[i + 4:i + 6]
                found += [tuple((1 - t) ** 3 * a[k] + 3 * (1 - t) ** 2 * t * b[k] + 3 * (1 - t) * t * t * c[k] + t ** 3 * d[k] for k in (0, 1)) for t in (.2, .4, .6, .8, 1)]
    return found


def crosses(corners):
    """Whether an outline goes over itself: it would have a hole or a knot there. (Two sides that only touch don't.)"""
    def side(a, b, c):
        return (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
    sides = [(a, b) for a, b in zip(corners, corners[1:] + corners[:1]) if math.dist(a, b) > .01]
    for i, (a, b) in enumerate(sides):
        for j in range(i + 2, len(sides) - (i == 0)):
            c, d = sides[j]
            if side(a, b, c) * side(a, b, d) < -1e-3 and side(c, d, a) * side(c, d, b) < -1e-3:
                return True
    return False


LONGEST = 1.05          # how long a moment may be seen, seconds
CLOSED = .72            # a call's gate is shut then: the newcomer stands and the next beat begins (`CastTimes.Opens` + `Comes` + `AfterCall`)
HIDDEN = 1 / 7          # how long chest and face may be hidden, seconds
BENEATH = .03           # how much of a part the ground may hide, metres: no more than its ink line

# Where what flies leaves and arrives, metres before the one and the other (StageEffects.Leaves, Arrives); how long its way takes, the shortest and the longest (CastTimes.FlightOf).
LEAVES, ARRIVES, WAYS = .7, .3, {"": (.16, .38), "-high": (.2, .46)}

# The moments an element has. (One whose harm comes from the sky or out of the ground gets a list of its own, without `flies`.)
MOMENTS = [f"{moment}-{{}}-{kind}" for moment in ("cast", "impact") for kind in ("offensive", "offensive-high", "offensive-many", "offensive-many-high", "support", "support-high", "summon", "summon-high")] \
    + [f"miss-{{}}-offensive{way}" for way in ("", "-high", "-many", "-many-high")] + ["flies-{}-offensive", "flies-{}-offensive-high", "flies-{}-offensive-many", "falls-{}-offensive-many-high"]
ELEMENTS = {"fire": MOMENTS}


def runs(part, drawings_):
    """How long a drawn part is seen."""
    return part["every"] * part.get("rounds", 1) * len(drawings_[part["drawing"]]["pictures"])


def seen_until(record, drawings_):
    """When the last drawing of a moment is gone, seconds after it began."""
    return max(part["at"] + runs(part, drawings_) for part in record["parts"] if "drawing" in part)


def shown(part, drawings_, since, colour=None):
    """The outlines of a part (of one of its colours) that are seen `since` seconds after it began, as corners in metres across and up as the camera sees them, and where its Z cuts the ground there."""
    pictures = drawings_[part["drawing"]]["pictures"]
    now, share = int(since / part["every"] + 1e-6), since / runs(part, drawings_)
    if since < 0 or now >= len(pictures) * part.get("rounds", 1):
        return [], 0
    size, angle = part["size"] * (1 + (part.get("grows", 1) - 1) * share) / 100, math.radians(part.get("angle", 0))
    x, y, z = (a + b * since for a, b in zip(part["place"], part.get("moves", (0, 0, 0))))
    turned = lambda px, py: (x + (px * math.cos(angle) + py * math.sin(angle)) * size, y * UP + (px * math.sin(angle) - py * math.cos(angle)) * size)
    return [[turned(*corner) for corner in corners_of(outline)] for one in pictures[now % len(pictures)]["shapes"] if colour in (None, one["colour"]) for outline in re.findall(r"M[^Z]*Z", one["outline"])], y * UP - (y + DOWN * z) / UP


def within(point, corners):
    """Whether a point lies in an outline."""
    inside, (x, y) = False, point
    for (ax, ay), (bx, by) in zip(corners, corners[1:] + corners[:1]):
        if (ay > y) != (by > y) and x < (bx - ax) * (y - ay) / (by - ay) + ax:
            inside = not inside
    return inside


# Chest and face of whoever stands there, as the camera sees them: points of them.
FACE = [(x / 10, y / 10 * UP) for x in (-2, -1, 0, 1, 2) for y in (12, 13, 14, 15, 16, 17)]


def cut_and_hidden(name, record, drawings_):
    """The parts the ground cuts off in a straight line, and how long what is before the body hides chest and face."""
    found, standing = [], [part for part in record["parts"] if "drawing" in part and not part.get("lies") and drawings_.get(part["drawing"])]
    for part in standing:
        worst = 0
        for k in range(int(runs(part, drawings_) * 60)):
            outlines, ground = shown(part, drawings_, k / 60)
            for corners in outlines:
                low = min(y for _, y in corners)
                if low < ground < max(y for _, y in corners):
                    worst = max(worst, ground - low)
        if worst > BENEATH:
            found.append(f"{name}: the ground cuts {worst:.2f} m off {part['drawing']} (Z {part['place'][2]})")
    if not name.startswith(("stage-effects/flies-", "stage-effects/falls-", "stage-effects-other/flies-")):
        hidden = 0
        for k in range(int(max((part["at"] + runs(part, drawings_) for part in standing), default=0) * 60) + 1):
            before = [corners for part in standing if part["place"][2] > 0 for corners in shown(part, drawings_, k / 60 - part["at"])[0]]
            hidden += sum(any(within(point, corners) for corners in before) for point in FACE) > len(FACE) / 8
        if hidden / 60 > HIDDEN:
            found.append(f"{name}: chest and face are hidden for {hidden / 60:.2f} s")
    return found


def thrown_and_there(element, records, drawings_):
    """What flies to one enemy, against the ball before it and the hit after it: it goes on from the hand, its core doesn't pass the body, and the hit isn't smaller than what came."""
    found = []
    for high in ("", "-high"):
        names = [f"stage-effects/{moment}-{element}-offensive{high}.json" for moment in ("cast", "flies", "impact")]
        if any(name not in records for name in names):
            continue
        cast, flight, hit = ([part for part in records[name]["parts"] if "drawing" in part and not part.get("lies") and part["drawing"] in drawings_] for name in names)
        ball = next((part for part in cast if part["drawing"].endswith("-gather")), None)
        if not (ball and flight and hit):
            found.append(f"{names[0]}: no ball, or nothing that flies or strikes")
            continue
        def core(part, since):
            """Where the brightest of it is, X."""
            corners = [x for outline in shown(part, drawings_, since, "light")[0] for x, _ in outline]
            return (min(corners) + max(corners)) / 2 if corners else 0
        held, leaves = core(ball, THROWN - ball["at"] - .01), LEAVES - core(flight[0], 0)
        if leaves < held - .05:  # (five centimetres are a pixel or two)
            found.append(f"{names[1]}: it leaves {held - leaves:.2f} m behind the ball in the hand")
        near, far = WAYS[high]
        passed = min(ARRIVES + core(flight[0], near + (far - near) * k / 10) for k in range(11))
        if passed < 0:
            found.append(f"{names[1]}: its core is {-passed:.2f} m behind the body as it strikes")
        tall = lambda parts, since: (lambda ys: max(ys) - min(ys))([y for part in parts for outline in shown(part, drawings_, since - part["at"])[0] for _, y in outline] or [0, 0])
        if tall(hit, .01) < tall(flight[:1], far):
            found.append(f"{names[2]}: it begins {tall(hit, .01):.2f} m high, and what came was {tall(flight[:1], far):.2f} m")
    return found


def problems(records):
    """What couldn't be seen, or not well, of the records by their paths."""
    found = []
    drawn_ = {name[len("stage-drawings/"):-5]: record for name, record in records.items() if name.startswith("stage-drawings/")}
    shared = {name[:-5]: json.load(open(os.path.join(draw.FOLDER, name), encoding="utf-8")) for name in os.listdir(draw.FOLDER)}
    for name in sorted(set(drawn_) & set(shared)):
        found.append(f"{name}: the game has a drawing of that name")
    colours = {name: {one["colour"] for picture in record["pictures"] for one in picture["shapes"]} for name, record in (shared | drawn_).items()}
    for name, record in drawn_.items():
        for i, picture in enumerate(record["pictures"]):
            if not picture["shapes"]:
                found.append(f"{name}, picture {i}: empty")
            for one in picture["shapes"]:
                if not one["outline"]:
                    found.append(f"{name}, picture {i}: {one['colour']} has no outline")
                for outline in re.findall(r"M[^Z]*Z", one["outline"]):
                    corners = corners_of(outline)
                    if max(max(abs(x), abs(y)) for x, y in corners) > 52:
                        found.append(f"{name}, picture {i}: {one['colour']} leaves the square")
                    if crosses(corners):
                        found.append(f"{name}, picture {i}: {one['colour']} crosses itself")
    used = set()
    for path_, record in records.items():
        if path_.startswith("stage-drawings/"):
            continue
        for part in record["parts"]:
            if "drawing" not in part:
                continue
            what = part["drawing"]
            used.add(what)
            if what not in colours:
                found.append(f"{path_}: no drawing {what}")
                continue
            if set(part["colours"]) != colours[what]:
                found.append(f"{path_}: {what} has the colours {', '.join(sorted(colours[what]))}")
            over = part["at"] + runs(part, shared | drawn_)
            if "impact-" in path_ and "-summon" in path_ and over > CLOSED + 1e-6:
                found.append(f"{path_}: {what} is seen until {over:.2f} s, and the next beat begins at {CLOSED:.2f} s")
            if over > LONGEST and "flies-" not in path_:
                found.append(f"{path_}: {what} is seen until {over:.2f} s")
            if "flies-" in path_ and over < (.46 if "-high" in path_ else .62 if "-many" in path_ else .38):
                found.append(f"{path_}: {what} is gone after {over:.2f} s, before the longest way ends")
        if not re.fullmatch(r"stage-effects(-other)?/(cast|flies|falls|impact|miss)-[a-z]+-(offensive|support|summon)(-many)?(-high)?\.json", path_):
            found.append(f"{path_}: no name of a spell's moment")
        if set(part["drawing"] for part in record["parts"] if "drawing" in part) <= set(colours):
            found += cut_and_hidden(path_, record, shared | drawn_)
    named = {f"stage-effects/{moment.format(element)}.json" for element, them in ELEMENTS.items() for moment in them}
    found += [f"{name}: missing, the game would show nothing or a plainer one" for name in sorted(named - set(records))]
    for element in ELEMENTS:
        found += thrown_and_there(element, records, shared | drawn_)
    return found + [f"{name}: nothing shows it" for name in sorted(set(drawn_) - used)]


def there():
    """The files that lie in the folder, by their paths."""
    return {os.path.relpath(os.path.join(folder, name), FOLDER).replace(os.sep, "/"): os.path.join(folder, name) for folder, _, names in os.walk(FOLDER) for name in names}


def main():
    records, lying = files(), there()
    if "--times" in sys.argv[1:]:
        them = {name[:-5]: json.load(open(os.path.join(draw.FOLDER, name), encoding="utf-8")) for name in os.listdir(draw.FOLDER)} | {name[15:-5]: record for name, record in records.items() if name.startswith("stage-drawings/")}
        for name, record in records.items():
            if name.startswith("stage-effects/"):
                print(f"{seen_until(record, them):.2f} s  {name[14:-5]}")
        return
    if "--check" in sys.argv[1:]:
        wrong = [name for name, record in records.items() if name not in lying or open(lying[name], encoding="utf-8").read() != text(record)] + sorted(set(lying) - set(records))
        seen = problems(records)
        if wrong:
            print("not what spells.py draws: " + ", ".join(wrong))
        for one in seen:
            print(one)
        sys.exit(1 if wrong or seen else 0)
    for name in set(lying) - set(records):
        os.remove(lying[name])
    for name, record in records.items():
        file = os.path.join(FOLDER, name)
        os.makedirs(os.path.dirname(file), exist_ok=True)
        open(file, "w", encoding="utf-8").write(text(record))


if __name__ == "__main__":
    main()
