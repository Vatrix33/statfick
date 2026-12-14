# GM3 step 9: Hellmade parts (every role: heads, handles, guards, bodies, strings). "Ornament without a single flaw":
# everything symmetric and drawn with a ruler and a compass, long clean lines that end in scrolls, lozenges in rows.
# The old game's shapes kept: the blade with flared shoulders, the bar guard with scrolled ends, the wheel pommel with
# its stone, the banded haft, the six-flanged mace, the flame-shaped spear.
# The ladder (O3: one shape, each rarity adds finish and pieces): common the flawless bare shapes; uncommon gold bands;
# rare gold scrolls and curls and the ruby in its lozenge; epic horns of black horn, rows of lozenges and more rubies;
# legendary a crown of flames, the rubies and the flames' hearts alight.
import math

from mathutils import Matrix, Vector

import itemkit as K
from itemkit import IM, MOVE, ROT, Curve1, smoothstep
import forge as F
from bb import mitred, clipped, ramp
from ab import bow_arc, cornered, band

MAKER = "hellmade"


def lozenge(wide, tall):
    return [(wide / 2, 0.0), (0.0, tall / 2), (-wide / 2, 0.0), (0.0, -tall / 2)]


def spiral(centre, radius, turns, start, way=1, tight=0.32, n=None):
    """A scroll's points (x, z): from `radius` at the angle `start` (degrees), winding `way` (1 counter-clockwise as
    seen from the front) for `turns`, drawn in to radius * tight."""
    n = n or max(8, round(turns * 24))
    out = []
    for i in range(n + 1):
        t = i / n
        r = radius * (1 - (1 - tight) * t)
        a = math.radians(start) + way * 2 * math.pi * turns * t
        out.append((centre[0] + r * math.cos(a), centre[1] + r * math.sin(a)))
    return out


def flame(tall, wide, lean=0.0, sway=0.16, n=10):
    """A flame's outline (x across, z up) from its foot on z = 0: a tongue that swells and is drawn to a bent tip."""
    left, right = [], []
    for i in range(n):
        t = i / n
        w = wide / 2 * (0.72 + 0.48 * math.sin(math.pi * min(t / 0.5, 1.0))) * (1 - t ** 1.6)
        c = lean * tall * t * t + sway * wide * math.sin(2 * math.pi * t) * t
        left.append((c - w, tall * t))
        right.append((c + w, tall * t))
    tip = (lean * tall, tall)
    return right + [tip] + list(reversed(left))


def put_flame(P, flames, hearts, at, tall, wide, y, lean=0.0, depth=0.0030, glow=True):
    """A gold flame standing at (x, z) on the faces at depth y, its heart alight."""
    for face in (-1, 1):
        F.plate_xz(flames, flame(tall, wide, lean), depth, 0.0008, P.m("trim"), at=at, y=face * (y + depth / 2))
        if glow:
            F.plate_xz(hearts, flame(tall * 0.58, wide * 0.46, lean), 0.0012, 0.0003, P.m("rune"), at=(at[0], at[1] + tall * 0.06),
                       y=face * (y + depth + 0.0003))


def set_ruby(P, seats, stones, at, wide, tall, y, radius=None, faces=(-1, 1), field=False):
    """The ruby in its upright gold lozenge on the faces at depth y (`field`: on a gold ground, a lozenge of crimson
    enamel under the seat)."""
    radius = radius or min(wide, tall) * 0.30
    for face in faces:
        if field:
            F.plate_xz(seats, lozenge(wide * 1.55, tall * 1.42), 0.0020, 0.0005, P.m("dark"), at=at, y=face * (y + 0.0002))
        F.plate_xz(seats, lozenge(wide, tall), 0.0030, 0.0009, P.m("trim"), at=at, y=face * (y + 0.0010))
    K.face_gems(stones, at[0], at[1], y + 0.0024, radius, P.m("gem"), facets=8, both=len(faces) == 2, height=0.50, table=0.55)


def horn(im, base, tip, wide, mat, depth, bow=0.25, n=9):
    """A horn in the XZ plane from `base` to its `tip`, bowed to the left of that way by `bow` of its length."""
    a, b = Vector(base), Vector(tip)
    spine = bow_arc(a, b, (b - a).length * bow, n=n) + [tuple(b)]
    widths = [wide / 2 * (1 - i / n) ** 0.8 + 0.0006 for i in range(n + 1)]
    K.slab(im, K.ribbon_outline(spine, widths), depth, min(0.0016, depth * 0.3), mat=mat)


# ------------------------------------------------------------------------------------------------ blades

BLADES = {   # the shoulders' reach and the waist and belly (of the root's half width), where the point begins, the shoulders' rise and cut
    "longsword": dict(stem=0.84, lug=1.44, waist=0.80, belly=0.90, at=0.80, rise=0.036, cut=0.028, fuller=0.0030),
    "dagger": dict(stem=0.86, lug=1.40, waist=0.80, belly=0.92, at=0.60, rise=0.085, cut=0.066, fuller=0.0022),
    "greatsword": dict(stem=0.84, lug=1.42, waist=0.80, belly=0.92, at=0.82, rise=0.032, cut=0.025, fuller=0.0040),
    "zweihander": dict(stem=0.58, lug=1.60, waist=0.84, belly=0.94, at=0.84, rise=0.036, cut=0.028, fuller=0.0036),
    "rapier": dict(stem=1.00, lug=1.50, waist=0.84, belly=0.88, at=0.70, rise=0.030, cut=0.024, fuller=0.0),
}
CURVE = 1.3


def blade_lines(kind, spec):
    """(half(s), s0): the blade's half width along it and where its shoulders begin (above the zweihander's stem)."""
    b = BLADES[kind]
    h0 = spec["half"][0]
    stem = b["stem"]
    s0 = 0.150 if kind == "zweihander" else 0.0

    def half(s):
        if s < s0:
            return h0 * stem
        u = s - s0
        if u < b["rise"]:
            return h0 * (stem + (b["lug"] - stem) * (u / b["rise"]) ** 1.7)
        if u < b["rise"] + b["cut"]:
            return h0 * (b["lug"] + (b["waist"] - b["lug"]) * ((u - b["rise"]) / b["cut"]) ** 0.55)
        if s <= b["at"]:
            return h0 * (b["waist"] + (b["belly"] - b["waist"]) * smoothstep(s0 + b["rise"] + b["cut"], b["at"], s))
        v = (s - b["at"]) / (1 - b["at"])
        return h0 * b["belly"] * max(1 - v ** 1.9, 0.0) ** 0.85
    return half, s0


def blade_face(kind, spec):
    """y(s, dx): how far the blade's face stands from its middle plane (as forge.blade grinds it)."""
    b = BLADES[kind]
    half, _ = blade_lines(kind, spec)
    t0, t1 = spec["thick"]
    point = 1 - b["at"]

    def y(s, dx):
        h = max(half(s), 0.0004)
        t = (t0 + (t1 - t0) * s) * (1 - 0.75 * smoothstep(1 - point, 1.0, s))
        bevel = min(0.0058 * max(1.0, h / 0.0325) ** 0.7, h * 0.42)
        tb = t * 0.21
        f = min(b["fuller"], max(h - bevel - 0.0015, 0.0))
        a = abs(dx)
        if a <= f:
            return t / 2
        if a <= h - bevel:
            return tb + (t / 2 - tb) * (1 - ((a - f) / max(h - bevel - f, 1e-6)) ** CURVE)
        return tb * max(h - a, 0.0) / bevel
    return y


def blade(P, kind, spec):
    """long-blade, short-blade, heavy-blade, thin-blade: a straight blade without a flaw, its shoulders flared into two
    points above a waist, a fine fuller. A gold collar at its root; a ruby in a gold lozenge and gold scrolls beside
    the fuller; horns of black horn on the shoulders and a row of gold lozenges up the fuller; the fuller alight."""
    tier, b = P.tier, BLADES[kind]
    length, thick = spec["blade"], spec["thick"]
    half, s0 = blade_lines(kind, spec)
    face_y = blade_face(kind, spec)
    trim = P.m("trim")
    o = spec["orn"]
    tip_s = s0 + b["rise"]
    above = tip_s + b["cut"]
    line = P.m("rune") if tier >= 4 else P.m("inlay") if tier >= 2 else P.m("deep")
    im = P.piece("blade", 12.0)
    dense = ((s0, tip_s), (tip_s, above))

    def outline(s):
        return -half(s), half(s)
    if kind == "rapier":
        rib = P.m("rune") if tier >= 4 else P.m("inlay") if tier >= 2 else P.m("body")
        F.leaf(im, length, outline, thick, (P.m("body"), P.m("edge"), rib), rib=0.0016 if tier >= 1 else 0.0, point=1 - b["at"], bevel=0.34, rows=64,
               dense=dense, apart=2e-4)
    else:
        F.blade(im, length, None, thick, (P.m("body"), P.m("edge"), line), fuller=(b["fuller"], 0.62, 0.93), outline=outline, point=1 - b["at"],
                start=above + 0.004, dense=dense, curve=CURVE)

    def on(s, dx, face, out=0.0003):
        return Vector((dx, face * (face_y(s, dx) + out), s * length))
    small = length < 0.5
    k = (0.6 + 0.4 * o) * (0.72 if small else 1.0) * (0.60 if kind == "rapier" else 1.0)
    zr = (above + (0.012 if not small else 0.03)) * length + 0.012 * k           # the ruby's place
    if tier >= 1:
        h = half(0.0) + 0.0022
        K.slab(P.piece("collar"), clipped(-h, h, -0.0040, 0.0110 * (0.7 + 0.3 * o), 0.0018), thick[0] + 0.0046, 0.0011, mat=trim)
    if tier >= 2:
        set_ruby(P, P.piece("ruby-seat"), P.piece("ruby"), (0.0, zr), 0.0200 * k, 0.0330 * k, face_y(zr / length, 0.0))
        if kind != "rapier":
            # The lyre: two gold scrolls from under the lozenge, out and up round it, hooked inward above it and ending
            # in a bead; a gold bud between the hooks.
            scrolls = P.piece("scrolls")
            T = 0.0330 * k
            h = half(zr / length)
            room = h - min(0.0058 * max(1.0, h / 0.0325) ** 0.7, h * 0.42) - 0.0022
            X = min(0.0150 * k, room)
            wide = 0.0017 * (0.55 + 0.45 * k)
            R = max(X * 0.40 - wide - 0.0006, 0.0022)
            zt = zr + T * 0.5 + R + 0.0020
            for sign in (-1, 1):
                sweep = K.curve_points([(0.0, zr - T * 0.5 - 0.0030), (X * 0.62, zr - T * 0.34), (X, zr + T * 0.04), (X * 0.94, zr + T * 0.40),
                                        (X * 0.80, zt)], 18)
                hook = spiral((X * 0.80 - R, zt), R, 0.72, 0, way=1, tight=0.58)
                pts = [(sign * x, z) for x, z in sweep + hook[1:]]
                for face in (-1, 1):
                    F.strip_on(scrolls, [on(z / length, x, face, out=0.0002) for x, z in pts], wide, 0.0010, trim)
                    K.bead(scrolls, on(pts[-1][1] / length, pts[-1][0], face, out=0.0), wide * 1.5, trim, seg=10)
            zb = zt + R + 0.0085 * k
            for face in (-1, 1):
                F.plate_xz(scrolls, lozenge(0.0062 * k, 0.0120 * k), 0.0016, 0.0004, trim, at=(0.0, zb), y=face * (face_y(zb / length, 0.0) + 0.0005))
    if tier >= 3:
        # Horns of black horn on the shoulders, curving up beside the blade.
        horns = P.piece("horns", 30.0)
        x_t, z_t = half(tip_s), tip_s * length
        for sign in (-1, 1):
            horn(horns, (sign * (x_t - 0.0075 * k), z_t - 0.0060 * k), (sign * (x_t - 0.0020 * k), z_t + 0.0560 * k), 0.0150 * k, P.m("accent"),
                 max(thick[0] * 0.78, 0.0060), bow=-0.22 * sign)
        if kind != "rapier":
            chain = P.piece("lozenges")
            z0 = zr + 0.0720 * k
            z1 = length * (0.50 if not small else 0.62)
            n = max(2, min(9, int((z1 - z0) / (0.030 * k))))
            for i in range(n):
                z = z0 + (z1 - z0) * i / max(n - 1, 1)
                size = 1.0 - 0.38 * i / max(n - 1, 1)
                for face in (-1, 1):
                    F.plate_xz(chain, lozenge(0.0100 * k * size, 0.0200 * k * size), 0.0018, 0.0005, trim, at=(0.0, z),
                               y=face * (face_y(z / length, 0.0) + 0.0005))
            if tier >= 4:
                set_ruby(P, P.piece("top-ruby-seat"), P.piece("top-ruby"), (0.0, z1 + 0.026 * k), 0.0130 * k, 0.0220 * k,
                         face_y((z1 + 0.026 * k) / length, 0.0))


# ------------------------------------------------------------------------------------------------ crossguards

GUARDS = {   # the bar's half height and depth, the scroll's radius, the arm's radius at the bar
    "longsword": dict(bar=0.0105, depth=0.026, R=0.0155, r=0.0076),
    "dagger": dict(bar=0.0080, depth=0.020, R=0.0098, r=0.0054),
    "greatsword": dict(bar=0.0125, depth=0.031, R=0.0205, r=0.0094),
    "zweihander": dict(bar=0.0120, depth=0.030, R=0.0215, r=0.0092),
    "rapier": dict(bar=0.0072, depth=0.018, R=0.0112, r=0.0048),
}


def crossguard(P, kind, spec):
    """A straight bar under the blade, its arms drawn out and rolled up into scrolls. Gold lips on the bar and a gold
    band on each arm; the scrolls gold, a ruby in a gold lozenge on the bar; a ruby in the eye of each scroll; a crown
    of gold flames on the bar, their hearts alight."""
    tier = P.tier
    g = GUARDS[kind]
    o, gz = spec["orn"], spec["gz"]
    span, bar, depth, R, r = spec["span"], g["bar"], g["depth"], g["R"], g["r"]
    body, trim = P.m("metal"), P.m("trim")
    bw = spec["half"][0] + 0.0045
    K.slab(P.piece("bar", 24.0), clipped(-bw, bw, gz - bar, gz + bar, 0.0030), depth, 0.0022, mat=body)
    xc, zc = span - R, gz - bar * 0.20 + R
    wide = 1.22                                                  # the arms deeper than they are tall
    arms = P.piece("arms", 30.0)
    curls = P.piece("curls", 30.0) if tier >= 2 else None
    bands = P.piece("bands", 30.0) if tier >= 1 else None
    eyes = []
    for sign in (-1, 1):
        run = K.curve_points([(bw - 0.006, gz), (bw + (xc - bw) * 0.5, gz - bar * 0.30), (xc, zc - R)], 12)
        roll = spiral((xc, zc), R, 1.15, -90, way=1)
        pts = run + roll[1:]
        n, cut = len(pts), len(run) + 5
        radii = [r * (1 - 0.34 * min(i / (len(run) - 1), 1.0)) * (1 - 0.52 * max(i - len(run) + 1, 0) / len(roll)) for i in range(n)]
        to3 = [(sign * x, 0.0, z) for x, z in pts]
        if tier >= 2:
            K.tube(arms, to3[:cut], radii[:cut], seg=12, mat=body, reference=(0, 1, 0), flat=wide)
            K.tube(curls, to3[cut - 2:], [q + 0.0005 for q in radii[cut - 2:]], seg=12, mat=trim, reference=(0, 1, 0), flat=wide)
        else:
            K.tube(arms, to3, radii, seg=12, mat=body, reference=(0, 1, 0), flat=wide)
        eyes.append((sign * xc, zc))
        if tier >= 1:
            i = 3
            band(bands, 0.0, radii[i] - 0.0006, 0.0070, trim, oval=wide, out=0.0028,
                 matrix=MOVE(sign * pts[i][0], 0, pts[i][1]) @ ROT("Y", 90))
    if kind == "rapier":
        # The knuckle bow: a rod from under the bar that swells out and comes in to the pommel, a small scroll at its foot.
        foot = spec["grip_top"] - spec["grip"] - 0.004
        run = K.curve_points([(bw * 0.9, gz - bar * 0.6), (0.058, gz - 0.030), (0.060, foot + 0.050), (0.036, foot + 0.012)], 18)
        roll = spiral((0.036 - 0.0075, foot + 0.012), 0.0075, 0.85, 0, way=-1)
        pts = run + roll[1:]
        K.tube(P.piece("bow", 30.0), [(x, 0.0, z) for x, z in pts], [0.0040 * (1 - 0.45 * i / (len(pts) - 1)) for i in range(len(pts))], seg=10,
               mat=body if tier < 2 else trim, reference=(0, 1, 0), flat=1.1)
    y = depth / 2
    if tier >= 1:
        lips = P.piece("lips")
        for z in (gz + bar - 0.0016, gz - bar + 0.0016):
            K.slab(lips, clipped(-bw - 0.0012, bw + 0.0012, z - 0.0022, z + 0.0022, 0.0010), depth + 0.0032, 0.0009, mat=trim)
    if tier >= 2:
        set_ruby(P, P.piece("ruby-seat"), P.piece("ruby"), (0.0, gz), min(1.5 * bw, 0.040 * o), bar * 3.0, y, radius=bar * 0.66)
    if tier >= 3:
        stones = P.piece("eye-rubies")
        for x, z in eyes:
            K.face_gems(stones, x, z, r * 0.40, R * 0.36, P.m("gem"), facets=8, both=True, height=0.50, table=0.55)
    if tier >= 4:
        # The crown: one bold flame up from the bar on each side of the blade's middle, before and behind the blade, and
        # a lick outside it where the bar is long enough; the middle left open for the ruby on the blade. (Six thin
        # flames a face showed as straw: the far row shows between the near one in every turned view.)
        flames, hearts = P.piece("flames"), P.piece("flame-hearts")
        yb = spec["thick"][0] / 2 + 0.0030
        k = 0.5 + 0.5 * o
        fw = min(0.0170 * k, bw * 0.52)
        ft = min(0.0600 * k, fw * 4.2)
        for sign in (-1, 1):
            put_flame(P, flames, hearts, (sign * bw * 0.62, gz + bar - 0.002), ft, fw, yb, lean=sign * 0.12)
            if bw >= 0.022:
                lw = fw * 0.66
                put_flame(P, flames, hearts, (sign * (bw - lw / 2 - 0.0005), gz + bar - 0.002), ft * 0.56, lw, yb - 0.0008, lean=sign * 0.34,
                          glow=False)


# ------------------------------------------------------------------------------------------------ sword handles

def _wheel(P, name, pz, k, squeeze=1.0):
    """The wheel pommel under pz, facing front and back, and what the rarities add: a gold rim; a ruby in a gold boss;
    two horns curving up past the grip's end and a ring of gold beads; a flame for a finial, its heart alight.
    Returns the wheel's radius."""
    tier = P.tier
    metal, trim = P.m("metal"), P.m("trim")
    R, t = 0.0215 * (0.55 + 0.45 * k), 0.0150 * (0.6 + 0.4 * k) * squeeze
    cz = pz - R * 0.86
    face = MOVE(0, 0, cz) @ ROT("X", 90)
    K.lathe(P.piece(name, 30.0), [(0.0, -t / 2), (R * 0.62, -t / 2), (R * 0.90, -t * 0.34), (R, -t * 0.12), (R, t * 0.12), (R * 0.90, t * 0.34),
                                  (R * 0.62, t / 2), (0.0, t / 2)], seg=32, mat=metal, axis_matrix=face)
    if tier >= 1:
        K.torus(P.piece(name + "-rim", 30.0), R, 0.0026 * (0.6 + 0.4 * k), trim, seg=40, around=8, flat=1.5, matrix=face)
    if tier >= 2:
        boss = P.piece(name + "-boss", 30.0)
        for side in (-1, 1):
            K.lathe(boss, [(0.0, 0.0), (R * 0.50, 0.0), (R * 0.44, 0.0022), (0.0, 0.0022)], seg=24, mat=trim,
                    axis_matrix=MOVE(0, side * t / 2, cz) @ ROT("X", -90 * side))
        K.face_gems(P.piece(name + "-ruby"), 0.0, cz, t / 2 + 0.0018, R * 0.30, P.m("gem"), facets=8, both=True, height=0.50, table=0.55)
    if tier >= 3:
        horns = P.piece(name + "-horns", 30.0)
        for sign in (-1, 1):
            horn(horns, (sign * R * 0.80, cz + R * 0.10), (sign * R * 1.30, cz + R * 1.75), R * 0.56, P.m("accent"), max(t * 0.50, 0.0050),
                 bow=0.24 * sign)
        beads = P.piece(name + "-beads")
        for i in range(8):
            a = math.radians(22.5 + 45 * i)
            for side in (-1, 1):
                K.bead(beads, (R * 0.74 * math.cos(a), side * (t * 0.36 + 0.0006), cz + R * 0.74 * math.sin(a)), 0.0022 * (0.6 + 0.4 * k), trim, seg=8)
    if tier >= 4:
        tall, wide, at = -0.0400 * (0.6 + 0.4 * k), 0.0150 * (0.6 + 0.4 * k), (0.0, cz - R * 0.86)
        F.plate_xz(P.piece(name + "-flame"), flame(tall, wide), 0.0060, 0.0012, trim, at=at, y=0.0)
        hearts = P.piece(name + "-flame-heart")
        for side in (-1, 1):
            F.plate_xz(hearts, flame(tall * 0.58, wide * 0.46), 0.0012, 0.0003, P.m("rune"), at=(at[0], at[1] + tall * 0.06), y=side * 0.0034)
    return R


def sword_handle(P, kind, spec):
    """short-handle and medium-handle on a blade: a grip wound in dark leather between two collars and a wheel for a
    pommel. Gold collars, the grip bound with gold wire; the ruby in the wheel; horns on the wheel; its flame."""
    tier, k = P.tier, spec["pommel"]
    top, length, rx, ry = spec["grip_top"], spec["grip"], spec["rx"], spec["ry"]
    metal, trim = P.m("metal"), P.m("trim")
    fitting = metal if tier < 1 else trim
    F.grip(P.piece("grip", 22.0), length, rx, ry, P.m("hold"), top=top, turns=max(6, round(length / 0.0135)), slant=0.10)
    oval = (ry + 0.0030) / (rx + 0.0030)
    collars = P.piece("collars", 30.0)
    for z in (top - 0.0040, top - length + 0.0050):
        band(collars, z, rx - 0.0004, 0.0090, fitting, oval=oval)
    if tier >= 1:
        # Gold wire: three turns close together at each third (at the middle too on a long grip).
        wire = P.piece("wire", 30.0)
        places = (0.33, 0.67) if not spec.get("two") else (0.25, 0.50, 0.75)
        for share in places:
            for dz in (-0.0034, 0.0, 0.0034):
                K.torus(wire, rx + 0.0010, 0.0013, trim, seg=32, around=6, matrix=MOVE(0, 0, top - length * share + dz) @ Matrix.Diagonal((1.0, (ry + 0.001) / (rx + 0.001), 1.0, 1.0)))
    _wheel(P, "pommel", top - length + 0.0030, k)


# ------------------------------------------------------------------------------------------------ what the hafted parts share

def horn_pair(im, mat, z, x0, reach, rise, wide, depth, way=1, bow=0.25):
    """Two horns in the XZ plane from (+-x0, z), `reach` outward and `rise` along Z (way 1 up, -1 down), bulging
    outward like a bull's."""
    for sign in (-1, 1):
        horn(im, (sign * x0, z), (sign * (x0 + reach), z + way * rise), wide, mat, depth, bow=-bow * sign * way)


def lozenge_row(im, mat, places, y, wide, tall, faces=(-1, 1)):
    """Lozenges at [(x, z)] on the faces at depth y."""
    for x, z in places:
        for face in faces:
            F.plate_xz(im, lozenge(wide, tall), 0.0020, 0.0005, mat, at=(x, z), y=face * (y + 0.0004))


def flame_slab(P, flames, hearts, at, tall, wide, depth, lean=0.0):
    """A gold flame in the XZ plane, seen from both sides, its heart alight (tall under 0: hanging)."""
    F.plate_xz(flames, flame(tall, wide, lean), depth, min(0.0012, depth * 0.2), P.m("trim"), at=at, y=0.0)
    for side in (-1, 1):
        F.plate_xz(hearts, flame(tall * 0.58, wide * 0.46, lean), 0.0012, 0.0003, P.m("rune"), at=(at[0], at[1] + tall * 0.06),
                   y=side * (depth / 2 + 0.0004))


def round_flames(P, name, z, r, oval, tall, wide, way=1):
    """A crown of flames about a round stem at z: a gold ring and three flames before and behind, their hearts alight."""
    flames, hearts = P.piece(name), P.piece(name + "-hearts")
    band(flames, z, r + 0.0006, 0.0070, P.m("trim"), oval=oval, out=0.0026)
    for share, high, lean in ((0.0, 1.0, 0.0), (-0.70, 0.72, -0.20), (0.70, 0.72, 0.20)):
        x = share * r
        y = math.sqrt(max(r * r - x * x, 0.0)) * oval
        put_flame(P, flames, hearts, (x, z + way * 0.002), way * tall * high, wide, y - 0.0012, lean=lean * way)


def scroll_on(im, mat, anchors, depth, wide, R, turn=1, faces=(-1, 1)):
    """A scroll on faces that look along Y: a strip through the anchors [(x, z)], hooked at its end (turn 1
    counter-clockwise, -1 clockwise) and closed with a bead. depth(x, z) -> the face's y."""
    run = K.curve_points(anchors, 14)
    (xa, za), (xb, zb) = run[-2], run[-1]
    a = math.atan2(zb - za, xb - xa)                              # the way the strip arrives
    cx, cz = xb - turn * R * math.sin(a), zb + turn * R * math.cos(a)
    hook = spiral((cx, cz), R, 0.72, math.degrees(math.atan2(zb - cz, xb - cx)), way=turn, tight=0.58)
    pts = list(run) + hook[1:]
    for face in faces:
        F.strip_on(im, [(x, face * (depth(x, z) + 0.0002), z) for x, z in pts], wide, 0.0010, mat)
        K.bead(im, (pts[-1][0], face * depth(*pts[-1]), pts[-1][1]), wide * 1.5, mat, seg=10)


def spire(im, z, radius, tall, mat, matrix=None, seg=20):
    """A turned finial up from z: a foot, a bead and a point."""
    K.lathe(im, [(0.0, 0.0), (radius, 0.0), (radius, tall * 0.10), (radius * 0.60, tall * 0.20), (radius * 0.78, tall * 0.31),
                 (radius * 0.60, tall * 0.42), (radius * 0.30, tall * 0.56), (radius * 0.14, tall * 0.80), (0.0, tall)], seg=seg, mat=mat,
            axis_matrix=(matrix or Matrix.Identity(4)) @ MOVE(0, 0, z))


def face_depth(point, half, nu=28, nv=28):
    """depth(x, z) on an axe's blade: the half thickness at the nearest sampled point."""
    grid = [(point(i / nu, j / nv), half(i / nu, j / nv)) for i in range(nu + 1) for j in range(nv + 1)]

    def depth(x, z):
        return min(grid, key=lambda g: (g[0][0] - x) ** 2 + (g[0][1] - z) ** 2)[1]
    return depth


def wire_rings(im, mat, places, rx, ry):
    """Gold wire wound on a grip: three turns at each place."""
    for z in places:
        for dz in (-0.0034, 0.0, 0.0034):
            K.torus(im, rx, 0.0013, mat, seg=32, around=6, matrix=MOVE(0, 0, z + dz) @ Matrix.Diagonal((1.0, ry / rx, 1.0, 1.0)))


# ------------------------------------------------------------------------------------------------ hafts and their caps

def haft(P, kind, spec):
    """medium-handle and long-handle (and short-handle under a blunt head): a haft turned true with beads cut in it,
    wound in oxblood leather under the hands. Gold ferrules, gold wire on the leather and a gold band in each bead;
    gold langets drawn to a lozenge under the head and a ruby in its lozenge over the hand; a pair of horns over the
    hand and a row of gold lozenges up the haft; a crown of flames between the horns."""
    tier, r, top, butt = P.tier, spec["r"], spec["top"], spec["butt"]
    two, spear = spec.get("two"), spec["family"] == "spear"
    oval = 1.0 if spear else 0.92
    trim = P.m("trim")
    high = 0.066
    low = max((spec["hand2"] if two else 0.0) - 0.066, butt + 0.030)
    socket_low = top - spec["socket"]
    room = socket_low - high - 0.02
    langets = spec["family"] != "flail" and room > 0.09
    span = min(0.150 if two or spear else 0.095, room - 0.02) if langets else 0.0
    z0, z1 = high + 0.075, socket_low - span - 0.030               # the free haft between the hand and the langets
    free = z1 - z0
    beads = [] if free < 0.04 else [z0 + free * 0.5] if free < 0.26 else [z0 + free * 0.18, z0 + free * 0.82]
    stations = [(butt, r * 0.98), (butt + 0.04, r)]
    for z in beads:
        stations += [(z - 0.0115, r), (z - 0.0075, r * 1.11), (z - 0.0036, r * 1.02), (z + 0.0036, r * 1.02), (z + 0.0075, r * 1.11), (z + 0.0115, r)]
    stations.append((top - spec.get("seat", 0.004), r * 0.96))
    F.rod(P.piece("shaft", 30.0), stations, P.m("body"), oval=oval)
    F.grip(P.piece("wrap", 22.0), high - low, r + 0.0017, r * oval + 0.0017, P.m("wrap"), top=high, turns=max(5, round((high - low) / 0.0150)),
           barrel=0.03, slant=0.10)
    y = r * oval
    if tier >= 1:
        ferrules = P.piece("ferrules", 30.0)
        for z in (high + 0.004, low - 0.004):
            band(ferrules, z, r + 0.0008, 0.0100, trim, oval=oval)
        n = 3 if high - low > 0.20 else 2
        wire_rings(P.piece("wire", 30.0), trim, [high - (high - low) * (i + 1) / (n + 1) for i in range(n)], r + 0.0027, y + 0.0027)
        if beads:
            bands = P.piece("bands", 30.0)
            for z in beads:
                band(bands, z, r * 1.02 - 0.0004, 0.0064, trim, oval=oval, out=0.0030)
    if tier >= 2:
        if langets:
            w = r * 0.34
            strap = [(-w, 0.012), (-w, -span + 0.052), (-w * 2.15, -span + 0.029), (0.0, -span), (w * 2.15, -span + 0.029), (w, -span + 0.052), (w, 0.012)]
            im = P.piece("langets")
            for face in (-1, 1):
                F.plate_xz(im, strap, 0.0030, 0.0010, trim, at=(0.0, socket_low), y=face * (y + 0.0008))
        set_ruby(P, P.piece("ruby-seat"), P.piece("ruby"), (0.0, high + 0.0240), 0.0135, 0.0230, y - 0.0006)
    if tier >= 3:
        horn_pair(P.piece("horns", 30.0), P.m("accent"), high + 0.0100, r - 0.0030, 0.0150, 0.0460, 0.0115, max(r * 0.70, 0.0080))
        places = []
        z = z0 - 0.018
        while z < z1 + 0.004:
            if all(abs(z - b) > 0.026 for b in beads):
                places.append((0.0, z))
            z += 0.040
        if places:
            lozenge_row(P.piece("lozenges"), trim, places, y - 0.0010, 0.0066, 0.0140)
    if tier >= 4:
        round_flames(P, "flames", high + 0.0110, r + 0.0006, oval, 0.0400, r * 0.80)


def butt_cap(P, kind, spec):
    """pommel on a hafted weapon: a sleeve over the haft's butt and the wheel, as the swords'."""
    tier, r = P.tier, spec["r"]
    k = 1.30 if spec.get("two") else 0.96 if spec.get("small") or spec["family"] == "flail" else 1.10
    oval = 1.0 if spec["family"] == "spear" else 0.92
    F.rod(P.piece("sleeve", 30.0), [(0.034, r + 0.0014), (0.030, r + 0.0032), (0.004, r + 0.0032), (0.000, r + 0.0014)],
          P.m("metal") if tier < 1 else P.m("trim"), oval=oval)
    _wheel(P, "pommel", 0.0030, k, squeeze=1.35)


# ------------------------------------------------------------------------------------------------ axe heads

def axe_head(P, kind, spec):
    """axe-head: a crescent as even as a drawn bow, its horns alike above and below, a lozenge spike behind the eye
    and a turned finial on its top. Gold bands on the eye and a gold clasp on the blade's root; a ruby in its lozenge
    on the cheek and gold scrolls from it toward the horns; horns of black horn behind the eye and gold lozenges
    along the grind; the grind's line alight and a flame for the finial."""
    import rt
    tier, k, r, eye_len = P.tier, spec["head"], spec["r"], spec["socket"]
    body, edge, trim = P.m("body"), P.m("edge"), P.m("trim")
    rx, ry = r + 0.0072, r * 0.92 + 0.0062
    oval = ry / rx
    kk = 0.6 + 0.4 * k
    F.rod(P.piece("eye", 30.0), [(-eye_len, rx * 0.90), (-eye_len + 0.006, rx), (0.004, rx), (0.011, rx * 0.84)], body, oval=oval)
    zc = -0.044
    upper = rt._sampled([(0.008, zc + 0.030), (0.040, zc + 0.040), (0.074, zc + 0.062), (0.104, zc + 0.098), (0.122, zc + 0.146)], k)
    lower = rt._sampled([(0.008, zc - 0.030), (0.040, zc - 0.040), (0.074, zc - 0.062), (0.104, zc - 0.098), (0.122, zc - 0.146)], k)
    thick = Curve1([(0.0, 0.0200 * k), (0.30, 0.0110 * k), (1.0, 0.0068 * k)])
    point, half = F.axe_blade(P.piece("blade", 30.0), lower, upper, 0.032 * k, thick, (body, edge))
    zk = zc * k
    spike = [(-rx + 0.003, zk + 0.015 * k), (-rx - 0.022 * k, zk + 0.021 * k), (-rx - 0.066 * k, zk), (-rx - 0.022 * k, zk - 0.021 * k),
             (-rx + 0.003, zk - 0.015 * k)]
    K.slab(P.piece("spike", 30.0), spike, 0.0150 * k, 0.0046 * k, mat=body)
    if tier >= 4:
        flame_slab(P, P.piece("finial"), P.piece("finial-heart"), (0.0, 0.0080), 0.0800 * kk, 0.0300 * kk, 0.0080)
    else:
        spire(P.piece("finial", 30.0), 0.0090, rx * 0.84, 0.0640 * kk, body if tier < 2 else trim,
              matrix=Matrix.Diagonal((1.0, oval, 1.0, 1.0)))
    depth = face_depth(point, half)
    if tier >= 1:
        bands = P.piece("bands", 30.0)
        for z in (-eye_len + 0.010, -0.004):
            band(bands, z, rx - 0.0004, 0.0090, trim, oval=oval, out=0.0028)
        clasp = [point(0.035, v) for v in (0.03, 0.50, 0.97)] + [point(0.135, v) for v in (0.97, 0.50, 0.03)]
        K.slab(P.piece("clasp"), clasp, 2 * half(0.035, 0.5) + 0.0034, 0.0010, mat=trim)
    cx, cz = point(0.40, 0.50)
    if tier >= 2:
        set_ruby(P, P.piece("ruby-seat"), P.piece("ruby"), (cx, cz), 0.0260 * k, 0.0440 * k, half(0.40, 0.50) - 0.0004)
        scrolls = P.piece("scrolls")
        for sz in (-1, 1):
            anchors = [point(0.46, 0.5 + sz * 0.10), point(0.54, 0.5 + sz * 0.24), point(0.60, 0.5 + sz * 0.37), point(0.62, 0.5 + sz * 0.44)]
            scroll_on(scrolls, trim, anchors, depth, 0.0018 * kk, 0.0085 * k, turn=-sz)
    if tier >= 3:
        horns = P.piece("horns", 30.0)
        for sz in (-1, 1):
            horn(horns, (-rx + 0.0020, zk + sz * 0.0250 * k), (-rx - 0.0340 * k, zk + sz * 0.0900 * k), 0.0160 * k, P.m("accent"), 0.0120 * k,
                 bow=0.25 * sz)
        places = [point(0.70, v) for v in (0.14, 0.32, 0.50, 0.68, 0.86)]
        loz = P.piece("lozenges")
        for x, z in places:
            for face in (-1, 1):
                F.plate_xz(loz, lozenge(0.0070 * k, 0.0140 * k), 0.0020, 0.0005, trim, at=(x, z), y=face * (depth(x, z) + 0.0004))
    if tier >= 4:
        grounds, lights = P.piece("line-ground"), P.piece("line-light")
        pts = [point(0.80, 0.07 + 0.86 * i / 24) for i in range(25)]
        for face in (-1, 1):
            F.strip_on(grounds, [(x, face * (depth(x, z) + 0.0002), z) for x, z in pts], 0.0036 * kk, 0.0008, P.m("dark"))
            F.strip_on(lights, [(x, face * (depth(x, z) + 0.0009), z) for x, z in pts[1:-1]], 0.0015 * kk, 0.0009, P.m("rune"))


# ------------------------------------------------------------------------------------------------ blunt heads

def blunt_head(P, kind, spec):
    """blunt-head: the mace's six pointed flanges on a turned core, the greathammer's waisted block, the greatclub's
    ribbed baluster, the flail's flanged ball on its chain."""
    {"mace": _mace, "hammer": _hammer, "knob": _club, "flail": _flail}[spec["family"]](P, spec)


def _flanges(P, name, centre, r_in, r_out, tall, thick, count=6, start=0.0):
    """Pointed flanges about Z and what the rarities add to them: gold lozenges through them and tips of black horn
    from epic, the lozenges alight on a legendary."""
    tier = P.tier
    c = Vector(centre)
    d = r_out - r_in
    outline = [(r_in * 0.55, -tall / 2), (r_in + d * 0.26, -tall * 0.42), (r_in + d * 0.72, -tall * 0.17), (r_in + d, 0.0),
               (r_in + d * 0.72, tall * 0.17), (r_in + d * 0.26, tall * 0.42), (r_in * 0.55, tall / 2)]
    im = P.piece(name, 30.0)
    turns = [MOVE(*c) @ ROT("Z", start + 360.0 * i / count) for i in range(count)]
    for m in turns:
        F.plate_xz(im, outline, thick, thick * 0.34, P.m("body"), matrix=m)
    if tier >= 3:
        loz = P.piece(name + "-lozenges")
        tips = P.piece(name + "-tips", 30.0)
        for i, m in enumerate(turns):
            F.plate_xz(loz, lozenge(d * 0.34, tall * 0.30), thick + 0.0026, 0.0006, P.m("rune") if tier >= 4 else P.m("trim"), at=(r_in + d * 0.50, 0.0),
                       matrix=m)
            a = math.radians(start + 360.0 * i / count)
            out = Vector((math.cos(a), math.sin(a), 0.0))
            F.spike(tips, tuple(c + out * (r_out - 0.0050)), tuple(out), thick * 0.62, 0.0210, P.m("accent"), seg=8)


def _mace(P, spec):
    tier, r = P.tier, spec["r"]
    body, trim = P.m("body"), P.m("trim")
    F.rod(P.piece("collar", 30.0), [(-0.050, r + 0.0035), (-0.045, r + 0.0065), (-0.012, r + 0.0065), (0.004, r + 0.0100)], body)
    F.rod(P.piece("core", 30.0), [(0.002, r + 0.0080), (0.012, 0.0190), (0.060, 0.0215), (0.108, 0.0190), (0.116, 0.0130)], body)
    _flanges(P, "flanges", (0.0, 0.0, 0.060), 0.0180, 0.0600, 0.1000, 0.0056)
    if tier >= 4:
        flame_slab(P, P.piece("finial"), P.piece("finial-heart"), (0.0, 0.1140), 0.0700, 0.0270, 0.0080)
    else:
        spire(P.piece("finial", 30.0), 0.1150, 0.0135, 0.0480, body if tier < 2 else trim)
    if tier >= 1:
        bands = P.piece("bands", 30.0)
        band(bands, -0.0400, r + 0.0061, 0.0085, trim, out=0.0028)
        band(bands, -0.0160, r + 0.0061, 0.0085, trim, out=0.0028)
    if tier >= 2:
        set_ruby(P, P.piece("ruby-seat"), P.piece("ruby"), (0.0, -0.0280), 0.0125, 0.0200, r + 0.0058)
        K.lathe(P.piece("cap", 30.0), [(0.0, 0.1040), (0.0224, 0.1040), (0.0224, 0.1085), (0.0150, 0.1170), (0.0, 0.1170)], seg=28, mat=trim)


def _hammer(P, spec):
    tier, r = P.tier, spec["r"]
    body, trim = P.m("body"), P.m("trim")
    cz, hy, hz, long = -0.066, 0.0480, 0.0600, 0.136
    waist = 0.78
    stations = [(-long, hy * 0.86, hz * 0.86, cz), (-long + 0.008, hy, hz, cz), (-long + 0.040, hy, hz, cz), (-long + 0.058, hy * waist, hz * waist, cz),
                (long - 0.058, hy * waist, hz * waist, cz), (long - 0.040, hy, hz, cz), (long - 0.008, hy, hz, cz), (long, hy * 0.86, hz * 0.86, cz)]
    F.block_x(P.piece("block", 30.0), stations, body, corner=0.0150, steps=1)
    F.rod(P.piece("collar", 30.0), [(-0.170, r + 0.0040), (-0.165, r + 0.0075), (cz - hz * waist + 0.004, r + 0.0075)], body)
    bosses = P.piece("bosses", 30.0)
    for sign in (-1, 1):
        F.stud(bosses, (sign * long, 0.0, cz), (sign, 0, 0), (0, 0, 1), hy * 0.56, 0.0150, body)
    z_top = cz + hz * waist - 0.004
    y = hy * waist
    if tier >= 4:
        flames, hearts = P.piece("flames"), P.piece("flame-hearts")
        flame_slab(P, flames, hearts, (0.0, z_top), 0.1150, 0.0400, 0.0120)
        for sign in (-1, 1):
            flame_slab(P, flames, hearts, (sign * 0.0300, z_top), 0.0720, 0.0260, 0.0080, lean=sign * 0.22)
    else:
        spire(P.piece("finial", 30.0), z_top, r + 0.0085, 0.0900, body if tier < 2 else trim)
    if tier >= 1:
        bands = P.piece("bands", 30.0)
        for sign in (-1, 1):
            xa, xb = sorted((sign * (long - 0.0150), sign * (long - 0.0050)))
            F.block_x(bands, [(xa, hy + 0.0030, hz + 0.0030, cz), (xb, hy + 0.0030, hz + 0.0030, cz)], trim, corner=0.0165, steps=1)
            xa, xb = sorted((sign * (long - 0.0580), sign * (long - 0.0500)))
            F.block_x(bands, [(xa, hy * waist + 0.0090, hz * waist + 0.0100, cz), (xb, hy * waist + 0.0090, hz * waist + 0.0100, cz)], trim,
                      corner=0.0150, steps=1)
        band(bands, -0.160, r + 0.0071, 0.0090, trim, out=0.0028)
    if tier >= 2:
        set_ruby(P, P.piece("ruby-seat"), P.piece("ruby"), (0.0, cz), 0.0320, 0.0540, y - 0.0004)
        scrolls = P.piece("scrolls")
        for sx in (-1, 1):
            for sz in (-1, 1):
                anchors = [(sx * 0.0190, cz + sz * 0.0030), (sx * 0.0350, cz + sz * 0.0190), (sx * 0.0510, cz + sz * 0.0130)]
                scroll_on(scrolls, trim, anchors, lambda x, z: y, 0.0020, 0.0075, turn=-sx * sz)
    if tier >= 3:
        horn_pair(P.piece("horns", 30.0), P.m("accent"), z_top - 0.0020, 0.0520, 0.0340, 0.0800, 0.0240, 0.0180)
        lozenge_row(P.piece("lozenges"), trim, [(sign * (long - 0.0270), cz) for sign in (-1, 1)], hy, 0.0150, 0.0420)


def _club(P, spec):
    tier, r = P.tier, spec["r"]
    body, trim = P.m("body"), P.m("trim")
    sides = [(0.000, 0.0270), (0.060, 0.0330), (0.150, 0.0440), (0.205, 0.0470), (0.238, 0.0430)]

    def radius_at(z):
        for (za, ra), (zb, rb) in zip(sides, sides[1:]):
            if z <= zb:
                return ra + (rb - ra) * (z - za) / (zb - za)
        return sides[-1][1]
    F.rod(P.piece("collar", 30.0), [(-0.045, r + 0.0040), (-0.040, r + 0.0075), (-0.012, r + 0.0075)], body)
    F.rod(P.piece("head", 25.0), [(-0.016, r + 0.0060), (-0.008, 0.0240)] + sides + [(0.250, 0.0340), (0.256, 0.0180)], body)
    ribs = P.piece("ribs", 30.0)
    angles = [math.radians(60.0 * i) for i in range(6)]
    for a in angles:
        pts = [((radius_at(z) - 0.0012) * math.cos(a), (radius_at(z) - 0.0012) * math.sin(a), z) for z in [0.020 + 0.210 * i / 14 for i in range(15)]]
        K.tube(ribs, pts, [0.0034] + [0.0078] * 13 + [0.0034], seg=8, mat=body, reference=(math.cos(a), math.sin(a), 0.0), flat=0.95)
    if tier >= 4:
        flame_slab(P, P.piece("finial"), P.piece("finial-heart"), (0.0, 0.2540), 0.0850, 0.0320, 0.0090)
    else:
        spire(P.piece("finial", 30.0), 0.2550, 0.0190, 0.0520, body if tier < 2 else trim)
    if tier >= 1:
        bands = P.piece("bands", 30.0)
        band(bands, 0.0100, radius_at(0.0100) - 0.0004, 0.0120, trim, out=0.0070)
        band(bands, 0.2380, radius_at(0.2380) - 0.0030, 0.0120, trim, out=0.0080)
        band(bands, -0.034, r + 0.0071, 0.0090, trim, out=0.0028)
    if tier >= 2:
        ez = 0.1240
        set_ruby(P, P.piece("ruby-seat"), P.piece("ruby"), (0.0, ez), 0.0200, 0.0360, radius_at(ez) - 0.0012)
    if tier >= 3:
        studs = P.piece("studs", 30.0)
        for a in angles:
            for z in (0.058, 0.108, 0.158, 0.204):
                f = radius_at(z) + 0.0020
                F.spike(studs, (f * math.cos(a), f * math.sin(a), z), (math.cos(a), math.sin(a), 0.22), 0.0062, 0.0230, P.m("accent"), seg=8)


def _flail(P, spec):
    import rt
    tier, r = P.tier, spec["r"]
    body, trim, steel = P.m("body"), P.m("trim"), P.m("steel")
    # The cap on the haft's top with its staple; the chain is plain iron whatever the ball is made of.
    F.rod(P.piece("cap", 30.0), [(-0.035, r + 0.0030), (-0.031, r + 0.0055), (0.002, r + 0.0055), (0.010, r + 0.0030), (0.013, r * 0.4)],
          steel if tier < 1 else trim)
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
    bx, bz, radius = path[-1][0] + 0.004, path[-1][1] - 0.056, 0.0440
    F.link(chain, (bx - 0.002, 0.0, bz + radius + 0.0080), 0.0280, 0.018, 0.0030, steel)     # long enough to meet the last link
    F.ball(P.piece("ball", 40.0), (bx, 0.0, bz), 0.0285, body, seg=28, rows=14)
    _flanges(P, "flanges", (bx, 0.0, bz), 0.0225, 0.0480, 0.0740, 0.0062)
    lay = MOVE(bx, 0, bz)
    fitting = body if tier < 1 else trim
    K.lathe(P.piece("crown", 30.0), [(0.0, 0.0220), (0.0190, 0.0220), (0.0190, 0.0300), (0.0120, 0.0390), (0.0060, 0.0440), (0.0, 0.0440)], seg=24,
            mat=fitting, axis_matrix=lay)
    K.lathe(P.piece("foot", 30.0), [(0.0, -0.0220), (0.0170, -0.0220), (0.0170, -0.0290), (0.0100, -0.0360), (0.0, -0.0360)], seg=24, mat=fitting,
            axis_matrix=lay @ Matrix.Diagonal((1.0, 1.0, 1.0, 1.0)))
    if tier >= 2:
        K.gem(P.piece("ruby"), (bx, 0.0, bz - 0.0350), 0.0085, facets=8, mat=P.m("gem"), axis_matrix=ROT("X", 180), back=False, height=1.25, table=0.30)
    else:
        F.spike(P.piece("point", 30.0), (bx, 0.0, bz - 0.0350), (0, 0, -1), 0.0080, 0.0170, body, seg=8)
    if tier >= 1:
        band(P.piece("bands", 30.0), -0.024, r + 0.0051, 0.0075, trim, out=0.0026)


# ------------------------------------------------------------------------------------------------ spearheads

def spearhead(P, kind, spec):
    """spearhead: a leaf shaped like a flame, both edges swaying together, two wings curling up beside its root; the
    lance's is longer, over a turned collar. Gold bands; a gold rib and a ruby in its lozenge on the leaf's root;
    wings of black horn and gold lozenges up the rib; the rib alight and a crown of flames on the socket."""
    tier, r, socket = P.tier, spec["r"], spec["socket"]
    lance = spec.get("lance")
    body, edge, trim = P.m("body"), P.m("edge"), P.m("trim")
    length = 0.42 if lance else 0.32
    broad, at, waves = (0.0330, 0.26, 3.0) if lance else (0.0390, 0.30, 2.0)

    def w(s):
        if s < at:
            return 0.0105 + (broad - 0.0105) * (s / at) ** 1.8
        return broad * (1 - ((s - at) / (1 - at)) ** 1.25) + 0.0004

    def c(s):
        if s <= at * 0.8:
            return 0.0
        return 0.0072 * math.sin(2 * math.pi * waves * (s - at * 0.8) / (1 - at * 0.8)) * smoothstep(at * 0.8, at * 1.5, s) * (1 - s) ** 0.6

    def outline(s):
        return c(s) - w(s), c(s) + w(s)
    rib = body if tier == 0 else edge if tier == 1 else P.m("inlay") if tier < 4 else P.m("rune")
    thick = (0.0170, 0.0075)
    F.leaf(P.piece("leaf", 14.0), length, outline, thick, (body, edge, rib), rib=0.0044, point=0.10, bevel=0.30, root=-0.004, rows=72)
    F.rod(P.piece("socket", 30.0), [(-socket, r + 0.0030), (-socket + 0.005, r + 0.0052), (-socket * 0.45 - 0.008, r + 0.0046),
                                    (-socket * 0.45 - 0.004, r + 0.0072), (-socket * 0.45 + 0.004, r + 0.0072), (-socket * 0.45 + 0.008, r + 0.0042),
                                    (-0.012, 0.0125), (0.016, 0.0105), (0.020, 0.0040)], body)
    horny = tier >= 3
    horn_pair(P.piece("wings", 30.0), P.m("accent") if horny else body, -0.0080, 0.0090, 0.0340 if horny else 0.0290, 0.0520 if horny else 0.0400,
              0.0170 if horny else 0.0140, 0.0100)
    if lance:
        z0 = -socket + 0.012
        F.rod(P.piece("collar", 30.0), [(z0, r + 0.0050), (z0 - 0.005, r + 0.0105), (z0 - 0.011, r + 0.0135), (z0 - 0.017, r + 0.0110),
                                        (z0 - 0.023, r + 0.0070), (z0 - 0.029, r + 0.0110), (z0 - 0.035, r + 0.0170), (z0 - 0.042, r + 0.0200),
                                        (z0 - 0.049, r + 0.0175), (z0 - 0.055, r + 0.0100), (z0 - 0.058, r + 0.0040)], body if tier < 2 else trim)
    if tier >= 1:
        bands = P.piece("bands", 30.0)
        if not lance:
            band(bands, -socket + 0.010, r + 0.0046, 0.0085, trim, out=0.0026)
        band(bands, -socket * 0.45, r + 0.0066, 0.0060, trim, out=0.0026)
        band(bands, -0.014, 0.0122, 0.0070, trim, out=0.0024)

    def face(s):
        return (thick[0] + (thick[1] - thick[0]) * s) / 2
    if tier >= 2:
        s = at * 0.66
        set_ruby(P, P.piece("ruby-seat"), P.piece("ruby"), (0.0, length * s), 0.0180, 0.0320, face(s) * 0.90)
    if tier >= 3:
        places = [(0.0, length * (at * 1.18 + (0.72 - at * 1.18) * i / 4)) for i in range(5)]
        loz = P.piece("lozenges")
        for i, (x, z) in enumerate(places):
            size = 1.0 - 0.10 * i
            for side in (-1, 1):
                F.plate_xz(loz, lozenge(0.0074 * size, 0.0150 * size), 0.0020, 0.0005, trim, at=(x, z), y=side * (face(z / length) * 0.96 + 0.0004))
    if tier >= 4:
        round_flames(P, "flames", -socket * 0.45 + 0.0100, r + 0.0046, 1.0, 0.0340, r * 0.80)


# ------------------------------------------------------------------------------------------------ the quarterstaff

def staff_shaft(P, kind, spec):
    """staff-shaft as a quarterstaff's main part: a shaft turned true, a pair of beads cut in each half. A gold band
    in each bead; a ruby in its lozenge between each pair; a pair of horns by each ruby and gold lozenges along the
    shaft; a crown of flames by each ruby."""
    tier, r, top, butt, cap = P.tier, spec["r"], spec["top"], spec["butt"], spec["cap"]
    trim = P.m("trim")
    high, low = 0.066 + 0.02, spec["hand2"] - 0.066 - 0.02
    upper, lower = (top - cap + high) / 2, (butt + cap + low) / 2
    gap = 0.038
    beads = [upper - gap, upper + gap, lower - gap, lower + gap]
    stations = [(butt, r)]
    for z in sorted(beads):
        stations += [(z - 0.0115, r), (z - 0.0075, r * 1.11), (z - 0.0036, r * 1.02), (z + 0.0036, r * 1.02), (z + 0.0075, r * 1.11), (z + 0.0115, r)]
    stations.append((top, r))
    F.rod(P.piece("shaft", 30.0), stations, P.m("body"))
    if tier >= 1:
        bands = P.piece("bands", 30.0)
        for z in beads:
            band(bands, z, r * 1.02 - 0.0004, 0.0064, trim, out=0.0030)
    if tier >= 2:
        seats, stones = P.piece("ruby-seats"), P.piece("rubies")
        for z in (upper, lower):
            set_ruby(P, seats, stones, (0.0, z), 0.0140, 0.0250, r - 0.0006)
    if tier >= 3:
        horns = P.piece("horns", 30.0)
        horn_pair(horns, P.m("accent"), upper + gap + 0.0130, r - 0.0030, 0.0150, 0.0460, 0.0115, max(r * 0.70, 0.0080))
        horn_pair(horns, P.m("accent"), lower - gap - 0.0130, r - 0.0030, 0.0150, 0.0460, 0.0115, max(r * 0.70, 0.0080), way=-1)
        places = [(0.0, upper + gap + 0.085 + 0.040 * i) for i in range(int((top - cap - upper - gap - 0.11) / 0.040))][:6]
        places += [(0.0, upper - gap - 0.040 - 0.040 * i) for i in range(int((upper - gap - high - 0.07) / 0.040))][:6]
        if places:
            lozenge_row(P.piece("lozenges"), trim, places, r - 0.0010, 0.0066, 0.0140)
    if tier >= 4:
        round_flames(P, "flames", upper + gap + 0.0150, r + 0.0006, 1.0, 0.0400, r * 0.80)
        round_flames(P, "flames-low", lower - gap - 0.0150, r + 0.0006, 1.0, 0.0400, r * 0.80, way=-1)


def staff_caps(P, kind, spec):
    """reinforcement on a quarterstaff: oxblood leather wound under the hands and a turned finial on each end. Gold
    ferrules and wire, the caps' rims gilded; gold caps with a ruby in its lozenge; a pair of horns on each cap; a
    flame for each finial and a band of light under it."""
    tier, r, top, butt, cap = P.tier, spec["r"], spec["top"], spec["butt"], spec["cap"]
    metal, trim = P.m("metal"), P.m("trim")
    high, low = 0.066, spec["hand2"] - 0.066
    F.grip(P.piece("wrap", 22.0), high - low, r + 0.0018, r + 0.0018, P.m("wrap"), top=high, turns=round((high - low) / 0.0150), barrel=0.02,
           slant=0.10)
    if tier >= 1:
        ferrules = P.piece("ferrules", 30.0)
        for z in (high + 0.004, low - 0.004):
            band(ferrules, z, r + 0.0008, 0.0100, trim)
        wire_rings(P.piece("wire", 30.0), trim, [high - (high - low) * (i + 1) / 4 for i in range(3)], r + 0.0028, r + 0.0028)
    f = r + 0.0040
    for name, end, way in (("top", top, 1), ("foot", butt, -1)):
        lay = MOVE(0, 0, end) @ ROT("X", 0 if way < 0 else 180)          # built as the foot's, turned over for the top
        sleeve = IM("sleeve")
        F.rod(sleeve, [(cap, r + 0.0018), (cap - 0.005, f), (0.004, f), (0.000, r + 0.0018)], metal if tier < 2 else trim)
        P.piece(f"cap-{name}", 30.0).merge(sleeve, lay)
        if tier >= 4:
            flame_slab(P, P.piece(f"finial-{name}"), P.piece(f"finial-heart-{name}"), (0.0, end - way * 0.002), way * 0.0760, 0.0290, 0.0085)
            ring = IM("ring")
            K.lathe(ring, [(0.0, 0.0200), (f + 0.0012, 0.0200), (f + 0.0020, 0.0215), (f + 0.0020, 0.0245), (f + 0.0012, 0.0260), (0.0, 0.0260)],
                    seg=32, mat=P.m("rune"))
            P.piece(f"light-{name}", 30.0).merge(ring, lay)
        else:
            spire(P.piece(f"finial-{name}", 30.0), -0.0020, f * 0.92, 0.0560, metal if tier < 2 else trim, matrix=lay @ ROT("X", 180))
        if tier >= 1:
            rims = IM("rims")
            band(rims, cap - 0.004, f - 0.0004, 0.0070, trim, out=0.0026)
            band(rims, 0.006, f - 0.0004, 0.0070, trim, out=0.0026)
            P.piece(f"rims-{name}", 30.0).merge(rims, lay)
        if tier >= 2:
            z = end - way * (cap * 0.52)
            set_ruby(P, P.piece(f"seat-{name}"), P.piece(f"ruby-{name}"), (0.0, z), 0.0130, 0.0240, f - 0.0010, field=True)
        if tier >= 3:
            horn_pair(P.piece(f"horns-{name}", 30.0), P.m("accent"), end - way * 0.010, f - 0.0030, 0.0160, 0.0480, 0.0120, max(r * 0.70, 0.0080),
                      way=way)


# ------------------------------------------------------------------------------------------------ bows

def bow_path(spec, count=61):
    """The upper limb's middle line, [(x, z)]: Roundtable's inside the grip (every maker's limbs leave the grip alike
    and end at the same nocks), then one even swell, as if drawn with a compass."""
    half, gx, sx = spec["half"], spec["grip_x"], spec["string_x"]
    s_grip = (spec["grip"] + 0.014) / half
    more = 0.0 if spec.get("compound") else 0.012
    pts = []
    for i in range(count):
        s = i / (count - 1)
        swell = 0.036 + more * smoothstep(s_grip, s_grip + 0.24, s)
        pts.append((sx + (gx - sx) * (1 - s * s) ** 0.9 + swell * math.sin(math.pi * s ** 0.85) ** 1.3 * (1 - 0.35 * s), half * s))
    return pts


def bow_limbs(P, kind, spec):
    """small-limb, short-limb and long-limb: two limbs of one stave in an even curve, each tip a ring. Gold bindings;
    the rings gilded, a gold line down each limb and a ruby in its lozenge where the limbs leave the grip; spurs of
    black horn beyond the rings and gold lozenges on the line; the line and the rings alight (a compound bow's
    spokes)."""
    import rt
    tier, half = P.tier, spec["half"]
    body, metal, trim = P.m("body"), P.m("metal"), P.m("trim")
    fitting = metal if tier < 1 else trim
    compound = bool(spec.get("compound"))
    path = bow_path(spec)
    n = len(path)
    wide = Curve1([(0.0, spec["wide"][0]), (0.16, spec["wide"][0]), (0.45, spec["wide"][0] * 1.04), (1.0, spec["wide"][1] * 0.94)])
    deep = Curve1([(0.0, spec["deep"][0]), (0.16, spec["deep"][0]), (0.50, spec["deep"][0] * 0.84), (1.0, spec["deep"][1] * 0.94)])
    cut = rt.compound_wheel(spec)[3] + 1 if compound else n
    stave = P.piece("stave", 40.0)
    whole = [(x, 0.0, -z) for x, z in reversed(path[1:cut])] + [(x, 0.0, z) for x, z in path[:cut]]
    shares = [i / (n - 1) for i in range(cut - 1, 0, -1)] + [i / (n - 1) for i in range(cut)]
    across = Vector((0, 1, 0))
    rings = []
    for i, p in enumerate(whole):
        a, b = Vector(whole[max(i - 1, 0)]), Vector(whole[min(i + 1, len(whole) - 1)])
        out = across.cross((b - a).normalized()).normalized()
        w, d = wide(shares[i]), deep(shares[i])
        ring = []
        for k in range(16):
            angle = 2 * math.pi * k / 16
            c, s_ = math.cos(angle), math.sin(angle)
            ring.append(Vector(p) + out * (d * c * (1.0 if c > 0 else 0.86)) + across * (w * s_ * (abs(s_) ** -0.25 if s_ else 1.0) * 0.86))
        rings.append(stave.add(ring))
    for r0, r1 in zip(rings, rings[1:]):
        stave.bridge(r0, r1, body)
    stave.fan(rings[0], Vector(whole[0]), body, flip=True)
    stave.fan(rings[-1], Vector(whole[-1]), body)

    def at(share, sign):
        f = share * (n - 1)
        i = min(int(f), n - 2)
        a, b = Vector((path[i][0], 0, path[i][1] * sign)), Vector((path[i + 1][0], 0, path[i + 1][1] * sign))
        return a + (b - a) * (f - i), (b - a).normalized()

    def laid(share, sign):
        """Lays a piece built about Z at a place on a limb."""
        p, t = at(share, sign)
        return MOVE(*p) @ Vector((0, 0, 1)).rotation_difference(t).to_matrix().to_4x4()

    def side(share):
        return wide(share) * 0.86

    def lozenge_on(im, share, sign, across_, along, mat, out=0.0004):
        p, t = at(share, sign)
        turn = ROT("Y", math.degrees(math.atan2(t.x, t.z)))
        for face in (-1, 1):
            F.plate_xz(im, lozenge(across_, along), 0.0020, 0.0005, mat, matrix=MOVE(p.x, face * (side(share) + out), p.z) @ turn)
    f = (half / 0.5) ** 0.5
    big = 0.0125 * f
    if not compound:
        # The ring beyond each nock, standing in the bow's plane.
        tips = P.piece("rings", 40.0)
        for sign in (-1, 1):
            p, t = at(1.0, sign)
            K.torus(tips, big, deep(1.0) * 0.92, body if tier < 2 else trim if tier < 4 else P.m("rune"), seg=36, around=10,
                    flat=side(1.0) / (deep(1.0) * 0.92),
                    matrix=MOVE(*(p + t * (big * 0.80))) @ ROT("X", 90))
    if tier >= 1:
        binds = P.piece("bindings")
        for sign in (-1, 1):
            for share in (0.30, 0.66):
                one = IM("bind")
                F.ring_band(one, 0.0, deep(share) + 0.0010, side(share) + 0.0010, 0.0120, trim, seg=20, bulge=0.0014)
                binds.merge(one, laid(share, sign))
    s_root = spec["grip"] / half + 0.050 / f
    if tier >= 2:
        seats, stones = P.piece("ruby-seats"), P.piece("rubies")
        for sign in (-1, 1):
            lozenge_on(seats, s_root, sign, 2 * deep(s_root) * 0.82, 0.0270, trim, out=0.0006)
            p, _ = at(s_root, sign)
            K.face_gems(stones, p.x, p.z, side(s_root) + 0.0018, deep(s_root) * 0.46, P.m("gem"), facets=8, both=True, height=0.50, table=0.55)
        lines = P.piece("line")
        grounds = P.piece("line-ground") if tier >= 4 else None
        for sign in (-1, 1):
            for face in (-1, 1):
                pts = []
                for i in range(31):
                    share = 0.34 + 0.28 * i / 30
                    q, _ = at(share, sign)
                    pts.append((q.x, face * (side(share) + (0.0003 if tier < 4 else 0.0009)), q.z))
                if tier >= 4:
                    K.tube(grounds, [(x, face * (abs(y) - 0.0007), z) for x, y, z in pts],
                           [0.0036 * min(1.0, 0.14 + 0.86 * min(i, 30 - i) / 5) for i in range(31)], seg=8, mat=P.m("dark"), reference=(0, 1, 0),
                           flat=0.0008 / 0.0036)
                    F.strip_on(lines, pts[1:-1], 0.0015, 0.0009, P.m("rune"))
                else:
                    F.strip_on(lines, pts, 0.0019, 0.0011, P.m("inlay"))
    if tier >= 3:
        loz = P.piece("lozenges")
        for sign in (-1, 1):
            for share in (0.38, 0.44, 0.50, 0.56):
                lozenge_on(loz, share, sign, 0.0068, 0.0140, trim, out=0.0012 if tier >= 4 else 0.0008)
        if not compound:
            spurs = P.piece("spurs", 30.0)
            for sign in (-1, 1):
                p, t = at(1.0, sign)
                c = p + t * (big * 1.55)
                tip = c + t * (0.040 * f) + Vector((0.026 * f, 0, 0))
                horn(spurs, (c.x, c.z), (tip.x, tip.z), big * 1.05, P.m("accent"), max(side(1.0) * 1.5, 0.0070), bow=0.22 * sign)
    if spec.get("heavy"):
        plates = P.piece("plates")
        for sign in (-1, 1):
            one = IM("plate")
            F.ring_band(one, 0.0, deep(0.47) + 0.0012, side(0.47) + 0.0012, 0.060, P.m("steel") if tier < 1 else trim, seg=20, bulge=0.0010)
            plates.merge(one, laid(0.47, sign))
    if compound:
        cx, cz, radius, _ = rt.compound_wheel(spec)
        steel = P.m("steel")
        wheels, hubs = P.piece("wheels", 35.0), P.piece("hubs", 35.0)
        for sign in (-1, 1):
            one = IM("wheel")
            K.lathe(one, [(radius - 0.0075, -0.0042), (radius - 0.0010, -0.0042), (radius, -0.0030), (radius, 0.0030), (radius - 0.0010, 0.0042),
                          (radius - 0.0075, 0.0042), (radius - 0.0075, -0.0042)], seg=40, mat=steel if tier < 2 else trim)
            for k in range(4):                         # four spokes, each a long lozenge
                bar = IM("spoke")
                F.block_x(bar, [(0.004, 0.0016, 0.0026, 0.0), (radius * 0.45, 0.0046, 0.0026, 0.0), (radius - 0.006, 0.0016, 0.0026, 0.0)],
                          steel if tier < 4 else P.m("rune"), corner=0.0008)
                one.merge(bar, ROT("Z", 90.0 * k + 45.0))
            wheels.merge(one, MOVE(cx, 0, sign * cz) @ ROT("X", 90))
            hub = IM("hub")
            K.lathe(hub, [(0.0, -0.0150), (0.0070, -0.0150), (0.0095, -0.0125), (0.0095, 0.0125), (0.0070, 0.0150), (0.0, 0.0150)], seg=20, mat=fitting)
            hubs.merge(hub, MOVE(cx, 0, sign * cz) @ ROT("X", 90))
            if tier >= 3:
                K.face_gems(P.piece("hub-rubies"), cx, sign * cz, 0.0150, 0.0052, P.m("gem"), facets=8, both=True, height=0.50, table=0.55)


def bow_grip(P, kind, spec):
    """reinforcement on a bow: oxblood leather wound under the hand between two collars. Gold collars and wire; a
    ruby in its lozenge on each side; a horn on the bow's back by each collar; a flame from each collar along the
    stave, on each side."""
    tier, g = P.tier, spec["grip"]
    metal, trim = P.m("metal"), P.m("trim")
    fitting = metal if tier < 1 else trim
    rx, ry = spec["deep"][0] + 0.0038, spec["wide"][0] * 0.86 + 0.0038      # clear of the stave all round
    x0 = spec["grip_x"] + 0.004
    lay = MOVE(x0, 0, 0)
    wrap = IM("wrap")
    F.grip(wrap, 2 * g, rx, ry, P.m("wrap"), top=g, turns=round(2 * g / 0.0150), barrel=0.05, slant=0.10)
    P.piece("wrap", 22.0).merge(wrap, lay)
    collars = P.piece("collars", 30.0)
    for way in (-1, 1):
        band(collars, way * (g + 0.0010), rx + 0.0002, 0.0100, fitting, oval=(ry + 0.0002) / (rx + 0.0002), out=0.0030, matrix=lay)
    if tier >= 1:
        wire = IM("wire")
        wire_rings(wire, trim, [-g * 0.52, g * 0.52], rx + 0.0012, ry + 0.0012)
        P.piece("wire", 30.0).merge(wire, lay)
    if tier >= 2:
        set_ruby(P, P.piece("ruby-seat"), P.piece("ruby"), (x0, 0.0), min(2 * rx * 0.86, 0.0220), 0.0340, ry * 1.05 - 0.0008)
    if tier >= 3:
        horns = P.piece("horns", 30.0)
        for way in (-1, 1):
            horn(horns, (x0 + rx * 0.70, way * (g + 0.0010)), (x0 + rx + 0.0300, way * (g + 0.0460)), 0.0130, P.m("accent"), max(ry * 0.80, 0.0080),
                 bow=-0.25 * way)
    if tier >= 4:
        flames, hearts = P.piece("flames"), P.piece("flame-hearts")
        fw = min(2 * rx * 0.62, 0.0150)
        for way in (-1, 1):
            put_flame(P, flames, hearts, (x0 - 0.0015, way * (g + 0.0035)), way * min(0.0330, fw * 2.6), fw, ry - 0.0034)


def bow_string(P, kind, spec):
    """light-string and strong-string: Roundtable's string; gold beads at the serving's ends; a gold lozenge tied into
    each half; the lozenges alight."""
    import rt
    rt.bow_string(P, kind, spec)
    tier = P.tier
    if rt.NOCK is not None or tier < 2:
        return
    reach, sx = spec["half"], spec["string_x"]
    if spec.get("compound"):
        cx, cz, wheel, _ = rt.compound_wheel(spec)
        reach, sx = cz, cx - wheel
    beads = P.piece("beads")
    for way in (-1, 1):
        K.bead(beads, (sx, 0.0, way * 0.050), 0.0040, P.m("trim"), seg=8)
    if tier >= 3:
        charms = P.piece("charms")
        for way in (-1, 1):
            K.slab(charms, [(sx + x, way * reach * 0.58 + z) for x, z in lozenge(0.0110, 0.0240)], 0.0050, 0.0014,
                   mat=P.m("trim") if tier < 4 else P.m("rune"))


# ------------------------------------------------------------------------------------------------ the crossbow

def heft(P, kind, spec):
    """heft: the crossbow's stock, its edges crisp, a shod butt, the grip under it wound in oxblood leather with the
    wheel for its foot. Gold shoe, collars and a band on the fore-end; a ruby in its lozenge on each cheek with gold
    scrolls beside it; horns of black horn on the butt and a row of gold lozenges down the fore-end; the lozenges
    alight."""
    import rt_xbow as X
    tier = P.tier
    body, metal, trim = P.m("body"), P.m("metal"), P.m("trim")
    fitting = metal if tier < 1 else trim
    F.block_x(P.piece("stock", 30.0), X.stock_stations(spec), body, corner=0.0050, steps=2)
    g0, g1 = spec["grip"]
    r = spec["grip_r"]
    wound = IM("wrap")
    F.grip(wound, g1 - 0.006 - (g0 + 0.006), r, r * 0.90, P.m("wrap"), top=g1 - 0.006, turns=6, barrel=0.07, slant=0.10)
    P.piece("wrap", 22.0).merge(wound)
    grip = P.piece("grip", 30.0)
    F.rod(grip, [(g1 - 0.008, r * 1.02), (g1 - 0.002, r * 1.10), (g1 + 0.010, r * 1.22)], body, seg=24, oval=0.90)
    F.rod(grip, [(g0 - 0.004, r * 0.80), (g0, r * 1.20), (g0 + 0.006, r * 1.10), (g0 + 0.009, r * 0.98)], body, seg=24, oval=0.90)
    _wheel(P, "grip-wheel", g0 - 0.0010, 0.62, squeeze=1.20)
    _, _, bz = X.stock_at(spec, -0.236)
    F.block_x(P.piece("shoe", 30.0), [(-0.2475, 0.0160, 0.0160, bz), (-0.2440, 0.0200, 0.0200, bz), (-0.2250, 0.0200, 0.0200, bz)], fitting, corner=0.0055,
              steps=2)
    if tier >= 1:
        fittings = P.piece("fittings", 30.0)
        F.ring_band(fittings, g1 - 0.006, r * 1.08, r * 0.97, 0.0060, trim)
        F.ring_band(fittings, g0 + 0.003, r * 1.08, r * 0.97, 0.0060, trim)
        w, h, cz = X.stock_at(spec, 0.245)
        F.block_x(fittings, [(0.2385, w + 0.0006, h + 0.0006, cz), (0.2405, w + 0.0018, h + 0.0018, cz), (0.2495, w + 0.0018, h + 0.0018, cz),
                             (0.2515, w + 0.0006, h + 0.0006, cz)], trim, corner=0.0055, steps=2)
    if tier >= 2:
        w, h, cz = X.stock_at(spec, -0.150)
        set_ruby(P, P.piece("ruby-seat"), P.piece("ruby"), (-0.150, cz - 0.0010), 0.0200, 0.0280, w - 0.0004)
        scrolls = P.piece("scrolls")
        for sx in (-1, 1):
            for sz in (-1, 1):
                anchors = [(-0.150 + sx * 0.0125, cz - 0.0010 + sz * 0.0016), (-0.150 + sx * 0.0260, cz - 0.0010 + sz * 0.0068),
                           (-0.150 + sx * 0.0400, cz - 0.0010 + sz * 0.0040)]
                scroll_on(scrolls, trim, anchors, lambda x, z: X.stock_at(spec, x)[0], 0.0015, 0.0046, turn=-sx * sz)
    if tier >= 3:
        horns = P.piece("horns", 30.0)
        horn(horns, (-0.2380, bz + 0.0170), (-0.1960, bz + 0.0640), 0.0170, P.m("accent"), 0.0170, bow=0.25)
        horn(horns, (-0.2380, bz - 0.0170), (-0.1960, bz - 0.0640), 0.0170, P.m("accent"), 0.0170, bow=-0.25)
        loz = P.piece("lozenges")
        for i in range(6):
            x = 0.108 + 0.0235 * i
            w, h, cz = X.stock_at(spec, x)
            for face in (-1, 1):
                F.plate_xz(loz, lozenge(0.0170, 0.0100), 0.0020, 0.0005, trim if tier < 4 else P.m("rune"), at=(x, cz), y=face * (w + 0.0004))


def mechanism(P, kind, spec):
    """mechanism: a flat prod, each tip a ring, in a crisp housing; the lock between two plates drawn to a point at
    both ends, a curved trigger and a stirrup like a lozenge. Gold rims and rings; gold lock plates with a ruby in its
    lozenge; horns of black horn before the housing and a gold lozenge on each of its sides; the rings alight and a
    flame on the stirrup's point."""
    import rt_xbow as X
    tier = P.tier
    body, edge, trim = P.m("body"), P.m("edge"), P.m("trim")
    fitting = edge if tier < 1 else trim
    pz, nx = X.prod_height(spec), spec["nut_x"]
    path = X.prod_path(spec)
    n = len(path)
    radii = [0.0034 + 0.0032 * (1 - abs(-1 + 2 * i / (n - 1)) ** 1.5) for i in range(n)]
    K.tube(P.piece("prod", 30.0), [(x, y, pz) for x, y in path], radii, seg=12, mat=body, reference=(0, 0, 1), flat=2.2)
    rings = P.piece("tips", 30.0)
    big = 0.0105
    for i0, i1 in ((0, 1), (n - 1, n - 2)):
        a, b = Vector((path[i0][0], path[i0][1], pz)), Vector((path[i1][0], path[i1][1], pz))
        out = (a - b).normalized()
        K.torus(rings, big, 0.0034, fitting if tier < 4 else P.m("rune"), seg=32, around=8, flat=1.6, matrix=MOVE(*(a + out * (big - 0.0020))))
    hw, hh, hc = X.stock_at(spec, 0.380)
    F.block_x(P.piece("housing", 30.0), [(0.3480, hw + 0.0010, hh + 0.0010, hc), (0.3510, hw + 0.0034, hh + 0.0034, hc),
                                         (0.4090, hw + 0.0034, hh + 0.0034, hc), (0.4120, hw + 0.0010, hh + 0.0010, hc)], body, corner=0.0040, steps=1)
    loop = [(0.406, 0.0120, hc), (0.452, 0.0360, hc), (0.512, 0.0, hc), (0.452, -0.0360, hc), (0.406, -0.0120, hc)]
    K.tube(P.piece("stirrup", 30.0), loop, 0.0046, seg=8, mat=body, reference=(0, 0, 1), flat=0.9)
    w, h, cz = X.stock_at(spec, nx)
    top = cz + h
    lock = P.piece("lock")
    plate = [(-0.0460, top - 0.0140), (-0.0300, top - 0.0010), (0.0300, top - 0.0010), (0.0460, top - 0.0140), (0.0300, top - 0.0270),
             (-0.0300, top - 0.0270)]
    for face in (-1, 1):
        F.plate_xz(lock, plate, 0.0030, 0.0009, body if tier < 2 else trim, at=(nx, 0.0), y=face * (w + 0.0010))
    K.lathe(P.piece("nut", 30.0), [(0.0, -0.0150), (0.0092, -0.0150), (0.0106, -0.0132), (0.0106, 0.0132), (0.0092, 0.0150), (0.0, 0.0150)],
            seg=20, mat=edge, axis_matrix=MOVE(nx, 0, top - 0.0015) @ ROT("X", 90))
    pull = K.curve_points([(0.0500, 0, 0.036), (0.0520, 0, 0.016), (0.0610, 0, -0.002), (0.0780, 0, -0.011), (0.0900, 0, -0.006), (0.0880, 0, 0.002)], 20)
    trigger = P.piece("trigger", 30.0)
    K.tube(trigger, pull, [0.0034 - 0.0014 * (q / 19) for q in range(20)], seg=8, mat=edge, reference=(0, 1, 0), flat=1.6)
    K.bead(trigger, tuple(pull[-1]), 0.0036, edge, seg=10)
    if tier >= 1:
        rims = P.piece("rims", 30.0)
        for x in (0.3525, 0.4075):
            F.block_x(rims, [(x - 0.0026, hw + 0.0034, hh + 0.0034, hc), (x - 0.0014, hw + 0.0052, hh + 0.0052, hc),
                             (x + 0.0014, hw + 0.0052, hh + 0.0052, hc), (x + 0.0026, hw + 0.0034, hh + 0.0034, hc)], trim, corner=0.0048, steps=1)
    if tier >= 2:
        set_ruby(P, P.piece("ruby-seat"), P.piece("ruby"), (nx, top - 0.0140), 0.0150, 0.0170, w + 0.0022, field=True)
    if tier >= 3:
        horns = P.piece("horns", 30.0)
        for side in (-1, 1):
            one = IM("horn")
            horn(one, (0.0, 0.0), (0.0520, 0.0340), 0.0150, P.m("accent"), 0.0100, bow=-0.25)
            horns.merge(one, MOVE(0.4060, side * (hw + 0.0010), hc + hh + 0.0010) @ ROT("X", -90 * side))
        loz = P.piece("lozenges")
        for face in (-1, 1):
            F.plate_xz(loz, lozenge(0.0300, 0.0200), 0.0020, 0.0005, trim, at=(0.3800, hc), y=face * (hw + 0.0036))
    if tier >= 4:
        one, heart = IM("flame"), IM("heart")
        flame_slab(P, one, heart, (0.0, 0.0), 0.0560, 0.0220, 0.0070)
        turn = MOVE(0.5100, 0, hc) @ ROT("X", 90) @ ROT("Y", 90)
        P.piece("flame").merge(one, turn)
        P.piece("flame-heart").merge(heart, turn)


from rt_xbow import crossbow_string  # noqa: E402,F401  (the string is Roundtable's: every maker's is plain)
