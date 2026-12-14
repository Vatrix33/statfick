# GM3 step 9 (the manager's): the forged weapons' parts. The shared kit: materials by role, a part being made at a
# rarity step, and the plain builders the makers' styles use (blades, leaves, grips, bands, wheels, rods, axe blades,
# blocks, balls). Runs inside Blender.
#
# The builders' frame: Z along the weapon toward its point or head, X the edge's way, Y across the flat (the viewer at
# -Y). The game's item frame (origin the grip, Y to the point, Z the edge, X across the flat) is a fixed turn at export.
import math
import os
import sys

from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import itemkit as K   # noqa: E402
from itemkit import IM, MOVE, ROT, Curve1, material, smoothstep  # noqa: E402,F401

# How far a face laid over another stands out of it, along its normal (GM3 step 18): two faces in one plane leave which
# of them shows to the renderer, and Blender's and the engine's choices differ.
PROUD = 0.0002


def proud_ends(pts, by=PROUD):
    """A path [(x, y, z)] with its two ends carried `by` further along it: a tube along it ends out of the end faces of
    one along the same path (a light laid in its groove)."""
    a, b, y, z = (Vector(p) for p in (pts[0], pts[1], pts[-1], pts[-2]))
    return [tuple(a + (a - b).normalized() * by)] + [tuple(p) for p in pts[1:-1]] + [tuple(y + (y - z).normalized() * by)]

# ------------------------------------------------------------------------------------------------ materials
# Tones as the anime look wants them: lit, shadow, the hard highlight, the lighter tone of a ground edge, and for a
# glowing material its glow and the colour of its lit channels.
METALS = {
    "iron": dict(lit="#c3cad3", shadow="#8690a6", shine="#eef3f8", edge=("#d9dfe6", "#9ea8bb")),
    "steel": dict(lit="#d5dce5", shadow="#96a2b9", shine="#ffffff", edge=("#eaeff4", "#b0bacd")),
    "damascus-steel": dict(lit="#dbe2ea", shadow="#9aa6be", shine="#ffffff", edge=("#f0f4f8", "#b6c0d3")),
    "blacksteel": dict(lit="#5d6577", shadow="#323746", shine="#b4c0d6", edge=("#8c96ab", "#4d5567")),
    "gold-manyullin-alloy": dict(lit="#f2cd6c", shadow="#bb873c", shine="#fff5cc", edge=("#fbe29a", "#d2a04e")),
    "vulcan-alloy": dict(lit="#e9824c", shadow="#a8462c", shine="#ffe0b4", edge=("#ffae78", "#c8603a"), glow=("#ff8a3d", 1.0),
                         channel="#ffe08a"),
    "star-metal": dict(lit="#e9f0ff", shadow="#a6b6de", shine="#ffffff", edge=("#ffffff", "#c3d0ee"), glow=("#bcd4ff", 1.0),
                       channel="#ffffff"),
    "lumium": dict(lit="#f3f5f4", shadow="#b9c2cf", shine="#ffffff", edge=("#ffffff", "#d0d8e2"), glow=("#fff0b8", 0.8),
                   channel="#fff6cf"),
    "dwarven-steel": dict(lit="#d6cfbd", shadow="#8f8775", shine="#f6f1e4", edge=("#e6e0d0", "#a39b88")),
    "moonstone": dict(lit="#dde6f3", shadow="#97a7c4", shine="#ffffff", edge=("#eef3fa", "#b2c0d8"), glow=("#dfe8ff", 0.6),
                      channel="#f4f8ff"),
    "mythilium": dict(lit="#b6ece4", shadow="#5f9f97", shine="#f0fffb", edge=("#d6f8f2", "#7cb8b0"), glow=("#bffff0", 0.9),
                      channel="#e8fffa"),
    "scrap-metal": dict(lit="#a89488", shadow="#66534a", shine="#dcd0c6", edge=("#c2b2a6", "#7a665c")),
    "abyssal-iron": dict(lit="#5b5470", shadow="#2e2a3e", shine="#a99cd0", edge=("#7e7598", "#423c56")),
    "hellstone": dict(lit="#5a3a3a", shadow="#2b1818", shine="#a8685a", edge=("#7a4a44", "#3c2020"), glow=("#ff5a2a", 1.0),
                      channel="#ffb060"),
}
WOODS = {
    "oakwood": ("#a8774a", "#6e4a30"),
    "reinforced-wood": ("#96693f", "#5f3f29"),
    "boreal-pine": ("#6b7550", "#3f4630"),
    "foundationbark": ("#8f877a", "#5a5349"),
    "elven-birch": ("#f1ecdf", "#bdb4a4"),
    "elven-greatwood": ("#a4b160", "#687338"),
    "quenchwood": ("#6a4c3a", "#3d2a20"),
    "manic-oak": ("#a04a4a", "#602a30"),
    "lifetree-branch": ("#a07a48", "#62462a"),
    "driftwood": ("#b8ad9a", "#7d7262"),
}
THREADS = {
    "hemp-string": ("#e6dcc0", "#b0a488"),
    "sinew-string": ("#d9c9a8", "#a08e70"),
}
STYLE = {   # the makers' trim, gem and wrap (the old game's), as lit and shadow tones
    "roundtable": dict(trim=("#f0cb68", "#b8843a", "#fff4c6"), gem=("#5d94f0", "#2c4f9e", "#eaf3ff", "#7fb0ff"), wrap=("#7d5338", "#4f3226")),
    # pale gold, a green stone, olive leather; the living green of vine and leaf, pale petals, the blossoms' light
    "elven": dict(trim=("#f3e08c", "#bfa652", "#fffbe0"), gem=("#7fd894", "#3e9458", "#f0fff2", "#8fe8a0"), wrap=("#7a8c48", "#4c5a2c"),
                  accent=("#93d46c", "#4d8a42"), bloom=("#fdfff2", "#cfe3b4"), rune=("#e4ff9c", "#74ff52")),
    # gold, a ruby, oxblood leather; the crimson ground under gold, the flames' hearts, black horn
    "hellmade": dict(trim=("#f6cc62", "#bd8a34", "#fff3c0"), gem=("#e2445a", "#96202e", "#ffe6ea", "#ff5a6a"), wrap=("#4a2a2c", "#2a1416"),
                     dark=("#5a1c22", "#33101a"), rune=("#fff0b4", "#ff9a3c"), accent=("#3a2f38", "#1c161e")),
    # bronze, a garnet, dark leather
    "dwarven": dict(trim=("#dc9a52", "#96602e", "#ffe4b4"), gem=("#ea563c", "#98281c", "#ffe9e2", "#ff6a48"), wrap=("#6e4c36", "#402b1f"),
                    dark=("#3a2e2e", "#231a1c"), rune=("#ffc08c", "#ff6a3a")),
    # silver, no stone, dark grey cord; the dark ground under the silver marks; the cold light of its sights
    "boreal-bolt": dict(trim=("#f0f3f6", "#a5aebb", "#ffffff"), wrap=("#4d5059", "#2c2e35"), dark=("#3c3f48", "#24262c"),
                        rune=("#c4ecff", "#86d2ff")),
    # dark violet metal, a violet eye stone, black-violet leather; bone for its fangs; the dark of its fissures and their light
    "abyss": dict(trim=("#7c56ab", "#462d68", "#cfb3f6"), gem=("#a06aff", "#5630b4", "#efe4ff", "#b088ff"), wrap=("#3d2c49", "#22172c"),
                  dark=("#2b2034", "#18111f"), rune=("#ecd9ff", "#a66bff"), accent=("#efe7d6", "#b5a78d")),
    # copper, an ember stone, dark brown cord; the soot-dark ground of its burning lines and their glow
    # rusty iron for nails and scrap, hemp rope, a faded red rag, soot; fangs of bone, a dark feather, a noble's silk and
    # gold; the looted charm's pale green light (no stone)
    "outlaw": dict(trim=("#8d857a", "#56504a", "#cfc8bc"), wrap=("#c6ab7b", "#8c7350"), accent=("#97463a", "#5e2a22"), dark=("#2e2622", "#1b1614"),
                   rune=("#e4ffd8", "#78ff9e"), bone=("#efe6d0", "#b9a888"), feather=("#4d4038", "#2e2620"), silk=("#5a63cf", "#363c8c"),
                   finery=("#f4c860", "#b08a30", "#fff2c0")),
    "hearthforge": dict(trim=("#cf8450", "#8f5230", "#ffd6ae"), gem=("#ff8a3a", "#b9501a", "#fff0d8", "#ff9a4a"), wrap=("#3a2418", "#21140d"),
                        dark=("#33190f", "#1c0d08"), rune=("#ffe2a8", "#ff7a22"), accent=("#ece2c8", "#b9ab8c")),
}
# The casters' makers (GM3 Q45-Q47, 2026-12-11): the Institute's pale blue silver, slate cord and the ticks' cold light;
# the Church's storm gold, deep navy and a storm-blue stone; Vampiric's old gold, black iron, wine-black, rose red.
STYLE.update({
    "institute-of-magic": dict(trim=("#e2e8f1", "#9ba7bb", "#ffffff"), wrap=("#4a5670", "#2c3446"), dark=("#3a4458", "#232a38"),
                               rune=("#eef6ff", "#a8ccff")),
    "church-of-talos": dict(trim=("#f6da74", "#b8913a", "#fff6cc"), gem=("#8ab4ff", "#3c64c0", "#eef4ff", "#7aa8ff"), wrap=("#3a4462", "#212840"),
                            dark=("#2a3048", "#181c2c"), rune=("#c4dcff", "#6aa6ff")),
    "vampiric": dict(trim=("#e2ba5c", "#a17b2f", "#fff0c0"), gem=("#c8202e", "#700b16", "#ffd0d6", "#ff3040"), wrap=("#3a1420", "#1e0a10"),
                     dark=("#3c363c", "#1d191d"), accent=("#c8303f", "#7a1622"), rune=("#ffd0d6", "#ff2a3a")),
    "plain": dict(trim=("#c3cad3", "#8690a6", "#eef3f8"), wrap=("#6e4c36", "#402b1f")),
})
GEM_GLOW = (0.0, 0.0, 0.0, 0.7, 1.0)      # how strongly the maker's stones glow at each rarity step


def _scaled(colour, by):
    c = colour.lstrip("#")
    return "#" + "".join(f"{min(255, round(int(c[i:i + 2], 16) * by)):02x}" for i in (0, 2, 4))


def _toward(colour, other, share):
    a, b = colour.lstrip("#"), other.lstrip("#")
    return "#" + "".join(f"{round(int(a[i:i + 2], 16) * (1 - share) + int(b[i:i + 2], 16) * share):02x}" for i in (0, 2, 4))


def kind_of(material_id):
    return "metal" if material_id in METALS else "wood" if material_id in WOODS else "thread"


class Part:
    """One part being made: a shape by a maker in a material at a rarity step (0 common .. 4 legendary). Its pieces are
    meshes named `<key>.<piece>`; its materials are roles (`body`, `edge`, `deep`, `inlay`, `trim`, `gem`, `wrap`,
    `steel`, `metal`, `hold`), filled from the part's material and the maker's style."""

    def __init__(self, key, maker, material_id, tier, plain_body=False):
        self.key, self.maker, self.material_id, self.tier = key, maker, material_id, tier
        self.kind = kind_of(material_id)
        self.plain_body = plain_body          # a blade's flats carry no highlight (its ground edge does)
        self.pieces = []

    def piece(self, name, sharp=28.0):
        im = IM(f"{self.key}.{name}")
        self.pieces.append((im, sharp))
        return im

    def glows(self):
        return self.kind == "metal" and "glow" in METALS[self.material_id]

    def m(self, role):
        name = f"{self.key}/{role}"
        if name in K.MATERIALS:
            return name
        style = STYLE[self.maker]
        iron = METALS["iron"]
        if role in ("body", "edge", "deep") and self.kind == "metal":
            t = METALS[self.material_id]
            if role == "body":
                material(name, t["lit"], t["shadow"], band=0.30, shine=None if self.plain_body else (t["shine"], 0.30, 0.9))
            elif role == "edge":
                material(name, t["edge"][0], t["edge"][1], band=0.30, shine=(t["shine"], 0.30, 0.9))
            elif "glow" in t:
                material(name, t["channel"], t["channel"], band=0.30, glow=t["glow"])
            else:
                material(name, _scaled(t["shadow"], 0.86), _scaled(t["shadow"], 0.70), band=0.30)
        elif role in ("body", "edge", "deep"):
            lit, shadow = WOODS[self.material_id] if self.kind == "wood" else THREADS[self.material_id]
            if role == "body":
                material(name, lit, shadow, band=0.30)
            elif role == "edge":
                material(name, _toward(lit, "#ffffff", 0.22), _toward(shadow, lit, 0.35), band=0.30)
            else:
                material(name, _scaled(shadow, 0.92), _scaled(shadow, 0.72), band=0.30)
        elif role == "inlay":           # a gilded line; a glowing material lights it instead
            if self.glows():
                t = METALS[self.material_id]
                material(name, t["channel"], t["channel"], band=0.30, glow=t["glow"])
            else:
                material(name, style["trim"][0], style["trim"][1], band=0.30, shine=(style["trim"][2], 0.40, 0.40))
        elif role == "trim":
            material(name, style["trim"][0], style["trim"][1], band=0.30, shine=(style["trim"][2], 0.40, 0.40))
        elif role == "gem":
            glow = GEM_GLOW[self.tier]
            material(name, style["gem"][0], style["gem"][1], band=0.22, shine=(style["gem"][2], 0.30, 0.55),
                     glow=(style["gem"][3], glow) if glow else None)
        elif role == "wrap":
            material(name, style["wrap"][0], style["wrap"][1], band=0.30)
        elif role == "steel":           # the plain iron of fittings on a part that is not metal
            material(name, iron["lit"], iron["shadow"], band=0.30, shine=(iron["shine"], 0.30, 0.9))
        elif role == "steel.edge":
            material(name, iron["edge"][0], iron["edge"][1], band=0.30, shine=(iron["shine"], 0.30, 0.9))
        elif role == "metal":           # the part's own material if it is a metal, else plain iron
            return self.m("body") if self.kind == "metal" else self.m("steel")
        elif role == "metal.edge":
            return self.m("edge") if self.kind == "metal" else self.m("steel.edge")
        elif role == "rune":            # marks that are their own light (runes on the dark ground)
            lit, glow = style["rune"] if "rune" in style else (style["gem"][2], style["gem"][3])
            material(name, lit, lit, band=0.30, glow=(glow, 1.0))
        elif role == "accent":          # the maker's second colour (Elven: the living green of vine and leaf)
            lit, shadow = style.get("accent", style["trim"][:2])
            material(name, lit, shadow, band=0.30)
        elif role == "bloom":           # petals
            lit, shadow = style.get("bloom", ("#ffffff", "#d8d8d8"))
            material(name, lit, shadow, band=0.30)
        elif role == "dark":            # the maker's dark ground under bright marks (niello)
            lit, shadow = style.get("dark", ("#3d302c", "#261c1a"))
            material(name, lit, shadow, band=0.30)
        elif role in ("bone", "feather", "silk", "finery") and role in style:     # Outlaw's trophies and finery
            c = style[role]
            material(name, c[0], c[1], band=0.30, shine=(c[2], 0.40, 0.40) if len(c) > 2 else None)
        elif role == "hold":            # a grip's surface: the part's wood, else the maker's wrap
            return self.m("body") if self.kind == "wood" else self.m("wrap")
        else:
            raise KeyError(role)
        return name


# ------------------------------------------------------------------------------------------------ blades

def _round_end(u):
    """0 at u <= 0, 1 at u >= 1, a quarter circle between (a channel's rounded end)."""
    u = min(max(u, 0.0), 1.0)
    return math.sqrt(1 - (1 - u) ** 2)


def _plain_outline(s, half, point):
    base, far = half
    if s < 1 - point:
        return base + (far - base) * (s / (1 - point))
    u = (s - (1 - point)) / point
    return far * (1 - u) ** 0.92


def blade(im, length, half, thick, mats, fuller=(0.0075, 0.44, 0.88), outline=None, point=0.10, dense=(), start=0.022, root=-0.012,
          curve=1.0):
    """A two-edged blade up +Z from z = root (inside the guard): flat faces to a ground edge, a round fuller that
    narrows to an engraved line. half: (at the root, before the point); thick: (root, far). mats: (body, edge,
    fuller). outline(s) -> (left x, right x) overrides the plain outline; dense: extra (from, to) shares with close
    rings. A fuller width of 0 leaves only the line; `start` the share where the fuller begins. `curve` above 1 rounds
    the faces (flat by the fuller, steeper toward the ground edge), so the light's line runs along a blade whose width
    changes instead of across it."""
    body, edge, deep = mats
    f_wide, f_end, f_line_end = fuller
    shares = {i / 56 for i in range(57)}
    shares |= {1 - (1 - i / 24) ** 1.6 * point * 1.2 for i in range(25)}                 # close rings at the point
    shares |= {start - 0.002 + 0.024 * i / 14 for i in range(15)}                        # and where the fuller begins
    shares |= {f_end - 0.14 + 0.16 * i / 20 for i in range(21)}                          # and where it narrows
    shares |= {f_line_end - 0.04 + 0.05 * i / 6 for i in range(7)}
    for a, b in dense:
        shares |= {a + (b - a) * i / 40 for i in range(41)}
    zs = [root] + [length * s for s in sorted(x for x in shares if 0.0 <= x <= 1.0)]
    rings = []
    for z in zs:
        s = max(z, 0.0) / length
        if outline:
            xl, xr = outline(s)
        else:
            h = _plain_outline(s, half, point)
            xl, xr = -h, h
        h = max((xr - xl) / 2, 0.0004)
        cx = (xl + xr) / 2
        t = thick[0] + (thick[1] - thick[0]) * s
        t *= 1 - 0.75 * smoothstep(1 - point, 1.0, s)
        b = min(0.0058 * max(1.0, h / 0.0325) ** 0.7, h * 0.42)
        tb = t * 0.5 * 0.42
        f = f_wide * _round_end((s - start) / 0.020) * _round_end((f_end - s) / 0.13)
        line = 0.0011 * smoothstep(start, start + 0.008, s) * (1 - smoothstep(f_line_end - 0.03, f_line_end, s))
        f = max(f, line)
        f = min(f, max(h - b - 0.0015, 0.0))
        d = min(0.0023, f * 1.0 + 0.0003) if f > 1e-5 else 0.0
        front = [(-h, 0.0), (-h + b, -tb)]
        us = (0.25, 0.5, 0.75) if curve == 1.0 else (0.12, 0.26, 0.42, 0.60, 0.80)
        for u in us:
            front.append(((-h + b) + ((-f) - (-h + b)) * u, -tb + (-(t / 2) + tb) * (1 - (1 - u) ** curve)))
        for q, e in ((-1.0, 0.0), (-0.93, 0.62), (-0.6, 0.9), (0.0, 1.0), (0.6, 0.9), (0.93, 0.62), (1.0, 0.0)):
            front.append((f * q, -(t / 2) + d * e))
        for u in [1 - v for v in reversed(us)]:
            front.append((f + ((h - b) - f) * u, -(t / 2) + (-tb + t / 2) * u ** curve))
        front += [(h - b, -tb), (h, 0.0)]
        back = [(x, -y) for x, y in reversed(front[1:-1])]
        rings.append([Vector((x + cx, y, z)) for x, y in front + back])
    flats = 4 if curve == 1.0 else 6
    side = [edge] + [body] * flats + [deep] * 6 + [body] * flats + [edge]
    made = K.loft(im, rings, mats=side + side, cap_start=body)
    tip = outline(1.0) if outline else (0.0, 0.0)
    im.fan(made[-1], Vector(((tip[0] + tip[1]) / 2, 0, length + 0.0006)), body)
    return im


def leaf(im, length, outline, thick, mats, rib=0.0, point=0.12, bevel=0.30, root=-0.012, dense=(), rows=48, apart=0.0):
    """A blade or a spearhead of a diamond section up +Z from z = root: two flats a side meeting at a middle ridge, the
    outer share `bevel` of each side ground to the edge. outline(s) -> (left x, right x) (or a (root, far) pair of half
    widths with a plain point); thick: (root, far) at the ridge; `rib` raises a round rib on the ridge (its half width).
    mats: (body, edge, rib)."""
    body, edge, ridge = mats
    shares = {i / rows for i in range(rows + 1)}
    shares |= {1 - (1 - i / 20) ** 1.6 * point * 1.2 for i in range(21)}
    for a, b in dense:
        shares |= {a + (b - a) * i / 30 for i in range(31)}
    kept = []
    for s in sorted(x for x in shares if 0.0 <= x <= 1.0):        # `apart`: rows closer than this are one row
        if not kept or s - kept[-1] > apart:
            kept.append(s)
    zs = [root] + [length * s for s in kept]
    rings = []
    plain = None if callable(outline) else outline
    for z in zs:
        s = max(z, 0.0) / length
        if plain:
            h = _plain_outline(s, plain, point)
            xl, xr = -h, h
        else:
            xl, xr = outline(s)
        h = max((xr - xl) / 2, 0.0004)
        cx = (xl + xr) / 2
        t = (thick[0] + (thick[1] - thick[0]) * s) * (1 - 0.72 * smoothstep(1 - point, 1.0, s))
        b = h * bevel
        tb = t * 0.5 * (1 - bevel) * 0.80                     # the flat's height where the ground edge begins
        r = min(rib, h * 0.30) * (1 - smoothstep(1 - point * 1.6, 1 - point * 0.5, s))
        lift = r * 0.55
        front = [(-h, 0.0), (-h + b, -tb), (-r, -(t / 2)), (-r * 0.6, -(t / 2) - lift * 0.8), (0.0, -(t / 2) - lift),
                 (r * 0.6, -(t / 2) - lift * 0.8), (r, -(t / 2)), (h - b, -tb), (h, 0.0)]
        back = [(x, -y) for x, y in reversed(front[1:-1])]
        rings.append([Vector((x + cx, y, z)) for x, y in front + back])
    side = [edge, body, ridge, ridge, ridge, ridge, body, edge]
    made = K.loft(im, rings, mats=side + side, cap_start=body)
    tip = outline(1.0) if callable(outline) else (0.0, 0.0)
    im.fan(made[-1], Vector(((tip[0] + tip[1]) / 2, 0, length + 0.0006)), body)
    return im


def backblade(im, length, outline, thick, mats, groove=None, bevel=0.40, point=0.12, root=-0.012, dense=(), rows=56, chamfer=0.0018,
              lane=None, grind=None, apart=1e-6, root_fan=False):
    """A single-edged blade up +Z from z = root: a flat back (toward -X), two parallel flats, a ground edge (toward
    +X). outline(s) -> (the back's x, the edge's x); thick: (root, far) at the back; `bevel` the share of the width
    ground to the edge. groove: (from, to, depth, start, end): a flat-bottomed channel on each flat between two shares
    of the width from the back, over the shares start..end of the length. mats: (body, edge, groove).
    lane(s) -> (x0, x1) or None places the channel by its own lines; grind(s) -> x or None the line the edge is ground
    from (a serrated edge keeps a straight grind line)."""
    body, edge, deep = mats
    shares = {i / rows for i in range(rows + 1)}
    shares |= {1 - (1 - i / 20) ** 1.6 * point * 1.2 for i in range(21)}
    if groove:
        shares |= {groove[3] - 0.004 + 0.03 * i / 10 for i in range(11)} | {groove[4] - 0.026 + 0.03 * i / 10 for i in range(11)}
    for a, b in dense:
        shares |= {a + (b - a) * i / 40 for i in range(41)}
    kept = []
    for s in sorted(x for x in shares if 0.0 <= x <= 1.0):        # two rows a hair apart would make faces of no area
        if not kept or s - kept[-1] > apart:
            kept.append(s)
    zs = [root] + [length * s for s in kept]
    rings, grooved = [], []
    for z in zs:
        s = max(z, 0.0) / length
        xl, xr = outline(s)
        wide = max(xr - xl, 0.0008)
        t = (thick[0] + (thick[1] - thick[0]) * s) * (1 - 0.70 * smoothstep(1 - point, 1.0, s))
        t = min(t, 0.0012 + wide * 0.55)                      # the back thins where the clip narrows the blade
        h = t / 2
        c = min(chamfer, h * 0.45, wide * 0.10)
        b = wide * bevel
        line = grind(s) if grind is not None else None
        if line is not None:
            b = min(max(xr - line, wide * 0.08), wide * 0.90)
        if groove:
            g0, g1, depth, start, end = groove
            d = min(depth, h * 0.55) * _round_end((s - start) / 0.022) * _round_end((end - s) / 0.022)
            x0, x1 = xl + wide * g0, xl + wide * g1
            placed = lane(s) if lane is not None else None
            if placed is not None:
                x0, x1 = placed
            e = min(d, (x1 - x0) * 0.25)
        else:
            d, e = 0.0, 0.0
            x0, x1 = xl + wide * 0.22, xl + wide * 0.40
        grooved.append(d > 1e-6)
        front = [(xr - b, -h), (x1, -h), (x1 - e, -h + d), (x0 + e, -h + d), (x0, -h), (xl + c, -h), (xl, -h + c)]
        back = [(x, -y) for x, y in reversed(front)]
        rings.append([Vector((xr, 0.0, z))] + [Vector((x, -y, z)) for x, y in front + back])
    cut = [edge, body, deep, deep, deep, body, body]            # where the channel is cut
    flat = [edge, body, body, body, body, body, body]           # before and beyond it the flat runs through
    made = [im.add(ring) for ring in rings]
    for i in range(len(made) - 1):
        side = cut if groove and (grooved[i] or grooved[i + 1]) else flat
        im.bridge(made[i], made[i + 1], mats=side + [body] + list(reversed(side)))
    if root_fan:                                              # a cap cut into triangles has some without area on the flats
        foot = outline(0.0)
        im.fan(list(reversed(made[0])), Vector(((foot[0] + foot[1]) / 2, 0, root - 0.0006)), body)
    else:
        im.cap(list(reversed(made[0])), body)
    tip = outline(1.0)
    im.fan(made[-1], Vector(((tip[0] + tip[1]) / 2, 0, length + 0.0006)), body)
    return im


# ------------------------------------------------------------------------------------------------ grips and rods

def grip(im, length, rx, ry, mat, turns=7, step=0.075, seg=36, barrel=0.08, top=-0.004, slant=0.24):
    """A wrapped grip down -Z from `top`: an oval rod in bands, each band's upper edge proud of the next (a wound
    strap), the bands slanted."""
    rings = []
    extra = rx * slant
    total = length + 2 * extra
    for band in range(turns + 2):
        for end in (0, 1):
            s = (band + end) / (turns + 2)
            z = top + extra - total * s
            swell = 1 + barrel * math.sin(math.pi * min(max((s * total - extra) / length, 0.0), 1.0))
            lift = 1 + step * (1 - end)
            rings.append([Vector((rx * swell * lift * math.cos(2 * math.pi * k / seg), ry * swell * lift * math.sin(2 * math.pi * k / seg),
                                  z + slant * rx * math.cos(2 * math.pi * k / seg))) for k in range(seg)])
    made = K.loft(im, rings, mat=mat)
    im.cap(list(reversed(made[0])), mat)
    im.cap(made[-1], mat)
    return im


def ring_band(im, z, rx, ry, height, mat, seg=32, bulge=0.0018):
    """A ferrule round a grip or a haft at height z (an oval band with a rounded face)."""
    profile = [(-height / 2, 0.0), (-height / 2 * 0.6, bulge * 0.8), (0.0, bulge), (height / 2 * 0.6, bulge * 0.8), (height / 2, 0.0)]
    rings = []
    for dz, out in profile:
        rings.append([Vector(((rx + out) * math.cos(2 * math.pi * k / seg), (ry + out) * math.sin(2 * math.pi * k / seg), z + dz))
                      for k in range(seg)])
    made = K.loft(im, rings, mat=mat)
    im.cap(list(reversed(made[0])), mat)
    im.cap(made[-1], mat)


def rod(im, stations, mat, seg=28, oval=1.0, cap_start=True, cap_end=True, mats=None):
    """A straight rod along Z through stations [(z, radius)] (rising or falling z); `oval` its Y radius over its X radius.
    mats: a material per span."""
    rings = [im.add([Vector((r * math.cos(2 * math.pi * k / seg), r * oval * math.sin(2 * math.pi * k / seg), z)) for k in range(seg)])
             for z, r in stations]
    up = stations[-1][0] > stations[0][0]
    for i, (r0, r1) in enumerate(zip(rings, rings[1:])):
        im.bridge(r0, r1, mats[i] if mats else mat)
    first, last = (mats[0], mats[-1]) if mats else (mat, mat)
    if cap_start:
        im.cap(list(reversed(rings[0])) if up else rings[0], first)
    if cap_end:
        im.cap(rings[-1] if up else list(reversed(rings[-1])), last)
    return rings


def wheel(im, centre_z, radius, thick, mat, rim=None, boss=None, seg=40):
    """A wheel pommel facing the viewer (its axis along Y). rim: (material, width) for a raised rim; boss: (material,
    radius, height) for a raised middle."""
    half = thick / 2
    profile = [(0.0, -half)]
    mats = []
    r_in = radius - (rim[1] if rim else 0.0)
    if boss:
        profile += [(boss[1] * 0.75, -half - boss[2]), (boss[1], -half)]
        mats += [boss[0], boss[0]]
        profile.append((r_in - 0.001, -half))
        mats.append(mat)
    else:
        profile.append((r_in - 0.001, -half))
        mats.append(mat)
    if rim:
        profile += [(r_in, -half - 0.0022), (radius - 0.002, -half - 0.0022), (radius, -half * 0.4), (radius, half * 0.4),
                    (radius - 0.002, half + 0.0022), (r_in, half + 0.0022), (r_in - 0.001, half)]
        mats += [rim[0]] * 7
    else:
        profile += [(radius - 0.0065, -half), (radius, -half * 0.30), (radius, half * 0.30), (radius - 0.0065, half)]
        mats += [mat] * 4
    if boss:
        profile += [(boss[1], half), (boss[1] * 0.75, half + boss[2]), (0.0, half)]
        mats += [mat, boss[0], boss[0]]
    else:
        profile.append((0.0, half))
        mats.append(mat)
    K.lathe(im, profile, seg=seg, mats=mats, axis_matrix=MOVE(0, 0, centre_z) @ ROT("X", 90))


def ball(im, centre, radius, mat, seg=24, rows=12, squash=1.0, matrix=None):
    """A ball (squashed along its axis Z by `squash`)."""
    profile = [(radius * math.sin(math.pi * i / rows), -radius * squash * math.cos(math.pi * i / rows)) for i in range(rows + 1)]
    profile[0], profile[-1] = (0.0, -radius * squash), (0.0, radius * squash)
    K.lathe(im, profile, seg=seg, mat=mat, axis_matrix=MOVE(*centre) @ (matrix or Matrix.Identity(4)))


def spike(im, base, direction, radius, length, mat, seg=10, waist=0.0):
    """A cone from a base point along a direction; `waist` a share of the length it keeps its radius for."""
    d = Vector(direction).normalized()
    turn = Vector((0, 0, 1)).rotation_difference(d).to_matrix().to_4x4()
    profile = [(0.0, -radius * 0.4), (radius, 0.0)] + ([(radius * 0.96, length * waist)] if waist else []) + [(0.0, length)]
    K.lathe(im, profile, seg=seg, mat=mat, axis_matrix=MOVE(*base) @ turn)


def stud(im, centre, normal, up, half, height, mat):
    """A four-sided point on a face: its square foot about `centre` with an edge along `up`, its tip `height` out along
    the normal."""
    n = Vector(normal).normalized()
    u = Vector(up)
    u = (u - n * u.dot(n)).normalized()
    w = n.cross(u)
    c = Vector(centre) - n * 0.0012
    ring = im.add([c + u * half * a + w * half * b for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
    im.fan(ring, c + n * (height + 0.0012), mat)
    im.cap(list(reversed(ring)), mat)


def flange(im, profile, root, thick_root, thick_edge, mat, edge=None, lip=0.006):
    """A flange standing out from a core, in the XZ plane: `profile` [(radius, z)] its outer line from the bottom to the
    top, its foot on the line radius = root; thick at the foot, thin at its edge, with a strip `lip` wide in the `edge`
    material along the outer line."""
    edge = edge or mat
    rings = []
    for r, z in profile:
        reach = max(r - root, 0.0005)
        inner = r - min(lip, reach * 0.5)
        share = (inner - root) / reach
        mid = thick_root + (thick_edge - thick_root) * share
        rings.append(im.add([Vector((root, thick_root / 2, z)), Vector((inner, mid / 2, z)), Vector((r, thick_edge / 2, z)),
                             Vector((r, -thick_edge / 2, z)), Vector((inner, -mid / 2, z)), Vector((root, -thick_root / 2, z))]))
    for r0, r1 in zip(rings, rings[1:]):
        im.bridge(r0, r1, mat, True, [mat, edge, edge, edge, mat, mat])
    # Each end as two quads: the six points of an end lie three and three on a line, and one face of them would be
    # cut into triangles without area.
    low, high = rings[0], rings[-1]
    im.face([low[5], low[4], low[1], low[0]], mat)
    im.face([low[4], low[3], low[2], low[1]], mat)
    im.face([high[0], high[1], high[4], high[5]], mat)
    im.face([high[1], high[2], high[3], high[4]], mat)


def ribbed(im, stations, count, edge_half, mat, edge=None, turn=0.0):
    """A head of `count` ribs about Z as one solid: at each station (z, the ribs' radius, the valleys' radius) a star
    whose points are the ribs' ground edges (`edge_half` wide each side, in the `edge` material) and whose notches are
    the valleys between them."""
    edge = edge or mat
    rings = []
    for z, outer, inner in stations:
        ring = []
        wide = min(edge_half, max(outer - inner, 0.0) * 0.5 + 0.0004)
        for k in range(count):
            a = turn + 2 * math.pi * k / count
            b = a - math.pi / count
            ex, ey = math.cos(a), math.sin(a)
            ring.append(Vector((inner * math.cos(b), inner * math.sin(b), z)))
            ring.append(Vector((outer * ex + wide * ey, outer * ey - wide * ex, z)))
            ring.append(Vector((outer * ex - wide * ey, outer * ey + wide * ex, z)))
        rings.append(ring)
    K.loft(im, rings, mats=[mat, edge, mat] * count, cap_start=mat, cap_end=mat)


def lily(size):
    """A lily head's outline (x across, z along the arm), `size` long: a tall middle petal, two curling side petals."""
    half = [(0.0, 1.0), (0.09, 0.90), (0.16, 0.74), (0.19, 0.57), (0.27, 0.45), (0.41, 0.50), (0.55, 0.59), (0.64, 0.47),
            (0.54, 0.31), (0.34, 0.21), (0.18, 0.15), (0.18, 0.0)]
    pts = [(x * size, z * size) for x, z in half]
    return pts + [(-x, z) for x, z in reversed(pts[1:])]


def lily_full(size):
    """A whole lily (the heraldic one) for a badge, `size` tall, the band at z = 0: a pointed middle petal, two petals
    curling out and down, the band, three tails."""
    half = [(0.0, 0.62), (0.060, 0.50), (0.115, 0.36), (0.125, 0.24), (0.085, 0.10), (0.100, 0.04), (0.170, 0.10), (0.260, 0.22),
            (0.360, 0.30), (0.460, 0.27), (0.520, 0.16), (0.500, 0.05), (0.440, 0.10), (0.380, 0.16), (0.300, 0.12), (0.220, 0.04),
            (0.170, 0.02), (0.170, -0.06), (0.110, -0.06), (0.160, -0.14), (0.240, -0.22), (0.270, -0.30), (0.200, -0.26),
            (0.120, -0.18), (0.075, -0.12), (0.060, -0.22), (0.0, -0.38)]
    pts = [(x * size, z * size) for x, z in half]
    return K.rounded(pts + [(-x, z) for x, z in reversed(pts[1:-1])], 0.030 * size, steps=3)


def plate_xz(im, outline, depth, bevel, mat, at=(0.0, 0.0), y=0.0, matrix=None, crown=0.0, side=None):
    """A slab cut from an outline, moved to `at` (x, z) and laid by a matrix."""
    piece = IM("plate")
    K.slab(piece, [(x + at[0], z + at[1]) for x, z in outline], depth, bevel, mat=mat, y=y, crown=crown, side=side)
    im.merge(piece, matrix)
    return im


# ------------------------------------------------------------------------------------------------ heads

def axe_blade(im, lower, upper, bulge, thick, mats, nu=34, nv=24, ground=0.82, rim=0.55):
    """An axe's blade in the XZ plane: lower(u) and upper(u) -> (x, z) are its lower and upper edges from the eye (u = 0)
    to the horns (u = 1); the cutting edge between the horns bulges out by `bulge`; thick(u) its thickness, ground to
    nothing over the last share (from `ground`). mats: (body, ground edge)."""
    body, edge = mats
    us = sorted({i / nu for i in range(nu + 1)} | {ground + (1 - ground) * i / 6 for i in range(7)} | {ground - 0.004})
    vs = [i / nv for i in range(nv + 1)]

    def point(u, v):
        a, b = Vector(lower(u)), Vector(upper(u))
        p = a + (b - a) * v
        return p.x + bulge * u * u * 4 * v * (1 - v), p.y

    def half(u, v):
        t = thick(u) / 2
        if u > ground:
            t *= (1 - u) / (1 - ground)
        return t * (rim + (1 - rim) * smoothstep(0.0, 0.08, min(v, 1 - v)))
    front, back = [], []
    for u in us:
        row_f, row_b = [], []
        for v in vs:
            x, z = point(u, v)
            t = half(u, v)
            row_f.append(Vector((x, -t, z)))
            row_b.append(Vector((x, t, z)))
        front.append(im.add(row_f))
        back.append(im.add(row_b))
    for i in range(len(us) - 1):
        mat = edge if us[i] >= ground - 1e-9 else body
        for j in range(nv):
            im.face((front[i][j], front[i + 1][j], front[i + 1][j + 1], front[i][j + 1]), mat)
            im.face((back[i][j], back[i][j + 1], back[i + 1][j + 1], back[i + 1][j]), mat)
        for j in (0, nv):                                   # the lower and the upper rim
            im.face((front[i][j], back[i][j], back[i + 1][j], front[i + 1][j]), mat)
    for j in range(nv):                                     # the side in the eye
        im.face((front[0][j], front[0][j + 1], back[0][j + 1], back[0][j]), body)
    return point, half


def block_x(im, stations, mat, mats=None, corner=0.012, steps=3, cap=True):
    """A block along X through stations [(x, half depth (Y), half height (Z), centre z)]: rounded rectangles lofted.
    mats: a material per span."""
    rings = []
    for x, hy, hz, cz in stations:
        c = min(corner, hy * 0.45, hz * 0.45)
        ring = []
        for sy, sz, start in ((1, 1, 0), (-1, 1, 90), (-1, -1, 180), (1, -1, 270)):
            for k in range(steps + 1):
                a = math.radians(start + 90 * k / steps)
                ring.append(Vector((x, sy * (hy - c) + c * math.cos(a), cz + sz * (hz - c) + c * math.sin(a))))
        rings.append(ring)
    made = [im.add(ring) for ring in rings]
    for i, (r0, r1) in enumerate(zip(made, made[1:])):
        im.bridge(r0, r1, mats[i] if mats else mat)
    if cap:
        im.cap(list(reversed(made[0])), mats[0] if mats else mat)
        im.cap(made[-1], mats[-1] if mats else mat)
    return made


def crown_ring(im, radius, z, low, high, points, wall, mat, seg_per=6, flare=0.0, rx=1.0):
    """A crown about Z: a band from z up to `low`, rising to `points` points `high` tall; `flare` leans the points
    outward; `rx` stretches it along X (an oval)."""
    n = points * seg_per
    outer_low, outer_top, inner_low, inner_top = [], [], [], []
    for k in range(n):
        a = 2 * math.pi * k / n
        phase = (k % seg_per) / seg_per
        up = low + (high - low) * (1 - abs(2 * phase - 1)) ** 1.0
        out = flare * (up - low) / max(high - low, 1e-9)
        c, s = math.cos(a), math.sin(a)
        outer_low.append(Vector(((radius) * c * rx, radius * s, z)))
        outer_top.append(Vector(((radius + out) * c * rx, (radius + out) * s, z + up)))
        inner_top.append(Vector(((radius - wall + out) * c * rx, (radius - wall + out) * s, z + up)))
        inner_low.append(Vector(((radius - wall) * c * rx, (radius - wall) * s, z)))
    a, b, c_, d = im.add(outer_low), im.add(outer_top), im.add(inner_top), im.add(inner_low)
    im.bridge(a, b, mat)
    im.bridge(b, c_, mat)
    im.bridge(c_, d, mat)
    im.bridge(d, a, mat)


def link(im, centre, long, wide, wire, mat, matrix=None, seg=20):
    """A chain link: an oval ring of round wire in the XZ plane (then the matrix), `long` along Z."""
    path = [(wide / 2 * math.cos(2 * math.pi * k / seg), 0.0, long / 2 * math.sin(2 * math.pi * k / seg)) for k in range(seg)]
    m = MOVE(*centre) @ (matrix or Matrix.Identity(4))
    pts = [m @ Vector(p) for p in path]
    rings = []
    for i, p in enumerate(pts):
        t = (pts[(i + 1) % seg] - pts[i - 1]).normalized()
        a = (m.to_3x3() @ Vector((0, 1, 0))).normalized()
        b = t.cross(a)
        rings.append(im.add([p + (a * math.cos(2 * math.pi * k / 8) + b * math.sin(2 * math.pi * k / 8)) * wire for k in range(8)]))
    for i in range(seg):
        im.bridge(rings[i], rings[(i + 1) % seg], mat)


def strip_on(im, points, half_wide, tall, mat):
    """A flat raised strip along 3D points lying on a face that looks along Y (a line inlaid on a blade's flat)."""
    K.tube(im, points, half_wide, seg=8, mat=mat, reference=(0, 1, 0), flat=tall / half_wide)
