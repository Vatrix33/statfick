# GM3 step 9: the arrows (Q58, Q59, Q61): one per maker of a bow's limbs, the same at every rarity; not forged. Each along +X
# from its nock at 0, `length` long to the head's root. The crossbow keeps its plain bolt (Q60).
import math
import os
import sys

from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import itemkit as K   # noqa: E402
from itemkit import MOVE, ROT  # noqa: E402
import forge as F     # noqa: E402

R = 0.0034           # the shaft's radius
WOOD = {"roundtable": "oakwood", "elven": "elven-birch", "hellmade": "quenchwood", "hearthforge": "oakwood", "boreal-bolt": "boreal-pine",
        "outlaw": "driftwood"}


def _shaft(P, length, wobble=0.0):
    pts = [(x, 0.0, wobble * math.sin(x * 23.0)) for x in [0.004 + (length - 0.034) * i / 12 for i in range(13)]]
    K.tube(P.piece("shaft", 40.0), [(0.0, 0, 0)] + pts, [R * 0.80] + [R] * len(pts), seg=10, mat=P.m("body"))


def _nock(P, mat, r=R * 1.10):
    K.lathe(P.piece("nock", 30.0), [(0.0, -0.0040), (r * 0.80, -0.0040), (r, 0.0), (r, 0.0060), (R * 0.9, 0.0080)], seg=10, mat=mat,
            axis_matrix=ROT("Y", 90))


def _band(P, name, x0, x1, mat, r=R + 0.0004):
    K.lathe(P.piece(name, 30.0), [(R * 0.9, x0), (r, x0 + 0.0004), (r, x1 - 0.0004), (R * 0.9, x1)], seg=12, mat=mat, axis_matrix=ROT("Y", 90))


def _vanes(P, outline, mat, at=0.016, name="vanes", turn=0.0, depth=0.0010, mats=None):
    im = P.piece(name, 30.0)
    for k in range(3):
        F.plate_xz(im, outline, depth, depth * 0.3, (mats[k] if mats else mat), at=(at, R * 0.70), matrix=ROT("X", 90 + 120 * k + turn))


def _lash(P, name, x0, x1, mat, turns=6, tube=0.0007):
    im = P.piece(name, 30.0)
    for i in range(turns):
        x = x0 + (x1 - x0) * (i + 0.5) / turns
        K.torus(im, R + tube * 0.9, tube, mat, seg=14, around=6, matrix=MOVE(x, 0, 0) @ ROT("Y", 90) @ ROT("X", 4.0 * (1 if i % 2 else -1)))


def _flat(P, name, outline, mat, at, depth=0.0016, turn=0.0):
    """A flat head in the XZ plane (its edges up and down the picture), from x = at."""
    F.plate_xz(P.piece(name, 26.0), outline, depth, depth * 0.35, mat, at=(at, 0.0), matrix=ROT("X", turn))


def roundtable(P, length):
    import rt
    rt.arrow(P, length)


def elven(P, length):
    """A leaf for a head, its midrib gilded; birch; fletched with three green leaves, veined; gold bands."""
    _shaft(P, length)
    _nock(P, P.m("trim"))
    base = length - 0.034
    leaf = [(0.0, 0.0030), (0.010, 0.0080), (0.024, 0.0112), (0.038, 0.0096), (0.050, 0.0050), (0.060, 0.0)]
    outline = leaf + [(x, -z) for x, z in reversed(leaf[:-1])]
    _flat(P, "head", outline, P.m("steel"), base)
    F.strip_on(P.piece("midrib", 30.0), [(base + 0.004 + 0.050 * q, -0.0010, 0.0) for q in (0.0, 0.5, 1.0)], 0.0009, 0.0005, P.m("trim"))
    F.strip_on(P.piece("midrib-back", 30.0), [(base + 0.004 + 0.050 * q, 0.0010, 0.0) for q in (0.0, 0.5, 1.0)], 0.0009, 0.0005, P.m("trim"))
    _band(P, "ferrule", base - 0.010, base + 0.004, P.m("trim"))
    vane = [(0.0, 0.0), (0.008, 0.0060), (0.026, 0.0118), (0.050, 0.0122), (0.068, 0.0070), (0.078, 0.0)]
    _vanes(P, vane, P.m("accent"), at=0.018)
    veins = P.piece("veins", 30.0)
    for k in range(3):
        F.plate_xz(veins, [(0.006, 0.0006), (0.072, 0.0006), (0.072, 0.0012), (0.006, 0.0012)], 0.0014, 0.0002, P.m("wrap"), at=(0.018, R * 0.70),
                   matrix=ROT("X", 90 + 120 * k))
    _band(P, "bands", 0.0100, 0.0140, P.m("trim"))
    _band(P, "bands-2", 0.098, 0.102, P.m("trim"))


def hellmade(P, length):
    """A barbed head of gold, its barbs swept back like horns; dark quenchwood; flames for vanes, oxblood tipped in
    black; a gold ferrule over an oxblood binding."""
    _shaft(P, length)
    _nock(P, P.m("accent"))
    base = length - 0.034
    head = [(0.0, 0.0030), (0.006, 0.0040), (0.002, 0.0120), (-0.006, 0.0150), (0.012, 0.0110), (0.030, 0.0070), (0.056, 0.0)]
    outline = head + [(x, -z) for x, z in reversed(head[:-1])]
    _flat(P, "head", outline, P.m("trim"), base)
    _band(P, "ferrule", base - 0.008, base + 0.003, P.m("trim"))
    _lash(P, "binding", base - 0.022, base - 0.009, P.m("dark"), turns=7)
    flame = [(0.080, 0.0), (0.062, 0.0040), (0.044, 0.0070), (0.034, 0.0066), (0.024, 0.0090), (0.014, 0.0150), (0.020, 0.0084), (0.010, 0.0098),
             (-0.002, 0.0150), (0.004, 0.0072), (0.0, 0.0)]                     # tongues of flame streaming back to the nock
    _vanes(P, list(reversed(flame)), P.m("dark"), at=0.018)
    core = [(0.070, 0.0), (0.050, 0.0030), (0.034, 0.0044), (0.022, 0.0058), (0.016, 0.0094), (0.012, 0.0050), (0.006, 0.0)]
    _vanes(P, list(reversed(core)), P.m("gem"), at=0.018, name="vane-cores", depth=0.0014)
    _band(P, "bands", 0.0100, 0.0135, P.m("trim"))


def hearthforge(P, length):
    """A heavy forged bodkin of dark iron, its socket bound in copper; ember-coloured vanes cut like tongues of flame;
    dark cord whipping."""
    _shaft(P, length)
    _nock(P, P.m("trim"))
    base = length - 0.034
    K.lathe(P.piece("head", 25.0), [(0.0040, -0.006), (0.0058, 0.000), (0.0060, 0.016), (0.0072, 0.022), (0.0, 0.052)], seg=4, mat=P.m("steel"),
            axis_matrix=MOVE(base, 0, 0) @ ROT("Y", 90) @ ROT("Z", 45))
    _band(P, "ferrule", base - 0.010, base + 0.001, P.m("trim"), r=R + 0.0012)
    _lash(P, "whipping", base - 0.024, base - 0.012, P.m("wrap"), turns=6)
    tongue = [(0.0, 0.0), (0.016, 0.0050), (0.030, 0.0080), (0.040, 0.0130), (0.046, 0.0090), (0.056, 0.0120), (0.062, 0.0080), (0.070, 0.0090),
              (0.076, 0.0030), (0.080, 0.0)]
    _vanes(P, tongue, P.m("gem"), at=0.016)
    _lash(P, "whipping-2", 0.008, 0.015, P.m("wrap"), turns=4)
    _lash(P, "whipping-3", 0.097, 0.103, P.m("wrap"), turns=3)


def boreal_bolt(P, length):
    """Effect over form: a flat steel broadhead, its edges ground bright; bare pine; low grey vanes cut straight;
    dark cord whipping at both ends; a silver tally band."""
    _shaft(P, length)
    _nock(P, P.m("dark"))
    base = length - 0.034
    head = [(0.0, 0.0034), (0.008, 0.0052), (0.010, 0.0098), (0.050, 0.0)]
    outline = head + [(x, -z) for x, z in reversed(head[:-1])]
    _flat(P, "head", outline, P.m("steel"), base, depth=0.0014)
    edge = [(0.010, 0.0098), (0.050, 0.0), (0.046, 0.0), (0.012, 0.0078)]
    # The edges' rim PROUD out of the head's, along the rim's normal (GM3 step 18).
    nx, nz = 0.0098, 0.040
    nx, nz = nx / math.hypot(nx, nz) * F.PROUD, nz / math.hypot(nx, nz) * F.PROUD
    edge = [(x + nx, z + nz) for x, z in edge[:2]] + edge[2:]
    for f in (-1, 1):
        F.plate_xz(P.piece("edges", 30.0), [(x, f * z) for x, z in edge] if f > 0 else [(x, -z) for x, z in reversed(edge)], 0.0018, 0.0003,
                   P.m("steel.edge"), at=(base, 0.0))
    _lash(P, "whipping", base - 0.016, base - 0.002, P.m("wrap"), turns=6)
    vane = [(0.0, 0.0), (0.010, 0.0080), (0.064, 0.0080), (0.070, 0.0)]
    _vanes(P, vane, P.m("dark"), at=0.020)
    _lash(P, "whipping-2", 0.010, 0.018, P.m("wrap"), turns=4)
    _band(P, "tally", 0.106, 0.112, P.m("trim"))


def outlaw(P, length):
    """Lashed together: a shard of scrap tied onto a crooked stick with cord; ragged feathers, one pale, two dark; cord
    for the nock's wrapping."""
    _shaft(P, length, wobble=0.0010)
    _lash(P, "nock-cord", 0.002, 0.010, P.m("wrap"), turns=3)
    base = length - 0.034
    shard = [(-0.004, 0.0040), (0.006, 0.0062), (0.012, 0.0092), (0.024, 0.0080), (0.040, 0.0030), (0.048, -0.0005), (0.036, -0.0034),
             (0.018, -0.0070), (0.006, -0.0080), (-0.004, -0.0042)]
    _flat(P, "head", shard, P.m("trim"), base, depth=0.0018, turn=6.0)
    _lash(P, "binding", base - 0.010, base + 0.008, P.m("wrap"), turns=6, tube=0.0009)
    ragged = [(0.0, 0.0), (0.012, 0.0050), (0.018, 0.0080), (0.022, 0.0064), (0.030, 0.0104), (0.038, 0.0094), (0.044, 0.0118), (0.054, 0.0100),
              (0.058, 0.0124), (0.066, 0.0090), (0.070, 0.0040), (0.072, 0.0)]
    _vanes(P, ragged, None, at=0.016, mats=[P.m("bone"), P.m("feather"), P.m("feather")], turn=10.0)
    _lash(P, "fletch-cord", 0.012, 0.018, P.m("wrap"), turns=3)
    _lash(P, "fletch-cord-2", 0.086, 0.092, P.m("wrap"), turns=3)


ARROWS = {"roundtable": roundtable, "elven": elven, "hellmade": hellmade, "hearthforge": hearthforge, "boreal-bolt": boreal_bolt, "outlaw": outlaw}


def arrow(maker, key, length):
    """The arrow of a bow whose limbs `maker` made (Q59): a Part along +X from its nock."""
    maker = maker if maker in ARROWS else "roundtable"
    P = F.Part(key, maker, WOOD[maker], 0)
    ARROWS[maker](P, length)
    return P
