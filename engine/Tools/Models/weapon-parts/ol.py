# GM3 step 9: Outlaw parts (all five roles: heads, handles, guards, bodies and strings; no stone). "Lashed together.
# Barely holding." Q37 (2026-12-11, "Scrap, lashed"): uneven scrap steel with notches and hammer marks, jagged edges,
# rope lashings and nails, rag-wrapped grips; crude but readable and menacing. The old game's shapes kept: a jagged
# blade with its point off the middle, a tilted bar of a guard with an X of cord over it, a rag-wrapped grip, a crude
# head lashed on with an X of cord, a lump of a mace with nails, an uneven bent stave.
# The ladder (O3, Q38 "Nails, trophies, finery, charm"): common the scrap shapes, rope and rag; uncommon more nails and
# more lashings; rare trophies (fangs and a feather on a cord); epic stolen finery (a noble's gold ring, a silk ribbon
# tied to the trophies); legendary a looted charm that glows.
import math

from mathutils import Matrix, Vector

import itemkit as K
from itemkit import IM, MOVE, ROT, smoothstep
import forge as F
from hf import wave
from hm import lozenge

MAKER = "outlaw"


# ------------------------------------------------------------------------------------------------ what the parts share

def toward(v):
    """The turn taking +Z to v."""
    return Vector((0, 0, 1)).rotation_difference(Vector(v).normalized()).to_matrix().to_4x4()


def nail(im, at, normal, mat, r=0.0026):
    """A nail's flat round head at `at`, facing along `normal`."""
    K.lathe(im, [(0.0, 0.0011), (r * 0.55, 0.0010), (r, 0.0004), (r, -0.0008), (0.0, -0.0008)], seg=10, mat=mat,
            axis_matrix=MOVE(*at) @ toward(normal))


def ring(im, centre, axis, ra, rb, tube, mat, tilt=0.0, seg=28):
    """A turn of rope round an axis: ra its radius one way, rb the other (across), tilted by `tilt` degrees."""
    K.torus(im, ra, tube, mat, seg=seg, around=8, matrix=MOVE(*centre) @ toward(axis) @ ROT("X", tilt) @ Matrix.Diagonal((1.0, rb / ra, 1.0, 1.0)))


def lashing(im, z0, z1, rx, ry, mat, turns=4, tube=0.0017, x=0.0):
    """Turns of rope round a rod along Z between z0 and z1, each a little askew."""
    for i in range(turns):
        z = z0 + (z1 - z0) * (i + 0.5) / turns
        ring(im, (x, 0.0, z), (0, 0, 1), rx + tube * 0.8, ry + tube * 0.8, tube, mat, tilt=5.0 * (1 if i % 2 else -1))


def x_lash(im, cx, cz, hx, hy, z0, z1, mat, tube=0.0016):
    """An X of cord round a box (half widths hx along X and hy along Y, from z0 to z1 at cx): two loops, each crossing
    the front and the back on a slant, so the front shows an X."""
    hx, hy = hx + tube, hy + tube
    for way in (-1, 1):
        a, b = way * hx, -way * hx
        loop = [(cx + a, -hy, z0), (cx + b, -hy, z1), (cx + b * 1.04, 0.0, z1 + tube * 0.5), (cx + b, hy, z1), (cx + a, hy, z0),
                (cx + a * 1.04, 0.0, z0 - tube * 0.5), (cx + a, -hy, z0)]
        pts = K.curve_points(loop, 36)
        K.tube(im, pts, tube, seg=8, mat=mat)


def rag(im, z0, z1, rx, ry, mat, wide=0.0120, step=0.0088):
    """A grip wound in rag: strips laid round it, overlapping, each a little askew."""
    count = max(2, round((z1 - z0 - wide) / step) + 1)
    for i in range(count):
        z = z0 + wide / 2 + (z1 - z0 - wide) * i / max(count - 1, 1)
        one = IM("strip")
        rr = rx + 0.0016 + 0.0004 * ((i * 7) % 3)
        F.rod(one, [(-wide / 2, rr * 0.96), (-wide * 0.30, rr), (wide * 0.30, rr), (wide / 2, rr * 0.96)], mat, seg=24, oval=(ry + 0.0016) / (rx + 0.0016))
        im.merge(one, MOVE(0, 0, z) @ ROT("Y", 7.0 if i % 2 else -6.0) @ ROT("X", 3.0 if i % 3 else -3.0))


def rag_tail(im, at, y, mat, k=1.0, lean=1.0):
    """A loose end of rag hanging from a grip, its end torn."""
    x0, z0 = at
    pts = [(0.0, 0.0), (0.0090, 0.0), (0.0140, -0.020), (0.0150, -0.034), (0.0110, -0.031), (0.0080, -0.038), (0.0050, -0.031),
           (0.0010, -0.036), (0.0020, -0.018)]
    F.plate_xz(im, [(x0 + lean * x * k, z0 + z * k) for x, z in pts], 0.0012, 0.0004, mat, y=y)


def scratches(im, places, mat):
    """Short dark hammer marks and scratches: [(points)] laid on a face."""
    for pts in places:
        F.strip_on(im, pts, 0.0007, 0.0004, mat)


def dangle(P, top, k=1.0, y=0.0, lean=0.3):
    """From rare: trophies on a cord hanging from `top` (x, z) on the plane y: two fangs and a feather; from epic a silk
    ribbon tied in with them; at legendary a looted charm hanging below them, aglow."""
    tier = P.tier
    if tier < 2:
        return
    x0, z0 = top
    length = 0.034 * k
    end = Vector((x0 + lean * length, y, z0 - length))
    cord = K.curve_points([(x0, y, z0), (x0 + lean * length * 0.35 + 0.002 * k, y, z0 - length * 0.5), tuple(end)], 12)
    cords = P.piece("cord", 30.0)
    K.tube(cords, cord, 0.0010 * k, seg=6, mat=P.m("wrap"))
    K.bead(cords, (x0, y, z0), 0.0024 * k, P.m("wrap"), seg=10)
    K.bead(cords, tuple(end), 0.0022 * k, P.m("wrap"), seg=10)
    fangs = P.piece("fangs", 30.0)
    for side in (-1, 1):
        a = end + Vector((side * 0.0012 * k, 0, -0.0008 * k))
        curve = [a, a + Vector((side * 0.0040, 0, -0.0090)) * k, a + Vector((side * 0.0030, 0, -0.0170)) * k, a + Vector((-side * 0.0004, 0, -0.0220)) * k]
        pts = K.curve_points([tuple(p) for p in curve], 10)
        K.tube(fangs, pts, [0.0028 * k * (1 - 0.82 * (i / 9) ** 1.2) for i in range(10)], seg=10, mat=P.m("bone"))
    feather = [(0.0, 0.0), (0.0030, -0.0040), (0.0052, -0.014), (0.0060, -0.024), (0.0046, -0.034), (0.0058, -0.036), (0.0020, -0.042),
               (0.0, -0.048), (-0.0024, -0.041), (-0.0050, -0.032), (-0.0040, -0.030), (-0.0056, -0.020), (-0.0046, -0.010), (-0.0026, -0.0036)]
    turn = math.radians(-14.0 * (1 if lean >= 0 else -1))
    c, s = math.cos(turn), math.sin(turn)
    fx, fz = end.x - 0.0010 * k, end.z - 0.0010 * k
    out = [(fx + (x * c - z * s) * k, fz + (x * s + z * c) * k) for x, z in feather]
    F.plate_xz(P.piece("feather", 30.0), out, 0.0010, 0.0003, P.m("feather"), y=y + 0.0016 * k)
    quill = [(fx + (0.0 * c - z * s) * k, y + 0.0016 * k - 0.0007, fz + (0.0 * s + z * c) * k) for z in (0.004, -0.010, -0.024, -0.036)]
    K.tube(P.piece("quill", 30.0), K.curve_points(quill, 8), [0.0007 * k * (1 - 0.6 * i / 7) for i in range(8)], seg=6, mat=P.m("bone"))
    if tier >= 3:
        silk = P.piece("silk", 30.0)
        for side, reach in ((-1, 0.050), (1, 0.040)):
            line = [(x0 + side * (0.004 + 0.010 * (q ** 0.8)) * k + 0.0016 * k * math.sin(q * 7.0), z0 - reach * q * k) for q in [i / 10 for i in range(11)]]
            wide = [0.0026 * k * (1 - 0.25 * i / 10) for i in range(11)]
            left = [(x - w, z) for (x, z), w in zip(line, wide)]
            right = [(x + w, z) for (x, z), w in zip(line, wide)]
            F.plate_xz(silk, left + [(line[-1][0], line[-1][1] - 0.0026 * k)] + list(reversed(right)), 0.0008, 0.0002, P.m("silk"),
                       y=y - 0.0018 * k)
    if tier >= 4:
        cz = end.z - 0.0280 * k
        hang = K.curve_points([tuple(end), (end.x, y, cz + 0.0110 * k)], 6)
        K.tube(P.piece("charm-cord", 30.0), hang, 0.0008 * k, seg=6, mat=P.m("wrap"))
        r = 0.0090 * k
        lay = MOVE(end.x, y, cz) @ ROT("X", 90)
        K.lathe(P.piece("charm", 30.0), [(0.0, -0.0016 * k), (r, -0.0016 * k), (r, 0.0016 * k), (0.0, 0.0016 * k)], seg=24, mat=P.m("dark"), axis_matrix=lay)
        K.torus(P.piece("charm-rim", 30.0), r, 0.0012 * k, P.m("finery"), seg=28, around=8, matrix=lay)
        K.torus(P.piece("charm-loop", 30.0), 0.0022 * k, 0.0007 * k, P.m("finery"), seg=14, around=6,
                matrix=MOVE(end.x, y, cz + r + 0.0016 * k) @ ROT("Y", 90))
        # Where the light's back face would lie closer than PROUD to the feather's, it stands PROUD out of it (GM3 step 18).
        thick, feather_back = 0.0040 * k, 0.0016 * k + 0.0010 / 2
        if -F.PROUD < thick / 2 - feather_back < F.PROUD - 1e-7:
            thick = 2 * (feather_back + F.PROUD)
        F.plate_xz(P.piece("charm-light", 30.0), [(end.x + x, cz + z) for x, z in lozenge(r * 0.62, r * 1.10)], thick, 0.0006, P.m("rune"), y=y)


def gold_ring(P, z, rx, ry, x=0.0):
    """Epic: a noble's gold signet ring slipped onto a grip or a haft."""
    if P.tier < 3:
        return
    im = P.piece("gold-ring", 30.0)
    ring(im, (x, 0.0, z), (0, 0, 1), rx + 0.0022, ry + 0.0022, 0.0020, P.m("finery"), tilt=4.0)
    K.lathe(im, [(0.0, 0.0018), (0.0034, 0.0016), (0.0040, 0.0), (0.0034, -0.0016), (0.0, -0.0018)], seg=16, mat=P.m("finery"),
            axis_matrix=MOVE(x, -(ry + 0.0040), z) @ ROT("X", 90))


# ------------------------------------------------------------------------------------------------ blades

OL_BLADES = {   # width (of the type's), the point's share, how far the point leans off the middle, the nicks [(s, side, depth, width)]
    "longsword": dict(wide=1.12, point=0.17, skew=0.32, nicks=[(0.30, 1, 0.0045, 0.016), (0.52, -1, 0.0035, 0.014), (0.69, 1, 0.0030, 0.012)]),
    "dagger": dict(wide=1.10, point=0.26, skew=0.30, nicks=[(0.46, 1, 0.0030, 0.010)]),
    "greatsword": dict(wide=1.10, point=0.15, skew=0.30, nicks=[(0.24, 1, 0.0055, 0.020), (0.45, -1, 0.0045, 0.018), (0.62, 1, 0.0040, 0.016),
                                                                (0.74, -1, 0.0030, 0.012)]),
    "zweihander": dict(wide=1.10, point=0.15, skew=0.30, nicks=[(0.28, -1, 0.0050, 0.020), (0.49, 1, 0.0045, 0.018), (0.66, -1, 0.0035, 0.014)]),
    "rapier": dict(wide=1.18, point=0.22, skew=0.22, nicks=[(0.42, 1, 0.0018, 0.008)]),
}


def blade_lines(kind, spec):
    """(outline(s), face_y(s, x), point, thick): the scrap blade's edges, uneven and nicked, its point off the middle (one
    side a straight clip, the other curved), and the front face's depth."""
    b = OL_BLADES[kind]
    length = spec["blade"]
    h0, h1 = spec["half"][0] * b["wide"], spec["half"][1] * b["wide"]
    point, skew = b["point"], b["skew"] * h1
    thick = (spec["thick"][0] * 1.15, spec["thick"][1] * 1.15)

    def nick(s, side):
        out = 0.0
        for sn, sd, depth, width in b["nicks"]:
            if sd == side:
                out += depth * max(0.0, 1 - abs(s - sn) / (width / length))
        return out

    def outline(s):
        v = min(s / (1 - point), 1.0)
        h = h0 + (h1 - h0) * v
        hl = h * (1 + 0.05 * wave(s, 2.2, seed=1.3)) - nick(s, -1)
        hr = h * (1 + 0.05 * wave(s, 2.6, seed=4.1)) - nick(s, 1)
        if s <= 1 - point:
            return -hl, hr
        u = (s - (1 - point)) / point
        gl = 1 - max(1 - u ** 1.8, 0.0) ** 0.6           # the long side curves in
        gr = u ** 1.1                                     # the short side a straight clip
        return -hl + (hl + skew) * gl, hr - (hr - skew) * gr

    def face_y(s, x):
        xl, xr = outline(s)
        h, cx = (xr - xl) / 2, (xr + xl) / 2
        t = (thick[0] + (thick[1] - thick[0]) * s) * (1 - 0.75 * smoothstep(1 - point, 1.0, s))
        bv = min(0.0058 * max(1.0, h / 0.0325) ** 0.7, h * 0.42)
        tb = t * 0.5 * 0.42
        q = min(abs(x - cx) / max(h - bv, 1e-6), 1.0)
        return t / 2 - (t / 2 - tb) * q
    return outline, face_y, point, thick


def blade(P, kind, spec):
    """long-blade, short-blade, heavy-blade, thin-blade: a blade of scrap steel, its edges uneven and nicked, its point
    off the middle, hammer marks on its flats, a scrap collar riveted round its root. More rivets; (the trophies, the
    finery and the charm hang from the guard)."""
    tier = P.tier
    length = spec["blade"]
    outline, face_y, point, thick = blade_lines(kind, spec)
    b = OL_BLADES[kind]
    start = 0.02
    dense = [(max(sn - 1.4 * w / length, 0.0), min(sn + 1.4 * w / length, 1.0)) for sn, _, _, w in b["nicks"]] + [(1 - point - 0.02, 1.0)]
    F.blade(P.piece("blade", 14.0), length, None, thick, (P.m("body"), P.m("edge"), P.m("body")), fuller=(0.0, 0.0, start), outline=outline,
            point=point, start=start, dense=tuple(dense))
    marks = []
    for s, dx, ang, size in ((0.36, -0.35, 40.0, 0.012), (0.40, -0.18, -30.0, 0.007), (0.64, 0.28, 55.0, 0.010), (0.80, -0.10, -50.0, 0.006)):
        xl, xr = outline(s)
        cx, h = (xl + xr) / 2, (xr - xl) / 2
        if h < 0.006:
            continue
        x, z = cx + dx * h, s * length
        a = math.radians(ang)
        for f in (-1, 1):
            pts = []
            for i in range(5):
                q = -0.5 + i / 4
                px, pz = x + math.sin(a) * size * q, z + math.cos(a) * size * q
                pts.append((px, f * (face_y(pz / length, px) + 0.0002), pz))
            marks.append(pts)
    scratches(P.piece("marks", 30.0), marks, P.m("deep"))
    h = outline(0.0)[1] + 0.0030
    zc = 0.020 if length > 0.3 else 0.014
    collar = [(-h - 0.0010, -0.0040), (h, -0.0040), (h + 0.0006, zc * 0.80), (h * 0.30, zc * 1.05), (-h * 0.50, zc * 0.96), (-h - 0.0012, zc * 1.12)]
    K.slab(P.piece("collar", 30.0), collar, thick[0] + 0.0052, 0.0012, mat=P.m("trim"))
    rivets = P.piece("rivets", 30.0)
    places = [(-h * 0.55, zc * 0.45)] + ([(h * 0.50, zc * 0.40)] if tier >= 1 else [])
    for x, z in places:
        for f in (-1, 1):
            nail(rivets, (x, f * ((thick[0] + 0.0052) / 2 + 0.0002), z), (0, f, 0), P.m("trim"), r=0.0024)


# ------------------------------------------------------------------------------------------------ crossguards

OL_GUARDS = {"longsword": 0.0090, "dagger": 0.0075, "greatsword": 0.0105, "zweihander": 0.0105, "rapier": 0.0070}   # the bar's half height


def crossguard(P, kind, spec):
    """A tilted bar of scrap iron, its ends cut askew, an X of cord over the blade's root. Nails through its ends and turns
    of cord round its arms; the trophies hang from its end (the finery tied in, then the charm)."""
    tier = P.tier
    bar = OL_GUARDS[kind]
    gz, S = spec["gz"], spec["span"] * 0.90
    depth = 0.0150 if kind != "dagger" else 0.0120
    tilt = math.radians(-3.0)
    raw = [(-S, gz - bar + 0.0020), (-S * 0.40, gz - bar - 0.0006), (S * 0.30, gz - bar + 0.0004), (S + 0.0030, gz - bar - 0.0030),
           (S - 0.0010, gz + bar + 0.0010), (S * 0.20, gz + bar), (-S * 0.50, gz + bar + 0.0006), (-S - 0.0040, gz + bar - 0.0006)]
    c, s = math.cos(tilt), math.sin(tilt)
    out = [(x * c - (z - gz) * s, gz + x * s + (z - gz) * c) for x, z in raw]
    K.slab(P.piece("bar", 24.0), out, depth, 0.0022, mat=P.m("metal"))
    hx = spec["half"][0] * OL_BLADES[kind]["wide"] + 0.0040
    x_lash(P.piece("lash", 30.0), 0.0, gz, hx, depth / 2, gz - bar - 0.0030, gz + bar + 0.0050, P.m("wrap"), tube=0.0016 if kind != "dagger" else 0.0013)
    if kind == "rapier":
        foot = spec["grip_top"] - spec["grip"] - 0.004
        anchors = [(S * 0.70, 0.0, gz - bar), (0.050, 0.0, gz - 0.026), (0.054, 0.0, foot + 0.050), (0.028, 0.0, foot + 0.004)]
        pts = K.curve_points(anchors, 20)
        pts = [(x + 0.0012 * math.sin(i * 1.7), y, z) for i, (x, y, z) in enumerate(pts)]
        K.tube(P.piece("bow", 30.0), pts, 0.0034, seg=8, mat=P.m("metal"))
    if tier >= 1:
        nails = P.piece("nails", 30.0)
        for sign in (-1, 1):
            x = sign * S * 0.80
            z = gz + x * s
            for f in (-1, 1):
                nail(nails, (x, f * (depth / 2 + 0.0002), z), (0, f, 0), P.m("trim"), r=0.0026)
        turns = P.piece("turns", 30.0)
        for sign in (-1, 1):
            x = sign * S * 0.52
            z = gz + x * s
            for i in range(3):
                ring(turns, (x + sign * 0.0034 * (i - 1), 0.0, z), (1, 0, 0), bar + 0.0016, depth / 2 + 0.0016, 0.0015, P.m("wrap"),
                     tilt=6.0 * (1 if i % 2 else -1))
    x = S * 0.86
    dangle(P, (x, gz + x * s - bar - 0.0010), k={"dagger": 1.0, "rapier": 1.15}.get(kind, 1.35), y=-(depth / 2 + 0.0030), lean=0.25)


# ------------------------------------------------------------------------------------------------ sword handles

def _nut(P, name, pz, rn, hn, k=1.0):
    """The pommel: a big iron nut screwed onto the tang, the tang's end hammered over below it."""
    im = P.piece(name, 24.0)
    F.rod(im, [(pz + 0.0005, rn * 0.86), (pz - 0.0020, rn), (pz - hn + 0.0020, rn), (pz - hn, rn * 0.86)], P.m("trim"), seg=6)
    end = pz - hn
    F.rod(P.piece(name + "-end", 30.0), [(end + 0.0010, 0.0052 * k), (end - 0.0020 * k, 0.0046 * k), (end - 0.0040 * k, 0.0030 * k),
                                         (end - 0.0048 * k, 0.0010)], P.m("metal"), seg=16)


def sword_handle(P, kind, spec):
    """short-handle and medium-handle on a blade: a grip wound in rag, cord round both its ends, a loose end of rag
    hanging, and an iron nut for a pommel. More turns of cord; the gold ring on the grip."""
    tier, k = P.tier, spec["pommel"]
    top, length, rx, ry = spec["grip_top"], spec["grip"], spec["rx"], spec["ry"]
    F.rod(P.piece("grip", 22.0), [(top - length, rx), (top, rx)], P.m("hold"), oval=ry / rx)
    rag(P.piece("rag", 30.0), top - length + 0.0020, top - 0.0020, rx, ry, P.m("accent"))
    cords = P.piece("cord", 30.0)
    n = 2 if tier < 1 else 3
    lashing(cords, top - 0.0020 - 0.0036 * n, top - 0.0010, rx + 0.0016, ry + 0.0016, P.m("wrap"), turns=n)
    lashing(cords, top - length + 0.0010, top - length + 0.0020 + 0.0036 * n, rx + 0.0016, ry + 0.0016, P.m("wrap"), turns=n)
    rag_tail(P.piece("rag-tail", 30.0), (rx * 0.30, top - length + 0.0060), -(ry + 0.0034), P.m("accent"), k=0.9 if kind == "dagger" else 1.0)
    gold_ring(P, top - length * 0.42, rx + 0.0018, ry + 0.0018)
    rn = max(rx, ry) * 1.80 * k
    _nut(P, "pommel", top - length - 0.0005, rn, 0.021 * k, k=k)


# ------------------------------------------------------------------------------------------------ hafts and their caps

def _knots(P, name, z_list, r, mat):
    """Knots left in a rough pole: low bumps on its surface."""
    im = P.piece(name, 30.0)
    for i, z in enumerate(z_list):
        a = math.radians(200.0 + 97.0 * i)
        F.ball(im, (r * 0.80 * math.cos(a), r * 0.80 * math.sin(a), z), r * 0.42, mat, seg=12, rows=6, squash=1.5)


def haft(P, kind, spec):
    """medium-handle and long-handle (and short-handle under a blunt head): a rough pole with its knots, wound in rag
    under the hands, cord round the rag's ends. Nails driven into it and more cord; trophies under the head; the gold
    ring; the charm."""
    tier, r, top, butt = P.tier, spec["r"], spec["top"], spec["butt"]
    two = spec.get("two")
    high = 0.066
    low = max((spec["hand2"] if two else 0.0) - 0.066, butt + 0.030)
    body = P.m("body")
    F.rod(P.piece("shaft", 30.0), [(butt, r * 0.97), (butt + 0.04, r), (top - spec.get("seat", 0.004), r * 0.95)], body)
    head_low = top - spec["socket"]
    _knots(P, "knots", [high + (head_low - high) * q for q in (0.30, 0.62)] + ([low - 0.08] if low - 0.08 > butt + 0.06 else []), r, body)
    rag(P.piece("rag", 30.0), low, high, r, r, P.m("accent"))
    cords = P.piece("cord", 30.0)
    n = 2 if tier < 1 else 3
    lashing(cords, high - 0.0010, high + 0.0034 * n, r + 0.0016, r + 0.0016, P.m("wrap"), turns=n)
    lashing(cords, low - 0.0034 * n, low + 0.0010, r + 0.0016, r + 0.0016, P.m("wrap"), turns=n)
    if tier >= 1:
        nails = P.piece("nails", 30.0)
        for i, z in enumerate((high + 0.040, high + 0.052)):
            a = math.radians(250.0 + 40.0 * i)
            d = Vector((math.cos(a), math.sin(a), 0.0))
            nail(nails, tuple(d * (r + 0.0002) + Vector((0, 0, z))), tuple(d), P.m("trim"), r=0.0026)
    gold_ring(P, high + 0.020, r, r)
    if spec["family"] != "flail":
        dangle(P, (r * 0.55, head_low - 0.022), k=1.35, y=-(r + 0.0030), lean=0.30)
    else:
        dangle(P, (r * 0.55, top - 0.085), k=1.2, y=-(r + 0.0030), lean=0.30)


def butt_cap(P, kind, spec):
    """pommel on a hafted weapon: a crude iron sleeve on the pole's foot, cord above it. A nail through it and more
    cord."""
    tier, r = P.tier, spec["r"]
    k = 1.25 if spec.get("two") else 1.0
    F.rod(P.piece("cap", 26.0), [(0.030, r + 0.0010), (0.027, r + 0.0030), (0.004, r + 0.0036 * k), (-0.004, r + 0.0030 * k), (-0.010 * k, r * 0.80),
                                 (-0.014 * k, r * 0.40), (-0.0150 * k, 0.0010)], P.m("metal"), seg=9)
    n = 2 if tier < 1 else 3
    lashing(P.piece("cord", 30.0), 0.032, 0.032 + 0.0034 * n, r + 0.0006, r + 0.0006, P.m("wrap"), turns=n)
    if tier >= 1:
        nails = P.piece("nails", 30.0)
        for f in (-1, 1):
            nail(nails, (0.0, f * (r + 0.0038 * k), 0.015), (0, f, 0), P.m("trim"), r=0.0024)


# ------------------------------------------------------------------------------------------------ axe heads

def axe_head(P, kind, spec):
    """axe-head: a slab of scrap steel cut to an axe, its edge ground bright and nicked, slotted through the pole and
    lashed on with an X of cord, nailed; its tang out behind. More nails and cord."""
    tier, k, r = P.tier, spec["head"] * 1.22, spec["r"]
    body, trim = P.m("body"), P.m("trim")
    zc = -0.040 * k
    edge = []
    for i in range(15):                      # down the edge from the top corner to the beard, bowed out, nicked
        q = i / 14
        x = 0.118 + 0.012 * math.sin(math.pi * q) - 0.010 * q
        z = 0.082 - 0.192 * q
        dent = 0.0050 if i in (4, 10) else 0.0
        edge.append((x - dent / k, z))
    outline = [(-r - 0.012 / k, 0.014), (-r - 0.012 / k, -0.014), (-0.002, -0.026), (0.034, -0.040), (0.070, -0.082), (0.100, -0.110)] + list(reversed(edge)) + \
              [(0.086, 0.054), (0.044, 0.030), (-0.002, 0.026)]
    out = [(x * k, zc + z * k) for x, z in outline]
    depth = 0.0110 * k
    K.slab(P.piece("blade", 24.0), out, depth, 0.0038 * k, mat=body, side=P.m("edge"))
    marks = []
    for x, z, ang, size in ((0.050, 0.010, 35.0, 0.012), (0.074, -0.030, -40.0, 0.010), (0.090, 0.030, 60.0, 0.008)):
        a = math.radians(ang)
        for f in (-1, 1):
            marks.append([((x + math.sin(a) * size * (i / 4 - 0.5)) * k, f * (depth / 2 + 0.0002), zc + (z + math.cos(a) * size * (i / 4 - 0.5)) * k)
                          for i in range(5)])
    scratches(P.piece("marks", 30.0), marks, P.m("deep"))
    x_lash(P.piece("lash", 30.0), 0.0, zc, r + 0.0008, r + 0.0008, zc - 0.040 * k, zc + 0.036 * k, P.m("wrap"))
    cords = P.piece("cord", 30.0)
    n = 3 if tier < 1 else 5
    lashing(cords, zc + 0.040 * k, zc + 0.040 * k + 0.0034 * n, r + 0.0006, r + 0.0006, P.m("wrap"), turns=n)
    lashing(cords, zc - 0.044 * k - 0.0034 * n, zc - 0.044 * k, r + 0.0006, r + 0.0006, P.m("wrap"), turns=n)
    nails = P.piece("nails", 30.0)
    places = [(0.030, 0.012)] + ([(0.030, -0.016), (0.060, -0.004)] if tier >= 1 else [])
    for x, z in places:
        for f in (-1, 1):
            nail(nails, (x * k, f * (depth / 2 + 0.0002), zc + z * k), (0, f, 0), trim, r=0.0028)


# ------------------------------------------------------------------------------------------------ blunt heads

def blunt_head(P, kind, spec):
    """blunt-head: a lump of iron bristling with nails, a crude block of a hammer lashed on, a long knobbed club studded
    with nails, the flail's nailed lump on its chain."""
    {"mace": _mace, "hammer": _hammer, "knob": _club, "flail": _flail}[spec["family"]](P, spec)


def _lump(P, name, stations, seg, turn, squeeze):
    one = IM(name)
    F.rod(one, stations, P.m("body"), seg=seg)
    P.piece(name, 26.0).merge(one, ROT("Z", turn) @ Matrix.Diagonal((1.0, squeeze, 1.0, 1.0)))


def _spikes(P, places, length, radius):
    """Nails driven through so their points stand out: [(base, direction)]."""
    im = P.piece("spikes", 30.0)
    for base, d in places:
        F.spike(im, base, d, radius, length, P.m("trim"), seg=8, waist=0.25)


def _mace(P, spec):
    tier, r = P.tier, spec["r"]
    stations = [(-0.006, r + 0.0040), (0.004, 0.0250), (0.016, 0.0330), (0.040, 0.0370), (0.064, 0.0350), (0.084, 0.0290), (0.097, 0.0180),
                (0.103, 0.0060), (0.1045, 0.0010)]
    _lump(P, "head", stations, 7, 11.0, 0.92)
    places = []
    for row, (z, rr, n, off) in enumerate(((0.030, 0.0350, 6, 0.0), (0.064, 0.0335, 6, 30.0))):
        for i in range(n):
            a = math.radians(off + 360.0 * i / n + 7.0 * row)
            d = Vector((math.cos(a), math.sin(a), 0.25 if row else -0.10)).normalized()
            places.append((tuple(Vector((math.cos(a) * rr * 0.98, math.sin(a) * rr * 0.90, z))), tuple(d)))
    places.append(((0.0, 0.0, 0.102), (0.0, 0.0, 1.0)))
    _spikes(P, places, 0.022 if tier < 1 else 0.026, 0.0030)
    n = 3 if tier < 1 else 5
    lashing(P.piece("cord", 30.0), -0.010 - 0.0034 * n, -0.008, r + 0.0006, r + 0.0006, P.m("wrap"), turns=n)


def _hammer(P, spec):
    tier, r = P.tier, spec["r"]
    cz = -0.062
    F.block_x(P.piece("block", 26.0), [(-0.108, 0.0300, 0.0320, cz + 0.0030), (-0.102, 0.0350, 0.0370, cz + 0.0020), (-0.030, 0.0360, 0.0380, cz),
                                       (0.060, 0.0330, 0.0350, cz - 0.0020), (0.094, 0.0300, 0.0320, cz - 0.0040), (0.100, 0.0260, 0.0280, cz - 0.0040)],
              P.m("body"), corner=0.0035, steps=1)
    x_lash(P.piece("lash-head", 30.0), 0.0, cz, 0.020, 0.0362, cz - 0.0390, cz + 0.0390, P.m("wrap"), tube=0.0022)
    x_lash(P.piece("lash", 30.0), 0.0, cz, r + 0.0008, r + 0.0008, cz - 0.0380 - 0.030, cz - 0.0380 + 0.002, P.m("wrap"))
    nails = P.piece("nails", 30.0)
    for x, z in ([(-0.070, cz + 0.016), (0.062, cz - 0.016)] + ([(-0.070, cz - 0.016), (0.062, cz + 0.016)] if tier >= 1 else [])):
        for f in (-1, 1):
            nail(nails, (x, f * (0.0360 + 0.0002), z), (0, f, 0), P.m("trim"), r=0.0030)


def _club(P, spec):
    tier, r = P.tier, spec["r"]
    sides = [(-0.012, r + 0.0050), (0.000, 0.0250), (0.060, 0.0320), (0.120, 0.0390), (0.180, 0.0440), (0.215, 0.0450), (0.240, 0.0400),
             (0.254, 0.0280), (0.260, 0.0100), (0.2610, 0.0010)]
    _lump(P, "head", sides, 8, 9.0, 0.94)

    def radius_at(z):
        for (za, ra), (zb, rb) in zip(sides, sides[1:]):
            if z <= zb:
                return ra + (rb - ra) * (z - za) / (zb - za)
        return sides[-1][1]
    places = []
    rows = (0.080, 0.130, 0.180, 0.225) if tier >= 1 else (0.100, 0.165, 0.222)
    for row, z in enumerate(rows):
        for i in range(5):
            a = math.radians(360.0 * i / 5 + 36.0 * row + 9.0)
            d = Vector((math.cos(a), math.sin(a), 0.15)).normalized()
            rr = radius_at(z)
            places.append((tuple(Vector((math.cos(a) * rr * 0.96, math.sin(a) * rr * 0.90, z))), tuple(d)))
    _spikes(P, places, 0.020, 0.0028)
    n = 3 if tier < 1 else 5
    lashing(P.piece("cord", 30.0), -0.012 - 0.0034 * n, -0.010, r + 0.0006, r + 0.0006, P.m("wrap"), turns=n)


def _flail(P, spec):
    import rt
    tier, r = P.tier, spec["r"]
    body, metal = P.m("body"), P.m("metal")
    F.rod(P.piece("cap", 26.0), [(-0.035, r + 0.0020), (-0.031, r + 0.0045), (0.004, r + 0.0045), (0.010, r + 0.0020), (0.013, r * 0.4),
                                 (0.0135, 0.0010)], metal, seg=9)
    n = 2 if tier < 1 else 4
    lashing(P.piece("cord", 30.0), -0.035 - 0.0034 * n, -0.034, r + 0.0006, r + 0.0006, P.m("wrap"), turns=n)
    chain = P.piece("chain", 40.0)
    F.link(chain, (0.0, 0.0, 0.018), 0.026, 0.020, 0.0032, metal, matrix=ROT("Z", 90))
    path = rt.FLAIL_PATH
    pts = K.curve_points(path, 40)
    for i in range(4):
        j = round(4 + 31 * (i + 0.5) / 4)
        x, z = pts[j]
        ahead, behind = pts[min(j + 2, 39)], pts[max(j - 2, 0)]
        lean = math.degrees(math.atan2(ahead[0] - behind[0], ahead[1] - behind[1]))
        F.link(chain, (x, 0.0, z), 0.030, 0.019, 0.0032, metal, matrix=ROT("Y", lean) @ ROT("Z", 0 if i % 2 else 90))
    bx, bz, radius = path[-1][0] + 0.004, path[-1][1] - 0.058, 0.0380
    F.link(chain, (bx - 0.002, 0.0, bz + radius + 0.0135), 0.0310, 0.018, 0.0032, metal)     # long enough to meet the last link
    one = IM("ball")
    F.ball(one, (0.0, 0.0, 0.0), radius, body, seg=9, rows=7)
    P.piece("ball", 26.0).merge(one, MOVE(bx, 0, bz) @ ROT("Z", 13.0) @ Matrix.Diagonal((1.0, 0.92, 1.04, 1.0)))
    places = []
    for lat, off in ((-40.0, 0.0), (5.0, 36.0), (45.0, 18.0)):
        for i in range(5):
            if lat > 40 and i % 2:
                continue
            a = math.radians(72.0 * i + off)
            n_ = Vector((math.cos(math.radians(lat)) * math.cos(a), math.cos(math.radians(lat)) * math.sin(a), math.sin(math.radians(lat))))
            places.append((tuple(Vector((bx, 0, bz)) + n_ * radius * 0.94), tuple(n_)))
    _spikes(P, places, 0.018 if tier < 1 else 0.021, 0.0028)


# ------------------------------------------------------------------------------------------------ spearheads

def spearhead(P, kind, spec):
    """spearhead: a crude leaf of scrap, uneven and off the middle, its tang driven into the split pole and lashed on
    with many turns of cord and an X; hammer marks. More cord."""
    tier, r = P.tier, spec["r"]
    lance = spec.get("lance")
    length = 0.34 if lance else 0.28
    broad, at = (0.0260, 0.26) if lance else (0.0340, 0.30)
    point, skew = 0.30, 0.0060

    def outline(s):
        if s < at:
            w = 0.0110 + (broad - 0.0110) * math.sin(math.pi / 2 * s / at) ** 0.9
        else:
            w = broad * max(1 - ((s - at) / (1 - at)) ** 1.5, 0.0) ** 0.85
        nickl = 0.0026 * max(0.0, 1 - abs(s - 0.46) / (0.012 / length))
        wl = w * (1 + 0.06 * wave(s, 1.8, seed=0.7)) - nickl
        wr = w * (1 + 0.06 * wave(s, 2.1, seed=2.9))
        c = skew * smoothstep(0.55, 1.0, s)
        return c - wl, c + wr
    thick = (0.0150, 0.0080)
    F.blade(P.piece("leaf", 14.0), length, None, thick, (P.m("body"), P.m("edge"), P.m("body")), fuller=(0.0, 0.0, 0.02), outline=outline,
            point=point, start=0.02, root=-0.012, dense=((0.40, 0.52), (1 - point - 0.02, 1.0)))
    marks = []
    for s, dx, ang, size in ((0.30, -0.3, 35.0, 0.010), (0.55, 0.25, -45.0, 0.008)):
        xl, xr = outline(s)
        x, z = (xl + xr) / 2 + dx * (xr - xl) / 2, s * length
        a = math.radians(ang)
        t = thick[0] + (thick[1] - thick[0]) * s
        for f in (-1, 1):
            marks.append([(x + math.sin(a) * size * (i / 4 - 0.5), f * (t * 0.40 + 0.0002), z + math.cos(a) * size * (i / 4 - 0.5)) for i in range(5)])
    scratches(P.piece("marks", 30.0), marks, P.m("deep"))
    cords = P.piece("cord", 30.0)
    n = 6 if tier < 1 else 9
    lashing(cords, -0.0060 - 0.0034 * n, -0.0040, r + 0.0006, r + 0.0006, P.m("wrap"), turns=n)
    x_lash(P.piece("lash", 30.0), 0.0, -0.0040, r + 0.0006 + 0.0034, r + 0.0006 + 0.0034, -0.0060 - 0.0034 * n, -0.0040 + 0.0100, P.m("wrap"),
           tube=0.0014)


# ------------------------------------------------------------------------------------------------ the quarterstaff

def staff_shaft(P, kind, spec):
    """staff-shaft as a quarterstaff's main part: a rough pole with its knots. Nails driven in near each end; trophies
    from the upper end; the charm."""
    tier, r, top, butt, cap = P.tier, spec["r"], spec["top"], spec["butt"], spec["cap"]
    body = P.m("body")
    F.rod(P.piece("shaft", 30.0), [(butt, r * 0.98), (butt + 0.10, r), (top - 0.10, r * 0.97), (top, r * 0.95)], body)
    _knots(P, "knots", [top - cap - 0.090, top - cap - 0.300, butt + cap + 0.120, (top + butt) / 2 + 0.040], r, body)
    if tier >= 1:
        nails = P.piece("nails", 30.0)
        for i, z in enumerate((top - cap - 0.040, butt + cap + 0.040)):
            a = math.radians(260.0 + 30.0 * i)
            d = Vector((math.cos(a), math.sin(a), 0.0))
            nail(nails, tuple(d * (r + 0.0002) + Vector((0, 0, z))), tuple(d), P.m("trim"), r=0.0026)
    dangle(P, (r * 0.55, top - cap - 0.020), k=1.35, y=-(r + 0.0030), lean=0.30)


def staff_caps(P, kind, spec):
    """reinforcement on a quarterstaff: the pole wound in rag under the hands, cord round the rag's ends, and a crude
    iron sleeve nailed onto each end. More nails and cord; the gold ring."""
    tier, r, top, butt, cap = P.tier, spec["r"], spec["top"], spec["butt"], spec["cap"]
    high, low = 0.066, spec["hand2"] - 0.066
    rag(P.piece("rag", 30.0), low, high, r, r, P.m("accent"))
    cords = P.piece("cord", 30.0)
    n = 2 if tier < 1 else 3
    lashing(cords, high - 0.0010, high + 0.0034 * n, r + 0.0016, r + 0.0016, P.m("wrap"), turns=n)
    lashing(cords, low - 0.0034 * n, low + 0.0010, r + 0.0016, r + 0.0016, P.m("wrap"), turns=n)
    gold_ring(P, high - 0.030, r + 0.0016, r + 0.0016)
    for name, end, way in (("top", top, 1), ("foot", butt, -1)):
        lay = MOVE(0, 0, end) @ ROT("X", 0 if way < 0 else 180)
        sleeve = IM("sleeve")
        F.rod(sleeve, [(cap * 0.62, r + 0.0012), (cap * 0.62 - 0.003, r + 0.0032), (0.006, r + 0.0036), (-0.002, r + 0.0030), (-0.008, r * 0.70),
                       (-0.0100, 0.0010)], P.m("metal"), seg=9)
        P.piece(f"cap-{name}", 26.0).merge(sleeve, lay)
        rope = IM("rope")
        lashing(rope, cap * 0.62 + 0.0010, cap * 0.62 + 0.0010 + 0.0034 * n, r + 0.0006, r + 0.0006, P.m("wrap"), turns=n)
        P.piece(f"cord-{name}", 30.0).merge(rope, lay)
        nails = IM("nails")
        for f in ((-1,) if tier < 1 else (-1, 1)):
            nail(nails, (0.0, f * (r + 0.0036), cap * 0.30), (0, f, 0), P.m("trim"), r=0.0024)
        P.piece(f"nails-{name}", 30.0).merge(nails, lay)


# ------------------------------------------------------------------------------------------------ the club (Q56, Q57)

def _club_line(spec, metal):
    """The club's middle line and radii: straight through the grip, then bowing a little toward +X as it swells to its
    heavy, lumpy end. [(point, radius)]"""
    r, top, butt = spec["r"], spec["top"], spec["butt"]
    k = 0.40 if metal else 1.0
    stations = [(butt, r * 0.94), (butt + 0.03, r * 0.98), (0.075, r * 1.03), (0.120, r * 1.12), (0.170, r * 1.38), (0.220, r * 1.78), (0.270, r * 2.20),
                (0.315, r * 2.50), (0.355, r * 2.66), (0.390, r * 2.62), (0.418, r * 2.40), (0.437, r * 2.10)]
    out = []
    for i, (z, rr) in enumerate(stations):
        bump = 1.0 + (0.060 * math.sin(i * 2.3) if z > 0.10 else 0.0)            # uneven, as a branch grows
        rad = (r + (rr - r) * k) * bump if z > 0.075 else rr
        out.append(((_bow(z), 0.0, z), rad))
    end, rad = out[-1][0], out[-1][1]
    for a in (0.42, 0.70, 0.88, 0.97):                                          # the rounded, worn end
        z = end[2] + rad * 0.62 * math.sin(math.radians(90 * a)) * 1.0
        out.append(((_bow(z), 0.0, z), rad * math.cos(math.radians(90 * a)) + 0.0006))
    return out


def _bow(z):
    return 0.016 * max(0.0, (z - 0.075) / 0.39) ** 2


def _club_radius(line, z):
    for (pa, ra), (pb, rb) in zip(line, line[1:]):
        if z <= pb[2]:
            return ra + (rb - ra) * (z - pa[2]) / max(pb[2] - pa[2], 1e-6)
    return line[-1][1]


def club_body(P, kind, spec):
    """staff-shaft as the club's body: one knotty length of wood swelling to a heavy, lumpy end, knots and a cut branch
    left on it, nails hammered through the end; in scrap metal a bent, hammered bar with more nails. More nails and a
    lashing round the head; trophies under it; the silk; the charm."""
    tier, r = P.tier, spec["r"]
    metal = P.kind == "metal"
    body = P.m("body")
    line = _club_line(spec, metal)
    K.tube(P.piece("body", 26.0 if metal else 34.0), [p for p, _ in line], [rr for _, rr in line], seg=6 if metal else 16, mat=body)
    if not metal:
        burls = P.piece("burls", 34.0)
        for i, (z, a, size) in enumerate(((0.205, 190.0, 0.48), (0.290, 8.0, 0.44), (0.360, 172.0, 0.40), (0.255, 235.0, 0.42), (0.335, 300.0, 0.36),
                                          (0.400, 60.0, 0.34))):
            rr = _club_radius(line, z)
            d = Vector((math.cos(math.radians(a)), math.sin(math.radians(a)), 0.10)).normalized()
            F.ball(burls, tuple(Vector((_bow(z), 0, z)) + d * rr * 0.86), rr * size, body, seg=14, rows=7, squash=0.62, matrix=toward(d))
        _knots(P, "knots", [0.100, 0.140], r * 1.10, body)
        cracks = []                                                             # the grain split along the swelling's front
        for x0, z0, z1, w in ((-0.004, 0.170, 0.250, 1.0), (0.006, 0.300, 0.372, -1.0), (-0.002, 0.392, 0.425, 1.0)):
            pts = []
            for q in [i / 8 for i in range(9)]:
                z = z0 + (z1 - z0) * q
                x = x0 + w * 0.0024 * math.sin(q * 5.0) + _bow(z)
                rr = _club_radius(line, z)
                pts.append((x, -math.sqrt(max(rr * rr - (x - _bow(z)) ** 2, 0.0)) - 0.0001, z))
            cracks.append(pts)
        scratches(P.piece("grain", 30.0), cracks, P.m("dark"))
        stub = P.piece("stub", 30.0)                                            # a branch cut off, its stump left
        z = 0.150
        d = Vector((-0.86, -0.30, 0.42)).normalized()
        base = Vector((_bow(z), 0, z))
        rr = _club_radius(line, z)
        K.tube(stub, [tuple(base + d * rr * 0.4), tuple(base + d * (rr + 0.012)), tuple(base + d * (rr + 0.022))], [0.0080, 0.0068, 0.0060], seg=12, mat=body)
    else:
        weld = P.piece("welds", 30.0)                                           # hammered-on lumps of scrap
        for z, a, size in ((0.300, 185.0, 1.05), (0.385, 8.0, 1.10), (0.345, 250.0, 0.95), (0.250, 20.0, 0.80), (0.415, 150.0, 0.85)):
            rr = _club_radius(line, z)
            d = Vector((math.cos(math.radians(a)), math.sin(math.radians(a)), 0.0))
            F.ball(weld, tuple(Vector((_bow(z), 0, z)) + d * rr * 0.70), rr * size, body, seg=6, rows=3, squash=0.55, matrix=toward(d) @ ROT("Z", z * 900))
        bands = P.piece("bands", 26.0)                                          # strips of scrap hammered round the bar
        for z in (0.215, 0.440):
            rr = _club_radius(line, z)
            one = IM("band")
            F.rod(one, [(-0.007, rr + 0.0022), (0.007, rr + 0.0022)], P.m("trim"), seg=6)
            bands.merge(one, MOVE(_bow(z), 0, z) @ ROT("Y", 6.0))
    places = []
    rows = [(0.300, 3, 20.0), (0.380, 3, 80.0)] if tier < 1 else [(0.270, 4, 10.0), (0.330, 4, 55.0), (0.395, 4, 100.0)]
    if metal:
        rows = [(0.235, 4, 35.0), (0.290, 5, 0.0), (0.345, 5, 36.0), (0.400, 5, 72.0)] + ([(0.180, 4, 10.0)] if tier >= 1 else [])
    for row, (z, n, off) in enumerate(rows):
        for i in range(n):
            a = math.radians(off + 360.0 * i / n + 17.0 * row)
            d = Vector((math.cos(a), math.sin(a), 0.20)).normalized()
            rr = _club_radius(line, z)
            places.append((tuple(Vector((_bow(z) + math.cos(a) * rr * 0.94, math.sin(a) * rr * 0.94, z))), tuple(d)))
    _spikes(P, places, 0.017 if tier < 1 else 0.020, 0.0026)
    if tier >= 1:                                                               # a lashing round the head, holding a split
        z0, z1 = 0.226, 0.226 + 0.0036 * 4
        rr = _club_radius(line, z1)
        lashing(P.piece("cord", 30.0), z0, z1, rr + 0.0004, rr + 0.0004, P.m("wrap"), turns=4, x=_bow(z0))
    dangle(P, (r * 0.80, 0.118), k=1.35, y=-(r * 1.20 + 0.0030), lean=0.30)


def club_cap(P, kind, spec):
    """pommel on the club: the crude iron cap on its butt (as the hafts')."""
    butt_cap(P, kind, spec)


def club_grip(P, kind, spec):
    """short-handle on the club: the grip wound in rag, cord round both its ends, a loose end of rag. More cord; the
    gold ring."""
    tier, r = P.tier, spec["r"]
    low, high = spec["grip"]
    rag(P.piece("rag", 30.0), low, high, r, r, P.m("accent"))
    cords = P.piece("cord", 30.0)
    n = 2 if tier < 1 else 3
    lashing(cords, high - 0.0010, high + 0.0034 * n, r * 1.03 + 0.0016, r * 1.03 + 0.0016, P.m("wrap"), turns=n)
    lashing(cords, low - 0.0034 * n, low + 0.0010, r + 0.0016, r + 0.0016, P.m("wrap"), turns=n)
    rag_tail(P.piece("rag-tail", 30.0), (r * 0.30, low + 0.0060), -(r + 0.0034), P.m("accent"))
    gold_ring(P, high - 0.034, r + 0.0016, r + 0.0016)


# ------------------------------------------------------------------------------------------------ bows

def bow_limbs(P, kind, spec):
    """small-limb, short-limb and long-limb: Roundtable's curve cut from a rough branch, uneven along its length, knots
    left in it, cord round it in places and its tips lashed. More cord; trophies from the upper limb; the charm (a
    compound bow: its wheels crude iron, lashed on)."""
    import rt
    tier, half = P.tier, spec["half"]
    body = P.m("body")
    compound = bool(spec.get("compound"))
    path = rt.bow_path(spec)
    n = len(path)
    wide = K.Curve1([(0.0, spec["wide"][0]), (0.16, spec["wide"][0]), (0.45, spec["wide"][0] * 1.02), (1.0, spec["wide"][1])])
    deep = K.Curve1([(0.0, spec["deep"][0]), (0.16, spec["deep"][0]), (0.50, spec["deep"][0] * 0.84), (1.0, spec["deep"][1])])
    cut = rt.compound_wheel(spec)[3] + 1 if compound else n
    stave = P.piece("stave", 40.0)
    whole = [(x, 0.0, -z) for x, z in reversed(path[1:cut])] + [(x, 0.0, z) for x, z in path[:cut]]
    shares = [i / (n - 1) for i in range(cut - 1, 0, -1)] + [i / (n - 1) for i in range(cut)]
    signs = [-1] * (cut - 1) + [1] * cut
    across = Vector((0, 1, 0))
    rings = []
    for i, p in enumerate(whole):
        a, b = Vector(whole[max(i - 1, 0)]), Vector(whole[min(i + 1, len(whole) - 1)])
        out = across.cross((b - a).normalized()).normalized()
        sh = shares[i]
        lump = 1 + 0.07 * wave(sh + (0.37 if signs[i] < 0 else 0.0), 3.0, seed=1.1)
        w, d = wide(sh) * lump, deep(sh) * lump
        ring_ = []
        for k in range(12):
            angle = 2 * math.pi * k / 12
            c, s_ = math.cos(angle), math.sin(angle)
            ring_.append(Vector(p) + out * (d * c + 0.0012 * wave(sh, 2.0, seed=3.0)) + across * (w * s_ * 0.86))
        rings.append(stave.add(ring_))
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
        p, t = at(share, sign)
        return MOVE(*p) @ Vector((0, 0, 1)).rotation_difference(t).to_matrix().to_4x4()

    def side(share):
        return wide(share) * 0.86
    knots = P.piece("knots", 30.0)
    for sign, share in ((1, 0.48), (-1, 0.36), (-1, 0.70)):
        p, _ = at(share, sign)
        F.ball(knots, (p.x + deep(share) * 0.55, -side(share) * 0.30, p.z), deep(share) * 0.55, body, seg=10, rows=6, squash=1.6)
    cords = P.piece("cords", 30.0)
    places = (0.60,) if tier < 1 else (0.36, 0.60, 0.82)
    for sign in (-1, 1):
        for share in places + ((0.955,) if not compound else ()):
            one = IM("bind")
            turns = 4 if share > 0.9 else 2
            for t_ in range(turns):
                ring(one, (0.0, 0.0, (t_ - (turns - 1) / 2) * 0.0034), (0, 0, 1), deep(share) + 0.0016, side(share) + 0.0016, 0.0015, P.m("wrap"),
                     tilt=6.0 * (1 if t_ % 2 else -1))
            cords.merge(one, laid(share, sign))
    p, _ = at(spec["grip"] / half + 0.10, 1)
    dangle(P, (p.x + deep(0.2) * 0.4, p.z), k=1.35, y=-(side(0.2) + 0.0030), lean=0.30)
    if compound:
        cx, cz, radius, _ = rt.compound_wheel(spec)
        metal = P.m("steel")
        wheels = P.piece("wheels", 35.0)
        for sign in (-1, 1):
            one = IM("wheel")
            K.lathe(one, [(radius - 0.0070, -0.0040), (radius - 0.0010, -0.0040), (radius, -0.0030), (radius, 0.0030), (radius - 0.0010, 0.0040),
                          (radius - 0.0070, 0.0040), (radius - 0.0070, -0.0040)], seg=12, mat=metal)
            for k in range(4):
                a_ = math.radians(90.0 * k + 12.0)
                K.tube(one, [(0.004 * math.cos(a_), 0.004 * math.sin(a_), 0.0), ((radius - 0.004) * math.cos(a_), (radius - 0.004) * math.sin(a_), 0.0)],
                       0.0022, seg=6, mat=metal)
            wheels.merge(one, MOVE(cx, 0, sign * cz) @ ROT("X", 90))
            hub = IM("hub")
            lashing(hub, -0.012, 0.012, 0.0070, 0.0070, P.m("wrap"), turns=5)
            P.piece(f"hub-{'a' if sign < 0 else 'b'}", 30.0).merge(hub, MOVE(cx, 0, sign * cz) @ ROT("X", 90))


def bow_grip(P, kind, spec):
    """reinforcement on a bow: the grip wound in rag, cord round both ends, a nail for the arrow's rest. More cord; the
    gold ring."""
    tier, g = P.tier, spec["grip"]
    rx, ry = spec["deep"][0] + 0.0020, spec["wide"][0] * 0.86 + 0.0020
    x0 = spec["grip_x"] + 0.004
    lay = MOVE(x0, 0, 0)
    rags = IM("rag")
    rag(rags, -g, g, rx + 0.0008, ry + 0.0008, P.m("accent"))     # over the stave's swell
    P.piece("rag", 30.0).merge(rags, lay)
    cords = IM("cord")
    n = 2 if tier < 1 else 3
    lashing(cords, g - 0.0010, g + 0.0034 * n, rx + 0.0024, ry + 0.0024, P.m("wrap"), turns=n)
    lashing(cords, -g - 0.0034 * n, -g + 0.0010, rx + 0.0024, ry + 0.0024, P.m("wrap"), turns=n)
    P.piece("cord", 30.0).merge(cords, lay)
    nail(P.piece("rest", 30.0), (x0 + rx + 0.0010, 0.0, g + 0.0034 * n + 0.0040), (1, 0, 0), P.m("steel"), r=0.0028)
    if tier >= 3:
        ringed = IM("ring")
        ring(ringed, (0.0, 0.0, -g * 0.30), (0, 0, 1), rx + 0.0040, ry + 0.0040, 0.0020, P.m("finery"), tilt=4.0)
        K.lathe(ringed, [(0.0, 0.0018), (0.0034, 0.0016), (0.0040, 0.0), (0.0034, -0.0016), (0.0, -0.0018)], seg=16, mat=P.m("finery"),
                axis_matrix=MOVE(0.0, -(ry + 0.0058), -g * 0.30) @ ROT("X", 90))
        P.piece("gold-ring", 30.0).merge(ringed, lay)


def bow_string(P, kind, spec):
    """light-string and strong-string: a rope string, a knot at each tip."""
    import rt
    rt.bow_string(P, kind, spec)
    if rt.NOCK is not None:
        return
    reach, sx = spec["half"], spec["string_x"]
    if spec.get("compound"):
        cx, cz, wheel, _ = rt.compound_wheel(spec)
        reach, sx = cz, cx - wheel
    knots = P.piece("knots", 30.0)
    for way in (-1, 1):
        K.bead(knots, (sx, 0.0, way * (reach - 0.010)), 0.0040, P.m("body"), seg=10)


# ------------------------------------------------------------------------------------------------ the crossbow

def heft(P, kind, spec):
    """heft: the crossbow's stock (Roundtable's measures) of rough timber, nailed and lashed, a rag-wound grip with an
    iron nut at its foot. More nails and cord; trophies under the stock; the gold ring; the charm."""
    import rt_xbow as X
    tier = P.tier
    body = P.m("body")
    F.block_x(P.piece("stock", 26.0), X.stock_stations(spec), body, corner=0.0030, steps=1)
    g0, g1 = spec["grip"]
    r = spec["grip_r"]
    F.rod(P.piece("grip", 26.0), [(g0 + 0.002, r * 0.98), (g1 + 0.010, r * 1.05)], body, seg=9, oval=0.90)
    rag(P.piece("rag", 30.0), g0 + 0.006, g1 - 0.006, r * 0.98, r * 0.98 * 0.90, P.m("accent"))
    n = 2 if tier < 1 else 3
    lashing(P.piece("cord", 30.0), g1 - 0.006 - 0.0010, g1 - 0.006 + 0.0034 * n, r + 0.0006, r * 0.90 + 0.0006, P.m("wrap"), turns=n)
    _nut(P, "grip-pommel", g0 + 0.0030, r * 1.30, 0.012, k=0.8)
    gold_ring(P, (g0 + g1) / 2 - 0.004, r * 0.98 + 0.0016, r * 0.98 * 0.90 + 0.0016)
    stock = P.piece("stock-cord", 30.0)
    for x in ((-0.150,) if tier < 1 else (-0.160, -0.110)):
        w, h, cz = X.stock_at(spec, x)
        for i in range(5):
            ring(stock, (x + 0.0040 * i, 0.0, cz), (1, 0, 0), h + 0.0022, w + 0.0022, 0.0022, P.m("wrap"), tilt=5.0 * (1 if i % 2 else -1))
    nails = P.piece("nails", 30.0)
    for x in ((-0.200, 0.180) if tier < 1 else (-0.200, -0.060, 0.180, 0.280)):
        w, h, cz = X.stock_at(spec, x)
        for f in (-1, 1):
            nail(nails, (x, f * (w + 0.0002), cz + h * 0.20), (0, f, 0), P.m("steel"), r=0.0026)
    w, h, cz = X.stock_at(spec, 0.220)
    dangle(P, (0.220, cz - h), k=1.35, y=-(w + 0.0030), lean=0.30)


def mechanism(P, kind, spec):
    """mechanism: a prod of scrap spring steel lashed across the stock with an X of cord, its tips lashed, a crude lock
    between two plates, a bent trigger and a stirrup of bent bar. More cord."""
    import rt_xbow as X
    tier = P.tier
    body, edge = P.m("body"), P.m("edge")
    pz, nx = X.prod_height(spec), spec["nut_x"]
    path = X.prod_path(spec)
    n = len(path)
    radii = [0.0036 + 0.0030 * (1 - abs(-1 + 2 * i / (n - 1)) ** 1.5) for i in range(n)]
    K.tube(P.piece("prod", 26.0), [(x, y, pz) for x, y in path], radii, seg=8, mat=body, reference=(0, 0, 1), flat=2.0)
    cords = P.piece("cords", 30.0)
    for i0, i1 in ((0, 3), (n - 1, n - 4)):
        a, b = Vector((path[i0][0], path[i0][1], pz)), Vector((path[i1][0], path[i1][1], pz))
        d = (b - a).normalized()
        for t_ in range(3):
            ring(cords, tuple(a + d * (0.008 + 0.0034 * t_)), tuple(d), 0.0072, 0.0040, 0.0014, P.m("wrap"), tilt=6.0 * (1 if t_ % 2 else -1))
    hw, hh, hc = X.stock_at(spec, 0.380)
    x_lash(P.piece("lash", 30.0), 0.380, hc, 0.018, hw, hc - hh - 0.004, hc + hh + 0.006, P.m("wrap"), tube=0.0017)
    if tier >= 1:
        lashing_x = P.piece("more-cord", 30.0)
        for x in (0.350, 0.410):
            for i in range(2):
                ring(lashing_x, (x + 0.0034 * i, 0.0, hc), (1, 0, 0), hh + 0.0016, hw + 0.0016, 0.0016, P.m("wrap"), tilt=5.0 * (1 if i else -1))
    loop = K.curve_points([(0.406, 0.0120), (0.440, 0.0360), (0.492, 0.0310), (0.510, 0.0020), (0.488, -0.0300), (0.442, -0.0350), (0.406, -0.0120)], 24)
    loop = [(x + 0.0012 * math.sin(i * 1.9), y, hc) for i, (x, y) in enumerate(loop)]
    K.tube(P.piece("stirrup", 26.0), loop, 0.0042, seg=6, mat=body, reference=(0, 0, 1), flat=0.9)
    w, h, cz = X.stock_at(spec, nx)
    top = cz + h
    plate = [(-0.030, top - 0.0220), (0.026, top - 0.0240), (0.032, top - 0.0060), (0.004, top - 0.0010), (-0.026, top - 0.0030)]
    lock = P.piece("lock", 26.0)
    for face in (-1, 1):
        F.plate_xz(lock, plate, 0.0030, 0.0009, body, at=(nx, 0.0), y=face * (w + 0.0010))
    nails = P.piece("nails", 30.0)
    for x, z in ((-0.020, top - 0.016), (0.022, top - 0.018)):
        for face in (-1, 1):
            nail(nails, (nx + x, face * (w + 0.0026), z), (0, face, 0), P.m("steel"), r=0.0022)
    K.lathe(P.piece("nut", 26.0), [(0.0, -0.0150), (0.0092, -0.0150), (0.0106, -0.0132), (0.0106, 0.0132), (0.0092, 0.0150), (0.0, 0.0150)],
            seg=9, mat=edge, axis_matrix=MOVE(nx, 0, top - 0.0015) @ ROT("X", 90))
    pull = K.curve_points([(0.0500, 0, 0.036), (0.0520, 0, 0.016), (0.0610, 0, -0.002), (0.0780, 0, -0.011), (0.0900, 0, -0.006), (0.0880, 0, 0.002)], 16)
    K.tube(P.piece("trigger", 26.0), pull, [0.0034 - 0.0012 * (q / 15) for q in range(16)], seg=6, mat=edge, reference=(0, 1, 0), flat=1.6)


def crossbow_string(P, kind, spec):
    """strong-string on a crossbow: Roundtable's drawn string, of rope; a knot at each tip."""
    import rt_xbow as X
    X.crossbow_string(P, kind, spec)
    path = X.prod_path(spec)
    pz = X.prod_height(spec)
    knots = P.piece("knots", 30.0)
    for i in (0, -1):
        K.bead(knots, (path[i][0], path[i][1], pz), 0.0042, P.m("body"), seg=10)
