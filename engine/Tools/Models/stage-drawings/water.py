"""Water (GM7 step D2; Docs/Game/Magic.md): its table and its own drawings. All of it is a breaker: a back that rises, a crest that curls over, and foam on its outer edge, where Fire has its dark."""
import math

from draw import along, band, circle, drop, path, placed, ring, shape, spiral, swelling
from pattern import RIM, Element, pol, ribbon

HARM = {"deep": "#1c5596", "main": "#4b9fdb", "light": "#f6fdff"}          # the circles' (tools/magic-circles), a little fuller
HELP = {"deep": "#2a8fae", "main": "#a4e4ec", "light": "#ffffff"}          # clear water: toward green, no dark in it

# ---------- the pen ----------


def even(points, count):
    """A soft line through points, as so many pieces of one length."""
    line = along(points, 8)
    far = [0.0]
    for a, b in zip(line, line[1:]):
        far.append(far[-1] + math.dist(a, b))
    found, k = [], 0
    for i in range(count + 1):
        want = far[-1] * i / count
        while k < len(far) - 2 and far[k + 1] < want:
            k += 1
        share = (want - far[k]) / ((far[k + 1] - far[k]) or 1)
        found.append(tuple(a + (b - a) * share for a, b in zip(line[k], line[k + 1])))
    return found


def between(line, begins, ends, count):
    """The piece of a line from one share of its way to another, as so many corners more."""
    def at(share):
        k = min(int(share * (len(line) - 1)), len(line) - 2)
        rest = share * (len(line) - 1) - k
        return tuple(a + (b - a) * rest for a, b in zip(line[k], line[k + 1]))
    return [at(begins + (ends - begins) * i / count) for i in range(count + 1)]


def breaker(back, face, foam=None, streams=()):
    """A breaker by two lines from its foot to the tip of its crest: its `back`, that rises and curls over, and its `face` under the crest. `foam`: from which share of the back on, how thick, how
    many lumps. `streams`: what flows in it, each between the two lines (0 at the back, 1 at the face), from one share of its way to another, so thick."""
    count = 28
    a, b = even(back, count), even(face, count)
    shapes = [shape("deep", path(a + b[-2::-1]))]
    flows = [band(between([tuple(p + (q - p) * share for p, q in zip(one, other)) for one, other in zip(a, b)], begins, ends, 14), swelling(thick)) for share, begins, ends, thick in streams]
    if flows:
        shapes.append(shape("main", *flows))
    if foam:
        begins, thick, lumps = foam
        line = between(a, begins, 1, lumps * 6)
        shapes.append(shape("light", path(ribbon(line, lambda s: thick * min(1, s / .22 + .12) ** .7 * (1 if s < .84 else max(.05, 1 - (s - .84) / .16) ** .6) * (.62 + .5 * abs(math.sin(math.pi * lumps * s)))))))
    return shapes


def crest(long, wide, foot=1.4, hook=1.0):
    """The two lines of a small breaker that stands on 0, 0 and curls to the right, by `hook` as far; its `foot` spreads on the ground, or is narrow where it is thrown."""
    h, over = wide / 2, lambda x, y: (x * hook + .3 * (1 - hook), y - (1 - hook) * .24)
    top, tip, under = over(1.36, -.92), over(1.9, -.6), over(1.2, -.76)
    return [(-h * foot, 0), (-h * 1.04, -long * .34), (-h * .66, -long * .7), (h * .3, -long * .97), (h * top[0], long * top[1]), (h * tip[0], long * tip[1])], \
           [(h * foot, 0), (h * .5, -long * .2), (h * .24, -long * .46), (h * .5, -long * .7), (h * under[0], long * under[1]), (h * tip[0], long * tip[1])]


def turned(lines, x, y, angle=0.0, way=1):
    """Lines put somewhere: mirrored where `way` is below 0, turned, moved."""
    return [placed([(px * way, py) for px, py in line], x, y, angle) for line in lines]


def lap(x, y, long, wide, angle=0.0, way=1, foam=True, stream=False):
    """A small breaker that stands at x, y, with its foam: no more colours than that, it is small."""
    back, face = turned(crest(long, wide), x, y, angle, way)
    return breaker(back, face, (.5, wide * .42, 3) if foam else None, ((.4, .06, .72, wide * .3),) if stream else ())


def claw(x, y, long, wide, angle=0.0, curl=0.3, foot=1.0):
    """A small breaker as one outline."""
    back, face = turned(crest(long, wide, foot), x, y, angle, 1 if curl >= 0 else -1)
    return path(along(back, 4) + along(face, 4)[-2::-1])


def bead(x, y, r):
    """A drop, round below."""
    return drop(x, y, r, 1.75)


def surf(count, inner, outer, curl=.3, turn=0.0, uneven=.8, middle=(0, 0), squeeze=1.0):
    """A round of breakers in one outline, all curling the same way."""
    corners, step = [], 360 / count
    for i in range(count):
        a, high = turn + i * step, (outer - inner) * (1 if i % 2 == 0 else uneven)
        corners += along([pol(inner, a), pol(inner + high * .34, a + step * .3), pol(inner + high * .86, a + step * .62), pol(inner + high, a + step * .92), pol(inner + high * .66, a + step * 1.2)], 3)
        corners += along([pol(inner + high * .66, a + step * 1.2), pol(inner + high * .6, a + step * .98), pol(inner + high * .3, a + step * .88), pol(inner, a + step)], 3)[1:-1]
    return path([(middle[0] + x, middle[1] + y * squeeze) for x, y in corners])


def tongue(x, y, long, wide, lean, way=1, sag=0.0, foam=(.42, .5, 4), stream=True, hook=.9):
    """Water that is thrown out from x, y, as a breaker lying on its way: `lean` degrees, 0 away from whoever struck and 90 up; its crest curls down (`way` 1) or up. `sag`: how far its end has sunk."""
    back, face = turned(crest(long, wide, .3, hook), x, y, lean - 90, -way)
    sunk = lambda line: [(px, py + sag * (math.dist((px, py), (x, y)) / long) ** 2) for px, py in line]
    return breaker(sunk(back), sunk(face), (foam[0], wide * foam[1], foam[2]) if foam else None, ((.42, .08, .74, wide * .3),) if stream else ())


def thrown(x, y, r, lean):
    """A drop that flies `lean` degrees (0 away from whoever struck, 90 up): round ahead, its tail behind it."""
    return drop(x, y, r, 1.9, 90 + lean)


def spray(them, name="light"):
    """Drops that fly: each x, y, how thick, which way it goes (degrees, 0 away from whoever struck, 90 up)."""
    return shape(name, *[thrown(*one) for one in them])


def bubble(x, y, r):
    """A ball of clear water: its edge, itself, the light in it."""
    steps = 14 if r < 8 else 26
    return circle(x, y, r * 1.3, steps=steps), circle(x, y, r, steps=steps), band([(x + px, y + py) for px, py in (pol(r * .55, a) for a in range(165, 296, 26))], swelling(r * .5))


def bubbles(them):
    rims, balls, lights = zip(*[bubble(*one) for one in them])
    return [shape("deep", *rims), shape("main", *balls), shape("light", *lights)]


# ---------- its own drawings ----------


def own():
    found = {}

    # ---------- the caster ----------
    # Breakers that stand on the ring and run round it: those before the caster to one side, those behind to the other.
    def rim(tall, wide, step, before, count=4):
        shapes = []
        for i in range(count):
            a, high = (180 if not before else 0) + 180 * (i + .5) / count, tall * (1 if (i + step) % 2 else .74)
            x, y = pol(38, a, RIM)
            shapes += lap(x, y + 1, high, wide * (.86 + .14 * high / tall), way=-1 if before else 1)
        return shapes
    for name, before in (("rim", True), ("rim-behind", False)):
        found[name] = [rim(8, 9, 0, before), rim(16, 12, 1, before), rim(20, 13, 0, before), rim(20, 13, 1, before), rim(20, 13, 0, before), rim(14, 12, 1, before), rim(7, 9, 0, before)]
    # What gathers: water is drawn in from all sides, in bent streaks, to a ball that rolls.
    def ball(r, turn):
        return [shape("deep", circle(0, 0, r * 1.3, steps=24)), shape("main", circle(0, 0, r * .98, steps=20)), shape("light", band(spiral(0, 0, turn, .95, r * .74, 0, inner=.1), swelling(r * .42)))]
    def gather(far, r, turn):
        shapes = [shape("main", *[band([pol(far + 1 - 9 * k / 5, a + 11 * k) for k in range(6)], swelling(7.5)) for a in (turn + 72 * i for i in range(5))])] if far else []
        return shapes + ([shape("light", circle(0, 0, r, steps=18))] if 0 < r < 12 else ball(r, turn) if r else [])
    found["gather"] = [gather(38, 0, 0), gather(33, 9, 50), gather(29, 14, 100), gather(0, 20, 120), gather(0, 25, 180), gather(0, 22, 240)]

    # ---------- what flies ----------
    # A jet: a long stream, and its head curls over like a breaker's.
    def jet(way):
        back = [(50, 1 + way * 4), (32, -5 + way * 2), (12, -6 - way * 2), (-8, -14), (-26, -21), (-41, -17), (-49, 1)]
        face = [(50, 4 + way * 4), (32, 6 + way), (12, 9 - way), (-8, 12), (-21, 9), (-26, 0), (-33, -7), (-42, -7), (-49, 1)]
        return breaker(back, face, (.52, 8.5, 4), ((.5, .06, .74, 5.5),)) + [spray([(35, -15 - way * 3, 2.6, 0), (22, 17 + way * 2, 3, 0), (-40, 14 + way * 2, 3, 0)])]
    found["bolt"] = [jet(1), jet(-.6), jet(.3), jet(-1)]
    # The great one: a wave, as high as it is long. It curls over what is before it, and its foot runs out below.
    def wave(way):
        back = [(50, 27), (37, 18 + way), (24, 3), (12, -20), (-4, -37), (-22, -42 + way), (-38, -32), (-45, -11 + way * 2)]
        face = [(50, 30), (30, 41 - way), (8, 46), (-14, 45), (-29, 37 + way), (-20, 31), (-12, 20), (-8, 4), (-12, -14), (-24, -23), (-36, -21), (-45, -11 + way * 2)]
        return breaker(back, face, (.44, 10, 6), ((.24, .1, .84, 5.5), (.52, .3, .88, 6.5))) + [spray([(-48, 3 + way * 3, 2.8, -50), (-31, -7 - way * 2, 3.2, -60), (-47, -34 + way * 2, 2.6, 20)])]
    found["great"] = [wave(0), wave(1), wave(0), wave(-1)]
    # What falls on all: a column of water, foam round its head, its end torn.
    def column(way):
        side = lambda k, end, by: [(end, 5 * by * k + way), (36, 12 * by * k - way * 2), (18, 10.5 * by * k + way), (-2, 14 * by * k - way), (-20, 15 * by * k), (-33, 13 * by * k)]
        body = lambda k, end: path(along(side(k, end, -1) + [(-41 * (.9 + k * .1), 0)] + side(k, end, 1)[::-1], 4))
        head = even([(-14, -20), (-28, -21), (-39, -13), (-43, 0), (-39, 13), (-28, 21), (-14, 20)], 30)
        return [shape("deep", body(1, 50)), shape("main", body(.56, 43)), shape("light", band(even([(-8, -5 + way), (8, -3), (30, -3 + way)], 10), swelling(4.6)), path(ribbon(head, lambda s: 14 * min(1, 5 * s + .3, 5 * (1 - s) + .3) * (.62 + .5 * abs(math.sin(math.pi * 5 * s)))))),
                spray([(-30, -34 + way * 2, 3.2, 0), (-34, 33 - way * 2, 3.2, 0), (6, 25 + way * 2, 2.6, 0)])]
    found["falls"] = [column(1), column(-.6), column(.6), column(-1)]

    # ---------- what it does ----------
    # The jet breaks on the body, and the water is thrown on past it: tongues that curl over, white where they break, part and fall.
    THREE = [(23, -7, 45, 14, 66), (21, 8, 56, 17, -4), (23, -2, 68, 20, 27)]
    def splash(k, sag, near=0.0):
        """`near`: it has let go of the body, and is so far on its way."""
        shapes = []
        for x, y, long, wide, lean in THREE:
            x, y = x - math.cos(math.radians(lean)) * near, y - math.sin(math.radians(lean)) * near + sag * near / 60
            shapes += tongue(x, y, long * k, wide * min(1, k + .15), lean - sag * near / 40, sag=sag, hook=1 if near else .9)
        return shapes
    def falling(near, sag, r, them=((66, .74), (47, .9), (26, 1), (8, .88), (-12, .86))):
        return [(22 - math.cos(math.radians(lean)) * near * k, -math.sin(math.radians(lean)) * near * k + sag * k, r * (1 if i % 2 else .8), lean - sag) for i, (lean, k) in enumerate(them)]
    found["low"] = [splash(.6, 0), splash(.96, 2) + [spray([(-46, -28, 3.6, 34), (-20, -46, 3.2, 60), (-44, 4, 3.4, 6)])], splash(1, 8) + [spray([(-44, 24, 3.4, -20), (-28, -44, 3.6, 40), (-8, -43, 3, 70)])], splash(.62, 8, 30) + [spray([(-43, 6, 4, -20), (-14, -40, 4, 0), (-44, -34, 3.4, 0)])],
                    [spray(falling(66, 26, 5.4), "deep"), spray(falling(66, 26, 3.5), "main")], [spray(falling(66, 40, 4)[1:4], "main")]]
    # Where the great wave bursts before the body: as large as it came, gone from the face in the second picture.
    # (Lumps of foam and breakers of unlike length that leave it: a round of even ones was a flower.)
    def burst(k, near, long, wide, r=0.0, drops_=0.0):
        them = [(8, 1, 1), (64, .7, -1), (112, 1.1, -1), (158, .8, 1), (207, 1, 1), (262, .74, 1), (318, .9, -1)]
        shapes = [shape("main", *[claw(*pol(near * k, a), long * far * k, wide * k, a + 90, way, .5) for a, far, way in them])] if long else []
        if r:
            lump = [pol(r * k * (.72 + (.26 + .12 * math.sin(a / 57.3 * 2 + 1)) * abs(math.sin(math.radians(a * 3.5 + 20)))), a) for a in range(0, 360, 8)]
            shapes.append(shape("light", path(lump)))
        return shapes + ([spray([(*pol(drops_ * k * (.9 + far * .14), a + 26), 3.2, 180 + a + 26) for a, far, _ in them[:: 1 if not long else 2]])] if drops_ else [])
    found["breaks"] = [burst(1, 12, 32, 17, 25), burst(1, 28, 18, 12, 0, 43), burst(1, 0, 0, 0, 0, 44)]
    found["flash"] = [burst(.8, 12, 30, 16, 23), burst(.8, 27, 17, 12, 0, 44), burst(.8, 0, 0, 0, 0, 48)]
    # The wave breaks over the body. It stands up behind it, on the side it came from; its crest comes down beyond, and whoever is struck stands in its hollow.
    found["high"] = over()
    # Water that laps up before the legs, all of it to the far side.
    # (Never lower than this, not in the first picture nor in the last: small and with a rim all round they were black hooks.)
    found["tongues"] = [laps(41, .9), laps(51, .96), laps(56, 1), laps(42, 1.06)]
    # What runs out over the ground (it lies): a round of water, its outer edge in lumps of unlike size. (Of the pattern's teeth, each with its rim, it was a wreath of black hooks; with crests
    # all round, a saw.)
    def tide(r, thick, high, turn, core=True):
        out = lambda a: r + high * (.35 + .65 * abs(math.sin(math.radians(a * 4 + turn))) * (.72 + .28 * math.sin(math.radians(a * 3 + 40))))
        halves = [path([pol(out(a), a) for a in range(start, start + 181, 6)] + [pol(r - thick, start + 180 - 12 * k) for k in range(16)]) for start in (0, 180)]
        return [shape("deep", *halves)] + ([shape("light", *ring(r - thick * .22, thick * .42))] if core else [])
    found["ring"] = [tide(20, 10, 9, 0), tide(31, 9, 9, 30), tide(40, 8, 8, 60), tide(45, 7, 5, 90, core=False)]

    # At all, it runs: a low roller.
    found["run"] = [roller(1, .5), roller(1.05, -.5), roller(.96, .5), roller(1.02, -.5)]
    # And through each of them: it rises behind the body, passes it, and breaks on the far side.
    found["surge"] = [roller(1.0, 0, 9, .84), roller(1.5, .5, 3, .92), roller(1.62, 0, -6, .9), roller(1.2, -.5, -13, .8), laps(24, .9, wider=1.5)]
    # The column that has come down stands in what it throws up to both sides, and runs out from above.
    def fell(top, thick, long, wide, lean=0.0, sag=0.0):
        shapes = []
        for way in (1, -1):
            shapes += tongue(way * 9, 46, long, wide, 90 + way * 34, -way, sag, hook=1)
        if top is not None:
            line = even([(lean, top), (lean * .4, (top + 45) / 2), (0, 46)], 20)
            # (Its upper end is torn, in three, and its sides are never straight: with a point and plain sides it was a crystal.)
            torn = along([(lean + x * thick, top + y) for x, y in ((-.46, 14), (-.4, 3), (-.26, 1), (-.17, 9), (-.05, 10), (.04, 1), (.2, 0), (.27, 12), (.36, 13), (.44, 6), (.47, 16))], 3)
            pol_ = lambda at, r: [(at[0] + x, at[1] + y) for x, y in (pol(r, a) for a in (200, 235, 270, 305, 340))]
            def pour(k):
                half = lambda s: k * thick * (.45 + .06 * math.sin(s * 15 + top)) * (1 + .8 * max(0, s - .72) / .28)
                left, right = ([(x + way * half(i / 20), y) for i, (x, y) in enumerate(line)] for way in (-1, 1))
                return path((torn if k == 1 else pol_(line[3], thick * .16)) + right[4:] + left[:3:-1])
            shapes += [shape("deep", pour(1)), shape("main", pour(.56)), shape("light", band(line[5:14], swelling(thick * .2)))]
        return shapes
    pairs = lambda them, k=1.0: [(way * x, y, r * k, 90 + way * lean) for way in (1, -1) for x, y, r, lean in them]
    high, late = ((12, 2, 4.4, 20), (30, 8, 5, 60), (44, 28, 4, 120)), ((17, 16, 3.8, 160), (38, 26, 4, 170))
    found["fallen"] = [fell(-49, 26, 24, 14, 9), fell(-36, 23, 42, 19, 5), fell(-8, 18, 48, 21), fell(None, 0, 47, 21, sag=10) + [spray(pairs(high[:1]))], [spray(pairs(high), "deep"), spray(pairs(high, .64), "main")],
                       [spray(pairs(late), "main")], [spray([(way * 42, 43, 3, -90) for way in (1, -1)], "main")]]
    # What is left of a miss: drops of unlike size that fly apart and fall. (In two rows, all alike, they were a cloud's rain, as on a sign.)
    def out(step, r):
        them = []
        for vx, vy, k in ((-30, -26, 1), (-9, -36, .7), (16, -22, .85), (-22, -10, .55), (34, -10, .6))[:5 if step < 4 else 3]:
            t = .6 + .28 * step
            x, y = vx * t * .8, vy * t + 17 * t * t
            them.append((x, y, r * k, math.degrees(math.atan2(-vy - 34 * t, -vx))))
        return [spray(them, "deep"), spray([(x, y, r_ * .62, lean) for x, y, r_, lean in them], "main")]
    found["out"] = [out(0, 10), out(1, 9.4), out(2, 8.4), out(3, 7), out(4, 5.4)]

    # ---------- help ----------
    # Bubbles light up in a round about the feet, one after another, rise, and burst.
    def candles(lit, r, before, up=0.0, burst=False):
        them = []
        for i in range(10):
            a = (90, 270, 126, 306, 54, 234, 162, 342, 18, 198)[i]
            x, y = pol(37, a, RIM)
            if i < lit and (y > 0) == before:
                them.append((x, y - 3 - up * (1 if i % 2 else 1.35), r * (1 if i % 2 else .8)))
        return [shape("main", *[circle(x + px, y + py, r * .3) for x, y, r in them for px, py in (pol(r * 1.5, a) for a in (30, 150, 270))])] if burst else bubbles(them)
    for name, before in (("candles", True), ("candles-behind", False)):
        found[name] = [candles(3, 4, before), candles(6, 5.2, before), candles(10, 6, before), candles(10, 6.4, before), candles(10, 6.4, before, 6), candles(10, 6, before, 13), candles(10, 5.4, before, 20), candles(10, 4.6, before, 25, True)]
    def rising(step):
        them = []
        for x, begins, r in ((-38, 0, 5.4), (33, 22, 6), (-31, 46, 4.8), (41, 62, 5.2)):
            y = 44 - (begins + step * 13)
            if y > -40:
                them.append((x + math.sin((step + begins) * .9) * 3, y, r * min(1, .5 + (46 - y) / 50) * (1 if y > -26 else .6)))
        return bubbles(them) if them else []
    found["lights"] = [rising(step) for step in range(7)]
    # What gathers before the hand: a ball of clear water, and rings that go out from it.
    def lantern(r, halo, gone=False):
        shapes = [shape("main", *ring(halo, 4.4, 28))] if halo else []
        return shapes if gone else shapes + bubbles([(0, 0, r)])
    found["lantern"] = [lantern(15, 26), lantern(18, 34), lantern(18, 38), lantern(18, 42), lantern(0, 47, True)]
    found["wick"] = [lantern(6, 0), lantern(9, 0), lantern(11.5, 0)]
    found["wick-lit"] = [lantern(11.5, 0)]
    found["strong-help"] = [bell(.3, 0), bell(.66, 1), bell(1, 2), bell(1, 3), bell(1, 4), let_go(0), let_go(1)]

    # ---------- a call ----------
    # What turns before the hand: a whirl, one long turn of water, white on its outer edge. (A ring with crests all round was a cogwheel.)
    def whirl(r, across, turn):
        line = [(x * across, y) for x, y in spiral(0, 0, turn, 1.45, r, 0, inner=.3)]
        outer = [(x * across, y) for x, y in spiral(0, 0, turn, 1.45, r + 4.5, 0, inner=.42)][:26]
        return [shape("deep", band(line, swelling(15, .2))), shape("main", band(line[3:-3], swelling(6))), shape("light", path(ribbon(even(outer, 36), lambda s: 7.5 * min(1, 5 * s + .1, 5 * (1 - s) + .2) * (.62 + .5 * abs(math.sin(math.pi * 6 * s))))))]
    found["hoop"] = [whirl(20, 1, 0), whirl(32, .86, 40), whirl(36, .62, 80), whirl(36, .86, 120), whirl(36, 1, 160)]
    # A gate in the ground (it lies): a whirlpool, breakers round it, white where it goes down, and one long turn of water in it.
    def gate(r, turn, hole=.78):
        arms = [band(spiral(0, 0, turn * 1.6, 1.5, r * (hole - .1), 0, inner=.16), swelling(r * .15, .2))] if r > 20 else []
        return [shape("deep", surf(12, r * .9, r * 1.28, turn=turn, uneven=.86)), shape("light", circle(0, 0, r * .92, steps=28)), shape("hole", circle(0, 0, r * hole, steps=28))] + ([shape("main", *arms)] if arms else [])
    found["gate"] = [gate(12, 0), gate(28, 10), gate(37, 20), gate(38, 30), gate(38, 40), gate(38, 50), gate(38, 60), gate(27, 70), gate(12, 80)]
    # Breakers stand up round it and run on, those before and those behind whoever comes.
    def curtain(tall, step, before, count=3):
        shapes = []
        for i in range(count):
            a, high = (180 if not before else 0) + 180 * (i + .5) / count, tall * (1 if (i + step) % 2 else .8) * (.87 if not before else .83)
            x, y = pol(27, a, RIM)
            shapes += lap(x, y + 34, high, min(23, 9 + high * .4), x * .12, -1 if before else 1, stream=high > 30)
        return shapes
    for name, before in (("curtain", True), ("curtain-behind", False)):
        found[name] = [curtain(14, 0, before), curtain(38, 0, before), curtain(58, 1, before), curtain(62, 0, before), curtain(46, 1, before), curtain(26, 1, before), curtain(11, 0, before)]
    found["fingers"] = arch()
    return found


def laps(tall, spread, foam=True, x=0.0, wider=1.0):
    """Water that laps up, all of it to the far side: three small breakers about X `x`."""
    return [one for aside, high, wide in ((27, .8, 21), (-20, .74, 20), (4, 1, 24)) for one in lap(x + aside * spread, 47, tall * high, wide * wider * min(1, tall / 46 + .1), way=-1, foam=foam)]


def over():
    """The great wave as it breaks over the body, in seven pictures: it stands up on the side it came from, comes over, strikes the ground beyond, and is thrown up from there."""
    streams = ((.24, .06, .86, 5), (.62, .2, .88, 5.6))
    rises = breaker([(50, 38), (45, 16), (38, -8), (25, -29), (6, -38), (-13, -32), (-21, -14)], [(46, 49), (32, 49), (20, 48), (26, 30), (27, 8), (19, -11), (4, -21), (-10, -21), (-21, -14)], (.4, 9.5, 6), streams)
    comes = breaker([(50, 42), (45, 14), (37, -14), (19, -36), (-5, -42), (-27, -29), (-36, 0), (-36, 26)], [(44, 49), (32, 49), (22, 48), (27, 27), (23, 4), (10, -17), (-6, -23), (-21, -11), (-29, 9), (-36, 26)], (.36, 9.5, 7), streams)
    strikes = breaker([(50, 45), (44, 22), (34, -2), (15, -20), (-7, -24), (-24, -11), (-32, 12), (-32, 46)], [(42, 49), (32, 49), (23, 49), (24, 31), (16, 13), (3, 1), (-9, -2), (-18, 8), (-22, 25), (-32, 46)], (.3, 9.5, 8), streams)
    strikes += tongue(-26, 47, 40, 13, 100, -1, stream=False) + tongue(-28, 48, 19, 10, 40, 1, stream=False)
    thrown_ = lambda k, sag: tongue(-17, 47, 40 * k, 14, 112, -1, sag, hook=1) + tongue(-9, 47, 72 * k, 20, 77, 1, sag, hook=1) + tongue(-17, 46, 30 * k, 13, 36, 1, sag * .3, stream=False)
    falls = lap(35, 48, 30, 22, way=-1, stream=True) + thrown_(1, 0) + [spray([(-34, -39, 3.4, 60), (-8, -36, 3.2, 100), (-45, 8, 3, 0)])]
    sinks = lap(32, 48, 17, 18, way=-1) + thrown_(.76, 9) + [spray([(-38, -26, 4, 80), (4, -26, 3.6, -80), (-12, -14, 3.4, -100)])]
    last = [(-38, 0, 5, -70), (-20, -10, 4.6, -90), (4, 6, 4.4, -100), (-46, 24, 4.4, -80)]
    ends = laps(18, .8, x=-14) + [spray(last, "deep"), spray([(x, y, r * .64, lean) for x, y, r, lean in last], "main")]
    return [rises, comes, strikes, falls, sinks, ends, [spray([(-38, 30, 3.8, -90), (-18, 26, 3.6, -90), (4, 36, 3.2, -90)], "main")]]


def roller(high, way, aside=0.0, wide=1.0):
    """A low wave that rolls along the ground (its foot at 45): so much higher, moved aside, narrower."""
    put = lambda line: [(px * wide + aside, 45 - (45 - py) * high) for px, py in line]
    back = [(49, 41), (36, 33 + way), (22, 20), (6, 5), (-12, -2), (-30, 1 + way), (-42, 13), (-43, 27 + way)]
    face = [(49, 45), (20, 45), (-10, 45), (-36, 45), (-27, 39), (-17, 30), (-15, 20), (-23, 12), (-33, 14), (-43, 27 + way)]
    return breaker(put(back), put(face), (.4, 9, 6), ((.3, .04, .84, 7 * high), (.54, .06, .5, 8 * high)))


BELL = even([(0, -43), (14, -41), (26, -31), (31, -12), (34, 10), (37, 28), (43, 46)], 30)          # half of its edge, from the top down


def bell(down, step):
    """A bell of clear water about whoever is helped, `down` of it come down: it springs up in the middle, curls over to all sides and runs down, a pale sheet within a dark edge; light runs down
    it in streams with round ends; its hem white, on the ground at last. (It stands behind the body and is seen from above: its foot is higher in the middle. Open within, with streams that
    were pointed at both ends, it was a gate hung with icicles.)"""
    last = round(down * 30)
    at = lambda k, across: (BELL[k][0] * math.sin(math.radians(across)), BELL[k][1] - 9 * BELL[k][0] / 44 * math.cos(math.radians(across)))
    def sheet(by):
        hem = [(x * (1 - by / BELL[last][0]), y - by * .3) for x, y in (at(last, a) for a in range(-90, 91, 15))]
        side = lambda way: [(way * (x - by), y + by * .8 * (1 - k / 30)) for k, (x, y) in enumerate(BELL[:last]) if x > by and y + by * .8 * (1 - k / 30) < hem[0][1] - 4]
        return path(side(-1) + hem + side(1)[::-1])
    # (Streams beside the body only, and white: the number is read before the plain sheet.)
    flows = []
    for i, across in enumerate((-56, -37, 37, 56)):
        begins = 7 + (step * 2 + i * 3) % 6
        for a, b in ((begins, begins + 5), (begins + 8, begins + 16)):
            if min(b, last - 2) - a > 3:
                line = [at(k, across) for k in range(a, min(b, last - 2) + 1)]
                flows.append(path([(line[0][0] + x, line[0][1] + y) for x, y in (pol(1.9, a_) for a_ in range(180, 361, 30))] + [(x + 1.9, y) for x, y in line[1:-1]] + [(line[-1][0] + x, line[-1][1] + y) for x, y in (pol(1.9, a_) for a_ in range(0, 181, 30))] + [(x - 1.9, y) for x, y in line[-2:0:-1]]))
    hem = even([at(last, a) for a in range(-90, 91, 15)], 48)
    white = path(ribbon(hem, lambda s: 10 * min(1, 8 * s + .4, 8 * (1 - s) + .4) * (.62 + .5 * abs(math.sin(math.pi * 8 * s)))))
    return [shape("deep", sheet(0))] + ([shape("main", sheet(5.5))] if last > 9 else []) + [shape("light", *flows, white)]


def let_go(late):
    """What becomes of the bell: it falls into bubbles all along its edge at once; they rise and burst."""
    them = [(-41, 40, 5.6), (-37, 23, 4.6), (-33, 4, 6.4), (-29, -18, 4.8), (-15, -36, 6), (6, -41, 4.6), (22, -33, 6.2), (32, -13, 5), (35, 8, 6.4), (38, 27, 4.6), (42, 41, 5.6)]
    return bubbles([(x * (1 + .05 * late), y - 3 * late, r) for x, y, r in (them[1::2] if late else them)])


def arch():
    """The great gate: two breakers that stand up behind whoever comes, one from each side, and close over it; then they fall away from each other."""
    def wave(up, over, foam=True):
        back = [(47, 47), (49, 24), (47, -4), (38, -29), (22, -41), (7, -35), (1, -20)]
        face = [(25, 47), (31, 26), (32, 6), (27, -12), (17, -23), (8, -26), (1, -20)]
        shapes = []
        # (One higher than the other, over whose crest its own comes: two alike were a heart.)
        for way, by, further in ((1, .64, .9), (-1, 1, 1.24)):
            put = lambda line: [(way * (41 + (x - 41) * (1 - (1 - over) * min(1, max(0, 47 - y) / 60)) * (further if y < 0 and x < 41 else 1)), 47 - (47 - y) * up * by) for x, y in line]
            shapes += breaker(put(back), put(face), (.42, 9.5, 6) if foam else None, ((.26, .06, .84, 5), (.66, .1, .84, 5.4)) if up > .5 else ((.45, .1, .8, 5),))
        return shapes
    drops_ = lambda y, k: [spray([(way * x, y + dy, r * k, 90 + way * lean) for way in (1, -1) for x, dy, r, lean in ((8, 0, 3.4, 10), (21, 8, 3, 40))])]
    return [wave(.3, .45), wave(.66, .6), wave(.98, .86), wave(1, 1), wave(.97, 1) + [spray([(8, -45, 3.4, 90), (20, -40, 3, 120), (-46, -44, 3, 60)])], wave(.6, .5) + drops_(-26, 1.2), wave(.26, .4, False)]


WATER = Element(
    "water", HARM, HELP, lean="#2b5f7c", hole="#0b2136", glints=("#ffffff", "#4b9fdb"),
    light=("#06485c", "#5fb2b4", .62), help_light=("#1f95a6", "#bdeeea", .5),
    tooth=claw, bit=bead, wheel=surf, own=own, grain=("particle.disc", 1),
    called={"bolt": "jet", "great": "wave", "breaks": "bursts", "low": "splash", "high": "breaks-over", "run": "roller", "surge": "runs-through", "falls": "column", "fallen": "column-breaks", "strong-help": "bell",
            "curtain": "waves", "fingers": "arch", "tongues": "laps", "candles": "bubbles", "lights": "rising", "gate": "whirlpool"},
    measures={"bolt": {"size": .75, "grown": 2.2, "begins": -.48}, "falls-down": {"size": 2.1, "held": -22}, "fallen": {"by": 1.3}, "strong-help": {"by": 1.12, "place": (0, 0, -.35), "foot": 47}, "out": {"ink": False, "moves": [-.5, -.28, 0]}, "tongues": {"foot": 47}, "tongues-many": {"foot": 47}, "tongues-beside": {"foot": 47, "ink": False}, "ring-beside": {"ink": False}})
