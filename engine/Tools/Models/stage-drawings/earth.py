"""Earth (GM7 step D2; Docs/Game/Magic.md): its table and its own drawings. All of it is hewn stone: thick, square blocks with a lit edge above and a dark one below, no two alike. It has weight:
what is thrown falls down, what falls lands, and dust goes out from there along the ground."""
import math

from draw import path, placed, ring, shape
from pattern import RIM, Element, on_sheet, pol, ribbon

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


def above(corners, ground):
    """What of an outline is above the ground (Y `ground`), cut off straight there."""
    found = []
    for (ax, ay), (bx, by) in zip(corners, corners[1:] + corners[:1]):
        if ay <= ground:
            found.append((ax, ay))
        if (ay - ground) * (by - ground) < 0:
            found.append((ax + (bx - ax) * (ground - ay) / (by - ay), ground))
    return found if len(found) > 2 and ground - min(y for _, y in found) > 2.5 else []


def stones(them, faces=3, ground=None, **more):
    """Stones that don't lie over each other, each as `hewn` wants it, in one shape for each colour; `faces`: small ones have no dark edge and are lit to their middle (2), or are of one colour
    (1): more was ink alone. `ground`: what is below it isn't seen: so they sink."""
    found = [hewn(*(one if faces > 2 else (*one[:4], 99)), least=.3 if faces > 2 else .03, **more) for one in them]
    if ground is not None:
        found = [[above(one, ground) for one in them_] for them_ in found if above(them_[0], ground)]
    if not found:
        return []
    whole, lit, shaded = zip(*found)
    found = [shape("main", *[path(one) for one in whole])]
    if faces > 2 and any(shaded):
        found.append(shape("deep", *[path(one) for one in shaded if one]))
    if faces > 1 and any(lit):
        found.append(shape("light", *[path(one) for one in lit if one]))
    return found


def stone(x, y, r, turn=0.0, kind=0, wide=1.0, bevel=None):
    """One of STONES, `r` from its middle to its sides."""
    return [(px * r * wide, py * r) for px, py in STONES[kind % 3]], x, y, turn, bevel or r * .34


def slab(x, y, wide, high, lean=0.0, kind=0, bevel=None):
    """One of SLABS that stands on x, y."""
    return [(px * wide, py * high) for px, py in SLABS[kind % 3]], x, y, lean, bevel or wide * .2


def rift(one, a, b, thick=2.0, kinks=(0, 1.0, -.5, .9, 0)):
    """Where a stone breaks: a crack from one of its edges to another, widest at the one where it begins. `one`: the stone as `hewn` wants it; `a`, `b`: points on its edges before it is turned. It always runs
    right through, and only as the stone breaks: a jagged one in the middle of a whole stone is the sign for high voltage, and Lightning's."""
    corners, x, y, angle = one[:4]
    line = [(a[0] + (b[0] - a[0]) * i / (len(kinks) - 1), a[1] + (b[1] - a[1]) * i / (len(kinks) - 1)) for i in range(len(kinks))]
    long = math.dist(a, b) or 1
    nx, ny = (a[1] - b[1]) / long, (b[0] - a[0]) / long
    line = [(px + nx * k * 2.6, py + ny * k * 2.6) for (px, py), k in zip(line, kinks)]
    wide = [thick * (1 - .62 * i / (len(line) - 1)) / 2 for i in range(len(line))]
    return path(placed([(px + nx * w, py + ny * w) for (px, py), w in zip(line, wide)] + [(px - nx * w, py - ny * w) for (px, py), w in zip(line[::-1], wide[::-1])], x, y, angle))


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


def flown(them, t, falls=1.0, faces=3, k=1.0, sunk=0.0, foot=47):
    """Stones that were thrown and fall: each where it begins, how fast across and down, its size, its kind and how it turns; `t` later. They lie on `foot` and roll no farther, and then sink into the
    ground, `sunk` of them."""
    found = []
    for x, y, vx, vy, r, kind, turns in them:
        rests = foot - r * k * .8
        lands = (-vy + math.sqrt(max(0, vy * vy + 4 * falls * (rests - y)))) / (2 * falls)          # when it is down
        since = min(t, lands + .05)
        found.append(stone(x + vx * since, min(y + vy * t + falls * t * t, rests) + sunk * r * k * 1.9, r * k, turns * since + kind * 40, kind))
    return stones(found, faces, foot if sunk else None)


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
        return [shape("dust", billow(27, 47, 23, 24, step, .1))] + stones([tilting(-11, 47, 30, 84, lean, 0, 5.4)]) + stones([stone(x, y, r, step * 60, i) for i, (x, y, r) in enumerate(clods)], 2)
    found["great"] = [great(step) for step in range(4)]
    # What falls on all: a boulder, dust and clods above it. (It is turned with its way, so the light comes from behind it.)
    def boulder(step):
        clods = [(22, -22 + step * 2, 5), (34, 16 - step * 2, 4.4), (12, 27, 4)]
        return [shape("dust", trail(-10, 49, 22, step))] + stones([stone(x, y, r, step * 50, i) for i, (x, y, r) in enumerate(clods)], 2, sun=(.95, .3)) + stones([stone(-17, 0, 28, step * 9, 0)], sun=(.95, .3))
    found["falls"] = [boulder(step) for step in range(4)]

    # ---------- what it does ----------
    # The rock breaks on the body. Its pieces are thrown on past it, and they are heavy: they fall. (From the chest, 24, 0.)
    # (Dust behind each of the great ones says where they come from: alone they were crates that hung in the air.)
    PIECES = [(21, -8, -14.2, -17, 11.5, 0, 30), (18, 1, -8, -8, 14.5, 1, 18), (23, 9, -3, 0, 10.5, 2, -34), (20, -4, -21, -15, 7, 2, 50), (22, 6, -20, -2, 6.4, 0, 60)]
    def wake(t, falls, thick, back):
        """The dust behind those of the first three that are in the air, from where they were `back` pictures ago."""
        at = lambda one, when: (one[0] + one[2] * when, one[1] + one[3] * when + falls * when * when)
        return shape("dust", *[path(ribbon([at(one, max(0, t - back) + (t - max(0, t - back)) * k / 8) for k in range(9)], lambda share: 1.5 + one[4] * thick * share ** .7)) for one in PIECES[:3] if at(one, t)[1] < 47 - one[4] * .8])
    found["low"] = [[shape("dust", puff(16, 0, 24, 0))] + flown(PIECES[:3], .25, 7, k=1.1)] + [[wake(t, 7, thick, back)] + flown(PIECES, t, 7, k=k) for t, thick, back, k in ((1, .9, .7, 1.04), (1.55, 1.3, 1.1, 1), (2.2, 1.2, 1.4, 1))] \
        + [[wake(2.85, 7, .9, .9)] + flown(PIECES[:3], 2.85, 7)] + [flown(PIECES[:3], t, 7, sunk=sunk) for t, sunk in ((3.5, 0), (4.1, .1), (4.7, .42), (5.3, .72))]
    # Where it breaks, before the body.
    def broken(them, k, out, faces=3):
        return stones([stone(math.cos(math.radians(a)) * out * far, -math.sin(math.radians(a)) * out * far + down * out / 40, r * k, a * 1.7 + out * 2, i) for i, (a, far, r, down) in enumerate(them)], faces)
    CHUNKS = [(150, 1, 16, 0), (35, .9, 13, 3), (262, .95, 14, 8), (205, 1.15, 8, 6), (330, 1.2, 9, 8)]
    found["flash"] = [[shape("dust", puff(0, 0, 33, 1))] + broken(CHUNKS[:3], 1.15, 15), broken(CHUNKS, .8, 30, 2), broken(CHUNKS, .5, 35, 1)]
    found["breaks"] = [broken(CHUNKS[:3], 1, 24), broken(CHUNKS[:3], .85, 31), broken(CHUNKS[:3], .6, 37, 2), broken(CHUNKS[:3], .32, 41, 2)]
    # The slab falls over whoever is struck (it lies behind them), breaks on the ground, and its pieces jump and lie; clods are thrown up and come down.
    found["high"] = topples()
    # The ground breaks up before the legs: blocks that are pushed up, and lie.
    def heaved(up, faces=3):
        return stones([slab(-23, 47, 22, 27 * up, -24, 1), slab(22, 47, 23, 33 * up, 20, 0), slab(-1, 47, 21, 20 * up, 5, 2)], faces)
    found["tongues"] = [heaved(.6), heaved(1), heaved(1.05), heaved(.9), heaved(.66), heaved(.42)]
    # What runs out over the ground (it lies): a round of flat stones that are lifted and laid down again farther out.
    found["ring"] = [paved(21, 12, 0), paved(31, 11, 10), paved(40, 9, 20), paved(45, 7, 30, gap=12, core=False)]

    # At all, it runs: slabs that tilt up one after another out of the ground, each over the next.
    def run(step):
        high = lambda i: (.7, 1, .86, .5)[(step + i) % 4]
        return [shape("dust", billow(33, 45, 17, 14, step, .4))] + stones([tilting(8, 45, 24, 60 * high(1), 40, 0, 4)]) + stones([tilting(-19, 45, 20, 42 * high(0), 44, 1, 4)]) + stones([stone(-45, 37 - step % 2 * 9, 5, step * 40, 0)], 1)
    found["run"] = [run(step) for step in range(4)]
    # And at each: two of them break out of the ground, away from whoever struck, no higher than the hips, fall flat and sink. (Slim and upright they were crystals: Frozen. Three, as high as the chest, were
    # more than what the strong spell throws down.)
    def surge(up, lean, dust, sunk=0.0):
        clouds = [shape("dust", billow(-28, 46, 17, dust, 1, -.3), billow(27, 46, 14, dust * .8, 3, .3))] if dust else []
        return stones([tilting(20, 46 + sunk, 25, 33 * up, lean * .8, 2, 4)], ground=46) + stones([tilting(-7, 46 + sunk, 27, 43 * up, lean, 0, 4.4)], ground=46) + clouds
    found["surge"] = [surge(.5, 18, 6), surge(.9, 24, 9), surge(1.06, 30, 11), surge(1.02, 36, 12), surge(1, 50, 13), surge(1, 68, 12), surge(1, 76, 10, 4), surge(1, 78, 7, 13), surge(1, 78, 4, 22.5)]
    # The boulder has come down: it cracks, comes apart, and its pieces roll away to both sides and lie.
    found["fallen"] = splits()
    # The one that came down beside somebody does the same, and throws nothing up.
    found["out"] = splits(beside=True)
    # What missed keeps its size and its weight: it goes on in drawings of its own, comes down behind whoever it missed, breaks there, and the dust goes up as it lands.
    found["bolt-past"], found["great-past"], found["run-past"] = lands(bolt), topples_past(), sinks()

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
    found["strong-help"] = [wall(up) for up in (.34, .68, 1.06, 1, 1, .64, .32, .12)]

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
    found["gate"] = [gate(12, 3), gate(24, 13), gate(30, 24), gate(31, 30), gate(31, 30), gate(31, 30), gate(31, 30), gate(31, 30), gate(31, 27), gate(31, 20), gate(30.5, 11), gate(30, 3)]
    # Squared stones pile up round it, one course before whoever comes and up to three behind, and sink again. As it shuts its two sides come together, and they with them (`open_`, a share of its width):
    # left where they stood they hung over the grass.
    def piles(up, before, open_=1.0):
        courses = [[] for _ in range(3)]
        for i, (a, wide, tall) in enumerate(((22, 16, 17), (64, 19, 12), (116, 18, 14), (160, 16, 17)) if before else ((200, 17, 30), (244, 20, 45), (298, 19, 31), (340, 17, 24))):
            x, y = pol(36, a, RIM * open_)
            high, thick = tall * up, min(tall, 15.5)
            for course in range(3):
                left = min(high - course * thick, thick)
                if left > (0 if not course else 6):
                    courses[course].append(slab(x + ((0, 1.6, -1)[course]) * (1 if i % 2 else -1), y + 34 - course * thick, wide * (1, .88, .8)[course], left, 0, i + course, 3))
        return [one for course in courses if course for one in stones(course, 3 if up > .4 else 1)]
    for name, before in (("curtain", True), ("curtain-behind", False)):
        found[name] = [piles(.3, before), piles(.7, before), piles(1.05, before), piles(1.28, before), piles(1.3, before), piles(1.25, before), piles(1, before), piles(.66, before, .88), piles(.36, before, .66), piles(.17, before, .42)]
    found["fingers"] = [portal(.3), portal(.6), portal(.86), portal(1, 9), portal(1, 0, True), portal(1, 0), portal(1, 0), portal(.82, broken=28), portal(.46, broken=58), portal(.1, broken=83)]
    return found


def topples():
    """The great slab as it falls over whoever is struck, in eleven pictures: it comes down behind them, breaks in three on the ground, and its pieces jump, lie and sink."""
    foot, edge = 49, 25
    clods = [(-4, 38, -5, -29, 7, 0, 40), (18, 40, 5, -23, 6.4, 1, -50), (-24, 40, -5, -19, 6, 2, 60), (13, 38, 3, -35, 5, 2, 30)]
    dust = lambda wide, high, seed: [shape("dust", billow(-28, foot, wide, high, seed, -.3), billow(31, foot, wide * .84, high * .8, seed + 1, .3))]
    falls = lambda lean: stones([tilting(edge, foot, 27, 74, lean, 0, 5)])
    struck = tilting(edge, foot, 27, 74, 74, 0, 5)
    breaks = stones([struck]) + [shape("deep", rift(struck, (13.5, -24), (-13.5, -27), 3.4), rift(struck, (13.5, -50), (-13.5, -46), 2.8, (0, -.8, .7, -.6, 0)))] + dust(14, 9, 1)
    def pieces(hop, apart, sunk=0.0):
        them = [(17, 13, 1), (-7, 13.5, 0), (-32, 12, 2)]
        return stones([stone(x + (x + 7) * apart * .1, foot - r - hop * (.6, 1, .8)[i] + sunk * r * 1.9, r, (-6, 5, -9)[i] * apart, kind, 1.06) for i, (x, r, kind) in enumerate(them)], ground=foot if sunk else None)
    return [[shape("dust", billow(38, foot, 12, 14, 0))] + falls(36), falls(54), breaks] \
        + [flown(clods, t, 8.6, foot=foot) + pieces(hop, apart) + dust(wide, high, 2 + i) for i, (t, hop, apart, wide, high) in enumerate(((.8, 0, 0, 18, 15), (1.5, 5.5, .6, 19, 18), (2.2, 7, 1, 20, 18), (2.9, 3, 1.3, 20, 16), (3.6, 0, 1.5, 19, 12)))] \
        + [flown(clods, t, 8.6, sunk=sunk, foot=foot) + pieces(0, 1.5, sunk) + dust(wide, high, i) for i, (t, sunk, wide, high) in enumerate(((4.3, .3, 18, 9), (5, .6, 15, 5), (5.7, .87, 12, 3)))]


# The two halves of the boulder: round outside, broken flat within, each about its own middle, as wide as .6 and as high as 1 to all sides.
HALVES = [[(.34, 1), (-.3, .94), (-.6, .42), (-.56, -.4), (-.18, -.94), (.4, -1)], [(-.36, 1), (-.4, -.94), (.14, -1), (.58, -.5), (.6, .36), (.22, .98)]]


def splits(beside=False):
    """The boulder as it comes down, in nine pictures: it strikes, cracks from top to bottom, and its halves stand beside whoever is struck, as high as their chest, lean to both sides, break once more, lie
    and sink; what it throws up comes down again. `beside`: it struck nobody: it throws up nothing and falls apart at once."""
    foot, r = 48, 27
    clods = [] if beside else [(-24, 30, -3.4, -45, 6.6, 0, 40), (23, 30, 4, -39, 7, 1, -50), (-34, 36, -1.4, -30, 5.4, 2, 60), (35, 36, 1.4, -34, 5, 2, 30)]
    dust = lambda wide, high, seed: [shape("dust", billow(-31, foot, wide, high, seed, -.3), billow(31, foot, wide, high * .85, seed + 1, .3))]
    struck = stone(0, foot - r, r, 4, 0)
    def half(way, lean, apart):
        """One of them, turned outward by `lean` degrees; it always stands on its lowest corner."""
        corners = [(x * r, y * r) for x, y in HALVES[way > 0]]
        return corners, way * (r * .46 + apart), foot - max(y for _, y in placed(corners, 0, 0, way * lean)), way * lean, 6.4
    def parted(t, lean, apart, wide, high, seed, broken=False):
        them = [half(-1, lean, apart), half(1, lean * .9, apart * .94)]
        return flown(clods, t, 10, foot=foot) + stones([stone(1, foot - 12, 12, 7, 2)]) + stones(them) + ([shape("deep", rift(them[0], (-15, 2), (9.4, -3), 3.6), rift(them[1], (-10, -2), (16, 1), 3.2, (0, -.9, .8, -.6, 0)))] if broken else []) + dust(wide, high, seed)
    def lies(t, falls, wide, high, seed, sunk=0.0):
        """Four pieces of it, the two that were above beside the others: `falls`: how far they still are from the ground."""
        them = [(-16, 0, 14, 1, 8), (16, 0, 13.4, 0, -10), (-34, falls, 12, 2, -16 - falls), (34, falls * .8, 12.6, 1, 14 + falls), (1, 0, 11, 2, 7)]
        return stones([stone(x - math.copysign(high_ * .5, x), foot - size * .96 - high_ + sunk * size * 1.9, size, turns, kind, 1.05) for x, high_, size, kind, turns in them], ground=foot if sunk else None) + flown(clods, t, 10, sunk=sunk, foot=foot) + dust(wide, high, seed)
    if beside:
        return [stones([struck]) + [shape("deep", rift(struck, (3, -25.6), (-2, 26), 5, (0, 1.2, -.9, 1.3, 0)))] + dust(20, 11, 0), parted(0, 13, 5, 20, 15, 1), parted(0, 25, 8, 20, 17, 2, True), lies(0, 12, 20, 15, 3), lies(0, 3, 19, 13, 4), lies(0, 0, 18, 10, 5),
                lies(0, 0, 16, 7, 6, .38), lies(0, 0, 13, 4, 7, .76)]
    return [stones([struck]) + [shape("deep", rift(struck, (3, -25.6), (-2, 26), 5, (0, 1.2, -.9, 1.3, 0)))] + dust(20, 11, 0), parted(.7, 5, 3, 20, 15, 1), parted(1.4, 10, 5.5, 20, 19, 2), parted(2.1, 16, 7.5, 20, 19, 3), parted(2.8, 24, 9, 20, 17, 4, True),
            lies(3.5, 13, 20, 15, 5), lies(4.2, 0, 19, 12, 6), lies(4.9, 0, 16, 8, 7, .36), lies(5.6, 0, 13, 4, 8, .74)]


# ---------- what missed ----------
# Each is drawn in the measure of what flew (its middle is the other's), on a larger sheet (`measures`, `…-past`): X 0 is where that was as it was taken over, and the ground lies as far below as it did.
PAST = {"bolt": (2.1, -34, 30), "great": (2, -34, 0), "run": (1.5, -16, 10)}


def lands(bolt):
    """The rock that went past: it falls in a bow, strikes the ground, breaks in three, and they roll a little, lie and sink."""
    ground, r, pictures = 82 - 6, 22, []
    dust = lambda x, wide, high, seed: [shape("dust", billow(x, ground + 1, wide, high, seed, .2))]
    for k in range(4):
        x, y = -24 - 12 * k + k * k, 5 * k + 3.4 * k * k
        pictures.append([shape("dust", path([(x + 8, y - 11), (x + 44 - 5 * k, y - 8 - 7 * k), (x + 47 - 5 * k, y - 3 - 7 * k), (x + 12, y + 10)]))] + stones([stone(x, y, r, -66 - 22 * k, 0)]))
    x = -24 - 12 * 4 + 14
    down = stone(x, ground - r * .9, r, -160, 0)
    pictures.append(stones([down]) + [shape("deep", rift(down, (-20, 3), (21, -2), 3.6))] + dust(x, 30, 13, 1))
    def parts(hop, far, turn, sunk=0.0):
        return stones([stone(x + 17 - far * .1, ground - 12 - hop * .5 + sunk * 24, 12.5, -turn * .5, 1), stone(x - 5 - far * .6, ground - 13.5 - hop + sunk * 27, 14, -30 - turn, 0), stone(x - 22 - far, ground - 10 - hop * .7 + sunk * 20, 10.5, 20 - turn * 1.4, 2)], ground=ground + 1 if sunk else None)
    return [on_sheet(one, *PAST["bolt"]) for one in pictures + [parts(7, 4, 10) + dust(x, 33, 17, 1), parts(11, 9, 22) + dust(x, 35, 18, 2), parts(6, 13, 32) + dust(x, 35, 16, 2), parts(0, 16, 38) + dust(x - 2, 34, 13, 3), parts(0, 17, 40) + dust(x - 2, 32, 9, 3),
                                                         parts(0, 17, 40, .36) + dust(x - 2, 28, 6, 4), parts(0, 17, 40, .74) + dust(x - 2, 24, 3, 4)]]


def topples_past():
    """The great slab that went past: its foot stops behind whoever it missed, and it falls on over it, breaks in three on the ground, and they lie and sink."""
    foot, pictures = 47, []
    dust = lambda x, wide, high, seed: [shape("dust", billow(x, foot, wide, high, seed, .2))]
    for k, (edge, lean) in enumerate(((-11, 17), (-18, 20), (-23, 27), (-26, 38), (-28, 54), (-28, 73))):
        slab_ = tilting(edge, foot, 30, 84, lean, 0, 5.4)
        pictures.append(dust(edge + 38 + 4 * k, max(10, 23 - 2.5 * k), max(7, 24 - 3.6 * k), k) + stones([slab_]) + ([shape("deep", rift(slab_, (15, -27), (-15, -31), 3.4), rift(slab_, (15, -56), (-15, -52), 2.8, (0, -.8, .7, -.6, 0)))] + dust(-68, 34, 10, 1) if k == 5 else []))
    def parts(hop, apart, sunk=0.0):
        them = [(-38, 14, 1), (-62, 14.5, 0), (-85, 12.5, 2)]
        return stones([stone(x + (x + 62) * apart * .05, foot - r - hop * (.5, 1, .8)[i] + sunk * r * 1.9, r, (-6, 5, -9)[i] * apart, kind, 1.06) for i, (x, r, kind) in enumerate(them)], ground=foot if sunk else None)
    clouds = lambda wide, high, seed: dust(-42, wide, high, seed) + dust(-88, wide * .8, high * .8, seed + 1)
    return [on_sheet(one, *PAST["great"]) for one in pictures + [parts(3, .4) + clouds(19, 14, 2), parts(7, .9) + clouds(21, 17, 2), parts(5, 1.2) + clouds(21, 17, 3), parts(0, 1.5) + clouds(20, 15, 3), parts(0, 1.5) + clouds(19, 12, 4),
                                                          parts(0, 1.5, .32) + clouds(17, 8, 4), parts(0, 1.5, .6) + clouds(15, 6, 5), parts(0, 1.5, .87) + clouds(12, 3, 5)]]


def sinks():
    """The slabs that ran past somebody's feet: they go on a little, and back into the ground one after the other."""
    pictures = []
    for k, x in enumerate((0, -9, -16, -21, -24, -26)):
        gone = [max(0, min(1, share)) for share in ((k - .5) / 4.6, (k + .6) / 4.6)]
        pictures.append([shape("dust", billow(33 + x, 45, 17 - k, 14 - 2 * k, k, .4))] + stones([tilting(8 + x, 45 + 34 * gone[0], 24, 52, 40 + 4 * k, 0, 4)], ground=45) + stones([tilting(-19 + x, 45 + 30 * gone[1], 20, 36, 44 + 4 * k, 1, 4)], ground=45))
    return [on_sheet(one, *PAST["run"]) for one in pictures]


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


def portal(up, over=None, lands=False, broken=None):
    """The great gate: two standing stones behind whoever comes, and a third that comes down across them (`over`: how far it still is). The one toward the enemy is the lower: over it one sees the face
    of whoever called, who mostly stands there. (Behind a level stone they were hidden.) When the newcomer is up the third breaks in the middle (`broken`: how steeply its halves hang) and goes down
    with the two, each half against its own. (Left whole it was a bench across the newcomer's hips.)"""
    foot, posts = 47, ((-32, 23, 64), (32, 24, 46))
    sunk = [high * (1 - up) for _, _, high in posts]
    down = (posts[0][2] - posts[1][2]) / 64 * up                    # how steeply the third lies
    slope = [(posts[0][2] - posts[1][2]) / 64] * 2
    shapes = stones([([(-.5 * wide, 0), (-.52 * wide, -high + .5 * wide * -s + 3), (-.44 * wide, -high - .44 * wide * s), (.46 * wide, -high + .46 * wide * s), (.5 * wide, -high + .5 * wide * s + 3), (.48 * wide, 0)], x, foot + low, 0, 4.4)
                     for (x, wide, high), low, s in zip(posts, sunk, slope)], ground=foot if up < 1 else None)
    if over is not None:
        shapes += stones([([(-46, 8), (-47.5, -5), (-43, -9), (10, -9.5), (43, -7), (48, -2), (46, 8)], 0, foot - (posts[0][2] + posts[1][2]) / 2 * up - 8 - over, math.degrees(math.atan(down)) - (5 if over else 0), 4)])
    if broken is not None:
        # (Each hangs from the top of its own stone, its broken end down toward the middle.)
        for (x, _, high), low, way, corners in zip(posts, sunk, (1, -1), ([(-14, 8), (-15.5, -5), (-11, -9), (30, -9), (26, 8)], [(-28, 8), (-31, -8.5), (11, -7), (15, -2), (14, 8)])):
            shapes += stones([(corners, x, foot - high + low - 7 + max(0, broken - 50) * .9, way * broken, 4)], ground=foot)
    if lands:
        shapes.append(shape("dust", billow(-40, foot - 64, 9, 6, 1, -.4), billow(40, foot - 42, 9, 6, 2, .4)))
    return shapes


EARTH = Element(
    "earth", HARM, HELP, lean="#5c4128", hole="#1d130a", glints=("#efd49c", "#7d5730"),
    light=("#3a220b", "#c08f4a", .74), help_light=("#80603a", "#ccb68c", .5),
    tooth=tooth, bit=bit, wheel=wheel, own=own, grain=("particle.shard", 1), heavy=True,
    called={"bolt": "rock", "great": "slab", "breaks": "chips", "low": "pieces", "high": "topples", "run": "slabs", "surge": "breaks-out", "falls": "boulder", "fallen": "boulder-breaks", "bolt-past": "rock-lands", "great-past": "slab-topples-past", "run-past": "slabs-sink", "tongues": "heaved",
            "out": "left", "candles": "stones", "strong-help": "wall", "curtain": "piles", "fingers": "portal"},
    measures={"seal": {"ink": False}, "low": {"every": .04}, "fingers": {"every": .0615}, "gate": {"every": .06}, "curtain": {"every": .0525}, "bolt": {"size": .8, "grown": 2.2, "held": -24, "begins": -.31, "falls": -2.2}, "great": {"size": 1.0, "grown": 3.0, "held": 4, "begins": -.15, "slows": 2.3, "stands": 47},
              "falls-down": {"size": 2.05, "held": -18}, "breaks-many": {"by": .9}, "high": {"by": 1.08, "foot": 49, "every": .0446}, "surge": {"foot": 46, "every": .0467}, "fallen": {"foot": 48, "by": 1.2, "every": .05}, "tongues": {"foot": 47, "every": .0585},
              "tongues-many": {"foot": 47}, "tongues-beside": None, "out": {"moves": [0, 0, 0], "lowest": 48, "every": .05}, "out-beside": {"at": 0, "by": 2.4}, "dust": None, **{f"{name}-past": {"sheet": sheet[0], "off": sheet[1:]} for name, sheet in PAST.items()},
              "candles": {"ink": True}, "breaks": {"every": .04}, "strong-help": {"every": .074, "by": 1.1, "place": (0, 0, -.35), "foot": 46}})
