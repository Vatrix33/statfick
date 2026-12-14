# GM3 step 9 (the manager's): the casters, the spell staff and the wand. Three parts: the jewel (a staff's) or gem (a
# wand's), a stone in its maker's setting; the handle, in its maker's haft language and its own material; the
# inscription, script in its maker's hand cut into the handle's front and glowing in its ink's colour.
#
# The user's answers (2026-12-11): Q45 the Institute plain scholar's silver; Q46 the Church storm gold with lightning
# prongs; Q47 Vampiric black-iron thorns and roses; Q48 the script cut in and glowing; Q49-Q51 their ladders; Q52 a cut
# per stone, size by tier, the Greater brightest; Q53 the script longer, framed, on two sides along the ladder; Q54 the
# stone's face to the viewer. The sizes follow the old game's drawing (forge-art.js 400-409).
#
# The frame as the weapons': Z along the handle toward the head, X across, the viewer at -Y.
import math
import os
import sys

from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.normpath(os.path.join(HERE, "..", "weapon-parts")))   # the weapons' kit and makers
import itemkit as K   # noqa: E402
from itemkit import IM, MOVE, ROT, material, smoothstep  # noqa: E402
import forge as F     # noqa: E402
import el             # noqa: E402
import hm             # noqa: E402
import ab             # noqa: E402
import dw             # noqa: E402
import hf             # noqa: E402

# ------------------------------------------------------------------------------------------------ the types
STAFF = dict(top=1.12, butt=-0.42, r=0.0150, r_top=0.0140, grip=(-0.22, 0.075), ins=(0.165, 0.86), stone=(0.0, 0.022, 0.028, 0.036),
             wand=False, glyph=0.0105)
WAND = dict(top=0.255, butt=-0.075, r=0.0082, r_top=0.0062, grip=(-0.062, 0.052), ins=(0.078, 0.215), stone=(0.0, 0.0125, 0.0155, 0.0195),
            wand=True, glyph=0.0062)
CASTERS = {"staff": STAFF, "wand": WAND}


def radius_at(spec, z):
    """The handle's radius at z: straight to the grip's top, then tapering to the head (the inscription lies on it)."""
    g = spec["grip"][1]
    if z <= g:
        return spec["r"]
    u = min(1.0, (z - g) / (spec["top"] - g))
    return spec["r"] + (spec["r_top"] - spec["r"]) * u


# ------------------------------------------------------------------------------------------------ the stones
# base, light, dark, glow (the old game's STONE_PALETTES) and each one's cut (Q52).
STONES = {
    "diamond": ("#dfe9f6", "#ffffff", "#8299b8", "#eef6ff", "brilliant"),
    "ruby": ("#d42c40", "#ff8a96", "#7a1020", "#ff5a6a", "oval"),
    "aquamarine": ("#62cfde", "#d0f7fb", "#2a7f8c", "#8ff0ff", "crystal"),
    "zircon": ("#d0924e", "#f6d29c", "#744a22", "#ffc070", "cushion"),
    "emerald": ("#28b066", "#94f2b8", "#0e5e32", "#6aff9a", "step"),
    "sapphire": ("#2e5fd6", "#94b8ff", "#122e70", "#7aa8ff", "oval"),
    "lapis-lazuli": ("#2f40a4", "#7484dc", "#151d54", "#9aaaff", "cabochon"),
    "topaz": ("#eeb432", "#ffe492", "#8e5c10", "#ffd060", "pear"),
    "obsidian": ("#2e2238", "#71608a", "#0e0a14", "#a07aff", "cabochon-oval"),
    "jade": ("#52ae72", "#b0e4c0", "#205e36", "#8adf6a", "cabochon-oval"),
    "cinnabar": ("#d4442c", "#ff9070", "#6e1c10", "#ff6a4a", "cabochon"),
    "hematite": ("#5c5c66", "#b4b4c0", "#26262c", "#c8c8d8", "cabochon"),
}
STONE_GLOW = (0.0, 0.24, 0.36, 0.50)         # Lesser, Regular, Greater
# dark and pale stones glow less, so their own colour still reads under the glow
GLOW_SHARE = {"diamond": 0.55, "obsidian": 0.45, "hematite": 0.40, "lapis-lazuli": 0.55, "aquamarine": 0.8}
# A cut's girdle: half width and half height over the size (the stone's face to the viewer, Q54).
CUT_BOX = {"brilliant": (1.0, 1.0), "oval": (0.86, 1.16), "cushion": (0.96, 0.96), "step": (0.84, 1.14), "pear": (0.86, 1.22),
           "crystal": (0.62, 1.72), "cabochon": (0.98, 0.98), "cabochon-oval": (0.84, 1.14)}


def stone_material(stone, grade, tone="a"):
    """A stone's facet tones: the table light, the facets in two tones (as a gem is painted), all glowing alike."""
    base, light, dark, glow, _ = STONES[stone]
    name = f"stone/{stone}/{grade}/{tone}"
    if name not in K.MATERIALS:
        lit, shadow = {"dome": (base, dark), "table": (F._toward(base, light, 0.55), base), "a": (base, dark), "b": (F._toward(base, dark, 0.38), dark),
                       "c": (F._toward(base, light, 0.25), F._toward(base, dark, 0.5))}[tone]
        material(name, lit, shadow, band=0.24, shine=(light, 0.25, 0.50) if tone in ("table", "c", "dome") else None,
                 glow=(glow, STONE_GLOW[grade] * GLOW_SHARE.get(stone, 1.0)))
    return name


def stone_box(stone, size):
    hx, hz = CUT_BOX[STONES[stone][4]]
    return size * hx, size * hz


def _girdle(cut, size, n):
    """The girdle's points in the stone's own plane (x across, z up), counter-clockwise from the top."""
    hx, hz = CUT_BOX[cut]
    pts = []
    for i in range(n):
        a = math.pi / 2 + 2 * math.pi * i / n
        c, s = math.cos(a), math.sin(a)
        if cut in ("cushion",):
            # a rounded square: the superellipse
            e = 0.42
            x = math.copysign(abs(c) ** e, c) * hx * size
            z = math.copysign(abs(s) ** e, s) * hz * size
        elif cut == "step":
            # an octagon: a rectangle with its corners cut, walked round at even steps
            ax, az, cut_ = hx * size, hz * size, 0.30 * min(hx, hz) * size
            corners = [(0.0, az), (-ax + cut_, az), (-ax, az - cut_), (-ax, -az + cut_), (-ax + cut_, -az), (ax - cut_, -az), (ax, -az + cut_),
                       (ax, az - cut_), (ax - cut_, az)]
            segs = [(Vector(a), Vector(b)) for a, b in zip(corners, corners[1:] + corners[:1])]
            total = sum((b - a).length for a, b in segs)
            want, acc = total * i / n, 0.0
            for a_, b_ in segs:
                d = (b_ - a_).length
                if acc + d >= want - 1e-12:
                    q = a_.lerp(b_, (want - acc) / d)
                    break
                acc += d
            x, z = q.x, q.y
        elif cut == "pear":
            # a drop, its point up
            t = (s + 1) / 2
            w = hx * size * (math.sin(math.pi * (1 - t) ** 0.85) ** 0.9 if t > 0.0 else 0.0)
            x = c * hx * size * (0.25 + 0.75 * (1 - t) ** 0.55) if s > 0 else c * hx * size
            z = s * hz * size + (0.10 * size if s < 0 else 0.0) * 0
        else:
            x, z = c * hx * size, s * hz * size
        pts.append((x, z))
    return pts


def faceted(im, centre, cut, size, mats, back_mat):
    """A faceted stone, its table to the viewer: a girdle of 16, a table of 8, kite and star facets between, a short
    girdle band and a pavilion behind to its point."""
    cx, cy, cz = centre
    n = 16
    g = _girdle(cut, size, n)
    crown, table = 0.30 * size, 0.56
    if cut == "step":
        # steps: the girdle, two rings in, the table; the steps' sides lit and dark by their facing
        corners = [0, 2, 4, 6, 8, 10, 12, 14]
        rings = [(1.0, 0.0), (0.86, 0.10), (0.72, 0.19), (0.60, 0.25)]
        made = [im.add([Vector((cx + g[i][0] * k, cy - h * size, cz + g[i][1] * k)) for i in range(n)]) for k, h in rings]
        for depth, (a, b) in enumerate(zip(made, made[1:])):
            for i in range(n):
                j = (i + 1) % n
                mid = (g[i][0] + g[j][0], g[i][1] + g[j][1])
                tone = mats["c"] if mid[0] * -0.6 + mid[1] * 0.8 > 0 else mats["b"]
                im.face([a[i], a[j], b[j], b[i]][::-1], tone if depth != 1 else mats["a"])
        im.face(list(made[-1]), mats["table"])
        top_ring = made[0]
    else:
        gi = im.add([Vector((cx + x, cy, cz + z)) for x, z in g])
        ti = im.add([Vector((cx + g[2 * j][0] * table, cy - crown, cz + g[2 * j][1] * table)) for j in range(n // 2)])
        im.face(list(reversed(ti)), mats["table"])
        for j in range(n // 2):
            t0, t1 = ti[j], ti[(j + 1) % (n // 2)]
            im.face([t0, gi[(2 * j + 1) % n], t1][::-1], mats["c"])                                   # the star facet
            im.face([t0, gi[(2 * j - 1) % n], gi[2 * j], gi[(2 * j + 1) % n]][::-1], mats["a" if j % 2 else "b"])  # the kite
        top_ring = gi
    # the girdle band and the pavilion
    band = im.add([Vector((cx + x, cy + 0.05 * size, cz + z)) for x, z in g])
    im.bridge(band, top_ring, back_mat)
    im.fan(band, Vector((cx, cy + 0.62 * size, cz)), back_mat)
    return im


def cabochon(im, centre, cut, size, mat, rows=7, n=28, dome=0.52):
    cx, cy, cz = centre
    g = _girdle(cut, size, n)
    made = []
    for k in range(rows):
        a = (math.pi / 2) * k / rows
        s, h = math.cos(a), math.sin(a) * dome * size
        made.append(im.add([Vector((cx + x * s, cy - h, cz + z * s)) for x, z in g]))
    for a, b in zip(made, made[1:]):
        im.bridge(b, a, mat)
    im.fan(made[-1], Vector((cx, cy - dome * size, cz)), mat, flip=True)
    back = im.add([Vector((cx + x, cy + 0.10 * size, cz + z)) for x, z in g])
    im.bridge(made[0], back, mat)
    im.cap(back, mat)
    return im


def crystal(im, centre, size, mats):
    """Aquamarine: a long six-sided crystal standing up, a face to the viewer, pointed at both ends."""
    cx, cy, cz = centre
    hx, hz = CUT_BOX["crystal"]
    rx, body = hx * size, hz * size * 0.62
    ring = [(rx * math.cos(math.radians(60 * k + 30 + 60)), rx * 0.80 * math.sin(math.radians(60 * k + 30 + 60))) for k in range(6)]
    # ring[k]: x across, y depth (a face toward -Y)
    low = im.add([Vector((cx + x, cy + y, cz - body)) for x, y in ring])
    high = im.add([Vector((cx + x, cy + y, cz + body)) for x, y in ring])
    tones = [mats["b"], mats["table"], mats["c"], mats["b"], mats["a"], mats["a"]]
    tip, foot = im.add([Vector((cx, cy, cz + hz * size)), Vector((cx, cy, cz - hz * size * 0.92))])
    for k in range(6):
        j = (k + 1) % 6
        im.face([low[k], low[j], high[j], high[k]], tones[k])
        im.face([high[k], high[j], tip], mats["c"] if tones[k] == mats["table"] else tones[k])
        im.face([low[j], low[k], foot], tones[k])
    return im


def make_stone(P, im, stone, grade, size, centre):
    """The stone of a jewel or gem at its tier (1 Lesser, 2 Regular, 3 Greater), centred at `centre`, its face to -Y."""
    mat = stone_material(stone, grade)
    mats = {t: stone_material(stone, grade, t) for t in ("table", "a", "b", "c", "dome")}
    cut = STONES[stone][4]
    if cut == "crystal":
        crystal(im, centre, size, mats)
    elif cut.startswith("cabochon"):
        cabochon(im, centre, cut, size, mats["dome"])
        if stone == "lapis-lazuli":           # the gold flecks of pyrite
            fleck = "stone/pyrite"
            material(fleck, "#f2cf73", "#b38a3a", band=0.30)
            cx, cy, cz = centre
            for fx, fz in ((0.34, -0.30), (-0.22, -0.52), (-0.40, 0.18), (0.12, 0.40)):
                d = math.sqrt(max(0.0, 1 - fx * fx - fz * fz))
                K.bead(im, (cx + fx * size, cy - 0.52 * size * d - 0.0003, cz + fz * size), 0.045 * size, fleck, seg=8)
    else:
        faceted(im, centre, cut, size, mats, mats["b"])
    return im


# ------------------------------------------------------------------------------------------------ inks
# the old game's INK_COLORS: the glowing colour (a lighter core over it)
INKS = {
    "white-ink": "#f0ece0", "red-ink": "#ff5a42", "blue-ink": "#4a8aff", "brown-ink": "#c08048", "green-ink": "#6ad86a",
    "light-blue-ink": "#8ad4ff", "cyan-ink": "#7af0f8", "golden-ink": "#ffd050", "black-ink": "#9a7ad8", "light-green-ink": "#aaf07a",
    "grey-ink": "#b4b4c0", "dark-red-ink": "#e0303a",
}


def ink_material(ink, strength):
    name = f"ink/{ink}/{strength:.2f}"
    if name not in K.MATERIALS:
        c = INKS[ink]
        core = F._toward(c, "#ffffff", 0.58)
        material(name, core, core, band=0.30, glow=(c, strength))
    return name


def groove_material(P):
    """The cut the script lies in: the handle's material darkened."""
    name = f"{P.key}/groove"
    if name not in K.MATERIALS:
        lit, shadow = K.TONES[P.m("body")] if P.m("body") in K.TONES else ("#555555", "#333333")
        material(name, F._scaled(shadow, 0.62), F._scaled(shadow, 0.46), band=0.30)
    return name


# ------------------------------------------------------------------------------------------------ the parts' builders
# One builder per role and maker lives in CS_<role>[maker]; makers without their own fall back to a plain one.
SETTINGS, HANDLES, HANDS = {}, {}, {}


def setting(P, kind, stone, grade):
    spec = CASTERS[kind]
    size = spec["stone"][grade]
    (SETTINGS.get(P.maker) or SETTINGS["institute-of-magic"])(P, spec, stone, grade, size)


def handle(P, kind):
    spec = CASTERS[kind]
    (HANDLES.get(P.maker) or HANDLES["plain"])(P, spec)


def inscription(P, kind, ink, handle_maker="plain"):
    spec = CASTERS[kind]
    write(P, spec, ink)


# ------------------------------------------------------------------------------------------------ a plain handle
def plain_handle(P, spec):
    top, butt, r = spec["top"], spec["butt"], spec["r"]
    g0, g1 = spec["grip"]
    stations = [(butt, r * 0.96), (butt + 0.02, r)]
    for z in (g1, (g1 + top) / 2, top - 0.004):
        stations.append((z, radius_at(spec, z)))
    F.rod(P.piece("shaft", 30.0), stations, P.m("body"))
    F.grip(P.piece("wrap", 22.0), g1 - g0, r + 0.0016, r + 0.0016, P.m("wrap"), top=g1, turns=max(4, round((g1 - g0) / 0.016)), barrel=0.03,
           slant=0.10)


HANDLES["plain"] = plain_handle


def head_socket(spec):
    """Where a setting's foot sits: the handle's top and its radius there."""
    return spec["top"], radius_at(spec, spec["top"])


# ------------------------------------------------------------------------------------------------ the script
SURFACE = {}       # a handle maker's own surface under the script: (spec, x, z) -> the depth in Y


def _on_handle(spec, x, z, face=-1, out=0.0002):
    r = radius_at(spec, z)
    x = max(-r * 0.92, min(r * 0.92, x))
    own = SURFACE.get(spec.get("_maker"))
    depth = own(spec, x, z) if own else math.sqrt(max(r * r - x * x, 0.0))
    return (x, face * (depth + out), z)


def glyph_strokes(hand, h, w, seed):
    """One glyph of a hand as strokes [[(x, z)], ...] in a cell `w` wide, `h` tall (z from 0 up)."""
    rnd = (seed * 7919 + 13) % 97 / 97.0
    if hand == "institute-of-magic":          # lines of notes: dashes of different lengths, now and then a dot
        a = w * (0.45 + 0.5 * rnd)
        out = [[(-w * 0.5, h * 0.5), (-w * 0.5 + a, h * 0.5)]]
        if rnd > 0.7:
            out.append([(w * 0.42, h * 0.5), (w * 0.5, h * 0.5)])
        return out
    if hand == "church-of-talos":             # a bolt: a zigzag down the cell
        return [[(w * 0.30, h), (-w * 0.30, h * 0.55), (w * 0.24, h * 0.45), (-w * 0.30, 0.0)]]
    if hand == "elven":                       # a vine's curl
        pts = []
        for i in range(9):
            t = i / 8
            pts.append((w * 0.42 * math.sin(math.pi * 2 * t + rnd * 2) * (1 - 0.4 * t), h * t))
        return [pts]
    if hand == "hellmade":                    # a lozenge, a tick under it
        return [[(0.0, h), (w * 0.36, h * 0.55), (0.0, h * 0.10), (-w * 0.36, h * 0.55), (0.0, h)]]
    if hand == "hearthforge":                 # a chevron, its point up
        return [[(-w * 0.42, h * 0.15), (0.0, h * 0.85), (w * 0.42, h * 0.15)]]
    if hand == "vampiric":                    # a looped stroke: two loops up the cell
        pts = []
        for i in range(25):
            t = i / 24
            a = 2 * math.pi * 2 * t
            pts.append((w * 0.30 * math.sin(a) * (1 if rnd > 0.5 else -1), h * (0.10 + 0.80 * t) - h * 0.17 * math.cos(a) + h * 0.17))
        return [pts]
    return [[(-w * 0.4, h * 0.5), (w * 0.4, h * 0.5)]]


def write(P, spec, ink):
    """The script: a column of glyphs in the maker's hand cut into the handle's front (Q48), glowing in the ink's
    colour. Q53: common a short column above the hand, uncommon the whole span, rare a cut border along both sides,
    epic a second column on the back, legendary brightest and a ring of script round the handle under the head."""
    tier, hand = P.tier, P.maker
    z0, z1 = spec["ins"]
    if tier == 0:
        z1 = z0 + (z1 - z0) * 0.42
    cell = spec["glyph"]
    w = cell * 0.92
    strength = (0.85, 0.90, 0.95, 1.05, 1.25)[tier]
    lit = ink_material(ink, strength)
    groove = groove_material(P)
    grounds, lights = P.piece("script-cut"), P.piece("script")
    faces = (-1, 1) if tier >= 3 else (-1,)
    thick = cell * 0.16
    count = int((z1 - z0) / cell)
    for face in faces:
        for i in range(count):
            zc = z0 + i * cell
            for stroke in glyph_strokes(hand, cell * 0.78, w, i + (17 if face > 0 else 0)):
                pts = [_on_handle(spec, x, zc + z, face) for x, z in stroke]
                pts = _dense(pts)
                K.tube(grounds, pts, thick * 0.92, seg=6, mat=groove, reference=(0, 1, 0), flat=0.30)
                lifted = F.proud_ends([(x, y + face * 0.00042, z) for x, y, z in pts])   # its ends out of the groove's (GM3 step 18)
                K.tube(lights, lifted, thick * 0.66, seg=6, mat=lit, reference=(0, 1, 0), flat=0.36)
        if tier >= 2:                          # the cut border along both sides of the column
            for side in (-1, 1):
                pts = [_on_handle(spec, side * w * 0.80, z0 - cell * 0.3 + (z1 - z0 + cell * 0.1) * k / 24, face) for k in range(25)]
                K.tube(grounds, pts, thick * 0.55, seg=6, mat=groove, reference=(0, 1, 0), flat=0.30)
    if tier >= 4:                              # a ring of script round the handle under the head
        zr = spec["top"] - cell * 2.4
        r = radius_at(spec, zr)
        n = 36
        ring = P.piece("script-ring")
        for k in range(n):
            if k % 6 == 5:
                continue
            a0, a1 = 2 * math.pi * k / n, 2 * math.pi * (k + 0.7) / n
            pts = [((r + 0.0002) * math.cos(a0 + (a1 - a0) * t / 4), (r + 0.0002) * math.sin(a0 + (a1 - a0) * t / 4), zr + cell * 0.18 * math.sin(math.pi * t / 4))
                   for t in range(5)]
            K.tube(ring, pts, thick * 0.55, seg=6, mat=lit, reference=(0, 0, 1), flat=0.5)


def _dense(pts, step=0.0011):
    out = [pts[0]]
    for a, b in zip(pts, pts[1:]):
        d = (Vector(b) - Vector(a)).length
        n = max(1, int(d / step))
        for k in range(1, n + 1):
            out.append(tuple(Vector(a).lerp(Vector(b), k / n)))
    return out


# ------------------------------------------------------------------------------------------------ the Institute
def tick_ring(im, z, radius, tall, mat, ticks, tick_mat):
    """A plain ring round a stem, `ticks` fine marks cut round it (an instrument's graduations)."""
    F.ring_band(im, z, radius, radius, tall, mat, seg=32, bulge=0.0006)
    for k in range(ticks):
        a = 2 * math.pi * k / ticks
        long = 0.36 if k % 4 == 0 else 0.20
        p0 = Vector(((radius + 0.0004) * math.cos(a), (radius + 0.0004) * math.sin(a), z - tall * long))
        p1 = Vector(((radius + 0.0004) * math.cos(a), (radius + 0.0004) * math.sin(a), z + tall * long))
        K.tube(im, [p0, p1], tall * 0.06, seg=4, mat=tick_mat, reference=(math.cos(a), math.sin(a), 0), flat=0.5)


def four_star(radius, inner=0.30):
    out = []
    for k in range(8):
        a = math.pi / 2 + math.pi * k / 4
        r = radius if k % 2 == 0 else radius * inner
        out.append((r * math.cos(a), r * math.sin(a)))
    return out


def institute_setting(P, spec, stone, grade, size):
    """A plain cup behind the stone on a short stem, two prongs from its sides closing over the stone's shoulders, small
    rings with fine ticks on the stem. Q49: uncommon finer tick-marked rings; rare the badge's four-point star above
    the stone; epic a thin ring orbiting the stone, a faint glow in the ticks; legendary glowing star-motes on it."""
    tier = P.tier
    top, r_top = head_socket(spec)
    s = size / 0.028                              # the staff's Regular stone sets the scale
    if spec["wand"]:
        s = size / 0.0155 * 0.55
    hx, hz = stone_box(stone, size)
    metal = P.m("trim")
    stem_h = 0.050 * s
    cz = top + stem_h + hz * 0.98                  # the stone's centre
    stem = P.piece("stem", 30.0)
    F.rod(stem, [(top - 0.012 * s, r_top * 1.08), (top - 0.004 * s, r_top * 1.22), (top + 0.004 * s, r_top * 1.22), (top + 0.010 * s, r_top * 0.86),
                 (top + stem_h * 0.70, r_top * 0.80), (top + stem_h, r_top * 1.25)], metal)
    # the cup: a dish behind the stone, its rim a little outside the girdle
    cup = P.piece("cup", 30.0)
    outline = [(hx * 1.16 * math.cos(math.radians(a)), cz - top + hz * 1.12 * math.sin(math.radians(a))) for a in range(200, 341, 10)]
    rim = [(x * 0.86, z + hz * 0.04) for x, z in reversed(outline)]
    K.slab(cup, [(x, z + top) for x, z in outline + rim], 0.0060 * s, 0.0012 * s, mat=metal, y=0.0)
    back = P.piece("back", 30.0)
    plate = [(hx * 1.06 * math.cos(math.radians(a)), cz + hz * 1.06 * math.sin(math.radians(a))) for a in range(0, 360, 12)]
    K.slab(back, plate, 0.0050 * s, 0.0012 * s, mat=metal, y=0.0030 * s + 0.62 * size * 0.0)
    # the two prongs: from the cup's horns up over the stone's shoulders
    prongs = P.piece("prongs", 30.0)
    for side in (-1, 1):
        a = [(side * hx * 1.10, -0.0010, cz - hz * 0.30), (side * hx * 1.16, -0.0030 * s, cz + hz * 0.10),
             (side * hx * 0.98, -0.0080 * s, cz + hz * 0.56), (side * hx * 0.70, -0.30 * size, cz + hz * 0.74)]
        pts = K.curve_points(a, 12)
        K.tube(prongs, pts, [0.0022 * s * (1 - 0.35 * i / 11) for i in range(12)], seg=8, mat=metal)
    stones = P.piece("stone", 2.5)
    make_stone(P, stones, stone, grade, size, (0.0, -0.0010, cz))
    # rings on the stem (uncommon finer, with ticks)
    rings = P.piece("rings", 30.0)
    tick = P.m("rune") if tier >= 3 else P.m("dark")
    places = [top + stem_h * 0.40] if tier < 1 else [top + stem_h * 0.28, top + stem_h * 0.56]
    for z in places:
        if tier >= 1:
            tick_ring(rings, z, r_top * 0.92, 0.0040 * s, metal, 16, tick)
        else:
            F.ring_band(rings, z, r_top * 0.92, r_top * 0.92, 0.0040 * s, metal, seg=32, bulge=0.0006)
    if tier >= 1:
        tick_ring(rings, top - 0.020 * s, r_top * 1.10, 0.0042 * s, metal, 16, tick)
    if tier >= 2:                                   # the badge's star above the stone
        star = P.piece("star", 30.0)
        F.plate_xz(star, four_star(0.0115 * s, 0.30), 0.0030 * s, 0.0008 * s, P.m("trim"), at=(0.0, cz + hz + 0.016 * s), y=0.0)
        F.rod(star, [(cz + hz * 0.92, 0.0012 * s), (cz + hz + 0.010 * s, 0.0012 * s)], metal, seg=8)
    if tier >= 3:                                   # a thin ring orbiting the stone
        orbit = P.piece("orbit", 30.0)
        R = max(hx * 1.9, hz * 1.25, size * 1.55)
        m = MOVE(0, 0, cz) @ ROT("Y", -18) @ ROT("X", 14)
        K.torus(orbit, R, 0.0011 * s, metal, seg=64, around=8, matrix=m)
        if tier >= 4:                               # star-motes on the orbit, glowing
            motes = P.piece("motes", 30.0)
            for k in range(5):
                a = 2 * math.pi * (k + 0.3) / 5
                p = m @ Vector((R * math.cos(a), R * math.sin(a), 0.0))
                F.plate_xz(motes, four_star(0.0052 * s, 0.34), 0.0016 * s, 0.0004 * s, P.m("rune"), at=(p.x, p.z), y=p.y)


SETTINGS["institute-of-magic"] = institute_setting


# ------------------------------------------------------------------------------------------------ the item
def caster(kind, tier, jewel=("institute-of-magic", "ruby", 2), handle_part=("plain", "oakwood"), script=("institute-of-magic", "white-ink"),
           key="c"):
    """[(Part, matrix)] of a staff or wand at the item's rarity `tier` (the handle's material's)."""
    j_maker, stone, grade = jewel
    h_maker, h_mat = handle_part
    s_maker, ink = script
    main = F.Part(f"{key}.jewel", j_maker, "iron", tier)
    setting(main, kind, stone, grade)
    hp = F.Part(f"{key}.handle", h_maker, h_mat, tier)
    handle(hp, kind)
    sp = F.Part(f"{key}.script", s_maker, h_mat, tier)
    sp.m = _script_roles(sp, hp)
    write(sp, dict(CASTERS[kind], _maker=h_maker), ink)
    skip = [x for x in os.environ.get("CS_SKIP", "").split(",") if x]       # a debugging aid: pieces left out
    if skip:
        for part in (main, hp, sp):
            part.pieces = [(im, sh) for im, sh in part.pieces if im.name.split(".", 2)[-1] not in skip]
    return [(main, Matrix.Identity(4)), (hp, Matrix.Identity(4)), (sp, Matrix.Identity(4))]


def _script_roles(sp, hp):
    """The script's part takes its groove from the handle's material."""
    def m(role):
        return hp.m(role)
    return m


# ------------------------------------------------------------------------------------------------ shared for settings
def _frame(spec, stone, size, stem=0.050):
    top, r_top = head_socket(spec)
    s = size / 0.028 if not spec["wand"] else size / 0.0155 * 0.55
    hx, hz = stone_box(stone, size)
    return top, r_top, s, hx, hz, top + stem * s + hz * 0.98


def _turn_to(d):
    return Vector((0, 0, 1)).rotation_difference(Vector(d).normalized()).to_matrix().to_4x4()


def _faint(P, role, strength):
    """A role's glowing material at a lower strength (a faint glow)."""
    name = f"{P.key}/{role}-faint"
    if name not in K.MATERIALS:
        lit, glow = F.STYLE[P.maker][role] if role in F.STYLE[P.maker] else ("#ffffff", "#ffffff")
        material(name, lit, lit, band=0.30, glow=(glow, strength))
    return name


def flat_ring(im, centre, r0, r1, thick, mat, seg=56):
    """A flat ring facing the viewer (its plane XZ)."""
    t = thick / 2
    K.lathe(im, [(r0, -t), (r1, -t), (r1, t), (r0, t), (r0, -t)], seg=seg, mat=mat, axis_matrix=MOVE(*centre) @ ROT("X", 90))


def zig_band(im, z, radius, amp, count, mat, wire):
    """A zigzag of wire round a stem (the Church's bolt bands)."""
    pts = []
    for k in range(count * 2 + 1):
        a = 2 * math.pi * k / (count * 2)
        pts.append(((radius) * math.cos(a), (radius) * math.sin(a), z + (amp if k % 2 else -amp)))
    pts = _dense(pts, step=radius * 0.25)
    K.tube(im, pts, wire, seg=6, mat=mat, reference=(0, 0, 1))


def zigzag_outline(spine, wide, tip=0.15):
    n = len(spine)
    widths = [wide * (1 - (1 - tip) * i / (n - 1)) for i in range(n)]
    return K.ribbon_outline(spine, widths)


# ------------------------------------------------------------------------------------------------ the Church of Talos
def church_setting(P, spec, stone, grade, size):
    """Storm gold and navy (Q46): two jagged bolts hold the stone before a rayed sun ring, on a navy collar with gold
    rims and a zigzag band. Q50: uncommon a second zigzag band; rare more rays and a small blue storm stone at the
    ring's foot; epic wider bolts with a faint blue glow; legendary the bolts glow with lightning, arcs between them."""
    tier = P.tier
    top, r_top, s, hx, hz, cz = _frame(spec, stone, size, 0.046)
    gold, navy = P.m("trim"), P.m("dark")
    foot = P.piece("foot", 30.0)
    F.rod(foot, [(top - 0.018 * s, r_top * 1.04), (top - 0.014 * s, r_top * 1.24), (top + 0.030 * s, r_top * 1.10), (top + 0.040 * s, r_top * 1.55),
                 (top + 0.046 * s, r_top * 1.30)], navy)
    rims = P.piece("rims", 30.0)
    for z, r in ((top - 0.014 * s, r_top * 1.24), (top + 0.038 * s, r_top * 1.52)):
        F.ring_band(rims, z, r, r, 0.0040 * s, gold, seg=32, bulge=0.0008 * s)
    for z in ([top + 0.012 * s] if tier < 1 else [top + 0.004 * s, top + 0.022 * s]):
        zig_band(rims, z, r_top * 1.17, 0.0040 * s, 6, gold, 0.0009 * s)
    # the sun ring behind the stone, rayed
    R0 = max(hx, hz) * 1.20
    R1 = R0 + 0.0060 * s
    sun = P.piece("sun", 30.0)
    yb = 0.0050 * s
    flat_ring(sun, (0.0, yb, cz), R0, R1, 0.0030 * s, gold)
    rays = P.piece("rays", 30.0)
    count = 12 if tier < 2 else 24
    for k in range(count):
        a = math.pi / 2 + 2 * math.pi * k / count
        if math.sin(a) < -0.80:
            continue
        long = (0.016 if k % 2 == 0 or tier < 2 else 0.010) * s
        half = math.pi / count * 0.55
        tri = [((R1 - 0.0010 * s) * math.cos(a - half), (R1 - 0.0010 * s) * math.sin(a - half)), ((R1 + long) * math.cos(a), (R1 + long) * math.sin(a)),
               ((R1 - 0.0010 * s) * math.cos(a + half), (R1 - 0.0010 * s) * math.sin(a + half))]
        F.plate_xz(rays, tri, 0.0024 * s, 0.0006 * s, gold, at=(0.0, cz), y=yb)
    # the plate behind the stone and the cup under it
    back = P.piece("back", 30.0)
    F.plate_xz(back, [(hx * 1.02 * math.cos(math.radians(a)), hz * 1.02 * math.sin(math.radians(a))) for a in range(0, 360, 12)], 0.0040 * s,
               0.0010 * s, navy, at=(0.0, cz), y=0.0028 * s)
    stones = P.piece("stone", 2.5)
    make_stone(P, stones, stone, grade, size, (0.0, -0.0010, cz))
    # the two bolts
    bolts = P.piece("bolts", 30.0)
    wide = (0.0056 if tier < 3 else 0.0076) * s
    bolt_mat = P.m("rune") if tier >= 4 else gold
    spines = []
    for side in (-1, 1):
        # a lightning bolt, its point down at the collar, its broad top over the stone's shoulder
        x0, x1 = hx * 0.62, max(hx * 1.45, hx + 0.016 * s)
        z0, z1 = top + 0.044 * s, cz + hz * 0.98
        grow = 1.0 if tier < 3 else 1.22
        icon = [(0.30, 1.00), (0.80 * grow, 1.00), (0.62, 0.62), (0.98 * grow, 0.62), (0.08, 0.00), (0.34, 0.46), (0.00, 0.46)]
        outline = [(side * (x0 + (x1 - x0) * u), z0 + (z1 - z0) * v) for u, v in icon]
        spine = [(side * (x0 + (x1 - x0) * u), z0 + (z1 - z0) * v) for u, v in ((0.08, 0.02), (0.30, 0.50), (0.70, 0.56), (0.55, 0.98))]
        spines.append([(side * (x0 + (x1 - x0) * 0.55), z1)])
        F.plate_xz(bolts, outline, 0.0034 * s, 0.0009 * s, bolt_mat, y=-0.0040 * s, side=navy if tier < 4 else None)
        if tier == 3:                                   # a faint blue light down each bolt
            core = P.piece("bolt-light")
            F.plate_xz(core, zigzag_outline(spine, 0.0016 * s), 0.0008 * s, 0.0002 * s, _faint(P, "rune", 0.45), y=-0.0060 * s)
    if tier >= 2:                                       # the storm stone at the ring's foot
        gem = P.piece("storm-stone", 2.5)
        K.gem(gem, (0.0, -r_top * 1.62, top + 0.028 * s), 0.0050 * s, facets=8, mat=P.m("gem"), axis_matrix=ROT("X", 90), back=True,
              height=0.45, table=0.55)
    if tier >= 4:                                       # arcs of lightning between the bolts' tips
        arcs = P.piece("arcs")
        a, b = Vector((spines[0][-1][0], -0.0060 * s, spines[0][-1][1])), Vector((spines[1][-1][0], -0.0060 * s, spines[1][-1][1]))
        for lift, seed, drop_, dy in ((0.010, 0.0, 0.0, 0.0), (0.004, 1.7, 0.006, -0.0016)):
            pts = []
            for i in range(9):
                t = i / 8
                p = a.lerp(b, t) + Vector((0.0, dy * s, -drop_ * s))
                p.z += lift * s * math.sin(math.pi * t) + (0.0040 * s * (1 if i % 2 else -1) * (0.6 + 0.4 * math.sin(5.1 * t + seed)) if 0 < i < 8 else 0.0)
                pts.append(tuple(p))
            K.tube(arcs, pts, 0.0012 * s, seg=6, mat=P.m("rune"))


SETTINGS["church-of-talos"] = church_setting


# ------------------------------------------------------------------------------------------------ Vampiric
def rose(P, im, centre, radius, mat, heart_mat=None, seg=40):
    """A rose in bloom facing the viewer: three cups of petals one in another, their rims scalloped, each standing
    further out, and a curled heart."""
    cx, cy, cz = centre
    for layer, (R, lobes, turn, out, deep) in enumerate(((1.0, 5, 0.0, 0.10, 0.42), (0.70, 5, 0.63, 0.30, 0.46), (0.44, 4, 0.2, 0.48, 0.40))):
        rings = []
        rows = 5
        for k in range(rows + 1):
            u = k / rows
            ring = []
            for j in range(seg):
                a = 2 * math.pi * j / seg
                lobe = 0.80 + 0.20 * abs(math.cos(lobes * (a + turn) / 2)) ** 0.7
                r = radius * R * (0.18 + 0.82 * math.sin(u * math.pi / 2)) * (1.0 if k < rows else lobe) * (1 if k < rows - 1 else 0.5 + 0.5 * lobe)
                y = cy + radius * (deep * (1 - u) ** 1.6 - out * u)
                ring.append(Vector((cx + r * math.cos(a), y, cz + r * math.sin(a))))
            rings.append(ring)
        made = K.loft(im, rings, mat=mat)
        im.cap(list(reversed(made[0])), mat)
    # the heart: a small curl
    pts = [(cx + radius * 0.20 * (1 - t) * math.cos(5 * t), cy - radius * (0.50 + 0.04 * t), cz + radius * 0.20 * (1 - t) * math.sin(5 * t)) for t in
           [i / 10 for i in range(11)]]
    K.tube(im, pts, radius * 0.06, seg=6, mat=heart_mat or mat)


def thorny_stem(im, pts, radius, mat, thorn_mat, tip_mat, count, size, side, gold_tips):
    K.tube(im, pts, [radius * (1 - 0.55 * i / (len(pts) - 1)) for i in range(len(pts))], seg=8, mat=mat)
    n = len(pts)
    for k in range(count):
        i = 1 + int((n - 3) * (k + 0.5) / count)
        p, q = Vector(pts[i]), Vector(pts[i + 1])
        t = (q - p).normalized()
        out = Vector((p.x, 0.0, 0.0)).normalized() if abs(p.x) > 1e-6 else Vector((side, 0, 0))
        if k % 2:
            out = Vector((0, -1, 0))
        d = (out + t * 0.8).normalized()
        base = p + out * radius * 0.6
        F.spike(im, tuple(base), tuple(d), radius * 0.85, size, thorn_mat, seg=6)
        if gold_tips:
            F.spike(im, tuple(base + d * size * 0.62), tuple(d), radius * 0.38, size * 0.55, tip_mat, seg=6)


def vampiric_setting(P, spec, stone, grade, size):
    """Thorns and roses (Q47): three black-iron stems twist up round the handle's top, part, and curl round the stone,
    thorned; a drop of red glass under the stone. Q51: uncommon more thorns, curled tighter; rare a red rose in bloom
    at the foot; epic gold-tipped thorns, blood drops on the petals, two more roses; legendary the roses glow."""
    tier = P.tier
    top, r_top, s, hx, hz, cz = _frame(spec, stone, size, 0.050)
    iron, gold, glass, petal = P.m("dark"), P.m("trim"), P.m("gem"), P.m("accent")
    collar = P.piece("collar", 30.0)
    F.rod(collar, [(top - 0.020 * s, r_top * 1.02), (top - 0.016 * s, r_top * 1.20), (top + 0.002 * s, r_top * 1.16), (top + 0.006 * s, r_top * 0.90)], iron)
    back = P.piece("back", 30.0)
    F.plate_xz(back, [(hx * 1.04 * math.cos(math.radians(a)), hz * 1.04 * math.sin(math.radians(a))) for a in range(0, 360, 12)], 0.0036 * s,
               0.0010 * s, iron, at=(0.0, cz), y=0.0032 * s)
    stones = P.piece("stone", 2.5)
    make_stone(P, stones, stone, grade, size, (0.0, -0.0010, cz))
    stems = P.piece("stems", 30.0)
    curl = 0.45 if tier < 1 else 0.70
    thorns = 4 if tier < 1 else 8
    split = top + 0.040 * s
    for k, (side, depth) in enumerate(((-1, -1), (1, -1), (1, 1))):
        a0 = 2 * math.pi * k / 3
        anchors = []
        for i in range(6):                                  # twisting up round the handle's top
            u = i / 5
            a = a0 + u * math.pi * 1.1
            r = r_top * (1.05 + 0.25 * u)
            anchors.append((r * math.cos(a), r * math.sin(a), top - 0.014 * s + (split - top + 0.014 * s) * u))
        if depth < 0:                                       # out round the stone's side, in front, to a curl over it
            anchors += [(side * hx * 1.20, -0.0024 * s, cz - hz * 0.55), (side * hx * 1.30, -0.0030 * s, cz + hz * 0.20),
                        (side * hx * 0.92, -0.0050 * s, cz + hz * 0.90), (side * hx * 0.36, -0.0066 * s, cz + hz * 1.10)]
            ex, ez, rr = side * hx * 0.36, cz + hz * 1.10 - 0.0058 * s * curl, 0.0058 * s * curl
            for j in range(1, 6):
                t = math.pi / 2 + j / 5 * math.pi * 1.4 * (1 if side < 0 else -1)
                anchors.append((ex + rr * math.cos(t) * -1 * (-1), -0.0068 * s, ez + rr * math.sin(t)))
        else:                                               # the third behind, rising to a crown of thorns over the stone
            anchors += [(-hx * 0.30, 0.0050 * s, cz - hz * 1.00), (-hx * 0.90, 0.0060 * s, cz + hz * 0.10), (-hx * 0.40, 0.0060 * s, cz + hz * 1.18),
                        (hx * 0.30, 0.0050 * s, cz + hz * 1.30), (hx * 0.62, 0.0040 * s, cz + hz * 1.20)]
        pts = K.curve_points(anchors, 44)
        thorny_stem(stems, pts, 0.0024 * s, iron, iron, gold, thorns, 0.0068 * s, side, tier >= 3)
    drop = P.piece("glass", 2.5)
    F.ball(drop, (0.0, -0.0046 * s, cz - hz - 0.0050 * s), 0.0040 * s, glass, seg=14, rows=8, squash=1.30)
    if tier >= 2:
        roses = P.piece("roses", 30.0)
        mat = _glow_accent(P, 0.9) if tier >= 4 else petal
        rose(P, roses, (0.0, -r_top * 1.45, top + 0.024 * s), 0.0120 * s, mat)
        leaves = P.piece("rose-leaves", 30.0)
        for side in (-1, 1):
            leaf = [(0, 0), (side * 0.007 * s, 0.0040 * s), (side * 0.017 * s, 0.0010 * s), (side * 0.008 * s, -0.0034 * s)]
            F.plate_xz(leaves, leaf, 0.0014 * s, 0.0004 * s, iron, at=(side * 0.0070 * s, top + 0.016 * s), y=-r_top * 1.20)
        if tier >= 3:
            for side in (-1, 1):
                rose(P, roses, (side * hx * 1.30, -0.0060 * s, cz - hz * 0.20), 0.0068 * s, mat)
            drops = P.piece("blood", 2.5)
            for x, z in ((0.0045, 0.030), (-0.0055, 0.019)):
                F.ball(drops, (x * s, -r_top * 1.45 - 0.0080 * s, top + z * s), 0.0016 * s, glass, seg=10, rows=6, squash=1.3)


def _glow_accent(P, strength):
    name = f"{P.key}/rose-glow"
    if name not in K.MATERIALS:
        lit, shadow = F.STYLE[P.maker]["accent"]
        material(name, F._toward(lit, "#ff8090", 0.35), lit, band=0.30, glow=("#ff2a3a", strength))
    return name


SETTINGS["vampiric"] = vampiric_setting


# ------------------------------------------------------------------------------------------------ Elven
def leaf_outline(length, wide, n=14):
    """A pointed oval leaf standing on z = 0, its tip at `length`."""
    right = [(wide * math.sin(math.pi * (i / n) ** 0.80) ** 0.85, length * i / n) for i in range(n + 1)]
    return right + [(-x, z) for x, z in reversed(right[1:-1])]


def elven_wood(P):
    name = f"{P.key}/living-wood"
    if name not in K.MATERIALS:
        material(name, "#ece4cf", "#b3a68a", band=0.30)
    return name


def elven_setting(P, spec, stone, grade, size):
    """Elven: two pale branches rise from a sleeve and cup the stone like hands, a leaf behind it and two at its foot
    (plain leaf shapes). The ladder as Elven's weapons': the living vine wound up the sleeve and veins in the leaf;
    gilding, gold leaves at the foot; leaves and tendrils sprouting from the branches; gold leaf wings and glowing
    blossoms at the branches' tips."""
    tier = P.tier
    top, r_top, s, hx, hz, cz = _frame(spec, stone, size, 0.050)
    wood, green, gold = elven_wood(P), P.m("accent"), P.m("trim")
    sleeve = P.piece("sleeve", 30.0)
    F.rod(sleeve, [(top - 0.022 * s, r_top * 1.02), (top - 0.018 * s, r_top * 1.16), (top + 0.020 * s, r_top * 1.10), (top + 0.034 * s, r_top * 0.86)],
          gold if tier >= 2 else wood)
    veins = P.piece("veins", 30.0) if tier >= 1 else None
    base_z = cz - hz * 0.70
    for k, (ang, L, W, y) in enumerate(((0.0, hz * 2.30 + 0.020 * s, hx * 0.82, 0.0060), (-38.0, hz * 1.95 + 0.012 * s, hx * 0.66, 0.0080),
                                         (38.0, hz * 1.95 + 0.012 * s, hx * 0.66, 0.0080))):
        m = MOVE(0.0, 0.0, base_z) @ ROT("Y", ang)
        outline = K.rounded(leaf_outline(L, W, n=16), 0.0012 * s, steps=3)
        F.plate_xz(P.piece(f"leaf-back{k}", 2.5), outline, 0.0026 * s, 0.0008 * s, green, y=y * s, matrix=m)
        face = (y - 0.0014) * s
        if veins is not None:                           # its veins
            F.strip_on(veins, [tuple(m @ Vector((0.0, face, L * u))) for u in (0.04, 0.5, 0.95)], 0.0006 * s, 0.0004 * s, P.m("wrap"))
            for j in range(1, 5):
                for side in (-1, 1):
                    zb = L * j / 5.4
                    w = W * 0.90 * math.sin(math.pi * (j / 5.4) ** 0.8)
                    F.strip_on(veins, [tuple(m @ Vector((side * 0.0009 * s, face, zb))), tuple(m @ Vector((side * w, face, zb + L * 0.09)))],
                               0.0004 * s, 0.0003 * s, P.m("wrap"))
        if tier >= 2:                                   # the leaves' rims gilded: a wire up each side, short of the tip
            rim = P.piece(f"leaf-rim{k}", 30.0)
            for side in (-1, 1):
                pts = [tuple(m @ Vector((side * W * 0.94 * math.sin(math.pi * u ** 0.80) ** 0.85, face - 0.0002 * s, L * u)))
                       for u in [0.04 + 0.90 * i / 23 for i in range(24)]]
                K.tube(rim, pts, 0.0008 * s, seg=6, mat=gold, caps=True)
    stones = P.piece("stone", 2.5)
    make_stone(P, stones, stone, grade, size, (0.0, -0.0010, cz))
    branches = P.piece("branches", 30.0)
    tips = []
    for side in (-1, 1):
        anchors = [(side * r_top * 0.7, 0.0, top + 0.026 * s), (side * hx * 0.95, -0.0010 * s, cz - hz * 0.92), (side * hx * 1.26, -0.0026 * s, cz - hz * 0.10),
                   (side * hx * 1.04, -0.0050 * s, cz + hz * 0.62), (side * hx * 0.56, -0.0066 * s, cz + hz * 0.94)]
        pts = [Vector(q) for q in K.curve_points(anchors, 30)]
        el.vine(branches, pts, 0.0030 * s, wood, taper=0.55, seg=8)
        tips.append(pts)
        if tier >= 3:                                  # leaves and a tendril sprout from it
            sprout = P.piece(f"sprouts{side}", 30.0)
            for i in (11, 19):
                el.sprout(sprout, pts, i, 0.0100 * s, 0.0040 * s, green, way=side, out=Vector((side, -0.4, 0.0)), curl=0.30)
            p = Vector(pts[16])
            curl = [tuple(p + Vector((side * (0.004 + 0.006 * math.sin(t * 2.8)) * s, -0.0010 * s, (0.008 * t + 0.004 * (1 - math.cos(t * 2.8))) * s)))
                    for t in [i / 10 for i in range(11)]]
            el.vine(sprout, curl, 0.0010 * s, green, taper=0.7, seg=6)
    feet = P.piece("foot-leaves", 30.0)
    for side in (-1, 1):
        el.leaf_piece(feet, (side * r_top * 0.5, -r_top * 1.0, top + 0.024 * s), (side * 0.9, 0.0, 0.45), (0, -1, 0), 0.016 * s, 0.0055 * s,
                      gold if tier >= 2 else green, curl=0.15, rows=8)
    if tier >= 1:                                      # the living vine up the sleeve
        vine = P.piece("vine", 30.0)
        pts = el.helix(top - 0.016 * s, top + 0.026 * s, 1.5, r_top * 1.16, phase=0.6, per_turn=16)
        el.vine(vine, pts, 0.0011 * s, green, taper=0.5)
    if tier >= 4:                                      # gold leaf wings and glowing blossoms
        wings = P.piece("wings", 30.0)
        for side in (-1, 1):
            for k, (ang, ln) in enumerate(((52, 0.050), (30, 0.040), (72, 0.034))):
                a = math.radians(ang)
                el.leaf_piece(wings, (side * hx * 0.7, 0.0060 * s, cz - hz * 0.2), (side * math.sin(a), 0.0, math.cos(a)), (0, -1, 0), ln * s,
                              0.0090 * s, gold, curl=-0.10, rows=9, both=True)
        petals, hearts = P.piece("blossoms", 30.0), P.piece("blossom-hearts")
        for pts in tips:
            el.blossom(P, petals, hearts, pts[-1], (0, -1, 0.2), 0.0072 * s, count=5)


SETTINGS["elven"] = elven_setting


# ------------------------------------------------------------------------------------------------ Hellmade
def hellmade_setting(P, spec, stone, grade, size):
    """Hellmade: a gold collar, an oxblood cup and two black horns curving up round the stone. The ladder as
    Hellmade's weapons': gold wire and rims; the ruby in its gold lozenge under the stone; a second pair of horns;
    a crown of gold flames behind the stone, their hearts alight."""
    tier = P.tier
    top, r_top, s, hx, hz, cz = _frame(spec, stone, size, 0.046)
    gold, blood, horn_m = P.m("trim"), P.m("dark"), P.m("accent")
    collar = P.piece("collar", 30.0)
    F.rod(collar, [(top - 0.020 * s, r_top * 1.04), (top - 0.016 * s, r_top * 1.26), (top - 0.004 * s, r_top * 1.26), (top, r_top * 1.0),
                   (top + 0.026 * s, r_top * 0.92), (top + 0.036 * s, r_top * 1.25), (top + 0.042 * s, r_top * 1.10)], gold)
    cup = P.piece("cup", 30.0)
    outline = [(hx * 1.18 * math.cos(math.radians(a)), hz * 1.14 * math.sin(math.radians(a))) for a in range(0, 360, 10)]
    F.plate_xz(cup, outline, 0.0050 * s, 0.0012 * s, blood, at=(0.0, cz), y=0.0030 * s)
    if tier >= 1:
        rims = P.piece("rims", 30.0)
        pts = [(x, 0.0030 * s - 0.0026 * s, cz + z) for x, z in outline + outline[:1]]
        K.tube(rims, _dense(pts, 0.0015 * s), 0.0010 * s, seg=6, mat=gold, caps=False)
        hm.wire_rings(P.piece("wire", 30.0), gold, [top + 0.006 * s, top + 0.016 * s], r_top * 0.98, r_top * 0.98)
    stones = P.piece("stone", 2.5)
    make_stone(P, stones, stone, grade, size, (0.0, -0.0010, cz))
    horns = P.piece("horns", 30.0)
    for side in (-1, 1):                               # a horn up each side of the stone, its point over it
        anchors = [(side * hx * 0.70, -0.0010 * s, cz - hz * 0.92), (side * hx * 1.32, -0.0024 * s, cz - hz * 0.30), (side * hx * 1.36, -0.0034 * s, cz + hz * 0.45),
                   (side * hx * 0.96, -0.0048 * s, cz + hz * 1.06), (side * hx * 0.40, -0.0058 * s, cz + hz * 1.22)]
        pts = K.curve_points(anchors, 30)
        K.tube(horns, pts, [0.0050 * s * (1 - i / 29) ** 0.75 + 0.0003 * s for i in range(30)], seg=10, mat=horn_m)
    if tier >= 3:                                      # a second pair, a bull's, from the collar
        for side in (-1, 1):
            anchors = [(side * r_top * 0.9, -0.0004 * s, top + 0.030 * s), (side * (r_top + 0.012 * s), -0.0010 * s, top + 0.026 * s),
                       (side * (hx * 1.30 + 0.010 * s), -0.0010 * s, top + 0.036 * s), (side * (hx * 1.55 + 0.012 * s), -0.0008 * s, cz - hz * 0.40)]
            pts = K.curve_points(anchors, 24)
            K.tube(horns, pts, [0.0042 * s * (1 - i / 23) ** 0.75 + 0.0003 * s for i in range(24)], seg=10, mat=horn_m)
    if tier >= 2:
        seats, rubies = P.piece("ruby-seat", 30.0), P.piece("ruby", 2.5)
        hm.set_ruby(P, seats, rubies, (0.0, top + 0.031 * s), 0.0110 * s, 0.0170 * s, r_top * 1.05, faces=(-1,))
    if tier >= 4:
        flames, hearts = P.piece("flames", 30.0), P.piece("flame-hearts")
        yb = 0.0062 * s                                # behind the stone, a crown of five
        for k, (x, lean, tall) in enumerate(((0.0, 0.0, 0.040), (-0.66, -0.18, 0.034), (0.66, 0.18, 0.034), (-1.16, -0.36, 0.026), (1.16, 0.36, 0.026))):
            at = (x * hx, cz + hz * 0.30 - abs(x) * hz * 0.50)
            tall += hz * 1.05 / s
            F.plate_xz(flames, hm.flame(tall * s, 0.0130 * s, lean), 0.0030 * s, 0.0007 * s, P.m("trim"), at=at, y=yb)
            F.plate_xz(hearts, hm.flame(tall * s * 0.58, 0.0130 * s * 0.46, lean), 0.0010 * s, 0.0003 * s, P.m("rune"), at=(at[0], at[1] + tall * s * 0.06),
                       y=yb - 0.0020 * s)


SETTINGS["hellmade"] = hellmade_setting


# ------------------------------------------------------------------------------------------------ Abyss
def abyss_setting(P, spec, stone, grade, size):
    """Abyss: jagged and hungry: a jagged star behind the stone, hooked claws closing on it from below like a maw, a
    fang under it, a short collar cut in a jagged rim. The ladder as Abyss' weapons': a ring of thorns round the
    collar; violet metal, the rim in teeth and the eye upright on the collar; thorns of bone on the claws; fissures of
    light in the star."""
    tier = P.tier
    top, r_top, s, hx, hz, cz = _frame(spec, stone, size, 0.036)
    metal = P.m("trim") if tier >= 2 else P.m("steel")
    dark = P.m("dark")
    collar = P.piece("collar", 30.0)
    F.rod(collar, [(top - 0.018 * s, r_top * 1.04), (top - 0.012 * s, r_top * 1.22), (top + 0.008 * s, r_top * 1.02), (top + 0.026 * s, r_top * 1.08),
                   (top + 0.032 * s, r_top * 1.30)], metal)
    ab.toothed(P.piece("rim", 30.0), top + 0.031 * s, r_top * 1.28, metal, way=1, points=7 if tier < 2 else 9, low=0.0030 * s,
               high=(0.0070 if tier < 2 else 0.0100) * s)
    back = P.piece("star", 30.0)
    R = max(hx, hz) * 1.45
    F.plate_xz(back, ab.star(R, points=9, inner=0.68, seed=1), 0.0040 * s, 0.0010 * s, dark, at=(0.0, cz), y=0.0040 * s)
    stones = P.piece("stone", 2.5)
    make_stone(P, stones, stone, grade, size, (0.0, -0.0010, cz))
    claws = P.piece("claws", 30.0)
    for side in (-1, 1):                                  # two long claws up the sides, hooked over the stone; two short below
        ab.put_thorn(claws, (side * hx * 1.10, cz - hz * 0.82), side * 4.0, hz * 1.78, 0.0034 * s, metal, hook=0.36, wide=0.26,
                     y=-(0.60 * size + 0.0020 * s), flip=side > 0)
        ab.put_thorn(claws, (side * hx * 0.62, cz - hz * 0.98), side * 62.0, hz * 0.95, 0.0030 * s, metal, hook=0.30, wide=0.44, y=-0.0028 * s,
                     flip=side < 0)
    fang = P.piece("fang", 30.0)
    F.spike(fang, (0.0, -0.0040 * s, cz - hz * 0.80), (0.0, -0.3, -1.0), 0.0036 * s, 0.0110 * s, metal, seg=8)
    if tier >= 1:
        ab.thorn_ring(P.piece("thorns", 30.0), top + 0.008 * s, r_top * 0.98, 7, 0.0075 * s, metal, lean=50.0)
    if tier >= 2:
        ab.eye(P, P.piece("eye-seat", 30.0), P.piece("eye", 2.5), P.piece("eye-slit", 30.0), (0.0, top + 0.018 * s), 0.0150 * s, r_top * 1.02,
               turn=90.0, faces=(-1,))
    if tier >= 3:                                         # thorns of bone on the long claws
        bone = P.piece("bone-thorns", 30.0)
        for side in (-1, 1):
            for u in (0.30, 0.55):
                ab.put_thorn(bone, (side * (hx * 1.24 + 0.002 * s), cz - hz * 0.82 + hz * 1.80 * u), side * 70.0, 0.0080 * s, 0.0022 * s, P.m("accent"),
                             hook=0.25, y=-(0.60 * size + 0.0020 * s), flip=side < 0)
    if tier >= 4:                                         # fissures of light in the star
        grounds, lights = P.piece("fissure-ground"), P.piece("fissures")
        for k in range(5):
            a = math.pi / 2 + 2 * math.pi * (k + 0.5) / 5
            a0 = (math.cos(a) * max(hx, hz) * 1.02, math.sin(a) * max(hx, hz) * 1.02)
            a1 = (math.cos(a) * R * 0.90, math.sin(a) * R * 0.90)
            path = ab.crack(a0, a1, kinks=3, amp=0.0016 * s)
            pts = [(x, 0.0040 * s - 0.0022 * s, cz + z) for x, z in path]
            K.tube(grounds, _dense(pts, 0.0010 * s), 0.0012 * s, seg=6, mat=dark, reference=(0, 1, 0), flat=0.4)
            K.tube(lights, F.proud_ends(_dense([(x, y - 0.0004 * s, z) for x, y, z in pts], 0.0010 * s)), 0.0006 * s, seg=6, mat=P.m("rune"),
                   reference=(0, 1, 0), flat=0.5)   # its ends out of the ground's (GM3 step 18)


SETTINGS["abyss"] = abyss_setting


# ------------------------------------------------------------------------------------------------ the handles
# Every handle: its shaft in its own material, tapering from the grip to the head; the grip wound; the script's span
# left clear on the front and the back; each maker's fittings at the butt, the grip's ends and under the head, in its
# weapons' ladder.
def _zones(spec):
    top, butt = spec["top"], spec["butt"]
    g0, g1 = spec["grip"]
    z0, z1 = spec["ins"]
    k = 0.55 if spec["wand"] else 1.0          # a wand's fittings are smaller
    return top, butt, g0, g1, z0, z1, k


def _shaft(P, spec, seg=30, stations=None):
    top, butt, g0, g1, z0, z1, k = _zones(spec)
    st = stations or [(butt, spec["r"] * 0.94), (butt + 0.02 * k, spec["r"]), (g1, spec["r"]), ((g1 + top) / 2, radius_at(spec, (g1 + top) / 2)),
                      (top - 0.002, spec["r_top"])]
    F.rod(P.piece("shaft", 30.0), st, P.m("body"), seg=seg)


def church_handle(P, spec):
    """The Church's: the shaft in its material, a navy wrap under the hand between gold rims, zigzag gold bands (the
    bolt) at the grip's ends and under the head. Q50: uncommon more zigzag bands; rare a small storm stone over the
    hand; epic the bands' light faint blue; legendary the bands glow."""
    tier = P.tier
    top, butt, g0, g1, z0, z1, k = _zones(spec)
    r = spec["r"]
    _shaft(P, spec)
    F.grip(P.piece("wrap", 22.0), g1 - g0, r + 0.0016 * k, r + 0.0016 * k, P.m("wrap"), top=g1, turns=max(4, round((g1 - g0) / (0.016 * k))), barrel=0.03,
           slant=0.10)
    gold = P.m("trim")
    zig = P.m("rune") if tier >= 4 else _faint(P, "rune", 0.40) if tier == 3 else gold
    rims = P.piece("rims", 30.0)
    for z in (g1 + 0.004 * k, g0 - 0.004 * k):
        F.ring_band(rims, z, r + 0.0010 * k, r + 0.0010 * k, 0.0050 * k, gold, seg=32, bulge=0.0010 * k)
    F.ring_band(rims, butt + 0.012 * k, r * 0.96 + 0.0010 * k, r * 0.96 + 0.0010 * k, 0.0150 * k, gold, seg=32, bulge=0.0012 * k)
    bands = P.piece("bolts", 30.0)
    places = [(top - 0.030 * k, spec["r_top"]), (g0 - 0.016 * k, r)]
    if tier >= 1:
        places += [(top - 0.046 * k, radius_at(spec, top - 0.046 * k)), (g1 + 0.016 * k, r)]
    for z, rr in places:
        zig_band(bands, z, rr + 0.0007 * k, 0.0030 * k, 6, zig, 0.0009 * k)
    if tier >= 2:
        gem = P.piece("storm-stone", 2.5)
        K.gem(gem, (0.0, -(r + 0.0014 * k), g1 + 0.030 * k), 0.0040 * k, facets=8, mat=P.m("gem"), axis_matrix=ROT("X", 90), back=True, height=0.45,
              table=0.55)
        F.plate_xz(P.piece("storm-seat", 30.0), [(0.0060 * k * math.cos(math.radians(a)), 0.0075 * k * math.sin(math.radians(a))) for a in range(0, 360, 20)],
                   0.0016 * k, 0.0005 * k, gold, at=(0.0, g1 + 0.030 * k), y=-(r - 0.0002))


HANDLES["church-of-talos"] = church_handle


C8 = 1.0 / math.cos(math.pi / 8)


def _octagon_surface(spec, x, z):
    f = radius_at(spec, z) * 0.98
    return min(f, (f - abs(x) * 0.7071) / 0.7071)


def dwarven_handle(P, spec):
    """Dwarven: an eight-sided shaft, a banded leather sleeve under the hand, a block at the butt. Its weapons' ladder:
    iron ferrules and straps under the head; bronze, square garnets in the sleeve's ends; battlements under the head;
    the hold's badge over the hand, its stone alight."""
    tier = P.tier
    top, butt, g0, g1, z0, z1, k = _zones(spec)
    r = spec["r"]
    f = r * 0.98
    fit = P.m("metal") if tier < 2 else P.m("trim")
    piece = P.piece("shaft", 30.0)
    dw._eight(piece, [(butt + 0.010 * k, f * 0.98), (g1, f), ((g1 + top) / 2, radius_at(spec, (g1 + top) / 2) * 0.98), (top - 0.002, spec["r_top"] * 0.98)],
              P.m("body"), 1.0, turn=0.0)
    sleeve = P.piece("sleeve", 30.0)
    dw._eight(sleeve, [(g1, f + 0.0004), (g1 - 0.004 * k, f + 0.0018 * k), (g0 + 0.004 * k, f + 0.0018 * k), (g0, f + 0.0004)], P.m("wrap"), 1.0, turn=0.0)
    ridges = P.piece("ridges", 30.0)
    n = max(1, round((g1 - g0) / (0.042 * k)) - 1)
    for i in range(n):
        dw._eight_band(ridges, g1 - (g1 - g0) * (i + 1) / (n + 1), f + 0.0018 * k, 0.0090 * k, 0.0020 * k, P.m("wrap"))
    butt_block = P.piece("butt", 30.0)
    dw._eight(butt_block, [(butt - 0.002, f * 1.10), (butt + 0.018 * k, f * 1.10)], fit, 1.0, turn=0.0)
    if tier >= 1:
        im = P.piece("ferrules", 30.0)
        for z in (g1 + 0.004 * k, g0 - 0.004 * k, top - 0.010 * k):
            dw._eight_band(im, z, radius_at(spec, z) * 0.98 + 0.0006, 0.0100 * k, 0.0034 * k, fit)
    if tier >= 2:
        gar = P.piece("garnets", 2.5)
        for z in (g1 - 0.010 * k, g0 + 0.010 * k):
            for face in (-1, 1):
                K.gem(gar, (0.0, face * (f + 0.0020 * k), z), 0.0036 * k, facets=4, mat=P.m("gem"), axis_matrix=ROT("X", -90 * face), back=False,
                      height=0.5, table=0.45, turn=math.pi / 4)
    if tier >= 3:
        rr = spec["r_top"] * 1.18
        dw._merlons(P.piece("battlements", 30.0), rr, top - 0.030 * k, 0.0080 * k, 0.0060 * k, 0.0040 * k, 8, fit)
        dw._eight_band(P.piece("wall", 30.0), top - 0.026 * k, spec["r_top"] * 0.98, 0.0100 * k, 0.0040 * k, fit)
    if tier >= 4:
        dw.hold_badge(P, 0.0110 * k, 0.0030 * k, f + 0.0024 * k, (0.0, g1 + 0.024 * k))


HANDLES["dwarven"] = dwarven_handle
SURFACE["dwarven"] = _octagon_surface


def elven_handle(P, spec):
    """Elven: a stem thinning to the head, a smooth leather sleeve under the hand, a bud at the butt. Its weapons'
    ladder: the living vine wound round the sleeve's ends; collars gilded and a gold leaf down each face under the
    head; leaves sprouting from the vine; blossoms."""
    tier = P.tier
    top, butt, g0, g1, z0, z1, k = _zones(spec)
    r = spec["r"]
    _shaft(P, spec, stations=[(butt + 0.004, r * 0.80), (butt + 0.03 * k, r * 0.96), (g1, r), ((g1 + top) / 2, radius_at(spec, (g1 + top) / 2) * 0.96),
                              (top - 0.002, spec["r_top"])])
    F.rod(P.piece("sleeve", 22.0), [(g0, r + 0.0004), (g0 + 0.004 * k, r + 0.0016 * k), (g1 - 0.004 * k, r + 0.0016 * k), (g1, r + 0.0004)], P.m("wrap"))
    fit = P.m("trim") if tier >= 2 else P.m("accent")
    col = P.piece("collars", 30.0)
    for z in (g1 + 0.003 * k, g0 - 0.003 * k):
        F.ring_band(col, z, r + 0.0008 * k, r + 0.0008 * k, 0.0060 * k, fit, seg=32, bulge=0.0010 * k)
    F.rod(P.piece("butt", 30.0), [(butt - 0.004 * k, r * 0.50), (butt, r * 0.96), (butt + 0.012 * k, r * 1.06), (butt + 0.018 * k, r * 0.96)], fit)
    if tier >= 1:
        vine = P.piece("vine", 30.0)
        for a0, a1 in ((g1 + 0.006 * k, g1 + 0.060 * k), (max(g0 - 0.050 * k, butt + 0.022 * k), g0 - 0.006 * k)):
            if a1 - a0 < 0.008:
                continue
            pts = [Vector(q) for q in el.helix(a0, a1, 1.3, r * 1.04 + 0.0010 * k, phase=0.4, per_turn=16)]
            el.vine(vine, pts, 0.0011 * k, P.m("accent"), taper=0.5)
            if tier >= 3:
                for i in (6, 14):
                    el.sprout(vine, pts, i, 0.0110 * k, 0.0042 * k, P.m("accent"), way=1, curl=0.30)
    if tier >= 2:
        lf = P.piece("gold-leaves", 30.0)
        for face in (-1, 1):
            el.leaf_piece(lf, (0.0, face * spec["r_top"] * 1.0, top - 0.010 * k), (0, 0, -1), (0, face, 0), 0.034 * k, 0.0050 * k, P.m("trim"), curl=0.0,
                          rows=8)
    if tier >= 4:
        petals, hearts = P.piece("blossoms", 30.0), P.piece("blossom-hearts")
        for z, a in ((g1 + 0.040 * k, 0.6), (g0 - 0.030 * k, 2.6)):
            c = Vector((r * 1.15 * math.cos(a), -abs(r * 1.15 * math.sin(a)), z))
            el.blossom(P, petals, hearts, c, (math.cos(a), -abs(math.sin(a)), 0.2), 0.0075 * k, count=5)


HANDLES["elven"] = elven_handle


def hearthforge_handle(P, spec):
    """Hearthforge: a straight shaft, braided under the hand, steel collars. Its weapons' ladder: copper and three
    copper bands under the head; the ember over the hand; collars cut in tongues of flame; embers in the braid's
    diamonds."""
    tier = P.tier
    top, butt, g0, g1, z0, z1, k = _zones(spec)
    r = spec["r"]
    _shaft(P, spec)

    def core(z):
        return r, r
    crossings = max(4, round((g1 - g0) / (0.024 * k)))
    windows = hf.braid(P.piece("braid", 30.0), g1, g1 - g0, core, P.m("wrap"), crossings, wide=0.0058 * k)
    fitting = P.m("steel") if tier < 1 else P.m("trim")
    collars = P.piece("collars", 30.0)
    for z in (g1 + 0.0040 * k, g0 - 0.0040 * k):
        ab.band(collars, z, r + 0.0008 * k, 0.0090 * k, fitting, out=0.0036 * k)
    ab.band(collars, butt + 0.010 * k, r * 0.96, 0.0160 * k, fitting, out=0.0030 * k)
    if tier >= 1:
        bands = P.piece("bands", 30.0)
        for i in range(3):
            z = top - 0.016 * k - 0.0140 * k * i
            ab.band(bands, z, radius_at(spec, z) - 0.0002, 0.0055 * k, P.m("trim"), out=0.0024 * k)
    if tier >= 2:
        hf.ember(P, P.piece("ember-seat"), P.piece("ember"), (0.0, g1 + 0.0270 * k), min(0.0046 * k, r * 0.32), r - 0.0004)
    if tier >= 3:
        tongues = P.piece("tongues", 30.0)
        rr = r + 0.0044 * k
        hf.tongued(tongues, g1 - 0.0040 * k, rr, P.m("trim"), way=-1, count=8)
        hf.tongued(tongues, g0 + 0.0040 * k, rr, P.m("trim"), way=1, count=8)
    if tier >= 4:
        lights = P.piece("embers")
        step = (g1 - g0) / crossings
        for z in windows:
            for f in (-1, 1):
                F.plate_xz(lights, hm.lozenge(r * 0.66, step * 0.46), 0.0012 * k, 0.0003 * k, P.m("rune"), at=(0.0, z), y=f * (r + 0.0002))


HANDLES["hearthforge"] = hearthforge_handle


def hellmade_handle(P, spec):
    """Hellmade: a turned shaft with beads, oxblood leather under the hand. Its weapons' ladder: gold ferrules and
    wire on the leather; the ruby in its gold lozenge over the hand; a pair of horns over the hand; a crown of flames
    under the head."""
    tier = P.tier
    top, butt, g0, g1, z0, z1, k = _zones(spec)
    r = spec["r"]
    st = [(butt, r * 0.94), (butt + 0.02 * k, r)]
    for z in (butt + 0.040 * k, g1 + 0.020 * k):
        st += [(z - 0.0115 * k, r), (z - 0.0075 * k, r * 1.11), (z - 0.0036 * k, r * 1.02), (z + 0.0036 * k, r * 1.02), (z + 0.0075 * k, r * 1.11),
               (z + 0.0115 * k, r)]
    st += [((g1 + top) / 2, radius_at(spec, (g1 + top) / 2)), (top - 0.002, spec["r_top"])]
    F.rod(P.piece("shaft", 30.0), st, P.m("body"))
    F.grip(P.piece("wrap", 22.0), g1 - g0, r + 0.0017 * k, r + 0.0017 * k, P.m("wrap"), top=g1, turns=max(5, round((g1 - g0) / (0.0150 * k))), barrel=0.03,
           slant=0.10)
    trim = P.m("trim")
    if tier >= 1:
        fer = P.piece("ferrules", 30.0)
        for z in (g1 + 0.004 * k, g0 - 0.004 * k):
            ab.band(fer, z, r + 0.0008 * k, 0.0100 * k, trim)
        hm.wire_rings(P.piece("wire", 30.0), trim, [g1 - (g1 - g0) * (i + 1) / 4 for i in range(3)], r + 0.0027 * k, r + 0.0027 * k)
    if tier >= 2:
        hm.set_ruby(P, P.piece("ruby-seat"), P.piece("ruby"), (0.0, g1 + 0.0420 * k), 0.0135 * k, 0.0230 * k, r - 0.0006)
    if tier >= 3:
        hm.horn_pair(P.piece("horns", 30.0), P.m("accent"), g1 + 0.0100 * k, r - 0.0030 * k, 0.0150 * k, 0.0460 * k, 0.0115 * k, max(r * 0.70, 0.0060))
    if tier >= 4:
        hm.round_flames(P, "flames", top - 0.040 * k, radius_at(spec, top - 0.040 * k), 1.0, 0.026 * k, 0.012 * k)


HANDLES["hellmade"] = hellmade_handle
