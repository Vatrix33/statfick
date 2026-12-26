"""The twelve elements' circles (GM7 step D4; README.md beside this). Each has a crown of its own matter around the ring, marks on
the ring and lines inside it. Ten elements' tones are near those of their approved status in battle (Assets/Data/data/battle/stage-effects/
status-*.json), so a spell's circle and what the spell does belong together. Basic's and Death's are a question: see STAGE_TONES.
"""
import contextlib, math, random

from draw import Layer, arc, at, bent, corners, crescent, curve, disc, placed, spiral, upright

RING = 140          # the middle of the band, where the spots stand
INNER, OUTER = 129, 151
HEART = 119         # how far the lines inside reach
MEDAL = 46          # the medallion with the sign

# ink: the line round everything; ground: the band's; deep, main, light, white: a drawing's tones from its shade to its shine;
# glow: the light behind it all.
TONES = {
    "basic": dict(ink="#0f1a22", ground="#223643", deep="#567d96", main="#9cbdd2", light="#dbe9f2", white="#ffffff", glow="#8fb0c6"),
    "fire": dict(ink="#2a0f0a", ground="#4a130c", deep="#c9341f", main="#f5872b", light="#ffd45a", white="#fff0b8", glow="#ff7a2e"),
    "water": dict(ink="#0b1c2e", ground="#123a5c", deep="#2368a0", main="#4b9bd4", light="#a9dcef", white="#eefaff", glow="#3f9ae0"),
    "earth": dict(ink="#20150c", ground="#3d2a18", deep="#7d5730", main="#b98a4e", light="#e2c084", white="#f8e8c4", glow="#c48a48"),
    "wind": dict(ink="#0e2620", ground="#184438", deep="#4fa888", main="#9ae8c8", light="#d6fbea", white="#ffffff", glow="#7fe0bc"),
    "lightning": dict(ink="#1c1433", ground="#2f2460", deep="#8a6cf0", main="#ffd92e", light="#fff3a0", white="#ffffff", glow="#8f7cff"),
    "ice": dict(ink="#0d2436", ground="#1d4a66", deep="#5aa4cc", main="#a5dcf2", light="#dcf5fd", white="#ffffff", glow="#8fdcff"),
    "holy": dict(ink="#33230a", ground="#6a4c14", deep="#d79a24", main="#ffd873", light="#fff3c4", white="#ffffff", glow="#ffe08a"),
    "dark": dict(ink="#08040f", ground="#170d26", deep="#3a2258", main="#7c46b8", light="#c79bf2", white="#f1e4ff", glow="#6a35b0"),
    "nature": dict(ink="#13240f", ground="#25421c", deep="#2f7a34", main="#66b845", light="#b4e36c", white="#f4ffd8", glow="#6fcf5a"),
    "death": dict(ink="#17121b", ground="#30283a", deep="#7a6684", main="#b3a0ba", light="#f0e8d8", white="#ffffff", glow="#a48fae"),
    "blood": dict(ink="#25030a", ground="#4c0714", deep="#8e0c22", main="#cf1a34", light="#ff6a78", white="#ffd0d2", glow="#d8182f"),
}

# Basic and Death as their old spells looked on the battle's stage (old-game/scripts/battle-effects.js: violet, and green). Their statuses,
# Exposed and Withered, and the element's colour in the game's sheet (Assets/UI/styles/game.css) are steel blue and mauve, as in TONES.
STAGE_TONES = {
    "basic": dict(ink="#17141f", ground="#2a2540", deep="#6f64ad", main="#b9aef0", light="#ece8ff", white="#ffffff", glow="#a99be8"),
    "death": dict(ink="#121a15", ground="#26332b", deep="#8c9478", main="#d4d6ba", light="#f1f1de", white="#ffffff", glow="#7fd89a"),
}


@contextlib.contextmanager
def stage_tones():
    """Everything drawn inside has the stage's tones for Basic and Death."""
    own = {name: TONES[name] for name in STAGE_TONES}
    TONES.update(STAGE_TONES)
    try:
        yield
    finally:
        TONES.update(own)


NAMES = {"basic": "Basic", "fire": "Fire", "water": "Water", "earth": "Earth", "wind": "Wind", "lightning": "Lightning", "ice": "Ice", "holy": "Holy",
         "dark": "Dark", "nature": "Nature", "death": "Death", "blood": "Blood"}

# The elements' signs as the rune stones carry them (old-game/scripts/forge-art.js, RUNE_GLYPHS; Basic, which has no rune, the four-pointed
# star that stands for spells everywhere): (outline, filled) about 20 across.
SIGNS = {
    "basic": ("M0 -10L2.6 -2.6L10 0L2.6 2.6L0 10L-2.6 2.6L-10 0L-2.6 -2.6Z", True),
    "fire": ("M0 -10C6 -4 7 2 3 9C2 4 0 3 -1 1C-3 4 -4 7 -3 9C-7 3 -5 -3 0 -10Z", True),
    "water": ("M0 -10C5 -2 7 3 4 7C2 10 -2 10 -4 7C-7 3 -5 -2 0 -10Z", True),
    "earth": ("M-8 8L-2 -6L1 -1L4 -8L8 8Z", True),
    "wind": ("M-8 -4H3A3 3 0 1 0 0 -7M-8 1H6A3 3 0 1 1 3 4M-8 6H0", False),
    "lightning": ("M2 -10L-5 1H0L-2 10L5 -2H0Z", True),
    "ice": ("M0 -9V9M-8 -4.5L8 4.5M-8 4.5L8 -4.5M-2 -7L0 -5L2 -7M-2 7L0 5L2 7", False),
    "holy": ("M4 0A4 4 0 1 1 -4 0A4 4 0 1 1 4 0ZM0 -10V-7M0 7V10M-10 0H-7M7 0H10M-7 -7L-5 -5M5 5L7 7M7 -7L5 -5M-5 5L-7 7", False),
    "dark": ("M4 -8.5A9 9 0 1 0 4 8.5A10 10 0 0 1 4 -8.5Z", True),
    "nature": ("M-6 8C-8 -2 0 -9 7 -9C7 0 2 8 -6 8ZM-6 8L4 -5", False),
    "death": ("M-6 -1A6 6 0 1 1 6 -1V4H3V8H-3V4H-6ZM-3 -2A1.4 1.4 0 1 0 -3 -1.9M3 -2A1.4 1.4 0 1 0 3 -1.9", False),
    "blood": ("M-2 -10C2 -3 4 1 2 4C0 7 -4 7 -6 4C-8 1 -6 -3 -2 -10ZM5 1C7 4 8 6 7 8C6 10 3 10 2 8", True),
}


def ring_of(count, piece, start=0.0):
    return [piece(i, start + 360 * i / count) for i in range(count)]


def band(layer, marks, count, width=1.9, turn=0.0, filled=False):
    """The ring: its dark band between two bright lines, and marks on it. `marks` are shapes about 14 high around 0, 0 (Y outward), used
    one after the other."""
    t = layer.tones
    if layer.manner == "ink":
        layer.stroke(disc(0, 0, RING), t["ink"], OUTER - INNER + 8)
        layer.stroke(disc(0, 0, RING), t["ground"], OUTER - INNER)
        layer.stroke(disc(0, 0, OUTER) + disc(0, 0, INNER), t["ink"], 6)
        layer.stroke(disc(0, 0, OUTER) + disc(0, 0, INNER), t["main"], 2.6)
    else:
        # (Dark enough that the crown's feet end at the ring.)
        layer.stroke(disc(0, 0, RING), "#15111c", OUTER - INNER)
        layer.shine(disc(0, 0, OUTER) + disc(0, 0, INNER), 2)
    lines, solids = [], []
    for i in range(count):
        for points, closed in marks[i % len(marks)]:
            shape = bent(points, turn + 360 * i / count, RING)
            (solids if closed and filled else lines).append(curve(shape, closed))
    if lines:
        layer.stroke("".join(lines), t["light"], width, .9)
    if solids:
        layer.fill("".join(solids), t["light"], .95)


def line(*points):
    return [(x, y, "s") for x, y in points], False


def soft(*points):
    return list(points), False


def shape(*points):
    return [(x, y, "s") if len(p) < 3 else p for p in points for x, y in [p[:2]]], True


def polygon(count, far, turn=0.0, step=1):
    return corners([at(turn + 360 * step * i / count, far) for i in range(count)])


# ---------- The elements ----------
# Each gives its layers from the back to the front: (name, how it moves, seconds, drawing). The band and the lines inside move against
# each other, slowly; what a crown does besides is the element's.

def basic(new):
    crown = new("crown")
    crown.shine(disc(0, 0, 180), 1.7)
    ticks = [("M%.2f %.2fL%.2f %.2f" % (*at(a, 163), *at(a, 171))) for a in [360 * i / 84 for i in range(84) if i % 6]]
    crown.stroke("".join(ticks), crown.tones["main"], 1.8, .85)
    gem = lambda i, a: (corners(upright([(0, -18), (10.5, 0), (0, 18), (-10.5, 0)], a, 180)), "main",
                        [(corners(upright([(0, -18), (0, 18), (-10.5, 0)], a, 180)), "light"), (corners(upright([(0, -18), (10.5, 0), (0, -3)], a, 180)), "deep")])
    small = lambda i, a: (corners(upright([(0, -9), (5.5, 0), (0, 9), (-5.5, 0)], a, 180)), "light", [])
    crown.cel(ring_of(7, gem, 180 / 7))
    crown.cel(ring_of(7, small, 0))
    ring = new("ring")
    band(ring, [[line((-4, -6), (-4, 6), (4, 1))], [line((-4, 6), (0, -6), (4, 6)), line((-2, 0), (2, 0))], [line((0, -6), (0, 6)), line((-4, 2), (0, 6), (4, 2))],
                [line((-4, -6), (4, 6)), line((4, -6), (-4, 6))], [line((4, 6), (-4, 2), (4, -2), (-4, -6))], [line((-4, 6), (-4, -6), (4, -6), (4, 6))]], 30)
    heart = new("heart")
    heart.shine(polygon(7, HEART, step=3), 2)
    heart.shine(disc(0, 0, 64), 1.6, strength=.8)
    heart.fill("".join(disc(*at(360 * i / 7, HEART), 5) for i in range(7)), heart.tones["light"])
    return [("crown", "turn", 150, crown), ("ring", "back", 180, ring), ("heart", "turn", 240, heart)]


def tongue(w, h, lean):
    """A flame: a narrow foot, a belly, and a long tip that is drawn to one side."""
    ways = ((-.20, .74), (.02, .96), (.20, 1.0), (.40, .76), (.58, .47), (.76, .22), (.90, .08))
    middle = lambda share: lean * max(share, 0) ** 2.1 - w * .13 * math.sin(math.pi * max(share, 0) * 1.05)
    left = [(middle(share) - w / 2 * half, h * share) for share, half in ways]
    right = [(middle(share) + w / 2 * half, h * share) for share, half in ways]
    return [(*left[0], "s"), *left[1:], (lean, h, "s"), *right[:0:-1], (*right[0], "s")]


def lick(w, h, lean):
    """A flame by itself: round below."""
    points = tongue(w, h, lean)
    return [(-w * .40, h * .02), *points[2:-1], (w * .22, -h * .05), (-w * .12, -h * .08)]


def fire(new):
    dice = random.Random(7)
    crown_back, crown = new("crown-back"), new("crown")

    def flame(a, w, h, lean, tones, foot=OUTER - 2):
        whole = [curve(bent(tongue(w * k, h * k2, lean * k2), a, foot)) for k, k2 in ((1, 1), (.62, .66), (.32, .36))]
        return (whole[0], tones[0], [(whole[1], tones[1]), (whole[2], tones[2])])
    crown_back.cel([flame(360 * (i + .5) / 11, 40, (47, 38, 43)[i % 3], 23, ("deep", "main", "main")) for i in range(11)])
    crown.cel([flame(360 * i / 11 + 2, 38, (36, 31, 39)[i % 3], 20, ("deep", "main", "light")) for i in range(11)])
    sparks = new("sparks")
    sparks.cel([(curve(bent([(-3.4, 0), (0, -4.4), (3.4, 0), (2.4, 8, "s")], 360 * (i + .1) / 11 + 5 * dice.random(), 180 + 9 * dice.random(), .8 + .5 * dice.random())), "light" if i % 2 else "main", []) for i in range(11)], 1.8)
    ring = new("ring")
    band(ring, [[line((-5, -5), (0, 6), (5, -5))], [soft((-1, -6), (-4, -1), (1, 2), (0, 7)), soft((3, -6), (1, -2), (5, 2))], [line((-5, 5), (0, -6), (5, 5)), line((0, 0), (0, 6))]], 27, 2)
    heart = new("heart")
    heart.shine(polygon(3, HEART), 2.4)
    # (Between the lines to one to six spots.)
    for a, far in ((36, 89), (160, 90), (200, 90), (324, 89)):
        x0, y0 = at(a, far)
        whole = [curve(placed([(x, -y, *r) for x, y, *r in lick(28 * k, 40 * k2, 12 * k2)], x0, y0 + 14)) for k, k2 in ((1, 1), (.62, .66), (.32, .36))]
        heart.cel([(whole[0], "deep", [(whole[1], "main"), (whole[2], "light")])], 2.4)
    return [("crown-back", "breathe", 5.2, crown_back), ("sparks", "rise", 4, sparks), ("crown", "breathe-late", 4, crown), ("ring", "back", 200, ring), ("heart", "still", 0, heart)]


def water(new):
    crown_back, crown = new("crown-back"), new("crown")
    # A breaker: its back rises, its crest curls over and hangs before it.
    wave = [(-44, -8, "s"), (-30, 1), (-14, 13), (2, 27), (20, 32), (35, 25), (39, 12), (32, 5), (27, 9, "s"), (29, 15), (22, 21), (12, 16), (10, 5), (18, -4), (30, -8, "s")]
    foam = [(-14, 13, "s"), (2, 27), (20, 32), (35, 25), (39, 12), (32, 5), (27, 9, "s"), (29, 15), (23, 23.5), (10, 21), (-2, 15.5)]
    hollow = [(12, 16, "s"), (10, 5), (18, -4), (30, -8, "s"), (12, -8, "s"), (2, 2), (4, 11)]

    def breaker(a, size, tones):
        lay = lambda points: curve(bent(points, a, OUTER - 1, size))
        return (lay(wave), tones[0], [(lay(hollow), tones[1]), (lay(foam), tones[2])])
    crown_back.cel_each([breaker(360 * (i + .5) / 9, 1.22, ("deep", "ground", "main")) for i in range(9)])
    crown.cel_each([breaker(360 * i / 9, .98, ("main", "deep", "white")) for i in range(9)])
    drops = [disc(*at(360 * i / 9 + 19.5, 181), 3.2) for i in range(9)] + [disc(*at(360 * i / 9 + 15.4, 189), 2) for i in range(9)]
    crown.cel([(d, "white", []) for d in drops], 1.6)
    ring = new("ring")
    band(ring, [[soft((-3.4, -5.6), (0, -2.8), (3.4, -5.6))], [soft((-3.4, 5.6), (0, 2.8), (3.4, 5.6))]], 48, 1.8, 3.75)
    ring.stroke(curve([at(1.25 * i, RING + 4 * math.sin(math.tau * i / 12)) for i in range(288)]), ring.tones["light"], 2.2)
    heart = new("heart")
    ripple = lambda far, lobes, deep, turn: curve([at(turn + 360 * i / (lobes * 8), far + deep * math.cos(math.tau * i / 8)) for i in range(lobes * 8)])
    heart.shine(ripple(112, 9, 4.6, 0), 2.2)
    heart.shine(ripple(90, 9, 3.8, 20), 1.9, strength=.85)
    heart.shine(ripple(69, 9, 3, 0), 1.6, strength=.7)
    return [("crown-back", "sway", 9, crown_back), ("crown", "sway-late", 7, crown), ("ring", "back", 180, ring), ("heart", "breathe", 6, heart)]


def earth(new):
    dice = random.Random(3)
    crown = new("crown")
    blocks, rubble = [], []
    where = 0.0
    widths = [34, 26, 30, 24, 36, 28, 32, 26, 34, 24, 30, 36]
    whole = sum(widths)
    for i, w in enumerate(widths):
        w = w * (360 / whole) - 3.2
        a0, a1, high = where + 1.6, where + 1.6 + w, OUTER + 27 + dice.choice((0, 6, 12, 17))
        where += w + 3.2
        cut, bias = 2.6 + 2 * dice.random(), (dice.random() - .5) * 3
        outline = [at(a0, OUTER - 1), at(a0 + .2, high - 6), at(a0 + cut, high), at((a0 + a1) / 2 + bias, high + 2.5), at(a1 - cut * .8, high - 1), at(a1, high - 9), at(a1 - .3, OUTER - 1)]
        top = [outline[1], outline[2], outline[3], outline[4], at(a1 - cut - 1, high - 8), at((a0 + a1) / 2 + bias, high - 6), at(a0 + cut + .6, high - 8.5)]
        side = [outline[4], outline[5], outline[6], at(a1 - 3.2, OUTER - 1), at(a1 - cut - 1, high - 8)]
        mid = (a0 + a1) / 2 - 2
        crack = [at(mid, high - 6), at(mid + 1.2, high - 12), at(mid - .8, high - 15), at(mid + .6, OUTER + 4), at(mid - 1, high - 14.5), at(mid + .4, high - 11.6)]
        blocks.append((corners(outline), "main", [(corners(top), "light"), (corners(side), "deep")] + ([(corners(crack), "ink")] if i % 3 != 1 else [])))
        if i % 2:
            x, y = at(where - 1, 188)
            rubble.append((corners(placed([(-5, 2), (-3, -4), (3, -4.5), (5, 1), (1, 4.5)], x, y, .75, dice.random() * 360)), "light", []))
    crown.cel_each(blocks)
    crown.cel(rubble, 1.8)
    ring = new("ring")
    band(ring, [[line((-10, -5), (-10, 5), (6, 5), (6, -2), (-3, -2), (-3, 1.5)), line((6, -5), (10, -5))]], 40, 2.2)
    heart = new("heart")
    heart.shine(polygon(4, HEART) + polygon(4, HEART, 45), 2.8)
    heart.shine(polygon(4, 73) + polygon(4, 73, 45), 1.7, strength=.7)
    heart.cel([(corners(upright([(-6, -6), (-6, 6), (6, 6), (6, -6)], a, HEART - 2)), "main", [(corners(upright([(-6, -6), (-6, 6), (6, 6)], a, HEART - 2)), "light")]) for a in range(0, 360, 45)], 2)
    return [("crown", "turn", 260, crown), ("ring", "back", 220, ring), ("heart", "still", 0, heart)]


def wind(new):
    crown_back, crown = new("crown-back"), new("crown")
    # Gusts that leave the ring and thin out: no closed edge anywhere.
    gust = lambda a, turn, near, far, thick, head: crescent(a, turn, near, far, thick, head)
    crown_back.cel_each([(gust(a, 78, OUTER + 2, 196, 11, .4), "deep", []) for a in range(20, 380, 60)], 2.2)
    crown.cel_each([(gust(a, 66, OUTER - 1, 192, 21, .42), "main", [(gust(a + 6, 50, OUTER + 8, 191, 8, .42), "white")]) for a in range(0, 360, 60)], 2.4)
    crown.stroke("".join(arc(190, a + 40, a + 55) + arc(182, a + 60, a + 71) for a in range(0, 360, 60)), crown.tones["light"], 2, .8)
    ring = new("ring")
    band(ring, [[soft((-9, -2), (0, -2), (6, 1), (4, 5.5), (0, 4.5))], [soft((-8, 3), (0, 3), (5, 0), (3, -4.5), (-1, -3.5))], [line((-6, 0), (4, 0))]], 30, 2)
    heart = new("heart")
    # Arms that wind outward and curl up at the end, each one line: from there it turns by the same angle at every step and ever tighter. The
    # curls lie between the places where spots can stand.
    def arm(a):
        points = [at(a - 135 * i / 12, 60 + 52 * i / 12) for i in range(13)]
        (x0, y0), (x1, y1) = points[-2:]
        way, step, tight = math.atan2(y1 - y0, x1 - x0), math.radians(15), 50.0
        for _ in range(22):
            way -= step
            x, y = points[-1]
            points.append((x + tight * step * math.cos(way), y + tight * step * math.sin(way)))
            tight = 6 + (tight - 6) * .66
        return curve(points, closed=False)
    heart.shine("".join(arm(a) for a in (43, 163, 283)), 2.6)
    return [("crown-back", "turn", 70, crown_back), ("crown", "turn", 46, crown), ("ring", "back", 150, ring), ("heart", "turn", 90, heart)]


BOLT = [(-5, -5), (-12, 19), (-2.5, 16.5), (-9, 47), (13, 12.5), (3.5, 15), (9, -5)]


def lightning(new):
    dice = random.Random(12)
    crown_back, crown = new("crown-back"), new("crown")
    jag = []
    for i in range(48):
        jag.append(at(360 * i / 48 + (dice.random() - .5) * 3, (174 if i % 2 else 160) + (dice.random() - .5) * 7))
    crown_back.shine(corners(jag), 2.4, crown_back.tones["deep"], 1.0)
    crown_back.stroke(corners(jag), crown_back.tones["white"], 1.4, .8)

    def bolt(i, a):
        size, flip = (1.0 if i % 2 == 0 else .74), i % 4 > 1
        outer = corners(upright(BOLT, a, OUTER + 1, size, flip))
        core = corners(upright([(x * .46 - .3, 4 + (y - 5) * .74) for x, y in BOLT], a, OUTER + 1, size, flip))
        return (outer, "main", [(core, "white")])
    crown.cel_each(ring_of(12, bolt, 0))
    ring = new("ring")
    band(ring, [[line((-10, -4), (-3, 5), (-1, -3), (6, 6), (10, -4))]], 42, 2)
    heart = new("heart")
    star = []
    for i in range(8):
        a = i * 45
        far, near = (HEART + 2 if i % 2 == 0 else 99), 70
        star += [at(a, far), at(a + 8, near + 17), at(a + 4.5, near + 13), at(a + 22.5, near - 6)]
    heart.shine(corners(star), 2.4)
    heart.stroke(corners([at(22.5 + 15 * i, 60 if i % 2 else 53) for i in range(24)]), heart.tones["deep"], 2, .9)
    return [("crown-back", "turn", 110, crown_back), ("crown", "flash", 5, crown), ("ring", "back", 170, ring), ("heart", "still", 0, heart)]


def ice(new):
    crown = new("crown")

    def crystal(a, w, h, lean=0.0, foot=OUTER - 3):
        lay = lambda points: corners(upright(placed(points, turn=lean), a, foot))
        side, tip = h * .72, (w * .06, h)
        return (lay([(-w / 2, 0), (-w / 2, side), tip, (w / 2, side * .9), (w / 2, 0)]), "main",
                [(lay([(-w / 2, 0), (-w / 2, side), tip, (-w * .08, side * .84), (-w * .08, 0)]), "white"), (lay([(w * .22, 0), (w * .22, side * .84), tip, (w / 2, side * .9), (w / 2, 0)]), "deep")])
    for a in range(30, 390, 60):
        crown.cel_each([crystal(a - 13, 12, 27, 14), crystal(a + 13, 12, 25, -14), crystal(a - 6.4, 15, 38, 7), crystal(a + 6.4, 15, 35, -7), crystal(a, 20, 48)], 2.4)
    for a in range(0, 360, 60):
        crown.cel_each([crystal(a - 7, 11, 17, 9), crystal(a + 7, 11, 16, -9), crystal(a, 13, 26)], 2.2)
    ring = new("ring")
    flake = [line((0, -6), (0, 6)), line((-5.2, -3), (5.2, 3)), line((-5.2, 3), (5.2, -3))]
    band(ring, [flake, [line((0, -4), (3, 0), (0, 4), (-3, 0), (0, -4))]], 36, 1.8)
    heart = new("heart")
    arm = ""
    for a in range(0, 360, 60):
        (x0, y0), (x1, y1) = at(a, 52), at(a, HEART + 2)
        arm += f"M{x0:.2f} {y0:.2f}L{x1:.2f} {y1:.2f}"
        for far, long in ((74, 14), (92, 20), (109, 12)):
            for way in (-1, 1):
                x, y = at(a, far)
                dx, dy = at(a + 60 * way, long)
                arm += f"M{x:.2f} {y:.2f}L{x + dx:.2f} {y + dy:.2f}"
    heart.shine(arm, 2.4)
    heart.shine(polygon(6, 62, 0), 1.6, strength=.7)
    return [("crown", "turn", 300, crown), ("ring", "back", 240, ring), ("heart", "still", 0, heart), ]


def holy(new):
    rays, crown = new("crown-back"), new("crown")
    ray = lambda a, w, near, far: corners(upright([(-w / 2, 0), (0, far - near), (w / 2, 0), (0, -3)], a, near))
    rays.cel([(ray(a, 12, 157, 198), "main", [(corners(upright([(-6, 0), (0, 41), (0, -3)], a, 157)), "white")]) for a in range(0, 360, 20)], 2.2)
    rays.cel([(ray(a, 9, 157, 180), "deep", [(corners(upright([(-4.5, 0), (0, 23), (0, -3)], a, 157)), "main")]) for a in range(10, 370, 20)], 2)
    # A scalloped rim, as round a window of glass.
    scallop = lambda a: curve(bent([(-13.2, -3, "s"), (-11, 5), (0, 11), (11, 5), (13.2, -3, "s")], a, OUTER))
    crown.cel([(scallop(a), "light", [(curve(bent([(-7, -3, "s"), (-5.5, 1.5), (0, 4.6), (5.5, 1.5), (7, -3, "s")], a, OUTER)), "deep")]) for a in range(0, 360, 10)], 2)
    ring = new("ring")
    dot = lambda x, y, r: ([(x - r, y), (x, y + r), (x + r, y), (x, y - r)], True)
    band(ring, [[dot(0, 0, 4.6)], [([(0, -7, "s"), (2, -2), (6, 0, "s"), (2, 2), (0, 7, "s"), (-2, 2), (-6, 0, "s"), (-2, -2)], True)]], 36, 2, filled=True)
    heart = new("heart")
    petal = lambda a: curve([(*at(a, 56), "s"), at(a - 17, 83), at(a - 12, 104), (*at(a, HEART + 3), "s"), at(a + 12, 104), at(a + 17, 83)])
    heart.shine("".join(petal(a) for a in range(0, 360, 45)), 2.2)
    heart.shine(disc(0, 0, 88), 1.4, strength=.6)
    heart.fill("".join(disc(*at(a + 22.5, 111), 4.5) for a in range(0, 360, 45)), heart.tones["light"], .95)
    heart.fill("".join(curve([(*at(a, 66), "s"), at(a - 8, 85), (*at(a, 106), "s"), at(a + 8, 85)]) for a in range(0, 360, 45)), heart.tones["main"], .32)
    return [("crown-back", "shimmer", 6, rays), ("crown", "still", 0, crown), ("ring", "back", 260, ring), ("heart", "turn", 300, heart)]


def moon(x, y, r, phase, turn=0.0):
    """The lit part of a moon: phase 0 new, .5 full, 1 new again."""
    lit = (1 - math.cos(math.tau * phase)) / 2
    if lit < .02:
        return None
    bulge, way = (2 * lit - 1) * r, 1 if phase <= .5 else -1
    points = []
    for i in range(13):
        a = math.pi * i / 12
        points.append((way * math.sin(a) * r, -math.cos(a) * r))
    for i in range(1, 12):
        a = math.pi * (1 - i / 12)
        points.append((-way * math.sin(a) * bulge, -math.cos(a) * r))
    return corners(placed(points, x, y, turn=turn))


def dark(new):
    dice = random.Random(5)
    smoke, crown = new("crown-back"), new("crown")
    # Black smoke with hooked ends, edged with violet; before it a ring of moons, from new to full and back.
    hook = [(-15, -10, "s"), (-15, 6), (-8, 24), (8, 35), (25, 33), (33, 21, "s"), (22, 25), (10, 22), (7, 10), (14, -10, "s")]
    hooks = [curve(bent(hook, 360 * (i + .5) / 12 - 4, OUTER, .92 + .26 * dice.random())) for i in range(12)]
    smoke.cel_each([(d, "ground", []) for d in hooks], 0)
    if smoke.manner == "ink":
        smoke.stroke("".join(hooks), smoke.tones["main"], 5)
        smoke.fill("".join(hooks), "#1c1030")
        smoke.stroke("".join(hooks), smoke.tones["ink"], 1.6)
    discs, lit = [], []
    for i in range(12):
        x, y = at(i * 30, 176)
        discs.append((disc(x, y, 14), "deep", []))
        shining = moon(x, y, 14, ((i + 6) % 12) / 12, i * 30)
        if shining:
            lit.append(shining)
    crown.cel(discs, 3)
    crown.stroke("".join(d for d, *_ in discs), crown.tones["light"], 1.5)
    crown.fill("".join(lit), crown.tones["white"])
    ring = new("ring")
    eye = [([(-8, 0, "s"), (0, 5.2), (8, 0, "s"), (0, -5.2)], True), ([(0, 3.4), (1.6, 0), (0, -3.4), (-1.6, 0)], True)]
    band(ring, [eye, [([(2.6, 5.4, "s"), (-2.6, 3.2), (-2.6, -3.2), (2.6, -5.4, "s"), (0, -2.4), (0, 2.4)], True)]], 32, 1.8)
    heart = new("heart")
    # The sun eclipsed: a black disc, and what is left of the light on one side.
    far = HEART + 1
    if heart.manner == "ink":
        heart.fill(disc(0, 0, far), "#0a0512", .9)

    def sickle(near, start, end, deep):
        steps = 14
        rim = [at(start + (end - start) * i / steps, near) for i in range(steps + 1)]
        inside = [at(end + (start - end) * i / steps, near - deep * math.sin(math.pi * i / steps) ** 1.2) for i in range(1, steps)]
        return curve([(*rim[0], "s"), *rim[1:-1], (*rim[-1], "s"), *inside])
    heart.shine(disc(0, 0, far - 1), 1.3, strength=.7)
    heart.cel([(sickle(far, 170, 390, 40), "main", [(sickle(far - 1, 186, 374, 17), "light")])], 2.2)
    for a, near, size in ((46, 88, 1.0), (104, 102, .62), (132, 80, .8), (26, 104, .5), (160, 98, .5)):
        x, y = at(a, near)
        heart.fill(corners(placed([(0, -11), (2.4, -2.4), (11, 0), (2.4, 2.4), (0, 11), (-2.4, 2.4), (-11, 0), (-2.4, -2.4)], x, y, size)), heart.tones["white"], .95)
    return [("crown-back", "turn", 130, smoke), ("crown", "back", 200, crown), ("ring", "turn", 260, ring), ("heart", "still", 0, heart)]


def nature(new):
    crown = new("crown")
    periods, wide = 9, 5
    middle = lambda a: 164 + wide * math.sin(math.radians(a * periods))
    vine = curve([at(a, middle(a)) for a in range(0, 360, 5)])

    def leaf(a, far, long, wide, turn):
        whole = [(0, 0, "s"), (-wide * .5, long * .30), (-wide * .42, long * .66), (0, long, "s"), (wide * .42, long * .66), (wide * .5, long * .30)]
        half = [(0, 0, "s"), (wide * .5, long * .30), (wide * .42, long * .66), (0, long, "s"), (wide * .02, long * .5)]
        vein = [(-.8, 2, "s"), (0, long * .82, "s"), (.8, 2, "s")]
        lay = lambda points: curve(upright([(*placed([(p[0], p[1])], turn=turn)[0], *p[2:]) for p in points], a, far))
        return (lay(whole), "main", [(lay(half), "deep"), (lay(vein), "white")])
    under, over = [], []
    for i in range(periods):
        a = 360 * i / periods
        under += [leaf(a + 2, middle(a), 30, 17, 48), leaf(a + 25, middle(a + 25), 26, 15, -8)]
        over += [leaf(a + 13, middle(a + 13), 34, 19, -40), leaf(a + 31, middle(a + 31) - 2, 20, 12, 70)]
    crown.cel_each(under, 2.4)
    if crown.manner == "ink":
        crown.stroke(vine, crown.tones["ink"], 11.5)
        crown.stroke(vine, "#6a4a26", 6.5)
        crown.stroke(vine, "#a5793f", 2)
    else:
        crown.shine(vine, 2)
    crown.cel_each(over, 2.4)
    flowers = []
    for i in range(periods):
        if i % 2 and i < periods - 1 or i == 0:
            a = 360 * i / periods + 20
            x, y = at(a, 168)
            petals = "".join(curve(placed([(0, 0, "s"), (-5.6, -6), (-3.6, -12.5), (0, -11.4), (3.6, -12.5), (5.6, -6)], x, y, 1.2, a + 72 * k)) for k in range(5))
            flowers.append((petals, "#ffd9e6", [("".join(corners(placed([(0, 0), (-1, -8), (1, -8)], x, y, 1.2, a + 72 * k)) for k in range(5)), "#f08cb0"), (disc(x, y, 4.2), "#ffd45a")]))
    crown.cel_each(flowers, 2.4)
    ring = new("ring")
    small = lambda way: [([(-5, -5 * way, "s"), (-3, 2 * way), (5, 5 * way, "s"), (2.5, -2.5 * way)], True)]
    band(ring, [small(1), small(-1)], 48, 1.5, filled=True)
    heart = new("heart")
    petal = lambda a, near, far, wide: curve([(*at(a, near), "s"), at(a - wide, near + (far - near) * .45), (*at(a, far), "s"), at(a + wide, near + (far - near) * .45)])
    heart.shine("".join(petal(a, 52, HEART + 3, 17) for a in range(0, 360, 60)), 2.2)
    heart.shine("".join(petal(a, 52, 98, 13) for a in range(30, 390, 60)), 1.6, strength=.75)
    veins = ""
    for a in range(0, 360, 60):
        (x0, y0), (x1, y1) = at(a, 58), at(a, HEART - 12)
        veins += f"M{x0:.2f} {y0:.2f}L{x1:.2f} {y1:.2f}"
        for far in (75, 91):
            for way in (-1, 1):
                (x, y), (dx, dy) = at(a, far), at(a + 38 * way, 15)
                veins += f"M{x:.2f} {y:.2f}L{x + dx:.2f} {y + dy:.2f}"
    heart.stroke(veins, heart.tones["light"], 1.7, .75)
    return [("crown", "sway", 11, crown), ("ring", "back", 200, ring), ("heart", "turn", 320, heart)]


def death(new):
    crown_back, crown = new("crown-back"), new("crown")
    # Four skulls where no spot can lie (of one to six, evenly placed), and ribs that bend away from them; at the top, where those of both
    # sides meet, a straight one.
    ribs = [(curve(bent([(-5.4, -5, "s"), (-5, 14), (0, 45, "s"), (5, 14), (5.4, -5, "s")], 0, OUTER)), "main", [(curve(bent([(.6, -5, "s"), (0, 45, "s"), (5, 14), (5.4, -5, "s")], 0, OUTER)), "deep")])]
    for skull, sides in ((36, ((-1, 2), (1, 5))), (324, ((-1, 5), (1, 2))), (162, ((-1, 5), (1, 0))), (198, ((-1, 0), (1, 5)))):
        for way, count in sides:
            for k, (off, h) in enumerate(((17.5, 44), (28, 42), (38, 39), (48, 35), (57.5, 30))[:count]):
                w = 11.5 - k * .9
                rib = [(-w * .5, -5, "s"), (-w * .72, h * .30), (-w * .30, h * .68), (w * .95, h, "s"), (w * .34, h * .62), (w * .18, h * .30), (w * .5, -5, "s")]
                shade = [(w * .1, -5, "s"), (0, h * .30), (w * .2, h * .66), (w * .95, h, "s"), (w * .34, h * .62), (w * .18, h * .30), (w * .5, -5, "s")]
                a = skull + off * way
                ribs.append((curve(bent(rib, a, OUTER, flip=way > 0)), "main", [(curve(bent(shade, a, OUTER, flip=way > 0)), "deep")]))
    crown_back.cel_each(ribs, 2.4)
    for a in (36, 162, 198, 324):
        lay = lambda points, closed=True: curve(upright(points, a, 173, 1.2), closed)
        head = [(-9, -13, "s"), (-10, -5), (-16, 0), (-17, 10), (-10, 19), (0, 21), (10, 19), (17, 10), (16, 0), (10, -5), (9, -13, "s")]
        crown.cel([(lay(head), "light", [
            (lay([(17, 10, "s"), (16, 0), (10, -5), (9, -13, "s"), (4, -13, "s"), (7, -3), (12, 3), (12, 12), (8, 19.5, "s")]), "deep"),
            (lay([(-12, 4), (-8, 9), (-2.6, 6), (-4, -1), (-10, -1)]) + lay([(12, 4), (8, 9), (2.6, 6), (4, -1), (10, -1)]), "ink"),
            (lay([(0, 0, "s"), (-2.4, -5, "s"), (2.4, -5, "s")]), "ink"),
            ("".join(corners(upright([(x - .75, -13), (x - .75, -8), (x + .75, -8), (x + .75, -13)], a, 173, 1.2)) for x in (-4.5, 0, 4.5)), "ink")])], 2.6)
    ring = new("ring")
    bar = lambda x: line((x, -5), (x, 5))
    band(ring, [[bar(-6), bar(-2), bar(2), bar(6), line((-9, -5), (9, 5))], [line((-4, -5), (4, -5), (-4, 5), (4, 5), (-4, -5))]], 24, 1.9)
    heart = new("heart")
    blade = [at(0 + 100 * i / 10, HEART + 1 - 3 * i / 10) for i in range(11)]
    inner = [at(100 - 96 * i / 10, HEART - 4 - 24 * math.sin(math.pi * (i / 10) ** .72) ** .9) for i in range(1, 10)]
    for a in (0, 120, 240):
        turn = lambda points: placed(points, turn=a)
        whole = [(*blade[-1], "s"), *inner, (*blade[0], "s"), *blade[1:-1]]
        edge = [(*blade[-1], "s"), *inner, (*blade[0], "s"), *[(x * .925, y * .925) for x, y in inner[::-1]]]
        heart.cel([(curve(turn([(x, y, *s) for x, y, *s in whole])), "deep", [])], 2.4)
        heart.fill(curve(turn([(*blade[0], "s"), *blade[1:-1], (*blade[-1], "s"), *[at(100 - 10 * i, HEART - 7 - 3 * math.sin(math.pi * i / 10)) for i in range(1, 10)]])), heart.tones["light"])
    glow = heart.tones["glow"]
    heart.shine(disc(0, 0, 69), 1.6, glow, .7)
    heart.stroke("".join(spiral(a, 70, 56, 86, 8) for a in (20, 140, 260)), glow, 2.2, .7)
    return [("crown-back", "breathe", 7, crown_back), ("crown", "still", 0, crown), ("ring", "back", 280, ring), ("heart", "back", 160, heart)]


def blood(new):
    crown_back, crown = new("crown-back"), new("crown")
    # Thorns, and between them heavy drops that hang from the ring by a thread, round end outward.
    thorn = [(-9, -6, "s"), (-6.5, 6), (-1, 20), (9, 33, "s"), (5.5, 18), (5, 7), (9, -6, "s")]
    shade = [(1, -6, "s"), (2.5, 8), (4, 20), (9, 33, "s"), (5.5, 18), (5, 7), (9, -6, "s")]
    crown_back.cel_each([(curve(bent(thorn, a, OUTER, 1.0 if k == 0 else .78, flip=k == 1)), "main", [(curve(bent(shade, a, OUTER, 1.0 if k == 0 else .78, flip=k == 1)), "deep")])
                         for i in range(12) for k, a in ((1, 30 * i + 10.6), (0, 30 * i + 18))], 2.4)

    def drop(a, size, root):
        lay = lambda points: curve(upright(points, a, OUTER, size))
        long = 27 + root
        whole = [(-2.2, -4, "s"), (-2.6, root), (-8.6, long * .62), (-11, long * .86), (-7.6, long + 3), (0, long + 6.4), (7.6, long + 3), (11, long * .86), (8.6, long * .62), (2.6, root), (2.2, -4, "s")]
        inner = [(-1.2, -4, "s"), (-1.5, root + 2), (-6.8, long * .66), (-9, long * .86), (-6.4, long + 1), (-1, long + 3.6), (4, long), (5.4, long * .82), (3.4, long * .62), (.8, root), (.6, -4, "s")]
        gloss = [(-5.2, long * .70), (-6.8, long * .84), (-5.4, long * .96), (-3.6, long * .90), (-3.6, long * .74)]
        return (lay(whole), "deep", [(lay(inner), "main"), (lay(gloss), "white")])
    crown.cel_each([drop(30 * i, 1.0 if i % 2 == 0 else .74, 6) for i in range(12)], 2.6)
    ring = new("ring")
    drop = [([(0, 6.5, "s"), (-3.6, -1), (0, -5), (3.6, -1)], True)]
    thorn = [([(-6, -5, "s"), (-1, -1), (0, 5, "s"), (1, -1), (6, -5, "s"), (0, -4)], True)]
    band(ring, [drop, thorn], 40, 1.5, filled=True)
    heart = new("heart")
    # Three heavy drops that chase one another.
    for a in (0, 120, 240):
        drop = [at(a + 74, 113), at(a + 52, 117.5), at(a + 27, 116), at(a + 4, 107), at(a - 11, 91), at(a - 5, 73), at(a + 12, 69), at(a + 26, 81), at(a + 44, 97)]
        heart.cel([((curve([(*drop[0], "s"), *drop[1:]])), "deep", [(curve([(*at(a + 63, 113.5), "s"), at(a + 45, 113.5), at(a + 24, 110), at(a + 3, 101), at(a - 6, 90), at(a - 1, 78), at(a + 11, 76.5), at(a + 20, 87), at(a + 42, 104.5)]), "main")])], 2.4)
        heart.fill(curve([at(a + 1, 97), at(a + 13, 104.5), at(a + 14, 100.5), at(a + 4, 91), at(a - 1, 90)]), heart.tones["white"], .95)
    heart.shine(disc(0, 0, 59), 1.4, strength=.7)
    return [("crown-back", "still", 0, crown_back), ("crown", "beat", 4.2, crown), ("ring", "back", 220, ring), ("heart", "turn", 140, heart)]


DRAWN = dict(basic=basic, fire=fire, water=water, earth=earth, wind=wind, lightning=lightning, ice=ice, holy=holy, dark=dark, nature=nature, death=death, blood=blood)


def circle(element, manner="ink"):
    """An element's lit circle: its layers from the back to the front, [(name, how it moves, seconds, Layer), …]. The first is the light
    behind it."""
    tones = TONES[element]
    light = Layer(f"{element}-{manner}-light", tones, manner)
    light.halo([(0, .30), (.30, .10), (.62, .22), (.76, .42), (.88, .20), (1, 0)])
    return [("light", "glow", 6, light)] + DRAWN[element](lambda name: Layer(f"{element}-{manner}-{name}", tones, manner))
