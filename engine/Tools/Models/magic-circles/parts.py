"""What stands on a circle (GM7 step D4; README.md beside this): the three kinds' signs, the attributes' signs, the spots with their
ranks, the ties from the spots to the middle, and the circle with nothing in it."""
import math

from draw import Layer, arc, at, corners, curve, disc, mixed, number, placed, raised
from elements import HEART, INNER, MEDAL, OUTER, RING, SIGNS, TONES

KINDS = ("damage", "support", "summon")
SPOT = 40            # half a spot's own box, in the circle's units
MARK = 36            # the ring round the chosen spot; MARK_EDGE with its ink
MARK_EDGE = MARK + 3
BEAD, BEAD_INK, BEADS_APART = 3.3, 1.7, 9.2      # a rank's bead on the line to the middle, and from one to the next
CLEAR, DULL = 3, 2.2     # what has to be seen stands this much from its ground (contrast), and what can't be had
CREAM, GOLD, INK = "#fff6de", "#dcb469", "#17110d"

# A circle that isn't lit: chalk on slate.
CHALK = dict(ink="#0c0a12", ground="#1b1a26", deep="#3a3a4e", main="#6b6e88", light="#9a9eb8", white="#c9cde0", glow="#6d76a0")


def flipped(points):
    """The same shape the other way up (the signs are drawn with Y upward)."""
    return [(x, -y, *rest) for x, y, *rest in points]


def sign(layer, kind, size=1.0):
    """The kind's sign, about 56 high: a sword on a burst, a shield with a heart, a paw that comes through a gate."""
    t = layer.tones
    lay = lambda points: placed(flipped(points), size=size)
    if kind == "damage":
        burst = []
        for i in range(16):
            burst.append((*at(i * 22.5, (30 if i % 4 == 2 else 25 if i % 4 == 0 else 14) if i % 2 == 0 else 13), ))
        layer.cel([(corners(placed(burst, size=size)), "deep", [(corners(placed([(x * .72, y * .72) for x, y in burst], size=size)), "main")])], 2.2 * size)
        blade = [(0, 33), (5.6, 25), (4.6, -9), (-4.6, -9), (-5.6, 25)]
        layer.cel([(corners(lay([(-2.6, -12), (2.6, -12), (2.6, -25), (-2.6, -25)])), "deep", []),
                   (corners(lay(blade)), "white", [(corners(lay([(0, 33), (5.6, 25), (4.6, -9), (0, -9)])), "light" if t["light"] != "#ffffff" else "main")])], 2.6 * size)
        layer.cel([(curve(lay([(-15, -7, "s"), (-13, -12.5), (0, -14), (13, -12.5), (15, -7, "s"), (8, -8.5), (0, -8), (-8, -8.5)])), "main", []),
                   (disc(0, 26.5 * size, 4 * size), "main", [])], 2.6 * size)
    elif kind == "support":
        shield = [(0, 31, "s"), (12, 25), (25, 23, "s"), (25.5, 4), (17, -15), (0, -30, "s"), (-17, -15), (-25.5, 4), (-25, 23, "s"), (-12, 25)]
        inner = [(x * .78, y * .78 + .6, *r) for x, y, *r in shield]
        layer.cel([(curve(lay(shield)), "main", [(curve(lay([(0, 31, "s"), (12, 25), (25, 23, "s"), (25.5, 4), (17, -15), (0, -30, "s")])), "deep"), (curve(lay(inner)), "ground")])], 2.8 * size)
        heart = [(0, 9, "s"), (4.5, 14.5), (11, 14), (14, 7), (10.5, -2), (0, -14, "s"), (-10.5, -2), (-14, 7), (-11, 14), (-4.5, 14.5)]
        layer.cel([(curve(lay(heart)), "light", [(curve(lay([(0, 9, "s"), (4.5, 14.5), (11, 14), (14, 7), (10.5, -2), (0, -14, "s"), (6, 0), (6.5, 6)])), "main"),
                                                 (curve(lay([(-10, 8), (-7.5, 11), (-5, 10.4), (-7.2, 6.6)])), "white")])], 2.2 * size)
    else:
        # The gate: a ring that breaks where the paw comes out.
        gate = Layer("gate", t, layer.manner)
        whole = arc(27 * size, -128, 128)
        for part, colour, width in ((whole, t["ink"], 9), (whole, t["deep"], 5), (arc(28.4 * size, -124, 124), t["main"], 1.9)):
            layer.stroke(part, colour, width * size)
        for a in (-90, -45, 0, 45, 90):
            x, y = at(a, 27 * size)
            layer.cel([(corners(placed([(0, -4.4), (3, 0), (0, 4.4), (-3, 0)], x, y, size, a)), "light", [])], 1.6 * size)
        toe = lambda x, y, turn, k=1.0: placed([(-4.4 * k, 0), (-3.2 * k, -6 * k), (0, -8.6 * k), (3.2 * k, -6 * k), (4.4 * k, 0), (0, 4.6 * k)], x * size, y * size, size, turn)
        claw = lambda x, y, turn, k=1.0: placed([(-2 * k, -7 * k, "s"), (0, -15 * k, "s"), (2 * k, -7 * k, "s")], x * size, y * size, size, turn)
        toes = [(-14.5, 2, -34, .92), (-5.6, -7.5, -10, 1.06), (5.6, -7.5, 10, 1.06), (14.5, 2, 34, .92)]
        layer.cel([(curve(claw(*toe_)), "white", []) for toe_ in toes], 1.9 * size)
        pad = [(0, 6.5), (7.5, 9), (13, 16), (12.5, 23), (6, 24.5), (0, 22.5), (-6, 24.5), (-12.5, 23), (-13, 16), (-7.5, 9)]
        layer.cel([(curve(toe(*toe_)), "light", []) for toe_ in toes] + [(curve(placed(pad, size=size)), "light", [(curve(placed([(0, 22.5, "s"), (6, 24.5), (12.5, 23), (13, 16), (8.5, 10.5, "s"), (9.5, 16.5), (5, 20.5)], size=size)), "main")])], 2.3 * size)


def medallion(element, kind, manner="ink"):
    """The middle, with the kind's sign in the element's tones."""
    t = TONES[element]
    layer = Layer(f"{element}-{manner}-{kind}", t, manner)
    layer.stroke(disc(0, 0, MEDAL), t["ink"], 11)
    layer.fill(disc(0, 0, MEDAL), t["ground"])
    layer.halo([(0, .55), (.55, .22), (1, .04)], MEDAL - 1)
    layer.stroke(disc(0, 0, MEDAL), t["main"], 4.6)
    layer.stroke(disc(0, 0, MEDAL + 1.4), t["light"], 1.3)
    layer.stroke(disc(0, 0, MEDAL - 5.4), t["main"], 1.1, .7)
    sign(layer, kind)
    return layer


# ---------- The attributes' signs: 28 across, in one tone ----------
ATTRIBUTES = {
    "power": "Power", "penetration": "Resistance penetration", "strength": "Effect strength", "duration": "Effect duration", "chance": "Effect chance",
    "mana": "Mana cost", "vitality": "Summon Vitality", "might": "Summon Might", "speed": "Summon Speed"}


def attribute(layer, name, colour, dim, size=1.0):
    """An attribute's sign; `dim` is the ground's tone, for what is cut out of it."""
    fill = lambda points, tone=colour: layer.fill(corners(placed(points, size=size)), tone)
    soft = lambda points, tone=colour: layer.fill(curve(placed(points, size=size)), tone)
    draw = lambda points, width=2.8, closed=False: layer.stroke(corners(placed(points, size=size), closed), colour, width * size)
    if name == "power":                # a burst
        fill([at(i * 22.5, (14.5 if i % 4 == 0 else 10.5) if i % 2 == 0 else 5.4) for i in range(16)])
        layer.fill(disc(0, 0, 2.6 * size), dim)
    elif name == "penetration":        # an arrow through a wall
        draw([(2.5, -13), (2.5, -5.2)], 3.4)
        draw([(2.5, 5.2), (2.5, 13)], 3.4)
        draw([(-13, 0), (8, 0)], 2.8)
        fill([(14, 0), (5.5, -5.6), (7.5, 0), (5.5, 5.6)])
    elif name == "strength":           # a drop that throws rings
        soft([(0, -7, "s"), (4.8, 1), (3.4, 6), (0, 7.4), (-3.4, 6), (-4.8, 1)])
        for way in (0, 180):
            layer.stroke(arc(10.4 * size, 48 + way, 132 + way), colour, 2.5 * size)
            layer.stroke(arc(14.6 * size, 58 + way, 122 + way), colour, 2.2 * size)
    elif name == "duration":           # an hourglass
        draw([(-9, -12.4), (9, -12.4)], 3)
        draw([(-9, 12.4), (9, 12.4)], 3)
        layer.stroke(curve(placed([(-7, -11.5, "s"), (-6.4, -5), (-1.6, 0), (-6.4, 5), (-7, 11.5, "s")], size=size), False) + curve(placed([(7, -11.5, "s"), (6.4, -5), (1.6, 0), (6.4, 5), (7, 11.5, "s")], size=size), False), colour, 2.3 * size)
        soft([(-4.4, -5.6, "s"), (4.4, -5.6, "s"), (0, -.6, "s")])
        soft([(-5.4, 10.6, "s"), (0, 5.4), (5.4, 10.6, "s")])
    elif name == "chance":             # a die
        box = [(-10, -10), (10, -10), (10, 10), (-10, 10)]
        layer.stroke(corners(placed(box, size=size, turn=12)), colour, 3 * size)
        for x, y in ((-5, -5), (5, 5), (0, 0), (5, -5), (-5, 5)):
            px, py = placed([(x, y)], size=size, turn=12)[0]
            layer.fill(disc(px, py, 1.95 * size), colour)
    elif name == "mana":               # a drop, and less of it
        layer.stroke(curve(placed([(0, -14, "s"), (8, -1), (8.4, 6), (0, 12.6), (-8.4, 6), (-8, -1)], size=size)), colour, 2.6 * size)
        draw([(-4.2, 4), (4.2, 4)], 2.8)
    elif name == "vitality":           # a heart
        soft([(0, -6.4, "s"), (4.8, -11.4), (11, -10.4), (13, -3.6), (9.6, 4), (0, 13, "s"), (-9.6, 4), (-13, -3.6), (-11, -10.4), (-4.8, -11.4)])
        soft([(-9.4, -4), (-7, -7.4), (-4.6, -7), (-7, -3)], dim)
    elif name == "might":              # three claws' marks
        for x, k in ((-8.4, .82), (0, 1), (8.4, .82)):
            soft([(x + 4.6 * k, -13 * k, "s"), (x + 2.8 * k, 0), (x - 4.4 * k, 13 * k, "s"), (x - 2.4 * k, -2 * k)])
    elif name == "speed":              # a wing
        soft([(-13.4, 9, "s"), (-10, -3), (0, -10.6), (13.6, -11.6, "s"), (9.6, -5.6), (3.4, -3.6, "s"), (9.2, -3, "s"), (5.4, 1.4), (-1.6, 2.6, "s"), (3.4, 3.8, "s"), (-1.8, 8), (-13.4, 9, "s")])


# ---------- A spot ----------

def lines(t, shut):
    """The tones of a spot's lines: its rim without a rank, its rim with ranks, a gem that isn't there yet, its sign."""
    if not shut:
        return *[raised(t["main"], t["light"], t["ground"], CLEAR)] * 2, raised(t["deep"], t["main"], t["ink"], CLEAR), t["light"]
    dull = lambda tone, share, ground, toward="light": raised(mixed(t[tone], t["ground"], share), t[toward], t[ground], DULL)
    return dull("deep", .35, "ground", "main"), dull("main", .5, "ground"), dull("deep", .35, "ink", "main"), dull("light", .52, "ground")


def spot(element, name, ranks=0, most=5, state="open", chosen=False, manner="ink"):
    """An attribute's place on the ring, in a box of its own (SPOT to each side of 0, 0).

    state: "open" (its next rank can be had), "shut" (it can't: too dear, or the spell holds ten), "rest" (nothing said). A spot whose
    ranks are all there is full, whatever its state.
    """
    t = TONES[element]
    full = ranks >= most
    open_, shut = state == "open" and not full, state == "shut" and not full
    dull = lambda tone, share=.5: mixed(t[tone], t["ground"], share) if shut else t[tone]
    empty_rim, full_rim, missing, written = lines(t, shut)
    layer = Layer(f"spot-{element}-{name}-{ranks}-{most}-{state}-{int(chosen)}-{manner}", t, manner)
    if chosen:
        layer.fill(disc(0, 0, MARK), INK, .7)
        layer.stroke(disc(0, 0, MARK), INK, (MARK_EDGE - MARK) * 2)
        layer.stroke(disc(0, 0, MARK), CREAM, 2.6)
    elif open_:
        layer.halo([(0, .5), (.66, .60), (1, 0)], SPOT)
    # The disc: its rim grows with the ranks.
    rim = 2 + ranks * .62
    layer.fill(disc(0, 0, 25 + rim / 2 + 2.2), t["ink"])
    layer.fill(disc(0, 0, 25), mixed(t["ground"], t["deep"], .5) if chosen else t["ground"])
    if ranks == 0:
        layer.stroke(disc(0, 0, 24), empty_rim, 2.2, dash="5.4 4.4")
    else:
        layer.stroke(disc(0, 0, 25), full_rim, rim)
        layer.stroke(disc(0, 0, 25 + rim / 2 - .7), dull("light"), 1.4)
    if full:
        layer.stroke(disc(0, 0, 21), t["light"], 1.3, .9)
    attribute(layer, name, t["white"] if (ranks or chosen) and not shut else written, t["ground"], .98)
    # What the ranks are: gems along the lower edge, as many places as there can be ranks.
    step = 33
    for i in range(most):
        a = 180 + step * ((most - 1) / 2 - i)
        x, y = at(a, 28.2)
        there = i < ranks
        gem = placed([(0, -6.2), (4.9, 0), (0, 6.2), (-4.9, 0)], x, y, 1.0 if there else .74, a)
        layer.stroke(corners(gem), t["ink"], 4.4)
        layer.fill(corners(gem), dull("white", .3) if there else t["ink"])
        if there:
            layer.fill(corners(placed([(0, -6.2), (4.9, 0), (0, 6.2)], x, y, 1.0, a)), dull("main", .3))
        else:
            layer.stroke(corners(gem), missing, 1.6)
    if full:
        # All its ranks: the rim closes in points.
        for a in (-72, -36, 0, 36, 72):
            x, y = at(a, 29.4)
            layer.cel([(corners(placed([(-3.6, 3), (0, -5.4), (3.6, 3)], x, y, 1, a)), "light", [])], 1.7)
    if chosen:
        # Four points on the ring that marks it, toward the spot.
        for a in (-135, -45, 45, 135):
            x, y = at(a, MARK)
            arrow = corners(placed([(-4.2, -2.4), (0, 4.4), (4.2, -2.4)], x, y, 1, a))
            layer.stroke(arrow, INK, 3)
            layer.fill(arrow, CREAM)
    if open_:
        x, y = at(48, 28)
        layer.fill(disc(x, y, 9.6), INK)
        layer.fill(disc(x, y, 7.8), GOLD)
        layer.stroke(f"M{number(x - 4)} {number(y)}H{number(x + 4)}M{number(x)} {number(y - 4)}V{number(y + 4)}", INK, 2.6)
    return layer


def places(count):
    """Where a circle's spots stand: from the top, evenly, clockwise, as the rune circle's slots."""
    return [360 * i / count for i in range(count)]


def beads(ranks):
    """How far from the middle each rank's bead lies: side by side in what is free between the medallion and the mark round a chosen spot."""
    middle = (MEDAL + 5.5 + RING - MARK_EDGE) / 2
    return [middle + (i - (ranks - 1) / 2) * BEADS_APART for i in range(ranks)]


def ties(element, spots, manner="ink"):
    """The lines from the middle to the spots, a round bead for each rank (the gems on the spot are pointed). `spots`: (angle, ranks)."""
    t = TONES[element]
    layer = Layer(f"{element}-{manner}-ties", t, manner)
    near, far = MEDAL + 5, RING - 27
    for angle, ranks in spots:
        (x0, y0), (x1, y1) = at(angle, near), at(angle, far)
        d = f"M{number(x0)} {number(y0)}L{number(x1)} {number(y1)}"
        if not ranks:
            layer.stroke(d, t["ink"], 5)
            layer.stroke(d, t["main"], 1.6, .8, dash="1.5 6")
            continue
        wide = 3 + ranks * 1.1
        layer.stroke(d, t["ink"], wide + 4.4)
        layer.stroke(d, t["main"], wide)
        layer.stroke(d, t["light"], max(1.2, wide - 3.6))
        layer.cel([(disc(*at(angle, far_), BEAD), "white", []) for far_ in beads(ranks)], BEAD_INK)
    return layer


def empty_circle(inviting=True):
    """The circle before a spell lies in it: chalk lines, the twelve elements' signs on the ring, and one open slot."""
    t = CHALK
    layer = Layer("empty", t)
    layer.halo([(0, .16), (.5, .06), (.8, .10), (1, 0)])
    layer.stroke(disc(0, 0, RING), t["ink"], OUTER - INNER + 8)
    layer.stroke(disc(0, 0, RING), t["ground"], OUTER - INNER)
    layer.stroke(disc(0, 0, OUTER) + disc(0, 0, INNER), t["main"], 2)
    layer.stroke(disc(0, 0, 178), t["deep"], 1.8)
    layer.stroke("".join("M%s %sL%s %s" % tuple(number(v) for v in (*at(a, 164), *at(a, 171))) for a in range(0, 360, 6)), t["deep"], 1.8)
    for i, (outline, filled) in enumerate(SIGNS[name] for name in TONES):
        x, y = at(i * 30, RING)
        layer.parts.append(f'<g transform="translate({number(x)} {number(y)}) scale(.86)">' + (f'<path d="{outline}" fill="{t["light"]}"/>' if filled else f'<path d="{outline}" fill="none" stroke="{t["light"]}" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"/>') + "</g>")
        a = i * 30 + 15
        layer.fill(disc(*at(a, RING), 1.8), t["main"])
    layer.stroke(corners([at(60 * i, HEART) for i in range(6)]) + disc(0, 0, 82), t["deep"], 1.8)
    layer.stroke("".join("M%s %sL%s %s" % tuple(number(v) for v in (*at(a, MEDAL + 12), *at(a, HEART - 2))) for a in range(0, 360, 60)), t["deep"], 1.8)
    return layer


def slot():
    """The empty circle's one open slot."""
    layer = Layer("slot", CHALK)
    layer.halo([(0, .30), (.68, .34), (1, 0)], MEDAL + 14, GOLD)
    layer.fill(disc(0, 0, MEDAL), "#14100f")
    layer.stroke(disc(0, 0, MEDAL), INK, 7)
    layer.stroke(disc(0, 0, MEDAL), GOLD, 3, dash="9 7.06")
    layer.stroke(disc(0, 0, MEDAL - 8), GOLD, 1.2, .5)
    layer.stroke("M-13 0H13M0 -13V13", GOLD, 5)
    return layer


def seal(element, size=1.0):
    """An element's small seal for a list's row: its sign as on the rune stones, on a disc."""
    t = TONES[element]
    layer = Layer(f"seal-{element}", t)
    layer.fill(disc(0, 0, 18), t["ink"])
    layer.fill(disc(0, 0, 16), t["ground"])
    layer.stroke(disc(0, 0, 15), t["main"], 2.2)
    outline, filled = SIGNS[element]
    layer._path(outline, f'fill="{t["light"]}"' if filled else f'fill="none" stroke="{t["light"]}" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"')
    return layer
