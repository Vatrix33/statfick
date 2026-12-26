"""What the circles' drawings are made of (GM7 step D4; README.md beside this): places on a ring, outlines, and pieces drawn in
one of two manners. Nothing in here knows an element.

A drawing lies in a square 400 across around 0, 0 (Y down). A place on a ring is an angle in degrees, 0 at the top, clockwise,
and a distance from the middle.
"""
import math

HALF = 200


def number(value):
    text = f"{value:.2f}".rstrip("0").rstrip(".")
    return "0" if text in ("-0", "") else text


def mixed(colour, other, share):
    """A colour with a share of another in it."""
    a, b = ([int(c[i:i + 2], 16) for i in (1, 3, 5)] for c in (colour, other))
    return "#" + "".join(f"{round(x + (y - x) * share):02x}" for x, y in zip(a, b))


def contrast(one, other):
    """How far two colours stand apart in brightness, 1 to 21, as WCAG counts it."""
    def bright(colour):
        parts = [int(colour[i:i + 2], 16) / 255 for i in (1, 3, 5)]
        red, green, blue = (p / 12.92 if p <= .04045 else ((p + .055) / 1.055) ** 2.4 for p in parts)
        return .2126 * red + .7152 * green + .0722 * blue
    dark, light = sorted((bright(one), bright(other)))
    return (light + .05) / (dark + .05)


def raised(colour, toward, ground, least):
    """A colour with as little of `toward` in it as makes it stand `least` to 1 from its ground."""
    return next((tone for tone in (mixed(colour, toward, share / 20) for share in range(21)) if contrast(tone, ground) >= least), toward)


def at(angle, far):
    a = math.radians(angle)
    return math.sin(a) * far, -math.cos(a) * far


def bent(points, angle, base, size=1.0, flip=False):
    """A shape drawn upright (X along the ring, Y outward from it, in the drawing's units) laid on the ring of radius `base` at
    `angle`. A point may have a third entry, "s": a sharp corner."""
    found = []
    for point in points:
        x, y = point[0] * size * (-1 if flip else 1), point[1] * size
        found.append((*at(angle + math.degrees(x / base), base + y), *point[2:]))
    return found[::-1] if flip else found


def upright(points, angle, far, size=1.0, flip=False):
    """The same, not bent: a stiff shape (a crystal, a bolt) that stands on the ring."""
    ox, oy = at(angle, far)
    a = math.radians(angle)
    found = []
    for point in points:
        x, y = point[0] * size * (-1 if flip else 1), point[1] * size
        found.append((ox + x * math.cos(a) + y * math.sin(a), oy + x * math.sin(a) - y * math.cos(a), *point[2:]))
    return found[::-1] if flip else found


def placed(points, x=0.0, y=0.0, size=1.0, turn=0.0):
    """A shape moved, turned and scaled on the plane (Y down)."""
    a = math.radians(turn)
    return [(x + (p[0] * math.cos(a) - p[1] * math.sin(a)) * size, y + (p[0] * math.sin(a) + p[1] * math.cos(a)) * size, *p[2:]) for p in points]


def curve(points, closed=True):
    """An outline that passes softly through its points, and with a corner through the sharp ones ("s")."""
    count = len(points)
    text = [f"M{number(points[0][0])} {number(points[0][1])}"]
    sharp = [len(p) > 2 and p[2] == "s" for p in points]
    for i in range(count if closed else count - 1):
        a, b, c, d = i - 1, i, (i + 1) % count, (i + 2) % count
        if not closed:
            a, d = max(a, 0), min(i + 2, count - 1)
        P, Q = points[b], points[c]
        # A corner has no direction of its own: the line leaves it toward the next point.
        out = ((Q[0] - P[0]) / 3, (Q[1] - P[1]) / 3) if sharp[b] else ((Q[0] - points[a][0]) / 6, (Q[1] - points[a][1]) / 6)
        back = ((Q[0] - P[0]) / 3, (Q[1] - P[1]) / 3) if sharp[c] else ((points[d][0] - P[0]) / 6, (points[d][1] - P[1]) / 6)
        text.append("C" + " ".join(number(v) for v in (P[0] + out[0], P[1] + out[1], Q[0] - back[0], Q[1] - back[1], Q[0], Q[1])))
    return "".join(text) + ("Z" if closed else "")


def corners(points, closed=True):
    return "M" + "L".join(f"{number(p[0])} {number(p[1])}" for p in points) + ("Z" if closed else "")


def disc(x, y, r):
    return f"M{number(x - r)} {number(y)}A{number(r)} {number(r)} 0 1 1 {number(x + r)} {number(y)}A{number(r)} {number(r)} 0 1 1 {number(x - r)} {number(y)}Z"


def arc(far, start, end):
    """A piece of a ring as a line."""
    (x0, y0), (x1, y1) = at(start, far), at(end, far)
    return f"M{number(x0)} {number(y0)}A{number(far)} {number(far)} 0 {1 if end - start > 180 else 0} 1 {number(x1)} {number(y1)}"


def spiral(start, turn, near, far, steps=14, power=1.0):
    """A line that winds from one distance to another."""
    return curve([at(start + turn * i / steps, near + (far - near) * (i / steps) ** power) for i in range(steps + 1)], closed=False)


def crescent(start, turn, near, far, thick, head=.5, steps=16, power=1.0):
    """A tapering stroke that winds from one distance to another, thickest at `head` of its way, pointed at both ends."""
    out, back = [], []
    for i in range(steps + 1):
        share = i / steps
        half = thick / 2 * math.sin(math.pi * share ** (math.log(.5) / math.log(head))) ** .85 if 0 < share < 1 else 0
        a, r = start + turn * share, near + (far - near) * share ** power
        out.append((*at(a, r + half), *(("s",) if i in (0, steps) else ())))
        back.append(at(a, r - half))
    return curve(out + back[-2:0:-1])


class Layer:
    """One picture of a circle, drawn from the back to the front. `manner` is "ink" (flat tones, lined with ink) or "light"
    (nothing but shining lines)."""

    def __init__(self, name, tones, manner="ink"):
        self.name, self.tones, self.manner = name, tones, manner
        self.parts, self.defs = [], []

    def _path(self, d, extra):
        self.parts.append(f'<path d="{d}" {extra}/>')

    def fill(self, d, colour, opacity=1.0, rule=None):
        self._path(d, f'fill="{colour}"' + (f' opacity="{number(opacity)}"' if opacity < 1 else "") + (f' fill-rule="{rule}"' if rule else ""))

    def stroke(self, d, colour, width, opacity=1.0, cap="round", dash=None):
        self._path(d, f'fill="none" stroke="{colour}" stroke-width="{number(width)}" stroke-linecap="{cap}" stroke-linejoin="round"'
                   + (f' opacity="{number(opacity)}"' if opacity < 1 else "") + (f' stroke-dasharray="{dash}"' if dash else ""))

    def shine(self, d, width=2.2, colour=None, strength=1.0):
        """A line of light: a wide faint stroke, a narrower one, and the bright core (no filter: the interface draws none in an SVG)."""
        t = self.tones
        self.stroke(d, colour or t["main"], width * 4.4, .13 * strength)
        self.stroke(d, colour or t["main"], width * 2.3, .28 * strength)
        self.stroke(d, colour or t["light"], width, .95 * min(1, strength))

    def cel(self, pieces, ink=2.6):
        """Pieces side by side: each (outline, tone, [(outline of a tone in it, tone), …]). Lined together, so that what touches grows
        into one shape."""
        t = self.tones
        if self.manner == "light":
            whole = "".join(piece[0] for piece in pieces)
            self.fill(whole, t["main"], .10)
            self.shine(whole, 1.7)
            return
        self.stroke("".join(piece[0] for piece in pieces), t["ink"], ink * 2)
        for tone in dict.fromkeys(piece[1] for piece in pieces):
            self.fill("".join(piece[0] for piece in pieces if piece[1] == tone), t.get(tone, tone))
        inner = [(d, tone) for piece in pieces for d, tone in (piece[2] if len(piece) > 2 else [])]
        for tone in dict.fromkeys(tone for _, tone in inner):
            self.fill("".join(d for d, own in inner if own == tone), t.get(tone, tone))

    def cel_each(self, pieces, ink=2.6):
        """Pieces one before the other, each with an ink line of its own."""
        for piece in pieces:
            self.cel([piece], ink)

    def halo(self, stops, far=HALF, colour=None):
        """A round light: [(share of the way out, strength), …]."""
        colour = colour or self.tones["glow"]
        name = f"{self.name}-{len(self.defs)}-{colour[1:]}"
        self.defs.append(f'<radialGradient id="{name}" gradientUnits="userSpaceOnUse" cx="0" cy="0" r="{number(far)}">'
                         + "".join(f'<stop offset="{number(where)}" stop-color="{colour}" stop-opacity="{number(strong)}"/>' for where, strong in stops) + "</radialGradient>")
        self.parts.append(f'<circle r="{number(far)}" fill="url(#{name})"/>')

    def svg(self, box=(-HALF, -HALF, HALF * 2, HALF * 2), css=""):
        defs = f'<defs>{"".join(self.defs)}</defs>' if self.defs else ""
        return (f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="{" ".join(number(v) for v in box)}"{f" class={chr(34)}{css}{chr(34)}" if css else ""} aria-hidden="true">'
                f'{defs}{"".join(self.parts)}</svg>')
