#!/usr/bin/env python3
"""Draws how spells look on the battle's stage (GM7 steps D1 and D2; Docs/Game/Magic.md): SAMPLES, for the user to judge. It writes the
records `battle.stage-drawing` and `battle.stage-effect` into samples/data/battle/, laid out as the game's data is, so that the
films read the folder over the game's (as a mod's) and a later step only moves the files. Nothing of it is in the game.

    spells.py            writes them
    spells.py --check    says which file isn't what this draws, and what couldn't be seen well: an outline that crosses itself or
                         leaves its square, a colour, a drawing or a moment that isn't there, a moment that lasts too long, what
                         the ground cuts off, what hides a face, a throw that jumps back, a flight through the body, a hit smaller
                         than what came or white behind its number, drops that fly tail first, knots of ink, something bright
                         with neither an ink line nor a dark edge, a round torn in two, a strong spell without its light, a
                         light that sinks on the way or jumps, or is like another element's
    spells.py --times    says until when each moment is seen

The elements: fire.py, basic.py, water.py, earth.py, wind.py. What they share: pattern.py. How to draw another: README.md beside this.
"""
import json, math, os, re, sys

import draw, pattern
from basic import BASIC
from earth import EARTH
from fire import FIRE
from pattern import DOWN, THROWN, UP
from water import WATER
from wind import WIND

FOLDER = os.path.join(os.path.dirname(os.path.abspath(__file__)), "samples", "data", "battle")
ELEMENTS = [FIRE, BASIC, WATER, EARTH, WIND]


# ---------- what is written ----------


def files():
    """The records as they are written, by their paths under FOLDER."""
    found = {}
    for e in ELEMENTS:
        pictures = pattern.drawings(e)
        found |= {f"stage-drawings/{pattern.called(e, part)}.json": draw.record(them) for part, them in pictures.items()}
        found |= {f"stage-effects/{name}.json": record for name, record in pattern.moments(e, pictures).items()}
        if e.ways:
            found |= {f"stage-effects-other/{name}.json": record for name, record in e.ways().items()}
    return found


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

CLEAR = .15             # how far before the middle of the caster the end of what flies must be as it leaves the hand, metres

# When the next beat of the battle begins after a strong spell has arrived, seconds (`CastTimes`): a call's as its gate is shut.
NEXT = {"offensive": .3, "offensive-many": .3, "support": .34, "summon": CLOSED}
FALLS = .34             # how long a strong spell at all falls
APART = .06             # and how much later it strikes each next one, of eight

# The moments an element has. (One whose harm comes from the sky or out of the ground will need a list of its own, without `flies`.)
MOMENTS = [f"{moment}-{{}}-{kind}" for moment in ("cast", "impact") for kind in ("offensive", "offensive-high", "offensive-many", "offensive-many-high", "support", "support-high", "summon", "summon-high")] \
    + [f"miss-{{}}-offensive{way}" for way in ("", "-high", "-many", "-many-high")] + ["flies-{}-offensive", "flies-{}-offensive-high", "flies-{}-offensive-many", "falls-{}-offensive-many-high"]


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
        # (For the height, the tallest of its parts by itself: two small ones, one on the ground and one at the chest, aren't a great one.)
        # (Chest and arms of whoever throws; what is lower or higher goes by.)
        over = LEAVES - max((x for outline in shown(flight[0], drawings_, 0)[0] for x, y in outline if .85 < y < 1.55), default=0)
        if over < CLEAR:
            found.append(f"{names[1]}: it lies over whoever throws it, its end {over:.2f} m before the middle of the body")
        tall = lambda parts, since: max((lambda ys: max(ys) - min(ys))([y for outline in shown(part, drawings_, since - part["at"])[0] for _, y in outline] or [0, 0]) for part in parts)
        if tall(hit, .01) < tall(flight[:1], far):
            found.append(f"{names[2]}: it begins {tall(hit, .01):.2f} m high, and what came was {tall(flight[:1], far):.2f} m")
    return found


def course(plays, until):
    """How far the stage's light has come at each sixtieth of a second, of moments' lights and when each began: as the stage's player has it (StageLight.Together, for lights that go by themselves)."""
    level, found = 0, []
    for k in range(int(until * 60)):
        there = [(light, k / 60 - begins - light["at"]) for light, begins in plays if 0 <= k / 60 - begins - light["at"] < light["lasts"]]
        going = min((since - light["lasts"] + light["goes"] for light, since in there), default=0)
        left = max((light["lasts"] - since for light, since in there), default=0)
        level = 0 if not there else level * left / (left + min(going, 1 / 60)) if going >= 0 else min(1, level + max(min(1 / 60, since) / light["comes"] for light, since in there if since < light["lasts"] - light["goes"]))
        found.append(level * level * (3 - 2 * level))
    return found


def lit(element, records):
    """A strong spell has its light, a weak one none (GM7-56, tier 5 on); from the hand to the arrival and into the next one's it stays, whatever the way takes: it never sinks and swells
    again, and it never leaps, at one or at eight."""
    found, lights = [], {}
    for moment in MOMENTS:
        name = f"stage-effects/{moment.format(element)}.json"
        them = [part for part in records.get(name, {"parts": []})["parts"] if part["$type"].endswith(".light")]
        wants = moment.endswith("-high") and not moment.startswith(("flies-", "falls-"))
        if name in records and len(them) != wants:
            found.append(f"{name}: {len(them)} lights, and it should have {int(wants)}")
        elif them:
            lights[moment.replace("{}-", "").removesuffix("-high")] = them[0]
    for kind, next_ in NEXT.items():
        for what in ("impact", "miss") if kind.startswith("offensive") else ("impact",):
            if f"cast-{kind}" not in lights or f"{what}-{kind}" not in lights:
                continue
            ways = (FALLS,) if kind == "offensive-many" else WAYS["-high"] if kind == "offensive" else (0,)
            for way, last in ((ways[0] + (ways[-1] - ways[0]) * k / 5, last) for k in range(6) for last in ((0, 7) if kind == "offensive-many" else (0,))):
                there = way + (THROWN if kind.startswith("offensive") else pattern.RAISED[1] + .01)
                over = there + last * APART + next_
                plays = [(lights[f"cast-{kind}"], 0)] + [(lights[f"{what}-{kind}"], there + k * APART) for k in range(last + 1)] + [(lights[f"cast-{kind}"], over)]
                levels = course(plays, over + 1.5)
                full, till = next((k for k, level in enumerate(levels) if level > .99), len(levels)), int((over + .4) * 60)
                if min(levels[full:till], default=0) < .99:
                    found.append(f"stage-effects/{what}-{element}-{kind}-high.json: the light sinks to {min(levels[full:till], default=0):.2f} on the way, or before the next spell's comes")
                    break
                if max(abs(b - a) for a, b in zip(levels, levels[1:])) > .13:
                    found.append(f"stage-effects/{what}-{element}-{kind}-high.json: the light leaps")
                    break
    return found


# The plain stage by day, sRGB: the ground, and the sky half way down. How far the ground turns beside the sky (StageLight.OnGround).
GROUND, SKY, ON_GROUND = (133, 173, 94), (132, 183, 206), .8

# What is seen of the linear colours by whoever sees all of them, no green or no red (Machado and others 2009).
SEEN = {"": ((1, 0, 0), (0, 1, 0), (0, 0, 1)),
        ", seen without green": ((.367322, .860646, -.227968), (.280085, .672501, .047413), (-.01182, .04294, .968881)),
        ", seen without red": ((.152286, 1.052583, -.204868), (.114503, .786281, .099216), (-.003882, -.048116, 1.051998))}
UNLIKE = 8              # how far the lights of two elements must be from each other on the stage (Lab): 2 is just seen, side by side


def lab(colour, sight):
    linear = [part / 12.92 if part <= .04045 else ((part + .055) / 1.055) ** 2.4 for part in (one / 255 for one in colour)]
    linear = [max(0, min(1, sum(k * part for k, part in zip(row, linear)))) for row in sight]
    x, y, z = (sum(k * part for k, part in zip(row, linear)) for row in ((.4339, .3762, .1899), (.2126, .7152, .0722), (.0177, .1095, .8728)))
    x, y, z = (part ** (1 / 3) if part > .008856 else 7.787 * part + 16 / 116 for part in (x, y, z))
    return 116 * y - 16, 500 * (x - y), 200 * (y - z)


def alike(elements):
    """The lights of two elements that can't be told apart on the stage, on the ground and in the sky, by whoever doesn't tell red from green either (GM7-56: each in its own colour)."""
    def there(light):
        above, horizon, share = ([int(one[i:i + 2], 16) for i in (1, 3, 5)] if isinstance(one, str) else one for one in light)
        turned = lambda from_, to, k: [a + (b - a) * k for a, b in zip(from_, to)]
        return {"ground": turned(GROUND, above, share * ON_GROUND), "sky": turned(SKY, turned(above, horizon, .46), share)}
    found = []
    for i, one in enumerate(elements):
        for other in elements[i + 1:]:
            for of in ("light", "help_light"):
                a, b = there(getattr(one, of)), there(getattr(other, of))
                found += [f"{one.name} and {other.name}: their {of.replace('_', ' ')}s are {far:.1f} apart on the {where}{how}" for where in a for how, sight in SEEN.items() for far in [math.dist(lab(a[where], sight), lab(b[where], sight))] if far < UNLIKE]
    return found


def tail_first(name, record):
    """The drops of a burst that fly tail first: whose one sharp corner isn't the nearest of them to the middle. (What flies loose is of the brightest colour; a fire's tongues do point outward.)"""
    found = []
    for i, picture in enumerate(record["pictures"][1:], 1):
        for one in (one for one in picture["shapes"] if one["colour"] == "light"):
            for outline in re.findall(r"M[^Z]*Z", one["outline"]):
                corners = corners_of(outline)
                corners = [a for a, b in zip(corners, corners[1:] + corners[:1]) if math.dist(a, b) > .05]
                turns = [abs((math.degrees(math.atan2(c[1] - b[1], c[0] - b[0]) - math.atan2(b[1] - a[1], b[0] - a[0])) + 180) % 360 - 180) for a, b, c in zip(corners[-1:] + corners, corners, corners[1:] + corners[:1])]
                sharp = [corner for corner, turn in zip(corners, turns) if turn > 75]
                if len(sharp) == 1 and math.hypot(*sharp[0]) > min(math.hypot(*corner) for corner in corners) + .5:
                    found.append(f"{name}, picture {i}: a drop flies tail first at {sharp[0][0]:.0f}, {sharp[0][1]:.0f}")
    return found


# A knot of ink: how thick, on the average, what stands before the legs must be if it has an ink line, metres (the line is one or two centimetres on each side); and an outline that is all line, of
# which a picture may have so many.
KNOT, LINE, LINES = .06, .02, 2


def knots(path_, part, record):
    """What stands before the legs with an ink line, and is so small or thin that nearly nothing but the line is seen."""
    found = []
    for i, picture in enumerate(record["pictures"]):
        them = [corners_of(outline) for outline in re.findall(r"M[^Z]*Z", picture["shapes"][0]["outline"])]
        if (thick := pattern.thickness(them) * part["size"] / 100) < KNOT:
            found.append(f"{path_}: {part['drawing']}, picture {i}, is {thick * 100:.0f} cm thick, a knot of ink")
    return found


def lines(path_, part, record):
    """Pictures of which several outlines are so thin where they are seen that nothing but their ink line is: a small sign's strokes, slivers."""
    size = part["size"] * max(1, part.get("grows", 1)) / 100
    many = {i: sum(pattern.thickness([corners_of(outline)]) * size < LINE for one in picture["shapes"] for outline in re.findall(r"M[^Z]*Z", one["outline"])) for i, picture in enumerate(record["pictures"])}
    return [f"{path_}: {part['drawing']}, picture {i}, has {count} outlines that are ink alone" for i, count in many.items() if count > LINES]


# Where the number of a hit comes up, behind the head and over it, a little to the right: points of it, metres.
NUMBER = [(x / 100, y / 100) for x in (-10, -3, 4, 11, 18, 25) for y in (155, 160, 165, 170, 175, 180, 185, 190)]


def white_behind(name, record, drawings_):
    """How long the brightest colour lies right behind a hit's number, which is white itself."""
    parts, white = sorted((part for part in record["parts"] if "drawing" in part and not part.get("lies") and part["drawing"] in drawings_), key=lambda part: part["place"][2]), 0
    for k in range(3, 54):
        on_top = {}
        for part in parts:
            for colour in dict.fromkeys(one["colour"] for picture in drawings_[part["drawing"]]["pictures"] for one in picture["shapes"]):
                for corners in shown(part, drawings_, k / 60 - part["at"], colour)[0]:
                    on_top |= {point: colour for point in NUMBER if within(point, corners)}
        white += sum(colour == "light" for colour in on_top.values()) > len(NUMBER) / 8
    return [f"{name}: the number has white behind it for {white / 60:.2f} s"] if white / 60 > HIDDEN else []


def bare(name, record):
    """What is bright in a drawing that has no ink line, and lies on nothing dark: before a bright sky it wouldn't be seen. (A few corners may lie on the edge: where a line passes behind a body, it is cut.)"""
    found = []
    for i, picture in enumerate(record["pictures"]):
        dark = [corners_of(outline) for one in picture["shapes"] if one["colour"] == "deep" for outline in re.findall(r"M[^Z]*Z", one["outline"])]
        for one in picture["shapes"]:
            if one["colour"] in ("main", "light"):
                corners = [corner for outline in re.findall(r"M[^Z]*Z", one["outline"]) for corner in corners_of(outline)]
                if sum(not any(within(corner, whole) for whole in dark) for corner in corners) > len(corners) / 3:
                    found.append(f"{name}, picture {i}: {one['colour']} has neither an ink line nor a dark edge")
    return found


def torn(name, record, drawings_):
    """Two drawings of one round, what is behind the body and what is before it (`-behind`, `-before`): where a line runs from the one into the other, both end there in the same straight edge, and the two
    drawings must lie in the same place, as large and at the same time. What is `-before` always belongs to such a round: at least half of its straight edges go on behind. (The others are a feather's.)"""
    def edges(picture):
        for one in picture["shapes"]:
            for outline in re.findall(r"M[^Z]*Z", one["outline"]):
                corners = corners_of(outline)
                yield from ((round(ax, 1), *sorted((round(ay, 1), round(by, 1)))) for (ax, ay), (bx, by) in zip(corners, corners[1:] + corners[:1]) if abs(ax - bx) < .05 and abs(ay - by) > 1.5)
    found, parts = [], {part["drawing"]: part for part in record["parts"] if "drawing" in part}
    for half, part in parts.items():
        whole = parts.get(half[:-7]) if half.endswith(("-before", "-behind")) else None
        if whole:
            ends = [(set(edges(a)), set(edges(b))) for a, b in zip(drawings_[half]["pictures"], drawings_[whole["drawing"]]["pictures"])]
            where = lambda one: (one["place"][:2], one["size"], one["every"], one["at"], one.get("moves"), one.get("grows"))
            if any(a & b for a, b in ends) and where(part) != where(whole) or half.endswith("-before") and any(len(a & b) < len(a) / 2 for a, b in ends):
                found.append(f"{name}: the lines of {whole['drawing']} are torn where {half} goes on")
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
        if not all(e.ink for e in ELEMENTS if name.startswith(e.name + "-")):
            found += bare(name, record)
    used, before = set(), {pattern.called(e, "tongues") for e in ELEMENTS}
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
            if what in before and part.get("ink", True):
                found += knots(path_, part, (shared | drawn_)[what])
            if what in drawn_ and part.get("ink", True):
                found += lines(path_, part, drawn_[what])
            if over > LONGEST and "flies-" not in path_:
                found.append(f"{path_}: {what} is seen until {over:.2f} s")
            if "flies-" in path_ and over < (.46 if "-high" in path_ else .62 if "-many" in path_ else .38):
                found.append(f"{path_}: {what} is gone after {over:.2f} s, before the longest way ends")
        if not re.fullmatch(r"stage-effects(-other)?/(cast|flies|falls|impact|miss)-[a-z]+-(offensive|support|summon)(-many)?(-high)?\.json", path_):
            found.append(f"{path_}: no name of a spell's moment")
        if set(part["drawing"] for part in record["parts"] if "drawing" in part) <= set(colours):
            found += cut_and_hidden(path_, record, shared | drawn_)
            if "/impact-" in path_ and "-offensive" in path_:
                found += white_behind(path_, record, shared | drawn_)
            found += torn(path_, record, shared | drawn_)
    named = {f"stage-effects/{moment.format(e.name)}.json" for e in ELEMENTS for moment in MOMENTS}
    found += [f"{name}: missing, the game would show nothing or a plainer one" for name in sorted(named - set(records))]
    for e in ELEMENTS:
        found += thrown_and_there(e.name, records, shared | drawn_) + lit(e.name, records)
        for part in ("flash", "breaks"):
            found += tail_first(name := pattern.called(e, part), drawn_.get(name, {"pictures": []}))
    return found + alike(ELEMENTS) + [f"{name}: nothing shows it" for name in sorted(set(drawn_) - used)]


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
