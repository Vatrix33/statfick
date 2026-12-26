# abr13.py: the Abyss heavy armour remade (GM3 step 13, the armour remake; the manager's scratch). The user's answer
# (2026-12-17) Q294 "Keep, add a tail-skirt": the carapace and the spines stay as approved (ab13.py, Q86-Q113); at the
# hips a skirt of long overlapping segments, pointed like the carapace's shells, ending in a short tail behind.
# A new module: ab13.py (imported by the step 18 build) stays as it is.
# (GM3 step 18: the manager's step 13 module as approved, its environment switches constants at their own values.)
import math

from mathutils import Vector

import body
import fitkit as G
import itemkit as K
import rt13
import ab13
from ab13 import MAKER, LADDER, materials, point, spine
from arm13 import P, gauntlets, sabatons
from fitkit import L, both, plate
from itemkit import IM, smoothstep

SKIRT_TOP = 0.902        # under the abdomen's last shell
LEG_CLEAR = 0.030        # the plates' clearance of the legs (the thigh shells and their rims under them)
# per side, from the front round to the back: the angles (0 the front, 90 the figure's left), the height of its hem's
# corners, how far its point drops below them, whether it lies over its neighbours (they alternate, under and over)
PLATES = (
    (3.0, 35.0, 0.752, 0.062, 1),
    (27.0, 61.0, 0.716, 0.068, 0),
    (52.0, 86.0, 0.700, 0.070, 1),
    (77.0, 111.0, 0.694, 0.070, 0),
    (102.0, 136.0, 0.702, 0.068, 1),
    (127.0, 161.0, 0.722, 0.064, 0),
)
SPLINTS = (     # the splint mail's: narrower, more of them
    (3.0, 28.0, 0.748, 0.046, 1),
    (21.0, 47.0, 0.722, 0.050, 0),
    (40.0, 66.0, 0.706, 0.052, 1),
    (59.0, 85.0, 0.698, 0.052, 0),
    (78.0, 104.0, 0.696, 0.052, 1),
    (97.0, 123.0, 0.700, 0.052, 0),
    (116.0, 142.0, 0.710, 0.050, 1),
    (135.0, 161.0, 0.726, 0.048, 0),
)
CENTRE = (-17.0, 17.0, 0.812, 0.040, -1)     # the full plate's: under the front pair, at the groin
OVER = 0.0048            # how far an over plate stands out of an under one (more than a plate's thickness)
FLARE = 0.11


def _tp(z, degrees, g, hull=True):
    """The trunk's ring point at an angle (between its two nearest points), as modelled."""
    f = (degrees % 360.0) / 360.0 * G.COUNT
    k0 = int(math.floor(f)) % G.COUNT
    k1 = (k0 + 1) % G.COUNT
    return G.trunk_point(z, k0, g, hull=hull).lerp(G.trunk_point(z, k1, g, hull=hull), f - math.floor(f))


def _band_edge(degrees):
    """The height of the carapace's last shell's lower edge at an angle (ab13.BANDS' last: raised at the front,
    dipped at the back)."""
    z0, z1, g0, g1, arch, dip = ab13.BANDS[-1]
    return z1 + arch * G.front(degrees, 10) - dip * ab13.back(degrees, 3)


def _clear_seat(p, degrees, z, gap):
    """Pushed out of the seat (the trunk below the skirt's top, grown by `gap`), as rt13's mail skirt is."""
    if z < 0.80:
        return p
    cy = body.TORSO(SKIRT_TOP)[3]
    q = _tp(z, degrees, gap, hull=False)
    rp, rq = math.hypot(p.x, p.y - cy), math.hypot(q.x, q.y - cy)
    if rq <= rp:
        return p
    return Vector((p.x * rq / rp, cy + (p.y - cy) * rq / rp, z))


def skirt_plate(a0, a1, hem, drop, over, g, n=17):
    """One long plate of the skirt hung from the hips: across the angles a0..a1, down to a point at the middle of its
    hem, convex across, flaring and curling a little out toward the hem, clear of the seat and the legs; under the
    carapace's last shell it lies close."""
    low = hem - drop
    cy = body.TORSO(SKIRT_TOP)[3]
    out = OVER * max(0, over)

    def ring(t, e):
        points = []
        for j in range(n):
            u = j / (n - 1)
            degrees = a0 + (a1 - a0) * u
            z = SKIRT_TOP + (hem - drop * point(u, 1.15) - SKIRT_TOP) * t
            # under the carapace's last shell it lies on the body (as that shell does); from the shell's edge down it
            # hangs from the ring there, standing out
            hang = _band_edge(degrees)
            free = smoothstep(hang + 0.004, hang - 0.030, z)
            grow = g + e + (out + 0.0058 * math.sin(math.pi * u) ** 0.8 + 0.0070 * t * t) * free
            p = _tp(max(z, hang), degrees, grow, hull=False)
            f = FLARE * smoothstep(hang, low, z)
            p = Vector((p.x * (1 + f), cy + (p.y - cy) * (1 + f * 0.7), z))
            p = _clear_seat(p, degrees, z, grow)
            # (clear of the legs only where it hangs free: above, the tops of the thighs inside the hips pushed it out
            # through the carapace's last shell)
            p = p.lerp(G.clear_legs(p, LEG_CLEAR + out + e), free)
            points.append(L(p))
        return points, L((0, cy, (SKIRT_TOP + hem) / 2))
    return ring


def hip_skirt(m, tier, table=PLATES, g=0.0110, name="abr.skirt", centre=None):
    """The skirt's long plates round each hip, overlapping from the front to the back, under and over by turns, each
    drawn to a point and rolled along its sides and hem, a ridge down its middle; rivets from uncommon, violet teeth
    along the hems from rare. With `centre`, a short plate at the groin under the front pair (the hips')."""
    steel, trim = m["steel"], m["trim"]
    out = []
    for kind, rows in (("sides", table), ("centre", (centre,) if centre else ())):
        im = IM(name if kind == "sides" else name + "-front")
        rings = []
        for a0, a1, hem, drop, over in rows:
            ring = skirt_plate(a0, a1, hem, drop, over, g)
            plate(im, ring, 14, steel, None, (), closed=False)
            K.tube(im, ring(1.0, 0.0012)[0], 0.0026, seg=8, mat=trim)
            for j in (0, -1):
                K.tube(im, [ring(t / 10, 0.0010)[0][j] for t in range(3, 11)], 0.0022, seg=8, mat=trim)
            mid = len(ring(0.0, 0.0)[0]) // 2
            K.tube(im, [ring(t / 12, 0.0034)[0][mid] for t in range(3, 12)], 0.0042, seg=8, mat=steel, reference=(0.0, 0.0, 1.0), flat=0.55)
            if tier >= 1:
                row = ring(0.30, 0.0014)[0]
                for k in (4, 12):
                    K.bead(im, row[k], 0.0024, m["edge"] if tier == 1 else m["violet"], seg=8)
            rings.append(ring)
        if tier >= 2:
            for ring in rings:
                edge = ring(1.0, 0.0010)[0]

                def ring_at(s, drop, edge=edge):
                    f = s * (len(edge) - 1)
                    k0 = min(int(math.floor(f)), len(edge) - 2)
                    return edge[k0].lerp(edge[k0 + 1], f - k0) - Vector((0.0, 0.0, drop))
                ab13._CENTRES["c"] = L(Vector((0.0, body.TORSO(SKIRT_TOP)[3], 0.75)))
                ab13.teeth(im, ring_at, 7, 0.0095, m["violet"], closed=False)
        if kind == "sides":
            # (the hips' at the top, the thigh's toward the hem, as Hellmade's pleated skirt: on the hauberk's rule a
            # lifted thigh came out through the front plates)
            out.append(P(both(im), "skirt"))
        elif rings:
            out.append(P(im, "bone:hips"))
    return out


def groin_mail(m, top=0.890, hem=0.772, g=0.0060):
    """Short mail under the plates, at the groin and the seat only: split front and back, each half on the body's
    own ring (not the hull's: that stood out of the carapace), clear of the legs below the hips."""
    from arm13 import mail
    im = IM("abr.mail")
    cy = body.TORSO(top)[3]

    def half(t, e):
        z = top + (hem - top) * t
        points = []
        for j in range(30):
            degrees = 6.0 + (174.0 - 6.0) * j / 29
            p = _tp(z, degrees, g + e, hull=False)
            p = p.lerp(G.clear_legs(p, 0.010 + e), smoothstep(0.86, 0.82, z))
            points.append(L(p))
        return points, L((0, cy, z))
    mail(im, half, 0.0, 1.0, 6, m["steel"], scallops=14, closed=False)
    return P(both(im), "side-skirt", 40.0)


def groin_apron(m, g, top=0.890, hem=0.680, legs=0.014, name="abr.mail-apron"):
    """Mail over the front split at the groin, under the plates (the lining showed between the thighs): hung from the
    body's own ring, falling straight below the belly, clear of the legs; half the hips', half the thighs' at its hem."""
    from arm13 import mail
    im = IM(name)
    cy = body.TORSO(top)[3]

    def ring(t, e):
        z = top + (hem - top) * t
        points = []
        for j in range(15):
            degrees = -24.0 + 48.0 * j / 14
            p = _tp(max(z, 0.845), degrees, g + e, hull=False)
            p = Vector((p.x, p.y - 0.004 * smoothstep(0.845, hem, z), z))
            p = p.lerp(G.clear_legs(p, legs + e), smoothstep(0.86, 0.82, z))
            points.append(L(p))
        return points, L((0, cy, z))
    mail(im, ring, 0.0, 1.0, 7, m["steel"], scallops=6, closed=False)
    return P(im, "hanging", 40.0)


# ------------------------------------------------------------------------------------------------ the tail

TAIL_TOP, TAIL_TIP = 0.896, 0.592
TAIL_SEGMENTS = 5
TAIL_CLEAR = 0.024       # the tail's inside off the seat and the backs of the thighs


def _clear_body(p, gap):
    """A modelled point pushed out of the seat (above the crotch) and the legs, by `gap`."""
    if p.z >= 0.80:
        cy = body.TORSO(min(p.z, 1.0))[3]
        degrees = math.degrees(math.atan2(p.x, -(p.y - cy)))
        q = _tp(min(p.z, 1.0), degrees, gap, hull=False)
        rp, rq = math.hypot(p.x, p.y - cy), math.hypot(q.x, q.y - cy)
        if rq > rp:
            p = Vector((p.x * rq / rp, cy + (p.y - cy) * rq / rp, p.z))
    return G.clear_legs(p, gap)


def _back_line(z):
    """How far back (modelled y) the body reaches near the middle at a height: the seat's, or the thighs'."""
    ys = []
    if z >= 0.78:
        for degrees in (160.0, 170.0, 180.0, 190.0, 200.0):
            ys.append(_tp(min(z, 1.0), degrees, 0.0, hull=False).y)
    zl = min(max(z, 0.12), 0.88)
    c = G.leg_at(zl)
    rx, ry = body.LEG_RADII(zl)
    ys.append(c.y + ry)
    return max(ys)


def _tail_line(clear, top_clear, top=TAIL_TOP, tip=TAIL_TIP):
    """The tail's ridge down the back: (z, y) from its top to its tip, standing off the seat and the thighs, the lower
    part swept out behind (its top close in, under the carapace's last shell)."""
    zs = [top + (tip - top) * i / 40 for i in range(41)]
    need = [_back_line(z) + top_clear + (clear - top_clear) * smoothstep(top, top - 0.046, z) for z in zs]
    # a line that clears all of it: over the seat close, below it falling straight (never back in), smoothed, the
    # tip flicked out behind
    ys, run = [], -1.0
    for n in need:
        run = max(run, n)
        ys.append(run)
    for _ in range(4):
        ys = [ys[0]] + [max(need[i], (ys[i - 1] + 2 * ys[i] + ys[i + 1]) / 4) for i in range(1, len(ys) - 1)] + [ys[-1]]
    out = []
    for z, y in zip(zs, ys):
        s = (top - z) / (top - tip)
        out.append((z, y + 0.052 * s ** 2.4))
    return out


def _tail_y(line, z):
    for (za, ya), (zb, yb) in zip(line, line[1:]):
        if zb <= z <= za:
            f = (za - z) / max(1e-9, za - zb)
            return ya + (yb - ya) * f
    return line[-1][1] if z < line[-1][0] else line[0][1]


def tail(m, tier, clear=TAIL_CLEAR, top_clear=0.008, top=TAIL_TOP, tip=TAIL_TIP):
    """The short tail behind: five shells down the middle of the back from under the carapace's last one, each
    narrower, its lower edge pointed and rolled, overlapping the next, swept out from the seat to a point; a ridge
    and a spine down each; rivets from uncommon, violet teeth from rare, bone spines from epic, the ridge alight at
    legendary."""
    im = IM("abr.tail")
    spines = IM("abr.tail-spines")
    steel, trim = m["steel"], m["trim"]
    line = _tail_line(clear, top_clear, top, tip)
    span = top - tip
    step = span / TAIL_SEGMENTS

    def width(z):
        s = (top - z) / span
        return 0.078 - 0.064 * s ** 0.85

    segs = []
    for i in range(TAIL_SEGMENTS):
        z0 = top - step * i
        z1 = z0 - step * (1.32 if i < TAIL_SEGMENTS - 1 else 1.0)
        drop = 0.014 if i < TAIL_SEGMENTS - 1 else 0.030

        def ring(t, e, z0=z0, z1=z1, drop=drop, i=i):
            points = []
            n = 15
            for j in range(n):
                u = -1.0 + 2.0 * j / (n - 1)
                z = z0 + (z1 - drop * point((u + 1) / 2, 1.3) - z0) * t
                w = width(z) * (1.0 if i < TAIL_SEGMENTS - 1 else (1.0 - 0.70 * t ** 1.6))
                phi = u * math.radians(78.0)
                depth = 0.046 - 0.020 * (top - z) / span
                y = _tail_y(line, z) + 0.0050 * math.sin(math.pi * t) + 0.0060 * t
                p = Vector((math.sin(phi) * (w + e), y - depth + math.cos(phi) * (depth + e), z))
                points.append(L(_clear_body(p, clear * 0.6 + e)))
            return points, L((0.0, _tail_y(line, (z0 + z1) / 2) - 0.030, (z0 + z1) / 2))
        plate(im, ring, 10, steel, None, (), closed=False)
        K.tube(im, ring(1.0, 0.0012)[0], 0.0028, seg=8, mat=trim)
        K.tube(im, [ring(j / 9, 0.0032)[0][7] for j in range(1, 9)], 0.0050, seg=8,
               mat=m["rune"] if tier >= 4 else steel, reference=(1.0, 0.0, 0.0), flat=0.50)
        p = ring(0.50, 0.0010)[0][7]
        q = ring(0.50, 0.0110)[0][7]
        out = (q - p).normalized()
        spine(spines, p, out * 0.80 + Vector((0.0, 0.0, -0.45)), Vector((0.0, 0.0, -1.0)), 0.040 - 0.004 * i, 0.0090 - 0.0008 * i,
              m["spine"], curl=0.30)
        if tier >= 1 and i < TAIL_SEGMENTS - 1:
            row = ring(0.16, 0.0014)[0]
            for k in (3, 11):
                K.bead(im, row[k], 0.0024, m["edge"] if tier == 1 else m["violet"], seg=8)
        segs.append(ring)
    if tier >= 2:
        for ring in segs:
            edge = ring(1.0, 0.0010)[0]

            def ring_at(s, drop, edge=edge):
                f = s * (len(edge) - 1)
                k0 = min(int(math.floor(f)), len(edge) - 2)
                return edge[k0].lerp(edge[k0 + 1], f - k0) - Vector((0.0, 0.0, drop))
            ab13._CENTRES["c"] = L(Vector((0.0, _tail_y(line, 0.75) - 0.040, 0.75)))
            ab13.teeth(im, ring_at, 6, 0.0090, m["violet"], closed=False)
    return [P(im, "bone:hips"), P(spines, "bone:hips", 40.0)]


# ------------------------------------------------------------------------------------------------ the types

def full_plate(ctx, tier):
    m = materials(tier)
    out = rt13.plate_linings(ctx, m)
    out += ab13.carapace(m, tier)
    out += ab13.gorget(m, tier)
    out += ab13.pauldrons(m, tier)
    out += ab13.arm_shells(m, tier)
    out += ab13.leg_shells(m, tier)
    out += gauntlets(ctx, m["steel"])
    out += ab13.claws(ctx, m, tier)
    out += sabatons(ctx, m["steel"])
    out.append(groin_mail(m))
    out.append(groin_apron(m, 0.0090, hem=0.630))      # (to the cuisses' tops: the man's lining showed at 0.680)
    out += hip_skirt(m, tier, centre=CENTRE)
    out += tail(m, tier)
    if tier >= 2:
        out.append(ab13.chest_eye(m, tier))
    out.append(rt13.coif(ctx, m, tier, m["steel"], cape=False))
    out += ab13.spined_helm(ctx, m, tier)
    return out


def chainmail(ctx, tier):
    """ab13's chain (Roundtable's in Abyss's materials, the shell pauldrons, the forearm shells, the back ridge, the eye
    from rare) with the tail over the mail skirt's back."""
    out = ab13.chainmail(ctx, tier)
    m = materials(tier)
    out += tail(m, tier, clear=0.042, top_clear=0.012, top=0.952)     # (its top under the back ridge's last shell)
    return out


def splint_mail(ctx, tier):
    """ab13's splint mail with the skirt's splints given as the long shell plates, narrower and more of them, and the
    tail behind."""
    out = [p for p in ab13.splint_mail(ctx, tier) if "obj" in p or p["im"].name != "rt.skirt-splints"]
    m = materials(tier)
    out += hip_skirt(m, tier, SPLINTS, g=0.0150, name="abr.skirt-splints")
    out.append(groin_apron(m, 0.0118, legs=0.024))     # (over the coat's split skirt, under the plates)
    out += tail(m, tier, clear=0.036, top_clear=0.014, top=0.952)
    return out


TYPES = {"full-plate": full_plate, "chainmail": chainmail, "splint-mail": splint_mail}


def outfit(kind, tier, ctx):
    out = []
    for one in kind.split("+"):
        out += TYPES[one](ctx, tier)
    return out
