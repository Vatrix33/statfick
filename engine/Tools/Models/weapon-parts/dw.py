# GM3 step 9: Dwarven parts (heads, handles, guards). "Built to outlast its wielder": thick, square, heavy; nothing
# curved that could be straight. The old game's shapes kept: the broad one-edged blade with its clipped end, the block
# guard with rivets, the grip in bands, the wedge pommel, the two-bitted axe, the eight-sided mace, the banded hammer.
# The ladder (O3: one shape, each rarity adds finish and pieces): common plain blocks and rivets; uncommon a back strap,
# end caps and bands; rare bronze, the chevrons and a square garnet; epic the hold's battlements and runes that glow;
# legendary the hold's badge: the mountain in a six-sided plate with a glowing stone at its heart.
import math

from mathutils import Matrix, Vector

import itemkit as K
from itemkit import IM, MOVE, ROT, Curve1, smoothstep
import forge as F

MAKER = "dwarven"
SQUARE = math.pi / 4          # a four-sided stone's turn, its sides upright


def _oval(ry_over_rx, turn=22.5):
    """An eight-sided rod's flats to the front and the sides, then squeezed to the grip's oval."""
    return Matrix.Diagonal((1.0, ry_over_rx, 1.0, 1.0)) @ ROT("Z", turn)


def _chamfered(outline, cut):
    """The outline with every corner cut by one flat."""
    return K.rounded(outline, cut, steps=1)


# The runes: strokes in a unit cell (x -0.5..0.5, z 0..1.6), cut square.
RUNES = [
    [((0.0, 0.0), (0.0, 1.6)), ((0.0, 1.6), (0.42, 1.15)), ((0.0, 1.0), (0.42, 0.55))],              # f
    [((-0.3, 0.0), (-0.3, 1.6)), ((-0.3, 1.6), (0.3, 1.0)), ((0.3, 1.0), (0.3, 0.0))],               # u
    [((0.0, 0.0), (0.0, 1.6)), ((-0.36, 1.2), (0.0, 1.6)), ((0.36, 1.2), (0.0, 1.6))],               # t
    [((-0.3, 0.0), (0.3, 1.6)), ((0.3, 0.0), (-0.3, 1.6))],                                           # g
    [((-0.3, 0.0), (-0.3, 1.6)), ((0.3, 0.0), (0.3, 1.6)), ((-0.3, 1.15), (0.3, 0.45))],             # h
    [((0.0, 0.0), (0.0, 1.6)), ((0.0, 0.8), (0.4, 1.2)), ((0.0, 0.8), (-0.4, 0.4))],                 # n
    [((0.0, 0.0), (0.0, 1.6)), ((0.0, 1.6), (0.36, 1.2)), ((0.36, 1.2), (0.0, 0.8))],                # w
    [((-0.3, 0.8), (0.0, 1.6)), ((0.0, 1.6), (0.3, 0.8)), ((0.3, 0.8), (0.0, 0.0)), ((0.0, 0.0), (-0.3, 0.8))],   # ing
]


def rune(im, index, x, z, size, y, mat, wide=0.20, tall=0.0007, along_x=False):
    """A rune standing at (x, z) on a face that looks along Y at depth y: `size` the cell's width, its strokes raised."""
    for k, ((ax, az), (bx, bz)) in enumerate(RUNES[index % len(RUNES)]):
        a, b = Vector((ax * size, az * size)), Vector((bx * size, bz * size))
        y += 0.00002 if y > 0 else -0.00002                          # strokes that meet share no point (no merged corners)
        d = (b - a)
        n = Vector((-d.y, d.x)).normalized() * (wide * size / 2)
        quad = [a - n, b - n, b + n, a + n]
        if along_x:                                                  # the cell lying along X (a bar's face)
            quad = [Vector((p.y, -p.x)) for p in quad]
        K.slab(im, [(x + p.x, z + p.y) for p in quad], tall * 2, 0.0002, mat=mat, y=y)


def mitred(spine, half):
    """A closed outline about a 2D path [(x, z)] of one width, its corners mitred square (a meander's line)."""
    left, right = [], []
    n = len(spine)
    for i in range(n):
        p = Vector(spine[i])
        d0 = (p - Vector(spine[i - 1])).normalized() if i > 0 else None
        d1 = (Vector(spine[i + 1]) - p).normalized() if i < n - 1 else None
        n0 = Vector((-d0.y, d0.x)) if d0 else None
        n1 = Vector((-d1.y, d1.x)) if d1 else None
        if n0 is None or n1 is None:
            d, nn = (d1, n1) if n0 is None else (d0, n0)
            p = p + d * (half if n1 is None else -half)              # square ends, half a width beyond the path
            off = nn * half
        else:
            off = (n0 + n1) * (half / max(1 + n0.dot(n1), 0.2))
        left.append(tuple(p + off))
        right.append(tuple(p - off))
    return left + list(reversed(right))


def chevron(size, wide=0.28):
    """A chevron pointing up +Z: its outline, `size` across."""
    h, w = size / 2, size * wide
    return [(-h, 0.0), (0.0, h * 0.9), (h, 0.0), (h, -w), (0.0, h * 0.9 - w * 1.25), (-h, -w)]


def hold_badge(P, radius, depth, y, at, stone=True, peaks=True, jewel=0.30):
    """The hold's badge on a face that looks along Y: a six-sided plate, the mountain's three peaks on it, the stone at
    its heart. One piece per call side; returns nothing."""
    trim, body = P.m("trim"), P.m("metal")
    im = P.piece("badge")
    six = [(radius * math.sin(math.radians(60 * i)), radius * math.cos(math.radians(60 * i))) for i in range(6)]
    for face in (-1, 1):
        F.plate_xz(im, six, depth, 0.0016, trim, at=at, y=face * y)
        if peaks:
            r = radius
            range_ = [(-0.70 * r, -0.44 * r), (-0.36 * r, 0.18 * r), (-0.16 * r, -0.10 * r), (0.10 * r, 0.52 * r), (0.38 * r, 0.02 * r),
                      (0.50 * r, 0.16 * r), (0.72 * r, -0.44 * r)]
            F.plate_xz(im, range_, depth * 0.5, 0.0006, body, at=at, y=face * (y + depth * 0.62))
    if stone:
        gems = P.piece("badge-stone")
        K.face_gems(gems, at[0], at[1] - radius * 0.02, y + depth * 0.5 + (depth * 0.5 if peaks else 0.0), radius * jewel, P.m("gem"), facets=4)


# ------------------------------------------------------------------------------------------------ blades

BLADES = {   # the edge's reach at the root and at the clip, the clip's start
    "longsword": dict(w0=0.0335, w1=0.0405, clip=0.775, bevel=0.40),
    "dagger": dict(w0=0.0220, w1=0.0275, clip=0.56, bevel=0.42),
    "greatsword": dict(w0=0.0470, w1=0.0590, clip=0.80, bevel=0.38),
    "zweihander": dict(w0=0.0410, w1=0.0510, clip=0.82, bevel=0.38),
    "rapier": dict(w0=0.0150, w1=0.0180, clip=0.895, bevel=0.46),
}


def blade(P, kind, spec):
    """long-blade, short-blade, heavy-blade, thin-blade: one edge, a thick flat back, the end clipped from the back
    down to the point; a square channel under the back. A strap riveted over the back; bronze in the strap and the
    channel, three chevrons; the strap runs on up the clip, a dark strip in the channel carries glowing runes; the
    rivets are garnets and the channel ends in the hold's six-sided stone."""
    tier, b = P.tier, BLADES[kind]
    length, thick = spec["blade"], spec["thick"]
    w0, w1, clip = b["w0"], b["w1"], b["clip"]
    trim = P.m("trim")
    channel = P.m("inlay") if tier >= 2 else P.m("deep")
    ricasso = kind == "zweihander"
    small = kind in ("dagger", "rapier")

    def outline(s):
        edge = w0 + (w1 - w0) * smoothstep(0.0, clip, s)
        back = -edge if s <= clip else -edge + 2 * edge * ((s - clip) / (1 - clip)) ** 1.12
        if ricasso:                                              # a square ricasso to grip, two square lugs, then the blade
            if s < 0.135:
                return -0.0255, 0.0255
            if s < 0.150:
                u = (s - 0.135) / 0.015
                return -0.0255 - 0.0385 * u, 0.0255 + 0.0385 * u
            if s < 0.178:
                return -0.0640, 0.0640
            if s < 0.190:
                u = (s - 0.178) / 0.012
                return -0.0640 + (0.0640 - edge) * u, 0.0640 - (0.0640 - edge) * u
        return back, edge

    def half(s):
        """Half the blade's thickness at the back."""
        back, edge = outline(s)
        return min(thick[0] + (thick[1] - thick[0]) * s, 0.0012 + (edge - back) * 0.55) / 2
    start = 0.215 if ricasso else 0.050 if kind == "dagger" else 0.032
    g0, g1, deep = 0.13, 0.38, 0.0024 if kind != "rapier" else 0.0016
    F.backblade(P.piece("blade", 14.0), length, outline, thick, (P.m("body"), P.m("edge"), channel),
                groove=(g0, g1, deep, start, clip - 0.035), bevel=b["bevel"], point=0.10 if kind != "dagger" else 0.20,
                dense=((0.12, 0.20),) if ricasso else ())
    reach = min(0.0080, w0 * 0.27)
    s0 = start - 0.012
    if tier >= 1:
        # The strap folded over the back and riveted through; from epic it runs on up the clip.
        fitting = P.m("metal.edge") if tier < 2 else trim
        s1 = clip + (1 - clip) * 0.70 if tier >= 3 else clip - 0.014
        shares = sorted({s0 + (s1 - s0) * i / 30 for i in range(31)} | ({clip} if s1 > clip else set()))
        outer, inner = [], []
        for s in shares:
            u = max(s - clip, 0.0) / max(s1 - clip, 1e-6)
            back = outline(s)[0]
            outer.append((back - 0.0030 * (1 - 0.45 * u), length * s))
            inner.append((back + reach * (1 - 0.50 * u), length * s))
        strap = P.piece("strap", 20.0)
        K.slab(strap, outer + list(reversed(inner)), thick[0] + 0.0052, 0.0014, mat=fitting)
        z0, z1 = length * s0, length * (clip - 0.014)
        count = max(2, round((z1 - z0) / (0.050 if small else 0.068)))
        marks = P.piece("rivets")
        for i in range(count):
            z = z0 + (z1 - z0) * (i + 0.5) / count
            x = outline(z / length)[0] + reach * 0.42
            if tier >= 4:
                K.face_gems(marks, x, z, thick[0] / 2 + 0.0024, 0.0037 if not small else 0.0030, P.m("gem"), facets=4)
            else:
                for face in (-1, 1):
                    K.bead(marks, (x, face * (thick[0] / 2 + 0.0026), z), 0.0023, P.m("metal") if tier < 2 else fitting, seg=8)
    if tier >= 2 and kind != "rapier":
        # Three chevrons toward the point, between the channel and the ground edge.
        marks = P.piece("chevrons")
        for share in (0.36, 0.50, 0.64):
            s = clip * share + 0.04
            back, edge = outline(s)
            cx = back + (edge - back) * 0.49
            for face in (-1, 1):
                F.plate_xz(marks, chevron((edge - back) * 0.19), 0.0020, 0.0006, trim, at=(cx, length * s), y=face * (half(s) + 0.0004))
    if tier >= 3:
        # A dark strip lying in the channel, the runes glowing on it.
        sa, sb = start + 0.028, clip - 0.075
        strip, runes = P.piece("niello"), P.piece("runes")
        dark = P.m("dark")

        def lane(s):
            back, edge = outline(s)
            wide = edge - back
            return back + wide * (g0 + 0.022), back + wide * (g1 - 0.022)
        for face in (-1, 1):
            rings = []
            for i in range(17):
                s = sa + (sb - sa) * i / 16
                xa, xb = lane(s)
                ya, yb = sorted((face * (half(s) - deep - 0.0004), face * (half(s) - 0.0010)))
                rings.append([Vector((xa, ya, length * s)), Vector((xb, ya, length * s)), Vector((xb, yb, length * s)),
                              Vector((xa, yb, length * s))])
            K.loft(strip, rings, mat=dark, cap_start=dark, cap_end=dark)
        count = 3 if small else 7 if kind in ("greatsword", "zweihander") else 5
        for i in range(count):
            s = sa + (sb - sa) * (i + 0.5) / count
            xa, xb = lane(s)
            size = (xb - xa) * 0.66
            for face in (-1, 1):
                rune(runes, i * 3 + 1, (xa + xb) / 2, length * s - size * 0.8, size, face * (half(s) - 0.0010), P.m("rune"))
    if tier >= 4:
        # The channel ends in the hold's six-sided stone.
        s = clip - 0.040
        back, edge = outline(s)
        wide = edge - back
        cx, radius = back + wide * (g0 + g1) / 2, wide * (g1 - g0) * (0.78 if not small else 0.95)
        six = [(radius * math.sin(math.radians(60 * i)), radius * math.cos(math.radians(60 * i))) for i in range(6)]
        plate = P.piece("peak")
        for face in (-1, 1):
            F.plate_xz(plate, six, 0.0032, 0.0012, trim, at=(cx, length * s), y=face * (half(s) + 0.0002))
        K.face_gems(P.piece("peak-stone"), cx, length * s, half(s) + 0.0016, radius * 0.58, P.m("gem"), facets=6)


# ------------------------------------------------------------------------------------------------ crossguards

GUARDS = {
    "longsword": dict(bar=0.0135, depth=0.032, reach=0.84),
    "dagger": dict(bar=0.0100, depth=0.025, reach=0.92),
    "greatsword": dict(bar=0.0160, depth=0.038, reach=0.80),
    "zweihander": dict(bar=0.0155, depth=0.037, reach=0.74),
    "rapier": dict(bar=0.0092, depth=0.021, reach=0.86),
}


def crossguard(P, kind, spec):
    """A thick block with hammer ends, riveted. End caps and a rib; a bronze meander and a square garnet; a dark
    ground under the meander, garnets for the rivets, battlements on the ends; the hold's badge standing over the
    block."""
    tier = P.tier
    g = GUARDS[kind]
    o, gz = spec["orn"], spec["gz"]
    span, bar, depth = spec["span"] * g["reach"], g["bar"], g["depth"]
    body, trim = P.m("metal"), P.m("trim")
    fitting = P.m("metal.edge") if tier < 2 else trim
    end = 0.024 * o
    step = 0.0038 * (0.6 + 0.4 * o)
    im = P.piece("block")
    outline = [(-span, -bar - step), (-span + end, -bar - step), (-span + end + step, -bar), (span - end - step, -bar),
               (span - end, -bar - step), (span, -bar - step), (span, bar + step), (span - end, bar + step),
               (span - end - step, bar), (-span + end + step, bar), (-span + end, bar + step), (-span, bar + step)]
    K.slab(im, _chamfered([(x, z + gz) for x, z in outline], 0.0018), depth, 0.0020, mat=body)
    rivets = P.piece("rivets")
    if tier >= 3:
        for sign in (-1, 1):
            K.face_gems(rivets, sign * (span - end * 0.56), gz, depth / 2 - 0.0002, 0.0050 * (0.55 + 0.45 * o), P.m("gem"), facets=4)
    else:
        for sign in (-1, 1):
            for face in (-1, 1):
                K.bead(rivets, (sign * (span - end * 0.56), face * (depth / 2 + 0.0004), gz), 0.0036 * (0.6 + 0.4 * o),
                       body if tier == 0 else fitting, seg=8)
    w = 0.0150 * (0.55 + 0.45 * o)                              # half the middle setting
    x0, x1 = w + 0.004, span - end - step - 0.003               # an arm's free length
    if tier >= 1:
        caps = P.piece("caps")
        for sign in (-1, 1):
            xa, xb = sorted((sign * (span - 0.0075 * o), sign * (span + 0.0016)))
            K.slab(caps, _chamfered([(xa, gz - bar - step - 0.0018), (xb, gz - bar - step - 0.0018),
                                     (xb, gz + bar + step + 0.0018), (xa, gz + bar + step + 0.0018)], 0.0014),
                   depth + 0.0036, 0.0016, mat=fitting)
    if tier == 1 and x1 - x0 > 0.008:
        rib = P.piece("rib")
        for sign in (-1, 1):
            xa, xb = sorted((sign * x0, sign * x1))
            K.slab(rib, [(xa, gz - bar * 0.30), (xb, gz - bar * 0.30), (xb, gz + bar * 0.30), (xa, gz + bar * 0.30)],
                   depth + 0.0024, 0.0011, mat=fitting)
    if tier >= 3:
        ground = P.piece("niello")
        for sign in (-1, 1):
            xa, xb = sorted((sign * (x0 - 0.0015), sign * (x1 + 0.0015)))
            # Where its bevels would lie closer than PROUD to the block's (their planes the distance below apart, along their
            # 45-degree normal), they stand PROUD out of them (GM3 step 18).
            h = bar * 0.80
            if -F.PROUD < (h - bar + 0.0019) / math.sqrt(2.0) < F.PROUD - 1e-7:
                h = bar - 0.0019 + F.PROUD * math.sqrt(2.0)
            K.slab(ground, [(xa, gz - h), (xb, gz - h), (xb, gz + h), (xa, gz + h)], depth + 0.0010, 0.0006, mat=P.m("dark"))
    if tier >= 2:
        # The meander: a square wave along each arm in bronze, and the stone in its square setting.
        key = P.piece("meander")
        cells = max(2, round((x1 - x0) / (bar * 1.25)))
        cell = (x1 - x0) / cells
        line = bar * 0.20
        for sign in (-1, 1):
            path = [(sign * x0, gz - bar * 0.52)]
            for i in range(cells):
                up = (1 if i % 2 == 0 else -1) * bar * 0.52
                path += [(sign * (x0 + cell * i), gz + up), (sign * (x0 + cell * (i + 1)), gz + up)]
            K.slab(key, mitred(path, line / 2), depth + 0.0030, 0.0007, mat=trim)
        seat = P.piece("setting")
        K.slab(seat, _chamfered([(-w, gz - bar - 0.0030), (w, gz - bar - 0.0030), (w, gz + bar + 0.0030), (-w, gz + bar + 0.0030)], 0.0030),
               depth + 0.0058, 0.0024, mat=trim)
        K.face_gems(P.piece("stone"), 0.0, gz, depth / 2 + 0.0029, min(w, bar) * 0.86, P.m("gem"), facets=4)
    if tier >= 3:
        # Battlements on the hammer ends, toward the blade.
        walls = P.piece("battlements")
        tall = 0.030 * o
        for sign in (-1, 1):
            xa, xb = span - end - 0.002 * o, span + 0.003 * o
            wide = xb - xa
            base = gz + bar + step - 0.001
            tower = [(xa, base), (xb, base), (xb, base + tall), (xb - wide * 0.32, base + tall), (xb - wide * 0.32, base + tall * 0.62),
                     (xa + wide * 0.32, base + tall * 0.62), (xa + wide * 0.32, base + tall), (xa, base + tall)]
            K.slab(walls, _chamfered([(sign * x, z) for x, z in tower], 0.0012), depth * 0.78, 0.0016, mat=trim)
    if tier >= 4:
        # The hold's badge stands over the block, about the blade's root.
        r = 0.0400 * spec.get("ring", o) * (0.72 + 0.28 * o)
        hold_badge(P, r, 0.0050, spec["thick"][0] / 2 + 0.0034, (0.0, gz + bar + r * 0.80))


# ------------------------------------------------------------------------------------------------ sword handles

def _wedge(im, top, tall, r0, r1, squeeze, mat, lip=0.0030):
    """A four-sided wedge down -Z from `top`: r0 at its top, r1 at its foot (the corners' radii), squeezed across Y."""
    piece = IM("wedge")
    K.lathe(piece, [(0.0, 0.0), (r0 * 0.80, 0.0), (r0, -lip), (r1, -tall + lip), (r1 * 0.86, -tall), (0.0, -tall)], seg=4, mat=mat)
    im.merge(piece, MOVE(0, 0, top) @ Matrix.Diagonal((1.0, squeeze, 1.0, 1.0)) @ ROT("Z", 45))


def _pommel(P, pz, tall, r0, r1, squeeze, k):
    """The wedge pommel down from pz and what the rarities add to it: a foot band and a rivet; bronze and a garnet in
    its faces; corner straps; a glowing stone under it. r0, r1: the corners' radii at its top and its foot."""
    tier = P.tier
    metal, trim = P.m("metal"), P.m("trim")
    fitting = metal if tier < 2 else trim
    _wedge(P.piece("pommel", 30.0), pz, tall, r0, r1, squeeze, metal)
    flat = math.cos(math.pi / 4)

    def face_at(share):
        """Half the wedge's width (X) and half its depth (Y) at a share of its height."""
        r = (r0 + (r1 - r0) * share) * flat
        return r, r * squeeze
    if tier >= 1:
        foot = IM("foot")
        K.lathe(foot, [(r1 * 0.90, -tall - 0.0010), (r1 + 0.0026, -tall + 0.0010), (r1 + 0.0026, -tall + 0.0085), (r1 * 0.97, -tall + 0.0100)], seg=4, mat=fitting)
        P.piece("pommel-band", 30.0).merge(foot, MOVE(0, 0, pz) @ Matrix.Diagonal((1.0, squeeze, 1.0, 1.0)) @ ROT("Z", 45))
    if tier == 1:
        hy = face_at(0.52)[1]
        for face in (-1, 1):
            K.bead(P.piece("pommel-rivet"), (0.0, face * (hy + 0.0003), pz - tall * 0.52), 0.0036 * k, fitting, seg=8)
    if tier >= 2:
        hy = face_at(0.52)[1]
        K.face_gems(P.piece("pommel-stone"), 0.0, pz - tall * 0.52, hy - 0.0004, 0.0100 * k, P.m("gem"), facets=4)
    if tier >= 3:
        straps = P.piece("pommel-straps")
        for sx in (-1, 1):
            for sy in (-1, 1):
                a0, a1 = face_at(0.06), face_at(0.90)
                pts = [Vector((sx * a0[0], sy * a0[1], pz - tall * 0.06)), Vector((sx * a1[0], sy * a1[1], pz - tall * 0.90))]
                K.tube(straps, pts, 0.0026 * k, seg=4, mat=trim)
    if tier >= 4:
        under = P.piece("pommel-heart")
        K.lathe(under, [(r1 * 0.62, 0.0), (r1 * 0.62, -0.0040), (r1 * 0.40, -0.0075)], seg=6, mat=trim,
                axis_matrix=MOVE(0, 0, pz - tall) @ Matrix.Diagonal((1.0, squeeze, 1.0, 1.0)))
        K.gem(under, (0.0, 0.0, pz - tall - 0.0062), r1 * 0.40, facets=6, mat=P.m("gem"), axis_matrix=ROT("X", 180), back=False, height=0.6)


def sword_handle(P, kind, spec):
    """short-handle and medium-handle on a blade: an eight-sided grip in bands and a wedge pommel. Iron bands and a
    foot on the pommel; bronze and a garnet in the pommel; corner straps and a rune on a dark plate between the
    bands; a glowing stone under the pommel."""
    tier, k = P.tier, spec["pommel"]
    top, length, rx, ry = spec["grip_top"], spec["grip"], spec["rx"], spec["ry"]
    metal, trim = P.m("metal"), P.m("trim")
    fitting = metal if tier < 2 else trim
    grip = IM("grip")
    F.rod(grip, [(top, rx * 1.05), (top - length * 0.5, rx * 1.10), (top - length, rx * 1.05)], P.m("hold"), seg=8)
    P.piece("grip", 30.0).merge(grip, _oval(ry / rx))
    # The bands: the grip's own ridges, metal from uncommon.
    bands = IM("bands")
    places = (0.30, 0.70) if not spec.get("two") else (0.16, 0.42, 0.63, 0.86)
    for share in places:
        z = top - length * share
        K.lathe(bands, [(rx * 1.06, z - 0.0052), (rx * 1.06 + 0.0026, z - 0.0034), (rx * 1.06 + 0.0026, z + 0.0034), (rx * 1.06, z + 0.0052)], seg=8,
                mat=P.m("hold") if tier == 0 else fitting)
    P.piece("bands", 30.0).merge(bands, _oval(ry / rx))
    collar = IM("collar")
    K.lathe(collar, [(rx * 1.02, top + 0.002), (rx * 1.02 + 0.0040, top), (rx * 1.02 + 0.0040, top - 0.0080), (rx * 1.02, top - 0.0100)], seg=8,
            mat=metal if tier < 2 else trim)
    P.piece("collar", 30.0).merge(collar, _oval(ry / rx))
    tall = (0.040, 0.041, 0.042, 0.042, 0.044)[tier] * k
    _pommel(P, top - length + 0.002, tall, 0.0200 * (0.5 + 0.5 * k), 0.0330 * k, 0.80, k)
    if tier >= 3:
        # A rune on a dark plate on the grip's front and back flats, between the bands.
        plates, runes = P.piece("niello"), P.piece("runes")
        gaps = [(places[0], places[1])] if not spec.get("two") else [(places[0], places[1]), (places[2], places[3])]
        r = rx * 1.09
        wide, y = r * math.sin(math.pi / 8) * 0.80, r * math.cos(math.pi / 8) * ry / rx
        for i, (a, b) in enumerate(gaps):
            za, zb = top - length * a - 0.0100, top - length * b + 0.0100
            if za - zb < 0.012:
                continue
            for face in (-1, 1):
                F.plate_xz(plates, _chamfered([(-wide, zb), (wide, zb), (wide, za), (-wide, za)], 0.0016), 0.0020, 0.0005, P.m("dark"),
                           y=face * (y + 0.0002))
                size = wide * 1.15
                rune(runes, 4 + i * 2 + (face > 0), 0.0, (za + zb) / 2 - size * 0.8, size, face * (y + 0.0012), P.m("rune"))


# ------------------------------------------------------------------------------------------------ eight-sided work

C8 = 1 / math.cos(math.pi / 8)        # a flat's distance to the corner's radius, eight sides
C4 = 1 / math.cos(math.pi / 4)        # and four


def _eight(im, stations, mat, oval=1.0, mats=None, turn=22.5):
    """An eight-sided rod along Z through (z, the flats' distance): a flat to the front and to each side, squeezed in Y."""
    piece = IM("eight")
    F.rod(piece, [(z, r * C8) for z, r in stations], mat, seg=8, mats=mats)
    im.merge(piece, _oval(oval, turn))


def _eight_band(im, z, r, tall, out, mat, oval=1.0):
    """An eight-sided band about Z at z, `out` proud of the flats at r."""
    piece = IM("band")
    K.lathe(piece, [((r - 0.0006) * C8, z - tall / 2), ((r + out) * C8, z - tall / 2 + min(0.0018, tall * 0.25)),
                    ((r + out) * C8, z + tall / 2 - min(0.0018, tall * 0.25)), ((r - 0.0006) * C8, z + tall / 2)], seg=8, mat=mat)
    im.merge(piece, _oval(oval))


def _square(im, profile, mat, squeeze=1.0, mats=None, matrix=None):
    """A four-sided turning of a profile [(a flat's distance, z)], a flat to the front, squeezed in Y."""
    piece = IM("square")
    K.lathe(piece, [(r * C4, z) for r, z in profile], seg=4, mat=mat, mats=mats)
    im.merge(piece, (matrix or Matrix.Identity(4)) @ Matrix.Diagonal((1.0, squeeze, 1.0, 1.0)) @ ROT("Z", 45))


def _on_face(im, piece, angle):
    """Lays a piece made on the front face (looking along -Y) on the face `angle` degrees about Z from it."""
    im.merge(piece, ROT("Z", angle))


def _merlons(im, radius, z, tall, wide, deep, count, mat, start=0.0):
    """Battlements about Z: `count` blocks standing at z, their outer faces at `radius`."""
    for i in range(count):
        piece = IM("merlon")
        K.slab(piece, [(-wide / 2, z), (wide / 2, z), (wide / 2, z + tall), (-wide / 2, z + tall)], deep, min(0.0012, deep * 0.2), mat=mat,
               y=-(radius - deep / 2))
        _on_face(im, piece, start + 360.0 * i / count)


def _rune_plate(P, plates, runes, index, wide, low, high, y, angle=0.0, count=1):
    """A dark plate with `count` runes on the face looking along -Y at depth y (then turned about Z), from low to high."""
    plate, marks = IM("plate"), IM("marks")
    K.slab(plate, _chamfered([(-wide, low), (wide, low), (wide, high), (-wide, high)], min(0.0016, wide * 0.3)), 0.0020, 0.0005, mat=P.m("dark"),
           y=-(y + 0.0002))
    cell = (high - low) / count
    size = min(wide * 1.15, cell * 0.50)
    for i in range(count):
        rune(marks, index + i * 3, 0.0, low + cell * (i + 0.5) - size * 0.8, size, -(y + 0.0012), P.m("rune"))
    _on_face(plates, plate, angle)
    _on_face(runes, marks, angle)


def _heart(P, name, z, radius, way=1):
    """The glowing stone of the hold standing on a top (way 1) or hanging under a foot (way -1) in its six-sided seat."""
    im = P.piece(name)
    K.lathe(im, [(radius * 1.22, 0.0), (radius * 1.22, way * radius * 0.30), (radius * 0.98, way * radius * 0.42)], seg=6, mat=P.m("trim"),
            axis_matrix=MOVE(0, 0, z))
    K.gem(im, (0.0, 0.0, z + way * radius * 0.30), radius, facets=6, mat=P.m("gem"), axis_matrix=ROT("X", 0 if way > 0 else 180), back=False,
          height=1.25, table=0.30)


def _segments(anchors, k=1.0):
    """A sampler along straight pieces through [(u, x, z)]: at(u) -> (x, z), scaled by k."""
    def at(u):
        u = min(max(u, 0.0), 1.0)
        for (u0, x0, z0), (u1, x1, z1) in zip(anchors, anchors[1:]):
            if u <= u1:
                t = (u - u0) / (u1 - u0)
                return ((x0 + (x1 - x0) * t) * k, (z0 + (z1 - z0) * t) * k)
        return anchors[-1][1] * k, anchors[-1][2] * k
    return at


# ------------------------------------------------------------------------------------------------ hafts and their caps

def haft(P, kind, spec):
    """medium-handle and long-handle (and short-handle under a blunt head): an eight-sided haft, a sleeve in bands
    where the hands hold it. Iron bands and riveted langets under the head; bronze, the langets pointed; runes on
    dark plates along the haft; garnets in the sleeve's ends."""
    tier, r, top, butt = P.tier, spec["r"], spec["top"], spec["butt"]
    oval = 1.0 if spec["family"] == "spear" else 0.92
    metal, trim = P.m("metal"), P.m("trim")
    fitting = metal if tier < 2 else trim
    f = r * 0.98                                                   # the flats' distance
    _eight(P.piece("shaft", 30.0), [(butt, f * 0.98), (butt + 0.04, f), (top - spec.get("seat", 0.004), f * 0.96)], P.m("body"), oval)
    # The sleeve under the hands, in bands.
    high = 0.066
    low = (spec["hand2"] if spec.get("two") else 0.0) - 0.066
    low = max(low, butt + 0.030)
    _eight(P.piece("sleeve", 30.0), [(high, f + 0.0004), (high - 0.004, f + 0.0018), (low + 0.004, f + 0.0018), (low, f + 0.0004)], P.m("wrap"), oval)
    ridges = P.piece("ridges", 30.0)
    count = max(1, round((high - low) / 0.042) - 1)
    for i in range(count):
        _eight_band(ridges, high - (high - low) * (i + 1) / (count + 1), f + 0.0018, 0.0090, 0.0020, P.m("wrap"), oval)
    if tier >= 1:
        im = P.piece("ferrules", 30.0)
        _eight_band(im, high + 0.004, f + 0.0006, 0.0100, 0.0034, fitting, oval)
        _eight_band(im, low - 0.004, f + 0.0006, 0.0100, 0.0034, fitting, oval)
    socket_low = top - spec["socket"]
    room = socket_low - high - 0.02
    y = f * oval
    if tier >= 1 and spec["family"] != "flail" and room > 0.09:
        # Langets: a strap down the front and the back under the head, riveted; from rare its end a point.
        im = P.piece("langets")
        span = min(0.17 if spec.get("two") or spec["family"] == "spear" else 0.105, room - 0.02)
        wide = f * 0.34
        for face in (-1, 1):
            if tier >= 2:
                outline = [(-wide, 0.012), (-wide, -span + 0.028), (-wide * 1.75, -span + 0.018), (0.0, -span), (wide * 1.75, -span + 0.018),
                           (wide, -span + 0.028), (wide, 0.012)]
            else:
                outline = [(-wide, 0.012), (-wide, -span), (wide, -span), (wide, 0.012)]
            F.plate_xz(im, outline, 0.0030, 0.0010, fitting, at=(0.0, socket_low), y=face * (y + 0.0008))
            for i in range(2 if span < 0.12 else 3):
                K.bead(im, (0.0, face * (y + 0.0026), socket_low - 0.014 - (span - 0.060) * i / 2), 0.0026, fitting, seg=8)
    if tier >= 3:
        # Runes on dark plates along the haft, each between two bands.
        plates, runes, bands = P.piece("niello"), P.piece("runes"), P.piece("rune-bands", 30.0)
        zone_low, zone_high = high + 0.05, socket_low - (0.22 if spec.get("two") or spec["family"] == "spear" else 0.15)
        count = 3 if zone_high - zone_low > 0.34 else 2 if zone_high - zone_low > 0.14 else 1 if zone_high - zone_low > 0.02 else 0
        places = [zone_low + (zone_high - zone_low) * (i + 0.5) / count for i in range(count)]
        if butt < low - 0.14:
            places.append((butt + low) / 2)
        for i, z in enumerate(places):
            for face, angle in ((-1, 0.0), (1, 180.0)):
                _rune_plate(P, plates, runes, 2 + i * 2 + (face > 0), f * 0.30, z - 0.019, z + 0.019, y, angle)
            for end in (-1, 1):
                _eight_band(bands, z + end * 0.0245, f, 0.0056, 0.0022, trim, oval)
    if tier >= 4:
        im = P.piece("stones")
        for z in (high + 0.004, low - 0.004):
            K.face_gems(im, 0.0, z, y + 0.0040, 0.0046, P.m("gem"), facets=4)


def butt_cap(P, kind, spec):
    """pommel on a hafted weapon: an eight-sided sleeve over the haft's butt and a wedge foot, as the swords' pommel."""
    tier, r = P.tier, spec["r"]
    k = 1.12 if spec.get("two") else 0.84 if spec.get("small") or spec["family"] == "flail" else 0.94
    oval = 1.0 if spec["family"] == "spear" else 0.92
    fitting = P.m("metal") if tier < 2 else P.m("trim")
    _eight(P.piece("sleeve", 30.0), [(0.034, r + 0.0014), (0.030, r + 0.0032), (0.004, r + 0.0032), (0.000, r + 0.0014)], fitting, oval)
    top = (r + 0.0040) * C4
    _pommel(P, 0.003, 0.036 * k, top, top + 0.0105 * k, oval * 0.92, k)


# ------------------------------------------------------------------------------------------------ axe heads

def axe_head(P, kind, spec):
    """axe-head: two bits on a square eye, the fore bit broad, the back bit small, all in straight lines. Bands close
    the eye and the bits are riveted; bronze, two chevrons on the cheek and a square garnet on the eye; runes on a
    dark plate on the cheek and a point on the eye's top; the hold's badge on the eye, the rivets garnets."""
    tier, k, r, eye_len = P.tier, spec["head"], spec["r"], spec["socket"]
    body, edge, trim = P.m("body"), P.m("edge"), P.m("trim")
    fitting = edge if tier < 2 else trim
    rx, ry = r + 0.0078, r * 0.92 + 0.0066
    squeeze = ry / rx
    _square(P.piece("eye", 30.0), [(rx * 0.90, -eye_len), (rx, -eye_len + 0.006), (rx, 0.004), (rx * 0.86, 0.011), (0.0, 0.011)], body, squeeze)
    kink = 12 / 34
    fore = P.piece("blade", 30.0)
    point, half = F.axe_blade(fore, _segments([(0, 0.010, -0.074), (kink, 0.064, -0.088), (1, 0.150, -0.160)], k),
                              _segments([(0, 0.010, -0.010), (kink, 0.064, 0.004), (1, 0.150, 0.068)], k), 0.006 * k,
                              Curve1([(0.0, 0.0240 * k), (0.30, 0.0130 * k), (1.0, 0.0080 * k)]), (body, edge))
    back = P.piece("back-bit", 30.0)
    bpoint, bhalf = F.axe_blade(back, _segments([(0, -0.010, -0.068), (kink, -0.046, -0.078), (1, -0.098, -0.120)], k),
                                _segments([(0, -0.010, -0.016), (kink, -0.046, -0.006), (1, -0.098, 0.032)], k), -0.004 * k,
                                Curve1([(0.0, 0.0200 * k), (0.30, 0.0110 * k), (1.0, 0.0070 * k)]), (body, edge), nu=24, nv=16)
    # Rivets through the bits by the eye.
    rivets = P.piece("rivets")
    spots = [(point, half, 0.20, 0.26), (point, half, 0.20, 0.74), (bpoint, bhalf, 0.22, 0.5)]
    for at, thick, u, v in spots:
        x, z = at(u, v)
        if tier >= 4:
            K.face_gems(rivets, x, z, thick(u, v) + 0.0002, 0.0048 * (0.6 + 0.4 * k), P.m("gem"), facets=4)
        else:
            for face in (-1, 1):
                K.bead(rivets, (x, face * (thick(u, v) + 0.0004), z), 0.0040 * (0.6 + 0.4 * k), body if tier == 0 else fitting, seg=8)
    if tier >= 1:
        bands = P.piece("bands", 30.0)
        for z in (-eye_len + 0.010, -0.004):
            _square(bands, [(rx - 0.0004, z - 0.0048), (rx + 0.0026, z - 0.0030), (rx + 0.0026, z + 0.0030), (rx - 0.0004, z + 0.0048)], fitting, squeeze)
    if tier >= 2:
        marks = P.piece("chevrons")
        for u in (0.60, 0.72):
            x, z = point(u, 0.5)
            size = 0.036 * k
            arrow = [(zz, -xx) for xx, zz in chevron(size)]              # pointing to the edge
            for face in (-1, 1):
                F.plate_xz(marks, arrow, 0.0022, 0.0006, trim, at=(x, z), y=face * (half(u, 0.5) + 0.0003))
    if 2 <= tier < 4:
        seat = P.piece("setting")
        w = rx * 0.50
        for face in (-1, 1):
            F.plate_xz(seat, _chamfered([(-w, -w), (w, -w), (w, w), (-w, w)], w * 0.28), 0.0036, 0.0012, trim, at=(0.0, -eye_len * 0.50),
                       y=face * (ry + 0.0006))
        K.face_gems(P.piece("stone"), 0.0, -eye_len * 0.50, ry + 0.0022, w * 0.78, P.m("gem"), facets=4)
    if tier >= 3:
        plates, runes = P.piece("niello"), P.piece("runes")
        u = 0.40
        x, mid = point(u, 0.5)
        wide, tall = 0.0105 * k, 0.0300 * k
        for face in (-1, 1):
            F.plate_xz(plates, _chamfered([(-wide, -tall), (wide, -tall), (wide, tall), (-wide, tall)], 0.0030 * k), 0.0024, 0.0006, P.m("dark"),
                       at=(x, mid), y=face * (half(u, 0.5) + 0.0002))
            size = 0.0118 * k
            for i in range(3):
                z = mid - tall + 2 * tall * (i + 0.5) / 3
                rune(runes, 1 + i * 2 + (face > 0), x, z - size * 0.8, size * 0.92, face * (half(u, 0.5) + 0.0014), P.m("rune"))
        _square(P.piece("point", 30.0), [(rx * 0.80, 0.010), (0.0, 0.010 + 0.040 * (0.6 + 0.4 * k))], trim, squeeze)
    if tier >= 4:
        hold_badge(P, rx * 0.98, 0.0040, ry + 0.0006, (0.0, -eye_len * 0.50))


# ------------------------------------------------------------------------------------------------ blunt heads

def blunt_head(P, kind, spec):
    """blunt-head: the mace's eight-sided studded block, the greathammer's banded block, the greatclub's four-sided
    studded tower, the flail's studded weight on its chain."""
    {"mace": _mace, "hammer": _hammer, "knob": _knob, "flail": _flail}[spec["family"]](P, spec)


def _collar(P, spec, low, high, extra=0.0065):
    """The eight-sided sleeve a head grips the haft with, from `low` to `high` (z from the haft's top)."""
    r = spec["r"]
    _eight(P.piece("collar", 30.0), [(low, r + extra * 0.55), (low + 0.005, r + extra), (high, r + extra)], P.m("body"))


def _gem_on(im, centre, normal, radius, mat, facets=4, height=0.55):
    """A cut stone on a face whose normal lies in the XY plane."""
    angle = math.degrees(math.atan2(normal[1], normal[0]))
    K.gem(im, centre, radius, facets=facets, mat=mat, axis_matrix=ROT("Z", angle) @ ROT("Y", 90), back=False, turn=math.pi / facets,
          height=height)


def _mace(P, spec):
    tier, r = P.tier, spec["r"]
    body, edge, trim = P.m("body"), P.m("edge"), P.m("trim")
    fitting = edge if tier < 2 else trim
    low, high, flat = 0.012, 0.094, 0.0440
    _eight(P.piece("head", 30.0), [(-0.050, r + 0.0035), (-0.045, r + 0.0065), (-0.026, r + 0.0065), (-0.014, 0.0290), (low, flat), (high, flat),
                                   (0.112, 0.0340), (0.122, 0.0210)], body, turn=22.5)
    # Two rows of four-sided studs, one on every face.
    studs = P.piece("studs", 35.0)
    point = body if tier == 0 else fitting
    for z in (low + 0.019, high - 0.019):
        for i in range(8):
            a = math.radians(45.0 * i)
            n = Vector((math.cos(a), math.sin(a), 0.0))
            F.stud(studs, n * flat + Vector((0, 0, z)), n, (0, 0, 1), 0.0112, 0.0200, point)
    top = P.piece("top")
    if tier < 4:
        F.stud(top, (0.0, 0.0, 0.122), (0, 0, 1), (1, 0, 0), 0.0150, 0.024 if tier else 0.014, point)
    if tier >= 1:
        bands = P.piece("bands", 30.0)
        _eight_band(bands, low + 0.002, flat, 0.0080, 0.0026, fitting)
        _eight_band(bands, high - 0.002, flat, 0.0080, 0.0026, fitting)
        _eight_band(bands, -0.0375, r + 0.0065, 0.0090, 0.0026, fitting)
    if tier >= 2:
        # A girdle between the rows, a square garnet on each of its four main faces.
        _eight_band(P.piece("girdle", 30.0), (low + high) / 2, flat, 0.0150, 0.0030, trim)
        stones = P.piece("stones")
        for i in range(4):
            a = math.radians(90.0 * i)
            n = Vector((math.cos(a), math.sin(a), 0.0))
            _gem_on(stones, n * (flat + 0.0028) + Vector((0, 0, (low + high) / 2)), n, 0.0066, P.m("gem"))
    if tier >= 3:
        # Runes on the girdle's other faces; battlements on the block's shoulder.
        plates, runes = P.piece("niello"), P.piece("runes")
        for i in range(4):
            _rune_plate(P, plates, runes, 1 + i * 3, 0.0085, (low + high) / 2 - 0.0058, (low + high) / 2 + 0.0058, flat + 0.0030, 45.0 + 90.0 * i)
        _merlons(P.piece("battlements"), flat - 0.0015, high + 0.0015, 0.0150, 0.0190, 0.0085, 8, trim)
    if tier >= 4:
        _heart(P, "heart", 0.1215, 0.0150)


def _hammer(P, spec):
    tier, r = P.tier, spec["r"]
    body, edge, trim = P.m("body"), P.m("edge"), P.m("trim")
    fitting = edge if tier < 2 else trim
    cz, hy, hz, long = -0.066, 0.0520, 0.0640, 0.140
    waist = 0.84
    stations = [(-long, hy * 0.90, hz * 0.90, cz), (-long + 0.007, hy, hz, cz), (-long + 0.048, hy, hz, cz),
                (-long + 0.052, hy * waist, hz * waist, cz), (long - 0.052, hy * waist, hz * waist, cz), (long - 0.048, hy, hz, cz),
                (long - 0.007, hy, hz, cz), (long, hy * 0.90, hz * 0.90, cz)]
    F.block_x(P.piece("block", 30.0), stations, body, corner=0.0150, steps=1)
    _collar(P, spec, -0.170, cz - hz * waist + 0.004, extra=0.0075)
    _square(P.piece("top", 30.0), [(r + 0.0085, cz + hz * waist - 0.004), (r + 0.0085, 0.003), (r + 0.0050, 0.010), (0.0, 0.010)],
            body if tier < 3 else trim)
    # The cheek plates where the haft passes, riveted at their corners.
    px, pz = 0.040, hz * waist - 0.012
    y = hy * waist
    rivets = P.piece("rivets")
    for sx in (-1, 1):
        for sz in (-1, 1):
            if tier >= 4:
                K.face_gems(rivets, sx * (px - 0.010), cz + sz * (pz - 0.010), y + 0.0030, 0.0056, P.m("gem"), facets=4)
            else:
                for face in (-1, 1):
                    K.bead(rivets, (sx * (px - 0.010), face * (y + (0.0036 if tier else 0.0006)), cz + sz * (pz - 0.010)), 0.0052,
                           body if tier == 0 else fitting, seg=8)
    if tier >= 1:
        cheeks = P.piece("cheeks")
        for face in (-1, 1):
            # The legendary's plate is the dark ground the hold's badge stands on.
            F.plate_xz(cheeks, _chamfered([(-px, -pz), (px, -pz), (px, pz), (-px, pz)], 0.0080), 0.0060, 0.0016,
                       P.m("dark") if tier >= 4 else fitting, at=(0.0, cz), y=face * y)
        # A band about each head.
        bands = P.piece("bands", 30.0)
        for sign in (-1, 1):
            xa, xb = sorted((sign * (long - 0.057), sign * (long - 0.045)))
            F.block_x(bands, [(xa, hy + 0.0030, hz + 0.0030, cz), (xb, hy + 0.0030, hz + 0.0030, cz)], fitting, corner=0.0165, steps=1)
        _eight_band(bands, -0.160, r + 0.0075, 0.0090, 0.0026, fitting)
    if 2 <= tier < 4:
        K.face_gems(P.piece("stone"), 0.0, cz, y + 0.0030, 0.0125, P.m("gem"), facets=4)
    if tier >= 2:
        marks = P.piece("chevrons")
        for sign in (-1, 1):
            arrow = [(sign * zz, -xx) for xx, zz in chevron(0.050)]       # pointing to the head
            for face in (-1, 1):
                F.plate_xz(marks, arrow, 0.0026, 0.0007, trim, at=(sign * (px + 0.026), cz), y=face * (y + 0.0004))
    if tier >= 3:
        # A rune on a dark plate on each head's front and back.
        plates, runes = P.piece("niello"), P.piece("runes")
        for i, sign in enumerate((-1, 1)):
            for face, angle in ((-1, 0.0), (1, 180.0)):
                plate, marks = IM("plate"), IM("marks")
                x = sign * (long - 0.0250) * (1 if face < 0 else -1)
                K.slab(plate, _chamfered([(x - 0.0135, cz - 0.030), (x + 0.0135, cz - 0.030), (x + 0.0135, cz + 0.030), (x - 0.0135, cz + 0.030)], 0.0040),
                       0.0020, 0.0005, mat=P.m("dark"), y=-(hy + 0.0002))
                rune(marks, 2 + i * 3 + (face > 0), x, cz - 0.0136, 0.0170, -(hy + 0.0012), P.m("rune"))
                _on_face(plates, plate, angle)
                _on_face(runes, marks, angle)
    if tier >= 4:
        hold_badge(P, 0.0330, 0.0046, y + 0.0030, (0.0, cz))
        faces = P.piece("face-stones")
        for sign in (-1, 1):
            _gem_on(faces, (sign * (long - 0.0004), 0.0, cz), (sign, 0, 0), 0.0240, P.m("gem"), height=0.40)
            F.block_x(faces, [(sign * (long - 0.002), 0.0300, 0.0300, cz), (sign * (long + 0.0030), 0.0285, 0.0285, cz)][::sign], trim,
                      corner=0.0060, steps=1)


def _cut_square(im, stations, cut, mat, cap=True):
    """A four-sided body along Z through (z, a flat's distance), its corners cut by `cut`."""
    rings = []
    for z, f in stations:
        c = min(cut, f * 0.45)
        rings.append([Vector((x, y, z)) for x, y in ((f, -(f - c)), (f, f - c), (f - c, f), (-(f - c), f), (-f, f - c), (-f, -(f - c)),
                                                     (-(f - c), -f), (f - c, -f))])
    K.loft(im, rings, mat=mat, cap_start=mat if cap else None, cap_end=mat if cap else None)


def _knob(P, spec):
    tier, r = P.tier, spec["r"]
    body, edge, trim = P.m("body"), P.m("edge"), P.m("trim")
    fitting = edge if tier < 2 else trim
    # A four-sided tower widening to its top, its corners cut; four rows of studs, one on every face.
    sides = [(0.000, 0.0290), (0.090, 0.0375), (0.200, 0.0455), (0.238, 0.0475)]

    def flat_at(z):
        for (z0, f0), (z1, f1) in zip(sides, sides[1:]):
            if z <= z1:
                return f0 + (f1 - f0) * (z - z0) / (z1 - z0), (f1 - f0) / (z1 - z0)
        return sides[-1][1], 0.0
    _collar(P, spec, -0.045, -0.012, extra=0.0075)
    head = P.piece("head", 25.0)
    _cut_square(head, [(-0.016, r + 0.0060), (-0.008, 0.0260)] + sides + [(0.247, 0.0440), (0.252, 0.0300)], 0.0085, body)
    studs = P.piece("studs", 35.0)
    point = body if tier == 0 else fitting
    for row, z in enumerate((0.040, 0.094, 0.148, 0.202)):
        f, slope = flat_at(z)
        size = 0.0125 + 0.0016 * row
        for i in range(4):
            a = math.radians(90.0 * i)
            n = Vector((math.cos(a), math.sin(a), -slope))
            F.stud(studs, Vector((f * math.cos(a), f * math.sin(a), z)), n, (0, 0, 1), size, size * 1.7, point)
    if tier < 4:
        F.stud(studs, (0, 0, 0.251), (0, 0, 1), (1, 0, 0), 0.0190, 0.0260 if tier else 0.0150, point)
    if tier >= 1:
        bands = P.piece("bands", 25.0)
        for z, tall in ((0.010, 0.012), (0.228, 0.012)):
            f = flat_at(z)[0]
            _cut_square(bands, [(z - tall / 2, f - 0.001), (z - tall / 2 + 0.002, f + 0.0030), (z + tall / 2 - 0.002, f + 0.0030), (z + tall / 2, f - 0.001)],
                        0.0095, fitting, cap=False)
        _eight_band(bands, -0.034, r + 0.0075, 0.0090, 0.0026, fitting)
    if tier >= 2:
        stones = P.piece("stones")
        z = 0.121
        f = flat_at(z)[0]
        for i in range(4):
            a = math.radians(90.0 * i)
            n = Vector((math.cos(a), math.sin(a), 0.0))
            plate = IM("seat")
            K.slab(plate, _chamfered([(-0.0100, z - 0.0100), (0.0100, z - 0.0100), (0.0100, z + 0.0100), (-0.0100, z + 0.0100)], 0.0030), 0.0040, 0.0012,
                   mat=trim, y=-(f + 0.0006))
            _on_face(stones, plate, 90.0 * i + 90.0)
            _gem_on(stones, n * (f + 0.0024) + Vector((0, 0, z)), n, 0.0074, P.m("gem"))
    if tier >= 3:
        # Runes between the upper rows, and battlements about the top: the tower of the hold.
        plates, runes = P.piece("niello"), P.piece("runes")
        z = 0.175
        f = flat_at(z)[0]
        for i in range(4):
            _rune_plate(P, plates, runes, 1 + i * 3, 0.0100, z - 0.0110, z + 0.0110, f, 90.0 * i)
        _merlons(P.piece("battlements"), flat_at(0.238)[0] + 0.0034, 0.2330, 0.0220, 0.0260, 0.0100, 4, trim)
    if tier >= 4:
        _heart(P, "heart", 0.2510, 0.0170)


def _flail(P, spec):
    import rt
    tier, r = P.tier, spec["r"]
    body, edge, trim, steel = P.m("body"), P.m("edge"), P.m("trim"), P.m("steel")
    fitting = edge if tier < 2 else trim
    # The eight-sided cap on the haft's top with its staple; the chain is plain iron whatever the weight is made of.
    _eight(P.piece("cap", 30.0), [(-0.035, r + 0.0030), (-0.031, r + 0.0055), (0.002, r + 0.0055), (0.010, r + 0.0030), (0.013, r * 0.4)],
           steel if tier < 2 else trim)
    chain = P.piece("chain", 40.0)
    F.link(chain, (0.0, 0.0, 0.018), 0.026, 0.020, 0.0030, steel, matrix=ROT("Z", 90))
    path = rt.FLAIL_PATH
    pts = K.curve_points(path, 40)
    for i in range(4):
        j = round(4 + 31 * (i + 0.5) / 4)
        x, z = pts[j]
        ahead, behind = pts[min(j + 2, 39)], pts[max(j - 2, 0)]
        lean = math.degrees(math.atan2(ahead[0] - behind[0], ahead[1] - behind[1]))
        F.link(chain, (x, 0.0, z), 0.030, 0.019, 0.0030, steel, matrix=ROT("Y", lean) @ ROT("Z", 0 if i % 2 else 90))
    bx, bz, radius = path[-1][0] + 0.004, path[-1][1] - 0.058, 0.0460
    F.link(chain, (bx - 0.002, 0.0, bz + radius + 0.0080), 0.0280, 0.018, 0.0030, steel)     # long enough to meet the last link
    # The weight: an eight-sided block, its ends cut to slopes; a stud on every main face and under it.
    weight = IM("weight")
    F.rod(weight, [(-radius, 0.0), (-radius, radius * 0.52 * C8), (-radius * 0.46, radius * C8), (radius * 0.46, radius * C8),
                   (radius, radius * 0.52 * C8), (radius, 0.0)][1:-1], body, seg=8)
    P.piece("weight", 30.0).merge(weight, MOVE(bx, 0, bz) @ ROT("Z", 22.5))
    studs = P.piece("studs", 35.0)
    point = body if tier < 2 else trim
    centre = Vector((bx, 0.0, bz))
    for i in range(4):                                             # on the faces between the main ones: none points at the haft
        a = math.radians(45.0 + 90.0 * i)
        n = Vector((math.cos(a), math.sin(a), 0.0))
        F.stud(studs, centre + n * radius, n, (0, 0, 1), 0.0150, 0.0280, point)
    if tier < 4:
        F.stud(studs, centre + Vector((0, 0, -radius)), (0, 0, -1), (1, 0, 0), 0.0150, 0.0300 if tier < 3 else 0.0460, point)
    if tier >= 1:
        _eight_band(P.piece("bands", 30.0), -0.024, r + 0.0055, 0.0075, 0.0024, fitting)
    if tier >= 2:
        stones = P.piece("stones")
        for i in range(4):
            a = math.radians(90.0 * i)
            n = Vector((math.cos(a), math.sin(a), 0.0))
            _gem_on(stones, centre + n * (radius - 0.0004), n, 0.0115, P.m("gem"))
    if tier >= 3:
        rims = IM("rims")
        for z in (-radius * 0.46, radius * 0.46):
            _eight_band(rims, z, radius, 0.0070, 0.0026, trim)
        P.piece("rims", 30.0).merge(rims, MOVE(bx, 0, bz))
        _merlons(P.piece("battlements"), r + 0.0085, -0.0330, 0.0120, 0.0085, 0.0050, 8, trim)
    if tier >= 4:
        heart = IM("heart")
        K.lathe(heart, [(0.0190, 0.0), (0.0190, -0.0050), (0.0150, -0.0070)], seg=6, mat=trim)
        K.gem(heart, (0.0, 0.0, -0.0050), 0.0150, facets=6, mat=P.m("gem"), axis_matrix=ROT("X", 180), back=False, height=1.25, table=0.30)
        P.piece("heart").merge(heart, MOVE(bx, 0, bz - radius))


# ------------------------------------------------------------------------------------------------ spearheads

def spearhead(P, kind, spec):
    """spearhead: a broad diamond in straight lines with a midrib, on an eight-sided socket; the lance's is longer and
    wears an eight-sided collar. Bands; a bronze rib, two lugs under the diamond and a square garnet; runes on a dark
    plate down the socket; the hold's badge on the diamond's root."""
    tier, r, socket = P.tier, spec["r"], spec["socket"]
    lance = spec.get("lance")
    body, edge, trim = P.m("body"), P.m("edge"), P.m("trim")
    fitting = edge if tier < 2 else trim
    length = 0.40 if lance else 0.31
    broad, at = (0.0370, 0.25) if lance else (0.0440, 0.29)

    def outline(s):
        w = 0.0115 + (broad - 0.0115) * s / at if s < at else broad * (1 - (s - at) / (1 - at)) + 0.0004
        return -w, w
    rib = body if tier == 0 else edge if tier == 1 else P.m("inlay")
    F.leaf(P.piece("leaf", 14.0), length, outline, (0.0180, 0.0080), (body, edge, rib), rib=0.0046, point=0.10, bevel=0.30, root=-0.004,
           dense=((at - 0.03, at + 0.03),))
    _eight(P.piece("socket", 30.0), [(-socket, r + 0.0030), (-socket + 0.005, r + 0.0052), (-socket * 0.45, r + 0.0046), (-0.012, 0.0125),
                                     (0.016, 0.0105), (0.020, 0.0040)], body)
    if lance:
        # The collar: eight sides flaring toward the hand.
        z0 = -socket + 0.012
        _eight(P.piece("collar", 30.0), [(z0, r + 0.0050), (z0 - 0.040, 0.0290), (z0 - 0.096, 0.0600), (z0 - 0.110, 0.0640), (z0 - 0.114, 0.0600)],
               body, mats=[body, body, fitting if tier >= 1 else body, fitting if tier >= 1 else body])
    if tier >= 1:
        bands = P.piece("bands", 30.0)
        _eight_band(bands, -socket + 0.010, r + 0.0050, 0.0085, 0.0024, fitting)
        _eight_band(bands, -0.014, 0.0126, 0.0070, 0.0022, fitting)
    if tier >= 2:
        # Two lugs under the diamond, in straight lines.
        lugs = P.piece("lugs")
        for sign in (-1, 1):
            K.slab(lugs, [(sign * 0.0090, -0.026), (sign * 0.0400, -0.010), (sign * 0.0400, 0.000), (sign * 0.0090, 0.006)], 0.0120, 0.0022, mat=trim)
    if 2 <= tier:
        K.face_gems(P.piece("stone"), 0.0, -socket * 0.30, (r + 0.0048), 0.0060, P.m("gem"), facets=4)
    if tier >= 3:
        plates, runes = P.piece("niello"), P.piece("runes")
        for face, angle in ((-1, 0.0), (1, 180.0)):
            _rune_plate(P, plates, runes, 3 + (face > 0), (r + 0.0046) * 0.30, -socket + 0.018, -socket * 0.42, r + 0.0048, angle, count=2)
    if tier >= 4:
        hold_badge(P, 0.0235, 0.0036, 0.0120, (0.0, length * 0.115), peaks=True)


# ------------------------------------------------------------------------------------------------ the quarterstaff

def _ridged_sleeve(P, f, high, low, oval=1.0):
    """The sleeve under the hands: eight sides in the maker's wrap, ridged like the swords' grips."""
    _eight(P.piece("sleeve", 30.0), [(high, f + 0.0004), (high - 0.004, f + 0.0018), (low + 0.004, f + 0.0018), (low, f + 0.0004)], P.m("wrap"), oval)
    ridges = P.piece("ridges", 30.0)
    count = max(1, round((high - low) / 0.042) - 1)
    for i in range(count):
        _eight_band(ridges, high - (high - low) * (i + 1) / (count + 1), f + 0.0018, 0.0090, 0.0020, P.m("wrap"), oval)


def staff_shaft(P, kind, spec):
    """staff-shaft as a quarterstaff's main part: an eight-sided shaft. Bands in thirds; bronze bands and chevrons
    toward the caps; runes on dark plates beside the bands; garnets in the bands."""
    tier, r, top, butt, cap = P.tier, spec["r"], spec["top"], spec["butt"], spec["cap"]
    metal, trim = P.m("metal"), P.m("trim")
    fitting = metal if tier < 2 else trim
    f = r * 0.98
    _eight(P.piece("shaft", 30.0), [(butt, f), (top, f)], P.m("body"))
    high, low = 0.066 + 0.02, spec["hand2"] - 0.066 - 0.02
    upper, lower = (top - cap + high) / 2, (butt + cap + low) / 2
    if tier >= 1:
        im = P.piece("bands", 30.0)
        for z in (upper, lower):
            _eight_band(im, z, f, 0.0110, 0.0030, fitting)
    if tier >= 2:
        marks = P.piece("chevrons")
        size = f * math.tan(math.pi / 8) * 1.75
        for z, way in ((top - cap - 0.018, 1), (butt + cap + 0.018, -1)):
            for i in range(3):
                for face in (-1, 1):
                    F.plate_xz(marks, [(x, way * zz) for x, zz in chevron(size, 0.36)], 0.0024, 0.0006, trim, at=(0.0, z - way * i * size * 0.72),
                               y=face * (f + 0.0003))
    if tier >= 3:
        plates, runes = P.piece("niello"), P.piece("runes")
        for i, z in enumerate((upper + 0.040, upper - 0.040, lower + 0.040, lower - 0.040)):
            for face, angle in ((-1, 0.0), (1, 180.0)):
                _rune_plate(P, plates, runes, 1 + i * 2 + (face > 0), f * 0.30, z - 0.020, z + 0.020, f, angle)
    if tier >= 4:
        im = P.piece("stones")
        for z in (upper, lower):
            K.face_gems(im, 0.0, z, f + 0.0034, 0.0050, P.m("gem"), facets=4)


def staff_caps(P, kind, spec):
    """reinforcement on a quarterstaff: an eight-sided cap swelling to a block on each end, and the sleeve under the
    hands. Rims; bronze rims and a square garnet in each cap; battlements about each end; the hold's stone on each."""
    tier, r, top, butt, cap = P.tier, spec["r"], spec["top"], spec["butt"], spec["cap"]
    metal, edge, trim = P.m("metal"), P.m("metal.edge"), P.m("trim")
    fitting = edge if tier < 2 else trim
    f = r * 0.98
    high, low = 0.066, spec["hand2"] - 0.066
    _ridged_sleeve(P, f, high, low)
    block = f + 0.0075
    for name, end, way in (("top", top, 1), ("foot", butt, -1)):
        _eight(P.piece(f"cap-{name}", 30.0), [(end - way * cap, f + 0.0022), (end - way * (cap - 0.005), f + 0.0040), (end - way * 0.030, f + 0.0040),
                                              (end - way * 0.022, block), (end + way * 0.004, block), (end + way * 0.010, block - 0.0050)], metal)
        if tier >= 1:
            bands = P.piece(f"bands-{name}", 30.0)
            _eight_band(bands, end - way * (cap - 0.010), f + 0.0040, 0.0085, 0.0024, fitting)
            _eight_band(bands, end - way * 0.009, block, 0.0100, 0.0024, fitting)
        if tier >= 2:
            K.face_gems(P.piece(f"stone-{name}"), 0.0, end - way * (cap * 0.5 + 0.012), f + 0.0044, 0.0066, P.m("gem"), facets=4)
        if tier >= 3:
            walls = IM("walls")
            _merlons(walls, block + 0.0012, 0.0030, 0.0130, 0.0125, 0.0060, 8, trim)
            P.piece(f"battlements-{name}").merge(walls, MOVE(0, 0, end) @ ROT("X", 0 if way > 0 else 180))
        if tier >= 4:
            _heart(P, f"heart-{name}", end + way * 0.010, 0.0115, way)
    if tier >= 1:
        im = P.piece("ferrules", 30.0)
        for z in (high + 0.004, low - 0.004):
            _eight_band(im, z, f + 0.0006, 0.0100, 0.0034, metal if tier < 2 else trim)


# ------------------------------------------------------------------------------------------------ on a bow, on a crossbow

def _six_ring(im, radius, wire, mat, matrix):
    """The hold's six-sided ring, a corner up (after the matrix has stood it up)."""
    K.torus(im, radius, wire, mat, seg=6, around=4, matrix=matrix)


def _cut_rect(im, stations, cut, mat, cap=True):
    """A four-sided body along Z through (z, half its depth in X, half its width in Y), its corners cut by `cut`."""
    rings = []
    for z, fx, fy in stations:
        c = min(cut, fx * 0.45, fy * 0.45)
        rings.append([Vector((x, y, z)) for x, y in ((fx, -(fy - c)), (fx, fy - c), (fx - c, fy), (-(fx - c), fy), (-fx, fy - c), (-fx, -(fy - c)),
                                                     (-(fx - c), -fy), (fx - c, -fy))])
    K.loft(im, rings, mat=mat, cap_start=mat if cap else None, cap_end=mat if cap else None)


def bow_grip(P, kind, spec):
    """reinforcement on a bow: an eight-sided sleeve under the hand, riveted. Its ends square iron blocks; bronze
    blocks and a square garnet; a rune on a dark inset in each block; the hold's six-sided ring to aim through."""
    tier, g = P.tier, spec["grip"]
    metal, trim = P.m("metal"), P.m("trim")
    fitting = metal if tier < 2 else trim
    rx, ry = spec["deep"][0] + 0.0038, spec["wide"][0] * 0.86 + 0.0038      # clear of the stave all round
    x0 = spec["grip_x"] + 0.004
    oval = ry / rx
    at = MOVE(x0, 0, 0)

    def put(name, piece, sharp=30.0):
        P.piece(name, sharp).merge(piece, at)
    sleeve, ridges = IM("sleeve"), IM("ridges")
    _eight(sleeve, [(g, rx - 0.0012), (g - 0.004, rx), (-g + 0.004, rx), (-g, rx - 0.0012)], P.m("wrap"), oval)
    for z in (g * 0.30, -g * 0.30):
        _eight_band(ridges, z, rx, 0.0090, 0.0020, P.m("wrap"), oval)
    put("sleeve", sleeve)
    put("ridges", ridges)
    out, tall, cut = 0.0030, 0.0240, 0.0050
    bx, by = rx + out, ry + out
    mid = g - 0.0080                                  # a block's middle: it ends 4 mm beyond the sleeve
    if tier >= 1:
        blocks = IM("blocks")
        for way in (-1, 1):
            z0, z1 = sorted((way * (mid - tall / 2), way * (mid + tall / 2)))
            _cut_rect(blocks, [(z0, bx - 0.0016, by - 0.0016), (z0 + 0.0020, bx, by), (z1 - 0.0020, bx, by), (z1, bx - 0.0016, by - 0.0016)], cut,
                      fitting)
        put("blocks", blocks)
    if tier < 3:
        rivets = IM("rivets")
        for z in (mid, -mid):
            for face in (-1, 1):
                K.bead(rivets, (0.0, face * ((by if tier else ry) + 0.0004), z), 0.0032, metal if tier < 2 else P.m("metal.edge"), seg=8)
        put("rivets", rivets)
    if tier >= 2:
        K.face_gems(P.piece("stone"), x0, 0.0, ry + 0.0006, 0.0076, P.m("gem"), facets=4)
    if tier >= 3:
        # A rune on a dark inset in each block, on both sides.
        plates, runes = IM("plates"), IM("runes")
        wide, high = bx - cut - 0.0016, tall / 2 - 0.0034
        size = min(wide * 1.5, high * 2 / 1.6 * 0.86)
        for i, zc in enumerate((mid, -mid)):
            for face in (-1, 1):
                K.slab(plates, _chamfered([(-wide, zc - high), (wide, zc - high), (wide, zc + high), (-wide, zc + high)], 0.0016), 0.0020, 0.0005,
                       mat=P.m("dark"), y=face * (by + 0.0002))
                rune(runes, 3 + i * 2 + (face > 0), 0.0, zc - size * 0.8, size, face * (by + 0.0012), P.m("rune"))
        put("niello", plates)
        put("runes", runes)
    if tier >= 4:
        # The hold's ring to aim through, standing on the grip's upper end beside the arrow's way, its stone on top.
        ring = P.piece("ring")
        cz = g + 0.012 + 0.0360
        _six_ring(ring, 0.0360, 0.0048, trim, MOVE(x0 + 0.004, 0, cz) @ ROT("Y", 90) @ ROT("Z", 0))
        K.gem(ring, (x0 + 0.004, 0.0, cz + 0.0360 + 0.0030), 0.0074, facets=6, mat=P.m("gem"), back=False, height=1.1, table=0.35)


def mechanism(P, kind, spec):
    """mechanism: a ridged steel prod in a square riveted housing, the lock (an eight-sided nut between two square
    plates, a straight trigger) and a square stirrup. Rims; bronze plates and tips and a square garnet on each lock
    plate; a rune on a dark inset each side of the stone and battlements on the housing; the hold's badge on the lock
    plates and its six-sided ring the bolt flies through."""
    import rt_xbow as X
    tier = P.tier
    body, edge, trim = P.m("body"), P.m("edge"), P.m("trim")
    fitting = edge if tier < 2 else trim
    pz, nx = X.prod_height(spec), spec["nut_x"]
    path = X.prod_path(spec)
    n = len(path)
    radii = [0.0040 + 0.0030 * (1 - abs(-1 + 2 * i / (n - 1)) ** 1.5) for i in range(n)]
    K.tube(P.piece("prod", 30.0), [(x, y, pz) for x, y in path], radii, seg=4, mat=body, reference=(0, 0, 1), flat=1.9)
    ends = P.piece("tips", 30.0)
    for i0, i1 in ((0, 1), (n - 1, n - 2)):
        a, b = Vector((path[i0][0], path[i0][1], pz)), Vector((path[i1][0], path[i1][1], pz))
        out = (a - b).normalized()
        K.tube(ends, [a - out * 0.018, a - out * 0.002, a + out * 0.008, a + out * 0.011], [0.0056, 0.0056, 0.0056, 0.0036], seg=4,
               mat=fitting, reference=(0, 0, 1), flat=1.8)
    # The housing the prod sits in, square about the stock's front.
    hw, hh, hc = X.stock_at(spec, 0.380)
    F.block_x(P.piece("housing", 30.0), [(0.3480, hw + 0.0010, hh + 0.0010, hc), (0.3510, hw + 0.0034, hh + 0.0034, hc),
                                         (0.4090, hw + 0.0034, hh + 0.0034, hc), (0.4120, hw + 0.0010, hh + 0.0010, hc)], body, corner=0.0040, steps=1)
    # The stirrup: a square loop ahead of the stock, in the prod's plane.
    loop = [(0.406, 0.0300, hc), (0.480, 0.0300, hc), (0.494, 0.0170, hc), (0.494, -0.0170, hc), (0.480, -0.0300, hc), (0.406, -0.0300, hc)]
    K.tube(P.piece("stirrup", 30.0), loop, 0.0048, seg=8, mat=body, reference=(0, 0, 1), flat=0.9)
    # The lock: the nut across the stock's top between two square plates, the trigger under it.
    w, h, cz = X.stock_at(spec, nx)
    top = cz + h
    lock = P.piece("lock")
    plate = _chamfered([(-0.040, top - 0.028), (0.040, top - 0.028), (0.040, top - 0.001), (-0.040, top - 0.001)], 0.0060)
    for face in (-1, 1):
        F.plate_xz(lock, plate, 0.0030, 0.0009, body if tier < 2 else trim, at=(nx, 0.0), y=face * (w + 0.0010))
    K.lathe(P.piece("nut", 30.0), [(0.0, -0.0150), (0.0092, -0.0150), (0.0106, -0.0132), (0.0106, 0.0132), (0.0092, 0.0150), (0.0, 0.0150)],
            seg=8, mat=edge, axis_matrix=MOVE(nx, 0, top - 0.0015) @ ROT("X", 90))
    K.tube(P.piece("trigger", 30.0), [(0.0500, 0, 0.036), (0.0535, 0, 0.012), (0.0740, 0, -0.007)], [0.0036, 0.0033, 0.0026], seg=4, mat=edge,
           reference=(0, 1, 0), flat=1.6)
    rivets = P.piece("rivets")
    for face in (-1, 1):
        for x, zz in ((0.362, hc + 0.009), (0.398, hc + 0.009), (0.362, hc - 0.009), (0.398, hc - 0.009)):
            K.bead(rivets, (x, face * (hw + 0.0034), zz), 0.0034, body if tier == 0 else fitting, seg=8)
        for dx in (-0.030, 0.030) if tier < 3 else ():
            K.bead(rivets, (nx + dx, face * (w + 0.0026), top - 0.0145), 0.0028, edge if tier < 2 else body, seg=8)
    if tier >= 1:
        rims = P.piece("rims", 30.0)
        for x in (0.3525, 0.4075):
            F.block_x(rims, [(x - 0.0026, hw + 0.0034, hh + 0.0034, hc), (x - 0.0014, hw + 0.0052, hh + 0.0052, hc),
                             (x + 0.0014, hw + 0.0052, hh + 0.0052, hc), (x + 0.0026, hw + 0.0034, hh + 0.0034, hc)], fitting, corner=0.0048, steps=1)
    if 2 <= tier < 4:
        K.face_gems(P.piece("stone"), nx, top - 0.0145, w + 0.0024, 0.0068, P.m("gem"), facets=4)
    if tier >= 3:
        # A rune on a dark inset each side of the lock plate's stone; battlements on the housing's top edges.
        plates, runes = P.piece("niello"), P.piece("runes")
        for face, angle in ((-1, 0.0), (1, 180.0)):
            plate, marks = IM("plate"), IM("marks")
            for i, dx in enumerate((-0.0225, 0.0225)):
                K.slab(plate, _chamfered([(dx - 0.0090, top - 0.0245), (dx + 0.0090, top - 0.0245), (dx + 0.0090, top - 0.0045),
                                          (dx - 0.0090, top - 0.0045)], 0.0020), 0.0016, 0.0004, mat=P.m("dark"), y=-(w + 0.0040))
                rune(marks, 2 + i * 3 + (face > 0), dx, top - 0.0145 - 0.0088, 0.0110, -(w + 0.0049), P.m("rune"))
            plates.merge(plate, MOVE(nx, 0, 0) @ ROT("Z", angle))
            runes.merge(marks, MOVE(nx, 0, 0) @ ROT("Z", angle))
        walls = P.piece("battlements")
        zt = hc + hh + 0.0030
        for face in (-1, 1):
            for x in (0.3620, 0.3980):
                K.slab(walls, [(x - 0.0075, zt), (x + 0.0075, zt), (x + 0.0075, zt + 0.0120), (x - 0.0075, zt + 0.0120)], 0.0065, 0.0012, mat=trim,
                       y=face * (hw + 0.0002))
    if tier >= 4:
        hold_badge(P, 0.0122, 0.0024, w + 0.0038, (nx, top - 0.0145), peaks=False, jewel=0.50)
        ring = P.piece("ring")
        cz = X.bolt_line(spec) + 0.0080
        _six_ring(ring, 0.0330, 0.0046, trim, MOVE(0.4075, 0, cz) @ ROT("Y", 90))
        K.gem(ring, (0.4075, 0.0, cz + 0.0330 + 0.0030), 0.0072, facets=6, mat=P.m("gem"), back=False, height=1.1, table=0.35)
