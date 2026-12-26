# Magic in the rooms of the Magic Tower and the Institute (GM7 step D8): the elements' lights and signs, rune stones, spell staffs, candles and
# books in the air. Its colours are its own and the same in every land: only stone, wood and cloth are the region's.
import importlib
import math
import os
import re
import sys

from mathutils import Vector

import arms
import goods
import laboratory_people
import wares
from kit import Shape, X, Y, Z, ellipsoid, lathe, place, tube
from tones import M, add

# The elements' lights: (the bright tone, the deeper one), near those of the Augmentation circles (Tools/Models/magic-circles/elements.py, TONES) but
# not the same: half of them are a little shifted.
ELEMENTS = {
    "basic": ("#dbe9f2", "#9cbdd2"), "fire": ("#ffc24e", "#f5702b"), "water": ("#8fd0f4", "#3f8fd4"), "earth": ("#e8c07c", "#b98a4e"),
    "wind": ("#c2f7e0", "#7fdcb6"), "lightning": ("#fff08a", "#ffcf2e"), "ice": ("#dcf5fd", "#8fd6f2"), "holy": ("#fff3c4", "#ffd873"),
    "dark": ("#c79bf2", "#8a54cc"), "nature": ("#b4e36c", "#66b845"), "death": ("#f0e8d8", "#b3a0ba"), "blood": ("#ff7a86", "#d8283f")}
# The elements' signs as the elements' rune stones carry them (old-game/scripts/forge-art.js, RUNE_GLYPHS: Tarot for Basic, Cinder for Fire
# and so on), but for Dark: the crescent of the Rune of Night fills nothing there. (their line, whether it is filled), some 20 across, y downward.
SIGNS = {
    "basic": ("M0 -9L2.26 -2.26L9 0L2.26 2.26L0 9L-2.26 2.26L-9 0L-2.26 -2.26Z", True),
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


def light(element):
    """An element's light as a material: it shines at every hour."""
    lit, shade = ELEMENTS[element]
    return add("magic-" + element, lit, shade, glow=1.0)


def _arc(a, b, r, large, sweep, n=14):
    """An arc of a circle from a to b as SVG means it, as points without the first."""
    (x0, y0), (x1, y1) = a, b
    dx, dy = (x1 - x0) / 2, (y1 - y0) / 2
    half = math.hypot(dx, dy)
    r = max(r, half)
    k = math.sqrt(max(0.0, r * r - half * half)) / max(half, 1e-9) * (1 if large != sweep else -1)
    cx, cy = x0 + dx - k * dy, y0 + dy + k * dx
    t0, t1 = math.atan2(y0 - cy, x0 - cx), math.atan2(y1 - cy, x1 - cx)
    if sweep and t1 < t0:
        t1 += 2 * math.pi
    if not sweep and t1 > t0:
        t1 -= 2 * math.pi
    return [(cx + r * math.cos(t0 + (t1 - t0) * k_ / n), cy + r * math.sin(t0 + (t1 - t0) * k_ / n)) for k_ in range(1, n + 1)]


def lines(path):
    """A sign's lines as points (x, z), z upward: [(points, whether they close)]."""
    out, now, i = [], [], 0
    words = re.findall(r"[A-Za-z]|-?\d*\.?\d+", path)
    at = (0.0, 0.0)

    def take(n):
        nonlocal i
        got = [float(w) for w in words[i:i + n]]
        i += n
        return got
    kind = ""
    while i < len(words):
        if words[i].isalpha():
            kind = words[i]
            i += 1
        if kind == "Z":
            out.append((now, True))
            now = []
            continue
        if kind == "M":
            if len(now) > 1:
                out.append((now, False))
            at = tuple(take(2))
            now = [at]
            continue
        if kind == "C":
            x1, y1, x2, y2, x3, y3 = take(6)
            for k in range(1, 11):
                t = k / 10
                w = ((1 - t) ** 3, 3 * (1 - t) ** 2 * t, 3 * (1 - t) * t * t, t ** 3)
                now.append((w[0] * at[0] + w[1] * x1 + w[2] * x2 + w[3] * x3, w[0] * at[1] + w[1] * y1 + w[2] * y2 + w[3] * y3))
            at = (x3, y3)
            continue
        if kind == "A":
            r, _, _, large, sweep, x, y = take(7)
            now += _arc(at, (x, y), r, bool(large), bool(sweep))
            at = (x, y)
            continue
        at = tuple(take(2)) if kind == "L" else (take(1)[0], at[1]) if kind == "H" else (at[0], take(1)[0])
        now.append(at)
    if len(now) > 1:
        out.append((now, False))
    return [([(x, -y) for x, y in points], closed) for points, closed in out]


def ribbon(s, points, wide, at, mat, closed=False):
    """A flat line of an even width through points (x, z) on a surface: `at(x, z)` gives the room's place."""
    points = [Vector((*p, 0)) for p in points]
    if closed and (points[0] - points[-1]).length < 1e-4:
        points.pop()
    n = len(points)
    sides = ([], [])
    for i, p in enumerate(points):
        a = points[i - 1] if i or closed else p
        b = points[(i + 1) % n] if i < n - 1 or closed else p
        u, v = (p - a), (b - p)
        u = u.normalized() if u.length > 1e-9 else v.normalized()
        v = v.normalized() if v.length > 1e-9 else u
        way = u + v
        way = way.normalized() if way.length > 0.3 else u
        far = wide / 2 / max(0.45, way.dot(u))
        across = Vector((-way.y, way.x, 0)) * far
        sides[0].append(at(p.x + across.x, p.y + across.y))
        sides[1].append(at(p.x - across.x, p.y - across.y))
    s.part(0.0, line=False)
    s.bridge(s.add(sides[0]), s.add(sides[1]), mat, closed=closed)


def sign(s, element, size, at, mat, wide=1.9, drawn=1.0):
    """An element's sign drawn on a surface, `size` a unit of its 20. `drawn`: how much of its line is there (one that is being drawn)."""
    path, filled = SIGNS[element]
    for points, closed in lines(path):
        points = [(x * size, z * size) for x, z in points]
        if drawn < 1:
            points, closed = points[:max(2, round(len(points) * drawn))], False
        elif filled and closed:
            s.part(0.0, line=False)
            ids = s.add([at(x, z) for x, z in points])
            s.face(ids, mat)
            s.face(ids[::-1], mat)
            continue
        ribbon(s, points, wide * size, at, mat, closed)


def rune_stone(room, matrix, element=None, size=0.15, seed=0, drawn=1.0):
    """A flat stone from the river, a rune cut into its face and full of its element's light (without an element a blank): its foot on z 0, its
    face toward -y."""
    stone_ = add("rune-stone", "#8b8c9c", "#4b4c62", kind="stone", mark="#7b7c8e", mark_shade="#424358", strength=0.6)
    s = Shape("rune-stone", seed)
    n, rows = 22, []
    edge = [1 + 0.05 * math.sin(3 * a + seed) + 0.035 * math.sin(5 * a + 2.1 * seed) for a in (2 * math.pi * k / n for k in range(n))]
    for y, k in ((-0.16, 0.80), (-0.13, 0.94), (0.0, 1.0), (0.13, 0.94), (0.16, 0.78)):
        rows.append(s.add([matrix @ Vector((size * 0.50 * k * e * math.sin(2 * math.pi * i / n), size * y,
            size * 0.58 * (1 + k * e * math.cos(2 * math.pi * i / n)))) for i, e in enumerate(edge)]))
    s.part(0.0, smooth=False)
    s.face(rows[0][::-1], stone_)
    s.face(rows[-1], stone_)
    s.part(0.0, smooth=True)
    for a, b in zip(rows, rows[1:]):
        s.bridge(a, b, stone_)
    room.put(s)
    if element:
        s = Shape("rune-glow", seed)
        sign(s, element, size * 0.036, lambda x, z: matrix @ Vector((x, -size * 0.166, size * 0.58 + z)), light(element), 2.6, drawn)
        room.put(s, shadow=False, ink=False)


_staffs = {}


def staff(stone, tier=3, maker="institute-of-magic", handle="plain", wood="oakwood", ink="white-ink", grade=3):
    """A spell staff as the game builds it (Tools/Models/caster-parts), its grip at the origin, its stone up; a thing to `shape` (goods.Good).
    Also where its stone's middle lies."""
    key = (stone, tier, maker, handle, wood, ink, grade)
    if key not in _staffs:
        folder = os.path.join(arms.MODELS, "caster-parts")
        if folder not in sys.path:
            sys.path.append(folder)
        C, K = importlib.import_module("cs"), importlib.import_module("itemkit")
        pieces, tones, heart = [], {}, None
        for part, own in C.caster("staff", tier, (maker, stone, grade), (handle, wood), (maker, ink), key="room-" + "-".join(map(str, key))):
            for im, sharp in part.pieces:
                if im.f:
                    pieces.append((im.moved(own), sharp, False, False))
                    tones.update({m: arms._tone(m, K, part.kind) for m in dict.fromkeys(im.m)})
                    if any(m.startswith("stone/") for m in im.m):
                        spots = [own @ im.v[i] for f, m in zip(im.f, im.m) if m.startswith("stone/") for i in f]
                        heart = sum(spots, Vector((0, 0, 0))) / len(spots)
        for name, tone in tones.items():                                  # at this distance only what shines boldly tells
            if name.startswith("stone/") and "glow" in tone:              # (the flecks of pyrite in lapis lazuli have none)
                tone["glow"] = (tone["glow"][0], 1.0)
        _staffs[key] = (goods.Good(arms._Thing("staff", pieces, tones), 1.0), heart)
    return _staffs[key]


COVERS = (("#7d3a3c", "#472333"), ("#34507c", "#212f56"), ("#4c6a48", "#2d413b"), ("#a27c42", "#66472f"), ("#5c4470", "#36294e"), ("#8c5638", "#54302f"),
    ("#cdb88e", "#8a7168"), ("#3c6c70", "#264450"), ("#5b4a48", "#352b36"))


def tomes(wide, high, seed=0):
    """A row of old books that fills a board: works of several volumes in one binding, single ones between them, some lying on their sides."""
    s = Shape("tomes", seed)
    x, k, before = -wide / 2, 0, -1
    pick = lambda n: s.rng.randrange(n)                                                                                                  # noqa: E731
    while x < wide / 2 - 0.026:
        cover = pick(len(COVERS))
        cover = (cover + 1) % len(COVERS) if cover == before else cover
        before = cover
        mat = add(f"tome-{cover}", *COVERS[cover])
        left = wide / 2 - x
        if k and left > 0.20 and pick(6) == 0:                            # a few on their sides
            z, long_ = 0.0, high * s.rng.uniform(0.72, 0.82)
            for q in range(2 + pick(3)):
                t = s.rng.uniform(0.030, 0.050)
                if z + t > high * 0.8:
                    break
                kept = wares.book(long_ * (1 - 0.06 * q), t, 0.16, 0, seed + q)
                kept.m = [m if m == M.trim else add(f"tome-{(cover + 2 * q) % len(COVERS)}", *COVERS[(cover + 2 * q) % len(COVERS)]) for m in kept.m]
                s.take(kept, place(x + 0.004 + 0.008 * (q % 2), 0, z + t / 2, roll=90))
                z += t
            x += long_ + 0.010
        else:
            count, t = (1, 1, 2, 3, 3, 4, 5)[pick(7)], s.rng.uniform(0.026, 0.050)
            h = high * s.rng.uniform(0.78, 1.0)
            for _ in range(count):
                if x + t > wide / 2:
                    break
                kept = wares.book(h, t, 0.16, 0, seed + k)
                kept.m = [m if m == M.trim else mat for m in kept.m]
                s.take(kept, place(x + t / 2, 0, 0))
                x += t + 0.0015
            else:
                k += 1
                continue
            break
        k += 1
    return s


def candle(room, at, high=0.17, seed=0, lit=True):
    """A thick candle on a small dish of brass that stands in the air, its middle at a place. Returns where its flame is, or would be."""
    s = Shape("air-candle", seed)
    wax = add("air-wax", "#f6ecd2", "#b8a3a6")
    m = place(at[0], at[1], at[2] - high / 2, tip=3 * math.sin(2.1 * seed), roll=3 * math.cos(3.7 * seed))
    r = 0.0235
    lathe(s, [(0.0, 0.0), (r, 0.0), (r, high - 0.006), (r * 0.86, high), (r * 0.70, high - 0.008),
        (0.0, high - 0.010)], m, 20, wax, tint=0.0)
    for k in range(5):
        a = 2.4 * k + seed
        x, y = r * 0.98 * math.cos(a), r * 0.98 * math.sin(a)
        long_ = high * (0.25 + 0.13 * ((k * 3 + seed) % 4))
        ellipsoid(s, m @ Vector((x, y, high - long_ / 2 - 0.002)), X * 0.0062, Y * 0.0062, Z * long_ / 2, wax, 8, 6)
    lathe(s, [(0.0, -0.034), (0.007, -0.026), (0.005, -0.016), (r * 1.5, -0.008), (r * 2.0, 0.008), (r * 1.85, 0.009), (r * 1.3, -0.001),
        (0.0, -0.001)],
        m, 22, M.brass, tint=0.0)
    tube(s, [m @ Vector((0, 0, high - 0.010)), m @ Vector((0.002, 0, high + 0.012))], 0.0022, 5, M["iron-dark"], 2, tint=0.0)
    room.put(s)
    flame = m @ Vector((0, 0, high + 0.032))
    if lit:
        s = Shape("air-flame", seed)
        for w, h, mat in ((0.0165, 0.082, "flame-mid"), (0.0095, 0.050, "flame-in")):
            lathe(s, [(0.0, high + 0.004), (w * 0.8, high + 0.014), (w, high + 0.028), (w * 0.5, high + 0.004 + h * 0.65), (0.0, high + 0.004 + h)],
                m, 12, M[mat], tint=0.0)
        room.put(s, shadow=False)
    return flame


def book(room, at, turn=0.0, tip=52.0, roll=0.0, size=0.8):
    """A great book open in the air, its pages toward the eye."""
    room.put(laboratory_people.great_book(148), place(*at, turn=turn, tip=tip, roll=roll, size=size))


__all__ = ["ELEMENTS", "SIGNS", "light", "lines", "ribbon", "sign", "rune_stone", "staff", "tomes", "candle", "book"]
