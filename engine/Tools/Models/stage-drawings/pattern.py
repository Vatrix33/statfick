"""The pattern of all spells' looks (GM7 steps D1 and D2; Docs/Game/Magic.md): what every element shares with Fire, whose looks the user approved. The pen, the drawings that each
element makes of its own tooth and bit, and all the moments: when what is seen, where and how large. An element is a table (`Element`) with its nine own drawings: fire.py, basic.py.
How to draw another: README.md beside this. `spells.py` writes and checks them all.
"""
import math, random, re
from dataclasses import dataclass, field
from typing import Callable

from draw import circle, number, path, ring, shape, star

# ---------- the pen ----------


def pol(far, angle, squeeze=1.0):
    return math.cos(math.radians(angle)) * far, math.sin(math.radians(angle)) * far * squeeze


def curve(a, b, c, steps=6):
    """From a to c, drawn toward b; without c."""
    return [tuple((1 - t) ** 2 * a[j] + 2 * t * (1 - t) * b[j] + t * t * c[j] for j in (0, 1)) for t in (k / steps for k in range(steps))]


def thickness(them):
    """How thick outlines are on the average, by their corners: twice what they cover by what goes round them."""
    sides = [side for corners in them for side in zip(corners, corners[1:] + corners[:1])]
    area = sum(abs(sum(ax * by - bx * ay for (ax, ay), (bx, by) in zip(corners, corners[1:] + corners[:1]))) / 2 for corners in them)
    return 2 * area / sum(math.dist(a, b) for a, b in sides)


def ribbon(line, width):
    """As draw.band, its corners."""
    left, right, count = [], [], len(line) - 1
    for i, (x, y) in enumerate(line):
        (ax, ay), (bx, by) = line[max(i - 1, 0)], line[min(i + 1, count)]
        long = math.hypot(bx - ax, by - ay) or 1
        half = width(i / count) / 2
        left.append((x - (by - ay) / long * half, y + (bx - ax) / long * half))
        right.append((x + (by - ay) / long * half, y - (bx - ax) / long * half))
    return left + right[-2:0:-1]


RIM = .2756                                                                # how flat the stage's camera sees a circle on the ground


# ---------- what an element is ----------


@dataclass
class Element:
    name: str
    # Its colours, `deep`, `main` and `light`: for harm (and a call), and for help, which is paler and softer.
    harm: dict
    help: dict
    lean: str                       # what whoever is struck by it leans toward: dark against it
    hole: str                       # the depth of its gate
    glints: tuple                   # its sparks' colour, first and last; none: it throws none
    # What sky and ground turn to while a strong spell lasts (GM7-56): the colour above and on the ground, the sky's where it meets the ground, how far. For harm, and for help.
    light: tuple
    help_light: tuple
    # Its own drawings by their part in the pattern (`OWN`), and any of the shared ones that it draws anew.
    own: Callable
    # tooth(x, y, long, wide, angle=0, curl=0): what stands on each of its rings, its foot at x, y, upward (turned by `angle`, clockwise). (None of the three: it draws all of the pattern itself.)
    tooth: Callable = None
    # bit(x, y, r): its small light, about x, y.
    bit: Callable = None
    # wheel(count, inner, outer, curl, turn, uneven=.8, middle=(0, 0), squeeze=1): a round of its teeth in one outline.
    wheel: Callable = None
    # What the parts are called in its files, where not as in the pattern.
    called: dict = field(default_factory=dict)
    # What differs from Fire's sizes, times and places, by the part (`Moments.part`).
    measures: dict = field(default_factory=dict)
    grain: tuple = ("particle.shard", .55)                                 # its sparks' shape
    ink: bool = True                                                       # whether an ink line goes round what is drawn of it (Wind is lines itself: each has its own dark beside it)
    heavy: bool = False                                                    # whether what it throws is stone: it falls, lies and sinks, and never shrinks, hangs or is gone as it stands (spells.py --check)
    spent: dict = None                                                     # the colours of what is left as it misses; none: its harm's
    ways: Callable = None                                                  # other ways, for a question the samples ask


# What each brings of its own: what flies weak and strong, and how the strong one breaks; what runs along the ground; what is seen on whoever is struck, weak and strong; what stands up
# from the ground at each of all; what stands round a gate, before and behind whoever comes; the strong help. (`falls` and `fallen`, where what falls on all isn't what flies at one, and
# strikes in another way.)
OWN = ("bolt", "great", "breaks", "run", "low", "high", "surge", "curtain", "curtain-behind", "strong-help")


def drawings(e):
    """An element's drawings by their part in the pattern: what it makes of its tooth and its bit, as all do, and its own."""
    if e.tooth is None:
        return e.own()
    tooth, bit, wheel, found = e.tooth, e.bit, e.wheel, {}

    # ---------- the caster ----------
    # The sign on the ground (it lies): a ring with teeth that opens, turns and goes out.
    def seal(r, teeth, turn, thick=9.0, core=True):
        shapes = [shape("deep", *[tooth(*pol(r - 3, a), teeth, min(13, teeth * 1.3), a + 90, .4) for a in (turn + 30 * i for i in range(12))])] if teeth else []
        shapes.append(shape("deep", *ring(r, thick)))
        if core:
            shapes.append(shape("light", *ring(r - thick * .3, thick * .42)))
        return shapes
    found["seal"] = [seal(16, 0, 0), seal(30, 6, 0), seal(36, 13, 8), seal(36, 14, 16), seal(36, 14, 24), seal(36, 14, 32), seal(37, 12, 40), seal(39, 8, 48, 6), seal(41.5, 0, 0, 6.5, False)]
    # Teeth that stand on that ring, those before the caster and those behind: two drawings of one round.
    def rim(tall, wide, step, before, count=7):
        shapes = []
        for name, k in (("deep", 1), ("main", .62)):
            teeth = []
            for i in range(count):
                a = (180 if not before else 0) + 180 * (i + .5) / count
                x, y = pol(38, a, RIM)
                teeth.append(tooth(x, y + 1, tall * k * (1 if (i + step) % 2 else .72), wide * (.7 if name == "main" else 1), 0, .22 if (i + step) % 2 else -.22))
            shapes.append(shape(name, *teeth))
        return shapes
    for name, before in (("rim", True), ("rim-behind", False)):
        found[name] = [rim(7, 6, 0, before), rim(16, 9, 1, before), rim(20, 10, 0, before), rim(20, 10, 1, before), rim(20, 10, 0, before), rim(13, 8, 1, before), rim(6, 5, 0, before)]
    # What gathers before the hand: teeth drawn in from all sides to a ball that grows.
    # (As small as it begins it is one bead of one colour: three wheels within each other were a knot of ink.)
    def gather(far, r, turn, long=17):
        shapes = [shape("main", *[tooth(*pol(far, a), long, 9, a + 90 + 62, .3) for a in (turn + 72 * i for i in range(5))])] if far else []
        if 0 < r < 12:
            shapes.append(shape("light", circle(0, 0, r)))
        elif r:
            shapes += [shape("deep", wheel(8, r * .72, r * 1.35, .35, turn)), shape("main", wheel(8, r * .5, r * .92, .35, turn + 20)), shape("light", circle(0, 0, r * .42))]
        return shapes
    found["gather"] = [gather(34, 0, 0), gather(28, 9, 36), gather(22, 15, 72), gather(0, 20, 100), gather(0, 25, 130), gather(0, 22, 160)]

    # ---------- what it does ----------
    # Where what flew bursts, before the body: gone in three pictures.
    found["flash"] = [[shape("main", wheel(7, 18, 34, .4, 0, .75)), shape("light", wheel(7, 11, 21, .4, 12, .8))],
                      [shape("deep", *[tooth(*pol(22, a), 24, 13, a + 90 + 20, .3) for a in (12, 84, 156, 228, 300)]), shape("light", star(random.Random(2), 7, 17, 9, .1))],
                      [shape("main", *[tooth(*pol(36, a), 12, 8, a + 90 + 20, .3) for a in (20, 92, 164, 236, 308)])]]
    # A ring that runs outward over the ground (it lies).
    found["ring"] = [seal(18, 10, 0, 11), seal(28, 13, 6, 10), seal(37, 12, 12, 7), seal(43, 6, 18, 6.5, False)]
    # What stands up before the legs: three broad teeth, as it is small there.
    def tongues(tall, spread, foot=46, main=True, step=0):
        them = [(-21, .7, -20, -.16), (21, .74, 20, .16), (0, 1, 0, .1 if step else -.1)]
        teeth = lambda k, w: [tooth(x * spread, foot, tall * high * k, w, lean, bend) for x, high, lean, bend in them]
        return [shape("deep", *teeth(1, 27 if main else 19))] + ([shape("main", *teeth(.62, 14))] if main else [])
    found["tongues"] = [tongues(40, .8, main=False), tongues(74, .95), tongues(80, .92, step=1), tongues(62, 1, 30), tongues(34, 1.1, 6, False)]
    # What missed goes out: bits that part and sink, each picture fewer and smaller.
    def out(share, count, r):
        them = [(math.cos(a) * 34 * share, math.sin(a) * 20 * share + 7 * share * share - 2, r * (1 if i % 2 else .74)) for i, a in enumerate(math.tau * (i + .25) / count + share for i in range(count))]
        return [shape("deep", *[bit(x, y, k * 1.4) for x, y, k in them]), shape("light", *[bit(x, y, k * .8) for x, y, k in them])]
    found["out"] = [out(.3, 3, 9), out(.62, 5, 8), out(.84, 5, 7), out(.98, 4, 5.4), out(1.08, 3, 4)]

    # ---------- help ----------
    # Small lights that are lit in a round about the feet, one after another, then let go: those before and those behind.
    def candles(lit, r, before, up=0.0):
        found = []
        for i in range(10):
            # (Lit in turn from the middle outward, one before and one behind.)
            a = (90, 270, 126, 306, 54, 234, 162, 342, 18, 198)[i]
            x, y = pol(37, a, RIM)
            if i < lit and (y > 0) == before:
                found.append((x, y - 3 - up * (1 if i % 2 else 1.35), r * (1 if i % 2 else .86)))
        return lamps(found) if found else []
    def lamps(them):
        return [shape("deep", *[bit(x, y, r * 1.32) for x, y, r in them]), shape("main", *[bit(x, y, r) for x, y, r in them]), shape("light", *[bit(x, y + r * .25, r * .5) for x, y, r in them])]
    for name, before in (("candles", True), ("candles-behind", False)):
        found[name] = [candles(3, 4, before), candles(6, 5, before), candles(10, 5.6, before), candles(10, 6, before), candles(10, 6, before, 5), candles(10, 5.4, before, 11), candles(10, 4.4, before, 17), candles(10, 3, before, 22)]
    # Small lights that rise past the body.
    def rising(step):
        found = []
        for x, begins, r in ((-38, 0, 5), (33, 22, 5.4), (-31, 46, 4.6), (41, 62, 4.8)):
            y = 44 - (begins + step * 13)
            if y > -40:
                found.append((x + math.sin((step + begins) * .9) * 3, y, r * min(1, .5 + (46 - y) / 50) * (1 if y > -26 else .6)))
        return [shape("deep", *[bit(*one[:2], one[2] * 1.4) for one in found]), shape("light", *[bit(*one) for one in found])] if found else []
    found["lights"] = [rising(step) for step in range(7)]
    # What gathers before the hand: one light, upright and still, in a halo.
    def lantern(r, halo, gone=False):
        shapes = [shape("main", *ring(halo, 4.4))] if halo else []
        return shapes if gone else shapes + [shape("deep", bit(0, 8, r * 1.3)), shape("main", bit(0, 8, r)), shape("light", bit(0, 8 + r * .25, r * .55))]
    found["lantern"] = [lantern(16, 24), lantern(18, 34), lantern(18, 37), lantern(18, 36), lantern(0, 44, True)]
    # The small light it begins as, before the breast; and as the hand takes it up, as large as it was.
    found["wick"] = [lantern(6, 0), lantern(9, 0), lantern(11.5, 0)]
    found["wick-lit"] = [lantern(11.5, 0)]

    # ---------- a call ----------
    # A gate in the ground (it lies): a ring of teeth round a dark hole that opens, stays and closes.
    def gate(r, turn, hole=.78):
        return [shape("deep", wheel(14, r * .9, r * 1.24, .35, turn, .86)), shape("light", circle(0, 0, r * .9, steps=28)), shape("hole", circle(0, 0, r * hole, steps=28))]
    found["gate"] = [gate(12, 0), gate(28, 6), gate(37, 12), gate(38, 18), gate(38, 24), gate(38, 30), gate(38, 36), gate(27, 42), gate(12, 48)]
    # The great gate: five tall teeth behind whoever comes, that close over it like fingers.
    def fingers(tall, step, thin=1.0, up=0.0, main=True):
        them = [(-36, .8, 17, .2), (-20, .93, 9, .12), (0, 1, 0, .06 if step % 2 else -.06), (20, .93, -9, -.12), (36, .8, -17, -.2)]
        teeth = lambda k, w: [tooth(x, 47 - up * (1 if i % 2 else .8), tall * high * k * (1 if (i + step) % 2 else .9), w * thin, lean - (10 if x < 0 else -10 if x > 0 else 0), bend)
                              for i, (x, high, lean, bend) in enumerate(them)]
        return [shape("deep", *teeth(1, 24))] + ([shape("main", *teeth(.62, 13))] if main else [])
    found["fingers"] = [fingers(30, 0, .6, main=False), fingers(66, 1), fingers(93, 0), fingers(93, 1), fingers(93, 0, .95), fingers(66, 1, .7, 24), fingers(32, 0, .5, 52, False)]
    # What turns before the hand: a hoop with teeth.
    def hoop(r, across, turn):
        # (A ring seen from aslant: its two halves.)
        halves = [path([(x * across, y) for x, y in part]) for part in ([pol(r, a) for a in range(s, s + 181, 15)] + [pol(r - 8, a) for a in range(s + 180, s - 1, -15)] for s in (0, 180))]
        inner = [path([(x * across, y) for x, y in part]) for part in ([pol(r - 2.6, a) for a in range(s, s + 181, 15)] + [pol(r - 5.4, a) for a in range(s + 180, s - 1, -15)] for s in (0, 180))]
        return [shape("deep", *[tooth(px * across, py, 15, 10, a + 90, .45) for a, (px, py) in ((a, pol(r - 4, a)) for a in (turn + 45 * i for i in range(8)))]), shape("deep", *halves), shape("light", *inner)]
    found["hoop"] = [hoop(20, 1, 0), hoop(28, .86, 15), hoop(30, .6, 30), hoop(30, .86, 45), hoop(30, 1, 60)]
    return found | e.own()


def called(e, part):
    """The drawing's file name for a part of the pattern: the element's own word for it, with `-behind` or `-before` kept."""
    whole, behind = (part[:-7], part[-7:]) if part.endswith(("-behind", "-before")) else (part, "")
    return f"{e.name}-{e.called.get(whole, whole)}{behind}"


def on_sheet(shapes, by, x, y):
    """Shapes as they lie on a sheet `by` times as large whose middle is at x, y: for what missed, which is drawn in the measure of what flew and goes farther than its square (`…-past`)."""
    moved = lambda outline: re.sub(r"(-?[\d.]+) (-?[\d.]+)", lambda pair: f"{number((float(pair[1]) - x) / by)} {number((float(pair[2]) - y) / by)}", outline)
    return [one | {"outline": moved(one["outline"])} for one in shapes]


# ---------- moments ----------
# Places are metres of an average man from the feet: X toward whoever did it (the caster's own: the way it looks), Y up, Z toward the viewer.

HAND, HIGH = (.72, 1.22), 1.2          # where the fist is while it gathers; how high what is cast flies (StageEffects.Aim)
THROWN = .4                            # when the clip `cast` lets go
RAISED = .21, .27                      # when the clip `skill` raises the hand; it lets go at 0.28 s
DOWN, UP = math.sin(math.radians(16)), math.cos(math.radians(16))          # how the stage's camera looks down (BattleView.Elevation)

# Where what will miss is aimed, metres from whoever it misses over the ground (Z: behind, away from the viewer): the cast knows it before anything flies. A flight passes behind the
# neck, a run behind the feet, a fall comes down between the ranks. (`takes`: how long each was on its way in the films, so that it goes on as large as it came.)
BESIDE = {"flies": 1.2, "runs": .9, "falls": (.6, .43, -1.56), "takes": {"bolt": .257, "great": .322, "run": .2}}
PASSES = .04                           # how long what flew is still seen as it misses, before a drawing of its own takes it over (`…-past`)

# Until when a strong spell's light stays, seconds after each of its moments began; after that it goes, while the next moment's comes. The caster's is still there as the longest flight
# ends; an arrival's, until that of a next spell right behind it begins to come. So one spell is one light, and the second one goes on in it.
STAYS = {"cast-offensive": .87, "cast-offensive-many": .87, "cast-support": .4, "cast-summon": .4, "impact-offensive": .35, "impact-offensive-many": .35, "miss-offensive": .35, "miss-offensive-many": .35,
         "impact-support": .45, "impact-summon": .77}


def drawn(drawing, colours, at=0.0, every=.06, size=1.0, place=(0, 0, 0), **more):
    return {"$type": "battle.stage-part.drawn", "at": at, "drawing": drawing, "every": every, "size": size, "place": list(place), "colours": colours, **{k: v for k, v in more.items() if v is not None}}


def stood(size, z, foot=47):
    """How high (Y) a drawing is placed whose lowest point is `foot` below its middle, so that it stands on the ground as far behind the feet (Z below 0) as it is. (Z moves it along
    the view, not over the ground: 0.29 m of its foot for each metre lay under the ground, cut off in a straight line.) What is before the feet stands as if at them."""
    return round(foot / 100 * size + max(0, -z) * DOWN / UP + .02, 3)


def tint(colour, share, lasts, at=0.0, eases=.35):
    return {"$type": "battle.stage-part.tint", "at": at, "lasts": lasts, "colour": colour, "share": share, "eases": eases}


def shake(far, lasts, at=0.0):
    return {"$type": "battle.stage-part.shake", "at": at, "lasts": lasts, "far": far}


def light(colours, stays, at=0.0, comes=.2, goes=.5):
    """Sky and ground in an element's colours: until `stays` seconds after the moment began, and `goes` longer."""
    above, horizon, share = colours
    return {"$type": "battle.stage-part.light", "at": at, "lasts": round(stays - at + goes, 3), "colour": above, "horizon": horizon, "share": share, "comes": comes, "goes": goes}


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
    # (The parts are of version 2 since there is a light among them.)
    lit = any(part["$type"].endswith(".light") for part in parts)
    return {"$types": {kind: 2 if lit and kind == "battle.stage-part" else 1 for kind in sorted(kinds)}, "parts": parts, "repeats": 0, "stillAt": still, "stillFor": seen}


def moments(e, pictures):
    """The 24 entries of an element whose drawings are `pictures`, by their names."""
    inked = {} if e.ink else {"ink": False}
    colours_of = {name: {one["colour"] for picture in them for one in picture} for name, them in pictures.items()}
    found = {}

    def part(name, at=0.0, every=.06, size=1.0, place=(0, 0, 0), foot=None, warm=False, measured=None, **more):
        """A drawing of the element in the colours that it has (`warm`: help's). `foot`: it stands on the ground, its lowest point so far below its middle. What the element's `measures`
        say of the part, or of `measured` instead (one moment's: `high` and `high-many`), goes before: `by` makes it so much larger, everything else replaces what is here."""
        own = e.measures.get(measured or name, e.measures.get(name, {}))
        every, place, foot, size = own.get("every", every), own.get("place", place), own.get("foot", foot), round(size * own["by"], 3) if "by" in own else size
        more |= {key: value for key, value in own.items() if key in ("rounds", "grows", "angle", "ink", "moves")}
        if foot is not None:
            place = (place[0], stood(size, place[2], foot), place[2])
        more, table = inked | {key: value for key, value in more.items() if value is not None}, (e.help if warm else e.harm) | {"hole": e.hole} | (e.spent or {})
        return drawn(called(e, name), {colour: table[colour] for colour in table if colour in colours_of[name]}, at, every, size, place, **more)

    def round_(name, at, every, size, z=.75, behind=.3, up=.03, **more):
        """A round of what stands on the ground: those before the body, and those behind it. (These no farther behind than the body needs: the ground would cut them off. `joined` in an element's table: its lines run
        from the one half into the other, so both are as high.)"""
        higher = round(up + behind * DOWN / UP, 3)
        return [part(name, at, every, size, (0, higher if e.measures.get(name, {}).get("joined") else up, z), **more), part(name + "-behind", at, every, size, (0, higher, -behind), measured=name, **more)]

    def before(name, one, z, otherwise=()):
        """What of the drawing `name`, shown as `one`, passes before the body: as large and in the same place, only nearer, so that its lines go on where the others end. An element that has no such
        drawing (`name` with `-before`) has what it has instead."""
        return [one | {"drawing": called(e, name + "-before"), "place": [*one["place"][:2], z], "colours": {colour: one["colours"][colour] for colour in one["colours"] if colour in colours_of[name + "-before"]}}] \
            if name + "-before" in pictures else list(otherwise)

    def headed(name, every, rounds, size, grown, held, begins, slows, z):
        """What flies: it grows from `size` to `grown` over all its pictures while the point `held` of the drawing (its X: its tip, its core) stays at one place of the way (X `begins`; it falls
        back by `slows` a second), so that it begins at the hand and ends at the chest, whatever its size. With `stands` it comes along the ground: that is how far its foot is below its middle."""
        own = {"every": every, "rounds": rounds, "size": size, "grown": grown, "held": held, "begins": begins, "slows": slows, "z": z} | e.measures.get(name, {})
        every, rounds, size, grown, held, begins, slows, z = (own[key] for key in ("every", "rounds", "size", "grown", "held", "begins", "slows", "z"))
        lasts, stands = every * rounds * len(pictures[name]), own.get("stands")
        high, rises = (HIGH, 0) if stands is None else (stood(size, 0, stands), round(stands / 100 * (grown - size) / lasts, 3))
        return drawn(called(e, name), {colour: e.harm[colour] for colour in e.harm if colour in colours_of[name]}, 0, every, size, (round(begins - held / 100 * size, 3), high, z),
                     rounds=rounds, grows=round(grown / size, 3), moves=[round(slows - held / 100 * (grown - size) / lasts, 3), rises, 0], **inked)

    def glints(place, **more):
        return sparks(*e.glints, place, shape_=e.grain, **more) if e.glints else None

    def moment(name, parts, still, seen=.7):
        """An entry by its name without the element's. A strong one has the element's light."""
        (what, kind, *form), parts = name.split("-"), [one for one in parts if one]
        key = "-".join([what, kind] + [one for one in form if one == "many"])
        if "high" in form and key in STAYS:
            parts = parts + [light(e.help_light if kind == "support" else e.light, STAYS[key], *((.05, .3) if what == "cast" else (0, .2)))]
        found["-".join([what, e.name, kind, *form])] = effect(parts, still, seen)

    # ---------- the caster ----------
    def sign(size, every=.075, at=0.0, warm=False):
        return part("seal", at, every, size, (0, .03, 0), warm=warm, lies=True)
    def standing(size, at=.1):
        return round_("rim", at, .07, size, 1.1)
    def ball(size, at=.07, every=.055):
        return part("gather", at, every, size, (HAND[0], HAND[1], .55), moves=[.3, 0, 0])
    embers = lambda: glints((0, .1, .3), rate=26, lasts=.45, at=.08, wide=50, speed=(1.6, 3), falls=.6)
    moment("cast-offensive", [sign(2.1), ball(.85)], .3)
    # (What was gathered goes where the spell then comes from. Thrown to the ground, whence it runs: weak at all, and a great one that stands on the ground.)
    drops = .07
    def thrown_down(by=1):
        return [part("thrown" if "thrown" in pictures else "bolt", THROWN, drops / 4, .8 * by, (1.0, 1.0, .55), measured="bolt-thrown", moves=[.3 / drops, -.85 / drops, 0], angle=109),
                part("ring", THROWN + drops, .06, .95 * by, (1.35, .03, 0), lies=True, ink=False)]
    moment("cast-offensive-high", [sign(2.9), *standing(2.9), ball(1.35), *(thrown_down(1.4) if "stands" in e.measures.get("great", {}) else []), embers(), tint(e.harm["main"], .3, .5, .05)], .3)
    moment("cast-offensive-many", [sign(2.1), ball(.85), *thrown_down()], .3)
    # (Strong at all: thrown up out of the picture, and down it comes.)
    falling = "falls" if "falls" in pictures else "great"
    moment("cast-offensive-many-high", [
        sign(2.9), *standing(2.9), ball(1.35), part(falling, THROWN, .05, 1.25, (1.0, 1.5, .55), moves=[3, 21, 0], angle=-98), embers(), tint(e.harm["main"], .3, .5, .05)], .3)
    # (For a help or a call: a small light is lit before the breast, goes up with the hand, and opens over it.)
    def lit(warm, size):
        far = RAISED[1] - RAISED[0]
        return [part("wick", .03, (RAISED[0] - .03) / 3, size, (.42, 1.3, .5), warm=warm),
                part("wick-lit", RAISED[0], far, size, (.34, 1.62, .5), warm=warm, moves=[round(-.46 / far, 3), round(.6 / far, 3), 0], grows=1.25)]
    def lamp(size):
        return [*lit(True, size * 1.1), part("lantern", RAISED[1], .055, size, (-.12, 2.3, .3), warm=True)]
    def lights(size, at):
        return part("lights", at, .08, size, (0, .95, .7), warm=True, ink=False)
    moment("cast-support", [sign(2.1, warm=True), *lamp(.9)], .3)
    moment("cast-support-high", [sign(2.9, warm=True), *lamp(1.35), lights(1.9, .08), tint(e.help["light"], .35, .55)], .3)
    def turning(size):
        return [*lit(False, .95 * size), part("hoop", RAISED[1], .055, size, (-.12, 2.3, .3))]
    moment("cast-summon", [sign(2.1), *turning(1.0)], .3)
    moment("cast-summon-high", [sign(2.9), *standing(2.9), *turning(1.5), tint(e.harm["main"], .3, .5, .05)], .3)

    # ---------- at one enemy ----------
    # (A bolt is held by its tip, the great one by its core.)
    moment("flies-offensive", [headed("bolt", .045, 3, .62, 1.9, -48, -.36, 0, .7), glints((.2, HIGH, .5), rate=45, lasts=.36, speed=(.2, .8), wide=180)], .1, .15)
    moment("flies-offensive-high", [headed("great", .05, 3, 1.25, 2.75, -17, -.3, 1.4, .7), glints((.3, HIGH, .4), rate=70, lasts=.5, speed=(.4, 1.4), size=(.08, .15))], .1, .15)
    moment("impact-offensive", [
        part("low", 0, .06, 2.1, (-.5, 1.16, -.4)),
        part("flash", 0, .045, .95, (.2, 1.1, .65)),
        tint(e.lean, .7, .34, eases=.25), glints((.1, 1.1, .4), burst=9, axis=(-1, .3, 0), wide=60, speed=(1.8, 3.4), falls=-3)], .14)
    # (What stands up begins with the hit, as high as the chest: the great one mustn't shrink away first.)
    stands = part("high", 0, .07, 2.9, (0, 0, -.4), 50)
    moment("impact-offensive-high", [
        part("ring", 0, .075, 3.4, (0, .03, 0), measured="ring-high", lies=True),
        stands,
        *before("high", stands, .6, [part("tongues", .045, .07, 1.15, (0, 0, .6), 46)]),
        *([part("breaks", 0, .045, 1.95, (.12, 1.2, .8))] if e.measures.get("breaks", {}) is not None else []),
        tint(e.lean, .75, .45, eases=.25), shake(6, .22), glints((0, .6, .5), burst=20, wide=60, speed=(2.5, 5), size=(.08, .15), life=(.35, .65), falls=-4)], .17)

    # ---------- at all ----------
    moment("flies-offensive-many", [part("run", 0, .05, 1.1, (0, .5, .5), rounds=4), glints((.3, .3, .5), rate=30, lasts=.4, speed=(.6, 1.6), wide=50)], .1, .15)
    moment("impact-offensive-many", [
        part("surge", 0, .07, 1.75, (0, 0, -.4), 46),
        part("streaks" if "streaks" in pictures else "tongues", 0, .07, .85, (0, 0, .6), 46, measured="tongues-many" if "streaks" not in pictures else None),
        tint(e.lean, .65, .34, eases=.25), glints((0, .5, .5), burst=6, wide=45, speed=(2, 3.6), falls=-3)], .1)
    # (Steeply, so that it doesn't cross the caster, who stands near in a small fight; its core comes to the chest.)
    falls, own = .34, e.measures.get(falling + "-down", {})
    big, core, far, high = own.get("size", 1.3), own.get("held", -17), 1.5, 4.4
    lean = math.atan2(high, far)
    ends = (.1 - core / 100 * big * math.cos(lean), 1.15 - core / 100 * big * math.sin(lean))
    down = drawn(called(e, falling), {colour: e.harm[colour] for colour in e.harm if colour in colours_of[falling]}, 0, falls / 4, big, (round(ends[0] + far, 3), round(ends[1] + high, 3), .6),
                 moves=[round(-far / falls, 3), round(-high / falls, 3), 0], angle=round(math.degrees(lean), 1), **inked)
    moment("falls-offensive-many-high", [down], .2, .15)
    fallen = "fallen" if "fallen" in pictures else "high"
    stands = part(fallen, 0, .065, 1.8, (0, 0, -.4), 50, measured="fallen")
    moment("impact-offensive-many-high", [
        part("ring", 0, .07, 2.3, (0, .03, 0), lies=True),
        stands,
        *before(fallen, stands, .6, [part("tongues", .045, .065, .9, (0, 0, .6), 46, measured="tongues-many")]),
        *([part("breaks", 0, .045, 1.2, (.1, 1.15, .8), measured="breaks-many")] if e.measures.get("breaks-many", {}) is not None else []),
        tint(e.lean, .7, .4, eases=.25), shake(3, .18), glints((0, .6, .5), burst=9, wide=60, speed=(2.5, 4.5), size=(.08, .13), falls=-4)], .2)

    # ---------- nothing hit ----------
    # What will miss is aimed beside its target from the first (BESIDE), so it comes here behind it, and goes on.
    def out(at, size, x, y, z, moves=(-.4, .5, 0), measured=None):
        return part("out", at, .08, size, (x, y, z), measured=measured, moves=list(moves))
    dust = lambda: drawn("dust", {"dust": "#dcc391"}, .08, .08, 1.15, (-.42, .46, .25))
    def goes_on(name, of, behind, every, moves, shrinks):
        """What flew, from where it was as it came (its aim `behind` its target) on: as large, in the same place."""
        flew, takes = found[of]["parts"][0], BESIDE["takes"][name]
        share = takes / (flew["every"] * flew["rounds"] * len(pictures[name]))
        size = flew["size"] * (1 + (flew.get("grows", 1) - 1) * share)
        place, came = flew["place"], [a * takes for a in flew.get("moves", (0, 0, 0))]
        z = (place[2] * UP - behind) / UP
        return drawn(flew["drawing"], flew["colours"], 0, every, round(size, 3), (round(.3 + place[0] + came[0], 3), round(place[1] + came[1] + (place[2] - z) * DOWN, 3), round(z, 3)), moves=list(moves), grows=shrinks, **inked)
    def past(name, flew):
        """What missed in a drawing of its own (`name` with `-past`), if the element has one: all of its way on is in the pictures, and how it ends. What flew goes on for a moment (PASSES), as large as it
        came, and this takes it over there. Its sheet is `sheet` times as large as the other's and lies `off` from its middle, both in the other's measure."""
        if name + "-past" not in pictures:
            return []
        own = e.measures[name + "-past"]
        flew |= {"every": PASSES / len(pictures[name]), "grows": 1.0}
        at, far = [flew["place"][i] + flew["moves"][i] * PASSES for i in (0, 1)], [k / 100 * flew["size"] for k in own["off"]]
        return [part(name + "-past", PASSES, .04, round(flew["size"] * own["sheet"], 3), (round(at[0] + far[0], 3), round(at[1] - far[1], 3), flew["place"][2]))]
    smoke = e.measures.get("dust", {}) is not None                        # (None: what it throws raises its own as it lands, or none.)
    lowest = e.measures.get("out", {}).get("lowest", 34)          # (how far below its middle what is left of a miss comes to lie)
    for high, name in (("", "bolt"), ("-high", "great")):
        # (`on`: how fast it goes on, and how far from its middle what is left of it is seen: a long one's head is gone farther by then.)
        # (`falls`: how fast it falls the while.)
        own, every = e.measures.get(name, {}), .05 if high else .04
        speed, ends = own.get("on", (-6 if high else -7.5, -1.45))
        flew = goes_on(name, f"flies-{e.name}-offensive{high}", BESIDE["flies"], every, (speed, own.get("falls", 0), 0), .4)
        if after := past(name, flew):
            moment("miss-offensive" + high, [flew, *after, *([dust()] if smoke else [])], .07, .6)
            continue
        x, y, z = flew["place"]
        moment("miss-offensive" + high, [flew, out(.18 if high else .15, 1.25 if high else .9, round(x + ends, 3), y, z, measured="out-thrown"), *([dust()] if smoke else [])], .07, .6)
    # (What is left of it stays low, on the ground well behind the heels: close behind a crouching body it seemed to come out of it.)
    flew = goes_on("run", f"flies-{e.name}-offensive-many", BESIDE["runs"], .05, (-2.8, 0 if "run-past" in pictures else -1.1, 0), .35)
    moment("miss-offensive-many", [flew, *(past("run", flew) or [out(.17, .72, -.6, stood(.72, -.4, lowest), -.4, (0, .1, 0))])], .07, .6)
    # (What fell goes out on the ground beside, small, before whoever stands farther off.)
    x, y, z = BESIDE["falls"]
    # (None where an element has none there: `tongues-beside`.)
    beside = [part("tongues", 0, .06, .7, (x, 0, z), measured="tongues-beside")] if e.measures.get("tongues-beside", {}) is not None else []
    for one in beside:
        one["place"][1] = y + stood(one["size"], 0, e.measures.get("tongues-beside", {}).get("foot") or e.measures.get("tongues", {}).get("foot", 46))
    own = e.measures.get("out-beside", {})
    size = round(.85 * own.get("by", 1), 3)
    left = out(own.get("at", .18), size, x + .1, y + (stood(size, 0, lowest) if lowest > 34 else .5), z, (0, .5, 0))
    moment("miss-offensive-many-high", [part("ring", 0, .06, 1.2, (x, .03 + y, z), measured="ring-beside", lies=True), *beside, left], .1, .6)

    # ---------- help ----------
    def candles(size, at=0.0):
        return round_("candles", at, .085, size, .8, .25, .05, warm=True, ink=False)
    moment("impact-support", [*candles(1.7), lights(1.8, .1), tint(e.help["light"], .55, .62, eases=.45)], .3)
    # (No wider than leaves whoever stands beside to be seen: the same at one and at all.)
    # (An element whose great ones come up from the ground has no small ones then: `candles-high` is None.)
    small, great = candles(1.8) if e.measures.get("candles-high", {}) is not None else [], part("strong-help", .04, .085, 2.0, (0, 1.32, -.5), warm=True)
    moment("impact-support-high", [*small, great, *before("strong-help", great, .5), lights(1.8, .1), tint(e.help["light"], .65, .66, eases=.45)], .3)

    # ---------- a call ----------
    # (All of it is over as the newcomer stands: 0.72 s, `CastTimes.Opens` + `Comes` + `AfterCall`.)
    def hedge(size, at):
        return round_("curtain", at, .075, size, up=round(.34 * size, 3))
    moment("impact-summon", [part("gate", 0, .08, 1.9, (0, .03, 0), lies=True), *hedge(1.75, .14), tint(e.lean, .85, .66, .08, .3)], .4)
    moment("impact-summon-high", [
        part("gate", 0, .08, 2.7, (0, .03, 0), lies=True), *hedge(2.3, .14), part("fingers", .1, .088, 2.8, (0, 0, -.5), 49),
        glints((0, .1, .4), rate=40, lasts=.4, at=.1, wide=30, speed=(2, 4), life=(.2, .35), falls=.4), tint(e.lean, .85, .68, .08, .3), shake(4, .3, .12)], .45)
    return found
