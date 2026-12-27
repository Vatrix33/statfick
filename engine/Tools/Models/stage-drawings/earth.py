"""Earth (GM7 step D2; Docs/Game/Magic.md): its table and its own drawings. All of it is hewn stone: thick, square blocks with a lit edge above and a dark one below, no two alike. It has weight:
what is thrown falls down, what falls lands, and dust goes out from there along the ground."""
import math

from draw import path, placed, ring, shape
from pattern import RIM, Element, pol, ribbon

HARM = {"deep": "#7d5730", "main": "#c0904f", "light": "#efd49c", "dust": "#e4cfa0"}          # the circles' (tools/magic-circles), a little brighter
HELP = {"deep": "#a07a48", "main": "#e0c48c", "light": "#fff3d2", "dust": "#f3e6c8"}          # sandstone in the sun

# ---------- the pen ----------

# Stones by their corners about 0, 0, each as far as 1: square ones with some of their corners broken off. None is even.
STONES = [
    [(-1, -.52), (-.62, -1), (.72, -.92), (1, -.44), (.9, .86), (-.34, 1), (-.98, .62)],
    [(-.94, -.86), (.3, -1), (1, -.4), (.98, .7), (.4, 1), (-.9, .84)],
    [(-.98, -.7), (.62, -1), (1, -.58), (.94, .5), (.36, .98), (-.8, .94)],
]
# Slabs that stand on 0, 0, one wide and one high, their heads broken off aslant. (With both corners off a long one was a coffin.)
SLABS = [
    [(-.5, 0), (-.5, -.86), (-.34, -.95), (.5, -1), (.5, 0)],
    [(-.48, 0), (-.5, -.94), (-.1, -1), (.4, -.9), (.52, -.76), (.5, 0)],
    [(-.5, 0), (-.5, -.88), (-.2, -1), (.5, -.94), (.5, 0)],
]


def hewn(corners, x=0.0, y=0.0, angle=0.0, bevel=3.0, sun=(.32, -.95), least=.3):
    """A stone by its corners about 0, 0 (none turns inward), put at x, y and turned: its outline, its edges that look to the light, and those that look away from it. `least`: the smallest its face
    may be, a share of it."""
    xs, ys = [px for px, _ in corners], [py for _, py in corners]
    mx, my, w, h = (min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2, (max(xs) - min(xs)) / 2, (max(ys) - min(ys)) / 2
    face = [(mx + (px - mx) * max(least, 1 - bevel / w), my + (py - my) * max(least, 1 - bevel / h)) for px, py in corners]
    outer, inner, count = placed(corners, x, y, angle), placed(face, x, y, angle), len(corners)
    way = 1 if sum(ax * by - bx * ay for (ax, ay), (bx, by) in zip(corners, corners[1:] + corners[:1])) > 0 else -1
    def edges(looks):
        """The edges for which `looks` holds, as one strip: they lie next to each other."""
        them = []
        for i in range(count):
            (ax, ay), (bx, by) = outer[i], outer[(i + 1) % count]
            long = math.dist(outer[i], outer[(i + 1) % count]) or 1
            them.append(looks(((by - ay) * sun[0] - (bx - ax) * sun[1]) / long * way))
        if all(them) or not any(them):
            return []
        first = next(i for i in range(count) if them[i] and not them[i - 1])
        last = first
        while them[(last + 1) % count] and last - first < count - 2:
            last += 1
        return [outer[i % count] for i in range(first, last + 2)] + [inner[i % count] for i in range(last + 1, first - 1, -1)]
    return outer, edges(lambda to: to > .42), edges(lambda to: to < -.3)


def stones(them, faces=3, **more):
    """Stones that don't lie over each other, each as `hewn` wants it, in one shape for each colour; `faces`: small ones have no dark edge and are lit to their middle (2), or are of one colour
    (1): more was ink alone."""
    whole, lit, shaded = zip(*[hewn(*(one if faces > 2 else (*one[:4], 99)), least=.3 if faces > 2 else .03, **more) for one in them])
    found = [shape("main", *[path(one) for one in whole])]
    if faces > 2:
        found.append(shape("deep", *[path(one) for one in shaded if one]))
    if faces > 1:
        found.append(shape("light", *[path(one) for one in lit if one]))
    return found


def stone(x, y, r, turn=0.0, kind=0, wide=1.0, bevel=None):
    """One of STONES, `r` from its middle to its sides."""
    return [(px * r * wide, py * r) for px, py in STONES[kind % 3]], x, y, turn, bevel or r * .34


def slab(x, y, wide, high, lean=0.0, kind=0, bevel=None):
    """One of SLABS that stands on x, y."""
    return [(px * wide, py * high) for px, py in SLABS[kind % 3]], x, y, lean, bevel or wide * .2


def crack(x, y, long, angle=0.0, thick=2.4):
    """A crack in a great stone, from x, y downward: open at its edge."""
    return path(placed([(-thick, 0), (thick * .5, long * .34), (-thick * 1.1, long * .5), (thick * .7, long), (0, long * .52), (thick * 1.7, long * .32), (thick, 0)], x, y, angle))


def billow(x, foot, wide, high, seed=0, way=0.0):
    """Dust that lies on the ground, `foot`, about x: lumps of unlike size next to each other, the largest in the middle or, with `way`, to one side (below 0 away from whoever struck). (With soft
    sides it was a loaf.)"""
    lumps = [(x + wide * (at + way * .3 * (1 - abs(at))), wide * r, high * h) for at, r, h in ((-.72, .28, .42), (-.3, .36, .78), (.16, .4, 1), (.6, .34, .62), (.84, .16, .3))[:: 1 if seed % 2 else -1]]
    lumps = [(px if seed % 2 else 2 * x - px, r, h) for px, r, h in lumps]
    left, right = min(px - r for px, r, _ in lumps), max(px + r for px, r, _ in lumps)
    top = lambda at: max((h * math.sqrt(1 - ((at - px) / r) ** 2) for px, r, h in lumps if abs(at - px) < r), default=0)
    return path([(left + (right - left) * i / 34, foot - top(left + (right - left) * i / 34)) for i in range(35)] + [(x + wide * .4, foot + 1.4), (x - wide * .4, foot + 1.4)])


def puff(x, y, r, seed=0):
    """Dust in the air: a round of lumps."""
    return path([(x + math.cos(a) * r * far, y + math.sin(a) * r * far * .9) for a, far in ((math.tau * i / 24, .76 + .24 * abs(math.sin(math.pi * (i / 24 * 5 + seed * .4)))) for i in range(24))])


def tooth(x, y, long, wide, angle=0.0, curl=0.0):
    """A square block that stands on x, y."""
    return path(placed([(px * wide, py * long) for px, py in SLABS[1 if curl >= 0 else 2]], x, y, angle))


def bit(x, y, r):
    """A small stone, one corner of it broken off."""
    return path([(x + px * r, y + py * r) for px, py in ((-1, -.9), (.45, -1), (1, -.4), (.95, .9), (-.85, 1))])


def wheel(count, inner, outer, curl=.3, turn=0.0, uneven=.8, middle=(0, 0), squeeze=1.0):
    """A round of stones in one outline, no two as broad or as high."""
    corners, step = [], 360 / count
    for i in range(count):
        a, far = turn + i * step, inner + (outer - inner) * (1, uneven, .9, uneven * 1.1)[i % 4]
        corners += [pol(far, a + step * (.06, .14)[i % 2]), pol(far, a + step * (.86, .78)[i % 2]), pol(inner, a + step * .92), pol(inner, a + step * 1.0)]
    return path([(middle[0] + x, middle[1] + y * squeeze) for x, y in corners])


# How long each stone of a round is, degrees with its gap, and how much farther out than the others it stands.
ROUND = ((52, 0), (34, 3), (46, 1), (30, 4), (58, 0), (38, 3), (44, 1), (58, 2.4))


def laid(r, thick, turn, there, gap):
    """A round of flat stones, as they are laid about a place, the first `there` of them: their corners and those of their faces."""
    whole, faces, a = [], [], turn
    for long, out in ROUND[:there]:
        arc = lambda near, far, by: [pol(far, a + by + (long - 2 * by) * k / 6) for k in range(7)] + [pol(near, a + by + (long - 2 * by) * k / 6) for k in range(6, -1, -1)]
        whole.append(arc(r - thick, r + out, gap / 2))
        faces.append(arc(r - thick * .66, r + out - thick * .3, gap / 2 + 100 / r))
        a += long
    return whole, faces


def paved(r, thick, turn=0.0, there=8, gap=5.0, core=True):
    """Flat stones in a round on the ground (it lies)."""
    whole, faces = laid(r, thick, turn, there, gap)
    return [shape("deep", *map(path, whole))] + ([shape("light", *map(path, faces))] if core else [])


def tilting(edge, foot, wide, high, lean, kind=0, bevel=None):
    """A slab that turns over its lower edge on the far side, `edge`: `lean` degrees from upright, away from whoever sent it."""
    a = math.radians(lean)
    return slab(edge + wide / 2 * math.cos(a), foot - wide / 2 * math.sin(a), wide, high, -lean, kind, bevel)


def trail(begins, ends, thick, seed=0):
    """Dust that is drawn out behind what flies, from one X to another."""
    line = [(begins + (ends - begins) * i / 16, thick * (1 - i / 16) ** .8 * (.72 + .28 * abs(math.sin(math.pi * (i / 16 * 3.3 + seed * .4))))) for i in range(17)]
    return path([(x, -h) for x, h in line] + [(x, h * .92) for x, h in line[-2::-1]])


def flown(them, t, falls=1.0, faces=3, k=1.0):
    """Stones that were thrown and fall: each where it begins, how fast across and down (a picture's time each), its size, its kind and how it turns; `t` pictures later."""
    return stones([stone(x + vx * t, min(y + vy * t + falls * t * t, 47 - r * k * .8), r * k, turns * t + kind * 40, kind) for x, y, vx, vy, r, kind, turns in them], faces)


# ---------- its own drawings ----------


def own():
    found = {}

    # ---------- the caster ----------
    # The sign on the ground: flat stones that are laid in a round, one after another, and sink again.
    found["seal"] = [paved(34, 9, 0, 3), paved(36, 10, 4, 6), paved(37, 10, 8), paved(37, 10, 8), paved(37, 10, 8), paved(37, 10, 8), paved(37.5, 8, 8), paved(38, 6, 8, core=False), paved(38.5, 4.5, 8, gap=14, core=False)]
    # Stones that stand on it: low and thick, no two as high.
    def rim(up, step, before):
        them = []
        for i, (a, wide, high) in enumerate(((24, 11, .8), (68, 14, 1), (112, 12, .7), (156, 13, .92))):
            x, y = pol(38, a if before else a + 180 + 6, RIM)
            them.append(slab(x, y + 1, wide, max(4, (17 if before else 23) * high * up), (2, -3, 4, -2)[i] * (1 if step % 2 else -.4), i, 2.8))
        return stones(them)
    for name, before in (("rim", True), ("rim-behind", False)):
        found[name] = [rim(.28, 0, before), rim(.8, 1, before), rim(1.04, 0, before), rim(.96, 1, before), rim(.96, 1, before), rim(.66, 0, before), rim(.3, 0, before)]
    # What gathers: stones drawn in from all sides to a rock that grows.
    def gather(far, r, turn):
        shapes = stones([stone(*pol(far, turn + a), size, turn * 3 + a, i) for i, (a, size) in enumerate(((0, 6.5), (75, 5), (140, 7), (215, 5.4), (290, 6)))], 2) if far else []
        return shapes + (stones([stone(0, 0, r, turn * .5, 0)], 3 if r > 12 else 2) if r else [])
    found["gather"] = [gather(39, 0, 0), gather(33, 10, 36), gather(26, 15, 72), gather(0, 21, 100), gather(0, 25, 124), gather(0, 23, 140)]

    # ---------- what flies ----------
    # A thrown rock that turns over and over, dust drawn out behind it.
    def bolt(turn, seed):
        clods = [(14, -17 + seed * 2, 4.4), (27, 14 - seed * 2, 3.8), (36, -9 + seed, 3)]
        return [shape("dust", trail(-14, 48, 15, seed))] + stones([stone(x, y, r, turn * 2, i) for i, (x, y, r) in enumerate(clods)], 1) + stones([stone(-24, 0, 22, -turn, 0)])
    found["bolt"] = [bolt(22 * i, i) for i in range(4)]
    # The great one: a slab as high as a house's door that has broken out of the ground and comes on, leaning over what is before it; it throws up clods before its foot, and dust behind.
    def great(step):
        lean = 17 + (0, 2.5, .5, -2)[step]
        clods = [(-22, 36 - step % 2 * 7, 6), (-34, 42 - (step + 1) % 2 * 9, 5), (-13, 41, 7), (31, 30 - step % 2 * 5, 4.4)]
        return [shape("dust", billow(27, 47, 23, 24, step, .1))] + stones([tilting(-11, 47, 30, 84, lean, 0, 5.4)]) + [shape("deep", crack(-9, -6, 25, -24))] + stones([stone(x, y, r, step * 60, i) for i, (x, y, r) in enumerate(clods)], 2)
    found["great"] = [great(step) for step in range(4)]
    # What falls on all: a boulder, dust and clods above it. (It is turned with its way, so the light comes from behind it.)
    def boulder(step):
        clods = [(22, -22 + step * 2, 5), (34, 16 - step * 2, 4.4), (12, 27, 4)]
        return [shape("dust", trail(-10, 49, 22, step))] + stones([stone(x, y, r, step * 50, i) for i, (x, y, r) in enumerate(clods)], 2, sun=(.95, .3)) + stones([stone(-17, 0, 28, step * 9, 0)], sun=(.95, .3)) + [shape("deep", crack(6, -7, 22, 78))]
    found["falls"] = [boulder(step) for step in range(4)]

    # ---------- what it does ----------
    # The rock breaks on the body. Its pieces are thrown on past it, and they are heavy: they fall. (From the chest, 24, 0.)
    # (Dust behind each of the great ones says where they come from: alone they were crates that hung in the air.)
    PIECES = [(21, -8, -14.8, -17, 11.5, 0, 30), (18, 1, -8, -8, 14.5, 1, 18), (23, 9, -3, 0, 10.5, 2, -34), (20, -4, -21, -15, 7, 2, 50), (22, 6, -20, -2, 6.4, 0, 60)]
    def wake(t, falls, thick, back):
        """The dust behind those of the first three that are in the air, from where they were `back` pictures ago."""
        at = lambda one, when: (one[0] + one[2] * when, one[1] + one[3] * when + falls * when * when)
        return shape("dust", *[path(ribbon([at(one, max(0, t - back) + (t - max(0, t - back)) * k / 8) for k in range(9)], lambda share: 1.5 + one[4] * thick * share ** .7)) for one in PIECES[:3] if at(one, t)[1] < 47 - one[4] * .8])
    found["low"] = [
        [shape("dust", puff(16, 0, 24, 0))] + flown(PIECES[:3], .25, 7, k=1.1), [wake(1.1, 7, 1.2, .8)] + flown(PIECES, 1.1, 7, k=1.04), [wake(2, 7, 1.3, 1.5)] + flown(PIECES, 2, 7),
        [wake(2.9, 7, .9, .9)] + flown(PIECES[:3], 2.9, 7, k=.94), flown(PIECES[:3], 3.8, 7, k=.8), flown(PIECES[:3], 4.3, 7, 2, k=.55)]
    # Where it breaks, before the body.
    def broken(them, k, out, faces=3):
        return stones([stone(math.cos(math.radians(a)) * out * far, -math.sin(math.radians(a)) * out * far + down * out / 40, r * k, a * 1.7 + out * 2, i) for i, (a, far, r, down) in enumerate(them)], faces)
    CHUNKS = [(150, 1, 16, 0), (35, .9, 13, 3), (262, .95, 14, 8), (205, 1.15, 8, 6), (330, 1.2, 9, 8)]
    found["flash"] = [[shape("dust", puff(0, 0, 33, 1))] + broken(CHUNKS[:3], 1.15, 15), broken(CHUNKS, .8, 30, 2), broken(CHUNKS, .5, 35, 1)]
    found["breaks"] = [broken(CHUNKS[:3], 1, 24), broken(CHUNKS[:3], .85, 31), broken(CHUNKS[:3], .6, 37, 2)]
    # The slab falls over whoever is struck (it lies behind them), breaks on the ground, and its pieces jump and lie; clods are thrown up and come down.
    found["high"] = topples()
    # The ground breaks up before the legs: blocks that are pushed up, and lie.
    def heaved(up, faces=3):
        return stones([slab(-23, 47, 22, 27 * up, -24, 1), slab(22, 47, 23, 33 * up, 20, 0), slab(-1, 47, 21, 20 * up, 5, 2)], faces)
    found["tongues"] = [heaved(.6), heaved(1), heaved(1.05), heaved(.8), heaved(.55)]
    # What runs out over the ground (it lies): a round of flat stones that are lifted and laid down again farther out.
    found["ring"] = [paved(21, 12, 0), paved(31, 11, 10), paved(40, 9, 20), paved(45, 7, 30, gap=12, core=False)]

    # At all, it runs: slabs that tilt up one after another out of the ground, each over the next.
    def run(step):
        high = lambda i: (.7, 1, .86, .5)[(step + i) % 4]
        return [shape("dust", billow(33, 45, 17, 14, step, .4))] + stones([tilting(8, 45, 24, 60 * high(1), 40, 0, 4)]) + stones([tilting(-19, 45, 20, 42 * high(0), 44, 1, 4)]) + stones([stone(-45, 37 - step % 2 * 9, 5, step * 40, 0)], 1)
    found["run"] = [run(step) for step in range(4)]
    # And at each: three of them break out of the ground at once, away from whoever struck, and fall flat. (Slim and upright they were crystals: Frozen.)
    def surge(up, lean, dust, faces=3):
        clouds = [shape("dust", billow(-28, 46, 21, dust, 1, -.3), billow(29, 46, 19, dust * .8, 3, .3))] if dust else []
        return stones([tilting(23, 46, 25, 45 * up, lean * .8, 2, 4)], faces) + stones([tilting(1, 46, 30, 66 * up, lean, 0, 4.6)], faces) + stones([tilting(-20, 46, 22, 38 * up, lean * 1.3, 1, 4)], faces) + clouds
    found["surge"] = [surge(.55, 20, 7), surge(1, 28, 12), surge(1.04, 34, 15), surge(.8, 52, 17), surge(.56, 66, 14), surge(.4, 74, 8)]
    # The boulder has come down: it cracks, comes apart, and its pieces roll away to both sides and lie.
    found["fallen"] = splits()
    # What is left of a miss: stones that fall, and lie.
    LEFT = [(-4, -8, -7, -7, 13, 0, 30), (8, 0, 5, -10, 10.5, 1, -40), (2, 10, -12, -2, 9, 2, 50)]
    found["out"] = [flown(LEFT, .5, 10), flown(LEFT, 1.3, 10), flown(LEFT, 2, 10, k=.95), flown(LEFT, 2.5, 10, k=.85), flown(LEFT, 2.6, 10, 2, k=.6)]

    # ---------- help ----------
    # Small square stones come up in a round about the feet, one after another, stand, and sink back.
    def candles(lit, up, before):
        them = []
        for i in range(10):
            a = (90, 270, 126, 306, 54, 234, 162, 342, 18, 198)[i]
            x, y = pol(38, a, RIM)
            if i < lit and (y > 0) == before:
                them.append(slab(x, y + 2, (12, 10, 13, 11)[i % 4], (15, 11, 13)[i % 3] * up * (.55 if i >= lit - 2 and lit < 10 else 1), 0, i, 2.4))
        return stones(them, 3 if up > .5 else 1)
    for name, before in (("candles", True), ("candles-behind", False)):
        found[name] = [candles(3, .8, before), candles(6, 1, before), candles(10, 1.08, before), candles(10, 1, before), candles(10, 1, before), candles(10, 1, before), candles(10, .66, before), candles(10, .3, before)]
    # Small stones that are lifted past the body.
    def rising(step):
        them = []
        for i, (x, begins, r) in enumerate(((-38, 0, 5.4), (33, 22, 6), (-31, 46, 5), (41, 62, 5.4))):
            y = 44 - (begins + step * 13)
            if y > -40:
                them.append(stone(x + math.sin((step + begins) * .9) * 3, y, r * min(1, .5 + (46 - y) / 50) * (1 if y > -26 else .6), step * 14 + i * 35, i))
        return stones(them) if them else []
    found["lights"] = [rising(step) for step in range(7)]
    # What gathers before the hand: a hewn stone, and flat ones laid in a round about it.
    def lantern(r, halo, turn=0.0, gone=False):
        shapes = [one | {"colour": "main"} for one in paved(halo, 6, turn, gap=8, core=False)] if halo else []
        return shapes if gone else shapes + stones([stone(0, 0, r, 0, 0)])
    found["lantern"] = [lantern(14, 26), lantern(18, 35, 8), lantern(18, 38, 16), lantern(18, 38, 24), lantern(0, 45, 32, True)]
    found["wick"] = [stones([stone(0, 0, r, 0, 0)]) for r in (7, 10, 13)]
    found["wick-lit"] = [stones([stone(0, 0, 13, 0, 0)])]
    found["strong-help"] = [wall(up) for up in (.34, .68, 1.06, 1, 1, .66, .3)]

    # ---------- a call ----------
    # What turns before the hand: the round of flat stones once more, upright and seen from aslant. (A square frame there was a picture's.)
    def turning(r, across, turn):
        whole, faces = ([path([(x * across, y) for x, y in one]) for one in them] for them in laid(r, 14, turn, 8, 6))
        return [shape("deep", *whole), shape("light", *faces)]
    found["hoop"] = [turning(24, 1, 0), turning(35, .84, 20), turning(38, .6, 40), turning(38, .84, 60), turning(38, 1, 80)]
    # A gate in the ground (it lies): a square shaft that opens like a cleft, kerbstones about it, no two as long; its far wall is seen.
    def gate(across, along_):
        put = lambda corners: path(placed(corners, 0, 0, 7))
        sides, wide = [], 12
        for shares, a, b in (((0, .3, .72, 1), (-across - wide, -along_ - wide), (across, -along_ - wide)), ((0, .55, 1), (across, -along_ - wide), (across, along_)), ((0, .42, .66, 1), (across + wide, along_), (-across, along_)), ((0, .4, 1), (-across - wide, along_ + wide), (-across - wide, -along_))):
            for k, (p, q) in enumerate(zip(shares, shares[1:])):
                (x0, y0), (x1, y1), out = (a[0] + (b[0] - a[0]) * p, a[1] + (b[1] - a[1]) * p), (a[0] + (b[0] - a[0]) * q, a[1] + (b[1] - a[1]) * q), (0, 2.4, 1)[k]
                box = [min(x0, x1), min(y0, y1), max(x0, x1), max(y0, y1)]
                if a[1] == b[1]:
                    box = [box[0], box[1] - (out if box[1] < 0 else 0), box[2], box[1] + wide + (out if box[1] > 0 else 0)]
                else:
                    box = [box[0] - (out if box[0] < 0 else 0), box[1], box[0] + wide + (out if box[0] > 0 else 0), box[3]]
                sides.append([(box[0] + .7, box[1] + .7), (box[2] - .7, box[1] + .7), (box[2] - .7, box[3] - .7), (box[0] + .7, box[3] - .7)])
        hole = lambda top: put([(-across, top), (across, top), (across, along_), (-across, along_)])
        return [shape("light", *[put(one) for one in sides]), shape("deep", hole(-along_)), shape("hole", hole(-along_ + min(12, along_)))]
    found["gate"] = [gate(12, 3), gate(24, 13), gate(30, 26), gate(31, 30), gate(31, 30), gate(31, 30), gate(31, 27), gate(26, 14), gate(16, 4)]
    # Squared stones pile up round it, one course before whoever comes and up to three behind, and sink again.
    def piles(up, before):
        courses = [[] for _ in range(3)]
        for i, (a, wide, tall) in enumerate(((22, 16, 17), (64, 19, 12), (116, 18, 14), (160, 16, 17)) if before else ((200, 17, 30), (244, 20, 45), (298, 19, 31), (340, 17, 24))):
            x, y = pol(36, a, RIM)
            high, thick = tall * up, min(tall, 15.5)
            for course in range(3):
                left = min(high - course * thick, thick)
                if left > (0 if not course else 6):
                    courses[course].append(slab(x + ((0, 1.6, -1)[course]) * (1 if i % 2 else -1), y + 34 - course * thick, wide * (1, .88, .8)[course], left, 0, i + course, 3))
        return [one for course in courses if course for one in stones(course, 3 if up > .4 else 1)]
    for name, before in (("curtain", True), ("curtain-behind", False)):
        found[name] = [piles(.3, before), piles(.85, before), piles(1.25, before), piles(1.3, before), piles(1.25, before), piles(.7, before), piles(.25, before)]
    found["fingers"] = [portal(.3), portal(.72), portal(1, 9), portal(1, 0, True), portal(1, 0), portal(.58, 0), portal(.15, 0)]
    return found


def topples():
    """The great slab as it falls over whoever is struck, in seven pictures."""
    foot, edge = 49, 25
    clods = [(-4, 38, -5, -25, 7, 0, 40), (18, 40, 5, -20, 6.4, 1, -50), (-24, 40, -5, -17, 6, 2, 60), (13, 38, 3, -31, 5, 2, 30)]
    dust = lambda wide, high, seed: shape("dust", billow(-28, foot, wide, high, seed, -.3), billow(31, foot, wide * .84, high * .8, seed + 1, .3))
    comes = [shape("dust", billow(38, foot, 12, 14, 0))] + stones([tilting(edge, foot, 27, 74, 36, 0, 5)]) + [shape("deep", crack(-4, -2, 24, -46))]
    strikes = stones([tilting(edge, foot, 27, 73, 72, 0, 5)]) + [shape("deep", crack(-8, 9, 18, 16), crack(12, 16, 17, 14)), dust(14, 9, 1)]
    def pieces(hop, apart, k=1.0, faces=3):
        them = [(17, 13, 1), (-7, 13.5, 0), (-32, 12, 2)]
        return stones([stone(x + (x + 7) * apart * .1, foot - r * k - hop * (.6, 1, .8)[i], r * k, (-6, 5, -9)[i] * apart, kind, 1.06) for i, (x, r, kind) in enumerate(them)], faces)
    return [comes, strikes, flown(clods, .8, 6.2) + pieces(0, 0) + [dust(18, 15, 2)], flown(clods, 1.9, 6.2) + pieces(7, 1) + [dust(20, 18, 3)], flown(clods, 3, 6.2) + pieces(2, 1.4) + [dust(20, 15, 4)],
            flown(clods, 4.1, 6.2, k=.8) + pieces(0, 1.5, .84) + [dust(18, 9, 5)], flown(clods[3:], 5, 6.2, 2, k=.7) + pieces(0, 1.5, .62) + [dust(15, 4, 6)]]


def splits():
    """The boulder as it comes down, in seven pictures."""
    foot = 48
    whole = [shape("dust", billow(-28, foot, 22, 11, 0, -.3), billow(29, foot, 21, 9, 1, .3))] + stones([stone(0, 21, 27, 6, 0)]) + [shape("deep", crack(-3, -5, 27, 8, 3))]
    # (They are down again in the third picture: longer in the air they were a cloud of stones, and heavy ones lie.)
    parts = [(-14, 16, -8, -9, 17, 0, -20), (14, 14, 8.5, -8, 15.5, 1, 22), (1, 32, -1.5, -2, 14, 2, 7)]
    def rolled(t, k, high, seed, faces=3):
        dust = [shape("dust", billow(-31, foot, 18, high, seed, -.3), billow(32, foot, 18, high * .85, seed + 1, .3))] if high else []
        return stones([stone(x + vx * t, min(y + vy * t + 8 * t * t, foot - r * k), r * k, turns * t, kind) for x, y, vx, vy, r, kind, turns in parts], faces) + dust
    return [whole, rolled(.6, 1.02, 15, 1), rolled(1.4, 1, 18, 2), rolled(1.9, .98, 16, 3), rolled(2.1, .94, 12, 4), rolled(2.4, .78, 8, 5), rolled(2.6, .58, 4, 6)]


def wall(up):
    """A low wall about the feet of whoever is helped, behind them from one side to the other, `up` of it out of the ground: three courses of squared stones, gaps in the uppermost. (It is seen from
    above: farther up in the middle.)"""
    shapes, foot = [], 46
    at = lambda a: (math.sin(math.radians(a)) * 43, foot - math.cos(math.radians(a)) * 43 * RIM)
    tall = 36 * up
    for course, (low, high, joints) in enumerate(((0, 13, (-90, -50, -19, 12, 46, 90)), (13, 25, (-90, -34, -3, 27, 60, 90)), (25, 36, (-90, -46, -20, 14, 44, 90)))):
        if low >= tall:
            continue
        them = []
        for i, (a, b) in enumerate(zip(joints, joints[1:])):
            if course == 2 and i % 2:
                continue
            (x0, y0), (x1, y1) = at(a), at(b)
            top = min(high, tall)
            them.append(([(x0, y0 - low), (x0, y0 - top), (x1, y1 - top), (x1, y1 - low)], 0, 0, 0, 2.6))
        shapes += stones(them)
    return shapes


def portal(up, above=None, lands=False):
    """The great gate: two standing stones behind whoever comes, and a third that comes down across them (`above`: how far it still is). The one toward the enemy is the lower: over it one sees the face
    of whoever called, who mostly stands there. (Behind a level stone they were hidden.)"""
    foot, posts = 47, ((-32, 23, 64), (32, 24, 46))
    down = (posts[0][2] - posts[1][2]) / 64 * up                    # how steeply the third lies
    shapes = stones([([(-.5 * wide, 0), (-.52 * wide, -high * up + .5 * wide * -down + 3), (-.44 * wide, -high * up - .44 * wide * down), (.46 * wide, -high * up + .46 * wide * down), (.5 * wide, -high * up + .5 * wide * down + 3), (.48 * wide, 0)], x, foot, 0, 4.4)
                     for x, wide, high in posts])
    if above is not None:
        shapes += stones([([(-46, 8), (-47.5, -5), (-43, -9), (10, -9.5), (43, -7), (48, -2), (46, 8)], 0, foot - (posts[0][2] + posts[1][2]) / 2 * up - 8 - above, math.degrees(math.atan(down)) - (5 if above else 0), 4)])
    if lands:
        shapes.append(shape("dust", billow(-40, foot - 64, 9, 6, 1, -.4), billow(40, foot - 42, 9, 6, 2, .4)))
    return shapes


EARTH = Element(
    "earth", HARM, HELP, lean="#5c4128", hole="#1d130a", glints=("#efd49c", "#7d5730"),
    light=("#4a2e0e", "#deac58", .7), help_light=("#8a6b42", "#ecdcb8", .5),
    tooth=tooth, bit=bit, wheel=wheel, own=own, grain=("particle.shard", 1),
    called={"bolt": "rock", "great": "slab", "breaks": "chips", "low": "pieces", "high": "topples", "run": "slabs", "surge": "breaks-out", "falls": "boulder", "fallen": "boulder-breaks", "tongues": "heaved",
            "out": "left", "candles": "stones", "strong-help": "wall", "curtain": "piles", "fingers": "portal"},
    measures={"seal": {"ink": False}, "bolt": {"size": .8, "grown": 2.2, "held": -24, "begins": -.31, "falls": -2.2}, "great": {"size": 1.0, "grown": 3.0, "held": 4, "begins": -.15, "slows": 2.3, "stands": 47},
              "falls-down": {"size": 1.65, "held": -18}, "breaks-many": {"by": .9}, "high": {"by": 1.08, "foot": 49}, "surge": {"foot": 46}, "fallen": {"foot": 48}, "tongues": {"foot": 47},
              "tongues-many": {"foot": 47}, "tongues-beside": {"foot": 47, "by": 1.6}, "ring-beside": {"ink": False}, "out": {"ink": False, "moves": [-.2, 0, 0], "lowest": 47}, "out-thrown": {"ink": False, "moves": [-.5, -1.9, 0]}, "out-beside": {"at": .06, "by": 1.6},
              "candles": {"ink": True}, "strong-help": {"by": 1.1, "place": (0, 0, -.35), "foot": 46}})
