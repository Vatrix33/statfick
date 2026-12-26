#!/usr/bin/env python3
"""Draws how spells look on the battle's stage (GM7 step D1; Docs/Game/Magic.md): SAMPLES, for the user to judge. It writes the
records `battle.stage-drawing` and `battle.stage-effect` into samples/data/battle/, laid out as the game's data is, so that the
films read the folder over the game's (as a mod's) and a later step only moves the files. Nothing of it is in the game.

    spells.py            writes them
    spells.py --check    says which file isn't what this draws, and what couldn't be seen well: an outline that crosses itself or
                         leaves its square, a colour or a drawing that isn't there, a moment that lasts too long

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
SMOKE = {"smoke": "#8d7b70", "ash": "#c9b8a5"}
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
    found["fire-seal"] = [seal(16, 0, 0), seal(30, 6, 0), seal(36, 13, 8), seal(36, 14, 16), seal(36, 14, 24), seal(36, 14, 32), seal(37, 12, 40), seal(39, 8, 48, 6), seal(42, 0, 0, 3.4, False)]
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
    def gather(far, r, turn, long=17):
        shapes = [shape("main", *[lick(*pol(far, a), long, 9, a + 90 + 62, .3) for a in (turn + 72 * i for i in range(5))])] if far else []
        if r:
            shapes += [shape("deep", wheel(8, r * .72, r * 1.35, .35, turn)), shape("main", wheel(8, r * .5, r * .92, .35, turn + 20)), shape("light", circle(0, 0, r * .42))]
        return shapes
    found["fire-gather"] = [gather(34, 0, 0), gather(28, 8, 36), gather(21, 14, 72), gather(0, 20, 100), gather(0, 25, 130), gather(0, 22, 160)]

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
    # A blossom of flames that opens round whoever is struck, turning, and flies apart.
    def loose(count, near, long, wide, turn, name="main", more=0.0):
        return [shape(name, *[lick(*pol(near * (1 if i % 2 else .86), a), long * (1 if i % 2 else .72), wide, a + 90 + 24 + more, .35) for i, a in enumerate(turn + 360 * i / count for i in range(count))])]
    def blossom(turn, outer, deep=True):
        shapes = [shape("deep", wheel(11, outer * .56, outer, .5, turn, .74, squeeze=.92, lift=.22))] if deep else []
        return shapes + [shape("main", wheel(9, outer * .42, outer * .74, .5, turn + 10, .72, squeeze=.92, lift=.22)), shape("light", wheel(7, outer * .24, outer * .46, .45, turn + 4, .8, squeeze=.92, lift=.2))]
    found["fire-burst"] = [blossom(0, 25), blossom(16, 43), blossom(30, 45), loose(9, 25, 24, 15, 30, "deep") + loose(9, 26, 15, 8, 30), loose(8, 35, 15, 10, 50, "deep"), loose(6, 42, 8, 6, 68, "main")]
    # Where what flew bursts, before the body: gone in three pictures.
    found["fire-flash"] = [[shape("main", wheel(7, 18, 34, .4, 0, .75)), shape("light", wheel(7, 11, 21, .4, 12, .8))],
                           [shape("deep", *[lick(*pol(22, a), 24, 13, a + 90 + 20, .3) for a in (12, 84, 156, 228, 300)]), shape("light", star(random.Random(2), 7, 17, 9, .1))],
                           [shape("main", *[lick(*pol(36, a), 12, 8, a + 90 + 20, .3) for a in (20, 92, 164, 236, 308)])]]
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
    found["fire-pillar"] = [pillar(30, 36, 0), pillar(70, 44, 1), pillar(86, 46, 2), pillar(86, 46, 3), pillar(86, 40, 4, .62),
                            [shape("deep", lick(-9, 14, 40, 15, -8, -.2), lick(9, -4, 40, 15, 6, .2)), shape("main", lick(-9, 9, 24, 8, -8, -.2), lick(9, -10, 24, 8, 6, .2))],
                            [shape("main", lick(-12, -14, 18, 9, -10, -.2), lick(12, -26, 18, 9, 8, .2))]]
    # A ring that runs outward over the ground (it lies).
    found["fire-ring"] = [seal(18, 10, 0, 11), seal(28, 13, 6, 10), seal(37, 12, 12, 7), seal(44, 6, 18, 4, False)]
    # Flames that shoot up out of the ground round the legs, leaning outward.
    def surge(tall, spread, foot=46, thin=1.0, main=True):
        them = [(-22, .62, -34), (22, .66, 34), (-12, .86, -17), (12, .82, 18), (0, 1, 0)]
        licks = lambda k, w: [lick(x * spread, foot, tall * high * k, w * thin, lean * spread, .2 if lean > 0 else -.2 if lean < 0 else .08) for x, high, lean in them]
        return [shape("deep", *licks(1, 24))] + ([shape("main", *licks(.66, 14))] if main else [])
    found["fire-surge"] = [surge(34, .7), surge(76, .8), surge(82, .76), surge(74, .83, 28, .72), surge(42, 1, 2, .6, False)]
    # Flames that run along the ground, their tips blown back.
    def run(step):
        them = [(-34, 34, 20, 10), (-17, 54, 24, 20), (4, 46, 22, 28), (21, 32, 18, 36), (33, 18, 12, 44)]
        licks = lambda k, w: [lick(x, 44, long * k * (1 if (i + step) % 2 else .76), wide * w, lean, .24) for i, (x, long, wide, lean) in enumerate(them)][::-1]
        return [shape("deep", *licks(1, 1)), shape("main", *licks(.62, .6))]
    found["fire-run"] = [run(0), run(1), run(2), run(3)]
    # It goes out: smoke that curls up.
    dice = random.Random(4)
    def smoke(*puffs):
        return [shape("smoke", *[cloud(dice, r, r * .82, 7, (x, y)) for x, y, r in puffs]), shape("ash", *[cloud(dice, r * .55, r * .42, 6, (x + r * .12, y - r * .2)) for x, y, r in puffs])]
    found["fire-smoke"] = [smoke((0, 16, 14)), smoke((3, 6, 20), (-14, 18, 10)), smoke((-4, -6, 20), (12, 10, 12)), smoke((5, -20, 14), (-8, -4, 9)), smoke((-2, -32, 8), (9, -18, 5))]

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
    found["fire-lantern"] = [lantern(6, 0), lantern(11, 18), lantern(15, 28), lantern(17, 34), lantern(18, 37), lantern(18, 36), lantern(0, 44, True)]

    # ---------- a call ----------
    # A gate in the ground (it lies): a ring of flames round a dark hole that opens, stays and closes.
    def gate(r, turn, hole=.78):
        return [shape("deep", wheel(14, r * .9, r * 1.24, .35, turn, .86)), shape("light", circle(0, 0, r * .9, steps=28)), shape("hole", circle(0, 0, r * hole, steps=28))]
    found["fire-gate"] = [gate(10, 0), gate(24, 6), gate(35, 12), gate(38, 18), gate(38, 24), gate(38, 30), gate(38, 36), gate(37, 42), gate(28, 48), gate(14, 54)]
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
    found["fire-fingers"] = [fingers(26, 0), fingers(66, 1), fingers(93, 0), fingers(93, 1), fingers(93, 0, .95), fingers(66, 1, .7, 24), fingers(32, 0, .5, 52, False)]
    # What turns before the hand: a hoop of fire.
    def hoop(r, across, turn):
        # (A ring seen from aslant: its two halves.)
        halves = [path([(x * across, y) for x, y in part]) for part in ([pol(r, a) for a in range(s, s + 181, 15)] + [pol(r - 8, a) for a in range(s + 180, s - 1, -15)] for s in (0, 180))]
        inner = [path([(x * across, y) for x, y in part]) for part in ([pol(r - 2.6, a) for a in range(s, s + 181, 15)] + [pol(r - 5.4, a) for a in range(s + 180, s - 1, -15)] for s in (0, 180))]
        return [shape("deep", *[lick(px * across, py, 15, 10, a + 90, .45) for a, (px, py) in ((a, pol(r - 4, a)) for a in (turn + 45 * i for i in range(8)))]), shape("deep", *halves), shape("light", *inner)]
    found["fire-hoop"] = [hoop(12, 1, 0), hoop(22, .86, 15), hoop(28, .6, 30), hoop(30, .86, 45), hoop(30, 1, 60), hoop(30, .7, 75)]
    return found


def drawings():
    return fire()


# ---------- moments ----------
# Places are metres of an average man from the feet: X toward whoever did it (the caster's own: the way it looks), Y up, Z toward the viewer.

HAND, HIGH = (.72, 1.22), 1.2          # where the fist is while it gathers; how high what is cast flies (StageEffects.Aim)


def drawn(drawing, colours, at=0.0, every=.06, size=1.0, place=(0, 0, 0), **more):
    return {"$type": "battle.stage-part.drawn", "at": at, "drawing": drawing, "every": every, "size": size, "place": list(place), "colours": colours, **{k: v for k, v in more.items() if v is not None}}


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
    def standing(size, at=.1):
        return [drawn("fire-rim", two, at, .07, size, (0, .03, .75)), drawn("fire-rim-behind", two, at, .07, size, (0, .03, -.75))]
    def ball(size, at=.07, every=.055):
        return drawn("fire-gather", three, at, every, size, (HAND[0], HAND[1], .55), moves=[.5, 0, 0])
    found["cast-fire-offensive"] = effect([ring_(seal, 2.1), ball(.85)], .3)
    found["cast-fire-offensive-high"] = effect([ring_(seal, 2.9), *standing(2.9), ball(1.35), sparks("#ffd45a", "#d8432f", (0, .1, .3), rate=26, lasts=.45, at=.08, wide=50, speed=(1.6, 3), falls=.6), tint(FIRE["main"], .3, .5, .05)], .3)
    def lamp(size, at=.05):
        return drawn("fire-lantern", gold, at, .07, size, (0, 2.35, .3))
    found["cast-fire-support"] = effect([ring_(seal_gold, 2.1), lamp(.9)], .3)
    found["cast-fire-support-high"] = effect([ring_(seal_gold, 2.9), lamp(1.35), drawn("fire-lights", dim, .08, .08, 1.9, (0, .95, .7), ink=False), tint(WARM["light"], .35, .55)], .3)
    def turning(size, at=.05):
        return drawn("fire-hoop", seal, at, .075, size, (0, 2.3, .3))
    found["cast-fire-summon"] = effect([ring_(seal, 2.1), turning(1.0)], .3)
    found["cast-fire-summon-high"] = effect([ring_(seal, 2.9), *standing(2.9), turning(1.5), tint(FIRE["main"], .3, .5, .05)], .3)

    # ---------- at one enemy ----------
    found["flies-fire-offensive"] = effect([drawn("fire-bolt", three, 0, .045, .85, (.2, HIGH, .7), rounds=3, grows=2), sparks("#ffd45a", "#d8432f", (.45, HIGH, .5), rate=45, lasts=.36, speed=(.2, .8), wide=180)], .1, .15)
    found["flies-fire-offensive-high"] = effect([drawn("fire-sun", three, 0, .05, 1.2, (-.15, HIGH, .7), rounds=3, grows=2.6), sparks("#ffd45a", "#d8432f", (.6, HIGH, .4), rate=70, lasts=.5, speed=(.4, 1.4), size=(.08, .15))], .1, .15)
    found["impact-fire-offensive"] = effect([
        drawn("fire-burst", three, 0, .06, 2.2, (0, 1.12, -.6)),
        drawn("fire-flash", three, 0, .045, .95, (.2, 1.1, .65)),
        tint(CHAR, .7, .34, eases=.25), sparks("#ffd45a", "#d8432f", (.1, 1.1, .4), burst=9, speed=(1.8, 3.4), falls=-3)], .1)
    found["impact-fire-offensive-high"] = effect([
        drawn("fire-ring", seal, 0, .075, 3.4, (0, .03, 0), lies=True),
        drawn("fire-pillar", three, .02, .07, 2.9, (0, 1.36, -.5)),
        drawn("fire-surge", two, .02, .07, 1.15, (0, .53, .7)),
        drawn("fire-flash", three, 0, .05, 1.5, (.15, 1.1, .8)),
        tint(CHAR, .75, .45, eases=.25), shake(6, .22), sparks("#ffd45a", "#d8432f", (0, .6, .5), burst=20, wide=60, speed=(2.5, 5), size=(.08, .15), life=(.35, .65), falls=-4)], .17)

    # ---------- at all ----------
    found["flies-fire-offensive-many"] = effect([drawn("fire-run", two, 0, .05, 1.1, (0, .5, .5), rounds=4), sparks("#ffd45a", "#d8432f", (.3, .3, .5), rate=30, lasts=.4, speed=(.6, 1.6), wide=50)], .1, .15)
    found["impact-fire-offensive-many"] = effect([
        drawn("fire-surge", two, 0, .07, 1.75, (0, .8, -.6)),
        drawn("fire-surge", two, 0, .07, .85, (0, .39, .65)),
        tint(CHAR, .65, .34, eases=.25), sparks("#ffd45a", "#d8432f", (0, .5, .5), burst=6, wide=45, speed=(2, 3.6), falls=-3)], .1)
    falls = .34
    found["falls-fire-offensive-many-high"] = effect([drawn("fire-sun", three, 0, falls / 4, 1.6, (2.5, 5.2, .6), moves=[-2.4 / falls, -4.1 / falls, 0], angle=59.7)], .2, .15)
    found["impact-fire-offensive-many-high"] = effect([
        drawn("fire-ring", seal, 0, .07, 2.3, (0, .03, 0), lies=True),
        drawn("fire-burst", three, 0, .06, 2.3, (0, 1.05, -.6)),
        drawn("fire-surge", two, .04, .07, .95, (0, .44, .65)),
        tint(CHAR, .7, .4, eases=.25), shake(3, .18), sparks("#ffd45a", "#d8432f", (0, .6, .5), burst=9, wide=60, speed=(2.5, 4.5), size=(.08, .13), falls=-4)], .1)

    # ---------- nothing hit ----------
    smoke = drawn("fire-smoke", SMOKE, .12, .08, .62, (-1.25, 1.35, -.5), moves=[-.4, .5, 0])
    found["miss-fire-offensive"] = effect([drawn("fire-bolt", three, 0, .04, 1.1, (.1, HIGH + .1, -.7), moves=[-8.5, 0, 0], grows=.45), smoke, drawn("dust", {"dust": "#dcc391"}, .08, .08, 1.15, (-.42, .46, .25))], .07, .6)
    found["miss-fire-offensive-high"] = effect([drawn("fire-sun", three, 0, .05, 2.0, (.1, HIGH + .1, -.7), moves=[-8.5, 0, 0], grows=.45), {**smoke, "at": .17, "size": 1.0, "place": [-1.75, 1.3, -.5]}, drawn("dust", {"dust": "#dcc391"}, .08, .08, 1.15, (-.42, .46, .25))], .07, .6)
    found["miss-fire-offensive-many"] = effect([drawn("fire-run", two, 0, .05, 1.2, (.2, .52, .6), moves=[-1.2, -.2, 0], grows=.35), drawn("fire-smoke", SMOKE, .13, .08, .6, (.1, .42, .6), moves=[0, .5, 0])], .07, .6)
    found["miss-fire-offensive-many-high"] = effect([drawn("fire-ring", seal, 0, .06, 1.9, (.75, .03, 0), lies=True), drawn("fire-surge", two, 0, .06, 1.1, (.75, .5, .5)), {**smoke, "at": .2, "size": .9, "place": [.75, .6, .5]}], .1, .6)

    # ---------- help ----------
    def lights(size, at):
        return drawn("fire-lights", dim, at, .08, size, (0, .95, .7), ink=False)
    def candles_(size, at=0.0):
        return [drawn("fire-candles", gold, at, .085, size, (0, .05, .8), ink=False), drawn("fire-candles-behind", gold, at, .085, size, (0, .05, -.8), ink=False)]
    found["impact-fire-support"] = effect([*candles_(1.7), lights(1.8, .1), tint(WARM["light"], .55, .62, eases=.45)], .3)
    found["impact-fire-support-high"] = effect([*candles_(1.9), drawn("fire-wings", gold, .04, .085, 2.9, (0, 1.35, -.75)), lights(1.8, .1), tint(WARM["light"], .65, .66, eases=.45)], .3)

    # (All at once: they stand too near each other for whole wings.)
    found["impact-fire-support-many-high"] = effect([*candles_(1.7), drawn("fire-wings", gold, .04, .085, 1.95, (0, 1.3, -.75)), tint(WARM["light"], .6, .66, eases=.45)], .3)

    # ---------- a call ----------
    gate = seal | {"hole": "#2a0f0c"}
    def hedge(size, at):
        return [drawn("fire-curtain", two, at, .075, size, (0, .34 * size, .75)), drawn("fire-curtain-behind", two, at, .075, size, (0, .34 * size, -.75))]
    found["impact-fire-summon"] = effect([drawn("fire-gate", gate, 0, .085, 1.9, (0, .03, 0), lies=True), *hedge(1.75, .14), tint(CHAR, .85, .8, .1, .3)], .4)
    found["impact-fire-summon-high"] = effect([
        drawn("fire-gate", gate, 0, .1, 2.7, (0, .03, 0), lies=True), *hedge(2.3, .16), drawn("fire-fingers", two, .1, .1, 2.8, (0, 1.44, -.9)),
        sparks("#ffd45a", "#d8432f", (0, .1, .4), rate=40, lasts=.5, at=.1, wide=30, speed=(2, 4), falls=.4), tint(CHAR, .85, .9, .1, .3), shake(4, .3, .12)], .45)
    return found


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
    others["cast-fire-offensive"]["parts"][1:1] = [drawn("fire-rim", two, .1, .07, 2.1, (0, .03, .75)), drawn("fire-rim-behind", two, .1, .07, 2.1, (0, .03, -.75))]
    # The high tiers: the low one's drawings, only larger.
    others["cast-fire-offensive-high"] = larger(fire_moments()["cast-fire-offensive"], 1.45, 0)
    others["flies-fire-offensive-high"] = larger(found["flies-fire-offensive"], 1.6, HIGH)
    others["impact-fire-offensive-high"] = larger(found["impact-fire-offensive"], 1.5, 1.12)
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
            over = part["at"] + part["every"] * part.get("rounds", 1) * len((shared | drawn_)[what]["pictures"])
            if over > LONGEST and "flies-" not in path_:
                found.append(f"{path_}: {what} is seen until {over:.2f} s")
            if "flies-" in path_ and over < (.46 if "-high" in path_ else .62 if "-many" in path_ else .38):
                found.append(f"{path_}: {what} is gone after {over:.2f} s, before the longest way ends")
        if not re.fullmatch(r"stage-effects(-other)?/(cast|flies|falls|impact|miss)-[a-z]+-(offensive|support|summon)(-many)?(-high)?\.json", path_):
            found.append(f"{path_}: no name of a spell's moment")
    return found + [f"{name}: nothing shows it" for name in sorted(set(drawn_) - used)]


def there():
    """The files that lie in the folder, by their paths."""
    return {os.path.relpath(os.path.join(folder, name), FOLDER).replace(os.sep, "/"): os.path.join(folder, name) for folder, _, names in os.walk(FOLDER) for name in names}


def main():
    records, lying = files(), there()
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
