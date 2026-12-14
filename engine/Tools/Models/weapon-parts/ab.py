# GM3 step 9: Abyss parts (heads, handles, guards). "Every edge jagged, every edge hungry": nothing symmetric that
# could be crooked, every outline in teeth, spurs and claws. The old game's shapes kept: the one-edged blade with a saw
# edge and a spur on its back by the point, the bat-wing guard, the talon pommel, the ragged axe, the spiked ball.
# The ladder (O3: one shape, each rarity adds finish and pieces): common the bare jagged shapes; uncommon riveted steel
# straps and thorns; rare violet metal in toothed plates and the eye, a violet stone with a slit pupil; epic the maw:
# fangs of bone, and the jagged star behind the eye; legendary fissures of violet light and the eye alight.
import math

from mathutils import Matrix, Vector

import itemkit as K
from itemkit import IM, MOVE, ROT, Curve1, smoothstep
import forge as F
from bb import mitred, clipped, ramp

MAKER = "abyss"


def saw(u, steep=0.16):
    """A saw tooth over u in 0..1: 0 at its foot, 1 at the peak `steep` in, straight down to 0 at its end."""
    u = u % 1.0
    return u / steep if u < steep else (1.0 - u) / (1.0 - steep)


def thorn(size, hook=0.30, wide=0.44):
    """A thorn's outline (x across, z along): `size` long from its foot on z = 0, its tip hooked toward +X."""
    h = size * wide / 2
    return [(-h, -size * 0.06), (h, -size * 0.06), (h * 0.55 + size * hook * 0.30, size * 0.52), (size * hook, size),
            (-h * 0.34 + size * hook * 0.22, size * 0.50)]


def put_thorn(im, at, lean, size, depth, mat, hook=0.30, wide=0.44, y=0.0, flip=False):
    """A flat thorn in the XZ plane standing at (x, z), leaning `lean` degrees from +Z toward +X; `flip` hooks it the
    other way."""
    outline = thorn(size, hook, wide)
    if flip:
        outline = [(-x, z) for x, z in outline]
    F.plate_xz(im, outline, depth, min(0.0012, depth * 0.3, size * 0.05), mat, y=y, matrix=MOVE(at[0], 0, at[1]) @ ROT("Y", lean))


def almond(long, tall, n=7):
    """An eye's outline: two arcs meeting in points at the ends of its long axis (X)."""
    pts = []
    for i in range(n + 1):
        t = -1 + 2 * i / n
        pts.append((t * long / 2, -tall / 2 * (1 - t * t)))
    for i in range(1, n):
        t = 1 - 2 * i / n
        pts.append((t * long / 2, tall / 2 * (1 - t * t)))
    return pts


def star(radius, points=9, inner=0.50, seed=0):
    """The jagged star of the maker's mark: points of three lengths about a middle."""
    out = []
    for i in range(points * 2):
        a = math.pi / 2 + math.pi * i / points
        r = radius * ((1.0, 0.80, 1.16)[(i // 2 + seed) % 3] if i % 2 == 0 else inner)
        out.append((r * math.cos(a), r * math.sin(a)))
    return out


def crack(a, b, kinks=4, amp=0.004):
    """A fissure's path from a to b (x, z): straight runs that kink from side to side."""
    a, b = Vector(a), Vector(b)
    d = b - a
    n = Vector((-d.y, d.x)).normalized()
    pts = [tuple(a)]
    for i in range(1, kinks + 1):
        sway = (1 if i % 2 else -1) * amp * (0.65 + 0.35 * ((i * 5) % 3) / 2)
        t = (i - 0.15 * (i % 2)) / (kinks + 1)
        pts.append(tuple(a + d * t + n * sway))
    pts.append(tuple(b))
    return pts


def fissure(P, grounds, lights, pts, half, y, faces=(-1, 1)):
    """A fissure on the faces at depth y: a dark crack, violet light in it."""
    for face in faces:
        K.slab(grounds, mitred(pts, half * 2.3), 0.0016, 0.0004, mat=P.m("dark"), y=face * (y + 0.0002))
        K.slab(lights, mitred(pts, half), 0.0016, 0.0003, mat=P.m("rune"), y=face * (y + 0.0012))


def eye(P, seats, stones, slits, at, size, y, turn=0.0, faces=(-1, 1)):
    """The Abyss' eye on the faces at depth y, at (x, z): an almond setting `size` long, the violet stone, its slit
    pupil standing upright. `turn` leans the long axis from X (the pupil stays upright)."""
    long, tall = size, size * 0.60
    radius = tall * 0.40
    lay = MOVE(at[0], 0, at[1]) @ ROT("Y", turn)
    slit = almond(radius * 1.30, radius * 0.36) if abs(turn) > 45 else [(x, z) for z, x in almond(radius * 1.30, radius * 0.36)]
    for face in faces:
        F.plate_xz(seats, almond(long, tall), 0.0032, 0.0010, P.m("trim"), y=face * (y + 0.0010), matrix=lay)
        F.plate_xz(slits, slit, 0.0008, 0.0002, P.m("dark"), y=face * (y + 0.0024 + radius * 0.40 + 0.0003), matrix=lay)
    K.face_gems(stones, at[0], at[1], y + 0.0024, radius, P.m("gem"), facets=10, both=len(faces) == 2, height=0.40, table=0.72)


# ------------------------------------------------------------------------------------------------ blades

BLADES = {   # the edge's reach at the root and by the point, the teeth, how deep they bite, the back's spur, where it stands
    "longsword": dict(w0=0.0300, w1=0.0345, teeth=7, bite=0.0108, spur=0.0200, clip=0.845, bevel=0.42),
    "dagger": dict(w0=0.0200, w1=0.0235, teeth=4, bite=0.0072, spur=0.0130, clip=0.730, bevel=0.44),
    "greatsword": dict(w0=0.0440, w1=0.0520, teeth=8, bite=0.0152, spur=0.0280, clip=0.855, bevel=0.40),
    "zweihander": dict(w0=0.0370, w1=0.0440, teeth=8, bite=0.0132, spur=0.0250, clip=0.865, bevel=0.40),
    "rapier": dict(w0=0.0135, w1=0.0150, teeth=9, bite=0.0046, spur=0.0100, clip=0.910, bevel=0.46),
}
BACK = 0.92          # the back's reach over the edge's


def blade(P, kind, spec):
    """long-blade, short-blade, heavy-blade, thin-blade: one edge cut in saw teeth that catch on the way out, a flat
    back with a spur by the point, a channel under the back. A steel strap riveted over the back, thorns on it; the
    strap violet, its inner edge in teeth, the channel violet; a collar of violet metal about the root and the maw's
    fangs of bone standing on it, the thorns bone; a fissure of violet light up the flat."""
    tier, b = P.tier, BLADES[kind]
    length, thick = spec["blade"], spec["thick"]
    w0, w1, clip, bite, spur, count, bevel = b["w0"], b["w1"], b["clip"], b["bite"], b["spur"], b["teeth"], b["bevel"]
    trim = P.m("trim")
    ricasso = kind == "zweihander"
    small = kind in ("dagger", "rapier")
    tx = w1 * 0.20                                               # the point, off the middle toward the edge
    s_a = 0.215 if ricasso else 0.100 if kind == "dagger" else 0.060         # where the teeth begin
    s_b = clip + (1 - clip) * 0.30                               # and end
    pitch, steep = (s_b - s_a) / count, 0.16
    under = 0.045 if small else 0.030                            # the shares of the length the spur's underside
    over = 0.050 if small else 0.035                             # and its upper side take

    def reach(s):
        return w0 + (w1 - w0) * smoothstep(0.0, clip, s)

    def plain(s):
        w = reach(min(s, s_b))
        if s <= s_a:
            edge = w - bite * s / s_a                            # full at the guard, down to the first tooth's foot
        elif s < s_b:
            edge = w - bite * (1 - saw((s - s_a) / pitch, steep))
        else:
            u = (s - s_b) / (1 - s_b)
            edge = tx + (w - bite - tx) * (1 - u ** 1.7)
        wb = reach(min(s, clip)) * BACK
        if s <= clip - under:
            back = -wb
        elif s <= clip:
            back = -wb - spur * (s - (clip - under)) / under
        elif s <= clip + over:
            back = -(wb + spur) + (spur + wb * 0.22) * (s - clip) / over
        else:
            u = (s - clip - over) / (1 - clip - over)
            back = -wb * 0.78 + (tx + wb * 0.78) * u ** 0.9
        return back, edge

    def outline(s):
        if ricasso:                                              # a square ricasso to grip, two fangs for lugs, then the blade
            if s < 0.135:
                return -0.0255, 0.0255
            if s < 0.141:
                u = (s - 0.135) / 0.006
                return -0.0255 - 0.0375 * u, 0.0255 + 0.0375 * u
            if s < 0.200:
                u = (s - 0.141) / 0.059
                back, edge = plain(0.200)
                return -0.0630 + (back + 0.0630) * u, 0.0630 + (edge - 0.0630) * u
        return plain(s)

    def half(s):
        """Half the blade's thickness at its flats."""
        back, edge = outline(s)
        return min(thick[0] + (thick[1] - thick[0]) * s, 0.0012 + (edge - back) * 0.55) / 2
    g_start = (0.235 if ricasso else s_a + 0.035) if not small else s_a + 0.05
    g_end = clip - under - 0.035
    span = 1 + BACK                                              # the blade's width over the edge's reach
    taper = 0.060 if not small else 0.080

    def lane(s):
        if s < g_start - 0.03 or s > g_end + 0.03:
            return None
        w = reach(s)
        x0, x1 = -w * BACK + w * span * 0.24, -w * BACK + w * span * 0.44
        f = min(1.0, max(0.10, min(s - g_start, g_end - s) / taper))        # drawn to a point at both ends
        return (x0 + x1) / 2 - (x1 - x0) / 2 * f, (x0 + x1) / 2 + (x1 - x0) / 2 * f

    def grind(s):
        if ricasso and s < 0.200:
            return None
        if s <= s_b:
            return reach(s) * (1 - span * bevel)
        w = reach(s_b)
        share = (span * bevel * w - bite) / (span * w - bite)    # the same line where the belly begins
        back, edge = outline(s)
        return edge - (edge - back) * share
    knots = [s_a + pitch * k for k in range(count + 1)] + [s_a + pitch * (k + steep) for k in range(count)] + [clip - under, clip, clip + over]
    if ricasso:
        knots += [0.135, 0.141, 0.200]
    knots += [g_start, g_start + taper / 2, g_start + taper, g_end - taper, g_end - taper / 2, g_end]
    channel = P.m("dark") if tier >= 4 else P.m("inlay") if tier >= 2 else P.m("deep")
    deep = 0.0024 if kind != "rapier" else 0.0015
    F.backblade(P.piece("blade", 14.0), length, outline, thick, (P.m("body"), P.m("edge"), channel),
                groove=(0.24, 0.44, deep, g_start, g_end), bevel=bevel,
                point=0.10 if kind != "dagger" else 0.18, dense=tuple((s, s) for s in knots), lane=lane, grind=grind, apart=5e-4, root_fan=True)
    s0, s1 = (0.215 if ricasso else 0.030), clip - under - 0.012
    inner = min(0.0075, w0 * 0.26)
    if tier >= 1:
        # The strap folded over the back and riveted through, its inner edge cut in teeth.
        fitting = P.m("metal.edge") if tier < 2 else trim
        outer = [(outline(s0 + (s1 - s0) * i / 30)[0] - 0.0028, length * (s0 + (s1 - s0) * i / 30)) for i in range(31)]
        cuts = max(4, round((s1 - s0) * length / (0.050 if not small else 0.030)))
        line = []
        for i in range(cuts):
            sa, sb = s0 + (s1 - s0) * i / cuts, s0 + (s1 - s0) * (i + 0.74) / cuts
            line += [(outline(sa)[0] + inner * 0.50, length * sa), (outline(sb)[0] + inner * 1.45, length * sb)]
        line.append((outline(s1)[0] + inner * 0.50, length * s1))
        K.slab(P.piece("strap", 20.0), outer + list(reversed(line)), thick[0] + 0.0052, 0.0012, mat=fitting)
        rivets = P.piece("rivets")
        n = max(2, round((s1 - s0) * length / (0.062 if not small else 0.046)))
        for i in range(n):
            s = s0 + (s1 - s0) * (i + 0.5) / n
            for face in (-1, 1):
                K.bead(rivets, (outline(s)[0] + inner * 0.34, face * (thick[0] / 2 + 0.0026), length * s), 0.0021, P.m("metal"), seg=8)
        # Thorns on the back, hooked toward the point.
        thorns = P.piece("thorns")
        places = (0.34, 0.74) if small else (0.26, 0.52, 0.78)
        if tier >= 3:
            places = (0.22, 0.56, 0.86) if small else (0.14, 0.33, 0.52, 0.70, 0.88)
        for share in places:
            s = s0 + (s1 - s0) * share
            put_thorn(thorns, (outline(s)[0] - 0.0012, length * s), -58.0, spur * (1.25 if tier < 3 else 1.55), max(thick[0] * 0.50, 0.0055),
                      fitting if tier < 3 else P.m("accent"))
    if tier >= 3:
        # The maw: a collar of violet metal about the root, fangs of bone standing on it, the canines at its sides.
        back, edge = outline(0.0)
        xa, xb = back - 0.0020, edge + 0.0020
        K.slab(P.piece("collar"), clipped(xa, xb, -0.0030, 0.0085 * (0.7 + 0.3 * spec["orn"]), 0.0016), thick[0] + 0.0044, 0.0010, mat=trim)
        fangs = P.piece("fangs")
        fa, fb = back + 0.0040, grind(0.02) - 0.0020 if not ricasso else edge - 0.0040
        big = min(0.046 * spec["orn"], (fb - fa) * 1.25)
        xl, xr = fa + big * 0.13 + 0.0010, fb - big * 0.13 - 0.0010
        room = (xr - xl) - big * 0.26
        few = max(0, int(room / (big * 0.128 + 0.0012)))
        teeth = [(xl, 1.0, -6.0, 0.26), (xr, 1.0, 6.0, 0.26)]
        teeth += [(xl + (xr - xl) * (i + 1) / (few + 1), 0.40, 0.0, 0.32) for i in range(few)]
        for x, share, lean, wide in teeth:
            for face in (-1, 1):
                put_thorn(fangs, (x, 0.0050), lean, big * share, 0.0030, P.m("accent"), hook=0.06 * (1 if x < (fa + fb) / 2 else -1), wide=wide,
                          y=face * (thick[0] / 2 + 0.0008))
    if tier >= 4:
        # The channel is a fissure: dark, a bolt of violet light kinking along its floor.
        sa, sb = g_start + 0.060, g_end - 0.060
        kinks = 7 if not small else 4
        lights = P.piece("fissure-light")
        for face in (-1, 1):
            pts = []
            for i in range(kinks + 2):
                s_ = sa + (sb - sa) * i / (kinks + 1)
                x0, x1 = lane(s_)
                sway = 0.0 if i in (0, kinks + 1) else (1 if i % 2 else -1) * (0.21 + 0.07 * ((i * 5) % 3) / 2)
                pts.append(((x0 + x1) / 2 + (x1 - x0) * sway, face * (half(s_) - min(deep, half(s_) * 0.55) + 0.0005), length * s_))
            wide = lane((sa + sb) / 2)
            F.strip_on(lights, pts, max(0.0013, (wide[1] - wide[0]) * 0.20), 0.0010, P.m("rune"))


# ------------------------------------------------------------------------------------------------ crossguards

GUARDS = {
    "longsword": dict(bar=0.0120, depth=0.030),
    "dagger": dict(bar=0.0090, depth=0.024),
    "greatsword": dict(bar=0.0145, depth=0.036),
    "zweihander": dict(bar=0.0140, depth=0.035),
    "rapier": dict(bar=0.0082, depth=0.020),
}
def bow_arc(a, b, bulge, n=5):
    """Points from a toward b (b left out) on a curve that bows `bulge` to the left of a -> b."""
    a, b = Vector(a), Vector(b)
    d = b - a
    c = (a + b) / 2 + Vector((-d.y, d.x)).normalized() * bulge * 2
    return [tuple(a * (1 - t) ** 2 + c * (2 * t * (1 - t)) + b * (t * t)) for t in (i / n for i in range(n))]


def cornered(corners):
    """A closed outline through sharp corners [(point, how far the side that leaves it bows to its left)]."""
    out = []
    for (a, bulge), (b, _) in zip(corners, corners[1:] + corners[:1]):
        out += bow_arc(a, b, bulge) if bulge else [tuple(a)]
    return out


def crossguard(P, kind, spec):
    """A bat's wing about the blade: the arm under the edge ends in a claw that reaches down over the hand, the arm
    under the back in a horn that rises to catch a blade; a low peak between them. Rivets and steel thorns; violet
    plates cut in teeth along the arms and the eye in the middle; the jagged star behind the eye, fangs of bone beside
    the blade, the thorns bone; fissures of light from the eye along the arms."""
    tier = P.tier
    g = GUARDS[kind]
    o, gz = spec["orn"], spec["gz"]
    span, bar, depth = spec["span"], g["bar"], g["depth"]
    body, trim = P.m("metal"), P.m("trim")
    fitting = P.m("metal.edge") if tier < 2 else trim
    bw = spec["half"][0] + 0.004 * (0.6 + 0.4 * o)
    arm = span - bw

    def at(sign, share, zb):
        return sign * (bw + arm * share), gz + bar * zb
    # Each arm a bat's wing: scallops between fingers below, a spike on its wrist, its end hooked down in a claw;
    # the wing under the blade's back carries a horn for its spike and a shorter claw.
    outline = cornered([
        (at(1, 0.00, -1.00), 0.45 * bar), (at(1, 0.36, -1.90), 0.45 * bar), (at(1, 0.72, -2.30), 0.35 * bar), (at(1, 1.06, -3.60), -0.12 * bar),
        (at(1, 1.00, -0.90), 0.0), (at(1, 0.74, 0.70), 0.0), (at(1, 0.66, 2.60), 0.0), (at(1, 0.50, 0.85), 0.22 * bar),
        (at(1, 0.00, 1.00), 0.0), ((bw * 0.52, gz + bar * 1.10), 0.0), ((bw * 0.10, gz + bar * 1.95), 0.0), ((-bw * 0.52, gz + bar * 1.12), 0.0),
        (at(-1, 0.00, 1.00), 0.20 * bar), (at(-1, 0.40, 0.85), 0.25 * bar), (at(-1, 0.66, 4.00), -0.30 * bar), (at(-1, 0.82, 0.90), 0.0),
        (at(-1, 1.00, -0.60), -0.10 * bar), (at(-1, 1.04, -2.90), 0.30 * bar), (at(-1, 0.70, -2.00), 0.40 * bar), (at(-1, 0.36, -1.75), 0.40 * bar),
        (at(-1, 0.00, -1.00), 0.0)])
    K.slab(P.piece("wings", 24.0), outline, depth, 0.0022, mat=body)
    if kind == "rapier":
        # The knuckle bow: flat stock in crooked runs from the claw down to beside the pommel.
        foot = spec["grip_top"] - spec["grip"] - 0.006
        x0, z0 = at(1, 0.97, -2.0)
        spine = [(x0, z0), (x0 + 0.012, gz - 0.040), (x0 - 0.010, foot + 0.036), (0.0250, foot + 0.0050)]
        K.slab(P.piece("bow"), mitred(spine, 0.0034), 0.0086, 0.0014, mat=body if tier < 2 else trim)
    y = depth / 2
    if tier >= 1:
        rivets, thorns = P.piece("rivets"), P.piece("thorns")
        for sign, spots in ((1, ((0.20, -0.05), (0.62, -0.30))), (-1, ((0.22, 0.0), (0.66, 0.10)))):
            for share, zb in spots:
                x, z = at(sign, share, zb)
                for face in (-1, 1):
                    K.bead(rivets, (x, face * (y + (0.0018 if tier >= 2 else 0.0004)), z), 0.0030 * (0.6 + 0.4 * o), body if tier < 3 else fitting,
                           seg=8)
        bone = fitting if tier < 3 else P.m("accent")
        size = 0.021 * o * (1.0 if tier < 3 else 1.18)
        put_thorn(thorns, at(1, 0.24, 0.62), 12.0, size, depth * 0.52, bone)
        put_thorn(thorns, at(-1, 0.22, 0.62), -12.0, size * 0.86, depth * 0.52, bone, flip=True)
    long = min(1.75 * bw, 2 * bar * 1.22 / 0.60)
    if tier >= 2:
        # A violet plate along each arm, its lower edge in teeth; the eye in the middle.
        plates = P.piece("plates")
        for sign, mid in ((1, ramp([(0.0, 0.0), (0.5, -0.10), (0.84, -0.42)])), (-1, ramp([(0.0, 0.0), (0.5, 0.06), (0.80, 0.22)]))):
            a, b_, cuts = 0.10, 0.80 if sign > 0 else 0.76, 4 if arm > 0.05 else 3
            upper = [at(sign, share, mid(share) + (0.44, 0.50, 0.40)[i]) for i, share in enumerate((a, 0.5, b_))]
            lower = []
            for i in range(cuts):
                sa, sb = a + (b_ - a) * i / cuts, a + (b_ - a) * (i + 0.30) / cuts
                lower += [at(sign, sa, mid(sa) - 0.08), at(sign, sb, mid(sb) - 0.60)]
            lower.append(at(sign, b_, mid(b_) - 0.08))
            K.slab(plates, upper + list(reversed(lower)), depth + 0.0030, 0.0009, mat=trim)
        eye(P, P.piece("eye-seat"), P.piece("eye-stone"), P.piece("eye-slit"), (0.0, gz), long, y)
    if tier >= 3:
        K.slab(P.piece("star"), [(x, z + gz) for x, z in star(long * 0.74)], depth + 0.0012, 0.0008, mat=P.m("dark"))
    if tier >= 4:
        grounds, lights = P.piece("fissure-ground"), P.piece("fissure-light")
        halfw = max(0.0015, bar * 0.14)
        for sign, end in ((1, (0.80, -0.30)), (-1, (0.76, 0.34))):
            a = (sign * (long / 2 + 0.0030), gz)
            pts = crack(a, at(sign, *end), kinks=3, amp=bar * 0.22)
            fissure(P, grounds, lights, pts, halfw, y + 0.0015)


# ------------------------------------------------------------------------------------------------ sword handles

def _talon(P, name, pz, k, squeeze=0.80, mat=None):
    """The talon pommel down from pz: four sides, broad shoulders drawn to a point. Returns its shoulders' radius."""
    r = 0.0215 * (0.5 + 0.5 * k)
    piece = IM("talon")
    K.lathe(piece, [(0.0, 0.0), (r * 0.72, 0.0), (r, -0.0040), (r * 1.04, -0.0130 * k), (r * 0.46, -0.0300 * k), (r * 0.20, -0.0460 * k),
                    (0.0, -0.0620 * k)], seg=4, mat=mat or P.m("metal"))
    P.piece(name, 30.0).merge(piece, MOVE(0, 0, pz) @ Matrix.Diagonal((1.0, squeeze, 1.0, 1.0)) @ ROT("Z", 45))
    return r


def _pommel(P, pz, k, squeeze=0.80):
    """The talon and what the rarities add: steel thorns at its shoulders; a violet stone with its pupil in its front
    and back; bone thorns and a second pair."""
    tier = P.tier
    trim = P.m("trim")
    fitting = P.m("metal") if tier < 2 else trim
    r = _talon(P, "pommel", pz, k, squeeze)
    flat = r * 1.04 * math.cos(math.pi / 4)
    if tier >= 1:
        thorns = P.piece("pommel-thorns")
        bone = (P.m("metal.edge") if tier < 2 else trim) if tier < 3 else P.m("accent")
        rows = ((-0.0100, 0.022, 132.0),) if tier < 3 else ((-0.0085, 0.026, 126.0), (-0.0250, 0.017, 150.0))
        for dz, size, lean in rows:
            reach = flat * (1.0 if dz > -0.014 else 0.52)
            for sign in (-1, 1):
                put_thorn(thorns, (sign * reach * 0.86, pz + dz * k), sign * lean, size * k, 0.0062 * k, bone, flip=sign < 0)
    if tier >= 2:
        eye(P, P.piece("pommel-seat"), P.piece("pommel-stone"), P.piece("pommel-slit"), (0.0, pz - 0.0105 * k), 0.0250 * k, flat * squeeze - 0.0004)
    return fitting


def sword_handle(P, kind, spec):
    """short-handle and medium-handle on a blade: a wound grip and a talon for a pommel. A steel collar and thorns at
    the talon's shoulders; violet collars cut in teeth and the eye in the talon; bone thorns, two pairs; a fissure of
    light down the grip."""
    tier, k = P.tier, spec["pommel"]
    top, length, rx, ry = spec["grip_top"], spec["grip"], spec["rx"], spec["ry"]
    metal, trim = P.m("metal"), P.m("trim")
    fitting = metal if tier < 2 else trim
    F.grip(P.piece("grip", 22.0), length, rx, ry, P.m("hold"), top=top, turns=max(5, round(length / 0.0165)))
    oval = Matrix.Diagonal((1.0, (ry + 0.0034) / (rx + 0.0034), 1.0, 1.0))
    r = rx + 0.0034
    places = [(top - 0.0040, 1), (top - length + 0.0060, -1)] + ([(top - length * 0.50, 1)] if spec.get("two") and tier >= 1 else [])
    collars = P.piece("collars", 30.0)
    for z, way in places:
        if tier >= 2:
            # A crown of teeth, pointing away from the hand.
            crown = IM("crown")
            F.crown_ring(crown, r, 0.0, 0.0050, 0.0125, 8, 0.0034, trim)
            K.lathe(crown, [(0.0, -0.0030), (r + 0.0006, -0.0030), (r + 0.0006, 0.0006), (0.0, 0.0006)], seg=32, mat=trim)
            collars.merge(crown, MOVE(0, 0, z - way * 0.0040) @ oval @ ROT("X", 0 if way > 0 else 180))
        else:
            K.lathe(collars, [(0.0, -0.0050), (r - 0.0034, -0.0050), (r, -0.0036), (r, 0.0036), (r - 0.0034, 0.0050), (0.0, 0.0050)], seg=32, mat=fitting,
                    axis_matrix=MOVE(0, 0, z) @ oval)
    _pommel(P, top - length + 0.0020, k)
    if tier >= 4:
        grounds, lights = P.piece("fissure-ground"), P.piece("fissure-light")
        pts = crack((0.0, top - 0.0200), (0.0, top - length + 0.0200), kinks=5 if length > 0.15 else 3, amp=rx * 0.30)
        fissure(P, grounds, lights, pts, 0.0018, ry * 1.07 + 0.0002)


# ------------------------------------------------------------------------------------------------ round work

def thorn_ring(im, z, radius, count, size, mat, lean=40.0, start=0.0, oval=1.0, way=1, matrix=None):
    """Thorns about Z at z: cones standing out from an oval of `radius`, leaning toward +Z (way 1) or -Z."""
    piece = IM("thorns")
    for i in range(count):
        a = math.radians(start + 360.0 * i / count)
        out = Vector((math.cos(a), math.sin(a), 0.0))
        d = out * math.cos(math.radians(lean)) + Vector((0, 0, way)) * math.sin(math.radians(lean))
        F.spike(piece, (radius * math.cos(a), radius * oval * math.sin(a), z), d, size * 0.21, size, mat, seg=6)
    im.merge(piece, matrix)


def toothed(im, z, radius, mat, way=1, points=8, low=0.0050, high=0.0125, oval=1.0, flare=0.0, matrix=None, foot=True):
    """A collar cut in teeth about Z: its band at z, the teeth toward +Z (way 1) or -Z; solid through its middle
    (`foot` off: the teeth alone, for two back to back on one band)."""
    crown = IM("crown")
    F.crown_ring(crown, radius, 0.0, low, high, points, 0.0034, mat, flare=flare)
    if foot:
        K.lathe(crown, [(0.0, -0.0030), (radius + 0.0006, -0.0030), (radius + 0.0006, 0.0006), (0.0, 0.0006)], seg=32, mat=mat)
    im.merge(crown, (matrix or Matrix.Identity(4)) @ MOVE(0, 0, z) @ Matrix.Diagonal((1.0, oval, 1.0, 1.0)) @ ROT("X", 0 if way > 0 else 180))


def band(im, z, radius, tall, mat, oval=1.0, out=0.0034, matrix=None):
    """A plain collar about Z at z, solid through its middle."""
    K.lathe(im, [(0.0, -tall / 2), (radius, -tall / 2), (radius + out, -tall / 2 + min(0.0016, tall * 0.25)),
                 (radius + out, tall / 2 - min(0.0016, tall * 0.25)), (radius, tall / 2), (0.0, tall / 2)], seg=32, mat=mat,
            axis_matrix=(matrix or Matrix.Identity(4)) @ MOVE(0, 0, z) @ Matrix.Diagonal((1.0, oval, 1.0, 1.0)))


def fissure_on(P, grounds, lights, pts, half, depth, faces=(-1, 1)):
    """A fissure over faces that are not flat: depth(x, z) -> the face's y at a point of the path."""
    a, b = Vector(pts[0]), Vector(pts[-1])
    inner = [tuple(a + (Vector(pts[1]) - a) * 0.25)] + list(pts[1:-1]) + [tuple(b + (Vector(pts[-2]) - b) * 0.25)]
    for face in faces:
        F.strip_on(grounds, [(x, face * (depth(x, z) + 0.0002), z) for x, z in pts], half * 2.3, 0.0008, P.m("dark"))
        F.strip_on(lights, [(x, face * (depth(x, z) + 0.0009), z) for x, z in inner], half, 0.0009, P.m("rune"))


def gem_on(im, centre, normal, radius, mat, facets=10, height=0.40, table=0.72):
    """A cut stone on a face whose normal lies in the XY plane."""
    angle = math.degrees(math.atan2(normal[1], normal[0]))
    K.gem(im, centre, radius, facets=facets, mat=mat, axis_matrix=ROT("Z", angle) @ ROT("Y", 90), back=False, height=height, table=table)


def round_eye(P, stones, rings, slits, centre, radius, depth, faces=(-1, 1)):
    """The eye on a round body: the stone in a ring of violet metal, its slit pupil upright. depth: the body's y under
    the ring, from the centre."""
    c = Vector(centre)
    slit = [(x, z) for z, x in almond(radius * 1.30, radius * 0.36)]
    for face in faces:
        K.torus(rings, radius * 1.14, 0.0030, P.m("trim"), seg=28, around=8, matrix=MOVE(c.x, c.y + face * depth, c.z) @ ROT("X", 90))
        gem_on(stones, (c.x, c.y + face * (depth - 0.0006), c.z), (0, face, 0), radius, P.m("gem"))
        F.plate_xz(slits, slit, 0.0008, 0.0002, P.m("dark"), at=(c.x, c.z), y=c.y + face * (depth - 0.0006 + radius * 0.40 + 0.0004))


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

def _barbed(span, wide):
    """A langet's outline hanging from z = 0.012 down to -span: a strap with barbs on both sides, drawn to a point."""
    def side(sign, shares):
        pts = []
        for share in shares:
            z = -span * share
            pts += [(sign * wide, z + 0.010), (sign * wide * 2.3, z - 0.005), (sign * wide, z - 0.008)]
        return pts
    return [(-wide, 0.012)] + side(-1, (0.34, 0.66)) + [(-wide, -span + 0.022), (0.0, -span)] + [(wide, -span + 0.022)] + \
        list(reversed(side(1, (0.20, 0.50, 0.80)))) + [(wide, 0.012)]


def haft(P, kind, spec):
    """medium-handle and long-handle (and short-handle under a blunt head): a haft knuckled like a spine, wound in
    dark leather under the hands. Steel ferrules, a ring of thorns over the hand and barbed langets under the head;
    violet metal, the ferrules cut in teeth; thorns of bone, a second ring under the hands; a fissure of light up
    the haft."""
    tier, r, top, butt = P.tier, spec["r"], spec["top"], spec["butt"]
    two, spear = spec.get("two"), spec["family"] == "spear"
    oval = 1.0 if spear else 0.92
    metal, trim = P.m("metal"), P.m("trim")
    fitting = metal if tier < 2 else trim
    high = 0.066
    low = max((spec["hand2"] if two else 0.0) - 0.066, butt + 0.030)
    socket_low = top - spec["socket"]
    room = socket_low - high - 0.02
    langets = spec["family"] != "flail" and room > 0.09
    span = min(0.17 if two or spear else 0.105, room - 0.02) if langets else 0.0
    z0, z1 = high + 0.055, socket_low - span - 0.035                # the free haft between the hand and the langets
    stations = [(butt, r * 0.98), (butt + 0.04, r)]
    count = 0 if z1 - z0 < 0.05 else max(1, min(4, round((z1 - z0) / 0.17)))
    knots = [z0 + (z1 - z0) * (i + 0.5) / count for i in range(count)]
    for z in knots:
        stations += [(z - 0.015, r), (z - 0.004, r * 1.14), (z + 0.004, r * 1.14), (z + 0.015, r)]
    stations.append((top - spec.get("seat", 0.004), r * 0.96))
    F.rod(P.piece("shaft", 30.0), stations, P.m("body"), oval=oval)
    F.grip(P.piece("wrap", 22.0), high - low, r + 0.0017, r * oval + 0.0017, P.m("wrap"), top=high, turns=max(5, round((high - low) / 0.0165)),
           barrel=0.03)
    y = r * oval
    if tier >= 1:
        ferrules = P.piece("ferrules", 30.0)
        for z, way in ((high + 0.004, 1), (low - 0.004, -1)):
            if tier >= 2:
                toothed(ferrules, z - way * 0.002, r + 0.0036, trim, way=way, oval=oval)
            else:
                band(ferrules, z, r + 0.0008, 0.0100, fitting, oval=oval)
        bone = (P.m("metal.edge") if tier < 2 else trim) if tier < 3 else P.m("accent")
        thorns = P.piece("thorns", 35.0)
        thorn_ring(thorns, high + 0.017, r + 0.0010, 4, 0.024 if tier < 3 else 0.030, bone, lean=44.0, start=45.0, oval=oval)
        if tier >= 3:
            thorn_ring(thorns, low - 0.017, r + 0.0010, 4, 0.024, bone, lean=44.0, start=45.0, oval=oval, way=-1)
        if langets:
            im, rivets = P.piece("langets"), P.piece("rivets")
            for face in (-1, 1):
                F.plate_xz(im, _barbed(span, r * 0.36), 0.0030, 0.0010, fitting, at=(0.0, socket_low), y=face * (y + 0.0008))
                for i in range(2 if span < 0.12 else 3):
                    K.bead(rivets, (0.0, face * (y + 0.0026), socket_low - 0.014 - (span - 0.060) * i / 2), 0.0024, metal, seg=8)
    if tier >= 4 and z1 - z0 > 0.05:
        grounds, lights = P.piece("fissure-ground"), P.piece("fissure-light")
        ends = [z0 - 0.02] + knots + [z1 + 0.012]
        for a, b in zip(ends, ends[1:]):
            if b - a < 0.07:
                continue
            pts = crack((0.0, a + 0.022), (0.0, b - 0.022), kinks=max(2, round((b - a) / 0.045)), amp=r * 0.20)
            fissure_on(P, grounds, lights, pts, 0.0016, lambda x, z: math.sqrt(max(r * r - x * x, 0.0)) * oval - 0.0002)


def butt_cap(P, kind, spec):
    """pommel on a hafted weapon: a sleeve over the haft's butt and the talon, as the swords'."""
    tier, r = P.tier, spec["r"]
    k = 1.08 if spec.get("two") else 0.80 if spec.get("small") or spec["family"] == "flail" else 0.92
    oval = 1.0 if spec["family"] == "spear" else 0.92
    fitting = P.m("metal") if tier < 2 else P.m("trim")
    F.rod(P.piece("sleeve", 30.0), [(0.034, r + 0.0014), (0.030, r + 0.0032), (0.004, r + 0.0032), (0.000, r + 0.0014)], fitting, oval=oval)
    _pommel(P, 0.003, k, squeeze=oval * 0.90)


# ------------------------------------------------------------------------------------------------ axe heads

def ragged_blade(im, lower, upper, belly, bite, thick, mats, nu=30, nv=24, ground=0.80, rim=0.55, knots=()):
    """As forge.axe_blade, the cutting edge in teeth: belly(v) how far the edge stands out between the horns, bite(v)
    how far the teeth are cut back into the ground band (metres; the grind line stays whole). `knots`: shares of the
    edge that get a column of their own (the teeth's points and feet)."""
    body, edge = mats
    us = sorted({i / nu for i in range(nu + 1)} | {ground + (1 - ground) * i / 6 for i in range(7)} | {ground - 0.004})
    vs = [0.0]
    for v in sorted({i / nv for i in range(nv + 1)} | {k for k in knots if 0.0 < k < 1.0}):
        if v - vs[-1] > 0.012 or v in knots:
            if v - vs[-1] <= 0.012 and vs[-1] not in knots and len(vs) > 1:
                vs.pop()
            if v - vs[-1] > 1e-6:
                vs.append(v)
    if vs[-1] != 1.0:
        vs.append(1.0)
    nv = len(vs) - 1

    def point(u, v):
        a, b = Vector(lower(u)), Vector(upper(u))
        p = a + (b - a) * v
        return p.x + belly(v) * u * u - bite(v) * max(u - ground, 0.0) / (1 - ground), p.y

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
        for j in (0, nv):
            im.face((front[i][j], back[i][j], back[i + 1][j], front[i + 1][j]), mat)
    for j in range(nv):
        im.face((front[0][j], front[0][j + 1], back[0][j + 1], back[0][j]), body)
    return point, half


def axe_head(P, kind, spec):
    """axe-head: a broad blade with a long hooked beard, its edge bitten ragged, a beak behind the eye and a spike on
    its top. Steel bands, rivets and thorns on the blade's upper edge; a violet jaw clamped on the blade's root, its
    teeth in the cheek, and the eye on the cheek; the jagged star behind the eye and thorns of bone; fissures of light
    from the eye to the edge."""
    tier, k, r, eye_len = P.tier, spec["head"], spec["r"], spec["socket"]
    body, edge, trim = P.m("body"), P.m("edge"), P.m("trim")
    fitting = edge if tier < 2 else trim
    rx, ry = r + 0.0072, r * 0.92 + 0.0062
    oval = ry / rx
    kk = 0.6 + 0.4 * k
    F.rod(P.piece("eye", 30.0), [(-eye_len, rx * 0.90), (-eye_len + 0.006, rx), (0.004, rx), (0.011, rx * 0.84)], body, oval=oval)
    spike = IM("spike")
    K.lathe(spike, [(0.0, 0.0), (rx * 0.80, 0.0), (rx * 0.34, 0.026 * kk), (0.0, 0.062 * kk)], seg=4, mat=body)
    P.piece("top", 30.0).merge(spike, MOVE(0, 0, 0.009) @ Matrix.Diagonal((1.0, oval, 1.0, 1.0)) @ ROT("Z", 45))
    lower = _segments([(0, 0.010, -0.076), (0.36, 0.058, -0.090), (0.72, 0.100, -0.140), (1, 0.118, -0.190)], k)
    upper = _segments([(0, 0.010, -0.012), (0.36, 0.060, 0.002), (0.72, 0.112, 0.036), (1, 0.150, 0.078)], k)
    teeth, deep, peak = 6, 0.0165 * k, 0.40
    depths = (1.0, 0.62, 1.2, 0.74, 1.1, 0.66)                  # no two teeth alike

    def bite(v):
        i = min(int(v * teeth), teeth - 1)
        return deep * depths[i] * (1 - saw(v * teeth - i, peak))
    point, half = ragged_blade(P.piece("blade", 30.0), lower, upper, lambda v: 0.016 * k * 4 * v * (1 - v), bite,
                               Curve1([(0.0, 0.0240 * k), (0.30, 0.0130 * k), (1.0, 0.0080 * k)]), (body, edge), nv=30, ground=0.74,
                               knots=[i / teeth for i in range(1, teeth)] + [(i + peak) / teeth for i in range(teeth)])
    put_thorn(P.piece("beak", 30.0), (-rx * 0.70, -eye_len * 0.46), -97.0, 0.084 * k, 0.016 * k, body, hook=0.26, wide=0.50, flip=True)
    if tier >= 1:
        bands = P.piece("bands", 30.0)
        for z in (-eye_len + 0.010, -0.004):
            band(bands, z, rx - 0.0004, 0.0090, fitting, oval=oval, out=0.0028)
        rivets = P.piece("rivets")
        for v in (0.25, 0.75):
            x, z = point(0.13, v)
            for face in (-1, 1):
                K.bead(rivets, (x, face * (half(0.13, v) + (0.0022 if tier >= 2 else 0.0004)), z), 0.0038 * kk, body if tier < 2 else P.m("metal"), seg=8)
        thorns = P.piece("thorns")
        bone = fitting if tier < 3 else P.m("accent")
        for u in ((0.44, 0.76) if tier < 3 else (0.30, 0.54, 0.78)):
            x, z = point(u, 1.0)
            put_thorn(thorns, (x, z - 0.003 * k), -6.0, 0.032 * k * (1.0 if tier < 3 else 1.12), max(0.0052, half(u, 1.0) * 1.7), bone)
    cx, cz = point(0.56, 0.50)
    size = 0.052 * k
    yc = half(0.56, 0.50)
    if tier >= 2:
        inner = [point(0.04, v) for v in (0.04, 0.50, 0.96)]
        outer, cuts = [], 5
        for i in range(cuts):
            outer += [point(0.19, 0.96 - 0.92 * i / cuts), point(0.31, 0.96 - 0.92 * (i + 0.5) / cuts)]
        outer.append(point(0.19, 0.04))
        K.slab(P.piece("jaw"), inner + outer, 2 * half(0.04, 0.5) + 0.0036, 0.0010, mat=trim)
        eye(P, P.piece("eye-seat"), P.piece("eye-stone"), P.piece("eye-slit"), (cx, cz), size, yc + 0.0002)
    if tier >= 3:
        ground = P.piece("star")
        for face in (-1, 1):
            F.plate_xz(ground, star(size * 0.74), 0.0020, 0.0005, P.m("dark"), at=(cx, cz), y=face * (yc + 0.0002))
    if tier >= 4:
        grounds, lights = P.piece("fissure-ground"), P.piece("fissure-light")
        # From the eye's lids to the blade's horn and to its beard.
        for (u, v), clear in (((0.72, 0.90), 0.38), ((0.72, 0.10), 0.38)):
            end = Vector(point(u, v))
            a = Vector((cx, cz)) + (end - Vector((cx, cz))).normalized() * size * clear
            fissure(P, grounds, lights, crack(tuple(a), tuple(end), kinks=2, amp=0.0030 * k), 0.0016 * kk, max(half(u, v), half(0.56, v)) + 0.0001)


# ------------------------------------------------------------------------------------------------ blunt heads

def blunt_head(P, kind, spec):
    """blunt-head: the mace's spiked ball in a claw, the greathammer's block with teeth on its faces, the greatclub's
    thorned club, the flail's spiked ball on its chain."""
    {"mace": _mace, "hammer": _hammer, "knob": _club, "flail": _flail}[spec["family"]](P, spec)


def _spiked_ball(P, centre, radius, skip):
    """A ball in spikes and what the rarities add: steel spikes; the eye in its front and its back; spikes of bone;
    fissures of light from the eye. `skip`: the spike left out (toward the haft or the chain)."""
    tier = P.tier
    body, edge = P.m("body"), P.m("edge")
    c = Vector(centre)
    F.ball(P.piece("ball", 40.0), tuple(c), radius, body, seg=28, rows=14)
    spikes = P.piece("spikes", 35.0)
    point = body if tier == 0 else edge if tier < 3 else P.m("accent")
    long = radius * (0.84 if tier < 3 else 1.0)
    dirs = [(math.cos(math.radians(45 * i)), 0.0, math.sin(math.radians(45 * i))) for i in range(8)]
    dirs = [d for d in dirs if (Vector(d) - Vector(skip)).length > 0.3]
    dirs += [(sx * 0.56, sy * 0.66, sz * 0.50) for sx in (-1, 1) for sy in (-1, 1) for sz in (-1, 1)]
    for d in dirs:
        n = Vector(d).normalized()
        F.spike(spikes, tuple(c + n * radius * 0.93), tuple(n), radius * 0.21, long, point, seg=6)
    er = radius * 0.36
    depth = math.sqrt(radius ** 2 - (er * 1.14) ** 2)
    if tier >= 2:
        round_eye(P, P.piece("eye-stone"), P.piece("eye-ring", 30.0), P.piece("eye-slit"), c, er, depth)
    if tier >= 4:
        grounds, lights = P.piece("fissure-ground", 30.0), P.piece("fissure-light", 30.0)
        t0 = math.asin(er * 1.30 / radius)
        for face in (-1, 1):
            for phi in (35.0, 155.0, 270.0):
                pts = []
                for i in range(5):
                    t = t0 + (1.22 - t0) * i / 4
                    f = math.radians(phi + (0.0, 15.0, -12.0, 13.0, 0.0)[i])
                    pts.append(Vector((math.sin(t) * math.cos(f), face * math.cos(t), math.sin(t) * math.sin(f))))
                K.tube(grounds, [tuple(c + p * (radius + 0.0002)) for p in pts], 0.0052, seg=6, mat=P.m("dark"), reference=(0, 1, 0), flat=0.30)
                K.tube(lights, [tuple(c + p * (radius + 0.0009)) for p in pts[:-1]] + [tuple(c + (pts[-2] + pts[-1]) * 0.5 * (radius + 0.0009))],
                       0.0023, seg=6, mat=P.m("rune"), reference=(0, 1, 0), flat=0.55)


def _mace(P, spec):
    tier, r = P.tier, spec["r"]
    body, edge, trim = P.m("body"), P.m("edge"), P.m("trim")
    fitting = edge if tier < 2 else trim
    F.rod(P.piece("collar", 30.0), [(-0.050, r + 0.0035), (-0.045, r + 0.0065), (-0.012, r + 0.0065), (0.008, r + 0.0120), (0.020, r + 0.0060)], body)
    cz, radius = 0.060, 0.046
    _spiked_ball(P, (0.0, 0.0, cz), radius, (0, 0, -1))
    if tier >= 1:
        bands = P.piece("bands", 30.0)
        band(bands, -0.0400, r + 0.0061, 0.0085, fitting, out=0.0028)
        if tier < 2:
            band(bands, -0.0150, r + 0.0061, 0.0085, fitting, out=0.0028)
    if tier >= 2:
        # A claw of violet metal holds the ball from below.
        claw = P.piece("claw", 30.0)
        F.crown_ring(claw, 0.0250, 0.006, 0.0060, 0.0400, 6, 0.0036, trim, flare=0.0220)
        K.lathe(claw, [(0.0, 0.0030), (0.0256, 0.0030), (0.0256, 0.0066), (0.0, 0.0066)], seg=32, mat=trim)


def _hammer(P, spec):
    tier, r = P.tier, spec["r"]
    body, edge, trim = P.m("body"), P.m("edge"), P.m("trim")
    fitting = edge if tier < 2 else trim
    cz, hy, hz, long = -0.066, 0.0500, 0.0620, 0.136
    waist = 0.80
    stations = [(-long, hy * 0.90, hz * 0.90, cz), (-long + 0.007, hy, hz, cz), (-long + 0.048, hy, hz, cz),
                (-long + 0.052, hy * waist, hz * waist, cz), (long - 0.052, hy * waist, hz * waist, cz), (long - 0.048, hy, hz, cz),
                (long - 0.007, hy, hz, cz), (long, hy * 0.90, hz * 0.90, cz)]
    F.block_x(P.piece("block", 30.0), stations, body, corner=0.0110, steps=1)
    F.rod(P.piece("collar", 30.0), [(-0.170, r + 0.0040), (-0.165, r + 0.0075), (cz - hz * waist + 0.004, r + 0.0075)], body)
    spike = IM("spike")
    K.lathe(spike, [(0.0, cz + hz * waist - 0.004), ((r + 0.0085) * 1.41, cz + hz * waist - 0.004), ((r + 0.0085) * 1.41, 0.000),
                    ((r + 0.0040) * 1.41, 0.012), (0.0060, 0.050), (0.0, 0.066)], seg=4, mat=body)
    P.piece("top", 30.0).merge(spike, ROT("Z", 45))
    # Teeth on both faces: four-sided points, three by three, the middle one longest.
    teeth = P.piece("teeth", 35.0)
    point = body if tier == 0 else fitting if tier < 3 else P.m("accent")
    for sign in (-1, 1):
        for iy in (-1, 0, 1):
            for iz in (-1, 0, 1):
                F.stud(teeth, (sign * long, iy * hy * 0.58, cz + iz * hz * 0.58), (sign, 0, 0), (0, 0, 1), hy * 0.25,
                       0.042 if (iy, iz) == (0, 0) else 0.030, point)
    y = hy * waist
    px, pz = 0.040, hz * waist - 0.012
    if tier >= 1:
        bands = P.piece("bands", 30.0)
        for sign in (-1, 1):
            xa, xb = sorted((sign * (long - 0.057), sign * (long - 0.045)))
            F.block_x(bands, [(xa, hy + 0.0030, hz + 0.0030, cz), (xb, hy + 0.0030, hz + 0.0030, cz)], fitting, corner=0.0125, steps=1)
        band(bands, -0.160, r + 0.0071, 0.0090, fitting, out=0.0028)
        rivets = P.piece("rivets")
        for sx in (-1, 1):
            for sz in (-1, 1):
                for face in (-1, 1):
                    K.bead(rivets, (sx * (px + 0.018), face * (y + 0.0006), cz + sz * (pz - 0.004)), 0.0046, fitting, seg=8)
    size = 0.066
    if tier >= 2:
        eye(P, P.piece("eye-seat"), P.piece("eye-stone"), P.piece("eye-slit"), (0.0, cz), size, y)
    if tier >= 3:
        K.slab(P.piece("star"), [(x, z + cz) for x, z in star(size * 0.72)], 2 * y + 0.0024, 0.0010, mat=P.m("dark"))
    if tier >= 4:
        grounds, lights = P.piece("fissure-ground"), P.piece("fissure-light")
        for sign in (-1, 1):
            x = sign * (long - 0.0250)
            fissure(P, grounds, lights, crack((x, cz - hz * 0.74), (x + sign * 0.004, cz + hz * 0.74), kinks=3, amp=0.0060), 0.0020, hy)


def _club(P, spec):
    tier, r = P.tier, spec["r"]
    body, edge, trim = P.m("body"), P.m("edge"), P.m("trim")
    fitting = edge if tier < 2 else trim
    sides = [(0.000, 0.0280), (0.090, 0.0360), (0.200, 0.0450), (0.238, 0.0465)]

    def radius_at(z):
        for (za, ra), (zb, rb) in zip(sides, sides[1:]):
            if z <= zb:
                return ra + (rb - ra) * (z - za) / (zb - za)
        return sides[-1][1]
    F.rod(P.piece("collar", 30.0), [(-0.045, r + 0.0040), (-0.040, r + 0.0075), (-0.012, r + 0.0075)], body)
    F.rod(P.piece("head", 25.0), [(-0.016, r + 0.0060), (-0.008, 0.0250)] + sides + [(0.250, 0.0400), (0.256, 0.0200)], body)
    thorns = P.piece("thorns", 35.0)
    point = body if tier == 0 else fitting if tier < 3 else P.m("accent")
    for row, z in enumerate((0.040, 0.094, 0.148, 0.202)):
        thorn_ring(thorns, z, radius_at(z) - 0.0020, 6, (0.026 + 0.003 * row) * (1.0 if tier < 3 else 1.12), point, lean=24.0,
                   start=30.0 * (row % 2))
    F.spike(thorns, (0.0, 0.0, 0.252), (0, 0, 1), 0.0125, 0.046, point, seg=6)
    if tier >= 1:
        bands = P.piece("bands", 30.0)
        if tier >= 2:
            toothed(bands, 0.006, radius_at(0.006) + 0.0030, trim, points=10, low=0.0060, high=0.0170)
            toothed(bands, 0.234, radius_at(0.234) + 0.0030, trim, way=-1, points=12, low=0.0060, high=0.0170)
        else:
            band(bands, 0.010, radius_at(0.010) - 0.0004, 0.0120, fitting, out=0.0030)
            band(bands, 0.228, radius_at(0.228) - 0.0004, 0.0120, fitting, out=0.0030)
        band(bands, -0.034, r + 0.0071, 0.0090, fitting, out=0.0028)
    ez, er = 0.121, 0.0125
    if tier >= 2:
        f = radius_at(ez)
        round_eye(P, P.piece("eye-stone"), P.piece("eye-ring", 30.0), P.piece("eye-slit"), (0.0, 0.0, ez), er,
                  math.sqrt(f * f - (er * 1.14) ** 2) + 0.0008)
    if tier >= 4:
        grounds, lights = P.piece("fissure-ground"), P.piece("fissure-light")

        def depth(x, z):
            f = radius_at(z)
            return math.sqrt(max(f * f - x * x, 0.0)) - 0.0002
        for a, b in ((0.018, ez - er * 1.9), (ez + er * 1.9, 0.226)):
            fissure_on(P, grounds, lights, crack((0.0, a), (0.0, b), kinks=3, amp=0.0050), 0.0018, depth)


def _flail(P, spec):
    import rt
    tier, r = P.tier, spec["r"]
    edge, trim, steel = P.m("edge"), P.m("trim"), P.m("steel")
    fitting = edge if tier < 2 else trim
    # The cap on the haft's top with its staple; the chain is plain iron whatever the ball is made of.
    F.rod(P.piece("cap", 30.0), [(-0.035, r + 0.0030), (-0.031, r + 0.0055), (0.002, r + 0.0055), (0.010, r + 0.0030), (0.013, r * 0.4)],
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
    bx, bz, radius = path[-1][0] + 0.004, path[-1][1] - 0.056, 0.0440
    F.link(chain, (bx - 0.002, 0.0, bz + radius + 0.0080), 0.0280, 0.018, 0.0030, steel)     # long enough to meet the last link
    _spiked_ball(P, (bx, 0.0, bz), radius, (0, 0, 1))
    if tier >= 1:
        bone = (P.m("steel.edge") if tier < 2 else trim) if tier < 3 else P.m("accent")
        thorn_ring(P.piece("thorns", 35.0), -0.010, r + 0.0045, 4, 0.022 if tier < 3 else 0.027, bone, lean=40.0, start=45.0)
        if tier >= 2:
            toothed(P.piece("bands", 30.0), -0.030, r + 0.0060, trim, way=-1)
        else:
            band(P.piece("bands", 30.0), -0.024, r + 0.0051, 0.0075, fitting, out=0.0026)


# ------------------------------------------------------------------------------------------------ spearheads

def spearhead(P, kind, spec):
    """spearhead: a harpoon's leaf, its shoulders barbs and both edges in teeth that catch on the way out, three to
    one side and four to the other; the lance's is longer and wears a flaring collar with a toothed rim. Bands and a
    ring of thorns; a violet rib and the eye upright on the leaf's root; thorns of bone; a fissure of light down the
    socket."""
    tier, r, socket = P.tier, spec["r"], spec["socket"]
    lance = spec.get("lance")
    body, edge, trim = P.m("body"), P.m("edge"), P.m("trim")
    fitting = edge if tier < 2 else trim
    length = 0.40 if lance else 0.31
    broad, at = (0.0350, 0.24) if lance else (0.0420, 0.28)
    s_end, steep = 0.90, 0.09
    barbs = (3, 4) if lance else (2, 3)

    def base(s):
        if s < at:
            return 0.0110 + (broad - 0.0110) * (s / at) ** 2.2
        return broad * (1 - (s - at) / (1 - at)) + 0.0004

    def side(s, count):
        if s <= at or s >= s_end:
            return base(s)
        return base(s) * (1 - 0.50 * (1 - saw((s - at) / (s_end - at) * count + steep, steep)))

    def outline(s):
        return -side(s, barbs[0]), side(s, barbs[1])
    knots = [at]
    for count in barbs:
        for j in range(count):
            knots += [at + (s_end - at) * (j + 1 - steep) / count, at + (s_end - at) * (j + 1) / count]
    rib = body if tier == 0 else edge if tier == 1 else P.m("inlay")
    thick = (0.0180, 0.0080)
    F.leaf(P.piece("leaf", 14.0), length, outline, thick, (body, edge, rib), rib=0.0046, point=0.10, bevel=0.30, root=-0.004,
           dense=tuple((s, s) for s in knots), apart=5e-4)
    F.rod(P.piece("socket", 30.0), [(-socket, r + 0.0030), (-socket + 0.005, r + 0.0052), (-socket * 0.45, r + 0.0046), (-0.012, 0.0125),
                                    (0.016, 0.0105), (0.020, 0.0040)], body)
    if lance:
        z0 = -socket + 0.012
        F.rod(P.piece("collar", 30.0), [(z0, r + 0.0050), (z0 - 0.040, 0.0290), (z0 - 0.096, 0.0600), (z0 - 0.102, 0.0560)], body)
        rim = IM("rim")
        F.crown_ring(rim, 0.0600, 0.0, 0.0040, 0.0220, 10, 0.0040, fitting if tier >= 1 else body, flare=0.0060)
        P.piece("rim", 30.0).merge(rim, MOVE(0, 0, z0 - 0.094) @ ROT("X", 180))
    if tier >= 1:
        bands = P.piece("bands", 30.0)
        if tier >= 2:
            toothed(bands, -socket + 0.006, r + 0.0056, trim, way=1)
        else:
            band(bands, -socket + 0.010, r + 0.0046, 0.0085, fitting, out=0.0026)
        band(bands, -0.014, 0.0122, 0.0070, fitting, out=0.0024)
        bone = fitting if tier < 3 else P.m("accent")
        thorn_ring(P.piece("thorns", 35.0), -socket * 0.42, r + 0.0036, 4 if tier < 3 else 6, 0.022 if tier < 3 else 0.027, bone, lean=46.0,
                   start=45.0 if tier < 3 else 30.0)
    if tier >= 2:
        s = at * 0.80
        eye(P, P.piece("eye-seat"), P.piece("eye-stone"), P.piece("eye-slit"), (0.0, length * s), 0.044, (thick[0] + (thick[1] - thick[0]) * s) / 2 * 0.86,
            turn=90.0)
    if tier >= 4:
        grounds, lights = P.piece("fissure-ground"), P.piece("fissure-light")
        f = r + 0.0048
        pts = crack((0.0, -socket + 0.024), (0.0, -socket * 0.42 - 0.016), kinks=2, amp=f * 0.18)
        fissure_on(P, grounds, lights, pts, 0.0016, lambda x, z: math.sqrt(max(f * f - x * x, 0.0)) - 0.0002)


# ------------------------------------------------------------------------------------------------ the quarterstaff

def staff_shaft(P, kind, spec):
    """staff-shaft as a quarterstaff's main part: a shaft knuckled like a spine. Steel bands in thirds, a ring of
    thorns by each; violet bands cut in teeth; thorns of bone; fissures of light along the shaft."""
    tier, r, top, butt, cap = P.tier, spec["r"], spec["top"], spec["butt"], spec["cap"]
    metal, trim = P.m("metal"), P.m("trim")
    fitting = metal if tier < 2 else trim
    high, low = 0.066 + 0.02, spec["hand2"] - 0.066 - 0.02
    upper, lower = (top - cap + high) / 2, (butt + cap + low) / 2
    knots = [lower - 0.070, upper - 0.270, upper + 0.270]
    stations = [(butt, r)]
    for z in knots:
        stations += [(z - 0.015, r), (z - 0.004, r * 1.14), (z + 0.004, r * 1.14), (z + 0.015, r)]
    stations.append((top, r))
    F.rod(P.piece("shaft", 30.0), stations, P.m("body"))
    if tier >= 1:
        bands, thorns = P.piece("bands", 30.0), P.piece("thorns", 35.0)
        bone = (P.m("metal.edge") if tier < 2 else trim) if tier < 3 else P.m("accent")
        for z, way in ((upper, 1), (lower, -1)):
            if tier >= 2:
                toothed(bands, z + way * 0.003, r + 0.0034, trim, way=way, foot=False)
                toothed(bands, z - way * 0.003, r + 0.0034, trim, way=-way, foot=False)
                K.lathe(bands, [(0.0, -0.0036), (r + 0.0040, -0.0036), (r + 0.0040, 0.0036), (0.0, 0.0036)], seg=32, mat=trim,
                        axis_matrix=MOVE(0, 0, z))
            else:
                band(bands, z, r + 0.0004, 0.0110, fitting, out=0.0030)
            thorn_ring(thorns, z + way * 0.022, r + 0.0008, 4, 0.024 if tier < 3 else 0.030, bone, lean=44.0, start=45.0, way=way)
            if tier >= 3:
                thorn_ring(thorns, z - way * 0.022, r + 0.0008, 4, 0.022, bone, lean=44.0, start=0.0, way=-way)
    if tier >= 4:
        grounds, lights = P.piece("fissure-ground"), P.piece("fissure-light")
        for a, b in ((upper + 0.060, upper + 0.230), (upper - 0.230, upper - 0.060), (high + 0.030, upper - 0.300)):
            pts = crack((0.0, a), (0.0, b), kinks=max(2, round((b - a) / 0.045)), amp=r * 0.20)
            fissure_on(P, grounds, lights, pts, 0.0016, lambda x, z: math.sqrt(max(r * r - x * x, 0.0)) - 0.0002)


def staff_caps(P, kind, spec):
    """reinforcement on a quarterstaff: dark leather wound under the hands and a talon on each end. Steel ferrules and
    thorns under each talon; violet caps cut in teeth and the eye upright in each; thorns of bone; a band of light
    under each talon."""
    tier, r, top, butt, cap = P.tier, spec["r"], spec["top"], spec["butt"], spec["cap"]
    metal, edge, trim = P.m("metal"), P.m("metal.edge"), P.m("trim")
    fitting = metal if tier < 2 else trim
    high, low = 0.066, spec["hand2"] - 0.066
    F.grip(P.piece("wrap", 22.0), high - low, r + 0.0018, r + 0.0018, P.m("wrap"), top=high, turns=round((high - low) / 0.0165), barrel=0.02)
    if tier >= 1:
        ferrules = P.piece("ferrules", 30.0)
        for z, way in ((high + 0.004, 1), (low - 0.004, -1)):
            if tier >= 2:
                toothed(ferrules, z - way * 0.002, r + 0.0036, trim, way=way)
            else:
                band(ferrules, z, r + 0.0008, 0.0100, fitting)
    f = r + 0.0040
    for name, end, way in (("top", top, 1), ("foot", butt, -1)):
        lay = MOVE(0, 0, end) @ ROT("X", 0 if way < 0 else 180)          # built as the foot's, turned over for the top
        sleeve, talon = IM("sleeve"), IM("talon")
        F.rod(sleeve, [(cap, r + 0.0018), (cap - 0.005, f), (0.004, f), (0.000, r + 0.0018)], metal if tier < 2 else trim)
        k = 0.95
        shoulder = 0.0215 * (0.5 + 0.5 * k)
        K.lathe(talon, [(0.0, 0.0), (shoulder * 0.72, 0.0), (shoulder, -0.0040), (shoulder * 1.04, -0.0130 * k), (shoulder * 0.46, -0.0300 * k),
                        (shoulder * 0.20, -0.0460 * k), (0.0, -0.0620 * k)], seg=4, mat=metal)
        P.piece(f"cap-{name}", 30.0).merge(sleeve, lay)
        P.piece(f"talon-{name}", 30.0).merge(talon, lay @ MOVE(0, 0, 0.003) @ ROT("Z", 45))
        if tier >= 1:
            bone = (edge if tier < 2 else trim) if tier < 3 else P.m("accent")
            thorn_ring(P.piece(f"thorns-{name}", 35.0), 0.012, f, 4 if tier < 3 else 6, 0.022 if tier < 3 else 0.027, bone, lean=48.0,
                       start=45.0 if tier < 3 else 30.0, way=-1, matrix=lay)
        if tier >= 2:
            toothed(P.piece(f"crown-{name}", 30.0), cap - 0.002, f + 0.0006, trim, way=1, matrix=lay)
            z = end - way * (cap * 0.52)
            eye(P, P.piece(f"seat-{name}"), P.piece(f"stone-{name}"), P.piece(f"slit-{name}"), (0.0, z), 0.036, f - 0.0016, turn=90.0)
        if tier >= 4:
            ring = IM("ring")
            K.lathe(ring, [(0.0, 0.0200), (f + 0.0012, 0.0200), (f + 0.0020, 0.0215), (f + 0.0020, 0.0245), (f + 0.0012, 0.0260), (0.0, 0.0260)],
                    seg=32, mat=P.m("rune"))
            P.piece(f"light-{name}", 30.0).merge(ring, lay)


# ------------------------------------------------------------------------------------------------ on a bow, on a crossbow

def bow_grip(P, kind, spec):
    """reinforcement on a bow: dark leather wound under the hand between two collars. Steel collars, a thorn on the
    bow's back by each; violet collars cut in teeth and the eye upright on each side; thorns of bone, two by each
    collar; fissures of light above and below the eye."""
    tier, g = P.tier, spec["grip"]
    metal, trim = P.m("metal"), P.m("trim")
    fitting = metal if tier < 2 else trim
    rx, ry = spec["deep"][0] + 0.0038, spec["wide"][0] * 0.86 + 0.0038      # clear of the stave all round
    x0 = spec["grip_x"] + 0.004
    lay = MOVE(x0, 0, 0)
    wrap = IM("wrap")
    F.grip(wrap, 2 * g, rx, ry, P.m("wrap"), top=g, turns=round(2 * g / 0.0165), barrel=0.05)
    P.piece("wrap", 22.0).merge(wrap, lay)
    collars = P.piece("collars", 30.0)
    oval = (ry + 0.0030) / (rx + 0.0030)
    for way in (-1, 1):
        if tier >= 2:
            toothed(collars, way * (g - 0.0010), rx + 0.0030, trim, way=way, oval=oval, matrix=lay)
        else:
            band(collars, way * (g + 0.0010), rx + 0.0002, 0.0100, fitting, oval=(ry + 0.0002) / (rx + 0.0002), out=0.0030, matrix=lay)
    if tier >= 1:
        thorns = P.piece("thorns")
        bone = (P.m("metal.edge") if tier < 2 else trim) if tier < 3 else P.m("accent")
        for way in (-1, 1):
            put_thorn(thorns, (x0 + rx * 0.86, way * (g + 0.004)), 90.0 - way * 42.0, 0.026 if tier < 3 else 0.031, 0.0070, bone, flip=way < 0)
            if tier >= 3:
                put_thorn(thorns, (x0 + rx * 0.86, way * (g - 0.016)), 90.0 - way * 20.0, 0.020, 0.0060, bone, flip=way < 0)
    if tier >= 2:
        eye(P, P.piece("eye-seat"), P.piece("eye-stone"), P.piece("eye-slit"), (x0, 0.0), 0.040, ry * 1.06 - 0.0014, turn=90.0)
    if tier >= 4:
        grounds, lights = P.piece("fissure-ground"), P.piece("fissure-light")
        for way in (-1, 1):
            pts = crack((x0, way * 0.0260), (x0, way * (g - 0.0130)), kinks=2, amp=rx * 0.20)
            fissure(P, grounds, lights, pts, 0.0015, ry * 1.02)


def mechanism(P, kind, spec):
    """mechanism: a steel prod with thorns on its front in a riveted housing, the lock (a nut between two plates cut
    in teeth, a claw for a trigger) and a pointed stirrup. Rims and steel thorns; violet lock plates with the eye;
    the jagged star behind the eye and thorns of bone; fissures of light on the housing."""
    import rt_xbow as X
    tier = P.tier
    body, edge, trim = P.m("body"), P.m("edge"), P.m("trim")
    fitting = edge if tier < 2 else trim
    pz, nx = X.prod_height(spec), spec["nut_x"]
    path = X.prod_path(spec)
    n = len(path)
    radii = [0.0040 + 0.0034 * (1 - abs(-1 + 2 * i / (n - 1)) ** 1.5) for i in range(n)]
    K.tube(P.piece("prod", 30.0), [(x, y, pz) for x, y in path], radii, seg=4, mat=body, reference=(0, 0, 1), flat=1.9)
    ends = P.piece("tips", 30.0)
    for i0, i1 in ((0, 1), (n - 1, n - 2)):
        a, b = Vector((path[i0][0], path[i0][1], pz)), Vector((path[i1][0], path[i1][1], pz))
        out = (a - b).normalized()
        K.tube(ends, [a - out * 0.018, a - out * 0.002, a + out * 0.008, a + out * 0.011], [0.0056, 0.0056, 0.0056, 0.0036], seg=4,
               mat=fitting, reference=(0, 0, 1), flat=1.8)
    # Thorns on the prod's front, lying in its plane and hooked outward.
    thorns = P.piece("thorns")
    bone = (body if tier == 0 else fitting) if tier < 3 else P.m("accent")
    for share in ((0.22, 0.36) if tier < 3 else (0.16, 0.27, 0.38)):
        for side in (0, 1):
            i = round((n - 1) * (share if side == 0 else 1 - share))
            x, y = path[i]
            outward = 1 if y > 0 else -1
            outline = thorn(0.030, hook=0.30)
            if outward < 0:
                outline = [(-px, pz_) for px, pz_ in outline]
            F.plate_xz(thorns, outline, 0.0060, 0.0010, bone, matrix=MOVE(x + 0.002, y, pz) @ ROT("Z", 90.0 + outward * 14.0) @ ROT("X", 90))
    hw, hh, hc = X.stock_at(spec, 0.380)
    F.block_x(P.piece("housing", 30.0), [(0.3480, hw + 0.0010, hh + 0.0010, hc), (0.3510, hw + 0.0034, hh + 0.0034, hc),
                                         (0.4090, hw + 0.0034, hh + 0.0034, hc), (0.4120, hw + 0.0010, hh + 0.0010, hc)], body, corner=0.0040, steps=1)
    loop = [(0.406, 0.0300, hc), (0.466, 0.0300, hc), (0.504, 0.0, hc), (0.466, -0.0300, hc), (0.406, -0.0300, hc)]
    K.tube(P.piece("stirrup", 30.0), loop, 0.0048, seg=8, mat=body, reference=(0, 0, 1), flat=0.9)
    w, h, cz = X.stock_at(spec, nx)
    top = cz + h
    lock = P.piece("lock")
    plate = [(-0.044, top - 0.004), (-0.030, top - 0.031), (-0.013, top - 0.021), (0.0, top - 0.036), (0.013, top - 0.021), (0.030, top - 0.031),
             (0.044, top - 0.004), (0.036, top - 0.001), (-0.036, top - 0.001)]
    for face in (-1, 1):
        F.plate_xz(lock, plate, 0.0030, 0.0009, body if tier < 2 else trim, at=(nx, 0.0), y=face * (w + 0.0010))
    K.lathe(P.piece("nut", 30.0), [(0.0, -0.0150), (0.0092, -0.0150), (0.0106, -0.0132), (0.0106, 0.0132), (0.0092, 0.0150), (0.0, 0.0150)],
            seg=8, mat=edge, axis_matrix=MOVE(nx, 0, top - 0.0015) @ ROT("X", 90))
    K.slab(P.piece("trigger", 30.0), mitred([(0.0500, 0.0370), (0.0560, 0.0130), (0.0700, -0.0040), (0.0660, -0.0180)], 0.0034), 0.0070, 0.0012,
           mat=edge)
    rivets = P.piece("rivets")
    for face in (-1, 1):
        for x, zz in ((0.362, hc + 0.009), (0.398, hc + 0.009), (0.362, hc - 0.009), (0.398, hc - 0.009)):
            K.bead(rivets, (x, face * (hw + 0.0034), zz), 0.0034, body if tier == 0 else fitting, seg=8)
        for dx in (-0.034, 0.034) if tier < 2 else ():
            K.bead(rivets, (nx + dx, face * (w + 0.0026), top - 0.0080), 0.0026, edge, seg=8)
    if tier >= 1:
        rims = P.piece("rims", 30.0)
        for x in (0.3525, 0.4075):
            F.block_x(rims, [(x - 0.0026, hw + 0.0034, hh + 0.0034, hc), (x - 0.0014, hw + 0.0052, hh + 0.0052, hc),
                             (x + 0.0014, hw + 0.0052, hh + 0.0052, hc), (x + 0.0026, hw + 0.0034, hh + 0.0034, hc)], fitting, corner=0.0048, steps=1)
    if tier >= 2:
        eye(P, P.piece("eye-seat"), P.piece("eye-stone"), P.piece("eye-slit"), (nx, top - 0.0135), 0.0300, w + 0.0024)
    if tier >= 3:
        ground = P.piece("star")
        for face in (-1, 1):
            F.plate_xz(ground, star(0.0300 * 0.72), 0.0016, 0.0004, P.m("dark"), at=(nx, top - 0.0135), y=face * (w + 0.0028))
    if tier >= 4:
        grounds, lights = P.piece("fissure-ground"), P.piece("fissure-light")
        fissure(P, grounds, lights, crack((0.3580, hc - 0.0070), (0.4020, hc + 0.0070), kinks=2, amp=0.0032), 0.0014, hw + 0.0034)
