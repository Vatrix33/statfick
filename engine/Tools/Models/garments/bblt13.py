# bblt13.py: Boreal Bolt's light armour (GM3 step 13, the manager's scratch) on light13's frame (Q162-Q168). The
# user's answers (2026-12-14): Q177 the hunter's, against the cold: a fur collar and fur tops on the boots, dark cord
# lacing up the sides, cord-bound bracers, a pouch on the belt; plain scales and brigandine in flat steel. Q180 grey-white
# wolf fur; the brigandine's cover a cold dark blue-grey cloth. Q178 the ladder as its weapons' (Q23): common flat steel,
# dark cord, fur; uncommon riveted plates bound with cord (on the shoulders and the bracers); rare silver trim and the
# hunts tallied as rows of notch marks on the breast and the bracers; epic silver bands at the shoulders and the bracers
# and the arrow mark on the chest (its weapons' mark: an arrow pointing down on a dark plate); legendary lines of cold
# light along the seams (the side lacings and the hem), the arrow mark alight.
import math
import random

from mathutils import Matrix, Vector

import bb
import ct13
import elt13
import fitkit as G
import itemkit as K
import light13
from arm13 import P
from elt13 import ON, Outer, ribbon
from fitkit import arm, arm_at, both, leg, plate
from itemkit import IM, smoothstep

MAKER = "boreal-bolt"
K.material("bb.fur", "#e3e5e7", "#9ba2ab", band=0.30)
K.material("bb.fur-dark", "#a9aeb5", "#686f79", band=0.30)
K.material("bb.cover", "#4f5a69", "#2e3642", band=0.30)
K.material("bb.pouch", "#6b4a33", "#3d281b", band=0.30)
K.material("bb.facing", "#4e3727", "#2b1d14", band=0.30)
SHOULDER = 0.112        # the shoulder plates' top (an arm share): just below the vest's edge
LACE_AT = 72.0          # the side lacings (degrees from the front): forward of the side seam, where the arms don't hide them


def materials_bb(m):
    tier = m["tier"]
    part = m["shell_part"]
    m["silver"] = m["trim"]
    m["cord"] = part.m("wrap")
    m["dark"] = part.m("dark")
    m["cold"] = part.m("rune")
    m["plate"] = m["shell_metal"]
    m["fit"] = m["silver"] if tier >= 2 else m["metal"]       # buckles, rivets, eyelets, the pouch's stud: silver from rare
    m["part"] = part
    return m


# ------------------------------------------------------------------------------------------------ fur

def lock(im, base, along, face, length, wide, mat, curl=0.0, bend=0.0, rows=9, seg=12, flat=0.42):
    """A lock of fur: a smooth lens from a rounded root to a point, its section an oval (no crease down it, so no line
    is drawn there), curling off its face toward its tip."""
    along, face = Vector(along).normalized(), Vector(face).normalized()
    side = face.cross(along).normalized()
    face = along.cross(side).normalized()

    def centre(u):
        return base + along * (length * u) + face * (curl * length * u * u) + side * (bend * length * math.sin(math.pi * u))
    rings = []
    for i in range(rows):
        u = 0.04 + 0.90 * i / (rows - 1)
        w = max(wide * min(1.0, 0.70 + 1.5 * u) * (1 - u) ** 0.9, 0.0004)
        c = centre(u)
        ring = []
        for k in range(seg):
            t = 2 * math.pi * k / seg
            ring.append(c + side * (w * math.cos(t)) + face * (w * flat * math.sin(t)))
        rings.append(im.add(ring))
    for r0, r1 in zip(rings, rings[1:]):
        im.bridge(r0, r1, mat)
    im.fan(rings[0], centre(0.0), mat, flip=True)
    im.fan(rings[-1], centre(1.0), mat)


def tuft(im, rng, base, along, face, length, mats):
    mat = mats[0] if rng.random() > 0.30 else mats[1]
    lock(im, base, along, face, length, length * rng.uniform(0.40, 0.48), mat, curl=rng.uniform(0.00, 0.14),
         bend=rng.uniform(-0.12, 0.12))


def fur_collar(m, geo, kind):
    """A thick roll of grey wolf fur round the neckline, shaggy: two layers of long clumps lying out and down over the
    chest, shoulders and back (fullest behind, shorter over the arms' roots), a ruff of shorter ones standing up and out
    round its top."""
    at = geo["trunk"]
    e = ON[kind]
    rng = random.Random(11)
    roll = IM("bb.lt-fur-collar")
    tufts = IM("bb.lt-fur-tufts")
    n = 96
    pts, outs, rads, sizes = [], [], [], []
    for i in range(n):
        a = 360.0 * i / n
        z = light13.neckline(a) + 0.002
        p, c = at(z, a, e)
        d = Vector((p.x - c.x, p.y - c.y, 0.0)).normalized()
        back = 1 - light13.front(a, 1.5)
        r = 0.0190 + 0.0080 * back
        pts.append(p + d * (r * 0.75) + Vector((0.0, 0.0, r * 0.55)))
        outs.append(d)
        rads.append(r)
        sizes.append((0.80 + 0.30 * back) * (0.72 + 0.28 * abs(math.cos(math.radians(a)))))
    K.tube(roll, pts + pts[:1], rads + rads[:1], seg=14, mat="bb.fur", caps=False)
    up = Vector((0.0, 0.0, 1.0))
    mats = ("bb.fur", "bb.fur-dark")

    def lay(i, lift, reach, beta_range, length_range, width=None):
        j = i % n
        p, d, r = pts[j], outs[j], rads[j]
        t = (pts[(j + 1) % n] - pts[j - 1]).normalized()
        beta = math.radians(rng.uniform(*beta_range))
        along = (d * math.cos(beta) - up * math.sin(beta) + t * rng.uniform(-0.28, 0.28)).normalized()
        face = (up * math.cos(beta) + d * math.sin(beta)).normalized()
        tuft(tufts, rng, p + d * (r * reach) + up * (r * lift), along, face, rng.uniform(*length_range) * sizes[j], mats)
    for i in range(0, n, 2):                 # the long clumps lying out and down over the roll
        lay(i + rng.randint(0, 1), 0.55, 0.35, (26.0, 46.0), (0.044, 0.058))
    for i in range(1, n, 3):                 # under them, lower and steeper, over the roll's lower edge
        lay(i, -0.10, 0.80, (50.0, 68.0), (0.032, 0.042))
    for i in range(0, n, 3):                 # the ruff: short clumps leaning out over the roll's inner top
        j = (i + rng.randint(0, 1)) % n
        p, d, r = pts[j], outs[j], rads[j]
        t = (pts[(j + 1) % n] - pts[j - 1]).normalized()
        beta = math.radians(rng.uniform(8.0, 26.0))
        along = (d * math.cos(beta) + up * math.sin(beta) + t * rng.uniform(-0.3, 0.3)).normalized()
        face = (up * math.cos(beta) - d * math.sin(beta)).normalized()
        tuft(tufts, rng, p - d * (r * 0.10) + up * (r * 0.75), along, face, rng.uniform(0.026, 0.034) * sizes[j], mats)
    return [P(roll, "trunk", 30.0), P(tufts, "trunk", 30.0)]


def boot_fur(m):
    """Fur clumps hanging from the boots' turned-down cuffs (the cuff itself in fur, by the look's boot_cuff)."""
    rng = random.Random(5)
    im = IM("bb.lt-boot-fur")
    z0 = light13.BOOT_TOP - 0.034
    pts, c = leg(z0, 0.0108, count=30, lift=lambda a: light13.boot_lift(a))
    pts2, _ = leg(z0, 0.0208, count=30, lift=lambda a: light13.boot_lift(a))
    up = Vector((0.0, 0.0, 1.0))
    for k in range(30):
        p = pts[k]
        d = (pts2[k] - p).normalized()
        t = (pts[(k + 1) % 30] - pts[k - 1]).normalized()
        beta = math.radians(rng.uniform(55.0, 75.0))
        along = (d * math.cos(beta) - up * math.sin(beta) + t * rng.uniform(-0.2, 0.2)).normalized()
        tuft(im, rng, p + up * 0.004, along, d, rng.uniform(0.016, 0.022), ("bb.fur", "bb.fur-dark"))
    return P(both(im), "leg", 30.0)


# ------------------------------------------------------------------------------------------------ cord

def side_lacing(m, geo, kind, tier):
    """Dark cord laced up each side of the vest from the hem to below the arm, crossing over the gap between its edges
    (the tunic's quilt showing through), through eyelets either side; at legendary a line of cold light in the gap."""
    at = geo["trunk"]
    e = ON[kind]
    im = IM("bb.lt-lacing")
    A = LACE_AT
    z_belt0, z_belt1, _ = elt13.BELT[kind]

    def deg(z, metres):
        p, c = at(z, A, e)
        return math.degrees(metres / max(Vector((p.x - c.x, p.y - c.y)).length, 0.05))

    def line(lo, hi, off, lift, n=30):
        zs = [lo + (hi - lo) * i / n for i in range(n + 1)]
        pts = [at(z, A + deg(z, off), e + lift)[0] for z in zs]
        normals = [(at(z, A + deg(z, off), e + lift + 0.010)[0] - q).normalized() for z, q in zip(zs, pts)]
        return pts, normals
    # two runs: from the hem to the belt, and from the belt to below the arm (the belt crosses over the gap). The gap
    # shows the tunic's cloth between two facings of dark leather, eyelets in the fittings' metal, the cord crossing.
    for lo, hi in ((geo["bottom"] + 0.024, z_belt0 - 0.008), (z_belt1 + 0.010, 1.168)):
        n = max(1, round((hi - lo) / 0.048))
        zs = [lo + (hi - lo) * i / n for i in range(n + 1)]
        ends = (lo - 0.008, hi + 0.008)
        slit, normals = line(*ends, 0.0, 0.0008)
        ribbon(im, slit, normals, 0.0110, 0.0007, m["lining"], seg=8)
        if tier >= 4:
            lit, ln = line(ends[0] + 0.004, ends[1] - 0.004, 0.0, 0.0017)
            ribbon(im, lit, ln, 0.0030, 0.0006, m["cold"], seg=8)
        for side in (-1, 1):
            face, fn = line(*ends, side * 0.0140, 0.0010)
            ribbon(im, face, fn, 0.0030, 0.0009, "bb.pouch", seg=8)
        for z in zs:
            for side in (-1, 1):
                K.bead(im, at(z, A + side * deg(z, 0.0140), e + 0.0024)[0], 0.0033, m["fit"], seg=10)
        for z0, z1 in zip(zs, zs[1:]):
            for side in (-1, 1):
                zm = (z0 + z1) / 2
                pts = [at(z0, A + side * deg(z0, 0.0140), e + 0.0046)[0], at(zm, A, e + 0.0066)[0],
                       at(z1, A - side * deg(z1, 0.0140), e + 0.0046)[0]]
                K.tube(im, pts, 0.0028, seg=6, mat=m["cord"])
    return P(both(im), "trunk", 30.0)


def bracer_g(share):
    s0, s1 = light13.BRACER
    t = min(max((share - s0) / (s1 - s0), 0.0), 1.0)
    return 0.0060 + 0.0018 * smoothstep(0.0, 1.0, t)


def bracer_work(m, tier):
    """The bracers bound criss-cross in dark cord; uncommon a riveted steel plate down the outer forearm under the cord;
    rare the hunts tallied on the plate; epic a silver band round the middle."""
    s0, s1 = light13.BRACER
    im = IM("bb.lt-bracer-work")
    plated = tier >= 1
    arc = 30.0
    if plated:
        def pring(t, e):
            share = s0 + 0.025 + (s1 - s0 - 0.050) * t
            return arm(share, bracer_g(share) + 0.0056 + e, arc=(-arc, arc), count=11)
        plate(im, pring, 10, m["plate"], m["silver"] if tier >= 2 else None, ("start", "end") if tier >= 2 else (), thick=0.0024,
              closed=False, wide=0.10)
        for t in (0.06, 0.94):
            for th in (-arc * 0.65, arc * 0.65):
                share = s0 + 0.025 + (s1 - s0 - 0.050) * t
                K.bead(im, arm(share, bracer_g(share) + 0.0064, arc=(th, th), count=1)[0][0], 0.0024, m["fit"], seg=8)

    def g_of(share, theta):
        th = ((theta + 180.0) % 360.0) - 180.0
        on_plate = plated and abs(th) < arc + 4.0
        return bracer_g(share) + (0.0074 if on_plate else 0.0045)
    for start, way in ((0.0, 1), (180.0, -1)):
        pts = []
        for i in range(61):
            u = i / 60
            share = s0 + 0.035 + (s1 - s0 - 0.070) * u
            theta = start + way * 540.0 * u
            pts.append(arm(share, g_of(share, theta), arc=(theta, theta), count=1)[0][0])
        K.tube(im, pts, 0.0014, seg=6, mat=m["cord"])
    out = [P(both(im), "bone:forearm.{s}", 30.0)]
    if tier >= 2:
        out.append(bracer_tally(m, tier))
    if tier >= 3:
        band = IM("bb.lt-bracer-band")
        mid = (s0 + s1) / 2

        def ring(t, e):
            share = mid - 0.012 + 0.024 * t
            return arm(share, lambda a, share=share: g_of(share, a) + 0.0006 + e, count=40)
        plate(band, ring, 3, m["silver"], None, (), thick=0.0020)
        out.append(P(both(band), "bone:forearm.{s}", 30.0))
    return out


def arm_metres(share):
    a, b = arm_at(share - 0.01)[0], arm_at(share + 0.01)[0]
    return (b - a).length / 0.02


def bracer_tally(m, tier):
    """Rare up: the hunts tallied on the bracer's plate, the strokes across the forearm, in a row along it."""
    s0, s1 = light13.BRACER
    sc = s0 + (s1 - s0) * 0.30
    flat = IM("bb.lt-bracer-tally")
    bb.tally(flat, 7, 0.016, m["silver"], -0.0010, wide=0.0026, pitch=0.0052, depth=0.0016)
    per = arm_metres(sc)

    def onto(x, z):
        share = sc + x / per
        theta = math.degrees(z / 0.040)
        g = bracer_g(share) + 0.0058
        p = arm(share, g, arc=(theta, theta), count=1)[0][0]
        q = arm(share, g + 0.010, arc=(theta, theta), count=1)[0][0]
        return p, (q - p).normalized()
    return P(both(ct13.wrapped(flat, onto)), "bone:forearm.{s}", 30.0)


def shoulder_plates(m, kind, tier):
    """Uncommon up: a riveted steel plate over the top of each upper arm, bound on with a cord round the arm; rare its
    rims silver; epic a silver band round the arm below it."""
    leather = kind == "leather-armor"
    g = 0.0166 if leather else 0.0100
    top = SHOULDER + (0.010 if leather else 0.0)
    low = top + 0.100
    im = IM("bb.lt-shoulder-plates")

    def ring(t, e):
        share = top + (low - top) * t
        return arm(share, g + 0.0016 * math.sin(math.pi * t) + e, arc=(-78.0, 78.0), count=21)
    plate(im, ring, 10, m["plate"], m["silver"] if tier >= 2 else None, ("start", "end") if tier >= 2 else (), thick=0.0026,
          closed=False, wide=0.14)
    for t in (0.12, 0.88):
        for th in (-62.0, 62.0):
            share = top + (low - top) * t
            K.bead(im, arm(share, g + 0.0010, arc=(th, th), count=1)[0][0], 0.0024, m["fit"], seg=8)
    sleeve = 0.0040 + 0.0016 * smoothstep(0.5, 1.0, (top + 0.065 - 0.055) / (light13.ELBOW - 0.055))

    def cord_g(theta):
        th = ((theta + 180.0) % 360.0) - 180.0
        w = smoothstep(90.0, 72.0, abs(th))
        return (sleeve + 0.0040) * (1 - w) + (g + 0.0044) * w
    share = top + 0.065
    pts, _ = arm(share, cord_g, count=48)
    K.tube(im, pts + pts[:1], 0.0016, seg=6, mat=m["cord"], caps=False)
    out = [P(both(im), "arm", 30.0)]
    if tier >= 3:
        band = IM("bb.lt-shoulder-band")

        def bring(t, e):
            sh = low + 0.004 + 0.018 * t
            return arm(sh, lambda a: sleeve + 0.0034 + e, count=40)
        plate(band, bring, 3, m["silver"], None, (), thick=0.0020)
        out.append(P(both(band), "arm", 30.0))
    return out


# ------------------------------------------------------------------------------------------------ the pouch, the marks

def pouch(m, geo, kind, outer):
    """A leather pouch on the belt at the front of the right hip: a box with a rounded bottom, its flap down over the
    front, a stud (silver from rare)."""
    z0, z1, _ = elt13.BELT[kind]
    a = -48.0
    p, d = outer.at(z1 - 0.004, a, 0.0)
    up = Vector((0.0, 0.0, 1.0))
    side = up.cross(d).normalized()
    deep, w, tall = 0.021, 0.027, 0.062
    mtx = Matrix((
        (side.x, -d.x, up.x, p.x + d.x * (deep / 2 + 0.0010)),
        (side.y, -d.y, up.y, p.y + d.y * (deep / 2 + 0.0010)),
        (side.z, -d.z, up.z, p.z + d.z * (deep / 2 + 0.0010) + 0.006),
        (0.0, 0.0, 0.0, 1.0)))
    outline = [(-w, 0.0), (-w, -tall + 0.012)] + [(-w + 0.012 - 0.012 * math.cos(math.pi / 2 * k / 4), -tall + 0.012 - 0.012 * math.sin(math.pi / 2 * k / 4)) for k in range(1, 5)]
    outline += [(w - 0.012 + 0.012 * math.sin(math.pi / 2 * k / 4), -tall + 0.012 - 0.012 * math.cos(math.pi / 2 * k / 4)) for k in range(0, 4)]
    outline += [(w, -tall + 0.012), (w, 0.0)]
    im = IM("bb.lt-pouch")
    box = IM("pouch-box")
    K.slab(box, outline, deep, 0.0025, mat="bb.pouch")
    flap = [(-w - 0.0012, 0.004), (w + 0.0012, 0.004), (w + 0.0012, -0.030), (0.0, -0.040), (-w - 0.0012, -0.030)]
    K.slab(box, flap, 0.0030, 0.0010, mat="bb.pouch", y=-deep / 2 - 0.0016)
    K.bead(box, Vector((0.0, -deep / 2 - 0.0042, -0.034)), 0.0034, m["fit"], seg=10)
    im.merge(box, mtx)
    return P(im, "trunk", 30.0)


def front_onto(at, e):
    """onto(x, z) -> (point, outward) on the vest's front, x across (the figure's left positive)."""
    def onto(x, z):
        p0, c = at(z, 0.0, e)
        r = max(c.y - p0.y, 0.05)
        a = math.degrees(math.asin(max(min(x / r, 0.95), -0.95)))
        p = at(z, a, e)[0]
        q = at(z, a, e + 0.010)[0]
        return p, (q - p).normalized()
    return onto


def chest_tally(m, geo, kind):
    """Rare up: the hunts tallied on the right breast, above the bust: silver strokes on a dark plate."""
    flat = IM("bb.lt-chest-tally")
    length = bb.tally(flat, 9, 0.019, m["silver"], -0.0016, wide=0.0028, pitch=0.0058, depth=0.0016)
    K.slab(flat, bb.clipped(-length / 2 - 0.006, length / 2 + 0.006, -0.0155, 0.0155, 0.0045), 0.0016, 0.0004, mat=m["dark"], y=0.0)
    onto = front_onto(geo["trunk"], ON[kind] + 0.0004)
    placed = ct13.wrapped(flat, lambda x, z: onto(x - 0.068, z + 1.262))
    return P(placed, "trunk", 30.0)


def arrow_mark(m, geo, kind, tier):
    """Epic up: Boreal Bolt's mark on the chest, an arrow pointing down on a dark plate with clipped corners, in silver
    (in cold light at legendary)."""
    size = 0.052
    flat = IM("bb.lt-arrow-mark")
    K.slab(flat, bb.clipped(-size * 0.50, size * 0.50, -size * 0.70, size * 0.70, size * 0.20), 0.0018, 0.0005, mat=m["dark"], y=0.0)
    K.slab(flat, bb.arrow(size), 0.0018, 0.0004, mat=m["cold"] if tier >= 4 else m["silver"], y=-0.0016)
    onto = front_onto(geo["trunk"], ON[kind] + 0.0004)
    placed = ct13.wrapped(flat, lambda x, z: onto(x + 0.0, z + 1.228))
    return P(placed, "trunk", 30.0)


def hem_light(m, geo, kind):
    """Legendary: a line of cold light round the vest just above its hem's binding, in a dark channel."""
    at = geo["trunk"]
    e = ON[kind]
    z = geo["bottom"] + 0.018 * light13.BROAD[0] + 0.010
    im = IM("bb.lt-hem-light")
    pts = [at(z, 360.0 * i / 120, e + 0.0007)[0] for i in range(121)]
    ns = [(at(z, 360.0 * i / 120, e + 0.0107)[0] - p).normalized() for i, p in enumerate(pts)]
    ribbon(im, pts, ns, 0.0048, 0.0006, m["dark"], seg=8, caps=False)
    ribbon(im, [p + n * 0.0008 for p, n in zip(pts, ns)], ns, 0.0026, 0.0006, m["cold"], seg=8, caps=False)
    return P(im, "trunk", 30.0)


# ------------------------------------------------------------------------------------------------ the look

def look_of(kind, m):
    m = materials_bb(m)
    tier = m["tier"]
    silver = tier >= 2
    look = dict(bind=m["silver"] if silver else m["cord"], cover="bb.cover", cover_edge=m["cord"],
                rivet=m["silver"] if silver else m["shell_metal"], buckle=m["fit"], bracer_rim=m["silver"] if silver else None,
                boot_cuff="bb.fur")

    def extras(ctx, m, geo):
        out = []
        outer = Outer(kind, geo)
        out += fur_collar(m, geo, kind)
        out.append(boot_fur(m))
        out.append(side_lacing(m, geo, kind, tier))
        out += bracer_work(m, tier)
        out.append(pouch(m, geo, kind, outer))
        if tier >= 1:
            out += shoulder_plates(m, kind, tier)
        if tier >= 2:
            out.append(chest_tally(m, geo, kind))
        if tier >= 3:
            out.append(arrow_mark(m, geo, kind, tier))
        if tier >= 4:
            out.append(hem_light(m, geo, kind))
        return out
    look["extras"] = extras
    return look


TYPES = {k: (lambda ctx, tier, k=k: light13.build(k, tier, ctx, MAKER, look_of)) for k in ("scale-armor", "brigandine", "leather-armor")}


def outfit(kind, tier, ctx):
    out = []
    for one in kind.split("+"):
        out += TYPES[one](ctx, tier)
    return out
