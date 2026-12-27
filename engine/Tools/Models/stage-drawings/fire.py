"""Fire (GM7 step D1; Docs/Game/Magic.md): its table and its own drawings. The pattern was made from it: pattern.py."""
import math, random

import draw
from draw import along, band, circle, path, placed, shape, smooth, star, swelling
from pattern import HAND, HIGH, RIM, Element, curve, drawings, moments, pol, ribbon

HARM = {"deep": "#d8432f", "main": "#f39a2b", "light": "#ffe9a0"}          # the same three as Burning's
HELP = {"deep": "#c67a1b", "main": "#f8c04a", "light": "#fff6d2"}          # gold, no red

# ---------- the pen ----------


def lick(x, y, long, wide, angle=0.0, curl=0.0, belly=.24):
    """A tongue of flame from x, y upward (turned by `angle`, clockwise): pointed below, widest at `belly` of its way, its tip bent aside by `curl` of its length."""
    line = along([(0, 0), (-curl * .1 * long, -long * .36), (curl * .22 * long, -long * .7), (curl * long, -long)], 5)
    return path(placed(ribbon(line, lambda s: wide * min(1, s / belly) ** .55 * (1 - max(0, s - belly) / (1 - belly)) ** .85), x, y, angle))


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


# ---------- its own drawings ----------


def own():
    found = {}

    # ---------- what flies ----------
    # A bolt: a narrow dart, its point ahead (X is where it came from), three streaks behind.
    def bolt(way):
        def dart(k, *tails):
            top, middle, low = tails
            return smooth([(-48 * k - (1 - k) * 6, 0), (-36 * k, -7.5 * k), (-20 * k, -13 * k), (0, -13 * k), (18 * k, -16 * k + way * 2), (top, -14 * k + way * 3), (20 * k, -6 * k),
                           (middle, way * 4 * k), (20 * k, 7 * k), (low, 14 * k + way * 3), (12 * k, 15 * k), (-6 * k, 13 * k), (-24 * k, 12 * k), (-38 * k, 6.5 * k)])
        return [shape("deep", dart(1, 44 + way * 3, 49, 40 - way * 4)), shape("main", dart(.68, 27 - way * 3, 33, 25 + way * 3)), shape("light", band(along([(-29, 0), (-14, -1), (4, 0), (17, way * 2)], 5), swelling(9)))]
    found["bolt"] = [bolt(1), bolt(-1), bolt(.2), bolt(-.6)]
    # The great one: a sun that turns, its crown of flames drawn out behind it.
    def sun(turn, way):
        tails = [lick(-6, y, long, wide, 90 + lean, curl) for y, long, wide, lean, curl in ((-15, 50 + way * 4, 20, -6, -.12), (15, 52 - way * 4, 20, 7, .12), (0, 56, 26, way * 3, .08 * way))]
        inner = [lick(-8, y, long, wide, 90 + lean, 0) for y, long, wide, lean in ((-10, 34 - way * 4, 13, -5), (10, 35 + way * 4, 13, 6), (0, 40, 14, -way * 3))]
        at = (-17, 0)
        return [shape("deep", *tails), shape("deep", wheel(11, 22, 33, .35, turn, .88, at)), shape("main", *inner), shape("main", wheel(9, 16.5, 23, .35, turn + 14, .9, at)), shape("light", wheel(7, 10, 14, .35, -turn, .9, at))]
    found["great"] = [sun(0, 1), sun(9, -.4), sun(18, .4), sun(27, -1)]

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
    found["low"] = [sweep(46, .9, 0), sweep(63, 1.15, 1), sweep(67, 1.2, 0),
                           gone((13, -17, 36, 17, 36), (7, -3, 46, 18, 14), (13, 12, 34, 15, -10)), [shape("deep", lick(-5, -23, 25, 12, -54, .22), lick(-14, -5, 28, 12, -74, .22), lick(-6, 12, 19, 10, -98, .22))],
                           [shape("deep", lick(-22, -30, 14, 8, -52, .2), lick(-31, -8, 15, 8, -72, .2))]]
    # Where the great sun bursts, as large as it came: its crown opens to a ring, so that the face is free again in the second picture.
    def crown(near, long, wide, turn, count=9, second=True):
        licks = lambda k, w: [lick(*pol(near, a), long * k * (1 if i % 2 else .74), wide * w, a + 90 + 26, .35) for i, a in enumerate(turn + 360 * i / count for i in range(count))]
        return [shape("deep", *licks(1, 1))] + ([shape("main", *licks(.6, .55))] if second else [])
    found["breaks"] = [[shape("deep", wheel(11, 27, 41, .45, 0, .8)), shape("main", wheel(9, 20, 30, .45, 14, .8)), shape("light", wheel(7, 12, 19, .4, 5, .8))], crown(27, 22, 13, 20), crown(38, 11, 8, 44, 7, False)]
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
    found["high"] = [pillar(58, 44, 0), pillar(78, 46, 1), pillar(86, 46, 2), pillar(86, 46, 3), pillar(86, 40, 4, .62),
                            [shape("deep", lick(-9, 14, 40, 15, -8, -.2), lick(9, -4, 40, 15, 6, .2)), shape("main", lick(-9, 9, 24, 8, -8, -.2), lick(9, -10, 24, 8, 6, .2))],
                            [shape("main", lick(-12, -14, 18, 9, -10, -.2), lick(12, -26, 18, 9, 8, .2))]]
    # Flames that shoot up out of the ground round the legs, leaning outward.
    def surge(tall, spread, foot=46, thin=1.0, main=True):
        them = [(-22, .62, -34), (22, .66, 34), (-12, .86, -17), (12, .82, 18), (0, 1, 0)]
        licks = lambda k, w: [lick(x * spread, foot, tall * high * k, w * thin, lean * spread, .2 if lean > 0 else -.2 if lean < 0 else .08) for x, high, lean in them]
        return [shape("deep", *licks(1, 24))] + ([shape("main", *licks(.66, 14))] if main else [])
    # (It begins with three tongues of one colour: the five with a second colour in each were a knot of ink as small as that.)
    begins_ = lambda tall, spread: [shape("deep", *[lick(x * spread, 46, tall * high, 19, lean, bend) for x, high, lean, bend in ((-24, .8, -24, -.2), (24, .84, 24, .2), (0, 1, 0, .08))])]
    found["surge"] = [begins_(40, .9), surge(76, .8), surge(82, .76), surge(74, .83, 28, .72), surge(42, 1, 2, .6, False)]
    # Flames that run along the ground, their tips blown back.
    def run(step):
        them = [(-34, 34, 20, 10), (-17, 54, 24, 20), (4, 46, 22, 28), (21, 32, 18, 36), (33, 18, 12, 44)]
        licks = lambda k, w: [lick(x, 44, long * k * (1 if (i + step) % 2 else .76), wide * w, lean, .24) for i, (x, long, wide, lean) in enumerate(them)][::-1]
        return [shape("deep", *licks(1, 1)), shape("main", *licks(.62, .6))]
    found["run"] = [run(0), run(1), run(2), run(3)]
    # It goes out: smoke that rises. (Pale and soft, its shade only below: small, dark and with a rim all round it was a stone.)
    def smoke(*puffs):
        def puff(x, y, r, k):
            """A cloud whose bumps are of unlike size, the greatest above: equal ones made a flower."""
            corners = [(x + px, y + py) for px, py in (pol(r * k * far, a) for a, far in ((-122, 1), (-48, .95), (8, 1), (52, .8), (98, .84), (142, .82), (188, 1)))]
            arcs = " ".join(f"A{draw.number(far)} {draw.number(far)} 0 0 1 {draw.number(b[0])} {draw.number(b[1])}" for a, b in zip(corners, corners[1:] + corners[:1]) for far in [math.dist(a, b) * .56])
            return f"M{draw.number(corners[0][0])} {draw.number(corners[0][1])} {arcs} Z"
        return [shape("smoke", *[puff(x - r * .1, y + r * .24, r, 1) for x, y, r in puffs]), shape("ash", *[puff(x, y, r, .96) for x, y, r in puffs])]
    found["out"] = [smoke((0, 16, 13)), smoke((3, 6, 20), (-15, 21, 11)), smoke((-3, -6, 22), (15, 12, 13), (-13, 19, 8)), smoke((5, -20, 17), (-10, -3, 11)), smoke((-2, -33, 10), (10, -17, 6))]

    # ---------- help ----------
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
    found["strong-help"] = [wings(.3, .7), wings(.6, .92), wings(.85, .97), wings(1), wings(1, .96), wings(.9, .72, .6), wings(.95, .46, 2)]
    # ---------- a call ----------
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
    for name, before in (("curtain", True), ("curtain-behind", False)):
        found[name] = [curtain(14, 0, before), curtain(40, 1, before), curtain(62, 2, before), curtain(66, 3, before), curtain(46, 4, before), curtain(24, 5, before), curtain(10, 6, before)]
    return found


def ways():
    """The other ways, for the questions the samples ask: the same names in a folder of their own."""
    found, others = drawn_(), {}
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
    others["cast-fire-offensive-high"] = larger(drawn_()["cast-fire-offensive"], 1.45, 0)
    others["flies-fire-offensive-high"] = larger(found["flies-fire-offensive"], 1.6, HIGH)
    others["impact-fire-offensive-high"] = larger(found["impact-fire-offensive"], 1.5, 1.12)
    # A help thrown as harm is: what gathers does so before the fist.
    others["cast-fire-support"] = found["cast-fire-support"]
    others["cast-fire-support"]["parts"][1] |= {"place": [HAND[0], HAND[1], .55]}
    others["cast-fire-support"]["parts"][2:] = [part | {"place": [HAND[0], HAND[1], .55], "at": .21} for part in others["cast-fire-support"]["parts"][3:]]
    return others


def drawn_():
    return moments(FIRE, drawings(FIRE))


FIRE = Element(
    "fire", HARM, HELP, lean="#7a2415", hole="#2a0f0c", glints=("#ffd45a", "#d8432f"),
    light=("#b4482c", "#f7b96a", .62), help_light=("#d08a2c", "#fbe3a0", .45),
    tooth=lick, bit=bead, wheel=wheel, own=own, spent={"smoke": "#8f867d", "ash": "#cfc7bd"}, ways=ways,
    called={"great": "sun", "breaks": "break", "low": "sweep", "high": "pillar", "out": "smoke", "strong-help": "wings"})
